using UnityEngine;
using Unity.Collections;
using Unity.Mathematics;
using Unity.Entities;
using Unity.Rendering;
using System.Collections.Generic;
using Unity.Jobs;
using UnityEngine.Rendering;
using RTS.MapSystem.Jobs;

public class MapChunkManager
{
    private MapConfig _config;
    private Transform _parent;
    private MapEntitySpawner _entitySpawner;
    private EntityManager _entityManager;

    // 虽然是一次性生成，但保留 Dictionary 方便管理（如后续需要根据坐标查找 Chunk）
    private Dictionary<int2, ChunkObject> _activeChunks = new Dictionary<int2, ChunkObject>();

    public class ChunkObject 
    { 
        public GameObject MeshObj; 
        public NativeArray<Entity> Entities; 
        public bool IsActive = true; 
    }

    public MapChunkManager(MapConfig config, Transform parent, MapEntitySpawner entitySpawner, EntityManager entityManager)
    {
        _config = config;
        _parent = parent;
        _entitySpawner = entitySpawner;
        _entityManager = entityManager;
    }

    // [Updated Signature] Added resourceMap, Seed
    public void GenerateChunks(NativeArray<CellData> mapData, NativeArray<Color> colorMap, NativeArray<float> moistureMap, NativeArray<byte> resourceMap, int seed)
    {
        int chunkMaxX = Mathf.CeilToInt((float)_config.width / _config.chunkSize);
        int chunkMaxY = Mathf.CeilToInt((float)_config.height / _config.chunkSize);

        Debug.Log($"[MapChunkManager] 开始构建 Chunk 网格: {chunkMaxX}x{chunkMaxY} (Total: {chunkMaxX * chunkMaxY})");

        // 准备材质 (一次性创建，保证 GPU Instancing 生效)
        Material terrainMat = _config.terrainMaterial;
        if (terrainMat == null)
        {
            // 优先使用风格化 Shader
            Shader s = Shader.Find("Custom/StylizedTerrain");
            if (s == null) s = Shader.Find("Custom/TerrainVertexColor");
            if (s == null) s = Shader.Find("Universal Render Pipeline/Unlit");
            terrainMat = new Material(s);
        }
        else
        {
            terrainMat = new Material(terrainMat);
        }
        terrainMat.enableInstancing = true;

        // 应用风格化参数
        if (terrainMat.HasProperty("_NoiseTex"))
        {
            if (_config.terrainNoiseTexture != null)
            {
                terrainMat.SetTexture("_NoiseTex", _config.terrainNoiseTexture);
            }
            else
            {
                // 如果没有配置噪波贴图，使用白色默认贴图防止全黑
                terrainMat.SetTexture("_NoiseTex", Texture2D.whiteTexture);
            }
            // Use TileSize instead of Scale
            terrainMat.SetFloat("_TileSize", _config.terrainNoiseTileSize);
            terrainMat.SetVector("_NoiseSpeed", _config.terrainNoiseSpeed);
            terrainMat.SetFloat("_Strength", _config.terrainNoiseStrength);
            terrainMat.SetFloat("_Contrast", _config.terrainNoiseContrast);
            terrainMat.SetFloat("_ColorSteps", (float)_config.terrainColorSteps);
        }

        for (int y = 0; y < chunkMaxY; y++)
        {
            for (int x = 0; x < chunkMaxX; x++)
            {
                CreateChunk(new int2(x, y), mapData, colorMap, moistureMap, resourceMap, terrainMat, seed);
            }
        }
    }

    private void CreateChunk(int2 coord, NativeArray<CellData> mapData, NativeArray<Color> colorMap, NativeArray<float> moistureMap, NativeArray<byte> resourceMap, Material mat, int seed)
    {
        // 1. 创建 Mesh 数据
        Mesh.MeshDataArray meshDataArray = Mesh.AllocateWritableMeshData(1);
        Mesh mesh = new Mesh { name = $"Chunk_{coord.x}_{coord.y}" };
        // 设置 Bounds 防止视锥剔除错误
        mesh.bounds = new Bounds(new Vector3(_config.chunkSize / 2f, 50, _config.chunkSize / 2f), new Vector3(_config.chunkSize, 200, _config.chunkSize));

        // 2. 运行 Mesh Job (同步等待完成)
        new GenerateChunkMeshJob
        {
            MapWidth = _config.width,
            MapHeight = _config.height,
            ChunkSize = _config.chunkSize,
            MountainHeight = _config.mountainHeight,
            MapData = mapData,
            ColorMap = colorMap,
            MeshData = meshDataArray,
            TargetChunkCoord = coord
        }.Schedule(1, 1).Complete();

        // 3. 应用 Mesh
        Mesh.ApplyAndDisposeWritableMeshData(meshDataArray, new[] { mesh }, MeshUpdateFlags.DontRecalculateBounds);

        // 4. 创建 GameObject
        GameObject obj = new GameObject($"Chunk_{coord.x}_{coord.y}");
        obj.transform.SetParent(_parent);
        obj.transform.position = new Vector3(coord.x * _config.chunkSize, 0, coord.y * _config.chunkSize);

        obj.AddComponent<MeshFilter>().mesh = mesh;
        obj.AddComponent<MeshRenderer>().material = mat;

        // 5. 生成 ECS 实体 (树/石头/矿物)
        NativeArray<Entity> entities = _entitySpawner.SpawnEntities(coord, mapData, moistureMap, resourceMap, _config.width, _config.height, seed);

        // 6. 记录到字典 (不负责显隐，只负责持有引用)
        _activeChunks[coord] = new ChunkObject { MeshObj = obj, Entities = entities };
    }

    public void ClearChunks()
    {
        foreach (var kvp in _activeChunks)
        {
            SafeDestroy(kvp.Value.MeshObj);
            if (kvp.Value.Entities.IsCreated)
            {
                // Ensure world is still valid before destroying entities
                // We check World.DefaultGameObjectInjectionWorld because accessing _entityManager.World throws if the manager is disposed
                if (World.DefaultGameObjectInjectionWorld != null && World.DefaultGameObjectInjectionWorld.IsCreated)
                {
                    try
                    {
                        var em = World.DefaultGameObjectInjectionWorld.EntityManager;
                        em.DestroyEntity(kvp.Value.Entities);
                    }
                    catch
                    {
                        // Ignore errors during shutdown/cleanup if the world is already tearing down
                    }
                }
                kvp.Value.Entities.Dispose();
            }
        }
        _activeChunks.Clear();
    }

    private void SafeDestroy(Object obj)
    {
        if (obj == null) return;
        if (Application.isPlaying) Object.Destroy(obj);
        else Object.DestroyImmediate(obj);
    }

    // [New] Dynamic Culling Method (Frustum + Distance Based)
    public void UpdateCulling(Camera camera, float viewDistance, float hideDistance)
    {
        if (!Application.isPlaying || camera == null) return;

        Vector3 cameraPosition = camera.transform.position;
        float viewDistanceSqr = viewDistance * viewDistance;
        float hideDistanceSqr = hideDistance * hideDistance;
        float chunkSize = _config.chunkSize;
        bool hasEntityManager = World.DefaultGameObjectInjectionWorld != null && World.DefaultGameObjectInjectionWorld.IsCreated;
        EntityManager em = hasEntityManager ? World.DefaultGameObjectInjectionWorld.EntityManager : default;

        Plane[] frustumPlanes = GeometryUtility.CalculateFrustumPlanes(camera);

        foreach (var kvp in _activeChunks)
        {
            int2 coord = kvp.Key;
            ChunkObject chunkObj = kvp.Value;

            // Calculate chunk center position
            float centerX = coord.x * chunkSize + chunkSize / 2f;
            float centerZ = coord.y * chunkSize + chunkSize / 2f;
            
            // Assuming flat terrain for distance calculation (y=0)
            float dx = centerX - cameraPosition.x;
            float dz = centerZ - cameraPosition.z;
            float distSqr = dx * dx + dz * dz;

            // Calculate chunk bounding box for frustum culling
            // Assuming max terrain height is around 100-200. Adjust bounds as needed.
            Vector3 chunkCenter = new Vector3(centerX, 50f, centerZ);
            Vector3 chunkExtents = new Vector3(chunkSize, 200f, chunkSize);
            Bounds chunkBounds = new Bounds(chunkCenter, chunkExtents);
            
            // For hiding, slightly expand the bounds to prevent flickering at the edge of the screen
            Bounds expandedBounds = new Bounds(chunkCenter, chunkExtents * 1.5f);

            bool isVisibleToFrustum = GeometryUtility.TestPlanesAABB(frustumPlanes, chunkBounds);
            bool isExpandedVisibleToFrustum = GeometryUtility.TestPlanesAABB(frustumPlanes, expandedBounds);

            bool shouldBeActive = chunkObj.IsActive;

            // Hysteresis logic combined with Frustum Culling
            // To LOAD: Must be within view distance AND visible to camera frustum
            if (!chunkObj.IsActive)
            {
                if (distSqr <= viewDistanceSqr && isVisibleToFrustum)
                {
                    shouldBeActive = true; 
                }
            }
            // To UNLOAD: Unload if it exceeds hide distance OR if it's completely outside the expanded frustum
            else if (chunkObj.IsActive)
            {
                if (distSqr > hideDistanceSqr || !isExpandedVisibleToFrustum)
                {
                    shouldBeActive = false;
                }
            }

            if (chunkObj.IsActive != shouldBeActive)
            {
                chunkObj.IsActive = shouldBeActive;
                
                // Toggle Mesh
                if (chunkObj.MeshObj != null)
                {
                    chunkObj.MeshObj.SetActive(shouldBeActive);
                }

                // Toggle Entities
                if (hasEntityManager && chunkObj.Entities.IsCreated)
                {
                    // Batch entity structural changes to prevent stuttering
                    NativeList<Entity> validEntities = new NativeList<Entity>(chunkObj.Entities.Length, Allocator.Temp);
                    for (int i = 0; i < chunkObj.Entities.Length; i++)
                    {
                        Entity e = chunkObj.Entities[i];
                        if (em.Exists(e))
                        {
                            validEntities.Add(e);
                        }
                    }

                    if (validEntities.Length > 0)
                    {
                        if (shouldBeActive)
                        {
                            em.RemoveComponent<Disabled>(validEntities.AsArray());
                        }
                        else
                        {
                            em.AddComponent<Disabled>(validEntities.AsArray());
                        }
                    }
                    validEntities.Dispose();
                }
            }
        }
    }
}

using UnityEngine;
using UnityEngine.Serialization;

[CreateAssetMenu(fileName = "NewMapConfig", menuName = "RTS/Map Config")]
public class MapConfig : ScriptableObject
{
    [Header("--- 核心设置 ---")]
    public int width = 128;
    public int height = 128;
    public int chunkSize = 64;
    [Tooltip("如果是0，则会在生成时随机一个")]
    public int seed = 0;

    [Header("--- 1. 大陆塑形 ---")]
    [Tooltip("控制宏观大陆板块形状的低频噪声缩放值")]
    public float macroNoiseScale = 150f;
    public float warpStrength = 1.5f;
    public float noiseScale = 100f;
    public float warpScale = 45f;
    public int octaves = 6;
    public float persistence = 0.5f;
    public float lacunarity = 2f;

    [Header("--- 2. 海洋与形状 ---")]
    public float seaLevel = 0.35f;
    [Tooltip("边缘海洋宽度占地图总宽度的百分比 (0.05 = 5%)。")]
    [Range(0.01f, 0.2f)] public float edgeFadePercentage = 0.05f;
    public float islandSizeFactor = 0.5f;
    public float falloffPower = 2.0f;
    public float islandDistortion = 45f;
    public float islandFrequency = 80f;

    [Header("--- 3. 细节参数 (岛屿与山脉) ---")]
    public bool enableSmallIslands = true;
    public float smallIslandScale = 30f;
    [Range(0.5f, 0.95f)] public float smallIslandThreshold = 0.75f;
    [Range(0.01f, 0.5f)] public float smallIslandStrength = 0.1f;

    public bool enableDetailMountains = true;
    [Range(20f, 150f)] public float mountainScale = 60f;
    [Range(0.1f, 0.9f)] public float mountainDensity = 0.45f;
    [Range(0.1f, 0.5f)] public float mountainAddHeight = 0.3f;

    [Space(5)]
    [Tooltip("山脉地形在 3D 网格上凸起的高度（Y轴）")]
    public float mountainHeight = 3.0f;

    [Space(10)]
    [Header("--- 山脉分割 (Mountain Splitting) ---")]
    public bool enableMountainSplitting = true;
    [Tooltip("控制有多少大山脉会被分割 (0.0 = 全不分割, 1.0 = 全分割)")]
    [Range(0.0f, 1.0f)] public float mountainSplitProbability = 0.4f;
    [Tooltip("分割出山谷的最小宽度")]
    [Range(0.01f, 1f)] public float mountainSplitWidthMin = 0.02f;
    [Tooltip("分割出山谷的最大宽度")]
    [Range(0.01f, 1f)] public float mountainSplitWidthMax = 0.06f;
    [Tooltip("用来雕刻山谷的噪声缩放大小")]
    [Range(10f, 150f)] public float mountainSplitNoiseScale = 40f;

    [Header("--- 4. 生态分布 ---")]
    public float moistureScale = 50f;
    
    [Header("温度分布 (Temperature)")]
    public float temperatureScale = 60f; // 细节噪波缩放
    [Range(0f, 1f)] public float tempMacroWeight = 0.4f;
    [Range(0f, 1f)] public float tempDetailWeight = 0.2f;
    [Tooltip("宏观气团的缩放大小")]
    public float tempMacroScale = 200f;
    [Tooltip("温度域扭曲缩放，控制流体拉扯感的粗细")]
    public float tempWarpScale = 150f;
    [Tooltip("温度域扭曲强度，控制拉扯幅度")]
    public float tempWarpStrength = 30f;
    [Tooltip("海拔降温的触发高度阈值 (例如 0.5 以上的山地才降温)")]
    [Range(0f, 1f)] public float tempAltitudeThreshold = 0.5f;
    [Tooltip("山顶最大降温值 (例如 0.5)")]
    public float tempMaxCooling = 0.5f;

    [Space(10)]
    public float deepWaterLevel = 0.25f;
    public float sandLevel = 0.38f;
    public float forestLevel = 0.55f;

    // [修改] 提高沼泽阈值，防止自然生成的噪音产生过多沼泽
    // 只有我们手动生成的“超级湿润区”才会变成沼泽
    [Tooltip("沼泽判定的湿度阈值。建议设高一点(如0.85)，这样只有手动生成的沼泽会出现。")]
    public float swampLevel = 0.85f;

    public float mountainLevel = 0.75f;
    public float snowLevel = 0.92f;

    [Header("--- 5. 特殊地貌生成 (定点定量) ---")]
    // ... 原有的沼泽参数 ...
    [Tooltip("沼泽生成数量")]
    [Range(0, 50)] public int swampCount = 5;
    [Range(5, 50)] public int swampMinRadius = 10;
    [Range(10, 80)] public int swampMaxRadius = 25;

    [Space(10)]
    [Tooltip("沙漠生成数量")]
    [Range(0, 50)] public int desertCount = 3;
    [Range(20, 100)] public int desertMinRadius = 30; // 沙漠通常比沼泽大
    [Range(50, 200)] public int desertMaxRadius = 60;

    [Header("--- Lake Generation ---")]
    [Tooltip("Number of lakes to generate")]
    [Range(0, 50)] public int lakeCount = 5;
    [Range(10, 50)] public int lakeMinRadius = 15;
    [Range(20, 100)] public int lakeMaxRadius = 40;

    [Header("--- 6. 河流系统 ---")]
    [Range(0, 200)] public int riverCount = 50;
    [Range(20, 200)] public int riverMinLength = 60;
    [Range(50, 500)] public int riverMaxLength = 300;
    [Range(1, 10)] public int riverCarveRadius = 2;

    [Header("--- 7. 海岸线与浅水 ---")]
    [Range(0, 50)] public int shallowWaterSpreadMin = 2;
    [Range(1, 50)] public int shallowWaterSpreadMax = 15;
    [Range(10f, 500f)] public float shallowWaterMacroNoiseScale = 150f;
    [Range(0f, 10f)] public float shallowWaterFluctuation = 5f;
    [Range(1f, 100f)] public float shallowWaterNoiseScale = 20f;

    [Header("--- 8. 出生点设置 ---")]
    public int spawnAreaRadius = 25;
    [Range(0.1f, 1f)] public float blendFalloff = 0.7f;

    [Header("--- 9. 地形移动速度修正 ---")]
    [Range(0.1f, 1.0f)] public float speedModShallowWater = 0.5f;
    [Range(0.1f, 1.0f)] public float speedModSand = 0.8f;
    [Range(0.1f, 1.0f)] public float speedModForest = 0.8f;
    [Range(0.1f, 1.0f)] public float speedModSwamp = 0.5f;

    // [新增] 补齐这两个，防止逻辑层找不到数据
    [Range(0.1f, 1.0f)] public float speedModSnow = 0.7f;   // 雪地通常比草地慢
    [Range(0.1f, 1.0f)] public float speedModDesert = 0.6f; // 流沙/软沙比海滩沙更难走

    [Header("--- 10. 资产引用 (Material) ---")]
    public Material terrainMaterial;

    [Header("--- 11. 生态密度 (Fallback) ---")]
    [Range(0.1f, 1.0f)] public float forestDensityFactor = 0.8f;
    [Range(0.1f, 1.0f)] public float mountainDensityFactor = 1.0f;
    [Range(0f, 1f)] public float treeClumping = 0.6f;

    [Header("--- 12. 颜色配置 ---")]
    public Color colorDeepWater = new Color(0.05f, 0.1f, 0.4f, 1f);
    public Color colorWater = new Color(0.15f, 0.35f, 0.8f, 1f);
    public Color colorSand = new Color(0.88f, 0.82f, 0.55f, 1f); // 海滩
    public Color colorGrass = new Color(0.3f, 0.55f, 0.2f, 1f);
    public Color colorForest = new Color(0.15f, 0.35f, 0.1f, 1f);
    public Color colorSwamp = new Color(0.2f, 0.25f, 0.3f, 1f);
    public Color colorMountain = new Color(0.4f, 0.4f, 0.4f, 1f);
    public Color colorSnow = new Color(0.95f, 0.95f, 1.0f, 1f);

    // 沙漠颜色
    public Color colorDesert = new Color(0.85f, 0.65f, 0.3f, 1f);

    [Space(5)]
    public Color colorRiver = new Color(0.2f, 0.5f, 0.9f, 1f); // Type 9
    public Color colorLake = new Color(0.1f, 0.6f, 0.7f, 1f);  // Type 10

    [Space(5)]
    [Tooltip("山脉悬崖侧面的颜色")]
    public Color colorCliff = new Color(0.3f, 0.3f, 0.3f, 1f); // Type 11

    [Header("--- 13. 极地设置 (新增) ---")]
    [Tooltip("极地起始纬度 (0~1)。0.85 表示地图上下边缘 15% 的区域强制转为雪地")]
    [Range(0.5f, 0.95f)] public float polarThreshold = 0.85f;

    // [注意] 移除了 iceNoiseScale, iceDensity 等参数

    [Header("--- 14. 内部参数 (高级) ---")]
    public float heightMultiplier = 5f;
    public float mountainThreshold = 0.6f;
    public float safeRadius = 25f;
    public float blendRadius = 15f;
    public float riverScale = 40f;
    public float riverWidth = 0.04f;
    public float lakeThreshold = 0.15f;
    public float swampTreeDensity = 0.3f;
    public float swampProbability = 0.4f;
    public float forestDensity = 0.5f;

    public Color[] GetColorArray()
    {
        // 注意：这里的顺序必须与 TerrainType 枚举的顺序以及 Shader 中的索引一致
        return new Color[] {
            colorDeepWater, // 0
            colorWater,     // 1
            colorSand,      // 2 (海滩)
            colorGrass,     // 3
            colorForest,    // 4
            colorSwamp,     // 5
            colorMountain,  // 6
            colorSnow,      // 7
            colorDesert,    // 8 
            colorRiver,     // 9
            colorLake,      // 10
            colorCliff      // 11
        };
    }

    [Header("--- 15. 风格化地形设置 ---")]
    public Texture2D terrainNoiseTexture;
    [Tooltip("贴图覆盖的世界单位面积 (例如 64 = 贴图每64米重复一次)")]
    public float terrainNoiseTileSize = 64f;
    public Vector2 terrainNoiseSpeed = new Vector2(0.05f, 0.05f);
    [Range(0f, 1f)] public float terrainNoiseStrength = 0.5f;
    [Range(1f, 5f)] public float terrainNoiseContrast = 1.2f;
    [Range(2, 16)] public int terrainColorSteps = 4;


    [System.Serializable]
    public struct MineralConfig
    {
        public Mesh mesh;
        public Material material;
        [Range(1, 1000)] public int clusterCount;
        [Range(1, 500)] public int clusterSize;
    }

    [Header("--- 16. Mineral Resources ---")]
    // Defaults can be set here or in Inspector
    public MineralConfig ironConfig;
    public MineralConfig goldConfig;
    public MineralConfig stoneConfig;
    public MineralConfig coalConfig;
    public MineralConfig copperConfig;
    [FormerlySerializedAs("saltpeterConfig")]
    public MineralConfig rockSaltConfig;

    [Header("--- 17. Vegetation Database ---")]
    public VegetationDatabase vegetationDatabase;
    public EcologicalConfig ecologicalConfig;
}

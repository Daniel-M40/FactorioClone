using System;
using System.Collections;
using System.Collections.Generic;
using JetBrains.Annotations;
using Level.World;
using MapGenerationSystem.Data;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using Random = UnityEngine.Random;

namespace MapGenerationSystem
{
    public enum EBiomeType
    {
        Dirt,
        Grass,
        Forest,
        Water,
        Ore
    }

    public class MapGeneration : MonoBehaviour
    {
        [SerializeField] WorldGenerationPresets presets;
        [SerializeField] private BiomeThresholds biomeThresholds;
        [SerializeField] private GenerationSettings generationSettings;

        [Header("Resource Configuration")]
        [SerializeField] private List<GameObject> resourceSmartObject;

        [SerializeField] private string resourceContainerName = "Resources";

        [Header("Tilemaps")]
        [SerializeField] private Tilemap baseTilemap;
        [SerializeField] private Tilemap surfaceTilemap;
        [SerializeField] private Tilemap waterTilemap;
        [SerializeField] private Tilemap oreTilemap;
        [SerializeField] private Tilemap collisionTilemap;

        [Header("Terrain Tiles")]
        [SerializeField] private AutoTile dirtTile;
        [SerializeField] private AutoTile grassTile;
        [SerializeField] private AutoTile waterTile;
        
        [Header("Ore Settings")]
        [SerializeField] private OreDefinition[] ores;
        
        //empty objects - just for hierarchy purposes
        private GameObject _resourceContainer;

        private EBiomeType[,] _biomeTypeMap;
        public event Action OnMapGeneratedFinished;

        //send progress as a float 0 - 1 and a message to show in the UI
        public Action<float, string> OnMapGeneratedProgress;

        //Events
        public event Action OnMapGeneratedStart;

        /// <summary>
        ///     Singleton
        /// </summary>
        [CanBeNull]
        public static MapGeneration Instance { get; private set; }


        #region Lifecycle

        private void Awake()
        {
            Instance = Instance ?? this;

            if (Instance != this) DestroyImmediate(gameObject);
        }

        // Start is called once before the first execution of Update after the MonoBehaviour is created
        private void Start()
        {
            //check if tilemap was provided
            if (baseTilemap == null)
            {
                Debug.LogError($"{nameof(MapGeneration)}: {nameof(baseTilemap)} is null");
                return;
            }

            if (resourceSmartObject == null)
            {
                Debug.LogError($"{nameof(MapGeneration)}: {nameof(resourceSmartObject)} is null");
                return;
            }

            _resourceContainer = new GameObject(resourceContainerName);

            //get generationSettings.seed from game config
            if (GameConfigManager.Instance != null)
            {
                //check if current world name has been set otherwise send the user back to the menu
                if (!string.IsNullOrEmpty(GameConfigManager.Instance.GetCurrentWorldName()))
                {
                    var gameConfig = GameConfigManager.Instance.GetGameConfig();

                    generationSettings.seed = gameConfig.seed;

                    // PLAIN BIOME RESOURCES
                    generationSettings.plainsResourceSpace = gameConfig.resourceAbundance switch
                    {
                        ResourceAbundance.Scarce => presets.plainsResourceScarce,
                        ResourceAbundance.Normal => presets.plainsResourceNormal,
                        ResourceAbundance.Abundant => presets.plainsResourceAbundant,
                        _ => generationSettings.plainsResourceSpace
                    };
                }
                else
                {
                    Debug.LogError($"{nameof(GameConfigManager)}: {nameof(GameConfigManager.Instance.GetCurrentWorldName)} is null");
                }
            }
            else
            {
                generationSettings.seed = 0;
            }

            //generationSettings.seed hasn't been provided, randomly generate one
            if (generationSettings.seed == 0) GenerateSeed();

            StartCoroutine(GenerateWorld());
        }

        // Update is called once per frame
        private void Update()
        {
#if UNITY_EDITOR
            //TODO: TEMP CODE TO JUST QUICKLY REFRESH THE SCENE
            if (Keyboard.current.lKey.wasPressedThisFrame)
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
#endif
        }

        /// <summary>
        ///     Clear out the pseudo-singleton
        /// </summary>
        private void OnDestroy()
        {
            Instance = Instance == this ? null : Instance;
        }

        #endregion

        private IEnumerator GenerateWorld()
        {
            //loadingScreenUI?.SetSeed(generationSettings.seed);

            // Show loading screen
            OnMapGeneratedStart?.Invoke();

            // Phase 1: Generate terrain (base + surface + water)
            yield return StartCoroutine(GenerateMap());

            // Phase 2: Generate ore deposits
            yield return StartCoroutine(GenerateOres());

            // Phase 3: Generate resources (trees, rocks as GameObjects)
            //yield return StartCoroutine(GenerateResources());

            // Hide loading screen
           //loadingScreenUI?.LoadingComplete();
            yield return new WaitForSeconds(0.5f);
            
            OnMapGeneratedFinished?.Invoke();
        }

        #region Seed Generation

        private void GenerateSeed()
        {
            generationSettings.seed = Random.Range(0, 9999);
            Debug.Log($"generationSettings.seed: {generationSettings.seed}");

            //save generationSettings.seed in config
            //GameConfigManager.Instance.GetGameConfig().seed = generationSettings.seed;
        }

        #endregion

        #region Noise Generation

        private float GenerateNoise(int x, int y, NoiseLayerSettings settings)
        {
            var amplitude = 1f;
            var frequency = 1f;
            var noiseValue = 0f;
            var maxValue = 0f;

            for (var i = 0; i < settings.octaves; i++)
            {
                var sampleX = (x + generationSettings.seed + settings.offset) / settings.scale * frequency;
                var sampleY = (y + generationSettings.seed) / settings.scale * frequency;

                noiseValue += Mathf.PerlinNoise(sampleX, sampleY) * amplitude;
                maxValue += amplitude;

                amplitude *= 0.5f;
                frequency *= 2f;
            }

            return noiseValue / maxValue;
        }

        #endregion

        private TileBase GetWorldTile(EBiomeType biome)
        {
            return biome switch
            {
                EBiomeType.Forest => grassTile,
                EBiomeType.Grass => grassTile,
                EBiomeType.Water => waterTile,
                _ => waterTile
            };
        }
        
        private IEnumerator GenerateMap()
        {
            _biomeTypeMap = new EBiomeType[generationSettings.mapSize.x, generationSettings.mapSize.y];
            
            var width = generationSettings.mapSize.x;
            var height = generationSettings.mapSize.y;
            
            var baseTilemapPositions = new Vector3Int[width * height];
            var baseTiles = new TileBase[width * height];
            
            var waterTilemapPositions = new Vector3Int[width * height];
            var waterTiles = new TileBase[width * height];

            var surfaceTilemapPositions = new Vector3Int[width * height];
            var surfaceTiles = new TileBase[width * height];

            
            for (var x = 0; x < generationSettings.mapSize.x; x++)
            {
                for (var y = 0; y < generationSettings.mapSize.y; y++)
                {
                    var temp = GenerateNoise(x, y, generationSettings.temperatureSettings);
                    var moisture = GenerateNoise(x, y, generationSettings.moistureSettings);
                    var type = GetBiome(x, y, temp, moisture);

                    _biomeTypeMap[x, y] = type;
                    
                    var index = x * height + y;
                    
                    // Base layer: always place dirt
                    if (dirtTile != null)
                    {
                        baseTilemapPositions[index] = new Vector3Int(x, y, 0);
                        baseTiles[index] = dirtTile;
                    }
                    
                    // Surface/Water layer: depends on biome
                    switch (type)
                    {
                        case EBiomeType.Grass:
                        case EBiomeType.Forest:
                        {
                            if (grassTile != null && surfaceTilemap != null)
                            {
                                surfaceTilemapPositions[index] = new Vector3Int(x, y, 0);
                                surfaceTiles[index] = GetWorldTile(type);
                            }

                            break;
                        }
                        case EBiomeType.Water:
                        {
                            if (waterTile != null && waterTilemap != null)
                            {
                                waterTilemapPositions[index] = new Vector3Int(x, y, 0);
                                waterTiles[index] = GetWorldTile(type);
                            }
                            break;
                        }
                    }
                    
                }

                // yield every 10 rows
                if (x % 10 == 0)
                {
                    //loadingScreenUI?.UpdateProgress(x / (float)generationSettings.mapSize.x * 0.3f, "Generating terrain...");
                    yield return null;
                }
            }
            
            // Single batch call instead of per-tile SetTile
            surfaceTilemap.SetTiles(surfaceTilemapPositions, surfaceTiles);
            waterTilemap.SetTiles(waterTilemapPositions, waterTiles);
            baseTilemap.SetTiles(baseTilemapPositions, baseTiles);

            //loadingScreenUI?.UpdateProgress(0.3f, "Terrain complete!");
            yield return new WaitForSeconds(0.2f);
        }

        private IEnumerator GenerateOres()
        {
            if (ores == null || ores.Length == 0)
            {
                //loadingScreenUI?.UpdateProgress(0.4f, "No ores configured, skipping...");
                yield return null;
                yield break;
            }

            for (var x = 0; x < generationSettings.mapSize.x; x++)
            {
                for (var y = 0; y < generationSettings.mapSize.y; y++)
                {
                    if (_biomeTypeMap[x, y] == EBiomeType.Water) continue;

                    OreDefinition bestOre = null;
                    float bestNoise = 0f;

                    foreach (var ore in ores)
                    {
                        var noise = GenerateNoise(x, y, ore.noiseSettings);
                        if (noise > ore.threshold && noise > bestNoise)
                        {
                            bestNoise = noise;
                            bestOre = ore;
                        }
                    }

                    if (bestOre == null) continue;
                    
                    var pos = new Vector3Int(x, y, 0);
                    oreTilemap.SetTile(pos, bestOre.tile);
                    surfaceTilemap.SetTile(pos, null);
                    
                    _biomeTypeMap[x, y] = EBiomeType.Ore;
                        
                    GetWorldPosAtTile(pos, out var worldPos);
                    Instantiate(bestOre.prefab, worldPos, Quaternion.identity, _resourceContainer.transform);
                }

                if (x % 10 == 0)
                {
                    //loadingScreenUI?.UpdateProgress(0.3f + x / (float)generationSettings.mapSize.x * 0.1f, "Generating ores...");
                    yield return null;
                }
            }

            //loadingScreenUI?.UpdateProgress(0.4f, "Ores complete!");
            yield return new WaitForSeconds(0.2f);
        }

        private IEnumerator GenerateResources()
        {
            // Plains/grass resources
            Random.InitState(generationSettings.seed);
            var plainsSamples = PoissonDiscSampling.GeneratePoints(generationSettings.plainsResourceSpace, generationSettings.mapSize);
            yield return null;

            int processed = 0;
            foreach (var point in plainsSamples)
            {
                int x = (int)point.x;
                int y = (int)point.y;

                // Spawn resources on grass and dirt biomes (not water)
                if (_biomeTypeMap[x, y] == EBiomeType.Grass || _biomeTypeMap[x, y] == EBiomeType.Dirt)
                {
                    SpawnResource(x, y);
                }

                processed++;

                // yield every 1000 samples
                if (processed % 1000 != 0) continue;

                //loadingScreenUI?.UpdateProgress(0.4f + (processed / (float)plainsSamples.Count * 0.3f), "Spawning resources...");
                yield return null;
            }

            //loadingScreenUI?.UpdateProgress(0.7f, "Resources complete!");
            yield return new WaitForSeconds(0.2f);
        }

        public Vector3Int GetTileAtPosition(Vector3 worldPosition)
        {
            return baseTilemap.WorldToCell(worldPosition);
        }

        public void GetWorldPosAtTile(Vector3Int cellPos, out Vector3 worldPosition)
        {
            worldPosition = baseTilemap.CellToWorld(cellPos);
        }

        private bool InRangeOfTileMap(int x, int y)
        {
            // Get tilemap bounds
            var bounds = baseTilemap.cellBounds;

            // Offset from tilemap origin
            x = x - bounds.xMin;
            y = y - bounds.yMin;

            // Bounds check
            if (x < 0 || x >= _biomeTypeMap.GetLength(0) ||
                y < 0 || y >= _biomeTypeMap.GetLength(1))
                return false;

            return true;
        }

        public EBiomeType GetBiomeAtWorldPosition(Vector3 worldPosition)
        {
            if (_biomeTypeMap == null) return EBiomeType.Grass;

            var tilePos = GetTileAtPosition(worldPosition);
            int x = tilePos.x;
            int y = tilePos.y;

            if (x < 0 || x >= generationSettings.mapSize.x ||
                y < 0 || y >= generationSettings.mapSize.y)
                return EBiomeType.Grass; // or throw

            return _biomeTypeMap[x, y];
        }

        public List<EBiomeType> GetVisibleTiles(Vector3 minPosition, Vector3 maxPosition)
        {
            var tileList = new List<EBiomeType>();

            // Convert to tile coordinates
            var minTile = baseTilemap.WorldToCell(minPosition);
            var maxTile = baseTilemap.WorldToCell(maxPosition);

            // Get all tiles in visible area
            for (var x = minTile.x; x <= maxTile.x; x++)
            for (var y = minTile.y; y <= maxTile.y; y++)
            {
                var tilePos = new Vector3Int(x, y, 0);

                if (baseTilemap.HasTile(tilePos))
                {
                    // Bounds check
                    if (!InRangeOfTileMap(tilePos.x, tilePos.y))
                        throw new ArgumentOutOfRangeException(
                            $"Out of bounds: tile({tilePos.x},{tilePos.y}) -> array({x},{y})");

                    // Get tilemap bounds
                    var bounds = baseTilemap.cellBounds;

                    // Offset from tilemap origin
                    var resultX = tilePos.x - bounds.xMin;
                    var resultY = tilePos.y - bounds.yMin;

                    tileList.Add(_biomeTypeMap[resultX, resultY]);
                }
            }

            return tileList;
        }


        #region Tilemap Placement
        
        private float GetFalloff(int x, int y)
        {
            // Normalise to -1 to 1
            float nx = 2f * x / generationSettings.mapSize.x - 1f;
            float ny = 2f * y / generationSettings.mapSize.y - 1f;
    
            // Distance from center (1 at edges, 0 at center)
            return Mathf.Max(Mathf.Abs(nx), Mathf.Abs(ny));
        }
        
        
        private EBiomeType GetBiome(int x, int y, float temperature, float moisture)
        {
            float falloff = GetFalloff(x, y);
            float adjustedMoisture = moisture + (falloff * generationSettings.falloffStrength);
            
            // Water: highest moisture
            if (adjustedMoisture > biomeThresholds.waterMoistureMin)
                return EBiomeType.Water;

            // Grass: moderate moisture
            if (moisture > biomeThresholds.grassMoistureMin)
                return EBiomeType.Grass;

            // Default: Dirt
            return EBiomeType.Dirt;
        }

        #endregion

        #region Spawn Smart Objects

        private void SpawnResource(int x, int y)
        {
            //Create game object
            var pos = new Vector3Int(x, y, 0);
            var worldPos = baseTilemap.CellToWorld(pos);

            var item = resourceSmartObject[Random.Range(0, resourceSmartObject.Count)];

            Instantiate(item, worldPos, Quaternion.identity, _resourceContainer.transform);
        }

        #endregion

        public Vector3Int GetCenterOfTileMap()
        {
            return new Vector3Int(generationSettings.mapSize.x / 2, generationSettings.mapSize.y / 2, 0);
        }

        public Vector3 FindBiomeTypeBasedOnRadius(int radiusAmount, EBiomeType type)
        {
            Vector3Int center = GetCenterOfTileMap();

            for (int radius = 0; radius < radiusAmount; radius++)
            {
                for (int dx = -radius; dx <= radius; dx++)
                {
                    for (int dy = -radius; dy <= radius; dy++)
                    {
                        Vector3Int checkPos = center + new Vector3Int(dx, dy, 0);
                
                        if (checkPos.x < 0 || checkPos.y < 0) continue;

                        var biome = GetBiomeAtWorldPosition(
                            baseTilemap.CellToWorld(checkPos)
                        );

                        if (biome == type)
                            return baseTilemap.CellToWorld(checkPos);
                    }
                }
            }

            return baseTilemap.CellToWorld(center);
        }
    }
}

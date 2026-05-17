using System;
using System.IO;
using System.Linq;
using JetBrains.Annotations;
using UnityEngine;
using UnityEngine.SceneManagement;
using Utilities;

namespace Level.World
{
    //Singleton for storing and retrieving game config
    public class GameConfigManager : MonoBehaviour
    {
        private static JsonFileService worldDataFileService;

        private static GameSaveData currentSaveData;
        private static string currentWorldName;

        [SerializeField] private SceneField mainGameScene;


        //dirty flag to see if we are in the main game scene
        private bool bUpdatePlayTime;
        private float timeSinceLastSave;
        [CanBeNull] public static GameConfigManager Instance { get; private set; }

        private static string SaveDirectory => Path.Combine(Application.persistentDataPath, "Worlds");

        private void Awake()
        {
            if (Instance == null)
            {
                worldDataFileService = new JsonFileService();
                Instance = this;
                DontDestroyOnLoad(gameObject);

                //ensure save directory exists
                if (!Directory.Exists(SaveDirectory)) Directory.CreateDirectory(SaveDirectory);
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        /// <summary>
        ///     reload file when the scene changes
        /// </summary>
        /// <param name="scene"></param>
        /// <param name="mode"></param>
        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            //load the game world if world name is provided
            if (!string.IsNullOrEmpty(currentWorldName))
            {
                //if it is the main game scene we should start recording the play time
                bUpdatePlayTime = scene.name == mainGameScene.SceneName;

                LoadWorld(currentWorldName);
            }
        }

        private string SanitiseFileName(string fileName)
        {
            return Path.GetInvalidFileNameChars()
                .Aggregate(fileName, (current, c) => current.Replace(c.ToString(), "_"));
        }

        #region CRUD

        /// <summary>
        ///     Creates and saves new world
        /// </summary>
        /// <param name="config"></param>
        public void CreateNewWorld(GameConfiguration config)
        {
            if (config == null)
            {
                Debug.LogError("CreateNewWorld: config is null");
                return;
            }

            if (string.IsNullOrEmpty(config.worldName))
                Debug.LogError("CreateNewWorld: config.WorldName is null or empty");

            currentWorldName = config.worldName;

            var currentTime = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

            currentSaveData = new GameSaveData
            {
                worldName = config.worldName,
                saveData = config,
                createdDate = currentTime,
                lastModifiedDate = currentTime,
                playTimeSeconds = 0f
            };

            SaveCurrentWorld();
        }

        /// <summary>
        ///     Save Current world to file
        /// </summary>
        public void SaveCurrentWorld()
        {
            //
            // GUARD CHECKS
            //
            if (string.IsNullOrEmpty(currentWorldName))
            {
                Debug.LogError("SaveCurrentWorld: currentWorldName is null or empty");
                return;
            }

            if (currentSaveData == null || currentSaveData.saveData == null)
            {
                Debug.LogError("SaveCurrentWorld: currentSaveData is null");
                return;
            }

            currentSaveData.lastModifiedDate = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

            //Get get file path to to save to
            var savePath = GetWorldSavePath(currentWorldName);

            worldDataFileService.Save(currentSaveData, savePath);
        }

        /// <summary>
        ///     Load a specific world by name
        /// </summary>
        public bool LoadWorld(string worldName)
        {
            if (string.IsNullOrEmpty(worldName))
            {
                Debug.LogError("World name cannot be null or empty");
                return false;
            }

            var savePath = GetWorldSavePath(worldName);

            currentSaveData = worldDataFileService.Load<GameSaveData>(savePath);

            if (currentSaveData == null || string.IsNullOrEmpty(currentSaveData.worldName))
            {
                Debug.LogWarning($"Failed to load world '{worldName}'");
                return false;
            }

            currentWorldName = worldName;
            Debug.Log($"World '{worldName}' loaded successfully");

            return true;
        }

        /// <summary>
        ///     Check if a world with the given name exists
        /// </summary>
        public bool WorldExists(string worldName)
        {
            var savePath = GetWorldSavePath(worldName);

            return worldDataFileService.Exists(savePath);
        }

        /// <summary>
        ///     Delete a world save file
        /// </summary>
        public bool DeleteWorld(string worldName)
        {
            //GUARD CHECKS
            if (string.IsNullOrEmpty(worldName))
            {
                Debug.LogError("World name cannot be null or empty");
                return false;
            }

            //Get world file path
            var savePath = GetWorldSavePath(worldName);

            if (worldDataFileService.Delete(savePath))
                if (currentWorldName == worldName)
                {
                    currentWorldName = null;
                    currentSaveData = null;
                }

            return true;
        }

        #endregion

        #region Getters

        /// <summary>
        ///     Get the save file path for a specific world
        /// </summary>
        /// <param name="worldName">name of the world</param>
        /// <returns></returns>
        private string GetWorldSavePath(string worldName)
        {
            var sanatiseFileName = SanitiseFileName(worldName) + ".json";
            return Path.Combine(SaveDirectory, sanatiseFileName);
        }

        /// <summary>
        ///     Get all available world names
        /// </summary>
        public string[] GetAllWorldNames()
        {
            if (!Directory.Exists(SaveDirectory))
                return Array.Empty<string>();

            //get all files in the directory that match the file type
            var files = Directory.GetFiles(SaveDirectory, "*.json");
            var worldNames = new string[files.Length];

            for (var i = 0; i < files.Length; i++) worldNames[i] = Path.GetFileNameWithoutExtension(files[i]);

            return worldNames;
        }

        /// <summary>
        ///     Get all saved world configurations
        /// </summary>
        public GameConfiguration[] GetAllWorldConfigurations()
        {
            var worldNames = GetAllWorldNames();
            var configs = new GameConfiguration[worldNames.Length];

            for (var i = 0; i < worldNames.Length; i++)
            {
                var savePath = GetWorldSavePath(worldNames[i]);

                try
                {
                    var data = worldDataFileService.Load<GameSaveData>(savePath);
                    configs[i] = data.saveData;
                }
                catch (Exception e)
                {
                    Debug.LogError($"Failed to read configuration for world '{worldNames[i]}': {e.Message}");
                }
            }

            return configs;
        }

        /// <summary>
        ///     Get metadata for all saved worlds
        /// </summary>
        public WorldMetadata[] GetAllWorldMetadata()
        {
            var worldNames = GetAllWorldNames();
            var metadata = new WorldMetadata[worldNames.Length];

            for (var i = 0; i < worldNames.Length; i++)
            {
                var savePath = GetWorldSavePath(worldNames[i]);
                try
                {
                    var data = worldDataFileService.Load<GameSaveData>(savePath);

                    metadata[i] = new WorldMetadata
                    {
                        worldName = data.worldName,
                        createdDate = data.createdDate,
                        lastModifiedDate = data.lastModifiedDate,
                        playTimeSeconds = data.playTimeSeconds,
                        worldSize = data.saveData.worldSize,
                    };
                }
                catch (Exception e)
                {
                    Debug.LogError($"Failed to read metadata for world '{worldNames[i]}': {e.Message}");
                }
            }

            return metadata;
        }

        /// <summary>
        ///     Get the current world's save data
        /// </summary>
        public GameSaveData GetCurrentSaveData()
        {
            return currentSaveData;
        }

        /// <summary>
        ///     Get the current world's configuration
        /// </summary>
        [CanBeNull]
        public GameConfiguration GetGameConfig()
        {
            return currentSaveData?.saveData;
        }

        /// <summary>
        ///     Get the current world name
        /// </summary>
        public string GetCurrentWorldName()
        {
            return currentWorldName;
        }

        /// <summary>
        ///     Get formatted play time string (e.g., "2h 30m")
        /// </summary>
        public string GetFormattedPlayTime()
        {
            if (currentSaveData == null)
                return "0m";

            var totalSeconds = currentSaveData.playTimeSeconds;
            var hours = Mathf.FloorToInt(totalSeconds / 3600f);
            var minutes = Mathf.FloorToInt(totalSeconds % 3600f / 60f);

            if (hours > 0)
                return $"{hours}h {minutes}m";
            return $"{minutes}m";
        }

        /// <summary>
        ///     Set the current world name, used for continuing the most recent game from the main menu
        /// </summary>
        /// <param name="worldName"></param>
        public void SetCurrentWorldName(string worldName)
        {
            currentWorldName = worldName;
        }

        #endregion
    }
}
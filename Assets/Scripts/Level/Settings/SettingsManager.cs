using System.Collections.Generic;
using System.IO;
using System.Linq;
using AudioSystem;
using Level.Settings.Settings;
using UnityEngine;
using Utilities;

namespace Level.Settings
{
    public class SettingsManager : MonoBehaviour
    {
        private GameSettings _currentSettings;

        private IFileService _fileService;
        public static SettingsManager Instance { get; private set; }

        private static string SettingsFilePath =>
            Path.Combine(Application.persistentDataPath, "settings.json");

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);

                _fileService = new JsonFileService();
                LoadSettings();
            }
            else
            {
                Destroy(gameObject);
            }
        }

        /// <summary>
        ///     Load settings from file or create defaults
        /// </summary>
        public void LoadSettings()
        {
            if (_fileService.Exists(SettingsFilePath))
            {
                _currentSettings = _fileService.Load<GameSettings>(SettingsFilePath);

                if (_currentSettings == null)
                {
                    Debug.LogWarning("Failed to load settings, using defaults");
                    _currentSettings = GetDefaultSettings();
                }
            }
            else
            {
                _currentSettings = GetDefaultSettings();
                SaveSettings(); // Save defaults on first run
            }

            ApplyAllSettings();
        }

        /// <summary>
        ///     Save current settings to file
        /// </summary>
        public void SaveSettings()
        {
            if (_currentSettings == null)
            {
                Debug.LogError("Cannot save null settings");
                return;
            }

            _fileService.Save(_currentSettings, SettingsFilePath);
        }

        /// <summary>
        ///     Apply settings to Unity systems
        /// </summary>
        public void ApplyAllSettings()
        {
            if (_currentSettings == null) return;

            ApplyGraphicsSettings();
            ApplyAudioSettings(_currentSettings.basicAudio);
        }

        /// <summary>
        ///     Get default settings
        /// </summary>
        private GameSettings GetDefaultSettings()
        {
            return new GameSettings
            {
                graphics = new GraphicsSettings
                {
                    resolutionWidth = Screen.currentResolution.width,
                    resolutionHeight = Screen.currentResolution.height,
                    qualityLevel = QualitySettings.GetQualityLevel(),
                    fullscreen = Screen.fullScreen,
                    targetFrameRate = 60,
                    vsync = false
                },
                basicAudio = new BasicAudioSettings
                {
                    masterVolume = 100f,
                    musicVolume = 100f,
                    sfxVolume = 100f
                }
            };
        }

        /// <summary>
        ///     Reset settings to defaults
        /// </summary>
        public void ResetToDefaults()
        {
            _currentSettings = GetDefaultSettings();
            SaveSettings();
            ApplyAllSettings();
        }

        #region Getters/Setters

        public GameSettings GetSettings()
        {
            return _currentSettings;
        }

        public GraphicsSettings GetGraphicsSettings()
        {
            return _currentSettings.graphics;
        }

        public BasicAudioSettings GetAudioSettings()
        {
            return _currentSettings.basicAudio;
        }

        private void ApplyGraphicsSettings()
        {
            //Resolution
            Screen.SetResolution(
                _currentSettings.graphics.resolutionWidth,
                _currentSettings.graphics.resolutionHeight,
                _currentSettings.graphics.fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed
            );

            //Graphics Quality
            QualitySettings.SetQualityLevel(_currentSettings.graphics.qualityLevel, true);

            //Vsync and Framerate
            QualitySettings.vSyncCount = _currentSettings.graphics.vsync ? 1 : 0;
            Application.targetFrameRate =
                _currentSettings.graphics.vsync ? -1 : _currentSettings.graphics.targetFrameRate;
        }

        public void ApplyAudioSettings(BasicAudioSettings audioSettings)
        {
            _currentSettings.basicAudio = audioSettings;

            AudioListener.volume = audioSettings.masterVolume / 100f;

            if (AudioManager.Instance != null)
            {
                //TODO: REMOVE ONCE SETTINGS HAS BEEN IMPLEMENTED
                return;
                AudioManager.Instance.SetMusicVolume(audioSettings.musicVolume);
                AudioManager.Instance.SetSFXVolume(audioSettings.sfxVolume);
            }
        }

        public List<Resolution> GetSupportedResolutions()
        {
            return Screen.resolutions
                .Where(r => r.width >= 1280) // Minimum supported
                .GroupBy(r => new { r.width, r.height })
                .Select(g => g.OrderByDescending(r => r.width * r.height).First())
                .ToList();
        }

        #endregion
    }
}
using System;
using System.Collections.Generic;
using System.IO;
using JetBrains.Annotations;
using Level.Settings;
using Level.Settings.Settings;
using UI_Toolkit.Common.Components.Button.UI.Common.Components;
using UI;
using UI.Enums;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace UI_Toolkit.SettingsMenu
{
    public class SettingsMenu : MonoBehaviour, IUnityUI
    {
        private BasicAudioSettings _audioSettings = new();

        private List<Resolution> _availableResolutions;
        private GraphicsSettings _graphicsSettings = new();
        private UIDocument _uiDocument;

        //EVENTS
        public event Action<EGameUIState> OnContinue;
        public event Action<EGameUIState> OnExit;

        public void ExitBtnClicked()
        {
            Debug.Log("Back Btn Pressed");
            OnExit?.Invoke(EGameUIState.MainMenu);
        }

        public void Show()
        {
            Time.timeScale = 0f;
            _rootVisualElement.style.display = DisplayStyle.Flex;
        }

        public void Hide()
        {
            Time.timeScale = 1f;
            _rootVisualElement.style.display = DisplayStyle.None;
        }


        private void PopulateResolutionDropdown()
        {
            _resolutionDropdown.choices.Clear();

            foreach (var res in _availableResolutions) _resolutionDropdown.choices.Add($"{res.width} x {res.height}");

            // Set current resolution as selected
            var currentIndex = _availableResolutions.FindIndex(r =>
                r.width == Screen.width && r.height == Screen.height);

            _resolutionDropdown.index = currentIndex >= 0 ? currentIndex : 0;
        }

        private void PopulateQualityDropdown()
        {
            var qualityNames = QualitySettings.names;
            _qualityDropdown.choices = new List<string>(qualityNames);
            _qualityDropdown.index = QualitySettings.GetQualityLevel();
        }

        private void SetupTabs()
        {
            var tabs = new[] { "Graphics", "Audio" };
            
            // hide the advanced tab by default
            var tabBtn = _rootVisualElement.Q<Button>($"AdvancedTab");
            tabBtn.style.display = DisplayStyle.None;
            
            //if we are on the main menu scene the tab
            if (mainMenuScene != null && SceneManager.GetActiveScene().name == mainMenuScene)
            {
                tabBtn.style.display = DisplayStyle.Flex;
                tabs[^1] = "Advanced";
            }
            
            foreach (var tabName in tabs)
            {
                var button = _rootVisualElement.Q<Button>($"{tabName}Tab");
                var content = _rootVisualElement.Q<VisualElement>($"{tabName}Content");

                button.clicked += () => SwitchTab(tabName);
            }
        }

        private void SwitchTab(string tabName)
        {
            // Deactivate all tabs
            var allTabs = _rootVisualElement.Query<Button>(className: "tab-button").ToList();
            var allPanels = _rootVisualElement.Query<VisualElement>(className: "tab-panel").ToList();

            foreach (var tab in allTabs)
                tab.RemoveFromClassList("tab-active");

            foreach (var panel in allPanels)
                panel.RemoveFromClassList("tab-active");

            // Activate selected tab
            _rootVisualElement.Q<Button>($"{tabName}Tab").AddToClassList("tab-active");
            _rootVisualElement.Q<VisualElement>($"{tabName}Content").AddToClassList("tab-active");
        }

        private void EscapePressed(KeyDownEvent evt)
        {
            if (evt.keyCode == KeyCode.Escape)
                OnExit?.Invoke(EGameUIState.MainMenu);
        }

        private void SaveBtnClicked()
        {
            SettingsManager.Instance.SaveSettings();
            SettingsManager.Instance.ApplyAllSettings();
        }
        
        private void ClearAllData()
        {
            try
            {
                var dir = new DirectoryInfo(Application.persistentDataPath);
                dir.Attributes = dir.Attributes & ~FileAttributes.ReadOnly;
                dir.Delete(true);
            }
            catch (IOException ex)
            {
                Debug.LogError(ex);
            }
            finally
            {
#if UNITY_EDITOR
                EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
            }
        }

        #region Names

        //BUTTON NAMES
        private readonly string backButtonName = "BackButton";
        private readonly string saveButtonName = "SaveButton";
        private readonly string clearDataButtonName = "ClearDataButton";

        //DROPDOWN NAMES
        private readonly string resolutionDropdownName = "ResolutionDropdown";
        private readonly string qualityDropdownName = "QualityDropdown";

        //SLIDER NAMES
        private readonly string masterVolumeSliderName = "MasterVolumeSlider";
        private readonly string musicVolumeSliderName = "MusicVolumeSlider";
        private readonly string sFXVolumeSliderName = "SFXVolumeSlider";

        //TOGGLE NAMES
        private readonly string fullscreenToggleName = "FullscreenToggle";
        private readonly string vsyncToggleName = "VsyncToggle";

        #endregion

        #region Elements

        //BUTTONS
        private MenuButton _backBtn;
        private MenuButton _saveBtn;
        private MenuButton _clearDataBtn;

        //DROPDOWNS
        private DropdownField _resolutionDropdown;
        private DropdownField _qualityDropdown;

        //SLIDERS
        private Slider _masterVolumeSlider;
        private Slider _musicVolumeSlider;
        private Slider _sFXVolumeSlider;

        //TOGGLES
        private Toggle _fullscreenToggle;
        private Toggle _vsyncToggle;

        //ROOT
        private VisualElement _rootVisualElement;
        [CanBeNull] [SerializeField] private SceneField mainMenuScene;

        #endregion
        
        #region Lifecycle

        // Start is called once before the first execution of Update after the MonoBehaviour is created
        private void Awake()
        {
            _availableResolutions = SettingsManager.Instance.GetSupportedResolutions();

            _uiDocument = GetComponent<UIDocument>();
            _rootVisualElement = _uiDocument.rootVisualElement;

            // Enable focus and set focusable
            _rootVisualElement.focusable = true;
            _rootVisualElement.Focus();

            #region Query

            //Buttons
            _backBtn = new MenuButton(_rootVisualElement.Q<Button>(backButtonName));
            _saveBtn = new MenuButton(_rootVisualElement.Q<Button>(saveButtonName));
            _clearDataBtn = new MenuButton(_rootVisualElement.Q<Button>(clearDataButtonName));

            //Dropdowns
            _resolutionDropdown = _rootVisualElement.Q<DropdownField>(resolutionDropdownName);
            _qualityDropdown = _rootVisualElement.Q<DropdownField>(qualityDropdownName);

            //Sliders
            _masterVolumeSlider = _rootVisualElement.Q<Slider>(masterVolumeSliderName);
            _musicVolumeSlider = _rootVisualElement.Q<Slider>(musicVolumeSliderName);
            _sFXVolumeSlider = _rootVisualElement.Q<Slider>(sFXVolumeSliderName);

            //Toggles
            _fullscreenToggle = _rootVisualElement.Q<Toggle>(fullscreenToggleName);
            _vsyncToggle = _rootVisualElement.Q<Toggle>(vsyncToggleName);

            #endregion

            #region Event Register

            //Dropdown events
            _resolutionDropdown.RegisterValueChangedCallback(evt =>
            {
                var index = _resolutionDropdown.index;
                var selected = _availableResolutions[index];

                _graphicsSettings.resolutionWidth = selected.width;
                _graphicsSettings.resolutionHeight = selected.height;
            });

            _qualityDropdown.RegisterValueChangedCallback(evt =>
            {
                _graphicsSettings.qualityLevel = _qualityDropdown.index;
            });


            //Slider events
            _masterVolumeSlider.RegisterCallback<ChangeEvent<float>>(evt =>
            {
                _audioSettings.masterVolume = evt.newValue;
                SettingsManager.Instance.ApplyAudioSettings(_audioSettings);
            });

            _musicVolumeSlider.RegisterCallback<ChangeEvent<float>>(evt =>
            {
                _audioSettings.musicVolume = evt.newValue;
                SettingsManager.Instance.ApplyAudioSettings(_audioSettings);
            });

            _sFXVolumeSlider.RegisterCallback<ChangeEvent<float>>(evt =>
            {
                _audioSettings.sfxVolume = evt.newValue;
                SettingsManager.Instance.ApplyAudioSettings(_audioSettings);
            });

            //Toggle Events
            _fullscreenToggle.RegisterCallback<ChangeEvent<bool>>(evt =>
            {
                _graphicsSettings.fullscreen = evt.newValue;
            });

            _vsyncToggle.RegisterCallback<ChangeEvent<bool>>(evt => { _graphicsSettings.vsync = evt.newValue; });

            #endregion

            PopulateResolutionDropdown();
            PopulateQualityDropdown();

            //Set values from the settings save file
            _audioSettings = SettingsManager.Instance.GetAudioSettings();
            _graphicsSettings = SettingsManager.Instance.GetGraphicsSettings();

            //get index based on width and height
            var index = _availableResolutions.FindIndex(r =>
                r.width == _graphicsSettings.resolutionWidth && r.height == _graphicsSettings.resolutionHeight);

            _resolutionDropdown.index = index != -1 ? index : 0;
            _qualityDropdown.index = Mathf.Clamp(_graphicsSettings.qualityLevel, 0, QualitySettings.names.Length - 1);
            ;

            _masterVolumeSlider.value = _audioSettings.masterVolume;
            _musicVolumeSlider.value = _audioSettings.musicVolume;
            _sFXVolumeSlider.value = _audioSettings.sfxVolume;
        }

        private void Start()
        {
            SetupTabs();
        }

        private void OnEnable()
        {
            _backBtn.OnClicked += ExitBtnClicked;
            _backBtn.RegisterCallbacks();

            _saveBtn.OnClicked += SaveBtnClicked;
            _saveBtn.RegisterCallbacks();

            _clearDataBtn.OnClicked += ClearAllData;
            _clearDataBtn.RegisterCallbacks();
            
            _rootVisualElement.RegisterCallback<KeyDownEvent>(EscapePressed);
        }

        private void OnDisable()
        {
            _backBtn.OnClicked -= ExitBtnClicked;
            _backBtn.UnregisterCallbacks();

            _saveBtn.OnClicked += SaveBtnClicked;
            _saveBtn.RegisterCallbacks();

            _rootVisualElement.UnregisterCallback<KeyDownEvent>(EscapePressed);
        }
        
        #endregion
    }
}
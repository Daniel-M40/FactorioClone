using System;
using Level.World;
using UI_Toolkit.Common.Components.Button.UI.Common.Components;
using UI;
using UI.Enums;
using UnityEngine;
using UnityEngine.UIElements;

namespace UI_Toolkit.PauseMenuUI
{
    public class PauseMenuUI : MonoBehaviour, IUnityUI
    {
        private readonly string _mainMenuButtonName = "MainMenuButton";

        private readonly string _resumeButtonName = "ResumeButton";
        private readonly string _settingsButtonName = "SettingsButton";
        private MenuButton _mainMenuBtn;

        private MenuButton _resumeBtn;
        private VisualElement _rootVisualElement;
        private MenuButton _settingsBtn;
        private UIDocument _uiDocument;

        //EVENTS
        public event Action<EGameUIState> OnContinue;
        public event Action<EGameUIState> OnExit;
        public event Action<EGameUIState> OnMainMenuBtnPressed;
        public event Action<EGameUIState> OnSettingsBtnPressed;
        
        // Start is called once before the first execution of Update after the MonoBehaviour is created
        private void Awake()
        {
            _uiDocument = GetComponent<UIDocument>();
            _rootVisualElement = _uiDocument.rootVisualElement;

            // Enable focus and set focusable
            _rootVisualElement.focusable = true;
            _rootVisualElement.Focus();

            _resumeBtn = new MenuButton(_rootVisualElement.Q<Button>(_resumeButtonName));
            _settingsBtn = new MenuButton(_rootVisualElement.Q<Button>(_settingsButtonName));
            _mainMenuBtn = new MenuButton(_rootVisualElement.Q<Button>(_mainMenuButtonName));
        }

        private void OnEnable()
        {
            _resumeBtn.OnClicked += ExitBtnClicked;
            _settingsBtn.OnClicked += OnSettingsBtnOnClick;
            _mainMenuBtn.OnClicked += OnMainMenuBtnOnClick;

            _resumeBtn.RegisterCallbacks();
            _settingsBtn.RegisterCallbacks();
            _mainMenuBtn.RegisterCallbacks();

            _rootVisualElement.RegisterCallback<KeyDownEvent>(EscapePressed);
        }

        private void OnDisable()
        {
            _resumeBtn.OnClicked -= ExitBtnClicked;
            _settingsBtn.OnClicked -= OnSettingsBtnOnClick;
            _mainMenuBtn.OnClicked -= OnMainMenuBtnOnClick;

            _resumeBtn.UnregisterCallbacks();
            _settingsBtn.UnregisterCallbacks();
            _mainMenuBtn.UnregisterCallbacks();

            _rootVisualElement.UnregisterCallback<KeyDownEvent>(EscapePressed);
        }



        public void ExitBtnClicked()
        {
            Debug.Log("Resume Pressed");
            OnContinue?.Invoke(EGameUIState.HUD);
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



        private void EscapePressed(KeyDownEvent evt)
        {
            if (evt.keyCode == KeyCode.Escape)
                OnExit?.Invoke(EGameUIState.HUD);
        }

        private void OnMainMenuBtnOnClick()
        {
            Debug.Log("Main Menu Pressed");

            //Update world meta data
            GameConfigManager.Instance?.SaveCurrentWorld();

            OnMainMenuBtnPressed?.Invoke(EGameUIState.MainMenu);
        }

        private void OnSettingsBtnOnClick()
        {
            Debug.Log("Settings Pressed");
            OnSettingsBtnPressed?.Invoke(EGameUIState.Settings);
        }
    }
}
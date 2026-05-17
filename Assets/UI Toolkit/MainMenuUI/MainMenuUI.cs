using System;
using UI;
using UI.Enums;
using UI_Toolkit.Common.Components.Button.UI.Common.Components;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace UI_Toolkit.MainMenuUI
{
    public class MainMenuUI : MonoBehaviour, IUnityUI
    {
        [SerializeField] private UIDocument uiDocument;
        [SerializeField] private string gameSceneName = "MainGame";

        private VisualElement _rootVisualElement;
        private MenuButton _startBtn;
        private MenuButton _settingsBtn;
        private MenuButton _quitBtn;

        public event Action<EGameUIState> OnExit;
        public event Action OnStartGame;
        public event Action<EGameUIState> OnSettingsPressed;

        private void Awake()
        {
            if (uiDocument == null)
                uiDocument = GetComponent<UIDocument>();

            _rootVisualElement = uiDocument.rootVisualElement;

            _startBtn = new MenuButton(_rootVisualElement.Q<Button>("StartButton"));
            _settingsBtn = new MenuButton(_rootVisualElement.Q<Button>("SettingsButton"));
            _quitBtn = new MenuButton(_rootVisualElement.Q<Button>("QuitButton"));
        }

        private void OnEnable()
        {
            _startBtn.OnClicked += OnStartClicked;
            _settingsBtn.OnClicked += OnSettingsClicked;
            _quitBtn.OnClicked += OnQuitClicked;

            _startBtn.RegisterCallbacks();
            _settingsBtn.RegisterCallbacks();
            _quitBtn.RegisterCallbacks();
        }

        private void OnDisable()
        {
            _startBtn.OnClicked -= OnStartClicked;
            _settingsBtn.OnClicked -= OnSettingsClicked;
            _quitBtn.OnClicked -= OnQuitClicked;

            _startBtn.UnregisterCallbacks();
            _settingsBtn.UnregisterCallbacks();
            _quitBtn.UnregisterCallbacks();
        }

        private void OnStartClicked()
        {
            Debug.Log("Start Game Pressed");
            OnStartGame?.Invoke();
            SceneManager.LoadScene(gameSceneName);
        }

        private void OnSettingsClicked()
        {
            Debug.Log("Settings Pressed");
            OnSettingsPressed?.Invoke(EGameUIState.Settings);
        }

        private void OnQuitClicked()
        {
            Debug.Log("Quit Pressed");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public void ExitBtnClicked()
        {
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
    }
}

using UI;
using UI.Enums;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace UI_Toolkit.Controllers
{
    public class MainMenuController : MonoBehaviour
    {
        [SerializeField] private MainMenuUI.MainMenuUI mainMenuUI;
        [SerializeField] private SettingsMenu.SettingsMenu settingsMenu;

        [SerializeField] private SceneField mainGameScene;

        private void Start()
        {
            if (UnityUIManager.Instance == null) Debug.LogError($"{nameof(UnityUIManager)} not found");

            // Register this scene's menus
            UnityUIManager.Instance.RegisterMenu(EGameUIState.MainMenu, mainMenuUI);
            UnityUIManager.Instance.RegisterMenu(EGameUIState.Settings, settingsMenu);

            // Subscribe to events
            mainMenuUI.OnStartGame += () => { SceneManager.LoadScene(mainGameScene); };
            mainMenuUI.OnExit += UnityUIManager.Instance.ShowMenu;
            mainMenuUI.OnSettingsPressed += UnityUIManager.Instance.ShowMenu;

            settingsMenu.OnContinue += UnityUIManager.Instance.ShowMenu;
            settingsMenu.OnExit += _ => UnityUIManager.Instance.ShowMenu(EGameUIState.MainMenu);
            
            UnityUIManager.Instance.ShowMenu(EGameUIState.MainMenu);
        }

        private void OnDestroy()
        {
            // Unsubscribe events
            mainMenuUI.OnExit -= UnityUIManager.Instance.ShowMenu;

            settingsMenu.OnContinue -= UnityUIManager.Instance.ShowMenu;

            mainMenuUI.OnExit -= UnityUIManager.Instance.ShowMenu;

            UnityUIManager.Instance.UnregisterMenusForState(EGameUIState.MainMenu);
            UnityUIManager.Instance.UnregisterMenusForState(EGameUIState.Settings);
        }
    }
}
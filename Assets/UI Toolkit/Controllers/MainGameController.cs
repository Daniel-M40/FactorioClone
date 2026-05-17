using System.Collections.Generic;
using UI_Toolkit.MainGameUI;
using UI;
using UI.Enums;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace UI_Toolkit.Controllers
{
    public class MainGameController : MonoBehaviour
    {
        [SerializeField] private MainGameMenu mainGameUI;
        [SerializeField] private LoadingScreenUI.LoadingScreenUI loadingScreen;
        
        private void Start()
        {
            if (UnityUIManager.Instance == null) Debug.LogError($"{nameof(UnityUIManager)} not found");

            // Register this scene's menus
            UnityUIManager.Instance.RegisterMenu(EGameUIState.HUD, mainGameUI);


            //MAIN GAME
            mainGameUI.OnContinue += UnityUIManager.Instance.ShowMenu;
            mainGameUI.OnExit += UnityUIManager.Instance.ShowMenu;
      
            //when this scene loads show the loading screen
            UnityUIManager.Instance.ShowMenu(EGameUIState.HUD);
        }

        
        private void OnDestroy()
        {
            // Unsubscribe events
            
            //MAIN GAME
            mainGameUI.OnContinue -= UnityUIManager.Instance.ShowMenu;
            mainGameUI.OnExit -= UnityUIManager.Instance.ShowMenu;
  
            //UNREGISTER FROM UI MANAGER
            UnityUIManager.Instance.UnregisterMenusForState(EGameUIState.HUD);
        }
    }
}
using System.Collections.Generic;
using System.Linq;
using UI.Enums;
using UnityEngine;

namespace UI
{
    public class UnityUIManager : MonoBehaviour
    {
        public static UnityUIManager Instance { get; private set; }
    
        private Dictionary<EGameUIState, IUnityUI[]> _registeredMenus = new();
        private EGameUIState _currentState;
    
        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
        
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
    
        public void RegisterMenu(EGameUIState state, params IUnityUI[] menus)
        {
            if (!_registeredMenus.ContainsKey(state))
                _registeredMenus[state] = menus;
            else
                _registeredMenus[state] = _registeredMenus[state].Concat(menus).ToArray();
        }
    
        public void UnregisterMenusForState(EGameUIState state)
        {
            _registeredMenus.Remove(state);
        }
    
        public void ShowMenu(EGameUIState state)
        {
            // Hide all
            foreach (var menus in _registeredMenus.Values)
            foreach (var menu in menus)
                menu.Hide();
        
            // Show target
            if (_registeredMenus.TryGetValue(state, out var targetMenus))
                foreach (var menu in targetMenus)
                    menu.Show();
        
            _currentState = state;
        }
    }
}
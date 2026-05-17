using System;
using System.Collections.Generic;
using Building;
using Machines.Behaviour;
using UI_Toolkit.MainGameUI.MachineToolbarUI;
using UI_Toolkit.MainGameUI.UpgradeMenuUI;
using UI;
using UI.Enums;
using Machines.Data;
using UI_Toolkit.MainGameUI.RecipePanelUI;
using UI_Toolkit.MainGameUI.StatisticsPanelUI;
using UnityEngine;
using UnityEngine.UIElements;
using Utilities;

namespace UI_Toolkit.MainGameUI
{
    public class MainGameMenu : MonoBehaviour, IUnityUI
    {
        [SerializeField] private UIDocument uiDocument;
        private VisualElement _rootVisualElement;

        [Header("Templates")]
        [SerializeField] private VisualTreeAsset upgradeTemplate;
        [SerializeField] private VisualTreeAsset statsTemplate;
        [SerializeField] private VisualTreeAsset recipeTemplate;

        [Header("Recipe Data")]
        [SerializeField] private List<RecipeHandler> recipeHandlers;

        //-------------------
        // ELEMENT NAMES
        //-------------------
        private const string TimerLabelName = "TimerLabel";

        //-------------------
        // VISUAL ELEMENTS
        //-------------------
        private Label _timerLabel;

        //-------------------
        // TIMER
        //-------------------
        private StopwatchTimer _gameTimer;

        //-------------------
        // PANELS
        //-------------------
        private UpgradePanel _upgradePanel;
        private MachineToolbar _machineToolbar;
        private StatisticsPanel _statsPanel;
        private RecipePanel _recipePanel;

        //-------------------
        // EVENTS
        //-------------------
        public event Action<EGameUIState> OnContinue;
        public event Action<EGameUIState> OnExit;

        #region Lifecycle

        void Awake()
        {
            var root = GetComponent<UIDocument>();

            if (uiDocument == null)
            {
                Debug.LogError($"{nameof(MainGameMenu)}: No UIDocument assigned!");
                return;
            }

            _rootVisualElement = root.rootVisualElement;

            _timerLabel = _rootVisualElement.Q<Label>(TimerLabelName);

            // Initialise timer
            _gameTimer = new StopwatchTimer();
            _gameTimer.Start();

            // Enable focus and set focusable
            _rootVisualElement.focusable = true;
            _rootVisualElement.Focus();
        }

        private void Start()
        {
            // Initialise upgrade panel
            upgradeTemplate.CloneTree(_rootVisualElement);
            _upgradePanel = new UpgradePanel(_rootVisualElement);
            _upgradePanel.Build();

            // Initialise statistics panel
            statsTemplate.CloneTree(_rootVisualElement);
            _statsPanel = new StatisticsPanel(_rootVisualElement, _gameTimer);

            // Initialise recipe panel
            var allRecipes = new List<RecipeData>();
            foreach (var handler in recipeHandlers)
                allRecipes.AddRange(handler.AllRecipes);

            recipeTemplate.CloneTree(_rootVisualElement);
            _recipePanel = new RecipePanel(_rootVisualElement);
            _recipePanel.Build(allRecipes);

            // Initialise toolbar 
            _machineToolbar = new MachineToolbar(_rootVisualElement);
            _machineToolbar.Build(BuildManager.Instance?.AvailableMachines);

            if (BuildManager.Instance != null)
                BuildManager.Instance.OnMachineSelected += _machineToolbar.SelectSlot;

            // Subscribe to real-time updates
            if (UpgradeSystem.UpgradeManager.Instance != null)
                UpgradeSystem.UpgradeManager.Instance.OnUpgradesChanged += _upgradePanel.Refresh;

            if (Statistics.StatisticsManager.Instance != null)
                Statistics.StatisticsManager.Instance.OnStatisticsChanged += _statsPanel.Refresh;
        }

        private void OnEnable()
        {
            _rootVisualElement?.RegisterCallback<KeyDownEvent>(OnKeyDown);
        }

        private void OnDisable()
        {
            _rootVisualElement?.UnregisterCallback<KeyDownEvent>(OnKeyDown);
        }

        private void OnDestroy()
        {
            if (BuildManager.Instance != null)
                BuildManager.Instance.OnMachineSelected -= _machineToolbar.SelectSlot;

            if (UpgradeSystem.UpgradeManager.Instance != null)
                UpgradeSystem.UpgradeManager.Instance.OnUpgradesChanged -= _upgradePanel.Refresh;

            if (Statistics.StatisticsManager.Instance != null)
                Statistics.StatisticsManager.Instance.OnStatisticsChanged -= _statsPanel.Refresh;
        }

        void FixedUpdate()
        {
            if (_gameTimer != null && _gameTimer.IsRunning)
            {
                _gameTimer.Tick(Time.deltaTime);
                UpdateTimerDisplay();
            }
        }

        #endregion

        #region Display

        private void UpdateTimerDisplay()
        {
            if (_timerLabel == null) return;

            float totalSeconds = _gameTimer.GetTime();
            int minutes = Mathf.FloorToInt(totalSeconds / 60f);
            int seconds = Mathf.FloorToInt(totalSeconds % 60f);
            _timerLabel.text = $"{minutes:00}:{seconds:00}";
        }

        #endregion

        #region UI Events

        private void OnKeyDown(KeyDownEvent evt)
        {
            if (evt.keyCode == KeyCode.Escape) ExitBtnClicked();
        }

        public void ExitBtnClicked()
        {
            OnExit?.Invoke(EGameUIState.PauseMenu);
        }

        #endregion

        public void Show()
        {
            _rootVisualElement.style.display = DisplayStyle.Flex;
        }

        public void Hide()
        {
            _rootVisualElement.style.display = DisplayStyle.None;
        }
    }
}
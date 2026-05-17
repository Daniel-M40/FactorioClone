using Statistics;
using UnityEngine;
using UnityEngine.UIElements;
using Utilities;

namespace UI_Toolkit.MainGameUI.StatisticsPanelUI
{
    public class StatisticsPanel
    {
        private readonly VisualElement _panel;
        private readonly Label _timePlayed;
        private readonly VisualElement _producedContainer;
        private readonly VisualElement _deliveredContainer;

        private bool _isVisible;
        private StopwatchTimer _gameTimer;

        public StatisticsPanel(VisualElement root, StopwatchTimer gameTimer)
        {
            _panel = root.Q<VisualElement>("StatsPanel");
            _timePlayed = root.Q<Label>("StatsTimePlayed");
            _producedContainer = root.Q<VisualElement>("StatsProducedContainer");
            _deliveredContainer = root.Q<VisualElement>("StatsDeliveredContainer");
            _gameTimer = gameTimer;
            _panel.style.display = DisplayStyle.None;

            var toggleBtn = root.Q<Button>("StatsToggleBtn");
            toggleBtn.clicked += Toggle;
        }

        public void Toggle()
        {
            _isVisible = !_isVisible;
            _panel.style.display = _isVisible ? DisplayStyle.Flex : DisplayStyle.None;
            if (_isVisible) Refresh();
        }

        public void Refresh()
        {
            if (!_isVisible) return;
            
            var manager = StatisticsManager.Instance;
            if (manager == null) return;

            float totalSeconds = _gameTimer.GetTime();
            int minutes = Mathf.FloorToInt(totalSeconds / 60f);
            int seconds = Mathf.FloorToInt(totalSeconds % 60f);
            _timePlayed.text = $"Time Played: {minutes:00}:{seconds:00}";

            _producedContainer.Clear();
            foreach (var kvp in manager.AllProduced)
            {
                var row = CreateStatRow(kvp.Key.name, kvp.Value);
                _producedContainer.Add(row);
            }

            _deliveredContainer.Clear();
            foreach (var kvp in manager.AllDelivered)
            {
                var row = CreateStatRow(kvp.Key.name, kvp.Value);
                _deliveredContainer.Add(row);
            }
        }

        private VisualElement CreateStatRow(string itemName, int count)
        {
            var row = new VisualElement();
            row.AddToClassList("stats-row");

            var nameLabel = new Label(itemName);
            nameLabel.AddToClassList("stats-item-name");

            var countLabel = new Label(count.ToString());
            countLabel.AddToClassList("stats-item-count");

            row.Add(nameLabel);
            row.Add(countLabel);
            return row;
        }
    }
}
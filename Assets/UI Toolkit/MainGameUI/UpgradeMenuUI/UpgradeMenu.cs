using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using UpgradeSystem;
using UpgradeSystem.Data;

namespace UI_Toolkit.MainGameUI.UpgradeMenuUI
{
    public class UpgradePanel
    {
        private readonly VisualElement _panel;
        private readonly VisualElement _rowContainer;
        private readonly List<UpgradeRowElements> _rows = new();

        private bool _isVisible;

        private struct UpgradeRowElements
        {
            public UpgradeData upgradeData;
            public VisualElement container;
            public Label tierLabel;
            public Label multiplierLabel;
            public VisualElement requirementsContainer;
        }

        public UpgradePanel(VisualElement root)
        {
            _panel = root.Q<VisualElement>("UpgradePanel");
            _rowContainer = root.Q<VisualElement>("UpgradeRowContainer");
            _panel.style.display = DisplayStyle.None;

            var toggleBtn = root.Q<Button>("UpgradeToggleBtn");
            toggleBtn.clicked += Toggle;
        }

        public void Build()
        {
            var manager = UpgradeManager.Instance;
            if (manager == null) return;

            _rows.Clear();
            _rowContainer.Clear();

            var upgradesList = manager.AllUpgrades
                .OrderBy(x => manager.GetCurrentTierIndex(x))
                .ToList();

            foreach (var upgrade in upgradesList)
            {
                var row = CreateUpgradeRow(upgrade);
                _rows.Add(row);
            }
        }

        public void Refresh()
        {
            var manager = UpgradeManager.Instance;
            if (manager == null) return;

            for (int i = 0; i < _rows.Count; i++)
            {
                var row = _rows[i];
                var upgrade = row.upgradeData;
                int currentTier = manager.GetCurrentTierIndex(upgrade);
                int totalTiers = upgrade.tiers.Count;
                bool maxed = currentTier >= totalTiers;
                bool hubGated = !maxed && manager.IsNextTierHubGated(upgrade);

                row.container.style.display = hubGated ? DisplayStyle.None : DisplayStyle.Flex;

                if (hubGated) continue;

                row.tierLabel.text = maxed
                    ? $"Tier {totalTiers}/{totalTiers} (MAX)"
                    : $"Tier {currentTier}/{totalTiers}";

                float mult = manager.GetMultiplier(upgrade.category);
                row.multiplierLabel.text = $"x{mult:F1} speed";

                row.requirementsContainer.Clear();

                if (!maxed)
                {
                    var nextTier = manager.GetNextTier(upgrade);
                    if (nextTier.HasValue)
                    {
                        foreach (var req in nextTier.Value.requirements)
                        {
                            int delivered = manager.GetDeliveryCount(req.item);
                            float progress = Mathf.Clamp01((float)delivered / req.requiredDeliveries);

                            var barRow = new VisualElement();
                            barRow.AddToClassList("req-row");

                            var itemLabel = new Label(req.item.name);
                            itemLabel.AddToClassList("req-item-label");

                            var barBg = new VisualElement();
                            barBg.AddToClassList("req-bar-bg");

                            var barFill = new VisualElement();
                            barFill.AddToClassList("req-bar-fill");
                            barFill.style.width = new Length(progress * 100, LengthUnit.Percent);
                            barBg.Add(barFill);

                            var countLabel = new Label($"{delivered}/{req.requiredDeliveries}");
                            countLabel.AddToClassList("req-count-label");

                            barRow.Add(itemLabel);
                            barRow.Add(barBg);
                            barRow.Add(countLabel);
                            row.requirementsContainer.Add(barRow);
                        }
                    }
                }
            }
        }

        public void Toggle()
        {
            _isVisible = !_isVisible;
            _panel.style.display = _isVisible ? DisplayStyle.Flex : DisplayStyle.None;
            if (_isVisible) Refresh();
        }

        private UpgradeRowElements CreateUpgradeRow(UpgradeData upgrade)
        {
            var container = new VisualElement();
            container.AddToClassList("upgrade-row");

            var header = new VisualElement();
            header.AddToClassList("upgrade-row-header");

            var nameLabel = new Label(upgrade.upgradeName);
            nameLabel.AddToClassList("upgrade-name");

            var tierLabel = new Label();
            tierLabel.AddToClassList("upgrade-tier");

            header.Add(nameLabel);
            header.Add(tierLabel);
            container.Add(header);

            var multiplierLabel = new Label();
            multiplierLabel.AddToClassList("upgrade-multiplier");
            container.Add(multiplierLabel);

            var reqContainer = new VisualElement();
            reqContainer.AddToClassList("upgrade-requirements");
            container.Add(reqContainer);

            _rowContainer.Add(container);

            return new UpgradeRowElements
            {
                upgradeData = upgrade,
                container = container,
                tierLabel = tierLabel,
                multiplierLabel = multiplierLabel,
                requirementsContainer = reqContainer
            };
        }
    }
}
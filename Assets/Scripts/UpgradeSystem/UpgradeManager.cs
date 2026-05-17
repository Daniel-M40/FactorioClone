using System.Collections.Generic;
using EasyButtons;
using GameResources.Factory;
using UpgradeSystem.Data;
using UnityEngine;

namespace UpgradeSystem
{
    public class UpgradeManager : MonoBehaviour
    {
        public static UpgradeManager Instance { get; private set; }

        [SerializeField] private List<UpgradeData> allUpgrades;
        public IReadOnlyList<UpgradeData> AllUpgrades => allUpgrades;

        /// <summary>
        /// Current Hub tier (0 = no hub upgrades completed). Drives gating for all other upgrades.
        /// </summary>
        public int CurrentHubTier { get; private set; }

        // Delivery counts per item type
        private readonly Dictionary<FactoryItemData, int> _deliveryCounts = new();

        // Cached current multiplier per category
        private readonly Dictionary<EUpgradeCategory, float> _currentMultipliers = new();

        public event System.Action OnUpgradesChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            foreach (EUpgradeCategory cat in System.Enum.GetValues(typeof(EUpgradeCategory)))
                _currentMultipliers[cat] = 1f;
        }

        /// <summary>
        /// Called by Hub when an item is delivered.
        /// </summary>
        public void RecordDelivery(FactoryItemData itemData, int amount = 1)
        {
            _deliveryCounts.TryGetValue(itemData, out int current);
            _deliveryCounts[itemData] = current + amount;

            RecalculateAll();
        }

        public float GetMultiplier(EUpgradeCategory category)
        {
            return _currentMultipliers.TryGetValue(category, out float mult) ? mult : 1f;
        }

        public int GetDeliveryCount(FactoryItemData itemData)
        {
            return _deliveryCounts.TryGetValue(itemData, out int count) ? count : 0;
        }

        /// <summary>
        /// Returns the next tier info for a given upgrade, or null if maxed or hub-gated.
        /// </summary>
        public EUpgradeTier? GetNextTier(UpgradeData upgrade)
        {
            for (int i = 0; i < upgrade.tiers.Count; i++)
            {
                if (!IsTierMet(upgrade.tiers[i]))
                    return upgrade.tiers[i];
            }
            return null;
        }

        /// <summary>
        /// Returns how many tiers have been completed for a given upgrade.
        /// </summary>
        public int GetCurrentTierIndex(UpgradeData upgrade)
        {
            for (int i = 0; i < upgrade.tiers.Count; i++)
            {
                if (!IsTierMet(upgrade.tiers[i]))
                    return i;
            }
            return upgrade.tiers.Count;
        }

        /// <summary>
        /// Returns true if the next tier exists but is blocked by hub tier gating.
        /// </summary>
        public bool IsNextTierHubGated(UpgradeData upgrade)
        {
            var next = GetNextTier(upgrade);
            if (!next.HasValue) return false;
            return next.Value.requiredHubTier > CurrentHubTier;
        }

        /// <summary>
        /// Returns the required hub tier for the next upgrade tier, or 0 if not gated.
        /// </summary>
        public int GetNextTierRequiredHubTier(UpgradeData upgrade)
        {
            var next = GetNextTier(upgrade);
            return next?.requiredHubTier ?? 0;
        }

        private bool IsTierMet(EUpgradeTier tier)
        {
            // Hub gate check — non-hub upgrades require the hub to be at the right level
            if (tier.requiredHubTier > CurrentHubTier)
                return false;

            for (int r = 0; r < tier.requirements.Count; r++)
            {
                var req = tier.requirements[r];
                if (GetDeliveryCount(req.item) < req.requiredDeliveries)
                    return false;
            }
            return true;
        }

        private void RecalculateAll()
        {
            // Hub tier must be calculated first since it gates everything else
            CurrentHubTier = CalculateHubTier();

            // Reset all to base
            foreach (EUpgradeCategory cat in System.Enum.GetValues(typeof(EUpgradeCategory)))
                _currentMultipliers[cat] = 1f;

            for (int i = 0; i < allUpgrades.Count; i++)
            {
                var upgrade = allUpgrades[i];
                float best = 1f;

                for (int t = 0; t < upgrade.tiers.Count; t++)
                {
                    if (IsTierMet(upgrade.tiers[t]))
                        best = upgrade.tiers[t].speedMultiplier;
                }

                if (best > _currentMultipliers[upgrade.category])
                    _currentMultipliers[upgrade.category] = best;
            }

            OnUpgradesChanged?.Invoke();
        }

        private int CalculateHubTier()
        {
            for (int i = 0; i < allUpgrades.Count; i++)
            {
                if (allUpgrades[i].category != EUpgradeCategory.HubTier) continue;

                var hubUpgrade = allUpgrades[i];
                int completed = 0;
                for (int t = 0; t < hubUpgrade.tiers.Count; t++)
                {
                    // Hub tiers don't gate themselves — only check delivery requirements
                    if (!HubTierRequirementsMet(hubUpgrade.tiers[t]))
                        break;
                    completed++;
                }
                return completed;
            }
            return 0;
        }

        /// <summary>
        /// Checks delivery requirements only (no hub gate check) — used for hub tier self-evaluation.
        /// </summary>
        private bool HubTierRequirementsMet(EUpgradeTier tier)
        {
            for (int r = 0; r < tier.requirements.Count; r++)
            {
                var req = tier.requirements[r];
                if (GetDeliveryCount(req.item) < req.requiredDeliveries)
                    return false;
            }
            return true;
        }

#if UNITY_EDITOR
        /// <summary>
        /// Debug: satisfies the next unmet tier for every upgrade by injecting the required deliveries.
        /// </summary>
        [Button("Force Next Tier (All Upgrades)")]
        public void DebugForceNextTier()
        {
            for (int i = 0; i < allUpgrades.Count; i++)
            {
                var next = GetNextTier(allUpgrades[i]);
                if (next == null) continue;

                var tier = next.Value;
                for (int r = 0; r < tier.requirements.Count; r++)
                {
                    var req = tier.requirements[r];
                    int current = GetDeliveryCount(req.item);
                    if (current < req.requiredDeliveries)
                    {
                        int needed = req.requiredDeliveries - current;
                        _deliveryCounts[req.item] = req.requiredDeliveries;
                        Debug.Log($"[UpgradeManager] Injected {needed}x {req.item.name} (now {req.requiredDeliveries})");
                    }
                }
            }

            RecalculateAll();

            Debug.Log($"[UpgradeManager] Hub Tier: {CurrentHubTier}");
            foreach (var kvp in _currentMultipliers)
                Debug.Log($"[UpgradeManager] {kvp.Key} multiplier: {kvp.Value}");
        }

        [Button("Force Hub Tier Up")]
        public void DebugForceHubTierUp()
        {
            for (int i = 0; i < allUpgrades.Count; i++)
            {
                if (allUpgrades[i].category != EUpgradeCategory.HubTier) continue;

                var hubUpgrade = allUpgrades[i];
                if (CurrentHubTier >= hubUpgrade.tiers.Count) break;

                var tier = hubUpgrade.tiers[CurrentHubTier];
                for (int r = 0; r < tier.requirements.Count; r++)
                {
                    var req = tier.requirements[r];
                    _deliveryCounts[req.item] = req.requiredDeliveries;
                    Debug.Log($"[UpgradeManager] Injected {req.item.name} to {req.requiredDeliveries}");
                }
                break;
            }

            RecalculateAll();
            Debug.Log($"[UpgradeManager] Hub Tier now: {CurrentHubTier}");
        }
#endif
    }
}
using System.Collections.Generic;
using GameResources.Factory;
using UnityEngine;

namespace Statistics
{
    public class StatisticsManager : MonoBehaviour
    {
        public static StatisticsManager Instance { get; private set; }

        private readonly Dictionary<FactoryItemData, int> _itemsProduced = new();
        private readonly Dictionary<FactoryItemData, int> _itemsDelivered = new();
        private int _machinesPlaced;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        public event System.Action OnStatisticsChanged;

        public void RecordProduction(FactoryItemData item, int amount = 1)
        {
            _itemsProduced.TryGetValue(item, out int current);
            _itemsProduced[item] = current + amount;
            OnStatisticsChanged?.Invoke();
        }

        public void RecordDelivery(FactoryItemData item, int amount = 1)
        {
            _itemsDelivered.TryGetValue(item, out int current);
            _itemsDelivered[item] = current + amount;
            OnStatisticsChanged?.Invoke();
        }

        public int GetProducedCount(FactoryItemData item)
        {
            return _itemsProduced.TryGetValue(item, out int count) ? count : 0;
        }

        public int GetDeliveredCount(FactoryItemData item)
        {
            return _itemsDelivered.TryGetValue(item, out int count) ? count : 0;
        }

        public IReadOnlyDictionary<FactoryItemData, int> AllProduced => _itemsProduced;
        public IReadOnlyDictionary<FactoryItemData, int> AllDelivered => _itemsDelivered;
    }
}
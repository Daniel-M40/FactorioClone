using System;
using Factory;
using UnityEngine;

namespace GameResources.Havestable
{
    public class HarvestableResource : MonoBehaviour
    {
        [SerializeField] private HarvestableResourceData data;

        private int totalAmount = 0;
        private int currentAmount = 0;

        /// <summary>
        /// The data definition for this harvestable resource (item type, prefab, total amount).
        /// </summary>
        public HarvestableResourceData Data => data;

        /// <summary>
        /// The remaining amount of resource that can be harvested.
        /// </summary>
        public int CurrentAmount => currentAmount;

        public event Action<int> OnAmountChanged;
        public event Action OnResourceFullyDestroyed;

        #region Lifecycle

        private void Start()
        {
            totalAmount = data.totalAmount;
            currentAmount = data.totalAmount;

            // Register this resource on the placement grid
            FactoryManager.Instance?.AddResource(this);
        }

        private void OnDestroy()
        {
            // Unregister from the placement grid
            FactoryManager.Instance?.RemoveResource(this);
        }

        #endregion

        #region PUBLIC API

        public void DecreaseResource(int amount)
        {
            currentAmount -= amount;
            OnAmountChanged?.Invoke(currentAmount);

            if (currentAmount <= 0)
            {
                OnResourceFullyDestroyed?.Invoke();
                Destroy(gameObject);
            }
        }

        #endregion
    }
}
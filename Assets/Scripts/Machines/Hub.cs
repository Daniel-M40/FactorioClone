using System;
using Factory;
using GameResources.Factory;
using JetBrains.Annotations;
using UnityEngine;
using Statistics;
using UpgradeSystem;

namespace Machines
{
    /// <summary>
    /// Hub machine is mainly used for progression and upgrades
    /// Will use mainly the base machine
    /// </summary>
    public class Hub : BaseMachine
    {
        private static bool _alreadyBeenPlaced = false;
        
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic() => _alreadyBeenPlaced = false;
        
        protected override void Start()
        {
            base.Start();

            foreach (var inputConnector in inputConnectors)
            {
                inputConnector.OnItemAdded += ConsumeDelivery;
            }

            _alreadyBeenPlaced = true;
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            _alreadyBeenPlaced = false;
        }

        /// <summary>
        /// Consume the delivered item — record it for upgrades and statistics, then destroy it.
        /// </summary>
        private void ConsumeDelivery(FactoryItem itemData)
        {
            UpgradeManager.Instance?.RecordDelivery(itemData.GetItemData());
            StatisticsManager.Instance?.RecordDelivery(itemData.GetItemData());
            RemoveInput(0);
        }

        protected override bool CheckBuildRequirements()
        {
            return !_alreadyBeenPlaced;
        }
    }
}
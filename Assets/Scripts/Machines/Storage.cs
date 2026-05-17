using System;
using Factory;
using GameResources.Factory;
using JetBrains.Annotations;
using Statistics;
using UnityEngine;

namespace Machines
{
    /// <summary>
    /// Just uses the base machine properties
    /// </summary>
    public class Storage : BaseMachine
    {
        protected override void Start()
        {
            base.Start();

            foreach (var inputConnector in inputConnectors)
            {
                inputConnector.OnItemAdded += MoveToOutput;
            }
        }

        /// <summary>
        /// For storage move straight to the outputs
        /// </summary>
        /// <param name="itemData"></param>
        private void MoveToOutput(FactoryItem itemData)
        {
            StatisticsManager.Instance?.RecordDelivery(itemData.GetItemData());
            TryAddOutput(0, itemData);
            RemoveInput(0);
        }
        
        public override string GetStatusText()
        {
            var output = outputConnectors[0];
            if (output.IsEmpty) return "Empty";
            return $"Storing {output.Stack.Quantity}x {output.Stack.Type.GetItemData().itemName}";
        }
    }
}
using GameResources.Factory;
using JetBrains.Annotations;
using Machines.Behaviour;
using Machines.Data;
using Statistics;
using UnityEngine;
using UpgradeSystem;
using UpgradeSystem.Data;

namespace Machines
{
    public class CraftingMachine : ProcessorMachine
    {
        [Header("Crafting Machine Settings")]
        [SerializeField] private RecipeHandler recipeHandler;
        [CanBeNull] private RecipeData _currentRecipe = null;
        private bool _bHasValidRecipe;

        #region Lifecycle
    
        protected override void Start()
        {
            base.Start();

            foreach (var inputConnector in inputConnectors)
            {
                inputConnector.OnItemAdded += CheckForValidRecipe;
            }
            
            ProcessingTimer?.Start();
        }

        protected void Update()
        {
            RecalculateActiveState();
            // does the furnace have something to process, we don't want to burn fuel
            if (inputConnectors[1].IsEmpty || _currentRecipe == null) return;
            base.Update();
        }

        #endregion
    
    
        protected override void OnProcessingComplete()
        {
            //apply upgrades
            float smeltRate = UpgradeManager.Instance?.GetMultiplier(UpgradeCategory) ?? ProcessorMachineConfigData.processRate;
            ProcessingTimer?.SetTime(smeltRate);
            
            var outputResource = recipeHandler.MakeRecipe(_currentRecipe, inputConnectors);
            
            if (outputResource != null)
            {
                TryAddOutput(0, outputResource);
            }

            StatisticsManager.Instance?.RecordProduction(outputResource.GetItemData());
                
            base.OnProcessingComplete();
        }
        
        
        private void CheckForValidRecipe(FactoryItem item)
        {
            _currentRecipe = recipeHandler.HasValidRecipe(inputConnectors);
        }

        public override string GetStatusText()
        {
            if (_currentRecipe != null && ProcessingTimer is { IsRunning: true })
                return $"Crafting {_currentRecipe.output.item.GetItemData().itemName}";
            if (inputConnectors[1].IsEmpty)
                return "Waiting for input";
            return "Idle";
        }
    }
}
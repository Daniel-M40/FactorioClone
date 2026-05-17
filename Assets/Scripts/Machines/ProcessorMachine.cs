using GameResources.Factory;
using JetBrains.Annotations;
using Machines.Behaviour;
using Machines.Data;
using UnityEngine;
using UpgradeSystem.Data;

namespace Machines
{
    public abstract class ProcessorMachine : BaseMachine
    {
        protected ProcessorMachineConfigData ProcessorMachineConfigData;
        private FuelHandler _fuelHandler;
        [CanBeNull] protected ProcessingTimer ProcessingTimer;
        
        #region Lifecycle
        
        protected override void Awake()
        {
            base.Awake();
            ProcessorMachineConfigData = machineData as ProcessorMachineConfigData;
        }

        protected override void Start()
        {
            base.Start();

            _fuelHandler = new FuelHandler(ProcessorMachineConfigData.fuelDecreaseRate);
            ProcessingTimer = new ProcessingTimer(ProcessorMachineConfigData.processRate);
            ProcessingTimer.OnCycleComplete += OnProcessingComplete;
        
            // Add starting fuel as a stack — no GameObjects needed inside machines
            _fuelHandler.AddFuel(ProcessorMachineConfigData.startingFuel);
            inputConnectors[0].Add(ProcessorMachineConfigData.fuelPrefab, ProcessorMachineConfigData.startingFuel);
        }

        protected void Update()
        {
            if (outputConnectors[0].IsBlocked) return;

            bool hasFuel = _fuelHandler.HasFuel();
            Animator.SetBool("isActive", hasFuel);
            if (!hasFuel) return;

            ProcessingTimer?.Tick(Time.deltaTime);
        }

        protected override void OnDestroy()
        {
            if (ProcessingTimer != null)
            {
                ProcessingTimer.OnCycleComplete -= OnProcessingComplete;
            }
            base.OnDestroy();
        }
        
        #endregion
        

        protected virtual void OnProcessingComplete()
        {
            ProcessingTimer?.Start();
        }
    }
}
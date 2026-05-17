using System.Collections.Generic;
using GameResources.Havestable;
using GridSystem;
using JetBrains.Annotations;
using Machines;
using UnityEngine;
using Utilities;

namespace Factory
{
    public class FactoryManager : MonoBehaviour
    {
        /// <summary>
        ///     Singleton
        /// </summary>
        [CanBeNull]
        public static FactoryManager Instance { get; set; }

        // Keeps track of all active machines
        private List<IMachine> _machines = new List<IMachine>();

        private CountdownTimer _machineActionTimer;

        [Header("Machine Config")]
        [SerializeField] private float machineActionInterval = 0.2f;
        public float MachineActionInterval => machineActionInterval;

        [Header("Grids")]
        [SerializeField] private MachinePlacementGrid machinePlacementGrid;
        [SerializeField] private ResourceGrid resourceGrid;

        public float CellSize { get; set; } = 1f;

        #region Lifecycle

        /// <summary>
        ///     Config
        /// </summary>
        private void Awake()
        {
            Instance = Instance ?? this;
            if (Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            if (machinePlacementGrid == null)
            {
                Debug.LogError($"Machine Placement Grid is Null");
                return;
            }

            if (resourceGrid == null)
            {
                Debug.LogError($"Resource Grid is Null");
                return;
            }
        }

        private void Start()
        {
            CellSize = machinePlacementGrid.CellSize;

            _machineActionTimer = new  CountdownTimer(machineActionInterval);
            _machineActionTimer.Start();
            _machineActionTimer.OnTimerStop += UpdateMachines;
        }

        private void Update()
        {
            _machineActionTimer.Tick(Time.deltaTime);
        }

        /// <summary>
        ///     Clear out the pseudo-singleton
        /// </summary>
        private void OnDestroy()
        {
            _machineActionTimer.OnTimerStop -= UpdateMachines;

            Instance = Instance == this ? null : Instance;
        }

        #endregion

        private void UpdateMachines()
        {
            for (int i = 0; i < _machines.Count; i++)
            {
                if (!_machines[i].IsActive) continue;
                var activeMachine = _machines[i];

                // Conveyors handle their own item movement in Update() — don't call Action()
                if (activeMachine is not Conveyor)
                    activeMachine.Action();

                var outputs = activeMachine.OutputConnectors;

                if (activeMachine.DebugLog)
                {
                    Debug.Log($"{activeMachine.GetType().Name}: {outputs.Count} outputs");
                }

                for (int slotIndex = 0; slotIndex < outputs.Count; slotIndex++)
                {
                    var outputConnector = outputs[slotIndex];
                    if (outputConnector.IsEmpty) continue;

                    var targetPosition = activeMachine.GridPosition + outputConnector.offset + outputConnector.direction;
                    var targetMachine = machinePlacementGrid.GetMachineAtTargetPosition(targetPosition);

                    if (targetMachine == null || targetMachine == activeMachine) continue;

                    // Belt-to-belt is handled directly in Conveyor.TryHandOffItem — skip here
                    if (activeMachine is Conveyor && targetMachine is Conveyor) continue;

                    int targetSlotIndex = 0;
                    
                    if (!activeMachine.IgnoreTargetInputSlot)
                    {
                        if (!targetMachine.HasValidInputSlot(-outputConnector.direction, out targetSlotIndex))
                            continue;
                    }
                    
                    if (targetMachine.TryAddInput(targetSlotIndex, outputConnector.Stack.Type))
                    {
                        outputConnector.Remove();
                    }
                }
            }

            _machineActionTimer.Reset();
            _machineActionTimer.Start();
        }

        #region Machine API

        public void AddMachine(IMachine machine)
        {
            _machines.Add(machine);
            machinePlacementGrid.AddMachine(machine);
        }

        public void RemoveMachine(IMachine machine)
        {
            _machines.Remove(machine);
            machinePlacementGrid.RemoveMachine(machine);
            
            BaseMachine baseMachine = machine as BaseMachine; 
            Destroy(baseMachine.gameObject);
        }

        public IMachine GetMachineAt(Vector2Int pos)
        {
            return machinePlacementGrid.GetMachineAtTargetPosition(pos);
        }

        #endregion

        #region Resource API

        public void AddResource(HarvestableResource resource)
        {
            resourceGrid.AddResource(resource);
        }

        public void RemoveResource(HarvestableResource resource)
        {
            resourceGrid.RemoveResource(resource);
        }

        public HarvestableResource GetResourceAt(Vector2Int gridPos)
        {
            return resourceGrid.GetResourceAt(gridPos);
        }

        public bool HasResourceAt(Vector2Int gridPos)
        {
            return resourceGrid.HasResourceAt(gridPos);
        }

        /// <summary>
        /// Returns the harvestable resource at the given world position, or null if none.
        /// </summary>
        public HarvestableResource GetResourceAtWorldPosition(Vector3 worldPos)
        {
            Vector2Int gridPos = resourceGrid.WorldToGrid(worldPos);
            return resourceGrid.GetResourceAt(gridPos);
        }

        /// <summary>
        /// Returns true if a harvestable resource exists at the given world position.
        /// </summary>
        public bool HasResourceAtWorldPosition(Vector3 worldPos)
        {
            Vector2Int gridPos = resourceGrid.WorldToGrid(worldPos);
            return resourceGrid.HasResourceAt(gridPos);
        }

        #endregion
    }
}
using Factory;
using GameResources.Factory;
using JetBrains.Annotations;
using Machines.Data;
using UnityEngine;
using UpgradeSystem;
using UpgradeSystem.Data;
using Utilities;

namespace Machines
{
    public class RoboticArms : BaseMachine
    {
        [SerializeField] private float baseActionInterval = 1f;
        
        // cached neighbour references
        [CanBeNull] private IMachine _sourceMachine;
        [CanBeNull] private IMachine _targetMachine;

        private CountdownTimer _actionTimer;

        protected override void Start()
        {
            base.Start();
            ResolveMachines();
            IsActive = true;
            
            _actionTimer = new CountdownTimer(baseActionInterval);
            _actionTimer.Start();
        }

        /// <summary>
        /// Called by FactoryManager.UpdateMachines on the timer tick.
        /// Ticks internal cooldown scaled by upgrade multiplier.
        /// When ready: two-phase transfer using connectors as a buffer:
        ///   Phase 1: If input is empty, pick from source → arm input
        ///   Phase 2: If input has item and output is empty, move input → arm output
        /// FactoryManager then handles arm output → target input via its normal transfer loop.
        /// </summary>
        public override void Action()
        {
            float interval = FactoryManager.Instance?.MachineActionInterval ?? 0.2f;
            float multiplier = UpgradeManager.Instance?.GetMultiplier(UpgradeCategory) ?? 1f;
            _actionTimer.Tick(interval * multiplier);
            
            if (!_actionTimer.IsFinished) return;
            
            _actionTimer.Reset();
            _actionTimer.Start();
            
            ResolveMachines();
            
            if (_sourceMachine ==  null || _targetMachine == null) return;

            // Phase 2: move held item from input → output (so FactoryManager can deliver it)
            if (!inputConnectors[0].IsEmpty && outputConnectors[0].IsEmpty)
            {
                var heldItem = inputConnectors[0].Stack.Type;
                if (TryAddOutput(0, heldItem))
                {
                    RemoveInput(0);
                }
                return;
            }

            // Phase 1: pick from source → arm input
            if (!inputConnectors[0].IsEmpty) return;

            if (!TryFindSourceItem(out int sourceSlot, out bool isConveyor))
                return;

            bool takeFromInput = isConveyor;
            var sourceConnectors = takeFromInput ? _sourceMachine.InputConnectors : _sourceMachine.OutputConnectors;
            var itemType = sourceConnectors[sourceSlot].Stack.Type;

            if (TryAddInput(0, itemType))
            {
                if (takeFromInput)
                {
                    _sourceMachine.RemoveInput(sourceSlot);
                }
                else
                {
                    _sourceMachine.RemoveOutput(sourceSlot);
                }
                
                Animator.SetTrigger("MoveArm");
            }
        }

        /// <summary>
        /// Uses connector offset + direction — same lookup as FactoryManager.UpdateMachines.
        /// </summary>
        private void ResolveMachines()
        {
            var fm = FactoryManager.Instance;
            if (fm == null) return;

            var input = inputConnectors[0];
            var output = outputConnectors[0];

            _sourceMachine = fm.GetMachineAt(GridPosition + input.offset + input.direction);
            _targetMachine = fm.GetMachineAt(GridPosition + output.offset + output.direction);
        }

        /// <summary>
        /// Conveyors: pick from input connectors (outputs are empty due to direct belt handoff).
        /// Everything else: pick from output connectors.
        /// </summary>
        private bool TryFindSourceItem(out int slotIndex, out bool fromInput)
        {
            slotIndex = -1;
            fromInput = _sourceMachine is Conveyor;

            var connectors = fromInput ? _sourceMachine.InputConnectors : _sourceMachine.OutputConnectors;
            for (int i = 0; i < connectors.Count; i++)
            {
                if (!connectors[i].IsEmpty)
                {
                    slotIndex = i;
                    return true;
                }
            }
            return false;
        }
        
        public override string GetStatusText()
        {
            if (_sourceMachine == null || _targetMachine == null) return "No connection";
            if (!inputConnectors[0].IsEmpty) return $"Carrying {inputConnectors[0].Stack.Type.GetItemData().itemName}";
            return "Waiting";
        }
    }
}
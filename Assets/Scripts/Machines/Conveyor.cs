using System;
using System.Collections.Generic;
using Factory;
using GameResources.Factory;
using NaughtyAttributes;
using UnityEngine;
using UpgradeSystem;
using UpgradeSystem.Data;

namespace Machines
{
    public class Conveyor : BaseMachine
    {
        // Input→Output (where the item enters → where it exits)
        public enum EConveyorIODirection
        {
            RightLeft = 0,
            LeftRight = 1,
            UpDown = 2,
            DownUp = 3,
            CornerLeftUp = 4,
            CornerLeftDown = 5,
            CornerRightUp = 6,
            CornerRightDown = 7,
            CornerDownLeft = 8,
            CornerDownRight = 9,
            CornerUpLeft = 10,
            CornerUpRight = 11,
        }
        
        private EConveyorIODirection _ioDirection =  EConveyorIODirection.RightLeft;

        
        private static readonly Dictionary<EConveyorIODirection, (Vector2Int input, Vector2Int output)> DirectionMap = new()
        {
            { EConveyorIODirection.RightLeft,       (Vector2Int.right, Vector2Int.left)  },
            { EConveyorIODirection.LeftRight,       (Vector2Int.left,  Vector2Int.right) },
            { EConveyorIODirection.UpDown,          (Vector2Int.up,    Vector2Int.down)  },
            { EConveyorIODirection.DownUp,          (Vector2Int.down,  Vector2Int.up)    },
            { EConveyorIODirection.CornerLeftUp,    (Vector2Int.left,  Vector2Int.up)    },
            { EConveyorIODirection.CornerLeftDown,  (Vector2Int.left,  Vector2Int.down)  },
            { EConveyorIODirection.CornerRightUp,   (Vector2Int.right, Vector2Int.up)    },
            { EConveyorIODirection.CornerRightDown, (Vector2Int.right, Vector2Int.down)  },
            { EConveyorIODirection.CornerUpLeft,    (Vector2Int.up,   Vector2Int.left)   },
            { EConveyorIODirection.CornerUpRight,   (Vector2Int.up,   Vector2Int.right)  },
            { EConveyorIODirection.CornerDownRight, (Vector2Int.down, Vector2Int.right)  },
            { EConveyorIODirection.CornerDownLeft,  (Vector2Int.down, Vector2Int.left)   },
        };
        
        public Vector2Int OutputDirection => DirectionMap[_ioDirection].output;
        public Vector2Int InputDirection => DirectionMap[_ioDirection].input;
        
        public bool IsCurved => InputDirection.x != OutputDirection.x && InputDirection.y != OutputDirection.y;
        
        [SerializeField] private float baseItemMoveSpeed = 0.4f;
        [SerializeField] private float minItemSpacing = 0.2f;
        
        private List<FactoryItem> _beltItems;

        #region Lifecycle

        protected override void Awake()
        {
            base.Awake(); 
        }
        
        protected override void Start()
        {
            base.Start();
            _beltItems = new List<FactoryItem>(MaxInputCapacity + MaxOutputCapacity);
            SetDirection(AutoDetectDirection(GridPosition));

            // will be used to speed up / slow down the players movement
            BoxCollider2D.isTrigger = true;
        }

        private void Update()
        {
            if (!IsActive) return;

            for (int i = 0; i < _beltItems.Count; i++)
            {
                var item = _beltItems[i];

                // spacing check — don't let items stack on top of each other
                if (i > 0 && _beltItems[i - 1].Progress - item.Progress < minItemSpacing)
                    continue;

                float multiplier = UpgradeManager.Instance?.GetMultiplier(UpgradeCategory) ?? baseItemMoveSpeed;
                float speed = multiplier * baseItemMoveSpeed;
                
                item.Progress += speed * Time.deltaTime;
                if (item.Progress > 1f) item.Progress = 1f;

                item.transform.position = GetItemWorldPosition(item.Progress);

                if (!item.Completed) continue;

                // item reached the end — try to hand off
                if (TryHandOffItem(item))
                {
                    inputConnectors[0].Remove();
                    _beltItems.RemoveAt(i);
                    i--;
                }
            }

            RecalculateActiveState();
        }

        protected override void OnDestroy()
        {
            if (_beltItems != null)
            {
                foreach (var item in _beltItems)
                    FactoryItemPool.Instance?.Release(item);
                _beltItems.Clear();
            }
    
            base.OnDestroy();
        }
        
        
        #endregion
        
        /// <summary>
        /// Attempt to transfer a completed item to the next machine.
        /// Belt-to-belt: reuse the same GameObject directly (no pool release/get cycle).
        /// Belt-to-machine: buffer into output connector for FactoryManager to pick up.
        /// Returns true if the item was handed off.
        /// </summary>
        private bool TryHandOffItem(FactoryItem item)
        {
            var targetPos = GridPosition + outputConnectors[0].offset + outputConnectors[0].direction;
            var targetMachine = FactoryManager.Instance?.GetMachineAt(targetPos);

            // next machine is a conveyor — direct handoff, reuse the same visual item
            if (targetMachine is Conveyor nextBelt)
            {
                if (nextBelt.inputConnectors[0].IsBlocked) return false;

                // add to the next belt's connector stack count
                nextBelt.inputConnectors[0].Add(item, 1);
                // place directly onto the belt's item list — no pool release/get
                nextBelt.ReceiveItemOnBelt(item);
                return true;
            }

            // next machine is a non-conveyor
            if (outputConnectors[0].IsBlocked) return false;
            outputConnectors[0].Add(item);
            
            // release the visual, it's now just a stack count in the output connector
            FactoryItemPool.Instance.Release(item);
            return true;
        }
        
        private Vector3 GetItemWorldPosition(float progress)
        {
            Vector3 entry = GetEntryPoint();
            Vector3 mid = transform.position;
            Vector3 exit = GetExitPoint();

            //Standard lerp Start -> Exit
            if (!IsCurved) return Vector3.Lerp(entry, exit, progress);
            
            //Curved
            // Two part lerp through the corner
            // Start -> Mid, Mid -> Exit
            return progress < 0.5f ? Vector3.Lerp(entry, mid, progress * 2f) : Vector3.Lerp(mid, exit, (progress - 0.5f) * 2f);
        }
        
        /// <summary>
        /// Based on the grid position which conveyors are feeding into and out of us
        /// we automatically determine the direction
        /// </summary>
        /// <param name="gridPos"></param>
        /// <returns></returns>
        private EConveyorIODirection AutoDetectDirection(Vector2Int gridPos)
        {
            Vector2Int? feederDir = null;

            // Find which neighbour is feeding INTO us
            var left  = GetConveyorAt(gridPos + Vector2Int.left);
            var right = GetConveyorAt(gridPos + Vector2Int.right);
            var up    = GetConveyorAt(gridPos + Vector2Int.up);
            var down  = GetConveyorAt(gridPos + Vector2Int.down);

            //Find out the feeders direction
            if (left  != null && left.OutputDirection  == Vector2Int.right) feederDir = Vector2Int.left;
            if (right != null && right.OutputDirection == Vector2Int.left)  feederDir = Vector2Int.right;
            if (up    != null && up.OutputDirection    == Vector2Int.down)  feederDir = Vector2Int.up;
            if (down  != null && down.OutputDirection  == Vector2Int.up)    feederDir = Vector2Int.down;

            // No feeder found — keep current direction as straight
            if (feederDir == null) return _ioDirection;

            // Input = where the feeder is, output = preserve current output
            Vector2Int input = feederDir.Value;
            Vector2Int output = OutputDirection;

            // If feeder is on the same axis as our output, just go straight
            if (input == -output) return _ioDirection;

            // Otherwise it's a corner — look up the enum
            return DirectionFromVectors(input, output);
        }

        private EConveyorIODirection DirectionFromVectors(Vector2Int input, Vector2Int output)
        {
            foreach (var kvp in DirectionMap)
            {
                if (kvp.Value.input == input && kvp.Value.output == output)
                    return kvp.Key;
            }
            
            return _ioDirection;
        }
        
        private Conveyor GetConveyorAt(Vector2Int pos)
        {
            var machine = FactoryManager.Instance?.GetMachineAt(pos);
            return machine as Conveyor;
        }
        
        protected new void RecalculateActiveState()
        {
            IsActive = _beltItems.Count > 0 || !outputConnectors[0].IsEmpty;
        }
        
        #region PUBLIC API
        
        public Vector3 GetEntryPoint()
        {
            var (input, _) = DirectionMap[_ioDirection];
            return transform.position + new Vector3(input.x * 0.5f, input.y * 0.5f, 0);
        }

        public Vector3 GetExitPoint()
        {
            var (_, output) = DirectionMap[_ioDirection];
            return transform.position + new Vector3(output.x * 0.5f, output.y * 0.5f, 0);
        }
        
        /// <summary>
        /// Creates connectors based on IO Direction
        /// </summary>
        /// <param name="ioDirection"></param>
        public void SetDirection(EConveyorIODirection ioDirection)
        {
            _ioDirection = ioDirection;
         
            var (input, output) = DirectionMap[ioDirection];
            
            //recreate the connectors based on the new direction
            inputConnectors  = new List<Connectors> { new() { offset = Vector2Int.zero, direction = input, maxCapacity = MaxInputCapacity } };
            outputConnectors = new List<Connectors> { new() { offset = Vector2Int.zero, direction = output, maxCapacity = MaxOutputCapacity } };
            
            Animator.SetInteger("Direction", (int)ioDirection);
        }
        
        public void RotateBelt(int index)
        {
            int count = Enum.GetValues(typeof(EConveyorIODirection)).Length;
            int next = (((int)_ioDirection + index) % count + count) % count;
            SetDirection((EConveyorIODirection)next);
        }

        /// <summary>
        /// During placement we may need to recalc the direction based on neighbouring conveyors
        /// </summary>
        public void RecalculateDirection()
        {
            SetDirection(AutoDetectDirection(GridPosition));
        }
        
        public override bool TryAddInput(int slotIndex, FactoryItem item, int amount = 1)
        {
            bool success = base.TryAddInput(slotIndex, item, amount);
            if (!success) 
                return false;
            
            SpawnItemOnBelt(item);
            return true;
        }

        /// <summary>
        /// When something external (e.g. robotic arm) removes from our input,
        /// also remove and release the last visual belt item.
        /// </summary>
        public override void RemoveInput(int slotIndex, int amount = 1)
        {
            base.RemoveInput(slotIndex, amount);

            if (_beltItems.Count <= 0) return;
            
            // remove the last item (furthest back on the belt)
            int lastIndex = _beltItems.Count - 1;
            var item = _beltItems[lastIndex];
            _beltItems.RemoveAt(lastIndex);
            FactoryItemPool.Instance.Release(item);
        }
        
        /// <summary>
        /// Called by FactoryManager or non-conveyor sources — spawns a NEW visual item from the pool.
        /// </summary>
        public void SpawnItemOnBelt(FactoryItem prefab)
        {
            var spawned = FactoryItemPool.Instance.Get(prefab);

            spawned.transform.position = GetEntryPoint();
            spawned.Progress = 0f;

            _beltItems.Add(spawned);
            IsActive = true;
        }
        
        /// <summary>
        /// Called by an upstream Conveyor — receives an EXISTING visual item directly (no pool cycle).
        /// </summary>
        public void ReceiveItemOnBelt(FactoryItem existingItem)
        {
            existingItem.Progress = 0f;
            existingItem.transform.position = GetEntryPoint();
            _beltItems.Add(existingItem);
            IsActive = true;
        }
        
        #endregion
        
        #if UNITY_EDITOR
        
        [Button("Rotate Belt (Next)")]
        private void RotateNextBelt() => RotateBelt(1);
        
        [Button("Rotate Belt (Back)")]
        private void RotatePreviousBelt() => RotateBelt(-1);

        #endif
    }
}
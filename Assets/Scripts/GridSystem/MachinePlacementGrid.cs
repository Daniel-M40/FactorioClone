using JetBrains.Annotations;
using Machines;
using UnityEngine;

namespace GridSystem
{
    public class MachinePlacementGrid : MonoBehaviour
    {
        [SerializeField] private GridSettingsSO _gridSettings;
        [SerializeField] private bool debug = false;


        public class MachineGridObject
        {
            private int x;
            private int y;
            private Grid<MachineGridObject> gridRef;
            [CanBeNull] private IMachine machineRef = null;

            public MachineGridObject(Grid<MachineGridObject> grid, int x, int y)
            {
                this.x = x;
                this.y = y;

                gridRef = grid;
            }

            public IMachine GetMachineRef()
            {
                return machineRef;
            }

            public void SetMachine(IMachine machine)
            {
                machineRef = machine;
                machineRef.GridPosition = new Vector2Int(x, y);
                gridRef.TriggerGridChange(x, y);
            }

            public void ClearMachine()
            {
                machineRef = null;
                gridRef.TriggerGridChange(x, y);
            }

            public bool CanBuildMachine()
            {
                return machineRef == null;
            }

            public override string ToString()
            {
                return $"{x}, {y}";
            }
        }

        private Grid<MachineGridObject> _grid;
        public float CellSize => _gridSettings.cellSize;

        #region Lifecycle

        private void Awake()
        {
            _grid = new Grid<MachineGridObject>(_gridSettings.width, _gridSettings.height, _gridSettings.cellSize, transform.position,
                (g, x, y) =>  new MachineGridObject(g, x, y));

#if UNITY_EDITOR
            if (debug)
            {
                _grid.DrawDebug();
            }
#endif
        }

        #endregion

        #region PUBLIC API

        public void AddMachine(IMachine machine)
        {
            _grid.GetXY(machine.Transform.position, out int originX, out int originY);
    
            for (int x = originX; x < originX + machine.GridSize.x; x++)
            {
                for (int y = originY; y < originY + machine.GridSize.y; y++)
                {
                    var gridObject = _grid.GetObject(x, y);
                    if (gridObject != null)
                        gridObject.SetMachine(machine);
                }
            }
    
            machine.GridPosition = new Vector2Int(originX, originY);
        }

        public void RemoveMachine(IMachine machine)
        {
            Vector2Int pos = machine.GridPosition;
    
            for (int x = pos.x; x < pos.x + machine.GridSize.x; x++)
            {
                for (int y = pos.y; y < pos.y + machine.GridSize.y; y++)
                {
                    _grid.GetObject(x, y)?.ClearMachine();
                }
            }
        }

        public IMachine GetMachineAtTargetPosition(Vector2Int targetPosition)
        {
            return _grid.GetObject(targetPosition.x, targetPosition.y)?.GetMachineRef();
        }

        /// <summary>
        /// Converts a world position to grid coordinates.
        /// </summary>
        public Vector2Int WorldToGrid(Vector2 worldPos)
        {
            _grid.GetXY(worldPos, out int x, out int y);
            return new Vector2Int(x, y);
        }

        /// <summary>
        /// Converts grid coordinates to world position (bottom-left of cell).
        /// </summary>
        public Vector3 GridToWorld(Vector2Int gridPos)
        {
            return _grid.GetWorldPosition(gridPos.x, gridPos.y);
        }

        /// <summary>
        /// Returns true if the cell exists and has no machine in it.
        /// </summary>
        public bool CanBuildAt(Vector2Int gridPos, Vector2Int size)
        {
            for (int x = gridPos.x; x < gridPos.x + size.x; x++)
            {
                for (int y = gridPos.y; y < gridPos.y + size.y; y++)
                {
                    var obj = _grid.GetObject(x, y);
                    if (obj == null || !obj.CanBuildMachine()) return false;
                }
            }
            return true;
        }

        #endregion
    }
}

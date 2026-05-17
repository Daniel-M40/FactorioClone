using GameResources.Havestable;
using JetBrains.Annotations;
using UnityEngine;

namespace GridSystem
{
    public class ResourceGrid : MonoBehaviour
    {
        [SerializeField] private GridSettingsSO _gridSettings;
        [SerializeField] private bool debug = false;

        public class ResourceGridObject
        {
            private int x;
            private int y;
            private Grid<ResourceGridObject> gridRef;
            [CanBeNull] private HarvestableResource resourceRef = null;

            public ResourceGridObject(Grid<ResourceGridObject> grid, int x, int y)
            {
                this.x = x;
                this.y = y;
                gridRef = grid;
            }

            public HarvestableResource GetResource()
            {
                return resourceRef;
            }

            public void SetResource(HarvestableResource resource)
            {
                resourceRef = resource;
                gridRef.TriggerGridChange(x, y);
            }

            public void ClearResource()
            {
                resourceRef = null;
                gridRef.TriggerGridChange(x, y);
            }

            public bool HasResource()
            {
                return resourceRef != null;
            }

            public override string ToString()
            {
                return $"{x}, {y}";
            }
        }

        private Grid<ResourceGridObject> _grid;
        public float CellSize => _gridSettings.cellSize;

        #region Lifecycle

        private void Awake()
        {
            _grid = new Grid<ResourceGridObject>(
                _gridSettings.width, _gridSettings.height, _gridSettings.cellSize, transform.position,
                (g, x, y) => new ResourceGridObject(g, x, y));

#if UNITY_EDITOR
            if (debug)
            {
                _grid.DrawDebug();
            }
#endif
        }

        #endregion

        #region PUBLIC API

        /// <summary>
        /// Registers a harvestable resource on the grid at its world position.
        /// </summary>
        public void AddResource(HarvestableResource resource)
        {
            _grid.GetXY(resource.transform.position, out int x, out int y);
            var gridObject = _grid.GetObject(x, y);
            gridObject?.SetResource(resource);
        }

        /// <summary>
        /// Removes a harvestable resource from the grid at its world position.
        /// </summary>
        public void RemoveResource(HarvestableResource resource)
        {
            _grid.GetXY(resource.transform.position, out int x, out int y);
            var gridObject = _grid.GetObject(x, y);
            gridObject?.ClearResource();
        }

        /// <summary>
        /// Returns the harvestable resource at the given grid position, or null if none.
        /// </summary>
        public HarvestableResource GetResourceAt(Vector2Int gridPos)
        {
            return _grid.GetObject(gridPos.x, gridPos.y)?.GetResource();
        }

        /// <summary>
        /// Returns true if a harvestable resource exists at the given grid position.
        /// </summary>
        public bool HasResourceAt(Vector2Int gridPos)
        {
            return _grid.GetObject(gridPos.x, gridPos.y)?.HasResource() ?? false;
        }

        /// <summary>
        /// Converts a world position to grid coordinates.
        /// </summary>
        public Vector2Int WorldToGrid(Vector2 worldPos)
        {
            _grid.GetXY(worldPos, out int x, out int y);
            return new Vector2Int(x, y);
        }

        #endregion
    }
}

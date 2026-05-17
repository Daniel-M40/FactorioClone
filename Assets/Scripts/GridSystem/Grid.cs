using Unity.VisualScripting;
using UnityEngine;


// Source - https://www.youtube.com/watch?v=dulosHPl82A
// Source - https://www.youtube.com/watch?v=8jrAWtI8RXg&t=938s
namespace GridSystem
{
    public class Grid<TGridObject>
    {
        private TGridObject[,] _gridArray;
        
        public int Width { get; private set; }
        public int Height { get; private set; }
        public float CellSize { get; private set; }
        public Vector3 OriginalPosition { get; private set; }

        public class GridEvent
        {
            public GridEvent(int x, int y)
            {
                X = x;
                Y = y;
            }

            public int X { get; set; }
            public int Y { get; set; }
        }
        
        public event System.Action<GridEvent> OnGridChange;

        public Grid(int width, int height, float cellSize, Vector3 originalPosition,
            System.Func<Grid<TGridObject>, int, int, TGridObject> objInit = null)
        {
            Width = width;
            Height = height;
            CellSize = cellSize;
            OriginalPosition = originalPosition;
            
            _gridArray = new TGridObject[width, height];

            if (objInit == null) return;
            
            //INIT Objects in the list if custom class
            for (var x = 0; x < Width; x++)
            for (var y = 0; y < Height; y++)
            {
                _gridArray[x, y] = objInit(this, x, y);
            }
        }

        public void GetXY(Vector3 worldPosition, out int x, out int y)
        {
            x = Mathf.FloorToInt((worldPosition - OriginalPosition).x / CellSize);
            y = Mathf.FloorToInt((worldPosition - OriginalPosition).y / CellSize);
        }
        
        
        #region PUBLIC API

        public Vector3 GetWorldPosition(int x, int y)
        {
            return new Vector3(x, y) * CellSize + OriginalPosition;
        }

        public void SetObject(int x, int y, TGridObject value)
        {
            if (x >= 0 && x < Width && y >= 0 && y < Height)
            {
                _gridArray[x, y] = value;

                OnGridChange?.Invoke(new GridEvent(x, y));
            }
        }
        
        public void SetObject(Vector3 worldPosition, TGridObject value)
        {
            GetXY(worldPosition, out int x, out int y);
            SetObject(x, y, value);
        }

        public TGridObject GetObject(int x, int y)
        {
            if (x >= 0 && x < Width && y >= 0 && y < Height)
            {
                return _gridArray[x, y];
            }

            return default(TGridObject);
        }
        
        public TGridObject GetObject(Vector3 worldPosition)
        {
            GetXY(worldPosition, out int x, out int y);
            
            return GetObject(x, y);
        }

        public void TriggerGridChange(int x, int y)
        {
            OnGridChange?.Invoke(new GridEvent(x, y));
        }
        
        #endregion
        
        #if UNITY_EDITOR
        
        public void DrawDebug(float duration = 100f)
        {
            for (int x = 0; x < Width; x++)
            for (int y = 0; y < Height; y++)
            {
                Debug.DrawLine(GetWorldPosition(x, y), GetWorldPosition(x, y + 1), Color.white, duration);
                Debug.DrawLine(GetWorldPosition(x, y), GetWorldPosition(x + 1, y), Color.white, duration);
            }
            Debug.DrawLine(GetWorldPosition(0, Height), GetWorldPosition(Width, Height), Color.white, duration);
            Debug.DrawLine(GetWorldPosition(Width, 0), GetWorldPosition(Width, Height), Color.white, duration);
        }
        
        #endif
    }
}
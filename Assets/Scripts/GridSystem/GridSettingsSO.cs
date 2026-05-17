using UnityEngine;

namespace GridSystem
{
    [CreateAssetMenu(menuName = "Grid/Grid Settings")]
    public class GridSettingsSO : ScriptableObject
    {
        public int width = 100;
        public int height = 100;
        public float cellSize = 0.1f;
    }
}
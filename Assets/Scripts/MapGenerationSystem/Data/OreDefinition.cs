using UnityEngine;
using UnityEngine.Tilemaps;

namespace MapGenerationSystem.Data
{
    [CreateAssetMenu(fileName = "Map Generation", menuName = "Map Generation/Ore Definition")]
    public class OreDefinition : ScriptableObject
    {
        public AutoTile tile;
        public GameObject prefab;
        public float threshold;
        public NoiseLayerSettings noiseSettings;
    }
}
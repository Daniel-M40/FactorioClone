using System;
using UnityEngine;

namespace MapGenerationSystem.Data
{
    [CreateAssetMenu(menuName = "Map Generation/World Presets")]
    public class WorldGenerationPresets : ScriptableObject
    {
        [Header("World Sizes")]
        public Vector2Int worldSize = new(300, 300);
        
        [Header("Resource Abundance - Plains")]
        public float plainsResourceScarce = 100f;
        public float plainsResourceNormal = 50f;
        public float plainsResourceAbundant = 35f;
    }
}
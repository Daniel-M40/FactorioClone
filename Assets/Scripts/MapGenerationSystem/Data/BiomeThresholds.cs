using UnityEngine;

namespace MapGenerationSystem.Data
{
    [CreateAssetMenu(menuName = "Map Generation/Biome Thresholds")]
    public class BiomeThresholds : ScriptableObject
    {
        [Header("Moisture Thresholds")]
        [Range(0.1f, 1.0f)] public float waterMoistureMin = 0.7f;
        [Range(0.1f, 1.0f)] public float grassMoistureMin = 0.35f;
    }
}
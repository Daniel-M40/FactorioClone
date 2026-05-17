using System;
using UnityEngine;

namespace MapGenerationSystem.Data
{
    [Serializable]
    public class NoiseLayerSettings
    {
        /// <summary>
        ///     Controls the zoom level of the noise. Higher values = more zoomed out (larger features).
        ///     Lower values = more zoomed in (smaller, more detailed features).
        /// </summary>
        [Range(10, 2000)] public float scale;

        /// <summary>
        ///     Shifts the sampling position in noise space. Different offsets generate completely
        ///     different terrain while maintaining the same characteristics. Use for generating
        ///     multiple unique maps with the same settings.
        /// </summary>
        public int offset;

        /// <summary>
        ///     Number of noise layers combined. More octaves = more detail and complexity.
        ///     Each octave adds finer details at half the amplitude and double the frequency.
        ///     Higher values are more expensive to compute.
        /// </summary>
        [Range(1, 10)] public int octaves;
    }

    [CreateAssetMenu(menuName = "Map Generation/Generation Settings")]
    public class GenerationSettings : ScriptableObject
    {
        [Header("Biome Settings")] 
        public NoiseLayerSettings temperatureSettings;
        public NoiseLayerSettings moistureSettings;
        public float falloffStrength;

        [Header("Object Spawn Radius (used in Possion Distribution)")] 
        public float plainsResourceSpace = 10.0f;

        [Header("Map Configuration")]
        public Vector2Int mapSize = new(1000, 1000);

        [Header("Seed")]
        public int seed = 0;

        public NoiseLayerSettings oreSettings;
    }
}
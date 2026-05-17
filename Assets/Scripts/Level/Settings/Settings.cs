using System;

namespace Level.Settings
{
    namespace Settings
    {
        [Serializable]
        public class GameSettings
        {
            public GraphicsSettings graphics = new();
            public BasicAudioSettings basicAudio = new();
        }

        [Serializable]
        public class GraphicsSettings
        {
            public int resolutionWidth = 1920;
            public int resolutionHeight = 1080;
            public int qualityLevel = 2;
            public bool fullscreen = true;
            public int targetFrameRate = 60;
            public bool vsync = true;
        }

        [Serializable]
        public class BasicAudioSettings
        {
            public float masterVolume = 100f;
            public float musicVolume = 100f;
            public float sfxVolume = 100f;
        }
    }
}
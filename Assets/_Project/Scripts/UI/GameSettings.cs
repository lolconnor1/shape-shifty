using UnityEngine;

namespace ShapeShifty.UI
{
    // The player's settings, kept between sessions (PlayerPrefs, which a web build keeps in
    // the browser): overall volume, music volume and mouse sensitivity. Applied as soon as the game starts.
    public static class GameSettings
    {
        const string VolumeKey = "volume";
        const string MusicVolumeKey = "musicVolume";
        const string SensitivityKey = "mouseSensitivity";

        // 0..1, on top of every sound's own volume.
        public static float Volume
        {
            get => PlayerPrefs.GetFloat(VolumeKey, 0.8f);
            set
            {
                PlayerPrefs.SetFloat(VolumeKey, Mathf.Clamp01(value));
                AudioListener.volume = Volume;
            }
        }

        // 0..1, the music on its own (Audio/Music), under the overall volume.
        public static float MusicVolume
        {
            get => PlayerPrefs.GetFloat(MusicVolumeKey, 1f);
            set => PlayerPrefs.SetFloat(MusicVolumeKey, Mathf.Clamp01(value));
        }

        // A multiplier on PlayerLook's mouse sensitivity: 1 is as the game was tuned.
        public static float Sensitivity
        {
            get => PlayerPrefs.GetFloat(SensitivityKey, 1f);
            set => PlayerPrefs.SetFloat(SensitivityKey, Mathf.Clamp(value, 0.2f, 3f));
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Apply() => AudioListener.volume = Volume;
    }
}

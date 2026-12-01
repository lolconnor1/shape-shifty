using System;
using UnityEngine;

namespace ShapeShifty.Audio
{
    // Which music plays where. Each track lists the scenes it plays in; a scene not listed is
    // silent. The one in a Resources folder named "MusicBank" is the one Music uses. The clips
    // are in Audio/Music (see CREDITS.md there).
    [CreateAssetMenu(menuName = "Shape-Shifty/Music Bank")]
    public class MusicBank : ScriptableObject
    {
        [Serializable]
        public class Track
        {
            public AudioClip clip;
            [Range(0f, 1f)] public float volume = 0.5f;
            [Tooltip("Scene names it plays in. Going between two scenes with the same track carries on without starting it again.")]
            public string[] scenes = new string[0];
        }

        [Range(0f, 1f)] public float masterVolume = 1f;
        [Tooltip("Seconds to fade from one track to the next.")]
        public float fadeTime = 1.5f;
        public Track[] tracks = new Track[0];
        [Tooltip("Played from Music.PlayChase(), e.g. when the alarm goes off in the last level.")]
        public Track chase;
        [Tooltip("Played from Music.PlayCredits(), over the end credits.")]
        public Track credits;

        public Track ForScene(string scene)
        {
            foreach (var track in tracks)
                if (track != null && track.clip != null && Array.IndexOf(track.scenes, scene) >= 0) return track;
            return null;
        }
    }
}

using ShapeShifty.Player;
using ShapeShifty.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShapeShifty.Audio
{
    // Background music. Made when the game starts and kept across scenes: each scene loads
    // with the track the MusicBank gives it, cross-fading from the last one. A restart, or the
    // next level with the same track, carries on instead of starting the song again.
    // Music.PlayChase() switches to the chase track until the next scene loads, and
    // Music.PlayCredits() plays the end credits' track, and Music.FadeOut() lets it die away. It keeps playing, quieter, while the
    // game's paused or caught, and drops right down while the microphone's listening, so the
    // howl doesn't hear the game's own music through the speakers.
    public class Music : MonoBehaviour
    {
        // While time's stopped (paused, caught), under the menu.
        const float StoppedLevel = 0.45f;
        // While the microphone's listening.
        const float MicLevel = 0.25f;

        static Music instance;

        MusicBank bank;
        readonly AudioSource[] decks = new AudioSource[2];
        readonly MusicBank.Track[] deckTrack = new MusicBank.Track[2];
        readonly float[] fade = new float[2];
        int current;
        float fadeSpeed = 1f;
        float duck = 1f;
        MicrophoneLevel mic;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Create()
        {
            var bank = Resources.Load<MusicBank>("MusicBank");
            if (bank == null)
            {
                Debug.LogWarning("No MusicBank in a Resources folder: there'll be no music.");
                return;
            }
            var host = new GameObject("Music");
            DontDestroyOnLoad(host);
            instance = host.AddComponent<Music>();
            instance.bank = bank;
        }

        void Awake()
        {
            for (int i = 0; i < decks.Length; i++)
            {
                var deck = gameObject.AddComponent<AudioSource>();
                deck.playOnAwake = false;
                deck.loop = true;
                deck.spatialBlend = 0f;
                deck.priority = 0; // never cut off for sound effects
                deck.ignoreListenerPause = true; // the pause menu pauses everything else
                deck.volume = 0f;
                decks[i] = deck;
            }
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        void OnDestroy() => SceneManager.sceneLoaded -= OnSceneLoaded;

        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single) return;
            mic = FindFirstObjectByType<MicrophoneLevel>();
            Switch(bank.ForScene(scene.name), bank.fadeTime);
        }

        public static void PlayChase()
        {
            if (instance != null) instance.Switch(instance.bank.chase, 0.5f);
        }

        public static void PlayCredits()
        {
            if (instance != null) instance.Switch(instance.bank.credits, 2f);
        }

        public static void FadeOut(float seconds)
        {
            if (instance != null) instance.Switch(null, seconds);
        }

        void Switch(MusicBank.Track track, float seconds)
        {
            if (track != null && track.clip == null) track = null;
            fadeSpeed = 1f / Mathf.Max(0.05f, seconds);
            if (deckTrack[current] == track) return;
            current = 1 - current;
            // Back to a track that's still fading out on the other deck: bring it back up
            // rather than starting it again.
            if (track != null && deckTrack[current] == track && decks[current].isPlaying) return;
            var deck = decks[current];
            deck.Stop();
            deckTrack[current] = track;
            fade[current] = 0f;
            if (track == null) return;
            deck.clip = track.clip;
            deck.volume = 0f;
            deck.Play();
        }

        void Update()
        {
            // Capped, so the long frame of a scene loading doesn't skip the cross-fade.
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            float target = (Time.timeScale == 0f ? StoppedLevel : 1f) * (mic != null && mic.IsLive ? MicLevel : 1f);
            duck = Mathf.MoveTowards(duck, target, dt * 2f);
            float level = duck * bank.masterVolume * GameSettings.MusicVolume;
            for (int i = 0; i < decks.Length; i++)
            {
                var deck = decks[i];
                if (!deck.isPlaying || deckTrack[i] == null) continue;
                bool on = i == current;
                fade[i] = Mathf.MoveTowards(fade[i], on ? 1f : 0f, dt * fadeSpeed);
                if (!on && fade[i] <= 0f)
                {
                    deck.Stop();
                    deckTrack[i] = null;
                    continue;
                }
                deck.volume = deckTrack[i].volume * fade[i] * level;
            }
        }
    }
}

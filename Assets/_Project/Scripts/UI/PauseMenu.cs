using ShapeShifty.Player;
using ShapeShifty.Shapes;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ShapeShifty.UI
{
    // Esc (or a gamepad's Start) pauses a level: time stops, sound pauses (the music only
    // goes quieter), the cursor's freed, and the menu offers Resume, Restart, Controls and
    // Main Menu, plus volume, music volume and mouse sensitivity. Esc again (or Resume) carries on. It also opens by itself if the mouse gets
    // let go while playing: a web browser takes Esc to release the mouse before the game sees
    // the key. Only while the player has control, so not during cutscenes or the caught screen.
    // Lives on the PlayerRig prefab, so every level has one.
    public class PauseMenu : MonoBehaviour
    {
        [SerializeField] GameObject panel;
        [SerializeField] GameObject mainPage;
        [SerializeField] GameObject controlsPage;
        [Tooltip("Selected when the menu opens, for keyboard and gamepad.")]
        [SerializeField] GameObject firstSelected;
        [SerializeField] GameObject controlsBack;
        [SerializeField] Slider volume;
        [SerializeField] Slider music;
        [SerializeField] Slider sensitivity;

        GameObject player;
        PlayerController controller;
        bool wasLocked;
        float timeScaleBefore = 1f;

        public static bool IsPaused { get; private set; }

        void Awake()
        {
            panel.SetActive(false);
            IsPaused = false;
            volume.SetValueWithoutNotify(GameSettings.Volume);
            if (music != null) music.SetValueWithoutNotify(GameSettings.MusicVolume);
            sensitivity.SetValueWithoutNotify(GameSettings.Sensitivity);
        }

        void Start()
        {
            player = GameObject.FindWithTag("Player");
            if (player != null) controller = player.GetComponent<PlayerController>();
        }

        void OnDestroy()
        {
            if (!IsPaused) return;
            IsPaused = false;
            AudioListener.pause = false;
        }

        void Update()
        {
            var keyboard = Keyboard.current;
            var gamepad = Gamepad.current;
            bool toggle = (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
                || (gamepad != null && gamepad.startButton.wasPressedThisFrame);
            if (IsPaused)
            {
                MenuNavigation.KeepSelection(controlsPage.activeSelf ? controlsBack : firstSelected);
                if (toggle)
                {
                    if (controlsPage.activeSelf) ShowControls(false);
                    else Resume();
                }
                return;
            }
            if (!CanPause())
            {
                wasLocked = false;
                return;
            }
            bool locked = Cursor.lockState == CursorLockMode.Locked;
            if (toggle || (wasLocked && !locked)) Pause();
            wasLocked = locked;
        }

        void OnApplicationFocus(bool focused)
        {
            if (!focused && !IsPaused && CanPause()) Pause();
        }

        bool CanPause() => controller != null && controller.enabled && Time.timeScale > 0f;

        public void Pause()
        {
            IsPaused = true;
            timeScaleBefore = Time.timeScale;
            Time.timeScale = 0f;
            AudioListener.pause = true;
            PlayerControls.SetEnabled(player, false); // also frees the cursor
            panel.SetActive(true);
            ShowControls(false);
        }

        public void Resume()
        {
            if (!IsPaused) return;
            IsPaused = false;
            panel.SetActive(false);
            AudioListener.pause = false;
            Time.timeScale = timeScaleBefore;
            PlayerControls.SetEnabled(player, true); // also locks the cursor again
            wasLocked = false; // a browser only locks it again on the next click
        }

        // Starts the level again. Forms scanned during this attempt are lost, as when caught.
        public void Restart()
        {
            Leave();
            UnlockedShapes.ForgetSinceLevelStart();
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void GoToMainMenu()
        {
            Leave();
            MainMenu.Open();
        }

        public void ShowControls(bool show)
        {
            mainPage.SetActive(!show);
            controlsPage.SetActive(show);
            EventSystem.current?.SetSelectedGameObject(show ? controlsBack : firstSelected);
        }

        public void SetVolume(float value) => GameSettings.Volume = value;
        public void SetMusicVolume(float value) => GameSettings.MusicVolume = value;
        public void SetSensitivity(float value) => GameSettings.Sensitivity = value;

        void Leave()
        {
            IsPaused = false;
            AudioListener.pause = false;
            Time.timeScale = 1f;
        }
    }
}

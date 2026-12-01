using System;
using ShapeShifty.Audio;
using ShapeShifty.Shapes;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ShapeShifty.UI
{
    // The title screen: Play starts from the first level; Levels jumps to any level, with the
    // forms the player would have scanned by then; Controls lists the keys; Quit (not in a web
    // build, where there's nothing to quit to). Coming back here starts a fresh run, so every
    // scanned form is forgotten. Esc or a gamepad's B goes back from a sub-page.
    public class MainMenu : MonoBehaviour
    {
        public const string SceneName = "MainMenu";

        [Serializable]
        public class Level
        {
            public string scene;
            public string title;
            [Tooltip("Forms the player has scanned by the start of this level.")]
            public ShapeDefinition[] forms;
        }

        [SerializeField] Level[] levels;

        [Header("Pages")]
        [SerializeField] GameObject mainPage;
        [SerializeField] GameObject levelsPage;
        [SerializeField] GameObject controlsPage;

        [Header("Buttons")]
        [SerializeField] Button playButton;
        [SerializeField] Button levelsButton;
        [SerializeField] Button controlsButton;
        [SerializeField] Button quitButton;
        [Tooltip("Copied once for each level, into the same parent. Keep it switched off.")]
        [SerializeField] Button levelButtonTemplate;
        [SerializeField] Button levelsBack;
        [SerializeField] Button controlsBack;

        Button firstLevel;

        void Start()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            UnlockedShapes.ForgetAll();

            playButton.onClick.AddListener(() =>
            {
                ShapeShifty.Levels.OpeningCutscene.Requested = true;
                Load(levels[0]);
            });
            levelsButton.onClick.AddListener(() => Show(levelsPage));
            controlsButton.onClick.AddListener(() => Show(controlsPage));
            levelsBack.onClick.AddListener(() => Show(mainPage));
            controlsBack.onClick.AddListener(() => Show(mainPage));
            if (Application.platform == RuntimePlatform.WebGLPlayer) quitButton.gameObject.SetActive(false);
            else quitButton.onClick.AddListener(Quit);

            foreach (var level in levels)
            {
                var button = Instantiate(levelButtonTemplate, levelButtonTemplate.transform.parent);
                button.name = level.scene + "Button";
                button.GetComponentInChildren<TMP_Text>().text = level.title;
                button.onClick.AddListener(() => Load(level));
                button.gameObject.SetActive(true);
                if (firstLevel == null) firstLevel = button;
            }
            Show(mainPage, false);
        }

        void Update()
        {
            MenuNavigation.KeepSelection(mainPage.activeSelf ? playButton.gameObject
                : controlsPage.activeSelf ? controlsBack.gameObject : firstLevel != null ? firstLevel.gameObject : null);
            if (mainPage.activeSelf) return;
            var keyboard = Keyboard.current;
            var gamepad = Gamepad.current;
            if ((keyboard != null && keyboard.escapeKey.wasPressedThisFrame) || (gamepad != null && gamepad.buttonEast.wasPressedThisFrame))
                Show(mainPage);
        }

        void Show(GameObject page, bool click = true)
        {
            if (click) Sfx.Play(Sound.UiClick);
            mainPage.SetActive(page == mainPage);
            levelsPage.SetActive(page == levelsPage);
            controlsPage.SetActive(page == controlsPage);
            Button first = page == mainPage ? playButton : page == controlsPage ? controlsBack : firstLevel;
            if (first != null) EventSystem.current.SetSelectedGameObject(first.gameObject);
        }

        // A fresh run from this level, with the forms scanned in the levels before it.
        void Load(Level level)
        {
            Sfx.Play(Sound.UiClick);
            UnlockedShapes.ForgetAll();
            foreach (var form in level.forms) UnlockedShapes.Unlock(form);
            SceneManager.LoadScene(level.scene);
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // Unpauses (the caught screen freezes time) and comes back here.
        public static void Open()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            SceneManager.LoadScene(SceneName);
        }
    }
}

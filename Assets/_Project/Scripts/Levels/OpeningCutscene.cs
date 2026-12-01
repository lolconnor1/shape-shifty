using System.Collections;
using System.Collections.Generic;
using ShapeShifty.Audio;
using ShapeShifty.Player;
using TMPro;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ShapeShifty.Levels
{
    // The story's opening, in the first level: the getaway van comes up the track, a shot of
    // the poster for the zoo's star attraction, then the van parks, the burglar gets out and
    // walks to where the player starts, and the level's own intro (LevelIntro) carries on.
    // Only after Play on the title screen, not a level picked from the list or a restart.
    // The same keys as the level intro skip it. Until it plays, the van just sits parked.
    [DefaultExecutionOrder(-50)] // before LevelIntro, which waits for it
    public class OpeningCutscene : MonoBehaviour
    {
        [SerializeField] CinemachineCamera shotCamera;

        [Header("Van")]
        [SerializeField] GetawayVan van;
        [Tooltip("The van's way in, in order. It parks at the last point; where the van sits in the scene should match it.")]
        [SerializeField] Transform[] drivePath;
        [SerializeField] float driveTime = 9f;

        [Header("Burglar")]
        [Tooltip("A model of the player, kept hidden until they get out of the van.")]
        [SerializeField] Transform burglar;
        [SerializeField] float walkSpeed = 1.6f;

        [Header("Shots")]
        [Tooltip("Watches the van come up the track.")]
        [SerializeField] Transform wideShot;
        [SerializeField] float wideTime = 4.5f;
        [Tooltip("The poster: the camera creeps towards it.")]
        [SerializeField] Transform posterShot;
        [SerializeField] float posterTime = 4f;
        [SerializeField] float posterPush = 1.2f;
        [Tooltip("Where the van parks and the burglar gets out.")]
        [SerializeField] Transform arrivalShot;
        [SerializeField] float holdAtEnd = 2.5f;
        [Tooltip("One line for each part: the van, the poster, the burglar getting out, the burglar at the start.")]
        [SerializeField, TextArea] string[] captions = new string[4];

        [Header("Screen")]
        [SerializeField] RectTransform topBar;
        [SerializeField] RectTransform bottomBar;
        [SerializeField] float barHeight = 120f;
        [SerializeField] CanvasGroup captionGroup;
        [SerializeField] TMP_Text caption;
        [SerializeField] CanvasGroup screenFade;
        [SerializeField] float fadeInTime = 1.2f;
        [SerializeField] Canvas[] hideDuring;
        [Tooltip("Takes over when the opening's done. Without it (or if it's played already), this hands back to the player itself.")]
        [SerializeField] LevelIntro levelIntro;

        // Set by the title screen's Play button: the next opening to load plays.
        public static bool Requested;
        public static bool Running { get; private set; }

        const float MaxStep = 1f / 30f;
        static float Step => Mathf.Min(Time.deltaTime, MaxStep);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetForPlaySession()
        {
            Requested = false;
            Running = false;
        }

        InputAction skipAction;
        GameObject player;
        readonly List<Renderer> hiddenPlayer = new List<Renderer>();
        List<Vector3> path;
        Vector3 parkedAt;
        Quaternion parkedFacing;
        float driven;

        void Awake()
        {
            shotCamera.enabled = false;
            burglar.gameObject.SetActive(false);
            if (!Requested) return;
            Requested = false;
            Running = true;
            if (screenFade != null) screenFade.alpha = 1f;
            skipAction = new InputAction("Skip", InputActionType.Button);
            foreach (var binding in new[] { "<Keyboard>/space", "<Keyboard>/enter", "<Keyboard>/escape", "<Mouse>/leftButton", "<Gamepad>/buttonSouth", "<Gamepad>/start" })
                skipAction.AddBinding(binding);
        }

        void OnDestroy()
        {
            if (skipAction != null)
            {
                Running = false;
                skipAction.Dispose();
            }
        }

        IEnumerator Start()
        {
            if (!Running) yield break;
            player = GameObject.FindWithTag("Player");
            PlayerControls.SetEnabled(player, false);
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            foreach (var canvas in hideDuring) if (canvas != null) canvas.enabled = false;
            ShowPlayer(false);

            var brain = Camera.main.GetComponent<CinemachineBrain>();
            var blend = brain.DefaultBlend;
            brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.Cut, 0f);
            shotCamera.enabled = true;
            skipAction.Enable();

            parkedAt = van.transform.position;
            parkedFacing = van.transform.rotation;
            path = new List<Vector3>();
            foreach (var point in drivePath) path.Add(point.position);
            Drive(0f);

            yield return Shots();

            skipAction.Disable();
            burglar.gameObject.SetActive(false);
            ShowPlayer(true);
            van.transform.SetPositionAndRotation(parkedAt, parkedFacing);
            van.DoorOpen = 0f;
            if (screenFade != null) screenFade.alpha = 0f;
            brain.DefaultBlend = blend;
            bool introNext = levelIntro != null && levelIntro.WillPlay;
            Running = false;
            if (introNext)
            {
                // The level intro cuts to its own camera this frame.
                yield return null;
                shotCamera.enabled = false;
                yield break;
            }

            // Nothing else to show: glide back to the player's camera.
            const float back = 1.5f;
            brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, back);
            shotCamera.enabled = false;
            for (float t = 0f; t < back; t += Step)
            {
                Bars(1f - t / back);
                yield return null;
            }
            Bars(0f);
            brain.DefaultBlend = blend;
            foreach (var canvas in hideDuring) if (canvas != null) canvas.enabled = true;
            PlayerControls.SetEnabled(player, true);
        }

        IEnumerator Shots()
        {
            // 1. The van comes up the track.
            Say(0);
            PlaceCamera(wideShot);
            for (float t = 0f; t < wideTime; t += Step)
            {
                if (screenFade != null) screenFade.alpha = 1f - Mathf.Clamp01(t / fadeInTime);
                Drive(Step);
                Vector3 look = van.transform.position + Vector3.up * 1.2f - shotCamera.transform.position;
                shotCamera.transform.rotation = Quaternion.Slerp(shotCamera.transform.rotation, Quaternion.LookRotation(look), 1f - Mathf.Exp(-3f * Step));
                Bars(1f);
                if (Skip()) yield break;
                yield return null;
            }
            if (screenFade != null) screenFade.alpha = 0f;

            // 2. The poster.
            Say(1);
            PlaceCamera(posterShot);
            for (float t = 0f; t < posterTime; t += Step)
            {
                Drive(Step);
                shotCamera.transform.position = posterShot.position + posterShot.forward * (posterPush * Mathf.SmoothStep(0f, 1f, t / posterTime));
                if (Skip()) yield break;
                yield return null;
            }

            // 3. The van parks and the burglar gets out.
            PlaceCamera(arrivalShot);
            while (driven < driveTime)
            {
                Drive(Step);
                if (Skip()) yield break;
                yield return null;
            }
            for (float t = 0f; t < 0.4f; t += Step)
            {
                if (Skip()) yield break;
                yield return null;
            }
            Say(2);
            Sfx.Play(Sound.Interact, van.DoorStep.position);
            for (float t = 0f; t < 0.5f; t += Step)
            {
                van.DoorOpen = t / 0.5f;
                if (Skip()) yield break;
                yield return null;
            }
            van.DoorOpen = 1f;

            Vector3 from = van.DoorStep.position;
            Vector3 to = player.transform.position;
            burglar.position = from;
            Vector3 way = to - from;
            way.y = 0f;
            burglar.rotation = Quaternion.LookRotation(way);
            burglar.gameObject.SetActive(true);
            float walk = way.magnitude / walkSpeed;
            for (float t = 0f; t < walk; t += Step)
            {
                burglar.position = Vector3.Lerp(from, to, t / walk);
                if (Skip()) yield break;
                yield return null;
            }
            burglar.position = to;
            Quaternion facing = burglar.rotation;
            Say(3);
            Sfx.Play(Sound.Scanned);
            for (float t = 0f; t < holdAtEnd; t += Step)
            {
                burglar.rotation = Quaternion.Slerp(facing, player.transform.rotation, Mathf.SmoothStep(0f, 1f, t / 0.6f));
                if (t < 0.4f) van.DoorOpen = 1f - t / 0.4f;
                else if (van.DoorOpen > 0f)
                {
                    van.DoorOpen = 0f;
                    Sfx.Play(Sound.HatchShut, van.DoorStep.position, 0.6f);
                }
                if (Skip()) yield break;
                yield return null;
            }
        }

        // Moves the van on along its way in: quick at first, slowing to a stop where it parks.
        void Drive(float step)
        {
            driven = Mathf.Min(driven + step, driveTime);
            float u = driven / driveTime;
            float k = 1f - (1f - u) * (1f - u);
            if (u >= 1f)
            {
                van.transform.SetPositionAndRotation(parkedAt, parkedFacing);
                return;
            }
            Vector3 here = LevelIntro.PointOnPath(path, k);
            Vector3 ahead = LevelIntro.PointOnPath(path, Mathf.Min(1f, k + 0.01f));
            Quaternion facing = (ahead - here).sqrMagnitude > 0.0001f ? Quaternion.LookRotation(ahead - here) : van.transform.rotation;
            // Settles to exactly how it's parked over the last stretch.
            float settle = Mathf.SmoothStep(0f, 1f, (k - 0.97f) / 0.03f);
            van.transform.SetPositionAndRotation(here, Quaternion.Slerp(facing, parkedFacing, settle));
        }

        void PlaceCamera(Transform shot) => shotCamera.transform.SetPositionAndRotation(shot.position, shot.rotation);

        void Say(int line)
        {
            if (line < captions.Length) caption.text = captions[line];
        }

        bool Skip()
        {
            return skipAction.WasPressedThisFrame();
        }

        void ShowPlayer(bool show)
        {
            if (!show)
            {
                hiddenPlayer.Clear();
                foreach (var r in player.GetComponentsInChildren<Renderer>())
                    if (r.enabled)
                    {
                        r.enabled = false;
                        hiddenPlayer.Add(r);
                    }
                return;
            }
            foreach (var r in hiddenPlayer) if (r != null) r.enabled = true;
            hiddenPlayer.Clear();
        }

        void Bars(float amount)
        {
            float eased = Mathf.SmoothStep(0f, 1f, amount);
            topBar.sizeDelta = new Vector2(topBar.sizeDelta.x, barHeight * eased);
            bottomBar.sizeDelta = new Vector2(bottomBar.sizeDelta.x, barHeight * eased);
            captionGroup.alpha = eased;
        }
    }
}

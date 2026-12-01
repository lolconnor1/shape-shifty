using System.Collections;
using System.Collections.Generic;
using ShapeShifty.AI;
using ShapeShifty.Audio;
using ShapeShifty.Player;
using ShapeShifty.UI;
using TMPro;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ShapeShifty.Levels
{
    // The end of the game, when the player reaches the getaway van with the goose: the burglar's
    // in the van, the goose rides on the roof, the gate drops and the van speeds off down the
    // road into the night with the camera chasing it. Then the credits roll over the road as
    // the camera tilts up to the sky, and it's back to the title screen.
    // Skipping during the drive jumps to the credits; skipping the credits ends them.
    public class EndingCutscene : MonoBehaviour
    {
        [SerializeField] CinemachineCamera shotCamera;

        [Header("Van")]
        [SerializeField] GetawayVan van;
        [Tooltip("The road out, in order, starting where the van's parked.")]
        [SerializeField] Transform[] drivePath;
        [SerializeField] float topSpeed = 16f;
        [SerializeField] float accelerateTime = 3f;
        [Tooltip("Drops into the ground to let the van out.")]
        [SerializeField] Transform gate;
        [SerializeField] float gateDrop = 3.2f;
        [SerializeField] float gateTime = 1.5f;

        [Header("Camera")]
        [Tooltip("Where the camera starts, behind the van.")]
        [SerializeField] Transform cameraStart;
        [Tooltip("Seconds the camera chases the van before it lets it go and the credits start.")]
        [SerializeField] float chaseTime = 6f;
        [Tooltip("Where the camera chases from, relative to the van.")]
        [SerializeField] Vector3 chaseOffset = new Vector3(0f, 2.6f, -9f);
        [Tooltip("How far (degrees) the camera tilts up towards the sky over the credits.")]
        [SerializeField] float creditsTilt = 28f;
        [SerializeField, TextArea] string captionText = "The Golden Goose is ours!";
        [Tooltip("How big the goose is riding on the van's roof.")]
        [SerializeField] float gooseSize = 1.1f;
        [Tooltip("Switched off when it starts, e.g. the exit's glowing beam.")]
        [SerializeField] GameObject[] hideOnStart;

        [Header("Credits")]
        [SerializeField] TextAsset credits;
        [SerializeField] CanvasGroup creditsGroup;
        [Tooltip("Scrolls up from below the screen until it's gone off the top.")]
        [SerializeField] RectTransform creditsRoll;
        [SerializeField] TMP_Text creditsText;
        [Tooltip("Canvas units per second.")]
        [SerializeField] float creditsSpeed = 70f;

        [Header("Screen")]
        [SerializeField] Canvas ownCanvas;
        [SerializeField] RectTransform topBar;
        [SerializeField] RectTransform bottomBar;
        [SerializeField] float barHeight = 120f;
        [SerializeField] CanvasGroup captionGroup;
        [SerializeField] TMP_Text caption;
        [SerializeField] CanvasGroup screenFade;

        const float MaxStep = 1f / 30f;
        static float Step => Mathf.Min(Time.deltaTime, MaxStep);

        public static bool Playing { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetForPlaySession() => Playing = false;

        InputAction skipAction;
        List<Vector3> path;
        float pathLength, travelled, speed;

        void Awake()
        {
            shotCamera.enabled = false;
            ownCanvas.enabled = false;
            skipAction = new InputAction("Skip", InputActionType.Button);
            foreach (var binding in new[] { "<Keyboard>/space", "<Keyboard>/enter", "<Keyboard>/escape", "<Mouse>/leftButton", "<Gamepad>/buttonSouth", "<Gamepad>/start" })
                skipAction.AddBinding(binding);
        }

        void OnDestroy()
        {
            skipAction.Dispose();
            Playing = false;
        }

        public void Play()
        {
            if (Playing) return;
            Playing = true;
            StartCoroutine(Run());
        }

        IEnumerator Run()
        {
            var player = GameObject.FindWithTag("Player");
            PlayerControls.SetEnabled(player, false);
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            foreach (var dog in FindObjectsByType<GuardDog>(FindObjectsSortMode.None)) dog.enabled = false;
            foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                if (canvas != ownCanvas && canvas.isRootCanvas) canvas.enabled = false;
            ownCanvas.enabled = true;
            creditsGroup.alpha = 0f;
            Bars(0f);

            // Into the van, under cover of a quick fade.
            for (float t = 0f; t < 0.5f; t += Step)
            {
                screenFade.alpha = t / 0.5f;
                yield return null;
            }
            screenFade.alpha = 1f;
            foreach (var thing in hideOnStart) if (thing != null) thing.SetActive(false);
            var goose = FindFirstObjectByType<GoldenGoose>();
            if (goose != null && goose.IsCarried) goose.Ride(van.RoofSeat, gooseSize);
            foreach (var r in player.GetComponentsInChildren<Renderer>()) r.enabled = false;

            var brain = Camera.main.GetComponent<CinemachineBrain>();
            brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.Cut, 0f);
            shotCamera.transform.SetPositionAndRotation(cameraStart.position, cameraStart.rotation);
            shotCamera.enabled = true;
            caption.text = captionText;
            Bars(1f);
            path = new List<Vector3>();
            foreach (var point in drivePath) path.Add(point.position);
            for (int i = 1; i < path.Count; i++) pathLength += Vector3.Distance(path[i - 1], path[i]);
            yield return null; // let the camera cut before the fade lifts
            skipAction.Enable();

            yield return Getaway();
            yield return Credits();

            for (float t = 0f; t < 1f; t += Step)
            {
                screenFade.alpha = Mathf.Max(screenFade.alpha, t);
                yield return null;
            }
            Playing = false;
            MainMenu.Open();
        }

        IEnumerator Getaway()
        {
            Vector3 velocity = Vector3.zero;
            float gateFrom = gate != null ? gate.position.y : 0f;
            bool gateSounded = false;
            for (float t = 0f; t < chaseTime + gateTime; t += Step)
            {
                screenFade.alpha = 1f - Mathf.Clamp01(t / 0.6f);
                if (gate != null && t > 0.3f)
                {
                    if (!gateSounded)
                    {
                        gateSounded = true;
                        Sfx.Play(Sound.HatchMove, gate.position);
                    }
                    var p = gate.position;
                    p.y = gateFrom - gateDrop * Mathf.SmoothStep(0f, 1f, (t - 0.3f) / gateTime);
                    gate.position = p;
                }
                // Off once the gate's most of the way down.
                if (t > gateTime * 0.8f) DriveOn(Step);

                Vector3 want = van.transform.TransformPoint(chaseOffset);
                Vector3 position = t < gateTime ? shotCamera.transform.position : Vector3.SmoothDamp(shotCamera.transform.position, want, ref velocity, 0.6f, Mathf.Infinity, Step);
                Vector3 look = van.transform.position + Vector3.up * 1.4f - position;
                shotCamera.transform.SetPositionAndRotation(position, Quaternion.Slerp(shotCamera.transform.rotation, Quaternion.LookRotation(look), 1f - Mathf.Exp(-5f * Step)));
                if (skipAction.WasPressedThisFrame()) break;
                yield return null;
            }
            screenFade.alpha = 0f;
            if (gate != null)
            {
                var p = gate.position;
                p.y = gateFrom - gateDrop;
                gate.position = p;
            }
        }

        IEnumerator Credits()
        {
            Music.PlayCredits();
            creditsText.text = credits != null ? credits.text : "";
            Canvas.ForceUpdateCanvases();
            float rollHeight = creditsText.preferredHeight;
            creditsRoll.sizeDelta = new Vector2(creditsRoll.sizeDelta.x, rollHeight);
            float screenHeight = ((RectTransform)ownCanvas.transform).rect.height;
            float from = -rollHeight, to = screenHeight;
            float duration = (to - from) / creditsSpeed;
            Quaternion startLook = shotCamera.transform.rotation;
            Quaternion skyLook = Quaternion.AngleAxis(-creditsTilt, shotCamera.transform.right) * startLook;
            for (float t = 0f; t < duration; t += Step)
            {
                DriveOn(Step);
                creditsGroup.alpha = Mathf.Clamp01(t / 1.5f);
                captionGroup.alpha = 1f - Mathf.Clamp01(t / 1.5f);
                creditsRoll.anchoredPosition = new Vector2(creditsRoll.anchoredPosition.x, Mathf.Lerp(from, to, t / duration));
                shotCamera.transform.rotation = Quaternion.Slerp(startLook, skyLook, Mathf.SmoothStep(0f, 1f, t / duration));
                if (skipAction.WasPressedThisFrame()) yield break;
                yield return null;
            }
        }

        // The van speeds up to its top speed along the road, and is gone at the end of it.
        void DriveOn(float step)
        {
            if (travelled >= pathLength)
            {
                van.gameObject.SetActive(false);
                return;
            }
            speed = Mathf.MoveTowards(speed, topSpeed, topSpeed / accelerateTime * step);
            travelled = Mathf.Min(pathLength, travelled + speed * step);
            float k = travelled / pathLength;
            Vector3 here = LevelIntro.PointOnPath(path, k);
            Vector3 ahead = LevelIntro.PointOnPath(path, Mathf.Min(1f, k + 2f / pathLength));
            if ((ahead - here).sqrMagnitude > 0.0001f) van.transform.SetPositionAndRotation(here, Quaternion.LookRotation(ahead - here));
            else van.transform.position = here;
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

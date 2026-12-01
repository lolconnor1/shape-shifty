using UnityEngine;
using UnityEngine.InputSystem;

namespace ShapeShifty.Player
{
    // Mouse / right-stick look. Rotates the camera target that the Cinemachine
    // third-person camera follows, independently of the player's body.
    // Esc frees the cursor; clicking the game view locks it again.
    public class PlayerLook : MonoBehaviour
    {
        [SerializeField] InputActionAsset inputActions;
        [SerializeField] Transform cameraTarget;

        [Header("Sensitivity")]
        [Tooltip("Degrees per pixel of mouse movement.")]
        [SerializeField] float mouseSensitivity = 0.1f;
        [Tooltip("Degrees per second at full stick deflection.")]
        [SerializeField] float stickSensitivity = 180f;
        [SerializeField] bool invertY;

        [Header("Limits")]
        [SerializeField] float minPitch = -40f;
        [SerializeField] float maxPitch = 70f;

        InputAction lookAction;
        float yaw, pitch;
        float usualMouseMove;

        void Awake()
        {
            lookAction = inputActions.FindActionMap("Player", true).FindAction("Look", true);
            Vector3 start = cameraTarget.eulerAngles;
            yaw = start.y;
            pitch = start.x > 180f ? start.x - 360f : start.x;
        }

        void OnEnable()
        {
            lookAction.Enable();
            SetCursorLocked(true);
        }

        void OnDisable() => SetCursorLocked(false);

        void Update()
        {
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
                SetCursorLocked(false);
            else if (mouse != null && mouse.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked)
                SetCursorLocked(true);

            Vector2 look = lookAction.ReadValue<Vector2>();
            bool fromGamepad = lookAction.activeControl?.device is Gamepad;
            if (fromGamepad)
                look *= stickSensitivity * Time.deltaTime;
            else if (Cursor.lockState != CursorLockMode.Locked)
                look = Vector2.zero;
            else
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                look = DropSpike(look, ref usualMouseMove);
#endif
                look *= mouseSensitivity * ShapeShifty.UI.GameSettings.Sensitivity;
            }

            yaw += look.x;
            pitch = Mathf.Clamp(pitch + (invertY ? look.y : -look.y), minPitch, maxPitch);
            cameraTarget.rotation = Quaternion.Euler(pitch, yaw, 0f);
        }

        // Browsers sometimes report one wildly wrong mouse movement while the mouse is locked
        // (a known Chrome/Edge bug, worst when the mouse moves fast), which spun the camera to a
        // random angle. A movement far bigger than the mouse has been moving lately is dropped.
        // A real sudden flick loses a frame or two at most: the "usual" amount catches up fast.
        public static Vector2 DropSpike(Vector2 move, ref float usual)
        {
            const float AlwaysFine = 250f; // pixels in one frame
            const float TimesUsual = 4f;
            float size = move.magnitude;
            float limit = Mathf.Max(AlwaysFine, usual * TimesUsual);
            usual = Mathf.Lerp(usual, Mathf.Min(size, limit), 0.3f);
            return size > limit ? Vector2.zero : move;
        }

        static void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}

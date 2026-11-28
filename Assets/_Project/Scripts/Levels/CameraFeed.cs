using ShapeShifty.AI;
using ShapeShifty.Combat;
using UnityEngine;
using UnityEngine.Events;

namespace ShapeShifty.Levels
{
    // A security camera wired to a monitor in the security office. A poo on the lens (its
    // Bullseye) blinds it: the lens gets a splat, the camera stops seeing, its monitor goes
    // brown, and On Blinded goes off (e.g. sending the watchman to wipe it). Wipe() cleans it.
    // Power Off kills the camera and its monitor for good.
    // With a Feed Camera, the monitor shows what the camera sees, live, while the player's
    // near enough to look at it (Live Range from the monitor).
    [RequireComponent(typeof(SecurityCamera), typeof(VisionCone))]
    public class CameraFeed : MonoBehaviour
    {
        [SerializeField] Bullseye lens;
        [Tooltip("Shown on the lens while it's mucky.")]
        [SerializeField] GameObject splat;
        [SerializeField] Renderer monitor;
        [SerializeField] Material feedOn;
        [SerializeField] Material feedMucky;
        [SerializeField] Material feedOff;
        [Header("Live Picture")]
        [Tooltip("Looks out of the lens; renders into the monitor. Optional.")]
        [SerializeField] Camera feedCamera;
        [SerializeField] Vector2Int feedSize = new Vector2Int(320, 200);
        [SerializeField] float liveRange = 26f;
        public UnityEvent onBlinded = new UnityEvent();

        SecurityCamera securityCamera;
        VisionCone vision;
        bool powered = true;
        RenderTexture picture;
        Material live;
        Transform player;

        public bool Blinded { get; private set; }

        void Awake()
        {
            securityCamera = GetComponent<SecurityCamera>();
            vision = GetComponent<VisionCone>();
            if (splat != null) splat.SetActive(false);
            if (feedCamera != null && feedOn != null)
            {
                picture = new RenderTexture(feedSize.x, feedSize.y, 16) { name = name + " Feed" };
                feedCamera.targetTexture = picture;
                feedCamera.enabled = false;
                live = new Material(feedOn) { name = name + " Live" };
                live.SetTexture("_BaseMap", picture);
                live.SetColor("_BaseColor", new Color(0.86f, 1f, 0.92f));
            }
            Show(live != null ? live : feedOn);
        }

        void Start()
        {
            var p = GameObject.FindWithTag("Player");
            if (p != null) player = p.transform;
        }

        void Update()
        {
            if (feedCamera == null) return;
            bool watching = powered && !Blinded && player != null && monitor != null
                && (player.position - monitor.transform.position).sqrMagnitude < liveRange * liveRange;
            if (feedCamera.enabled != watching) feedCamera.enabled = watching;
        }

        void OnDestroy()
        {
            if (picture != null) picture.Release();
            Destroy(picture);
            Destroy(live);
        }

        void OnEnable() { if (lens != null) lens.Hit += OnLensHit; }
        void OnDisable() { if (lens != null) lens.Hit -= OnLensHit; }

        void OnLensHit(Bullseye target) => Blind();

        public void Blind()
        {
            if (Blinded || !powered) return;
            Blinded = true;
            if (splat != null) splat.SetActive(true);
            vision.enabled = false;
            Show(feedMucky);
            onBlinded.Invoke();
        }

        public void Wipe()
        {
            if (!Blinded) return;
            Blinded = false;
            if (splat != null) splat.SetActive(false);
            if (lens != null) lens.ResetTarget();
            if (!powered) return;
            vision.enabled = true;
            Show(live != null ? live : feedOn);
        }

        public void PowerOff()
        {
            if (!powered) return;
            powered = false;
            securityCamera.SwitchOff();
            Show(feedOff);
        }

        void Show(Material material)
        {
            if (monitor != null && material != null) monitor.sharedMaterial = material;
        }
    }
}

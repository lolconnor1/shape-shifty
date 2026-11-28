using System.Collections.Generic;
using ShapeShifty.UI;
using UnityEngine;

namespace ShapeShifty.AI
{
    // Walks a looping route of waypoints, pausing at each one to glance around. A route of
    // one point makes a guard who stays at their post, optionally sitting down.
    // As soon as the vision cone picks up the player, the employee stops and stares at
    // where they were last seen until detection drains away, then carries on.
    // Investigate() pulls them off their route to go and look at something, like a noise.
    // Stun() puts them out of action for a while, e.g. after an electric shock.
    // An escaped animal they spot (see ShapeDefinition.isAnimal) isn't caught on sight: they
    // shout and hurry after it, and only catch the player if they get close enough to grab
    // it. Out of sight for long enough, they give up and go and look where it was last seen.
    [RequireComponent(typeof(VisionCone))]
    public class EmployeePatrol : MonoBehaviour
    {
        [Header("Route")]
        [Tooltip("Walked in order, looping. Each point's forward (blue arrow) is the way the employee faces while waiting there.")]
        [SerializeField] Transform[] waypoints;
        [SerializeField] float walkSpeed = 1.6f;
        [SerializeField] float turnSpeed = 220f;
        [SerializeField] float waitTime = 3f;
        [Tooltip("How far the employee glances left and right while waiting.")]
        [SerializeField] float lookAroundAngle = 45f;
        [Tooltip("Sit down while waiting at a waypoint (e.g. at a desk): put a seat about 0.42 m high just behind the waypoint.")]
        [SerializeField] bool sitWhileWaiting;
        [Tooltip("The model. Its Animator plays the sitting animation (\"Sitting\"); it's also what shakes when stunned.")]
        [SerializeField] Transform visual;

        [Header("Investigating")]
        [Tooltip("Seconds between hearing something and getting up to look.")]
        [SerializeField] float reactionTime = 1.5f;
        [Tooltip("How far the employee glances left and right while looking at something.")]
        [SerializeField] float investigateLookAngle = 25f;

        [Header("Escaped Animals")]
        [Tooltip("Speed (m/s) they hurry after an escaped animal at. Slower than most animals can run.")]
        [SerializeField] float grabSpeed = 3.2f;
        [Tooltip("How close (m) they have to get, still seeing it, to grab it.")]
        [SerializeField] float grabRange = 1.3f;
        [Tooltip("Seconds spent looking round where it was last seen, after losing it.")]
        [SerializeField] float searchTime = 3f;

        [Header("Alert")]
        [Tooltip("The \"!\" and detection meter shown above the head while the employee is suspicious. Turned to face the camera.")]
        [SerializeField] GameObject alertIcon;
        [Tooltip("Scaled sideways from its left edge to show how close the employee is to spotting the player.")]
        [SerializeField] Transform meterFill;
        [SerializeField] Color meterEmptyColor = new Color(1f, 0.85f, 0.1f);
        [SerializeField] Color meterFullColor = new Color(1f, 0.1f, 0.05f);
        [Tooltip("The \"?\" shown above the head while investigating something. Turned to face the camera; its first child pops in and bobs.")]
        [SerializeField] GameObject investigateIcon;

        [Header("Stunned")]
        [Tooltip("How long (s) the shock itself lasts: shaking on the spot, before standing about dazed.")]
        [SerializeField] float shakeTime = 1.5f;
        [Tooltip("Spun above the head while dazed. Best placed under Visual, so it leans with the body.")]
        [SerializeField] GameObject dazedIcon;

        public static readonly List<EmployeePatrol> All = new List<EmployeePatrol>();

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        VisionCone vision;
        Renderer meterFillRenderer;
        MaterialPropertyBlock block;
        Transform viewCamera;
        int index;
        bool waiting;
        float waitTimer;
        Animator visualAnimator;
        Transform head;
        bool sittingNow;
        float seatTwist;
        static readonly int SittingId = Animator.StringToHash("Sitting");

        // Where the employee was sent by Investigate(), and for how long they look once there.
        bool investigating;
        Vector3 investigateSpot;
        Vector3 investigateFacing;
        float investigateTime;
        float investigateTimer;
        float reactionTimer;
        Transform investigateMark;
        float investigateIconTimer;

        float stunTimer;
        float stunElapsed;
        Vector3 visualRest;

        bool chasing;
        Transform player;

        // A job somewhere else (see Errand): walk the path there, work, walk it back.
        public class ErrandJob
        {
            public Vector3[] path;
            public Vector3 facing;
            public float speed = 2f;
            public float workTime = 5f;
            public System.Action arrived, done;
        }
        readonly Queue<ErrandJob> errands = new Queue<ErrandJob>();
        ErrandJob errand;
        int errandStep;
        float errandTimer, errandDelay;
        bool errandWorking, errandBack;

        public bool IsInvestigating => investigating;
        public bool IsStunned => stunTimer > 0f;
        public bool IsChasing => chasing;
        public bool IsOnErrand => errand != null || errands.Count > 0;
        // Out working somewhere else, not walking there or back.
        public bool IsAtWork => errand != null && errandWorking;

        // Queued behind any errand already under way.
        public void RunErrand(ErrandJob job) => errands.Enqueue(job);

        void Awake()
        {
            vision = GetComponent<VisionCone>();
            meterFillRenderer = meterFill.GetComponentInChildren<Renderer>();
            block = new MaterialPropertyBlock();
            if (visual == null) visual = transform.Find("Visual");
            visualAnimator = (visual != null ? visual : transform).GetComponentInChildren<Animator>();
            if (visualAnimator != null)
                foreach (var t in visualAnimator.GetComponentsInChildren<Transform>())
                    if (t.name == "Head") { head = t; break; }
            if (investigateIcon != null) investigateMark = investigateIcon.transform.GetChild(0);
            if (dazedIcon != null) dazedIcon.SetActive(false);
        }

        void OnEnable()
        {
            All.Add(this);
            vision.SpottedAnimal += OnSpottedAnimal;
        }

        void OnDisable()
        {
            All.Remove(this);
            vision.SpottedAnimal -= OnSpottedAnimal;
        }

        void Start()
        {
            viewCamera = Camera.main != null ? Camera.main.transform : null;
            var found = GameObject.FindWithTag("Player");
            if (found != null) player = found.transform;
        }

        void OnSpottedAnimal()
        {
            chasing = true;
            investigating = false;
            waiting = false;
            FloatingWord.Spawn(transform.position + Vector3.up * 2.3f, Shouts[Random.Range(0, Shouts.Length)], new Color(1f, 0.55f, 0.3f), 3f);
            var hud = FindFirstObjectByType<ShapeHud>();
            if (hud != null) hud.ShowMessage("You've been seen out of your enclosure! Get out of sight", 3.5f);
        }

        static readonly string[] Shouts = { "OI!", "HEY!", "GET BACK HERE!", "WHO LET YOU OUT?" };

        // Out of action for a while: stops dead, stops watching, shakes through the shock and
        // then stands about dazed until the time's up, and carries on with the route.
        public void Stun(float seconds)
        {
            if (!IsStunned && visual != null) visualRest = visual.localPosition;
            stunTimer = Mathf.Max(stunTimer, seconds);
            stunElapsed = 0f;
            investigating = false;
            waiting = false;
            chasing = false;
            vision.enabled = false;
        }

        // Leave the route, walk to spot, look the way facing points for lookTime seconds, then
        // go back to the route.
        public void Investigate(Vector3 spot, Vector3 facing, float lookTime)
        {
            investigating = true;
            investigateSpot = spot;
            investigateFacing = facing;
            investigateTime = lookTime;
            investigateTimer = 0f;
            reactionTimer = reactionTime;
            waiting = false;
        }

        void Update()
        {
            if (IsStunned)
            {
                Stunned();
                return;
            }
            if (chasing)
                Chase();
            else if (vision.Detection > 0f)
                TurnTowards(vision.LastSeenPosition - transform.position);
            else if (investigating)
                Investigating();
            else if (IsOnErrand)
                Errand();
            else if (waypoints.Length > 0)
                Patrol();
            UpdateSitting();
        }

        void Errand()
        {
            if (errand == null)
            {
                errand = errands.Dequeue();
                errandStep = 0;
                errandTimer = 0f;
                errandDelay = reactionTime;
                errandWorking = errandBack = false;
                waiting = false;
            }
            if (errandDelay > 0f)
            {
                errandDelay -= Time.deltaTime;
                return;
            }
            var path = errand.path;
            if (!errandBack)
            {
                if (errandStep < path.Length)
                {
                    if (WalkTo(path[errandStep], errand.speed)) errandStep++;
                    return;
                }
                if (!errandWorking)
                {
                    errandWorking = true;
                    errand.arrived?.Invoke();
                }
                errandTimer += Time.deltaTime;
                float glance = Mathf.Sin(errandTimer * 1.3f) * investigateLookAngle;
                TurnTowards(Quaternion.Euler(0f, glance, 0f) * errand.facing);
                if (errandTimer < errand.workTime) return;
                errandWorking = false;
                errandBack = true;
                errandStep = path.Length - 2;
                errand.done?.Invoke();
                return;
            }
            if (errandStep >= 0)
            {
                if (WalkTo(path[errandStep], errand.speed)) errandStep--;
                return;
            }
            errand = null;
        }

        // After an escaped animal: heads for where it was last seen, and grabs it if it's
        // still in view once in reach. Lost it: goes and has a look round there instead.
        void Chase()
        {
            if (!vision.Grabbing)
            {
                chasing = false;
                Vector3 facing = vision.LastSeenPosition - transform.position;
                Investigate(vision.LastSeenPosition, facing.sqrMagnitude > 0.01f ? facing : transform.forward, searchTime);
                reactionTimer = 0f;
                return;
            }
            WalkTo(vision.LastSeenPosition, grabSpeed);
            if (player == null || !vision.CanSeeTarget) return;
            Vector3 toPlayer = player.position - transform.position;
            toPlayer.y = 0f;
            if (toPlayer.magnitude <= grabRange)
            {
                chasing = false;
                vision.Catch();
            }
        }

        void Investigating()
        {
            if (reactionTimer > 0f)
            {
                reactionTimer -= Time.deltaTime;
                return;
            }
            if (!WalkTo(investigateSpot)) return;

            investigateTimer += Time.deltaTime;
            float glance = Mathf.Sin(investigateTimer / investigateTime * Mathf.PI * 2f) * investigateLookAngle;
            TurnTowards(Quaternion.Euler(0f, glance, 0f) * investigateFacing);
            if (investigateTimer >= investigateTime) investigating = false;
        }

        void Stunned()
        {
            stunTimer -= Time.deltaTime;
            stunElapsed += Time.deltaTime;
            if (stunTimer <= 0f)
            {
                stunTimer = 0f;
                vision.enabled = true;
                if (visual != null) visual.SetLocalPositionAndRotation(visualRest, Quaternion.identity);
                return;
            }
            if (visual == null) return;

            if (stunElapsed < shakeTime)
            {
                // Jolting about while the current runs through them.
                visual.SetLocalPositionAndRotation(
                    visualRest + new Vector3(Random.Range(-0.04f, 0.04f), 0f, Random.Range(-0.04f, 0.04f)),
                    Quaternion.Euler(Random.Range(-7f, 7f), 0f, Random.Range(-7f, 7f)));
            }
            else
            {
                // Then slumped forward, swaying.
                float t = stunElapsed - shakeTime;
                visual.SetLocalPositionAndRotation(visualRest,
                    Quaternion.Euler(14f + Mathf.Sin(t * 1.7f) * 4f, 0f, Mathf.Sin(t * 1.1f) * 7f));
            }
        }

        void UpdateSitting()
        {
            if (visualAnimator == null || !sitWhileWaiting) return;
            // Gets up for anything: something seen, a job to do, a chase, a shock.
            bool sitting = waiting && !investigating && !chasing && !IsStunned && !IsOnErrand && vision.Detection <= 0f;
            visualAnimator.SetBool(SittingId, sitting);
            sittingNow = sitting;
        }

        // After the camera has moved, so the icons face where the camera is this frame.
        void LateUpdate()
        {
            UpdateSeatedGlance();
            UpdateAlertIcon();
            UpdateInvestigateIcon();
            UpdateDazedIcon();
        }

        // Glancing about turns the employee (and what they can see), but someone sitting
        // down only turns their head: the body stays square to the seat, facing the way the
        // waypoint does. Eases back when they get up. After the Animator, so the head sticks.
        void UpdateSeatedGlance()
        {
            if (visual == null || !sitWhileWaiting || IsStunned || waypoints.Length == 0) return;
            float target = 0f;
            if (sittingNow)
            {
                Vector3 seat = waypoints[index].forward;
                seat.y = 0f;
                target = -Vector3.SignedAngle(seat, transform.forward, Vector3.up);
            }
            seatTwist = Mathf.MoveTowards(seatTwist, target, Time.deltaTime * (sittingNow ? 400f : 160f));
            visual.localRotation = Quaternion.Euler(0f, seatTwist, 0f);
            if (head != null && seatTwist != 0f) head.rotation = Quaternion.AngleAxis(-seatTwist, Vector3.up) * head.rotation;
        }

        void UpdateDazedIcon()
        {
            if (dazedIcon == null) return;
            bool show = IsStunned && stunElapsed >= shakeTime;
            if (dazedIcon.activeSelf != show) dazedIcon.SetActive(show);
            if (show) dazedIcon.transform.localRotation = Quaternion.Euler(0f, Time.time * 200f, 0f);
        }

        void Patrol()
        {
            Transform point = waypoints[index];
            if (waiting)
            {
                waitTimer += Time.deltaTime;
                float glance = Mathf.Sin(waitTimer / waitTime * Mathf.PI * 2f) * lookAroundAngle;
                TurnTowards(Quaternion.Euler(0f, glance, 0f) * point.forward);
                if (waitTimer >= waitTime)
                {
                    // A post rather than a route: just carry on waiting (and sitting).
                    if (waypoints.Length == 1) waitTimer = 0f;
                    else
                    {
                        waiting = false;
                        index = (index + 1) % waypoints.Length;
                    }
                }
                return;
            }

            if (WalkTo(point.position))
            {
                waiting = true;
                waitTimer = 0f;
            }
        }

        bool WalkTo(Vector3 destination) => WalkTo(destination, walkSpeed);

        // Steps towards destination; true once there.
        bool WalkTo(Vector3 destination, float speed)
        {
            Vector3 toPoint = destination - transform.position;
            toPoint.y = 0f;
            if (toPoint.sqrMagnitude < 0.01f) return true;

            TurnTowards(toPoint);
            // Turn on the spot first, then walk, so corners don't get cut.
            if (Vector3.Angle(transform.forward, toPoint) < 30f)
            {
                Vector3 goal = new Vector3(destination.x, transform.position.y, destination.z);
                transform.position = Vector3.MoveTowards(transform.position, goal, speed * Time.deltaTime);
            }
            return false;
        }

        void TurnTowards(Vector3 direction)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction), turnSpeed * Time.deltaTime);
        }

        void UpdateAlertIcon()
        {
            bool show = vision.Detection > 0f;
            if (alertIcon.activeSelf != show) alertIcon.SetActive(show);
            if (!show) return;

            FaceCamera(alertIcon.transform);
            meterFill.localScale = new Vector3(Mathf.Max(vision.Detection, 0.001f), 1f, 1f);
            block.SetColor(BaseColorId, Color.Lerp(meterEmptyColor, meterFullColor, vision.Detection));
            meterFillRenderer.SetPropertyBlock(block);
        }

        // The "?" while checking something out. Gives way to the "!" if the player is seen.
        void UpdateInvestigateIcon()
        {
            if (investigateIcon == null) return;
            bool show = investigating && vision.Detection <= 0f;
            if (investigateIcon.activeSelf != show)
            {
                investigateIcon.SetActive(show);
                investigateIconTimer = 0f;
            }
            if (!show) return;

            investigateIconTimer += Time.deltaTime;
            FaceCamera(investigateIcon.transform);
            // Pops in with a little overshoot, then bobs gently.
            float pop = Mathf.Clamp01(investigateIconTimer / 0.25f);
            investigateMark.localScale = Vector3.one * (Mathf.SmoothStep(0f, 1f, pop) * (1f + 0.25f * Mathf.Sin(pop * Mathf.PI)));
            investigateMark.localPosition = Vector3.up * (Mathf.Sin(investigateIconTimer * 4f) * 0.05f);
        }

        void FaceCamera(Transform icon)
        {
            if (viewCamera == null) return;
            Vector3 facing = viewCamera.forward;
            facing.y = 0f;
            if (facing.sqrMagnitude > 0.0001f) icon.rotation = Quaternion.LookRotation(facing);
        }
    }
}

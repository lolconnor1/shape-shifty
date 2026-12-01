using ShapeShifty.Audio;
using ShapeShifty.UI;
using UnityEngine;

namespace ShapeShifty.Levels
{
    // A goose perched somewhere (the gold one on the poster in the first level) that takes
    // fright when the player comes close: a honk, a hop, and off she flies, flapping, climbing
    // away in a curve until she's gone. Once per level load.
    public class StartledGoose : MonoBehaviour
    {
        [Tooltip("How close (m, across the ground) the player can get before she's off.")]
        [SerializeField] float scareDistance = 6f;
        [Tooltip("Which way she flies, roughly (she curves towards it).")]
        [SerializeField] Vector3 flyTowards = Vector3.forward;
        [SerializeField] float topSpeed = 9f;
        [SerializeField] float climbRate = 3.5f;
        [Tooltip("Seconds in the air before she's out of sight and gone.")]
        [SerializeField] float flightTime = 7f;
        [Tooltip("The model's wing bones; found by name (WingL / WingR) if left empty.")]
        [SerializeField] Transform wingL;
        [SerializeField] Transform wingR;

        Transform player;
        Quaternion wingLRest, wingRRest;
        float flying = -1f; // seconds since she took off; negative while perched
        float speed;

        void Awake()
        {
            foreach (var t in GetComponentsInChildren<Transform>(true))
            {
                if (wingL == null && t.name == "WingL") wingL = t;
                if (wingR == null && t.name == "WingR") wingR = t;
            }
            if (wingL != null) wingLRest = wingL.localRotation;
            if (wingR != null) wingRRest = wingR.localRotation;
        }

        void Start()
        {
            var found = GameObject.FindWithTag("Player");
            if (found != null) player = found.transform;
        }

        void Update()
        {
            if (flying < 0f)
            {
                if (player == null || OpeningCutscene.Running) return;
                Vector3 apart = player.position - transform.position;
                apart.y = 0f;
                if (apart.sqrMagnitude < scareDistance * scareDistance) TakeOff();
                return;
            }

            flying += Time.deltaTime;
            if (flying > flightTime)
            {
                gameObject.SetActive(false);
                return;
            }
            speed = Mathf.MoveTowards(speed, topSpeed, topSpeed * 0.8f * Time.deltaTime);
            Vector3 heading = flyTowards;
            heading.y = 0f;
            Vector3 forward = transform.forward;
            forward.y = 0f;
            forward = Vector3.RotateTowards(forward, heading.normalized, 1.5f * Time.deltaTime, 0f);
            transform.rotation = Quaternion.LookRotation(forward);
            // A hop up off the perch first, then a steady climb.
            float climb = flying < 0.4f ? 4f : climbRate;
            transform.position += forward * (speed * Time.deltaTime) + Vector3.up * (climb * Time.deltaTime);
        }

        void LateUpdate()
        {
            if (flying < 0f || wingL == null || wingR == null) return;
            float a = Mathf.Sin(Time.time * 22f) * 60f;
            Vector3 along = wingL.parent.InverseTransformDirection(transform.forward);
            wingL.localRotation = Quaternion.AngleAxis(a, along) * wingLRest;
            wingR.localRotation = Quaternion.AngleAxis(-a, along) * wingRRest;
        }

        void TakeOff()
        {
            flying = 0f;
            Sfx.Play(Sound.Honk, transform.position);
            FloatingWord.Spawn(transform.position + Vector3.up * 1.2f, "HONK!", new Color(1f, 0.84f, 0.3f), 3f);
        }
    }
}

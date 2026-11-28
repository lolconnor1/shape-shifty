using ShapeShifty.AI;
using ShapeShifty.Interaction;
using ShapeShifty.Player;
using UnityEngine;
using UnityEngine.Events;

namespace ShapeShifty.Levels
{
    // Someone who'll do the player a favour for a bone, like the crated wolf in Level 3 who
    // tugs the rope that unlatches the hut door. Bring a bone within Reach of Area (carried,
    // or thrown or dropped there) and they take it into Keep At (e.g. their mouth), say the
    // Thanks Line, and On Bribed goes off. Only once.
    public class BoneBribe : MonoBehaviour
    {
        [Tooltip("Where they are, e.g. the crate's collider.")]
        [SerializeField] Collider area;
        [SerializeField] float reach = 1.3f;
        [Tooltip("Where the bone ends up. Optional: without it the bone's eaten.")]
        [SerializeField] Transform keepAt;
        [Tooltip("Says the Thanks Line. Optional.")]
        [SerializeField] Chatter speaker;
        [SerializeField, TextArea] string thanksLine;
        [Tooltip("Seconds between taking the bone and On Bribed.")]
        [SerializeField] float delay = 1.2f;
        public UnityEvent onBribed = new UnityEvent();

        Transform player;
        PlayerCarry carry;
        float bribedAt = -1f;

        public bool Done { get; private set; }

        void Start()
        {
            var p = GameObject.FindWithTag("Player");
            if (p == null) return;
            player = p.transform;
            carry = p.GetComponent<PlayerCarry>();
        }

        void Update()
        {
            if (bribedAt >= 0f && Time.time >= bribedAt)
            {
                bribedAt = -1f;
                onBribed.Invoke();
            }
            if (Done || player == null) return;
            foreach (var bone in Bone.All)
            {
                if (bone.InFlight) continue;
                bool ours = carry != null && carry.Held == bone;
                if (bone.IsHeld && !ours) continue; // a wolf's got it
                Vector3 at = ours ? player.position : bone.transform.position;
                Vector3 nearest = area.ClosestPoint(at);
                nearest.y = at.y = 0f;
                if ((nearest - at).sqrMagnitude > reach * reach) continue;
                Take(bone, ours);
                return;
            }
        }

        void Take(Bone bone, bool fromPlayer)
        {
            Done = true;
            if (fromPlayer) carry.Surrender();
            if (keepAt != null) bone.PickUp(keepAt);
            else bone.Consume();
            if (speaker != null) speaker.Say(thanksLine, 4f);
            bribedAt = Time.time + delay;
        }
    }
}

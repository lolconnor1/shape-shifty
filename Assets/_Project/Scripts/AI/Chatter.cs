using ShapeShifty.UI;
using TMPro;
using UnityEngine;

namespace ShapeShifty.AI
{
    // Lines a member of staff says out loud, shown over their head: muttering to themselves
    // now and then while the player is close enough to overhear (Idle Lines), and whatever
    // they're told to Say, e.g. on setting off on an errand. Overheard grumbles are how a level
    // hints at what staff will react to, without a sign spelling it out.
    // While the speaker can't be seen (behind a wall, or off screen) the line goes across the
    // bottom of the screen instead, with their name, so it can still be read.
    public class Chatter : MonoBehaviour
    {
        [Tooltip("Shown before lines that go across the bottom of the screen.")]
        [SerializeField] string speakerName = "Staff";
        [Tooltip("Said the first time the player comes within Hearing Range. Optional.")]
        [SerializeField, TextArea] string greetLine;
        [Tooltip("Said one after another, in order, while the player's within Hearing Range.")]
        [SerializeField, TextArea] string[] idleLines;
        [SerializeField] float hearingRange = 14f;
        [Tooltip("Lines they're told to Say (e.g. setting off on an errand) carry this far.")]
        [SerializeField] float shoutRange = 24f;
        [Tooltip("Seconds between idle lines (at random in this range).")]
        [SerializeField] Vector2 idleGap = new Vector2(7f, 11f);
        [SerializeField] float lineTime = 3.5f;
        [SerializeField] float height = 2.45f;

        TextMeshPro text;
        MeshRenderer words;
        Transform player, viewCamera;
        EmployeePatrol patrol;
        float showUntil, nextIdle;
        int nextLine;
        bool greeted;
        string line;
        bool subtitled;
        readonly RaycastHit[] hits = new RaycastHit[8];

        void Awake()
        {
            patrol = GetComponent<EmployeePatrol>();
            var g = new GameObject("Speech");
            g.transform.SetParent(transform, false);
            g.transform.localPosition = Vector3.up * height;
            text = g.AddComponent<TextMeshPro>();
            text.fontSize = 2.2f;
            text.alignment = TextAlignmentOptions.Center;
            text.rectTransform.sizeDelta = new Vector2(5f, 1.5f);
            text.textWrappingMode = TextWrappingModes.Normal;
            text.color = Color.white;
            text.outlineWidth = 0.25f;
            text.outlineColor = new Color32(20, 20, 25, 255);
            text.text = "";
            words = text.GetComponent<MeshRenderer>();
            nextIdle = Time.time + Random.Range(2f, idleGap.y);
        }

        void Start()
        {
            var p = GameObject.FindWithTag("Player");
            if (p != null) player = p.transform;
            if (Camera.main != null) viewCamera = Camera.main.transform;
        }

        public void Say(string line) => Say(line, lineTime);

        public void Say(string line, float seconds) => Say(line, seconds, shoutRange);

        void Say(string said, float seconds, float carries)
        {
            if (string.IsNullOrEmpty(said)) return;
            if (player != null && (player.position - transform.position).sqrMagnitude > carries * carries) return;
            line = said;
            text.text = said;
            subtitled = false;
            showUntil = Time.time + seconds;
            nextIdle = Mathf.Max(nextIdle, showUntil + idleGap.x);
        }

        void Update()
        {
            bool busy = patrol != null && (patrol.IsChasing || patrol.IsStunned);
            bool inEarshot = player != null && (player.position - transform.position).sqrMagnitude < hearingRange * hearingRange;
            if (busy) showUntil = 0f;
            else if (inEarshot && !greeted)
            {
                greeted = true;
                if (!string.IsNullOrEmpty(greetLine)) Say(greetLine, lineTime + 1f, hearingRange);
                else nextIdle = Mathf.Min(nextIdle, Time.time + 1f);
            }
            else if (inEarshot && idleLines != null && idleLines.Length > 0 && Time.time >= nextIdle)
            {
                Say(idleLines[nextLine], lineTime, hearingRange);
                nextLine = (nextLine + 1) % idleLines.Length;
                nextIdle = Time.time + Random.Range(idleGap.x, idleGap.y) + lineTime;
            }
            text.enabled = Time.time < showUntil;
        }

        void LateUpdate()
        {
            if (!text.enabled || viewCamera == null)
            {
                if (subtitled) { Subtitles.Hide(line); subtitled = false; }
                return;
            }
            text.transform.rotation = Quaternion.LookRotation(text.transform.position - viewCamera.position);
            // Can't see them? Then the line goes along the bottom of the screen.
            float half = text.textBounds.extents.x;
            Vector3 across = viewCamera.right * half;
            bool seen = CanBeSeen(text.transform.position - Vector3.up * 0.5f, text.transform.position + Vector3.up * 0.35f - across, text.transform.position + Vector3.up * 0.35f + across);
            if (!seen && !subtitled)
            {
                Subtitles.Show(speakerName, line, showUntil - Time.time);
                subtitled = true;
            }
            else if (seen && subtitled)
            {
                Subtitles.Hide(line);
                subtitled = false;
            }
            // One or the other: the words over their head, or the subtitle.
            words.enabled = !subtitled;
        }

        // Their head is in view with nothing in the way, and the words over it fit on screen.
        bool CanBeSeen(Vector3 head, Vector3 wordsTopLeft, Vector3 wordsTopRight)
        {
            var cam = viewCamera.GetComponent<Camera>();
            if (cam != null)
            {
                Vector3 v = cam.WorldToViewportPoint(head);
                Vector3 l = cam.WorldToViewportPoint(wordsTopLeft), r = cam.WorldToViewportPoint(wordsTopRight);
                if (v.z <= 0f || v.y < 0.02f) return false;
                if (l.x < 0.01f || r.x > 0.99f || l.y > 0.95f || r.y > 0.95f) return false;
            }
            Vector3 from = viewCamera.position, to = head - from;
            int n = Physics.RaycastNonAlloc(from, to.normalized, hits, to.magnitude, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var t = hits[i].transform;
                if (t.IsChildOf(transform) || (player != null && t.IsChildOf(player.root))) continue;
                if (hits[i].collider.gameObject.layer == 2) continue; // see-through, e.g. glass
                return false;
            }
            return true;
        }
    }
}

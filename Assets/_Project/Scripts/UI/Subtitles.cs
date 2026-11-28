using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ShapeShifty.UI
{
    // One line of speech across the bottom of the screen, for someone the player can hear
    // but not see (behind a wall, or off screen): "Watchman: Back in a tick." Makes itself the
    // first time it's needed, so levels don't have to set it up.
    public class Subtitles : MonoBehaviour
    {
        static Subtitles instance;

        TMP_Text text;
        LayoutElement size;
        CanvasGroup group;
        float showUntil;

        public static void Show(string speaker, string line, float seconds)
        {
            if (string.IsNullOrEmpty(line)) return;
            if (instance == null) instance = Make();
            instance.text.text = string.IsNullOrEmpty(speaker) ? line : $"<color=#FFD36B>{speaker}:</color> {line}";
            instance.showUntil = Time.unscaledTime + seconds;
        }

        // Stops showing a line early, e.g. because its speaker came into view.
        public static void Hide(string line)
        {
            if (instance != null && instance.text.text.EndsWith(line)) instance.showUntil = 0f;
        }

        static Subtitles Make()
        {
            var root = new GameObject("Subtitles");
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 40;
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var panel = new GameObject("Panel", typeof(RectTransform));
            panel.transform.SetParent(root.transform, false);
            var rect = (RectTransform)panel.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = new Vector2(0f, 250f);
            var background = panel.AddComponent<Image>();
            background.color = new Color(0.05f, 0.05f, 0.07f, 0.72f);
            background.raycastTarget = false;
            var fitter = panel.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var layout = panel.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(22, 22, 10, 12);
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;

            var label = new GameObject("Text", typeof(RectTransform));
            label.transform.SetParent(panel.transform, false);
            var text = label.AddComponent<TextMeshProUGUI>();
            text.fontSize = 30f;
            text.color = Color.white;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            var size = label.AddComponent<LayoutElement>();
            size.preferredWidth = -1f;

            var s = root.AddComponent<Subtitles>();
            s.text = text;
            s.size = size;
            s.group = root.AddComponent<CanvasGroup>();
            s.group.alpha = 0f;
            s.group.blocksRaycasts = false;
            return s;
        }

        void Update()
        {
            // Long lines wrap rather than run off the screen.
            size.preferredWidth = Mathf.Min(text.GetPreferredValues(text.text, 9999f, 0f).x, 1100f);
            float target = Time.unscaledTime < showUntil ? 1f : 0f;
            group.alpha = Mathf.MoveTowards(group.alpha, target, Time.unscaledDeltaTime * 6f);
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
        }
    }
}

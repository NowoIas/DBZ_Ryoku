using System.Collections.Generic;
using UnityEngine;
using UIImage = UnityEngine.UI.Image;

namespace DBZ.UI
{
    // Bulle d'un message envoyé sur le canal « Carte » : sous le personnage qui parle, le suit, s'adapte au texte
    // (cadre de la box de l'util. en 9-slice, `chat_bulle`), sur autant de lignes qu'il faut (la bulle grandit).
    // Reste visible duration + perLetter × lettres, puis s'efface. Une bulle par personnage : un nouveau message la remplace.
    public class SpeechBubble : MonoBehaviour
    {
        public struct Settings
        {
            public Sprite frame;
            public PixelFont font;
            public Color textColor;
            public int maxTextWidth;    // px
            public int maxLines;
            public float duration, perLetter, fadeDuration;
            public int gapBelowFeet;    // px entre les pieds et le haut de la bulle
        }

        private const int TextLeft = 11;
        private const int TextTop = 9;
        private const int MinSize = 26;

        private static readonly Dictionary<Transform, SpeechBubble> shown = new Dictionary<Transform, SpeechBubble>();

        private Transform target;
        private RectTransform container;
        private RectTransform rect;
        private CanvasGroup group;
        private Settings settings;
        private float hideTime;
        private int height;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => shown.Clear();

        public static void Show(RectTransform container, Transform target, string text, Settings settings)
        {
            if (container == null || target == null || settings.font == null) return;
            if (shown.TryGetValue(target, out var old) && old != null) Destroy(old.gameObject);
            var go = new GameObject("SpeechBubble", typeof(RectTransform));
            go.transform.SetParent(container, false);
            var bubble = go.AddComponent<SpeechBubble>();
            bubble.Build(container, target, text, settings);
            shown[target] = bubble;
        }

        private void Build(RectTransform parent, Transform speaker, string text, Settings s)
        {
            container = parent;
            target = speaker;
            settings = s;
            rect = (RectTransform)transform;
            rect.anchorMin = rect.anchorMax = Vector2.zero;
            rect.pivot = new Vector2(0.5f, 1f);
            group = gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;

            var lines = Cut(text, s);
            int textWidth = 0;
            foreach (var line in lines) textWidth = Mathf.Max(textWidth, s.font.Width(line));
            int width = Mathf.Max(MinSize, textWidth + TextLeft * 2);
            height = Mathf.Max(MinSize, TextTop + lines.Count * s.font.LineHeight + 8);
            if ((width - MinSize) % 2 != 0) width++;     // rayures de l'intérieur : motif de 2 px
            if ((height - MinSize) % 2 != 0) height++;
            rect.sizeDelta = new Vector2(width, height);

            var image = gameObject.AddComponent<UIImage>();
            image.sprite = s.frame;
            image.type = UIImage.Type.Tiled;
            image.raycastTarget = false;

            for (int i = 0; i < lines.Count; i++)
            {
                var go = new GameObject($"Line{i}", typeof(RectTransform));
                var r = (RectTransform)go.transform;
                r.SetParent(transform, false);
                r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 1f);
                int lineWidth = s.font.Width(lines[i]);
                r.anchoredPosition = new Vector2(Mathf.Floor((width - lineWidth) / 2f), -(TextTop + i * s.font.LineHeight));
                r.sizeDelta = new Vector2(lineWidth + 2, s.font.LineHeight);
                var pixelText = go.AddComponent<PixelText>();
                pixelText.Configure(s.font, PixelText.Align.Left);
                pixelText.SetText(lines[i], s.textColor);
            }
            hideTime = Time.unscaledTime + s.duration + s.perLetter * text.Length;
            Place();
        }

        // Retour à la ligne à la largeur max (mot trop long coupé) ; maxLines > 0 : au-delà, la dernière ligne finit par « ... »
        private static List<string> Cut(string text, Settings s)
        {
            var lines = PixelText.WrapCut(text, s.font, s.maxTextWidth);
            for (int i = 0; i < lines.Count; i++) lines[i] = lines[i].Trim();
            if (s.maxLines <= 0 || lines.Count <= s.maxLines) return lines;
            lines.RemoveRange(s.maxLines, lines.Count - s.maxLines);
            string last = lines[s.maxLines - 1];
            while (last.Length > 0 && s.font.Width(last + "...") > s.maxTextWidth) last = last.Substring(0, last.Length - 1);
            lines[s.maxLines - 1] = last.TrimEnd() + "...";
            return lines;
        }

        private void LateUpdate()
        {
            if (target == null)
            {
                Destroy(gameObject);
                return;
            }
            float left = hideTime - Time.unscaledTime;
            if (left <= -settings.fadeDuration)
            {
                Destroy(gameObject);
                return;
            }
            group.alpha = left >= 0f ? 1f : 1f + left / Mathf.Max(0.01f, settings.fadeDuration);
            Place();
        }

        private void OnDestroy()
        {
            if (target != null && shown.TryGetValue(target, out var b) && b == this) shown.Remove(target);
        }

        // Sous les pieds du personnage (bas de sa case), au pixel du HUD
        private void Place()
        {
            var camera = Camera.main;
            if (camera == null) return;
            Vector3 feet = target.position + new Vector3(0f, -0.5f, 0f);
            Vector2 screen = camera.WorldToScreenPoint(feet);
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(container, screen, null, out var local)) return;
            local -= container.rect.min;   // depuis le coin bas-gauche du conteneur
            rect.anchoredPosition = new Vector2(Mathf.Round(local.x), Mathf.Round(local.y) - settings.gapBelowFeet);
        }
    }
}

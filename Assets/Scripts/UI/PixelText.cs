using System.Collections.Generic;
using UnityEngine;
using UIImage = UnityEngine.UI.Image;

namespace DBZ.UI
{
    // Texte écrit avec une PixelFont : une image par caractère, au pixel près, depuis le coin haut-gauche du rectangle.
    // Alignement dans la largeur du rectangle ; retour à la ligne par mots si maxCharsPerLine > 0.
    [RequireComponent(typeof(RectTransform))]
    public class PixelText : MonoBehaviour
    {
        public enum Align { Left, Center, Right }

        [SerializeField] private PixelFont font;
        [SerializeField] private string text = "";
        [SerializeField] private Color color = Color.white;
        [SerializeField] private Align alignment = Align.Left;
        [Tooltip("Caractères par ligne avant retour à la ligne (0 = une seule ligne)")]
        [SerializeField] private int maxCharsPerLine = 0;

        private readonly List<UIImage> images = new List<UIImage>();
        private bool built;

        private void OnEnable()
        {
            if (!built) Build();
        }

        // Réglage d'un texte créé par code (StatsPanel)
        public void Configure(PixelFont newFont, Align newAlignment)
        {
            font = newFont;
            alignment = newAlignment;
            if (built) Build();
        }

        // Retour à la ligne selon la largeur du rectangle (police proportionnelle), pour un texte créé par code
        public void SetWrap(bool wrap)
        {
            maxCharsPerLine = wrap ? 1 : 0;
            if (built) Build();
        }

        public string Text => text;
        // Nombre de lignes affichées (après retour à la ligne)
        public int LineCount { get; private set; }
        public int LineHeight => font != null ? font.LineHeight : 7;

        public void SetText(string value) => SetText(value, color);

        public void SetText(string value, Color newColor)
        {
            value ??= "";
            if (built && value == text && newColor == color) return;
            text = value;
            color = newColor;
            Build();
        }

        private void Build()
        {
            built = true;
            if (font == null) return;
            var rect = (RectTransform)transform;
            float width = rect.rect.width;
            // Police proportionnelle : retour à la ligne selon la largeur en pixels du rectangle
            var lines = maxCharsPerLine > 0 && font.IsProportional ? WrapToWidth(text, font, Mathf.FloorToInt(width)) : Wrap(text, maxCharsPerLine);

            LineCount = string.IsNullOrEmpty(text) ? 0 : lines.Count;
            int used = 0;
            for (int l = 0; l < lines.Count; l++)
            {
                string line = lines[l];
                int lineWidth = font.Width(line);
                float x0 = alignment == Align.Left ? 0f
                    : alignment == Align.Center ? Mathf.Floor((width - lineWidth) / 2f)
                    : width - lineWidth;
                float x = x0;
                for (int i = 0; i < line.Length; i++)
                {
                    Sprite sprite = font.Get(line[i]);
                    float charX = x;
                    x += font.AdvanceOf(line[i]);
                    if (sprite == null) continue;
                    var image = Image(used++);
                    image.sprite = sprite;
                    image.color = color;
                    image.rectTransform.sizeDelta = sprite.rect.size;
                    image.rectTransform.anchoredPosition = new Vector2(charX, -l * font.LineHeight);
                    image.enabled = true;
                }
            }
            for (int i = used; i < images.Count; i++) images[i].enabled = false;
        }

        private UIImage Image(int index)
        {
            while (images.Count <= index)
            {
                var go = new GameObject($"Char{images.Count}", typeof(RectTransform), typeof(UIImage));
                var r = (RectTransform)go.transform;
                r.SetParent(transform, false);
                r.anchorMin = r.anchorMax = new Vector2(0f, 1f);
                r.pivot = new Vector2(0f, 1f);
                var image = go.GetComponent<UIImage>();
                image.raycastTarget = false;
                images.Add(image);
            }
            return images[index];
        }

        // Retour à la ligne par mots, chaque ligne au plus maxWidth pixels
        public static List<string> WrapToWidth(string value, PixelFont font, int maxWidth)
        {
            var lines = new List<string>();
            foreach (var paragraph in value.Split('\n'))
            {
                string line = "";
                foreach (var word in paragraph.Split(' '))
                {
                    if (word.Length == 0) continue;
                    string candidate = line.Length > 0 ? line + " " + word : word;
                    if (line.Length > 0 && font.Width(candidate) > maxWidth) { lines.Add(line); line = word; }
                    else line = candidate;
                }
                lines.Add(line);
            }
            return lines;
        }

        // Coupe aux espaces (l'espace de la coupure disparaît, les autres sont gardés) ; un mot plus large que la ligne
        // est coupé au caractère (saisie du chat, bulles des messages sur la carte)
        public static List<string> WrapCut(string text, PixelFont font, int maxWidth)
        {
            var lines = new List<string>();
            var line = new System.Text.StringBuilder();
            int lineWidth = 0, lastSpace = -1;
            foreach (char ch in text ?? "")
            {
                int advance = font != null ? font.AdvanceOf(ch) : 4;
                if (lineWidth + advance > maxWidth && line.Length > 0)
                {
                    if (ch == ' ')
                    {
                        lines.Add(line.ToString());
                        line.Clear();
                        lineWidth = 0;
                        lastSpace = -1;
                        continue;
                    }
                    string rest = "";
                    if (lastSpace >= 0)
                    {
                        rest = line.ToString(lastSpace + 1, line.Length - lastSpace - 1);
                        line.Length = lastSpace;
                    }
                    lines.Add(line.ToString());
                    line.Clear().Append(rest);
                    lineWidth = 0;
                    foreach (char r in rest) lineWidth += font != null ? font.AdvanceOf(r) : 4;
                    lastSpace = -1;
                }
                if (ch == ' ') lastSpace = line.Length;
                line.Append(ch);
                lineWidth += advance;
            }
            lines.Add(line.ToString());
            return lines;
        }

        public static List<string> Wrap(string value, int maxChars)
        {
            var lines = new List<string>();
            foreach (var paragraph in value.Split('\n'))
            {
                if (maxChars <= 0) { lines.Add(paragraph); continue; }
                string line = "";
                foreach (var word in paragraph.Split(' '))
                {
                    if (word.Length == 0) continue;
                    if (line.Length > 0 && line.Length + 1 + word.Length > maxChars) { lines.Add(line); line = word; }
                    else line = line.Length > 0 ? line + " " + word : word;
                }
                lines.Add(line);
            }
            return lines;
        }
    }
}

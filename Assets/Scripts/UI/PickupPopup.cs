using System.Collections.Generic;
using System.Globalization;
using DBZ.Items;
using UnityEngine;
using UIImage = UnityEngine.UI.Image;

namespace DBZ.UI
{
    // Gains de Goku (zénis, objets) : petits cadres noirs translucides au-dessus de sa tête, qui le suivent puis s'effacent.
    // Le plus récent en bas, les autres poussés vers le haut. Les zénis ramassés à la suite s'additionnent dans le même
    // cadre : sinon une poignée de pièces remplirait l'écran.
    // Objet plein écran du HUD, créé dans le prefab (réglages communs à toutes les scènes).
    [RequireComponent(typeof(RectTransform))]
    public class PickupPopup : MonoBehaviour
    {
        [Header("Cadre")]
        [Tooltip("Fond ; sa transparence est celle du cadre")]
        [SerializeField] private Color backgroundColor = new Color(0f, 0f, 0f, 0.6f);
        [Tooltip("Trait d'1 px autour du fond")]
        [SerializeField] private Color borderColor = new Color32(232, 184, 72, 255);
        [Tooltip("Contour d'1 px autour du trait doré : le détache du décor clair")]
        [SerializeField] private Color outlineColor = new Color32(72, 40, 8, 255);
        [Tooltip("Marge autour de l'image et du texte, en pixels")]
        [SerializeField] private int padding = 3;
        [Tooltip("Pixels entre l'image et le texte")]
        [SerializeField] private int iconGap = 4;
        [Tooltip("Pixels entre le haut de la case de Goku et le cadre du bas")]
        [SerializeField] private int gapAboveHead = 6;
        [Tooltip("Pixels entre deux fonds empilés (les bordures en occupent 2 de chaque côté)")]
        [SerializeField] private int spacing = 5;
        [Tooltip("Cadres affichés en même temps ; au-delà, le plus ancien disparaît")]
        [Min(1)] [SerializeField] private int maxVisible = 3;

        [Header("Durée (secondes)")]
        [SerializeField] private float duration = 1.5f;
        [SerializeField] private float fadeDuration = 0.3f;

        [Header("Texte")]
        [SerializeField] private PixelFont font;
        [SerializeField] private Color zeniColor = new Color32(255, 208, 72, 255);
        [Tooltip("Largeur du nom d'un objet avant retour à la ligne, en pixels")]
        [SerializeField] private int maxTextWidth = 130;

        [Header("Zénis")]
        [SerializeField] private Sprite zeniIcon;
        [Tooltip("Partie de l'image montrée (sans l'ombre), en pixels depuis le bas à gauche")]
        [SerializeField] private RectInt zeniVisible = new RectInt(9, 2, 14, 16);

        // Trait doré + contour, dessinés hors du fond
        private const int BorderSize = 2;

        private class Row
        {
            public RectTransform rect;
            public CanvasGroup group;
            public RectTransform textRect;
            public PixelText text;
            public int iconWidth;
            public int contentHeight;
            public float hideTime;
            public int zenis;       // 0 = objet
        }

        private static PickupPopup instance;

        // Du plus ancien au plus récent
        private readonly List<Row> rows = new List<Row>();
        private RectTransform container;
        private Transform player;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => instance = null;

        private void Awake() => container = (RectTransform)transform;
        private void OnEnable() => instance = this;

        private void OnDisable()
        {
            if (instance == this) instance = null;
        }

        public static void ShowZenis(int amount)
        {
            if (instance != null && amount > 0) instance.AddZenis(amount);
        }

        // visible : partie dessinée de l'image (LootTable.Entry), pour un cadre ajusté à l'objet
        public static void ShowItem(ItemData item, RectInt visible)
        {
            if (instance != null && item != null) instance.AddItem(item, visible);
        }

        private void AddZenis(int amount)
        {
            Row row = rows.Find(r => r.zenis > 0);
            if (row == null) row = CreateRow(zeniIcon, zeniVisible);
            row.zenis += amount;
            // Espace simple entre les milliers : l'espace insécable du format français manque dans la police
            string number = row.zenis.ToString("#,0", CultureInfo.InvariantCulture).Replace(',', ' ');
            SetText(row, "+" + number, zeniColor);
        }

        private void AddItem(ItemData item, RectInt visible)
        {
            Row row = CreateRow(item.icon, visible);
            SetText(row, item.displayName, ItemData.RarityColor(item.rarity));
        }

        private Row CreateRow(Sprite icon, RectInt visible)
        {
            while (rows.Count >= maxVisible) RemoveAt(0);

            var row = new Row { rect = CreateRect("Pickup", transform) };
            row.rect.anchorMin = row.rect.anchorMax = Vector2.zero;
            row.rect.pivot = Vector2.zero;
            row.group = row.rect.gameObject.AddComponent<CanvasGroup>();
            row.group.blocksRaycasts = false;
            var background = row.rect.gameObject.AddComponent<UIImage>();
            background.color = backgroundColor;
            background.raycastTarget = false;
            AddRing(row.rect, 1, borderColor);
            AddRing(row.rect, 2, outlineColor);

            if (icon != null)
            {
                if (visible.width <= 0 || visible.height <= 0)
                    visible = new RectInt(0, 0, Mathf.RoundToInt(icon.rect.width), Mathf.RoundToInt(icon.rect.height));
                // Fenêtre de la taille de la partie dessinée : les bords vides et l'ombre de la pièce restent dehors
                var view = CreateRect("Icon", row.rect);
                view.anchorMin = view.anchorMax = view.pivot = new Vector2(0f, 0.5f);
                view.sizeDelta = visible.size;
                view.gameObject.AddComponent<UnityEngine.UI.RectMask2D>();
                var image = CreateRect("Image", view);
                image.anchorMin = image.anchorMax = image.pivot = Vector2.zero;
                image.sizeDelta = icon.rect.size;
                image.anchoredPosition = new Vector2(-visible.x, -visible.y);
                var picture = image.gameObject.AddComponent<UIImage>();
                picture.sprite = icon;
                picture.raycastTarget = false;
                row.iconWidth = visible.width;
                row.contentHeight = visible.height;
            }

            row.textRect = CreateRect("Text", row.rect);
            row.textRect.anchorMin = row.textRect.anchorMax = row.textRect.pivot = new Vector2(0f, 1f);
            row.text = row.textRect.gameObject.AddComponent<PixelText>();
            row.text.Configure(font, PixelText.Align.Left);
            rows.Add(row);
            return row;
        }

        // Écrit le texte, ajuste le cadre et relance le compte à rebours
        private void SetText(Row row, string value, Color color)
        {
            var lines = PixelText.WrapToWidth(value, font, maxTextWidth);
            int textWidth = 0;
            foreach (var line in lines) textWidth = Mathf.Max(textWidth, font.Width(line));
            int textHeight = lines.Count * font.LineHeight;
            int height = Mathf.Max(row.contentHeight, textHeight);
            // Même parité que l'image : centrée sans demi-pixel
            if (row.contentHeight > 0 && (height - row.contentHeight) % 2 != 0) height++;
            int textX = padding + (row.iconWidth > 0 ? row.iconWidth + iconGap : 0);

            row.rect.sizeDelta = new Vector2(textX + textWidth + padding, height + padding * 2);
            var view = row.rect.Find("Icon") as RectTransform;
            if (view != null) view.anchoredPosition = new Vector2(padding, 0f);
            row.textRect.sizeDelta = new Vector2(textWidth, textHeight);
            row.textRect.anchoredPosition = new Vector2(textX, -(padding + (height - textHeight) / 2));
            row.text.SetText(string.Join("\n", lines), color);
            row.hideTime = Time.time + duration;
            row.group.alpha = 1f;
            Place();
        }

        private void LateUpdate()
        {
            if (rows.Count == 0) return;
            for (int i = rows.Count - 1; i >= 0; i--)
            {
                float left = rows[i].hideTime - Time.time;
                if (left <= -fadeDuration) RemoveAt(i);
                else rows[i].group.alpha = left >= 0f ? 1f : 1f + left / fadeDuration;
            }
            Place();
        }

        private void RemoveAt(int index)
        {
            Destroy(rows[index].rect.gameObject);
            rows.RemoveAt(index);
        }

        // Au-dessus de la tête de Goku, au pixel du HUD, toujours entièrement dans l'écran
        private void Place()
        {
            if (rows.Count == 0) return;
            if (player == null)
            {
                var found = GameObject.FindWithTag("Player");
                if (found == null) return;
                player = found.transform;
            }
            var camera = Camera.main;
            if (camera == null) return;
            Vector2 screen = camera.WorldToScreenPoint(player.position + new Vector3(0f, 0.5f, 0f));
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(container, screen, null, out var local)) return;
            local -= container.rect.min;

            float total = -spacing;
            foreach (var row in rows) total += row.rect.sizeDelta.y + spacing;
            float y = Mathf.Min(Mathf.Round(local.y) + gapAboveHead, Mathf.Floor(container.rect.height - total) - BorderSize);
            for (int i = rows.Count - 1; i >= 0; i--)
            {
                Vector2 size = rows[i].rect.sizeDelta;
                float x = Mathf.Clamp(Mathf.Round(local.x) - Mathf.Floor(size.x / 2f), BorderSize, Mathf.Max(BorderSize, Mathf.Floor(container.rect.width - size.x) - BorderSize));
                rows[i].rect.anchoredPosition = new Vector2(x, y);
                y += size.y + spacing;
            }
        }

        // Anneau d'1 px à distance pixels du fond : 4 bandes étirées, qui suivent la taille du cadre.
        // Pas une image pleine derrière : le fond est translucide, elle se verrait au travers
        private static void AddRing(RectTransform parent, int distance, Color color)
        {
            AddEdge(parent, color, new Vector2(0f, 1f), Vector2.one, new Vector2(-distance, distance - 1), new Vector2(distance, distance));
            AddEdge(parent, color, Vector2.zero, new Vector2(1f, 0f), new Vector2(-distance, -distance), new Vector2(distance, 1 - distance));
            AddEdge(parent, color, Vector2.zero, new Vector2(0f, 1f), new Vector2(-distance, 1 - distance), new Vector2(1 - distance, distance - 1));
            AddEdge(parent, color, new Vector2(1f, 0f), Vector2.one, new Vector2(distance - 1, 1 - distance), new Vector2(distance, distance - 1));
        }

        private static void AddEdge(RectTransform parent, Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            var rect = CreateRect("Edge", parent);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
            var image = rect.gameObject.AddComponent<UIImage>();
            image.color = color;
            image.raycastTarget = false;
        }

        private static RectTransform CreateRect(string objectName, Transform parent)
        {
            var rect = (RectTransform)new GameObject(objectName, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            return rect;
        }
    }
}

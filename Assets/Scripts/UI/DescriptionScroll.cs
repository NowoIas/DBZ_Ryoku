using UnityEngine;
using UnityEngine.EventSystems;
using UIImage = UnityEngine.UI.Image;

namespace DBZ.UI
{
    // Défilement de la description sur la carte de l'objet (onglet Inventaire) : le texte (enfant, PixelText)
    // est coupé à visibleLines lignes par le RectMask2D de cet objet ; molette au-dessus = une ligne à la fois ;
    // fine barre à droite (piste + poignée orange, glissable) affichée seulement si le texte est trop long ;
    // nouveau texte = retour en haut.
    public class DescriptionScroll : MonoBehaviour, IScrollHandler
    {
        [SerializeField] private PixelText text;
        [SerializeField] private int visibleLines = 7;
        [Tooltip("Barre : décalage depuis le bord gauche de la zone, largeur (px)")]
        [SerializeField] private int barX = 65;
        [SerializeField] private int barWidth = 3;
        [SerializeField] private Color trackColor = new Color32(20, 16, 12, 255);
        [SerializeField] private Color thumbColor = new Color32(225, 86, 27, 255);

        private RectTransform track, thumb;
        private InventoryScrollThumb thumbDrag;
        private int offset, dragStartOffset;
        private string shownText;
        private int shownLines = -1;

        private int MaxOffset => text != null ? Mathf.Max(0, text.LineCount - visibleLines) : 0;
        private int ViewHeight => visibleLines * (text != null ? text.LineHeight : 9);

        private void Awake()
        {
            // Barre hors du masque : enfant du parent, placée à droite de la zone
            var view = (RectTransform)transform;
            track = CreateRect("DescriptionTrack", view.parent, view.anchoredPosition + new Vector2(barX, 0f), new Vector2(barWidth, ViewHeight), trackColor);
            thumb = CreateRect("DescriptionThumb", track, Vector2.zero, new Vector2(barWidth, ViewHeight), thumbColor);
            thumb.GetComponent<UIImage>().raycastTarget = true;
            thumbDrag = thumb.gameObject.AddComponent<InventoryScrollThumb>();
            thumbDrag.DragStarted += () => dragStartOffset = offset;
            thumbDrag.Dragged += OnThumbDragged;
        }

        private void LateUpdate()
        {
            if (text == null) return;
            if (text.Text != shownText)
            {
                shownText = text.Text;
                offset = 0;          // nouvel objet : retour en haut
                shownLines = -1;
            }
            if (text.LineCount != shownLines) { shownLines = text.LineCount; Apply(); }
        }

        public void OnScroll(PointerEventData e)
        {
            if (e.scrollDelta.y == 0f) return;
            SetOffset(offset + (e.scrollDelta.y > 0f ? -1 : 1));
        }

        private void OnThumbDragged(float pixelsDown)
        {
            float free = ViewHeight - thumb.rect.height;
            if (free <= 0f || MaxOffset <= 0) return;
            float startTop = Mathf.Round(free * dragStartOffset / MaxOffset);
            SetOffset(Mathf.RoundToInt(Mathf.Clamp(startTop + pixelsDown, 0f, free) / free * MaxOffset));
        }

        private void SetOffset(int value)
        {
            value = Mathf.Clamp(value, 0, MaxOffset);
            if (value == offset) return;
            offset = value;
            Apply();
        }

        private void Apply()
        {
            if (text == null) return;
            var r = (RectTransform)text.transform;
            r.anchoredPosition = new Vector2(r.anchoredPosition.x, offset * text.LineHeight);
            bool scrollable = MaxOffset > 0;
            track.gameObject.SetActive(scrollable);
            if (!scrollable) return;
            // Poignée : hauteur = part visible, au pixel entier
            int total = text.LineCount;
            int height = Mathf.Max(4, Mathf.RoundToInt(ViewHeight * (float)visibleLines / total));
            float free = ViewHeight - height;
            thumb.sizeDelta = new Vector2(barWidth, height);
            thumb.anchoredPosition = new Vector2(0f, -Mathf.Round(free * offset / MaxOffset));
        }

        private static RectTransform CreateRect(string name, Transform parent, Vector2 position, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(UIImage));
            var r = (RectTransform)go.transform;
            r.SetParent(parent, false);
            r.anchorMin = r.anchorMax = new Vector2(0f, 1f);
            r.pivot = new Vector2(0f, 1f);
            r.anchoredPosition = position;
            r.sizeDelta = size;
            var image = go.GetComponent<UIImage>();
            image.color = color;
            image.raycastTarget = false;
            return r;
        }
    }
}

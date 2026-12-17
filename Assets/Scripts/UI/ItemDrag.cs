using DBZ.Items;
using UnityEngine;
using UIImage = UnityEngine.UI.Image;

namespace DBZ.UI
{
    // Objet en cours de glisser-déposer entre l'inventaire et les cases d'équipement :
    // une icône qui suit la souris (au pixel), l'objet porté et sa case de départ.
    public static class ItemDrag
    {
        public static ItemData Item { get; private set; }
        public static int FromEquipmentSlot { get; private set; } = -1;   // -1 = venu de l'inventaire
        public static bool Dropped { get; set; }                          // posé sur une case d'équipement

        private static UIImage icon;
        private static RectTransform canvasRect;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Item = null; FromEquipmentSlot = -1; Dropped = false; icon = null; canvasRect = null;
        }

        public static bool IsDragging => Item != null;

        public static void Begin(ItemData item, int fromEquipmentSlot, Component source, Vector2 screenPosition)
        {
            End();
            if (item == null || item.icon == null) return;
            Item = item;
            FromEquipmentSlot = fromEquipmentSlot;
            Dropped = false;
            var canvas = source.GetComponentInParent<Canvas>();
            if (canvas == null) return;
            canvasRect = (RectTransform)canvas.transform;
            var go = new GameObject("DraggedItem", typeof(RectTransform), typeof(UIImage));
            var r = (RectTransform)go.transform;
            r.SetParent(canvasRect, false);
            r.SetAsLastSibling();                 // devant les deux fenêtres
            r.sizeDelta = item.icon.rect.size;
            icon = go.GetComponent<UIImage>();
            icon.sprite = item.icon;
            icon.raycastTarget = false;            // laisse voir la case sous la souris
            Move(screenPosition);
        }

        public static void Move(Vector2 screenPosition)
        {
            if (icon == null || canvasRect == null) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPosition, null, out var local);
            icon.rectTransform.anchoredPosition = new Vector2(Mathf.Round(local.x), Mathf.Round(local.y));   // au pixel près
        }

        public static void End()
        {
            if (icon != null) Object.Destroy(icon.gameObject);
            icon = null;
            Item = null;
            FromEquipmentSlot = -1;
        }
    }
}

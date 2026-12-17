using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace DBZ.UI
{
    // Fenêtre du menu qu'on déplace à la souris en l'attrapant par son cadre ou sa bande de titre
    // (jamais par son contenu). Déplacement au pixel près (pixels du dessin), sans sortir de l'écran.
    // La place est gardée en fermant le menu et entre les scènes, perdue au relancement du jeu.
    [RequireComponent(typeof(RectTransform))]
    public class MenuWindow : MonoBehaviour, IPointerDownHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [Tooltip("Nom servant à retrouver la place de la fenêtre d'une scène à l'autre")]
        [SerializeField] private string windowId = "";
        [Tooltip("Zone de contenu (non attrapable), en pixels depuis le coin haut-gauche de la fenêtre : x, y, largeur, hauteur")]
        [SerializeField] private RectInt contentArea;

        // Places gardées entre scènes (le HUD est recréé à chaque scène)
        private static readonly Dictionary<string, Vector2> savedPositions = new Dictionary<string, Vector2>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => savedPositions.Clear();   // Disable Domain Reload : vidé à chaque Play

        private RectTransform rect;
        private Canvas canvas;
        private bool dragging;
        private Vector2 dragStartPosition;   // position de la fenêtre au début du glissé
        private Vector2 dragStartPointer;    // pointeur au début du glissé (unités du canvas = pixels du dessin)

        private void Awake()
        {
            rect = (RectTransform)transform;
            canvas = GetComponentInParent<Canvas>().rootCanvas;
        }

        private void OnEnable()
        {
            if (savedPositions.TryGetValue(windowId, out var p)) rect.anchoredPosition = p;
        }

        public void OnPointerDown(PointerEventData e)
        {
            rect.SetAsLastSibling();          // la fenêtre touchée passe devant l'autre
            dragging = !IsInContent(e);
        }

        public void OnBeginDrag(PointerEventData e)
        {
            if (!dragging) return;
            dragStartPosition = rect.anchoredPosition;
            dragStartPointer = e.position / Scale;
        }

        public void OnDrag(PointerEventData e)
        {
            if (!dragging) return;
            Vector2 p = dragStartPosition + (e.position / Scale - dragStartPointer);
            p = new Vector2(Mathf.Round(p.x), Mathf.Round(p.y));   // au pixel près
            rect.anchoredPosition = Clamp(p);
            savedPositions[windowId] = rect.anchoredPosition;
        }

        public void OnEndDrag(PointerEventData e) => dragging = false;

        private float Scale => canvas != null ? Mathf.Max(1f, canvas.scaleFactor) : 1f;

        private bool IsInContent(PointerEventData e)
        {
            if (contentArea.width <= 0 || contentArea.height <= 0) return false;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, e.position, e.pressEventCamera, out var local);
            // local : depuis le pivot ; ramené au coin haut-gauche, y vers le bas
            float x = local.x + rect.pivot.x * rect.rect.width;
            float y = (1f - rect.pivot.y) * rect.rect.height - local.y;
            return x >= contentArea.x && x < contentArea.xMax && y >= contentArea.y && y < contentArea.yMax;
        }

        // Garde toute la fenêtre dans son parent (l'écran)
        private Vector2 Clamp(Vector2 p)
        {
            var parent = rect.parent as RectTransform;
            if (parent == null) return p;
            Vector2 half = parent.rect.size * 0.5f;
            Vector2 size = rect.rect.size;
            // ancrage au centre du parent, pivot quelconque
            float minX = -half.x + rect.pivot.x * size.x, maxX = half.x - (1f - rect.pivot.x) * size.x;
            float minY = -half.y + rect.pivot.y * size.y, maxY = half.y - (1f - rect.pivot.y) * size.y;
            return new Vector2(Mathf.Floor(Mathf.Clamp(p.x, minX, maxX)), Mathf.Floor(Mathf.Clamp(p.y, minY, maxY)));
        }
    }
}

using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DBZ.UI
{
    // Onglet du menu : surbrillance au survol (seulement au repos) et clic pour l'ouvrir.
    // Attraper un onglet ne déplace pas la fenêtre (les glissés s'arrêtent ici).
    public class MenuTab : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler,
        IBeginDragHandler, IDragHandler
    {
        [Tooltip("Image de l'onglet éclairci, affichée au survol")]
        [SerializeField] private Image hoverImage;

        public event Action Clicked;

        private bool hovered;
        private bool isActive;

        private void OnEnable() { hovered = false; Refresh(); }

        public void SetActive(bool active) { isActive = active; Refresh(); }

        public void OnPointerEnter(PointerEventData e) { hovered = true; Refresh(); }
        public void OnPointerExit(PointerEventData e) { hovered = false; Refresh(); }
        public void OnPointerClick(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Left) Clicked?.Invoke();
        }
        public void OnBeginDrag(PointerEventData e) { }
        public void OnDrag(PointerEventData e) { }

        private void Refresh()
        {
            // l'image reste active (elle reçoit le pointeur) : seule sa couleur l'affiche ou la cache
            if (hoverImage != null) hoverImage.color = hovered && !isActive ? Color.white : new Color(1f, 1f, 1f, 0f);
        }
    }
}

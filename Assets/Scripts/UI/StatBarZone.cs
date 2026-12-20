using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace DBZ.UI
{
    // Zone invisible sur la barre d'une stat (onglet STATS) : clic ou glissé = position de la souris dans la zone,
    // en pixels du dessin depuis son coin haut-gauche (x vers la droite, y vers le bas)
    public class StatBarZone : MonoBehaviour, IPointerDownHandler, IBeginDragHandler, IDragHandler
    {
        public event Action<Vector2> Pointed;

        public void OnPointerDown(PointerEventData e) => Send(e);
        public void OnBeginDrag(PointerEventData e) { }   // empêche la fenêtre de glisser avec la barre
        public void OnDrag(PointerEventData e) => Send(e);

        private void Send(PointerEventData e)
        {
            if (e.button != PointerEventData.InputButton.Left) return;
            var rect = (RectTransform)transform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, e.position, e.pressEventCamera, out var local)) return;
            // pivot haut-gauche : local.y négatif vers le bas
            Pointed?.Invoke(new Vector2(local.x, -local.y));
        }
    }
}

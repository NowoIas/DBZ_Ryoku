using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace DBZ.UI
{
    // Poignée de la barre de défilement de l'inventaire : renvoie le glissé vertical (en pixels du dessin)
    public class InventoryScrollThumb : MonoBehaviour, IPointerDownHandler, IBeginDragHandler, IDragHandler
    {
        public event Action<float> Dragged;   // décalage vers le bas depuis le début du glissé
        public event Action DragStarted;

        private float startY;
        private Canvas canvas;

        private void Awake() => canvas = GetComponentInParent<Canvas>().rootCanvas;

        private float Scale => canvas != null ? Mathf.Max(1f, canvas.scaleFactor) : 1f;

        // Rien ici : empêche seulement la fenêtre de se déplacer quand on attrape la poignée
        public void OnPointerDown(PointerEventData e) { }

        public void OnBeginDrag(PointerEventData e)
        {
            startY = e.position.y / Scale;
            DragStarted?.Invoke();
        }

        public void OnDrag(PointerEventData e) => Dragged?.Invoke(startY - e.position.y / Scale);
    }
}

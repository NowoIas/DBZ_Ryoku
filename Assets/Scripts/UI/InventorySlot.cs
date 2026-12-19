using System;
using DBZ.Items;
using UnityEngine;
using UnityEngine.EventSystems;

namespace DBZ.UI
{
    // Case de l'inventaire : clic gauche = sélection, double-clic = équiper / déséquiper,
    // glisser = porter l'objet vers une case d'équipement de la fenêtre PERSONNAGE ou une case de la barre de raccourcis.
    public class InventorySlot : MonoBehaviour, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public int Index { get; set; }
        public Func<int, ItemData> ItemAt { get; set; }   // objet affiché dans cette case (null = vide)
        public event Action<int> Clicked;
        public event Action<int> DoubleClicked;

        public void OnPointerClick(PointerEventData e)
        {
            if (e.button != PointerEventData.InputButton.Left) return;
            Clicked?.Invoke(Index);
            if (e.clickCount >= 2) DoubleClicked?.Invoke(Index);
        }

        public void OnBeginDrag(PointerEventData e)
        {
            var item = ItemAt?.Invoke(Index);
            if (e.button != PointerEventData.InputButton.Left || item == null) return;   // tout objet : barre de raccourcis ; équipement refusé s'il ne s'équipe pas
            Clicked?.Invoke(Index);   // l'objet porté devient l'objet sélectionné
            ItemDrag.Begin(item, -1, this, e.position);
        }

        public void OnDrag(PointerEventData e) => ItemDrag.Move(e.position);

        public void OnEndDrag(PointerEventData e) => ItemDrag.End();   // lâché ailleurs que sur une case : rien
    }
}

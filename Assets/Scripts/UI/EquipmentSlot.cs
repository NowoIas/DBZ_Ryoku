using DBZ.Items;
using UnityEngine;
using UnityEngine.EventSystems;

namespace DBZ.UI
{
    // Case d'équipement de la fenêtre PERSONNAGE : reçoit un objet glissé (depuis l'inventaire ou une autre case),
    // double-clic = déséquiper, glisser l'objet hors des cases = déséquiper.
    public class EquipmentSlot : MonoBehaviour, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler
    {
        public int Index { get; set; }

        public void OnPointerClick(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Left && e.clickCount >= 2)
                Equipment.Unequip(Equipment.Get(Index));
        }

        public void OnBeginDrag(PointerEventData e)
        {
            var item = Equipment.Get(Index);
            if (e.button != PointerEventData.InputButton.Left || item == null) return;
            ItemDrag.Begin(item, Index, this, e.position);
        }

        public void OnDrag(PointerEventData e) => ItemDrag.Move(e.position);

        public void OnEndDrag(PointerEventData e)
        {
            if (!ItemDrag.IsDragging) return;
            if (!ItemDrag.Dropped && ItemDrag.FromEquipmentSlot == Index) Equipment.Unequip(ItemDrag.Item);
            ItemDrag.End();
        }

        public void OnDrop(PointerEventData e)
        {
            if (!ItemDrag.IsDragging) return;
            ItemDrag.Dropped = true;   // posé sur une case : jamais déséquipé par le lâcher
            Equipment.EquipAt(ItemDrag.Item, Index);
        }
    }
}

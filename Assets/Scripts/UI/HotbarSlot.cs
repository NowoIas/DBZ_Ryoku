using DBZ.Items;
using UnityEngine;
using UnityEngine.EventSystems;

namespace DBZ.UI
{
    // Case de la barre de raccourcis : reçoit un objet glissé (inventaire ou autre case = échange),
    // son objet se glisse vers une autre case ; lâché ailleurs = retiré de la barre (reste dans l'inventaire).
    public class HotbarSlot : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler
    {
        public int Index { get; set; }

        public void OnBeginDrag(PointerEventData e)
        {
            var item = Hotbar.Get(Index);
            if (e.button != PointerEventData.InputButton.Left || item == null) return;
            ItemDrag.Begin(item, -1, this, e.position, Index);
        }

        public void OnDrag(PointerEventData e) => ItemDrag.Move(e.position);

        public void OnEndDrag(PointerEventData e)
        {
            if (!ItemDrag.IsDragging) return;
            if (!ItemDrag.Dropped && ItemDrag.FromHotbarSlot == Index) Hotbar.Clear(Index);
            ItemDrag.End();
        }

        public void OnDrop(PointerEventData e)
        {
            if (!ItemDrag.IsDragging) return;
            ItemDrag.Dropped = true;
            Hotbar.Set(Index, ItemDrag.Item);
        }
    }
}

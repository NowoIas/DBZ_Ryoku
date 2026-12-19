using System;
using UnityEngine;

namespace DBZ.Items
{
    // Objets équipés (cases de la fenêtre PERSONNAGE). Un objet équipé reste aussi dans l'inventaire.
    // Statique : gardé d'une scène à l'autre et à la mort, vidé à chaque lancement du mode Play.
    // Un objet est reconnu par sa fiche : deux exemplaires de la même fiche comptent comme un seul.
    // Une case par type d'objet (ItemData.Kind : casque, plastron, pantalon, arme, accessoire).
    public static class Equipment
    {
        public const int SlotCount = ItemData.KindCount;
        private static readonly ItemData[] slots = new ItemData[SlotCount];

        public static event Action Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Array.Clear(slots, 0, slots.Length);
            Changed = null;
        }

        public static ItemData Get(int slot) => slot >= 0 && slot < SlotCount ? slots[slot] : null;

        public static int SlotOf(ItemData item)
        {
            if (item == null) return -1;
            for (int i = 0; i < SlotCount; i++) if (slots[i] == item) return i;
            return -1;
        }

        public static bool IsEquipped(ItemData item) => SlotOf(item) >= 0;

        // Dans la case de son type ; l'objet qui l'occupait est retiré (il reste dans l'inventaire)
        public static bool Equip(ItemData item) => item != null && EquipAt(item, (int)item.kind);

        // Faux si l'objet n'est pas équipable, si la case n'est pas celle de son type ou s'il y est déjà
        public static bool EquipAt(ItemData item, int slot)
        {
            if (item == null || !item.equippable || slot != (int)item.kind || slots[slot] == item) return false;
            slots[slot] = item;
            NotifyChanged();
            return true;
        }

        public static void Unequip(ItemData item)
        {
            int slot = SlotOf(item);
            if (slot < 0) return;
            slots[slot] = null;
            NotifyChanged();
        }

        // Les points des objets portés changent les stats du joueur
        private static void NotifyChanged()
        {
            Changed?.Invoke();
            DBZ.Player.PlayerStats.NotifyEquipmentChanged();
        }

        // Points donnés par tous les objets portés dans une stat
        public static int StatBonus(int stat)
        {
            int total = 0;
            foreach (var item in slots) if (item != null) total += item.Bonus(stat);
            return total;
        }
    }
}

using System;
using UnityEngine;

namespace DBZ.Items
{
    // Objets équipés (cases de la fenêtre PERSONNAGE). Un objet équipé reste aussi dans l'inventaire.
    // Statique : gardé d'une scène à l'autre et à la mort, vidé à chaque lancement du mode Play.
    // Un objet est reconnu par sa fiche : deux exemplaires de la même fiche comptent comme un seul.
    public static class Equipment
    {
        public const int SlotCount = 5;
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

        // Dans la 1re case libre ; faux si l'objet n'est pas équipable ou s'il n'y a plus de place
        public static bool Equip(ItemData item)
        {
            if (item == null || !item.equippable || IsEquipped(item)) return false;
            for (int i = 0; i < SlotCount; i++)
                if (slots[i] == null) return EquipAt(item, i);
            return false;
        }

        // Dans une case précise : l'objet qui l'occupait prend l'ancienne case de celui-ci (ou est retiré)
        public static bool EquipAt(ItemData item, int slot)
        {
            if (item == null || !item.equippable || slot < 0 || slot >= SlotCount) return false;
            int from = SlotOf(item);
            if (from == slot) return false;
            var previous = slots[slot];
            slots[slot] = item;
            if (from >= 0) slots[from] = previous;
            Changed?.Invoke();
            return true;
        }

        public static void Unequip(ItemData item)
        {
            int slot = SlotOf(item);
            if (slot < 0) return;
            slots[slot] = null;
            Changed?.Invoke();
        }
    }
}

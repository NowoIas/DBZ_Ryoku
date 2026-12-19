using System;
using UnityEngine;

namespace DBZ.Items
{
    // Barre de raccourcis à droite du HUD : 6 cases où l'on glisse des objets de l'inventaire.
    // Un objet reste dans l'inventaire ; une fiche n'occupe qu'une case à la fois.
    // Statique : gardée d'une scène à l'autre et à la mort, vidée à chaque lancement du mode Play.
    // Pas encore d'utilisation (clic / touches) : il n'existe pas d'objet à consommer.
    public static class Hotbar
    {
        public const int SlotCount = 6;

        private static readonly ItemData[] slots = new ItemData[SlotCount];

        public static event Action Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Array.Clear(slots, 0, SlotCount);
            Changed = null;
        }

        public static ItemData Get(int slot) => slot >= 0 && slot < SlotCount ? slots[slot] : null;

        public static int SlotOf(ItemData item)
        {
            if (item == null) return -1;
            for (int i = 0; i < SlotCount; i++)
                if (slots[i] == item) return i;
            return -1;
        }

        // Pose l'objet dans la case ; déjà dans une autre case = les deux cases échangent leur contenu
        public static void Set(int slot, ItemData item)
        {
            if (slot < 0 || slot >= SlotCount || item == null || slots[slot] == item) return;
            int from = SlotOf(item);
            if (from >= 0) slots[from] = slots[slot];
            slots[slot] = item;
            Changed?.Invoke();
        }

        public static void Clear(int slot)
        {
            if (slot < 0 || slot >= SlotCount || slots[slot] == null) return;
            slots[slot] = null;
            Changed?.Invoke();
        }

        // Objet sorti de l'inventaire : retiré de la barre
        public static void Remove(ItemData item) => Clear(SlotOf(item));
    }
}

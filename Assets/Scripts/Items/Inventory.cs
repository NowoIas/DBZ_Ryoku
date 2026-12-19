using System;
using System.Collections.Generic;
using UnityEngine;

namespace DBZ.Items
{
    // Objets du joueur. Statique : gardés d'une scène à l'autre et à la mort.
    // Vidés à chaque lancement du mode Play (« Disable Domain Reload » garde les valeurs statiques).
    public static class Inventory
    {
        private static readonly List<ItemData> items = new List<ItemData>();
        private static bool started;

        public static IReadOnlyList<ItemData> Items => items;
        public static event Action Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            items.Clear();
            started = false;
            Changed = null;
        }

        // Objets de départ (test) : posés une seule fois par partie
        public static void EnsureStarted(IEnumerable<ItemData> startingItems)
        {
            if (started) return;
            started = true;
            if (startingItems != null)
                foreach (var item in startingItems)
                    if (item != null) items.Add(item);
            Changed?.Invoke();
        }

        public static void Add(ItemData item)
        {
            if (item == null) return;
            items.Add(item);
            Changed?.Invoke();
        }

        public static bool Remove(ItemData item)
        {
            bool removed = items.Remove(item);
            if (removed && !items.Contains(item))
            {
                Equipment.Unequip(item);   // plus dans le sac = plus porté
                Hotbar.Remove(item);       // ni dans la barre de raccourcis
            }
            if (removed) Changed?.Invoke();
            return removed;
        }
    }
}

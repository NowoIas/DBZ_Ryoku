using System;
using System.Collections.Generic;
using UnityEngine;

namespace DBZ.Items
{
    // Butin des ennemis élites (fiche unique Assets/Data/LootTable.asset) : chances et objets possibles.
    // La liste est refaite par DBZ > Importer les objets ; les chances viennent de docs/local/equilibrage/taux_de_butin.py
    // et ne sont jamais touchées par l'import.
    [CreateAssetMenu(menuName = "DBZ/Table de butin", fileName = "LootTable")]
    public class LootTable : ScriptableObject
    {
        [Serializable]
        public class Entry
        {
            public ItemData item;
            [Tooltip("Partie dessinée de l'image, en pixels depuis le bas à gauche : sert à poser l'objet sur son ombre")]
            public RectInt visible;
        }

        [Header("Chances par élite vaincue (1 objet au plus)")]
        [Tooltip("Objet commun : 0,11 = 11 %")]
        [Range(0f, 1f)] [SerializeField] private float commonChance = 0.11f;
        [Tooltip("Objet rare : 0,012 = 1,2 %")]
        [Range(0f, 1f)] [SerializeField] private float rareChance = 0.012f;

        [Header("Rempli par DBZ > Importer les objets")]
        [Tooltip("Objets communs et rares que les élites peuvent lâcher")]
        [SerializeField] private List<Entry> eliteItems = new List<Entry>();
        [Tooltip("Légendaires : jamais lâchés par une élite (boss, quêtes, magasin)")]
        [SerializeField] private List<Entry> legendaryItems = new List<Entry>();

        public void SetItems(List<Entry> elite, List<Entry> legendary)
        {
            eliteItems = elite;
            legendaryItems = legendary;
        }

        // Élite vaincue : un objet de son palier, ou rien (null)
        public Entry RollElite(int tier)
        {
            float roll = UnityEngine.Random.value;
            if (roll < rareChance) return Pick(eliteItems, ItemData.Rarity.Rare, tier);
            if (roll < rareChance + commonChance) return Pick(eliteItems, ItemData.Rarity.Commun, tier);
            return null;
        }

        // Objet précis (légendaire d'un boss), avec sa partie dessinée ; null s'il n'est pas dans la table
        public Entry Find(ItemData item)
        {
            if (item == null)
                return null;
            return legendaryItems.Find(entry => entry.item == item) ?? eliteItems.Find(entry => entry.item == item);
        }

        // Essai (punching-ball) : toujours un objet, une rareté sur trois, tous paliers
        public Entry RollTest()
        {
            switch (UnityEngine.Random.Range(0, 3))
            {
                case 0: return Pick(eliteItems, ItemData.Rarity.Commun, 0);
                case 1: return Pick(eliteItems, ItemData.Rarity.Rare, 0);
                default: return Pick(legendaryItems, ItemData.Rarity.Legendaire, 0);
            }
        }

        // Tous les objets possibles ont la même chance ; tier 0 = tous les paliers
        private static Entry Pick(List<Entry> from, ItemData.Rarity rarity, int tier)
        {
            var candidates = new List<Entry>();
            foreach (var entry in from)
            {
                if (entry.item != null && entry.item.rarity == rarity && (tier == 0 || entry.item.tier == tier))
                    candidates.Add(entry);
            }
            return candidates.Count == 0 ? null : candidates[UnityEngine.Random.Range(0, candidates.Count)];
        }
    }
}

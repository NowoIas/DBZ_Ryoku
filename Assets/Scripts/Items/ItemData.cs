using System;
using UnityEngine;

namespace DBZ.Items
{
    // Fiche d'un objet d'inventaire (Create > DBZ > Item). Pour l'instant : affichage seul,
    // les stats ne changent rien au perso.
    [CreateAssetMenu(menuName = "DBZ/Item", fileName = "Item")]
    public class ItemData : ScriptableObject
    {
        public enum Rarity { Commun, PeuCommun, Rare, Epique, Legendaire }

        [Serializable]
        public struct Stat
        {
            [Tooltip("Libellé, ex. FORCE")]
            public string label;
            [Tooltip("Valeur affichée telle quelle, ex. +12 ou +5%")]
            public string value;
        }

        [Tooltip("Nom affiché sur la carte (en majuscules, sans accents à l'affichage)")]
        public string displayName = "OBJET";
        public Rarity rarity = Rarity.Commun;
        [Tooltip("Peut être porté (cases de la fenêtre PERSONNAGE)")]
        public bool equippable;
        [Tooltip("Image 32×32 de l'objet")]
        public Sprite icon;
        [Tooltip("4 lignes au plus sur la carte")]
        public Stat[] stats = new Stat[0];
        [TextArea(3, 6)]
        public string description = "";

        public static string RarityName(Rarity rarity)
        {
            switch (rarity)
            {
                case Rarity.PeuCommun: return "PEU COMMUN";
                case Rarity.Rare: return "RARE";
                case Rarity.Epique: return "EPIQUE";
                case Rarity.Legendaire: return "LEGENDAIRE";
                default: return "COMMUN";
            }
        }

        public static Color RarityColor(Rarity rarity)
        {
            switch (rarity)
            {
                case Rarity.PeuCommun: return new Color32(124, 240, 90, 255);
                case Rarity.Rare: return new Color32(176, 96, 255, 255);
                case Rarity.Epique: return new Color32(255, 140, 40, 255);
                case Rarity.Legendaire: return new Color32(255, 220, 60, 255);
                default: return new Color32(220, 220, 220, 255);
            }
        }
    }
}

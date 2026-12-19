using UnityEngine;

namespace DBZ.Items
{
    // Fiche d'un objet d'inventaire (Create > DBZ > Item). Équipé, ses points de stats s'ajoutent
    // aux points effectifs du joueur (PlayerStats).
    [CreateAssetMenu(menuName = "DBZ/Item", fileName = "Item")]
    public class ItemData : ScriptableObject
    {
        public enum Rarity { Commun, PeuCommun, Rare, Epique, Legendaire }
        // Type d'équipement = case de la fenêtre PERSONNAGE (même ordre que les cases : 3 à gauche, 2 à droite)
        public enum Kind { Casque, Plastron, Pantalon, Arme, Accessoire }
        public const int KindCount = 5;

        [Tooltip("Nom affiché sur la carte (en majuscules, sans accents à l'affichage)")]
        public string displayName = "OBJET";
        public Rarity rarity = Rarity.Commun;
        [Tooltip("Peut être porté (cases de la fenêtre PERSONNAGE)")]
        public bool equippable;
        [Tooltip("Case où il se porte")]
        public Kind kind = Kind.Accessoire;
        [Tooltip("Image 32×32 de l'objet")]
        public Sprite icon;
        [Header("Points de stats donnés une fois équipé (points effectifs)")]
        public int force;
        public int ki;
        public int endurance;
        [Tooltip("Vitesse")]
        public int speed;
        [TextArea(3, 6)]
        public string description = "";

        // Points donnés dans une stat (ordre de PlayerStats : Force, Ki, Endurance, Vitesse)
        public int Bonus(int stat)
        {
            switch (stat)
            {
                case 0: return force;
                case 1: return ki;
                case 2: return endurance;
                case 3: return speed;
                default: return 0;
            }
        }

        public static string StatName(int stat)
        {
            switch (stat)
            {
                case 0: return "FORCE";
                case 1: return "KI";
                case 2: return "ENDURANCE";
                default: return "VITESSE";
            }
        }

        public static string KindName(Kind kind)
        {
            switch (kind)
            {
                case Kind.Casque: return "CASQUE";
                case Kind.Plastron: return "PLASTRON";
                case Kind.Pantalon: return "PANTALON";
                case Kind.Arme: return "ARME";
                default: return "ACCESSOIRE";
            }
        }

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

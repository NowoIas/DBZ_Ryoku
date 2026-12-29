using UnityEngine;

namespace DBZ.Items
{
    // Fiche d'un objet d'inventaire (Create > DBZ > Item). Équipé, ses points de stats s'ajoutent
    // aux points effectifs du joueur (PlayerStats).
    [CreateAssetMenu(menuName = "DBZ/Item", fileName = "Item")]
    public class ItemData : ScriptableObject
    {
        // Valeurs fixes : ce sont celles enregistrées dans les fiches (1 et 3 = anciennes raretés retirées)
        public enum Rarity { Commun = 0, Rare = 2, Legendaire = 4 }
        // Type d'équipement = case de la fenêtre PERSONNAGE (même ordre que les cases : 3 à gauche, 2 à droite)
        public enum Kind { Casque, Plastron, Bottes, Arme, Accessoire }
        public const int KindCount = 5;
        // Effets spéciaux du classeur d'équilibrage (notés sur la fiche, pas encore joués).
        // Toujours ajouter à la fin : la fiche enregistre le numéro.
        public enum Effect
        {
            Aucun, Brulure, Saignement, Poison, Glace, VolDeKi, Epines, BouclierDeKi, AuraDeSangFroid, Echo, Rafale,
            Execution, EsquiveFantome, DernierRempart, InstinctDeSurvie, ChasseurDeZenis, Mentor, FrappeEclair,
            ConcentrationDeKi, RageContenue, SoinsRenforces, OndeDeChoc, PeauDeNamek, InstinctDuSurvivant
        }
        // Moment où l'effet se déclenche (même règle : ajouter à la fin)
        public enum Trigger
        {
            Aucun, AttaqueDeBase, CorpsACorps, ADistance, Critique, CompetenceLancee, QuandJeSuisTouche, QuandJeSuisVise,
            EnnemisAdjacents, CibleSous20, PvSous30, PvSous40, CoupMortel, EnnemiVaincu, GainExperience, PotionBue,
            JaugeDeColere, Soin, Etourdissement, VolDeVie
        }

        [Tooltip("Nom affiché sur la carte (en majuscules, sans accents à l'affichage)")]
        public string displayName = "OBJET";
        public Rarity rarity = Rarity.Commun;
        [Tooltip("Peut être porté (cases de la fenêtre PERSONNAGE)")]
        public bool equippable;
        [Tooltip("Case où il se porte")]
        public Kind kind = Kind.Accessoire;
        [Tooltip("Image 32×32 de l'objet")]
        public Sprite icon;
        [Tooltip("Niveau conseillé pour le porter (affiché, ne bloque pas encore)")]
        [Min(1)] public int requiredLevel = 1;
        [Tooltip("Palier du classeur (1 à 10) : donne la couleur de l'objet")]
        [Range(1, 10)] public int tier = 1;
        [Header("Points de stats donnés une fois équipé (points effectifs)")]
        public int force;
        public int ki;
        public int endurance;
        [Tooltip("Vitesse")]
        public int speed;
        [Header("Effet spécial (pas encore joué)")]
        public Effect effect = Effect.Aucun;
        public Trigger trigger = Trigger.Aucun;
        [Tooltip("Force de l'effet : 0,15 = 15 % (dégâts, soin, ralentissement, Ki volé…) ; Rafale : secondes")]
        public float effectValue;
        [Tooltip("Dégâts par tick (brûlure, saignement, poison)")]
        public float effectTickDamage;
        [Tooltip("Durée de l'effet, en secondes")]
        public float effectDuration;
        [Header("Obtention (pas encore jouée)")]
        [Tooltip("Prix d'achat en zénis")]
        [Min(0)] public int buyPrice;
        [Tooltip("Prix de revente en zénis")]
        [Min(0)] public int sellPrice;
        [Tooltip("Boss qui le lâche, magasin, quête…")]
        public string source = "";
        [Space]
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
                case Kind.Bottes: return "BOTTES";
                case Kind.Arme: return "ARME";
                default: return "ACCESSOIRE";
            }
        }

        public static string RarityName(Rarity rarity)
        {
            switch (rarity)
            {
                case Rarity.Rare: return "RARE";
                case Rarity.Legendaire: return "LEGENDAIRE";
                default: return "COMMUN";
            }
        }

        // Mêmes teintes que les fonds des objets : gris, bleu, orange
        public static Color RarityColor(Rarity rarity)
        {
            switch (rarity)
            {
                case Rarity.Rare: return new Color32(90, 170, 255, 255);
                case Rarity.Legendaire: return new Color32(255, 140, 40, 255);
                default: return new Color32(220, 220, 220, 255);
            }
        }
    }
}

using UnityEngine;

namespace DBZ.Player
{
    // Réglages d'équilibrage du joueur (fiche unique Assets/Data/Resources/Equilibrage.asset) : effets des points de stats,
    // niveaux et XP. Lus par PlayerStats et PlayerLevel, qui sont statiques : pas de champ à remplir dans un prefab,
    // la fiche est donc dans un dossier Resources et chargée par son nom.
    [CreateAssetMenu(menuName = "DBZ/Équilibrage", fileName = "Equilibrage")]
    public class BalanceSettings : ScriptableObject
    {
        private const string ResourceName = "Equilibrage";

        [Header("Points de stats")]
        [Tooltip("Points à répartir au lancement (niveau 1)")]
        [Min(0)] public int startingPoints = 5;

        [Header("Force : effet par point effectif (0,1 = +10 %)")]
        [Tooltip("Dégâts des coups au corps à corps (Ctrl)")]
        [Min(0.0001f)] public float meleeDamagePerPoint = 0.1f;

        [Header("Ki : effets par point effectif")]
        [Min(0f)] public float kiMaxPerPoint = 0.01f;
        [Tooltip("Recharge du Ki")]
        [Min(0f)] public float kiRegenPerPoint = 0.01f;
        [Tooltip("Dégâts des compétences (A, E, R)")]
        [Min(0.0001f)] public float skillDamagePerPoint = 0.1f;

        [Header("Endurance : effets par point effectif")]
        [Min(0f)] public float healthMaxPerPoint = 0.2f;
        [Tooltip("Points qui réduisent les dégâts reçus de moitié : réduction = points / (points + cette valeur)")]
        [Min(1f)] public float defenseHalfPoint = 200f;
        [Tooltip("Régénération des PV")]
        [Min(0f)] public float healthRegenPerPoint = 0.2f;
        [Tooltip("PV rendus par seconde hors combat, sans aucun point")]
        [Min(0f)] public float baseHealthRegen = 0.5f;

        [Header("Vitesse")]
        [Tooltip("Marche et course, par point effectif")]
        [Min(0.0001f)] public float moveSpeedPerPoint = 0.001f;
        [Tooltip("Critiques et pauses suivent une courbe : effet = maximum × points / (points + cette valeur), la moitié du maximum à ce nombre de points")]
        [Min(1f)] public float speedHalfPoint = 150f;
        [Tooltip("Chance de critique : maximum de la courbe (coupée par le plafond ci-dessous)")]
        [Min(0f)] public float criticalCurveMax = 1.2727f;
        [Tooltip("Chance de critique donnée par la Vitesse : plafond")]
        [Range(0f, 1f)] public float criticalCap = 0.7f;
        [Tooltip("Pauses de A, E, R : part retirée au maximum de la courbe")]
        [Range(0f, 0.95f)] public float cooldownCurveMax = 0.3333333f;
        [Tooltip("Pause entre deux coups : part retirée au maximum de la courbe")]
        [Range(0f, 0.95f)] public float meleePauseCurveMax = 0.727f;
        [Tooltip("Pause entre deux coups : jamais sous cette part de sa durée")]
        [Range(0.05f, 1f)] public float meleePauseMin = 0.6f;

        [Header("Niveaux et XP (classeur, feuille Parametres)")]
        [Min(2)] public int maxLevel = 100;
        [Tooltip("Points de stats gagnés à chaque niveau")]
        [Min(0)] public int pointsPerLevel = 5;
        [Tooltip("XP pour quitter le niveau N = a × N^b")]
        [Min(1f)] public float levelXpBase = 50f;
        [Min(0f)] public float levelXpExponent = 2f;
        [Tooltip("XP d'un ennemi normal de niveau N = a × N^b")]
        [Min(0f)] public float killXpBase = 5f;
        [Min(0f)] public float killXpExponent = 1.25f;
        [Tooltip("XP d'une élite : × un ennemi normal du même niveau")]
        [Min(0f)] public float eliteXpMultiplier = 3f;
        [Tooltip("XP d'un boss : part de l'XP qu'il faut pour quitter son niveau")]
        [Min(0f)] public float bossXpShare = 0.5f;

        [Header("Essai (éditeur seulement)")]
        [Tooltip("Niveau du joueur au lancement du Play ; 1 = partie normale")]
        [Min(1)] public int testStartLevel = 1;
        [Tooltip("Si le niveau d'essai dépasse 1, tous les points sont répartis selon ces parts : Force, Ki, Endurance, Vitesse. Tout à 0 = points laissés à répartir")]
        public float[] testStatShares = { 0.38f, 0.12f, 0.28f, 0.22f };

        private static BalanceSettings current;

        public static BalanceSettings Current
        {
            get
            {
                if (current == null)
                {
                    current = Resources.Load<BalanceSettings>(ResourceName);
                    if (current == null)
                    {
                        // Le jeu reste jouable avec les valeurs par défaut ci-dessus
                        Debug.LogError($"Fiche d'équilibrage introuvable : Resources/{ResourceName}.asset");
                        current = CreateInstance<BalanceSettings>();
                    }
                }
                return current;
            }
        }

        // XP pour quitter ce niveau
        public int XpToLeave(int level) => Mathf.Max(1, Mathf.RoundToInt(levelXpBase * Mathf.Pow(level, levelXpExponent)));

        // XP d'un ennemi normal de ce niveau
        public float KillXp(int level) => killXpBase * Mathf.Pow(level, killXpExponent);

        // Domain Reload désactivé : la fiche est relue à chaque lancement du mode Play
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            current = null;
        }
    }
}

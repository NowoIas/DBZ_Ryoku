using System;
using UnityEngine;

namespace DBZ.Player
{
    // Points de statistiques du joueur (onglet Statistiques du menu) : Force, Ki, Endurance, Vitesse.
    // Statique : gardés d'une scène à l'autre et à la mort, remis à zéro à chaque lancement du mode Play.
    // Points dépensés ≠ points effectifs (2026-12-17, util.) : de 0 à 100 effectifs, 1 point dépensé = 1 effectif ;
    // de 101 à 200, 2 dépensés = 1 ; de 201 à 300, 3 dépensés = 1. Maximum 300 effectifs = 600 dépensés.
    // Les effets se calculent sur les points effectifs.
    public static class PlayerStats
    {
        public const int Force = 0, Ki = 1, Endurance = 2, Speed = 3;
        public const int StatCount = 4;
        public const int TierSize = 100, TierCount = 3;
        public const int MaxEffective = TierSize * TierCount;
        public const int MaxSpentPerStat = TierSize * (1 + 2 + 3);

        // Réglages (points de départ, effets par point effectif) : fiche Equilibrage.asset, voir BalanceSettings
        private static BalanceSettings Settings => BalanceSettings.Current;
        public static int StartingPoints => Settings.startingPoints;
        public static float MeleeDamagePerPoint => Settings.meleeDamagePerPoint;
        public static float KiMaxPerPoint => Settings.kiMaxPerPoint;
        public static float KiRegenPerPoint => Settings.kiRegenPerPoint;
        public static float SkillDamagePerPoint => Settings.skillDamagePerPoint;
        public static float HealthMaxPerPoint => Settings.healthMaxPerPoint;
        public static float HealthRegenPerPoint => Settings.healthRegenPerPoint;
        public static float BaseHealthRegen => Settings.baseHealthRegen;
        public static float MoveSpeedPerPoint => Settings.moveSpeedPerPoint;

        private static int[] points = new int[StatCount];   // points dépensés
        private static int gained;                          // points gagnés en plus de ceux du départ (niveaux)

        public static event Action Changed;

        public static int Unspent => Total - Spent;
        // Points dépensés dans une stat
        public static int Get(int stat) => points[stat];
        // Points effectifs des points dépensés seuls (sans les objets)
        public static int GetEffective(int stat) => Effective(points[stat]);
        // Points donnés par les objets portés
        public static int ItemBonus(int stat) => DBZ.Items.Equipment.StatBonus(stat);
        // Points effectifs qui comptent : dépensés + objets, 300 au plus
        public static int GetTotal(int stat) => WithItems(stat, GetEffective(stat));
        public static int WithItems(int stat, int effective) => Mathf.Min(MaxEffective, effective + ItemBonus(stat));
        // Tous les points gagnés (dépensés ou non) : c'est ce que rend la réinitialisation
        public static int Total => StartingPoints + gained;
        private static int Spent
        {
            get
            {
                int spent = 0;
                foreach (int p in points) spent += p;
                return spent;
            }
        }

        // Points effectifs pour un nombre de points dépensés
        public static int Effective(int spent)
        {
            int effective = 0;
            for (int tier = 0; tier < TierCount && spent > 0; tier++)
            {
                int cost = tier + 1;
                int bought = Mathf.Min(TierSize, spent / cost);
                effective += bought;
                spent -= bought * cost;
                if (bought < TierSize) break;
            }
            return effective;
        }

        // Points à dépenser pour atteindre un nombre de points effectifs (inverse d'Effective)
        public static int SpentFor(int effective)
        {
            effective = Mathf.Clamp(effective, 0, MaxEffective);
            int spent = 0;
            for (int tier = 0; tier < TierCount && effective > 0; tier++)
            {
                int bought = Mathf.Min(TierSize, effective);
                spent += bought * (tier + 1);
                effective -= bought;
            }
            return spent;
        }

        // Effets des points validés
        public static float MeleeDamageMultiplier => 1f + MeleeDamagePerPoint * (GetTotal(Force) + PassiveForcePoints);
        public static float SkillDamageMultiplier => 1f + SkillDamagePerPoint * (GetTotal(Ki) + PassiveKiPoints);
        public static float KiMultiplier => 1f + KiMaxPerPoint * GetTotal(Ki);
        public static float KiRegenMultiplier => 1f + KiRegenPerPoint * (GetTotal(Ki) + PassiveKiPoints);
        public static float HealthMultiplier => HealthMultiplierFor(GetTotal(Endurance));
        public static float HealthRegenPerSecond => HealthRegenFor(GetTotal(Endurance));
        // Part des dégâts reçus qui passe encore (1 = tout), Endurance
        public static float DamageTakenMultiplier => 1f - DefenseFor(GetTotal(Endurance));

        // Effets pour un nombre de points effectifs donné (aussi pour l'aperçu des points en attente, StatsPanel)
        public static float HealthMultiplierFor(float endurance) => (1f + HealthMaxPerPoint * endurance) * CharacterHealthMultiplier;
        public static float HealthRegenFor(float endurance) => BaseHealthRegen * (1f + HealthRegenPerPoint * endurance) * CharacterHealthMultiplier;
        public static float DefenseFor(float endurance) => Curve(endurance, Settings.defenseHalfPoint);
        public static float CriticalFor(float speed) => Mathf.Min(Settings.criticalCap, Settings.criticalCurveMax * Curve(speed, Settings.speedHalfPoint));
        public static float CooldownReductionFor(float speed) => Settings.cooldownCurveMax * Curve(speed, Settings.speedHalfPoint);
        // Monte vite puis de moins en moins : 0 sans point, la moitié à halfPoint, jamais 1
        private static float Curve(float points, float halfPoint) => points <= 0f ? 0f : points / (points + halfPoint);

        // Perso joué (réglé par le PlayerController, pas par la démo du menu) : ses multiplicateurs, ou ceux du perso
        // d'origine pendant une fusion. Dégâts selon le niveau du joueur
        public static CharacterData Character { get; set; }
        public static float CharacterDamageMultiplier => Character != null ? Character.StatsSource.DamageMultiplierAt(PlayerLevel.Level) : 1f;
        public static float CharacterHealthMultiplier => Character != null ? Character.StatsSource.healthMultiplier : 1f;

        // Points donnés par le passif du perso pour chaque ennemi autour de lui (Goku : Force, Vegeta : Ki) : une part des points
        // qu'il a déjà, en plus du maximum.
        // Le Ki max n'en profite pas : la jauge sauterait à chaque ennemi qui approche
        public static float PassiveForcePoints => PassiveForceFor(GetTotal(Force));
        public static float PassiveKiPoints => PassiveKiFor(GetTotal(Ki));
        public static float PassiveForceFor(float force) => force * PlayerNearbyEnemies.ForceRatio;
        public static float PassiveKiFor(float ki) => ki * PlayerNearbyEnemies.KiRatio;
        // Points de Vitesse donnés par le passif du perso : rage de Gohan, PV bas de Trunks
        public static float PassiveSpeedPoints => PlayerRage.SpeedPoints + PlayerLowHealthSpeed.SpeedPoints;
        // Vitesse : points + objets (300 au plus) + passif (en plus du maximum, sinon il serait perdu)
        private static float SpeedTotal => GetTotal(Speed) + PassiveSpeedPoints;
        public static float SpeedMultiplier => 1f + MoveSpeedPerPoint * SpeedTotal;
        public static float CriticalBonus => CriticalFor(SpeedTotal);
        public static float CooldownMultiplier => 1f - CooldownReductionFor(SpeedTotal);
        // Vitesse d'attaque = inverse de la pause entre deux coups
        public static float AttackSpeedMultiplier =>
            1f / Mathf.Max(Settings.meleePauseMin, 1f - Settings.meleePauseCurveMax * Curve(SpeedTotal, Settings.speedHalfPoint));

        // Valide une nouvelle répartition (bouton Valider) ; refusée si elle demande plus de points qu'il n'y en a
        public static bool Apply(int[] values)
        {
            if (values == null || values.Length != StatCount) return false;
            int sum = 0;
            foreach (int v in values)
            {
                if (v < 0 || v > MaxSpentPerStat) return false;
                sum += v;
            }
            if (sum > Total) return false;
            for (int i = 0; i < StatCount; i++) points[i] = values[i];
            Changed?.Invoke();
            return true;
        }

        // Répartit tous les points selon des parts (réglage d'essai du niveau de départ) ; parts vides ou à 0 : rien
        public static void SpendAll(float[] shares)
        {
            if (shares == null || shares.Length != StatCount) return;
            float sum = 0f;
            foreach (float share in shares) sum += Mathf.Max(0f, share);
            if (sum <= 0f) return;
            // Cumul arrondi : la somme des 4 stats tombe juste sur le total
            var values = new int[StatCount];
            float cumulated = 0f;
            int spent = 0;
            for (int i = 0; i < StatCount; i++)
            {
                cumulated += Mathf.Max(0f, shares[i]) / sum;
                int upTo = i == StatCount - 1 ? Total : Mathf.RoundToInt(Total * cumulated);
                values[i] = Mathf.Clamp(upTo - spent, 0, MaxSpentPerStat);
                spent += values[i];
            }
            Apply(values);
        }

        // Objet équipé / retiré : effets recalculés (PlayerController, onglet STATISTIQUES)
        public static void NotifyEquipmentChanged() => Changed?.Invoke();

        // Points gagnés plus tard (niveaux)
        public static void AddPoints(int amount)
        {
            if (amount <= 0) return;
            gained += amount;
            Changed?.Invoke();
        }

        // Domain Reload désactivé : sans cette remise à zéro, les points d'un ancien lancement du mode Play resteraient
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            points = new int[StatCount];
            gained = 0;
            Character = null;
            Changed = null;
        }
    }
}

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
        // Pas encore d'XP : points donnés au départ pour essayer
        public const int StartingPoints = 100;

        // Effets par point effectif (valeurs validées par l'util. le 2026-12-17, à équilibrer)
        public const float MeleeDamagePerPoint = 0.005f;    // Force : coups au corps à corps (Ctrl)
        public const float KiMaxPerPoint = 0.005f;          // Ki : Ki max
        public const float KiRegenPerPoint = 0.01f;         // Ki : recharge du Ki
        public const float SkillDamagePerPoint = 0.005f;    // Ki : dégâts des compétences (A, E, R)
        public const float HealthMaxPerPoint = 0.005f;      // Endurance : PV max
        public const float HealthRegenPerPoint = 0.01f;     // Endurance : régénération des PV
        public const float BaseHealthRegen = 0.5f;          // PV / s hors combat, sans point
        public const float MoveSpeedPerPoint = 0.001f;      // Vitesse : marche et course
        public const float CriticalPerPoint = 0.0005f;      // Vitesse : chance de critique (ajoutée)
        public const float CooldownPerPoint = 0.001f;       // Vitesse : pauses de A, E, R (réduites)
        public const float AttackSpeedPerPoint = 0.001f;    // Vitesse : pause entre deux coups (raccourcie)

        private static int[] points = new int[StatCount];   // points dépensés
        private static int unspent = StartingPoints;

        public static event Action Changed;

        public static int Unspent => unspent;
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
        public static int Total
        {
            get
            {
                int total = unspent;
                foreach (int p in points) total += p;
                return total;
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
        public static float HealthMultiplier => 1f + HealthMaxPerPoint * GetTotal(Endurance);
        public static float HealthRegenPerSecond => BaseHealthRegen * (1f + HealthRegenPerPoint * GetTotal(Endurance));
        // Points donnés par le passif du perso pour chaque ennemi autour de lui (Goku : Force, Vegeta : Ki), en plus du maximum.
        // Le Ki max n'en profite pas : la jauge sauterait à chaque ennemi qui approche
        public static float PassiveForcePoints => PlayerNearbyEnemies.ForcePoints;
        public static float PassiveKiPoints => PlayerNearbyEnemies.KiPoints;
        // Points de Vitesse donnés par le passif du perso : rage de Gohan, PV bas de Trunks
        public static float PassiveSpeedPoints => PlayerRage.SpeedPoints + PlayerLowHealthSpeed.SpeedPoints;
        // Vitesse : points + objets (300 au plus) + passif (en plus du maximum, sinon il serait perdu)
        private static float SpeedTotal => GetTotal(Speed) + PassiveSpeedPoints;
        public static float SpeedMultiplier => 1f + MoveSpeedPerPoint * SpeedTotal;
        public static float CriticalBonus => CriticalPerPoint * SpeedTotal;
        public static float CooldownMultiplier => Mathf.Max(0.1f, 1f - CooldownPerPoint * SpeedTotal);
        public static float AttackSpeedMultiplier => 1f + AttackSpeedPerPoint * SpeedTotal;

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
            int total = Total;
            if (sum > total) return false;
            for (int i = 0; i < StatCount; i++) points[i] = values[i];
            unspent = total - sum;
            Changed?.Invoke();
            return true;
        }

        // Objet équipé / retiré : effets recalculés (PlayerController, onglet STATISTIQUES)
        public static void NotifyEquipmentChanged() => Changed?.Invoke();

        // Points gagnés plus tard (niveaux)
        public static void AddPoints(int amount)
        {
            if (amount <= 0) return;
            unspent += amount;
            Changed?.Invoke();
        }

        // Domain Reload désactivé : sans cette remise à zéro, les points d'un ancien lancement du mode Play resteraient
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            points = new int[StatCount];
            unspent = StartingPoints;
            Changed = null;
        }
    }
}

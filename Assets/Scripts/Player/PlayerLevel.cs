using System;
using UnityEngine;

namespace DBZ.Player
{
    // Niveau et XP du joueur (courbes dans Equilibrage.asset, voir BalanceSettings) : +PointsPerLevel points à répartir
    // à chaque niveau (PlayerStats.AddPoints). L'XP d'un ennemi dépend de son niveau et de son rang (EnemyLevel).
    // Statique : gardé entre scènes et à la mort, remis au niveau 1 à chaque lancement du Play.
    public static class PlayerLevel
    {
        private static BalanceSettings Settings => BalanceSettings.Current;
        public static int MaxLevel => Settings.maxLevel;
        public static int PointsPerLevel => Settings.pointsPerLevel;

        public static int Level { get; private set; } = 1;
        public static int Xp { get; private set; }            // dans le niveau en cours
        public static bool IsMax => Level >= MaxLevel;
        public static int XpNeeded => Settings.XpToLeave(IsMax ? MaxLevel - 1 : Level);
        public static float Progress => IsMax ? 1f : (float)Xp / XpNeeded;

        public static event Action Changed;
        public static event Action<int> LevelUp;              // nouveau niveau

        // Ennemi mis K.O. par le joueur : XP × passif du perso joué à cet instant (Goten, Gotenks : le double)
        public static void AddKillXp(float amount)
        {
            if (amount <= 0f) return;
            var tagged = GameObject.FindWithTag("Player");
            var player = tagged != null ? tagged.GetComponent<PlayerController>() : null;
            float multiplier = player != null && player.character != null ? player.character.PassiveSource.xpMultiplier : 1f;
            AddXp(Mathf.Max(1, Mathf.RoundToInt(amount * multiplier)));
        }

        public static void AddXp(int amount)
        {
            if (amount <= 0 || IsMax) return;
            Xp += amount;
            while (!IsMax && Xp >= XpNeeded)
            {
                Xp -= XpNeeded;
                Level++;
                PlayerStats.AddPoints(PointsPerLevel);
                DBZ.Social.ChatLog.AddSystem($"Niveau {Level} ! +{PointsPerLevel} points de stats à répartir.");
                LevelUp?.Invoke(Level);
            }
            if (IsMax) Xp = XpNeeded;   // barre pleine au niveau max
            Changed?.Invoke();
        }

        // Réglage d'essai : démarre au niveau voulu, points répartis. BeforeSceneLoad = après toutes les remises à zéro
        // (SubsystemRegistration), dont l'ordre entre classes n'est pas garanti. Jamais dans une version publiée
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ApplyTestStartLevel()
        {
            if (!Application.isEditor || Settings.testStartLevel <= 1) return;
            Level = Mathf.Min(Settings.testStartLevel, MaxLevel);
            if (IsMax) Xp = XpNeeded;
            PlayerStats.AddPoints(PointsPerLevel * (Level - 1));
            PlayerStats.SpendAll(Settings.testStatShares);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Level = 1;
            Xp = 0;
            Changed = null;
            LevelUp = null;
        }
    }
}

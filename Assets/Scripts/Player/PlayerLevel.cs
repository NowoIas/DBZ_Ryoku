using System;
using UnityEngine;

namespace DBZ.Player
{
    // Niveau et XP du joueur (test, 2026-12-20) : 5 niveaux au plus, +PointsPerLevel points de stats à répartir
    // à chaque niveau (PlayerStats.AddPoints). Tout ennemi tué par le joueur (punching-ball compris) donne XpPerKill.
    // Statique : gardé entre scènes et à la mort, remis au niveau 1 à chaque lancement du Play.
    public static class PlayerLevel
    {
        public const int MaxLevel = 5;
        public const int PointsPerLevel = 5;
        public const int XpPerKill = 100;
        // XP pour passer du niveau n au suivant (n = 1 à 4) : 700 en tout = 7 ennemis
        private static readonly int[] XpToNext = { 100, 150, 200, 250 };

        public static int Level { get; private set; } = 1;
        public static int Xp { get; private set; }            // dans le niveau en cours
        public static bool IsMax => Level >= MaxLevel;
        public static int XpNeeded => IsMax ? XpToNext[MaxLevel - 2] : XpToNext[Level - 1];
        public static float Progress => IsMax ? 1f : (float)Xp / XpNeeded;

        public static event Action Changed;
        public static event Action<int> LevelUp;              // nouveau niveau

        // Ennemi mis K.O. par le joueur : XP × passif du perso joué à cet instant (Goten, Gotenks : le double)
        public static void AddKillXp()
        {
            var tagged = GameObject.FindWithTag("Player");
            var player = tagged != null ? tagged.GetComponent<PlayerController>() : null;
            float multiplier = player != null && player.character != null ? player.character.PassiveSource.xpMultiplier : 1f;
            AddXp(Mathf.RoundToInt(XpPerKill * multiplier));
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

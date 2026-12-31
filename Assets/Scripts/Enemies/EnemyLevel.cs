using DBZ.Player;
using UnityEngine;

namespace DBZ.Enemies
{
    // Niveau et rang d'un ennemi (classeur d'équilibrage) : donne l'XP de son K.O. (PlayerCombat, ou BossReward pour un boss).
    // Sans ce composant, un ennemi ne donne pas d'XP : sbires appelés sans fin (Cell Jr, Mini Yakon, Enzime)
    [DisallowMultipleComponent]
    public class EnemyLevel : MonoBehaviour
    {
        public enum EnemyRank { Normal, Elite, Boss }

        [Range(1, 100)] [SerializeField] private int level = 1;
        [SerializeField] private EnemyRank rank = EnemyRank.Normal;
        [Tooltip("Part de l'XP donnée : 0,5 pour deux boss qui forment un seul combat, ou un mini-boss")]
        [Range(0f, 1f)] [SerializeField] private float xpShare = 1f;

        public int Level => level;
        public EnemyRank Rank => rank;
        public bool IsBoss => rank == EnemyRank.Boss;
        // Part gardée par un morceau (ver coupé, WormBody)
        public float PieceShare { get; set; } = 1f;

        // XP avant le passif du perso (Goten : le double)
        public float XpReward => FullXp * xpShare * PieceShare;

        private float FullXp
        {
            get
            {
                var settings = BalanceSettings.Current;
                switch (rank)
                {
                    case EnemyRank.Boss: return settings.XpToLeave(level) * settings.bossXpShare;
                    case EnemyRank.Elite: return settings.KillXp(level) * settings.eliteXpMultiplier;
                    default: return settings.KillXp(level);
                }
            }
        }
    }
}

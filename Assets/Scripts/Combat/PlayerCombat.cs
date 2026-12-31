using UnityEngine;

namespace DBZ.Combat
{
    // Dernier moment où le joueur a infligé ou reçu des dégâts : le vol est interdit un moment après un combat.
    // Statique : gardé d'une scène à l'autre (Time.time continue)
    public static class PlayerCombat
    {
        private static float lastFightTime = float.NegativeInfinity;

        public static float SecondsSinceFight => Time.time - lastFightTime;

        public static void RegisterFight()
        {
            lastFightTime = Time.time;
        }

        // Coup du joueur : compte comme un combat seulement si la cible était encore en vie.
        // Les alliés ne sont jamais blessés par le joueur (ses tirs s'arrêtent quand même sur eux)
        // usesForce : coup physique (Ctrl, épée de Trunks et son saignement, toupie de Piccolo), bonus de Force ; sinon bonus de Ki
        // source : ce qui frappe (coup, projectile, boule, tic d'un rayon), pour la rage de Gohan qui le compte une seule fois ;
        // vide = dégâts répétés d'un état (saignement, brûlure)
        public static void Hit(Health target, float amount, bool isCritical = false, bool usesForce = false, object source = null)
        {
            if (target.IsDead || target.IsAlly || amount <= 0f)
                return;
            // Points de stats et multiplicateur du perso (PlayerStats), sauf sur les dégâts que le joueur subit lui-même (poison…)
            bool isPlayer = target.CompareTag("Player");
            if (!isPlayer)
                amount *= (usesForce ? DBZ.Player.PlayerStats.MeleeDamageMultiplier : DBZ.Player.PlayerStats.SkillDamageMultiplier)
                    * DBZ.Player.PlayerStats.CharacterDamageMultiplier * DBZ.Player.PlayerRage.DamageMultiplier;
            float before = target.Current;
            target.TakeDamage(amount, isCritical);
            // Mannequin de la démo du menu de sélection : ni combat compté (vol, régénération), ni XP
            if (target.GetComponent<DemoTarget>() != null) return;
            RegisterFight();
            if (!isPlayer && target.Current < before) DBZ.Player.PlayerRage.RegisterHitGiven(source);
            // Ennemi mis K.O. par le joueur : XP selon son niveau. Sans EnemyLevel (sbires, décor) : rien.
            // Boss : versée par BossReward à sa vraie mort (Kid Buu se reforme)
            if (target.IsDead && !isPlayer && target.TryGetComponent(out DBZ.Enemies.EnemyLevel enemy) && !enemy.IsBoss)
                DBZ.Player.PlayerLevel.AddKillXp(enemy.XpReward);
        }

        // Domain Reload désactivé : sans cette remise à zéro, l'heure d'un ancien lancement du mode Play resterait
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            lastFightTime = float.NegativeInfinity;
        }
    }
}

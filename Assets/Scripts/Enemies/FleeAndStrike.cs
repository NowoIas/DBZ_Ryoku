using DBZ.Combat;
using UnityEngine;

namespace DBZ.Enemies
{
    // Ennemi fuyard qui attaque par moments (faucon) : une fois Goku repéré, il alterne
    //   fuite (garde ses distances, recule si Goku s'approche) → attaque (fonce sur Goku, plus vite, un coup plus fort)
    //   → fuite...
    // Avec un HawkDive sur le prefab (2026-12-01) : l'attaque = se placer aligné puis piquer sur Goku (DiveDone → fuite).
    // Toujours touchable. Se sert des styles de combat d'EnemyController (Ranged sans tir = fuite, Melee = attaque)
    [RequireComponent(typeof(EnemyController), typeof(Health))]
    public class FleeAndStrike : MonoBehaviour
    {
        [Header("Fuite")]
        [Tooltip("Durée de la fuite, en secondes (tirée au hasard entre ces deux valeurs)")]
        [SerializeField] private Vector2 fleeDuration = new Vector2(3f, 4f);
        [Tooltip("Vitesse pendant la fuite (× vitesse de marche de l'ennemi)")]
        [SerializeField] private float fleeSpeedMultiplier = 1.3f;

        [Header("Attaque")]
        [Tooltip("Vitesse quand il fonce sur Goku (× vitesse de marche de l'ennemi)")]
        [SerializeField] private float attackSpeedMultiplier = 1.5f;
        [Tooltip("Dégâts du coup porté pendant l'attaque (coincé pendant la fuite : dégâts normaux de l'ennemi)")]
        [SerializeField] private float strikeDamage = 8f;
        [Tooltip("Coups donnés avant de repartir en fuite")]
        [SerializeField] private int strikesPerAttack = 1;
        [Tooltip("Sans avoir pu frapper au bout de cette durée, il repart en fuite, en secondes")]
        [SerializeField] private float maxAttackDuration = 3f;

        private enum Phase { Idle, Flee, Attack }

        private EnemyController controller;
        private Health health;
        private Phase phase = Phase.Idle;
        private float phaseEnd;
        private int strikesLeft;

        private void Awake()
        {
            controller = GetComponent<EnemyController>();
            health = GetComponent<Health>();
            controller.ChaseStarted += OnChaseStarted;
            controller.MeleeAttackDone += OnMeleeAttackDone;
        }

        private void OnDestroy()
        {
            if (controller == null)
                return;
            controller.ChaseStarted -= OnChaseStarted;
            controller.MeleeAttackDone -= OnMeleeAttackDone;
        }

        // Goku repéré : il commence par fuir
        private void OnChaseStarted()
        {
            BeginFlee();
        }

        // Phase d'attaque en cours (lu par le piqué HawkDive, qui ne part que pendant cette phase)
        public bool IsAttacking => phase == Phase.Attack;

        // Piqué fini (touché ou raté) : retour à la fuite
        public void DiveDone()
        {
            if (phase == Phase.Attack)
                BeginFlee();
        }

        private void OnMeleeAttackDone()
        {
            if (phase != Phase.Attack)
                return;
            strikesLeft--;
            if (strikesLeft <= 0)
                BeginFlee();
        }

        private void Update()
        {
            if (health.IsDead)
                return;

            // Poursuite finie (Goku loin, K.O., en vol) : comportement normal jusqu'au prochain repérage
            if (!controller.IsChasing)
            {
                if (phase != Phase.Idle)
                {
                    phase = Phase.Idle;
                    controller.Style = EnemyController.CombatStyle.Ranged;
                    controller.SpeedMultiplier = 1f;
                    controller.DamageMultiplier = 1f;
                }
                return;
            }

            if (Time.time < phaseEnd)
                return;
            if (phase == Phase.Flee)
                BeginAttack();
            else if (phase == Phase.Attack)
                BeginFlee();
        }

        private void BeginFlee()
        {
            phase = Phase.Flee;
            phaseEnd = Time.time + Random.Range(fleeDuration.x, fleeDuration.y);
            controller.Style = EnemyController.CombatStyle.Ranged;
            controller.SpeedMultiplier = fleeSpeedMultiplier;
            controller.DamageMultiplier = 1f;
        }

        private void BeginAttack()
        {
            phase = Phase.Attack;
            phaseEnd = Time.time + maxAttackDuration;
            strikesLeft = Mathf.Max(1, strikesPerAttack);
            controller.Style = EnemyController.CombatStyle.Melee;
            controller.SpeedMultiplier = attackSpeedMultiplier;
            // Coup plus fort que les coups normaux de l'ennemi
            controller.DamageMultiplier = controller.MeleeDamage > 0f ? strikeDamage / controller.MeleeDamage : 1f;
        }

    }
}

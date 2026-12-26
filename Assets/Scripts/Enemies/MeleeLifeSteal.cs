using DBZ.Combat;
using UnityEngine;

namespace DBZ.Enemies
{
    // Morsure qui rend des PV à l'ennemi (Vampire, Nosferatu, Vlad) : à chaque coup au corps à corps qui touche Goku.
    // Seul le coup soigne, pas le saignement laissé par MeleeBleed : sinon l'ennemi serait très dur à tuer
    [RequireComponent(typeof(EnemyController), typeof(Health))]
    public class MeleeLifeSteal : MonoBehaviour
    {
        [Tooltip("PV rendus à l'ennemi par coup qui touche (sans dépasser ses PV max)")]
        [SerializeField] private float healPerHit = 4f;

        private EnemyController controller;
        private Health health;

        private void Awake()
        {
            controller = GetComponent<EnemyController>();
            health = GetComponent<Health>();
        }

        private void OnEnable()
        {
            controller.MeleeHitPlayer += OnHit;
        }

        private void OnDisable()
        {
            controller.MeleeHitPlayer -= OnHit;
        }

        private void OnHit(Health target)
        {
            // Rien à voler si le coup n'a rien fait (Goku K.O. ou intouchable)
            if (target == null || target.IsDead || target.IsInvulnerable)
                return;
            health.Heal(healPerHit);
        }
    }
}

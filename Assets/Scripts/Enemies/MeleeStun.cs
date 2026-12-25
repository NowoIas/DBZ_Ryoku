using DBZ.Combat;
using UnityEngine;

namespace DBZ.Enemies
{
    // Coups au corps à corps qui étourdissent Goku (Cyborg : poing électrique), même état que le taser de Ladybug.
    // Pas de limite ici : c'est l'immunité du composant Stun du joueur qui empêche l'étourdissement en boucle, pour
    // qu'elle vaille aussi quand plusieurs ennemis frappent. Posé sur un ennemi qui a un EnemyController
    [RequireComponent(typeof(EnemyController))]
    public class MeleeStun : MonoBehaviour
    {
        [Tooltip("Étourdissement de Goku à chaque coup qui touche (secondes)")]
        [SerializeField, Min(0f)] private float stunDuration = 0.6f;

        private EnemyController controller;

        private void Awake()
        {
            controller = GetComponent<EnemyController>();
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
            // Rien si le coup n'a rien fait (Goku K.O. ou intouchable)
            if (target == null || target.IsDead || target.IsInvulnerable)
                return;
            if (target.TryGetComponent(out Stun stun))
                stun.TryStun(stunDuration);
        }
    }
}

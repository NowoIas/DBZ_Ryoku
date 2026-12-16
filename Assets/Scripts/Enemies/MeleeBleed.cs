using DBZ.Combat;
using UnityEngine;

namespace DBZ.Enemies
{
    // Coups au corps à corps qui laissent un état à dégâts répétés sur Goku (2026-12-16) : saignement (Kuma Mercenary,
    // même état que l'épée de Trunks) ou poison (scorpions : plus long, plus lent). Un nouveau coup
    // relance la durée sans cumuler les dégâts. Posé sur un ennemi qui a un EnemyController ; rien si le coup ne touche pas
    [RequireComponent(typeof(EnemyController))]
    public class MeleeBleed : MonoBehaviour
    {
        public enum Effect { Bleed, Poison }

        [Tooltip("État laissé par le coup : saignement ou poison")]
        [SerializeField] private Effect effect = Effect.Bleed;
        [Tooltip("Durée du saignement (secondes)")]
        [SerializeField] private float bleedDuration = 3f;
        [Tooltip("Dégâts à chaque tic")]
        [SerializeField] private float bleedDamage = 2f;
        [Tooltip("Temps entre deux tics (secondes)")]
        [SerializeField] private float bleedInterval = 0.5f;
        [Tooltip("Icône fixe (si pas d'images animées)")]
        [SerializeField] private Sprite bleedIcon;
        [Tooltip("Icône animée (bleed_anim_0…3), une image de plus à chaque tic")]
        [SerializeField] private Sprite[] bleedIconFrames;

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
            // Pas de saignement si le coup n'a rien fait (Goku K.O. ou intouchable)
            if (target == null || target.IsDead || target.IsInvulnerable || bleedDuration <= 0f)
                return;
            string status = effect == Effect.Poison ? StatusEffects.Poison : StatusEffects.Bleed;
            StatusEffects.Of(target).AddDamageOverTime(status, bleedDuration, bleedDamage, bleedInterval,
                bleedIcon, bleedIconFrames);
        }
    }
}

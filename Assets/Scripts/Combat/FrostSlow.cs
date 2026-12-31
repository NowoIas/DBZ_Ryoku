using System;
using UnityEngine;

namespace DBZ.Combat
{
    // Gel (2026-12-31, Banshee de Vegeto) : l'ennemi touché est ralenti (marche, animations, pauses entre ses attaques),
    // teinté de glace, avec une icône (cristaux et flocons essayés puis retirés, choix util.). Pas relancé pendant qu'il dure, puis
    // immunité : un rayon tenu ne gèle pas sans fin. Ajouté tout seul au premier gel (TryApply).
    // Ne touche pas à EnemyController.SpeedMultiplier, que d'autres composants écrasent (rage, fuite du faucon) :
    // EnemyController et Turret lisent FactorOn / LostTime.
    public class FrostSlow : MonoBehaviour
    {
        public const string StatusName = "frost";

        // Réglages posés sur ce qui gèle (prefab du rayon)
        [Serializable]
        public class Settings
        {
            [Tooltip("Durée du gel (secondes) ; 0 = ne gèle pas")]
            [Min(0f)] public float duration;
            [Tooltip("Part de vitesse perdue (0,25 = 25 % moins vite)")]
            [Range(0f, 0.95f)] public float slow = 0.25f;
            [Tooltip("Après le gel : temps sans nouveau gel possible (secondes)")]
            [Min(0f)] public float immunity = 2f;
            [Tooltip("Matériau de la teinte glacée (Shaders/Frost.mat)")]
            public Material material;
            [Tooltip("Icône au-dessus de l'ennemi, en boucle (frost_anim_0…3)")]
            public Sprite[] iconFrames;
            [Min(0f)] public float iconFramesPerSecond = 4f;
        }

        private Health health;
        private SpriteRenderer spriteRenderer;
        private Animator animator;
        private Settings settings;
        private Material originalMaterial;
        private float savedAnimatorSpeed = 1f;
        private float startTime;
        private float immuneUntil = float.MinValue;

        public bool IsFrozen { get; private set; }
        // Vitesse de l'ennemi : 1 = normale
        private float Factor => IsFrozen ? 1f - settings.slow : 1f;

        public static float FactorOn(GameObject owner)
        {
            return owner.TryGetComponent(out FrostSlow frost) ? frost.Factor : 1f;
        }

        // Temps à ajouter aux pauses en cours pour qu'elles s'écoulent au ralenti (0 = pas gelé)
        public static float LostTimeOn(GameObject owner)
        {
            return Time.deltaTime * (1f - FactorOn(owner));
        }

        // Refusé : K.O., allié, intouchable (stase), joueur, déjà gelé ou encore protégé
        public static bool TryApply(Health target, Settings settings)
        {
            if (settings == null || settings.duration <= 0f || target == null || target.IsDead || target.IsAlly
                || target.IsInvulnerable || target.CompareTag("Player"))
                return false;
            if (!target.TryGetComponent(out FrostSlow frost))
                frost = target.gameObject.AddComponent<FrostSlow>();
            if (frost.IsFrozen || Time.time < frost.immuneUntil)
                return false;
            frost.Begin(settings);
            return true;
        }

        private void Awake()
        {
            health = GetComponent<Health>();
            spriteRenderer = GetComponent<SpriteRenderer>();
            animator = GetComponent<Animator>();
            health.Died += End;
        }

        private void OnDestroy() => health.Died -= End;

        private void OnDisable() => End();

        private void Begin(Settings newSettings)
        {
            settings = newSettings;
            startTime = Time.time;
            IsFrozen = true;
            if (animator != null)
            {
                savedAnimatorSpeed = animator.speed;
                animator.speed = savedAnimatorSpeed * Factor;
            }
            StatusEffects.Of(health).AddAnimated(StatusName, settings.duration, settings.iconFrames, settings.iconFramesPerSecond);

            if (spriteRenderer != null && settings.material != null)
            {
                originalMaterial = spriteRenderer.sharedMaterial;
                spriteRenderer.sharedMaterial = settings.material;
            }
        }

        private void End()
        {
            if (!IsFrozen)
                return;
            IsFrozen = false;
            immuneUntil = Time.time + settings.immunity;
            if (animator != null)
                animator.speed = savedAnimatorSpeed;
            // Un autre effet a pu changer le matériau entre-temps (mort en pierre) : on ne l'écrase pas
            if (spriteRenderer != null && settings.material != null && spriteRenderer.sharedMaterial == settings.material)
                spriteRenderer.sharedMaterial = originalMaterial;
        }

        private void Update()
        {
            if (IsFrozen && Time.time - startTime >= settings.duration)
                End();
        }
    }
}

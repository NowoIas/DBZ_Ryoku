using System.Collections;
using UnityEngine;

namespace DBZ.Combat
{
    // Étourdissement électrique de Goku (2026-12-16, taser de Ladybug) : posé sur le prefab Player, sur le modèle de la
    // pétrification. Touché : Goku est figé (Animator arrêté, PlayerController ne décide plus rien et coupe rayon /
    // Genkidama tenus ; appuis gardés pour après) pendant la durée donnée, petites étincelles cyan sur lui (dessinées
    // par code) et icône au-dessus ; il prend les dégâts normalement. Fin : immunité immunityDuration (pas d'étourdissement
    // en boucle). Mort : tout est rendu aussitôt
    [RequireComponent(typeof(Health), typeof(SpriteRenderer))]
    public class Stun : MonoBehaviour
    {
        public const string StatusName = "taser";

        [Tooltip("Après l'étourdissement : temps sans nouvel étourdissement possible (secondes)")]
        [SerializeField] private float immunityDuration = 1f;
        [Tooltip("Icône au-dessus du personnage (stun_icon)")]
        [SerializeField] private Sprite icon;

        [Header("Étincelles")]
        [Tooltip("Nouvelles étincelles par seconde (tirage)")]
        [SerializeField] private float sparkRedrawPerSecond = 15f;
        [Tooltip("Nombre d'étincelles à chaque tirage")]
        [SerializeField] private int sparkCount = 4;
        [Tooltip("Zone du corps, en pixels depuis le centre de la case (x, y, largeur, hauteur)")]
        [SerializeField] private RectInt sparkZonePixels = new RectInt(-9, -12, 18, 22);
        [SerializeField] private Color32 sparkColor = new Color32(49, 255, 255, 255);
        [SerializeField] private Color32 sparkCoreColor = new Color32(255, 255, 255, 255);

        private const int TextureSize = 48;   // carré centré sur le personnage, en pixels
        private const float PixelsPerUnit = 32f;

        private Health health;
        private SpriteRenderer spriteRenderer;
        private Animator animator;
        private float savedAnimatorSpeed = 1f;
        private float immuneUntil = float.MinValue;
        private Coroutine routine;

        private SpriteRenderer sparks;
        private Texture2D sparkTexture;
        private Color32[] pixels;

        public bool IsStunned => routine != null;

        private void Awake()
        {
            health = GetComponent<Health>();
            spriteRenderer = GetComponent<SpriteRenderer>();
            animator = GetComponent<Animator>();
        }

        private void OnEnable() => health.Died += OnDied;

        private void OnDisable()
        {
            health.Died -= OnDied;
            Release();
        }

        private void OnDestroy()
        {
            if (sparkTexture != null)
                Destroy(sparkTexture);
        }

        // Refusé : mort, déjà étourdi, encore protégé
        // showSparks faux : pas d'étincelles, pour une attaque qui n'est pas électrique (bandelette de CursedOne)
        public bool TryStun(float duration, bool showSparks = true)
        {
            if (duration <= 0f || health.IsDead || IsStunned || Time.time < immuneUntil)
                return false;
            // En pierre : déjà figé (et l'Animator est déjà gelé par la pétrification, à ne pas mélanger)
            if (TryGetComponent(out Petrification stone) && stone.IsPetrified)
                return false;
            routine = StartCoroutine(StunRoutine(duration, showSparks));
            return true;
        }

        private IEnumerator StunRoutine(float duration, bool showSparks)
        {
            if (animator != null)
            {
                savedAnimatorSpeed = animator.speed;
                animator.speed = 0f;
            }
            StatusEffects.Of(health).Add(StatusName, duration, icon);
            if (showSparks)
            {
                EnsureSparks();
                sparks.enabled = true;
            }

            float nextDraw = 0f;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                if (showSparks && t >= nextDraw)
                {
                    DrawSparks();
                    nextDraw = t + 1f / Mathf.Max(1f, sparkRedrawPerSecond);
                }
                yield return null;
            }
            routine = null;
            Release();
            immuneUntil = Time.time + immunityDuration;
        }

        // Étincelles devant le sprite, à son calque / ordre (suit les changements de niveau)
        private void LateUpdate()
        {
            if (sparks == null || !sparks.enabled)
                return;
            sparks.sortingLayerID = spriteRenderer.sortingLayerID;
            sparks.sortingOrder = spriteRenderer.sortingOrder + 1;
        }

        private void EnsureSparks()
        {
            if (sparks != null)
                return;
            sparkTexture = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            pixels = new Color32[TextureSize * TextureSize];
            var go = new GameObject("StunSparks");
            go.transform.SetParent(transform, false);
            sparks = go.AddComponent<SpriteRenderer>();
            sparks.sprite = Sprite.Create(sparkTexture, new Rect(0, 0, TextureSize, TextureSize), new Vector2(0.5f, 0.5f), PixelsPerUnit);
        }

        // Petits traits d'1 px (bout blanc, reste cyan), horizontaux ou en escalier vertical, au hasard sur le corps
        private void DrawSparks()
        {
            System.Array.Clear(pixels, 0, pixels.Length);
            int half = TextureSize / 2;
            for (int n = 0; n < sparkCount; n++)
            {
                int x = half + Random.Range(sparkZonePixels.xMin, sparkZonePixels.xMax);
                int y = half + Random.Range(sparkZonePixels.yMin, sparkZonePixels.yMax);
                int length = Random.Range(2, 5);
                bool horizontal = Random.value < 0.5f;
                for (int k = 0; k < length; k++)
                {
                    int px = horizontal ? x + k : x + Random.Range(0, 2);
                    int py = horizontal ? y : y - k;
                    if (px < 0 || py < 0 || px >= TextureSize || py >= TextureSize)
                        continue;
                    pixels[py * TextureSize + px] = k == 0 ? sparkCoreColor : sparkColor;
                }
            }
            sparkTexture.SetPixels32(pixels);
            sparkTexture.Apply(false);
        }

        private void Release()
        {
            if (routine != null)
                StopCoroutine(routine);
            routine = null;
            if (sparks != null)
                sparks.enabled = false;
            if (animator != null && animator.speed == 0f)
                animator.speed = savedAnimatorSpeed;
        }

        // Coupé avant la fin (Bio Mech tué pendant que sa pince tient Goku) : icône retirée, même immunité qu'à la fin normale
        public void EndEarly()
        {
            if (!IsStunned)
                return;
            Release();
            StatusEffects.Of(health).Remove(StatusName);
            immuneUntil = Time.time + immunityDuration;
        }

        private void OnDied() => Release();
    }
}

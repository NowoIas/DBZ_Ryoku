using System.Collections;
using DBZ.Combat;
using UnityEngine;

namespace DBZ.Enemies
{
    // Super Buu (2026-12-06) : renvoie les Ki Blast. Un projectile « absorbable » (Projectile.absorbable = Ki Blast normal
    // des persos, touche A) qui le touche ne fait aucun dégât : il se tourne vers le tireur, joue s3 (4 images) et un Ki Blast
    // ennemi repart en sens inverse sur la même ligne. Les autres techniques blessent normalement
    [RequireComponent(typeof(Health))]
    public class KiReflector : MonoBehaviour
    {
        [Header("Tir renvoyé")]
        [Tooltip("Projectile renvoyé (Ki Blast ennemi : touche le joueur)")]
        [SerializeField] private Projectile reflectedPrefab;
        [Tooltip("Dégâts du tir renvoyé")]
        [SerializeField] private float damage = 10f;
        [Tooltip("Distance d'apparition du tir renvoyé depuis le centre de sa case, en cases (≥ 0,72 : naît dans la case voisine)")]
        [SerializeField] private float spawnOffset = 0.75f;

        [Header("Animation (s3)")]
        [Tooltip("Images de s3 par direction regardée (vers le tireur) : haut, bas, gauche, droite")]
        [SerializeField] private Sprite[] framesUp = new Sprite[4];
        [SerializeField] private Sprite[] framesDown = new Sprite[4];
        [SerializeField] private Sprite[] framesLeft = new Sprite[4];
        [SerializeField] private Sprite[] framesRight = new Sprite[4];
        [Tooltip("Attaques spéciales coupées par le renvoi, comme le coup et le Ki Blast (Super Buu : le bras) ; les autres "
            + "(rayon) continuent, renvoi sans s3")]
        [SerializeField] private EnemySpecialAttack[] interruptibleSpecials = new EnemySpecialAttack[0];
        [Tooltip("Images par seconde de s3")]
        [SerializeField] private float framesPerSecond = 6f;

        private static readonly int IdleState = Animator.StringToHash("Idle");

        private Health health;
        private EnemyController controller;
        private SpriteRenderer spriteRenderer;
        private Animator animator;
        private Coroutine playing;
        private bool pausedByMe;
        private bool animatorWasEnabled;
        private Sprite shownFrame;

        private void Awake()
        {
            health = GetComponent<Health>();
            controller = GetComponent<EnemyController>();
            spriteRenderer = GetComponent<SpriteRenderer>();
            animator = GetComponent<Animator>();
        }

        // incoming : sens du Ki Blast reçu ; le tir renvoyé repart en sens inverse, au niveau du tir reçu
        public void Reflect(Vector2 incoming, int level)
        {
            if (health.IsDead)
                return;
            Vector2 back = -incoming;

            if (reflectedPrefab != null)
            {
                Vector3 spawnPos = transform.position + (Vector3)(back * spawnOffset);
                Projectile projectile = Instantiate(reflectedPrefab, spawnPos, Quaternion.identity);
                projectile.Owner = transform;
                projectile.damage = damage;
                projectile.Launch(back, level);
            }

            // Coup, Ki Blast ou attaque spéciale de interruptibleSpecials (bras) en cours : coupé par s3 (option 3, util. 2026-12-06).
            // Autre attaque spéciale (rayon et sa charge) : pas de s3, elle continue ; ni si un autre composant pilote l'image (repas)
            // ou a mis Buu en pause
            // s3 déjà en cours : pas relancé (des Ki Blast rapprochés le figeraient indéfiniment), le tir est renvoyé quand même
            if (!isActiveAndEnabled || playing != null)
                return;
            EnemySpecialAttack special = controller != null ? controller.RunningSpecial : null;
            bool interrupts = special != null && System.Array.IndexOf(interruptibleSpecials, special) >= 0;
            if (!interrupts && ((animator != null && !animator.enabled)
                                || (controller != null && (controller.IsSpecialAttacking || controller.IsPaused))))
                return;
            Sprite[] frames = back.y > 0f ? framesUp : back.y < 0f ? framesDown : back.x < 0f ? framesLeft : framesRight;
            if (frames == null || frames.Length == 0 || framesPerSecond <= 0f)
                return;
            Begin();
            // Coroutine de l'attaque arrêtée par la pause : l'attaque range ses objets (bras) et rend l'Animator
            if (interrupts)
            {
                special.Interrupt();
                if (animator != null)
                    animator.enabled = false;
            }
            playing = StartCoroutine(Play(frames));
        }

        private void Begin()
        {
            // Toujours rendu à la fin (aussi quand le bras l'avait coupé : coupé avec lui)
            animatorWasEnabled = animator != null;
            if (animator != null)
                animator.enabled = false;
            pausedByMe = controller != null && !controller.IsPaused;
            if (pausedByMe)
                controller.IsPaused = true;
        }

        private IEnumerator Play(Sprite[] frames)
        {
            float frameTime = 1f / framesPerSecond;
            for (int i = 0; i < frames.Length; i++)
            {
                shownFrame = frames[i];
                yield return new WaitForSeconds(frameTime);
            }
            End();
        }

        // Image posée après l'Animator (même s'il a été réactivé entre-temps par un autre script, l'image reste la nôtre)
        private void LateUpdate()
        {
            if (playing != null && shownFrame != null)
                spriteRenderer.sprite = shownFrame;
        }

        private void End()
        {
            playing = null;
            shownFrame = null;
            if (pausedByMe && controller != null)
                controller.IsPaused = false;
            pausedByMe = false;
            if (animator != null && animatorWasEnabled && !health.IsDead)
            {
                animator.enabled = true;
                // Repart de l'attente (comme après une stase) : jamais figé sur une image d'attaque
                animator.Play(IdleState, 0, 0f);
            }
        }

        private void OnDisable()
        {
            if (playing != null)
            {
                StopCoroutine(playing);
                End();
            }
        }
    }
}

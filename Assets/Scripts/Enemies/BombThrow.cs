using System.Collections;
using DBZ.Combat;
using DBZ.World;
using UnityEngine;

namespace DBZ.Enemies
{
    // Attaque de TigerBandit (2026-12-16) : lancer de bombe. Ennemi de corps à corps : bombe prête et Goku à 2-4 cases,
    // il se place aligné face à lui (firingRange), joue s1 0 → 3 et lâche la bombe sur l'image 3, vers la case où se
    // trouve Goku (dernière case où elle peut se poser si celle-ci est de l'eau / une montagne / un mur). La bombe vit
    // seule (Bomb) : vol en cloche, rebonds, mèche, explosion
    public class BombThrow : EnemySpecialAttack
    {
        [Header("Images de s1 (0 bombe en main, 1 armé, 2 bras levé, 3 lancer)")]
        [SerializeField] private Sprite[] spritesUp = new Sprite[4];
        [SerializeField] private Sprite[] spritesDown = new Sprite[4];
        [SerializeField] private Sprite[] spritesLeft = new Sprite[4];
        [SerializeField] private Sprite[] spritesRight = new Sprite[4];
        [Tooltip("Durée de chaque image de s1 (s) ; la bombe part au début de la dernière")]
        [SerializeField] private float[] frameDurations = { 0.25f, 0.12f, 0.12f, 0.25f };
        [Tooltip("Main au lâcher : pixels depuis le centre de la case, dans le sens du lancer (+ hauteur)")]
        [SerializeField] private float handForwardPixels = 10f;
        [SerializeField] private float handHeightPixels = 6f;
        [Tooltip("Distance minimale de Goku pour lancer (cases)")]
        [SerializeField] private int minDistance = 2;

        [Header("Bombe")]
        [SerializeField] private Bomb.Settings bomb = new Bomb.Settings();

        private const float PixelsPerUnit = 32f;
        private static readonly int IdleState = Animator.StringToHash("Idle");
        private static readonly int MoveX = Animator.StringToHash("moveX");
        private static readonly int MoveY = Animator.StringToHash("moveY");

        private EnemyController controller;
        private Health health;
        private SpriteRenderer spriteRenderer;
        private Animator animator;
        private bool running;
        private int lastTickFrame;
        private Vector2 direction;

        private void Awake()
        {
            controller = GetComponent<EnemyController>();
            health = GetComponent<Health>();
            spriteRenderer = GetComponent<SpriteRenderer>();
            animator = GetComponent<Animator>();
        }

        // Goku aligné, même niveau, à minDistance-range cases (lancer en cloche : les obstacles ne gênent pas)
        public override bool CanUse(Vector2Int delta, bool sameLevel)
        {
            if (!sameLevel || (delta.x != 0 && delta.y != 0) || delta == Vector2Int.zero)
                return false;
            int distance = Mathf.Abs(delta.x) + Mathf.Abs(delta.y);
            return distance >= minDistance && distance <= range;
        }

        protected override IEnumerator Perform(EnemyController owner)
        {
            direction = owner.Facing;
            Sprite[] sprites = SpritesFor(direction);
            int level = owner.Level;
            running = true;
            Tick();
            animator.enabled = false;

            for (int f = 0; f < frameDurations.Length; f++)
            {
                if (f == frameDurations.Length - 1)
                    Throw(level);
                for (float t = 0f; t < frameDurations[f]; t += Time.deltaTime)
                {
                    if (IsDead()) { Cleanup(false); yield break; }
                    SetSprite(sprites, f);
                    Tick();
                    yield return null;
                }
            }
            Cleanup(true);
        }

        private void Throw(int level)
        {
            Vector3 myCell = transform.position;
            int distance = range;
            if (controller.TryGetPlayerDelta(out Vector2Int delta, out _))
                distance = Mathf.Clamp(Mathf.Abs(delta.x) + Mathf.Abs(delta.y), 1, range);
            // Case d'arrivée : la plus lointaine où elle peut se poser, sans dépasser Goku
            Vector3 target = myCell + (Vector3)direction;
            for (int i = 1; i <= distance; i++)
            {
                Vector3 c = myCell + (Vector3)(direction * i);
                if (!CollisionMap.BlocksLanding(c, level))
                    target = c;
            }
            Vector3 hand = myCell + (Vector3)(direction * (handForwardPixels / PixelsPerUnit)) + new Vector3(0f, handHeightPixels / PixelsPerUnit, 0f);
            var settings = bomb;
            Bomb.Spawn(settings, hand, target, level);
        }

        // Coroutine arrêtée de l'extérieur (ballon, étourdi, mort) : tout est remis en ordre
        private void LateUpdate()
        {
            if (running && lastTickFrame < Time.frameCount - 1)
                Cleanup(!IsDead());
        }

        private void OnDisable()
        {
            if (running)
                Cleanup(false);
        }

        public override void Interrupt()
        {
            if (running)
                Cleanup(!IsDead());
        }

        private void Tick() => lastTickFrame = Time.frameCount;

        private bool IsDead() => health == null || health.IsDead;

        private void Cleanup(bool restoreAnimator)
        {
            running = false;
            if (restoreAnimator && animator != null)
            {
                animator.enabled = true;
                animator.SetFloat(MoveX, direction.x);
                animator.SetFloat(MoveY, direction.y);
                animator.Play(IdleState, 0, 0f);
            }
        }

        private Sprite[] SpritesFor(Vector2 d)
        {
            if (d.y > 0.5f) return spritesUp;
            if (d.y < -0.5f) return spritesDown;
            return d.x < 0f ? spritesLeft : spritesRight;
        }

        private void SetSprite(Sprite[] sprites, int index)
        {
            if (sprites != null && index < sprites.Length && sprites[index] != null)
                spriteRenderer.sprite = sprites[index];
        }
    }
}

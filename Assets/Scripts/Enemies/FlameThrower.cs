using System.Collections;
using DBZ.Combat;
using DBZ.World;
using UnityEngine;

namespace DBZ.Enemies
{
    // Attaque spéciale du Destroyer (2026-12-15) : lance-flammes. s1 image 0 = charge rapide (« ! » au-dessus de la tête),
    // images 1-3 en alternance pendant le tir. L'amas de flammes (FlameBurst, objet indépendant) part du canon ; quand le
    // robot baisse le bras, il s'arrête sur place et s'éteint. Goku sur les cases couvertes (1 à range devant, arrêtées par
    // les murs) : dégâts répétés tant que l'amas est dense, plus une brûlure (dégâts après coup, comme le Burning Blast)
    public class FlameThrower : EnemySpecialAttack
    {
        [Header("Images de s1 (0 charge, 1-3 tir)")]
        [SerializeField] private Sprite[] spritesUp = new Sprite[4];
        [SerializeField] private Sprite[] spritesDown = new Sprite[4];
        [SerializeField] private Sprite[] spritesLeft = new Sprite[4];
        [SerializeField] private Sprite[] spritesRight = new Sprite[4];
        [Tooltip("Images de l'alternance pendant le tir, par seconde")]
        [SerializeField] private float fireFramesPerSecond = 8f;

        [Header("Flammes (p1_0 … p1_4)")]
        [SerializeField] private Sprite[] flameFrames = new Sprite[5];
        [Tooltip("Sortie du canon, en pixels depuis le centre de la case, par direction : haut, bas, gauche, droite")]
        [SerializeField] private Vector2Int[] nozzlePixels =
        {
            new Vector2Int(-16, 44), new Vector2Int(16, -4), new Vector2Int(-30, 13), new Vector2Int(29, 11),
        };
        [Tooltip("Bout de l'amas pendant le tir, en pixels depuis le canon")]
        [SerializeField] private float frontPixels = 44f;
        [Tooltip("Extinction de l'amas après le tir (secondes)")]
        [SerializeField] private float fadeDuration = 0.84f;
        [Tooltip("Tir vers le haut : morceaux de l'amas à moins de N px du canon dessinés derrière le robot (le reste devant lui et Goku)")]
        [SerializeField] private float nearCanonPixels = 12f;

        [Header("Déroulé")]
        [SerializeField] private float chargeDuration = 0.3f;
        [Tooltip("Durée du tir, bras levé (secondes)")]
        [SerializeField] private float holdDuration = 1f;
        [Tooltip("Image au-dessus de la tête pendant la charge (charge_alert ; vide = pas d'annonce)")]
        [SerializeField] private Sprite alertSprite;
        [SerializeField] private Vector2Int alertOffsetPixels = new Vector2Int(0, 58);
        [SerializeField] private int alertBouncePixels = 2;

        [Header("Dégâts")]
        [SerializeField] private float damage = 3f;
        [SerializeField] private float damageInterval = 0.25f;
        [Tooltip("Brûlure de Goku touché : durée (s, 0 = pas de brûlure), dégâts par tic, intervalle")]
        [SerializeField] private float burnDuration = 3f;
        [SerializeField] private float burnDamage = 2f;
        [SerializeField] private float burnInterval = 0.5f;
        [SerializeField] private Sprite burnIcon;
        [SerializeField] private Sprite[] burnIconFrames;

        private const float PixelsPerUnit = 32f;
        private static readonly int IdleState = Animator.StringToHash("Idle");
        private static readonly int MoveX = Animator.StringToHash("moveX");
        private static readonly int MoveY = Animator.StringToHash("moveY");

        private EnemyController controller;
        private Health health;
        private SpriteRenderer spriteRenderer;
        private Animator animator;
        private SpriteRenderer alert;
        private Health playerHealth;

        private bool running;
        private int lastTickFrame;
        private Vector2 direction;

        // Amas en cours (il peut encore brûler après la fin de l'attaque)
        private FlameBurst burst;
        private Vector3 burstCell;
        private Vector2 burstDirection;
        private int burstLevel, burstCells;
        private float nextDamageTime;

        private void Awake()
        {
            controller = GetComponent<EnemyController>();
            health = GetComponent<Health>();
            spriteRenderer = GetComponent<SpriteRenderer>();
            animator = GetComponent<Animator>();
        }

        // Goku aligné, même niveau, à 1-range cases, ligne dégagée
        public override bool CanUse(Vector2Int delta, bool sameLevel)
        {
            if (!sameLevel || (delta.x != 0 && delta.y != 0) || delta == Vector2Int.zero)
                return false;
            return Mathf.Abs(delta.x) + Mathf.Abs(delta.y) <= range && controller.HasClearShot(delta);
        }

        protected override IEnumerator Perform(EnemyController owner)
        {
            direction = owner.Facing;
            int dir = DirIndex(direction);
            Sprite[] sprites = SpritesFor(dir);
            running = true;
            Tick();
            animator.enabled = false;

            // Charge rapide
            ShowAlert();
            for (float t = 0f; t < chargeDuration; t += Time.deltaTime)
            {
                if (IsDead()) { Cleanup(false); yield break; }
                SetSprite(sprites, 0);
                UpdateAlert(t);
                Tick();
                yield return null;
            }
            HideAlert();

            // Tir : l'amas part du canon
            burstCells = ReachCells(owner.Level);
            burstCell = transform.position;
            burstDirection = direction;
            burstLevel = owner.Level;
            nextDamageTime = Time.time;
            Vector2Int nozzle = nozzlePixels[dir];
            float front = burstCells >= range ? frontPixels : Mathf.Min(frontPixels, frontPixels * burstCells / Mathf.Max(1, range));
            // Devant le robot et devant Goku ; vers le haut, les flammes collées au canon restent derrière le robot
            int order = spriteRenderer.sortingOrder + 2;
            int nearCanonOrder = dir == 0 ? spriteRenderer.sortingOrder - 1 : order;
            burst = FlameBurst.Spawn(transform.position + new Vector3(nozzle.x, nozzle.y, 0f) / PixelsPerUnit, direction,
                flameFrames, spriteRenderer.sortingLayerID, order, front, fadeDuration, nearCanonOrder, nearCanonPixels);

            for (float t = 0f; t < holdDuration; t += Time.deltaTime)
            {
                if (IsDead()) { Cleanup(false); yield break; }
                SetSprite(sprites, 1 + Mathf.FloorToInt(t * fireFramesPerSecond) % 3);
                Tick();
                yield return null;
            }

            // Bras baissé : l'amas s'éteint sur place et le robot l'attend sans bouger (2026-12-16, util. : la flamme
            // continuait de s'éteindre pendant qu'il repartait). Sécurité : pas plus que l'extinction + 0,5 s
            burst.Release();
            RestoreAnimator();
            for (float t = 0f; burst != null && t < fadeDuration + 0.5f; t += Time.deltaTime)
            {
                if (IsDead()) { Cleanup(false); yield break; }
                Tick();
                yield return null;
            }
            Cleanup(false);
        }

        private void Update()
        {
            // Dégâts tant que l'amas est dense (pendant le tir et au début de l'extinction)
            if (burst == null || !burst.IsDangerous || Time.time < nextDamageTime || controller == null)
                return;
            for (int i = 1; i <= burstCells; i++)
            {
                if (!controller.IsPlayerAt(burstCell + (Vector3)(burstDirection * i), burstLevel))
                    continue;
                controller.HitPlayer(damage);
                Burn();
                nextDamageTime = Time.time + damageInterval;
                return;
            }
        }

        private void Burn()
        {
            if (burnDuration <= 0f)
                return;
            if (playerHealth == null)
            {
                var player = GameObject.FindWithTag("Player");
                playerHealth = player != null ? player.GetComponent<Health>() : null;
            }
            if (playerHealth != null && !playerHealth.IsDead)
                StatusEffects.Of(playerHealth).AddDamageOverTime(StatusEffects.Burn, burnDuration, burnDamage, burnInterval,
                    burnIcon, burnIconFrames);
        }

        // Cases couvertes devant le robot, arrêtées par les murs
        private int ReachCells(int level)
        {
            Vector3 from = transform.position;
            for (int i = 1; i <= range; i++)
            {
                if (!CollisionMap.CanTechniquePass(from, direction, level))
                    return i - 1;
                from += (Vector3)direction;
            }
            return range;
        }

        private void ShowAlert()
        {
            if (alertSprite == null)
                return;
            if (alert == null)
            {
                var go = new GameObject("FlameAlert");
                go.transform.SetParent(transform, false);
                alert = go.AddComponent<SpriteRenderer>();
                alert.sprite = alertSprite;
            }
            alert.gameObject.SetActive(true);
            alert.sortingLayerID = spriteRenderer.sortingLayerID;
            alert.sortingOrder = spriteRenderer.sortingOrder + 1;
            UpdateAlert(0f);
        }

        private void UpdateAlert(float time)
        {
            if (alert == null || !alert.gameObject.activeSelf)
                return;
            int bounce = time < 0.08f ? alertBouncePixels : 0;
            alert.transform.localPosition = new Vector3(alertOffsetPixels.x, alertOffsetPixels.y + bounce, 0f) / PixelsPerUnit;
        }

        private void HideAlert()
        {
            if (alert != null)
                alert.gameObject.SetActive(false);
        }

        // Coroutine arrêtée de l'extérieur (stase, ballon, étourdi, mort) : tout est remis en ordre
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
            HideAlert();
            // Le bras se baisse : l'amas s'arrête sur place et s'éteint
            if (burst != null)
                burst.Release();
            if (restoreAnimator)
                RestoreAnimator();
        }

        private void RestoreAnimator()
        {
            if (animator != null)
            {
                animator.enabled = true;
                animator.SetFloat(MoveX, direction.x);
                animator.SetFloat(MoveY, direction.y);
                animator.Play(IdleState, 0, 0f);
            }
        }

        private static int DirIndex(Vector2 d)
        {
            if (d.y > 0.5f) return 0;
            if (d.y < -0.5f) return 1;
            return d.x < 0f ? 2 : 3;
        }

        private Sprite[] SpritesFor(int dir) => dir == 0 ? spritesUp : dir == 1 ? spritesDown : dir == 2 ? spritesLeft : spritesRight;

        private void SetSprite(Sprite[] sprites, int index)
        {
            if (sprites != null && index < sprites.Length && sprites[index] != null)
                spriteRenderer.sprite = sprites[index];
        }
    }
}

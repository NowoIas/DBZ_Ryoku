using System.Collections;
using DBZ.Combat;
using DBZ.World;
using UnityEngine;

namespace DBZ.Enemies
{
    // Attaque spéciale de Majin Buu (2026-12-04) : bras qui s'allonge vers Goku. Image 0 de s1 = armé (tremblement), image 1 =
    // bras tendu, dont le début est dessiné dans s1 jusqu'au bord de la case 64×64. La suite est faite par ce script :
    // une tranche d'1 px prise au bord de l'image 1 (raccord exact) étirée sur la longueur voulue, puis le gant de p1
    // (manchette + poing, dessiné vers le bas, tourné / retourné). Même longueur de bras visible dans toutes les directions.
    // Dégâts une fois si Goku est sur une case couverte par le bras ; le bras s'arrête contre un mur
    public class ArmStretch : EnemySpecialAttack
    {
        [Header("Images de s1 (0 armé, 1 bras tendu)")]
        [SerializeField] private Sprite[] spritesUp = new Sprite[2];
        [SerializeField] private Sprite[] spritesDown = new Sprite[2];
        [SerializeField] private Sprite[] spritesLeft = new Sprite[2];
        [SerializeField] private Sprite[] spritesRight = new Sprite[2];

        [Header("Bras")]
        [Tooltip("Gant au bout du bras (p1, dessiné vers le bas, pivot au bord côté bras)")]
        [SerializeField] private Sprite gloveSprite;
        [Tooltip("Tranche du bras prise au bord de l'image 1, en pixels dans l'image (x, y depuis le bas-gauche), par direction : "
            + "haut, bas, gauche, droite")]
        [SerializeField] private RectInt[] edgeSlices =
        {
            new RectInt(33, 63, 5, 1), new RectInt(27, 0, 5, 1), new RectInt(0, 25, 1, 5), new RectInt(63, 25, 1, 5),
        };
        [Tooltip("Longueur du bras dessinée dans l'image 1 (jusqu'au bord de la case), en pixels, par direction : haut, bas, gauche, droite")]
        [SerializeField] private int[] drawnArmPixels = { 24, 28, 11, 11 };
        [Tooltip("Longueur totale du bras visible (sans le gant), en pixels, la même dans toutes les directions")]
        [SerializeField] private int armPixels = 80;
        [Tooltip("Longueur du gant (manchette + poing), en pixels")]
        [SerializeField] private int glovePixels = 16;

        [Header("Déroulé")]
        [Tooltip("Armé avant l'allongement (secondes)")]
        [SerializeField] private float windupDuration = 0.3f;
        [Tooltip("Tremblement pendant l'armé (pixels, 0 = aucun)")]
        [SerializeField] private int shakePixels = 1;
        [SerializeField] private float extendDuration = 0.1f;
        [SerializeField] private float holdDuration = 0.2f;
        [SerializeField] private float retractDuration = 0.15f;
        [SerializeField] private float damage = 15f;

        private static readonly int IdleState = Animator.StringToHash("Idle");
        private static readonly int MoveX = Animator.StringToHash("moveX");
        private static readonly int MoveY = Animator.StringToHash("moveY");
        private static readonly Vector2[] Directions = { Vector2.up, Vector2.down, Vector2.left, Vector2.right };

        private EnemyController controller;
        private Health health;
        private SpriteRenderer spriteRenderer;
        private Animator animator;
        private SpriteRenderer arm, glove;
        private readonly Sprite[] armSlices = new Sprite[4];
        private Vector3 basePosition;
        private Vector2 direction;
        private bool running;
        private bool hasHit;
        private int lastTickFrame;

        private void Awake()
        {
            controller = GetComponent<EnemyController>();
            health = GetComponent<Health>();
            spriteRenderer = GetComponent<SpriteRenderer>();
            animator = GetComponent<Animator>();
            arm = CreatePart("StretchArm");
            glove = CreatePart("StretchGlove");
        }

        private SpriteRenderer CreatePart(string partName)
        {
            var go = new GameObject(partName);
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.enabled = false;
            return sr;
        }

        // Goku aligné, même niveau, ligne dégagée, à portée du poing dans cette direction
        public override bool CanUse(Vector2Int delta, bool sameLevel)
        {
            if (!sameLevel || (delta.x != 0 && delta.y != 0) || delta == Vector2Int.zero)
                return false;
            int distance = Mathf.Abs(delta.x) + Mathf.Abs(delta.y);
            int dir = DirIndex(new Vector2(System.Math.Sign(delta.x), System.Math.Sign(delta.y)));
            return distance <= Mathf.Min(range, ReachCells(dir, FullExtension(dir))) && controller.HasClearShot(delta);
        }

        protected override IEnumerator Perform(EnemyController owner)
        {
            direction = owner.Facing;
            int dir = DirIndex(direction);
            Sprite[] sprites = SpritesFor(dir);
            running = true;
            hasHit = false;
            basePosition = transform.position;
            Tick();
            animator.enabled = false;

            // Armé : léger tremblement sur le côté
            Vector3 side = direction.x != 0f ? Vector3.up : Vector3.right;
            for (float t = 0f; t < windupDuration; t += Time.deltaTime)
            {
                if (IsDead()) { Cleanup(false); yield break; }
                SetSprite(sprites, 0);
                int step = shakePixels > 0 ? (Mathf.FloorToInt(t / 0.05f) % 2 == 0 ? 1 : -1) * shakePixels : 0;
                transform.position = basePosition + side * (step / 32f);
                Tick();
                yield return null;
            }
            transform.position = basePosition;

            // Longueur possible : arrêtée au bord de la dernière case libre (mur, case pleine)
            int maxExtension = Mathf.Min(FullExtension(dir), WallLimitedExtension(dir, owner.Level));
            float total = extendDuration + holdDuration + retractDuration;
            for (float t = 0f; t < total; t += Time.deltaTime)
            {
                if (IsDead()) { Cleanup(false); yield break; }
                float k = t < extendDuration ? t / Mathf.Max(0.0001f, extendDuration)
                    : t < extendDuration + holdDuration ? 1f
                    : 1f - (t - extendDuration - holdDuration) / Mathf.Max(0.0001f, retractDuration);
                int extension = Mathf.RoundToInt(maxExtension * Mathf.Clamp01(k));
                SetSprite(sprites, 1);
                ShowArm(dir, extension);
                if (!hasHit && t < extendDuration + holdDuration)
                    TryHit(owner, dir, extension);
                Tick();
                yield return null;
            }
            Cleanup(true);
        }

        // Longueur ajoutée hors de l'image pour atteindre la longueur de bras voulue
        private int FullExtension(int dir) => Mathf.Max(0, armPixels - drawnArmPixels[dir]);

        // Distance du centre de la case de Buu au bord de l'image, dans le sens du bras (px)
        private float EdgeDistance(int dir)
        {
            RectInt s = edgeSlices[dir];
            Vector2 pivot = Pivot(dir);
            switch (dir)
            {
                case 0: return s.yMax - pivot.y;
                case 1: return pivot.y - s.yMin;
                case 2: return pivot.x - s.xMin;
                default: return s.xMax - pivot.x;
            }
        }

        // Dernière case atteinte par le poing pour une longueur ajoutée donnée (cases à 32 px, bord de la 1re à 16 px)
        private int ReachCells(int dir, int extension)
        {
            float tip = EdgeDistance(dir) + extension + glovePixels;
            return Mathf.FloorToInt((tip + 16f) / 32f);
        }

        private int WallLimitedExtension(int dir, int level)
        {
            Vector2 d = Directions[dir];
            int full = FullExtension(dir);
            int cells = ReachCells(dir, full);
            Vector3 from = basePosition;
            for (int i = 1; i <= cells; i++)
            {
                if (!CollisionMap.CanTechniquePass(from, d, level))
                {
                    // Poing arrêté au bord de la dernière case libre
                    float tipMax = 32f * (i - 1) + 16f;
                    return Mathf.Clamp(Mathf.FloorToInt(tipMax - glovePixels - EdgeDistance(dir)), 0, full);
                }
                from += (Vector3)d;
            }
            return full;
        }

        private void TryHit(EnemyController owner, int dir, int extension)
        {
            int cells = ReachCells(dir, extension);
            Vector2 d = Directions[dir];
            for (int i = 1; i <= cells; i++)
            {
                if (owner.IsPlayerAt(basePosition + (Vector3)(d * i), owner.Level))
                {
                    owner.HitPlayer(damage);
                    hasHit = true;
                    return;
                }
            }
        }

        private void ShowArm(int dir, int extension)
        {
            Sprite body = SpritesFor(dir)[1];
            Vector2 d = Directions[dir];
            RectInt s = edgeSlices[dir];
            Vector2 pivot = Pivot(dir);
            // Centre de la tranche (perpendiculaire au bras) par rapport au centre de la case, en px
            Vector2 sliceCenter = new Vector2(s.x + s.width * 0.5f, s.y + s.height * 0.5f) - pivot;
            Vector2 edge = d.x != 0f ? new Vector2(d.x * EdgeDistance(dir), sliceCenter.y) : new Vector2(sliceCenter.x, d.y * EdgeDistance(dir));

            int order = spriteRenderer.sortingOrder + 1;
            arm.sortingLayerID = glove.sortingLayerID = spriteRenderer.sortingLayerID;
            arm.sortingOrder = glove.sortingOrder = order;
            arm.color = glove.color = spriteRenderer.color;

            arm.enabled = extension > 0;
            if (extension > 0)
            {
                arm.sprite = ArmSlice(dir, body);
                arm.transform.localPosition = edge / 32f;
                arm.transform.localScale = d.x != 0f ? new Vector3(extension, 1f, 1f) : new Vector3(1f, extension, 1f);
            }

            glove.enabled = gloveSprite != null;
            if (glove.enabled)
            {
                glove.sprite = gloveSprite;
                glove.transform.localPosition = (edge + d * extension) / 32f;
                // Gant dessiné vers le bas : bas tel quel, haut retourné, côtés tournés d'un quart de tour
                glove.flipY = dir == 0;
                glove.transform.localRotation = Quaternion.Euler(0f, 0f, dir == 3 ? 90f : dir == 2 ? -90f : 0f);
            }
        }

        private Sprite ArmSlice(int dir, Sprite body)
        {
            if (armSlices[dir] != null)
                return armSlices[dir];
            RectInt s = edgeSlices[dir];
            var rect = new Rect(body.rect.x + s.x, body.rect.y + s.y, s.width, s.height);
            // Pivot du côté de Buu : la tranche s'étire vers l'extérieur
            Vector2 pivot = dir == 0 ? new Vector2(0.5f, 0f) : dir == 1 ? new Vector2(0.5f, 1f) : dir == 2 ? new Vector2(1f, 0.5f) : new Vector2(0f, 0.5f);
            armSlices[dir] = Sprite.Create(body.texture, rect, pivot, body.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            armSlices[dir].name = "majinbuu_arm_" + dir;
            return armSlices[dir];
        }

        private Vector2 Pivot(int dir) => SpritesFor(dir)[1].pivot;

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

        // Coupé par le renvoi d'un Ki Blast (Super Buu) : bras rentré tout de suite, Animator rendu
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
            transform.position = basePosition;
            if (arm != null) arm.enabled = false;
            if (glove != null) glove.enabled = false;
            if (restoreAnimator && animator != null)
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

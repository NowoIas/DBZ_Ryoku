using System.Collections;
using DBZ.Combat;
using DBZ.World;
using UnityEngine;

namespace DBZ.Enemies
{
    // Attaque de Ladybug (2026-12-16, maquette validée) : taser. s1 image 0 = charge, images 1-3 en alternance pendant le
    // tir (comme le Destroyer). Un dard part du nez, relié par un fil électrique en zigzag d'1 px qui crépite (dessiné par
    // code chaque image), file jusqu'à range cases (arrêté par les murs). Goku sur une case traversée : le dard se plante
    // sur lui (dégâts + étourdissement, composant Stun du Player), reste planté puis le fil se rétracte. Raté : il va au
    // bout, puis se rétracte
    public class TaserShot : EnemySpecialAttack
    {
        [Header("Images de s1 (0 charge, 1-3 tir)")]
        [SerializeField] private Sprite[] spritesUp = new Sprite[4];
        [SerializeField] private Sprite[] spritesDown = new Sprite[4];
        [SerializeField] private Sprite[] spritesLeft = new Sprite[4];
        [SerializeField] private Sprite[] spritesRight = new Sprite[4];
        [Tooltip("Images de l'alternance pendant le tir, par seconde")]
        [SerializeField] private float fireFramesPerSecond = 8f;

        [Header("Dard et fil")]
        [Tooltip("Départ du fil (nez), en pixels depuis le centre de la case, par direction : haut, bas, gauche, droite")]
        [SerializeField] private Vector2Int[] nozzlePixels =
        {
            new Vector2Int(-1, 15), new Vector2Int(-1, 5), new Vector2Int(-6, 7), new Vector2Int(6, 7),
        };
        [Tooltip("Le dard s'arrête à tant de pixels avant le centre de la case de Goku (il se plante sur son corps)")]
        [SerializeField] private int bodyStopPixels = 8;
        [Tooltip("Vitesse du dard, en cases par seconde")]
        [SerializeField] private float cellsPerSecond = 15f;
        [Tooltip("Temps où le dard reste planté dans Goku (secondes)")]
        [SerializeField] private float hitHoldDuration = 0.2f;
        [Tooltip("Temps au bout de la course quand le tir est raté (secondes)")]
        [SerializeField] private float missHoldDuration = 0.05f;
        [Tooltip("Retour du fil (secondes)")]
        [SerializeField] private float retractDuration = 0.15f;
        [SerializeField] private Color32 wireColor = new Color32(49, 255, 255, 255);
        [SerializeField] private Color32 wireSparkColor = new Color32(255, 255, 255, 255);
        [SerializeField] private Color32 dartDarkColor = new Color32(0, 165, 165, 255);
        [Tooltip("Part des pixels du fil en blanc (crépitement)")]
        [SerializeField] private float wireSparkShare = 0.35f;

        [Header("Déroulé")]
        [SerializeField] private float chargeDuration = 0.3f;

        [Header("Effet sur Goku")]
        [SerializeField] private float damage = 4f;
        [Tooltip("Étourdissement de Goku (secondes)")]
        [SerializeField] private float stunDuration = 0.6f;

        private const float PixelsPerUnit = 32f;
        private const int TextureHeight = 7;   // axe du fil sur la rangée 3
        private const int AxisRow = 3;
        private static readonly int IdleState = Animator.StringToHash("Idle");
        private static readonly int MoveX = Animator.StringToHash("moveX");
        private static readonly int MoveY = Animator.StringToHash("moveY");

        private EnemyController controller;
        private Health health;
        private SpriteRenderer spriteRenderer;
        private Animator animator;
        private Stun playerStun;

        private SpriteRenderer wire;
        private Texture2D wireTexture;
        private Color32[] pixels;
        private int textureWidth;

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

        private void OnDestroy()
        {
            if (wireTexture != null)
                Destroy(wireTexture);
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
            int level = owner.Level;
            running = true;
            Tick();
            animator.enabled = false;

            // Charge
            for (float t = 0f; t < chargeDuration; t += Time.deltaTime)
            {
                if (IsDead()) { Cleanup(false); yield break; }
                SetSprite(sprites, 0);
                Tick();
                yield return null;
            }

            // Tir : le dard file case par case ; Goku touché sur la première case traversée où il se trouve
            int cells = ReachCells(level);
            Vector2Int nozzle = nozzlePixels[dir];
            int along = Mathf.RoundToInt(Vector2.Dot(nozzle, direction));
            float maxDistance = Mathf.Max(2f, cells * 32 - along);
            ShowWire(dir, nozzle);
            float fireStart = Time.time;
            float distance = 0f;
            float speed = cellsPerSecond * 32f;
            int checkedCells = 0;
            bool hit = false;
            while (!hit && distance < maxDistance)
            {
                if (IsDead()) { Cleanup(false); yield break; }
                distance = Mathf.Min(maxDistance, distance + speed * Time.deltaTime);
                // Cases dont le dard a atteint le point d'arrêt sur le corps : Goku y est ?
                while (checkedCells < cells && distance >= (checkedCells + 1) * 32 - bodyStopPixels - along)
                {
                    checkedCells++;
                    if (controller.IsPlayerAt(transform.position + (Vector3)(direction * checkedCells), level))
                    {
                        distance = checkedCells * 32 - bodyStopPixels - along;
                        hit = true;
                        OnHit();
                        break;
                    }
                }
                Animate(sprites, fireStart, distance);
                yield return null;
            }

            // Planté (ou bout de course), puis retour
            float hold = hit ? hitHoldDuration : missHoldDuration;
            for (float t = 0f; t < hold; t += Time.deltaTime)
            {
                if (IsDead()) { Cleanup(false); yield break; }
                Animate(sprites, fireStart, distance);
                yield return null;
            }
            float from = distance;
            for (float t = 0f; t < retractDuration; t += Time.deltaTime)
            {
                if (IsDead()) { Cleanup(false); yield break; }
                Animate(sprites, fireStart, from * (1f - t / retractDuration));
                yield return null;
            }
            Cleanup(true);
        }

        private void OnHit()
        {
            controller.HitPlayer(damage);
            if (playerStun == null)
            {
                var player = GameObject.FindWithTag("Player");
                playerStun = player != null ? player.GetComponent<Stun>() : null;
            }
            if (playerStun != null)
                playerStun.TryStun(stunDuration);
        }

        private void Animate(Sprite[] sprites, float fireStart, float distance)
        {
            SetSprite(sprites, 1 + Mathf.FloorToInt((Time.time - fireStart) * fireFramesPerSecond) % 3);
            DrawWire(Mathf.RoundToInt(distance));
            Tick();
        }

        // Cases couvertes devant l'ennemi, arrêtées par les murs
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

        // Fil dessiné vers la droite dans une texture, tourné selon le tir autour du nez
        private void ShowWire(int dir, Vector2Int nozzle)
        {
            if (wire == null)
            {
                textureWidth = range * 32 + 4;
                wireTexture = new Texture2D(textureWidth, TextureHeight, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
                pixels = new Color32[textureWidth * TextureHeight];
                var go = new GameObject("TaserWire");
                go.transform.SetParent(transform, false);
                wire = go.AddComponent<SpriteRenderer>();
                wire.sprite = Sprite.Create(wireTexture, new Rect(0, 0, textureWidth, TextureHeight),
                    new Vector2(0f, (float)AxisRow / TextureHeight), PixelsPerUnit);
            }
            wire.transform.localPosition = new Vector3(nozzle.x, nozzle.y, 0f) / PixelsPerUnit;
            float angle = dir == 0 ? 90f : dir == 1 ? -90f : dir == 2 ? 180f : 0f;
            wire.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
            wire.sortingLayerID = spriteRenderer.sortingLayerID;
            wire.sortingOrder = spriteRenderer.sortingOrder + 2;   // devant l'ennemi et devant Goku
            DrawWire(0);
            wire.enabled = true;
        }

        // Zigzag d'1 px (écart -1 / 0 / +1 tiré toutes les 3 colonnes, droit aux deux bouts), pixels blancs au hasard ;
        // dard au bout : pointe blanche, pinces cyan, contour sombre
        private void DrawWire(int length)
        {
            if (wire == null)
                return;
            System.Array.Clear(pixels, 0, pixels.Length);
            length = Mathf.Clamp(length, 0, textureWidth - 2);
            int offset = 0;
            for (int x = 0; x < length; x++)
            {
                if (x % 3 == 0)
                    offset = x > 2 && x < length - 2 ? Random.Range(-1, 2) : 0;
                Put(x, AxisRow + offset, Random.value < wireSparkShare ? wireSparkColor : wireColor);
            }
            if (length > 2)
            {
                int tip = length;
                Put(tip, AxisRow, wireSparkColor);
                Put(tip - 1, AxisRow, wireColor);
                Put(tip - 2, AxisRow, dartDarkColor);
                Put(tip - 3, AxisRow, dartDarkColor);
                Put(tip - 1, AxisRow - 1, wireColor);
                Put(tip - 1, AxisRow + 1, wireColor);
                Put(tip, AxisRow - 2, dartDarkColor);
                Put(tip, AxisRow + 2, dartDarkColor);
                Put(tip + 1, AxisRow - 1, wireSparkColor);
                Put(tip + 1, AxisRow + 1, wireSparkColor);
            }
            wireTexture.SetPixels32(pixels);
            wireTexture.Apply(false);
        }

        private void Put(int x, int y, Color32 color)
        {
            if (x >= 0 && y >= 0 && x < textureWidth && y < TextureHeight)
                pixels[y * textureWidth + x] = color;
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
            if (wire != null)
                wire.enabled = false;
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

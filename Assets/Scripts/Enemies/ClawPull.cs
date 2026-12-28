using System.Collections;
using System.Collections.Generic;
using DBZ.Combat;
using DBZ.World;
using UnityEngine;

namespace DBZ.Enemies
{
    // Attaque du Bio Mech (2026-12-28) : pince lancée tout droit au bout d'une chaîne. Goku touché : dégâts, la pince se
    // referme sur lui (moitié haute derrière lui, moitié basse devant), il est figé (Stun) et tiré case par case
    // (PlayerController.StartPull) jusqu'à la case devant l'ennemi, qui enchaîne avec son coup. Raté : elle revient seule
    public class ClawPull : EnemySpecialAttack
    {
        [Header("Images du lancer (0 bras levé, 1 bras tendu)")]
        [SerializeField] private Sprite[] spritesUp = new Sprite[2];
        [SerializeField] private Sprite[] spritesDown = new Sprite[2];
        [SerializeField] private Sprite[] spritesLeft = new Sprite[2];
        [SerializeField] private Sprite[] spritesRight = new Sprite[2];

        [Header("Images de la pince (0 ouverte, 1 moitié haute, 2 moitié basse, 3 maillon)")]
        [SerializeField] private Sprite[] clawUp = new Sprite[4];
        [SerializeField] private Sprite[] clawDown = new Sprite[4];
        [SerializeField] private Sprite[] clawLeft = new Sprite[4];
        [SerializeField] private Sprite[] clawRight = new Sprite[4];

        [Header("Calage, en pixels")]
        [Tooltip("Main qui tient la chaîne, depuis le centre de la case, par direction : haut, bas, gauche, droite")]
        [SerializeField] private Vector2Int[] handPixels =
        {
            new Vector2Int(-12, 46), new Vector2Int(7, -14), new Vector2Int(-30, 17), new Vector2Int(30, 17),
        };
        [Tooltip("Distance sur laquelle la pince passe de la main à la ligne de Goku")]
        [SerializeField] private float alignPixels = 40f;
        [Tooltip("Du centre de la pince à l'attache de la chaîne : ouverte, fermée")]
        [SerializeField] private Vector2 attachPixels = new Vector2(6f, 12f);
        [Tooltip("Écart entre deux maillons")]
        [SerializeField] private float linkPixels = 8f;
        [Tooltip("La pince attrape Goku à cette distance avant le centre de sa case")]
        [SerializeField] private float grabPixels = 8f;

        [Header("Déroulé")]
        [SerializeField] private float raiseDuration = 0.3f;
        [Tooltip("Vitesse de la pince lancée, en cases par seconde")]
        [SerializeField] private float throwSpeed = 10f;
        [Tooltip("Vitesse à laquelle Goku est tiré, en cases par seconde")]
        [SerializeField] private float pullSpeed = 8f;
        [Tooltip("Vitesse de retour de la pince vide, en cases par seconde")]
        [SerializeField] private float returnSpeed = 16f;

        [Header("Effet sur Goku")]
        [SerializeField] private float damage = 4f;
        [Tooltip("Goku reste figé ce temps après son arrivée devant l'ennemi (secondes)")]
        [SerializeField] private float releaseDelay = 0.3f;

        private const float PixelsPerUnit = 32f;
        private static readonly int IdleState = Animator.StringToHash("Idle");
        private static readonly int MoveX = Animator.StringToHash("moveX");
        private static readonly int MoveY = Animator.StringToHash("moveY");

        private EnemyController controller;
        private Health health;
        private SpriteRenderer spriteRenderer;
        private Animator animator;

        private PlayerController player;
        private Health playerHealth;
        private Stun playerStun;
        private SpriteRenderer playerRenderer;

        // Pince ouverte ou moitié basse (devant), moitié haute (derrière), maillons
        private SpriteRenderer front;
        private SpriteRenderer back;
        private readonly List<SpriteRenderer> links = new List<SpriteRenderer>();

        private bool running;
        private bool holdsPlayer;
        private bool pulledPlayer;
        private bool animatorWaits;
        private int lastTickFrame;
        private Vector2 direction;
        private int dir;

        public override bool ChainsIntoMelee => pulledPlayer;

        private void Awake()
        {
            controller = GetComponent<EnemyController>();
            health = GetComponent<Health>();
            spriteRenderer = GetComponent<SpriteRenderer>();
            animator = GetComponent<Animator>();
        }

        // Goku aligné, même niveau, à 2 cases ou plus (au contact : coup normal), ligne dégagée
        public override bool CanUse(Vector2Int delta, bool sameLevel)
        {
            if (!sameLevel || (delta.x != 0 && delta.y != 0))
                return false;
            int distance = Mathf.Abs(delta.x) + Mathf.Abs(delta.y);
            return distance >= 2 && distance <= range && controller.HasClearShot(delta);
        }

        protected override IEnumerator Perform(EnemyController owner)
        {
            direction = owner.Facing;
            dir = direction.y > 0.5f ? 0 : direction.y < -0.5f ? 1 : direction.x < 0f ? 2 : 3;
            Sprite[] sprites = dir == 0 ? spritesUp : dir == 1 ? spritesDown : dir == 2 ? spritesLeft : spritesRight;
            int level = owner.Level;
            FindPlayer();
            pulledPlayer = false;
            running = true;
            Tick();
            animator.enabled = false;

            for (float t = 0f; t < raiseDuration; t += Time.deltaTime)
            {
                if (health.IsDead) { Cleanup(false); yield break; }
                SetSprite(sprites, 0);
                Tick();
                yield return null;
            }

            // Lancer : Goku est attrapé sur la première case traversée où on le voit
            SetSprite(sprites, 1);
            float start = Vector2.Dot(handPixels[dir], direction);
            float end = Mathf.Max(start, ReachCells(level) * PixelsPerUnit);
            float along = start;
            int checkedCells = 0;
            bool hit = false;
            while (!hit && along < end)
            {
                if (health.IsDead) { Cleanup(false); yield break; }
                along = Mathf.Min(end, along + throwSpeed * PixelsPerUnit * Time.deltaTime);
                while (!hit && along >= (checkedCells + 1) * PixelsPerUnit - grabPixels)
                {
                    checkedCells++;
                    hit = IsPlayerSeenAt(CellAhead(checkedCells), level);
                }
                DrawOpen(along);
                Tick();
                yield return null;
            }

            if (hit)
            {
                Grab(checkedCells);
                // Figé et tiré : la pince suit Goku jusqu'à son arrivée
                while (holdsPlayer && player != null && player.IsPulled)
                {
                    if (health.IsDead) { Cleanup(false); yield break; }
                    DrawClosed();
                    Tick();
                    yield return null;
                }
                if (pulledPlayer)
                {
                    // Arrivé : il reste figé releaseDelay, sans attendre ici (le coup part tout de suite)
                    holdsPlayer = false;
                    Cleanup(!health.IsDead);
                    yield break;
                }
            }

            while (along > start)
            {
                if (health.IsDead) { Cleanup(false); yield break; }
                along -= returnSpeed * PixelsPerUnit * Time.deltaTime;
                DrawOpen(Mathf.Max(start, along));
                Tick();
                yield return null;
            }
            Cleanup(true);
        }

        // Dégâts, puis traction si Goku peut être figé (pas K.O., intouchable, en pierre, en bonbon ni protégé)
        private void Grab(int cells)
        {
            bool blocked = playerHealth.IsInvulnerable;
            controller.HitPlayer(damage);
            if (blocked || playerHealth.IsDead || playerStun == null || player.IsCandy)
                return;
            float pullTime = (cells - 1) / Mathf.Max(0.1f, pullSpeed);
            if (!playerStun.TryStun(pullTime + releaseDelay, false))
                return;
            if (!player.StartPull(CellAhead(cells), -direction, cells - 1, pullSpeed))
            {
                playerStun.EndEarly();
                return;
            }
            holdsPlayer = true;
            pulledPlayer = true;
        }

        private void FindPlayer()
        {
            if (player != null)
                return;
            var playerObject = GameObject.FindWithTag("Player");
            if (playerObject == null)
                return;
            player = playerObject.GetComponent<PlayerController>();
            playerHealth = playerObject.GetComponent<Health>();
            playerStun = playerObject.GetComponent<Stun>();
            playerRenderer = playerObject.GetComponent<SpriteRenderer>();
        }

        private Vector3 CellAhead(int cells) => transform.position + (Vector3)(direction * cells);

        // Case où l'image de Goku se trouve surtout (et non celle qu'il vise) : la pince le prend là où on le voit
        private bool IsPlayerSeenAt(Vector3 cell, int level)
        {
            if (player == null || player.Level != level)
                return false;
            Vector3 pos = player.transform.position;
            return Mathf.FloorToInt(pos.x) == Mathf.FloorToInt(cell.x) && Mathf.FloorToInt(pos.y) == Mathf.FloorToInt(cell.y);
        }

        // Cases couvertes devant l'ennemi, arrêtées par les murs, les objets et les autres ennemis
        private int ReachCells(int level)
        {
            Vector3 from = transform.position;
            for (int i = 1; i <= range; i++)
            {
                if (!CollisionMap.CanTechniquePass(from, direction, level))
                    return i - 1;
                from += (Vector3)direction;
                if (!controller.IsCellFree(from, level))
                    return i - 1;
            }
            return range;
        }

        // --- Affichage ---

        private Sprite[] ClawSprites => dir == 0 ? clawUp : dir == 1 ? clawDown : dir == 2 ? clawLeft : clawRight;

        // Pince ouverte à along pixels devant le centre de la case : part de la main, rejoint la ligne de Goku
        private void DrawOpen(float along)
        {
            Vector2 hand = handPixels[dir];
            float start = Vector2.Dot(hand, direction);
            Vector2 side = hand - direction * start;
            Vector2 offset = direction * along + side * (1f - Mathf.Clamp01((along - start) / Mathf.Max(1f, alignPixels)));
            Vector2 center = (Vector2)transform.position + offset / PixelsPerUnit;
            EnsureRenderers();
            Show(front, ClawSprites[0], center, spriteRenderer.sortingOrder + 1);
            back.enabled = false;
            DrawChain(center, attachPixels.x);
        }

        private void DrawClosed()
        {
            Vector2 center = player.transform.position;
            EnsureRenderers();
            Show(back, ClawSprites[1], center, playerRenderer.sortingOrder - 1);
            Show(front, ClawSprites[2], center, playerRenderer.sortingOrder + 1);
            DrawChain(center, attachPixels.y);
        }

        // Maillons de la pince vers la main ; derrière l'ennemi, pour que le dernier rentre sous sa main
        private void DrawChain(Vector2 clawCenter, float attach)
        {
            Vector2 hand = (Vector2)transform.position + (Vector2)handPixels[dir] / PixelsPerUnit;
            Vector2 from = clawCenter - direction * (attach / PixelsPerUnit);
            float length = Vector2.Dot(from - hand, direction) * PixelsPerUnit;
            int count = length > 0f ? Mathf.CeilToInt(length / linkPixels) : 0;
            for (int i = 0; i < Mathf.Max(count, links.Count); i++)
            {
                if (i >= links.Count)
                    links.Add(NewRenderer("ClawLink"));
                if (i >= count)
                {
                    links[i].enabled = false;
                    continue;
                }
                float back = (i + 0.5f) * linkPixels;
                Vector2 point = Vector2.Lerp(from, hand, Mathf.Clamp01(back / length));
                Show(links[i], ClawSprites[3], point, spriteRenderer.sortingOrder - 1);
            }
        }

        private void EnsureRenderers()
        {
            if (front != null)
                return;
            front = NewRenderer("ClawFront");
            back = NewRenderer("ClawBack");
        }

        private SpriteRenderer NewRenderer(string objectName)
        {
            var go = new GameObject(objectName);
            go.transform.SetParent(transform, false);
            return go.AddComponent<SpriteRenderer>();
        }

        private void Show(SpriteRenderer target, Sprite sprite, Vector2 center, int order)
        {
            target.sprite = sprite;
            target.transform.position = new Vector3(Mathf.Round(center.x * PixelsPerUnit) / PixelsPerUnit,
                Mathf.Round(center.y * PixelsPerUnit) / PixelsPerUnit, transform.position.z);
            target.sortingLayerID = spriteRenderer.sortingLayerID;
            target.sortingOrder = order;
            target.enabled = true;
        }

        // --- Fin et interruptions ---

        // Coroutine arrêtée de l'extérieur (ballon, étourdi, mort) : tout est remis en ordre
        private void LateUpdate()
        {
            if (running && lastTickFrame < Time.frameCount - 1)
                Cleanup(!health.IsDead);
            // Fin du ballon : StatusEffects remet l'Animator comme il l'a trouvé (coupé par cette attaque) → rallumé ici
            if (animatorWaits && !StatusEffects.IsLockedOn(gameObject))
            {
                animatorWaits = false;
                if (!health.IsDead)
                    RestoreAnimator();
            }
        }

        private void OnDisable()
        {
            if (running)
                Cleanup(false);
        }

        public override void Interrupt()
        {
            if (running)
                Cleanup(!health.IsDead);
        }

        private void Tick() => lastTickFrame = Time.frameCount;

        private void Cleanup(bool restoreAnimator)
        {
            running = false;
            // Coupé pendant la traction : Goku finit son pas et redevient libre
            if (holdsPlayer)
            {
                holdsPlayer = false;
                if (player != null)
                    player.StopPull();
                if (playerStun != null)
                    playerStun.EndEarly();
            }
            if (front != null)
                front.enabled = false;
            if (back != null)
                back.enabled = false;
            foreach (var link in links)
                if (link != null)
                    link.enabled = false;
            if (!restoreAnimator)
                return;
            if (StatusEffects.IsLockedOn(gameObject))
                animatorWaits = true;
            else
                RestoreAnimator();
        }

        private void RestoreAnimator()
        {
            animator.enabled = true;
            animator.SetFloat(MoveX, direction.x);
            animator.SetFloat(MoveY, direction.y);
            animator.Play(IdleState, 0, 0f);
        }

        private void SetSprite(Sprite[] sprites, int index)
        {
            if (index < sprites.Length && sprites[index] != null)
                spriteRenderer.sprite = sprites[index];
        }
    }
}

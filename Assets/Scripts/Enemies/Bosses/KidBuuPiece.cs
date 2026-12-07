using System.Collections;
using System.Collections.Generic;
using DBZ.Combat;
using DBZ.World;
using UnityEngine;

namespace DBZ.Enemies
{
    // Morceau de gelée perdu par Kid Buu (KidBuuRegen) : saute en cloche sur une case proche, tremble un instant,
    // puis rampe case par case vers Kid Buu. Collé à lui (sans mur entre eux) : il se fond dedans et le soigne.
    // Kid Buu à terre : il rampe vers la case de sa mort ; y arriver peut le reformer.
    // 1 PV : n'importe quelle attaque du joueur le fait éclater. Les tirs de Kid Buu passent au travers (IOwnedPart)
    [RequireComponent(typeof(SpriteRenderer), typeof(Health))]
    public class KidBuuPiece : MonoBehaviour, IOwnedPart
    {
        [Header("Images (planche kidbuu_morceau)")]
        [SerializeField] private Sprite[] bigCrawl = new Sprite[0];
        [SerializeField] private Sprite[] bigIdle = new Sprite[0];
        [SerializeField] private Sprite[] bigBurst = new Sprite[0];
        [SerializeField] private Sprite[] bigSlime = new Sprite[0];
        [SerializeField] private Sprite[] smallCrawl = new Sprite[0];
        [SerializeField] private Sprite[] smallIdle = new Sprite[0];
        [SerializeField] private Sprite[] smallBurst = new Sprite[0];
        [SerializeField] private Sprite[] smallSlime = new Sprite[0];
        [Tooltip("Vitesse des images de gelée (ramper, trembler), en images par seconde")]
        [SerializeField] private float framesPerSecond = 10f;
        [Tooltip("Temps où le morceau reste affiché (clignotement rouge du coup) avant d'éclater")]
        [SerializeField] private float hitPauseBeforeBurst = 0.1f;
        [Tooltip("Vitesse de l'éclatement, en images par seconde")]
        [SerializeField] private float burstFramesPerSecond = 15f;
        [Tooltip("Durée de la trace de bave laissée sur chaque case quittée (s ; 0 = pas de trace)")]
        [SerializeField] private float slimeDuration = 1.4f;

        [Header("Saut à la sortie")]
        [SerializeField] private float flightDuration = 0.35f;
        [SerializeField] private float arcHeightPixels = 18f;

        [Header("Déplacement")]
        [Tooltip("Temps passé à trembler à l'atterrissage avant de ramper (fenêtre du joueur)")]
        [SerializeField] private float waitDuration = 0.6f;
        [Tooltip("Vitesse en rampant, en cases par seconde")]
        [SerializeField] private float cellsPerSecond = 2.2f;
        [Tooltip("Temps pour se fondre dans Kid Buu quand il le touche")]
        [SerializeField] private float mergeDuration = 0.15f;
        [Tooltip("Pause avant de réessayer quand la case suivante est occupée")]
        [SerializeField] private float blockedRetryDelay = 0.2f;
        [SerializeField] private int searchRadius = 15;
        [SerializeField] private int maxSearchNodes = 800;
        [Tooltip("Objets qui bloquent le passage (ennemis, cibles, autres morceaux, Goku)")]
        [SerializeField] private LayerMask blockingLayers;
        [SerializeField] private float collisionCheckRadius = 0.3f;

        [Tooltip("Collider enfant (layer SolidObjects) : suit le dessin du morceau (un coup porté sur ce qu'on voit le touche), "
            + "bloque le passage ; à mi-pas il couvre les deux cases")]
        [SerializeField] private Transform cellCollider;

        private const float PixelsPerUnit = 32f;
        // Cases prises par un morceau (posé ou en route) : deux morceaux ne visent jamais la même
        private static readonly HashSet<Vector3Int> reserved = new HashSet<Vector3Int>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => reserved.Clear();

        public static bool IsReserved(Vector2Int cell, int level) => reserved.Contains(new Vector3Int(cell.x, cell.y, level));

        public Transform PartOwner => owner != null ? owner.transform : null;
        public bool IsGone { get; private set; }

        private KidBuuRegen owner;
        private SpriteRenderer spriteRenderer;
        private Health health;
        private HeightLevel height;
        private Collider2D[] colliders;
        private Sprite[] crawl, idle, burst, slime;
        private int level;
        private Vector2Int cell;
        private bool hasCell;
        private float frameClock;
        private readonly List<Vector2> path = new List<Vector2>();
        private readonly List<Vector2Int> avoid = new List<Vector2Int>();

        private void Awake()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
            health = GetComponent<Health>();
            height = GetComponent<HeightLevel>();
            colliders = GetComponentsInChildren<Collider2D>();
        }

        private void OnEnable() => health.Died += OnDied;
        private void OnDisable() => health.Died -= OnDied;

        private void OnDestroy() => ReleaseCell();

        // Lancé par Kid Buu : part de from (son centre) et retombe sur landCell
        public void Launch(KidBuuRegen regen, Vector3 from, Vector2Int landCell, int heightLevel, bool big)
        {
            owner = regen;
            level = heightLevel;
            if (height != null)
                height.Level = level;
            crawl = big ? bigCrawl : smallCrawl;
            idle = big ? bigIdle : smallIdle;
            burst = big ? bigBurst : smallBurst;
            slime = big ? bigSlime : smallSlime;
            TakeCell(landCell);
            SetColliders(false);
            StartCoroutine(Life(from));
        }

        private IEnumerator Life(Vector3 from)
        {
            // Saut en cloche, au-dessus des personnages
            int groundOrder = level * LevelMap.SortingOrdersPerLevel;
            spriteRenderer.sortingOrder = groundOrder + 2;
            Vector3 to = Center(cell);
            for (float t = 0f; t < flightDuration; t += Time.deltaTime)
            {
                float q = t / flightDuration;
                Vector3 p = Vector3.Lerp(from, to, q);
                p.y += 4f * arcHeightPixels * q * (1f - q) / PixelsPerUnit;
                transform.position = Snap(p);
                Animate(idle);
                yield return null;
            }
            transform.position = to;
            spriteRenderer.sortingOrder = groundOrder;
            SetColliders(true);

            // Tremble sur place : le joueur peut le frapper avant qu'il ne reparte
            for (float t = 0f; t < waitDuration; t += Time.deltaTime)
            {
                Animate(idle);
                yield return null;
            }

            while (owner != null)
            {
                Vector2Int target = owner.TargetCell;
                bool down = owner.IsDown;

                // Arrivé : sur la case de la mort, ou collé à Kid Buu sans mur entre eux
                if (down && cell == target)
                {
                    owner.OnPieceArrived(this);
                    yield return Merge(Center(target));
                    Vanish();
                    yield break;
                }
                Vector2Int delta = target - cell;
                if (!down && Mathf.Abs(delta.x) + Mathf.Abs(delta.y) == 1
                    && CollisionMap.CanMoveOnLevel(Center(cell), new Vector2(delta.x, delta.y), level))
                {
                    yield return Merge(owner.transform.position);
                    if (owner != null)
                        owner.OnPieceArrived(this);
                    Vanish();
                    yield break;
                }

                bool found = down
                    ? GridPathfinder.FindPathTo(cell, level, target, searchRadius, maxSearchNodes, path, avoid)
                    : GridPathfinder.FindPathToNeighbor(cell, level, target, level, searchRadius, maxSearchNodes, path, avoid);
                if (path.Count == 0)
                {
                    avoid.Clear();
                    yield return Wait(blockedRetryDelay);
                    continue;
                }

                Vector2 dir = path[0];
                Vector2Int next = cell + new Vector2Int(Mathf.RoundToInt(dir.x), Mathf.RoundToInt(dir.y));
                if (!IsFree(next))
                {
                    if (!avoid.Contains(next))
                        avoid.Add(next);
                    yield return Wait(blockedRetryDelay);
                    continue;
                }
                avoid.Clear();

                // Un pas : la case d'arrivée est prise tout de suite, la bave reste sur celle qu'on quitte
                Vector2Int previous = cell;
                ReleaseCell();
                TakeCell(next);
                LeaveSlime(previous);
                if (dir.x != 0f)
                    spriteRenderer.flipX = dir.x < 0f;
                Vector3 start = Center(previous), end = Center(next);
                float stepTime = 1f / Mathf.Max(0.1f, cellsPerSecond);
                for (float t = 0f; t < stepTime; t += Time.deltaTime)
                {
                    transform.position = Snap(Vector3.Lerp(start, end, t / stepTime));
                    Animate(crawl);
                    yield return null;
                }
                transform.position = end;
                int newLevel = LevelMap.LevelAfterEntering(end, level);
                if (newLevel != level)
                {
                    level = newLevel;
                    if (height != null)
                        height.Level = level;
                    spriteRenderer.sortingOrder = level * LevelMap.SortingOrdersPerLevel;
                }
            }
            // Kid Buu disparu pour de bon : le morceau éclate
            OnDied();
        }

        private IEnumerator Wait(float duration)
        {
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                Animate(idle);
                yield return null;
            }
        }

        // Se fond dans Kid Buu (ou sur la case de sa mort) : glisse vers le point en rapetissant
        private IEnumerator Merge(Vector3 point)
        {
            SetColliders(false);
            Vector3 start = transform.position;
            for (float t = 0f; t < mergeDuration; t += Time.deltaTime)
            {
                float q = t / mergeDuration;
                transform.position = Snap(Vector3.Lerp(start, point, q));
                transform.localScale = Vector3.one * (1f - 0.6f * q);
                Animate(crawl);
                yield return null;
            }
        }

        private void OnDied()
        {
            if (IsGone)
                return;
            IsGone = true;
            StopAllCoroutines();
            SetColliders(false);
            ReleaseCell();
            if (owner != null)
                owner.OnPieceLost(this);
            StartCoroutine(Burst());
        }

        private IEnumerator Burst()
        {
            // Le coup se voit d'abord (clignotement, chiffre), puis il éclate
            if (hitPauseBeforeBurst > 0f)
                yield return new WaitForSeconds(hitPauseBeforeBurst);
            transform.localScale = Vector3.one;
            float frameTime = 1f / Mathf.Max(1f, burstFramesPerSecond);
            foreach (var frame in burst)
            {
                spriteRenderer.sprite = frame;
                yield return new WaitForSeconds(frameTime);
            }
            Destroy(gameObject);
        }

        // Fondu dans Kid Buu : disparaît sans éclater
        private void Vanish()
        {
            if (!IsGone && owner != null)
                owner.OnPieceLost(this);
            IsGone = true;
            ReleaseCell();
            Destroy(gameObject);
        }

        // Kid Buu détruit pour de bon : les morceaux qui restent éclatent
        public void Pop() => OnDied();

        private void Animate(Sprite[] frames)
        {
            if (frames == null || frames.Length == 0)
                return;
            frameClock += Time.deltaTime;
            spriteRenderer.sprite = frames[(int)(frameClock * framesPerSecond) % frames.Length];
        }

        private bool IsFree(Vector2Int c)
        {
            if (reserved.Contains(new Vector3Int(c.x, c.y, level)))
                return false;
            if (!CollisionMap.CanMoveOnLevel(Center(cell), new Vector2(c.x - cell.x, c.y - cell.y), level))
                return false;
            foreach (var hit in Physics2D.OverlapCircleAll(Center(c), collisionCheckRadius, blockingLayers))
            {
                if (hit.transform.IsChildOf(transform) || (owner != null && hit.transform.IsChildOf(owner.transform)))
                    continue;   // lui-même, ou Kid Buu (sa case de mort, bloquée pour les autres)
                if (HeightLevel.IsOnLevel(hit, level))
                    return false;
            }
            return true;
        }

        private void TakeCell(Vector2Int c)
        {
            cell = c;
            hasCell = true;
            reserved.Add(new Vector3Int(c.x, c.y, level));
        }

        private void ReleaseCell()
        {
            if (!hasCell)
                return;
            reserved.Remove(new Vector3Int(cell.x, cell.y, level));
            hasCell = false;
        }

        private void SetColliders(bool on)
        {
            foreach (var c in colliders)
                c.enabled = on;
        }

        // Trace de bave sur la case quittée : sèche toute seule
        private void LeaveSlime(Vector2Int c)
        {
            if (slime == null || slime.Length == 0 || slimeDuration <= 0f)
                return;
            var go = new GameObject("KidBuuSlime");
            go.transform.position = Center(c);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingLayerName = level == 0 ? "background" : spriteRenderer.sortingLayerName;
            sr.sortingOrder = level == 0 ? 5 : level * LevelMap.SortingOrdersPerLevel - 1;
            sr.flipX = spriteRenderer.flipX;
            go.AddComponent<OneShotEffect>().Play(slime, slime.Length / slimeDuration);
        }

        private static Vector3 Center(Vector2Int c) => new Vector3(c.x + 0.5f, c.y + 0.5f, 0f);

        private static Vector3 Snap(Vector3 p) =>
            new Vector3(Mathf.Round(p.x * PixelsPerUnit) / PixelsPerUnit, Mathf.Round(p.y * PixelsPerUnit) / PixelsPerUnit, 0f);
    }
}

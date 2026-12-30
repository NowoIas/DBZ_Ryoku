using System.Collections;
using System.Collections.Generic;
using DBZ.Combat;
using DBZ.World;
using UnityEngine;

namespace DBZ.Enemies
{
    // Kid Buu : chaque fois qu'il perd pieceEveryRatio de ses PV max (cumulés), un morceau de gelée (KidBuuPiece)
    // se détache et saute sur une case proche, puis rampe vers lui ; s'il le touche, Kid Buu regagne absorbHealRatio de ses PV.
    // À 0 PV avec des morceaux encore en vie : sa mort (d0) se joue, il disparaît en miettes, et les morceaux rampent
    // vers la case de sa mort, où ils s'entassent en boule. Au moins un y arrive : la boule grossit et redevient Kid Buu
    // (kidbuu_reformation) avec revivePerPieceRatio de ses PV
    // par morceau arrivé (au plus reviveMaxRatio). Tous détruits : vraie mort (DisappearOnDeath, explosions).
    // Pas de limite au nombre de résurrections : il faut détruire tous les morceaux pour l'achever
    [RequireComponent(typeof(Health), typeof(EnemyController), typeof(DisappearOnDeath))]
    public class KidBuuRegen : MonoBehaviour, IDeathOverride
    {
        [SerializeField] private KidBuuPiece piecePrefab;

        [Header("Morceaux perdus")]
        [Tooltip("Un morceau à chaque perte de cette part des PV max (0,05 = tous les 5 %)")]
        [Range(0.01f, 0.5f)]
        [SerializeField] private float pieceEveryRatio = 0.05f;
        [Tooltip("Nombre maximal de morceaux en même temps (au-delà, il n'en sort plus)")]
        [SerializeField] private int maxPieces = 8;
        [Tooltip("Distance d'atterrissage, en pas (de ... à ...)")]
        [SerializeField] private Vector2Int landRange = new Vector2Int(1, 3);
        [Tooltip("PV rendus quand un morceau le touche, en part des PV max")]
        [SerializeField] private float absorbHealRatio = 0.05f;

        [Header("Mort et reformation")]
        [Tooltip("Mort : d0_0…4 (la dernière = en miettes)")]
        [SerializeField] private Sprite[] deathFrames = new Sprite[0];
        [SerializeField] private float deathFramesPerSecond = 6f;
        [Tooltip("Temps où la dernière image (en miettes) reste affichée avant qu'il ne disparaisse")]
        [SerializeField] private float lastFrameHold = 0.15f;
        [Tooltip("Reformation (planche kidbuu_reformation) : la 1re (boule) reste affichée dès le 1er morceau arrivé, "
            + "les suivantes sont jouées quand il se reforme")]
        [SerializeField] private Sprite[] reformFrames = new Sprite[0];
        [SerializeField] private float reformFramesPerSecond = 8f;
        [Tooltip("PV à la reformation par morceau arrivé sur la case de sa mort, en part des PV max")]
        [SerializeField] private float revivePerPieceRatio = 0.1f;
        [SerializeField] private float reviveMaxRatio = 0.5f;
        [Tooltip("Après le 1er morceau arrivé, temps laissé aux autres pour arriver aussi")]
        [SerializeField] private float arrivalGrace = 1.5f;
        [Tooltip("Sécurité : morceaux coincés plus longtemps que ça après la mort = vraie mort")]
        [SerializeField] private float maxDownDuration = 12f;

        [SerializeField] private LayerMask solidObjectsLayer;

        private const float PixelsPerUnit = 32f;

        public bool IsDown { get; private set; }
        // Case visée par les morceaux : celle de Kid Buu (case qu'il vise s'il marche), ou celle de sa mort
        public Vector2Int TargetCell => IsDown ? deathCell : CellOf(cellCollider != null ? cellCollider.position : transform.position);

        private Health health;
        private EnemyController controller;
        private DisappearOnDeath disappear;
        private SpriteRenderer spriteRenderer;
        private Animator animator;
        private Transform cellCollider;
        private readonly List<KidBuuPiece> pieces = new List<KidBuuPiece>();
        private float lostSinceLastPiece;
        private Vector2Int deathCell;
        private int arrived;
        private float firstArrivalTime;
        // Entre la fin de sa mort (d0) et le début de la reformation : seul moment où un morceau arrivé montre la boule
        private bool isGathering;

        private void Awake()
        {
            health = GetComponent<Health>();
            controller = GetComponent<EnemyController>();
            disappear = GetComponent<DisappearOnDeath>();
            spriteRenderer = GetComponent<SpriteRenderer>();
            animator = GetComponent<Animator>();
            cellCollider = transform.Find("Cell");
        }

        private void OnEnable() => health.Damaged += OnDamaged;
        private void OnDisable() => health.Damaged -= OnDamaged;

        private void OnDestroy()
        {
            foreach (var p in pieces.ToArray())
                if (p != null)
                    p.Pop();
        }

        private void OnDamaged(float amount, bool isCritical)
        {
            if (IsDown || piecePrefab == null)
                return;
            float step = health.Max * pieceEveryRatio;
            lostSinceLastPiece += amount;
            while (lostSinceLastPiece >= step && step > 0f)
            {
                lostSinceLastPiece -= step;
                SpawnPiece();
            }
        }

        private void SpawnPiece()
        {
            pieces.RemoveAll(p => p == null || p.IsGone);
            if (pieces.Count >= maxPieces)
                return;
            int level = controller.Level;
            Vector2Int land = default;
            bool found = false;
            foreach (var c in SpawnCells.Pick(transform.position, level, landRange, maxPieces + 4, solidObjectsLayer, transform))
            {
                if (KidBuuPiece.IsReserved(c, level))
                    continue;
                land = c;
                found = true;
                break;
            }
            if (!found)
                return;
            var piece = Instantiate(piecePrefab);
            Vector3 from = transform.position + new Vector3(0f, 8f / PixelsPerUnit, 0f);
            piece.transform.position = from;
            piece.Launch(this, from, land, level);
            pieces.Add(piece);
        }

        // Morceau détruit ou fondu : il ne compte plus
        public void OnPieceLost(KidBuuPiece piece) => pieces.Remove(piece);

        public void OnPieceArrived(KidBuuPiece piece)
        {
            pieces.Remove(piece);
            if (IsDown)
            {
                if (arrived == 0)
                    firstArrivalTime = Time.time;
                arrived++;
                if (isGathering)
                    ShowBall();
            }
            else
            {
                health.Heal(health.Max * absorbHealRatio);
            }
        }

        public bool TryOverrideDeath()
        {
            pieces.RemoveAll(p => p == null || p.IsGone);
            if (pieces.Count == 0)
                return false;
            StartCoroutine(Down());
            return true;
        }

        // Sa case reste bloquée pendant toute la mort (collider gardé) : ni Goku ni les ennemis n'y entrent.
        // Les morceaux l'ignorent (KidBuuPiece), les techniques du joueur passent au travers (cible à 0 PV, HeightLevel.IsDeadTarget)
        private IEnumerator Down()
        {
            IsDown = true;
            arrived = 0;
            isGathering = false;
            controller.SnapToTargetCell();
            deathCell = CellOf(transform.position);
            controller.IsPaused = true;
            health.IsInvulnerable = true;     // barre grisée
            if (animator != null)
                animator.enabled = false;

            float frameTime = 1f / Mathf.Max(1f, deathFramesPerSecond);
            for (int i = 0; i < deathFrames.Length; i++)
            {
                spriteRenderer.sprite = deathFrames[i];
                yield return new WaitForSeconds(frameTime);
            }
            yield return new WaitForSeconds(lastFrameHold);
            isGathering = true;
            spriteRenderer.enabled = false;
            if (arrived > 0)      // arrivé pendant l'animation de mort
                ShowBall();

            // Les morceaux rampent vers la case de sa mort ; le 1er arrivé y fait apparaître la boule, les autres s'y fondent
            float downStart = Time.time;
            while (true)
            {
                pieces.RemoveAll(p => p == null || p.IsGone);
                if (arrived > 0 && (pieces.Count == 0 || Time.time - firstArrivalTime >= arrivalGrace))
                    break;
                if (arrived == 0 && pieces.Count == 0)
                    break;
                if (Time.time - downStart >= maxDownDuration)
                    break;
                yield return null;
            }

            if (arrived == 0)
            {
                // Tous détruits : vraie mort (l'animation a déjà été jouée)
                foreach (var p in pieces.ToArray())
                    if (p != null)
                        p.Pop();
                pieces.Clear();
                IsDown = false;
                disappear.ContinueDeath(true);
                yield break;
            }

            // Reformation : la boule grossit, prend sa silhouette, puis il réapparaît
            isGathering = false;
            spriteRenderer.enabled = true;
            float reformTime = 1f / Mathf.Max(1f, reformFramesPerSecond);
            foreach (var frame in reformFrames)
            {
                spriteRenderer.sprite = frame;
                yield return new WaitForSeconds(reformTime);
            }

            float ratio = Mathf.Min(reviveMaxRatio, arrived * revivePerPieceRatio);
            health.Revive(health.Max * ratio);
            health.IsInvulnerable = false;
            lostSinceLastPiece = 0f;
            arrived = 0;
            IsDown = false;
            if (animator != null)
            {
                animator.enabled = true;
                animator.Play("Idle", 0, 0f);
            }
            controller.IsPaused = false;
        }

        // Morceaux entassés sur la case de sa mort
        private void ShowBall()
        {
            if (reformFrames.Length == 0)
                return;
            spriteRenderer.sprite = reformFrames[0];
            spriteRenderer.enabled = true;
        }

        private static Vector2Int CellOf(Vector3 p) => new Vector2Int(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y));
    }
}

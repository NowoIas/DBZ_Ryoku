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
    // vers la case de sa mort. Au moins un y arrive : il se reforme (d0 à l'envers) avec revivePerPieceRatio de ses PV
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
        [Tooltip("Part des grands morceaux (le reste : petits)")]
        [Range(0f, 1f)]
        [SerializeField] private float bigPieceChance = 0.5f;
        [Tooltip("PV rendus quand un morceau le touche, en part des PV max")]
        [SerializeField] private float absorbHealRatio = 0.05f;

        [Header("Mort et reformation")]
        [Tooltip("Mort : d0_0…4 (la dernière = en miettes) ; jouée à l'envers pour la reformation")]
        [SerializeField] private Sprite[] deathFrames = new Sprite[0];
        [SerializeField] private float deathFramesPerSecond = 6f;
        [Tooltip("Temps où la dernière image (en miettes) reste affichée avant qu'il ne disparaisse")]
        [SerializeField] private float lastFrameHold = 0.15f;
        [SerializeField] private float reformFramesPerSecond = 8f;
        [Tooltip("PV à la reformation par morceau arrivé sur la case de sa mort, en part des PV max")]
        [SerializeField] private float revivePerPieceRatio = 0.1f;
        [SerializeField] private float reviveMaxRatio = 0.5f;
        [Tooltip("Après le 1er morceau arrivé, temps laissé aux autres pour arriver aussi")]
        [SerializeField] private float arrivalGrace = 1.5f;
        [Tooltip("Sécurité : morceaux coincés plus longtemps que ça après la mort = vraie mort")]
        [SerializeField] private float maxDownDuration = 12f;

        [SerializeField] private LayerMask solidObjectsLayer;

        [Header("Flaque sur la case de sa mort (planche kidbuu_flaque)")]
        [Tooltip("Bouillonnement : 4 images par taille, tailles 0 à 5 à la suite (kidbuu_flaque_<taille>_<n>) ; taille = morceaux arrivés")]
        [SerializeField] private Sprite[] puddleFrames = new Sprite[0];
        [Tooltip("Séchage (vraie mort) : 5 images par taille, à la suite (kidbuu_flaque_seche_<taille>_<n>)")]
        [SerializeField] private Sprite[] puddleDryFrames = new Sprite[0];
        [Tooltip("Éclaboussure quand un morceau se jette dans la flaque")]
        [SerializeField] private Sprite[] splashFrames = new Sprite[0];
        [SerializeField] private float puddleFramesPerSecond = 6f;
        [SerializeField] private float dryFramesPerSecond = 10f;
        [SerializeField] private float splashFramesPerSecond = 15f;
        [Tooltip("Ordre d'affichage au sol (calque background) : au-dessus des Decor et de la bave des morceaux")]
        [SerializeField] private int puddleSortingOrder = 6;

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
        private SpriteRenderer puddle;
        private const int PuddleSizes = 6;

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
            piece.Launch(this, from, land, level, Random.value < bigPieceChance);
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
                Splash();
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
                if (i == deathFrames.Length - 1)
                    ShowPuddle();             // les miettes retombent en flaque
                yield return new WaitForSeconds(frameTime);
            }
            yield return new WaitForSeconds(lastFrameHold);
            spriteRenderer.enabled = false;

            // Les morceaux rampent vers la flaque ; elle bouillonne et grossit à chaque morceau arrivé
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
                AnimatePuddle(PuddleSize());
                yield return null;
            }

            if (arrived == 0)
            {
                // Tous détruits : la flaque sèche, puis vraie mort (l'animation a déjà été jouée)
                foreach (var p in pieces.ToArray())
                    if (p != null)
                        p.Pop();
                pieces.Clear();
                yield return DryPuddle();
                IsDown = false;
                disappear.ContinueDeath(true);
                yield break;
            }

            // Reformation : il sort de la flaque (la mort à l'envers), qui rétrécit et disparaît en lui
            spriteRenderer.enabled = true;
            float reformTime = 1f / Mathf.Max(1f, reformFramesPerSecond);
            int size = PuddleSize();
            for (int i = deathFrames.Length - 1; i >= 0; i--)
            {
                spriteRenderer.sprite = deathFrames[i];
                int step = deathFrames.Length - 1 - i;
                int shrink = Mathf.RoundToInt(size * (1f - (float)step / Mathf.Max(1, deathFrames.Length - 1)));
                if (step >= deathFrames.Length - 2)
                    HidePuddle();
                else
                    AnimatePuddle(shrink);
                yield return new WaitForSeconds(reformTime);
            }
            HidePuddle();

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

        private int PuddleSize() => Mathf.Clamp(arrived, 0, PuddleSizes - 1);

        private void ShowPuddle()
        {
            if (puddleFrames == null || puddleFrames.Length == 0)
                return;
            if (puddle == null)
            {
                var go = new GameObject("KidBuuPuddle");
                go.transform.SetParent(transform, false);
                puddle = go.AddComponent<SpriteRenderer>();
            }
            int level = controller.Level;
            puddle.sortingLayerName = level == 0 ? "background" : spriteRenderer.sortingLayerName;
            puddle.sortingOrder = level == 0 ? puddleSortingOrder : level * LevelMap.SortingOrdersPerLevel - 1;
            puddle.transform.position = new Vector3(deathCell.x + 0.5f, deathCell.y + 0.5f, 0f);
            puddle.enabled = true;
            AnimatePuddle(PuddleSize());
        }

        private void AnimatePuddle(int size)
        {
            if (puddle == null || puddleFrames.Length == 0)
                return;
            int perSize = Mathf.Max(1, puddleFrames.Length / PuddleSizes);
            int frame = (int)(Time.time * puddleFramesPerSecond) % perSize;
            puddle.sprite = puddleFrames[Mathf.Min(puddleFrames.Length - 1, size * perSize + frame)];
        }

        private void HidePuddle()
        {
            if (puddle != null)
                puddle.enabled = false;
        }

        private IEnumerator DryPuddle()
        {
            if (puddle == null || puddleDryFrames.Length == 0)
            {
                HidePuddle();
                yield break;
            }
            int perSize = Mathf.Max(1, puddleDryFrames.Length / PuddleSizes);
            int size = PuddleSize();
            float frameTime = 1f / Mathf.Max(1f, dryFramesPerSecond);
            for (int k = 0; k < perSize; k++)
            {
                puddle.sprite = puddleDryFrames[Mathf.Min(puddleDryFrames.Length - 1, size * perSize + k)];
                yield return new WaitForSeconds(frameTime);
            }
            HidePuddle();
        }

        // Petite éclaboussure au-dessus de la flaque quand un morceau s'y jette
        private void Splash()
        {
            if (splashFrames == null || splashFrames.Length == 0 || puddle == null)
                return;
            var go = new GameObject("KidBuuSplash");
            go.transform.position = puddle.transform.position;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingLayerName = puddle.sortingLayerName;
            sr.sortingOrder = puddle.sortingOrder + 1;
            go.AddComponent<OneShotEffect>().Play(splashFrames, splashFramesPerSecond);
        }

        private static Vector2Int CellOf(Vector3 p) => new Vector2Int(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y));
    }
}

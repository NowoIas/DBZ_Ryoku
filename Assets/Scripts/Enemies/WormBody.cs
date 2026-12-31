using System.Collections.Generic;
using DBZ.Combat;
using DBZ.Items;
using DBZ.World;
using UnityEngine;

namespace DBZ.Enemies
{
    // Corps du Worm : une file de boules qui suivent le chemin de la tête. La tête est un ennemi normal (EnemyController).
    // Une boule fait une demi-case : 2 boules par case (tête + 1re boule sur la case de tête, le bout en dernier).
    // Un coup sur la case de tête blesse ; sur une autre case du corps, il ne blesse pas mais coupe le ver devant elle :
    // la partie arrière devient un nouveau ver. PV restants et zénis partagés selon la longueur ; un ver d'une case ne se coupe plus
    [RequireComponent(typeof(EnemyController), typeof(Health), typeof(SpriteRenderer))]
    public class WormBody : MonoBehaviour
    {
        private const float PixelsPerUnit = 32f;
        private const float BallSpacing = 0.5f;
        private static readonly Vector2[] Directions = { Vector2.up, Vector2.right, Vector2.left, Vector2.down };
        private static readonly int MoveX = Animator.StringToHash("moveX");
        private static readonly int MoveY = Animator.StringToHash("moveY");

        [Tooltip("Longueur du ver entier, en cases (2 boules par case : 3 = tête + 4 boules + bout)")]
        [Min(1)]
        [SerializeField] private int fullCells = 3;
        [Tooltip("Boule du corps : en marche vers la droite / gauche, puis vers le haut / bas")]
        [SerializeField] private Sprite[] bodySprites;
        [Tooltip("Bout de la file : vers la droite / gauche, puis vers le haut / bas")]
        [SerializeField] private Sprite[] tailSprites;
        [Tooltip("Rapproche le bout (plus petit) de la boule devant lui, en pixels")]
        [SerializeField] private float tailPullPixels = 2f;
        [Tooltip("Collider de la case de la tête (enfant « Cell » de l'EnemyController)")]
        [SerializeField] private Transform headCell;

        [Header("Coupure")]
        [Tooltip("Temps pendant lequel les deux vers sont intouchables après une coupure, en secondes")]
        [SerializeField] private float splitProtection = 0.5f;
        [Tooltip("Zénis lâchés selon la longueur du ver au K.O. : 1 case, 2 cases, 3 cases (un ZeniDrop chacun, un seul actif)")]
        [SerializeField] private ZeniDrop[] zeniByLength;

        [Header("Mort")]
        [SerializeField] private OneShotEffect segmentExplosion;
        [Tooltip("Temps entre l'explosion d'une boule et celle de la suivante, en secondes")]
        [SerializeField] private float explosionInterval = 0.08f;
        [Tooltip("Temps avant de cacher une boule derrière son explosion, en secondes")]
        [SerializeField] private float segmentHideDelay = 0.083f;

        // Case déjà parcourue par la tête, avec son niveau de hauteur et l'ordre d'affichage qu'elle y avait
        private struct Step
        {
            public Vector3 position;
            public int level;
            public int sortingOrder;
        }

        // Case du corps (hors tête) : bloque le passage et reçoit les coups
        private class BodyCell
        {
            public GameObject gameObject;
            public Health health;
            public HeightLevel height;
        }

        // [0] = case de la tête (visée pendant un pas), puis les précédentes
        private readonly List<Step> trail = new List<Step>();
        private readonly List<WormSegment> segments = new List<WormSegment>();
        private readonly List<BodyCell> bodyCells = new List<BodyCell>();

        private EnemyController controller;
        private Health health;
        private SpriteRenderer image;
        private Animator animator;
        private Color cleanColor;
        private int cells;
        private bool isBuilt;
        private bool isProtected;
        private float protectedUntil;
        // Tête blessée depuis la dernière image
        private bool isHeadHit;
        // Case du corps touchée pendant cette image (0 = aucune)
        private int hitCell;

        // Longueur actuelle, en cases
        public int Cells => cells;

        private void Awake()
        {
            controller = GetComponent<EnemyController>();
            health = GetComponent<Health>();
            image = GetComponent<SpriteRenderer>();
            animator = GetComponent<Animator>();
            cleanColor = image.color;
            cells = fullCells;
            health.Damaged += OnHeadDamaged;
            health.Died += OnDied;
            SelectZeniDrop();
        }

        private void OnDestroy()
        {
            health.Damaged -= OnHeadDamaged;
            health.Died -= OnDied;
        }

        private void OnHeadDamaged(float amount, bool isCritical)
        {
            isHeadHit = true;
        }

        // Après EnemyController (position de la tête) et l'Animator (son image)
        private void LateUpdate()
        {
            if (health.IsDead)
                return;
            // Construit ici et pas dans Awake : le niveau de la tête est connu, et DisappearOnDeath
            // ne doit pas prendre les boules pour des images de la tête
            if (!isBuilt)
            {
                if (trail.Count == 0)
                    LayOut();
                Build();
            }

            RecordHeadStep();
            if (hitCell > 0)
            {
                // Attaque de zone : si la tête a été blessée par le même coup, seule elle compte
                if (!isHeadHit && !isProtected)
                    Split(hitCell);
                hitCell = 0;
            }
            isHeadHit = false;
            if (isProtected && Time.time >= protectedUntil)
            {
                isProtected = false;
                health.IsInvulnerable = false;
            }
            PlaceCells();
            PlaceSegments();
        }

        private Step CurrentStep(Vector3 position)
        {
            return new Step { position = position, level = controller.Level, sortingOrder = image.sortingOrder };
        }

        // Ver posé : le corps s'étend sur des cases libres derrière la tête. Pas de place : replié sous elle, il se déroule en marchant
        private void LayOut()
        {
            Vector3 position = headCell.position;
            trail.Add(CurrentStep(position));
            Vector2 back = -controller.Facing;
            for (int i = 0; i < cells; i++)
            {
                if (!TryFindBackStep(position, back, out Vector2 step))
                    break;
                position += (Vector3)step;
                back = step;
                trail.Add(CurrentStep(position));
            }
        }

        private bool TryFindBackStep(Vector3 from, Vector2 preferred, out Vector2 step)
        {
            step = preferred;
            if (IsFree(from, preferred))
                return true;
            foreach (var direction in Directions)
            {
                step = direction;
                if (IsFree(from, direction))
                    return true;
            }
            return false;
        }

        private bool IsFree(Vector3 from, Vector2 direction)
        {
            Vector3 target = from + (Vector3)direction;
            foreach (var step in trail)
            {
                if ((step.position - target).sqrMagnitude < 0.01f)
                    return false;
            }
            return controller.CanDashStep(from, direction, controller.Level) && !controller.IsPlayerAt(target, controller.Level);
        }

        private void Build()
        {
            isBuilt = true;
            for (int i = 1; i < cells * 2; i++)
            {
                var ball = new GameObject("Boule " + i, typeof(SpriteRenderer), typeof(WormSegment));
                ball.transform.SetParent(transform, false);
                var segment = ball.GetComponent<WormSegment>();
                segment.Image.sharedMaterial = image.sharedMaterial;
                segment.Image.sortingLayerID = image.sortingLayerID;
                segments.Add(segment);
            }

            var headCollider = headCell.GetComponent<BoxCollider2D>();
            for (int i = 1; i < cells; i++)
            {
                // Enfant de la tête : le ver ne se bloque pas lui-même (EnemyController ignore ses propres colliders).
                // Santé à part, invulnérable : un coup reçu ici ne blesse pas, il est seulement signalé (BlockedHit)
                var cell = new GameObject("Case du corps " + i) { layer = headCell.gameObject.layer };
                cell.transform.SetParent(transform, false);
                var body = new BodyCell
                {
                    gameObject = cell,
                    height = cell.AddComponent<HeightLevel>(),
                    health = cell.AddComponent<Health>(),
                };
                body.health.IsInvulnerable = true;
                int index = i;
                body.health.BlockedHit += () => OnBodyHit(index);
                bodyCells.Add(body);
                PlaceCell(i);
                cell.AddComponent<BoxCollider2D>().size = headCollider.size;
            }
        }

        private void OnBodyHit(int cell)
        {
            // Plusieurs cases touchées d'un coup : coupé une seule fois, à la plus proche de la tête
            hitCell = hitCell == 0 ? cell : Mathf.Min(hitCell, cell);
        }

        private void RecordHeadStep()
        {
            // Le collider de la tête est déjà sur la case visée pendant un pas
            if ((trail[0].position - headCell.position).sqrMagnitude > 0.01f)
            {
                trail.Insert(0, CurrentStep(headCell.position));
                // Deux cases de plus que le corps : le bout y est encore au début du pas
                if (trail.Count > cells + 2)
                    trail.RemoveRange(cells + 2, trail.Count - cells - 2);
            }
            else
            {
                // Niveau à jour une fois la case atteinte
                trail[0] = CurrentStep(trail[0].position);
            }
        }

        private void PlaceCells()
        {
            for (int i = 1; i <= bodyCells.Count; i++)
                PlaceCell(i);
        }

        private void PlaceCell(int index)
        {
            var body = bodyCells[index - 1];
            Step step = trail[Mathf.Min(index, trail.Count - 1)];
            body.gameObject.transform.position = step.position;
            body.height.Level = step.level;
            // Le corps ne garde aucun état (saignement, étourdissement) : ses dégâts répétés recouperaient le ver tout seuls
            if (body.gameObject.TryGetComponent(out StatusEffects effects))
            {
                foreach (Transform icon in body.gameObject.transform)
                    Destroy(icon.gameObject);
                Destroy(effects);
            }
        }

        private void PlaceSegments()
        {
            Vector2 lunge = LungeOffset();
            for (int i = 1; i <= segments.Count; i++)
            {
                bool isTail = i == segments.Count;
                float distance = i * BallSpacing - (isTail ? tailPullPixels / PixelsPerUnit : 0f);
                Vector3 position = PointBehindHead(distance, out bool isVertical, out Step step);
                // Les 2 premières boules suivent un peu le bond de la tête : le ver s'étire sans se détacher
                position += (Vector3)lunge * Mathf.Max(0f, 1f - i / 3f);

                var segment = segments[i - 1];
                segment.transform.position = position;
                var sprites = isTail ? tailSprites : bodySprites;
                segment.Image.sprite = sprites[isVertical ? 1 : 0];
                segment.Image.sortingOrder = step.sortingOrder;
                // Tout le ver clignote avec sa tête
                segment.Image.color = image.color;
                segment.Image.enabled = image.enabled;
            }
        }

        // Point du chemin à cette distance derrière la tête, virages compris
        private Vector3 PointBehindHead(float distance, out bool isVertical, out Step step)
        {
            Vector3 from = transform.position;
            isVertical = Mathf.Abs(controller.Facing.y) > 0.5f;
            step = trail[0];
            // trail[0] est devant la tête pendant un pas (ou sous elle à l'arrêt) : le corps part vers la case d'avant
            for (int i = 1; i < trail.Count; i++)
            {
                Step next = trail[i];
                Vector3 delta = next.position - from;
                float length = delta.magnitude;
                if (length > 0.0001f)
                    isVertical = Mathf.Abs(delta.y) > Mathf.Abs(delta.x);
                if (distance <= length)
                {
                    // Affiché au niveau de la case dont la boule est la plus proche
                    if (distance > length * 0.5f)
                        step = next;
                    return from + delta * (length > 0f ? distance / length : 0f);
                }
                distance -= length;
                from = next.position;
                step = next;
            }
            return from;
        }

        // Bond du coup : dessiné par le pivot décalé des images d'attaque de la tête
        private Vector2 LungeOffset()
        {
            if (!controller.IsAttacking || image.sprite == null || StatusEffects.IsLockedOn(gameObject))
                return Vector2.zero;
            Sprite sprite = image.sprite;
            return (sprite.rect.size * 0.5f - sprite.pivot) / sprite.pixelsPerUnit;
        }

        // La case touchée et les suivantes deviennent un nouveau ver, dont la tête est sur la case touchée
        private void Split(int cell)
        {
            int total = cells;
            int rearCells = total - cell;
            // Ver encore replié sur lui-même : le chemin peut être plus court que le corps
            int start = Mathf.Min(cell, trail.Count - 1);
            var rearTrail = trail.GetRange(start, trail.Count - start);
            Vector2 rearFacing = trail[Mathf.Max(0, start - 1)].position - rearTrail[0].position;

            // PV partagés sans en perdre ni en créer
            float current = health.Current;
            float rearHealth = current * rearCells / total;
            if (current >= 2f)
                rearHealth = Mathf.Clamp(Mathf.Round(rearHealth), 1f, current - 1f);

            RemoveBody();
            WormBody rear = SpawnRear(rearTrail[0].position);
            rear.BecomePiece(rearCells, rearHealth, rearTrail, rearFacing);
            BecomePiece(cell, current - rearHealth, trail.GetRange(0, Mathf.Min(cell + 2, trail.Count)), controller.Facing);
            Build();
            rear.Build();
            rear.PlaceSegments();
        }

        // Copie de cette tête, sans rien de son état du moment (enfants, teinte du clignotement, étourdissement)
        private WormBody SpawnRear(Vector3 position)
        {
            var others = new List<Transform>();
            foreach (Transform child in transform)
            {
                if (child != headCell)
                    others.Add(child);
            }
            foreach (var child in others)
                child.SetParent(null, true);
            Color color = image.color;
            image.color = cleanColor;

            var rear = Instantiate(this, position, Quaternion.identity, transform.parent);
            rear.name = name;
            rear.animator.enabled = true;

            image.color = color;
            foreach (var child in others)
                child.SetParent(transform, true);
            return rear;
        }

        private void BecomePiece(int newCells, float newHealth, List<Step> newTrail, Vector2 facing)
        {
            cells = newCells;
            trail.Clear();
            trail.AddRange(newTrail);
            health.SetMaxMultiplier((float)cells / fullCells);
            health.SetCurrent(newHealth);
            SelectZeniDrop();
            // XP partagée comme les zénis : couper le ver n'en rapporte pas plus
            if (TryGetComponent(out EnemyLevel level))
                level.PieceShare = (float)cells / fullCells;
            isProtected = true;
            protectedUntil = Time.time + splitProtection;
            health.IsInvulnerable = true;
            // La tête neuve regarde dans le sens du ver en attendant son premier pas
            if (animator.enabled && facing.sqrMagnitude > 0.01f)
            {
                animator.SetFloat(MoveX, facing.normalized.x);
                animator.SetFloat(MoveY, facing.normalized.y);
            }
        }

        private void SelectZeniDrop()
        {
            for (int i = 0; i < zeniByLength.Length; i++)
            {
                if (zeniByLength[i] != null)
                    zeniByLength[i].enabled = i == cells - 1;
            }
        }

        // Détruit à la fin de l'image : désactivé et détaché tout de suite, pour ne plus rien bloquer
        private void RemoveBody()
        {
            foreach (var segment in segments)
                Discard(segment.gameObject);
            RemoveCells();
            segments.Clear();
        }

        private void RemoveCells()
        {
            foreach (var body in bodyCells)
                Discard(body.gameObject);
            bodyCells.Clear();
        }

        private static void Discard(GameObject part)
        {
            part.SetActive(false);
            part.transform.SetParent(null, true);
            Destroy(part);
        }

        // La tête explose par DisappearOnDeath ; les boules, détachées, suivent l'une après l'autre jusqu'au bout
        private void OnDied()
        {
            RemoveCells();
            for (int i = 0; i < segments.Count; i++)
            {
                segments[i].Image.color = cleanColor;
                segments[i].transform.SetParent(null, true);
                segments[i].Burst((i + 1) * explosionInterval, segmentExplosion, segmentHideDelay);
            }
            segments.Clear();
        }
    }
}

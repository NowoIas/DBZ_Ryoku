using System.Collections;
using System.Collections.Generic;
using DBZ.Combat;
using DBZ.World;
using UnityEngine;

namespace DBZ.Enemies
{
    // Ennemi de base : se promène autour de son point de départ, rejoint Goku case par case quand il le repère (calcul de chemin :
    // contourne les murs, prend les escaliers), le frappe quand il est sur la case voisine au même niveau
    // et tire quand il est aligné avec lui à distance.
    // Mêmes règles de déplacement que le joueur (calques de collision, niveaux de hauteur, objets qui bloquent)
    [RequireComponent(typeof(Animator), typeof(Health))]
    public class EnemyController : MonoBehaviour
    {
        // Manière de combattre une fois Goku repéré
        public enum CombatStyle
        {
            // Fonce au corps à corps (tire quand même s'il se trouve aligné à distance) : Cell.
            // Son attaque spéciale peut le faire s'écarter pour la lancer (EnemySpecialAttack : Firing Range)
            Melee,
            // Garde ses distances : se place aligné avec Goku pour tirer, recule s'il vient au contact (frappe s'il est coincé) : Raditz
            Ranged
        }

        [Header("Style de combat")]
        [Tooltip("Melee : fonce au corps à corps. Ranged : reste à distance, se place aligné pour tirer, recule au contact")]
        [SerializeField] private CombatStyle combatStyle = CombatStyle.Melee;
        [Tooltip("Ranged : distance (en cases) à laquelle il aime se tenir de Goku, de ... à ...")]
        [SerializeField] private Vector2Int preferredRange = new Vector2Int(3, 5);
        [Tooltip("Ranged : nombre maximal de places de tir essayées par calcul de chemin (limite le coût)")]
        [SerializeField] private int maxFiringSpotsTried = 3;
        [Tooltip("Aucun coup au corps à corps (pas d'images de coup : Ladybug) : coincé contre Goku, il attend son attaque "
            + "spéciale tourné vers lui")]
        [SerializeField] private bool noMelee;
        [Tooltip("Ranged : Goku au contact → il frappe d'abord et ne recule que pendant la pause entre deux coups (Gunman). "
            + "Avec No Melee : il tire à bout portant à la place du coup (MajinShieldSoldier). "
            + "Décoché : il recule toujours, et frappe seulement s'il est coincé")]
        [SerializeField] private bool strikesBeforeRetreat;

        [Header("Déplacement")]
        [Tooltip("Vitesse de marche, en cases par seconde (Goku : 4)")]
        [SerializeField] private float moveSpeed = 3f;

        [Tooltip("Distance (en cases, sans diagonale) à laquelle l'ennemi repère Goku")]
        [SerializeField] private int detectionRange = 5;
        [Tooltip("Distance (en cases) au-delà de laquelle il abandonne la poursuite")]
        [SerializeField] private int giveUpRange = 10;
        [Tooltip("Poursuit Goku dès son apparition, quelle que soit la distance, sans jamais abandonner (sbires invoqués)")]
        [SerializeField] private bool alwaysChases;

        [Header("Promenade (quand Goku n'est pas repéré)")]
        [Tooltip("Distance maximale de promenade autour du point de départ, en cases sur chaque axe")]
        [SerializeField] private int wanderRadius = 3;
        [Tooltip("Vitesse de promenade, en cases par seconde")]
        [SerializeField] private float wanderSpeed = 2f;
        [Tooltip("Pause entre deux petites marches, en secondes (tirée au hasard entre ces deux valeurs)")]
        [SerializeField] private Vector2 wanderPause = new Vector2(1f, 3f);
        [Tooltip("Nombre de pas d'une petite marche (tiré au hasard entre ces deux valeurs)")]
        [SerializeField] private Vector2Int wanderSteps = new Vector2Int(1, 3);

        [Header("Calcul de chemin")]
        [Tooltip("Distance maximale de recherche autour de l'ennemi, en cases sur chaque axe")]
        [SerializeField] private int searchRadius = 15;
        [Tooltip("Nombre maximal de cases explorées par calcul (limite le coût avec beaucoup d'ennemis)")]
        [SerializeField] private int maxSearchNodes = 1500;
        [Tooltip("Délai minimal avant de recalculer un chemin quand aucun n'avance, en secondes")]
        [SerializeField] private float repathInterval = 0.5f;
        [Tooltip("Durée pendant laquelle une case trouvée occupée (punching-ball, autre ennemi, rocher) est contournée, en secondes")]
        [SerializeField] private float avoidDuration = 2f;

        [SerializeField] private float meleeDamage = 5f;
        [Tooltip("Portée du coup, en cases (1 = case voisine ; 2 = langue des Mini Yakon : frappe aussi Goku aligné à 2 cases, ligne dégagée)")]
        [Min(1)]
        [SerializeField] private int meleeReach = 1;
        [Tooltip("Ki retiré à Goku par ses coups et attaques spéciales, en part des PV perdus (1 = autant de Ki que de PV ; 0 = aucun) : Yakon")]
        [Min(0f)]
        [SerializeField] private float kiDrainRatio = 0f;
        // Moment du coup dans l'animation d'attaque (0 = début, 1 = fin)
        [Range(0f, 1f)]
        [SerializeField] private float meleeHitTime = 0.5f;
        [Tooltip("Pause entre deux coups, en secondes (après la fin de l'animation)")]
        [SerializeField] private float attackCooldown = 0.6f;

        [Tooltip("Projectile tiré quand Goku est aligné à distance (vide = l'ennemi ne tire pas)")]
        [SerializeField] private Projectile projectilePrefab;
        [Tooltip("Distance maximale de tir, en cases (le tir ne part qu'à partir de 2 cases)")]
        [SerializeField] private int rangedRange = 5;
        [Tooltip("Pause entre deux tirs, en secondes")]
        [SerializeField] private float rangedCooldown = 2f;
        // Moment du tir dans l'animation (0 = début, 1 = fin)
        [Range(0f, 1f)]
        [SerializeField] private float rangedHitTime = 0.5f;
        // Distance (en cases) devant l'ennemi où apparaît le projectile
        [SerializeField] private float projectileSpawnOffset = 0.75f;

        [Tooltip("Layer(s) des objets qui bloquent : cibles, autres ennemis, Destructibles")]
        [SerializeField] private LayerMask solidObjectsLayer;
        // Rayon de la zone testée au centre de la case visée
        [SerializeField] private float collisionCheckRadius = 0.3f;

        [Tooltip("Collider qui occupe la case de l'ennemi (objet enfant). Pendant un pas, il est déjà sur la case visée, " +
                 "pour que Goku ne puisse pas y entrer en même temps")]
        [SerializeField] private Transform cellCollider;

        // Ordre d'affichage (sorting layer "player") par niveau de hauteur, comme le joueur
        [SerializeField] private int[] sortingOrderPerLevel = { 0, 4 };

        private static readonly int MoveX = Animator.StringToHash("moveX");
        private static readonly int MoveY = Animator.StringToHash("moveY");
        private static readonly int IsMoving = Animator.StringToHash("isMoving");
        private static readonly int AttackTrigger = Animator.StringToHash("attack");
        private static readonly int RangedAttackTrigger = Animator.StringToHash("rangedAttack");

        // Direction regardée et niveau de hauteur, lus par les attaques spéciales
        public Vector2 Facing => facing;
        public int Level => level;
        // Mis en pause par un autre composant (stase de Cell) : ni déplacement ni attaque tant que c'est vrai
        public bool IsPaused { get; set; }
        // Bonus posés par un autre composant (rage de C17 / C18) : 1 = normal
        public float DamageMultiplier { get; set; } = 1f;
        public float SpeedMultiplier { get; set; } = 1f;
        // Posé par un autre composant (Majin Buu qui fonce sur le bonbon) : ni tir ni attaque spéciale, coups seulement
        public bool HoldsFire { get; set; }
        // Posé par un autre composant (Majin Buu qui veut manger le bonbon) : va se coller à gauche ou à droite de Goku
        // et y attend tourné vers lui, sans frapper (le composant décide de la suite)
        public bool SideOnly { get; set; }
        // Pas ou attaque en cours
        public bool IsBusy => isMoving || isAttacking;
        // Attaque en cours (coup, tir, attaque spéciale, charge comprise) : lu par KiReflector (Super Buu)
        public bool IsAttacking => isAttacking;
        // Attaque spéciale en cours (rayon et sa charge, bras, charge…) : KiReflector ne la coupe pas
        public bool IsSpecialAttacking => isAttacking && isSpecialAttacking;
        // Attaque spéciale en cours (null sinon)
        public EnemySpecialAttack RunningSpecial => IsSpecialAttacking ? runningSpecial : null;
        // Style de combat, changeable en jeu (faucon : fuite / attaque, FleeAndStrike)
        public CombatStyle Style
        {
            get => combatStyle;
            set => combatStyle = value;
        }
        public float MeleeDamage => meleeDamage;
        // Fin d'un coup au corps à corps (touché ou non)
        public event System.Action MeleeAttackDone;
        // Coup au corps à corps qui a touché Goku (santé de Goku) : effets en plus des dégâts (saignement : MeleeBleed)
        public event System.Action<Health> MeleeHitPlayer;
        // Goku repéré et poursuivi (lu par Boss : barre de vie du boss affichée)
        public bool IsChasing => isChasing;
        // Début de poursuite (Goku repéré)
        public event System.Action ChaseStarted;

        private Animator animator;
        // Attaque spéciale du boss (composant à côté, vide = aucune) ; plusieurs (Majin Buu) : la 1re sert à la mise en place
        // d'un ennemi de corps à corps, la lancée est tirée au hasard parmi celles prêtes et utilisables
        private EnemySpecialAttack special;
        private EnemySpecialAttack[] specials = new EnemySpecialAttack[0];
        private EnemySpecialAttack runningSpecial;
        private SpriteRenderer spriteRenderer;
        private Health health;
        // Niveau de hauteur vu par les autres (Goku, ses techniques) : tenu à jour par SetLevel
        private HeightLevel heightLevel;
        private PlayerController player;
        private Health playerHealth;

        private int level;
        private bool isMoving;
        private Vector3 moveTarget;
        private bool isAttacking;
        private bool isSpecialAttacking;
        private bool isChasing;
        private float nextAttackTime;
        private float nextRangedTime;
        private Vector2 facing = Vector2.down;

        // Chemin en cours vers Goku (directions des pas restants) et cible pour laquelle il a été calculé
        private readonly List<Vector2> path = new List<Vector2>();
        private Vector2Int pathTargetCell = new Vector2Int(int.MinValue, int.MinValue);
        private int pathTargetLevel;
        private float nextRepathTime;
        // Cases trouvées occupées par un objet en voulant y entrer, contournées jusqu'à avoidUntil
        private readonly List<Vector2Int> avoidCells = new List<Vector2Int>();
        private readonly List<float> avoidUntil = new List<float>();

        // Promenade : point de départ, direction et pas restants de la petite marche en cours, fin de la pause
        private Vector2Int homeCell;
        private Vector2 wanderDirection;
        private int wanderStepsLeft;
        private float nextWanderTime;
        // Vitesse du pas en cours (poursuite ou promenade)
        private float currentSpeed;
        // Ballon à l'image précédente : l'arrêt (Freeze) n'est fait qu'une fois
        private bool wasLocked;
        // Corps à corps qui s'écarte pour son attaque spéciale : début de la recherche de place (-1 = pas en cours)
        private float repositionStart = -1f;
        // Le chemin en cours a été calculé en gardant ses distances (sinon : vers Goku)
        private bool pathKeepsDistance;
        private bool pathSideOnly;

        // Ennemis actifs : la case visée par un pas est réservée tout de suite (les colliders ne sont déplacés qu'en fin
        // d'Update, deux ennemis décidant à la même image entraient sinon dans la même case). Se vide seule (OnDisable)
        private static readonly List<EnemyController> Active = new List<EnemyController>();

        // Ennemis dont l'image est surtout sur cette case (centre de case le plus proche), à ce niveau.
        // Pendant un pas, le collider est déjà sur la case d'arrivée alors que l'image est encore sur celle de départ :
        // un coup de Goku sur l'ennemi qu'il voit devant lui tombait dans le vide (2026-12-04)
        public static void CollectVisibleAt(Vector2 cellCenter, int wantedLevel, List<Health> into)
        {
            foreach (var enemy in Active)
            {
                if (enemy == null || enemy.health == null || !enemy.spriteRenderer.enabled)
                    continue;
                Vector2 pos = enemy.transform.position;
                Vector2 nearest = new Vector2(Mathf.Round(pos.x - 0.5f) + 0.5f, Mathf.Round(pos.y - 0.5f) + 0.5f);
                if ((nearest - cellCenter).sqrMagnitude < 0.01f && HeightLevel.IsOnLevel(enemy, wantedLevel))
                    into.Add(enemy.health);
            }
        }

        private void OnEnable()
        {
            Active.Add(this);
            EnemyCensus.Add(health, spriteRenderer);
        }

        private void OnDisable()
        {
            Active.Remove(this);
            EnemyCensus.Remove(health);
        }

        private void Awake()
        {
            animator = GetComponent<Animator>();
            spriteRenderer = GetComponent<SpriteRenderer>();
            health = GetComponent<Health>();
            heightLevel = GetComponent<HeightLevel>();
            specials = GetComponents<EnemySpecialAttack>();
            special = specials.Length > 0 ? specials[0] : null;

            // Comme le joueur : recentré sur une case pour que les tests de collision tombent juste
            var pos = transform.position;
            transform.position = new Vector3(Mathf.Floor(pos.x) + 0.5f, Mathf.Floor(pos.y) + 0.5f, pos.z);
            moveTarget = transform.position;
            Face(facing);
        }

        // Dans Start : le calque Niveaux doit s'être inscrit avant qu'on l'interroge
        private void Start()
        {
            var playerObject = GameObject.FindWithTag("Player");
            if (playerObject != null)
            {
                player = playerObject.GetComponent<PlayerController>();
                playerHealth = playerObject.GetComponent<Health>();
            }
            SetLevel(LevelMap.LevelAfterEntering(transform.position, 0));
            homeCell = CellOf(transform.position);
            nextWanderTime = Time.time + Random.Range(wanderPause.x, wanderPause.y);
        }

        private void SetLevel(int newLevel)
        {
            level = newLevel;
            if (heightLevel != null)
                heightLevel.Level = level;
            if (spriteRenderer != null && level < sortingOrderPerLevel.Length)
                spriteRenderer.sortingOrder = sortingOrderPerLevel[level];
        }

        private void Update()
        {
            // Gelé (Banshee) : ses pauses s'écoulent au ralenti, comme sa marche et ses animations
            float lostTime = FrostSlow.LostTimeOn(gameObject);
            if (lostTime > 0f)
            {
                // Pause déjà finie : il reste prêt à frapper
                if (Time.time < nextAttackTime)
                    nextAttackTime += lostTime;
                if (Time.time < nextRangedTime)
                    nextRangedTime += lostTime;
                foreach (var attack in specials)
                    attack.Delay(lostTime);
            }

            // Transformé en ballon (Volleyball de Gotenks) : ni déplacement ni attaque tant que ça dure
            if (IsPaused || StatusEffects.IsLockedOn(gameObject))
            {
                if (!wasLocked)
                {
                    Freeze();
                    // Stase : l'Animator tourne encore, il doit repasser à l'attente
                    animator.SetBool(IsMoving, false);
                    if (cellCollider != null)
                        cellCollider.position = moveTarget;
                }
                wasLocked = true;
                return;
            }
            wasLocked = false;

            if (isMoving)
                Advance(currentSpeed * FrostSlow.FactorOn(gameObject) * Time.deltaTime);

            if (!isMoving && !isAttacking && !health.IsDead && player != null && !SceneTransition.IsTransitioning)
                Decide();

            // Le collider occupe la case visée pendant un pas (ou la case actuelle à l'arrêt)
            if (cellCollider != null)
                cellCollider.position = moveTarget;

            animator.SetBool(IsMoving, isMoving);
        }

        private void Decide()
        {
            Vector2Int myCell = CellOf(transform.position);
            // Case où sera Goku (celle qu'il vise s'il est en train de marcher)
            Vector2Int playerCell = CellOf(player.OccupiedCell);
            Vector2Int delta = playerCell - myCell;
            int distance = Mathf.Abs(delta.x) + Mathf.Abs(delta.y);

            // Repérage à vol d'oiseau, quel que soit le niveau (Goku sur le pont au-dessus de lui est repéré).
            // Goku K.O. ou en vol : pas repéré, la poursuite en cours s'arrête (il reprend sa promenade)
            bool playerHidden = (playerHealth != null && playerHealth.IsDead) || player.IsFlying;
            if (!isChasing && (alwaysChases || distance <= detectionRange) && !playerHidden)
            {
                StartChase();
                // Mis en pause au repérage par un autre composant : rien d'autre à décider
                if (IsPaused)
                    return;
            }
            else if (isChasing && ((!alwaysChases && distance > giveUpRange) || playerHidden))
                StopChase();

            if (!isChasing)
            {
                Wander(myCell);
                return;
            }

            bool sameLevel = player.Level == level;
            Vector2 towardPlayer = new Vector2(System.Math.Sign(delta.x), System.Math.Sign(delta.y));
            // Direction principale vers Goku (pour se tourner quand il n'est pas aligné)
            Vector2 mainTowardPlayer = Mathf.Abs(delta.x) >= Mathf.Abs(delta.y) ? new Vector2(towardPlayer.x, 0f) : new Vector2(0f, towardPlayer.y);

            // Corps à corps dont l'attaque spéciale est prête et veut de la distance (Kamehameha de Cell) : il se comporte
            // comme un tireur (s'écarte, se place aligné) jusqu'à la lancer ; place pas trouvée à temps : remise à plus tard
            bool repositioning = combatStyle == CombatStyle.Melee && !HoldsFire && special != null && special.WantsFiringSpot
                && special.IsReady && sameLevel;
            if (repositioning)
            {
                if (repositionStart < 0f)
                    repositionStart = Time.time;
                else if (Time.time - repositionStart > special.MaxRepositionTime)
                {
                    special.Postpone();
                    repositioning = false;
                    repositionStart = -1f;
                }
            }
            else
                repositionStart = -1f;
            bool keepsDistance = combatStyle == CombatStyle.Ranged || repositioning || SideOnly;
            Vector2Int range = SideOnly ? Vector2Int.one : repositioning ? special.FiringRange : preferredRange;
            int rowOffset = repositioning && !SideOnly ? special.HorizontalRowOffset : 0;

            // Attaque spéciale (boss) prête et Goku à portée : elle passe avant le reste
            EnemySpecialAttack usable = Time.time >= nextAttackTime && !HoldsFire ? PickSpecial(delta, sameLevel) : null;
            if (usable != null)
            {
                Face(mainTowardPlayer);
                runningSpecial = usable;
                StartCoroutine(SpecialAttack());
                return;
            }

            // Sur la case voisine, au même niveau, sans mur entre eux : il se tourne vers Goku et frappe
            // (à distance : il recule d'abord s'il peut)
            if (!SideOnly && sameLevel && distance == 1 && CollisionMap.CanMoveOnLevel(transform.position, towardPlayer, level))
            {
                // Frappe au contact : coup prêt = il ne recule pas, sinon il fuirait sans jamais frapper en terrain ouvert
                bool strikesNow = strikesBeforeRetreat && !noMelee && Time.time >= nextAttackTime;
                // Même règle sans images de coup : il tire à bout portant (MajinShieldSoldier)
                bool shootsNow = strikesBeforeRetreat && noMelee && projectilePrefab != null && !HoldsFire
                    && Time.time >= nextRangedTime;
                if (keepsDistance && !strikesNow && !shootsNow && TryStepAway(myCell, playerCell))
                    return;
                Face(towardPlayer);
                if (shootsNow)
                    StartCoroutine(RangedAttack());
                else if (!noMelee && Time.time >= nextAttackTime)
                    StartCoroutine(MeleeAttack());
                return;
            }

            // Coup à longue portée (langue) : aligné, à portée, ligne dégagée → il frappe sans approcher
            if (meleeReach > 1 && !keepsDistance && sameLevel && (delta.x == 0 || delta.y == 0) && distance >= 2
                && distance <= meleeReach && HasClearShot(delta))
            {
                path.Clear();
                Face(towardPlayer);
                if (Time.time >= nextAttackTime)
                    StartCoroutine(MeleeAttack());
                return;
            }

            // Aligné avec Goku au même niveau, à distance, ligne dégagée : il tire (pause entre deux tirs respectée)
            if (projectilePrefab != null && !HoldsFire && sameLevel && (delta.x == 0 || delta.y == 0) && distance <= rangedRange
                && Time.time >= nextRangedTime && HasClearShot(delta))
            {
                Face(towardPlayer);
                StartCoroutine(RangedAttack());
                return;
            }

            // À distance, déjà bien placé (aligné, à bonne distance, ligne dégagée) : il attend son prochain tir, tourné vers Goku
            if (keepsDistance && sameLevel && IsAtFiringSpot(delta, range, rowOffset))
            {
                path.Clear();
                Face(towardPlayer);
                return;
            }

            // Chemin recalculé seulement si Goku a changé de case ou de niveau, ou si le chemin est fini
            // (au plus toutes les repathInterval secondes quand aucun chemin n'avance)
            bool targetChanged = playerCell != pathTargetCell || player.Level != pathTargetLevel || keepsDistance != pathKeepsDistance
                || SideOnly != pathSideOnly;
            if (targetChanged || (path.Count == 0 && Time.time >= nextRepathTime))
            {
                ForgetOldAvoidCells();
                // À distance : vers une place de tir ; aucune trouvée : il s'approche comme les autres
                if (!keepsDistance || !FindPathToFiringSpot(myCell, playerCell, range, rowOffset))
                    GridPathfinder.FindPathToNeighbor(myCell, level, playerCell, player.Level, searchRadius, maxSearchNodes, path, avoidCells);
                pathTargetCell = playerCell;
                pathTargetLevel = player.Level;
                pathKeepsDistance = keepsDistance;
                pathSideOnly = SideOnly;
                nextRepathTime = Time.time + repathInterval;
            }

            if (path.Count == 0)
            {
                // Aucun pas utile (déjà au plus près) : il attend, tourné vers Goku
                Face(Mathf.Abs(delta.x) >= Mathf.Abs(delta.y) ? new Vector2(towardPlayer.x, 0f) : new Vector2(0f, towardPlayer.y));
                return;
            }

            Vector2 step = path[0];
            Face(step);
            if (!CanMove(step))
            {
                OnStepBlocked(step);
                return;
            }

            path.RemoveAt(0);
            StartStep(step, moveSpeed * SpeedMultiplier);
        }

        // Places de tir : cases alignées avec Goku (même ligne ou colonne) à range (de ... à ...), ligne dégagée jusqu'à lui.
        // rowOffset : tir horizontal parti de la rangée au-dessus (Cell) → place à gauche / à droite une rangée sous Goku.
        // Les plus proches de l'ennemi sont essayées d'abord (maxFiringSpotsTried au plus) ; vrai si un chemin y mène
        private readonly List<Vector2Int> firingSpots = new List<Vector2Int>();
        private readonly List<Vector2Int> avoidWithPlayer = new List<Vector2Int>();
        private static readonly Vector2Int[] CardinalDirections = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

        private bool FindPathToFiringSpot(Vector2Int myCell, Vector2Int playerCell, Vector2Int range, int rowOffset)
        {
            firingSpots.Clear();
            for (int d = range.x; d <= range.y; d++)
            {
                foreach (Vector2Int dir in CardinalDirections)
                {
                    if (SideOnly && dir.x == 0)
                        continue;
                    // Départ du tir : rangée de Goku ; la place est rowOffset rangées plus bas pour un tir horizontal
                    Vector2Int shotStart = playerCell + dir * d;
                    Vector2Int spot = dir.y == 0 ? shotStart - new Vector2Int(0, rowOffset) : shotStart;
                    Vector3 shotCenter = new Vector3(shotStart.x + 0.5f, shotStart.y + 0.5f, 0f);
                    if (HasClearShotFrom(shotCenter, player.Level, playerCell - shotStart))
                        firingSpots.Add(spot);
                }
            }
            if (firingSpots.Count == 0)
                return false;

            firingSpots.Sort((a, b) => ManhattanDistance(a, myCell).CompareTo(ManhattanDistance(b, myCell)));

            // La case de Goku n'est jamais traversée
            avoidWithPlayer.Clear();
            avoidWithPlayer.AddRange(avoidCells);
            avoidWithPlayer.Add(playerCell);
            int tries = Mathf.Min(maxFiringSpotsTried, firingSpots.Count);
            for (int i = 0; i < tries; i++)
            {
                if (firingSpots[i] == myCell)
                {
                    path.Clear();
                    return true;
                }
                if (GridPathfinder.FindPathTo(myCell, level, firingSpots[i], searchRadius, maxSearchNodes, path, avoidWithPlayer))
                    return true;
            }
            path.Clear();
            return false;
        }

        private static int ManhattanDistance(Vector2Int a, Vector2Int b)
        {
            return Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);
        }

        // À distance, Goku au contact : un pas qui l'éloigne de Goku (le plus loin possible), si une case est libre
        private bool TryStepAway(Vector2Int myCell, Vector2Int playerCell)
        {
            int current = ManhattanDistance(myCell, playerCell);
            Vector2 best = Vector2.zero;
            int bestDistance = current;
            foreach (Vector2Int dir in CardinalDirections)
            {
                int newDistance = ManhattanDistance(myCell + dir, playerCell);
                if (newDistance <= bestDistance || !CanMove(dir))
                    continue;
                best = dir;
                bestDistance = newDistance;
            }
            if (best == Vector2.zero)
                return false;

            path.Clear();
            Face(best);
            StartStep(best, moveSpeed * SpeedMultiplier);
            return true;
        }

        // Pas du chemin impossible : le chemin est abandonné et recalculé dès que permis (repathInterval).
        // Mur ou sens unique : le chemin ne tient plus (ex. niveau changé). Objet sur la case (punching-ball, autre ennemi,
        // rocher) : la case est contournée pendant avoidDuration. Goku sur la case : on attend, il va bouger
        private void OnStepBlocked(Vector2 step)
        {
            Vector2Int blockedCell = CellOf(transform.position + (Vector3)step);
            bool wall = !CollisionMap.CanMoveOnLevel(transform.position, step, level);
            bool playerThere = blockedCell == CellOf(player.OccupiedCell) || blockedCell == CellOf(player.transform.position);
            if (!wall && playerThere)
                return;

            if (!wall)
            {
                int index = avoidCells.IndexOf(blockedCell);
                if (index < 0)
                {
                    avoidCells.Add(blockedCell);
                    avoidUntil.Add(Time.time + avoidDuration);
                }
                else
                {
                    avoidUntil[index] = Time.time + avoidDuration;
                }
            }
            path.Clear();
        }

        private void ForgetOldAvoidCells()
        {
            for (int i = avoidCells.Count - 1; i >= 0; i--)
            {
                if (Time.time >= avoidUntil[i])
                {
                    avoidCells.RemoveAt(i);
                    avoidUntil.RemoveAt(i);
                }
            }
        }

        private void StartChase()
        {
            isChasing = true;
            foreach (var s in specials)
                s.OnChaseStarted();
            ChaseStarted?.Invoke();
            // Le chemin de promenade (retour au départ) ne sert plus : calcul vers Goku dès cette décision
            path.Clear();
            pathTargetCell = new Vector2Int(int.MinValue, int.MinValue);
        }

        private void StopChase()
        {
            isChasing = false;
            path.Clear();
            wanderStepsLeft = 0;
            nextWanderTime = Time.time + Random.Range(wanderPause.x, wanderPause.y);
        }

        // Promenade autour du point de départ : petites marches de quelques pas dans une direction au hasard,
        // entrecoupées de pauses. Loin de chez lui (après une poursuite), il rentre par le plus court chemin.
        // Pas de calcul de chemin pendant la promenade, sauf pour rentrer : presque rien à calculer
        private void Wander(Vector2Int myCell)
        {
            if (Time.time < nextWanderTime)
                return;

            if (!IsNearHome(myCell))
            {
                if (path.Count == 0)
                {
                    ForgetOldAvoidCells();
                    GridPathfinder.FindPathTo(myCell, level, homeCell, searchRadius, maxSearchNodes, path, avoidCells);
                    if (path.Count == 0)
                    {
                        // Pas de chemin pour rentrer : il réessaiera plus tard
                        nextWanderTime = Time.time + repathInterval;
                        return;
                    }
                }

                Vector2 homeStep = path[0];
                Face(homeStep);
                if (!CanMove(homeStep))
                {
                    OnStepBlocked(homeStep);
                    // Nouveau calcul au plus tôt dans repathInterval
                    nextWanderTime = Time.time + repathInterval;
                    return;
                }
                path.RemoveAt(0);
                StartStep(homeStep, wanderSpeed);
                return;
            }
            path.Clear();

            // Fin d'une petite marche : pause, puis nouvelle direction au hasard
            if (wanderStepsLeft <= 0)
            {
                wanderStepsLeft = Random.Range(wanderSteps.x, wanderSteps.y + 1);
                wanderDirection = RandomDirection();
                nextWanderTime = Time.time + Random.Range(wanderPause.x, wanderPause.y);
                return;
            }

            // Pas qui sortirait de la zone de promenade, ou case bloquée : la marche s'arrête là
            Vector2Int next = myCell + Vector2Int.RoundToInt(wanderDirection);
            if (!IsNearHome(next) || !CanMove(wanderDirection))
            {
                wanderStepsLeft = 0;
                return;
            }

            wanderStepsLeft--;
            Face(wanderDirection);
            StartStep(wanderDirection, wanderSpeed);
        }

        private bool IsNearHome(Vector2Int cell)
        {
            return Mathf.Abs(cell.x - homeCell.x) <= wanderRadius && Mathf.Abs(cell.y - homeCell.y) <= wanderRadius;
        }

        private static Vector2 RandomDirection()
        {
            switch (Random.Range(0, 4))
            {
                case 0: return Vector2.up;
                case 1: return Vector2.down;
                case 2: return Vector2.left;
                default: return Vector2.right;
            }
        }

        private void StartStep(Vector2 direction, float speed)
        {
            moveTarget = transform.position + (Vector3)direction;
            currentSpeed = speed;
            isMoving = true;
        }

        // Même vérification que le joueur, plus la case de Goku
        private bool CanMove(Vector2 direction)
        {
            if (!CollisionMap.CanMoveOnLevel(transform.position, direction, level))
                return false;

            // Case de Goku, s'il y est au même niveau (sur le pont au-dessus, on passe dessous)
            Vector3 target = transform.position + (Vector3)direction;
            bool playerThere = CellOf(target) == CellOf(player.OccupiedCell) || CellOf(target) == CellOf(player.transform.position);
            int targetLevel = LevelMap.LevelAfterEntering(target, level);
            if (playerThere && player.Level == targetLevel)
                return false;

            // Case déjà visée (ou occupée) par un autre ennemi vivant, au même niveau
            Vector2Int targetCell = CellOf(target);
            if (IsReservedByOther(targetCell, targetLevel))
                return false;

            // Les autres objets qui bloquent, à son niveau (sauf son propre collider, déjà sur sa case)
            foreach (var hit in Physics2D.OverlapCircleAll(target, collisionCheckRadius, solidObjectsLayer))
            {
                if (!hit.transform.IsChildOf(transform) && HeightLevel.IsOnLevel(hit, level))
                    return false;
            }
            return true;
        }

        // Attaque en cours coupée ; pas en cours : il finit sur la case visée (son collider y est déjà), pour rester sur une case
        private void Freeze()
        {
            StopAllCoroutines();
            isAttacking = false;
            isSpecialAttacking = false;
            // Coup ou tir coupé en route : pas de déclencheur resté armé qui le relancerait à la reprise
            animator.ResetTrigger(AttackTrigger);
            animator.ResetTrigger(RangedAttackTrigger);
            if (isMoving)
            {
                transform.position = moveTarget;
                isMoving = false;
                int newLevel = LevelMap.LevelAfterEntering(moveTarget, level);
                if (newLevel != level)
                    SetLevel(newLevel);
            }
        }

        private void Advance(float distance)
        {
            transform.position = Vector3.MoveTowards(transform.position, moveTarget, distance);
            if (transform.position != moveTarget)
                return;

            isMoving = false;
            int newLevel = LevelMap.LevelAfterEntering(moveTarget, level);
            if (newLevel != level)
                SetLevel(newLevel);
        }

        // Coup au corps à corps sur la case devant
        private IEnumerator MeleeAttack()
        {
            yield return PlayAttack(AttackTrigger, meleeHitTime, () =>
            {
                // Goku n'est touché que s'il est encore sur la case visée : s'éloigner à temps esquive le coup
                if (player.Level == level && IsInMeleeReach(CellOf(player.transform.position)))
                {
                    KiDrain.Hit(playerHealth, meleeDamage * DamageMultiplier, kiDrainRatio);
                    MeleeHitPlayer?.Invoke(playerHealth);
                }
            });
            nextAttackTime = Time.time + attackCooldown;
            MeleeAttackDone?.Invoke();
        }

        // Goku sur la case visée, ou (meleeReach > 1) plus loin dans la direction regardée, ligne dégagée
        private bool IsInMeleeReach(Vector2Int playerCell)
        {
            Vector2Int delta = playerCell - CellOf(transform.position);
            Vector2Int dir = new Vector2Int(Mathf.RoundToInt(facing.x), Mathf.RoundToInt(facing.y));
            for (int d = 1; d <= meleeReach; d++)
            {
                if (delta == dir * d)
                    return d == 1 || HasClearShot(delta);
            }
            return false;
        }

        // Tir droit devant (le projectile touche Goku par son collider, layer Player)
        private IEnumerator RangedAttack()
        {
            yield return PlayAttack(RangedAttackTrigger, rangedHitTime, () =>
            {
                Vector3 spawnPos = transform.position + (Vector3)(facing * projectileSpawnOffset);
                Projectile projectile = Instantiate(projectilePrefab, spawnPos, Quaternion.identity);
                projectile.Owner = transform;
                projectile.damage *= DamageMultiplier;
                // Tir à tête chercheuse (roquette du Henchman) : suit Goku
                if (projectile.homesOnPlayer)
                {
                    var player = GameObject.FindWithTag("Player");
                    if (player != null)
                        projectile.HomingTarget = player.transform;
                }
                projectile.Launch(facing, level);
            });
            nextRangedTime = Time.time + rangedCooldown;
            // Pas de coup au corps à corps juste après un tir
            nextAttackTime = Mathf.Max(nextAttackTime, Time.time + attackCooldown);
        }

        // Une attaque spéciale prête et utilisable, au hasard s'il y en a plusieurs (null = aucune)
        private EnemySpecialAttack PickSpecial(Vector2Int delta, bool sameLevel)
        {
            EnemySpecialAttack picked = null;
            int count = 0;
            foreach (var s in specials)
            {
                if (s == null || !s.enabled || !s.IsReady || !s.CanUse(delta, sameLevel))
                    continue;
                count++;
                if (Random.Range(0, count) == 0)
                    picked = s;
            }
            return picked;
        }

        // Attaque spéciale du boss (composant EnemySpecialAttack) ; pas de coup juste après
        private IEnumerator SpecialAttack()
        {
            isAttacking = true;
            isSpecialAttacking = true;
            yield return runningSpecial.Run(this);
            isAttacking = false;
            isSpecialAttacking = false;
            if (!runningSpecial.ChainsIntoMelee)
                nextAttackTime = Mathf.Max(nextAttackTime, Time.time + attackCooldown);
        }

        // Même logique que le joueur : on attend l'entrée dans l'état taggé "Attack", puis sa fin ;
        // action est appelée une fois quand l'animation atteint actionTime
        private IEnumerator PlayAttack(int trigger, float actionTime, System.Action action)
        {
            isAttacking = true;
            animator.SetTrigger(trigger);

            float timeout = 0.5f;
            while (!IsInAttackState() && timeout > 0f)
            {
                timeout -= Time.deltaTime;
                yield return null;
            }

            while (IsInAttackState() && animator.GetCurrentAnimatorStateInfo(0).normalizedTime < 1f)
            {
                if (action != null && animator.GetCurrentAnimatorStateInfo(0).normalizedTime >= actionTime)
                {
                    action();
                    action = null;
                }
                yield return null;
            }

            animator.ResetTrigger(trigger);
            isAttacking = false;
        }

        // Rien entre l'ennemi et Goku (aligné) : ni côté bloqué sur les calques de collision, ni objet qui bloque.
        // Public : lu aussi par les attaques spéciales (EnemyBeam)
        public bool HasClearShot(Vector2Int delta)
        {
            return HasClearShotFrom(transform.position, level, delta);
        }

        // Tir horizontal parti de rowOffset rangées au-dessus (delta : case de Goku moins case de l'ennemi)
        public bool HasClearShotFromRow(Vector2Int delta, int rowOffset)
        {
            return HasClearShotFrom(transform.position + Vector3.up * rowOffset, level, delta - new Vector2Int(0, rowOffset));
        }

        // --- Utilisés par les attaques spéciales qui déplacent l'ennemi elles-mêmes (charge de Cell semi-parfait) ---

        // Un pas possible depuis from (calques de collision, autres ennemis, objets qui bloquent ; Goku non compris)
        public bool CanDashStep(Vector3 from, Vector2 direction, int fromLevel)
        {
            if (!CollisionMap.CanMoveOnLevel(from, direction, fromLevel))
                return false;
            Vector3 target = from + (Vector3)direction;
            int targetLevel = LevelMap.LevelAfterEntering(target, fromLevel);
            return IsCellFree(target, targetLevel);
        }

        // Case libre pour s'y poser à ce niveau : ni réservée par un autre ennemi, ni occupée par un objet qui bloque
        // (Goku non compris : à tester à part avec IsPlayerAt)
        public bool IsCellFree(Vector3 cell, int cellLevel)
        {
            if (IsReservedByOther(CellOf(cell), cellLevel))
                return false;
            foreach (var hit in Physics2D.OverlapCircleAll(cell, collisionCheckRadius, solidObjectsLayer))
            {
                if (!hit.transform.IsChildOf(transform) && HeightLevel.IsOnLevel(hit, cellLevel))
                    return false;
            }
            return true;
        }

        // Case déjà visée (ou occupée) par un autre ennemi vivant au sol, à ce niveau
        private bool IsReservedByOther(Vector2Int cell, int cellLevel)
        {
            foreach (var other in Active)
            {
                if (other != this && !other.health.IsDead &&other.level == cellLevel && CellOf(other.moveTarget) == cell)
                    return true;
            }
            return false;
        }

        // Goku sur cette case (ou en train d'y entrer), à ce niveau
        public bool IsPlayerAt(Vector3 cell, int cellLevel)
        {
            if (player == null || player.Level != cellLevel)
                return false;
            Vector2Int target = CellOf(cell);
            return CellOf(player.OccupiedCell) == target || CellOf(player.transform.position) == target;
        }

        // Case de Goku moins celle de l'ennemi, et même niveau ; faux si Goku n'est pas là
        public bool TryGetPlayerDelta(out Vector2Int delta, out bool sameLevel)
        {
            delta = Vector2Int.zero;
            sameLevel = false;
            if (player == null)
                return false;
            delta = CellOf(player.OccupiedCell) - CellOf(transform.position);
            sameLevel = player.Level == level;
            return true;
        }

        // Coup porté à Goku par une attaque spéciale (bonus de rage compris, sauf applyMultiplier faux :
        // piqué du faucon, dont FleeAndStrike change le multiplicateur pour ses coups)
        public void HitPlayer(float damage, bool applyMultiplier = true)
        {
            KiDrain.Hit(playerHealth, applyMultiplier ? damage * DamageMultiplier : damage, kiDrainRatio);
        }

        // Déplacement fait par l'attaque spéciale : position affichée et case visée (collider, réservation)
        public void MoveDuringSpecial(Vector3 position, Vector3 targetCell)
        {
            transform.position = position;
            moveTarget = targetCell;
        }

        // Fin (ou interruption) d'un déplacement d'attaque spéciale : posé sur la case visée, niveau à jour
        public void SnapToTargetCell()
        {
            transform.position = moveTarget;
            int newLevel = LevelMap.LevelAfterEntering(moveTarget, level);
            if (newLevel != level)
                SetLevel(newLevel);
        }

        // Bien placé pour tirer : même colonne, ou à gauche / à droite rowOffset rangées sous Goku, à range, ligne dégagée
        private bool IsAtFiringSpot(Vector2Int delta, Vector2Int range, int rowOffset)
        {
            if (SideOnly)
                return delta.y == 0 && Mathf.Abs(delta.x) == 1 && HasClearShot(delta);
            if (delta.x == 0)
                return Mathf.Abs(delta.y) >= range.x && Mathf.Abs(delta.y) <= range.y && HasClearShot(delta);
            if (delta.y == rowOffset)
                return Mathf.Abs(delta.x) >= range.x && Mathf.Abs(delta.x) <= range.y && HasClearShotFromRow(delta, rowOffset);
            return false;
        }

        // Même test depuis une autre case (place de tir envisagée)
        private bool HasClearShotFrom(Vector3 start, int startLevel, Vector2Int delta)
        {
            Vector2 direction = new Vector2(System.Math.Sign(delta.x), System.Math.Sign(delta.y));
            int distance = Mathf.Abs(delta.x) + Mathf.Abs(delta.y);
            Vector3 cell = start;
            int cellLevel = startLevel;
            for (int i = 0; i < distance; i++)
            {
                if (!CollisionMap.CanTechniquePass(cell, direction, cellLevel))
                    return false;
                cell += (Vector3)direction;
                cellLevel = LevelMap.LevelAfterEntering(cell, cellLevel);
                // Case de Goku atteinte : le reste ne compte pas. Son propre collider ne bloque pas
                // (place envisagée derrière lui : il n'y sera plus quand il tirera)
                if (i < distance - 1 && BlocksShot(cell, cellLevel))
                    return false;
            }
            return true;
        }

        private bool BlocksShot(Vector3 cell, int cellLevel)
        {
            foreach (var hit in Physics2D.OverlapCircleAll(cell, collisionCheckRadius, solidObjectsLayer))
            {
                if (!hit.transform.IsChildOf(transform) && HeightLevel.IsOnLevel(hit, cellLevel))
                    return true;
            }
            return false;
        }

        private bool IsInAttackState()
        {
            return animator.GetCurrentAnimatorStateInfo(0).IsTag("Attack");
        }

        private void Face(Vector2 direction)
        {
            facing = direction;
            animator.SetFloat(MoveX, direction.x);
            animator.SetFloat(MoveY, direction.y);
        }

        private static Vector2Int CellOf(Vector3 world)
        {
            return new Vector2Int(Mathf.FloorToInt(world.x), Mathf.FloorToInt(world.y));
        }
    }
}

using System.Collections;
using DBZ.Combat;
using DBZ.World;
using UnityEngine;

namespace DBZ.Enemies
{
    // Piqué du faucon (2026-12-01, demande util.) : pendant la phase d'attaque de FleeAndStrike, le faucon se place
    // aligné avec Goku (Firing Range), se fige un court instant ailes armées (colonne 5), puis fonce très vite sur lui
    // (colonne 6, images rémanentes, comme la charge de Cell semi-parfait).
    // Touché : dégâts, Goku ne bouge pas ; le faucon le traverse (par-dessus lui à l'écran) et continue tout droit
    // passThroughCells cases (2026-12-01, demande util.) ; case derrière Goku bloquée : il frappe devant lui et repart
    // dans le sens inverse (images de vol tournées vers l'arrière) sur returnCells cases. Raté : il continue tout droit jusqu'à overshootCells cases après
    // la place de Goku (ou un obstacle). Dans les deux cas, la fuite reprend ensuite.
    // L'Animator est coupé pendant l'attaque (images posées par ce script), rendu à la fin.
    public class HawkDive : EnemySpecialAttack
    {
        [Header("Images (rangée entière de la planche : col. 0-4 vol, 5 ailes armées, 6 piqué)")]
        [SerializeField] private Sprite[] spritesUp = new Sprite[7];
        [SerializeField] private Sprite[] spritesDown = new Sprite[7];
        [SerializeField] private Sprite[] spritesLeft = new Sprite[7];
        [SerializeField] private Sprite[] spritesRight = new Sprite[7];
        [Tooltip("Colonne de l'annonce (ailes armées)")]
        [SerializeField] private int windupColumn = 5;
        [Tooltip("Colonne du piqué")]
        [SerializeField] private int diveColumn = 6;
        [Tooltip("Nombre de colonnes de vol (0 à n − 1), jouées pendant le retour")]
        [SerializeField] private int flightColumns = 5;
        [Tooltip("Images de vol par seconde pendant le retour")]
        [SerializeField] private float flightFramesPerSecond = 10f;
        [Tooltip("Colonne du rebond après une frappe (2026-12-16, planche util. : col. 7) : image fixe, toujours tourné vers Goku "
            + "pendant qu'il recule. -1 = ancien retour (se retourne et repart en battant des ailes)")]
        [SerializeField] private int returnColumn = 7;

        [Header("Piqué")]
        [Tooltip("Distance minimale de Goku pour piquer, en cases (la portée maximale est Range)")]
        [SerializeField] private int minDistance = 2;
        [Tooltip("Durée de l'annonce (figé sur la colonne 5), en secondes")]
        [SerializeField] private float windupDuration = 0.15f;
        [Tooltip("Vitesse du piqué et du retour, en cases par seconde")]
        [SerializeField] private float diveCellsPerSecond = 16f;
        [Tooltip("Dégâts du piqué")]
        [SerializeField] private float damage = 8f;
        [Tooltip("Raté : cases parcourues après la place de Goku avant de s'arrêter")]
        [SerializeField] private int overshootCells = 3;
        [Tooltip("Touché : le faucon traverse Goku et continue tout droit (2026-12-01, demande util.)")]
        [SerializeField] private bool passesThrough = true;
        [Tooltip("Traversée : cases parcourues après la case de Goku")]
        [SerializeField] private int passThroughCells = 3;
        [Tooltip("Pendant le piqué, ordre d'affichage + … (passe par-dessus Goku)")]
        [SerializeField] private int diveSortingBoost = 2;
        [Tooltip("Touché sans pouvoir traverser (case derrière Goku bloquée) : cases parcourues dans le sens inverse")]
        [SerializeField] private int returnCells = 3;

        [Header("Images rémanentes")]
        [Tooltip("Une copie toutes les … cases parcourues")]
        [SerializeField] private float afterimageSpacing = 0.5f;
        [SerializeField, Range(0f, 1f)] private float afterimageAlpha = 0.5f;
        [Tooltip("Durée d'effacement d'une copie, en secondes")]
        [SerializeField] private float afterimageFade = 0.15f;

        private static readonly int IdleState = Animator.StringToHash("Idle");
        private static readonly int MoveX = Animator.StringToHash("moveX");
        private static readonly int MoveY = Animator.StringToHash("moveY");

        private EnemyController controller;
        private FleeAndStrike fleeAndStrike;
        private Health health;
        private SpriteRenderer spriteRenderer;
        private Animator animator;
        private bool running;
        private bool aborted;
        private Vector2 lastDirection;
        private int lastTickFrame;
        private float flightTime;
        private int baseSortingOrder;

        private void Awake()
        {
            controller = GetComponent<EnemyController>();
            fleeAndStrike = GetComponent<FleeAndStrike>();
            health = GetComponent<Health>();
            spriteRenderer = GetComponent<SpriteRenderer>();
            animator = GetComponent<Animator>();
        }

        // Seulement pendant la phase d'attaque ; Goku aligné, même niveau, à bonne distance, chemin libre jusqu'à lui
        public override bool CanUse(Vector2Int delta, bool sameLevel)
        {
            if (fleeAndStrike != null && !fleeAndStrike.IsAttacking)
                return false;
            if (!sameLevel || (delta.x != 0 && delta.y != 0))
                return false;
            int distance = Mathf.Abs(delta.x) + Mathf.Abs(delta.y);
            if (distance < minDistance || distance > range)
                return false;
            Vector2 direction = new Vector2(System.Math.Sign(delta.x), System.Math.Sign(delta.y));
            return FreeCells(direction, distance - 1) >= distance - 1;
        }

        private int FreeCells(Vector2 direction, int max)
        {
            Vector3 cell = transform.position;
            int cellLevel = controller.Level;
            int count = 0;
            while (count < max && controller.CanDashStep(cell, direction, cellLevel))
            {
                cell += (Vector3)direction;
                cellLevel = LevelMap.LevelAfterEntering(cell, cellLevel);
                count++;
            }
            return count;
        }

        protected override IEnumerator Perform(EnemyController owner)
        {
            running = true;
            aborted = false;
            baseSortingOrder = spriteRenderer.sortingOrder;
            Tick();
            animator.enabled = false;

            // Direction : vers Goku (aligné, vérifié par CanUse), sinon celle regardée
            Vector2 direction = owner.Facing;
            int targetDistance = range;
            if (owner.TryGetPlayerDelta(out Vector2Int delta, out _) && (delta.x == 0 || delta.y == 0) && delta != Vector2Int.zero)
            {
                direction = new Vector2(System.Math.Sign(delta.x), System.Math.Sign(delta.y));
                targetDistance = Mathf.Abs(delta.x) + Mathf.Abs(delta.y);
            }
            lastDirection = direction;

            // Annonce : ailes armées
            SetSprite(SpritesFor(direction), windupColumn);
            float wait = 0f;
            while (wait < windupDuration)
            {
                if (IsDead()) { Abort(); yield break; }
                Tick();
                wait += Time.deltaTime;
                yield return null;
            }

            // Piqué jusqu'à Goku (traversé si possible), ou jusqu'à overshootCells cases après sa place
            // hit[0] : Goku touché ; hit[1] : touché sans pouvoir le traverser (case derrière lui bloquée)
            bool[] hit = { false, false };
            yield return Move(owner, direction, targetDistance + overshootCells, true, hit);
            if (aborted)
                yield break;

            // Touché sans traverser : il repart dans le sens inverse
            if (hit[1])
            {
                Vector2 back = -direction;
                // Rebond : il recule en restant tourné vers Goku (image returnColumn) ; sans elle, il se retourne et repart
                bool rebounds = HasColumn(SpritesFor(direction), returnColumn);
                Vector2 face = rebounds ? direction : back;
                lastDirection = face;
                flightTime = 0f;
                yield return Move(owner, back, returnCells, false, hit, face);
                if (aborted)
                    yield break;
            }
            Cleanup(true);
            fleeAndStrike?.DiveDone();
        }

        // Traversée possible : la case de Goku et celle juste derrière lui sont franchissables (Goku non compris)
        private bool CanPassThrough(EnemyController owner, Vector3 from, Vector2 direction)
        {
            if (!passesThrough || !owner.CanDashStep(from, direction, owner.Level))
                return false;
            Vector3 playerCell = from + (Vector3)direction;
            return owner.CanDashStep(playerCell, direction, LevelMap.LevelAfterEntering(playerCell, owner.Level));
        }

        // Déplacement case par case à la vitesse du piqué. strikes : Goku sur la case suivante = frappé ; traversée
        // possible → il passe à travers et continue passThroughCells cases après lui, sinon arrêt devant (hit[1])
        private IEnumerator Move(EnemyController owner, Vector2 direction, int maxCells, bool strikes, bool[] hit)
        {
            return Move(owner, direction, maxCells, strikes, hit, direction);
        }

        // face : direction des images (rebond : tourné vers Goku pendant qu'il recule)
        private IEnumerator Move(EnemyController owner, Vector2 direction, int maxCells, bool strikes, bool[] hit, Vector2 face)
        {
            Sprite[] sprites = SpritesFor(face);
            bool rebound = !strikes && face != direction && HasColumn(sprites, returnColumn);
            if (rebound)
                SetSprite(sprites, returnColumn);
            if (strikes)
            {
                SetSprite(sprites, diveColumn);
                // Pendant le piqué, le faucon passe par-dessus Goku (choix util.)
                spriteRenderer.sortingOrder = baseSortingOrder + diveSortingBoost;
            }
            Vector3 current = transform.position;
            float sinceAfterimage = 0f;
            int cells = 0;
            while (cells < maxCells)
            {
                Vector3 next = current + (Vector3)direction;
                if (owner.IsPlayerAt(next, owner.Level))
                {
                    if (!strikes || hit[0])
                    {
                        // Retour, ou Goku encore devant après l'avoir traversé : ne le retraverse pas
                        if (!strikes)
                            yield break;
                    }
                    else if (CanPassThrough(owner, current, direction))
                    {
                        owner.HitPlayer(damage, false);
                        hit[0] = true;
                        maxCells = cells + 1 + passThroughCells;
                    }
                    else
                    {
                        owner.HitPlayer(damage, false);
                        hit[0] = true;
                        hit[1] = true;
                        yield break;
                    }
                }
                if (!owner.CanDashStep(current, direction, owner.Level))
                    yield break;
                owner.MoveDuringSpecial(transform.position, next);
                while (transform.position != next)
                {
                    if (IsDead()) { Abort(); yield break; }
                    // Goku entré sur la case visée pendant le trajet : traversé si possible, sinon le faucon revient
                    // sur sa case et s'arrête devant lui
                    if (strikes && !hit[0] && owner.IsPlayerAt(next, owner.Level))
                    {
                        owner.HitPlayer(damage, false);
                        hit[0] = true;
                        if (CanPassThrough(owner, current, direction))
                            maxCells = cells + 1 + passThroughCells;
                        else
                        {
                            owner.MoveDuringSpecial(current, current);
                            owner.SnapToTargetCell();
                            hit[1] = true;
                            yield break;
                        }
                    }
                    float step = diveCellsPerSecond * Time.deltaTime;
                    Vector3 position = Vector3.MoveTowards(transform.position, next, step);
                    sinceAfterimage += Vector3.Distance(position, transform.position);
                    owner.MoveDuringSpecial(position, next);
                    if (!strikes && !rebound)
                    {
                        flightTime += Time.deltaTime;
                        int frame = Mathf.FloorToInt(flightTime * flightFramesPerSecond) % Mathf.Max(1, flightColumns);
                        SetSprite(sprites, frame);
                    }
                    while (sinceAfterimage >= afterimageSpacing)
                    {
                        sinceAfterimage -= afterimageSpacing;
                        SpawnAfterimage(position - (Vector3)(direction * sinceAfterimage));
                    }
                    Tick();
                    yield return null;
                }
                owner.SnapToTargetCell();
                current = next;
                cells++;
            }
        }

        private void Abort()
        {
            aborted = true;
            Cleanup(false);
        }

        // Coroutine coupée de l'extérieur (ballon, étourdissement) : tout est remis en ordre à l'image suivante
        private void LateUpdate()
        {
            if (running && lastTickFrame < Time.frameCount - 1)
            {
                controller.SnapToTargetCell();
                Cleanup(!IsDead());
            }
        }

        private void OnDisable()
        {
            if (running)
                Cleanup(false);
        }

        private void Tick() => lastTickFrame = Time.frameCount;

        private bool IsDead() => health == null || health.IsDead;

        private void Cleanup(bool restoreAnimator)
        {
            running = false;
            if (spriteRenderer != null)
                spriteRenderer.sortingOrder = baseSortingOrder;
            if (restoreAnimator && animator != null)
            {
                animator.enabled = true;
                if (lastDirection != Vector2.zero)
                {
                    animator.SetFloat(MoveX, lastDirection.x);
                    animator.SetFloat(MoveY, lastDirection.y);
                }
                animator.Play(IdleState, 0, 0f);
            }
        }

        private static bool HasColumn(Sprite[] sprites, int column)
        {
            return column >= 0 && sprites != null && column < sprites.Length && sprites[column] != null;
        }

        private Sprite[] SpritesFor(Vector2 direction)
        {
            if (direction.y > 0.5f) return spritesUp;
            if (direction.y < -0.5f) return spritesDown;
            return direction.x < 0f ? spritesLeft : spritesRight;
        }

        private void SetSprite(Sprite[] sprites, int index)
        {
            if (sprites != null && index >= 0 && index < sprites.Length && sprites[index] != null)
                spriteRenderer.sprite = sprites[index];
        }

        // Copie du faucon à cet endroit, qui s'efface (effet de vitesse)
        // Copie qui s'efface seule (AfterimageFade) : reste propre même si l'ennemi meurt pendant le fondu
        private void SpawnAfterimage(Vector3 position)
        {
            AfterimageFade.Spawn(spriteRenderer, position, afterimageAlpha, afterimageFade, "DiveAfterimage");
        }
    }
}

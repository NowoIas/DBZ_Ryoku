using System.Collections.Generic;
using DBZ.World;
using UnityEngine;

namespace DBZ.Combat
{
    // Big Bang (Vegeta, touche R) : la boule grossit sur la case devant le joueur (chargeFrames, une fois),
    // puis loopFrames alternent tant que la touche est tenue. Au relâchement, même pendant la charge, elle part tout droit,
    // lentement, en gardant l'image affichée à ce moment-là.
    // Elle est large de 3 cases (sa case et une de chaque côté), ou d'une seule si relâchée avant fullWidthFromFrame : elle explose sur le premier ennemi, cible ou Destructible
    // de cette largeur, ou contre un mur (calques de collision, sur sa ligne centrale), et frappe tout sur les 3 cases.
    // Au bout de sa portée, elle disparaît sans exploser
    [RequireComponent(typeof(SpriteRenderer))]
    public class BigBangBall : ChargedTechnique
    {
        [Header("Images")]
        [Tooltip("Images du chargement, jouées une fois")]
        [SerializeField] private Sprite[] chargeFrames = new Sprite[7];
        [Min(0.1f)]
        [SerializeField] private float chargeFramesPerSecond = 10f;
        [Tooltip("Images de la boule chargée, en boucle tant que la touche est tenue")]
        [SerializeField] private Sprite[] loopFrames = new Sprite[3];
        [Min(0.1f)]
        [SerializeField] private float loopFramesPerSecond = 8f;

        [Header("Trajet")]
        [Tooltip("Vitesse, en cases par seconde")]
        [Min(0.1f)]
        [SerializeField] private float cellsPerSecond = 3f;
        [Tooltip("Portée en cases, depuis la case devant le joueur")]
        [Min(0)]
        [SerializeField] private int maxDistance = 5;

        [Header("Dégâts")]
        [SerializeField] private float damage = 50f;
        public override float Damage => damage;
        public override string AreaText => "3 CASES DE LARGE";
        [Tooltip("Cases touchées de chaque côté de la ligne du tir : 1 = 3 cases de large")]
        [Min(0)]
        [SerializeField] private int halfWidth = 1;
        [Tooltip("Image (numéro dans le chargement puis la boucle, depuis 0) à partir de laquelle la boule a toute sa largeur ; "
                 + "relâchée avant, elle ne touche que la case de sa ligne")]
        [Min(0)]
        [SerializeField] private int fullWidthFromFrame = 5;
        [Tooltip("Layer(s) touchés : cibles, ennemis, Destructibles")]
        [SerializeField] private LayerMask hitLayers;
        [SerializeField] private float hitRadius = 0.3f;
        [SerializeField] private bool canDestroyObstacles = true;
        [Tooltip("Explosion quand une seule case est touchée (sur la cible, à la hauteur de son corps), contre un mur "
            + "(case centrale) ou avec la petite boule (big_bang_impact_single)")]
        [SerializeField] private OneShotEffect impactPrefab;
        [Tooltip("Explosion quand plusieurs cases sont touchées, centrée sur la case du milieu (big_bang_impact_multi) ; "
            + "vide = l'effet ci-dessus sur chaque case touchée")]
        [SerializeField] private OneShotEffect multiImpactPrefab;

        [Header("Eau (WaterRipples, shader des tilemaps)")]
        [Tooltip("La boule laisse un sillage en V sur l'eau qu'elle survole, et des anneaux quand elle explose")]
        [SerializeField] private bool makesWaterRipples = true;
        [Tooltip("Distance entre la ligne du tir et le départ du sillage, en pixels : le bord de la petite boule, puis de la grosse")]
        [SerializeField] private float wakeStartPixelsSmall = 10f;
        [SerializeField] private float wakeStartPixelsFull = 28f;
        [Tooltip("Écartement du sillage au-delà du bord de la boule, en pixels, et sa durée en secondes")]
        [SerializeField] private float wakeSpreadPixels = 30f;
        [SerializeField] private float wakeDuration = 1.2f;
        [Tooltip("Explosion : distance maximale des anneaux depuis le centre, en pixels (grosse boule ; petite : 70 %), et durée en secondes")]
        [SerializeField] private float ringMaxPixels = 80f;
        [SerializeField] private float ringDuration = 1.2f;

        [Header("Terre (WaterRipples, shader des tilemaps)")]
        [Tooltip("L'explosion laisse une tache brûlée ronde sur le sol (pas sur l'eau ; rien si la boule s'éteint au bout de sa portée)")]
        [SerializeField] private bool scorchesGround = true;
        [Tooltip("Rayon de la tache, en pixels (grosse boule ; petite : la moitié)")]
        [Min(1f)]
        [SerializeField] private float scorchRadiusPixels = 40f;
        [Tooltip("Durée avant que la tache soit effacée, en secondes")]
        [Min(0.1f)]
        [SerializeField] private float scorchDuration = 3f;

        [Header("Trace au sol (pixelfx impacts/bigbang-trail-tile)")]
        [Tooltip("Coché : la boule laisse une trace au sol, posée case par case (pas sur l'eau, la montagne ni les cases pleines ; niveau du sol seulement)")]
        [SerializeField] private bool showsTrail = true;
        [Tooltip("Rangée du milieu : trace brûlée fine (big_bang_trail_centre), les variantes à la suite")]
        [SerializeField] private Sprite[] trailCentreFrames = new Sprite[0];
        [Tooltip("Rangées de côté (grosse boule seulement) : poussière, dessinées pour un tir vers la droite (big_bang_trail_haut / _bas)")]
        [SerializeField] private Sprite[] trailUpFrames = new Sprite[0];
        [SerializeField] private Sprite[] trailDownFrames = new Sprite[0];
        [Tooltip("Nombre de variantes dans chaque liste (tirée au hasard pour chaque morceau)")]
        [Min(1)]
        [SerializeField] private int trailVariants = 3;
        [Min(1f)]
        [SerializeField] private float trailFramesPerSecond = 20f;
        [Tooltip("Tir gauche / droite : trace posée tant de pixels sous la ligne du tir (0 = centrée sur la boule)")]
        [SerializeField] private float trailDropPixels = 0f;
        [SerializeField] private string trailSortingLayer = "background";
        [SerializeField] private int trailSortingOrder = 5;

        [Header("Affichage")]
        [SerializeField] private string sortingLayerName = "player";
        // Rang des techniques dans la tranche du niveau (LevelMap.SortingOrdersPerLevel)
        [SerializeField] private int sortingRank = 1;

        private SpriteRenderer ballRenderer;
        private Vector2 direction;
        // Centre de la case devant le joueur (rangée 0) et niveau de hauteur de la rangée actuelle
        private Vector2 start;
        private int level;
        private float age;
        private bool isReleased;
        // Numéro de l'image affichée (chargement puis boucle) et largeur retenue au relâchement
        private int displayedFrame;
        private int activeHalfWidth;
        // Distance parcourue depuis la rangée 0, en cases, et dernière rangée vérifiée
        private float traveled;
        private int row;
        // Prochain morceau de trace au sol (une case chacun, depuis le centre de la rangée 0)
        private int nextTrailPiece;

        public override void Begin(Vector2 playerCellCenter, Vector2 dir, int playerLevel)
        {
            ballRenderer = GetComponent<SpriteRenderer>();
            ballRenderer.sortingLayerName = sortingLayerName;
            direction = dir;
            start = playerCellCenter + dir;
            transform.position = start;
            SetLevel(playerLevel);
            if (chargeFrames.Length > 0 && chargeFrames[0] != null)
                ballRenderer.sprite = chargeFrames[0];
        }

        // Part tout de suite, chargée ou non, avec l'image affichée
        public override void Release()
        {
            isReleased = true;
            // Petite boule (avant fullWidthFromFrame) : une seule case de large
            activeHalfWidth = displayedFrame >= fullWidthFromFrame ? halfWidth : 0;
            // Rangée 0 : un mur juste devant le joueur, ou une cible déjà dans la boule
            Vector2 playerCell = start - direction;
            if (!CollisionMap.CanTechniquePass(playerCell, direction, level))
            {
                Explode(0, true);
                return;
            }
            SetLevel(LevelMap.LevelAfterEntering(start, level));
            if (HasTargetInRow(0))
                Explode(0, false);
        }

        public override void Cancel()
        {
            Destroy(gameObject);
        }

        private void Update()
        {
            if (!isReleased)
            {
                Animate();
                return;
            }

            traveled = Mathf.Min(traveled + cellsPerSecond * Time.deltaTime, maxDistance);
            transform.position = Snap(start + direction * traveled);
            if (makesWaterRipples)
            {
                float wakeStart = activeHalfWidth > 0 ? wakeStartPixelsFull : wakeStartPixelsSmall;
                WaterRipples.SetProjectile(this, start, transform.position, wakeStart, wakeStart + wakeSpreadPixels, wakeDuration);
            }
            // Trace au sol : un morceau par case dès que le centre de la boule en atteint le bord
            while (showsTrail && nextTrailPiece < maxDistance && nextTrailPiece <= traveled)
            {
                SpawnTrailPiece(nextTrailPiece);
                nextTrailPiece++;
            }

            // La boule entre dans une rangée quand son centre en passe la moitié
            int reached = Mathf.Min(Mathf.FloorToInt(traveled + 0.5f), maxDistance);
            while (row < reached)
            {
                if (!CollisionMap.CanTechniquePass(RowCenter(row), direction, level))
                {
                    Explode(row, true);
                    return;
                }
                row++;
                // Rangée quittée revérifiée : un ennemi qui marche vers la boule a pu y entrer pendant qu'elle en sortait
                // (sinon ils se croisent). Même niveau : la boule vient de cette rangée
                if (HasTargetInRow(row - 1))
                {
                    Explode(row - 1, false);
                    return;
                }
                SetLevel(LevelMap.LevelAfterEntering(RowCenter(row), level));
                if (HasTargetInRow(row))
                {
                    Explode(row, false);
                    return;
                }
            }

            // Rangée actuelle vérifiée à chaque image : un ennemi peut y entrer (de face ou par le côté) après la boule
            if (HasTargetInRow(row))
            {
                Explode(row, false);
                return;
            }

            if (traveled >= maxDistance)
                Destroy(gameObject);
        }

        // Un morceau de trace par rangée de la case : milieu (trace brûlée), côtés (poussière, grosse boule seulement)
        private void SpawnTrailPiece(int index)
        {
            if (level != 0)
                return;
            Vector2 center = start + direction * (index + 0.5f);
            if (Mathf.Abs(direction.x) > 0.5f)
                center.y -= trailDropPixels / 32f;
            SpawnTrailTile(trailCentreFrames, center);
            if (activeHalfWidth <= 0)
                return;
            // Côté « haut » du dessin (tir vers la droite) : tourné avec lui vers le haut / le bas ; retourné vers la gauche, il reste en haut
            Vector2 up = direction.x < -0.5f ? Vector2.up : new Vector2(-direction.y, direction.x);
            SpawnTrailTile(trailUpFrames, center + up);
            SpawnTrailTile(trailDownFrames, center - up);
        }

        private void SpawnTrailTile(Sprite[] frames, Vector2 center)
        {
            int count = frames.Length / trailVariants;
            if (count <= 0 || CollisionMap.BlocksLanding(center, 0))
                return;
            var chosen = new Sprite[count];
            System.Array.Copy(frames, Random.Range(0, trailVariants) * count, chosen, 0, count);

            var piece = new GameObject("BigBangTrail");
            piece.transform.position = Snap(center);
            // Dessiné vers la droite : tourné d'un quart de tour vers le haut / le bas, retourné vers la gauche
            if (direction.y > 0.5f)
                piece.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
            else if (direction.y < -0.5f)
                piece.transform.rotation = Quaternion.Euler(0f, 0f, -90f);
            var sr = piece.AddComponent<SpriteRenderer>();
            sr.flipX = direction.x < -0.5f;
            sr.sortingLayerName = trailSortingLayer;
            sr.sortingOrder = trailSortingOrder;
            piece.AddComponent<OneShotEffect>().Play(chosen, trailFramesPerSecond);
        }

        // Chargement une fois, puis boucle ; image manquante : on garde celle affichée
        private void Animate()
        {
            age += Time.deltaTime;
            int frame = (int)(age * chargeFramesPerSecond);
            Sprite sprite = null;
            int index = -1;
            if (frame < chargeFrames.Length)
            {
                sprite = chargeFrames[frame];
                index = frame;
            }
            else if (loopFrames.Length > 0)
            {
                float loopTime = age - chargeFrames.Length / chargeFramesPerSecond;
                int loopIndex = (int)(loopTime * loopFramesPerSecond) % loopFrames.Length;
                sprite = loopFrames[loopIndex];
                index = chargeFrames.Length + loopIndex;
            }
            if (sprite != null)
            {
                ballRenderer.sprite = sprite;
                displayedFrame = index;
            }
        }

        // Cases d'une rangée : la case de la ligne du tir et activeHalfWidth cases de chaque côté
        private IEnumerable<Vector2> RowCells(int index)
        {
            Vector2 side = new Vector2(-direction.y, direction.x);
            for (int s = -activeHalfWidth; s <= activeHalfWidth; s++)
                yield return RowCenter(index) + side * s;
        }

        private bool HasTargetInRow(int index)
        {
            foreach (var cell in RowCells(index))
            {
                if (HeightLevel.FirstTargetOnLevel(Physics2D.OverlapCircleAll(cell, hitRadius, hitLayers), level) != null)
                    return true;
            }
            return false;
        }

        // Frappe tout ce qui est sur les cases de la rangée, au niveau de la boule (une fois par cible)
        private void Explode(int index, bool againstWall)
        {
            var hitTargets = new HashSet<Health>();
            bool hitSomething = false;
            // Cases touchées et, pour chacune, le corps visé (point visé des rayons, grands sprites)
            var hitCells = new List<Vector2>();
            foreach (var cell in RowCells(index))
            {
                bool hitCell = false;
                Vector2 aim = cell;
                foreach (var hit in Physics2D.OverlapCircleAll(cell, hitRadius, hitLayers))
                {
                    if (!HeightLevel.IsOnLevel(hit, level))
                        continue;
                    hitCell = true;

                    var health = hit.GetComponentInParent<Health>();
                    if (health != null && hitTargets.Add(health))
                        PlayerCombat.Hit(health, damage, source: this);
                    if (health != null)
                        aim = cell + health.BeamAimPixels / 32f;

                    if (canDestroyObstacles && hit.TryGetComponent(out DestructibleTilemap destructibles))
                        destructibles.TakeDamage(cell, damage);
                }
                if (hitCell)
                {
                    hitCells.Add(aim);
                    hitSomething = true;
                }
            }

            // Plusieurs cases touchées : une grande explosion au milieu ; une seule : l'explosion sur la cible ;
            // contre un mur, sans rien d'autre de touché : sur la case centrale
            if (hitCells.Count > 1 && multiImpactPrefab != null)
                SpawnImpact(multiImpactPrefab, RowCenter(index));
            else
                foreach (var aim in hitCells)
                    SpawnImpact(impactPrefab, aim);
            if (againstWall && !hitSomething)
                SpawnImpact(impactPrefab, RowCenter(index));
            if (makesWaterRipples)
            {
                // Anneaux depuis le bord de la boule ; petite boule : plus petits
                bool isFull = activeHalfWidth > 0;
                WaterRipples.AddRing(RowCenter(index), isFull ? wakeStartPixelsFull : wakeStartPixelsSmall,
                    isFull ? ringMaxPixels : ringMaxPixels * 0.7f, ringDuration, 2);
            }
            if (scorchesGround)
                WaterRipples.AddScorch(RowCenter(index), activeHalfWidth > 0 ? scorchRadiusPixels : scorchRadiusPixels * 0.5f, scorchDuration);
            Destroy(gameObject);
        }

        // Boule disparue (explosion, bout de portée, annulation) : son sillage finit de s'écarter
        private void OnDestroy()
        {
            WaterRipples.EndProjectile(this);
        }

        private void SpawnImpact(OneShotEffect prefab, Vector2 position)
        {
            if (prefab == null)
                return;
            var impact = Instantiate(prefab, position, Quaternion.identity);
            impact.SetDirection(direction);
            if (impact.TryGetComponent(out SpriteRenderer impactRenderer))
                impactRenderer.sortingOrder += level * LevelMap.SortingOrdersPerLevel;
        }

        // Au sol, la boule passe sous le pont ; en haut, par-dessus
        private void SetLevel(int newLevel)
        {
            level = newLevel;
            ballRenderer.sortingOrder = sortingRank + level * LevelMap.SortingOrdersPerLevel;
        }

        private Vector2 RowCenter(int index)
        {
            return start + direction * index;
        }

        // Arrondi au pixel (32 par case) : la boule reste nette avec la Pixel Perfect Camera
        private static Vector3 Snap(Vector2 position)
        {
            return new Vector3(Mathf.Round(position.x * 32f) / 32f, Mathf.Round(position.y * 32f) / 32f, 0f);
        }
    }
}

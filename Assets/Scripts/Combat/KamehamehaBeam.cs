using DBZ.World;
using UnityEngine;

namespace DBZ.Combat
{
    // Rayon du Kamehameha (aussi Final Flash, Makankosappo) : une ligne de cases qui pousse depuis la case devant le joueur
    // (le départ du rayon est dessiné dans les mains du personnage, planche s2).
    // Il s'arrête sur la case avant le premier obstacle ou ennemi (sur sa case si on y est collé),
    // et le frappe à intervalle régulier.
    // Au relâchement, une traînée efface le rayon case par case depuis le départ.
    // Les sprites sont dessinés vers la droite : le rayon entier est tourné selon la direction du tir.
    public class KamehamehaBeam : MonoBehaviour
    {
        [Header("Sprites (dessinés vers la droite ; vide = corps du rayon)")]
        [Tooltip("Départ du rayon, sur la case devant le personnage (vide : le départ est dessiné dans ses mains, Kamehameha)")]
        [SerializeField] private Sprite startSprite;
        [Tooltip("Départ animé, en alternance (Makankosappo) ; s'il est rempli, il remplace Start Sprite")]
        [SerializeField] private Sprite[] startSprites = new Sprite[0];
        // Impact, sur la case juste avant l'obstacle (sur sa case si on y est collé), en alternance
        [SerializeField] private Sprite[] impactSprites = new Sprite[2];
        // Traînée qui efface le rayon après le relâchement
        [SerializeField] private Sprite releaseTrailSprite;
        // Boule en tête du rayon quand il ne touche rien
        [SerializeField] private Sprite headSprite;
        [Tooltip("Bout animé, en alternance (Kamehameha) ; s'il est rempli, il remplace Head Sprite")]
        [SerializeField] private Sprite[] headSprites = new Sprite[0];
        // Corps du rayon, entre le départ et la tête
        [SerializeField] private Sprite bodySprite;
        [Tooltip("Corps animé, en alternance (Makankosappo) ; s'il est rempli, il remplace Body Sprite (et sert aussi de traînée si elle est vide)")]
        [SerializeField] private Sprite[] bodySprites = new Sprite[0];
        [Tooltip("Vitesse d'alternance des sprites d'impact (images par seconde)")]
        [SerializeField] private float animationFramesPerSecond = 8f;

        [Header("Alignement sur les mains (en pixels, x vers la droite, y vers le haut)")]
        // Le corps du rayon est dessiné 1 px sous le centre de sa case : une fois tourné, ce décalage change de côté
        // et ne tombe plus sur les mains du personnage. Ces décalages l'y ramènent, direction par direction
        [SerializeField] private Vector2Int upOffsetPixels = new Vector2Int(-2, 0);
        [SerializeField] private Vector2Int downOffsetPixels = new Vector2Int(2, 0);
        [SerializeField] private Vector2Int leftOffsetPixels = new Vector2Int(0, -2);
        [SerializeField] private Vector2Int rightOffsetPixels = Vector2Int.zero;

        [Header("Départ dessiné par direction, non tourné (Big Bang Kamehameha ; vide = aucun)")]
        [Tooltip("Images du départ vers le haut, en alternance (posées sur la case devant le personnage, plus le décalage)")]
        [SerializeField] private Sprite[] launchSpritesUp = new Sprite[0];
        [SerializeField] private Sprite[] launchSpritesDown = new Sprite[0];
        [SerializeField] private Sprite[] launchSpritesLeft = new Sprite[0];
        [SerializeField] private Sprite[] launchSpritesRight = new Sprite[0];
        [Tooltip("Décalage du départ, en pixels (x vers la droite, y vers le haut), depuis le centre de la case devant le personnage")]
        [SerializeField] private Vector2Int launchUpOffsetPixels = Vector2Int.zero;
        [SerializeField] private Vector2Int launchDownOffsetPixels = Vector2Int.zero;
        [SerializeField] private Vector2Int launchLeftOffsetPixels = Vector2Int.zero;
        [SerializeField] private Vector2Int launchRightOffsetPixels = Vector2Int.zero;
        [Tooltip("Morceaux du rayon cachés sous le départ, depuis le personnage (2 = la case devant lui, à 2 morceaux par case)")]
        [Min(0)]
        [SerializeField] private int launchCoveredSegments = 2;
        [Tooltip("Rayon arrêté tout près (ennemi, bloc, mur) : l'image du départ est coupée là où commence l'impact, pour ne pas "
            + "dépasser derrière lui. Ces pixels avancent (positif) ou reculent (négatif) la coupure ; la moitié côté personnage reste entière")]
        [SerializeField] private int launchCutMarginPixels = 0;

        [Header("Portée")]
        [SerializeField] private int maxLength = 10;
        [Tooltip("Vitesse à laquelle le rayon pousse, puis à laquelle la traînée l'efface (cases par seconde)")]
        [SerializeField] private float cellsPerSecond = 30f;
        [Tooltip("Morceaux de rayon par case : 1 = images de 32 px (Kamehameha), 2 = images de 16 px (Makankosappo)")]
        [Min(1)]
        [SerializeField] private int segmentsPerCell = 1;

        [Header("Dégâts")]
        [SerializeField] private float damage = 10f;
        [Tooltip("Temps entre deux coups sur la cible touchée (secondes)")]
        [SerializeField] private float damageInterval = 0.25f;
        // Layers qui arrêtent le rayon : obstacles et cibles (SolidObjects)
        [SerializeField] private LayerMask hitLayers;
        [Tooltip("Rayon de la zone testée au centre de chaque case (en cases)")]
        [SerializeField] private float hitRadius = 0.3f;
        // Peut casser les tuiles du calque Destructibles ; le rayon continue ensuite plus loin
        [SerializeField] private bool canDestroyObstacles = true;
        [Tooltip("Traverse les ennemis et les cibles (Makankosappo) : seuls les murs l'arrêtent, il frappe tout ce qui est sur son trajet")]
        [SerializeField] private bool piercesTargets = false;
        [Tooltip("Rayon tiré par un ennemi (Kamehameha de Cell) : blesse Goku et les alliés (Hit Layers : ajouter Player), "
            + "ne compte pas comme un coup du joueur")]
        [SerializeField] private bool firedByEnemy = false;
        [Tooltip("Rayon ennemi : Ki retiré au joueur touché, en part des PV perdus (1 = autant que les PV ; 0 = aucun) : Final Flash de Yakon")]
        [Min(0f)]
        [SerializeField] private float kiDrainRatio = 0f;
        [Tooltip("Impact toujours dessiné au bout du rayon tant que la touche est tenue, même sans rien toucher, puis gardé au relâchement jusqu'à la fin de la traînée (Makankosappo)")]
        [SerializeField] private bool impactAtTip = false;
        [Tooltip("Arrêté par un ennemi, une cible ou un obstacle cassable : le bout du rayon avance de ces pixels dans sa case, "
            + "par-dessus lui, pour qu'il ait l'air touché (affichage seul ; 0 = bout sur la case d'avant, au plus un morceau)")]
        [Min(0)]
        [SerializeField] private int targetOverlapPixels = 0;

        [Header("Ouverture / fermeture (0 = aucune, Kamehameha)")]
        [Tooltip("Temps pour que tout le rayon s'élargisse ensemble d'un trait fin à sa taille normale, depuis sa sortie (secondes)")]
        [Min(0f)]
        [SerializeField] private float openDuration = 0f;
        [Tooltip("Au relâchement, tout le rayon s'amincit d'un coup jusqu'à disparaître, en ce temps (secondes). "
            + "0 = traînée qui efface le rayon depuis le départ")]
        [Min(0f)]
        [SerializeField] private float closeDuration = 0f;

        [Header("Pause")]
        [Tooltip("Pause après le relâchement, avant de pouvoir lancer une autre attaque (secondes, 0 = aucune)")]
        [Min(0f)]
        [SerializeField] private float cooldown = 0f;

        [Header("Affichage")]
        [SerializeField] private string sortingLayerName = "player";
        // Ordre au niveau 0 ; chaque case est décalée selon son niveau (LevelMap.SortingOrdersPerLevel)
        [SerializeField] private int sortingOrder = 1;
        [Tooltip("Directions où le joueur est dessiné devant le départ de son rayon (il passe d'un cran au-dessus du rayon "
            + "tant que celui-ci est affiché ; le rayon reste au-dessus des ennemis). Final Flash : haut ; Makankosappo : haut, gauche, droite")]
        [SerializeField] private CellSides startBehindPlayerDirections = CellSides.None;
        [Tooltip("Directions où le rayon passe derrière la cible (bas : le rayon arrive par le haut de sa case, vue de dessus) : "
            + "tout le rayon passe sous les personnages dès qu'il touche une cible (le joueur passe alors sous son rayon)")]
        [SerializeField] private CellSides tipBehindTargetDirections = CellSides.Down;
        [Tooltip("Le rayon fait des vaguelettes sur l'eau autour de lui (WaterRipples, shader des tilemaps)")]
        [SerializeField] private bool makesWaterRipples = true;
        [Tooltip("Sillon brûlé au sol : couleur du bout (dernière case sous le bout du rayon), qui refroidit après le tir")]
        [SerializeField] private Color scorchTipColor = new Color(0.78f, 0.97f, 0.97f, 1f);
        [Tooltip("Sillon brûlé sous un rayon horizontal : tant de pixels sous la ligne du tir (< 0 = réglage du matériau TilemapEffects)")]
        [SerializeField] private float scorchDropPixels = -1f;

        [Header("Pente vers la cible")]
        [Tooltip("Le rayon tourne d'un petit angle autour des mains pour arriver au point visé de sa cible "
            + "(Health.beamAimPixels) ou, en duel, à la hauteur commune des deux rayons. Pente maximale en pixels par case ; 0 = toujours droit")]
        [Min(0f)]
        [SerializeField] private float aimSlopePixelsPerCell = 8f;

        [Header("Duel de rayons (face à face)")]
        [Tooltip("Puissance face à un autre rayon sur la même ligne, en sens inverse : le plus fort repousse l'autre. "
            + "À égalité, le rayon du joueur gagne")]
        [SerializeField] private float clashPower = 1f;
        [Tooltip("Vitesse à laquelle ce rayon repousse le point de contact quand il gagne le duel (cases par seconde)")]
        [Min(0f)]
        [SerializeField] private float clashPushCellsPerSecond = 2f;
        [Tooltip("Boule d'énergie au point de contact, en alternance (impact_beam) ; vide = celle de l'autre rayon, ou aucune")]
        [SerializeField] private Sprite[] clashSprites = new Sprite[0];
        [Tooltip("Vitesse d'alternance de la boule du point de contact (images par seconde)")]
        [SerializeField] private float clashFramesPerSecond = 8f;
        [Tooltip("Tremblement de la boule du point de contact (pixels, 0 = aucun)")]
        [Min(0)]
        [SerializeField] private int clashShakePixels = 1;
        [Tooltip("Durée entre deux positions du tremblement (secondes)")]
        [Min(0.01f)]
        [SerializeField] private float clashShakeInterval = 0.1f;
        [Tooltip("Petites boules aspirées par la boule du point de contact : moyenne puis petite (elle rétrécit en approchant)")]
        [SerializeField] private Sprite[] clashOrbSprites = new Sprite[0];
        [Tooltip("Nombre de petites boules aspirées en même temps")]
        [Min(0)]
        [SerializeField] private int clashOrbCount = 11;
        [Tooltip("Distance de départ des petites boules (pixels, mini / maxi)")]
        [SerializeField] private Vector2 clashOrbStartPixels = new Vector2(38f, 50f);
        [Tooltip("Distance d'arrivée des petites boules, où elles disparaissent dans la grosse (pixels)")]
        [Min(0f)]
        [SerializeField] private float clashOrbEndPixels = 10f;
        [Tooltip("Durée du trajet d'une petite boule jusqu'à la grosse (secondes)")]
        [Min(0.05f)]
        [SerializeField] private float clashOrbDuration = 0.4f;
        [Tooltip("Aplatissement vertical des trajets (vue de trois quarts ; 1 = cercle)")]
        [Range(0.1f, 1f)]
        [SerializeField] private float clashOrbFlatten = 0.55f;
        [Tooltip("Étoile pâle derrière les rayons, en alternance (beam_clash_star)")]
        [SerializeField] private Sprite[] clashStarSprites = new Sprite[0];
        [Tooltip("Vitesse d'alternance de l'étoile (images par seconde)")]
        [Min(0.1f)]
        [SerializeField] private float clashStarFramesPerSecond = 10f;
        [Tooltip("Opacité de l'étoile (multipliée à celle de l'image ; 1 = telle quelle)")]
        [Range(0f, 1f)]
        [SerializeField] private float clashStarAlpha = 0.6f;
        [Tooltip("Teinte des boules du duel pour ce rayon (degrés, 0-360) ; négatif = couleurs d'origine (Kamehameha)")]
        [SerializeField] private float clashHue = -1f;
        [Tooltip("Saturation des boules teintées, multipliée (couleurs d'origine très pâles)")]
        [Min(0f)]
        [SerializeField] private float clashSaturation = 2.5f;
        [Tooltip("Pâleur des boules du duel de ce côté : mélange vers le blanc après la teinte (0 = aucune ; Majin Buu 0,5)")]
        [Range(0f, 1f)]
        [SerializeField] private float clashPaleness = 0f;

        [Header("Bonbon (rayon de Majin Buu)")]
        [Tooltip("Rayon ennemi : au lieu de blesser, change le joueur touché en bonbon pendant ce temps (secondes, relancé tant "
            + "qu'il est touché) ; 0 = dégâts normaux")]
        [Min(0f)]
        [SerializeField] private float candyDuration = 0f;

        [Header("Gel (Banshee de Vegeto)")]
        [Tooltip("Rayon du joueur : ralentit l'ennemi touché, en plus des dégâts")]
        [SerializeField] private FrostSlow.Settings frost = new FrostSlow.Settings();

        public bool IsReleased { get; private set; }
        public float Cooldown => cooldown;
        // Info-bulle des compétences (HUD) : dégâts d'un coup et temps entre deux coups
        public float Damage => damage;
        public float DamageInterval => damageInterval;
        public FrostSlow.Settings Frost => frost;
        public float ClashPower => clashPower;
        public float ClashPushCellsPerSecond => clashPushCellsPerSecond;
        public bool FiredByEnemy => firedByEnemy;
        public Sprite[] ClashSprites => clashSprites;
        public float ClashFramesPerSecond => clashFramesPerSecond;
        public int ClashShakePixels => clashShakePixels;
        public float ClashShakeInterval => clashShakeInterval;
        public Sprite[] ClashOrbSprites => clashOrbSprites;
        public int ClashOrbCount => clashOrbCount;
        public Vector2 ClashOrbStartPixels => clashOrbStartPixels;
        public float ClashOrbEndPixels => clashOrbEndPixels;
        public float ClashOrbDuration => clashOrbDuration;
        public float ClashOrbFlatten => clashOrbFlatten;
        public Sprite[] ClashStarSprites => clashStarSprites;
        public float ClashStarFramesPerSecond => clashStarFramesPerSecond;
        public float ClashHue => clashHue;
        public float ClashSaturation => clashSaturation;
        public float ClashPaleness => clashPaleness;
        public float ClashStarAlpha => clashStarAlpha;
        public Vector2 Direction => direction;
        public int LaunchLevel => launchLevel;
        public string SortingLayerName => sortingLayerName;
        public int SortingOrder => sortingOrder;
        // Décalage de l'axe du rayon (alignement sur les mains), perpendiculaire au tir, en unités du monde
        public Vector3 AxisOffset { get; private set; }
        // En duel avec un autre rayon (le tireur ennemi tient alors son rayon jusqu'au bout du duel)
        public bool IsClashing => clash != null;
        // Repoussé jusqu'à son tireur par un rayon plus fort : relâché
        public bool IsBeaten { get; private set; }

        // Pente vers la cible : décalage visé au bout du rayon (pixels, perpendiculaire au tir, repère du rayon)
        private float aimPixels;
        // Copies tournées des images du rayon (les images d'origine sont cachées), réutilisées
        private readonly System.Collections.Generic.List<SpriteRenderer> slices = new System.Collections.Generic.List<SpriteRenderer>();
        private readonly System.Collections.Generic.List<int> sliceSources = new System.Collections.Generic.List<int>();
        private int slicesUsed;

        // Rayons tenus en cours (duels)
        private static readonly System.Collections.Generic.List<KamehamehaBeam> ActiveBeams =
            new System.Collections.Generic.List<KamehamehaBeam>();
        private BeamClash clash;

        // Domain Reload désactivé : liste vidée à chaque lancement du mode Play
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            ActiveBeams.Clear();
        }
        // Décalage à appliquer à l'ordre d'affichage du joueur qui tire, tant que le rayon existe : au-dessus de son rayon
        // (départ derrière lui), en dessous quand tout le rayon passe sous une cible collée, 0 sinon
        public int ShooterSortingOffset { get; private set; }

        private Vector2 direction;
        // Niveau de hauteur du joueur au tir : le rayon suit ensuite les tuiles Niveaux, comme le joueur
        private int launchLevel;
        private SpriteRenderer[] cells;
        // Morceau de corps sous le départ, quand celui-ci est reculé vers les mains (null sinon)
        private SpriteRenderer startFiller;
        // Recul de plus d'un morceau (antenne de Majin Buu vers le bas) : morceaux de corps entiers entre le départ et startFiller
        private SpriteRenderer[] extraStartFillers = new SpriteRenderer[0];
        // Position du bouchage du départ (morceau entier) et largeur du trou qu'il bouche, en pixels
        private Vector3 startFillerPosition;
        private int startFillerGapPixels;
        // Corps coupé à la largeur du trou (quand le morceau suivant n'est pas du corps), créé une fois par image
        private readonly System.Collections.Generic.Dictionary<Sprite, Sprite> cutFillerSprites =
            new System.Collections.Generic.Dictionary<Sprite, Sprite>();
        // Morceau de corps derrière le bout avancé dans la case de la cible (targetOverlapPixels), bouche le trou laissé
        private SpriteRenderer endFiller;
        // Corps coupé à la largeur de l'avancée (quand le morceau d'avant est le départ), créé une fois par image
        private readonly System.Collections.Generic.Dictionary<Sprite, Sprite> cutEndFillerSprites =
            new System.Collections.Generic.Dictionary<Sprite, Sprite>();
        // Bout de corps raccourci devant le départ, quand lui seul est affiché devant la cible (Final Flash à une case libre)
        private SpriteRenderer tipExtension;
        // Impact posé sur le départ quand lui seul est affiché (un morceau par case : Final Flash collé à la cible ou à une case d'elle) :
        // moitié avant de l'image d'impact, de la 1re colonne où le départ a toute son épaisseur jusqu'au point de contact
        private SpriteRenderer startImpact;
        private readonly System.Collections.Generic.Dictionary<Sprite, Sprite> startImpactSprites =
            new System.Collections.Generic.Dictionary<Sprite, Sprite>();
        // Colonne (px) du départ à partir de laquelle il a l'épaisseur du corps (Final Flash : 15, avant = arrière arrondi)
        private const int StartImpactFromColumn = 15;
        // État de l'image, lu par UpdateStartImpact
        private bool hittingNow;
        private bool underTargetNow;
        private int blockedIndexNow = -1;
        // Départ dessiné par direction (Big Bang Kamehameha), null sinon ; ses images, selon la direction du tir
        private SpriteRenderer launch;
        private Sprite[] launchSprites;
        // Images du départ raccourcies (image d'origine, longueur gardée en pixels), créées une fois puis réutilisées
        private readonly System.Collections.Generic.Dictionary<(Sprite, int), Sprite> cutLaunchSprites =
            new System.Collections.Generic.Dictionary<(Sprite, int), Sprite>();
        // Position locale de chaque morceau sans avancée du bout
        private Vector3[] segmentPositions;
        // Recul du départ vers les mains dans le sens du tir (négatif = vers le tireur), en cases
        private float startAlong;
        // Collé à une case pleine : impact recalé contre le départ (UpdateImpactAgainstStart)
        private bool impactAgainstStart;
        // Niveau de chaque case du rayon : son ordre d'affichage en dépend (sous le pont au sol, dessus en haut)
        private int[] cellLevels;
        // Longueur atteinte, en cases (fractionnaire pendant la pousse)
        private float grown;
        // Nombre de cases déjà effacées par la traînée
        private float trail;
        private float damageTimer;
        // Identifie chaque tic pour la rage de Gohan : tous les tics remplissent la jauge, une fois même sur plusieurs cibles
        private object damageTick;
        // Apparition de la 1re case : début de l'ouverture, commune à tout le rayon (-1 = pas encore sorti)
        private float openStartTime = -1f;
        // Cases affichées à la dernière image, figées au relâchement pour la fermeture
        private int lastVisible;
        private int releaseVisible;
        // Le rayon touche une cible (ennemi, punching-ball...) : gardé tel quel après le relâchement, pendant la traînée
        private bool touchesTarget;
        private float releaseTime;

        public void Launch(Vector2 dir, int level)
        {
            direction = dir;
            launchLevel = level;
            ActiveBeams.Add(this);
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, 0f, angle);

            // Décalage ramené dans le repère tourné du rayon, en pixels entiers pour rester net (32 px par case).
            // La partie perpendiculaire au tir déplace tout le rayon (alignement sur les mains) ; la partie dans le sens
            // du tir ne déplace que le départ, pour que le bout et l'impact restent collés au mur ou à la cible
            Vector2 localPixels = Quaternion.Inverse(transform.rotation) * (Vector2)HandOffsetPixels(dir);
            // Arrondi : la rotation laisse de minuscules erreurs (0,9999 px au lieu de 1)
            Vector2 localOffset = new Vector2(Mathf.Round(localPixels.x), Mathf.Round(localPixels.y)) / 32f;
            Vector3 across = new Vector3(0f, localOffset.y, 0f);
            AxisOffset = transform.rotation * across;
            float along = localOffset.x;
            startAlong = along;

            // Un morceau = un SpriteRenderer enfant, alignés vers la droite en local (segmentsPerCell par case)
            int segments = maxLength * segmentsPerCell;
            cells = new SpriteRenderer[segments];
            cellLevels = new int[maxLength];
            segmentPositions = new Vector3[segments];
            for (int i = 0; i < segments; i++)
            {
                var cell = new GameObject($"Cell{i}");
                cell.transform.SetParent(transform, false);
                // Centre du morceau dans sa case : avec 2 morceaux par case, à -0,25 et +0,25 du centre de la case
                float x = (i + 0.5f) / segmentsPerCell - 0.5f;
                segmentPositions[i] = new Vector3(i == 0 ? x + along : x, 0f, 0f) + across;
                cell.transform.localPosition = segmentPositions[i];
                var sr = cell.AddComponent<SpriteRenderer>();
                sr.sortingLayerName = sortingLayerName;
                sr.sortingOrder = sortingOrder;
                sr.enabled = false;
                cells[i] = sr;
            }

            // Départ reculé vers les mains : un morceau de corps collé au bord avant du départ bouche le trou qu'il laisse
            // avant le morceau suivant ; recul de plus d'un morceau : morceaux de corps entiers en plus, le dernier (startFiller)
            // bouche le reste.
            // Pas sous le départ : il se verrait dans ses parties transparentes (arrière arrondi du Final Flash).
            // Ce qui dépasse recouvre le morceau suivant, fait du même corps (même image, même épaisseur).
            if (along < 0f && segments > 1)
            {
                float segmentLength = 1f / segmentsPerCell;
                int gapPixels = Mathf.RoundToInt(-along * 32f);
                int segmentPixels = Mathf.RoundToInt(segmentLength * 32f);
                int extra = Mathf.Max(0, (gapPixels - 1) / segmentPixels);
                Vector3 firstFiller = new Vector3(0.5f * segmentLength - 0.5f + along + segmentLength, 0f, 0f) + across;
                extraStartFillers = new SpriteRenderer[extra];
                for (int k = 0; k < extra; k++)
                {
                    var extraFiller = new GameObject($"StartFiller{k}");
                    extraFiller.transform.SetParent(transform, false);
                    extraFiller.transform.localPosition = firstFiller + new Vector3(k * segmentLength, 0f, 0f);
                    extraStartFillers[k] = extraFiller.AddComponent<SpriteRenderer>();
                    extraStartFillers[k].sortingLayerName = sortingLayerName;
                    extraStartFillers[k].enabled = false;
                }
                var filler = new GameObject("StartFiller");
                filler.transform.SetParent(transform, false);
                filler.transform.localPosition = firstFiller + new Vector3(extra * segmentLength, 0f, 0f);
                startFillerPosition = filler.transform.localPosition;
                startFillerGapPixels = gapPixels - extra * segmentPixels;
                startFiller = filler.AddComponent<SpriteRenderer>();
                startFiller.sortingLayerName = sortingLayerName;
                startFiller.enabled = false;
            }

            if (targetOverlapPixels > 0)
            {
                endFiller = new GameObject("EndFiller").AddComponent<SpriteRenderer>();
                endFiller.transform.SetParent(transform, false);
                endFiller.sortingLayerName = sortingLayerName;
                endFiller.enabled = false;

                tipExtension = new GameObject("TipExtension").AddComponent<SpriteRenderer>();
                tipExtension.transform.SetParent(transform, false);
                tipExtension.sortingLayerName = sortingLayerName;
                tipExtension.enabled = false;
            }

            if (segmentsPerCell == 1 && impactSprites.Length > 0)
            {
                startImpact = new GameObject("StartImpact").AddComponent<SpriteRenderer>();
                startImpact.transform.SetParent(transform, false);
                startImpact.sortingLayerName = sortingLayerName;
                startImpact.enabled = false;
            }

            // Départ par direction : image non tournée (le rayon l'est), posée sur la case devant le personnage
            launchSprites = LaunchSprites(dir);
            if (launchSprites.Length > 0)
            {
                launch = new GameObject("Launch").AddComponent<SpriteRenderer>();
                launch.transform.SetParent(transform, false);
                launch.transform.rotation = Quaternion.identity;
                Vector2 launchOffset = (Vector2)LaunchOffsetPixels(dir) / 32f;
                launch.transform.position = transform.position + new Vector3(launchOffset.x, launchOffset.y, 0f);
                launch.sortingLayerName = sortingLayerName;
                launch.enabled = false;
            }

            grown = 1f;
        }

        private Sprite[] LaunchSprites(Vector2 dir)
        {
            if (dir == Vector2.up) return launchSpritesUp;
            if (dir == Vector2.down) return launchSpritesDown;
            if (dir == Vector2.left) return launchSpritesLeft;
            return launchSpritesRight;
        }

        // Relu à chaque image : réglable dans l'Inspector pendant le tir
        private Vector2Int LaunchOffsetPixels(Vector2 dir)
        {
            if (dir == Vector2.up) return launchUpOffsetPixels;
            if (dir == Vector2.down) return launchDownOffsetPixels;
            if (dir == Vector2.left) return launchLeftOffsetPixels;
            return launchRightOffsetPixels;
        }

        private Vector2Int HandOffsetPixels(Vector2 dir)
        {
            if (dir == Vector2.up) return upOffsetPixels;
            if (dir == Vector2.down) return downOffsetPixels;
            if (dir == Vector2.left) return leftOffsetPixels;
            return rightOffsetPixels;
        }

        private static CellSides DirectionSide(Vector2 dir)
        {
            if (dir == Vector2.up) return CellSides.Up;
            if (dir == Vector2.down) return CellSides.Down;
            if (dir == Vector2.left) return CellSides.Left;
            return CellSides.Right;
        }

        public void Release()
        {
            if (IsReleased)
                return;
            IsReleased = true;
            releaseTime = Time.time;
            releaseVisible = lastVisible;
            WaterRipples.EndBeam(this);
            // Relâché pendant un duel : l'autre rayon reprend sa course
            EndClash();
            ActiveBeams.Remove(this);
        }

        // Duel : commencé quand ce rayon et un rayon face à lui se touchent ; le gagnant avance le point de contact
        private void UpdateClash()
        {
            if (clash != null)
            {
                KamehamehaBeam other = clash.Other(this);
                if (other == null || other.IsReleased)
                {
                    EndClash();
                    return;
                }
                if (clash.Winner == this)
                {
                    clash.Advance(Time.deltaTime);
                    clash.UpdateBall();
                    // Repoussé jusqu'à son tireur : le perdant est battu, le gagnant le touchera en reprenant sa course
                    if (clash.LengthOf(clash.Loser) <= 0f)
                    {
                        KamehamehaBeam loser = clash.Loser;
                        EndClash();
                        loser.IsBeaten = true;
                        loser.Release();
                    }
                }
                return;
            }

            foreach (KamehamehaBeam other in ActiveBeams)
            {
                if (other == this || other == null || other.clash != null || other.IsReleased || other.cells == null)
                    continue;
                if (!FacesBeam(other, out float distance) || grown + other.grown < distance)
                    continue;
                // Point de contact au milieu du chevauchement de la dernière image
                float point = grown - (grown + other.grown - distance) / 2f;
                clash = new BeamClash(this, other, distance, point);
                other.clash = clash;
                clash.UpdateBall();
                return;
            }
        }

        // Même ligne, sens inverse, même niveau de départ, l'un devant l'autre ; distance entre leurs départs, en cases
        private bool FacesBeam(KamehamehaBeam other, out float distance)
        {
            distance = 0f;
            if (other.direction != -direction || other.launchLevel != launchLevel)
                return false;
            Vector2 delta = other.transform.position - transform.position;
            float across = delta.x * direction.y - delta.y * direction.x;
            if (Mathf.Abs(across) > 0.01f)
                return false;
            // Départ = bord arrière de la 1re case de chaque rayon
            distance = Vector2.Dot(delta, direction) + 1f;
            return distance > 0f;
        }

        private void EndClash()
        {
            if (clash == null)
                return;
            KamehamehaBeam other = clash.Other(this);
            if (other != null && other.clash == clash)
                other.clash = null;
            clash.Dispose();
            clash = null;
        }

        private void Update()
        {
            if (cells == null)
                return;

            // Fermeture depuis le bout : plus de pousse ni de dégâts, le rayon garde sa longueur du relâchement
            if (IsReleased && closeDuration > 0f)
            {
                UpdateClosing();
                return;
            }

            if (IsReleased)
                trail += cellsPerSecond * Time.deltaTime;
            else
            {
                grown = Mathf.Min(grown + cellsPerSecond * Time.deltaTime, maxLength);
                UpdateClash();
                // En duel : le rayon s'arrête au point de contact
                if (clash != null)
                    grown = Mathf.Min(grown, clash.LengthOf(this));
            }

            // Premier obstacle ou ennemi sur la partie du rayon déjà sortie
            int reach = Mathf.CeilToInt(grown);
            int blockedIndex = -1;
            Collider2D target = null;
            // Recalculé depuis le départ à chaque image : reste juste si un obstacle se casse
            int cellLevel = launchLevel;
            for (int i = 0; i < reach; i++)
            {
                // Côté bloqué (mur, sens unique, case pleine) entre la case précédente et celle-ci, sur le calque
                // du niveau de la case de départ ; la première part de la case du joueur
                if (!CollisionMap.CanTechniquePass(CellCenter(i - 1), direction, cellLevel))
                {
                    blockedIndex = i;
                    target = null;
                    // Case affichée seulement si on est collé : au niveau de la case d'avant
                    cellLevels[i] = cellLevel;
                    break;
                }
                cellLevel = LevelMap.LevelAfterEntering(CellCenter(i), cellLevel);
                cellLevels[i] = cellLevel;

                // Seuls les objets au niveau de cette case du rayon l'arrêtent (sauf rayon qui les traverse)
                if (piercesTargets)
                    continue;

                target = HeightLevel.FirstTargetOnLevel(Physics2D.OverlapCircleAll(CellCenter(i), hitRadius, hitLayers), cellLevel);
                if (target != null)
                {
                    blockedIndex = i;
                    break;
                }
            }

            int visible = reach;
            // En duel : impact dessiné au point de contact
            bool isHitting = blockedIndex >= 0 || clash != null;
            // Collé à un ennemi, une cible ou une case pleine (case pleine, montagne) : l'impact recule contre le départ,
            // dans la case de l'obstacle, au lieu d'aller jusqu'à son bord du fond
            impactAgainstStart = blockedIndex == 0
                && (target != null || CollisionMap.IsTechniqueSolidCell(CellCenter(0), cellLevel));
            if (blockedIndex >= 0)
            {
                // Le rayon s'arrête sur la case avant la cible ; collé à elle (aucune case libre),
                // l'impact est dessiné sur sa case pour rester visible. Il repartira si la cible disparaît
                visible = blockedIndex == 0 ? 1 : blockedIndex;
                grown = Mathf.Min(grown, blockedIndex + 1f);
            }

            if (piercesTargets)
            {
                // Tout ce qui est sur les cases traversées (avant le mur éventuel) est frappé
                if (!IsReleased)
                    touchesTarget = DamageAll(isHitting ? blockedIndex : reach);
            }
            else if (target != null && !IsReleased)
                DamageTarget(target, CellCenter(blockedIndex));
            else if (target == null)
            {
                // Rien à frapper (ou arrêté par un mur) : le prochain contact frappe tout de suite
                damageTimer = 0f;
            }

            // Des cases aux morceaux affichés (identiques avec un morceau par case)
            int visibleSegments = Mathf.Min(Mathf.CeilToInt(grown * segmentsPerCell), visible * segmentsPerCell);
            // En duel : bout arrêté au morceau le plus proche du point de contact (pas au suivant) : il ne dépasse
            // jamais de plus d'un demi-morceau, caché par la boule (Final Flash : morceaux de 32 px)
            if (clash != null)
                visibleSegments = Mathf.Clamp(Mathf.RoundToInt(clash.LengthOf(this) * segmentsPerCell), 1, visibleSegments);
            int trailIndex = Mathf.FloorToInt(trail * segmentsPerCell);
            if (IsReleased && trailIndex >= visibleSegments)
            {
                Destroy(gameObject);
                return;
            }

            lastVisible = visibleSegments;
            // Sillage sur l'eau : tracé affiché, du bord de la case devant le tireur jusqu'au bout du rayon
            if (makesWaterRipples && !IsReleased)
            {
                Vector2 beamStart = CellCenter(0) - direction * 0.5f;
                WaterRipples.SetBeam(this, beamStart, beamStart + direction * ((float)visibleSegments / segmentsPerCell), cellsPerSecond,
                    scorchTipColor, scorchDropPixels);
            }
            // Bout avancé dans la case de la cible : arrêté par un objet (pas un mur), pas collé à lui, rayon arrivé jusqu'à lui
            bool reachesTarget = target != null && blockedIndex > 0 && visibleSegments == blockedIndex * segmentsPerCell;
            if (!piercesTargets && !IsReleased)
                touchesTarget = target != null;
            // Rayon qui touche une cible dans une direction où il passe derrière elle (bas) : tout le rayon passe sous les personnages,
            // pas seulement le bout (un grand ennemi, comme Cell, dépasse dans la case d'avant), et le joueur passe sous son rayon
            bool underTarget = touchesTarget && (tipBehindTargetDirections & DirectionSide(direction)) != 0;
            // Personnages au rang 0 de la tranche de leur niveau, rayon au rang sortingOrder : le joueur passe juste au-dessus,
            // ou sous le rayon (rang -1) quand celui-ci est sous la cible
            if (underTarget)
                ShooterSortingOffset = -2;
            else if ((startBehindPlayerDirections & DirectionSide(direction)) != 0)
                ShooterSortingOffset = sortingOrder + 1;
            else
                ShooterSortingOffset = 0;
            UpdateSprites(visibleSegments, isHitting, trailIndex, underTarget);
            UpdateTipOverlap(visibleSegments, reachesTarget && !(IsReleased && trailIndex >= visibleSegments - 1));
            UpdateImpactAgainstStart(visibleSegments);
            hittingNow = isHitting;
            underTargetNow = underTarget;
            blockedIndexNow = blockedIndex;
            UpdateStartImpact(visibleSegments);
            // Après l'avancée du bout : la coupure du départ suit la position réelle de l'impact
            UpdateLaunch(visibleSegments, trailIndex, underTarget, isHitting);
            if (!IsReleased)
                aimPixels = AimPixels(target, blockedIndex);
            UpdateTilt(visibleSegments);
        }

        // Décalage visé au bout du rayon, en pixels, perpendiculaire au tir : point visé de la cible touchée,
        // ou hauteur commune des deux rayons en duel ; 0 sans cible (contre un mur, dans le vide)
        private float AimPixels(Collider2D target, int blockedIndex)
        {
            Vector3 world;
            if (clash != null)
            {
                KamehamehaBeam other = clash.Other(this);
                if (other == null)
                    return 0f;
                world = (other.AxisOffset - AxisOffset) / 2f;
            }
            else if (target != null && blockedIndex > 0)
            {
                var health = target.GetComponentInParent<Health>();
                if (health == null)
                    return 0f;
                Vector3 aim = health.transform.position + (Vector3)(health.BeamAimPixels / 32f);
                Vector3 axis = (Vector3)CellCenter(blockedIndex) + AxisOffset;
                world = aim - axis;
            }
            else
                return 0f;
            // Repère du rayon (tourné dans le sens du tir) : la composante y est perpendiculaire au tir
            return Mathf.Round((Quaternion.Inverse(transform.rotation) * world).y * 32f);
        }

        // Pente : tout le rayon tourne d'un petit angle autour du bord arrière du départ (les mains), pour que son bout arrive
        // à la hauteur visée. Les morceaux d'origine ne sont pas déplacés (d'autres étapes posent leur position) : ils sont
        // cachés (forceRenderingOff, l'enabled reste lu par la fermeture) et redessinés par des copies tournées
        private void UpdateTilt(int visible)
        {
            ForEachBeamRenderer((sr, source) => sr.forceRenderingOff = false);
            if (launch != null)
                launch.forceRenderingOff = false;
            slicesUsed = 0;

            int last = visible - 1;
            float segment = 1f / segmentsPerCell;
            // Départ dessiné par direction (boule dans les mains, Gogeta) : le rayon tourne autour du centre de la boule
            bool hasLaunch = launch != null && launch.enabled && launch.sprite != null;
            Vector3 pivot = new Vector3(segmentPositions[0].x - segment / 2f, segmentPositions[0].y, 0f);
            if (hasLaunch)
            {
                pivot = transform.InverseTransformPoint(launch.transform.position);
                pivot.z = 0f;
            }
            float from = segmentPositions[0].x + segment / 2f;
            float to = last >= 0 ? cells[last].transform.localPosition.x + segment / 2f : from;
            float maxAim = aimSlopePixelsPerCell * Mathf.Max(0f, to - from);
            float aim = Mathf.Clamp(aimPixels, -maxAim, maxAim);
            if (last >= 1 && Mathf.Abs(aim) >= 1f && to > pivot.x)
            {
                // Angle pour que le bout (à la distance « to » des mains) monte ou descende de « aim » pixels
                float angle = Mathf.Atan2(aim / 32f, to - pivot.x) * Mathf.Rad2Deg;
                Quaternion tilt = Quaternion.Euler(0f, 0f, angle);
                ForEachBeamRenderer((sr, source) =>
                {
                    if (!sr.enabled || sr.sprite == null)
                        return;
                    sr.forceRenderingOff = true;
                    var copy = NextSlice(source, sr);
                    copy.sprite = sr.sprite;
                    copy.transform.localPosition = pivot + tilt * (sr.transform.localPosition - pivot);
                    copy.transform.localRotation = tilt * sr.transform.localRotation;
                    // Un pixel de plus en longueur : tournés, les morceaux bout à bout laissaient des trous d'1 pixel entre eux
                    Vector3 scale = sr.transform.localScale;
                    float width = sr.sprite.rect.width;
                    copy.transform.localScale = new Vector3(scale.x * (width + 1f) / width, scale.y, scale.z);
                });
                // La boule et son halo tournent du même angle autour de leur centre : ils restent dans les mains
                if (hasLaunch)
                {
                    launch.forceRenderingOff = true;
                    var copy = NextSlice(0, launch);
                    copy.sprite = launch.sprite;
                    copy.transform.position = launch.transform.position;
                    copy.transform.rotation = Quaternion.Euler(0f, 0f, angle) * launch.transform.rotation;
                }
            }
            for (int k = slicesUsed; k < slices.Count; k++)
                slices[k].enabled = false;
        }

        // Images du rayon qui tournent avec lui (le départ dessiné par direction, non tourné, reste à part), et le morceau
        // dont chacune suit l'affichage et l'épaisseur pendant la fermeture
        private void ForEachBeamRenderer(System.Action<SpriteRenderer, int> action)
        {
            for (int i = 0; i < cells.Length; i++)
                action(cells[i], i);
            int lastIndex = Mathf.Max(0, lastVisible - 1);
            if (startFiller != null)
                action(startFiller, Mathf.Min(1, cells.Length - 1));
            foreach (var extraFiller in extraStartFillers)
                action(extraFiller, Mathf.Min(1, cells.Length - 1));
            if (endFiller != null)
                action(endFiller, lastIndex);
            if (tipExtension != null)
                action(tipExtension, 0);
            if (startImpact != null)
                action(startImpact, 0);
        }

        private SpriteRenderer NextSlice(int source, SpriteRenderer from)
        {
            SpriteRenderer slice;
            if (slicesUsed < slices.Count)
                slice = slices[slicesUsed];
            else
            {
                slice = new GameObject("Slice").AddComponent<SpriteRenderer>();
                slice.transform.SetParent(transform, false);
                slices.Add(slice);
                sliceSources.Add(source);
            }
            sliceSources[slicesUsed] = source;
            slicesUsed++;
            slice.enabled = true;
            slice.sortingLayerID = from.sortingLayerID;
            slice.sortingOrder = from.sortingOrder;
            slice.color = from.color;
            slice.transform.localScale = from.transform.localScale;
            return slice;
        }

        // Fermeture : les copies suivent l'épaisseur et l'affichage de leur morceau
        private void SyncSlices()
        {
            for (int k = 0; k < slicesUsed; k++)
            {
                var cell = cells[sliceSources[k]];
                slices[k].enabled = cell.enabled;
                Vector3 scale = slices[k].transform.localScale;
                slices[k].transform.localScale = new Vector3(scale.x, cell.transform.localScale.y, scale.z);
            }
        }

        // Toutes les cases se referment en même temps, sur place
        private void UpdateClosing()
        {
            float closing = 1f - Mathf.Clamp01((Time.time - releaseTime) / closeDuration);
            bool anyOpen = false;
            if (launch != null)
                launch.enabled = false;
            for (int i = 0; i < cells.Length; i++)
            {
                var sr = cells[i];
                if (i >= releaseVisible || !sr.enabled)
                {
                    sr.enabled = false;
                    continue;
                }

                // Une case encore en train de s'ouvrir ne s'élargit plus : elle se referme depuis son épaisseur actuelle
                float thickness = Mathf.Min(OpenFactor(i), closing);
                if (thickness <= 0f)
                {
                    sr.enabled = false;
                    continue;
                }
                SetThickness(sr, thickness);
                anyOpen = true;
            }
            UpdateStartFiller();
            UpdateEndFiller(releaseVisible);
            SyncSlices();
            // Le bout devant le départ se referme avec lui
            if (tipExtension != null && tipExtension.enabled)
            {
                tipExtension.enabled = cells[0].enabled;
                var scale = tipExtension.transform.localScale;
                tipExtension.transform.localScale = new Vector3(scale.x, cells[0].transform.localScale.y, 1f);
            }

            if (!anyOpen)
                Destroy(gameObject);
        }

        // Toutes les cases s'élargissent ensemble (comme la fermeture) : une case sortie plus tard prend
        // directement l'épaisseur du reste du rayon
        private float OpenFactor(int index)
        {
            if (openDuration <= 0f || openStartTime < 0f)
                return 1f;
            return Mathf.Clamp01((Time.time - openStartTime) / openDuration);
        }

        // Épaisseur (perpendiculaire au rayon : y local, les sprites étant dessinés vers la droite), arrondie à un nombre pair
        // de pixels pour rester nette et centrée sur l'axe du rayon ; 2 px au minimum pour que le trait du début se voie
        private static void SetThickness(SpriteRenderer sr, float factor)
        {
            if (sr.sprite == null)
                return;
            float height = sr.sprite.rect.height;
            float pixels = factor >= 1f ? height : Mathf.Min(height, Mathf.Max(2f, Mathf.Round(height * factor / 2f) * 2f));
            sr.transform.localScale = new Vector3(1f, pixels / height, 1f);
        }

        private Vector2 CellCenter(int index)
        {
            return (Vector2)transform.position + direction * index;
        }

        private void DamageTarget(Collider2D target, Vector2 cellCenter)
        {
            damageTimer -= Time.deltaTime;
            if (damageTimer > 0f)
                return;
            damageTimer = damageInterval;
            damageTick = new object();

            var health = target.GetComponentInParent<Health>();
            if (health != null)
                HitHealth(health);

            if (canDestroyObstacles)
            {
                var destructibles = target.GetComponent<DestructibleTilemap>();
                if (destructibles != null)
                    destructibles.TakeDamage(cellCenter, damage);
            }
        }

        // Rayon du joueur : coup du joueur (alliés épargnés, compte comme un combat).
        // Rayon d'un ennemi : dégâts directs (Goku, alliés ; le combat est compté par le joueur quand il est blessé)
        private void HitHealth(Health health)
        {
            if (firedByEnemy && candyDuration > 0f)
            {
                // Rayon de Buu : aucun dégât ; le joueur devient bonbon (les autres cibles ne sont pas touchées)
                if (!health.IsDead && health.TryGetComponent(out CandyCurse candy))
                    candy.TryApply(candyDuration);
            }
            else if (!firedByEnemy)
            {
                PlayerCombat.Hit(health, damage, source: damageTick);
                FrostSlow.TryApply(health, frost);
            }
            else if (!health.IsDead)
                KiDrain.Hit(health, damage, kiDrainRatio);
        }

        // Rayon qui traverse : frappe une fois par intervalle chaque cible des cases 0 à count - 1 (à leur niveau).
        // Vrai s'il y a au moins une cible (ou un obstacle cassable) sur le trajet
        private bool DamageAll(int count)
        {
            var hits = new System.Collections.Generic.List<(Collider2D collider, Vector2 cellCenter)>();
            for (int i = 0; i < count && i < maxLength; i++)
            {
                foreach (var hit in Physics2D.OverlapCircleAll(CellCenter(i), hitRadius, hitLayers))
                {
                    if (HeightLevel.IsOnLevel(hit, cellLevels[i]))
                        hits.Add((hit, CellCenter(i)));
                }
            }

            if (hits.Count == 0)
            {
                // Rien sur le trajet : le prochain contact frappe tout de suite
                damageTimer = 0f;
                return false;
            }

            damageTimer -= Time.deltaTime;
            if (damageTimer > 0f)
                return true;
            damageTimer = damageInterval;
            damageTick = new object();

            // Une même cible peut avoir plusieurs colliders : on ne la frappe qu'une fois
            var hitTargets = new System.Collections.Generic.List<Health>();
            foreach (var (hit, cellCenter) in hits)
            {
                var health = hit.GetComponentInParent<Health>();
                if (health != null && !hitTargets.Contains(health))
                {
                    hitTargets.Add(health);
                    HitHealth(health);
                }
                if (canDestroyObstacles && hit.TryGetComponent(out DestructibleTilemap destructibles))
                    destructibles.TakeDamage(cellCenter, damage);
            }
            return true;
        }

        // Image manquante (Final Flash : ni tête, ni impact, ni traînée ; Makankosappo : ni tête, ni traînée) : le corps du rayon
        private Sprite OrBody(Sprite sprite)
        {
            return sprite != null ? sprite : CurrentBody();
        }

        // Image du corps à cet instant : en alternance si bodySprites est rempli
        private Sprite CurrentBody()
        {
            if (bodySprites.Length == 0)
                return bodySprite;
            return bodySprites[(int)(Time.time * animationFramesPerSecond) % bodySprites.Length];
        }

        private void UpdateSprites(int visible, bool isHitting, int trailIndex, bool underTarget)
        {
            int frame = impactSprites.Length > 0 ? (int)(Time.time * animationFramesPerSecond) % impactSprites.Length : 0;
            Sprite impactSprite = impactSprites.Length > 0 ? impactSprites[frame] : null;
            int last = visible - 1;

            for (int i = 0; i < cells.Length; i++)
            {
                var sr = cells[i];
                bool erased = IsReleased && i < trailIndex;
                if (i >= visible || erased)
                {
                    sr.enabled = false;
                    continue;
                }

                // 1re case qui apparaît : début de l'ouverture de tout le rayon
                if (!sr.enabled && openStartTime < 0f)
                    openStartTime = Time.time;
                sr.enabled = true;
                int cellLevel = cellLevels[i / segmentsPerCell];
                // Au-dessus des personnages (rang 0), départ compris : le joueur passe lui-même devant son départ
                // (ShooterSortingOffset) ; sous eux quand tout le rayon est sous une cible collée
                sr.sortingOrder = underTarget
                    ? cellLevel * LevelMap.SortingOrdersPerLevel - 1
                    : sortingOrder + cellLevel * LevelMap.SortingOrdersPerLevel;
                if (IsReleased && i == trailIndex && i != last)
                    sr.sprite = OrBody(releaseTrailSprite);
                else if (i == 0 && startSprites.Length > 0)
                    sr.sprite = OrBody(startSprites[(int)(Time.time * animationFramesPerSecond) % startSprites.Length]);
                else if (i == 0 && startSprite != null)
                    sr.sprite = startSprite;
                // En duel : bout fait de corps, caché par la boule (l'impact dépassait dessous, ex. pointes du Final Flash)
                else if (i == last && clash != null)
                    sr.sprite = CurrentBody();
                else if (i == last && (isHitting || impactAtTip))
                    sr.sprite = OrBody(impactSprite);
                else if (i == last && headSprites.Length > 0)
                    sr.sprite = headSprites[(int)(Time.time * animationFramesPerSecond) % headSprites.Length];
                else if (i == last)
                    sr.sprite = OrBody(headSprite);
                else
                    sr.sprite = CurrentBody();
                SetThickness(sr, OpenFactor(i));
                // Morceaux cachés sous le départ dessiné par direction (sauf l'impact, collé à une cible)
                if (launch != null && i < launchCoveredSegments && !(i == last && isHitting))
                    sr.enabled = false;
            }
            UpdateStartFiller();
        }

        // Départ dessiné par direction : affiché tant que la traînée ne l'a pas atteint, à l'ordre du 1er morceau.
        // Rayon arrêté : coupé au début de l'impact s'il dépasse (sa partie rayon continuait derrière l'impact)
        private void UpdateLaunch(int visible, int trailIndex, bool underTarget, bool isHitting)
        {
            if (launch == null)
                return;
            launch.enabled = visible > 0 && !(IsReleased && trailIndex > 0);
            if (!launch.enabled)
                return;
            Sprite sprite = launchSprites[(int)(Time.time * animationFramesPerSecond) % launchSprites.Length];
            Vector2 offset = (Vector2)LaunchOffsetPixels(direction) / 32f;
            launch.transform.position = transform.position + new Vector3(offset.x, offset.y, 0f);
            launch.sortingOrder = underTarget
                ? cellLevels[0] * LevelMap.SortingOrdersPerLevel - 1
                : sortingOrder + cellLevels[0] * LevelMap.SortingOrdersPerLevel;

            if (isHitting && sprite != null)
            {
                // Début de l'impact (bord arrière du dernier morceau), dans le sens du tir, depuis le centre du départ, en pixels
                int last = visible - 1;
                float impactStart = cells[last].transform.localPosition.x - 0.5f / segmentsPerCell;
                float launchCenter = Vector2.Dot(offset, direction);
                int keep = Mathf.RoundToInt((impactStart - launchCenter) * 32f) + launchCutMarginPixels;
                sprite = CutLaunch(sprite, keep);
            }
            launch.sprite = sprite;
        }

        // Image du départ raccourcie côté tir : garde sa moitié côté personnage plus keep pixels au-delà du centre
        // (même position à l'écran : seul le bout disparaît). keep au moins la moitié de l'image : rien n'est coupé
        private Sprite CutLaunch(Sprite sprite, int keep)
        {
            Rect rect = sprite.rect;
            bool vertical = direction.y != 0f;
            float half = (vertical ? rect.height : rect.width) / 2f;
            keep = Mathf.Max(0, keep);
            if (keep >= half)
                return sprite;
            if (cutLaunchSprites.TryGetValue((sprite, keep), out var cut))
                return cut;

            // Côté tir : droite / haut = fin du rectangle ; gauche / bas = début (on décale son origine)
            float length = half + keep;
            bool farIsEnd = direction.x > 0f || direction.y > 0f;
            Rect cutRect = rect;
            Vector2 pivot;
            if (vertical)
            {
                cutRect.height = length;
                if (!farIsEnd)
                    cutRect.y += half - keep;
                pivot = new Vector2(0.5f, (farIsEnd ? half : keep) / length);
            }
            else
            {
                cutRect.width = length;
                if (!farIsEnd)
                    cutRect.x += half - keep;
                pivot = new Vector2((farIsEnd ? half : keep) / length, 0.5f);
            }
            cut = Sprite.Create(sprite.texture, cutRect, pivot, sprite.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            cut.name = sprite.name + "_coupe";
            cutLaunchSprites[(sprite, keep)] = cut;
            return cut;
        }

        private void OnDestroy()
        {
            // Rayon détruit sans relâchement (changement de scène...) : ses vagues s'éteignent quand même
            WaterRipples.EndBeam(this);
            EndClash();
            ActiveBeams.Remove(this);
            foreach (var cut in cutLaunchSprites.Values)
                Destroy(cut);
            foreach (var cut in startImpactSprites.Values)
                Destroy(cut);
            foreach (var cut in cutFillerSprites.Values)
                Destroy(cut);
            foreach (var cut in cutEndFillerSprites.Values)
                Destroy(cut);
        }

        // Avancée du bout dans la case de la cible, en cases
        private float TipOverlap => Mathf.Min(targetOverlapPixels / 32f, 1f / segmentsPerCell);

        // Bout du rayon avancé de targetOverlapPixels dans la case de la cible ; les autres morceaux restent à leur place
        private void UpdateTipOverlap(int visible, bool overlapping)
        {
            if (targetOverlapPixels <= 0)
                return;
            int last = visible - 1;
            // Au plus un morceau, sinon le bouchage ne suffit plus
            float overlap = TipOverlap;
            bool behindTarget = (tipBehindTargetDirections & DirectionSide(direction)) != 0;

            // Seul le départ est affiché (Final Flash à une case libre de la cible) : il reste dans les mains,
            // un bout de corps raccourci à la longueur de l'avancée est posé devant lui, dans la case de la cible
            bool extendStart = overlapping && last == 0;
            overlapping &= last > 0;
            tipExtension.enabled = extendStart && cells[0].enabled;
            if (tipExtension.enabled)
            {
                var start = cells[0];
                // Du bord avant du départ (reculé vers les mains, vers le haut / bas) jusqu'à l'avancée dans la case de la cible
                float from = segmentPositions[0].x + 0.5f / segmentsPerCell;
                float to = 0.5f + overlap;
                tipExtension.transform.localPosition = new Vector3((from + to) / 2f, segmentPositions[0].y, 0f);
                tipExtension.sprite = CurrentBody();
                // Corps fait de colonnes identiques (Final Flash) : raccourci sans changer d'aspect
                tipExtension.transform.localScale = new Vector3((to - from) * segmentsPerCell, start.transform.localScale.y, 1f);
                tipExtension.sortingOrder = behindTarget
                    ? cellLevels[0] * LevelMap.SortingOrdersPerLevel - 1
                    : sortingOrder + cellLevels[0] * LevelMap.SortingOrdersPerLevel;
            }

            for (int i = 0; i < cells.Length; i++)
                cells[i].transform.localPosition = segmentPositions[i] + (overlapping && i == last ? new Vector3(overlap, 0f, 0f) : Vector3.zero);

            // Personnages au rang 0 de la tranche de leur niveau : un rang en dessous, la cible est dessinée devant le bout
            if (overlapping && behindTarget)
                cells[last].sortingOrder = cellLevels[last / segmentsPerCell] * LevelMap.SortingOrdersPerLevel - 1;

            // Bouchage collé au bord arrière du bout avancé (pas dessous : il se verrait dans ses parties transparentes)
            endFiller.enabled = overlapping;
            // (coupé, son pivot est son bord avant : EndFillerSprite)
            if (endFiller.enabled)
                endFiller.transform.localPosition = segmentPositions[last]
                    + new Vector3(overlap - (CutsEndFiller(last) ? 0.5f : 1f) / segmentsPerCell, 0f, 0f);
            UpdateEndFiller(visible);
        }

        // Collé à un ennemi ou à une case pleine : l'impact (2e morceau) recule d'autant que le départ vers les mains, collé à son bord
        // avant, à la place du bouchage du départ ; sinon il reprend sa place (s'il n'a pas été replacé par l'avancée du bout)
        private void UpdateImpactAgainstStart(int visible)
        {
            if (segmentsPerCell < 2 || startAlong >= 0f)
                return;
            bool against = impactAgainstStart && visible == 2;
            if (against || targetOverlapPixels <= 0)
                cells[1].transform.localPosition = segmentPositions[1] + (against ? new Vector3(startAlong, 0f, 0f) : Vector3.zero);
            if (against && startFiller != null)
                startFiller.enabled = false;
            if (against)
                foreach (var extraFiller in extraStartFillers)
                    extraFiller.enabled = false;
        }

        // Un seul morceau affiché (le départ) contre un obstacle : l'impact n'a pas de morceau à lui, il est posé par-dessus le départ,
        // son bord avant au point de contact : bout de corps avancé dans la cible, bord avant de la case (mur), ou bord avant du départ (collé)
        private void UpdateStartImpact(int visible)
        {
            if (startImpact == null)
                return;
            int frame = (int)(Time.time * animationFramesPerSecond) % impactSprites.Length;
            Sprite source = impactSprites[frame];
            startImpact.enabled = visible == 1 && hittingNow && clash == null && cells[0].enabled && cells[0].sprite == startSprite
                && startSprite != null && source != null;
            if (!startImpact.enabled)
                return;

            float contact;
            if (tipExtension != null && tipExtension.enabled)
                contact = 0.5f + Mathf.Min(targetOverlapPixels / 32f, 1f);
            else if (blockedIndexNow == 1)
                contact = 0.5f;
            else
                contact = segmentPositions[0].x + 0.5f;
            startImpact.sprite = StartImpactSprite(source);
            startImpact.transform.localPosition = new Vector3(contact, segmentPositions[0].y, 0f);
            startImpact.transform.localScale = cells[0].transform.localScale;

            // Devant le départ (rang des impacts) ; rayon sous la cible : départ et bout de corps descendus d'un rang, impact à leur place
            int order = cells[0].sortingOrder;
            if (underTargetNow)
            {
                cells[0].sortingOrder = order - 1;
                if (tipExtension != null && tipExtension.enabled)
                    tipExtension.sortingOrder = order - 1;
                startImpact.sortingOrder = order;
            }
            else
                startImpact.sortingOrder = order + 1;
        }

        // Moitié avant de l'image d'impact, pivot sur son bord avant (créée une fois par image)
        private Sprite StartImpactSprite(Sprite source)
        {
            if (startImpactSprites.TryGetValue(source, out var cut))
                return cut;
            Rect r = source.rect;
            var rect = new Rect(r.x + StartImpactFromColumn, r.y, r.width - StartImpactFromColumn, r.height);
            cut = Sprite.Create(source.texture, rect, new Vector2(1f, 0.5f), source.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            cut.name = source.name + "_depart";
            startImpactSprites[source] = cut;
            return cut;
        }

        // Le bouchage du bout prend le corps, l'épaisseur et l'ordre le plus bas des deux morceaux voisins.
        // Pas en dessous : il passerait sous la cible ou le joueur ; ce qu'il recouvre du morceau d'avant est le même corps
        private void UpdateEndFiller(int visible)
        {
            if (endFiller == null || !endFiller.enabled)
                return;
            int last = visible - 1;
            var previous = cells[last - 1];
            var tip = cells[last];
            // Traînée arrivée sur le morceau d'avant : plus rien à boucher
            if (!tip.enabled || !previous.enabled)
            {
                endFiller.enabled = false;
                return;
            }
            Sprite body = CurrentBody();
            endFiller.sprite = CutsEndFiller(last) && body != null ? EndFillerSprite(body) : body;
            endFiller.sortingOrder = Mathf.Min(previous.sortingOrder, tip.sortingOrder);
            endFiller.transform.localScale = tip.transform.localScale;
        }

        // Bout juste après le départ : un bouchage entier recouvrirait le départ et dépasserait de son arrière arrondi
        // (Final Flash à 2 cases). Seulement à un morceau par case : à 2 (Buu, Kamehameha), il complète l'arrière du rayon
        private bool CutsEndFiller(int last)
        {
            return last == 1 && segmentsPerCell == 1;
        }

        // Colonnes du corps côté bout, sur la largeur de l'avancée, pivot sur leur bord avant
        private Sprite EndFillerSprite(Sprite body)
        {
            if (cutEndFillerSprites.TryGetValue(body, out var cut))
                return cut;
            Rect r = body.rect;
            float width = Mathf.Min(Mathf.Round(TipOverlap * 32f), r.width);
            cut = Sprite.Create(body.texture, new Rect(r.xMax - width, r.y, width, r.height), new Vector2(1f, 0.5f),
                body.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            cut.name = body.name + "_bouchage_bout";
            cutEndFillerSprites[body] = cut;
            return cut;
        }

        // Le morceau de bouchage n'a de sens qu'entre le départ et le morceau suivant : affiché quand les deux le sont
        // (sinon, collé à un mur, il dépasserait devant le départ), avec l'épaisseur du morceau suivant et le même ordre
        // (pas en dessous : il passerait sous les personnages ; ce qu'il recouvre du morceau suivant est le même corps)
        private void UpdateStartFiller()
        {
            if (startFiller == null)
                return;
            var start = cells[0];
            var next = cells[1];
            startFiller.enabled = start.enabled && next.enabled;
            Sprite body = CurrentBody();
            foreach (var extraFiller in extraStartFillers)
            {
                extraFiller.enabled = startFiller.enabled;
                extraFiller.sprite = body;
                extraFiller.sortingOrder = Mathf.Min(start.sortingOrder, next.sortingOrder);
                extraFiller.transform.localScale = next.transform.localScale;
            }
            if (!startFiller.enabled)
                return;
            // Morceau suivant qui n'est pas du corps (impact, bout) : un morceau entier le recouvrirait (vers le haut, il passe devant) ;
            // le bouchage est coupé à la largeur du trou, collé au bord avant du départ
            bool cut = next.sprite != body && body != null && startFillerGapPixels > 0;
            float segmentLength = 1f / segmentsPerCell;
            startFiller.sprite = cut ? CutFillerSprite(body) : body;
            startFiller.transform.localPosition = cut
                ? startFillerPosition - new Vector3(0.5f * segmentLength, 0f, 0f)
                : startFillerPosition;
            startFiller.sortingOrder = Mathf.Min(start.sortingOrder, next.sortingOrder);
            startFiller.transform.localScale = next.transform.localScale;
        }

        // Colonnes du corps côté départ, sur la largeur du trou, pivot sur leur bord arrière
        private Sprite CutFillerSprite(Sprite body)
        {
            if (cutFillerSprites.TryGetValue(body, out var cut))
                return cut;
            Rect r = body.rect;
            var rect = new Rect(r.x, r.y, Mathf.Min(startFillerGapPixels, r.width), r.height);
            cut = Sprite.Create(body.texture, rect, new Vector2(0f, 0.5f), body.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            cut.name = body.name + "_bouchage";
            cutFillerSprites[body] = cut;
            return cut;
        }
    }
}

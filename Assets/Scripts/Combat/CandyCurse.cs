using UnityEngine;

namespace DBZ.Combat
{
    // Bonbon (2026-12-04, rayon de l'antenne de Majin Buu) : posé sur le prefab Player.
    // Touché par un rayon qui a candyDuration (KamehamehaBeam) : le perso est affiché en bonbon (planche bonbon, ou bonbon2 / bonbon3 tirés au hasard à chaque transformation (2026-12-05), mêmes
    // images dans toutes les directions : en boucle quand il avance, image 0 à l'arrêt) ; il peut seulement se déplacer
    // (PlayerController.IsCandy bloque coups, techniques, transformation, retour, vol, fusion). Touché de nouveau :
    // durée repartie ; vitesse réduite (speedMultiplier, lu par PlayerController). Fin : explosion d'ennemi (enemy_explo),
    // le perso réapparaît caché par la grosse boule, puis immunité. L'Animator continue dessous (image remplacée en
    // LateUpdate), le perso retrouve donc tout de suite la bonne image à la fin. Mort : tout est rendu aussitôt
    [RequireComponent(typeof(Health), typeof(SpriteRenderer))]
    [DefaultExecutionOrder(100)]
    public class CandyCurse : MonoBehaviour
    {
        public const string StatusName = "candy";

        // Un bonbon = ses images (mêmes dans toutes les directions)
        [System.Serializable]
        private class CandyFrames
        {
            public Sprite[] frames = new Sprite[0];
        }

        [Tooltip("Bonbon n° 1 (bonbon_0…4), les mêmes images dans toutes les directions")]
        [SerializeField] private Sprite[] frames = new Sprite[0];
        [Tooltip("Autres bonbons (bonbon2, bonbon3…) : à chaque transformation, un bonbon tiré au hasard parmi le n° 1 et ceux-ci")]
        [SerializeField] private CandyFrames[] otherCandies = new CandyFrames[0];
        [Tooltip("Vitesse des images quand il avance (images par seconde) ; à l'arrêt : image 0")]
        [Min(0.1f)]
        [SerializeField] private float walkFramesPerSecond = 10f;
        [Tooltip("Vitesse de marche / course en bonbon, multipliée (0,3 = environ 1,2 case/s au lieu de 4)")]
        [Range(0.05f, 1f)]
        [SerializeField] private float speedMultiplier = 0.3f;
        [Tooltip("Après la fin : temps sans nouveau bonbon possible (secondes)")]
        [SerializeField] private float immunityDuration = 1f;
        [Tooltip("Icône au-dessus du personnage (vide = aucune)")]
        [SerializeField] private Sprite icon;
        [Tooltip("« Pouf » à la fin, joué une fois dans cet ordre (enemy_explo_0…3 : explosion d'ennemi)")]
        [SerializeField] private Sprite[] poofFrames = new Sprite[0];
        [SerializeField] private float poofFramesPerSecond = 12f;
        [Tooltip("Image du « pouf » où le perso réapparaît (cachée par elle : la grosse boule) ; le bonbon reste jusque-là")]
        [Min(0)]
        [SerializeField] private int revealFrame = 2;
        [Tooltip("Centre du « pouf », en pixels depuis le centre de la case")]
        [SerializeField] private Vector2Int poofOffsetPixels = new Vector2Int(0, -2);

        private Health health;
        private SpriteRenderer spriteRenderer;
        private float endTime = -1f;
        // Fin en cours : « pouf » lancé, perso montré à cet instant (< 0 = pas de fin en cours)
        private float revealTime = -1f;
        private float immuneUntil = float.MinValue;
        private Vector3 lastPosition;
        private float walkTime;
        private float stillTime;
        // Images du bonbon tiré pour cette transformation
        private Sprite[] current = new Sprite[0];

        public bool IsCandy => endTime >= 0f;
        // Avalé par Majin Buu (CandyChaser) : caché, immobile, intouchable ; le bonbon ne finit pas tout seul
        public bool IsEaten { get; private set; }
        // Encore attrapable : bonbon, ni avalé ni en train de finir (« pouf »)
        public bool CanBeEaten => IsCandy && !IsEaten && revealTime < 0f && !health.IsDead;
        public float SpeedMultiplier => speedMultiplier;

        private void Awake()
        {
            health = GetComponent<Health>();
            spriteRenderer = GetComponent<SpriteRenderer>();
        }

        private void OnEnable() => health.Died += OnDied;

        private void OnDisable()
        {
            health.Died -= OnDied;
            SetEaten(false);
            endTime = revealTime = -1f;
        }

        // Refusé : mort, encore protégé, sans images. Déjà bonbon : durée repartie
        public bool TryApply(float duration)
        {
            if (duration <= 0f || health.IsDead || frames.Length == 0)
                return false;
            if (!IsCandy && Time.time < immuneUntil)
                return false;
            if (IsEaten)
                return true;
            // Retouché pendant le « pouf » : il reste bonbon (le pouf se finit tout seul)
            revealTime = -1f;
            if (!IsCandy)
            {
                current = PickCandy();
                lastPosition = transform.position;
                walkTime = 0f;
            }
            endTime = Time.time + duration;
            if (icon != null)
                StatusEffects.Of(health).Add(StatusName, duration, icon);
            return true;
        }

        private void LateUpdate()
        {
            if (!IsCandy)
                return;
            if (IsEaten)
                return;
            if (revealTime < 0f && Time.time >= endTime)
                StartPoof();
            if (revealTime >= 0f && Time.time >= revealTime)
            {
                endTime = revealTime = -1f;
                immuneUntil = Time.time + immunityDuration;
                return;
            }
            // Avance s'il a bougé à cette image (ou il y a très peu : pas d'image 0 entre deux cases)
            bool moved = (transform.position - lastPosition).sqrMagnitude > 0.000001f;
            lastPosition = transform.position;
            stillTime = moved ? 0f : stillTime + Time.deltaTime;
            if (stillTime < 0.1f)
            {
                walkTime += Time.deltaTime;
                spriteRenderer.sprite = current[(int)(walkTime * walkFramesPerSecond) % current.Length];
            }
            else
            {
                walkTime = 0f;
                spriteRenderer.sprite = current[0];
            }
        }

        // Attrapé par Majin Buu : disparaît dans sa main. Faux si ce n'est pas (ou plus) un bonbon
        public bool Swallow()
        {
            if (!CanBeEaten)
                return false;
            SetEaten(true);
            return true;
        }

        // Fin du repas : il réapparaît sur sa case avec le « pouf », comme à la fin normale du bonbon
        public void ReleaseFromMeal()
        {
            if (!IsEaten)
                return;
            SetEaten(false);
            spriteRenderer.sprite = current[0];
            endTime = Time.time;
            StartPoof();
        }

        // Tirage au hasard parmi les bonbons qui ont des images
        private Sprite[] PickCandy()
        {
            int count = 1;
            foreach (var candy in otherCandies)
                if (candy != null && candy.frames != null && candy.frames.Length > 0)
                    count++;
            int pick = Random.Range(0, count);
            if (pick == 0)
                return frames;
            foreach (var candy in otherCandies)
                if (candy != null && candy.frames != null && candy.frames.Length > 0 && --pick == 0)
                    return candy.frames;
            return frames;
        }

        private void SetEaten(bool eaten)
        {
            if (IsEaten == eaten)
                return;
            IsEaten = eaten;
            spriteRenderer.enabled = !eaten;
            health.IsInvulnerable = eaten;
        }

        // Explosion posée sur le bonbon ; le perso sera montré à revealFrame
        private void StartPoof()
        {
            revealTime = Time.time + (poofFrames.Length > 0 ? Mathf.Min(revealFrame, poofFrames.Length - 1) / poofFramesPerSecond : 0f);
            if (poofFrames.Length == 0)
                return;
            var piece = new GameObject("CandyPoof");
            piece.transform.position = transform.position + new Vector3(poofOffsetPixels.x, poofOffsetPixels.y, 0f) / 32f;
            var sr = piece.AddComponent<SpriteRenderer>();
            sr.sortingLayerName = spriteRenderer.sortingLayerName;
            sr.sortingOrder = spriteRenderer.sortingOrder + 1;
            piece.AddComponent<OneShotEffect>().Play(poofFrames, poofFramesPerSecond);
        }

        private void OnDied()
        {
            SetEaten(false);
            endTime = revealTime = -1f;
        }
    }
}

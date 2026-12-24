using System.Collections;
using System.Collections.Generic;
using DBZ.Combat;
using DBZ.World;
using UnityEngine;

namespace DBZ.Enemies
{
    // Blister (intérieur de Majin Buu, 2026-12-04) : cellule fixe sur sa case, toujours touchable, ne frappe pas.
    // Pulse en boucle (idleFrames) ; Goku à moins de activationRange cases : toutes les spitInterval secondes, crache une
    // Enzime (spitFrame affichée spitDuration) qui saute en cloche sur une case libre à spawnDistance pas, puis devient
    // un ennemi normal (EnemyController). Au plus maxEnzimes en vie par Blister. À sa mort, ses Enzimes restent.
    // Sans Animator : images posées par ce script (LateUpdate : ballon de Gotenks / étourdi = image figée)
    [RequireComponent(typeof(Health), typeof(SpriteRenderer))]
    public class Blister : MonoBehaviour
    {
        private const float PixelsPerUnit = 32f;

        [Header("Images")]
        [Tooltip("Attente, en boucle (blister_0, blister_1)")]
        [SerializeField] private Sprite[] idleFrames;
        [SerializeField] private float idleFramesPerSecond = 3f;
        [Tooltip("Image du crachat (blister_2)")]
        [SerializeField] private Sprite spitFrame;
        [Tooltip("Durée d'affichage de l'image du crachat, en secondes")]
        [SerializeField] private float spitDuration = 0.3f;

        [Header("Crachat d'Enzimes")]
        [SerializeField] private GameObject enzimePrefab;
        [Tooltip("Temps entre deux crachats, en secondes")]
        [SerializeField] private float spitInterval = 4f;
        [Tooltip("Délai avant le premier crachat, une fois Goku à portée, en secondes")]
        [SerializeField] private float firstDelay = 1.5f;
        [Tooltip("Nombre maximal d'Enzimes en vie crachées par ce Blister")]
        [SerializeField] private int maxEnzimes = 3;
        [Tooltip("Distance d'arrivée de l'Enzime, en pas depuis sa case (de ... à ...) : cases libres atteignables à pied")]
        [SerializeField] private Vector2Int spawnDistance = new Vector2Int(1, 2);
        [Tooltip("Goku à moins de cette distance (cases, sans diagonale) : le Blister crache")]
        [SerializeField] private int activationRange = 10;
        [Tooltip("Durée du saut de l'Enzime, en secondes")]
        [SerializeField] private float hopDuration = 0.4f;
        [Tooltip("Hauteur du saut au milieu, en pixels")]
        [SerializeField] private float hopHeightPixels = 14f;
        [Tooltip("Départ du saut, en pixels depuis le centre du Blister (sa bouche)")]
        [SerializeField] private Vector2 mouthPixels = new Vector2(8f, 2f);
        [Tooltip("Layer(s) des objets qui bloquent une case (ennemis, cibles) : pas d'arrivée dessus")]
        [SerializeField] private LayerMask solidObjectsLayer;

        private Health health;
        private SpriteRenderer spriteRenderer;
        private HeightLevel heightLevel;
        private PlayerController player;
        private Health playerHealth;
        private int level;
        private float spitUntil = -1f;
        private float nextSpitTime = -1f;
        private readonly List<Health> enzimes = new List<Health>();
        // Enzimes en plein saut : posées d'un coup si le Blister disparaît avant la fin (mort)
        private readonly List<EnemyController> hopping = new List<EnemyController>();

        private void Awake()
        {
            health = GetComponent<Health>();
            spriteRenderer = GetComponent<SpriteRenderer>();
            heightLevel = GetComponent<HeightLevel>();
            // Recentré sur sa case, comme les autres
            var pos = transform.position;
            transform.position = new Vector3(Mathf.Floor(pos.x) + 0.5f, Mathf.Floor(pos.y) + 0.5f, pos.z);
        }

        private void Start()
        {
            var playerObject = GameObject.FindWithTag("Player");
            if (playerObject != null)
            {
                player = playerObject.GetComponent<PlayerController>();
                playerHealth = playerObject.GetComponent<Health>();
            }
            level = LevelMap.LevelAfterEntering(transform.position, 0);
            if (heightLevel != null)
                heightLevel.Level = level;
            spriteRenderer.sortingOrder += level * LevelMap.SortingOrdersPerLevel;
            // Pulsations décalées d'un Blister à l'autre
            idleOffset = Random.value * 10f;
        }

        private float idleOffset;

        private void Update()
        {
            if (health.IsDead || player == null || StatusEffects.IsLockedOn(gameObject) || SceneTransition.IsTransitioning)
                return;
            if ((playerHealth != null && playerHealth.IsDead) || player.IsFlying)
            {
                nextSpitTime = -1f;
                return;
            }
            Vector3 delta = player.OccupiedCell - transform.position;
            int distance = Mathf.RoundToInt(Mathf.Abs(delta.x) + Mathf.Abs(delta.y));
            if (distance > activationRange)
            {
                nextSpitTime = -1f;
                return;
            }
            if (nextSpitTime < 0f)
                nextSpitTime = Time.time + firstDelay;
            if (Time.time < nextSpitTime)
                return;

            nextSpitTime = Time.time + spitInterval;
            enzimes.RemoveAll(e => e == null || e.IsDead);
            if (enzimePrefab == null || enzimes.Count >= maxEnzimes)
                return;
            List<Vector2Int> cells = SpawnCells.Pick(transform.position, level, spawnDistance, 1, solidObjectsLayer, transform);
            if (cells.Count == 0)
                return;
            Spit(cells[0]);
        }

        private void Spit(Vector2Int cell)
        {
            spitUntil = Time.time + spitDuration;
            Vector3 target = new Vector3(cell.x + 0.5f, cell.y + 0.5f, 0f);
            // Posée tout de suite sur sa case d'arrivée (case réservée, collider), affichée en vol jusqu'à l'arrivée
            var go = Instantiate(enzimePrefab, target, Quaternion.identity);
            if (go.TryGetComponent(out Health h))
                enzimes.Add(h);
            if (go.TryGetComponent(out EnemyController controller))
                StartCoroutine(Hop(controller, h, target));
        }

        // Saut en cloche de la bouche du Blister à la case d'arrivée : immobile et intouchable pendant le vol
        private IEnumerator Hop(EnemyController controller, Health enzimeHealth, Vector3 target)
        {
            hopping.Add(controller);
            controller.IsPaused = true;
            if (enzimeHealth != null)
                enzimeHealth.IsInvulnerable = true;
            Vector3 mouth = transform.position;
            Vector2 offset = mouthPixels;
            if (target.x < transform.position.x)
                offset.x = -offset.x;
            mouth += (Vector3)(offset / PixelsPerUnit);
            float start = Time.time;
            while (controller != null)
            {
                float t = hopDuration > 0f ? (Time.time - start) / hopDuration : 1f;
                if (t >= 1f)
                    break;
                Vector3 p = Vector3.Lerp(mouth, target, t);
                p.y += 4f * t * (1f - t) * hopHeightPixels / PixelsPerUnit;
                // Au pixel
                p.x = Mathf.Round(p.x * PixelsPerUnit) / PixelsPerUnit;
                p.y = Mathf.Round(p.y * PixelsPerUnit) / PixelsPerUnit;
                controller.MoveDuringSpecial(p, target);
                yield return null;
            }
            Land(controller);
        }

        private void Land(EnemyController controller)
        {
            hopping.Remove(controller);
            if (controller == null)
                return;
            controller.SnapToTargetCell();
            if (controller.TryGetComponent(out Health enzimeHealth))
                enzimeHealth.IsInvulnerable = false;
            controller.IsPaused = false;
        }

        private void OnEnable() => EnemyCensus.Add(health, spriteRenderer);

        private void OnDisable()
        {
            EnemyCensus.Remove(health);
            StopAllCoroutines();
            for (int i = hopping.Count - 1; i >= 0; i--)
                Land(hopping[i]);
        }

        private void LateUpdate()
        {
            if (health.IsDead || StatusEffects.IsLockedOn(gameObject))
                return;
            if (Time.time < spitUntil && spitFrame != null)
            {
                spriteRenderer.sprite = spitFrame;
                return;
            }
            if (idleFrames != null && idleFrames.Length > 0)
                spriteRenderer.sprite = idleFrames[(int)((Time.time + idleOffset) * idleFramesPerSecond) % idleFrames.Length];
        }
    }
}

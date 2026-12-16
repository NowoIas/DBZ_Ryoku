using DBZ.Combat;
using UnityEngine;

namespace DBZ.Enemies
{
    // Traînée de fumée d'une roquette (Henchman, 2026-12-16) : une petite bouffée posée au cul de la roquette tous les
    // quelques pixels parcourus ; chaque bouffée reste sur place, joue ses images (étincelle → fumée → grains) et
    // disparaît seule (OneShotEffect), même si la roquette a explosé entre-temps
    [RequireComponent(typeof(Projectile))]
    public class RocketTrail : MonoBehaviour
    {
        [Tooltip("Images d'une bouffée (rocket_smoke_0 … 4)")]
        [SerializeField] private Sprite[] frames;
        [Tooltip("Images par seconde d'une bouffée")]
        [SerializeField] private float framesPerSecond = 12f;
        [Tooltip("Une bouffée tous les ... pixels parcourus")]
        [SerializeField] private float spacingPixels = 4f;
        [Tooltip("Bouffée posée tant de pixels derrière le centre de la roquette (son cul)")]
        [SerializeField] private float tailPixels = 7f;
        [Tooltip("Écart au hasard de chaque bouffée, en pixels")]
        [SerializeField] private int jitterPixels = 1;
        [Tooltip("Ordre d'affichage des bouffées par rapport à la roquette (négatif = derrière)")]
        [SerializeField] private int sortingOffset = -1;

        private const float PixelsPerUnit = 32f;

        private Projectile projectile;
        private SpriteRenderer body;
        private Vector3 lastPosition;
        private float carried;
        private bool started;

        private void Awake()
        {
            projectile = GetComponent<Projectile>();
            body = GetComponent<SpriteRenderer>();
        }

        private void LateUpdate()
        {
            if (frames == null || frames.Length == 0)
                return;
            Vector2 dir = projectile.Direction;
            if (dir == Vector2.zero)
                return;
            if (!started)
            {
                started = true;
                lastPosition = transform.position;
                Spawn(dir);
                return;
            }
            carried += Vector3.Distance(transform.position, lastPosition) * PixelsPerUnit;
            lastPosition = transform.position;
            while (carried >= spacingPixels)
            {
                carried -= spacingPixels;
                Spawn(dir);
            }
        }

        private void Spawn(Vector2 dir)
        {
            Vector2 offset = -dir.normalized * tailPixels + new Vector2(Random.Range(-jitterPixels, jitterPixels + 1), Random.Range(-jitterPixels, jitterPixels + 1));
            Vector3 p = transform.position + (Vector3)(offset / PixelsPerUnit);
            p = new Vector3(Mathf.Round(p.x * PixelsPerUnit) / PixelsPerUnit, Mathf.Round(p.y * PixelsPerUnit) / PixelsPerUnit, 0f);
            var go = new GameObject("RocketSmoke");
            go.transform.position = p;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingLayerID = body.sortingLayerID;
            sr.sortingOrder = body.sortingOrder + sortingOffset;
            go.AddComponent<OneShotEffect>().Play(frames, framesPerSecond);
        }
    }
}

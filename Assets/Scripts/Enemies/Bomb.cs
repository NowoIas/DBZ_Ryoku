using DBZ.Combat;
using DBZ.World;
using UnityEngine;

namespace DBZ.Enemies
{
    // Bombe de TigerBandit (2026-12-16) : objet indépendant (continue même si le lanceur meurt).
    // Vol en cloche jusqu'à sa case (au-dessus des persos, petite ombre au sol), deux petits rebonds sur place comme les
    // zénis, puis mèche (images p1 qui défilent vite) et explosion : une explosion grise au centre, un petit cratère au
    // sol qui s'efface tout seul, et des dégâts à Goku s'il est sur la case de la bombe ou l'une des 8 autour, à son niveau
    public class Bomb : MonoBehaviour
    {
        [System.Serializable]
        public class Settings
        {
            [Tooltip("Images de la bombe (p1_0 … p1_3) : la 1re en vol, toutes en boucle pendant la mèche")]
            public Sprite[] frames;
            [Tooltip("Ombre au sol, sous la bombe, pendant tout son trajet et la mèche (vide = sans ombre)")]
            public Sprite shadow;
            [Tooltip("Ombre : tant de pixels sous le centre de la bombe posée (juste sous elle)")]
            public float shadowOffsetPixels = -7f;
            [Tooltip("Opacité de l'ombre (multiplie celle de l'image)")]
            [Range(0f, 1f)] public float shadowAlpha = 0.6f;
            [Tooltip("Durée du vol en cloche (s)")]
            public float flightDuration = 0.5f;
            [Tooltip("Hauteur du vol (px)")]
            public float arcHeightPixels = 20f;
            [Tooltip("Rebonds sur place : hauteur (px) et durée (s) de chacun")]
            public float[] bounceHeightsPixels = { 6f, 3f };
            public float[] bounceDurations = { 0.15f, 0.1f };
            [Tooltip("Durée de la mèche au sol avant l'explosion (s)")]
            public float fuseDuration = 1f;
            [Tooltip("Images de la mèche par seconde")]
            public float fuseFramesPerSecond = 12f;
            [Tooltip("Bombe posée : centre à tant de pixels du centre de la case (négatif = plus bas)")]
            public float groundOffsetPixels = -6f;
            [Tooltip("Dégâts à Goku sur la case de la bombe ou les 8 autour")]
            public float damage = 12f;
            [Tooltip("Explosion grise (Prefabs/Common/Enemies/EnemyExplosion)")]
            public GameObject explosionPrefab;
            [Tooltip("Cratère laissé au sol (images jouées une fois), vide = aucun")]
            public Sprite[] craterFrames;
            public float craterFramesPerSecond = 30f;
            [Tooltip("Cratère : tant de pixels sous le centre de la case")]
            public float craterDropPixels = 8f;
        }

        private const float PixelsPerUnit = 32f;

        private Settings settings;
        private Vector3 start;
        private Vector3 cell;        // centre de la case d'arrivée
        private int level;
        private SpriteRenderer body;
        private SpriteRenderer shadow;
        private float time;
        private int phase;           // 0 vol, 1.. rebonds, puis mèche
        private float phaseStart;

        public static void Spawn(Settings settings, Vector3 start, Vector3 targetCell, int level)
        {
            var go = new GameObject("Bomb");
            var bomb = go.AddComponent<Bomb>();
            bomb.settings = settings;
            bomb.start = start;
            bomb.cell = targetCell;
            bomb.level = level;
            bomb.body = go.AddComponent<SpriteRenderer>();
            bomb.body.sprite = settings.frames != null && settings.frames.Length > 0 ? settings.frames[0] : null;
            bomb.body.sortingLayerName = "player";
            // En l'air : au-dessus des persos de son niveau (rang des impacts, comme les zénis en vol)
            bomb.body.sortingOrder = level * LevelMap.SortingOrdersPerLevel + 2;
            go.transform.position = start;
            if (settings.shadow != null)
            {
                var s = new GameObject("BombShadow");
                s.transform.SetParent(go.transform, false);
                bomb.shadow = s.AddComponent<SpriteRenderer>();
                bomb.shadow.sprite = settings.shadow;
                bomb.shadow.sortingLayerName = "background";
                bomb.shadow.sortingOrder = 5;
                bomb.shadow.color = new Color(1f, 1f, 1f, settings.shadowAlpha);
            }
        }

        private Vector3 Ground => cell + new Vector3(0f, settings.groundOffsetPixels / PixelsPerUnit, 0f);

        private void Update()
        {
            time += Time.deltaTime;
            float t = time - phaseStart;
            int bounces = Mathf.Min(settings.bounceHeightsPixels.Length, settings.bounceDurations.Length);
            Vector3 ground = Ground;

            if (phase == 0)
            {
                float k = Mathf.Clamp01(t / Mathf.Max(0.01f, settings.flightDuration));
                Vector3 flat = Vector3.Lerp(start, ground, k);
                float height = 4f * settings.arcHeightPixels * k * (1f - k);
                SetPosition(flat, height);
                if (k >= 1f)
                    NextPhase();
                return;
            }
            if (phase <= bounces)
            {
                int i = phase - 1;
                float k = Mathf.Clamp01(t / Mathf.Max(0.01f, settings.bounceDurations[i]));
                SetPosition(ground, 4f * settings.bounceHeightsPixels[i] * k * (1f - k));
                if (k >= 1f)
                    NextPhase();
                return;
            }

            // Mèche au sol : les images défilent vite, puis explosion
            SetPosition(ground, 0f);
            body.sortingOrder = level * LevelMap.SortingOrdersPerLevel + 1;
            if (settings.frames != null && settings.frames.Length > 0)
                body.sprite = settings.frames[Mathf.FloorToInt(t * settings.fuseFramesPerSecond) % settings.frames.Length];
            if (t >= settings.fuseDuration)
                Explode();
        }

        private void NextPhase()
        {
            phase++;
            phaseStart = time;
        }

        // Position au sol + hauteur (px, au pixel) ; l'ombre reste au sol
        private void SetPosition(Vector3 groundPosition, float heightPixels)
        {
            float h = Mathf.Round(heightPixels) / PixelsPerUnit;
            transform.position = new Vector3(Mathf.Round(groundPosition.x * PixelsPerUnit) / PixelsPerUnit,
                Mathf.Round(groundPosition.y * PixelsPerUnit) / PixelsPerUnit + h, 0f);
            // Ombre au sol, juste sous la bombe (2026-12-16, util.) : visible aussi quand elle est posée
            if (shadow != null)
                shadow.transform.localPosition = new Vector3(0f, -h + settings.shadowOffsetPixels / PixelsPerUnit, 0f);
        }

        private void Explode()
        {
            if (settings.explosionPrefab != null)
            {
                var fx = Instantiate(settings.explosionPrefab, cell, Quaternion.identity);
                if (fx.TryGetComponent(out SpriteRenderer sr))
                {
                    sr.sortingLayerName = "player";
                    sr.sortingOrder = level * LevelMap.SortingOrdersPerLevel + 2;
                }
            }
            // Petit cratère au sol (niveau 0, pas dans l'eau / la montagne / un mur)
            if (settings.craterFrames != null && settings.craterFrames.Length > 0 && level == 0 && !CollisionMap.BlocksLanding(cell, level))
            {
                var crater = new GameObject("BombCrater");
                crater.transform.position = cell + new Vector3(0f, -settings.craterDropPixels / PixelsPerUnit, 0f);
                var sr = crater.AddComponent<SpriteRenderer>();
                sr.sortingLayerName = "background";
                sr.sortingOrder = 5;
                crater.AddComponent<OneShotEffect>().Play(settings.craterFrames, settings.craterFramesPerSecond);
            }
            // Goku sur la case de la bombe ou l'une des 8 autour, à son niveau
            var player = GameObject.FindWithTag("Player");
            if (player != null && player.TryGetComponent(out PlayerController pc) && pc.Level == level
                && player.TryGetComponent(out Health health) && !health.IsDead)
            {
                Vector3 p = pc.OccupiedCell;
                if (Mathf.Abs(Mathf.Floor(p.x) - Mathf.Floor(cell.x)) <= 1f && Mathf.Abs(Mathf.Floor(p.y) - Mathf.Floor(cell.y)) <= 1f)
                    KiDrain.Hit(health, settings.damage, 0f);
            }
            Destroy(gameObject);
        }
    }
}

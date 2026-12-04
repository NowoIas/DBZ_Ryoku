using UnityEngine;
using DBZ.Combat;

namespace DBZ.Player
{
    // Petits éclairs permanents (SSJ3 de Goku, SSJ2 de Vegeta) : tant que le perso est dans une forme qui en a
    // (CharacterData.formSparks), des salves de 1 ou 2 petits zigzags apparaissent au hasard sur la zone du corps,
    // devant le sprite, chacun en 2 images (vive puis pâle). Rien en vol, en fantôme, pendant une transformation
    // ou un retour, ni mort.
    public class FormSparks : MonoBehaviour
    {
        [Tooltip("Temps entre deux salves (s), tiré au hasard entre les deux valeurs")]
        [SerializeField] private Vector2 burstInterval = new Vector2(0.15f, 0.5f);
        [Tooltip("Chance qu'une salve compte 2 éclairs au lieu d'1")]
        [Range(0f, 1f)] [SerializeField] private float doubleChance = 0.33f;
        [Tooltip("Durée de chaque image d'un éclair (s) : 2 images, vive puis pâle")]
        [SerializeField] private float frameDuration = 1f / 12f;
        [Tooltip("Zone du corps en px : demi-largeur autour du centre")]
        [SerializeField] private int halfWidthPixels = 7;
        [Tooltip("Zone du corps en px : hauteur au-dessus des pieds (min, max)")]
        [SerializeField] private Vector2Int heightPixels = new Vector2Int(3, 26);
        [Tooltip("Décalage des pieds sous le centre de la case, en cases")]
        [SerializeField] private float feetOffset = -0.5f;

        private const int PoolSize = 6;

        private PlayerController controller;
        private PlayerKi ki;
        private Health health;
        private SpriteRenderer playerRenderer;
        private SpriteRenderer[] pool;
        private float[] born;
        private int[] variant;
        private Sprite[][] owner;     // jeu d'images de chaque éclair en cours
        private float nextBurst;

        private void Awake()
        {
            controller = GetComponent<PlayerController>();
            ki = GetComponent<PlayerKi>();
            health = GetComponent<Health>();
            playerRenderer = GetComponent<SpriteRenderer>();
            pool = new SpriteRenderer[PoolSize];
            born = new float[PoolSize];
            variant = new int[PoolSize];
            owner = new Sprite[PoolSize][];
            for (int i = 0; i < PoolSize; i++)
            {
                var child = new GameObject("FormSpark");
                child.transform.SetParent(transform, false);
                pool[i] = child.AddComponent<SpriteRenderer>();
                born[i] = -1f;
            }
        }

        private void LateUpdate()
        {
            var set = CurrentSet();
            float now = Time.time;
            if (set == null)
                nextBurst = now + Random.Range(burstInterval.x, burstInterval.y);
            else if (now >= nextBurst)
            {
                int count = Random.value < doubleChance ? 2 : 1;
                for (int k = 0; k < count; k++)
                    Spawn(set.frames, now);
                nextBurst = now + Random.Range(burstInterval.x, burstInterval.y);
            }

            for (int i = 0; i < PoolSize; i++)
            {
                if (born[i] < 0f)
                    continue;
                int step = Mathf.FloorToInt((now - born[i]) / frameDuration);
                // forme quittée (retour, vol…) : les éclairs en cours s'éteignent aussitôt
                if (step >= 2 || set == null)
                {
                    born[i] = -1f;
                    pool[i].sprite = null;
                    continue;
                }
                pool[i].sprite = owner[i][variant[i] * 2 + step];
                pool[i].sortingLayerName = playerRenderer.sortingLayerName;
                pool[i].sortingOrder = playerRenderer.sortingOrder + 1;
            }
        }

        private CharacterData.FormSparkSet CurrentSet()
        {
            if (controller == null || ki == null || controller.character == null)
                return null;
            if (controller.IsFlying || controller.IsGhost || controller.IsCandy || (health != null && health.IsDead))
                return null;
            if (ki.CurrentForm != PlayerKi.Form.Transformed)
                return null;
            return controller.character.GetFormSparks(ki.Level);
        }

        private void Spawn(Sprite[] frames, float now)
        {
            int slot = -1;
            for (int i = 0; i < PoolSize; i++)
                if (born[i] < 0f) { slot = i; break; }
            if (slot < 0)
                return;
            born[slot] = now;
            owner[slot] = frames;
            variant[slot] = Random.Range(0, frames.Length / 2);
            float x = Random.Range(-halfWidthPixels, halfWidthPixels + 1) / 32f;
            float y = feetOffset + Random.Range(heightPixels.x, heightPixels.y + 1) / 32f;
            pool[slot].transform.localPosition = new Vector3(x, y, 0f);
            pool[slot].sprite = frames[variant[slot] * 2];
            pool[slot].sortingLayerName = playerRenderer.sortingLayerName;
            pool[slot].sortingOrder = playerRenderer.sortingOrder + 1;
        }
    }
}

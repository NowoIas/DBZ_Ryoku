using UnityEngine;

namespace DBZ.Player
{
    // Montée de niveau (2026-12-20, version B validée sur GIF) : un anneau de lumière dorée monte des pieds au-dessus
    // de la tête en laissant des étincelles, petit éclat en haut (pixelfx holy/level-ring). Deux calques d'images
    // (derrière / devant le perso), enfants du joueur : l'effet le suit. Lancé par PlayerLevel.LevelUp.
    public class LevelUpEffect : MonoBehaviour
    {
        [Tooltip("Images derrière le perso (moitié arrière de l'anneau), dans l'ordre")]
        [SerializeField] private Sprite[] backFrames = new Sprite[0];
        [Tooltip("Images devant le perso (moitié avant, étincelles, éclat)")]
        [SerializeField] private Sprite[] frontFrames = new Sprite[0];
        [SerializeField] private float framesPerSecond = 30f;
        [Tooltip("Pieds sous le centre de la case, en cases (pivot des images = pieds)")]
        [SerializeField] private float feetOffset = -14f / 32f;

        private SpriteRenderer back, front, player;
        private float time = -1f;   // < 0 : rien en cours

        private void Awake()
        {
            player = GetComponent<SpriteRenderer>();
            back = CreateLayer("LevelUpBack");
            front = CreateLayer("LevelUpFront");
        }

        private void OnEnable() => PlayerLevel.LevelUp += OnLevelUp;
        private void OnDisable() => PlayerLevel.LevelUp -= OnLevelUp;

        private void OnLevelUp(int level) => time = 0f;   // plusieurs niveaux d'un coup : rejoué depuis le début

        private SpriteRenderer CreateLayer(string layerName)
        {
            var child = new GameObject(layerName);
            child.transform.SetParent(transform, false);
            child.transform.localPosition = new Vector3(0f, feetOffset, 0f);
            return child.AddComponent<SpriteRenderer>();
        }

        private void LateUpdate()
        {
            if (time < 0f) return;
            time += Time.deltaTime;
            int frame = Mathf.FloorToInt(time * framesPerSecond);
            int count = Mathf.Max(backFrames.Length, frontFrames.Length);
            if (frame >= count)
            {
                time = -1f;
                back.sprite = front.sprite = null;
                return;
            }
            // Même calque que le joueur (vol compris), juste derrière / devant lui
            if (player != null)
            {
                back.sortingLayerID = front.sortingLayerID = player.sortingLayerID;
                back.sortingOrder = player.sortingOrder - 1;
                front.sortingOrder = player.sortingOrder + 1;
            }
            back.sprite = frame < backFrames.Length ? backFrames[frame] : null;
            front.sprite = frame < frontFrames.Length ? frontFrames[frame] : null;
        }
    }
}

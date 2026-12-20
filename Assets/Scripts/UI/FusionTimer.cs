using UnityEngine;
using UIImage = UnityEngine.UI.Image;

namespace DBZ.UI
{
    // Chrono de la fusion : temps restant « m:ss » dans le cadre rouge, avec le chronomètre à gauche, sous l'horloge
    // (ClockPanel) ; caché sans fusion. Les barres des boss se placent dessous (ReservedHeight).
    public class FusionTimer : MonoBehaviour
    {
        [SerializeField] private Sprite frameSprite;
        [SerializeField] private Sprite iconSprite;
        [SerializeField] private PixelFont font;
        [SerializeField] private Color textColor = Color.white;
        [Tooltip("Joueur dont on affiche la fusion (vide = l'objet tagué Player)")]
        [SerializeField] private PlayerController player;

        // Hauteur occupée sous l'horloge (0 = chrono caché), lue par BossBar
        public static float ReservedHeight { get; private set; }

        private RectTransform rectTransform;
        private UIImage background, icon;
        private PixelText text;
        private int shownSeconds = int.MinValue;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => ReservedHeight = 0f;

        private void Awake()
        {
            rectTransform = (RectTransform)transform;
            ClockPanel.Build(transform, frameSprite, font, ClockPanel.ReservedHeight, out icon, out text);
            ClockPanel.SetIcon(icon, iconSprite);
            background = GetComponent<UIImage>();
            Show(-1);
        }

        private void OnDisable() => ReservedHeight = 0f;

        private void Update()
        {
            if (player == null)
            {
                var tagged = GameObject.FindWithTag("Player");
                if (tagged != null)
                    player = tagged.GetComponent<PlayerController>();
            }

            float timeLeft = player != null ? player.FusionTimeLeft : -1f;
            int seconds = timeLeft < 0f ? -1 : Mathf.CeilToInt(timeLeft);
            if (seconds != shownSeconds)
                Show(seconds);
            ClockPanel.Place(rectTransform, ClockPanel.ReservedHeight);
        }

        // seconds < 0 : chrono caché
        private void Show(int seconds)
        {
            shownSeconds = seconds;
            bool visible = seconds >= 0;
            background.enabled = visible;
            icon.enabled = visible && iconSprite != null;
            text.gameObject.SetActive(visible);
            if (visible) text.SetText($"{seconds / 60}:{seconds % 60:00}", textColor);
            ReservedHeight = visible ? ClockPanel.Step : 0f;
        }
    }
}

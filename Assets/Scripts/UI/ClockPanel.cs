using DBZ.World;
using UnityEngine;
using UIImage = UnityEngine.UI.Image;

namespace DBZ.UI
{
    // Horloge du HUD, en haut à droite : cadre bleu (planche gui/36 de l'util., ombre comprise), symbole du moment
    // de la journée à gauche, heure du jeu (GameClock) « HH:MM » à droite. Le chrono de fusion et les barres des boss
    // se placent dessous (ReservedHeight). Tout est créé au lancement.
    public class ClockPanel : MonoBehaviour
    {
        // Cadre : rectangle de 66×22 + ombre de 3 px (image de 69×25)
        public const int FrameWidth = 66;
        public const int FrameHeight = 22;
        private const int IconLeft = 3;
        private const int IconWidth = 18;
        private const int TextTop = 7;
        // Écart entre le haut de l'écran et le cadre, et entre le cadre (ombre comprise) et ce qui est dessous
        public const int TopMargin = 4;
        public const int RightMargin = 1;   // l'ombre déborde à droite : le rectangle bleu est à 4 px du bord
        public const int Step = FrameHeight + 4;

        [SerializeField] private Sprite frameSprite;
        [Tooltip("Symboles : lever (5h45-8h), soleil (8h-16h30), coucher (16h30-20h30), lune (20h30-5h45)")]
        [SerializeField] private Sprite sunriseIcon;
        [SerializeField] private Sprite sunIcon;
        [SerializeField] private Sprite sunsetIcon;
        [SerializeField] private Sprite moonIcon;
        [SerializeField] private PixelFont font;
        [SerializeField] private Color textColor = new Color32(236, 246, 255, 255);

        // Hauteur occupée en haut à droite (depuis TopMargin), lue par FusionTimer et BossBar
        public static float ReservedHeight { get; private set; }

        private UIImage icon;
        private PixelText text;
        private int shownMinute = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => ReservedHeight = 0f;

        private void Awake()
        {
            Build(transform, frameSprite, font, 0, out icon, out text);
        }

        private void OnEnable() => ReservedHeight = Step;
        private void OnDisable() => ReservedHeight = 0f;

        private void Update()
        {
            float hours = GameClock.Hours;
            int minute = Mathf.FloorToInt(hours * 60f);
            if (minute == shownMinute) return;
            shownMinute = minute;
            text.SetText($"{minute / 60:00}:{minute % 60:00}", textColor);
            SetIcon(icon, IconFor(hours));
        }

        private Sprite IconFor(float hours)
        {
            if (hours >= 5.75f && hours < 8f) return sunriseIcon;
            if (hours >= 8f && hours < 16.5f) return sunIcon;
            if (hours >= 16.5f && hours < 20.5f) return sunsetIcon;
            return moonIcon;
        }

        // Cadre + symbole + texte, ancré en haut à droite à y pixels sous TopMargin (partagé avec le chrono de fusion)
        public static void Build(Transform target, Sprite frame, PixelFont font, float y, out UIImage icon, out PixelText text)
        {
            var rect = (RectTransform)target;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 1f);
            rect.sizeDelta = frame != null ? frame.rect.size : new Vector2(FrameWidth + 3, FrameHeight + 3);
            Place(rect, y);
            var background = target.GetComponent<UIImage>();
            if (background == null) background = target.gameObject.AddComponent<UIImage>();
            background.sprite = frame;
            background.raycastTarget = false;

            var iconRect = CreateRect(target, "Icon");
            icon = iconRect.gameObject.AddComponent<UIImage>();
            icon.raycastTarget = false;

            var textRect = CreateRect(target, "Text");
            int left = IconLeft + IconWidth + 2;
            textRect.anchoredPosition = new Vector2(left, -TextTop);
            textRect.sizeDelta = new Vector2(FrameWidth - 3 - left, 8);
            text = textRect.gameObject.AddComponent<PixelText>();
            text.Configure(font, PixelText.Align.Center);
        }

        public static void Place(RectTransform rect, float y) =>
            rect.anchoredPosition = new Vector2(-RightMargin, -TopMargin - Mathf.Round(y));

        // Symbole à gauche, centré dans la hauteur du rectangle, au pixel
        public static void SetIcon(UIImage icon, Sprite sprite)
        {
            icon.sprite = sprite;
            icon.enabled = sprite != null;
            if (sprite == null) return;
            var size = sprite.rect.size;
            icon.rectTransform.sizeDelta = size;
            icon.rectTransform.anchoredPosition = new Vector2(IconLeft + Mathf.Floor((IconWidth - size.x) / 2f),
                                                              -Mathf.Floor((FrameHeight - size.y) / 2f));
        }

        private static RectTransform CreateRect(Transform parent, string objectName)
        {
            var go = new GameObject(objectName, typeof(RectTransform));
            var r = (RectTransform)go.transform;
            r.SetParent(parent, false);
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 1f);
            return r;
        }
    }
}

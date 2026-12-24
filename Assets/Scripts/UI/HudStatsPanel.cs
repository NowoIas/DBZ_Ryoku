using DBZ.Combat;
using DBZ.Player;
using UnityEngine;
using UIImage = UnityEngine.UI.Image;

namespace DBZ.UI
{
    // Extension du HUD (maquette validée le 2026-12-20) : panneau de 116 px (110 jusqu'au 2026-12-20) qui se déroule à gauche du cadre,
    // sous le portrait, avec 10 valeurs détaillées des stats (2 colonnes, une icône dorée chacune).
    // Bouton rond au coin bas-gauche du portrait : vide = fermé, vert = ouvert. État gardé entre scènes.
    // Sur l'objet StatsExtension, enfant de PlayerBars placé avant Frame (le cadre passe par-dessus).
    public class HudStatsPanel : MonoBehaviour
    {
        private const int Width = 116;
        private const int Height = 64;
        private const int Overlap = 16;           // px du panneau qui passent sous le portrait
        private static readonly int[] ColumnX = { 20, 63 };
        private const int FirstRowY = 10;         // haut de la 1re ligne, depuis le haut du panneau
        private const int RowStep = 10;
        private const int TextOffset = 11;        // icône 9 px + 2

        [SerializeField] private Sprite background;
        [Tooltip("Colonne de gauche puis de droite : coups, techniques, PV, régén. PV, critique / Ki, recharge Ki, déplacement, délais, vitesse d'attaque")]
        [SerializeField] private Sprite[] icons = new Sprite[10];
        [SerializeField] private Sprite buttonClosed;
        [SerializeField] private Sprite buttonOpen;
        [Tooltip("Bouton éclairci au survol")]
        [SerializeField] private Sprite buttonClosedHover;
        [SerializeField] private Sprite buttonOpenHover;
        [Tooltip("Ombre portée comme l'horloge et la barre de raccourcis (image noire 50 %, décalée de shadowOffset px, seulement hors du panneau)")]
        [SerializeField] private Sprite shadowSprite;
        [SerializeField] private int shadowOffset = 3;
        [Tooltip("Ombre du cadre (PlayerBars > FrameShadow) : seule (fermé) / cadre + extension réunis (ouvert, pas d'ombre doublée)")]
        [SerializeField] private Sprite frameShadowClosed;
        [SerializeField] private Sprite frameShadowOpen;
        [Tooltip("Coin bas-gauche du bouton, depuis le coin bas-gauche du cadre (px)")]
        [SerializeField] private Vector2Int buttonPosition = new Vector2Int(8, 5);
        [SerializeField] private PixelFont font;
        [SerializeField] private Color valueColor = new Color32(245, 235, 190, 255);
        [SerializeField] private float slideDuration = 0.15f;
        [SerializeField] private float refreshInterval = 0.25f;

        private static bool isOpen;
        private RectTransform sliding;
        private UIImage button;
        private UIImage panelShadow;
        private RectTransform shadowSliding;
        [Tooltip("Pendant le glissé, l'ombre de l'extension s'arrête là où commence celle du cadre (px depuis le bord gauche du cadre)")]
        [SerializeField] private int shadowClipX = 3;
        private RectTransform frameShadow;
        private MenuButton buttonHover;
        private readonly PixelText[] values = new PixelText[10];
        private float shown;            // 0 = rentré, 1 = sorti
        private float nextRefresh;
        private PlayerController player;
        private Health health;
        private PlayerKi ki;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => isOpen = false;

        private void Awake()
        {
            // Zone visible : à gauche du cadre, jusque sous le portrait ; le panneau rentre vers la droite et disparaît
            var rect = (RectTransform)transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
            // zone agrandie vers le bas de l'ombre (sinon coupée par le masque)
            rect.anchoredPosition = new Vector2(Overlap - Width, -shadowOffset);
            rect.sizeDelta = new Vector2(Width, Height + shadowOffset);
            gameObject.AddComponent<UnityEngine.UI.RectMask2D>();

            sliding = CreateRect(transform, "Panel", 0, shadowOffset, Width, Height);
            // Ombre dans une zone coupée à shadowClipX du cadre (jamais sous l'ombre du cadre), qui glisse avec le panneau
            var clip = CreateRect(transform, "ShadowClip", 0, 0, Width - Overlap + shadowClipX, Height + shadowOffset);
            clip.gameObject.AddComponent<UnityEngine.UI.RectMask2D>();
            clip.SetAsFirstSibling();
            shadowSliding = CreateRect(clip, "ShadowPanel", 0, shadowOffset, Width, Height);
            var shadow = CreateRect(shadowSliding, "Shadow", 0, -shadowOffset, Width + shadowOffset, Height + shadowOffset).gameObject.AddComponent<UIImage>();
            shadow.sprite = shadowSprite;
            shadow.enabled = shadowSprite != null;
            panelShadow = shadow;
            shadow.raycastTarget = false;
            var back = sliding.gameObject.AddComponent<UIImage>();
            back.sprite = background;
            back.raycastTarget = false;
            for (int i = 0; i < 10; i++)
            {
                int column = i / 5, row = i % 5;
                int x = ColumnX[column];
                int top = FirstRowY + row * RowStep;
                var icon = CreateRect(sliding, $"Icon{i}", x, Height - top - 9, 9, 9).gameObject.AddComponent<UIImage>();
                icon.sprite = i < icons.Length ? icons[i] : null;
                icon.raycastTarget = false;
                var textRect = CreateRect(sliding, $"Value{i}", 0, 0, 40, 8);
                textRect.anchorMin = textRect.anchorMax = textRect.pivot = new Vector2(0f, 1f);
                textRect.anchoredPosition = new Vector2(x + TextOffset, -top);
                values[i] = textRect.gameObject.AddComponent<PixelText>();
                values[i].Configure(font, PixelText.Align.Left);
            }

            // Bouton au-dessus du cadre (dernier enfant de PlayerBars)
            var bars = transform.parent;
            frameShadow = bars.Find("FrameShadow") as RectTransform;
            var buttonRect = CreateRect(bars, "StatsButton", buttonPosition.x, buttonPosition.y, 9, 9);
            buttonRect.SetAsLastSibling();
            button = buttonRect.gameObject.AddComponent<UIImage>();
            button.raycastTarget = true;
            buttonHover = buttonRect.gameObject.AddComponent<MenuButton>();
            buttonHover.Clicked += () =>
            {
                isOpen = !isOpen;
                Apply();
            };
            // Clics sur le HUD : canvas imbriqué comme la barre de raccourcis
            if (bars.GetComponent<Canvas>() == null)
            {
                bars.gameObject.AddComponent<Canvas>();
                bars.gameObject.AddComponent<UnityEngine.UI.GraphicRaycaster>();
            }

            shown = isOpen ? 1f : 0f;
            Apply();
        }

        private void Start() => PlayerMenu.EnsureEventSystem();

        private void Update()
        {
            float target = isOpen ? 1f : 0f;
            if (shown != target)
            {
                shown = Mathf.MoveTowards(shown, target, Time.unscaledDeltaTime / Mathf.Max(0.01f, slideDuration));
                Apply();
            }
            if (shown > 0f && Time.unscaledTime >= nextRefresh) Refresh();
        }

        private void Apply()
        {
            sliding.anchoredPosition = new Vector2(Mathf.Round((1f - shown) * (Width + shadowOffset)), shadowOffset);
            sliding.gameObject.SetActive(shown > 0f);
            shadowSliding.anchoredPosition = sliding.anchoredPosition;
            shadowSliding.gameObject.SetActive(shown > 0f);
            // Ouvert : une seule ombre pour le cadre et l'extension (sinon elles se chevauchent sous le portrait)
            bool full = shown >= 1f && frameShadowOpen != null;
            if (panelShadow != null) panelShadow.enabled = !full && shadowSprite != null;
            if (frameShadow != null && frameShadowClosed != null)
            {
                var sprite = full ? frameShadowOpen : frameShadowClosed;
                frameShadow.GetComponent<UIImage>().sprite = sprite;
                frameShadow.sizeDelta = sprite.rect.size;
                frameShadow.anchoredPosition = new Vector2(full ? Overlap - Width : 0f, frameShadow.anchoredPosition.y);
            }
            Sprite normal = isOpen ? buttonOpen : buttonClosed;
            button.sprite = normal;
            // Survol : légère surbrillance (MenuButton), images de l'état actuel
            buttonHover?.Setup(normal, normal, isOpen ? buttonOpenHover : buttonClosedHover);
            if (shown > 0f) Refresh();
        }

        // Valeurs réelles : points de stats, objets et passif (rage de Gohan, Vitesse de Trunks) compris, forme actuelle
        private void Refresh()
        {
            nextRefresh = Time.unscaledTime + refreshInterval;
            if (player == null)
            {
                var tagged = GameObject.FindWithTag("Player");
                if (tagged == null) return;
                player = tagged.GetComponent<PlayerController>();
                health = tagged.GetComponent<Health>();
                ki = tagged.GetComponent<PlayerKi>();
            }
            Set(0, Bonus(PlayerStats.MeleeDamageMultiplier * PlayerRage.DamageMultiplier));
            Set(1, Bonus(PlayerStats.SkillDamageMultiplier * PlayerRage.DamageMultiplier));
            Set(2, health != null ? Mathf.RoundToInt(health.Max).ToString() : "-");
            Set(3, N(PlayerStats.HealthRegenPerSecond) + "/s");
            Set(4, player != null ? N(player.CriticalChance * 100f) + "%" : "-");
            Set(5, ki != null ? Mathf.RoundToInt(ki.Max).ToString() : "-");
            Set(6, ki != null ? N(ki.RegenPerSecond) + "/s" : "-");
            Set(7, Bonus(PlayerStats.SpeedMultiplier));
            Set(8, "-" + N((1f - PlayerStats.CooldownMultiplier) * 100f) + "%");
            Set(9, Bonus(PlayerStats.AttackSpeedMultiplier));
        }

        private void Set(int index, string text) => values[index].SetText(text.ToUpperInvariant(), valueColor);
        private static string Bonus(float multiplier) => "+" + N((multiplier - 1f) * 100f) + "%";
        private static string N(float value) => PlayerController.Num(value);

        private static RectTransform CreateRect(Transform parent, string objectName, float x, float y, float w, float h)
        {
            var go = new GameObject(objectName, typeof(RectTransform));
            var r = (RectTransform)go.transform;
            r.SetParent(parent, false);
            r.anchorMin = r.anchorMax = r.pivot = Vector2.zero;
            r.anchoredPosition = new Vector2(x, y);
            r.sizeDelta = new Vector2(w, h);
            return r;
        }
    }
}

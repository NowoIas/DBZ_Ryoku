using DBZ.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UIImage = UnityEngine.UI.Image;

namespace DBZ.UI
{
    // Cases de compétences du HUD : icône du personnage actuel (fiche CharacterData), filtre sombre qui descend
    // pendant la pause de la compétence, et temps restant centré en bas de la case (chiffres ui_digits) :
    // secondes à partir de 10 s (« 14 »), dixièmes en dessous (« 9.4 », « 0.3 »), sans arrondir vers le haut.
    // Chaque case est un RectTransform de la taille de l'intérieur du cadre (ancré en haut à gauche, 1 px = 1 unité)
    // Touche de la compétence en bas à droite de sa case (police 3×5), cachée pendant la pause ; lue dans les réglages
    // des contrôles (suivra le remappage). Survol d'une case = info-bulle (SkillTooltip)
    public class SkillBar : MonoBehaviour
    {
        [System.Serializable]
        public class Slot
        {
            [Tooltip("Compétence affichée dans cette case")]
            public SkillSlot skill;
            [Tooltip("Intérieur de la case dans le cadre")]
            public RectTransform box;
            [Tooltip("Image de l'icône (placée et dimensionnée par le script)")]
            public UIImage icon;
            [Tooltip("Filtre de la pause : Image Filled verticale, origine en bas")]
            public UIImage filter;
            [Tooltip("Icône calée en bas de la case (peut dépasser vers le haut, ex. passif) au lieu d'être centrée")]
            public bool alignBottom;
            [Tooltip("Position x de la case sur le cadre sans fusion (4 grandes cases) ; la case Fusion y est cachée")]
            public float xWithoutFusion;

            [System.NonSerialized] public UIImage[] chars;
            [System.NonSerialized] public string shownText;
            [System.NonSerialized] public UIImage keyImage;
            [System.NonSerialized] public string keyLabel;
            [System.NonSerialized] public UIImage frame;
            [System.NonSerialized] public float xWithFusion;
        }

        [SerializeField] private Slot[] slots = new Slot[0];
        [Tooltip("Sprites des chiffres 0 à 9, dans l'ordre (blancs, ombre noire)")]
        [SerializeField] private Sprite[] digitSprites = new Sprite[10];
        [Tooltip("Sprite du point des dixièmes")]
        [SerializeField] private Sprite dotSprite;
        [Tooltip("Joueur suivi (vide = l'objet tagué Player)")]
        [SerializeField] private PlayerController player;
        [Tooltip("Teinte de l'icône quand la compétence n'est plus possible (ex. dernière forme : plus de transformation)")]
        [SerializeField] private Color unavailableColor = new Color(0.35f, 0.35f, 0.35f, 1f);
        [Tooltip("Cadre seul (intérieur vide), posé sur une icône grisée de même taille : le dessin s'assombrit, pas le cadre")]
        [SerializeField] private Sprite iconFrame;

        [Tooltip("Cadre du HUD (PlayerBars > Frame), changé selon que le perso a une fusion ou non")]
        [SerializeField] private UIImage hudFrame;
        [Tooltip("Cadre à 5 grandes cases (perso avec fusion)")]
        [SerializeField] private Sprite frameWithFusion;
        [Tooltip("Cadre à 4 grandes cases (perso sans fusion dans sa fiche)")]
        [SerializeField] private Sprite frameWithoutFusion;

        [Tooltip("Police de la lettre des touches (3×5)")]
        [SerializeField] private PixelFont keyFont;
        [SerializeField] private Color keyColor = Color.white;
        [Tooltip("Info-bulle affichée au survol d'une case")]
        [SerializeField] private SkillTooltip tooltip;

        private InputSystem_Actions controls;
        private float nextKeyRefresh;
        private int hovered = -1;

        private int shownStage = -1;
        private bool shownCanTransform = true;
        private bool shownCanFuse = true;

        // « 9.4 » ou « 14 » : 3 caractères au plus (une case fait 14 à 16 px, un chiffre 5)
        private const int MaxChars = 3;
        private CharacterData shownCharacter;

        private void Awake()
        {
            controls = new InputSystem_Actions();
            for (int i = 0; i < slots.Length; i++)
            {
                var slot = slots[i];
                if (slot.box == null) continue;
                slot.xWithFusion = slot.box.anchoredPosition.x;
                // Zone de survol invisible sur toute la case
                var hit = slot.box.GetComponent<UIImage>();
                if (hit == null)
                {
                    hit = slot.box.gameObject.AddComponent<UIImage>();
                    hit.color = new Color(0f, 0f, 0f, 0f);
                }
                hit.raycastTarget = true;
                if (slot.icon != null) slot.icon.raycastTarget = false;
                if (slot.filter != null) slot.filter.raycastTarget = false;
                var hover = slot.box.gameObject.AddComponent<SkillSlotHover>();
                hover.Index = i;
                hover.Entered += OnSlotEntered;
                hover.Exited += OnSlotExited;
                slot.keyImage = CreateChar(slot.box, 99);
                slot.keyImage.gameObject.name = "Key";
                slot.keyImage.color = keyColor;
            }
            RefreshKeys();
            foreach (var slot in slots)
            {
                slot.chars = new UIImage[MaxChars];
                for (int i = 0; i < MaxChars; i++)
                    slot.chars[i] = CreateChar(slot.box, i);
                slot.shownText = null;
                ShowTime(slot, 0f);
                if (slot.filter != null)
                    slot.filter.fillAmount = 0f;
            }
        }

        private void OnDestroy() => controls?.Dispose();

        private void OnSlotEntered(int index)
        {
            hovered = index;
            if (slots[index].skill == SkillSlot.Extra) return;   // case libre : rien à expliquer
            if (tooltip != null && player != null) tooltip.Show(slots[index].skill, slots[index].box, slots[index].keyLabel, player);
        }

        private void OnSlotExited(int index)
        {
            if (hovered != index) return;
            hovered = -1;
            if (tooltip != null) tooltip.Hide();
        }

        // Lettre de la touche de chaque case (rien pour le passif et la case libre)
        private void RefreshKeys()
        {
            nextKeyRefresh = Time.unscaledTime + 1f;
            foreach (var slot in slots)
            {
                if (slot.keyImage == null) continue;
                string label = KeyLabel(ActionFor(slot.skill));
                if (label == slot.keyLabel) continue;
                slot.keyLabel = label;
                var sprite = keyFont != null && label != null ? keyFont.Get(label[0]) : null;
                slot.keyImage.sprite = sprite;
                if (sprite == null) continue;
                var rt = slot.keyImage.rectTransform;
                rt.sizeDelta = sprite.rect.size;
                rt.anchoredPosition = new Vector2(Mathf.Round(slot.box.rect.width - sprite.rect.width), 0f);   // coin bas-droit
            }
        }

        private InputAction ActionFor(SkillSlot skill)
        {
            var map = controls.Player;
            switch (skill)
            {
                case SkillSlot.KiBlast: return map.KiBlast;
                case SkillSlot.Beam: return map.Kamehameha;
                case SkillSlot.Charged: return map.Genkidama;
                case SkillSlot.Transform: return map.Transform;
                case SkillSlot.Fusion: return map.Fusion;
                case SkillSlot.Fly: return map.Fly;
                default: return null;
            }
        }

        // 1re touche du clavier de l'action : chiffre de la rangée du haut (« 1 » et non « & »), sinon la lettre
        // affichée selon la disposition du clavier (AZERTY : « A » pour la touche Q du QWERTY)
        private static string KeyLabel(InputAction action)
        {
            if (action == null) return null;
            foreach (var control in action.controls)
            {
                if (!(control is KeyControl key)) continue;
                string code = key.keyCode.ToString();
                if (code.StartsWith("Digit")) return code.Substring(5);
                string shown = key.displayName;
                if (!string.IsNullOrEmpty(shown)) return shown.Substring(0, 1).ToUpperInvariant();
                return code.Substring(0, 1);
            }
            return null;
        }

        private void Update()
        {
            if (Time.unscaledTime >= nextKeyRefresh) RefreshKeys();
            if (player == null)
            {
                var tagged = GameObject.FindWithTag("Player");
                if (tagged != null)
                    player = tagged.GetComponent<PlayerController>();
                if (player == null)
                    return;
            }

            // Changement de perso (F2, fusion, séparation) : nouvelles icônes
            bool characterChanged = player.character != shownCharacter;
            if (characterChanged)
            {
                shownCharacter = player.character;
                ApplyLayout(shownCharacter == null || shownCharacter.fusionCharacter != null);
                foreach (var slot in slots)
                    ShowIcon(slot, shownCharacter != null ? shownCharacter.GetSkillIcon(slot.skill) : null);
            }

            // Case transformation : icône de la transformation suivante, grisée s'il n'y en a plus
            int stage = player.TransformationStage;
            bool canTransform = player.HasNextTransformation;
            if (characterChanged || stage != shownStage || canTransform != shownCanTransform)
            {
                shownStage = stage;
                shownCanTransform = canTransform;
                foreach (var slot in slots)
                {
                    if (slot.skill != SkillSlot.Transform)
                        continue;
                    ShowIcon(slot, shownCharacter != null ? shownCharacter.GetTransformIcon(stage) : null);
                    SetAvailable(slot, canTransform);
                }
            }

            // Case fusion : grisée quand la forme actuelle ne permet pas de fusionner
            bool canFuse = player.CanFuseInCurrentForm;
            if (characterChanged || canFuse != shownCanFuse)
            {
                shownCanFuse = canFuse;
                foreach (var slot in slots)
                {
                    if (slot.skill == SkillSlot.Fusion)
                        SetAvailable(slot, canFuse);
                }
            }

            foreach (var slot in slots)
            {
                float left = player.GetCooldown(slot.skill, out float total);
                if (slot.filter != null)
                    slot.filter.fillAmount = total > 0f ? Mathf.Clamp01(left / total) : 0f;
                ShowTime(slot, left);
                if (slot.keyImage != null) slot.keyImage.enabled = slot.keyImage.sprite != null && left <= 0f;   // cachée pendant la pause
            }
        }

        // Perso sans fusion : cadre à 4 grandes cases, case Fusion cachée, les autres placées sur ce cadre
        private void ApplyLayout(bool hasFusion)
        {
            if (hudFrame == null || frameWithFusion == null || frameWithoutFusion == null)
                return;
            hudFrame.sprite = hasFusion ? frameWithFusion : frameWithoutFusion;
            foreach (var slot in slots)
            {
                if (slot.box == null) continue;
                if (slot.skill == SkillSlot.Fusion)
                {
                    slot.box.gameObject.SetActive(hasFusion);
                    continue;
                }
                slot.box.anchoredPosition = new Vector2(hasFusion ? slot.xWithFusion : slot.xWithoutFusion, slot.box.anchoredPosition.y);
            }
        }

        // Compétence impossible : icône grisée. Le cadre fait partie de l'image de l'icône : on le repose par-dessus,
        // sinon il s'assombrirait avec le dessin
        private void SetAvailable(Slot slot, bool available)
        {
            if (slot.icon == null)
                return;
            slot.icon.color = available ? Color.white : unavailableColor;

            var sprite = slot.icon.sprite;
            bool showFrame = !available && iconFrame != null && sprite != null && sprite.rect.size == iconFrame.rect.size;
            if (showFrame && slot.frame == null)
            {
                slot.frame = CreateChar(slot.box, 0);
                slot.frame.gameObject.name = "Frame";
                slot.frame.sprite = iconFrame;
                slot.frame.transform.SetSiblingIndex(slot.icon.transform.GetSiblingIndex() + 1);
            }
            if (slot.frame == null)
                return;
            slot.frame.enabled = showFrame;
            slot.frame.rectTransform.sizeDelta = slot.icon.rectTransform.sizeDelta;
            slot.frame.rectTransform.anchoredPosition = slot.icon.rectTransform.anchoredPosition;
        }

        // Icône à sa taille réelle, au pixel : centrée (arrondi vers le haut / la gauche) ou calée en bas
        private static void ShowIcon(Slot slot, Sprite sprite)
        {
            if (slot.icon == null)
                return;
            slot.icon.sprite = sprite;
            slot.icon.enabled = sprite != null;
            if (sprite == null)
                return;

            Vector2 size = sprite.rect.size;
            Vector2 boxSize = slot.box.rect.size;
            int x = Mathf.FloorToInt((boxSize.x - size.x) / 2f);
            int top = Mathf.FloorToInt((boxSize.y - size.y) / 2f);
            int bottom = slot.alignBottom ? 0 : Mathf.RoundToInt(boxSize.y - size.y) - top;

            var rt = slot.icon.rectTransform;
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.pivot = Vector2.zero;
            rt.sizeDelta = size;
            rt.anchoredPosition = new Vector2(x, bottom);
        }

        // Temps restant centré en largeur et calé en bas de la case (au pixel) ; 0 = rien d'affiché
        private void ShowTime(Slot slot, float left)
        {
            string text = FormatTime(left);
            if (text == slot.shownText)
                return;
            slot.shownText = text;

            var sprites = new Sprite[text.Length];
            float width = 0f;
            for (int i = 0; i < text.Length; i++)
            {
                sprites[i] = text[i] == '.' ? dotSprite : digitSprites[text[i] - '0'];
                if (sprites[i] == null)
                    continue;
                width += sprites[i].rect.width;
            }

            // Centré sur la partie blanche : la dernière colonne du dernier caractère est son ombre (ignorée),
            // et un demi-pixel restant va à droite
            float visibleWidth = width > 0f ? width - 1f : 0f;
            Vector2 boxSize = slot.box.rect.size;
            float x = Mathf.Ceil((boxSize.x - visibleWidth) / 2f);
            const float y = 0f;
            for (int i = 0; i < MaxChars; i++)
            {
                var image = slot.chars[i];
                Sprite sprite = i < sprites.Length ? sprites[i] : null;
                image.enabled = sprite != null;
                if (sprite == null)
                    continue;
                image.sprite = sprite;
                var rt = image.rectTransform;
                rt.sizeDelta = sprite.rect.size;
                rt.anchoredPosition = new Vector2(x, y);
                x += sprite.rect.width;
            }
        }

        // Tronqué (jamais arrondi vers le haut) : 14,7 s → « 14 », 9,46 s → « 9.4 », 0,38 s → « 0.3 »
        private static string FormatTime(float left)
        {
            if (left <= 0f)
                return "";
            if (left >= 10f)
                return Mathf.Min(Mathf.FloorToInt(left), 99).ToString();
            int tenths = Mathf.FloorToInt(left * 10f);
            return $"{tenths / 10}.{tenths % 10}";
        }

        private static UIImage CreateChar(RectTransform box, int index)
        {
            var go = new GameObject($"Char{index}", typeof(RectTransform));
            go.transform.SetParent(box, false);
            var rt = (RectTransform)go.transform;
            // Placé depuis le coin bas-gauche de la case
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.pivot = Vector2.zero;
            var image = go.AddComponent<UIImage>();
            image.raycastTarget = false;
            image.enabled = false;
            return image;
        }
    }
}

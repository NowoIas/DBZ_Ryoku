using System.Collections.Generic;
using DBZ.Items;
using UnityEngine;
using UnityEngine.EventSystems;
using UIImage = UnityEngine.UI.Image;

namespace DBZ.UI
{
    // Contenu de l'onglet INVENTAIRE : grille d'objets (clic = sélection), barre de défilement (molette ou poignée),
    // carte de l'objet sélectionné et zénis. Cases, cadres et libellés fixes sont dessinés dans l'image de l'onglet.
    // Positions en pixels depuis le coin haut-gauche de la fenêtre.
    public class InventoryPanel : MonoBehaviour, IScrollHandler
    {
        [Header("Grille")]
        [SerializeField] private Vector2Int gridOrigin = new Vector2Int(13, 28);
        [Tooltip("Pixels d'une case à la suivante")]
        [SerializeField] private int cellStep = 37;
        [SerializeField] private int columns = 5;
        [SerializeField] private int rows = 5;
        [Tooltip("Cadre or posé sur la case sélectionnée (36×36)")]
        [SerializeField] private Sprite selectionSprite;
        [Tooltip("Petite marque posée dans le coin des cases dont l'objet est équipé")]
        [SerializeField] private Sprite equippedMarkSprite;
        [Tooltip("Place de la marque dans la case (px depuis le coin haut-gauche de la case)")]
        [SerializeField] private Vector2Int equippedMarkOffset = new Vector2Int(28, 3);
        [Tooltip("Fonds de couleur derrière les icônes, selon la rareté (cases et carte)")]
        [SerializeField] private RarityBackgrounds rarityBackgrounds;
        [Tooltip("Objets donnés au début de la partie (test)")]
        [SerializeField] private ItemData[] startingItems = new ItemData[0];

        [Header("Barre de défilement")]
        [SerializeField] private RectTransform scrollThumb;
        [Tooltip("Haut de la poignée quand on est tout en haut (px depuis le haut de la fenêtre)")]
        [SerializeField] private int thumbTop = 29;
        [Tooltip("Hauteur de la piste où glisse la poignée")]
        [SerializeField] private int trackHeight = 182;

        [Header("Carte de l'objet")]
        [Tooltip("Nom : 2 lignes visibles, plus long = défile (NameScroll)")]
        [SerializeField] private PixelText nameText;
        [Tooltip("Type d'équipement (sous le cadre de l'icône)")]
        [SerializeField] private PixelText typeText;
        [SerializeField] private PixelText rarityText;
        [SerializeField] private Color typeColor = new Color32(150, 150, 140, 255);
        [SerializeField] private UIImage cardIcon;
        [SerializeField] private PixelText[] statLabels = new PixelText[4];
        [SerializeField] private PixelText[] statValues = new PixelText[4];
        [Tooltip("Niveau requis, sous les stats (affiché, ne bloque pas)")]
        [SerializeField] private PixelText levelLabel;
        [SerializeField] private PixelText levelValue;
        [SerializeField] private PixelText descriptionText;
        [Tooltip("« EQUIPE » sur la carte quand l'objet est porté")]
        [SerializeField] private PixelText equippedText;
        [SerializeField] private Color equippedColor = new Color32(247, 192, 45, 255);
        [SerializeField] private Color nameColor = new Color32(251, 242, 206, 255);
        [SerializeField] private Color labelColor = new Color32(184, 150, 77, 255);
        [SerializeField] private Color valueColor = new Color32(124, 240, 90, 255);
        [SerializeField] private Color descriptionColor = new Color32(251, 242, 206, 255);

        [Header("Zénis")]
        [Tooltip("Repère du montant : bord droit, haut du texte")]
        [SerializeField] private RectTransform zeniText;
        [Tooltip("Police du montant (font1)")]
        [SerializeField] private PixelFont zeniFont;
        [SerializeField] private Color zeniColor = new Color32(247, 192, 45, 255);

        private readonly List<UIImage> slotIcons = new List<UIImage>();
        private readonly List<UIImage> slotBackgrounds = new List<UIImage>();
        private UIImage cardBackground;
        private readonly List<UIImage> equippedMarks = new List<UIImage>();
        private readonly List<UIImage> zeniDigits = new List<UIImage>();
        private UIImage selection;
        private InventoryScrollThumb thumb;
        private int rowOffset;
        private int selected = -1;   // indice dans Inventory.Items
        private int shownZenis = -1;
        private int dragStartOffset;

        private void Awake()
        {
            // Fonds créés avant les icônes : dessinés derrière elles
            for (int cell = 0; cell < rows * columns; cell++)
            {
                var pos = CellPosition(cell / columns, cell % columns) + new Vector2(2, -2);
                var background = CreateImage($"RarityBackground{cell}", pos, new Vector2(32, 32), null);
                background.enabled = false;
                slotBackgrounds.Add(background);
            }
            if (cardIcon != null)
            {
                var iconRect = cardIcon.rectTransform;
                cardBackground = CreateImage("CardRarityBackground", iconRect.anchoredPosition, iconRect.sizeDelta, null);
                cardBackground.transform.SetSiblingIndex(iconRect.GetSiblingIndex());   // juste derrière l'icône
                cardBackground.enabled = false;
            }
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < columns; c++)
                {
                    int cell = r * columns + c;
                    var pos = CellPosition(r, c);
                    var icon = CreateImage($"Slot{cell}", pos + new Vector2(2, -2), new Vector2(32, 32), null);
                    icon.raycastTarget = true;   // zone de clic de la case, même vide
                    icon.color = Color.clear;
                    var slot = icon.gameObject.AddComponent<InventorySlot>();
                    slot.Index = cell;
                    slot.Clicked += OnSlotClicked;
                    slot.DoubleClicked += OnSlotDoubleClicked;
                    slot.ItemAt = ItemInCell;
                    slotIcons.Add(icon);
                }
            for (int cell = 0; cell < slotIcons.Count; cell++)
            {
                var pos = CellPosition(cell / columns, cell % columns) + new Vector2(equippedMarkOffset.x, -equippedMarkOffset.y);
                var size = equippedMarkSprite != null ? equippedMarkSprite.rect.size : Vector2.zero;
                var mark = CreateImage($"EquippedMark{cell}", pos, size, equippedMarkSprite);
                mark.enabled = false;
                equippedMarks.Add(mark);
            }
            selection = CreateImage("Selection", Vector2.zero, new Vector2(36, 36), selectionSprite);
            selection.enabled = false;

            if (scrollThumb != null)
            {
                thumb = scrollThumb.GetComponent<InventoryScrollThumb>();
                if (thumb != null)
                {
                    thumb.DragStarted += () => dragStartOffset = rowOffset;
                    thumb.Dragged += OnThumbDragged;
                }
            }
        }

        private void OnEnable()
        {
            Inventory.EnsureStarted(startingItems);
            Inventory.Changed += Refresh;
            Equipment.Changed += Refresh;
            if (selected < 0 && Inventory.Items.Count > 0) selected = 0;
            Refresh();
        }

        private void OnDisable()
        {
            Inventory.Changed -= Refresh;
            Equipment.Changed -= Refresh;
        }

        private void Update()
        {
            if (ZeniWallet.Total != shownZenis) ShowZenis(ZeniWallet.Total);
        }

        private Vector2 CellPosition(int row, int column) =>
            new Vector2(gridOrigin.x + column * cellStep, -(gridOrigin.y + row * cellStep));

        private int TotalRows => Mathf.Max(rows, Mathf.CeilToInt(Inventory.Items.Count / (float)columns));
        private int MaxOffset => TotalRows - rows;

        private void Refresh()
        {
            var items = Inventory.Items;
            if (selected >= items.Count) selected = items.Count - 1;
            rowOffset = Mathf.Clamp(rowOffset, 0, MaxOffset);

            for (int cell = 0; cell < slotIcons.Count; cell++)
            {
                int index = rowOffset * columns + cell;
                var icon = slotIcons[cell];
                var item = index < items.Count ? items[index] : null;
                icon.sprite = item != null ? item.icon : null;
                icon.color = item != null && item.icon != null ? Color.white : Color.clear;
                ShowBackground(slotBackgrounds[cell], item);
                equippedMarks[cell].enabled = equippedMarkSprite != null && Equipment.IsEquipped(item);
            }

            int selectedCell = selected - rowOffset * columns;
            bool selectionVisible = selected >= 0 && selectedCell >= 0 && selectedCell < slotIcons.Count;
            selection.enabled = selectionVisible;
            if (selectionVisible)
                selection.rectTransform.anchoredPosition = CellPosition(selectedCell / columns, selectedCell % columns);

            if (scrollThumb != null)
            {
                float free = trackHeight - scrollThumb.rect.height;
                float t = MaxOffset > 0 ? rowOffset / (float)MaxOffset : 0f;
                scrollThumb.anchoredPosition = new Vector2(scrollThumb.anchoredPosition.x, -(thumbTop + Mathf.Round(free * t)));
            }

            ShowCard(selected >= 0 ? items[selected] : null);
            ShowZenis(ZeniWallet.Total);
        }

        private void OnSlotClicked(int cell)
        {
            int index = rowOffset * columns + cell;
            selected = index < Inventory.Items.Count ? index : -1;   // case vide : plus rien de sélectionné
            Refresh();
        }

        // Double-clic : équipe l'objet dans la 1re case libre, ou le retire s'il est déjà porté
        private void OnSlotDoubleClicked(int cell)
        {
            var item = ItemInCell(cell);
            if (item == null || !item.equippable) return;
            if (Equipment.IsEquipped(item)) Equipment.Unequip(item);
            else Equipment.Equip(item);
        }

        private ItemData ItemInCell(int cell)
        {
            int index = rowOffset * columns + cell;
            return index >= 0 && index < Inventory.Items.Count ? Inventory.Items[index] : null;
        }

        public void OnScroll(PointerEventData e)
        {
            if (e.scrollDelta.y == 0f) return;
            SetOffset(rowOffset + (e.scrollDelta.y > 0f ? -1 : 1));
        }

        private void OnThumbDragged(float pixelsDown)
        {
            if (MaxOffset <= 0 || scrollThumb == null) return;
            float free = trackHeight - scrollThumb.rect.height;
            float pixelsPerRow = free / MaxOffset;
            SetOffset(dragStartOffset + Mathf.RoundToInt(pixelsDown / pixelsPerRow));
        }

        private void SetOffset(int offset)
        {
            offset = Mathf.Clamp(offset, 0, MaxOffset);
            if (offset == rowOffset) return;
            rowOffset = offset;
            Refresh();
        }

        private void ShowCard(ItemData item)
        {
            nameText?.SetText(item != null ? item.displayName : "", nameColor);
            typeText?.SetText(item != null && item.equippable ? ItemData.KindName(item.kind) : "", typeColor);
            rarityText?.SetText(item != null ? ItemData.RarityName(item.rarity) : "",
                item != null ? ItemData.RarityColor(item.rarity) : Color.white);
            if (cardIcon != null)
            {
                cardIcon.sprite = item != null ? item.icon : null;
                cardIcon.enabled = item != null && item.icon != null;
                ShowBackground(cardBackground, item);
            }
            // Points de stats de l'objet, dans l'ordre Force, Ki, Endurance, Vitesse (stats à 0 sautées)
            int line = 0;
            for (int stat = 0; stat < DBZ.Player.PlayerStats.StatCount && item != null; stat++)
            {
                int bonus = item.Bonus(stat);
                if (bonus == 0 || line >= statLabels.Length) continue;
                statLabels[line]?.SetText(ItemData.StatName(stat), labelColor);
                if (line < statValues.Length) statValues[line]?.SetText((bonus > 0 ? "+" : "") + bonus, valueColor);
                line++;
            }
            for (; line < statLabels.Length; line++)
            {
                statLabels[line]?.SetText("", labelColor);
                if (line < statValues.Length) statValues[line]?.SetText("", valueColor);
            }
            bool showLevel = item != null && item.equippable;
            levelLabel?.SetText(showLevel ? "NIVEAU" : "", labelColor);
            levelValue?.SetText(showLevel ? item.requiredLevel.ToString() : "", nameColor);
            descriptionText?.SetText(item != null ? item.description : "", descriptionColor);
            equippedText?.SetText(Equipment.IsEquipped(item) ? "EQUIPE" : "", equippedColor);
        }

        private void ShowBackground(UIImage background, ItemData item)
        {
            background.sprite = rarityBackgrounds != null ? rarityBackgrounds.Get(item) : null;
            background.enabled = background.sprite != null;   // sans image, un UIImage serait un carré blanc
        }

        // Montant aligné à droite sur le repère, en police font1
        private void ShowZenis(int amount)
        {
            shownZenis = amount;
            if (zeniText == null || zeniFont == null) return;
            string text = amount.ToString();
            while (zeniDigits.Count < text.Length)
            {
                var go = new GameObject($"Digit{zeniDigits.Count}", typeof(RectTransform), typeof(UIImage));
                var r = (RectTransform)go.transform;
                r.SetParent(zeniText, false);
                r.anchorMin = r.anchorMax = new Vector2(0f, 1f);
                r.pivot = new Vector2(0f, 1f);
                var img = go.GetComponent<UIImage>();
                img.raycastTarget = false;
                zeniDigits.Add(img);
            }
            float x = 0f;
            for (int i = 0; i < zeniDigits.Count; i++)
            {
                var img = zeniDigits[i];
                int c = text.Length - 1 - i;
                img.enabled = c >= 0;
                if (c < 0) continue;
                Sprite sprite = zeniFont.Get(text[c]);
                if (c < text.Length - 1) x -= zeniFont.AdvanceOf(text[c]) - sprite.rect.width;   // espacement
                x -= sprite.rect.width;
                img.sprite = sprite;
                img.color = zeniColor;
                img.rectTransform.sizeDelta = sprite.rect.size;
                img.rectTransform.anchoredPosition = new Vector2(x, 0f);
            }
        }

        private UIImage CreateImage(string objectName, Vector2 position, Vector2 size, Sprite sprite)
        {
            var go = new GameObject(objectName, typeof(RectTransform), typeof(UIImage));
            var r = (RectTransform)go.transform;
            r.SetParent(transform, false);
            r.anchorMin = r.anchorMax = new Vector2(0f, 1f);
            r.pivot = new Vector2(0f, 1f);
            r.anchoredPosition = position;
            r.sizeDelta = size;
            var image = go.GetComponent<UIImage>();
            image.sprite = sprite;
            image.raycastTarget = false;
            return image;
        }
    }
}

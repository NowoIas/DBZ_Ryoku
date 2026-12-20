using DBZ.Items;
using UnityEngine;
using UIImage = UnityEngine.UI.Image;

namespace DBZ.UI
{
    // Barre à droite du HUD : 6 cases d'objets numérotées 1-6 (glisser-déposer depuis l'inventaire),
    // puis une bande verte verticale de 7 boutons (de haut en bas) : Inventaire, Stats, Quêtes, Social ouvrent le menu sur leur onglet
    // (re-clic sur l'onglet affiché = fermer), radar, Dragon Ball et Options ne font rien pour l'instant.
    // Tout est créé au lancement, au pixel près, depuis le coin bas-gauche de l'objet.
    public class HotbarPanel : MonoBehaviour
    {
        private const int SlotSize = 34;       // case 34×34 (intérieur 32×32)
        private const int SlotStep = 38;       // 4 px entre deux cases (planche util. gui/39)
        private const int StripGap = 4;        // entre la dernière case et la bande
        private const int CellWidth = 28;      // une cellule de bouton dans la bande (entre deux séparateurs gravés), assez large pour la tête de Goku
        private const int CellHeight = 28;     // cellules carrées (demande util.)
        private const int StripPadding = 2;
        private const int StripWidth = 32;     // bande verticale, boutons de haut en bas
        private const int ShadowOffset = 3;
        private const int SlotY = 5;           // cases remontées : bas au niveau du bas de la bande (demande util.)

        [SerializeField] private PlayerMenu menu;
        [Tooltip("Police des numéros des cases (font1)")]
        [SerializeField] private PixelFont font;
        [SerializeField] private Color numberColor = new Color32(240, 240, 245, 255);
        [Tooltip("Place du numéro depuis le coin haut-gauche de la case (px)")]
        [SerializeField] private Vector2Int numberOffset = new Vector2Int(2, 25);
        [SerializeField] private Sprite slotSprite;
        [SerializeField] private Sprite stripSprite;
        [Tooltip("Zone de clic transparente d'un bouton")]
        [SerializeField] private Sprite cellSprite;
        [Tooltip("Fond clair derrière l'icône survolée")]
        [SerializeField] private Sprite hoverSprite;
        [Tooltip("Icônes des boutons, dans l'ordre : Inventaire, Stats, Quêtes, Social, Dragon Ball, Options")]
        [SerializeField] private Sprite[] buttonIcons = new Sprite[7];

        private readonly UIImage[] itemIcons = new UIImage[Hotbar.SlotCount];

        private void Awake()
        {
            for (int i = 0; i < Hotbar.SlotCount; i++) CreateSlot(i);
            int stripX = Hotbar.SlotCount * SlotStep - (SlotStep - SlotSize) + StripGap;
            var stripSize = new Vector2(StripWidth, StripPadding * 2 + buttonIcons.Length * CellHeight);
            // Ombre de la bande, comme la planche gui/36 de l'util. : copie noire à 50 %, décalée de 3 px à droite et vers le bas
            var shadow = CreateImage(transform, "StripShadow", stripX + ShadowOffset, SlotY - ShadowOffset, StripWidth, stripSprite, false);
            shadow.rectTransform.sizeDelta = stripSize;
            shadow.color = new Color(0f, 0f, 0f, 0.5f);
            var strip = CreateImage(transform, "Strip", stripX, SlotY, StripWidth, stripSprite, false);   // bas au niveau du bas des cases
            strip.rectTransform.sizeDelta = stripSize;
            for (int i = 0; i < buttonIcons.Length; i++) CreateButton(strip.transform, i);
        }

        private void Start() => PlayerMenu.EnsureEventSystem();   // clics et glisser-déposer sans avoir ouvert le menu

        private void OnEnable()
        {
            Hotbar.Changed += Refresh;
            Refresh();
        }

        private void OnDisable() => Hotbar.Changed -= Refresh;

        private void CreateSlot(int index)
        {
            var slot = CreateImage(transform, $"Slot{index}", index * SlotStep, SlotY, SlotSize, slotSprite, true);
            slot.gameObject.AddComponent<HotbarSlot>().Index = index;

            var icon = CreateImage(slot.transform, "Icon", 0, 0, SlotSize, null, false);
            icon.enabled = false;
            itemIcons[index] = icon;

            var numberRect = CreateRect(slot.transform, "Number", 0, 0, 8, 8);
            numberRect.anchorMin = numberRect.anchorMax = numberRect.pivot = new Vector2(0f, 1f);
            numberRect.anchoredPosition = new Vector2(numberOffset.x, -numberOffset.y);
            var number = numberRect.gameObject.AddComponent<PixelText>();
            number.Configure(font, PixelText.Align.Left);
            number.SetText((index + 1).ToString(), numberColor);
        }

        private void CreateButton(Transform strip, int index)
        {
            int y = StripPadding + (buttonIcons.Length - 1 - index) * CellHeight;   // 1er bouton en haut
            var cell = CreateImage(strip, $"Button{index}", StripPadding, y, CellWidth, cellSprite, true);
            cell.rectTransform.sizeDelta = new Vector2(CellWidth, CellHeight);
            var button = cell.gameObject.AddComponent<MenuButton>();
            button.Setup(cellSprite, null, hoverSprite);
            int tab = index;   // copie pour la fermeture
            button.Clicked += () => OnButton(tab);

            var iconSprite = buttonIcons[index];
            if (iconSprite == null) return;
            var size = iconSprite.rect.size;
            // centrée dans la cellule ; plus large que la bande (tête de Goku) = dépasse par-dessus les bords
            var icon = CreateImage(cell.transform, "Icon", Mathf.FloorToInt((CellWidth - size.x) / 2f),
                Mathf.FloorToInt((CellHeight - size.y) / 2f), 0, iconSprite, false);
            icon.rectTransform.sizeDelta = size;
        }

        private void OnButton(int index)
        {
            if (menu == null || index >= 4) return;   // radar, Dragon Ball, Options : rien pour l'instant
            if (menu.IsOpen && menu.CurrentTab == index)
            {
                menu.SetOpen(false);
                return;
            }
            menu.ShowTab(index);
            menu.SetOpen(true);
        }

        private void Refresh()
        {
            for (int i = 0; i < Hotbar.SlotCount; i++)
            {
                var icon = itemIcons[i];
                if (icon == null) continue;
                var item = Hotbar.Get(i);
                var sprite = item != null ? item.icon : null;
                icon.enabled = sprite != null;
                if (sprite == null) continue;
                icon.sprite = sprite;
                var size = sprite.rect.size;
                icon.rectTransform.sizeDelta = size;   // taille réelle, centrée au pixel
                icon.rectTransform.anchoredPosition = new Vector2(Mathf.Floor((SlotSize - size.x) / 2f), Mathf.Floor((SlotSize - size.y) / 2f));
            }
        }

        private static UIImage CreateImage(Transform parent, string objectName, float x, float y, float size, Sprite sprite, bool raycast)
        {
            var r = CreateRect(parent, objectName, x, y, size, size);
            var image = r.gameObject.AddComponent<UIImage>();
            image.sprite = sprite;
            image.raycastTarget = raycast;
            return image;
        }

        // Rectangle placé depuis le coin bas-gauche de son parent
        private static RectTransform CreateRect(Transform parent, string objectName, float x, float y, float width, float height)
        {
            var go = new GameObject(objectName, typeof(RectTransform));
            var r = (RectTransform)go.transform;
            r.SetParent(parent, false);
            r.anchorMin = r.anchorMax = r.pivot = Vector2.zero;
            r.anchoredPosition = new Vector2(x, y);
            r.sizeDelta = new Vector2(width, height);
            return r;
        }
    }
}

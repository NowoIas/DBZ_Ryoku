using System.Collections.Generic;
using DBZ.Social;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UIImage = UnityEngine.UI.Image;

namespace DBZ.UI
{
    // Contenu de l'onglet SOCIAL (maquette Claude validée le 2026-12-18) : « EN LIGNE n/total », puis une ligne
    // par ami (portrait = tête d'un perso, nom, état coloré EN LIGNE / INACTIF / HORS LIGNE, niveau), hors ligne grisés et en bas de la liste.
    // Clic sur une ligne = la sélectionner (cadre or + barre or) ; la ligne sélectionnée a un bouton RETIRER.
    // « + AJOUTER » ne fait rien pour l'instant (choix util.). Liste qui défile (molette ou poignée) au-delà de 6 amis.
    // Séparateur fondu, piste de défilement : dessinés dans l'image de l'onglet ; le reste est créé ici.
    // Positions en pixels depuis le coin haut-gauche de la fenêtre (lignes : depuis le coin de la ligne).
    public class SocialPanel : MonoBehaviour, IScrollHandler
    {
        [SerializeField] private PixelFont font;
        [Tooltip("Amis donnés au début de la partie (test : le jeu est solo)")]
        [SerializeField] private FriendList.Friend[] startingFriends = new FriendList.Friend[0];

        [Header("Images")]
        [Tooltip("Cadre orange en 9-slice (bord de 2 px)")]
        [SerializeField] private Sprite rowSprite;
        [Tooltip("Cadre or de la ligne sélectionnée (9-slice)")]
        [SerializeField] private Sprite rowSelectedSprite;
        [SerializeField] private Sprite portraitFrameSprite;
        [SerializeField] private Sprite removeSprite;
        [SerializeField] private Sprite removeHoverSprite;
        [SerializeField] private Sprite addSprite;
        [SerializeField] private Sprite addHoverSprite;

        [Header("Couleurs")]
        [SerializeField] private Color goldColor = new Color32(247, 192, 45, 255);
        [SerializeField] private Color creamColor = new Color32(251, 242, 206, 255);
        [SerializeField] private Color greyColor = new Color32(150, 150, 140, 255);
        [SerializeField] private Color dimColor = new Color32(96, 92, 84, 255);
        [SerializeField] private Color greenColor = new Color32(124, 240, 90, 255);
        [SerializeField] private Color thumbColor = new Color32(225, 86, 27, 255);

        private const int HeaderX = 15, HeaderY = 29;
        private const int ListX = 13, ListTop = 44, ListWidth = 265, ListHeight = 161, RowHeight = 26, RowGap = 1;
        private const int ThumbX = 281, ThumbWidth = 5, ScrollStep = 9, MinThumb = 8;
        private const int AddX = 13, AddY = 212;
        private const int LevelRight = 258, RemoveWidth = 51, RemoveHeight = 12;

        private PixelText headerLabel;
        private PixelText headerCount;
        private RectTransform content;
        private RectTransform thumb;
        private FriendList.Friend selected;
        private int offset;
        private int contentHeight;
        private int dragStartOffset;

        private int MaxOffset => Mathf.Max(0, contentHeight - ListHeight);

        private void Awake()
        {
            headerLabel = CreateText(transform, "OnlineLabel", HeaderX, HeaderY, 60, PixelText.Align.Left);
            headerLabel.SetText("EN LIGNE", greyColor);
            headerCount = CreateText(transform, "OnlineCount", HeaderX + TextWidth("EN LIGNE") + 4, HeaderY, 40, PixelText.Align.Left);

            // Zone de la liste : masque + fond transparent qui reçoit la molette
            var viewport = CreateImage(transform, "FriendList", ListX, ListTop, ListWidth, ListHeight, null);
            viewport.color = Color.clear;
            viewport.raycastTarget = true;
            viewport.gameObject.AddComponent<RectMask2D>();
            content = CreateRect(viewport.transform, "Content", 0, 0, ListWidth, 0);

            var thumbImage = CreateImage(transform, "FriendThumb", ThumbX, ListTop, ThumbWidth, ListHeight, null);
            thumbImage.color = thumbColor;
            thumbImage.raycastTarget = true;
            thumb = thumbImage.rectTransform;
            var drag = thumbImage.gameObject.AddComponent<InventoryScrollThumb>();
            drag.DragStarted += () => dragStartOffset = offset;
            drag.Dragged += OnThumbDragged;

            // « + AJOUTER » : sans effet pour l'instant
            var add = CreateImage(transform, "AddButton", AddX, AddY, addSprite != null ? addSprite.rect.width : 274, addSprite != null ? addSprite.rect.height : 19, addSprite);
            add.raycastTarget = true;
            add.gameObject.AddComponent<MenuButton>().Setup(addSprite, null, addHoverSprite);
        }

        private void OnEnable()
        {
            FriendList.EnsureStarted(startingFriends);
            FriendList.Changed += Rebuild;
            var sorted = FriendList.Sorted;
            if (selected == null || !sorted.Contains(selected)) selected = sorted.Count > 0 ? sorted[0] : null;
            Rebuild();
        }

        private void OnDisable() => FriendList.Changed -= Rebuild;

        private void Select(FriendList.Friend friend)
        {
            if (friend == selected) return;
            selected = friend;
            Rebuild();
        }

        private void Remove(FriendList.Friend friend)
        {
            if (friend == selected) selected = null;
            FriendList.Remove(friend);   // Changed → Rebuild
        }

        private void Rebuild()
        {
            headerCount.SetText($"{FriendList.OnlineCount}/{FriendList.Count}", goldColor);

            for (int i = content.childCount - 1; i >= 0; i--)
            {
                var child = content.GetChild(i).gameObject;
                child.SetActive(false);   // caché tout de suite, détruit en fin d'image
                Destroy(child);
            }
            var friends = FriendList.Sorted;
            if (selected != null && !friends.Contains(selected)) selected = null;
            int y = 0;
            for (int i = 0; i < friends.Count; i++)
            {
                BuildRow(friends[i], i, y);
                y += RowHeight + RowGap;
            }
            contentHeight = Mathf.Max(0, y - RowGap);
            content.sizeDelta = new Vector2(ListWidth, contentHeight);
            ApplyOffset();
        }

        private void BuildRow(FriendList.Friend friend, int index, int y)
        {
            bool isSelected = friend == selected;
            bool offline = friend.status == FriendList.Status.Offline;

            var row = CreateImage(content, $"Friend{index}", 0, y, ListWidth, RowHeight, isSelected ? rowSelectedSprite : rowSprite);
            row.type = UIImage.Type.Sliced;
            row.raycastTarget = true;
            row.gameObject.AddComponent<MenuButton>().Clicked += () => Select(friend);
            var r = row.transform;

            if (isSelected) CreateImage(r, "SelectionBar", 2, 2, 2, RowHeight - 4, null).color = goldColor;

            CreateImage(r, "PortraitFrame", 6, 2, 22, 22, portraitFrameSprite);
            var head = offline && friend.portraitOffline != null ? friend.portraitOffline : friend.portrait;
            if (head != null) CreateImage(r, "Portrait", 7, 3, 20, 20, head);

            CreateText(r, "Name", 32, 4, 150, PixelText.Align.Left).SetText(friend.name, offline ? dimColor : creamColor);
            string label; Color color;
            switch (friend.status)
            {
                case FriendList.Status.Online: label = "EN LIGNE"; color = greenColor; break;
                case FriendList.Status.Idle: label = "INACTIF"; color = goldColor; break;
                default: label = "HORS LIGNE"; color = dimColor; break;
            }
            CreateImage(r, "StatusDot", 32, 15, 3, 3, null).color = color;
            CreateText(r, "Status", 37, 13, 100, PixelText.Align.Left).SetText(label, color);

            CreateText(r, "Level", LevelRight + 1 - 40, 9, 40, PixelText.Align.Right).SetText($"NV{friend.level}", offline ? dimColor : goldColor);

            if (isSelected)
            {
                int right = LevelRight - TextWidth("NV99") - 8;
                var remove = CreateImage(r, "RemoveButton", right - RemoveWidth + 1, 7, RemoveWidth, RemoveHeight, removeSprite);
                remove.raycastTarget = true;
                var removeButton = remove.gameObject.AddComponent<MenuButton>();
                removeButton.Setup(removeSprite, null, removeHoverSprite);
                removeButton.Clicked += () => Remove(friend);
            }
        }

        public void OnScroll(PointerEventData e)
        {
            if (e.scrollDelta.y == 0f) return;
            offset += e.scrollDelta.y > 0f ? -ScrollStep : ScrollStep;
            ApplyOffset();
        }

        private void OnThumbDragged(float pixelsDown)
        {
            float free = ListHeight - thumb.rect.height;
            if (free <= 0f || MaxOffset <= 0) return;
            offset = dragStartOffset + Mathf.RoundToInt(pixelsDown * MaxOffset / free);
            ApplyOffset();
        }

        private void ApplyOffset()
        {
            offset = Mathf.Clamp(offset, 0, MaxOffset);
            content.anchoredPosition = new Vector2(0f, offset);
            bool scrolls = MaxOffset > 0;
            thumb.gameObject.SetActive(scrolls);
            if (!scrolls) return;
            int h = Mathf.Max(MinThumb, Mathf.RoundToInt(ListHeight * (float)ListHeight / contentHeight));
            int top = Mathf.RoundToInt((ListHeight - h) * offset / (float)MaxOffset);
            thumb.sizeDelta = new Vector2(ThumbWidth, h);
            thumb.anchoredPosition = new Vector2(ThumbX, -(ListTop + top));
        }

        private int TextWidth(string text) => font != null ? font.Width(text) : text.Length * 4;

        private PixelText CreateText(Transform parent, string objectName, int x, int y, int width, PixelText.Align alignment)
        {
            var r = CreateRect(parent, objectName, x, y, width, 8);
            var text = r.gameObject.AddComponent<PixelText>();
            text.Configure(font, alignment);
            return text;
        }

        private UIImage CreateImage(Transform parent, string objectName, float x, float y, float width, float height, Sprite sprite)
        {
            var r = CreateRect(parent, objectName, x, y, width, height);
            var image = r.gameObject.AddComponent<UIImage>();
            image.sprite = sprite;
            image.raycastTarget = false;
            return image;
        }

        private static RectTransform CreateRect(Transform parent, string objectName, float x, float y, float width, float height)
        {
            var go = new GameObject(objectName, typeof(RectTransform));
            var r = (RectTransform)go.transform;
            r.SetParent(parent, false);
            r.anchorMin = r.anchorMax = new Vector2(0f, 1f);
            r.pivot = new Vector2(0f, 1f);
            r.anchoredPosition = new Vector2(x, -y);
            r.sizeDelta = new Vector2(width, height);
            return r;
        }
    }
}

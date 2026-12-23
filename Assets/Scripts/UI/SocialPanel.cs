using System.Collections.Generic;
using DBZ.Social;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UIImage = UnityEngine.UI.Image;

namespace DBZ.UI
{
    // Contenu de l'onglet SOCIAL (maquette Claude validée le 2026-12-18) : barre de recherche + « EN LIGNE n/total » à droite, puis une ligne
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
        [SerializeField] private Sprite messageSprite;
        [SerializeField] private Sprite messageHoverSprite;
        [Tooltip("Fenêtre de confirmation de RETIRER : cadre 9-slice et boutons OUI / NON")]
        [SerializeField] private Sprite dialogSprite;
        [SerializeField] private Sprite yesSprite;
        [SerializeField] private Sprite yesHoverSprite;
        [SerializeField] private Sprite noSprite;
        [SerializeField] private Sprite noHoverSprite;
        [Tooltip("Poignée de défilement (celle de l'inventaire) : toujours visible, en haut quand la liste ne défile pas ; vide = rectangle de Thumb Color à la taille de la liste")]
        [SerializeField] private Sprite thumbSprite;

        [Header("Couleurs")]
        [SerializeField] private Color goldColor = new Color32(247, 192, 45, 255);
        [SerializeField] private Color creamColor = new Color32(251, 242, 206, 255);
        [SerializeField] private Color greyColor = new Color32(150, 150, 140, 255);
        [SerializeField] private Color dimColor = new Color32(96, 92, 84, 255);
        [SerializeField] private Color greenColor = new Color32(124, 240, 90, 255);
        [SerializeField] private Color thumbColor = new Color32(225, 86, 27, 255);

        private const int HeaderX = 15, HeaderY = 32;
        private const int ListX = 13, ListTop = 49, ListWidth = 265, ListHeight = 161, RowHeight = 26, RowGap = 1;
        private const int ThumbX = 281, ThumbWidth = 5, ScrollStep = 9, MinThumb = 8;
        private const int AddX = 13, AddY = 214;
        private const int LevelRight = 258, RemoveWidth = 51, RemoveHeight = 12;

        // Barre de recherche (à gauche de l'en-tête) : clic = saisie, filtre les amis par nom
        private const int SearchX = 13, SearchY = 28, SearchWidth = 150, SearchHeight = 13, HeaderRight = 278;
        private PixelText searchText;
        private UIImage searchCursor;
        private string search = "";
        private bool searching;
        // Confirmation de RETIRER
        private GameObject dialog;
        private PixelText dialogText;
        private FriendList.Friend pendingRemove;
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
            // « EN LIGNE n/total » calé à droite ; la barre de recherche prend sa place à gauche
            headerLabel = CreateText(transform, "OnlineLabel", 0, HeaderY, 60, PixelText.Align.Left);
            headerLabel.SetText("EN LIGNE", greyColor);
            headerCount = CreateText(transform, "OnlineCount", 0, HeaderY, 40, PixelText.Align.Left);
            var searchBack = CreateImage(transform, "Search", SearchX, SearchY, SearchWidth, SearchHeight, rowSprite);
            searchBack.type = UIImage.Type.Sliced;
            searchBack.raycastTarget = true;
            searchBack.gameObject.AddComponent<MenuButton>().Clicked += BeginSearch;
            searchText = CreateText(searchBack.transform, "Text", 4, 3, SearchWidth - 8, PixelText.Align.Left);
            searchCursor = CreateImage(searchBack.transform, "Cursor", 4, 3, 1, 7, null);
            searchCursor.color = creamColor;
            ShowSearch();

            // Zone de la liste : masque + fond transparent qui reçoit la molette
            var viewport = CreateImage(transform, "FriendList", ListX, ListTop, ListWidth, ListHeight, null);
            viewport.color = Color.clear;
            viewport.raycastTarget = true;
            viewport.gameObject.AddComponent<RectMask2D>();
            content = CreateRect(viewport.transform, "Content", 0, 0, ListWidth, 0);

            var thumbImage = CreateImage(transform, "FriendThumb", ThumbX, ListTop, ThumbWidth, ListHeight, null);
            if (thumbSprite != null) thumbImage.sprite = thumbSprite;
            else thumbImage.color = thumbColor;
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

        private void OnDisable()
        {
            FriendList.Changed -= Rebuild;
            StopSearch();
            CloseDialog();
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (dialog != null && dialog.activeSelf)
            {
                if (keyboard.escapeKey.wasPressedThisFrame) CloseDialog();
                else if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame) ConfirmRemove();
                return;
            }
            if (!searching) return;
            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                search = "";
                StopSearch();
                Rebuild();
            }
            else if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame) StopSearch();
            else if (keyboard.backspaceKey.wasPressedThisFrame && search.Length > 0)
            {
                search = search.Substring(0, search.Length - 1);
                Rebuild();
            }
            if (searching) searchCursor.enabled = Mathf.Repeat(Time.unscaledTime, 1f) < 0.5f;
        }

        // Recherche : touches de Goku et du menu bloquées pendant la frappe (TextEntry), texte lu selon le clavier
        private void BeginSearch()
        {
            if (searching || TextEntry.BlocksKeys) return;
            searching = true;
            TextEntry.Begin();
            if (Keyboard.current != null) Keyboard.current.onTextInput += OnSearchInput;
            ShowSearch();
        }

        private void StopSearch()
        {
            if (!searching) return;
            searching = false;
            TextEntry.End();
            if (Keyboard.current != null) Keyboard.current.onTextInput -= OnSearchInput;
            ShowSearch();
        }

        private void OnSearchInput(char ch)
        {
            if (!searching || char.IsControl(ch) || search.Length >= 16) return;
            search += ch;
            Rebuild();
        }

        private void ShowSearch()
        {
            bool empty = search.Length == 0;
            searchText.SetText(empty && !searching ? "RECHERCHER..." : search.ToUpperInvariant(), empty && !searching ? dimColor : creamColor);
            ((RectTransform)searchCursor.transform).anchoredPosition = new Vector2(4 + (empty ? 0 : TextWidth(search.ToUpperInvariant()) + 1), -3);
            searchCursor.enabled = searching;
        }

        // RETIRER : fenêtre « Retirer X de tes amis ? » OUI / NON au milieu de l'onglet ; Échap ou NON annulent
        private void AskRemove(FriendList.Friend friend)
        {
            pendingRemove = friend;
            if (dialog == null) BuildDialog();
            dialogText.SetText($"RETIRER {friend.name}", creamColor);
            dialog.SetActive(true);
            dialog.transform.SetAsLastSibling();
        }

        private void ConfirmRemove()
        {
            var friend = pendingRemove;
            CloseDialog();
            if (friend != null) Remove(friend);
        }

        private void CloseDialog()
        {
            pendingRemove = null;
            if (dialog != null) dialog.SetActive(false);
        }

        private void BuildDialog()
        {
            // Voile transparent sur tout l'onglet : rien d'autre ne répond tant que la fenêtre est ouverte
            var blocker = CreateImage(transform, "RemoveDialog", 0, 0, 299, 245, null);
            blocker.color = new Color(0f, 0f, 0f, 0.35f);
            blocker.raycastTarget = true;
            dialog = blocker.gameObject;
            const int W = 150, H = 50;
            int x = (299 - W) / 2, y = 90;
            var box = CreateImage(dialog.transform, "Box", x, y, W, H, dialogSprite);
            box.type = UIImage.Type.Sliced;
            CreateImage(box.transform, "Inside", 2, 2, W - 4, H - 4, null).color = new Color32(16, 12, 10, 240);
            dialogText = CreateText(box.transform, "Question", 0, 10, W, PixelText.Align.Center);
            CreateText(box.transform, "Question2", 0, 19, W, PixelText.Align.Center).SetText("DE TES AMIS ?", greyColor);
            var yes = CreateImage(box.transform, "Yes", W / 2 - 40, 32, 36, 12, yesSprite);
            yes.raycastTarget = true;
            var yesButton = yes.gameObject.AddComponent<MenuButton>();
            yesButton.Setup(yesSprite, null, yesHoverSprite);
            yesButton.Clicked += ConfirmRemove;
            var no = CreateImage(box.transform, "No", W / 2 + 4, 32, 36, 12, noSprite);
            no.raycastTarget = true;
            var noButton = no.gameObject.AddComponent<MenuButton>();
            noButton.Setup(noSprite, null, noHoverSprite);
            noButton.Clicked += CloseDialog;
        }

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
            string count = $"{FriendList.OnlineCount}/{FriendList.Count}";
            headerCount.SetText(count, goldColor);
            int countX = HeaderRight - TextWidth(count);
            ((RectTransform)headerCount.transform).anchoredPosition = new Vector2(countX, -HeaderY);
            ((RectTransform)headerLabel.transform).anchoredPosition = new Vector2(countX - 4 - TextWidth("EN LIGNE"), -HeaderY);
            ShowSearch();

            for (int i = content.childCount - 1; i >= 0; i--)
            {
                var child = content.GetChild(i).gameObject;
                child.SetActive(false);   // caché tout de suite, détruit en fin d'image
                Destroy(child);
            }
            var friends = new List<FriendList.Friend>();
            foreach (var f in FriendList.Sorted)
                if (search.Length == 0 || f.name.IndexOf(search, System.StringComparison.OrdinalIgnoreCase) >= 0) friends.Add(f);
            if (selected != null && !friends.Contains(selected)) selected = friends.Count > 0 ? friends[0] : null;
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
                removeButton.Clicked += () => AskRemove(friend);
                // MESSAGE (bleu) à gauche de RETIRER : canal Privé du chat vers cet ami
                var message = CreateImage(r, "MessageButton", right - RemoveWidth + 1 - RemoveWidth - 3, 7, RemoveWidth, RemoveHeight, messageSprite);
                message.raycastTarget = true;
                var messageButton = message.gameObject.AddComponent<MenuButton>();
                messageButton.Setup(messageSprite, null, messageHoverSprite);
                messageButton.Clicked += () => ChatPanel.StartPrivate(friend.name);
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
            // Poignée toujours visible (comme dans l'inventaire) : en haut tant que la liste ne défile pas
            bool scrolls = MaxOffset > 0;
            int h = thumbSprite != null ? Mathf.RoundToInt(thumbSprite.rect.height)
                : Mathf.Max(MinThumb, Mathf.RoundToInt(ListHeight * (float)ListHeight / Mathf.Max(contentHeight, ListHeight)));
            int top = scrolls ? Mathf.RoundToInt((ListHeight - h) * offset / (float)MaxOffset) : 0;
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

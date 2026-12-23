using System;
using System.Collections.Generic;
using DBZ.Quests;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UIImage = UnityEngine.UI.Image;

namespace DBZ.UI
{
    // Contenu de l'onglet QUÊTES (maquette v2 validée le 2026-12-18) : 2 sous-onglets pleine largeur
    // (EN COURS / TERMINEES, avec leur nombre), puis une carte par quête sur toute la largeur.
    // Carte repliée : icône (« ! » or = principale, « ? » bleu = secondaire, case cochée = terminée), titre,
    // barre et compte du 1er objectif (ou « TERMINEE »), flèche. Clic sur le haut de la carte = la déplier
    // (PNJ, lieu, type, description, objectifs, récompenses) ; les cartes suivantes descendent.
    // Une seule carte dépliée à la fois. Liste qui défile (molette ou poignée) quand elle dépasse.
    // Séparateur fondu et piste de défilement dessinés dans l'image de l'onglet ; le reste est créé ici.
    // Positions en pixels depuis le coin haut-gauche de la fenêtre (cartes : depuis le coin de la carte).
    public class QuestPanel : MonoBehaviour, IScrollHandler
    {
        [Serializable]
        public struct StartingQuest
        {
            public QuestData quest;
            [Tooltip("Avancement de chaque objectif au départ (test)")]
            public int[] progress;
        }

        [SerializeField] private PixelFont font;
        [Tooltip("Quêtes données au début de la partie (test : il n'y a pas encore de PNJ)")]
        [SerializeField] private StartingQuest[] startingQuests = new StartingQuest[0];

        [Header("Images")]
        [SerializeField] private Sprite tabActiveSprite;
        [SerializeField] private Sprite tabIdleSprite;
        [Tooltip("Cadre orange en 9-slice (bord de 2 px)")]
        [SerializeField] private Sprite cardSprite;
        [Tooltip("Cadre or de la carte dépliée (9-slice)")]
        [SerializeField] private Sprite cardOpenSprite;
        [SerializeField] private Sprite barBackSprite;
        [SerializeField] private Sprite barSprite;
        [SerializeField] private Sprite boxSprite;
        [SerializeField] private Sprite boxDoneSprite;
        [Tooltip("Flèche blanche vers le bas, teintée (retournée quand la carte est dépliée)")]
        [SerializeField] private Sprite arrowSprite;
        [SerializeField] private Sprite coinSprite;
        [Tooltip("Poignée de défilement (celle de l'inventaire) : toujours visible, en haut quand la liste ne défile pas ; vide = rectangle de Thumb Color à la taille de la liste")]
        [SerializeField] private Sprite thumbSprite;

        [Header("Couleurs")]
        [SerializeField] private Color goldColor = new Color32(247, 192, 45, 255);
        [SerializeField] private Color creamColor = new Color32(251, 242, 206, 255);
        [SerializeField] private Color greyColor = new Color32(150, 150, 140, 255);
        [SerializeField] private Color dimColor = new Color32(96, 92, 84, 255);
        [SerializeField] private Color greenColor = new Color32(124, 240, 90, 255);
        [SerializeField] private Color blueColor = new Color32(120, 170, 240, 255);
        [SerializeField] private Color orangeColor = new Color32(225, 86, 27, 255);
        [SerializeField] private Color xpColor = new Color32(194, 90, 243, 255);
        [SerializeField] private Color lineColor = new Color32(129, 95, 45, 255);
        [SerializeField] private Color thumbColor = new Color32(225, 86, 27, 255);

        // Sous-onglets
        private const int TabTop = 28, TabWidth = 136;
        private static readonly int[] TabX = { 13, 151 };
        // Liste et défilement
        private const int ListX = 13, ListTop = 48, ListWidth = 265, ListHeight = 185, CardGap = 2;
        private const int ThumbX = 281, ThumbWidth = 5, ScrollStep = 9, MinThumb = 8;
        // Carte (depuis son coin haut-gauche)
        private const int HeaderHeight = 25, BodyX = 6, BodyWidth = 252, BarWidth = 224, RatioRight = 259;
        private const int LineStep = 9;

        private readonly UIImage[] tabImages = new UIImage[2];
        private readonly PixelText[] tabLabels = new PixelText[2];
        private readonly PixelText[] tabCounts = new PixelText[2];
        private RectTransform content;
        private RectTransform thumb;
        private readonly List<int> cardTops = new List<int>();
        private readonly List<int> cardHeights = new List<int>();

        private int tab;          // 0 = en cours, 1 = terminées
        private int openIndex = -1;
        private int offset;       // pixels défilés
        private int contentHeight;
        private int dragStartOffset;

        private int MaxOffset => Mathf.Max(0, contentHeight - ListHeight);

        private void Awake()
        {
            string[] names = { "EN COURS", "TERMINEES" };
            for (int t = 0; t < 2; t++)
            {
                int index = t;   // copie pour la fermeture
                tabImages[t] = CreateImage(transform, $"SubTab{t}", TabX[t], TabTop, TabWidth, 12, tabIdleSprite);
                tabImages[t].raycastTarget = true;
                tabImages[t].gameObject.AddComponent<MenuButton>().Clicked += () => SetTab(index);
                tabLabels[t] = CreateText(tabImages[t].transform, "Label", 0, 2, 100, PixelText.Align.Left);
                tabLabels[t].SetText(names[t]);
                tabCounts[t] = CreateText(tabImages[t].transform, "Count", 0, 2, 30, PixelText.Align.Left);
            }

            // Zone de la liste : masque + fond transparent qui reçoit la molette
            var viewport = CreateImage(transform, "QuestList", ListX, ListTop, ListWidth, ListHeight, null);
            viewport.color = Color.clear;
            viewport.raycastTarget = true;
            viewport.gameObject.AddComponent<RectMask2D>();
            content = CreateRect(viewport.transform, "Content", 0, 0, ListWidth, 0);

            var thumbImage = CreateImage(transform, "QuestThumb", ThumbX, ListTop, ThumbWidth, ListHeight, null);
            if (thumbSprite != null) thumbImage.sprite = thumbSprite;
            else thumbImage.color = thumbColor;
            thumbImage.raycastTarget = true;
            thumb = thumbImage.rectTransform;
            var drag = thumbImage.gameObject.AddComponent<InventoryScrollThumb>();
            drag.DragStarted += () => dragStartOffset = offset;
            drag.Dragged += OnThumbDragged;
        }

        private void OnEnable()
        {
            var list = new List<(QuestData, int[])>();
            foreach (var q in startingQuests) list.Add((q.quest, q.progress));
            QuestLog.EnsureStarted(list);
            QuestLog.Changed += Rebuild;
            Rebuild();
        }

        private void OnDisable() => QuestLog.Changed -= Rebuild;

        private void SetTab(int t)
        {
            if (t == tab) return;
            tab = t;
            openIndex = -1;
            offset = 0;
            Rebuild();
        }

        private void Toggle(int index)
        {
            openIndex = openIndex == index ? -1 : index;
            Rebuild();
            if (openIndex < 0) return;
            // Carte dépliée gardée visible : en entier si elle tient, sinon son haut
            int top = cardTops[index], bottom = top + cardHeights[index];
            if (bottom > offset + ListHeight) offset = Mathf.Min(top, bottom - ListHeight);
            if (top < offset) offset = top;
            ApplyOffset();
        }

        private void Rebuild()
        {
            var inProgress = QuestLog.InProgress;
            var done = QuestLog.Done;
            int[] counts = { inProgress.Count, done.Count };
            for (int t = 0; t < 2; t++)
            {
                bool active = t == tab;
                tabImages[t].sprite = active ? tabActiveSprite : tabIdleSprite;
                tabLabels[t].SetText(tabLabels[t].Text, active ? creamColor : greyColor);
                tabCounts[t].SetText(counts[t].ToString(), active ? goldColor : dimColor);
                // Nom + nombre centrés ensemble dans le sous-onglet
                int labelWidth = TextWidth(tabLabels[t].Text), total = labelWidth + 4 + TextWidth(counts[t].ToString());
                int x = (TabWidth - total) / 2;
                ((RectTransform)tabLabels[t].transform).anchoredPosition = new Vector2(x, -2);
                ((RectTransform)tabCounts[t].transform).anchoredPosition = new Vector2(x + labelWidth + 4, -2);
            }

            for (int i = content.childCount - 1; i >= 0; i--)
            {
                var child = content.GetChild(i).gameObject;
                child.SetActive(false);   // caché tout de suite, détruit en fin d'image
                Destroy(child);
            }
            cardTops.Clear();
            cardHeights.Clear();
            var entries = tab == 0 ? inProgress : done;
            if (openIndex >= entries.Count) openIndex = -1;
            int y = 0;
            for (int i = 0; i < entries.Count; i++)
            {
                int h = BuildCard(entries[i], i, y, i == openIndex);
                cardTops.Add(y);
                cardHeights.Add(h);
                y += h + CardGap;
            }
            contentHeight = Mathf.Max(0, y - CardGap);
            content.sizeDelta = new Vector2(ListWidth, contentHeight);
            ApplyOffset();
        }

        // Carte d'une quête ; renvoie sa hauteur en pixels
        private int BuildCard(QuestLog.Entry entry, int index, int y, bool isOpen)
        {
            var quest = entry.Quest;
            bool isDone = entry.IsDone;
            var lines = isOpen && font != null ? PixelText.WrapToWidth(quest.description ?? "", font, BodyWidth) : new List<string>();
            int height = isOpen ? 72 + LineStep * lines.Count + 10 * quest.goals.Length : HeaderHeight;

            var card = CreateImage(content, $"Quest{index}", 0, y, ListWidth, height, isOpen ? cardOpenSprite : cardSprite);
            card.type = UIImage.Type.Sliced;
            var c = card.transform;

            // Haut de la carte : zone cliquable qui déplie / replie
            var header = CreateImage(c, "Header", 0, 0, ListWidth, HeaderHeight - 1, null);
            header.color = Color.clear;
            header.raycastTarget = true;
            header.gameObject.AddComponent<MenuButton>().Clicked += () => Toggle(index);

            if (isDone) CreateImage(c, "Icon", 4, 4, 7, 7, boxDoneSprite);
            else
            {
                var icon = CreateText(c, "Icon", quest.isMain ? 5 : 4, 4, 8, PixelText.Align.Left);
                icon.SetText(quest.isMain ? "!" : "?", quest.isMain ? goldColor : blueColor);
            }
            CreateText(c, "Title", 13, 4, 230, PixelText.Align.Left).SetText(quest.title, isOpen ? goldColor : creamColor);

            // Flèche : vers le bas = déplier, vers le haut = replier
            var arrow = CreateImage(c, "Arrow", 254, 6, 5, 3, arrowSprite);
            arrow.color = isOpen ? creamColor : greyColor;
            if (isOpen) arrow.rectTransform.localScale = new Vector3(1f, -1f, 1f);
            if (isOpen) arrow.rectTransform.anchoredPosition = new Vector2(254, -9);   // retournée autour de son bord haut

            if (isDone) CreateText(c, "Status", 13, 14, 100, PixelText.Align.Left).SetText("TERMINEE", greenColor);
            else if (quest.goals.Length > 0)
            {
                int current = entry.Progress[0], required = quest.goals[0].required;
                CreateImage(c, "BarBack", 5, 15, BarWidth + 2, 5, barBackSprite);
                var fill = CreateImage(c, "Bar", 6, 16, BarWidth, 3, barSprite);
                fill.type = UIImage.Type.Filled;
                fill.fillMethod = UIImage.FillMethod.Horizontal;
                fill.fillOrigin = (int)UIImage.OriginHorizontal.Left;
                fill.fillAmount = Mathf.Round(BarWidth * Mathf.Clamp01(current / (float)required)) / BarWidth;   // pixels entiers
                CreateText(c, "Ratio", RatioRight + 1 - 60, 14, 60, PixelText.Align.Right).SetText($"{current}/{required}", creamColor);
            }

            if (isOpen) BuildBody(c, entry, lines.Count);
            return height;
        }

        // Partie dépliée : PNJ, lieu, type, description, objectifs, récompenses
        private void BuildBody(Transform c, QuestLog.Entry entry, int descriptionLines)
        {
            var quest = entry.Quest;
            var line = CreateImage(c, "Line", BodyX, 25, BodyWidth + 1, 1, null);
            line.color = lineColor;

            int y = 29;
            int x = Label(c, "NpcLabel", "PNJ", BodyX, y, greyColor);
            x = Label(c, "Npc", quest.npc, x + 4, y, creamColor);
            x = Label(c, "PlaceLabel", "LIEU", x + 10, y, greyColor);
            Label(c, "Place", quest.place, x + 4, y, creamColor);
            CreateText(c, "Kind", BodyX + BodyWidth - 99, y, 100, PixelText.Align.Right)
                .SetText(quest.isMain ? "PRINCIPALE" : "SECONDAIRE", quest.isMain ? orangeColor : blueColor);

            y = 40;
            var description = CreateText(c, "Description", BodyX, y, BodyWidth, PixelText.Align.Left);
            ((RectTransform)description.transform).sizeDelta = new Vector2(BodyWidth, LineStep * Mathf.Max(1, descriptionLines));
            description.SetWrap(true);
            description.SetText(quest.description, creamColor);
            y += LineStep * descriptionLines + 4;

            Label(c, "GoalsLabel", "OBJECTIFS", BodyX, y, greyColor);
            y += 10;
            for (int g = 0; g < quest.goals.Length; g++)
            {
                var goal = quest.goals[g];
                bool reached = entry.Progress[g] >= goal.required;
                CreateImage(c, $"GoalBox{g}", BodyX, y, 7, 7, reached ? boxDoneSprite : boxSprite);
                int end = Label(c, $"Goal{g}", goal.label, BodyX + 10, y, reached ? greenColor : creamColor);
                if (goal.required > 1) Label(c, $"GoalCount{g}", $"{entry.Progress[g]}/{goal.required}", end + 6, y, reached ? greenColor : creamColor);
                y += 10;
            }

            y += 4;
            x = Label(c, "RewardsLabel", "RECOMPENSES", BodyX, y, greyColor);
            if (coinSprite != null) CreateImage(c, "Coin", x + 6, y, coinSprite.rect.width, coinSprite.rect.height, coinSprite);
            x = Label(c, "Zeni", "+" + quest.zeniReward, x + 15, y, goldColor);
            Label(c, "Xp", "+" + quest.xpReward + " XP", x + 8, y, xpColor);
        }

        // Texte sur une ligne ; renvoie le x juste après son dernier pixel
        private int Label(Transform parent, string objectName, string value, int x, int y, Color color)
        {
            value ??= "";
            CreateText(parent, objectName, x, y, Mathf.Max(1, TextWidth(value) + 2), PixelText.Align.Left).SetText(value, color);
            return x + TextWidth(value);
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

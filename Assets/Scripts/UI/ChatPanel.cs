using System.Collections.Generic;
using System.Text;
using DBZ.Social;
using UnityEngine;
using UnityEngine.InputSystem;
using UIImage = UnityEngine.UI.Image;

namespace DBZ.UI
{
    // Chat en bas à gauche du HUD (maquette validée le 2026-12-19) : Entrée ouvre la barre de saisie et le cadre
    // des messages (fond en dégradé, transparent en haut) ; Entrée envoie (barre vide = ferme), Échap ferme.
    // La barre de saisie reste toujours affichée ; un clic dessus ouvre aussi le chat. À sa gauche, le choix du canal
    // (Carte : bulle sous le perso aussi ; Général : autre couleur ; Groupe : plus tard), Tab pendant la saisie.
    // Pendant la saisie, Goku et le menu sont bloqués (TextEntry). Chat fermé : chaque nouveau message reste visible
    // visibleDuration s puis s'efface en fadeDuration s, sans fond. Tout est créé au lancement.
    public class ChatPanel : MonoBehaviour
    {
        [SerializeField] private PixelFont font;
        [SerializeField] private Color nameColor = new Color32(110, 186, 246, 255);
        [SerializeField] private Color textColor = new Color32(240, 236, 220, 255);
        [SerializeField] private Color systemColor = new Color32(247, 192, 45, 255);
        [SerializeField] private Color scrollColor = new Color32(60, 180, 60, 255);
        [Tooltip("Canal Général : nom et texte d'une autre couleur")]
        [SerializeField] private Color generalNameColor = new Color32(255, 150, 40, 255);
        [SerializeField] private Color generalTextColor = new Color32(255, 205, 150, 255);
        [Tooltip("Canal Privé : nom de l'ami (barre de saisie et chat) et texte")]
        [SerializeField] private Color privateNameColor = new Color32(120, 200, 255, 255);
        [SerializeField] private Color privateTextColor = new Color32(200, 230, 255, 255);
        [Tooltip("Liste des canaux : libellés blancs, celui du canal choisi en vert")]
        [SerializeField] private Color channelColor = Color.white;
        [SerializeField] private Color selectedChannelColor = new Color32(90, 220, 90, 255);
        [Header("Bulle des messages sur la carte")]
        [SerializeField] private Sprite bubbleSprite;
        [SerializeField] private Color bubbleTextColor = new Color32(240, 236, 220, 255);
        [SerializeField] private int bubbleMaxTextWidth = 150;
        [Tooltip("Lignes au plus dans la bulle (0 = sans limite)")]
        [SerializeField] private int bubbleMaxLines = 0;
        [Tooltip("Durée d'affichage : base + par lettre (s), puis effacement")]
        [SerializeField] private float bubbleDuration = 4f;
        [SerializeField] private float bubblePerLetter = 0.1f;
        [SerializeField] private float bubbleFadeDuration = 0.3f;
        [SerializeField] private int bubbleGapBelowFeet = 2;
        [SerializeField] private int width = 220;
        [SerializeField] private int lineCount = 10;
        [SerializeField] private int lineHeight = 11;
        [SerializeField] private int padding = 4;
        [SerializeField] private int inputHeight = 16;
        [Tooltip("Opacité du fond en bas du cadre (0 en haut)")]
        [SerializeField, Range(0f, 1f)] private float backgroundAlpha = 0.6f;
        [Tooltip("Chat fermé : un nouveau message reste visible (s), puis s'efface (s)")]
        [SerializeField] private float visibleDuration = 6f;
        [SerializeField] private float fadeDuration = 1f;
        [SerializeField] private float cursorBlink = 0.5f;
        [Tooltip("Retour arrière tenu : délai avant d'effacer en continu, puis temps entre deux lettres (s)")]
        [SerializeField] private float backspaceRepeatDelay = 0.4f;
        [SerializeField] private float backspaceRepeatInterval = 0.04f;

        private struct Line
        {
            public List<(string text, Color color)> runs;
            public ChatLog.Message message;
        }

        private RectTransform messagesRect, inputRect;
        private UIImage background, scrollThumb, scrollHit, cursor;
        // Choix du canal : bouton à gauche de la barre + liste au-dessus
        private const int SelectorWidth = 44;
        private const int InputX = SelectorWidth + 2;
        private const int ListRowHeight = 13;
        private static readonly ChatLog.Channel[] Channels = { ChatLog.Channel.Map, ChatLog.Channel.General, ChatLog.Channel.Private, ChatLog.Channel.Group };
        private static string privateTarget;   // ami du canal Privé (bouton MESSAGE de l'onglet SOCIAL)
        private static ChatPanel current;
        private readonly List<RectTransform> inputLines = new List<RectTransform>();
        private static ChatLog.Channel channel = ChatLog.Channel.Map;   // gardé d'une scène à l'autre
        private PixelText selectorText;
        private readonly PixelText[] channelLabels = new PixelText[4];
        private GameObject channelList;
        private RectTransform bubbleContainer;
        private float nextBackspace;
        private int dragStartScroll;
        private PixelText inputText;
        private readonly List<GameObject> lineObjects = new List<GameObject>();
        private readonly List<CanvasGroup> lineGroups = new List<CanvasGroup>();
        private readonly List<ChatLog.Message> lineMessages = new List<ChatLog.Message>();
        private readonly List<Line> allLines = new List<Line>();

        private InputSystem_Actions controls;
        private bool isOpen;
        private int openFrame = -1;
        private int scroll;            // lignes remontées depuis le bas (chat ouvert)
        private bool dirty = true;
        private readonly StringBuilder typed = new StringBuilder();
        private PlayerController player;

        private int TextWidth => width - padding * 2 - 4;
        private int InputWidth => width - InputX;
        // Curseur à la hauteur des majuscules (lignes 1 à 8 de la police, texte 3 px sous le haut de la barre)
        private int CursorBottom => inputHeight - 3 - 9;   // place de la barre de défilement à droite

        private void Awake()
        {
            var rect = (RectTransform)transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
            int messagesHeight = padding * 2 + lineCount * lineHeight;
            rect.sizeDelta = new Vector2(width, messagesHeight + 2 + inputHeight);

            messagesRect = CreateRect(transform, "Messages", 0, inputHeight + 2, width, messagesHeight);
            background = messagesRect.gameObject.AddComponent<UIImage>();
            background.sprite = GradientSprite(messagesHeight);
            background.raycastTarget = false;
            for (int i = 0; i < lineCount; i++)
            {
                var line = CreateRect(messagesRect, $"Line{i}", padding, 0, TextWidth, lineHeight);
                lineGroups.Add(line.gameObject.AddComponent<CanvasGroup>());
                lineObjects.Add(line.gameObject);
                lineMessages.Add(null);
            }
            // Poignée : zone transparente de 8 px de large (facile à attraper à la souris), trait visible de 2 px dedans
            var hitRect = CreateRect(messagesRect, "ScrollHit", width - 7, 0, 8, 10);
            scrollHit = hitRect.gameObject.AddComponent<UIImage>();
            scrollHit.sprite = PlainSprite();
            scrollHit.color = new Color(0f, 0f, 0f, 0f);
            var drag = hitRect.gameObject.AddComponent<InventoryScrollThumb>();
            drag.DragStarted += () => dragStartScroll = scroll;
            drag.Dragged += OnThumbDragged;
            var thumbRect = CreateRect(hitRect, "ScrollThumb", 3, 0, 2, 10);
            thumbRect.anchorMax = new Vector2(0f, 1f);
            thumbRect.offsetMin = new Vector2(3f, 0f);
            thumbRect.offsetMax = new Vector2(5f, 0f);
            scrollThumb = thumbRect.gameObject.AddComponent<UIImage>();
            scrollThumb.sprite = PlainSprite();
            scrollThumb.color = scrollColor;
            scrollThumb.raycastTarget = false;
            // Clics de la souris sur le chat (canvas imbriqué, comme la barre de raccourcis)
            gameObject.AddComponent<Canvas>();
            gameObject.AddComponent<UnityEngine.UI.GraphicRaycaster>();

            inputRect = CreateRect(transform, "Input", InputX, 0, InputWidth, inputHeight);
            var inputBack = inputRect.gameObject.AddComponent<UIImage>();
            inputBack.sprite = InputSprite();
            inputBack.type = UIImage.Type.Sliced;
            // Barre toujours visible : un clic dessus ouvre le chat
            inputBack.raycastTarget = true;
            inputRect.gameObject.AddComponent<MenuButton>().Clicked += () =>
            {
                if (!isOpen && !TextEntry.BlocksKeys) SetOpen(true);
            };
            var textRect = CreateRect(inputRect, "Text", 4, 3, InputWidth - 8, 11);
            textRect.anchorMin = textRect.anchorMax = textRect.pivot = new Vector2(0f, 1f);
            textRect.anchoredPosition = new Vector2(4, -3);
            inputText = textRect.gameObject.AddComponent<PixelText>();
            inputText.Configure(font, PixelText.Align.Left);
            var cursorRect = CreateRect(inputRect, "Cursor", 4, CursorBottom, 1, 8);
            cursor = cursorRect.gameObject.AddComponent<UIImage>();
            cursor.sprite = PlainSprite();
            cursor.color = textColor;
            cursor.raycastTarget = false;

            current = this;
            BuildChannelSelector();
            controls = new InputSystem_Actions();
            SetOpen(false);
        }

        private void OnEnable()
        {
            controls.Player.Chat.Enable();
            ChatLog.Changed += MarkDirty;
            dirty = true;
        }

        private void OnDisable()
        {
            controls.Player.Chat.Disable();
            ChatLog.Changed -= MarkDirty;
            if (isOpen) SetOpen(false);
        }

        private void OnDestroy()
        {
            if (Keyboard.current != null) Keyboard.current.onTextInput -= OnTextInput;
            controls?.Dispose();
        }

        private void Start() => PlayerMenu.EnsureEventSystem();   // clic sur la barre sans avoir ouvert le menu

        private void MarkDirty() => dirty = true;

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (!isOpen)
            {
                if (controls.Player.Chat.WasPressedThisFrame() && !TextEntry.BlocksKeys) SetOpen(true);
            }
            else if (keyboard != null && Time.frameCount != openFrame)
            {
                if (keyboard.escapeKey.wasPressedThisFrame || ClickedOutside()) SetOpen(false);
                else if (keyboard.tabKey.wasPressedThisFrame) SetChannel(NextChannel(channel));
                else if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame) Send();
                else if (keyboard.backspaceKey.isPressed)
                {
                    // Un appui efface une lettre ; tenu, il efface en continu après un court délai
                    bool erase = keyboard.backspaceKey.wasPressedThisFrame;
                    if (erase) nextBackspace = Time.unscaledTime + backspaceRepeatDelay;
                    else if (Time.unscaledTime >= nextBackspace)
                    {
                        erase = true;
                        nextBackspace = Time.unscaledTime + backspaceRepeatInterval;
                    }
                    if (erase && typed.Length > 0)
                    {
                        typed.Length--;
                        RefreshInput();
                    }
                }
            }

            if (isOpen && Mouse.current != null)
            {
                float wheel = Mouse.current.scroll.ReadValue().y;
                if (wheel != 0f)
                {
                    int max = Mathf.Max(0, allLines.Count - lineCount);
                    scroll = Mathf.Clamp(scroll + (wheel > 0f ? 1 : -1), 0, max);
                    dirty = true;
                }
            }

            if (dirty) Rebuild();
            UpdateFade();
            if (isOpen) cursor.enabled = Mathf.Repeat(Time.unscaledTime, cursorBlink * 2f) < cursorBlink;
        }

        // Poignée glissée de dy pixels vers le bas depuis le début du glissé : vers le bas = messages plus récents
        private void OnThumbDragged(float dy)
        {
            int max = Mathf.Max(0, allLines.Count - lineCount);
            if (max == 0) return;
            float area = lineCount * lineHeight;
            float thumb = ((RectTransform)scrollHit.transform).sizeDelta.y;
            float travel = Mathf.Max(1f, area - thumb);
            int target = Mathf.Clamp(Mathf.RoundToInt(dragStartScroll - dy * max / travel), 0, max);
            if (target == scroll) return;
            scroll = target;
            dirty = true;
        }

        // Clic gauche ailleurs que sur le chat (cadre, barre, bouton et liste des canaux) : ferme la saisie comme Échap
        private bool ClickedOutside()
        {
            var mouse = Mouse.current;
            if (mouse == null || !mouse.leftButton.wasPressedThisFrame) return false;
            Vector2 point = mouse.position.ReadValue();
            if (RectTransformUtility.RectangleContainsScreenPoint((RectTransform)transform, point, null)) return false;
            if (channelList != null && channelList.activeSelf &&
                RectTransformUtility.RectangleContainsScreenPoint((RectTransform)channelList.transform, point, null)) return false;
            return true;
        }

        private void SetOpen(bool open)
        {
            if (isOpen == open && open) return;
            bool wasOpen = isOpen;
            isOpen = open;
            background.enabled = open;
            cursor.enabled = open;
            scroll = 0;
            typed.Clear();
            RefreshInput();
            var keyboard = Keyboard.current;
            if (open)
            {
                PlayerMenu.EnsureEventSystem();
                openFrame = Time.frameCount;
                TextEntry.Begin();
                if (keyboard != null) keyboard.onTextInput += OnTextInput;
            }
            else
            {
                if (wasOpen) TextEntry.End();
                if (keyboard != null) keyboard.onTextInput -= OnTextInput;
            }
            dirty = true;
        }

        private void OnTextInput(char ch)
        {
            if (!isOpen || char.IsControl(ch) || typed.Length >= ChatLog.MaxLength) return;
            typed.Append(ch);
            RefreshInput();
        }

        private void Send()
        {
            string text = typed.ToString().Trim();
            if (text.Length > 0)
            {
                if (channel == ChatLog.Channel.Private)
                {
                    if (string.IsNullOrEmpty(privateTarget)) ChatLog.AddSystem("Choisis un ami dans SOCIAL (bouton MESSAGE).");
                    else ChatLog.AddPlayer(PlayerName(), text, channel, privateTarget);
                }
                else ChatLog.AddPlayer(PlayerName(), text, channel);
                if (channel == ChatLog.Channel.Map) ShowBubble(text);
            }
            SetOpen(false);
        }

        // Bouton du canal (à gauche de la barre) : un clic ouvre la liste au-dessus ; Groupe grisé (plus tard)
        private void BuildChannelSelector()
        {
            var selector = CreateRect(transform, "Channel", 0, 0, SelectorWidth, inputHeight);
            var back = selector.gameObject.AddComponent<UIImage>();
            back.sprite = InputSprite();
            back.type = UIImage.Type.Sliced;
            selector.gameObject.AddComponent<MenuButton>().Clicked += () => channelList.SetActive(!channelList.activeSelf);
            selectorText = CreateLabel(selector, inputHeight);

            var list = CreateRect(transform, "ChannelList", 0, inputHeight + 1, SelectorWidth, ListRowHeight * Channels.Length);
            channelList = list.gameObject;
            for (int i = 0; i < Channels.Length; i++)
            {
                var c = Channels[i];
                var row = CreateRect(list, $"Row{i}", 0, (Channels.Length - 1 - i) * ListRowHeight, SelectorWidth, ListRowHeight);
                var rowBack = row.gameObject.AddComponent<UIImage>();
                rowBack.sprite = InputSprite();
                rowBack.type = UIImage.Type.Sliced;
                var button = row.gameObject.AddComponent<MenuButton>();
                bool available = c != ChatLog.Channel.Group;
                button.Interactable = available;
                button.Clicked += () =>
                {
                    SetChannel(c);
                    channelList.SetActive(false);
                    if (!isOpen && !TextEntry.BlocksKeys) SetOpen(true);
                };
                channelLabels[i] = CreateLabel(row, ListRowHeight);
            }
            channelList.SetActive(false);
            SetChannel(channel);
        }

        private PixelText CreateLabel(RectTransform parent, int height)
        {
            var r = CreateRect(parent, "Label", 0, 0, SelectorWidth, 11);
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 1f);
            r.anchoredPosition = new Vector2(0, -Mathf.Floor((height - 9) / 2f));
            var text = r.gameObject.AddComponent<PixelText>();
            text.Configure(font, PixelText.Align.Center);
            return text;
        }

        private void SetChannel(ChatLog.Channel c)
        {
            channel = c;
            if (selectorText != null) selectorText.SetText(ChannelName(c), channelColor);
            if (inputText != null) RefreshInput();
            for (int i = 0; i < Channels.Length; i++)
                if (channelLabels[i] != null)
                    channelLabels[i].SetText(ChannelName(Channels[i]), Channels[i] == c ? selectedChannelColor : channelColor);
        }

        // Carte → Général → Privé (si un ami est choisi) → Carte ; Groupe sauté (pas encore)
        private static ChatLog.Channel NextChannel(ChatLog.Channel c)
        {
            if (c == ChatLog.Channel.Map) return ChatLog.Channel.General;
            if (c == ChatLog.Channel.General && !string.IsNullOrEmpty(privateTarget)) return ChatLog.Channel.Private;
            return ChatLog.Channel.Map;
        }

        // Bouton MESSAGE de l'onglet SOCIAL : canal Privé vers cet ami, saisie ouverte
        public static void StartPrivate(string friendName)
        {
            privateTarget = friendName;
            if (current == null) return;
            current.SetChannel(ChatLog.Channel.Private);
            current.channelList.SetActive(false);
            if (!current.isOpen) current.SetOpen(true);
            else current.RefreshInput();
        }

        private static string ChannelName(ChatLog.Channel c) =>
            c == ChatLog.Channel.Map ? "Carte" : c == ChatLog.Channel.General ? "Général" : c == ChatLog.Channel.Private ? "Privé" : "Groupe";

        // Bulle sous le perso du joueur ; conteneur plein écran, tout derrière le HUD
        private void ShowBubble(string text)
        {
            PlayerName();
            if (player == null) return;
            if (bubbleContainer == null)
            {
                var go = new GameObject("SpeechBubbles", typeof(RectTransform));
                bubbleContainer = (RectTransform)go.transform;
                bubbleContainer.SetParent(transform.parent, false);
                bubbleContainer.SetAsFirstSibling();
                bubbleContainer.anchorMin = Vector2.zero;
                bubbleContainer.anchorMax = Vector2.one;
                bubbleContainer.pivot = Vector2.zero;
                bubbleContainer.offsetMin = bubbleContainer.offsetMax = Vector2.zero;
            }
            SpeechBubble.Show(bubbleContainer, player.transform, text, new SpeechBubble.Settings
            {
                frame = bubbleSprite, font = font, textColor = bubbleTextColor, maxTextWidth = bubbleMaxTextWidth,
                maxLines = bubbleMaxLines, duration = bubbleDuration, perLetter = bubblePerLetter,
                fadeDuration = bubbleFadeDuration, gapBelowFeet = bubbleGapBelowFeet,
            });
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            channel = ChatLog.Channel.Map;
            privateTarget = null;
            current = null;
        }

        private string PlayerName()
        {
            if (player == null)
            {
                var tagged = GameObject.FindWithTag("Player");
                if (tagged != null) player = tagged.GetComponent<PlayerController>();
            }
            var data = player != null ? player.character : null;
            if (data == null) return "JOUEUR";
            return string.IsNullOrEmpty(data.displayName) ? data.name : data.displayName;
        }

        // Texte tapé : seule la fin tient dans la barre ; curseur juste après
        // Texte tapé coupé en lignes à la largeur de la barre, qui grandit vers le haut (cadre et liste remontent) ;
        // curseur au bout de la dernière ligne
        // Canal Privé : « AMI : » en bleu au début de la barre, puis le texte tapé
        private string InputPrefix => channel == ChatLog.Channel.Private ? (string.IsNullOrEmpty(privateTarget) ? "?" : privateTarget) + " :" : "";

        // Texte tapé coupé en lignes à la largeur de la barre, qui grandit vers le haut (cadre et liste remontent) ;
        // curseur au bout de la dernière ligne
        private void RefreshInput()
        {
            if (inputText == null) return;
            inputText.SetText("", textColor);
            string prefix = InputPrefix;
            string full = prefix.Length > 0 ? prefix + " " + typed : typed.ToString();
            var lines = PixelText.WrapCut(full, font, InputWidth - 8 - 2);
            int lineStep = font != null ? font.LineHeight : 11;
            while (inputLines.Count < lines.Count)
            {
                var r = CreateRect(inputRect, $"Line{inputLines.Count}", 0, 0, InputWidth - 8, lineStep);
                r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 1f);
                inputLines.Add(r);
            }
            for (int i = 0; i < inputLines.Count; i++)
            {
                bool used = i < lines.Count;
                inputLines[i].gameObject.SetActive(used);
                if (!used) continue;
                inputLines[i].anchoredPosition = new Vector2(4, -3 - i * lineStep);
                var runs = new List<(string text, Color color)>();
                if (i == 0 && prefix.Length > 0)
                {
                    runs.Add((prefix, privateNameColor));
                    if (lines[0].Length > prefix.Length) runs.Add((lines[0].Substring(prefix.Length), textColor));
                }
                else runs.Add((lines[i], textColor));
                DrawRuns(inputLines[i], runs);
            }
            int barHeight = inputHeight + (lines.Count - 1) * lineStep;
            inputRect.sizeDelta = new Vector2(InputWidth, barHeight);
            messagesRect.anchoredPosition = new Vector2(0, barHeight + 2);
            ((RectTransform)transform).sizeDelta = new Vector2(width, messagesRect.sizeDelta.y + 2 + barHeight);
            ((RectTransform)cursor.transform).anchoredPosition = new Vector2(4 + TextPixels(lines[lines.Count - 1]) + 1, CursorBottom);
        }

        private int TextPixels(string text)
        {
            if (font == null) return text.Length * 4;
            int w = 0;
            foreach (char ch in text) w += font.AdvanceOf(ch);
            return w;
        }

        // Lignes de tous les messages (coupées à la largeur), puis les lineCount affichées, calées en bas
        private void Rebuild()
        {
            dirty = false;
            allLines.Clear();
            foreach (var message in ChatLog.Messages) AddLines(message);

            int max = Mathf.Max(0, allLines.Count - lineCount);
            scroll = Mathf.Clamp(scroll, 0, isOpen ? max : 0);
            int end = allLines.Count - scroll;
            int first = Mathf.Max(0, end - lineCount);
            int shown = end - first;
            for (int i = 0; i < lineCount; i++)
            {
                int index = first + i;
                var go = lineObjects[i];
                bool visible = i < shown;
                go.SetActive(visible);
                lineMessages[i] = visible ? allLines[index].message : null;
                if (!visible) continue;
                // Calées en bas : la dernière ligne juste au-dessus du bas du cadre
                int y = padding + (shown - 1 - i) * lineHeight;
                ((RectTransform)go.transform).anchoredPosition = new Vector2(padding, y);
                DrawRuns(go.transform, allLines[index].runs);
            }

            bool scrollable = isOpen && allLines.Count > lineCount;
            scrollHit.gameObject.SetActive(scrollable);
            if (scrollable)
            {
                float area = lineCount * lineHeight;
                int thumb = Mathf.Max(6, Mathf.RoundToInt(area * lineCount / allLines.Count));
                int y = Mathf.RoundToInt((area - thumb) * scroll / max);
                var r = (RectTransform)scrollHit.transform;
                r.sizeDelta = new Vector2(8, thumb);
                r.anchoredPosition = new Vector2(width - 7, padding + y);
            }
        }

        private void AddLines(ChatLog.Message message)
        {
            var chars = new List<(char ch, Color color)>();
            bool general = message.channel == ChatLog.Channel.General;
            bool whisper = message.channel == ChatLog.Channel.Private;
            if (whisper)
                foreach (char ch in "À " + message.recipient + " :") chars.Add((ch, privateNameColor));
            else if (!message.IsSystem)
                foreach (char ch in (general ? "[G] " : "") + message.author.ToUpperInvariant() + " :")
                    chars.Add((ch, general ? generalNameColor : nameColor));
            Color body = message.IsSystem ? systemColor : general ? generalTextColor : whisper ? privateTextColor : textColor;
            if (chars.Count > 0) chars.Add((' ', body));
            foreach (char ch in message.text) chars.Add((ch, body));

            // Coupe aux espaces selon la largeur en pixels ; un mot trop long est coupé au caractère
            var line = new List<(char ch, Color color)>();
            int lineWidth = 0, lastSpace = -1;
            foreach (var c in chars)
            {
                int advance = font != null ? font.AdvanceOf(c.ch) : 4;
                if (lineWidth + advance > TextWidth && line.Count > 0)
                {
                    List<(char, Color)> rest;
                    if (c.ch != ' ' && lastSpace > 0)
                    {
                        rest = line.GetRange(lastSpace + 1, line.Count - lastSpace - 1);
                        line.RemoveRange(lastSpace, line.Count - lastSpace);
                    }
                    else rest = new List<(char, Color)>();
                    Push(line, message);
                    line = new List<(char ch, Color color)>(rest);
                    lineWidth = 0;
                    foreach (var r in line) lineWidth += font != null ? font.AdvanceOf(r.ch) : 4;
                    lastSpace = -1;
                    if (c.ch == ' ') continue;
                }
                if (c.ch == ' ') lastSpace = line.Count;
                line.Add(c);
                lineWidth += advance;
            }
            if (line.Count > 0) Push(line, message);
        }

        private void Push(List<(char ch, Color color)> chars, ChatLog.Message message)
        {
            var runs = new List<(string, Color)>();
            var current = new StringBuilder();
            Color color = chars[0].color;
            foreach (var c in chars)
            {
                if (c.color != color)
                {
                    runs.Add((current.ToString(), color));
                    current.Clear();
                    color = c.color;
                }
                current.Append(c.ch);
            }
            runs.Add((current.ToString(), color));
            allLines.Add(new Line { runs = runs, message = message });
        }

        // Une PixelText par morceau de couleur (réutilisées)
        private void DrawRuns(Transform line, List<(string text, Color color)> runs)
        {
            int x = 0;
            for (int i = 0; i < Mathf.Max(runs.Count, line.childCount); i++)
            {
                PixelText text;
                if (i < line.childCount) text = line.GetChild(i).GetComponent<PixelText>();
                else
                {
                    var r = CreateRect(line, $"Run{i}", 0, 0, TextWidth, lineHeight);
                    r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 1f);
                    text = r.gameObject.AddComponent<PixelText>();
                    text.Configure(font, PixelText.Align.Left);
                }
                bool used = i < runs.Count;
                text.gameObject.SetActive(used);
                if (!used) continue;
                ((RectTransform)text.transform).anchoredPosition = new Vector2(x, 0);
                text.SetText(runs[i].text, runs[i].color);
                x += TextPixels(runs[i].text);
            }
        }

        // Chat fermé : lignes des messages récents seulement, qui s'effacent ; ouvert : tout opaque
        private void UpdateFade()
        {
            for (int i = 0; i < lineCount; i++)
            {
                var message = lineMessages[i];
                if (message == null) continue;
                float alpha = 1f;
                if (!isOpen)
                {
                    float age = Time.unscaledTime - message.time;
                    alpha = age <= visibleDuration ? 1f : 1f - (age - visibleDuration) / Mathf.Max(0.01f, fadeDuration);
                }
                lineGroups[i].alpha = Mathf.Clamp01(alpha);
            }
        }

        // Fond du cadre : transparent en haut, backgroundAlpha en bas
        private Sprite GradientSprite(int height)
        {
            var texture = new Texture2D(1, height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < height; y++)
            {
                float t = 1f - y / (float)(height - 1);   // y = 0 en bas de la texture
                texture.SetPixel(0, y, new Color(6 / 255f, 10 / 255f, 20 / 255f, backgroundAlpha * Mathf.Pow(t, 0.8f)));
            }
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, 1, height), new Vector2(0f, 0f), 32f);
        }

        // Barre de saisie : fond sombre, bord gris-bleu d'1 px (9-slice)
        private static Sprite InputSprite()
        {
            var texture = new Texture2D(3, 3, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var edge = new Color32(90, 110, 140, 220);
            var fill = new Color32(4, 8, 16, 200);
            for (int y = 0; y < 3; y++)
                for (int x = 0; x < 3; x++)
                    texture.SetPixel(x, y, x == 1 && y == 1 ? fill : edge);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, 3, 3), Vector2.zero, 32f, 0, SpriteMeshType.FullRect, new Vector4(1, 1, 1, 1));
        }

        private static Sprite plain;
        private static Sprite PlainSprite()
        {
            if (plain != null) return plain;
            var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            texture.SetPixel(0, 0, Color.white);
            texture.Apply();
            plain = Sprite.Create(texture, new Rect(0, 0, 1, 1), Vector2.zero, 32f);
            return plain;
        }

        // Rectangle ancré en bas à gauche de son parent, au pixel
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

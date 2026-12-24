using System;
using System.Collections.Generic;
using DBZ.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UIImage = UnityEngine.UI.Image;

namespace DBZ.UI
{
    // Menu de sélection des persos : F2 ouvre / ferme (rien pendant une fusion), Échap ferme.
    // Têtes à gauche (clic = aperçu), bouton JOUER (on devient ce perso, forme normale), zone verte de démo à droite,
    // nom + ligne de la compétence / forme choisie, bande du bas : passif, A, E, R et les formes (pour information).
    // Le jeu continue derrière ; les touches de Goku sont coupées tant que la fenêtre est ouverte (PlayerController).
    // Les éléments sont créés par code au lancement, aux places de l'image fixe menu_selection (pixels du dessin).
    public class CharacterSelect : MonoBehaviour
    {
        [Serializable]
        public class Entry
        {
            public CharacterData character;
            [Tooltip("Démo des compétences dans la zone verte (sinon : aperçu qui marche + description seulement)")]
            public bool hasDemo;
            [Tooltip("Images enregistrées (Sprites/UI/Menu/Demos, 143×71) : marche de face au repos, puis A, E, R ; vides = rien")]
            public Sprite[] walkFrames = new Sprite[0];
            public Sprite[] kiBlastFrames = new Sprite[0];
            public Sprite[] beamFrames = new Sprite[0];
            public Sprite[] chargedFrames = new Sprite[0];
        }

        [Tooltip("Persos proposés, dans l'ordre d'affichage")]
        [SerializeField] private Entry[] entries = new Entry[0];
        [Tooltip("Objet affiché quand la fenêtre est ouverte")]
        [SerializeField] private GameObject panel;
        [Tooltip("Fenêtre (image menu_selection) : parent des éléments créés")]
        [SerializeField] private RectTransform window;
        [Tooltip("Info-bulle des compétences (avec les vraies valeurs) au survol d'une case")]
        [SerializeField] private SkillTooltip tooltip;
        [Header("Démos enregistrées (zone verte)")]
        [Tooltip("Rythme des images enregistrées")]
        [Min(1f)] [SerializeField] private float demoFramesPerSecond = 20f;
        [Tooltip("Coin haut-gauche de la zone (pixels du dessin) et agrandissement des images")]
        [SerializeField] private Vector2Int demoViewPosition = new Vector2Int(98, 32);
        [Min(1)] [SerializeField] private int demoScale = 2;
        [SerializeField] private PixelFont font;

        [Header("Images")]
        [SerializeField] private Sprite headCase;
        [SerializeField] private Sprite headCaseChosen;
        [SerializeField] private Sprite formCase;
        [SerializeField] private Sprite skillChosenFrame;
        [SerializeField] private Sprite playSprite;
        [SerializeField] private Sprite playHoverSprite;
        [SerializeField] private Sprite playOffSprite;

        [Header("Couleurs")]
        [SerializeField] private Color titleColor = new Color32(253, 241, 124, 255);
        [SerializeField] private Color textColor = new Color32(251, 242, 206, 255);
        [SerializeField] private Color keyColor = new Color32(236, 204, 120, 255);

        [Header("Places (pixels depuis le coin haut-gauche de la fenêtre)")]
        [SerializeField] private Vector2Int headOrigin = new Vector2Int(15, 30);
        [SerializeField] private Vector2Int headStep = new Vector2Int(26, 26);
        [Min(1)] [SerializeField] private int headColumns = 3;
        [Tooltip("Haut de la tête dans sa case")]
        [SerializeField] private int headTop = 3;
        [SerializeField] private Vector2Int playButton = new Vector2Int(25, 166);
        [Tooltip("Milieu des deux lignes de texte sous la zone verte (x), hauteur du nom et de la description")]
        [SerializeField] private int textCenterX = 241;
        [SerializeField] private int nameY = 181;
        [SerializeField] private int descriptionY = 191;
        [SerializeField] private int textWidth = 286;
        [SerializeField] private Vector2Int skillOrigin = new Vector2Int(20, 218);
        [SerializeField] private int skillStep = 27;
        [SerializeField] private int skillSize = 20;
        [SerializeField] private int skillKeyY = 242;
        [SerializeField] private Vector2Int formOrigin = new Vector2Int(150, 216);
        [SerializeField] private int formStep = 59;
        [SerializeField] private int formSize = 36;
        [Tooltip("Flèche « > » entre deux formes : décalage depuis le coin de la case")]
        [SerializeField] private Vector2Int formArrow = new Vector2Int(44, 15);
        [SerializeField] private int formLabelY = 256;

        // Fenêtre ouverte : PlayerController coupe alors les touches de Goku
        public static bool IsOpen { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => IsOpen = false;   // Disable Domain Reload

        private static readonly SkillSlot[] Skills = { SkillSlot.Passive, SkillSlot.KiBlast, SkillSlot.Beam, SkillSlot.Charged };
        private static readonly string[] SkillKeys = { "", "A", "E", "R" };
        private static readonly string[] SlotKeys = { "passif", "kiblast", "rayon", "charge" };

        private InputSystem_Actions controls;
        private PlayerController player;
        private int selected;
        private int selectedSkill = -1;
        private int selectedForm;
        private string selectedFormLabel = "";

        private readonly List<UIImage> headCases = new List<UIImage>();
        private readonly UIImage[] skillIcons = new UIImage[4];
        private readonly RectTransform[] skillBoxes = new RectTransform[4];
        private UIImage skillFrame;
        private readonly List<GameObject> formObjects = new List<GameObject>();
        private PixelText nameText;
        private PixelText descriptionText;
        private MenuButton play;
        private UIImage demoView;
        private float demoTime;

        public CharacterData Selected => entries.Length > 0 ? entries[selected].character : null;
        public bool SelectedHasDemo => entries.Length > 0 && entries[selected].hasDemo;

        private void Awake()
        {
            controls = new InputSystem_Actions();
            Build();
            if (panel != null) panel.SetActive(false);
        }

        private void OnEnable() => controls.Player.CloseMenu.Enable();
        private void OnDisable()
        {
            controls.Player.CloseMenu.Disable();
            IsOpen = false;
        }
        private void OnDestroy() => controls?.Dispose();

        private void Update()
        {
            if (TextEntry.BlocksKeys) return;
            // F2 : touche hors des contrôles du jeu (pas encore de remappage)
            if (Keyboard.current != null && Keyboard.current.f2Key.wasPressedThisFrame)
            {
                if (IsOpen) SetOpen(false);
                else if (FindPlayer() != null && !player.IsFused) SetOpen(true);
            }
            else if (IsOpen && controls.Player.CloseMenu.WasPressedThisFrame()) SetOpen(false);

            if (IsOpen && play != null)
                play.Interactable = player != null && player.CanChangeCharacter && Selected != player.character;
            if (IsOpen) PlayDemo();
        }

        // Démo en boucle : compétence choisie (persos cochés « démo »), sinon la marche de face
        private void PlayDemo()
        {
            if (demoView == null) return;
            var frames = CurrentDemoFrames();
            demoView.enabled = frames != null && frames.Length > 0;
            if (!demoView.enabled) return;
            demoTime += Time.unscaledDeltaTime;
            int frame = (int)(demoTime * demoFramesPerSecond) % frames.Length;
            if (demoView.sprite != frames[frame])
            {
                demoView.sprite = frames[frame];
                demoView.rectTransform.sizeDelta = frames[frame].rect.size * demoScale;
            }
        }

        private Sprite[] CurrentDemoFrames()
        {
            if (entries.Length == 0) return null;
            var e = entries[selected];
            if (e.hasDemo && selectedSkill >= 0)
            {
                var skill = Skills[selectedSkill];
                var clip = skill == SkillSlot.KiBlast ? e.kiBlastFrames : skill == SkillSlot.Beam ? e.beamFrames : skill == SkillSlot.Charged ? e.chargedFrames : null;
                if (clip != null && clip.Length > 0) return clip;
            }
            return e.walkFrames;
        }

        public void SetOpen(bool open)
        {
            if (panel == null) return;
            if (open)
            {
                PlayerMenu.EnsureEventSystem();
                FindPlayer();
                int current = player != null ? Array.FindIndex(entries, e => e.character == player.character) : -1;
                Select(current >= 0 ? current : 0);
            }
            else
            {
                if (tooltip != null) tooltip.Hide();
            }
            panel.SetActive(open);
            IsOpen = open;
        }

        private PlayerController FindPlayer()
        {
            if (player == null)
            {
                var tagged = GameObject.FindWithTag("Player");
                if (tagged != null) player = tagged.GetComponent<PlayerController>();
            }
            return player;
        }

        // Création des éléments (une fois) ; leur contenu change avec le perso choisi (Select)
        private void Build()
        {
            if (window == null) return;
            // Zone de la démo d'abord : sous les textes et les cases
            demoView = NewImage("DemoView", null, demoViewPosition);
            demoView.raycastTarget = false;
            demoView.preserveAspect = false;
            for (int i = 0; i < entries.Length; i++)
            {
                int index = i;   // copie pour la fermeture
                var pos = headOrigin + new Vector2Int((i % headColumns) * headStep.x, (i / headColumns) * headStep.y);
                var box = NewImage("Head" + i, headCase, pos);
                headCases.Add(box);
                AddButton(box.gameObject).Clicked += () => Select(index);
                var head = entries[i].character != null ? entries[i].character.selectionHead : null;
                if (head != null)
                {
                    var h = NewImage("Face", head, Vector2Int.zero, box.rectTransform);
                    h.rectTransform.anchoredPosition = new Vector2(Mathf.Floor((headCase.rect.width - head.rect.width) / 2f), -headTop);
                    h.raycastTarget = false;
                }
            }

            var playImage = NewImage("Play", playSprite, playButton);
            play = AddButton(playImage.gameObject);
            play.Setup(playSprite, playOffSprite, playHoverSprite);
            play.Clicked += OnPlay;

            for (int i = 0; i < Skills.Length; i++)
            {
                int index = i;
                var pos = skillOrigin + new Vector2Int(i * skillStep, 0);
                var box = NewRect("Skill" + i, pos, new Vector2(skillSize, skillSize));
                var hit = box.gameObject.AddComponent<UIImage>();
                hit.color = Color.clear;   // zone cliquable transparente (la case est dessinée dans l'image fixe)
                skillBoxes[i] = box;
                var button = box.gameObject.AddComponent<MenuButton>();
                button.Clicked += () => SelectSkill(index);
                button.HoverChanged += hovered => OnSkillHover(index, hovered);
                skillIcons[i] = NewImage("Icon", null, Vector2Int.zero, box);
                skillIcons[i].raycastTarget = false;
                if (SkillKeys[i].Length > 0)
                    NewText("Key" + i, new Vector2Int(pos.x, skillKeyY), skillSize, PixelText.Align.Center).SetText(SkillKeys[i], keyColor);
            }
            skillFrame = NewImage("SkillChosen", skillChosenFrame, skillOrigin);
            skillFrame.raycastTarget = false;

            nameText = NewText("Name", new Vector2Int(textCenterX - textWidth / 2, nameY), textWidth, PixelText.Align.Center);
            descriptionText = NewText("Description", new Vector2Int(textCenterX - textWidth / 2, descriptionY), textWidth, PixelText.Align.Center);
        }

        private void Select(int index)
        {
            if (index < 0 || index >= entries.Length) return;
            selected = index;
            selectedSkill = -1;
            selectedForm = -1;
            for (int i = 0; i < headCases.Count; i++)
                headCases[i].sprite = i == selected ? headCaseChosen : headCase;
            var data = Selected;
            for (int i = 0; i < Skills.Length; i++)
            {
                var icon = data != null ? data.GetSkillIcon(Skills[i]) : null;
                skillIcons[i].enabled = icon != null;
                if (icon != null)
                {
                    skillIcons[i].sprite = icon;
                    skillIcons[i].rectTransform.sizeDelta = icon.rect.size;
                    skillIcons[i].rectTransform.anchoredPosition = new Vector2(Mathf.Floor((skillSize - icon.rect.width) / 2f), -Mathf.Floor((skillSize - icon.rect.height) / 2f));
                }
            }
            BuildForms(data);
            if (tooltip != null) tooltip.Hide();
            demoTime = 0f;
            Refresh();
        }

        // Cases des formes : la forme normale puis chaque palier rempli de la fiche (les paliers sautés n'ont pas de case)
        private void BuildForms(CharacterData data)
        {
            // Cachées tout de suite : Destroy n'agit qu'en fin d'image (sinon les formes du perso d'avant restent visibles)
            foreach (var go in formObjects)
            {
                go.SetActive(false);
                Destroy(go);
            }
            formObjects.Clear();
            if (data == null) return;
            var forms = new List<(Sprite sprite, string label)> { (data.startSprite, "NORMAL") };
            for (int i = 0; i < data.transformedControllers.Length; i++)
            {
                if (data.transformedControllers[i] == null) continue;
                string label = i < data.formLabels.Length ? data.formLabels[i] : "";
                Sprite sprite = i < data.formPreviewSprites.Length ? data.formPreviewSprites[i] : null;
                forms.Add((sprite, label));
            }
            for (int i = 0; i < forms.Count; i++)
            {
                int index = i;
                var pos = formOrigin + new Vector2Int(i * formStep, 0);
                var box = NewImage("Form" + i, formCase, pos);
                formObjects.Add(box.gameObject);
                AddButton(box.gameObject).Clicked += () => SelectForm(index, forms[index].label);
                if (forms[i].sprite != null)
                {
                    var s = NewImage("Sprite", forms[i].sprite, Vector2Int.zero, box.rectTransform);
                    s.rectTransform.anchoredPosition = new Vector2(Mathf.Floor((formSize - forms[i].sprite.rect.width) / 2f), -Mathf.Floor((formSize - forms[i].sprite.rect.height) / 2f));
                    s.raycastTarget = false;
                }
                var label = NewText("Label" + i, new Vector2Int(pos.x - 10, formLabelY), formSize + 20, PixelText.Align.Center);
                label.SetText(forms[i].label, keyColor);
                formObjects.Add(label.gameObject);
                if (i < forms.Count - 1)
                {
                    var arrow = NewText("Arrow" + i, pos + formArrow, 8, PixelText.Align.Left);
                    arrow.SetText(">", keyColor);
                    formObjects.Add(arrow.gameObject);
                }
            }
        }

        // Compétence : petite description + démo en boucle (persos cochés « démo » ; passif sans démo : il ne fait encore rien)
        private void SelectSkill(int index)
        {
            selectedSkill = index;
            selectedForm = -1;
            Refresh();
            demoTime = 0f;   // la démo de la compétence repart du début
        }

        // Forme : pour information seulement (la démo ne change pas)
        private void SelectForm(int index, string label)
        {
            selectedForm = index;
            selectedFormLabel = label;
            selectedSkill = -1;
            Refresh();
        }

        private void Refresh()
        {
            var data = Selected;
            nameText.SetText(data != null ? data.displayName.ToUpperInvariant() : "", titleColor);
            skillFrame.enabled = selectedSkill >= 0;
            if (selectedSkill >= 0)
                skillFrame.rectTransform.anchoredPosition = new Vector2(skillOrigin.x + selectedSkill * skillStep, -skillOrigin.y);
            descriptionText.SetText(LineFor(data), textColor);
        }

        // Ligne sous le nom : compétence choisie (nom + petite description « resume » de competences.yaml)
        // ou forme choisie ; détail chiffré dans l'info-bulle
        private string LineFor(CharacterData data)
        {
            if (data == null) return "";
            if (selectedSkill >= 0)
            {
                var sheet = Skills[selectedSkill] == SkillSlot.Passive ? data.PassiveSource : data;
                string name = SkillTexts.Get(sheet.name, SlotKeys[selectedSkill], "nom");
                if (name.Length == 0) name = SlotKeys[selectedSkill];
                string summary = SkillTexts.Get(sheet.name, SlotKeys[selectedSkill], "resume");
                return (summary.Length > 0 ? $"{name} : {summary}" : name).ToUpperInvariant();
            }
            if (selectedForm == 0) return "NORMAL : FORME DE BASE";
            if (selectedForm > 0) return $"{selectedFormLabel} : TRANSFORMATION {selectedForm}";
            return "CLIQUE SUR UNE COMPETENCE";
        }

        // Info-bulle aux vraies valeurs : seulement pour le perso joué (les valeurs viennent de ses vrais réglages en jeu)
        private void OnSkillHover(int index, bool hovered)
        {
            if (tooltip == null) return;
            if (!hovered)
            {
                tooltip.Hide();
                return;
            }
            var owner = player != null && Selected == player.character ? player : null;
            if (owner != null) tooltip.Show(Skills[index], skillBoxes[index], SkillKeys[index], owner);
        }

        private void OnPlay()
        {
            if (player == null || Selected == null || !player.CanChangeCharacter) return;
            player.RequestCharacter(Selected);
            SetOpen(false);
        }

        // --- création d'éléments au pixel, depuis le coin haut-gauche de la fenêtre ---

        private RectTransform NewRect(string name, Vector2Int pos, Vector2 size, RectTransform parent = null)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var r = (RectTransform)go.transform;
            r.SetParent(parent != null ? parent : window, false);
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 1f);
            r.anchoredPosition = new Vector2(pos.x, -pos.y);
            r.sizeDelta = size;
            return r;
        }

        private UIImage NewImage(string name, Sprite sprite, Vector2Int pos, RectTransform parent = null)
        {
            var r = NewRect(name, pos, sprite != null ? sprite.rect.size : Vector2.zero, parent);
            var image = r.gameObject.AddComponent<UIImage>();
            image.sprite = sprite;
            return image;
        }

        private PixelText NewText(string name, Vector2Int pos, int width, PixelText.Align align)
        {
            var r = NewRect(name, pos, new Vector2(width, font != null ? font.LineHeight : 7));
            var t = r.gameObject.AddComponent<PixelText>();
            t.Configure(font, align);
            return t;
        }

        private static MenuButton AddButton(GameObject go) => go.AddComponent<MenuButton>();
    }
}

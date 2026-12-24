using System.Collections.Generic;
using DBZ.Combat;
using DBZ.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UIImage = UnityEngine.UI.Image;

namespace DBZ.UI
{
    // Contenu de l'onglet STATISTIQUES : répartition des points (PlayerStats) en Force / Ki / Endurance / Vitesse.
    // « + » / « − » préparent la répartition (points ajoutés en vert), Valider l'applique, Annuler la défait,
    // Réinitialiser rend tous les points (à valider aussi ; gratuit). Quitter l'onglet ou fermer le menu = annuler.
    // Barres en tranches de 100 points effectifs (PlayerStats) : la barre repart de zéro à chaque tranche,
    // 25 segments de 4 points, chaque segment se remplit par quart (une rangée de pixels par point, de bas en haut).
    // Clic sur la valeur d'une stat = saisie au clavier de la valeur effective visée (Entrée = en attente comme « + »,
    // Échap ou clic ailleurs = annulé) ; Goku et les touches du menu sont bloqués pendant la saisie (TextEntry).
    // Textes en police font1 de l'util. (2026-12-17) : libellés en gris, chiffres en or (vert = en attente).
    // Objets équipés (2026-12-18) : leurs points s'ajoutent en or au bout de la barre et en « +n » or sous la valeur ;
    // la valeur affichée reste celle des points du joueur, les effets comptent tout.
    // Cadres, icônes, noms, « POINTS A REPARTIR » et fond des barres sont dessinés dans l'image de l'onglet ;
    // tout le reste est créé ici. Positions en pixels depuis le coin haut-gauche de la fenêtre.
    public class StatsPanel : MonoBehaviour
    {
        [SerializeField] private PixelFont font;

        [Header("Lignes (Force, Ki, Endurance, Vitesse)")]
        [Tooltip("Haut de la 1re ligne et pas d'une ligne à la suivante")]
        [SerializeField] private int firstRowTop = 28;
        [SerializeField] private int rowStep = 42;
        [Tooltip("Barres pleines de chaque stat (25 segments de 3×4 px tous les 4 px), même ordre")]
        [SerializeField] private Sprite[] barSprites = new Sprite[PlayerStats.StatCount];
        [Tooltip("Barre verte : points ajoutés pas encore validés")]
        [SerializeField] private Sprite bonusBarSprite;
        [Tooltip("Barre or : points donnés par les objets équipés")]
        [SerializeField] private Sprite itemBarSprite;
        [SerializeField] private Sprite minusSprite;
        [SerializeField] private Sprite minusOffSprite;
        [SerializeField] private Sprite minusHoverSprite;
        [SerializeField] private Sprite plusSprite;
        [SerializeField] private Sprite plusOffSprite;
        [SerializeField] private Sprite plusHoverSprite;

        [Header("Bas")]
        [SerializeField] private Sprite cancelSprite;
        [SerializeField] private Sprite cancelOffSprite;
        [SerializeField] private Sprite cancelHoverSprite;
        [SerializeField] private Sprite validateSprite;
        [SerializeField] private Sprite validateOffSprite;
        [SerializeField] private Sprite validateHoverSprite;
        [SerializeField] private Sprite resetSprite;
        [SerializeField] private Sprite resetOffSprite;
        [SerializeField] private Sprite resetHoverSprite;

        [Header("Couleurs")]
        [Tooltip("Libellés (DEGATS, /100…)")]
        [SerializeField] private Color detailColor = new Color32(150, 150, 140, 255);
        [Tooltip("Chiffres validés")]
        [SerializeField] private Color valueColor = new Color32(247, 192, 45, 255);
        [Tooltip("Chiffres qui changent avec les points en attente")]
        [SerializeField] private Color pendingColor = new Color32(92, 230, 92, 255);
        [Tooltip("Chiffres augmentés par la rage (Gohan), tant qu'elle dure")]
        [SerializeField] private Color rageColor = new Color32(230, 36, 24, 255);
        [Tooltip("« +n » des objets équipés")]
        [SerializeField] private Color itemColor = new Color32(247, 192, 45, 255);
        [Tooltip("Cadre, chiffres et curseur de la valeur en cours de saisie")]
        [SerializeField] private Color typingColor = new Color32(247, 192, 45, 255);

        // Valeur calée à droite sur x 201, « /100 » à partir de x 204, ligne d'effets sous l'icône
        private const int BarX = 53, BarTop = 17, ValueRight = 201, ValueTop = 10, MaxTextX = 204;
        private const int BonusTop = 19, DetailX = 23, DetailTop = 29, ButtonsTop = 8, MinusX = 235, PlusX = 257;
        private const int SegmentCount = 25, SegmentPixels = 4, SegmentWidth = 3, SegmentRows = 4;
        private const int DetailParts = 6;

        private readonly int[] shown = new int[PlayerStats.StatCount];
        private bool resetPending;
        // Rage prise en compte dans les chiffres affichés
        private bool shownRage;
        private float shownPassiveSpeed;
        private float shownPassiveForce, shownPassiveKi;

        // Par stat et par segment : partie validée (couleur de la stat) et partie ajoutée (verte)
        private readonly UIImage[,] baseSegments = new UIImage[PlayerStats.StatCount, SegmentCount];
        private readonly UIImage[,] bonusSegments = new UIImage[PlayerStats.StatCount, SegmentCount];
        private readonly UIImage[,] itemSegments = new UIImage[PlayerStats.StatCount, SegmentCount];
        private readonly UIImage[,] rageSegments = new UIImage[PlayerStats.StatCount, SegmentCount];
        // Morceaux de segment (rangées r0 à r1 depuis le bas) découpés dans les barres, créés une fois
        private readonly Dictionary<(Sprite, int, int, int), Sprite> segmentCache = new Dictionary<(Sprite, int, int, int), Sprite>();
        private readonly PixelText[] valueTexts = new PixelText[PlayerStats.StatCount];
        private readonly PixelText[] maxTexts = new PixelText[PlayerStats.StatCount];
        private readonly string[] maxLabels = new string[PlayerStats.StatCount];   // « /100 », « /200 », « /300 »
        private readonly PixelText[] bonusTexts = new PixelText[PlayerStats.StatCount];
        private readonly PixelText[] itemTexts = new PixelText[PlayerStats.StatCount];
        // Ligne d'effets : morceaux posés bout à bout, libellés en gris et chiffres en couleur
        private readonly PixelText[,] detailTexts = new PixelText[PlayerStats.StatCount, DetailParts];
        private PixelText pointsText;
        private readonly MenuButton[] minusButtons = new MenuButton[PlayerStats.StatCount];
        private readonly MenuButton[] plusButtons = new MenuButton[PlayerStats.StatCount];
        private MenuButton cancelButton, validateButton, resetButton;

        // Saisie au clavier : stat en cours (-1 = aucune), chiffres tapés, zones cliquables, cadre et curseur
        private const int TypingMaxDigits = 3;
        private int typingStat = -1;
        private string typedText = "";
        // Au clic, la valeur actuelle est affichée : le premier chiffre tapé la remplace
        private bool replaceOnType;
        private readonly RectTransform[] valueZones = new RectTransform[PlayerStats.StatCount];
        private readonly List<UIImage> typingFrame = new List<UIImage>();
        private UIImage typingCursor;

        private Health playerHealth;
        private PlayerKi playerKi;

        private void Awake()
        {
            for (int s = 0; s < PlayerStats.StatCount; s++)
            {
                int stat = s;   // copie pour les fermetures
                int top = firstRowTop + s * rowStep;
                for (int k = 0; k < SegmentCount; k++)
                {
                    baseSegments[s, k] = CreateImage($"Bar{s}_{k}", Vector2.zero, Vector2.zero, null);
                    bonusSegments[s, k] = CreateImage($"BonusBar{s}_{k}", Vector2.zero, Vector2.zero, null);
                    itemSegments[s, k] = CreateImage($"ItemBar{s}_{k}", Vector2.zero, Vector2.zero, null);
                    rageSegments[s, k] = CreateImage($"RageBar{s}_{k}", Vector2.zero, Vector2.zero, null);
                }
                // Textes calés à droite : boîte qui finit sur x 201
                valueTexts[s] = CreateText($"Value{s}", new Vector2(ValueRight + 1 - 60, -(top + ValueTop)), 60, PixelText.Align.Right);
                maxTexts[s] = CreateText($"Max{s}", new Vector2(MaxTextX, -(top + ValueTop)), 30, PixelText.Align.Left);
                bonusTexts[s] = CreateText($"Bonus{s}", new Vector2(ValueRight + 1 - 30, -(top + BonusTop)), 30, PixelText.Align.Right);
                itemTexts[s] = CreateText($"Item{s}", new Vector2(ValueRight + 1 - 30, -(top + BonusTop)), 30, PixelText.Align.Right);
                for (int p = 0; p < DetailParts; p++)
                    detailTexts[s, p] = CreateText($"Detail{s}_{p}", new Vector2(DetailX, -(top + DetailTop)), 120, PixelText.Align.Left);
                // Zone invisible sur la valeur et le « /100 » : clic = saisie au clavier
                var zone = CreateImage($"ValueZone{s}", new Vector2(178, -(top + ValueTop - 2)), new Vector2(50, 12), null);
                zone.color = Color.clear;
                zone.raycastTarget = true;
                valueZones[s] = zone.rectTransform;
                var zoneButton = zone.gameObject.AddComponent<MenuButton>();
                zoneButton.Clicked += () => BeginTyping(stat);
                // Zone invisible sur la barre (2 px de marge en haut et en bas) : clic ou glissé = valeur à cet endroit
                var barZone = CreateImage($"BarZone{s}", new Vector2(BarX - 2, -(top + BarTop - 2)), new Vector2(SegmentCount * SegmentPixels + 4, SegmentRows + 4), null);
                barZone.color = Color.clear;
                barZone.raycastTarget = true;
                barZone.gameObject.AddComponent<StatBarZone>().Pointed += local => SetFromBar(stat, local);
                minusButtons[s] = CreateButton($"Minus{s}", new Vector2(MinusX, -(top + ButtonsTop)), minusSprite, minusOffSprite, minusHoverSprite);
                minusButtons[s].Clicked += () => Change(stat, -1);
                plusButtons[s] = CreateButton($"Plus{s}", new Vector2(PlusX, -(top + ButtonsTop)), plusSprite, plusOffSprite, plusHoverSprite);
                plusButtons[s].Clicked += () => Change(stat, +1);
            }
            // Points à répartir : centrés dans le cadre doré (x 129 à 154)
            pointsText = CreateText("Points", new Vector2(129, -212), 26, PixelText.Align.Center);
            cancelButton = CreateButton("Cancel", new Vector2(169, -199), cancelSprite, cancelOffSprite, cancelHoverSprite);
            cancelButton.Clicked += Cancel;
            validateButton = CreateButton("Validate", new Vector2(229, -199), validateSprite, validateOffSprite, validateHoverSprite);
            validateButton.Clicked += Validate;
            resetButton = CreateButton("Reset", new Vector2(169, -217), resetSprite, resetOffSprite, resetHoverSprite);
            resetButton.Clicked += ResetPoints;
            // Cadre de saisie (4 traits d'1 px) et curseur : images sans sprite = rectangles de couleur
            for (int i = 0; i < 4; i++) typingFrame.Add(CreateImage($"TypingFrame{i}", Vector2.zero, Vector2.one, null));
            typingCursor = CreateImage("TypingCursor", Vector2.zero, new Vector2(1, 8), null);
            ShowTyping();
        }

        private void OnEnable()
        {
            var player = GameObject.FindWithTag("Player");
            playerHealth = player != null ? player.GetComponent<Health>() : null;
            playerKi = player != null ? player.GetComponent<PlayerKi>() : null;
            PlayerStats.Changed += Refresh;
            Cancel();   // repart de la répartition validée
        }

        private void OnDisable()
        {
            StopTyping();
            PlayerStats.Changed -= Refresh;
        }

        // Points validés de référence : 0 partout après Réinitialiser (pas encore validé)
        private int Base(int stat) => resetPending ? 0 : PlayerStats.Get(stat);

        private int Remaining
        {
            get
            {
                int used = 0;
                foreach (int v in shown) used += v;
                return PlayerStats.Total - used;
            }
        }

        private bool HasChanges
        {
            get
            {
                if (resetPending) return true;
                for (int s = 0; s < shown.Length; s++)
                    if (shown[s] != PlayerStats.Get(s)) return true;
                return false;
            }
        }

        private void Change(int stat, int delta)
        {
            int value = shown[stat] + delta;
            if (delta > 0 && (Remaining <= 0 || value > PlayerStats.MaxSpentPerStat)) return;
            if (delta < 0 && value < Base(stat)) return;
            shown[stat] = value;
            Refresh();
        }

        // Souris sur la barre : segment visé (colonne) et rangée (1 rangée = 1 point, remplie de bas en haut),
        // dans la tranche affichée ; mis en attente comme « + », entre les points validés et les points restants
        private void SetFromBar(int stat, Vector2 local)
        {
            if (typingStat >= 0) StopTyping();
            int x = Mathf.FloorToInt(local.x) - 2;
            int y = Mathf.FloorToInt(local.y) - 2;
            int units;
            if (x < 0) units = 0;
            else
            {
                int column = Mathf.Clamp(x / SegmentPixels, 0, SegmentCount - 1);
                int rowFromTop = Mathf.Clamp(y, 0, SegmentRows - 1);
                units = column * SegmentRows + (SegmentRows - rowFromTop);
            }
            int effective = PlayerStats.Effective(shown[stat]);
            int total = PlayerStats.WithItems(stat, effective);
            int tier = Mathf.Clamp((total - 1) / PlayerStats.TierSize, 0, PlayerStats.TierCount - 1);
            int fromItems = total - effective;
            int wanted = Mathf.Clamp(tier * PlayerStats.TierSize + units - fromItems, 0, PlayerStats.MaxEffective);
            int spent = PlayerStats.SpentFor(wanted);
            int most = shown[stat] + Remaining;
            if (spent > most) spent = PlayerStats.SpentFor(PlayerStats.Effective(most));   // pas de demi-point perdu
            spent = Mathf.Clamp(spent, Base(stat), PlayerStats.MaxSpentPerStat);
            if (spent == shown[stat]) return;
            shown[stat] = spent;
            Refresh();
        }

        private void Validate()
        {
            if (PlayerStats.Apply(shown)) resetPending = false;
            Refresh();
        }

        private void Cancel()
        {
            resetPending = false;
            for (int s = 0; s < shown.Length; s++) shown[s] = PlayerStats.Get(s);
            Refresh();
        }

        private void ResetPoints()
        {
            resetPending = true;
            for (int s = 0; s < shown.Length; s++) shown[s] = 0;
            Refresh();
        }

        private void Refresh()
        {
            shownRage = PlayerRage.IsEnraged;
            shownPassiveSpeed = PlayerStats.PassiveSpeedPoints;
            shownPassiveForce = PlayerStats.PassiveForcePoints;
            shownPassiveKi = PlayerStats.PassiveKiPoints;
            int remaining = Remaining;
            for (int s = 0; s < PlayerStats.StatCount; s++)
            {
                int top = firstRowTop + s * rowStep;
                int value = shown[s];                               // points dépensés
                int effective = PlayerStats.Effective(value);       // points effectifs affichés
                int baseEffective = PlayerStats.Effective(Base(s));
                int total = PlayerStats.WithItems(s, effective);    // + points des objets (or), 300 au plus
                // Tranche affichée : 0-100, 101-200, 201-300 (100 pile = 1re tranche pleine)
                int tier = Mathf.Clamp((total - 1) / PlayerStats.TierSize, 0, PlayerStats.TierCount - 1);
                int tierStart = tier * PlayerStats.TierSize;
                ShowBar(s, top, Mathf.Clamp(baseEffective - tierStart, 0, PlayerStats.TierSize),
                    Mathf.Clamp(effective - tierStart, 0, PlayerStats.TierSize), total - tierStart, RagePoints(s, total));
                maxLabels[s] = "/" + (tierStart + PlayerStats.TierSize);
                maxTexts[s].SetText(maxLabels[s], detailColor);
                bool pending = value != PlayerStats.Get(s);
                ShowDetail(s, total, pending ? pendingColor : valueColor);
                int added = effective - baseEffective;
                int fromItems = total - effective;
                // Sous la valeur : « +n » or des objets calé à droite, « +n » vert en attente juste avant
                itemTexts[s].SetText(fromItems > 0 ? "+" + fromItems : "", itemColor);
                int itemWidth = fromItems > 0 ? TextWidth("+" + fromItems) + (font != null ? font.AdvanceOf(' ') : 4) + 1 : 0;
                bonusTexts[s].GetComponent<RectTransform>().anchoredPosition = new Vector2(ValueRight + 1 - 30 - itemWidth, -(top + BonusTop));
                bonusTexts[s].SetText(added > 0 ? "+" + added : "", pendingColor);
                if (s != typingStat)
                    valueTexts[s].SetText(effective.ToString(), pending ? pendingColor : valueColor);
                minusButtons[s].Interactable = value > Base(s);
                plusButtons[s].Interactable = remaining > 0 && value < PlayerStats.MaxSpentPerStat;
            }
            pointsText.SetText(Mathf.Max(0, remaining).ToString(), valueColor);
            bool changes = HasChanges;
            cancelButton.Interactable = changes;
            validateButton.Interactable = changes;
            bool anyPoint = false;
            foreach (int v in shown) anyPoint |= v > 0;
            resetButton.Interactable = anyPoint;
        }

        private void Update()
        {
            // Le passif change menu ouvert (rage, PV, ennemis autour) : chiffres recalculés aussitôt
            if (shownRage != PlayerRage.IsEnraged || shownPassiveSpeed != PlayerStats.PassiveSpeedPoints
                || shownPassiveForce != PlayerStats.PassiveForcePoints || shownPassiveKi != PlayerStats.PassiveKiPoints) Refresh();
            if (typingStat < 0) return;
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            // Clic ailleurs que sur la valeur : saisie annulée
            if (mouse != null && mouse.leftButton.wasPressedThisFrame
                && !RectTransformUtility.RectangleContainsScreenPoint(valueZones[typingStat], mouse.position.ReadValue(), null))
            {
                StopTyping();
                return;
            }
            if (keyboard == null) return;
            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                StopTyping();
                return;
            }
            if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)
            {
                ApplyTyped();
                return;
            }
            if (keyboard.backspaceKey.wasPressedThisFrame && typedText.Length > 0)
            {
                typedText = typedText.Substring(0, typedText.Length - 1);
                replaceOnType = false;
            }
            for (int d = 0; d <= 9; d++)
            {
                // Rangée du haut (sans Maj en AZERTY : touche physique) ou pavé numérique
                bool pressed = keyboard[Key.Digit0 + d].wasPressedThisFrame || keyboard[Key.Numpad0 + d].wasPressedThisFrame;
                if (!pressed) continue;
                if (replaceOnType)
                {
                    typedText = "";
                    replaceOnType = false;
                }
                if (typedText.Length < TypingMaxDigits)
                    typedText = (typedText == "0" ? "" : typedText) + d;
            }
            ShowTyping();
        }

        private void BeginTyping(int stat)
        {
            StopTyping();
            typingStat = stat;
            typedText = PlayerStats.Effective(shown[stat]).ToString();
            replaceOnType = true;
            TextEntry.Begin();
            Refresh();
            ShowTyping();
        }

        private void StopTyping()
        {
            if (typingStat < 0) return;
            typingStat = -1;
            typedText = "";
            TextEntry.End();
            if (typingCursor == null) return;
            ShowTyping();
            Refresh();
        }

        // Valeur effective visée → points dépensés, ramenés entre les points validés et ce qu'il reste à dépenser
        private void ApplyTyped()
        {
            int stat = typingStat;
            string text = typedText;
            bool unchanged = replaceOnType;
            StopTyping();
            if (stat < 0 || text.Length == 0 || unchanged) return;
            int wanted = Mathf.Min(int.Parse(text), PlayerStats.MaxEffective);
            int spent = PlayerStats.SpentFor(wanted);
            int most = shown[stat] + Remaining;
            if (spent > most) spent = PlayerStats.SpentFor(PlayerStats.Effective(most));   // pas de demi-point perdu
            shown[stat] = Mathf.Max(spent, Base(stat));
            Refresh();
        }

        // Chiffres tapés en or à la place de la valeur ; cadre de 1 px avant les chiffres jusqu'à 1 px après
        // le « /100 » (resté visible), qui s'élargit vers la gauche ; curseur qui clignote seulement si tout est effacé
        private void ShowTyping()
        {
            bool typing = typingStat >= 0;
            foreach (var line in typingFrame) line.enabled = typing;
            typingCursor.enabled = typing && typedText.Length == 0 && Mathf.Repeat(Time.unscaledTime, 1f) < 0.5f;
            if (!typing) return;
            int top = firstRowTop + typingStat * rowStep;
            valueTexts[typingStat].SetText(typedText, typingColor);
            int textWidth = TextWidth(typedText.Length > 0 ? typedText : "0");
            int frameLeft = ValueRight + 1 - textWidth - 2;
            int frameRight = MaxTextX + TextWidth(maxLabels[typingStat]) + 1;
            int frameWidth = frameRight - frameLeft + 1;
            typingCursor.color = typingColor;
            typingCursor.rectTransform.anchoredPosition = new Vector2(ValueRight - 2, -(top + ValueTop));
            SetLine(typingFrame[0], frameLeft, top + ValueTop - 2, frameWidth, 1);
            SetLine(typingFrame[1], frameLeft, top + ValueTop + 9, frameWidth, 1);
            SetLine(typingFrame[2], frameLeft, top + ValueTop - 2, 1, 12);
            SetLine(typingFrame[3], frameRight, top + ValueTop - 2, 1, 12);
        }

        private int TextWidth(string text) => font != null ? font.Width(text) : text.Length * 4;

        private void SetLine(UIImage line, int x, int y, int width, int height)
        {
            line.color = typingColor;
            line.rectTransform.anchoredPosition = new Vector2(x, -y);
            line.rectTransform.sizeDelta = new Vector2(width, height);
        }

        // Barre de la tranche : baseUnits points validés (couleur de la stat), jusqu'à shownUnits en vert,
        // puis jusqu'à totalUnits en or (objets), puis la rage dans la couleur de la stat, dans la place qui reste ; un point = une rangée d'un segment (4 rangées, de bas en haut)
        private void ShowBar(int stat, int top, int baseUnits, int shownUnits, int totalUnits, int rageUnits)
        {
            for (int k = 0; k < SegmentCount; k++)
            {
                int b = Mathf.Clamp(baseUnits - k * SegmentRows, 0, SegmentRows);
                int g = Mathf.Clamp(shownUnits - k * SegmentRows, 0, SegmentRows);
                int o = Mathf.Clamp(totalUnits - k * SegmentRows, 0, SegmentRows);
                int validated = Mathf.Min(b, g);
                SetSegment(baseSegments[stat, k], barSprites[stat], top, k, 0, validated);
                SetSegment(bonusSegments[stat, k], bonusBarSprite, top, k, validated, g);
                SetSegment(itemSegments[stat, k], itemBarSprite, top, k, g, o);
                int r = Mathf.Clamp(totalUnits + rageUnits - k * SegmentRows, 0, SegmentRows);
                SetSegment(rageSegments[stat, k], barSprites[stat], top, k, o, r);
            }
        }

        // Bonus du passif (rage de Gohan, Vitesse de Trunks, ennemis autour de Goku / Vegeta) traduit en points de la stat : +50 % de dégâts = 100 points au moins en Force et en Ki
        private static int RagePoints(int stat, int total)
        {
            switch (stat)
            {
                case PlayerStats.Force:
                    return DamagePassivePoints(PlayerStats.MeleeDamagePerPoint, total, PlayerStats.PassiveForcePoints);
                case PlayerStats.Ki:
                    return DamagePassivePoints(PlayerStats.SkillDamagePerPoint, total, PlayerStats.PassiveKiPoints);
                case PlayerStats.Speed:
                    return Mathf.RoundToInt(PlayerStats.PassiveSpeedPoints);
                default:
                    return 0;
            }
        }

        // Points du passif (ennemis autour) + rage, qui multiplie le tout
        private static int DamagePassivePoints(float perPoint, int total, float passive)
        {
            return Mathf.RoundToInt(passive + (1f + perPoint * (total + passive)) * (PlayerRage.DamageMultiplier - 1f) / perPoint);
        }

        // Rangées r0 à r1 (depuis le bas) du segment k ; rien si r1 <= r0
        private void SetSegment(UIImage image, Sprite bar, int top, int k, int r0, int r1)
        {
            if (bar == null || r1 <= r0)
            {
                image.enabled = false;
                return;
            }
            var key = (bar, k, r0, r1);
            if (!segmentCache.TryGetValue(key, out var piece))
            {
                var rect = new Rect(bar.rect.x + k * SegmentPixels, bar.rect.y + r0, SegmentWidth, r1 - r0);
                piece = Sprite.Create(bar.texture, rect, Vector2.zero, bar.pixelsPerUnit);
                piece.name = $"{bar.name}_{k}_{r0}_{r1}";
                segmentCache[key] = piece;
            }
            image.sprite = piece;
            image.rectTransform.sizeDelta = new Vector2(SegmentWidth, r1 - r0);
            image.rectTransform.anchoredPosition = new Vector2(BarX + k * SegmentPixels, -(top + BarTop + SegmentRows - r1));
            image.enabled = true;
        }

        // Ligne d'effets : morceaux (texte, est un chiffre) posés bout à bout ; chiffres en numberColor
        private void ShowDetail(int stat, int effective, Color numberColor)
        {
            var parts = EffectParts(stat, effective);
            int top = firstRowTop + stat * rowStep;
            int x = DetailX;
            int spacing = font != null ? font.AdvanceOf(' ') : 4;
            for (int p = 0; p < DetailParts; p++)
            {
                var text = detailTexts[stat, p];
                if (p >= parts.Count)
                {
                    text.SetText("");
                    continue;
                }
                var (value, isNumber, isRaged) = parts[p];
                text.SetText(value, !isNumber ? detailColor : isRaged ? rageColor : numberColor);
                text.GetComponent<RectTransform>().anchoredPosition = new Vector2(x, -(top + DetailTop));
                // Un espace après un libellé, deux après un chiffre (avant le libellé suivant)
                x += TextWidth(value) + 1 + (isNumber ? 2 * spacing : spacing);
            }
        }

        // Effets réels pour ce nombre de points effectifs, rage comprise : (texte, est un chiffre, augmenté par la rage)
        private List<(string, bool, bool)> EffectParts(int stat, int effective)
        {
            var parts = new List<(string, bool, bool)>();
            bool rage = PlayerRage.IsEnraged;
            float speed = effective + PlayerStats.PassiveSpeedPoints;
            float force = effective + PlayerStats.PassiveForcePoints;   // Goku : ennemis autour
            bool stronger = PlayerStats.PassiveForcePoints > 0f;
            float energy = effective + PlayerStats.PassiveKiPoints;     // Vegeta : ennemis autour (sauf Ki max)
            bool energized = PlayerStats.PassiveKiPoints > 0f;
            bool faster = PlayerStats.PassiveSpeedPoints > 0f;   // rage de Gohan ou PV bas de Trunks
            switch (stat)
            {
                case PlayerStats.Force:
                    parts.Add(("DEGATS", false, false));
                    parts.Add(("+" + Percent((1f + PlayerStats.MeleeDamagePerPoint * force) * PlayerRage.DamageMultiplier - 1f) + "%", true, rage || stronger));
                    break;
                case PlayerStats.Ki:
                    float kiMax = 1f + PlayerStats.KiMaxPerPoint * effective;
                    parts.Add(("KI", false, false));
                    parts.Add((playerKi != null ? Mathf.RoundToInt(playerKi.BaseMax * kiMax).ToString() : "+" + Percent(kiMax - 1f) + "%", true, false));
                    parts.Add(("REGENERATION", false, false));
                    parts.Add(("+" + Percent(PlayerStats.KiRegenPerPoint * energy) + "%", true, energized));
                    parts.Add(("DEGATS", false, false));
                    parts.Add(("+" + Percent((1f + PlayerStats.SkillDamagePerPoint * energy) * PlayerRage.DamageMultiplier - 1f) + "%", true, rage || energized));
                    break;
                case PlayerStats.Endurance:
                    float hpMax = 1f + PlayerStats.HealthMaxPerPoint * effective;
                    float regen = PlayerStats.BaseHealthRegen * (1f + PlayerStats.HealthRegenPerPoint * effective);
                    parts.Add(("PV", false, false));
                    parts.Add((playerHealth != null ? Mathf.RoundToInt(playerHealth.BaseMax * hpMax).ToString() : "+" + Percent(hpMax - 1f) + "%", true, false));
                    parts.Add(("REGENERATION", false, false));
                    parts.Add((regen.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + "/S", true, false));
                    break;
                default:
                    parts.Add(("DEPLACEMENT", false, false));
                    parts.Add(("+" + Percent(PlayerStats.MoveSpeedPerPoint * speed) + "%", true, faster));
                    parts.Add(("CRITIQUES", false, false));
                    parts.Add(("+" + Percent(PlayerStats.CriticalPerPoint * speed) + "%", true, faster));
                    parts.Add(("DELAIS", false, false));
                    parts.Add(("-" + Percent(PlayerStats.CooldownPerPoint * speed) + "%", true, faster));
                    break;
            }
            return parts;
        }

        // Part en pourcentage, deux décimales au plus (0,0035 → « 0.35 »)
        private static string Percent(float part)
        {
            return (part * 100f).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
        }

        private PixelText CreateText(string objectName, Vector2 position, int width, PixelText.Align alignment)
        {
            var go = new GameObject(objectName, typeof(RectTransform));
            var r = (RectTransform)go.transform;
            r.SetParent(transform, false);
            r.anchorMin = r.anchorMax = new Vector2(0f, 1f);
            r.pivot = new Vector2(0f, 1f);
            r.anchoredPosition = position;
            r.sizeDelta = new Vector2(width, 8);
            var text = go.AddComponent<PixelText>();
            text.Configure(font, alignment);
            return text;
        }

        private MenuButton CreateButton(string objectName, Vector2 position, Sprite active, Sprite inactive, Sprite hover)
        {
            var size = active != null ? active.rect.size : new Vector2(16, 16);
            var image = CreateImage(objectName, position, size, active);
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<MenuButton>();
            button.Setup(active, inactive, hover);
            return button;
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

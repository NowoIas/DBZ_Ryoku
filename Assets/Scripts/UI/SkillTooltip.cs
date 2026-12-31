using System.Collections.Generic;
using DBZ.Player;
using UnityEngine;
using UIImage = UnityEngine.UI.Image;

namespace DBZ.UI
{
    // Info-bulle d'une compétence du HUD (survol de sa case) : nom + touche, puis la description de competences.yaml
    // où les mots-clés {cout}, {pause}, {degats}, {source}… sont remplacés par les valeurs calculées sur les vrais
    // réglages du personnage et de sa forme. Cadre 9-slice au-dessus de la case, gardé dans l'écran.
    public class SkillTooltip : MonoBehaviour
    {
        private const int Width = 160;
        private const int Padding = 5;
        private const int SectionGap = 3;
        private const float RefreshInterval = 0.25f;

        [Tooltip("Textes des compétences (Assets/Data/competences.yaml)")]
        [SerializeField] private TextAsset texts;
        [SerializeField] private PixelFont font;
        [Tooltip("Cadre 9-slice")]
        [SerializeField] private Sprite background;
        [SerializeField] private Color titleColor = new Color32(247, 192, 45, 255);
        [SerializeField] private Color textColor = new Color32(230, 230, 220, 255);
        [SerializeField] private Color labelColor = new Color32(150, 150, 140, 255);
        [SerializeField] private Color valueColor = new Color32(240, 240, 245, 255);
        [SerializeField] private Color damageColor = new Color32(247, 192, 45, 255);
        [SerializeField] private Color bonusColor = new Color32(110, 220, 90, 255);
        [Tooltip("Écart entre le haut de la case et le bas de l'info-bulle (px)")]
        [SerializeField] private int gapAboveSlot = 12;

        private struct Row
        {
            public string left, right;
            public Color leftColor, rightColor;
            public int indent;
            public int gapBefore;
            public List<(string text, Color color)> runs;   // texte en couleurs mêlées (description)
        }

        private RectTransform rect;
        private UIImage frame;
        private RectTransform content;
        private readonly List<Row> rows = new List<Row>();

        private PlayerController player;
        private SkillSlot slot;
        private RectTransform anchor;
        private string keyLabel;
        private float nextRefresh;

        private static readonly Dictionary<SkillSlot, string> SlotKeys = new Dictionary<SkillSlot, string>
        {
            { SkillSlot.Passive, "passif" }, { SkillSlot.KiBlast, "kiblast" }, { SkillSlot.Transform, "transfo" },
            { SkillSlot.Fusion, "fusion" }, { SkillSlot.Beam, "rayon" }, { SkillSlot.Charged, "charge" },
            { SkillSlot.Extra, "extra" }, { SkillSlot.Fly, "vol" },
        };

        private void Awake()
        {
            rect = (RectTransform)transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
            frame = gameObject.GetComponent<UIImage>();
            if (frame == null) frame = gameObject.AddComponent<UIImage>();
            frame.sprite = background;
            frame.type = UIImage.Type.Sliced;
            frame.raycastTarget = false;
            var go = new GameObject("Content", typeof(RectTransform));
            content = (RectTransform)go.transform;
            content.SetParent(transform, false);
            content.anchorMin = content.anchorMax = content.pivot = new Vector2(0f, 1f);
            SkillTexts.Load(texts);
            Hide();
        }

        public bool IsShowing(SkillSlot s) => gameObject.activeSelf && slot == s;

        public void Show(SkillSlot newSlot, RectTransform slotBox, string key, PlayerController owner)
        {
            slot = newSlot;
            anchor = slotBox;
            keyLabel = key;
            player = owner;
            gameObject.SetActive(true);
            Rebuild();
        }

        public void Hide() => gameObject.SetActive(false);

        private void Update()
        {
            if (player == null || anchor == null)
            {
                Hide();
                return;
            }
            if (Time.unscaledTime >= nextRefresh) Rebuild();   // forme, Ki, objets, points changent en jeu
        }

        private void Rebuild()
        {
            nextRefresh = Time.unscaledTime + RefreshInterval;
            SkillTexts.Load(texts);
            BuildRows();
            Draw();
            Place();
        }

        private void BuildRows()
        {
            rows.Clear();
            // Passif d'une fusion : texte du perso d'origine
            var sheet = player.character != null && slot == SkillSlot.Passive ? player.character.PassiveSource : player.character;
            string character = sheet != null ? sheet.name : "";
            string slotKey = SlotKeys[slot];
            string name = SkillTexts.Get(character, slotKey, "nom");
            if (name.Length == 0) name = slotKey.ToUpperInvariant();
            Add(name, titleColor, string.IsNullOrEmpty(keyLabel) ? "" : $"[{keyLabel}]", labelColor);

            var d = player.GetSkillDetails(slot);
            if (!d.exists)
            {
                if (slot != SkillSlot.Passive && slot != SkillSlot.Extra)
                    Add(slot == SkillSlot.Transform ? "FORME MAXIMALE" : "INDISPONIBLE", labelColor, gap: SectionGap);
                return;
            }
            string description = SkillTexts.Get(character, slotKey, "description");
            if (description.Length > 0) AddRichText(Fill(description, d));
        }

        // Remplace les mots-clés {…} de la description par les vraies valeurs (en couleur).
        // Mot-clé inconnu ou sans valeur pour cette compétence : laissé visible « {nom?} » pour repérer la faute.
        private List<(char ch, Color color)> Fill(string text, SkillDetails d)
        {
            var output = new List<(char, Color)>();
            int i = 0;
            while (i < text.Length)
            {
                int close = text[i] == '{' ? text.IndexOf('}', i) : -1;
                if (close < 0)
                {
                    output.Add((text[i], textColor));
                    i++;
                    continue;
                }
                string key = text.Substring(i + 1, close - i - 1).Trim().ToLowerInvariant();
                if (!AppendValue(key, d, output)) AppendPlain("{" + key + "?}", labelColor, output);
                i = close + 1;
            }
            return output;
        }

        private bool AppendValue(string key, SkillDetails d, List<(char, Color)> output)
        {
            float mult = (d.usesForce ? PlayerStats.MeleeDamageMultiplier : PlayerStats.SkillDamageMultiplier) * PlayerStats.CharacterDamageMultiplier * PlayerRage.DamageMultiplier;
            switch (key)
            {
                case "cout":
                    AppendPlain(d.cost.Length > 0 ? d.cost : "0", damageColor, output);
                    return true;
                case "pause":
                    if (d.cooldown <= 0f) return false;
                    AppendPlain(N(d.cooldown), damageColor, output);
                    return true;
                case "duree":
                    if (d.duration.Length == 0) return false;
                    AppendPlain(d.duration, damageColor, output);
                    return true;
                case "degats":
                    if (d.damage <= 0f) return false;
                    AppendPlain(N(d.damage * mult), damageColor, output);
                    return true;
                case "intervalle":
                    if (d.hitInterval <= 0f) return false;
                    AppendPlain(N(d.hitInterval), damageColor, output);
                    return true;
                case "degats_seconde":
                    if (d.damage <= 0f || d.hitInterval <= 0f) return false;
                    AppendPlain(N(d.damage * mult / d.hitInterval), damageColor, output);
                    return true;
                case "source":
                    if (d.damage > 0f) AppendSource(d.damage, d.usesForce, output);
                    else if (d.dotTicks > 0) AppendSource(d.dotDamage, d.usesForce, output);
                    else return false;
                    return true;
                case "zone":
                    if (d.area.Length == 0) return false;
                    AppendPlain(d.area, damageColor, output);
                    return true;
                case "soin":
                    if (d.heal.Length == 0) return false;
                    AppendPlain(d.heal, bonusColor, output);
                    return true;
                case "critique":
                    if (!d.canCrit) return false;
                    AppendPlain(N(d.critChance * 100f) + " %", damageColor, output);
                    return true;
                case "critique_mult":
                    if (!d.canCrit) return false;
                    AppendPlain("X" + N(d.critMultiplier), damageColor, output);
                    return true;
                case "tic":
                    if (d.dotTicks <= 0) return false;
                    AppendPlain(N(d.dotDamage * mult), damageColor, output);
                    return true;
                case "tics":
                    if (d.dotTicks <= 0) return false;
                    AppendPlain(d.dotTicks.ToString(), damageColor, output);
                    return true;
                case "effet":
                    if (d.extra.Length == 0) return false;
                    AppendPlain(d.extra, damageColor, output);
                    return true;
            }
            return false;
        }

        // « (10 base + 1.5 stats + 0.5 objets) » : bonus des points de Ki (ou de Force) partagé entre les points du joueur
        // et ceux des objets portés (effet linéaire : chaque point compte pareil)
        private void AppendSource(float baseDamage, bool usesForce, List<(char, Color)> output)
        {
            // Multiplicateur du perso compté dans la base : la somme affichée reste égale aux dégâts réels
            baseDamage *= PlayerStats.CharacterDamageMultiplier;
            int stat = usesForce ? PlayerStats.Force : PlayerStats.Ki;
            int total = PlayerStats.GetTotal(stat);
            int items = Mathf.Clamp(total - PlayerStats.GetEffective(stat), 0, total);
            float perPoint = baseDamage * (usesForce ? PlayerStats.MeleeDamagePerPoint : PlayerStats.SkillDamagePerPoint);
            AppendPlain("(", textColor, output);
            AppendPlain(N(baseDamage), damageColor, output);
            AppendPlain(" base", textColor, output);
            if (total - items > 0)
            {
                AppendPlain(" + ", textColor, output);
                AppendPlain(N(perPoint * (total - items)), bonusColor, output);
                AppendPlain(" stats", textColor, output);
            }
            if (items > 0)
            {
                AppendPlain(" + ", textColor, output);
                AppendPlain(N(perPoint * items), bonusColor, output);
                AppendPlain(" objets", textColor, output);
            }
            // Passif de Goku / Vegeta : points de Force / de Ki par ennemi autour
            float passive = perPoint * (usesForce ? PlayerStats.PassiveForcePoints : PlayerStats.PassiveKiPoints);
            if (passive > 0f)
            {
                AppendPlain(" + ", textColor, output);
                AppendPlain(N(passive), bonusColor, output);
                AppendPlain(" passif", textColor, output);
            }
            // Rage de Gohan : multiplie la base et les autres bonus
            float rage = (baseDamage + perPoint * total + passive) * (PlayerRage.DamageMultiplier - 1f);
            if (rage > 0f)
            {
                AppendPlain(" + ", textColor, output);
                AppendPlain(N(rage), bonusColor, output);
                AppendPlain(" rage", textColor, output);
            }
            AppendPlain(")", textColor, output);
        }

        private static void AppendPlain(string text, Color color, List<(char, Color)> output)
        {
            foreach (char ch in text) output.Add((ch, color));
        }

        // Texte en couleurs mêlées, coupé aux espaces selon la largeur en pixels : une ligne = des morceaux
        private void AddRichText(List<(char ch, Color color)> chars)
        {
            int maxWidth = Width - Padding * 2;
            int spaceWidth = font != null ? font.AdvanceOf(' ') : 4;
            var words = new List<List<(char ch, Color color)>>();
            var word = new List<(char ch, Color color)>();
            foreach (var c in chars)
            {
                if (c.ch == ' ' || c.ch == '\n')
                {
                    if (word.Count > 0) words.Add(word);
                    word = new List<(char ch, Color color)>();
                }
                else word.Add(c);
            }
            if (word.Count > 0) words.Add(word);

            var line = new List<(char ch, Color color)>();
            int lineWidth = 0;
            bool first = true;
            foreach (var w in words)
            {
                int width = 0;
                foreach (var c in w) width += font != null ? font.AdvanceOf(c.ch) : 4;
                if (line.Count > 0 && lineWidth + spaceWidth + width > maxWidth)
                {
                    AddRuns(line, first ? SectionGap : 0);
                    first = false;
                    line = new List<(char ch, Color color)>();
                    lineWidth = 0;
                }
                if (line.Count > 0)
                {
                    line.Add((' ', line[line.Count - 1].color));
                    lineWidth += spaceWidth;
                }
                line.AddRange(w);
                lineWidth += width;
            }
            if (line.Count > 0) AddRuns(line, first ? SectionGap : 0);
        }

        private void AddRuns(List<(char ch, Color color)> line, int gap)
        {
            var runs = new List<(string text, Color color)>();
            var current = new System.Text.StringBuilder();
            Color color = line[0].color;
            foreach (var c in line)
            {
                if (c.color != color && c.ch != ' ')
                {
                    runs.Add((current.ToString(), color));
                    current.Clear();
                    color = c.color;
                }
                current.Append(c.ch);
            }
            runs.Add((current.ToString(), color));
            rows.Add(new Row { runs = runs, gapBefore = gap });
        }

        private void Add(string left, Color leftColor, string right = "", Color rightColor = default, int indent = 0, int gap = 0)
        {
            rows.Add(new Row { left = left, leftColor = leftColor, right = right, rightColor = rightColor, indent = indent, gapBefore = gap });
        }

        private void Draw()
        {
            for (int i = content.childCount - 1; i >= 0; i--)
            {
                var old = content.GetChild(i).gameObject;
                old.SetActive(false);   // Destroy n'agit qu'en fin d'image
                Destroy(old);
            }
            int lineHeight = font != null ? font.LineHeight : 9;
            int y = 0;
            foreach (var row in rows)
            {
                y += row.gapBefore;
                if (row.runs != null)
                {
                    int x = 0;
                    foreach (var run in row.runs)
                    {
                        CreateText(run.text, run.color, x, y, PixelText.Align.Left);
                        if (font != null) foreach (char ch in run.text) x += font.AdvanceOf(ch);
                    }
                    y += lineHeight;
                    continue;
                }
                CreateText(row.left, row.leftColor, row.indent, y, PixelText.Align.Left);
                if (!string.IsNullOrEmpty(row.right)) CreateText(row.right, row.rightColor, 0, y, PixelText.Align.Right);
                y += lineHeight;
            }
            int height = y + Padding * 2 - 2;   // dernière ligne : ombre comprise, sans l'interligne
            rect.sizeDelta = new Vector2(Width, height);
            content.anchoredPosition = new Vector2(Padding, -Padding);
        }

        private void CreateText(string text, Color color, int x, int y, PixelText.Align align)
        {
            var go = new GameObject("Line", typeof(RectTransform));
            var r = (RectTransform)go.transform;
            r.SetParent(content, false);
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 1f);
            r.anchoredPosition = new Vector2(x, -y);
            r.sizeDelta = new Vector2(Width - Padding * 2 - x, 9);
            var pixelText = go.AddComponent<PixelText>();
            pixelText.Configure(font, align);
            pixelText.SetText(text, color);
        }

        // Au-dessus de la case, centrée sur elle, gardée dans l'écran, au pixel
        private void Place()
        {
            var parent = (RectTransform)rect.parent;
            var corners = new Vector3[4];
            anchor.GetWorldCorners(corners);
            Vector2 bottomLeft = parent.InverseTransformPoint(corners[0]);
            Vector2 topRight = parent.InverseTransformPoint(corners[2]);
            Vector2 min = parent.rect.min;
            float x = (bottomLeft.x + topRight.x) / 2f - Width / 2f - min.x;
            float y = topRight.y + gapAboveSlot - min.y;
            Vector2 size = rect.sizeDelta;
            x = Mathf.Clamp(x, 2f, parent.rect.width - size.x - 2f);
            y = Mathf.Clamp(y, 2f, parent.rect.height - size.y - 2f);
            rect.anchoredPosition = new Vector2(Mathf.Round(x), Mathf.Round(y));
        }

        private static string N(float value) => PlayerController.Num(value);
    }
}

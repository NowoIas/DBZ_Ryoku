using System.Collections.Generic;
using DBZ.Player;
using UnityEngine;
using UIImage = UnityEngine.UI.Image;

namespace DBZ.UI
{
    // Info-bulle d'une compétence du HUD (survol de sa case) : nom + touche, description (competences.yaml),
    // puis coût, pause et dégâts calculés sur les vrais réglages du personnage et de sa forme, avec le détail
    // (base, points de Ki dont ceux des objets, critique). Cadre 9-slice au-dessus de la case, gardé dans l'écran.
    public class SkillTooltip : MonoBehaviour
    {
        private const int Width = 160;
        private const int Padding = 5;
        private const int Indent = 6;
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
            string character = player.character != null ? player.character.name : "";
            string slotKey = SlotKeys[slot];
            string name = SkillTexts.Get(character, slotKey, "nom");
            if (name.Length == 0) name = slotKey.ToUpperInvariant();
            Add(name, titleColor, string.IsNullOrEmpty(keyLabel) ? "" : $"[{keyLabel}]", labelColor);
            string description = SkillTexts.Get(character, slotKey, "description");
            if (description.Length > 0)
                foreach (var line in PixelText.WrapToWidth(description, font, Width - Padding * 2))
                    Add(line, textColor);

            var d = player.GetSkillDetails(slot);
            int gap = SectionGap;
            if (!d.exists)
            {
                if (slot != SkillSlot.Passive && slot != SkillSlot.Extra)
                    Add(slot == SkillSlot.Transform ? "FORME MAXIMALE" : "INDISPONIBLE", labelColor, gap: gap);
                return;
            }
            bool paidSkill = slot == SkillSlot.KiBlast || slot == SkillSlot.Beam || slot == SkillSlot.Charged
                             || slot == SkillSlot.Transform || slot == SkillSlot.Fusion;
            if (d.cost.Length > 0 || paidSkill)
            {
                Add("COUT", labelColor, d.cost.Length > 0 ? d.cost : "GRATUIT", valueColor, gap: gap);
                gap = 0;
            }
            if (d.cooldown > 0f) { Add("PAUSE", labelColor, $"{N(d.cooldown)} S", valueColor, gap: gap); gap = 0; }
            if (d.duration.Length > 0) { Add("DUREE", labelColor, d.duration, valueColor, gap: gap); gap = 0; }

            float mult = PlayerStats.SkillDamageMultiplier;
            if (d.damage > 0f)
            {
                float total = d.damage * mult;
                Add("DEGATS", labelColor, d.hitInterval > 0f ? $"{N(total)} / {N(d.hitInterval)} S" : N(total), damageColor, gap: SectionGap);
                if (d.hitInterval > 0f) Add("PAR SECONDE", labelColor, N(total / d.hitInterval), damageColor, Indent);
                if (d.area.Length > 0) Add("ZONE", labelColor, d.area, valueColor, Indent);
                Add("BASE", labelColor, N(d.damage), valueColor, Indent);
                AddKiBonus(mult);
                if (d.canCrit)
                    Add("CRITIQUE", labelColor, $"X{N(d.critMultiplier)} ({N(d.critChance * 100f)} %)", valueColor, Indent);
            }
            if (d.dotTicks > 0)
            {
                Add(d.dotLabel, labelColor, $"{N(d.dotDamage * mult)} X {d.dotTicks}", damageColor, gap: d.damage > 0f ? 0 : SectionGap);
                if (d.damage <= 0f) AddKiBonus(mult);
            }
            if (d.heal.Length > 0) Add("SOIN", labelColor, d.heal, bonusColor);
            if (d.extra.Length > 0)
                foreach (var line in PixelText.WrapToWidth(d.extra, font, Width - Padding * 2))
                    Add(line, textColor);
        }

        // Bonus des points de Ki (PlayerStats.SkillDamageMultiplier), dont ceux des objets portés
        private void AddKiBonus(float mult)
        {
            int points = PlayerStats.GetTotal(PlayerStats.Ki);
            if (points <= 0) return;
            Add($"KI {points} PTS", labelColor, $"+{N((mult - 1f) * 100f)} %", bonusColor, Indent);
            int items = Mathf.Min(PlayerStats.ItemBonus(PlayerStats.Ki), points);
            if (items > 0) Add("DONT OBJETS", labelColor, $"+{items} PTS", bonusColor, Indent * 2);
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

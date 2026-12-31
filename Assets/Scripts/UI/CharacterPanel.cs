using System.Collections;
using System.Collections.Generic;
using DBZ.Combat;
using DBZ.Player;
using UnityEngine;
using UIImage = UnityEngine.UI.Image;

namespace DBZ.UI
{
    // Contenu de la fenêtre PERSONNAGE du menu : aperçu animé du perso (clignements puis pompes, en boucle),
    // barres PV / Ki / XP et leurs ratios (« 86/120 ») en chiffres pixel art.
    // Le reste (cadre, cases, libellés, pseudo, niveau) est dessiné dans l'image de la fenêtre.
    public class CharacterPanel : MonoBehaviour
    {
        [Header("Aperçu animé")]
        [Tooltip("Image qui affiche le perso")]
        [SerializeField] private UIImage preview;
        [Tooltip("Images de l'animation : 0 debout, 1 yeux fermés, 2-3 se baisse, 4-5 une pompe")]
        [SerializeField] private Sprite[] frames = new Sprite[6];
        [Tooltip("Temps debout entre deux clignements (s, tiré entre les deux valeurs)")]
        [SerializeField] private Vector2 standDuration = new Vector2(1f, 2f);
        [Tooltip("Durée des yeux fermés (s)")]
        [SerializeField] private float blinkDuration = 0.1f;
        [Tooltip("Nombre de clignements avant les pompes (tiré entre les deux valeurs, comprises)")]
        [SerializeField] private Vector2Int blinksBeforePushups = new Vector2Int(3, 5);
        [Tooltip("Nombre de pompes (tiré entre les deux valeurs, comprises)")]
        [SerializeField] private Vector2Int pushupCount = new Vector2Int(6, 10);
        [Tooltip("Durée de chaque image d'une pompe (s)")]
        [SerializeField] private float pushupFrameDuration = 0.15f;
        [Tooltip("Durée de chaque image quand il se baisse / se relève (s)")]
        [SerializeField] private float transitionFrameDuration = 0.15f;

        [Header("Barres (images Filled horizontales)")]
        [SerializeField] private UIImage healthFill;
        [SerializeField] private UIImage kiFill;
        [SerializeField] private UIImage xpFill;

        [Header("Ratios")]
        [Tooltip("Police des ratios (font1)")]
        [SerializeField] private PixelFont font;
        [SerializeField] private Color textColor = new Color32(247, 192, 45, 255);
        [Tooltip("Repères des ratios : bord droit, haut du texte")]
        [SerializeField] private RectTransform healthText;
        [SerializeField] private RectTransform kiText;
        [SerializeField] private RectTransform xpText;
        [Tooltip("Niveau après « NIVEAU : » (gravé dans l'image) : bord droit, haut du texte ; couleur du texte gravé")]
        [SerializeField] private RectTransform levelText;
        [SerializeField] private Color levelColor = new Color32(251, 242, 206, 255);

        private Health playerHealth;
        private PlayerKi playerKi;
        private readonly Dictionary<RectTransform, List<UIImage>> textImages = new Dictionary<RectTransform, List<UIImage>>();
        private readonly Dictionary<RectTransform, string> shownTexts = new Dictionary<RectTransform, string>();

        private void OnEnable()
        {
            // La fenêtre n'est active que menu ouvert : l'animation repart du début à chaque ouverture
            if (preview != null && frames.Length >= 6) StartCoroutine(Animate());
            Refresh();
        }

        private void Update() => Refresh();

        private IEnumerator Animate()
        {
            while (true)
            {
                int blinks = Random.Range(blinksBeforePushups.x, blinksBeforePushups.y + 1);
                for (int i = 0; i < blinks; i++)
                {
                    Show(0); yield return Wait(Random.Range(standDuration.x, standDuration.y));
                    Show(1); yield return Wait(blinkDuration);
                }
                Show(0); yield return Wait(Random.Range(standDuration.x, standDuration.y));

                Show(2); yield return Wait(transitionFrameDuration);   // se baisse
                Show(3); yield return Wait(transitionFrameDuration);
                int pushups = Random.Range(pushupCount.x, pushupCount.y + 1);
                for (int i = 0; i < pushups; i++)
                {
                    // une pompe = les 2 dernières images
                    Show(4); yield return Wait(pushupFrameDuration);
                    Show(5); yield return Wait(pushupFrameDuration);
                }
                Show(3); yield return Wait(transitionFrameDuration);   // se relève
                Show(2); yield return Wait(transitionFrameDuration);
            }
        }

        // Temps réel : l'animation tourne même si le jeu est ralenti
        private static WaitForSecondsRealtime Wait(float seconds) => new WaitForSecondsRealtime(seconds);

        private void Show(int frame)
        {
            if (frames[frame] != null) preview.sprite = frames[frame];
        }

        private void Refresh()
        {
            if (playerHealth == null || playerKi == null)
            {
                var player = GameObject.FindWithTag("Player");
                if (player == null) return;
                playerHealth = player.GetComponent<Health>();
                playerKi = player.GetComponent<PlayerKi>();
            }

            if (playerHealth != null)
            {
                SetFill(healthFill, playerHealth.Current / playerHealth.Max);
                SetText(healthText, $"{Mathf.CeilToInt(playerHealth.Current)}/{Mathf.CeilToInt(playerHealth.Max)}");
            }
            if (playerKi != null)
            {
                SetFill(kiFill, playerKi.Current / playerKi.Max);   // jauge de la forme en cours
                SetText(kiText, $"{Mathf.CeilToInt(playerKi.Current)}/{Mathf.CeilToInt(playerKi.Max)}");
            }
            // XP du niveau en cours (PlayerLevel) ; niveau max : barre pleine
            SetFill(xpFill, XpBarAnimation.Fill);   // remplissage animé, comme le HUD
            SetText(xpText, DBZ.Player.PlayerLevel.IsMax ? "MAX" : $"{Short(DBZ.Player.PlayerLevel.Xp)}/{Short(DBZ.Player.PlayerLevel.XpNeeded)}");
            SetText(levelText, DBZ.Player.PlayerLevel.Level.ToString(), levelColor);
        }

        // Remplissage au pixel entier (au moins 1 px tant qu'il reste quelque chose)
        private static void SetFill(UIImage fill, float ratio)
        {
            if (fill == null) return;
            float width = Mathf.Max(1f, fill.rectTransform.rect.width);
            int pixels = Mathf.FloorToInt(Mathf.Clamp01(ratio) * width);
            if (pixels == 0 && ratio > 0f) pixels = 1;
            fill.fillAmount = pixels / width;
        }

        // 9 caractères de place : au-delà de 9999, en milliers arrondis au-dessous (450K)
        private static string Short(int value) => value > 9999 ? $"{value / 1000}K" : value.ToString();

        // Texte aligné à droite sur le repère, une image par caractère (police font1)
        private void SetText(RectTransform anchor, string text) => SetText(anchor, text, textColor);

        private void SetText(RectTransform anchor, string text, Color color)
        {
            if (anchor == null || font == null) return;
            if (shownTexts.TryGetValue(anchor, out var shown) && shown == text) return;
            shownTexts[anchor] = text;

            if (!textImages.TryGetValue(anchor, out var images))
                textImages[anchor] = images = new List<UIImage>();
            while (images.Count < text.Length) images.Add(CreateChar(anchor, images.Count));

            float x = 0f;
            for (int i = text.Length - 1; i >= 0; i--)
            {
                char ch = text[i];
                Sprite sprite = font.Get(ch);
                var image = images[text.Length - 1 - i];
                image.enabled = sprite != null;
                if (i < text.Length - 1) x -= font.AdvanceOf(ch) - (sprite != null ? sprite.rect.width : 0f);   // espacement
                if (sprite == null) continue;
                x -= sprite.rect.width;
                image.sprite = sprite;
                image.color = color;
                image.rectTransform.sizeDelta = sprite.rect.size;
                image.rectTransform.anchoredPosition = new Vector2(x, 0f);
            }
            for (int i = text.Length; i < images.Count; i++) images[i].enabled = false;
        }

        private static UIImage CreateChar(RectTransform parent, int index)
        {
            var go = new GameObject($"Char{index}", typeof(RectTransform), typeof(UIImage));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            var image = go.GetComponent<UIImage>();
            image.raycastTarget = false;
            return image;
        }
    }
}

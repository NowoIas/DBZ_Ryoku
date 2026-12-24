using DBZ.Player;
using UnityEngine;
using UnityEngine.UI;

namespace DBZ.UI
{
    // Barre de rage (Gohan), posée sur le bord haut du cadre du HUD ; visible seulement si le perso a ce passif.
    // Dessinée au pixel dans une petite texture : cadre (doré, rouge pendant la rage), feu qui coule vers le bout,
    // flamme penchée au bout. Calculée plutôt qu'en planche : les zones de couleur s'étirent avec le remplissage.
    // Maquette d'origine : .claude/icones_competences/gohan_rage/maquette4.py
    [RequireComponent(typeof(RawImage))]
    public class RageBar : MonoBehaviour
    {
        [Tooltip("Cadre normal (Read/Write coché à l'import)")]
        [SerializeField] private Texture2D frameTexture;
        [Tooltip("Cadre pendant la rage (Read/Write coché à l'import)")]
        [SerializeField] private Texture2D enragedFrameTexture;
        [Tooltip("Flamme du bout : images côte à côte (Read/Write coché à l'import)")]
        [SerializeField] private Texture2D flameTexture;
        [Tooltip("Nombre d'images de la flamme")]
        [SerializeField, Min(1)] private int flameFrames = 6;
        [Tooltip("Place du feu dans le cadre : coin haut-gauche et taille (pixels)")]
        [SerializeField] private RectInt inside = new RectInt(3, 3, 52, 3);
        [Tooltip("Colonne de la flamme posée sur le dernier pixel rempli")]
        [SerializeField] private int flameAnchor = 3;
        [Tooltip("Remplissage minimum pour montrer la flamme (pixels)")]
        [SerializeField] private int flameMinPixels = 3;
        [Tooltip("Images par seconde du feu ; la flamme change toutes les 2 images")]
        [SerializeField, Min(1f)] private float framesPerSecond = 12.5f;
        [Tooltip("Vitesse à laquelle la barre rejoint sa valeur (barre entière par seconde)")]
        [SerializeField] private float fillSpeed = 1f;
        [Tooltip("Couleurs du feu : rouge sombre, rouge, rouge vif, orange, jaune, jaune pâle")]
        [SerializeField] private Color32[] fireColors =
        {
            new Color32(122, 10, 10, 255), new Color32(200, 20, 20, 255), new Color32(255, 58, 30, 255),
            new Color32(255, 138, 30, 255), new Color32(255, 210, 60, 255), new Color32(246, 240, 126, 255),
        };

        // Images d'une boucle du feu
        private const int LoopSteps = 12;
        // Longueur de la maquette pour laquelle les zones de couleur ont été dessinées
        private const float ZoneLength = 46f, ShortestZone = 16f;
        private const float Tau = 2f * Mathf.PI;

        private RawImage image;
        private Texture2D canvas;
        private Color32[] pixels;
        private Color32[] framePixels, enragedPixels, flamePixels;
        private float shownFill;
        private int drawnStep = -1, drawnLength = -1;
        private bool drawnEnraged;

        private void Awake()
        {
            image = GetComponent<RawImage>();
            image.raycastTarget = false;
            image.enabled = false;
            if (frameTexture == null || enragedFrameTexture == null || flameTexture == null || fireColors.Length < 6)
            {
                Debug.LogWarning("RageBar : images ou couleurs manquantes, barre de rage cachée");
                enabled = false;
                return;
            }
            framePixels = frameTexture.GetPixels32();
            enragedPixels = enragedFrameTexture.GetPixels32();
            flamePixels = flameTexture.GetPixels32();
            var size = image.rectTransform.sizeDelta;
            canvas = new Texture2D((int)size.x, (int)size.y, TextureFormat.RGBA32, false)
            {
                name = "RageBar", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp,
            };
            pixels = new Color32[canvas.width * canvas.height];
            image.texture = canvas;
        }

        private void OnDestroy()
        {
            if (canvas != null)
                Destroy(canvas);
        }

        private void LateUpdate()
        {
            if (image.enabled != PlayerRage.IsActive)
            {
                image.enabled = PlayerRage.IsActive;
                shownFill = PlayerRage.Fill;   // changement de perso ou de scène : pas de remplissage animé
            }
            if (!image.enabled)
                return;

            shownFill = Mathf.MoveTowards(shownFill, PlayerRage.Fill, fillSpeed * Time.deltaTime);
            int step = Mathf.FloorToInt(Time.time * framesPerSecond) % (LoopSteps * flameFrames);
            int length = Mathf.RoundToInt(inside.width * shownFill);
            bool enraged = PlayerRage.IsEnraged;
            if (step == drawnStep && length == drawnLength && enraged == drawnEnraged)
                return;
            drawnStep = step;
            drawnLength = length;
            drawnEnraged = enraged;
            Draw(step, length, enraged);
        }

        // Le cadre occupe le bas de la texture ; la flamme dépasse au-dessus
        private void Draw(int step, int length, bool enraged)
        {
            System.Array.Clear(pixels, 0, pixels.Length);
            Color32[] frame = enraged ? enragedPixels : framePixels;
            int frameWidth = frameTexture.width, frameHeight = frameTexture.height;
            for (int y = 0; y < frameHeight; y++)
                for (int x = 0; x < frameWidth; x++)
                    pixels[y * canvas.width + x] = frame[y * frameWidth + x];

            // Bas du feu, compté depuis le bas de la texture
            int bottom = frameHeight - inside.y - inside.height;
            float loop = (step % LoopSteps) / (float)LoopSteps;
            for (int x = 0; x < length; x++)
                for (int row = 0; row < inside.height; row++)
                    pixels[(bottom + inside.height - 1 - row) * canvas.width + inside.x + x] = Fire(length - 1 - x, row, loop, length);

            if (length >= flameMinPixels)
                DrawFlame(step / 2 % flameFrames, inside.x + length - 1 - flameAnchor, bottom);
            canvas.SetPixels32(pixels);
            canvas.Apply(false);
        }

        private void DrawFlame(int frame, int left, int bottom)
        {
            int width = flameTexture.width / flameFrames;
            for (int y = 0; y < flameTexture.height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    Color32 c = flamePixels[y * flameTexture.width + frame * width + x];
                    int px = left + x, py = bottom + y;
                    if (c.a == 0 || px < inside.x || px >= canvas.width || py >= canvas.height)
                        continue;
                    // À la hauteur du feu, rien ne mord sur le bord droit du cadre
                    if (y < inside.height && px >= inside.xMax)
                        continue;
                    pixels[py * canvas.width + px] = c;
                }
            }
        }

        // distance = pixels depuis le bout. Bout jaune pâle, puis filament jaune qui serpente dans le rouge,
        // éteint vers la gauche dans le rouge sombre (modèle de l'util.)
        private Color32 Fire(int distance, int row, float loop, int length)
        {
            float zone = distance * ZoneLength / Mathf.Max(length, ShortestZone);
            if (zone < 9f)
                return fireColors[Mathf.Sin(Tau * (distance / 6f + row * 0.35f + loop)) > 0.75f ? 4 : 5];

            float offset = Mathf.Abs(row - (1f + 1.15f * Mathf.Sin(Tau * (distance / 14f + loop))));
            float strength = zone < 30f ? 1f : zone > 38f ? 0f : 0.6f;
            float wider = zone < 18f ? 1f : 0f;
            if (strength > 0f && offset < 0.55f * strength + 0.35f * wider)
                return fireColors[zone < 22f && offset < 0.4f ? 5 : 4];
            if (strength > 0f && offset < strength + 0.3f * wider)
                return fireColors[3];

            float spots = Mathf.Sin(Tau * (distance / 9f - row * 0.28f + loop))
                + 0.6f * Mathf.Sin(Tau * (distance / 5f + row * 0.4f + 2f * loop));
            if (zone < 26f)
                return fireColors[spots > -0.9f ? 2 : 1];
            if (zone < 35f)
                return fireColors[spots > 0.75f ? 2 : 1];
            return fireColors[spots > 0.7f ? 1 : 0];
        }
    }
}

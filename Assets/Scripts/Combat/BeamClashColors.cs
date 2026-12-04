using System.Collections.Generic;
using UnityEngine;

namespace DBZ.Combat
{
    // Couleurs des boules du duel de rayons : les images d'origine sont celles du Kamehameha. Pour un autre rayon,
    // chaque pixel garde sa clarté, prend la teinte du rayon et une saturation multipliée (le blanc reste blanc)
    public static class BeamClashColors
    {
        // Images teintées, créées une fois par (image, teinte, saturation)
        private static readonly Dictionary<(Sprite, float, float, float), Sprite> Cache = new Dictionary<(Sprite, float, float, float), Sprite>();

        // Domain Reload désactivé : vidé à chaque lancement du mode Play
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Cache.Clear();
        }

        // Teinte < 0 : couleur d'origine. paleness (0-1) : mélange vers le blanc après la teinte (côté Buu plus pâle)
        public static Color32 Tint(Color32 c, float hue, float saturation, float paleness = 0f)
        {
            if ((hue < 0f && paleness <= 0f) || c.a == 0)
                return c;
            Color o = c;
            if (hue >= 0f)
            {
                Color.RGBToHSV(c, out _, out float s, out float v);
                o = Color.HSVToRGB(Mathf.Repeat(hue, 360f) / 360f, Mathf.Min(1f, s * saturation), v);
            }
            if (paleness > 0f)
                o = Color.Lerp(o, Color.white, Mathf.Clamp01(paleness));
            return new Color32((byte)Mathf.RoundToInt(o.r * 255f), (byte)Mathf.RoundToInt(o.g * 255f),
                (byte)Mathf.RoundToInt(o.b * 255f), c.a);
        }

        // Pixels de l'image (planche en Read/Write), rangée du bas d'abord
        public static Color32[] Pixels(Sprite sprite)
        {
            Rect r = sprite.textureRect;
            Color[] src = sprite.texture.GetPixels((int)r.x, (int)r.y, (int)r.width, (int)r.height);
            var pixels = new Color32[src.Length];
            for (int i = 0; i < src.Length; i++)
                pixels[i] = src[i];
            return pixels;
        }

        // Nouvelle texture au pixel près, même taille et même pivot que l'image d'origine
        public static Sprite CreateSprite(Sprite source, out Texture2D texture)
        {
            Rect r = source.textureRect;
            texture = new Texture2D((int)r.width, (int)r.height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
            };
            Vector2 pivot = new Vector2(source.pivot.x / r.width, source.pivot.y / r.height);
            return Sprite.Create(texture, new Rect(0f, 0f, r.width, r.height), pivot, source.pixelsPerUnit, 0, SpriteMeshType.FullRect);
        }

        public static Sprite Tinted(Sprite sprite, float hue, float saturation, float paleness = 0f)
        {
            if (sprite == null || (hue < 0f && paleness <= 0f))
                return sprite;
            var key = (sprite, hue, saturation, paleness);
            if (Cache.TryGetValue(key, out var cached) && cached != null)
                return cached;
            Color32[] pixels = Pixels(sprite);
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = Tint(pixels[i], hue, saturation, paleness);
            Sprite tinted = CreateSprite(sprite, out var texture);
            texture.SetPixels32(pixels);
            texture.Apply();
            tinted.name = sprite.name + "_teinte";
            Cache[key] = tinted;
            return tinted;
        }
    }
}

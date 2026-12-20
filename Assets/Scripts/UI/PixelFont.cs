using System.Collections.Generic;
using UnityEngine;

namespace DBZ.UI
{
    // Police pixel art (Create > DBZ > Pixel Font) : une image par caractère, de même chasse,
    // ou proportionnelle (largeur de chaque image + espacement ; font1 de l'util., 2026-12-17).
    // Un caractère absent (minuscule, lettre accentuée) est ramené à sa majuscule simple.
    [CreateAssetMenu(menuName = "DBZ/Pixel Font", fileName = "PixelFont")]
    public class PixelFont : ScriptableObject
    {
        [Tooltip("Caractères disponibles, dans l'ordre des images")]
        [SerializeField] private string characters = "";
        [SerializeField] private Sprite[] glyphs = new Sprite[0];
        [Tooltip("Pixels d'un caractère au suivant")]
        [SerializeField] private int advance = 4;
        [Tooltip("Coché : chaque caractère avance de la largeur de son image + spacing (police proportionnelle)")]
        [SerializeField] private bool proportional;
        [Tooltip("Police proportionnelle : pixels vides entre deux caractères")]
        [SerializeField] private int spacing = 1;
        [Tooltip("Police proportionnelle : largeur d'une espace (ou d'un caractère absent)")]
        [SerializeField] private int spaceWidth = 3;
        [Tooltip("Pixels d'une ligne à la suivante")]
        [SerializeField] private int lineHeight = 7;

        private Dictionary<char, Sprite> map;

        public int Advance => advance;
        public bool IsProportional => proportional;
        public int LineHeight => lineHeight;

        public static char Normalize(char ch)
        {
            ch = char.ToUpperInvariant(ch);
            switch (ch)
            {
                case 'À': case 'Â': case 'Ä': return 'A';
                case 'É': case 'È': case 'Ê': case 'Ë': return 'E';
                case 'Î': case 'Ï': return 'I';
                case 'Ô': case 'Ö': return 'O';
                case 'Ù': case 'Û': case 'Ü': return 'U';
                case 'Ç': return 'C';
                case '’': return '\'';
                default: return ch;
            }
        }

        // null = espace ou caractère absent (laissé vide)
        public Sprite Get(char ch)
        {
            if (map == null)
            {
                map = new Dictionary<char, Sprite>();
                for (int i = 0; i < characters.Length && i < glyphs.Length; i++) map[characters[i]] = glyphs[i];
            }
            // Le caractère lui-même s'il existe (police du chat : minuscules, accents), sinon sa majuscule simple
            if (map.TryGetValue(ch, out var own)) return own;
            return map.TryGetValue(Normalize(ch), out var sprite) ? sprite : null;
        }

        // Pixels d'un caractère au suivant
        public int AdvanceOf(char ch)
        {
            if (!proportional) return advance;
            var sprite = Get(ch);
            return (sprite != null ? Mathf.RoundToInt(sprite.rect.width) : spaceWidth) + spacing;
        }

        // Largeur dessinée d'une ligne (sans l'ombre / l'espacement final)
        public int Width(string line)
        {
            if (string.IsNullOrEmpty(line)) return 0;
            if (!proportional) return line.Length * advance - 1;
            int width = 0;
            foreach (char ch in line) width += AdvanceOf(ch);
            return width - spacing;
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace DBZ.UI
{
    // Textes des compétences (nom, description) lus dans Assets/Data/competences.yaml (fichier modifiable à la main).
    // YAML simplifié : lignes « clé: valeur », blocs par retrait (2 espaces), « # » = commentaire.
    // Recherche : <personnage>.<case>.<champ>, sinon Defaut.<case>.<champ>
    public static class SkillTexts
    {
        private static Dictionary<string, string> values;
        private static TextAsset source;

        public static void Load(TextAsset file)
        {
            if (file == source && values != null) return;
            source = file;
            values = new Dictionary<string, string>();
            if (file == null) return;

            var path = new List<(int indent, string key)>();
            foreach (var rawLine in file.text.Split('\n'))
            {
                string line = rawLine.TrimEnd('\r');
                string trimmed = line.TrimStart();
                if (trimmed.Length == 0 || trimmed.StartsWith("#")) continue;
                int indent = line.Length - trimmed.Length;
                int colon = trimmed.IndexOf(':');
                if (colon <= 0) continue;
                string key = trimmed.Substring(0, colon).Trim();
                string value = trimmed.Substring(colon + 1).Trim();
                while (path.Count > 0 && path[path.Count - 1].indent >= indent) path.RemoveAt(path.Count - 1);
                path.Add((indent, key));
                if (value.Length == 0) continue;   // début d'un bloc
                if (value.Length >= 2 && (value[0] == '"' || value[0] == '\'') && value[value.Length - 1] == value[0])
                    value = value.Substring(1, value.Length - 2);
                var full = new System.Text.StringBuilder();
                foreach (var part in path)
                {
                    if (full.Length > 0) full.Append('.');
                    full.Append(part.key);
                }
                values[full.ToString()] = value;
            }
        }

        public static string Get(string character, string slot, string field)
        {
            if (values == null) return "";
            if (!string.IsNullOrEmpty(character) && values.TryGetValue($"{character}.{slot}.{field}", out var own)) return own;
            return values.TryGetValue($"Defaut.{slot}.{field}", out var fallback) ? fallback : "";
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            values = null;
            source = null;
        }
    }
}

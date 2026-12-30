using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using DBZ.Items;
using UnityEditor;
using UnityEngine;

namespace DBZ.EditorTools
{
    // Menu DBZ > Importer les objets : crée ou met à jour une fiche ItemData par ligne de Assets/Data/objets.csv
    // (exporté du classeur d'équilibrage par docs/local/equilibrage/exporter_objets.py).
    // Une fiche existante est modifiée sur place : elle garde son identité, donc les inventaires et prefabs qui l'utilisent.
    // La description n'est jamais touchée (écrite à la main) ; une fiche absente du fichier est signalée, jamais supprimée.
    // Refait aussi la liste d'objets de la table de butin (Assets/Data/LootTable.asset).
    // Éditeur seulement (dossier Editor).
    public static class ItemImporter
    {
        private const string CsvPath = "Assets/Data/objets.csv";
        private const string ItemsFolder = "Assets/Items";
        private const string SpritesFolder = "Assets/Sprites/Items";
        private const string LootTablePath = "Assets/Data/LootTable.asset";
        private const string EliteSource = "drop d'élite";
        private const string Header = "cle;dossier;nom;type;rarete;palier;niveau;force;ki;endurance;vitesse;achat;revente;source;effet;declencheur;valeur;degats_tick;duree";

        [MenuItem("DBZ/Importer les objets")]
        private static void ImportFromMenu()
        {
            EditorUtility.DisplayDialog("Importer les objets", Import(), "OK");
        }

        private class Row
        {
            public string assetPath;
            public Action<ItemData> apply;
        }

        // Renvoie le bilan (aussi écrit dans la console). Rien n'est modifié si une seule ligne est fausse.
        public static string Import()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Report("Jeu en cours : arrête Play avant d'importer.", true);
            if (!File.Exists(CsvPath)) return Report("Introuvable : " + CsvPath, true);

            var lines = File.ReadAllLines(CsvPath);
            if (lines.Length < 2 || lines[0] != Header) return Report("Colonnes inattendues dans " + CsvPath, true);

            var rows = new List<Row>();
            var errors = new List<string>();
            var paths = new HashSet<string>();
            for (int i = 1; i < lines.Length; i++)
            {
                if (lines[i].Length == 0) continue;
                try
                {
                    var row = Parse(lines[i].Split(';'));
                    if (!paths.Add(row.assetPath)) throw new FormatException("objet en double");
                    rows.Add(row);
                }
                catch (Exception e)
                {
                    errors.Add($"ligne {i + 1} : {e.Message}");
                }
            }
            if (errors.Count > 0) return Report("Rien d'importé, lignes fausses :\n" + string.Join("\n", errors), true);

            int created = 0, updated = 0, unchanged = 0;
            foreach (var row in rows) EnsureFolder(Path.GetDirectoryName(row.assetPath).Replace('\\', '/'));
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var row in rows)
                {
                    var item = AssetDatabase.LoadAssetAtPath<ItemData>(row.assetPath);
                    if (item == null)
                    {
                        item = ScriptableObject.CreateInstance<ItemData>();
                        row.apply(item);
                        AssetDatabase.CreateAsset(item, row.assetPath);
                        created++;
                        continue;
                    }
                    string before = EditorJsonUtility.ToJson(item);
                    row.apply(item);
                    if (EditorJsonUtility.ToJson(item) == before)
                    {
                        unchanged++;
                        continue;
                    }
                    EditorUtility.SetDirty(item);
                    AssetDatabase.SaveAssetIfDirty(item);
                    updated++;
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }

            // Fiches des dossiers importés qui ne sont plus dans le fichier (objet retiré ou renommé dans le classeur)
            var orphans = new List<string>();
            var folders = new HashSet<string>();
            foreach (var path in paths) folders.Add(Path.GetDirectoryName(path).Replace('\\', '/'));
            foreach (var guid in AssetDatabase.FindAssets("t:ItemData", new List<string>(folders).ToArray()))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!paths.Contains(path)) orphans.Add(path);
            }

            string loot = UpdateLootTable(paths);

            string report = $"{rows.Count} objets : {created} créés, {updated} mis à jour, {unchanged} inchangés.";
            if (orphans.Count > 0) report += $"\n{orphans.Count} fiche(s) absente(s) du fichier, gardée(s) :\n" + string.Join("\n", orphans);
            report += "\n" + loot;
            return Report(report, orphans.Count > 0);
        }

        // Refait les listes d'objets de la table de butin (les chances réglées dessus sont gardées)
        private static string UpdateLootTable(HashSet<string> paths)
        {
            var table = AssetDatabase.LoadAssetAtPath<LootTable>(LootTablePath);
            if (table == null)
            {
                table = ScriptableObject.CreateInstance<LootTable>();
                AssetDatabase.CreateAsset(table, LootTablePath);
            }
            var elite = new List<LootTable.Entry>();
            var legendary = new List<LootTable.Entry>();
            var sorted = new List<string>(paths);
            sorted.Sort(StringComparer.Ordinal);
            foreach (var path in sorted)
            {
                var item = AssetDatabase.LoadAssetAtPath<ItemData>(path);
                if (item.rarity == ItemData.Rarity.Legendaire) legendary.Add(NewEntry(item));
                // Les Potalas viennent d'une quête : leur provenance ne cite pas les élites
                else if (item.source.Contains(EliteSource)) elite.Add(NewEntry(item));
            }
            table.SetItems(elite, legendary);
            EditorUtility.SetDirty(table);
            AssetDatabase.SaveAssetIfDirty(table);
            return $"Table de butin : {elite.Count} objets d'élite, {legendary.Count} légendaires.";
        }

        // Partie dessinée lue dans le fichier PNG : la texture importée n'est pas lisible par le code
        private static LootTable.Entry NewEntry(ItemData item)
        {
            var texture = new Texture2D(2, 2);
            texture.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(item.icon)));
            var pixels = texture.GetPixels32();
            int minX = texture.width, minY = texture.height, maxX = -1, maxY = -1;
            for (int i = 0; i < pixels.Length; i++)
            {
                if (pixels[i].a == 0) continue;
                int x = i % texture.width, y = i / texture.width;
                minX = Math.Min(minX, x); maxX = Math.Max(maxX, x);
                minY = Math.Min(minY, y); maxY = Math.Max(maxY, y);
            }
            UnityEngine.Object.DestroyImmediate(texture);
            return new LootTable.Entry { item = item, visible = new RectInt(minX, minY, maxX - minX + 1, maxY - minY + 1) };
        }

        private static Row Parse(string[] c)
        {
            if (c.Length != Header.Split(';').Length) throw new FormatException("nombre de colonnes");
            string spritePath = $"{SpritesFolder}/{c[1]}/{c[0]}.png";
            var icon = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            if (icon == null) throw new FormatException("image introuvable " + spritePath);
            var kind = ToEnum<ItemData.Kind>(c[3]);
            var rarity = ToEnum<ItemData.Rarity>(c[4]);
            int tier = ToInt(c[5]), level = ToInt(c[6]);
            int force = ToInt(c[7]), ki = ToInt(c[8]), endurance = ToInt(c[9]), speed = ToInt(c[10]);
            int buy = ToInt(c[11]), sell = ToInt(c[12]);
            var effect = ToEnum<ItemData.Effect>(c[14]);
            var trigger = ToEnum<ItemData.Trigger>(c[15]);
            float value = ToFloat(c[16]), tick = ToFloat(c[17]), duration = ToFloat(c[18]);

            return new Row
            {
                assetPath = $"{ItemsFolder}/{c[1]}/{c[0]}.asset",
                apply = item =>
                {
                    item.displayName = c[2];
                    item.icon = icon;
                    item.equippable = true;
                    item.kind = kind;
                    item.rarity = rarity;
                    item.tier = tier;
                    item.requiredLevel = level;
                    item.force = force;
                    item.ki = ki;
                    item.endurance = endurance;
                    item.speed = speed;
                    item.buyPrice = buy;
                    item.sellPrice = sell;
                    item.source = c[13];
                    item.effect = effect;
                    item.trigger = trigger;
                    item.effectValue = value;
                    item.effectTickDamage = tick;
                    item.effectDuration = duration;
                }
            };
        }

        private static T ToEnum<T>(string text) where T : struct
        {
            // TryParse accepte aussi un numéro : on exige un nom connu
            if (Enum.TryParse(text, out T value) && Enum.IsDefined(typeof(T), text)) return value;
            throw new FormatException($"{typeof(T).Name} inconnu « {text} »");
        }

        // Point décimal du fichier, quelle que soit la langue de Windows
        private static int ToInt(string text) => int.Parse(text, NumberStyles.Integer, CultureInfo.InvariantCulture);
        private static float ToFloat(string text) => float.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture);

        private static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;
            AssetDatabase.CreateFolder(Path.GetDirectoryName(folder).Replace('\\', '/'), Path.GetFileName(folder));
        }

        private static string Report(string message, bool warning)
        {
            if (warning) Debug.LogWarning("[Import des objets] " + message);
            else Debug.Log("[Import des objets] " + message);
            return message;
        }
    }
}

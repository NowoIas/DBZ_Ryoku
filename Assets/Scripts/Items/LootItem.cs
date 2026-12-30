using System.Collections.Generic;
using DBZ.UI;
using DBZ.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace DBZ.Items
{
    // Objet d'équipement posé au sol (ItemDrop) : saute en cloche depuis l'ennemi comme les zénis, attend sur sa case
    // avec une ombre et une lueur de la couleur de sa rareté, puis entre dans l'inventaire quand Goku arrive dessus.
    // Rare, donc simplement créé et détruit (pas de réserve comme les pièces).
    // Le SortingGroup garde lueur, ombre et objet ensemble : ils ne prennent qu'un rang d'affichage.
    [RequireComponent(typeof(SortingGroup))]
    public class LootItem : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer icon;
        [SerializeField] private SpriteRenderer shadow;
        [SerializeField] private SpriteRenderer glow;

        [Header("Au sol")]
        [Tooltip("Durée de vie d'un objet non ramassé, en secondes")]
        [SerializeField] private float lifetime = 60f;
        [Tooltip("L'objet clignote pendant ces dernières secondes avant de disparaître")]
        [SerializeField] private float blinkDuration = 5f;
        [SerializeField] private float blinkInterval = 0.1f;

        [Header("Ombre (même dessin que celle des zénis)")]
        [Tooltip("Bas de l'ombre, en pixels depuis le centre de la case (zénis : -10)")]
        [SerializeField] private int shadowBottomPixels = -10;
        [Tooltip("Bas de l'objet au-dessus du bas de l'ombre, en pixels (zénis : 2)")]
        [SerializeField] private int iconAboveShadowPixels = 2;
        [Tooltip("Largeur de l'ombre par rapport à celle de l'objet (zénis : 10 px sur 15)")]
        [SerializeField] private float shadowWidthRatio = 0.67f;
        [Tooltip("Largeur minimale et maximale de l'ombre, en pixels")]
        [SerializeField] private Vector2Int shadowWidthLimits = new Vector2Int(6, 18);

        [Header("Lueur (teintée selon la rareté)")]
        [Tooltip("Images de la lueur, de la plus petite à la plus grande : jouées en aller-retour")]
        [SerializeField] private Sprite[] glowFrames;
        [SerializeField] private float glowFramesPerSecond = 4f;

        [Header("Chute depuis l'ennemi")]
        [SerializeField] private float flightDuration = 0.45f;
        [Tooltip("Hauteur du haut de la cloche, en pixels")]
        [SerializeField] private float arcHeightPixels = 20f;
        [SerializeField] private float bounceHeightPixels = 4f;
        [SerializeField] private float bounceDuration = 0.12f;
        [Tooltip("Pendant le saut : au-dessus des personnages (calque player, rang des impacts)")]
        [SerializeField] private int flightSortingRank = 2;

        [Header("Affichage (comme les zénis)")]
        [SerializeField] private string groundSortingLayer = "background";
        [SerializeField] private int groundSortingOrder = 11;
        [SerializeField] private string upperSortingLayer = "player";

        private const float PixelsPerUnit = 32f;

        // Objets posés, par case (x, y, niveau de hauteur)
        private static readonly Dictionary<Vector3Int, List<LootItem>> itemsByCell = new Dictionary<Vector3Int, List<LootItem>>();

        private enum Phase { Flying, Bouncing, Resting }

        private ItemData item;
        private RectInt visible;
        private Vector3Int cellKey;
        private Phase phase;
        private float phaseTime;
        private float age;
        private Vector3 start;
        private Vector3 end;
        private Vector3 iconRest;
        private Vector3 glowRest;

        public ItemData Item => item;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => itemsByCell.Clear();

        public static bool IsAt(Vector3Int cell) => itemsByCell.ContainsKey(cell);

        public static LootItem Spawn(LootItem prefab, LootTable.Entry entry, Vector3Int cell, Vector3 from)
        {
            var loot = Instantiate(prefab, from, Quaternion.identity);
            loot.Setup(entry, cell, from);
            return loot;
        }

        // Goku arrive sur cette case : il ramasse tous les objets qui y sont, à ce niveau
        public static void CollectAt(Vector3Int cell)
        {
            if (!itemsByCell.TryGetValue(cell, out var items))
                return;
            itemsByCell.Remove(cell);
            foreach (var loot in items)
            {
                Inventory.Add(loot.item);
                PickupPopup.ShowItem(loot.item, loot.visible);
                Destroy(loot.gameObject);
            }
        }

        private void Setup(LootTable.Entry entry, Vector3Int cell, Vector3 from)
        {
            item = entry.item;
            cellKey = cell;
            start = from;
            end = new Vector3(cell.x + 0.5f, cell.y + 0.5f, 0f);

            // Les images ont des bords vides différents : on cale la partie dessinée, centrée, juste au-dessus de l'ombre
            visible = entry.visible;
            int iconBottom = shadowBottomPixels + iconAboveShadowPixels;
            Vector2 pivot = item.icon.pivot;
            iconRest = new Vector3(pivot.x - visible.x - (visible.width + 1) / 2, iconBottom + pivot.y - visible.y, 0f) / PixelsPerUnit;
            glowRest = new Vector3(0f, iconBottom + visible.height / 2, 0f) / PixelsPerUnit;
            icon.sprite = item.icon;

            // Largeur paire : l'ombre reste centrée sur la grille de pixels
            int width = Mathf.Clamp(Mathf.RoundToInt(visible.width * shadowWidthRatio / 2f) * 2, shadowWidthLimits.x, shadowWidthLimits.y);
            shadow.size = new Vector2(width / PixelsPerUnit, shadow.sprite.rect.height / PixelsPerUnit);
            shadow.transform.localPosition = new Vector3(0f, shadowBottomPixels / PixelsPerUnit, 0f);

            // La transparence réglée dans le prefab est gardée
            Color tint = ItemData.RarityColor(item.rarity);
            tint.a = glow.color.a;
            glow.color = tint;

            SetSorting(upperSortingLayer, cell.z * LevelMap.SortingOrdersPerLevel + flightSortingRank);
            phase = Phase.Flying;
            Place(start, 0f);
        }

        private void Update()
        {
            AnimateGlow();
            phaseTime += Time.deltaTime;
            switch (phase)
            {
                case Phase.Flying:
                {
                    // L'ombre suit le sol, seul l'objet monte
                    float t = flightDuration > 0f ? Mathf.Clamp01(phaseTime / flightDuration) : 1f;
                    Place(Vector3.Lerp(start, end, t), Arc(arcHeightPixels, t));
                    if (t >= 1f) Land();
                    break;
                }
                case Phase.Bouncing:
                {
                    float t = bounceDuration > 0f ? Mathf.Clamp01(phaseTime / bounceDuration) : 1f;
                    Place(end, Arc(bounceHeightPixels, t));
                    if (t >= 1f) phase = Phase.Resting;
                    break;
                }
            }
            if (phase != Phase.Flying) UpdateLifetime();
        }

        private static float Arc(float height, float t) => 4f * height * t * (1f - t);

        // Positions arrondies au pixel
        private void Place(Vector3 ground, float heightPixels)
        {
            transform.position = new Vector3(Mathf.Round(ground.x * PixelsPerUnit), Mathf.Round(ground.y * PixelsPerUnit), 0f) / PixelsPerUnit;
            Vector3 up = Vector3.up * (Mathf.Round(heightPixels) / PixelsPerUnit);
            icon.transform.localPosition = iconRest + up;
            glow.transform.localPosition = glowRest + up;
        }

        // Posé : rangé dans sa case (ramassable), compte à rebours de disparition lancé
        private void Land()
        {
            phase = Phase.Bouncing;
            phaseTime = 0f;
            if (cellKey.z == 0) SetSorting(groundSortingLayer, groundSortingOrder);
            else SetSorting(upperSortingLayer, cellKey.z * LevelMap.SortingOrdersPerLevel);

            if (!itemsByCell.TryGetValue(cellKey, out var list))
                itemsByCell[cellKey] = list = new List<LootItem>(1);
            list.Add(this);

            // Goku déjà arrêté sur cette case : il le ramasse tout de suite (en vol, il passe au-dessus)
            var playerObject = GameObject.FindWithTag("Player");
            if (playerObject != null && playerObject.TryGetComponent(out PlayerController player) && player.Level == cellKey.z)
            {
                Vector3 occupied = player.OccupiedCell;
                if (Mathf.FloorToInt(occupied.x) == cellKey.x && Mathf.FloorToInt(occupied.y) == cellKey.y)
                    CollectAt(cellKey);
            }
        }

        private void UpdateLifetime()
        {
            age += Time.deltaTime;
            if (age >= lifetime)
            {
                Destroy(gameObject);
                return;
            }
            float blinkStart = lifetime - blinkDuration;
            bool visible = age < blinkStart || (int)((age - blinkStart) / blinkInterval) % 2 == 0;
            icon.enabled = shadow.enabled = glow.enabled = visible;
        }

        private void AnimateGlow()
        {
            if (glowFrames == null || glowFrames.Length == 0) return;
            int last = glowFrames.Length - 1;
            glow.sprite = glowFrames[last == 0 ? 0 : (int)Mathf.PingPong(Mathf.Floor(Time.time * glowFramesPerSecond), last)];
        }

        private void SetSorting(string layer, int order)
        {
            var group = GetComponent<SortingGroup>();
            group.sortingLayerName = layer;
            group.sortingOrder = order;
        }

        // Expiré, ramassé ou détruit avec sa scène
        private void OnDestroy()
        {
            if (!itemsByCell.TryGetValue(cellKey, out var list)) return;
            list.Remove(this);
            if (list.Count == 0) itemsByCell.Remove(cellKey);
        }
    }
}

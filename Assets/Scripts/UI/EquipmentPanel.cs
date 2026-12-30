using System.Collections.Generic;
using DBZ.Items;
using UnityEngine;
using RectMask2D = UnityEngine.UI.RectMask2D;
using UIImage = UnityEngine.UI.Image;

namespace DBZ.UI
{
    // Cases d'équipement de la fenêtre PERSONNAGE : affiche les objets portés (Equipment).
    // Une case par type (casque, plastron, bottes à gauche ; arme, accessoire à droite) ;
    // case vide = silhouette grise du type.
    // Les cadres des cases sont dessinés dans l'image de la fenêtre ; ici, une zone de clic / de dépôt et l'icône.
    public class EquipmentPanel : MonoBehaviour
    {
        [Tooltip("Coin haut-gauche de chaque case (px depuis le coin haut-gauche de la fenêtre), dans l'ordre des cases")]
        [SerializeField] private Vector2Int[] slotPositions =
        {
            new Vector2Int(15, 36), new Vector2Int(15, 76), new Vector2Int(15, 116),
            new Vector2Int(163, 56), new Vector2Int(163, 96),
        };
        [SerializeField] private Vector2Int slotSize = new Vector2Int(32, 32);
        [Tooltip("Silhouette grise de chaque case vide, dans l'ordre des cases (centrée)")]
        [SerializeField] private Sprite[] emptySprites = new Sprite[Equipment.SlotCount];

        [Tooltip("Fonds de couleur derrière les objets portés, selon la rareté")]
        [SerializeField] private RarityBackgrounds rarityBackgrounds;
        [Tooltip("Partie visible du fond dans la case (px depuis son coin haut-gauche) : l'intérieur du cadre doré")]
        [SerializeField] private RectInt backgroundArea = new RectInt(3, 2, 27, 26);
        [Tooltip("Cadre doré redessiné par-dessus l'objet porté (même dessin que dans l'image de la fenêtre)")]
        [SerializeField] private Sprite frameSprite;

        private readonly List<UIImage> backgrounds = new List<UIImage>();
        private readonly List<UIImage> icons = new List<UIImage>();
        private readonly List<UIImage> frames = new List<UIImage>();
        private readonly List<UIImage> empties = new List<UIImage>();

        private void Awake()
        {
            for (int i = 0; i < slotPositions.Length && i < Equipment.SlotCount; i++)
            {
                // Fond créé avant la case (et non en enfant) : dessiné derrière l'icône.
                // Coupé à l'intérieur du cadre, sinon il déborderait autour du doré.
                var area = new GameObject($"RarityArea{i}", typeof(RectTransform), typeof(RectMask2D));
                var ar = (RectTransform)area.transform;
                ar.SetParent(transform, false);
                ar.anchorMin = ar.anchorMax = new Vector2(0f, 1f);
                ar.pivot = new Vector2(0f, 1f);
                ar.anchoredPosition = new Vector2(slotPositions[i].x + backgroundArea.x, -(slotPositions[i].y + backgroundArea.y));
                ar.sizeDelta = backgroundArea.size;
                var bg = new GameObject($"RarityBackground{i}", typeof(RectTransform), typeof(UIImage));
                var br = (RectTransform)bg.transform;
                br.SetParent(ar, false);
                br.anchorMin = br.anchorMax = new Vector2(0f, 1f);
                br.pivot = new Vector2(0f, 1f);
                br.anchoredPosition = new Vector2(-backgroundArea.x, backgroundArea.y);   // fond calé sur la case entière
                br.sizeDelta = slotSize;
                var background = bg.GetComponent<UIImage>();
                background.raycastTarget = false;
                background.enabled = false;
                backgrounds.Add(background);

                var go = new GameObject($"EquipSlot{i}", typeof(RectTransform), typeof(UIImage));
                var r = (RectTransform)go.transform;
                r.SetParent(transform, false);
                r.anchorMin = r.anchorMax = new Vector2(0f, 1f);
                r.pivot = new Vector2(0f, 1f);
                r.anchoredPosition = new Vector2(slotPositions[i].x, -slotPositions[i].y);
                r.sizeDelta = slotSize;
                var image = go.GetComponent<UIImage>();
                image.raycastTarget = true;   // zone de clic / de dépôt, même vide
                image.color = Color.clear;
                go.AddComponent<EquipmentSlot>().Index = i;
                icons.Add(image);

                // Silhouette centrée au pixel près, sous la zone de clic
                var emptySprite = i < emptySprites.Length ? emptySprites[i] : null;
                var eg = new GameObject("Empty", typeof(RectTransform), typeof(UIImage));
                var er = (RectTransform)eg.transform;
                er.SetParent(r, false);
                er.anchorMin = er.anchorMax = new Vector2(0f, 1f);
                er.pivot = new Vector2(0f, 1f);
                var emptySize = emptySprite != null ? Vector2Int.RoundToInt(emptySprite.rect.size) : Vector2Int.zero;
                er.sizeDelta = emptySize;
                er.anchoredPosition = new Vector2((slotSize.x - emptySize.x) / 2, -((slotSize.y - emptySize.y) / 2));
                var empty = eg.GetComponent<UIImage>();
                empty.sprite = emptySprite;
                empty.raycastTarget = false;
                empties.Add(empty);

                // Cadre créé après la case : dessiné devant l'icône
                var fg = new GameObject($"Frame{i}", typeof(RectTransform), typeof(UIImage));
                var fr = (RectTransform)fg.transform;
                fr.SetParent(transform, false);
                fr.anchorMin = fr.anchorMax = new Vector2(0f, 1f);
                fr.pivot = new Vector2(0f, 1f);
                fr.anchoredPosition = r.anchoredPosition;
                fr.sizeDelta = slotSize;
                var frame = fg.GetComponent<UIImage>();
                frame.sprite = frameSprite;
                frame.raycastTarget = false;   // laisse passer clics et dépôts vers la case
                frame.enabled = false;
                frames.Add(frame);
            }
        }

        private void OnEnable()
        {
            Equipment.Changed += Refresh;
            Refresh();
        }

        private void OnDisable() => Equipment.Changed -= Refresh;

        private void Refresh()
        {
            for (int i = 0; i < icons.Count; i++)
            {
                var item = Equipment.Get(i);
                icons[i].sprite = item != null ? item.icon : null;
                icons[i].color = item != null && item.icon != null ? Color.white : Color.clear;
                backgrounds[i].sprite = rarityBackgrounds != null ? rarityBackgrounds.Get(item) : null;
                backgrounds[i].enabled = backgrounds[i].sprite != null;   // sans image, un UIImage serait un carré blanc
                frames[i].enabled = item != null && frameSprite != null;   // case vide : le cadre de la fenêtre suffit
                empties[i].enabled = item == null && empties[i].sprite != null;
            }
        }
    }
}

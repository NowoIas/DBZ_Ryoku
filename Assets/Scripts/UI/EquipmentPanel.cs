using System.Collections.Generic;
using DBZ.Items;
using UnityEngine;
using UIImage = UnityEngine.UI.Image;

namespace DBZ.UI
{
    // Cases d'équipement de la fenêtre PERSONNAGE : affiche les objets portés (Equipment).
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

        private readonly List<UIImage> icons = new List<UIImage>();

        private void Awake()
        {
            for (int i = 0; i < slotPositions.Length && i < Equipment.SlotCount; i++)
            {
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
            }
        }
    }
}

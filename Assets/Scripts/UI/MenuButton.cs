using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UIImage = UnityEngine.UI.Image;

namespace DBZ.UI
{
    // Bouton du menu en image : clic gauche = Clicked ; inactif = image grisée, clic ignoré ;
    // survol = image éclaircie (si fournie), jamais sur un bouton inactif
    [RequireComponent(typeof(UIImage))]
    public class MenuButton : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
    {
        private UIImage image;
        private Sprite activeSprite;
        private Sprite inactiveSprite;
        private Sprite hoverSprite;
        private bool hovered;
        private bool interactable = true;

        public event Action Clicked;
        // Survol (entrée = vrai, sortie = faux) : info-bulle du menu de sélection des persos
        public event Action<bool> HoverChanged;

        public bool Interactable
        {
            get => interactable;
            set
            {
                interactable = value;
                Refresh();
            }
        }

        public void Setup(Sprite active, Sprite inactive, Sprite hover = null)
        {
            activeSprite = active;
            inactiveSprite = inactive;
            hoverSprite = hover;
            Refresh();
        }

        private void Refresh()
        {
            // Bouton sans images fournies (ligne d'ami, haut d'une carte de quête…) : on garde l'image posée par son panneau
            if (activeSprite == null && inactiveSprite == null && hoverSprite == null) return;
            if (image == null) image = GetComponent<UIImage>();
            if (!interactable && inactiveSprite != null) image.sprite = inactiveSprite;
            else image.sprite = interactable && hovered && hoverSprite != null ? hoverSprite : activeSprite;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            hovered = true;
            Refresh();
            HoverChanged?.Invoke(true);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            hovered = false;
            Refresh();
            HoverChanged?.Invoke(false);
        }

        // Bouton caché pendant le survol (menu fermé, onglet changé) : pas de surbrillance au retour
        private void OnDisable() => hovered = false;

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left || !interactable) return;
            Clicked?.Invoke();
        }
    }
}

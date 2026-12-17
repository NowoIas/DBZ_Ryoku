using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UIImage = UnityEngine.UI.Image;

namespace DBZ.UI
{
    // Bouton du menu en image : clic gauche = Clicked ; inactif = image grisée, clic ignoré
    [RequireComponent(typeof(UIImage))]
    public class MenuButton : MonoBehaviour, IPointerClickHandler
    {
        private UIImage image;
        private Sprite activeSprite;
        private Sprite inactiveSprite;
        private bool interactable = true;

        public event Action Clicked;

        public bool Interactable
        {
            get => interactable;
            set
            {
                interactable = value;
                Refresh();
            }
        }

        public void Setup(Sprite active, Sprite inactive)
        {
            activeSprite = active;
            inactiveSprite = inactive;
            Refresh();
        }

        private void Refresh()
        {
            if (image == null) image = GetComponent<UIImage>();
            image.sprite = interactable || inactiveSprite == null ? activeSprite : inactiveSprite;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left || !interactable) return;
            Clicked?.Invoke();
        }
    }
}

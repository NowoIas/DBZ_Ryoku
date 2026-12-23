using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DBZ.UI
{
    // Croix en haut à droite d'une fenêtre du menu : clic gauche = ferme tout le menu (ou le menu de sélection des persos), éclaircie au survol.
    // Attraper la croix ne déplace pas la fenêtre (les glissés s'arrêtent ici).
    [RequireComponent(typeof(Image))]
    public class MenuCloseButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler,
        IBeginDragHandler, IDragHandler
    {
        [SerializeField] private PlayerMenu menu;
        [Tooltip("Rempli à la place de Menu sur la fenêtre de sélection des persos")]
        [SerializeField] private CharacterSelect characterSelect;
        [SerializeField] private Sprite normalSprite;
        [SerializeField] private Sprite hoverSprite;

        private Image image;

        private void Awake() => image = GetComponent<Image>();

        private void OnEnable() => Show(false);

        public void OnPointerEnter(PointerEventData e) => Show(true);
        public void OnPointerExit(PointerEventData e) => Show(false);

        public void OnPointerClick(PointerEventData e)
        {
            if (e.button != PointerEventData.InputButton.Left) return;
            Show(false);
            if (menu != null) menu.SetOpen(false);
            if (characterSelect != null) characterSelect.SetOpen(false);
        }

        public void OnBeginDrag(PointerEventData e) { }
        public void OnDrag(PointerEventData e) { }

        private void Show(bool hovered)
        {
            if (image == null) image = GetComponent<Image>();
            var sprite = hovered && hoverSprite != null ? hoverSprite : normalSprite;
            if (sprite != null) image.sprite = sprite;
        }
    }
}

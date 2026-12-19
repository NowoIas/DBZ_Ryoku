using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace DBZ.UI
{
    // Case de compétence du HUD survolée par la souris : prévient la barre (info-bulle)
    public class SkillSlotHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public int Index { get; set; }
        public event Action<int> Entered;
        public event Action<int> Exited;

        public void OnPointerEnter(PointerEventData e) => Entered?.Invoke(Index);
        public void OnPointerExit(PointerEventData e) => Exited?.Invoke(Index);
        private void OnDisable() => Exited?.Invoke(Index);
    }
}

using UnityEngine;

namespace DBZ.UI
{
    // Nom de l'objet sur la carte (onglet Inventaire) : le texte (enfant, PixelText) est coupé à visibleLines lignes
    // par le RectMask2D de cet objet. Nom plus long = il monte tout seul, une ligne à la fois, puis reprend au début.
    public class NameScroll : MonoBehaviour
    {
        [SerializeField] private PixelText text;
        [SerializeField, Min(1)] private int visibleLines = 2;
        [Tooltip("Temps d'arrêt sur chaque ligne (secondes), pour laisser lire")]
        [SerializeField, Min(0f)] private float pause = 1.5f;
        [Tooltip("Durée de la montée d'une ligne (secondes)")]
        [SerializeField, Min(0.01f)] private float lineDuration = 0.55f;

        private string shownText;
        private float elapsed;

        // Menu rouvert ou onglet affiché : le nom repart du début
        private void OnEnable() => Restart();

        private void LateUpdate()
        {
            if (text == null) return;
            if (text.Text != shownText) { Restart(); return; }   // nouvel objet
            int steps = text.LineCount - visibleLines;
            if (steps <= 0) return;

            elapsed += Time.unscaledDeltaTime;
            float step = pause + lineDuration;
            if (elapsed >= steps * step + pause) elapsed = 0f;   // dernière ligne lue : retour au début
            int line = Mathf.Min((int)(elapsed / step), steps);
            float rise = line < steps ? Mathf.Clamp01((elapsed - line * step - pause) / lineDuration) : 0f;
            Place(Mathf.Round((line + rise) * text.LineHeight));   // au pixel près
        }

        private void Restart()
        {
            elapsed = 0f;
            shownText = text != null ? text.Text : null;
            Place(0f);
        }

        private void Place(float y)
        {
            if (text == null) return;
            var r = (RectTransform)text.transform;
            r.anchoredPosition = new Vector2(r.anchoredPosition.x, y);
        }
    }
}

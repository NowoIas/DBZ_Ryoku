using DBZ.Player;
using UnityEngine;

namespace DBZ.UI
{
    // Remplissage animé des barres d'XP (HUD et fenêtre PERSONNAGE) : la barre file jusqu'à la nouvelle valeur en
    // Duration s ; un passage de niveau la remplit jusqu'au bout, la vide et continue (un tour par niveau).
    // Valeur suivie = niveaux complets + part du niveau en cours ; avancée une fois par image, quel que soit l'appelant.
    public static class XpBarAnimation
    {
        public const float Duration = 0.4f;

        private static float shown = -1f;      // -1 = pas encore lu (prend la vraie valeur, sans animation)
        private static float speed;
        private static float lastTarget = -1f;
        private static int lastFrame = -1;

        private static float Target => PlayerLevel.IsMax ? PlayerLevel.MaxLevel - 1 : PlayerLevel.Level - 1 + PlayerLevel.Progress;

        // Part de la barre à afficher (0-1)
        public static float Fill
        {
            get
            {
                Advance();
                if (shown >= PlayerLevel.MaxLevel - 1) return 1f;
                return shown - Mathf.Floor(shown);
            }
        }

        private static void Advance()
        {
            if (Time.frameCount == lastFrame) return;
            lastFrame = Time.frameCount;
            float target = Target;
            if (shown < 0f || target < shown)
            {
                shown = target;   // départ, ou retour en arrière (nouvelle partie) : sans animation
                lastTarget = target;
                return;
            }
            if (target != lastTarget)
            {
                speed = (target - shown) / Duration;   // chaque gain dure Duration, quelle que soit sa taille
                lastTarget = target;
            }
            shown = Mathf.MoveTowards(shown, target, speed * Time.unscaledDeltaTime);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            shown = -1f;
            lastTarget = -1f;
            lastFrame = -1;
        }
    }
}

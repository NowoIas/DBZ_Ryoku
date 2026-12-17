using UnityEngine;

namespace DBZ.UI
{
    // Saisie au clavier en cours dans le menu (valeur d'une stat tapée à la main) :
    // pendant ce temps, Goku et les touches du menu (M, Échap) sont bloqués.
    public static class TextEntry
    {
        private static bool isActive;
        private static int endFrame = -1;

        // Vrai pendant la saisie, et encore l'image où elle se termine (Entrée / Échap ne doivent pas servir deux fois)
        public static bool BlocksKeys => isActive || Time.frameCount == endFrame;

        public static void Begin()
        {
            isActive = true;
        }

        public static void End()
        {
            if (!isActive) return;
            isActive = false;
            endFrame = Time.frameCount;
        }

        // Domain Reload désactivé : sans cette remise à zéro, une saisie restée ouverte bloquerait Goku au lancement suivant
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            isActive = false;
            endFrame = -1;
        }
    }
}

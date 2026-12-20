using UnityEngine;

namespace DBZ.World
{
    // Heure du jeu : 24 h de jeu en RealMinutesPerDay minutes réelles (144 min = 6 min par heure, choix util.).
    // Calculée sur Time.time (qui continue entre les scènes et à la mort, repart de 0 au Play) : rien à faire tourner.
    public static class GameClock
    {
        public const float RealMinutesPerDay = 144f;
        public const float SecondsPerHour = RealMinutesPerDay * 60f / 24f;
        // Heure au lancement du jeu
        public const float StartHour = 8f;

        private static float offsetHours;

        // Heure de 0 à 24 (8.5 = 8h30)
        public static float Hours => Mathf.Repeat(StartHour + offsetHours + Time.time / SecondsPerHour, 24f);

        // Fixe l'heure (tests, futurs lits / événements)
        public static void SetHours(float hours)
        {
            offsetHours = 0f;
            offsetHours = Mathf.Repeat(hours - Hours, 24f);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => offsetHours = 0f;
    }
}

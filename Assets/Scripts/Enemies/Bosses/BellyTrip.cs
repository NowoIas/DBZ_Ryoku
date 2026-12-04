using UnityEngine;

namespace DBZ.Enemies
{
    // Voyage dans le ventre de Majin Buu (2026-12-04) : gardé d'une scène à l'autre.
    // CandyChaser le remplit quand Buu avale le bonbon (scène de retour, case de Goku, Buu : place de départ pour le
    // reconnaître, place et PV au moment du repas) ; BellyExit ramène Goku et met Returning ; au rechargement de la scène,
    // le Buu dont la place de départ correspond reprend sa place et ses PV (CandyChaser.Start)
    public static class BellyTrip
    {
        public static bool Pending;      // Goku est dans le ventre
        public static bool Returning;    // Goku en revient : Buu doit reprendre son état
        public static string ReturnScene;
        public static Vector3 PlayerCell;
        public static Vector3 BossSpawn;
        public static Vector3 BossPosition;
        public static Vector2 BossFacing;
        public static float BossHealth;

        // Domain Reload désactivé : remis à zéro à chaque lancement du mode Play
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Pending = false;
            Returning = false;
            ReturnScene = null;
        }
    }
}

using System.Collections.Generic;
using DBZ.Combat;
using UnityEngine;

namespace DBZ.Enemies
{
    // Tous les vrais ennemis actifs, quel que soit leur script (EnemyController, Blister, Turret), pour les compter autour
    // du joueur (passifs de Goku et de Vegeta). Un ennemi sans EnemyController doit s'y inscrire lui-même.
    // Punching-balls et morceaux de Kid Buu n'y sont pas. Se vide seul (OnDisable des ennemis)
    public static class EnemyCensus
    {
        private static readonly List<(Health health, SpriteRenderer image)> Enemies = new List<(Health, SpriteRenderer)>();

        public static void Add(Health health, SpriteRenderer image)
        {
            if (health != null) Enemies.Add((health, image));
        }

        public static void Remove(Health health)
        {
            for (int i = Enemies.Count - 1; i >= 0; i--)
                if (Enemies[i].health == health) Enemies.RemoveAt(i);
        }

        // Ennemis vivants et visibles à « range » cases ou moins (carré, diagonales comprises), tous niveaux de hauteur
        public static int CountAround(Vector2 center, int range)
        {
            int count = 0;
            foreach (var (health, image) in Enemies)
            {
                if (health == null || health.IsDead || health.IsAlly || (image != null && !image.enabled))
                    continue;
                Vector2 offset = (Vector2)health.transform.position - center;
                // Demi-case de marge : un ennemi en plein pas compte dès qu'il est surtout dans la zone
                if (Mathf.Max(Mathf.Abs(offset.x), Mathf.Abs(offset.y)) < range + 0.5f)
                    count++;
            }
            return count;
        }
    }
}

using System.Collections;
using System.Collections.Generic;
using DBZ.Combat;
using DBZ.World;
using UnityEngine;

namespace DBZ.Enemies
{
    // À sa mort, l'ennemi lâche d'autres ennemis (Tank, 2026-12-28) : un par prefab de la liste, chacun saute en cloche
    // de l'épave vers une case libre autour, immobile et intouchable pendant le saut, puis devient un ennemi normal
    [RequireComponent(typeof(EnemyController), typeof(Health))]
    public class SpawnOnDeath : MonoBehaviour
    {
        private const float PixelsPerUnit = 32f;

        [Tooltip("Ennemis lâchés, un par ligne (répéter un prefab pour en lâcher plusieurs)")]
        [SerializeField] private EnemyController[] enemyPrefabs = new EnemyController[0];
        [Tooltip("Distance d'arrivée, en pas depuis sa case (de ... à ...) : cases libres atteignables à pied. "
            + "Pas assez de place : plus loin, et ceux qui n'ont aucune case ne sortent pas")]
        [SerializeField] private Vector2Int spawnDistance = new Vector2Int(1, 2);
        [Tooltip("Durée du saut, en secondes")]
        [SerializeField] private float hopDuration = 0.4f;
        [Tooltip("Hauteur du saut au milieu, en pixels")]
        [SerializeField] private float hopHeightPixels = 14f;
        [Tooltip("Départ du saut, en pixels depuis le centre de la case (milieu du corps d'un grand sprite)")]
        [SerializeField] private Vector2 startPixels = Vector2.zero;
        [Tooltip("Layer(s) des objets qui bloquent une case : pas d'arrivée dessus")]
        [SerializeField] private LayerMask solidObjectsLayer;

        private EnemyController controller;
        private Health health;

        private void Awake()
        {
            controller = GetComponent<EnemyController>();
            health = GetComponent<Health>();
        }

        private void OnEnable() => health.Died += OnDied;

        private void OnDisable() => health.Died -= OnDied;

        private void OnDied()
        {
            if (enemyPrefabs.Length == 0)
                return;
            List<Vector2Int> cells = SpawnCells.Pick(transform.position, controller.Level, spawnDistance, enemyPrefabs.Length,
                solidObjectsLayer, transform);
            Vector3 start = transform.position + (Vector3)(startPixels / PixelsPerUnit);
            for (int i = 0; i < enemyPrefabs.Length && i < cells.Count; i++)
            {
                if (enemyPrefabs[i] == null)
                    continue;
                Vector3 target = new Vector3(cells[i].x + 0.5f, cells[i].y + 0.5f, 0f);
                EnemyController enemy = Instantiate(enemyPrefabs[i], target, Quaternion.identity);
                // Le saut tourne sur la Health du nouveau venu : DisappearOnDeath arrête les coroutines de cet ennemi-ci,
                // et EnemyController arrête les siennes quand il est en pause
                Health enemyHealth = enemy.GetComponent<Health>();
                enemyHealth.StartCoroutine(Hop(enemy, enemyHealth, start, target, hopDuration, hopHeightPixels));
            }
        }

        // Case d'arrivée réservée dès le départ (MoveDuringSpecial) : deux ennemis n'atterrissent jamais au même endroit
        private static IEnumerator Hop(EnemyController enemy, Health enemyHealth, Vector3 start, Vector3 target, float duration, float heightPixels)
        {
            enemy.IsPaused = true;
            enemyHealth.IsInvulnerable = true;
            for (float time = 0f; time < duration; time += Time.deltaTime)
            {
                float t = time / duration;
                Vector3 p = Vector3.Lerp(start, target, t);
                p.y += 4f * t * (1f - t) * heightPixels / PixelsPerUnit;
                p.x = Mathf.Round(p.x * PixelsPerUnit) / PixelsPerUnit;
                p.y = Mathf.Round(p.y * PixelsPerUnit) / PixelsPerUnit;
                enemy.MoveDuringSpecial(p, target);
                yield return null;
            }
            enemy.MoveDuringSpecial(target, target);
            enemy.SnapToTargetCell();
            enemyHealth.IsInvulnerable = false;
            enemy.IsPaused = false;
        }
    }
}

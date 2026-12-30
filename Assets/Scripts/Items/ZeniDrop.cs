using System.Collections.Generic;
using DBZ.Combat;
using UnityEngine;

namespace DBZ.Items
{
    // Au K.O. (Health.Died), lâche des pièces de zénis pour une somme tirée au hasard entre minValue et maxValue,
    // composée au hasard (ex. 7 : sept pièces de 1, ou 5 + 2...). Les pièces tombent sur les cases libres autour de l'objet
    // (au plus 3 par case, sans se chevaucher), sur les cases qu'on peut atteindre à pied depuis la sienne
    [RequireComponent(typeof(Health))]
    public class ZeniDrop : MonoBehaviour
    {
        [SerializeField] private ZeniCoin coinPrefab;
        [Tooltip("Somme minimale lâchée, en zénis")]
        [SerializeField] private int minValue = 7;
        [Tooltip("Somme maximale lâchée, en zénis")]
        [SerializeField] private int maxValue = 10;
        [Tooltip("Poser aussi des pièces sur la case de l'objet. Décocher pour un objet qui réapparaît sur place (punching-ball) : " +
                 "les pièces y seraient inaccessibles")]
        [SerializeField] private bool dropOnOwnCell = true;
        [Tooltip("Layer(s) des objets qui bloquent une case (cibles, ennemis, Destructibles) : pas de pièce dessous")]
        [SerializeField] private LayerMask solidObjectsLayer;

        private const int MaxCoinsPerCell = 3;

        // Positions des pièces dans une case selon leur nombre, en pixels depuis le centre de la case.
        // Les images (32×32) ont la pièce en bas : une grosse pièce occupe 14×18 px. À 3, deux en bas et une au-dessus
        // (elle dépasse de 3 px en haut de la case) : aucune ne chevauche une autre
        private static readonly Vector2Int[][] SlotPixels =
        {
            new[] { new Vector2Int(0, 6) },
            new[] { new Vector2Int(-7, 6), new Vector2Int(7, 6) },
            new[] { new Vector2Int(-8, -1), new Vector2Int(8, -1), new Vector2Int(0, 17) },
        };

        private Health health;

        private void Awake()
        {
            health = GetComponent<Health>();
        }

        private void OnEnable()
        {
            health.Died += OnDied;
        }

        private void OnDisable()
        {
            health.Died -= OnDied;
        }

        private void OnDied()
        {
            if (coinPrefab == null)
                return;

            List<int> coins = PickCoins(Random.Range(minValue, maxValue + 1));
            List<Vector3Int> cells = DropCells.Find(transform, dropOnOwnCell, solidObjectsLayer);
            if (cells.Count == 0)
                return;

            // Au plus 2 pièces par case quand il y a de la place (plus joli), jusqu'à 3 sinon
            int cellCount = Mathf.Min(cells.Count, Mathf.CeilToInt(coins.Count / 2f));
            // Plus de pièces que de place (3 par case) : le surplus est perdu
            int placed = Mathf.Min(coins.Count, cellCount * MaxCoinsPerCell);

            // Répartition en tourniquet sur les cases retenues, puis placement selon le nombre de pièces de chaque case
            var perCell = new List<int>[cellCount];
            for (int i = 0; i < placed; i++)
            {
                int c = i % cellCount;
                if (perCell[c] == null)
                    perCell[c] = new List<int>(MaxCoinsPerCell);
                perCell[c].Add(coins[i]);
            }

            for (int c = 0; c < cellCount; c++)
            {
                if (perCell[c] == null)
                    continue;
                Vector2Int[] slots = SlotPixels[perCell[c].Count - 1];
                Vector3Int key = cells[c];
                DropCells.Reserve(key);
                for (int i = 0; i < perCell[c].Count; i++)
                {
                    var position = new Vector3(key.x + 0.5f + slots[i].x / 32f, key.y + 0.5f + slots[i].y / 32f, 0f);
                    // Toutes ensemble, en cloche depuis le centre de l'objet K.O.
                    ZeniCoin.Spawn(coinPrefab, perCell[c][i], position, key, transform.position);
                }
            }
        }

        // Compose la somme avec des pièces tirées au hasard parmi celles qui ne la dépassent pas, dans un ordre mélangé
        private List<int> PickCoins(int total)
        {
            int[] values = coinPrefab.GetValues();
            var coins = new List<int>();
            var candidates = new List<int>(values.Length);
            int remaining = total;
            while (remaining > 0)
            {
                candidates.Clear();
                foreach (int v in values)
                {
                    if (v > 0 && v <= remaining)
                        candidates.Add(v);
                }
                if (candidates.Count == 0)
                    break;
                int value = candidates[Random.Range(0, candidates.Count)];
                coins.Add(value);
                remaining -= value;
            }
            return coins;
        }
    }
}

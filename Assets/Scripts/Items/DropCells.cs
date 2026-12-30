using System.Collections.Generic;
using DBZ.World;
using UnityEngine;

namespace DBZ.Items
{
    // Cases où peut tomber ce que lâche un ennemi (zénis de ZeniDrop, objet de ItemDrop) : atteignables à pied
    // depuis la sienne, sans rien qui bloque. Clé d'une case = (x, y, niveau)
    public static class DropCells
    {
        // Distance maximale (en pas) des cases où tombe le butin
        private const int MaxDropDistance = 2;

        private static readonly Vector2Int[] Directions = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

        // Cases déjà prises pendant cette image : l'objet et les pièces d'un même K.O. ne tombent pas au même endroit
        private static readonly HashSet<Vector3Int> reserved = new HashSet<Vector3Int>();
        private static int reservedFrame = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            reserved.Clear();
            reservedFrame = -1;
        }

        public static void Reserve(Vector3Int cell)
        {
            if (reservedFrame != Time.frameCount)
            {
                reserved.Clear();
                reservedFrame = Time.frameCount;
            }
            reserved.Add(cell);
        }

        private static bool IsReserved(Vector3Int cell) => reservedFrame == Time.frameCount && reserved.Contains(cell);

        // Des plus proches aux plus lointaines (ordre mélangé à distance égale), puis celles où un objet attend déjà.
        // En dernier, celles déjà prises pendant cette image : plusieurs K.O. ensemble les prennent toutes,
        // mieux vaut des pièces qui se chevauchent qu'un butin perdu
        public static List<Vector3Int> Find(Transform owner, bool includeOwnCell, LayerMask solidObjectsLayer)
        {
            Vector3 origin = owner.position;
            var start = new Vector3Int(Mathf.FloorToInt(origin.x), Mathf.FloorToInt(origin.y), HeightLevel.Of(owner));
            var result = new List<Vector3Int>();
            var withItem = new List<Vector3Int>();
            var taken = new List<Vector3Int>();
            var visited = new List<Vector3Int> { start };
            var frontier = new List<Vector3Int> { start };

            Vector2Int playerCell = new Vector2Int(int.MinValue, int.MinValue);
            Vector2Int playerTarget = playerCell;
            var playerObject = GameObject.FindWithTag("Player");
            if (playerObject != null && playerObject.TryGetComponent(out PlayerController player))
            {
                playerCell = CellOf(player.transform.position);
                playerTarget = CellOf(player.OccupiedCell);
            }

            if (includeOwnCell)
                AddCell(start, result, withItem, taken);

            for (int distance = 1; distance <= MaxDropDistance; distance++)
            {
                var next = new List<Vector3Int>();
                foreach (var node in frontier)
                {
                    foreach (var dir in Directions)
                    {
                        Vector3 from = new Vector3(node.x + 0.5f, node.y + 0.5f, 0f);
                        if (!CollisionMap.CanMoveOnLevel(from, (Vector2)dir, node.z))
                            continue;
                        var cellCenter = from + new Vector3(dir.x, dir.y, 0f);
                        int level = LevelMap.LevelAfterEntering(cellCenter, node.z);
                        var cell = new Vector3Int(node.x + dir.x, node.y + dir.y, level);
                        if (visited.Contains(cell))
                            continue;
                        visited.Add(cell);
                        next.Add(cell);
                    }
                }

                Shuffle(next);
                foreach (var cell in next)
                {
                    var flat = new Vector2Int(cell.x, cell.y);
                    // Pas sous Goku (il devrait repartir et revenir pour les ramasser), ni sous un objet qui bloque
                    if (flat == playerCell || flat == playerTarget || IsBlocked(owner, cell, solidObjectsLayer))
                        continue;
                    AddCell(cell, result, withItem, taken);
                }
                frontier = next;
            }
            result.AddRange(withItem);
            result.AddRange(taken);
            return result;
        }

        private static void AddCell(Vector3Int cell, List<Vector3Int> free, List<Vector3Int> withItem, List<Vector3Int> taken)
        {
            if (IsReserved(cell))
                taken.Add(cell);
            else
                (LootItem.IsAt(cell) ? withItem : free).Add(cell);
        }

        private static bool IsBlocked(Transform owner, Vector3Int cell, LayerMask solidObjectsLayer)
        {
            var center = new Vector2(cell.x + 0.5f, cell.y + 0.5f);
            foreach (var hit in Physics2D.OverlapCircleAll(center, 0.3f, solidObjectsLayer))
            {
                if (!hit.transform.IsChildOf(owner) && HeightLevel.IsOnLevel(hit, cell.z))
                    return true;
            }
            return false;
        }

        private static void Shuffle(List<Vector3Int> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }

        private static Vector2Int CellOf(Vector3 world)
        {
            return new Vector2Int(Mathf.FloorToInt(world.x), Mathf.FloorToInt(world.y));
        }
    }
}

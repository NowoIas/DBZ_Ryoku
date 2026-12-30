using System.Collections.Generic;
using DBZ.Combat;
using UnityEngine;

namespace DBZ.Items
{
    // Au K.O. (Health.Died), peut lâcher un objet d'équipement : tirage dans la table de butin selon le palier de l'ennemi.
    // À mettre sur les élites seulement (classeur : les ennemis normaux n'en lâchent pas)
    [RequireComponent(typeof(Health))]
    public class ItemDrop : MonoBehaviour
    {
        [SerializeField] private LootTable table;
        [SerializeField] private LootItem lootPrefab;
        [Tooltip("Palier des objets lâchés = niveau de l'ennemi ÷ 10, arrondi (niveau 26 → 3)")]
        [Range(1, 10)] [SerializeField] private int tier = 1;
        [Tooltip("Essai : lâche un objet à chaque K.O., de n'importe quel palier, une rareté sur trois (punching-ball)")]
        [SerializeField] private bool isTest = false;
        [Tooltip("Peut tomber sur la case de l'ennemi. Décocher s'il réapparaît sur place (punching-ball)")]
        [SerializeField] private bool dropOnOwnCell = true;
        [Tooltip("Layer(s) des objets qui bloquent une case (cibles, ennemis, Destructibles) : pas d'objet dessous")]
        [SerializeField] private LayerMask solidObjectsLayer;

        private Health health;

        private void Awake() => health = GetComponent<Health>();
        private void OnEnable() => health.Died += OnDied;
        private void OnDisable() => health.Died -= OnDied;

        private void OnDied()
        {
            if (table == null || lootPrefab == null)
                return;
            LootTable.Entry entry = isTest ? table.RollTest() : table.RollElite(tier);
            if (entry == null)
                return;

            List<Vector3Int> cells = DropCells.Find(transform, dropOnOwnCell, solidObjectsLayer);
            if (cells.Count == 0)
                return;
            DropCells.Reserve(cells[0]);
            LootItem.Spawn(lootPrefab, entry, cells[0], transform.position);
        }
    }
}

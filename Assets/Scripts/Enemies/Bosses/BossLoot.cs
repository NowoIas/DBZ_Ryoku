using System.Collections.Generic;
using DBZ.Combat;
using DBZ.Items;
using UnityEngine;

namespace DBZ.Enemies
{
    // Objet précis (légendaire) que le boss peut lâcher quand il est vaincu ; il tombe au sol comme le butin des élites.
    // Sur DeathConfirmed et pas Health.Died (ItemDrop) : Kid Buu tombe à 0 PV puis se reforme, il en lâcherait à chaque fois.
    // Boss avec deux légendaires (Granolah, Cell Max) : un composant par objet
    [RequireComponent(typeof(DisappearOnDeath))]
    public class BossLoot : MonoBehaviour
    {
        [SerializeField] private LootTable table;
        [SerializeField] private LootItem lootPrefab;
        [Tooltip("Objet lâché : doit être dans la table de butin")]
        [SerializeField] private ItemData item;
        [Tooltip("Chance de le lâcher à chaque victoire (classeur : 0,1 = 10 %)")]
        [Range(0f, 1f)] [SerializeField] private float chance = 0.1f;
        [Tooltip("Layer(s) des objets qui bloquent une case (cibles, ennemis, Destructibles) : pas d'objet dessous")]
        [SerializeField] private LayerMask solidObjectsLayer;

        private DisappearOnDeath disappear;

        private void Awake() => disappear = GetComponent<DisappearOnDeath>();
        private void OnEnable() => disappear.DeathConfirmed += Drop;
        private void OnDisable() => disappear.DeathConfirmed -= Drop;

        private void Drop()
        {
            if (table == null || lootPrefab == null || Random.value >= chance)
                return;
            LootTable.Entry entry = table.Find(item);
            if (entry == null)
            {
                Debug.LogWarning($"[BossLoot] {name} : objet absent de la table de butin, rien n'est lâché", this);
                return;
            }

            List<Vector3Int> cells = DropCells.Find(transform, true, solidObjectsLayer);
            if (cells.Count == 0)
                return;
            DropCells.Reserve(cells[0]);
            LootItem.Spawn(lootPrefab, entry, cells[0], transform.position);
        }
    }
}

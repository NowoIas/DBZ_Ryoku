using UnityEngine;

namespace DBZ.Items
{
    // Fonds de couleur placés derrière l'icône d'un objet selon sa rareté.
    // Une seule fiche partagée par l'inventaire et l'équipement : changer un fond ici le change partout.
    [CreateAssetMenu(menuName = "DBZ/Fonds de rareté", fileName = "RarityBackgrounds")]
    public class RarityBackgrounds : ScriptableObject
    {
        [Tooltip("Fond gris (32×32)")]
        [SerializeField] private Sprite commun;
        [Tooltip("Fond bleu (32×32)")]
        [SerializeField] private Sprite rare;
        [Tooltip("Fond orange (32×32)")]
        [SerializeField] private Sprite legendaire;

        // Pas d'objet = pas de fond
        public Sprite Get(ItemData item)
        {
            if (item == null) return null;
            switch (item.rarity)
            {
                case ItemData.Rarity.Rare: return rare;
                case ItemData.Rarity.Legendaire: return legendaire;
                default: return commun;
            }
        }
    }
}

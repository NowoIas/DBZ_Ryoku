using UnityEngine;

namespace DBZ.Enemies
{
    // Langue des Mini Yakon : la planche (cases 32×32) ne contient que le début de la langue.
    // Quand l'image « langue tirée » est affichée, la suite (p1) est posée dans la case devant, calée au pixel.
    // Les dégâts restent ceux du coup normal de l'EnemyController (case devant)
    [RequireComponent(typeof(SpriteRenderer))]
    public class TongueReach : MonoBehaviour
    {
        [Tooltip("Images où la langue est tirée, une par direction : haut, bas, gauche, droite (colonne 6 de la planche)")]
        [SerializeField] private Sprite[] extendedSprites = new Sprite[4];
        [Tooltip("Suite de la langue posée dans la case devant, une par direction : haut, bas, gauche, droite (p1)")]
        [SerializeField] private Sprite[] tongueSprites = new Sprite[4];
        [Tooltip("Décalage de la suite de la langue, en pixels (x vers la droite, y vers le haut), par direction : haut, bas, gauche, droite")]
        [SerializeField] private Vector2Int[] offsetPixels =
        {
            new Vector2Int(0, 0), new Vector2Int(0, 0), new Vector2Int(0, 4), new Vector2Int(0, 4),
        };

        private static readonly Vector2[] Directions = { Vector2.up, Vector2.down, Vector2.left, Vector2.right };

        private SpriteRenderer body;
        private SpriteRenderer tongue;

        private void Awake()
        {
            body = GetComponent<SpriteRenderer>();
            var go = new GameObject("Tongue");
            go.transform.SetParent(transform, false);
            tongue = go.AddComponent<SpriteRenderer>();
            tongue.enabled = false;
        }

        // Après l'Animator : l'image de la frame est déjà choisie
        private void LateUpdate()
        {
            int dir = System.Array.IndexOf(extendedSprites, body.sprite);
            bool show = body.enabled && body.sprite != null && dir >= 0 && dir < tongueSprites.Length && tongueSprites[dir] != null;
            tongue.enabled = show;
            if (!show)
                return;

            Vector2 offset = dir < offsetPixels.Length ? (Vector2)offsetPixels[dir] / 32f : Vector2.zero;
            tongue.transform.localPosition = Directions[dir] + offset;
            tongue.sprite = tongueSprites[dir];
            tongue.color = body.color;
            tongue.sortingLayerID = body.sortingLayerID;
            // Par-dessus Goku quand elle le touche
            tongue.sortingOrder = body.sortingOrder + 1;
        }
    }
}

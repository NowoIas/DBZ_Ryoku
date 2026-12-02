using DBZ.World;
using UnityEngine;

namespace DBZ.Combat
{
    // Sillage au sol d'un projectile (Ki Blast) : poussière, pointillé de mottes et miettes, posés morceau par morceau
    // (une case chacun, variante au hasard) au fil du trajet, plus une lueur discrète au sol qui suit la boule.
    // Le passage de la boule est déjà dans l'animation de chaque morceau (colonnes de l'avant animées plus tard, à 10 cases/s).
    // Gauche / droite : au sol, groundDropPixels sous la ligne du tir (comme la trace brûlée des rayons) ; haut / bas : centré, tourné
    [RequireComponent(typeof(Projectile))]
    public class ProjectileGroundTrail : MonoBehaviour
    {
        [Tooltip("Coché : sillage au sol (pas sur l'eau, la montagne ni les cases pleines ; niveau du sol seulement)")]
        [SerializeField] private bool showsTrail = true;
        [Tooltip("Images des morceaux de sillage (ki_blast_trail) : les variantes à la suite, framesPerVariant chacune")]
        [SerializeField] private Sprite[] trailFrames = new Sprite[0];
        [Min(1)]
        [SerializeField] private int framesPerVariant = 17;
        [Min(1f)]
        [SerializeField] private float framesPerSecond = 30f;
        [Tooltip("Tir gauche / droite : sillage posé au sol, tant de pixels sous la ligne du tir")]
        [SerializeField] private float groundDropPixels = 14f;
        [Tooltip("Lueur au sol sous la boule (ki_blast_glow) ; vide = aucune")]
        [SerializeField] private Sprite glowSprite;
        [Tooltip("Décalage de la lueur vers l'arrière de la boule, en pixels")]
        [SerializeField] private float glowBackPixels = 2f;
        [SerializeField] private string sortingLayer = "background";
        [SerializeField] private int sortingOrder = 5;

        private Projectile projectile;
        private Vector3 start;
        private Vector2 direction;
        private bool started;
        private int nextPiece;
        private SpriteRenderer glow;

        private void Awake()
        {
            projectile = GetComponent<Projectile>();
        }

        // Après le déplacement du projectile (Update) : morceaux des cases que la boule vient d'atteindre
        private void LateUpdate()
        {
            if (!showsTrail || trailFrames.Length < framesPerVariant)
                return;
            if (!started)
            {
                if (projectile.Direction == Vector2.zero)
                    return;
                started = true;
                direction = projectile.Direction;
                start = transform.position;
                if (glowSprite != null)
                {
                    glow = new GameObject("GroundGlow").AddComponent<SpriteRenderer>();
                    glow.transform.SetParent(transform, false);
                    glow.sprite = glowSprite;
                    glow.sortingLayerName = sortingLayer;
                    glow.sortingOrder = sortingOrder;
                }
            }

            float traveled = Vector2.Dot(transform.position - start, direction);
            while (nextPiece <= traveled)
            {
                SpawnPiece(nextPiece);
                nextPiece++;
            }

            if (glow != null)
            {
                Vector3 position = transform.position - (Vector3)direction * (glowBackPixels / 32f) + Drop();
                glow.transform.position = SnapToPixel(position);
                glow.enabled = projectile.Level == 0 && !BlockedGround(transform.position);
            }
        }

        private void SpawnPiece(int index)
        {
            Vector3 center = start + (Vector3)direction * (index + 0.5f);
            if (projectile.Level != 0 || BlockedGround(center))
                return;
            int variant = Random.Range(0, trailFrames.Length / framesPerVariant);
            var frames = new Sprite[framesPerVariant];
            System.Array.Copy(trailFrames, variant * framesPerVariant, frames, 0, framesPerVariant);

            var piece = new GameObject("KiBlastTrail");
            piece.transform.position = SnapToPixel(center + Drop());
            // Dessiné vers la droite : retourné vers la gauche, tourné d'un quart de tour vers le haut / le bas
            if (direction.y > 0.5f)
                piece.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
            else if (direction.y < -0.5f)
                piece.transform.rotation = Quaternion.Euler(0f, 0f, -90f);
            var sr = piece.AddComponent<SpriteRenderer>();
            sr.flipX = direction.x < -0.5f;
            sr.sortingLayerName = sortingLayer;
            sr.sortingOrder = sortingOrder;
            piece.AddComponent<OneShotEffect>().Play(frames, framesPerSecond);
        }

        // Ni sur l'eau ni sur la montagne ni dans une case pleine (l'eau a déjà son sillage en V)
        private static bool BlockedGround(Vector3 world)
        {
            return CollisionMap.BlocksLanding(world, 0);
        }

        private Vector3 Drop()
        {
            return Mathf.Abs(direction.x) > 0.5f ? new Vector3(0f, -groundDropPixels / 32f, 0f) : Vector3.zero;
        }

        private static Vector3 SnapToPixel(Vector3 p)
        {
            return new Vector3(Mathf.Round(p.x * 32f) / 32f, Mathf.Round(p.y * 32f) / 32f, 0f);
        }
    }
}

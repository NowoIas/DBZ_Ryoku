using System.Collections;
using DBZ.Combat;
using UnityEngine;

namespace DBZ.Enemies
{
    // Une boule du corps d'un Worm : seulement une image, placée par WormBody.
    // Script à part : à la mort de la tête, WormBody est arrêté (DisappearOnDeath) ; chaque boule doit exploser seule
    [RequireComponent(typeof(SpriteRenderer))]
    public class WormSegment : MonoBehaviour
    {
        public SpriteRenderer Image { get; private set; }

        private void Awake()
        {
            Image = GetComponent<SpriteRenderer>();
        }

        // Explose après delay secondes ; hideDelay : temps avant de cacher la boule derrière l'explosion
        public void Burst(float delay, OneShotEffect explosionPrefab, float hideDelay)
        {
            StartCoroutine(BurstRoutine(delay, explosionPrefab, hideDelay));
        }

        private IEnumerator BurstRoutine(float delay, OneShotEffect explosionPrefab, float hideDelay)
        {
            yield return new WaitForSeconds(delay);
            if (explosionPrefab != null)
            {
                var effect = Instantiate(explosionPrefab, transform.position, Quaternion.identity);
                if (effect.TryGetComponent(out SpriteRenderer effectImage))
                {
                    effectImage.sortingLayerID = Image.sortingLayerID;
                    effectImage.sortingOrder = Image.sortingOrder + 1;
                }
            }
            yield return new WaitForSeconds(hideDelay);
            Destroy(gameObject);
        }
    }
}

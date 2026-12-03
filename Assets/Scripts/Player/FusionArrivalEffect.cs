using UnityEngine;

namespace DBZ.Player
{
    // Effet d'arrivée du personnage fusionné (blink doré puis colonne de lumière, faits avec pixelfx) : deux calques
    // d'images (derrière / devant le perso) joués ensemble à leur rythme, posés sous ses pieds, puis détruits.
    // Le perso lui-même est dessiné par le jeu : PlayerController le cache et le montre aux instants de la fiche
    public class FusionArrivalEffect : MonoBehaviour
    {
        private SpriteRenderer back, front;
        private Sprite[] backFrames, frontFrames;
        private float framesPerSecond;
        private float time;
        // Perso suivi (ses pieds) : l'effet reste sous lui s'il bouge pendant que la lumière se dissipe ; null = effet fixe
        private Transform follow;
        private Vector3 followOffset;

        // Temps écoulé depuis le début de l'effet (secondes)
        public float Elapsed => time;

        public static FusionArrivalEffect Play(CharacterData.FusionArrival arrival, float framesPerSecond, Vector3 feet,
            string sortingLayer, int playerOrder, Transform follow = null)
        {
            var go = new GameObject("FusionArrival");
            go.transform.position = feet;
            var effect = go.AddComponent<FusionArrivalEffect>();
            effect.backFrames = arrival.backFrames;
            effect.frontFrames = arrival.frontFrames;
            effect.framesPerSecond = Mathf.Max(1f, framesPerSecond);
            effect.back = effect.CreateLayer("Back", sortingLayer, playerOrder - 1);
            effect.front = effect.CreateLayer("Front", sortingLayer, playerOrder + 1);
            effect.follow = follow;
            if (follow != null)
                effect.followOffset = feet - follow.position;
            effect.Show(0);
            return effect;
        }

        private SpriteRenderer CreateLayer(string layerName, string sortingLayer, int order)
        {
            var child = new GameObject(layerName);
            child.transform.SetParent(transform, false);
            var sr = child.AddComponent<SpriteRenderer>();
            sr.sortingLayerName = sortingLayer;
            sr.sortingOrder = order;
            return sr;
        }

        private void Update()
        {
            time += Time.deltaTime;
            int frame = Mathf.FloorToInt(time * framesPerSecond);
            int count = Mathf.Max(Length(backFrames), Length(frontFrames));
            if (frame >= count)
            {
                Destroy(gameObject);
                return;
            }
            Show(frame);
        }

        // Après le déplacement du perso (son Update) : pas d'une image de retard
        private void LateUpdate()
        {
            if (follow != null)
                transform.position = follow.position + followOffset;
        }

        private void Show(int frame)
        {
            back.sprite = frame < Length(backFrames) ? backFrames[frame] : null;
            front.sprite = frame < Length(frontFrames) ? frontFrames[frame] : null;
        }

        private static int Length(Sprite[] frames) => frames != null ? frames.Length : 0;
    }
}

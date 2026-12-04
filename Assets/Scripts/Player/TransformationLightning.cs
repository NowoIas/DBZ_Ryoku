using UnityEngine;
using DBZ.Combat;
using DBZ.World;

namespace DBZ.Player
{
    // Éclairs de la transformation (SSJ2 / SSJ3, faits avec pixelfx lightning/electrified sur les images tr1 du perso) :
    // deux calques d'images (derrière / devant le perso) joués pendant l'animation de transformation, posés sous ses pieds.
    // Les images sont calées sur l'animation jouée à sourceFramesPerSecond : si la transformation va plus vite ou plus
    // lentement, elles suivent (les flashs du corps doivent tomber sur la bonne image)
    public class TransformationLightning : MonoBehaviour
    {
        [Tooltip("Décalage des pieds sous le centre de la case, en cases")]
        [SerializeField] private float feetOffset = -0.5f;
        [Tooltip("Images au sol (cratère) : remontées de N px au-dessus des pieds")]
        [SerializeField] private float groundRaisePixels = 2f;
        [Tooltip("Images au sol : calque et ordre d'affichage (au-dessus des Decor, sous les persos, comme les traces de pas)")]
        [SerializeField] private string groundSortingLayer = "background";
        [SerializeField] private int groundSortingOrder = 5;

        private SpriteRenderer back, front;
        private CharacterData.TransformLightning current;
        private float rate;
        private float time;
        private float groundTime = -1f;   // moment (temps des éclairs) où poser les images au sol ; < 0 = rien à poser

        // Lance les éclairs ; animFramesPerSecond = rythme réel de l'animation de transformation
        public void Begin(CharacterData.TransformLightning lightning, float animFramesPerSecond, SpriteRenderer player)
        {
            Stop();
            if (lightning == null)
                return;
            if (back == null)
            {
                back = CreateLayer("TransformLightningBack");
                front = CreateLayer("TransformLightningFront");
            }
            current = lightning;
            rate = lightning.framesPerSecond * animFramesPerSecond / Mathf.Max(0.1f, lightning.sourceFramesPerSecond);
            time = 0f;
            // Cratère : niveau 0 seulement, jamais sur une case où l'on ne peut pas se poser (eau, montagne)
            groundTime = -1f;
            var controller = GetComponent<PlayerController>();
            if (lightning.groundFrames != null && lightning.groundFrames.Length > 0
                && (controller == null || controller.Level == 0) && !CollisionMap.BlocksLanding(transform.position, 0))
                groundTime = lightning.groundDelay * lightning.sourceFramesPerSecond / Mathf.Max(0.1f, animFramesPerSecond);
            back.sortingLayerName = front.sortingLayerName = player.sortingLayerName;
            back.sortingOrder = player.sortingOrder - 1;
            front.sortingOrder = player.sortingOrder + 1;
            Show(0);
        }

        // Coupe tout de suite (mort)
        public void Stop()
        {
            current = null;
            groundTime = -1f;
            if (back != null)
                back.sprite = front.sprite = null;
        }

        private SpriteRenderer CreateLayer(string layerName)
        {
            var child = new GameObject(layerName);
            child.transform.SetParent(transform, false);
            child.transform.localPosition = new Vector3(0f, feetOffset, 0f);
            return child.AddComponent<SpriteRenderer>();
        }

        // Les images continuent après la fin de l'animation (fondu final), puis s'éteignent
        private void Update()
        {
            if (current == null)
                return;
            time += Time.deltaTime;
            if (groundTime >= 0f && time >= groundTime)
            {
                SpawnGround(current);
                groundTime = -1f;
            }
            int frame = Mathf.FloorToInt(time * rate);
            if (frame >= Mathf.Max(Length(current.backFrames), Length(current.frontFrames)))
            {
                Stop();
                return;
            }
            Show(frame);
        }

        // Pose les images au sol aux pieds, dans un objet à part qui reste sur place et se détruit à la fin
        private void SpawnGround(CharacterData.TransformLightning lightning)
        {
            var piece = new GameObject("TransformGround");
            piece.transform.position = transform.position + new Vector3(0f, feetOffset + groundRaisePixels / 32f, 0f);
            var sr = piece.AddComponent<SpriteRenderer>();
            sr.sortingLayerName = groundSortingLayer;
            sr.sortingOrder = groundSortingOrder;
            piece.AddComponent<OneShotEffect>().Play(lightning.groundFrames, lightning.groundFramesPerSecond);
        }

        private void Show(int frame)
        {
            back.sprite = frame < Length(current.backFrames) ? current.backFrames[frame] : null;
            front.sprite = frame < Length(current.frontFrames) ? current.frontFrames[frame] : null;
        }

        private static int Length(Sprite[] frames) => frames != null ? frames.Length : 0;
    }
}

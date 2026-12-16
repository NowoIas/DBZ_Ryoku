using UnityEngine;

namespace DBZ.Enemies
{
    // Image rémanente (piqué du faucon / ptérodactyle, charge de Cell semi-parfait) : copie du sprite qui s'efface seule
    // puis se détruit. Posée sur la copie elle-même (2026-12-16) : avant, le fondu tournait sur le composant de l'ennemi,
    // arrêté à sa mort → les copies restaient figées à moitié transparentes
    [RequireComponent(typeof(SpriteRenderer))]
    public class AfterimageFade : MonoBehaviour
    {
        private SpriteRenderer copy;
        private float startAlpha;
        private float duration;
        private float elapsed;

        // Crée la copie du sprite donné à la position donnée, derrière lui (ordre − 1)
        public static void Spawn(SpriteRenderer source, Vector3 position, float alpha, float fadeDuration, string objectName)
        {
            var go = new GameObject(objectName);
            go.transform.position = position;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = source.sprite;
            sr.flipX = source.flipX;
            sr.sortingLayerID = source.sortingLayerID;
            sr.sortingOrder = source.sortingOrder - 1;
            sr.color = new Color(1f, 1f, 1f, alpha);
            var fade = go.AddComponent<AfterimageFade>();
            fade.copy = sr;
            fade.startAlpha = alpha;
            fade.duration = Mathf.Max(0.01f, fadeDuration);
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            if (elapsed >= duration)
            {
                Destroy(gameObject);
                return;
            }
            copy.color = new Color(1f, 1f, 1f, startAlpha * (1f - elapsed / duration));
        }
    }
}

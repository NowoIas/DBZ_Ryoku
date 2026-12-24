using DBZ.Combat;
using UnityEngine;

namespace DBZ.Player
{
    // Aura du joueur pendant la rage (PlayerRage) : mêmes shaders que C17 / C18 (BossRage), qui lisent l'image affichée :
    // flamme rouge derrière, aura fine par-dessus la flamme, toutes deux derrière le perso.
    // Script à part de BossRage : celui-ci dépend du duo de boss et de l'EnemyController
    [RequireComponent(typeof(SpriteRenderer))]
    [RequireComponent(typeof(Health))]
    public class PlayerRageAura : MonoBehaviour
    {
        private static readonly int MainTexId = Shader.PropertyToID("_MainTex");
        private static readonly int SpriteRectId = Shader.PropertyToID("_SpriteRect");
        private static readonly int SpritePivotId = Shader.PropertyToID("_SpritePivot");
        private static readonly int SizePixelsId = Shader.PropertyToID("_SizePixels");
        private static readonly int IntensityId = Shader.PropertyToID("_Intensity");
        private static readonly int FlipId = Shader.PropertyToID("_Flip");
        private const float PixelsPerUnit = 32f;
        // Même ordre d'affichage que le perso, trié par la hauteur (axe Y) : l'aura est comptée un rien plus haut que lui,
        // donc juste derrière lui mais devant un perso de la case du dessus
        private const float SortStep = 0.01f;

        [Tooltip("Matériau du shader DBZ/Rage Flame (vide = pas de flamme)")]
        [SerializeField] private Material flameMaterial;
        [Tooltip("Côté du carré de la flamme, centré sur le joueur (cases)")]
        [SerializeField] private float flameSizeCells = 3f;
        [Tooltip("Matériau du shader DBZ/Rage Aura (vide = pas d'aura fine)")]
        [SerializeField] private Material auraMaterial;
        [Tooltip("Côté du carré de l'aura fine, centré sur le joueur (cases)")]
        [SerializeField] private float auraSizeCells = 2f;
        [Tooltip("Durée d'apparition / de disparition (secondes)")]
        [SerializeField] private float fadeDuration = 0.2f;

        private SpriteRenderer spriteRenderer;
        private Health health;
        private MeshRenderer flameRenderer;
        private MeshRenderer auraRenderer;
        private Mesh flameMesh;
        private Mesh auraMesh;
        private MaterialPropertyBlock block;
        private float intensity;

        private void Awake()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
            health = GetComponent<Health>();
            // Copie de démonstration du menu de sélection : jamais enragée
            if (PlayerController.SpawningDemo)
            {
                enabled = false;
                return;
            }
            block = new MaterialPropertyBlock();
            if (flameMaterial != null)
                flameRenderer = CreateQuad("RageFlame", flameSizeCells, flameMaterial, out flameMesh);
            if (auraMaterial != null)
                auraRenderer = CreateQuad("RageAura", auraSizeCells, auraMaterial, out auraMesh);
        }

        private void OnDisable()
        {
            intensity = 0f;
            if (flameRenderer != null)
                flameRenderer.enabled = false;
            if (auraRenderer != null)
                auraRenderer.enabled = false;
        }

        private void OnDestroy()
        {
            if (flameMesh != null)
                Destroy(flameMesh);
            if (auraMesh != null)
                Destroy(auraMesh);
        }

        private MeshRenderer CreateQuad(string objectName, float sizeCells, Material material, out Mesh quad)
        {
            var child = new GameObject(objectName);
            child.transform.SetParent(transform, false);
            float half = sizeCells * 0.5f;
            quad = new Mesh { name = objectName };
            quad.vertices = new[] { new Vector3(-half, -half), new Vector3(half, -half), new Vector3(-half, half), new Vector3(half, half) };
            quad.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) };
            quad.triangles = new[] { 0, 2, 1, 2, 3, 1 };
            child.AddComponent<MeshFilter>().sharedMesh = quad;
            var quadRenderer = child.AddComponent<MeshRenderer>();
            quadRenderer.sharedMaterial = material;
            quadRenderer.enabled = false;
            return quadRenderer;
        }

        // Après l'Animator : l'aura suit l'image affichée
        private void LateUpdate()
        {
            float target = PlayerRage.IsEnraged && !health.IsDead ? 1f : 0f;
            // À la mort, coupée net : elle resterait sinon derrière le corps allongé
            intensity = fadeDuration > 0f && !health.IsDead
                ? Mathf.MoveTowards(intensity, target, Time.deltaTime / fadeDuration) : target;
            UpdateQuad(flameRenderer, flameSizeCells, 2);
            UpdateQuad(auraRenderer, auraSizeCells, 1);
        }

        private void UpdateQuad(MeshRenderer quadRenderer, float sizeCells, int stepsBehind)
        {
            if (quadRenderer == null)
                return;
            Sprite sprite = spriteRenderer.sprite;
            quadRenderer.enabled = intensity > 0f && sprite != null && spriteRenderer.enabled;
            if (!quadRenderer.enabled)
                return;
            Rect rect = sprite.rect;
            quadRenderer.sortingLayerID = spriteRenderer.sortingLayerID;
            quadRenderer.sortingOrder = spriteRenderer.sortingOrder;
            // Le tri lit le centre du volume : seul lui est décalé, l'image ne bouge pas
            float centerY = (rect.height * 0.5f - sprite.pivot.y) / sprite.pixelsPerUnit;
            quadRenderer.localBounds = new Bounds(new Vector3(0f, centerY + stepsBehind * SortStep, 0f),
                new Vector3(sizeCells, sizeCells, 0f));

            block.Clear();
            block.SetTexture(MainTexId, sprite.texture);
            block.SetVector(SpriteRectId, new Vector4(rect.xMin, rect.yMin, rect.xMax, rect.yMax));
            block.SetVector(SpritePivotId, new Vector4(rect.xMin + sprite.pivot.x, rect.yMin + sprite.pivot.y));
            block.SetFloat(SizePixelsId, sizeCells * PixelsPerUnit);
            block.SetFloat(IntensityId, intensity);
            block.SetFloat(FlipId, spriteRenderer.flipX ? 1f : 0f);
            quadRenderer.SetPropertyBlock(block);
        }
    }
}

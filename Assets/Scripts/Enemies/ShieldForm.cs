using DBZ.Combat;
using UnityEngine;

namespace DBZ.Enemies
{
    // Forme protégée (bouclier du MajinShieldSoldier, boule du Mechanoid) : sous un seuil de PV, l'ennemi prend d'autres
    // animations et encaisse mieux, jusqu'à sa mort. Jamais invulnérable (boss : BossForms).
    // Sans images de transformation : changement immédiat ; avec : il s'arrête le temps de les jouer, déjà protégé.
    // Un seul gros coup peut le tuer avant : pas de plancher de PV
    [RequireComponent(typeof(Health), typeof(Animator))]
    public class ShieldForm : MonoBehaviour
    {
        [Tooltip("Part des PV max à partir de laquelle il change de forme (0,5 = moitié)")]
        [SerializeField, Range(0f, 1f)] private float healthThreshold = 0.5f;
        [Tooltip("Part des dégâts encore reçue avec le bouclier (0,5 = moitié ; 1 = pas de protection)")]
        [SerializeField, Range(0f, 1f)] private float damageTaken = 0.5f;
        [Tooltip("Animations de la forme (même base que celles du prefab)")]
        [SerializeField] private RuntimeAnimatorController shieldController;
        [Tooltip("Vitesse de poursuite × cette valeur dans la forme protégée (1 = inchangée)")]
        [SerializeField, Min(0f)] private float speedMultiplier = 1f;

        [Header("Transformation (vide = changement immédiat)")]
        [SerializeField] private Sprite[] transformUp;
        [SerializeField] private Sprite[] transformDown;
        [SerializeField] private Sprite[] transformLeft;
        [SerializeField] private Sprite[] transformRight;
        [Tooltip("Vitesse de la transformation, en images par seconde")]
        [SerializeField, Min(0.1f)] private float transformFramesPerSecond = 6f;

        public bool IsActive { get; private set; }
        public bool IsTransforming => playingFrames != null;

        private Health health;
        private Animator animator;
        private EnemyController controller;
        private SpriteRenderer spriteRenderer;
        // Transformation en cours (null = aucune) et temps déjà joué
        private Sprite[] playingFrames;
        private float playedTime;

        private void Awake()
        {
            health = GetComponent<Health>();
            animator = GetComponent<Animator>();
            controller = GetComponent<EnemyController>();
            spriteRenderer = GetComponent<SpriteRenderer>();
        }

        private void OnEnable() => health.Damaged += OnDamaged;

        private void OnDisable() => health.Damaged -= OnDamaged;

        private void OnDamaged(float amount, bool isCritical)
        {
            if (IsActive || health.IsDead || health.Current > healthThreshold * health.Max)
                return;
            IsActive = true;
            health.DamageTakenMultiplier = damageTaken;

            Sprite[] frames = TransformFramesFor(controller != null ? controller.Facing : Vector2.down);
            if (frames == null || frames.Length == 0)
            {
                EnterForm(true);
                return;
            }
            playingFrames = frames;
            playedTime = 0f;
            if (controller != null)
                controller.IsPaused = true;
        }

        private Sprite[] TransformFramesFor(Vector2 facing)
        {
            if (facing.y > 0f) return transformUp;
            if (facing.y < 0f) return transformDown;
            return facing.x < 0f ? transformLeft : transformRight;
        }

        private void EnterForm(bool keepState)
        {
            if (controller != null && speedMultiplier != 1f)
                controller.SpeedMultiplier = speedMultiplier;
            if (shieldController != null)
                SwapController(keepState);
        }

        // Après l'Animator : l'image de transformation gagne. Ballon de Gotenks ou étourdi : la transformation attend
        private void LateUpdate()
        {
            if (playingFrames == null || health.IsDead || StatusEffects.IsLockedOn(gameObject))
                return;
            int frame = (int)(playedTime * transformFramesPerSecond);
            playedTime += Time.deltaTime;
            if (frame < playingFrames.Length)
            {
                spriteRenderer.sprite = playingFrames[frame];
                return;
            }
            Sprite lastFrame = playingFrames[playingFrames.Length - 1];
            playingFrames = null;
            // Attaque coupée par la transformation : il repart de l'attente
            EnterForm(false);
            // Après EnterForm : changer de controller remet le sprite du prefab, l'ancienne forme se verrait une image
            spriteRenderer.sprite = lastFrame;
            if (controller != null)
                controller.IsPaused = false;
        }

        // Changer de controller remet l'Animator à zéro : les paramètres sont reposés (sinon il se tournerait vers le bas),
        // et avec keepState l'état et son avancement aussi (sinon un tir en cours serait perdu)
        private void SwapController(bool keepState)
        {
            AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
            AnimatorControllerParameter[] parameters = animator.parameters;
            var values = new float[parameters.Length];
            for (int i = 0; i < parameters.Length; i++)
            {
                int id = parameters[i].nameHash;
                switch (parameters[i].type)
                {
                    case AnimatorControllerParameterType.Float: values[i] = animator.GetFloat(id); break;
                    case AnimatorControllerParameterType.Int: values[i] = animator.GetInteger(id); break;
                    default: values[i] = animator.GetBool(id) ? 1f : 0f; break;
                }
            }

            animator.runtimeAnimatorController = shieldController;

            for (int i = 0; i < parameters.Length; i++)
            {
                int id = parameters[i].nameHash;
                switch (parameters[i].type)
                {
                    case AnimatorControllerParameterType.Float: animator.SetFloat(id, values[i]); break;
                    case AnimatorControllerParameterType.Int: animator.SetInteger(id, (int)values[i]); break;
                    case AnimatorControllerParameterType.Bool: animator.SetBool(id, values[i] > 0f); break;
                    default:
                        if (values[i] > 0f)
                            animator.SetTrigger(id);
                        break;
                }
            }
            if (keepState)
                animator.Play(state.fullPathHash, 0, state.normalizedTime);
        }
    }
}

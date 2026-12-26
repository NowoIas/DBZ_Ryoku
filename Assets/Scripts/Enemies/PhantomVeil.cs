using DBZ.Combat;
using UnityEngine;

namespace DBZ.Enemies
{
    // Fantôme (Phantom, Ghost, Poltergeist) : tant que Goku n'est pas repéré, il se promène comme les autres ennemis
    // mais on ne voit que ses yeux (1re image d'apparition). Repérage : il s'arrête et apparaît, puis poursuit.
    // Poursuite abandonnée : il disparaît (images à l'envers) et repart se promener caché. Même idée que le repli des
    // tourelles (Turret), mais elles sont fixes et sans EnemyController.
    // Invulnérable sauf entièrement apparu. Les distances sont celles de l'EnemyController (Detection / Give Up Range)
    [RequireComponent(typeof(EnemyController), typeof(Health), typeof(SpriteRenderer))]
    public class PhantomVeil : MonoBehaviour
    {
        [Tooltip("Images de l'apparition, dans l'ordre ; la 1re (les yeux) est aussi son image quand il est caché")]
        [SerializeField] private Sprite[] appearFrames;
        [Tooltip("Vitesse de l'apparition et de la disparition, en images par seconde")]
        [SerializeField, Min(0.1f)] private float appearFramesPerSecond = 10f;

        private enum Phase { Hidden, Appearing, Visible, Vanishing }
        private Phase phase;
        private float playedTime;

        private EnemyController controller;
        private Health health;
        private SpriteRenderer spriteRenderer;

        public bool IsVisible => phase == Phase.Visible;

        private void Awake()
        {
            controller = GetComponent<EnemyController>();
            health = GetComponent<Health>();
            spriteRenderer = GetComponent<SpriteRenderer>();
            SetPhase(HasFrames ? Phase.Hidden : Phase.Visible);
        }

        private void OnEnable() => controller.ChaseStarted += OnChaseStarted;

        private void OnDisable() => controller.ChaseStarted -= OnChaseStarted;

        private bool HasFrames => appearFrames != null && appearFrames.Length > 0;

        // Pause posée dès le repérage : l'EnemyController la relit aussitôt et ne fait pas un pas de plus
        private void OnChaseStarted()
        {
            if (phase == Phase.Hidden)
                SetPhase(Phase.Appearing);
        }

        private void SetPhase(Phase next)
        {
            phase = next;
            playedTime = 0f;
            health.IsInvulnerable = next != Phase.Visible;
            controller.IsPaused = next == Phase.Appearing || next == Phase.Vanishing;
        }

        // Après l'Animator : l'image du voile gagne. En ballon (Volleyball de Gotenks) : l'image du ballon reste
        // et l'apparition attend
        private void LateUpdate()
        {
            if (!HasFrames || health.IsDead || StatusEffects.IsLockedOn(gameObject))
                return;

            if (phase == Phase.Visible)
            {
                if (controller.IsChasing)
                    return;
                SetPhase(Phase.Vanishing);
            }

            if (phase == Phase.Hidden)
            {
                spriteRenderer.sprite = appearFrames[0];
                return;
            }

            int last = appearFrames.Length - 1;
            int frame = Mathf.Min((int)(playedTime * appearFramesPerSecond), last);
            spriteRenderer.sprite = appearFrames[phase == Phase.Vanishing ? last - frame : frame];
            playedTime += Time.deltaTime;
            if (playedTime * appearFramesPerSecond >= appearFrames.Length)
                SetPhase(phase == Phase.Appearing ? Phase.Visible : Phase.Hidden);
        }
    }
}

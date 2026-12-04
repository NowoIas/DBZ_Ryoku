using System.Collections;
using DBZ.Combat;
using DBZ.Player;
using DBZ.World;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DBZ.Enemies
{
    // Majin Buu (2026-12-04) : tant que Goku est changé en bonbon (CandyCurse), Buu veut le manger.
    // Il va se coller à gauche ou à droite du bonbon (EnemyController.SideOnly ; planche eat dessinée de profil seulement),
    // plus vite (speedMultiplier), sans tirer ni frapper (HoldsFire). Collé : il tend la main (eat 0, grabDuration) ;
    // bonbon encore là → attrapé et avalé (eat 1 à swallowFrame) puis Goku est envoyé dans le ventre (scène bellyScene,
    // BellyTrip) ; parti → raté, nouvel essai après retryDelay. Les coups n'interrompent pas le repas (choix util.).
    // Au retour (BellyExit), ce Buu reprend sa place et ses PV d'avant (Start). Bonbon fini : combat à distance
    [RequireComponent(typeof(EnemyController))]
    public class CandyChaser : MonoBehaviour
    {
        private static readonly int IdleState = Animator.StringToHash("Idle");
        private static readonly int MoveX = Animator.StringToHash("moveX");
        private static readonly int MoveY = Animator.StringToHash("moveY");

        [Tooltip("Vitesse de poursuite pendant le bonbon, multipliée")]
        [Min(0.1f)]
        [SerializeField] private float speedMultiplier = 1.3f;

        [Header("Repas (planche eat)")]
        [Tooltip("Tourné vers la gauche : eat_gauche_0…6")]
        [SerializeField] private Sprite[] eatLeft = new Sprite[0];
        [Tooltip("Tourné vers la droite : eat_droite_0…6")]
        [SerializeField] private Sprite[] eatRight = new Sprite[0];
        [Tooltip("Main tendue (image 0) avant d'attraper : le bonbon peut encore s'enfuir (secondes)")]
        [SerializeField] private float grabDuration = 0.3f;
        [Tooltip("Durée de chaque image du repas, de l'image 1 à la dernière (secondes)")]
        [SerializeField] private float[] eatFrameDurations = { 0.25f, 0.2f, 0.2f, 0.2f, 0.3f, 0.5f };
        [Tooltip("Dernière image jouée avant d'envoyer Goku dans le ventre (il avale)")]
        [SerializeField] private int swallowFrame = 4;
        [Tooltip("Scène du ventre (dans la liste des scènes du build)")]
        [SerializeField] private string bellyScene = "InsideBuu";
        [Tooltip("Durée du fondu au noir et du retour de l'image (secondes)")]
        [SerializeField] private float fadeDuration = 0.3f;
        [Tooltip("Raté (bonbon parti) : temps avant un nouvel essai (secondes)")]
        [SerializeField] private float retryDelay = 1f;

        private EnemyController controller;
        private Health health;
        private Animator animator;
        private SpriteRenderer spriteRenderer;
        private CandyCurse candy;
        private bool chasing;
        private Coroutine meal;
        private float nextTryTime;
        private Vector2 mealDirection;
        // Place de départ dans la scène : sert à reconnaître ce Buu au retour du ventre
        private Vector3 spawnPosition;
        // Goku envoyé dans le ventre : la scène va être déchargée, rien à remettre en ordre
        private bool sentToBelly;

        private void Awake()
        {
            controller = GetComponent<EnemyController>();
            health = GetComponent<Health>();
            animator = GetComponent<Animator>();
            spriteRenderer = GetComponent<SpriteRenderer>();
            spawnPosition = transform.position;
        }

        // Retour du ventre : ce Buu (même place de départ) reprend sa place et ses PV du moment du repas
        private void Start()
        {
            if (!BellyTrip.Returning || BellyTrip.ReturnScene != gameObject.scene.name
                || (BellyTrip.BossSpawn - spawnPosition).sqrMagnitude > 0.01f)
                return;
            BellyTrip.Returning = false;
            health.SetCurrent(BellyTrip.BossHealth);
            controller.MoveDuringSpecial(BellyTrip.BossPosition, BellyTrip.BossPosition);
            if (animator != null)
            {
                animator.SetFloat(MoveX, BellyTrip.BossFacing.x);
                animator.SetFloat(MoveY, BellyTrip.BossFacing.y);
            }
        }

        private void Update()
        {
            if (candy == null)
            {
                var player = GameObject.FindWithTag("Player");
                if (player != null)
                    candy = player.GetComponent<CandyCurse>();
            }
            bool wanted = candy != null && candy.IsCandy && !health.IsDead;
            if (wanted != chasing && meal == null)
            {
                if (wanted)
                    Begin();
                else
                    End();
            }
            if (chasing && meal == null && Time.time >= nextTryTime && !controller.IsBusy && !controller.IsPaused
                && candy.CanBeEaten && controller.TryGetPlayerDelta(out Vector2Int delta, out bool sameLevel)
                && sameLevel && delta.y == 0 && Mathf.Abs(delta.x) == 1)
            {
                meal = StartCoroutine(Meal(new Vector2(delta.x, 0f)));
            }
        }

        private void Begin()
        {
            chasing = true;
            controller.SideOnly = true;
            controller.SpeedMultiplier *= speedMultiplier;
            controller.HoldsFire = true;
        }

        private void End()
        {
            chasing = false;
            controller.SideOnly = false;
            controller.SpeedMultiplier /= speedMultiplier;
            controller.HoldsFire = false;
        }

        private IEnumerator Meal(Vector2 direction)
        {
            Sprite[] frames = direction.x < 0f ? eatLeft : eatRight;
            mealDirection = direction;
            if (frames.Length == 0)
            {
                meal = null;
                yield break;
            }
            controller.IsPaused = true;
            if (animator != null)
                animator.enabled = false;

            // Main tendue : le bonbon peut encore s'en aller
            spriteRenderer.sprite = frames[0];
            yield return new WaitForSeconds(grabDuration);
            bool caught = controller.TryGetPlayerDelta(out Vector2Int delta, out bool sameLevel)
                && sameLevel && delta == new Vector2Int((int)direction.x, 0) && candy.Swallow();
            if (!caught)
            {
                nextTryTime = Time.time + retryDelay;
                FinishMeal();
                yield break;
            }

            for (int i = 1; i <= swallowFrame && i < frames.Length; i++)
            {
                spriteRenderer.sprite = frames[i];
                yield return new WaitForSeconds(i - 1 < eatFrameDurations.Length ? eatFrameDurations[i - 1] : 0.2f);
            }
            if (SendToBelly())
            {
                // La scène va changer : Buu reste figé sur l'image d'avalement jusque-là
                yield break;
            }
            // Ventre impossible (scène absente, transition en cours) : il finit son repas et relâche le bonbon
            for (int i = swallowFrame + 1; i < frames.Length; i++)
            {
                spriteRenderer.sprite = frames[i];
                yield return new WaitForSeconds(i - 1 < eatFrameDurations.Length ? eatFrameDurations[i - 1] : 0.2f);
            }
            candy.ReleaseFromMeal();
            FinishMeal();
        }

        // Goku part dans le ventre : état de Buu et de Goku gardé (BellyTrip, PlayerState), puis fondu vers bellyScene
        private bool SendToBelly()
        {
            if (candy == null || SceneTransition.IsBusy)
                return false;
            var player = candy.gameObject;
            var playerHealth = player.GetComponent<Health>();
            var ki = player.GetComponent<PlayerKi>();
            if (playerHealth == null || ki == null)
                return false;
            if (!SceneTransition.Go(bellyScene, new SceneTransition.Arrival(), fadeDuration, fadeDuration))
                return false;
            PlayerState.Save(playerHealth, ki);
            BellyTrip.Pending = true;
            BellyTrip.Returning = false;
            BellyTrip.ReturnScene = gameObject.scene.name;
            BellyTrip.PlayerCell = player.transform.position;
            BellyTrip.BossSpawn = spawnPosition;
            BellyTrip.BossPosition = transform.position;
            BellyTrip.BossFacing = mealDirection;
            BellyTrip.BossHealth = health.Current;
            sentToBelly = true;
            return true;
        }

        // Fin du repas (réussi ou raté) ou interruption (mort, désactivé) : bonbon rendu, Buu reprend la main
        private void FinishMeal()
        {
            meal = null;
            if (candy != null && candy.IsEaten)
                candy.ReleaseFromMeal();
            controller.IsPaused = false;
            if (animator != null && !animator.enabled && !health.IsDead && gameObject.activeInHierarchy)
            {
                animator.enabled = true;
                animator.SetFloat(MoveX, mealDirection.x);
                animator.SetFloat(MoveY, 0f);
                animator.Play(IdleState, 0, 0f);
            }
        }

        // Mort, désactivé (DisappearOnDeath) : tout est rendu
        private void OnDisable()
        {
            if (sentToBelly)
                return;
            if (meal != null)
            {
                StopCoroutine(meal);
                FinishMeal();
            }
            if (chasing)
                End();
        }
    }
}

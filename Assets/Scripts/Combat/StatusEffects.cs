using System.Collections.Generic;
using UnityEngine;

namespace DBZ.Combat
{
    // États d'un personnage touché (ennemi, cible) : ajouté tout seul au premier état reçu (StatusEffects.Of).
    // Chaque état a son icône, posée sur la case au-dessus du personnage, en bas à gauche, les suivantes à sa droite
    // (prévu pour cumuler plusieurs états).
    // Étourdi (stun) : son Animator est arrêté, il ne bouge plus et n'attaque plus (EnemyController lit IsLocked) ;
    // il reçoit toujours les coups. Ballon (Volleyball de Gotenks) : son image est remplacée par le ballon ;
    // sans ballon (poing de Goten) : il reste figé sur l'image qu'il avait.
    // Saignement (épée de Trunks) / brûlure (Burning Blast) : dégâts répétés, comptés comme des coups du joueur (PlayerCombat.Hit)
    // Poison (scorpions, 2026-12-16) : dégâts répétés aussi, plus lents (teinte verte essayée puis retirée, choix util.)
    public class StatusEffects : MonoBehaviour
    {
        // Écart entre deux icônes, en pixels
        private const int IconSpacingPixels = 1;
        private const string IconSortingLayer = "foreground";
        private const int IconSortingOrder = 30;

        private class Status
        {
            public float endTime;
            public SpriteRenderer icon;
            // Dégâts par tic (0 = aucun) : saignement, brûlure
            public float damagePerTick;
            // Tics infligés par le joueur : bonus de Force (saignement de l'épée), sinon de Ki
            public bool usesForce;
            public float tickInterval;
            public float nextTickTime;
            // Icône animée (vide = icône fixe), en boucle : une image de plus à chaque tic, ou toutes les iconFrameTime secondes
            public float iconFrameTime;
            public float nextIconTime;
            public Sprite[] iconFrames;
            public int iconFrame;
        }

        // États en cours, par nom (« stun »...), dans l'ordre d'arrivée (ordre des icônes)
        private readonly List<string> order = new List<string>();
        private readonly Dictionary<string, Status> statuses = new Dictionary<string, Status>();

        private SpriteRenderer spriteRenderer;
        private Animator animator;
        private Health health;
        // Ballon : image affichée à la place du personnage (vide = figé sur son image), et son image d'avant (rendue s'il n'a pas d'Animator)
        private Sprite lockSprite;
        // Ballon animé (facultatif) : images en boucle, à la place de lockSprite
        private Sprite[] lockFrames;
        private float lockFramesPerSecond;
        private float lockAnimationStart;
        private Sprite spriteBeforeLock;
        private bool animatorWasEnabled;
        private bool isLocked;

        public const string Stun = "stun";
        public const string Bleed = "bleed";
        public const string Burn = "burn";
        public const string Poison = "poison";

        // Personnage étourdi (figé ou ballon) : ni déplacement ni attaque
        public bool IsLocked => isLocked;

        public static StatusEffects Of(Component target)
        {
            var health = target.GetComponentInParent<Health>();
            var owner = health != null ? health.gameObject : target.gameObject;
            return owner.TryGetComponent(out StatusEffects effects) ? effects : owner.AddComponent<StatusEffects>();
        }

        // Pour les scripts qui ne veulent pas ajouter le composant (EnemyController à chaque image)
        public static bool IsLockedOn(GameObject owner)
        {
            return owner.TryGetComponent(out StatusEffects effects) && effects.IsLocked;
        }

        private void Awake()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
            animator = GetComponent<Animator>();
            health = GetComponent<Health>();
            if (health != null)
                health.Died += ClearAll;
        }

        private void OnDestroy()
        {
            if (health != null)
                health.Died -= ClearAll;
        }

        public bool Has(string status)
        {
            return statuses.ContainsKey(status);
        }

        // Étourdi pendant duration secondes (relancé : la durée repart de zéro) ; ballSprite vide = figé sur son image
        // (un ballon déjà affiché le reste) ; ballFrames (facultatif) : ballon animé, en boucle
        public void Lock(float duration, Sprite ballSprite, Sprite icon, Sprite[] ballFrames = null, float framesPerSecond = 0f)
        {
            if (!isLocked)
            {
                spriteBeforeLock = spriteRenderer != null ? spriteRenderer.sprite : null;
                animatorWasEnabled = animator != null && animator.enabled;
                if (animator != null)
                    animator.enabled = false;
                isLocked = true;
            }
            if (ballSprite != null)
            {
                // Touché à nouveau : l'animation continue, sans repartir de sa première image
                if (lockSprite == null)
                    lockAnimationStart = Time.time;
                lockSprite = ballSprite;
                lockFrames = ballFrames;
                lockFramesPerSecond = framesPerSecond;
            }
            Add(Stun, duration, icon);
        }

        // Dégâts répétés (saignement, brûlure) : damagePerTick toutes les tickInterval secondes pendant duration ;
        // relancé : la durée repart de zéro, les dégâts ne s'additionnent pas (le rythme des tics continue).
        // iconFrames (facultatif) : images de l'icône, une de plus à chaque tic (remplace icon)
        public void AddDamageOverTime(string status, float duration, float damagePerTick, float tickInterval, Sprite icon,
            Sprite[] iconFrames = null, bool usesForce = false)
        {
            bool isNew = !statuses.ContainsKey(status);
            bool isAnimated = iconFrames != null && iconFrames.Length > 0 && iconFrames[0] != null;
            Add(status, duration, isAnimated ? iconFrames[0] : icon);
            var entry = statuses[status];
            if (isNew && isAnimated)
            {
                entry.iconFrames = iconFrames;
                entry.iconFrame = 0;
            }
            entry.damagePerTick = damagePerTick;
            entry.usesForce = usesForce;
            entry.tickInterval = Mathf.Max(0.05f, tickInterval);
            if (isNew)
                entry.nextTickTime = Time.time + entry.tickInterval;
        }

        // État sans dégâts à l'icône animée (gel)
        public void AddAnimated(string status, float duration, Sprite[] iconFrames, float framesPerSecond)
        {
            bool isNew = !statuses.ContainsKey(status);
            Add(status, duration, iconFrames != null && iconFrames.Length > 0 ? iconFrames[0] : null);
            if (!isNew || framesPerSecond <= 0f)
                return;
            var entry = statuses[status];
            entry.iconFrames = iconFrames;
            entry.iconFrameTime = 1f / framesPerSecond;
            entry.nextIconTime = Time.time + entry.iconFrameTime;
        }

        public void Add(string status, float duration, Sprite icon)
        {
            if (!statuses.TryGetValue(status, out var entry))
            {
                entry = new Status();
                if (icon != null)
                {
                    entry.icon = new GameObject("Status_" + status).AddComponent<SpriteRenderer>();
                    entry.icon.transform.SetParent(transform, false);
                    entry.icon.sprite = icon;
                    entry.icon.sortingLayerName = IconSortingLayer;
                    entry.icon.sortingOrder = IconSortingOrder;
                }
                statuses[status] = entry;
                order.Add(status);
            }
            entry.endTime = Time.time + duration;
            PlaceIcons();
        }

        // Public : un état coupé avant sa fin (étourdissement de la pince, Stun.EndEarly)
        public void Remove(string status)
        {
            if (!statuses.TryGetValue(status, out var entry))
                return;
            if (entry.icon != null)
                Destroy(entry.icon.gameObject);
            statuses.Remove(status);
            order.Remove(status);
            if (status == Stun)
                Unlock();
            PlaceIcons();
        }

        private void Unlock()
        {
            if (!isLocked)
                return;
            isLocked = false;
            if (animator != null)
                animator.enabled = animatorWasEnabled;
            else if (spriteRenderer != null && lockSprite != null)
                spriteRenderer.sprite = spriteBeforeLock;
            lockSprite = null;
            lockFrames = null;
        }

        // Image du ballon à cet instant (l'image fixe s'il n'est pas animé)
        private Sprite CurrentLockSprite()
        {
            if (lockFrames == null || lockFrames.Length == 0 || lockFramesPerSecond <= 0f)
                return lockSprite;
            var frame = lockFrames[Mathf.FloorToInt((Time.time - lockAnimationStart) * lockFramesPerSecond) % lockFrames.Length];
            return frame != null ? frame : lockSprite;
        }

        private void ClearAll()
        {
            foreach (var status in new List<string>(order))
                Remove(status);
        }

        private void Update()
        {
            // Copie : un tic peut mettre la cible K.O., ce qui vide la liste (ClearAll)
            foreach (var status in new List<string>(order))
            {
                if (!statuses.TryGetValue(status, out var entry) || entry.damagePerTick <= 0f)
                    continue;
                // Dernier tic compris s'il tombe pile à la fin
                while (Time.time >= entry.nextTickTime && entry.nextTickTime <= entry.endTime && statuses.ContainsKey(status))
                {
                    entry.nextTickTime += entry.tickInterval;
                    NextIconFrame(entry);
                    if (health != null && !health.IsDead)
                        PlayerCombat.Hit(health, entry.damagePerTick, usesForce: entry.usesForce);
                }
            }
            for (int i = order.Count - 1; i >= 0; i--)
            {
                var animated = statuses[order[i]];
                if (animated.iconFrameTime > 0f && Time.time >= animated.nextIconTime)
                {
                    animated.nextIconTime += animated.iconFrameTime;
                    NextIconFrame(animated);
                }
                if (Time.time >= statuses[order[i]].endTime)
                    Remove(order[i]);
            }
        }

        private static void NextIconFrame(Status entry)
        {
            if (entry.icon == null || entry.iconFrames == null || entry.iconFrames.Length == 0)
                return;
            entry.iconFrame = (entry.iconFrame + 1) % entry.iconFrames.Length;
            if (entry.iconFrames[entry.iconFrame] != null)
                entry.icon.sprite = entry.iconFrames[entry.iconFrame];
        }

        // Après l'Animator et les scripts qui changent l'image : le ballon reste affiché ; les icônes suivent le personnage
        private void LateUpdate()
        {
            if (lockSprite != null && spriteRenderer != null)
                spriteRenderer.sprite = CurrentLockSprite();
            PlaceIcons();
        }


        // Case au-dessus du personnage : la 1re icône dans son coin bas gauche, les suivantes à sa droite (pivot des icônes en bas à gauche).
        // Calée sur la position réelle (arrondie au pixel) et non sur la case : les icônes glissent avec lui pendant un pas
        // au lieu de sauter d'une case à l'autre ; à l'arrêt (centre de case), même place qu'avant.
        private void PlaceIcons()
        {
            Vector2 center = new Vector2(Mathf.Round(transform.position.x * 32f) / 32f, Mathf.Round(transform.position.y * 32f) / 32f);
            Vector2 corner = center + new Vector2(-0.5f, 0.5f);
            float x = 0f;
            foreach (var status in order)
            {
                var icon = statuses[status].icon;
                if (icon == null)
                    continue;
                icon.transform.position = new Vector3(corner.x + x / 32f, corner.y, 0f);
                x += icon.sprite.rect.width + IconSpacingPixels;
            }
        }
    }
}

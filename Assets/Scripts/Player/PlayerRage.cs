using System.Collections.Generic;
using DBZ.Combat;
using UnityEngine;

namespace DBZ.Player
{
    // Passif de rage (Gohan) : chaque coup donné ou reçu remplit une jauge ; pleine, elle déclenche toute seule la rage
    // (dégâts et vitesse augmentés) et se vide pendant sa durée. Hors combat, elle redescend doucement.
    // Réglages dans la fiche du perso (CharacterData, « Passif : rage »).
    // Jauge statique : gardée d'une scène à l'autre (portes), remise à 0 à la mort et au changement de perso
    [RequireComponent(typeof(PlayerController))]
    [RequireComponent(typeof(Health))]
    public class PlayerRage : MonoBehaviour
    {
        // Coups déjà comptés (une boule touche plusieurs cibles) : seuls les plus récents sont retenus
        private const int RememberedSources = 32;
        private static readonly List<object> countedSources = new List<object>();

        // Perso à qui appartient la jauge ; vide ou sans rage = pas de jauge
        private static CharacterData owner;
        private static float value;
        private static bool isEnraged;

        private PlayerController controller;
        private Health health;

        public static bool IsActive => owner != null && owner.hasRage;
        public static bool IsEnraged => IsActive && isEnraged;
        // Remplissage de la jauge (0 à 1)
        public static float Fill => IsActive ? Mathf.Clamp01(value / owner.rageMax) : 0f;
        public static float DamageMultiplier => IsEnraged ? owner.rageDamageMultiplier : 1f;
        // Soins des techniques du joueur (Masenko)
        public static float HealMultiplier => IsEnraged ? owner.rageHealMultiplier : 1f;
        // Rage = points de Vitesse en plus : déplacement, critiques, délais et vitesse d'attaque en profitent tous.
        // Nombre de points qui donne au déplacement le bonus réglé dans la fiche (+20 % = 200 points)
        public static float SpeedPoints => IsEnraged ? (owner.rageSpeedMultiplier - 1f) / PlayerStats.MoveSpeedPerPoint : 0f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            owner = null;
            ResetGauge();
        }

        private static void ResetGauge()
        {
            value = 0f;
            isEnraged = false;
            countedSources.Clear();
        }

        private void Awake()
        {
            controller = GetComponent<PlayerController>();
            health = GetComponent<Health>();
            // Copie de démonstration du menu de sélection : elle ne touche pas à la jauge du vrai joueur
            if (PlayerController.SpawningDemo)
                enabled = false;
        }

        private void OnEnable()
        {
            health.Damaged += OnDamaged;
            health.Died += ResetGauge;
        }

        private void OnDisable()
        {
            health.Damaged -= OnDamaged;
            health.Died -= ResetGauge;
        }

        // Chaque perte de PV compte, tics de poison / brûlure et lance-flammes compris (choix util.)
        private void OnDamaged(float amount, bool isCritical)
        {
            if (IsActive && amount > 0f)
                Add(owner.ragePerHitReceived);
        }

        // Coup donné par le joueur. source = ce qui frappe (coup, projectile, boule, tic d'un rayon) : compté une seule fois,
        // même s'il touche plusieurs cibles ou plusieurs fois ; vide = dégâts répétés d'un état, non comptés
        public static void RegisterHitGiven(object source)
        {
            if (!IsActive || isEnraged || source == null || countedSources.Contains(source))
                return;
            if (countedSources.Count >= RememberedSources)
                countedSources.RemoveAt(0);
            countedSources.Add(source);
            Add(owner.ragePerHitGiven);
        }

        // Pendant la rage la jauge ne se recharge pas : elle sert de compte à rebours
        private static void Add(float amount)
        {
            if (isEnraged)
                return;
            value = Mathf.Min(owner.rageMax, value + amount);
            if (value >= owner.rageMax)
                isEnraged = true;
        }

        private void Update()
        {
            var source = controller.character != null ? controller.character.PassiveSource : null;
            if (source != owner)
            {
                owner = source;
                ResetGauge();
            }
            if (!IsActive || health.IsDead)
                return;

            if (isEnraged)
            {
                value -= owner.rageMax / owner.rageDuration * Time.deltaTime;
                if (value <= 0f)
                    ResetGauge();
            }
            else if (value > 0f && PlayerCombat.SecondsSinceFight >= owner.rageDecayDelay)
                value = Mathf.Max(0f, value - owner.rageDecayPerSecond * Time.deltaTime);
        }
    }
}

using System;
using UnityEngine;

namespace DBZ.Combat
{
    // Points de vie de n'importe quel personnage ou objet qui peut prendre des dégâts
    public class Health : MonoBehaviour
    {
        // Moins que cela s'affiche « 0 PV » : la cible est K.O. (un coup de 99,99 sur 100 PV s'affiche 100 et la laissait en vie)
        private const float ShownAsZero = 0.5f;

        [SerializeField] private float maxHealth = 100f;

        [Tooltip("Part des PV au lancement (1 = pleins ; 0,5 = moitié, pour tester les soins)")]
        [Range(0.01f, 1f)]
        [SerializeField] private float startHealthRatio = 1f;

        [Tooltip("Allié du joueur : ses coups ne lui font rien, ses soins (Masenko…) le soignent")]
        [SerializeField] private bool isAlly;

        [Tooltip("Point visé par les rayons (pixels depuis le centre de la case) : un rayon qui touche ce personnage penche "
            + "vers ce point (grands sprites : Yakon, Cell...). 0 = centre de la case")]
        [SerializeField] private Vector2 beamAimPixels;

        // PV max réglés × bonus (points d'Endurance du joueur, PlayerStats)
        public float Max => maxHealth * maxMultiplier;
        public float BaseMax => maxHealth;
        private float maxMultiplier = 1f;
        public Vector2 BeamAimPixels => beamAimPixels;
        public float Current { get; private set; }
        public bool IsDead => Current <= 0f;
        public bool IsAlly => isAlly;

        // Invulnérable (stase des boss) : les coups ne font rien, ni clignotement ; « 0 » gris (BlockedHit)
        public bool IsInvulnerable { get; set; }
        // Plancher de PV : un coup ne descend pas en dessous (seuils de stase : un gros coup ne saute pas une phase). 0 = aucun
        public float MinHealth { get; set; }
        // Dégâts reçus × cette valeur (1 = normal ; forme bouclier du MajinShieldSoldier : moins)
        public float DamageTakenMultiplier { get; set; } = 1f;

        // Paramètres : dégâts reçus, coup critique ou non (pour l'affichage des dégâts)
        public event Action<float, bool> Damaged;
        // Paramètre : PV réellement rendus (pour l'affichage du soin)
        public event Action<float> Healed;
        public event Action Died;
        // Coup reçu pendant l'invulnérabilité (stase des boss) : sans dégâts, affiché « 0 » en gris
        public event Action BlockedHit;

        private void Awake()
        {
            Current = Max * startHealthRatio;
        }

        public void TakeDamage(float amount, bool isCritical = false)
        {
            if (IsDead || amount <= 0f)
                return;
            if (IsInvulnerable)
            {
                BlockedHit?.Invoke();
                return;
            }

            amount *= DamageTakenMultiplier;
            float before = Current;
            float floor = Current > MinHealth ? MinHealth : 0f;
            Current = Mathf.Max(floor, Current - amount);
            if (floor <= 0f && Current < ShownAsZero)
                Current = 0f;
            // Dégâts réellement reçus (un coup arrêté au seuil de stase n'affiche que ce qu'il a retiré)
            Damaged?.Invoke(before - Current, isCritical);

            if (IsDead)
                Died?.Invoke();
        }

        // Coût payé en PV (techniques de Piccolo) : refusé s'il ferait tomber à 0, ce n'est pas un coup reçu
        public bool CanSpend(float amount)
        {
            return Current > amount;
        }

        // Sans clignotement ni chiffre de dégâts (événement Damaged non déclenché)
        public bool TrySpend(float amount)
        {
            if (!CanSpend(amount))
                return false;
            Current -= amount;
            return true;
        }

        // Renvoie les PV réellement rendus (0 si déjà pleins) ; le chiffre vert n'apparaît que dans ce cas
        public float Heal(float amount)
        {
            if (IsDead || amount <= 0f)
                return 0f;
            float healed = Mathf.Min(Max, Current + amount) - Current;
            if (healed <= 0f)
                return 0f;
            Current += healed;
            Healed?.Invoke(healed);
            return healed;
        }

        // Remet une valeur gardée (passage d'une scène à l'autre), sans déclencher d'événement de dégâts
        public void SetCurrent(float value)
        {
            Current = Mathf.Clamp(value, 0f, Max);
        }

        // Retour à la vie (reformation de Kid Buu) : PV remis à amount, affiché comme un soin
        public void Revive(float amount)
        {
            Current = Mathf.Clamp(amount, 1f, Max);
            Healed?.Invoke(Current);
        }

        public void ResetHealth()
        {
            Current = Max;
        }

        // Bonus de PV max (points d'Endurance) : des PV pleins restent pleins, sinon bornés au nouveau max
        public void SetMaxMultiplier(float multiplier)
        {
            bool wasFull = Current >= Max - 0.001f;
            maxMultiplier = Mathf.Max(0.01f, multiplier);
            Current = wasFull ? Max : Mathf.Min(Current, Max);
        }
    }
}

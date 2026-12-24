using DBZ.Combat;
using UnityEngine;

namespace DBZ.Player
{
    // Passif de Trunks (« Protecteur du monde en Ruine ») : plus ses PV sont bas, plus sa Vitesse monte.
    // Rien à PV pleins, puis en ligne droite jusqu'au bonus maximum au seuil réglé dans la fiche du perso.
    // Calculé à la lecture depuis les vrais PV : rien à remettre à zéro aux soins, aux portes ou au changement de perso
    [RequireComponent(typeof(PlayerController))]
    [RequireComponent(typeof(Health))]
    public class PlayerLowHealthSpeed : MonoBehaviour
    {
        private static PlayerLowHealthSpeed current;

        private PlayerController controller;
        private Health health;

        // Points de Vitesse gagnés en ce moment (entiers : l'onglet STATS ne se redessine qu'à chaque point)
        public static float SpeedPoints => current != null ? current.Points() : 0f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => current = null;

        private void Awake()
        {
            controller = GetComponent<PlayerController>();
            health = GetComponent<Health>();
            // Copie de démonstration du menu de sélection : ses PV ne comptent pas pour le vrai joueur
            if (PlayerController.SpawningDemo)
                enabled = false;
        }

        private void OnEnable() => current = this;

        private void OnDisable()
        {
            if (current == this)
                current = null;
        }

        private float Points()
        {
            var data = controller.character != null ? controller.character.PassiveSource : null;
            if (data == null || !data.hasLowHealthSpeed || health.IsDead || health.Max <= 0f)
                return 0f;
            float missing = Mathf.InverseLerp(1f, data.lowHealthSpeedThreshold, health.Current / health.Max);
            return Mathf.Round(missing * data.lowHealthSpeedPoints);
        }
    }
}

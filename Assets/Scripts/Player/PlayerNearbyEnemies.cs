using DBZ.Combat;
using DBZ.Enemies;
using UnityEngine;

namespace DBZ.Player
{
    // Passif de Goku (« Zone de Pression » : Force) et de Vegeta (« Fierté des saiyans » : Énergie) :
    // une part de sa propre stat en plus pour chaque ennemi vivant autour du joueur. Réglages dans la fiche du perso.
    // Calculé à la lecture depuis les vrais ennemis : rien à remettre à zéro aux portes ou au changement de perso
    [RequireComponent(typeof(PlayerController))]
    [RequireComponent(typeof(Health))]
    public class PlayerNearbyEnemies : MonoBehaviour
    {
        private static PlayerNearbyEnemies current;

        private PlayerController controller;
        private Health health;
        // Lu plusieurs fois par image (dégâts, recharge du Ki, menus) : les ennemis ne sont comptés qu'une fois
        private int countedFrame = -1;
        private CharacterData countedFor;
        private int count;

        public static float ForceRatio => current != null ? current.Ratio(false) : 0f;
        public static float KiRatio => current != null ? current.Ratio(true) : 0f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => current = null;

        private void Awake()
        {
            controller = GetComponent<PlayerController>();
            health = GetComponent<Health>();
            // Copie de démonstration du menu de sélection : ses voisins ne comptent pas pour le vrai joueur
            if (PlayerController.SpawningDemo)
                enabled = false;
        }

        private void OnEnable() => current = this;

        private void OnDisable()
        {
            if (current == this)
                current = null;
        }

        private float Ratio(bool ki)
        {
            var data = controller.character != null ? controller.character.PassiveSource : null;
            if (data == null || health.IsDead)
                return 0f;
            float perEnemy = ki ? data.kiRatioPerEnemy : data.forceRatioPerEnemy;
            if (perEnemy <= 0f)
                return 0f;
            if (countedFrame != Time.frameCount || countedFor != data)
            {
                countedFrame = Time.frameCount;
                countedFor = data;
                count = Mathf.Min(data.nearbyEnemiesMax, EnemyCensus.CountAround(transform.position, data.nearbyEnemiesRange));
            }
            return perEnemy * count;
        }
    }
}

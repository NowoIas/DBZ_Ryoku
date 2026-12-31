using DBZ.Combat;
using DBZ.Items;
using DBZ.UI;
using UnityEngine;

namespace DBZ.Enemies
{
    // Zénis et XP (selon EnemyLevel) versés directement à Goku quand le boss est vaincu, sans pièces au sol : la somme est trop grosse pour les cases
    // autour de lui (3 pièces par case au plus, le reste serait perdu).
    // Sur DeathConfirmed et pas Health.Died : Kid Buu tombe à 0 PV puis se reforme, il paierait à chaque fois
    [RequireComponent(typeof(DisappearOnDeath))]
    public class BossReward : MonoBehaviour
    {
        [Tooltip("Zénis donnés à la mort du boss (classeur d'équilibrage, feuille Boss, colonne AU ; deux boss qui forment un seul combat : moitié chacun)")]
        [Min(0)] [SerializeField] private int zenis = 0;

        private DisappearOnDeath disappear;

        private void Awake() => disappear = GetComponent<DisappearOnDeath>();
        private void OnEnable() => disappear.DeathConfirmed += Pay;
        private void OnDisable() => disappear.DeathConfirmed -= Pay;

        private void Pay()
        {
            if (TryGetComponent(out EnemyLevel level))
                DBZ.Player.PlayerLevel.AddKillXp(level.XpReward);
            if (zenis <= 0)
                return;
            ZeniWallet.Add(zenis);
            PickupPopup.ShowZenis(zenis);
        }
    }
}

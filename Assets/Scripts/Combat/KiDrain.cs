using DBZ.Player;
using UnityEngine;

namespace DBZ.Combat
{
    // Coups qui font perdre du Ki en plus des PV (Yakon, Mini Yakon) : le Ki retiré = PV réellement perdus × ratio,
    // pris dans la jauge de la forme en cours du joueur (jauge vide transformé = retour en normal)
    public static class KiDrain
    {
        // Frappe la cible ; ratio 0 = coup normal. Cible sans Ki (ennemi, allié, punching-ball) : PV seulement
        public static void Hit(Health health, float damage, float ratio)
        {
            if (health == null)
                return;
            float before = health.Current;
            health.TakeDamage(damage);
            float lost = before - health.Current;
            if (ratio > 0f && lost > 0f && health.TryGetComponent(out PlayerKi ki))
                ki.Drain(lost * ratio);
        }
    }
}

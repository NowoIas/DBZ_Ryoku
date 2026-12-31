namespace DBZ.Player
{
    // Ce que fait une compétence du personnage actuel, lu dans ses vrais réglages (PlayerController.GetSkillDetails) :
    // sert à l'info-bulle du HUD. Dégâts de base, avant les points de stats (calculés par l'info-bulle)
    public class SkillDetails
    {
        public bool exists = true;     // faux : pas de technique sur cette touche (Trunks enfant, forme maximale…)
        public string cost = "";       // « 5 KI », « 15 KI + 10 KI/S », « 2 PV » ; vide = gratuit
        public float cooldown;         // pause après la compétence (s), points de Vitesse compris
        public string duration = "";   // fusion : durée
        public float damage;           // dégâts d'un coup (0 = aucun)
        public bool usesForce;         // dégâts selon la Force (épée, toupie de Piccolo), sinon selon le Ki
        public float hitInterval;      // > 0 : coups répétés (rayon tenu), temps entre deux coups (s)
        public string area = "";       // zone touchée
        public bool canCrit;           // coup qui peut être critique
        public float critChance;
        public float critMultiplier = 1f;
        public string dotLabel = "";   // SAIGNEMENT / BRULURE
        public float dotDamage;        // par tic, avant les points de stats
        public int dotTicks;
        public string heal = "";       // soin (Masenko, toupie de Piccolo)
        public string extra = "";      // effet en plus (étourdit, ballon, vol interdit…)
    }
}

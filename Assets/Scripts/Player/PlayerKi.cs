using System;
using UnityEngine;

namespace DBZ.Player
{
    // Jauges de Ki du joueur : recharge, coût des techniques et consommation pendant la transformation.
    // Une jauge par forme (normale, SSJ, SSJ3...) : en se transformant, la jauge de la forme de départ
    // paie le coût puis reste figée ; la nouvelle jauge démarre pleine et baisse seule.
    // Au retour, la jauge normale retrouve la valeur qu'elle avait au départ.
    // Le PlayerController décide des actions ; ce composant ne gère que les valeurs.
    public class PlayerKi : MonoBehaviour
    {
        public enum Form { Normal, Transforming, Transformed, Detransforming }

        // Réglages d'un palier de transformation (SSJ, puis SSJ3...)
        [Serializable]
        public class TransformationStage
        {
            public string name = "SSJ";
            // Ki payé pour atteindre ce palier
            public float cost = 10f;
            // Consommation une fois ce palier atteint (Ki par seconde)
            public float drainPerSecond = 3.33f;
        }

        [SerializeField] private float maxKi = 100f;
        // Recharge et coûts des techniques en part de la jauge max (0,03 = 3 %) : ils suivent la jauge quand les points de Ki
        // l'agrandissent. Les transformations et la fusion gardent un coût fixe en Ki
        [Tooltip("Part de la jauge max rechargée par seconde, sans point de Ki")]
        [SerializeField, Range(0f, 1f)] private float regenRatioPerSecond = 0.045f;
        // La recharge reprend ce délai (en secondes) après la dernière technique (Ki Blast, Kamehameha)
        [SerializeField] private float regenDelayAfterKiBlast = 0.5f;
        [SerializeField, Range(0f, 1f)] private float kiBlastCostRatio = 0.01f;
        // Genkidama : coût payé à l'appui (perdu si la charge est annulée)
        [SerializeField, Range(0f, 1f)] private float genkidamaCostRatio = 0.07f;
        // Paliers dans l'ordre : chacun n'est accessible que depuis le précédent.
        // SSJ : 3,33 Ki/s = 30 s pour une jauge pleine ; SSJ3 : 5 Ki/s = 20 s
        [SerializeField] private TransformationStage[] transformations =
        {
            new TransformationStage { name = "SSJ", cost = 10f, drainPerSecond = 3.33f },
            new TransformationStage { name = "SSJ3", cost = 20f, drainPerSecond = 5f },
        };

        // Ki max du prefab × bonus des points de Ki (PlayerStats, réglé par le PlayerController)
        public float Max => maxKi * maxMultiplier;
        public float BaseMax => maxKi;
        // Recharge du Ki par seconde, points de Ki compris (extension du HUD)
        public float RegenPerSecond => Max * regenRatioPerSecond * PlayerStats.KiRegenMultiplier;
        private float maxMultiplier = 1f;
        // Ki de la forme actuelle : c'est lui que paient les techniques et la transformation suivante
        public float Current
        {
            get => stageKi[Level];
            private set => stageKi[Level] = value;
        }
        public Form CurrentForm { get; private set; } = Form.Normal;
        // Palier atteint ou en cours d'atteinte : 0 = forme normale, 1 = SSJ, 2 = SSJ3...
        public int Level { get; private set; }
        public int StageCount => transformations.Length;

        // Info-bulle des compétences (HUD)
        public float KiBlastCost => Share(kiBlastCostRatio);
        public float GenkidamaCost => Share(genkidamaCostRatio);
        // Ki que représente une part de la jauge max (coûts des techniques réglés dans la fiche du perso)
        public float Share(float ratio) => Max * ratio;
        public TransformationStage GetStage(int stage) => stage >= 1 && stage <= transformations.Length ? transformations[stage - 1] : null;

        public bool CanFireKiBlast => Current >= KiBlastCost;
        public bool CanFireGenkidama => Current >= GenkidamaCost;
        public bool CanSpend(float cost) => Current >= cost;
        // Depuis la forme normale ou un palier déjà atteint, s'il reste un palier au-dessus
        public bool CanTransform => CanTransformTo(Level + 1);

        // Vers un palier précis au-dessus du palier actuel (Gogeta saute le palier 2 : SSJ → SSJ4) ;
        // le coût est celui du palier visé
        public bool CanTransformTo(int stage)
        {
            return (CurrentForm == Form.Normal || CurrentForm == Form.Transformed)
                   && stage > Level && stage <= transformations.Length
                   && (!UsesKi || Current >= transformations[stage - 1].cost);
        }
        // Faux pour un personnage qui paie en PV (Piccolo) : ses transformations ne coûtent ni ne consomment de Ki,
        // elles durent jusqu'au retour volontaire. Réglé par le PlayerController selon la fiche du personnage
        public bool UsesKi { get; set; } = true;
        // Jamais vide sans Ki (Piccolo) : pas de retour forcé
        public bool IsDepleted => UsesKi && Current <= 0f;

        // Une valeur par forme : [0] = normale (bleue), [1] = SSJ (jaune), [2] = SSJ3 (orange)...
        private float[] stageKi;

        private bool isFiringKiBlast;
        // Kamehameha en cours (charge ou rayon) : la recharge est coupée
        private bool isUsingKamehameha;
        // Rayon sorti : le Ki baisse en continu
        private bool isKamehamehaBeamActive;
        // Ki par seconde du rayon en cours
        private float beamDrainPerSecond;
        // Genkidama en cours (charge et visée) : la recharge est coupée
        private bool isUsingGenkidama;
        // Fin de la dernière technique (Ki Blast ou Kamehameha) : la recharge reprend après un délai
        private float lastTechniqueEndTime = float.NegativeInfinity;

        private void Awake()
        {
            stageKi = new float[transformations.Length + 1];
            stageKi[0] = Max;
        }

        // Ki d'une forme (0 = normale), pour l'affichage des jauges
        public float GetStageKi(int stage)
        {
            return stageKi[stage];
        }

        // Copie du Ki de chaque forme, pour le garder d'une scène à l'autre (PlayerState)
        public float[] GetAllStageKi()
        {
            return (float[])stageKi.Clone();
        }

        // Remet le Ki gardé et la forme (0 = normale) en arrivant dans une nouvelle scène, sans animation.
        // Une porte ne se prend qu'en marchant : jamais en pleine transformation ni pendant une technique
        // Points de Ki (PlayerStats) : une jauge pleine reste pleine, les autres gardent leur valeur (bornée au nouveau max)
        public void SetMaxMultiplier(float multiplier)
        {
            float oldMax = Max;
            maxMultiplier = Mathf.Max(0.01f, multiplier);
            if (stageKi == null) return;   // avant Awake : Awake remplira la jauge au nouveau max
            for (int stage = 0; stage < stageKi.Length; stage++)
                stageKi[stage] = stageKi[stage] >= oldMax - 0.001f ? Max : Mathf.Min(stageKi[stage], Max);
        }

        public void Restore(float[] savedStageKi, int formLevel)
        {
            for (int stage = 0; stage < stageKi.Length && stage < savedStageKi.Length; stage++)
                stageKi[stage] = savedStageKi[stage];
            Level = Mathf.Clamp(formLevel, 0, transformations.Length);
            CurrentForm = Level > 0 ? Form.Transformed : Form.Normal;
        }

        private void Update()
        {
            if (isKamehamehaBeamActive)
                Current = Mathf.Max(0f, Current - beamDrainPerSecond * Time.deltaTime);

            if (CurrentForm == Form.Transformed && UsesKi)
            {
                Current = Mathf.Max(0f, Current - transformations[Level - 1].drainPerSecond * Time.deltaTime);
            }
            else if (CurrentForm == Form.Normal && !isFiringKiBlast && !isUsingKamehameha && !isUsingGenkidama
                     && Time.time - lastTechniqueEndTime >= regenDelayAfterKiBlast)
            {
                // Points de Ki (PlayerStats) : recharge plus rapide
                Current = Mathf.Min(Max, Current + RegenPerSecond * Time.deltaTime);
            }
        }

        // Paramètre : Ki réellement retiré (chiffre de perte de Ki au-dessus du joueur)
        public event Action<float> Drained;

        // Ki retiré par un coup ennemi (Yakon) : jauge de la forme en cours, jamais sous 0.
        // Personnage qui paie en PV (Piccolo) : rien. Renvoie le Ki réellement retiré
        public float Drain(float amount)
        {
            if (!UsesKi || amount <= 0f || Current <= 0f)
                return 0f;
            float drained = Mathf.Min(Current, amount);
            Current -= drained;
            Drained?.Invoke(drained);
            return drained;
        }

        // À appeler au début de l'animation de tir : paie le coût et coupe la recharge
        public bool TryStartKiBlast()
        {
            return TryStartKiBlast(KiBlastCost);
        }

        // Tir avec un coût propre (Burning Blast de Trunks) : même recharge coupée que le Ki Blast, EndKiBlast à la fin
        public bool TryStartKiBlast(float cost)
        {
            if (Current < cost)
                return false;

            Current -= cost;
            isFiringKiBlast = true;
            return true;
        }

        // À appeler à la fin de l'animation de tir : le délai avant recharge démarre
        public void EndKiBlast()
        {
            isFiringKiBlast = false;
            lastTechniqueEndTime = Time.time;
        }

        // À appeler au début de la charge du Kamehameha : paie le coût et coupe la recharge
        public bool TryStartKamehameha(float cost)
        {
            if (!CanSpend(cost))
                return false;

            Current -= cost;
            isUsingKamehameha = true;
            return true;
        }

        // À appeler quand le rayon sort : le Ki baisse tant qu'il est maintenu
        public void StartKamehamehaBeam(float drainPerSecond)
        {
            beamDrainPerSecond = drainPerSecond;
            isKamehamehaBeamActive = true;
        }

        // À appeler au relâchement (ou quand le Ki est épuisé) : le délai avant recharge démarre
        public void EndKamehameha()
        {
            isUsingKamehameha = false;
            isKamehamehaBeamActive = false;
            lastTechniqueEndTime = Time.time;
        }

        // À appeler à l'appui : paie le coût et coupe la recharge
        public bool TryStartGenkidama()
        {
            if (!CanFireGenkidama)
                return false;

            Current -= GenkidamaCost;
            isUsingGenkidama = true;
            return true;
        }

        // À appeler au relâchement (lancé ou annulé) : le délai avant recharge démarre
        public void EndGenkidama()
        {
            isUsingGenkidama = false;
            lastTechniqueEndTime = Time.time;
        }

        public bool TryStartTransformation()
        {
            return TryStartTransformation(Level + 1);
        }

        public bool TryStartTransformation(int stage)
        {
            if (!CanTransformTo(stage))
                return false;

            // La jauge de la forme de départ paie le coût puis reste figée ;
            // celle du palier atteint démarre pleine
            if (UsesKi)
                Current -= transformations[stage - 1].cost;
            Level = stage;
            Current = Max;
            CurrentForm = Form.Transforming;
            return true;
        }

        public void CompleteTransformation()
        {
            CurrentForm = Form.Transformed;
        }

        public void StartDetransformation()
        {
            CurrentForm = Form.Detransforming;
        }

        // Retour direct à la forme normale, quel que soit le palier : la jauge normale reprend
        // la valeur gardée au départ ; celles des paliers sont vidées
        public void CompleteDetransformation()
        {
            for (int stage = 1; stage < stageKi.Length; stage++)
                stageKi[stage] = 0f;
            Level = 0;
            CurrentForm = Form.Normal;
        }
    }
}

using System;
using UnityEngine;

namespace DBZ.Quests
{
    // Fiche d'une quête (Create > DBZ > Quest) : textes, objectifs et récompenses.
    // L'avancement est gardé à part (QuestLog). Textes en majuscules sans accents à l'affichage (police font1).
    [CreateAssetMenu(menuName = "DBZ/Quest", fileName = "Quest")]
    public class QuestData : ScriptableObject
    {
        [Serializable]
        public struct Goal
        {
            [Tooltip("Ex. DRAGON BALLS TROUVEES")]
            public string label;
            [Tooltip("Nombre à atteindre (1 = une action, sans compte affiché)")]
            [Min(1)] public int required;
        }

        public string title = "QUETE";
        [Tooltip("Quête principale (« ! » or) ; sinon secondaire (« ? » bleu)")]
        public bool isMain;
        [Tooltip("PNJ qui donne la quête")]
        public string npc = "";
        [Tooltip("Lieu")]
        public string place = "";
        [TextArea(2, 5)]
        public string description = "";
        [Tooltip("Le 1er objectif donne la barre et le compte de la carte repliée")]
        public Goal[] goals = { new Goal { label = "OBJECTIF", required = 1 } };
        [Header("Récompenses")]
        public int zeniReward;
        public int xpReward;
    }
}

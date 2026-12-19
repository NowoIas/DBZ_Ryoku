using System;
using System.Collections.Generic;
using UnityEngine;

namespace DBZ.Quests
{
    // Journal des quêtes : quêtes reçues et leur avancement (un nombre par objectif).
    // Statique : gardé d'une scène à l'autre et à la mort, vidé à chaque lancement du mode Play.
    // Une quête est terminée quand tous ses objectifs sont atteints.
    // Pas encore de PNJ ni de dialogues : rien n'avance tout seul, les quêtes de test sont données au départ.
    public static class QuestLog
    {
        public class Entry
        {
            public QuestData Quest;
            public int[] Progress;

            public bool IsDone
            {
                get
                {
                    for (int i = 0; i < Quest.goals.Length; i++)
                        if (Progress[i] < Quest.goals[i].required) return false;
                    return true;
                }
            }
        }

        private static readonly List<Entry> entries = new List<Entry>();
        private static bool started;

        public static event Action Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            entries.Clear();
            started = false;
            Changed = null;
        }

        // Quêtes en cours ou terminées, dans l'ordre où elles ont été reçues
        public static List<Entry> InProgress => entries.FindAll(e => !e.IsDone);
        public static List<Entry> Done => entries.FindAll(e => e.IsDone);

        // Quêtes de départ (test), données une seule fois par partie
        public static void EnsureStarted(IEnumerable<(QuestData quest, int[] progress)> startingQuests)
        {
            if (started) return;
            started = true;
            foreach (var (quest, progress) in startingQuests)
            {
                if (quest == null) continue;
                Add(quest);
                if (progress == null) continue;
                for (int i = 0; i < progress.Length; i++) SetProgress(quest, i, progress[i]);
            }
        }

        public static Entry Find(QuestData quest) => entries.Find(e => e.Quest == quest);

        public static void Add(QuestData quest)
        {
            if (quest == null || Find(quest) != null) return;
            entries.Add(new Entry { Quest = quest, Progress = new int[quest.goals.Length] });
            Changed?.Invoke();
        }

        public static void SetProgress(QuestData quest, int goal, int value)
        {
            var entry = Find(quest);
            if (entry == null || goal < 0 || goal >= entry.Progress.Length) return;
            entry.Progress[goal] = Mathf.Clamp(value, 0, quest.goals[goal].required);
            Changed?.Invoke();
        }

        public static void AddProgress(QuestData quest, int goal, int amount = 1)
        {
            var entry = Find(quest);
            if (entry != null && goal >= 0 && goal < entry.Progress.Length)
                SetProgress(quest, goal, entry.Progress[goal] + amount);
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;

namespace DBZ.Social
{
    // Liste d'amis de l'onglet SOCIAL. Le jeu est solo : ce sont des amis de test, pour la forme.
    // Statique : gardée d'une scène à l'autre et à la mort, vidée à chaque lancement du mode Play.
    public static class FriendList
    {
        public enum Status { Online, Idle, Offline }

        [Serializable]
        public class Friend
        {
            public string name = "AMI";
            [Tooltip("Tête 20×20 (en ligne / en quête)")]
            public Sprite portrait;
            [Tooltip("Même tête, grisée (hors ligne)")]
            public Sprite portraitOffline;
            [Min(1)] public int level = 1;
            public Status status;
        }

        private static readonly List<Friend> friends = new List<Friend>();
        private static bool started;

        public static event Action Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            friends.Clear();
            started = false;
            Changed = null;
        }

        // Amis en ligne / en quête d'abord, hors ligne ensuite (ordre de la liste gardé dans chaque groupe)
        public static List<Friend> Sorted
        {
            get
            {
                var list = friends.FindAll(f => f.status != Status.Offline);
                list.AddRange(friends.FindAll(f => f.status == Status.Offline));
                return list;
            }
        }

        public static int Count => friends.Count;
        public static int OnlineCount => friends.FindAll(f => f.status != Status.Offline).Count;

        // Amis de départ (test), donnés une seule fois par partie
        public static void EnsureStarted(IEnumerable<Friend> startingFriends)
        {
            if (started) return;
            started = true;
            foreach (var f in startingFriends)
                if (f != null) friends.Add(new Friend { name = f.name, portrait = f.portrait, portraitOffline = f.portraitOffline, level = f.level, status = f.status });
            Changed?.Invoke();
        }

        public static void Remove(Friend friend)
        {
            if (friends.Remove(friend)) Changed?.Invoke();
        }
    }
}

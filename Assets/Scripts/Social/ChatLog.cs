using System;
using System.Collections.Generic;
using UnityEngine;

namespace DBZ.Social
{
    // Messages du chat (Entrée). Statique : gardés d'une scène à l'autre et à la mort, vidés à chaque lancement du Play.
    // Messages du joueur (« GOKU : texte ») ou du jeu (en or, sans nom) : AddSystem pour les futurs zénis, combats…
    public static class ChatLog
    {
        public const int MaxMessages = 100;
        public const int MaxLength = 120;

        // Canal d'un message : sur la carte (bulle sous le perso), général (autre couleur), groupe (plus tard), privé (à un ami)
        public enum Channel { Map, General, Group, Private }

        public class Message
        {
            public Channel channel;
            public string recipient;   // canal Privé : nom de l'ami
            public string author;   // vide = message du jeu
            public string text;
            public float time;      // Time.unscaledTime à l'arrivée (effacement du chat fermé)
            public bool IsSystem => string.IsNullOrEmpty(author);
        }

        private static readonly List<Message> messages = new List<Message>();
        public static IReadOnlyList<Message> Messages => messages;
        public static event Action Changed;

        public static void AddPlayer(string author, string text, Channel channel = Channel.Map, string recipient = null) => Add(author, text, channel, recipient);
        public static void AddSystem(string text) => Add("", text, Channel.Map, null);

        private static void Add(string author, string text, Channel channel, string recipient)
        {
            text = text?.Trim();
            if (string.IsNullOrEmpty(text)) return;
            if (text.Length > MaxLength) text = text.Substring(0, MaxLength);
            messages.Add(new Message { author = author, text = text, time = Time.unscaledTime, channel = channel, recipient = recipient });
            if (messages.Count > MaxMessages) messages.RemoveAt(0);
            Changed?.Invoke();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            messages.Clear();
            Changed = null;
        }
    }
}

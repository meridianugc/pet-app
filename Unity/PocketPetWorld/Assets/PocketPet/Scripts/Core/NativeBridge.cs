using System.Runtime.InteropServices;
using UnityEngine;

namespace PocketPet
{
    /// Talks to the native SwiftUI app that hosts this Unity world.
    /// Outgoing: events such as a new "first" or care stats, as a topic plus JSON.
    /// Incoming: the native app calls UnitySendMessage("PocketPetWorld", "Receive", "topic|json").
    public class NativeBridge : MonoBehaviour
    {
#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")]
        static extern void PocketPetSendToNative(string topic, string json);
#endif

        public static System.Action<string, string> Received;

        public static void Send(string topic, string json)
        {
#if UNITY_IOS && !UNITY_EDITOR
            try { PocketPetSendToNative(topic, json); }
            catch (System.EntryPointNotFoundException) { }
#else
            Debug.Log($"[PocketPet] -> native {topic}: {json}");
#endif
        }

        /// Called by the native app.
        public void Receive(string message)
        {
            int split = message.IndexOf('|');
            string topic = split < 0 ? message : message.Substring(0, split);
            string json = split < 0 ? "" : message.Substring(split + 1);
            Received?.Invoke(topic, json);
        }
    }
}

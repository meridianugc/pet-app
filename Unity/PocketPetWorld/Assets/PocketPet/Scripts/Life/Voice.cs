using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Spoken lines through the iPhone's built-in voices: free and offline. Each person keeps
    /// the same voice (picked from their look), and lines are cleaned up before they're read.
    public static class Voice
    {
#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void PocketPetSpeak(string text, int female, int variant, float pitch, float rate, float volume, int interrupt);
        [DllImport("__Internal")] static extern void PocketPetStopSpeaking();
#endif
        public static bool On = true;
        static float lastAt = -9;

        public static void Say(string text, bool female, int variant, float pitch, float rate = 1f, float volume = 1f, bool interrupt = false)
        {
            if (!On || string.IsNullOrEmpty(text)) return;
            text = Clean(text);
            if (text.Length == 0) return;
            if (!interrupt && Time.unscaledTime - lastAt < 0.25f) return;
            lastAt = Time.unscaledTime;
#if UNITY_IOS && !UNITY_EDITOR
            try { PocketPetSpeak(text, female ? 1 : 0, variant, Mathf.Clamp(pitch, 0.5f, 2f), Mathf.Clamp(rate, 0.5f, 1.4f), Mathf.Clamp01(volume), interrupt ? 1 : 0); }
            catch (System.EntryPointNotFoundException) { On = false; }
#else
            Debug.Log("[Voice] " + (female ? "F" : "M") + variant + ": " + text);
#endif
        }

        public static void Stop()
        {
#if UNITY_IOS && !UNITY_EDITOR
            try { PocketPetStopSpeaking(); } catch (System.EntryPointNotFoundException) { }
#endif
        }

        /// Reads what someone says out loud: their own voice, pitch and pace, quieter when far.
        public static void Of(Avatar who, string text, Vector3 listener, bool interrupt = false)
        {
            if (who == null) return;
            float d = (who.transform.position - listener).magnitude;
            if (d > 16) return;
            int seed = Mathf.Abs(who.GetInstanceID() * 7919 + who.Model.GetHashCode());
            float pitch = 0.88f + (seed % 23) / 100f + (who.Female ? 0.06f : -0.04f);
            float rate = 0.96f + (seed % 9) / 100f;
            Say(text, who.Female, seed / 23, pitch, rate, Mathf.Lerp(1f, 0.35f, d / 16f), interrupt);
        }

        /// Drops quotes, stage directions like *knock knock*, prices' "$" and dots used as separators.
        static string Clean(string s)
        {
            var b = new StringBuilder();
            bool star = false;
            foreach (char c in s)
            {
                if (c == '*') { star = !star; continue; }
                if (star) continue;
                if (c == '"' || c == '“' || c == '”' || c == '·') { b.Append(' '); continue; }
                if (c == '$') { b.Append(' '); continue; }
                b.Append(c);
            }
            return b.ToString().Trim();
        }
    }
}

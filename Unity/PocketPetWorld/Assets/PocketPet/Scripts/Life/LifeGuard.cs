using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace PocketPet
{
    /// A safety net for the game loop. Every system's tick runs inside its own try/catch, so one
    /// broken system (say, combat) can't stop the rest of the frame: you can still walk, the clock
    /// still runs and the joystick still reaches your character. The first error from each system
    /// is logged with its stack, written to errors.txt and shown once as a short toast, so a
    /// screenshot tells us where to look.
    public partial class Life
    {
        readonly Dictionary<string, int> glitchCount = new Dictionary<string, int>();

        /// Every distinct error this session, for the test tours: "where: Type: message".
        public readonly List<string> Glitches = new List<string>();

        void Broke(string where, Exception e)
        {
            glitchCount.TryGetValue(where, out int n);
            glitchCount[where] = n + 1;
            if (n > 0) return;
            string line = where + ": " + e.GetType().Name + ": " + e.Message;
            Glitches.Add(line + "\n" + e.StackTrace);
            Debug.LogError("[PocketPet] Glitch in " + line + "\n" + e);
            try
            {
                var path = Path.Combine(Application.persistentDataPath, "errors.txt");
                if (!File.Exists(path) || new FileInfo(path).Length < 200000)
                    File.AppendAllText(path, DateTime.Now.ToString("yyyy-MM-dd HH:mm") + "  " + line + "\n" + e.StackTrace + "\n\n");
            }
            catch { }
            try
            {
                string msg = e.Message.Length > 70 ? e.Message.Substring(0, 70) + "..." : e.Message;
                Toast("Glitch skipped (" + where + "): " + e.GetType().Name + " " + msg, true);
            }
            catch { }
        }

        int GlitchesIn(string where) => glitchCount.TryGetValue(where, out int n) ? n : 0;

        /// Combat failed this frame. Never leave the aim ring or a held Fire button up on screen,
        /// and if it keeps failing, put the gun away and clear the fight so it can start clean.
        void CombatFailSafe()
        {
            firing = false;
            try { if (reticle != null) reticle.gameObject.SetActive(false); } catch { }
            try { You.AimYaw = null; } catch { }
            if (GlitchesIn("CombatTick") < 20) return;
            gunOut = false; lockFoe = null; lockTarget = -1;
            try { ClearFoes(); } catch { foes.Clear(); }
        }
    }
}

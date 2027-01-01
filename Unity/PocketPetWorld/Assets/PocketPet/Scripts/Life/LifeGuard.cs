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
            firing = false; aimHeld = aimOn = false;
            try { if (reticle != null) reticle.gameObject.SetActive(false); } catch { }
            try { You.AimYaw = null; } catch { }
            if (GlitchesIn("CombatTick") < 20) return;
            gunOut = false; lockFoe = null; lockTarget = -1;
            try { ClearFoes(); } catch { foes.Clear(); }
        }
    }
}

namespace PocketPet
{
    /// Memory diet for the built world. Every mesh the game builds in code keeps a spare copy in main
    /// memory unless told not to, and on iPhone (where the graphics card shares the same memory) that
    /// spare copy is pure waste once the shape is on screen: nothing looks different without it. After
    /// the world is built, this hands every finished, still-readable world mesh to the graphics card
    /// only. It leaves alone anything code reads or reshapes later: cars (paint and body kits), people
    /// and animals (outfits are cut from their meshes), skinned meshes and collider meshes.
    public static class MeshDiet
    {
        public static bool Off;   // the wall-audit tour reads meshes back

        public static (int count, long bytes) Release(UnityEngine.Transform root)
        {
            if (Off) return (0, 0); KitLater.All();
            var keep = new System.Collections.Generic.HashSet<UnityEngine.Mesh>();
            foreach (var c in root.GetComponentsInChildren<UnityEngine.MeshCollider>(true)) if (c.sharedMesh != null) keep.Add(c.sharedMesh);
            foreach (var s in root.GetComponentsInChildren<UnityEngine.SkinnedMeshRenderer>(true)) if (s.sharedMesh != null) keep.Add(s.sharedMesh);
            foreach (var a in root.GetComponentsInChildren<Avatar>(true))
                foreach (var f in a.GetComponentsInChildren<UnityEngine.MeshFilter>(true)) if (f.sharedMesh != null) keep.Add(f.sharedMesh);
            foreach (var car in root.GetComponentsInChildren<Car>(true))
                foreach (var f in car.GetComponentsInChildren<UnityEngine.MeshFilter>(true)) if (f.sharedMesh != null) keep.Add(f.sharedMesh);
            foreach (var cd in root.GetComponentsInChildren<CarDress>(true))
                foreach (var f in cd.GetComponentsInChildren<UnityEngine.MeshFilter>(true)) if (f.sharedMesh != null) keep.Add(f.sharedMesh);
            foreach (var an in root.GetComponentsInChildren<UnityEngine.Animator>(true))
                foreach (var f in an.GetComponentsInChildren<UnityEngine.MeshFilter>(true)) if (f.sharedMesh != null) keep.Add(f.sharedMesh);
            int n = 0; long bytes = 0;
            var done = new System.Collections.Generic.HashSet<UnityEngine.Mesh>();
            foreach (var f in root.GetComponentsInChildren<UnityEngine.MeshFilter>(true))
            {
                var m = f.sharedMesh;
                // Only shapes the game built itself this run (their ids are negative). Shapes loaded from the
                // app's model files are shared with things built later, which may still need to read them.
                if (m == null || m.GetInstanceID() >= 0 || !m.isReadable || MeshPack.Live.Contains(m) || keep.Contains(m) || !done.Add(m)) continue;
                bytes += UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(m);
                MeshPack.Finish(m);
                n++;
            }
            return (n, bytes);
        }
    }
}

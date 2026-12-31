using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.Profiling;

namespace PocketPet
{
    /// Test tour "awaymem": what being somewhere else and coming home again leaves in memory, with no flying at all: Palm Shores first,
    /// then Eastgate twice. Uses nothing but what older versions of the game have too, so the same trip can be compared.
    public partial class Life
    {
        /// How many things stand under each branch of the world, and how many of each surface there are.
        static Dictionary<string, int> StandCount()
        {
            var d = new Dictionary<string, int>(); void Add(string k, int n) { d.TryGetValue(k, out int was); d[k] = was + n; }
            string Plain(string s) => new string(s.Select(c => char.IsDigit(c) ? '#' : c).ToArray());
            void Walk(Transform t, string path, int deep) { path += "/" + Plain(t.name); if (deep == 4 || t.childCount == 0) { Add(path, t.GetComponentsInChildren<Transform>(true).Length); return; } Add(path, 1); foreach (Transform c in t) Walk(c, path, deep + 1); }
            foreach (var t in Resources.FindObjectsOfTypeAll<Transform>()) if (t.parent == null && t.gameObject.scene.IsValid()) Walk(t, "", 0);
            foreach (var m in Resources.FindObjectsOfTypeAll<Material>()) Add("surface " + Plain(m.name), 1);
            return d;
        }
        static string WhoGrew(Dictionary<string, int> was, Dictionary<string, int> now, int show = 14)
        {
            var l = now.Keys.Union(was.Keys).Select(k => (k, n: (now.TryGetValue(k, out int a) ? a : 0) - (was.TryGetValue(k, out int b) ? b : 0))).Where(x => x.n != 0).ToList();
            return "  more: " + string.Join("; ", l.Where(x => x.n > 0).OrderByDescending(x => x.n).Take(show).Select(x => $"{x.k} +{x.n}")) + "\n  fewer: " + string.Join("; ", l.Where(x => x.n < 0).OrderBy(x => x.n).Take(show / 2).Select(x => $"{x.k} {x.n}"));
        }

        IEnumerator AwayMemShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); long first = 0, last = 0; Dictionary<string, int> was = null; void Write(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "awaymem-report.txt"), log.ToString()); }
            IEnumerator Rest(float seconds) { float t = 0; while (t < seconds) { t += Time.unscaledDeltaTime; yield return null; } }
            IEnumerator Weigh(string where, bool home)
            {
                var op = Resources.UnloadUnusedAssets(); while (!op.isDone) yield return null; GC.Collect(); yield return null; long now = HeldMB(); if (first == 0) first = last = now;
                Write($"{where}: ALL {now} MB ({now - last:+0;-0;0} since the last, {now - first:+0;-0;0} in all), engine {Profiler.GetTotalAllocatedMemoryLong() >> 20} of {Profiler.GetTotalReservedMemoryLong() >> 20}, scripts {GC.GetTotalMemory(false) >> 20} of {Profiler.GetMonoHeapSizeLong() >> 20}, land beyond the map {(Beyond.Built ? "up" : "not up")}"); last = now;
                if (home) { var n = StandCount(); if (was != null) Write(WhoGrew(was, n)); was = n; }
            }
            Hud.CloseModal(); You.ResetAll(); if (InCar) ExitCar(); Save.wanted = 0; Save.heat = 0; Save.money = 90000000; Save.day = 23; Save.minute = 14 * 60; Rig.Bounds = Town.CamBounds; BuyBiz("eastgate"); Hud.CloseModal(); Save.fieldTier = 3; ApplyField(); FieldTick();
            var door = new Vector3(4, 0, -12); void Stand(Vector3 at) { You.Place(at, 0); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Snap(); }
            Stand(door); yield return Rest(100); yield return Weigh("home, fresh", true); yield return Rest(60); yield return Weigh("home, a minute later", true);
            foreach (var (name, at) in new[] { ("Palm Shores", new Vector3(200, 0, -650)), ("Eastgate", new Vector3(1664, 0, 1040)), ("Eastgate again", new Vector3(1664, 0, 1040)) })
            {
                Stand(at); float up = 0; for (float t = 0; t < 100; t += Time.unscaledDeltaTime) { if (Beyond.Built && up == 0) up = t; yield return null; }
                yield return Weigh(name, false); Stand(door); yield return Rest(130); yield return Weigh("  home after " + name, true);
            }
            Write("DONE");
        }
    }
}

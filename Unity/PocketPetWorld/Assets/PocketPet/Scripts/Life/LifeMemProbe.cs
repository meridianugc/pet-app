using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Profiling;

namespace PocketPet
{
    /// Test tour "memprobe": memory at home after loading, with a breakdown by place.
    public partial class Life
    {
        /// Where the memory goes: meshes by the place that holds them, the biggest textures, and
        /// meshes no renderer uses at all (left behind).
        static void Breakdown(StringBuilder log)
        {
            long MBf(long b) => b / (1024 * 1024);
            var seen = new HashSet<Mesh>();
            var byPlace = new Dictionary<string, long>();
            var byPlaceOff = new Dictionary<string, long>();
            foreach (var f in Resources.FindObjectsOfTypeAll<MeshFilter>())
            {
                var m = f.sharedMesh;
                if (m == null || !f.gameObject.scene.IsValid() || !seen.Add(m)) continue;
                long size = Profiler.GetRuntimeMemorySizeLong(m);
                var t = f.transform; var path = new List<string>();
                while (t != null) { path.Insert(0, t.name); t = t.parent; }
                string place = string.Join("/", path.GetRange(0, Mathf.Min(3, path.Count - 1)));
                var dict = f.gameObject.activeInHierarchy ? byPlace : byPlaceOff;
                dict.TryGetValue(place, out long had); dict[place] = had + size;
            }
            long all = 0, orphans = 0; int orphanCount = 0;
            foreach (var m in Resources.FindObjectsOfTypeAll<Mesh>())
            {
                long size = Profiler.GetRuntimeMemorySizeLong(m); all += size;
                if (!seen.Contains(m)) { orphans += size; orphanCount++; }
            }
            log.AppendLine("MESHES " + MBf(all) + " MB in all; " + MBf(orphans) + " MB in " + orphanCount + " meshes no renderer in the scene uses");
            void Top(string title, Dictionary<string, long> d)
            {
                var list = new List<KeyValuePair<string, long>>(d); list.Sort((x, y) => y.Value.CompareTo(x.Value));
                long sum = 0; foreach (var kv in list) sum += kv.Value;
                log.AppendLine(title + " (" + MBf(sum) + " MB)");
                for (int i = 0; i < Mathf.Min(45, list.Count); i++) log.AppendLine("   " + MBf(list[i].Value).ToString().PadLeft(5) + " MB  " + list[i].Key);
            }
            Top("Meshes shown, by place", byPlace);
            Top("Meshes hidden (inactive), by place", byPlaceOff);
            var tex = new List<(long, string)>();
            long texAll = 0;
            foreach (var t in Resources.FindObjectsOfTypeAll<Texture>()) { long s = Profiler.GetRuntimeMemorySizeLong(t); texAll += s; tex.Add((s, t.name + " " + t.width + "x" + t.height)); }
            tex.Sort((x, y) => y.Item1.CompareTo(x.Item1));
            log.AppendLine("TEXTURES " + MBf(texAll) + " MB in " + tex.Count);
            for (int i = 0; i < Mathf.Min(25, tex.Count); i++) log.AppendLine("   " + MBf(tex[i].Item1).ToString().PadLeft(5) + " MB  " + tex[i].Item2);
            long audio = 0; foreach (var a in Resources.FindObjectsOfTypeAll<AudioClip>()) audio += Profiler.GetRuntimeMemorySizeLong(a);
            log.AppendLine("AUDIO " + MBf(audio) + " MB");
        }

        IEnumerator MemProbeShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder();
            float end = Time.time + 5; while (Time.time < end) yield return null;
            var op = Resources.UnloadUnusedAssets(); while (!op.isDone) yield return null; GC.Collect(); yield return null;
            long MB(long b) => b / (1024 * 1024);
            log.AppendLine("MEM   at home  unity " + MB(Profiler.GetTotalAllocatedMemoryLong()) + " MB, reserved " + MB(Profiler.GetTotalReservedMemoryLong()) + " MB, scripts " + MB(GC.GetTotalMemory(false)) + " MB | meshes " + Resources.FindObjectsOfTypeAll<Mesh>().Length + ", materials " + Resources.FindObjectsOfTypeAll<Material>().Length + ", objects " + Resources.FindObjectsOfTypeAll<GameObject>().Length);
            Breakdown(log);
            File.WriteAllText(Path.Combine(folder, "memprobe-report.txt"), log.ToString());
        }
    }
}

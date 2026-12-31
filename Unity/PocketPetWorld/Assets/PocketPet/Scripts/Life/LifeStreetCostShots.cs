using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tour "streetcost": stands on busy corners at 8 AM and says what a frame costs there and how many people
    /// are about. Uses nothing new, so it runs the same on older builds (tours-before.txt). Report: streetcost-report.txt.
    public partial class Life
    {
        [System.Runtime.InteropServices.DllImport("libc")] static extern int malloc_trim(UIntPtr pad);
        [System.Runtime.InteropServices.DllImport("libc")] static extern int malloc_info(int options, IntPtr file);
        [System.Runtime.InteropServices.DllImport("libc")] static extern IntPtr fopen(string path, string mode);
        [System.Runtime.InteropServices.DllImport("libc")] static extern int fclose(IntPtr file);

        [System.Runtime.InteropServices.DllImport("libc")] static extern int mallopt(int what, int value);

        /// What this Linux computer holds for the game, by kind: the C library's heap, other plain memory by the size of its pieces,
        /// code made while running, files.
        static string HeldKinds()
        {
            var sum = new SortedDictionary<string, (long kb, int n)>(); string kind = "";
            try
            {
                foreach (var l in System.IO.File.ReadLines("/proc/self/smaps"))
                {
                    int dash = l.IndexOf('-'), gap = l.IndexOf(' '); if (dash > 0 && dash < gap && !l.StartsWith("VmFlags"))
                    {
                        var w = l.Split(new[] { ' ' }, 6, StringSplitOptions.RemoveEmptyEntries); long size = (Convert.ToInt64(l.Substring(dash + 1, gap - dash - 1), 16) - Convert.ToInt64(l.Substring(0, dash), 16)) >> 20; string path = w.Length > 5 ? w[5].Trim() : "";
                        kind = path == "[heap]" ? "heap" : path.StartsWith("[stack") ? "stack" : path != "" ? path.Contains("memfd") || path.StartsWith("/dev") ? "shared " + System.Text.RegularExpressions.Regex.Replace(path, "[0-9]+", "") : "files" : w[1].Contains("x") ? "made code" : size < 1 ? "plain under 1 MB" : size < 8 ? "plain 1 to 8 MB" : size < 60 ? "plain 8 to 60 MB" : size < 70 ? "plain of 64 MB" : "plain over 70 MB"; continue;
                    }
                    if (l.StartsWith("Rss:")) { long kb = long.Parse(System.Text.RegularExpressions.Regex.Match(l, "[0-9]+").Value); sum.TryGetValue(kind, out var was); sum[kind] = (was.kb + kb, was.n + 1); }
                }
            }
            catch (Exception e) { return e.GetType().Name; }
            var parts = new List<string>(); foreach (var k in sum) if (k.Value.kb > 2048) parts.Add(k.Key + " " + (k.Value.kb >> 10) + " MB in " + k.Value.n); return string.Join(", ", parts);
        }

        /// The C library's memory books in one line (only on the Linux test computers).
        static string Books(string folder)
        {
            try
            {
                string path = Path.Combine(folder, "books.xml"); var f = fopen(path, "w"); if (f == IntPtr.Zero) return "?"; malloc_info(0, f); fclose(f);
                string all = File.ReadAllText(path); File.Delete(path); int heaps = System.Text.RegularExpressions.Regex.Matches(all, "<heap nr").Count; string end = all.Substring(all.LastIndexOf("</heap>") + 7);
                return heaps + " heaps; " + string.Join(", ", System.Text.RegularExpressions.Regex.Matches(end, "<(\\w+) type=\"(\\w+)\"(?: count=\"(\\d+)\")? size=\"(\\d+)\"").Cast<System.Text.RegularExpressions.Match>().Select(m => $"{m.Groups[1].Value} {m.Groups[2].Value} {(long.Parse(m.Groups[4].Value) >> 20)} MB{(m.Groups[3].Success ? " in " + m.Groups[3].Value : "")}"));
            }
            catch (Exception e) { return e.GetType().Name; }
        }

        IEnumerator StreetCostShots(Func<string, float, IEnumerator> snap, string folder, bool city = false, bool lit = false)
        {
            var log = new StringBuilder(); void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, (lit ? "citylit" : city ? "citycost" : "streetcost") + "-report.txt"), log.ToString()); }
            // A plain summer day, like builds from before the seasons. Asked by name, because this tour also runs in those builds.
            typeof(Life).Assembly.GetType("PocketPet.Season")?.GetField("Force")?.SetValue(null, (DateTime?)new DateTime(2026, 6, 16));
            Hud.CloseModal(); You.ResetAll(); if (InCar) ExitCar(); SetSpeed(1); Save.day = 8; while (!Careers.IsWorkday(Save.day)) Save.day++; Save.wanted = 0; Weather.Force = 0;
            int n = 0; QualitySettings.vSyncCount = 0; Application.targetFrameRate = 1000;
            using var heap = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Memory, "GC Used Memory"); using var draws = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Draw Calls Count"); using var tris = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Triangles Count");
            if (city)
            {
                double Size(Texture t)
                {
                    long all = 0; int faces = t.dimension == UnityEngine.Rendering.TextureDimension.Cube ? 6 : t is Texture2DArray a2 ? a2.depth : 1, layers = Mathf.Max(1, t.mipmapCount);
                    for (int m = 0; m < layers; m++) all += UnityEngine.Experimental.Rendering.GraphicsFormatUtility.ComputeMipmapSize(Mathf.Max(1, t.width >> m), Mathf.Max(1, t.height >> m), t.graphicsFormat);
                    return all * faces * (t is RenderTexture rt ? Mathf.Max(1, rt.antiAliasing) : 1) / 1048576.0;
                }
                // "citylit" is the same with every surface drawn by the engine's own shader, to tell what ours holds.
                void Plain() { if (!lit) return; var engine = Shader.Find("Universal Render Pipeline/Lit"); foreach (var m in Resources.FindObjectsOfTypeAll<Material>()) if (m.shader != null && m.shader.name == "PocketPet/Surf") m.shader = engine; }
                Note($"on {SystemInfo.processorType}, {SystemInfo.processorCount} threads, {SystemInfo.systemMemorySize} MB");
                // Only Maple City, over and over with Main Street between, and what holds the memory each time.
                for (int round = 1; round <= 4; round++) foreach (var (name, at) in new[] { ("Main Street", new Vector3(-22, 0, -57)), ("Maple City", new Vector3(430, 0, -254)) })
                {
                    Save.minute = 8 * 60; You.ResetAll(); You.Place(at, 90); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.ShoulderFrom(90); Rig.Snap(); Rig.Cam.enabled = false; Time.captureDeltaTime = 1 / 30f; for (int i = 0; i < 1500; i++) { if (i % 100 == 99) Plain(); Save.minute = 8 * 60; yield return null; } Time.captureDeltaTime = 0; Rig.Cam.enabled = true;
                    var held = new List<long>(); for (int i = 0; i < 40; i++) { yield return null; held.Add(HeldMB()); } held.Sort();
                    Note($"{round} {name,-12} held {held[0]} to {held[39]} MB, middle {held[20]}; engine {UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() >> 20} of {UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong() >> 20} MB, scripts {heap.CurrentValue >> 20} MB, draws {draws.LastValue}, triangles {tris.LastValue / 1000}k");
                    if (round != 2) continue;
                    // What the engine doesn't count: pictures the graphics driver keeps, and the code it makes for each kind of shading.
                    var pics = Resources.FindObjectsOfTypeAll<Texture>().Select(t => (t.name + " " + t.width + "x" + t.height + " " + t.GetType().Name, mb: Size(t))).OrderByDescending(x => x.mb).ToList();
                    Note($"   {pics.Count} pictures, {pics.Sum(x => x.mb):0} MB; canvases {pics.Where(x => x.Item1.EndsWith("RenderTexture")).Sum(x => x.mb):0} MB; {Resources.FindObjectsOfTypeAll<Material>().Length} materials, {Resources.FindObjectsOfTypeAll<Mesh>().Length} shapes; biggest: {string.Join(", ", pics.Take(14).Select(x => $"{x.Item1} {x.mb:0.0}"))}");
                    Note("   kinds of shading: " + string.Join(", ", Resources.FindObjectsOfTypeAll<Material>().Where(m => m.shader != null).GroupBy(m => m.shader.name).OrderByDescending(g => g.Count()).Take(14).Select(g => g.Key + " " + g.Count() + " in " + g.Select(m => string.Join(" ", m.shaderKeywords.OrderBy(k => k))).Distinct().Count() + " ways")));
                    var maps = new Dictionary<string, long>(); string kind = ""; foreach (var l in File.ReadLines("/proc/self/smaps")) { var w = l.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries); if (w[0].Contains("-") && w.Length > 4) kind = w[1] + (w.Length > 5 ? w[5].StartsWith("[") ? " " + w[5] : " file" : " none"); else if (w[0] == "Anonymous:") { maps.TryGetValue(kind, out long had); maps[kind] = had + long.Parse(w[1]); } }
                    // Shapes by weight, then the C library's own books: what's in use, what it keeps for later, and what's left when it gives that back.
                    double Weight(Mesh m) { long b = 0; for (int i = 0; i < m.vertexBufferCount; i++) b += (long)m.GetVertexBufferStride(i) * m.vertexCount; long ix = 0; for (int i = 0; i < m.subMeshCount; i++) ix += m.GetIndexCount(i); return (b + ix * (m.indexFormat == UnityEngine.Rendering.IndexFormat.UInt16 ? 2 : 4)) / 1048576.0; }
                    var shapes = Resources.FindObjectsOfTypeAll<Mesh>().Select(m => (m.name, mb: Weight(m), m.isReadable, small: m.vertexCount < 200)).ToList();
                    Note($"   shapes weigh {shapes.Sum(m => m.mb):0} MB, {shapes.Where(m => m.isReadable).Sum(m => m.mb):0} of it kept twice, {shapes.Count(m => m.small)} are small; by name: " + string.Join(", ", shapes.GroupBy(m => System.Text.RegularExpressions.Regex.Replace(m.name, "[0-9].*", "")).Select(g => (g.Key, n: g.Count(), mb: g.Sum(m => m.mb))).OrderByDescending(g => g.mb).Take(30).Select(g => $"{g.Key} x{g.n} {g.mb:0.0}")));
                    Note("   C library: " + Books(folder)); long full = HeldMB(); try { malloc_trim(UIntPtr.Zero); } catch (Exception) { } yield return null; Note($"   after giving back what it kept: {full} to {HeldMB()} MB; " + Books(folder));
                    var pieces = new List<(string at, long size, long held)>(); string where = ""; long wide = 0; foreach (var l in File.ReadLines("/proc/self/smaps")) { var w = l.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries); if (w[0].Contains("-") && w.Length > 4) where = w[1] + (w.Length > 5 ? " " + Path.GetFileName(w[5]) : ""); else if (w[0] == "Size:") wide = long.Parse(w[1]); else if (w[0] == "Anonymous:") pieces.Add((where, wide, long.Parse(w[1]))); }
                    foreach (var (say, from, to) in new[] { ("under 64 KB", 0L, 64L), ("to 256 KB", 64, 256), ("to 1 MB", 256, 1024), ("to 4 MB", 1024, 4096), ("to 16 MB", 4096, 16384), ("to 65 MB", 16384, 66000), ("bigger", 66000, long.MaxValue) }) { var some = pieces.Where(x => x.size >= from && x.size < to).ToList(); Note($"   pieces {say}: {some.Count}, {some.Sum(x => x.held) / 1024} MB; most often {string.Join(", ", some.GroupBy(x => x.size).OrderByDescending(g => g.Sum(x => x.held)).Take(5).Select(g => g.Key + " KB x" + g.Count()))}"); }
                    Note("   held as: " + string.Join(", ", maps.OrderByDescending(m => m.Value).Take(6).Select(m => m.Key + " " + m.Value / 1024 + " MB")));
                }
                Note("DONE"); yield break;
            }
            foreach (var (name, at, yaw) in new[] { ("Main Street", new Vector3(-22, 0, -57), 90f), ("Maple Lane", new Vector3(-20, 0, -7.6f), 90f), ("Maple City", new Vector3(430, 0, -254), 90f), ("Silver Bay", new Vector3(1100, 0, -80), 90f), ("Palm Shores", new Vector3(200, 0, -470), 90f), ("Pinecrest", new Vector3(-1200, 0, 306), 270f), ("Main Street again", new Vector3(-22, 0, -57), 90f) })
            {
                Save.minute = 8 * 60; You.ResetAll(); You.Place(at, yaw); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.ShoulderFrom(yaw); Rig.Snap();
                // Long enough for the street to settle: without drawing, so it's thousands of frames on a slow test computer too.
                Rig.Cam.enabled = false; Time.captureDeltaTime = 1 / 30f; for (int i = 0; i < (n == 0 ? 3000 : 1200); i++) { Save.minute = 8 * 60; yield return null; } Time.captureDeltaTime = 0; Rig.Cam.enabled = true;
                long garbage = 0; long made = 0; IEnumerator Time_(bool drawing, List<double> ms)
                {
                    Rig.Cam.enabled = drawing; for (int i = 0; i < 10; i++) yield return null;
                    garbage = 0; long held = heap.CurrentValue; var clock = Stopwatch.StartNew(); double last = 0; for (int i = 0; i < (drawing ? 24 : 600); i++) { yield return null; double now = clock.Elapsed.TotalMilliseconds; ms.Add(now - last); last = now; long h = heap.CurrentValue; if (h > held) garbage += h - held; held = h; }
                    Rig.Cam.enabled = true;
                }
                var work = new List<double>(); var all = new List<double>(); var empty = new List<double>(); yield return Time_(false, work); made = garbage; yield return Time_(true, all);
                long dc = draws.LastValue, tr = tris.LastValue;
                // The same picture without anybody in it: what the people cost, on this very computer.
                var hid = new List<Renderer>(); foreach (var a in Avatar.Live) if (a != null && a.isActiveAndEnabled && a.transform != You.transform) foreach (var r in a.GetComponentsInChildren<Renderer>()) if (r.enabled) { r.enabled = false; hid.Add(r); }
                yield return Time_(true, empty); long dc0 = draws.LastValue, tr0 = tris.LastValue; foreach (var r in hid) if (r != null) r.enabled = true;
                work.Sort(); all.Sort(); empty.Sort();
                var people = Avatar.Live.Where(a => a != null && a.isActiveAndEnabled).ToList(); var cam = Rig.Cam.transform.position;
                Note($"{name,-20} everything but drawing {work[work.Count / 2],6:0.00} ms (slow ones {work[(int)(work.Count * 0.98f)],6:0.00}), with drawing {all[all.Count / 2],7:0.0} ms, people {people.Count,3}, within 60 m {people.Count(a => (a.transform.position - cam).magnitude < 60),3}, held {HeldMB()} MB");
                Note($"{"",-20} draws {dc}, without people {dc0}; triangles {tr / 1000}k, without {tr0 / 1000}k; drawing without people {empty[empty.Count / 2],7:0.0} ms; new script memory {made / 600f / 1024f:0.0} KB a frame, scripts hold {heap.CurrentValue >> 20} MB; five slowest without drawing: {string.Join(", ", work.Skip(work.Count - 5).Select(x => x.ToString("0")))} ms");
                yield return snap("170" + n++ + "-" + name.ToLowerInvariant().Replace(' ', '-'), 0.2f);
            }
            Note("DONE");
        }
    }
}

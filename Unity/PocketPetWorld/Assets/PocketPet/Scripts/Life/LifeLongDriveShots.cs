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
    /// Test tour "longdrive": an evening of driving around Maple City, out to Silver Bay, Palm Shores and
    /// Pinecrest and back, twice over, without ever cleaning up in between (the phone doesn't either). A line
    /// every 10 seconds of driving says how much memory is held and by what, and each lap ends with a list
    /// of what there is more of than before. Report: longdrive-report.txt.
    ///
    /// "drive" is only the first half of one lap, and "driveall" the same with every town shape kept in memory: what
    /// ALL says at the same spots in both is what putting shapes away really gives back.
    public partial class Life
    {
        /// All the memory the game holds, graphics included, in MB (Linux only). Written out here so the same
        /// tour also runs on older builds.
        static long HeldMB()
        {
            try { foreach (var l in File.ReadLines("/proc/self/status")) if (l.StartsWith("RssAnon:")) return long.Parse(l.Substring(8).Replace("kB", "").Trim()) / 1024; } catch (Exception) { }
            return 0;
        }

        IEnumerator LongDriveShots(Func<string, float, IEnumerator> snap, string folder)
        {
            bool circles = OnlyShots == "circles", brief = OnlyShots != "longdrive" && !circles; int Laps = circles ? 5 : brief ? 1 : 2;
            if (OnlyShots == "driveall") { ShapeShelf.Everything = true; yield return new WaitForSecondsRealtime(30); }
            var log = new StringBuilder(); var errors = new Dictionary<string, int>();
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "longdrive-report.txt"), log.ToString()); }
            void Heard(string text, string stack, LogType type)
            {
                if (type != LogType.Exception && type != LogType.Error && type != LogType.Assert) return;
                string key = text.Split('\n')[0] + "  @ " + (stack ?? "").Split('\n')[0];
                errors.TryGetValue(key, out int n); errors[key] = n + 1;
            }
            long MB(long b) => b / 1048576;

            // Everything held, by kind and name: how many and how big.
            Dictionary<string, (int n, long size)> Census(out string line, out long total)
            {
                var all = new Dictionary<string, (int, long)>(); var sums = new Dictionary<string, (int n, long size)>();
                void Add(string kind, UnityEngine.Object o)
                {
                    long s = Profiler.GetRuntimeMemorySizeLong(o); string name = o.name;
                    // Numbered copies count as one thing.
                    int cut = name.IndexOf("(Clone)", StringComparison.Ordinal); if (cut >= 0) name = name.Substring(0, cut);
                    name = System.Text.RegularExpressions.Regex.Replace(name, "[0-9]+", "#"); string key = kind + "  " + name;
                    all.TryGetValue(key, out var a); all[key] = (a.Item1 + 1, a.Item2 + s);
                    sums.TryGetValue(kind, out var b); sums[kind] = (b.n + 1, b.size + s);
                }
                foreach (var o in Resources.FindObjectsOfTypeAll<Mesh>()) Add("shape", o);
                foreach (var o in Resources.FindObjectsOfTypeAll<Texture>()) Add("picture", o);
                foreach (var o in Resources.FindObjectsOfTypeAll<Material>()) Add("surface", o);
                foreach (var o in Resources.FindObjectsOfTypeAll<AudioClip>()) Add("sound", o);
                foreach (var o in Resources.FindObjectsOfTypeAll<AnimationClip>()) Add("move", o);
                total = 0; var text = new StringBuilder();
                foreach (var kv in sums) { total += kv.Value.size; text.Append(", ").Append(kv.Key).Append("s ").Append(kv.Value.n).Append(" = ").Append(MB(kv.Value.size)).Append(" MB"); }
                line = text.ToString();
                return all;
            }
            void More(string title, Dictionary<string, (int n, long size)> was, Dictionary<string, (int n, long size)> now)
            {
                Note(title);
                var list = now.Select(kv => { was.TryGetValue(kv.Key, out var w); return (kv.Key, n: kv.Value.n - w.n, size: kv.Value.size - w.size); }).ToList();
                foreach (var e in list.OrderByDescending(e => e.size).Take(25)) if (e.size > 200000) Note($"    {e.size / 1048576f,7:0.0} MB  {e.n,5} more  {e.Key}");
                Note("  most copies:");
                foreach (var e in list.OrderByDescending(e => e.n).Take(12)) if (e.n > 5) Note($"    {e.n,5} more  {e.size / 1048576f,6:0.0} MB  {e.Key}");
            }

            Application.logMessageReceived += Heard;
            Hud.CloseModal(); You.ResetAll();
            if (InCar) ExitCar();
            SetSpeed(1);
            Save.day = 8; Save.minute = 17 * 60; Save.money = 50000; Save.wanted = 0;
            if (!Save.carClaimed) { ClaimCar(); Hud.CloseModal(); }
            CameraRig.ThirdPerson = true;
            yield return new WaitForSecondsRealtime(4f);
            EnterCar(); Hud.CloseModal();
            var first = Census(out var line0, out long total0);
            Note($"at home: ALL {HeldMB()} MB, script space {MB(Profiler.GetMonoHeapSizeLong())} MB, game {MB(Profiler.GetTotalAllocatedMemoryLong())} MB, set aside {MB(Profiler.GetTotalReservedMemoryLong())} MB, listed {MB(total0)} MB{line0}"); Note(Inventory.Take());

            var stops = new List<(string name, Vector3 at)>
            {
                ("Maple City", new Vector3(470, 0, -106.5f)), ("Maple City south", new Vector3(560, 0, -250)), ("Silver Bay", new Vector3(1200, 0, -140)), ("Eastgate", new Vector3(1700, 0, 230)),
                ("Maple City again", new Vector3(400, 0, -200)), ("Palm Shores", Town.Pins.Where(p => p.label.Contains("Pier")).Select(p => new Vector3(p.at.x, 0, p.at.y)).DefaultIfEmpty(new Vector3(900, 0, 700)).First()),
                ("Maple City once more", new Vector3(620, 0, -106.5f)), ("Pinecrest", new Vector3(Mtn.East - 700, 0, -112)), ("home", new Vector3(20, 0, -16)),
            };
            if (brief) stops.RemoveRange(6, 3);
            // Round and round the same blocks at home, as on the phone on Jan 1: 3.05 GB at a corner, and 3.13 two minutes later at the same one.
            if (circles) { stops.Clear(); stops.AddRange(new[] { ("south", new Vector3(300, 0, -437)), ("middle", new Vector3(170, 0, -180)), ("north", new Vector3(200, 0, 300)), ("west corner", new Vector3(-330, 0, 430)) }); }
            // Every thing there is, by where it hangs, to see what's put up and never taken down.
            Dictionary<string, (int n, long size)> Things()
            {
                var all = new Dictionary<string, (int, long)>();
                foreach (var t in FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    var a = t; var path = new List<string>(); for (; a != null; a = a.parent) path.Add(a.name); path.Reverse(); if (path.Count > 4) path.RemoveRange(4, path.Count - 4);
                    string key = "thing  " + System.Text.RegularExpressions.Regex.Replace(string.Join("/", path), "[0-9]+", "#"); all.TryGetValue(key, out var n); all[key] = (n.Item1 + 1, 0);
                }
                return all;
            }
            var thingsWas = circles ? Things() : null;
            int mask = Rig.Cam.cullingMask; Time.captureDeltaTime = 1 / 30f;
            var lapWas = first; long peak = 0; string peakAt = ""; float drove = 0;
            for (int lap = 1; lap <= Laps; lap++)
            {
                Note("---- lap " + lap);
                foreach (var (name, at) in stops)
                {
                    var legWas = Census(out _, out long legTotal);
                    var route = RoadRoute(MyCar.transform.position, at);
                    int k = 1, hops = 0; float still = 0, clock = 0, nextLine = 0, best = 1e9f; int frame = 0;
                    Note($"to {name}: {PathLength(route):0} m");
                    while (k < route.Count && clock < 260)
                    {
                        var p = MyCar.transform.position; var to = route[k]; var flat = new Vector2(to.x - p.x, to.z - p.z);
                        if (flat.magnitude < 9) { k++; still = 0; best = 1e9f; continue; }
                        // Look a little way along the line, so corners are cut like a person would.
                        var from = route[k - 1]; var dir = (to - from); dir.y = 0; float len = dir.magnitude; dir /= Mathf.Max(len, 0.01f);
                        float along = Mathf.Clamp(Vector3.Dot(p - from, dir), 0, len);
                        var aim = from + dir * Mathf.Min(along + 14 + Mathf.Abs(MyCar.Speed) * 0.3f, len); aim.y = p.y;
                        Dash.ShotSteer = GarageTour.Steer(p, MyCar.transform.eulerAngles.y, aim);
                        float top = Mathf.Abs(Dash.ShotSteer) > 0.5f ? 9 : Mathf.Min(26, 8 + (len - along) * 0.35f);
                        Dash.ShotGas = MyCar.Speed < top ? 1 : 0; Dash.ShotBrake = MyCar.Speed > top + 2;
                        MyCar.Fuel = 100; Save.wanted = 0;
                        float dt = Time.deltaTime; clock += dt; drove += dt;
                        float left = flat.magnitude; if (left < best - 2) { best = left; still = 0; } else still += dt;
                        if (still > 3)
                        {
                            // Stuck or off course: carry on a bit further down the line, as if driven there.
                            hops++; still = 0; best = 1e9f;
                            along = Mathf.Min(along + 25, len); var put = from + dir * along; put.y = p.y;
                            MyCar.Stop(); MyCar.transform.SetPositionAndRotation(put + Vector3.up * 0.05f, Quaternion.LookRotation(dir)); Rig.Snap();
                            if (along >= len - 1) k++;
                        }
                        // Drawing is slow here: one frame a second is enough to make everything in view get loaded for real.
                        Rig.Cam.cullingMask = frame++ % 30 == 0 ? mask : 0;
                        if (clock >= nextLine)
                        {
                            nextLine = clock + 10;
                            Census(out var line, out long total); long held = Profiler.GetTotalAllocatedMemoryLong();
                            if (total > peak) { peak = total; peakAt = name + " at " + p; }
                            Note($"  {drove,5:0} s  {Town.District(p),-22} ({p.x:0},{p.y:0},{p.z:0})  ALL {HeldMB()} MB, town shapes {MB(ShapeShelf.Held)} MB ({ShapeShelf.TooLate} late), game {MB(held)} MB, set aside {MB(Profiler.GetTotalReservedMemoryLong())}, scripts {MB(GC.GetTotalMemory(false))}, listed {MB(total)} MB{line}, objects {Resources.FindObjectsOfTypeAll<Transform>().Length}");
                        }
                        yield return null;
                    }
                    Dash.ShotGas = 0; Dash.ShotSteer = 0; Dash.ShotBrake = false; MyCar.Stop();
                    Rig.Cam.cullingMask = mask;
                    if (k < route.Count) { var end = route[route.Count - 1]; end.y = MyCar.transform.position.y; MyCar.transform.position = end; Rig.Snap(); Note("  ran out of time, moved there"); }
                    Time.captureDeltaTime = 0;
                    yield return snap((circles ? "27" + (90 + lap) + "x" : "70" + lap) + "-" + name.ToLowerInvariant().Replace(' ', '-'), 1.5f);
                    Time.captureDeltaTime = 1 / 30f;
                    var legNow = Census(out _, out long legEnd);
                    More($"  arrived, {hops} hops, {MB(legEnd - legTotal)} MB more than when we set off", legWas, legNow);
                }
                var now = Census(out var lapLine, out long lapTotal);
                Note($"lap {lap} done: ALL {HeldMB()} MB, game {MB(Profiler.GetTotalAllocatedMemoryLong())} MB, listed {MB(lapTotal)} MB{lapLine}"); Note(Inventory.Take());
                More("more than at the start of the lap:", lapWas, now); lapWas = now; if (circles) { var things = Things(); More("things:", thingsWas, things); thingsWas = things; }
            }
            Time.captureDeltaTime = 0;
            Dash.ShotGas = -1;
            Note($"most held: {MB(peak)} MB, on the way to {peakAt}");
            Note($"town shapes: {MB(ShapeShelf.Held)} of {MB(ShapeShelf.Total)} MB held at the end, {ShapeShelf.TooLate} fetched too late");
            // What was only waiting to be thrown out?
            var before = Census(out _, out long beforeTotal);
            var op = Resources.UnloadUnusedAssets(); while (!op.isDone) yield return null; GC.Collect(); yield return null;
            var after = Census(out var cleanLine, out long afterTotal);
            Note($"after a clean-up: ALL {HeldMB()} MB, listed {MB(afterTotal)} MB (was {MB(beforeTotal)}){cleanLine}, game {MB(Profiler.GetTotalAllocatedMemoryLong())} MB");
            More("thrown out by the clean-up:", after, before);
            foreach (var e in errors) Note("ERROR x" + e.Value + "  " + e.Key);
            Application.logMessageReceived -= Heard;
        }
    }
}

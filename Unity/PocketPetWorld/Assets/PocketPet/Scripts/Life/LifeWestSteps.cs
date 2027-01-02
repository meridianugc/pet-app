using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace PocketPet
{
    /// Test tour "weststeps": every piece of the West is put up once, a step at a time as in play, and the longest single
    /// steps are listed with the routine and the place in it, so a step that would make the picture hitch can be cut in two.
    public partial class Life
    {
        IEnumerator WestStepsTour(Func<string, float, IEnumerator> snap, Action<string> note)
        {
            const float Limit = 20; var land = Abroad.Coast; var clock = new Stopwatch(); var worst = new Dictionary<string, (float ms, int over, int all, string at)>(); float bigTotal = 0; int over = 0, steps = 0, done = 0, gcs = 0;
            var state = new Dictionary<Type, FieldInfo>(); int counts = GC.CollectionCount(0); var sums = new Dictionary<string, (float ms, int n)>();
            string Where()
            {
                var e = PocketPet.Town.StepTop; if (e == null) return "?"; var t = e.GetType(); if (!state.TryGetValue(t, out var f)) state[t] = f = t.GetField("<>1__state", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                string n = t.Name; int a = n.IndexOf('<'), b = n.IndexOf('>'); return (a >= 0 && b > a ? n.Substring(a + 1, b - a - 1) : n) + " up to stop " + (f == null ? "?" : f.GetValue(e).ToString());
            }
            void Count(string key, float ms, string at)
            {
                int now = GC.CollectionCount(0); if (now != counts) { counts = now; if (ms > Limit) { gcs++; return; } }
                steps++; if (ms > Limit) { over++; bigTotal += ms; } worst.TryGetValue(key, out var w); if (ms > w.ms) { w.ms = ms; w.at = at; } w.all++; if (ms > Limit) w.over++; worst[key] = w;
            }
            westSteps.Clear(); westSteps.Push(BuildWest(land)); while (!westWhole) { clock.Restart(); bool more = Advance(westSteps); Count("land: " + PocketPet.Town.WestStage, (float)clock.Elapsed.TotalMilliseconds, "the ground"); if (!more) break; }
            Abroad.Here = land; Save.abroad = "west"; land.Root.gameObject.SetActive(true); You.ResetAll(); You.Grid = null;
            var at = West.W(14, 0, 57); at.y = Abroad.Level(at.x, at.z, 60); Abroad.Feet = at.y; You.Place(at, 0); yield return null; yield return snap("1990-start", 1);
            float began = Time.realtimeSinceStartup, pic = began; int shot = 1991;
            foreach (var p in Town.WestParcels.ToList())
            {
                if (p.Root != null) Town.ParcelDown(p); bool up = false; string kind = System.Text.RegularExpressions.Regex.Replace(p.Name, "[0-9]+", "").Trim();
                // A picture on its way only gets here between two frames: without one, asking for it would wait on the spot, which never happens in play.
                while (!up) { if (CarTiles.Coming) yield return null; clock.Restart(); Pace.Aside = true; try { up = Town.ParcelStep(p); } finally { Pace.Aside = false; } float ms = (float)clock.Elapsed.TotalMilliseconds; bool waits = Pace.Waiting; Pace.Waiting = false; if (waits) System.Threading.Thread.Sleep(1); sums.TryGetValue(kind, out var sum); sums[kind] = (sum.ms + ms, up ? sum.n + 1 : sum.n); if (waits && ms < 1) continue; Count(up ? "the last step (sorting, showing)" : p.Made > 0 ? "sorting by size" : Where(), ms, p.Name); }
                clock.Restart(); Settle(p); Count("filing its walls", (float)clock.Elapsed.TotalMilliseconds, p.Name); clock.Restart(); Town.ParcelDown(p); Count("taking it down", (float)clock.Elapsed.TotalMilliseconds, p.Name);
                if (++done % 12 == 0) yield return null; if (Time.realtimeSinceStartup - pic > 240) { pic = Time.realtimeSinceStartup; yield return snap(shot++ + "-at-" + done, 0.2f); }
                if (Time.realtimeSinceStartup - began > 3000) { note("stopped after 50 minutes"); break; }
            }
            note($"{done} of {Town.WestParcels.Count} pieces, {steps} steps in {Time.realtimeSinceStartup - began:0} s, {over} over {Limit:0} ms ({bigTotal:0} ms together), {gcs} more with a memory clean-up in them");
            foreach (var kv in worst.OrderByDescending(k => k.Value.ms).Take(90)) note($"  {kv.Value.ms,6:0.0} ms  {kv.Value.over,5} of {kv.Value.all,6} over  {kv.Key}  ({kv.Value.at})");
            note("main thread time by kind of piece:"); foreach (var kv in sums.OrderByDescending(k => k.Value.ms).Take(30)) note($"  {kv.Value.ms / 1000,6:0.0} s  {kv.Value.n,5} pieces, {kv.Value.ms / Mathf.Max(1, kv.Value.n),6:0.0} ms each  {kv.Key}");
            note((over == 0 ? "PASS" : "FAIL") + "  no step longer than " + Limit.ToString("0") + " ms");
        }
    }
}

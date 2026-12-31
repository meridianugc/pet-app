using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Is there still a blocky car somewhere? OnlyShots "parked" (home and the West), "parkeditaly", "parkedsweden": goes to every
    /// marker on the map so everything is put up once, lists every car that stands somewhere (ParkedCars), and photographs each
    /// group of them up close, the biggest from far off too, then every kind side by side and the ones that drive.
    /// Writes parked-report.txt.
    public partial class Life
    {
        IEnumerator ParkedShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "parked-report.txt"), log.ToString()); }
            using var draws = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Draw Calls Count"); using var tris = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Triangles Count");
            Hud.CloseModal(); You.ResetAll(); if (InCar) ExitCar(); SetSpeed(1); Save.wanted = 0; Save.minute = 13 * 60; Weather.Force = 0; Rig.Bounds = new Rect(-9000, -9000, 18000, 18000);
            var cam = Rig.Cam.transform; Rig.enabled = false; Rig.Cam.enabled = true; Abroad.Land land = null; int n = 0;
            void See(Vector3 eye, Vector3 target) { cam.position = eye; cam.LookAt(target); }
            float Ground(Vector3 p) => land != null ? Abroad.H(p.x, p.z) : Mathf.Max(0, PocketPet.Town.GroundY(p.x, p.z, 99));
            IEnumerator Go(Vector3 p)
            {
                p.y = Ground(p); You.ResetAll(); You.Place(p, 0); yield return null; if (land == null) yield break;
                Abroad.Stream(p); PocketPet.Town.EuroRush = true; for (int i = 0; i < 400; i++) { PocketPet.Town.EuroTick(land, p, false); if (!PocketPet.Town.EuroBusy) break; if (i % 4 == 3) yield return null; } PocketPet.Town.EuroRush = false;
            }

            var stops = new List<Vector3>();
            if (OnlyShots == "parked") foreach (var p in Town.Pins) stops.Add(new Vector3(p.at.x, 0, p.at.y));
            else
            {
                land = Abroad.Lands.Find(l => l.Id == OnlyShots.Substring(6)); yield return BuildLand(land, null); Abroad.Here = land; Save.abroad = land.Id; land.Root.gameObject.SetActive(true); You.Grid = null;
                foreach (var p in land.Pins) stops.Add(new Vector3(p.at.x, 0, p.at.y));
            }
            // Once past everything, so what only goes up when you're near has gone up.
            var been = new List<Vector3>(); float began = Time.realtimeSinceStartup;
            foreach (var s in stops)
            {
                if (been.Exists(b => (b - s).sqrMagnitude < 45 * 45) || Time.realtimeSinceStartup - began > 600) continue; been.Add(s);
                yield return Go(s); See(new Vector3(s.x, Ground(s) + 25, s.z - 30), s); for (int i = 0; i < 24; i++) yield return null;
            }
            var all = ParkedCars.All(land != null ? land.Root : null); Note($"{been.Count} places, {all.Count} parked cars, {Time.realtimeSinceStartup - began:0} s");
            var kinds = new SortedDictionary<string, int>(); foreach (var c in all) kinds[c.kind] = kinds.TryGetValue(c.kind, out int k) ? k + 1 : 1; foreach (var k in kinds) Note($"  {k.Key}: {k.Value}");

            // Groups of them, biggest first.
            var groups = new List<List<(string kind, Vector3 at, float yaw)>>();
            foreach (var c in all) { var g = groups.Find(x => (x[0].at - c.at).sqrMagnitude < 60 * 60); if (g == null) groups.Add(new List<(string, Vector3, float)> { c }); else g.Add(c); }
            groups.Sort((a, b) => b.Count - a.Count); Note(groups.Count + " groups");
            // Half of the pictures go to the big lots, half to the rest, spread out.
            var pick = new List<int>(); for (int i = 0; i < groups.Count && i < 14; i++) pick.Add(i); int left = groups.Count - 14; for (int i = 0; i < 26 && i < left; i++) pick.Add(14 + i * left / Mathf.Min(26, left));
            foreach (var k in kinds.Keys) if (!pick.Exists(i => groups[i][groups[i].Count / 2].kind == k)) { var one = all.Find(c => c.kind == k); groups.Add(new List<(string, Vector3, float)> { one }); pick.Add(groups.Count - 1); }
            foreach (int i in pick)
            {
                var g = groups[i]; var c = g[g.Count / 2]; float y = Ground(c.at); var big = c.kind == "bl-semi" || c.kind == "bl-bus" || c.kind == "bl-tractor" ? 2.2f : 1.25f; Vector3 eye = c.at + Vector3.up * 3;
                yield return Go(c.at + Quaternion.Euler(0, c.yaw + 35, 0) * new Vector3(0, 0, 12)); for (int w = 0; w < 30; w++) yield return null;
                foreach (float turn in new[] { 35f, -35, 145, -145, 0, 180 }) { eye = c.at + Quaternion.Euler(0, c.yaw + turn, 0) * new Vector3(0, 0, 6.5f * big); eye.y = Ground(eye) + 1.9f * big; if (Town.Walkable(new Vector3(eye.x, Ground(eye), eye.z))) break; }
                See(eye, c.at + Vector3.up * 0.7f); yield return snap($"{2000 + n++}-{c.kind.Substring(3)}-near", 1.5f); var count = ParkedCars.Count; Note($"{2000 + n - 1}: {g.Count} cars round {c.at.x:0},{c.at.z:0} (car {c.at.y:0.00}, ground {y:0.00}); shown {count.shown}, near {count.near}; draws {draws.LastValue}, triangles {tris.LastValue}");
                if (i >= 7) continue;
                var off = eye - c.at; off.y = 0; See(c.at + off.normalized * 170 + Vector3.up * 75, c.at); yield return snap($"{2000 + n++}-far", 1.5f); count = ParkedCars.Count; Note($"{2000 + n - 1}: from 185 m; shown {count.shown}, near {count.near}; draws {draws.LastValue}, triangles {tris.LastValue}");
            }
            if (land != null) { Rig.enabled = true; yield break; }

            // Every kind in a row: the standing ones, what they are from far off, and the full ones that drive.
            var row = new GameObject("Row").transform; var spot = new Vector3(545, 0, 700); row.position = spot; row.rotation = Quaternion.Euler(0, 90, 0); You.Place(spot + Vector3.left * 14, 0); int at = 0;
            foreach (var kit in new[] { "sedan", "suv", "suv-luxury", "sedan-sports", "hatchback-sports", "truck", "truck-flat", "van", "delivery", "police", "taxi", "bl-tractor", "bl-bus" }) { Catalog.Spawn(row, new[] { kit }, new Vector3(at++ * 3.4f - 20, 0.05f, 0), 200, new Vector3(2.6f, 0, kit == "bl-bus" ? 9.8f : 5.5f), true, kit); }
            for (int i = 0; i < 4; i++) { See(row.TransformPoint(new Vector3(i * 11 - 15, 2.8f, -9)), row.TransformPoint(new Vector3(i * 11 - 14, 0.9f, 0))); yield return snap($"{2000 + n++}-kits", 1.5f); }
            Destroy(row.gameObject);
            foreach (var kit in new[] { "taxi", "van", "delivery", "police", "bl-tractor" })
            {
                Car c = null; foreach (var x in FindObjectsOfType<Car>()) if (x.Spec != null && x.Spec.Kit == kit && x.Ai) { c = x; break; }
                if (c == null) { Note("no " + kit + " drives now"); continue; }
                You.Place(Flat(c.transform.position) + c.transform.right * 9, 0); for (int w = 0; w < 5; w++) yield return null; See(c.transform.position + c.transform.forward * 8 + c.transform.right * 4 + Vector3.up * 2.2f, c.transform.position + Vector3.up); yield return snap($"{2000 + n++}-drives-{kit}", 0.2f); Note($"{kit}: {c.Width:0.00} wide, {c.Length:0.00} long");
            }
            Rig.enabled = true;
        }
    }
}

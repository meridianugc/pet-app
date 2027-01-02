using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tour "whatcosts": what the graphics chip has to work through in six views. For every kind of thing in the
    /// picture: how many triangles, how far off, and how many dots of the screen each triangle gets. Under a few dots
    /// a triangle is work nobody can see. Report: whatcosts-report.txt.
    public partial class Life
    {
        class CostRow { public int Levels = 99; public long Tris; public int Things; public double Dots; public float Near = float.MaxValue, Far; }

        IEnumerator WhatCostsShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "whatcosts-report.txt"), log.ToString()); }
            Hud.CloseModal(); You.ResetAll(); if (InCar) ExitCar(); SetSpeed(1); Weather.Force = 0; int n = 0;
            // Which of our lines the engine was in when it complained about a shape's size.
            Application.logMessageReceived += (msg, trace, type) => { if (msg.Contains("abnormal mesh")) { var at = new System.Diagnostics.StackTrace().ToString().Split('\n'); Note("ABNORMAL while '" + MeshPack.Step + "' " + string.Join(" < ", at.Where(l => l.Contains("PocketPet")).Skip(1).Take(5).Select(l => l.Trim()))); } };
            using var tris = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Triangles Count"); using var corners = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Vertices Count"); using var draws = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Draw Calls Count");
            // "homecosts": only the streets round home where the phone was slowest on Jan 1 (24 to 30 a second, up to 29 ms of corners), from behind the wheel.
            bool home = OnlyShots == "homecosts"; var slow = new[] { ("Lane east", new Vector3(123, 0, -12), 270f), ("Lane east out", new Vector3(123, 0, -12), 90f), ("Street north", new Vector3(99, 0, 152), 180f), ("Street north up", new Vector3(99, 0, 152), 0f), ("Lane west", new Vector3(-66, 0, 13), 90f), ("North west", new Vector3(-149, 0, 254), 180f), ("North west up", new Vector3(-149, 0, 254), 0f), ("Calm road", new Vector3(-306, 0, 534), 180f) };
            foreach (var (name, at, yaw) in home ? slow : new[] { ("Home", new Vector3(14, 0, -6), 180f), ("Main Street", new Vector3(-22, 0, -57), 90f), ("Showroom street", new Vector3(-190, 0, 375), 0f), ("Maple City", new Vector3(430, 0, -254), 90f), ("Beltway deck", new Vector3(10, 12, -447), 90f), ("Meadow", new Vector3(-190, 0, 460), 180f), ("Highway west", new Vector3(-546, 3.5f, 403), 270f), ("Pinecrest road", new Vector3(-1057, 0, 117), 180f), ("Pinecrest street", new Vector3(-1096, 0, 158), 90f), ("Airport road", new Vector3(119, 0, 646), 180f), ("Airport road north", new Vector3(119, 0, 646), 0f), ("Raised highway", new Vector3(-673, 16.5f, -26), 90f) })
            {
                Save.minute = 14 * 60; You.ResetAll(); You.Place(at, yaw); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.ShoulderFrom(yaw); Rig.Snap();
                for (int i = 0; i < 90; i++) yield return null;
                yield return snap((home ? "195" : "190") + n++ + "-" + name.ToLowerInvariant().Replace(' ', '-'), 1f);
                yield return null; long all = tris.LastValue, calls = draws.LastValue;
                var was = PocketPet.Lighting.Sun.shadows; PocketPet.Lighting.Sun.shadows = LightShadows.None; for (int i = 0; i < 6; i++) yield return null; long noShadow = tris.LastValue, fewer = draws.LastValue; PocketPet.Lighting.Sun.shadows = was;
                float fine = QualitySettings.meshLodThreshold; QualitySettings.meshLodThreshold = 0.0001f; for (int i = 0; i < 6; i++) yield return null; long full = tris.LastValue; if (!home) yield return snap("191" + (n - 1) + "-" + name.ToLowerInvariant().Replace(' ', '-') + "-every-triangle", 0.3f); QualitySettings.meshLodThreshold = fine;
                var sizes = new StringBuilder(); foreach (float k in new[] { 1f, 1.33f, 1.54f }) { QualitySettings.meshLodThreshold = k; for (int i = 0; i < 6; i++) yield return null; sizes.Append($" {k}: {tris.LastValue / 1000}k and {corners.LastValue / 1000}k corners;"); if (k != 1.33f && !home) yield return snap("193" + (n - 1) + "-" + name.ToLowerInvariant().Replace(' ', '-') + "-parts-under-" + (k == 1 ? "a" : "b"), 0.3f); } QualitySettings.meshLodThreshold = fine; Note("    leaving parts out at" + sizes);
                Note($"=== {name}: {full / 1000}k with every model in full; {all / 1000}k triangles in {calls} draws, {noShadow / 1000}k in {fewer} without shadows");
                var cam = Rig.Cam; var planes = GeometryUtility.CalculateFrustumPlanes(cam); var eye = cam.transform.position; var reach = cam.layerCullDistances; var by = new Dictionary<string, CostRow>(); var rings = new SortedDictionary<int, CostRow>();
                float dotsPerRad = 2622f * 0.75f / (2 * Mathf.Atan(Mathf.Tan(cam.fieldOfView * Mathf.Deg2Rad / 2) * cam.aspect));
                foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                {
                    if (!r.enabled || !r.gameObject.activeInHierarchy || !r.isVisible || r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly || (cam.cullingMask & 1 << r.gameObject.layer) == 0) continue;
                    var b = r.bounds; float d = Mathf.Sqrt(b.SqrDistance(eye)); float seen = reach[r.gameObject.layer];
                    if (seen > 0 && (b.center - eye).magnitude > seen || !GeometryUtility.TestPlanesAABB(planes, b)) continue;
                    var m = r is SkinnedMeshRenderer s ? s.sharedMesh : r.TryGetComponent<MeshFilter>(out var f) ? f.sharedMesh : null; if (m == null) continue;
                    long t = 0; for (int i = 0; i < m.subMeshCount; i++) t += m.GetIndexCount(i) / 3;
                    // Flat on the screen a thing covers about its own size: half its triangles face away.
                    float away = Mathf.Max((b.center - eye).magnitude, 1); double dots = Math.Min(Math.Pow(b.extents.magnitude * 1.2f / away * dotsPerRad, 2), 2.6e6);
                    var up = r.transform; string path = ""; var chain = new List<string>(); while (up != null) { chain.Add(up.name); up = up.parent; }
                    chain.Reverse(); path = string.Join("/", chain.Skip(1).Take(3)) + " : " + System.Text.RegularExpressions.Regex.Replace(m.name + " " + (r.sharedMaterial != null ? r.sharedMaterial.name : ""), @"\d+", "#");
                    path = System.Text.RegularExpressions.Regex.Replace(path, @"\d+", "#");
                    int ring = d < 30 ? 30 : d < 100 ? 100 : d < 300 ? 300 : d < 800 ? 800 : d < 2000 ? 2000 : 9999;
                    if (!rings.TryGetValue(ring, out var o)) rings[ring] = o = new CostRow(); if (!by.TryGetValue(path, out var w)) by[path] = w = new CostRow();
                    foreach (var x in new[] { o, w }) { x.Tris += t; x.Levels = Mathf.Min(x.Levels, m.lodCount); x.Things++; x.Dots += dots; x.Near = Mathf.Min(x.Near, d); x.Far = Mathf.Max(x.Far, d); }
                }
                foreach (var o in rings) Note($"  up to {o.Key,5} m: {o.Value.Tris / 1000,6}k triangles, {o.Value.Things,5} things, {o.Value.Dots / Math.Max(o.Value.Tris / 2.0, 1),7:0.0} dots each");
                foreach (var o in by.OrderByDescending(x => x.Value.Tris).Take(45)) Note($"    {o.Value.Tris / 1000,5}k in {o.Value.Things,4}, {o.Value.Near,5:0}-{o.Value.Far,5:0} m, {o.Value.Dots / Math.Max(o.Value.Tris / 2.0, 1),7:0.0} dots each, {o.Value.Levels} versions: {o.Key}");
                // Who throws shadows near enough to count, seen or not.
                var cast = new Dictionary<string, CostRow>();
                foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                {
                    if (!r.enabled || !r.gameObject.activeInHierarchy || !r.isVisible || r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.Off) continue;
                    float d = Mathf.Sqrt(r.bounds.SqrDistance(eye)), upTo = PocketPet.Reach.Shadows[r.gameObject.layer]; if (d > (upTo > 0 ? upTo : 190)) continue;
                    var m = r is SkinnedMeshRenderer s ? s.sharedMesh : r.TryGetComponent<MeshFilter>(out var f) ? f.sharedMesh : null; if (m == null) continue;
                    long t = 0; for (int i = 0; i < m.subMeshCount; i++) t += m.GetIndexCount(i) / 3;
                    var up = r.transform; var chain = new List<string>(); while (up != null) { chain.Add(up.name); up = up.parent; } chain.Reverse();
                    string path = System.Text.RegularExpressions.Regex.Replace(string.Join("/", chain.Skip(1).Take(3)) + " : " + m.name, @"\d+", "#");
                    if (!cast.TryGetValue(path, out var w)) cast[path] = w = new CostRow(); w.Tris += t; w.Things++; w.Near = Mathf.Min(w.Near, d); w.Far = Mathf.Max(w.Far, d);
                }
                Note($"  throwing shadows: {cast.Values.Sum(x => x.Tris) / 1000}k triangles");
                foreach (var o in cast.OrderByDescending(x => x.Value.Tris).Take(home ? 30 : 16)) Note($"    {o.Value.Tris / 1000,5}k in {o.Value.Things,4}, {o.Value.Near,5:0}-{o.Value.Far,5:0} m: {o.Key}");
                yield return null;
            }
            // Mochi's coat from closer and farther off, thinned and in full: they must look the same.
            if (Mochi != null && !home)
            {
                You.ResetAll(); You.Place(new Vector3(14, 0, -6), 180); Mochi.enabled = false;
                var dog = Mochi.transform; dog.SetParent(null); dog.SetPositionAndRotation(new Vector3(16, 0, -9), Quaternion.Euler(0, 60, 0));
                foreach (float far in new[] { 2.5f, 5f, 10f })
                {
                    var eye = dog.position + new Vector3(0.5f, 0.35f, 0.75f).normalized * far; Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null; Rig.Cam.fieldOfView = 50; Rig.Cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(dog.position + Vector3.up * 0.4f - eye));
                    float fine = QualitySettings.meshLodThreshold; yield return snap("192-mochi-" + far.ToString("0") + "m", 0.6f);
                    QualitySettings.meshLodThreshold = 0.0001f; yield return snap("192-mochi-" + far.ToString("0") + "m-every-triangle", 0.3f); QualitySettings.meshLodThreshold = fine;
                }
                Mochi.enabled = true;
            }
            Note("Threshold " + QualitySettings.meshLodThreshold); Note("DONE");
        }
    }
}

using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tour "farcost" (shots 4100-4199): hangs in the suit at four spots over the town and counts what the view is
    /// drawn from: how many draws and triangles are joined far town, and why the rest is drawn on its own. Each spot with
    /// the far town joined in different sizes and from different distances. Report: farcost-report.txt.
    public partial class Life
    {
        IEnumerator FarCostShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "farcost-report.txt"), log.ToString()); }
            using var draws = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Draw Calls Count"); using var tris = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Triangles Count");
            Hud.CloseModal(); You.ResetAll(); if (InCar) ExitCar(); SetSpeed(1); Weather.Force = 0; Save.wanted = 0; Save.heat = 0; Save.day = 23; Save.minute = 11 * 60; Rig.Bounds = Town.CamBounds; Save.beachHomes[ManorHome] = 0; Lab.Yours = false; FindSuitHome();
            var by = suitHome + Quaternion.Euler(0, suitHomeYaw, 0) * Vector3.forward * 5; You.Place(new Vector3(by.x, 0, by.z), suitHomeYaw + 180); Rig.FollowTarget = You.transform; Rig.Snap(); for (int i = 0; i < 40; i++) yield return null;
            if (suitThing == null) { Note("FAIL no suit"); yield break; } suitThing.Acts[0].OnDone(this); var hand = new SuitFlight.Hands(); suitHands = () => hand; int pic = 4100, mask = Rig.Cam.cullingMask; float began = Time.realtimeSinceStartup; while (!Beyond.Built && Time.realtimeSinceStartup - began < 240) yield return null;
            var spots = new[] { ("dunes", new Vector3(-361, 54, -133), 88f), ("city", new Vector3(459, 150, -256), 0f), ("bay", new Vector3(407, 170, -166), 270f), ("coast", new Vector3(-104, 80, -725), 90f), ("street", new Vector3(758, 9, 440), 180f), ("over the street", new Vector3(740, 30, 430), 250f) };
            foreach (var (square, from, ink) in new[] { (200f, 250f, 0) })
            {
                if (true) { ShapeShelf.FarView(false); Time.timeScale = 1; Rig.Cam.cullingMask = 0; float t = Time.realtimeSinceStartup; while (!ShapeShelf.FarGone && Time.realtimeSinceStartup - t < 240) { suitFly.Heat = 0.2f; yield return null; } if (!ShapeShelf.FarGone) { Note("FAIL the far view doesn't go"); break; } ShapeShelf.FarTry(square, from); ShapeShelf.InkFrom = ink; ShapeShelf.FarView(true); }
                Note($"======== squares of {square:0} m, joined from {from:0} m, painted from step {ink}, {Kit.Dots} dots on the chart");
                foreach (var (name, at, yaw) in spots)
                {
                    Time.timeScale = 1; Rig.Cam.cullingMask = 0; suitFly.Throw(at, Vector3.zero); hand = new SuitFlight.Hands { Yaw = yaw, Pitch = -8 }; float t = Time.realtimeSinceStartup; int ready = 0;
                    while (Time.realtimeSinceStartup - t < 150 && ready < 40) { suitFly.Pos = at; suitFly.Vel = Vector3.zero; suitFly.Heat = 0.2f; suitYaw = suitCamYaw = yaw; suitTilt = -8; suitCamHigh = at.y; ready = ShapeShelf.FarReady && Time.realtimeSinceStartup - t > 6 ? ready + 1 : 0; yield return null; }
                    Rig.Cam.cullingMask = mask; Time.timeScale = 0; for (int i = 0; i < 10; i++) yield return null; long d1 = draws.LastValue, t1 = tris.LastValue;
                    Note($"=== {name}: draws {d1}, triangles {t1 / 1000}k; ready {ready >= 40} after {Time.realtimeSinceStartup - t:0} s, squares {ShapeShelf.FarShown} of {ShapeShelf.FarSquares}, pieces {ShapeShelf.FarPieces}, {ShapeShelf.FarBytes >> 20} MB, {PerfLog.UsedGb:0.00} GB, parts left out {ShapeShelf.FarSpecks}"); yield return snap(pic++ + $"-{name}-paint{ink}", 0);
                    var sun = PocketPet.Lighting.Sun; var had = sun.shadows; sun.shadows = LightShadows.None; for (int i = 0; i < 6; i++) yield return null; Note($"  without shadows: draws {draws.LastValue}, triangles {tris.LastValue / 1000}k"); sun.shadows = had; yield return null;
                    Census(true, at);
                    { ShapeShelf.FarBothWays = true; Time.timeScale = 0; for (int i = 0; i < 6; i++) yield return null; Note($"  walls that face away drawn too (may turn: {ShapeShelf.FarMayTurn}): draws {draws.LastValue}, triangles {tris.LastValue / 1000}k"); yield return snap(pic++ + $"-{name.Replace(' ', '-')}-bothways", 0); ShapeShelf.FarBothWays = false; for (int i = 0; i < 6; i++) yield return null; }
                    if (at.y < 70) { Note("  " + OutOfSight.Word + "; " + OutOfSight.Why()); OutOfSight.On = false; for (int i = 0; i < 6; i++) yield return null; Note($"  with what's hidden: draws {draws.LastValue}, triangles {tris.LastValue / 1000}k"); yield return snap(pic++ + $"-{name.Replace(' ', '-')}-all", 0); OutOfSight.On = true; }
                }
            }
            // The same town in the rain and at night: the paints must get wet and dark with the rest.
            foreach (var (name, rain, hour) in new[] { ("rain", 1, 11), ("night", 0, 22) })
            {
                Weather.Force = rain; Save.minute = hour * 60; Time.timeScale = 1; var (_, at, yaw) = spots[1]; suitFly.Throw(at, Vector3.zero); hand = new SuitFlight.Hands { Yaw = yaw, Pitch = -8 }; float t = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t < 30) { suitFly.Pos = at; suitFly.Vel = Vector3.zero; suitFly.Heat = 0.2f; suitYaw = suitCamYaw = yaw; suitTilt = -8; suitCamHigh = at.y; yield return null; }
                Note($"=== {name}: draws {draws.LastValue}, triangles {tris.LastValue / 1000}k"); yield return snap(pic++ + "-city-" + name, 0);
            }
            Time.timeScale = 1; Note("done");

            void Census(bool all, Vector3 near)
            {
                var cam = Rig.Cam; var eye = cam.transform.position; var planes = GeometryUtility.CalculateFrustumPlanes(cam); var far = cam.layerCullDistances; ShapeShelf.FarWhyAgain();
                var why = new SortedDictionary<string, (int n, long t)>(); var kinds = new Dictionary<string, (int n, long t, float a, float b)>(); var looks = new Dictionary<Material, int>(); int sum = 0; long sumT = 0;
                foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                {
                    if (!r.enabled || !r.isVisible || r.forceRenderingOff || r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly || !GeometryUtility.TestPlanesAABB(planes, r.bounds)) continue; float d = (r.bounds.center - eye).magnitude; if (far[r.gameObject.layer] > 0 && d > far[r.gameObject.layer]) continue;
                    var mesh = r is SkinnedMeshRenderer s ? s.sharedMesh : r.TryGetComponent<MeshFilter>(out var mf) ? mf.sharedMesh : null; if (mesh == null) continue; int n = mesh.subMeshCount; long t = 0; for (int i = 0; i < n; i++) t += mesh.GetIndexCount(i) / 3;
                    string w = r is MeshRenderer mr ? ShapeShelf.FarWhy(mr, eye) : "people"; string band = d < 150 ? "0-150" : d < 350 ? "150-350" : d < 600 ? "350-600" : d < 900 ? "600-900" : d < 1400 ? "900-1400" : "1400+"; sum += n; sumT += t;
                    var key = w + " | " + band; why.TryGetValue(key, out var x); why[key] = (x.n + n, x.t + t); if (w == "joined") foreach (var m in r.sharedMaterials) { looks.TryGetValue(m, out int c); looks[m] = c + 1; }
                    var p = r.transform; string path = p.name; for (int i = 0; i < 2 && p.parent != null; i++) { p = p.parent; path = p.name + "/" + path; } path = w + ": " + System.Text.RegularExpressions.Regex.Replace(path, @"\d+", "#"); kinds.TryGetValue(path, out var k); kinds[path] = (k.n + n, k.t + t, k.n == 0 ? d : Mathf.Min(k.a, d), Mathf.Max(k.b, d));
                }
                Note($"  counted {sum} draws, {sumT / 1000}k triangles; joined pieces use {looks.Count} materials: " + string.Join(", ", looks.OrderByDescending(x => x.Value).Take(12).Select(x => x.Key.name + " " + x.Value)));
                foreach (var o in why) Note($"    {o.Value.n,5} draws {o.Value.t / 1000,5}k  {o.Key} m");
                if (all) foreach (bool big in new[] { false, true }) { Note(big ? "      most triangles" : "      most draws"); foreach (var o in kinds.OrderByDescending(x => big ? x.Value.t : x.Value.n).Take(35)) Note($"      {o.Value.n,4} draws {o.Value.t / 1000,5}k, {o.Value.a:0}-{o.Value.b:0} m: {o.Key}"); }
            }
        }
    }
}

using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tour "flying" (shots 1300-1339): flies the Skylark by its own stick and throttle from Eastgate Field.
    /// A takeoff from start to climb, both views, the town, the bridges, the towers and the mountains from the air,
    /// the land and sea past the edge, a landing, a flight into a building, and waking up after it.
    /// flying-report.txt has the numbers of every part and what the plane's map of solid things knew.
    public partial class Life
    {
        static string FireCount()
        {
            var s = ""; foreach (var p in FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None)) if (p.particleCount > 0) s += p.name + " " + p.particleCount + ", ";
            return s + "smoke blend " + (fireSmoke != null ? fireSmoke.GetFloat("_SrcBlend") + "/" + fireSmoke.GetFloat("_DstBlend") : "none");
        }

        IEnumerator FlyingShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "flying-report.txt"), log.ToString()); }
            using var draws = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Draw Calls Count");
            using var tris = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Triangles Count");
            Hud.CloseModal(); You.ResetAll(); if (InCar) ExitCar();
            SetSpeed(1); Save.wanted = 0; Save.heat = 0; Save.money = Mathf.Max(Save.money, 12000000); Save.day = 23; Save.minute = 10 * 60 + 30;
            Rig.Bounds = Town.CamBounds;
            You.Place(Town.FieldStand, 0); BuyBiz("eastgate"); Hud.CloseModal(); FieldTick();
            Note("plane " + (fieldPlane != null) + " skylark " + (fieldPlane != null && fieldPlane.GetComponent<Skylark>() != null) + " tops " + fieldTops.Count);
            var by = fieldPlane.position + Quaternion.Euler(0, fieldParkYaw, 0) * Vector3.left * 2.8f; You.Place(by, 0);
            Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = fieldPlane.position + Vector3.up * 1.4f; Rig.Yaw = fieldParkYaw + 215; Rig.Pitch = 12; Rig.Distance = 11;
            yield return snap("1300-parked", 2.5f);
            for (int i = 0; i < 30; i++) { FieldTick(); yield return null; }          // a moment beside her, as when you walk up
            FlyDial(); yield return snap("1301-dial", 1.5f); Hud.CloseModal(); FindFirstObjectByType<RadialDial>()?.Close(); yield return null;

            Vector2 hand = Vector2.zero; flyStick = () => hand; float t0 = Time.realtimeSinceStartup;
            // What the shapes and pictures weigh, by kind.
            void Weigh(string at)
            {
                long MB(long b) => b >> 20; long far = 0, past = 0, shapes = 0, tex = 0, screens = 0; int n = 0;
                foreach (var m in Resources.FindObjectsOfTypeAll<Mesh>()) { long b = UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(m); n++; if (m.name == "Far view") far += b; else if (m.name.StartsWith("Beyond ") || m.name == "Far woods") past += b; else shapes += b; }
                foreach (var x in Resources.FindObjectsOfTypeAll<Texture>()) { long b = UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(x); if (x is RenderTexture) screens += b; else tex += b; }
                Note($"  weighs {at}: {n} shapes {MB(shapes)} MB, joined {MB(far)} MB, past the edge {MB(past)} MB, pictures {MB(tex)} MB, screen buffers {MB(screens)} MB");
            }
            Note("on foot: " + PerfLog.UsedGb.ToString("0.00") + " GB, " + PerfLog.Split()); Weigh("on foot"); t0 = Time.realtimeSinceStartup;
            BoardPlane(); Note($"boarding took {(Time.realtimeSinceStartup - t0) * 1000:0} ms, in plane {InPlane}, block {FlyBlock(Save) ?? "none"}");
            if (!InPlane) yield break;
            float wait = Time.realtimeSinceStartup; while (!Beyond.Built && Time.realtimeSinceStartup - wait < 240) yield return null;
            Note($"land past the edge ready after {Time.realtimeSinceStartup - wait:0.0} s: {Beyond.Report}");
            while (!flyAir.Ready && Time.realtimeSinceStartup - wait < 300) yield return null;
            void Air(string at) => Note($"  map at {at}: ready {flyAir.Ready}, shapes {flyAir.Shapes}, boxes {flyAir.Boxes}, read {flyAir.Read}, failed {flyAir.Failed}, tiles {flyAir.TileCount}");
            Air("the field"); yield return snap("1302-in-the-plane", 2);
            FlyView1(true); yield return snap("1303-cockpit-parked", 2); FlyView1(false);

            // The takeoff, by hand: full throttle, hold the middle, pull when the arrow shows.
            float run = Town.FieldRunX, z0 = RunZ0(FieldTier) + 6; flyer.Park(new Vector3(run, 0, z0), 0); flyCamYaw = 0; flyer.Lever = 1; float clock = 0; bool up = false, shot1 = false;
            void Hold(float yaw, float feet)
            {
                float turn = Mathf.DeltaAngle(flyer.Yaw, yaw); hand.x = Mathf.Clamp(turn / 25, -1, 1);
                hand.y = flyer.OnGround ? (flyer.V > flyer.LiftSpeed * 1.02f ? 0.8f : 0) : Mathf.Clamp((feet / 3.28f - flyer.Pos.y) / 25, -0.8f, 0.55f);
            }
            while (InPlane && !flyCrashed && clock < 45)
            {
                Hold(Mathf.Clamp((run - flyer.Pos.x) * 3, -10, 10), 600); FlyTick(); FlyTick(); clock += 3 * Mathf.Min(Time.deltaTime, 0.12f);
                if (!shot1 && flyer.V > 22) { shot1 = true; yield return snap("1304-takeoff-roll", 0); }
                if (!up && !flyer.OnGround) { up = true; Note($"off the ground after {flyer.Pos.z - z0:0} m at {flyer.V * FlightModel.ToKnots:0} knots, {clock:0} s"); yield return snap("1305-lifting-off", 0); }
                yield return null;
            }
            Note($"45 s on: {flyer?.Pos}, {flyer?.V * FlightModel.ToKnots:0} knots, crashed {flyCrashed} {flyWhy}");
            if (!InPlane || flyCrashed) { Note("the takeoff failed"); yield return snap("1306-failed", 1); if (!InPlane) yield break; }

            // What's left to draw from up here, by kind.
            void Count()
            {
                var kinds = new System.Collections.Generic.Dictionary<string, int>();
                foreach (var r in FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                {
                    if (!r.isVisible || r.forceRenderingOff) continue; float far = (r.bounds.center - Rig.Cam.transform.position).magnitude;
                    string k = (r.name.StartsWith("Far ") ? "joined" : Beyond.Owns(r.transform) ? "beyond" : r.GetComponentInParent<LODGroup>() != null ? "trees and other LODs" : r is SkinnedMeshRenderer ? "people" : r.gameObject.layer != 0 ? "layer " + r.gameObject.layer : "whole things") + (far > 460 ? " far" : " near");
                    kinds.TryGetValue(k, out int n); kinds[k] = n + r.sharedMaterials.Length;
                }
                var line = "  seen:"; foreach (var kv in kinds) line += " " + kv.Key + " " + kv.Value + ","; Note(line);
                // What's still drawn on its own out there, by name: the most of it first.
                var names = new System.Collections.Generic.Dictionary<string, int>();
                foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                {
                    if (!r.isVisible || r.forceRenderingOff || r.gameObject.layer != 0 || r.name.StartsWith("Far ") || Beyond.Owns(r.transform) || (r.bounds.center - Rig.Cam.transform.position).magnitude < 460 || r.GetComponentInParent<LODGroup>() != null) continue;
                    var m = r.GetComponent<MeshFilter>()?.sharedMesh; bool clear = r.sharedMaterial != null && r.sharedMaterial.renderQueue > 2500;
                    string k = r.name + "/" + (m != null ? m.name + " " + m.vertexCount / 200 * 200 : "-") + (clear ? " clear" : "") + (r.HasPropertyBlock() ? " tinted" : ""); names.TryGetValue(k, out int n); names[k] = n + r.sharedMaterials.Length;
                }
                var top = new System.Collections.Generic.List<string>(names.Keys); top.Sort((a, b) => names[b].CompareTo(names[a])); var said = $"  alone out there ({top.Count} kinds):"; for (int i = 0; i < top.Count && i < 30; i++) said += " " + top[i] + " x" + names[top[i]] + ";"; Note(said);
                Note($"  far view: ready {ShapeShelf.FarReady}, squares {ShapeShelf.FarSquares}, joined now {ShapeShelf.FarShown}, pieces {ShapeShelf.FarPieces}, stand for {ShapeShelf.FarHidden}, {ShapeShelf.FarBytes >> 20} MB, given up {ShapeShelf.FarBroken}{ShapeShelf.Word}");
            }

            // Pictures from here and there: put the plane in the air, let it fly a moment, look.
            IEnumerator Over(string name, Vector3 at, float yaw, bool inside = false, float side = 0, float look = 0, float bank = 0)
            {
                if (!InPlane) yield break;
                flyer.Pos = at; flyer.Yaw = yaw; flyer.V = 56; flyer.Lever = 0.75f; flyer.Power = 0.75f; flyer.Gamma = flyer.Pitch = 0; flyer.Bank = 0; flyer.OnGround = false; flyer.FlapSetting = 0; flyAloft = 20; FlyView1(inside); flyCamYaw = yaw;
                flyAir.Follow(at, flyer.Velocity); float feet = at.y * 3.28f; for (int i = 0; i < 14; i++) { Hold(yaw + bank * i * 3, feet); if (bank != 0) hand.x = bank; FlyLookAt(side, look); yield return null; if (!InPlane || flyCrashed) break; }
                float until = Time.realtimeSinceStartup + 40; var stay = flyer != null ? flyer.Pos : at; while (InPlane && !flyAir.Ready && Time.realtimeSinceStartup < until) { flyer.Pos = stay; yield return null; }
                if (name.StartsWith("1311")) { until = Time.realtimeSinceStartup + 420; int w = 0; while (InPlane && !ShapeShelf.FarReady && Time.realtimeSinceStartup < until) { flyer.Pos = stay; if (++w % 60 == 0) yield return snap("1311-joining", 0); else yield return null; } }
                yield return snap(name, 0); Count(); Note($"{name}: {flyer?.Pos} {flyer?.V * FlightModel.ToKnots:0} knots, draws {draws.LastValue}, triangles {tris.LastValue / 1000}k, crashed {flyCrashed} {(flyCrashed ? flyWhy : "")}");
            }
            yield return Over("1310-field-from-above", new Vector3(1700, 90, 560), 5);
            yield return Over("1311-city-chase", new Vector3(560, 170, -430), 330);
            Note("over the city: " + PerfLog.UsedGb.ToString("0.00") + " GB, " + PerfLog.Split()); Weigh("over the city");
            yield return Over("1312-city-cockpit", new Vector3(520, 120, -470), 335, true);
            yield return Over("1313-cockpit-left", new Vector3(520, 150, -200), 0, true, -70, -12);
            yield return Over("1314-turning", new Vector3(700, 140, 100), 270, false, 0, 0, 0.8f);
            yield return Over("1315-bay-and-bridges", new Vector3(860, 110, -420), 20); Air("the bay");
            yield return Over("1316-under-the-air", new Vector3(1500, 60, -300), 90);
            yield return Over("1317-coast", new Vector3(-300, 80, -760), 80);
            yield return Over("1318-mountains", new Vector3(-700, 210, 100), 280); yield return Over("1319-mountains-edge", new Vector3(-1620, 330, 500), 285); yield return Over("1319b-back-country", new Vector3(-2300, 420, 700), 300);
            yield return Over("1320-farms-north", new Vector3(700, 190, 1380), 10); yield return Over("1321-farms-low", new Vector3(900, 45, 1600), 40);
            yield return Over("1322-farms-east", new Vector3(1860, 150, 300), 80); yield return Over("1323-farms-cockpit", new Vector3(1960, 120, 500), 60, true);
            yield return Over("1324-ocean", new Vector3(500, 120, -1100), 170); yield return Over("1325-north-west", new Vector3(-350, 260, 1350), 325);
            var barn = GameObject.Find("Farm"); if (barn != null) { var b = barn.transform.position; yield return Over("1326-farm", b + new Vector3(-60, 26, -90), 34); }
            float minute = Save.minute; Save.minute = 19 * 60 + 20; yield return Over("1327-dusk", new Vector3(700, 150, -500), 340); Save.minute = 22 * 60; yield return Over("1328-night", new Vector3(560, 150, -430), 330); yield return Over("1329-night-cockpit", new Vector3(520, 130, -470), 335, true); Save.minute = minute;

            // Does it know what it can hit? Points in and out of things.
            void Is(string what, Vector3 p, bool want) => Note($"  {what} at {p}: {(flyAir.Hit(p) ? "solid" : "clear")}{(flyAir.Hit(p) == want ? "" : "  <-- WRONG")}, top {flyAir.Top(p.x, p.z):0.0}");
            if (InPlane && !flyCrashed)
            {
                (Rect r, float top) tall = default; foreach (var (r, top) in Town.Roofs) if (top > tall.top) tall = (r, top);
                var c = new Vector3(tall.r.center.x, tall.top * 0.6f, tall.r.center.y); yield return Over("1330-tallest", c + new Vector3(0, 0, -520) + Vector3.up * 8, 0); Air("the tallest roof " + tall.top);
                Is("over it", new Vector3(c.x, tall.top + 30, c.z), false); Is("beside it", new Vector3(c.x, 60, tall.r.yMin - 14), false);
                // Straight into it.
                float s = 0; while (InPlane && !flyCrashed && s < 20) { hand = Vector2.zero; s += Mathf.Min(Time.deltaTime, 0.12f); yield return null; }
                Note($"flew at it: crashed {flyCrashed} {flyWhy} at {flyer?.Pos}"); 
                // Slowed right down for the pictures: this machine draws a frame every second or two.
                for (int i = 0; i < 2; i++) yield return null; Time.timeScale = 0.03f; Note("  fire: " + FireCount()); yield return snap("1331-crash", 0); Time.timeScale = 1; for (int i = 0; i < 2; i++) yield return null; Time.timeScale = 0.03f; yield return snap("1332-crash-later", 0);
                Time.timeScale = 1; for (int i = 0; i < 4; i++) yield return null; Time.timeScale = 0.03f; Note("  fire: " + FireCount()); yield return snap("1334-wreck-burning", 0); Time.timeScale = 1;
                float wake = Time.realtimeSinceStartup; while (InPlane && Time.realtimeSinceStartup - wake < 60) yield return null;
                Note($"after: in plane {InPlane}, awake at {You.transform.position}, back on day {Save.planeBackDay} (today {Save.day}), money {Save.money}"); yield return snap("1333-woke-up", 2);
            }
            Hud.CloseModal(); Save.day = Mathf.Max(Save.day, Save.planeBackDay); Save.minute = 10 * 60 + 30; You.ResetAll(); You.Place(by, 0); ApplyField(); FieldTick();
            Note($"next day: plane {fieldPlane != null && fieldPlane.gameObject.activeSelf}, block {FlyBlock(Save) ?? "none"}");

            // The landing: lined up a kilometre out, power back, following the lights, then the flare.
            BoardPlane();
            if (InPlane)
            {
                var aim = Aim(0); flyer.Pos = new Vector3(run + 6, 62, aim.z - 840); flyer.Yaw = 0; flyer.V = 36; flyer.Lever = flyer.Power = 0.42f; flyer.FlapSetting = 2; flyer.OnGround = false; flyAloft = 30; flyCamYaw = 0; flyLeft = true; float s = 0; bool half = false, low = false, inside = false;
                while (InPlane && !flyCrashed && s < 80)
                {
                    float away = aim.z - flyer.Pos.z, want = Mathf.Max(0, away) * Mathf.Tan(Strips()[0].Glide[0] * Mathf.Deg2Rad), off = want - flyer.Pos.y;
                    hand.x = Mathf.Clamp(Mathf.DeltaAngle(flyer.Yaw, Mathf.Clamp((run - flyer.Pos.x) * 1.5f, -12, 12)) / 25, -1, 1);
                    if (flyer.OnGround) { flyer.Lever = 0; hand.y = 0; if (flyer.V < 0.1f) break; }
                    else if (flyer.Pos.y < 6) { flyer.Lever = 0; hand.y = 0.7f; }
                    else { flyer.Lever = Mathf.Clamp(0.34f + (34 - flyer.V) * 0.06f + off * 0.02f, 0, 1); hand.y = Mathf.Clamp(-0.42f + off * 0.05f, -0.9f, 0.4f); }
                    s += 2 * Mathf.Min(Time.deltaTime, 0.12f); FlyTick();
                    if (!half && away < 560) { half = true; yield return snap("1335-approach", 0); }
                    if (!inside && away < 330) { inside = true; FlyView1(true); yield return null; yield return snap("1336-approach-cockpit", 0); FlyView1(false); }
                    if (!low && flyer != null && flyer.OnGround) { low = true; Note($"touched down at {flyer.Pos}, {flyer.V * FlightModel.ToKnots:0} knots, sinking {flyer.TouchSink:0.0} m/s, bounces {flyBounces}"); yield return snap("1337-touchdown", 0); }
                    yield return null;
                }
                Note($"landing: stopped {flyer?.Pos}, {s:0} s, crashed {flyCrashed} {(flyCrashed ? flyWhy : "")}"); yield return snap("1338-stopped", 1.2f);
                LeavePlane(); Note($"got out: at {You.transform.position}, camera {Rig.Mode}, plane {fieldPlane?.position}, view {Rig.Cam.farClipPlane}"); yield return snap("1339-out", 2);
            }
            for (int i = 0; i < 40; i++) yield return null; Note("back on foot: " + PerfLog.UsedGb.ToString("0.00") + " GB, " + PerfLog.Split());
            Weigh("back on foot"); float gone = Time.realtimeSinceStartup;
            // Off to the diner's side of the field and a little wait: everything the flight brought along has to be gone.
            var walk = You.transform.position + new Vector3(-160, 0, 0); You.Place(walk, 0); Rig.Snap();
            while (Time.realtimeSinceStartup - gone < 60) yield return null;
            Note($"walked away: {PerfLog.UsedGb:0.00} GB, {PerfLog.Split()}; far view {ShapeShelf.FarSquares} squares, {ShapeShelf.FarPieces} pieces shown {ShapeShelf.FarShown}, past the edge {(Beyond.Built ? "still there" : "gone")}"); Weigh("walked away");
            { var op = Resources.UnloadUnusedAssets(); while (!op.isDone) yield return null; System.GC.Collect(); yield return null; } Note($"after a clean-up: {PerfLog.UsedGb:0.00} GB, {PerfLog.Split()}"); Weigh("after a clean-up");
            flyStick = null; Note("done");
        }
    }
}

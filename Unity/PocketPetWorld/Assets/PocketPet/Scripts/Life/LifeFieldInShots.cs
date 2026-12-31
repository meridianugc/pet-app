using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tour "fieldin" (shots 1960-2019): the inside of Eastgate. Walked with the stick, pushed like a thumb would: in from the
    /// curb, up the stairs, through security, down the pier, the offices, back down to claim and the crew room, then up the tower.
    /// It checks that you can get to every spot there is, how long each room takes to go up, and the hangars at every size.
    public partial class Life
    {
        IEnumerator FieldInShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); int bad = 0; void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "fieldin-report.txt"), log.ToString()); } void Check(bool ok, string s) { if (!ok) bad++; Note((ok ? "PASS " : "FAIL ") + s); }
            Hud.CloseModal(); You.ResetAll(); if (InCar) ExitCar(); SetSpeed(1); Save.wanted = 0; Save.heat = 0; Save.money = Mathf.Max(Save.money, 12000000); Save.day = 23; Save.minute = 14 * 60; Rig.Bounds = Town.CamBounds;
            IEnumerator Until(Func<bool> done, float most) => TourWait(done, most);
            You.Place(Town.FieldStand, 0); BuyBiz("eastgate"); Hud.CloseModal(); Save.fieldTier = 3; ApplyField(); FieldTick(); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; var p = fieldPlan; if (p == null) { Note("FAIL no plan"); yield break; }
            float D = p.Door, c = p.Core, up = AirYard.Lift0, wx = AirYard.WalkX(p); bool Quiet() => fieldParts.TrueForAll(x => x.Root != null || x.Away(You.transform.position) > x.Near * 0.6f || x.Down && ParkingGarage.FootY > 2);

            // The stick, pushed toward a spot, until you're there.
            IEnumerator Walk(string what, float x, float z, float floor, float most = 200)
            {
                // The machine draws three pictures a second: the game's own clock goes in small steps, or she strides a yard at a time.
                Time.captureDeltaTime = 0.06f;
                float unit = Hud.Canvas.scaleFactor; var thumb = new Vector2(150, 150) * unit; Hud.Stick.ShotThumb = thumb; yield return null; float t0 = Time.realtimeSinceStartup; Vector3 Left() => Flat(new Vector3(x, 0, z) - You.transform.position);
                while (Left().magnitude > 0.45f && Time.realtimeSinceStartup - t0 < most) { var go = Left(); Rig.Yaw = Mathf.MoveTowardsAngle(Rig.Yaw, Mathf.Atan2(go.x, go.z) * Mathf.Rad2Deg, Time.deltaTime * 200); go = Quaternion.Euler(0, -Rig.Cam.transform.eulerAngles.y, 0) * go; Hud.Stick.ShotThumb = thumb + new Vector2(go.x, go.z).normalized * 85 * unit; yield return null; }
                Time.captureDeltaTime = 0; Hud.Stick.ShotThumb = null; yield return null; float off = Left().magnitude, feet = ParkingGarage.FootY; Check(off < 1 && Mathf.Abs(feet - floor) < 0.4f, $"walked to {what}: {off:0.0} m off, feet at {feet:0.0} of {floor:0.0}, {Time.realtimeSinceStartup - t0:0} s, at {You.transform.position}");
                // Later legs shouldn't fail because of this one.
                if (off >= 0.6f || Mathf.Abs(feet - floor) >= 0.4f) { yield return snap("fail-" + what.Replace(' ', '-'), 0.1f); ParkingGarage.FootY = floor; You.Place(new Vector3(x, 0, z), 0); ParkingGarage.FootY = floor; yield return null; }
            }
            // What you see from where you stand, first person.
            IEnumerator See(string name, float yaw, float pitch = 4)
            {
                yield return Until(Quiet, 20); Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Snap(); You.transform.rotation = Quaternion.Euler(0, yaw, 0); yield return null; yield return null; yield return snap(name, 0.8f); Note($"  {name}: {1 / Mathf.Max(Time.smoothDeltaTime, 0.001f):0} fps, {fieldParts.FindAll(x => x.Root != null).Count} rooms up, {folkGroups.Count} groups");
            }

            You.Place(new Vector3(D, 0, p.Z0 - 7), 0); ParkingGarage.FootY = 0; Rig.Yaw = 0; Rig.Snap(); yield return Until(Quiet, 30); yield return See("1960-curb", 0);
            yield return Walk("the hall", D + 1.2f, p.Z0 + 3, 0); Check(InField, "you're inside, with no loading"); yield return See("1961-hall", 0); yield return See("1962-check-in", 300); yield return See("1963-hall-the-other-way", 70);
            yield return Walk("the foot of the stairs", D, c - 9.6f, 0); yield return Walk("the top of the stairs", D, c + 2.2f, up); yield return See("1964-security", 330); yield return See("1965-down-the-hall", 180, 14);
            // Everything from here on is a path the floor itself finds: past desks and belts, the way a person would.
            for (int i = 0; i < 90 && fieldParts.Exists(x => x.Root == null && x.Name != "Tower" && !x.Name.StartsWith("Hangar")); i++) { var part = fieldParts.Find(x => x.Root == null && x.Name != "Tower" && !x.Name.StartsWith("Hangar")); DrawPart(part); fieldPartDue = Time.time + 60; yield return null; }
            var house = fieldHouse; const float Cell = 0.3f; var from = new Dictionary<(int, int, int), (int, int, int)>(); (int, int, int) Key(float x, float z, float y) => (Mathf.RoundToInt(x / Cell), Mathf.RoundToInt(z / Cell), y > 2 ? 1 : 0); var high = new Dictionary<(int, int, int), float>();
            void Flood(Vector3 a, float y)
            {
                from.Clear(); high.Clear(); var line = new Queue<(int, int, int)>(); var k0 = Key(a.x, a.z, y); from[k0] = k0; high[k0] = y; line.Enqueue(k0);
                while (line.Count > 0) { var k = line.Dequeue(); float h = high[k]; var at = new Vector3(k.Item1 * Cell, 0, k.Item2 * Cell); foreach (var (dx, dz) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }) { var to = at + new Vector3(dx, 0, dz) * Cell; if (AirHouse.At(to) != house || house.Stops(at, to, h)) continue; float n = house.GroundY(to.x, to.z, h); var kn = Key(to.x, to.z, n); if (from.ContainsKey(kn)) continue; from[kn] = k; high[kn] = n; line.Enqueue(kn); } }
            }
            (int, int, int)? Near(Vector3 v, float y, float reach) { (int, int, int)? best = null; float low = reach; int r = Mathf.CeilToInt(reach / Cell); var m = Key(v.x, v.z, y); for (int i = -r; i <= r; i++) for (int j = -r; j <= r; j++) { var k = (m.Item1 + i, m.Item2 + j, m.Item3); if (!from.ContainsKey(k)) continue; float d = new Vector2(k.Item1 * Cell - v.x, k.Item2 * Cell - v.z).magnitude; if (d < low) { low = d; best = k; } } return best; }
            { var clock = System.Diagnostics.Stopwatch.StartNew(); Flood(new Vector3(D, 0, p.Z0 + 3), 0); Note($"{from.Count} spots to stand on, found in {clock.ElapsedMilliseconds} ms"); }
            int tower = 0; foreach (var kv in fieldSpots) { var t = kv.Value; var v = t.Stand; if ((v - TowerFoot).magnitude < 45 && Mathf.Abs(v.z - TowerFoot.z) < 12) { tower++; continue; } float y = house.GroundY(v.x, v.z, v.y > 2 ? up : 0); Check(Near(v, v.y > 2 ? up : 0, 0.75f) != null, $"you can walk up to: {t.Title} ({kv.Key}) at {v}, floor {y:0.0}"); } Note($"{tower} spots in the tower");
            foreach (var part in fieldParts) if (part.Name != "Tower" && part.Name != "Maple hangar" && !part.Name.StartsWith("Hangar")) { float y = part.Up ? up : 0; var m = new Vector3(part.Area.center.x, 0, part.Area.center.y); Check(Near(m, y, 6) != null, "you can walk into: " + part.Name); }
            fieldPartDue = 0;
            // Along a path of its own to a spot, a corner at a time.
            IEnumerator Go(string what, float x, float z, float floor, float most = 420)
            {
                Flood(You.transform.position, ParkingGarage.FootY); var end = Near(new Vector3(x, 0, z), floor, 1); if (end == null) { Check(false, "no way to " + what); ParkingGarage.FootY = floor; You.Place(new Vector3(x, 0, z), 0); ParkingGarage.FootY = floor; yield return null; yield break; }
                var way = new List<Vector3>(); for (var k = end.Value; ; k = from[k]) { way.Add(new Vector3(k.Item1 * Cell, 0, k.Item2 * Cell)); if (from[k].Equals(k)) break; } way.Reverse(); float unit = Hud.Canvas.scaleFactor; var thumb = new Vector2(150, 150) * unit; Hud.Stick.ShotThumb = thumb; yield return null; float t0 = Time.realtimeSinceStartup; int at = 0, still = 0; var was = You.transform.position; Time.captureDeltaTime = 0.08f;
                while (Time.realtimeSinceStartup - t0 < most)
                {
                    var me = Flat(You.transform.position); int best = at; float low = 1e9f; for (int i = at; i < Mathf.Min(way.Count, at + 14); i++) { float d = (way[i] - me).sqrMagnitude; if (d < low) { low = d; best = i; } } at = best; if ((way[way.Count - 1] - me).magnitude < 0.5f) break; var go = way[Mathf.Min(way.Count - 1, at + (still > 8 ? 1 : 3))] - me;     // caught on a rope post: round it, a step at a time
                   
                    Rig.Yaw = Mathf.MoveTowardsAngle(Rig.Yaw, Mathf.Atan2(go.x, go.z) * Mathf.Rad2Deg, Time.deltaTime * 200); go = Quaternion.Euler(0, -Rig.Cam.transform.eulerAngles.y, 0) * go; Hud.Stick.ShotThumb = thumb + new Vector2(go.x, go.z).normalized * 85 * unit; still = (You.transform.position - was).magnitude < 0.01f ? still + 1 : 0; was = You.transform.position; if (still > 50) break; yield return null;
                }
                Time.captureDeltaTime = 0; Hud.Stick.ShotThumb = null; yield return null; float off = (way[way.Count - 1] - Flat(You.transform.position)).magnitude, feet = ParkingGarage.FootY; bool ok = off < 1 && Mathf.Abs(feet - floor) < 0.4f; Check(ok, $"went to {what}: {off:0.0} m off, feet at {feet:0.0}, {Time.realtimeSinceStartup - t0:0} s{(still > 50 ? ", STUCK at " + You.transform.position : "")}");
                if (!ok) { yield return snap("fail-" + what.Replace(' ', '-'), 0.1f); You.Place(new Vector3(x, 0, z), 0); ParkingGarage.FootY = floor; yield return null; }
            }
            yield return Go("the market", p.X0 + 10.6f, c + 9, up); yield return See("1966-market", 250); yield return See("1967-market-2", 20); yield return Go("the lounge", D - 18, c + 14, up); yield return See("1968-lounge", 20); yield return See("1969-lounge-bar", 200);
            var ops = fieldSpots["ops"].Stand; yield return Go("operations", ops.x, ops.z, up); yield return See("1970-operations", 180); yield return See("1971-operations-map", 0); var desk = fieldSpots["ceo"].Stand; yield return Go("your office", desk.x, desk.z, up); yield return See("1972-office", 270); yield return See("1973-office-window", 90);
            yield return Go("the pier", wx + 2.4f, p.Z1 + 5, up); yield return See("1974-pier", 0); yield return Go("gate 2", p.PierX1 - 3.2f, p.Gates[1] + 2, up); yield return See("1975-gate-2", 60); yield return See("1976-gate-2-shops", 250); float last = p.PierZ1 - 6; yield return Go("the end of the pier", wx + 2.4f, last, up, 700); yield return See("1977-end-of-the-pier", 180); yield return See("1978-end-window", 0);
            // Two of the things you do there, done.
            foreach (var id in new[] { "bar", "seat" }) { var t = fieldSpots[id]; if (t.Acts.Count == 0) continue; ParkingGarage.FootY = up; You.Place(new Vector3(t.Stand.x, 0, t.Stand.z), 0); ParkingGarage.FootY = up; yield return Until(Quiet, 20); int cash = Save.money; You.ResetAll(); You.Enqueue(t, t.Acts[0]); yield return Until(() => You.Current != null, 10); Check(You.Current != null, $"{t.Title}: {t.Acts[0].Name} started"); yield return Until(() => false, 1.5f); Rig.Yaw = 30; yield return snap("198" + (id == "bar" ? "0" : "1") + "-" + id, 0.4f); float lift = You.transform.position.y; Note($"  body at {You.transform.position}, feet {ParkingGarage.FootY:0.0}, paid {cash - Save.money}"); You.ResetAll(); yield return null; }
            ParkingGarage.FootY = 0; You.Place(new Vector3(D, 0, c - 10), 0); ParkingGarage.FootY = 0; yield return null; var lost = fieldSpots["lost"].Stand; yield return Go("baggage claim", lost.x, lost.z, 0); yield return See("1982-claim", 270); yield return See("1983-claim-2", 210); var cup = fieldSpots["crew"].Stand; yield return Go("the crew room", cup.x, cup.z, 0); yield return See("1984-crew-room", 180); yield return See("1985-crew-room-2", 130);
            Save.minute = 21 * 60 + 40; You.Place(new Vector3(D + 1.2f, 0, p.Z0 + 3), 0); ParkingGarage.FootY = 0; yield return null; yield return See("1986-hall-at-night", 340); ParkingGarage.FootY = up; You.Place(new Vector3(wx + 2.4f, 0, p.Gates[2]), 0); ParkingGarage.FootY = up; yield return null; yield return See("1987-pier-at-night", 60); Save.minute = 14 * 60;

            // The tower: in by its door and round and round to the top.
            {
                var f = TowerFoot; ParkingGarage.FootY = 0; You.Place(f + new Vector3(12, 0, 0), 270); Rig.Yaw = 270; Rig.Snap(); yield return Until(() => fieldParts.Find(x => x.Name == "Tower").Root != null, 20); yield return Walk("the tower's radar room", f.x + 5, f.z, 0); yield return See("1990-radar-room", 330); yield return See("1991-tower-stairs", 270);
                float unit = Hud.Canvas.scaleFactor; var thumb = new Vector2(150, 150) * unit; Hud.Stick.ShotThumb = thumb; yield return null; Time.captureDeltaTime = 0.05f; float t0 = Time.realtimeSinceStartup, top = 0; float roof = TowerHigh + 0.45f;
                while (ParkingGarage.FootY < roof - 0.1f && Time.realtimeSinceStartup - t0 < 700) { var o = Flat(You.transform.position - f); float a = Mathf.Atan2(o.x, o.z) * Mathf.Rad2Deg; var goal = o.magnitude > 2.4f ? f : f + Quaternion.Euler(0, a + 28, 0) * Vector3.forward * 1.45f; var go = Flat(goal - You.transform.position); Rig.Yaw = Mathf.Atan2(go.x, go.z) * Mathf.Rad2Deg; go = Quaternion.Euler(0, -Rig.Cam.transform.eulerAngles.y, 0) * go; Hud.Stick.ShotThumb = thumb + new Vector2(go.x, go.z).normalized * 85 * unit; top = Mathf.Max(top, ParkingGarage.FootY); yield return null; }
                Time.captureDeltaTime = 0; Hud.Stick.ShotThumb = null; yield return null; Check(top > roof - 0.45f, $"climbed the tower to {top:0.0} of {roof:0.0} m in {Time.realtimeSinceStartup - t0:0} s"); if (top < roof - 0.45f) { yield return snap("fail-tower", 0.1f); ParkingGarage.FootY = roof; You.Place(f + new Vector3(-2.9f, 0, 0), 0); ParkingGarage.FootY = roof; yield return null; } yield return See("1992-cab", 0); yield return See("1993-cab-2", 180, 10); yield return See("1994-cab-3", 100, 16);
            }
            // The hangars at work, then the small fields.
            foreach (var (name, x, z, yaw) in new[] { ("1995-hangar-1", 1628f, 1423f, 300f), ("1996-hangar-1-engine", 1614f, 1431f, 330f), ("1997-hangar-2", 1628f, 1535f, 230f), ("1998-hangar-2-back", 1600f, 1512f, 60f) }) { ParkingGarage.FootY = 0; You.Place(new Vector3(x, 0, z), 0); yield return null; yield return See(name, yaw); }
            foreach (var part in fieldParts) if (part.Took > 0) Note($"  {part.Name} went up in {part.Took:0} ms");
            for (int tier = 0; tier < 3; tier++) { Save.fieldTier = tier; ApplyField(); FieldTick(); yield return null; You.Place(new Vector3(tier == 2 ? 1634 : 1630, 0, tier == 2 ? 812 : 702), 0); yield return Until(() => fieldParts.Exists(x => x.Root != null), 15); yield return See((2000 + tier * 3) + "-stage-" + tier + "-hangar", 300); if (tier == 1) { You.Place(new Vector3(1674, 0, 690), 0); yield return null; yield return See("2004-fuel-shack", 90); } }
            You.Place(new Vector3(1547, 0, 1652), 0); yield return Until(() => summitFolk != null, 20); yield return See("2010-summit", 270); yield return See("2011-summit-2", 230);
            Note(bad == 0 ? "ALL PASS" : bad + " FAILED");
        }
    }
}

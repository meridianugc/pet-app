using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace PocketPet
{
    /// Can you walk on every floor of every tower? Rides the elevator and the fire stairs for real, checks that the
    /// thumbstick is back afterwards, then pushes it on all 25 floors. "floorwalk1" does Halden Tower and
    /// The Vantage, "floorwalk2" the three walk-in towers. Problems are lines that start with BAD.
    public partial class Life
    {
        IEnumerator FloorWalkShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new System.Text.StringBuilder(); int bad = 0, floors = 0, shot = 1;
            void Bad(string s) { bad++; log.AppendLine("BAD " + s); }
            void Save1() => File.WriteAllText(Path.Combine(folder, "floorwalk-report.txt"), $"{bad} bad, {floors} floors\n" + log + string.Join("\n", Glitches));
            Hud.CloseModal(); You.ResetAll(); if (InCar) ExitCar(); if (ShopIn != null) { ShopIn = null; You.Grid = null; }
            SetSpeed(1); Save.day = 10; Save.minute = 13 * 60; Save.money = 3000000; Save.wanted = 0; Save.heat = 0;
            BuyTower(0, true); BuyTower(1, false); Hud.CloseModal();
            float unit = Hud.Root.lossyScale.x; var thumb = new Vector2(Screen.width * 0.12f, Screen.height * 0.25f);

            // Pushes the stick four ways and says how far you got.
            float went = 0;
            IEnumerator Walk()
            {
                went = 0; Rig.Cam.enabled = false;
                foreach (var way in new[] { Vector2.up, Vector2.right, Vector2.left, Vector2.down })
                {
                    var from = You.transform.position;
                    Hud.Stick.ShotThumb = thumb; yield return null;
                    Hud.Stick.ShotThumb = thumb + way * (70 * unit);
                    for (float t = 0; t < 0.7f; t += Time.deltaTime) yield return null;
                    Hud.Stick.ShotThumb = null; yield return null; yield return null;
                    went = Mathf.Max(went, (You.transform.position - from).magnitude);
                    if (went > 0.8f) break;
                }
                Rig.Cam.enabled = true;
            }
            IEnumerator Ride(int kind, int to, bool stairs)
            {
                string name = TowerName(kind) + (stairs ? " stairs to " : " elevator to ") + to;
                StartCoroutine(stairs ? ClimbTo(to) : RideTo(to));
                yield return null; yield return null;
                for (float w = 0; w < 90 && towerRide; w += Time.unscaledDeltaTime) yield return null;
                yield return new WaitForSecondsRealtime(0.3f);
                if (towerRide) Bad(name + ": the ride never ended");
                if (Tower.OnFloor != to) Bad(name + ": came out on floor " + Tower.OnFloor);
                if (Hud.StickAway) Bad(name + ": no thumbstick afterwards");
                yield return Walk();
                if (went < 0.8f) Bad($"{name}: only walked {went:0.00} m"); else log.AppendLine($"ok {name}: walked {went:0.0} m");
                yield return snap(shot++.ToString("00") + "-" + (stairs ? "stairs" : "lift") + "-" + kind + "-" + to, 0.6f);
                Save1();
            }

            foreach (int kind in OnlyShots == "floorwalk2" ? new[] { 2, 3, 4 } : new[] { 0, 1 })
            {
                if (Town.HighRises[kind] == null) { Bad("no tower " + kind); continue; }
                EnterTower(kind, 1); yield return null;
                yield return Ride(kind, kind == 1 ? 2 : 12, false);
                yield return Ride(kind, kind == 1 ? 24 : 3, false);
                yield return Ride(kind, kind == 1 ? 23 : 4, true);
                yield return Ride(kind, kind == 1 ? 9 : 24, false);
                for (int f = 1; f <= 25; f++)
                {
                    BuildFloor(kind, f); You.ResetAll(); You.Grid = Tower.Grid;
                    You.Place(f == 1 ? Tower.O + new Vector3(14, 0, 3.4f) : Tower.CabOutside, f == 1 ? 0 : 180); TowerCamera(true);
                    yield return null;
                    string name = TowerName(kind) + " floor " + f + " " + FloorLabelAny(kind, f); floors++;
                    if (!Tower.Grid.Walkable(HouseGrid.ToCell(You.transform.position))) Bad(name + ": you arrive inside something");
                    var from = HouseGrid.ToCell(You.transform.position); int free = 0, near = 0;
                    var seen = new System.Collections.Generic.HashSet<Vector2Int> { from }; var next = new System.Collections.Generic.Queue<Vector2Int>(); next.Enqueue(from);
                    while (next.Count > 0) { var c = next.Dequeue(); foreach (var d in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right }) { var n = c + d; if (Tower.Grid.Walkable(n) && !Tower.Grid.HasWall(c, n) && seen.Add(n)) next.Enqueue(n); } }
                    for (int x = 0; x < 28; x++) for (int z = 0; z < 18; z++) { var c = new Vector2Int((int)Tower.O.x + x, (int)Tower.O.z + z); if (Tower.Grid.Walkable(c)) { free++; if (seen.Contains(c)) near++; } }
                    if (near < free * 0.9f) Bad($"{name}: you can only reach {near} of {free} square meters");
                    // You stand at a desk where its chair is, so the square beside it counts too.
                    bool Reach(Vector2Int c) { if (seen.Contains(c)) return true; if (Tower.Grid.Walkable(c)) return false; foreach (var d in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right }) if (seen.Contains(c + d) && !Tower.Grid.HasWall(c, c + d)) return true; return false; }
                    foreach (var t in Tower.Things) if (t != null && !Reach(HouseGrid.ToCell(t.Stand))) Bad($"{name}: can't get to {t.Id} at {t.Stand - Tower.O}");
                    yield return Walk();
                    if (Tower == null || !InTower) { Bad(name + ": walked out of the tower"); EnterTower(kind, f); continue; }
                    if (went < 0.8f) Bad($"{name}: only walked {went:0.00} m"); else log.AppendLine($"ok {name}: walked {went:0.0} m, {near} of {free} square meters");
                    Save1();
                }
                LeaveTower(); yield return null; yield return Walk();
                if (went < 0.8f) Bad($"outside {TowerName(kind)}: only walked {went:0.00} m");
            }

            // The safety net: hide the stick for no reason, it has to come back by itself.
            Hud.SetGameUi(true); yield return new WaitForSecondsRealtime(3);
            if (Hud.StickAway) Bad("the safety net didn't bring the stick back"); else log.AppendLine("ok safety net");
            Save1();
        }
    }
}

using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Can a tap ever take you out of the map? OnlyShots "taps" (1980-1999; "tapsvault" is only the vault and the hideout): goes into every room there is, taps the
    /// floor, the walls and past them from all over the room, really walks some of those taps, then puts you where you
    /// should never be and sees that you come back. Out in town it taps at houses and fences. Report: taps-report.txt.
    /// "wallscanrooms" (and "wallscanrooms2" for the ones you only see on a mission, a ride or abroad) goes into the same rooms and looks for blocked squares with nothing standing on them (RoomScan)
    public partial class Life
    {
        IEnumerator TapShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); int bad = 0, rooms = 0, tapsDone = 0, walked = 0, rescued = 0;
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "taps-report.txt"), log.ToString()); }
            void Check(string what, bool ok, string more = "") { if (!ok) bad++; Note((ok ? "PASS  " : "FAIL  ") + what + (more == "" ? "" : "  (" + more + ")")); }
            void Heard(string text, string stack, LogType type) { if (type == LogType.Exception) { bad++; Note("ERROR " + text + "  @ " + (stack ?? "").Split('\n')[0]); } }
            Application.logMessageReceived += Heard; Time.captureDeltaTime = 1 / 20f;
            var dice = new System.Random(7);
            IEnumerator Fast(float seconds) { Rig.Cam.enabled = false; for (float t = 0; t < seconds; t += Time.deltaTime) yield return null; Rig.Cam.enabled = true; }
            IEnumerator Until(Func<bool> ok, float most) { for (float t = 0; !ok() && t < most; t += Time.deltaTime) yield return null; }
            void Face(float yaw, float pitch) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Focus = You.transform.position; Rig.ShoulderFrom(yaw); Rig.ShoulderPitch = pitch; Rig.Snap(); }
            void Shut() { Hud.CloseModal(); Hud.CloseMenu(); You.ResetAll(); }

            // Is there a wall, or anything you can't stand on, along this walk?
            string Crosses(HouseGrid g, Vector3 from, IReadOnlyList<Vector3> way)
            {
                var at = from; var first = HouseGrid.ToCell(from); var prev = first;
                foreach (var p in way)
                {
                    var d = p - at; d.y = 0; int n = Mathf.Max(1, Mathf.CeilToInt(d.magnitude / 0.05f));
                    for (int i = 1; i <= n; i++)
                    {
                        var c = HouseGrid.ToCell(at + d * ((float)i / n)); if (c == prev) continue;
                        if (!g.Walkable(c)) return "over a blocked square at " + c;
                        if ((c.x == prev.x || c.y == prev.y) && g.HasWall(prev, c)) return "through a wall at " + c;
                        prev = c;
                    }
                    at = p;
                }
                return null;
            }

            IEnumerator Room(string name, Workplace w = null, bool pictures = false)
            {
                Shut(); yield return Fast(0.4f); var g = You.Grid; rooms++;
                if (OnlyShots.StartsWith("wallscanrooms")) { yield return RoomScan(name, g, Note, k => bad += k, snap); yield break; }
                var enter = You.transform.position; var open = new List<Vector2Int>(); var shut = new List<Vector2Int>();
                // Everywhere you can get to from the door.
                var seen = new HashSet<Vector2Int>(); var next = new Queue<Vector2Int>(); var c0 = HouseGrid.ToCell(enter); if (!g.Walkable(c0)) c0 = g.NearestWalkable(c0, c0); seen.Add(c0); next.Enqueue(c0);
                while (next.Count > 0) { var c = next.Dequeue(); open.Add(c); foreach (var s in Beside) { var q = c + s; if (!seen.Contains(q) && g.Walkable(q) && !g.HasWall(c, q)) { seen.Add(q); next.Enqueue(q); } } }
                for (int x = 0; x < g.Width; x++) for (int z = 0; z < g.Depth; z++) { var c = new Vector2Int(g.MinX + x, g.MinZ + z); if (!g.Walkable(c)) shut.Add(c); }
                if (open.Count < 3) { Check(name + ": there's a floor to walk on", false, open.Count + " squares"); yield break; }
                string wrong = null; int went = 0, stayed = 0, tries = 0;
                for (int s = 0; s < 6 && wrong == null; s++)
                {
                    var c = open[s == 0 ? 0 : dice.Next(open.Count)]; var from = HouseGrid.ToWorld(c); You.Place(from, 0);
                    var near = shut.FindAll(q => (q - c).sqrMagnitude < 50);
                    for (int i = 0; i < 40 && wrong == null; i++)
                    {
                        var q = i < 26 && near.Count > 0 ? near[dice.Next(near.Count)] : i < 32 && shut.Count > 0 ? shut[dice.Next(shut.Count)] : new Vector2Int(g.MinX - 3 + dice.Next(g.Width + 6), g.MinZ - 3 + dice.Next(g.Depth + 6));
                        var spot = new Vector3(q.x + (float)dice.NextDouble(), 0, q.y + (float)dice.NextDouble()); tries++; tapsDone++;
                        if (!You.WalkToTap(spot, false)) { stayed++; continue; }
                        went++; string how = Crosses(g, from, You.PathAhead); var end = HouseGrid.ToCell(You.PathEnd.Value);
                        if (how != null || !g.Walkable(end)) wrong = "from " + c + " tapping " + q + ": " + (how ?? "ends on a blocked square " + end);
                        You.ResetAll();
                    }
                    yield return null;
                }
                Check(name + ": " + tries + " taps, " + went + " walked, " + stayed + " ignored", wrong == null, wrong ?? "");

                // Where you stand to use things: never somewhere you can't walk away from.
                var things = w != null ? w.Things : null; string trapped = "";
                if (things != null) foreach (var t in things)
                {
                    if (t == null || t.Dynamic) continue; var c = HouseGrid.ToCell(t.Stand); if (g.Walkable(c)) continue;
                    bool ok = false; foreach (var s in Beside) ok |= g.Walkable(c + s) && !g.HasWall(c, c + s); if (!ok) trapped += t.Title + " ";
                }
                if (trapped != "") Note("INFO  " + name + ": boxed in where you stand for " + trapped);

                // For real, with a finger on the screen, at the wall and at the floor.
                for (int i = 0; i < 3; i++)
                {
                    var c = open[dice.Next(open.Count)]; You.Place(HouseGrid.ToWorld(c), 0); Face(i * 120 + dice.Next(90), 14); yield return Fast(0.2f);
                    var at = new Vector2(Screen.width * (0.2f + 0.6f * (float)dice.NextDouble()), Screen.height * (0.15f + 0.5f * (float)dice.NextDouble())); TapFloor(Rig.Cam.ScreenPointToRay(at), at); walked++;
                    yield return Fast(0.1f); Rig.Cam.enabled = false; yield return Until(() => !You.OnPath, 25); Rig.Cam.enabled = true; var end = HouseGrid.ToCell(You.transform.position);
                    if (!g.Walkable(end) && You.Grid == g) Check(name + ": a real tap ends on open floor", false, "at " + end);
                    if (You.Grid != g) { Note("INFO  " + name + ": the tap walked out through a door"); yield break; }
                    Shut();
                }

                // Already stuck: in the middle of the rock, and off the edge.
                var deep = shut.FindAll(q => { foreach (var s in Beside) if (g.Walkable(q + s)) return false; return true; });
                foreach (bool off in new[] { false, true })
                {
                    if (!off && deep.Count == 0) continue;
                    You.Place(HouseGrid.ToWorld(open[dice.Next(open.Count)]), 0); Face(0, 6); yield return Fast(0.6f); if (You.Grid != g) yield break;
                    var bad0 = off ? new Vector3(g.MinX - 2.5f, 0, g.MinZ + g.Depth * 0.5f) : HouseGrid.ToWorld(deep[dice.Next(deep.Count)]); int had = broughtBack;
                    You.Place(bad0, 90); Face(90, 6); if (pictures && !off) yield return snap("1980-" + name.Replace(' ', '-') + "-stuck", 0.05f);
                    yield return Fast(1.6f); var c = HouseGrid.ToCell(You.transform.position); bool back = You.Grid != g || g.Walkable(c); if (broughtBack > had) rescued++;
                    Check(name + ": brought back from " + (off ? "off the edge" : "inside the walls"), back, OnFootFree ? "at " + c : "not free to walk"); if (pictures && !off) yield return snap("1981-" + name.Replace(' ', '-') + "-back", 0.4f);
                    // And from a save where nobody knows where you were.
                    if (!off) { stayKnown = false; You.Place(bad0, 90); stayOn = g; yield return Fast(1.6f); c = HouseGrid.ToCell(You.transform.position); Check(name + ": brought back with nothing to go by", You.Grid != g || g.Walkable(c) && (ShopIn == null || g.FindPath(c, HouseGrid.ToCell(enter)) is var way && way[way.Count - 1] == HouseGrid.ToCell(enter) || !g.Walkable(HouseGrid.ToCell(enter))), "at " + c); }
                    if (You.Grid != g) yield break;
                }
                Shut();
            }
            IEnumerator Plain(string name, Workplace w)
            {
                if (w == null) { Note("INFO  no room: " + name); yield break; }
                w.FinishBuilding(); ShopIn = w; You.ResetAll(); You.Grid = w.Grid; You.Place(w.Entry, w.EntryYaw); MochiAway = true; Rig.Bounds = w.Bounds; Face(w.EntryYaw, 6); yield return Room(name, w); ToStreet();
            }
            void ToStreet() { ShopIn = null; You.ResetAll(); You.Grid = null; You.Place(new Vector3(0, 0, -57), 0); Rig.Bounds = Town.CamBounds; Face(0, 6); }

            Shut(); if (InCar) ExitCar(); SetSpeed(1); Save.day = 10; Save.minute = 13 * 60; Save.money = 20000000; Save.wanted = 0; Rig.SetFirstPerson(true);

            if (OnlyShots == "tapsvault") { yield return Plain("vault", Vault); yield return Plain("hideout", SecretRoom); Save.garage = 2; Save.gunRoom = true; yield return Plain("vault with the tunnel", Vault); yield return Plain("hideout with the tunnel", SecretRoom); Note(bad == 0 ? "ALL PASSED" : bad + " FAILED"); Application.logMessageReceived -= Heard; Time.captureDeltaTime = 0; yield break; }

            if (OnlyShots == "wallscanrooms2")
            {
                // The rooms you only get into on a mission, on a ride, behind bars, abroad, or in somebody else's house.
                IEnumerator Once(string name, Func<Workplace> make) { var w = make(); yield return Plain(name, w); if (w != null) Destroy(w.gameObject); yield return null; }
                Workplace Made(string id, float x, float z) => Workplace.Build(transform, id, new Vector3(x, 0, z));
                Workplace Shop(string id, float x) { string keep = Workplace.NextBizRoom; Workplace.NextBizId = Workplace.NextBizRoom = id; Workplace.NextBizName = "Back room"; Workplace.NextBizColor = "#B3261E"; var w = Made("biz", x, 30); Workplace.NextBizRoom = keep; return w; }
                yield return Once("lockup", () => StartRoom("lockup", false)); yield return Once("prison", () => StartRoom("prison", false));
                for (int i = 0; i < 12; i++) { int k = i; yield return Once("somebody's house " + k, () => { Workplace.NextHouse = k; Workplace.NextWealth = k / 11f; Workplace.NextDark = false; return Workplace.Build(transform, "house", HouseAt); }); }
                yield return Once("gala", () => NewGala(false)); yield return Once("evidence", () => Made("evidence", 820, 150)); yield return Once("Crane's vault", () => Workplace.Build(transform, "skyvault", SkyRoomAt)); yield return Once("Site 10", () => Workplace.Build(transform, "siteten", SkyRoomAt)); yield return Once("The rodeo", () => Workplace.Build(transform, "rodeo", SkyRoomAt)); yield return Once("High Lonesome", () => Workplace.Build(transform, "lodge", SkyRoomAt)); foreach (int s in new[] { 2, 3 }) yield return Once("hold " + s, () => { Workplace.HoldStrong = s; return Made("hold", 1160, 180); });
                yield return Once("chop shop", () => Shop("chop", 5440)); yield return Once("spark lab", () => Shop("sparklab", 4900)); yield return Once("yacht cabin", () => Shop("yachtcabin", 5200));
                yield return Once("car warehouse", () => Workplace.Build(transform, "warehouse", WareAt)); yield return Once("tunnel station", () => Workplace.Build(transform, "station", StationAt));
                foreach (var id in new[] { "italy", "sweden", "norrland" }) yield return Once("airport " + id, () => { Workplace.NextAir = StyleFor(id); var w = Made("airport", 5350, 30); Workplace.NextAir = null; return w; });
                for (int c = 0; c < 3; c++) { int n = c; yield return Once("concourse " + n, () => Made("concourse" + n, 5800, 30)); }
                foreach (var (id, x) in new[] { ("airbridge", 6000f), ("airtrain", 6100f), ("citytrain", 7200f), ("cabin", 5700f), ("understop", 7600f), ("undervault", 7400f) }) yield return Once(id, () => Made(id, x, id == "undervault" ? 160 : 30));
                yield return Once("tower cab", () => Workplace.Build(transform, "towercab", Workplace.CabOrigin));
                foreach (var (id, z) in new[] { ("deploy", 200f), ("deploysnow", 1400f), ("deployjungle", 2600f) }) yield return Once(id, () => Made(id, 4400, z)); yield return Once("fleet", () => Made("fleet", 6000, 200));
                Application.logMessageReceived -= Heard; Time.captureDeltaTime = 0; Note(rooms + " rooms"); Note(bad == 0 ? "ALL PASS" : bad + " FAILED"); yield break;
            }

            // The bug itself: level 4, standing by the round table, tapping at the walls all the way round.
            You.Place(Town.TerminalStand + new Vector3(0, 0, -3), 0); yield return Fast(1); EnterTerminal(airHome, airHome.Entry, 0); yield return Fast(1.5f);
            yield return Room("the great hall", airHome); if (Hall.In == airHall || ShopIn == airHome) { EnterSummit(); yield return Fast(1); }
            yield return Room("the hotel", summit); Save.underWays = 15; Save.underLevels = 0xFF; Save.underKey = Save.underIronKey = Save.ironDoorOpen = Save.underPower = Save.deepPass = Save.arkGate = true;
            if (ShopIn != summit) EnterSummit(); yield return Fast(1); StartCoroutine(CabRide(summit, 0, 4)); yield return null; Rig.Cam.enabled = false; yield return Until(() => !garageRide && under != null && ShopIn == under, 150); Rig.Cam.enabled = true;
            if (under != null)
            {
                LeaveOffices(); var g = under.Grid; int through = 0;
                for (int i = 0; i < 16 && OnlyShots != "wallscanrooms"; i++)
                {
                    var from = under.O + new Vector3(34, 0, 27); if (!g.Walkable(HouseGrid.ToCell(from))) from = HouseGrid.ToWorld(g.NearestWalkable(HouseGrid.ToCell(from), HouseGrid.ToCell(from)));
                    Shut(); You.Place(from, 0); Face(i * 22.5f, 12); yield return Fast(0.15f); if (i == 4) yield return snap("1982-round-table-before", 0.3f);
                    var at = new Vector2(Screen.width * 0.5f, Screen.height * 0.47f); TapFloor(Rig.Cam.ScreenPointToRay(at), at); Rig.Cam.enabled = false; yield return Fast(0.1f); Rig.Cam.enabled = false; yield return Until(() => !You.OnPath, 20); Rig.Cam.enabled = true;
                    if (!g.Walkable(HouseGrid.ToCell(You.transform.position))) through++; if (i == 4) yield return snap("1983-round-table-after", 0.3f);
                }
                Check("16 taps at the walls round the round table all stay in the room", through == 0, through + " went through");
                yield return Room("level 4", under, true);
                foreach (int level in new[] { 1, 2, 3, 5, 6, 7, 8 })
                {
                    if (level > UnderDeepest) continue;
                    LeaveOffices(); StartCoroutine(CabRide(under, 0, level)); yield return null; Rig.Cam.enabled = false; yield return Until(() => !garageRide && under != null && ShopIn == under && under.UnderLevel == level, 150); Rig.Cam.enabled = true;
                    bool there = under != null && under.UnderLevel == level; Check("got to level " + level, there); if (!there) break; yield return Fast(2); yield return Room("level " + level, under);
                }
                StartCoroutine(CabRide(under, 0, 0)); yield return null; Rig.Cam.enabled = false; yield return Until(() => !garageRide && !Underground, 150); Rig.Cam.enabled = true;
            }
            LeaveAirForShots(); ToStreet(); yield return Fast(1);

            foreach (var c in Careers.All) if (c.Id != "business") yield return Plain("job " + c.Id, JobRoom(c.Id));
            yield return Plain("gun shop", Outfitters); yield return Plain("club", Club); yield return Plain("bowling", Bowl); yield return Plain("lounge", LoungeRoom); yield return Plain("cottage", Cottage);
            yield return Plain("vault", Vault); yield return Plain("hideout", SecretRoom);
            EnterOffice(); if (AtWork) { yield return Room("office"); if (AtWork) LeaveOffice(); } ToStreet();
            foreach (var h in Homes) if (h.Kind != "maple" && h.Kind != "cottage" && h.Kind != "tower") { EnterResidence(h); if (ShopIn != null) yield return Room("home " + h.Key, ShopIn); ToStreet(); yield return null; }
            foreach (var d in Ceo.Defs) { if (Town.Site(d.Id) == null) continue; EnterBiz(d.Id); if (ShopIn == null) continue; yield return Room("business " + d.Id, ShopIn); if (ShopIn != null) LeaveBiz(); ToStreet(); DropBiz(d.Id); yield return null; }
            foreach (var s in Shops) { EnterRow(s.id); if (ShopIn == null) continue; yield return Room("shop " + s.id, ShopIn); if (ShopIn != null) LeaveRow(); ToStreet(); DropBiz(RowKey + s.id); yield return null; }
            foreach (int kind in new[] { 0, 1, 2 }) { BuyTower(kind, true); foreach (int f in new[] { 1, 2, 5, 9, 14, 20, 25 }) { if (!InTower) EnterTower(kind, f); else BuildFloor(kind, f); You.ResetAll(); You.Grid = Tower.Grid; You.Place(f == 1 ? Tower.O + new Vector3(14, 0, 2.4f) : Tower.CabOutside, 0); yield return Room("tower " + kind + " floor " + f, Tower); } if (InTower) LeaveTower(); ToStreet(); }

            if (OnlyShots == "wallscanrooms") { Application.logMessageReceived -= Heard; Time.captureDeltaTime = 0; Note(rooms + " rooms"); Note(bad == 0 ? "ALL PASS" : bad + " FAILED"); yield break; }

            // Out in town: at houses, fences and shop fronts.
            foreach (var (name, p) in new[] { ("home", new Vector3(12, 0, -10)), ("Main Street", new Vector3(-26, 0, -60.2f)), ("Main Street east", new Vector3(84, 0, -62)), ("Palm Shores", new Vector3(200, 0, -650)), ("Pinecrest", Town.PineDinerDoor), ("the airport", Town.TerminalStand + new Vector3(0, 0, -6)) })
            {
                int into = 0; string where = "";
                for (int i = 0; i < 12; i++)
                {
                    Shut(); You.Place(p, i * 30); Face(i * 30, 9); yield return Fast(0.3f); if (ShopIn != null) { ToStreet(); continue; }
                    if (!StandsWell(You.Grid, false, You.transform.position)) { Note("INFO  " + name + ": the test starts in a blocked spot"); break; }
                    var at = new Vector2(Screen.width * 0.5f, Screen.height * (0.30f + 0.035f * (i % 5))); TapFloor(Rig.Cam.ScreenPointToRay(at), at); walked++; Rig.Cam.enabled = false; yield return Until(() => !You.OnPath, 14); Rig.Cam.enabled = true;
                    if (ShopIn != null) { ToStreet(); continue; }
                    if (!StandsWell(You.Grid, false, You.transform.position)) { into++; where += You.transform.position.ToString("0.0") + " "; }
                }
                Check(name + ": 12 taps all end where you can walk", into == 0, where);
            }
            // Inside a building's walls out in town, pushing the stick.
            var solid = new Vector3(84, 0, -76); Shut(); You.Place(new Vector3(84, 0, -62), 180); Face(180, 6); yield return Fast(0.8f); int was = broughtBack; You.Place(solid, 180); Face(180, 6); float unit = Hud.Canvas.scaleFactor; var thumb = new Vector2(150, 150) * unit;
            if (!WayOut(You.Grid, false, solid)) { Hud.Stick.ShotThumb = thumb; yield return null; Hud.Stick.ShotThumb = thumb + Vector2.up * 85 * unit; yield return Fast(2.5f); Hud.Stick.ShotThumb = null; Check("brought back from inside a building in town", broughtBack > was && WayOut(You.Grid, false, You.transform.position)); } else Note("INFO  that spot in town isn't inside anything");
            yield return snap("1984-back-in-town", 0.4f);

            Note(rooms + " rooms, " + tapsDone + " taps worked out, " + walked + " really walked, " + rescued + " times brought back");
            Application.logMessageReceived -= Heard; Time.captureDeltaTime = 0; Note(bad == 0 ? "ALL PASSED" : bad + " FAILED");
        }
    }
}

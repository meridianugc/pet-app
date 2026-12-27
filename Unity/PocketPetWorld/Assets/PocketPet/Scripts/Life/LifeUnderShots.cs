using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Profiling;

namespace PocketPet
{
    /// Test walks for the airport under the airport. "under1" (1400-1449): the gargoyle, the stone, the stairs, Bag Works, the
    /// elevator and the belt. "under2" (1450-1489): the capybara at 3 AM, the Lost Machine and its ride. "undermem": down and
    /// back up three times, which has to end at the same memory. "under3" (1520-1549): the vent, the Back Rooms and the flooded
    /// stairs. "under4" (1550-1589): the Commission. "under5" (1590-1619): the iron door, the cart and the Buried
    /// Block. "eyesunder" (1490-1519), "eyesunder2" (1620-1689), "eyesunder3" (1690-1719): what it looks like in first person.
    /// "under6" (1760-1809) and "eyesunder4" (1810-1859): the Ark, your suite, the lockdown and the Deep Line.
    /// "under7" (1860-1919) and "eyesunder5" (1920-1979): Hangar Zero, the saucer, a whole night run in the jet, the tank and the truck lift.
    /// "under8" (2000-2059) and "eyesunder6" (2060-2119): the crack and the slide, the Nest, the king, the fight and the three endings.
    /// Each writes under-report.txt.
    public partial class Life
    {
        IEnumerator UnderShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); int bad = 0; var closedOff = new List<Vector2Int>(); Sim.ThroughWalls = 0;
            void Write() => File.WriteAllText(Path.Combine(folder, "under-report.txt"), log.ToString());
            void Note(string s) { log.AppendLine(s); Write(); }
            void Check(string what, bool ok, string more = "") { if (!ok) bad++; Note((ok ? "PASS  " : "FAIL  ") + what + (more != "" ? "  (" + more + ")" : "")); }
            void Heard(string text, string stack, LogType type) { if (type == LogType.Exception) { bad++; Note("ERROR " + text + "  @ " + (stack ?? "").Split('\n')[0]); } }
            Application.logMessageReceived += Heard;
            bool eyes = OnlyShots.StartsWith("eyes");
            long Mem() => (Profiler.GetTotalAllocatedMemoryLong() + Profiler.GetAllocatedMemoryForGraphicsDriver()) / 1048576;
            IEnumerator Clean() { var op = Resources.UnloadUnusedAssets(); while (!op.isDone) yield return null; GC.Collect(); yield return null; }
            IEnumerator Play(float s) { for (float t = 0; t < s; t += Time.deltaTime) yield return null; }
            IEnumerator Until(Func<bool> ok, float most) { float t = 0; while (!ok() && t < most) { t += Time.deltaTime; yield return null; } }
            // Anything that carries you along: never across a wall on the way, and off it a moment after you ask.
            IEnumerator Watched(string name, float after, Action stop)
            {
                yield return Until(() => garageRide, 20); int crossed = 0; string where = ""; var was = You.transform.position; float t0 = Time.time, asked = -1, took = 0; bool shown = false;   // took: in the ride's own time, which runs slow on a slow machine
                while (garageRide && Time.time - t0 < 90)
                {
                    yield return null; if (asked >= 0) took += Mathf.Min(Time.deltaTime, 0.1f); var now = You.transform.position; float step = Flat(now - was).magnitude; if (step > 0.001f && step < 3 && (WallTo(was) || ShopIn.InRock(now))) { crossed++; where = (now - ShopIn.O).ToString("0.0"); } was = now;
                    if (asked < 0 && Time.time - t0 > after && LettingGo) { shown = mainImg.gameObject.activeInHierarchy && offer == letGoAct; asked = Time.time; stop(); }
                }
                Check(name + ": the way out is on the big button", shown); Check(name + ": lets go of you", asked > 0 && !garageRide && took < 5, took.ToString("0.0") + " s after asking"); Check(name + ": never through a wall", crossed == 0, crossed + " " + where);
                yield return Play(0.4f); Check(name + ": on your feet on open floor", !You.Sitting && !undressed && You.Look.gameObject.activeSelf && You.Look.Body.localPosition.sqrMagnitude < 0.01f && ShopIn.Grid.Walkable(HouseGrid.ToCell(You.transform.position)), (You.transform.position - ShopIn.O).ToString("0.0"));
            }
            void Look(float yaw, float pitch) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Focus = You.transform.position; if (eyes) { Rig.ShoulderFrom(yaw); Rig.ShoulderPitch = pitch; } else { Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = 5; } Rig.Snap(); }
            IEnumerator Go(Workplace w, float x, float z, float yaw, float pitch = 6) { Hud.CloseModal(); You.ResetAll(); You.Place(w.O + new Vector3(x, 0, z), yaw); Look(yaw, pitch); yield return Play(0.8f); Look(yaw, pitch); }
            IEnumerator Use(Thing t, string act)
            {
                var a = t.Acts.Find(x => x.Name == act); if (a == null) { Check("found " + act, false); yield break; }
                string no = a.Blocked?.Invoke(Save); if (no != null) { Check(act, false, no); yield break; }
                You.ResetAll(); You.Enqueue(t, a); float w = 0; while (You.Current != null && w < 90) { w += Time.deltaTime; yield return null; }
                if (w >= 90) { Check("got to " + t.Title, false, "stuck at " + (You.transform.position - (ShopIn != null ? ShopIn.O : Vector3.zero)).ToString("0.0")); You.ResetAll(); }
            }
            // One ride: pictures along the way, how long nothing of the town was in sight, and that it lets go of you where it should.
            IEnumerator Ride(string name, IEnumerator ride, int level, params string[] shots)
            {
                Note("-- " + name); bool wasUnder = Underground; float flipped = -1, clock = 0, hidden = 0, last = Time.time; bool away = false; int next = 0; StartCoroutine(ride);
                yield return null; Check(name + " started", garageRide);
                while (garageRide && clock < 150)
                {
                    // Taking a picture takes frames of its own, so go by the clock rather than by adding up the frames seen here.
                    float gone = Time.time - last; last = Time.time; clock += gone; if (away) hidden += gone; away = ShopIn != null && ShopIn == underWay;
                    if (Underground != wasUnder && flipped < 0) flipped = clock;
                    if (away && next < shots.Length && hidden > 0.9f + next * 2.1f) { yield return snap(shots[next], 0.05f); next++; }
                    yield return null;
                }
                Check(name + " finished", !garageRide, clock.ToString("0.0") + " s, " + hidden.ToString("0.0") + " s out of sight");
                Check(name + ": out of sight at least 4 s", hidden >= 4);
                yield return Play(0.3f);
                if (level > 0 && ShopIn != null)
                {
                    int empty = 0; string which = "";
                    foreach (var f in ShopIn.GetComponentsInChildren<MeshFilter>(true))
                        if (f.GetComponent<MeshRenderer>() != null && (f.sharedMesh == null || f.sharedMesh.vertexCount == 0 || ShapeShelf.Shelved(f.sharedMesh))) { if (empty++ < 6) which += f.name + " on " + f.transform.parent?.name + ", "; }
                    Check(name + ": nothing down here borrows a shape from the town", empty == 0, empty + " " + which);
                }
                if (level > 0) Check(name + ": on level " + level, ShopIn != null && ShopIn.UnderLevel == level && Underground && under == ShopIn && underWay == null, "at " + (ShopIn != null ? (You.transform.position - ShopIn.O).ToString("0.0") : "?") + ", longest piece " + (under != null ? under.LongestPiece.ToString("0") + " ms at " + under.LongestAt : "?"));
                else if (level == 0) Check(name + ": all of it gone again", !Underground && under == null && underWay == null, "in " + (ShopIn != null ? ShopIn.Id : "the town"));
                Check(name + ": feet on the floor", Mathf.Abs(ParkingGarage.FootY) < 0.05f && !You.Sitting, ParkingGarage.FootY.ToString("0.00"));
                if (ShopIn != null) Check(name + ": standing where you can walk", ShopIn.Grid.Walkable(HouseGrid.ToCell(You.transform.position)));
            }
            bool Reach(Workplace at, Vector3 to) => at.Grid.FindPath(HouseGrid.ToCell(You.transform.position), HouseGrid.ToCell(to)) is var way && way != null && (way.Count == 0 ? HouseGrid.ToCell(You.transform.position) == HouseGrid.ToCell(to) : way[way.Count - 1] == HouseGrid.ToCell(to));
            void PickOf(string label) { var it = Hud.Dial != null ? Hud.Dial.Find(label) : null; bool ok = it != null && it.Enabled; Check("can pick " + label, ok, it == null ? "not on the dial" : it.Sub); Hud.CloseModal(); if (ok) it.Pick(); }
            IEnumerator Dialed(string shot, string what) { yield return Until(() => !Photo.Busy, 20); yield return snap(shot, 1); Check(what, Hud.Dial != null); }
            Hud.CloseModal(); You.ResetAll(); if (InCar) ExitCar(); SetSpeed(1);
            Save.minute = 13 * 60; Save.money = 20000; Save.wanted = 0; Save.underWays = Save.underLevels = 0; Save.underTop = -1; Save.underKey = Save.underPower = false; Save.underRunDay = Save.underSwapDay = Save.underBagDay = -1;
            CameraRig.ThirdPerson = !eyes; if (eyes) Rig.SetFirstPerson(true);
            You.Place(Town.TerminalStand + new Vector3(0, 0, -3), 0); yield return Play(1); 
            EnterTerminal(airHome, airHome.Entry, 0); yield return Play(1.5f);

            if (OnlyShots == "under1" || OnlyShots == "eyesunder")
            {
                string n = eyes ? "149" : "140";
                yield return Go(airHome, 62.7f, 44.6f, 25, 14); yield return snap(n + "0-gargoyle", 1);
                yield return Use(airHome.Stony, "Listen to it"); yield return snap(n + "1-gargoyle-talks", 0.6f); yield return Use(airHome.Stony, "Listen to it"); yield return Play(1);
                yield return Go(airHome, 69, 43.4f, 130, 12); yield return snap(n + "2-belt-into-the-wall", 1);
                yield return Go(airHome, 9, 61, 0, 10); yield return snap(n + "3-the-stone", 1);
                yield return Use(airHome.Stone, "Press the raised dots"); Check("the stone opens up close", StonePanel.IsOpen); yield return snap(n + "4-stone-close-up", 0.8f);
                StonePanel.Spell("WLBOE"); yield return Play(1.5f); Check("the wrong order does nothing", StonePanel.IsOpen && !airHome.StoneOpen && !stoneBusy);
                StonePanel.Spell("BELOW"); yield return Until(() => stoneBusy, 5); Rig.Yaw = 180; yield return Play(1.0f); Look(180, 24); yield return snap(n + "5-floor-going-down", 0.1f);
                yield return Until(() => airHome.StoneOpen, 8); Check("the floor opened", airHome.StoneOpen); Look(180, 26); yield return snap(n + "6-stairs-in-the-floor", 0.5f);
                yield return Ride("stairs down", StairsDown(airHome), 1, n + "7-stairs-a", n + "8-stairs-b"); yield return snap(n + "9-first-look", 1);
                n = eyes ? "150" : "141"; var w = under;
                yield return Go(w, 34, 33, 200, 10); yield return snap(n + "0-bag-works", 1);
                yield return Go(w, 12, 20, 80, 6); yield return snap(n + "1-belts", 1);
                var crew = w.Crowd[0].transform.position; yield return Until(() => false, 0.1f); You.Place(Flat(crew) + new Vector3(2.2f, 0, 2.2f), 225); Look(225, 8); calledOutAt = 0; yield return snap(n + "2-called-out", 0.8f); Check("the crew notice you", calledOut > 0);
                yield return Go(w, 5, 41, 270, 6); yield return snap(n + "3-lockers", 0.6f); int top = Save.top;
                yield return Use(w.St["vests"], "Put on a crew vest"); Check("wearing the vest", Save.top == VestTop && InVest); Look(90, 6); yield return snap(n + "4-in-the-vest", 0.8f);
                yield return Go(w, 22, 38.4f, 180, 4); yield return snap(n + "4b-break-room-photo", 0.6f); Save.underPhotos &= ~2; yield return Use(w.St["photo"], "Take the photo"); Check("photo 1", PaperPanel.IsOpen && (Save.underPhotos & 2) != 0); Hud.CloseModal();
                yield return Go(w, 63, 41, 60, 6); yield return Use(w.Boss, "Talk to Marge"); yield return snap(n + "5-marge", 0.6f);
                yield return Use(w.St["keys"], "Take the key with the green tag"); Check("got the key", Save.underKey);
                yield return Use(w.St["swap"], "Swap a suitcase"); yield return Until(() => !Photo.Busy, 20); yield return snap(n + "6-swap-dial", 1.2f); Check("the bags are shown", Hud.Dial != null); Hud.CloseModal(); int cash = (int)Save.money; SwapFor(1); Check("something in it", Save.money > cash, "$" + ((int)Save.money - cash));
                yield return Go(w, 34, 27, 0, 8); yield return Use(w.St["tug"], "Drive the tug"); Check("driving the tug", OnTug); yield return snap(n + "7-tug", 1);
                yield return TugAround(w, snap, n, Check);
                yield return Go(w, 42, 37.4f, 0, 6); UnderPanel(w); yield return snap(n + "9-elevator-buttons", 0.8f); Check("the panel is up", LiftPanel.IsOpen); Hud.CloseModal(); Save.underWays &= ~4;
                n = eyes ? "151" : "142";
                yield return Ride("elevator up", CabRide(w, 0, 0), 0, n + "0-cab-up", n + "1-shaft"); Check("up in the hotel", ShopIn == summit && Hall.In == summit); Check("your own clothes again", Save.top == top && !InVest); yield return snap(n + "2-hotel-lobby", 0.8f);
                Save.underWays &= ~4; SummitPanel(summit); yield return snap(n + "3-hotel-buttons", 0.7f); LiftPanel.HoldTwo(); yield return snap(n + "4-two-held", 0.5f); yield return Until(() => garageRide, 6); Check("two buttons held go down", garageRide);
                yield return Until(() => !garageRide, 90); Check("and end at Bag Works", ShopIn == under && under != null && under.UnderLevel == 1 && FoundWay(4)); w = under;
                if (!eyes)
                {
                    yield return Go(w, 70, 12, 180, 8); yield return snap(n + "5-belt-up", 0.6f);
                    yield return Ride("belt up", BeltUp(), 0, n + "6-tunnel-up"); Check("at baggage claim", Hall.In == airHall); yield return snap(n + "7-baggage-claim", 0.8f);
                    yield return Ride("belt down", BeltDown(airHall), 1, n + "8-tunnel-a", n + "9-tunnel-b"); yield return snap("1430-off-the-belt", 0.8f);
                    yield return Ride("stairs up", StairsUp(), 0, "1431-stairs-up"); Check("beside the stone", Hall.In == airHall && (Flat(You.transform.position) - Flat(airHall.Stone.Stand)).magnitude < 2); yield return snap("1432-back-in-the-hall", 0.4f);
                    yield return Play(6); Check("the floor closed again", !airHall.StoneOpen);
                    // The real thing: the stick, walking into the hole.
                    You.ResetAll(); StartCoroutine(StoneOpens(airHall)); yield return Until(() => airHall.StoneOpen, 8); yield return Go(airHall, 9, 64.9f, 180); yield return Play(3.2f); float u = Screen.height / 1080f; var thumb = new Vector2(260, 260) * u;
                    Hud.Stick.ShotThumb = thumb; yield return null; Hud.Stick.ShotThumb = thumb + Vector2.up * 85 * u; yield return Until(() => garageRide, 6); Hud.Stick.ShotThumb = null; Check("walking into the stairs takes you down", garageRide); yield return Until(() => !garageRide, 90); yield return null;
                    // Something else takes you away: nothing may stay behind.
                    LeaveTerminalFromBelow(); yield return Play(1); Check("nothing left after leaving another way", under == null && underWay == null && !Underground);
                }
            }
            if (OnlyShots == "under2" || OnlyShots == "eyesunder")
            {
                string n = eyes ? "151" : "145"; LeaveAirForShots();
                var stand = PocketPet.Town.CapyAt; You.Grid = null; You.Place(stand + new Vector3(16, 0, 6), 240); Look(240, 2); yield return Play(2); yield return snap(n + (eyes ? "5" : "0") + "-capybara", 1.5f);
                Check("shut at one in the afternoon", statue.Acts[0].Blocked(Save) != null, statue.Acts[0].Blocked(Save) ?? "open"); You.Place(statue.Stand + Vector3.right * 1.6f, 270); Look(270, 4); yield return Play(1); yield return snap(n + (eyes ? "6" : "1") + "-capybara-back", 1);
                Save.minute = 3 * 60 + 5; yield return Play(2.5f); Check("open at three in the morning", statue.Acts[0].Blocked(Save) == null && statueOpen >= 1, statueOpen.ToString("0.00")); Look(270, 4); yield return snap(n + (eyes ? "7" : "2") + "-three-am", 1);
                yield return Ride("capybara down", StatueDown(), 2, n + (eyes ? "8" : "3") + "-round-lift"); yield return snap(n + (eyes ? "9" : "4") + "-in-the-dark", 0.8f);
                var w = under; n = eyes ? "152" : "146";
                yield return Go(w, 40, 48.5f, 180, 2); yield return snap(n + "0-lost-machine-dark", 1);
                Check("the cart is dead", w.St["ride"].Acts[0].Blocked(Save) != null);
                yield return Go(w, 44, 49, 40, 4); yield return Use(w.St["breaker"], "Throw the main switch"); Look(180, 0); yield return snap(n + "1-waking", 2.6f); yield return Until(() => !waking, 20); Check("the machine is on", wakeNow >= 1 && Save.underPower);
                yield return Go(w, 40, 48.5f, 180, 2); yield return snap(n + "2-lost-machine-awake", 1);
                Note("-- cart ride"); StartCoroutine(CartRide(w)); yield return Play(2); float t0 = Time.time; int shot = 3; float len = w.Rails.Length; while (cartRiding && Time.time - t0 < 200) { if (shot < 9 && Time.time - t0 > (shot - 3) * 9) { yield return snap(n + shot + "-cart", 0.02f); shot++; } yield return null; }
                Check("the ride ends", !cartRiding && !garageRide, len.ToString("0") + " m in " + (Time.time - t0).ToString("0") + " s"); yield return snap(n + "9-off-the-cart", 0.6f); StartCoroutine(CartRide(w)); yield return Watched("the cart", 8, () => offer.Tap());
                int cash = (int)Save.money; int opened = 0; for (int i = 0; i < 8; i++) { yield return Use(w.St["lost" + i], "Open the suitcase"); yield return Play(0.8f); if (BagOpened(i)) opened++; if (i == 3) yield return snap((eyes ? "153" : "147") + "0-lost-suitcase", 0.3f); }
                Check("eight suitcases open", opened == 8, "$" + ((int)Save.money - cash)); n = eyes ? "153" : "147";
                yield return Ride("elevator to Bag Works", CabRide(w, 0, 1), 1, n + "1-cab"); yield return Ride("elevator back down", CabRide(under, 0, 2), 2); w = under; Check("the power stayed on", wakeNow >= 1);
                yield return Go(w, 58, 48, 20, 6); yield return snap(n + "2-stone-door", 0.8f);
                Save.minute = 13 * 60; yield return Ride("capybara up", StatueUp(), 0, n + "3-round-lift-up"); Check("out behind the statue", ShopIn == null && (Flat(You.transform.position) - Flat(statue.Stand)).magnitude < 3, You.transform.position.ToString("0.0")); yield return snap(n + "4-back-outside", 1);
                Check("open at any hour once found", statue.Acts[0].Blocked(Save) == null);
            }
            if (OnlyShots == "under3" || OnlyShots == "eyesunder2")
            {
                string n = eyes ? "162" : "152"; Save.underKey = true; Save.underWays = 15; Save.underPhotos = Save.underStory = 0; EnterSummit(); yield return Play(1); yield return Ride("elevator to level 2", CabRide(summit, 0, 2), 2); var w = under;
                yield return Go(w, 52, 50.4f, 60, 4); yield return snap(n + "0-photo-on-the-wall", 0.8f); yield return Use(w.St["photo"], "Take the photo"); Check("the photo is up close", PaperPanel.IsOpen && PhotosFound == 1); yield return snap(n + "1-photo", 0.7f); Hud.CloseModal();
                yield return Go(w, 3.5f, Workplace.LostVentZ + 1, 250, 8); yield return snap(n + "2-loose-vent", 0.8f); Check("level 3 is dark in the elevator until you've walked in", !BeenTo(3));
                yield return Ride("vent to the Back Rooms", Crawl(3), 3, n + "3-crawl-a", n + "4-crawl-b"); Check("you can be seen again", You.Look.gameObject.activeSelf); yield return snap(n + "5-out-of-the-vent", 0.8f);
                w = under; var h = w.Halls; h.SendAway(You.transform.position); yield return Go(w, 25.5f, 37.5f, 180, 4); yield return snap(n + "6-yellow-halls", 0.8f); yield return Go(w, 25.5f, 43, 180, 4); yield return snap(n + "7-from-the-elevator", 0.8f);
                // The way through, by the lizards: every step has to exist, and the walls have to have moved behind you.
                yield return Go(w, 1.5f, 25.5f, 90, 4); int moved = h.Changes, far = h.StepsOut(You.transform.position), shot = 0; float t = 0, stuck = 0; var last = You.transform.position;
                while (h.StepsOut(You.transform.position) > 0 && t < 200 && !lightsOut)
                {
                    if ((h.Someone.transform.position - You.transform.position).magnitude < 16) h.SendAway(You.transform.position);
                    var to = h.WayOut(You.transform.position); You.StepTo(to); float leg = 0; while ((Flat(You.transform.position) - Flat(to)).magnitude > 0.25f && leg < 6) { leg += Time.deltaTime; t += Time.deltaTime; yield return null; } if (leg >= 6) stuck++;
                    if (++shot == 4 || shot == 9 || shot == 14) { Look(Quaternion.LookRotation(Flat(to - last) + Vector3.forward * 0.01f).eulerAngles.y, 4); yield return snap(n + (shot == 4 ? "8" : shot == 9 ? "9" : "9b") + "-halls", 0.2f); } last = to;
                }
                Check("found the stairs by the scratches", h.StepsOut(You.transform.position) == 0 && stuck == 0, far + " squares away, " + t.ToString("0") + " s, " + (h.Changes - moved) + " walls moved"); Check("the halls moved", h.Changes > moved);
                n = eyes ? "163" : "153"; yield return Go(w, 40.5f, 3.2f, 180, 4); yield return snap(n + "0-stairs-down", 0.8f);
                // Somebody.
                yield return Go(w, 25.5f, 37.5f, 180, 4); var here = Flat(You.transform.position); float best = 0; Vector3 spot = here; for (int i = 0; i < 4; i++) for (int m = 3; m <= 9; m += 3) { var q = here + Quaternion.Euler(0, i * 90, 0) * Vector3.forward * m; if (m > best && w.Grid.Walkable(HouseGrid.ToCell(q)) && h.Clear(q, here)) { best = m; spot = q; } }
                float yaw = Quaternion.LookRotation(spot - here).eulerAngles.y; You.Place(here, yaw); Look(yaw, 2); bool wentDark = false, watch = true; IEnumerator WatchLights() { while (watch) { wentDark |= lightsOut; yield return null; } } StartCoroutine(WatchLights());   // it can happen while a picture is being taken
                h.PutSomeone(spot); h.Someone.transform.rotation = Quaternion.Euler(0, yaw + 180, 0); yield return snap(n + "1-somebody", 0.7f); Check("it's seen you", h.Hunting, best + " m away"); yield return snap(n + "2-somebody-closer", 1.2f);
                yield return Until(() => wentDark, 20); watch = false; Check("it gets to you and the lights go out", wentDark); yield return Until(() => !lightsOut, 6); Check("and you're back by the vent", !lightsOut && !h.Caught && (Flat(You.transform.position) - Flat(w.St["vent"].Stand)).magnitude < 3); yield return snap(n + "3-back-by-the-vent", 0.5f);
                yield return Go(w, 48.6f, 40.4f, 70, 4); yield return Use(w.St["photo"], "Take the photo"); Hud.CloseModal(); Check("photo 3", PhotosFound == 2);
                yield return Ride("flooded stairs down", FloodDown(), 4, n + "4-flooded-a", n + "5-flooded-b"); yield return snap(n + "6-landing", 0.8f); yield return Ride("flooded stairs up", FloodUp(), 3, n + "7-climbing"); yield return snap(n + "8-back-in-yellow", 0.6f);
                yield return Ride("vent back to the Lost Machine", Crawl(2), 2, n + "9-crawl-back"); yield return Ride("elevator to level 3", CabRide(under, 0, 3), 3); yield return snap((eyes ? "164" : "154") + "0-lift-on-3", 0.8f);
            }
            if (OnlyShots == "under4" || OnlyShots == "eyesunder2")
            {
                string n = eyes ? "165" : "155"; Save.underLevels |= 24; Save.underWays = 15; Save.underOffices = Save.underStory = 0; Save.underSafeDay = new[] { -99, -99 }; Save.underVoteDay = -1; if (under == null) { EnterSummit(); yield return Play(1); yield return Ride("elevator to level 4", CabRide(summit, 0, 4), 4); } else yield return Ride("elevator to level 4", CabRide(under, 0, 4), 4);
                var w = under; Foe[] guards() => foes.FindAll(f => f.Guard != null).ToArray(); Check("three guards", guards().Length == 3); yield return snap(n + "0-the-commission", 0.8f);
                yield return Go(w, 23.5f, 40, 0, 4); yield return Use(w.St["robes"], "Put on a robe"); Check("wearing the robe", InRobe && Save.top == RobeTop && You.Look.GetComponent<Robe>() != null); Look(200, 4); yield return snap(n + "1-in-the-robe", 0.8f); Look(20, 4); yield return snap(n + "2-robe-behind", 0.6f);
                yield return Go(w, 34, 27, 180, 6); yield return snap(n + "3-the-chamber", 1); councilAt = 0; yield return Play(1.5f); yield return snap(n + "4-meeting", 0.4f); yield return Go(w, 27.5f, 12.5f, 40, 4); yield return snap(n + "5-from-the-map", 0.8f);
                var g0 = guards()[0]; yield return Go(w, 34, 30.5f, 270, 4); g0.Body.transform.position = w.O + new Vector3(29, 0, 30.5f); g0.Body.transform.rotation = Quaternion.Euler(0, 90, 0); yield return Play(1.2f); yield return snap(n + "6-guard-and-robe", 0.2f); yield return Play(3); Check("a robe gets you past a guard", !g0.Guard.Chasing && !g0.Guard.Escorting);
                yield return Use(w.EmptyChair, "Take the empty chair"); yield return Until(() => !Photo.Busy, 20); yield return snap(n + "7-the-vote", 1); Check("the vote is up", Hud.Dial != null); Check("no more lamps lit than a phone draws", w.LampsOn > 0 && w.LampsOn <= 24, w.LampsOn + " lit"); Hud.CloseModal(); Voted(w, 1); Check("one vote a day", w.EmptyChair.Acts[0].Blocked(Save) != null); yield return Play(1);
                n = eyes ? "166" : "156"; string[] at = { "14.8,4.5,270", "17,12.6,0", "55,28,60", "55,19.5,90", "45.8,5.5,90" }, inside = { "9.6,6.6,230", "12.6,14.2,250", "60.3,25,35", "60.4,12.2,40", "50.4,2,50" }; int secret = 0;
                float[] F(string v) => Array.ConvertAll(v.Split(','), x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture));
                foreach (var hide in Hiding)
                {
                    var a = F(at[secret]); yield return Go(w, a[0], a[1], a[2], 4); if (secret == 4) Check("your door needed the other four", OfficesFound == 4); yield return snap(n + secret + "a-" + hide.id + "-hidden", 0.6f); yield return Use(w.St["hide-" + hide.id], hide.act); yield return Play(2.4f); var sec = w.Secrets.Find(x => x.Id == hide.id); Check(hide.id + " opened", !sec.Shut && (Save.underOffices >> secret & 1) != 0); yield return snap(n + secret + "b-" + hide.id + "-open", 0.4f);
                    var i = F(inside[secret]); var story = w.St["story-" + hide.id]; Check("you can walk into " + hide.id, w.Grid.FindPath(HouseGrid.ToCell(You.transform.position), HouseGrid.ToCell(story.Stand)) is var way && way != null && way.Count > 0 && way[way.Count - 1] == HouseGrid.ToCell(story.Stand)); yield return Go(w, i[0], i[1], i[2], 4); yield return snap(n + secret + "c-" + hide.id, 0.8f);
                    yield return Use(story, story.Acts.Find(a => a.Name != "Take the crown").Name); Check("page " + (secret + 1), PaperPanel.IsOpen && (Save.underStory >> secret & 1) != 0); yield return snap(n + secret + "d-page", 0.6f); Hud.CloseModal(); secret++;
                }
                n = eyes ? "167" : "157"; yield return Use(w.St["weather"], "Pull a weather lever"); yield return Until(() => !Photo.Busy, 20); yield return snap(n + "0-weather-dial", 1); Check("the levers are up", Hud.Dial != null); Hud.CloseModal(); SetSky(1); yield return Play(0.5f); Check("the storm is on", Weather.Force == 1); Save.underSkyDay = -1; yield return Play(0.3f); Check("and off again", Weather.Force < 0);
                for (int safe = 0; safe < 2; safe++)
                {
                    int cash = (int)Save.money; yield return Use(w.St["safe" + safe], "Crack the safe"); Check("the dial is up", SafePanel.IsOpen); yield return snap(n + (1 + safe * 2) + "-safe-dial", 0.6f); float t = 0; while (SafePanel.IsOpen && t < 60) { SafePanel.Feel(150 * Time.deltaTime); t += Time.deltaTime; yield return null; }
                    yield return Play(1.8f); Check("safe " + safe + " open by feel", (int)Save.money > cash, "$" + ((int)Save.money - cash) + " in " + t.ToString("0") + " s"); yield return snap(n + (2 + safe * 2) + "-safe-open", 0.4f);
                }
                yield return Use(w.St["calls"], "Plug in and listen"); yield return snap(n + "5-switchboard", 2); callOn++; yield return Use(w.St["photo"], "Take the photo"); Hud.CloseModal(); yield return Use(w.St["screens"], "Watch the cameras"); yield return snap(n + "6-guards-marked", 0.6f);
                // No robe: seen, chased, walked to the elevator.
                HangUpVest(); yield return null; Check("your own clothes again", !Dressed && You.Look.GetComponent<Robe>() == null); g0 = guards()[0]; seeGuards = 0; yield return Go(w, 34, 5.5f, 90, 4); g0.Body.transform.position = w.O + new Vector3(44, 0, 5.5f); g0.Body.transform.rotation = Quaternion.Euler(0, 270, 0); g0.Guard.Path = null;
                yield return Until(() => g0.Guard.Chasing, 8); Check("seen without a robe", g0.Guard.Chasing); yield return snap(n + "7-chased", 0.7f); yield return Until(() => g0.Guard.Escorting, 14); Check("caught", g0.Guard.Escorting); yield return snap(n + "8-walked-out", 1.5f);
                yield return Until(() => garageRide, 90); Check("walked to the elevator", garageRide); yield return Until(() => !garageRide && under != null && under.UnderLevel == 1, 90); Check("and up to Bag Works", under != null && under.UnderLevel == 1); Check("no guards left behind", guards().Length == 0);
                // Running away: they lose you, look round, and go back to their rounds.
                n = eyes ? "168" : "158"; yield return Ride("elevator to level 4 again", CabRide(under, 0, 4), 4); w = under; g0 = guards()[0]; yield return Go(w, 34, 5.5f, 90, 4); g0.Body.transform.position = w.O + new Vector3(43, 0, 5.5f); g0.Body.transform.rotation = Quaternion.Euler(0, 270, 0); g0.Guard.Path = null; yield return Until(() => g0.Guard.Chasing, 8);
                foreach (var f in guards()) if (f != g0) f.Body.transform.position = w.O + new Vector3(21.5f, 0, 29); You.Place(w.O + new Vector3(55, 0, 27), 0); yield return Until(() => !System.Array.Exists(guards(), f => f.Guard.Chasing), 40); Check("they lose sight of you", !System.Array.Exists(guards(), f => f.Guard.Chasing)); PutOnRobe(); yield return Until(() => !System.Array.Exists(guards(), f => f.Guard.Searching || f.Guard.Chasing || f.Guard.Escorting), 60); Check("and go back to their rounds", !System.Array.Exists(guards(), f => f.Guard.Searching || f.Guard.Chasing), string.Join(" ", System.Array.ConvertAll(guards(), f => (f.Guard.Chasing ? "chasing" : f.Guard.Searching ? "searching" : f.Guard.Escorting ? "escorting" : "round") + " " + (int)(f.Pos.x - w.O.x) + "," + (int)(f.Pos.z - w.O.z)))); HangUpVest();
                // A gun changes everything.
                if (Save.guns.Count == 0) { Save.guns.Add(0); Save.gun = 0; } Save.ammo[Arms.Guns[Save.gun].Ammo] = 200; Save.hp = 100; g0 = guards()[0]; yield return Go(w, 30, 30.5f, 90, 4); g0.Body.transform.position = w.O + new Vector3(41, 0, 30.5f); g0.Body.transform.rotation = Quaternion.Euler(0, 270, 0); gunOut = true; lastShotAt = Time.time; yield return Play(0.4f); Check("the Fire button shows down here", combatUi.gameObject.activeSelf); LoudShot(You.transform.position, true); firedAt = Time.time;
                yield return Play(1.5f); Check("the guard shoots back", !g0.Calm && g0.Held != null && g0.Held.activeSelf); yield return snap(n + "0-gunfight", 0.3f); Check("the meeting runs", councilGone); Check("all of them are people", w.Members.TrueForAll(m => m == null || m.Hand != m.Body)); yield return snap(n + "1-meeting-adjourned", 1); yield return Until(() => { Save.hp = 100; return w.Members.TrueForAll(m => m == null || !m.gameObject.activeSelf); }, 40); Check("everybody's out", w.Members.TrueForAll(m => m == null || !m.gameObject.activeSelf));
                HitFoe(g0, 500, g0.Pos + Vector3.up * 1.2f); yield return snap(n + "2-guard-down", 1.5f); Check("a guard goes down", g0.Down || g0.Last != Ending.None, g0.Last.ToString()); KnockedOut(); yield return Play(0.5f); Check("knocked out: by the elevator, not in town", ShopIn == w && Underground && (Flat(You.transform.position) - Flat(w.LiftStand)).magnitude < 3 && Save.wanted == 0); yield return snap(n + "3-woke-up", 0.6f);
                yield return Ride("elevator up", CabRide(w, 0, 0), 0); FillClueWall(); Save.underPhotos = 62; Save.underStory = 31; FillClueWall(); LeaveAirForShots(); yield return Play(0.5f);
                if (SecretRoom != null) { LeaveAirForShots(); ShopIn = SecretRoom; You.Grid = SecretRoom.Grid; Rig.Bounds = SecretRoom.AirBounds; yield return Go(SecretRoom, Workplace.HideTunnel + 3.4f, 7.2f, 270, 2); yield return snap(n + "4-clue-wall", 1); LeaveAirForShots(); }
            }
            if (OnlyShots == "under5" || OnlyShots == "eyesunder3")
            {
                string n = eyes ? "169" : "159"; Save.underLevels |= 24; Save.underWays = 15; Save.underIronKey = Save.ironDoorOpen = false; Save.blockOwned = Save.blockWrong = 0; Save.blockWashDay = Save.blockPermitDay = Save.blockSoldDay = Save.blockPapersDay = Save.blockStallDay = -1; Save.blockVaultDay = -99; Save.day = Mathf.Max(Save.day, 1); Save.underPhotos = 0;
                EnterSummit(); yield return Play(1); yield return Ride("elevator to level 4", CabRide(summit, 0, 4), 4); var w = under; PutOnRobe();
                yield return Go(w, 43.5f, 40.5f, 90, 4); yield return snap(n + "0-iron-door", 0.8f); Check("locked without the key", w.St["irondoor"].Acts[0].Blocked(Save) != null && !Reach(w, w.St["cart"].Stand)); Save.underIronKey = true;
                yield return Use(w.St["irondoor"], "Turn the iron key"); yield return Play(2.6f); Check("the door is open for good", Save.ironDoorOpen && Reach(w, w.St["cart"].Stand)); yield return snap(n + "1-iron-door-open", 0.3f); yield return Go(w, 49, 38.6f, 60, 6); yield return snap(n + "2-cart-room", 0.8f);
                yield return Ride("cart down", CartTo(5), 5, n + "3-cart-a", n + "4-cart-b"); w = under; yield return snap(n + "5-end-of-the-line", 0.8f); Check("no more lamps lit than a phone draws", w.LampsOn > 0 && w.LampsOn <= 24, w.LampsOn + " lit");
                yield return Go(w, 6, 34, 90, 3); yield return snap(n + "6-the-street", 1); yield return Go(w, 86, 34, 270, 3); yield return snap(n + "7-the-other-way", 1); yield return Go(w, 54.5f, 34, 0, 3); yield return snap(n + "8-the-lift", 0.8f);
                n = eyes ? "170" : "160"; int hs = 0; Save.money = 2000000; Save.dirty = 60000; float slowest = 0;
                float[] F(string v) => Array.ConvertAll(v.Split(','), x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture));
                foreach (var (id, inside, spots) in new[] { ("diner", "20.5,22.5,250", "dinercounter,jukebox"), ("movie", "38,46,20", "popcorn,film"), ("office", "70,22.5,200", "receptionist?permits,plans"), ("hotel", "17,46,340", "frontdesk,hotelbed,dnd"), ("bank", "74.5,46,0", "teller,deeds,bankvault") })
                {
                    var h = w.House(id); var f = h.F; var door = w.F(f, h.DoorX, 0, 4.5f) - w.O; float yaw = f.S < 0 ? 0 : 180; yield return Go(w, door.x, door.z, yaw, 3); float t0 = Time.time; yield return Until(() => h.Ready && h.Wired && h.Open >= 0.99f, 30); slowest = Mathf.Max(slowest, Time.time - t0);
                    Check(id + ": built and open as you walk up", h.Ready && h.Open >= 0.99f, (Time.time - t0).ToString("0.0") + " s after standing at the door"); yield return snap(n + hs + "a-" + id, 0.6f);
                    foreach (var spot in spots.Substring(spots.IndexOf('?') + 1).Split(',')) Check(id + ": you can walk in to " + spot, w.St.ContainsKey(spot) && w.St[spot].Acts.Count > 0 && Reach(w, w.St[spot].Stand));
                    var i = F(inside); yield return Go(w, i[0], i[1], i[2], 4); yield return snap(n + hs + "b-" + id + "-inside", 0.8f); hs++;
                }
                Check("no building takes longer than a walk to the door", slowest < 4, slowest.ToString("0.0") + " s");
                n = eyes ? "171" : "161";
                // The bank: cash in, vault, deeds.
                int cash = (int)Save.money; yield return Use(w.St["teller"], "Hand over some cash"); yield return Dialed(n + "0-window-three", "the bank dial is up"); PickOf("$10,000"); Check("washed", (int)Save.money - cash == 8500 && Save.dirty == 50000, "$" + ((int)Save.money - cash)); yield return Use(w.St["teller"], "Hand over some cash"); Check("ten thousand a day", Hud.Dial != null && !Hud.Dial.Find("$1,000").Enabled); Hud.CloseModal();
                yield return Use(w.St["bankvault"], "Crack the vault"); Check("the vault dial is up", SafePanel.IsOpen); float t = 0; while (SafePanel.IsOpen && t < 60) { SafePanel.Feel(150 * Time.deltaTime); t += Time.deltaTime; yield return null; } yield return Play(4.6f); Check("the vault can be walked into", Reach(w, w.St["bankcash"].Stand)); yield return Go(w, 74.5f, 54.5f, 0, 4); yield return snap(n + "1-vault", 0.6f); cash = (int)Save.money; yield return Use(w.St["bankcash"], "Fill a bag"); Check("first time in the vault", (int)Save.money - cash == 12000, "$" + ((int)Save.money - cash)); Check("once a week", w.St["bankcash"].Acts[0].Blocked(Save) != null);
                yield return Use(w.St["deeds"], "See what's for sale"); yield return Dialed(n + "2-deeds", "all five for sale"); cash = (int)Save.money; PickOf("Dot's Diner"); Check("the diner is yours", OwnsBlock(0) && (int)Save.money == cash - 60000 && w.House("diner").Yours.activeSelf && !w.House("diner").ForSale.activeSelf && w.YourStall.activeSelf);
                yield return Use(w.St["deed_hotel"], "Read the plate"); yield return Dialed(n + "3-hotel-plate", "the hotel's plate"); PickOf("The Hollow Hotel"); Check("two of them", BlocksOwned == 2); yield return Go(w, w.St["deed_hotel"].Stand.x - w.O.x, 38.6f, 0, 2); yield return snap(n + "4-yours", 0.6f); cash = (int)Save.money; BlockNewDay(); Check("they pay at night", (int)Save.money - cash == 3700);
                // Things to do.
                yield return Use(w.St["dinercounter"], "Burger, fries and a shake"); yield return Go(w, 14.5f, 21.5f, 180, 4); var meal = w.St["dinercounter"]; You.Enqueue(meal, meal.Acts[0]); yield return Until(() => You.Sitting, 8); Check("sat at the counter", You.Sitting); yield return snap(n + "5-at-the-counter", 0.4f); yield return Until(() => You.Current == null, 40);
                Save[Need.Energy] = 20; var bed = w.St["hotelbed"]; yield return Go(w, 10.5f, 61.5f, 270, 6); You.Enqueue(bed, bed.Acts[0]); yield return Play(3.5f); yield return snap(n + "6-hotel-bed", 0.3f); SetSpeed(3); yield return Until(() => You.Current == null, 60); SetSpeed(1); Check("slept down here", Save[Need.Energy] > 80, Save[Need.Energy].ToString("0")); You.ResetAll();
                var film = w.St["film"]; yield return Go(w, 41.5f, 56.5f, 20, 0); You.Enqueue(film, film.Acts[0]); yield return Until(() => You.Sitting, 8); yield return snap(n + "7-the-sky", 0.8f); You.ResetAll(); int made = (int)Save.money; Save.blockPermitDay = -1; yield return Use(w.St["permits"], "Stamp permits"); Check("permits pay", (int)Save.money > made);
                // The five mistakes.
                foreach (var wrong in new[] { "wrong_hotel", "wrong_movie", "wrong_office", "wrong_bank", "wrong_diner" }) { yield return Use(w.St[wrong], w.St[wrong].Acts[0].Name); yield return Play(0.3f); } Check("all five mistakes", Save.blockWrong == 31); yield return snap(n + "8-surveyor", 0.6f); Hud.CloseModal();
                yield return Go(w, 48.9f, 24.6f, 90, 4); yield return snap(n + "9-photo-5", 0.6f); yield return Use(w.St["photo"], "Take the photo"); Hud.CloseModal(); Check("photo 5", (Save.underPhotos & 32) != 0);
                // The market.
                n = eyes ? "172" : "162"; Save.dealOn = true; Save.dealSales = 3000; Save.heat = 60; for (int g = 0; g < Goods.Length; g++) Save.dealStock[g] = 40; yield return Go(w, 40, 27, 180, 4); yield return snap(n + "0-market", 1); yield return Go(w, 32, 12, 40, 4); yield return snap(n + "1-market-from-the-back", 0.8f);
                Check("the police never come", Save.wanted == 0); float heat = Save.heat, dirty = Save.dirty; yield return Use(w.St["fence"], "Sell from the stash"); yield return Dialed(n + "2-the-buyer", "the buyer's dial"); PickOf("40 Weed"); Check("sold for more, no heat", Save.dealStock[0] == 0 && Save.dirty > dirty && Save.heat <= heat, "$" + (Save.dirty - dirty)); yield return Use(w.St["bulk"], "Buy by the bale"); yield return Dialed(n + "3-by-the-bale", "bales"); PickOf("25 Weed"); Check("a bale", Save.dealStock[0] == 25);
                yield return Use(w.St["papers"], "See what can be printed"); yield return Dialed(n + "4-papers", "papers"); PickOf("Stamped passport"); Check("cooler", Save.heat < heat - 15, Save.heat.ToString("0")); yield return Use(w.St["arms"], "Look in the long crates"); yield return snap(n + "5-long-crates", 0.8f); Hud.CloseModal(); yield return Use(w.St["stall"], "Check on your stall"); yield return Dialed(n + "6-your-stall", "your stall"); PickOf("Open"); dirty = Save.dirty; int left = 0; foreach (int s in Save.dealStock) left += s; BlockStallTick(720); int now = 0; foreach (int s in Save.dealStock) now += s; Check("the stall sells by itself", now < left && Save.dirty > dirty, (left - now) + " bags, $" + (Save.dirty - dirty));
                yield return Use(w.St["noodles"], w.St["noodles"].Acts[0].Name); foreach (var talk in new[] { "talk0", "talk1", "talk2" }) { yield return Use(w.St[talk], "Say hello"); if (talk == "talk2") yield return snap(n + "7-neighbor", 0.5f); yield return Play(0.5f); } yield return Use(w.St["news"], "Read today's paper"); yield return snap(n + "8-paper", 0.6f); Hud.CloseModal();
                // Out again, and back by the elevator's new button.
                UnderPanel(w); yield return snap(n + "9-elevator-5", 0.8f); Check("the panel is up", LiftPanel.IsOpen && BeenTo(5)); Hud.CloseModal(); yield return Ride("cart up", CartTo(4), 4); PutOnRobe(); yield return Ride("elevator to level 5", CabRide(under, 0, 5), 5); w = under; Check("the plates remember", w.House("diner").Yours.activeSelf && w.YourStall.activeSelf); yield return Ride("elevator up", CabRide(w, 0, 0), 0);
            }
            if (OnlyShots == "under6" || OnlyShots == "eyesunder4")
            {
                int n0 = eyes ? 1810 : 1760; string N(int i, string name) => (n0 + i) + "-" + name;
                Save.underLevels |= 56; Save.underWays = 15; Save.underIronKey = Save.ironDoorOpen = true; Save.blockOwned = 0; Save.deepPass = Save.arkGate = Save.arkSuite = false; Save.arkStyle = Workplace.SuiteStyles[0].Key; Save.arkItems.Clear(); Save.arkView = Save.deepStops = Save.arkLocks = 0; Save.arkSingDay = -1; Save.underPhotos = 0; Save.gunRoom = false; Save.money = 3000000;
                // The old subway stairs, with and without a pass.
                EnterSummit(); yield return Play(1); yield return Ride("elevator to level 5", CabRide(summit, 0, 5), 5); var w = under;
                yield return Go(w, 6.5f, 34, 320, 4); yield return snap(N(0, "subway-stairs"), 0.8f); Check("no pass, no train", w.St["metro"].Acts[0].Blocked(Save) != null && Reach(w, w.St["metro"].Stand)); BuyDeepPass(); Check("the pass opens it", Save.deepPass && w.St["metro"].Acts[0].Blocked(Save) == null);
                yield return Ride("stairs to the Ark", MetroDown(), 6, N(1, "stairs-a"), N(2, "stairs-b")); w = under; yield return snap(N(3, "the-platform"), 0.8f); Check("no more lamps lit than a phone draws", w.LampsOn > 0 && w.LampsOn <= 24, w.LampsOn + " lit"); Check("the door is shut to strangers", !Reach(w, w.St["clock4"].Stand));
                yield return Go(w, 13, 15.4f, 270, 4); yield return snap(N(4, "photo-6"), 0.5f); yield return Use(w.St["photo"], "Take the photo"); Hud.CloseModal(); Check("photo 6", (Save.underPhotos & 64) != 0);
                yield return Go(w, 40, 11.5f, 60, 3); yield return snap(N(5, "blast-door"), 0.8f); yield return Use(w.St["gate"], "Hold your pass to the reader"); yield return Play(2); yield return snap(N(6, "opening"), 0.05f); yield return Until(() => gateAt >= 1, 10); yield return Play(0.3f); Check("the blast door opens", gateAt >= 1 && Reach(w, w.St["clock4"].Stand)); yield return Go(w, 54, 13, 0, 3); yield return snap(N(7, "through-the-door"), 0.6f);
                yield return Go(w, 54, 28, 0, 2); yield return snap(N(8, "garden"), 1); yield return Go(w, 74, 48, 230, 2); yield return snap(N(9, "garden-back"), 0.8f); foreach (var id in new[] { "clock4", "fountain", "arkpond" }) Check("can walk to " + id, Reach(w, w.St[id].Stand)); yield return Use(w.St["clock4"], "Check the time"); yield return Use(w.St["arkpond"], "Feed the capybaras"); yield return snap(N(10, "capybaras"), 0.4f);
                // The four wings.
                int at = 11; float slowest = 0;
                foreach (var (id, x, z, yaw, spots) in new[] { ("farm", 85f, 39.5f, 90f, "produce"), ("stage", 67.5f, 57f, 0f, "show,sing"), ("pool", 30f, 57f, 45f, "swim,lounger,arktub"), ("suite", 19.5f, 32f, 300f, "arkdesk,arkbed,arkbath,arkshower,arkkitchen,arksofa,arkwardrobe,arkwindow,arksafe") })
                {
                    var h = w.House(id); var way = h.Door - w.O; var back = id == "farm" ? Vector3.left : id == "suite" ? Vector3.right : Vector3.back; way += back * (id == "suite" ? 1.9f : 3.2f); yield return Go(w, way.x, way.z, id == "farm" ? 90 : id == "suite" ? 270 : 0, 3); float t0 = Time.time; yield return Until(() => h.Ready && h.Wired && h.Open >= 0.99f, 40); slowest = Mathf.Max(slowest, Time.time - t0);
                    Check(id + ": built and open as you walk up", h.Ready && h.Open >= 0.99f, (Time.time - t0).ToString("0.0") + " s after standing at the door"); yield return snap(N(at++, id + "-door"), 0.4f);
                    foreach (var spot in spots.Split(',')) Check(id + ": you can walk in to " + spot, w.St.ContainsKey(spot) && w.St[spot].Acts.Count > 0 && Reach(w, w.St[spot].Stand));
                    yield return Go(w, x, z, yaw, 4); yield return snap(N(at++, id + "-inside"), 0.8f); Check(id + ": lamps", w.LampsOn <= 24, w.LampsOn + " lit");
                }
                Check("no wing takes longer than a walk to the door", slowest < 4, slowest.ToString("0.0") + " s");
                // Something to do in each.
                yield return Go(w, 85, 39.5f, 90); yield return Until(() => w.House("farm").Open >= 0.99f || w.House("farm").Ready, 10); yield return Use(w.St["produce"], "Pick strawberries"); yield return Go(w, 67.5f, 58, 0, 4); var show = w.St["show"]; You.Enqueue(show, show.Acts[0]); yield return Until(() => You.Sitting, 12); Check("sat down for the show", You.Sitting); yield return snap(N(19, "the-show"), 0.05f); You.ResetAll();
                yield return Go(w, 67.5f, 66, 0, 4); int cash = (int)Save.money; yield return Use(w.St["sing"], "Sing for them"); Check("they tip", (int)Save.money == cash + 1800, "$" + ((int)Save.money - cash));
                yield return Go(w, 31, 62, 45, 4); yield return Use(w.St["swim"], "Swim a few laps"); yield return Play(6); yield return snap(N(20, "swimming"), 0.05f); yield return Until(() => !garageRide, 240); Check("out of the pool on your feet", !garageRide && w.Grid.Walkable(HouseGrid.ToCell(You.transform.position))); 
                // In the robe and in armor, out halfway, from the button, a tap and the stick; and from the far side of the wall.
                PutOnRobe(); Save.armorKind = 1; Save.armor = 30; yield return Go(w, 31, 62, 45, 4); var laps = w.St["swim"]; You.Enqueue(laps, laps.Acts[0]); StartCoroutine(Watched("the swim, by the button", 9, () => offer.Tap())); yield return Until(() => garageRide, 20); yield return Play(6); Check("nobody swims in a robe", !InRobe && You.Look.GetComponent<Robe>() == null && vestLook == null); yield return snap(N(43, "swimming-in-your-own-clothes"), 0.02f); yield return Until(() => !garageRide, 60); yield return Play(1); Check("the robe's back on", InRobe && You.Look.GetComponent<Robe>() != null); yield return snap(N(44, "out-at-the-side"), 0.4f);
                yield return Go(w, 31, 62, 45, 4); You.Enqueue(laps, laps.Acts[0]); yield return Watched("the swim, by a tap", 16, () => Tap(Center2())); HangUpVest(); Save.armorKind = 0; Save.armor = 0;
                yield return Go(w, 30, 52.5f, 0, 0); yield return Play(1); var overWall = laps.GetComponentInChildren<Collider>().bounds.center; Check("the pool can't be tapped through the wall", BehindWall(laps, overWall)); yield return Go(w, 38.5f, 53, 0, 0); yield return Until(() => w.House("pool").Open >= 1, 10); StartCoroutine(ArkSwim(w)); yield return Watched("the swim, from outside the baths", 14, () => letGo = true);
                yield return Go(w, 30, 52.5f, 0, 0); WalkOff(w.House("pool"), true); You.Enqueue(laps, laps.Acts[0]); yield return Play(4); Check("no way in, no swim", !garageRide && You.Current == null && !w.House("pool").Area.Contains(new Vector2(You.transform.position.x - w.O.x, You.transform.position.z - w.O.z)), (You.transform.position - w.O).ToString("0.0")); WalkOff(w.House("pool"), false); yield return Go(w, 31, 62, 45, 4);
                void WalkOff(Workplace.BlockHouse h, bool shut) { var d = h.Door - w.O; for (float x = d.x - 4; x <= d.x + 4; x++) { var c = HouseGrid.ToCell(w.O + new Vector3(x, 0, 54.5f)); if (shut) { if (w.Grid.Walkable(c)) { w.Grid.Block(c); closedOff.Add(c); } } } if (!shut) { foreach (var c in closedOff) w.Grid.Block(c, false); closedOff.Clear(); } }
                var tub = w.St["arktub"]; You.Enqueue(tub, tub.Acts[0]); yield return Play(4); yield return snap(N(21, "hot-tub"), 0.3f); You.ResetAll();
                // The suite.
                Check("it isn't yours yet", w.St["arkbed"].Acts[0].Blocked(Save) != null && w.St["lockdown"].Acts[0].Blocked(Save) != null); yield return Go(w, 19.5f, 33, 0, 4); yield return Use(w.St["arkdesk"], "Buy this suite"); yield return Dialed(N(22, "suite-4"), "the suite's for sale"); cash = (int)Save.money; PickOf("Suite 4"); yield return Until(() => !suiteBusy, 30); yield return Play(0.5f); Check("the suite is yours", Save.arkSuite && cash - (int)Save.money == SuitePrice && w.St["arkbed"].Acts[0].Blocked(Save) == null, "$" + (cash - (int)Save.money));
                yield return Use(w.St["arkdesk"], "Redecorate"); yield return Dialed(N(23, "styles"), "the styles"); var style = Workplace.SuiteStyles[Workplace.SuiteStyles.Length - 1]; float hitch = 0; PickOf(style.Name); yield return null; while (suiteBusy) { hitch = Mathf.Max(hitch, Time.unscaledDeltaTime); yield return null; } Check("redone in " + style.Name, Save.arkStyle == style.Key, "longest frame " + (hitch * 1000).ToString("0") + " ms"); yield return Go(w, 19.5f, 32, 300, 4); yield return snap(N(24, "redone"), 0.8f);
                yield return Use(w.St["arkdesk"], "Add something"); yield return Dialed(N(25, "extras"), "the extras"); foreach (var e in Workplace.SuiteExtras) { if (Hud.Dial == null) SuiteExtraDial(); yield return null; PickOf(e.name); yield return Until(() => !suiteBusy, 30); yield return Play(0.2f); } Check("all six are in", Save.arkItems.Count == 6);
                yield return Go(w, 19.5f, 32, 300, 4); foreach (var spot in new[] { "arkpiano", "arkarcade", "arkguns", "arkbar", "arktank", "arkfire", "arkbed", "arkkitchen", "arkdesk" }) Check("furnished: can walk to " + spot, w.St.ContainsKey(spot) && w.St[spot].Acts.Count > 0 && Reach(w, w.St[spot].Stand)); yield return snap(N(26, "furnished"), 0.8f);
                yield return Go(w, 15.5f, 40, 0, 2); yield return Use(w.St["arkwindow"], "Change the view"); yield return Dialed(N(27, "views"), "the views"); PickOf(Workplace.ArkViews[2].name); yield return Go(w, 15.5f, 40, 0, 2); yield return snap(N(28, "bottom-of-the-sea"), 0.8f); Save[Need.Energy] = 20; yield return Go(w, 7, 33, 270, 6); var bed = w.St["arkbed"]; You.Enqueue(bed, bed.Acts[0]); yield return Play(4); yield return snap(N(29, "asleep"), 0.3f); SetSpeed(3); yield return Until(() => You.Current == null, 60); SetSpeed(1); You.ResetAll(); Check("slept in it", Save[Need.Energy] > 80, Save[Need.Energy].ToString("0"));
                // Lockdown, with the police after you.
                yield return Go(w, 56, 29, 180, 3); Save.wanted = 3; Save.heat = 40; yield return Use(w.St["lockdown"], "Pull the lockdown lever"); yield return Play(3.2f); yield return snap(N(30, "lockdown"), 0.05f); yield return Until(() => gateAt <= 0, 12); Check("the door comes down", gateAt <= 0 && !Reach(w, w.St["train"].Stand)); Check("the train waits", w.St["train"].Acts[0].Blocked(Save) != null); yield return snap(N(31, "locked-down"), 0.4f); yield return Until(() => !lockedDown, 40); Check("nobody's looking for you", Save.wanted == 0 && Save.heat < 40, Save.wanted + " stars, heat " + Save.heat.ToString("0")); yield return Until(() => gateAt >= 1, 12); Check("and it opens again", gateAt >= 1 && Reach(w, w.St["train"].Stand));
                // The train to each stop, and out of each door.
                yield return Go(w, 46.5f, 11, 180, 3); yield return Play(1.5f); yield return snap(N(32, "train-waiting"), 0.5f); yield return Use(w.St["train"], "Ride the Deep Line"); yield return Dialed(N(33, "where-to"), "where to"); Check("no hideout, no stop", Hud.Dial != null && !Hud.Dial.Find("Your vault").Enabled); Hud.CloseModal(); at = 34;
                foreach (var key in new[] { "pine", "bay" })
                {
                    Save.wanted = key == "bay" ? 2 : 0; yield return Ride("train to " + key, DeepRide(key), -1, key == "pine" ? new[] { N(at++, "train-a"), N(at++, "train-b"), N(at++, "train-c") } : new string[0]); Check(key + ": at the station", ShopIn == farStop && farKey == key && under == null && FoundStop(key) && !Underground); yield return snap(N(at++, key + "-station"), 0.8f); Check(key + ": lamps", farStop.LampsOn <= 32);
                    yield return Use(farStop.St["way"], "Go outside"); yield return Play(1.2f); var spot = Array.Find(DeepSpots, q => q.key == key); Check(key + ": out on the map", ShopIn == null && new Vector2(You.transform.position.x - spot.x, You.transform.position.z - spot.z).magnitude < 6, You.transform.position.ToString("0.0")); yield return snap(N(at++, key + "-outside"), 1.5f);
                    var d = deepDoors.Find(q => q.Key == key); Check(key + ": the door is up", d != null); if (d == null) continue; Look(spot.yaw, 6); yield return snap(N(at++, key + "-door"), 0.8f); var off = Quaternion.Euler(0, spot.yaw, 0) * new Vector3(key == "pine" ? 0.6f : 4, 0, -9); float turn = key == "pine" ? 0 : -22; You.Place(new Vector3(spot.x + off.x, 0, spot.z + off.z), spot.yaw + turn); Look(spot.yaw + turn, 0); yield return Play(1.5f); yield return snap(N(at++, key + "-door-far"), 0.5f); yield return Until(() => DeepReady(key), 20); Check(key + ": the station's ready while you walk up", DeepReady(key));
                    yield return Use(d.Door, "Go down to the train"); yield return Until(() => !garageRide && ShopIn == farStop, 20); Check(key + ": back at the station", ShopIn == farStop && farStop != null); yield return Ride("train from " + key, DeepRide("ark"), 6); w = under; Check(key + ": the Ark remembers", Workplace.ArkMine && gateAt >= 0); Save.wanted = 0;
                }
                // Your own stop.
                Save.gunRoom = true; ApplyGunRoom(); yield return Ride("train to your vault", DeepRide("vault"), -1); yield return snap(N(46, "vault-station"), 0.8f); yield return Use(farStop.St["way"], "Go into your vault"); yield return Play(1.2f); Check("in your vault", ShopIn == Vault && vaultDeep != null, You.transform.position.ToString("0.0")); if (vaultDeep != null) { yield return Go(Vault, 9, 5.5f, 180, 4); yield return snap(N(47, "vault-door"), 0.8f); yield return Use(vaultDeep, "Spin the wheel"); yield return Until(() => !garageRide && ShopIn == farStop, 20); Check("back at your stop", ShopIn == farStop); }
                yield return Ride("train home", DeepRide("ark"), 6); w = under; yield return Ride("stairs to Lost Avenue", MetroUp(), 5); UnderPanel(under); yield return snap(N(48, "elevator-6"), 0.8f); Check("the panel is up", LiftPanel.IsOpen && BeenTo(6)); Hud.CloseModal();
                yield return Ride("stairs down again", MetroDown(), 6); yield return Ride("stairs up again", MetroUp(), 5); yield return Ride("elevator up", CabRide(under, 0, 0), 0); Check("the small station is gone too", farStop == null || farStop.UnderLevel == 0); LeaveAirForShots(); yield return Play(0.5f);
            }
            if (OnlyShots == "under7" || OnlyShots == "eyesunder5")
            {
                int n0 = eyes ? 1920 : 1860; string N(int i, string name) => (n0 + i) + "-" + name; float Tick() => Mathf.Min(Time.deltaTime, 0.12f); Vector2 hand = Vector2.zero;
                Save.underLevels = 126; Save.underWays = 15; Save.deepPass = Save.arkGate = Save.arkSuite = true; Save.zeroTold = false; Save.jetBackDay = Save.nightRunDay = -1; Save.jetFlights = Save.nightRuns = Save.nightLoads = Save.zeroChair = Save.zeroTalks = 0; Save.deepStops = 0; Save.underPhotos = 0; Save.dealOn = Save.stash = true; Save.dealSales = 3000; Save.money = 6000000; Save.minute = 14 * 60;
                IEnumerator Watch(string name, float most, params (float at, string shot)[] shots) { float t0 = Time.time; int next = 0; yield return null; Check(name + " started", garageRide); while (garageRide && Time.time - t0 < most) { if (next < shots.Length && Time.time - t0 > shots[next].at) { yield return snap(shots[next].shot, 0); next++; } yield return null; } Check(name + " finished", !garageRide, (Time.time - t0).ToString("0.0") + " s"); }
                void InHangar(string name) => Check(name + ": in Hangar Zero, on your feet", ShopIn == under && under != null && under.UnderLevel == 7 && Underground && !You.Sitting && You.gameObject.activeSelf && Mathf.Abs(ParkingGarage.FootY) < 0.05f && under.Grid.Walkable(HouseGrid.ToCell(You.transform.position)), "at " + (ShopIn != null ? (You.transform.position - ShopIn.O).ToString("0.0") : You.transform.position.ToString("0.0")) + ", longest piece " + (under != null ? under.LongestPiece.ToString("0") + " ms at " + under.LongestAt : "?"));
                void NoneBorrowed(string name) { int empty = 0; string which = ""; foreach (var f in ShopIn.GetComponentsInChildren<MeshFilter>(true)) if (f.GetComponent<MeshRenderer>() != null && (f.sharedMesh == null || f.sharedMesh.vertexCount == 0 || ShapeShelf.Shelved(f.sharedMesh))) { if (empty++ < 6) which += f.name + " on " + f.transform.parent?.name + ", "; } Check(name + ": nothing borrows a shape from the town", empty == 0, empty + " " + which); }

                // The captain in the Ark, and the last stop.
                EnterSummit(); yield return Play(1); yield return Ride("elevator to level 6", CabRide(summit, 0, 6), 6); var w = under;
                yield return Use(w.St["train"], "Ride the Deep Line"); yield return Until(() => Hud.Dial != null, 5); yield return Dialed(N(0, "one-light-with-no-name"), "the dial's up"); Check("nobody's told you about Zero", Hud.Dial != null && Hud.Dial.Find("Zero") == null); Hud.CloseModal();
                yield return Use(w.St["captain6"], "Talk to the captain"); yield return snap(N(1, "the-captain"), 0.8f); Check("the captain tells you", Save.zeroTold); yield return Play(1);
                yield return Use(w.St["train"], "Ride the Deep Line"); yield return Until(() => Hud.Dial != null, 5); yield return Dialed(N(2, "zero-on-the-dial"), "the dial's up again"); PickOf("Zero"); yield return Watch("train to Zero", 150); Check("at Zero, still under the town", ShopIn == farStop && farKey == "zero" && Underground); yield return snap(N(3, "zero-station"), 0.8f); var wayIn = farStop.St["way"]; var back = wayIn.Stand - farStop.O - Quaternion.Euler(0, wayIn.Face, 0) * Vector3.forward * 1.6f; yield return Go(farStop, back.x, back.z, wayIn.Face, 2); yield return snap(N(4, "zero-station-door"), 0.8f);
                yield return Use(farStop.St["way"], "Go through the steel door"); yield return Until(() => !garageRide && ShopIn == under && under != null, 60); InHangar("through the steel door"); Check("Hangar Zero found", BeenTo(7)); NoneBorrowed("the hangar"); w = under; yield return snap(N(5, "first-look"), 1);

                // Round the floor.
                foreach (var (at, x, z, yaw, pitch, name) in new[] { (6, 48f, 26f, 320f, 0f, "the-nightjar"), (7, 26f, 24f, 30f, 0f, "the-nightjar-behind"), (8, 78f, 22f, 0f, 0f, "the-saucer"), (9, 60f, 20f, 300f, 0f, "loading"), (10, 40f, 66f, 90f, 4f, "ready-room"), (11, 57f, 66f, 60f, 4f, "control-room"), (12, 8.4f, 42f, 0f, 2f, "the-round-room") }) { yield return Go(w, x, z, yaw, pitch); yield return snap(N(at, name), 0.7f); Check(name + ": lamps", w.LampsOn <= 24, w.LampsOn + " lit"); }
                foreach (var kv in w.St) Check("can walk to " + kv.Key, kv.Value.Acts.Count == 0 || Reach(w, kv.Value.Stand));
                foreach (var id in new[] { "captain", "engineer1", "engineer2", "loader", "control" }) Check(id + " is at work", w.People.TryGetValue(id, out var who) && who != null && who.gameObject.activeInHierarchy);
                yield return Go(w, 52, 66.5f, 270, 2); yield return Use(w.St["photo"], "Take the photo"); yield return snap(N(13, "photo-7"), 0.6f); Check("photo 7", (Save.underPhotos & 128) != 0); Hud.CloseModal();
                foreach (var (id, act) in new[] { ("toaster", "Make toast"), ("flightboard", "Read the board"), ("tower0", "Listen to the tower"), ("bench0", "Look at what fell off it"), ("starmap", "Look at the map") }) yield return Use(w.St[id], act);
                yield return snap(N(14, "star-map"), 0.6f);

                // In the chair.
                var chair = w.St["saucer"]; You.Enqueue(chair, chair.Acts[0]); yield return Until(() => garageRide, 20); yield return Watch("the saucer", 60, (3, N(15, "it-notices")), (8, N(16, "no-walls")), (16, N(17, "somebody-in-it"))); InHangar("out of the chair"); You.Enqueue(chair, chair.Acts[0]); yield return Watched("the chair", 7, () => offer.Tap()); yield return snap(N(18, "after"), 0.8f);
                yield return Use(w.St["metro"], "Go through to the Deep Line"); yield return Until(() => !garageRide && ShopIn == farStop, 30); Check("back on Zero's platform", ShopIn == farStop && farStop != null); yield return Use(farStop.St["way"], "Go through the steel door"); yield return Until(() => !garageRide && ShopIn == under, 60); InHangar("and in again"); w = under;

                // Out after dark.
                var jet = w.St["nightjar"]; Check("not by day", jet.Acts[0].Blocked(Save) != null); Save.minute = 22 * 60; Check("but by night", jet.Acts[0].Blocked(Save) == null, jet.Acts[0].Blocked(Save)); int good = HalconesGood(), stock = good >= 0 ? Save.dealStock[good] : 0, had = (int)Save.money + (int)Save.dirty; Check("something to deal in", good >= 0);
                yield return Use(jet, "Fly the Nightjar"); yield return Dialed(N(19, "where-to-tonight"), "where to"); long town = ShapeShelf.Held; PickOf(eyes ? "The Commission's crates" : "Night cargo");
                yield return Watch("the jet lift up", 150, (2, N(20, "on-the-plate")), (7, N(21, "going-up")), (11, N(22, "the-shaft")), (16, N(23, "the-shaft-higher")), (19.5f, N(24, "the-lawn-opens")), (22, N(25, "up-in-the-grass")), (25, N(26, "on-the-grass")), (28, N(27, "taxi")));
                Check("in the jet, on the runway", InPlane && PlaneDark && flyer != null && flyer.OnGround && Mathf.Abs(flyer.Pos.x - PocketPet.Town.SideW) < 2, flyer != null ? flyer.Pos + " heading " + flyer.Yaw.ToString("0") : "no jet"); Check("the town's back, the hangar's gone", !Underground && under == null && underWay == null); Check("the runway's kept clear", AirTraffic.Hold); Check("it's a night run", flyJob != null && flyJob.Kind == 5 && flyJob.Stops.Count == 3); if (!eyes) Check("paid up front", had - (int)Save.money - (int)Save.dirty == NightCost(good), "$" + (had - (int)Save.money - (int)Save.dirty)); yield return snap(N(28, "ready-to-go"), 1.5f); Check("the grass is shut again", !PocketPet.Town.HatchPlate.gameObject.activeSelf);
                if (InPlane)
                {
                    flyStick = () => hand; float best = 0;
                    void Hold(float yaw, float high) { float turn = Mathf.DeltaAngle(flyer.Yaw, yaw); hand.x = Mathf.Clamp(turn / 25, -1, 1); hand.y = Mathf.Clamp((high - flyer.Pos.y) / 25, -0.8f, 0.55f); }
                    void Put(Vector3 at, float yaw, float v) { flyer.Pos = at; flyer.Yaw = yaw; flyer.V = v; flyer.Lever = flyer.Power = 0.7f; flyer.Gamma = flyer.Pitch = flyer.Bank = 0; flyer.OnGround = false; flyer.FlapSetting = 0; flyAloft = 30; flyCamYaw = yaw; flyWorst = 0; flyBounces = 0; flyAir.Follow(at, flyer.Velocity); }
                    IEnumerator Ready() { float until = Time.realtimeSinceStartup + 60; var stay = flyer.Pos; while (InPlane && (!flyAir.Ready || until - Time.realtimeSinceStartup > 58) && Time.realtimeSinceStartup < until) { flyer.Pos = stay; yield return null; } }
                    float z0 = flyer.Pos.z, c = 0; flyer.Lever = 1; while (InPlane && !flyCrashed && c < 60 && (flyer.OnGround || flyer.Pos.y < 30)) { c += Tick(); hand.x = 0; hand.y = flyer.V > flyer.LiftSpeed * 1.03f ? 0.8f : 0; if (!flyer.OnGround && best == 0) { best = flyer.Pos.z - z0; Note("off the ground after " + best.ToString("0") + " m of " + (PocketPet.Town.SideN - z0).ToString("0")); } yield return null; }
                    Check("she takes off", InPlane && !flyCrashed && !flyer.OnGround, flyer != null ? "crashed " + flyCrashed + " " + flyWhy + " at " + flyer.Pos : "no jet"); Check("with runway to spare", best > 0 && best < PocketPet.Town.SideN - z0 - 20); yield return snap(N(29, "away"), 0); if (InPlane && !flyCrashed) { FlyView1(true); yield return snap(N(30, "cockpit"), 0.4f); FlyView1(eyes); }
                    // The three balloons.
                    for (int i = 0; flyJob != null && i < flyJob.Stops.Count && InPlane && !flyCrashed; i++)
                    {
                        var s = flyJob.Stops[i]; float yaw = 0, clear = -999; for (int e = 0; e < 16; e++) { var way = Quaternion.Euler(0, e * 22.5f, 0) * Vector3.forward; float room = 999; for (float f = -420; f < 480; f += 20) { var q = s.At + way * f; q.y = 900; room = Mathf.Min(room, s.At.y - FlyFloor(q)); } if (room > clear + 1) { clear = room; yaw = e * 22.5f; } } Note(s.Name + ": in at " + yaw + " deg, " + clear.ToString("0") + " m to spare"); var d = Quaternion.Euler(0, yaw, 0) * Vector3.forward; Put(s.At - d * 420, yaw, 70); yield return Ready(); float k = 0; bool pic = false, pic2 = false; float miss = 999;
                        while (InPlane && !flyCrashed && k < 12 && !(s.Done && k > 9)) { k += Tick(); var to = s.At - flyer.Pos; float away = Vector3.Dot(to, d); miss = Mathf.Min(miss, to.magnitude); Hold(away > 15 ? Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg : yaw, s.At.y + (s.Done ? 160 : 2)); if (!pic && away < 150) { pic = true; yield return snap(N(31 + i * 2, "balloon-" + (i + 1)), 0); } if (!pic2 && s.Done) { pic2 = true; float h = 0; while (h < 0.7f) { h += Tick(); Hold(yaw, s.At.y + 160); yield return null; } yield return snap(N(32 + i * 2, "hooked-" + (i + 1)), 0); } yield return null; }
                        Check(s.Name + ": caught", s.Done, "at " + s.At + ", closest " + miss.ToString("0") + " m, ground " + FlyFloor(s.At + Vector3.up * 500).ToString("0") + ", crashed " + flyCrashed + " " + flyWhy);
                    }
                    Check("three loads aboard", Save.nightLoads == 3, Save.nightLoads + "");
                    // Too high: the radar.
                    if (InPlane && !flyCrashed) { Put(new Vector3(500, 520, 500), 270, 70); yield return Ready(); float k = 0; while (k < 3 && InPlane) { k += Tick(); Hold(270, 520); yield return null; } Check("radar sees you up high", flyRadar > 0.1f, flyRadar.ToString("0.00")); yield return snap(N(37, "too-high"), 0); flyRadar = 0; Save.wanted = 0; }
                    // Home, by the lights.
                    if (InPlane && !flyCrashed)
                    {
                        var s = Strips()[Strips().Count - 1]; int end = s.Easy; var d = s.Way(end); var aim = s.Aim(end); var over = new Vector3(d.z, 0, -d.x); float glide = Mathf.Tan(s.Glide[end] * Mathf.Deg2Rad), nose = -0.42f * s.Glide[end] / Gentle, from = 800, vs, k = 0; bool near = false, down = false; Note("landing on " + s.Name + " " + end + " at " + s.Glide[end].ToString("0.0") + " deg, mark " + s.Mark[end].ToString("0") + " m in"); Put(aim - d * from + Vector3.up * from * glide, s.Yaw(end), 48); flyer.FlapSetting = 3; yield return Ready();
                        while (InPlane && !flyCrashed && !garageRide && k < 90)
                        {
                            k += Tick(); var r = aim - flyer.Pos; float away = r.x * d.x + r.z * d.z, side = -(r.x * over.x + r.z * over.z), off = s.A.y + Mathf.Max(0, away) * glide - flyer.Pos.y; vs = flyer.StallSpeed; hand.x = Mathf.Clamp(Mathf.DeltaAngle(flyer.Yaw, s.Yaw(end) + Mathf.Clamp(-side * 1.5f - Vector3.Dot(flyer.Drift, over) * 1.6f, -16, 16)) / 25, -1, 1);
                            if (flyer.OnGround) { flyer.Lever = 0; hand.y = 0; } else if (flyer.Pos.y - s.A.y < 6 && away < 80) { flyer.Lever = 0; hand.y = 0.7f; } else { flyer.Lever = Mathf.Clamp(0.34f + (vs * 1.32f - flyer.V) * 0.06f + off * 0.02f, 0, 1); hand.y = Mathf.Clamp(nose + off * 0.05f, -0.95f, 0.4f); }
                            if (!near && away < 220) { near = true; yield return snap(N(38, "coming-home"), 0); }
                            if (!down && flyer != null && flyer.OnGround) { down = true; Note("down at " + flyer.Pos + ", " + (flyer.V * FlightModel.ToKnots).ToString("0") + " knots, sinking " + flyer.TouchSink.ToString("0.0")); }
                            yield return null;
                        }
                        Check("she stops on the runway and the crew has her", garageRide && !flyCrashed, (flyer != null ? "at " + flyer.Pos + ", " + flyer.V.ToString("0.0") + " m/s, " : "") + "crashed " + flyCrashed + " " + flyWhy + ", " + k.ToString("0") + " s");
                    }
                    hand = Vector2.zero; flyStick = null;
                    if (garageRide)
                    {
                        float t0 = Time.time; bool open = false; while (garageRide && !open && Time.time - t0 < 60) { open = PocketPet.Town.HatchPlate.gameObject.activeSelf && (fieldPlane == null || Flat(fieldPlane.position - HatchAt).magnitude < 26); yield return null; }
                        yield return snap(N(39, "back-to-the-hatch"), 0); yield return Watch("the jet lift down", 150, (5, N(40, "back-on-the-plate")), (9, N(41, "going-down")), (13, N(42, "down-the-shaft")), (20, N(43, "into-the-hangar")));
                        InHangar("home"); w = under; Check("she's back in her place", w != null && w.HangarJet != null && !JetAway && !InPlane && flyer == null); Check("the runway's open again", !AirTraffic.Hold); yield return Play(8); if (!eyes) Check("the loads are in the stash", Save.dealStock[good] == stock + NightBags * 3, (Save.dealStock[good] - stock) + " more"); Check("one run a night", Save.nightRunDay == NightOf); yield return snap(N(44, "back-in-the-hangar"), 0.8f);
                    }
                }
                if (under == null) { Note("never got back down by jet"); if (InPlane) LeavePlane(); garageRide = false; LeaveAirForShots(); EnterSummit(); yield return Play(1); yield return Ride("elevator to level 7", CabRide(summit, 0, 7), 7); w = under; }
                // The elevator, then the tank by the fence.
                UnderPanel(under); yield return snap(N(45, "elevator-7"), 0.8f); Check("the panel is up", LiftPanel.IsOpen && BeenTo(7)); Hud.CloseModal(); yield return Ride("elevator up", CabRide(under, 0, 0), 0); LeaveAirForShots(); Save.minute = 11 * 60;
                You.Place(PocketPet.Town.TankAt + new Vector3(-3, 0, -13), 15); Look(15, 4); yield return Play(1); yield return snap(N(46, "tank-0"), 1.5f); Check("the tank's there", tank != null); if (tank != null) { yield return Use(tank, "Step inside the tank"); yield return Watch("the tank down", 90, (0.8f, N(47, "in-the-tank")), (5, N(48, "stone-lift"))); InHangar("down the tank"); yield return snap(N(49, "out-of-the-round-room"), 0.6f); yield return Use(under.St["plate"], "Go up in the stone lift"); yield return Watch("the tank up", 90); Check("beside the tank", ShopIn == null && !Underground && under == null && Flat(You.transform.position - PocketPet.Town.TankAt).magnitude < 7, You.transform.position.ToString("0.0")); yield return snap(N(50, "beside-the-tank"), 0.6f); }

                // By car, through the truck tunnel.
                You.ResetAll(); EnterCar(); MyCar.Fuel = 100; MyCar.Stop(); var road = CargoTunnel.At(PocketPet.Town.ShutterS - 34, 2.6f); MyCar.transform.SetPositionAndRotation(road + Vector3.up * 0.05f, Quaternion.LookRotation(CargoTunnel.Dir(PocketPet.Town.ShutterS - 34))); Rig.Bounds = Town.CamBounds; Rig.Mode = CameraRig.View.Chase; Rig.Walker = MyCar.transform; Rig.Snap(); yield return snap(N(51, "truck-tunnel"), 2);
                float drove = 0; bool shut = false; while (!garageRide && drove < 40) { drove += Time.deltaTime; var p = MyCar.transform.position; CargoTunnel.Find(p.x, p.z, out float s, out float lat); var aim = s < PocketPet.Town.ShutterS - 9 ? CargoTunnel.At(s + 9, 2.2f) : PocketPet.Town.ShutterAt; Dash.ShotSteer = GarageTour.Steer(p, MyCar.transform.eulerAngles.y, aim); Dash.ShotGas = MyCar.Speed < 5 ? 1 : 0; if (!shut && s > PocketPet.Town.ShutterS - 14) { shut = true; Dash.ShotGas = 0; MyCar.Stop(); yield return Play(2); MyCar.Stop(); yield return snap(N(52, "the-shutter"), 0); } yield return null; }
                Dash.ShotGas = 0; Dash.ShotSteer = 0; Check("the shutter lets you in", garageRide, "car at " + MyCar.transform.position + ", shutter " + shutterOpen.ToString("0.0")); if (!garageRide) { Note("driving in by hand didn't take: starting the ride"); StartCoroutine(TruckDown()); }
                yield return Watch("the truck lift down", 120, (3, N(53, "on-the-lift")), (7, N(54, "turning-round")), (12, N(55, "still-going"))); InHangar("by car"); w = under; Check("the car's down here", truckCar != null && truckCar == MyCar && !InCar); yield return Go(w, truckCar != null ? truckCar.transform.position.x - w.O.x - 4 : 60, 22, 60, 6); yield return snap(N(56, "parked-in-the-hangar"), 0.8f);
                yield return Use(w.St["trucklift"], "Drive up to the truck tunnel"); yield return Watch("the truck lift up", 120, (3, N(57, "backing-in")), (16, N(58, "up-to-the-tunnel"))); Dash.ShotGas = -1; Check("driving again, in the truck tunnel", InCar && !Underground && under == null && truckCar == null && CargoTunnel.In(MyCar.transform.position), MyCar.transform.position.ToString("0.0")); yield return snap(N(59, "out-in-the-tunnel"), 1); MyCar.Stop(); MyCar.transform.position = new Vector3(552, 0.05f, 1010); ExitCar(); yield return Play(1);
            }
            if (OnlyShots == "under8" || OnlyShots == "eyesunder6")
            {
                int n0 = eyes ? 2060 : 2000; string N(int i, string name) => (n0 + i) + "-" + name;
                Save.underLevels = 254; Save.underWays = 15; Save.deepPass = Save.arkGate = Save.zeroTold = true; Save.arkSuite = false; Save.blockOwned = 1; Save.underPhotos = 254; Save.underStory = 31; Save.money = 50000; Save.minute = 14 * 60; Save.wanted = 0; Save.heat = 0;
                Save.kingState = Save.kingCrown = Save.nestEggs = Save.nestTalks = Save.underEnd = Save.underHad = 0; Save.lettuceDay = Save.eggDay = Save.nestAngryDay = Save.nestFindDay = Save.underEndDay = -99; Save.nestGoldDay = Save.underFavorDay = -99; Save.kingMet = Save.lettuceHeld = Save.goldEgg = Save.favorRun = false; Save.guns.Clear(); Save.gun = -1;
                bool OnFeet() => ShopIn == under && under != null && under.UnderLevel == 8 && Underground && !You.Sitting && You.gameObject.activeSelf && You.Look.gameObject.activeSelf && Mathf.Abs(ParkingGarage.FootY) < 0.05f && under.Grid.Walkable(HouseGrid.ToCell(You.transform.position));
                void InNest(string name) => Check(name + ": in the Nest, on your feet", OnFeet(), "at " + (ShopIn != null ? (You.transform.position - ShopIn.O).ToString("0.0") : You.transform.position.ToString("0.0")) + ", longest piece " + (under != null ? under.LongestPiece.ToString("0") + " ms at " + under.LongestAt : "?"));
                IEnumerator Watch(string name, float most, params (float at, string shot)[] shots) { float t0 = Time.time; int next = 0; yield return null; Check(name + " started", garageRide); while (garageRide && Time.time - t0 < most) { if (next < shots.Length && Time.time - t0 > shots[next].at) { yield return snap(shots[next].shot, 0); next++; } yield return null; } Check(name + " finished", !garageRide, (Time.time - t0).ToString("0.0") + " s"); }
                IEnumerator King(string shot) { yield return Use(under.St["king"], "Talk to the king"); yield return Until(() => Hud.Dial != null, 5); yield return Dialed(shot, "the king's dial"); }
                Foe[] Guards() => nestFoes.FindAll(f => f.Active).ToArray();

                // The crack in Hangar Zero, the slide, the pool.
                EnterSummit(); yield return Play(1); yield return Ride("elevator to level 7", CabRide(summit, 0, 7), 7); var w = under; yield return Go(w, 92, 29.9f, 90, 2); yield return snap(N(0, "the-crack"), 0.8f); Check("can walk to the crack", Reach(w, w.St["crack"].Stand));
                yield return Use(w.St["crack"], "Squeeze into the crack"); yield return Watch("the crack and the slide", 90, (1.2f, N(1, "squeezing-in")), (4.5f, N(2, "the-slide")), (8, N(3, "the-slide-further")), (12, N(4, "still-sliding"))); InNest("out of the pool"); w = under; yield return snap(N(5, "first-look"), 1); Check("the Nest is found", BeenTo(8));
                int empty = 0; string which = ""; foreach (var f in w.GetComponentsInChildren<MeshFilter>(true)) if (f.GetComponent<MeshRenderer>() != null && (f.sharedMesh == null || f.sharedMesh.vertexCount == 0 || ShapeShelf.Shelved(f.sharedMesh))) { if (empty++ < 6) which += f.name + " on " + f.transform.parent?.name + ", "; } Check("nothing down here borrows a shape from the town", empty == 0, empty + " " + which);

                // Round the cave.
                foreach (var (at, x, z, yaw, pitch, name) in new[] { (6, 44f, 46f, 0f, 2f, "the-throne"), (7, 30f, 30f, 290f, 2f, "the-pools"), (8, 66f, 44f, 45f, 6f, "the-eggs"), (9, 50f, 20f, 60f, 2f, "the-village"), (10, 46.5f, 14f, 0f, 2f, "from-the-elevator"), (11, 24f, 46f, 330f, 2f, "the-hoard"), (12, 60f, 30f, 220f, 2f, "looking-back") }) { var p = HouseGrid.ToWorld(w.Grid.NearestWalkable(HouseGrid.ToCell(w.O + new Vector3(x, 0, z)), HouseGrid.ToCell(w.O + new Vector3(x, 0, z)))) - w.O; yield return Go(w, p.x, p.z, yaw, pitch); yield return snap(N(at, name), 0.7f); Check(name + ": lamps", w.LampsOn <= 24, w.LampsOn + " lit"); }
                foreach (var kv in w.St) Check("can walk to " + kv.Key, kv.Value.Acts.Count == 0 || Reach(w, kv.Value.Stand)); foreach (var id in new[] { "king8", "broody8", "cook8", "tags8", "guard8a", "guard8b", "guard8c" }) Check(id + " is home", Who8(w, id) != null && Who8(w, id).gameObject.activeInHierarchy);
                yield return Use(w.St["photo"], "Take the photo"); yield return snap(N(13, "photo-8"), 0.6f); Check("photo 8", (Save.underPhotos & 256) != 0); Hud.CloseModal(); yield return Use(w.St["eggs"], "Warm the eggs"); Check("one visit", Save.nestEggs == 1); yield return Use(w.St["stew8"], "A bowl from the pot"); yield return Use(w.St["well8"], "Look down the well"); yield return Use(w.St["tags8"], "Ask what turned up"); yield return Use(w.St["rockbed8"], "Lie on the warm stone"); You.ResetAll(); Check("no gold for a stranger", w.St["hoard8"].Acts[0].Blocked(Save) != null); Check("no egg without a gun", w.St["goldegg"].Acts[0].Blocked(Save) != null);
                yield return Go(w, w.St["soak8"].Stand.x - w.O.x, w.St["soak8"].Stand.z - w.O.z, 270); var pool = w.St["soak8"]; You.Enqueue(pool, pool.Acts[0]); yield return Until(() => garageRide, 20); yield return Watch("the hot pool", 60, (4, N(14, "in-the-pool")), (10, N(15, "in-the-pool-later"))); InNest("out of the hot pool"); You.Enqueue(pool, pool.Acts[0]); yield return Watched("the hot pool", 5, () => offer.Tap());

                // The deal, the lettuce and the crown.
                yield return King(N(16, "the-king")); Check("he can't be robbed by hand", Hud.Dial != null && !Hud.Dial.Find("Take his gold").Enabled); PickOf("Make a deal"); Check("a deal", Save.kingState == 1); yield return Play(1); yield return snap(N(17, "the-king-says"), 0.2f);
                yield return Ride("elevator to level 6", CabRide(under, 0, 6), 6); w = under; yield return Go(w, 85, 39.5f, 90); yield return Until(() => w.House("farm").Ready && w.House("farm").Wired, 20); yield return Use(w.St["produce"], "Pick a crate of lettuce"); Check("carrying lettuce", Save.lettuceHeld);
                yield return Ride("elevator to level 4", CabRide(under, 0, 4), 4); w = under; Save.kingMet = true; PutOnRobe(); var shelf = w.St["story-lost"]; yield return Go(w, shelf.Stand.x - w.O.x, shelf.Stand.z - w.O.z, shelf.Face, 4); yield return snap(N(18, "the-crown-on-its-cushion"), 0.6f); yield return Use(shelf, "Take the crown"); Check("the crown is yours to carry", Save.kingCrown == 1 && (w.LostCrown == null || !w.LostCrown.activeSelf)); HangUpVest();
                yield return Ride("elevator to level 8", CabRide(under, 0, 8), 8); InNest("by elevator"); w = under; int cash = Save.money; yield return King(N(19, "the-king-again")); PickOf("Hand over the crate"); Check("paid for lettuce", Save.money - cash >= 2500 && !Save.lettuceHeld, "$" + (Save.money - cash)); yield return Play(1); yield return King(N(20, "his-crown")); PickOf("His crown"); Check("his friend", KingFriend && Save.kingCrown == 2); yield return Play(1.5f); yield return snap(N(21, "crowned"), 0.3f);
                Check("a friend's handful", w.St["hoard8"].Acts[0].Blocked(Save) == null, w.St["hoard8"].Acts[0].Blocked(Save) ?? ""); yield return Use(w.St["hoard8"], "Fill your pockets"); Save.nestEggs = 2; Save.eggDay = -99; yield return Use(w.St["eggs"], "Warm the eggs"); yield return snap(N(22, "hatched"), 0.6f); Check("something hatched", EggsHatched == 1 && Workplace.Hatched == 1);

                // The three endings, off the wall in the bunker.
                yield return Ride("elevator up", CabRide(under, 0, 0), 0); LeaveAirForShots(); Save.gunRoom = true; ApplyGunRoom(); FillClueWall(); Check("eight photos", PhotosFound == 8);
                IEnumerator AtTheWall(string shot) { LeaveAirForShots(); ShopIn = SecretRoom; You.Grid = SecretRoom.Grid; Rig.Bounds = SecretRoom.AirBounds; yield return Go(SecretRoom, Workplace.HideTunnel + 3.4f, 7.2f, 270, 2); if (shot != null) yield return snap(shot, 1); yield return Use(SecretRoom.ClueWall, "Study the clue wall"); yield return Until(() => Hud.Dial != null, 5); }
                if (SecretRoom == null) Check("the bunker's there", false);
                else
                {
                    yield return AtTheWall(N(23, "the-whole-wall")); yield return Dialed(N(24, "three-endings"), "what do you do about it"); PickOf("Expose it"); yield return Play(0.6f); yield return snap(N(25, "front-page"), 0.6f); Check("exposed", Exposed && PaperPanel.IsOpen); Hud.CloseModal(); int before = Save.money; UnderNewDay(); Check("the tours pay", Save.money > before, "$" + (Save.money - before)); LeaveAirForShots();
                    You.Place(Town.TerminalStand + new Vector3(0, 0, -3), 0); EnterTerminal(airHome, airHome.Entry, 0); yield return Play(1); EnterSummit(); yield return Play(1); if (airHall != null) { HallQueue(airHall); Check("a line in the great hall", hallQueue != null && hallQueue.transform.childCount >= 7, hallQueue != null ? hallQueue.transform.childCount + " things" : "none"); var was = ShopIn; ShopIn = airHall; You.Grid = airHall.Grid; Hall.In = airHall; yield return Go(airHall, 17, 58, 340, 2); yield return snap(N(26, "the-tour-line"), 1); ShopIn = was; Hall.In = null; You.Grid = was.Grid; }
                    foreach (int level in new[] { 5, 8 }) { yield return Ride("tours on level " + level, CabRide(ShopIn, 0, level), level); w = under; Check("tourists on level " + level, tourists.Count >= 3, tourists.Count + ""); if (tourists.Count > 0) { var at = tourists[tourists.Count - 1].transform.position - w.O; yield return Go(w, at.x, at.z - 3, 0, 4); yield return snap(N(level == 5 ? 27 : 28, "tourists-" + level), 0.8f); Check("standing room among them", w.Grid.Walkable(HouseGrid.ToCell(tourists[0].transform.position))); } }
                    yield return Ride("elevator up again", CabRide(under, 0, 0), 0); Save.underEndDay = Save.day - 8; yield return AtTheWall(null); yield return Dialed(N(29, "another-ending"), "changed your mind"); PickOf("Join it"); yield return Play(0.6f); yield return snap(N(30, "tenth-chair-letter"), 0.6f); Check("a member", Member && !Exposed); Hud.CloseModal(); LeaveAirForShots();
                    You.Place(Town.TerminalStand, 0); EnterTerminal(airHome, airHome.Entry, 0); yield return Play(1); EnterSummit(); yield return Play(1); yield return Ride("a member's ride to level 4", CabRide(summit, 0, 4), 4); w = under; var chair = w.EmptyChair; yield return Go(w, chair.Stand.x - w.O.x, chair.Stand.z - w.O.z, chair.Face, 4); yield return snap(N(31, "your-chair"), 0.7f); Save.heat = 60; yield return Use(chair, "Ask for a favor"); yield return Until(() => Hud.Dial != null, 5); yield return Dialed(N(32, "one-favor"), "the favor dial"); PickOf("Lose the file"); Check("the file is lost", Save.heat == 0); Check("one a week", chair.Acts.Find(a => a.Name == "Ask for a favor").Blocked(Save) != null); Check("no guard minds you", !foes.Exists(f => f.Guard != null && f.Guard.Chasing));
                    yield return Ride("up from the table", CabRide(under, 0, 0), 0); Save.underEndDay = Save.day - 8; yield return AtTheWall(null); yield return Dialed(N(33, "take-it-over"), "one more time"); PickOf("Take it over"); yield return Play(0.6f); yield return snap(N(34, "new-management"), 0.6f); Check("the boss of all of it", Boss && Save.blockOwned == 31 && Save.arkSuite); Hud.CloseModal(); before = Save.money; UnderNewDay(); Check("the takings", Save.money - before == NightTakings); Save.favorRun = true; Check("half as much again, twice", Mathf.Abs(NightMore() - 3) < 0.01f && !Save.favorRun); Save.underEndDay = Save.day - 8; EndIt(1); Check("what you were only running goes back", Save.blockOwned == 1 && !Save.arkSuite); Hud.CloseModal(); Save.underEnd = 0; LeaveAirForShots();
                }

                // Or fight your way out. First lose, then run with the egg, then win.
                Save.kingState = 1; Save.kingCrown = 0; Save.nestAngryDay = -99; if (Save.guns.Count == 0) { Save.guns.Add(0); Save.gun = 0; } Save.ammo[Arms.Guns[Save.gun].Ammo] = 300; Save.hp = 100;
                You.Place(Town.TerminalStand, 0); EnterTerminal(airHome, airHome.Entry, 0); yield return Play(1); EnterSummit(); yield return Play(1); yield return Ride("back down to 8", CabRide(summit, 0, 8), 8); w = under; yield return King(N(35, "his-gold")); PickOf("Take his gold"); yield return Play(1); Check("five guards", Guards().Length == 5, Guards().Length + ""); foreach (var f in Guards()) Check("a guard on the floor", w.Grid.Walkable(HouseGrid.ToCell(f.Pos)) && Mathf.Abs(f.Pos.y) < 0.3f, (f.Pos - w.O).ToString("0.0")); yield return snap(N(36, "the-fight"), 0.2f);
                gunOut = true; lastShotAt = Time.time; float worst = 100, clock = 0; while (clock < 9) { clock += Time.deltaTime; worst = Mathf.Min(worst, Save.hp); Save.hp = 100; yield return null; } Check("they shoot back", worst < 100, "down to " + worst.ToString("0")); yield return snap(N(37, "under-fire"), 0.1f); KnockedOut(); yield return Play(0.6f); Check("knocked out: by the elevator", OnFeet() && Flat(You.transform.position - w.LiftStand).magnitude < 3 && Save.wanted == 0 && !nestFight && Guards().Length == 0); yield return snap(N(38, "woke-up"), 0.6f); Check("he's cross with you", w.St["king"].Acts[0].Blocked(Save) != null); Check("his guard is back", Who8(w, "guard8a") != null && Who8(w, "guard8a").gameObject.activeSelf);
                Save.nestAngryDay = -99; Save.hp = 100; yield return Go(w, w.St["goldegg"].Stand.x - w.O.x, w.St["goldegg"].Stand.z - w.O.z, w.St["goldegg"].Face); yield return snap(N(39, "the-golden-egg"), 0.6f); yield return Use(w.St["goldegg"], "Take the golden egg"); Check("run for it", nestFight && eggHeld); cash = Save.money; You.ResetAll(); StartCoroutine(CabRide(w, 0, 0)); yield return Until(() => !garageRide && !Underground, 90); yield return Play(3); Check("out with the egg", Save.goldEgg && !nestFight && Save.money - cash >= EggWorth, "$" + (Save.money - cash));
                Save.nestAngryDay = -99; yield return Ride("down for the rest", CabRide(ShopIn, 0, 8), 8); w = under; Check("the egg's gone", w.GoldEgg == null || !w.GoldEgg.gameObject.activeSelf); cash = Save.money; yield return King(N(40, "the-king-knows")); PickOf("Take his gold"); yield return Play(1.5f);
                foreach (var f in Guards()) { Save.hp = 100; HitFoe(f, 500, f.Pos + Vector3.up * 1.2f); yield return Play(0.4f); } yield return snap(N(41, "all-five-down"), 0.4f); yield return Play(4.5f); Check("the Nest is beaten", KingBeaten && !nestFight && Save.money - cash >= KingLoot, "$" + (Save.money - cash)); Save.nestGoldDay = Save.day - 7; yield return King(N(42, "without-his-crown")); PickOf("His tribute");
                UnderPanel(under); yield return snap(N(43, "elevator-8"), 0.8f); Check("the panel is up", LiftPanel.IsOpen && BeenTo(8)); Hud.CloseModal(); yield return Ride("elevator up at last", CabRide(under, 0, 0), 0); Check("nobody left over from the fight", nestFoes.Count == 0 && !foes.Exists(f => f.Body != null && f.Body.name == "Nest guard")); LeaveAirForShots(); yield return Play(0.5f);
            }
            if (OnlyShots == "undermem")
            {
                EnterSummit(); yield return Play(1); yield return Clean(); var ends = new List<long>(); Note("in the hotel before going down: " + Mem() + " MB");
                Save.underKey = true; Save.underWays = 15;
                for (int round = 1; round <= 3; round++)
                {
                    Note("== round " + round); long town = ShapeShelf.Held; yield return Ride("elevator to level 1", CabRide(summit, 0, 1), 1); yield return Clean(); Note("Bag Works: " + Mem() + " MB" + ShapeShelf.Word); for (int f = 0; f < 120 && ShapeShelf.Held >= town / 3; f++) yield return null; Check("the town is put away down here", ShapeShelf.Held < town / 3, ShapeShelf.Word); long one = Mem();
                    yield return Ride("elevator to level 2", CabRide(under, 0, 2), 2); yield return Clean(); Note("The Lost Machine: " + Mem() + " MB");
                    yield return Ride("vent to level 3", Crawl(3), 3); yield return Clean(); Note("The Back Rooms: " + Mem() + " MB"); yield return Ride("stairs to level 4", FloodDown(), 4); yield return Clean(); Note("The Commission: " + Mem() + " MB");
                    Save.underIronKey = Save.ironDoorOpen = true; yield return Ride("cart to level 5", CartTo(5), 5); foreach (var h in under.Houses) { var at = under.F(h.F, h.DoorX, 0, 4) - under.O; yield return Go(under, at.x, at.z, 0); yield return Until(() => h.Ready, 30); } yield return Clean(); Note("The Buried Block, all five built: " + Mem() + " MB");
                    Save.deepPass = Save.arkGate = Save.arkSuite = true; foreach (var e in Workplace.SuiteExtras) if (!Save.arkItems.Contains(e.key)) Save.arkItems.Add(e.key); yield return Ride("stairs to level 6", MetroDown(), 6); foreach (var h in under.Houses) { var at = h.Door - under.O; yield return Go(under, Mathf.Clamp(at.x, 26, 80), Mathf.Min(at.z, 51.5f), 0); yield return Until(() => h.Ready, 40); } yield return Clean(); Note("The Ark, all four wings built: " + Mem() + " MB");
                    yield return Ride("train to Pinecrest", DeepRide("pine"), -1); yield return Clean(); Note("The Pinecrest station: " + Mem() + " MB"); yield return Ride("train back", DeepRide("ark"), 6); Save.zeroTold = true; yield return Ride("train to Zero", DeepRide("zero"), -1); garageRide = false; StartCoroutine(ZeroIn()); yield return Until(() => !garageRide && under != null && ShopIn == under && under.UnderLevel == 7, 60); yield return Clean(); Note("Hangar Zero: " + Mem() + " MB, longest piece " + (under != null ? under.LongestPiece.ToString("0") + " ms at " + under.LongestAt : "?")); StartCoroutine(CrackDown()); yield return Until(() => !garageRide && under != null && ShopIn == under && under.UnderLevel == 8, 90); Check("down the slide to level 8", under != null && under.UnderLevel == 8); yield return Clean(); Note("The Nest: " + Mem() + " MB, longest piece " + (under != null ? under.LongestPiece.ToString("0") + " ms at " + under.LongestAt : "?")); yield return Ride("elevator back to level 7", CabRide(under, 0, 7), 7); StartCoroutine(ZeroOut()); yield return Until(() => !garageRide && ShopIn == farStop, 30); yield return Ride("train back from Zero", DeepRide("ark"), 6); yield return Ride("stairs to level 5", MetroUp(), 5); yield return Ride("cart to level 4", CartTo(4), 4);
                    yield return Ride("elevator to level 1", CabRide(under, 0, 1), 1); yield return Ride("belt up", BeltUp(), 0); yield return Ride("stairs down", OpenThenDown(), 1); yield return Ride("elevator up", CabRide(under, 0, 0), 0); Check("the town is back when the doors open", ShapeShelf.Held > town * 0.95f, (ShapeShelf.Held >> 20) + " of " + (town >> 20) + " MB");
                    yield return Play(1); yield return Clean(); ends.Add(Mem()); Note("ROUND " + round + " done, back in the hotel: " + Mem() + " MB, " + Resources.FindObjectsOfTypeAll<Mesh>().Length + " shapes, " + Resources.FindObjectsOfTypeAll<Material>().Length + " materials");
                }
                Check("three times down and back ends where it started, within 50 MB", ends[2] - ends[0] <= 50, ends[0] + " > " + ends[1] + " > " + ends[2] + " MB");
            }
            Check("no script walked you straight through a wall", Sim.ThroughWalls == 0, Sim.ThroughWalls + "");
            Note(bad == 0 ? "ALL PASSED" : bad + " FAILED"); Application.logMessageReceived -= Heard;
        }

        IEnumerator OpenThenDown() { garageRide = false; yield return StoneNow(); yield return StairsDown(airHall); }
        IEnumerator StoneNow() { garageRide = true; airHall.OpenStone(1); garageRide = false; yield break; }

        void LeaveAirForShots() { ShopIn = airIn = null; Hall.In = null; Hall.FootY = ParkingGarage.FootY = 0; You.ResetAll(); You.Grid = null; Rig.Bounds = Town.CamBounds; }
        void LeaveTerminalFromBelow() { LeaveAirForShots(); You.Place(Town.TerminalStand, 180); }

        /// Drives the tug past all three gates along the painted road, with the stick.
        IEnumerator TugAround(Workplace w, Func<string, float, IEnumerator> snap, string n, Action<string, bool, string> check)
        {
            if (!OnTug) yield break;
            var way = new[] { (40f, 31.4f), (62f, 31.4f), (66f, 27f), (66f, 18f), (66f, 9f), (62f, 4.7f), (36f, 4.6f), (12f, 4.7f), (6.2f, 9f), (6f, 20f) }; float u = Screen.height / 1080f; var thumb = new Vector2(260, 260) * u; Hud.Stick.ShotThumb = thumb; yield return null;
            int runs = Save.underRunDay == Save.day ? Save.underRuns : 0; float clock = 0;
            for (int i = 0; i < way.Length && OnTug && clock < 240; i++)
            {
                var to = w.O + new Vector3(way[i].Item1, 0, way[i].Item2); bool dock = i == 3 || i == 6 || i == 9; float leg = 0; int at = tugRun != null ? tugRun.Next : -1;
                while (OnTug && leg < 45)
                {
                    var d = Flat(to - w.PlayerTug.transform.position); if (d.magnitude < (dock ? 1.1f : 2.4f) || dock && (tugRun == null || tugRun.Next != at)) break;
                    float turn = Mathf.DeltaAngle(Rig.Yaw, Quaternion.LookRotation(d).eulerAngles.y) * Mathf.Deg2Rad; float push = dock && d.magnitude < 6 ? 34 : 85; Hud.Stick.ShotThumb = thumb + new Vector2(Mathf.Sin(turn), Mathf.Cos(turn)) * push * u; leg += Time.deltaTime; clock += Time.deltaTime; yield return null;
                }
                if (dock) { Hud.Stick.ShotThumb = thumb; float s = 0; while (s < 2.5f) { s += Time.deltaTime; yield return null; } }
                if (i == 1) yield return snap(n + "8-tug-driving", 0.02f);
                if (leg >= 45) check("the tug got to " + way[i], false, "at " + (w.PlayerTug.transform.position - w.O).ToString("0.0"));
            }
            Hud.Stick.ShotThumb = null; check("a whole bag run", Save.underRunDay == Save.day && Save.underRuns > runs, "in " + clock.ToString("0") + " s"); StopTug(); yield return null; check("off the tug", !OnTug && !You.Sitting, "");
        }
    }
}

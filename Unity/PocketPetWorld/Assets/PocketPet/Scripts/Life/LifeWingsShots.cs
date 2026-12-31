using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// The "wings" tour (and "loose", the first half of Act 3): plays the suit story once you're out of the mine with a pilot of its own, calls the suit, paints it, and checks that
    /// everything is put away. Pictures 2750 and up, wings-report.txt.
    public partial class Life
    {
        IEnumerator WingsShots(Func<string, float, IEnumerator> snap, string folder, int first = WingFirst, int last = 14)
        {
            var log = new StringBuilder(); int failed = 0, pic = first == WingFirst ? 2750 : 2850, picLast = pic + 99; void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "wings-report.txt"), log.ToString()); }
            void Check(string what, bool ok, string got = "") { if (!ok) failed++; Note((ok ? "PASS " : "FAIL ") + what + (got == "" ? "" : ": " + got)); }
            using var draws = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Draw Calls Count"); using var tris = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Triangles Count");
            var errors = new List<string>(); Application.LogCallback hook = (msg, stack, type) => { if ((type == LogType.Exception || type == LogType.Error) && errors.Count < 30) errors.Add(type + ": " + msg + "\n" + stack); }; Application.logMessageReceived += hook;
            string Slug(string s) { var b = new StringBuilder(); foreach (char c in s.ToLowerInvariant()) if (char.IsLetterOrDigit(c)) b.Append(c); else if (b.Length > 0 && b[b.Length - 1] != '-') b.Append('-'); var t = b.ToString().Trim('-'); return t.Substring(0, Mathf.Min(34, t.Length)); }
            int drawn = Rig.Cam.cullingMask; bool blind = false; IEnumerator Still(string name) { if (pic > picLast) yield break; Time.timeScale = 0; Rig.Cam.cullingMask = drawn; yield return null; yield return null; yield return snap(pic++ + "-" + name, 0); Note($"    picture {pic - 1} {name}: draws {draws.LastValue}, triangles {tris.LastValue / 1000}k"); if (blind) Rig.Cam.cullingMask = 0; Time.timeScale = 1; }
            void Blind(bool on) { blind = on; Rig.Cam.cullingMask = on ? 0 : drawn; Time.captureDeltaTime = on ? 1 / 30f : 0; } IEnumerator Go(float s, Func<bool> until = null) { while (s > 0 && (until == null || !until())) { s -= Time.deltaTime; yield return null; } }

            Hud.CloseModal(); You.ResetAll(); if (InCar) ExitCar(); SetSpeed(1); Save.wanted = 0; Save.heat = 0; Save.day = 23; Save.minute = 11 * 60; Save.hounds = 0; Save.beachHomes[ManorHome] = 0; Save.mine = new MineSave { next = PitMissions, picks = new List<string> { "goback" } }; Save.suits = new SuitSave(); suitMade = false; SuitAway(); Rig.SetFirstPerson(false); CameraRig.ThirdPerson = true; for (int i = 0; i < Save.needs.Length; i++) Save.needs[i] = 60;
            { var gone = Wings.Select(w => w.Icon).Concat("shield airplane-departure airplane-arrival warning hospital house speech-balloon wrench gear high-voltage bullseye locomotive busts-in-silhouette national-park red-heart clapper-board artist-palette t-shirt zipper-mouth-face waving-hand handshake crossed-swords ear".Split(' ')).Where(a => ActIcons.Art(a) == null).ToList(); Check("every picture is there", gone.Count == 0, string.Join(", ", gone)); }
            Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Bounds = Town.CamBounds; Rig.Snap(); Time.captureDeltaTime = 1 / 30f; yield return Go(1); Check("the lab is yours once you're out of the mine", Lab.Yours); float before = PerfLog.UsedGb, top = before;

            // Called from the street outside Maple Lane.
            if (first > WingFirst) { Save.suits.next = first; Save.suits.built.Add(2); Save.suits.flown = true; }
            else { OpenSpot(You.transform.position, 6, 60, 2.5f, out var out_); You.Place(out_, 0); Rig.Snap(); yield return Go(1.5f); CallSuit(); Check("the suit comes when it's called", suitComing >= 0, suit == null ? "no suit" : ""); yield return Go(2.6f); yield return Still("on-its-way"); yield return Go(1.4f); yield return Still("coming-down"); yield return Go(4, () => suitThing != null); Check("and stands in front of you", suitThing != null && Flat(suit.transform.position - You.transform.position).magnitude < 16); yield return Still("landed"); SuitDial(); yield return Go(0.6f); yield return Still("suit-dial"); Hud.CloseModal(); }

            // The missions, one after the other, the way somebody would play them.
            HighEdge(out var edge, out var off); Note($"  the highest edge: {edge:0.0} toward {off:0.0}"); Blind(true); var hand = new SuitFlight.Hands(); suitHands = () => hand; var seen = new HashSet<string>(); string goal = ""; float goalSince = 0, sayAt = 0, dialAt = 0, began = Time.time; int lost = 0; float lastS = -1, stuckFor = 0;
            for (int m = first; m <= last; m++)
            {
                float walked = 0; int shutIn = 0; Vector3 houndWas = default; StartWing(m); float from = Time.time; Note($"---- mission {m}, {WingOf(m).Name}, at {from - began:0} s, {PerfLog.UsedGb:0.00} GB"); bool walkedIn = false; float hounded = 0; goal = "";
                while (WingsOn && Time.time - from < 420)
                {
                    yield return null; float now = Time.time; top = Mathf.Max(top, PerfLog.UsedGb); string g = chip != null && chip.gameObject.activeSelf ? chipText.text : ""; hand = new SuitFlight.Hands { Yaw = suitYaw, Pitch = suitTilt };
                    if (Hud.Dial != null && !Hud.Dial.Closing && chose < 0) { if (dialAt == 0) dialAt = now; if (now - dialAt > 0.9f) { yield return Still("choice"); Hud.CloseModal(); chose = 0; dialAt = 0; } continue; } dialAt = 0; if (now - sayAt > 2.2f) { sayAt = now; skip = true; }
                    if (g != goal) { hounded = 0; goal = g; goalSince = now; if (g == "Once more, from the start") { lost++; Note($"  lost it at {now - from:0} s"); } if (g != "" && seen.Add(m + g) && !(g.StartsWith("Ring ") && g != "Ring 1 of 12" && g != "Ring 5 of 12" && g != "Ring 8 of 12")) { yield return Go(1.2f); Note($"  {now - from:0} s: {g}"); yield return Still(Slug(g)); } continue; }
                    if (now - goalSince > 110) { Check("\"" + g + "\" can be done", false, $"suit {suitOn} at {(suitOn ? suitFly.Pos : You.transform.position):0.0}, goal {goalAt}, {suitFly.Now}, {Lab.At}"); break; }

                    if (!suitOn)
                    {
                        if (LabBusy) { goalSince = now; if (labClock > 2 && labClock < 2.05f && seen.Add("arms")) yield return Still("the-arms"); continue; } bool wants = g.StartsWith("Get into the suit") || g.StartsWith("Take ");
                        if (wants) { if (Lab.Down && labRoom != null && labRoom.Ready) { int which = g.StartsWith("Take B") ? 3 : g.StartsWith("Take") ? 2 : SuitIs; if (which != SuitIs) { yield return Still("two-suits"); LabTake(which); } else if (labDoes == LabDoes.Nothing) LabSuitUp(); } else if (suitComing < 0) { if (suitThing != null && Flat(suit.transform.position - You.transform.position).magnitude < 20) WearSuit(); else if (suitKneel <= 0) { CallSuit(); if (suitComing < 0) { OpenSpot(You.transform.position, 4, 60, 2.5f, out var spot); You.Place(spot, 0); } } } continue; }
                        // Straight to the lab: walking down there is the "lab" tour's job.
                        if (!Lab.Down && goalAt != null && !walkedIn) { walkedIn = true; var top_ = Manor.At(14.6f, -93.5f); You.Place(new Vector3(top_.x, 0, top_.z), 180); Rig.Snap(); float w = Time.realtimeSinceStartup; while ((labRoom == null || !labRoom.Ready) && Time.realtimeSinceStartup - w < 90) yield return null; Lab.Put(Lab.Level.Below, Manor.At(4, -94.6f)); var d = Manor.At(4, -94.6f); You.Place(new Vector3(d.x, 0, d.z), 180); Rig.Snap(); yield return Go(1.5f); Check("Ines is down there", LabInes != null); if (seen.Add("ines")) yield return Still("ines"); continue; }
                        if (workOn) { if (Flat(workAt - You.transform.position).magnitude < workReach * 0.9f) { if (now > workedAt + 0.45f) { if (seen.Add("work" + workWord)) yield return Still(Slug(workWord)); MinePress(); } } else if (Mathf.Repeat(now, 1.5f) < 0.04f) You.WalkTo(workAt); } else if (goalAt != null && Mathf.Repeat(now, 1.5f) < 0.04f) { var way = goalAt.Value; way.y = 0; You.WalkTo(way); }
                        if (now - goalSince > 25 && Lab.Down && (goalAt != null || workOn)) { var way = LabNear(workOn ? workAt : goalAt.Value); way.y = 0; You.Place(way, 0); } continue;
                    }

                    // Flying: high over the town, then down onto it.
                    var f = suitFly; if (g == "Step out of the suit" || goalAt != null && Lab.Down && !LabBusy && g.StartsWith("Ines ") || g.StartsWith("Take ")) { if (Lab.Down && !LabBusy && f.Now == SuitFlight.Way.Stand) LeaveSuit(); else if (!LabBusy) { f.Throw(Lab.Mouth + new Vector3(-90, 9, -5), Vector3.right * 38); suitYaw = 88; } continue; } if (LabBusy) { goalSince = now; continue; }
                    if (Lab.Down) { hand.Up = !g.StartsWith("Meet") && Mathf.Repeat(now, 1) < 0.5f; if (g.StartsWith("Ines ") || g.StartsWith("Meet")) LeaveSuit(); continue; }
                    if (g.StartsWith("Ines ") || g.StartsWith("Meet") || g == "Fly into the tunnel, or set down on the drive") { f.Throw(Lab.Mouth + new Vector3(-90, 9, -5), Vector3.right * 38); suitYaw = 88; hand = new SuitFlight.Hands { Yaw = 88, Rim = true, Stick = Vector2.up }; yield return Go(4, () => LabBusy); continue; }
                    if (g.StartsWith("Climb") || g.StartsWith("Up again")) { hand.Rim = f.Heat < 0.93f; hand.Stick = Vector2.up; hand.Pitch = Mathf.MoveTowards(suitTilt, 62, 3); hand.Yaw = suitYaw + 0.7f; if (f.Now == SuitFlight.Way.Stand) hand.Up = true; continue; }
                    if (g.StartsWith("Dive past")) { hand.Rim = true; hand.Stick = Vector2.up; hand.Pitch = Mathf.MoveTowards(suitTilt, f.Pos.y > 130 ? -76 : 50, 4); if (f.Speed > 120 && seen.Add("diving")) { yield return Still("diving"); SuitView(true); yield return Go(0.2f); yield return Still("diving-helmet"); SuitView(false); } continue; }
                    if (g == "Hold the arrow and push it back up") { hand.Up = f.Heat < 0.95f; if (Mathf.Abs(bar - 0.45f) < 0.02f && seen.Add("pushing")) yield return Still("pushing-the-bus"); continue; } if (g == "Push the stick into it") { hand.Stick = Vector2.up; if (railV < 14 && seen.Add("train")) { yield return Still("holding-the-train"); SuitView(true); yield return Go(0.2f); yield return Still("holding-the-train-helmet"); SuitView(false); } continue; }
                    if (g.StartsWith("Tap the moon")) { if (!f.Quiet) SuitHush(); hand.Stick = Vector2.up; if (f.Quiet && seen.Add("quiet")) { yield return Go(0.8f); yield return Still("jets-out"); } if (f.Pos.y < 60) { f.Throw(f.Pos + Vector3.up * 150, Quaternion.Euler(0, suitYaw, 0) * Vector3.forward * 27); f.Quiet = true; } continue; }
                    if (g.StartsWith("Glide onto the roof") && goalAt != null)
                    {
                        var roof = goalAt.Value; float away = Flat(roof - f.Pos).magnitude; if (f.Pos.y < roof.y - 3 || away > 190) { f.Throw(roof + new Vector3(-120, 34, -60), new Vector3(24, 0, 12)); f.Quiet = true; suitYaw = 63; yield return null; continue; }
                        hand.Yaw = away > 1 ? Yaw(roof - f.Pos) : suitYaw; if (f.Now == SuitFlight.Way.Stand) { hand.Stick = new Vector2(0, away > 2.4f ? 0.6f : 0); continue; } hand.Down = away < 24; hand.Pitch = -Mathf.Clamp((f.Pos.y - roof.y - 11 - away * 0.12f) * 3, 0, 45); if (away < 60 && seen.Add("cams")) yield return Still("over-the-cameras"); continue;
                    }
                    if (g.StartsWith("Keep still")) { if (seen.Add("cab")) { SuitView(true); yield return Go(0.4f); yield return Still("cabinet-helmet"); SuitView(false); } continue; }
                    if (g.StartsWith("Off the edge")) { hand.Yaw = 200; hand.Stick = new Vector2(0, 0.8f); hand.Up = f.Now == SuitFlight.Way.Stand && now - goalSince > 1 && Mathf.Repeat(now, 1.2f) < 0.3f; if (f.Pos.y < 14) { f.Quiet = false; hand.Up = true; } continue; }
                    if (nightTruck != null && nightTruck.Go && goalAt != null) { var lorry = nightTruck.Pos; hand.Yaw = Yaw(lorry - f.Pos); if ((f.Pos - lorry).magnitude > 40 || f.Pos.y < lorry.y + 9) { var ahead = nightTruck.Car.transform.forward; f.Throw(lorry + ahead * 24 + Vector3.up * 27, -ahead * 20); f.Quiet = true; } if (nightTruck.S > 140 && seen.Add("chase")) { yield return Still("over-the-truck"); SuitView(true); yield return Go(0.3f); yield return Still("over-the-truck-helmet"); SuitView(false); } if (nightVan != null && nightTruck.S > 260 && seen.Add("van")) yield return Still("the-lamp"); goalSince = Mathf.Max(goalSince, now - 60); if (nightTruck.S < lastS + 0.01f) stuckFor += Time.deltaTime; else stuckFor = 0; lastS = nightTruck.S; if (stuckFor > 45) { Check("the truck gets to the port", false, $"stuck at {lorry:0} with {nightTruck.Left:0} m to go"); break; } continue; }
                    if (g == "Watch the boxes" || g.EndsWith(" box")) continue;
                    if (g == "Stop it" || g == "Keep it off them") { if (houndTown != null && hound != null) { if (houndWas != default) walked += Flat(houndAt - houndWas).magnitude; houndWas = houndAt; if (!houndTown.Open(houndAt)) shutIn++; } hounded += Time.deltaTime; if (hound != null) suitCamYaw = Yaw(houndAt - suitFly.Pos); hand.Yaw = hound != null ? suitCamYaw : suitYaw; if (hounded > 3 && hounded < 9 && seen.Add("hound" + m + Save.hounds + (int)(hounded / 3))) yield return Still("the-hound"); if (hounded > 8) houndHp = Mathf.Min(houndHp, HoundWhole * 0.5f); if (hounded > 14 && hound != null && houndNow != HoundIs.Dead) HoundDies(hound.Middle); if (hounded < 14) { suitHull = 100; } continue; }
                    if (goalAt == null) { if (f.Now == SuitFlight.Way.Stand && f.Pos.y < 1) goalSince = Mathf.Max(goalSince, now - 90); continue; }

                    var to = goalAt.Value; bool rings = g.StartsWith("Ring "), bus = g.EndsWith("the bus") || g == "Get back under it", under = bus || g.StartsWith("Get under the cradle"), train = g.StartsWith("Get in front"), land = g.StartsWith("Look at what") || g.StartsWith("There's a voice") || g.Contains("street") || g.StartsWith("They're all") || g.StartsWith("The ranger") || g.StartsWith("Silver Bay");
                    if (bus) { to += Vector3.down * 2.2f; var via = edge + off * 15; via.y = to.y; if (Vector3.Dot(f.Pos - edge, off) < 3 || Mathf.Abs(f.Pos.y - to.y) > 3) to = via; } if (rings) to += Vector3.down; if (train) to = new Vector3(railNose - 3, 1.5f, PocketPet.Town.RailZ); if (g == "Get them off the roof") to += Vector3.down * 0.9f; if (g.StartsWith("Dive for home")) rings = true;
                    var gap = to - f.Pos; float flat = Flat(gap).magnitude; hand.Yaw = flat > 1.2f ? Quaternion.LookRotation(Flat(gap)).eulerAngles.y : suitYaw; if (f.Now == SuitFlight.Way.Stand && !(land && flat < 5)) { hand.Up = true; continue; }
                    if (rings) { hand.Rim = true; hand.Stick = Vector2.up; hand.Pitch = Mathf.Atan2(gap.y, flat) * Mathf.Rad2Deg; continue; }
                    if (flat > 46) { float high = flat > 120 ? Mathf.Max(to.y + 20, 128) : Mathf.Max(to.y + 6, flat * 0.8f); hand.Rim = f.Heat < 0.93f && !(wingHeld != null && f.Speed > 45); hand.Stick = Vector2.up; hand.Pitch = Mathf.Clamp((high - f.Pos.y) * 1.4f, -46, 58); if (f.Now == SuitFlight.Way.Hover && f.Pos.y < high - 30 && flat < 200) { hand.Rim = false; hand.Stick = Vector2.zero; hand.Up = true; } continue; }
                    if (land) { hand.Stick = new Vector2(0, Mathf.Clamp(flat / 12, 0, 1)); hand.Down = flat < 6 || f.Pos.y > to.y + 30 && flat < 20; if (flat < 1) hand.Stick = Vector2.zero; continue; }
                    hand.Stick = Mathf.Abs(gap.y) > 5 && flat > 6 && !train ? Vector2.zero : new Vector2(0, flat > 0.5f ? Mathf.Clamp(flat / 9, 0.14f, 1) : 0); hand.Up = gap.y > 0.7f; hand.Down = gap.y < -0.7f && !(under && flat < 3 && gap.y > -1);
                }
                Check($"{WingOf(m).Name} finished", !WingsOn && Save.suits.next == m + 1, $"next {Save.suits.next}, {Time.time - from:0} s"); if (m == 15 || m == 18) Check("  the Hound gets about and keeps out of the walls", walked > 40 && shutIn < 30, $"{walked:0} m, {shutIn} frames in a wall"); if (WingsOn) StopWing(); Save.suits.next = m + 1; if (m == 16 && !Save.suits.built.Contains(3)) Save.suits.built.Add(3); if (m >= 12 && !Save.suits.built.Contains(2)) { if (m == 13) Save.suits.built.Add(2); } Check("  everything's put away after it", wingRoot == null && railRush == 0 && !suitPinned && houndTown == null && eyes.Count == 0 && nightCars.Count == 0); yield return Still("after-" + m);
                if (suitOn && suitFly.Pos.y > 2) { suitHull = 100; } suitFly.Heat = 0.2f;
            }
            Check("won them without losing one", lost == 0, lost + " lost"); Blind(false); Time.captureDeltaTime = 1 / 30f; suitHands = null; Note($"memory {before:0.00} GB before, {top:0.00} at most, {PerfLog.UsedGb:0.00} now");

            // The paint, on the suit in its case.
            if (first > WingFirst) { Application.logMessageReceived -= hook; Check("no errors", errors.Count == 0, errors.Count == 0 ? "" : errors.Count + "\n" + string.Join("\n", errors)); Note(failed == 0 ? "ALL PASSED" : failed + " FAILED"); yield break; }
            if (suitOn) { LeaveSuitNow(suitFly.Pos, suitFly.Yaw); yield return Go(0.5f); } { var d = Manor.At(4, -74); You.Place(new Vector3(d.x, 0, d.z), 0); Rig.Snap(); float w = Time.realtimeSinceStartup; while ((labRoom == null || !labRoom.Ready) && Time.realtimeSinceStartup - w < 90) yield return null; Lab.Put(Lab.Level.Below, d); SuitAway(); suitMade = false; yield return Go(2.5f); Check("both suits in their cases", suit != null && labRack.Count(s => s != null) == 1); You.transform.rotation = Quaternion.identity; Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Yaw = 0; Rig.Snap(); yield return Go(0.6f); yield return Still("the-cases"); }
            if (suit != null) { OpenSpray(); yield return Go(0.8f); yield return Still("paint-dial"); SprayColor("Plate", "The plates"); yield return Go(0.8f); yield return Still("paint-as-built"); foreach (var (zone, hex) in new[] { ("Plate", "#1F4B38"), ("Trim", "#D8B27A"), ("Metal", "#C8743A") }) { Save.suits.paints.Add(SuitIs + "|" + zone + "|" + hex); } SprayDone(); foreach (var z in Suit.Zones) Suit.Spray(SuitIs, z); SprayColor("Trim", "The dark parts"); yield return Go(1.2f); yield return Still("painted"); SprayDone(); Save.suits.paints.Clear(); foreach (var z in Suit.Zones) Suit.Spray(SuitIs, z); }
            // The parts on their stands, each bolted on, and all of them at once in the air.
            if (suit != null)
            {
                float w = Time.realtimeSinceStartup; while (stands.Count < SuitPart.All.Length && Time.realtimeSinceStartup - w < 20) yield return null; Check("four stands", stands.Count == 4 && stands.All(s => s.Part.childCount >= 2), string.Join(", ", stands.Select(s => s.Part.childCount)));
                var from = Manor.At(1.5f, -76); You.Place(new Vector3(from.x, 0, from.z), 235); Lab.Put(Lab.Level.Below, from); Rig.Yaw = 235; Rig.Snap(); yield return Go(0.8f); yield return Still("the-parts");
                for (int i = 0; i < 4; i++) { var at = PartStandAt(i); var front = Flat(Manor.At(4, -69) - at).normalized; var stand = LabFront(at, front); Check($"{SuitPart.All[i].Name}: room to walk up to it", Lab.Open(stand) && (stand - at).magnitude < 2.6f && !Lab.Open(at), $"{Flat(stand - at).magnitude:0.0} m"); }
                var plain = SuitNow.Copy();
                foreach (var p in SuitPart.All) { SwapPart(p); yield return Go(1.5f); Check($"{p.Name} on the suit", suit.Has(p.Id) && PartOn(SuitIs, p.Id)); yield return Still("bolt-" + p.Id); yield return Go(1.4f); Check($"{p.Name}: back to you", fitting == null); }
                Note($"    with all four: top {plain.Top:0} to {SuitNow.Top:0}, heat x{SuitNow.Warm:0.00}, hits x{SuitNow.Thin / plain.Thin:0.00}, Splinters {plain.Splinters} to {SuitNow.Splinters}"); Check("they count", SuitNow.Splinters == 24 && SuitNow.Thin < plain.Thin && SuitNow.Warm < 1);
                yield return Still("empty-stands"); suitDown = false; SuitAway(); var sky = new Vector3(-190, 60, -760); suitHome = sky; suitHomeYaw = 200; PutSuit(sky, 200); WearSuit(); yield return Go(0.3f);
                if (suitOn) { SuitView(false); suitFly.Throw(sky, Quaternion.Euler(0, 200, 0) * Vector3.forward * 60); suitYaw = suitCamYaw = 200; yield return Go(0.5f); yield return Still("all-four-flying"); suitFly.Throw(sky, Vector3.zero); yield return Go(0.5f); yield return Still("all-four-hover"); SuitView(true); yield return Go(0.4f); yield return Still("racks-from-inside"); LeaveSuitNow(sky, 200); }
                Save.suits.fitted.Clear(); SuitTuned(); suitMade = false; SuitAway();
                // From the platform of any home's tunnel, up into the lab.
                You.Place(new Vector3(-80, 0, -40), 0); Lab.Put(Lab.Level.Up, You.transform.position); yield return Go(1); FinishStation(); NameStop(LabStop); CrossTo(station, station.PodStand, 180, true); yield return Go(0.5f); Check("the lab is a stop", Lab.Yours && LabAhead); TunnelUp(); float up = Time.realtimeSinceStartup; while (ShopIn != null && Time.realtimeSinceStartup - up < 60) yield return null; yield return Go(1); Check("up into the lab", Lab.At == Lab.Level.Below && ShopIn == null, Lab.At + " " + MePos); yield return Still("from-the-tunnel");
            }
            Application.logMessageReceived -= hook; Check("no errors", errors.Count == 0, errors.Count == 0 ? "" : errors.Count + "\n" + string.Join("\n", errors)); Note(failed == 0 ? "ALL PASSED" : failed + " FAILED");
        }
    }
}

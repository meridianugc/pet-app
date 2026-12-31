using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tour "suitfight" (shots 2450-2499): the Hound asleep, awake and in every one of its attacks, each of the
    /// suit's weapons, the shield, what damage looks like, a whole fight played by a simple pair of hands, mending in
    /// the court, and a car thrown in town. suitfight-report.txt has PASS or FAIL for each part.
    public partial class Life
    {
        IEnumerator SuitFightShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); int failed = 0; void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "suitfight-report.txt"), log.ToString()); }
            void Check(string what, bool ok, string got = "") { if (!ok) failed++; Note((ok ? "PASS " : "FAIL ") + what + (got == "" ? "" : ": " + got)); }
            using var draws = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Draw Calls Count"); using var tris = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Triangles Count"); string Drawn() => $"draws {draws.LastValue}, triangles {tris.LastValue / 1000}k";
            Hud.CloseModal(); You.ResetAll(); if (InCar) ExitCar(); SetSpeed(1); Save.wanted = 0; Save.heat = 0; Save.day = 23; Save.minute = 10 * 60 + 30; Save.hounds = 0; suitHull = 100; Rig.Bounds = Town.CamBounds;
            // Every picture is a twentieth of a second of the game's time, however long it takes to draw.
            IEnumerator Go(float seconds, Func<bool> until = null) { Time.captureDeltaTime = 0.05f; for (float s = 0; s < seconds; s += 0.05f) { yield return null; if (until != null && until()) break; } Time.captureDeltaTime = 0; }
            IEnumerator Still(string name) { Time.timeScale = 0.02f; yield return snap(name, 0); Time.timeScale = 1; }

            // On foot: it lies there, and it's as solid as it looks.
            var near = HoundSpot + new Vector3(16, 0, 14); near.y = SandAt(near); You.Place(near, 230); Rig.FollowTarget = You.transform; Rig.Snap(); float wait = Time.realtimeSinceStartup; while ((hound == null || oldWrecks.Count < 5) && Time.realtimeSinceStartup - wait < 40) yield return null;
            Check("it's there with its wrecks", hound != null && oldWrecks.Count == 5, oldWrecks.Count + " wrecks"); if (hound == null) yield break; yield return Go(1); Check("asleep for somebody on foot", houndNow == HoundIs.Sleep);
            void Look(float yaw, float pitch, float far, float up = 1.6f) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = houndAt + Vector3.up * up; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = far; Rig.Snap(); }
            Look(300, 12, 13); yield return snap("2450-asleep", 1); Look(40, 28, 34); yield return snap("2451-its-sand", 0.5f); Check("you can't walk through it", !Town.Walkable(houndAt)); Check("and you can walk right beside it", Town.Walkable(houndAt + Quaternion.Euler(0, houndYaw, 0) * Vector3.right * 2.2f));

            // Into the suit, and over there.
            Save.beachHomes[ManorHome] = 0; Lab.Yours = false; FindSuitHome(); PutSuit(suitHome, suitHomeYaw); WearSuit(); Check("wearing it", suitOn); if (!suitOn) yield break; var hand = new SuitFlight.Hands { Yaw = suitYaw }; suitHands = () => hand;
            void Put(Vector3 at, float yaw, float pitch = 0) { suitFly.Heat = 0.1f; suitFly.Stagger = 0; suitFly.Stand(at, yaw); hand = new SuitFlight.Hands { Yaw = yaw, Pitch = pitch }; suitYaw = suitCamYaw = yaw; suitTilt = pitch; suitCamHigh = at.y; suitCrack = 0; flyShake = 0; flyAir.Follow(at, Vector3.zero); }
            Vector3 By(float yaw, float far) { var p = houndAt + Quaternion.Euler(0, yaw, 0) * Vector3.forward * far; p.y = SandAt(p); return p; } void Face(Vector3 at) { var d = at - SuitChest; hand.Yaw = Yaw(d); hand.Pitch = Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg; }
            void Home() { HoundDrops(); hound.Air = false; houndAt = HoundSpot; houndAt.y = SandAt(houndAt); houndYaw = 180; hound.transform.SetPositionAndRotation(houndAt, Quaternion.Euler(0, 180, 0)); hound.Plant(); Freeze(); hound.Low = 0; }
            void Freeze() { HoundGo(HoundIs.Stalk); houndNext = 99; houndVel = Vector3.zero; }
            Put(By(100, 100), 280); wait = Time.realtimeSinceStartup; while ((!Beyond.Built || !flyAir.Ready) && Time.realtimeSinceStartup - wait < 260) { suitFly.Heat = 0.1f; yield return null; } Note($"ready after {Time.realtimeSinceStartup - wait:0} s"); Check("still asleep from 100 m", houndNow == HoundIs.Sleep); HoundRests();

            Put(By(118, 22), 298); Face(hound.Middle); yield return Go(0.5f); Check("wakes for the suit", houndNow == HoundIs.Wake); yield return Go(1.4f); yield return Still("2452-wakes"); yield return Go(1.2f); Face(hound.Middle); yield return Go(0.3f); Freeze(); yield return Still("2453-awake"); Note("  " + Drawn());
            SuitView(true); Face(hound.Middle); yield return Go(0.3f); yield return Still("2454-from-the-helmet"); SuitView(false);
            { var from = houndAt; float t0 = 0; Freeze(); float slip = 0; var feet = houndAt; while (t0 < 2) { yield return Go(0.05f); t0 += 0.05f; Face(hound.Middle); slip = Mathf.Max(slip, houndAt.y - SandAt(houndAt)); } Check("it walks", Flat(houndAt - from).magnitude > 4, $"{Flat(houndAt - from).magnitude:0.0} m in 2 s"); yield return Still("2455-walking"); }

            // Its guns, its jump, its missiles and a wreck.
            suitHull = 100; Home(); Put(By(118, 24), 0); Face(hound.Middle); yield return Go(0.6f); houndRounds = 9; houndRoundClock = 0.6f; HoundGo(HoundIs.Burst); yield return Go(0.95f); yield return Still("2456-its-guns"); yield return Go(1.4f); Check("standing still gets you hit", suitHull < 97, $"{suitHull:0} left"); float stood = suitHull;
            suitHull = 100; Home(); Put(By(houndYaw, 20), 0); Face(hound.Middle); houndRoundClock = 1; HoundGo(HoundIs.Leap); yield return Go(4, () => hound.Air); yield return Go(0.3f); yield return Still("2457-leaping"); yield return Go(1.4f); Check("the jump lands on you", suitHull < 85, $"{suitHull:0} left, {suitFly.Now}"); yield return Go(1.5f);
            suitHull = 100; Home(); Put(By(houndYaw, 20), 0); Face(hound.Middle); PressGuard(true); yield return Go(0.4f); yield return Still("2458-shield"); SuitView(true); yield return Go(0.1f); yield return Still("2459-shield-helmet"); SuitView(false); houndRoundClock = 1; HoundGo(HoundIs.Leap); yield return Go(5, () => { Face(hound.Middle); return houndNow == HoundIs.Reel || houndNow == HoundIs.Stalk; }); Check("the shield stops the jump", houndNow == HoundIs.Reel && suitHull > 90, $"{houndNow}, {suitHull:0} left"); PressGuard(false);
            suitHull = 100; Home(); Put(By(houndYaw, 20), 0); Face(hound.Middle); houndRoundClock = 1; HoundGo(HoundIs.Leap); yield return Go(5, () => { Face(hound.Middle); if (!hound.Air || hound.Away(SuitChest) > 4.4f) return false; PressStrike(true); PressStrike(false); return true; }); yield return Go(0.25f); Check("a punch in the nose stops it", houndNow == HoundIs.Reel, $"{houndNow}, {suitHull:0} left"); yield return Still("2460-punched");
            suitHull = 100; Home(); Put(By(houndYaw, 40), 0); Face(hound.Middle); houndRounds = 3; houndRoundClock = 0.1f; HoundGo(HoundIs.Volley); yield return Go(1.5f); hand.Pitch = 25; yield return Go(0.2f); yield return Still("2461-missiles"); int up = houndShots.FindAll(s => s.On).Count; yield return Go(6); Check("its missiles find you", up == 3 && suitHull < 90, $"{up} up, {suitHull:0} left");
            suitHull = 100; Home(); Put(By(houndYaw, 40), 0); Face(hound.Middle); houndRounds = 3; houndRoundClock = 0.1f; HoundGo(HoundIs.Volley); yield return Go(1.4f); flareAt = -99; PressGuard(true); PressGuard(false); yield return Go(0.35f); yield return Still("2462-flares"); yield return Go(5, () => { Freeze(); return false; }); Check("flares draw them off", suitHull > 95, $"{suitHull:0} left");
            suitHull = 100; Home(); { var w = NearWreck(90); Put(By(Yaw(houndAt - w.T.position), 26), 0); Face(hound.Middle); HoundGo(HoundIs.Fling); yield return Go(7, () => { Face(hound.Middle); return houndTooth != null; }); yield return Go(0.8f); yield return Still("2463-picks-one-up"); yield return Go(3, () => thrown.Exists(h => h.Flung)); yield return Go(0.35f); yield return Still("2464-throws-it"); bool caught = false; yield return Go(3, () => { if (thrown.Exists(h => h.Flung && (h.T.position - suitFly.Pos).magnitude < 9)) { PressStrike(true); PressStrike(false); } return caught = hefted != null; }); yield return Go(0.5f); Check("you can catch it", caught, $"{suitHull:0} left"); Freeze(); yield return Still("2465-caught"); }

            // The suit's own.
            if (hefted != null) { float hp = houndHp; Freeze(); houndNext = 99; Face(hound.Middle); yield return Go(0.15f); PressStrike(true); PressStrike(false); yield return Go(0.15f); yield return Still("2466-thrown-back"); yield return Go(2.5f, () => houndHp < hp - 50); Check("and send it back", houndHp < hp - 50, $"{hp:0} to {houndHp:0}"); }
            houndHp = HoundWhole; plate[0] = plate[1] = hound.HasPlate(-1) && hound.HasPlate(1) ? PlateWhole : plate[0]; Home();
            { int s = hound.HasPlate(1) ? 1 : -1; Put(By(houndYaw + 90 * s, 3.4f), 0); float t0 = 0; Face(hound.Side(s)); yield return Go(0.2f); PressStrike(true); yield return Go(0.7f, () => { Face(hound.Side(s)); return false; }); yield return Still("2467-torch"); SuitView(true); yield return Go(0.1f); yield return Still("2468-torch-helmet"); SuitView(false); yield return Go(6, () => { t0 += 0.05f; Freeze(); houndVel = Vector3.zero; var want = By(houndYaw + 90 * s, 3.2f); suitFly.Pos = new Vector3(want.x, suitFly.Pos.y, want.z); Face(hound.Side(s)); return !hound.HasPlate(s); }); Check("the Torch takes a plate off", !hound.HasPlate(s), $"{t0:0.0} s, heat {suitFly.Heat:0.00}"); PressStrike(false); yield return Go(0.3f); yield return Still("2469-plate-off"); }
            { Home(); houndHp = HoundWhole; float whole = houndHp + Mathf.Max(plate[0], 0) + Mathf.Max(plate[1], 0); Put(By(houndYaw + 60, 75) + Vector3.up * 30, 0); suitFly.Throw(suitFly.Pos, Vector3.up); Face(hound.Middle); lanceAt = -99; yield return Go(0.4f); FireLance(); yield return Go(0.35f); yield return Still("2470-lance-away"); yield return Go(0.5f); Face(hound.Middle + Vector3.right * 14); yield return Go(0.35f); yield return Still("2471-lance-steering"); yield return Go(6, () => { Freeze(); Face(hound.Middle); return !lanceUp; }); yield return Go(0.1f); yield return Still("2472-lance-hits"); Check("the Lance goes where you look", houndHp + Mathf.Max(plate[0], 0) + Mathf.Max(plate[1], 0) < whole - 150, $"{houndHp:0} of {HoundWhole:0}, plates {plate[0]:0} {plate[1]:0}, came down {hound.Away(lance.position):0.0} m from it after {lanceAge:0.0} s"); }

            // Broken, a step at a time.
            foreach (var (left, name) in new[] { (74f, "2473-dented"), (45f, "2474-no-shoulder"), (28f, "2475-dead-wing"), (12f, "2476-nearly") }) { Home(); foreach (var s in houndShots) if (s.On) HoundShotOff(s); suitHull = left; Put(By(houndYaw + 30, 40), 90); yield return Go(0.5f); Rig.Mode = CameraRig.View.Scope; suitTilt = hand.Pitch = -4; hand.Yaw = 90; yield return Go(0.6f); yield return Still(name); if (left < 20) { SuitView(true); yield return Go(0.3f); yield return Still("2477-nearly-helmet"); SuitView(false); } }
            { Home(); Put(By(houndYaw, 30), 0); SuitWound(200, SuitChest, houndAt); yield return Go(1.6f); Check("beaten, you're home", suitOn && Flat(suitFly.Pos - suitHome).magnitude < 3 && houndNow == HoundIs.Sleep, suitFly.Pos + ", " + houndNow); yield return Go(8, () => suitHull >= 100); Check("and it mends there", suitHull >= 100 && suit.Damage == 0, $"{suitHull:0}"); yield return Still("2478-mended"); }

            // A whole fight, by hands that only know a few things: keep moving, mark it, use the shield late, finish with the Lance.
            {
                HoundAway(); houndGone = -9999; var at0 = HoundSpot + new Vector3(30, 0, 20); at0.y = SandAt(at0); Put(at0, 0); float t = 0; while (hound == null && t < 30) { t += Time.unscaledDeltaTime; suitFly.Heat = 0; yield return null; } if (hound != null) HoundWakesUp(); suitHull = 100; splinters = SplinterMost; lanceAt = -99; float sim = 0, aim = 0, low = 1; int worst = 0;
                Time.captureDeltaTime = 0.05f; while (hound != null && houndNow != HoundIs.Dead && sim < 150 && suitHull > 8)
                {
                    sim += 0.05f; Face(hound.Middle); float far = Flat(hound.Middle - suitFly.Pos).magnitude; hand.Stick = new Vector2(Mathf.Sin(sim * 0.5f) > 0 ? 1 : -1, far > 32 ? 0.6f : far < 16 ? -0.6f : 0); hand.Up = suitFly.Now == SuitFlight.Way.Stand && suitFly.Heat < 0.3f || suitFly.Aloft && suitFly.Pos.y < SandAt(suitFly.Pos) + 5; hand.Down = suitFly.Heat > 0.75f || suitFly.Aloft && suitFly.Pos.y > SandAt(suitFly.Pos) + 12;
                    bool jump = hound.Air || houndNow == HoundIs.Leap && far < 14; if (jump && !guardHeld) PressGuard(true); else if (!jump && guardHeld) PressGuard(false); if (FlareReady >= 1 && houndShots.Exists(s => s.On && s.After == null && (s.T.position - suitFly.Pos).magnitude < 30)) { PressGuard(true); PressGuard(false); }
                    if (!suitAiming && splinters >= 4 && aim <= 0 && suitFly.Heat < 0.7f) { PressSplinters(true); aim = 0.7f; } else if (suitAiming && (aim -= 0.05f) <= 0) { PressSplinters(false); aim = 1; } else if (!suitAiming) aim -= 0.05f; if (LanceReady >= 1 && suitFly.Heat < 0.6f) FireLance(); low = Mathf.Min(low, suitHull / 100); worst = Mathf.Max(worst, SuitStage); yield return null; if ((int)(sim * 20) == 240) { Time.captureDeltaTime = 0; yield return Still("2480-in-the-fight"); Time.captureDeltaTime = 0.05f; }
                }
                Time.captureDeltaTime = 0; PressGuard(false); if (suitAiming) PressSplinters(false); hand.Stick = Vector2.zero; hand.Up = hand.Down = false; Check("a plain fight can be won", hound != null && houndNow == HoundIs.Dead, $"{sim:0} s, it has {houndHp:0}, you have {suitHull:0}, worst {worst}"); Check("and takes a while", sim > 25 && sim < 150, $"{sim:0} s");
                if (hound != null && houndNow == HoundIs.Dead) { Put(By(houndYaw + 70, 14), 0); Face(hound.Middle); yield return Go(0.5f); yield return Still("2481-it-falls"); yield return Go(3); yield return Still("2482-down"); Check("counted", Save.hounds == 1); Note("  " + Drawn()); }
            }

            // In town: a car off the street, over your head and away.
            {
                Car best = null; float least = 1e9f; var mid = new Vector3(560, 0, -200); foreach (var c in Car.All) if (c != null && c != MyCar && c.gameObject.activeInHierarchy && c.Length < 6 && !(c.Spec != null && (c.Spec.Bike || c.Spec.Boat)) && c.transform.position.y < 0.6f && c.transform.position.z > -640) { float d = Flat(c.transform.position - mid).magnitude; if (d < least) { least = d; best = c; } }
                Check("there's a car", best != null); if (best != null)
                {
                    best.Stop(); var at = best.transform.position + best.transform.right * 3; Put(at, 0); wait = Time.realtimeSinceStartup; while (!flyAir.Ready && Time.realtimeSinceStartup - wait < 60) { suitFly.Stand(at, 0); yield return null; } best.Stop(); at = best.transform.position + best.transform.right * 2.8f; Put(at, 0); Face(best.transform.position + Vector3.up); yield return Go(0.15f); best.Stop(); bool can = Liftable(out _, out _); PressStrike(true); PressStrike(false); yield return Go(0.7f); Check("lifts a car", hefted != null, $"liftable {can}, {least:0} m from the middle of town"); yield return Still("2490-car-up"); SuitView(true); yield return Go(0.1f); yield return Still("2491-car-up-helmet"); SuitView(false);
                    if (hefted != null) { hand.Yaw = best.transform.eulerAngles.y; hand.Pitch = 4; yield return Go(0.3f); int was = wrecks.Count; PressStrike(true); PressStrike(false); yield return Go(0.3f); yield return Still("2492-car-away"); yield return Go(5, () => thrown.Count == 0); Check("it comes down", thrown.Count == 0); yield return Go(0.2f); yield return Still("2493-car-down"); Note($"wrecks {was} to {wrecks.Count}, wanted {Save.wanted}"); }
                    yield return Go(1); foreach (var c in Car.All.ToArray()) if (c != null && c != MyCar && c.gameObject.activeInHierarchy && Flat(c.transform.position - suitFly.Pos).magnitude < 60 && c.Speed > 7) { Put(c.transform.position + c.transform.forward * 9, c.transform.eulerAngles.y + 180); yield return Go(2, () => Time.time - stopAt < 0.2f); Note(Time.time - stopAt < 0.4f ? "PASS a car stops against you" : "NOTE that car stopped by itself"); yield return Still("2494-car-stopped"); break; }
                }
            }
            {
                Put(suitHome, suitHomeYaw); yield return Go(0.4f); suitHull = 27; yield return Go(0.1f); Time.timeScale = 0; Rig.Mode = CameraRig.View.Overview; LeaveSuit(); Time.timeScale = 1; if (suit != null) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; You.Place(suitHome + new Vector3(12, 0, 0), 0); Rig.Focus = suit.transform.position + Vector3.up * 1.15f; Rig.Yaw = suitHomeYaw + 200; Rig.Pitch = 5; Rig.Distance = 3.6f; Rig.Snap(); yield return snap("2495-broken-close", 1); Check("it stays broken when you step out", suit.Damage == 3); suitHull = 100; WearSuit(); yield return Go(0.3f); }
            }
            LeaveSuit(); Check("out of it with nothing left over", !suitOn && thrown.Count == 0 && hefted == null && flares.Count == 0 && lance == null); suitHands = null; Save.wanted = 0; Note("memory " + PerfLog.UsedGb.ToString("0.00") + " GB"); Note($"stood still under its guns: {100 - stood:0} lost"); Note(failed == 0 ? "ALL PASS" : failed + " FAILED");
        }
    }
}

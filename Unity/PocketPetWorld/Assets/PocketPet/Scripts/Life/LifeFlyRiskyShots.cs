using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tour "flyrisky" (shots 1400-1449): the load off the Halcones' boat and the radar, the police helicopter
    /// behind you and losing it, being shot at, the big bridges flown through, jumping out over the city and over
    /// the sea, and the seat beside your partner. flyrisky-report.txt has the numbers.
    public partial class Life
    {
        IEnumerator FlyRiskyShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "flyrisky-report.txt"), log.ToString()); }
            using var draws = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Draw Calls Count");
            Hud.CloseModal(); You.ResetAll(); if (InCar) ExitCar(); SetSpeed(1); Save.wanted = 0; Save.heat = 0; Save.money = Mathf.Max(Save.money, 12000000); Save.day = 26; Save.minute = 21 * 60; Save.dealOn = true; Save.cartel = true; Rig.Bounds = Town.CamBounds;
            You.Place(Town.FieldStand, 0); BuyBiz("eastgate"); Hud.CloseModal(); FieldTick(); for (int i = 0; i < 5; i++) yield return null;
            Vector2 hand = Vector2.zero; flyStick = () => hand; float Tick() => Mathf.Min(Time.deltaTime, 0.12f);
            void Hold(float yaw, float high) { hand.x = Mathf.Clamp(Mathf.DeltaAngle(flyer.Yaw, yaw) / 25, -1, 1); hand.y = Mathf.Clamp((high - flyer.Pos.y) / 14, -0.7f, 0.6f); }
            void Put(Vector3 at, float yaw, float v = 50) { flyer.Pos = at; flyer.Yaw = yaw; flyer.V = v; flyer.Lever = flyer.Power = 0.7f; flyer.Gamma = flyer.Pitch = flyer.Bank = 0; flyer.OnGround = false; flyer.FlapSetting = 0; flyAloft = 30; flyCamYaw = yaw; flyWas = at; underKey = 0; flyAir.Follow(at, flyer.Velocity); }
            IEnumerator Ready() { float until = Time.realtimeSinceStartup + 60; var stay = flyer.Pos; while (InPlane && (!flyAir.Ready || until - Time.realtimeSinceStartup > 58) && Time.realtimeSinceStartup < until) { flyer.Pos = stay; yield return null; } }
            IEnumerator Look(Func<Vector3> who, string name, Vector3 off)
            {
                bool ui = flyUi != null && flyUi.gameObject.activeSelf; if (flyUi != null) flyUi.gameObject.SetActive(false); float scale = Time.timeScale; Time.timeScale = 0.01f; flyWatch = () => { var c = Rig.Cam.transform; c.position = who() + off; c.LookAt(who()); };
                for (int i = 0; i < 2; i++) yield return null; yield return snap(name, 0); flyWatch = null; Time.timeScale = scale; if (flyUi != null) flyUi.gameObject.SetActive(ui);
            }
            IEnumerator Again(int hour) { float w = Time.realtimeSinceStartup; while (InPlane && (flyCrashed || flyBail) && Time.realtimeSinceStartup - w < 90) yield return null; if (InPlane) LeavePlane(); Hud.CloseModal(); Save.wanted = 0; Save.day = Mathf.Max(Save.day, Save.planeBackDay); Save.minute = hour * 60; if (planeOut) planeOut = false; ApplyField(); You.ResetAll(); You.Place(fieldPark + Quaternion.Euler(0, fieldParkYaw, 0) * Vector3.left * 2.8f, 0); FieldTick(); yield return null; }

            // Tour "flybridges": only the bridges.
            bool only = OnlyShots == "flybridges";
            if (!only)
            {
                // The run: low to the boat, the hook, too high on the way home.
                int g = HalconesGood(), stock = g >= 0 ? Save.dealStock[g] : 0; StartHalconesRun(); Note($"run: in plane {InPlane}, good {g}, boat {runBoat != null}, kind {flyJob?.Kind}"); float t0 = Time.realtimeSinceStartup; while (InPlane && !Beyond.Built && Time.realtimeSinceStartup - t0 < 240) yield return null;
                if (flyJob != null && runBoat != null)
                {
                    Put(runBoatAt + new Vector3(-520, 34, 0), 90); yield return Ready(); yield return snap("1400-out-to-the-boat", 0); yield return Look(() => runBoat.position + Vector3.up * 1.5f, "1401-boat", new Vector3(7, 3.4f, 9));
                    float c = 0; bool close = false; while (InPlane && !flyCrashed && !flyJob.Stops[0].Done && c < 40) { c += Tick(); var to = runBoatAt - flyer.Pos; Hold(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, Mathf.Lerp(14, 34, to.magnitude / 400)); if (!close && Flat(to).magnitude < 110) { close = true; yield return snap("1402-low-over-the-water", 0); } yield return null; }
                    Note($"hook: done {flyJob?.Stops[0].Done} after {c:0} s at height {flyer?.Pos.y:0.0}, crashed {flyCrashed} {flyWhy}, radar {flyRadar:0.00}"); for (int i = 0; i < 8; i++) { Hold(90, 40); yield return null; } yield return snap("1403-hooked", 0); yield return Look(() => flyer.Pos + Vector3.down * 2, "1404-load-swinging", new Vector3(11, 1, 4));
                    c = 0; while (InPlane && !flyCrashed && c < 7) { c += Tick(); Hold(90, 40); yield return null; } Note($"load aboard {runBag == null}, radar low {flyRadar:0.00}, wanted {Save.wanted}");
                    c = 0; Put(new Vector3(1100, 150, -1000), 90); while (InPlane && !flyCrashed && Save.wanted == 0 && c < 25) { c += Tick(); Hold(90, 170); yield return null; } Note($"too high: seen after {c:0.0} s, wanted {Save.wanted}"); yield return snap("1405-on-the-radar", 0); yield return Chase("1406", 3);
                    Save.wanted = 0; if (InPlane && !flyCrashed && flyJob != null) { flyer.Park(Strips()[0].Aim(0), 0); c = 0; while (flyJob != null && c < 4) { c += Tick(); hand = Vector2.zero; flyer.Lever = 0; yield return null; } Note($"home: stock {stock} -> {Save.dealStock[g]}, job over {flyJob == null}"); yield return snap("1409-home-with-it", 0.5f); }
                }
                // The helicopter: what it does over the next half minute, whether it keeps up and keeps out of the houses.
                IEnumerator Chase(string name, int stars)
                {
                    Save.wanted = stars; lostFor = 0; float c = 0, near = 9999, low = 9999, saw = 0, all = 0; int inside = 0; bool one = false, two = false; float yaw = flyer.Yaw, high = Mathf.Max(flyer.Pos.y, 90);
                    while (InPlane && !flyCrashed && c < 34 && Save.wanted > 0)
                    {
                        float dt = Tick(); c += dt; Hold(yaw + (c > 18 ? 60 : 0), high); if (heli != null) { all += dt; float far = (heli.position - flyer.Pos).magnitude; near = Mathf.Min(near, far); low = Mathf.Min(low, heli.position.y - FlyFloor(heli.position)); if (heliSees) saw += dt; if (flyAir.Hit(heli.position)) inside++; if (!one && far < 95) { one = true; flyLook = 180; flyLooked = Time.time + 60; flyCamYaw = flyer.Yaw; yield return snap(name + "-helicopter-behind", 0); flyLook = 0; flyLooked = 0; yield return Look(() => heli.position, name + "-helicopter", heli.right * 9 + heli.forward * 9 + Vector3.up * 1.5f); } if (!two && c > 25) { two = true; yield return snap(name + "-turning", 0); } }
                        yield return null;
                    }
                    Note($"chase {name}: helicopter {heli != null}, nearest {near:0}, now {(heli != null && flyer != null ? (heli.position - flyer.Pos).magnitude : -1):0}, lowest {low:0}, in walls {inside} frames, sees {saw:0} of {all:0} s, hurt {flyHurt:0.00}, wanted {Save.wanted}, crashed {flyCrashed} {flyWhy}");
                }

                // By day over the city, then hidden behind it.
                yield return Again(16); BoardPlane(); if (InPlane) { Put(new Vector3(1100, 215, 260), 270); yield return Ready(); yield return Chase("1410", 3); if (InPlane && !flyCrashed) { flyHurt = 0.6f; HurtSmoke(); float c = 0; while (c < 3 && InPlane) { c += Tick(); Hold(flyer.Yaw, 140); yield return null; } yield return Look(() => flyer.Pos + Vector3.up, "1412-smoking", new Vector3(8, 2.5f, 9)); Note($"hurt 0.6: lever {flyer.Lever:0.00}"); if (hurtSmoke != null) Destroy(hurtSmoke.gameObject); hurtSmoke = null; flyHurt = 0; } }
                Save.wanted = 0; for (int i = 0; i < 3; i++) yield return null;

            }

            // Bridges.
            if (!InPlane || flyCrashed) { yield return Again(12); BoardPlane(); } Save.minute = 12 * 60; Save.bridgeDay = -1; const float w0 = PocketPet.Town.RiverW, e0 = PocketPet.Town.RiverE;
            // Would the whole plane fit through here, a little high or low as well?
            bool Fits(Vector3 at, Quaternion way) { foreach (var e in flySky.Reach) foreach (float up in new[] { -0.4f, 0.4f }) if (flyAir.Hit(at + way * Slim(e) + Vector3.up * up)) return false; return true; }
            // Through one bridge at this spot: the line a careful pilot would pick, from as far back as it's clear.
            IEnumerator Through(string name, Vector3 spot, float yaw, float after, params float[] heights)
            {
                if (!InPlane || flyCrashed) { yield return Again(12); BoardPlane(); }
                var way = Quaternion.Euler(0, yaw, 0); Put(new Vector3(spot.x, 200, spot.z), yaw, 42); yield return Ready();      // wait well above it, not inside it
                if (flyCrashed || !InPlane) { Note($"{name}: crashed before the start, {flyWhy}"); yield break; }
                float best = 0, side = 0, high = heights[0];
                foreach (float h in heights) for (int i = 0; i < 15; i++)
                {
                    float x = (i % 2 == 0 ? 1 : -1) * ((i + 1) / 2), back = 0; bool free = true; Vector3 At(float d) { var a = spot + way * new Vector3(x, 0, d); a.y = h; return a; }
                    for (float d = 0; d <= after && free; d += 1) free = Fits(At(d), way);
                    while (free && back < 160 && Fits(At(-back - 1), way)) back++;
                    if (free && back > best + 10) { best = back; side = x; high = h; }
                }
                Note($"{name}: at {spot}, clear for {best:0} m before it at {high:0.0} m up, {side:0} m to the side"); if (best < 25) yield break;
                var from = spot + way * new Vector3(side, 0, 6 - best); from.y = high; float run = best + after - 8; Put(from, yaw, 42); yield return null;
                int cash = Save.money, n = Save.bridges.Count; float c = 0, far = 0, lowest = 999, top = 0; bool pic = false;
                while (InPlane && !flyCrashed && far < run && c < 20)
                {
                    c += Tick(); far = Flat(flyer.Pos - from).magnitude; Hold(yaw, high); lowest = Mathf.Min(lowest, flyer.Pos.y); top = Mathf.Max(top, flyer.Pos.y); if (!pic && far > best * 0.5f) { pic = true; yield return snap(name + "-coming", 0); }
                    if (bridgeUi != null && bridgeUntil - Time.time > 1.6f) { yield return null; yield return snap(name + "-paid", 0); bridgeUntil = Time.time + 1.4f; }
                    yield return null;
                }
                // Out the other side and up, so the next one starts from the air.
                Note($"{name}: bridges {n} -> {Save.bridges.Count}, paid {Save.money - cash}, height {lowest:0.0} to {top:0.0} m, crashed {flyCrashed} {flyWhy} at {flyer?.Pos}");
            }
            float midX = (w0 + e0) / 2;
            yield return Through("1420-bay-bridge", new Vector3(w0 + 30, 0, PocketPet.Town.BridgeZ), 90, 70, 15, 14, 16);
            yield return Through("1422-under-the-deck", new Vector3(midX, 0, PocketPet.Town.BridgeZ + 169), 180, 30, 1.5f, 1, 2);
            var skyDeck = Vector3.zero; for (float z = -330; z > -540 && skyDeck == Vector3.zero; z -= 2) { float deck = Town.DeckAbove(midX, z, 1.5f, 0.5f); if (deck < 9000) { Note($"deck over the river at z {z:0}, {deck:0.0} m up"); if (deck > 9) skyDeck = new Vector3(midX, 0, z); } }
            if (skyDeck != Vector3.zero) yield return Through("1424-high-deck", skyDeck, 180, 30, 5, 4, 3, 6, 2);
            yield return Through("1426-coast-arches", new Vector3(midX, 0, PocketPet.Town.CoastZ), 90, 60, 4, 3.5f, 3, 4.5f);

            if (only) { yield return Again(12); flyStick = null; Note("done"); yield break; }

            // Out of the door over the city, and again over the sea.
            for (int k = 0; k < 2; k++)
            {
                if (!InPlane || flyCrashed) { yield return Again(12); BoardPlane(); } if (!InPlane) { Note("no plane for the jump"); break; }
                Put(k == 0 ? new Vector3(300, 520, 40) : new Vector3(400, 420, -1000), 90); yield return Ready(); hand = Vector2.zero; for (int i = 0; i < 3; i++) yield return null; Note($"can jump {CanBail}, button {bailButton != null && bailButton.gameObject.activeSelf}"); if (k == 0) yield return snap("1430-ready-to-jump", 0); int bills = Save.billsDue; BailTap(); bool armed = !flyBail; BailTap(); Note($"first tap waits {armed}, out {flyBail}");
                float c = 0, top = 0; bool falling = false, open = false, low = false; while (InPlane && flyBail && c < 140)
                {
                    c += Tick(); top = Mathf.Max(top, -chuteV.y); float high = chutePos.y - FlyFloor(chutePos); hand = chuteOpen ? new Vector2(high > 90 ? 0.35f : 0, high < 14 ? -1 : 0) : new Vector2(0, 0.3f);
                    if (!falling && c > 4) { falling = true; yield return snap($"143{1 + k * 5}-falling", 0); } if (k == 0 && !chuteOpen && high < 330 && falling) OpenChute();
                    if (!open && chuteFull >= 1) { open = true; yield return snap($"143{2 + k * 5}-canopy", 0); yield return Look(() => chutePos + Vector3.up * 3.5f, $"143{3 + k * 5}-canopy-close", new Vector3(6, 1.5f, 9)); Note($"open at {high:0} m, down {-chuteV.y:0.0} m/s"); } if (!low && open && high < 22) { low = true; yield return snap($"143{4 + k * 5}-coming-down", 0); }
                    if (c > 139) Note($"still up at {chutePos}"); yield return null;
                }
                Note($"jump {k}: {c:0} s, fastest {top:0} m/s, stands at {You.transform.position}, walkable {Town.Walkable(You.transform.position)}, in plane {InPlane}, bills +{Save.billsDue - bills}, plane back day {Save.planeBackDay} (today {Save.day}), empty plane down {ghostDown}"); yield return snap($"144{k}-landed", 1.5f); if (InPlane) { flyBail = false; LeavePlane(true); }
            }
            yield return Again(12);

            // Your partner's plane, fed the lines the network would bring, and the seat beside them.
            Heard("H|Jess|Casual2_Female|2|4|3|1|0|0|1|1"); var at0 = fieldPark + new Vector3(0, 0, 26); float a0 = 0; string Line(Vector3 p, float yaw, float pitch, float bank, float rpm) => "S|town|0|0|0|0|1|idle|0|0|1|300|" + F(p.x) + "|" + F(p.z) + "|" + F(yaw) + "|" + F(p.y) + "|" + F(pitch) + "|" + F(bank) + "|" + F(rpm);
            Heard(Line(at0, 90, 0, 0, 900)); You.Place(at0 + new Vector3(-3, 0, -4), 40); for (int i = 0; i < 15; i++) { Heard(Line(at0, 90, 0, 0, 900)); MatePlaneTick(0.05f); yield return null; }
            Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = at0 + Vector3.up; Rig.Yaw = 300; Rig.Pitch = 14; Rig.Distance = 13; Note($"their plane {matePlane != null}, pilot {matePilot != null}, button {rideButton != null && rideButton.gameObject.activeSelf}"); yield return snap("1445-their-plane", 1.5f); Heard(Line(at0, 90, 0, 0, 900)); RideWithMate(); Note($"riding {flyRide}");
            for (int s = 0; s < 260 && flyRide; s++) { a0 += 0.1f; float ang = a0 * 7; var p = new Vector3(1100, 170, 200) + Quaternion.Euler(0, ang, 0) * Vector3.forward * 400; Heard(Line(p, ang + 90, 2, 14, 2350)); for (int i = 0; i < 2; i++) { MatePlaneTick(0.05f); yield return null; } if (s == 60) yield return snap("1446-riding", 0); if (s == 90) { flyCockpit = true; mateSky.Close(true); mateBeside.gameObject.SetActive(false); MatePlaneTick(0.05f); yield return snap("1447-from-the-seat", 0); flyCockpit = false; mateSky.Close(false); mateBeside.gameObject.SetActive(true); } if (s == 140) break; }
            Note($"state while riding: {StateLine()}"); if (flyRide) { RideOver(); } Note($"out at {You.transform.position}, riding {flyRide}, far clip {Rig.Cam.farClipPlane:0}"); yield return snap("1448-out", 1.5f);
            Heard("S|town|0|0|0|0|1|idle|0|0|1|400|0|0|0|0|0|0|0"); You.Place(fieldPark + new Vector3(-3, 0, 0), 0); BoardPlane(); if (InPlane) { for (int i = 0; i < 6; i++) { MatePlaneTick(0.05f); yield return null; } flyLook = 150; flyLooked = Time.time + 60; Note($"beside me {mateBeside != null}, can't jump with them {!CanBail}, line {StateLine()}"); yield return snap("1449-beside-me", 1); flyLook = 0; flyLooked = 0; LeavePlane(); }
            DropMate(); flyStick = null; Note("done");
        }
    }
}

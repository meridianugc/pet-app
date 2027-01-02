using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The second half of Act 2: the tower fire, the freight train, the bus over the edge, the second suit, and the first
    /// of Dray's machines.
    public partial class Life
    {
        // ---------- 10. Twenty-five floors ----------

        const int FireTower = 3; const float FireTime = 230;

        IEnumerator TheFire()
        {
            var tower = Town.HighRises[FireTower]; if (tower == null) yield break; float roof = PocketPet.Town.TowerHeight + 1.25f; Vector3 On_(float f, float px, float pz) { var p = Town.OnTower(FireTower, 1, px, pz); p.y = (f - 1) * Facade.Storey; return p; }
            yield return Suited(); yield return Outside(); yield return WSay(Dispatch, "All units, structure fire, Kestrel Building, Skyline Downtown. Twenty-first floor and climbing. The ladder reaches nine."); yield return WSay(Ines, "That's twelve floors nobody can get to."); yield return WSay(Me, "Somebody can.");
            // The fire is on four floors of the front. It keeps burning until everybody's out.
            for (int i = 0; i < 7; i++) { float f = 20.4f + i % 4; Flames.Burn(On_(f, 4 + i * 3.4f, -0.35f), 1.7f + i % 3 * 0.5f, 600, false, WingRoot); }
            Flames.Burn(On_(24.6f, 9, -0.3f), 2.6f, 600, true, WingRoot); Flames.Burn(On_(24.8f, 21, -0.3f), 2.6f, 600, true, WingRoot);
            OpenSpot(tower.Stand + Vector3.back * 9, 0, 26, 2.2f, out var street); foreach (var (kit, side) in new[] { ("firetruck", -1), ("ambulance", 1) }) if (OpenSpot(street + Vector3.right * side * 11, 0, 9, 1.4f, out var spot)) Catalog.Spawn(WingRoot, new[] { kit }, spot, 90, new Vector3(kit == "firetruck" ? 2.6f : 2.2f, 0, kit == "firetruck" ? 7.6f : 5.6f));
            var up = new List<Avatar>(); for (int i = 0; i < 3; i++) { var at = On_(1, 5 + i * 9, 2.2f); at.y = roof; var a = Passerby(i + (i == 2 ? 2 : 0), at, 180); up.Add(a); }
            var cradle = Cradle(On_(18.5f, 25.5f, 0) + Vector3.back * 1.0f, out var cleaner); float left = FireTime, slip = 0; int saved = 0; bool snapped = false, told = false;
            yield return FlyTo("fire", "The Kestrel Building, the burning one", new Vector3(tower.Foot.center.x, roof, tower.Foot.yMin), 70); Aside(Engine9, "Whoever you are up there: we've got people on the roof and no way to them."); 
            while (saved < 3 && !WingLost)
            {
                left -= Time.deltaTime; GoalBar(left / FireTime, left < 50 ? Hud.Coral : Hud.Gold); if (left <= 0) { wingLost = "Engine 9 got a line up the stairs. They're all right. But it should have been you."; break; }
                Avatar near = null; float least = 1e9f; foreach (var a in up) if (a != null && a != wingHeld && a.transform.position.y > 60) { float d = (a.transform.position - suitFly.Pos).magnitude; if (d < least) { least = d; near = a; } }
                if (wingHeld == null) { if (chipText.text != "Get them off the roof") Goal("fire", "Get them off the roof"); goalAt = near != null ? near.transform.position + Vector3.up : (Vector3?)null; if (suitOn && near != null && least < 2.7f && suitFly.Speed < 8) { Take(near); if (!told) { told = true; Aside(Ines, "Slowly. They don't have a helmet."); } } }
                else { if (chipText.text != "Down to the street, gently") Goal("hospital", "Down to the street, gently"); goalAt = street; if (suitOn && suitFly.Now == SuitFlight.Way.Stand && suitFly.Pos.y < 8 && Flat(suitFly.Pos - street).magnitude < 24) { PutPerson(suitFly.Pos + Quaternion.Euler(0, suitYaw, 0) * Vector3.forward * 1.3f); saved++; Sfx("jingle_skill", 0.2f); Aside(saved == 1 ? Me : Engine9, saved == 1 ? "Walk that way. Don't look up." : "That's " + saved + "! Keep them coming!"); } }
                // Standing in the flames heats the cell.
                if (suitOn && suitFly.Pos.z > tower.Foot.yMin - 5 && suitFly.Pos.y > 74 && suitFly.Pos.y < roof - 3 && suitFly.Pos.x > tower.Foot.xMin - 3 && suitFly.Pos.x < tower.Foot.xMax + 3) suitFly.Add(Time.deltaTime * 0.06f); yield return null;
            }
            if (WingLost) yield break; GoalBar(-1, default);
            // The window cleaner's cradle: one cable goes, and it starts down the front of the building.
            snapped = true; PlayClip(CarSound.Any("crash"), 0.7f); Aside(Engine9, "The cradle! There's a cleaner on the cradle, the cable's going!"); Goal("warning", "Get under the cradle and hold it up"); float drop = 0; bool held = false; float y0 = cradle.position.y;
            while (!WingLost)
            {
                float dt = Mathf.Min(Time.deltaTime, 0.1f); goalAt = cradle.position + Vector3.down * 1.6f; if (!held)
                {
                    drop = Mathf.MoveTowards(drop, 3.4f, dt * 0.35f); cradle.position += Vector3.down * drop * dt; slip += dt; cradle.rotation = Quaternion.Euler(0, 0, Mathf.Sin(slip * 1.7f) * 5 + 7); if (Random_(0.06f)) Bullets.Burst(cradle.position + Vector3.forward * 0.7f, Vector3.back, Vector3.down, Bullets.Kind.Metal, 1);
                    var d = cradle.position - suitFly.Pos; if (suitOn && Flat(d).magnitude < 2.8f && d.y > 0.6f && d.y < 5.5f && suitFly.Now != SuitFlight.Way.Cruise) { held = true; PlayClip(CarSound.Any("thud"), 0.9f); Haptics.Hit(0.9f); suitFly.Vel = Vector3.zero; Goal("shield", "You've got it. Set it down on the street"); Aside(Me, "I've got you. Sit down and hold the rail."); }
                    if (cradle.position.y < 6) wingLost = "It hit the awning and stopped, and the cleaner's fine. You're not. Faster.";
                }
                else
                {
                    if (!suitOn || suitFly.Stagger > 0) { held = false; suitLifts = false; continue; } suitLifts = true; suitFly.Vel = new Vector3(Mathf.Clamp(suitFly.Vel.x, -6, 6), Mathf.Clamp(suitFly.Vel.y, -5, 3), Mathf.Clamp(suitFly.Vel.z, -6, 6)); cradle.position = suitFly.Pos + Vector3.up * 2.5f + suitFly.Vel * dt; cradle.rotation = Quaternion.Slerp(cradle.rotation, Quaternion.identity, dt * 4); goalAt = street;
                    if (suitFly.Now == SuitFlight.Way.Stand && suitFly.Pos.y < 8) break;
                }
                yield return null;
            }
            suitLifts = false; if (WingLost) yield break; goalAt = null; var set = suitFly.Pos + Quaternion.Euler(0, suitYaw, 0) * Vector3.forward * 1.9f; cradle.SetPositionAndRotation(OnGround(set) + Vector3.up * 0.1f, Quaternion.Euler(0, suitYaw, 0)); if (cleaner != null) cleaner.Play("victory", true, true); Sfx("impactPlate_heavy_001", 0.8f);
            yield return WSay(Engine9, "Twenty years I've done this. I've never seen anybody get off that roof."); yield return WSay(Engine9, "Who are you?"); yield return WSay(Ines, "Don't answer that. Come home."); if (snapped) yield return PitWait(0.5f);
        }

        /// A window cleaner's cradle: a plank floor in a rail, two winches, a bucket, and somebody holding on.
        Transform Cradle(Vector3 at, out Avatar cleaner)
        {
            var t = new GameObject("Cradle").transform; t.SetParent(WingRoot, false); t.position = at; var k = new Kit { Chart = true }; Material steel = Shapes.Mat(Shapes.Hex("#B9BDC4"), 0.55f), floor = Shapes.Mat(Shapes.Hex("#6E7178"), 0.3f), red = Shapes.Mat(Shapes.Hex("#C4501B"), 0.45f), blue = Shapes.Mat(Shapes.Hex("#2F6FB0"), 0.4f), rope = Shapes.Mat(Shapes.Hex("#2A2D33"), 0.2f);
            k.Box(floor, V3(0, 0, 0), V3(3.4f, 0.08f, 0.95f), 0, 0.5f, true, true); for (int i = 0; i < 9; i++) k.Box(rope, V3(-1.6f + i * 0.4f, 0.045f, 0), V3(0.02f, 0.012f, 0.92f));
            foreach (int e in new[] { -1, 1 })
            {
                foreach (float y in new[] { 0.14f, 0.58f, 1.04f }) k.Tube(steel, V3(-1.7f, y, e * 0.46f), V3(1.7f, y, e * 0.46f), y > 1 ? 0.028f : 0.02f, 7); foreach (float y in new[] { 0.58f, 1.04f }) k.Tube(steel, V3(e * 1.7f, y, -0.46f), V3(e * 1.7f, y, 0.46f), 0.024f, 7);
                for (int i = 0; i < 5; i++) k.Tube(steel, V3(-1.7f + i * 0.85f, 0, e * 0.46f), V3(-1.7f + i * 0.85f, 1.05f, e * 0.46f), 0.02f, 6); k.Box(red, V3(e * 1.42f, 0.62f, 0), V3(0.3f, 0.42f, 0.3f)); k.Cyl(steel, V3(e * 1.42f, 0.84f, 0), 0.07f, 0.34f, 10); k.Tube(rope, V3(e * 1.42f, 1.1f, 0), V3(e * 1.42f + e * 0.25f, 3.1f + e * 0.4f, 0.05f), 0.011f, 5, false);
            }
            k.Cyl(blue, V3(0.75f, 0.04f, 0.2f), 0.13f, 0.27f, 14, true, 0.5f, 0.16f); k.Tube(steel, V3(-0.95f, 0.05f, 0.3f), V3(-0.6f, 1.35f, 0.34f), 0.012f, 5); k.Box(rope, V3(-0.59f, 1.37f, 0.34f), V3(0.42f, 0.04f, 0.03f)); k.Build(t, "Cradle");
            cleaner = Passerby(4, at, 180); cleaner.transform.SetParent(t, true); cleaner.transform.localPosition = V3(-0.1f, 0.05f, 0); cleaner.transform.localRotation = Quaternion.Euler(0, 180, 0); return t;
        }

        // ---------- 11. The name ----------

        /// 0 the freight minds itself, 1 it has no brakes, 2 you're holding it.
        int railRush;

        IEnumerator TheName()
        {
            yield return Suited(); yield return Outside(); yield return WSay(Dispatch, "Maple and Western, the nine-forty has lost its air. No brakes. It's nine cars and it's coming downhill."); yield return WSay(Ines, "There's a crossing on Cargo Road.");
            float cross = PocketPet.Town.RailCrossX, z = PocketPet.Town.RailZ; railRush = 1; var bus = Catalog.Spawn(WingRoot, new[] { "bl-bus" }, new Vector3(cross, 0.12f, z + 0.6f), 0, new Vector3(2.6f, 0, 9.8f)); Flames.Burn(new Vector3(cross, 1.6f, z + 5.3f), 0.5f, 900, true, bus.transform);
            for (int i = 0; i < 5; i++) if (OpenSpot(new Vector3(cross + 8 + i * 1.6f, 0, z + 13 + i % 2 * 2), 0, 12, 0.5f, out var at)) Turn(Passerby(i + 1, at, 180), bus.transform.position);
            if (railRuns && RailReady) TrainEnds(); railWait = 9999; yield return FlyTo("locomotive", "The line, east of the crossing", new Vector3(cross + 330, 14, z), 90, () => RailReady); if (WingLost) yield break;
            TrainComes(); railV = 25; RailBlow("train_horn"); yield return WSay(Ines, "Bus on the crossing, engine's dead. Eighteen seconds. Get in front of it."); Goal("locomotive", "Get in front of the train and hold it"); bool held = false; float heat = 0, blow = 3;
            while (!WingLost && railRuns && railV > 0.05f)
            {
                float dt = Mathf.Min(Time.deltaTime, 0.1f), nose = railNose; goalAt = new Vector3(nose - 2, 2, z); GoalBar(Mathf.Clamp01((nose - cross - 6) / 300), nose - cross < 90 ? Hud.Coral : Hud.Gold); if ((blow -= dt) < 0) { blow = 4; RailBlow("train_toot"); }
                if (nose < cross + 4) { wingLost = "It went through. They'd all got off, thank God. The bus hadn't. Again, and be there first."; RailBlow("train_horn"); Flames.Blast(new Vector3(cross, 1, z), 1.6f, 0); Destroy(bus); break; }
                var p = suitFly.Pos; if (!held && suitOn && !suitFly.Locked && Mathf.Abs(p.z - z) < 4.2f && p.y < 6.5f && p.x > nose - 8 && p.x < nose + 3) { held = true; railRush = 2; suitPinned = true; flyShake = 1.2f; PlayClip(CarSound.Any("crash"), 1); Haptics.Hit(1); Goal("locomotive", "Push the stick into it"); }
                if (held)
                {
                    if (!suitOn) { railRush = 1; held = suitPinned = false; continue; } suitFly.Stand(new Vector3(railNose - railV * dt - 0.95f, PocketPet.Town.RailTop, z), 90); suitYaw = Mathf.MoveTowardsAngle(suitYaw, 90, dt * 200); suitFly.Thrust = Mathf.MoveTowards(suitFly.Thrust, suitPush ? 1 : 0.4f, dt * 4); heat += dt * (suitPush ? 0.05f : 0); suitFly.Heat = Mathf.Clamp(0.25f + heat, 0, 0.97f); flyShake = Mathf.Max(flyShake, 0.12f + railV * 0.018f);
                    if ((suitDustClock -= dt) < 0) { suitDustClock = 0.06f; var foot = suitFly.Pos; SuitPuffs(foot, false, 2, 0.8f, 3); Bullets.Burst(foot + Vector3.forward * (Random_(0.5f) ? 0.72f : -0.72f) + Vector3.up * 0.1f, Vector3.left + Vector3.up * 0.4f, Vector3.left * railV * 0.5f, Bullets.Kind.Metal, 1.6f); }
                }
                yield return null;
            }
            suitPinned = false; GoalBar(-1, default); if (WingLost) { railRush = 0; TrainEnds(); yield break; } railRush = 3; goalAt = null; suitFly.Vel = Vector3.zero; float gap = railNose - cross - 1.3f; AirSounds.Under("hiss", 0.8f); yield return PitWait(1.2f);
            Hud.Say(gap < 40 ? "It stopped " + Mathf.RoundToInt(gap * 3.28f) + " feet from the bus." : "Nine cars, standing still.", Hud.Gold, 3); yield return PitWait(2.4f); yield return LandAt("busts-in-silhouette", "They're all looking at you. Go and see if they're all right", bus.transform.position + new Vector3(9, 0, 10), 14); if (WingLost) yield break;
            var kid = new Who { Id = "kid", Name = "Girl from the bus", Model = "Casual3_Female", Color = "#F28AB2", Voice = 1, Pitch = 1.25f, Rate = 1.1f }; yield return WSay(kid, "Your back's on fire."); yield return WSay(Me, "It's salt. It just looks like fire.");
            yield return Choose("The crossing", "Forty phones are pointing at you. The girl from the bus hasn't blinked yet.", ("Kneel and shake her hand", "handshake", "She's the only one not filming"), ("Wave, and go", "waving-hand", "Up is always an exit"), ("Say nothing at all", "zipper-mouth-face", "Let them wonder")); Remember(new[] { "hand", "wave", "quietname" }[Mathf.Clamp(chose, 0, 2)]);
            yield return WSay(kid, chose == 0 ? "It's warm! The saltfire's warm!" : chose == 1 ? "Bye, Saltfire!" : "That's the saltfire one. From the tower."); yield return FlyTo("airplane-departure", "Up and away", suitFly.Pos + Vector3.up * 70, 34); yield return WSay(Ines, "It's on the radio already. They're calling you Saltfire."); yield return WSay(Me, "It could have been worse."); yield return WSay(Ines, "Somebody else heard it on the radio too. I'd think about that, if I were you.");
        }

        // ---------- 12. The bridge ----------

        /// The highest road in town with a long way down beside it, and which way is off.
        bool HighEdge(out Vector3 edge, out Vector3 off)
        {
            edge = off = Vector3.zero; float best = 0; float H(float x, float z) => PocketPet.Town.GroundY(x, z, 400);
            for (float x = -80; x <= 240; x += 4) for (float z = 160; z <= 440; z += 4)
            {
                float h = H(x, z); if (h < 11 || h < best + 0.4f) continue;
                for (int i = 0; i < 8; i++)
                {
                    var d = Quaternion.Euler(0, i * 45, 0) * Vector3.forward; float w = 0; while (w < 14 && Mathf.Abs(H(x + d.x * w, z + d.z * w) - h) < 0.8f) w += 0.5f; if (w >= 14 || w < 1) continue;
                    bool clear = true; for (float q = 1; q <= 14 && clear; q += 1.5f) clear = H(x + d.x * (w + q), z + d.z * (w + q)) < h - 8; if (!clear) continue; best = h; edge = new Vector3(x + d.x * w, h, z + d.z * w); off = d; break;
                }
            }
            return best > 0;
        }

        IEnumerator TheBridge()
        {
            if (!HighEdge(out var edge, out var off)) { Debug.LogError("[PocketPet] No high road for the bus."); yield break; } yield return Suited(); yield return Outside();
            yield return WSay(Dispatch, "Bus through the barrier, top deck of the interchange. It's hanging. I say again, it's hanging."); yield return WSay(Me, "How many on it?"); yield return WSay(Dispatch, "Twenty-three."); float p = 0, slipped = 0; bool under = false; int off_ = 0; float outAt = 0;
            var bus = Catalog.Spawn(WingRoot, new[] { "bl-bus" }, edge, 0, new Vector3(2.6f, 0, 9.8f)).transform; for (int i = 0; i < 6; i++) { var a = edge + Right(off) * (i - 2.5f) * 1.1f; Bullets.Burst(a, Vector3.up, Vector3.down, Bullets.Kind.Stone, 1); }
            void Pose() { float a = Mathf.Lerp(37, 0, Mathf.Clamp01(p * 1.25f)) + Mathf.Sin(Time.time * 1.3f) * (under ? 0.4f : 1.6f); var q = Quaternion.LookRotation(off) * Quaternion.Euler(a, 0, 0); bus.SetPositionAndRotation(edge + q * new Vector3(0, 0.1f, Mathf.Lerp(1.7f, -6.2f, p) + slipped), q); } Pose();
            Vector3 Grip() => bus.TransformPoint(0, 0.15f, 3.6f); yield return FlyTo("bridge-at-night", "The top of the interchange", edge + off * 6, 60); Aside(Dispatch, "Suit, if that's you: get under the front of it. It's still sliding."); Goal("warning", "Get under the front of the bus");
            while (!WingLost && p < 1)
            {
                float dt = Mathf.Min(Time.deltaTime, 0.1f); Pose(); var grip = Grip(); goalAt = grip;
                if (!under)
                {
                    slipped += dt * 0.024f; if (Random_(0.05f)) { Bullets.Burst(edge, off + Vector3.up * 0.3f, Vector3.down, Bullets.Kind.Metal, 1.4f); Sfx("impactPlate_light_000", 0.4f); } GoalBar(1 - slipped / 2.2f, slipped > 1.5f ? Hud.Coral : Hud.Gold); if (slipped > 2.2f) { wingLost = "The tow crew got a chain on it. Barely. We're not leaving that to a chain again."; break; }
                    var d = grip - suitFly.Pos; if (suitOn && !suitFly.Locked && suitFly.Now != SuitFlight.Way.Cruise && d.magnitude < 4.6f && d.y > 0.3f) { under = suitPinned = true; Goal("shield", "Hold the arrow and push it back up"); PlayClip(CarSound.Any("thud"), 1); Haptics.Hit(1); flyShake = 0.8f; }
                }
                else
                {
                    if (!suitOn || suitFly.Locked || suitFly.Stagger > 0) { under = suitPinned = false; if (suit != null) suitLifts = false; Goal("warning", "Get back under it"); continue; }
                    suitLifts = true; bool push = suitUpNow; p = Mathf.Max(0, p + dt * (push ? 0.075f : -0.03f)); if (push) suitFly.Add(dt * 0.022f); else suitFly.Heat = Mathf.Max(0.1f, suitFly.Heat - dt * 0.07f); suitFly.Throw(grip + Vector3.down * 2.25f, Vector3.zero); suitFly.Thrust = push ? 1 : 0.6f; suitYaw = Mathf.MoveTowardsAngle(suitYaw, Yaw(suitFly.Pos, edge), dt * 90); flyShake = Mathf.Max(flyShake, push ? 0.2f : 0.08f); GoalBar(p, Hud.Mint);
                    // Once it's nearly level they start climbing out at the back.
                    if (p > 0.55f && off_ < 6 && Time.time > outAt) { outAt = Time.time + 0.7f; var a = Passerby(off_, edge - off * (7 + off_ * 1.1f) + Right(off) * (off_ % 2 - 0.5f) * 2, Yaw(edge, edge + off)); a.Play("run", true, true); a.Play("victory", true, true); off_++; if (off_ == 1) Aside(Me, "Out the back. One at a time. Walk."); }
                    if (p > 0.3f && p < 0.3f + dt * 0.08f) Aside(Ines, "The cell's at the edge. If it locks, you drop it. Breathe, then push.");
                }
                yield return null;
            }
            if (suit != null) suitLifts = false; suitPinned = false; GoalBar(-1, default); if (WingLost) yield break; p = 1; under = true; Pose(); goalAt = null; PlayClip(CarSound.Any("thud"), 1); Haptics.Hit(0.8f); yield return WSay(Dispatch, "All four wheels on the road. Twenty-three out. Twenty-three!"); yield return WSay(Ines, "Your hands are shaking. I can see it from here."); yield return WSay(Me, "That's the suit."); yield return WSay(Ines, "I built the suit. The suit doesn't shake.");
        }

        // ---------- 13. Sunchaser ----------

        static readonly Vector3 HeartFrom = new Vector3(-1292, 0, -176), HeartTo = new Vector3(1180, 0, -60); const float HeartTime = 52;

        IEnumerator TheSunchaser()
        {
            if (!Save.suits.built.Contains(2))
            {
                Goal("house", "Ines has something to show you, down in the lab"); while (!(Lab.At == Lab.Level.Below && LabInes != null && !suitOn && !LabBusy)) { goalAt = Lab.Down ? (suitOn ? Lab.Platform : InesSpot) : Manor.Rotunda; if (suitOn && Lab.Down && chipText.text != "Step out of the suit") GoalText("Step out of the suit"); yield return null; }
                Goal("speech-balloon", "Talk to Ines"); goalAt = LabInes.At; while (Flat(You.transform.position - LabInes.At).magnitude > 3) yield return null; yield return WSay(Ines, "The Saltfire does everything. That's what's wrong with it."); yield return WSay(Me, "You want one that only does one thing."); yield return WSay(Ines, "Fast. No spare plates, twice the jet, and a cell that breathes when it falls. Hit a pigeon and we start over.");
                Vector3 bench = LabNear(Manor.At(3.5f, -95.6f, Lab.Deck)), hot = Manor.At(3.5f, -97.4f, Lab.Deck + 1.05f); yield return PitWork("wrench", "Roll the long plates", bench, 2.4f, "drill", "Roll", 8, n => LabSparks(hot)); yield return PitWork("sun", "Line up the long nozzles", bench, 2.4f, "wrench", "Set", 10, n => { Sfx("shop_wrench", 0.5f); Haptics.Hit(0.2f); });
                yield return WSay(Ines, "Copper round the mouth of each. If it glows, you're doing it right."); Save.suits.built.Add(2); if (!Shooting) Save.Write(); PlayClip(AirSounds.Clip("under_hiss"), 0.8f); Hud.Say("Sunchaser is in its case.", Hud.Gold, 3); yield return PitWait(1.5f);
            }
            yield return Suited(2); if (WingLost) yield break; yield return Outside(); Goal("sun", "Climb to twenty-four hundred feet"); goalAt = null; while (!WingLost && !(suitOn && suitFly.Pos.y > 730)) { GoalBar(suitOn ? suitFly.Pos.y / 730 : 0, Hud.Mint); yield return null; } if (WingLost) yield break;
            yield return WSay(Ines, "Now fall. Nose down, arms in, and don't you dare pull up before three hundred and forty."); Goal("sun", "Dive past 340"); float best = 0; while (!WingLost && best < 340) { if (suitOn) { best = Mathf.Max(best, suitFly.Speed * SuitFlight.ToMph); GoalBar(suitFly.Speed * SuitFlight.ToMph / 340, Hud.Gold); if (suitFly.Pos.y < 90 && chipText.text == "Dive past 340") GoalText("Up again, higher, and straight down"); else if (suitFly.Pos.y > 500 && chipText.text != "Dive past 340") GoalText("Dive past 340"); } yield return null; }
            GoalBar(-1, default); if (WingLost) yield break; Haptics.Hit(0.6f); yield return WSay(Me, "Everything went quiet."); yield return WSay(Ines, "That's you, getting ahead of the noise."); yield return WSay(Dispatch, "Any aircraft near Pinecrest. We've got a donor heart at the ranger station and the road's under snow. It has less than an hour, and the helicopter needs two."); yield return WSay(Ines, "You need one minute.");
            OpenSpot(HeartFrom, 6, 40, 2, out var from); OpenSpot(HeartTo, 0, 60, 2.2f, out var to); var ranger = Passerby(5, from + Vector3.forward * 2, 180); yield return LandAt("national-park", "The ranger station in Pinecrest", from, 12); if (WingLost) yield break; Turn(ranger, suitFly.Pos); Sfx("cloth", 0.6f); Haptics.Hit(0.4f);
            var ranger_ = new Who { Id = "ranger", Name = "Ranger", Model = "Casual_Male", Color = "#5BAA6E", Voice = 2, Pitch = 0.95f, Rate = 1.05f }; yield return WSay(ranger_, "Silver Bay General. They're scrubbed in and waiting. Go!"); var nurse = Passerby(2, to + Vector3.back * 2, 0); float left = HeartTime; Goal("red-heart", "Silver Bay. Fast"); goalAt = to;
            while (!WingLost && !(suitOn && suitFly.Now == SuitFlight.Way.Stand && Flat(suitFly.Pos - to).magnitude < 14)) { left -= Time.deltaTime; GoalBar(left / HeartTime, left < 12 ? Hud.Coral : Hud.Mint); goalAt = to + Vector3.up * 1.5f; if (left <= 0) wingLost = "They kept it going on the table. It worked. But don't make them do that twice. Climb first, then dive across."; yield return null; }
            GoalBar(-1, default); if (WingLost) yield break; if (nurse != null) { Turn(nurse, suitFly.Pos); nurse.Play("pickup", true, true); } yield return WSay(Dispatch, "They have it. They have it. How did you do that?"); yield return WSay(Ines, "Tell them the sun was behind you.");
        }

        // ---------- 14. Something with four legs ----------

        IEnumerator FourLegs()
        {
            yield return Suited(); yield return WSay(Ines, "There's a cell out there that isn't yours. Same salt, same heat. It's in the dunes, and it's walking."); yield return WSay(Me, "Nobody else can make one."); yield return WSay(Ines, "Teo can."); yield return Outside(); int before = Save.hounds; houndGone = -9999; var den = HoundSpot; den.y = SandAt(den); suitWay = 2;
            Goal("desert", "Find what's moving in the dunes"); while (!WingLost && !(suitOn && hound != null && houndNow != HoundIs.Sleep)) { goalAt = hound != null ? houndAt : den; yield return null; } if (WingLost) yield break;
            Goal("shield", "Stop it"); StartCoroutine(Tell(Ines, "It's got four legs and my handwriting all over it. Shield up!")); float t = 0; bool spoke = false;
            while (!WingLost && Save.hounds == before)
            {
                goalAt = hound != null ? houndAt + Vector3.up * 2 : den; if (hound != null) GoalBar(houndHp / HoundWhole, Hud.Coral); t += Time.deltaTime; if (!spoke && hound != null && houndHp < HoundWhole * 0.62f) { spoke = true; StartCoroutine(Tell(CasimirDray, "There you are. I wondered which of my prisoners could fly.")); } yield return null;
            }
            GoalBar(-1, default); goalAt = null; if (WingLost) yield break; yield return PitWait(1.6f); yield return WSay(CasimirDray, "You broke one. I have a hall of them. My name is Casimir Dray, and you're wearing something that belongs to me."); yield return WSay(Me, "Where's Teo?"); yield return WSay(CasimirDray, "Working. He's much faster now that he's stopped arguing.");
            yield return Choose("Dray", "The speaker in the wreck is still on. He's waiting.", ("I'm coming for him", "crossed-swords", "Say it so he can't sleep"), ("Say nothing", "zipper-mouth-face", "He wants an answer. Don't give him one"), ("Keep him talking", "ear", "Ines can trace a line that's open")); Remember(new[] { "threat", "coldquiet", "trace" }[Mathf.Clamp(chose, 0, 2)]);
            yield return WSay(chose == 2 ? Ines : CasimirDray, chose == 0 ? "I should hope so. Bring the suit." : chose == 1 ? "No? Then listen. It's the last quiet you'll get." : "Got him. Not the mine. Somewhere up in the cold. I need more, but that's a start."); yield return WSay(Ines, "Come home. We're going to need more suits.");
        }
    }
}

using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Act 3 of the armored suit story, "Hounds", its first half: one of Dray's machines loose in Maple City, the suit
    /// that goes out like a lamp, a truck followed through the night, and what was in the boxes at the port.
    public partial class Life
    {
        // ---------- What they share ----------

        readonly List<(Avatar a, Vector3 to)> fleeing = new List<(Avatar, Vector3)>(); readonly List<Rect> looseSolid = new List<Rect>(); readonly List<Car> nightCars = new List<Car>(); Wheel nightTruck, nightVan;

        /// Everything here a mission leaves behind, put away. Part of WingTidy.
        void LooseAway()
        {
            RivalAway(); HusksAway(); HandAway(); fleeing.Clear(); foreach (var o in looseMade) if (o != null) Destroy(o); looseMade.Clear(); EyesAway(); foreach (var r in looseSolid) { Car.Solids.Remove(r); Town.Solids.Remove(r); } looseSolid.Clear(); if (houndTown != null) { HoundAway(); houndTown = null; houndGone = Time.time; }
            foreach (var c in nightCars) { wheels.RemoveAll(w => w.Car == c); if (c != null) Destroy(c.gameObject); } nightCars.Clear(); nightTruck = nightVan = null;
        }

        /// The fight moves to a place in town.
        void HoundIn(HoundGround g) { HoundAway(); houndTown = g; houndGone = -9999; houndStuck = 0; }

        /// The one that's down stays where it fell while the next one comes.
        void HoundStays()
        {
            if (hound == null) return; looseSolid.AddRange(houndSolid); houndSolid.Clear(); if (houndSite != null) houndSite.transform.SetParent(WingRoot, true); if (houndMotor != null) houndMotor.Stop(); houndSite = null; foreach (var h in oldWrecks) { looseSolid.AddRange(h.Solid); h.Solid.Clear(); } oldWrecks.Clear(); rustShapes.Clear(); HoundAway();
        }

        IEnumerator Dark()
        {
            if (Save.minute > 20 * 60 + 40 || Save.minute < 4 * 60) yield break; Goal("crescent-moon", "Wait for dark"); goalAt = null; yield return WSay(Ines, "Not in daylight. Sit down. Eat something."); bool there = false; Through(() => { Save.minute = 21 * 60 + 30; there = true; }); float t = 0; while (!there && t < 6) { t += Time.unscaledDeltaTime; yield return null; } if (!there) Save.minute = 21 * 60 + 30; yield return PitWait(1.6f);
        }

        void Fleeing(float dt)
        {
            for (int i = fleeing.Count - 1; i >= 0; i--)
            {
                var (a, to) = fleeing[i]; if (a == null) { fleeing.RemoveAt(i); continue; } var d = Flat(to - a.transform.position); if (d.magnitude < 0.6f) { a.Play("idle", false, true); if (hound != null) Turn(a, houndAt); fleeing.RemoveAt(i); continue; }
                a.transform.SetPositionAndRotation(OnGround(a.transform.position + d.normalized * Mathf.Min(d.magnitude, 4.6f * dt)), Quaternion.Slerp(a.transform.rotation, Quaternion.LookRotation(d), dt * 8)); a.Play("run", false, true);
            }
        }

        // ---------- 15. Loose in the city ----------

        /// The most open crossing downtown.
        HoundGround CityGround(int pass = 0)
        {
            HoundGround best = null; var all = new List<(float score, HoundGround g)>(); float most = -1; var mid = PocketPet.Town.CityArea.center;
            foreach (var c in PocketPet.Town.CityCrossings())
            {
                if (PocketPet.Town.GroundY(c.x, c.z, 60) > 0.4f) continue; var g = new HoundGround { Den = c, Area = new Rect(c.x - 40, c.z - 40, 80, 80) }; g.Read(Town.Solids, 1.1f); int open = 0; bool clear = true; for (float x = -26; x <= 26; x += 2) for (float z = -26; z <= 26; z += 2) if (g.Open(c + new Vector3(x, 0, z))) { open++; if (PocketPet.Town.GroundY(c.x + x, c.z + z, 60) > 1.5f) clear = false; }
                float score = open - (new Vector2(c.x, c.z) - mid).magnitude * 0.25f; if (clear && g.Open(c)) { all.Add((score, g)); if (score > most) { most = score; best = g; } }
            }
            if (pass > 0 && all.Count > 1) { all.Sort((a, b) => b.score.CompareTo(a.score)); best = all[Mathf.Min(pass, all.Count - 1)].g; }
            if (best == null) return null; best.Yaw = 180; var w = new List<Vector3>(); foreach (var (x, z) in new[] { (17f, 4f), (-19f, -5f), (3f, 21f), (-5f, -20f) }) { var p = best.Near(best.Den + new Vector3(x, 0, z)); if ((p - best.Den).magnitude > 9) w.Add(p); } best.Wrecks = w.ToArray(); return best;
        }

        IEnumerator LooseInTown()
        {
            var g = CityGround(); if (g == null) { Debug.LogError("[PocketPet] No room for a Hound downtown."); yield break; } yield return Suited(); yield return Outside(); int before = Save.hounds; HoundIn(g);
            yield return WSay(Dispatch, "All units. Maple City. It's... I'm looking at the camera and I don't have a code for it. It's a machine. It's eating a taxi."); yield return WSay(Me, "It's one of his."); yield return WSay(Ines, "In the middle of the day, in the middle of town. He isn't hiding them any more.");
            var people = new List<Avatar>(); for (int i = 0; i < 6; i++) { var p = g.Near(g.Den + Quaternion.Euler(0, i * 60 + 25, 0) * Vector3.forward * 12); people.Add(Passerby(i, OnGround(p), Yaw(p, g.Den))); }
            yield return FlyTo("warning", "Something is loose in Maple City", g.Den + Vector3.up * 6, 58); if (WingLost) yield break;
            // They run once it's up, each down a different street.
            Goal("busts-in-silhouette", "Keep it off them"); if (hound != null && houndNow == HoundIs.Sleep) HoundWakesUp(); Aside(Dispatch, "There are still people down there!");
            foreach (var a in people) { if (a == null) continue; var way = Flat(a.transform.position - g.Den).normalized; Vector3 to = a.transform.position; for (float s = 1; s < 60; s += 1) { var q = a.transform.position + way * s; if (!Town.Walkable(q)) break; to = q; } fleeing.Add((a, to)); }
            float t = 0; bool said = false, half = false;
            while (!WingLost && Save.hounds == before)
            {
                Fleeing(Time.deltaTime); goalAt = hound != null ? houndAt + Vector3.up * 2 : g.Den; if (hound != null) { if (houndNow == HoundIs.Sleep && suitOn && (suitFly.Pos - houndAt).magnitude < HoundWakes) HoundWakesUp(); GoalBar(houndHp / HoundFull, Hud.Coral); } t += Time.deltaTime; if (t > 7 && !said) { said = true; if (chipText.text != "Stop it") Goal("shield", "Stop it"); Aside(Ines, "The walls are your friend. It can't jump through a bank."); }
                if (!half && hound != null && houndHp < HoundFull * 0.5f) { half = true; Aside(Ines, "It keeps turning to you. Not to them, to you. It can smell the cell!"); } yield return null;
            }
            GoalBar(-1, default); if (WingLost) yield break; yield return PitWait(1.4f); yield return LandAt("eyes", "Look at what's left of it", houndAt, 11); if (WingLost) yield break; goalAt = null; Turn(people.Find(a => a != null), houndAt); Sfx("shop_wrench", 0.5f);
            yield return WSay(Me, "There's a plate on it. A shipping plate."); yield return WSay(Ines, "Read it to me."); yield return WSay(Me, "Port of Silver Bay. Box one of four. Care of Aurora Financial Center, Maple City."); yield return WSay(Ines, "One of four. There are three more boxes.");
            yield return Choose("The street", "The people who ran are coming back, slowly, one at a time. They want to know if it's over.", ("Tell them the truth", "speech-balloon", "There are more. Stay near a door"), ("Tell them it's over", "shield", "They need to sleep tonight"), ("Help them lift the cars", "handshake", "Talk later")); Remember(new[] { "truth", "comfort", "lift" }[Mathf.Clamp(chose, 0, 2)]);
            yield return WSay(Dispatch, chose == 0 ? "Did it just say there are more? Tell me it didn't say there are more." : chose == 1 ? "You heard the suit. Go home, everybody. Go home." : "It's helping. It's picking up a taxi and it's helping."); yield return WSay(Ines, "Come home. I've got something on the bench that's no good in the daytime.");
        }

        // ---------- 16. Lights out ----------

        const int DrayTower = 2;

        IEnumerator LightsOut()
        {
            if (!Save.suits.built.Contains(3))
            {
                Goal("house", "Ines is at the bench, down in the lab"); while (!(Lab.At == Lab.Level.Below && LabInes != null && !suitOn && !LabBusy)) { goalAt = Lab.Down ? (suitOn ? Lab.Platform : InesSpot) : Manor.Rotunda; if (suitOn && Lab.Down && chipText.text != "Step out of the suit") GoalText("Step out of the suit"); yield return null; }
                Goal("speech-balloon", "Talk to Ines"); goalAt = LabInes.At; while (Flat(You.transform.position - LabInes.At).magnitude > 3) yield return null; yield return WSay(Ines, "They hunt by heat. So does every camera Dray owns. And you go about lit up like a bakery."); yield return WSay(Me, "I can't turn the cell off. I'd fall."); yield return WSay(Ines, "You'd glide. That's falling with manners.");
                Vector3 bench = LabNear(Manor.At(3.5f, -95.6f, Lab.Deck)), hot = Manor.At(3.5f, -97.4f, Lab.Deck + 1.05f); yield return PitWork("wrench", "Smoke the plates black", bench, 2.4f, "fire", "Smoke", 8, n => { LabSparks(hot); AirSounds.Under("hiss", 0.3f); }); yield return WSay(Ines, "Soot and salt. Light goes in and it doesn't come out.");
                yield return PitWork("gear", "Shut the cell in its box", bench, 2.4f, "wrench", "Shut", 8, n => { Sfx("shop_wrench", 0.6f); Haptics.Hit(0.2f); }); yield return PitWork("scissors", "Line the plates with felt", bench, 2.4f, "grab", "Lay", 6, n => Sfx("cloth", 0.7f));
                yield return WSay(Me, "What did you take out to make room?"); yield return WSay(Ines, "Almost all the missiles. If you need them, you've already done it wrong."); Save.suits.built.Add(3); if (!Shooting) Save.Write(); PlayClip(AirSounds.Clip("under_hiss"), 0.8f); Hud.Say("Blackout is in its case.", Hud.Gold, 3); yield return PitWait(1.5f);
            }
            yield return Dark(); yield return Suited(3); if (WingLost) yield break; yield return Outside(); Goal("airplane-departure", "Climb to six hundred feet"); goalAt = null; while (!WingLost && !(suitOn && suitFly.Pos.y > 183)) { GoalBar(suitOn ? suitFly.Pos.y / 183 : 0, Hud.Mint); yield return null; } GoalBar(-1, default); if (WingLost) yield break;
            Goal("crescent-moon", "Tap the moon. Jets out, and glide"); float still = 0; while (!WingLost && still < 4) { if (suitOn && suitFly.Quiet && suitFly.Aloft) still += Time.deltaTime; GoalBar(still / 4, Hud.Mint); yield return null; } GoalBar(-1, default); if (WingLost) yield break;
            yield return WSay(Me, "I can hear the street from up here."); yield return WSay(Ines, "And it can't hear you. The up arrow lights the jets again. Don't use it anywhere near him."); var tower = Town.HighRises[DrayTower]; if (tower == null) yield break; Vector3 Roof(float px, float pz) => Town.OnTower(DrayTower, 25, px, pz);
            // Four cameras in the corners, one guard with a lamp, and the cabinet every line in the building runs through.
            foreach (var (px, pz, turn) in new[] { (2f, 2f, 225f), (26f, 2f, 135f), (2f, 16f, 315f), (26f, 16f, 45f) }) { var e = PutEye(Roof(px, pz), turn, 70); e.Swing = 70; e.Dip = -6; e.Pace = 0.45f; } PutGuard(Roof(4, 14.6f), Roof(23, 14.6f), 2); var box = Cabinet(Roof(6.2f, 4.4f), 0);
            Goal("bullseye", "Glide onto the roof of the Aurora tower"); bool onIt = false, told = false; float held = 0, asked = 0;
            while (!WingLost && held < 5)
            {
                float dt = Mathf.Min(Time.deltaTime, 0.1f); goalAt = box + Vector3.up; float far = suitOn ? Flat(suitFly.Pos - box).magnitude : 999; bool near = suitOn && far < 3.2f && suitFly.Now == SuitFlight.Way.Stand && Mathf.Abs(suitFly.Pos.y - box.y) < 2;
                if (!told && suitOn && far < 260) { told = true; Aside(Ines, "Cameras in the corners, and one man who hates his job. Jets out before you're close, and stay behind his lamp."); }
                if (near != onIt) { onIt = near; Goal(near ? "locked" : "bullseye", near ? "Keep still. Ines is reading their mail" : "Glide onto the roof of the Aurora tower"); } if (near) { held += dt; if (Random_(0.05f)) Sfx("ui_click_005", 0.3f); }
                if ((asked -= dt) < 0) asked = 0; EyesTick(dt, !near); if (near) GoalBar(alarm > 0.3f ? alarm : held / 5, alarm > 0.3f ? Hud.Coral : Hud.Mint); if (alarm >= 1) wingLost = "They've seen you. Every light in the building just came on. Again, from high up, with the jets out."; yield return null;
            }
            GoalBar(-1, default); if (WingLost) yield break; yield return WSay(Ines, "Got it. Three boxes, not four. They leave tonight, by road, for the port. Get out of there before he turns round."); Goal("crescent-moon", "Off the edge, without a sound");
            while (!WingLost && !(suitOn && Flat(suitFly.Pos - box).magnitude > 130)) { goalAt = null; EyesTick(Mathf.Min(Time.deltaTime, 0.1f), true); if (alarm >= 1) wingLost = "So close. He heard the jets. Step off first, light them later."; yield return null; } if (WingLost) yield break;
            yield return WSay(Me, "He looked right at me."); yield return WSay(Ines, "He looked right at the night. That's all you are in that one.");
        }

        /// The switch cabinet on the roof, its dish beside it and its lamps blinking. Where it stands.
        Vector3 Cabinet(Vector3 at, float yaw)
        {
            var t = new GameObject("Cabinet").transform; t.SetParent(WingRoot, false); t.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); var k = new Kit { Chart = true }; Material gray = Shapes.Mat(Shapes.Hex("#6F767D"), 0.4f), dark = Shapes.Mat(Shapes.Hex("#24272C"), 0.4f), steel = Shapes.Mat(Shapes.Hex("#B9BDC4"), 0.6f), green = Shapes.Glow(Shapes.Hex("#6BFF9C")), amber = Shapes.Glow(Shapes.Hex("#FFB04A")), white = Shapes.Mat(Shapes.Hex("#E8E9E6"), 0.4f);
            k.Box(dark, V3(0, 0.08f, 0), V3(1.5f, 0.16f, 0.8f)); k.Box(gray, V3(0, 0.98f, 0), V3(1.4f, 1.64f, 0.7f), 0, 0.5f, true, true); k.Box(dark, V3(0, 1.83f, 0), V3(1.5f, 0.06f, 0.8f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) { k.Box(gray, V3(e * 0.345f, 0.98f, 0.36f), V3(0.64f, 1.5f, 0.03f)); for (int i = 0; i < 7; i++) k.Box(dark, V3(e * 0.345f, 0.42f + i * 0.055f, 0.378f), V3(0.46f, 0.02f, 0.012f)); k.Tube(steel, V3(e * 0.07f, 0.86f, 0.4f), V3(e * 0.07f, 1.1f, 0.4f), 0.013f, 6); k.Tube(dark, V3(e * 0.5f, 0.16f, -0.36f), V3(e * 0.5f, 0.05f, -1.6f), 0.035f, 7); }
            for (int i = 0; i < 6; i++) k.Box(i % 3 == 2 ? amber : green, V3(-0.55f + i * 0.09f, 1.6f, 0.38f), V3(0.03f, 0.03f, 0.012f)); k.Tube(steel, V3(1.35f, 0, -0.1f), V3(1.35f, 1.7f, -0.1f), 0.045f, 9); k.Cyl(dark, V3(1.35f, 0, -0.1f), 0.24f, 0.05f, 14); var q = Quaternion.Euler(-32, 25, 0); var c = V3(1.35f, 1.85f, 0);
            Vector3 D(float a, float r, float z) => c + q * V3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z); const int S = 22; for (int i = 0; i < S; i++) { float a = i * Mathf.PI * 2 / S, b = (i + 1) * Mathf.PI * 2 / S; for (int j = 0; j < 4; j++) { float r0 = j * 0.17f, r1 = (j + 1) * 0.17f, z0 = r0 * r0 * 0.5f, z1 = r1 * r1 * 0.5f; k.Quad(white, D(a, r0, z0), D(a, r1, z1), D(b, r1, z1), D(b, r0, z0), Vector2.zero, Vector2.right, Vector2.one, Vector2.up); k.Quad(gray, D(b, r0, z0 - 0.01f), D(b, r1, z1 - 0.01f), D(a, r1, z1 - 0.01f), D(a, r0, z0 - 0.01f), Vector2.zero, Vector2.right, Vector2.one, Vector2.up); } if (i % 7 == 0) k.Tube(steel, D(a, 0.66f, 0.22f), D(0, 0, 0.62f), 0.01f, 5); } k.Tube(dark, D(0, 0, 0.54f), D(0, 0, 0.68f), 0.04f, 8);
            k.Build(t, "Cabinet", true, true); return at;
        }

        // ---------- 17. Three boxes ----------

        static readonly Vector3 PortGate = new Vector3(893, 0, -329.5f);

        IEnumerator ThreeBoxes()
        {
            var tower = Town.HighRises[DrayTower]; if (tower == null) yield break; yield return Dark(); yield return WSay(Ines, "One truck, one van behind it with a lamp on the roof. They're loading now. Take Blackout."); yield return Suited(3); if (WingLost) yield break; yield return Outside(); EnsureRoadGraph();
            Car Put(string kit, Vector3 at) { var c = StoryCar(kit, "#1B1D22", at, 90); nightCars.Add(c); return c; } var route = RoadRoute(tower.Stand, PortGate); var from = route.Count > 0 ? route[0] : tower.Stand; var truck = Put("bl-delivery", from); nightTruck = DriveTo(truck, PortGate, 14.5f); wheels.Remove(nightTruck); nightTruck.Go = false;
            Car van = null; NightEye lamp = null; float away = 0, close = 0; int talk = 0; bool near = false; Goal("delivery-truck", "Find the truck, under the Aurora tower");
            while (!WingLost && !nightTruck.There)
            {
                float dt = Mathf.Min(Time.deltaTime, 0.1f); if (truck == null) { wingLost = "I've lost the picture. Go back and pick them up again."; break; } var at = truck.transform.position; float far = suitOn ? (suitFly.Pos - at).magnitude : 9999; WheelTick(nightTruck, dt);
                if (!nightTruck.Go) { goalAt = at + Vector3.up * 3; if (far < 150) { nightTruck.Go = true; Goal("crescent-moon", "Follow it. Jets out when you're close"); Aside(Ines, "There it goes. Stay over it, stay out of the lamp."); } yield return null; continue; }
                // The van comes out behind it once there's room.
                if (van == null && nightTruck.S > 24) { van = Put("bl-van", OnPath(nightTruck, 4)); nightVan = DriveTo(van, PortGate, 15); wheels.Remove(nightVan); lamp = PutEye(van.transform.position, 0, 62, true, () => van != null ? van.transform.position + Vector3.up * 2.5f : at); lamp.Swing = 150; lamp.Dip = -32; lamp.Pace = 0.38f; lamp.Half = 11; }
                if (nightVan != null && van != null) { nightVan.Go = nightTruck.S - nightVan.S > 15 || nightTruck.There; WheelTick(nightVan, dt); lamp.Turn = van.transform.eulerAngles.y + 180; }
                goalAt = at + Vector3.up * 3; EyesTick(dt, !near); if (alarm >= 1) { wingLost = "The lamp's on you, and now they're driving to somewhere else. Higher, and quieter."; break; }
                // Close and quiet, you hear what they say in the cab.
                bool hears = suitOn && far < 42 && suitFly.Quiet; if (hears) close += dt; if (hears != near) { near = hears; if (talk < 3) Goal(near ? "ear" : "crescent-moon", near ? "Listen" : "Glide in close and listen"); else Goal("delivery-truck", "Follow it to the end"); if (!near) GoalBar(-1, default); } if (near && talk < 3) GoalBar(alarm > 0.3f ? alarm : close / 9, alarm > 0.3f ? Hud.Coral : Hud.Mint);
                if (talk < 3 && close > 1 + talk * 4) { var driver = new Who { Id = "driver", Name = "Driver", Model = "Casual_Male", Color = "#8E9AA6", Voice = 2, Pitch = 0.94f, Rate = 1.05f }; Aside(driver, talk == 0 ? "I heard it move. Back there. I heard it breathe." : talk == 1 ? "They're off until somebody says the word. That's what the old man told me." : "Three at the port, then we drive home and never talk about it."); if (++talk == 3) { GoalBar(-1, default); Goal("delivery-truck", "Follow it to the end"); } }
                away = suitOn && far > 380 || !suitOn ? away + dt : 0; if (away > 9) wingLost = "It's gone. A black truck, at night. We'll start again from the tower."; yield return null;
            }
            GoalBar(-1, default); if (WingLost) yield break; if (talk < 3) Aside(Ines, "You never got close enough to hear them. Never mind. We know where it stopped."); goalAt = null; yield return PitWait(1); yield return WSay(Me, "It's at the port. Silver Bay. They're putting the boxes down by the water."); yield return WSay(Ines, "Then they're not staying. Something is meant to come and get them. Or somebody.");
            yield return Choose("The port", "Three boxes on the quay, twenty dockers on the night shift, and nobody has told them.", ("Clear the dockers out first", "busts-in-silhouette", "It'll cost you the surprise"), ("Hit the boxes tonight", "crossed-swords", "Before anybody says the word"), ("Call the port police", "police-officer", "They should at least know")); Remember(new[] { "dockers", "tonight", "portpolice" }[Mathf.Clamp(chose, 0, 2)]);
            yield return WSay(Ines, chose == 0 ? "Good. Boxes can be opened later. People can't be closed again." : chose == 1 ? "Then take the Saltfire. That thing you're wearing has four missiles and a nice color." : "I called. They laughed. Then I told them what was in the boxes, and they stopped.");
        }

        // ---------- 18. Berth four ----------

        IEnumerator BerthFour()
        {
            yield return Dark(); yield return WSay(Dispatch, "Port of Silver Bay to anyone. There's a voice on our loudspeakers and it isn't ours."); yield return WSay(CasimirDray, "Good evening. Three machines, new, never used. Watch the quay, please. The bidding is tomorrow."); yield return WSay(Ines, "He's selling them. He's doing a demonstration!"); yield return Suited(); yield return Outside();
            var quay = PocketPet.Town.BayQuayFloor; var area = new Rect(quay.xMin + 1.5f, quay.yMin + 1.5f, quay.width - 3, quay.height - 3); HoundGround Ground(Vector3 den, float yaw, float tough) { var g = new HoundGround { Den = den, Yaw = yaw, Area = area, Tough = tough, Hold = true }; g.Read(Town.Solids, 1.0f); g.Den = g.Near(den); return g; }
            var spots = new[] { (new Vector3(quay.center.x + 3, 0, quay.yMin + 24), 0f), (new Vector3(quay.center.x + 1, 0, quay.yMax - 12), 180f), (new Vector3(quay.center.x - 4, 0, quay.yMin + 9), 20f) }; var grounds = new HoundGround[3]; var crates = new Transform[3]; for (int i = 0; i < 3; i++) { grounds[i] = Ground(spots[i].Item1, spots[i].Item2, 0.62f + i * 0.14f); crates[i] = Crate(OnGround(grounds[i].Den), grounds[i].Yaw, i + 2); }
            var dockers = new List<Avatar>(); for (int i = 0; i < 5; i++) { var p = grounds[0].Near(new Vector3(quay.center.x - 4 + i % 3 * 5, 0, quay.center.y + i * 3 - 2)); dockers.Add(Passerby(i * 2 + 1, OnGround(p), Yaw(p, grounds[1].Den))); }
            HoundIn(grounds[0]); yield return FlyTo("ship", "The quay at the Port of Silver Bay", new Vector3(quay.center.x, 8, quay.center.y), 62); if (WingLost) yield break; foreach (var a in dockers) fleeing.Add((a, OnGround(PortGate + new Vector3(UnityEngine.Random.Range(-3f, 6f), 0, UnityEngine.Random.Range(-2.5f, 2.5f)))));
            for (int i = 0; i < 3 && !WingLost; i++)
            {
                if (i > 0) { HoundStays(); houndTown = grounds[i]; } grounds[i].Hold = false; int before = Save.hounds; Goal("package", i == 0 ? "Watch the boxes" : i == 1 ? "The second box" : "The last box"); float wait = 0; while (hound == null && !WingLost && wait < 25) { wait += Time.deltaTime; Fleeing(Time.deltaTime); goalAt = grounds[i].Den + Vector3.up * 2; if (!suitOn) goalAt = suit != null ? suit.transform.position : goalAt; yield return null; } if (WingLost) yield break;
                // Its walls go down like a hand of cards.
                Aside(CasimirDray, i == 0 ? "Lot one." : i == 1 ? "You see how they learn. Lot two." : "And the one I was going to keep."); yield return PitWait(1.1f); StartCoroutine(Bursts(crates[i])); if (hound != null && houndNow == HoundIs.Sleep) HoundWakesUp(); Goal("shield", "Stop it"); bool said = false;
                while (!WingLost && Save.hounds == before)
                {
                    Fleeing(Time.deltaTime); goalAt = hound != null ? houndAt + Vector3.up * 2 : grounds[i].Den; if (hound != null) { if (houndNow == HoundIs.Sleep && suitOn && (suitFly.Pos - houndAt).magnitude < HoundWakes) HoundWakesUp(); GoalBar(houndHp / HoundFull, Hud.Coral); }
                    if (!said && hound != null && houndHp < HoundFull * 0.55f) { said = true; Aside(Ines, i == 0 ? "One. Look at the welds on it, look how neat. That's Teo's hand." : i == 1 ? "It went for the arm that's scorched. It knows which side you're hurt on." : "Don't let it get you against the water!"); } yield return null;
                }
                GoalBar(-1, default); if (WingLost) yield break; if (i < 2) { suitHull = Mathf.Min(100, suitHull + 35); yield return PitWait(2.6f); }
            }
            goalAt = null; yield return PitWait(1.8f); yield return LandAt("ear", "There's a voice coming out of it", houndAt, 11); if (WingLost) yield break; goalAt = null;
            yield return WSay(Teo, "...anybody. If this is on, if anybody can hear it. This is number thirty-nine."); yield return WSay(Me, "Teo!"); yield return WSay(Teo, "They made us build faster after you left. There's two hundred of us down here now. He says it's your fault. I don't... I don't know what to tell them."); yield return WSay(Ines, "It's a recording. He hid it in the last one. He hid it where only we would look.");
            yield return Choose("The recording", "It clicks, and starts again from the beginning. Ines has both hands over her mouth.", ("We're going back", "crossed-swords", "Tonight, if she says yes"), ("He held the gate for us", "locked", "We owe him a door"), ("Play it again", "ear", "There might be something in the background")); Remember(new[] { "goback2", "owe", "again" }[Mathf.Clamp(chose, 0, 2)]);
            yield return WSay(Ines, chose == 0 ? "Yes. But not in that. I need a suit for the cold up in the pass, and one that can carry two hundred people's door off its hinges." : chose == 1 ? "Two hundred doors. All right. All right. I need a week and all the steel you own." : "There. Behind him. Trucks, and wind. They've opened the north shaft. That's how we get in."); yield return WSay(CasimirDray, "Three lots, unsold. That was expensive. I'll be sending you the bill.");
        }

        /// One of Dray's boxes: ribbed steel, four walls and a lid, each a piece of its own so they can fall.
        Transform Crate(Vector3 at, float yaw, int no)
        {
            var t = new GameObject("Box " + no).transform; t.SetParent(WingRoot, false); t.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); const float W = 3.7f, H = 3.9f, L = 6.8f; Material skin = PocketPet.Surf.Get("corrugated", "#2B2F36"), post = Shapes.Mat(Shapes.Hex("#17191D"), 0.4f), bar = Shapes.Mat(Shapes.Hex("#B9BDC4"), 0.6f), mark = Shapes.Mat(Shapes.Hex("#C4501B"), 0.4f), deck = Shapes.Mat(Shapes.Hex("#4A3A2A"), 0.2f);
            void Wall(string name, Vector3 foot, float turn, float wide, bool doors)
            {
                var w = new GameObject(name).transform; w.SetParent(t, false); w.localPosition = foot; w.localRotation = Quaternion.Euler(0, turn, 0); var k = new Kit { Chart = true }; k.Box(skin, V3(0, H / 2, 0), V3(wide, H - 0.1f, 0.07f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) { k.Box(post, V3(e * (wide / 2 - 0.07f), H / 2, 0), V3(0.16f, H, 0.16f), 0, 0.5f, true, true); k.Box(post, V3(0, H / 2 + e * (H / 2 - 0.08f), 0), V3(wide, 0.16f, 0.15f), 0, 0.5f, true, true); }
                if (doors) { k.Box(post, V3(0, H / 2, 0.05f), V3(0.05f, H - 0.3f, 0.04f)); foreach (float x in new[] { -1.2f, -0.45f, 0.45f, 1.2f }) { k.Tube(bar, V3(x, 0.2f, 0.09f), V3(x, H - 0.2f, 0.09f), 0.028f, 8); k.Box(bar, V3(x + 0.12f, 1.3f, 0.11f), V3(0.3f, 0.06f, 0.04f)); } } else { k.Box(mark, V3(0, H * 0.56f, 0.045f), V3(1.5f, 0.12f, 0.02f)); for (int i = 0; i < no; i++) k.Box(mark, V3(-0.5f + i * 0.34f, H * 0.42f, 0.045f), V3(0.16f, 0.6f, 0.02f)); }
                k.Build(w, name, true, true);
            }
            Wall("Front", V3(0, 0.05f, L / 2), 0, W, true); Wall("Back", V3(0, 0.05f, -L / 2), 180, W, false); Wall("Left", V3(-W / 2, 0.05f, 0), 270, L, false); Wall("Right", V3(W / 2, 0.05f, 0), 90, L, false);
            var lid = new GameObject("Lid").transform; lid.SetParent(t, false); lid.localPosition = V3(0, H + 0.05f, 0); var r = new Kit { Chart = true }; r.Box(skin, Vector3.zero, V3(W, 0.08f, L), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) { r.Box(post, V3(e * (W / 2 - 0.07f), 0.02f, 0), V3(0.16f, 0.16f, L), 0, 0.5f, true, true); r.Box(post, V3(0, 0.02f, e * (L / 2 - 0.07f)), V3(W, 0.16f, 0.16f), 0, 0.5f, true, true); } r.Build(lid, "Lid", true, true);
            var f = new Kit { Chart = true }; f.Box(deck, V3(0, 0.03f, 0), V3(W - 0.1f, 0.05f, L - 0.1f)); f.Build(t, "Floor"); return t;
        }

        IEnumerator Bursts(Transform crate)
        {
            if (crate == null) yield break; PlayClip(CarSound.Any("crash"), 1); Sfx("blast_b", 0.6f); flyShake = Mathf.Max(flyShake, 0.6f); Haptics.Hit(0.9f); SuitPuffs(crate.position, false, 24, 2.4f, 8); var lid = crate.Find("Lid"); Vector3 v = crate.rotation * V3(1.5f, 13, -7), p = lid != null ? lid.position : default; float spin = 0;
            var walls = new[] { crate.Find("Front"), crate.Find("Back"), crate.Find("Left"), crate.Find("Right") }; var rest = Array.ConvertAll(walls, w => w != null ? w.localRotation : Quaternion.identity);
            for (float t = 0; t < 4 && crate != null; t += Time.deltaTime)
            {
                float a = Mathf.Min(1, t * t * 2.6f); for (int i = 0; i < 4; i++) if (walls[i] != null) walls[i].localRotation = rest[i] * Quaternion.Euler(88.5f * a, 0, 0); if (lid != null) { v += Vector3.down * 16 * Time.deltaTime; p += v * Time.deltaTime; spin += Time.deltaTime * 210; lid.SetPositionAndRotation(p, crate.rotation * Quaternion.Euler(spin, 0, spin * 0.4f)); if (p.y < crate.position.y - 6) { Destroy(lid.gameObject); lid = null; } } yield return null;
            }
        }
    }
}

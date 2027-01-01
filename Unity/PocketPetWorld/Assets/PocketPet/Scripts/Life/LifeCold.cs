using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Two more suits, and what they're for. 19: Frostline, up in the snow above Pinecrest, where one of Dray's planes came down with
    /// Hounds in the hold. 20: the Anvil, out on the dunes, against four trucks that nobody is driving and a door that weighs
    /// eleven tons. Both are getting ready for the way back into the mine (LifeBack.cs).
    public partial class Life
    {
        /// Down in the lab, out of the suit, beside Ines.
        IEnumerator ToInes()
        {
            Goal("house", "Ines is at the bench, down in the lab"); while (!(Lab.At == Lab.Level.Below && LabInes != null && !suitOn && !LabBusy)) { goalAt = Lab.Down ? (suitOn ? Lab.Platform : InesSpot) : Manor.Rotunda; if (suitOn && Lab.Down && chipText.text != "Step out of the suit") GoalText("Step out of the suit"); yield return null; }
            Goal("speech-balloon", "Talk to Ines"); goalAt = LabInes.At; while (LabInes != null && Flat(You.transform.position - LabInes.At).magnitude > 3) yield return null;
        }
        void SuitBuilt(int i) { Save.suits.built.Add(i); if (!Shooting) Save.Write(); PlayClip(AirSounds.Clip("under_hiss"), 0.8f); Hud.Say(SuitKind.Of(i).Name + " is in its case.", Hud.Gold, 3); }

        // ---------- 19. The cold pass ----------

        static Vector3 wreckSpot; static float wreckYaw;
        /// High, white, nearly flat, and nothing standing on it: found once.
        static bool FindWreckSpot(List<Rect> solids)
        {
            if (wreckSpot != default) return true; float best = -1e9f; var f = Mtn.Field; for (float x = f.xMin + 70; x < f.xMax - 90; x += 26) for (float z = Mathf.Max(f.yMin + 70, -520); z < f.yMax - 70; z += 26)
            {
                float h = Mtn.Grid(x, z); if (h < 120 || !Mtn.Snowy(new Vector3(x, h, z)) || x < -1430 && x > -1740 && z > 140 && z < 490) continue; float rough = 0; for (int a = 0; a < 12 && rough < 60; a++) { float r = a % 2 == 0 ? 15 : 32, t = a * Mathf.PI / 6; rough = Mathf.Max(rough, Mathf.Abs(Mtn.Grid(x + Mathf.Cos(t) * r, z + Mathf.Sin(t) * r) - h) / r * 60 * (a % 2 == 0 ? 1.3f : 1)); }
                float score = h * 0.05f - rough; if (score <= best || rough > 34 || Mtn.OnPath(x, z, 34) != null) continue; var round = new Rect(x - 24, z - 24, 48, 48); int n = 0; foreach (var r in solids) if (r.Overlaps(round)) n++; if (n > 6) continue; best = score; wreckSpot = new Vector3(x, h, z);
            }
            if (wreckSpot == default) return false; float flat = 1e9f; for (int a = 0; a < 180; a += 15) { var d = Quaternion.Euler(0, a, 0) * Vector3.forward * 16; float tip = Mathf.Abs(Mtn.Grid(wreckSpot.x + d.x, wreckSpot.z + d.z) - Mtn.Grid(wreckSpot.x - d.x, wreckSpot.z - d.z)); if (tip < flat) { flat = tip; wreckYaw = a; } } return true;
        }

        /// A freighter on its belly at the end of a long furrow, one wing down, snow over its nose, and a lamp blinking on a mast.
        Transform BuildWreck(out Vector3 door, out Material lamp)
        {
            var q = Quaternion.Euler(0, wreckYaw, 0); float Up(Vector3 p) => Mtn.H(p.x, p.z); var nose = wreckSpot + q * Vector3.forward * 14; var tail = wreckSpot - q * Vector3.forward * 14; nose.y = Up(nose); tail.y = Up(tail); var way = Quaternion.LookRotation(nose - tail);
            var t = new GameObject("Dray's freighter").transform; t.SetParent(WingRoot, false); t.SetPositionAndRotation(wreckSpot, way); var spec = AirSpec.Hercules; var plane = Airframe.Parked(t, "Freighter", Vector3.zero, 0, spec, new Jet.Livery { Name = "", Body = "#6A7076", Belly = "#565B60", Tail = "#4A4F55", Stripe = "#565B60", Engine = "#5A6066", Text = "#565B60", Scars = 7 }); plane.localRotation = Quaternion.Euler(1.5f, 0, 5); plane.localPosition = V3(0, -spec.Belly - 0.55f, spec.Length * 0.5f);
            // The furrow behind it, thrown up on both sides, and drifts against the hull.
            var k = new Kit(); var snow = Shapes.Mat(Shapes.Hex("#EDF2F8"), 0.15f); var dirt = Shapes.Mat(Shapes.Hex("#8D9198"), 0.12f); var rng = new System.Random(5); float R(float a, float b) => a + (float)rng.NextDouble() * (b - a); var o = t.position;
            Vector3 L(Vector3 world) => t.InverseTransformPoint(world); void Lump(float x, float z, float r, float h, Material m) { var p = wreckSpot + q * new Vector3(x, 0, z); p.y = Up(p) - 0.12f; k.Dome(m, L(p), r, h, 11, 4); }
            for (float z = -56; z < 14; z += 1.15f) foreach (int e in new[] { -1, 1 }) { float w = Mathf.Lerp(1.4f, 2.7f, Mathf.InverseLerp(-56, -10, z)); Lump(e * (w + R(-0.2f, 0.5f)), z + R(-0.4f, 0.4f), R(0.7f, 1.4f), R(0.35f, 0.95f), snow); if (z < -15) Lump(R(-w, w) * 0.7f, z, R(0.5f, 0.9f), R(0.05f, 0.12f), dirt); }
            for (int i = 0; i < 26; i++) Lump(R(-3.6f, 3.6f), 14.5f + R(-1.5f, 3.5f), R(1.0f, 2.1f), R(0.7f, 2.3f), snow); for (int i = 0; i < 16; i++) Lump(-R(6, 19), R(-3, 5), R(0.8f, 1.6f), R(0.4f, 1.1f), snow);
            // What came out of it on the way.
            var crate = PocketPet.Surf.Get("corrugated", "#2B2F36"); var strap = Shapes.Mat(Shapes.Hex("#C4501B"), 0.3f); for (int i = 0; i < 6; i++) { var p = wreckSpot + q * new Vector3((i % 2 == 0 ? 1 : -1) * R(4.5f, 9), 0, -18 - i * 5.2f); p.y = Up(p) + 0.45f; var turn = Quaternion.Inverse(way) * Quaternion.Euler(R(-24, 24), R(0, 360), R(-24, 24)); k.Box(crate, L(p), V3(1.8f, 1.3f, 1.3f), turn, Vector2.one, true, true); k.Box(strap, L(p), V3(0.14f, 1.33f, 1.33f), turn, Vector2.one, true, true); }
            k.Build(t, "Snow", true, true);
            var mast = new Kit(); var steel = Shapes.Mat(Shapes.Hex("#B9BDC4"), 0.6f); var at = wreckSpot + q * V3(4.6f, 0, 6); at.y = Up(at); mast.Tube(steel, L(at), L(at + Vector3.up * 3.4f), 0.035f, 8); for (int i = 0; i < 3; i++) mast.Tube(steel, L(at + Vector3.up * 1.1f), L(at + Quaternion.Euler(0, i * 120, 0) * V3(0.8f, 0, 0)), 0.02f, 6); mast.Build(t, "Mast", true, true); lamp = new Material(Shapes.Glow(new Color(1, 0.16f, 0.08f))); var b = Shapes.Box(t, L(at + Vector3.up * 3.5f), V3(0.2f, 0.24f, 0.2f), lamp, "Beacon"); 
            foreach (int e in new[] { -1, 0, 1 }) SolidAlong(looseSolid, wreckSpot + q * V3(0, 0, e * 8), wreckYaw, 9, 4); door = wreckSpot + q * V3(3.4f, 0, -2.5f); door.y = Up(door); return t;
        }

        IEnumerator ColdPass()
        {
            if (!Save.suits.built.Contains(4))
            {
                yield return ToInes(); yield return WSay(Ines, "All this time we've been fighting the heat. Fins, vents, breathing between shots."); yield return WSay(Me, "It's a cell full of melted salt. It's hot."); yield return WSay(Ines, "So take it somewhere cold. Up there the wind does my job for nothing.");
                Vector3 bench = LabNear(Manor.At(3.5f, -95.6f, Lab.Deck)), hot = Manor.At(3.5f, -97.4f, Lab.Deck + 1.05f); yield return PitWork("wrench", "Ring the cell with copper fins", bench, 2.4f, "drill", "Fit", 9, n => LabSparks(hot)); yield return PitWork("scissors", "Line the hood", bench, 2.4f, "grab", "Lay", 6, n => Sfx("cloth", 0.7f)); yield return PitWork("wrench", "Put spikes in the boots", bench, 2.4f, "wrench", "Drive", 8, n => { Sfx("metal_hit", 0.5f); Haptics.Hit(0.3f); });
                yield return WSay(Ines, "Don't take this one to the beach."); SuitBuilt(4); yield return PitWait(1.5f);
            }
            yield return Suited(4); if (WingLost) yield break; if (!FindWreckSpot(Town.Solids)) { Debug.LogError("[PocketPet] No room in the snow for the plane."); yield break; } int before = Save.hounds; var plane = BuildWreck(out var door, out var lamp); looseMade.Add(lamp);
            yield return WSay(Ines, "One of Dray's planes went down above Pinecrest on Tuesday. Nobody has reported it missing. That's how I know what was in it."); yield return Outside(); if (WingLost) yield break; bool told = false; Goal("snowflake", "A red light, high up in the snow"); var over = wreckSpot + Vector3.up * 14;
            while (!WingLost && !(suitOn && (suitFly.Pos - over).magnitude < 70)) { goalAt = suitOn ? over : suit != null ? suit.transform.position : over; lamp.color = Mathf.Repeat(Time.time, 1.4f) < 0.25f ? new Color(1, 0.2f, 0.1f) : new Color(0.12f, 0.02f, 0.02f); if (!told && suitOn && Mtn.In(suitFly.Pos.x, suitFly.Pos.z) && suitFly.Heat < 0.5f) { told = true; Aside(Ines, "Look at your dial. It hardly moves up here. Push it as hard as you like."); } yield return null; } if (WingLost) yield break;
            yield return LandAt("package", "Set down beside the hull", door, 9); if (WingLost) yield break; yield return WSay(Me, "The whole back of it is torn open. From the inside."); yield return WSay(Ines, "Then don't stand with your back to anything."); float cut = 0; Goal("fire", "Hold the fist and burn the hold open"); goalAt = door + Vector3.up;
            while (!WingLost && cut < 1) { goalAt = suitOn ? door + Vector3.up : suit != null ? suit.transform.position : door; if (suitOn && torchOn && (suitFly.Pos - door).magnitude < 11) { cut += Time.deltaTime / 3.4f; GoalBar(cut, Hud.Gold); if (Random_(0.3f)) Bullets.Burst(suit.FistAt + SuitAhead * 1.4f, Vector3.up, Vector3.down, Bullets.Kind.Metal, 1.6f); } yield return null; } GoalBar(-1, default); if (WingLost) yield break; Sfx("impactPlate_heavy_001", 1); PlayClip(CarSound.Any("crash"), 0.6f); goalAt = null;
            yield return WSay(Me, "Forty crates of salt cells. All with the same number stamped on them. Thirty-nine."); yield return WSay(Ines, "He signs everything he makes. He wants us to find it."); yield return WSay(Me, "There's a roll of drawings. They look like yours."); yield return WSay(Ines, "They are mine. From the mine, from my bench. We left them behind. What has he written on them?"); yield return WSay(Me, "It isn't Dray's writing. It says: too heavy, move the cell. It says: better.");
            // They were never in the hold. They were under the snow, waiting for something warm.
            HoundGround Ground(Vector3 den, float yaw, float tough) { var g = new HoundGround { Den = den, Yaw = yaw, Area = new Rect(wreckSpot.x - 44, wreckSpot.z - 44, 88, 88), Tough = tough, High = true }; g.Read(Town.Solids, 1.1f); g.Den = g.Near(den); return g; } var q = Quaternion.Euler(0, wreckYaw, 0); var spots = new[] { wreckSpot + q * V3(19, 0, -10), wreckSpot + q * V3(-21, 0, 6) };
            for (int i = 0; i < 2 && !WingLost; i++)
            {
                if (i > 0) HoundStays(); int had = Save.hounds; HoundIn(Ground(spots[i], i == 0 ? wreckYaw - 90 : wreckYaw + 90, 0.7f + i * 0.2f)); for (float t = 0; hound == null && t < 25 && !WingLost; t += Time.deltaTime) yield return null; if (WingLost) yield break; if (hound == null) { Debug.LogError("[PocketPet] The Hound in the snow never came."); yield break; }
                for (int n = 0; n < 5; n++) SuitPuffs(houndAt + UnityEngine.Random.insideUnitSphere * 2, false, 6, 2.4f, 5); if (houndNow == HoundIs.Sleep) HoundWakesUp(); Goal("shield", i == 0 ? "Stop it" : "The other one"); Aside(Ines, i == 0 ? "The snow's moving. Behind you. Behind you!" : "There were two sets of tracks!"); bool said = false;
                while (!WingLost && Save.hounds == had) { goalAt = hound != null ? houndAt + Vector3.up * 2 : spots[i]; if (hound != null) { if (houndNow == HoundIs.Sleep && suitOn && (suitFly.Pos - houndAt).magnitude < HoundWakes) HoundWakesUp(); GoalBar(houndHp / HoundFull, Hud.Coral); } if (!said && hound != null && houndHp < HoundFull * 0.6f) { said = true; Aside(Ines, i == 0 ? "It's slower in the deep snow. You aren't." : "Everything you've got. You won't overheat, not up here."); } yield return null; }
                GoalBar(-1, default); if (i == 0) { suitHull = Mathf.Min(100, suitHull + 40); yield return PitWait(2.2f); }
            }
            if (WingLost) yield break; goalAt = null; yield return PitWait(1.6f); yield return WSay(CasimirDray, "You're standing on my property again. Did you read the drawings? He has quite a gift, your friend. All it needed was paper."); yield return WSay(Me, "He's a prisoner."); yield return WSay(CasimirDray, "He was. People change when somebody finally listens to them.");
            yield return WSay(Ines, "Don't answer him. Come home. I need to build something ugly.");
        }
        readonly List<UnityEngine.Object> looseMade = new List<UnityEngine.Object>();

        // ---------- 20. Heavy lifting ----------

        /// The Anvil doesn't fly anywhere. Ines has a truck for it, and the dark covers the drive.
        IEnumerator Hauled(Vector3 at, float yaw, string line)
        {
            if (!suitOn) yield return Suited(); if (WingLost) yield break; suitPinned = true; goalAt = null; yield return Curtain(1, 0.6f); goalAt = null; StoryChip(false); AirSounds.Under("works", 0.4f); at.y = FlyFloor(at); void Out() { if (LabBusy) { labDoes = LabDoes.Nothing; if (labSlim != null) labSlim.Back(); } if (Lab.Down) Lab.Put(Lab.Level.Up, at); } Out(); suitFly.Stand(at, yaw); suitFly.Heat = 0.1f; suitYaw = suitCamYaw = yaw; suitTilt = 0; suitCamHigh = at.y; suitDeck = new SuitDeck(); suit.CutTrails(); if (line != null) yield return Tell(Ines, line);
            float wait = 0; while (wait < 1.2f || flyAir != null && !flyAir.Ready && wait < 9) { wait += Time.unscaledDeltaTime; Out(); suitFly.Stand(at, yaw); yield return null; } suitPinned = false; yield return Curtain(0, 0.8f);
        }

        /// Two walls of old concrete in the side of a dune, a black room behind them, and a door hung on chains.
        Transform BuildBunker(Vector3 at, float yaw, out Transform slab)
        {
            var t = new GameObject("Bunker").transform; t.SetParent(WingRoot, false); at.y = Dunes.H(at.x, at.z); for (int a = 0; a < 8; a++) { var p = at + Quaternion.Euler(0, a * 45, 0) * Vector3.forward * 3; at.y = Mathf.Min(at.y, Dunes.H(p.x, p.z) + 0.1f); } t.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); var k = new Kit { Chart = true }; Material con = PocketPet.Surf.Get("concrete", "#A39A8C") ?? Shapes.Mat(Shapes.Hex("#A39A8C"), 0.15f), stain = Shapes.Mat(Shapes.Hex("#6B5A48"), 0.1f), black = Shapes.Mat(Shapes.Hex("#0C0B0A"), 0.02f), steel = Shapes.Mat(Shapes.Hex("#5E5A52"), 0.5f), rib = Shapes.Mat(Shapes.Hex("#7A4E32"), 0.3f), yellow = Shapes.Mat(Shapes.Hex("#B98A2C"), 0.3f), chain = Shapes.Mat(Shapes.Hex("#3B3935"), 0.5f);
            foreach (int e in new[] { -1, 1 }) { k.Box(con, V3(e * 4.1f, 2.4f, 0), V3(2.2f, 7, 2.2f), 0, 0.5f, true, true); k.Box(con, V3(e * 3.35f, 2.2f, -4), V3(0.7f, 6.6f, 7), 0, 0.5f, true, true); k.Box(stain, V3(e * 4.1f, 3.4f, 1.12f), V3(0.5f, 3.4f, 0.02f), 0, 0.5f, true, true); k.Box(steel, V3(e * 2.92f, 2.5f, 0.15f), V3(0.24f, 6.4f, 0.75f), 0, 0.5f, true, true); for (int i = 0; i < 6; i++) k.Box(yellow, V3(e * 3.12f, 0.5f + i * 0.8f, 1.115f), V3(0.16f, 0.4f, 0.02f), 0, 0.5f, true, true); }
            k.Box(con, V3(0, 6.3f, 0), V3(10.4f, 1.5f, 2.4f), 0, 0.5f, true, true); k.Box(con, V3(0, 6.1f, -4), V3(7.4f, 0.8f, 7), 0, 0.5f, true, true); k.Box(black, V3(0, 2.6f, -7.3f), V3(6, 6.4f, 0.2f), 0, 0.5f, true, true); k.Box(stain, V3(0, 0.03f, -3.5f), V3(6, 0.1f, 7.6f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) { k.Cyl(rib, V3(e * 1.7f, 5.55f, 1.35f), 0.28f, 0.2f, 14); k.Tube(chain, V3(e * 1.7f, 5.5f, 1.32f), V3(e * 1.7f, 4.6f, 1.32f), 0.05f, 7); }
            // Shelves of it, back there.
            for (int i = 0; i < 3; i++) for (int j = 0; j < 4; j++) k.Box(j % 2 == 0 ? rib : steel, V3(-2.4f + i * 0.02f, 0.5f + i * 0.9f, -6.4f + j * 1.3f), V3(0.9f, 0.6f, 1.0f), 0, 0.5f, true, true); k.Tube(steel, V3(1.9f, 0.55f, -5.4f), V3(1.9f, 0.55f, -4.4f), 0.5f, 18); k.Build(t, "Concrete", true, true);
            slab = new GameObject("Door").transform; slab.SetParent(t, false); var d = new Kit { Chart = true }; d.Box(steel, V3(0, 2.5f, 0), V3(5.6f, 5, 0.5f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) { for (int i = 0; i < 5; i++) d.Box(rib, V3(0, 0.4f + i * 1.05f, e * 0.3f), V3(5.5f, 0.24f, 0.14f), 0, 0.5f, true, true); for (int i = 0; i < 5; i++) d.Box(rib, V3(-2.5f + i * 1.25f, 2.5f, e * 0.29f), V3(0.2f, 4.9f, 0.11f), 0, 0.5f, true, true); for (int i = 0; i < 14; i++) d.Box(yellow, V3(-2.6f + i * 0.4f, 0.1f, e * 0.26f), V3(0.2f, 0.18f, 0.015f), 0, 0.5f, true, true); for (int i = 0; i < 5; i++) for (int j = 0; j < 12; j++) d.Tube(chain, V3(-2.64f + j * 0.48f, 0.4f + i * 1.05f, e * 0.36f), V3(-2.64f + j * 0.48f, 0.4f + i * 1.05f, e * 0.41f), 0.035f, 6); } d.Build(slab, "Slab", true, true);
            foreach (int e in new[] { -1, 1 }) SolidAlong(looseSolid, t.TransformPoint(V3(e * 3.9f, 0, -3)), yaw, 8, 1.6f); return t;
        }

        IEnumerator HeavyLifting()
        {
            if (!Save.suits.built.Contains(5))
            {
                yield return ToInes(); yield return WSay(Ines, "You remember the last gate."); yield return WSay(Me, "It took both of us and Teo to get under it."); yield return WSay(Ines, "Two hundred people have to get under it. So somebody has to hold it up, and keep holding it. I've made something for that. You don't put it on. You climb in.");
                Vector3 bench = LabNear(Manor.At(3.5f, -95.6f, Lab.Deck)), hot = Manor.At(3.5f, -97.4f, Lab.Deck + 1.05f); yield return PitWork("wrench", "Hang the arms on it", bench, 2.4f, "drill", "Bolt", 10, n => { LabSparks(hot); Haptics.Hit(0.2f); }); yield return PitWork("high-voltage", "Three cells instead of one", bench, 2.4f, "drop", "Pour", 6, n => { AirSounds.Under("hiss", 0.5f); LabSparks(hot); }); yield return PitWork("package", "Load the boxes on its shoulders", bench, 2.4f, "grab", "Load", 6, n => Sfx("impactPlate_heavy_001", 0.4f));
                yield return WSay(Me, "Does it fly?"); yield return WSay(Ines, "It jumps. Once. Then it's a building."); SuitBuilt(5); yield return PitWait(1.5f);
            }
            yield return Suited(5); if (WingLost) yield break; houndGone = Time.time; var a = Dunes.Area; var home = new Vector3(a.xMin + 92, 0, a.yMin + 62); var vault = new Vector3(a.xMin + 60, 0, a.yMin + 38); float vaultYaw = 30; var bunker = BuildBunker(vault, vaultYaw, out var slab); Vector3 Mouth(float x, float z) { var p = bunker.TransformPoint(V3(x, 0, z)); p.y = Dunes.H(p.x, p.z); return p; } const float Shut = 1.25f; slab.localPosition = V3(0, Shut, 0);
            var w = Ines; var ines_ = Avatar.Spawn(WingRoot, w.Model, w.Skin, w.Hair, 9, 0, w.Name); var stand = Mouth(4.6f, 6); ines_.transform.SetPositionAndRotation(stand, Quaternion.Euler(0, vaultYaw + 180, 0)); ines_.Play("idle", true, true);
            yield return Hauled(home, 60, "Hold on to something. You're on the back of a truck."); yield return WSay(Ines, "Sandline Dunes. Dray keeps a store out here, under the sand. In it there's a gear box for a door exactly like the one in the mine."); yield return WSay(Ines, "Try your legs first. Hold the arrow.");
            Goal("airplane-departure", "Hold the arrow. One long jump"); goalAt = null; float high = 0; while (!WingLost && !(high > 9 && suitOn && (suitFly.Now == SuitFlight.Way.Stand || suitFly.Pos.y < FlyFloor(suitFly.Pos) + 0.4f))) { if (suitOn) high = Mathf.Max(high, suitFly.Pos.y - FlyFloor(suitFly.Pos)); yield return null; } if (WingLost) yield break; SuitPuffs(suitFly.Pos, false, 30, 3, 9);
            yield return WSay(Me, "It landed like a dropped piano."); yield return WSay(Ines, "Good. Now listen. Engines. There's nobody in them. He's stopped paying drivers.");
            for (int i = 0; i < 4; i++) { var p = home + Quaternion.Euler(0, 20 + i * 38, 0) * Vector3.forward * (70 + i * 7); p.x = Mathf.Clamp(p.x, a.xMin + 14, a.xMax - 24); p.z = Mathf.Clamp(p.z, a.yMin + 14, a.yMax - 14); var t = Truck(p, Yaw(home - p), null, 0); t.Empty = t.Hunts = true; t.Clock = 5 + i * 2.5f; t.Side = i % 2 == 0 ? 1 : -1; oldWrecks.Remove(t.H); }
            Goal("delivery-truck", "Four trucks, no drivers"); Aside(Ines, "When one comes at you, meet it. A fist or the shield. Then pick it up and use it on the others!"); int left = 4; float since = Time.time;
            while (!WingLost && left > 0) { PitTruck near = null; float least = 1e9f; int now = 0; foreach (var t in trucks) if (!t.Out && t.H.T != null) { now++; float d = (t.H.T.position - (suitOn ? suitFly.Pos : home)).magnitude; if (d < least) { least = d; near = t; } } if (now < left) { left = now; since = Time.time; if (left == 2) Aside(Me, "I just hit a truck with a truck."); else if (left == 1) Aside(Ines, "Leave me the wheels off that last one."); } goalAt = suitOn ? near?.H.T.position + Vector3.up * 2 : suit != null ? suit.transform.position : (Vector3?)null; GoalBar(left / 4f, Hud.Coral); yield return null; }
            GoalBar(-1, default); if (WingLost) yield break; suitHull = Mathf.Min(100, suitHull + 50); yield return LandAt("door", "Ines is at the store, under the dune", Mouth(0, 6), 10); if (WingLost) yield break; Turn(ines_, suitFly.Pos); yield return WSay(Ines, "Eleven tons, and it's jammed at my shoulder. Get under it and give me half a minute inside."); 

            // Under it, and up. It wants to come down again the whole time.
            float p_ = 0, inside = 0; bool under = false, gone_ = false, back = false, called = false; var grip = Mouth(0, 0.9f); Goal("warning", "Get under the door"); fleeing.Clear();
            while (!WingLost && !(back && p_ > 0 && inside >= 1))
            {
                float dt = Mathf.Min(Time.deltaTime, 0.1f); Fleeing(dt); goalAt = grip + Vector3.up * 2;
                if (!under) { p_ = Mathf.Max(0, p_ - dt * 0.3f); if (suitOn && SuitIs == 5 && Flat(suitFly.Pos - grip).magnitude < 3.6f && suitFly.Now == SuitFlight.Way.Stand) { under = suitPinned = true; hefted = null; Goal("shield", "Hold the arrow and lift. Let go to cool down"); PlayClip(CarSound.Any("thud"), 1); Haptics.Hit(1); } }
                else
                {
                    if (!suitOn || suitFly.Stagger > 0 && suitHull <= 9) { under = suitPinned = false; if (suit != null) suitLifts = false; Goal("warning", "Get back under it"); continue; } suitLifts = true; bool push = suitUpNow && suitFly.Heat < 0.985f; p_ = Mathf.Clamp01(p_ + dt * (push ? 0.22f : gone_ ? -0.085f : -0.05f)); suitFly.Heat = Mathf.Clamp01(suitFly.Heat + dt * (push ? 0.13f : -0.02f)); var at = grip; suitFly.Stand(at, vaultYaw + 180); suitYaw = Mathf.MoveTowardsAngle(suitYaw, vaultYaw + 180, dt * 90); flyShake = Mathf.Max(flyShake, push ? 0.22f : 0.08f); if (push && Random_(dt * 5)) { Bullets.Burst(slab.TransformPoint(V3(UnityEngine.Random.Range(-2.6f, 2.6f), 0, 0.3f)), Vector3.up, Vector3.down, Bullets.Kind.Metal, 1.2f); Sfx("impactPlate_light_000", 0.35f); }
                    GoalBar(p_, p_ < 0.35f && gone_ ? Hud.Coral : Hud.Mint); if (!gone_ && p_ > 0.75f) { gone_ = true; fleeing.Add((ines_, Mouth(1.5f, -4.8f))); Aside(Ines, "Going in. Keep it over my head!"); Goal("shield", "Keep it up while she's inside"); }
                    if (gone_ && inside < 1) { inside += dt / 15; if (inside > 0.5f && !called) { called = true; Aside(Ines, "Got it. It's heavier than it looks. So am I!"); } if (p_ < 0.12f) { p_ = 0.12f; suitFly.Heat = Mathf.Min(suitFly.Heat, 0.6f); if (Random_(dt)) Aside(Ines, "Up! Up! Up!"); } if (inside >= 1) fleeing.Add((ines_, Mouth(3.4f, 8))); } else if (gone_ && !fleeing.Exists(f => f.a == ines_)) back = true;
                }
                slab.localPosition = V3(0, Mathf.Lerp(Shut, 4.25f, Mathf.SmoothStep(0, 1, p_)), 0); yield return null;
            }
            if (suit != null) suitLifts = false; suitPinned = false; GoalBar(-1, default); if (WingLost) yield break; goalAt = null; if (suitOn) SuitThrow(Quaternion.Euler(0, vaultYaw, 0) * Vector3.forward * 6 + Vector3.up * 2, 0); for (float v = 0, y = slab.localPosition.y; y > 0;) { v += Time.deltaTime * 14; y = Mathf.Max(0, y - v * Time.deltaTime); slab.localPosition = V3(0, y, 0); yield return null; } PlayClip(CarSound.Any("crash"), 1); Sfx("blast", 0.4f); flyShake = 1.3f; Haptics.Hit(1); for (int i = 0; i < 5; i++) SuitPuffs(Mouth(-2.4f + i * 1.2f, 1), false, 5, 1.6f, 5);
            Turn(ines_, suitOn ? suitFly.Pos : grip); yield return WSay(Ines, "That's the same maker. The one in the mine weighs nine."); yield return WSay(Me, "Then I can hold nine."); yield return WSay(Ines, "For how long?"); yield return WSay(Me, "For two hundred people."); yield return WSay(Ines, "No. You go down and get them. I'll hold it.");
        }
    }
}

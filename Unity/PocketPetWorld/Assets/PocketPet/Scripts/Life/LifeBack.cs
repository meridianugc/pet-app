using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Back into the mine, in a real suit. 21: out of the back of a plane in the Anvil, across the salt, under the last gate, and down
    /// the nine levels you once climbed. 22: two hundred people, one door, and whether you take them all out slowly or bring the place
    /// down behind the quick ones. How many got out is kept, and so is what's left of the mine.
    public partial class Life
    {
        // ---------- Steps they share ----------

        /// Shot to a stop down there: dark, and on your feet where it's safe.
        IEnumerator BelowUp(Vector3 at, float yaw, string say)
        {
            suitSpared = Mathf.Max(0.3f, suitSpared * 0.72f); suitPinned = true; yield return PitWait(0.9f); yield return Curtain(1, 0.5f); foreach (var f in foes.ToArray()) Remove(f); foes.Clear(); foeSkin.Clear(); lockFoe = null; gaveUpToast = false; suitHull = 100; suitFly.Heat = 0.15f; SuitMoves(at, yaw); foreach (var d in freed) if (d.Look != null) { d.Look.transform.position = d.Goal = mine.MineNear(at.x - mine.O.x, at.z - mine.O.z); d.Path = null; }
            yield return PitWait(0.7f); AirSounds.Under("breaker", 0.5f); yield return Curtain(0, 0.7f); suitPinned = false; if (say != null) Aside(Ines, say);
        }

        /// Until it's done, whatever it takes. Whoever was there is there again each time you have to get up.
        IEnumerator DownHere(string icon, string text, Func<Vector3?> at, Func<bool> done, Vector3 from, float yaw, Action post, Action<float> each = null)
        {
            Goal(icon, text); int falls = 0; while (!done()) { if (suitFell) { falls++; yield return BelowUp(from, yaw, falls == 1 ? "Up. It still runs, I can hear it." : "Slower. You've got a shield. Use it."); post?.Invoke(); Goal(icon, text); } goalAt = at(); each?.Invoke(Time.deltaTime); yield return null; } goalAt = null;
        }
        Vector3 Low(float x, float z, float up = 0) { var p = mine.MineNear(x, z); p.y = mine.MineFloor(p) + up; return p; }
        Vector3 Salt(float z, float side = 0) { var p = mine.FlatAt(z, side); return Low(p.x - mine.O.x, p.z - mine.O.z); }
        Vector3? NearestFoe() { Foe best = null; float least = 1e9f; foreach (var f in foes) if (f.Active) { float d = (f.Pos - suitFly.Pos).sqrMagnitude; if (d < least) { least = d; best = f; } } return best == null ? (Vector3?)null : best.Pos + Vector3.up; }

        static readonly (string body, int skin, int hair)[] Faces = { ("Casual_Male", 4, 1), ("Casual2_Male", 0, 3), ("Casual3_Male", 2, 4), ("Casual_Bald", 5, 0), ("Casual2_Female", 1, 2), ("Casual_Male", 2, 5), ("Casual2_Female", 4, 4), ("Casual3_Male", 5, 1) };
        Digger Prisoner(float x, float z, float yaw) { var m = Faces[diggers.Count % Faces.Length]; return Mate(new Who { Name = "Prisoner", Model = m.body, Skin = m.skin, Hair = m.hair, Top = diggers.Count % 3 == 0 ? 103 : 104, Bottom = diggers.Count % 2 == 0 ? 104 : 103 }, x, z, yaw); }

        // ---------- 21. Nine levels down ----------

        IEnumerator NineDown()
        {
            yield return Suited(5); if (WingLost) yield break; yield return WSay(Ines, "Everything we need, we have. A suit that goes down, a suit that holds the door, and somebody with a plane who doesn't ask."); yield return WSay(Me, Recalls("goback") ? "I said we'd go back." : Recalls("itflies") ? "I said next time it flies." : "I didn't say anything, that night."); yield return WSay(Ines, Recalls("goback") || Recalls("itflies") ? "You did. Get in the plane." : "You didn't have to. Get in the plane."); if (WingLost) yield break;

            // Out of the back of it, in something that can't fly.
            yield return Curtain(1, 0.7f); yield return BelowBecomes("saltflat"); var up = mine.FlatO + new Vector3(0, 300, 128); BuildHold(up, 0); SaltBelow(); SuitUpBelow(up + Vector3.forward * 3.4f, 180, 5); suitHull = 100; AirSounds.Under("works", 0.6f); yield return PitWait(0.8f); yield return Curtain(0, 1.4f);
            yield return Tell(Ines, "Nine hundred feet over the salt. It doesn't fly, so there's only one part of this you can get wrong."); yield return Tell(Me, "The end."); yield return Tell(Ines, "The end. Let the legs take it. I'm landing behind you with the other case."); AirSounds.Under("breaker", 0.6f); HoldGreen(true); Haptics.Hit(0.4f);
            Goal("parachute", "Green. Walk off the back"); goalAt = up + new Vector3(0, 1, -13); while (suitFly.Pos.y > up.y - 5) yield return null; Goal("warning", "Steer for the mouth of the mine"); float shot = 0, off = 0;
            while (suitOn && suitFly.Now != SuitFlight.Way.Stand)
            {
                goalAt = Salt(6) + Vector3.up; off += Time.deltaTime; if (cargoHold != null) { cargoHold.position += Vector3.forward * 62 * Time.deltaTime; if (off > 4.5f) { Destroy(cargoHold.gameObject); cargoHold = null; } }
                // Somebody down there has looked up.
                if (off > 1.4f && (shot -= Time.deltaTime) < 0) { shot = UnityEngine.Random.Range(0.05f, 0.16f); var gun = Salt(12 + (int)(off * 2) % 4 * 17, (int)(off * 2) % 2 == 0 ? 3 : -3) + Vector3.up * 1.4f; var at = SuitChest + suitFly.Vel * 0.12f + UnityEngine.Random.insideUnitSphere * 7; Bullets.Fired(gun, at + (at - gun).normalized * 60, 2.2f, false); Clip("PocketPet/Audio/guns/bigrifle_" + UnityEngine.Random.Range(1, 5), 0.3f, gun); if (Random_(0.05f)) SuitWound(3, SuitChest, gun); } yield return null;
            }
            if (cargoHold != null) Destroy(cargoHold.gameObject); cargoHold = null; suitHull = 100; flyShake = 1.5f; Haptics.Hit(1); SuitPuffs(suitFly.Pos, false, 34, 3.4f, 10); Sfx("blast", 0.5f);

            // The salt, with everything he keeps on it.
            bool first = true; var from = Salt(34); void Guards()
            {
                foreach (var t in trucks) TruckGone(t); trucks.Clear(); foreach (var (z, s, gun, hp) in new[] { (15f, -3f, "ak47", 80f), (19f, 3f, "ak47", 80f), (9f, 1f, "pkm", 110f), (25f, -2f, "ak47", 80f) }) { var p = mine.FlatAt(z, s) - mine.O; PitFoe(p.x, p.z, gun, hp); } Truck(mine.FlatAt(168), 180, mine.FlatAt(72, -2)); Truck(mine.FlatAt(186), 180, mine.FlatAt(84, 2.4f), 3);
            }
            Guards(); Aside(Ines, "Trucks, behind you, from the border. Pick one up. It's what you're for."); Goal("delivery-truck", "Clear the salt"); yield return DownHere("delivery-truck", "Clear the salt", () => NearestFoe() ?? (trucks.Find(t => t.To != null)?.H.T.position + Vector3.up), () => !PitFight && !trucks.Exists(t => t.To != null), from, 180, Guards);
            var o = mine.FlatO; HoundGround Pack(float z, float tough) => new HoundGround { Den = Salt(z), Yaw = 180, Area = new Rect(o.x - 24, o.z + 6, 48, 170), Tough = tough, Below = true }; suitHull = Mathf.Min(100, suitHull + 40); { var g = Pack(62, 0.75f); g.Read(new List<Rect>(), 0); HoundIn(g); } int had = Save.hounds; for (float t = 0; hound == null && t < 25; t += Time.deltaTime) yield return null; if (hound != null) { if (houndNow == HoundIs.Sleep) HoundWakesUp(); Aside(Ines, "And he's left a dog at the door."); yield return DownHere("shield", "Stop it", () => hound != null ? houndAt + Vector3.up * 2 : (Vector3?)null, () => Save.hounds > had, from, 0, null, dt => { if (hound != null) GoalBar(houndHp / HoundFull, Hud.Coral); }); GoalBar(-1, default); }
            if (first) { first = false; yield return PitWait(1.2f); } Goal("door", "Into the mine"); while (Flat(suitFly.Pos - Salt(-2)).magnitude > 6) { goalAt = Salt(-2) + Vector3.up; if (suitFell) yield return BelowUp(from, 180, null); yield return null; }

            // The gate Teo held. From the other side, this time.
            goalAt = null; yield return Curtain(1, 0.7f); yield return BelowBecomes("climb"); mine.LastGate(0, 0); for (int i = 0; i < mine.PitGates; i++) mine.GateFlips(i); SuitUpBelow(Low(48.5f, 113.8f), 90, 5); yield return PitWait(0.5f); yield return Curtain(0, 1); yield return Tell(Me, "This is where he let go."); var slab = Low(60.2f, 113.8f); yield return LiftLast(slab);
            ines = Mate(Ines, 56.5f, 113, 90); yield return Says(ines, Ines, "Hold it there. Two wedges. That's a minute, no more. Out, and give me the seat.");
            int which = 1; var can = new List<int>(); foreach (int k in new[] { 4, 3, 1 }) if (Save.suits.built.Contains(k)) can.Add(k); if (can.Count > 1) { var ways = new List<(string, string, string)>(); foreach (int k in can) ways.Add((SuitKind.Of(k).Name, k == 4 ? "snowflake" : k == 3 ? "crescent-moon" : "fire", k == 4 ? "It stays cool, and it's hot down there" : k == 3 ? "Dark, and more Splinters" : "The one you know")); yield return Choose("The other case", "Ines has brought one that flies. Which one?", ways.ToArray()); which = can[Mathf.Clamp(chose, 0, can.Count - 1)]; } else which = can.Count > 0 ? can[0] : 1;
            yield return Curtain(1, 0.5f); foreach (var _ in new[] { 0, 1 }) { Sfx("metal_hit", 0.8f); yield return PitWait(0.4f); }
            diggers.Remove(ines); Destroy(ines.Look.gameObject); ines = null; AnvilHolds(Low(62, 114.7f), 90); suitPinned = suitLifts = false; SuitOffBelow(Low(66, 113), 90); You.gameObject.SetActive(false);
            SuitUpBelow(Low(66, 113.4f), 90, which); yield return PitWait(0.5f); yield return Curtain(0, 0.9f); Aside(Ines, "I've got it. It's only nine tons. Go on, before I start thinking about it.");

            // Down, one gate after another.
            for (int i = 7; i >= 0; i--) yield return LevelDown(i);
            goalAt = null; yield return Curtain(1, 0.7f); AirSounds.Under("works", 0.6f); yield return LevelNine(); SuitMoves(Low(10, 49.6f), 90); yield return PitWait(0.5f); yield return Curtain(0, 1);

            // The bottom.
            void Post() { foreach (var (x, z, gun, hp) in new[] { (57.2f, 66.5f, "ak47", 85f), (30f, 49f, "ak47", 85f), (62f, 55f, "ak47", 85f), (74f, 56f, "ak47", 85f), (44f, 52.6f, "pkm", 110f), (50f, 60f, "pkm", 190f) }) PitFoe(x, z, gun, hp); } Post(); Aside(Rusk, "Forty-one! You came back to work!"); yield return DownHere("boxing-glove", "Nobody left to give orders", NearestFoe, () => !PitFight, Low(10, 49.6f), 90, Post); yield return PitWait(1.4f);
            var old = pike; Goal("speech-balloon", "Find Old Pike"); while (old != null && Flat(suitFly.Pos - old.Look.transform.position).magnitude > 5) { goalAt = old.Look.transform.position + Vector3.up; yield return null; } goalAt = null; yield return Says(old, Pike, "I told you to take the boy and go. I didn't say anything about coming back."); yield return Tell(Me, "Where's Teo?"); yield return Says(old, Pike, "Upstairs. Then further than upstairs. The man with the good shoes came himself, sat down on that crate, and asked him what he'd build if he had real steel.");
            yield return Tell(Me, "What did he say?"); yield return Says(old, Pike, "Nothing. He looked at the drawings for a long time. Then he asked for a pencil. They left the same night."); yield return Tell(Ines, "We're too late, then."); yield return Tell(Me, "For him. There are two hundred people down here.");
        }

        /// Nine tons, both arms, and a floor that gives before you do.
        IEnumerator LiftLast(Vector3 at)
        {
            Goal("shield", "Get your hands under it"); goalAt = at + Vector3.up; while (Flat(suitFly.Pos - at).magnitude > 2.6f) yield return null; suitPinned = true; hefted = null; Goal("shield", "Hold the arrow and lift. Let go to cool down"); PlayClip(CarSound.Any("thud"), 1); Haptics.Hit(1); float p = 0, click = 0;
            while (p < 1) { float dt = Mathf.Min(Time.deltaTime, 0.1f); bool push = suitUpNow && suitFly.Heat < 0.985f; suitLifts = true; p = Mathf.Clamp01(p + dt * (push ? 0.17f : -0.07f)); suitFly.Heat = Mathf.Clamp01(suitFly.Heat + dt * (push ? 0.13f : -0.03f)); suitFly.Stand(at, 90); suitYaw = Mathf.MoveTowardsAngle(suitYaw, 90, dt * 90); flyShake = Mathf.Max(flyShake, push ? 0.25f : 0.06f); if (push && (click -= dt) < 0) { click = 0.3f; Sfx("impactPlate_light_000", 0.4f); Bullets.Burst(at + new Vector3(1.6f, 0.2f + p * 3, UnityEngine.Random.Range(-1.6f, 1.6f)), Vector3.up, Vector3.down, Bullets.Kind.Stone, 1.4f); } mine.LastGate(3.3f * Mathf.SmoothStep(0, 1, p), p * 700); GoalBar(p, Hud.Gold); yield return null; }
            GoalBar(-1, default); goalAt = null; Haptics.Hit(1); Sfx("impactPlate_heavy_001", 1);
        }

        static readonly string[] WayDownSay =
        {
            "The cage shaft. One more floor and we're where we started.", "The pump hall. It was a lot of stairs the other way.", "The ore hall. Go over their heads. That's what the ceiling is for.", null, "This is where they sleep. Somebody's still here.",
            "The church. Same rule as last time: mind the saints.", null, "They heard the gate. They've had a year of being told you're dead.",
        };
        IEnumerator LevelDown(int i)
        {
            Vector3 from; float yaw; if (i == 7) { from = Low(66, 113.4f); yaw = 90; } else { var a = mine.PitGateAhead(i); var g = mine.PitGateAt(i) - a * 2.2f; from = Low(g.x - mine.O.x, g.z - mine.O.z); yaw = Yaw(-a); }
            climbAt = i; suitHull = Mathf.Min(100, suitHull + 35); Post(i); if (WayDownSay[i] != null) Aside(Ines, WayDownSay[i]); if (i == 4) { foreach (var (x, z) in new[] { (15f, 92.8f), (20f, 93.4f), (28f, 92.6f), (33f, 93.2f) }) { var d = Prisoner(x, z, 180); d.Look.transform.position = d.Goal; Joins(d); } Aside(Me, "Stay behind me. No? All right. Beside me, then."); }
            if (i == 0) { var shaft = Low(9.4f, 15.9f); yield return DownHere("elevator", "Down the cage shaft to the bottom", () => shaft + Vector3.up, () => Flat(suitFly.Pos - shaft).magnitude < 3.2f, from, yaw, () => Post(0)); FoesGone(); yield break; }
            var gate = mine.PitGateAt(i - 1); var ahead = mine.PitGateAhead(i - 1); yield return DownHere("boxing-glove", "Through the gate to level " + (9 - i), () => gate + ahead * (mine.PitGateOpen(i - 1) ? -3 : 1.4f) + Vector3.up * 1.2f, () => mine.PitGateOpen(i - 1) && Vector3.Dot(suitFly.Pos - gate, ahead) < -1.6f, from, yaw, () => Post(i)); FoesGone();
        }

        /// The ninth level as it is now: nobody of ours but Pike, the workshop door still lying where it fell, and no guards on their rounds.
        IEnumerator LevelNine()
        {
            int which = SuitIs; yield return BelowBecomes("mine"); FillMine(); foreach (var d in diggers.ToArray()) if (d.Guard || d == teo || d == ines) { if (d.Held != null) Destroy(d.Held); if (d.Look != null) Destroy(d.Look.gameObject); diggers.Remove(d); } teo = ines = null; mineSeer = null; NoMule(); SuitUpBelow(Low(10, 49.6f), 90, which); yield return null;
        }

        // ---------- 22. Everybody out ----------

        const int DownThere = 206; float outClock; int outLost;

        IEnumerator EverybodyOut()
        {
            if (!(InMine && mine.Id == "mine" && suitOn))
            {
                if (!InMine) { Goal("shield", "Get into a suit that flies"); while (!(suitOn && !LabBusy && !SuitNow.Heavy) && !WingLost) { goalAt = suitOn ? (Vector3?)null : suit != null ? suit.transform.position : Manor.Rotunda; if (suitOn && SuitNow.Heavy && chipText.text != "Not the Anvil. Ines needs it at the gate") GoalText("Not the Anvil. Ines needs it at the gate"); yield return null; } if (WingLost) yield break; }
                yield return Curtain(1, 0.6f); yield return LevelNine(); yield return PitWait(0.4f); yield return Curtain(0, 0.9f);
            }
            outLost = 0; var old = pike; yield return Says(old, Pike, "Two hundred and six, counting me. Some of them can run. Some of them haven't stood up straight in a year."); yield return Says(old, Pike, "And there's a powder store, if you were thinking about the other thing.");
            yield return Choose("Two hundred and six", "Everybody walks out with you, all nine floors of it. Or the mine never opens again, and not all of them will be quick enough.", ("Everybody", "busts-in-silhouette", "Slowly, and on foot. You go in front"), ("Bring it down", "bomb", "Three charges, ninety seconds, and it's gone for good")); bool fast = chose == 1; Pit.picks.Remove("everybody"); Pit.picks.Remove("blown"); Remember(fast ? "blown" : "everybody");
            if (fast) yield return BlowIt(); else yield return CutLoose(); if (WingLost) yield break; yield return SaltHome(fast);
        }

        static readonly (float x, float z)[] ChainGangs = { (40.4f, 47.4f), (72f, 45f), (92f, 32f), (76f, 58f), (56f, 73f), (24f, 34f) };

        /// Everybody. A fist through each chain, and then up the way you once came, with all of them behind you.
        IEnumerator CutLoose()
        {
            yield return Says(pike, Pike, "Everybody. Well. Then you'd better go first."); var start = suitFly.Pos;
            for (int i = 0; i < ChainGangs.Length; i++)
            {
                int n = i; var g = ChainGangs[i]; var at = Low(g.x, g.z); var pin = new GameObject("Chain").transform; pin.SetParent(mine.transform, false); pin.position = at; ChainPost(pin); void Post() { if (n == 2 || n == 4) { PitFoe(g.x - 5, g.z + 4, "ak47", 85); PitFoe(g.x + 5, g.z + 2, "ak47", 85); } } Post(); bool cut = false; punchAt = -9; var home = Low(ChainGangs[Mathf.Max(0, i - 1)].x, ChainGangs[Mathf.Max(0, i - 1)].z);
                yield return DownHere("boxing-glove", "Break the chain.  " + (i + 1) + " of 6", () => at + Vector3.up, () => cut, home, 0, Post, dt => { if (Flat(suitFly.Pos - at).magnitude < 4.2f && (Time.time - punchAt < 0.4f || torchOn)) cut = true; }); Bullets.Burst(at + Vector3.up * 0.9f, Vector3.up, Vector3.down, Bullets.Kind.Metal, 4); PlayClip(CarSound.Any("crash"), 0.5f); Haptics.Hit(0.8f); foreach (Transform c in pin) if (c.name == "Loop") Destroy(c.gameObject);
                foreach (var d in diggers) if (d != pike && !freed.Contains(d) && d.Look != null && Flat(d.Look.transform.position - at).magnitude < 26) { Joins(d); break; } for (int k = 0; k < (i % 2 == 0 ? 1 : 0); k++) { var d = Prisoner(g.x + 1.4f, g.z + 1, 0); Joins(d); } if (i == 1) Aside(Pike, "That's sixty. Don't look round, they'll want to thank you."); else if (i == 3) Aside(Ines, "How many's that? Say a number. I like numbers."); else if (i == 5) Aside(Me, "That's all of them. We're coming up.");
            }
            var cage = Low(8.5f, 49.6f); yield return DownHere("elevator", "Everybody to the cage shaft", () => cage + Vector3.up, () => Flat(suitFly.Pos - cage).magnitude < 3.4f, start, 90, null); goalAt = null; int gang = Mathf.Min(10, freed.Count + 1); yield return Curtain(1, 0.7f); AirSounds.Under("works", 0.7f); yield return Tell(Pike, "Forty at a time. The ones who can't climb go first.");
            yield return UpAgain(); for (int k = 0; k < gang; k++) Joins(Prisoner(8.4f + k % 3 * 0.9f, 14.6f + k / 3 * 0.9f, 90)); yield return Curtain(0, 0.9f); Aside(Ines, "They've rung somebody. There are trucks. Keep the column moving, and stay in front of it!");
            // They come down to stop you, in the big halls. While there's shooting, the column is what gets hit.
            for (int i = 0; i < 8; i++)
            {
                int n = i; climbAt = i; bool hall = i == 1 || i == 3 || i == 5 || i == 7; void Post() { if (hall) this.Post(n); } Post(); LevelStart(i, out var from, out float yaw); var to = i < 7 ? mine.PitGateAt(i) + mine.PitGateAhead(i) * 1.2f : Low(58, 113.8f); float hurt = 0; suitHull = Mathf.Min(100, suitHull + 35); if (i == 3) Aside(Pike, "Somebody carry him. You, you've got shoulders."); else if (i == 5) Aside(Me, "Heads down past the pillars. I'll be in the middle of the hall. Look at me, not at them."); else if (i == 7) Aside(Ines, "I can hear feet. That's a lot of feet.");
                yield return DownHere(hall ? "shield" : "busts-in-silhouette", hall ? "Keep them off the column" : "Lead them up.  Level " + (8 - i), () => hall && PitFight ? NearestFoe() : to + Vector3.up, () => !(hall && PitFight) && Flat(suitFly.Pos - to).magnitude < 3.6f, from, yaw, Post, dt => { if (PitFight && (hurt += dt) > 9) { hurt = 0; outLost++; Hud.Say("They hit somebody in the column.", Hud.Coral, 2); } if (hall && PitFight) GoalBar(1 - (float)outLost / 30, Hud.Mint); else GoalBar(-1, default); }); GoalBar(-1, default); FoesGone();
            }
            Save.mine.saved = Mathf.Max(170, DownThere - outLost); Save.mine.blown = false; yield return Tell(Ines, "Go under. All of you. Don't touch the slab, and don't thank me, I'm counting."); yield return Curtain(1, 0.8f);
        }

        void ChainPost(Transform on) { var k = new Kit(); Material iron = Shapes.Mat(Shapes.Hex("#4B4744"), 0.5f), rust = Shapes.Mat(Shapes.Hex("#6E4A34"), 0.3f); k.Cyl(iron, Vector3.zero, 0.09f, 1.05f, 12); k.Cyl(rust, Vector3.zero, 0.24f, 0.07f, 14); k.Dome(iron, V3(0, 1.05f, 0), 0.1f, 0.07f, 12, 4); k.Build(on, "Post", true, true); var loop = new GameObject("Loop").transform; loop.SetParent(on, false); var c = new Kit(); for (int e = 0; e < 3; e++) { float a = e * 2.1f; var d = V3(Mathf.Cos(a), 0, Mathf.Sin(a)); for (int i = 0; i < 14; i++) { float t = i / 14f, u = (i + 1) / 14f; Vector3 On(float s) => d * (0.1f + s * 2) + Vector3.up * (0.92f * (1 - s) * (1 - s) + 0.03f); var m = (On(t) + On(u)) / 2; var way = On(u) - On(t); var side = Vector3.Cross(way, i % 2 == 0 ? Vector3.up : d).normalized * 0.026f; c.Tube(iron, On(t) + side, On(u) + side, 0.011f, 5); c.Tube(iron, On(t) - side, On(u) - side, 0.011f, 5); } } c.Build(loop, "Chain", true, true); foreach (var r in on.GetComponentsInChildren<Renderer>()) LightUp(new[] { r }, on.position + Vector3.up); }

        /// The climb again, every gate already lying on the floor, and Ines at the top of it.
        IEnumerator UpAgain()
        {
            int which = SuitIs; yield return BelowBecomes("climb"); for (int i = 0; i < mine.PitGates; i++) { mine.GateFlips(i); mine.GateBreaks(i, true); } mine.LastGate(3.3f, 0); LevelStart(0, out var at, out float yaw); SuitUpBelow(at, yaw, which); AnvilHolds(Low(62, 114.7f), 90); yield return PitWait(0.5f);
        }

        /// Three charges on what holds the roof up, and then you'd better be quick.
        IEnumerator BlowIt()
        {
            yield return Says(pike, Pike, "Then I'll send the quick ones up now, and I'll carry who I can."); foreach (var d in diggers) if (d.Look != null) SendTo(d, Low(8.5f, 49.6f), 270, true); var spots = new[] { Low(62, 55), Low(84, 57), Low(48, 74) };
            for (int i = 0; i < 3; i++)
            {
                int n = i; var at = spots[i]; void Post() { if (n > 0) { PitFoe(at.x - mine.O.x + 5, at.z - mine.O.z + 1, "ak47", 85); PitFoe(at.x - mine.O.x - 4, at.z - mine.O.z + 3, "ak47", 85); } } Post(); float held = 0;
                yield return DownHere("bomb", "Stand still and set the charge.  " + (i + 1) + " of 3", () => at + Vector3.up, () => held > 1.8f, spots[Mathf.Max(0, i - 1)], 0, Post, dt => { held = Flat(suitFly.Pos - at).magnitude < 3 && suitFly.Now == SuitFlight.Way.Stand ? held + dt : 0; GoalBar(held > 0 ? held / 1.8f : -1, Hud.Gold); }); GoalBar(-1, default); var c = WarProps.Put("charge", mine.transform); if (c != null) { c.SetPositionAndRotation(at + Vector3.up * 0.1f, Quaternion.Euler(-90, i * 50, 0)); LightUp(c.GetComponentsInChildren<Renderer>(true), at + Vector3.up); } Sfx("impactPlate_light_000", 0.7f); Haptics.Hit(0.5f);
            }
            FoesGone(); yield return Tell(Me, "They're set."); outClock = 90; bool out_ = false; var cage = Low(8.5f, 49.6f); string Left() => "Out.  " + Mathf.Max(0, Mathf.CeilToInt(outClock)) + " seconds"; Goal("stopwatch", Left()); goalAt = cage + Vector3.up; AirSounds.Under("alarm", 0.6f); while (Flat(suitFly.Pos - cage).magnitude > 3.4f && outClock > 60) { outClock -= Time.deltaTime; GoalText(Left()); yield return null; }
            goalAt = null; yield return Curtain(1, 0.4f); yield return UpAgain(); outClock = Mathf.Max(outClock, 62); float room = outClock; yield return Curtain(0, 0.5f); PitBoom(2.2f); Aside(Pike, "That's the first one! Go! GO!"); float next = 5; int lv = 0; climbAt = 0;
            while (!out_)
            {
                float dt = Time.deltaTime; outClock -= dt; next -= dt; if (chipText.text != Left()) GoalText(Left()); GoalBar(outClock / room, outClock < 15 ? Hud.Coral : Hud.Gold); var to = lv < 7 ? mine.PitGateAt(lv) : Low(60, 113.8f); goalAt = to + Vector3.up * 1.4f; if (Flat(suitFly.Pos - to).magnitude < 3.4f || lv < 7 && Vector3.Dot(suitFly.Pos - to, mine.PitGateAhead(lv)) > 0.5f && Flat(suitFly.Pos - to).magnitude < 14) { if (lv == 7) { out_ = true; break; } lv++; climbAt = lv; if (lv == 4) Aside(Me, "The roof's coming down behind me. Right behind me."); if (lv == 6) Aside(Ines, "I can feel it in the slab. Hurry up."); }
                if (next < 0) { next = Mathf.Lerp(1.1f, 3.4f, outClock / room); PitBoom(Mathf.Lerp(1.6f, 0.7f, outClock / room)); }
                if (outClock <= 0 || suitFell) { yield return BelowUp(Low(10, 15.9f), 90, "I've got you. That was the small charge. Go again, and don't stop to look."); lv = climbAt = 0; outClock = room = 74; Goal("stopwatch", Left()); } yield return null;
            }
            GoalBar(-1, default); goalAt = null; Save.mine.saved = Mathf.Clamp(118 + Mathf.RoundToInt(outClock * 0.9f), 118, 171); Save.mine.blown = true; yield return Tell(Ines, "That's you. Is that everybody?"); yield return Tell(Me, "That's everybody who's coming."); yield return Curtain(1, 0.6f);
        }

        /// Somewhere behind you, a piece of the mountain comes down.
        void PitBoom(float size)
        {
            var back = suitFly.Pos - (suitFly.Vel.sqrMagnitude > 4 ? suitFly.Vel.normalized : SuitAhead) * (16 + size * 5); if (mine.RockAt(back + Vector3.up)) back = Low(back.x - mine.O.x, back.z - mine.O.z); float g = mine.MineFloor(back); back.y = g + 1.5f; Flames.Blast(back, size, g); WarLight.Flash(back + Vector3.up, 22, 26, 0.4f); Sfx("blast", 0.9f); Sfx("blast_b", 0.7f); flyShake = Mathf.Max(flyShake, 0.7f + size * 0.3f); Haptics.Hit(0.7f);
            for (int i = 0; i < 6; i++) { var at = suitFly.Pos + suitFly.Vel * 0.5f + new Vector3(UnityEngine.Random.Range(-4f, 4f), 0, UnityEngine.Random.Range(-4f, 4f)); at.y = suitFly.Pos.y + 3.2f; if (!mine.RockAt(at)) Bullets.Burst(at, Vector3.down, Vector3.up, Bullets.Kind.Stone, 2.4f); }
        }

        // ---------- Across the salt ----------

        /// The same two hundred steps, with everybody this time, and two of his dogs between them and the wire.
        IEnumerator SaltHome(bool blown)
        {
            int which = SuitIs; yield return BelowBecomes("saltflat"); SaltBelow(); SuitUpBelow(Salt(4), 0, which); AnvilHolds(mine.FlatAt(-3.5f), 0); int n = blown ? 7 : 11; var line = new List<Digger>(); for (int i = 0; i < n; i++) { var p = Salt(9 + i * 1.5f, i % 3 - 1); var d = Prisoner(p.x - mine.O.x, p.z - mine.O.z, 0); line.Add(d); } var o = mine.FlatO; yield return PitWait(0.6f); yield return Curtain(0, 1.6f);
            yield return Tell(Ines, blown ? "I'm letting go. There's nothing left in there to come out." : "That's the last pair of feet. I'm letting go."); if (heldBy != null) heldBy.Hold = false; Sfx("blast", 0.7f); PlayClip(CarSound.Any("crash"), 1); flyShake = 1.4f; Haptics.Hit(1); var mouth = mine.FlatAt(-9);
            if (blown) for (int i = 0; i < 5; i++) { var at = mouth + new Vector3((i - 2) * 3.4f, 1 + i % 2 * 2, -2); Flames.Blast(at, 2.2f, mouth.y); WarLight.Flash(at, 40, 34, 0.5f); Sfx("blast_b", 1); flyShake = 1.5f; for (int k = 0; k < 4; k++) Bullets.Burst(at, Vector3.up + Vector3.forward, Vector3.down, Bullets.Kind.Stone, 5); SuitPuffs(at, false, 12, 5, 7); yield return PitWait(0.35f); }
            Aside(Ines, "Now walk them to the wire. This thing doesn't run, I'll be at the back."); float stop = 0; float March() { float back = 1e9f; for (int i = 0; i < line.Count; i++) { var d = line[i]; if (d.Look == null) continue; float z = d.Look.transform.position.z - o.z; back = Mathf.Min(back, z); if (Time.time < stop) { if (!d.There) SendTo(d, d.Look.transform.position); continue; } var to = Salt(Mathf.Min(z + 14, 184 - i % 4), i % 3 - 1); if (z < 178 && (d.There || Flat(d.Goal - d.Look.transform.position).magnitude < 5)) SendTo(d, to, 0, true); } return back; }
            Goal("busts-in-silhouette", "Stay with them"); float t0 = Time.time; while (Time.time - t0 < 9) { March(); goalAt = line[line.Count - 1].Look.transform.position + Vector3.up * 2; if (suitFell) yield return BelowUp(Salt(20), 0, null); yield return null; }
            for (int i = 0; i < 2; i++)
            {
                if (i > 0) HoundStays(); suitHull = Mathf.Min(100, suitHull + 45); var g = new HoundGround { Den = Salt(i == 0 ? 112 : 34), Yaw = i == 0 ? 180 : 0, Area = new Rect(o.x - 24, o.z + 6, 48, 170), Tough = 0.7f + i * 0.15f, Below = true }; g.Read(new List<Rect>(), 0); HoundIn(g); int had = Save.hounds; for (float t = 0; hound == null && t < 25; t += Time.deltaTime) { March(); yield return null; } if (hound == null) { Debug.LogError("[PocketPet] The Hound on the salt never came."); break; }
                if (houndNow == HoundIs.Sleep) HoundWakesUp(); Aside(i == 0 ? Pike : Ines, i == 0 ? "What in God's name is that?" : "There's another one, behind them. Behind them!"); bool told = false; float near = 0;
                yield return DownHere("shield", i == 0 ? "Keep it off them" : "The other one", () => hound != null ? houndAt + Vector3.up * 2 : (Vector3?)null, () => Save.hounds > had, Salt(i == 0 ? 60 : 70), i == 0 ? 0 : 180, null, dt => { if (hound == null) return; GoalBar(houndHp / HoundFull, Hud.Coral); bool by = line.Exists(d => d.Look != null && Flat(d.Look.transform.position - houndAt).magnitude < 24); if (by) { stop = Time.time + 1.5f; if ((near += dt) > 14 && Save.mine.saved > 100) { near = 0; Save.mine.saved--; } } March(); if (!told && houndHp < HoundFull * 0.55f) { told = true; Aside(Me, "Go round it! Go round, keep walking!"); } }); GoalBar(-1, default);
            }
            stop = 0; Goal("house", "The border"); t0 = Time.time; float last = 0; while ((last = March()) < 172 && Time.time - t0 < 80 || Flat(suitFly.Pos - Salt(180)).magnitude > 12) { goalAt = Salt(180) + Vector3.up; if (suitFell) yield return BelowUp(Salt(150), 0, null); yield return null; } goalAt = null; if (!Shooting) Save.Write();
            var first = line.Find(d => d.Look != null); if (first != null) yield return Says(first, Pike, blown ? "It's gone, then. I spent four years wishing it would fall in. I thought I'd feel lighter." : "I counted them past me. All my life I've counted carts. I didn't know you could count people out.");
            yield return Tell(Ines, Save.mine.saved + " people."); yield return Tell(Me, blown ? "There were two hundred and six." : Save.mine.saved >= DownThere ? "All of them." : "It should have been two hundred and six."); yield return Tell(Ines, blown ? "And nobody will ever be put down there again. You can carry both of those. I do." : "Look at them. They're arguing about who gets the front seat of the truck.");
            yield return Tell(CasimirDray, "Very moving. I watched all of it. You may keep the mine, it was never worth much. I kept the only thing in it I wanted."); yield return Tell(Me, "Put Teo on."); yield return Tell(CasimirDray, "He's busy. He's found eleven mistakes in your wings. Shall I tell him you said hello?");
            yield return Curtain(1, 1.2f);
        }
    }
}

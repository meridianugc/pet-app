using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace PocketPet
{
    /// The end of act 1: Teo is caught with one of your parts and says nothing, you get into the Mule for the first time, and then
    /// there are eight levels between you and the night. Every gate you break is kept: blown off your feet, you stand up again at
    /// the last one. Teo holds the wheel of the gate that nobody can hold and walk through. Outside, the suit dies on the salt.
    public partial class Life
    {
        int climbAt; readonly float[] gateHits = new float[8]; int lastHits; bool doorPunched, doorDown, climbUsed; float muleDoorAt = -1; readonly List<Vector3> trail = new List<Vector3>();
        string MuleLevel => mine == null ? "" : mine.Id == "climb" ? (8 - climbAt).ToString() : mine.Id == "mine" ? "9" : "";
        const float GateTakes = 5;

        // ---------- Places ----------

        /// The next place, with everything in this one put away. Only ever while it's dark.
        void MineBecomes(string id)
        {
            var old = mine; workOn = false; PutMineLoad(); goalAt = null; foreach (var f in foes.ToArray()) Remove(f); foes.Clear(); foeSkin.Clear(); HeaviesGone(true); shellBoxes.Clear(); muleDark = 0; gaveUpToast = false; lockFoe = null; foreach (var d in diggers) { if (d.Held != null) Destroy(d.Held); if (d.Look != null) Destroy(d.Look.gameObject); } diggers.Clear(); teo = ines = pike = null; NoMule(); mineSeer = null; mineSeen = 0;
            if (mineMark != null) Destroy(mineMark.gameObject); mineMark = null; mineCell = null; WarLight.End(); FightMap.Stop(); FightMap.Exact = null; FightMap.ExactTops = null; mine = Workplace.Build(transform, id, new Vector3(4800, 0, id == "climb" ? 820 : id == "saltflat" ? 1000 : 420)); ShopIn = mine; TakeDown(ref old);
            WarLight.You = mine.Entry; WarLight.Begin(id == "saltflat", mine.War.Lamps); WarLight.Lamps = 1; WarLight.Moon = id == "saltflat" ? 3 : 1; WarLight.Sea = id == "ice"; WarLight.Storm = id == "aloft"; if (WarLight.Storm) WarLight.Warm = mine.ShipWarm; if (id == "saltflat") CameraRig.Cave = OverTheSalt; else CameraRig.Cave = mine.MineCamera; mineNight = 0; for (int i = 0; i < gateHits.Length; i++) gateHits[i] = 0; lastHits = 0; doorPunched = doorDown = false; muleDoorAt = -1; climbUsed = false; trail.Clear(); MineBounds();
        }
        /// Out there nothing is in the way of the camera but the ground. It stays at your shoulder, the same as inside.
        Vector3 OverTheSalt(Vector3 look, Vector3 cam) { if (mine != null) cam.y = Mathf.Max(cam.y, mine.MineFloor(cam) + 0.3f); return cam; }
        void MineBounds() { You.Grid = mine.Grid; Rig.Bounds = new Rect(mine.O.x - 60, mine.O.z - 60, mine.W + 120, mine.D + 120); }
        void PutDown(Vector3 at, float yaw) { StepInto(mine, at, yaw); MineBounds(); if (Rig.FollowTarget != You.transform) { Rig.FollowTarget = You.transform; Rig.ShoulderPitch = 8; Rig.ShoulderFrom(yaw); Rig.Snap(); } }

        // ---------- What a fist or a flame does to steel ----------

        bool MuleStrikes(Vector3 at, float power, bool cut)
        {
            float near = cut ? 0.35f : 1.25f; if (mine.Id == "mine" && !doorDown && Mathf.Abs(at.x - mine.MineDoorAt.x) < near && Mathf.Abs(at.z - mine.MineDoorAt.z) < 1.5f) { if (!doorPunched && !cut) { doorPunched = true; muleDoorAt = 0; } return true; }
            if (mine.Id != "climb") return false;
            for (int i = 0; i < mine.PitGates; i++)
            {
                if (mine.PitGateOpen(i)) continue; var g = mine.PitGateAt(i); var to = at - g; var a = mine.PitGateAhead(i); if (Mathf.Abs(Vector3.Dot(to, a)) > near || Mathf.Abs(Vector3.Dot(to, Vector3.Cross(Vector3.up, a))) > 1.8f || to.y > 3.3f || to.y < -0.5f) continue;
                gateHits[i] += power; if (gateHits[i] < GateTakes) { mine.GateBend(i, gateHits[i] / GateTakes, cut ? 1 : 0); if (!cut) { Sfx("impactPlate_heavy_001", 0.9f); Bullets.Burst(at, -a + Vector3.up * 0.4f, a, Bullets.Kind.Metal, 2.6f); } return true; }
                mine.GateBreaks(i); PlayClip(CarSound.Any("crash"), 0.8f); Sfx("blast", 0.22f); Haptics.Hit(1); muleShake = 1.2f; for (int k = 0; k < 4; k++) Bullets.Burst(g + Vector3.up * (0.5f + k * 0.7f), a, -a, k % 2 == 0 ? Bullets.Kind.Metal : Bullets.Kind.Stone, 3); return true;
            }
            var l = mine.P0(62, 0, 113.8f); if (mine.LastHigh < 1.5f && Mathf.Abs(at.x - l.x) < near && Mathf.Abs(at.z - l.z) < 2) { if (!cut) { lastHits++; Sfx("impactPlate_heavy_001", 1); Bullets.Burst(at, Vector3.left, Vector3.right, Bullets.Kind.Metal, 2.4f); } return true; } return false;
        }

        /// The steel door of the workshop, going down flat.
        void DoorFallTick(float dt)
        {
            if (muleDoorAt < 0 || doorDown || mine.Id != "mine") return; muleDoorAt += dt / 0.6f; mine.MineDoorGone(Mathf.Min(1, muleDoorAt * muleDoorAt)); if (muleDoorAt < 1) return; mine.MineDoorGone(1); doorDown = true; Sfx("blast", 0.3f); PlayClip(CarSound.Any("crash"), 0.7f); muleShake = 1.3f; Haptics.Hit(1); Bullets.Burst(mine.MineDoorAt + new Vector3(-1.5f, -0.9f, 0), Vector3.up, Vector3.down, Bullets.Kind.Stone, 3);
        }

        // ---------- Whoever comes with you ----------

        /// They keep to where you've already been: a few steps back, and further when there's shooting.
        void TrailTick()
        {
            if (!muleOn || mine.Id == "mine") return; if (trail.Count == 0 || Flat(trail[trail.Count - 1] - muleAt).magnitude > 0.9f) { trail.Add(muleAt); if (trail.Count > 40) trail.RemoveAt(0); }
        }
        void Behind(Digger d, int steps) { if (d == null || d.Look == null || trail.Count == 0) return; var to = trail[Mathf.Clamp(trail.Count - 1 - (PitFight ? steps + 7 : steps), 0, trail.Count - 1)]; float far = Flat(to - d.Look.transform.position).magnitude; if (far > 26) { d.Look.transform.position = d.Goal = to; d.Path = null; return; } if (Flat(to - d.Goal).magnitude > 1.4f && far > 1.2f) SendTo(d, to, -1, far > 2.6f); }
        void Follow() { Behind(teo, 4); Behind(ines, 7); }
        /// Something said on the move: nothing waits for it.
        void Aside(Who w, string line, Digger d = null) => StartCoroutine(Tell(w, line, d?.Look));

        IEnumerator MuleReach(string icon, string text, Vector3 at, float near) { Goal(icon, text); goalAt = at; while (Flat(muleAt - at).magnitude > near) { if (mine.Id == "climb") Follow(); yield return null; } }

        // ---------- 5. The Mule ----------

        IEnumerator TheMule()
        {
            if (mine.Id != "mine" || climbUsed) { yield return Curtain(1, 0.3f); MineBecomes("mine"); FillMine(); ShowMule(); yield return null; yield return null; Resources.UnloadUnusedAssets(); }
            climbUsed = true; Pit.level = Pit.lost = 0; yield return AtBunk(false); mine.MineGate(true, true); mine.MineDoorFalls(1); foreach (string p in new[] { "Legs", "Chest", "ArmL", "ArmR", "Head", "Lamp", "Back" }) if (!Pit.built.Contains(p)) Pit.built.Add(p); ShowMule();
            var rusk = diggers.Find(d => d.Name == Rusk.Name); var other = diggers.Find(d => d.Guard && d != rusk); void Hold(Digger d, float x, float z, float yaw) { if (d == null) return; d.Round = new[] { Dig(x, z) }; d.Leg = 0; d.Hold = 999; SendTo(d, d.Round[0], yaw); }
            SendTo(teo, Dig(43.8f, 50.8f), 80); teo.Look.transform.position = teo.Goal; Hold(rusk, 45.4f, 51.2f, 260); Hold(other, 43.0f, 52.4f, 160); foreach (var d in new[] { rusk, other }) if (d != null) d.Look.transform.position = d.Goal; SendTo(ines, Dig(38.6f, 45.6f), 30); ines.Look.transform.position = ines.Goal; SendTo(pike, Dig(13.6f, 52.6f), 200); pike.Look.transform.position = pike.Goal;
            Sfx("whistle", 0.6f); yield return Curtain(0, 0.9f); yield return PitReach("eyes", "See what the shouting is about", Dig(40.4f, 47.4f), 2.6f); Turn(You.Look, teo.Look.transform.position);
            yield return Tell(Rusk, "This was in your blanket. It's a piston. Who's it for?", rusk?.Look); yield return Tell(Teo, "I like pistons.", teo.Look); yield return Tell(Rusk, "Nine levels down and he makes jokes. Put him in the cage. He can tell the rest of them upstairs.", rusk?.Look);
            SendTo(teo, Dig(6.6f, 50.4f), 90); Hold(rusk, 10.4f, 51.6f, 90); Hold(other, 10.6f, 47.8f, 90); yield return PitWait(1.2f); yield return Says(ines, Ines, "He looked right at you. And he didn't say a word."); yield return ISay("They'll ask him again upstairs."); yield return Says(ines, Ines, "Yes. So it can't be tonight any more. It has to be now.");
            SendTo(ines, Dig(80.8f, 77.2f), 60, true); yield return PitWork("shield", "Get to the suit, behind the steel door", Dig(83.5f, 76.4f), 2.0f, "shield", "Get in", 1);

            // Into it, one piece after another, in the dark of your own helmet.
            cuffed = true; yield return Curtain(1, 0.5f); foreach (string line in new[] { "Left arm. Breathe out.", "Now the other one. Don't lock your knees.", "Helmet. If you smell burning, that's you." }) { Sfx("metal_hit", 0.8f); Sfx("shop_wrench", 0.5f); Haptics.Hit(0.5f); yield return Tell(Ines, line, null); }
            muleBase = 0; MuleUp(Dig(82.9f, 76.2f), 285, 0); mulePinned = true; muleHeat = 0; Sfx("suit_light", 0.7f); yield return Curtain(0, 1.2f); for (float t = 0; t < 1; t += Time.deltaTime / 2.4f) { muleHeat = 0.45f * t; if (Random_(Time.deltaTime * 4)) AirSounds.Under("hiss", 0.3f); yield return null; }
            yield return Says(ines, Ines, "Four hundred pounds. Lift one foot. Now lift the other one."); cuffed = false; mulePinned = false; yield return MuleReach("man-standing", "Walk to the steel door", Dig(69.4f, 79), 2.0f);
            yield return Says(ines, Ines, "You won't fit through that hole."); Goal("boxing-glove", "Punch the door out of the wall"); goalAt = Dig(67.8f, 79); while (!doorDown) yield return null; Pit.door = true;

            // Everybody heard that.
            Sfx("under_alarm", 0.1f); AirSounds.Under("alarm", 0.6f); foreach (var d in diggers.ToArray()) if (d.Guard) { if (d.Held != null) Destroy(d.Held); Destroy(d.Look.gameObject); diggers.Remove(d); } foreach (var d in diggers) if (d != teo && d != ines && d != pike) SendTo(d, Dig(24 + diggers.IndexOf(d) % 5, 36 + diggers.IndexOf(d) % 3), 0, true);
            var first = Dig(70, 79); var spots = new[] { (57.2f, 66.5f, "ak47"), (50f, 60f, "ak47"), (62f, 55f, "ak47"), (74f, 56f, "ak47"), (44f, 52.6f, "pkm") }; void Post() { foreach (var s in spots) PitFoe(s.Item1, s.Item2, s.Item3, 75); } Post(); muleDark = 1; Aside(Ines, "They know. Let them shoot. That's tank plate. Hold the torch down, I opened the valve all the way!", ines);
            Goal("boxing-glove", "Get through the guards"); goalAt = null; float since = Time.time; int left = 5; while (PitFight) { if (muleFell) { yield return StandUp(first, 270, 0, null); Post(); since = Time.time; left = 5; Goal("boxing-glove", "Get through the guards"); } int now = foes.FindAll(f => f.Active).Count; if (now != left) { left = now; since = Time.time; } if (Time.time - since > 75) FoesGone(); var near = foes.Find(f => f.Active); goalAt = near?.Pos; yield return null; }
            muleHull = Mathf.Max(muleHull, 60); SendTo(ines, Dig(13, 49), 270, true); yield return MuleReach("door", "Get Teo out of the cage", Dig(10.2f, 49.6f), 2.6f); yield return Says(teo, Teo, "It looks like a mule. It sounds like a train."); yield return Says(teo, Teo, "I didn't tell them anything."); yield return Tell(Me, "I know. I heard you not saying it.", null);
            yield return Says(pike, Pike, "I'm too old for nine levels. Take the boy and go, forty-one."); SendTo(ines, Dig(6.6f, 48.7f), 90, true); yield return MuleReach("elevator", "Everybody into the cage", Dig(7.5f, 49.6f), 1.5f);
            cuffed = mulePinned = true; AirSounds.Under("works", 0.8f); yield return PitWait(1.2f); yield return Curtain(1, 0.8f); AirSounds.Under("works", 0.6f); yield return Tell(Teo, "Eight. This is easy. Why didn't we do this before?", null); yield return Tell(Rusk, "Cut it. Cut the cable!", null); Sfx("blast", 0.4f); PlayClip(CarSound.Any("crash"), 1); Haptics.Hit(1); yield return PitWait(0.8f); cuffed = mulePinned = false;
        }

        /// Shot to a stop: dark, and on your feet again where it's safe, with the plates you had then.
        IEnumerator StandUp(Vector3 at, float yaw, int lost, string say)
        {
            mulePinned = true; for (float t = 0; t < 1; t += Time.deltaTime / 0.9f) { mule.Slump = t; yield return null; } yield return Curtain(1, 0.5f); foreach (var f in foes.ToArray()) Remove(f); foes.Clear(); foeSkin.Clear(); HeaviesGone(true); lockFoe = null; gaveUpToast = false; mule.Slump = 0; mule.Whole(lost); muleLost = lost; muleHull = 100; muleHeat = muleBase; muleStuckTill = -9; muleFell = false; trail.Clear(); MulePut(at, yaw);
            foreach (var d in new[] { teo, ines }) if (d != null && mine.Id == "climb") { d.Look.transform.position = d.Goal = mine.MineNear(at.x - mine.O.x, at.z - mine.O.z); d.Path = null; } yield return PitWait(0.8f); Sfx("suit_light", 0.6f); yield return Curtain(0, 0.7f); mulePinned = false; if (say != null) Aside(Ines, say, ines);
        }

        // ---------- 6. Nine levels up ----------

        /// Who's waiting on each level, and what somebody says on the way in.
        static readonly (string say, bool teo, (float x, float z, string gun, float hp)[] who)[] Levels =
        {
            ("They cut the cable, so we walk. Eight more, and every gate is shut.", false, new[] { (39f, 12f, "ak47", 70f), (43f, 21f, "ak47", 70f), (47f, 17f, "ak47", 70f) }),
            ("Pump hall. Rifles are nothing. But one of them has a rocket, and that's not nothing.", false, new[] { (84f, 13f, "ak47", 75f), (92f, 24f, "ak47", 75f), (101f, 13f, "rpg", 75f), (100f, 23f, "ak47", 75f) }),
            ("Ore hall. They've dragged the big gun down. Put a pillar between you and it till it stops!", true, new[] { (90f, 60f, "ak47", 75f), (78f, 52f, "ak47", 75f), (72f, 64f, "ak47", 75f), (84f, 66f, "ak47", 75f), (70.5f, 60f, "heavy", 90f) }),
            ("The stores. Somebody piled those bags up for exactly this.", false, new[] { (36f, 52f, "ak47", 80f), (30f, 63f, "ak47", 80f), (21f, 54f, "rpg", 80f), (24f, 65f, "ak47", 80f) }),
            ("This is where they sleep.", true, new[] { (24f, 92.6f, "ak47", 80f), (31f, 92.6f, "ak47", 80f), (12f, 92.8f, "ak47", 80f), (34f, 93.4f, "pkm", 100f) }),
            ("The old miners cut themselves a church, a wall at a time. Try not to break the saints.", true, new[] { (65f, 98f, "ak47", 85f), (72f, 85f, "heavy", 85f), (74f, 96f, "ak47", 85f), (62f, 83f, "ak47", 85f), (66f, 89f, "pkm", 100f) }),
            ("The engines. It's hot enough in there without you. Let it cool between them.", false, new[] { (104f, 84f, "ak47", 85f), (108f, 96f, "rpg", 85f), (99f, 98f, "ak47", 85f), (95f, 84f, "ak47", 85f), (104f, 100f, "pkm", 110f) }),
            ("I can smell outside.", true, new[] { (90f, 113f, "ak47", 85f), (84f, 114.6f, "ak47", 85f), (77f, 113f, "ak47", 85f), (70f, 114.6f, "rpg", 110f) }),
        };

        IEnumerator NineLevelsUp()
        {
            yield return Curtain(1, 0.3f); if (mine.Id != "climb" || climbUsed) { MineBecomes("climb"); yield return null; yield return null; Resources.UnloadUnusedAssets(); } climbUsed = true; Pit.level = Mathf.Clamp(Pit.level, 0, 7);
            for (int i = 0; i < Pit.level && i < mine.PitGates; i++) mine.GateBreaks(i, true); mine.LastGate(0, 0); LevelStart(Pit.level, out var at, out float yaw); teo = Mate(Teo, at.x - mine.O.x - 1.0f, at.z - mine.O.z + 0.6f, yaw); ines = Mate(Ines, at.x - mine.O.x - 1.0f, at.z - mine.O.z - 0.6f, yaw); climbAt = Pit.level; muleBase = Warm(climbAt); MuleUp(at, yaw, Pit.lost); StandInMule(); yield return PitWait(0.5f);
            if (Pit.level == 0) { Bullets.Burst(at + Vector3.up * 2.4f, Vector3.down, Vector3.up, Bullets.Kind.Stone, 3); yield return Curtain(0, 1.2f); yield return Says(teo, Teo, "That's the cable. That was the only cable."); } else yield return Curtain(0, 0.9f);
            while (climbAt < 7) yield return OneLevel(climbAt); yield return LastLevel(); yield return AcrossTheSalt();
        }

        void StandInMule() { ShopIn = mine; MineBounds(); }
        /// How many plates may be gone by this level: some have to last until the salt.
        static int PlatesBy(int level) => 1 + (level + 1) * 5 / 8;
        static float Warm(int level) => 0.05f + level * 0.045f;
        void LevelStart(int i, out Vector3 at, out float yaw) { if (i <= 0) { at = mine.MineNear(10.0f, 15.9f, 0.5f); yaw = 90; return; } var a = mine.PitGateAhead(i - 1); at = mine.PitGateAt(i - 1) + a * 2.2f; at = mine.MineNear(at.x - mine.O.x, at.z - mine.O.z, 0.5f); yaw = Quaternion.LookRotation(a).eulerAngles.y; }
        void Post(int i) { foreach (var w in Levels[i].who) PitFoe(w.x, w.z, w.gun, w.hp); }

        IEnumerator OneLevel(int i)
        {
            climbAt = i; muleBase = Warm(i); int lost = muleLost; Pit.level = i; Pit.lost = lost; if (!Shooting) Save.Write(); LevelStart(i, out var from, out float yaw); Post(i); var l = Levels[i]; Aside(l.teo ? Teo : Ines, l.say, l.teo ? teo : ines); var gate = mine.PitGateAt(i); var ahead = mine.PitGateAhead(i); int falls = 0; float quiet = 0; bool told = false;
            while (true)
            {
                Goal("boxing-glove", "Break the gate to level " + (7 - i)); goalAt = gate - ahead * 1.4f;
                while (!muleFell && !(mine.PitGateOpen(i) && Vector3.Dot(muleAt - gate, ahead) > 1.6f))
                {
                    Follow(); quiet = PitFight ? 0 : quiet + Time.deltaTime; if (!told && quiet > 1.2f && !mine.PitGateOpen(i)) { told = true; if (i == 0) Aside(Ines, "Hit it. Or hold the torch on it, if you've got the heat to spare.", ines); else if (i == 3) Aside(Teo, "I'm counting plates. You're running out of plates.", teo); } if (mine.PitGateOpen(i)) goalAt = gate + ahead * 3; yield return null;
                }
                if (!muleFell) break; if (mine.PitGateOpen(i)) { muleFell = false; muleHull = 25; break; } falls++; gateHits[i] = 0; mine.GateBend(i, 0, 0); yield return StandUp(from, yaw, lost, falls == 1 ? "Up. Get up. It still runs, I can hear it." : "Only the rockets and the big gun. Nothing else down here can touch you. Keep a rock between you and those."); Post(i);
            }
            // Anybody still behind you can stay there. A few hits with a hammer, and on.
            FoesGone(); if (muleLost < PlatesBy(i)) LosePlate(-ahead); muleHull = 100; Sfx("shop_wrench", 0.4f); climbAt = i + 1; Pit.level = i + 1; Pit.lost = muleLost;
        }

        IEnumerator LastLevel()
        {
            climbAt = 7; muleBase = Warm(7); int lost = muleLost; if (!Shooting) Save.Write(); LevelStart(7, out var from, out float yaw); Vector3 At(float x, float z) => mine.MineNear(x, z); var gate = mine.P0(62, 0, 113.8f); Post(7); Aside(Teo, Levels[7].say, teo);
            while (true)
            {
                Goal("boxing-glove", "Fight through to the last gate"); goalAt = At(67, 113.8f); while (!muleFell && (PitFight || muleAt.x > gate.x + 8)) { Follow(); yield return null; } if (!muleFell) break; yield return StandUp(from, yaw, lost, "One more. There's only one more."); Post(7);
            }
            muleHull = 100; yield return Says(teo, Teo, "A hand wheel. It only stays up while somebody's turning it."); SendTo(teo, mine.WheelAt, 0, true, PocketPet.Gesture.Kind.Rail); for (float t = 0; t < 7 && !teo.There; t += Time.deltaTime) yield return null; teo.Look.transform.position = teo.Goal = mine.WheelAt; teo.There = true; teo.Yaw = 0;
            float high = 0, turn = 0, click = 0; SendTo(ines, At(65.4f, 112.6f), 270, true); while (high < 3.3f) { high += Time.deltaTime * 0.62f; turn += Time.deltaTime * 190; if ((click -= Time.deltaTime) < 0) { click = 0.34f; Sfx("metal_hit", 0.22f); AirSounds.Under("works", 0.25f); } mine.LastGate(high, turn); yield return null; } mine.LastGate(3.3f, turn);
            SendTo(ines, At(55, 113.4f), 90, true); foreach (var (x, z) in new[] { (98f, 113f), (95f, 114.6f), (101f, 114f) }) PitFoe(x, z, "ak47", 90); AirSounds.Under("alarm", 0.4f); Aside(Teo, "More of them. Go under. I've got it.", teo); Goal("man-standing", "Go under the gate"); goalAt = At(57.6f, 113.8f);
            while (muleAt.x > gate.x - 2.4f) { if (muleFell) { muleFell = false; muleHull = 30; } yield return null; }
            mulePinned = true; goalAt = null; yield return Tell(Teo, "One of us has to hold it, and I can count. Go on, forty-one.", teo.Look); for (float v = 0; high > 0;) { v += Time.deltaTime * 13; high = Mathf.Max(0, high - v * Time.deltaTime); mine.LastGate(high, turn); yield return null; }
            Sfx("blast", 0.5f); PlayClip(CarSound.Any("crash"), 1); Haptics.Hit(1); muleShake = 1.6f; for (int k = -2; k <= 2; k++) Bullets.Burst(gate + new Vector3(-0.3f, mine.MineFloor(gate) + 0.1f, k * 0.7f), Vector3.up + Vector3.left, Vector3.down, Bullets.Kind.Stone, 2.6f); FoesGone(); if (teo != null) { diggers.Remove(teo); Destroy(teo.Look.gameObject); teo = null; } mulePinned = false;
            yield return Tell(Me, "Teo!", null); lastHits = 0; Goal("boxing-glove", "Get him out"); goalAt = At(60.4f, 113.8f); for (float t = 0; t < 16 && lastHits < 4; t += Time.deltaTime) yield return null; yield return Tell(Teo, "It's a foot thick! Come back with something that flies!", null); yield return Tell(Rusk, "Hands. Let me see his hands.", null);
            Goal("man-standing", "He's alive"); goalAt = null; yield return Says(ines, Ines, "They need him alive. He's the only one who knows how it was built. Now walk."); Remember("teo"); trail.Clear(); Aside(Ines, "He knew. When he took the wheel, he knew.", ines); yield return PitWait(2.5f); yield return AtTheMouth(gate); SendTo(ines, At(47, 113.2f), 270, true); Goal("door", "Out"); goalAt = At(45, 113.8f); while (muleAt.x > mine.O.x + 47.5f) yield return null; mulePinned = true; Pit.lost = muleLost; yield return Curtain(1, 1.4f);
        }

        /// White salt, black water, a fence at the far end. The suit gives out about half way.
        IEnumerator AcrossTheSalt()
        {
            int lost = Mathf.Clamp(muleLost, 3, 6); MineBecomes("saltflat"); yield return null; yield return null; Resources.UnloadUnusedAssets(); ines = Mate(Ines, 31.6f, 15, 0); muleBase = 0; MuleUp(mine.FlatAt(0.5f), 0, lost); StandInMule(); muleHeat = 0.6f; muleHull = 14; Vector3 On(float z, float side = 0) { var p = mine.FlatAt(z, side); return mine.MineNear(p.x - mine.O.x, p.z - mine.O.z); } float Z() => (muleOn ? muleAt : You.transform.position).z - mine.FlatO.z;
            void Beside(float ahead, bool run) { if (ines == null) return; var to = On(Mathf.Min(Z() + ahead, 184), 1.3f); if (Flat(to - ines.Goal).magnitude > 2.5f) SendTo(ines, to, 0, run); }
            StartCoroutine(MineBurns()); yield return PitWait(0.8f); yield return Curtain(0, 2.2f); Aside(Ines, "Air. I'd forgotten it was cold.", ines); Goal("man-standing", "Walk to the border"); goalAt = On(40); bool lamp = false, claw = false, said = false; float next = 12;
            while (Z() < 72)
            {
                float z = Z(); Beside(3, z > 30 ? false : true); goalAt = On(Mathf.Max(40, z + 30)); muleTired = Mathf.Lerp(1, 0.32f, Mathf.InverseLerp(18, 72, z)); muleHeat = Mathf.Max(muleHeat, Mathf.Lerp(0.6f, 0.06f, z / 72)); if (z > next) { next += 13; LosePlate(new Vector3(Random_(0.5f) ? 1 : -1, 0, -0.4f)); if (Random_(0.6f)) Steam(1); }
                if (!said && z > 26) { said = true; Aside(Ines, "You're leaving it behind you. A piece at a time.", ines); } if (!claw && z > 50) { claw = true; mule.Drop("PlateForeR", 0, Vector3.right, mine.transform); mule.Drop("ForeR", mine.O.y, Vector3.right, mine.transform); Sfx("impactPlate_heavy_001", 0.9f); muleShake = 0.6f; Aside(Me, "There goes the arm.", null); } if (!lamp && z > 63) { lamp = true; mule.Drop("Lamp", 0, Vector3.left, mine.transform); Sfx("glass_break", 0.3f); } yield return null;
            }
            // It goes down on its knees and that's all it had.
            mulePinned = true; goalAt = null; AirSounds.Under("hiss", 0.8f); for (float t = 0; t < 1; t += Time.deltaTime / 2.6f) { mule.Slump = t; muleHeat = Mathf.Lerp(0.1f, 0.03f, t); if (t > 0.55f && t - Time.deltaTime / 2.6f <= 0.55f) { Sfx("impactPlate_heavy_001", 0.8f); muleShake = 0.9f; Haptics.Hit(0.8f); } yield return null; }
            yield return Says(ines, Ines, "That's it. That was the last of the salt."); yield return PitWork("man-standing", "Climb out", muleAt, 3, "door", "Climb out", 1); yield return Curtain(1, 0.5f); var beside = On(Z() + 1.2f, 1.6f); mule.Slump = 1; mule.Heat = 0; MuleOff(); mule.Shine(0.06f); PutDown(beside, 0); You.Look.LookAt = null; yield return PitWait(0.7f); yield return Curtain(0, 1.2f);
            yield return ISay("It got us further than it had any right to."); yield return Says(ines, Ines, "Leave it. They'll find it in the morning, and they'll never work out how."); Goal("man-standing", "Go on without it"); float saidAt = 0; int line = 0;
            var lines = new (Who w, string s)[] { (Ines, "Forty guards, and they'll wake up tomorrow with one prisoner fewer than two."), (Me, "They have Teo."), (Ines, "They have Teo because he let them. He hates being told he's brave, so don't."), (Me, "How long can he hold out?"), (Ines, "Rusk will want one built. Teo will build it badly, for as long as he can.") };
            while (Z() < 176) { float z = Z(); Beside(4, You.Run); goalAt = On(Mathf.Min(182, z + 34)); if (mule != null) mule.Shine(z < 120 ? 0.06f : 0); if (line < lines.Length && z > 82 + line * 15 && Time.time > saidAt) { saidAt = Time.time + 4.2f; var l = lines[line++]; Aside(l.w, l.s, l.w == Ines ? ines : null); } yield return null; }
            goalAt = null; Goal("house", "The border"); SendTo(ines, On(181, 1.2f), 200, true); for (float t = 0; t < 5 && !ines.There; t += Time.deltaTime) yield return null; yield return Says(ines, Ines, "There. One more step and nobody can sell you anything but coffee.");
            yield return Choose("At the wire", "Behind you there's a light over the mine. Ines waits with one foot in another country.", ("We go back for him", "shield", "As soon as there's something to go back in"), ("Next time it flies", "airplane", "And it won't fall apart"), ("Say nothing", "eyes", "She can see it from here")); foreach (var w in new[] { "goback", "itflies", "silent" }) Pit.picks.Remove(w); Remember(new[] { "goback", "itflies", "silent" }[Mathf.Clamp(chose, 0, 2)]);
            yield return Says(ines, Ines, chose == 0 ? "Good. I was going to say it if you didn't." : chose == 1 ? "Then you'll need better steel, a better salt, and me." : "I thought so. I'll bring the salt."); yield return PitReach("house", "Step across", On(186.5f), 2.2f); cuffed = true;
        }
    }
}

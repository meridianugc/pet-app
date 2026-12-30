using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The bank vault in the mountain outside Zurich. By day the round door stands open and people come to look at the gold.
    /// At seven it shuts. After that there are two ways in: a drill, which is quick and which the night porter hears, or the
    /// wheel itself, if you've got to know the man who built the lock. He plays chess in the square every morning. Three
    /// bags at most, four curtains of light, guards on their rounds; a dealer pays once you're far enough away. The place
    /// itself is in CityZurich.cs.
    public partial class Life
    {
        class BankGuard { public Avatar Body; public Vector3[] Way; public int To, Dir = 1; public Vector3 Place; public float Wary, Wait, Look; public bool Porter; }
        readonly List<BankGuard> tresorGuards = new List<BankGuard>(); readonly List<Avatar> tresorPeople = new List<Avatar>(); readonly List<Beam> tresorBeams = new List<Beam>(); readonly List<Zurich.Gold> tresorBags = new List<Zurich.Gold>(); readonly List<GameObject> tresorStuds = new List<GameObject>();
        bool tresorHere, tresorNight, tresorAlarm, tresorOpen, tresorDrill, tresorWheel; float tresorSwing, tresorCut, tresorCaught, tresorRing, tresorHint, tresorLastX, tresorTap; Light tresorRed; Avatar tresorEmil;

        const int BankBags = 3, EmilGames = 3; const float DrillTime = 30;
        static int BankPay(Zurich.Gold g) => g.Worth / 100 * (g.Worth > 1000000 ? 9 : 16);      // bars melt down, a famous stone doesn't
        bool BankShut => Save.minute >= 19 * 60 || Save.minute < 8 * 60;
        bool BankKnows => Save.emil >= EmilGames;
        static Vector3 BankAt(float u, float v) => Zurich.W3(Zurich.VX - v, 0, Zurich.VZ + u);
        static Rect BankRoom => Rect.MinMaxRect(Zurich.W3(Zurich.VX - Zurich.VD, 0, 0).x, Zurich.W3(0, 0, Zurich.VZ - Zurich.VW).z, Zurich.W3(Zurich.VX, 0, 0).x, Zurich.W3(0, 0, Zurich.VZ + Zurich.VW).z);
        static Vector3 EmilAt => Zurich.W3(-134.6f, 0, -76);

        void WireVault(Abroad.Land land)
        {
            tresorBags.Clear(); tresorHere = tresorAlarm = false; tresorCut = 0; tresorSwing = -1;
            var wheel = SpotThing(land.Root, "bankdoor", "The round door", new Aurelia.DoorSpot { Door = BankAt(0, 16.2f), Stand = BankAt(0, 14.4f), Face = 270, Ok = true }, new Vector3(4.6f, 4.8f, 0.8f));
            wheel.Add(new Act { Name = "Turn the wheel to Emil's rhythm", Minutes = 2, Anim = "pickup", Blocked = s => !BankShut || tresorOpen ? "It stands open" : !BankKnows ? "Forty tons and one wheel. Somebody must know how it's turned" : tresorAlarm ? "Not now!" : null, OnDone = l => l.BankWheel() });
            wheel.Add(new Act { Name = "Put a drill to it", Minutes = 1, Anim = "pickup", Blocked = s => !BankShut || tresorOpen ? "It stands open" : tresorDrill ? "It's cutting" : tresorAlarm ? "Not now!" : null, OnDone = l => l.BankDrill() });
            wheel.Add(new Act { Name = "Admire the lock", Minutes = 5, Main = Need.Fun, Gain = 8, Trains = Skill.Mechanic, Xp = 12, Anim = "idle", Line = "Signed in tiny letters by the hinge: E. Bucher, 1961. He's still around, they say. Plays chess up at the Lindenhof." });
            foreach (var bar in Zurich.Treasure)
            {
                var g = bar; var at = new Vector3(g.At.x, 0, g.At.z); var side = g.At.z > Zurich.W3(0, 0, Zurich.VZ).z + 1 ? Vector3.back : g.At.z < Zurich.W3(0, 0, Zurich.VZ).z - 1 ? Vector3.forward : Vector3.right;
                var t = SpotThing(land.Root, "gold" + g.Name, g.Name, new Aurelia.DoorSpot { Door = at, Stand = at + side * 1.4f, Face = Quaternion.LookRotation(-side).eulerAngles.y, Ok = true }, new Vector3(1.8f, 2.1f, 1.2f));
                t.Add(new Act { Name = "Look, don't touch", Minutes = 5, Main = Need.Fun, Gain = 10, Trains = Skill.Business, Xp = 10, Anim = "idle", Line = "It's heavier than you think. Everybody says that.", Blocked = s => GoldGone(g) ? "Only dust where it stood" : null });
                t.Add(new Act { Name = "Load it up", Minutes = 1, Anim = "pickup", Blocked = s => GoldGone(g) ? "It's already gone" : !BankShut ? "Eleven people are watching you" : tresorBags.Count >= BankBags ? "You can't carry any more" : null, OnDone = l => l.TakeGold(g) });
                g.Go.SetActive(!GoldGone(g));
            }
            var emil = SpotThing(land.Root, "emil", "Emil Bucher", new Aurelia.DoorSpot { Door = EmilAt, Stand = EmilAt + new Vector3(0, 0, -1.3f), Face = 0, Ok = true }, new Vector3(1.4f, 2, 1));
            emil.Add(new Act { Name = "Play him a game", Minutes = 45, Main = Need.Fun, Gain = 22, Also = new[] { (Need.Social, 24f) }, Trains = Skill.Charisma, Xp = 20, Anim = "idle", Blocked = s => !EmilOut ? "He's here from 9 to 5" : Save.emilDay == Save.day ? "One game a day, he says. Come back tomorrow" : null, OnDone = l => l.EmilGame() });
        }

        bool EmilOut => Save.minute >= 9 * 60 && Save.minute < 17 * 60;
        bool GoldGone(Zurich.Gold g) => Save.goldGone.Contains(g.Name) || tresorBags.Contains(g);

        void EmilGame()
        {
            if (!EmilOut || Save.emilDay == Save.day) return; Save.emilDay = Save.day; Save.emil++;
            string line = Save.emil == 1 ? "You lose politely. I like that. Fifty years I built locks, you know. Nobody asks." : Save.emil == 2 ? "The big one in the mountain, that's mine. The Zwickys never even wrote to thank me." : Save.emil == EmilGames ? "Listen. Three left, let it breathe, one right, and lean on it. It makes no sound at all. Now, your move." : "Check. You still turn it too fast, I can see it in your hands.";
            if (tresorEmil != null) NpcLine(tresorEmil, line, 6); else Hud.Say(line, Hud.Gold, 5);
            if (Save.emil == EmilGames) { Sfx("jingle_skill", 0.6f); Toast("Emil told you how the wheel in the mountain turns. The round door opens for you now, without a sound."); }
        }

        void BankWheel() { if (!tresorHere || tresorOpen || !BankShut || !BankKnows) return; tresorWheel = true; tresorOpen = true; Sfx("lock_open", 0.5f); Hud.Say("Not a sound.", Hud.Gold, 2); }

        void BankDrill()
        {
            if (!tresorHere || tresorOpen || !BankShut) return; tresorDrill = true; Hud.Say("Stay with it. The porter sleeps, but not that deeply: stop when he stirs.", Hud.Gold, 4);
        }

        void TakeGold(Zurich.Gold g)
        {
            if (GoldGone(g) || !tresorHere) return; tresorBags.Add(g); g.Go.SetActive(false); Sfx("impactGeneric_light_002", 0.6f);
            if (g.Worth > 1000000) BankAlarm("The case was wired."); else Hud.Say(tresorBags.Count == BankBags ? "That's all you can carry. Out!" : "One bag. Your arms can take " + (BankBags - tresorBags.Count) + " more.", Hud.Gold, 3);
        }

        void BankAlarm(string why)
        {
            if (tresorAlarm) return; tresorAlarm = true; tresorRing = 0; tresorDrill = false; Hud.Say(why + " Run!", Hud.Coral, 3); foreach (var g in tresorGuards) g.Wary = 1; if (tresorGuards.Count > 0) NpcLine(tresorGuards[0].Body, "Halt! Stehen bleiben!", 2.5f);
        }

        void VaultLeave()
        {
            if (!tresorHere) return; tresorHere = tresorAlarm = tresorDrill = false; AirSounds.Ride("lift", 0); foreach (var g in tresorGuards) if (g.Body != null) Destroy(g.Body.gameObject); foreach (var v in tresorPeople) if (v != null) Destroy(v.gameObject); foreach (var b in tresorBeams) if (b.Go != null) Destroy(b.Go); foreach (var s in tresorStuds) if (s != null) Destroy(s); if (tresorRed != null) Destroy(tresorRed.gameObject); tresorGuards.Clear(); tresorPeople.Clear(); tresorBeams.Clear(); tresorStuds.Clear();
        }

        void VaultTick()
        {
            var land = Abroad.Here; if (land == null || land.Id != "zurich" || !land.Built || land.Root == null) { VaultLeave(); tresorBags.Clear(); tresorSwing = -1; if (tresorEmil != null) Destroy(tresorEmil.gameObject); return; }
            float dt = Time.deltaTime; if (Zurich.RoundDoor == null) return; var me = InCar && MyCar != null ? MyCar.transform.position : You.transform.position;
            if (Save.goldGone.Count > 0 && Save.day - Save.goldDay >= 7) { Save.goldGone.Clear(); foreach (var g in Zurich.Treasure) if (g.Go != null && !tresorBags.Contains(g)) g.Go.SetActive(true); }
            // Emil and his board.
            float far = Flat(me - EmilAt).magnitude; if (tresorEmil == null && EmilOut && far < 90) { tresorEmil = Avatar.Spawn(land.Root, "OldClassy_Male", 1, 2, 3, 1, "Emil Bucher"); tresorEmil.transform.position = EmilAt; tresorEmil.transform.rotation = Quaternion.Euler(0, 75, 0); tresorEmil.Play("idle", false, true); } else if (tresorEmil != null && (!EmilOut || far > 120)) Destroy(tresorEmil.gameObject);
            // The round door: open by day, or once you've got it open. It takes its time.
            if (!BankShut) tresorOpen = true; else if (!tresorHere) { tresorOpen = false; tresorCut = 0; }
            float goal = tresorOpen ? 1 : 0; if (tresorSwing < 0) { tresorSwing = goal; BankWalls(land); } else if (tresorSwing != goal) { bool was = tresorSwing > 0.6f; tresorSwing = Mathf.MoveTowards(tresorSwing, goal, dt / 3.5f); if (was != tresorSwing > 0.6f) BankWalls(land); }
            Zurich.RoundDoor.rotation = Quaternion.Euler(0, 270 - 108 * Mathf.SmoothStep(0, 1, tresorSwing), 0);
            var room = BankRoom; var c = room.center; float away = Mathf.Max(Mathf.Abs(me.x - c.x) - room.width / 2, Mathf.Abs(me.z - c.y) - room.height / 2);
            if (tresorBags.Count > 0 && away > 130) { SellGold(); VaultLeave(); return; }
            if (away > 150) { VaultLeave(); return; } if (away > 90 && !tresorHere) return;
            bool inside = room.Contains(new Vector2(me.x, me.z)) && !InCar && me.y < 6; if (tresorHere && tresorNight != BankShut && tresorBags.Count == 0 && !tresorAlarm && !inside) VaultLeave();
            if (!tresorHere) OpenVault(land);
            foreach (var g in tresorGuards) { if (g.Body != null) BankRound(g, me, inside, dt); if (!tresorHere) return; }
            DrillTick(me, dt); BankBeamsTick(me, inside);
            if (tresorNight && inside && !tresorAlarm && (tresorHint -= dt) <= 0) { tresorHint = 9999; Hud.Say(BankKnows ? "The porter's asleep. Keep out of the flashlight." : "The porter's asleep, one guard walks through. Wait until he's gone.", Hud.Gold, 4); }
            if (!tresorAlarm) return;
            if (tresorRed == null) { tresorRed = new GameObject("Alarm light").AddComponent<Light>(); tresorRed.transform.SetParent(land.Root, false); tresorRed.type = LightType.Point; tresorRed.range = 40; tresorRed.color = Shapes.Hex("#FF3B2E"); tresorRed.shadows = LightShadows.None; }
            tresorRed.transform.position = new Vector3(Mathf.Clamp(me.x, room.xMin, room.xMax), 7, c.y); tresorRed.intensity = 14 * (0.5f + 0.5f * Mathf.Sin(Time.time * 7));
            if ((tresorRing -= dt) <= 0) { tresorRing = 6; if (away < 60) AirSounds.Under("alarm", 0.6f); }
            if (tresorBags.Count == 0 && away > 60) { tresorAlarm = false; foreach (var g in tresorGuards) g.Wary = 0; if (tresorRed != null) Destroy(tresorRed.gameObject); }
        }

        /// What stops you is where the door is: across the hole, or swung out into the lobby.
        void BankWalls(Abroad.Land land)
        {
            bool open = tresorSwing > 0.6f; for (int i = 0; i < land.Solids.Count && i < land.Tall.Count; i++) { bool shut = land.Solids[i] == Zurich.DoorShut, swung = land.Solids[i] == Zurich.DoorSwung; if (shut || swung) land.Tall[i] = shut != open ? new Vector2(-5, 8) : new Vector2(1e6f, 1e6f + 1); }
        }

        void DrillTick(Vector3 me, float dt)
        {
            bool near = tresorDrill && !tresorOpen && Flat(me - BankAt(0, 15)).magnitude < 3.6f && !InCar; if (tresorDrill && !near) { tresorDrill = false; AirSounds.Ride("lift", 0); }
            if (near)
            {
                tresorCut += dt; AirSounds.Ride("lift", 1); if ((tresorTap -= dt) <= 0) { tresorTap = UnityEngine.Random.Range(0.5f, 1.1f); Sfx("impactGeneric_light_002", 0.25f); }
                if (tresorCut >= DrillTime) { tresorDrill = false; tresorOpen = true; AirSounds.Ride("lift", 0); Sfx("lock_open", 0.8f); Hud.Say("Through. The door's coming round.", Hud.Gold, 3); }
            }
            // The studs round the door light up one by one as the drill eats its way in.
            int lit = tresorOpen ? 0 : Mathf.FloorToInt(tresorCut / DrillTime * tresorStuds.Count); for (int i = 0; i < tresorStuds.Count; i++) if (tresorStuds[i].activeSelf != i < lit) tresorStuds[i].SetActive(i < lit);
        }

        void OpenVault(Abroad.Land land)
        {
            tresorHere = true; tresorNight = BankShut; tresorAlarm = false; tresorHint = 0.5f; tresorLastX = You.transform.position.x;
            // The porter at his desk, one who walks through the lobby and out again, one along the front. By day two who only stand there.
            var ways = tresorNight ? new[] { new[] { BankAt(11.5f, 10.4f) }, new[] { BankAt(0, -24), BankAt(0, 5), BankAt(-6, 13), BankAt(0, 14), BankAt(4.6f, 10.6f), BankAt(0, 5) }, new[] { BankAt(-17, -9), BankAt(17, -9) } } : new[] { new[] { BankAt(11.5f, 10.4f) }, new[] { BankAt(-4.6f, 15) }, new[] { BankAt(3, 60) } };
            for (int i = 0; i < ways.Length; i++)
            {
                var body = Avatar.Spawn(land.Root, i % 2 == 0 ? "Casual3_Male" : "Casual3_Female", i, i + 2, 102, 102, i == 0 ? "Porter" : "Bank guard"); body.Mirror = true; ArmyKit.Hat(body, ArmyKit.Police); var g = new BankGuard { Body = body, Way = ways[i], Porter = tresorNight && i == 0 }; body.transform.position = ways[i][0]; body.transform.rotation = Quaternion.Euler(0, 90, 0); body.Play("idle", false, true); tresorGuards.Add(g);
                if (tresorNight && i > 0) { var t = new GameObject("Flashlight").AddComponent<Light>(); t.transform.SetParent(body.transform, false); t.transform.localPosition = new Vector3(0.24f, 1.15f, 0.35f); t.transform.localRotation = Quaternion.Euler(7, 0, 0); t.type = LightType.Spot; t.spotAngle = 50; t.range = 18; t.intensity = 7; t.color = Shapes.Hex("#FFF4DA"); t.shadows = LightShadows.None; }
            }
            if (!tresorNight) { for (int i = 0; i < 6; i++) { var look = Avatar.Bodies[i % 5]; var v = Avatar.Spawn(land.Root, look.model, i % 6, i % 8, i % 5, i % 4, "Visitor"); float side = i % 2 == 0 ? -1 : 1; v.transform.position = BankAt(side * 1.6f, 25 + i * 6.3f); v.transform.rotation = Quaternion.LookRotation(new Vector3(-0.3f, 0, side)); v.Play("idle", false, true); tresorPeople.Add(v); } return; }
            var red = Shapes.Glow(Shapes.Hex("#FF2A1E")); foreach (float v in Zurich.Beams)
            {
                var k = new Kit(); foreach (float y in new[] { 0.35f, 0.95f, 1.55f }) k.Tube(red, new Vector3(0, y, -Zurich.VW + 1), new Vector3(0, y, Zurich.VW - 1), 0.012f, 5, false); var go = k.Build(land.Root, "Beams", false, true); go.transform.position = BankAt(0, v); tresorBeams.Add(new Beam { X = go.transform.position.x, At = UnityEngine.Random.Range(0f, 5f), Go = go });
            }
            var spark = Shapes.Glow(Shapes.Hex("#FFB43A")); for (int i = 0; i < 24; i++) { float a = Mathf.PI / 2 - i * Mathf.PI / 12; var k = new Kit(); k.Dome(spark, Vector3.zero, 0.13f, 0.13f, 8, 3); var go = k.Build(land.Root, "Stud", false, true); go.transform.position = BankAt(Mathf.Cos(a) * 3.1f, 16.5f) + Vector3.up * (2.4f + Mathf.Sin(a) * 2.9f - 0.06f); go.SetActive(false); tresorStuds.Add(go); }
        }

        void BankBeamsTick(Vector3 me, bool inside)
        {
            foreach (var b in tresorBeams) { float t = Mathf.Repeat(Time.time + b.At, 5); b.On = t < 3; bool shown = !tresorAlarm && (b.On || t > 4.6f && Mathf.Repeat(t, 0.13f) < 0.06f); if (b.Go.activeSelf != shown) b.Go.SetActive(shown); if (b.On && inside && !tresorAlarm && (tresorLastX - b.X) * (me.x - b.X) <= 0 && Mathf.Abs(tresorLastX - me.x) < 3 && tresorLastX != me.x) BankAlarm("You walked through a beam."); }
            tresorLastX = me.x;
        }

        void BankRound(BankGuard g, Vector3 me, bool inside, float dt)
        {
            var t = g.Body.transform; var p = t.position; float d = Flat(me - p).magnitude; Vector3 goal = p; float speed = 0; var room = BankRoom; bool gIn = room.Contains(new Vector2(p.x, p.z));
            if (tresorAlarm)
            {
                goal = me; speed = tresorBags.Count > 0 || inside ? 4.9f : 0; if (d < 1.15f && !InCar) { tresorCaught += dt; if (tresorCaught > 0.25f) { CaughtInVault(g); return; } } else if (d < 3) tresorCaught = Mathf.Max(0, tresorCaught - dt * 0.2f);
                // Through the front door, and through the round one, not through the walls.
                float gv = BankAt(0, 0).x - p.x, mv = BankAt(0, 0).x - me.x; foreach (float w in gv < mv ? new[] { 0f, Zurich.VDoor + 0.8f } : new[] { Zurich.VDoor + 0.8f, 0f }) if ((gv < w) != (mv < w)) { float u = p.z - BankAt(0, 0).z, on = gv < w ? 2.4f : -2.4f; goal = Mathf.Abs(u) > 1.6f ? BankAt(0, w - on * (Mathf.Abs(gv - w) < 1.6f ? 0.9f : 1)) : BankAt(0, w + on); break; }
            }
            else if (g.Porter)
            {
                // Asleep in his chair; the drill gets to him little by little.
                bool hears = tresorDrill; g.Wary = Mathf.Max(0, g.Wary + (hears ? dt * 0.047f : inside && d < 1.8f ? dt * 0.25f : -dt * 0.09f)); if (g.Wary >= 1) { BankAlarm("The porter's awake."); return; } g.Look -= dt; if (g.Wary > 0.6f && g.Look <= 0) { g.Look = 5; NpcLine(g.Body, "Hm? Isch öpper da?", 2); } else if (g.Look <= 0 && d < 16) { g.Look = 7; NpcLine(g.Body, "Zzz…", 2); }
            }
            else
            {
                float see = tresorNight && (inside || tresorBags.Count > 0) && !InCar ? Notices(p, t.forward, me, gIn == inside ? 20 : 12) : 0; if (tresorNight && tresorDrill && d < 14) see = Mathf.Max(see, 0.5f); if (gIn && tresorOpen && tresorNight && tresorSwing > 0.3f && BankAt(0, 0).x - p.x > 4) see = Mathf.Max(see, 0.16f);      // he sees the door standing open
                if (see > 0) { g.Wary += see * dt; g.Place = me; g.Look = 3; if (g.Wary >= 1) { BankAlarm("They saw you."); return; } } else { g.Wary = Mathf.Max(0, g.Wary - dt * 0.12f); g.Look -= dt; }
                if (g.Wary > 0.35f && g.Look > 0) { if (see > 0 && g.Wary - see * dt <= 0.35f) NpcLine(g.Body, "Wär isch da?", 1.8f); Face(t, g.Place - p, dt); }
                else if (g.Way.Length > 1) { goal = g.Way[g.To]; speed = 1.15f; if (g.Wait > 0) { g.Wait -= dt; speed = 0; } else if (Flat(goal - p).magnitude < 0.5f) { g.To = (g.To + 1) % g.Way.Length; g.Wait = g.To == 1 ? UnityEngine.Random.Range(14f, 24f) : UnityEngine.Random.Range(0.3f, 3f); } }
            }
            var to = Flat(goal - p); if (speed > 0 && to.magnitude > 0.3f)
            {
                var step = to.normalized; Face(t, step, dt); foreach (float a in new[] { 0f, 35, -35, 75, -75 }) { var q = p + Quaternion.Euler(0, a, 0) * step * Mathf.Min(to.magnitude, speed * dt); if (!WalkableHere(q)) continue; t.position = q; break; } g.Body.Play(speed > 3 ? "run" : "walk", false, true); g.Body.SetRate(1);
            }
            else g.Body.Play("idle", false, true);
        }

        void CaughtInVault(BankGuard g)
        {
            tresorCaught = 0; NpcLine(g.Body, "So. Das wär's.", 2); foreach (var b in tresorBags) b.Go.SetActive(true); int fine = Mathf.Min(Save.money, tresorBags.Count > 0 ? 25000 : 4000); Save.money -= fine; tresorBags.Clear(); You.ResetAll(); Rooftops.On = null; You.transform.position = upLast = BankAt(0, -30); Rig.Yaw = 90; Sfx("ui_error_004", 0.6f);
            Toast("The guards marched you out of the mountain, very politely." + (fine > 0 ? " Fine: $" + fine.ToString("N0") + "." : ""), true); VaultLeave();
        }

        void SellGold()
        {
            int pay = 0; foreach (var b in tresorBags) { pay += Fence(BankPay(b)); Save.goldGone.Add(b.Name); Save.goldTaken++; } Save.goldDay = Save.day; Save.dirty += pay; bool star = tresorBags.Exists(b => b.Worth > 1000000); int bars = tresorBags.Count - (star ? 1 : 0); tresorBags.Clear(); Save[Need.Fun] += 30; Sfx("jingle_skill", 0.7f);
            Toast("A woman in a gray coat weighed " + (bars > 0 ? bars + (bars == 1 ? " bag of gold" : " bags of gold") + (star ? " and the Morning Star" : "") : "the Morning Star") + ", nodded, and paid $" + pay.ToString("N0") + " in dirty cash.");
        }

        IEnumerator VaultShots(Func<string, Vector3, Vector3, float, float, IEnumerator> look, Action<string, bool> test)
        {
            Vector3 B(float u, float v, float y) => BankAt(u, v) + Vector3.up * y;
            yield return look("vault-front", B(9, -34, 1.7f), B(0, 0, 6), 74, 13); yield return look("vault-lobby", B(-13, 2, 1.7f), B(5, 17, 3), 84, 13); yield return look("vault-door", B(-6, 7, 1.7f), B(0, 17, 2.6f), 70, 13); yield return look("vault-hall", B(0, 20.4f, 1.7f), B(0, 60, 2), 78, 13); yield return look("vault-star", B(1.8f, 57.6f, 1.6f), B(0, 61.8f, 1.2f), 56, 13);
            IEnumerator Play(float seconds) { for (float t = 0; t < seconds; t += Time.deltaTime) yield return null; }
            float step = Time.captureDeltaTime; Time.captureDeltaTime = 1 / 15f; Rig.Cam.enabled = false; IEnumerator Stand(Vector3 p, float yaw) { You.ResetAll(); Rooftops.On = null; You.Place(p, yaw); upLast = p; Rig.Yaw = yaw; Rig.Snap(); Abroad.Stream(p, true); yield return Play(0.6f); }
            // By day you walk right in; at night the hole is shut.
            Save.minute = 13 * 60; Save.goldGone.Clear(); Save.emil = 0; Save.emilDay = -1; SetSpeed(1); yield return Stand(BankAt(0, -100), 270); yield return Stand(BankAt(0, 12), 270); yield return Play(1); test("open by day", tresorOpen && Town.Walkable(BankAt(0, 17.6f)) && tresorPeople.Count == 6);
            yield return Stand(BankAt(0, -170), 90); Save.minute = 22 * 60; yield return Play(0.5f); yield return Stand(BankAt(-15, 14.8f), 270); yield return Play(5); test("shut at night, three guards, four curtains", !tresorOpen && !Town.Walkable(BankAt(0, 17.6f)) && tresorGuards.Count == 3 && tresorBeams.Count == 4);
            // Emil: three mornings, one secret.
            for (int i = 0; i < EmilGames; i++) { Save.minute = 10 * 60; EmilGame(); Save.emilDay = -1; } test("Emil talks after three games", BankKnows); Save.minute = 22 * 60;
            yield return Stand(BankAt(0, 14.6f), 270); foreach (var g in tresorGuards) g.Wary = 0; BankWheel(); yield return Play(4); test("the wheel opens it", tresorOpen && Town.Walkable(BankAt(0, 17.6f))); if (tresorAlarm) { tresorAlarm = false; foreach (var g in tresorGuards) g.Wary = 0; }
            int cash = Save.dirty; int want = 0; for (int i = 0; i < 3; i++) { var g = Zurich.Treasure[i]; want += BankPay(g); TakeGold(g); } test("three bags", tresorBags.Count == 3 && !Zurich.Treasure[0].Go.activeSelf); BankAlarm("Test."); yield return Stand(BankAt(0, -140), 90); yield return Play(0.5f); test($"paid {Save.dirty - cash} of {want}", Save.dirty - cash == want && GoldGone(Zurich.Treasure[0]));
            // The drill, all the way, without the porter waking (you stop when he stirs).
            yield return Stand(BankAt(0, -170), 90); yield return Play(0.5f); yield return Stand(BankAt(0, 14.6f), 270); float time = 0; while (!tresorOpen && time < 240 && !tresorAlarm) { time += Time.deltaTime; if (tresorGuards.Count > 1) { tresorGuards[1].Body.transform.position = BankAt(0, -24); tresorGuards[1].Wary = 0; float w = tresorGuards[0].Wary; if (!tresorDrill && w < 0.1f) BankDrill(); else if (tresorDrill && w > 0.75f) tresorDrill = false; } yield return null; } test($"drilled through in {time:0} s", tresorOpen && !tresorAlarm);
            TakeGold(Zurich.Treasure[6]); test("the star sets it off", tresorAlarm); time = 0; while (tresorBags.Count > 0 && time < 60) { time += Time.deltaTime; yield return null; } test($"caught after {time:0} s standing still, and it's back", tresorBags.Count == 0 && Zurich.Treasure[6].Go.activeSelf);
            Save.goldGone.Clear(); Save.emil = 0; Save.emilDay = -1; Save.minute = 13 * 60; You.ResetAll(); Rig.Cam.enabled = true; Time.captureDeltaTime = step;
        }
    }
}

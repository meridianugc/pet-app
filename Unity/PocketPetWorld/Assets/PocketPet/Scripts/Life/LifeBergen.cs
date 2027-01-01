using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Bergen's moving parts: the wing suit off the Tongue and down the wall of the fjord, the fishmonger who throws, the seven trolls of
    /// Fløyen, the Land Rover up and the boat home. The places are in the CityBergen files.
    public partial class Life
    {
        Avatar wingBoss, fishBoss; WingRun wing; FishRun fishes; static Transform wingCloth;
        static Vector3 FjordBoat => Bergen.G3(786, 0.05f, -352);

        void WireBergen(Abroad.Land land)
        {
            var r = SpotThing(land.Root, "ledgerover", "The Land Rover up", new Aurelia.DoorSpot { Door = Bergen.G3(597, Bergen.Top, 300), Stand = Bergen.G3(594, Bergen.Top + 0.05f, 298), Face = 0, Ok = true }, new Vector3(3, 2, 3));
            r.Add(new Act { Name = "Ride up to the Tongue", Minutes = 12, Main = Need.Fun, Gain = 6, Anim = "idle", Cost = 25, Blocked = s => wing != null ? "You're in the air" : null, OnDone = l => l.TongueUp() });
            var b = SpotThing(land.Root, "fjordboat", "The boat to town", new Aurelia.DoorSpot { Door = Bergen.G3(790, 0.9f, -352), Stand = FjordBoat, Face = 90, Ok = true }, new Vector3(3, 2, 3));
            b.Add(new Act { Name = "Take the express boat to Bergen", Minutes = 35, Main = Need.Fun, Gain = 8, Anim = "idle", Cost = 32, Line = "Past the seal rock, under the bridge, round the lighthouse. The skipper names every farm on the way.", Blocked = s => wing != null ? "You're in the air" : null, OnDone = l => l.BoatHome() });
            var g = SpotThing(land.Root, "floygoats", "The goats", new Aurelia.DoorSpot { Door = Bergen.G3(606.6f, Bergen.Top + 0.5f, 222), Stand = Bergen.G3(604.6f, Bergen.Top + 0.05f, 222), Face = 90, Ok = true }, new Vector3(1.4f, 1.4f, 4));
            g.Add(new Act { Name = "Scratch a goat", Minutes = 5, Main = Need.Fun, Gain = 14, Also = new[] { (Need.Social, 10f) }, Anim = "pickup", Line = "Cashmere, all eight of them. This one's called Obama. That's really her name.", Done = "She ate your map. You weren't using it." });
            var p = SpotThing(land.Root, "griegpiano", "Grieg's piano", new Aurelia.DoorSpot { Door = Bergen.G3(147.6f, 0.8f, -597.4f), Stand = Bergen.GriegStool, Face = 180, Ok = true }, new Vector3(1.6f, 1.2f, 0.8f));
            p.Add(new Act { Name = "Play something quiet", Minutes = 25, Main = Need.Fun, Gain = 22, Also = new[] { (Need.Energy, 6f) }, Trains = Skill.Creativity, Xp = 18, Anim = "sitdown", Line = "He was so short that he sat on Beethoven's sonatas to reach the keys. They're still here. You sit on them too.", Done = "The rain stopped to listen, or it just stopped.", OnDone = l => PlayClip(Resources.Load<AudioClip>("PocketPet/Chopin/nocturne"), 0.6f) });
            var k = SpotThing(land.Root, "kodepiano", "The museum's grand", new Aurelia.DoorSpot { Door = Bergen.G3(-7, 0.9f, -255), Stand = Bergen.G3(-7, 0.05f, -253.2f), Face = 180, Ok = true }, new Vector3(2, 1.2f, 1.2f));
            k.Add(new Act { Name = "Play for whoever's here", Minutes = 20, Main = Need.Social, Gain = 20, Also = new[] { (Need.Fun, 14f) }, Trains = Skill.Creativity, Xp = 16, Anim = "sitdown", Line = "\"Please touch\", says the sign. It's the only one in the building.", Done = "Someone put a coin on the lid. You're a professional now.", OnDone = l => PlayClip(Resources.Load<AudioClip>("PocketPet/Chopin/fantaisie"), 0.6f) });
        }

        void BergenTick()
        {
            var land = Abroad.Here; if (land == null || land.Id != "bergen" || !land.Built || land.Root == null) { if (wingBoss != null || fishBoss != null || wing != null || fishes != null) BergenGone(); return; }
            float dt = Time.deltaTime; var me = InCar ? MePos : You.transform.position; float m = Save.minute; WingTick(dt, me); if (wing == null) BaseTick(me, dt); FishTick(dt, me); TrollTick(me);
            void Stand(ref Avatar a, bool here, Vector3 at, float yaw, string model, int skin, int hair, int top, int bottom, string name) { float far = (me - at).magnitude; if (a == null && here && far < 80) { a = Avatar.Spawn(land.Root, model, skin, hair, top, bottom, name); a.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); a.Play("idle", false, true); } else if (a != null && (!here || far > 110)) { Destroy(a.gameObject); a = null; } }
            Stand(ref wingBoss, true, Bergen.G3(706, Bergen.Tongue + 0.12f, 143.4f), 200, "Casual2_Female", 0, 3, 2, 1, "Ingrid"); Stand(ref fishBoss, m >= 7 * 60 && m < 20 * 60 || fishes != null, Bergen.FishBoss, 180, "Casual_Bald", 0, 0, 1, 3, "Big Arne");
        }
        void BergenGone() { WingStop(); FishStop(false); foreach (var a in new[] { wingBoss, fishBoss }) if (a != null) Destroy(a.gameObject); wingBoss = fishBoss = null; }
        void SetDown(Vector3 at, float yaw) { You.ResetAll(); Rooftops.On = null; Rooftops.Aloft = false; at.y = Abroad.H(at.x, at.z) + 0.02f; You.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); upLast = at; Rig.Yaw = yaw; Rig.Snap(); }
        void TongueUp() { SetDown(Bergen.G3(699, 0, 142), 90); Hud.Say("Eleven hairpins and one goat with right of way. The driver pointed at the edge and said \"that's it\", and that was the whole tour.", Hud.Gold, 5); }
        void BoatHome() { SetDown(Bergen.G3(-270, 0, 108.6f), 90); Hud.Say("Back in the harbor. It's raining on this side of the mountain. Of course it is.", Hud.Gold, 4); }

        // ---------- Off the Tongue ----------

        class WingRun { public Vector3 At, V, Push, From; public float Yaw, Bank, T, Points, Near, Pitch = 20, Slow; public int Hoop, Hit; }
        bool WingHold(Vector3 push, bool run, float dt) { if (wing == null) return false; wing.Push = push; return true; }

        void WingGo()
        {
            var land = Abroad.Here; if (wing != null || baseRun != null || land == null) return; if (Speed == 0) SetSpeed(1); var at = You.transform.position; You.ResetAll(); gunOut = false; Rooftops.On = null; wing = new WingRun { From = at, At = Bergen.G3(744, Bergen.Tongue + 0.8f, 140), V = new Vector3(9, 1.4f, 0), Yaw = 90 };
            wingCloth = new GameObject("Wing suit").transform; wingCloth.SetParent(You.transform, false); { var k = new Kit(); var red = Shapes.Mat(Shapes.Hex("#E8542A"), 0.2f); var blue = Shapes.Mat(Shapes.Hex("#1F3F6E"), 0.2f); void Both(Material m, Vector3 a, Vector3 b, Vector3 c, Vector3 d) { k.Face(m, a, b, c, d, Vector2.one); k.Face(m, d, c, b, a, Vector2.one); } foreach (int e in new[] { -1, 1 }) Both(red, new Vector3(e * 0.16f, 1.42f, 0), new Vector3(e * 0.86f, 1.3f, 0), new Vector3(e * 0.5f, 0.72f, -0.03f), new Vector3(e * 0.14f, 0.8f, 0)); Both(blue, new Vector3(-0.12f, 0.86f, 0), new Vector3(0.12f, 0.86f, 0), new Vector3(0.36f, 0.06f, -0.03f), new Vector3(-0.36f, 0.06f, -0.03f)); k.Build(wingCloth, "Cloth", true, true); }
            You.Mover = WingHold; Rig.Yaw = 90; Sfx("cloth1", 0.8f); Haptics.Hit(0.7f); string line = Save.wingBest >= 900 ? "Left hand on the wall this time? I'm joking. I'm not joking." : "Arms out, turn right, and follow the lights down. The closer to the wall, the better it looks and the worse it goes. Pull before the last one."; if (wingBoss != null) NpcLine(wingBoss, line, 6); else Hud.Say(line, Hud.Gold, 6);
        }
        /// How far it is to the mountain on either side of you, at your own height.
        static float CliffGap(Vector3 p, float yaw) { for (float d = 3; d <= 24; d += 3) foreach (int e in new[] { -1, 1 }) { var q = p + Quaternion.Euler(0, yaw + e * 90, 0) * Vector3.forward * d; if (Abroad.H(q.x, q.z) > p.y - 1) return d; } return Mathf.Min(24, Mathf.Max(0, p.y - Abroad.H(p.x, p.z)) + 6); }
        void WingTick(float dt, Vector3 me)
        {
            var w = wing; if (w == null) { if (baseRun == null && !InCar && !OnLadder && !gunOut && !Hud.Busy && Flat(me - Bergen.WingGate).magnitude < 3.2f && me.y > Bergen.Tongue - 2) { if (Save.First("tungen")) Hud.Say("One hundred and fifty-two meters of nothing, and then the fjord. The suit's in your bag.", Hud.Gold, 4); JobButton("man-running", WingGo, 1, Hud.Gold); } return; }
            if (InCar || dying || You.Mover != WingHold) { WingStop(); return; } if (Speed == 0) return; dt = Mathf.Min(dt, 0.1f); w.T += dt; var local = Quaternion.Inverse(Quaternion.Euler(0, Rig.Yaw, 0)) * w.Push; var stick = Vector2.ClampMagnitude(new Vector2(local.x, local.z), 1);
            // Diving buys speed; pulling up spends it, and when it's spent you drop.
            w.Bank = Mathf.Lerp(w.Bank, stick.x, 1 - Mathf.Exp(-dt * 3.2f)); w.Yaw += w.Bank * 58 * dt; w.Slow = Mathf.Clamp01(w.Slow + (stick.y < -0.3f ? 0.22f : -0.4f) * dt); float dive = Mathf.Max(0, stick.y), up = Mathf.Max(0, -stick.y) * (1 - w.Slow); float ahead = 34 + dive * 16 - up * 9, sink = 10.5f + dive * 11 - up * 4.2f + w.Slow * 9 + Mathf.Abs(w.Bank) * 1.6f; float air = Mathf.Clamp01(w.T / 1.7f); var want = Quaternion.Euler(0, w.Yaw, 0) * new Vector3(0, -Mathf.Lerp(26, sink, air), Mathf.Lerp(16, ahead, air)); w.V = Vector3.Lerp(w.V, want, 1 - Mathf.Exp(-dt * (0.9f + air))); w.At += w.V * dt;
            float floor = Abroad.H(w.At.x, w.At.z), high = w.At.y - floor, gap = CliffGap(w.At, w.Yaw); if (w.T > 1.4f && gap < 21) { w.Near += dt; w.Points += (24 - gap) * 5 * dt; }
            // A hoop: through it, or past it and on to the next.
            while (w.Hoop < Bergen.Hoops.Length) { var h = Bergen.Hoops[w.Hoop]; var way = w.Hoop + 1 < Bergen.Hoops.Length ? Bergen.Hoops[w.Hoop + 1] - h : h - Bergen.Hoops[w.Hoop - 1]; if (Vector3.Dot(w.At - h, Flat(way).normalized) < 0) break; bool hit = (w.At - h).magnitude < 8.4f; w.Hoop++; if (!hit) continue; w.Hit++; w.Points += 100; Sfx("impactBell_heavy_000", 0.6f); Haptics.Hit(0.5f); Hud.Say(w.Hit == Bergen.Hoops.Length ? "All six!" : w.Hit + (w.Hit == 1 ? " hoop" : " hoops"), Hud.Mint, 1); }
            var t = You.transform; float pitch = Mathf.Atan2(-w.V.y, Flat(w.V).magnitude) * Mathf.Rad2Deg; w.Pitch = Mathf.Lerp(w.Pitch, 66 + pitch * 0.6f, 1 - Mathf.Exp(-dt * 4)); t.SetPositionAndRotation(w.At, Quaternion.Euler(0, w.Yaw, 0) * Quaternion.Euler(0, 0, -w.Bank * 34) * Quaternion.Euler(w.Pitch, 0, 0)); upLast = w.At; You.InAir = true; Rooftops.Aloft = true; Rooftops.On = null; if (You.Look.Current != "jump") You.Look.Freeze("jump"); eyesBack = CameraRig.Clock + 0.2f; Rig.Yaw = Mathf.LerpAngle(Rig.Yaw, w.Yaw, 1 - Mathf.Exp(-dt * 3.4f)); Rig.ShoulderPitch = Mathf.Lerp(Rig.ShoulderPitch, 18, dt * 2); NyHum("slide", Mathf.Clamp01(w.V.magnitude * 0.014f + (gap < 12 ? 0.2f : 0)));
            bool wall = high < 1.2f; if (wall || w.At.y < 44) { WingPull(wall); return; } JobButton("parachute", () => WingPull(false), Mathf.InverseLerp(44, Bergen.Tongue, w.At.y), gap < 12 ? Hud.Coral : gap < 21 ? Hud.Gold : Hud.Mint);
        }
        /// The parachute: from here it's the same one as off the towers in New York.
        void WingPull(bool wall)
        {
            var w = wing; if (w == null) return; int points = Mathf.RoundToInt(w.Points); bool best = points > Save.wingBest; if (best) Save.wingBest = points; bool first = Save.wingDay != Save.day; Save.wingDay = Save.day; int pay = wall ? 0 : points * (first ? 4 : 1); var at = w.At; if (wall) { at += Vector3.right * 14 + Vector3.up * 8; Save.hp = Mathf.Max(20, Save.hp - 30); CarSound.Any("thud"); Haptics.Hit(1); }
            float yaw = w.Yaw, from = w.From.y; var v = w.V * 0.7f; WingStop(); baseRun = new BaseRun { At = at, V = wall ? new Vector3(6, -8, 0) : v, Yaw = wall ? 120 : yaw, Drop = from, Clock = 1 }; You.Mover = BaseHold; You.InAir = true; Rooftops.Aloft = true; MakeCanopy(); BaseOpen(); Save.money += pay; Save[Need.Fun] += 26; GainXp(Skill.Fitness, 14 + points / 60);
            if (wall) Hud.Say("You touched the mountain. The mountain didn't notice. You did.", Hud.Coral, 4); else { if (pay > 0) Sfx("cash_rustle", 0.5f); Toast(points.ToString("N0") + " points" + (best ? ", your best" : "") + ", " + w.Hit + " of 6 hoops, " + w.Near.ToString("0") + " s along the wall. $" + pay.ToString("N0") + ". Now the painted ring."); } if (!Shooting) Save.Write();
        }
        void WingStop() { if (wing == null) return; wing = null; if (wingCloth != null) Destroy(wingCloth.gameObject); wingCloth = null; NyHum("slide", 0); if (You.Mover == WingHold) { You.Mover = null; You.InAir = false; Rooftops.Aloft = false; You.ResetAll(); You.Look.Play("idle"); if (!InCar && Abroad.Here != null && Abroad.Here.Id == "bergen") { var at = You.transform.position; if (at.y > Abroad.H(at.x, at.z) + 3) SetDown(Bergen.G3(Bergen.RingX, 0, Bergen.RingZ), 180); } } }

        // ---------- Big Arne throws ----------

        class FishRun { public Transform Fish; public int N, Got, Row; public float T = -1, Fly = 1, Wait = 2, Told; public bool Done; public Vector3 To; }
        void FishGo() { if (fishes != null || fishBoss == null) return; if (Speed == 0) SetSpeed(1); fishes = new FishRun(); SetDown(Bergen.FishCatch, 0); gunOut = false; You.Mover = FishHold; NpcLine(fishBoss, Save.fishBest >= 10 ? "You! Ten out of ten! I'll throw harder." : "Hands up. When it's nearly in your face, grab. Not before. After is also bad.", 5); }
        bool FishHold(Vector3 push, bool run, float dt) => fishes != null;
        void FishTick(float dt, Vector3 me)
        {
            var f = fishes; if (f == null) { if (fishBoss != null && wing == null && baseRun == null && !InCar && !gunOut && !Hud.Busy && Flat(me - Bergen.FishCatch).magnitude < 2) JobButton("handshake", FishGo, 1, Hud.Gold); return; }
            if (InCar || You.Mover != FishHold || fishBoss == null) { FishStop(false); return; } if (Speed == 0) return; dt = Mathf.Min(dt, 0.1f); You.transform.rotation = Quaternion.identity; if (You.Look.Current != "idle" && f.T < 0) You.Look.Play("idle");
            if (f.Fish == null) { f.Wait -= dt; if (f.Wait > 0) { JobButton("handshake", null, Mathf.Clamp01(f.Wait), Hud.Gold); return; } if (f.N >= 10) { FishStop(true); return; } f.N++; f.Fly = Mathf.Lerp(1.15f, 0.62f, f.N / 10f); f.T = 0; f.Done = false; f.To = You.transform.position + new Vector3(Mathf.Sin(f.N * 2.7f) * 0.35f, 1.35f, 0.4f); fishBoss.Play("punch", true); Sfx("cloth1", 0.6f); f.Fish = new GameObject("Cod").transform; f.Fish.SetParent(Abroad.Here.Root, false); var k = new Kit(); Bergen.Cod(k, Vector3.zero, 0, f.N == 10 ? 1.9f : 0.9f, Shapes.Mat(Shapes.Hex(f.N % 3 == 0 ? "#E88A5A" : "#9FB4BE"), 0.7f)); k.Build(f.Fish, "Cod", true, true); }
            f.T += dt; float t = f.T / f.Fly; var a = Bergen.FishBoss + Vector3.up * 1.6f; if (f.Done) { f.Fish.position = You.transform.position + You.transform.rotation * new Vector3(0, 1.2f, 0.42f); if (t > 1.5f) FishNext(0.9f); return; }
            f.Fish.position = Vector3.Lerp(a, f.To, Mathf.Min(t, 1.2f)) + Vector3.up * (4 * 1.1f * Mathf.Min(1, t) * (1 - Mathf.Min(1, t))) - Vector3.up * Mathf.Max(0, t - 1) * 6; f.Fish.rotation = Quaternion.Euler(0, 90, t * 420); bool now = t > 0.78f && t < 1.08f; JobButton("handshake", () => FishGrab(), Mathf.Clamp01(1 - t), now ? Hud.Mint : Hud.Coral);
            if (t > 1.16f) { f.Row = 0; AirSounds.Under("splash", 0.35f); Haptics.Hit(0.5f); Hud.Say(f.N % 3 == 0 ? "In the face. It happens to everybody." : f.N % 3 == 1 ? "Splat." : "That one's for the gulls now.", Hud.Coral, 1.2f); FishNext(1); }
        }
        void FishGrab() { var f = fishes; if (f == null || f.Fish == null || f.Done) return; float t = f.T / f.Fly; if (t > 0.78f && t < 1.1f) { f.Got++; f.Row++; f.Done = true; f.T = f.Fly; You.Look.Play("pickup"); Sfx("impactGeneric_light_002", 0.7f); Haptics.Hit(0.6f); Hud.Say(f.Row >= 5 ? f.Row + " in a row!" : f.Got + " caught", Hud.Mint, 0.9f); } else { f.T = Mathf.Max(f.T, f.Fly * 1.1f); Hud.Say(t < 0.5f ? "Way too early." : "Too early!", Hud.Coral, 0.9f); } }
        void FishNext(float wait) { var f = fishes; if (f == null) return; if (f.Fish != null) Destroy(f.Fish.gameObject); f.Fish = null; f.T = -1; f.Wait = wait; }
        void FishStop(bool done)
        {
            var f = fishes; fishes = null; if (f == null) return; if (f.Fish != null) Destroy(f.Fish.gameObject); if (You.Mover == FishHold) { You.Mover = null; You.ResetAll(); You.Look.Play(done && f.Got >= 8 ? "victory" : "idle"); } if (!done) return;
            bool best = f.Got > Save.fishBest, first = Save.fishDay != Save.day; if (best) Save.fishBest = f.Got; Save.fishDay = Save.day; int pay = f.Got * (first ? 45 : 10) + (f.Got == 10 ? 400 : 0); Save.money += pay; Save[Need.Fun] += 14; Save[Need.Hygiene] -= 12; GainXp(Skill.Fitness, f.Got * 2); if (pay > 0) Sfx("cash_rustle", 0.6f); if (fishBoss != null) NpcLine(fishBoss, f.Got == 10 ? "TEN! Even the big one! Come work for me. I mean it. No? Take this then." : f.Got >= 6 ? "Good hands. Your jacket's finished, but good hands." : "You catch like a tourist. It's all right. You smell like a local now.", 5); Toast(f.Got + " of 10 fish" + (best ? ", your best." : ".") + " $" + pay.ToString("N0") + "."); if (!Shooting) Save.Write();
        }

        // ---------- Seven trolls ----------

        void TrollTick(Vector3 me)
        {
            if (InCar || wing != null || baseRun != null || Save.trolls == 127) return; for (int i = 0; i < Bergen.Trolls.Length; i++)
            {
                if ((Save.trolls & 1 << i) != 0 || Flat(me - Bergen.G3(Bergen.Trolls[i].x, 0, Bergen.Trolls[i].y)).magnitude > 3) continue; Save.trolls |= 1 << i; int n = 0; for (int j = 0; j < 7; j++) if ((Save.trolls & 1 << j) != 0) n++; Sfx("jingle_skill", 0.6f); Haptics.Hit(0.4f); Save[Need.Fun] += 8; string[] say = { "He's been waiting here since the last ice age, and he's not impressed.", "She smells Christian blood. She says it's mostly sunscreen.", "Behind you. No, further behind. There.", "This one ate a goat once and never heard the end of it.", "He's counting visitors. He can count to three.", "Mostly nose.", "She only comes out when it isn't raining, so almost nobody's met her." };
                if (n == 7) { Save.money += 5000; Sfx("cash_rustle", 0.7f); Toast("All seven trolls of Fløyen! There was a sack under the last one: $5,000 in very old coins."); } else Toast("Troll " + n + " of 7. " + say[i]); if (!Shooting) Save.Write(); return;
            }
        }

        // ---------- The tour's pictures ----------

        IEnumerator BergenShots(Func<string, Vector3, Vector3, float, float, IEnumerator> look, Action<string, bool> test, Func<string, float, IEnumerator> snap)
        {
            Vector3 W(float x, float y, float z) => Bergen.G3(x, y, z); yield return look("bryggen-dusk", W(-190, 3, 60), W(-160, 8, 130), 74, 18.6f); yield return look("fish-market-night", W(-60, 2.4f, 66), W(-90, 2, 92), 72, 21); yield return look("from-floyen", W(549, Bergen.Top + 1.9f, 246), W(-100, 0, 100), 70, 17); yield return look("the-tongue", W(712, Bergen.Tongue + 6, 118), W(738, Bergen.Tongue, 142), 74, 11);
            IEnumerator Play(float seconds) { for (float t = 0; t < seconds; t += Time.deltaTime) yield return null; } IEnumerator Until(Func<bool> done, float limit) { for (float t = 0; t < limit && !done(); t += Time.deltaTime) yield return null; }
            Hud.Root.gameObject.SetActive(true); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Cam.fieldOfView = 60; SetSpeed(1); int money = Save.money, minute = (int)Save.minute; Save.minute = 12 * 60;
            SetDown(W(640, 0, 250), 90); Abroad.Stream(You.transform.position, true); TongueUp(); Abroad.Stream(You.transform.position, true); yield return Play(0.6f); test("you can stand by the Tongue", Town.Walkable(You.transform.position)); { var p = W(741, Bergen.Tongue + 0.1f, 140); test("and walk out on it", Town.Walkable(p)); You.transform.position = upLast = p; yield return Play(0.3f); test("it holds you", You.transform.position.y > Bergen.Tongue - 1); } yield return snap("2570-on-the-tongue", 0.1f);
            WingGo(); test("the suit is on", wing != null); if (wing != null) { wing.At = Bergen.Hoops[1] + new Vector3(0, 1, 14); wing.V = new Vector3(0, -10, -34); wing.Yaw = 180; wing.T = 3; wing.Hoop = 1; wing.Bank = 0.3f; Rig.Yaw = 180; yield return null; yield return snap("2571-along-the-wall", 0.02f); yield return Until(() => wing == null || wing.Hit > 0 || wing.Hoop > 1, 10); test("through a hoop", wing != null && wing.Hit > 0); } if (wing != null) { wing.At = Bergen.Hoops[5] + new Vector3(0, 45, 0); yield return null; WingPull(false); } test("the parachute's open", baseRun != null && baseRun.Open); if (baseRun != null) { yield return Until(() => baseRun == null || baseRun.Full > 0.9f, 4); yield return snap("2572-under-the-parachute", 0.05f); } if (baseRun != null) { You.transform.position = upLast = baseRun.At = W(Bergen.RingX, 1.6f, Bergen.RingZ); baseRun.V = new Vector3(0, -3, 0); } yield return Until(() => baseRun == null, 400); test("down in one piece", baseRun == null && Town.Walkable(You.transform.position)); yield return snap("2573-the-meadow", 0.1f);
            SetDown(FjordBoat, 90); Abroad.Stream(You.transform.position, true); yield return Play(0.5f); test("the boat's landing can be stood on", Town.Walkable(You.transform.position)); yield return snap("2574-undredal", 0.05f); BoatHome(); Abroad.Stream(You.transform.position, true); yield return Play(0.5f); test("and the quay in town", Town.Walkable(You.transform.position));
            Save.minute = 11 * 60; SetDown(Bergen.FishCatch, 0); Abroad.Stream(You.transform.position, true); yield return Until(() => fishBoss != null, 15); test("Arne's at his stall", fishBoss != null); FishGo(); test("the fish are coming", fishes != null); if (fishes != null) { fishes.Wait = 0; yield return Until(() => fishes == null || fishes.Fish != null, 10); if (fishes != null && fishes.Fish != null) { fishes.T = fishes.Fly * 0.6f; yield return null; yield return snap("2575-flying-cod", 0.02f); } if (fishes != null && fishes.Fish != null) { fishes.Done = false; fishes.T = fishes.Fly * 0.95f; FishGrab(); test("caught it", fishes.Got == 1); } FishStop(true); } test("hands free again", fishes == null && Town.Walkable(You.transform.position));
            int had = Save.trolls; Save.trolls = 0; SetDown(W(Bergen.Trolls[0].x - 2, 0, Bergen.Trolls[0].y), 90); Abroad.Stream(You.transform.position, true); yield return Play(0.6f); test("a troll was found", Save.trolls != 0); yield return snap("2576-a-troll", 0.1f); Save.trolls = had; Save.money = money; Save.minute = minute;
        }
    }
}

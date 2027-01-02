using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Porto's moving parts: the barrel boats that race down to the sea, the boys who dive off the bridge, and a paper balloon with a candle in
    /// it for whoever you're thinking of. The places are in the CityPorto files.
    public partial class Life
    {
        Avatar boatBoss, diveBoy, balloonLady; RabeloRun rabelo; DiveRun dive; Transform rabeloIdle; readonly List<Transform> paperUp = new List<Transform>();
        static Vector3 RabeloFoot => Porto.S3(338, 0.05f, -602.6f); static Vector3 RabeloBossAt => Porto.S3(334.6f, 0.05f, -602.2f); static Vector3 BalloonFoot => Porto.S3(-7, 0.05f, -368); static Vector3 DiveBoyAt => Porto.S3(414, 0.05f, -417.9f);
        const float RabX0 = 330, RabX1 = -758, RabY = -3.65f;

        void WirePorto(Abroad.Land land)
        {
            var r = SpotThing(land.Root, "raberace", "The barrel boats", new Aurelia.DoorSpot { Door = Porto.S3(338, 0, -599.4f), Stand = RabeloFoot, Face = 0, Ok = true }, new Vector3(6, 1.6f, 1.6f));
            r.Add(new Act { Name = "Race a barrel boat to the sea", Minutes = 1, Trains = Skill.Driving, Xp = 8, Anim = "idle", Blocked = s => rabelo != null ? "You're in it" : s.minute < 7 * 60 || s.minute >= 21 * 60 ? "Nobody can see the sandbanks now. Come back when it's light" : null, OnDone = l => l.RabeloGo() });
            var b = SpotThing(land.Root, "paperballoon", "Paper balloons", new Aurelia.DoorSpot { Door = Porto.S3(-7, 0, -370), Stand = BalloonFoot, Face = 180, Ok = true }, new Vector3(1.6f, 1.6f, 1.6f));
            b.Add(new Act { Name = "Light a paper balloon", Minutes = 6, Main = Need.Fun, Gain = 14, Also = new[] { (Need.Social, 10f) }, Trains = Skill.Creativity, Xp = 8, Anim = "pickup", Cost = 5, Blocked = s => s.minute >= 5 * 60 && s.minute < 19 * 60 ? "They only look like anything in the dark" : null, OnDone = l => l.BalloonUp() });
        }

        void PortoTick()
        {
            var land = Abroad.Here; if (land == null || land.Id != "porto" || !land.Built || land.Root == null) { if (boatBoss != null || diveBoy != null || balloonLady != null || rabelo != null || dive != null && !dive.Cliff || rabeloIdle != null || paperUp.Count > 0) PortoGone(); return; }
            float dt = Time.deltaTime; var me = InCar ? MePos : You.transform.position; float m = Save.minute; RabeloTick(dt); DiveTick(dt, me); BalloonTick(dt);
            void Stand(ref Avatar a, bool here, Vector3 at, float yaw, string model, int skin, int hair, int top, int bottom, string name) { float far = Flat(me - at).magnitude; if (a == null && here && far < 80) { a = Avatar.Spawn(land.Root, model, skin, hair, top, bottom, name); a.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); a.Play("idle", false, true); } else if (a != null && (!here || far > 100)) { Destroy(a.gameObject); a = null; } }
            Stand(ref boatBoss, m >= 7 * 60 && m < 21 * 60 || rabelo != null, RabeloBossAt, 150, "OldClassy_Female", 1, 2, 4, 3, "Dona Adelaide"); Stand(ref diveBoy, m >= 8 * 60 && m < 22 * 60 || dive != null, DiveBoyAt, 20, "Casual_Male", 2, 1, 3, 2, "Tino"); Stand(ref balloonLady, m >= 19 * 60 || m < 5 * 60, Porto.S3(-9.4f, 0.05f, -369.4f), 30, "Casual3_Female", 1, 4, 2, 1, "Zulmira");
            float home = Flat(me - Porto.S3(RabX0, 0, -594)).magnitude; if (rabeloIdle == null && rabelo == null && home < 240) { rabeloIdle = DrawBoat(land.Root, "#F2C230"); rabeloIdle.SetPositionAndRotation(Porto.S3(RabX0 + 2, RabY, -593.4f), Quaternion.Euler(0, 270, 0)); } else if (rabeloIdle != null && (rabelo != null || home > 300)) { Destroy(rabeloIdle.gameObject); rabeloIdle = null; }
        }
        void PortoGone() { RabeloEnd(false); if (dive != null && !dive.Cliff) DiveEnd(false); if (rabeloIdle != null) Destroy(rabeloIdle.gameObject); rabeloIdle = null; foreach (var b in paperUp) if (b != null) Destroy(b.gameObject); paperUp.Clear(); foreach (var a in new[] { boatBoss, diveBoy, balloonLady }) if (a != null) Destroy(a.gameObject); boatBoss = diveBoy = balloonLady = null; }
        static Transform DrawBoat(Transform root, string sail) { var go = new GameObject("Rabelo"); go.transform.SetParent(root, false); var k = new Kit(); Porto.DrawRabelo(k, Vector3.zero, 0, sail, ""); k.Build(go.transform, "Rabelo", true, true); return go.transform; }

        // ---------- Paper balloons ----------

        void BalloonUp()
        {
            var land = Abroad.Here; if (land == null) return; bool first = Save.lanternDay != Save.day; Save.lanternDay = Save.day; string[] hue = { "#F2C230", "#E8602A", "#F4F1E8", "#E0508A", "#2E9AA0" }; int n = first ? 9 : 1; for (int i = 0; i < n && paperUp.Count < 30; i++)
            {
                var go = new GameObject("Paper balloon"); go.transform.SetParent(land.Root, false); go.transform.position = i == 0 ? BalloonFoot + new Vector3(0, 1.6f, -1.2f) : Porto.S3(-34 + i * 41 % 60, 2 + i * 1.7f, -396 + i * 23 % 40); var k = new Kit(); var m = Shapes.Glow(Shapes.Hex(hue[(i + paperUp.Count) % 5])); k.Cyl(m, Vector3.zero, 0.3f, 0.7f, 10, false, 0.5f, 0.55f); k.Dome(m, Vector3.up * 0.7f, 0.55f, 0.42f, 10, 4); k.Dome(Shapes.Glow(Shapes.Hex("#FFE9B0")), new Vector3(0, -0.06f, 0), 0.08f, 0.16f, 6, 3); k.Build(go.transform, "Balloon", false, true); paperUp.Add(go.transform);
            }
            Sfx("cloth1", 0.5f); if (balloonLady != null) NpcLine(balloonLady, first ? "Hold it till it pulls. Now think of someone. Now let go, amor." : "Another? You've got a lot of people.", 5); if (first) Hud.Say("Behind you, half the square lets go of theirs.", Hud.Gold, 4); if (!Shooting) Save.Write();
        }
        void BalloonTick(float dt) { for (int i = paperUp.Count - 1; i >= 0; i--) { var b = paperUp[i]; if (b == null) { paperUp.RemoveAt(i); continue; } float t = b.position.y; b.position += new Vector3(0.5f + 0.4f * Mathf.Sin(t * 0.21f + i), 1.5f + 0.4f * Mathf.Sin(i * 1.7f), -0.5f + 0.4f * Mathf.Cos(t * 0.17f + i)) * dt; b.Rotate(0, 9 * dt, 0); if (t > 230) { Destroy(b.gameObject); paperUp.RemoveAt(i); } } }

        // ---------- The race ----------

        class RabeloRun { public Transform Boat; public Transform[] Foe = new Transform[3]; public float[] Fx = new float[3], Fz = new float[3], Fp = { 0.4f, 1.7f, 3.1f }; public float X = RabX0, Z = -540, Yaw = 270, V, Turn, Heel, Gust, Wet, T = -3, Bump, Sheet = 1; public int Casks = 12, Place = 1; public Vector3 Push; public bool Said; public AudioSource Sea; }
        void RabeloGo()
        {
            var land = Abroad.Here; if (rabelo != null || land == null) return; if (Speed == 0) SetSpeed(1); var boat = rabeloIdle != null ? rabeloIdle : DrawBoat(land.Root, "#F2C230"); rabeloIdle = null; rabelo = new RabeloRun { Boat = boat }; string[] sail = { "#C8322E", "#F2ECDC", "#1E3E7A" }; for (int i = 0; i < 3; i++) { rabelo.Foe[i] = DrawBoat(land.Root, sail[i]); rabelo.Fx[i] = RabX0; rabelo.Fz[i] = -556 + i * 32 + (i > 0 ? 8 : 0); }
            var a = boat.gameObject.AddComponent<AudioSource>(); a.clip = Resources.Load<AudioClip>("PocketPet/Places/waves"); a.loop = true; a.spatialBlend = 0; a.volume = 0; a.Play(); rabelo.Sea = a; You.ResetAll(); gunOut = false; You.Mover = RabeloHold; Rig.Yaw = 270; RabeloSeat(); Rig.Snap(); SetWaypoint(Porto.S3(RabX1, 0, -512), "The river mouth", null);
            string line = Save.rabeloBest >= 80 ? "You! They've been practicing, you know. They still can't steer." : "No keel, twelve barrels and one oar. Left and right is the oar. Forward hauls the sail in, back lets it out. When the water goes dark, let it OUT, or you'll be fishing for barrels."; if (boatBoss != null) NpcLine(boatBoss, line, 7); else Hud.Say(line, Hud.Gold, 7);
        }
        bool RabeloHold(Vector3 push, bool run, float dt) { var p = rabelo; if (p == null) return false; p.Push = push; return true; }
        void RabeloSeat()
        {
            var p = rabelo; var rot = Quaternion.Euler(1.2f * Mathf.Sin(Time.time * 1.1f), p.Yaw, -p.Heel * 16 + 1.4f * Mathf.Sin(Time.time * 0.9f)); p.Boat.SetPositionAndRotation(Porto.S3(p.X, RabY + 0.08f * Mathf.Sin(Time.time * 1.3f), p.Z), rot); var at = p.Boat.position + rot * new Vector3(0, 2.42f, -5.4f); You.transform.SetPositionAndRotation(at, Quaternion.Euler(0, p.Yaw, 0)); upLast = at; You.InAir = true; Rooftops.Aloft = true; Rooftops.On = null; if (You.Look.Current != "idle") You.Look.Play("idle"); eyesBack = CameraRig.Clock + 0.2f; Rig.Yaw = Mathf.LerpAngle(Rig.Yaw, p.Yaw, 0.06f); Rig.ShoulderPitch = Mathf.Lerp(Rig.ShoulderPitch, 14, 0.06f);
            for (int i = 0; i < 3; i++) if (p.Foe[i] != null) p.Foe[i].SetPositionAndRotation(Porto.S3(p.Fx[i], RabY + 0.08f * Mathf.Sin(Time.time * 1.2f + i), p.Fz[i]), Quaternion.Euler(0, 270 + 6 * Mathf.Sin(p.Fx[i] * 0.02f + i), 4 * Mathf.Sin(Time.time * 0.7f + i * 2)));
        }
        /// The wind down the gorge, 0.5 to 1.6: long quiet stretches, and then it comes round the corner all at once.
        static float RabGust(float t) => 0.85f + 0.15f * Mathf.Sin(t * 0.7f) + 0.75f * Mathf.Pow(Mathf.Max(0, Mathf.Sin(t * 0.41f + 1.2f * Mathf.Sin(t * 0.13f))), 6);
        static readonly (float x, float z, float r)[] RabRocks = { (150, -540, 9), (-520, -470, 9) };

        void RabeloTick(float dt)
        {
            var p = rabelo; if (p == null) return; if (InCar || You.Mover != RabeloHold || p.Boat == null) { RabeloEnd(false); return; } if (Speed == 0) return; dt = Mathf.Min(dt, 0.1f); p.T += dt; if (p.T < 0) { RabeloSeat(); JobButton("stopwatch", null, 1 + p.T / 3, Hud.Gold); return; } if (!p.Said) { p.Said = true; Sfx("whistle", 0.6f); Haptics.Hit(0.5f); Hud.Say("\"LARGA!\"", Hud.Mint, 1.4f); }
            var fw = Quaternion.Euler(0, p.Yaw, 0) * Vector3.forward; var rt = new Vector3(fw.z, 0, -fw.x); float steer = Mathf.Clamp(Vector3.Dot(p.Push, rt), -1, 1), haul = Mathf.Clamp(Vector3.Dot(p.Push, fw), -1, 1); p.Gust = RabGust(p.T); p.Sheet = Mathf.MoveTowards(p.Sheet, 0.7f + 0.35f * haul, dt * 1.4f);
            float pull = p.Sheet * p.Gust, off = Mathf.Abs(Mathf.DeltaAngle(p.Yaw, 270)); p.V = Mathf.Lerp(p.V, 1.6f + 8.6f * Mathf.Min(1.25f, pull) * Mathf.Clamp01(1.15f - off / 95), 1 - Mathf.Exp(-dt * 0.5f)); p.Turn = Mathf.Lerp(p.Turn, steer * (9 + p.V * 1.9f), 1 - Mathf.Exp(-dt * 1.6f)); p.Yaw = 270 + Mathf.Clamp(Mathf.DeltaAngle(270, p.Yaw + p.Turn * dt), -62, 62); p.X += fw.x * p.V * dt; p.Z += fw.z * p.V * dt;
            float want = Mathf.Max(0, pull - 0.95f) * 1.9f + Mathf.Abs(p.Turn) * 0.006f; p.Heel = Mathf.Lerp(p.Heel, want, 1 - Mathf.Exp(-dt * 1.8f)); p.Bump -= dt; if (p.Heel > 0.8f) { p.Wet += dt * (p.Heel - 0.5f); if (p.Wet > 0.7f) { p.Wet = 0; p.Casks--; AirSounds.Under("splash", 0.7f); Haptics.Hit(0.7f); Hud.Say(p.Casks > 8 ? "A barrel's over the side! Let the sail out!" : "Another one. Gaia can smell you from here.", Hud.Coral, 2); if (p.Casks <= 0) { RabeloEnd(true); Toast("Not one barrel left. The fish of Porto thank you and will not be up tomorrow.", true); return; } } } else p.Wet = Mathf.Max(0, p.Wet - dt * 0.4f);
            void Knock(float push, string say) { p.Z += push; if (p.Bump > 0) return; p.Bump = 2; p.V *= 0.45f; CarSound.Any("thud"); Haptics.Hit(0.8f); Hud.Say(say, Hud.Coral, 1.8f); }
            if (p.Z < -583) { p.Z = -583; Knock(0, "That's the wall of Gaia."); p.Yaw = Mathf.MoveTowardsAngle(p.Yaw, 282, 30 * dt); } if (p.Z > -441) { p.Z = -441; Knock(0, "That's the quay. People live there."); p.Yaw = Mathf.MoveTowardsAngle(p.Yaw, 258, 30 * dt); }
            foreach (var (x, z, r) in RabRocks) if (Mathf.Abs(p.X - x) < 15 && Mathf.Abs(p.Z - z) < r) Knock((p.Z < z ? -1 : 1) * 9 * dt, "He's anchored! He's been anchored since May!");
            // The other three: the red one's quick and nervous, the white one's steady, the blue one had lunch.
            int place = 1; for (int i = 0; i < 3; i++) { float g = RabGust(p.T + p.Fp[i]), v = (i == 0 ? 8.3f + 1.3f * Mathf.Sin(p.T * 0.23f) : i == 1 ? 8 : 7.4f) * (0.72f + 0.28f * g) * Mathf.Clamp01(p.T / 5) + Mathf.Clamp((p.Fx[i] - p.X) * 0.008f, -0.8f, 0.8f); p.Fx[i] -= v * dt; float lane = -556 + i * 32 + (i > 0 ? 8 : 0) + 9 * Mathf.Sin(p.Fx[i] * 0.011f + i * 2); foreach (var (x, z, r) in RabRocks) if (Mathf.Abs(p.Fx[i] - x) < 60 && Mathf.Abs(lane - z) < r + 5) lane = z + (lane < z ? -1 : 1) * (r + 6); p.Fz[i] = Mathf.MoveTowards(p.Fz[i], Mathf.Clamp(lane, -580, -444), 2.6f * dt); if (p.Fx[i] < p.X) place++; if (Mathf.Abs(p.Fx[i] - p.X) < 15 && Mathf.Abs(p.Fz[i] - p.Z) < 4.6f) { float s = p.Z < p.Fz[i] ? -1 : 1; p.Fz[i] -= s * 2 * dt; Knock(s * 4 * dt, i == 0 ? "\"Olha a pintura!\" Mind the paint!" : i == 1 ? "\"Good afternoon.\"" : "\"Is that a race? Are we in a race?\""); } }
            p.Place = place; if (p.Sea != null) { p.Sea.volume = Mathf.Clamp01(0.1f + p.V * 0.05f + p.Heel * 0.3f); p.Sea.pitch = 0.9f + p.V * 0.02f; } RabeloSeat(); JobButton("motor-boat", null, Mathf.InverseLerp(RabX0, RabX1, p.X), p.Heel > 0.6f ? Hud.Coral : p.Gust > 1.15f ? Hud.Gold : Hud.Mint); if (p.X <= RabX1) RabeloDone();
        }
        void RabeloDone()
        {
            var p = rabelo; int mark = Mathf.Clamp(Mathf.RoundToInt((p.Place == 1 ? 60 : p.Place == 2 ? 42 : p.Place == 3 ? 28 : 16) + p.Casks / 12f * 40), 0, 100); bool best = mark > Save.rabeloBest, first = Save.rabeloDay != Save.day; Save.rabeloBest = Mathf.Max(Save.rabeloBest, mark); Save.rabeloDay = Save.day; int pay = (first ? p.Casks * 110 : p.Casks * 15) + (first && p.Place == 1 ? 1200 : 0); Save.money += pay; Sfx("cash_rustle", 0.5f); Save[Need.Fun] += 18; Save[Need.Energy] -= 6; GainXp(Skill.Driving, 14 + mark / 6); Sfx("jingle_skill", 0.6f); if (p.Place == 1) PlayClip(Resources.Load<AudioClip>("PocketPet/Holiday/cheer"), 0.6f);
            string how = p.Place == 1 ? "First to the sea!" : p.Place == 2 ? "Second to the sea." : p.Place == 3 ? "Third. The blue one stopped for a swim." : "Last, but the view was lovely."; int casks = p.Casks; RabeloEnd(true); Toast(how + " " + casks + " barrels of 12 still aboard. $" + pay.ToString("N0") + (best ? ", and your best run yet." : ".")); if (!Shooting) Save.Write();
        }
        void RabeloEnd(bool step)
        {
            var p = rabelo; rabelo = null; if (p == null) return; float x = p.X; if (p.Boat != null) Destroy(p.Boat.gameObject); foreach (var f in p.Foe) if (f != null) Destroy(f.gameObject); if (waypoint != null) ClearWaypoint(false, true);
            if (You.Mover == RabeloHold) { You.Mover = null; You.InAir = false; Rooftops.Aloft = false; You.ResetAll(); You.Look.Play("idle"); if (!InCar && Abroad.Here != null && Abroad.Here.Id == "porto") { var at = x < -300 ? Porto.S3(-730, 0.05f, -415) : RabeloFoot; You.transform.SetPositionAndRotation(at, Quaternion.Euler(0, x < -300 ? 180 : 0, 0)); upLast = at; Rig.Yaw = x < -300 ? 180 : 0; Rig.Snap(); } }
        }

        // ---------- The dive ----------

        class DiveRun { public Vector3 At, Vel; public bool Cliff; public float Yaw = 180, Look = 100, Sea = -3.6f, High = 26; public float Spin, Total, T; public bool Tuck; public Vector3 Push; }
        /// Off the scaffold, twenty-five meters. Push the stick to tuck, let go to open. Go in straight, either end first.
        void DiveGo() { if (dive != null || Abroad.Here == null) return; dive = new DiveRun { At = You.transform.position + Vector3.up * 0.95f, Vel = new Vector3(0, 4.2f, -2.6f) }; DiveOff(); }
        void DiveOff() { You.ResetAll(); gunOut = false; Rooftops.On = null; You.Mover = DiveHold; You.Look.Play("jump"); Sfx("cloth1", 0.6f); Haptics.Hit(0.3f); DiveSeat(); }
        bool DiveHold(Vector3 push, bool run, float dt) { var p = dive; if (p == null) return false; p.Push = push; return true; }
        void DiveSeat() { var p = dive; var rot = Quaternion.Euler(p.Total, p.Yaw, 0); var feet = p.At - rot * Vector3.up * (p.Tuck ? 0.6f : 0.95f); You.transform.SetPositionAndRotation(feet, rot); upLast = feet; You.InAir = true; Rooftops.Aloft = true; Rooftops.On = null; string want = p.Tuck ? "roll" : "jump"; if (You.Look.Current != want) You.Look.Play(want); eyesBack = CameraRig.Clock + 0.2f; Rig.Yaw = Mathf.LerpAngle(Rig.Yaw, p.Look, 0.12f); }
        void DiveTick(float dt, Vector3 me)
        {
            var p = dive; if (p == null) { if (Rooftops.On != null && Rooftops.On == Porto.DiveDeck && !InCar && !OnLadder && !gunOut && !Hud.Busy && me.z < Porto.S3(0, 0, Porto.DiveEdge + 3).z) { if (Save.First("portodive")) Hud.Say("Twenty-five meters. Push the stick to tuck and spin, let go to stretch out, go in straight.", Hud.Gold, 5); JobButton("man-running", DiveGo, 1, Hud.Gold); } return; }
            if (InCar || You.Mover != DiveHold) { DiveEnd(false); return; } if (Speed == 0) return; dt = Mathf.Min(dt, 0.05f) * 0.72f; p.T += dt; p.Tuck = p.Push.sqrMagnitude > 0.12f && p.T > 0.12f; p.Spin = Mathf.Lerp(p.Spin, p.Tuck ? 560 : p.T < 0.3f ? 60 : 74, 1 - Mathf.Exp(-dt * (p.Tuck ? 5 : 9))); p.Total += p.Spin * dt; p.Vel += Vector3.down * 9.8f * dt; p.At += p.Vel * dt; DiveSeat(); JobButton("stopwatch", null, Mathf.InverseLerp(p.High, 0, p.At.y - p.Sea + 0.4f), p.Tuck ? Hud.Gold : Hud.Mint); if (p.At.y < p.Sea) { if (p.Cliff) CliffIn(); else DiveIn(); }
        }
        static int DiveMark(float total, out int half) { half = Mathf.RoundToInt(total / 180); float off = Mathf.Abs(total - half * 180); return off > 62 ? 0 : Mathf.Clamp(Mathf.RoundToInt((30 + 14 * Mathf.Min(half, 5)) * (1 - off / 75)), 1, 100); }
        void DiveIn()
        {
            var p = dive; int mark = DiveMark(p.Total, out int half); AirSounds.Under("splash", mark == 0 ? 1 : 1 - mark * 0.006f); Haptics.Hit(mark == 0 ? 1 : 0.5f); bool best = mark > Save.diveBest, first = Save.diveDay != Save.day; if (best) Save.diveBest = mark; Save[Need.Hygiene] += 6; Save[Need.Energy] -= 6; GainXp(Skill.Fitness, 8 + mark / 8); DiveEnd(true);
            if (mark == 0) { Save[Need.Fun] += 4; if (diveBoy != null) NpcLine(diveBoy, "Oof! Flat! They heard that in Braga!", 4); Toast("Flat as a sardine. Tino threw you a rope and a comment.", true); if (!Shooting) Save.Write(); return; }
            Save[Need.Fun] += 18; int pay = first ? 9 * mark : best ? 3 * mark : 0; if (pay > 0) { Save.money += pay; Sfx("cash_rustle", 0.4f); } Sfx("jingle_skill", 0.6f); if (mark >= 60) PlayClip(Resources.Load<AudioClip>("PocketPet/Holiday/cheer"), 0.5f); if (diveBoy != null) NpcLine(diveBoy, mark >= 80 ? "Carago! Who ARE you?" : mark >= 50 ? "Not bad! For a tourist!" : "You lived. That's the first rule.", 4); Toast((half / 2f).ToString("0.#") + (half == 2 ? " turn, " : " turns, ") + (half % 2 == 1 ? "head first, " : "feet first, ") + mark + " out of 100" + (best ? ", your best." : ".") + (pay > 0 ? " The bridge threw coins: $" + pay + "." : "")); if (!Shooting) Save.Write();
        }
        void DiveEnd(bool wet) { var p = dive; dive = null; if (p == null) return; if (You.Mover == DiveHold) { You.Mover = null; You.InAir = false; Rooftops.Aloft = false; You.ResetAll(); You.Look.Play("idle"); if (p.Cliff) { if (!InCar && Abroad.Here != null) { if (Abroad.Here.Id == "santorini") SetLow(Santorini.DiveFoot, 90); else if (Abroad.Here.Id == "dubrovnik") SetLow(Dubrovnik.DiveFoot, 90); else if (Abroad.Here.Id == "cancun") SetLow(Cancun.SinkFoot, 0); } return; } if (!InCar && Abroad.Here != null && Abroad.Here.Id == "porto") { var at = Porto.S3(417, 0.05f, -419.4f); You.transform.SetPositionAndRotation(at, Quaternion.Euler(0, 270, 0)); upLast = at; Rig.Yaw = 270; Rig.Snap(); } } }

        // ---------- The tour's pictures ----------

        IEnumerator PortoShots(Func<string, Vector3, Vector3, float, float, IEnumerator> look, Action<string, bool> test, Func<string, float, IEnumerator> snap)
        {
            Vector3 W(float x, float y, float z) => Porto.S3(x, y, z); yield return look("ribeira-night", W(-7, 1.7f, -372), W(-7, 8, -320), 80, 21.5f); yield return look("two-deck-bridge", W(330, 1.7f, -420), W(404, 24, -512), 74, 18); yield return look("bridge-from-gaia", W(300, 1.7f, -603), W(400, 24, -500), 76, 10); yield return look("tile-hall", W(160, 2, 150), W(108, 8, 168), 84, 13); yield return look("bookshop", W(-112, 1.7f, 6.4f), W(-112, 5, 20), 84, 14);
            yield return look("clerigos", W(-90, 1.7f, -112), W(-121, 40, -66), 80, 16); yield return look("carmo", W(-160, 1.7f, -90), W(-185, 8, -40), 80, 16); yield return look("aliados", W(-7, 3, 170), W(-7, 40, 306), 72, 17); yield return look("cathedral", W(398, 44, -330), W(434, 56, -300), 84, 17); yield return look("wine-cellar", W(-34, 1.8f, -652), W(-34, 2.4f, -690), 80, 12); yield return look("foz", W(-752, 1.7f, -60), W(-800, 1, -160), 78, 18.6f); yield return look("casa-da-musica", W(-560, 1.7f, 152), W(-520, 16, 100), 78, 11); yield return look("quinta", W(705, 58, 572), W(705, 62, 540), 82, 18); yield return look("vines", W(600, 1.7f, 420), W(705, 40, 520), 76, 9);
            IEnumerator Play(float seconds) { for (float t = 0; t < seconds; t += Time.deltaTime) yield return null; }
            IEnumerator Stand(Vector3 p, float yaw, Rooftops.Deck on = null) { You.ResetAll(); Rooftops.On = null; Rooftops.Aloft = false; if (on == null) You.Place(p, yaw); else { p.y = on.Y; You.transform.SetPositionAndRotation(p, Quaternion.Euler(0, yaw, 0)); Rooftops.On = on; Rooftops.Aloft = true; } upLast = You.transform.position; Rig.Yaw = yaw; Rig.Snap(); Abroad.Stream(p, true); yield return Play(0.6f); }
            Hud.Root.gameObject.SetActive(true); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Cam.fieldOfView = 60; SetSpeed(1); int money = Save.money; float minute = Save.minute; Save.minute = 11 * 60; Save.rabeloBest = Save.diveBest = 0; Save.rabeloDay = Save.diveDay = Save.lanternDay = -1;
            // The barrel boats.
            yield return Stand(RabeloFoot, 0); test("Dona Adelaide's on the quay", boatBoss != null && Town.Walkable(RabeloFoot)); test("the boat's tied up", rabeloIdle != null); yield return snap("2550-the-barrel-boats", 0.1f); RabeloGo(); test("the oar's yours", rabelo != null && You.Mover == RabeloHold);
            if (rabelo != null) { rabelo.T = 0.1f; yield return Play(0.6f); yield return snap("2551-under-way", 0.05f); if (rabelo != null) { rabelo.X = -200; rabelo.Z = -512; rabelo.V = 8; rabelo.Heel = 0.9f; rabelo.Fx[0] = -214; rabelo.Fx[1] = -170; rabelo.Fx[2] = -150; yield return Play(0.2f); yield return snap("2552-neck-and-neck", 0.05f); } if (rabelo != null) { rabelo.Casks = 11; rabelo.X = RabX1 + 2; rabelo.Fx[0] = rabelo.Fx[1] = rabelo.Fx[2] = -600; rabelo.V = 8; rabelo.Yaw = 270; for (int n = 0; n < 60 && rabelo != null; n++) yield return null; } test("first to the sea, " + Save.rabeloBest, rabelo == null && Save.rabeloBest > 80); test("you're on the quay at Foz", Town.Walkable(You.transform.position)); }
            // The scaffold on the bridge.
            test("the scaffold has a floor", Porto.DiveDeck != null && Porto.DiveDeck.Open(Porto.DiveSpot)); yield return Stand(Porto.DiveSpot, 180, Porto.DiveDeck); yield return snap("2553-on-the-scaffold", 0.1f); DiveGo(); test("you jumped", dive != null); if (dive != null) { dive.Total = 200; dive.Tuck = true; dive.At.y = 14; dive.Vel.y = -9; yield return null; yield return snap("2554-diving", 0.02f); if (dive != null) { dive.Total = 536; dive.Spin = 20; dive.At.y = -3.2f; dive.Vel.y = -20; for (int n = 0; n < 40 && dive != null; n++) yield return null; } test("you went in clean, " + Save.diveBest, dive == null && Save.diveBest > 40); test("and out by the rope", Town.Walkable(You.transform.position)); }
            // Balloons over the square, the top of the bridge, the cathedral rock, the tower.
            Save.minute = 21 * 60; yield return Stand(BalloonFoot, 180); test("Zulmira has balloons", balloonLady != null && Town.Walkable(BalloonFoot)); BalloonUp(); for (int i = 0; i < paperUp.Count; i++) paperUp[i].position += Vector3.up * i * 1.4f; Rig.ShoulderPitch = -14; yield return snap("2555-paper-balloons", 0.1f); Save.minute = 18.6f * 60; yield return Stand(W(400, 42, -440), 200); test("the top of the bridge can be stood on", Mathf.Max(Abroad.Feet, You.transform.position.y) > 41); yield return snap("2556-the-top-of-the-bridge", 0.1f); yield return Stand(W(376, 42, -667), 10); yield return snap("2557-sundown-from-the-morro", 0.1f); if (Porto.TorreTop != null) { yield return Stand(W(-121, 60, -62), 180, Porto.TorreTop); yield return snap("2558-from-the-clerigos-tower", 0.1f); }
            Save.money = money; Save.minute = minute; Save.rabeloBest = Save.diveBest = 0; Save.rabeloDay = Save.diveDay = Save.lanternDay = -1; Rooftops.On = null; Rooftops.Aloft = false; You.ResetAll();
        }
    }
}

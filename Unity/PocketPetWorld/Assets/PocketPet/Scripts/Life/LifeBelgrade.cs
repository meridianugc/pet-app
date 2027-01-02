using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// What moves in Belgrade: Tesla's coil and a tube that lights up in your bare hand, four musicians who follow you for as long as the
    /// money does, ten threes on the court in the fortress moat, a boat across the Sava, and four towers to jump off.
    public partial class Life
    {
        TeslaRun tesla; BandRun bandRun; HoopRun hoop; Shuttle savaBoat; Avatar professor, courtBoss; readonly Avatar[] bandMen = new Avatar[4]; AudioSource bandSong;

        // ---------- Half a million volts ----------

        class TeslaRun { public float T, Charge, Flash, Bolt; public int Round, Good; public bool Up = true; public Transform Root; public LineRenderer[] Arcs; public Renderer Tube; }
        bool TeslaHold(Vector3 push, bool run, float dt) => tesla != null;
        void TeslaGo()
        {
            var land = Abroad.Here; if (tesla != null || land == null) return; if (Speed == 0) SetSpeed(1); You.ResetAll(); gunOut = false; var r = tesla = new TeslaRun { T = -2 }; r.Root = new GameObject("Lightning").transform; r.Root.SetParent(land.Root, false); r.Arcs = new LineRenderer[5]; var hot = Shapes.Glow(Shapes.Hex("#C9B8FF"));
            for (int i = 0; i < r.Arcs.Length; i++) { var go = new GameObject("Arc"); go.transform.SetParent(r.Root, false); var l = r.Arcs[i] = go.AddComponent<LineRenderer>(); l.sharedMaterial = hot; l.useWorldSpace = true; l.positionCount = 12; l.startWidth = i == 0 ? 0.07f : 0.035f; l.endWidth = 0.02f; l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; l.enabled = false; }
            var tube = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(tube.GetComponent<Collider>()); tube.name = "Tube"; tube.transform.SetParent(r.Root, false); tube.transform.localScale = new Vector3(0.05f, 0.6f, 0.05f); r.Tube = tube.GetComponent<Renderer>(); r.Tube.sharedMaterial = Shapes.Mat(Shapes.Hex("#DDE6EA"), 0.8f);
            SetLow(Belgrade.TubeAt, 180); You.Mover = TeslaHold; AirSounds.Under("breaker", 0.7f); if (professor != null) NpcLine(professor, "Hold the tube. No wires, you see? It's perfectly safe. Tap when the coil is full. Before it is more than full, please.", 6);
        }
        static Vector3 CoilTop => Belgrade.CoilAt + Vector3.up * 4.55f;
        void ArcTo(LineRenderer l, Vector3 a, Vector3 b, float wild) { l.enabled = true; int n = l.positionCount; for (int i = 0; i < n; i++) { float t = i / (n - 1f); var p = Vector3.Lerp(a, b, t); if (i > 0 && i < n - 1) p += UnityEngine.Random.insideUnitSphere * wild * Mathf.Sin(t * Mathf.PI); l.SetPosition(i, p); } }
        void TeslaTap()
        {
            var r = tesla; if (r == null || r.T < 0 || r.Flash > 0) return; bool ok = r.Charge > 0.8f && r.Charge < 0.97f; r.Round++; r.Flash = 1.5f; if (ok) { r.Good++; PlayClip(Resources.Load<AudioClip>("PocketPet/Places/thunder_near"), 0.45f); Haptics.Hit(1); r.Tube.sharedMaterial = Shapes.Glow(Shapes.Hex("#D8C8FF")); Save[Need.Fun] += 6; } else { r.Flash = 0.9f; AirSounds.Under("breaker", 0.5f); Hud.Say(r.Charge < 0.8f ? "A fizz. Too early." : "Clunk. The fuse went first.", Hud.Coral, 1.6f); }
        }
        void TeslaTick(Vector3 me, float dt)
        {
            var r = tesla; if (r == null) { if (professor != null && !InCar && !gunOut && !Hud.Busy && Flat(me - Belgrade.TubeAt).magnitude < 2.6f) { if (Save.First("teslacoil")) Hud.Say("A glass tube on a stand, plugged into nothing. The man in the white coat is smiling at you.", Hud.Gold, 5); JobButton("high-voltage", TeslaGo, 1, Hud.Gold); } return; }
            if (InCar || dying || You.Mover != TeslaHold) { TeslaStop(false); return; } if (Speed == 0) return; dt = Mathf.Min(dt, 0.1f); r.T += dt; Rig.Yaw = Mathf.LerpAngle(Rig.Yaw, 180, dt * 4); var hand = You.transform.position + You.transform.rotation * new Vector3(0.28f, 1.35f, 0.5f); r.Tube.transform.SetPositionAndRotation(hand, Quaternion.Euler(0, 0, 12)); if (r.T < 0) return;
            r.Bolt -= dt; bool redraw = r.Bolt <= 0; if (redraw) r.Bolt = 0.05f;
            if (r.Flash > 0)
            {
                bool good = r.Tube.sharedMaterial == Shapes.Glow(Shapes.Hex("#D8C8FF")); r.Flash -= dt; if (redraw) for (int i = 0; i < r.Arcs.Length; i++) { if (!good) { r.Arcs[i].enabled = false; continue; } float a = UnityEngine.Random.value * 6.28f; ArcTo(r.Arcs[i], CoilTop, i == 0 ? hand + Vector3.up * 0.55f : CoilTop + new Vector3(Mathf.Cos(a) * 3.4f, UnityEngine.Random.Range(-1.8f, 1.6f), Mathf.Sin(a) * 3.4f), i == 0 ? 0.4f : 0.5f); }
                if (r.Flash <= 0) { r.Charge = 0; foreach (var l in r.Arcs) l.enabled = false; r.Tube.sharedMaterial = Shapes.Mat(Shapes.Hex("#DDE6EA"), 0.8f); if (r.Round >= 5) TeslaStop(true); } return;
            }
            r.Charge += dt * (0.42f + r.Round * 0.13f); if (r.Charge >= 1.05f) { TeslaTap(); return; } if (redraw) { for (int i = 1; i < r.Arcs.Length; i++) if (UnityEngine.Random.value < r.Charge * 0.6f) { float a = UnityEngine.Random.value * 6.28f; ArcTo(r.Arcs[i], CoilTop, CoilTop + new Vector3(Mathf.Cos(a), UnityEngine.Random.Range(-0.4f, 0.5f), Mathf.Sin(a)) * (1.1f + r.Charge * 0.9f), 0.2f); } else r.Arcs[i].enabled = false; } bool ready = r.Charge > 0.8f && r.Charge < 0.97f; JobButton("high-voltage", TeslaTap, Mathf.Clamp01(r.Charge), ready ? Hud.Mint : r.Charge >= 0.97f ? Hud.Coral : Hud.Gold);
        }
        void TeslaStop(bool done)
        {
            var r = tesla; if (r == null) return; tesla = null; if (r.Root != null) Destroy(r.Root.gameObject); if (You.Mover == TeslaHold) { You.Mover = null; You.ResetAll(); You.Look.Play("idle"); } if (!done) return; bool first = Save.teslaDay != Save.day; Save.teslaDay = Save.day; Save.teslaBest = Mathf.Max(Save.teslaBest, r.Good); Save[Need.Fun] += first ? 14 : 4; GainXp(Skill.Mechanic, (first ? 6 : 2) + r.Good * 2); GainXp(Skill.Creativity, r.Good * 2); Sfx("jingle_skill", 0.5f); if (professor != null) NpcLine(professor, r.Good == 5 ? "Five! He'd have hired you. He'd have forgotten to pay you, but he'd have hired you." : r.Good >= 3 ? "Good hands. A little singed. It suits you." : "Edison also had days like this. Most of them.", 5); if (!Shooting) Save.Write();
        }

        // ---------- The band that follows you ----------

        class BandRun { public float Mood = 0.75f, T, Off, Top; public int Spent, Tips; public readonly Vector3[] Way = new Vector3[40]; public int Head; public float Step; }
        static readonly string[] bandNames = { "Boban", "Šaban", "Dejan", "Little Miki" }; static readonly string[] bandModels = { "OldClassy_Male", "Casual_Bald", "Suit_Male", "Casual2_Male" };
        void BandGo()
        {
            const int fare = 20; if (bandRun != null || bandMen[0] == null) return; if (!CanBuy(Save, fare)) { NpcLine(bandMen[0], "Twenty and we play. Nothing, and we still play, but for that table.", 4); return; } Spend(fare, "The band"); if (Speed == 0) SetSpeed(1); bandRun = new BandRun { Spent = fare }; for (int i = 0; i < bandRun.Way.Length; i++) bandRun.Way[i] = You.transform.position; NpcLine(bandMen[0], "Now we're yours. Walk! Go to the bottom of the street. A little something on the forehead and we don't slow down.", 6);
        }
        void BandTip() { var b = bandRun; if (b == null) return; if (!CanBuy(Save, 5)) { Hud.Say("Your pocket's empty. They've noticed.", Hud.Coral, 2); return; } Spend(5, "Stuck on a trumpeter's forehead"); b.Spent += 5; b.Tips++; b.Mood = Mathf.Min(1, b.Mood + 0.3f); Sfx("cash_rustle", 0.4f); You.Look.Play("pickup"); int who = b.Tips % 4; if (bandMen[who] != null) { bandMen[who].Play("victory"); } }
        void BandTick(Vector3 me, float dt, float m, Abroad.Land land)
        {
            bool here = m >= 11 * 60 || m < 2 * 60; float near = 999; for (int i = 0; i < 4; i++)
            {
                var home = Belgrade.SkadarStart + new Vector3(-2.4f + i * 1.5f, 0, 6 + (i % 2) * 0.7f); var a = bandMen[i]; float far = Flat(me - (a != null ? a.transform.position : home)).magnitude; if (a == null && (here || bandRun != null) && far < 80) { a = bandMen[i] = Avatar.Spawn(land.Root, bandModels[i], 1, i + 1, i, 2, bandNames[i]); a.transform.SetPositionAndRotation(home, Quaternion.Euler(0, 180, 0)); a.Play("idle", false, true); StreetHorn(a.transform, i); } else if (a != null && (bandRun == null && !here || far > 130)) { Destroy(a.gameObject); bandMen[i] = a = null; } if (a == null) continue; near = Mathf.Min(near, far);
                Vector3 to = home; if (bandRun != null) { int back = (bandRun.Head - 5 - i / 2 * 4 + 80) % 40; to = bandRun.Way[back]; var side = Quaternion.Euler(0, You.transform.eulerAngles.y, 0) * Vector3.right * (i % 2 == 0 ? -0.75f : 0.75f); if (Town.Walkable(to + side)) to += side; to.y = 0; }
                var gap = Flat(to - a.transform.position); if (gap.magnitude > 0.25f && (bandRun != null || gap.magnitude > 0.6f)) { float v = Mathf.Clamp(gap.magnitude * 2, 1.2f, 5.6f); a.transform.position += Vector3.ClampMagnitude(gap.normalized * v * dt, gap.magnitude); a.transform.rotation = Quaternion.Slerp(a.transform.rotation, Quaternion.LookRotation(gap), dt * 8); if (a.Current != "walk" && a.Current != "victory") a.Play("walk", false, true); } else if (a.Current == "walk") a.Play("idle", false, true);
            }
            float loud = near < 45 && here ? Mathf.InverseLerp(45, 4, near) * (InCar ? 0.3f : 1) * (bandRun != null ? 0.65f : 0.3f) : 0; if (loud > 0 && bandSong == null) { var go = new GameObject("Band"); go.transform.SetParent(land.Root, false); bandSong = go.AddComponent<AudioSource>(); bandSong.clip = Resources.Load<AudioClip>("PocketPet/Radio/waltz"); bandSong.loop = true; bandSong.spatialBlend = 0; bandSong.volume = 0; bandSong.Play(); } if (bandSong != null) { bandSong.volume = Mathf.MoveTowards(bandSong.volume, loud, dt * 0.6f); bandSong.pitch = Mathf.Lerp(bandSong.pitch, bandRun != null ? 0.86f + bandRun.Mood * 0.34f : 0.96f, dt * 2); if (loud <= 0 && bandSong.volume <= 0) { Destroy(bandSong.gameObject); bandSong = null; } }
            var b = bandRun; if (b == null) { if (bandMen[0] != null && here && !InCar && !gunOut && !Hud.Busy && Flat(me - bandMen[0].transform.position).magnitude < 4 && tesla == null) { if (Save.First("skadarband")) Hud.Say("They stop talking. They look at your shoes. They look at each other.", Hud.Gold, 4); JobButton("money-bag", BandGo, 1, Hud.Gold); } return; }
            if (InCar || dying || bandMen[0] == null) { BandEnd(false); return; } if (Speed == 0) return; b.T += dt; b.Step -= dt; var last = b.Way[b.Head]; if (Flat(me - last).magnitude > 0.5f) { b.Head = (b.Head + 1) % 40; b.Way[b.Head] = me; } b.Mood -= dt * (0.05f + b.T * 0.0004f); Save[Need.Fun] += dt * b.Mood * 0.6f; Save[Need.Social] += dt * b.Mood * 0.4f;
            if (b.Mood <= 0) { NpcLine(bandMen[0], "Good night, boss! We have another gentleman. A generous one.", 4); BandEnd(false); return; } if (Flat(me - Belgrade.SkadarEnd).magnitude < 16) { BandEnd(true); return; } if (Flat(me - Belgrade.SkadarStart).magnitude > 340) { BandEnd(false); return; } JobButton("money-bag", BandTip, b.Mood, b.Mood < 0.3f ? Hud.Coral : b.Mood > 0.7f ? Hud.Mint : Hud.Gold);
        }
        static void StreetHorn(Transform on, int i)
        {
            var go = new GameObject("Instrument").transform; go.SetParent(on, false); var k = new Kit(); var brass = Shapes.Mat(Shapes.Hex("#D9AE4E"), 0.85f); var wood = Shapes.Mat(Shapes.Hex("#8A4A24"), 0.6f); var dark = Shapes.Mat(Shapes.Hex("#231F1C"), 0.3f); Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
            if (i == 0) { k.Tube(brass, V(0.05f, 1.32f, 0.2f), V(0.05f, 1.3f, 0.62f), 0.014f, 7); k.Tube(brass, V(0.05f, 1.3f, 0.6f), V(0.05f, 1.29f, 0.78f), 0.02f, 12, false, 0.075f); k.Tube(brass, V(0.05f, 1.24f, 0.28f), V(0.05f, 1.24f, 0.56f), 0.014f, 7); for (int v = 0; v < 3; v++) k.Tube(brass, V(0.05f, 1.2f, 0.36f + v * 0.05f), V(0.05f, 1.36f, 0.36f + v * 0.05f), 0.016f, 7); }
            else if (i == 1) { k.Box(dark, V(-0.17f, 1.08f, 0.32f), V(0.12f, 0.36f, 0.2f), 0, 1, true, true); k.Box(dark, V(0.17f, 1.08f, 0.32f), V(0.12f, 0.36f, 0.2f), 0, 1, true, true); for (int f = 0; f < 7; f++) k.Box(Shapes.Mat(Shapes.Hex(f % 2 == 0 ? "#B8322E" : "#E8DCC2"), 0.2f), V(-0.1f + f * 0.034f, 1.08f, 0.32f), V(0.03f, 0.33f, 0.18f), 0, 1, true, true); k.Box(Shapes.Mat(Shapes.Hex("#F4F1E8"), 0.6f), V(0.24f, 1.08f, 0.33f), V(0.03f, 0.3f, 0.12f), 0, 1, true, true); }
            else if (i == 2) { k.Box(wood, V(-0.2f, 1.34f, 0.24f), V(0.2f, 0.05f, 0.34f), 0, 1, true, true); k.Box(dark, V(-0.2f, 1.36f, 0.52f), V(0.035f, 0.03f, 0.28f), 0, 1, true, true); k.Tube(wood, V(-0.42f, 1.42f, 0.2f), V(0.24f, 1.4f, 0.34f), 0.007f, 5); }
            else { k.Tube(wood, V(0.24f, 0.78f, 0.3f), V(0.24f, 0.78f, 0.44f), 0.27f, 16); k.Tube(wood, V(0.24f, 1.08f, 0.31f), V(0.24f, 1.08f, 0.43f), 0.2f, 16); k.Box(dark, V(0.24f, 1.44f, 0.38f), V(0.05f, 0.66f, 0.03f), 0, 1, true, true); for (int s = 0; s < 4; s++) k.Tube(brass, V(0.225f + s * 0.01f, 0.62f, 0.45f), V(0.225f + s * 0.01f, 1.76f, 0.4f), 0.002f, 3, false); }
            k.Build(go, "Instrument", true, true);
        }
        void BandEnd(bool done)
        {
            var b = bandRun; if (b == null) return; bandRun = null; if (!done) return; bool first = Save.bandDay != Save.day; Save.bandDay = Save.day; Save[Need.Fun] += first ? 22 : 8; Save[Need.Social] += first ? 20 : 8; GainXp(Skill.Charisma, (first ? 14 : 4) + Mathf.RoundToInt(b.Mood * 8)); PlayClip(Resources.Load<AudioClip>("PocketPet/Holiday/cheer"), 0.35f); if (bandMen[0] != null) NpcLine(bandMen[0], b.Mood > 0.6f ? "The whole street thinks you got married. You should go with it." : "You walk like a man counting. But you got here.", 5); Toast("All the way down Skadarlija with your own band. $" + b.Spent + ", mostly on foreheads."); if (!Shooting) Save.Write();
        }

        // ---------- Ten threes ----------

        class HoopRun { public int Shot, Good; public float Pull, Wait, Fly = -1, Time = 60; public bool In, Down; public Vector3 From, To; public Transform Ball; public float Peak; }
        static Vector3 HoopSpot(int shot) { float a = (28 + shot / 2 * 31) * Mathf.Deg2Rad; var h = Belgrade.HoopAt; return new Vector3(h.x + Mathf.Cos(a) * 7.05f, Belgrade.ShootAt.y, h.z - Mathf.Sin(a) * 7.05f); }
        bool HoopHold(Vector3 push, bool run, float dt) => hoop != null;
        void HoopStand() { var at = HoopSpot(Mathf.Min(9, hoop.Shot)); float yaw = Quaternion.LookRotation(Flat(Belgrade.HoopAt - at)).eulerAngles.y; SetLow(at, yaw); You.Mover = HoopHold; Rig.ShoulderPitch = -8; hoop.Pull = 0; hoop.Down = false; }
        void HoopGo()
        {
            const int stake = 20; if (hoop != null || Abroad.Here == null) return; if (!CanBuy(Save, stake)) { if (courtBoss != null) NpcLine(courtBoss, "Twenty in the hat. Everybody's twenty. That's how it's serious.", 4); return; } Spend(stake, "Twenty in the hat"); if (Speed == 0) SetSpeed(1); You.ResetAll(); gunOut = false; hoop = new HoopRun(); var ball = new GameObject("Basketball").transform; ball.SetParent(Abroad.Here.Root, false); var skin = Shapes.Mat(Shapes.Hex("#C8642A"), 0.25f); Shapes.Ball(ball, Vector3.zero, 0.24f, skin); var k = new Kit(); var line = Shapes.Mat(Shapes.Hex("#231F1C"), 0.1f); for (int i = 0; i < 16; i++) { float a = i * Mathf.PI / 8, c = a + Mathf.PI / 8; k.Tube(line, new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 0.12f, new Vector3(Mathf.Cos(c), 0, Mathf.Sin(c)) * 0.12f, 0.004f, 4, false); k.Tube(line, new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * 0.12f, new Vector3(Mathf.Cos(c), Mathf.Sin(c), 0) * 0.12f, 0.004f, 4, false); } k.Build(ball, "Seams", false, true); hoop.Ball = ball; HoopStand(); if (courtBoss != null) NpcLine(courtBoss, "Ten from the line, one minute. Let go when it's full. My grandmother makes six.", 5);
        }
        void HoopShoot()
        {
            var h = hoop; if (h == null || h.Fly >= 0 || h.Wait > 0) return; float off = h.Pull - 0.82f, room = 0.085f - h.Shot * 0.003f; h.In = Mathf.Abs(off) < room; var fwd = Flat(Belgrade.HoopAt - You.transform.position).normalized; h.From = You.transform.position; h.From.y = SandFeet.Feet + 2.05f; h.From += fwd * 0.3f; h.To = Belgrade.HoopAt + (h.In ? Vector3.zero : fwd * Mathf.Clamp(off * 2.6f, -1.5f, 0.42f) + Vector3.Cross(Vector3.up, fwd) * Mathf.Sin(h.Shot * 2.3f) * 0.26f); h.Peak = 1.9f; h.Fly = 0; You.Look.Play("jump"); Sfx("cloth1", 0.4f); Haptics.Hit(0.2f);
        }
        void HoopTick(Vector3 me, float dt)
        {
            var h = hoop; if (h == null) { if (courtBoss != null && !InCar && !gunOut && !Hud.Busy && Flat(me - Belgrade.ShootAt).magnitude < 3.2f && Mathf.Abs(SandFeet.Feet - Belgrade.ShootAt.y) < 2) { if (Save.First("fortcourt")) Hud.Say("Nobody says hello. Somebody throws you the ball, hard.", Hud.Gold, 4); JobButton("stopwatch", HoopGo, 1, Hud.Gold); } return; }
            if (InCar || dying || You.Mover != HoopHold) { HoopEnd(false); return; } if (Speed == 0) return; dt = Mathf.Min(dt, 0.1f); h.Time -= dt; Rig.Yaw = Mathf.LerpAngle(Rig.Yaw, Quaternion.LookRotation(Flat(Belgrade.HoopAt - me)).eulerAngles.y, dt * 6);
            if (h.Fly >= 0)
            {
                h.Fly += dt / 1.05f; float t = Mathf.Min(1, h.Fly); var p = Vector3.Lerp(h.From, h.To, t); p.y += Mathf.Sin(t * Mathf.PI) * h.Peak; if (h.Fly > 1) { float d = (h.Fly - 1) * 1.05f; p = h.To; if (h.In) p.y -= d * 1.5f + 4.9f * d * d; else { var away = Flat(h.From - h.To).normalized; p += (away * 1.8f + Vector3.Cross(Vector3.up, away) * ((h.Shot % 2) * 2 - 1)) * d; p.y += 1.6f * d - 4.9f * d * d; } p.y = Mathf.Max(p.y, Belgrade.ShootAt.y + 0.13f); }
                h.Ball.SetPositionAndRotation(p, Quaternion.Euler(h.Fly * -420, 0, 0)); if (h.Fly >= 1 && !h.Down) { h.Down = true; if (h.In) { h.Good++; Sfx("cloth1", 0.9f); Haptics.Hit(0.6f); Save[Need.Fun] += 2; if (h.Good == 3) Hud.Say("Somebody on the fence stopped talking.", Hud.Gold, 2); } else { Sfx("impactBell_heavy_000", 0.18f); CarSound.Any("thud"); } } if (h.Fly > 1.75f) { h.Fly = -1; h.Shot++; if (h.Shot >= 10) { HoopEnd(true); return; } HoopStand(); h.Wait = 0.25f; } return;
            }
            if (h.Time <= 0) { Hud.Say("Time!", Hud.Coral, 2); HoopEnd(true); return; } h.Wait -= dt; h.Pull += dt * 0.95f; if (h.Pull > 1.1f) h.Pull = 0; var hold = You.transform.position; hold.y = SandFeet.Feet + Mathf.Lerp(1.15f, 1.95f, h.Pull); h.Ball.position = hold + You.transform.forward * 0.42f + You.transform.right * 0.14f; bool full = Mathf.Abs(h.Pull - 0.82f) < 0.085f - h.Shot * 0.003f; JobButton("man-standing", HoopShoot, Mathf.Clamp01(h.Pull / 0.9f), full ? Hud.Mint : h.Pull > 0.9f ? Hud.Coral : Hud.Gold);
        }
        void HoopEnd(bool done)
        {
            var h = hoop; if (h == null) return; hoop = null; if (h.Ball != null) Destroy(h.Ball.gameObject); if (You.Mover == HoopHold) { You.Mover = null; You.ResetAll(); You.Look.Play("idle"); } if (!done) return; bool best = h.Good > Save.hoopBest, first = Save.hoopDay != Save.day; if (best) Save.hoopBest = h.Good; Save.hoopDay = Save.day; int pay = h.Good >= 7 ? first ? 180 : 60 : h.Good >= 5 ? 20 : 0; if (pay > 0) { Save.money += pay; Sfx("cash_rustle", 0.6f); } Save[Need.Fun] += 12; Save[Need.Energy] -= 6; GainXp(Skill.Fitness, 6 + h.Good * 2); if (h.Good >= 9) PlayClip(Resources.Load<AudioClip>("PocketPet/Holiday/cheer"), 0.4f); if (courtBoss != null) NpcLine(courtBoss, h.Good >= 9 ? "Who ARE you? Leave a number. Leave two numbers." : h.Good >= 7 ? "Take the hat. Not the hat. What's in the hat." : h.Good >= 5 ? "Your twenty back. We respect it." : "My grandmother says hello.", 5); Toast(h.Good + " of 10 from the line" + (best ? ", your best." : ".")); if (!Shooting) Save.Write();
        }

        // ---------- Wiring ----------

        static Shuttle MakeSava() => new Shuttle
        {
            W = Belgrade.B3(-339.1f, Belgrade.Low, 60), E = Belgrade.B3(-236.9f, Belgrade.Low, 60), HalfX = 5.6f, HalfZ = 1.5f, Deck = Belgrade.Low + 1.62f, Top = 8, First = "savaboat", Hello = "\"Ten minutes by bridge, three by me,\" says the man at the tiller. \"And the bridge doesn't sing.\"", ArriveW = "New Belgrade. The music's to the right. It's always to the right.", ArriveE = "The old side. Stairs up to the cathedral, straight ahead.", Holes = new[] { new Rect(-0.6f, -0.5f, 1.2f, 1) }, Draw = root => WoodBoat(root, "#2E5E8E", "#F2C230", "Čika Mile")
        };
        void WireBelgrade(Abroad.Land land)
        {
            Aurelia.DoorSpot At(Vector3 thing, Vector3 stand, float face) => new Aurelia.DoorSpot { Door = thing, Stand = stand, Face = face, Ok = true };
            var h = Belgrade.HorseAt; var a = SpotThing(land.Root, "kodkonja", "By the horse", At(h + new Vector3(0, 1, 1.4f), h, 0), new Vector3(1.4f, 1.6f, 1)); a.Add(new Act { Name = "Wait by the horse", Minutes = 15, Main = Need.Social, Gain = 26, Trains = Skill.Charisma, Xp = 8, Anim = "idle", Line = "Everybody in Belgrade meets by the horse. Everybody in Belgrade is late.", Done = "Nobody you know came. You left with four phone numbers and half a burek." });
            var v = Belgrade.VictorAt; var b = SpotThing(land.Root, "victorview", "Where two rivers meet", At(v + Vector3.up, v, 270), new Vector3(1.2f, 1.2f, 1.2f)); b.Add(new Act { Name = "Watch the rivers", Minutes = 15, Main = Need.Fun, Gain = 24, Trains = Skill.Creativity, Xp = 6, Anim = "idle", Line = "The brown one's the Sava. The other brown one's the Danube.", Done = "Forty armies wanted this view. You got it for nothing and sat on a wall." });
        }
        void BelgradeTick()
        {
            var land = Abroad.Here; if (land == null || land.Id != "belgrade" || !land.Built || land.Root == null) { if (tesla != null || bandRun != null || hoop != null || savaBoat != null || professor != null || courtBoss != null || bandSong != null || bandMen[0] != null || bandMen[3] != null) BelgradeGone(); return; }
            float dt = Time.deltaTime, m = Save.minute; var me = InCar ? MePos : You.transform.position; bool day = m >= 8 * 60 && m < 23 * 60; ShuttleTick(ref savaBoat, MakeSava, land, me, dt);
            void Stand(ref Avatar a, bool here, Vector3 at, float yaw, string model, int hair, int top, int bottom, string name) { float far = Flat(me - at).magnitude; if (a == null && here && far < 80) { a = Avatar.Spawn(land.Root, model, 1, hair, top, bottom, name); a.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); a.Play("idle", false, true); } else if (a != null && (!here || far > 130)) { Destroy(a.gameObject); a = null; } }
            Stand(ref professor, day || tesla != null, Belgrade.TubeAt + new Vector3(-2.6f, 0, 0.6f), 110, "OldClassy_Male", 6, 7, 1, "The professor"); Stand(ref courtBoss, day || hoop != null, Belgrade.ShootAt + new Vector3(-6.6f, 0, -4), 60, "Casual2_Male", 1, 3, 5, "Vlade"); TeslaTick(me, dt); HoopTick(me, dt); BandTick(me, dt, m, land); BaseTick(me, dt);
        }
        void BelgradeGone()
        {
            TeslaStop(false); HoopEnd(false); BandEnd(false); BaseEnd(); ShuttleGone(ref savaBoat); foreach (var a in new[] { professor, courtBoss }) if (a != null) Destroy(a.gameObject); professor = courtBoss = null; for (int i = 0; i < 4; i++) { if (bandMen[i] != null) Destroy(bandMen[i].gameObject); bandMen[i] = null; } if (bandSong != null) Destroy(bandSong.gameObject); bandSong = null;
        }

        // ---------- The tour's pictures ----------

        IEnumerator BelgradeShots(Func<string, Vector3, Vector3, float, float, IEnumerator> look, Action<string, bool> test, Func<string, float, IEnumerator> snap)
        {
            Vector3 W(float x, float y, float z) => Belgrade.B3(x, y, z); yield return look("fortress-and-rivers", W(140, 70, 420), W(-160, 20, 560), 66, 17.5f); yield return look("republic-square", W(20, 2, 6), W(40, 8, 60), 75, 10); yield return look("knez-evening", W(-62, 1.8f, 84), W(-62, 6, 200), 72, 19.5f); yield return look("skadarlija-night", W(266, 1.8f, 40), W(266, 4, 120), 74, 21.5f); yield return look("saint-sava-inside", W(38, 1.8f, -262), W(38, 14, -300), 84, 12); yield return look("clubs-night", W(-300, 8, 100), W(-350, 3, 150), 70, 23); yield return look("genex", W(-640, 12, -190), W(-760, 50, -104), 68, 17); yield return look("zemun", W(-600, 22, 600), W(-740, 24, 440), 62, 18.5f); yield return look("avala", W(660, 130, -650), W(740, 160, -552), 60, 9);
            IEnumerator Play(float seconds) { for (float t = 0; t < seconds; t += Time.deltaTime) yield return null; } IEnumerator Until(Func<bool> done, float limit) { for (float t = 0; t < limit && !done(); t += Time.deltaTime) yield return null; }
            Hud.Root.gameObject.SetActive(true); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Cam.fieldOfView = 60; SetSpeed(1); int money = Save.money, minute = (int)Save.minute; Save.money = Mathf.Max(Save.money, 5000); Save.minute = 14 * 60; IEnumerator Stand(Vector3 at, float yaw, Rooftops.Deck on = null) { if (on == null) SetLow(at, yaw); else { You.ResetAll(); at.y = on.Y; You.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); Rooftops.On = on; Rooftops.Aloft = true; upLast = at; Rig.Yaw = yaw; Rig.Snap(); } Abroad.Stream(You.transform.position, true); yield return Play(0.6f); }
            // The coil.
            Save.teslaBest = 0; yield return Stand(Belgrade.TubeAt, 180); test("room by the coil", Town.Walkable(You.transform.position)); yield return Until(() => professor != null, 6); TeslaGo(); test("the tube's in your hand", tesla != null); bool shot = false; for (float t = 0; t < 50 && tesla != null; t += Time.deltaTime) { var r = tesla; if (r.Flash <= 0 && r.Charge > 0.86f) { TeslaTap(); if (!shot) { shot = true; yield return Play(0.15f); yield return snap("2650-lightning", 0.02f); } } yield return null; } test($"{Save.teslaBest} of 5 lit", tesla == null && Save.teslaBest >= 4);
            // The band, down the whole street.
            Save.minute = 20 * 60; Save.bandDay = -1; yield return Stand(Belgrade.SkadarStart + new Vector3(0, 0, 3), 0); yield return Until(() => bandMen[3] != null, 6); test("four musicians", bandMen[0] != null && bandMen[3] != null); yield return snap("2651-the-band", 0.05f); BandGo(); test("they're yours", bandRun != null); bool seen = false; float stuck = 0; for (float t = 0; t < 150 && bandRun != null; t += Time.deltaTime) { var was = You.transform.position; Hud.Stick.ShotPush = Vector2.up; Rig.Yaw = 0; if (bandRun.Mood < 0.5f) BandTip(); if (!seen && You.transform.position.z > Belgrade.SkadarStart.z + 70) { seen = true; Hud.Stick.ShotPush = null; yield return Play(1); yield return Stand(You.transform.position, 180); yield return snap("2652-following-you", 0.05f); } yield return null; stuck = (You.transform.position - was).sqrMagnitude < 1e-6f ? stuck + Time.deltaTime : 0; if (stuck > 2) { stuck = 0; var on = You.transform.position + new Vector3(Belgrade.SkadarStart.x - You.transform.position.x, 0, 4); if (Town.Walkable(on)) SetLow(on, 0); else SetLow(on + Vector3.right * 2.5f, 0); } } Hud.Stick.ShotPush = null; test("all the way down Skadarlija", bandRun == null && Save.bandDay == Save.day);
            // The court.
            Save.minute = 11 * 60; Save.hoopBest = 0; Save.hoopDay = -1; yield return Stand(Belgrade.ShootAt, 0); test($"on the court ({SandFeet.Feet:0.0})", Mathf.Abs(SandFeet.Feet - Belgrade.ShootAt.y) < 0.6f && Town.Walkable(You.transform.position)); yield return Until(() => courtBoss != null, 6); int bare = 0; for (int i = 0; i < 10; i++) if (!Town.Walkable(new Vector3(HoopSpot(i).x, 0, HoopSpot(i).z))) bare++; test("every spot on the line is free", bare == 0); HoopGo(); test("you've got the ball", hoop != null); shot = false; for (float t = 0; t < 400 && hoop != null; t += Time.deltaTime) { var r = hoop; if (r.Fly < 0 && r.Wait <= 0 && r.Pull > 0.4f) { r.Pull = 0.82f; HoopShoot(); } if (!shot && r.Shot == 4 && r.Fly > 0.5f) { shot = true; yield return snap("2653-for-three", 0.02f); } yield return null; } test($"{Save.hoopBest} of 10", hoop == null && Save.hoopBest >= 8);
            // Across the Sava.
            yield return Stand(W(-226, 0, 60), 270); yield return Until(() => savaBoat != null, 10); test("the boat's there", savaBoat != null && Town.Walkable(You.transform.position)); if (savaBoat != null) { savaBoat.S = 1; savaBoat.V = 0; savaBoat.Wait = 12; yield return null; if (savaBoat != null) ShuttleStep(savaBoat, You.transform.position, new Vector3(savaBoat.E.x + savaBoat.HalfX - 0.9f, savaBoat.Deck, savaBoat.E.z), false); yield return Until(() => savaBoat != null && savaBoat.Riding, 12); test("aboard", savaBoat != null && savaBoat.Riding); ShuttleSkip(savaBoat, 0.6f, 5, true); yield return Play(0.6f); yield return snap("2654-on-the-sava", 0.05f); yield return Until(() => savaBoat == null || savaBoat.S <= 0, 40); if (savaBoat != null) ShuttleStep(savaBoat, You.transform.position, new Vector3(savaBoat.W.x - savaBoat.HalfX - 1.6f, 0.05f, savaBoat.W.z), true); yield return Until(() => savaBoat == null || !savaBoat.Riding, 12); yield return Play(0.4f); test("ashore in New Belgrade", Town.Walkable(You.transform.position)); }
            // Off the towers.
            Save.leapBest = 0; Save.leapDay = -1; foreach (var (deck, p, way, name) in new[] { (Belgrade.KulaTop, W(-171.8f, 0, -340), Vector3.left, "2655-off-the-glass-tower"), (Belgrade.GenexTop, W(-783, 0, -93.4f), Vector3.forward, "2656-off-genex"), (Belgrade.AvalaTop, W(Belgrade.AX, 0, Belgrade.AZ - 0.6f), Vector3.back, "2657-off-avala") }) { test(name + " has a deck", deck != null); if (deck == null) continue; var edge = p; for (int i = 0; i < 24 && !deck.Open(edge); i++) edge = p + Quaternion.Euler(0, i * 45, 0) * Vector3.forward * (0.7f + i / 8 * 0.7f); yield return Stand(edge, Quaternion.LookRotation(way).eulerAngles.y, deck); test("there's room at the edge", deck.Open(You.transform.position)); BaseGo(way); test("you jumped", baseRun != null); yield return Play(1.6f); yield return snap(name, 0.05f); if (baseRun != null) BaseOpen(); yield return Until(() => baseRun == null, 400); test("you came down somewhere you can stand" + (baseRun != null ? " (still in the air)" : $" ({You.transform.position}, feet {Abroad.Feet:0.0})"), baseRun == null && (Rooftops.On != null || Town.Walkable(You.transform.position))); }
            // A night on the river.
            Save.minute = 23.5f * 60; yield return Stand(Belgrade.SplavMid(0) + new Vector3(0, 0, -8), 0); yield return Play(2.5f); yield return snap("2658-the-club", 0.05f); yield return Stand(Belgrade.KafanaMid + new Vector3(0, 0, -9), 0); yield return Play(2); yield return snap("2659-three-brothers", 0.05f);
            Save.money = money; Save.minute = minute;
        }
    }
}

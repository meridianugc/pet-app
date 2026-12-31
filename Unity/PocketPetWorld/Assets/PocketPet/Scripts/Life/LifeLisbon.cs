using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Lisbon's moving parts: tram 28, which you drive up through Alfama yourself, the wave at Nazaré, and a coin at the bottom of the
    /// upside-down tower. The places are in the CityLisbon files.
    public partial class Life
    {
        Avatar tramBoss, towMan; Run28 tram; WaveRun wave; Swell swell; Transform tramIdle;
        const float TramHome = 6; static Vector3 TramFoot => Lisbon.S3(271, 0.05f, -190.2f); static Vector3 TramBossAt => Lisbon.S3(268.4f, 0.05f, -189.8f); static Vector3 TowAt => Lisbon.SurfFoot + new Vector3(0.6f, 0, 2.6f);

        void WireLisbon(Abroad.Land land)
        {
            var t = SpotThing(land.Root, "tram28", "Tram 28", new Aurelia.DoorSpot { Door = Lisbon.S3(271, 0, -193), Stand = TramFoot, Face = 180, Ok = true }, new Vector3(6, 2.6f, 1.6f));
            t.Add(new Act { Name = "Drive the 28 up to the castle", Minutes = 1, Trains = Skill.Driving, Xp = 6, Anim = "idle", Blocked = s => tram != null ? "You're driving it" : s.minute >= 60 && s.minute < 5.5f * 60 ? "The 28 sleeps till half past five" : null, OnDone = l => l.Go28() });
            var w = SpotThing(land.Root, "bigwave", "The tow crew", new Aurelia.DoorSpot { Door = Lisbon.SurfFoot + new Vector3(4, 0, 0), Stand = Lisbon.SurfFoot, Face = 90, Ok = true }, new Vector3(2, 2, 6));
            w.Add(new Act { Name = "Get towed into a big one", Minutes = 1, Trains = Skill.Fitness, Xp = 8, Anim = "idle", Blocked = s => wave != null ? "Hold on" : s.minute < 6 * 60 || s.minute >= 21 * 60 ? "Nobody goes in when you can't see it coming" : null, OnDone = l => l.WaveGo() });
            var c = SpotThing(land.Root, "wellcoin", "The star on the floor", new Aurelia.DoorSpot { Door = Lisbon.WellFloor, Stand = Lisbon.WellFloor + new Vector3(0, 0, -1.2f), Face = 0, Ok = true }, new Vector3(1.6f, 0.4f, 1.6f));
            c.Add(new Act { Name = "Leave a coin and ask for something", Minutes = 3, Main = Need.Fun, Gain = 10, Also = new[] { (Need.Energy, 6f) }, Trains = Skill.Creativity, Xp = 8, Anim = "pickup", Blocked = s => s.wellDay == s.day ? "One a day. It's listening, not rich" : null, OnDone = l => l.WellCoin() });
        }

        void LisbonTick()
        {
            var land = Abroad.Here; if (land == null || land.Id != "lisbon" || !land.Built || land.Root == null) { if (tramBoss != null || towMan != null || tram != null || wave != null || swell != null || tramIdle != null) LisbonGone(); return; }
            float dt = Time.deltaTime; var me = InCar ? MePos : You.transform.position; float m = Save.minute; Tick28(dt); WaveTick(land, me, dt);
            void Stand(ref Avatar a, bool here, Vector3 at, float yaw, string model, int skin, int hair, int top, int bottom, string name) { float far = Flat(me - at).magnitude; if (a == null && here && far < 80) { a = Avatar.Spawn(land.Root, model, skin, hair, top, bottom, name); a.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); a.Play("idle", false, true); } else if (a != null && (!here || far > 100)) { Destroy(a.gameObject); a = null; } }
            Stand(ref tramBoss, m >= 5.5f * 60 || m < 60 || tram != null, TramBossAt, 120, "OldClassy_Male", 1, 3, 5, 2, "Amadeu"); Stand(ref towMan, m >= 6 * 60 && m < 21 * 60 || wave != null, TowAt, 200, "Casual3_Male", 2, 1, 3, 1, "Zé");
            // The next 28, waiting at the stop with its bell polished.
            float home = Flat(me - Lisbon.TramAt(TramHome, out _)).magnitude; if (tramIdle == null && tram == null && home < 260) { tramIdle = Draw28(land.Root); Set28(tramIdle, TramHome); } else if (tramIdle != null && (tram != null || home > 320)) { Destroy(tramIdle.gameObject); tramIdle = null; }
        }
        void LisbonGone() { End28(false); WaveEnd(false); if (swell != null) { if (swell.Root != null) Destroy(swell.Root); if (swell.Mesh != null) Destroy(swell.Mesh); swell = null; } if (tramIdle != null) Destroy(tramIdle.gameObject); tramIdle = null; foreach (var a in new[] { tramBoss, towMan }) if (a != null) Destroy(a.gameObject); tramBoss = towMan = null; }

        void WellCoin()
        {
            Save.wellDay = Save.day; Sfx("impactBell_heavy_000", 0.35f); int luck = (Save.day * 7919 + 13) % 5; string say = luck == 0 ? "Something up there laughed. Kindly, you think." : luck == 1 ? "The coin rang nine times. There are nine landings." : luck == 2 ? "You look up. The sky's the size of a plate." : luck == 3 ? "There were forty coins. Now there are forty. You counted twice." : "You asked. It didn't say no.";
            if (luck == 3) { Save.money += 40; Sfx("cash_rustle", 0.3f); say += " And there's $40 in your pocket."; } Hud.Say(say, Hud.Gold, 5); if (!Shooting) Save.Write();
        }

        // ---------- Tram 28 ----------

        class Run28 { public Transform Car, Tuk, Tag; public AudioSource Roll; public float S = TramHome, V, Push, T, Doors, Comfort = 1, Sum, Pole, Still, Yaw, Side, TukS, TukOff, Shake; public int Stop, Rings, Offs; public bool Open, Hit; public Vector3 Best; }
        const float TramTop = 12.5f;

        /// A yellow car from the thirties: open windows, wooden benches, a brass handle for go and another for please stop.
        static Transform Draw28(Transform root)
        {
            var go = new GameObject("Tram 28"); go.transform.SetParent(root, false); var k = new Kit(); Material M(string hex, float shine) => Shapes.Mat(Shapes.Hex(hex), shine); var yellow = M("#F2C230", 0.55f); var cream = M("#F4EEDC", 0.4f); var dark = M("#23282C", 0.3f); var iron = M("#3A3E42", 0.5f); var brass = M("#C9A24A", 0.8f); var oak = PocketPet.Look.Wood("#9A6238"); var red = M("#B8322A", 0.4f); void B(Material m, float x, float y, float z, float w, float h, float d) => k.Box(m, new Vector3(x, y, z), new Vector3(w, h, d), 0, 1, true, true);
            B(oak, 0, 0.6f, 0, 2.2f, 0.1f, 8); B(dark, 0, 0.36f, 0, 1.6f, 0.34f, 3.8f); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) k.Tube(iron, new Vector3(a * 0.62f, 0.34f, b * 1.25f), new Vector3(a * 0.8f, 0.34f, b * 1.25f), 0.34f, 14);
            foreach (int e in new[] { -1, 1 })
            {
                B(yellow, e * 1.1f, 0.98f, 0, 0.07f, 0.76f, 5.1f); B(cream, e * 1.14f, 1.3f, 0, 0.03f, 0.07f, 5.1f); B(cream, e * 1.1f, 2.68f, 0, 0.08f, 0.3f, 8); for (int i = 0; i <= 6; i++) B(yellow, e * 1.1f, 1.95f, -2.55f + i * 0.85f, 0.07f, 1.2f, 0.09f); B(yellow, e * 1.1f, 1.62f, e < 0 ? 3.95f : -3.95f, 0.07f, 1.9f, 0.1f); B(yellow, e * 1.1f, 1.62f, e < 0 ? -3.95f : 3.95f, 0.07f, 1.9f, 0.1f);
                // The two ends: a flat brow, three windows, a lamp.
                B(yellow, 0, 1, e * 4.02f, 1.7f, 0.82f, 0.07f); B(cream, 0, 1.42f, e * 4.05f, 1.72f, 0.06f, 0.05f); foreach (int s in new[] { -1, 1 }) { k.Box(yellow, new Vector3(s * 0.98f, 1, e * 3.98f), new Vector3(0.34f, 0.82f, 0.07f), s * e * 26, 1, true, true); B(yellow, s * 0.44f, 2, e * 4.02f, 0.06f, 1.16f, 0.06f); B(yellow, s * 1.06f, 2, e * 3.96f, 0.08f, 1.16f, 0.08f); } B(cream, 0, 2.68f, e * 4.02f, 2.2f, 0.3f, 0.07f); k.Tube(brass, new Vector3(0, 1.08f, e * 4.05f), new Vector3(0, 1.08f, e * 4.16f), 0.17f, 14); k.Tube(Shapes.Glow(Shapes.Hex("#FFF2C8")), new Vector3(0, 1.08f, e * 4.15f), new Vector3(0, 1.08f, e * 4.18f), 0.14f, 14); B(red, 0, 0.42f, e * 4.1f, 1.9f, 0.16f, 0.12f); B(dark, 0, 2.98f, e * 3.86f, 0.9f, 0.34f, 0.08f);
                // Long benches down both sides, and straps.
                B(oak, e * 0.82f, 1.02f, 0, 0.46f, 0.06f, 5); B(oak, e * 1.03f, 1.26f, 0, 0.05f, 0.4f, 5); B(oak, e * 0.64f, 0.82f, 0, 0.04f, 0.36f, 5); k.Tube(brass, new Vector3(e * 0.5f, 2.62f, -2.6f), new Vector3(e * 0.5f, 2.62f, 2.6f), 0.02f, 5); for (int i = 0; i < 6; i++) { k.Tube(dark, new Vector3(e * 0.5f, 2.62f, -2.2f + i * 0.88f), new Vector3(e * 0.5f, 2.4f, -2.2f + i * 0.88f), 0.012f, 4); k.Tube(brass, new Vector3(e * 0.5f - 0.05f, 2.38f, -2.2f + i * 0.88f), new Vector3(e * 0.5f + 0.05f, 2.38f, -2.2f + i * 0.88f), 0.02f, 5); }
            }
            B(cream, 0, 2.87f, 0, 2.34f, 0.1f, 8.3f); B(cream, 0, 3.03f, 0, 1.3f, 0.24f, 5.6f); for (int i = 0; i < 5; i++) k.Dome(Shapes.Glow(Shapes.Hex("#FFE9B0")), new Vector3(0, 2.68f, -2.2f + i * 1.1f), 0.07f, 0.1f, 7, 3);
            // Where you stand: the controller, the brake, the bell cord.
            k.Cyl(iron, new Vector3(-0.42f, 0.65f, 3.66f), 0.17f, 0.82f, 12); k.Cyl(brass, new Vector3(-0.42f, 1.47f, 3.66f), 0.19f, 0.05f, 14); k.Tube(brass, new Vector3(-0.42f, 1.55f, 3.66f), new Vector3(-0.18f, 1.55f, 3.5f), 0.022f, 6); k.Cyl(oak, new Vector3(-0.18f, 1.5f, 3.5f), 0.03f, 0.12f, 7); k.Cyl(iron, new Vector3(0.46f, 0.65f, 3.66f), 0.04f, 0.9f, 8); for (int i = 0; i < 14; i++) { float a = i * Mathf.PI / 7, b = a + Mathf.PI / 7; Vector3 R(float q) => new Vector3(0.46f + Mathf.Cos(q) * 0.24f, 1.55f, 3.66f + Mathf.Sin(q) * 0.24f); k.Tube(brass, R(a), R(b), 0.02f, 5, false); if (i % 4 == 0) k.Tube(brass, R(a), new Vector3(0.46f, 1.55f, 3.66f), 0.014f, 4); }
            // The pole up to the wire, which stays there most of the time.
            k.Cyl(iron, new Vector3(0, 3.14f, -0.4f), 0.2f, 0.16f, 10); k.Tube(iron, new Vector3(0, 3.24f, -0.4f), new Vector3(0, 5.5f, -4), 0.03f, 6); k.Tube(brass, new Vector3(-0.06f, 5.52f, -4), new Vector3(0.06f, 5.52f, -4), 0.09f, 8);
            k.Build(go.transform, "Tram", true, true); string[] who = { "OldClassy_Female", "Casual2_Male", "Casual3_Female", "Suit_Male" }; for (int i = 0; i < 4; i++) { int e = i % 2 == 0 ? 1 : -1; var a = Avatar.Spawn(go.transform, who[i], i % 3, i, i + 2, i + 1, "Passenger"); a.transform.localPosition = new Vector3(e * 0.74f, 0.66f + Sim.SitLift, -1.9f + i * 0.95f); a.transform.localRotation = Quaternion.Euler(0, -e * 90, 0); a.Freeze("sitdown"); } return go.transform;
        }
        static void Set28(Transform t, float s) { var front = Lisbon.TramAt(s + 2, out _); var back = Lisbon.TramAt(Mathf.Max(0, s - 2), out _); var d = front - back; if (d.sqrMagnitude < 0.01f) return; t.SetPositionAndRotation((front + back) / 2 + Vector3.up * 0.05f, Quaternion.LookRotation(d)); }

        void Go28()
        {
            var land = Abroad.Here; if (tram != null || land == null) return; if (Speed == 0) SetSpeed(1); var car = tramIdle != null ? tramIdle : Draw28(land.Root); tramIdle = null; tram = new Run28 { Car = car }; Set28(car, TramHome); tram.Yaw = car.eulerAngles.y; var a = car.gameObject.AddComponent<AudioSource>(); a.clip = Resources.Load<AudioClip>("PocketPet/AirAudio/train_roll"); a.loop = true; a.spatialBlend = 0; a.volume = 0; a.Play(); tram.Roll = a;
            // Somebody has left a tuk-tuk on the rails. Somebody always has.
            tram.TukS = Lisbon.TramStopS[0] + 62; var tk = new GameObject("Badly parked"); tk.transform.SetParent(land.Root, false); var k = new Kit(); Lisbon.DrawTuk(k, Vector3.zero, 0, "#2E9AA0"); k.Build(tk.transform, "Tuk-tuk", true, true); var at = Lisbon.TramAt(tram.TukS, out float yaw); tk.transform.SetPositionAndRotation(at + Quaternion.Euler(0, yaw, 0) * new Vector3(0.7f, 0, 0), Quaternion.Euler(0, yaw + 8, 0)); tram.Tuk = tk.transform;
            You.ResetAll(); gunOut = false; You.Mover = Hold28; Rig.Yaw = tram.Yaw; Seat28(); Rig.Snap(); Sfx("impactBell_heavy_000", 0.4f); Mark28(); string line = Save.tram28Best >= 80 ? "You again! Good. My knees say thank you." : "Forward to go, back to brake. Slow in the bends or the pole jumps off the wire. Four stops. And there will be a car on the rails. There is always a car on the rails."; if (tramBoss != null) NpcLine(tramBoss, line, 7); else Hud.Say(line, Hud.Gold, 7);
        }
        void Mark28() { var p = tram; if (p == null) return; if (p.Stop < 4) { var at = Lisbon.TramAt(Lisbon.TramStopS[p.Stop], out _); SetWaypoint(at, new[] { "Sé", "Alfama", "Portas do Sol", "Castelo" }[p.Stop], null); } else if (waypoint != null) ClearWaypoint(false, true); }
        void Seat28()
        {
            var p = tram; Set28(p.Car, p.S); var rot = p.Car.rotation; if (p.Shake > 0) p.Car.rotation = rot * Quaternion.Euler(0, 0, Mathf.Sin(Time.time * 31) * p.Shake * 2.4f); float yaw = p.Car.eulerAngles.y; Rig.Yaw += Mathf.DeltaAngle(p.Yaw, yaw); p.Yaw = yaw; var at = p.Car.position + rot * new Vector3(0, 0.62f, 3.05f); You.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); upLast = at; You.InAir = true; Rooftops.Aloft = true; Rooftops.On = null;
        }
        bool Hold28(Vector3 push, bool run, float dt) { var p = tram; if (p == null) return false; p.Push = Mathf.Clamp(Vector3.Dot(push, p.Car.forward), -1, 1); return true; }
        /// How hard the rails turn here, in degrees a meter.
        static float Bend28(float s) { Lisbon.TramAt(s - 5, out float a); Lisbon.TramAt(s + 5, out float b); return Mathf.Abs(Mathf.DeltaAngle(a, b)) / 10; }

        void Tick28(float dt)
        {
            var p = tram; if (p == null) return; if (InCar || You.Mover != Hold28 || p.Car == null) { End28(false); return; } Seat28(); if (Speed == 0) return; dt = Mathf.Min(dt, 0.1f); p.T += dt; p.Shake = Mathf.MoveTowards(p.Shake, 0, dt * 0.8f); if (p.Hit || p.Rings >= 3) TukOff(p, dt);
            float end = Lisbon.TramStopS[3]; var fw = p.Car.forward;
            // The pole's off: nothing goes until you've climbed out and put it back.
            if (p.Pole > 0) { p.V = Mathf.MoveTowards(p.V, 0, dt * 4); p.S = Mathf.Min(end, p.S + p.V * dt); Sound28(p); if (p.V <= 0.02f) JobButton("ladder", () => { p.Pole--; Sfx("impactGeneric_light_002", 0.7f); Haptics.Hit(0.3f); if (p.Pole <= 0) { p.Pole = 0; Sfx("lock_open", 0.5f); Hud.Say("Back on the wire. Everybody claps, a bit.", Hud.Mint, 2.5f); } }, 1 - p.Pole / 4f, Hud.Coral); return; }
            if (p.Doors > 0) { p.V = 0; p.Doors -= dt; JobButton("man-standing", null, 1 - p.Doors / 2.4f, Hud.Gold); if (p.Doors <= 0) { p.Doors = 0; Sfx("impactBell_heavy_000", 0.3f); if (p.Stop >= 4) { Done28(); return; } Mark28(); } Sound28(p); return; }
            float go = Mathf.Max(0, p.Push), brake = Mathf.Max(0, -p.Push), a = go * 1.7f * Mathf.Clamp01(1.15f - p.V / TramTop) - 9.8f * 0.55f * fw.y - 0.12f - p.V * 0.02f; float v = Mathf.Max(0, p.V + a * dt); if (p.V <= 0.02f && go < 0.05f) v = 0; v = Mathf.MoveTowards(v, 0, brake * 3.6f * dt); if (brake > 0.95f && p.V > 9) { p.Comfort -= dt * 0.05f; p.Shake = Mathf.Max(p.Shake, 0.25f); } p.V = v;
            if (p.Tuk != null && !p.Hit && p.Rings < 3) { float gap = p.TukS - 5.6f - p.S; if (gap < 0) { p.Hit = true; p.V = 0; p.S = p.TukS - 5.6f; p.Comfort -= 0.3f; p.Shake = 1; CarSound.Any("thud"); Haptics.Hit(1); Hud.Say("\"He was only gone two minutes!\"", Hud.Coral, 3); } }
            p.S = Mathf.Min(end + 1.5f, p.S + p.V * dt); if (p.S >= end + 1.5f) p.V = 0; float bend = Bend28(p.S), side = p.V * p.V * bend * Mathf.Deg2Rad; p.Side = Mathf.Lerp(p.Side, side, 1 - Mathf.Exp(-dt * 5)); if (p.Side > 2.3f) { p.Comfort -= (p.Side - 2.3f) * 0.07f * dt; p.Shake = Mathf.Max(p.Shake, Mathf.Clamp01((p.Side - 2.3f) / 3)); }
            if (p.Side > 4.6f) { p.Side = 0; p.Pole = 4; p.Offs++; p.Comfort -= 0.12f; p.Shake = 1; Sfx("ui_error_004", 0.5f); CarSound.Any("thud"); Haptics.Hit(0.8f); Hud.Say("The pole's off the wire! Too fast for that bend.", Hud.Coral, 3); }
            p.Comfort = Mathf.Clamp01(p.Comfort); Sound28(p); if (p.Comfort <= 0) { End28(true); Toast("They all got off and walked. The lady with the fish led them.", true); return; }
            float off = p.Stop < 4 ? Lisbon.TramStopS[p.Stop] - p.S : 99; bool tuk = p.Tuk != null && !p.Hit && p.Rings < 3 && p.TukS - p.S < 26 && p.TukS > p.S; p.Still = p.V < 0.05f ? p.Still + dt : 0;
            if (p.V < 0.12f && Mathf.Abs(off) < 3 && p.Still > 0.15f) { p.Doors = 2.4f; float near = 1 - Mathf.Abs(off) / 3; p.Sum += near; p.Stop++; Sfx("cloth1", 0.5f); Hud.Say(near > 0.85f ? "Right at the pole. Perfect." : near > 0.5f ? "Close enough. They walk." : "They run for it, shouting.", near > 0.5f ? Hud.Mint : Hud.Gold, 2); return; }
            if (p.Stop < 3 && off < -4) { p.Stop++; p.Comfort -= 0.15f; Sfx("ui_error_004", 0.4f); Hud.Say("That was a stop. There were people at it.", Hud.Coral, 2.5f); Mark28(); }
            if (tuk) JobButton("bell", () => { p.Rings++; Sfx("impactBell_heavy_000", 0.7f); Haptics.Hit(0.3f); if (p.Rings == 1) Hud.Say("\"Um momento!\"", Hud.Gold, 1.6f); else if (p.Rings == 3) Hud.Say("\"I'm going! I'm going!\"", Hud.Mint, 2); }, p.Rings / 3f, Hud.Coral);
            else if (p.Still > 5) JobButton("man-standing", () => { End28(true); Toast("You left it there. Amadeu's coming up the hill on foot, and he isn't singing."); }, 1, Hud.Gold);
            else JobButton("locomotive", null, p.Comfort, Mathf.Abs(off) < 26 ? Hud.Gold : p.Side > 2.3f ? Hud.Coral : Hud.Mint);
        }
        void TukOff(Run28 p, float dt) { if (p.Tuk == null) return; p.TukOff += dt; p.Tuk.position += (p.Tuk.forward * 5 + p.Tuk.right * 2.2f * Mathf.Clamp01(2 - p.TukOff)) * dt * Mathf.Clamp01(p.TukOff); if (p.TukOff > 5) { Destroy(p.Tuk.gameObject); p.Tuk = null; } }
        void Sound28(Run28 p) { if (p.Roll == null) return; float f = p.V / TramTop; p.Roll.volume = Mathf.Clamp01(f * 0.9f); p.Roll.pitch = 0.65f + f * 0.5f; }
        void Done28()
        {
            var p = tram; float clean = p.Sum / 4, quick = Mathf.InverseLerp(210, 110, p.T); int mark = Mathf.RoundToInt(100 * (0.45f * clean + 0.4f * p.Comfort + 0.15f * quick)); bool best = mark > Save.tram28Best, first = Save.tram28Day != Save.day; Save.tram28Best = Mathf.Max(Save.tram28Best, mark); Save.tram28Day = Save.day; int pay = first ? 6 * mark : best ? 200 : 0; if (pay > 0) { Save.money += pay; Sfx("cash_rustle", 0.4f); } Save[Need.Fun] += 14; Save[Need.Social] += 6; GainXp(Skill.Driving, 14 + mark / 5); Sfx("jingle_skill", 0.6f);
            End28(true); Toast("Castelo, end of the line. " + mark + " out of 100. " + (mark >= 85 ? "Nobody spilled a drop, and one of them was carrying soup." : mark >= 60 ? "Amadeu would have done it slower. Amadeu does everything slower." : "They all said thank you, but they said it holding on to something.") + (pay > 0 ? " Tips and wages: $" + pay + "." : "")); if (!Shooting) Save.Write();
        }
        void End28(bool step)
        {
            var p = tram; tram = null; if (p == null) return; var off = p.Car != null ? p.Car.position + p.Car.right * 2.6f : TramFoot; if (p.Car != null) { for (float r = 2.6f; r < 7; r += 0.6f) { var q = p.Car.position + p.Car.right * r; if (Town.Walkable(q)) { off = q; break; } q = p.Car.position - p.Car.right * r; if (Town.Walkable(q)) { off = q; break; } } Destroy(p.Car.gameObject); } if (p.Tuk != null) Destroy(p.Tuk.gameObject); if (waypoint != null) ClearWaypoint(false, true);
            if (You.Mover == Hold28) { You.Mover = null; You.InAir = false; Rooftops.Aloft = false; You.ResetAll(); You.Look.Play("idle"); if (!InCar && Abroad.Here != null && Abroad.Here.Id == "lisbon") { off.y = Abroad.H(off.x, off.z); You.transform.position = upLast = off; } }
        }

        // ---------- The wave ----------

        /// One wave, made fresh every frame while anyone's near enough to see it: a wall that stands up out of deep water, breaks from the cliff side, and dies on the sand.
        class Swell { public GameObject Root; public Mesh Mesh; public MeshRenderer Look; public AudioSource Roar; public float T; public Vector3[] V; public Vector2[] U; public List<int> Blue = new List<int>(), White = new List<int>(); public ParticleSystem Mist; }
        const int SwU = 22, SwZ = 56; const float SwZ0 = 196, SwZ1 = 468, SwSea = -4, SwLife = 34;
        static float SwX(float t) => Mathf.Lerp(-986, -756, Mathf.Clamp01(t / SwLife)); static float SwHigh(float t) => 21 * Mathf.SmoothStep(0, 1, t / 7) * (1 - 0.86f * Mathf.SmoothStep(0, 1, (t - 25) / 9)); static float SwFoam(float t) => 462 - 8.2f * Mathf.Max(0, t - 4.4f);
        static float SwAlong(float z) => Mathf.SmoothStep(0, 1, (z - SwZ0) / 60) * Mathf.SmoothStep(0, 1, (SwZ1 - z) / 22) * (0.9f + 0.1f * Mathf.Sin(z * 0.05f)); static float SwFront(float h) => 4 + h * 1.05f;
        /// Where the face is: q from 0 at the bottom to 1 under the lip.
        static Vector3 SwFace(float t, float z, float q) { float h = SwHigh(t) * SwAlong(z), w = SwFront(h), u = 1 - Mathf.Pow(Mathf.Clamp01(q), 0.5f); return Lisbon.S3(SwX(t) + u * w, SwSea + 0.1f + h * Mathf.Clamp01(q), z); }

        void SwellMake(Abroad.Land land)
        {
            var go = new GameObject("The big one"); go.transform.SetParent(land.Root, false); go.transform.position = Lisbon.S3(0, 0, 0); swell = new Swell { Root = go, Mesh = new Mesh { name = "Wave" }, V = new Vector3[(SwU + 1) * (SwZ + 1)], U = new Vector2[(SwU + 1) * (SwZ + 1)] }; swell.Mesh.MarkDynamic(); go.AddComponent<MeshFilter>().sharedMesh = swell.Mesh; var r = swell.Look = go.AddComponent<MeshRenderer>(); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.sharedMaterials = new[] { EuroTex.Water("#2C7A86"), Shapes.Mat(Shapes.Hex("#F4FAFA"), 0.15f) };
            var a = go.AddComponent<AudioSource>(); a.clip = Resources.Load<AudioClip>("PocketPet/Places/waves"); a.loop = true; a.spatialBlend = 0; a.volume = 0; a.Play(); swell.Roar = a; swell.T = UnityEngine.Random.Range(0, 20f);
        }
        void SwellDraw(Swell w)
        {
            float t = w.T, x = SwX(t), hi = SwHigh(t), foam = SwFoam(t); w.Blue.Clear(); w.White.Clear(); int n = SwU + 1; for (int j = 0; j <= SwZ; j++)
            {
                float z = Mathf.Lerp(SwZ0, SwZ1, j / (float)SwZ), h = hi * SwAlong(z), broke = Mathf.Clamp01((z - foam) / 26); float now = Mathf.Lerp(h, h * 0.42f, broke), front = SwFront(h) * Mathf.Lerp(1, 1.5f, broke); bool white = z > foam - 3; for (int i = 0; i <= SwU; i++)
                {
                    float px, py; if (i <= 9) { float b = i / 9f; px = -58 * (1 - b); py = now * Mathf.SmoothStep(0, 1, b); } else { float u = (i - 9) / (float)(SwU - 9); px = u * front; py = now * Mathf.Pow(1 - u, 2); if (white) py += Mathf.Max(0, Mathf.Sin(z * 1.9f + t * 9 + i * 1.3f)) * (0.5f + 0.09f * now) * (1 - u); else if (i == 10) px += 0.05f * now; }
                    w.V[j * n + i] = new Vector3(x + px, SwSea - 0.35f + py + (i == 0 || i == SwU ? -0.6f : 0.35f), z); w.U[j * n + i] = new Vector2((x + px) * 0.05f + t * 0.05f, z * 0.05f);
                }
                if (j == SwZ) break; for (int i = 0; i < SwU; i++) { int a = j * n + i, b = a + n; bool lip = i is 8 or 9 && h > 9; var list = white && i > 6 || lip && (z * 0.37f + t) % 3 < 1.7f ? w.White : w.Blue; list.Add(a); list.Add(b); list.Add(a + 1); list.Add(a + 1); list.Add(b); list.Add(b + 1); }
            }
            w.Mesh.Clear(); w.Mesh.SetVertices(w.V); w.Mesh.SetUVs(0, w.U); w.Mesh.subMeshCount = 2; w.Mesh.SetTriangles(w.Blue, 0, false); w.Mesh.SetTriangles(w.White, 1, false); w.Mesh.RecalculateNormals(); w.Mesh.bounds = new Bounds(new Vector3(-870, 4, 330), new Vector3(300, 60, 300));
        }

        class WaveRun { public Transform Board; public float Z = 436, Vz = 9, Q = 0.62f, Dq, T = -3.4f, Points, Best, Spray, Lean; public Vector3 Push; public bool Said; }
        void WaveGo()
        {
            var land = Abroad.Here; if (wave != null || land == null) return; if (Speed == 0) SetSpeed(1); if (swell == null) SwellMake(land); wave = new WaveRun(); swell.T = 5.6f; var go = new GameObject("My board"); go.transform.SetParent(land.Root, false); var k = new Kit(); var m = Shapes.Mat(Shapes.Hex("#F2C230"), 0.7f); var red = Shapes.Mat(Shapes.Hex("#C8322E"), 0.6f); for (int i = 0; i < 9; i++) { float a = i / 9f, b = (i + 1) / 9f; float W(float q) => 0.27f * Mathf.Sqrt(Mathf.Max(0.02f, Mathf.Sin(Mathf.PI * Mathf.Clamp(q * 0.96f + 0.02f, 0, 1)))); float R(float q) => q > 0.8f ? (q - 0.8f) * 1.4f : 0; float za = -1.35f + a * 2.7f, zb = -1.35f + b * 2.7f; k.Quad(i == 2 ? red : m, new Vector3(-W(a), 0.06f + R(a), za), new Vector3(-W(b), 0.06f + R(b), zb), new Vector3(W(b), 0.06f + R(b), zb), new Vector3(W(a), 0.06f + R(a), za), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); k.Quad(m, new Vector3(W(a), R(a), za), new Vector3(W(b), R(b), zb), new Vector3(-W(b), R(b), zb), new Vector3(-W(a), R(a), za), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); foreach (int e in new[] { -1, 1 }) k.Tube(m, new Vector3(e * W(a), 0.03f + R(a), za), new Vector3(e * W(b), 0.03f + R(b), zb), 0.032f, 5, false); } foreach (int e in new[] { -1, 1 }) k.Box(red, new Vector3(e * 0.12f, -0.08f, -1.1f), new Vector3(0.015f, 0.18f, 0.16f), 0, 1, true, true); k.Build(go.transform, "Board", true, true); wave.Board = go.transform;
            You.ResetAll(); gunOut = false; You.Mover = WaveHold; Rig.Yaw = 200; WaveSeat(); Rig.Snap(); AirSounds.Under("splash", 0.6f); string line = Save.waveBest >= 150 ? "Thirty-footers all morning. Same as before: stay off the rocks." : "Let go when I shout. Left is down, right is up. The white stuff's behind you, and it's faster than it looks. The closer you stay to it, the more they'll talk about you."; if (towMan != null) NpcLine(towMan, line, 6); else Hud.Say(line, Hud.Gold, 6);
        }
        bool WaveHold(Vector3 push, bool run, float dt) { var p = wave; if (p == null) return false; p.Push = push; return true; }
        void WaveSeat()
        {
            var p = wave; var at = SwFace(swell.T, p.Z, p.Q); var up = SwFace(swell.T, p.Z, Mathf.Min(1, p.Q + 0.06f)) - SwFace(swell.T, p.Z, Mathf.Max(0, p.Q - 0.06f)); var run = new Vector3(0.24f - p.Dq * 0, 0, -1).normalized; var climb = up.normalized * p.Dq * 2.2f; var dir = (run * Mathf.Max(5, p.Vz) + climb * 6 + Vector3.right * 6).normalized; var nor = Vector3.Cross(up.normalized, Vector3.back).normalized; if (nor.y < 0) nor = -nor; nor = Vector3.Slerp(nor, Vector3.up, 0.45f); var rot = Quaternion.LookRotation(Vector3.ProjectOnPlane(dir, nor), nor) * Quaternion.Euler(0, 0, p.Lean * 14);
            p.Board.SetPositionAndRotation(at + nor * 0.1f, rot); var feet = at + nor * 0.2f; You.transform.SetPositionAndRotation(feet, rot * Quaternion.Euler(0, 62, 0)); upLast = feet; You.InAir = true; Rooftops.Aloft = true; Rooftops.On = null; if (You.Look.Current != "roll" && You.Look.Current != "idle") You.Look.Play("idle"); eyesBack = CameraRig.Clock + 0.2f; Rig.Yaw = Mathf.LerpAngle(Rig.Yaw, 196, 0.08f); Rig.ShoulderPitch = Mathf.Lerp(Rig.ShoulderPitch, 12, 0.08f);
        }
        void WaveTick(Abroad.Land land, Vector3 me, float dt)
        {
            float far = Flat(me - Lisbon.S3(-830, 0, 340)).magnitude; if (swell == null) { if (far > 620) return; SwellMake(land); } if (far > 760 && wave == null) { Destroy(swell.Root); Destroy(swell.Mesh); swell = null; return; } if (Speed == 0) return; dt = Mathf.Min(dt, 0.1f); var p = wave; if (p == null || p.T >= 0) swell.T += dt; if (swell.T > SwLife + 9) { if (p == null) swell.T = 0; } bool show = swell.T < SwLife; swell.Look.enabled = show; if (show) SwellDraw(swell);
            float loud = show ? SwHigh(swell.T) / 21 : 0; swell.Roar.volume = Mathf.MoveTowards(swell.Roar.volume, (0.15f + loud * 0.85f) * Mathf.InverseLerp(520, 90, far), dt * 0.6f); swell.Roar.pitch = 0.7f + 0.2f * loud; if (p == null) return;
            if (InCar || You.Mover != WaveHold) { WaveEnd(false); return; } p.T += dt; if (p.T < 0) { p.Z = 440; p.Q = 0.55f; WaveSeat(); NyHum("tug", 0.7f); JobButton("motor-boat", null, 1 + p.T / 3.4f, Hud.Gold); return; } if (!p.Said) { p.Said = true; NyHum("tug", 0); Hud.Say("\"NOW! Let go!\"", Hud.Coral, 1.6f); Haptics.Hit(0.6f); }
            float h = SwHigh(swell.T) * SwAlong(p.Z), down = p.Push.x, quick = -p.Push.z; p.Dq = Mathf.Lerp(p.Dq, -down * 0.62f + 0.09f + 0.05f * Mathf.Sin(p.T * 1.7f), 1 - Mathf.Exp(-dt * 3.4f)); p.Q += p.Dq * dt; float want = 7.6f + quick * 2.6f - p.Dq * 6.5f + (p.Q > 0.25f ? 0.8f : -3.2f * (1 - p.Q / 0.25f)); p.Vz = Mathf.Lerp(p.Vz, Mathf.Clamp(want, 2.5f, 14.5f), 1 - Mathf.Exp(-dt * 1.8f)); p.Z -= p.Vz * dt; p.Lean = Mathf.Lerp(p.Lean, Mathf.Clamp(down, -1, 1), 1 - Mathf.Exp(-dt * 5)); p.Q = Mathf.Max(0.02f, p.Q);
            float gap = SwFoam(swell.T) - p.Z, near = gap < 2 ? 1 : Mathf.Clamp01(1 - (gap - 2) / 20); p.Points += dt * (2 + 12 * near * (0.35f + p.Q)) * h / 18; p.Spray -= dt * p.Vz; if (p.Spray < 0) { p.Spray = 16; AirSounds.Under("splash", 0.12f + 0.2f * near); Haptics.Hit(0.12f + 0.2f * near); }
            WaveSeat(); JobButton("stopwatch", null, Mathf.Clamp01(p.T / 24), gap < 6 ? Hud.Coral : near > 0.4f ? Hud.Mint : Hud.Gold);
            if (gap < -1.5f) { WaveWipe("The mountain fell on you."); return; } if (p.Q >= 1.04f && h > 5) { WaveDone("You kicked out over the top."); return; } if (p.Z < SwZ0 + 34 || p.T > 3 && h < 5) WaveDone("You rode it all the way in.");
        }
        void WaveWipe(string why) { var p = wave; AirSounds.Under("splash", 1); Haptics.Hit(1); int pts = Mathf.RoundToInt(p.Points); Save[Need.Energy] -= 14; Save[Need.Fun] += 6; Save[Need.Hygiene] -= 4; GainXp(Skill.Fitness, 10); WaveEnd(true); if (towMan != null) NpcLine(towMan, "Got you! Got you. Breathe. Look at me. How many fishermen am I holding up?", 5); Toast(why + " " + pts + " points, a vest full of water, and Zé pulling you out by the collar.", true); }
        void WaveDone(string how)
        {
            var p = wave; int pts = Mathf.RoundToInt(p.Points); bool best = pts > Save.waveBest, first = Save.waveDay != Save.day; Save.waveBest = Mathf.Max(Save.waveBest, pts); Save.waveDay = Save.day; int pay = first ? 14 * pts : best ? 6 * pts : 0; if (pay > 0) { Save.money += pay; Sfx("cash_rustle", 0.5f); } Save[Need.Fun] += 22; Save[Need.Energy] -= 10; GainXp(Skill.Fitness, 18 + pts / 8); PlayClip(Resources.Load<AudioClip>("PocketPet/Holiday/cheer"), 0.7f); Sfx("jingle_skill", 0.6f); WaveEnd(true); You.Look.Play("victory");
            Toast(how + " " + pts + " points" + (best ? ", your best" : "") + ". " + (pts >= 200 ? "They're writing it on the wall of the lighthouse." : pts >= 110 ? "The whole cliff stood up." : "From the cliff you looked very small and very calm.") + (pay > 0 ? " The board people sent $" + pay.ToString("N0") + "." : "")); if (!Shooting) Save.Write();
        }
        void WaveEnd(bool step) { var p = wave; wave = null; if (p == null) return; NyHum("tug", 0); if (p.Board != null) Destroy(p.Board.gameObject); if (You.Mover == WaveHold) { You.Mover = null; You.InAir = false; Rooftops.Aloft = false; You.ResetAll(); You.Look.Play("idle"); if (!InCar && Abroad.Here != null && Abroad.Here.Id == "lisbon") { You.transform.SetPositionAndRotation(Lisbon.SurfFoot, Quaternion.Euler(0, 270, 0)); upLast = Lisbon.SurfFoot; Rig.Yaw = 270; Rig.Snap(); } } }

        // ---------- Test pictures ----------

        IEnumerator LisbonShots(Func<string, Vector3, Vector3, float, float, IEnumerator> look, Action<string, bool> test, Func<string, float, IEnumerator> snap)
        {
            Vector3 W(float x, float y, float z) => Lisbon.S3(x, y, z); yield return look("commerce-square", W(-7, 1.7f, -446), W(-7, 14, -370), 80, 18); yield return look("rossio", W(-7, 3, -122), W(-7, 14, -60), 78, 17); yield return look("santa-justa", W(-94, 1.7f, -161), W(-122, 22, -161), 80, 11); yield return look("pink-street-night", W(-210, 1.7f, -391), W(-260, 3, -391), 76, 23); yield return look("food-hall", W(-128, 1.7f, -391), W(-170, 3, -385), 80, 13);
            yield return look("red-bridge", W(-420, 1.7f, -462), W(-360, 26, -600), 72, 18.4f); yield return look("alfama-night", W(446, 1.7f, -412), W(472, 6, -368), 78, 21.6f); yield return look("belem-tower", W(-905, 1.7f, -455), W(-930, 14, -490), 70, 18); yield return look("monastery", W(-690, 3, -345), W(-650, 12, -304), 78, 10); yield return look("palace", W(705, 72, 592), W(705, 82, 540), 84, 15); yield return look("nazare", W(-690, 1.7f, 300), W(-720, 10, 440), 78, 14);
            IEnumerator Play(float seconds) { for (float t = 0; t < seconds; t += Time.deltaTime) yield return null; }
            IEnumerator Stand(Vector3 p, float yaw, Rooftops.Deck on = null) { You.ResetAll(); Rooftops.On = null; Rooftops.Aloft = false; if (on == null) You.Place(p, yaw); else { p.y = on.Y; You.transform.SetPositionAndRotation(p, Quaternion.Euler(0, yaw, 0)); Rooftops.On = on; Rooftops.Aloft = true; } upLast = You.transform.position; Rig.Yaw = yaw; Rig.Snap(); Abroad.Stream(p, true); yield return Play(0.6f); }
            Hud.Root.gameObject.SetActive(true); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Cam.fieldOfView = 60; SetSpeed(1); int money = Save.money; float minute = Save.minute; Save.minute = 11 * 60; Save.tram28Best = Save.waveBest = 0; Save.tram28Day = Save.waveDay = Save.wellDay = -1;
            // The 28, start to end.
            yield return Stand(TramFoot, 180); test("Amadeu's at the stop", tramBoss != null && Town.Walkable(TramFoot)); test("the 28 is in", tramIdle != null); yield return snap("2540-the-28", 0.1f); Go28(); test("the handle's yours", tram != null && You.Mover == Hold28);
            if (tram != null)
            {
                yield return Play(0.4f); yield return snap("2541-driving-the-28", 0.05f); for (int i = 0; i < 4 && tram != null; i++) { if (i == 1) { tram.S = tram.TukS - 16; tram.V = 0; yield return Play(0.4f); yield return snap("2542-badly-parked", 0.05f); tram.Rings = 3; for (int n = 0; n < 70 && tram != null && tram.Tuk != null; n++) TukOff(tram, 0.1f); test("the tuk-tuk moved", tram != null && tram.Tuk == null); } if (tram == null) break; tram.S = Lisbon.TramStopS[i] - 0.4f; tram.V = 0; tram.Still = 1; int was = tram.Stop; for (int n = 0; n < 20 && tram != null && tram.Stop == was; n++) yield return null; test("stop " + (i + 1) + " served", tram == null || tram.Stop == was + 1); if (i == 2) yield return snap("2543-portas-do-sol", 0.05f); for (int n = 0; n < 60 && tram != null && tram.Doors > 0; n++) yield return null; }
                yield return Play(0.3f); test("the line was driven, " + Save.tram28Best, tram == null && Save.tram28Best > 50); test("you're off, on the ground", Town.Walkable(You.transform.position) && Mathf.Abs(You.transform.position.y - Abroad.H(You.transform.position.x, You.transform.position.z)) < 0.6f);
            }
            // The wave.
            Save.minute = 16 * 60; yield return Stand(Lisbon.SurfFoot, 270); test("Zé's on the beach", towMan != null && Town.Walkable(Lisbon.SurfFoot)); if (swell != null) swell.T = 14; yield return snap("2544-the-wave-from-the-beach", 0.1f); WaveGo(); test("you're on the rope", wave != null && You.Mover == WaveHold);
            if (wave != null) { wave.T = 0; swell.T = 13; wave.Z = SwFoam(13) - 11; wave.Q = 0.6f; yield return Play(0.2f); yield return snap("2545-on-the-wave", 0.05f); if (wave != null) { test("the wave's a big one, " + SwHigh(swell.T).ToString("0") + " m", SwHigh(swell.T) > 15); wave.Points = 140; swell.T = 25; wave.Z = SwZ0 + 40; wave.Q = 0.5f; wave.Vz = 10; for (int n = 0; n < 60 && wave != null; n++) yield return null; } test("you rode it in, " + Save.waveBest, wave == null && Save.waveBest >= 140); yield return snap("2546-back-on-the-sand", 0.1f); }
            // From the lighthouse, and the bottom of the well.
            yield return Stand(W(-713, 40, 494), 230); if (swell != null) swell.T = 15; yield return snap("2547-from-the-lighthouse", 0.1f); Save.minute = 13 * 60; { var well = Lisbon.WellFloor + new Vector3(0, 0, -1.2f); test("the bottom of the well can be stood on", Town.Walkable(well)); yield return Stand(well, 0); test("and it's " + (Lisbon.S3(0, 70, 0).y - You.transform.position.y).ToString("0") + " m down", You.transform.position.y < 47); yield return snap("2548-the-well", 0.1f); }
            Save.money = money; Save.minute = minute; Save.tram28Best = Save.waveBest = 0; Save.tram28Day = Save.waveDay = Save.wellDay = -1; Rooftops.On = null; Rooftops.Aloft = false; You.ResetAll();
        }
    }
}

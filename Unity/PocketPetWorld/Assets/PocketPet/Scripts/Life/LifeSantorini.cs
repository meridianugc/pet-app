using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// What moves on Santorini: a donkey with opinions on six hundred steps, the rock at Ammoudi and what's under it, the old wooden boat to
    /// the volcano, the steam up there, and the minute every evening when a whole village claps for the sun. The ferry is LifeSeaTrip.cs.
    public partial class Life
    {
        Avatar donkeyMan, rockBoy; Shuttle caique; DonkeyRun donkeyRun; Transform donkeySolo; bool donkeyLow; readonly Dictionary<int, ParticleSystem> ventSteam = new Dictionary<int, ParticleSystem>();

        // ---------- Donkey steps ----------

        static readonly Vector3[] donkeyWay = DonkeyWay(); static float donkeyLen;
        static Vector3[] DonkeyWay()
        {
            float[] v = { -398.6f, 0, -52, -407, 0, -52, -407, -7.7f, -96, -415, -7.7f, -96, -415, -15.4f, -52, -423, -15.4f, -52, -423, -23.1f, -96, -431, -23.1f, -96, -431, -30.8f, -52, -439, -30.8f, -52, -439, -38.6f, -96, -447, -38.6f, -96, -447, Santorini.Quay, -48, -452, Santorini.Quay, -48 }; var p = new Vector3[v.Length / 3]; for (int i = 0; i < p.Length; i++) p[i] = Santorini.S3(v[i * 3], v[i * 3 + 1], v[i * 3 + 2]); return p;
        }
        static Vector3 DonkeyAt(float s, out Vector3 dir) { dir = Vector3.left; for (int i = 0; i + 1 < donkeyWay.Length; i++) { var d = donkeyWay[i + 1] - donkeyWay[i]; float len = Flat(d).magnitude; if (s <= len || i + 2 == donkeyWay.Length) { dir = d / len; return donkeyWay[i] + dir * Mathf.Clamp(s, 0, len); } s -= len; } return donkeyWay[0]; }
        static float DonkeyLen { get { if (donkeyLen == 0) for (int i = 0; i + 1 < donkeyWay.Length; i++) donkeyLen += Flat(donkeyWay[i + 1] - donkeyWay[i]).magnitude; return donkeyLen; } }
        class DonkeyRun { public float S, V, Beat, Sulk, Mood = 1, Next = 34, Clock, Yaw; public int Way = 1, Pats, Stops; public Vector3 Push; public Transform Beast; }
        bool DonkeyHold(Vector3 push, bool run, float dt) { if (donkeyRun == null) return false; donkeyRun.Push = push; return true; }
        static Transform MakeDonkey(Transform on) { var t = new GameObject("Marika the donkey").transform; t.SetParent(on, false); var k = new Kit(); Town.Horse(k, Vector3.zero, 0, "#7A6A5C", false, 5); Material C(string h, float s = 0.2f) => Shapes.Mat(Shapes.Hex(h), s); string[] cloth = { "#C4392E", "#F2C230", "#2B66B4", "#F4F1E8" }; for (int i = 0; i < 4; i++) k.Box(C(cloth[i]), new Vector3(0, 1.36f + i * 0.012f, -0.33f + i * 0.2f), new Vector3(0.64f, 0.06f, 0.2f), 0, 1, true, true); k.Box(C("#6E4A2C"), new Vector3(0, 1.43f, -0.02f), new Vector3(0.42f, 0.1f, 0.56f), 0, 1, true, true); for (int i = 0; i < 5; i++) k.Dome(C(cloth[i % 3]), new Vector3(-0.2f + i * 0.1f, 1.3f - Mathf.Abs(i - 2) * -0.03f, 0.74f), 0.04f, 0.05f, 7, 3); k.Build(t, "Donkey", true, true); t.localScale = new Vector3(0.86f, 0.86f, 0.86f); return t; }
        void SetLow(Vector3 at, float yaw) { You.ResetAll(); Rooftops.On = null; Rooftops.Aloft = false; Abroad.Feet = at.y; at.y = 0; You.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); upLast = at; Rig.Yaw = yaw; Rig.Snap(); }

        void DonkeyGo()
        {
            if (donkeyRun != null || donkeySolo == null) return; const int fare = 10; if (!CanBuy(Save, fare)) { if (donkeyMan != null) NpcLine(donkeyMan, "Ten euros. She doesn't do charity. Look at her.", 4); return; } Spend(fare, "Donkey ride"); if (Speed == 0) SetSpeed(1); You.ResetAll(); gunOut = false; donkeyRun = new DonkeyRun { Beast = donkeySolo, S = donkeyLow ? DonkeyLen - 1 : 1.4f, Way = donkeyLow ? -1 : 1, Next = 22 + UnityEngine.Random.value * 20, Yaw = donkeyLow ? 90 : 270 }; donkeySolo = null; You.Mover = DonkeyHold; You.Look.Freeze("sitdown"); DonkeySeat(1); Rig.Yaw = donkeyRun.Yaw; Rig.Snap(); Hud.Say(Save.donkeyRides == 0 ? "This is Marika. Push the stick and she'll go. When she stops, don't push. Scratch her ears." : "Marika remembers you. She isn't saying how.", Hud.Gold, 6);
        }
        void DonkeySeat(float dt)
        {
            var r = donkeyRun; var at = DonkeyAt(r.S, out var dir); dir *= r.Way; float want = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg; r.Yaw = Mathf.LerpAngle(r.Yaw, want, 1 - Mathf.Exp(-dt * 5)); float walk = Mathf.Min(1, r.V), bob = Mathf.Abs(Mathf.Sin(r.Beat * 2)) * 0.045f * walk, tilt = -Mathf.Atan2(dir.y, 1) * Mathf.Rad2Deg * 0.55f; var turn = Quaternion.Euler(0, r.Yaw, 0); if (r.Beast != null) r.Beast.SetPositionAndRotation(at + Vector3.up * (bob + 0.03f), turn * Quaternion.Euler(tilt + Mathf.Sin(r.Beat * 4) * 1.4f * walk, r.Sulk > 0 ? Mathf.Sin(r.Clock * 1.7f) * 3 : 0, Mathf.Sin(r.Beat * 2) * 1.8f * walk));
            var p = at + Vector3.up * (1.25f + bob + Sim.SitLift - 0.1f); You.transform.SetPositionAndRotation(p, turn); upLast = p; You.InAir = true; Rooftops.Aloft = true; Rooftops.On = null; Abroad.Feet = at.y; if (You.Look.Current != "sitdown") You.Look.Freeze("sitdown"); eyesBack = CameraRig.Clock + 0.2f; Rig.Yaw = Mathf.LerpAngle(Rig.Yaw, r.Yaw, 1 - Mathf.Exp(-dt * 3));
        }
        static readonly string[] donkeyWhy = { "She's stopped to look at the view. Fair enough.", "She's heard something. It was you, breathing.", "There's a flower in the wall. It isn't there now.", "Another donkey went by. They're not speaking.", "She's thinking." };
        void DonkeyTick(float dt, Vector3 me, Abroad.Land land, bool day)
        {
            var r = donkeyRun; if (r == null)
            {
                float top = Flat(me - donkeyWay[0]).magnitude, low = Flat(me - donkeyWay[donkeyWay.Length - 1]).magnitude; bool atLow = low < top; bool show = day && Mathf.Min(top, low) < 90; if (donkeySolo != null && (!show || atLow != donkeyLow)) { Destroy(donkeySolo.gameObject); donkeySolo = null; }
                if (show && donkeySolo == null) { donkeyLow = atLow; donkeySolo = MakeDonkey(land.Root); donkeySolo.SetPositionAndRotation(DonkeyAt(atLow ? DonkeyLen - 1 : 1.4f, out _) + Vector3.up * 0.02f, Quaternion.Euler(0, atLow ? 90 : 270, 0)); }
                if (donkeySolo != null && !InCar && !gunOut && !Hud.Busy && Flat(me - donkeySolo.position).magnitude < 3) { if (Save.First("marika")) Hud.Say("Six hundred steps. Or ten euros and Marika.", Hud.Gold, 5); JobButton("man-running", DonkeyGo, 1, Hud.Gold); } return;
            }
            if (InCar || dying || You.Mover != DonkeyHold || r.Beast == null) { DonkeyStop(false); return; } if (Speed == 0) return; dt = Mathf.Min(dt, 0.1f); r.Clock += dt; var push = r.Push; DonkeyAt(r.S, out var dir); float ask = Mathf.Clamp01(push.magnitude);
            if (r.Sulk > 0)
            {
                // Pushing makes it worse. An ear scratch, or being left alone, makes it better.
                r.V = Mathf.MoveTowards(r.V, 0, dt * 5); r.Sulk += (ask > 0.2f ? 0.5f : -0.22f) * dt; r.Sulk = Mathf.Min(r.Sulk, 2.4f); JobButton("handshake", () => { var d = donkeyRun; if (d == null) return; d.Sulk -= 0.55f; d.Pats++; Sfx("cloth1", 0.35f); Haptics.Hit(0.2f); Save[Need.Fun] += 1; if (d.Pats % 3 == 0) Hud.Say("Her ears went soft.", Hud.Mint, 1.4f); }, Mathf.Clamp01(1 - r.Sulk / 2.4f), ask > 0.2f ? Hud.Coral : Hud.Gold); if (r.Sulk <= 0) { r.Next = r.S * r.Way + 45 + UnityEngine.Random.value * 60; Sfx("ui_confirmation_002", 0.3f); }
            }
            else
            {
                float want = 1.9f + ask * 1.7f; if (Vector3.Dot(push, dir * r.Way) < -0.6f) want = 0.6f; if (dir.y * r.Way > 0.01f) want *= 0.86f; r.V = Mathf.MoveTowards(r.V, want, dt * 1.6f); r.S += r.V * r.Way * dt; r.Beat += dt * (1 + r.V * 1.5f); JobButton("man-running", null, r.Way > 0 ? r.S / DonkeyLen : 1 - r.S / DonkeyLen, Hud.Mint);
                float gone = r.Way > 0 ? r.S : DonkeyLen - r.S; if (r.Stops == 0 && gone > r.Next || r.Stops > 0 && r.S * r.Way > r.Next && DonkeyLen - gone > 14) { r.Sulk = 1.2f; Hud.Say(donkeyWhy[(r.Stops + Save.donkeyRides) % donkeyWhy.Length], Hud.Gold, 3); r.Stops++; }
            }
            DonkeySeat(dt); if (r.Way > 0 ? r.S >= DonkeyLen - 0.6f : r.S <= 0.8f) DonkeyStop(true);
        }
        void DonkeyStop(bool done)
        {
            var r = donkeyRun; if (r == null) return; donkeyRun = null; if (r.Beast != null) Destroy(r.Beast.gameObject); if (You.Mover == DonkeyHold) { You.Mover = null; You.InAir = false; Rooftops.Aloft = false; You.ResetAll(); if (Abroad.Here != null && Abroad.Here.Id == "santorini" && !InCar) { var at = done ? r.Way > 0 ? Santorini.S3(-455.5f, Santorini.Quay, -50) : Santorini.S3(-394.4f, 0, -52) : DonkeyAt(r.S, out _); SetLow(at, r.Way > 0 ? 270 : 90); } You.Look.Play("idle"); } if (!done) return;
            Save.donkeyRides++; bool first = Save.donkeyDay != Save.day; Save.donkeyDay = Save.day; Save[Need.Fun] += first ? 26 : 10; Save[Need.Energy] += 4; GainXp(Skill.Charisma, first ? 14 : 4); Sfx("jingle_skill", 0.5f); Toast((r.Way > 0 ? "Down" : "Up") + " in " + (int)(r.Clock / 60) + ":" + ((int)r.Clock % 60).ToString("00") + ". Marika stopped " + r.Stops + (r.Stops == 1 ? " time" : " times") + " and you apologized for all of them."); if (!Shooting) Save.Write();
        }

        // ---------- The rock at Ammoudi ----------

        void CliffGo() { if (dive != null || Abroad.Here == null) return; bool buza = Abroad.Here.Id == "dubrovnik", pool = Abroad.Here.Id == "cancun"; var from = pool ? Cancun.JumpAt : buza ? Dubrovnik.DiveTop : Santorini.DiveTop; dive = new DiveRun { Cliff = true, At = new Vector3(from.x - 2.3f, from.y + 0.95f, Mathf.Clamp(You.transform.position.z, from.z - 1.6f, from.z + 1.6f)), Vel = new Vector3(-3.1f, 4.4f, 0), Yaw = 270, Look = 335, Sea = (pool ? 0.03f : buza ? Dubrovnik.Low : Santorini.Low) + 0.4f, High = pool ? 10 : buza ? 9 : 11 }; DiveOff(); }
        void CliffIn()
        {
            var p = dive; int mark = DiveMark(p.Total, out int half); AirSounds.Under("splash", mark == 0 ? 1 : 0.7f); Haptics.Hit(mark == 0 ? 0.9f : 0.5f); bool best = mark > Save.cliffBest, first = Save.cliffDay != Save.day; if (best) Save.cliffBest = mark; Save.cliffDay = Save.day; Save[Need.Hygiene] += 8; Save[Need.Energy] -= 4; Save[Need.Fun] += mark == 0 ? 6 : first ? 24 : 12; GainXp(Skill.Fitness, 6 + mark / 8); DiveEnd(true);
            if (mark == 0) { if (poolBoy != null) NpcLine(poolBoy, "¡Uy! Even the bats felt that!", 4); if (rockBoy != null) NpcLine(rockBoy, Abroad.Here.Id == "dubrovnik" ? "Ajme! They heard that on Lokrum!" : "Aman! The octopus felt that!", 4); Toast("Flat. The sea is exactly as hard as it looks."); return; } int pay = best ? mark * 4 : 0; if (pay > 0) { Save.money += pay; Sfx("cash_rustle", 0.4f); } if (mark >= 45) PlayClip(Resources.Load<AudioClip>("PocketPet/Holiday/cheer"), 0.45f); if (poolBoy != null) NpcLine(poolBoy, mark >= 45 ? "¡A huevo! Do it again, my cousin was looking at his phone!" : "Good. Now again, with your eyes open.", 4); if (rockBoy != null) NpcLine(rockBoy, Abroad.Here.Id == "dubrovnik" ? mark >= 45 ? "Svaka čast! Drinks are on the wall!" : "Again. And this time, less screaming." : mark >= 45 ? "Bravo re! The whole restaurant stood up!" : "Okay. Now do it like you mean it.", 4); Toast((half == 0 ? "Straight in, " : (half / 2f).ToString("0.#") + (half == 2 ? " turn, " : " turns, ")) + mark + " out of 100" + (best ? ", your best. The tables passed a hat: $" + pay + "." : ".")); if (!Shooting) Save.Write();
        }

        // ---------- The boat to the volcano ----------

        static Shuttle MakeCaique() => new Shuttle
        {
            W = Santorini.S3(-674.1f, Santorini.Low, -120), E = Santorini.S3(-509.9f, Santorini.Low, -120), Base = Santorini.Quay, HalfX = 5.6f, HalfZ = 1.5f, Deck = Santorini.Low + 1.62f, Top = 7, First = "caique", Hello = "\"The island is new,\" says the captain. \"Four hundred years. We're still not sure about it.\"", ArriveW = "Nea Kameni. The ground's warm. That's not the sun.", ArriveE = "The old port. Steps, donkeys, cable car. In that order of dignity.", Holes = new[] { new Rect(-0.6f, -0.5f, 1.2f, 1) }, Draw = CaiqueDraw
        };
        static void CaiqueDraw(Transform root) => WoodBoat(root, "#F6F6F2", "#2B66B4", "Captain Lefteris");
        static void WoodBoat(Transform root, string hull, string trim, string captain)
        {
            Material C(string h, float s = 0.35f) => Shapes.Mat(Shapes.Hex(h), s); var white = C(hull, 0.5f); var blue = C(trim, 0.5f); var red = C("#B8382C", 0.4f); var teak = PocketPet.Look.Wood("#B8865A"); var dark = PocketPet.Look.Wood("#7A4E2E"); var cloth = C("#F4F1E8", 0.1f); var k = new Kit(); const int N = 16; const float D = 1.62f; float W(float t) => 1.85f * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Clamp(t, 0.03f, 0.97f)), 0.42f); float X(float t) => -7 + t * 14; float Y(float t) => D + 0.62f + 0.75f * Mathf.Pow(Mathf.Abs(t * 2 - 1), 2.6f); Vector3 S(float t, float y, float w, int e) => new Vector3(X(t), y, e * W(t) * w);
            for (int i = 0; i < N; i++) { float a = i / (float)N, b = (i + 1f) / N; foreach (int e in new[] { -1, 1 }) { void F(Material m, float y0, float w0, float y1, float w1, float o) { var off = Vector3.forward * e * o; float ya = y1 < 0 ? Y(a) : y1, yb = y1 < 0 ? Y(b) : y1; Vector3 p = S(a, y0, w0, e) + off, q = S(a, ya, w1, e) + off, r = S(b, yb, w1, e) + off, s = S(b, y0, w0, e) + off; k.Face(m, p, q, r, s, Vector2.one * 0.4f); k.Face(m, s, r, q, p, Vector2.one * 0.4f); } F(red, -0.9f, 0.45f, 0.25f, 0.84f, 0); F(white, 0.25f, 0.84f, -1, 1, 0); F(blue, D + 0.16f, 0.985f, D + 0.36f, 0.99f, 0.05f); k.Tube(teak, S(a, Y(a), 1, e), S(b, Y(b), 1, e), 0.075f, 6, false); Vector3 c0 = S(a, D, 0, e), c1 = S(a, D, 0.95f, e), c2 = S(b, D, 0.95f, e), c3 = S(b, D, 0, e); if (e > 0) k.Quad(teak, c0, c1, c2, c3, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); else k.Quad(teak, c3, c2, c1, c0, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); } }
            void B(Material m, float x0, float x1, float y0, float y1, float z0, float z1) => k.Box(m, new Vector3((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), new Vector3(x1 - x0, y1 - y0, z1 - z0), 0, 0.5f, true, true);
            // The engine box with the tiller, posts and a sun sail with a fringe, benches along both sides, a stubby mast at each end.
            B(blue, -0.55f, 0.55f, D, D + 0.75f, -0.45f, 0.45f); B(teak, -0.62f, 0.62f, D + 0.75f, D + 0.81f, -0.52f, 0.52f); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) k.Tube(dark, new Vector3(a * 3.4f, D, b * 1.6f), new Vector3(a * 3.4f, D + 2.15f, b * 1.5f), 0.045f, 6); for (int i = 0; i < 8; i++) { float x0 = -3.6f + i * 0.9f, h0 = D + 2.2f; B(i % 2 == 0 ? cloth : blue, x0, x0 + 0.9f, h0, h0 + 0.03f, -1.62f, 1.62f); foreach (int e in new[] { -1, 1 }) B(i % 2 == 0 ? cloth : blue, x0, x0 + 0.9f, h0 - 0.22f, h0, e * 1.62f - 0.015f, e * 1.62f + 0.015f); } foreach (int e in new[] { -1, 1 }) { B(dark, -3.2f, 3.2f, D + 0.4f, D + 0.45f, e > 0 ? 1.2f : -1.62f, e > 0 ? 1.62f : -1.2f); for (int i = 0; i < 4; i++) B(white, -3 + i * 2 - 0.04f, -3 + i * 2 + 0.04f, D, D + 0.4f, e * 1.4f - 0.15f, e * 1.4f + 0.15f); k.Cyl(dark, new Vector3(e * 5, D, 0), 0.07f, 2.6f, 8); k.Tube(C("#E8E2D0", 0.1f), new Vector3(e * 5, D + 2.55f, 0), new Vector3(e * 3.5f, D + 2.2f, 0), 0.015f, 4); }
            for (int i = 0; i < 5; i++) foreach (int e in new[] { -1, 1 }) B(i % 2 == 1 ? cloth : blue, -5.75f + 0.02f, -5.05f, D + 1.95f + i * 0.09f, D + 2.04f + i * 0.09f, -0.01f * e, 0.01f * e + 0.011f); k.Build(root, "Caique", true, true);
            var s = Avatar.Spawn(root, "OldClassy_Male", 1, 3, 4, 2, captain); s.transform.localPosition = new Vector3(0.95f, D, 0); s.transform.localRotation = Quaternion.Euler(0, -90, 0); s.Play("idle"); string[] who = { "Casual2_Female", "Casual3_Male" }; for (int i = 0; i < 2; i++) { int e = i == 0 ? 1 : -1; var a = Avatar.Spawn(root, who[i], i + 1, i + 2, i + 3, i + 1, "Passenger"); a.transform.localPosition = new Vector3(-2 + i * 4, D + 0.45f + Sim.SitLift - 0.48f + 0.03f, e * 1.4f); a.transform.localRotation = Quaternion.Euler(0, e > 0 ? 180 : 0, 0); a.Freeze("sitdown"); }
        }

        // ---------- Wiring ----------

        void WireSantorini(Abroad.Land land)
        {
            Vector3 R(float x, float y, float z) => Santorini.S3(x, y, z); Aurelia.DoorSpot At(Vector3 thing, Vector3 stand, float face) => new Aurelia.DoorSpot { Door = thing, Stand = stand, Face = face, Ok = true };
            var v = SpotThing(land.Root, "kameni", "The edge of the crater", At(R(-788, Abroad.H(Santorini.OX - 788, Santorini.OZ - 98) + 0.6f, -98), R(-783, 0, -98), 270), new Vector3(1.4f, 1.2f, 1.4f));
            v.Add(new Act { Name = "Put your hand on the ground", Minutes = 5, Main = Need.Fun, Gain = 22, Trains = Skill.Creativity, Xp = 8, Anim = "pickup", Line = "It's warm. Not sunny warm. Kettle warm.", Done = "The last time was 1950. A woman next to you says so, takes a picture, and walks a little faster." });
            var b = SpotThing(land.Root, "kamari", "The black sand", At(R(806, Santorini.Beach + 0.4f, -240), R(803, 0, -240), 90), new Vector3(1.4f, 1, 1.4f));
            b.Add(new Act { Name = "Swim", Minutes = 40, Main = Need.Fun, Gain = 28, Also = new[] { (Need.Hygiene, 30f), (Need.Energy, -6f) }, Trains = Skill.Fitness, Xp = 14, Anim = "idle", Line = "The sand burns, the sea doesn't. You run the bit in between like everybody else.", Done = "You float on your back over the cone of a drowned volcano, and feel fine about it." });
        }

        void SantoriniTick()
        {
            SeaTick(); var land = Abroad.Here; if (land == null || land.Id != "santorini" || !land.Built || land.Root == null) { if (donkeyMan != null || rockBoy != null || caique != null || donkeyRun != null || donkeySolo != null || ventSteam.Count > 0) SantoriniGone(); return; }
            float dt = Time.deltaTime, m = Save.minute; var me = InCar ? MePos : You.transform.position; bool day = m >= 7 * 60 && m < 23 * 60; DonkeyTick(dt, me, land, day); if (dive != null) DiveTick(dt, me); VentSteam(ventSteam, Santorini.Vents, me, land); if (seaTrip == null) ShuttleTick(ref caique, MakeCaique, land, me, dt); else ShuttleGone(ref caique);
            void Stand(ref Avatar a, bool here, Vector3 at, float yaw, string model, int hair, int top, int bottom, string name) { float far = Flat(me - at).magnitude; if (a == null && here && far < 80) { a = Avatar.Spawn(land.Root, model, 1, hair, top, bottom, name); a.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); a.Play("idle", false, true); } else if (a != null && (!here || far > 130)) { Destroy(a.gameObject); a = null; } }
            Stand(ref donkeyMan, day, Santorini.S3(-396.6f, 0.05f, -54.6f), 330, "OldClassy_Male", 3, 6, 3, "Barba Yannis"); Stand(ref rockBoy, day || dive != null, Santorini.S3(-499.4f, Santorini.Quay + 0.03f, 664), 250, "Casual_Male", 2, 3, 1, "Aris");
            if (dive == null && !InCar && !gunOut && !Hud.Busy && Flat(me - Santorini.DiveTop).magnitude < 2.4f) { if (Save.First("ammoudirock")) Hud.Say("Nine meters. Push the stick to tuck, let go to stretch out. Everybody at the tables is watching.", Hud.Gold, 5); JobButton("man-running", CliffGo, 1, Hud.Gold); }
            // The sun goes, and the whole village claps, as if it might not have.
            var castle = Santorini.S3(-383, 0, 768); float till = m - 19.5f * 60; if (Save.sunsetDay != Save.day && till > 0 && till < 70 && Flat(me - castle).magnitude < 60 && !Hud.Busy) { Save.sunsetDay = Save.day; Hud.Say("There it goes. And they're clapping. For the sun.", Hud.Gold, 6); PlayClip(Resources.Load<AudioClip>("PocketPet/Holiday/cheer"), 0.7f); Save[Need.Fun] += 34; Save[Need.Social] += 16; if (Save.First("oiasunset")) GainXp(Skill.Charisma, 20); }
        }
        void SantoriniGone() { DonkeyStop(false); if (dive != null && dive.Cliff) DiveEnd(false); ShuttleGone(ref caique); if (donkeySolo != null) Destroy(donkeySolo.gameObject); donkeySolo = null; foreach (var a in new[] { donkeyMan, rockBoy }) if (a != null) Destroy(a.gameObject); donkeyMan = rockBoy = null; foreach (var s in ventSteam.Values) if (s != null) Destroy(s.gameObject); ventSteam.Clear(); }

        // ---------- The tour's pictures ----------

        IEnumerator SantoriniShots(Func<string, Vector3, Vector3, float, float, IEnumerator> look, Action<string, bool> test, Func<string, float, IEnumerator> snap)
        {
            Vector3 W(float x, float y, float z) => Santorini.S3(x, y, z); yield return look("oia-sunset", W(-372, 6, 748), W(-420, 2, 770), 72, 19.4f); yield return look("caldera-morning", W(-396, 3, 120), W(-520, -30, 40), 70, 9); yield return look("old-port", W(-478, Santorini.Quay + 1.8f, -70), W(-452, Santorini.Quay + 20, -150), 78, 11); yield return look("volcano", W(-700, Santorini.Quay + 4, -120), W(-796, Santorini.Quay + 10, -96), 72, 12); yield return look("black-beach", W(770, Santorini.Beach + 2, -300), W(800, Santorini.Beach + 1, -200), 72, 15); yield return look("oia-night", W(-396, 3, 640), W(-420, -6, 700), 74, 22);
            IEnumerator Play(float seconds) { for (float t = 0; t < seconds; t += Time.deltaTime) yield return null; } IEnumerator Until(Func<bool> done, float limit) { for (float t = 0; t < limit && !done(); t += Time.deltaTime) yield return null; }
            Hud.Root.gameObject.SetActive(true); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Cam.fieldOfView = 60; SetSpeed(1); int money = Save.money, minute = (int)Save.minute; Save.money = Mathf.Max(Save.money, 5000); Save.minute = 11 * 60; IEnumerator Stand(Vector3 at, float yaw) { SetLow(at, yaw); Abroad.Stream(You.transform.position, true); yield return Play(0.6f); } float FeetAt() => SandFeet.Feet;
            // Marika.
            yield return Stand(W(-395.4f, 0, -52), 270); yield return Until(() => donkeySolo != null && donkeyMan != null, 15); test("Marika's at the top of the steps", donkeySolo != null && !donkeyLow); DonkeyGo(); test("you're up", donkeyRun != null); if (donkeyRun != null) { yield return Play(1); if (donkeyRun != null) { donkeyRun.S = 30; donkeyRun.Next = 0; } yield return Play(0.7f); test("she stops when she likes", donkeyRun != null && donkeyRun.Sulk > 0); yield return snap("2610-marika-thinks", 0.05f); if (donkeyRun != null) { donkeyRun.Sulk = 0; donkeyRun.Next = 1e6f; donkeyRun.S = DonkeyLen - 5; } } yield return Until(() => donkeyRun == null, 20); yield return Play(0.5f); test($"down at the port ({FeetAt():0.0})", donkeyRun == null && Mathf.Abs(FeetAt() - Santorini.Quay) < 0.6f && Town.Walkable(You.transform.position)); yield return Until(() => donkeySolo != null && donkeyLow, 10); test("and she waits down here too", donkeySolo != null && donkeyLow);
            // The boat to the volcano and what's on it.
            yield return Stand(W(-498, 0, -120), 270); yield return Until(() => caique != null, 10); test("the boat's there", caique != null); if (caique != null) { caique.S = 1; caique.V = 0; caique.Wait = 12; yield return null; if (caique != null) { ShuttleStep(caique, You.transform.position, new Vector3(caique.E.x + caique.HalfX - 0.9f, caique.Deck, caique.E.z), false); yield return Until(() => caique != null && caique.Riding, 12); test("aboard", caique != null && caique.Riding && Mathf.Abs(You.transform.position.y - caique.Deck) < 0.3f); yield return Play(1); ShuttleSkip(caique, 0.5f, 7, true); yield return Play(0.6f); yield return snap("2611-to-the-volcano", 0.05f); yield return Until(() => caique == null || caique.S <= 0, 40); if (caique != null) ShuttleStep(caique, You.transform.position, new Vector3(caique.W.x - caique.HalfX - 1.6f, Santorini.Quay + 0.05f, caique.W.z), true); yield return Until(() => caique == null || !caique.Riding, 12); yield return Play(0.5f); test($"ashore on the volcano ({FeetAt():0.0})", Town.Walkable(You.transform.position) && Mathf.Abs(FeetAt() - Santorini.Quay) < 1); } }
            yield return Stand(W(-774, 0, -98), 270); yield return Play(2.5f); test("the crater steams", ventSteam.Count > 0); yield return snap("2612-the-crater", 0.1f);
            // The rock.
            yield return Stand(Santorini.DiveTop, 270); Abroad.Feet = Santorini.DiveTop.y; yield return Play(0.6f); test($"on the jumping rock ({FeetAt():0.0})", Mathf.Abs(FeetAt() - Santorini.DiveTop.y) < 0.6f && Town.Walkable(You.transform.position)); yield return snap("2613-the-jumping-rock", 0.05f); Save.cliffBest = 0; CliffGo(); test("you jumped", dive != null); if (dive != null) { dive.T = 0.6f; dive.At.y = Santorini.Low + 5; dive.At.x -= 3; dive.Total = 150; dive.Tuck = false; dive.Vel.y = -4; yield return null; yield return snap("2614-off-the-rock", 0.02f); if (dive != null) { dive.Total = 352; dive.Spin = 10; dive.At.y = Santorini.Low + 0.8f; dive.Vel.y = -11; } } yield return Until(() => dive == null, 10); yield return Play(0.4f); test($"in clean, {Save.cliffBest}", dive == null && Save.cliffBest > 30); test($"and out at the tables ({FeetAt():0.0})", Town.Walkable(You.transform.position) && Mathf.Abs(FeetAt() - Santorini.Quay) < 0.6f);
            // Sundown.
            Save.sunsetDay = -1; Save.minute = 19.6f * 60; yield return Stand(W(-380, 0, 758), 300); Abroad.Feet = 4; yield return Play(1); test("they clap for the sun", Save.sunsetDay == Save.day); yield return snap("2615-they-clap", 0.1f);
            // The ferry to Athens, on foot, with everything that moves.
            Save.minute = 10 * 60; yield return Stand(W(-496, 0, -164.5f), 270); yield return Until(() => seaBoat != null, 10); test("the Nefeli's at the quay", seaBoat != null); if (seaBoat != null)
            {
                yield return Play(1.5f); yield return snap("2616-the-nefeli", 0.05f); bool on = false; Rig.Cam.enabled = false; Time.captureDeltaTime = 0.05f; for (int i = 0; i < 600 && !on; i++) { Hud.Stick.ShotPush = Vector2.up; var gate = seaBoat != null ? Flat(PocketPet.Town.AboardAim(seaBoat) - You.transform.position) : Vector3.left; Rig.Yaw = Mathf.Atan2(gate.x, gate.z) * Mathf.Rad2Deg; on = seaBoat != null && seaBoat.Holds(You.transform.position); yield return null; } Time.captureDeltaTime = 0; Rig.Cam.enabled = true; Hud.Stick.ShotPush = null; test($"you walk aboard (at {You.transform.position.x - Santorini.OX:0.0}, {You.transform.position.z - Santorini.OZ:0.0})", on); if (!on && seaBoat != null) You.transform.position = PocketPet.Town.AboardSpot(seaBoat); yield return Play(0.5f); SeaGo(); test("cast off", seaTrip != null && !seaBoat.Tied); yield return Play(8); yield return snap("2617-leaving-santorini", 0.02f); if (seaTrip != null) seaTrip.S = Mathf.Max(seaTrip.S, seaTrip.Lane.Len - 190); float worst = 0; yield return Until(() => seaTrip == null || seaTrip.Part == SeaPart.Open, 300); test("into the mist", seaTrip != null && seaTrip.Part == SeaPart.Open); for (float t = 0; t < 16 && seaTrip != null; t += Time.deltaTime) { worst = Mathf.Max(worst, Time.unscaledDeltaTime); yield return null; } yield return snap("2618-the-aegean", 0.02f); for (float t = 0; t < 22 && seaTrip != null && (seaTrip.Pod == null || !seaTrip.Pod.gameObject.activeSelf); t += Time.deltaTime) yield return null; yield return Play(2); yield return snap("2619-dolphins", 0.02f);
                yield return Until(() => seaTrip == null || seaTrip.Part == SeaPart.In, 700); test($"Athens comes out of the mist, longest frame {worst * 1000:0} ms", seaTrip != null && seaTrip.Part == SeaPart.In && Abroad.Here != null && Abroad.Here.Id == "athens"); yield return Play(14); yield return snap("2620-into-piraeus", 0.02f); yield return Until(() => seaTrip == null, 500); yield return Play(1); test("tied up at Piraeus, still aboard", seaTrip == null && seaBoat != null && seaBoat.Tied && Vessel.Here == seaBoat.V); on = true; yield return snap("2621-tied-up", 0.05f);
            }
            Save.money = money; Save.minute = minute;
        }
    }
}

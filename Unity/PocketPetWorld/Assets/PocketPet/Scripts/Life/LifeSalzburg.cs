using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Salzburg: the red cabin up to the fortress and the glass lift up the rock (both work like the lifts in LifeParis.cs),
    /// the prince's jokes with water at Hellbrunn, and the salt salt: in on the little train, down two slides, over a lake on
    /// a raft. Ride it three times and Sepp, the foreman, tells you where the old gallery comes out. The places themselves
    /// are in CitySalzburg.cs and CitySalzburgHills.cs.
    public partial class Life
    {
        TowerLift[] rockLifts;

        void SalzburgTick()
        {
            var land = Abroad.Here; if (land == null || land.Id != "salzburg" || !land.Built || land.Root == null) { if (rockLifts != null) { foreach (var l in rockLifts) Rooftops.Decks.Remove(l.Floor); rockLifts = null; } TrickLeave(); MineLeave(); return; }
            if (rockLifts == null || rockLifts[0].Cab == null)
            {
                if (rockLifts != null) foreach (var l in rockLifts) Rooftops.Decks.Remove(l.Floor); Transform New(string name) { var go = new GameObject(name); go.transform.SetParent(land.Root, false); return go.transform; }
                var a = New("Funicular"); Salzburg.FuniCar(a); var b = New("Rock lift"); Salzburg.RockCab(b);
                rockLifts = new[] { new TowerLift { Which = 6, Rack = true, Cab = a, Low = Salzburg.FuniLow, High = Salzburg.FuniHigh, Y = Salzburg.FuniLow, At = Salzburg.FuniAt, Turn = Salzburg.FuniTurn, Gate = Salzburg.FuniGate, Pace = 5 }, new TowerLift { Which = 7, Rack = true, Cab = b, Low = 0, High = Salzburg.Cliff, Y = 0, At = Salzburg.WallAt, Gate = Salzburg.WallGate, Pace = 6 } }; foreach (var l in rockLifts) { l.Floor = Rooftops.Add(new Rect(-99999, -99999, 1, 1), -9000, 1); Place(l); }
            }
            float dt = Time.deltaTime; MineTick(land, dt); if (InCar || palmBusy) { TrickLeave(); return; } if (salt == null) foreach (var l in rockLifts) LiftTick(l, dt); TrickTick(land, dt);
        }

        // ---------- The prince's jokes ----------

        class WaterJoke { public Salzburg.Trick T; public Transform Jets; public float On, Rest; public bool Wet; }
        WaterJoke[] waterJokes; int trickSeat = -1; float trickSat, trickPush; static Material trickWater;
        static Vector3 TrickSeatAt(int n) => n == 0 ? Salzburg.TableSeat : Salzburg.TableSeat + new Vector3(6.15f, 0, -1.6f);

        void TrickLeave() { if (trickSeat >= 0) { trickSeat = -1; You.Mover = null; } if (waterJokes == null) return; foreach (var j in waterJokes) if (j.Jets != null) Destroy(j.Jets.gameObject); waterJokes = null; }

        /// The water of one joke: every jet a bow from its hole to where it lands.
        static Transform TrickJets(Transform root, Salzburg.Trick t)
        {
            if (trickWater == null) trickWater = Shapes.Mat(Shapes.Hex("#DDF0F6"), 0.85f); var go = new GameObject("Water joke"); go.transform.SetParent(root, false); var k = new Kit();
            for (int i = 0; i < t.From.Length; i++) { Vector3 a = t.From[i], b = t.To[i]; float high = Mathf.Max(1.5f, (b - a).magnitude * 0.62f); Vector3 V(float s) => Vector3.Lerp(a, b, s) + Vector3.up * high * 4 * s * (1 - s); for (int j = 0; j < 10; j++) k.Tube(trickWater, V(j / 10f), V((j + 1) / 10f), 0.022f + j * 0.003f, 5, false, 0.025f + j * 0.003f); }
            k.Build(go.transform, "Jets", false, true); go.SetActive(false); return go.transform;
        }

        void TrickTick(Abroad.Land land, float dt)
        {
            var me = You.transform.position; if (Salzburg.Tricks.Count == 0 || Flat(me - Salzburg.TableSeat).magnitude > 120) { if (waterJokes != null) TrickLeave(); return; }
            if (waterJokes == null) { waterJokes = new WaterJoke[Salzburg.Tricks.Count]; for (int i = 0; i < waterJokes.Length; i++) waterJokes[i] = new WaterJoke { T = Salzburg.Tricks[i], Jets = TrickJets(land.Root, Salzburg.Tricks[i]) }; }
            for (int i = 0; i < waterJokes.Length; i++)
            {
                var j = waterJokes[i]; bool inside = i == 0 ? trickSeat >= 0 && trickSat > 2.6f && trickSat < 7 : j.T.Zone.Contains(new Vector2(me.x, me.z)) && me.y < 2 && trickSeat < 0; if (j.Rest > 0) j.Rest -= dt; if (inside && j.On <= 0 && j.Rest <= 0) { j.On = i == 0 ? 5 : 4; j.Rest = 22; j.Wet = false; j.Jets.gameObject.SetActive(true); AirSounds.Under("splash", 0.7f); } if (j.On <= 0) continue;
                j.On -= dt; float grow = Mathf.SmoothStep(0, 1, Mathf.Clamp01(((i == 0 ? 5 : 4) - j.On) / 0.5f)) * Mathf.SmoothStep(0, 1, Mathf.Clamp01(j.On / 0.5f)); j.Jets.localScale = new Vector3(1, Mathf.Max(0.01f, grow * (1 + 0.03f * Mathf.Sin(Time.time * 23))), 1); if (j.On <= 0) { j.Jets.gameObject.SetActive(false); continue; }
                if (j.Wet || !inside || grow < 0.6f) continue; j.Wet = true; bool prince = i == 0 && trickSeat == 1; AirSounds.Under("splash", 0.9f); bool first = Save.First("trick" + i + (prince ? "p" : "")); Save[Need.Fun] += first ? 22 : 6; Save[Need.Hygiene] += prince ? 0 : 8; var c = Resources.Load<AudioClip>("PocketPet/Holiday/cheer"); if (first && c != null) PlayClip(c, 0.35f); Hud.Say(prince ? "Everybody's soaked but you. So that's how it felt to be the archbishop." : j.T.Said, Hud.Gold, 3.5f);
            }
            // The stone table: any stool, or the one at the end.
            if (trickSeat >= 0) { trickSat += dt; if (You.Mover != TrickHold) { trickSeat = -1; return; } JobButton("man-standing", TrickRise); return; } if (Hud.Busy || ScoreOn || OnLadder || Rooftops.On != null) return; for (int n = 0; n < 2; n++) if (Flat(me - TrickSeatAt(n)).magnitude < 1.7f) { int s = n; JobButton("chair", () => TrickSit(s)); return; }
        }
        void TrickSit(int n) { if (Speed == 0) SetSpeed(1); You.ResetAll(); gunOut = false; trickSeat = n; trickSat = trickPush = 0; You.Mover = TrickHold; You.Sitting = true; You.Look.Freeze("sitdown"); Sfx("cloth1", 0.4f); float yaw = n == 0 ? 180 : -90; You.transform.SetPositionAndRotation(TrickSeatAt(n) + Vector3.up * ((n == 0 ? 0.48f : 0.5f) + Sim.SitLift), Quaternion.Euler(0, yaw, 0)); upLast = You.transform.position; Rig.Yaw = yaw; if (n == 1) Save.First("princeseat"); }
        bool TrickHold(Vector3 push, bool run, float dt) { trickPush = push.magnitude > 0.4f ? trickPush + dt : 0; if (trickPush > 0.35f) TrickRise(); return trickSeat >= 0; }
        void TrickRise() { if (trickSeat < 0) return; var off = TrickSeatAt(trickSeat) + (trickSeat == 0 ? Vector3.forward : Vector3.right) * 0.9f; off.y = 0; trickSeat = -1; You.Mover = null; You.ResetAll(); You.Look.Play("idle"); You.transform.position = upLast = off; }

        // ---------- The salt salt ----------

        enum MineLegKind { Train, Walk, Slide, Raft }
        class MineRide { public (MineLegKind kind, Vector3[] way)[] Legs; public int At; public float S, V, Top, Noise, Clock, Spark; public bool Load, Lost; public Rooftops.Deck Floor; public Transform Seat; public Light Lamp; public Vector2 Push; }
        MineRide salt; Transform mineTrain, mineRaft, mineGate; Avatar mineSepp; float mineSwing;
        const int MinePrice = 24, SeppRides = 3, LoadPay = 14000; const float LoadTime = 48, LoadLoud = 6.6f;
        static Vector3 MineW(Vector3 p) => Salzburg.W3(p.x, p.y, p.z);
        static Vector3 SeppAt => Salzburg.W3(588, 0, -737);
        bool SeppOut => Save.minute >= 8 * 60 && Save.minute < 23 * 60;

        void WireMine(Abroad.Land land)
        {
            var sepp = SpotThing(land.Root, "sepp", "Sepp Kogler, foreman", new Aurelia.DoorSpot { Door = SeppAt, Stand = SeppAt + Vector3.forward * 1.4f, Face = 180, Ok = true }, new Vector3(1.2f, 2, 1));
            sepp.Add(new Act { Name = "Talk about the mountain", Minutes = 15, Main = Need.Social, Gain = 20, Trains = Skill.Charisma, Xp = 12, Anim = "idle", Blocked = s => !SeppOut ? "He's gone home" : null, OnDone = l => l.SeppTalk() });
            sepp.Add(new Act { Name = "Run a load through the old gallery", Minutes = 1, Anim = "pickup", Blocked = s => !SeppOut ? "He's gone home" : s.mineRides < SeppRides ? "He doesn't know you well enough" : s.seppDay == s.day ? "One a day. The mountain talks" : salt != null ? "Not now" : null, OnDone = l => l.MineGo(true) });
        }

        void SeppTalk()
        {
            string line = Save.mineRides == 0 ? "You haven't been in? Then what do you want to talk about? In you go." : Save.mineRides < SeppRides ? "Again? Good. Most people come once and buy a lamp." : "The old gallery comes out in a cowshed. Bavaria. The salt went that way for four hundred years without a stamp. You understand me."; if (mineSepp != null) NpcLine(mineSepp, line, 6); else Hud.Say(line, Hud.Gold, 5);
        }

        void MineLeave() { if (salt != null) MineEnd(false); if (mineSepp != null) Destroy(mineSepp.gameObject); mineTrain = mineRaft = mineGate = null; }

        /// Where the train stands between two rides: out in the yard, its nose to the mountain.
        void MinePark() { mineTrain.SetPositionAndRotation(Salzburg.W3(560, 0, -738), Quaternion.Euler(0, 180, 0)); mineRaft.SetPositionAndRotation(MineW(Salzburg.Raft[0]) + Vector3.down * 0.15f, Quaternion.Euler(0, 60, 0)); }

        void MineTick(Abroad.Land land, float dt)
        {
            var me = InCar ? MePos : You.transform.position; float far = Flat(me - Salzburg.MineGate).magnitude; if (salt == null && far > 260) return;
            if (mineTrain == null)
            {
                Transform New(string name) { var go = new GameObject(name); go.transform.SetParent(land.Root, false); return go.transform; } mineTrain = New("Mine train"); Salzburg.MineTrain(mineTrain); mineRaft = New("Raft"); Salzburg.MineRaft(mineRaft); MinePark(); mineGate = New("Mine gate"); mineGate.position = Salzburg.W3(561.9f, 0, -752.2f); var k = new Kit(); var iron = Shapes.Mat(Shapes.Hex("#24262A"), 0.4f); for (int i = 0; i < 13; i++) k.Cyl(iron, new Vector3(-0.1f - i * 0.3f, 0.05f, 0), 0.03f, 3, 6); foreach (float y in new[] { 0.2f, 1.5f, 2.9f }) k.Box(iron, new Vector3(-1.9f, y, 0), new Vector3(3.8f, 0.09f, 0.07f), 0, 1, true, true); k.Build(mineGate, "Gate", true, true);
            }
            if (mineSepp == null && SeppOut && far < 110 && salt == null) { mineSepp = Avatar.Spawn(land.Root, "OldClassy_Male", 2, 3, 5, 2, "Sepp Kogler"); mineSepp.transform.SetPositionAndRotation(SeppAt, Quaternion.Euler(0, 20, 0)); mineSepp.Play("idle", false, true); } else if (mineSepp != null && (!SeppOut || far > 140 && salt == null)) Destroy(mineSepp.gameObject);
            bool open = salt != null && Flat(me - mineGate.position).magnitude < 22; mineSwing = Mathf.MoveTowards(mineSwing, open ? 1 : 0, dt); mineGate.rotation = Quaternion.Euler(0, 96 * Mathf.SmoothStep(0, 1, mineSwing), 0);
            if (salt != null) { MineRun(dt); return; }
            if (InCar || Hud.Busy || ScoreOn || OnLadder || palmBusy || me.y > 2) return; var by = Quaternion.Euler(0, 180, 0) * Vector3.forward; var seat = mineTrain.position; if (Mathf.Abs(me.x - seat.x) < 2.6f && me.z - seat.z < 8 && me.z - seat.z > -3) JobButton("locomotive", () => MineGo(false), 0, Hud.Gold);
        }

        void MineGo(bool load)
        {
            if (salt != null || mineTrain == null) return; if (!load) { if (!CanBuy(Save, MinePrice)) { Hud.Say("A ticket is $" + MinePrice, Hud.Coral, 2); return; } Spend(MinePrice, "Salt salt ticket"); } else Save.seppDay = Save.day;
            if (Speed == 0) SetSpeed(1); You.ResetAll(); gunOut = false; var back = (Vector3[])Salzburg.RideOut.Clone(); Array.Reverse(back); Vector3[] Step(Vector3[] a, Vector3[] b) => new[] { a[a.Length - 1], b[0] };
            salt = new MineRide { Load = load, Legs = load ? new[] { (MineLegKind.Train, back), (MineLegKind.Train, Salzburg.RideOut) } : new[] { (MineLegKind.Train, Salzburg.RideIn), (MineLegKind.Walk, Step(Salzburg.RideIn, Salzburg.SlideOne)), (MineLegKind.Slide, Salzburg.SlideOne), (MineLegKind.Walk, Step(Salzburg.SlideOne, Salzburg.Raft)), (MineLegKind.Raft, Salzburg.Raft), (MineLegKind.Walk, Step(Salzburg.Raft, Salzburg.SlideTwo)), (MineLegKind.Slide, Salzburg.SlideTwo), (MineLegKind.Walk, Step(Salzburg.SlideTwo, Salzburg.RideOut)), (MineLegKind.Train, Salzburg.RideOut) } };
            salt.Floor = Rooftops.Add(new Rect(-99999, -99999, 1, 1), -9000, 1); salt.Lamp = new GameObject("Miner's lamp").AddComponent<Light>(); salt.Lamp.transform.SetParent(mineTrain.parent, false); salt.Lamp.type = LightType.Point; salt.Lamp.color = Shapes.Hex("#FFD9A0"); salt.Lamp.range = 26; salt.Lamp.intensity = 2.4f; salt.Lamp.shadows = LightShadows.None; You.Mover = MineHold; CameraRig.Below = true; Sfx("cloth1", 0.4f);
            if (load) Hud.Say("Customs walks the gallery in " + (int)LoadTime + " seconds. Push to roll, pull to brake: over " + (int)(LoadLoud * 3.6f) + " km/h the whole mountain hears you.", Hud.Gold, 6); else Hud.Say("Glück auf! Knees in, heads down.", Hud.Gold, 3); MineLeg(0);
        }
        bool MineHold(Vector3 push, bool run, float dt) { if (salt != null && !mineAuto) salt.Push = new Vector2(push.x, push.z); return salt != null; }
        bool mineAuto;

        void MineLeg(int n)
        {
            salt.At = n; salt.S = 0; salt.V = 0; salt.Top = 0; var kind = salt.Legs[n].kind; You.Sitting = kind != MineLegKind.Walk; if (kind == MineLegKind.Walk) You.Look.Play("walk", false, true); else You.Look.Freeze("sitdown"); if (kind == MineLegKind.Raft) AirSounds.Under("splash", 0.4f); if (kind == MineLegKind.Slide) Hud.Say("Lie back. Don't brake.", Hud.Gold, 1.6f);
        }

        void MineRun(float dt)
        {
            var m = salt; if (InCar || You.Mover != MineHold) { MineEnd(false); return; } var (kind, way) = m.Legs[m.At]; float len = Salzburg.LongOf(way), left = len - m.S; bool heavy = m.Load && m.At == 0;
            var here = Salzburg.On(way, m.S, out var dir);
            if (heavy)
            {
                // Down to Bavaria with eight crates on the back: the hill pulls, you brake.
                float along = m.Push.sqrMagnitude < 0.04f ? 0 : Vector2.Dot(m.Push.normalized, new Vector2(dir.x, dir.z).normalized) * Mathf.Min(1, m.Push.magnitude); m.V = Mathf.Clamp(m.V + dt * (-dir.y * 5.5f - m.V * 0.05f + (along > 0 ? along * 2.4f : along * 5)), 0, 14); m.V = Mathf.Min(m.V, Mathf.Sqrt(2 * 3 * left) + 0.3f); m.Clock += dt; m.Noise = Mathf.Clamp01(m.Noise + dt * (m.V > LoadLoud ? (m.V - LoadLoud) * 0.22f + 0.1f : -0.12f)); if (m.V > LoadLoud && (m.Spark -= dt) <= 0) { m.Spark = 0.35f; Sfx("impactGeneric_light_002", 0.5f); }
                float ring = m.Clock / LoadTime; JobButton(m.Noise > 0.02f ? "speaker" : "locomotive", null, m.Noise > 0.02f ? m.Noise : ring, m.Noise > 0.5f || ring > 0.8f ? Hud.Coral : Hud.Gold); if (!m.Lost && (m.Noise >= 1 || m.Clock > LoadTime)) { m.Lost = true; AirSounds.Under("alarm", 0.4f); Hud.Say(m.Noise >= 1 ? "They heard you. Sepp tips the crates down a shaft." : "Too slow: customs is already at the shed. Sepp tips the crates down a shaft.", Hud.Coral, 4); }
            }
            else if (kind == MineLegKind.Slide) m.V = left > 7 ? Mathf.Min(13, m.V + dt * (dir.y < -0.1f ? 5.2f : 1.5f) + (m.S < 1 ? dt * 3 : 0)) : Mathf.Max(1.4f, m.V - dt * 11);
            else { float pace = kind == MineLegKind.Train ? 7 : kind == MineLegKind.Raft ? 2.8f : 1.7f, pull = kind == MineLegKind.Walk ? 6 : 1.8f; m.V = Mathf.Min(m.V + dt * pull, Mathf.Min(pace, Mathf.Sqrt(2 * pull * left) + 0.25f)); }
            m.S += m.V * dt; m.Top = Mathf.Max(m.Top, m.V); here = Salzburg.On(way, m.S, out dir); var look = Quaternion.LookRotation(dir); var flat = Quaternion.LookRotation(new Vector3(dir.x, 0, dir.z)); var at = MineW(here); float seat = 0;
            if (kind == MineLegKind.Train) { mineTrain.SetPositionAndRotation(at, look); seat = 0.6f; AirSounds.Ride("cart", m.V / 9); Rig.Yaw += Mathf.DeltaAngle(mineLastYaw, flat.eulerAngles.y); } else if (kind == MineLegKind.Raft) { mineRaft.SetPositionAndRotation(at + Vector3.up * (-0.15f + 0.03f * Mathf.Sin(Time.time * 1.7f)), flat * Quaternion.Euler(0, 0, Mathf.Sin(Time.time * 1.1f) * 1.2f)); seat = 0.5f; at -= flat * Vector3.forward * 1.4f; AirSounds.Ride("flood", 0.25f); } else if (kind == MineLegKind.Slide) { seat = 0.46f; AirSounds.Ride("slide", m.V / 13); } else AirSounds.Ride("cart", 0);
            if (m.S <= m.V * dt + 0.001f) Rig.Yaw = flat.eulerAngles.y; mineLastYaw = flat.eulerAngles.y;
            var p = at + Vector3.up * (seat > 0 ? seat + Sim.SitLift : 0); m.Floor.Y = p.y; m.Floor.Area = new Rect(p.x - 1.5f, p.z - 1.5f, 3, 3); Rooftops.On = m.Floor; Rooftops.Aloft = true; You.transform.SetPositionAndRotation(p, flat); upLast = p; m.Lamp.transform.position = p + Vector3.up * 1.3f + dir * 0.6f;
            float dark = kind == MineLegKind.Train && Flat(p - Salzburg.MineGate).magnitude < 12 ? 1 : 0.4f; mineDim = Mathf.MoveTowards(mineDim, dark, dt * 0.6f); RenderSettings.ambientSkyColor *= mineDim; RenderSettings.ambientEquatorColor *= mineDim; RenderSettings.ambientGroundColor *= mineDim;
            if (!heavy) JobButton("stopwatch", () => { if (salt == null) return; salt.At = salt.Legs.Length - 1; MineEnd(true); }); if (left - m.V * dt > 0.12f) return;
            if (kind == MineLegKind.Slide) { Save[Need.Fun] += 6; int kmh = Mathf.RoundToInt(m.Top * 3.6f); bool best = kmh > Save.slideBest; if (best) Save.slideBest = kmh; Hud.Say(kmh + " km/h" + (best ? ". Your best." : ""), Hud.Gold, 2.5f); Sfx("cloth1", 0.5f); }
            if (heavy) { if (!m.Lost) { int pay = Fence(LoadPay); Save.dirty += pay; Sfx("cash_rustle", 0.7f); Toast("Eight crates, no stamps. A man in a green hat paid $" + pay.ToString("N0") + " in dirty cash and asked nothing."); } }
            if (m.At + 1 < m.Legs.Length) MineLeg(m.At + 1); else MineEnd(true);
        }
        float mineLastYaw, mineDim = 1;

        void MineEnd(bool done)
        {
            var m = salt; if (m == null) return; salt = null; mineDim = 1; CameraRig.Below = false; AirSounds.Ride("cart", 0); Rooftops.Decks.Remove(m.Floor); if (m.Lamp != null) Destroy(m.Lamp.gameObject); if (You.Mover == MineHold) You.Mover = null; if (Rooftops.On == m.Floor) { Rooftops.On = null; Rooftops.Aloft = false; } if (mineTrain != null) MinePark(); if (!done) return;
            You.ResetAll(); You.Look.Play("idle"); You.Place(Salzburg.W3(562.4f, 0, -733), 90); upLast = You.transform.position; Rig.Yaw = 30; if (m.Load) return; Save.mineRides++; Save[Need.Fun] += Save.mineRides == 1 ? 34 : 16; Save.minute += 40; if (Save.mineRides == SeppRides) { Sfx("jingle_skill", 0.6f); Toast("Sepp's had his eye on you. He's by the winding tower, and he'd like a word."); } else if (Save.mineRides == 1) Toast("Four hundred years of salt, two slides and a lake. The foreman nodded at you.");
        }

        // ---------- The tour ----------

        IEnumerator SalzburgShots(Func<string, Vector3, Vector3, float, float, IEnumerator> look, Action<string, bool> test, Func<string, float, IEnumerator> snap)
        {
            Vector3 W(float x, float y, float z) => Salzburg.W3(x, y, z); yield return look("festung-yard", W(30, Salzburg.Fort + 1.7f, -426), W(80, Salzburg.Fort + 9, -428), 80, 11); yield return look("from-the-fortress", W(60, Salzburg.Fort + 1.8f, -386.4f), W(-60, 10, -120), 72, 18); yield return look("hangar-inside", W(462, 1.7f, -292), W(504, 4, -284), 84, 13); yield return look("fortress-night", W(-90, 2, 20), W(60, 90, -420), 60, 21.3f);
            IEnumerator Play(float seconds) { for (float t = 0; t < seconds; t += Time.deltaTime) yield return null; } IEnumerator Until(Func<bool> done, float limit) { for (float t = 0; t < limit && !done(); t += Time.deltaTime) yield return null; } IEnumerator Stand(Vector3 p, float yaw) { You.ResetAll(); Rooftops.On = null; Rooftops.Aloft = false; You.Place(p, yaw); upLast = p; Rig.Yaw = yaw; Rig.Snap(); Abroad.Stream(p, true); yield return Play(0.6f); }
            Hud.Root.gameObject.SetActive(true); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Cam.fieldOfView = 60; Save.minute = 13 * 60; SetSpeed(1); Save.money = Mathf.Max(Save.money, 5000);
            for (int i = 0; i < 2; i++) for (int up = 1; up >= 0; up--)
            {
                var gate = i == 0 ? Salzburg.FuniGate(up == 0) : Salzburg.WallGate(up == 0); yield return Stand(gate, 0); test("the " + (i == 0 ? "funicular" : "rock lift") + " is there", rockLifts != null); if (rockLifts == null) yield break; var l = rockLifts[i]; yield return Until(() => Mathf.Abs(l.Y - (up == 1 ? l.Low : l.High)) < 0.01f, 40); l.Armed = true; bool rode = false, half = false; float t = 0, limit = 90; while (t < limit) { t += Time.deltaTime; if (!rode && l.Glide < 0) { You.WalkTo(l.At(l.Y)); if (t > 6) Go(l, You.transform.position, l.At(l.Y), false); } rode |= l.Riding; if (rode && !half && up == 1 && l.Y > (l.Low + l.High) / 2) { half = true; yield return snap("228" + i + "-riding", 0.1f); } if (rode && !l.Riding && l.Glide < 0) break; yield return null; }
                float goal = up == 1 ? i == 0 ? Salzburg.Fort : Salzburg.Cliff : 0; var p = You.transform.position; if (Rooftops.On == null && Mathf.Abs(p.y) < 0.05f) p.y = Abroad.Feet; test($"{(i == 0 ? "funicular" : "rock lift")} {(up == 1 ? "up" : "down")} to {p.y:0.0} m in {t:0} s", rode && Mathf.Abs(p.y - goal) < 1.2f && Town.Walkable(p)); if (up == 1) yield return snap("229" + i + "-top", 0.6f);
            }
            yield return Stand(Salzburg.TableSeat + new Vector3(0, 0, 1.2f), 180); TrickSit(0); yield return Until(() => waterJokes != null && waterJokes[0].Wet, 8); test("the stool gets you", waterJokes != null && waterJokes[0].Wet); yield return snap("2300-the-stool", 0.1f); TrickRise(); yield return Stand(W(326, 0, -652), 90); yield return Until(() => waterJokes != null && waterJokes[1].Wet, 6); test("the hedge gets you", waterJokes != null && waterJokes[1].Wet); yield return snap("2301-the-arches", 0.1f);
            Save.mineRides = 2; Save.slideBest = 0; yield return Stand(W(562.6f, 0, -736), 180); test("the salt train waits", mineTrain != null); MineGo(false); int shots = 0; float time = 0, drop = 0; while (salt != null && time < 220) { time += Time.deltaTime; drop = Mathf.Min(drop, You.transform.position.y); if (salt != null && shots <= salt.At && salt.S > Salzburg.LongOf(salt.Legs[salt.At].way) * 0.5f) { int n = salt.At; shots = n + 1; yield return snap("231" + n + "-salt-" + salt.Legs[n].kind, 0.05f); } yield return null; } test($"through the mountain in {time:0} s, down to {drop:0} m, fastest slide {Save.slideBest} km/h", salt == null && time < 200 && drop < -24 && Save.slideBest > 20 && Town.Walkable(You.transform.position) && Mathf.Abs(You.transform.position.y) < 0.2f);
            test("Sepp trusts you", Save.mineRides == SeppRides); int cash = Save.dirty; mineAuto = true; MineGo(true); time = 0; while (salt != null && time < 150) { time += Time.deltaTime; if (salt.At == 0 && salt.Load) { Salzburg.On(salt.Legs[0].way, salt.S, out var d); float want = 5.6f; salt.Push = new Vector2(d.x, d.z).normalized * Mathf.Clamp(want - salt.V, -1, 1); } yield return null; } test($"a load to Bavaria in {time:0} s for ${Save.dirty - cash}", salt == null && Save.dirty - cash >= LoadPay); mineAuto = false; if (salt != null) MineEnd(false); You.ResetAll();
        }
    }
}

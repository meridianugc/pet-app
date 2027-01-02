using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Ibiza's moving parts: an hour in the booth at Somni with two records that don't agree, a drum circle that asks questions, and a wooden
    /// boat to Es Vedrà and back. The places are in the CityIbiza files.
    public partial class Life
    {
        Avatar residentDj, drummer, skipper; SetRun set; DrumRun drums; IbizaRun boat;
        static Vector3 ResidentAt => Ibiza.DjAt + new Vector3(3.4f, 0, 0.3f); static Vector3 DrumSeat => Ibiza.DrumAt + new Vector3(4.6f, 0, 0); static Vector3 DrummerAt => Ibiza.DrumAt + new Vector3(2.4f, 0, 2.6f); static Vector3 SkipperAt => Ibiza.PierAt(-432.6f) + new Vector3(0, 0, 1.2f); static Vector3 BoatFoot => Ibiza.PierAt(-434.2f);

        void WireIbiza(Abroad.Land land)
        {
            var d = SpotThing(land.Root, "booth", "The booth", new Aurelia.DoorSpot { Door = Ibiza.DjAt + new Vector3(0, 0, 1.2f), Stand = Ibiza.DjAt, Face = 0, Ok = true }, new Vector3(3, 1.4f, 1));
            d.Add(new Act { Name = "Play the next hour", Minutes = 1, Trains = Skill.Creativity, Xp = 8, Anim = "idle", Blocked = s => set != null ? "Mind the record" : s.minute < 22 * 60 && s.minute >= 7 * 60 ? "Somni wakes up at ten at night" : null, OnDone = l => l.SetGo() });
            var r = SpotThing(land.Root, "drum", "A spare drum", new Aurelia.DoorSpot { Door = Ibiza.DrumAt + new Vector3(4, 0, 0), Stand = DrumSeat, Face = 270, Ok = true }, new Vector3(0.8f, 1, 0.8f));
            r.Add(new Act { Name = "Answer the old man", Minutes = 1, Trains = Skill.Creativity, Xp = 6, Anim = "idle", Blocked = s => drums != null ? "Listen first" : s.minute < 17 * 60 && s.minute >= 60 ? "They start when the sun gets low" : null, OnDone = l => l.DrumGo() });
            var b = SpotThing(land.Root, "llaut", "A wooden llaüt", new Aurelia.DoorSpot { Door = Ibiza.PierAt(-438), Stand = BoatFoot, Face = 270, Ok = true }, new Vector3(3, 1.6f, 5));
            b.Add(new Act { Name = "Take her round Es Vedrà · $60", Minutes = 1, Trains = Skill.Driving, Xp = 6, Anim = "idle", Blocked = s => boat != null ? "You're in it" : s.minute < 7 * 60 || s.minute >= 22 * 60 ? "Nobody goes near the rock in the dark" : !CanBuy(s, 60) ? "Sixty for the diesel" : null, OnDone = l => l.BoatGo() });
        }

        void IbizaTick()
        {
            var land = Abroad.Here; if (land == null || land.Id != "ibiza" || !land.Built || land.Root == null) { if (residentDj != null || drummer != null || skipper != null || set != null || drums != null || boat != null) IbizaGone(); return; }
            float dt = Time.deltaTime; var me = InCar ? MePos : You.transform.position; float m = Save.minute; SetTick(me, dt); DrumTick(me, dt); BoatTick(dt);
            void Stand(ref Avatar a, bool here, Vector3 at, float yaw, string model, int skin, int hair, int top, int bottom, string name) { float far = Flat(me - at).magnitude; if (a == null && here && far < 80) { a = Avatar.Spawn(land.Root, model, skin, hair, top, bottom, name); a.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); a.Play("idle", false, true); } else if (a != null && (!here || far > 110)) { Destroy(a.gameObject); a = null; } }
            Stand(ref residentDj, m >= 22 * 60 || m < 7 * 60 || set != null, ResidentAt, 330, "Casual3_Female", 1, 0, 3, 5, "Neus"); Stand(ref drummer, m >= 17 * 60 || m < 60 || drums != null, DrummerAt, 130, "OldClassy_Male", 1, 3, 4, 2, "The first hippie"); Stand(ref skipper, m >= 7 * 60 && m < 22 * 60 || boat != null, SkipperAt, 200, "Casual_Bald", 1, 0, 5, 1, "En Toni");
        }
        void IbizaGone() { SetEnd(); drums = null; BoatEnd(false); foreach (var a in new[] { residentDj, drummer, skipper }) if (a != null) Destroy(a.gameObject); residentDj = drummer = skipper = null; }

        // ---------- The booth ----------

        class SetRun { public GameObject Rings; public Transform Mine; public float Off = 0.8f, Drift, Kick, Mix, Heat = 0.45f, T, Wait = 1.6f; public int Track, Drops, Level = 1; public bool Ready; public const int Tracks = 5; public float Long => Level == 1 ? 17 : Level == 2 ? 14 : 11; }
        /// Two rings of light over the decks: one is the record that's playing, the other the one you're bringing in. Hold them on top of each other until they lock, then let go of it.
        void SetGo()
        {
            var land = Abroad.Here; if (set != null || land == null) return; if (Speed == 0) SetSpeed(1); set = new SetRun { Level = Mathf.Clamp(Save.setBest + 1, 1, 3) }; var go = new GameObject("Two records"); go.transform.SetParent(land.Root, false); go.transform.position = Ibiza.DjAt + new Vector3(0, 1.75f, 1.9f); set.Rings = go; Transform Ring(string hex, float r, float w) { var o = new GameObject("Ring"); o.transform.SetParent(go.transform, false); var k = new Kit(); var m = new Material(Shapes.Glow(Shapes.Hex(hex))); for (int i = 0; i < 28; i++) { float a = i * Mathf.PI / 14, b = a + Mathf.PI / 14; k.Tube(m, new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0), new Vector3(Mathf.Cos(b) * r, Mathf.Sin(b) * r, 0), w, 5, false); } for (int i = 0; i < 4; i++) { float a = i * Mathf.PI / 2; k.Tube(m, new Vector3(Mathf.Cos(a) * r * 0.8f, Mathf.Sin(a) * r * 0.8f, 0), new Vector3(Mathf.Cos(a) * r * 1.16f, Mathf.Sin(a) * r * 1.16f, 0), w * 0.8f, 5); } k.Build(o.transform, "Ring"); return o.transform; }
            Ring("#4AE0F0", 0.34f, 0.018f); set.Mine = Ring("#FF4A8A", 0.34f, 0.018f); You.ResetAll(); gunOut = false; You.Place(Ibiza.DjAt, 0); upLast = Ibiza.DjAt; You.Mover = SetHold; Rig.Yaw = 0; Rig.Snap(); SetNext(); string line = set.Level == 1 ? "I need the toilet and a cry. Blue's playing, pink's yours. Hold them together till they lock. Then drop it." : set.Level == 2 ? "Oh good, you. They've been asking who that was." : "It's all yours. I'm going to stand out there with them."; if (residentDj != null) NpcLine(residentDj, line, 6); else Hud.Say(line, Hud.Gold, 6);
        }
        void SetNext() { var p = set; p.Track++; p.T = 0; p.Mix = 0; p.Ready = false; p.Off = UnityEngine.Random.value < 0.5f ? -0.85f : 0.85f; p.Drift = (UnityEngine.Random.value - 0.5f) * 0.5f; p.Kick = 1; }
        bool SetHold(Vector3 push, bool run, float dt) { var p = set; if (p == null) return false; if (Speed == 0) return true; dt = Mathf.Min(dt, 0.1f); if (!p.Ready) p.Off = Mathf.Clamp(p.Off + push.x * dt * (run ? 1.3f : 0.75f), -1.1f, 1.1f); return true; }
        void SetTick(Vector3 me, float dt)
        {
            var p = set; if (p == null) return; if (InCar || You.Mover != SetHold || Flat(me - Ibiza.DjAt).magnitude > 4) { SetEnd(); Toast("You walked out of the booth. The record ran into its own middle, and three thousand people heard it.", true); return; } if (Speed == 0) return; dt = Mathf.Min(dt, 0.1f);
            if (p.Wait > 0) { p.Wait -= dt; JobButton("speaker", null, 0, Hud.Gold); SetShow(p); return; } p.T += dt; p.Kick -= dt; if (p.Kick <= 0) { p.Kick = UnityEngine.Random.Range(0.8f, 1.8f); p.Drift = (UnityEngine.Random.value - 0.5f) * (0.5f + 0.25f * p.Level); }
            if (!p.Ready) { p.Off = Mathf.Clamp(p.Off + p.Drift * dt, -1.1f, 1.1f); float good = Mathf.InverseLerp(0.26f, 0.05f, Mathf.Abs(p.Off)); p.Mix = Mathf.Clamp01(p.Mix + (good > 0 ? good * 0.34f : -0.12f) * dt); if (p.Mix >= 1) { p.Ready = true; p.Off = 0; Sfx("ui_confirmation_002", 0.4f); Haptics.Hit(0.4f); } } SetShow(p);
            float left = 1 - p.T / p.Long; if (p.Ready) JobButton("fire", SetDrop, 1, Hud.Mint); else JobButton("speaker", null, p.Mix, left > 0.4f ? Hud.Gold : Hud.Coral);
            if (p.T >= p.Long) { p.Heat -= p.Ready ? 0.14f : 0.3f; Sfx("ui_error_004", 0.5f); Haptics.Hit(0.6f); Hud.Say(p.Ready ? "You waited so long they'd stopped waiting." : "Two horses down a staircase.", Hud.Coral, 2.5f); if (p.Heat <= 0) { SetEnd(); if (residentDj != null) NpcLine(residentDj, "Give me those. Go and dance somewhere it's dark.", 4); Save[Need.Fun] -= 3; return; } if (p.Track >= SetRun.Tracks) SetDone(); else { p.Wait = 1; SetNext(); } }
        }
        void SetShow(SetRun p) { if (p.Mine == null) return; float beat = Mathf.Abs(Mathf.Sin(Time.time * 6.7f)); p.Mine.localPosition = new Vector3(p.Off * 0.8f, 0, -0.02f); p.Mine.localRotation = Quaternion.Euler(0, 0, p.Off * 90 + Time.time * 30); p.Rings.transform.localScale = Vector3.one * (1 + beat * 0.06f + (p.Ready ? 0.25f * beat : 0)); }
        void SetDrop()
        {
            var p = set; if (p == null || !p.Ready || p.Wait > 0) return; p.Drops++; p.Heat = Mathf.Min(1, p.Heat + 0.18f); You.Look.Play("victory"); PlayClip(Resources.Load<AudioClip>("PocketPet/Holiday/cheer"), 0.35f + p.Heat * 0.4f); Haptics.Hit(1); Hud.Say(new[] { "There it goes.", "Hands. All of them.", "The ceiling's sweating.", "Somebody's crying. Good crying.", "That one they'll tell people about." }[Mathf.Min(4, p.Track - 1)], Hud.Mint, 2); if (p.Track >= SetRun.Tracks) SetDone(); else { p.Wait = 1.2f; SetNext(); }
        }
        void SetDone()
        {
            var p = set; SetEnd(); bool win = p.Drops >= 3, best = win && p.Level > Save.setBest, first = Save.setDay != Save.day; if (win) Save.setBest = Mathf.Max(Save.setBest, p.Level); Save.setDay = Save.day; int pay = first || best ? 600 * p.Drops * p.Level : 0; if (pay > 0) { Save.money += pay; Sfx("cash_rustle", 0.5f); } Save[Need.Fun] += 6 + p.Drops * 3; Save[Need.Social] += 8; Save[Need.Energy] -= 6; GainXp(Skill.Creativity, 8 + p.Drops * 5); Sfx("jingle_skill", 0.6f); if (residentDj != null) residentDj.Play("victory", true, true);
            Toast(p.Drops + " of " + SetRun.Tracks + " landed. " + (p.Drops >= 5 ? "Five thousand people forgot where they'd parked." : p.Drops >= 3 ? "Neus came back, listened, and went to get another drink." : "The bar did very well out of it.") + (pay > 0 ? " Your fee: $" + pay.ToString("N0") + "." : ""));
        }
        void SetEnd() { var p = set; set = null; if (p == null) return; if (p.Rings != null) Destroy(p.Rings); if (You.Mover == SetHold) { You.Mover = null; You.ResetAll(); You.Look.Play("idle"); } }

        // ---------- The drum circle ----------

        class DrumRun { public float T = -2.2f, Heat = 0.6f; public int Round, Next, Hit; public bool Mine; public float Pulse = 0.42f; public const int Rounds = 4; }
        /// What he plays, in half beats. Then it's your turn, and nobody counts you in.
        static readonly int[][] Asks = { new[] { 0, 2, 4, 6 }, new[] { 0, 2, 3, 4, 6 }, new[] { 0, 1, 2, 4, 6, 7 }, new[] { 0, 3, 4, 6, 7, 8, 10 } };
        void DrumGo() { if (drums != null) return; if (Speed == 0) SetSpeed(1); drums = new DrumRun { Pulse = Save.drumBest >= DrumRun.Rounds ? 0.3f : 0.36f }; You.Place(DrumSeat, 270); upLast = DrumSeat; Rig.Yaw = 270; Rig.Snap(); string line = Save.drumBest >= DrumRun.Rounds ? "The young one's back. Faster, then." : "I ask, you answer. Same words. Don't add any."; if (drummer != null) NpcLine(drummer, line, 4); else Hud.Say(line, Hud.Gold, 4); }
        void DrumHit()
        {
            var p = drums; if (p == null || !p.Mine) return; var ask = Asks[p.Round]; You.Look.Play("pickup"); Sfx("impactGeneric_light_002", 0.9f); Haptics.Hit(0.35f); if (p.Next >= ask.Length) return; float off = p.T - ask[p.Next] * p.Pulse; if (p.Next == 0 && p.T < 0.9f) { p.T = 0; off = 0; }
            if (Mathf.Abs(off) < 0.17f) { p.Hit++; p.Heat = Mathf.Min(1, p.Heat + 0.05f); } else { p.Heat -= 0.14f; Sfx("ui_error_004", 0.2f); } p.Next++;
        }
        void DrumTick(Vector3 me, float dt)
        {
            var p = drums; if (p == null || Speed == 0) return; if (InCar || Flat(me - DrumSeat).magnitude > 5) { drums = null; Toast("You left before the answer. They'll still be asking when you come back.", true); return; } p.T += Mathf.Min(dt, 0.1f); var ask = Asks[p.Round]; float end = (ask[ask.Length - 1] + 2) * p.Pulse;
            if (!p.Mine) { while (p.Next < ask.Length && p.T >= ask[p.Next] * p.Pulse) { p.Next++; Sfx("impactGeneric_light_002", 0.6f); if (drummer != null) drummer.Play("punch", true, false); } JobButton("bell", null, Mathf.Clamp01(p.T / end), Hud.Gold); if (p.T >= end) { p.Mine = true; p.T = -0.5f; p.Next = 0; } return; }
            // Your turn: the first beat is wherever you put it, the rest hangs from there.
            float to = p.Next < ask.Length ? ask[p.Next] * p.Pulse - p.T : 1; if (p.Next > 0 && p.Next < ask.Length && to < -0.17f) { p.Next++; p.Heat -= 0.12f; } if (p.Next == 0 && p.T > 2.4f) { p.Heat -= 0.2f; p.T = -0.5f; } JobButton("fire", DrumHit, p.Heat, p.Next == 0 || Mathf.Abs(to) < 0.13f ? Hud.Mint : Hud.Gold);
            if (p.Heat <= 0) { drums = null; if (drummer != null) NpcLine(drummer, "That was a lovely answer. To some other question.", 4); Sfx("ui_error_004", 0.4f); return; } if (p.Next < ask.Length || p.T < end) return; p.Round++; p.Mine = false; p.T = -0.6f; p.Next = 0; if (p.Round >= DrumRun.Rounds) DrumDone(); else Hud.Say(new[] { "Mm.", "Mm-hm.", "Ha!" }[Mathf.Min(2, p.Round - 1)], Hud.Gold, 1.2f);
        }
        void DrumDone()
        {
            var p = drums; drums = null; int all = 0; foreach (var a in Asks) all += a.Length; bool first = Save.drumDay != Save.day; Save.drumBest = Mathf.Max(Save.drumBest, DrumRun.Rounds); Save.drumDay = Save.day; int pay = first ? 20 * p.Hit : 0; if (pay > 0) { Save.money += pay; Sfx("cash_rustle", 0.3f); } Save[Need.Fun] += 12; Save[Need.Social] += 14; Save[Need.Energy] += 4; GainXp(Skill.Creativity, 24); Sfx("jingle_skill", 0.6f); if (drummer != null) { drummer.Play("victory", true, true); NpcLine(drummer, "There. Now you've said something.", 4); } Toast(p.Hit + " of " + all + " in the right place. The sun went down while you weren't looking." + (pay > 0 ? " Somebody put $" + pay + " in your shoe." : ""));
        }

        // ---------- The boat ----------

        class IbizaRun { public Transform Boat, Mark; public Vector3 At; public float V, Yaw = 250, T, Wash; public int Next; public bool Home; }
        /// Round the rock with it on your left hand, and home to the pier.
        static readonly Vector2[] Buoys = { new Vector2(-560, -260), new Vector2(-640, -540), new Vector2(-740, -700), new Vector2(-910, -640), new Vector2(-900, -440), new Vector2(-660, -180) }; const float BoatGoal = 150;
        void BoatGo()
        {
            var land = Abroad.Here; if (boat != null || land == null || !CanBuy(Save, 60)) return; Spend(60, "Diesel for a llaüt"); if (Speed == 0) SetSpeed(1); var go = new GameObject("My llaüt"); go.transform.SetParent(land.Root, false); var k = new Kit(); var wood = PocketPet.Look.Wood("#A8784A"); Town.EuroHull(k, Vector3.zero, Quaternion.identity, Shapes.Mat(Shapes.Hex("#F4F1E8"), 0.4f), wood, 7.4f, 2.6f, 0.9f, 0.5f, 0.3f); k.Box(Shapes.Mat(Shapes.Hex("#2E7AA8"), 0.4f), new Vector3(0, 0.98f, -1.9f), new Vector3(1.5f, 0.9f, 1.4f), Quaternion.identity, Vector2.one, true, true); foreach (int e in new[] { -1, 1 }) foreach (float z in new[] { -2.6f, 0.4f }) k.Tube(wood, new Vector3(e * 0.95f, 0.7f, z), new Vector3(e * 0.95f, 2.5f, z), 0.04f, 5); k.Box(Shapes.Mat(Shapes.Hex("#F4F1E8"), 0.05f), new Vector3(0, 2.54f, -1.1f), new Vector3(2.2f, 0.05f, 3.4f), Quaternion.identity, Vector2.one, true, true); k.Tube(wood, new Vector3(0, 0.9f, 2.2f), new Vector3(0, 3.4f, 2.2f), 0.05f, 5); k.Build(go.transform, "Boat");
            var mark = new GameObject("Buoy"); mark.transform.SetParent(land.Root, false); k = new Kit(); k.Cyl(Shapes.Mat(Shapes.Hex("#E0508A"), 0.4f), new Vector3(0, -0.6f, 0), 1.3f, 1.6f, 12); k.Cyl(Shapes.Mat(Shapes.Hex("#F4F1E8"), 0.4f), new Vector3(0, 1, 0), 1, 2.6f, 10, true, 0.5f, 0.12f); k.Dome(Shapes.Glow(Shapes.Hex("#FF4A8A")), new Vector3(0, 3.6f, 0), 0.4f, 0.7f, 10, 4); for (int i = 0; i < 24; i++) { float a = i * Mathf.PI / 12, b = a + Mathf.PI / 12; k.Tube(Shapes.Glow(Shapes.Hex("#FF4A8A")), new Vector3(Mathf.Cos(a) * 9, 0.3f, Mathf.Sin(a) * 9), new Vector3(Mathf.Cos(b) * 9, 0.3f, Mathf.Sin(b) * 9), 0.16f, 5, false); } k.Build(mark.transform, "Buoy", false);
            boat = new IbizaRun { Boat = go.transform, Mark = mark.transform, At = Ibiza.I3(-444, -1.1f, 60) }; You.ResetAll(); gunOut = false; You.Mover = BoatHold; You.Sitting = true; You.Look.Freeze("sitdown"); Rig.Yaw = 250; AirSounds.Under("splash", 0.4f); BoatMark(); BoatSeat(); Rig.Snap(); if (skipper != null) NpcLine(skipper, "Six buoys, rock on your right going down. If the compass starts spinning, that's normal. Don't look at it.", 5);
        }
        void BoatMark() { var b = boat; if (b == null) return; bool more = b.Next < Buoys.Length; if (b.Mark != null) { b.Mark.gameObject.SetActive(more); if (more) b.Mark.position = Ibiza.I3(Buoys[b.Next].x, -1.4f, Buoys[b.Next].y); } if (more) SetWaypoint(Ibiza.I3(Buoys[b.Next].x, 0, Buoys[b.Next].y), "Buoy " + (b.Next + 1), null); else SetWaypoint(Ibiza.PierAt(-440), "Moll de Ponent", null); }
        void BoatSeat() { var b = boat; float t = Time.time, fast = Mathf.Abs(b.V) / 17; b.Boat.SetPositionAndRotation(b.At + Vector3.up * (Mathf.Sin(t * 1.5f) * 0.09f + fast * 0.15f), Quaternion.Euler(-fast * 5 + Mathf.Sin(t * 1.3f) * 1.4f, b.Yaw, Mathf.Sin(t * 0.9f) * 2)); var at = b.Boat.position + b.Boat.rotation * new Vector3(0, 0.62f, -0.2f) + Vector3.up * Sim.SitLift; You.transform.SetPositionAndRotation(at, Quaternion.Euler(0, b.Yaw, 0)); upLast = at; }
        bool BoatHold(Vector3 push, bool run, float dt)
        {
            var b = boat; if (b == null) return false; if (Speed == 0) return true; dt = Mathf.Min(dt, 0.1f); float want = Mathf.Clamp01(push.magnitude), top = run ? 19 : 14; if (want > 0.1f) b.Yaw = Mathf.MoveTowardsAngle(b.Yaw, Mathf.Atan2(push.x, push.z) * Mathf.Rad2Deg, dt * (70 - 28 * b.V / 19)); b.V = Mathf.MoveTowards(b.V, want * top, dt * (want * top > b.V ? 5 : 3.4f)); var at = b.At + Quaternion.Euler(0, b.Yaw, 0) * Vector3.forward * b.V * dt; var o = Ibiza.I3(0, 0, 0); float x = at.x - o.x, z = at.z - o.z; bool hit = false;
            void Round(float cx, float cz, float rx, float rz) { float dx = (x - cx) / rx, dz = (z - cz) / rz, d = Mathf.Sqrt(dx * dx + dz * dz); if (d >= 1 || d < 0.001f) return; hit = true; x = cx + dx / d * rx; z = cz + dz / d * rz; } Round(Ibiza.VX, Ibiza.VZ, Ibiza.VedraFar, Ibiza.VedraFar * 0.86f); foreach (var (cx, cz, r) in Ibiza.Moored) Round(cx, cz, r, r); if (x > -442 && z > 48 && z < 72 && b.V > 5) b.V = Mathf.MoveTowards(b.V, 4, dt * 14);
            float px = Mathf.Clamp(x, -985, Mathf.Abs(z - 60) < 6 ? -440.6f : -418), pz = Mathf.Clamp(z, -875, 780); if (px != x || pz != z) hit = true; if (hit && b.V > 4) { CarSound.Any("thud"); Haptics.Hit(0.5f); b.V *= 0.35f; } b.At = o + new Vector3(px, -1.1f, pz); b.Wash -= dt * b.V; if (b.Wash < 0) { b.Wash = 26; AirSounds.Under("splash", 0.12f); } BoatSeat(); return true;
        }
        void BoatTick(float dt)
        {
            var b = boat; if (b == null) return; if (You.Mover != BoatHold || InCar) { BoatEnd(false); return; } BoatSeat(); if (Speed == 0) return; NyHum("tug", 0.12f + b.V * 0.016f); b.T += Mathf.Min(dt, 0.1f); Save[Need.Fun] += dt * 0.4f; var pier = Ibiza.PierAt(-441); if (b.Next < Buoys.Length && Flat(b.At - Ibiza.I3(Buoys[b.Next].x, 0, Buoys[b.Next].y)).magnitude < 13) { b.Next++; Sfx("ui_confirmation_002", 0.4f); Haptics.Hit(0.4f); if (b.Next == 3) Hud.Say("The compass went round twice and apologized.", Hud.Gold, 3); BoatMark(); }
            bool near = Flat(b.At - pier).magnitude < 14 && b.V < 7; if (near && b.Next >= Buoys.Length && !b.Home) { b.Home = true; BoatDone(); } JobButton("man-standing", near ? (Action)(() => BoatEnd(true)) : null, b.Next / (float)Buoys.Length, near ? Hud.Gold : b.T < BoatGoal ? Hud.Mint : Hud.Coral);
        }
        void BoatDone()
        {
            var b = boat; bool best = Save.vedraBest <= 0 || b.T < Save.vedraBest, first = Save.vedraDay != Save.day; if (best) Save.vedraBest = b.T; Save.vedraDay = Save.day; int pay = first ? b.T < BoatGoal ? 1500 : 500 : best ? 500 : 0; if (pay > 0) { Save.money += pay; Sfx("cash_rustle", 0.4f); } Save[Need.Fun] += 14; GainXp(Skill.Driving, 24); Sfx("jingle_skill", 0.6f); if (waypoint != null) ClearWaypoint(false, true); Toast("Round the rock and home in " + b.T.ToString("0") + " seconds" + (best ? ", your best." : ".") + (pay > 0 ? " En Toni had $" + pay.ToString("N0") + " of tourists waiting for a proper captain." : ""));
        }
        void BoatEnd(bool step) { var b = boat; boat = null; if (b == null) return; if (b.Boat != null) Destroy(b.Boat.gameObject); if (b.Mark != null) Destroy(b.Mark.gameObject); if (waypoint != null) ClearWaypoint(false, true); if (You.Mover == BoatHold) { You.Mover = null; You.ResetAll(); You.Look.Play("idle"); if (!InCar && Abroad.Here != null && Abroad.Here.Id == "ibiza") You.transform.position = upLast = BoatFoot; } if (step) AirSounds.Under("splash", 0.2f); }

        // ---------- Test pictures ----------

        IEnumerator IbizaShots(Func<string, Vector3, Vector3, float, float, IEnumerator> look, Action<string, bool> test, Func<string, float, IEnumerator> snap)
        {
            Vector3 W(float x, float y, float z) => Ibiza.I3(x, y, z); yield return look("dalt-vila", W(300, 1.7f, 376), W(512, 50, 60), 70, 18); yield return look("the-gate", W(344, 14, 52), W(384, 34, 144), 76, 11); yield return look("a-street-inside", W(430, 36.7f, 87), W(560, 38, 86), 74, 10); yield return look("the-beach", W(-330, 1.7f, -300), W(-420, 2, -180), 76, 13); yield return look("cafe-del-sol-sunset", W(-384, 1.7f, 110), W(-332, 4, 98), 78, 20.2f); yield return look("es-vedra", W(-396, 1.7f, -470), W(-780, 50, -560), 60, 19); yield return look("the-harbor-night", W(120, 1.7f, 374), W(80, 6, 640), 76, 22.5f); yield return look("salt-pans", W(-100, 2.4f, -600), W(-300, 1, -720), 76, 17); yield return look("maralta", W(-280, 1.7f, -199), W(-224, 7, -199), 80, 17.5f); yield return look("the-market", W(590, 1.7f, 500), W(640, 3, 540), 78, 12);
            IEnumerator Play(float seconds) { for (float t = 0; t < seconds; t += Time.deltaTime) yield return null; }
            IEnumerator Stand(Vector3 p, float yaw, Rooftops.Deck on = null) { You.ResetAll(); Rooftops.On = null; Rooftops.Aloft = false; if (on == null) You.Place(p, yaw); else { p.y = on.Y; You.transform.SetPositionAndRotation(p, Quaternion.Euler(0, yaw, 0)); Rooftops.On = on; Rooftops.Aloft = true; } upLast = You.transform.position; Rig.Yaw = yaw; Rig.Snap(); Abroad.Stream(p, true); yield return Play(0.6f); }
            Hud.Root.gameObject.SetActive(true); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Cam.fieldOfView = 60; SetSpeed(1); int money = Save.money; float minute = Save.minute; Save.minute = 23.5f * 60; Save.setBest = Save.drumBest = 0; Save.setDay = Save.drumDay = Save.vedraDay = -1; Save.vedraBest = 0; Save.money = Mathf.Max(Save.money, 500);
            // An hour in the booth.
            test("Somni's door is open", Town.Walkable(W(-57, 0, -370)) && Town.Walkable(W(-57, 0, -374)) && Town.Walkable(Ibiza.DjAt) && Town.Walkable(Ibiza.FloorAt)); yield return Stand(W(-57, 0, -384), 180); yield return snap("2530-somni", 0.3f); yield return Stand(Ibiza.DjAt, 0); test("Neus is in the booth", residentDj != null); SetGo(); test("the decks are yours", set != null && You.Mover == SetHold); for (int i = 0; i < SetRun.Tracks && set != null; i++) { set.Wait = 0; set.Off = 0; set.Mix = 0.999f; yield return Play(0.25f); if (i == 1) yield return snap("2531-two-records", 0.02f); if (set != null) { set.Ready = true; set.Wait = 0; SetDrop(); } } test("five of five", set == null && Save.setBest == 1 && (You.Mover == null || You.Mover == CoverMove));
            // The drum circle.
            Save.minute = 20 * 60; yield return Stand(DrumSeat, 270); test("the old man's at the fire", drummer != null && Town.Walkable(DrumSeat)); yield return snap("2532-the-drums", 0.1f); DrumGo(); test("he's asking", drums != null); for (int r = 0; r < DrumRun.Rounds && drums != null; r++) { drums.Mine = true; drums.T = 0; drums.Next = 0; foreach (int beat in Asks[r]) { if (drums == null) break; drums.T = beat * drums.Pulse; DrumHit(); } if (drums != null) drums.T = 99; for (int f = 0; f < 4 && drums != null && drums.Round == r; f++) yield return null; } test("you answered", drums == null && Save.drumBest == DrumRun.Rounds);
            // Round the rock.
            Save.minute = 18 * 60; yield return Stand(BoatFoot, 270); test("you can walk to the end of the pier", Town.Walkable(BoatFoot) && Town.Walkable(Ibiza.PierAt(-410)) && You.transform.position.y > -0.3f); yield return snap("2533-the-pier", 0.1f); BoatGo(); test("you're in the boat", boat != null && You.Mover == BoatHold); if (boat != null) { var was = boat.At; for (int i = 0; i < 30 && boat != null; i++) BoatHold(new Vector3(-0.8f, 0, -0.6f), true, 0.1f); test("she goes", boat != null && Flat(boat.At - was).magnitude > 15); yield return snap("2534-under-way", 0.05f); for (int i = 0; i < Buoys.Length && boat != null; i++) { boat.At = Ibiza.I3(Buoys[i].x, -1.1f, Buoys[i].y); boat.V = 2; yield return Play(0.3f); if (i == 1) { Rig.Yaw = 270; Rig.Snap(); yield return snap("2535-es-vedra-from-the-boat", 0.05f); } } test("six buoys", boat != null && boat.Next == Buoys.Length); if (boat != null) { boat.At = Ibiza.PierAt(-442) + Vector3.down * 1.15f; boat.V = 0; } yield return Play(0.4f); test("and home", Save.vedraBest > 0); BoatEnd(true); test("back on the pier", boat == null && Town.Walkable(You.transform.position)); }
            yield return Stand(W(586, 0, -90), 340, Ibiza.CastleTop); yield return snap("2536-from-the-castle", 0.1f); Save.money = money; Save.minute = minute; Save.setBest = Save.drumBest = 0; Save.setDay = Save.drumDay = Save.vedraDay = -1; Save.vedraBest = 0; Rooftops.On = null; Rooftops.Aloft = false; You.ResetAll();
        }
    }
}

using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Budapest's moving parts: sitting in the hot pools, the escape room, the fountain that plays, the guards of the crown, and
    /// Béla, who has beaten everybody at chess in the water since 1958 and has soda siphons to move at night. The places are in
    /// CityBudapest.cs and CityBudapestHills.cs; the funicular and the cog railway run in LifeParis.cs, the wheel in LifeLondon.cs.
    public partial class Life
    {
        const int BelaTalks = 2, BelaPay = 9000, Siphons = 12; int soakSeat = -1; float soakPush, soakSteamNext; Vector3 soakOff; readonly Dictionary<int, ParticleSystem> soakSteam = new Dictionary<int, ParticleSystem>();
        Avatar belaMan; readonly Avatar[] crownMen = new Avatar[2]; Transform jetRoot; readonly Transform[] jets = new Transform[33]; AudioSource jetMusic; SodaRun sodaRun;
        static Vector3 BelaAt => Budapest.W3(573, 0.03f, 4); static Vector3 CrateAt => Budapest.W3(536, 0, -56); static Vector3 KrumpliBar => Budapest.W3(24, 0, -183);
        bool BelaNight => Save.minute >= 20 * 60 || Save.minute < 5 * 60;

        void WireBudapest(Abroad.Land land)
        {
            var bela = SpotThing(land.Root, "bela", "Béla, chess in the water", new Aurelia.DoorSpot { Door = BelaAt, Stand = Budapest.W3(575.4f, 0, 4), Face = -90, Ok = true }, new Vector3(1.2f, 1.6f, 1.2f));
            bela.Add(new Act { Name = "Play him for a coffee", Minutes = 25, Main = Need.Social, Gain = 24, Also = new[] { (Need.Fun, 36f) }, Trains = Skill.Business, Xp = 16, Anim = "idle", OnDone = l => l.BelaTalk() });
            bela.Add(new Act { Name = "Carry soda for him", Minutes = 1, Anim = "idle", Blocked = s => s.bela < BelaTalks ? "He doesn't know you well enough" : !BelaNight ? "After eight in the evening" : s.belaDay == s.day ? "One a night" : sodaRun != null ? "You're on it" : null, OnDone = l => l.SodaStart() });
        }

        void BelaTalk()
        {
            Save.bela++; string line = Save.bela == 1 ? "Mate in four. Don't look so sad, I had a world champion in this water and he cried too." : Save.bela == BelaTalks ? "You came back to lose again. I like that. Come after eight. My brother-in-law's bar needs soda, and soda doesn't like the police." : new[] { "You moved the horse like a tourist.", "In winter the snow falls on the king and he doesn't mind.", "Two moves ago you were winning. Now you know how it feels to be a Hungarian." }[Save.bela % 3];
            if (belaMan != null) NpcLine(belaMan, line, 6); else Hud.Say(line, Hud.Gold, 5); if (Save.bela == BelaTalks) { Sfx("jingle_skill", 0.6f); Toast("Béla trusts you. His siphons travel at night."); }
        }

        void BudapestTick()
        {
            var land = Abroad.Here; if (land == null || land.Id != "budapest" || !land.Built || land.Root == null) { if (escOn || soakSteam.Count > 0 || jetRoot != null || belaMan != null || sodaRun != null || soakSeat >= 0 || crownMen[0] != null) BudapestGone(); return; }
            float dt = Time.deltaTime; var me = InCar ? MePos : You.transform.position; SoakTick(land, me, dt); EscapeTick(land, me, dt); JetTick(land, me); CrownTick(land, me); SodaTick(land, me, dt);
            float far = Flat(me - BelaAt).magnitude; if (belaMan == null && far < 90) { belaMan = Avatar.Spawn(land.Root, "Casual_Bald", 1, 0, 1, 1, "Béla"); belaMan.transform.SetPositionAndRotation(BelaAt + Vector3.up * Sim.SitLift, Quaternion.Euler(0, -90, 0)); belaMan.Freeze("sitdown"); } else if (belaMan != null && far > 120) Destroy(belaMan.gameObject);
        }

        void BudapestGone()
        {
            if (soakSeat >= 0) { soakSeat = -1; You.Mover = null; You.ResetAll(); } foreach (var s in soakSteam.Values) if (s != null) Destroy(s.gameObject); soakSteam.Clear(); if (jetRoot != null) Destroy(jetRoot.gameObject); jetRoot = null; if (belaMan != null) Destroy(belaMan.gameObject); foreach (var a in crownMen) if (a != null) Destroy(a.gameObject); SodaEnd(); escOn = false; escRoom = 0; escStep = 0; escPlate = -1; escDay = -1; escTime = 0; for (int i = 0; i < 3; i++) escLift[i] = 0;
        }

        // ---------- In the water ----------

        void SoakTick(Abroad.Land land, Vector3 me, float dt)
        {
            if (Time.time > soakSteamNext)
            {
                soakSteamNext = Time.time + 0.5f; for (int i = 0; i < Budapest.Pools.Count; i++)
                {
                    var (mid, x, z) = Budapest.Pools[i]; float far = Flat(mid - me).magnitude; bool has = soakSteam.TryGetValue(i, out var ps) && ps != null; if (has && far > 110) { Destroy(ps.gameObject); soakSteam.Remove(i); } if (has || far > 90) continue;
                    var on = new GameObject("Pool steam").transform; on.SetParent(land.Root, false); on.position = mid; ps = Steam(on); ps.transform.SetParent(land.Root, true); Destroy(on.gameObject); var m = ps.main; m.startLifetime = 4; m.startSize = new ParticleSystem.MinMaxCurve(1.4f, 3); m.maxParticles = 60; var em = ps.emission; em.rateOverTime = 13; var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(x * 1.8f, z * 1.8f, 0.1f); ps.Play(); soakSteam[i] = ps;
                }
            }
            if (soakSeat >= 0) { var s = Budapest.Soaks[soakSeat]; var p = s.at + Vector3.up * Sim.SitLift; You.transform.SetPositionAndRotation(p, Quaternion.Euler(0, s.yaw, 0)); upLast = p; if (Speed > 0) { Save[Need.Hygiene] += dt * 1.6f; Save[Need.Fun] += dt * 0.9f; Save[Need.Energy] += dt * 0.7f; } JobButton("man-standing", SoakRise, 0, Hud.Gold); return; }
            if (InCar || Hud.Busy || ScoreOn || sodaRun != null && sodaRun.Left > 0 && sodaRun.Taken) return; for (int i = 0; i < Budapest.Soaks.Count; i++) { var s = Budapest.Soaks[i]; if (Flat(s.off - me).magnitude > 1.6f || Mathf.Abs(me.y - s.off.y) > 1) continue; int n = i; JobButton("chair", () => SoakSit(n), 0, Hud.Gold); return; }
        }

        void SoakSit(int n)
        {
            if (Speed == 0) SetSpeed(1); You.ResetAll(); gunOut = false; soakSeat = n; soakPush = 0; soakOff = Budapest.Soaks[n].off; Rooftops.On = null; You.Mover = SoakHold; You.Sitting = true; You.Look.Freeze("sitdown"); AirSounds.Under("splash", 0.4f); Rig.Yaw = Budapest.Soaks[n].yaw; if (Save.First("soak")) Hud.Say("Thirty-eight degrees, straight out of the ground. Nobody here has looked at a clock since Tuesday.", Hud.Gold, 5);
        }

        bool SoakHold(Vector3 push, bool run, float dt) { soakPush = push.magnitude > 0.4f ? soakPush + dt : 0; if (soakPush > 0.35f) SoakRise(); return soakSeat >= 0; }
        void SoakRise() { if (soakSeat < 0) return; soakSeat = -1; You.Mover = null; You.ResetAll(); You.Look.Play("idle"); You.transform.position = upLast = soakOff; AirSounds.Under("splash", 0.25f); }

        // ---------- The escape room ----------

        bool escOn; int escRoom, escStep, escPlate = -1, escDay = -1, escShown; float escTime, escSince; readonly float[] escLift = new float[3]; readonly int[] escCandles = new int[5], escHours = new int[4], escTune = new int[5];

        /// A new riddle every day: which candle is shortest, what the four clocks say, which tune the lamps play.
        void EscapeDeal()
        {
            escDay = Save.day; var d = new System.Random(Save.day * 31 + 7); for (int i = 0; i < 5; i++) escCandles[i] = i; for (int i = 4; i > 0; i--) { int j = d.Next(i + 1); (escCandles[i], escCandles[j]) = (escCandles[j], escCandles[i]); } for (int i = 0; i < 4; i++) do escHours[i] = d.Next(6) + 1; while (i > 0 && escHours[i] == escHours[i - 1]); for (int i = 0; i < 5; i++) do escTune[i] = d.Next(4); while (i > 0 && escTune[i] == escTune[i - 1]);
            for (int i = 0; i < 5; i++) Budapest.Candles[escCandles[i]].localScale = new Vector3(1, 0.22f + i * 0.17f, 1); for (int i = 0; i < 4; i++) Budapest.Hands[i].localRotation = Quaternion.Euler(0, 0, -escHours[i] * 30);
        }
        int EscapeWant => escRoom == 0 ? escCandles[escStep] : escRoom == 1 ? 4 + escHours[escStep] : 11 + escTune[escStep];
        int EscapeLong => escRoom == 1 ? 4 : 5;

        void EscapeTick(Abroad.Land land, Vector3 me, float dt)
        {
            if (Budapest.EscDoors[0] == null || Budapest.Plates[0] == null || Budapest.Candles[0] == null) return; float u = me.x - Budapest.OX - Budapest.EscX, v = me.z - Budapest.OZ - Budapest.EscZ; if (Mathf.Abs(u) > 60 || v < -60 || v > 90) return; if (escDay != Save.day && !escOn) EscapeDeal();
            bool inside = !InCar && me.y < 2 && Mathf.Abs(u) < 6.6f && v > 0.7f && v < 25.4f; if (inside && !escOn && v < Budapest.EscWall[0]) { escOn = true; escRoom = escStep = 0; escTime = escSince = 0; escPlate = -1; Hud.Say("Room 13. Five candles, five plates. The short ones have burned the longest.", Hud.Gold, 4); }
            else if (!inside && escOn && (v < 0.2f || v > 26.4f || Mathf.Abs(u) > 7.4f))
            {
                escOn = false; Budapest.Bulbs[escShown].gameObject.SetActive(false); if (escRoom == 3 && v > 25) { int took = Mathf.Max(1, Mathf.RoundToInt(escTime)); bool best = Save.escapeBest == 0 || took < Save.escapeBest; if (best) Save.escapeBest = took; Save[Need.Fun] += best ? 30 : 12; Sfx(best ? "jingle_skill" : "ui_confirmation_002", 0.6f); Hud.Say("Out in " + took + " seconds" + (best ? ". Your best." : ". Your best is " + Save.escapeBest + "."), Hud.Gold, 4); } escRoom = 0; escStep = 0;
            }
            for (int d = 0; d < 3; d++)
            {
                float want = escOn && escRoom > d ? 1 : 0; if (escLift[d] == want) continue; escLift[d] = Mathf.MoveTowards(escLift[d], want, dt / 1.3f); AirSounds.Ride("lift", escLift[d] == want ? 0 : 0.3f); var door = Budapest.EscDoors[d]; var at = door.position; at.y = land.Root.position.y + escLift[d] * 2.7f; door.position = at; var shut = Budapest.EscShut(d); for (int i = 0; i < land.Solids.Count; i++) if (land.Solids[i] == shut) { land.Tall[i] = escLift[d] > 0.7f ? new Vector2(1e6f, 1e6f + 1) : new Vector2(-5, 8); break; }
            }
            if (!escOn || !inside) return; escTime += dt; escSince += dt; if (escRoom < 3) JobButton("stopwatch", null, Save.escapeBest > 0 ? Mathf.Clamp01(escTime / Save.escapeBest) : escTime % 60 / 60, Save.escapeBest > 0 && escTime > Save.escapeBest ? Hud.Coral : Hud.Gold);
            // The lamps play it when you walk in, and again whenever you've stood still too long.
            if (escRoom == 2) { bool there = v > Budapest.EscWall[1]; if (!there) escSince = 0; float t = escSince % 9 - 0.6f; int n = Mathf.FloorToInt(t / 0.75f); bool lit = there && escStep == 0 && t >= 0 && n < 5 && t - n * 0.75f < 0.5f; for (int i = 0; i < 4; i++) { bool on = lit && escTune[n] == i; if (Budapest.Bulbs[i].gameObject.activeSelf != on) { Budapest.Bulbs[i].gameObject.SetActive(on); if (on) { escShown = i; Sfx("ui_confirmation_002", 0.3f); } } } }
            int now = -1; for (int i = 0; i < 15; i++) { var p = Budapest.PlateAt(i); bool down = Mathf.Abs(me.x - p.x) < 0.6f && Mathf.Abs(me.z - p.z) < 0.6f; if (down) now = i; var pl = Budapest.Plates[i]; var q = p; if (down) q.y -= 0.04f; pl.position = Vector3.MoveTowards(pl.position, q, dt * 0.4f); }
            if (now == escPlate) return; escPlate = now; if (now < 0 || escRoom > 2 || (now < 5 ? 0 : now < 11 ? 1 : 2) != escRoom) return; escSince = 0; Sfx("impactGeneric_light_002", 0.5f); if (now != EscapeWant) { bool again = escStep > 0; escStep = 0; if (now != EscapeWant) { Sfx("ui_error_004", again ? 0.5f : 0.3f); return; } }
            escStep++; Sfx("ui_confirmation_002", 0.35f + escStep * 0.06f); if (escStep < EscapeLong) return; escStep = 0; escRoom++; escSince = 0; Sfx("lock_open", 0.8f); Hud.Say(escRoom == 1 ? "Four clocks, and none of them right. Read them in order." : escRoom == 2 ? "Watch the lamps. Then play it back with your feet." : "The last bolt. Out!", Hud.Gold, 4);
        }

        // ---------- The fountain on the island ----------

        /// Every hour on the hour it plays a waltz, and thirty-two jets dance to it; in between they only murmur.
        void JetTick(Abroad.Land land, Vector3 me)
        {
            float far = Flat(me - Budapest.Jets).magnitude; if (far > 190) { if (jetRoot != null) { Destroy(jetRoot.gameObject); jetRoot = null; } return; }
            if (jetRoot == null)
            {
                jetRoot = new GameObject("Jets").transform; jetRoot.SetParent(land.Root, false); jetRoot.position = Budapest.Jets; var spray = Shapes.Glow(Shapes.Hex("#CFE6F0") * 0.75f); for (int i = 0; i < jets.Length; i++) { bool mid = i == 32, inner = i >= 20; float r = mid ? 0 : inner ? 5 : 10.6f, a = inner ? (i - 20) * Mathf.PI / 6 : i * Mathf.PI / 10; var j = new GameObject("Jet").transform; j.SetParent(jetRoot, false); j.localPosition = new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r); if (!mid) j.localRotation = Quaternion.LookRotation(new Vector3(-Mathf.Cos(a), 0, -Mathf.Sin(a))) * Quaternion.Euler(inner ? 0 : 16, 0, 0); var k = new Kit(); k.Cyl(spray, Vector3.zero, mid ? 0.2f : 0.09f, 0.8f, 6, false, 0.5f, mid ? 0.13f : 0.06f); k.Dome(spray, Vector3.up * 0.76f, mid ? 0.34f : 0.17f, 0.24f, 6, 3); k.Build(j, "Water", false, true); jets[i] = j; }
                jetMusic = jetRoot.gameObject.AddComponent<AudioSource>(); jetMusic.clip = Resources.Load<AudioClip>("PocketPet/Radio/waltz"); jetMusic.loop = true; jetMusic.spatialBlend = 1; jetMusic.minDistance = 14; jetMusic.maxDistance = 120; jetMusic.rolloffMode = AudioRolloffMode.Linear; jetMusic.volume = 0; jetMusic.playOnAwake = false;
            }
            int minute = (int)Save.minute; bool show = minute >= 10 * 60 && minute < 23 * 60 && minute % 60 < 35; jetMusic.volume = Mathf.MoveTowards(jetMusic.volume, show && Speed > 0 ? 0.6f : 0, Time.deltaTime * 0.5f); if (jetMusic.volume > 0 && !jetMusic.isPlaying && jetMusic.clip != null) jetMusic.Play(); else if (jetMusic.volume <= 0 && jetMusic.isPlaying) jetMusic.Pause();
            float t = Time.time * 3.1f; for (int i = 0; i < jets.Length; i++) { bool mid = i == 32, inner = i >= 20; float beat = Mathf.Max(0, Mathf.Sin(t)), three = Mathf.Max(0, Mathf.Sin(t * 2 + 1)), h = !show ? 0.7f + 0.08f * Mathf.Sin(t + i) : mid ? 6 + 5 * beat : inner ? 2.4f + 3 * (i % 2 == 0 ? beat : three) : 1.6f + 2.6f * (0.5f + 0.5f * Mathf.Sin(t * 0.5f + i * Mathf.PI / 5)); var s = jets[i].localScale; s.y = Mathf.Lerp(s.y, h, Time.deltaTime * 5); jets[i].localScale = s; }
            if (show && far < 26 && jetMusic.volume > 0.5f && Save.First("jets")) { Save[Need.Fun] += 20; Hud.Say("Grandmothers hum along. Two of them dance.", Hud.Gold, 4); }
        }

        // ---------- The crown ----------

        /// Two men with sabers beside a crown whose cross has been crooked for four hundred years. On the hour they change places.
        void CrownTick(Abroad.Land land, Vector3 me)
        {
            float far = Flat(me - Budapest.Crown).magnitude; if (far > 110) { for (int i = 0; i < 2; i++) if (crownMen[i] != null) { Destroy(crownMen[i].gameObject); crownMen[i] = null; } return; }
            for (int i = 0; i < 2; i++)
            {
                if (crownMen[i] == null) { if (far > 80) return; crownMen[i] = Avatar.Spawn(land.Root, "Suit_Male", 1, 1 + i, 7, 7, "Crown guard"); crownMen[i].transform.SetPositionAndRotation(i == 0 ? Budapest.GuardA : Budapest.GuardB, Quaternion.Euler(0, 90, 0)); crownMen[i].Play("idle", false, true); }
                int hour = (int)Save.minute / 60; float into = Save.minute % 60 / 8f; bool odd = hour % 2 == 1; Vector3 a = Budapest.GuardA, b = Budapest.GuardB; Vector3 to = (i == 0) != odd ? a : b, from = (i == 0) != odd ? b : a; var body = crownMen[i].transform; bool walking = into < 1; Vector3 at = walking ? Vector3.Lerp(from, to, into) + Vector3.right * (Mathf.Sin(into * Mathf.PI) * (i == 0 ? 1.6f : 0.5f)) : to; var step = Flat(at - body.position); body.position = at; crownMen[i].Play(walking && Speed > 0 ? "walk" : "idle", false); body.rotation = Quaternion.Slerp(body.rotation, walking && step.magnitude > 0.0005f ? Quaternion.LookRotation(step) : Quaternion.Euler(0, 90, 0), Time.deltaTime * 7);
            }
            if (far < 12 && Save.First("crown")) Hud.Say("The cross is crooked. Everybody knows, nobody would dare to fix it.", Hud.Gold, 5);
        }

        // ---------- Soda for the ruin bar ----------

        class SodaRun { public Transform Crate; public bool Taken; public int Left = Siphons; public float Press, Pace; public Vector3 Last, Speed; public Vector3 Fast; }

        Transform SodaCrate(Transform on)
        {
            var go = new GameObject("Siphons").transform; go.SetParent(on, false); var k = new Kit(); var plank = PocketPet.Look.Wood("#A8743C"); var glassy = Shapes.Mat(Shapes.Hex("#7EC0D8"), 0.9f); var tin = Shapes.Mat(Shapes.Hex("#C9CED2"), 0.7f); k.Box(plank, new Vector3(0, 0.02f, 0), new Vector3(0.62f, 0.03f, 0.46f), 0, 1, true, true); foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 2; i++) { k.Box(plank, new Vector3(0, 0.08f + i * 0.11f, e * 0.225f), new Vector3(0.62f, 0.08f, 0.02f), 0, 1, true, true); k.Box(plank, new Vector3(e * 0.3f, 0.08f + i * 0.11f, 0), new Vector3(0.02f, 0.08f, 0.44f), 0, 1, true, true); }
            for (int i = 0; i < Siphons; i++) { var p = new Vector3(-0.21f + i % 4 * 0.14f, 0.04f, -0.14f + i / 4 * 0.14f); k.Cyl(glassy, p, 0.055f, 0.24f, 8); k.Dome(glassy, p + Vector3.up * 0.24f, 0.055f, 0.06f, 8, 3); k.Cyl(tin, p + Vector3.up * 0.29f, 0.02f, 0.07f, 6); k.Tube(tin, p + Vector3.up * 0.35f, p + new Vector3(0, 0.32f, -0.07f), 0.01f, 4); } k.Build(go, "Crate", false, true); return go;
        }

        void SodaStart()
        {
            if (sodaRun != null || Abroad.Here == null) return; Save.belaDay = Save.day; var c = SodaCrate(Abroad.Here.Root); c.position = CrateAt; sodaRun = new SodaRun { Crate = c }; SetWaypoint(CrateAt, "Soda siphons"); string line = "Twelve siphons by the front door. Full pressure. Walk like you carry a sleeping child, because they are worse than a child."; if (belaMan != null) NpcLine(belaMan, line, 7); else Hud.Say(line, Hud.Gold, 6);
        }

        void SodaEnd() { if (sodaRun == null) return; if (sodaRun.Crate != null) Destroy(sodaRun.Crate.gameObject); sodaRun = null; }

        void SodaTick(Abroad.Land land, Vector3 me, float dt)
        {
            var r = sodaRun; if (r == null || dt <= 0) return; if (!BelaNight) { Hud.Say("Morning. The bar went dry and Béla sighed all the way through breakfast.", Hud.Coral, 3); SodaEnd(); return; }
            if (!r.Taken) { if (InCar || Hud.Busy || Flat(me - CrateAt).magnitude > 2 || me.y > 3) return; JobButton("package", () => { var q = sodaRun; if (q == null || q.Taken) return; q.Taken = true; q.Last = You.transform.position; You.Look.Play("pickup"); Sfx("cloth1", 0.5f); SetWaypoint(KrumpliBar, "Krumpli Kert"); }, 0, Hud.Gold); return; }
            // Shaking is what they hate: running, jumping, hard braking, corners.
            var v = (me - r.Last) / dt; r.Last = me; if (v.magnitude > 90) v = r.Speed; var smooth = Vector3.Lerp(r.Speed, v, 1 - Mathf.Exp(-dt * 6)); float shake = InCar ? Mathf.Max(0, (smooth - r.Speed).magnitude / dt - 5) * 0.03f : Mathf.Max(0, smooth.magnitude - 2.6f) * 0.035f + (Mathf.Abs(smooth.y) > 2.5f ? 0.25f : 0); r.Speed = smooth; r.Press = Mathf.Max(0, r.Press + dt * (Mathf.Min(shake, 0.9f) - 0.035f));
            r.Crate.gameObject.SetActive(!InCar); if (!InCar) { r.Crate.position = You.transform.position + You.transform.forward * 0.42f + Vector3.up * 0.95f; r.Crate.rotation = You.transform.rotation * Quaternion.Euler(r.Press * 5 * Mathf.Sin(Time.time * 31), 0, r.Press * 5 * Mathf.Sin(Time.time * 27)); }
            JobButton("package", null, Mathf.Clamp01(r.Press), r.Press > 0.65f ? Hud.Coral : Hud.Gold); if (r.Press >= 1) { r.Press = 0.45f; r.Left -= 3; AirSounds.Under("splash", 0.7f); Sfx("impactGeneric_light_002", 0.8f); Hud.Say(r.Left > 0 ? "Bang. Three siphons gone, and your shirt with them. " + r.Left + " left." : "The last three go off together. No soda for anyone.", Hud.Coral, 3.5f); if (r.Left <= 0) { SodaEnd(); return; } }
            if (InCar || Hud.Busy || Flat(me - KrumpliBar).magnitude > 3 || me.y > 3) return; JobButton("package", () => { var q = sodaRun; if (q == null) return; int left = q.Left; SodaEnd(); int pay = Fence(BelaPay * left / Siphons); Save.dirty += pay; Save[Need.Fun] += 10; Sfx("cash_rustle", 0.7f); You.Look.Play("pickup"); Toast(left + " siphons on the bar, and nobody asks what's under the ice. $" + pay.ToString("N0") + " in dirty cash."); }, 0, Hud.Gold);
        }

        // ---------- The tour ----------

        IEnumerator BudapestShots(Func<string, Vector3, Vector3, float, float, IEnumerator> look, Action<string, bool> test, Func<string, float, IEnumerator> snap)
        {
            Vector3 W(float x, float y, float z) => Budapest.W3(x, y, z); yield return look("parliament-night", W(-352, 1.7f, 150), W(-150, 30, 169), 66, 21); yield return look("bridge-night", W(-206, 1.7f, -60), W(-420, 40, -90), 62, 21); yield return look("matthias-inside", W(-664, Budapest.Castle + 1.7f, 92), W(-630, Budapest.Castle + 6, 92), 84, 12); yield return look("bath-inside", W(-434, 1.7f, -155), W(-434, 4.6f, -142), 88, 12); yield return look("gellert-inside", W(-404, 1.7f, -270), W(-450, 4.5f, -270), 84, 12); yield return look("szechenyi", W(515, 1.7f, 25), W(536, 5, -30), 80, 17); yield return look("ruin-bar", W(24, 1.7f, -186), W(24, 3, -160), 84, 22);
            IEnumerator Play(float seconds) { for (float t = 0; t < seconds; t += Time.deltaTime) yield return null; } IEnumerator Until(Func<bool> done, float limit) { for (float t = 0; t < limit && !done(); t += Time.deltaTime) yield return null; } IEnumerator Stand(Vector3 p, float yaw) { You.ResetAll(); Rooftops.On = null; Rooftops.Aloft = false; You.Place(p, yaw); upLast = p; Rig.Yaw = yaw; Rig.Snap(); Abroad.Stream(p, true); yield return Play(0.6f); } IEnumerator Go(Vector3 to) { for (float t = 0; t < 12 && Flat(to - You.transform.position).magnitude > 0.05f; t += Time.deltaTime) { var p = Vector3.MoveTowards(You.transform.position, new Vector3(to.x, You.transform.position.y, to.z), 3 * Time.deltaTime); You.transform.position = upLast = p; yield return null; } }
            Hud.Root.gameObject.SetActive(true); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Cam.fieldOfView = 60; SetSpeed(1); Save.minute = 11 * 60; test("four places to sit in the water", Budapest.Soaks.Count >= 6); for (int i = 0; i < Budapest.Soaks.Count; i++) test("pool seat " + i + " can be reached", Town.Walkable(Budapest.Soaks[i].off));
            if (Budapest.Soaks.Count > 0) { int n = Budapest.Soaks.Count - 1; yield return Stand(Budapest.Soaks[n].off, 0); float clean = Save[Need.Hygiene] = 40; SoakSit(n); yield return Play(3); test("sitting in the hot water", soakSeat == n && You.Sitting); test("it gets you clean", Save[Need.Hygiene] > clean); yield return snap("2420-in-the-water", 0.1f); SoakRise(); yield return Play(0.3f); test("up again", soakSeat < 0 && You.Mover != SoakHold && Town.Walkable(You.transform.position)); }
            // The escape room, played right through the way you'd have to.
            Save.escapeBest = 0; yield return Stand(W(Budapest.EscX, 0, Budapest.EscZ - 3), 0); yield return Go(W(Budapest.EscX, 0, Budapest.EscZ + 2.4f)); yield return Play(0.3f); test("the escape room starts", escOn); yield return snap("2421-five-candles", 0.1f); test("the first door is shut", !Town.Walkable(W(Budapest.EscX, 0, Budapest.EscZ + Budapest.EscWall[0]))); { float lane = 2.4f; for (int room = 0; room < 3 && escOn; room++) { int steps = room == 1 ? 4 : 5; if (room > 0) { yield return Go(W(Budapest.EscX, 0, Budapest.EscZ + lane)); yield return Play(0.2f); yield return snap(room == 1 ? "2422-four-clocks" : "2423-the-lamps", room == 2 ? 1 : 0.1f); } for (int i = 0; i < steps && escRoom == room; i++) { var p = Budapest.PlateAt(EscapeWant); yield return Go(new Vector3(p.x, 0, Budapest.OZ + Budapest.EscZ + lane)); yield return Go(p); yield return Play(0.1f); yield return Go(new Vector3(p.x, 0, Budapest.OZ + Budapest.EscZ + lane)); } test("room " + (room + 1) + " solved", escRoom == room + 1); yield return Play(1.5f); float gap = Budapest.EscX - 0.05f; yield return Go(W(gap, 0, Budapest.EscZ + lane)); test("door " + (room + 1) + " is open", Town.Walkable(W(Budapest.EscX, 0, Budapest.EscZ + Budapest.EscWall[room]))); lane = Budapest.EscWall[room] + 2; } yield return Go(W(Budapest.EscX, 0, Budapest.EscZ + 28)); yield return Play(0.3f); test("out, with a time", !escOn && Save.escapeBest > 0); yield return Play(2); test("and it shuts behind you", !Town.Walkable(W(Budapest.EscX, 0, Budapest.EscZ + Budapest.EscWall[2]))); }
            Save.minute = 20 * 60 + 2; yield return Stand(W(-284, 0, 460), 0); yield return Play(4); test("the fountain plays", jetRoot != null && jetMusic.volume > 0.3f && jets[32].localScale.y > 3); yield return snap("2424-the-fountain", 0.1f);
            yield return Stand(W(-158, 0, 169), -90); yield return Play(1); test("two guards by the crown", crownMen[0] != null && crownMen[1] != null); yield return snap("2425-the-crown", 0.1f);
            Save.bela = BelaTalks; Save.belaDay = -1; Save.minute = 21 * 60; yield return Stand(W(575.6f, 0, 4), -90); yield return Play(0.5f); test("Béla is in the water", belaMan != null); yield return snap("2426-bela", 0.1f); int cash = Save.dirty; SodaStart(); test("a crate to fetch", sodaRun != null); if (sodaRun == null) yield break; test("the crate can be reached", Town.Walkable(CrateAt)); test("the bar can be reached", Town.Walkable(KrumpliBar)); yield return Stand(CrateAt, 0); sodaRun.Taken = true; sodaRun.Last = You.transform.position; yield return Play(0.5f); float still = sodaRun.Press; for (float t = 0; t < 2.5f; t += Time.deltaTime) { You.transform.position = upLast = You.transform.position + Vector3.right * 6 * Time.deltaTime; yield return null; } test("running shakes them", sodaRun != null && sodaRun.Press > still + 0.05f); yield return snap("2427-siphons", 0.05f); yield return Stand(KrumpliBar, 0); if (sodaRun != null) sodaRun.Press = 0; yield return snap("2428-the-bar", 0.2f); SodaEnd(); Save.dirty = cash; You.ResetAll();
        }
    }
}

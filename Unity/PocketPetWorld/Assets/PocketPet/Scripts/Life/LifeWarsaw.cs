using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Warsaw's moving parts: six dead neon signs on the roofs and the woman who wants them back, the last tram of the night with you at
    /// the handle, five benches that play Chopin, a pianist on Sundays, and the two soldiers who never leave the tomb. The places are in
    /// CityWarsaw.cs and CityWarsawEast.cs.
    public partial class Life
    {
        const int NeonPay = 2200, NeonLast = 20000, TramPay = 1100; Avatar halina, pianist; readonly Avatar[] tombMen = new Avatar[2]; readonly Transform[] neonRoot = new Transform[6]; readonly GameObject[] signLit = new GameObject[18], signDark = new GameObject[18]; int signOn = -1, neonStage; float neonSweep, neonFlash;
        AudioSource chopinBox; int chopinAt = -1; TramRun nightTram; Avatar tramWoman; static Vector3 JadziaAt => Warsaw.W3(-208, 0.03f, 65.4f);
        bool TramNight => Save.minute >= 21 * 60 || Save.minute < 4 * 60; bool HalinaIn => Save.minute >= 9 * 60 && Save.minute < 23 * 60; static readonly string[] NeonArt = { "The volleyball girl", "The cat", "The cocktail", "The stork", "The book", "The coffee pot" };
        int NeonsLit { get { int n = 0; for (int i = 0; i < 6; i++) if ((Save.neons >> i & 1) != 0) n++; return n; } }

        void WireWarsaw(Abroad.Land land)
        {
            var h = SpotThing(land.Root, "halina", "Pani Halina, neon doctor", new Aurelia.DoorSpot { Door = Warsaw.HalinaAt, Stand = Warsaw.W3(420, 0, -300.6f), Face = 0, Ok = true }, new Vector3(1.2f, 2, 1));
            h.Add(new Act { Name = "Talk about the signs", Minutes = 10, Main = Need.Social, Gain = 20, Also = new[] { (Need.Fun, 10f) }, Trains = Skill.Mechanic, Xp = 10, Anim = "idle", Blocked = s => HalinaIn ? null : "She's asleep over the shop", OnDone = l => l.HalinaTalk() });
            var j = SpotThing(land.Root, "jadzia", "Pani Jadzia, tram depot", new Aurelia.DoorSpot { Door = JadziaAt, Stand = Warsaw.W3(-208, 0, 66.8f), Face = 180, Ok = true }, new Vector3(1.2f, 2, 1));
            j.Add(new Act { Name = "Drive the last 22", Minutes = 1, Trains = Skill.Driving, Xp = 6, Anim = "idle", Blocked = s => !TramNight ? "After nine in the evening" : s.tramDay == s.day ? "One a night" : nightTram != null ? "You're driving it" : null, OnDone = l => l.TramStart() });
        }

        void WarsawTick()
        {
            var land = Abroad.Here; if (land == null || land.Id != "warsaw" || !land.Built || land.Root == null) { if (halina != null || pianist != null || tombMen[0] != null || neonRoot[0] != null || nightTram != null || tramWoman != null || chopinBox != null) WarsawGone(); return; }
            float dt = Time.deltaTime; var me = InCar ? MePos : You.transform.position; NeonTick(land, me, dt); ChopinTick(land, me); TombTick(land, me); TramTick(land, me, dt);
            Stand(ref halina, HalinaIn, Warsaw.HalinaAt, 180, "Casual3_Female", 1, 3, 4, 7, "Pani Halina"); Stand(ref tramWoman, TramNight && nightTram == null, JadziaAt, 0, "Casual2_Female", 1, 5, 6, 7, "Pani Jadzia");
            void Stand(ref Avatar a, bool here, Vector3 at, float yaw, string model, int skin, int hair, int top, int bottom, string name) { float far = Flat(me - at).magnitude; if (a == null && here && far < 90) { a = Avatar.Spawn(land.Root, model, skin, hair, top, bottom, name); a.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); a.Play("idle", false, true); } else if (a != null && (!here || far > 120)) Destroy(a.gameObject); }
        }

        void WarsawGone()
        {
            foreach (var a in new[] { halina, pianist, tramWoman, tombMen[0], tombMen[1] }) if (a != null) Destroy(a.gameObject); for (int i = 0; i < 6; i++) { if (neonRoot[i] != null) Destroy(neonRoot[i].gameObject); neonRoot[i] = null; } signOn = -1; if (chopinBox != null) Destroy(chopinBox.gameObject); chopinBox = null; chopinAt = -1; TramEnd(true);
        }

        // ---------- The neons ----------

        void HalinaTalk()
        {
            Save.neonTalks++; int lit = NeonsLit; string line = Save.neonTalks == 1 ? "In sixty-two this city had more neon than Paris. Six of mine are still up there, dead. I'm eighty-one. Ladders and I don't speak anymore. You climb, I pay." : lit == 6 ? "I walked home the long way last night. All six. I had to sit down." : new[] { "Three taps: gas, glass, spark. Tap when the ring comes round to the top, or it bites.", "The stork sits on the old town wall side, by the river road. The cat's in Praga, where else would a cat be.", "Every roof has a ladder. In this country somebody always has to fix something." }[Save.neonTalks % 3];
            if (halina != null) NpcLine(halina, line, 7); else Hud.Say(line, Hud.Gold, 6); if (Save.neonTalks == 1) Toast("Six dead signs on the roofs. Each one is $" + NeonPay.ToString("N0") + "."); int next = NextNeon(You.transform.position); if (next >= 0) SetWaypoint(Warsaw.Neons[next].fix, NeonArt[next]);
        }
        int NextNeon(Vector3 me) { int best = -1; float near = 1e9f; for (int i = 0; i < 6; i++) { if ((Save.neons >> i & 1) != 0) continue; float f = Flat(Warsaw.Neons[i].fix - me).magnitude; if (f < near) { near = f; best = i; } } return best; }

        void NeonShow(int i)
        {
            bool done = (Save.neons >> i & 1) != 0; for (int p = 0; p < 3; p++) { bool on = done || signOn == i && neonStage > p; if (done && neonFlash > 0 && signOn == i) on = Mathf.PerlinNoise(Time.time * 14, p * 9) > neonFlash * 0.45f; int n = i * 3 + p; if (signLit[n].activeSelf != on) { signLit[n].SetActive(on); signDark[n].SetActive(!on); } }
        }

        void NeonTick(Abroad.Land land, Vector3 me, float dt)
        {
            for (int i = 0; i < 6; i++)
            {
                var s = Warsaw.Neons[i]; if (neonRoot[i] != null) continue; var root = new GameObject(s.name).transform; root.SetParent(land.Root, false); root.SetPositionAndRotation(s.at, Quaternion.Euler(0, s.yaw, 0)); neonRoot[i] = root; var dull = Shapes.Mat(Shapes.Hex("#8E8E8A"), 0.7f); string[] hue = { "#FF4A5A", "#4AE0F0", "#FFD24A", "#7AF08A", "#FF8ADA", "#8AB4FF" };
                for (int p = 0; p < 3; p++) for (int on = 0; on < 2; on++) { var go = new GameObject(on == 1 ? "Lit" : "Dark").transform; go.SetParent(root, false); var k = new Kit(); var m = on == 1 ? Shapes.Glow(Shapes.Hex(hue[(i + p * 2) % 6])) : dull; Warsaw.NeonSign(k, i, Vector3.zero, 0, p == 0 ? m : null, p == 1 ? m : null, p == 2 ? m : null); k.Build(go, "Tubes", false, true); (on == 1 ? signLit : signDark)[i * 3 + p] = go.gameObject; go.gameObject.SetActive(on == 0); }
                NeonShow(i); return;
            }
            if (neonFlash > 0) { neonFlash = Mathf.Max(0, neonFlash - dt * 0.5f); if (signOn >= 0) NeonShow(signOn); if (neonFlash <= 0) signOn = -1; return; }
            if (InCar || Hud.Busy || ScoreOn || OnLadder || nightTram != null || Save.neonTalks == 0) return; int at = -1; for (int i = 0; i < 6; i++) if ((Save.neons >> i & 1) == 0 && Flat(Warsaw.Neons[i].fix - me).magnitude < 2.4f && Mathf.Abs(Warsaw.Neons[i].fix.y - me.y) < 1.4f) at = i;
            if (at < 0) { if (signOn >= 0) { int was = signOn; signOn = -1; neonStage = 0; NeonShow(was); } return; } if (signOn != at) { signOn = at; neonStage = 0; neonSweep = 0; if (Save.First("neonfix")) Hud.Say("Tap when the ring is almost full and turns gold. Three times.", Hud.Gold, 4); }
            neonSweep = (neonSweep + dt * (0.55f + neonStage * 0.22f)) % 1; bool ripe = neonSweep > 0.8f; JobButton("high-voltage", NeonTap, neonSweep, ripe ? Hud.Gold : Hud.Coral);
        }

        void NeonTap()
        {
            if (signOn < 0 || neonFlash > 0) return; if (neonSweep <= 0.78f) { Sfx("ui_error_004", 0.5f); Save[Need.Energy] -= 4; neonSweep = 0; neonStage = Mathf.Max(0, neonStage - 1); NeonShow(signOn); Hud.Say("It bites.", Hud.Coral, 1.4f); return; }
            neonStage++; neonSweep = 0; Sfx("ui_confirmation_002", 0.45f + neonStage * 0.1f); You.Look.Play("pickup"); NeonShow(signOn); if (neonStage < 3) return; int i = signOn; Save.neons |= 1 << i; neonStage = 0; neonFlash = 1; int lit = NeonsLit; GainXp(Skill.Mechanic, 24); Save[Need.Fun] += 14; Save.money += NeonPay; Sfx("jingle_skill", 0.6f);
            if (lit < 6) { Toast(NeonArt[i] + " is back after thirty years. $" + NeonPay.ToString("N0") + ", " + (6 - lit) + " to go."); int next = NextNeon(You.transform.position); if (next >= 0) SetWaypoint(Warsaw.Neons[next].fix, NeonArt[next]); } else { int pay = Fence(NeonLast); Save.dirty += pay; Toast("All six burn. Halina's nephew leaves $" + pay.ToString("N0") + " in dirty cash in a glass tube crate. He says a family like that remembers."); }
        }


        // ---------- Chopin ----------

        void ChopinTick(Abroad.Land land, Vector3 me)
        {
            bool sunday = Save.day % 7 == 0 && Save.minute >= 12 * 60 && Save.minute < 17 * 60; float far = Flat(me - Warsaw.PianoAt).magnitude;
            if (pianist == null && sunday && far < 120) { pianist = Avatar.Spawn(land.Root, "Suit_Female", 1, 2, 7, 7, "Pianist"); pianist.transform.SetPositionAndRotation(Warsaw.PianoAt + new Vector3(0, -0.04f, -1.2f) + Vector3.up * Sim.SitLift, Quaternion.identity); pianist.Freeze("sitdown"); } else if (pianist != null && (!sunday || far > 150)) Destroy(pianist.gameObject);
            if (chopinBox == null) { var go = new GameObject("Chopin"); go.transform.SetParent(land.Root, false); chopinBox = go.AddComponent<AudioSource>(); chopinBox.spatialBlend = 1; chopinBox.rolloffMode = AudioRolloffMode.Linear; chopinBox.playOnAwake = false; }
            if (chopinAt < 0 && pianist != null) { if (!chopinBox.isPlaying) { chopinBox.transform.position = Warsaw.PianoAt + Vector3.up; chopinBox.minDistance = 10; chopinBox.maxDistance = 90; chopinBox.volume = 0.85f; chopinBox.clip = Resources.Load<AudioClip>("PocketPet/Chopin/" + ((int)Time.time / 70 % 2 == 0 ? "nocturne" : "fantaisie")); if (chopinBox.clip != null) chopinBox.Play(); } if (far < 20 && Save.First("pianist")) { Save[Need.Fun] += 25; Hud.Say("Every Sunday since 1959. Nobody claps between the pieces.", Hud.Gold, 5); } }
            if (chopinAt >= 0 && (!chopinBox.isPlaying || Flat(chopinBox.transform.position - me).magnitude > 45)) { chopinBox.Stop(); chopinAt = -1; } if (chopinAt < 0 && pianist == null && chopinBox.isPlaying) chopinBox.Stop();
            if (InCar || Hud.Busy || ScoreOn || nightTram != null || me.y > 2) return; for (int i = 0; i < Warsaw.Benches5.Length; i++) { if (Flat(Warsaw.Benches5[i].at - me).magnitude > 1.9f) continue; int n = i; if (chopinAt == n) JobButton("speaker", () => { chopinBox.Stop(); chopinAt = -1; }, chopinBox.clip != null ? chopinBox.time / chopinBox.clip.length : 0, Hud.Gold); else JobButton("speaker", () => ChopinPlay(n), 0, Hud.Gold); return; }
        }

        void ChopinPlay(int n)
        {
            chopinBox.Stop(); chopinAt = n; chopinBox.transform.position = Warsaw.Benches5[n].at + Vector3.up * 0.6f; chopinBox.minDistance = 4; chopinBox.maxDistance = 40; chopinBox.volume = 0.9f; chopinBox.clip = Resources.Load<AudioClip>("PocketPet/Chopin/" + (n % 2 == 0 ? "nocturne" : "fantaisie")); if (chopinBox.clip != null) chopinBox.Play(); Sfx("ui_click_002", 0.4f);
            if ((Save.chopin >> n & 1) != 0) { Save[Need.Fun] += 3; return; } Save.chopin |= 1 << n; int found = 0; for (int i = 0; i < Warsaw.Benches5.Length; i++) if ((Save.chopin >> i & 1) != 0) found++; Save[Need.Fun] += 12; GainXp(Skill.Creativity, 14); if (found < Warsaw.Benches5.Length) Toast("A bench that plays Chopin. " + found + " of " + Warsaw.Benches5.Length + " found."); else { GainXp(Skill.Creativity, 60); Sfx("jingle_skill", 0.7f); Toast("All five benches. You could hum the whole nocturne now."); }
        }

        // ---------- The tomb ----------

        /// Day and night since 1925. On the hour they cross in front of the flame, slowly, and take each other's place.
        void TombTick(Abroad.Land land, Vector3 me)
        {
            var mid = (Warsaw.GuardA + Warsaw.GuardB) / 2; float far = Flat(me - mid).magnitude; if (far > 110) { for (int i = 0; i < 2; i++) if (tombMen[i] != null) { Destroy(tombMen[i].gameObject); tombMen[i] = null; } return; }
            for (int i = 0; i < 2; i++)
            {
                if (tombMen[i] == null) { if (far > 85) return; tombMen[i] = Avatar.Spawn(land.Root, "Suit_Male", 1, 1 + i, 3, 3, "Guard of honor"); tombMen[i].transform.SetPositionAndRotation(i == 0 ? Warsaw.GuardA : Warsaw.GuardB, Quaternion.identity); tombMen[i].Play("idle", false, true); }
                int hour = (int)Save.minute / 60; float into = Save.minute % 60 / 9f; bool odd = hour % 2 == 1; Vector3 a = Warsaw.GuardA, b = Warsaw.GuardB, to = (i == 0) != odd ? a : b, from = (i == 0) != odd ? b : a; var body = tombMen[i].transform; bool walking = into < 1; var at = walking ? Vector3.Lerp(from, to, into) + Vector3.forward * (Mathf.Sin(into * Mathf.PI) * (i == 0 ? 1.7f : 0.7f)) : to; var step = Flat(at - body.position); body.position = at; tombMen[i].Play(walking && Speed > 0 ? "walk" : "idle", false); body.rotation = Quaternion.Slerp(body.rotation, walking && step.magnitude > 0.0005f ? Quaternion.LookRotation(step) : Quaternion.identity, Time.deltaTime * 7);
            }
            if (far < 12 && Save.First("tomb")) Hud.Say("Nobody knows his name. That's the point of him.", Hud.Gold, 5);
        }

        // ---------- The last tram ----------

        class TramRun { public float X = Warsaw.TramFrom, V, Lean, Calm = 1, Doors, Quiet, Hum; public int Next, Aboard, Missed; public Vector2 Push; public readonly List<(Avatar who, int stop, bool on)> Folk = new List<(Avatar, int, bool)>(); public Avatar Late; public float LateX, LateGo; public int LateLeft = 3; }
        bool TramHold(Vector3 push, bool run, float dt) { if (nightTram != null) nightTram.Push = new Vector2(push.x, push.z); return nightTram != null; }
        static readonly string[] TramModels = { "Casual2_Female", "Casual_Male", "Casual3_Female", "Casual2_Male", "OldClassy_Female", "Casual3_Male", "Suit_Female", "OldClassy_Male" };

        void TramStart()
        {
            if (nightTram != null || Abroad.Here == null || Warsaw.TramCar == null) return; if (Speed == 0) SetSpeed(1); Save.tramDay = Save.day; var r = nightTram = new TramRun(); var d = new System.Random(Save.day * 17 + 22); for (int s = 0; s < Warsaw.TramStops.Length - 1; s++) for (int i = d.Next(2, 4); i > 0; i--) { var who = Avatar.Spawn(Abroad.Here.Root, TramModels[d.Next(TramModels.Length)], d.Next(3), d.Next(6), d.Next(8), d.Next(8), "Passenger"); who.transform.SetPositionAndRotation(Warsaw.W3(Warsaw.TramStops[s].x + 3 + i * 0.9f, 0.03f, 66.3f - i % 2 * 0.5f), Quaternion.Euler(0, i * 25 - 30, 0)); who.Play("idle", false, true); r.Folk.Add((who, s, false)); }
            You.ResetAll(); gunOut = false; Rooftops.On = null; You.Mover = TramHold; You.Look.Play("idle"); Rig.Yaw = 90; Rig.Snap(); r.LateX = 40; string line = "The handle: forward goes, back brakes. Gently, they've been drinking or they've been working. Ring for the ones on the rails."; if (tramWoman != null) NpcLine(tramWoman, line, 7); else Hud.Say(line, Hud.Gold, 6); Sfx("car_door_c", 0.6f);
        }

        void TramEnd(bool away)
        {
            var r = nightTram; if (r == null) return; nightTram = null; foreach (var f in r.Folk) if (f.who != null) Destroy(f.who.gameObject); if (r.Late != null) Destroy(r.Late.gameObject); AirSounds.Ride("metro", 0); You.Mover = null; if (away) return; You.ResetAll(); var off = Warsaw.W3(r.X + 4.2f, 0, 66); You.Place(off, 180); upLast = off;
        }

        void TramTick(Abroad.Land land, Vector3 me, float dt)
        {
            var car = Warsaw.TramCar; var r = nightTram; if (car == null) return; if (r == null) { var home = Warsaw.W3(Warsaw.TramFrom, 0, Warsaw.TramZ); if (Flat(car.position - home).magnitude > 1 && Flat(car.position - me).magnitude > 90 && Flat(home - me).magnitude > 90) car.position = home; return; } if (dt <= 0) return;
            float want = Mathf.Clamp(r.Push.x, -1, 1); bool open = r.Doors > 0; float acc = open ? 0 : want > 0.05f ? want * 2.3f * Mathf.Clamp01((13.5f - r.V) / 3) : want < -0.05f ? want * 3.4f : -0.12f; r.V = Mathf.Clamp(r.V + acc * dt, 0, 13.5f); float felt = r.V > 0.05f || acc > 0 ? acc : 0; float before = r.Lean; r.Lean = Mathf.Lerp(r.Lean, felt, 1 - Mathf.Exp(-dt * 5)); float rough = Mathf.Max(0, Mathf.Abs(r.Lean) - 1.7f); if (r.Aboard > 0) r.Calm = Mathf.Max(0, r.Calm - rough * dt * 0.09f); r.X += r.V * dt;
            var at = Warsaw.W3(r.X, 0, Warsaw.TramZ); car.SetPositionAndRotation(at, Quaternion.Euler(-r.Lean * 0.35f, 90, 0.25f * Mathf.Sin(r.X * 0.5f) * Mathf.Clamp01(r.V / 6))); var seat = car.TransformPoint(new Vector3(0, 0.62f, 5.2f)); You.transform.position = upLast = seat; if (r.V > 0.2f || open) You.transform.rotation = Quaternion.Euler(0, 90, 0); r.Hum = Mathf.MoveTowards(r.Hum, Mathf.Clamp01(r.V / 11) * 0.5f, dt); AirSounds.Ride("metro", r.Hum);
            // Somebody is always on the rails at this hour, sure that the tram can see him.
            if (r.Late == null && r.LateLeft > 0 && r.X > r.LateX - 85) { r.Late = Avatar.Spawn(land.Root, TramModels[(r.LateLeft * 3 + Save.day) % TramModels.Length], 1, r.LateLeft, 3, 6, "Night owl"); r.Late.transform.SetPositionAndRotation(Warsaw.W3(r.LateX, 0.03f, Warsaw.TramZ), Quaternion.Euler(0, 200, 0)); r.Late.Play("idle_2_headlow", false, true); r.LateGo = 0; r.LateLeft--; }
            float gap = r.Late != null ? r.LateX - (r.X + 7) : 999; if (r.Late != null) { if (r.LateGo > 0) { r.LateGo += dt; r.Late.transform.SetPositionAndRotation(Warsaw.W3(r.LateX, 0.03f, Warsaw.TramZ - Mathf.Min(3.1f, (r.LateGo - 0.5f) * 2.2f) * (r.LateGo > 0.5f ? 1 : 0)), Quaternion.Euler(0, 180, 0)); r.Late.Play(r.LateGo > 0.5f && r.LateGo < 2 ? "run" : "idle", false); } else if (gap < 1.5f) { r.Calm = Mathf.Max(0, r.Calm - 0.3f); r.V = Mathf.Min(r.V, 2); r.LateGo = 0.5f; Sfx("whistle", 0.5f); Hud.Say("He jumps. Everybody behind you falls over.", Hud.Coral, 3); } if (gap < -20) { Destroy(r.Late.gameObject); r.Late = null; r.LateX = r.LateX < 60 ? 262 : 412; } }
            // The stops: roll to a stand beside the shelter and the doors open by themselves.
            var stop = Warsaw.TramStops[r.Next]; float ahead = stop.x - r.X; bool last = r.Next == Warsaw.TramStops.Length - 1; if (open)
            {
                r.Doors -= dt; for (int i = 0; i < r.Folk.Count; i++) { var f = r.Folk[i]; if (f.on || f.stop != r.Next || f.who == null) continue; var door = car.TransformPoint(new Vector3(1, 0.05f, f.stop % 2 == 0 ? 4.2f : -4.6f)); var to = Flat(door - f.who.transform.position); if (to.magnitude < 0.25f) { f.who.transform.SetParent(car, true); int n = r.Aboard++; f.who.transform.localPosition = new Vector3((n % 2 == 0 ? -1 : 0.6f) * 0.35f, 0.62f, 1.6f - n % 9 * 0.75f); f.who.transform.localRotation = Quaternion.Euler(0, n * 50, 0); f.who.Play("idle", false, true); r.Folk[i] = (f.who, f.stop, true); } else { f.who.transform.position += to.normalized * Mathf.Min(to.magnitude, 2.4f * dt); f.who.transform.rotation = Quaternion.LookRotation(to); f.who.Play("walk", false); } }
                bool all = true; foreach (var f in r.Folk) all &= f.on || f.stop != r.Next; if (all) r.Doors = Mathf.Min(r.Doors, 0.6f); if (r.Doors > 0) { JobButton("bell", null, 1 - r.Doors / 7, Hud.Gold); return; } Sfx("car_door_c", 0.5f); if (last) { TramPaid(); return; } r.Next++; return;
            }
            if (r.V < 0.06f && Mathf.Abs(ahead) < 4) { r.V = 0; r.Doors = last ? 2.4f : 7; Sfx("car_door_b", 0.6f); Hud.Say(stop.name, Hud.Gold, 2); return; }
            if (ahead < -9 && !last) { r.Missed++; r.Calm = Mathf.Max(0, r.Calm - 0.12f); Hud.Say(stop.name + " goes by, and so do its passengers, waving.", Hud.Coral, 3); r.Next++; return; } if (last && r.X > Warsaw.TramEnd) { r.X = Warsaw.TramEnd; r.V = 0; r.Calm = Mathf.Max(0, r.Calm - 0.2f); r.Doors = 2.4f; Sfx("impactGeneric_light_002", 0.8f); return; }
            if (gap < 60 && gap > 0 && r.LateGo <= 0 && r.Late != null) JobButton("bell", () => { if (nightTram == null || r.Late == null) return; Sfx("impactBell_heavy_000", 0.5f); if (r.LateGo <= 0) r.LateGo = 0.01f; }, 1 - gap / 60, Hud.Coral); else JobButton("bell", () => Sfx("impactBell_heavy_000", 0.4f), ahead < 80 && ahead > 0 ? 1 - ahead / 80 : 0, r.Calm > 0.5f ? Hud.Gold : Hud.Coral);
        }

        void TramPaid()
        {
            var r = nightTram; if (r == null) return; int calm = Mathf.RoundToInt(r.Calm * 100), pay = Mathf.RoundToInt((TramPay + r.Aboard * 60) * (0.35f + 0.65f * r.Calm)); bool best = calm > Save.tramBest; if (best) Save.tramBest = calm; TramEnd(false); Save.money += pay; Sfx("cash_rustle", 0.6f); GainXp(Skill.Driving, 10 + calm / 4); Save[Need.Fun] += best ? 16 : 8; if (best) Sfx("jingle_skill", 0.5f); Toast("The last 22 is in. " + r.Aboard + " people home, " + calm + "% of the tea still in the cup" + (best ? ", your best." : ".") + " $" + pay.ToString("N0") + ".");
        }

        // ---------- The tour ----------

        IEnumerator WarsawShots(Func<string, Vector3, Vector3, float, float, IEnumerator> look, Action<string, bool> test, Func<string, float, IEnumerator> snap)
        {
            Vector3 W(float x, float y, float z) => Warsaw.W3(x, y, z); yield return look("palace-night", W(-26, 1.7f, 130), W(-26, 80, 0), 66, 21); yield return look("neon-inside", W(420, 1.7f, -311), W(420, 3, -270), 84, 21); yield return look("market-night", W(124, 1.7f, 216), W(124, 8, 260), 78, 21); yield return look("koneser-inside", W(420, 1.7f, -173), W(420, 4, -130), 84, 12); yield return look("river-night", W(340, 6, -40), W(180, 14, 40), 66, 21); yield return look("florian-inside", W(420, 1.7f, 101), W(420, 6, 145), 80, 12);
            IEnumerator Play(float seconds) { for (float t = 0; t < seconds; t += Time.deltaTime) yield return null; } IEnumerator Until(Func<bool> done, float limit) { for (float t = 0; t < limit && !done(); t += Time.deltaTime) yield return null; } IEnumerator Stand(Vector3 p, float yaw) { You.ResetAll(); Rooftops.On = null; Rooftops.Aloft = false; You.Place(p, yaw); upLast = p; Rig.Yaw = yaw; Rig.Snap(); Abroad.Stream(p, true); yield return Play(0.6f); }
            Hud.Root.gameObject.SetActive(true); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Cam.fieldOfView = 60; SetSpeed(1); Save.minute = 13 * 60; int cash = Save.dirty, money = Save.money;
            yield return Stand(W(-26, 0, 172), 180); yield return Play(1); test("two guards at the tomb", tombMen[0] != null && tombMen[1] != null); yield return snap("2430-the-tomb", 0.1f);
            Save.chopin = 0; for (int i = 0; i < Warsaw.Benches5.Length; i++) { var b = Warsaw.Benches5[i]; var by = b.at + Quaternion.Euler(0, b.yaw, 0) * new Vector3(0, 0, -1.2f); test("bench " + (i + 1) + " can be reached", Town.Walkable(by)); if (i != 4) continue; yield return Stand(by, b.yaw + 40); ChopinPlay(i); yield return Play(0.6f); test("the bench plays", chopinBox != null && chopinBox.isPlaying); yield return snap("2431-chopin-bench", 0.1f); }
            // The signs: every one has a roof under it you can stand on, and three good taps bring it back.
            Save.neons = 0; Save.neonTalks = 0; Save.minute = 20 * 60; yield return Stand(W(420, 0, -301), 0); test("Halina is at her desk", halina != null); HalinaTalk(); yield return snap("2432-halina", 0.2f); yield return Until(() => neonRoot[5] != null, 5); for (int i = 0; i < 6; i++) { var fix = Warsaw.Neons[i].fix; Rooftops.Deck on = null; foreach (var d in Rooftops.Decks) if (d.Area.Contains(new Vector2(fix.x, fix.z)) && Mathf.Abs(d.Y - fix.y) < 0.8f) on = d; test(NeonArt[i] + " has a roof under it", on != null); if (on == null) continue; You.ResetAll(); You.transform.position = upLast = new Vector3(fix.x, on.Y, fix.z); Rooftops.On = on; Rig.Yaw = Warsaw.Neons[i].yaw + 180; Rig.Snap(); Abroad.Stream(fix, true); yield return Play(0.5f); test(NeonArt[i] + " can be mended", signOn == i); if (signOn != i) continue; if (i == 0) yield return snap("2433-the-dead-sign", 0.05f); for (int t = 0; t < 3; t++) { neonSweep = 0.9f; NeonTap(); yield return null; } test(NeonArt[i] + " burns", (Save.neons >> i & 1) != 0); yield return Play(2.4f); } test("all six burn", NeonsLit == 6); Rooftops.On = null; yield return look("neon-girl-night", W(36, 1.7f, -238), W(17, 28, -192), 58, 22);
            Save.tramDay = -1; Save.minute = 22 * 60; yield return Stand(W(-208, 0, 67.4f), 180); test("Jadzia is at the depot", tramWoman != null); yield return snap("2434-the-depot", 0.1f); TramStart(); test("the tram is yours", nightTram != null); if (nightTram == null) yield break;
            // A careful driver: half handle, braking early, ringing for everyone. (At the test machine's one picture a second he brakes in steps, so three quarters of the tea counts.)
            bool shotRide = false, shotBridge = false; You.Mover = (push, run, dt) => nightTram != null; for (float t = 0; t < 260 && nightTram != null; t += Time.deltaTime) { var r = nightTram; float ahead = Warsaw.TramStops[r.Next].x - r.X, brake = r.V * r.V / (2 * 1.2f); r.Push = new Vector2(r.Doors > 0 ? 0 : ahead < brake + 0.4f ? -0.38f : r.V < 11 ? 0.6f : 0, 0); if (r.Late != null && r.LateGo <= 0 && r.LateX - r.X < 50) r.LateGo = 0.01f; if (!shotRide && r.V > 6) { shotRide = true; yield return snap("2435-driving", 0.02f); } if (!shotBridge && r.X > 280) { shotBridge = true; yield return snap("2436-over-the-river", 0.02f); } yield return null; }
            test("the last 22 comes in", nightTram == null); test($"and the tea stays in the cup: {Save.tramBest}%", Save.tramBest > 72); yield return Play(0.5f); test("you can walk away from it", Town.Walkable(Flat(You.transform.position))); yield return snap("2437-the-last-stop", 0.1f); TramEnd(true); Save.dirty = cash; Save.money = money; Save.neons = 0; Save.neonTalks = 0; Save.chopin = 0; Save.tramBest = 0; You.ResetAll();
        }
    }
}

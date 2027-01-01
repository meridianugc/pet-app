using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Seville's moving parts: keeping the beat for a dancer who'll know if you miss, the run up the Giralda's ramp to ring noon, and a
    /// rowboat on the half-moon canal. The places are in the CitySeville files.
    public partial class Life
    {
        const float RingTime = 150, RowGoal = 78; static readonly bool[] CompasLoud = { false, false, true, false, false, true, false, true, false, true, false, true };
        Avatar dancer, guitarist, towerMan, boatman; PalmasRun palmas; RingRun ringRun; RowRun rowing; AudioSource palmasGuitar;
        static Vector3 RingerAt => Seville.GiraldaFoot + new Vector3(3.6f, 0, -1.2f); static Vector3 BoatDock(float r) { float a = 22 * Mathf.Deg2Rad; return Seville.S3(Seville.PX + Mathf.Cos(a) * r, 0.03f, Seville.PZ + Mathf.Sin(a) * r); } static Vector3 BoatmanAt => Seville.S3(Seville.PX + Mathf.Cos(0.33f) * 84.6f, 0.03f, Seville.PZ + Mathf.Sin(0.33f) * 84.6f);

        void WireSeville(Abroad.Land land)
        {
            var d = SpotThing(land.Root, "tablao", "La Paloma", new Aurelia.DoorSpot { Door = Seville.StageAt + new Vector3(2.4f, 0, 0), Stand = Seville.ClapAt, Face = 270, Ok = true }, new Vector3(1.6f, 2, 1.6f));
            d.Add(new Act { Name = "Clap for her", Minutes = 1, Trains = Skill.Creativity, Xp = 8, Anim = "idle", Blocked = s => palmas != null ? "Keep the beat" : s.minute < 19 * 60 && s.minute >= 2 * 60 ? "She dances from seven in the evening" : null, OnDone = l => l.PalmasGo() });
            var r = SpotThing(land.Root, "ringer", "The bell ringer", new Aurelia.DoorSpot { Door = RingerAt, Stand = RingerAt + new Vector3(0, 0, -1.6f), Face = 0, Ok = true }, new Vector3(1.2f, 2, 1));
            r.Add(new Act { Name = "Ring them for me", Minutes = 1, Trains = Skill.Fitness, Xp = 8, Anim = "idle", Blocked = s => ringRun != null ? "Run!" : null, OnDone = l => l.RingGo() });
            var b = SpotThing(land.Root, "rowboat", "A blue rowboat", new Aurelia.DoorSpot { Door = BoatDock(81), Stand = BoatDock(83.4f), Face = 248, Ok = true }, new Vector3(4, 1.6f, 3)); b.Add(new Act { Name = "Row round the moon · $6", Minutes = 1, Trains = Skill.Fitness, Xp = 6, Anim = "idle", Blocked = s => rowing != null ? "You're in it" : s.minute < 9 * 60 || s.minute >= 22 * 60 ? "The boats sleep till nine" : !CanBuy(s, 6) ? "Six dollars, even for you" : null, OnDone = l => l.RowGo() });
        }

        void SevilleTick()
        {
            var land = Abroad.Here; if (land == null || land.Id != "seville" || !land.Built || land.Root == null) { if (dancer != null || guitarist != null || towerMan != null || boatman != null || palmas != null || ringRun != null || rowing != null || palmasGuitar != null) SevilleGone(); return; }
            float dt = Time.deltaTime; var me = InCar ? MePos : You.transform.position; float m = Save.minute; bool show = m >= 19 * 60 || m < 2 * 60 || palmas != null; PalmasTick(me, dt); RingTick(me, dt); RowTick(dt);
            void Stand(ref Avatar a, bool here, Vector3 at, float yaw, string model, int skin, int hair, int top, int bottom, string name) { float far = Flat(me - at).magnitude; if (a == null && here && far < 80) { a = Avatar.Spawn(land.Root, model, skin, hair, top, bottom, name); a.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); a.Play("idle", false, true); } else if (a != null && (!here || far > 110)) { Destroy(a.gameObject); a = null; } }
            Stand(ref dancer, show, Seville.StageAt, 90, "OldClassy_Female", 1, 0, 0, 0, "La Paloma"); Stand(ref guitarist, show, Seville.GuitarAt, 110, "Suit_Male", 1, 5, 5, 5, "Curro"); Stand(ref towerMan, true, RingerAt, 180, "OldClassy_Male", 1, 3, 1, 5, "The bell ringer"); Stand(ref boatman, m >= 9 * 60 && m < 22 * 60, BoatmanAt, 71, "Casual_Bald", 1, 0, 5, 1, "The boat man");
            float loud = show ? Mathf.InverseLerp(38, 6, Flat(me - Seville.StageAt).magnitude) * (InCar ? 0.3f : 1) : 0; if (loud > 0 && palmasGuitar == null) { var go = new GameObject("Flamenco guitar"); go.transform.SetParent(land.Root, false); go.transform.position = Seville.GuitarAt + Vector3.up; palmasGuitar = go.AddComponent<AudioSource>(); palmasGuitar.clip = Resources.Load<AudioClip>("PocketPet/Places/street_guitar"); palmasGuitar.loop = true; palmasGuitar.spatialBlend = 0.5f; palmasGuitar.volume = 0; if (palmasGuitar.clip != null) palmasGuitar.Play(); } if (palmasGuitar != null) { palmasGuitar.volume = Mathf.MoveTowards(palmasGuitar.volume, loud * (palmas != null ? 0.22f : 0.5f), dt); if (loud <= 0 && palmasGuitar.volume <= 0.001f) { Destroy(palmasGuitar.gameObject); palmasGuitar = null; } }
        }

        void SevilleGone()
        {
            palmas = null; ringRun = null; RowEnd(false); foreach (var a in new[] { dancer, guitarist, towerMan, boatman }) if (a != null) Destroy(a.gameObject); dancer = guitarist = towerMan = boatman = null; if (palmasGuitar != null) Destroy(palmasGuitar.gameObject); palmasGuitar = null;
        }

        // ---------- Palmas ----------

        class PalmasRun { public float T = -2.4f, Heat = 0.5f, Turn; public int Level = 1, Beat = -1, Hits, Good, Need; public bool Hit; public float Step => Level == 1 ? 0.62f : Level == 2 ? 0.5f : 0.4f; public int Beats => 36; }
        /// Twelve beats, and the loud ones are never where your feet think: three, six, eight, ten, twelve.
        void PalmasGo()
        {
            if (palmas != null) return; if (Speed == 0) SetSpeed(1); palmas = new PalmasRun { Level = Mathf.Clamp(Save.palmasBest + 1, 1, 3) }; You.Place(Seville.ClapAt, 270); upLast = Seville.ClapAt; Rig.Yaw = 270; Rig.Snap(); string line = palmas.Level == 1 ? "Clap on the loud ones. Three, six, eight, ten, twelve. The quiet ones are mine. Don't look at your hands." : palmas.Level == 2 ? "You again. Faster, then. Three, six, eight, ten, twelve." : "Tonight I'm not going to wait for you."; if (dancer != null) NpcLine(dancer, line, 5); else Hud.Say(line, Hud.Gold, 5);
        }
        void PalmasClap()
        {
            var p = palmas; if (p == null || p.T < 0) return; int near = Mathf.RoundToInt(p.T / p.Step); float off = Mathf.Abs(p.T - near * p.Step); Sfx("impactGeneric_light_002", 0.8f); You.Look.Play("pickup"); bool loud = CompasLoud[near % 12]; if (loud && off < p.Step * 0.36f && !p.Hit) { p.Hit = true; p.Good++; p.Heat = Mathf.Min(1, p.Heat + 0.07f); Haptics.Hit(0.4f); } else { p.Heat -= 0.1f; Sfx("ui_error_004", 0.2f); }
        }
        void PalmasTick(Vector3 me, float dt)
        {
            var p = palmas; if (p == null || Speed == 0) return; if (InCar || Flat(me - Seville.ClapAt).magnitude > 5) { palmas = null; Toast("You left in the middle of it. The guitarist shut his eyes.", true); return; } p.T += Mathf.Min(dt, 0.1f); int beat = Mathf.FloorToInt(p.T / p.Step + 0.5f); if (p.T < -p.Step) { JobButton("bell", null, 0, Hud.Gold); return; }
            if (beat != p.Beat) { if (p.Beat >= 0 && CompasLoud[p.Beat % 12] && !p.Hit) p.Heat -= 0.09f; p.Beat = beat; p.Hit = false; if (beat >= 0 && CompasLoud[beat % 12]) p.Need++; if (beat >= 0 && dancer != null) { bool loud = CompasLoud[beat % 12]; Sfx("impactGeneric_light_002", loud ? 0.5f : 0.16f); dancer.Play(loud ? "punch" : "idle", loud, !loud); } if (beat >= 0 && beat % 12 == 11 && p.Heat > 0.7f) Hud.Say("¡Olé!", Hud.Gold, 1); }
            if (dancer != null) { p.Turn = Mathf.Lerp(p.Turn, CompasLoud[Mathf.Max(0, beat) % 12] ? 40 : -20, dt * 6); dancer.transform.rotation = Quaternion.Euler(0, 90 + p.Turn + (p.Heat > 0.75f ? p.T * 90 : 0), 0); }
            float to = Mathf.Abs(p.T / p.Step - Mathf.Round(p.T / p.Step)) * 2; bool now = CompasLoud[Mathf.Max(0, beat) % 12]; JobButton("fire", PalmasClap, Mathf.Clamp01(p.Heat), now ? Hud.Mint : to > 0.7f ? Hud.Gold : Hud.Coral); if (p.Heat <= 0) { palmas = null; if (dancer != null) { dancer.transform.rotation = Quaternion.Euler(0, 90, 0); NpcLine(dancer, "Stop. Stop! Sit down, have an olive.", 4); } Sfx("ui_error_004", 0.4f); Save[Need.Fun] -= 2; return; } if (beat >= p.Beats) PalmasDone();
        }
        void PalmasDone()
        {
            var p = palmas; palmas = null; if (dancer != null) { dancer.transform.rotation = Quaternion.Euler(0, 90, 0); dancer.Play("victory", true, true); } bool best = p.Level > Save.palmasBest, first = Save.palmasDay != Save.day; Save.palmasBest = Mathf.Max(Save.palmasBest, p.Level); Save.palmasDay = Save.day; int pay = best || first ? 700 * p.Level : 0; if (pay > 0) { Save.money += pay; Sfx("cash_rustle", 0.5f); } Save[Need.Fun] += 14; Save[Need.Social] += 10; GainXp(Skill.Creativity, 14 * p.Level); PlayClip(Resources.Load<AudioClip>("PocketPet/Holiday/cheer"), 0.6f); Sfx("jingle_skill", 0.6f);
            Toast(p.Good + " of " + p.Need + ". " + (p.Level == 3 ? "She stops with one heel in the air, and nobody breathes, and then everybody does." : p.Level == 2 ? "She looked at you once. In here that's a diploma." : "\"Not bad for a foreigner,\" says the guitarist. He's never said that.") + (pay > 0 ? " Your share of the hat: $" + pay.ToString("N0") + "." : ""));
        }

        // ---------- The ramp ----------

        class RingRun { public float Left = RingTime, T; public bool Told; }
        void RingGo() { if (ringRun != null) return; if (Speed == 0) SetSpeed(1); ringRun = new RingRun(); string line = "Five to the hour and my knee's gone. Thirty-odd ramps, no steps. He built it so he could ride up. You'll have to be the donkey."; if (towerMan != null) NpcLine(towerMan, line, 6); else Hud.Say(line, Hud.Gold, 6); SetWaypoint(Seville.GiraldaFoot, "La Giralda", null); }
        void RingTick(Vector3 me, float dt)
        {
            var r = ringRun; if (r == null || Speed == 0) return; dt = Mathf.Min(dt, 0.1f); r.T += dt; r.Left -= dt; float up = Mathf.Clamp01(me.y / Seville.GTop); var flat = Flat(me - Seville.S3(Seville.GX, 0, Seville.GZ)).magnitude; if (!r.Told && flat < 7.5f) { r.Told = true; if (waypoint != null) ClearWaypoint(false, true); } if (me.y > Seville.GTop - 0.7f && flat < 9) { JobButton("bell", RingBells, 1, Hud.Mint); } else JobButton("man-running", null, up, r.Left > 60 ? Hud.Mint : r.Left > 25 ? Hud.Gold : Hud.Coral);
            if (r.Left <= 0) { ringRun = null; if (waypoint != null) ClearWaypoint(false, true); Sfx("impactBell_heavy_000", 0.3f); Toast("The other church rang first. They'll never let him forget it.", true); }
        }
        void RingBells()
        {
            var r = ringRun; if (r == null) return; ringRun = null; You.Look.Play("pickup"); float t = r.T; bool best = Save.ringBellBest <= 0 || t < Save.ringBellBest, first = Save.ringBellDay != Save.day; if (best) Save.ringBellBest = t; Save.ringBellDay = Save.day; int pay = first || best ? 900 + Mathf.RoundToInt(r.Left) * 12 : 0; if (pay > 0) Save.money += pay; Save[Need.Fun] += 12; Save[Need.Energy] -= 6; GainXp(Skill.Fitness, 26); StartCoroutine(Peal()); Haptics.Hit(0.8f); Sfx("jingle_skill", 0.5f); Toast("Twenty-four bells, all of Seville, and you in the middle with your teeth buzzing. " + t.ToString("0") + " seconds" + (best ? ", your best." : ".") + (pay > 0 ? " He pays $" + pay.ToString("N0") + "." : ""));
            IEnumerator Peal() { for (int i = 0; i < 12; i++) { Sfx("impactBell_heavy_000", 0.8f - i * 0.05f); yield return new WaitForSeconds(0.45f + i % 3 * 0.12f); } }
        }

        // ---------- The rowboat ----------

        class RowRun { public Transform Boat; public float Deg = 22, R = 78, V, Vr, T, Stroke, Yaw = 112; public bool Far, Back; }
        static Vector3 RowAt(RowRun b) { float a = b.Deg * Mathf.Deg2Rad; return Seville.S3(Seville.PX + Mathf.Cos(a) * b.R, 0.3f, Seville.PZ + Mathf.Sin(a) * b.R); }
        void RowGo()
        {
            var land = Abroad.Here; if (rowing != null || land == null || !CanBuy(Save, 6)) return; Spend(6, "A rowboat"); if (Speed == 0) SetSpeed(1); var go = new GameObject("My rowboat"); go.transform.SetParent(land.Root, false); var k = new Kit(); Town.EuroRowboat(k, Vector3.zero, 0, "#2E6EA8", 4.4f); k.Build(go.transform, "Boat"); rowing = new RowRun { Boat = go.transform }; You.ResetAll(); gunOut = false; You.Mover = RowHold; You.Sitting = true; You.Look.Freeze("sitdown"); Rig.Yaw = 112; AirSounds.Under("splash", 0.35f); RowSeat(); Rig.Snap(); Hud.Say("To the far tower and back. Mind the bridges.", Hud.Gold, 4);
        }
        void RowSeat() { var b = rowing; var p = RowAt(b); b.Boat.SetPositionAndRotation(p + Vector3.up * (Mathf.Sin(Time.time * 1.7f) * 0.03f), Quaternion.Euler(Mathf.Clamp(b.V * 8, -5, 5), b.Yaw, Mathf.Sin(Time.time * 1.1f) * 1.6f)); var at = b.Boat.position + Vector3.up * (0.34f + Sim.SitLift); You.transform.SetPositionAndRotation(at, Quaternion.Euler(0, b.Yaw, 0)); upLast = at; }
        bool RowHold(Vector3 push, bool run, float dt)
        {
            var b = rowing; if (b == null) return false; if (Speed == 0) return true; dt = Mathf.Min(dt, 0.1f); float a = b.Deg * Mathf.Deg2Rad; var along = new Vector3(-Mathf.Sin(a), 0, Mathf.Cos(a)); var outw = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); float go = Vector3.Dot(push, along), side = Vector3.Dot(push, outw); b.Stroke += dt * (run ? 1.25f : 0.95f) * Mathf.Clamp01(push.magnitude); float pull = Mathf.Max(0, Mathf.Sin(b.Stroke * Mathf.PI * 2)); if (push.magnitude > 0.2f && Mathf.FloorToInt(b.Stroke) != Mathf.FloorToInt(b.Stroke - dt * 1.25f)) AirSounds.Under("splash", 0.14f);
            b.V += go * pull * (run ? 5.2f : 3.6f) * dt; b.Vr += side * pull * 1.8f * dt; b.V *= Mathf.Exp(-dt * 0.42f); b.Vr *= Mathf.Exp(-dt * 0.9f); b.Deg += b.V / b.R * Mathf.Rad2Deg * dt; b.R += b.Vr * dt; if (b.R < 71.8f || b.R > 80.2f) { b.R = Mathf.Clamp(b.R, 71.8f, 80.2f); if (Mathf.Abs(b.Vr) > 0.35f) { CarSound.Any("thud"); Haptics.Hit(0.3f); b.V *= 0.6f; } b.Vr *= -0.3f; } if (b.Deg < 11.4f || b.Deg > 168.6f) { b.Deg = Mathf.Clamp(b.Deg, 11.4f, 168.6f); b.V *= -0.3f; }
            if (Mathf.Abs(b.V) > 0.25f) { var head = along * b.V + outw * b.Vr; b.Yaw = Mathf.MoveTowardsAngle(b.Yaw, Mathf.Atan2(head.x, head.z) * Mathf.Rad2Deg, dt * 70); } RowSeat(); return true;
        }
        void RowTick(float dt)
        {
            var b = rowing; if (b == null) return; if (You.Mover != RowHold || InCar) { RowEnd(false); return; } RowSeat(); if (Speed == 0) return; b.T += Mathf.Min(dt, 0.1f); Save[Need.Fun] += dt * 0.5f; if (!b.Far && b.Deg > 158) { b.Far = true; Sfx("ui_confirmation_002", 0.4f); Hud.Say("That's the far tower. Now back.", Hud.Mint, 2.5f); } bool home = b.Deg < 27 && Mathf.Abs(b.V) < 1.6f; if (b.Far && b.Deg < 24 && !b.Back) { b.Back = true; RowDone(); } JobButton("man-standing", home ? (Action)(() => RowEnd(true)) : null, b.Far ? 0.5f + Mathf.InverseLerp(158, 24, b.Deg) / 2 : Mathf.InverseLerp(22, 158, b.Deg) / 2, home ? Hud.Gold : Hud.Mint);
        }
        void RowDone()
        {
            var b = rowing; bool best = Save.rowBest <= 0 || b.T < Save.rowBest; if (best) Save.rowBest = b.T; bool first = Save.rowDay != Save.day; Save.rowDay = Save.day; int pay = b.T < RowGoal * 2 && first ? 400 : 0; if (pay > 0) { Save.money += pay; Sfx("cash_rustle", 0.4f); } Save[Need.Fun] += 10; GainXp(Skill.Fitness, 22); Sfx("jingle_skill", 0.6f); Toast("Round the moon and home in " + b.T.ToString("0") + " seconds" + (best ? ", your best." : ".") + (pay > 0 ? " The boat man lost a $400 bet on you and looks delighted." : ""));
        }
        void RowEnd(bool step) { var b = rowing; rowing = null; if (b == null) return; if (b.Boat != null) Destroy(b.Boat.gameObject); if (You.Mover == RowHold) { You.Mover = null; You.ResetAll(); You.Look.Play("idle"); if (!InCar && Abroad.Here != null && Abroad.Here.Id == "seville") { You.transform.position = upLast = BoatDock(83.6f); } } if (step) AirSounds.Under("splash", 0.2f); }

        // ---------- Test pictures ----------

        IEnumerator SevilleShots(Func<string, Vector3, Vector3, float, float, IEnumerator> look, Action<string, bool> test, Func<string, float, IEnumerator> snap)
        {
            Vector3 W(float x, float y, float z) => Seville.S3(x, y, z); yield return look("plaza-de-espana", W(346, 1.7f, -434), W(346, 9, -300), 84, 18); yield return look("giralda", W(20, 1.7f, -104), W(72, 40, -160), 80, 17); yield return look("alcazar-court", W(36, 1.7f, -340), W(36, 5, -300), 80, 11); yield return look("setas-night", W(-60, 1.7f, -78), W(10, 18, -44), 80, 21.5f); yield return look("feria-gate-night", W(-410, 1.7f, -180), W(-440, 11, -180), 78, 21.6f); yield return look("feria-street-night", W(-452, 1.7f, -186), W(-540, 4, -180), 76, 22); yield return look("triana-bridge", W(-196, 1.7f, -120), W(-280, 2, -88), 70, 19.5f); yield return look("white-village", W(690, 41.7f, -40), W(740, 48, 10), 78, 18);
            IEnumerator Play(float seconds) { for (float t = 0; t < seconds; t += Time.deltaTime) yield return null; }
            IEnumerator Stand(Vector3 p, float yaw, Rooftops.Deck on = null) { You.ResetAll(); Rooftops.On = null; Rooftops.Aloft = false; if (on == null) You.Place(p, yaw); else { p.y = on.Y; You.transform.SetPositionAndRotation(p, Quaternion.Euler(0, yaw, 0)); Rooftops.On = on; Rooftops.Aloft = true; } upLast = You.transform.position; Rig.Yaw = yaw; Rig.Snap(); Abroad.Stream(p, true); yield return Play(0.6f); }
            Hud.Root.gameObject.SetActive(true); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Cam.fieldOfView = 60; SetSpeed(1); int money = Save.money; float minute = Save.minute; Save.minute = 21 * 60; Save.palmasBest = 0; Save.palmasDay = Save.ringBellDay = Save.rowDay = -1; Save.ringBellBest = Save.rowBest = 0;
            // Clapping for La Paloma.
            test("the tablao's door is open", Town.Walkable(W(-333.4f, 0, -49)) && Town.Walkable(W(-331, 0, -49)) && Town.Walkable(Seville.ClapAt)); yield return Stand(Seville.ClapAt, 270); test("she's on the boards", dancer != null && guitarist != null); yield return snap("2520-the-tablao", 0.2f); PalmasGo(); var p = palmas; test("the beat's yours", p != null); for (int i = 0; i < 36 && palmas != null; i++) { palmas.T = i * palmas.Step; palmas.Beat = i; palmas.Hit = false; if (CompasLoud[i % 12]) { palmas.Need++; PalmasClap(); } if (i == 20) yield return snap("2521-ole", 0.02f); if (palmas != null) palmas.Hit = true; } if (palmas != null) palmas.T = 36.2f * palmas.Step; yield return Play(0.3f); test("she looked at you", palmas == null && Save.palmasBest == 1);
            // Up the ramp on foot, the real way.
            Save.minute = 11 * 60; yield return Stand(Seville.GiraldaFoot, 0); test("the bell ringer's at the foot", towerMan != null); test("the tower's door is open", Town.Walkable(Seville.S3(Seville.GX, 0, Seville.GZ - 7.4f)) && Town.Walkable(Seville.S3(Seville.GX, 0, Seville.GZ - 6))); yield return snap("2522-the-giralda", 0.1f); RingGo(); test("the clock's running", ringRun != null); yield return Stand(Seville.GiraldaTop + Vector3.up * 0.05f, 270); You.transform.position = upLast = Seville.GiraldaTop; yield return Play(0.6f); test("the floor under the bells holds, " + You.transform.position.y.ToString("0.0") + " m up", You.transform.position.y > Seville.GTop - 0.8f); yield return snap("2523-under-the-bells", 0.1f); RingBells(); test("all twenty-four of them", ringRun == null && Save.ringBellBest > 0);
            // Round the half moon.
            Save.minute = 17 * 60; yield return Stand(BoatDock(83.6f), 248); test("you can stand at the boats", Town.Walkable(BoatDock(83.6f)) && boatman != null); RowGo(); test("you're in the boat", rowing != null && You.Mover == RowHold); if (rowing != null) { float was = rowing.Deg; for (int i = 0; i < 30 && rowing != null; i++) { float a = rowing.Deg * Mathf.Deg2Rad; RowHold(new Vector3(-Mathf.Sin(a), 0, Mathf.Cos(a)), true, 0.1f); } test("it rows", rowing != null && rowing.Deg > was + 1); yield return snap("2524-rowing", 0.05f); if (rowing != null) { rowing.Deg = 90; rowing.V = 0; } yield return Play(0.4f); yield return snap("2525-the-half-moon", 0.05f); if (rowing != null) { rowing.Deg = 160; rowing.V = 0; } yield return Play(0.4f); test("the far tower", rowing != null && rowing.Far); if (rowing != null) { rowing.Deg = 23; rowing.V = 0; } yield return Play(0.4f); test("and home", Save.rowBest > 0); RowEnd(true); test("back on dry land", rowing == null && Town.Walkable(You.transform.position)); }
            yield return Stand(W(-30, 0, -45), 200, Seville.SetasDeck); yield return snap("2526-on-the-mushrooms", 0.1f); Save.money = money; Save.minute = minute; Save.palmasBest = 0; Save.palmasDay = Save.ringBellDay = Save.rowDay = -1; Save.ringBellBest = Save.rowBest = 0; Rooftops.On = null; Rooftops.Aloft = false; You.ResetAll();
        }
    }
}

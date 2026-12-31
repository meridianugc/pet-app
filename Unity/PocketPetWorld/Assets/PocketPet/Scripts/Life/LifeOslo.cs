using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Oslo's moving parts: the ski jump, the saunas with the cold fjord at the end of them, skates on the rink by Karl Johan, and the little
    /// ferry over to the ships. The places are in the CityOslo files.
    public partial class Life
    {
        Avatar kollCoach, rinkMan, saunaMaster; KollRun koll; RinkRun rink; ColdRun cold; Shuttle bygdoy; float hotUntil = -1;
        static Vector3 KollGate => Oslo.O3(Oslo.JumpX, 110.02f, 560.2f); static Vector3 KollEnd => Oslo.O3(Oslo.JumpX, 0.06f, 262); static Vector3 SnowCatAt => Oslo.O3(608, 0.05f, 252);

        void WireOslo(Abroad.Land land)
        {
            var c = SpotThing(land.Root, "snowcat", "The groomer going up", new Aurelia.DoorSpot { Door = Oslo.O3(606, 0, 254), Stand = SnowCatAt, Face = 0, Ok = true }, new Vector3(3, 2, 2));
            c.Add(new Act { Name = "Ride up to the gate", Minutes = 1, Main = Need.Fun, Gain = 4, Anim = "idle", Blocked = s => koll != null ? "You're up there already" : null, OnDone = l => l.KollUp() });
            var r = SpotThing(land.Root, "osloskates", "Skates", new Aurelia.DoorSpot { Door = Oslo.O3(-131, 0, 48.6f), Stand = Oslo.O3(-128, 0.05f, 45.6f), Face = 315, Ok = true }, new Vector3(2, 2, 2));
            r.Add(new Act { Name = "Rent skates", Minutes = 2, Main = Need.Fun, Gain = 4, Trains = Skill.Fitness, Xp = 4, Anim = "pickup", Cost = 14, Blocked = s => rink != null ? "They're on your feet" : null, OnDone = l => l.RinkGo() });
            for (int i = 0; i < 3; i++)
            {
                var b = SpotThing(land.Root, "osauna" + i, "The hot bench", new Aurelia.DoorSpot { Door = Oslo.O3(Oslo.RaftX[i] - 1.6f, 0.4f, -431), Stand = Oslo.O3(Oslo.RaftX[i] - 0.4f, 0.05f, -431), Face = 270, Ok = true }, new Vector3(1.4f, 1.2f, 3));
                b.Add(new Act { Name = "Sit in the heat", Minutes = 14, Main = Need.Energy, Gain = 16, Also = new[] { (Need.Hygiene, 18f), (Need.Social, 12f), (Need.Fun, 8f) }, Trains = Skill.Charisma, Xp = 6, Anim = "sitdown", Cost = 24, Line = "Ninety-one degrees. A stranger throws water on the stones and everyone says \"aaah\" in Norwegian.", Done = "You're the color of a boiled shrimp. The ladder's at the end. Go on.", OnDone = l => l.hotUntil = l.Save.day * 1440 + l.Save.minute + 25 });
            }
        }

        void OsloTick()
        {
            var land = Abroad.Here; if (land == null || land.Id != "oslo" || !land.Built || land.Root == null) { if (kollCoach != null || rinkMan != null || saunaMaster != null || koll != null || rink != null || cold != null || bygdoy != null) OsloGone(); return; }
            float dt = Time.deltaTime; var me = InCar ? MePos : You.transform.position; float m = Save.minute; KollTick(dt, me); RinkTick(dt, me); ColdTick(dt, me); ShuttleTick(ref bygdoy, MakeBygdoy, land, me, dt);
            void Stand(ref Avatar a, bool here, Vector3 at, float yaw, string model, int skin, int hair, int top, int bottom, string name) { float far = (me - at).magnitude; if (a == null && here && far < 80) { a = Avatar.Spawn(land.Root, model, skin, hair, top, bottom, name); a.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); a.Play("idle", false, true); } else if (a != null && (!here || far > 110)) { Destroy(a.gameObject); a = null; } }
            Stand(ref kollCoach, true, Oslo.O3(612.6f, 110.02f, 561.6f), 60, "OldClassy_Male", 0, 5, 4, 1, "Coach Solveig's dad"); Stand(ref rinkMan, m >= 9 * 60 && m < 22 * 60 || rink != null, Oslo.O3(-129.4f, 0.05f, 47.8f), 140, "Casual3_Male", 0, 3, 2, 1, "Odd"); Stand(ref saunaMaster, m >= 7 * 60 && m < 23 * 60, Oslo.O3(149.6f, 0.05f, -416), 200, "Casual_Bald", 0, 0, 5, 3, "Leif");
        }
        void OsloGone() { KollStop(false); RinkStop(false); ColdStop(false); ShuttleGone(ref bygdoy); hotUntil = -1; foreach (var a in new[] { kollCoach, rinkMan, saunaMaster }) if (a != null) Destroy(a.gameObject); kollCoach = rinkMan = saunaMaster = null; }

        // ---------- The jump ----------

        class KollRun { public Transform Skis; public float D = Oslo.StartD, V, X, Y, Z, Vy, Vz, T = -2.6f, Lean, Best, Gust, Ground, Pop = -1, Crouch; public int Phase; public bool Held, Tele, Fell; public Vector3 Push; }

        void KollUp() { var d = Oslo.StartDeck; if (d == null) return; You.ResetAll(); You.transform.SetPositionAndRotation(Oslo.O3(618, d.Y + 0.02f, 566), Quaternion.Euler(0, 200, 0)); Rooftops.On = d; Rooftops.Aloft = true; upLast = You.transform.position; Rig.Yaw = 200; Rig.Snap(); Hud.Say("Six minutes in the cab with the heater on. The driver doesn't ask if you're sure. He looks like he wants to.", Hud.Gold, 5); }

        void KollGo()
        {
            var land = Abroad.Here; if (koll != null || land == null) return; if (Speed == 0) SetSpeed(1); var go = new GameObject("Jumping skis"); go.transform.SetParent(land.Root, false); foreach (int e in new[] { -1, 1 }) { var one = new GameObject(e < 0 ? "Left" : "Right"); one.transform.SetParent(go.transform, false); one.transform.localPosition = new Vector3(e * 0.13f, 0, 0); var k = new Kit(); k.Box(Shapes.Mat(Shapes.Hex("#E0402A"), 0.6f), new Vector3(0, 0.03f, 0.15f), new Vector3(0.11f, 0.025f, 2.3f), 0, 1, true, true); k.Box(Shapes.Mat(Shapes.Hex("#F4F6F7"), 0.6f), new Vector3(0, 0.045f, 0.9f), new Vector3(0.112f, 0.01f, 0.5f), 0, 1, true, true); k.Tube(Shapes.Mat(Shapes.Hex("#E0402A"), 0.6f), new Vector3(0, 0.03f, 1.28f), new Vector3(0, 0.13f, 1.5f), 0.05f, 6); k.Box(Shapes.Mat(Shapes.Hex("#22262A"), 0.3f), new Vector3(0, 0.07f, -0.05f), new Vector3(0.1f, 0.06f, 0.34f), 0, 1, true, true); k.Build(one.transform, "Ski", true, true); }
            koll = new KollRun { Skis = go.transform, X = Oslo.JumpX }; You.ResetAll(); gunOut = false; Rooftops.On = null; You.Mover = KollHold; Rig.Yaw = 180; KollSeat(); Rig.Snap(); string line = Save.kollBest >= 130 ? "You again. They've moved the fence back. Because of you, I think." : "Push forward and crouch, all the way down. Let go exactly at the red edge and you spring. In the air, lean on the wind till it holds you. Pull back when the ground comes, one knee down, like asking someone to marry you."; if (kollCoach != null) NpcLine(kollCoach, line, 8); else Hud.Say(line, Hud.Gold, 8);
        }
        bool KollHold(Vector3 push, bool run, float dt) { var p = koll; if (p == null) return false; p.Push = push; return true; }
        void KollSeat()
        {
            var p = koll; float pitch; Vector3 at; if (p.Phase == 0) { float y = Oslo.Inrun(p.D), slope = (Oslo.Inrun(p.D + 0.5f) - Oslo.Inrun(Mathf.Max(0, p.D - 0.5f))) / (p.D < 0.5f ? 0.5f + p.D : 1); at = Oslo.O3(p.X, y + 0.02f, Oslo.LipZ + p.D); pitch = Mathf.Atan(slope) * Mathf.Rad2Deg; } else { at = Oslo.O3(p.X, p.Y, p.Z); pitch = Mathf.Atan2(-p.Vy, -p.Vz) * Mathf.Rad2Deg; }
            bool air = p.Phase == 1; var ski = Quaternion.Euler(air ? Mathf.Lerp(pitch * 0.5f, -4, p.Lean) : pitch, 180, 0); p.Skis.SetPositionAndRotation(at, ski); p.Skis.GetChild(0).localRotation = Quaternion.Euler(0, air ? -13 * p.Lean : 0, 0); p.Skis.GetChild(1).localRotation = Quaternion.Euler(0, air ? 13 * p.Lean : 0, 0); if (p.Phase == 2) { p.Skis.GetChild(0).localPosition = new Vector3(-0.13f, 0, p.Tele ? 0.36f : 0); p.Skis.GetChild(1).localPosition = new Vector3(0.13f, 0, p.Tele ? -0.36f : 0); }
            float body = p.Phase == 0 ? pitch * 0.7f + p.Crouch * 18 : air ? 14 + p.Lean * 52 : p.Fell ? 84 : pitch * 0.5f; var rot = Quaternion.Euler(body, 180, 0); var feet = at + ski * new Vector3(0, 0.08f, -0.05f); if (p.Phase == 0 && p.Crouch > 0.5f) feet += Vector3.up * (Sim.SitLift - 0.05f); You.transform.SetPositionAndRotation(feet, rot); upLast = feet; You.InAir = true; Rooftops.Aloft = true; Rooftops.On = null;
            if (p.Phase == 0 && p.Crouch > 0.5f) You.Look.Freeze("sitdown"); else { string want = p.Fell ? "death" : "idle"; if (You.Look.Current != want) You.Look.Play(want); } eyesBack = CameraRig.Clock + 0.2f; Rig.Yaw = Mathf.LerpAngle(Rig.Yaw, air ? 168 : 180, 0.08f); Rig.ShoulderPitch = Mathf.Lerp(Rig.ShoulderPitch, p.Phase == 0 ? 24 : 16, 0.08f);
        }
        void KollTick(float dt, Vector3 me)
        {
            var p = koll; if (p == null) { if (Rooftops.On != null && Rooftops.On == Oslo.StartDeck && !InCar && !OnLadder && !gunOut && !Hud.Busy && Flat(me - KollGate).magnitude < 3) { if (Save.First("holmenkollen")) Hud.Say("Fifty-two meters down to the edge, and after that there isn't any more of it.", Hud.Gold, 4); JobButton("man-running", KollGo, 1, Hud.Gold); } return; }
            if (InCar || You.Mover != KollHold || p.Skis == null) { KollStop(false); return; } if (Speed == 0) return; dt = Mathf.Min(dt, 0.1f); p.T += dt; float ahead = Mathf.Clamp(-p.Push.z, -1, 1);
            if (p.T < 0) { p.Crouch = Mathf.MoveTowards(p.Crouch, 1, dt * 2); KollSeat(); JobButton("stopwatch", null, 1 + p.T / 2.6f, Hud.Gold); return; }
            if (p.Phase == 0)
            {
                // Down the run. Crouched, you're a bullet; upright, you're a washing line.
                bool down = ahead > 0.35f; p.Crouch = Mathf.MoveTowards(p.Crouch, down ? 1 : 0, dt * 4); if (p.Held && !down && p.Pop < 0 && p.D < 24) p.Pop = p.D; p.Held |= down; if (down && p.Pop > 0) p.Pop = -1; float a = Mathf.Atan((Oslo.Inrun(p.D + 0.5f) - Oslo.Inrun(Mathf.Max(0, p.D - 0.5f))) / (p.D < 0.5f ? 0.5f + p.D : 1)); p.V += (9.8f * Mathf.Sin(a) - 0.3f - p.V * p.V * Mathf.Lerp(0.0062f, 0.0022f, p.Crouch)) * dt; p.D -= p.V * Mathf.Cos(a) * dt;
                if (p.D <= 0) { float q = p.Pop < 0 ? 0 : Mathf.Clamp01(1 - p.Pop / 16); p.D = 0; p.Phase = 1; p.T = 0; p.Z = Oslo.LipZ; p.Y = Oslo.LipY; p.Vz = -p.V * 0.982f; p.Vy = -p.V * 0.187f + 0.6f + 2.6f * q; p.Lean = 0.35f; Sfx("cloth1", 0.7f); Haptics.Hit(0.4f + 0.5f * q); if (q > 0.75f) Hud.Say("Right on the edge!", Hud.Mint, 1.2f); else if (q <= 0) Hud.Say("You forgot to spring. The hill noticed.", Hud.Coral, 1.4f); } else JobButton("man-running", null, Mathf.InverseLerp(Oslo.StartD, 0, p.D), p.D < 16 ? Hud.Coral : Hud.Mint); NyHum("slide", Mathf.Clamp01(0.1f + p.V * 0.03f)); KollSeat(); return;
            }
            if (p.Phase == 1)
            {
                // The wind under you moves, so the lean that holds is never the same for long.
                dt *= 0.8f; p.Gust = 0.72f + 0.2f * Mathf.Sin(p.T * 1.9f + Save.day) + 0.07f * Mathf.Sin(p.T * 5.3f); p.Lean = Mathf.Clamp01(p.Lean + (ahead * 1.5f + (ahead > 0.1f ? 0 : -0.16f)) * dt); float hold = Mathf.Clamp01(1.12f - Mathf.Abs(p.Lean - p.Gust) * 2.3f); p.Best = Mathf.Lerp(p.Best, hold, dt * 1.6f); p.Vy += (-9.8f + 5.4f * hold) * dt; p.Vz += (0.5f + 1.6f * (1 - hold)) * dt; p.Y += p.Vy * dt; p.Z += p.Vz * dt; p.Ground = Abroad.H(Oslo.OX + p.X, Oslo.OZ + p.Z); p.Tele = p.Y - p.Ground < 7 && ahead < -0.3f || p.Tele && ahead < 0.2f; NyHum("slide", 0.12f + 0.4f * (1 - hold)); KollSeat(); JobButton("parachute", null, hold, hold > 0.7f ? Hud.Mint : p.Lean < p.Gust ? Hud.Gold : Hud.Coral);
                if (p.Y <= p.Ground + 0.05f) { p.Y = p.Ground + 0.03f; p.Phase = 2; p.T = 0; float flat = (Oslo.LipZ - p.Z) / 125; p.Fell = !p.Tele && (p.Lean > 0.9f || flat > 1.02f); p.Best = Mathf.Round((Oslo.LipZ - p.Z) / 0.86f * 2) / 2; p.V = p.Best; Sfx(p.Fell ? "impactGeneric_light_002" : "cloth1", 0.9f); Haptics.Hit(p.Fell ? 1 : 0.6f); if (p.Fell) CarSound.Any("thud"); Hud.Say(p.Best.ToString("0.0") + " meters" + (p.Tele ? ", telemark!" : p.Fell ? ", and then some more on your back." : "."), p.Tele ? Hud.Mint : p.Fell ? Hud.Coral : Hud.Gold, 2.6f); }
                return;
            }
            p.Vz = Mathf.MoveTowards(p.Vz, -2, dt * (p.Z < 330 ? 7 : 1.5f)); p.Z += p.Vz * dt; p.Y = Abroad.H(Oslo.OX + p.X, Oslo.OZ + p.Z) + 0.03f; p.Vy = Mathf.Min(0, (Abroad.H(Oslo.OX + p.X, Oslo.OZ + p.Z - 1) - p.Y) * -p.Vz); NyHum("slide", Mathf.Clamp01(-p.Vz * 0.012f)); KollSeat(); if (p.Z < 266 || p.T > 12) KollDone();
        }
        /// Two points a metre from the hill's own 120, and five judges who each see something different.
        static float KollMark(float meters, bool tele, bool fell) => Mathf.Max(0, 60 + (meters - 120) * 1.8f + (fell ? 25 : tele ? 55 : 46));
        void KollDone()
        {
            var p = koll; float meters = p.V, mark = KollMark(meters, p.Tele, p.Fell); bool tele = p.Tele, fell = p.Fell, best = meters > Save.kollBest && !fell, first = Save.kollDay != Save.day; if (best) Save.kollBest = meters; Save.kollDay = Save.day; int pay = Mathf.RoundToInt(mark * (first ? 22 : 4)); KollStop(true); Save.money += pay; Sfx("cash_rustle", 0.5f); Sfx("jingle_skill", 0.6f); Save[Need.Fun] += 24; Save[Need.Energy] -= 6; GainXp(Skill.Fitness, 12 + (int)(mark / 10)); if (!fell && meters >= 100) PlayClip(Resources.Load<AudioClip>("PocketPet/Holiday/cheer"), 0.7f);
            string say = meters > 144 ? "That's farther than the board. Somebody's gone to get a ladder and some paint." : meters >= 120 ? "Past the K point! The cowbells have lost their minds." : meters >= 95 ? "A proper jump. The old men by the fence nodded." : "It's called a hill record if you've never done it before."; Toast(meters.ToString("0.0") + " m, " + mark.ToString("0.0") + " points" + (best ? ", your best." : ".") + " $" + pay.ToString("N0") + ". " + (fell ? "Points off for the part on your back." : say)); if (!Shooting) Save.Write();
        }
        void KollStop(bool done) { var p = koll; koll = null; if (p == null) return; if (p.Skis != null) Destroy(p.Skis.gameObject); NyHum("slide", 0); if (You.Mover == KollHold) { You.Mover = null; You.InAir = false; Rooftops.Aloft = false; You.ResetAll(); You.Look.Play(done && !p.Fell ? "victory" : "idle"); if (!InCar && Abroad.Here != null && Abroad.Here.Id == "oslo") { You.transform.SetPositionAndRotation(KollEnd, Quaternion.Euler(0, 180, 0)); upLast = KollEnd; Rig.Yaw = 180; Rig.Snap(); } } }

        // ---------- The rink ----------

        class RinkRun { public Vector3 V, Push; public float Laps, T, Last; }
        void RinkGo() { if (rink != null || Abroad.Here == null) return; rink = new RinkRun(); You.ResetAll(); gunOut = false; You.transform.position = upLast = Oslo.O3(-112, 0.07f, 38); You.Mover = RinkHold; Rig.Snap(); if (rinkMan != null) NpcLine(rinkMan, "Push, and wait. Everybody forgets the waiting. Round and round, same way as the others, please.", 5); }
        bool RinkHold(Vector3 push, bool run, float dt)
        {
            var p = rink; if (p == null) return false; p.V = Vector3.ClampMagnitude(p.V + Flat(push) * (run ? 5.4f : 3.8f) * dt, 8.4f); p.V *= Mathf.Exp(-dt * 0.32f); var at = You.transform.position + p.V * dt; var mid = Oslo.O3(-104, 0, 38); float cx = Mathf.Clamp(at.x, mid.x - 11, mid.x + 11); var off = Flat(at - new Vector3(cx, 0, mid.z)); if (off.magnitude > 11.3f) { var n = off.normalized; at = new Vector3(cx, 0, mid.z) + n * 11.3f; float hit = Vector3.Dot(p.V, n); if (hit > 0) { p.V -= n * hit * 1.35f; if (hit > 2.4f) { CarSound.Any("thud"); Haptics.Hit(0.5f); Hud.Say(hit > 5 ? "That's what the fence is for." : "Oops.", Hud.Coral, 1.2f); } } }
            at.y = 0.07f; You.transform.position = upLast = at; if (p.V.sqrMagnitude > 0.2f) You.transform.rotation = Quaternion.Slerp(You.transform.rotation, Quaternion.LookRotation(p.V) * Quaternion.Euler(Mathf.Min(12, p.V.magnitude * 1.6f), 0, 0), dt * 6); string want = push.sqrMagnitude > 0.05f && Mathf.Repeat(Time.time, 1.3f) < 0.5f ? "walk" : "idle"; if (You.Look.Current != want) You.Look.Play(want, false, true); float a = Mathf.Atan2(at.z - mid.z, at.x - mid.x); float turn = Mathf.DeltaAngle(p.Last * Mathf.Rad2Deg, a * Mathf.Rad2Deg); if (p.T > 0) p.Laps += turn / 360; p.Last = a; p.T += dt; return true;
        }
        void RinkTick(float dt, Vector3 me) { var p = rink; if (p == null) return; if (InCar || You.Mover != RinkHold) { RinkStop(false); return; } You.InAir = true; NyHum("slide", Mathf.Clamp01(p.V.magnitude * 0.02f)); Save[Need.Fun] += dt * 0.5f; int laps = Mathf.FloorToInt(Mathf.Abs(p.Laps)); JobButton("man-standing", () => RinkStop(true), Mathf.Repeat(Mathf.Abs(p.Laps), 1), laps > 0 ? Hud.Gold : Hud.Mint); }
        void RinkStop(bool off) { var p = rink; rink = null; if (p == null) return; NyHum("slide", 0); if (You.Mover == RinkHold) { You.Mover = null; You.InAir = false; You.ResetAll(); You.Look.Play("idle"); if (Abroad.Here != null && Abroad.Here.Id == "oslo" && !InCar) { var at = Oslo.O3(-128, 0.05f, 45.6f); You.transform.SetPositionAndRotation(at, Quaternion.Euler(0, 315, 0)); upLast = at; Rig.Snap(); } } if (off) { int laps = Mathf.FloorToInt(Mathf.Abs(p.Laps)); if (laps > 0) { GainXp(Skill.Fitness, Mathf.Min(30, laps * 3)); Toast(laps + (laps == 1 ? " lap" : " laps") + ". Your ankles have asked to speak to somebody."); } else Toast("Zero laps, but you stayed upright, which is most of it."); } }

        // ---------- The cold part ----------

        class ColdRun { public Vector3 From; public float T; public bool Hot, In; public float X; }
        void ColdGo(float x) { if (cold != null || Abroad.Here == null) return; if (Speed == 0) SetSpeed(1); float now = Save.day * 1440 + Save.minute; cold = new ColdRun { From = You.transform.position, X = x, Hot = now < hotUntil }; You.ResetAll(); gunOut = false; You.Mover = ColdHold; You.Look.Play("jump"); Haptics.Hit(0.3f); }
        bool ColdHold(Vector3 push, bool run, float dt) => cold != null;
        void ColdTick(float dt, Vector3 me)
        {
            var p = cold; if (p == null) { if (InCar || gunOut || Hud.Busy || me.y > 1.5f) return; foreach (float x in Oslo.RaftX) if (Flat(me - Oslo.O3(x, 0, -435)).magnitude < 1.5f) { JobButton("man-running", () => ColdGo(x), 1, Save.day * 1440 + Save.minute < hotUntil ? Hud.Gold : Hud.Mint); return; } return; }
            if (InCar || You.Mover != ColdHold) { ColdStop(false); return; } if (Speed == 0) return; p.T += Mathf.Min(dt, 0.1f); var end = Oslo.O3(p.X, -3.5f, -439.4f); Vector3 at; if (p.T < 0.9f) { float t = p.T / 0.9f; at = Vector3.Lerp(p.From, end, t) + Vector3.up * (1.5f * 4 * t * (1 - t) * 0.9f); } else { if (!p.In) { p.In = true; AirSounds.Under("splash", 0.9f); Haptics.Hit(0.9f); Hud.Say(p.Hot ? "HOOOO! Every single part of you is awake." : "Straight in without the hot part first. The Norwegians are concerned.", p.Hot ? Hud.Mint : Hud.Coral, 3); } at = end + new Vector3(0.4f * Mathf.Sin(p.T * 2), 0.06f * Mathf.Sin(p.T * 3), 0); }
            You.transform.SetPositionAndRotation(at, Quaternion.Euler(0, 180 + (p.In ? p.T * 40 : 0), 0)); upLast = at; You.InAir = true; Rooftops.Aloft = true; Rooftops.On = null; eyesBack = CameraRig.Clock + 0.2f; if (p.In && You.Look.Current != "idle") You.Look.Play("idle"); if (p.T > 4.2f) ColdStop(true);
        }
        void ColdStop(bool done)
        {
            var p = cold; cold = null; if (p == null) return; if (You.Mover == ColdHold) { You.Mover = null; You.InAir = false; Rooftops.Aloft = false; You.ResetAll(); You.Look.Play("idle"); if (Abroad.Here != null && Abroad.Here.Id == "oslo" && !InCar) { var at = Oslo.O3(p.X, 0.05f, -434.2f); You.transform.SetPositionAndRotation(at, Quaternion.Euler(0, 0, 0)); upLast = at; Rig.Snap(); } } if (!done) return;
            Save.plunges++; Save[Need.Hygiene] += 10; if (p.Hot) { hotUntil = -1; Save[Need.Energy] += 20; Save[Need.Fun] += 20; GainXp(Skill.Fitness, 14); if (saunaMaster != null) NpcLine(saunaMaster, Save.plunges >= 10 ? "Ten! You're one of us. There's no card. You just are." : "There! Now back in. Hot, cold, hot, cold. That's all we do till May.", 5); Toast("Four degrees. You feel like a new coin."); } else { Save[Need.Energy] -= 4; Save[Need.Fun] += 6; Toast("Four degrees, and nothing warm to go back to. Try the bench first."); } if (!Shooting) Save.Write();
        }

        // ---------- The ferry to the ships ----------

        static Shuttle MakeBygdoy() => new Shuttle
        {
            W = Oslo.FerryW, E = Oslo.FerryE, HalfX = 5.2f, HalfZ = 1.7f, Deck = 0.05f, Top = 9.5f, First = "bygdoyferry", Hello = "The oldest skipper on the fjord, the smallest boat, and a thermos the size of a child.", ArriveW = "Bygdøy. The big green tent has a ship in it.", ArriveE = "Aker Brygge. Mind the shrimp.", Holes = new[] { new Rect(-1.1f, -0.6f, 2, 1.2f) },
            Draw = root =>
            {
                var k = new Kit(); var hull = Shapes.Mat(Shapes.Hex("#F4F1E8"), 0.5f); var wood = PocketPet.Look.Wood("#A06A3A"); var red = Shapes.Mat(Shapes.Hex("#9A3226"), 0.4f); Town.EuroHull(k, new Vector3(0, -0.5f, 0), Quaternion.Euler(0, 90, 0), hull, wood, 13, 4.2f, 1.1f, 0.5f, 0.1f, 0.3f); k.Box(wood, new Vector3(0, 0.55f, 0), new Vector3(10.6f, 0.1f, 3.5f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) { k.Tube(red, new Vector3(-5.2f, 0.62f, e * 1.8f), new Vector3(5.2f, 0.62f, e * 1.8f), 0.09f, 6); foreach (float x in new[] { -3.8f, 0, 3.8f }) k.Tube(hull, new Vector3(x, 0.6f, e * 1.6f), new Vector3(x, 2.8f, e * 1.6f), 0.05f, 6); }
                k.Box(hull, new Vector3(0, 2.85f, 0), new Vector3(8.6f, 0.12f, 3.7f), 0, 0.5f, true, true); k.Box(red, new Vector3(0, 2.96f, 0), new Vector3(8.2f, 0.1f, 3.3f), 0, 0.5f, true, true); k.Box(wood, new Vector3(-0.1f, 1.1f, 0), new Vector3(1.6f, 1, 1), 0, 0.5f, true, true); k.Tube(red, new Vector3(-0.1f, 2.9f, 0), new Vector3(-0.1f, 4, 0), 0.22f, 10); k.Tube(hull, new Vector3(5, 0.6f, 0), new Vector3(5, 2.6f, 0), 0.03f, 5); k.Build(root, "Ferry", true, true); var a = Avatar.Spawn(root, "OldClassy_Male", 0, 5, 1, 1, "Skipper"); a.transform.localPosition = new Vector3(-0.7f, 0.6f, 0.95f); a.transform.localRotation = Quaternion.Euler(0, 90, 0); a.Play("idle", false, true);
            }
        };

        // ---------- The tour's pictures ----------

        IEnumerator OsloShots(Func<string, Vector3, Vector3, float, float, IEnumerator> look, Action<string, bool> test, Func<string, float, IEnumerator> snap)
        {
            Vector3 W(float x, float y, float z) => Oslo.O3(x, y, z); yield return look("opera-roof-dusk", W(262, 9, -512), W(350, 16, -470), 74, 18.6f); yield return look("harbor-night", W(180, 14, -640), W(150, 24, -340), 72, 21); yield return look("the-tower-view", W(612, 111.7f, 560), W(60, 10, -500), 70, 17); yield return look("monolith", W(-630, 8.7f, 300), W(-662, 14, 312), 74, 11);
            IEnumerator Play(float seconds) { for (float t = 0; t < seconds; t += Time.deltaTime) yield return null; } IEnumerator Until(Func<bool> done, float limit) { for (float t = 0; t < limit && !done(); t += Time.deltaTime) yield return null; }
            IEnumerator Stand(Vector3 p, float yaw, Rooftops.Deck on = null) { You.ResetAll(); Rooftops.On = null; Rooftops.Aloft = false; if (on == null) You.Place(p, yaw); else { p.y = on.Y; You.transform.SetPositionAndRotation(p, Quaternion.Euler(0, yaw, 0)); Rooftops.On = on; Rooftops.Aloft = true; } upLast = You.transform.position; Rig.Yaw = yaw; Rig.Snap(); Abroad.Stream(p, true); yield return Play(0.6f); }
            Hud.Root.gameObject.SetActive(true); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Cam.fieldOfView = 60; SetSpeed(1); int money = Save.money, minute = (int)Save.minute; Save.minute = 12 * 60;
            // Off the hill.
            test("there's a deck at the top", Oslo.StartDeck != null); if (Oslo.StartDeck != null)
            {
                yield return Stand(W(616, 0, 560.4f), 180, Oslo.StartDeck); yield return snap("2560-at-the-gate", 0.1f); KollGo(); test("the skis are on", koll != null); if (koll != null) { koll.T = 0; koll.D = 40; koll.V = 20; koll.Push = Vector3.back; koll.Crouch = 1; yield return null; yield return snap("2561-down-the-run", 0.02f); } if (koll != null) { koll.Phase = 1; koll.T = 1; koll.Z = 430; koll.Y = 57; koll.Vz = -25; koll.Vy = -9; koll.Lean = 0.8f; yield return null; yield return snap("2562-in-the-air", 0.02f); } if (koll != null) { koll.Phase = 1; koll.Z = 366; koll.Y = Abroad.H(Oslo.OX + 616, Oslo.OZ + 366) + 1; koll.Tele = true; koll.Push = Vector3.forward; yield return Until(() => koll == null || koll.Phase == 2, 20); } test("you landed", koll != null && koll.Phase == 2); if (koll != null) { yield return snap("2563-telemark", 0.02f); test("over a hundred meters", koll.V > 100 && koll.V < 150); koll.Z = 268; } yield return Until(() => koll == null, 30); test("it counted", Save.kollBest > 100 && Town.Walkable(You.transform.position)); yield return snap("2564-the-outrun", 0.1f);
            }
            // Hot, then cold.
            yield return Stand(W(160, 0, -434.6f), 180); test("the raft can be stood on", Town.Walkable(You.transform.position)); yield return snap("2565-the-raft", 0.1f); hotUntil = Save.day * 1440 + Save.minute + 60; int plunges = Save.plunges; ColdGo(160); if (cold != null) { cold.T = 1; yield return null; yield return snap("2566-four-degrees", 0.02f); cold.T = 4.1f; } yield return Until(() => cold == null, 20); test("you got out again", Save.plunges == plunges + 1 && Town.Walkable(You.transform.position));
            // Skates, and the boat over.
            RinkGo(); test("skates on", rink != null); if (rink != null) { rink.V = new Vector3(3, 0, 1); yield return Play(1); yield return snap("2567-on-the-rink", 0.05f); RinkStop(true); } test("skates off", rink == null && Town.Walkable(You.transform.position));
            yield return Stand(W(-318, 0, -480), 270); test("the ferry landing can be stood on", Town.Walkable(You.transform.position)); yield return Until(() => bygdoy != null, 15); if (bygdoy != null) { bygdoy.S = 1; bygdoy.V = 0; bygdoy.Wait = 30; yield return Play(0.3f); ShuttleStep(bygdoy, You.transform.position, bygdoy.E + new Vector3(bygdoy.HalfX - 0.9f, bygdoy.Deck - bygdoy.E.y, 0), false); yield return Until(() => bygdoy == null || bygdoy.Riding, 10); test("you're on the ferry", bygdoy != null && bygdoy.Riding); if (bygdoy != null) { bygdoy.S = 0.5f; bygdoy.West = true; bygdoy.V = 5; { var on = Vector3.Lerp(bygdoy.W, bygdoy.E, bygdoy.S) + Vector3.right * 3.6f; on.y = bygdoy.Deck; You.transform.position = upLast = on; } yield return null; yield return snap("2568-crossing-to-bygdoy", 0.05f); bygdoy.S = 0.02f; { var on = Vector3.Lerp(bygdoy.W, bygdoy.E, bygdoy.S) + Vector3.right * 3.6f; on.y = bygdoy.Deck; You.transform.position = upLast = on; } yield return Until(() => bygdoy == null || bygdoy.S <= 0, 30); test("it got there", bygdoy != null && bygdoy.S <= 0); } if (bygdoy != null) { ShuttleStep(bygdoy, You.transform.position, W(-562, 0.05f, -480), true); yield return Until(() => bygdoy == null || !bygdoy.Riding && bygdoy.Glide < 0, 15); } } else test("the ferry came", false); test("you can walk off", Town.Walkable(You.transform.position)); Save.money = money; Save.minute = minute;
        }
    }
}

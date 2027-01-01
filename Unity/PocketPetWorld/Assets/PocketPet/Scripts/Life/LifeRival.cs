using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace PocketPet
{
    /// The other suit: gray where yours is white, and a cold blue light where yours is warm. It flies the way you do, because it was
    /// built from what you left behind. It rides round you, comes straight through you, and sends up three missiles; it slips
    /// sideways from what it sees coming, so what it doesn't see is what counts. The missions are in LifeHollow.
    public partial class Life
    {
        enum RivalDoes { Watch, Ride, Rush, Send, Reel, Fall, Leave, Hold }
        class HollowOne { public Suit S; public Vector3 Pos, V, To; public float Yaw, Pitch, Bank, Hp = RivalWhole, For, Next = 2, Side = 1, Slip = -9, Rounds, Clock, Hot = 0.3f; public RivalDoes Now; public bool Hit, Held; public float Slow = 22; public float? Turn; public SuitMark Mark; public AudioSource Sound; }
        const float RivalWhole = 900; const int HollowKind = 8; HollowOne hollow;
        /// In the air and out to stop you.
        bool RivalUp => hollow != null && hollow.Now != RivalDoes.Watch && hollow.Now != RivalDoes.Fall && hollow.Now != RivalDoes.Leave && hollow.Now != RivalDoes.Hold;
        Vector3 RivalChest => hollow.S != null ? hollow.S.Middle + Vector3.up * 0.2f : hollow.Pos + Vector3.up * 1.2f;

        void RivalComes(Vector3 at, float yaw, RivalDoes does)
        {
            RivalAway(); hollow = new HollowOne { Pos = at, Yaw = yaw, Now = does }; var r = hollow; r.S = Suit.Build(WingRoot, at, yaw, HollowKind); r.S.Wear(); r.S.Now = Suit.Pose.Hover; r.Mark = new SuitMark { Where = () => RivalChest, Size = 1.8f }; r.Mark.Hit = p => { Flames.Blast(p, 0.8f, -60); Sfx("blast", 0.5f); HurtRival(p, 34); }; suitGoals.Add(r.Mark);
            var a = r.Sound = new GameObject("Its jets").AddComponent<AudioSource>(); a.transform.SetParent(r.S.transform, false); a.clip = AirSounds.Clip("suit_burn"); a.loop = true; a.spatialBlend = 1; a.minDistance = 8; a.maxDistance = 240; a.rolloffMode = AudioRolloffMode.Linear; a.pitch = 1.35f; a.volume = 0.5f; if (a.clip != null) a.Play();
        }
        void RivalAway() { if (hollow == null) return; hollow.Mark.Alive = false; suitGoals.Remove(hollow.Mark); if (hollow.S != null) Destroy(hollow.S.gameObject); hollow = null; if (hound == null) { foreach (var s in houndShots) if (s.T != null) Destroy(s.T.gameObject); houndShots.Clear(); } }
        void RivalGo(RivalDoes to) { hollow.Now = to; hollow.For = 0; hollow.Hit = false; }

        bool RivalAt(Vector3 p, float slack) => RivalUp && (RivalChest - p).magnitude < 0.9f + slack;
        void HurtRival(Vector3 at, float much)
        {
            if (!RivalUp) return; var r = hollow; r.Hp -= much; r.S.Clang(); Bullets.Burst(at, Vector3.up, Vector3.down, Bullets.Kind.Metal, 1 + much / 30); if (much > 30) { Haptics.Hit(0.5f); PlayClip(CarSound.Any("thud"), Mathf.Clamp01(1 - (at - SuitChest).magnitude / 120)); }
            int gone = r.Hp < RivalWhole * 0.25f ? 3 : r.Hp < RivalWhole * 0.5f ? 2 : r.Hp < RivalWhole * 0.75f ? 1 : 0; if (r.S.Damage != gone) r.S.Damage = gone; if (much >= 80 && r.Now != RivalDoes.Reel) { r.V += (RivalChest - SuitChest).normalized * 14; RivalGo(RivalDoes.Reel); }
        }

        void SendAfter(Vector3 from, Vector3 v)
        {
            var s = houndShots.Find(q => !q.On); if (s == null) { if (houndShots.Count >= 6) return; var d = MakeDart(); d.T.name = "Its missile"; d.T.localScale = Vector3.one * 1.5f; s = new HoundShot { T = d.T, Tail = d.Tail }; houndShots.Add(s); }
            s.On = true; s.After = null; s.Age = s.Beep = 0; s.T.position = from; s.V = v; s.T.rotation = Quaternion.LookRotation(v); s.T.gameObject.SetActive(true); s.Tail.Clear(); s.Tail.emitting = true; Clip("PocketPet/AirAudio/suit_launch", 0.8f, from);
        }

        /// Every frame it's there, whether it's fighting or not.
        void RivalTick(float dt)
        {
            if (hollow == null || hollow.S == null || dt <= 0) return; var r = hollow; var me = suitOn ? SuitChest : MePos + Vector3.up; r.For += dt; var to = me - (r.Pos + Vector3.up * 1.2f); float far = to.magnitude, top = 30, pull = 34; var want = Vector3.zero; float face = Yaw(Flat(to)); bool cruise = false; if (hound == null) HoundShotsTick(dt);
            switch (r.Now)
            {
                case RivalDoes.Hold: r.V = Vector3.zero; if (r.Held && suitOn) { r.Pos = SuitChest + Quaternion.Euler(0, suitYaw, 0) * Vector3.forward * 0.75f + Vector3.down * 1.15f; r.Yaw = suitYaw + 90; r.S.Now = Suit.Pose.Fall; } break;
                case RivalDoes.Watch: want = (r.To - r.Pos) * 1.2f + Vector3.up * Mathf.Sin(Time.time * 1.4f) * 0.4f; top = r.Slow; if (r.Turn is float at) face = at; else if (Lab.Down && !suitOn && Flat(r.To - r.Pos).magnitude > 1) face = Yaw(Flat(r.To - r.Pos)); break;
                case RivalDoes.Ride:
                    // Round you, keeping level or a little above, ahead of where you're going.
                    { var flat = Flat(to).normalized; var side = Vector3.Cross(Vector3.up, flat) * r.Side; float wish = 34; want = suitFly.Vel * 0.75f + side * 24 + to.normalized * Mathf.Clamp((far - wish) * 1.1f, -26, 60) + Vector3.up * Mathf.Clamp(me.y + 5 + 6 * Mathf.Sin(Time.time * 0.6f) - r.Pos.y, -16, 16); top = Mathf.Max(44, suitFly.Speed + 26); }
                    // Something's coming: out of its way, if it's looking.
                    if (Time.time - r.Slip > 2.6f) foreach (var d in darts) if (d.On && d.To == r.Mark && (d.T.position - r.Pos).sqrMagnitude < 26 * 26) { r.Slip = Time.time; r.Side = -r.Side; r.V += Vector3.Cross(Vector3.up, d.V.normalized) * r.Side * 34 + Vector3.up * 8; if (Random_(0.55f)) d.To = null; Clip("PocketPet/AirAudio/suit_light", 0.6f, r.Pos); break; }
                    if ((r.Next -= dt) < 0 && far < 150 && suitOn) { if (Random_(0.58f) && far < 90) { RivalGo(RivalDoes.Rush); Clip("PocketPet/AirAudio/suit_light", 1, r.Pos); } else { RivalGo(RivalDoes.Send); r.Rounds = 3; r.Clock = 0.4f; } } break;
                case RivalDoes.Send: want = suitFly.Vel * 0.8f; top = Mathf.Max(20, suitFly.Speed); r.S.Aim = 1; if ((r.Clock -= dt) < 0) { r.Clock = 0.28f; int side = (int)r.Rounds % 2 == 0 ? -1 : 1; SendAfter(r.S.Rack(side), Vector3.up * 14 + r.S.transform.right * side * 11 + to.normalized * 10); if (--r.Rounds <= 0) { r.S.Aim = 0; RivalGo(RivalDoes.Ride); r.Next = Random.Range(3f, 5f); r.Side = -r.Side; } } break;
                case RivalDoes.Rush:
                    // A breath with its light up: that's your warning. Then it comes.
                    r.Hot = 1; if (r.For < 0.55f) { want = suitFly.Vel * 0.7f - to.normalized * 5; top = Mathf.Max(14, suitFly.Speed); break; } want = to.normalized * Mathf.Max(64, suitFly.Speed + 34) + suitFly.Vel * 0.3f; top = 130; pull = 170; cruise = true;
                    if (!r.Hit && far < 2.7f && suitOn)
                    {
                        r.Hit = true; var push = r.V.normalized; PlayClip(CarSound.Any("crash"), 1); Haptics.Hit(1); flyShake = Mathf.Max(flyShake, 0.9f);
                        if (Time.time - punchAt < 0.45f && Vector3.Dot(-to.normalized, SuitAhead) > 0) { punchDue = false; Sfx("punch_big", 1); HurtRival(RivalChest, 120); if (hollow == null) return; r.V = -push * 22 + Vector3.up * 6; Hud.Say("Right in the visor.", Hud.Mint, 1.6f); }
                        else if (SuitWound(13, me, r.Pos)) { r.V = -push * 14; RivalGo(RivalDoes.Reel); } else { SuitThrow(push * 17 + Vector3.up * 3, 0.55f); if (hollow == null) return; }
                    }
                    if (r.For > 3 || r.Hit && r.For > 0.55f && far > 16) { RivalGo(RivalDoes.Ride); r.Next = Random.Range(2.4f, 4.4f); r.Side = Random_(0.5f) ? 1 : -1; } break;
                case RivalDoes.Reel: want = suitFly.Vel * 0.4f + Vector3.down * 5; top = 24; if (Random_(dt * 14)) SuitSmokeAt2(r.S.Wound, r.V); if (r.For > 1.7f) { RivalGo(RivalDoes.Ride); r.Next = Random.Range(1.6f, 3); } break;
                case RivalDoes.Leave: want = (r.To - r.Pos).normalized * 95; top = 110; pull = 60; cruise = r.For > 0.6f; if (r.For > 9) { RivalAway(); return; } break;
                case RivalDoes.Fall: break;
            }
            if (r.Now == RivalDoes.Fall) { r.V = Vector3.MoveTowards(r.V, Vector3.down * 21, dt * 12); if (Random_(dt * 16)) SuitSmokeAt2(r.S.Middle, r.V); }
            else if (r.Now != RivalDoes.Hold) { want = Vector3.ClampMagnitude(want, top); if (!InMine && r.V.sqrMagnitude > 9) { float look = Mathf.Clamp(r.V.magnitude * 0.6f, 5, 30); if (AirHit(r.Pos + r.V.normalized * look) || AirHit(r.Pos + r.V.normalized * look * 0.5f)) want += Vector3.up * 42; } r.V = Vector3.MoveTowards(r.V, want, dt * pull); }
            var p = r.Pos + r.V * dt; float floor = r.Now == RivalDoes.Hold ? -999 : Lab.GroundY(p, out float deck) ? deck + 0.1f : FlyFloor(p) + (r.Now == RivalDoes.Fall ? 0 : 3); if (p.y < floor) { p.y = floor; r.V.y = Mathf.Max(0, r.V.y); } if (r.Now != RivalDoes.Fall && r.Now != RivalDoes.Hold && !InMine && AirHit(p + Vector3.up)) { p = r.Pos + Vector3.up * 14 * dt; r.V *= 0.7f; } r.Pos = p;
            // How it holds itself.
            float v = r.V.magnitude; cruise |= v > 32; float yaw = cruise && Flat(r.V).sqrMagnitude > 4 ? Yaw(Flat(r.V)) : face, off = Mathf.DeltaAngle(r.Yaw, yaw); if (r.Now != RivalDoes.Hold && r.Now != RivalDoes.Fall) r.Yaw = Mathf.MoveTowardsAngle(r.Yaw, yaw, dt * 280); r.Bank = Mathf.Lerp(r.Bank, Mathf.Clamp(off * 1.4f, -60, 60), 1 - Mathf.Exp(-dt * 5)); r.Pitch = Mathf.Lerp(r.Pitch, v > 3 ? Mathf.Asin(Mathf.Clamp(r.V.y / v, -1, 1)) * Mathf.Rad2Deg : 0, 1 - Mathf.Exp(-dt * 6));
            if (r.Now != RivalDoes.Rush) r.Hot = Mathf.MoveTowards(r.Hot, r.Now == RivalDoes.Fall ? 0 : 0.35f + 0.4f * (1 - r.Hp / RivalWhole), dt); var s = r.S; s.transform.SetPositionAndRotation(r.Pos, Quaternion.Euler(0, r.Yaw, 0)); if (r.Now != RivalDoes.Hold) s.Now = r.Now == RivalDoes.Fall ? Suit.Pose.Fall : cruise ? Suit.Pose.Cruise : Suit.Pose.Hover; s.Heat = r.Hot; s.Thrust = r.Now == RivalDoes.Fall ? 0 : cruise ? 0.9f : r.Now == RivalDoes.Hold ? 0 : 0.5f; s.Pace = cruise ? v : 0; s.Climb = r.Pitch; s.Side = r.Bank; s.Open = cruise ? 1 : r.Now == RivalDoes.Hold ? 0 : r.Now == RivalDoes.Fall ? 0.2f : 0.5f; s.Lean = r.Now == RivalDoes.Fall ? 70 + 20 * Mathf.Sin(r.For * 2) : cruise ? 0 : Mathf.Clamp(Vector3.Dot(r.V, s.transform.forward) * 1.5f, -22, 40); s.Look = 0; s.LookUp = Mathf.Clamp(Mathf.Asin(Mathf.Clamp(to.y / Mathf.Max(far, 0.1f), -1, 1)) * Mathf.Rad2Deg, -40, 40); s.Dark = FlyDark; s.Tick(dt); if (r.Sound != null) r.Sound.volume = Mathf.MoveTowards(r.Sound.volume, s.Thrust * 0.7f, dt * 2);
        }
        void SuitSmokeAt2(Vector3 at, Vector3 v) { if (suitDust == null) SuitPuffs(at, false, 1, 0.3f, 0.2f); suitDust.Emit(new ParticleSystem.EmitParams { position = at + Random.insideUnitSphere * 0.15f, velocity = v * 0.3f + Vector3.up * 0.8f, startSize = Random.Range(0.35f, 0.8f), startColor = new Color(0.1f, 0.1f, 0.11f, 0.5f), startLifetime = 2.2f }, 1); }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace PocketPet
{
    /// The gray suits Dray has already sold: nobody inside, and nothing in them but orders. They come two at a time. They haven't Teo's
    /// tricks, so they don't slip away from what they see coming, but one keeps you busy while the other lines you up.
    public partial class Life
    {
        enum HuskDoes { Hold, Ride, Rush, Send, Reel, Dazed, Fall }
        class Husk { public Suit S; public Vector3 Pos, V, To; public float Yaw, Pitch, Bank, Hp = HuskWhole, For, Next = 2, Side = 1, Clock, Hot = 0.4f, Daze; public int Rounds; public HuskDoes Now; public bool Hit; public SuitMark Mark; public AirThing Thing; public AudioSource Sound; }
        const float HuskWhole = 240; readonly List<Husk> husks = new List<Husk>();
        int HusksUp => husks.FindAll(h => h.Now != HuskDoes.Fall).Count;
        static Vector3 HuskChest(Husk h) => h.S != null ? h.S.Middle + Vector3.up * 0.2f : h.Pos + Vector3.up * 1.2f;

        Husk PutHusk(Vector3 at, float yaw, bool still = false)
        {
            var h = new Husk { Pos = at, To = at, Yaw = yaw, Now = still ? HuskDoes.Hold : HuskDoes.Ride, Side = husks.Count % 2 == 0 ? 1 : -1, Next = 1.5f + husks.Count * 1.4f }; h.S = Suit.Build(WingRoot, at, yaw, HollowKind); h.S.Wear(); h.S.Now = Suit.Pose.Hover; h.S.Damage = husks.Count % 3 == 1 ? 1 : 0;
            h.Mark = new SuitMark { Where = () => HuskChest(h), Size = 1.8f }; h.Mark.Hit = p => { Flames.Blast(p, 0.8f, -60); Sfx("blast", 0.5f); HurtHusk(h, p, 44); }; suitGoals.Add(h.Mark); h.Thing = new AirThing { Away = p => (HuskChest(h) - p).magnitude - 0.9f, Hurt = (p, much, by) => HurtHusk(h, p, much), Daze = s => { if (h.Now == HuskDoes.Fall) return; h.Daze = s; HuskGo(h, HuskDoes.Dazed); }, At = () => HuskChest(h) }; airThings.Add(h.Thing);
            var a = h.Sound = new GameObject("Its jets").AddComponent<AudioSource>(); a.transform.SetParent(h.S.transform, false); a.clip = AirSounds.Clip("suit_burn"); a.loop = true; a.spatialBlend = 1; a.minDistance = 7; a.maxDistance = 200; a.rolloffMode = AudioRolloffMode.Linear; a.pitch = 1.3f + husks.Count * 0.06f; a.volume = 0.4f; if (a.clip != null) a.Play(); husks.Add(h); return h;
        }
        void HuskGo(Husk h, HuskDoes to) { h.Now = to; h.For = 0; h.Hit = false; }
        void HuskOff(Husk h) { h.Mark.Alive = false; suitGoals.Remove(h.Mark); h.Thing.On = false; airThings.Remove(h.Thing); if (h.S != null) Destroy(h.S.gameObject); h.S = null; }
        void HusksAway() { foreach (var h in husks) HuskOff(h); husks.Clear(); if (hound == null && hollow == null) { foreach (var s in houndShots) if (s.T != null) Destroy(s.T.gameObject); houndShots.Clear(); } }

        void HurtHusk(Husk h, Vector3 at, float much)
        {
            if (h.Now == HuskDoes.Fall || h.S == null) return; if (h.Now == HuskDoes.Dazed) much *= 1.8f; h.Hp -= much; if (h.Now == HuskDoes.Hold) HuskGo(h, HuskDoes.Ride); h.S.Clang(); Bullets.Burst(at, Vector3.up, Vector3.down, Bullets.Kind.Metal, 1 + much / 30); if (much > 30) Haptics.Hit(0.5f); int gone = h.Hp < HuskWhole * 0.3f ? 3 : h.Hp < HuskWhole * 0.55f ? 2 : h.Hp < HuskWhole * 0.8f ? 1 : 0; if (h.S.Damage < gone) h.S.Damage = gone;
            if (h.Hp <= 0) { HuskGo(h, HuskDoes.Fall); h.Mark.Alive = false; suitGoals.Remove(h.Mark); h.Thing.On = false; h.V += Vector3.up * 5 + (HuskChest(h) - SuitChest).normalized * 12; Flames.Blast(HuskChest(h), 1.2f, -60); Sfx("blast", Mathf.Clamp01(1.1f - (at - SuitChest).magnitude / 260)); return; }
            if (much >= 70 && h.Now != HuskDoes.Reel && h.Now != HuskDoes.Dazed) { h.V += (HuskChest(h) - SuitChest).normalized * 15; HuskGo(h, HuskDoes.Reel); }
        }

        void HusksTick(float dt)
        {
            if (husks.Count == 0 || dt <= 0) return; if (hound == null && hollow == null) HoundShotsTick(dt); bool busy = husks.Exists(q => q.Now == HuskDoes.Rush || q.Now == HuskDoes.Send);
            for (int i = husks.Count - 1; i >= 0; i--) { var h = husks[i]; if (h.S == null) { husks.RemoveAt(i); continue; } HuskTick(h, dt, busy); if (h.Now == HuskDoes.Rush || h.Now == HuskDoes.Send) busy = true; }
        }

        void HuskTick(Husk h, float dt, bool busy)
        {
            var me = suitOn ? SuitChest : MePos + Vector3.up; h.For += dt; var to = me - (h.Pos + Vector3.up * 1.2f); float far = to.magnitude, top = 30, pull = 32; var want = Vector3.zero; float face = Yaw(Flat(to)); bool cruise = false;
            switch (h.Now)
            {
                case HuskDoes.Hold: want = (h.To - h.Pos) * 1.2f + Vector3.up * Mathf.Sin(Time.time * 1.4f + h.Side) * 0.4f; top = 24; break;
                case HuskDoes.Ride:
                    { var flat = Flat(to).normalized; var side = Vector3.Cross(Vector3.up, flat) * h.Side; want = suitFly.Vel * 0.7f + side * 20 + to.normalized * Mathf.Clamp((far - 38) * 1.1f, -24, 56) + Vector3.up * Mathf.Clamp(me.y + 6 * h.Side + 6 - h.Pos.y, -14, 14); top = Mathf.Max(40, suitFly.Speed + 22); foreach (var o in husks) if (o != h && o.S != null) { var off = h.Pos - o.Pos; if (off.magnitude < 14) want += off.normalized * 16; } }
                    if ((h.Next -= dt) < 0 && far < 150 && suitOn && !busy) { if (Random_(0.5f) && far < 80) { HuskGo(h, HuskDoes.Rush); Clip("PocketPet/AirAudio/suit_light", 1, h.Pos); } else { HuskGo(h, HuskDoes.Send); h.Rounds = 2; h.Clock = 0.5f; } } break;
                case HuskDoes.Send: want = suitFly.Vel * 0.8f; top = Mathf.Max(20, suitFly.Speed); h.S.Aim = 1; if ((h.Clock -= dt) < 0) { h.Clock = 0.4f; int side = h.Rounds % 2 == 0 ? -1 : 1; SendAfter(h.S.Rack(side), Vector3.up * 13 + h.S.transform.right * side * 9 + to.normalized * 10); if (--h.Rounds <= 0) { h.S.Aim = 0; HuskGo(h, HuskDoes.Ride); h.Next = Random.Range(4f, 7f); h.Side = -h.Side; } } break;
                case HuskDoes.Rush:
                    h.Hot = 1; if (h.For < 0.7f) { want = suitFly.Vel * 0.7f - to.normalized * 5; top = Mathf.Max(14, suitFly.Speed); break; } want = to.normalized * Mathf.Max(56, suitFly.Speed + 28) + suitFly.Vel * 0.3f; top = 115; pull = 130; cruise = true;
                    if (!h.Hit && far < 2.7f && suitOn)
                    {
                        h.Hit = true; var push = h.V.normalized; PlayClip(CarSound.Any("crash"), 1); Haptics.Hit(1); flyShake = Mathf.Max(flyShake, 0.8f);
                        if (Time.time - punchAt < 0.45f && Vector3.Dot(-to.normalized, SuitAhead) > 0) { punchDue = false; Sfx("punch_big", 1); HurtHusk(h, HuskChest(h), 130); h.V = -push * 22 + Vector3.up * 6; if (h.Now == HuskDoes.Fall) break; }
                        else if (SuitWound(10, me, h.Pos)) { h.V = -push * 14; HuskGo(h, HuskDoes.Reel); } else SuitThrow(push * 14 + Vector3.up * 3, 0.45f);
                    }
                    if (h.For > 3 || h.Hit && h.For > 0.7f && far > 16) { HuskGo(h, HuskDoes.Ride); h.Next = Random.Range(3.5f, 6); h.Side = Random_(0.5f) ? 1 : -1; } break;
                case HuskDoes.Reel: want = suitFly.Vel * 0.4f + Vector3.down * 5; top = 24; if (Random_(dt * 14)) SuitSmokeAt2(h.S.Wound, h.V); if (h.For > 1.8f) { HuskGo(h, HuskDoes.Ride); h.Next = Random.Range(2f, 4); } break;
                case HuskDoes.Dazed: want = Vector3.down * 3 + Random.insideUnitSphere * 2; top = 12; if (Random_(dt * 16)) Bullets.Burst(HuskChest(h), Random.insideUnitSphere, Vector3.down, Bullets.Kind.Metal, 1); if (h.For > h.Daze) { HuskGo(h, HuskDoes.Ride); h.Next = Random.Range(2f, 4); } break;
                case HuskDoes.Fall: break;
            }
            float floor = Lab.GroundY(h.Pos, out float deck) ? deck : FlyFloor(h.Pos);
            if (h.Now == HuskDoes.Fall)
            {
                h.V = Vector3.MoveTowards(h.V, Vector3.down * 32, dt * 14); if (Random_(dt * 18)) SuitSmokeAt2(h.S.Middle, h.V); h.Pos += h.V * dt; if (h.Pos.y < floor + 0.4f || h.For > 9) { var at = h.Pos; if (h.For <= 9) { at.y = floor; bool wet = FlySurface(new Vector3(at.x, 0, at.z)) == 1 && floor < 0.5f; if (wet) SuitSplash(at, 3); else { Flames.Blast(at + Vector3.up * 0.5f, 1.6f, at.y); Flames.Burn(at, 0.7f, 14, false, null); } Sfx("blast", Mathf.Clamp01(1.05f - (at - SuitChest).magnitude / 260)); } HuskOff(h); return; }
            }
            else
            {
                want = Vector3.ClampMagnitude(want, top); if (h.V.sqrMagnitude > 9) { float look = Mathf.Clamp(h.V.magnitude * 0.6f, 5, 30); if (AirHit(h.Pos + h.V.normalized * look) || AirHit(h.Pos + h.V.normalized * look * 0.5f)) want += Vector3.up * 42; } h.V = Vector3.MoveTowards(h.V, want, dt * pull); var p = h.Pos + h.V * dt; if (p.y < floor + 3) { p.y = floor + 3; h.V.y = Mathf.Max(0, h.V.y); } if (AirHit(p + Vector3.up)) { p = h.Pos + Vector3.up * 14 * dt; h.V *= 0.7f; } h.Pos = p;
            }
            float v = h.V.magnitude; cruise |= v > 32; float yaw = cruise && Flat(h.V).sqrMagnitude > 4 ? Yaw(Flat(h.V)) : face, turn = Mathf.DeltaAngle(h.Yaw, yaw); if (h.Now == HuskDoes.Fall || h.Now == HuskDoes.Dazed) h.Yaw += dt * 90 * h.Side; else h.Yaw = Mathf.MoveTowardsAngle(h.Yaw, yaw, dt * 260); h.Bank = Mathf.Lerp(h.Bank, Mathf.Clamp(turn * 1.4f, -60, 60), 1 - Mathf.Exp(-dt * 5)); h.Pitch = Mathf.Lerp(h.Pitch, v > 3 ? Mathf.Asin(Mathf.Clamp(h.V.y / v, -1, 1)) * Mathf.Rad2Deg : 0, 1 - Mathf.Exp(-dt * 6));
            bool limp = h.Now == HuskDoes.Fall || h.Now == HuskDoes.Dazed; if (h.Now != HuskDoes.Rush) h.Hot = Mathf.MoveTowards(h.Hot, limp ? 0 : 0.4f, dt); var s = h.S; s.transform.SetPositionAndRotation(h.Pos, Quaternion.Euler(0, h.Yaw, 0)); s.Now = limp ? Suit.Pose.Fall : cruise ? Suit.Pose.Cruise : Suit.Pose.Hover; s.Heat = h.Hot; s.Thrust = limp ? 0 : cruise ? 0.9f : 0.5f; s.Pace = cruise && !limp ? v : 0; s.Climb = h.Pitch; s.Side = h.Bank; s.Open = limp ? 0.2f : cruise ? 1 : 0.5f; s.Lean = limp ? 50 + 20 * Mathf.Sin(h.For * 3) : cruise ? 0 : Mathf.Clamp(Vector3.Dot(h.V, s.transform.forward) * 1.5f, -22, 40); s.Look = 0; s.LookUp = Mathf.Clamp(Mathf.Asin(Mathf.Clamp(to.y / Mathf.Max(far, 0.1f), -1, 1)) * Mathf.Rad2Deg, -40, 40); s.Dark = FlyDark; s.Tick(dt); if (h.Sound != null) h.Sound.volume = Mathf.MoveTowards(h.Sound.volume, s.Thrust * 0.7f, dt * 2);
        }
        /// The nearest of them, for the ring on your visor.
        Vector3? NearestHusk() { Husk best = null; float least = 1e9f; foreach (var h in husks) { if (h.Now == HuskDoes.Fall || h.S == null) continue; float d = (h.Pos - suitFly.Pos).sqrMagnitude; if (d < least) { least = d; best = h; } } return best == null ? (Vector3?)null : HuskChest(best); }

        /// Until every one of them is down. bar: how much of them is left.
        System.Collections.IEnumerator HusksDown(string icon, string text, Action<float> each = null)
        {
            Goal(icon, text); float all = Mathf.Max(1, husks.Count) * HuskWhole; while (!WingLost && HusksUp > 0) { float left = 0; foreach (var h in husks) if (h.Now != HuskDoes.Fall) left += Mathf.Max(0, h.Hp); GoalBar(left / all, new Color(0.5f, 0.8f, 1)); goalAt = suitOn ? NearestHusk() : suit != null ? suit.transform.position : (Vector3?)null; if (!suitOn) HusksTick(Mathf.Min(Time.deltaTime, 0.1f)); each?.Invoke(Time.deltaTime); yield return null; } GoalBar(-1, default); goalAt = null;
        }
    }
}

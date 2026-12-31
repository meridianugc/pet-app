using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace PocketPet
{
    /// Hounds that swim. Dray left them down there to guard what the Halvard was carrying. Their guns are no good in the water, so
    /// they circle just past your light, and one at a time they come in with their jaws open. A fist on its way out meets one; so does
    /// a torpedo, and the Torch.
    public partial class Life
    {
        enum DogDoes { Sleep, Circle, Rush, Reel, Dead }
        class SeaDog { public DrayHound Body; public Vector3 At, V, Aim; public float Hp, For, Next, Turn = 1, Beep; public DogDoes Now; public SuitMark Mark; public Renderer[] Skin; public Quaternion Face; public bool Bit; public Light Eyes; }
        const float DogWhole = 320, DogMid = 2.15f; readonly List<SeaDog> seaDogs = new List<SeaDog>(); readonly List<Vector3> swimPath = new List<Vector3>(); AudioSource dogVoice;
        int DogsLeft { get { int n = 0; foreach (var d in seaDogs) if (d.Now != DogDoes.Dead) n++; return n; } }

        SeaDog AddSeaDog(Vector3 at, float yaw, bool asleep)
        {
            at = mine.IceFree(at, 1.1f); var d = new SeaDog { At = at, Hp = DogWhole, Face = Quaternion.Euler(0, yaw, 0), Now = asleep ? DogDoes.Sleep : DogDoes.Circle, Next = Random.Range(3f, 6f), Turn = seaDogs.Count % 2 == 0 ? 1 : -1 };
            d.Body = DrayHound.Build(mine.transform, at, yaw, p => mine.MineFloor(p)); if (!d.Body.Ready) { Destroy(d.Body.gameObject); return null; } d.Body.Air = d.Body.Paddle = true; d.Body.Dark = asleep; d.Skin = System.Array.FindAll(d.Body.GetComponentsInChildren<Renderer>(true), r => r is MeshRenderer);
            d.Mark = new SuitMark { Where = () => d.At, Size = 1.6f, Alive = !asleep }; d.Mark.Hit = p => PitBlast(p, 4.2f, 170, 0.8f, 0); suitGoals.Add(d.Mark); seaDogs.Add(d); DogStands(d, 0); return d;
        }

        void WakeSeaDogs() { foreach (var d in seaDogs) if (d.Now == DogDoes.Sleep) { d.Now = DogDoes.Circle; d.Body.Dark = false; d.Mark.Alive = true; if (!suitGoals.Contains(d.Mark)) suitGoals.Add(d.Mark); d.For = 0; } DogSays(0.4f, 1); }
        void SeaDogsAway() { foreach (var d in seaDogs) { d.Mark.Alive = false; suitGoals.Remove(d.Mark); if (d.Body != null) Destroy(d.Body.gameObject); } seaDogs.Clear(); swimPath.Clear(); if (dogVoice != null) Destroy(dogVoice.gameObject); dogVoice = null; }
        void DogSays(float pitch, float loud) { if (dogVoice == null) { dogVoice = new GameObject("Hounds").AddComponent<AudioSource>(); dogVoice.transform.SetParent(transform, false); dogVoice.spatialBlend = 0; } dogVoice.pitch = pitch; var c = Resources.Load<AudioClip>("PocketPet/Audio/dog_growl"); if (c != null) dogVoice.PlayOneShot(c, loud); }

        SeaDog SeaDogAt(Vector3 p, float slack) { foreach (var d in seaDogs) if (d.Now != DogDoes.Dead && d.Now != DogDoes.Sleep && (p - d.At).sqrMagnitude < 25 && d.Body.Away(p) < slack) return d; return null; }

        void HurtSeaDog(SeaDog d, Vector3 at, float much, Vector3 push)
        {
            if (d.Now == DogDoes.Dead || d.Now == DogDoes.Sleep) return; d.Hp -= much; d.Body.Jolt(Mathf.Clamp(much / 60, 0.1f, 1.4f)); d.V += push; Bullets.Burst(at, Vector3.up, Vector3.down, Bullets.Kind.Metal, 1 + much / 60); if (much > 20) { Bubbles(at, 9, 0.3f, 0.09f); if (d.Now == DogDoes.Rush || much > 70) { d.Now = DogDoes.Reel; d.For = 0; } }
            if (d.Hp > 0) return; d.Now = DogDoes.Dead; d.For = 0; d.Mark.Alive = false; suitGoals.Remove(d.Mark); SeaBang(d.At, 1.1f); DogSays(0.3f, 0.9f); Hud.Say(DogsLeft == 0 ? "That was the last one." : DogsLeft == 1 ? "One left." : DogsLeft + " left.", Hud.Gold, 2);
        }
        /// Something went off near them.
        void BangSeaDogs(Vector3 at, float reach, float dmg) { foreach (var d in seaDogs.ToArray()) { float far = d.Body.Away(at); if (far < reach) HurtSeaDog(d, at, dmg * Mathf.Clamp01(1.2f - Mathf.Max(0, far) / reach) * 0.6f, (d.At - at).normalized * 5); } }

        void SeaDogsTick(float dt)
        {
            var me = SuitChest; if (swimPath.Count == 0 || (swimPath[swimPath.Count - 1] - me).sqrMagnitude > 4) { swimPath.Add(me); if (swimPath.Count > 90) swimPath.RemoveAt(0); }
            int busy = 0; foreach (var d in seaDogs) if (d.Now == DogDoes.Rush) busy++;
            foreach (var d in seaDogs)
            {
                d.For += dt; if (d.Now == DogDoes.Sleep) { DogStands(d, dt); continue; } var to = me - d.At; float far = to.magnitude, top = 6.5f, jaw = 0; var want = Vector3.zero; bool sees = mine.IceClear(d.At, me);
                switch (d.Now)
                {
                    case DogDoes.Dead:
                        d.V = Vector3.MoveTowards(d.V, Vector3.down * 0.9f, dt * 3); { var p = d.At + d.V * dt; if (mine.IceRoom(p, 0.6f)) d.At = p; else d.V = Vector3.zero; } d.Face = Quaternion.Slerp(d.Face, Quaternion.Euler(24, d.Face.eulerAngles.y, 118), dt * 0.5f); d.Body.Heat = Mathf.Lerp(1, 0, d.For / 4); d.Body.Dark = d.For > 4; d.Body.Paddle = false; d.Body.Jaw = 0.6f; if (d.For < 9 && Random_(dt * 9)) Bubbles(d.At, 2, 0.6f, 0.12f); DogStands(d, dt); continue;
                    case DogDoes.Reel: want = -to.normalized * 2; jaw = 0.5f; d.Face *= Quaternion.Euler(0, 0, Mathf.Sin(d.For * 9) * 60 * dt); if (d.For > 1.7f) { d.Now = DogDoes.Circle; d.For = 0; d.Next = Random.Range(2.5f, 4.5f); } break;
                    case DogDoes.Circle:
                        if (sees) { var flat = Flat(to).normalized; var side = Vector3.Cross(Vector3.up, flat) * d.Turn; want = side * 6 + to.normalized * Mathf.Clamp((far - 11) * 0.9f, -6, 7) + Vector3.up * (2.2f * Mathf.Sin(Time.time * 0.7f + d.Turn * 2 + seaDogs.IndexOf(d)) + (me.y - d.At.y) * 0.3f); if ((d.Next -= dt) < 0 && busy == 0 && !suitFell) { busy++; d.Now = DogDoes.Rush; d.For = 0; d.Bit = false; DogSays(0.62f, 0.9f); } }
                        else want = DogFollows(d, me) * 7;
                        break;
                    case DogDoes.Rush:
                        jaw = 1; top = d.For < 0.45f ? 1.5f : 14; want = (sees ? (to + suitFly.Vel * 0.25f).normalized : DogFollows(d, me)) * top; if (d.Bit || d.For > 4.2f) { d.Now = DogDoes.Circle; d.For = 0; d.Turn = -d.Turn; d.Next = Random.Range(2.8f, 5.5f) * Mathf.Lerp(0.65f, 1, DogsLeft / 3f); break; }
                        if (d.Body.Away(me) < 0.95f && !d.Bit)
                        {
                            d.Bit = true; var push = d.V.sqrMagnitude > 1 ? d.V.normalized : to.normalized;
                            if (Time.time - punchAt < 0.45f && Vector3.Dot(-to.normalized, SuitAhead) > 0) { punchDue = false; HurtSeaDog(d, d.Body.HeadAt, 95, -push * 9); PlayClip(CarSound.Any("crash"), 0.9f); Sfx("punch_big", 0.9f); Haptics.Hit(1); flyShake = Mathf.Max(flyShake, 0.7f); if (d.Now != DogDoes.Dead) { d.Now = DogDoes.Reel; d.For = 0; } break; }
                            PlayClip(CarSound.Any("crash"), 1); d.Body.Jolt(1); Bubbles(me, 16, 0.5f, 0.1f); bool held = SuitWound(17, me, d.At - push * 3); suitFly.Vel += push * (held ? 3 : 7); if (!held) { suitFly.Stagger = Mathf.Max(suitFly.Stagger, 0.35f); flyShake = Mathf.Max(flyShake, 0.9f); Haptics.Hit(1); } d.V = -push * 3 + Vector3.Cross(Vector3.up, push) * 6;
                        }
                        break;
                }
                // They keep out of each other's way, and out of the walls.
                foreach (var o in seaDogs) if (o != d) { var off = d.At - o.At; float gap = off.magnitude; if (gap < 5 && gap > 0.01f) want += off / gap * (5 - gap) * 1.6f; }
                want = DogSteers(d, want); d.V = Vector3.MoveTowards(d.V, Vector3.ClampMagnitude(want, top), dt * (d.Now == DogDoes.Rush ? 22 : 9)); var next = d.At + d.V * dt;
                if (mine.IceRoom(next, 1.05f) || !mine.IceRoom(d.At, 1.05f) && !mine.Ice(next)) d.At = next; else { bool moved = false; for (int i = 0; i < 3 && !moved; i++) { var one = d.At; one[i] = next[i]; if (mine.IceRoom(one, 1.05f)) { d.At = one; moved = true; } } d.V *= 0.6f; }
                if (d.V.sqrMagnitude > 0.3f && d.Now != DogDoes.Reel) d.Face = Quaternion.RotateTowards(d.Face, Quaternion.LookRotation(d.Now == DogDoes.Rush ? Vector3.Slerp(d.V.normalized, to.normalized, 0.4f) : d.V), dt * 160);
                d.Body.Jaw = Mathf.MoveTowards(d.Body.Jaw, jaw, dt * 5); d.Body.Eye = me; d.Body.Gun = d.At + d.Face * Vector3.forward * 20; d.Body.Heat = Mathf.Lerp(0.95f, 0.4f, d.Hp / DogWhole); if (d.V.magnitude > 5 && Random_(dt * 12)) Bubble(d.At - d.Face * Vector3.forward * 1.6f + Random.insideUnitSphere * 0.5f, d.V * 0.3f, Random.Range(0.04f, 0.12f)); DogStands(d, dt);
            }
        }

        void DogStands(SeaDog d, float dt) { d.Body.transform.SetPositionAndRotation(d.At - d.Face * Vector3.up * DogMid, d.Face); d.Body.Vel = d.V; d.Body.Tick(Mathf.Max(dt, 0.001f)); }

        /// Out of sight, it takes the way you took: the last bit of it that it can see.
        Vector3 DogFollows(SeaDog d, Vector3 me) { for (int i = swimPath.Count - 1; i >= 0; i -= 2) if (mine.IceClear(d.At, swimPath[i])) return (swimPath[i] - d.At).normalized; var h = mine.IceSpot("hatch") + Vector3.up * 5; return (h - d.At).normalized; }

        /// Straight on if there's room; otherwise the nearest way round.
        Vector3 DogSteers(SeaDog d, Vector3 want)
        {
            float v = want.magnitude; if (v < 0.2f) return want; var way = want / v; bool Open(Vector3 w) => mine.IceRoom(d.At + w * 1.6f, 1.05f) && mine.IceRoom(d.At + w * 3.2f, 1.05f); if (Open(way)) return want;
            var turn = Quaternion.LookRotation(way); foreach (float a in new[] { 35f, 65f, 95f }) for (int i = 0; i < 8; i++) { var w = turn * Quaternion.Euler(0, 0, i * 45 + (d.Turn > 0 ? 0 : 180)) * Quaternion.Euler(0, a, 0) * Vector3.forward; if (Open(w)) return w * v * 0.8f; } return want * 0.3f;
        }
    }
}

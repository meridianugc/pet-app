using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Splinters: finger-long missiles out of the shoulder plates. Hold the button and sweep the ring over things to
    /// mark them, let go and one goes to each; with nothing marked, three go where you're looking. Each one warms the
    /// cell. Nine practice targets float off the manor: six rafts and three balloons.
    public partial class Life
    {
        /// Something a Splinter can be sent to.
        class SuitMark { public Transform T; public Func<Vector3> Where; public Action<Vector3> Hit; public bool Alive = true; public float Back; public float Size = 2.5f; public Vector3 At => T != null ? T.position + Vector3.up * Lift : Where != null ? Where() : Vector3.zero; public float Lift; public bool Raft; public Vector3 Home; }

        const float SplinterFar = 900; int SplinterMost => SuitNow.Splinters;
        float splinters = 12, splinterAt = -9, markClock, raftFrom, raftTold = -99; bool suitAiming; int splinterSide = 1;
        readonly List<SuitMark> suitGoals = new List<SuitMark>(), locked = new List<SuitMark>(); readonly List<float> lockedAt = new List<float>(); readonly Queue<(SuitMark to, Vector3 at)> salvo = new Queue<(SuitMark, Vector3)>(); float salvoClock;

        class Splinter { public Transform T; public TrailRenderer Tail; public SuitMark To; public Vector3 Goal, V, Curl; public float Age; public bool On; }
        readonly List<Splinter> darts = new List<Splinter>(); GameObject raftRoot;

        void PressSplinters(bool down)
        {
            if (down) { if (!suitOn || suitFly.Stagger > 0) return; suitAiming = true; markClock = 0.08f; locked.Clear(); lockedAt.Clear(); return; }
            if (!suitAiming) return; suitAiming = false; if (!suitOn) return; int have = Mathf.FloorToInt(splinters);
            if (have == 0) { Sfx("ui_error_004", 0.35f); locked.Clear(); lockedAt.Clear(); return; }
            if (locked.Count > 0) foreach (var m in locked) salvo.Enqueue((m, m.At));
            else { var at = SuitAimAt(); for (int i = 0; i < Mathf.Min(3, have); i++) salvo.Enqueue((null, at + UnityEngine.Random.insideUnitSphere * 1.4f)); }
            salvoClock = 0;
        }

        /// What's in the middle of the screen: the ground, a wall, or a point far off.
        Vector3 SuitAimAt()
        {
            var c = Rig.Cam.transform; var p = c.position; var d = c.forward; float step = 1.5f;
            // The Hound isn't in the map of solid things: anywhere on it counts as it.
            if (RivalUp) { var to = RivalChest - p; float along = Vector3.Dot(to, d); if (along > 3 && (to - d * along).magnitude < 1.2f + along * 0.02f) return p + d * along; }
            if (HoundUp) { var to = hound.Middle - p; float along = Vector3.Dot(to, d); if (along > 3 && (to - d * along).magnitude < 1.5f + along * 0.02f && SuitSees(hound.Middle)) return p + d * along; }
            for (float s = suitInside ? 4 : suitCamBack + 3; s < SplinterFar; s += step) { var q = p + d * s; if (AirHit(q) || q.y < FlyFloor(q)) return q; step = Mathf.Min(6, step * 1.02f); }
            return p + d * SplinterFar;
        }

        bool SuitSees(Vector3 to) { var from = Rig.Cam.transform.position; var d = to - from; float far = d.magnitude; d /= Mathf.Max(far, 0.01f); for (float s = suitCamBack + 2; s < far - 5; s += 3) if (AirHit(from + d * s)) return false; return true; }

        void SplinterTick(float dt)
        {
            splinters = Mathf.Min(SplinterMost, splinters + dt / 1.2f); RaftTick(dt); locked.RemoveAll(m => !m.Alive); while (lockedAt.Count > locked.Count) lockedAt.RemoveAt(lockedAt.Count - 1);
            if (suitAiming && (markClock -= dt) < 0 && locked.Count < Mathf.FloorToInt(splinters))
            {
                SuitMark best = null; float least = 11 * Mathf.Deg2Rad; var c = Rig.Cam.transform;
                foreach (var m in suitGoals) { if (!m.Alive || locked.Contains(m)) continue; var to = m.At - c.position; float far = to.magnitude; if (far > SplinterFar || far < 6) continue; float off = Mathf.Acos(Mathf.Clamp(Vector3.Dot(to / far, c.forward), -1, 1)); if (off < least && SuitSees(m.At)) { least = off; best = m; } }
                if (best != null) { locked.Add(best); lockedAt.Add(Time.time); markClock = 0.11f; Sfx("ui_click_002", 0.4f); Haptics.Hit(0.2f); } else markClock = 0.05f;
            }
            salvoClock -= dt; while (salvo.Count > 0 && salvoClock <= 0) { var (to, at) = salvo.Dequeue(); Loose(to, at); salvoClock += 0.07f; if (salvo.Count == 0) { locked.Clear(); lockedAt.Clear(); } } if (salvo.Count == 0) salvoClock = Mathf.Max(0, salvoClock);
            foreach (var d in darts) if (d.On) DartTick(d, dt);
        }

        void Loose(SuitMark to, Vector3 at)
        {
            if (splinters < 1) return; splinters--; suitFly.Add(0.035f); splinterAt = Time.time; splinterSide = -splinterSide;
            var d = darts.Find(q => !q.On); if (d == null) { if (darts.Count >= 28) return; d = MakeDart(); darts.Add(d); }
            var side = Quaternion.Euler(0, suitFly.Yaw, 0) * Vector3.right * splinterSide; var from = suit.Rack(splinterSide); d.T.position = from; d.On = true; d.To = to; d.Goal = at; d.Age = 0;
            var look = Rig.Cam.transform.forward; float wild = Tunnels ? 0.12f : 1; d.V = suitFly.Vel + (side * UnityEngine.Random.Range(9, 17) + Vector3.up * UnityEngine.Random.Range(7, 15)) * wild + look * (Tunnels ? 40 : 22); d.Curl = UnityEngine.Random.insideUnitSphere * 34 * wild; d.T.rotation = Quaternion.LookRotation(d.V); d.T.gameObject.SetActive(true); if (UnderSea) { d.V = suitFly.Vel * 0.5f + side * 3 + look * 9; d.Curl *= 0.15f; } d.Tail.colorGradient = UnderSea ? Wake : Flame; d.Tail.Clear(); d.Tail.emitting = true;
            PlayClip(AirSounds.Clip("suit_launch"), 0.42f); Haptics.Hit(0.3f); flyShake = Mathf.Max(flyShake, 0.14f); Bullets.Burst(from, side + Vector3.up, side, Bullets.Kind.Soft, 0.5f);
        }

        /// What it leaves behind it: fire and smoke in the air, a white line of froth in the water.
        static Gradient Trail_(params (Color c, float a, float at)[] k) { var g = new Gradient(); g.SetKeys(System.Array.ConvertAll(k, q => new GradientColorKey(q.c, q.at)), System.Array.ConvertAll(k, q => new GradientAlphaKey(q.a, q.at))); return g; }
        static readonly Gradient Flame = Trail_((new Color(1, 0.94f, 0.8f), 1, 0), (new Color(1, 0.6f, 0.22f), 1, 0.12f), (new Color(0.9f, 0.88f, 0.86f), 0.75f, 0.25f), (new Color(0.8f, 0.8f, 0.8f), 0, 1)), Wake = Trail_((new Color(0.85f, 1, 1), 0.6f, 0), (new Color(0.5f, 0.8f, 0.85f), 0.3f, 0.3f), (new Color(0.3f, 0.6f, 0.65f), 0, 1));

        Splinter MakeDart()
        {
            var g = new GameObject("Splinter"); g.transform.SetParent(transform, false); var k = new Kit(); var body = Shapes.Mat(Shapes.Hex("#26282D"), 0.6f); k.Tube(body, new Vector3(0, 0, -0.16f), new Vector3(0, 0, 0.14f), 0.032f, 8); k.Tube(Shapes.Mat(Shapes.Hex("#E9E4D8"), 0.5f), new Vector3(0, 0, 0.14f), new Vector3(0, 0, 0.26f), 0.032f, 8, true, 0.004f);
            for (int i = 0; i < 2; i++) k.Box(body, new Vector3(0, 0, -0.12f), i == 0 ? new Vector3(0.15f, 0.008f, 0.07f) : new Vector3(0.008f, 0.15f, 0.07f)); k.Disc(Shapes.Glow(Shapes.Hex("#FFC27A")), new Vector3(0, 0, -0.165f), 0.03f, 8); k.Build(g.transform, "Body", false); foreach (var r in g.GetComponentsInChildren<Renderer>()) r.gameObject.layer = 2;
            var t = new GameObject("Tail") { layer = 1 }.AddComponent<TrailRenderer>(); t.transform.SetParent(g.transform, false); t.transform.localPosition = Vector3.back * 0.2f; t.time = 1.3f; t.minVertexDistance = 0.5f; t.sharedMaterial = Suit.Soft(false); t.widthMultiplier = 0.95f; t.widthCurve = new AnimationCurve(new Keyframe(0, 0.3f), new Keyframe(0.12f, 0.45f), new Keyframe(1, 1)); t.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            t.colorGradient = Flame;
            g.SetActive(false); return new Splinter { T = g.transform, Tail = t };
        }

        void DartTick(Splinter d, float dt)
        {
            d.Age += dt; if (d.To != null && d.To.Alive) d.Goal = d.To.At;
            if (d.Age > 0.22f)
            {
                var to = d.Goal - d.T.position; float far = to.magnitude, v = Mathf.MoveTowards(d.V.magnitude, UnderSea ? 40 : 175, dt * (UnderSea ? 60 : 210)), k = Mathf.Clamp01((d.Age - 0.22f) / 0.5f); var curl = d.Curl * Mathf.Clamp01(1.4f - d.Age) * Mathf.Clamp01(far / 60);
                d.V = Vector3.RotateTowards(d.V, to / Mathf.Max(far, 0.01f) * v + curl, dt * Mathf.Lerp(2, 9, k) * Mathf.Max(1, 60 / Mathf.Max(far, 8)), 9999).normalized * v;
            }
            else if (!UnderSea) d.V += Vector3.down * 9 * dt;
            if (UnderSea && Random_(dt * 45)) Bubble(d.T.position - d.V.normalized * 0.3f, Vector3.zero, UnityEngine.Random.Range(0.05f, 0.13f));
            var was = d.T.position; float go = d.V.magnitude * dt; int n = Mathf.Max(1, Mathf.CeilToInt(go / 1.5f)); float reach = d.To != null && d.To.Alive ? d.To.Size : 1;
            for (int i = 1; i <= n; i++)
            {
                var p = Vector3.Lerp(was, was + d.V * dt, i / (float)n); float floor = FlyFloor(p); bool near = (p - d.Goal).sqrMagnitude < reach * reach;
                if (!near && p.y > floor && !(HoundUp && d.Age > 0.3f && hound.Away(p) < 0.2f) && !(UnderSea && d.Age > 0.2f && SeaDogAt(p, 0.3f) != null) && !(d.Age > 0.2f && (RivalAt(p, 0.4f) || ThingAt(p, 0.2f) != null)) && (d.Age < 0.3f || !AirHit(p)) && d.Age < 7) continue;
                d.T.position = p; Boom(d, p, floor, near); return;
            }
            d.T.SetPositionAndRotation(was + d.V * dt, Quaternion.LookRotation(d.V));
        }

        void Boom(Splinter d, Vector3 at, float floor, bool near)
        {
            d.On = false; d.Tail.emitting = false; d.T.gameObject.SetActive(false); float far = (at - Rig.Cam.transform.position).magnitude; if (d.Age >= 7 && !near) { Flames.Blast(at, 0.6f, -60); return; }
            if (near && d.To != null && d.To.Alive) { d.To.Hit?.Invoke(at); return; }
            var low = at; low.y = 0; if (at.y < floor + 3 && at.y < 3 && FlySurface(low) == 1) { SuitSplash(at, 2.2f); PlayClip(CarSound.Any("thud"), Mathf.Clamp01(0.7f - far / 700)); return; }
            foreach (var th in airThings.ToArray()) if (th.On && th.Away(at) < 2) { th.Hurt(at, 40, HurtBy.Splinter); break; } if (RivalAt(at, 2)) HurtRival(at, 34); if (HoundUp && hound.Away(at) < 2.5f) HoundHit(at, 26, HurtBy.Splinter);
            if (InMine) { PitBlast(at, 4.2f, 170, 0.8f, 0.9f); return; }
            // In town it's as real as any other explosion; out in the hills there's nobody to hurt.
            if (Town.World.Contains(new Vector2(at.x, at.z)) && !Dunes.OnSand(at) && at.y < floor + 6 && floor < 1.5f) Blow(at, 7, 150, true, 1.15f);
            else { Flames.Blast(at, 1.3f, at.y < floor + 2 ? floor : -60); Sfx("blast", Mathf.Clamp01(1.1f - far / 600)); }
            if (far < 60) flyShake = Mathf.Max(flyShake, Mathf.Lerp(0.8f, 0.1f, far / 60));
        }

        void SplintersAway() { foreach (var d in darts) if (d.T != null) Destroy(d.T.gameObject); darts.Clear(); salvo.Clear(); locked.Clear(); lockedAt.Clear(); suitAiming = false; if (suitDust != null) Destroy(suitDust.gameObject); suitDust = null; }

        // ---------- Practice targets ----------

        static readonly (float x, float z, float up)[] RaftSpots = { (-330, -1010, 0), (-210, -1060, 0), (-90, -1010, 0), (20, -1090, 0), (-150, -1180, 0), (-290, -1210, 0), (-250, -1110, 46), (-60, -1140, 78), (-360, -1140, 110) };

        void SetUpRafts()
        {
            RaftsAway(); raftRoot = new GameObject("Practice targets"); raftRoot.transform.SetParent(transform, false); raftFrom = -1; splinters = SplinterMost;
            var white = Shapes.Mat(Shapes.Hex("#F2EEE4"), 0.35f); var orange = Shapes.Mat(Shapes.Hex("#FF6A1F"), 0.4f); var dark = Shapes.Mat(Shapes.Hex("#2B2E34"), 0.4f); var wood = Shapes.Mat(Shapes.Hex("#8A6B4A"), 0.2f); GameObject raft = null, balloon = null;
            foreach (var (x, z, up) in RaftSpots)
            {
                ref var made = ref (up > 0 ? ref balloon : ref raft); GameObject g;
                if (made == null)
                {
                    var k = new Kit();
                    if (up > 0)
                    {
                        const int R = 9, S = 20; for (int i = 0; i < R; i++) for (int j = 0; j < S; j++)
                        {
                            // A balloon: round on top, drawn in toward the mouth.
                            Vector3 P(int a, int b) { float t = a * Mathf.PI / R, u = b * Mathf.PI * 2 / S, r = 2.3f * Mathf.Sin(t) * (t > Mathf.PI / 2 ? Mathf.Lerp(1, 0.72f, (t - Mathf.PI / 2) / (Mathf.PI / 2)) : 1); return new Vector3(Mathf.Cos(u) * r, 2.5f * Mathf.Cos(t) * (t > Mathf.PI / 2 ? 1.25f : 1), Mathf.Sin(u) * r); }
                            k.Quad(j / 2 % 2 == 0 ? orange : white, P(i, j), P(i, j + 1), P(i + 1, j + 1), P(i + 1, j), Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
                        }
                        k.Tube(dark, new Vector3(0, -3.1f, 0), new Vector3(0, -6.2f, 0), 0.02f, 5); k.Box(dark, new Vector3(0, -6.5f, 0), new Vector3(0.6f, 0.6f, 0.6f)); k.Box(orange, new Vector3(0, -6.17f, 0), new Vector3(0.64f, 0.08f, 0.64f));
                    }
                    else
                    {
                        // Oil drums under planks, and a painted board on two posts that shows from every side as a cross.
                        for (int i = -1; i <= 1; i += 2) for (int j = -1; j <= 1; j++) k.Tube(orange, new Vector3(j * 1.7f - 0.6f, 0.12f, i * 1.5f), new Vector3(j * 1.7f + 0.6f, 0.12f, i * 1.5f), 0.36f, 14);
                        for (int i = 0; i < 9; i++) k.Box(wood, new Vector3(0, 0.52f, -2 + i * 0.5f), new Vector3(5.2f, 0.08f, 0.44f)); k.Tube(dark, new Vector3(0, 0.5f, 0), new Vector3(0, 4.9f, 0), 0.07f, 8);
                        foreach (float yaw in new[] { 0f, 90f }) { var q = Quaternion.Euler(0, yaw, 0); float[] rs = { 1.7f, 1.25f, 0.8f, 0.35f }; for (int i = 0; i < 4; i++) foreach (int e in new[] { -1, 1 }) { var m = i % 2 == 0 ? orange : white; float d = e * (0.05f + i * 0.012f); const int S = 28; for (int a = 0; a < S; a++) { Vector3 P(int b) { float t = b * Mathf.PI * 2 / S * e; return q * new Vector3(Mathf.Cos(t) * rs[i], 2.9f + Mathf.Sin(t) * rs[i], d); } var o = q * new Vector3(0, 2.9f, d); k.Tri(m, o, P(a + 1), P(a), Vector2.zero, Vector2.right, Vector2.up); } } }
                    }
                    g = k.Build(raftRoot.transform, up > 0 ? "Balloon" : "Raft"); made = g;
                }
                else g = Instantiate(made, raftRoot.transform, false);
                var home = new Vector3(x, up > 0 ? up : PocketPet.Town.OceanY, z); g.transform.position = home; g.transform.localScale = Vector3.one * 1.8f; g.transform.rotation = Quaternion.Euler(0, (x * 7 + z * 3) % 90, 0);
                var mark = new SuitMark { T = g.transform, Lift = up > 0 ? 0 : 4.9f, Raft = true, Size = 4, Home = home }; mark.Hit = at => RaftHit(mark, at); suitGoals.Add(mark);
            }
        }

        void RaftsAway() { suitGoals.RemoveAll(m => m.Raft); if (raftRoot != null) { foreach (var f in raftRoot.GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh != null) Destroy(f.sharedMesh); Destroy(raftRoot); } raftRoot = null; }

        SuitMark NextRaft() { SuitMark best = null; float least = 1e9f; foreach (var m in suitGoals) { if (!m.Alive || !m.Raft) continue; float d = (m.At - suitFly.Pos).sqrMagnitude; if (d < least) { least = d; best = m; } } return best; }

        void RaftHit(SuitMark m, Vector3 at)
        {
            m.Alive = false; m.Back = Time.time + 40; m.T.gameObject.SetActive(false); float far = (at - Rig.Cam.transform.position).magnitude; bool wet = m.Home.y < 2;
            Flames.Blast(at, wet ? 3.4f : 3, -60); if (wet) SuitSplash(at, 3.6f); Sfx("blast", Mathf.Clamp01(1.15f - far / 700)); Sfx("blast_b", Mathf.Clamp01(0.8f - far / 700)); Haptics.Hit(Mathf.Clamp01(1 - far / 500)); Bullets.Burst(at, Vector3.up, Vector3.down, Bullets.Kind.Stone, 4);
            if (raftFrom < 0) raftFrom = Time.time; int left = suitGoals.FindAll(q => q.Raft && q.Alive).Count; if (left > 0) return;
            float took = Time.time - raftFrom; raftFrom = -1; bool best = Save.suitBest <= 0 || took < Save.suitBest; if (best) Save.suitBest = took; Hud.Say("All nine in " + took.ToString("0.0") + " s" + (best ? ". Your best." : ". Best: " + Save.suitBest.ToString("0.0") + " s."), Hud.Gold, 4); Sfx("jingle_money", 0.4f);
            foreach (var q in suitGoals) if (q.Raft) q.Back = Time.time + 6;
        }

        void RaftTick(float dt)
        {
            float t = Time.time; int i = 0;
            foreach (var m in suitGoals)
            {
                if (!m.Raft || m.T == null) continue; i++; bool wet = m.Home.y < 2;
                if (!m.Alive) { if (t < m.Back) continue; m.Alive = true; m.T.gameObject.SetActive(true); }
                m.T.position = m.Home + new Vector3(wet ? 0 : Mathf.Sin(t * 0.21f + i) * 7, Mathf.Sin(t * (wet ? 1.1f : 0.5f) + i * 1.7f) * (wet ? 0.14f : 1.6f), wet ? 0 : Mathf.Cos(t * 0.17f + i) * 7); if (wet) m.T.rotation = Quaternion.Euler(Mathf.Sin(t * 0.9f + i) * 2.6f, m.T.eulerAngles.y, Mathf.Cos(t * 0.8f + i * 2) * 2.6f);
            }
            // A round nobody finished: the clock starts over.
            if (raftFrom >= 0 && t - raftFrom > 38) { raftFrom = -1; foreach (var m in suitGoals) if (m.Raft && !m.Alive) m.Back = t; }
        }
    }
}

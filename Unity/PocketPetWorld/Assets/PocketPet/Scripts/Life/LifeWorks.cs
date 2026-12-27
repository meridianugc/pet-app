using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace PocketPet
{
    /// Work on the street, a new spot every day: a road crew with a lane coned off and somebody turning a STOP sign at
    /// each end, a family moving in with everything they own on a truck, and now and then two drivers who just met the
    /// hard way. Traffic is led round all of it (TrafficWorks.cs).
    public partial class Life
    {
        /// Somebody at work: walks from spot to spot, then does the next thing.
        internal class Hand
        {
            public Avatar A; public PocketPet.Gesture G; public readonly Queue<Vector3> Way = new Queue<Vector3>(); public float Pace = 1.35f, Wait; public Action Then; string clip;
            public void Play(string c) { if (clip == c && A.Current == c) return; clip = c; A.Play(c, false, true); }
            public void Turn(Vector3 to, float dt, float speed = 260) { to.y = 0; if (to.sqrMagnitude > 1e-4f) A.transform.rotation = Quaternion.RotateTowards(A.transform.rotation, Quaternion.LookRotation(to), speed * dt); }
            /// True while there's walking left to do.
            public bool Walks(float dt)
            {
                if (A == null || A.Limp || Scared.On(A)) return true;
                if (Way.Count == 0) { Play("idle"); if ((Wait -= dt) < 0 && Then != null) { var t = Then; Then = null; t(); } return false; }
                var d = Way.Peek() - A.transform.position; float y = d.y; d.y = 0; float left = d.magnitude; if (left < 0.06f) { Way.Dequeue(); return true; }
                Turn(d, dt, 380); var p = A.transform.position + d / left * Mathf.Min(left, Pace * dt); p.y += y * Mathf.Min(1, Pace * dt / left); A.transform.position = p; Play(Pace > 2.3f ? "run" : "walk"); return true;
            }
        }

        class Cone { public Transform T; public Vector3 V, Spin; public bool Away; public float Y; }
        internal class Works
        {
            public string Kind; public int Day; public Vector3 At, Dir; public float Long; public bool Found; public GameObject Root; public Traffic.Block Block; public WalkNet.Place House; public readonly List<Hand> Hands = new List<Hand>();
            public Transform[] Paddles; public AudioSource Sound; public Transform Hammer; public float T, Burst; public bool Loud; public int Boxes;
            public Vector3 In(float x, float y, float z) => At + new Vector3(Dir.z, 0, -Dir.x) * x + Dir * z + Vector3.up * y;
        }
        internal Works roadCrew = new Works { Kind = "road" }, movers = new Works { Kind = "movers" }; readonly List<Cone> cones = new List<Cone>(); float worksClock; internal float WorksNear = 110;

        Hand NewHand(Transform parent, string model, int skin, int hair, int top, int bottom, Vector3 at, float yaw, string name)
        {
            var a = Avatar.Spawn(parent, model, skin, hair, top, bottom, name); a.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); a.AutoLook = true; a.Play("idle", true, true);
            return new Hand { A = a, G = a.gameObject.AddComponent<PocketPet.Gesture>() };
        }

        Thing TapOn(Hand h, string id, string title, params Act[] acts)
        {
            var col = h.A.gameObject.AddComponent<CapsuleCollider>(); col.center = V3(0, 0.85f, 0); col.height = 1.7f; col.radius = 0.4f;
            var t = h.A.gameObject.AddComponent<Thing>(); t.Id = id; t.Title = title; t.Dynamic = true; t.Follow = h.A.transform; t.Refresh(); foreach (var a in acts) t.Add(a); return t;
        }

        void WorksTick(float dt)
        {
            if (Traffic == null || Town.Net == null || !Town.Net.Ready) return;
            BumpTick(dt); float hour = Save.minute / 60; var me = Rig.Cam.transform.position;
            if ((worksClock -= dt) <= 0)
            {
                worksClock = 0.5f;
                WorksPlace(roadCrew, 15, Careers.IsWorkday(Save.day) && hour >= 8 && hour < 17 && Weather.Rain < 0.3f, me, RoadCrew);
                WorksPlace(movers, 11, Save.day % 3 == 1 && hour >= 9 && hour < 16 && Weather.Rain < 0.12f, me, Movers);
            }
            if (roadCrew.Root != null) RoadCrewTick(roadCrew, dt);
            if (movers.Root != null) foreach (var h in movers.Hands) h.Walks(dt);
        }

        /// Finds today's spot, and puts it there or takes it away while you can't see.
        void WorksPlace(Works w, float room, bool open, Vector3 me, Action<Works> build)
        {
            float d = w.Found ? Flat(w.At - me).magnitude : 1e9f; bool seen = w.Found && d < 200 && InView(w.At);
            if (w.Root != null) { if (d > 230 || (!open || w.Day != Save.day) && (!seen || d > 90)) ClearWorks(w); return; }
            if (!open) return;
            if (!w.Found || w.Day != Save.day || d > 700)
            {
                w.Found = false; w.Day = Save.day;
                if (w.Kind == "road") w.Found = Traffic.LaneSpot(me, room, WorksNear, me, out w.At, out w.Dir);
                else
                {
                    var homes = Town.Net.Places.FindAll(p => p.Ok && p.K == WalkNet.Kind.Home && p.Trade != "lobby" && Mathf.Abs(p.Door.y) < 3 && Flat(p.Door - me).magnitude > WorksNear * 0.8f && Flat(p.Door - me).magnitude < 420); homes.Sort((a, b) => (a.Door - me).sqrMagnitude.CompareTo((b.Door - me).sqrMagnitude));
                    for (int i = 0; i < homes.Count && i < 8 && !w.Found; i++) if (Traffic.LaneSpot(homes[i].Walk, room, WorksNear * 0.6f, me, out w.At, out w.Dir, 15)) { w.Found = true; w.House = homes[i]; }
                }
                w.Long = room; if (!w.Found) worksClock = 6; return;
            }
            if (d < 170 && (d > 100 || !seen)) build(w);
        }

        void ClearWorks(Works w)
        {
            if (w.Block != null) Traffic.Blocks.Remove(w.Block); w.Block = null; if (w.Root != null) Destroy(w.Root); w.Root = null; w.Hands.Clear(); w.Paddles = null; w.Sound = null; w.Hammer = null;
            if (w.Kind == "road") cones.Clear();
        }

        // ---------- The road crew ----------

        void RoadCrew(Works w)
        {
            w.Root = new GameObject("Road crew"); var root = w.Root.transform; root.SetParent(Town.transform, false); root.SetPositionAndRotation(w.At, Quaternion.LookRotation(w.Dir)); float yaw = root.eulerAngles.y;
            w.Block = new Traffic.Block { A = w.At, Dir = w.Dir, Long = w.Long }; Traffic.Blocks.Add(w.Block);
            var orange = Mt("#F26A1B", 0.45f); var white = Mt("#F3F1EA", 0.5f); var black = Mt("#17181B", 0.4f); var steel = Mt("#A9AEB4", 0.75f); var wood = Mt("#B98A5E", 0.25f);
            // Eighteen inches of orange with two white collars, and a black foot.
            GameObject first = null;
            void AddCone(float x, float z)
            {
                if (first == null) first = FolkKit(root, "Cone", k =>
                {
                    k.Box(black, V3(0, 0.018f, 0), V3(0.38f, 0.036f, 0.38f), 0, 0.5f, true, true); k.Tube(orange, V3(0, 0.03f, 0), V3(0, 0.72f, 0), 0.135f, 16, true, 0.03f);
                    k.Tube(white, V3(0, 0.36f, 0), V3(0, 0.47f, 0), 0.0905f, 16, false, 0.0735f); k.Tube(white, V3(0, 0.53f, 0), V3(0, 0.60f, 0), 0.0645f, 16, false, 0.0535f);
                });
                var go = cones.Count == 0 ? first : Instantiate(first, root); go.transform.localPosition = V3(x, 0.02f, z); go.transform.localRotation = Quaternion.Euler(0, x * 77 + z * 31, 0); cones.Add(new Cone { T = go.transform, Y = go.transform.position.y });
            }
            cones.Clear(); for (int i = 0; i < 5; i++) AddCone(1.25f - i * 0.62f, -8 + i * 1.9f); for (float z = 2.4f; z < w.Long; z += 2.6f) AddCone(-1.35f, z); for (int i = 0; i < 3; i++) AddCone(-1.1f + i * 1.1f, w.Long + 0.4f + i * 1.3f);

            FolkKit(root, "Dug-up road", k =>
            {
                var dirt = Mt("#4B3A2C", 0.1f); var gravel = Mt("#8C8579", 0.15f); var tar = Mt("#232427", 0.2f); var rng = new System.Random(w.Day);
                // The patch they've opened, ragged at the edges, slabs of old road stacked by the curb, and a heap of gravel.
                var edge = new Vector3[14]; for (int i = 0; i < 14; i++) { float a = i / 14f * Mathf.PI * 2, r = 0.86f + 0.2f * (float)rng.NextDouble(); edge[i] = V3(Mathf.Cos(a) * 0.95f * r - 0.05f, 0.032f, Mathf.Sin(a) * 1.7f * r + 5.2f); }
                for (int i = 0; i < 14; i++) k.Tri(dirt, V3(-0.05f, 0.03f, 5.2f), edge[(i + 1) % 14], edge[i], Vector2.zero, Vector2.up, Vector2.one);
                for (int i = 0; i < 26; i++) { float a = (float)rng.NextDouble() * 6.28f, r = 0.8f + (float)rng.NextDouble() * 0.45f, s = 0.05f + (float)rng.NextDouble() * 0.13f; k.Box(i % 3 == 0 ? dirt : tar, V3(Mathf.Cos(a) * r * 0.95f, 0.04f + s * 0.2f, Mathf.Sin(a) * r * 1.6f + 5.2f), V3(s * 1.3f, s * 0.6f, s), Quaternion.Euler((float)rng.NextDouble() * 24, a * 57, (float)rng.NextDouble() * 24), Vector2.one * 0.5f, true, true); }
                for (int i = 0; i < 7; i++) k.Box(tar, V3(1.0f + (i % 2) * 0.2f, 0.07f + (i / 2) * 0.09f, 1.9f + (i % 3) * 0.32f), V3(0.6f, 0.08f, 0.45f), Quaternion.Euler(i * 5 % 9 - 4, i * 47, i * 7 % 11 - 5), Vector2.one * 0.5f, true, true);
                k.Tube(gravel, V3(0.75f, 0.02f, 8.4f), V3(0.75f, 0.42f, 8.4f), 0.75f, 18, true, 0.16f); k.Tube(gravel, V3(0.75f, 0.42f, 8.4f), V3(0.72f, 0.54f, 8.42f), 0.16f, 12, true, 0.02f);
                for (int i = 0; i < 40; i++) { float a = (float)rng.NextDouble() * 6.28f, r = 0.55f + (float)rng.NextDouble() * 0.5f, s = 0.03f + (float)rng.NextDouble() * 0.05f; k.Box(gravel, V3(0.75f + Mathf.Cos(a) * r, 0.02f + Mathf.Max(0, 0.78f - r) * 0.6f, 8.4f + Mathf.Sin(a) * r), V3(s, s * 0.7f, s), Quaternion.Euler(i * 31, i * 57, i * 13), Vector2.one * 0.5f, true, true); }
                // A shovel left standing in the heap.
                k.Tube(wood, V3(0.62f, 0.35f, 8.3f), V3(0.3f, 1.42f, 8.05f), 0.016f, 8); k.Tube(steel, V3(0.23f, 1.40f, 8.05f), V3(0.37f, 1.46f, 8.05f), 0.014f, 8);
            });
            // A striped barrier before the hole, and the diamond with the digging man at each end.
            FolkKit(root, "Barrier", k => { foreach (int s in new[] { -1, 1 }) { k.Tube(steel, V3(s * 0.75f, 0.02f, 1.1f), V3(s * 0.75f, 1.05f, 1.32f), 0.022f, 8); k.Tube(steel, V3(s * 0.75f, 0.02f, 1.6f), V3(s * 0.75f, 1.05f, 1.36f), 0.022f, 8); } foreach (float y in new[] { 0.55f, 0.92f }) { k.Box(white, V3(0, y, 1.27f), V3(1.8f, 0.2f, 0.03f), 0, 0.5f, true, true); for (int i = 0; i < 6; i++) k.Box(orange, V3(-0.75f + i * 0.3f, y, 1.265f), V3(0.13f, 0.196f, 0.034f), Quaternion.Euler(0, 0, -18), Vector2.one * 0.5f, true, true); } });
            void Diamond(Vector3 at, float turn)
            {
                var go = FolkKit(root, "Works ahead", k =>
                {
                    var flat = Quaternion.Euler(0, 0, 45); k.Box(black, V3(0, 1.35f, 0), V3(0.86f, 0.86f, 0.012f), flat, Vector2.one * 0.5f, true, true); k.Box(orange, V3(0, 1.35f, -0.006f), V3(0.81f, 0.81f, 0.012f), flat, Vector2.one * 0.5f, true, true);
                    void Bit(float x, float y, float sx, float sy, float a) => k.Box(black, V3(x, 1.35f + y, -0.0135f), V3(sx, sy, 0.004f), Quaternion.Euler(0, 0, a), Vector2.one * 0.5f, true, true);
                    k.Tube(black, V3(-0.05f, 1.55f, -0.0115f), V3(-0.05f, 1.55f, -0.016f), 0.05f, 16); Bit(-0.085f, 0.09f, 0.075f, 0.2f, -24); Bit(-0.15f, -0.09f, 0.05f, 0.2f, -14); Bit(-0.055f, -0.09f, 0.05f, 0.21f, 20); Bit(0.02f, 0.09f, 0.19f, 0.035f, -38); Bit(0.07f, -0.02f, 0.4f, 0.022f, -52); foreach (int i in new[] { 0, 1, 2 }) Bit(0.22f, -0.17f + i * 0.035f, 0.17f - i * 0.055f, 0.036f, 0);
                    k.Tube(steel, V3(0, 1.0f, 0.02f), V3(0, 0.02f, 0.45f), 0.018f, 8); foreach (int s in new[] { -1, 1 }) k.Tube(steel, V3(0, 1.0f, 0.02f), V3(s * 0.42f, 0.02f, -0.12f), 0.018f, 8);
                }); go.transform.localPosition = at; go.transform.localRotation = Quaternion.Euler(0, turn, 0);
            }
            Diamond(V3(1.2f, 0, -10.6f), 0); Diamond(V3(-4.9f, 0, w.Long + 12.5f), 180);

            var truck = Car.Spawn(root, new Car.Model { Brand = "", Name = "bl-hauler", Kit = "bl-hauler", TopSpeed = 14, Paint = "#E8A020" }, w.In(0, 0, 12.2f), yaw, "bl-hauler", 2.2f); truck.Ai = truck.InTheWay = true;

            // Four of them, in yellow with hats on: the hammer, the one who watches, and a flagger at each end.
            var h0 = NewHand(root, "Casual3_Male", 3, 2, 107, 1, w.In(0.15f, 0.02f, 3.55f), yaw, "Jackhammer"); var h1 = NewHand(root, "Casual_Bald", 1, 0, 107, 4, w.In(1.0f, 0.02f, 7.0f), yaw + 205, "Foreman");
            var h2 = NewHand(root, "Casual3_Female", 4, 3, 107, 1, w.In(2.0f, 0.02f, -9.6f), yaw + 180, "Flagger"); var h3 = NewHand(root, "Casual2_Male", 2, 5, 107, 2, w.In(-5.8f, 0.02f, w.Long + 10.6f), yaw, "Flagger");
            w.Hands.AddRange(new[] { h0, h1, h2, h3 }); foreach (var h in w.Hands) HardHat(h.A);
            w.Hammer = FolkKit(root, "Jackhammer", k => { k.Tube(steel, V3(0, 0, 0), V3(0, 0.36f, 0), 0.017f, 8); k.Tube(orange, V3(0, 0.34f, 0), V3(0, 0.44f, 0), 0.035f, 12, true, 0.062f); k.Tube(orange, V3(0, 0.44f, 0), V3(0, 0.86f, 0), 0.062f, 14); k.Tube(black, V3(0, 0.86f, 0), V3(0, 0.96f, 0), 0.05f, 12); k.Tube(black, V3(-0.23f, 0.97f, 0), V3(0.23f, 0.97f, 0), 0.019f, 10); k.Tube(black, V3(0.05f, 0.80f, 0.05f), V3(0.3f, 0.3f, 0.5f), 0.014f, 7); k.Tube(black, V3(0.3f, 0.3f, 0.5f), V3(0.7f, 0.02f, 1.6f), 0.014f, 7); k.Tube(black, V3(0.7f, 0.02f, 1.6f), V3(0.6f, 0.02f, 6.1f), 0.014f, 7); }).transform;
            w.Sound = w.Hammer.gameObject.AddComponent<AudioSource>(); w.Sound.clip = Resources.Load<AudioClip>("PocketPet/Places/jackhammer"); w.Sound.loop = true; w.Sound.spatialBlend = 1; w.Sound.minDistance = 3; w.Sound.maxDistance = 70; w.Sound.rolloffMode = AudioRolloffMode.Linear; w.Sound.volume = 0; w.Sound.dopplerLevel = 0; w.Sound.Play();
            h1.G.Set(PocketPet.Gesture.Kind.Arms);
            w.Paddles = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                var p = FolkKit(root, "Stop or slow", k =>
                {
                    var red = Mt("#C3231C", 0.5f); k.Tube(wood, V3(0, -0.95f, 0), V3(0, 0.4f, 0), 0.015f, 8); k.Tube(white, V3(0, 0.62f, -0.003f), V3(0, 0.62f, -0.008f), 0.265f, 8); k.Tube(red, V3(0, 0.62f, -0.004f), V3(0, 0.62f, -0.010f), 0.245f, 8);
                    k.Box(orange, V3(0, 0.62f, 0.006f), V3(0.36f, 0.36f, 0.008f), Quaternion.Euler(0, 0, 45), Vector2.one * 0.5f, true, true);
                }).transform; FolkText(p, V3(0, 0.62f, -0.013f), "STOP", "#FFFFFF", 0.4f, 0.16f, 0); FolkText(p, V3(0, 0.62f, 0.014f), "SLOW", "#17181B", 0.4f, 0.13f, 180); w.Paddles[i] = p;
            }
            TapOn(h1, "road-foreman", "Foreman",
                new Act { Name = "How long will this take?", Minutes = 0.4f, Main = Need.Social, Gain = 5, Line = "How long's this going to take?", OnDone = l => l.NpcLine(h1.A, OneOf("Tomorrow. It's always tomorrow.", "We dug it up to find out why it was dug up.", "Union says I can't answer that."), 3.4f) },
                new Act { Name = "Coffee for the crew · $15", Cost = 15, Minutes = 0.5f, Main = Need.Social, Gain = 20, Line = "Coffee's on me.", OnDone = l => { l.NpcLine(h1.A, "You're alright! Hey, coffee!", 3); foreach (var h in w.Hands) if (h != h1) l.StartCoroutine(l.SayLater(h.A, Random.Range(1f, 2.5f), OneOf("Thank you!", "Legend!", "You're the best!"))); l.StreetLikes(2); } },
                new Act { Name = "Try the jackhammer", Minutes = 3, Main = Need.Fun, Gain = 300, Trains = Skill.Fitness, Xp = 20, Line = "Can I have a go?", OnDone = l => { l.NpcLine(h1.A, OneOf("Keep your toes back. Your TOES!", "Not bad. Want a job?", "Alright, that's enough, that's a gas line."), 3.6f); l.You.Look.Play("victory", true); } });
        }

        /// A yellow shell with a brim, sized to the head it's on.
        void HardHat(Avatar a)
        {
            Transform head = null; foreach (var t in a.GetComponentsInChildren<Transform>()) if (t.name == "Head") { head = t; break; } if (head == null) return;
            var b = Catalog.LocalBounds(a.Body != null ? a.Body : a.transform, a.transform); var shell = Mt("#F2C21A", 0.75f); var band = Mt("#2A2C30", 0.4f);
            var hat = FolkKit(a.transform, "Hard hat", k =>
            {
                float r0 = 0.122f, y0 = 0; for (int i = 1; i <= 6; i++) { float t = i / 6f * Mathf.PI / 2, r = Mathf.Cos(t) * 0.122f, y = Mathf.Sin(t) * 0.105f; k.Tube(shell, V3(0, y0, 0), V3(0, y, 0), r0, 20, i == 6, Mathf.Max(0.001f, r)); r0 = r; y0 = y; }
                k.Tube(shell, V3(0, -0.008f, 0.012f), V3(0, 0.004f, 0.012f), 0.143f, 22, true, 0.136f); k.Box(shell, V3(0, -0.003f, 0.135f), V3(0.15f, 0.010f, 0.05f), 0, 0.5f, true, true); foreach (float x in new[] { -0.03f, 0.03f }) k.Box(shell, V3(x, 0.095f, 0), V3(0.014f, 0.022f, 0.15f), 0, 0.5f, true, true); k.Tube(band, V3(0, -0.02f, 0), V3(0, -0.006f, 0), 0.118f, 20, true);
            }).transform;
            hat.position = V3(head.position.x, 0, head.position.z) + a.transform.forward * 0.012f + Vector3.up * (a.transform.position.y + b.max.y - 0.088f); hat.rotation = a.transform.rotation; hat.SetParent(head, true);
        }

        void RoadCrewTick(Works w, float dt)
        {
            w.T += dt; var h = w.Hands[0]; bool up = h.A != null && !h.A.Limp && !Scared.On(h.A);
            // The hammer runs a few seconds at a time; he leans on it and shakes with it.
            if ((w.Burst -= dt) < 0) { w.Loud = !w.Loud; w.Burst = w.Loud ? Random.Range(3f, 8f) : Random.Range(1.5f, 4f); }
            bool loud = w.Loud && up; w.Sound.volume = Mathf.MoveTowards(w.Sound.volume, loud ? 0.55f : 0, dt * 7);
            var tip = w.In(0.15f + 0.3f * Mathf.Sin(w.T * 0.11f), 0.05f, 4.1f); float buzz = loud ? Mathf.Sin(w.T * 95) * 0.011f : 0;
            if (up)
            {
                h.Turn(w.Dir, dt); w.Hammer.SetPositionAndRotation(tip + Vector3.up * (0.03f + buzz), Quaternion.LookRotation(w.Dir) * Quaternion.Euler(-9 + buzz * 40, 0, buzz * 50)); h.A.transform.position = w.In(0.15f + 0.3f * Mathf.Sin(w.T * 0.11f), 0.03f + Mathf.Abs(buzz) * 0.3f, 3.62f);
                var grip = w.Hammer.TransformPoint(V3(0, 0.985f, -0.02f)); if (h.G.Now != PocketPet.Gesture.Kind.Push) h.G.Set(PocketPet.Gesture.Kind.Push, grip); h.G.At = grip; h.A.LookAt = tip;
            }
            // Stop on one end, slow on the other; both stop while the last cars clear out.
            for (int i = 0; i < 2; i++)
            {
                var f = w.Hands[2 + i]; var p = w.Paddles[i]; if (f.A == null || f.A.Limp || Scared.On(f.A)) continue; var t = f.A.transform; bool go = w.Block.Turn == i && !w.Block.Clearing;
                var hand = t.position + t.right * 0.36f + t.forward * 0.26f + Vector3.up * 1.12f; if (f.G.Now != PocketPet.Gesture.Kind.HoldRight) f.G.Set(PocketPet.Gesture.Kind.HoldRight, hand); f.G.At = hand;
                p.position = hand; p.rotation = Quaternion.RotateTowards(p.rotation, t.rotation * Quaternion.Euler(0, go ? 0 : 180, 0), 260 * dt);
            }
            // Drive through the cones and they go flying.
            var car = InCar ? MyCar : null;
            foreach (var c in cones)
            {
                if (c.T == null) continue;
                if (car != null && Mathf.Abs(car.Speed) > 1.5f) { var q = car.transform.InverseTransformPoint(c.T.position); if (Mathf.Abs(q.x) < car.Width / 2 + 0.15f && Mathf.Abs(q.z) < car.Length / 2 + 0.2f && q.y < 1.2f && q.y > -0.6f) { if (!c.Away || c.V.magnitude < 2) { Car.Crunch(c.T.position, 2.5f); c.V = car.Vel * Random.Range(0.8f, 1.2f) + car.transform.right * (Mathf.Sign(q.x) * Random.Range(1f, 3f)) + Vector3.up * Random.Range(1.5f, 3.5f); c.Spin = Random.onUnitSphere * Random.Range(200f, 700f); } c.Away = true; } }
                if (!c.Away || c.V.sqrMagnitude < 0.01f) continue;
                c.V += Vector3.down * 9.8f * dt; var at = c.T.position + c.V * dt; if (at.y < c.Y + 0.1f) { at.y = c.Y + 0.1f; c.V = new Vector3(c.V.x * 0.6f, Mathf.Abs(c.V.y) * 0.35f, c.V.z * 0.6f); c.Spin *= 0.6f; if (c.V.magnitude < 0.5f) { c.V = Vector3.zero; c.T.rotation = Quaternion.Euler(82, c.T.eulerAngles.y, 0); } }
                c.T.position = at; if (c.V != Vector3.zero) c.T.Rotate(c.Spin * dt, Space.World);
            }
        }

        // ---------- Moving day ----------

        void Movers(Works w)
        {
            w.Root = new GameObject("Moving day"); var root = w.Root.transform; root.SetParent(Town.transform, false); root.SetPositionAndRotation(w.At, Quaternion.LookRotation(w.Dir)); float yaw = root.eulerAngles.y;
            w.Block = new Traffic.Block { A = w.At, Dir = w.Dir, Long = w.Long }; Traffic.Blocks.Add(w.Block);
            var truck = Car.Spawn(root, new Car.Model { Brand = "", Name = "delivery", Kit = "delivery", TopSpeed = 14, Paint = "#E8E4DC" }, w.At, yaw, "delivery", 2.3f); truck.Ai = truck.InTheWay = true; truck.transform.position = w.In(0.45f, 0, 3.1f + truck.Length / 2);
            var card = Mt("#B88B56", 0.12f); var tape = Mt("#D9BE8C", 0.4f); var steel = Mt("#A9AEB4", 0.7f); var cloth = Mt("#5F7F8C", 0.12f); var wood = Mt("#7A4E33", 0.45f); var shade = Mt("#F1E3C2", 0.2f);
            // The ramp out of the back, and what's already on the grass: boxes, an armchair, a lamp.
            FolkKit(root, "Ramp", k => { k.Box(steel, V3(0.45f, 0.36f, 1.95f), V3(0.9f, 0.04f, 2.4f), Quaternion.Euler(-17, 0, 0), Vector2.one * 0.5f, true, true); foreach (int s in new[] { -1, 1 }) k.Box(steel, V3(0.45f + s * 0.45f, 0.39f, 1.95f), V3(0.03f, 0.08f, 2.4f), Quaternion.Euler(-17, 0, 0), Vector2.one * 0.5f, true, true); });
            var walk = w.House.Walk; var pile = walk + (walk - w.House.Door).normalized * -0.9f + Vector3.Cross(Vector3.up, w.House.Into) * 1.7f; pile.y = walk.y;
            var heap = FolkKit(root, "Their things", k =>
            {
                void Case(float x, float y, float z, float s, float t) { k.Box(card, V3(x, y + s * 0.4f, z), V3(s, s * 0.8f, s * 0.8f), t, 0.5f, true, true); k.Box(tape, V3(x, y + s * 0.8f + 0.001f, z), V3(s * 1.002f, 0.002f, 0.05f), t, 0.5f, true, true); }
                Case(0, 0, 0, 0.55f, 8); Case(0.6f, 0, 0.1f, 0.48f, -14); Case(0.05f, 0.44f, 0, 0.42f, 22); Case(-0.1f, 0, 0.62f, 0.4f, 40);
                k.Box(cloth, V3(-0.95f, 0.28f, 0), V3(0.8f, 0.3f, 0.75f), 0, 0.5f, true, true); k.Box(cloth, V3(-0.95f, 0.66f, -0.32f), V3(0.8f, 0.62f, 0.18f), 0, 0.5f, true, true); foreach (int s in new[] { -1, 1 }) { k.Box(cloth, V3(-0.95f + s * 0.38f, 0.45f, 0), V3(0.15f, 0.36f, 0.75f), 0, 0.5f, true, true); foreach (int z in new[] { -1, 1 }) k.Box(wood, V3(-0.95f + s * 0.33f, 0.065f, z * 0.3f), V3(0.05f, 0.13f, 0.05f), 0, 0.5f, true, true); }
                k.Tube(wood, V3(0.65f, 0.0f, -0.5f), V3(0.65f, 0.03f, -0.5f), 0.14f, 16); k.Tube(wood, V3(0.65f, 0, -0.5f), V3(0.65f, 1.35f, -0.5f), 0.012f, 8); k.Tube(shade, V3(0.65f, 1.28f, -0.5f), V3(0.65f, 1.55f, -0.5f), 0.2f, 18, false, 0.12f);
            }); heap.transform.SetPositionAndRotation(pile, Quaternion.LookRotation(-w.House.Into));

            var foot = w.In(0.45f, 0.03f, 0.55f); var curb = w.In(2.3f, 0.03f, -0.2f);
            var path = new List<Vector3> { curb, walk }; if (w.House.Step != null) path.Add(w.House.Step.Value); if (w.House.Top != null) path.Add(w.House.Top.Value); path.Add(w.House.Door);
            for (int i = 0; i < 2; i++)
            {
                var h = NewHand(root, i == 0 ? "Casual_Male" : "Casual3_Male", 2 + i * 2, i * 3, 7, 1 + i, foot + w.Dir * (-0.5f - i), yaw, "Mover"); w.Hands.Add(h); h.Pace = 1.2f; h.Wait = 0.5f + i * 9;
                // Up to the truck, a box, in through the front door, a breath inside, and back for the next one.
                Action load = null, drop = null; int say = i;
                load = () => { h.Turn(w.Dir, 1, 1000); h.G.Set(PocketPet.Gesture.Kind.Box); foreach (var p in path) h.Way.Enqueue(p); h.Then = drop; h.Wait = 0; if (say++ % 4 == 1) NpcLine(h.A, OneOf("Who packs a bowling ball in a paper bag?", "This one's marked fragile. It's rattling.", "Pivot. PIVOT!"), 2.6f); };
                drop = () => { w.Boxes++; h.G.Clear(); foreach (var r in h.A.GetComponentsInChildren<Renderer>(true)) r.enabled = false; h.Wait = Random.Range(3f, 6f); h.Then = () => { foreach (var r in h.A.GetComponentsInChildren<Renderer>(true)) r.enabled = true; for (int n = path.Count - 2; n >= 0; n--) h.Way.Enqueue(path[n]); h.Way.Enqueue(foot); h.Then = load; h.Wait = 1.2f; }; };
                h.Then = load;
            }
            var her = NewHand(root, "Casual2_Female", w.Day % 6, w.Day % 8, 3 + w.Day % 8, 2, pile + w.House.Into * -1.1f, 0, "New neighbor"); her.A.transform.rotation = Quaternion.LookRotation(foot - pile); w.Hands.Add(her); her.G.Set(PocketPet.Gesture.Kind.Arms); int helped = 0;
            TapOn(her, "new-neighbor", "New neighbor",
                new Act { Name = "Welcome to the street", Minutes = 1, Main = Need.Social, Gain = 30, Line = "Welcome to the neighborhood!", OnDone = l => l.NpcLine(her.A, OneOf("Oh, thank you! Everybody's so nice here.", "Hi! Is it always this quiet?", "Thank you! Do you know where the light switches are?"), 3.4f) },
                new Act { Name = "Carry a few boxes", Minutes = 12, Move = "Box", Anim = "idle", Main = Need.Fun, Gain = 20, Trains = Skill.Fitness, Xp = 45, Line = "Let me grab a few of those.", Blocked = s => helped >= 3 ? "That was the last of the light ones" : null, OnDone = l => { helped++; l.Earn(25, "Helped somebody move in"); l.NpcLine(her.A, helped == 1 ? "You really don't have to! Here, for lunch." : "You're a lifesaver.", 3.2f); } });
        }

        // ---------- A fender bender ----------

        class Row { public Traffic.Bump C; public Hand[] Who = new Hand[2]; public float T, Next; public int Said, Script, Stage; public GameObject Root; public bool Settled; public string End; }
        Row row; float bumpAt = 260; internal bool NextBump;

        static readonly string[][] Rows =
        {
            new[] { "Are you KIDDING me?!", "You stopped for nothing!", "There was a pigeon!", "You crashed us for a PIGEON?", "YOU crashed us! I stopped!", "He's still sitting there! Look at him!", "...He is pretty big.", "That's a very big pigeon." },
            new[] { "Do you have eyes?!", "Your brake lights are out!", "They were FINE until you!", "This is my mother's car!", "Then drive it like your mother!", "She drives worse than this!", "Is she... single?", "What?!" },
            new[] { "I just washed it!", "It's a scratch!", "That is not a scratch, that's a trunk!", "I was looking at my phone for ONE second!", "So you admit it!", "I admit nothing. Who's filming this?", "Everybody's filming this!", "Great. Hi, Mom." },
        };

        void BumpTick(float dt)
        {
            if (row == null)
            {
                bool now = NextBump; if (!now && ((bumpAt -= dt) > 0 || Save.wanted > 0 || InFight || Save.minute < 7 * 60 || Save.minute > 21 * 60)) return;
                bumpAt = 2.5f; var c = Traffic.StartBump(InCar && MyCar != null ? MyCar.transform.position : You.transform.position, InCar ? 30 : 14, now ? 130 : 85, now ? 60 : 38); if (c == null) return;
                NextBump = false; row = new Row { C = c, Script = Random.Range(0, Rows.Length) }; return;
            }
            var r = row; r.T += dt;
            if (Traffic.Crash != r.C) { if (r.Root != null) Destroy(r.Root); row = null; bumpAt = Random.Range(420f, 800f); return; }
            if (!r.C.Hit) return;
            Vector3 At(Car c, float x, float z) => c.transform.position + c.transform.right * x + c.transform.forward * z + Vector3.up * 0.03f;
            Car f = r.C.Front, b = r.C.Back; if (r.Stage == 0) { r.Stage = 1; r.T = 0; }
            if (r.Stage == 1)
            {
                if (r.T < 1.6f) return; r.Stage = 2; r.Root = new GameObject("Fender bender"); r.Root.transform.SetParent(Town.transform, false);
                // Out on the driver's side, round their own car, and nose to nose on the curb side.
                var mid = (At(f, 0, -f.Length / 2) + At(b, 0, b.Length / 2)) / 2; float side = f.Width / 2 + 0.5f; int k = Random.Range(0, 5);
                r.Who[0] = NewHand(r.Root.transform, Avatar.Bodies[k].model, k % 6, k + 1, k + 2, 1, At(f, -f.Width / 2 - 0.35f, 0.3f), f.transform.eulerAngles.y, "Driver"); r.Who[1] = NewHand(r.Root.transform, Avatar.Bodies[(k + 3) % 5].model, (k + 3) % 6, k + 4, k + 6, 2, At(b, -b.Width / 2 - 0.35f, 0.3f), b.transform.eulerAngles.y, "Driver");
                foreach (var p in new[] { At(f, -f.Width / 2 - 0.35f, f.Length / 2 + 0.5f), At(f, side, f.Length / 2 + 0.5f), mid + f.transform.right * side + f.transform.forward * 0.62f }) r.Who[0].Way.Enqueue(p);
                foreach (var p in new[] { At(b, -b.Width / 2 - 0.35f, -b.Length / 2 - 0.5f), At(b, side, -b.Length / 2 - 0.5f), mid + f.transform.right * side - f.transform.forward * 0.62f }) r.Who[1].Way.Enqueue(p);
                foreach (var h in r.Who) h.Pace = 2.1f; NpcLine(r.Who[0].A, Rows[r.Script][0], 2.4f); r.Said = 1; r.Next = 3.2f;
                Act Side(string name, string line, int cost, Action<Life> done) => new Act { Name = name, Cost = cost, Minutes = 0.4f, Line = line, Main = Need.Social, Gain = 8, Blocked = s => r.Settled || r.Stage != 3 ? "They've got this" : null, OnDone = l => { if (r.Settled) return; r.Settled = true; done(l); } };
                foreach (int i in new[] { 0, 1 })
                {
                    var other = r.Who[1 - i]; var me = r.Who[i];
                    TapOn(me, "driver" + i, "Angry driver", Side("Take their side", "I saw the whole thing. It wasn't your fault.", 0, l => { l.NpcLine(me.A, "THANK you! See?!", 2.4f); r.End = "Fine! FINE. Send me the bill."; }), Side("Calm them down", "Hey, hey. Nobody's hurt. It's a bumper.", 0, l => { l.NpcLine(me.A, "...Yeah. Yeah, you're right.", 2.4f); r.End = "Sorry. Long day."; l.StreetLikes(3); }), Side("Pay for it · $300", "Here. Fix both. Go home.", 300, l => { l.NpcLine(me.A, "Who ARE you?", 2.4f); r.End = "Best crash I've ever had."; l.StreetLikes(5); }));
                }
                return;
            }
            bool walking = false; foreach (var h in r.Who) if (h.A != null) { bool w = h.Walks(dt); if (h.A.Limp || Scared.On(h.A)) { Traffic.EndBump(); return; } walking |= w; }
            if (r.Stage == 2) { if (!walking) { r.Stage = 3; r.T = 0; foreach (var h in r.Who) h.G.Clear(); } return; }
            if (r.Stage == 3)
            {
                for (int i = 0; i < 2; i++) { var h = r.Who[i]; var o = r.Who[1 - i]; h.Turn(o.A.transform.position - h.A.transform.position, dt); h.A.LookAt = o.A.transform.position + Vector3.up * 1.6f; }
                if ((r.Next -= dt) > 0) return;
                var lines = Rows[r.Script];
                if (r.Said < lines.Length && !r.Settled)
                {
                    int i = r.Said % 2; NpcLine(r.Who[i].A, lines[r.Said++], 2.5f); r.Next = 3.1f; r.Who[i].G.Set(r.Said % 3 == 0 ? PocketPet.Gesture.Kind.Point : PocketPet.Gesture.Kind.Preach); r.Who[1 - i].G.Set(r.Said % 4 == 1 ? PocketPet.Gesture.Kind.Arms : PocketPet.Gesture.Kind.None);
                    // A crash is the best show on the street.
                    int n = 0; foreach (var p in Traffic.Crowd.Within(r.Who[0].A.transform.position, 16)) if (n < 2 && Traffic.Crowd.Stops(p, Random.value < 0.4f ? StreetCrowd.Why.Film : StreetCrowd.Why.Stare, Random.Range(6f, 12f), r.Who[0].A.transform)) n++;
                    return;
                }
                r.Settled = true; NpcLine(r.Who[1].A, r.End ?? OneOf("My cousin does bodywork. I'll call you.", "Fine. We never speak of this.", "You'll hear from my lawyer!"), 2.8f); foreach (var h in r.Who) h.G.Clear(); r.Who[0].G.Set(PocketPet.Gesture.Kind.Shake); r.Who[1].G.Set(PocketPet.Gesture.Kind.Shake); r.Stage = 4; r.Next = 2.8f; return;
            }
            if (r.Stage == 4)
            {
                if ((r.Next -= dt) > 0) return; r.Stage = 5; foreach (var h in r.Who) { h.G.Clear(); h.A.LookAt = null; h.Pace = 1.6f; } float side = f.Width / 2 + 0.5f;
                foreach (var p in new[] { At(f, side, f.Length / 2 + 0.5f), At(f, -f.Width / 2 - 0.35f, f.Length / 2 + 0.5f), At(f, -f.Width / 2 - 0.3f, 0.3f) }) r.Who[0].Way.Enqueue(p);
                foreach (var p in new[] { At(b, side, -b.Length / 2 - 0.5f), At(b, -b.Width / 2 - 0.35f, -b.Length / 2 - 0.5f), At(b, -b.Width / 2 - 0.3f, 0.3f) }) r.Who[1].Way.Enqueue(p); return;
            }
            if (!walking) Traffic.EndBump();
        }
    }
}

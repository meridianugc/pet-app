using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// What lives in Tokyo after dark (the houses are in CityTokyoNight.cs): the crowd at the great crossing that goes when the cars
    /// stop, the dog in the corner screen, the people in the halls and the colored lamps over them, robots, a dancer made of light,
    /// and a swarm of drones that draws over the roofs. Everything is there only while you're near enough to see it.
    public partial class Life
    {
        class TokyoWalker { public Avatar A; public readonly List<Vector3> Way = new List<Vector3>(); public int At, Corner; public float Pace, Wait; public bool Moving, Lane; public Gesture Hands; public int Line; public bool Back; }
        class TokyoRobot { public Transform Root, Head, Chest; public Transform[] Arm = new Transform[2], Fore = new Transform[2], Leg = new Transform[2]; public Vector3 Home; public float Yaw, Seed, S; public Vector3 A, B; public bool Back; public float Wait; }

        Transform tokyoNight; Pup tokyoDog; Light tokyoDogLight; readonly List<TokyoWalker> tokyoCrowd = new List<TokyoWalker>(); readonly Dictionary<int, Avatar> tokyoCast = new Dictionary<int, Avatar>(); readonly Dictionary<int, Light> tokyoLamps = new Dictionary<int, Light>();
        readonly List<TokyoRobot> tokyoShow = new List<TokyoRobot>(), tokyoBots = new List<TokyoRobot>(); Avatar tokyoHolo; Transform tokyoHoloRig; Mesh[] tokyoSwarm; GameObject tokyoSwarmGo; Vector3[] swarmFrom, swarmTo; int swarmShape = -1; float swarmT, swarmYaw, tokyoSlow; bool tokyoLit, tokyoPlays; Vector3 tokyoStood; float tokyoStill;

        // ---------- The crossing's clock ----------

        const float TokyoCycle = 42, TokyoGo = 17;
        static float TokyoPhase => Mathf.Repeat(Time.time, TokyoCycle);
        /// Everybody walks. The cars stand a little longer on both sides of it.
        static bool TokyoWalk => TokyoPhase > 3 && TokyoPhase < 3 + TokyoGo;
        static bool TokyoRed => TokyoPhase < 3 + TokyoGo + 13;

        /// How far a car may still go before it has to stop for the people on the great crossing.
        float TokyoHold(Vector3 pos, Vector3 fwd, float half)
        {
            if (tokyoNight == null || tokyoCrowd.Count == 0 || !TokyoRed) return 999; var c = Flat(Tokyo.Cross - pos); float ahead = Vector3.Dot(c, fwd); return ahead < 11 || ahead > 60 || (c - fwd * ahead).sqrMagnitude > 64 ? 999 : ahead - 13 - half;
        }

        void TokyoNightEnd() { if (tokyoNight != null) Destroy(tokyoNight.gameObject); tokyoNight = null; tokyoDog = null; tokyoCrowd.Clear(); tokyoCast.Clear(); tokyoLamps.Clear(); tokyoShow.Clear(); tokyoBots.Clear(); tokyoHolo = null; tokyoHoloRig = null; tokyoSwarmGo = null; if (tokyoSwarm != null) foreach (var m in tokyoSwarm) Destroy(m); tokyoSwarm = null; swarmShape = -1; tokyoLit = false; if (tokyoPlays) { tokyoPlays = false; You.Hands.Clear(); } }

        void TokyoNightTick(Abroad.Land land)
        {
            if (tokyoNight == null) { TokyoNightEnd(); tokyoNight = new GameObject("Tokyo night").transform; tokyoNight.SetParent(land.Root, false); tokyoLit = false; foreach (var r in Tokyo.NightOnly) if (r != null) r.enabled = false; }
            var me = InCar ? MePos : You.transform.position; float dt = Mathf.Min(Time.deltaTime, 0.1f); bool night = Shader.GetGlobalFloat("_CityNight") > 0.3f; float hour = Save.minute / 60f;
            // The strips run: pictures slowly, letters at reading speed.
            Slide(Tokyo.Led, Time.time * 0.021f); Slide(Tokyo.Ticker, Time.time * 0.045f);
            if (night != tokyoLit) { tokyoLit = night; foreach (var r in Tokyo.NightOnly) if (r != null) r.enabled = night; }
            TokyoDog(me, night); TokyoCrowd(me, dt, night, hour); TokyoPeople(me, hour); TokyoLight(me); TokyoRobots(me, dt); TokyoHologram(me, night); TokyoDrones(me, dt, night); TokyoPlay(me, dt);
        }

        static void Slide(Material m, float by) { var o = new Vector2(Mathf.Repeat(by, 1), 0); m.mainTextureOffset = o; if (m.HasProperty("_BaseMap")) m.SetTextureOffset("_BaseMap", o); }

        // ---------- The dog on the corner ----------

        void TokyoDog(Vector3 me, bool night)
        {
            bool near = Flat(Tokyo.DogAt - me).sqrMagnitude < 190 * 190;
            if (tokyoDog == null)
            {
                if (!near) return; tokyoDog = Pup.Spawn(tokyoNight, "ShibaInu", "the dog in the screen", Color.white, Tokyo.DogAt, 13.5f); tokyoDog.transform.rotation = Quaternion.Euler(0, Tokyo.DogYaw, 0);
                var go = new GameObject("Dog light"); go.transform.SetParent(tokyoDog.transform, false); go.transform.position = Tokyo.DogAt + Quaternion.Euler(0, Tokyo.DogYaw, 0) * new Vector3(2, 9, 15); tokyoDogLight = go.AddComponent<Light>(); tokyoDogLight.type = LightType.Point; tokyoDogLight.range = 30; tokyoDogLight.color = Shapes.Hex("#FFE2D0"); tokyoDogLight.shadows = LightShadows.None;
            }
            if (tokyoDog.gameObject.activeSelf != near) tokyoDog.gameObject.SetActive(near); if (!near) return; tokyoDogLight.enabled = night; tokyoDogLight.intensity = 60;
            // Looks down over the edge, prances, and once in a while bounds on the spot.
            float t = Mathf.Repeat(Time.time, 26); bool lean = t < 9, walks = t is > 13 and < 16.5f or > 22 and < 23.5f, runs = t is > 16.5f and < 19; float want = lean ? 1.1f : runs ? 0.4f + Mathf.Abs(Mathf.Sin(Time.time * 5)) * 0.2f : -0.4f; var face = Quaternion.Euler(0, Tokyo.DogYaw + (lean ? Mathf.Sin(Time.time * 0.7f) * 12 : Mathf.Sin(Time.time * 0.23f) * 24), 0);
            tokyoDog.Play(lean ? "idle_2_headlow" : runs ? "gallop" : walks ? "walk" : "idle"); tokyoDog.transform.SetPositionAndRotation(Vector3.Lerp(tokyoDog.transform.position, Tokyo.DogAt + Quaternion.Euler(0, Tokyo.DogYaw, 0) * new Vector3(0, 0, want), Time.deltaTime * 2), Quaternion.Slerp(tokyoDog.transform.rotation, face, Time.deltaTime * 2));
        }

        // ---------- The crowd ----------

        static readonly string[] TokyoBodies = { "Casual2_Female", "Casual2_Male", "Casual3_Female", "Casual3_Male", "Casual_Male", "Suit_Female", "Suit_Male", "Suit_Male", "Casual2_Female" };
        static readonly (int a, int b)[] TokyoCorner = { (1, 1), (1, -1), (-1, -1), (-1, 1) };

        /// A place to wait on one of the four corners: on the walk along one street or the other.
        static Vector3 TokyoSpot(int corner) { var (a, b) = TokyoCorner[corner]; float w = Random.Range(7.5f, 9.1f), t = Random.Range(7.6f, 14f); return Tokyo.Cross + (Random.value < 0.5f ? new Vector3(a * w, 0, b * t) : new Vector3(a * t, 0, b * w)); }

        void TokyoCrowd(Vector3 me, float dt, bool night, float hour)
        {
            using var part = FrameParts.In("tokyo crowd"); float far = Flat(Tokyo.Cross - me).magnitude; bool quiet = hour > 1.5f && hour < 6.5f; int most = PerfLog.OlderPhone ? 26 : 42, lanes = PerfLog.OlderPhone ? 10 : 20; if (quiet) most /= 3;
            int atCross = 0, inLanes = 0; for (int i = tokyoCrowd.Count - 1; i >= 0; i--)
            {
                var w = tokyoCrowd[i]; if (w.A == null) { tokyoCrowd.RemoveAt(i); continue; } float off = Flat(w.A.transform.position - me).magnitude; if (w.Lane ? off > 95 || !night : far > 120) { Destroy(w.A.gameObject); tokyoCrowd.RemoveAt(i); continue; }
                if (w.Lane) inLanes++; else atCross++; TokyoStep(w, me, dt);
            }
            if (Time.frameCount % 3 != 0) return;
            if (far < 95 && atCross < most)
            {
                int c = Random.Range(0, 4); var w = TokyoOne(TokyoSpot(c)); w.Corner = c; w.Wait = Random.Range(0f, 4f); var d = Flat(Tokyo.Cross - w.A.transform.position); w.A.transform.rotation = Quaternion.LookRotation(d); return;
            }
            if (!night || inLanes >= lanes || Tokyo.NightWalks.Count == 0) return; for (int go = 0; go < 6; go++)
            {
                int line = Random.Range(0, Tokyo.NightWalks.Count); var (p0, p1) = Tokyo.NightWalks[line]; var at = Vector3.Lerp(p0, p1, Random.value); float o = Flat(at - me).magnitude; if (o > 80 || o < 14) continue;
                var w = TokyoOne(at); w.Lane = true; w.Line = line; w.Back = Random.value < 0.5f; w.Corner = Random.Range(-10, 11); w.Way.Add(w.Back ? p0 : p1); return;
            }
        }

        TokyoWalker TokyoOne(Vector3 at)
        {
            var a = Avatar.Spawn(tokyoNight, TokyoBodies[Random.Range(0, TokyoBodies.Length)], Random.Range(0, 3), Random.Range(0, 8), Random.Range(0, 12), Random.Range(0, 8), "Tokyo walker"); at.y = Abroad.Level(at.x, at.z, 0); a.transform.position = at; a.Play("idle", false, true);
            var w = new TokyoWalker { A = a, Pace = Random.Range(1.25f, 1.75f), Hands = a.gameObject.AddComponent<Gesture>() }; if (Random.value < 0.3f) w.Hands.Set(Random.value < 0.75f ? PocketPet.Gesture.Kind.Text : PocketPet.Gesture.Kind.Call); tokyoCrowd.Add(w); return w;
        }

        void TokyoStep(TokyoWalker w, Vector3 me, float dt)
        {
            if (w.A.Limp) return; if (Scared.On(w.A)) { w.Moving = false; w.Way.Clear(); w.At = 0; w.Hands.Clear(); return; }
            void Move(bool on) { if (w.Moving == on) return; w.Moving = on; w.A.Play(on ? "walk" : "idle", false, true); }
            if (w.At >= w.Way.Count)
            {
                if (w.Lane) { w.Back = !w.Back; var (p0, p1) = Tokyo.NightWalks[w.Line]; w.Way.Clear(); w.At = 0; w.Way.Add(w.Back ? p0 : p1); w.Wait = Random.Range(0f, 3f); return; }
                Move(false); if (!TokyoWalk) { w.Wait = Random.Range(0.1f, 4.5f); return; } if ((w.Wait -= dt) > 0 || TokyoPhase > TokyoGo - 1) return;
                // Off to one of the other three corners: two along the edge, one straight through the middle.
                int to = (w.Corner + Random.Range(1, 4)) % 4; var (a, b) = TokyoCorner[w.Corner]; var (c, d) = TokyoCorner[to]; w.Way.Clear(); w.At = 0; Vector3 from, over;
                if (a != c && b != d) { float s = Random.Range(-1.4f, 1.4f); from = new Vector3(a * 7.4f + s * a, 0, b * 7.4f - s * b); over = new Vector3(c * 7.4f - s * c, 0, d * 7.4f + s * d); } else if (a != c) { float s = Random.Range(7.4f, 10.6f); from = new Vector3(a * 7.6f, 0, b * s); over = new Vector3(c * 7.6f, 0, b * s); } else { float s = Random.Range(7.4f, 10.6f); from = new Vector3(a * s, 0, b * 7.6f); over = new Vector3(a * s, 0, d * 7.6f); }
                w.Way.Add(Tokyo.Cross + from); w.Way.Add(Tokyo.Cross + over); w.Way.Add(TokyoSpot(to)); w.Corner = to; w.Wait = 9; return;
            }
            if (w.Lane && w.Wait > 0) { w.Wait -= dt; Move(false); return; }
            var t = w.A.transform; var goal = w.Way[w.At]; if (w.Lane) { var (p0, p1) = Tokyo.NightWalks[w.Line]; var along = Flat(p1 - p0).normalized; goal += new Vector3(along.z, 0, -along.x) * (w.Corner * 0.12f); } var to1 = Flat(goal - t.position); float left = to1.magnitude; if (left < 0.25f) { w.At++; return; } var dir = to1 / left;
            // Waits for you instead of walking through you.
            var you = Flat(me - t.position); if (!InCar && you.sqrMagnitude < 0.9f && Vector3.Dot(you, dir) > 0) { Move(false); return; }
            Move(true); float pace = w.Pace; if (!w.Lane && !TokyoWalk && Flat(t.position - Tokyo.Cross).sqrMagnitude < 90) pace = 2.2f; var p = t.position + dir * Mathf.Min(left, pace * dt); p.y = Abroad.Level(p.x, p.z, 0); t.position = p; t.rotation = Quaternion.RotateTowards(t.rotation, Quaternion.LookRotation(dir), 300 * dt);
        }

        // ---------- Inside the halls ----------

        void TokyoPeople(Vector3 me, float hour)
        {
            if (Time.time >= tokyoSlow) { tokyoSlow = Time.time + 0.6f; tokyoGone.Clear(); foreach (var (i, a) in tokyoCast) if (a == null || Flat(Tokyo.Cast[i].at - me).sqrMagnitude > 68 * 68) tokyoGone.Add(i); foreach (int i in tokyoGone) { if (tokyoCast[i] != null) Destroy(tokyoCast[i].gameObject); tokyoCast.Remove(i); } }
            if (Time.frameCount % 3 != 1) return; int most = PerfLog.OlderPhone ? 16 : 28; int best = -1; float near = 44 * 44;
            for (int i = 0; i < Tokyo.Cast.Count; i++) { if (tokyoCast.ContainsKey(i)) continue; float d = Flat(Tokyo.Cast[i].at - me).sqrMagnitude; if (d < near) { near = d; best = i; } }
            if (best < 0) return;
            // A full house: whoever is farthest goes home for somebody a good deal nearer, or the next hall stays empty.
            if (tokyoCast.Count >= most) { int out1 = -1; float far = 0; foreach (var (i, a) in tokyoCast) { float d = Flat(Tokyo.Cast[i].at - me).magnitude; if (d > far) { far = d; out1 = i; } } if (out1 < 0 || far < Mathf.Sqrt(near) + 9) return; if (tokyoCast[out1] != null) Destroy(tokyoCast[out1].gameObject); tokyoCast.Remove(out1); }
            var (at, yaw, kind, sit) = Tokyo.Cast[best]; var r = new System.Random(best * 977 + 5); string body = kind is "serve" or "guard" ? "Suit_Male" : TokyoBodies[r.Next(TokyoBodies.Length)];
            var who = Avatar.Spawn(tokyoNight, body, r.Next(0, 3), r.Next(8), kind == "guard" ? 1 : r.Next(12), kind == "guard" ? 1 : r.Next(8), "Night owl"); who.transform.SetPositionAndRotation(at + Vector3.up * (sit ? Sim.SitLift : 0), Quaternion.Euler(0, yaw, 0)); who.Play(sit ? "sitdown" : "idle", false, !sit); tokyoCast[best] = who; var fwd = who.transform.forward;
            void Moves(Groove.Mode m, float energy) { var g = who.gameObject.AddComponent<Groove>(); g.Now = m; g.Style = r.Next(6); g.Energy = energy; }
            void Does(Gesture.Kind k, Vector3? where = null) => who.gameObject.AddComponent<Gesture>().Set(k, where);
            switch (kind)
            {
                case "dance": Moves(Groove.Mode.Dance, 1.1f); break; case "sing": Moves(Groove.Mode.Dance, 0.55f); break; case "drum": Moves(Groove.Mode.Dance, 1.3f); break; case "sip": Moves(Groove.Mode.Sip, 1); break; case "chat": Moves(Groove.Mode.Chat, 1); break;
                case "cheer": Does(PocketPet.Gesture.Kind.Clap); break; case "play": Does(PocketPet.Gesture.Kind.Type, at + fwd * 0.42f + Vector3.up * 1.02f); break; case "serve": Does(PocketPet.Gesture.Kind.Wipe, at + fwd * 0.5f + Vector3.up * 1.12f); break; case "guard": Does(PocketPet.Gesture.Kind.Arms); break;
            }
        }
        readonly List<int> tokyoGone = new List<int>();

        /// The colored lamps of a hall burn only while you're at its door or inside.
        void TokyoLight(Vector3 me)
        {
            for (int i = 0; i < Tokyo.RoomLights.Count; i++)
            {
                var (at, hex, range, power) = Tokyo.RoomLights[i]; bool on = Flat(at - me).sqrMagnitude < 26 * 26; tokyoLamps.TryGetValue(i, out var l); if (!on && l == null) continue;
                if (l == null) { var go = new GameObject("Hall lamp"); go.transform.SetParent(tokyoNight, false); go.transform.position = at; l = go.AddComponent<Light>(); l.type = LightType.Point; l.shadows = LightShadows.None; l.range = range; l.color = Shapes.Hex(hex); l.intensity = power; tokyoLamps[i] = l; } if (l.enabled != on) l.enabled = on;
            }
        }

        /// Stand still in front of a cabinet and you play it.
        void TokyoPlay(Vector3 me, float dt)
        {
            tokyoStill = !InCar && Flat(me - tokyoStood).sqrMagnitude < 0.0004f ? tokyoStill + dt : 0; tokyoStood = me; bool plays = false;
            if (tokyoStill > 1) foreach (var (stand, yaw) in Tokyo.Machines)
            {
                if (Flat(stand - me).sqrMagnitude > 0.5f) continue; plays = true; var f = Quaternion.Euler(0, yaw, 0) * Vector3.forward; if (!tokyoPlays) { if (You.Hands.Now != PocketPet.Gesture.Kind.None) return; You.Hands.Set(PocketPet.Gesture.Kind.Type, stand + f * 0.45f + Vector3.up * 1.02f); } You.transform.rotation = Quaternion.Slerp(You.transform.rotation, Quaternion.Euler(0, yaw, 0), dt * 4);
                Save.needs[(int)Need.Fun] = Mathf.Min(100, Save.needs[(int)Need.Fun] + dt * 1.2f); break;
            }
            if (tokyoPlays && !plays) You.Hands.Clear(); tokyoPlays = plays;
        }

        // ---------- Robots ----------

        static Transform Joint(Transform on, string name, Vector3 at, System.Action<Kit> draw) { var k = new Kit(); draw(k); var go = k.Build(on, name, true, true); go.transform.localPosition = at; return go.transform; }

        /// A dancer of chrome, two metres tall, with a face of light.
        TokyoRobot ShowRobot(Vector3 at, float yaw, string hex)
        {
            var r = new TokyoRobot { Home = at, Yaw = yaw, Seed = yaw * 0.01f }; var chrome = Shapes.Mat(Shapes.Hex("#DDE2E8"), 0.9f); var dark = Shapes.Mat(Shapes.Hex("#1C1E26"), 0.6f); var glow = Shapes.Glow(Shapes.Hex(hex)); var eye = Shapes.Glow(Shapes.Hex("#E8FBFF"));
            r.Root = new GameObject("Show robot").transform; r.Root.SetParent(tokyoNight, false); r.Root.position = at;
            r.Chest = Joint(r.Root, "Chest", new Vector3(0, 1.02f, 0), k => { k.Dome(dark, new Vector3(0, 0, 0), 0.19f, 0.16f, 14, 4); k.Tube(chrome, new Vector3(0, 0.14f, 0), new Vector3(0, 0.56f, 0), 0.17f, 16, true, 0.255f); k.Dome(chrome, new Vector3(0, 0.56f, 0), 0.255f, 0.12f, 16, 4); k.Tube(glow, new Vector3(0, 0.4f, 0.2f), new Vector3(0, 0.4f, 0.245f), 0.075f, 16); foreach (int e in new[] { -1, 1 }) k.Tube(glow, new Vector3(e * 0.12f, 0.2f, 0.16f), new Vector3(e * 0.17f, 0.55f, 0.2f), 0.012f, 5, false); });
            r.Head = Joint(r.Chest, "Head", new Vector3(0, 0.72f, 0), k => { k.Tube(dark, new Vector3(0, -0.08f, 0), new Vector3(0, 0.02f, 0), 0.06f, 10, false); k.Tube(chrome, new Vector3(0, 0, 0), new Vector3(0, 0.2f, 0), 0.14f, 18); k.Dome(chrome, new Vector3(0, 0.2f, 0), 0.14f, 0.13f, 18, 5); k.Box(dark, new Vector3(0, 0.05f, 0.11f), new Vector3(0.24f, 0.13f, 0.07f)); foreach (int e in new[] { -1, 1 }) { k.Box(eye, new Vector3(e * 0.055f, 0.09f, 0.148f), new Vector3(0.05f, 0.05f, 0.01f)); k.Tube(glow, new Vector3(e * 0.14f, 0.11f, 0), new Vector3(e * 0.17f, 0.11f, 0), 0.05f, 12); k.Tube(chrome, new Vector3(e * 0.15f, 0.14f, 0), new Vector3(e * 0.19f, 0.36f, 0), 0.01f, 5, false); } });
            for (int i = 0; i < 2; i++)
            {
                int e = i == 0 ? -1 : 1; r.Arm[i] = Joint(r.Chest, "Arm", new Vector3(e * 0.31f, 0.55f, 0), k => { k.Dome(glow, Vector3.zero, 0.085f, 0.085f, 12, 4); k.Tube(chrome, Vector3.zero, new Vector3(0, -0.32f, 0), 0.055f, 10); k.Tube(dark, new Vector3(0, -0.3f, 0), new Vector3(0, -0.36f, 0), 0.05f, 10); });
                r.Fore[i] = Joint(r.Arm[i], "Forearm", new Vector3(0, -0.34f, 0), k => { k.Tube(chrome, Vector3.zero, new Vector3(0, -0.27f, 0), 0.05f, 10, true, 0.063f); k.Tube(glow, new Vector3(0, -0.2f, 0), new Vector3(0, -0.22f, 0), 0.066f, 12); k.Box(dark, new Vector3(0, -0.38f, 0), new Vector3(0.07f, 0.12f, 0.09f)); });
                r.Leg[i] = Joint(r.Root, "Leg", new Vector3(e * 0.12f, 1, 0), k => { k.Tube(chrome, Vector3.zero, new Vector3(0, -0.45f, 0), 0.085f, 12, true, 0.064f); k.Tube(glow, new Vector3(0, -0.44f, 0), new Vector3(0, -0.5f, 0), 0.07f, 12); k.Tube(chrome, new Vector3(0, -0.5f, 0), new Vector3(0, -0.92f, 0), 0.065f, 12, true, 0.078f); k.Box(dark, new Vector3(0, -1, 0.05f), new Vector3(0.14f, 0.09f, 0.28f)); });
            }
            return r;
        }

        /// The box on six wheels that brings people their supper, with a face on its front.
        TokyoRobot CourierRobot(Vector3 a, Vector3 b, int n)
        {
            var r = new TokyoRobot { A = a, B = b, S = n * 0.19f % 1, Seed = n }; var shell = Shapes.Mat(Shapes.Hex(new[] { "#F4F5F7", "#FFD23A", "#7FE0D0", "#FF9EC4", "#F4F5F7" }[n % 5]), 0.6f); var dark = Shapes.Mat(Shapes.Hex("#16181E"), 0.7f); var face = Shapes.Glow(Shapes.Hex(n % 2 == 0 ? "#5CF2FF" : "#FF8AD0")); var red = Shapes.Glow(Shapes.Hex("#FF3A4A"));
            r.Root = Joint(tokyoNight, "Courier robot", a, k =>
            {
                k.Box(shell, new Vector3(0, 0.2f, 0), new Vector3(0.52f, 0.5f, 0.74f)); k.Box(dark, new Vector3(0, 0.7f, 0), new Vector3(0.54f, 0.04f, 0.76f)); k.Box(shell, new Vector3(0, 0.74f, -0.02f), new Vector3(0.48f, 0.06f, 0.66f)); k.Box(dark, new Vector3(0, 0.34f, 0.365f), new Vector3(0.42f, 0.28f, 0.03f));
                foreach (int e in new[] { -1, 1 }) { k.Box(face, new Vector3(e * 0.1f, 0.47f, 0.385f), new Vector3(0.06f, 0.09f, 0.01f)); k.Box(red, new Vector3(e * 0.2f, 0.3f, -0.372f), new Vector3(0.06f, 0.04f, 0.01f)); k.Box(face, new Vector3(e * 0.262f, 0.3f, 0), new Vector3(0.01f, 0.03f, 0.6f)); for (int i = -1; i <= 1; i++) k.Tube(dark, new Vector3(e * 0.24f, 0.12f, i * 0.26f), new Vector3(e * 0.33f, 0.12f, i * 0.26f), 0.12f, 14); }
                k.Box(face, new Vector3(0, 0.39f, 0.385f), new Vector3(0.12f, 0.025f, 0.01f)); k.Tube(dark, new Vector3(-0.2f, 0.78f, -0.28f), new Vector3(-0.2f, 1.35f, -0.28f), 0.008f, 4, false); k.Box(Shapes.Glow(Shapes.Hex("#FF7A1A")), new Vector3(-0.12f, 1.22f, -0.28f), new Vector3(0.16f, 0.11f, 0.01f));
            }); return r;
        }

        void TokyoRobots(Vector3 me, float dt)
        {
            if (Tokyo.ShowBots.Count == 0) return; bool show = Flat(Tokyo.ShowBots[0].at - me).sqrMagnitude < 50 * 50;
            if (show && tokyoShow.Count < Tokyo.ShowBots.Count) { var (at, yaw) = Tokyo.ShowBots[tokyoShow.Count]; tokyoShow.Add(ShowRobot(at, yaw, tokyoShow.Count % 2 == 0 ? "#FF2E88" : "#19D8FF")); return; }
            foreach (var r in tokyoShow)
            {
                if (r.Root.gameObject.activeSelf != show) r.Root.gameObject.SetActive(show); if (!show) continue;
                // Hits every beat and holds it: that's what makes it a robot.
                float b = Groove.Beat + r.Seed; int n = Mathf.FloorToInt(b); float k = Mathf.SmoothStep(0, 1, Mathf.Clamp01((b - n) * 3.2f)); float Pose(int seed, float lo, float hi) { float V(int q) { uint h = (uint)(q * 374761393 + seed * 668265263); h = (h ^ (h >> 13)) * 1274126177; return lo + (hi - lo) * ((h >> 8) % 1000 / 999f); } return Mathf.Lerp(V(n - 1), V(n), k); }
                float drop = Mathf.Abs(Mathf.Sin(b * Mathf.PI)) * 0.05f; r.Root.SetPositionAndRotation(r.Home - Vector3.up * 0.0f + Quaternion.Euler(0, r.Yaw, 0) * new Vector3(Mathf.Sin(b * 0.39f) * 1.5f, 0, 0), Quaternion.Euler(0, r.Yaw + Pose(9, -70, 70), 0)); r.Chest.localPosition = new Vector3(0, 1.02f - drop, 0); r.Chest.localRotation = Quaternion.Euler(Pose(1, -6, 16), Pose(2, -35, 35), Pose(3, -12, 12)); r.Head.localRotation = Quaternion.Euler(Pose(4, -14, 14), Pose(5, -55, 55), 0);
                for (int i = 0; i < 2; i++) { int e = i == 0 ? -1 : 1; r.Arm[i].localRotation = Quaternion.Euler(Pose(10 + i, -150, 40), 0, e * Pose(12 + i, 5, 95)); r.Fore[i].localRotation = Quaternion.Euler(Pose(14 + i, -115, -5), 0, 0); r.Leg[i].localRotation = Quaternion.Euler(Mathf.Sin(b * Mathf.PI + i * Mathf.PI) * 9, 0, e * 4); }
            }
            if (tokyoBots.Count < Tokyo.BotWalks.Count && Time.frameCount % 7 == 0) { var (a, b) = Tokyo.BotWalks[tokyoBots.Count]; tokyoBots.Add(CourierRobot(a, b, tokyoBots.Count)); }
            foreach (var r in tokyoBots)
            {
                var t = r.Root; bool near = Flat(t.position - me).sqrMagnitude < 130 * 130; if (t.gameObject.activeSelf != near) t.gameObject.SetActive(near); var way = Flat(r.B - r.A); float len = way.magnitude; var dir = way / len * (r.Back ? -1 : 1); var you = Flat(me - t.position);
                // Stops for you and looks up at you.
                bool held = !InCar && you.sqrMagnitude < 2.2f && Vector3.Dot(you, dir) > -0.2f; if (held) { t.rotation = Quaternion.RotateTowards(t.rotation, Quaternion.LookRotation(you.sqrMagnitude > 0.01f ? you : dir) * Quaternion.Euler(-4 + Mathf.Sin(Time.time * 6) * 2, 0, 0), 160 * dt); continue; }
                r.S += (r.Back ? -1 : 1) * 1.15f * dt / len; if (r.S > 1 || r.S < 0) { r.S = Mathf.Clamp01(r.S); r.Back = !r.Back; } var p = Vector3.Lerp(r.A, r.B, r.S); p.y = Abroad.Level(p.x, p.z, 0); t.position = p; t.rotation = Quaternion.RotateTowards(t.rotation, Quaternion.LookRotation(dir), 160 * dt);
            }
        }

        // ---------- The dancer made of light ----------

        void TokyoHologram(Vector3 me, bool night)
        {
            bool on = night && Flat(Tokyo.HoloAt - me).sqrMagnitude < 210 * 210;
            if (tokyoHoloRig == null)
            {
                if (!on) return; tokyoHoloRig = new GameObject("Hologram").transform; tokyoHoloRig.SetParent(tokyoNight, false); tokyoHoloRig.position = Tokyo.HoloAt; var ghost = Tokyo.Halo("#38D8FF", 0.9f, true); var beam = Tokyo.Halo("#8A4DFF", 0.2f, true); var pink = Tokyo.Halo("#FF4FB0", 0.9f, true); var glow = Shapes.Glow(Shapes.Hex("#6CF0FF")); var steel = Shapes.Mat(Shapes.Hex("#2A2D36"), 0.6f);
                // A ring of projectors hung on cables from the four corners, and the beams that come up out of it.
                var k = new Kit(); for (int i = 0; i < 28; i++) { float a = i * Mathf.PI / 14, b = a + Mathf.PI / 14; Vector3 At(float g, float r, float y) => new Vector3(Mathf.Cos(g) * r, y, Mathf.Sin(g) * r); k.Tube(steel, At(a, 2.6f, 0), At(b, 2.6f, 0), 0.16f, 6, false); k.Tube(glow, At(a, 2.6f, 0.17f), At(b, 2.6f, 0.17f), 0.05f, 4, false); if (i % 7 == 3) k.Tube(steel, At(a, 2.6f, 0), At(a, 12.5f, 4.5f), 0.03f, 4, false); k.Quad(beam, At(a, 2.5f, 0.2f), At(a, 4, 9.5f), At(b, 4, 9.5f), At(b, 2.5f, 0.2f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); k.Tube(pink, At(a, 3.4f, 5.6f + Mathf.Sin(a * 3) * 0.3f), At(b, 3.4f, 5.6f + Mathf.Sin(b * 3) * 0.3f), 0.07f, 4, false); }
                k.Build(tokyoHoloRig, "Ring", false, true); tokyoHolo = Avatar.Spawn(tokyoHoloRig, "Casual2_Female", 1, 7, 7, 3, "Hologram"); tokyoHolo.transform.localPosition = new Vector3(0, 0.5f, 0); tokyoHolo.transform.localScale = Vector3.one * 5; tokyoHolo.Play("idle", false, true); var g = tokyoHolo.gameObject.AddComponent<Groove>(); g.Now = Groove.Mode.Dance; g.Style = 2; g.Energy = 1.2f; g.TurnBody = false;
                foreach (var r in tokyoHolo.GetComponentsInChildren<Renderer>(true)) { var all = new Material[r.sharedMaterials.Length]; for (int i = 0; i < all.Length; i++) all[i] = ghost; r.sharedMaterials = all; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
            }
            if (tokyoHoloRig.gameObject.activeSelf != on) tokyoHoloRig.gameObject.SetActive(on); if (on) tokyoHolo.transform.localRotation = Quaternion.Euler(0, Time.time * 24, 0);
        }

        // ---------- The drones ----------

        const int Drones = 264;
        /// What they draw, as strokes on a plate 20 by 20.
        static readonly string[] SwarmPictures =
        {
            "10,3 3,10 2,13 3,16 6,17.5 9,16 10,14 11,16 14,17.5 17,16 18,13 17,10 10,3",                                                                                         // a heart
            "0,2 4,7 7,13 8.5,14.5 11.5,14.5 13,13 16,7 20,2 0,2|6,11 7.5,9.8 9,11.2 10.5,9.6 12,11.2 14,10.6|15,17 16,18 17.4,18 18.2,17 18,15.6 16.6,15 15.4,15.6 15,17",              // the mountain and the moon
            "3,10 5,13 9,14.5 13,13 16,10 13,7 9,5.5 5,7 3,10|16,10 19.5,14 18.6,10 19.5,6 16,10|6.3,11 6.8,11.3|10,13 9,10 10,7|12.5,12.5 11.6,10 12.5,7.5",                        // a carp
            "4,12 3,18 7,15.6 13,15.6 17,18 16,12 16.4,8 13.6,4 10,3 6.4,4 3.6,8 4,12|7,11.5 7.6,11.5 7.6,10.7 7,10.7 7,11.5|12.4,11.5 13,11.5 13,10.7 12.4,10.7 12.4,11.5|9,8.4 11,8.4 10,7.2 9,8.4|10,7.2 9,5.8 7.6,6.2|10,7.2 11,5.8 12.4,6.2", // the dog
            "0.5,16 9,16|4.7,18.5 4.7,2|1.6,13.6 7.8,13.6 7.8,8 1.6,8 1.6,13.6|1.6,10.8 7.8,10.8|4.4,8 0.6,3.4|5,8 9,3.4|15.5,18.6 15.5,16|11,16 20,16|12.6,13.6 18.4,13.6 18.4,9.6 12.6,9.6 12.6,13.6|15.5,9.6 15.5,2.4 14.2,3|13.6,7.4 11.6,4|17.4,7.4 19.6,4",   // 東京
        };

        static Vector3[] SwarmShape(int which)
        {
            var strokes = new List<(Vector2 a, Vector2 b)>(); float all = 0; foreach (var line in SwarmPictures[which].Split('|')) { Vector2? was = null; foreach (var s in line.Split(' ')) { var q = s.Split(','); var p = new Vector2(float.Parse(q[0], System.Globalization.CultureInfo.InvariantCulture), float.Parse(q[1], System.Globalization.CultureInfo.InvariantCulture)); if (was.HasValue) { strokes.Add((was.Value, p)); all += (p - was.Value).magnitude; } was = p; } }
            var to = new Vector3[Drones]; int n = 0; float along = 0, each = all / Drones, next = each / 2; foreach (var (a, b) in strokes) { float len = (b - a).magnitude; while (n < Drones && next <= along + len) { var p = Vector2.Lerp(a, b, (next - along) / len) - new Vector2(10, 10); to[n++] = new Vector3(p.x * 2.5f, p.y * 2.5f, 0); next += each; } along += len; } while (n < Drones) { to[n] = to[n - 1]; n++; } return to;
        }

        void TokyoDrones(Vector3 me, float dt, bool night)
        {
            bool on = night && Flat(Tokyo.DroneAt - me).sqrMagnitude < 420 * 420; if (tokyoSwarmGo == null)
            {
                if (!on) return; tokyoSwarmGo = new GameObject("Drones"); tokyoSwarmGo.transform.SetParent(tokyoNight, false); tokyoSwarmGo.transform.position = Tokyo.DroneAt; tokyoSwarm = new Mesh[3]; int each = Drones / 3;
                for (int m = 0; m < 3; m++) { var mesh = tokyoSwarm[m] = new Mesh { name = "Drones" }; mesh.MarkDynamic(); var tri = new int[each * 24]; for (int i = 0; i < each; i++) for (int f = 0; f < 8; f++) { int o = i * 6, side = f % 4, t = i * 24 + f * 3; tri[t] = o + side; tri[t + 1] = f < 4 ? o + 4 : o + (side + 1) % 4; tri[t + 2] = f < 4 ? o + (side + 1) % 4 : o + 5; } mesh.vertices = new Vector3[each * 6]; mesh.triangles = tri; mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 120); var go = new GameObject("Lights"); go.transform.SetParent(tokyoSwarmGo.transform, false); go.AddComponent<MeshFilter>().sharedMesh = mesh; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = Shapes.Glow(Shapes.Hex(new[] { "#7FF4FF", "#FF7CC4", "#FFF0B0" }[m])); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; }
                swarmShape = -1; swarmYaw = Yaw(me); swarmVerts = new Vector3[each * 6];
            }
            if (tokyoSwarmGo.activeSelf != on) tokyoSwarmGo.SetActive(on); if (!on) return; swarmT += dt; int shape = Mathf.FloorToInt(swarmT / 15) % SwarmPictures.Length;
            if (shape != swarmShape) { bool first = swarmShape < 0; swarmShape = shape; var to = SwarmShape(shape); swarmFrom = first ? to : swarmTo; swarmTo = to; swarmT = shape * 15 + (first ? 6 : 0); }
            float Yaw(Vector3 from) { var d = Flat(Tokyo.DroneAt - from); return Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; }
            swarmYaw = Mathf.MoveTowardsAngle(swarmYaw, Yaw(me), 12 * dt); tokyoSwarmGo.transform.rotation = Quaternion.Euler(0, swarmYaw, 0); float k = Mathf.SmoothStep(0, 1, (swarmT - shape * 15) / 5), loose = Mathf.Sin(k * Mathf.PI) * 9;
            for (int m = 0; m < 3; m++)
            {
                for (int i = 0; i < swarmVerts.Length / 6; i++)
                {
                    int d = i * 3 + m; float q = d * 2.399f; var p = Vector3.Lerp(swarmFrom[d], swarmTo[d], k) + new Vector3(Mathf.Cos(q) * loose, Mathf.Sin(q * 1.7f) * loose * 0.6f, Mathf.Sin(q) * loose) + new Vector3(Mathf.Sin(Time.time * 0.9f + q), Mathf.Sin(Time.time * 1.1f + q * 2), 0) * 0.1f; const float s = 0.34f; int o = i * 6;
                    swarmVerts[o] = p + new Vector3(s, 0, 0); swarmVerts[o + 1] = p + new Vector3(0, 0, s); swarmVerts[o + 2] = p - new Vector3(s, 0, 0); swarmVerts[o + 3] = p - new Vector3(0, 0, s); swarmVerts[o + 4] = p + new Vector3(0, s, 0); swarmVerts[o + 5] = p - new Vector3(0, s, 0);
                }
                tokyoSwarm[m].SetVertices(swarmVerts);
            }
        }
        Vector3[] swarmVerts;
    }
}

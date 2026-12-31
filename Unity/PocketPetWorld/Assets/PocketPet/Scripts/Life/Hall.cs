using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// The big indoor place you're in, if any: one you look at from over your shoulder (it has a real
    /// ceiling) and that can have an upstairs. FootY is how high the floor under you is.
    public static class Hall
    {
        public static Workplace In;
        public static float FootY;

        public static bool At(Vector3 p) => In != null && In.AirBounds.Contains(new Vector2(p.x, p.z));
        public static float Feet(Vector3 p) => At(p) ? FootY : 0;

        /// Keep the camera in the room: in front of the walls, above the floor, below the ceiling.
        public static Vector3 CameraFit(Vector3 look, Vector3 cam)
        {
            var r = In.RoomAt(look);
            // With your back to the stone in the great hall, the wall it stands against is right behind you.
            if (In.Stone != null && (look - In.Stone.Stand).sqrMagnitude < 60) r.yMax = Mathf.Min(r.yMax, In.O.z + 65.8f);
            const float pad = 0.45f;
            float t = 1;
            void Limit(float from, float to, float lo, float hi)
            {
                if (to < lo && from > lo) t = Mathf.Min(t, (from - lo) / (from - to));
                if (to > hi && from < hi) t = Mathf.Min(t, (hi - from) / (to - from));
            }
            Limit(look.x, cam.x, r.xMin + pad, r.xMax - pad);
            Limit(look.z, cam.z, r.yMin + pad, r.yMax - pad);
            Limit(look.y, cam.y, FootY + 0.35f, Mathf.Min(In.CeilingAt(look, FootY), In.CeilingAt(cam, FootY)));
            // Up in the tower the walls are round, and the elevator stands in the middle.
            if (In.Id == "towercab") while (t > 0 && In.CabHides(look, Vector3.Lerp(look, cam, t))) t -= 0.04f;
            // In the yellow halls there's a wall every few steps, and never where it was.
            if (In.Halls != null) while (t > 0 && !In.Halls.Clear(look, Vector3.Lerp(look, cam, Mathf.Min(1, t + 0.08f)))) t -= 0.04f;
            return Vector3.Lerp(look, cam, Mathf.Max(t, 0));
        }
    }

    /// Everything that keeps moving in the great hall: escalator steps, bags going round, trays through
    /// the scanners, the paper planes over the garden, the flipping board and people with places to be.
    public class HallMoves : MonoBehaviour
    {
        class Stair { public Transform T; public Vector3 Home, Slope; public bool Up; }
        class Belt { public Vector3 At; public float Hx, Hz, Len; public Transform[] Bags; }
        class Tray { public Transform T; public Vector3 At; public float Phase; }
        class Walk { public Avatar Who; public Vector3 A, B; public float T, Speed, Pause; public bool Back, Going; }
        class Flap { public Text Text; public string Now = "", Goal = ""; public float Clock; }

        Workplace w;
        readonly List<Stair> stairs = new List<Stair>();
        readonly List<Belt> belts = new List<Belt>();
        readonly List<Tray> trays = new List<Tray>();
        readonly List<Walk> walks = new List<Walk>();
        readonly List<Flap> flaps = new List<Flap>();
        Transform flock;
        float boardClock, minute = -1;

        /// The rows on the board, top to bottom, and which one is your flight (-1 none). Set by Life.
        public System.Func<List<string>> Rows;

        public void Set(Workplace place) => w = place;

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        /// Steps climbing 'rise' over 'run' from foot, heading yaw. up: they carry you that way (else back toward foot).
        public void Steps(Vector3 foot, float run, float rise, bool up, float yaw = 0)
        {
            var k = new Kit();
            var tread = Shapes.Mat(Shapes.Hex("#7D838C"), 0.6f); var edge = Shapes.Mat(Shapes.Hex("#E3B93C"), 0.4f); var riser = Shapes.Mat(Shapes.Hex("#3B4048"), 0.5f);
            const float pitch = 0.42f;
            int n = Mathf.FloorToInt(run / pitch);
            for (int i = 0; i < n; i++)
            {
                float z = i * pitch, y = rise * (i + 0.5f) / n;
                k.Box(tread, V(0, y + 0.02f, z + pitch / 2), V(1.06f, 0.06f, pitch), 0, 0.5f);
                k.Box(riser, V(0, y - 0.1f, z + 0.02f), V(1.06f, 0.24f, 0.03f), 0, 0.5f);
                k.Box(edge, V(0, y + 0.053f, z + 0.02f), V(1.06f, 0.01f, 0.035f), 0, 0.5f);
            }
            var go = k.Build(transform, "Escalator steps", false);
            var turn = Quaternion.Euler(0, yaw, 0);
            go.transform.SetPositionAndRotation(foot, turn);
            stairs.Add(new Stair { T = go.transform, Home = foot, Slope = turn * V(0, rise / n, pitch), Up = up });
        }

        public void Carousel(Vector3 at, float hx, float hz, int bags, int seed)
        {
            string[] cols = { "#2B2B33", "#7A1F24", "#1F3E6B", "#5E4B8B", "#3B5D3A", "#C98F5E", "#E0A32E", "#B7BCC4" };
            var rng = new System.Random(seed * 31);
            var b = new Belt { At = at, Hx = hx, Hz = hz, Len = 4 * (hx + hz), Bags = new Transform[bags] };
            var trim = Shapes.Mat(Shapes.Hex("#1C1D22"), 0.4f);
            for (int i = 0; i < bags; i++)
            {
                var g = new GameObject("Bag").transform; g.SetParent(transform, false);
                float l = 0.55f + (float)rng.NextDouble() * 0.3f, d = 0.38f + (float)rng.NextDouble() * 0.12f;
                Shapes.RoundedBox(g, V(0, 0.15f, 0), V(l, 0.28f, d), Shapes.Mat(Shapes.Hex(cols[rng.Next(cols.Length)]), 0.45f), "Case", false, 0.05f);
                Shapes.Box(g, V(l / 2 + 0.03f, 0.15f, 0), V(0.05f, 0.04f, 0.2f), trim, "Handle");
                b.Bags[i] = g;
            }
            belts.Add(b);
        }

        public void Trays(Workplace place)
        {
            string[] stuff = { "#2F3542", "#C98F5E", "#4F7CC7", "#7A1F24", "#E8E4DC" };
            for (int lane = 0; lane < 3; lane++)
                for (int i = 0; i < 3; i++)
                {
                    var g = new GameObject("Tray").transform; g.SetParent(transform, false);
                    Shapes.Box(g, V(0, 0.03f, 0), V(0.58f, 0.05f, 0.42f), Shapes.Mat(Shapes.Hex("#8C939D"), 0.3f), "Tray");
                    Shapes.RoundedBox(g, V(-0.08f, 0.13f, 0), V(0.34f, 0.16f, 0.28f), Shapes.Mat(Shapes.Hex(stuff[(lane + i * 2) % stuff.Length]), 0.3f), "Things", false, 0.04f);
                    Shapes.Box(g, V(0.19f, 0.08f, 0.04f), V(0.12f, 0.03f, 0.2f), Shapes.Mat(Shapes.Hex("#15181D"), 0.8f), "Phone");
                    trays.Add(new Tray { T = g, At = place.S + V(24 + lane * 8, 0.85f, Workplace.AirSecZ), Phase = i / 3f + lane * 0.13f });
                }
        }

        public void Flock(Vector3 at)
        {
            flock = new GameObject("Paper planes").transform; flock.SetParent(transform, false); flock.position = at;
            var k = new Kit();
            Material[] paper = { Shapes.Mat(Shapes.Hex("#FBFAF5"), 0.2f), Shapes.Mat(Shapes.Hex("#E9C46A"), 0.2f), Shapes.Mat(Shapes.Hex("#D9534F"), 0.2f), Shapes.Mat(Shapes.Hex("#5C9BC4"), 0.2f) };
            var wire = Shapes.Mat(Shapes.Hex("#B9BEC6"), 0.5f);
            const int n = 34;
            for (int i = 0; i < n; i++)
            {
                float a = i * 0.62f, r = 1.6f + i * 0.13f, y = 5.2f + i * 0.21f;
                var p = V(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r); var f = V(-Mathf.Sin(a), 0.22f, Mathf.Cos(a)).normalized; var s = Vector3.Cross(Vector3.up, f).normalized; float L = 0.55f;
                var m = paper[i % 7 == 0 ? 1 : i % 11 == 0 ? 2 : i % 5 == 0 ? 3 : 0];
                var nose = p + f * L; var tail = p - f * L; var keel = tail - Vector3.up * 0.2f;
                foreach (int side in new[] { -1, 1 })
                {
                    var tip = tail + s * side * 0.42f + Vector3.up * 0.08f;
                    foreach (var (x, z) in new[] { (tip, tail), (tail, keel) }) { k.Tri(m, nose, x, z, Vector2.zero, Vector2.up, Vector2.right); k.Tri(m, nose, z, x, Vector2.zero, Vector2.up, Vector2.right); }
                }
                k.Box(wire, p + V(0, 6, 0), V(0.012f, 12, 0.012f), 0, 0.5f);
            }
            var go = k.Build(flock, "Planes", false);
            go.transform.localPosition = Vector3.zero;
        }

        /// The big departures board: a black case with rows of flaps that ripple when a line changes.
        public void Flaps(Vector3 at, float width, float height)
        {
            var g = new GameObject("Flight board").transform; g.SetParent(transform, false);
            g.position = at;
            Shapes.RoundedBox(g, V(0, 0, 0.14f), V(width + 0.5f, height + 0.5f, 0.3f), Shapes.Mat(Shapes.Hex("#15181D"), 0.6f), "Case", false, 0.1f);
            Shapes.Box(g, V(0, 0, -0.02f), V(width, height, 0.02f), Shapes.Glow(Shapes.Hex("#101317")), "Face");
            var cgo = new GameObject("Text", typeof(RectTransform)); cgo.transform.SetParent(g, false);
            var canvas = cgo.AddComponent<Canvas>(); canvas.renderMode = RenderMode.WorldSpace;
            var rt = (RectTransform)cgo.transform; rt.sizeDelta = new Vector2(width * 60, height * 60); rt.localScale = Vector3.one / 60f; rt.localPosition = V(0, 0, -0.04f);
            float rowH = height * 60 / 9f;
            var head = Ui.Label("Title", rt, "DEPARTURES", 30, Shapes.Hex("#F2C230"), true, TextAnchor.MiddleLeft);
            Ui.Place(head.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, -2), new Vector2(500, rowH));
            for (int i = 0; i < 8; i++)
            {
                var strip = Ui.Panel("Row", rt, i % 2 == 0 ? Shapes.Hex("#1C2026") : Shapes.Hex("#171A20")); strip.sprite = null;
                Ui.Place(strip.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(10, -rowH * (i + 1) + 1), new Vector2(width * 60 - 20, rowH - 3));
                var t = Ui.Label("Flaps", strip.transform, "", 26, Shapes.Hex("#F5F3EA"), false, TextAnchor.MiddleLeft);
                Ui.Stretch(t.rectTransform, 14, 0, 0, 0);
                t.font = Mono ?? t.font; t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow; t.supportRichText = false;
                var line = Ui.Panel("Hinge", strip.transform, new Color(0, 0, 0, 0.55f)); line.sprite = null;      // the crease across every flap
                Ui.Place(line.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(width * 60 - 20, 1.5f));
                flaps.Add(new Flap { Text = t });
            }
        }

        static Font mono;
        public static Font Mono => mono != null ? mono : mono = Font.CreateDynamicFontFromOSFont(new[] { "Menlo-Bold", "Menlo", "Courier New", "Courier" }, 26);

        const string Wheel = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789:";
        /// A line part-way through flipping from one thing to the next: letters settle left to right.
        public static string Ripple(string from, string to, float t)
        {
            int n = Mathf.Max(from.Length, to.Length); var c = new char[n];
            for (int i = 0; i < n; i++)
            {
                char a = i < from.Length ? from[i] : ' ', b = i < to.Length ? to[i] : ' ';
                float start = i * 0.022f, end = start + 0.35f;
                c[i] = a == b || t >= end ? b : t < start ? a : Wheel[(int)(t * 26 + i * 7) % Wheel.Length];
            }
            return new string(c);
        }

        /// They have somewhere else to be: their own legs from here on.
        public void Release(Avatar who) => walks.RemoveAll(w => w.Who == who);

        public void Walker(Vector3 a, Vector3 b, string model, int look, float at, bool bag)
        {
            var who = Avatar.Spawn(transform, model, 1 + look % 4, look % 6, (look * 3) % 8, look % 5, "Traveler");
            if (bag)
            {
                var c = Shapes.RoundedBox(who.transform, V(0.32f, 0.36f, -0.42f), V(0.34f, 0.56f, 0.22f), Shapes.Mat(Shapes.Hex(new[] { "#2B2B33", "#7A1F24", "#1F3E6B", "#3B5D3A" }[look % 4]), 0.45f), "Roller bag", false, 0.05f);
                Shapes.Box(who.transform, V(0.3f, 0.78f, -0.3f), V(0.03f, 0.42f, 0.03f), Shapes.Mat(Shapes.Hex("#9AA1AB"), 0.6f), "Handle").transform.localRotation = Quaternion.Euler(35, 0, 0);
                c.transform.localRotation = Quaternion.Euler(-20, 0, 0);
            }
            walks.Add(new Walk { Who = who, A = a, B = b, T = at, Speed = 1.15f + (look % 5) * 0.09f, Back = look % 2 == 0 });
        }

        class Mover { public Avatar Who; public float D; public string Doing = ""; }
        class Flow { public Vector3[] Path; public float[] At; public float Len, Gate, Clock; public List<Mover> People = new List<Mover>(); }
        readonly List<Flow> flows = new List<Flow>(); readonly List<(Transform t, float far)> still = new List<(Transform, float)>(); float look;

        /// People walking a path one behind the other, stopping in line where someone has to let them
        /// through (at path point "gate"), and starting over out of sight at the end.
        public void Line(Vector3[] path, int gate, int count, string[] models)
        {
            var f = new Flow { Path = path, At = new float[path.Length] };
            for (int i = 1; i < path.Length; i++) f.At[i] = f.At[i - 1] + (path[i] - path[i - 1]).magnitude;
            f.Len = f.At[path.Length - 1]; f.Gate = f.At[gate];
            for (int i = 0; i < count; i++)
            {
                var who = Avatar.Spawn(transform, models[i % models.Length], 1 + i % 4, (i * 5) % 6, (i * 3 + 1) % 8, (i * 2) % 5, "Passenger");
                if (i % 3 != 2) { var c = Shapes.RoundedBox(who.transform, V(0.32f, 0.36f, -0.42f), V(0.34f, 0.56f, 0.22f), Shapes.Mat(Shapes.Hex(new[] { "#1F3E6B", "#2B2B33", "#8A5A2B", "#7A1F24" }[i % 4]), 0.45f), "Roller bag", false, 0.05f); c.transform.localRotation = Quaternion.Euler(-20, 0, 0); }
                // Half of them in the line, the rest on their way to or from it.
                f.People.Add(new Mover { Who = who, D = i < 6 ? f.Gate - i * 1.05f : Mathf.Repeat(f.Gate + (i - 5) * (f.Len - 7) / (count - 5), f.Len) });
            }
            f.People.Sort((a, b) => b.D.CompareTo(a.D)); flows.Add(f); foreach (var p in f.People) Put(f, p, 1);
        }

        /// Someone who stays put. They're only drawn while you're near enough to tell.
        public Avatar Stay(Vector3 at, float yaw, string model, int n, bool sit = false, float seat = 0.5f, float far = 42)
        {
            var a = Avatar.Spawn(transform, model, 1 + n % 4, (n * 2) % 6, (n * 3) % 8, n % 5, "Traveler");
            a.transform.SetPositionAndRotation(sit ? at + Vector3.up * (seat + Sim.SitLift) : at, Quaternion.Euler(0, yaw, 0));
            if (sit) a.Freeze("sitdown"); else a.Play("idle", false, true);
            still.Add((a.transform, far)); return a;
        }

        static void Put(Flow f, Mover p, float turn)
        {
            int i = 1; while (i < f.Path.Length - 1 && f.At[i] < p.D) i++;
            var a = f.Path[i - 1]; var b = f.Path[i]; p.Who.transform.position = Vector3.Lerp(a, b, (p.D - f.At[i - 1]) / Mathf.Max(0.01f, f.At[i] - f.At[i - 1]));
            var d = V(b.x - a.x, 0, b.z - a.z); if (d.sqrMagnitude > 0.001f) p.Who.transform.rotation = Quaternion.Slerp(p.Who.transform.rotation, Quaternion.LookRotation(d), turn);
        }

        void Flowing(Flow f, float dt)
        {
            f.Clock += dt; bool open = f.Clock > 5; var me = Avatar.Player != null ? Avatar.Player.position : Vector3.one * 9999;
            for (int i = 0; i < f.People.Count; i++)
            {
                var p = f.People[i]; var ahead = f.People[(i + f.People.Count - 1) % f.People.Count]; float gap = Mathf.Repeat(ahead.D - p.D, f.Len), go = 1.25f * dt;
                if (gap < 1.0f && gap > 0) go = 0;
                if (p.D <= f.Gate && p.D + go > f.Gate) { if (open) { open = false; f.Clock = 0; } else go = 0; }
                var to = me - p.Who.transform.position; to.y = 0; if (to.sqrMagnitude < 0.9f && Vector3.Dot(to, p.Who.transform.forward) > 0) go = 0;
                p.D += go; if (p.D >= f.Len) p.D -= f.Len;
                string doing = go > 0 ? "walk" : "idle"; if (doing != p.Doing) { p.Doing = doing; p.Who.Play(doing, false, true); }
                Put(f, p, dt * 7);
            }
        }

        void Update()
        {
            if (w == null || Hall.In != w) return;         // nobody's here to see it
            foreach (var f in flows) Flowing(f, Time.deltaTime);
            look -= Time.deltaTime;
            if (look <= 0 && Avatar.Player != null) { look = 0.5f; var me = Avatar.Player.position; foreach (var (s, far) in still) { bool near = (s.position - me).sqrMagnitude < far * far; if (s.gameObject.activeSelf != near) s.gameObject.SetActive(near); } }
            float t = Time.time, dt = Time.deltaTime;
            foreach (var s in stairs) { float f = Mathf.Repeat(t * 1.6f, 1); s.T.position = s.Home + s.Slope * (s.Up ? f : 1 - f); }
            foreach (var b in belts)
                for (int i = 0; i < b.Bags.Length; i++)
                {
                    float d = Mathf.Repeat(t * 0.55f + b.Len * i / b.Bags.Length, b.Len); Vector3 p; float yaw;
                    float x2 = b.Hx * 2, z2 = b.Hz * 2;
                    if (d < z2) { p = V(b.Hx, 0, -b.Hz + d); yaw = 0; }
                    else if (d < z2 + x2) { p = V(b.Hx - (d - z2), 0, b.Hz); yaw = 270; }
                    else if (d < z2 * 2 + x2) { p = V(-b.Hx, 0, b.Hz - (d - z2 - x2)); yaw = 180; }
                    else { p = V(-b.Hx + (d - z2 * 2 - x2), 0, -b.Hz); yaw = 90; }
                    b.Bags[i].position = b.At + p;
                    b.Bags[i].rotation = Quaternion.Slerp(b.Bags[i].rotation, Quaternion.Euler(0, yaw + (i * 53 % 40) - 20, 0), dt * 3);
                }
            foreach (var y in trays) { float f = Mathf.Repeat(t * 0.07f + y.Phase, 1); y.T.position = y.At + V(0, 0, Mathf.Lerp(-2.3f, 2.3f, f)); }
            if (flock != null) { flock.Rotate(0, dt * 5, 0); var p = flock.position; p.y = w.O.y + Mathf.Sin(t * 0.4f) * 0.15f; flock.position = p; }
            foreach (var p in walks) Stroll(p, dt);
            Board(dt);
        }

        static void Stroll(Walk p, float dt)
        {
            if (p.Pause > 0) { p.Pause -= dt; if (p.Going) { p.Going = false; p.Who.Play("idle", false, true); } return; }
            if (!p.Going) { p.Going = true; p.Who.Play("walk", false, true); }
            // Step round you instead of through you.
            var me = Avatar.Player != null ? Avatar.Player.position : Vector3.one * 9999;
            var at = p.Who.transform.position; var dir = p.Back ? p.A - p.B : p.B - p.A; float len = Mathf.Max(1, dir.magnitude); dir /= len;
            var to = V(me.x - at.x, 0, me.z - at.z);
            if (Mathf.Abs(at.y - Hall.FootY) < 1 && to.magnitude < 1.1f && Vector3.Dot(to, dir) > 0) { p.Pause = 0.6f; return; }
            p.T += (p.Back ? -1 : 1) * p.Speed * dt / len;
            if (p.T >= 1 || p.T <= 0) { p.T = Mathf.Clamp01(p.T); p.Back = !p.Back; p.Pause = Random.Range(1.5f, 6f); }
            p.Who.transform.position = Vector3.Lerp(p.A, p.B, p.T);
            p.Who.transform.rotation = Quaternion.Slerp(p.Who.transform.rotation, Quaternion.LookRotation(dir), dt * 8);
        }

        void Board(float dt)
        {
            if (flaps.Count == 0 || Rows == null) return;
            boardClock -= dt;
            if (boardClock <= 0)
            {
                boardClock = 2;
                var rows = Rows();
                for (int i = 0; i < flaps.Count; i++)
                {
                    string goal = i < rows.Count ? rows[i] : "";
                    if (goal == flaps[i].Goal) continue;
                    flaps[i].Now = flaps[i].Goal; flaps[i].Goal = goal; flaps[i].Clock = -i * 0.12f;
                }
            }
            foreach (var f in flaps)
            {
                if (f.Clock > 3) continue;
                f.Clock += dt;
                f.Text.text = f.Clock < 0 ? f.Now : Ripple(f.Now, f.Goal, f.Clock);
                f.Text.color = f.Goal.StartsWith("*") ? Shapes.Hex("#F2C230") : Shapes.Hex("#F5F3EA");
            }
        }
    }
}

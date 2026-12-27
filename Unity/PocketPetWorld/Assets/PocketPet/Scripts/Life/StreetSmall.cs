using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Pigeons on Main Street: they walk about, peck, and all go up at once when somebody comes too close.
    public class Pigeons : MonoBehaviour
    {
        class Bird { public Transform T, L, R; public Vector3 To, From, Up; public float Wait, Fly = -1, Long, Phase; }
        readonly List<Bird> birds = new List<Bird>(); Vector3 home; readonly List<Vector3> homes = new List<Vector3>(); System.Random rng = new System.Random(9); float rest;
        public bool Flying => birds.Exists(b => b.Fly >= 0); public int Count => birds.Count; public Vector3 Home => home;
        /// Everybody they might be afraid of, and how close they let them come.
        public System.Func<List<(Vector3 at, float near)>> Scary; public System.Func<Vector3, float> Floor; public System.Action<Vector3> Took;

        float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);

        public static Pigeons Make(Transform parent, List<Vector3> homes, int many)
        {
            var p = new GameObject("Pigeons").AddComponent<Pigeons>(); p.transform.SetParent(parent, false); p.homes.AddRange(homes); p.home = homes[0]; var made = new List<(Mesh body, Material[] mats, GameObject go)>();
            var looks = new[] { ("#7C828C", "#5E646E", "#3E6B5C"), ("#5A5F68", "#454A52", "#5B4A73"), ("#A79F97", "#8B8279", "#4F6B66") }; var models = new List<GameObject>(); foreach (var l in looks) models.Add(Model(p.transform, l.Item1, l.Item2, l.Item3));
            for (int i = 0; i < many; i++)
            {
                var go = i < models.Count ? models[i] : Instantiate(models[i % models.Count], p.transform); var b = new Bird { T = go.transform, L = go.transform.Find("Left"), R = go.transform.Find("Right"), Wait = p.R(0, 3), Phase = p.R(0, 6) }; b.To = b.T.position = p.home + new Vector3(p.R(-3.5f, 3.5f), 0, p.R(-0.7f, 0.7f)); b.T.rotation = Quaternion.Euler(0, p.R(0, 360), 0); p.birds.Add(b);
            }
            return p;
        }

        static GameObject Model(Transform parent, string back, string wing, string neck)
        {
            var root = new GameObject("Pigeon"); root.transform.SetParent(parent, false); Material M(string h, float s) => Shapes.Mat(Shapes.Hex(h), s); var b = M(back, 0.25f); var w = M(wing, 0.25f); var n = M(neck, 0.6f); var red = M("#C4574A", 0.3f); var dark = M("#22252B", 0.4f); var k = new Kit { Chart = true };
            // A body like a teardrop on its side, a shiny neck, a small head, pink legs.
            void Egg(Material m, Vector3 c, Vector3 r, float tilt) { var g = new Vector3[9, 13]; var q = Quaternion.Euler(tilt, 0, 0); for (int i = 0; i <= 8; i++) for (int j = 0; j <= 12; j++) { float a = (i / 8f - 0.5f) * Mathf.PI, o = j / 12f * Mathf.PI * 2, thin = Mathf.Sin(a) < 0 ? 1 - 0.3f * -Mathf.Sin(a) : 1; g[i, j] = c + q * new Vector3(Mathf.Cos(o) * Mathf.Cos(a) * r.x * thin, Mathf.Sin(o) * Mathf.Cos(a) * r.y * thin, Mathf.Sin(a) * r.z); } k.Sheet(g, (x, y) => m); }
            Egg(b, new Vector3(0, 0.135f, 0), new Vector3(0.062f, 0.066f, 0.135f), -12); Egg(n, new Vector3(0, 0.205f, 0.095f), new Vector3(0.036f, 0.036f, 0.062f), -58); Egg(b, new Vector3(0, 0.262f, 0.122f), new Vector3(0.027f, 0.028f, 0.035f), 0); k.Tube(dark, new Vector3(0, 0.258f, 0.152f), new Vector3(0, 0.250f, 0.178f), 0.008f, 6, true, 0.002f);
            k.Box(w, new Vector3(0, 0.108f, -0.165f), new Vector3(0.066f, 0.010f, 0.115f), Quaternion.Euler(-8, 0, 0), Vector2.one * 0.5f, true, true); foreach (int s in new[] { -1, 1 }) { k.Tube(red, new Vector3(s * 0.022f, 0.08f, 0.0f), new Vector3(s * 0.024f, 0.004f, 0.012f), 0.0045f, 5); k.Box(red, new Vector3(s * 0.024f, 0.004f, 0.026f), new Vector3(0.022f, 0.004f, 0.036f)); k.Dome(dark, new Vector3(s * 0.026f, 0.264f, 0.130f), 0.004f, 0.004f, 5, 2); Egg(w, new Vector3(s * 0.050f, 0.142f, -0.028f), new Vector3(0.018f, 0.046f, 0.118f), -8); }
            k.Build(root.transform, "Bird", true);
            // Wings only seen open, in the air.
            foreach (int s in new[] { -1, 1 })
            {
                var g = new Kit { Chart = true }; var a = new Vector3(0, 0, 0.05f); var c = new Vector3(s * 0.13f, 0.012f, 0.075f); var d = new Vector3(s * 0.30f, 0, -0.02f); var e = new Vector3(s * 0.15f, 0, -0.095f); var f = new Vector3(0, 0, -0.085f);
                void Both(Material m, Vector3 p, Vector3 q, Vector3 r) { g.Tri(m, p, q, r, Vector2.zero, Vector2.up, Vector2.one); g.Tri(m, p, r, q, Vector2.zero, Vector2.one, Vector2.up); } Both(b, a, c, e); Both(b, a, e, f); Both(w, c, d, e);
                var go = g.Build(root.transform, s < 0 ? "Left" : "Right", false); go.transform.localPosition = new Vector3(s * 0.045f, 0.165f, 0.02f); go.SetActive(false);
            }
            return root;
        }

        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0 || birds.Count == 0) return; bool air = Flying;
            if (!air && Scary != null)
            {
                foreach (var (at, near) in Scary())
                {
                    foreach (var b in birds)
                    {
                        var off = b.T.position - at; if (off.sqrMagnitude > near * near) continue; if (near > 0.8f) { Up(at); air = true; break; }
                        // Somebody strolling through only makes the nearest one hurry out of the way.
                        off.y = 0; b.Wait = 0; b.To = b.T.position + (off.sqrMagnitude < 0.001f ? Vector3.right : off.normalized) * 0.9f; if (Floor != null) b.To.y = Floor(b.To); b.T.position += off.normalized * dt * 0.9f;
                    }
                    if (air) break;
                }
                if (!air && (rest -= dt) < -90) { rest = 0; Up(home); }
            }
            foreach (var b in birds)
            {
                if (b.Fly >= 0)
                {
                    // Up and out in a wide turn, once round over the roofs, and down somewhere quieter.
                    float was = b.Fly; b.Fly += dt; if (b.Fly < 0.001f) continue; float t = Mathf.Clamp01(b.Fly / b.Long), h = Mathf.Sin(Mathf.Pow(t, 0.62f) * Mathf.PI), s = Mathf.SmoothStep(0, 1, t); var p = Vector3.Lerp(b.From, b.To, s) + b.Up * h; p.y = Mathf.Lerp(b.From.y, b.To.y, s) + h * (6 + b.Up.magnitude * 0.45f);
                    var go = p - b.T.position; if (go.sqrMagnitude > 1e-5f) b.T.rotation = Quaternion.Slerp(b.T.rotation, Quaternion.LookRotation(go.normalized), 1 - Mathf.Exp(-dt * 9)); b.T.position = p;
                    float beat = Mathf.Sin(b.Fly * (t < 0.3f || t > 0.85f ? 52 : 34) + b.Phase), glide = t > 0.45f && t < 0.8f && Mathf.Sin(b.Fly * 1.7f + b.Phase) > 0.2f ? 0.15f : 1; Wing(b, true, beat * 62 * glide + 8);
                    if (t >= 1) { b.Fly = -1; Wing(b, false, 0); b.T.position = b.To; b.T.rotation = Quaternion.Euler(0, b.T.eulerAngles.y, 0); b.Wait = R(0.5f, 3); }
                    continue;
                }
                if ((b.Wait -= dt) > 0) { b.T.rotation = Quaternion.Euler(Mathf.Max(0, Mathf.Sin(Time.time * 2.2f + b.Phase * 9) - 0.55f) * 95 * (b.Phase > 2 ? 1 : 0), b.T.eulerAngles.y, 0); continue; }
                var to = b.To - b.T.position; to.y = 0; if (to.magnitude < 0.05f) { b.Wait = R(0.6f, 5); b.To = home + new Vector3(R(-3.8f, 3.8f), 0, R(-0.75f, 0.75f)); if (Floor != null) b.To.y = Floor(b.To); continue; }
                b.T.rotation = Quaternion.RotateTowards(Quaternion.Euler(0, b.T.eulerAngles.y, 0), Quaternion.LookRotation(to), 400 * dt); b.T.position += to.normalized * Mathf.Min(to.magnitude, 0.32f * dt); var head = b.T.position; head.y = Mathf.MoveTowards(head.y, b.To.y, dt); b.T.position = head;
            }
        }

        static void Wing(Bird b, bool open, float a) { if (b.L == null) return; if (b.L.gameObject.activeSelf != open) { b.L.gameObject.SetActive(open); b.R.gameObject.SetActive(open); } if (open) { b.L.localRotation = Quaternion.Euler(0, 0, -a); b.R.localRotation = Quaternion.Euler(0, 0, a); } }

        void Up(Vector3 from)
        {
            Took?.Invoke(home); var next = home; float best = -1; foreach (var h in homes) { float d = (h - from).magnitude * R(0.8f, 1.2f); if ((h - home).sqrMagnitude > 1 && d > best) { best = d; next = h; } } var center = home; home = next; rest = 0;
            foreach (var b in birds)
            {
                var out_ = b.T.position - from; out_.y = 0; out_ = (out_.sqrMagnitude < 0.01f ? new Vector3(R(-1, 1), 0, R(-1, 1)) : out_).normalized; b.From = b.T.position; b.To = home + new Vector3(R(-3.8f, 3.8f), 0, R(-0.75f, 0.75f)); if (Floor != null) b.To.y = Floor(b.To); b.Up = out_ * R(5, 13) + new Vector3(R(-4, 4), 0, R(-9, 9)); b.Fly = -Mathf.Min(0.5f, (b.T.position - from).magnitude * 0.05f) * R(0.5f, 1); if (b.Fly == 0) b.Fly = 0; b.Long = R(5.5f, 8.5f);
                if (b.Fly < 0) b.Fly = 0;
            }
        }
    }

    public partial class Life
    {
        Pigeons flock; readonly List<(Vector3, float)> scares = new List<(Vector3, float)>(); Transform paperBox; bool paperTried; System.Collections.IEnumerator paperLooking; int paperDay = -1; UnityEngine.UI.Text paperHead;

        void PigeonHome()
        {
            var me = Rig.Focus; bool near = Flat(me - new Vector3(30, 0, -62)).magnitude < 130 && !Inside; float hour = Season.Sun(Save.minute / 60);
            bool want = near && hour > 6.6f && hour < 19.2f && Weather.Rain < 0.3f && Weather.Snow < 0.5f && Weather.Hail < 0.1f;
            if (!want) { if (flock != null && !flock.Flying && (!near || !InView(flock.Home))) { Destroy(flock.gameObject); flock = null; } return; }
            if (flock != null || !Shooting && InView(new Vector3(9, 0, -67.5f)) && Flat(me - new Vector3(9, 0, -67.5f)).magnitude < 40) return;
            var homes = new List<Vector3>(); foreach (var p in new[] { new Vector3(14.4f, 0, -67.5f), new Vector3(-7.4f, 0, -56.5f), new Vector3(67.6f, 0, -67.5f), new Vector3(-29.6f, 0, -67.5f), new Vector3(83.6f, 0, -56.5f) }) { var q = p; q.y = Town.GroundY(p.x, p.z, 0.2f); homes.Add(q); }
            flock = Pigeons.Make(Town.transform, homes, 14); flock.Floor = p => Town.GroundY(p.x, p.z, 0.2f);
            flock.Scary = () =>
            {
                scares.Clear(); if (InCar && MyCar != null) scares.Add((MyCar.transform.position, 5.5f + Mathf.Abs(MyCar.Speed) * 0.25f)); else scares.Add((You.transform.position, You.Run ? 4.2f : You.Moving ? 2.3f : 1.1f));
                if (Traffic?.Crowd != null) foreach (var a in Traffic.Crowd.Within(flock.Home, 6)) if (a.Rush > 0 || a.Pace > 0.1f && a.Seat < 0) scares.Add((a.P, a.Rush > 0 ? 1.6f : 0.75f)); return scares;
            };
            flock.Took = at => { var clip = Resources.Load<AudioClip>("PocketPet/Places/pigeons"); if (clip != null) AudioSource.PlayClipAtPoint(clip, at, 0.8f); };
        }

        /// A newspaper box by the cafe. The front page is about you when you gave them something to print.
        void PaperTick()
        {
            if (Town.Net == null || !Town.Net.Ready) return;
            if (paperLooking != null) { if (!paperLooking.MoveNext()) paperLooking = null; return; }
            if (!paperTried) { paperTried = true; paperLooking = Town.StreetSpot(new Vector3(-20, 0, -57), 0.55f, 0.9f, folkSpots, (at, way) => { folkSpots.Add(at); MakePaperBox(at, way); }, 5); return; }
            if (paperBox == null || paperDay == Save.day) return; paperDay = Save.day; var news = LastNight(); string line = news.Count > 0 ? news[0] : Headlines[Save.day * 7 % Headlines.Length]; int stop = line.IndexOf(". "); if (stop > 18) line = line.Substring(0, stop); paperHead.text = line.TrimEnd('.').ToUpperInvariant();
        }

        static readonly string[] Headlines =
        {
            "City council votes to talk about the bridge again", "Local dog elected honorary mayor of Maple Park", "Airport denies airport has a basement", "Pie contest ends in tie, then in argument", "Man on crate was right about the parking meters",
            "Silver Bay ferry late, blames bay", "Bowling alley pin missing since Tuesday", "Weather: yes", "Duck returns to pond, declines interview", "Rent up, elevators down",
        };

        Transform neonSign; Renderer neonShy; float neonAt; bool neonLit = true; AudioSource neonBuzz;
        static readonly Dictionary<char, float[][]> Tubes = new Dictionary<char, float[][]>
        {
            { 'O', new[] { new[] { 0.3f, 0, 0.08f, 0.2f, 0, 0.5f, 0.08f, 0.8f, 0.3f, 1, 0.52f, 0.8f, 0.6f, 0.5f, 0.52f, 0.2f, 0.3f, 0 } } }, { 'P', new[] { new[] { 0, 0, 0, 1, 0.38f, 1, 0.55f, 0.88f, 0.55f, 0.62f, 0.38f, 0.5f, 0, 0.5f } } },
            { 'E', new[] { new[] { 0.52f, 0, 0, 0, 0, 1, 0.52f, 1 }, new[] { 0, 0.5f, 0.42f, 0.5f } } }, { 'N', new[] { new[] { 0, 0, 0, 1, 0.55f, 0, 0.55f, 1 } } }, { 'L', new[] { new[] { 0, 1, 0, 0, 0.5f, 0 } } },
            { 'A', new[] { new[] { 0, 0, 0.29f, 1, 0.58f, 0 }, new[] { 0.12f, 0.4f, 0.46f, 0.4f } } }, { 'T', new[] { new[] { 0, 1, 0.58f, 1 }, new[] { 0.29f, 1, 0.29f, 0 } } },
        };
        static readonly Vector3 NeonSpot = new Vector3(61.5f, 4.35f, -67.25f);

        /// OPEN LATE, sticking out over the sidewalk. The L died years ago, and one of the others is thinking about it.
        void NeonTick(Vector3 me, float hour)
        {
            bool near = (me - NeonSpot).sqrMagnitude < 140 * 140; if (near != (neonSign != null)) { if (near) MakeNeon(); else { Destroy(neonSign.gameObject); neonSign = null; neonShy = null; } } if (neonSign == null) return;
            bool on = !dimTown && (hour < 7 || hour > 17); var lit = neonSign.GetChild(1).gameObject; if (lit.activeSelf != on) lit.SetActive(on); if (neonBuzz != null && neonBuzz.clip != null) { bool buzz = on && (me - NeonSpot).sqrMagnitude < 400; if (buzz != neonBuzz.isPlaying) { if (buzz) neonBuzz.Play(); else neonBuzz.Stop(); } }
            if (on && Time.time > neonAt && neonShy != null) { neonLit = !neonLit; neonShy.enabled = neonLit; neonAt = Time.time + (neonLit ? UnityEngine.Random.value < 0.6f ? UnityEngine.Random.Range(0.03f, 0.15f) : UnityEngine.Random.Range(2f, 7f) : UnityEngine.Random.Range(0.03f, 0.12f)); }
        }

        void MakeNeon()
        {
            neonSign = new GameObject("Neon sign").transform; neonSign.SetParent(Town.TopLevel, false); neonSign.SetPositionAndRotation(NeonSpot, Quaternion.Euler(0, 90, 0)); var k = new Kit(); var tin = Mt("#1E2A30", 0.45f); var trim = Mt("#8F2B2B", 0.5f); var steel = Mt("#4A4E52", 0.5f); var dull = Mt("#6E5A5C", 0.5f);
            k.Box(tin, Vector3.zero, new Vector3(1.75f, 1.12f, 0.16f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) { k.Box(trim, new Vector3(0, e * 0.57f, 0), new Vector3(1.83f, 0.05f, 0.22f), 0, 0.5f, true, true); k.Box(trim, new Vector3(e * 0.89f, 0, 0), new Vector3(0.05f, 1.19f, 0.22f), 0, 0.5f, true, true); }
            foreach (float y in new[] { 0.42f, -0.42f }) k.Tube(steel, new Vector3(0.9f, y, 0), new Vector3(1.32f, y, 0), 0.03f, 8);
            var glow = new Kit(); var shy = new Kit(); var pink = Shapes.Glow(new Color(1f, 0.32f, 0.42f) * 1.5f); var blue = Shapes.Glow(new Color(0.42f, 0.9f, 1f) * 1.4f);
            void Word(string w, float y, Material c) { float wide = w.Length * 0.36f - 0.12f; foreach (int face in new[] { -1, 1 }) for (int i = 0; i < w.Length; i++) { bool dead = w[i] == 'L', flick = w == "OPEN" && i == 2; var to = dead ? k : flick ? shy : glow; foreach (var line in Tubes[w[i]]) for (int n = 0; n + 3 < line.Length; n += 2) { Vector3 P(int q) => new Vector3(face * (-wide / 2 + i * 0.36f + line[q] * 0.42f), y + line[q + 1] * 0.38f, -face * 0.105f); to.Tube(dead ? dull : c, P(n), P(n + 2), 0.014f, 6); } } }
            Word("OPEN", 0.07f, pink); Word("LATE", -0.45f, blue); k.Build(neonSign, "Sign", true, true); var lit = new GameObject("Lit").transform; lit.SetParent(neonSign, false); glow.Build(lit, "Tubes", false, true); neonShy = shy.Build(lit, "The shy E", false, true).GetComponentInChildren<Renderer>();
            neonBuzz = neonSign.gameObject.AddComponent<AudioSource>(); neonBuzz.clip = Resources.Load<AudioClip>("PocketPet/Places/neon_buzz"); neonBuzz.loop = true; neonBuzz.spatialBlend = 1; neonBuzz.minDistance = 1.2f; neonBuzz.maxDistance = 14; neonBuzz.rolloffMode = AudioRolloffMode.Linear; neonBuzz.volume = 0.25f; neonBuzz.playOnAwake = false;
        }

        /// Small print, sharp up close, facing local +z.
        static UnityEngine.UI.Text Print(Transform parent, Vector3 at, string text, string hex, float w, float h, float tall = 0)
        {
            var go = new GameObject("Print", typeof(RectTransform)); go.transform.SetParent(parent, false); go.AddComponent<Canvas>().renderMode = RenderMode.WorldSpace; var rt = (RectTransform)go.transform; rt.sizeDelta = new Vector2(w * 1000, h * 1000); rt.localScale = Vector3.one * 0.001f; rt.localPosition = at; rt.localRotation = Quaternion.Euler(0, 180, 0);
            int size = Mathf.RoundToInt((tall > 0 ? tall : h) * 800); var l = Ui.Label("Text", rt, text, size, Shapes.Hex(hex), true); Ui.Stretch(l.rectTransform, 0, 0, 0, 0); l.alignment = TextAnchor.MiddleCenter; l.horizontalOverflow = HorizontalWrapMode.Wrap; l.verticalOverflow = VerticalWrapMode.Truncate; l.resizeTextForBestFit = true; l.resizeTextMinSize = 10; l.resizeTextMaxSize = size; return l;
        }

        void MakePaperBox(Vector3 at, Vector3 way)
        {
            paperBox = new GameObject("Newspaper box").transform; paperBox.SetParent(Town.transform, false); at.y = Town.GroundY(at.x, at.z, 0.3f); paperBox.SetPositionAndRotation(at, Quaternion.LookRotation(way)); var red = Mt("#B3261E", 0.55f); var steel = Mt("#A9AEB4", 0.75f); var dark = Mt("#1B1D21", 0.4f); var paper = Mt("#EFEBDF", 0.1f); var glass = Mt("#26303A", 0.9f);
            FolkKit(paperBox, "Box", k =>
            {
                foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) k.Box(dark, new Vector3(x * 0.2f, 0.15f, z * 0.15f), new Vector3(0.04f, 0.3f, 0.04f)); k.Box(red, new Vector3(0, 0.62f, 0), new Vector3(0.52f, 0.66f, 0.42f), 0, 0.5f, true, true); k.Box(red, new Vector3(0, 1.06f, -0.03f), new Vector3(0.52f, 0.24f, 0.34f), 0, 0.5f, true, true);
                k.Box(glass, new Vector3(0, 0.68f, 0.212f), new Vector3(0.45f, 0.46f, 0.008f)); k.Box(paper, new Vector3(0, 0.68f, 0.217f), new Vector3(0.40f, 0.42f, 0.004f)); k.Box(steel, new Vector3(0, 0.925f, 0.225f), new Vector3(0.3f, 0.025f, 0.035f)); k.Box(steel, new Vector3(0.16f, 1.08f, 0.145f), new Vector3(0.1f, 0.12f, 0.02f)); k.Box(dark, new Vector3(0.16f, 1.10f, 0.157f), new Vector3(0.03f, 0.005f, 0.004f));
                k.Box(dark, new Vector3(0, 0.555f, 0.2195f), new Vector3(0.34f, 0.13f, 0.002f)); for (int i = 0; i < 3; i++) k.Box(steel, new Vector3(0, 0.485f - i * 0.009f, 0.2195f), new Vector3(0.34f, 0.003f, 0.002f));
            });
            Print(paperBox, new Vector3(0, 0.862f, 0.2215f), "THE MAPLE LEDGER", "#17181B", 0.38f, 0.045f); paperHead = Print(paperBox, new Vector3(0, 0.735f, 0.2215f), "", "#17181B", 0.37f, 0.19f, 0.06f); Print(paperBox, new Vector3(-0.07f, 1.08f, 0.1425f), "NEWS", "#FFFFFF", 0.26f, 0.09f);
            var tap = paperBox.gameObject.AddComponent<Thing>(); tap.Id = "ledger"; tap.Title = "The Maple Ledger"; tap.Stand = at + way * 0.75f; tap.Face = Quaternion.LookRotation(-way).eulerAngles.y; var box = paperBox.gameObject.AddComponent<BoxCollider>(); box.center = new Vector3(0, 0.6f, 0); box.size = new Vector3(0.6f, 1.2f, 0.5f);
            tap.Add(new Act { Name = "Read the paper · $1", Cost = 1, Minutes = 5, Main = Need.Fun, Gain = 90, Line = "Somebody has to keep an eye on this town.", OnDone = l => l.Hud.Say(l.paperHead.text, Hud.Gold, 4) });
        }
    }
}

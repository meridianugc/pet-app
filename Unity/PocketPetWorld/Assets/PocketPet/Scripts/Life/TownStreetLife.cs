using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Build 8, the detail pass at home: every city street (Maple City, Skyline Downtown,
    /// Silver Bay, Palm Shores) gets street trees in iron grates, benches, trash cans, fire
    /// hydrants, newspaper boxes, bus shelters with ad panels, bike racks and planters, all
    /// batched into one mesh per 120 m patch and only switched on near the camera; and
    /// people out walking the sidewalks (a pool of walkers that follows you around town).
    public partial class Town
    {
        const float StreetCell = 120;
        readonly Dictionary<Vector2Int, Kit> streetKits = new Dictionary<Vector2Int, Kit>();
        readonly List<(GameObject go, Vector3 c)> streetPatches = new List<(GameObject, Vector3)>();
        /// Sidewalk stretches between crossings (walk lines for the townsfolk).
        public readonly List<(Vector3 a, Vector3 b)> Walks = new List<(Vector3, Vector3)>();
        readonly Dictionary<Vector2Int, List<Rect>> solidGrid = new Dictionary<Vector2Int, List<Rect>>();

        Kit StreetKit(Vector3 p)
        {
            var key = new Vector2Int(Mathf.FloorToInt(p.x / StreetCell), Mathf.FloorToInt(p.z / StreetCell));
            if (!streetKits.TryGetValue(key, out var k)) { k = new Kit(); streetKits[key] = k; }
            return k;
        }

        void IndexSolids()
        {
            solidGrid.Clear();
            foreach (var r in Solids)
            {
                if (r.width > 400 || r.height > 400) continue;
                for (int x = Mathf.FloorToInt(r.xMin / 10); x <= Mathf.FloorToInt(r.xMax / 10); x++)
                    for (int z = Mathf.FloorToInt(r.yMin / 10); z <= Mathf.FloorToInt(r.yMax / 10); z++)
                    {
                        var key = new Vector2Int(x, z);
                        if (!solidGrid.TryGetValue(key, out var l)) { l = new List<Rect>(); solidGrid[key] = l; }
                        l.Add(r);
                    }
            }
        }

        /// Is there anything solid within pad of p?
        bool Crowded(Vector3 p, float pad)
        {
            if (ParkingGarage.InKeep(p, pad)) return true;
            var q = new Rect(p.x - pad, p.z - pad, pad * 2, pad * 2);
            for (int x = Mathf.FloorToInt(q.xMin / 10); x <= Mathf.FloorToInt(q.xMax / 10); x++)
                for (int z = Mathf.FloorToInt(q.yMin / 10); z <= Mathf.FloorToInt(q.yMax / 10); z++)
                    if (solidGrid.TryGetValue(new Vector2Int(x, z), out var l))
                        foreach (var r in l) if (r.Overlaps(q)) return true;
            return false;
        }

        static bool StreetLifeRoad(Road r) => r.City && !r.Highway && !r.Sky && !r.Mountain && r.Name != "Bay Bridge" && r.Name != "Tunnel Road" && r.Name != "Coast Highway";

        void StreetLife()
        {
            IndexSolids();
            var grate = Shapes.Mat(Shapes.Hex("#2A2C30"), 0.5f);
            var bark = Shapes.Mat(Shapes.Hex("#5E4A3A"), 0.1f);
            var leafA = Shapes.Mat(Shapes.Hex("#5C8A3E"), 0.08f);
            var leafB = Shapes.Mat(Shapes.Hex("#6E9A48"), 0.08f);
            var leafC = Shapes.Mat(Shapes.Hex("#4F7A3A"), 0.08f);
            var wood = Shapes.Mat(Shapes.Hex("#8A6142"), 0.25f);
            var iron = Shapes.Mat(Shapes.Hex("#33363C"), 0.6f);
            var green = Shapes.Mat(Shapes.Hex("#2F5D46"), 0.4f);
            var red = Shapes.Mat(Shapes.Hex("#C8322E"), 0.5f);
            var yellow = Shapes.Mat(Shapes.Hex("#E0B330"), 0.5f);
            var blue = Shapes.Mat(Shapes.Hex("#2D5DA8"), 0.5f);
            var steel = Shapes.Mat(Shapes.Hex("#BFC5CC"), 0.75f);
            var glassM = Shapes.Mat(Shapes.Hex("#9FC3D6"), 0.92f);
            var adGlow = new[] { Shapes.Glow(Shapes.Hex("#FFB347")), Shapes.Glow(Shapes.Hex("#7FD1F7")), Shapes.Glow(Shapes.Hex("#F78FB3")), Shapes.Glow(Shapes.Hex("#B5F28F")) };
            var planterM = Shapes.Mat(Shapes.Hex("#9C9488"), 0.2f);
            var flowers = new[] { Shapes.Mat(Shapes.Hex("#E0607E"), 0.1f), Shapes.Mat(Shapes.Hex("#F2C14E"), 0.1f), Shapes.Mat(Shapes.Hex("#B07CD8"), 0.1f) };
            int n = 0;

            foreach (var r in Roads)
            {
                if (!StreetLifeRoad(r)) continue;
                var along = Nodes.FindAll(nd => nd.H == r || nd.V == r);
                along.Sort((a, b) => (r.Horizontal ? a.P.x : a.P.z).CompareTo(r.Horizontal ? b.P.x : b.P.z));
                var stops = new List<float> { r.From - 6 };
                foreach (var nd in along) stops.Add(r.Horizontal ? nd.P.x : nd.P.z);
                stops.Add(r.To + 6);
                foreach (int side in new[] { -1, 1 })
                {
                    var toRoad = r.Horizontal ? new Vector3(0, 0, -side) : new Vector3(-side, 0, 0);
                    float yawToRoad = Quaternion.LookRotation(toRoad).eulerAngles.y;
                    Vector3 At(float s, float off) => r.Horizontal ? V(s, 0, r.At + side * off) : V(r.At + side * off, 0, s);
                    float curb = r.Width / 2 + 0.42f, mid = r.Width / 2 + Sidewalk * 0.55f, outer = r.Width / 2 + Sidewalk - 0.3f;
                    for (int i = 0; i + 1 < stops.Count; i++)
                    {
                        float s0 = stops[i] + 11, s1 = stops[i + 1] - 11;
                        if (s1 - s0 < 6) continue;
                        // Somewhere to walk.
                        var wa = At(s0 - 4, mid); var wb = At(s1 + 4, mid);
                        if (RawDeck(wa.x, wa.z, 2) <= 0 && RawDeck(wb.x, wb.z, 2) <= 0) Walks.Add((wa, wb));
                        float len = s1 - s0;
                        int slot = 0;
                        for (float s = s0 + 3; s < s1; s += 8, slot++)
                        {
                            var c = At(s, curb);
                            if (RawDeck(c.x, c.z, 3) > 0) continue;
                            if (Nodes.Exists(nd => (nd.P - c).magnitude < 10)) continue;
                            var k = StreetKit(c);
                            int h = (int)(Mathf.Abs(c.x * 7 + c.z * 13)) + slot;
                            if (c.x < CliffEast && c.z < -455 && c.z > -660)
                            {
                                // Cliffside keeps its views: a tall palm now and then, none in front of the manor.
                                if (slot % 4 == 0 && !(c.z < -640 && c.x > -200) && !Crowded(c, 0.9f))
                                {
                                    k.Box(grate, c + Vector3.up * 0.02f, new Vector3(1.5f, 0.04f, 1.5f), 0, 0.5f);
                                    Tree(c.x, c.z, 0, h, false);
                                }
                                continue;
                            }
                            if (slot % 2 == 0)
                            {
                                // A street tree in an iron grate.
                                if (Crowded(c, 0.9f)) continue;
                                k.Box(grate, c + Vector3.up * 0.02f, new Vector3(1.5f, 0.04f, 1.5f), 0, 0.5f);
                                float th = 2.4f + (h % 3) * 0.35f;
                                k.Cyl(bark, c, 0.13f, th + 0.6f, 6, false);
                                var leaf = h % 3 == 0 ? leafA : h % 3 == 1 ? leafB : leafC;
                                k.Dome(leaf, c + Vector3.up * (th - 0.3f), 1.7f + (h % 2) * 0.3f, 2.4f, 9, 3);
                                k.Dome(leaf, c + Vector3.up * (th + 0.6f) + toRoad * 0.3f, 1.15f, 1.6f, 8, 2);
                                n++;
                            }
                            else if (slot % 6 == 1)
                            {
                                // Fire hydrant.
                                if (Crowded(c, 0.4f)) continue;
                                k.Cyl(red, c, 0.15f, 0.62f, 8, true);
                                k.Dome(red, c + Vector3.up * 0.62f, 0.15f, 0.12f, 8, 2);
                                k.Tube(red, c + Vector3.up * 0.4f - toRoad * 0.0f + Vector3.Cross(Vector3.up, toRoad) * 0.22f, c + Vector3.up * 0.4f - Vector3.Cross(Vector3.up, toRoad) * 0.22f, 0.06f, 6, true);
                            }
                            else if (slot % 6 == 3)
                            {
                                // Newspaper boxes or a bike rack.
                                if (Crowded(c, 0.7f)) continue;
                                if (h % 2 == 0)
                                {
                                    var sideV = Vector3.Cross(Vector3.up, toRoad);
                                    k.Box(blue, c + Vector3.up * 0.55f - sideV * 0.3f, new Vector3(0.45f, 1.1f, 0.42f), yawToRoad, 0.5f);
                                    k.Box(yellow, c + Vector3.up * 0.55f + sideV * 0.3f, new Vector3(0.45f, 1.1f, 0.42f), yawToRoad, 0.5f);
                                }
                                else
                                {
                                    var sideV = Vector3.Cross(Vector3.up, toRoad);
                                    for (int b = 0; b < 3; b++)
                                    {
                                        var p = c + sideV * (-0.8f + b * 0.8f);
                                        k.Tube(steel, p - toRoad * 0.3f, p - toRoad * 0.3f + Vector3.up * 0.75f, 0.03f, 5, false);
                                        k.Tube(steel, p + toRoad * 0.3f, p + toRoad * 0.3f + Vector3.up * 0.75f, 0.03f, 5, false);
                                        k.Tube(steel, p - toRoad * 0.3f + Vector3.up * 0.75f, p + toRoad * 0.3f + Vector3.up * 0.75f, 0.03f, 5, false);
                                    }
                                }
                            }
                        }
                        // Benches, trash cans and planters on the building side.
                        for (float s = s0 + 7; s < s1 - 2; s += 22)
                        {
                            var c = At(s, outer);
                            if (RawDeck(c.x, c.z, 3) > 0 || Crowded(c, 1.1f)) continue;
                            var k = StreetKit(c);
                            int h = (int)(Mathf.Abs(c.x * 11 + c.z * 5));
                            var sideV = Vector3.Cross(Vector3.up, toRoad);
                            if (h % 3 != 2)
                            {
                                // Bench facing the street, cast-iron ends and wooden slats.
                                for (int e = -1; e <= 1; e += 2) k.Box(iron, c + sideV * (e * 0.8f) + Vector3.up * 0.3f, new Vector3(0.06f, 0.6f, 0.5f), yawToRoad, 0.5f);
                                for (int sl = 0; sl < 3; sl++) k.Box(wood, c + Vector3.up * 0.45f + toRoad * (0.15f - sl * 0.14f), new Vector3(1.8f, 0.04f, 0.11f), yawToRoad + 90 + 90, 0.5f);
                                for (int sl = 0; sl < 2; sl++) k.Box(wood, c + Vector3.up * (0.62f + sl * 0.16f) - toRoad * 0.25f, new Vector3(1.8f, 0.1f, 0.04f), yawToRoad + 90 + 90, 0.5f);
                                // Trash can at the end of every other bench.
                                if (h % 2 == 0) { var tc = c + sideV * 1.4f; k.Cyl(green, tc, 0.28f, 0.9f, 10, true); k.Cyl(iron, tc + Vector3.up * 0.9f, 0.31f, 0.06f, 10, true); }
                            }
                            else
                            {
                                // A planter of flowers.
                                k.Box(planterM, c + Vector3.up * 0.3f, new Vector3(1.8f, 0.6f, 0.8f), yawToRoad + 90 + 90, 0.5f);
                                k.Box(Shapes.Mat(Shapes.Hex("#4A3A2C"), 0.05f), c + Vector3.up * 0.61f, new Vector3(1.6f, 0.02f, 0.6f), yawToRoad + 90 + 90, 0.5f);
                                for (int f = 0; f < 6; f++) k.Dome(flowers[(h + f) % 3], c + Vector3.up * 0.6f + sideV * (-0.65f + f * 0.26f) + toRoad * ((f % 2) * 0.2f - 0.1f), 0.16f, 0.22f, 6, 2);
                            }
                        }
                        // A bus shelter on long stretches, set back behind the sidewalk.
                        if (len > 70 && (i + side) % 2 == 0)
                        {
                            float s = (s0 + s1) / 2;
                            var c = At(s, r.Width / 2 + Sidewalk + 0.95f);
                            if (RawDeck(c.x, c.z, 3) <= 0 && !Crowded(c, 2.0f))
                            {
                                var k = StreetKit(c);
                                var sideV = Vector3.Cross(Vector3.up, toRoad);
                                var back = c - toRoad * 0.75f;
                                k.Box(glassM, back + Vector3.up * 1.25f, new Vector3(3.8f, 2.1f, 0.04f), yawToRoad, 0.5f);
                                for (int e = -1; e <= 1; e += 2) k.Box(glassM, c + sideV * (e * 1.9f) + Vector3.up * 1.25f, new Vector3(0.04f, 2.1f, 1.4f), yawToRoad, 0.5f);
                                for (int e = -1; e <= 1; e += 2) k.Box(iron, back + sideV * (e * 1.92f) + Vector3.up * 1.25f, new Vector3(0.08f, 2.5f, 0.08f), yawToRoad, 0.5f);
                                k.Box(iron, c + Vector3.up * 2.5f, new Vector3(4.0f, 0.1f, 1.7f), yawToRoad, 0.5f);
                                k.Box(wood, back + toRoad * 0.3f + Vector3.up * 0.48f, new Vector3(3.0f, 0.06f, 0.36f), yawToRoad, 0.5f);
                                // Lit ad panel at the downstream end and the stop sign on a pole.
                                k.Box(adGlow[(int)Mathf.Abs(c.x + c.z) % adGlow.Length], c + sideV * 1.93f + Vector3.up * 1.25f, new Vector3(0.05f, 1.7f, 1.1f), yawToRoad, 0.5f);
                                var pole = c + toRoad * 1.0f - sideV * 2.4f;
                                if (!Crowded(pole, 0.3f)) { k.Cyl(steel, pole, 0.04f, 2.6f, 6, false); k.Box(blue, pole + Vector3.up * 2.45f, new Vector3(0.5f, 0.5f, 0.03f), yawToRoad, 0.5f); }
                                Solids.Add(new Rect(c.x - (r.Horizontal ? 1.95f : 0.8f), c.z - (r.Horizontal ? 0.8f : 1.95f), r.Horizontal ? 3.9f : 1.6f, r.Horizontal ? 1.6f : 3.9f));
                            }
                        }
                    }
                }
            }
            StreetNames(iron);
            foreach (var kv in streetKits)
            {
                var c = new Vector3((kv.Key.x + 0.5f) * StreetCell, 0, (kv.Key.y + 0.5f) * StreetCell);
                var go = kv.Value.Build(root, "Street life " + kv.Key, false);
                if (go == null) continue;
                streetPatches.Add((go, c));
                go.SetActive(false);
            }
            streetKits.Clear();
            solidGrid.Clear();
        }

        readonly List<(GameObject go, Vector3 c)> nameBlades = new List<(GameObject, Vector3)>();

        /// Green street-name blades on a pole at the corner of every signalled city crossing.
        void StreetNames(Material iron)
        {
            var bladeM = Shapes.Mat(Shapes.Hex("#1F6B45"), 0.45f);
            var white = Shapes.Mat(Shapes.Hex("#F2F0EA"), 0.4f);
            foreach (var n in Nodes)
            {
                if (!n.Signal || n.H == null || n.V == null || !StreetLifeRoad(n.H) || !StreetLifeRoad(n.V)) continue;
                if (string.IsNullOrEmpty(n.H.Name) || string.IsNullOrEmpty(n.V.Name)) continue;
                var c = n.P + new Vector3(n.V.Width / 2 + Sidewalk * 0.35f, 0, n.H.Width / 2 + Sidewalk * 0.35f);
                if (RawDeck(c.x, c.z, 3) > 0 || Crowded(c, 0.3f)) continue;
                var k = StreetKit(c);
                k.Cyl(iron, c, 0.06f, 3.6f, 6, true);
                var holder = new GameObject("Street names").transform;
                holder.SetParent(root, false);
                holder.position = c;
                // The blade naming the east-west street runs along it; the other one sits above, along the north-south street.
                foreach (var (name, alongX, y) in new[] { (n.H.Name, true, 3.25f), (n.V.Name, false, 3.62f) })
                {
                    string text = name.ToUpperInvariant();
                    float w = Mathf.Clamp(text.Length * 0.17f + 0.4f, 1.2f, 3.0f);
                    var mid = c + (alongX ? new Vector3(-w / 2 + 0.1f, y, 0) : new Vector3(0, y, -w / 2 + 0.1f));
                    k.Box(bladeM, mid, alongX ? new Vector3(w, 0.3f, 0.04f) : new Vector3(0.04f, 0.3f, w), 0, 0.5f);
                    k.Box(white, mid, alongX ? new Vector3(w - 0.06f, 0.26f, 0.045f) : new Vector3(0.045f, 0.26f, w - 0.06f), 0, 0.5f);
                    k.Box(bladeM, mid, alongX ? new Vector3(w - 0.1f, 0.22f, 0.05f) : new Vector3(0.05f, 0.22f, w - 0.1f), 0, 0.5f);
                    var local = mid - c;
                    var off = alongX ? new Vector3(0, 0, 0.03f) : new Vector3(0.03f, 0, 0);
                    Jet.Letters(holder, local + off, alongX ? 0 : 90, text, "#F2F0EA", w - 0.2f, 0.17f);
                    Jet.Letters(holder, local - off, alongX ? 180 : 270, text, "#F2F0EA", w - 0.2f, 0.17f);
                }
                holder.gameObject.SetActive(false);
                nameBlades.Add((holder.gameObject, c));
            }
        }

        /// Street furniture near the camera only.
        void StreetLod(Vector3 cam)
        {
            MainLod(cam);
            foreach (var (go, c) in nameBlades)
            {
                bool on = Mathf.Abs(c.x - cam.x) < 90 && Mathf.Abs(c.z - cam.z) < 90;
                if (go.activeSelf != on) go.SetActive(on);
            }
            foreach (var (go, c) in streetPatches)
            {
                bool on = Mathf.Abs(c.x - cam.x) < 230 && Mathf.Abs(c.z - cam.z) < 230;
                if (go.activeSelf != on) go.SetActive(on);
            }
        }

        // ---------- People out walking ----------

        static readonly string[] WalkerModels = { "Casual2_Female", "Casual_Male", "Casual3_Female", "Suit_Male", "Casual2_Male", "OldClassy_Female", "Suit_Female", "Casual_Bald" };
        readonly List<Stroller> walkers = new List<Stroller>();
        const int WalkerPool = 34;

        /// Keeps a pool of walkers on the sidewalks near you (called twice a second).
        void CrowdTick(Vector3 cam)
        {
            if (Walks.Count == 0) return;
            bool inTown = cam.z > -5000 && cam.y < 220;
            if (walkers.Count < WalkerPool && inTown)
            {
                // Build the pool a few at a time.
                for (int i = 0; i < 2 && walkers.Count < WalkerPool; i++)
                {
                    var a = Avatar.Spawn(root, WalkerModels[walkers.Count % WalkerModels.Length], 1 + walkers.Count % 4, walkers.Count % 6, walkers.Count % 8, walkers.Count % 5, "Townsperson");
                    if (a == null) { walkers.Add(null); continue; }
                    var w = a.gameObject.AddComponent<Stroller>();
                    a.gameObject.SetActive(false);
                    walkers.Add(w);
                }
            }
            var me = new Vector2(cam.x, cam.z);
            for (int i = 0; i < walkers.Count; i++)
            {
                var w = walkers[i];
                if (w == null) continue;
                var p = w.transform.position;
                bool far = !inTown || (new Vector2(p.x, p.z) - me).magnitude > 175 || !w.gameObject.activeSelf;
                if (!far) continue;
                if (!inTown) { if (w.gameObject.activeSelf) w.gameObject.SetActive(false); continue; }
                // Find a sidewalk near you that isn't right in front of the camera.
                bool placed = false;
                for (int tries = 0; tries < 12 && !placed; tries++)
                {
                    var (a, b) = Walks[Random.Range(0, Walks.Count)];
                    var mid = (a + b) / 2;
                    float d = (new Vector2(mid.x, mid.z) - me).magnitude;
                    if (d > 150 || d < 30) continue;
                    var look = w.GetComponent<Avatar>();
                    w.gameObject.SetActive(true);
                    w.Set(look, a, b, Random.value, Random.value < 0.5f, Random.Range(1.1f, 1.5f));
                    placed = true;
                }
                if (!placed && w.gameObject.activeSelf && (new Vector2(p.x, p.z) - me).magnitude > 175) w.gameObject.SetActive(false);
            }
        }
    }
}

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// What a gas station is made of: the canopy and its lights, the pumps with their screens and hoses, the
    /// shop's shell, the price sign, and what stands around outside. Each part of the map has its own kind.
    /// A station is made in its own meters: x along the street, z away from it (the street is at -z).
    /// The shell is always there. The small parts are put together as you come near and thrown away behind you.
    public partial class Town
    {
        enum GasRoof { Flat, Wing, Gable, Hip }

        /// How a kind of station looks.
        class GasLook
        {
            public string Band, Second, Letter = "#FFFFFF", Wall, WallHex, Foot, FootHex, Post, Frame, Lit, Floor, FloorHex, InWall, InBack;
            public float Zoom = 1; public GasRoof Roof; public bool Snow, Round, Old, Charge; public string Leaf = "#4F7A45", Flower;
        }

        /// Where things stand on a station's lot.
        class GasLayout
        {
            public Rect Pad;                                   // the paved lot, in the station's own meters
            public Vector2 Canopy, Size, Shop, Sign, Hall;     // middle and size of the canopy; middle of the shop's front; the price sign; half width and depth of the shop
            public float High = 4.7f, SignHigh = 6.6f, Gap = 6, Island = 6.6f; public int Islands = 2; public bool Stalls;

            public static readonly GasLayout Full = new GasLayout { Pad = new Rect(-15.5f, -11.5f, 31, 23), Canopy = V2(0, -5.2f), Size = V2(16.4f, 9.4f), Shop = V2(0, 3.2f), Hall = V2(5, 8), Sign = V2(13.4f, -9.6f), Stalls = true };
            public static readonly GasLayout Main = new GasLayout { Pad = new Rect(-12, -9.7f, 24, 20.9f), Canopy = V2(0, -4.7f), Size = V2(16.4f, 9.2f), Shop = V2(0, 3.2f), Hall = V2(5, 8), Sign = V2(11.2f, -8.4f) };
            public static readonly GasLayout Compact = new GasLayout { Pad = new Rect(-13, -7.5f, 26, 15), Canopy = V2(-5.4f, -1), Size = V2(14.2f, 9.4f), Shop = V2(7.6f, -0.9f), Hall = V2(5, 8), Sign = V2(11.6f, -5.8f) };
            public static readonly GasLayout Truck = new GasLayout { Pad = new Rect(-17, -4.5f, 34, 22), Canopy = V2(0, 6), Size = V2(31, 16), Shop = V2(22, 19.5f), Hall = V2(8, 10), Sign = V2(-14, -2.6f), High = 6.4f, SignHigh = 13, Gap = 7.5f, Island = 10.4f, Islands = 4 };
            static Vector2 V2(float x, float y) => new Vector2(x, y);
        }

        const int GasCity = 0, GasDesert = 1, GasPine = 2, GasBeach = 3, GasBay = 4, GasTruck = 5, GasMesa = 6;
        static readonly GasLook[] GasLooks =
        {
            // Maple City: brick and white with a red band.
            new GasLook { Band = "#D2322A", Second = "#F3F0E9", Wall = "brick", WallHex = "#A4553F", Zoom = 1.6f, Foot = "ashlar", FootHex = "#B9B2A4", Post = "#ECEAE4", Frame = "#2A2E33", Lit = "#FFF4DE", Floor = "terrazzo", FloorHex = "#CFCBC2", InWall = "#EFE9DC", InBack = "#D2322A", Flower = "#D9455F" },
            // The desert: an old highway station with a swept-up roof, neon and round-topped pumps.
            new GasLook { Band = "#1E8C8A", Second = "#F5E3BC", Wall = "stucco", WallHex = "#EFD9AE", Foot = "tile", FootHex = "#C4553B", Post = "#F0E4C8", Frame = "#B5402F", Lit = "#FF7A5C", Floor = "tile", FloorHex = "#D9C7A2", InWall = "#F3E3C2", InBack = "#1E8C8A", Roof = GasRoof.Wing, Old = true, Leaf = "#7C8F5E", Flower = "#E8743B" },
            // The mountains: log posts on stone feet, a gable with snow on it.
            new GasLook { Band = "#2C5A40", Second = "#EADBBB", Wall = "boards", WallHex = "#8A5E3C", Foot = "ashlar", FootHex = "#8F8A83", Post = "#6B4529", Frame = "#33241A", Lit = "#FFD99A", Floor = "planks", FloorHex = "#8E6844", InWall = "#E6D7BC", InBack = "#7A5236", Roof = GasRoof.Gable, Snow = true, Leaf = "#3E5E43" },
            // The beach: white walls, clay tiles, sea green.
            new GasLook { Band = "#2A9AA6", Second = "#F8CBA6", Wall = "stucco", WallHex = "#F7F1E5", Foot = "mosaic", FootHex = "#3E9DA8", Post = "#F7F1E5", Frame = "#F4F1EA", Lit = "#FFF1D2", Floor = "tile", FloorHex = "#E6D6BC", InWall = "#F6EEDD", InBack = "#2A9AA6", Roof = GasRoof.Hip, Flower = "#E0457B" },
            // Silver Bay and the tracks: dark metal, round corners, a blue line of light, car chargers.
            new GasLook { Band = "#1A212E", Second = "#DDE2E6", Letter = "#EAF6FF", Wall = "slabs", WallHex = "#C3C8CC", Foot = "concrete", FootHex = "#6E747A", Post = "#2A313C", Frame = "#14181E", Lit = "#42BCFF", Floor = "concrete", FloorHex = "#B9BCBE", InWall = "#E6E9EB", InBack = "#1A212E", Round = true, Charge = true, Flower = "#B07CD8" },
            // Truck stops: big, tin and red, with diesel lanes a rig fits under.
            new GasLook { Band = "#24457A", Second = "#F1EFE8", Wall = "corrugated", WallHex = "#D3D7DA", Foot = "brick", FootHex = "#8E4A38", Post = "#E4E6E6", Frame = "#22304A", Lit = "#FFF4DE", Floor = "tile", FloorHex = "#CBC6BA", InWall = "#ECE8DC", InBack = "#24457A", Leaf = "#5E8049" },
            new GasLook { Band = "#C0362C", Second = "#F3E6CB", Wall = "boards", WallHex = "#C9A87E", Foot = "ashlar", FootHex = "#A8714F", Post = "#E6DDCB", Frame = "#4A2A1E", Lit = "#FFE2AE", Floor = "tile", FloorHex = "#C9B596", InWall = "#F0E2C6", InBack = "#C0362C", Snow = true, Old = true, Leaf = "#6E7F52" },
        };

        /// One station standing in the world.
        class GasStop
        {
            public Transform G; public GasLook Look; public GasLayout Plan; public string Name; public int Seed; public float Price;
            public GameObject Near, Room, Dark, Painted; public Rect Zone; public readonly List<Vector3> Pumps = new List<Vector3>();
            public readonly MainRoom Inside = new MainRoom(); public Transform[] Doors; public float Open;
            public bool NearUp, RoomUp;
        }
        readonly List<GasStop> gasStops = new List<GasStop>();

        // ---------- Shapes ----------

        /// Points round a box with rounded corners, the way the clock runs backward seen from above.
        static List<Vector2> Rounded(float cx, float cz, float hw, float hd, float r)
        {
            var p = new List<Vector2>(); int n = r < 0.12f ? 1 : 7;
            for (int c = 0; c < 4; c++)
            {
                float mx = cx + (c == 0 || c == 1 ? 1 : -1) * (hw - r), mz = cz + (c == 1 || c == 2 ? 1 : -1) * (hd - r);
                for (int i = 0; i <= n; i++) { float a = (-90 + c * 90 + 90f * i / n) * Mathf.Deg2Rad; p.Add(new Vector2(mx + Mathf.Cos(a) * r, mz + Mathf.Sin(a) * r)); }
            }
            return p;
        }

        /// A wall round those points, seen from outside. lid: closes it, top and bottom.
        static void Hoop(Kit k, Material m, List<Vector2> p, float y0, float y1, bool top = false, bool under = false)
        {
            float u = 0; var mid = Vector2.zero; foreach (var q in p) mid += q / p.Count;
            for (int i = 0; i < p.Count; i++)
            {
                var a = p[i]; var b = p[(i + 1) % p.Count]; float w = (b - a).magnitude;
                if (w > 0.001f) k.Quad(m, V(a.x, y0, a.y), V(a.x, y1, a.y), V(b.x, y1, b.y), V(b.x, y0, b.y), new Vector2(u, y0) / 2, new Vector2(u, y1) / 2, new Vector2(u + w, y1) / 2, new Vector2(u + w, y0) / 2);
                u += w; if (w <= 0.001f) continue;
                if (top) k.Tri(m, V(mid.x, y1, mid.y), V(b.x, y1, b.y), V(a.x, y1, a.y), mid / 2, b / 2, a / 2);
                if (under) k.Tri(m, V(mid.x, y0, mid.y), V(a.x, y0, a.y), V(b.x, y0, b.y), mid / 2, a / 2, b / 2);
            }
        }

        /// A hose or cable hanging between two points.
        static void Hose(Kit k, Material m, Vector3 a, Vector3 b, float sag, float r, int n = 10, int sides = 6)
        {
            var last = a;
            for (int i = 1; i <= n; i++) { float t = i / (float)n; var q = Vector3.Lerp(a, b, t) - Vector3.up * (4 * sag * t * (1 - t)); k.Tube(m, last, q, r, sides, false); last = q; }
        }

        // ---------- The station ----------

        void BuildStation(Vector3 at, float yaw, GasLayout plan, int look, string name, List<Rect> carSolids) { var steps = StationSteps(at, yaw, plan, look, name, carSolids, gasStops.Count); while (steps.MoveNext()) { } }

        /// In the West a station is a parcel like everything else there: made around zero, then moved to its place, and it comes and goes with you.
        IEnumerator StationSteps(Vector3 at, float yaw, GasLayout plan, int look, string name, List<Rect> carSolids, int seed)
        {
            var home = parcel; bool away = home != null;
            var s = new GasStop { Look = GasLooks[look], Plan = plan, Name = name, Seed = seed, Price = 3.19f + (seed * 7 % 5) * 0.1f };
            var g = s.G = new GameObject(name + " station").transform;
            g.SetParent(root, false); g.position = at; g.rotation = Quaternion.Euler(0, yaw, 0);
            Rect World2(float x0, float x1, float z0, float z1) { var a = g.TransformPoint(V(x0, 0, z0)); var b = g.TransformPoint(V(x1, 0, z1)); return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.z, b.z), Mathf.Max(a.x, b.x), Mathf.Max(a.z, b.z)); }

            var k = new Kit { Chart = true }; var glow = new Kit();
            GasLot(s, k); GasCanopy(s, k, glow); GasShell(s, k); GasSign(s, k);
            for (int i = 0; i < plan.Islands; i++) GasIsland(s, k, plan.Canopy.x + (i - (plan.Islands - 1) / 2f) * plan.Gap, plan.Canopy.y);
            if (away) { yield return null; for (var b = k.BuildSteps(g, "Station", true, true); b.MoveNext();) yield return null; } else Sightline.Add(k.Build(g, "Station", true, true));
            foreach (var r in glow.Build(g, "Station lights", false, true).GetComponentsInChildren<Renderer>()) LampGlows.Add(r);
            GasPainted(s); GasLetters(s); if (away) yield return null;
            var light = new GameObject("Canopy light").AddComponent<Light>();
            light.transform.SetParent(g, false); light.transform.localPosition = V(plan.Canopy.x, plan.High - 0.6f, plan.Canopy.y);
            light.type = LightType.Point; light.range = plan.Islands > 2 ? 24 : 16; light.intensity = 1.2f; light.color = Shapes.Hex(s.Look.Charge ? "#E4F1FF" : "#FFF1D6");
            StreetLights.Add(light);

            // The shop: only the walls stop you, with a way in at the front. (Thicker than they look, or a runner steps right over them.) Cars stay out of all of it.
            float w = plan.Hall.x, deep = plan.Hall.y, sx = plan.Shop.x, sz = plan.Shop.y; const float t = 0.2f;
            var foot = World2(sx - w, sx + w, sz, sz + deep);
            if (!away) { Solids.Remove(gasHold); carSolids.Remove(gasHold); }
            foreach (var (x0, x1, z0, z1) in new[] { (-w, w, deep - t, deep), (-w, -w + 0.5f, 0, deep), (w - 0.5f, w, 0, deep), (-w, -GasDoor, 0, 0.55f), (GasDoor, w, 0, 0.55f) }) Solids.Add(World2(sx + x0, sx + x1, sz + z0, sz + z1));
            GasRoomSolids(s, (x0, x1, z0, z1) => Solids.Add(World2(sx + x0, sx + x1, sz + z0, sz + z1)));
            if (!away) { CarOnly.Add(foot); carSolids.Add(foot); }
            var inner = World2(sx - w + t, sx + w - t, sz, sz + deep - t); if (!away) Rooms.Add((inner, GasCeil));
            Roofs.Add((foot, 4.3f)); Map.Add((foot, MapBlock, 3));
            foreach (var b in GasParked(s)) { var r = World2(b.x - 1, b.x + 1, b.y - 2.3f, b.y + 2.3f); Solids.Add(r); if (!away) carSolids.Add(r); }
            var pad = World2(plan.Pad.xMin, plan.Pad.xMax, plan.Pad.yMin, plan.Pad.yMax);
            if (plan != GasLayout.Truck) { Map.Add((pad, MapLot, 2)); Pins.Add((pad.center, Shapes.Hex("#FFD166"), "Pump & Go")); }

            // Where you can fill up: the lanes under the canopy. A towed car is left in the middle one.
            var c = plan.Canopy; var half = plan.Size / 2;
            s.Zone = World2(c.x - half.x - 0.8f, c.x + half.x + 0.8f, c.y - half.y, c.y + half.y);
            if (away)
            {
                s.Inside.At = g.TransformPoint(V(sx, 0, sz + 2)); var room = (home.W(inner), home.At.y + at.y + GasCeil);
                home.Shown = (p, up) =>
                {
                    if (up) { s.Zone = p.W(s.Zone); for (int i = 0; i < s.Pumps.Count; i++) s.Pumps[i] = p.W(s.Pumps[i]); s.Inside.At = p.W(s.Inside.At); gasStops.Add(s); GasZones.Add(s.Zone); Rooms.Add(room); return; }
                    if (gasMaking == s) { gasMaking = null; gasSteps = null; } gasStops.Remove(s); GasZones.Remove(s.Zone); Rooms.Remove(room);
                };
                yield break;
            }
            GasZones.Add(s.Zone); GasStops.Add(g.TransformPoint(V(c.x, 0, c.y))); gasYaw.Add(Mathf.Repeat(yaw + 180, 360));
            s.Inside.At = g.TransformPoint(V(sx, 0, sz + 2));
            gasStops.Add(s);
            GasReport.Add($"{name} {(plan == GasLayout.Full ? "full" : plan == GasLayout.Compact ? "compact" : plan == GasLayout.Truck ? "truck" : "main")} look {look} at {at.x:0},{at.z:0} yaw {yaw:0} {District(at)}");
        }

        /// The lot: worn asphalt, a concrete slab under the canopy, painted lines, drains, curbed beds.
        static void GasLot(GasStop s, Kit k)
        {
            var p = s.Plan; var c = p.Canopy; var r = p.Pad;
            if (p != GasLayout.Truck) k.Ground(Surf.Get("asphalt", "#77787A"), r, 0.026f);
            var slab = new Rect(c.x - p.Size.x / 2 - 0.4f, c.y - p.Size.y / 2 - 0.1f, p.Size.x + 0.8f, p.Size.y + 0.2f);
            k.Ground(Surf.Get("concrete", "#C9C5BB"), slab, 0.036f);
            var joint = Pt("#8E8A80", 0.1f); var paint = Surf.Get("marks", "#F1EEE4"); var yellow = Surf.Get("marks", "#E8B42C");
            void Line(Material m, float x0, float x1, float z0, float z1, float y = 0.043f) => k.Ground(m, Rect.MinMaxRect(x0, z0, x1, z1), y);
            for (float x = slab.xMin + 3; x < slab.xMax - 1; x += 3) Line(joint, x, x + 0.025f, slab.yMin, slab.yMax, 0.04f);
            for (float z = slab.yMin + 3; z < slab.yMax - 1; z += 3) Line(joint, slab.xMin, slab.xMax, z, z + 0.025f, 0.04f);
            // The spill drain round the slab, dark spots where cars stand.
            foreach (var z in new[] { slab.yMin + 0.15f, slab.yMax - 0.27f }) Line(Pt("#3B3D40", 0.4f), slab.xMin + 0.1f, slab.xMax - 0.1f, z, z + 0.12f);
            var oil = Pt("#7F7B73", 0.3f); var rng = new System.Random(s.Seed * 17 + 3); float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            for (int i = 0; i < p.Islands * 3; i++) k.Disc(oil, V(R(slab.xMin + 1, slab.xMax - 1), 0.0385f, R(slab.yMin + 1, slab.yMax - 1)), R(0.12f, 0.42f), 12);
            for (int i = 0; i < p.Islands; i++)
            {
                float x = c.x + (i - (p.Islands - 1) / 2f) * p.Gap, h = p.Island / 2;
                foreach (int e in new[] { -1, 1 }) Line(yellow, x + e * 0.78f - 0.05f, x + e * 0.78f + 0.05f, c.y - h, c.y + h);
            }
            // The walk along the shop, with a painted curb and stalls in front of it.
            float w = p.Hall.x, sx = p.Shop.x, sz = p.Shop.y;
            k.Ground(Surf.Get("paving", "#CFC8BA"), Rect.MinMaxRect(sx - w, sz - 1.5f, sx + w, sz), 0.045f);
            Line(Pt(s.Look.Band, 0.3f), sx - w, sx + w, sz - 1.62f, sz - 1.5f, 0.05f);
            if (p.Stalls)
                foreach (int e in new[] { -1, 1 })
                {
                    for (int i = 0; i < 4; i++) Line(paint, sx + e * (w + 0.7f + i * 2.7f) - 0.05f, sx + e * (w + 0.7f + i * 2.7f) + 0.05f, sz + 1.2f, sz + 6.2f);
                    Line(paint, Mathf.Min(sx + e * (w + 0.7f), sx + e * (w + 8.8f)), Mathf.Max(sx + e * (w + 0.7f), sx + e * (w + 8.8f)), sz + 6.2f, sz + 6.3f);
                }
            // Arrows on the way in and out.
            foreach (int e in new[] { -1, 1 })
            {
                float x = c.x + e * (p.Size.x / 2 - 0.4f), z = p == GasLayout.Truck ? -2.6f : r.yMin + 0.4f; if (p == GasLayout.Compact) break;
                Line(paint, x - 0.07f, x + 0.07f, z, z + 1.1f);
                float tip = e < 0 ? z + 1.6f : z - 0.5f, back = e < 0 ? z + 1.1f : z;
                if (e < 0) k.Tri(paint, V(x - 0.25f, 0.043f, back), V(x, 0.043f, tip), V(x + 0.25f, 0.043f, back), Vector2.zero, Vector2.up, Vector2.right); else k.Tri(paint, V(x + 0.25f, 0.043f, back), V(x, 0.043f, tip), V(x - 0.25f, 0.043f, back), Vector2.zero, Vector2.up, Vector2.right);
            }
            // The bed the sign stands in.
            Hoop(k, Surf.Get("concrete", "#D2CDC2"), Rounded(p.Sign.x, p.Sign.y, 0.95f, 1.75f, 0.5f), 0, 0.2f, true);
            Hoop(k, s.Look.Snow ? PineSnow : Surf.Get("dirt", "#8A6A4E"), Rounded(p.Sign.x, p.Sign.y, 0.82f, 1.62f, 0.4f), 0.2f, 0.23f, true);
        }

        void GasCanopy(GasStop s, Kit k, Kit glow)
        {
            var p = s.Plan; var l = s.Look; var c = p.Canopy; float hw = p.Size.x / 2, hd = p.Size.y / 2, h = p.High;
            var band = Pt(l.Band, 0.55f); var second = Pt(l.Second, 0.5f); var lit = Shapes.Glow(Shapes.Hex(l.Lit)); var steel = Pt("#C9CDD0", 0.6f); var white = Surf.Get("corrugated", "#ECEBE6", 2);
            // Posts at both ends of every island.
            for (int i = 0; i < p.Islands; i++)
                foreach (int e in new[] { -1, 1 })
                {
                    float x = c.x + (i - (p.Islands - 1) / 2f) * p.Gap, z = c.y + e * (p.Island / 2 - 0.55f);
                    switch (l.Roof)
                    {
                        case GasRoof.Gable:
                            Slab(k, Surf.Get(l.Foot, l.FootHex), x - 0.36f, x + 0.36f, 0, 1.15f, z - 0.36f, z + 0.36f); Slab(k, Surf.Get("slabs", "#B5AFA4"), x - 0.42f, x + 0.42f, 1.15f, 1.25f, z - 0.42f, z + 0.42f, true);
                            k.Cyl(Surf.Get("timber", l.Post), V(x, 1.25f, z), 0.2f, h - 1.25f, 12);
                            foreach (int q in new[] { -1, 1 }) k.Tube(Surf.Get("timber", l.Post), V(x, h - 1.3f, z), V(x + q * 1.2f, h - 0.05f, z), 0.09f, 8);
                            break;
                        case GasRoof.Hip:
                            Slab(k, Surf.Get(l.Foot, l.FootHex), x - 0.33f, x + 0.33f, 0, 0.9f, z - 0.33f, z + 0.33f); Slab(k, Surf.Get("stucco", l.Post), x - 0.28f, x + 0.28f, 0.9f, h, z - 0.28f, z + 0.28f);
                            foreach (var (y, o) in new[] { (0.9f, 0.38f), (h - 0.35f, 0.34f), (h - 0.2f, 0.42f) }) Slab(k, Surf.Get("concrete", "#EADFCB"), x - o, x + o, y, y + 0.12f, z - o, z + o, true);
                            break;
                        case GasRoof.Wing:
                            // Two slim legs leaning apart.
                            foreach (int q in new[] { -1, 1 }) k.Tube(Pt(l.Post, 0.5f), V(x, 0.2f, z), V(x + q * 0.55f, h + 0.25f, z), 0.075f, 10);
                            Slab(k, Surf.Get(l.Foot, l.FootHex, 0.5f), x - 0.28f, x + 0.28f, 0, 0.55f, z - 0.28f, z + 0.28f);
                            break;
                        default:
                            float o2 = p.Islands > 2 ? 0.27f : 0.22f; Slab(k, Pt(l.Post, 0.5f), x - o2, x + o2, 0.9f, h, z - o2, z + o2); Slab(k, Surf.Get(l.Foot, l.FootHex, l.Foot == "brick" ? 1.6f : 1), x - o2 - 0.1f, x + o2 + 0.1f, 0, 0.9f, z - o2 - 0.1f, z + o2 + 0.1f); Slab(k, Surf.Get("concrete", "#D8D3C8"), x - o2 - 0.14f, x + o2 + 0.14f, 0.9f, 0.98f, z - o2 - 0.14f, z + o2 + 0.14f, true);
                            foreach (int q in new[] { -1, 1 }) k.Box(band, V(x + q * (o2 + 0.012f), h - 1.5f, z), V(0.02f, 1.6f, 0.2f));
                            if (l.Charge) foreach (int q in new[] { -1, 1 }) glow.Box(lit, V(x + q * (o2 + 0.03f), h - 1.5f, z), V(0.02f, 2.2f, 0.04f));
                            break;
                    }
                }
            // Lamps set into the ceiling: a frame that's always there, the light itself at night.
            void Lamp(float x, float y, float z)
            {
                k.Box(Pt("#A9AEB2", 0.6f), V(x, y - 0.03f, z), V(0.74f, 0.06f, 0.74f), 0, 0.5f, false, true); k.Box(Pt("#F6F5EF", 0.6f), V(x, y - 0.062f, z), V(0.62f, 0.01f, 0.62f), 0, 0.5f, false, true);
                glow.Box(Shapes.Glow(Shapes.Hex(l.Charge ? "#EEF7FF" : "#FFF6E0")), V(x, y - 0.07f, z), V(0.62f, 0.01f, 0.62f), 0, 0.5f, false, true);
            }
            int across = Mathf.Max(2, Mathf.RoundToInt(p.Size.x / 3.6f)), along = Mathf.Max(2, Mathf.RoundToInt(p.Size.y / 3.4f));
            for (int i = 0; i < across; i++) for (int j = 0; j < along; j++)
                { float x = c.x - hw + (i + 0.5f) * p.Size.x / across, z = c.y - hd + (j + 0.5f) * p.Size.y / along; Lamp(x, l.Roof == GasRoof.Wing ? h + 0.2f + Mathf.Abs(z - c.y) / hd * 0.85f : h, z); }

            switch (l.Roof)
            {
                case GasRoof.Flat:
                {
                    float r = l.Round ? 1.5f : 0.1f, tall = p.Islands > 2 ? 1.25f : 0.95f; var ring = Rounded(c.x, c.y, hw, hd, r); var outer = Rounded(c.x, c.y, hw + 0.05f, hd + 0.05f, r + 0.05f); var lip = Rounded(c.x, c.y, hw + 0.09f, hd + 0.09f, r + 0.09f);
                    Hoop(k, second, ring, h, h + tall, false, true);
                    for (float x = c.x - hw + 0.6f; x < c.x + hw; x += 0.6f) k.Box(Pt("#CFCFC9", 0.4f), V(x, h - 0.006f, c.y), V(0.02f, 0.012f, p.Size.y - 0.5f), 0, 0.5f, false, true);
                    Hoop(k, band, outer, h + tall * 0.24f, h + tall * 0.86f); Hoop(k, second, lip, h + tall * 0.86f, h + tall, true, true); Hoop(k, second, lip, h + tall * 0.18f, h + tall * 0.24f, true, true);
                    Hoop(glow, lit, Rounded(c.x, c.y, hw + 0.06f, hd + 0.06f, r + 0.06f), h + 0.02f, h + tall * 0.13f); if (l.Charge) Hoop(k, lit, Rounded(c.x, c.y, hw + 0.055f, hd + 0.055f, r + 0.055f), h + 0.04f, h + tall * 0.12f);
                    // On top: ribbed deck, a drain, a vent.
                    k.Box(white, V(c.x, h + tall - 0.03f, c.y), V(p.Size.x - 1.2f - r, 0.12f, p.Size.y - 1.2f - r)); k.Cyl(steel, V(c.x + hw * 0.4f, h + tall, c.y), 0.12f, 0.35f, 10);
                    if (l.Snow) Hoop(k, PineSnow, Rounded(c.x, c.y, hw - 0.1f, hd - 0.1f, 0.6f), h + tall, h + tall + 0.16f, true);
                    break;
                }
                case GasRoof.Wing:
                {
                    // Two wings rising from the middle to the street and to the shop, thin at the edge.
                    var under = Pt("#F3EBD6", 0.4f);
                    foreach (int e in new[] { -1, 1 })
                    {
                        float zi = c.y, zo = c.y + e * (hd + 0.4f), yi = h + 0.2f, yo = h + 1.25f; Vector3 A(float x, float y, float z) => V(c.x + x, y, z);
                        void Q(Material m, Vector3 a, Vector3 b, Vector3 d, Vector3 f) { if (e > 0) k.Face(m, a, b, d, f, Vector2.one * 0.5f); else k.Face(m, f, d, b, a, Vector2.one * 0.5f); }
                        Q(white, A(-hw, yi + 0.42f, zi), A(-hw, yo + 0.22f, zo), A(hw, yo + 0.22f, zo), A(hw, yi + 0.42f, zi));
                        Q(under, A(hw, yi, zi), A(hw, yo, zo), A(-hw, yo, zo), A(-hw, yi, zi));
                        Q(band, A(hw + 0.02f, yo - 0.1f, zo + e * 0.03f), A(hw + 0.02f, yo + 0.34f, zo + e * 0.03f), A(-hw - 0.02f, yo + 0.34f, zo + e * 0.03f), A(-hw - 0.02f, yo - 0.1f, zo + e * 0.03f));
                        foreach (int q in new[] { -1, 1 })
                        {
                            Vector3 a = A(q * (hw + 0.03f), yi - 0.06f, zi), b = A(q * (hw + 0.03f), yi + 0.5f, zi), d = A(q * (hw + 0.03f), yo + 0.34f, zo), f = A(q * (hw + 0.03f), yo - 0.1f, zo);
                            if (q * e > 0) k.Face(band, a, b, d, f, Vector2.one * 0.5f); else k.Face(band, f, d, b, a, Vector2.one * 0.5f);
                            k.Tube(lit, a + V(q * 0.05f, 0.3f, 0), f + V(q * 0.05f, 0.24f, 0), 0.028f, 8, false);
                        }
                        foreach (var y in new[] { 0.03f, 0.21f }) k.Tube(lit, A(-hw, yo + y, zo + e * 0.07f), A(hw, yo + y, zo + e * 0.07f), 0.026f, 8, false);
                        for (float x = -hw + 1; x < hw; x += 1.6f) k.Tube(Pt(l.Frame, 0.4f), A(x, yi - 0.03f, zi), A(x, yo - 0.03f, zo - e * 0.2f), 0.04f, 6, false);
                    }
                    k.Box(Pt(l.Frame, 0.45f), V(c.x, h + 0.18f, c.y), V(p.Size.x - 0.2f, 0.3f, 0.36f), 0, 0.5f, true, true);
                    break;
                }
                case GasRoof.Gable:
                {
                    var log = Surf.Get("timber", l.Post); var dark = Surf.Get("timber", l.Frame); float rise = 2.3f;
                    foreach (int e in new[] { -1, 1 }) { Slab(k, log, c.x - hw, c.x + hw, h - 0.04f, h + 0.32f, c.y + e * (hd - 0.6f) - 0.16f, c.y + e * (hd - 0.6f) + 0.16f, true); Slab(k, dark, c.x - hw - 0.5f, c.x + hw + 0.5f, h - 0.12f, h + 0.14f, c.y + e * (hd + 0.42f) - 0.05f, c.y + e * (hd + 0.42f) + 0.05f, true); }
                    k.Gable(Surf.Get("shingle", "#5A4C42"), Surf.Get("boards", "#9A7450"), V(c.x, h + 0.3f, c.y), p.Size.x, p.Size.y, rise, 0, 0.45f);
                    k.Gable(PineSnow, PineSnow, V(c.x, h + 0.5f, c.y), p.Size.x + 0.2f, p.Size.y + 0.1f, rise, 0, 0.35f);
                    // Trusses showing underneath, and the timbers on both gable ends.
                    for (float x = -hw; x <= hw + 0.01f; x += p.Size.x / 5)
                    {
                        Slab(k, log, c.x + x - 0.1f, c.x + x + 0.1f, h + 0.02f, h + 0.26f, c.y - hd, c.y + hd, true); k.Tube(log, V(c.x + x, h + 0.2f, c.y), V(c.x + x, h + rise, c.y), 0.09f, 8);
                        foreach (int e in new[] { -1, 1 }) k.Tube(log, V(c.x + x, h + 0.25f, c.y), V(c.x + x, h + rise * 0.55f + 0.2f, c.y + e * hd * 0.45f), 0.07f, 8);
                    }
                    for (int i = 0; i < 26; i++) foreach (int e in new[] { -1, 1 }) { float x = c.x - hw + (i + 0.5f) * p.Size.x / 26, len = 0.12f + (i * 7 % 5) * 0.06f; k.Cyl(Pt("#DCEBF5", 0.85f), V(x, h - 0.02f - len, c.y + e * (hd + 0.46f)), 0.004f, len, 5, false, 0.5f, 0.022f); }
                    break;
                }
                case GasRoof.Hip:
                {
                    var tile = Surf.Get("rooftile", "#C46A45"); var wood = Surf.Get("timber", "#6E4A30");
                    Slab(k, Surf.Get("stucco", l.Post), c.x - hw + 0.3f, c.x + hw - 0.3f, h - 0.05f, h + 0.5f, c.y - hd + 0.3f, c.y + hd - 0.3f, true);
                    foreach (int e in new[] { -1, 1 }) Slab(k, band, c.x - hw + 0.28f, c.x + hw - 0.28f, h + 0.02f, h + 0.42f, c.y + e * (hd - 0.29f) - 0.02f, c.y + e * (hd - 0.29f) + 0.02f);
                    k.Hip(tile, V(c.x, h + 0.52f, c.y), p.Size.x, p.Size.y, 1.9f, 0, 0.4f); k.Box(wood, V(c.x, h + 0.49f, c.y), V(p.Size.x + 0.7f, 0.05f, p.Size.y + 0.7f), 0, 0.5f, false, true);
                    k.Tube(tile, V(c.x - hw + hd, h + 2.42f, c.y), V(c.x + hw - hd, h + 2.42f, c.y), 0.14f, 8);
                    for (float x = -hw; x <= hw; x += 0.7f) foreach (int e in new[] { -1, 1 }) k.Box(wood, V(c.x + x, h + 0.41f, c.y + e * (hd + 0.02f)), V(0.09f, 0.14f, 0.62f), 0, 0.5f, false, true);
                    break;
                }
            }
        }

        /// The raised island two pumps stand on.
        void GasIsland(GasStop s, Kit k, float x, float z)
        {
            var p = s.Plan; float h = p.Island / 2; var l = s.Look;
            Hoop(k, Surf.Get("concrete", "#D9D5CA"), Rounded(x, z, 0.6f, h, 0.5f), 0, 0.2f, true); Hoop(k, Pt("#E8B42C", 0.35f), Rounded(x, z, 0.612f, h + 0.012f, 0.51f), 0.03f, 0.15f);
            float off = p == GasLayout.Truck ? 2.4f : 1.15f;
            foreach (int e in new[] { -1, 1 })
            {
                float pz = z + e * off; s.Pumps.Add(s.G.TransformPoint(V(x, 0.2f, pz)));
                PumpBody(new Pen(k, x, pz, 0, 0.2f), l);
            }
            // Steel hoops guard both ends.
            var guard = Pt(l.Old ? l.Frame : "#E3B52E", 0.5f);
            foreach (int e in new[] { -1, 1 })
            {
                float gz = z + e * (h - 0.12f);
                foreach (int q in new[] { -1, 1 }) k.Cyl(guard, V(x + q * 0.34f, 0.2f, gz), 0.055f, 0.72f, 10); k.Tube(guard, V(x - 0.34f, 0.92f, gz), V(x + 0.34f, 0.92f, gz), 0.055f, 10);
            }
        }

        /// The big shapes of a pump. Its faces look both ways across the island.
        static void PumpBody(Pen p, GasLook l)
        {
            var band = Pt(l.Band, 0.6f); var shell = Pt(l.Old ? l.Second : "#EDEBE5", 0.55f); var dark = Pt("#23272D", 0.5f);
            if (l.Old)
            {
                // A round-shouldered pump with a glass globe on top.
                p.Box(dark, 0, 0.06f, 0, 0.52f, 0.12f, 0.66f); p.Box(band, 0, 0.62f, 0, 0.46f, 1.0f, 0.6f); p.Box(shell, 0, 1.36f, 0, 0.44f, 0.5f, 0.58f);
                p.Tube(shell, V(-0.22f, 1.6f, 0), V(0.22f, 1.6f, 0), 0.29f, 20); p.Box(Nickel, 0, 1.11f, 0, 0.49f, 0.05f, 0.63f); p.Cyl(Nickel, 0, 1.87f, 0, 0.09f, 0.08f, 12);
                p.Tube(Pt(l.Frame, 0.6f), V(-0.09f, 2.15f, 0), V(0.09f, 2.15f, 0), 0.23f, 22); return;
            }
            p.Box(dark, 0, 0.05f, 0, 0.5f, 0.1f, 0.94f); p.Box(shell, 0, 0.72f, 0, 0.48f, 1.24f, 0.92f); p.Box(dark, 0, 1.45f, 0, 0.5f, 0.26f, 0.94f); p.Box(band, 0, 1.72f, 0, 0.54f, 0.3f, 1.0f, true); p.Box(shell, 0, 1.89f, 0, 0.5f, 0.05f, 0.96f);
        }

        /// Everything on a pump you only see from close by: screen, card reader, grades, nozzles and hoses.
        static void PumpParts(Pen p, GasLook l, Transform g, Vector3 local, float price, bool truck)
        {
            var dark = Pt("#1D2025", 0.5f); var rubber = Pt("#17181A", 0.3f); string[] grade = { "#2F8F4E", "#2D5BA8", "#C8322E" };
            foreach (int e in new[] { -1, 1 })
            {
                float x = e * (l.Old ? 0.235f : 0.245f);
                if (l.Old)
                {
                    // The clock face, turning numbers, a brass plate.
                    p.Tube(Nickel, V(x, 1.52f, 0), V(x + e * 0.015f, 1.52f, 0), 0.2f, 24); p.Tube(Pt("#FBF7EA", 0.5f), V(x, 1.52f, 0), V(x + e * 0.02f, 1.52f, 0), 0.175f, 24);
                    for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6; p.Box(dark, x + e * 0.021f, 1.52f + Mathf.Sin(a) * 0.145f, Mathf.Cos(a) * 0.145f, 0.004f, 0.02f, 0.02f); }
                    p.Tube(Pt("#C8322E"), V(x + e * 0.024f, 1.52f, 0), V(x + e * 0.024f, 1.63f, 0.06f), 0.006f, 5);
                    p.Box(dark, x, 1.24f, 0, 0.012f, 0.12f, 0.36f); p.Box(Pt("#FBF7EA"), x + e * 0.005f, 1.24f, 0, 0.012f, 0.08f, 0.3f); p.Box(Pt(l.Second, 0.5f), x, 0.74f, 0, 0.008f, 0.34f, 0.4f); p.Box(Pt(l.Frame, 0.5f), x + e * 0.004f, 0.74f, 0, 0.008f, 0.1f, 0.3f);
                }
                else
                {
                    // Screen with the sale on it, keypad, card slot and receipt slot.
                    p.Box(dark, x, 1.12f, 0.02f, 0.03f, 0.34f, 0.44f); p.Box(Shapes.Glow(Shapes.Hex("#BFE6F5")), x + e * 0.016f, 1.16f, 0.02f, 0.004f, 0.2f, 0.36f);
                    p.Box(Pt("#2F8F4E"), x + e * 0.019f, 1.22f, 0.02f, 0.003f, 0.04f, 0.34f); for (int i = 0; i < 2; i++) p.Box(dark, x + e * 0.019f, 1.15f - i * 0.05f, -0.03f, 0.003f, 0.022f, 0.2f);
                    for (int i = 0; i < 12; i++) p.Box(Pt("#C9CDD0", 0.5f), x + e * 0.02f, 0.99f - i / 3 * 0.001f - (i / 3) * 0.028f + 0.02f, -0.12f + (i % 3) * 0.036f, 0.008f, 0.02f, 0.026f);
                    p.Box(Pt("#3A3F46"), x, 0.94f, 0.13f, 0.05f, 0.09f, 0.11f); p.Box(Pt("#58D68D"), x + e * 0.027f, 0.95f, 0.13f, 0.004f, 0.012f, 0.08f);
                    // Three grades with their prices.
                    for (int i = 0; i < 3; i++) { float z = -0.24f + i * 0.24f; p.Box(Pt(grade[i], 0.5f), x, 0.72f, z, 0.02f, 0.17f, 0.2f); p.Box(Pt("#FFFFFF", 0.4f), x + e * 0.011f, 0.755f, z, 0.004f, 0.055f, 0.14f); p.Tube(Pt("#F2C14E", 0.5f), V(x, 0.68f, z), V(x + e * 0.02f, 0.68f, z), 0.026f, 12); }
                    p.Box(Pt("#F2EEDF", 0.1f), x, 0.45f, 0.2f, 0.004f, 0.16f, 0.24f); p.Box(Pt("#C8322E", 0.1f), x + e * 0.002f, 0.5f, 0.2f, 0.004f, 0.04f, 0.2f);
                }
                // Nozzles in their holsters, each on a hose that loops down from the top.
                int n = l.Old ? 1 : truck ? 1 : 3;
                for (int i = 0; i < n; i++)
                {
                    float z = l.Old || truck ? 0.38f * e : (i - 1) * 0.13f - 0.0f + (e > 0 ? 0.56f : -0.56f) * 0; string cap = truck ? "#2F8F4E" : grade[i];
                    float side = l.Old || truck ? (l.Old ? 0.34f : 0.5f) * e : (i == 0 ? -0.5f : i == 1 ? 0.5f : 0.5f) * 1; float zz = l.Old || truck ? side : i == 0 ? -0.5f : 0.5f, xx = l.Old || truck ? 0 : e * (i == 1 ? 0.16f : i == 2 ? 0.02f : 0.1f), y = 0.98f;
                    if (i == 2 && e < 0) continue;
                    float o = Mathf.Sign(zz); p.Box(dark, xx, y, zz - o * 0.0f, 0.1f, 0.2f, 0.05f);
                    p.Tube(Pt(cap, 0.45f), V(xx, y + 0.06f, zz + o * 0.05f), V(xx, y - 0.1f, zz + o * 0.1f), 0.032f, 10); p.Tube(Nickel, V(xx, y + 0.06f, zz + o * 0.05f), V(xx, y + 0.17f, zz + o * 0.0f), 0.014f, 8); p.Tube(dark, V(xx, y - 0.02f, zz + o * 0.13f), V(xx, y - 0.12f, zz + o * 0.13f), 0.01f, 6);
                    var from = p.P(xx, l.Old ? 1.45f : 1.75f, zz * (l.Old ? 0.85f : 0.98f)); var low = p.P(xx, 0.32f, zz + o * 0.26f); var to = p.P(xx, y - 0.1f, zz + o * 0.1f);
                    var last = from; for (int q = 1; q <= 14; q++) { float t = q / 14f; var a = Vector3.Lerp(Vector3.Lerp(from, p.P(xx, 0.9f, zz + o * 0.42f), t), Vector3.Lerp(p.P(xx, 0.05f, zz + o * 0.34f), to, t), t); p.K.Tube(rubber, last, a, 0.017f, 7, false); last = a; }
                }
            }
            if (l.Old) foreach (int e in new[] { -1, 1 }) p.Tube(Shapes.Glow(Shapes.Hex("#FFF3D6")), V(e * 0.09f, 2.15f, 0), V(e * 0.105f, 2.15f, 0), 0.2f, 22);
            foreach (int e in new[] { -1, 1 })
            {
                if (l.Old) Letters(g, local + V(e * 0.115f, 2.35f, 0), "P&G", Shapes.Hex(l.Frame), 0.34f, 0.16f, -e * 90);
                else { Letters(g, local + V(e * 0.278f, 1.92f, 0), truck ? "DIESEL" : "Pump & Go", Shapes.Hex(l.Letter), 0.84f, 0.17f, -e * 90); Letters(g, local + V(e * 0.258f, 1.65f, 0), "$" + price.ToString("0.00"), Shapes.Hex("#FFC861"), 0.6f, 0.16f, -e * 90); }
            }
        }

        /// The shop from outside: walls, glass, sign board and roof.
        void GasShell(GasStop s, Kit k)
        {
            var l = s.Look; var p = s.Plan; float w = p.Hall.x, deep = p.Hall.y, sx = p.Shop.x, sz = p.Shop.y; const float t = 0.2f, head = 2.95f; float top = l.Roof == GasRoof.Gable ? 3.7f : 4.3f;
            var wall = Surf.Get(l.Wall, l.WallHex, l.Zoom); var foot = Surf.Get(l.Foot, l.FootHex, l.Foot == "brick" ? 1.6f : 1); var band = Pt(l.Band, 0.5f); var second = Pt(l.Second, 0.45f); var frame = Pt(l.Frame, 0.55f); var trim = Surf.Get("concrete", "#DDD7CA");
            void S(Material m, float x0, float x1, float y0, float y1, float z0, float z1, bool under = false) => Slab(k, m, sx + x0, sx + x1, y0, y1, sz + z0, sz + z1, under);
            S(wall, -w, -w + t, 0, top, 0, deep); S(wall, w - t, w, 0, top, 0, deep); S(wall, -w + t, w - t, 0, top, deep - t, deep);
            foreach (int e in new[] { -1, 1 }) { S(foot, e < 0 ? -w - 0.05f : w, e < 0 ? -w : w + 0.05f, 0, 0.8f, 0, deep + 0.05f); S(trim, e < 0 ? -w - 0.08f : w, e < 0 ? -w : w + 0.08f, 0.8f, 0.88f, 0, deep + 0.08f, true); }
            S(foot, -w, w, 0, 0.8f, deep, deep + 0.05f); S(trim, -w, w, 0.8f, 0.88f, deep, deep + 0.08f, true);
            // The front: a pier at each end, the board over the glass.
            foreach (int e in new[] { -1, 1 }) { float a = e < 0 ? -w : w - 0.5f; S(wall, a, a + 0.5f, 0.8f, head, 0, t); S(foot, a - 0.05f, a + 0.55f, 0, 0.8f, -0.05f, t); S(trim, a - 0.08f, a + 0.58f, 0.8f, 0.88f, -0.08f, t, true); }
            S(band, -w - 0.06f, w + 0.06f, head, head + 0.85f, -0.1f, t, true); S(second, -w - 0.08f, w + 0.08f, head + 0.02f, head + 0.12f, -0.12f, 0, true); S(second, -w - 0.08f, w + 0.08f, head + 0.77f, head + 0.88f, -0.14f, t, true);
            if (l.Charge || l.Roof == GasRoof.Wing) S(Shapes.Glow(Shapes.Hex(l.Lit)), -w, w, head - 0.05f, head - 0.01f, -0.09f, -0.05f, true);
            foreach (int e in new[] { -1, 1 })
            {
                float a = e < 0 ? -w + 0.5f : GasDoor, b = e < 0 ? -GasDoor : w - 0.5f; int n = Mathf.Max(2, Mathf.RoundToInt((b - a) / 1.35f));
                S(foot, a, b, 0, 0.42f, 0.02f, 0.18f); S(frame, a, b, 0.42f, 0.5f, 0, 0.18f, true); S(frame, a, b, 2.3f, 2.36f, 0.04f, 0.14f, true); S(frame, a, b, head - 0.08f, head, 0.03f, 0.15f, true);
                for (int i = 0; i <= n; i++) { float x = Mathf.Clamp(a + (b - a) * i / n, a + 0.035f, b - 0.035f); S(frame, x - 0.035f, x + 0.035f, 0.5f, head, 0.03f, 0.15f); }
            }
            S(frame, -GasDoor - 0.08f, GasDoor + 0.08f, 2.28f, 2.5f, -0.06f, 0.2f, true); S(Pt("#15181C", 0.7f), -0.13f, 0.13f, 2.34f, 2.44f, -0.075f, -0.06f);
            S(Surf.Get("slabs", "#9A948A"), -GasDoor, GasDoor, 0, 0.046f, -0.1f, 0.3f);
            // The roof.
            switch (l.Roof)
            {
                case GasRoof.Gable:
                    k.Gable(Surf.Get("shingle", "#5A4C42"), wall, V(sx, top, sz + deep / 2), 2 * w, deep, 2.4f, 0, 0.6f); k.Gable(PineSnow, PineSnow, V(sx, top + 0.2f, sz + deep / 2), 2 * w + 0.2f, deep, 2.4f, 0, 0.5f);
                    Slab(k, foot, sx + w * 0.5f, sx + w * 0.5f + 0.9f, top, top + 3.3f, sz + deep * 0.6f, sz + deep * 0.6f + 0.9f); Slab(k, trim, sx + w * 0.5f - 0.1f, sx + w * 0.5f + 1, top + 3.3f, top + 3.45f, sz + deep * 0.6f - 0.1f, sz + deep * 0.6f + 1, true);
                    break;
                case GasRoof.Hip:
                    foreach (int e in new[] { -1, 1 }) k.Gable(Surf.Get("rooftile", "#C46A45"), null, V(sx, top + 0.02f, sz + (e < 0 ? 0.25f : deep - 0.25f)), 2 * w, 0.9f, 0.42f, 0, 0.2f);
                    S(Surf.Get("gravel", "#8B867C"), -w + t, w - t, top - 0.3f, top - 0.2f, t, deep - t); S(wall, -w, w, head + 0.88f, top, 0, t); GasRoofThings(k, sx, top - 0.2f, sz, w, deep);
                    break;
                default:
                    S(wall, -w, w, head + 0.88f, top, 0, t); foreach (var (a, b, c, d) in new[] { (-w, w, 0f, t), (-w, w, deep - t, deep), (-w, -w + t, 0f, deep), (w - t, w, 0f, deep) }) S(l.Round ? frame : trim, a - 0.06f, b + 0.06f, top, top + 0.1f, c - 0.06f, d + 0.06f, true);
                    S(l.Snow ? PineSnow : Surf.Get("gravel", "#8B867C"), -w + t, w - t, top - 0.42f, top - 0.32f, t, deep - t); GasRoofThings(k, sx, top - 0.32f, sz, w, deep);
                    if (l.Roof == GasRoof.Wing)
                    {
                        // A tall fin through the roof, for the name.
                        S(band, w - 1.5f, w - 1.1f, 2.6f, 7.6f, 0.5f, 3.3f); foreach (var y in new[] { 7.6f, 7.8f, 8.0f }) S(second, w - 1.55f, w - 1.05f, y, y + 0.08f, 0.45f, 3.35f, true);
                        foreach (var z in new[] { 0.48f, 3.32f }) k.Tube(Shapes.Glow(Shapes.Hex(l.Lit)), V(sx + w - 1.3f, 3.9f, sz + z), V(sx + w - 1.3f, 7.5f, sz + z), 0.03f, 8, false);
                    }
                    break;
            }
            // Out the back: a steel door, the meter, a pipe.
            S(Pt("#4B4F55", 0.4f), w - 2.6f, w - 1.6f, 0, 2.1f, deep + 0.05f, deep + 0.1f); S(Pt("#8D9298", 0.6f), w - 3.4f, w - 3.0f, 1.2f, 1.75f, deep, deep + 0.2f, true); k.Tube(Pt("#6F757C", 0.6f), V(sx - w + 0.5f, 0.05f, sz + deep + 0.12f), V(sx - w + 0.5f, top - 0.2f, sz + deep + 0.12f), 0.055f, 8, false);
        }

        static void GasRoofThings(Kit k, float sx, float y, float sz, float w, float deep)
        {
            var steel = Surf.Get("corrugated", "#A9AEB2", 4); var dark = Pt("#3D4147", 0.4f);
            k.Box(steel, V(sx - w * 0.4f, y + 0.5f, sz + deep * 0.62f), V(1.8f, 1.0f, 1.2f)); k.Cyl(dark, V(sx - w * 0.4f, y + 1.0f, sz + deep * 0.62f), 0.42f, 0.1f, 14); k.Box(steel, V(sx, y + 0.25f, sz + deep * 0.62f), V(w * 0.6f, 0.28f, 0.32f));
            for (int i = 0; i < 3; i++) k.Cyl(steel, V(sx + w * 0.4f + i * 0.5f, y, sz + deep * 0.75f), 0.07f, 0.5f + i % 2 * 0.25f, 8);
        }

        /// The price sign by the street, read from both ways along it.
        void GasSign(GasStop s, Kit k)
        {
            var l = s.Look; var p = s.Plan; float x = p.Sign.x, z = p.Sign.y, h = p.SignHigh; var band = Pt(l.Band, 0.55f); var second = Pt(l.Second, 0.5f); var dark = Pt("#16191E", 0.6f); var post = l.Roof == GasRoof.Gable ? Surf.Get("timber", l.Post) : Pt(l.Roof == GasRoof.Hip ? l.Post : "#7E868E", 0.5f);
            bool tall = h > 10; float big = tall ? 1.7f : 1, wide = 1.35f * big, low = h - 3.7f * big;
            Slab(k, Surf.Get(l.Foot, l.FootHex, l.Foot == "brick" ? 1.6f : 1), x - 0.4f, x + 0.4f, 0, 0.8f, z - 1.3f, z + 1.3f); Slab(k, Surf.Get("concrete", "#DDD7CA"), x - 0.47f, x + 0.47f, 0.8f, 0.9f, z - 1.37f, z + 1.37f, true);
            foreach (int e in new[] { -1, 1 }) k.Cyl(post, V(x, 0.9f, z + e * 0.95f), tall ? 0.24f : 0.13f, low - 0.9f, 12);
            // Prices in lights under the name.
            k.Box(dark, V(x, low + 1.15f * big, z), V(0.34f, 2.3f * big, wide * 2), 0, 0.5f, true, true); k.Box(second, V(x, low + 2.36f * big, z), V(0.42f, 0.1f, wide * 2 + 0.1f), 0, 0.5f, true, true); k.Box(second, V(x, low - 0.03f, z), V(0.42f, 0.1f, wide * 2 + 0.1f), 0, 0.5f, true, true);
            if (l.Round || !l.Old && l.Roof == GasRoof.Flat)
            { k.Box(band, V(x, low + 3.05f * big, z), V(0.4f, 1.3f * big, wide * 2 + 0.2f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) k.Box(Shapes.Glow(Shapes.Hex(l.Lit)), V(x, low + 3.7f * big + 0.03f, z), V(0.3f, 0.05f, wide * 2), 0, 0.5f, true, true); }
            else if (l.Roof == GasRoof.Gable) { k.Box(Surf.Get("boards", l.WallHex), V(x, low + 3.05f * big, z), V(0.36f, 1.3f * big, wide * 2 + 0.2f), 0, 0.5f, true, true); k.Gable(PineSnow, PineSnow, V(x, low + 3.72f * big, z), wide * 2 + 0.3f, 0.7f, 0.42f, 90, 0.15f); }
            else
            {
                // An oval board with a ring of neon.
                float cy = low + 3.1f * big, a = wide + 0.35f, b = 0.72f * big; const int n = 28;
                for (int i = 0; i < n; i++)
                {
                    Vector3 Q(int q, float f, float dx) { float t = q * Mathf.PI * 2 / n; return V(x + dx, cy + Mathf.Sin(t) * b * f, z + Mathf.Cos(t) * a * f); }
                    foreach (int e in new[] { -1, 1 })
                    {
                        var o = V(x + e * 0.2f, cy, z); if (e < 0) k.Tri(band, o, Q(i, 1, -0.2f), Q(i + 1, 1, -0.2f), Vector2.zero, Vector2.up, Vector2.one); else k.Tri(band, o, Q(i + 1, 1, 0.2f), Q(i, 1, 0.2f), Vector2.zero, Vector2.up, Vector2.one);
                        k.Tube(Shapes.Glow(Shapes.Hex(l.Lit)), Q(i, 0.92f, e * 0.23f), Q(i + 1, 0.92f, e * 0.23f), 0.025f, 6, false);
                    }
                    k.Face(second, Q(i, 1, -0.2f), Q(i, 1, 0.2f), Q(i + 1, 1, 0.2f), Q(i + 1, 1, -0.2f), Vector2.one * 0.5f);
                }
            }
        }

        /// Names and prices, big enough to read from down the street.
        void GasLetters(GasStop s)
        {
            var p = s.Plan; var l = s.Look; var g = s.G; float x = p.Sign.x, z = p.Sign.y, big = p.SignHigh > 10 ? 1.7f : 1, low = p.SignHigh - 3.7f * big, off = l.Roof == GasRoof.Gable ? 0.19f : 0.21f; bool truck = p == GasLayout.Truck;
            foreach (int e in new[] { -1, 1 })
            {
                Letters(g, V(x + e * off, low + 3.08f * big, z), truck ? "TRUCK STOP" : "Pump & Go", Shapes.Hex(l.Letter), 2.3f * big, 0.72f * big, -e * 90);
                string[] kinds = { "Regular", truck ? "Truck diesel" : "Premium", "Diesel" };
                for (int i = 0; i < 3; i++)
                {
                    float y = low + (1.92f - i * 0.72f) * big, d = 0.62f * big;
                    Letters(g, V(x + e * 0.18f, y, z - e * -d), kinds[i], Shapes.Hex("#F2F0EA"), 1.15f * big, 0.34f * big, -e * 90);
                    Letters(g, V(x + e * 0.18f, y, z + e * -d), (s.Price + new[] { 0, 0.6f, 0.35f }[i]).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture), Shapes.Hex(i == 2 ? "#59E08A" : "#FF5A46"), 1.15f * big, 0.54f * big, -e * 90);
                }
            }
            // On the canopy, both long sides, and over the shop's door.
            var c = p.Canopy; float hd = p.Size.y / 2, fy = l.Roof == GasRoof.Wing ? p.High + 1.37f : l.Roof == GasRoof.Gable ? p.High + 0.02f : l.Roof == GasRoof.Hip ? p.High + 0.22f : p.High + (truck ? 0.69f : 0.52f);
            float fz = l.Roof == GasRoof.Wing ? hd + 0.45f : l.Roof == GasRoof.Gable ? hd + 0.49f : l.Roof == GasRoof.Hip ? hd - 0.24f : hd + 0.07f, size = l.Roof == GasRoof.Wing ? 0.4f : l.Roof == GasRoof.Gable ? 0.24f : l.Roof == GasRoof.Hip ? 0.36f : truck ? 0.8f : 0.6f;
            Letters(g, V(c.x, fy, c.y - fz), truck ? s.Name.ToUpperInvariant() : "Pump & Go", Shapes.Hex(l.Letter), truck ? 14 : 6, size); Letters(g, V(c.x, fy, c.y + fz), truck ? "DIESEL  ·  GAS  ·  FOOD" : "Pump & Go", Shapes.Hex(l.Letter), truck ? 14 : 6, size, 180);
            Letters(g, V(p.Shop.x, 3.4f, p.Shop.y - 0.115f), truck ? "TRAVEL STORE" : "Pump & Go  Market", Shapes.Hex(l.Letter), p.Hall.x * 1.5f, 0.52f);
            if (l.Roof == GasRoof.Wing) foreach (int e in new[] { -1, 1 }) Letters(g, V(p.Shop.x + p.Hall.x - 1.3f + e * 0.215f, 5.9f, p.Shop.y + 1.9f), "GAS", Shapes.Hex(l.Second), 2.4f, 1.3f, -e * 90);
        }

        /// From farther off the shop's windows are painted on.
        void GasPainted(GasStop s)
        {
            var k = new Kit(); float w = s.Plan.Hall.x - 0.5f, sx = s.Plan.Shop.x, z = s.Plan.Shop.y + 0.17f, u = s.Seed % 9 * 9;
            k.Quad(ShopWall, V(sx - w, 0, z), V(sx - w, 3.2f, z), V(sx + w, 3.2f, z), V(sx + w, 0, z), new Vector2(u, 0) / 2, new Vector2(u, 3.2f) / 2, new Vector2(u + w * 2, 3.2f) / 2, new Vector2(u + w * 2, 0) / 2);
            s.Painted = k.Build(s.G, "Painted windows", false, true);
        }

        // ---------- What's only there up close ----------

        static IEnumerable<Vector2> GasParked(GasStop s)
        {
            if (!s.Plan.Stalls) yield break;
            float x = s.Plan.Shop.x + s.Plan.Hall.x + 0.7f, z = s.Plan.Shop.y + 3.6f;
            yield return new Vector2(x + 1.35f + (s.Seed % 2) * 2.7f, z); if (s.Seed % 3 != 1) yield return new Vector2(-x - 1.35f, z);
        }

        IEnumerator GasNear(GasStop s, Transform g)
        {
            var p = s.Plan; var l = s.Look; var c = p.Canopy; bool truck = p == GasLayout.Truck; float off = truck ? 2.4f : 1.15f;
            var k = new Kit { Chart = true }; var glass = new Kit();
            for (int i = 0; i < p.Islands; i++)
                foreach (int e in new[] { -1, 1 })
                {
                    float x = c.x + (i - (p.Islands - 1) / 2f) * p.Gap, z = c.y + e * off;
                    PumpParts(new Pen(k, x, z, 0, 0.2f), l, g, V(x, 0, z), s.Price, truck); yield return null;
                }
            for (int i = 0; i < p.Islands; i++)
            {
                // Between the pumps: a squeegee bucket with paper towels over it, and a bin.
                float x = c.x + (i - (p.Islands - 1) / 2f) * p.Gap, z = c.y; var q = new Pen(k, x, z, i * 180, 0.2f);
                q.Box(Pt(l.Band, 0.45f), 0, 0.55f, 0, 0.3f, 1.1f, 0.3f); q.Box(Pt("#2B2F35"), 0, 1.13f, 0, 0.34f, 0.07f, 0.34f, true); q.Box(Pt("#F6F4EC", 0.1f), -0.155f, 0.86f, 0, 0.01f, 0.12f, 0.2f); q.Box(Pt("#17191C"), 0.153f, 0.82f, 0, 0.01f, 0.18f, 0.22f);
                q.Box(Pt("#2D6CDF", 0.4f), -0.22f, 0.62f, 0, 0.14f, 0.2f, 0.24f); q.Tube(Pt("#C9CDD0", 0.5f), V(-0.22f, 0.66f, 0.04f), V(-0.3f, 1.12f, 0.1f), 0.01f, 6); q.Box(Pt("#17191C"), -0.31f, 1.14f, 0.1f, 0.03f, 0.03f, 0.2f);
                // "No smoking" on every post.
                yield return null;
                foreach (int e in new[] { -1, 1 }) { var a = V(x, 1.75f, c.y + e * (p.Island / 2 - 0.55f)); float r = l.Roof == GasRoof.Gable ? 0.22f : l.Roof == GasRoof.Hip ? 0.3f : l.Roof == GasRoof.Wing ? 0.16f : 0.29f; a.z += e * r; k.Box(Pt("#F6F4EC", 0.3f), a, V(0.24f, 0.32f, 0.012f)); k.Tube(Pt("#C8322E", 0.4f), a + V(0, 0.05f, e * 0.004f), a + V(0, 0.05f, e * 0.01f), 0.085f, 18); k.Tube(Pt("#F6F4EC", 0.3f), a + V(0, 0.05f, e * 0.008f), a + V(0, 0.05f, e * 0.012f), 0.06f, 18); k.Box(Pt("#C8322E", 0.4f), a + V(0, 0.05f, e * 0.013f), V(0.14f, 0.018f, 0.002f), Quaternion.Euler(0, 0, 45), Vector2.one); k.Box(Pt("#2B2F35"), a + V(0, -0.1f, e * 0.007f), V(0.17f, 0.03f, 0.004f)); }
            }
            // Every few things become shapes of their own: one big one for the whole lot held the game for 65 ms.
            for (var b = k.BuildSteps(g, "Pumps", true, true); b.MoveNext();) yield return null;
            k = new Kit { Chart = true };
            // Along the front of the shop: ice, bottled gas, firewood or water, a bin, posters on the glass, posts to keep cars out.
            float w = p.Hall.x, sx = p.Shop.x, sz = p.Shop.y; var front = new Pen(k, sx, sz);
            IceChest(new Pen(k, sx - w + 1.25f, sz - 0.5f), g); yield return null; GasCage(new Pen(k, sx + w - 1.1f, sz - 0.45f), g);
            yield return null;
            if (l.Roof == GasRoof.Gable) for (int i = 0; i < 22; i++) k.Tube(Surf.Get("timber", "#8A6A48"), front.P(-w + 2.45f + i % 6 * 0.19f, 0.15f + i / 6 * 0.17f, -0.6f), front.P(-w + 2.45f + i % 6 * 0.19f, 0.15f + i / 6 * 0.17f, -0.14f), 0.085f, 8);
            else for (int i = 0; i < 12; i++) { front.Box(Pt("#9CCBE8", 0.75f), -w + 2.5f + i % 4 * 0.27f, 0.17f + i / 4 * 0.24f, -0.32f, 0.25f, 0.22f, 0.36f); front.Box(Pt("#F4F6F6", 0.4f), -w + 2.5f + i % 4 * 0.27f, 0.17f + i / 4 * 0.24f, -0.505f, 0.2f, 0.09f, 0.006f); }
            for (float x = -w + 0.6f; x <= w - 0.4f; x += (2 * w - 1.2f) / Mathf.Round(w * 0.9f)) if (Mathf.Abs(x) > 1.2f) { k.Cyl(Pt("#E3B52E", 0.45f), V(sx + x, 0.045f, sz - 1.4f), 0.075f, 0.95f, 12); k.Dome(Pt("#E3B52E", 0.45f), V(sx + x, 0.995f, sz - 1.4f), 0.075f, 0.05f, 12, 2); foreach (var y in new[] { 0.45f, 0.75f }) k.Ring(Pt("#23262A", 0.4f), V(sx + x, y, sz - 1.4f), 0.077f, 0.09f, 12); }
            front.Cyl(Pt("#4A5058", 0.4f), GasDoor + 0.45f, 0.045f, -0.4f, 0.21f, 0.75f, 14); front.Cyl(Nickel, GasDoor + 0.45f, 0.795f, -0.4f, 0.22f, 0.06f, 14, 0.14f);
            yield return null;
            string[] paper = { "#F2C14E", "#D8553C", "#2F6F8F", "#4F8A5B" }; string[] say = { "HOT DOGS\n2 for $6", "COFFEE\n$3", "SLUSHIES", "ICE  $4" };
            for (int i = 0; i < 4; i++) { float x = i < 2 ? -GasDoor - 0.62f - i * 1.3f : GasDoor + 0.62f + (i - 2) * 1.3f; if (Mathf.Abs(x) > w - 0.8f) continue; front.Box(Pt(paper[(i + s.Seed) % 4], 0.15f), x, 2.6f, 0.05f, 0.95f, 0.42f, 0.01f); Letters(g, V(sx + x, 2.6f, sz + 0.04f), say[(i + s.Seed) % 4], Color.white, 0.9f, 0.38f); }
            foreach (int e in new[] { -1, 1 }) { float a = e < 0 ? -w + 0.5f : GasDoor, b = e < 0 ? -GasDoor : w - 0.5f; Slab(glass, Pane, sx + a, sx + b, 0.5f, 2.9f, sz + 0.09f, sz + 0.098f); }
            Slab(glass, Pane, sx - GasDoor, sx + GasDoor, 2.5f, 2.9f, sz + 0.09f, sz + 0.098f);
            k.Box(Surf.Get("weave", "#3A3D42"), V(sx, 0.056f, sz - 0.6f), V(1.8f, 0.014f, 0.9f));
            if (l.Roof == GasRoof.Hip || l.Roof == GasRoof.Wing) foreach (int e in new[] { -1, 1 }) { yield return null; var a = new Kit { Chart = true }; StripedAwning(a, e < 0 ? -w + 0.4f : GasDoor + 0.2f, e < 0 ? -GasDoor - 0.2f : w - 0.4f, 2.92f, 2.45f, 1.0f, Surf.Get("weave", l.Band), Surf.Get("weave", "#F6EEDD")); a.Build(g, "Awning", true, true).transform.localPosition = V(sx, 0, sz); }
            for (var b = k.BuildSteps(g, "Front", true, true); b.MoveNext();) yield return null;
            k = new Kit { Chart = true };
            // Air and water, on the far side of the shop (or by the sign on a small lot).
            var air = new Pen(k, p == GasLayout.Compact ? p.Pad.xMin + 0.6f : sx - w - 0.6f, p == GasLayout.Compact ? p.Pad.yMax - 1.2f : sz + 0.7f);
            if (truck) air = new Pen(k, sx - w - 0.7f, sz - 0.6f);
            air.Box(Pt("#D9DCDD", 0.5f), 0, 0.75f, 0, 0.55f, 1.5f, 0.4f); air.Box(Pt("#2D6CDF", 0.5f), 0, 1.62f, 0, 0.6f, 0.24f, 0.44f, true); air.Box(Pt("#17191C"), 0, 1.15f, -0.205f, 0.3f, 0.2f, 0.01f); air.Cyl(Nickel, 0.1f, 0.85f, -0.25f, 0.03f, 0.05f, 8); foreach (int i in new[] { 0, 1, 2 }) k.Tube(Pt("#C8322E", 0.4f), air.P(-0.13f, 0.45f + i * 0.05f, -0.22f), air.P(0.13f, 0.45f + i * 0.05f, -0.22f), 0.02f, 8);
            Letters(g, air.P(0, 1.62f, -0.225f), "AIR", Color.white, 0.5f, 0.2f);
            // Planting at the foot of the sign.
            for (int i = 0; i < 6; i++) { float z = p.Sign.y - 1.3f + i * 0.52f; foreach (int e in new[] { -1, 1 }) Shrub(new Pen(k, p.Sign.x + e * 0.62f, z), 0, 0, 0.2f, l.Leaf.Substring(1), l.Snow ? null : l.Flower, i + s.Seed, 0.2f); yield return null; }
            int n = 0; foreach (var at in GasParked(s)) 
            {
                var car = new Kit { Chart = true }; BayCar(car, V(at.x, 0.03f, at.y), n % 2 * 180, s.Seed * 3 + n + 1); n++; yield return null;
                for (var c1 = car.BuildSteps(g, "Parked", true, true); c1.MoveNext();) yield return null;
            }
            // Car chargers at the edge of the lot.
            if (l.Charge && p != GasLayout.Truck)
                for (int i = 0; i < 2; i++)
                {
                    var q = new Pen(k, p.Stalls ? sx - w - 4.7f - i * 2.7f : p.Pad.xMin + 0.7f, p.Stalls ? sz + 6.9f : p.Pad.yMin + 2.2f + i * 2.4f, p.Stalls ? 0 : 270);
                    q.Box(Pt("#EDF0F2", 0.7f), 0, 1.0f, 0, 0.5f, 1.9f, 0.3f); q.Box(Pt("#14181E", 0.7f), 0, 1.35f, -0.155f, 0.38f, 0.8f, 0.01f); q.Box(Shapes.Glow(Shapes.Hex("#5BE0A0")), 0, 1.5f, -0.163f, 0.26f, 0.3f, 0.005f); q.Box(Shapes.Glow(Shapes.Hex(l.Lit)), 0, 1.97f, 0, 0.5f, 0.04f, 0.3f);
                    q.Box(Pt("#17191C"), 0.29f, 1.1f, 0, 0.08f, 0.2f, 0.12f); Hose(k, Pt("#17191C", 0.3f), q.P(0.29f, 1.02f, 0), q.P(0.2f, 0.75f, -0.18f), 0.4f, 0.02f, 12);
                }
            yield return null;
            // The sliding doors.
            s.Doors = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                int e = i * 2 - 1; var leaf = s.Doors[i] = new GameObject("Door").transform; leaf.SetParent(g, false); leaf.localPosition = V(sx + e * GasDoor / 2, 0, sz + 0.24f); var d = new Kit { Chart = true }; var dg = new Kit(); float h = GasDoor / 2; var frame = Pt(l.Frame, 0.55f);
                Slab(d, frame, -h, -h + 0.07f, 0.05f, 2.28f, 0, 0.05f); Slab(d, frame, h - 0.07f, h, 0.05f, 2.28f, 0, 0.05f); Slab(d, frame, -h, h, 0.05f, 0.24f, 0, 0.05f, true); Slab(d, frame, -h, h, 2.18f, 2.28f, 0, 0.05f, true); Slab(d, Pt(l.Band, 0.5f), -h + 0.07f, h - 0.07f, 1.05f, 1.13f, 0.02f, 0.03f, true);
                Slab(dg, Pane, -h + 0.07f, h - 0.07f, 0.24f, 2.18f, 0.02f, 0.028f); d.Build(leaf, "Leaf", true, true); dg.Build(leaf, "Pane", false, true); yield return null;
            }
            foreach (var b in new[] { k.BuildSteps(g, "Parts", true, true), glass.BuildSteps(g, "Glass", false, true) }) while (b.MoveNext()) yield return null;
        }

        static void IceChest(Pen p, Transform g)
        {
            var white = Pt("#EEF1F2", 0.6f); p.Box(white, 0, 0.98f, 0, 1.9f, 1.86f, 0.78f, true); p.Box(Pt("#2B3036"), 0, 0.06f, 0, 1.8f, 0.12f, 0.7f);
            foreach (int e in new[] { -1, 1 }) { p.Box(Pt("#DDE3E6", 0.65f), e * 0.47f, 0.85f, -0.4f, 0.88f, 1.42f, 0.03f); p.Box(Nickel, e * 0.1f, 0.95f, -0.43f, 0.03f, 0.4f, 0.03f); p.Box(Pt("#9CCBE8", 0.5f), e * 0.47f, 0.95f, -0.417f, 0.62f, 0.8f, 0.004f); for (int i = 0; i < 7; i++) p.K.Box(Pt("#F4FAFD", 0.7f), p.P(e * 0.47f - 0.2f + i % 3 * 0.2f, 0.72f + i / 3 * 0.2f, -0.421f), V(0.12f, 0.12f, 0.004f), p.Turn * Quaternion.Euler(0, 0, i * 27), Vector2.one); }
            p.Box(Pt("#1F5FA8", 0.5f), 0, 1.74f, -0.395f, 1.86f, 0.3f, 0.02f); Letters(g, p.P(0, 1.74f, -0.41f), "ICE", Color.white, 1.4f, 0.28f);
        }

        static void GasCage(Pen p, Transform g)
        {
            var wire = Pt("#8D949A", 0.6f); foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) p.Box(wire, e * 0.7f, 0.85f, f * 0.3f, 0.05f, 1.6f, 0.05f);
            foreach (var y in new[] { 0.1f, 0.85f, 1.62f }) p.Box(wire, 0, y, 0, 1.45f, 0.05f, 0.66f, true); for (int i = 0; i < 9; i++) p.Box(wire, -0.6f + i * 0.15f, 0.85f, -0.31f, 0.012f, 1.5f, 0.012f);
            for (int i = 0; i < 6; i++) { float x = -0.45f + i % 3 * 0.45f, y = 0.13f + i / 3 * 0.75f; p.Cyl(Pt("#F0F1EF", 0.55f), x, y, 0, 0.17f, 0.36f, 14); p.Ball(Pt("#F0F1EF", 0.55f), x, y + 0.36f, 0, 0.17f, 14); p.Cyl(Pt("#C8A84A", 0.6f), x, y + 0.5f, 0, 0.03f, 0.08f, 8); }
            p.Box(Pt("#C8322E", 0.4f), 0, 1.42f, -0.325f, 1.2f, 0.24f, 0.01f); Letters(g, p.P(0, 1.42f, -0.335f), "PROPANE", Color.white, 1.1f, 0.2f);
        }

        // ---------- Coming and going ----------

        const float GasNearAt = 105, GasGone = 230, GasRoomAt = 42;
        GasStop gasMaking; IEnumerator gasSteps; Transform gasHolder; bool gasRoomNow;

        /// Puts out what's near and takes in what's far, a little each frame.
        Vector3 gasCam; bool gasJumped = true; int gasStep;
        (float took, string what) gasLongest;
        /// The longest single step so far, for the tours, and start counting again.
        public string GasLongest() { var a = gasLongest; gasLongest = default; return (a.took * 1000).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " ms, " + a.what; }

        public void GasLod(Vector3 cam)
        {
            // A jump lasts until what it landed beside is up.
            if (Flat2(cam - gasCam).magnitude > 40) gasJumped = true; else if (gasSteps == null && gasMaking == null) gasJumped = false;
            gasCam = cam;
            if (gasSteps != null)
            {
                // Up close it hurries, but only landing here out of nowhere (a tour, a ride) does it all at once: then nothing was moving anyway.
                float until = Time.realtimeSinceStartup + (Flat2(gasMaking.G.position - cam).magnitude < 24 ? 0.008f : 0.003f); bool more = true, now = gasJumped && Flat2(gasMaking.G.position - cam).magnitude < 24;
                while (more && (now || Time.realtimeSinceStartup < until))
                {
                    float t = Time.realtimeSinceStartup; more = gasSteps.MoveNext(); t = Time.realtimeSinceStartup - t; gasStep++;
                    if (t > gasLongest.took) gasLongest = (t, (gasRoomNow ? "room" : "lot") + " step " + gasStep + " at " + gasMaking.Name);
                }
                if (!more) { Reach.Sort(gasHolder); if (gasRoomNow) gasMaking.RoomUp = true; else gasMaking.NearUp = true; gasSteps = null; gasMaking.Painted.SetActive(!gasMaking.RoomUp); }
            }
            GasStop next = null; float best = GasNearAt; bool room = false;
            foreach (var s in gasStops)
            {
                float d = Flat2(s.G.position - cam).magnitude + Mathf.Max(0, cam.y - s.G.position.y - 45), in2 = Flat2(s.Inside.At - cam).magnitude + Mathf.Max(0, cam.y - s.G.position.y - 45);
                if (s.Near == null && d < best) { best = d; next = s; room = false; }
                else if (s.NearUp && s.Room == null && in2 < GasRoomAt && in2 < best) { best = in2; next = s; room = true; }
                if (d > GasGone && s.Near != null && gasMaking != s) { TakeIn(s.Near); TakeIn(s.Room); s.Near = s.Room = null; s.NearUp = s.RoomUp = false; s.Doors = null; s.Inside.Lamps.Clear(); s.Painted.SetActive(true); continue; }
                if (s.RoomUp)
                {
                    bool on = in2 < GasRoomAt + 8; if (s.Room.activeSelf != on) { s.Room.SetActive(on); s.Painted.SetActive(!on); }
                    foreach (var l in s.Inside.Lamps) if (l.enabled != in2 < 30) l.enabled = in2 < 30;
                }
                if (s.Doors != null && s.NearUp && d < 40)
                {
                    // The doors slide apart as you walk up.
                    var you = Avatar.Player; var door = s.G.TransformPoint(V(s.Plan.Shop.x, 0, s.Plan.Shop.y));
                    bool want = you != null && you.gameObject.activeInHierarchy && Flat2(you.position - door).magnitude < 3.4f; float was = s.Open;
                    s.Open = Mathf.MoveTowards(s.Open, want ? 1 : 0, Time.unscaledDeltaTime * 2.6f);
                    if (was != s.Open) for (int i = 0; i < 2; i++) s.Doors[i].localPosition = V(s.Plan.Shop.x + (i * 2 - 1) * (GasDoor / 2 + GasDoor * 0.94f * Mathf.SmoothStep(0, 1, s.Open)), 0, s.Plan.Shop.y + 0.24f);
                }
            }
            if (gasSteps != null || next == null) { if (gasSteps == null) gasMaking = null; return; }
            gasMaking = next; gasRoomNow = room; gasStep = 0; gasHolder = new GameObject(room ? "Inside" : "Near").transform; gasHolder.SetParent(next.G, false);
            if (room) { next.Room = gasHolder.gameObject; next.Inside.Go = next.Room; gasSteps = GasRoom(next, gasHolder); } else { next.Near = gasHolder.gameObject; gasSteps = GasNear(next, gasHolder); }
        }

        static Vector3 Flat2(Vector3 v) => new Vector3(v.x, 0, v.z);

        static void TakeIn(GameObject go)
        {
            if (go == null) return;
            foreach (var m in go.GetComponentsInChildren<MeshFilter>(true)) if (m.sharedMesh != null && m.sharedMesh.name == Kit.KitMesh) Object.Destroy(m.sharedMesh);
            Object.Destroy(go);
        }

        /// For the tours: finish whatever is being put together here and now.
        public int GasNamed(string name) => gasStops.FindIndex(s => s.Name == name);
        public string GasState(int i) { var s = gasStops[i]; return s.Name + ": parts " + s.NearUp + ", room " + s.RoomUp; }
        public (Transform g, Vector3 door, Vector3 canopy, float deep) GasSpot(int i) { var s = gasStops[i]; return (s.G, V(s.Plan.Shop.x, 0, s.Plan.Shop.y), V(s.Plan.Canopy.x, 0, s.Plan.Canopy.y), s.Plan.Hall.y); }

        /// The pump nearest a car standing at a station, its price, and which way the station faces.
        public bool PumpBy(Vector3 car, out Vector3 pump, out Quaternion turn, out float price)
        {
            pump = default; turn = Quaternion.identity; price = 3.29f; float best = 30;
            foreach (var s in gasStops)
            {
                if (!s.Zone.Contains(new Vector2(car.x, car.z))) continue;
                turn = s.G.rotation; price = s.Price;
                foreach (var p in s.Pumps) { float d = Flat2(p - car).magnitude; if (d < best) { best = d; pump = p; } }
            }
            return best < 30;
        }
    }
}

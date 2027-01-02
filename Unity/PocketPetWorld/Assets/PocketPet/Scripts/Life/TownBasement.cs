using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The looks of the garages under your homes (their shape is Basement.cs): the stone cut and its
    /// ramp, the lit hall, the painted bays, your own two by the elevator, and the lobby.
    public partial class Town
    {
        /// Known before any ground is laid, so every sheet of it can leave the ramps open.
        void PlanBasements()
        {
            Basement.Plan();
            // Nothing gets planted or parked on the way in.
            foreach (var b in Basement.All) ParkingGarage.Keep.Add(b.OnMap(Rect.MinMaxRect(b.RampX - b.Wall - 1, b.Street - 1, b.RampX + b.Wall + 1, b.Roof + 1)));
        }

        /// The garages under the houses (the tower builds its own with its plaza).
        void HomeBasements() { foreach (var b in Basement.All) if (b.Id != Basement.FirstId && !b.Far && !b.Built) BuildBasement(b, root); }

        /// The driveways of the garages at home, once every road is known.
        void HomeDriveways() { foreach (var b in Basement.All) if (!b.Far && !b.Built) Driveway(b, root); }

        /// From the top of the ramp to where the road ends, rolling over the curb there.
        void Driveway(Basement b, Transform parent)
        {
            float X = b.RampX, W = b.Wall, curb = float.NaN, up = b.Far ? 0.1f : 0.045f;      // (the sidewalks abroad are higher)
            for (float z = b.RampA - 1.2f; z > b.Street - 8 && float.IsNaN(curb); z -= 0.05f) if (OnRoad(b.World(X, 0, z))) curb = z;
            var g = new GameObject(b.Name + " driveway").transform; g.SetParent(parent, false); g.SetPositionAndRotation(b.Origin, b.Turn); var k = new Kit { OverRamps = true };
            // Down a cobbled street (and on Montecielo's square) it is cobbled too.
            var paving = b.Style == "roma" ? EuroTex.Cobble("#857D73") : b.Style == "stan" ? EuroTex.Cobble("#7A746E")
                : b.Name.StartsWith("Torre") || b.Name.StartsWith("Casa Oltre") ? EuroTex.Cobble("#8F7E66")
                : b.Style == "toscana" ? Surf.Get("gravel", "#C2AE8A") : b.Style == "stuga" ? Surf.Get("gravel", "#A39C90") : Asphalt0;      // out in the country, a gravel drive
            // Where there's no road it just runs out into the yard.
            float top = b.Far ? 0.125f : 0.112f, past = b.Far ? 0.36f : 0.1f;
            var steps = float.IsNaN(curb) ? new[] { (b.Street - 1, b.Street, 0.02f, up), (b.Street, b.RampA - 0.6f, up, up), (b.RampA - 0.6f, b.RampA, up, 0.045f) }
                : new[] { (curb - 0.6f, curb - 0.08f, 0.026f, top), (curb - 0.08f, curb + past, top, top), (curb + past, curb + 0.7f, top, up), (curb + 0.7f, b.RampA - 0.4f, up, up), (b.RampA - 0.4f, b.RampA, up, 0.045f) };
            foreach (var (z0, z1, y0, y1) in steps)
            {
                k.Face(paving, V(X - W, y0, z0), V(X - W, y1, z1), V(X + W, y1, z1), V(X + W, y0, z0), Vector2.one * 0.3f);
                // Its edges, seen from the sidewalk.
                foreach (int e in new[] { -1, 1 })
                {
                    float x = X + e * W; Vector3 p0 = V(x, 0, z0), p1 = V(x, y0, z0), p2 = V(x, y1, z1), p3 = V(x, 0, z1); Vector2 T(Vector3 p) => new Vector2(p.z, p.y) / 2;
                    if (e > 0) k.Quad(paving, p0, p1, p2, p3, T(p0), T(p1), T(p2), T(p3)); else k.Quad(paving, p3, p2, p1, p0, T(p3), T(p2), T(p1), T(p0));
                }
            }
            k.Build(g, "Driveway", false, true);
        }

        /// The ones in a country abroad: they come and go with it.
        public void LandBasements(Abroad.Land land)
        {
            // The trees and benches left out on the way down leave nothing to bump into either.
            // (Emptied, not taken out: the country looks them up by number.)
            for (int i = 0; i < land.Solids.Count; i++) { var s = land.Solids[i]; if (s.width < 2.2f && s.height < 2.2f && Basement.Driveway(s.center.x, s.center.y)) land.Solids[i] = Rect.zero; }
            foreach (var b in Basement.All) if (b.Far && !b.West && land.Area.Contains(new Vector2(b.Origin.x, b.Origin.z))) { BuildBasement(b, land.Root); Driveway(b, land.Root); land.Parking.Add(b.OnMap(Rect.MinMaxRect(b.RampX - b.Wall - 1, b.Street, b.RampX + b.Wall + 1, b.Roof + 1))); }
        }

        static List<Rect> AroundRamps(Rect sheet) { var left = new List<Rect> { sheet }; foreach (var b in Basement.All) if (!b.Built) left = Basement.Without(left, b.Cut); foreach (var p in HomeLotPlots) left = Basement.Without(left, p.Area); return left; }

        void BuildBasement(Basement b, Transform parent) { var all = BasementSteps(b, parent, false); while (all.MoveNext()) { } }

        /// piece: made round zero as a piece of the West, which is moved to its place when it's whole.
        IEnumerator BasementSteps(Basement b, Transform parent, bool piece)
        {
            string accentHex = b.Accent; float street = b.Street; var st = GarageStyle.Of(b);
            var g = new GameObject(b.Name).transform; g.SetParent(parent, false); if (!piece) g.SetPositionAndRotation(b.Origin, b.Turn); float yaw = piece ? 0 : b.Yaw;
            float W = b.Wall, Dp = b.Deep, C = b.Ceiling;
            var accent = Shapes.Mat(Shapes.Hex(accentHex), 0.45f); var gold = Shapes.Mat(Shapes.Hex(st.Metal), 0.85f); var stone = Surf.Get(st.Wall, b.Stone); var trim = Surf.Get(st.Trim, st.TrimHex); var conc = Surf.Get(st.Inside, st.InsideHex); var under = Surf.Get("concrete", "#B9B6AE");
            var floor = Surf.Get("concrete", "#83868C"); var ramp = Surf.Get("concrete", "#74777D"); var dark = Shapes.Mat(Shapes.Hex("#23262C"), 0.5f); var steel = Shapes.Mat(Shapes.Hex("#9AA1AB"), 0.7f); var white = Shapes.Mat(Shapes.Hex("#F4F4F0"), 0.3f); var yellow = Shapes.Mat(Shapes.Hex("#F6C531"), 0.35f);
            var lamp = Shapes.Glow(Shapes.Hex("#FFF4DE")); var warm = Shapes.Glow(Shapes.Hex(st.Glow)); var green = Shapes.Glow(Shapes.Hex("#3DDC97")); var red = Shapes.Glow(Shapes.Hex("#FF4A3D")); var oak = Surf.Get("timber", st.Slats); var marble = Surf.Get(st.Lobby, st.LobbyHex); var pipe = Shapes.Mat(Shapes.Hex("#B53A2E"), 0.45f);
            var k = new Kit { OverRamps = true, Chart = true }; var paint = new Kit { OverRamps = true, Chart = true }; var soft = new Kit { OverRamps = true }; var pool = new Material(Resources.Load<Material>("PocketPet/Particle")); { var c = Shapes.Hex("#FFE6C0"); c.a = 0.2f; Shapes.SetColor(pool, c); }
            float X = b.RampX; Vector2 uv = Vector2.one * 0.3f;
            void Flat(Kit into, Material m, float x0, float z0, float x1, float z1, float y0, float y1 = float.NaN, bool down = false)
            {
                if (float.IsNaN(y1)) y1 = y0; Vector3 p0 = V(x0, y0, z0), p1 = V(x0, y1, z1), p2 = V(x1, y1, z1), p3 = V(x1, y0, z0);
                if (down) into.Face(m, p3, p2, p1, p0, uv); else into.Face(m, p0, p1, p2, p3, uv);
            }
            // An upright face along z at x, looking right (1) or left (-1), with a slope at top and bottom.
            void Side(Material m, float x, float za, float zb, float loA, float hiA, float loB, float hiB, int face)
            {
                Vector3 p0 = V(x, loA, za), p1 = V(x, hiA, za), p2 = V(x, hiB, zb), p3 = V(x, loB, zb); Vector2 T(float z, float y) => new Vector2(z, y) / 2;
                if (face > 0) k.Quad(m, p0, p1, p2, p3, T(za, loA), T(za, hiA), T(zb, hiB), T(zb, loB)); else k.Quad(m, p3, p2, p1, p0, T(zb, loB), T(zb, hiB), T(za, hiA), T(za, loA));
            }

            // ----- The driveway, the ramp and its walls -----
            // (Its driveway comes later, once the roads are known: Driveway below.)
            var cuts = new List<float>(); foreach (var (a, z) in new[] { (b.RampA, b.Roof), (b.Roof, b.RampB) }) { int n = Mathf.CeilToInt((z - a) / 1.5f); for (int i = 0; i < n; i++) cuts.Add(Mathf.Lerp(a, z, i / (float)n)); } cuts.Add(b.RampB);
            for (int i = 0; i + 1 < cuts.Count; i++)
            {
                if (Pace.Long) yield return null; float a = cuts[i], z = cuts[i + 1], ha = b.Floor(a), hz = b.Floor(z); bool roof = (a + z) / 2 > b.Roof;
                Flat(k, ramp, X - W, a, X + W, z, ha + 0.03f, hz + 0.03f);
                // Grip bars, the middle line and a curb along both sides.
                for (int n = 0; n < 3; n++) { float q = Mathf.Lerp(a, z, (n + 0.5f) / 3), h = b.Floor(q); if (h < -0.2f && h > -Dp + 0.1f) Flat(paint, dark, X - b.Half + 0.35f, q - 0.045f, X + b.Half - 0.35f, q + 0.045f, h + 0.05f); }
                if (i % 2 == 0 && b.Half > 3) Flat(paint, yellow, X - 0.06f, a, X + 0.06f, z, ha + 0.055f, hz + 0.055f);
                foreach (int s in new[] { -1, 1 })
                {
                    float e = X + s * b.Half; Flat(k, trim, Mathf.Min(e, X + s * W), a, Mathf.Max(e, X + s * W), z, ha + 0.18f, hz + 0.18f); Side(trim, e, a, z, ha, ha + 0.18f, hz, hz + 0.18f, -s);
                    Side(roof ? conc : stone, X + s * W, a, z, ha, roof ? C : 0, hz, roof ? C : 0, -s);
                    // A warm light let into the wall every few meters, washing down it.
                    if (i % 3 == 1 && ha < -1.1f) { k.Box(dark, V(X + s * (W - 0.02f), ha + 1.05f, a), V(0.06f, 0.2f, 0.5f), 0, 0.5f, true, true); k.Box(warm, V(X + s * (W - 0.05f), ha + 1.05f, a), V(0.03f, 0.1f, 0.4f), 0, 0.5f, true, true); }
                    if (roof) continue;
                    // The coping round the cut, and the rail on it.
                    float o = X + s * (W + 0.4f); Side(trim, X + s * W, a, z, 0, 0.85f, 0, 0.85f, -s); Side(trim, o, a, z, -0.05f, 0.85f, -0.05f, 0.85f, s); Flat(k, trim, Mathf.Min(X + s * W, o), a, Mathf.Max(X + s * W, o), z, 0.85f);
                    float mid = X + s * (W + 0.2f); GarageRail(k, st, mid, a, z, i % 2 == 0);
                }
            }
            GarageGate(b, st, g, k, yaw); if (Pace.Long) yield return null; GaragePlants(b, st, k); if (Pace.Long) yield return null;
            // The end of the cut: the wall over the doorway, its name and a height bar on chains.
            float top = 0.85f; k.Box(stone, V(X, (C + top) / 2, b.Roof + 0.2f), V(W * 2 + 0.8f, top - C, 0.4f), 0, 0.5f, true, true); k.Box(trim, V(X, top + 0.05f, b.Roof + 0.2f), V(W * 2 + 1.0f, 0.12f, 0.55f), 0, 0.5f, true, true);
            k.Box(gold, V(X, C + 0.05f, b.Roof - 0.02f), V(W * 2, 0.1f, 0.06f), 0, 0.5f, true, true);
            Sign(g.TransformPoint(V(X, -0.2f, b.Roof - 0.06f)), 180 + yaw, b.Sign, accentHex, Mathf.Min(5.6f, W * 2 - 0.5f), 0.62f, g);
            float bar = W - 0.8f, step = bar * 0.26f; k.Tube(yellow, V(X - bar, C - 0.35f, b.Roof - 0.5f), V(X + bar, C - 0.35f, b.Roof - 0.5f), 0.06f, 10); for (int i = 0; i < 7; i += 2) k.Tube(dark, V(X - bar * 0.9f + i * step, C - 0.35f, b.Roof - 0.5f), V(X - bar * 0.79f + i * step, C - 0.35f, b.Roof - 0.5f), 0.064f, 10, false);
            foreach (int s in new[] { -1, 1 }) k.Tube(steel, V(X + s * (bar - 0.4f), C - 0.3f, b.Roof - 0.5f), V(X + s * (bar - 0.4f), C + 0.4f, b.Roof), 0.012f, 5);

            // The street: a P on a post, and nothing standing in the driveway.
            Sign(g.TransformPoint(V(X - W - 1.3f, 2.0f, 0.4f)), 180 + yaw, "P", "#2F6BFF", 0.8f, 0.8f, g); Shapes.Box(g, V(X - W - 1.3f, 0.8f, 0.48f), V(0.1f, 1.6f, 0.1f), dark, "P post");
            if (!b.Far && !b.Built) Map.Add((b.OnMap(Rect.MinMaxRect(X - W, street, X + W, b.Roof)), MapRoad, 4));
            // What's thin or lies down in the cut is left out from far off, like anything else its size: made of one shape
            // from top to bottom it would count as big and show from a kilometer away.
            var up = k.BuildSteps(g, "Garage ramp", true, true); while (up.MoveNext()) yield return null;
            foreach (var r in k.Built.GetComponentsInChildren<MeshRenderer>()) if (r.sharedMaterial == conc || r.sharedMaterial == dark || r.sharedMaterial == gold || r.sharedMaterial == yellow || r.sharedMaterial == steel) r.gameObject.layer = Reach.Detail;
            up = paint.BuildSteps(g, "Ramp paint", false, true); while (up.MoveNext()) yield return null;
            foreach (var r in paint.Built.GetComponentsInChildren<MeshRenderer>()) r.gameObject.layer = Reach.Detail;
            yield return null; var view = g.gameObject.AddComponent<BasementView>(); view.Set(b, accentHex); yield return null;

            // Halls with the same look are one shape, made once. Each is only there while you're near its ramp.
            string like = b.Style + b.Accent + b.Plate + b.LiftSign + b.RampB + b.Far + b.Bays.Length; Transform hall;
            if (!piece && !b.Built && halls.TryGetValue(like, out var twin) && twin != null)
            {
                hall = Object.Instantiate(twin.gameObject, g, false).transform; hall.name = "Hall"; hall.localPosition = Vector3.zero; hall.localRotation = Quaternion.identity; view.Under(hall); yield break;
            }
            hall = new GameObject("Hall").transform; hall.SetParent(g, false); if (!piece && !b.Built) halls[like] = hall; g = hall; k = new Kit { OverRamps = true }; paint = new Kit { OverRamps = true };

            // ----- The hall: floor, ceiling, and a wall along every edge that isn't open -----
            var rooms = new List<Rect>(b.Rooms); var mouth = Rect.MinMaxRect(X - W, b.Roof, X + W, b.RampB + 0.3f); var open = new List<Rect>(rooms) { mouth, b.Cab };
            foreach (var r in rooms) { Flat(k, floor, r.xMin, r.yMin, r.xMax, r.yMax, -Dp + (r == rooms[0] ? 0 : 0.004f)); Flat(k, under, r.xMin, r.yMin, r.xMax, r.yMax, C, C, true); }
            Flat(k, under, mouth.xMin, mouth.yMin, mouth.xMax, mouth.yMax, C, C, true);
            // A slab over it all, so no sun gets in.
            foreach (var r in open) Flat(k, conc, r.xMin - 0.5f, r.yMin - 0.1f, r.xMax + 0.5f, r.yMax + 0.5f, -0.45f);
            void Wall(float x0, float z0, float x1, float z1, Vector2 into)
            {
                float len = Mathf.Abs(x1 - x0) + Mathf.Abs(z1 - z0); if (len < 0.05f) return; bool alongX = Mathf.Abs(x1 - x0) > Mathf.Abs(z1 - z0); var c = V((x0 + x1) / 2, 0, (z0 + z1) / 2);
                void Band(Material m, float y0, float y1, float proud, float thick) { var at = c + V(into.x, 0, into.y) * (proud - thick / 2); at.y = -Dp + (y0 + y1) / 2; k.Box(m, at, alongX ? V(len, y1 - y0, thick) : V(thick, y1 - y0, len), 0, 0.5f, true, true); }
                Band(conc, 0, b.Clear, 0, 0.2f); Band(dark, 0, 0.16f, 0.03f, 0.05f); Band(accent, 0.95f, 1.35f, 0.012f, 0.03f); Band(gold, 1.35f, 1.39f, 0.018f, 0.03f);
            }
            foreach (var r in rooms)
                for (int s = 0; s < 4; s++)
                {
                    // Walk along the edge and keep the runs with nothing on the other side.
                    bool alongX = s < 2; float a = alongX ? r.xMin : r.yMin, z = alongX ? r.xMax : r.yMax, at = s == 0 ? r.yMin : s == 1 ? r.yMax : s == 2 ? r.xMin : r.xMax; var into = s == 0 ? Vector2.up : s == 1 ? Vector2.down : s == 2 ? Vector2.right : Vector2.left;
                    var stops = new List<float> { a, z }; foreach (var o in open) { stops.Add(alongX ? o.xMin : o.yMin); stops.Add(alongX ? o.xMax : o.yMax); } stops.Sort();
                    for (int i = 0; i + 1 < stops.Count; i++)
                    {
                        float p = Mathf.Max(a, stops[i]), q = Mathf.Min(z, stops[i + 1]); if (q - p < 0.02f) continue;
                        var beyond = (alongX ? new Vector2((p + q) / 2, at) : new Vector2(at, (p + q) / 2)) - into * 0.25f; bool gap = false; foreach (var o in open) gap |= o != r && o.Contains(beyond); if (gap) continue;
                        if (alongX) Wall(p, at, q, at, into); else Wall(at, p, at, q, into);
                    }
                }

            if (Pace.Long) yield return null;
            // ----- Beams, lights, pipes -----
            foreach (var r in rooms)
            {
                for (float x = r.xMin + 4.35f; x < r.xMax - 1; x += 5.8f) k.Box(under, V(x, C - 0.13f, r.center.y), V(0.4f, 0.26f, r.height), 0, 0.3f, false, true);
                int rows = Mathf.Max(1, Mathf.RoundToInt(r.height / 6)), n = Mathf.Max(1, Mathf.RoundToInt(r.width / 5.8f));
                for (int i = 0; i < n; i++) for (int j = 0; j < rows; j++)
                    {
                        float x = r.xMin + r.width * (i + 0.5f) / n, z = r.yMin + r.height * (j + 0.5f) / rows;
                        k.Box(dark, V(x, C - 0.08f, z), V(3.0f, 0.08f, 0.24f), 0, 0.5f, true, true); k.Box(lamp, V(x, C - 0.13f, z), V(2.9f, 0.03f, 0.16f), 0, 0.5f, false, true);
                        Vector3 p0 = V(x - 3.6f, -Dp + 0.03f, z - 3), p1 = V(x - 3.6f, -Dp + 0.03f, z + 3), p2 = V(x + 3.6f, -Dp + 0.03f, z + 3), p3 = V(x + 3.6f, -Dp + 0.03f, z - 3); soft.Quad(pool, p0, p1, p2, p3, Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
                    }
            }
            var main = rooms[0]; foreach (float z in new[] { main.yMin + 6.5f, main.yMax - 1.2f }) { k.Tube(pipe, V(main.xMin, C - 0.34f, z), V(main.xMax, C - 0.34f, z), 0.07f, 10); for (float x = main.xMin + 2; x < main.xMax; x += 4) { k.Cyl(steel, V(x, C - 0.5f, z), 0.03f, 0.1f, 8); k.Cyl(steel, V(x, C - 0.52f, z), 0.07f, 0.02f, 10); } }
            { float z = main.yMax - 0.55f; k.Box(steel, V(main.center.x, C - 0.45f, z), V(main.width - 1, 0.5f, 0.7f), 0, 0.4f, true, true); for (float x = main.xMin + 3; x < main.xMax - 2; x += 5.8f) { k.Box(dark, V(x, C - 0.45f, z - 0.36f), V(0.7f, 0.26f, 0.02f), 0, 0.5f, true, true); for (int i = 0; i < 4; i++) k.Box(steel, V(x, C - 0.54f + i * 0.06f, z - 0.375f), V(0.64f, 0.012f, 0.02f), 0, 0.5f, true, true); } }

            if (Pace.Long) yield return null;
            // ----- Posts, wrapped in the building's color -----
            foreach (var p in b.Posts)
            {
                k.Box(conc, V(p.center.x, -Dp + b.Clear / 2, p.center.y), V(p.width, b.Clear, p.height)); k.Box(accent, V(p.center.x, -Dp + 0.75f, p.center.y), V(p.width + 0.03f, 1.2f, p.height + 0.03f), 0, 0.5f, true, true); k.Box(gold, V(p.center.x, -Dp + 1.37f, p.center.y), V(p.width + 0.05f, 0.05f, p.height + 0.05f), 0, 0.5f, true, true);
                foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) k.Box(yellow, V(p.center.x + e * p.width / 2, -Dp + 0.5f, p.center.y + f * p.height / 2), V(0.07f, 0.9f, 0.07f), 45);
            }

            // ----- Bays -----
            for (int i = 0; i < b.Bays.Length; i++)
            {
                if (Pace.Long) yield return null; var bay = b.Bays[i]; float c = Mathf.Cos(bay.Yaw * Mathf.Deg2Rad); float y = -Dp + (bay.Mine ? 0.02f : 0.018f); var line = bay.Mine ? gold : white; float cx = bay.At.x, cz = bay.At.y; int front = c > 0 ? 1 : -1;
                if (bay.Mine) Flat(paint, accent, cx - 1.4f, cz - 2.6f, cx + 1.4f, cz + 2.6f, -Dp + 0.012f);
                foreach (int e in new[] { -1, 1 }) Flat(paint, line, cx + e * 1.45f - 0.05f, cz - 2.6f, cx + e * 1.45f + 0.05f, cz + 2.6f, y); Flat(paint, line, cx - 1.45f, cz + front * 2.6f - 0.05f, cx + 1.45f, cz + front * 2.6f + 0.05f, y);
                Digits(paint, line, (x, h, z) => V(x, h, z), i + 1, cx, y + 0.002f, cz - front * 2.2f, front > 0);
                k.Box(bay.Mine ? gold : under, V(cx, -Dp + 0.06f, cz + front * 2.3f), V(1.7f, 0.12f, 0.16f));
                if (!bay.Mine) continue;
                // Yours: a plate on the wall it noses up to, a lamp over it and a charger.
                float wz = front > 0 ? main.yMax : main.yMin; int into = -front;
                Sign(g.TransformPoint(V(cx, -Dp + 2.15f, wz + into * 0.12f)), yaw + (front > 0 ? 180 : 0), b.Plate, accentHex, 1.7f, 0.36f, g);
                k.Box(dark, V(cx, -Dp + 2.5f, wz + into * 0.16f), V(1.3f, 0.06f, 0.2f), 0, 0.5f, true, true); k.Box(warm, V(cx, -Dp + 2.46f, wz + into * 0.18f), V(1.2f, 0.02f, 0.12f), 0, 0.5f, false, true);
                float ex = cx + 1.05f; k.Box(white, V(ex, -Dp + 1.3f, wz + into * 0.1f), V(0.34f, 0.56f, 0.16f), 0, 0.5f, true, true); k.Box(dark, V(ex, -Dp + 1.4f, wz + into * 0.185f), V(0.24f, 0.2f, 0.01f), 0, 0.5f, true, true); k.Box(green, V(ex, -Dp + 1.15f, wz + into * 0.185f), V(0.2f, 0.025f, 0.012f), 0, 0.5f, true, true);
                var hang = V(ex - 0.1f, -Dp + 1.05f, wz + into * 0.2f); for (int n = 0; n < 7; n++) { float t0 = n / 7f, t1 = (n + 1) / 7f; Vector3 L(float t) => hang + V(0.2f * t, -0.55f * Mathf.Sin(t * Mathf.PI), 0.03f * into); k.Tube(dark, L(t0), L(t1), 0.018f, 7, false); }
            }
            // The way round, painted on the floor.
            void Arrow(float x, float z, Vector2 d)
            {
                Vector3 L(float along, float across) { var q = new Vector2(x, z) + d * along + new Vector2(d.y, -d.x) * across; return V(q.x, -Dp + 0.02f, q.y); }
                paint.Face(white, L(-1.4f, -0.11f), L(0.4f, -0.11f), L(0.4f, 0.11f), L(-1.4f, 0.11f), Vector2.one); paint.Tri(white, L(0.4f, -0.42f), L(1.4f, 0), L(0.4f, 0.42f), Vector2.zero, Vector2.up, Vector2.right);
            }
            foreach (var (x, z, d) in b.Arrows) Arrow(x, z, d);

            if (Pace.Long) yield return null;
            // ----- The elevator lobby: marble underfoot, oak slats, brass, plants and a bench -----
            var lob = b.Lobby; float wallZ = main.yMin; Flat(k, marble, lob.xMin, lob.yMin, lob.xMax, lob.yMax, -Dp + 0.03f); foreach (var (x0, z0, x1, z1) in new[] { (lob.xMin, lob.yMax - 0.1f, lob.xMax, lob.yMax), (lob.xMin, lob.yMin, lob.xMin + 0.1f, lob.yMax), (lob.xMax - 0.1f, lob.yMin, lob.xMax, lob.yMax) }) k.Box(gold, V((x0 + x1) / 2, -Dp + 0.02f, (z0 + z1) / 2), V(x1 - x0, 0.05f, z1 - z0));
            for (float x = lob.xMin + 0.06f; x < lob.xMax; x += 0.15f) if (x < b.Cab.xMin - 0.3f || x > b.Cab.xMax + 0.3f) k.Box(oak, V(x, -Dp + 1.55f, wallZ + 0.05f), V(0.085f, 3.1f, 0.07f), 0, 0.5f, true, true);
            foreach (int e in new[] { -1, 1 })
            {
                float jx = e < 0 ? b.Cab.xMin : b.Cab.xMax; k.Box(gold, V(jx + e * 0.12f, -Dp + 1.35f, wallZ + 0.06f), V(0.26f, 2.7f, 0.16f)); k.Box(warm, V(jx + e * 0.85f, -Dp + 1.75f, wallZ + 0.13f), V(0.09f, 0.7f, 0.06f), 0, 0.5f, true, true); k.Box(gold, V(jx + e * 0.85f, -Dp + 1.75f, wallZ + 0.1f), V(0.15f, 0.8f, 0.05f), 0, 0.5f, true, true);
            }
            k.Box(gold, V(b.Cab.center.x, -Dp + 2.83f, wallZ + 0.06f), V(b.Cab.width + 0.76f, 0.3f, 0.16f), 0, 0.5f, true, true); k.Box(conc, V(b.Cab.center.x, -Dp + 3.3f, wallZ - 0.05f), V(b.Cab.width + 0.3f, 0.66f, 0.12f), 0, 0.5f, true, true);
            Sign(g.TransformPoint(V(b.Cab.center.x, -Dp + 3.22f, wallZ + 0.12f)), yaw, b.LiftSign, accentHex, 3.2f, 0.36f, g);
            k.Box(dark, V(b.Cab.xMax + 0.5f, -Dp + 1.2f, wallZ + 0.11f), V(0.16f, 0.34f, 0.04f), 0, 0.5f, true, true); k.Cyl(lamp, V(b.Cab.xMax + 0.5f, -Dp + 1.19f, wallZ + 0.13f), 0.035f, 0.02f, 12);
            k.Box(oak, V(lob.xMin + 1.2f, -Dp + 0.45f, wallZ + 0.62f), V(1.7f, 0.08f, 0.46f), 0, 0.5f, true, true); foreach (float x in new[] { lob.xMin + 0.55f, lob.xMin + 1.85f }) k.Box(gold, V(x, -Dp + 0.22f, wallZ + 0.62f), V(0.05f, 0.42f, 0.4f));
            for (int i = 0; i <= 6; i++) { float x = Mathf.Lerp(lob.xMin + 0.15f, lob.xMax - 0.15f, i / 6f); if (i == 3) continue; k.Cyl(dark, V(x, -Dp, lob.yMax - 0.15f), 0.08f, 0.9f, 14); k.Cyl(gold, V(x, -Dp + 0.9f, lob.yMax - 0.15f), 0.09f, 0.06f, 14); }

            if (Pace.Long) yield return null;
            // Fire cabinet, a round mirror where the ramp comes in, and the way out in green.
            float fz = main.yMin + (b.Bays[0].Yaw == 0 ? 8 : 12); k.Box(red, V(main.xMin + 0.06f, -Dp + 2.3f, fz), V(0.05f, 0.1f, 0.1f), 0, 0.5f, true, true); k.Box(pipe, V(main.xMin + 0.1f, -Dp + 1.35f, fz), V(0.18f, 0.75f, 0.6f), 0, 0.5f, true, true); k.Box(Shapes.Mat(Shapes.Hex("#DCEAF2"), 0.95f), V(main.xMin + 0.195f, -Dp + 1.42f, fz), V(0.012f, 0.42f, 0.42f), 0, 0.5f, true, true);
            if (rooms.Count > 1) { var m = V(X + W - 0.35f, -Dp + 2.7f, rooms[1].yMax - 0.4f); k.Tube(steel, m + V(0.2f, 0, 0.35f), m, 0.03f, 8); k.Tube(yellow, m, m + V(-0.04f, 0, -0.06f), 0.42f, 22); k.Tube(Shapes.Mat(Shapes.Hex("#C9DCE6"), 0.97f), m + V(-0.04f, 0, -0.06f), m + V(-0.07f, 0, -0.1f), 0.38f, 22); }
            k.Box(dark, V(X, -Dp + 3.15f, b.RampB - 0.05f), V(2.7f, 0.5f, 0.06f), 0, 0.5f, true, true);      // its back, for whoever drives in
            Sign(g.TransformPoint(V(X, -Dp + 3.15f, b.RampB + 0.1f)), yaw, "EXIT  ·  STREET", "#1F9D5C", 2.6f, 0.42f, g);

            yield return null; foreach (var (kit, called, shade) in new[] { (k, "Garage structure", true), (paint, "Garage paint", false), (soft, "Garage light pools", false) }) { up = kit.BuildSteps(g, called, shade, true); while (up.MoveNext()) yield return null; yield return null; }
            foreach (float x in new[] { lob.xMin + 0.6f, lob.xMax - 0.6f }) { var pot = Fit.Make(g, "pottedPlant", g.TransformPoint(V(x, -Dp, wallZ + (x < lob.center.x ? 1.6f : 0.6f))), 0, V(0.7f, 1.6f, 0.7f), 4); if (pot != null) pot.transform.position = g.TransformPoint(V(x, -Dp + 0.03f, wallZ + (x < lob.center.x ? 1.6f : 0.6f))); }
            view.Under(hall);
        }
        static readonly Dictionary<string, Transform> halls = new Dictionary<string, Transform>();
        static readonly Material Asphalt0 = Look.Asphalt();
    }

    /// The parts that move: the elevator and its doors, the light that goes with you, and the neighbors' cars.
    public class BasementView : MonoBehaviour
    {
        static readonly List<BasementView> views = new List<BasementView>();
        public static BasementView Of(Basement b) => views.Find(v => v != null && v.B == b);

        public Basement B { get; private set; }
        /// While a ride has the elevator: the doors stay how the ride wants them.
        public float? Hold;
        public float Open { get; private set; }
        /// Everything under the roof.
        public GameObject Hall;
        public const float HallShown = 70;
        public Transform Cab { get; private set; }
        Transform left, right; Light lamp, hall; float inX; bool walked;
        readonly Dictionary<int, GameObject> cars = new Dictionary<int, GameObject>();

        public void Set(Basement b, string accentHex)
        {
            B = b; views.RemoveAll(v => v == null); views.Add(this);
            Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
            float w = b.Cab.width, d = b.Cab.height - 0.1f; Cab = new GameObject("Elevator cab").transform; Cab.SetParent(transform, false); Cab.localPosition = V(b.Cab.center.x, -b.Deep, b.Cab.center.y - 0.05f);
            BuildCab(Cab, w, d);
            left = Leaf(transform, -1, w); right = Leaf(transform, 1, w); inX = w; Slide(0);
            Light Bulb(string n, float range, float power) { var l = new GameObject(n).AddComponent<Light>(); l.transform.SetParent(transform, false); l.type = LightType.Point; l.range = range; l.intensity = power; l.color = Shapes.Hex("#FFF1DA"); l.shadows = LightShadows.None; l.enabled = false; return l; }
            lamp = Bulb("Garage light", 15, 1.5f); hall = Bulb("Lobby light", 9, 1.6f); hall.transform.localPosition = V(b.Cab.center.x, -b.Deep + 2.4f, b.Cab.yMax + 1.6f);
        }

        /// The inside of an elevator, w wide and d deep, open toward +z. Its floor is at 0.
        public static void BuildCab(Transform cab, float w, float d)
        {
            var k = new Kit(); CabParts(k, Vector3.zero, 1, w, d, true); k.Build(cab, "Cab", false, true);
        }

        /// The same as parts of something bigger, its floor's middle at `at`. way: 1 opens toward +z, -1 toward -z. dial: with the plate of buttons.
        public static void CabParts(Kit k, Vector3 at, int way, float w, float d, bool dial)
        {
            var gold = Shapes.Mat(Shapes.Hex("#C9A45C"), 0.85f); var oak = Surf.Get("timber", "#7A5233"); var marble = Surf.Get("marble", "#E6E0D3"); var dark = Shapes.Mat(Shapes.Hex("#23262C"), 0.5f); var glow = Shapes.Glow(Shapes.Hex("#FFF1D8"));
            Vector3 V(float x, float y, float z) => new Vector3(x, y, z); Vector3 A(float x, float y, float z) => at + new Vector3(x * way, y, z * way);
            k.Box(marble, A(0, 0, 0), V(w, 0.06f, d)); k.Box(dark, A(0, 2.75f, 0), V(w, 0.1f, d), 0, 0.5f, true, true);
            foreach (int e in new[] { -1, 1 }) { k.Box(oak, A(e * (w / 2 - 0.04f), 1.35f, 0), V(0.08f, 2.7f, d)); k.Box(gold, A(e * (w / 2 - 0.13f), 0.98f, 0), V(0.05f, 0.07f, d - 0.4f), 0, 0.5f, true, true); k.Box(gold, A(e * (w / 2 - 0.085f), 0.14f, 0), V(0.02f, 0.22f, d), 0, 0.5f, true, true); }
            k.Box(oak, A(0, 1.35f, -d / 2 + 0.04f), V(w, 2.7f, 0.08f)); k.Box(Shapes.Mat(Shapes.Hex("#BFD0D8"), 0.97f), A(0, 1.75f, -d / 2 + 0.09f), V(w - 0.7f, 1.25f, 0.02f), 0, 0.5f, true, true); k.Box(gold, A(0, 0.98f, -d / 2 + 0.13f), V(w - 0.4f, 0.07f, 0.05f), 0, 0.5f, true, true);
            foreach (float z in new[] { -0.7f, 0f, 0.7f }) k.Box(glow, A(0, 2.69f, z), V(w - 0.9f, 0.02f, 0.12f), 0, 0.5f, false, true);
            // The button plate beside the doors.
            if (dial) { k.Box(gold, A(w / 2 - 0.095f, 1.4f, d / 2 - 0.55f), V(0.02f, 0.9f, 0.36f), 0, 0.5f, true, true); for (int i = 0; i < 26; i++) k.Box(i == 25 ? Shapes.Glow(Shapes.Hex("#FFC94D")) : glow, A(w / 2 - 0.11f, 1.76f - i / 4 * 0.11f, d / 2 - 0.67f + i % 4 * 0.08f), V(0.012f, 0.045f, 0.045f), 0, 0.5f, true, true); }
        }

        /// Half of a pair of elevator doors for a cab w wide: e -1 the left one, 1 the right one.
        public static Transform Leaf(Transform parent, int e, float w)
        {
            var gold = Shapes.Mat(Shapes.Hex("#C9A45C"), 0.85f); var t = new GameObject("Elevator door").transform; t.SetParent(parent, false); var k = new Kit();
            Town.CabLeaf(k, Vector3.zero, w / 2, 2.69f); k.Box(gold, new Vector3(-e * (w / 4 - 0.014f), 1.35f, 0), new Vector3(0.022f, 2.69f, 0.05f));
            k.Build(t, "Leaf", false, true); return t;
        }

        public void Under(Transform hall) { Hall = hall.gameObject; Hall.SetActive(true); Wake(false); }

        /// Everything down there is only drawn while you're near the ramp or in it.
        public void Wake(bool on)
        {
            if (Hall == null || Hall.activeSelf == on) return;
            Hall.SetActive(on); foreach (var t in new[] { left, right, Cab }) t.gameObject.SetActive(on);
        }

        void Slide(float o)
        {
            Open = o; float e = Mathf.SmoothStep(0, 1, o) * inX * 0.46f, y = Cab.localPosition.y;
            // Off its floor the doors stand further in, clear of the wall and the brass over the opening.
            float z = B.Cab.yMax - 0.06f - 0.2f * Mathf.Clamp01(Mathf.Abs(y + B.Deep) / 0.1f);
            left.localPosition = new Vector3(B.Cab.center.x - inX / 4 - e, y, z); right.localPosition = new Vector3(B.Cab.center.x + inX / 4 + e, y, z);
        }

        /// The cab at this height, its doors with it: on the way you're in a closed cab, not looking at the shaft and over it.
        public void CabTo(float y) { var p = Cab.localPosition; p.y = y; Cab.localPosition = p; Slide(Open); }

        void Update()
        {
            if (B == null) return;
            var v = GarageView.Viewer; var to = v - B.LiftStand; to.y = 0; bool here = Basement.Here == B;
            float want = Hold ?? (here && ParkingGarage.OnFoot && to.magnitude < 5 ? 1 : 0), next = Mathf.MoveTowards(Open, want, Time.deltaTime * 1.7f);
            if (!Mathf.Approximately(next, Open)) Slide(next);
            lamp.enabled = hall.enabled = here; if (here) lamp.transform.position = new Vector3(v.x, Mathf.Max(v.y, B.Origin.y - B.Deep) + Mathf.Min(3, B.Clear - 0.5f), v.z);
            // Made one a frame when you first come near.
            var flat = v - B.World(B.RampX, 0, B.RampA); flat.y = 0; bool near = here || flat.magnitude < 40;
            var eye = Camera.main != null ? Camera.main.transform.position : v;
            bool show = here || Hold.HasValue || Basement.Riding || flat.magnitude < HallShown && (B.LooksIn(v) || B.LooksIn(eye)); Wake(show && (here || flat.magnitude < HallShown));
            for (int i = 0; i < B.Bays.Length; i++)
            {
                if (!B.Visitor(i)) continue;
                if (!cars.TryGetValue(i, out var car)) { if (!near) continue; cars[i] = GarageView.StandIn(transform, B.Id * 7 + i * 31, i, B.BaySpot(i), B.BayYaw(i)); return; }
                if (car != null && car.activeSelf != (show && near)) car.SetActive(show && near);
            }
        }
    }
}

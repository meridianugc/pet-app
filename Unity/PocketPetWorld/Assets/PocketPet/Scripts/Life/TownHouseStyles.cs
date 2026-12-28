using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Kinds of houses, put together from the parts in TownHouses.cs: craftsman bungalows, painted
    /// Victorians with a turret, colonials, foursquares, capes and Tudors for Maple Lane; farmhouses,
    /// Georgians, shingled, stone and Mediterranean houses for Willow Heights; brick rows and tired
    /// frame houses for the Flats. And what people keep in their yards.
    public partial class Town
    {
        enum HouseKind { Craftsman, Victorian, Colonial, Foursquare, Cape, Tudor, Farmhouse, Georgian, Shingled, Stone, Mediterranean, BrickRow, Frame }

        /// Builds one house and files what the rest of the game asks about it. `at` is the middle of its
        /// front wall, `front` the way it looks. extra adds its yard.
        void PutHouse(Kit shell, CityFronts fronts, Vector3 at, Vector3 front, HouseKind kind, HousePaint paint, float w, float d, int seed, System.Action<Plot> extra = null)
        {
            var p = new Plot { K = shell, Glow = fronts.Glow, O = at, R = Quaternion.LookRotation(-front), M = seed % 2 == 0 ? 1 : -1, C = paint, Seed = seed };
            Plot.Doors = new List<(Vector3, float)>();
            float porch = p.House(kind, w, d, out float eave);
            foreach (var (door, deck) in Plot.Doors)
            {
                float out0 = Vector3.Dot(door - at, front), edge = Mathf.Max(porch, out0 + 0.1f), steps = Mathf.Max(0, Mathf.RoundToInt(deck / 0.17f) - 1) * 0.29f;
                var level = door - Vector3.up * deck; float ahead = edge - out0;
                homeDoors.Add((door, level + front * (ahead + steps + 0.45f), door + front * ahead, -front));
            }
            Plot.Doors = null;
            extra?.Invoke(p);
            fronts.Details.Add(k =>
            {
                var q = new Plot { K = k, Holder = fronts.Near.transform, O = p.O, R = p.R, M = p.M, C = paint, Seed = seed, Near = true };
                q.House(kind, w, d, out _);
                extra?.Invoke(q);
            });
            var body = p.Area(-w / 2, w / 2, 0, d);
            Solids.Add(p.Area(-w / 2 + 0.05f, w / 2 - 0.05f, -porch, d - 0.05f));
            Map.Add((body, MapBlock, 3));
            Roofs.Add((body, eave));        // the eaves: a pitched roof hides less than a box would
        }

        /// A house of its own, all parts in one, for the lots beside home (they go when you buy the land).
        public static GameObject LoneHouse(Transform parent, Vector3 at, Vector3 front, bool second, List<Renderer> glows)
        {
            var k = new Kit { Chart = true }; var glow = new Kit();
            var go = new GameObject("Neighbor house"); go.transform.SetParent(parent, false);
            var paint = MaplePaint(second ? HouseKind.Colonial : HouseKind.Craftsman, second ? 1 : 2);
            foreach (bool near in new[] { false, true })
                new Plot { K = k, Glow = near ? null : glow, Holder = near ? go.transform : null, O = at, R = Quaternion.LookRotation(-front), M = second ? 1 : -1, C = paint, Seed = second ? 21 : 34, Near = near }.House(second ? HouseKind.Colonial : HouseKind.Craftsman, 7.0f, 9.2f, out _);
            k.Build(go.transform, "House", true, true);
            foreach (var r in glow.Build(go.transform, "Porch light", false, true).GetComponentsInChildren<Renderer>()) { r.receiveShadows = false; glows?.Add(r); }
            Reach.Sort(go.transform);
            return go;
        }

        partial class Plot
        {
            /// The rectangle on the ground that a piece of this plot covers.
            public Rect Area(float x0, float x1, float z0, float z1)
            {
                var a = P(x0, 0, z0); var b = P(x1, 0, z1);
                return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.z, b.z), Mathf.Max(a.x, b.x), Mathf.Max(a.z, b.z));
            }

            /// Builds the house; gives back how far its porch stands out and how high its walls go.
            public float House(HouseKind kind, float w, float d, out float eave)
            {
                switch (kind)
                {
                    case HouseKind.Craftsman: eave = 3.0f; return Craftsman(w, d);
                    case HouseKind.Victorian: eave = 6.2f; return Victorian(w, d);
                    case HouseKind.Colonial: eave = 6.0f; return Colonial(w, d);
                    case HouseKind.Foursquare: eave = 6.1f; return Foursquare(w, d);
                    case HouseKind.Cape: eave = 3.2f; return Cape(w, d);
                    case HouseKind.Tudor: eave = 3.2f; return Tudor(w, d);
                    case HouseKind.Georgian: eave = 6.5f; return Georgian(w, d);
                    case HouseKind.BrickRow: eave = 7.4f; return BrickRow(w, d);
                    case HouseKind.Frame: eave = 5.7f; return Frame(w, d);
                    default: eave = 6.2f; return Manse(kind, w, d);
                }
            }

            /// Windows down both sides and across the back, one row for each floor.
            void SidesAndBack(float h, float z0, float d, float[] sills, Trimmed kind = Trimmed.Plain, float skipZ = -99)
            {
                for (int f = 0; f < sills.Length; f++)
                {
                    int n = d - z0 > 7.5f ? 3 : 2;
                    for (int i = 0; i < n; i++)
                    {
                        float z = z0 + (i + 0.5f) * (d - z0) / n;
                        foreach (int side in new[] { 2, 3 }) if (!(side == 3 && Mathf.Abs(z - skipZ) < 1.1f)) Window(side, side == 2 ? -h : h, z, sills[f], i == 1 && f == 0 ? 0.8f : 0.95f, 1.45f, kind == Trimmed.Stone ? kind : Trimmed.Plain);
                    }
                    foreach (float x in new[] { -h * 0.58f, h * 0.58f }) Window(1, d, x, sills[f], 1.0f, 1.45f, kind == Trimmed.Stone ? kind : Trimmed.Plain);
                }
                // Back door on its own little stoop.
                if (!Near) { Box(Pt("#6B6F70", 0.3f), -0.45f, 0.45f, 0.5f, 2.55f, d, d + 0.03f); Box(C.T, -0.57f, 0.57f, 2.55f, 2.7f, d, d + 0.08f); Box(Surf.Get("concrete", "#B4AC9F"), -0.8f, 0.8f, 0, 0.45f, d, d + 1.0f); Box(Surf.Get("concrete", "#B4AC9F"), -0.8f, 0.8f, 0, 0.23f, d + 1.0f, d + 1.35f); }
                foreach (float x in new[] { -h + 0.12f, h - 0.12f }) Downpipe(x, -0.06f, Mathf.Min(sills[sills.Length - 1] + 1.8f, 6));
                Service(h, d * 0.42f, 3);
            }

            // ---------- Maple Lane ----------

            float Craftsman(float w, float d)
            {
                const float deck = 0.5f, eave = 3.0f, deep = 1.9f; float h = w / 2, mid = (d - deep) / 2, slope = 3.0f / ((d + deep) / 2);
                var gable = Surf.Get("shingle", C.Accent, 1.4f);
                Foot(-h, h, 0, d, deck - 0.09f); Walls(C.W, -h, h, 0, d, deck, eave);
                Gable(-h, h, -deep, d, eave, 3.0f, true, 0.55f, 0.5f, gable);
                Porch(-h, h, deep, deck, eave - 0.24f, Posts.Tapered, 2, -h * 0.42f);
                Door(-h * 0.42f, deck, 0, false, false, -1);
                Window(0, 0, h * 0.42f, 1.15f, 2.0f, 1.35f, Trimmed.Hood, 4, 2); Window(0, 0, -h * 0.86f, 1.45f, 0.5f, 1.05f);
                SidesAndBack(h, 0, d, new[] { 1.15f }, Trimmed.Plain, d * 0.5f);
                float dz = 0.3f, dy = eave + (dz + deep) * slope + 0.1f;
                Dormer(0, dz, dy, 2.9f, 1.25f, dz + 3.2f, false, gable, 2.0f);
                foreach (int side in new[] { 2, 3 }) Window(side, side == 2 ? -h : h, mid + 1.1f, eave + 0.55f, 1.0f, 1.1f, Trimmed.Plain, 3, 1);
                Chimney(h + 0.24f, d * 0.5f, 0.55f, 1.15f, 0, 7.1f, "#8A5A48", Pick(2) == 0 ? "brick" : "ashlar");
                if (Near)
                {
                    // Rafter tails along the eaves and knee braces holding up the gables.
                    float low = eave - 0.55f * slope;
                    for (float x = -h - 0.35f; x < h + 0.4f; x += 0.42f) { Bar(C.T, new Vector3(x, low - 0.07f, -deep - 0.62f), new Vector3(x, eave - 0.05f, -deep), 0.055f, 0.1f); Bar(C.T, new Vector3(x, low - 0.07f, d + 0.62f), new Vector3(x, eave - 0.05f, d), 0.055f, 0.1f); }
                    foreach (int e in new[] { -1, 1 }) foreach (float t in new[] { 0.08f, 0.5f, 0.92f })
                    {
                        float z = Mathf.Lerp(-deep, d, t), y = eave + (1 - Mathf.Abs(t - 0.5f) * 2) * 3.0f - 0.12f, x = e * h;
                        Bar(C.T, new Vector3(x, y, z), new Vector3(x + e * 0.46f, y, z), 0.09f, 0.1f); Bar(C.T, new Vector3(x, y - 0.42f, z), new Vector3(x + e * 0.42f, y - 0.03f, z), 0.08f, 0.08f); Bit(C.T, x + e * 0.03f, y - 0.26f, z, 0.07f, 0.56f, 0.1f);
                    }
                    Swing(h * 0.45f, deck, -0.95f, eave - 0.2f); Pot(-h * 0.42f + 0.85f, deck, -0.3f); Pot(-h + 0.35f, deck, -deep + 0.45f, 0.9f);
                }
                return deep;
            }

            float Victorian(float w, float d)
            {
                const float deck = 0.62f, eave = 6.2f, deep = 1.75f; float h = w / 2;
                var scales = Surf.Get("shingle", C.Accent, 2.2f); var second = Pt(C.Door, 0.35f);
                Foot(-h, h, 0, d, deck - 0.09f); Walls(C.W, -h, h, 0, d, deck, eave);
                Gable(-h, h, 0, d, eave, 3.5f, false, 0.45f, 0.45f, scales);
                if (!Near) { WallBox(C.T, 0, 0, -h, h, 3.35f, 3.55f, 0, 0.07f); WallBox(second, 0, 0, -h, h, 3.55f, 3.62f, 0, 0.1f); WallBox(C.T, 0, 0, -h - 0.02f, h + 0.02f, eave - 0.12f, eave + 0.12f, 0, 0.12f); foreach (int s in new[] { 2, 3 }) WallBox(C.T, s, s == 2 ? -h : h, 0, d, 3.4f, 3.6f, 0, 0.05f); }
                // The turret on the corner: eight sides, a window on each that shows, a tall pointed hat.
                float tx = -h + 0.75f, tz = 0.35f; const float ap = 1.28f, top = 7.15f; float s2 = ap * 0.4142f;
                for (int i = 0; i < 8; i++)
                {
                    var q = At(tx, 0, tz, i * 45);
                    if (!Near)
                    {
                        q.Wall(C.B, 0, -ap - 0.04f, -s2 - 0.02f, s2 + 0.02f, 0, deck); q.Wall(C.W, 0, -ap, -s2, s2, deck, 3.4f); q.Wall(scales, 0, -ap, -s2, s2, 3.6f, 4.3f); q.Wall(C.W, 0, -ap, -s2, s2, 4.3f, top);
                        q.WallBox(C.T, 0, -ap, -s2 - 0.03f, s2 + 0.03f, 3.38f, 3.62f, -0.02f, 0.09f); q.WallBox(second, 0, -ap, -s2 - 0.03f, s2 + 0.03f, 4.26f, 4.36f, -0.02f, 0.06f); q.WallBox(C.T, 0, -ap, -s2 - 0.06f, s2 + 0.06f, top - 0.3f, top, -0.02f, 0.14f);
                        const float r = ap + 0.42f; float s3 = r * 0.4142f;
                        q.Tri(C.R, new Vector3(-s3, top - 0.02f, -r), new Vector3(0, top + 3.4f, 0), new Vector3(s3, top - 0.02f, -r), new Vector3(0, 0.5f, -1));
                        q.Tri(C.T, new Vector3(-s3, top - 0.03f, -r), new Vector3(0, top - 0.03f, 0), new Vector3(s3, top - 0.03f, -r), Vector3.down);
                        q.WallBox(C.T, 0, -r, -s3 - 0.02f, s3 + 0.02f, top - 0.1f, top + 0.03f, 0, 0.05f);
                    }
                    else for (int b = 0; b < 3; b++) q.Bit(C.T, (b - 1) * 0.36f, top - 0.38f, -ap - 0.1f, 0.07f, 0.2f, 0.18f);
                    if (i == 0 || i == 1 || i == 2 || i == 7) { q.Window(0, -ap, 0, 1.3f, 0.66f, 1.6f, Trimmed.Plain, 1, 2); q.Window(0, -ap, 0, 4.75f, 0.66f, 1.55f, Trimmed.Plain, 1, 2); }
                }
                if (!Near) { Cyl(second, tx, top + 3.3f, tz, 0.09f, 0.18f, 8, 0.05f); Cyl(second, tx, top + 3.48f, tz, 0.03f, 0.7f, 6, 0.008f); }
                // Porch with turned posts from the turret to the far corner.
                float px = tx + ap + 0.15f, door = h - 1.15f;
                Porch(px, h, deep, deck, 3.05f, Posts.Turned, 2, door); Lean(px, h, -deep, 0, 3.29f, 3.85f);
                Door(door, deck, 0, false, false, -1); Window(0, 0, (px + door) / 2 - 0.35f, 1.3f, 0.85f, 1.6f, Trimmed.Hood, 1, 2);
                foreach (float x in new[] { px + 0.75f, h - 0.95f }) Window(0, 0, x, 4.35f, 0.9f, 1.5f, Trimmed.Hood, 1, 2);
                Window(0, 0, 0.35f, eave + 0.75f, 0.9f, 1.15f, Trimmed.Hood, 3, 3);
                SidesAndBack(h, 1.6f, d, new[] { 1.3f, 4.35f });
                Chimney(h * 0.5f, d * 0.62f, 0.7f, 0.6f, eave, 10.2f, "#7E4234");
                if (Near)
                {
                    // Spindles hung between the posts, and gingerbread in the gable.
                    for (float x = px + 0.3f; x < h - 0.2f; x += 0.13f) Cyl(C.T, x, 2.72f, -deep + 0.13f, 0.022f, 0.3f, 6);
                    Bar(C.T, new Vector3(px + 0.18f, 2.7f, -deep + 0.13f), new Vector3(h - 0.18f, 2.7f, -deep + 0.13f), 0.05f, 0.05f);
                    float sl = 3.5f / h; Bar(second, new Vector3(-0.95f, eave + 3.5f - 0.95f * sl, -0.36f), new Vector3(0.95f, eave + 3.5f - 0.95f * sl, -0.36f), 0.06f, 0.09f); Bar(second, new Vector3(0, eave + 3.5f - 0.95f * sl, -0.36f), new Vector3(0, eave + 3.35f, -0.36f), 0.07f, 0.07f);
                    foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 5; i++) { float a = i * 18 * Mathf.Deg2Rad, b = (i + 1) * 18 * Mathf.Deg2Rad; Bar(C.T, new Vector3(e * 0.85f * Mathf.Sin(a), eave + 1.95f + 0.75f * Mathf.Cos(a), -0.34f), new Vector3(e * 0.85f * Mathf.Sin(b), eave + 1.95f + 0.75f * Mathf.Cos(b), -0.34f), 0.05f, 0.05f); }
                    Rocker(px + 0.8f, deck, -0.7f, 172, C.Trim); Pot(h - 0.4f, deck, -0.35f); Pot(px + 0.35f, deck, -deep + 0.5f, 0.8f);
                }
                return deep;
            }

            float Colonial(float w, float d)
            {
                const float deck = 0.5f, eave = 6.0f, deep = 1.35f; float h = w / 2; bool brick = C.Wall == "brick"; var kind = brick ? Trimmed.Stone : Trimmed.Shutters;
                Foot(-h, h, 0, d, deck - 0.09f); Walls(C.W, -h, h, 0, d, deck, eave);
                Gable(-h, h, 0, d, eave, 2.5f, true, 0.35f, 0.22f);
                if (!Near) { WallBox(C.T, 0, 0, -h, h, eave - 0.32f, eave - 0.02f, 0, 0.1f); WallBox(C.T, 1, d, -h, h, eave - 0.32f, eave - 0.02f, 0, 0.1f); }
                else for (float x = -h + 0.08f; x < h; x += 0.2f) Bit(C.T, x, eave - 0.1f, -0.15f, 0.09f, 0.1f, 0.1f);
                foreach (float x in new[] { -h * 0.64f, 0, h * 0.64f }) Window(0, 0, x, 3.95f, 0.95f, 1.5f, x == 0 ? Trimmed.Shutters : kind == Trimmed.Stone ? kind : Trimmed.Shutters, 3, 4);
                foreach (float x in new[] { -h * 0.64f, h * 0.64f }) Window(0, 0, x, 1.1f, 0.95f, 1.6f, C.Shutter != null && !brick ? Trimmed.Box : kind, 3, 4);
                // The portico: two round columns and a small pediment.
                if (!Near) { Box(C.B, -1.15f, 1.15f, 0, deck - 0.06f, -deep, 0, false); Box(Surf.Get("slabs", "#B3AA9C"), -1.2f, 1.2f, deck - 0.06f, deck, -deep - 0.05f, 0, true, true); Box(C.T, -1.15f, 1.15f, 2.95f, 3.2f, -deep, 0, true, true); }
                foreach (float x in new[] { -0.92f, 0.92f }) { Post(Posts.Round, x, -deep + 0.22f, deck, 2.95f); }
                Gable(-1.15f, 1.15f, -deep, 0, 3.2f, 0.72f, false, 0.12f, 0.14f, C.T, true, false);
                Steps(0, deck, -deep - 0.05f, 1.7f, C.B); foreach (int e in new[] { -1, 1 }) { Rail(e * 0.92f, -deep + 0.22f, e * 0.92f, 0, deck, Pt("#1F2123", 0.45f)); }
                Door(0, deck, 0, false, true);
                SidesAndBack(h, 0, d, new[] { 1.1f, 3.95f }, brick ? Trimmed.Stone : Trimmed.Plain, d * 0.5f);
                Chimney(h + 0.2f, d * 0.5f, 0.6f, 1.1f, 0, 9.6f, brick ? C.WallHex : "#8A4A3A");
                foreach (int side in new[] { 2 }) Window(side, -h, d / 2, eave + 0.6f, 0.75f, 0.95f, Trimmed.Plain, 2, 3);
                Pot(-0.62f, deck, -deep + 0.75f, 0.8f); Pot(0.62f, deck, -deep + 0.75f, 0.8f);
                return deep;
            }

            float Foursquare(float w, float d)
            {
                const float deck = 0.6f, eave = 6.1f, deep = 1.85f; float h = w / 2;
                Foot(-h, h, 0, d, deck - 0.09f); Walls(C.W, -h, h, 0, d, deck, eave); Hip(-h, h, 0, d, eave, 2.5f, 0.75f);
                if (!Near) for (int s = 0; s < 4; s++) WallBox(C.T, s, s == 0 ? 0 : s == 1 ? d : s == 2 ? -h : h, s < 2 ? -h : 0, s < 2 ? h : d, 3.4f, 3.62f, 0, 0.05f);
                else for (float x = -h - 0.5f; x < h + 0.55f; x += 0.55f) Bit(C.T, x, eave - 0.06f, -0.4f, 0.09f, 0.13f, 0.62f);
                Porch(-h, h, deep, deck, 2.98f, Pick(2) == 0 ? Posts.Square : Posts.Tapered, 3, h * 0.45f); Lean(-h, h, -deep, 0, 3.22f, 3.8f);
                Door(h * 0.45f, deck, 0, true); Window(0, 0, -h * 0.42f, 1.25f, 1.9f, 1.5f, Trimmed.Plain, 3, 2);
                foreach (int e in new[] { -1, 1 }) { Window(0, 0, e * h * 0.56f - 0.5f, 4.25f, 0.8f, 1.45f, Trimmed.Plain); Window(0, 0, e * h * 0.56f + 0.5f, 4.25f, 0.8f, 1.45f, Trimmed.Plain); }
                float slope = 2.5f / (h + 0.75f); Dormer(0, 0.55f, eave + (0.55f + 0.75f) * slope + 0.1f, 2.0f, 1.05f, 3.4f, true, null, 1.35f);
                SidesAndBack(h, 0, d, new[] { 1.25f, 4.25f });
                Chimney(-h * 0.5f, d * 0.6f, 0.65f, 0.65f, eave + 0.6f, 9.6f);
                Rocker(-h * 0.62f, deck, -0.75f, 165, C.Worn ? "#7C7468" : "#F1ECE2"); Rocker(-h * 0.16f, deck, -0.75f, 195, C.Worn ? "#7C7468" : "#F1ECE2"); Pot(h * 0.45f - 1.15f, deck, -0.3f);
                return deep;
            }

            float Cape(float w, float d)
            {
                const float deck = 0.4f, eave = 3.2f, rise = 3.9f; float h = w / 2, slope = rise / (d / 2);
                Foot(-h, h, 0, d, deck - 0.09f); Walls(C.W, -h, h, 0, d, deck, eave); Gable(-h, h, 0, d, eave, rise, true, 0.28f, 0.2f);
                foreach (float x in new[] { -h * 0.64f, h * 0.64f }) { Window(0, 0, x, 1.15f, 1.0f, 1.45f, Trimmed.Box, 3, 4); Dormer(x * 0.86f, 0.85f, eave + 0.85f * slope + 0.1f, 1.5f, 1.4f, 3.1f); }
                Door(0, deck, 0, true); if (!Near) { Box(Surf.Get("brick", "#8F5644", 1.6f), -1.1f, 1.1f, 0, deck - 0.02f, -1.1f, 0); WallBox(C.T, 0, 0, -1.25f, 1.25f, 2.86f, 3.12f, 0, 0.16f); }
                Steps(0, deck, -1.1f, 1.8f, Surf.Get("brick", "#8F5644", 1.6f));
                SidesAndBack(h, 0, d, new[] { 1.15f }); foreach (int side in new[] { 2, 3 }) Window(side, side == 2 ? -h : h, d / 2, eave + 0.7f, 1.0f, 1.35f, Trimmed.Plain, 3, 4);
                Chimney(h * 0.3f, d / 2, 0.95f, 0.8f, eave + 2.5f, 8.4f); Pot(-0.85f, deck, -0.75f); Pot(0.85f, deck, -0.75f);
                return 1.1f;
            }

            float Tudor(float w, float d)
            {
                const float deck = 0.3f, eave = 3.2f, wing = 0.9f; float h = w / 2, wx = 0.15f; var stucco = Surf.Get("stucco", C.Accent); var oak = Surf.Get("timber", "#4A3324");
                Foot(-h, h, 0, d, deck - 0.09f); Walls(C.W, -h, h, 0, d, deck, eave); Gable(-h, h, 0, d, eave, 3.9f, true, 0.3f, 0.25f, stucco);
                // The steep front gable, half timbered over brick.
                if (!Near) { Box(C.B, -h - 0.03f, wx + 0.03f, 0, deck, -wing - 0.03f, 0, false); Wall(C.W, 0, -wing, -h, wx, deck, eave + 0.1f); Wall(C.W, 2, -h, -wing, 0.1f, deck, eave + 0.1f); Wall(C.W, 3, wx, -wing, 0.1f, deck, eave + 0.1f); }
                float half = (wx + h) / 2, mx = (wx - h) / 2; const float rise = 4.1f;
                Gable(-h, wx, -wing, d * 0.5f, eave, rise, false, 0.32f, 0.3f, stucco, true, false);
                if (!Near)
                {
                    void Beam(float x0, float y0, float x1, float y1, float t = 0.15f) => Bar(oak, new Vector3(mx + x0, eave + y0, -wing - 0.02f), new Vector3(mx + x1, eave + y1, -wing - 0.02f), t, 0.06f);
                    float At1(float y) => half * (1 - y / rise);
                    Bar(oak, new Vector3(mx - half, eave + 0.05f, -wing - 0.05f), new Vector3(mx + half, eave + 0.05f, -wing - 0.05f), 0.12f, 0.22f);
                    Beam(-At1(2.15f), 2.15f, At1(2.15f), 2.15f, 0.06f);
                    foreach (int e in new[] { -1, 1 }) { Bit(oak, mx + e * 0.62f, eave + 1.1f, -wing - 0.02f, 0.13f, 2.1f, 0.06f); Bit(oak, mx + e * 1.12f, eave + 0.65f, -wing - 0.02f, 0.12f, 1.25f, 0.06f); }
                    Bit(oak, mx, eave + 3.0f, -wing - 0.02f, 0.13f, 1.7f, 0.06f); Bit(oak, mx, eave + 2.12f, -wing - 0.02f, half, 0.13f, 0.06f); Bit(oak, mx, eave + 0.4f, -wing - 0.02f, 1.2f, 0.11f, 0.06f);
                    foreach (int e in new[] { -1, 1 }) foreach (float z in new[] { 0.3f, 0.7f }) Bit(oak, e * (h + 0.01f), eave + 1.0f, d * z, 0.06f, 2.0f, 0.14f);
                }
                Window(0, -wing, mx, eave + 0.62f, 1.05f, 1.35f, Trimmed.Plain, 4, 5); Window(0, -wing, mx, 0.95f, 1.9f, 1.6f, Trimmed.Stone, 6, 5);
                float dx = wx + 0.98f; Door(dx, deck, 0, false, true); if (!Near) Box(Surf.Get("slabs", "#9A9186"), dx - 0.8f, dx + 0.8f, 0, deck, -0.95f, 0);
                Chimney(h - 0.5f, -0.3f, 0.85f, 0.65f, 0, 8.6f, C.WallHex);
                if (!Near) for (int i = 0; i < 9; i++) { int s = Pick(9, i); Bit(Surf.Get("ashlar", "#B7AD9A"), h - 0.5f + (s % 3 - 1) * 0.24f, 0.4f + i * 0.62f, -0.61f, 0.24f, 0.2f, 0.05f); }
                SidesAndBack(h, 0.2f, d, new[] { 1.0f }, Trimmed.Stone); foreach (int side in new[] { 2, 3 }) Window(side, side == 2 ? -h : h, d / 2, eave + 0.6f, 0.95f, 1.3f, Trimmed.Plain, 4, 5);
                Pot(dx - 0.6f, deck, -0.6f); Bed(-h, wx, -wing - 0.75f, -wing);
                return wing;
            }

            // ---------- Willow Heights ----------

            /// Big family houses: a main block, a wing toward the street, a porch between, a garage at the side.
            float Manse(HouseKind kind, float w, float d)
            {
                bool farm = kind == HouseKind.Farmhouse, stone = kind == HouseKind.Stone, sea = kind == HouseKind.Mediterranean, hip = stone || sea;
                const float deck = 0.45f, eave = 6.2f, set = 1.5f; float h = w / 2, gw = Mathf.Min(3.7f, w * 0.34f), gx = h - gw, wingX = -h + w * 0.36f; var style = stone ? Trimmed.Stone : C.Shutter != null ? Trimmed.Shutters : Trimmed.Plain;
                var metal = farm ? Surf.Get("corrugated", "#3E4246", 1) : C.R;
                // Main block and its roof.
                Foot(-h, gx, set, d, deck - 0.09f); Walls(C.W, -h, gx, set, d, deck, eave);
                if (hip) Hip(-h, gx, set, d, eave, sea ? 1.7f : 3.4f, sea ? 0.7f : 0.45f); else Gable(-h, gx, set, d, eave, 2.9f, true, 0.4f, 0.35f);
                // The wing.
                Foot(-h, wingX, 0, set, deck - 0.09f); if (!Near) { Wall(C.W, 0, 0, -h, wingX, deck, eave); Wall(C.W, 2, -h, 0, set, deck, eave); Wall(C.W, 3, wingX, 0, set, deck, eave); }
                float wm = (-h + wingX) / 2;
                if (hip) Hip(-h, wingX, 0, d * 0.55f, eave, sea ? 1.2f : 2.7f, sea ? 0.7f : 0.45f); else { Gable(-h, wingX, 0, d * 0.55f, eave, 2.7f, false, 0.38f, 0.35f, kind == HouseKind.Shingled ? Surf.Get("shingle", C.Accent, 2) : C.W, true, false); Window(0, 0, wm, eave + 0.65f, 0.8f, 1.0f, Trimmed.Plain, 2, 2); }
                Window(0, 0, wm, 0.95f, Mathf.Min(2.4f, wingX + h - 0.9f), 1.75f, stone ? Trimmed.Stone : Trimmed.Hood, 4, 3);
                if (sea)
                {
                    // Glass doors onto an iron balcony.
                    Window(0, 0, wm, 3.75f, 1.6f, 2.0f, Trimmed.Plain, 2, 4); var iron = Pt("#25262A", 0.45f);
                    if (!Near) Box(Surf.Get("concrete", "#D8CDB8"), wm - 1.25f, wm + 1.25f, 3.55f, 3.68f, -0.85f, 0, true, true); else foreach (int e in new[] { -1, 0, 1 }) Bit(Surf.Get("timber", "#5A3A24"), wm + e * 1.0f, 3.42f, -0.35f, 0.12f, 0.24f, 0.7f);
                    Rail(wm - 1.2f, -0.8f, wm + 1.2f, -0.8f, 3.68f, iron); Rail(wm - 1.2f, -0.8f, wm - 1.2f, 0, 3.68f, iron); Rail(wm + 1.2f, -0.8f, wm + 1.2f, 0, 3.68f, iron);
                }
                else foreach (int e in new[] { -1, 1 }) Window(0, 0, wm + e * 0.72f, 3.95f, 0.95f, 1.6f, stone ? Trimmed.Stone : Trimmed.Plain);
                // Between wing and garage: the porch, or an arcade.
                float door = Mathf.Lerp(wingX, gx, 0.5f), span = gx - wingX;
                if (sea)
                {
                    if (!Near) { Box(Surf.Get("tile", "#B5694A", 1), wingX, gx, 0, deck, 0.1f, set); Lean(wingX, gx, 0.1f, set, 3.3f, 3.7f, 0, 0.3f); Box(C.W, wingX, gx, 2.75f, 3.35f, 0.1f, 0.4f, true, true); }
                    int arches = 2; float aw = span / arches;
                    for (int i = 0; i <= arches; i++) { float x = Mathf.Clamp(wingX + i * aw, wingX + 0.16f, gx - 0.16f); if (!Near) { Box(C.W, x - 0.16f, x + 0.16f, 0, 2.8f, 0.1f, 0.4f); Box(Surf.Get("concrete", "#D8CDB8"), x - 0.2f, x + 0.2f, 1.95f, 2.07f, 0.06f, 0.44f, true, true); } }
                    if (!Near) for (int i = 0; i < arches; i++) for (int e = 0; e < 8; e++)
                    {
                        // Fill the corners over each round arch.
                        float r = aw / 2 - 0.16f, cx = wingX + (i + 0.5f) * aw, a0 = Mathf.PI * e / 8, a1 = Mathf.PI * (e + 1) / 8, k0 = 0.72f / Mathf.Max(r, 0.72f);
                        Vector3 q0 = new Vector3(cx + Mathf.Cos(a0) * r, 2.05f + Mathf.Sin(a0) * r * k0, 0.1f), q1 = new Vector3(cx + Mathf.Cos(a1) * r, 2.05f + Mathf.Sin(a1) * r * k0, 0.1f), u0 = q0, u1 = q1; u0.y = u1.y = 2.8f;
                        Flat(C.W, q0, u0, u1, q1, Vector3.back); q0.z = q1.z = u0.z = u1.z = 0.4f; Flat(C.W, q0, u0, u1, q1, Vector3.forward); var b0 = q0; var b1 = q1; b0.z = b1.z = 0.1f; Flat(C.W, q0, b0, b1, q1, new Vector3(-Mathf.Cos((a0 + a1) / 2), -Mathf.Sin((a0 + a1) / 2), 0));
                    }
                    Steps(door, deck, 0.1f, span * 0.5f, Surf.Get("tile", "#B5694A", 1)); door = wingX + aw * 0.5f;
                }
                else
                {
                    var kinds = farm ? Posts.Square : Posts.Round; Porch(wingX, gx, set + 0.5f, deck, 2.95f, kinds, 2, door, set, true);
                    if (!Near) { var keep = C; Lean(wingX, gx, -0.5f, set, 3.19f, 3.75f, 0, 0.3f, metal); }
                }
                Door(door, deck, set, !sea, sea || stone);
                foreach (float t in new[] { 0.27f, 0.73f }) Window(0, set, Mathf.Lerp(wingX, gx, t), 4.15f, 0.95f, 1.5f, style);
                if (!hip) Dormer(Mathf.Lerp(wingX, gx, 0.5f), set + 0.9f, eave + 0.9f * 2.9f / ((d - set) / 2) + 0.12f, 1.5f, 1.25f, set + 3.0f);
                // The garage, with a room over it in the shingled and stone houses.
                const float gz = 0.7f; float gd = d - 1.6f, gy = stone || kind == HouseKind.Shingled ? 5.3f : 3.0f, gm = (gx + h) / 2;
                if (!Near) { Box(C.B, gx, h + 0.03f, 0, 0.25f, gz - 0.03f, gd, false); Wall(C.W, 0, gz, gx, h, 0.2f, gy); Wall(C.W, 1, gd, gx, h, 0.2f, gy); Wall(C.W, 3, h, gz, gd, 0.2f, gy); Wall(C.W, 2, gx, gz, set, 0.2f, gy); }
                if (hip) Hip(gx - 0.3f, h, gz, gd, gy, sea ? 1.0f : 1.9f, 0.45f); else Gable(gx, h, gz, gd, gy, 1.75f, false, 0.32f, 0.3f);
                GarageDoor(gm, gz, gw - 0.9f, 2.25f, farm ? "#2B2E31" : stone ? "#5E4634" : sea ? "#6B4630" : null);
                if (gy > 4) Window(0, gz, gm, 3.4f, 1.5f, 1.35f, style == Trimmed.Shutters ? Trimmed.Plain : style, 3, 2); else if (!hip) Window(0, gz, gm, gy + 0.35f, 0.75f, 0.75f, Trimmed.Plain, 2, 2);
                foreach (int e in new[] { -1, 1 }) { Bit2(Pt("#1F2123", 0.45f), gm + e * (gw / 2 - 0.2f), 2.05f, gz - 0.09f, 0.13f, 0.3f, 0.16f); }
                // Side and back windows.
                float[] sills = { 1.1f, 4.1f };
                foreach (float y in sills) { foreach (float t in new[] { 0.3f, 0.7f }) Window(2, -h, Mathf.Lerp(set, d, t), y, 0.95f, 1.5f, stone ? Trimmed.Stone : Trimmed.Plain); foreach (float t in new[] { 0.18f, 0.5f, 0.82f }) if (y > 2 || t != 0.5f) Window(1, d, Mathf.Lerp(-h, gx, t), y, 1.1f, 1.5f, stone ? Trimmed.Stone : Trimmed.Plain); }
                if (!Near) { Box(Pt("#53626A", 0.85f), Mathf.Lerp(-h, gx, 0.5f) - 0.95f, Mathf.Lerp(-h, gx, 0.5f) + 0.95f, deck, 2.6f, d, d + 0.03f); foreach (float x in new[] { -0.95f, 0, 0.95f }) Box(C.T, Mathf.Lerp(-h, gx, 0.5f) + x - 0.05f, Mathf.Lerp(-h, gx, 0.5f) + x + 0.05f, deck, 2.65f, d, d + 0.06f); }
                Window(3, h, d * 0.45f, 1.3f, 0.9f, 1.0f);
                Chimney(-h - 0.22f, d * 0.62f, 0.6f, 1.4f, 0, stone ? 10.4f : 9.9f, stone || kind == HouseKind.Shingled ? "#9A9080" : "#8A4A3A", stone || kind == HouseKind.Shingled ? "ashlar" : sea ? "stucco" : "brick");
                if (Near)
                {
                    if (farm)
                    {
                        // Battens over the joints of the boards.
                        for (float x = -h + 0.4f; x < wingX - 0.1f; x += 0.4f) { WallBox(C.W, 0, 0, x - 0.022f, x + 0.022f, deck + 0.05f, 0.85f, 0, 0.022f); WallBox(C.W, 0, 0, x - 0.022f, x + 0.022f, 2.95f, 3.8f, 0, 0.022f); WallBox(C.W, 0, 0, x - 0.022f, x + 0.022f, 5.75f, eave, 0, 0.022f); }
                        for (float z = 0.3f; z < d; z += 0.4f) WallBox(C.W, 2, -h, z - 0.022f, z + 0.022f, deck + 0.05f, eave, 0, 0.02f);
                        for (float x = wingX + 0.3f; x < gx; x += 0.4f) WallBox(C.W, 0, set, x - 0.022f, x + 0.022f, 3.85f, 4.05f, 0, 0.022f);
                        for (float x = gx + 0.3f; x < h; x += 0.4f) WallBox(C.W, 0, gz, x - 0.022f, x + 0.022f, 2.45f, gy, 0, 0.022f);
                    }
                    if (stone) for (float y = 0.5f; y < eave - 0.3f; y += 0.62f) foreach (float x in new[] { -h, wingX }) { int e = x < wingX ? 1 : -1; float l = Mathf.RoundToInt(y / 0.62f) % 2 == 0 ? 0.5f : 0.32f; WallBox(Surf.Get("concrete", C.Trim), 0, 0, Mathf.Min(x, x + e * l), Mathf.Max(x, x + e * l), y, y + 0.34f, 0, 0.035f); }
                    if (!sea) { Rocker(Mathf.Lerp(wingX, gx, 0.2f), deck, set - 0.8f, 175, farm ? "#23262A" : "#F2EEE4"); Pot(door + 1.0f, deck, set - 0.3f); Pot(door - 1.0f, deck, set - 0.3f); }
                    else { Pot(wingX + 0.55f, deck, 0.8f, 1.2f); Pot(gx - 0.5f, deck, 0.8f, 1.2f); }
                    Downpipe(-h + 0.1f, -0.06f, 6); Downpipe(gx - 0.1f, set - 0.06f, 6); Service(h, d * 0.3f, 3);
                }
                Bed(-h, wingX, -0.95f, -0.08f);
                return 0;
            }

            void Bit2(Material m, float x, float y, float z, float sx, float sy, float sz) { if (Near) { Bit(m, x, y, z, sx, sy, sz); Bit(Pt("#E9DDC2", 0.7f), x, y - 0.01f, z - 0.02f, sx * 0.75f, sy * 0.6f, sz); } else if (Glow != null) Glow.Box(Shapes.Glow(Shapes.Hex("#FFD9A0")), P(x, y - 0.01f, z - 0.03f), new Vector3(sx * 0.8f, sy * 0.62f, sz), R, Vector2.one * 0.5f, true, true); }

            /// Red brick, five windows wide, white columns two floors high.
            float Georgian(float w, float d)
            {
                const float deck = 0.6f, eave = 6.5f, deep = 1.9f; float h = w / 2; var pale = Surf.Get("concrete", C.Trim); var slab = Surf.Get("slabs", "#B9B0A2");
                Foot(-h, h, 0, d, deck - 0.09f); Walls(C.W, -h, h, 0, d, deck, eave); Hip(-h, h, 0, d, eave, 2.6f, 0.42f);
                if (!Near) { for (int s = 0; s < 4; s++) { float c = s == 0 ? 0 : s == 1 ? d : s == 2 ? -h : h, u0 = s < 2 ? -h : 0, u1 = s < 2 ? h : d; WallBox(pale, s, c, u0, u1, 3.45f, 3.65f, 0, 0.05f); WallBox(C.T, s, c, u0 - 0.1f, u1 + 0.1f, eave - 0.34f, eave, 0, 0.16f); } }
                else
                {
                    for (float x = -h; x < h; x += 0.24f) Bit(C.T, x, eave - 0.12f, -0.22f, 0.11f, 0.12f, 0.12f);
                    for (float y = 0.75f; y < eave - 0.5f; y += 0.42f) foreach (int e in new[] { -1, 1 }) { float l = Mathf.RoundToInt(y / 0.42f) % 2 == 0 ? 0.48f : 0.3f; WallBox(pale, 0, 0, e < 0 ? -h - 0.03f : h - l, e < 0 ? -h + l : h + 0.03f, y, y + 0.36f, 0, 0.045f); }
                }
                for (int i = -2; i <= 2; i++) { float x = i * w * 0.195f; Window(0, 0, x, 4.3f, 1.0f, 1.6f, Trimmed.Stone, 3, 4); if (i != 0) Window(0, 0, x, 1.2f, 1.0f, 1.85f, Trimmed.Stone, 3, 4); }
                float pw = w * 0.2f;
                if (!Near) { Box(C.B, -pw, pw, 0, deck - 0.08f, -deep, 0, false); Box(slab, -pw - 0.06f, pw + 0.06f, deck - 0.08f, deck, -deep - 0.06f, 0, true, true); Box(C.T, -pw, pw, 5.75f, 6.25f, -deep, 0, true, true); }
                foreach (float x in new[] { -pw + 0.24f, -pw * 0.36f, pw * 0.36f, pw - 0.24f }) if (!Near) { Box(C.T, x - 0.27f, x + 0.27f, deck, deck + 0.14f, -deep + 0.02f, -deep + 0.56f); Cyl(C.T, x, deck + 0.14f, -deep + 0.29f, 0.21f, 4.8f, 18, 0.17f); Box(C.T, x - 0.26f, x + 0.26f, 5.53f, 5.75f, -deep + 0.03f, -deep + 0.55f, true, true); }
                Gable(-pw, pw, -deep, 2, 6.25f, 1.15f, false, 0.18f, 0.2f, C.T, true, false); Door(0, deck, 0, true, true, 1, 1.15f); Steps(0, deck, -deep - 0.06f, pw * 1.7f, slab);
                foreach (float x in new[] { -w * 0.28f, w * 0.28f }) Dormer(x, 0.9f, eave + 1.0f, 1.35f, 1.3f, 2.9f, false, C.T, 0.8f);
                SidesAndBack(h, 0, d, new[] { 1.2f, 4.3f }, Trimmed.Stone, d * 0.5f); foreach (int e in new[] { -1, 1 }) Chimney(e * (h - 0.4f), d * 0.5f, 0.6f, 1.3f, eave, 10.4f, C.WallHex);
                foreach (int e in new[] { -1, 1 }) { Pot(e * 0.95f, deck, -0.4f, 1.3f); Bed(e < 0 ? -h : pw + 0.2f, e < 0 ? -pw - 0.2f : h, -1.0f, -0.08f); }
                return deep;
            }

            // ---------- The Flats ----------

            /// Two narrow brick row houses under one worn cornice, with stoops down to the sidewalk.
            float BrickRow(float w, float d)
            {
                const float deck = 0.85f; int floors = 2; float h = w / 2, top = deck + floors * 3.1f + 0.35f; var pale = Surf.Get("concrete", "#8F877A"); var tar = Surf.Get("gravel", "#5A554E");
                if (!Near)
                {
                    Walls(C.W, -h, h, 0, d, 0, top); Box(pale, -h - 0.03f, h + 0.03f, 0, deck - 0.1f, -0.04f, 0.1f); Box(pale, -h - 0.05f, h + 0.05f, deck - 0.1f, deck, -0.07f, 0.1f);
                    Flat(tar, new Vector3(-h, top - 0.25f, 0), new Vector3(-h, top - 0.25f, d), new Vector3(h, top - 0.25f, d), new Vector3(h, top - 0.25f, 0), Vector3.up);
                    Box(C.W, -h, h, top - 0.02f, top + 0.35f, 0, 0.25f); Box(C.W, -h, -h + 0.25f, top - 0.02f, top + 0.2f, 0, d); Box(C.W, h - 0.25f, h, top - 0.02f, top + 0.2f, 0, d); Box(C.W, -h, h, top - 0.02f, top + 0.1f, d - 0.25f, d);
                    Box(C.T, -h - 0.05f, h + 0.05f, top - 0.32f, top - 0.2f, -0.12f, 0, true, true); Box(C.T, -h - 0.08f, h + 0.08f, top + 0.1f, top + 0.3f, -0.34f, 0, true, true); Box(C.T, -h - 0.1f, h + 0.1f, top + 0.3f, top + 0.38f, -0.42f, 0.27f, true, true);
                    Box(Pt("#4A453E", 0.2f), -0.05f, 0.05f, 0, top - 0.35f, -0.05f, 0);
                }
                else for (float x = -h + 0.12f; x < h; x += 0.46f) { if ((Seed + (int)(x * 7)) % 11 == 0) continue; Bit(C.T, x, top - 0.05f, -0.17f, 0.11f, 0.3f, 0.3f); }
                for (int u = 0; u < 2; u++)
                {
                    var q = At(u == 0 ? -h / 2 : h / 2, 0, 0); q.Seed = Seed * 3 + u; float door = -h / 2 + 0.95f; bool shut = q.Pick(3) == 0;
                    if (shut) { q.Boarded(0, 0, door, deck + 0.02f, 0.95f, 2.1f); } else q.Door(door, deck, 0);
                    q.Window(0, 0, h * 0.2f, deck + 0.75f, 1.05f, 1.7f, Trimmed.Stone, 1, 2);
                    foreach (float x in new[] { door + 0.1f, h * 0.2f + 0.1f }) q.Window(0, 0, x, deck + 3.85f, 1.0f, 1.65f, Trimmed.Stone, 1, 2);
                    if (!Near) q.Box(Pt("#1D1F20", 0.7f), h * 0.2f - 0.45f, h * 0.2f + 0.45f, 0.18f, 0.58f, -0.06f, -0.03f);
                    // The stoop and its iron rails, bent a little.
                    var step = Surf.Get("concrete", "#857D71"); if (!Near) q.Box(step, door - 0.72f, door + 0.72f, 0, deck, -0.55f, 0); q.Steps(door, deck, -0.55f, 1.44f, step);
                    if (Near) { var iron = Pt("#3B302A", 0.25f); foreach (int e in new[] { -1, 1 }) { float x = door + e * 0.66f; q.Bar(iron, new Vector3(x, deck + 0.85f, 0), new Vector3(x, deck + 0.85f, -0.5f), 0.035f, 0.035f); q.Bar(iron, new Vector3(x, deck + 0.85f, -0.5f), new Vector3(x + 0.03f * e, 0.95f, -1.6f), 0.035f, 0.035f); for (int i = 0; i < 6; i++) { float t = i / 5f, z = Mathf.Lerp(-0.1f, -1.6f, t), f = z > -0.55f ? deck : Mathf.Lerp(deck, 0, (-z - 0.55f) / 1.05f); q.Bit(iron, x, f + 0.42f, z, 0.02f, 0.86f, 0.02f); } } }
                    foreach (float z in new[] { d * 0.3f, d * 0.7f }) foreach (float y in new[] { deck + 0.8f, deck + 3.9f }) q.Window(1, d, 0, y, 1.0f, 1.5f, Trimmed.Stone, 1, 2);
                }
                foreach (int side in new[] { 2, 3 }) { float c = side == 2 ? -h : h; Window(side, c, d * 0.62f, deck + 3.9f, 0.9f, 1.4f, Trimmed.Stone, 1, 2); Window(side, c, d * 0.3f, deck + 3.9f, 0.9f, 1.4f, Trimmed.Stone, 1, 2); }
                Tag(2 + Pick(2, 5), Pick(2, 5) == 0 ? -h : h, d * 0.42f, 1.55f);
                if (Near) { Dish(-h * 0.5f, top + 0.3f, 0.6f); Stains(0, 0, -h, h, top - 0.35f); Service(h, d * 0.55f, 3); }
                if (!Near) { Chimney(h * 0.1f, d * 0.6f, 0.9f, 0.6f, top - 0.3f, top + 1.3f, C.WallHex); }
                return 0;
            }

            /// A tired two-floor frame house: patched roof, leaning porch, somebody's couch.
            float Frame(float w, float d)
            {
                const float deck = 0.5f, eave = 5.7f, deep = 1.7f; float h = w / 2;
                Foot(-h, h, 0, d, deck - 0.09f); Walls(C.W, -h, h, 0, d, deck, eave); Gable(-h, h, 0, d, eave, 2.6f, false, 0.35f, 0.3f);
                // The porch has settled at one end.
                var q = At(0, 0, 0); q.R = R * Quaternion.Euler(0, 0, M * (1.2f + Pick(3) * 0.5f)); q.Porch(-h, h, deep, deck, 2.75f, Pick(2) == 0 ? Posts.Square : Posts.Iron, 3, -h * 0.4f, 0, Pick(3) != 0); q.Lean(-h, h, -deep, 0, 2.99f, 3.5f);
                Door(-h * 0.4f, deck, 0); Window(0, 0, h * 0.45f, 1.15f, 1.5f, 1.45f, Trimmed.Plain, 2, 2);
                foreach (float x in new[] { -h * 0.5f, h * 0.5f }) Window(0, 0, x, 3.85f, 0.95f, 1.4f); Window(0, 0, 0, eave + 0.6f, 0.75f, 0.9f);
                SidesAndBack(h, 0, d, new[] { 1.15f, 3.85f });
                float slope = 2.6f / h;
                if (!Near)
                {
                    // A blue tarp over the leak, held down with boards, and bare patches.
                    int e = Pick(2) == 0 ? -1 : 1; Vector3 On1(float t, float z, float up) => new Vector3(e * h * (1 - t), eave + t * h * slope + 0.17f + up, z);
                    var tarp = Pt("#2F6FB5", 0.4f); float z0 = d * 0.3f, z1 = d * 0.68f;
                    Flat(tarp, On1(0.15f, z0, 0.04f), On1(0.8f, z0 + 0.2f, 0.04f), On1(0.8f, z1, 0.04f), On1(0.15f, z1 - 0.15f, 0.04f), new Vector3(e * slope, 1, 0));
                    foreach (float z in new[] { z0 + 0.15f, z1 - 0.2f }) Bar(Surf.Get("timber", "#8A6B48"), On1(0.12f, z, 0.08f), On1(0.82f, z, 0.08f), 0.09f, 0.04f);
                    Flat(Pt("#2E2B28", 0.05f), On1(0.5f, 0.6f, 0.012f), On1(0.72f, 0.6f, 0.012f), On1(0.72f, 1.5f, 0.012f), On1(0.5f, 1.4f, 0.012f), new Vector3(e * slope, 1, 0));
                }
                Tag(2 + Pick(2), Pick(2) == 0 ? -h : h, d * 0.72f, 1.3f);
                if (Near) { Couch(h * 0.35f, deck + 0.02f, -0.6f, 180); Stains(0, 0, -h, h, eave); Dish(h * 0.7f, eave + 0.45f, 0.2f); }
                return deep;
            }

            /// Rain streaks and grime from the eaves down.
            void Stains(int side, float c, float u0, float u1, float top)
            {
                if (FootShade == null) return;
                for (float u = u0 + 0.3f; u < u1 - 0.3f; u += 0.55f + Pick(4, (int)(u * 9)) * 0.22f)
                {
                    float wide = 0.16f + Pick(4, (int)(u * 5)) * 0.09f, len = 0.8f + Pick(5, (int)(u * 7)) * 0.4f;
                    Vector3 a = On(side, c, u, top - len, 0.012f), b = On(side, c, u, top, 0.012f), e = On(side, c, u + wide, top, 0.012f), f = On(side, c, u + wide, top - len, 0.012f);
                    a = P(a.x, a.y, a.z); b = P(b.x, b.y, b.z); e = P(e.x, e.y, e.z); f = P(f.x, f.y, f.z); if (M < 0 && side < 2) { var t = a; a = f; f = t; t = b; b = e; e = t; }
                    K.Quad(FootShade, a, b, e, f, Vector2.up, Vector2.zero, Vector2.zero, Vector2.up);
                }
            }

            static readonly string[] Tags = { "KRUX", "NOVA 9", "FLTS", "ZEKE", "RIOT", "SOLO", "9TH ST", "DUSK" };
            static readonly string[] TagColors = { "#D9527A", "#45B6A8", "#E6A43A", "#5E7FD6", "#D8D3C8", "#7FB04A" };

            /// Spray paint: a fat outline with the color laid over it.
            void Tag(int side, float c, float u, float y)
            {
                if (!Near || Holder == null) return;
                var at = On(side, c, u, y, 0.02f); var look = Quaternion.LookRotation(-D(OutOf(side).x, 0, OutOf(side).z)); string t = Tags[Pick(Tags.Length, 3)]; float turn = Pick(9, 4) - 4;
                var g = new GameObject("Spray paint").transform; g.SetParent(Holder, false); g.SetPositionAndRotation(P(at.x, at.y, at.z), look * Quaternion.Euler(0, 0, turn));
                var edge = Letters(g, Vector3.zero, t, Shapes.Hex(TagColors[Pick(TagColors.Length, 8)]), 2.5f, 0.95f).gameObject.AddComponent<UnityEngine.UI.Outline>();
                edge.effectColor = Shapes.Hex("#1B1A1E"); edge.effectDistance = Vector2.one * 8 / edge.transform.localScale.x; edge.useGraphicAlpha = false;
            }

            void Dish(float x, float y, float z)
            {
                var m = Pt("#B9BBB8", 0.35f); Tube(m, new Vector3(x, y - 0.3f, z), new Vector3(x, y + 0.45f, z), 0.025f, 6); var q = At(x, y + 0.5f, z, 30); q.R = q.R * Quaternion.Euler(-60, 0, 0); q.Dome(m, 0, 0, 0, 0.3f, -0.09f, 14, 3); q.Dome(m, 0, 0.001f, 0, 0.3f, -0.08f, 14, 3); q.Tube(m, Vector3.zero, new Vector3(0, 0.35f, 0.1f), 0.012f, 5);
            }

            void Couch(float x, float y, float z, float yaw)
            {
                var q = At(x, y, z, yaw); var cloth = Surf.Get("weave", Pick(2) == 0 ? "#6E5A45" : "#5B6B58"); var dark = Surf.Get("weave", "#4A3E33");
                q.Bit(cloth, 0, 0.24f, 0, 1.8f, 0.3f, 0.75f); q.Bit(cloth, 0, 0.58f, 0.32f, 1.8f, 0.55f, 0.2f, 0, -6); foreach (int e in new[] { -1, 1 }) { q.Bit(cloth, e * 0.86f, 0.42f, 0, 0.18f, 0.46f, 0.78f); q.Bit(dark, e * 0.38f, 0.43f, -0.05f, 0.72f, 0.13f, 0.6f, e * 3, 0, e * 2); }
            }

            // ---------- Yards ----------

            /// What a family keeps out back. x0..x1 by z0..z1, fenced round on three sides.
            public void Backyard(float x0, float x1, float z0, float z1, int what, bool fence = true)
            {
                if (fence) { Fence(x0, z1, x1, z1, true); Fence(x0, z0, x0, z1, true); Fence(x1, z0, x1, z1, true); }
                float cx = (x0 + x1) / 2, cz = (z0 + z1) / 2; var wood = Surf.Get("timber", "#A37A4E"); var steel = Pt("#A9AFB4", 0.65f); var dark = Pt("#2B2D30", 0.45f);
                // A patio with a table, an umbrella and the grill.
                Path(cx - 1.9f, cx + 1.9f, z0 + 0.1f, z0 + 2.7f, "slabs", "#B4AA9C");
                if (Near)
                {
                    float tx = cx - 0.7f, tz = z0 + 1.5f; string[] canvas = { "#B5432E", "#2F6F8F", "#4F7A52", "#D9A441" };
                    Cyl(wood, tx, 0.7f, tz, 0.55f, 0.045f, 18); Tube(dark, new Vector3(tx, 0, tz), new Vector3(tx, 2.45f, tz), 0.025f, 8);
                    var cl = Surf.Get("weave", canvas[Pick(4)]); for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4, b = a + Mathf.PI / 4; var o = new Vector3(tx, 2.5f, tz); var p0 = new Vector3(tx + Mathf.Cos(a) * 1.25f, 2.02f, tz + Mathf.Sin(a) * 1.25f); var p1 = new Vector3(tx + Mathf.Cos(b) * 1.25f, 2.02f, tz + Mathf.Sin(b) * 1.25f); Tri(cl, o, p0, p1, Vector3.up); Tri(cl, o, p0, p1, Vector3.down); }
                    for (int i = 0; i < 3; i++) { var q = At(tx, 0, tz, i * 120 + 20); q.Bit(wood, 0, 0.43f, -0.95f, 0.45f, 0.04f, 0.45f); q.Bit(wood, 0, 0.72f, -1.16f, 0.45f, 0.5f, 0.04f, 0, -8); foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) q.Bit(dark, e * 0.19f, 0.21f, -0.95f + f * 0.19f, 0.035f, 0.42f, 0.035f); }
                    float gx = cx + 1.35f, gz = z0 + 0.7f; Bit(dark, gx, 0.62f, gz, 0.75f, 0.16f, 0.5f); Tube(dark, new Vector3(gx - 0.36f, 0.76f, gz), new Vector3(gx + 0.36f, 0.76f, gz), 0.24f, 14); Bit(steel, gx, 0.86f, gz + 0.26f, 0.5f, 0.03f, 0.03f); Bit(wood, gx + 0.55f, 0.7f, gz, 0.32f, 0.03f, 0.42f); foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) Bit(steel, gx + e * 0.32f, 0.28f, gz + f * 0.2f, 0.035f, 0.55f, 0.035f);
                }
                switch (what < 0 ? -1 : what % 6)
                {
                    case 0:     // a swing set
                        if (!Near) break;
                        foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) Tube(Pt("#3F7A5C", 0.5f), new Vector3(cx + e * 1.45f, 0, z1 - 2.2f + f * 0.85f), new Vector3(cx + e * 1.3f, 2.15f, z1 - 2.2f), 0.04f, 7);
                        Tube(Pt("#3F7A5C", 0.5f), new Vector3(cx - 1.35f, 2.15f, z1 - 2.2f), new Vector3(cx + 1.35f, 2.15f, z1 - 2.2f), 0.045f, 8);
                        foreach (int e in new[] { -1, 1 }) { float sw = e * 0.12f; Bit(Pt("#C8452F", 0.4f), cx + e * 0.6f, 0.5f, z1 - 2.2f + sw, 0.46f, 0.035f, 0.18f); foreach (int f in new[] { -1, 1 }) Tube(steel, new Vector3(cx + e * 0.6f + f * 0.21f, 0.5f, z1 - 2.2f + sw), new Vector3(cx + e * 0.6f + f * 0.21f, 2.15f, z1 - 2.2f), 0.01f, 4); }
                        break;
                    case 1:     // vegetable beds
                        foreach (float dx in new[] { -1.4f, 1.4f }) { if (!Near) { Box(Surf.Get("timber", "#7A5A3C"), cx + dx - 0.85f, cx + dx + 0.85f, 0, 0.3f, z1 - 3.3f, z1 - 1.2f); Box(Surf.Get("dirt", "#4E3826"), cx + dx - 0.78f, cx + dx + 0.78f, 0.3f, 0.32f, z1 - 3.22f, z1 - 1.28f); } else for (int i = 0; i < 6; i++) Plant(i % 2 == 0 ? "Plant_1" : "Plant_7", cx + dx - 0.4f + i % 2 * 0.8f, z1 - 2.9f + i / 2 * 0.65f, 0.55f, 0.5f, 0.3f); }
                        break;
                    case 2:     // a shed
                    {
                        float sx = x1 - 1.6f, sz = z1 - 1.5f; if (Near) { Bit(dark, sx + 0.3f, 1.0f, sz - 1.03f, 0.05f, 0.12f, 0.04f); break; }
                        var keep = C.W; Box(keep, sx - 1.15f, sx + 1.15f, 0, 1.95f, sz - 1, sz + 1); Box(C.T, sx - 0.5f, sx + 0.5f, 0.1f, 1.8f, sz - 1.04f, sz - 1); Gable(sx - 1.15f, sx + 1.15f, sz - 1, sz + 1, 1.95f, 0.75f, true, 0.18f, 0.15f, keep);
                        break;
                    }
                    case 3:     // a trampoline
                        if (!Near) break;
                        Cyl(dark, cx, 0.72f, z1 - 2.4f, 1.35f, 0.02f, 22); K.Ring(Pt("#2D5DA8", 0.35f), P(cx, 0.68f, z1 - 2.4f), 1.5f, 0.08f, 22); K.Ring(Pt("#2D5DA8", 0.35f), P(cx, 0.68f, z1 - 2.4f), 1.36f, 0.08f, 22, 0, 360, true);
                        for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3; Tube(steel, new Vector3(cx + Mathf.Cos(a) * 1.45f, 0, z1 - 2.4f + Mathf.Sin(a) * 1.45f), new Vector3(cx + Mathf.Cos(a) * 1.45f, 0.72f, z1 - 2.4f + Mathf.Sin(a) * 1.45f), 0.025f, 6); }
                        break;
                    case 4:     // washing on the line
                        if (!Near) break;
                        foreach (int e in new[] { -1, 1 }) { Tube(steel, new Vector3(cx + e * 2.4f, 0, z1 - 2), new Vector3(cx + e * 2.4f, 1.95f, z1 - 2), 0.035f, 7); Bit(steel, cx + e * 2.4f, 1.92f, z1 - 2, 0.05f, 0.05f, 1.1f); }
                        string[] wash = { "#F2EEE4", "#7FA3C4", "#D98A7A", "#EAD9A8", "#8FB08A" };
                        foreach (float dz in new[] { -0.45f, 0.45f }) { Tube(Pt("#E6E2D8", 0.2f), new Vector3(cx - 2.4f, 1.93f, z1 - 2 + dz), new Vector3(cx + 2.4f, 1.93f, z1 - 2 + dz), 0.007f, 4); for (int i = 0; i < 5; i++) { float ww = 0.4f + Pick(3, i) * 0.17f, hh = 0.55f + Pick(4, i + 3) * 0.14f; Bit(Surf.Get("weave", wash[(i + Seed) % 5]), cx - 1.8f + i * 0.88f, 1.92f - hh / 2, z1 - 2 + dz, ww, hh, 0.012f, 0, (i % 3 - 1) * 5); } }
                        break;
                    case 5:     // a fire pit with chairs round it
                        if (!Near) { K.Ring(Surf.Get("ashlar", "#8D8578"), P(cx, 0, z1 - 2.4f), 0.62f, 0.38f, 16); K.Ring(Surf.Get("ashlar", "#6D665B"), P(cx, 0, z1 - 2.4f), 0.45f, 0.38f, 16, 0, 360, true); break; }
                        K.Disc(Pt("#1D1A18", 0.05f), P(cx, 0.12f, z1 - 2.4f), 0.45f, 16); for (int i = 0; i < 3; i++) { var q = At(cx, 0.24f, z1 - 2.4f, i * 60); q.Tube(Surf.Get("timber", "#4A3322"), new Vector3(-0.32f, 0, 0), new Vector3(0.32f, 0.06f, 0.05f), 0.05f, 7); }
                        for (int i = 0; i < 4; i++) { float a = (i * 80 + 30) * Mathf.Deg2Rad; Rocker(cx + Mathf.Sin(a) * 1.5f, 0, z1 - 2.4f + Mathf.Cos(a) * 1.5f, i * 80 + 30, i % 2 == 0 ? "#3E6E8E" : "#C98B3A"); }
                        break;
                }
            }

            /// A pool with stone round it, loungers and an umbrella.
            public void Pool(float x0, float x1, float z0, float z1)
            {
                if (!Near)
                {
                    Path(x0 - 1.1f, x1 + 1.1f, z0 - 1.1f, z1 + 1.1f, "slabs", "#C9BFAE"); var coping = Surf.Get("concrete", "#DAD3C5");
                    Box(coping, x0 - 0.3f, x1 + 0.3f, 0.03f, 0.13f, z0 - 0.3f, z0); Box(coping, x0 - 0.3f, x1 + 0.3f, 0.03f, 0.13f, z1, z1 + 0.3f); Box(coping, x0 - 0.3f, x0, 0.03f, 0.13f, z0, z1); Box(coping, x1, x1 + 0.3f, 0.03f, 0.13f, z0, z1);
                    Box(Surf.Water("#2FA8C4", 0.9f), x0, x1, 0.04f, 0.075f, z0, z1); return;
                }
                var steel = Pt("#D5DCE2", 0.85f); foreach (float dz in new[] { -0.25f, 0.25f }) { Tube(steel, new Vector3(x1 + 0.25f, 0.1f, (z0 + z1) / 2 + dz), new Vector3(x1 + 0.1f, 0.85f, (z0 + z1) / 2 + dz), 0.022f, 7); Tube(steel, new Vector3(x1 + 0.1f, 0.85f, (z0 + z1) / 2 + dz), new Vector3(x1 - 0.18f, 0.05f, (z0 + z1) / 2 + dz), 0.022f, 7); }
                foreach (int e in new[] { -1, 1 })
                {
                    var q = At((x0 + x1) / 2 + e * 0.85f, 0, z0 - 0.75f, 90 * 0); var pad = Surf.Get("weave", "#EDE7DA"); var frame = Surf.Get("timber", "#A37A4E");
                    q.Bit(frame, 0, 0.26f, 0, 0.66f, 0.06f, 1.1f); q.Bit(pad, 0, 0.32f, 0, 0.6f, 0.08f, 1.05f); q.Bit(pad, 0, 0.5f, -0.68f, 0.6f, 0.08f, 0.6f, 0, 40); foreach (int f in new[] { -1, 1 }) foreach (int g in new[] { -1, 1 }) q.Bit(frame, f * 0.28f, 0.12f, g * 0.45f, 0.05f, 0.24f, 0.05f);
                }
            }

            /// A hoop over the driveway.
            public void Hoop(float x, float z)
            {
                if (!Near) return;
                var steel = Pt("#4A4F55", 0.5f); Tube(steel, new Vector3(x, 0, z), new Vector3(x, 3.0f, z), 0.05f, 8); Tube(steel, new Vector3(x, 3.0f, z), new Vector3(x, 3.2f, z - 0.55f), 0.04f, 8);
                Bit(Pt("#EDEFF0", 0.5f), x, 3.35f, z - 0.62f, 1.15f, 0.75f, 0.03f); foreach (var (bx, by, sx, sy) in new[] { (0f, 3.07f, 0.45f, 0.03f), (0f, 3.4f, 0.45f, 0.03f), (-0.22f, 3.24f, 0.03f, 0.35f), (0.22f, 3.24f, 0.03f, 0.35f) }) Bit(Pt("#C8322E", 0.4f), x + bx, by, z - 0.64f, sx, sy, 0.01f);
                K.Ring(Pt("#D9582E", 0.5f), P(x, 3.03f, z - 0.88f), 0.23f, 0.025f, 16); K.Ring(Pt("#D9582E", 0.5f), P(x, 3.03f, z - 0.88f), 0.222f, 0.025f, 16, 0, 360, true);
                for (int i = 0; i < 10; i++) { float a = i * Mathf.PI / 5, b = a + Mathf.PI / 5; Tube(Pt("#F2F0EA", 0.1f), new Vector3(x + Mathf.Cos(a) * 0.225f, 3.03f, z - 0.88f + Mathf.Sin(a) * 0.225f), new Vector3(x + Mathf.Cos(b) * 0.13f, 2.62f, z - 0.88f + Mathf.Sin(b) * 0.13f), 0.006f, 3); }
            }
        }
    }
}

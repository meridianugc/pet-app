using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The three neighborhoods, house by house: who lives on which lot, what color they painted it and
    /// what they keep out back. Maple Lane, Willow Heights (with the villa) and the Flats.
    public partial class Town
    {
        // ---------- Paint ----------

        static readonly Dictionary<string, HousePaint> paints = new Dictionary<string, HousePaint>();

        static HousePaint PaintOf(string key, System.Func<HousePaint> make) { if (!paints.TryGetValue(key, out var p)) paints[key] = p = make(); return p; }

        /// Colors for a house on Maple Lane that suit its kind.
        static HousePaint MaplePaint(HouseKind kind, int i) => PaintOf("maple " + kind + i % 4, () =>
        {
            T Of<T>(params T[] all) => all[i % all.Length];
            switch (kind)
            {
                case HouseKind.Craftsman: return new HousePaint { WallHex = Of("#6F7F62", "#4F6675", "#8C6A4A", "#A8573F"), Trim = "#EFE8D8", Accent = Of("#A08A5E", "#8FA0A6", "#C9B48A", "#6E4A38"), Roof = "#4B443D", Door = Of("#8A3B2A", "#C58A34", "#3E5A4A", "#2F3F4F"), Base = "#8A6A58", Across = 1, Up = 2, Sash = "#EFE8D8", Porch = "#7D7264" };
                case HouseKind.Victorian: return new HousePaint { WallHex = Of("#8FA7B5", "#C98F86", "#8D7FA6", "#D9BE7A"), Trim = "#F6F2E8", Accent = Of("#5F7F92", "#A65F5C", "#67598A", "#B07F45"), Roof = "#46454A", Door = Of("#7A2F3C", "#355E57", "#B9782E", "#3B4E78"), Base = "#8E5A48", Across = 1, Up = 2, Porch = "#8F8A84" };
                case HouseKind.Colonial: return new HousePaint { Wall = i % 4 == 2 ? "brick" : "siding", WallHex = Of("#EFEBE0", "#C9CFC6", "#8E4B3B", "#E3D3A6"), Trim = "#F6F3EA", Roof = "#3F4145", Door = Of("#9A2B2B", "#23364A", "#1F2A24", "#5B2C3A"), Shutter = Of("#24303A", "#2F4A3C", "#1F2326", "#3E4F62"), Base = "#94867A", BaseSet = "concrete", Across = 3, Up = 4 };
                case HouseKind.Foursquare: return new HousePaint { WallHex = Of("#B9A77E", "#7F9490", "#A9786A", "#D4D0C2"), Trim = "#F1ECDF", Roof = "#514840", Door = Of("#46603F", "#7C3328", "#2C3E50", "#A0662E"), Base = "#8C7B6C", Across = 1, Up = 2, Porch = "#857A6C" };
                case HouseKind.Cape: return new HousePaint { Wall = i % 2 == 0 ? "shingle" : "siding", WallHex = Of("#A79C8A", "#F0ECE2", "#8D9896", "#E6D9B8"), Trim = "#F7F4EC", Roof = Of("#5A5550", "#4A4D52", "#5A5550", "#6B5A4C"), Door = Of("#2E6E7E", "#C24B3A", "#D9A441", "#3E5F48"), Shutter = Of("#2E4A5C", "#2C3338", "#3F5F54", "#6A3A34"), Base = "#9A9084", BaseSet = "concrete", Across = 3, Up = 4 };
                default: return new HousePaint { Wall = "brick", WallHex = Of("#8B5140", "#9A6B52", "#7C4A3E", "#A07A5E"), Trim = "#5A4232", Accent = Of("#EBDFC4", "#E6D6B0", "#F0E8D6", "#DDCDB0"), Roof = "#5C4A3E", Door = Of("#5B3A26", "#3F4A2E", "#6A2F28", "#4A3A5A"), Base = "#7A6A5C", Sash = "#4A3A2C", Across = 4, Up = 5 };
            }
        });

        static HousePaint WillowPaint(HouseKind kind, int i) => PaintOf("willow " + kind + i % 3, () =>
        {
            T Of<T>(params T[] all) => all[i % all.Length];
            switch (kind)
            {
                case HouseKind.Farmhouse: return new HousePaint { Wall = "plaster", WallHex = Of("#EEEAE0", "#D9DCD6", "#49535A"), Trim = Of("#F4F1EA", "#F4F1EA", "#E9E4D8"), Roof = "#35383B", Door = Of("#8A5A34", "#23262A", "#B5793E"), Base = "#8F887C", BaseSet = "ashlar", Sash = "#1F2225", Across = 2, Up = 2, Porch = "#8F7A5E" };
                case HouseKind.Georgian: return new HousePaint { Wall = "brick", WallHex = Of("#8F4C3C", "#7E4437", "#A2624C"), Trim = "#F1EDE3", Roof = "#4A4E54", RoofSet = "slabs", Door = Of("#1E2B26", "#6B1F2A", "#1E2E45"), Shutter = "#22282B", Base = "#B2A998", BaseSet = "ashlar", Across = 3, Up = 4 };
                case HouseKind.Shingled: return new HousePaint { Wall = "shingle", WallHex = Of("#A18E74", "#8B8C88", "#77706A"), Trim = "#F3F0E7", Accent = Of("#8E7B62", "#777A78", "#64605B"), Roof = "#55504A", Door = Of("#2F5563", "#8A3330", "#D0A04A"), Base = "#8D8474", BaseSet = "ashlar", Across = 3, Up = 3, Porch = "#8C8272" };
                case HouseKind.Stone: return new HousePaint { Wall = "ashlar", WallHex = Of("#C2B49A", "#ADA698", "#CDBFA6"), Trim = "#DDD3BF", Roof = "#4B5157", Door = Of("#5A3B26", "#2E3F38", "#4B2E2A"), Base = "#9C917D", BaseSet = "ashlar", Sash = "#3A3631", Across = 2, Up = 4, Porch = "#B1A794" };
                default: return new HousePaint { Wall = "stucco", WallHex = Of("#E8D3AC", "#F0E6D2", "#D9A982"), Trim = "#6B4A34", Roof = "#B5633F", RoofSet = "rooftile", Door = Of("#5A3520", "#2F5A5E", "#4A2D1E"), Base = "#C9B08A", BaseSet = "stucco", Sash = "#4A3426", Across = 2, Up = 3 };
            }
        });

        static HousePaint FlatsPaint(HouseKind kind, int i) => PaintOf("flats " + kind + i % 5, () =>
        {
            T Of<T>(params T[] all) => all[i % all.Length];
            if (kind == HouseKind.BrickRow) return new HousePaint { Wall = "brick", WallHex = Of("#6E4338", "#7A5646", "#5F4640", "#84513E", "#6A5A50"), Trim = Of("#8A8172", "#6B6A62", "#7A5E48", "#5F6B66", "#8C7F6A"), Roof = "#4A4640", Door = Of("#5E2F2A", "#3B4A50", "#4F5A3C", "#6B4A2E", "#38363A"), Sash = "#9A9284", Base = "#857D71", BaseSet = "concrete", Across = 1, Up = 2, Worn = true };
            return new HousePaint { WallHex = Of("#8E8C7E", "#7F8A86", "#9A8468", "#8A7470", "#A39A84"), Trim = Of("#A8A294", "#8F8C80", "#B0A48C", "#9A9488", "#7E7868"), Roof = "#55504A", Door = Of("#6B3A2E", "#4A5A5E", "#5A5038", "#3E3A40", "#7A5A34"), Sash = "#A8A294", Base = "#7A7268", BaseSet = "concrete", Porch = "#7A7062", Across = 2, Up = 2, Worn = true };
        });

        // ---------- What a lot has besides its house ----------

        void SolidOn(Plot p, float x0, float x1, float z0, float z1) { if (!p.Near) Solids.Add(p.Area(x0, x1, z0, z1)); }

        /// A fenced yard behind the house, and what you bump into in it.
        void YardOn(Plot p, float x0, float x1, float z0, float z1, int what, bool pool = false)
        {
            p.Backyard(x0, x1, z0, z1, pool ? -1 : what);
            foreach (var x in new[] { x0, x1 }) SolidOn(p, x - 0.08f, x + 0.08f, z0, z1); SolidOn(p, x0, x1, z1 - 0.08f, z1 + 0.08f);
            float cx = (x0 + x1) / 2;
            if (pool) { p.Pool(cx - 3.0f, cx + 3.0f, z1 - 3.7f, z1 - 1.3f); SolidOn(p, cx - 3.0f, cx + 3.0f, z1 - 3.7f, z1 - 1.3f); if (!p.Near) Map.Add((p.Area(cx - 3.0f, cx + 3.0f, z1 - 3.7f, z1 - 1.3f), MapWater, 3)); return; }
            switch (what % 6)
            {
                case 1: SolidOn(p, cx - 2.25f, cx - 0.55f, z1 - 3.3f, z1 - 1.2f); SolidOn(p, cx + 0.55f, cx + 2.25f, z1 - 3.3f, z1 - 1.2f); break;
                case 2: SolidOn(p, x1 - 2.75f, x1 - 0.45f, z1 - 2.5f, z1 - 0.5f); break;
                case 3: SolidOn(p, cx - 1.4f, cx + 1.4f, z1 - 3.8f, z1 - 1.0f); break;
                case 5: SolidOn(p, cx - 0.6f, cx + 0.6f, z1 - 3.0f, z1 - 1.8f); break;
            }
        }

        // ---------- Maple Lane ----------

        void MapleLane()
        {
            var north = new[] { HouseKind.Craftsman, HouseKind.Cape, HouseKind.Victorian, HouseKind.Foursquare, HouseKind.Colonial, HouseKind.Craftsman, HouseKind.Tudor, HouseKind.Victorian, HouseKind.Cape, HouseKind.Foursquare, HouseKind.Colonial, HouseKind.Craftsman };
            var south = new[] { HouseKind.Colonial, HouseKind.Foursquare, HouseKind.Victorian, HouseKind.Craftsman, HouseKind.Cape, HouseKind.Tudor, HouseKind.Foursquare, HouseKind.Colonial, HouseKind.Cape, HouseKind.Craftsman, HouseKind.Colonial, HouseKind.Tudor, HouseKind.Foursquare, HouseKind.Victorian, HouseKind.Craftsman };
            var nx = new[] { -39f, -30f, -21f, 34f, 43f, 52f, 61f, 70f, 79f, 88f, 97f, 105.5f };
            var sx = new[] { -36f, -26f, -14f, -5.5f, 3f, 11.5f, 20f, 28.5f, 50.2f, 58.85f, 67.5f, 76.15f, 84.8f, 93.45f, 102.1f };
            // In runs of neighbors, so a run hidden behind others is skipped whole.
            foreach (var (side, from, to) in new[] { (true, 0, 3), (true, 3, 8), (true, 8, 12), (false, 0, 2), (false, 2, 8), (false, 8, 12), (false, 12, 15) })
            {
                var xs = side ? nx : sx; var kinds = side ? north : south; float z = side ? -4.2f : -20f;
                var kit = new Kit { Chart = true }; var fronts = OpenFronts(Rect.MinMaxRect(xs[from] - 4.5f, side ? -7 : -34, xs[to - 1] + 4.5f, side ? 16 : -17));
                for (int i = from; i < to; i++) MapleLot(kit, fronts, V(xs[i], 0, z), side ? Vector3.back : Vector3.forward, kinds[i], i + (side ? 0 : 20), side ? 6.9f : 6.7f, side ? 9.2f : 9.4f, side ? 20f : 13.8f, side);
                CloseFronts(fronts, kit, side ? "Maple Lane north" : "Maple Lane south");
                // A tree by the walk between every other pair of houses.
                for (int i = from; i < to; i += side ? 2 : 1) if (i + 1 < to) Tree(V((xs[i] + xs[i + 1]) / 2, 0, side ? -6.2f : -18.3f), 2.4f, 5f);
            }
        }

        void MapleLot(Kit kit, CityFronts fronts, Vector3 at, Vector3 front, HouseKind kind, int n, float w, float d, float back, bool deepYard)
        {
            float h = w / 2;
            PutHouse(kit, fronts, at, front, kind, MaplePaint(kind, n / 2 + n), w, d, n, p =>
            {
                bool open = kind == HouseKind.Cape || kind == HouseKind.Colonial || kind == HouseKind.Tudor;
                float door = kind == HouseKind.Craftsman ? -h * 0.42f : kind == HouseKind.Victorian ? h - 1.15f : kind == HouseKind.Foursquare ? h * 0.45f : kind == HouseKind.Tudor ? 1.13f : 0;
                float steps = open ? 1.2f : 2.4f, walk = 2.8f;
                p.Path(door - 0.6f, door + 0.6f, -walk, -steps, n % 3 == 0 ? "brick" : "slabs", n % 3 == 0 ? "#94614E" : "#B7AEA0");
                if (kind == HouseKind.Cape || kind == HouseKind.Colonial) { p.Bed(-h, -1.35f, -0.95f, -0.08f); p.Bed(1.35f, h, -0.95f, -0.08f); }
                else if (!open) { if (door + h > 2) p.Bed(kind == HouseKind.Victorian ? -h + 2.4f : -h, door - 0.95f, -2.45f, -1.98f); if (h - door > 2) p.Bed(door + 0.95f, h, -2.45f, -1.98f); }
                if (kind == HouseKind.Cape)
                {
                    p.Fence(-h - 0.7f, -2.6f, door - 0.75f, -2.6f, false); p.Fence(door + 0.75f, -2.6f, h + 0.7f, -2.6f, false);
                    SolidOn(p, -h - 0.7f, door - 0.75f, -2.65f, -2.55f); SolidOn(p, door + 0.75f, h + 0.7f, -2.65f, -2.55f);
                }
                string[] tins = { "#3C6E9E", "#2B2D30", "#8A2F2A", "#4A6B4A", "#C9CDD0" };
                p.Mailbox(door + (door > 0 ? -1.0f : 1.0f), -2.62f, tins[p.Pick(5, 6)]);
            });
            fronts.Details.Add(k => YardOn(new Plot { K = k, Holder = fronts.Near.transform, O = at, R = Quaternion.LookRotation(-front), M = n % 2 == 0 ? 1 : -1, C = MaplePaint(kind, n / 2 + n), Seed = n, Near = true }, -h - 0.7f, h + 0.7f, d, back, n));
            YardOn(new Plot { K = kit, O = at, R = Quaternion.LookRotation(-front), M = n % 2 == 0 ? 1 : -1, C = MaplePaint(kind, n / 2 + n), Seed = n }, -h - 0.7f, h + 0.7f, d, back, n);
        }

        // ---------- Willow Heights ----------

        void WillowHouses()
        {
            var kinds = new[] { HouseKind.Farmhouse, HouseKind.Georgian, HouseKind.Shingled, HouseKind.Mediterranean, HouseKind.Stone };
            // Hillcrest Road, both sides.
            foreach (bool north in new[] { true, false })
            {
                var kit = new Kit { Chart = true }; var fronts = OpenFronts(Rect.MinMaxRect(46, north ? -155 : -184, 106, north ? -134.5f : -165));
                for (int i = 0; i < 5; i++)
                {
                    float x = 52 + i * 12; bool green = !north && (i == 2 || i == 3);       // Willow Green is behind these two
                    WillowLot(kit, fronts, V(x, 0, north ? -152 : -168.4f), north ? Vector3.back : Vector3.forward, kinds[(i + (north ? 0 : 3)) % 5], i + (north ? 0 : 5), 10.4f, green ? 9.4f : 10, green ? 0 : north ? 17.4f : 15.4f, north ? 2.9f : 3.3f);
                }
                CloseFronts(fronts, kit, north ? "Hillcrest north" : "Hillcrest south");
            }
            foreach (var x in new[] { 58f, 82f }) Tree(V(x, 0, -154.0f), 2.6f, 5.4f);
            foreach (var x in new[] { 58f, 70f, 94f }) Tree(V(x, 0, -166.1f), 2.4f, 5f);
            // Willow Circle: the north side by the green, and two big ones either side of the villa.
            {
                var kit = new Kit { Chart = true }; var fronts = OpenFronts(Rect.MinMaxRect(46, -201, 102, -185));
                WillowLot(kit, fronts, V(51.6f, 0, -197.9f), Vector3.back, HouseKind.Shingled, 11, 9.2f, 9.6f, 12.4f, 3);
                WillowLot(kit, fronts, V(62.2f, 0, -197.9f), Vector3.back, HouseKind.Farmhouse, 14, 9.2f, 9.6f, 12.4f, 3);
                WillowLot(kit, fronts, V(96, 0, -197.9f), Vector3.back, HouseKind.Georgian, 12, 10.4f, 9.6f, 12.4f, 3);
                CloseFronts(fronts, kit, "Willow Circle north");
                foreach (var x in new[] { 56.9f, 89.5f }) Tree(V(x, 0, -200.0f), 2.4f, 5f);
            }
            {
                var kit = new Kit { Chart = true }; var fronts = OpenFronts(Rect.MinMaxRect(45, -235, 105, -211));
                WillowLot(kit, fronts, V(52, 0, -214.3f), Vector3.forward, HouseKind.Mediterranean, 16, 12.4f, 11, 20, 3.2f);
                WillowLot(kit, fronts, V(98, 0, -214.3f), Vector3.forward, HouseKind.Stone, 17, 12.4f, 11, 20, 3.2f);
                VillaHouse(kit, fronts);
                CloseFronts(fronts, kit, "Willow Circle south");
            }
        }

        void WillowLot(Kit kit, CityFronts fronts, Vector3 at, Vector3 front, HouseKind kind, int n, float w, float d, float back, float walk)
        {
            float h = w / 2, gw = Mathf.Min(3.7f, w * 0.34f), gx = h - gw, wingX = -h + w * 0.36f, set = 1.5f;
            var paint = WillowPaint(kind, n);
            void Lot(Plot p)
            {
                bool sea = kind == HouseKind.Mediterranean, old = kind == HouseKind.Georgian; float door = old ? 0 : sea ? wingX + (gx - wingX) / 4 : (wingX + gx) / 2;
                p.Path(door - 0.65f, door + 0.65f, -walk, old ? -2.6f : sea ? -0.3f : -1.1f, sea ? "tile" : "slabs", sea ? "#C08A66" : "#B9B1A4");
                if (!old)
                {
                    p.Path(gx + 0.1f, h, -walk, 0.68f, sea ? "cobble" : "concrete", sea ? "#A9957C" : "#B4AFA6");
                    if (n % 3 == 0) p.Hoop(h + 0.55f, 0.1f);
                    p.Bed(gx - 0.75f, gx - 0.1f, -walk + 0.5f, set - 0.65f);
                }
                else foreach (int e in new[] { -1, 1 }) p.Plant("Bush_Common", e * 1.3f, -walk + 0.35f, 0.9f, 0.8f);
                p.Mailbox(door - 1.15f, -walk + 0.3f, n % 2 == 0 ? "#2B2D30" : "#4A5A4A");
                if (back - d > 5) YardOn(p, -h - 0.5f, h + 0.5f, d, back, n, n % 2 == 0);
                else if (back > d) { p.Fence(-h - 0.4f, back, h + 0.4f, back, true); SolidOn(p, -h - 0.4f, h + 0.4f, back - 0.08f, back + 0.08f); p.Path(-1.8f, 1.8f, d + 0.1f, back - 0.3f, "brick", "#94614E"); }
            }
            PutHouse(kit, fronts, at, front, kind, paint, w, d, n, Lot);
        }

        /// The modern villa: a stone garage wing, a long glass room, a white upper floor floating over it
        /// under a deep timber eave, and a pool deck behind. x runs the way the world's does, z runs back.
        void VillaHouse(Kit shell, CityFronts fronts)
        {
            var paint = PaintOf("villa", () => new HousePaint { Wall = "plaster", WallHex = "#EDE9E0", Trim = "#24272B", Roof = "#2E3236", Door = "#6B4630", Base = "#8E877A", BaseSet = "ashlar", Sash = "#1F2225", Across = 1, Up = 1 });
            var o = V(VillaFoot.center.x, 0, VillaFoot.yMax);
            Plot Lot(Kit k, bool near) => new Plot { K = k, Glow = near ? null : fronts.Glow, Holder = near ? fronts.Near.transform : null, O = o, R = Quaternion.LookRotation(Vector3.back), M = -1, C = paint, Seed = 4, Near = near };
            Lot(shell, false).VillaBody(); fronts.Details.Add(k => Lot(k, true).VillaBody());
            Solids.Add(VillaFoot); Map.Add((VillaFoot, MapBlock, 3)); Roofs.Add((VillaFoot, 3.8f)); Roofs.Add((new Rect(o.x - 3.6f, o.z - 9.5f, 10.4f, 8), 7));
            Solids.Add(new Rect(VillaPool.x - 5.2f, VillaPool.z - 2.2f, 10.4f, 4.4f));
            Map.Add((new Rect(VillaPool.x - 5f, VillaPool.z - 2f, 10f, 4f), MapWater, 3));
        }

        partial class Plot
        {
            /// Panes from floor to ceiling in dark frames.
            void GlassWall(int side, float c, float u0, float u1, float y0, float y1, int panes)
            {
                float s = (u1 - u0) / panes;
                for (int i = 0; i < panes; i++) Window(side, c, u0 + (i + 0.5f) * s, y0, s - 0.2f, y1 - y0, Trimmed.Plain, 1, 1);
            }

            public void VillaBody()
            {
                var stone = Surf.Get("ashlar", "#B3A58D"); var cedar = Surf.Get("timber", "#B07A4E"); var soffit = Surf.Get("planks", "#B98A5C"); var metal = Pt("#24272B", 0.5f); var white = C.W; var slab = Surf.Get("slabs", "#C4BBAB"); var top = Surf.Get("gravel", "#8C877E");
                const float gl = -7, gr = 7, back = 10, up = 3.55f, ul = -3.6f, ur = 6.8f, uz0 = 0.5f, uz1 = 8.8f, high = 6.75f;
                void Slab1(float x0, float x1, float z0, float z1, float y) { if (Near) return; Box(metal, x0, x1, y, y + 0.26f, z0, z1, false); Flat(soffit, new Vector3(x0, y, z0), new Vector3(x0, y, z1), new Vector3(x1, y, z1), new Vector3(x1, y, z0), Vector3.down); Box(metal, x0, x1, y + 0.26f, y + 0.36f, z0, z0 + 0.12f); Box(metal, x0, x1, y + 0.26f, y + 0.36f, z1 - 0.12f, z1); Box(metal, x0, x0 + 0.12f, y + 0.26f, y + 0.36f, z0, z1); Box(metal, x1 - 0.12f, x1, y + 0.26f, y + 0.36f, z0, z1); Flat(top, new Vector3(x0, y + 0.27f, z0), new Vector3(x0, y + 0.27f, z1), new Vector3(x1, y + 0.27f, z1), new Vector3(x1, y + 0.27f, z0), Vector3.up); }
                Foot(gl, gr, 0, back, 0.12f);
                if (!Near)
                {
                    // Garage wing in stone, a touch proud of the rest; white behind the glass.
                    Box(stone, gl - 0.02f, -2.55f, 0, up, -0.55f, back); Wall(white, 0, 0, -2.55f, gr, 0.2f, up); Wall(white, 3, gr, 0, back, 0.2f, up); Wall(white, 1, back, -2.55f, gr, 0.2f, up);
                    Wall(white, 0, uz0, ul, ur, up, high); Wall(white, 1, uz1, ul, ur, up, high); Wall(white, 2, ul, uz0, uz1, up, high); Wall(white, 3, ur, uz0, uz1, up, high);
                    Box(cedar, ul - 0.03f, ul + 1.5f, up + 0.3f, high, uz0 - 0.06f, uz0 + 0.3f, false);
                    // A stone chimney through both floors.
                    Box(stone, gr - 0.35f, gr + 0.4f, 0, 8.1f, 4.2f, 6.4f); Box(metal, gr - 0.4f, gr + 0.45f, 8.1f, 8.2f, 4.15f, 6.45f, true, true);
                }
                Slab1(gl - 0.6f, gr + 0.6f, -1.5f, back + 0.7f, up); Slab1(ul - 0.8f, ur + 0.8f, uz0 - 1.6f, uz1 + 0.8f, high);
                GarageDoor(-4.85f, -0.55f, 3.5f, 2.45f, "#3A3F45");
                // Ground floor: door at x 2, glass either side of it.
                GlassWall(0, 0, -2.4f, 0.0f, 0.25f, 3.05f, 1); GlassWall(0, 0, 3.0f, 6.95f, 0.25f, 3.05f, 2);
                if (!Near) { Box(cedar, 0.05f, 2.95f, 0.12f, up, -0.05f, 0, false); Box(Surf.Get("timber", "#4A3426"), 1.35f, 2.65f, 0.12f, 2.72f, -0.1f, -0.05f); Box(metal, 1.27f, 1.35f, 0.12f, 2.8f, -0.14f, -0.05f); Box(metal, 2.65f, 2.73f, 0.12f, 2.8f, -0.14f, -0.05f); Box(metal, 1.27f, 2.73f, 2.72f, 2.8f, -0.14f, -0.05f, true, true); Glow?.Box(Shapes.Glow(Shapes.Hex("#FFD9A0")), P(2, up - 0.02f, -0.8f), new Vector3(1.6f, 0.04f, 0.08f), R, Vector2.one * 0.5f, true, true); }
                else
                {
                    Tube(Pt("#D5DCE2", 0.85f), new Vector3(2.45f, 0.5f, -0.18f), new Vector3(2.45f, 2.3f, -0.18f), 0.022f, 8);
                    for (int i = 0; i < 11; i++) { float x = 0.1f + i * 0.115f; Bit(cedar, x, 1.85f, -0.11f, 0.05f, 3.4f, 0.12f); }
                    for (int i = 0; i < 13; i++) Bit(cedar, ul + 0.02f + i * 0.12f, (up + high) / 2 + 0.15f, uz0 - 0.12f, 0.05f, high - up - 0.3f, 0.1f);
                }
                // Upstairs: glass wall, and a glass rail along the terrace.
                GlassWall(0, uz0, -1.8f, 6.6f, up + 0.45f, high - 0.25f, 4);
                foreach (float x in new[] { -6.9f, -4.6f, -2.3f, 0, 2.3f, 4.6f, 6.9f }) if (!Near) Box(metal, x - 0.025f, x + 0.025f, up + 0.3f, up + 1.35f, -1.42f, -1.37f);
                if (!Near) { Box(metal, -6.9f, 6.9f, up + 1.33f, up + 1.38f, -1.43f, -1.36f, true, true); K.Quad(SeeThrough(new Color(0.75f, 0.88f, 0.92f, 0.22f)), P(-6.9f, up + 0.4f, -1.4f), P(-6.9f, up + 1.33f, -1.4f), P(6.9f, up + 1.33f, -1.4f), P(6.9f, up + 0.4f, -1.4f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); }
                // Back: glass onto the pool deck; sides.
                GlassWall(1, back, -2.3f, 6.7f, 0.25f, 3.05f, 4); GlassWall(1, uz1, -2.8f, 6.2f, up + 0.45f, high - 0.3f, 4); Window(2, ul, 3.2f, up + 1.0f, 1.8f, 1.2f, Trimmed.Plain, 2, 1); Window(3, gr, 2.0f, 0.9f, 1.8f, 1.6f, Trimmed.Plain, 2, 1); Window(3, ur, 2.6f, up + 1.0f, 1.8f, 1.2f, Trimmed.Plain, 2, 1); Window(1, back, -4.9f, 1.5f, 2.4f, 0.8f, Trimmed.Plain, 3, 1);
                // The drive in big slabs with grass joints, the walk, planters and grasses.
                for (int i = 0; i < 3; i++) for (int j = 0; j < 2; j++) Path(-6.75f + j * 1.92f, -4.93f + j * 1.92f, -3.4f + i * 0.95f, -2.55f + i * 0.95f, "concrete", "#BDB7AC");
                for (int i = 0; i < 3; i++) Path(1.1f, 2.9f, -1.95f + i * 0.0f - (2 - i) * 0.0f - i * 0.6f, -1.45f - i * 0.6f, "slabs", "#C4BBAB");
                Path(-2.4f, 7, -1.4f, -0.02f, "slabs", "#C4BBAB");
                foreach (var (x0, x1) in new[] { (-2.3f, 0.7f), (3.3f, 7.0f) })
                {
                    if (!Near) { Box(stone, x0, x1, 0, 0.42f, -2.25f, -1.5f, false); Box(Surf.Get("dirt", "#4E3826"), x0 + 0.06f, x1 - 0.06f, 0.36f, 0.4f, -2.19f, -1.56f); foreach (float z in new[] { -2.27f, -1.55f }) Box(slab, x0 - 0.02f, x1 + 0.02f, 0.42f, 0.47f, z, z + 0.08f); }
                    else for (float x = x0 + 0.4f; x < x1 - 0.2f; x += 0.7f) Plant((int)(x * 10) % 2 == 0 ? "Fern_1" : "Bush_Common_Flowers", x, -1.88f, 0.85f, 0.75f, 0.36f);
                }
                VillaYard(cedar, slab, metal);
            }

            /// The deck and the pool with an edge the water runs over, loungers, a dining table and a grill wall.
            void VillaYard(Material cedar, Material slab, Material metal)
            {
                const float z0 = 12.8f, z1 = 17.2f, px0 = -5.2f, px1 = 5.2f; var deck = Surf.Get("planks", "#A9794E");
                if (!Near)
                {
                    Box(deck, -9, px0, 0, 0.06f, 10, 20.6f); Box(deck, px1, 9, 0, 0.06f, 10, 20.6f); Box(deck, px0, px1, 0, 0.06f, 10, z0); Box(deck, px0, px1, 0, 0.06f, z1, 20.6f);
                    Box(slab, px0, px1, 0, 0.24f, z0, z0 + 0.35f); Box(slab, px0, px1, 0, 0.24f, z1 - 0.35f, z1); Box(slab, px0, px0 + 0.35f, 0, 0.24f, z0, z1); Box(slab, px1 - 0.35f, px1, 0, 0.24f, z0, z1);
                    Box(Surf.Water("#2FA8C4", 0.9f), px0 + 0.35f, px1 - 0.35f, 0.05f, 0.2f, z0 + 0.35f, z1 - 0.35f);
                    // A timber frame for shade at the end of the deck, over the table.
                    foreach (float x in new[] { 6.0f, 8.6f }) foreach (float z in new[] { 13.2f, 17.0f }) Box(cedar, x - 0.08f, x + 0.08f, 0, 2.6f, z - 0.08f, z + 0.08f);
                    foreach (float z in new[] { 13.2f, 17.0f }) Box(cedar, 5.7f, 8.9f, 2.6f, 2.8f, z - 0.06f, z + 0.06f, true, true);
                    // The grill wall.
                    Box(Surf.Get("ashlar", "#B3A58D"), -8.7f, -7.9f, 0, 0.92f, 11.2f, 15.2f); Box(Surf.Get("marble", "#D9D4CA"), -8.75f, -7.82f, 0.92f, 0.98f, 11.15f, 15.25f, true, true);
                    return;
                }
                for (int i = 0; i < 11; i++) Bit(cedar, 7.3f, 2.86f, 13.1f + i * 0.4f, 3.3f, 0.12f, 0.05f);
                Bit(cedar, 7.3f, 0.74f, 15.1f, 1.0f, 0.06f, 2.6f); foreach (int e in new[] { -1, 1 }) Bit(metal, 7.3f, 0.37f, 15.1f + e * 1.05f, 0.8f, 0.72f, 0.06f);
                foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 3; i++) { var q = At(7.3f + e * 0.8f, 0.06f, 14.3f + i * 0.8f, e * 90); q.Bit(metal, 0, 0.42f, 0, 0.45f, 0.04f, 0.45f); q.Bit(cedar, 0, 0.68f, 0.22f, 0.45f, 0.42f, 0.03f, 0, 8); foreach (int f in new[] { -1, 1 }) foreach (int g in new[] { -1, 1 }) q.Bit(metal, f * 0.2f, 0.2f, g * 0.2f, 0.03f, 0.42f, 0.03f); }
                Bit(Pt("#B9BDC2", 0.8f), -8.28f, 1.12f, 12.6f, 0.62f, 0.28f, 1.1f); Tube(Pt("#DDE1E4", 0.85f), new Vector3(-7.92f, 1.2f, 12.15f), new Vector3(-7.92f, 1.2f, 13.05f), 0.02f, 8);
                var pad = Surf.Get("weave", "#F0EBE0");
                foreach (float x in new[] { -3.8f, -1.6f, 1.6f, 3.8f })
                {
                    var q = At(x, 0.06f, 11.6f); q.Bit(cedar, 0, 0.24f, 0.1f, 0.72f, 0.07f, 1.35f); q.Bit(pad, 0, 0.32f, 0.1f, 0.66f, 0.1f, 1.3f); q.Bit(cedar, 0, 0.42f, -0.8f, 0.72f, 0.06f, 0.7f, 0, 32); q.Bit(pad, 0, 0.5f, -0.79f, 0.66f, 0.1f, 0.66f, 0, 32); foreach (int f in new[] { -1, 1 }) foreach (int g in new[] { -1, 1 }) q.Bit(cedar, f * 0.3f, 0.12f, 0.1f + g * 0.55f, 0.06f, 0.24f, 0.06f);
                }
                foreach (float x in new[] { -2.7f, 2.7f }) { Tube(metal, new Vector3(x, 0.06f, 11.5f), new Vector3(x, 2.5f, 11.5f), 0.025f, 8); for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4, b = a + Mathf.PI / 4; var o = new Vector3(x, 2.55f, 11.5f); var p0 = new Vector3(x + Mathf.Cos(a) * 1.35f, 2.15f, 11.5f + Mathf.Sin(a) * 1.35f); var p1 = new Vector3(x + Mathf.Cos(b) * 1.35f, 2.15f, 11.5f + Mathf.Sin(b) * 1.35f); Tri(pad, o, p0, p1, Vector3.up); Tri(pad, o, p0, p1, Vector3.down); } }
                foreach (float x in new[] { -8.3f, 8.3f }) foreach (float z in new[] { 10.6f, 19.6f }) Pot(x, 0.06f, z, 1.6f);
            }
        }

        // ---------- The Flats ----------

        void FlatsHouses()
        {
            // Empty lots; the Southside crew and the Route 9 truckers do business on two of them (LifeSmuggle.cs).
            var vacant = new[] { (186f, -103.8f), (274f, -103.8f), (252f, -120.2f), (252f, -152.8f), (197f, -167.2f), (252f, -198.8f) };
            int k = 0;
            foreach (var (z, front) in new[] { (-103.8f, Vector3.back), (-120.2f, Vector3.forward), (-152.8f, Vector3.back), (-167.2f, Vector3.forward), (-198.8f, Vector3.back) })
            {
                bool south = front.z > 0; float far = z - front.z * 15;
                foreach (var (from, to) in new[] { (186f, 220f), (240f, 280f) })
                {
                    var kit = new Kit { Chart = true }; var fronts = OpenFronts(Rect.MinMaxRect(from - 6, Mathf.Min(z - 3, far), to + 6, Mathf.Max(z + 3, far)));
                    for (float x = 186; x <= 280; x += 11)
                    {
                        if (x < from || x > to || Mathf.Abs(x - 230) < 9 || Mathf.Abs(x - FlatsEast) < 8) continue;
                        k++;
                        if (x < 190 && z < -150 || x < 200 && z < -190) continue;       // the highway decks pass over these lots
                        if (z == -167.2f && x > 246 && x < 270) continue;                  // the motel and its parking lot
                        if (System.Array.IndexOf(vacant, (x, z)) >= 0) { VacantLot(V(x, 0, z - front.z * 3.5f), front); continue; }
                        var kind = k % 5 == 1 || k % 5 == 3 || (z == -167.2f && x > 270) ? HouseKind.Frame : HouseKind.BrickRow;
                        FlatsLot(kit, fronts, V(x, 0, z), front, kind, k + 40);
                    }
                    CloseFronts(fronts, kit, "The Flats");
                }
            }
            AlleyWires();
        }

        void FlatsLot(Kit kit, CityFronts fronts, Vector3 at, Vector3 front, HouseKind kind, int n)
        {
            bool brick = kind == HouseKind.BrickRow; float w = brick ? 9.6f : 7.4f, h = w / 2, d = 9;
            PutHouse(kit, fronts, at, front, kind, FlatsPaint(kind, n), w, d, n, p =>
            {
                if (!p.Near) FlatsWalls.Add(p.P(brick ? -1.4f : h * 0.5f, 0, brick ? -0.45f : -2.05f));
                float door = brick ? -3.85f : -h * 0.4f; p.Path(door - 0.6f, door + 0.6f, -2.1f, -1.0f, "concrete", "#8E877B");
                if (brick) foreach (float x in new[] { -3.85f, 0.95f }) SolidOn(p, x - 0.72f, x + 0.72f, -1.6f, 0);
                p.Litter(n, h, d, brick);
            });
            // Half the yards still have a fence of sorts.
            if (n % 2 == 0) { var a = at - front * 14.5f; var r = Vector3.Cross(Vector3.up, front); ChainLink(a - r * 5f, a + r * 5f); }
        }

        partial class Plot
        {
            /// What gets left around a house nobody looks after.
            public void Litter(int n, float h, float d, bool brick)
            {
                var bag = Pt("#1E2126", 0.55f); var card = Surf.Get("timber", "#A98A62", 0.3f); var rubber = Pt("#1C1C1D", 0.2f); var iron = Pt("#8E9296", 0.6f);
                if (!Near) { if (n % 3 == 0) { Box(Surf.Get("corrugated", "#7C6A5A"), -h + 0.2f, -h + 2.2f, 0, 1.9f, d + 2.5f, d + 4.3f); Lean(-h + 0.1f, -h + 2.3f, d + 2.4f, d + 4.4f, 1.9f, 2.15f, 0, 0.1f, Surf.Get("corrugated", "#6E4E38")); } return; }
                float bx = h + (brick ? 0.35f : 0.8f), bz = 0.6f;
                for (int i = 0; i < 4 + n % 3; i++) { float x = bx + Mathf.Sin(i * 2.1f + n) * 0.3f, z = bz + i * 0.42f, s = 0.24f + i % 3 * 0.05f; Dome(bag, x, 0, z, s, s * 1.5f, 9, 4); Cyl(bag, x, s * 1.42f, z, 0.03f, 0.1f, 6, 0.07f); }
                Bit(card, bx - 0.1f, 0.2f, bz - 0.5f, 0.5f, 0.38f, 0.42f, 20); Bit(card, bx + 0.1f, 0.48f, bz - 0.45f, 0.36f, 0.2f, 0.3f, -14);
                switch (n % 5)
                {
                    case 0:     // a stack of bald tires
                        for (int i = 0; i < 3; i++) { var at = P(-h - 0.3f + i % 2 * 0.05f, 0.02f + i * 0.2f, 2.4f); K.Ring(rubber, at, 0.32f, 0.18f, 16); K.Ring(rubber, at, 0.18f, 0.18f, 16, 0, 360, true); K.Disc(rubber, at + Vector3.up * 0.18f, 0.32f, 16); }
                        break;
                    case 1:     // a shopping cart a long way from the store
                    {
                        var q = At(h * 0.75f, 0, -2.0f + (brick ? 0.7f : 0), 35);
                        for (int i = 0; i < 6; i++) { float y = 0.45f + i * 0.09f; foreach (int e in new[] { -1, 1 }) q.Tube(iron, new Vector3(e * 0.25f, y, -0.4f), new Vector3(e * 0.28f, y, 0.4f), 0.008f, 4); q.Tube(iron, new Vector3(-0.25f, y, -0.4f), new Vector3(0.25f, y, -0.4f), 0.008f, 4); q.Tube(iron, new Vector3(-0.28f, y, 0.4f), new Vector3(0.28f, y, 0.4f), 0.008f, 4); }
                        for (int i = 0; i < 9; i++) { float z = -0.4f + i * 0.1f; foreach (int e in new[] { -1, 1 }) q.Tube(iron, new Vector3(e * 0.265f, 0.45f, z), new Vector3(e * 0.265f, 0.92f, z), 0.006f, 4); q.Tube(iron, new Vector3(-0.26f, 0.45f, z), new Vector3(0.26f, 0.45f, z), 0.006f, 4); }
                        q.Tube(Pt("#C23B32", 0.4f), new Vector3(-0.28f, 1.0f, 0.5f), new Vector3(0.28f, 1.0f, 0.5f), 0.02f, 8); foreach (int e in new[] { -1, 1 }) { q.Tube(iron, new Vector3(e * 0.28f, 0.2f, 0.4f), new Vector3(e * 0.28f, 1.0f, 0.5f), 0.012f, 5); q.Tube(iron, new Vector3(e * 0.25f, 0.2f, -0.4f), new Vector3(e * 0.28f, 0.2f, 0.4f), 0.012f, 5); foreach (float z in new[] { -0.38f, 0.38f }) q.Bit(rubber, e * 0.26f, 0.08f, z, 0.03f, 0.14f, 0.14f); }
                        break;
                    }
                    case 2:     // a mattress against the side wall
                        Bit(Surf.Get("weave", "#B7AE9E"), -h - 0.28f, 0.68f, 4.2f, 0.2f, 1.35f, 1.9f, 0, 0, -9);
                        break;
                    case 3:     // an old fridge
                        Bit(Pt("#C9C6B8", 0.4f), h + 0.45f, 0.82f, 5.2f, 0.62f, 1.62f, 0.62f, 12); Bit(Pt("#8C8A80", 0.3f), h + 0.45f, 1.18f, 4.87f, 0.6f, 0.02f, 0.03f, 12);
                        break;
                    default:    // a bucket and a lawn chair on the grass
                        Rocker(h * 0.7f, 0, d + 1.6f, 200, "#6F8F92"); Cyl(Pt("#C7C3B4", 0.3f), h * 0.4f, 0, d + 1.2f, 0.13f, 0.32f, 12, 0.16f);
                        break;
                }
                for (int i = 0; i < 5; i++) Plant(i % 2 == 0 ? "Clover_1" : "Fern_1", -h + (i + 0.5f) * 2 * h / 5, -0.28f - (brick ? 0 : 1.75f), 0.45f, 0.35f + i % 3 * 0.12f);
            }
        }

        /// Wooden poles and sagging lines down the alley behind the houses.
        void AlleyWires()
        {
            var kit = new Kit { Chart = true }; var wood = Surf.Get("timber", "#5E4A36"); var black = Pt("#17181A", 0.2f); var tin = Pt("#8C9094", 0.5f); const float z = -136.5f;
            var xs = new[] { 184f, 210f, 236f, 262f, 284f };
            void Wire(Vector3 a, Vector3 b, float sag) { for (int i = 0; i < 8; i++) { float t = i / 8f, u = (i + 1) / 8f; kit.Tube(black, Vector3.Lerp(a, b, t) + Vector3.down * (sag * 4 * t * (1 - t)), Vector3.Lerp(a, b, u) + Vector3.down * (sag * 4 * u * (1 - u)), 0.018f, 4, false); } }
            for (int i = 0; i < xs.Length; i++)
            {
                float x = xs[i]; kit.Cyl(wood, V(x, 0, z), 0.16f, 8.6f, 9, true, 0.5f, 0.11f);
                foreach (var y in new[] { 8.1f, 7.3f }) kit.Box(wood, V(x, y, z), V(0.1f, 0.13f, 2.3f), Quaternion.identity, Vector2.one * 0.5f, true, true);
                foreach (var dz in new[] { -1f, -0.4f, 0.4f, 1f }) kit.Cyl(tin, V(x, 8.17f, z + dz), 0.04f, 0.13f, 7);
                if (i % 2 == 0) { kit.Cyl(tin, V(x + 0.38f, 5.9f, z), 0.24f, 0.8f, 12); kit.Dome(tin, V(x + 0.38f, 6.7f, z), 0.24f, 0.1f, 12, 2); }
                Solids.Add(new Rect(x - 0.2f, z - 0.2f, 0.4f, 0.4f));
                if (i + 1 < xs.Length) foreach (var dz in new[] { -1f, -0.4f, 0.4f, 1f }) Wire(V(x, 8.3f, z + dz), V(xs[i + 1], 8.3f, z + dz), 0.7f + dz * 0.1f);
                foreach (var side in new[] { -1, 1 }) Wire(V(x, 7.3f, z + side), V(x + (i % 2 == 0 ? 6 : -6), 5.6f, z + side * 7.6f), 0.5f);
            }
            kit.Build(root, "Alley wires", false, true);
        }

        /// The Starlite: two floors of rooms on an outside walkway round a cracked lot, ice machine humming.
        void MotelRooms(Vector3 at)
        {
            var paint = PaintOf("motel", () => new HousePaint { Wall = "stucco", WallHex = "#B7A07C", Trim = "#6E8C8C", Roof = "#4A4640", Door = "#2F6A72", Base = "#8A8172", BaseSet = "concrete", Sash = "#8E9A98", Across = 2, Up = 1, Worn = true });
            var kit = new Kit { Chart = true }; var fronts = OpenFronts(new Rect(at.x - 11, at.z - 7, 22, 18));
            Plot Lot(Kit k, bool near) => new Plot { K = k, Glow = near ? null : fronts.Glow, Holder = near ? fronts.Near.transform : null, O = at, R = Quaternion.LookRotation(Vector3.back), M = -1, C = paint, Seed = 9, Near = near };
            Lot(kit, false).MotelBody(); fronts.Details.Add(k => Lot(k, true).MotelBody());
            CloseFronts(fronts, kit, "Starlite Motel");
            var foot = new Rect(at.x - 10, at.z - 6, 20, 6.2f);
            Solids.Add(foot); Map.Add((foot, MapBlock, 3)); Roofs.Add((new Rect(at.x - 10, at.z - 6, 20, 6), 5.9f));
            Solids.Add(new Rect(at.x - 9.9f, at.z + 1.65f, 4.4f, 1.1f));       // the stairs
            Solids.Add(new Rect(at.x + 9.3f, at.z + 7.2f, 0.7f, 0.7f));        // the sign
        }

        partial class Plot
        {
            public void MotelBody()
            {
                var slab = Surf.Get("concrete", "#8C857A"); var iron = Pt("#5F7E7E", 0.35f); var tar = Surf.Get("gravel", "#5A554E"); const float h = 10, d = 6, up = 2.9f, top = 5.75f, walk = -1.6f;
                if (!Near)
                {
                    Walls(C.W, -h, h, 0, d, 0, top); Box(Pt("#6E8C8C", 0.2f), -h - 0.02f, h + 0.02f, 0, 0.5f, -0.02f, 0);
                    Box(slab, -h, h, 0, 0.12f, walk, 0); Box(slab, -h - 0.1f, h + 0.1f, up - 0.2f, up, walk, 0, true, true); Box(slab, -h - 0.5f, h + 0.5f, top, top + 0.22f, walk - 0.3f, d + 0.3f, false, true); Flat(tar, new Vector3(-h - 0.5f, top + 0.22f, walk - 0.3f), new Vector3(-h - 0.5f, top + 0.22f, d + 0.3f), new Vector3(h + 0.5f, top + 0.22f, d + 0.3f), new Vector3(h + 0.5f, top + 0.22f, walk - 0.3f), Vector3.up);
                    Box(Pt("#B5433C", 0.3f), -h - 0.52f, h + 0.52f, top + 0.02f, top + 0.12f, walk - 0.34f, walk - 0.3f, true, true);
                    for (int i = 0; i <= 6; i++) { float x = Mathf.Lerp(-h + 0.1f, h - 0.1f, i / 6f); Box(iron, x - 0.05f, x + 0.05f, 0.12f, top, walk + 0.05f, walk + 0.15f); }
                    // The parking lot: old asphalt, faded lines, wheel stops.
                    Box(Surf.Get("asphalt", "#5B5853"), -h, h, 0, 0.03f, -10.6f, walk); var line = Pt("#B9B4A6", 0.1f);
                    for (int i = 0; i < 6; i++) { float x = -4.6f + i * 2.7f; Box(line, x - 0.05f, x + 0.05f, 0.03f, 0.036f, -7.0f, -2.6f); if (i < 5) Box(slab, x + 0.5f, x + 2.2f, 0.03f, 0.16f, -2.75f, -2.55f); }
                    // Stairs up the left end.
                    for (int i = 0; i < 16; i++) { float x = -5.6f - i * 0.27f, y = (i + 1) * up / 16; Box(slab, x - 0.29f, x, y - 0.06f, y, walk - 1.05f, walk - 0.05f, true, true); }
                    foreach (float z in new[] { walk - 1.05f, walk - 0.05f }) Bar(iron, new Vector3(-5.5f, 0.02f, z), new Vector3(-h, up - 0.1f, z), 0.05f, 0.22f);
                    Box(slab, -h - 0.1f, -h + 0.05f, up - 0.2f, up, walk - 1.05f, walk, true, true);
                    // The sign out by the road, under a star, half its letters gone dark.
                    Box(Pt("#6A6E70", 0.4f), 9.45f, 9.6f, 0, 7.4f, -7.6f, -7.45f); Box(Pt("#6A6E70", 0.4f), 9.75f, 9.9f, 0, 7.4f, -7.6f, -7.45f);
                }
                for (int f = 0; f < 2; f++) for (int i = 0; i < 6; i++)
                {
                    float y = f == 0 ? 0.12f : up, x = -8.4f + i * 3.33f; bool shut = (i * 5 + f * 3) % 11 == 4;
                    if (!Near) { Box(Pt(C.Door, 0.25f), x - 0.46f, x + 0.46f, y, y + 2.05f, -0.03f, 0); foreach (int e in new[] { -1, 1 }) Box(C.T, x + e * 0.5f - 0.05f, x + e * 0.5f + 0.05f, y, y + 2.1f, -0.06f, 0); Box(C.T, x - 0.55f, x + 0.55f, y + 2.05f, y + 2.15f, -0.07f, 0, true, true); }
                    else
                    {
                        Dome(Pt("#B8925A", 0.7f), x + 0.36f, y + 0.98f, -0.07f, 0.035f, 0.035f); Bit(Surf.Get("weave", "#5A5348"), x, y + 0.015f, -0.45f, 0.8f, 0.02f, 0.45f);
                        if (Holder != null) { var g = new GameObject("Room number").transform; g.SetParent(Holder, false); g.SetPositionAndRotation(P(x, y + 1.6f, -0.045f), R); Letters(g, Vector3.zero, ((f + 1) * 100 + i + 1).ToString(), Shapes.Hex("#E8D9A8"), 0.5f, 0.17f); }
                        WallUnit(0, 0, x + 1.55f, y + 0.12f);
                        if (i % 2 == f) Rocker(x + 1.35f, y, -0.95f, 175, "#C9C2B0");
                    }
                    if (shut) Boarded(0, 0, x + 1.55f, y + 0.8f, 1.3f, 1.1f); else { bool worn = C.Worn; C.Worn = false; Window(0, 0, x + 1.55f, y + 0.8f, 1.3f, 1.1f, Trimmed.Plain, 2, 1); C.Worn = worn; }
                    if (Glow != null && i % 3 != 1) Glow.Box(Shapes.Glow(Shapes.Hex("#FFD08A")), P(x + 0.72f, y + 1.95f, -0.08f), new Vector3(0.14f, 0.14f, 0.12f), R, Vector2.one * 0.5f, true, true);
                }
                Rail(-9.0f + 0.1f, walk + 0.1f, h - 0.1f, walk + 0.1f, up, iron, 1.0f); Rail(h - 0.1f, walk + 0.1f, h - 0.1f, 0, up, iron, 1.0f);
                foreach (float x in new[] { -7, -2.5f, 2, 6.5f }) foreach (float y in new[] { 1.4f, up + 1.3f }) Window(1, d, x, y, 0.8f, 0.7f, Trimmed.Plain, 2, 1);
                Stains(0, 0, -h, h, up - 0.2f); Tag(3, h, 3, 1.4f);
                if (Near)
                {
                    foreach (float z in new[] { walk - 1.0f, walk - 0.1f }) { Bar(iron, new Vector3(-5.5f, 1.0f, z), new Vector3(-h, up + 1.0f, z), 0.05f, 0.05f); for (int i = 0; i < 12; i++) { float t = i / 11f; Bit(iron, Mathf.Lerp(-5.5f, -h, t), Mathf.Lerp(0.5f, up + 0.5f, t), z, 0.025f, 1.0f, 0.025f); } }
                    // Ice, and drinks.
                    var ice = Pt("#D8DEDF", 0.45f); Bit(ice, 7.0f, 0.9f, -0.75f, 0.95f, 1.55f, 0.75f); Bit(Pt("#2F6FB5", 0.4f), 7.0f, 1.45f, -1.14f, 0.85f, 0.32f, 0.02f); Bit(Pt("#4A5A60", 0.5f), 7.0f, 0.78f, -1.14f, 0.7f, 0.45f, 0.02f);
                    Bit(Pt("#A8322C", 0.45f), 8.15f, 1.05f, -0.75f, 0.95f, 1.86f, 0.75f); Bit(Pt("#F2EDE2", 0.5f), 8.05f, 1.35f, -1.135f, 0.6f, 1.0f, 0.02f); for (int i = 0; i < 12; i++) Bit(Pt(new[] { "#D9455F", "#3E8E6A", "#E6A43A", "#3E6EA8" }[i % 4], 0.5f), 7.85f + i % 4 * 0.13f, 1.0f + i / 4 * 0.3f, -1.15f, 0.07f, 0.16f, 0.03f);
                    if (Holder != null) { var g = new GameObject("Ice").transform; g.SetParent(Holder, false); g.SetPositionAndRotation(P(7.0f, 1.45f, -1.16f), R); Letters(g, Vector3.zero, "ICE", Color.white, 0.8f, 0.28f); }
                }
            }
        }
    }
}

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// What stands on the West's first mile: Santa Monica's hotels and shops, Palisades Park, the pier with its
    /// coaster and wheel, the houses on the sand, the beach, and the homes on top of the bluffs. Each piece is a
    /// Parcel that goes up as you come near.
    public partial class Town
    {
        /// Names that sound like the coast without being anyone's real shop.
        static readonly MainShop[] WestShops =
        {
            new MainShop { Name = "Pacific Grounds", Color = "#22586B", Kind = "bakery", Frame = "#F1EADC", Awning = "#2F7F86" }, new MainShop { Name = "Lobster Lantern", Color = "#B5382E", Kind = "diner", Frame = "#F4EFE2", Awning = "#C8452F" },
            new MainShop { Name = "Sandbar Surf Co.", Color = "#1F8A8C", Kind = "clothes", Frame = "#E9DFC8", Awning = "#4FB3BF" }, new MainShop { Name = "Third St Books", Color = "#5A3A2E", Kind = "books", Frame = "#2D201A", Awning = "#8E5A3A" },
            new MainShop { Name = "Verde Juice Bar", Color = "#4C8B3B", Kind = "deli", Frame = "#F3F1E6", Awning = "#7FB35A" }, new MainShop { Name = "Bluffside Optical", Color = "#2B3A4A", Kind = "clinic", Frame = "#DDE5E8" },
            new MainShop { Name = "Montana Blooms", Color = "#C2567E", Kind = "flowers", Frame = "#F7F1E6", Awning = "#E39AB4" }, new MainShop { Name = "Coastline Cyclery", Color = "#E0762B", Kind = "parts", Frame = "#26282B" },
            new MainShop { Name = "Golden Hour Salon", Color = "#C99A3B", Kind = "salon", Frame = "#F6EFDF", Awning = "#E8C36A" }, new MainShop { Name = "Taqueria Marea", Color = "#D9472F", Kind = "diner", Frame = "#1F4E57", Awning = "#F2B23A" },
            new MainShop { Name = "Arcadia Toys", Color = "#5B5FC7", Kind = "toys", Frame = "#F1EADC", Awning = "#8E8FE0" }, new MainShop { Name = "Ocean Ave Drugs", Color = "#2A8C6A", Kind = "pharmacy", Frame = "#E4ECE8" },
            // 812 and up: the Promenade's own.
            new MainShop { Name = "Promenade Kicks", Color = "#1D2026", Kind = "clothes", Frame = "#F2F2EE", Awning = "#E5482D" }, new MainShop { Name = "Pier & Pixel", Color = "#2E4FA3", Kind = "tech", Frame = "#D9DEE2" },
            new MainShop { Name = "Topanga Records", Color = "#6B3A6E", Kind = "books", Frame = "#231A26", Awning = "#B76BA3" }, new MainShop { Name = "Dune Denim", Color = "#2F4E6B", Kind = "clothes", Frame = "#C9A57A", Awning = "#3E6C94" },
            new MainShop { Name = "Salt & Cedar", Color = "#7A4E2D", Kind = "deli", Frame = "#EFE6D3", Awning = "#C98A4B" }, new MainShop { Name = "Gelato Gaviota", Color = "#E58A9B", Kind = "bakery", Frame = "#FFF6EC", Awning = "#F4B6BF" },
            // 818 and up: the Palisades village.
            new MainShop { Name = "Swarthmore Books", Color = "#31513F", Kind = "books", Frame = "#F4F0E4", Awning = "#4E7A5E" }, new MainShop { Name = "Palisades Provisions", Color = "#7C5A34", Kind = "deli", Frame = "#F6F1E4", Awning = "#C7A268" },
            new MainShop { Name = "Alphabet Toys", Color = "#D9572F", Kind = "toys", Frame = "#F7F2E6", Awning = "#F0B03C" }, new MainShop { Name = "Via Paz Flowers", Color = "#A84A72", Kind = "flowers", Frame = "#F4EFE4", Awning = "#DFA0BB" },
            new MainShop { Name = "Mesa Bakehouse", Color = "#8A5A3C", Kind = "bakery", Frame = "#EFE8DA", Awning = "#D8B48A" }, new MainShop { Name = "Highlands Linen", Color = "#40607A", Kind = "clothes", Frame = "#F3F1EA", Awning = "#8FA9BD" },
            // 824 and up: Los Angeles. General, then Hollywood (834), Beverly Hills (840), Koreatown (845), downtown (850).
            new MainShop { Name = "Pico Auto Parts", Color = "#B5382E", Kind = "parts", Frame = "#2B2E33" }, new MainShop { Name = "Olympic Donuts", Color = "#E07FA0", Kind = "bakery", Frame = "#FFF4E4", Awning = "#F4B6BF" }, new MainShop { Name = "El Farolito Grill", Color = "#2A7A4B", Kind = "diner", Frame = "#F4E6C6", Awning = "#D9472F" }, new MainShop { Name = "Sunbeam Laundry", Color = "#2F7FB8", Kind = "clinic", Frame = "#EAF1F4" }, new MainShop { Name = "Fairfax Vintage", Color = "#7A4B8C", Kind = "clothes", Frame = "#EFE6D3", Awning = "#B78AC8" },
            new MainShop { Name = "La Brea Bagels", Color = "#A8702F", Kind = "bakery", Frame = "#F6EFDF", Awning = "#D8A95A" }, new MainShop { Name = "Silver Screen Video", Color = "#26324F", Kind = "tech", Frame = "#D9DEE2" }, new MainShop { Name = "Westside Drugs", Color = "#1F6FA8", Kind = "pharmacy", Frame = "#E6EEF2" }, new MainShop { Name = "Canyon Coffee", Color = "#5A3A24", Kind = "deli", Frame = "#EFE6D3", Awning = "#8E6A46" }, new MainShop { Name = "Vermont Florist", Color = "#C2387E", Kind = "flowers", Frame = "#F4F0E4", Awning = "#E39AB4" },
            new MainShop { Name = "Star Souvenirs", Color = "#C8202F", Kind = "toys", Frame = "#1D2026", Awning = "#F0B03C" }, new MainShop { Name = "Cahuenga Books", Color = "#3A5A44", Kind = "books", Frame = "#22301F", Awning = "#6B8E5A" }, new MainShop { Name = "Neon Wig & Costume", Color = "#D13C9A", Kind = "salon", Frame = "#241A2C", Awning = "#7C3FC0" }, new MainShop { Name = "Vine Street Vinyl", Color = "#1F1F24", Kind = "books", Frame = "#C8452F", Awning = "#30343A" }, new MainShop { Name = "Midnight Slice", Color = "#D9472F", Kind = "diner", Frame = "#1D2A33", Awning = "#E8C36A" }, new MainShop { Name = "Boulevard Boots", Color = "#8A5A3C", Kind = "clothes", Frame = "#2D201A", Awning = "#C98A4B" },
            new MainShop { Name = "Maison Doree", Color = "#1B1B1D", Kind = "clothes", Frame = "#D8C79A", Awning = "#1B1B1D" }, new MainShop { Name = "Bellucci", Color = "#3F2B1E", Kind = "clothes", Frame = "#E9DFC8", Awning = "#7A5A3C" }, new MainShop { Name = "Aurum Jewelers", Color = "#0F3B36", Kind = "tech", Frame = "#D9B24A", Awning = "#14504A" }, new MainShop { Name = "Canon Drive Salon", Color = "#B79A6C", Kind = "salon", Frame = "#F7F3EA", Awning = "#E6D9BE" }, new MainShop { Name = "Petit Palmier", Color = "#D98AA0", Kind = "bakery", Frame = "#FFF6EC", Awning = "#EBC0CB" },
            new MainShop { Name = "Seoul Garden BBQ", Color = "#B5281E", Kind = "diner", Frame = "#26201C", Awning = "#E0762B" }, new MainShop { Name = "Hanbit Bakery", Color = "#E8A23A", Kind = "bakery", Frame = "#FBF3E0", Awning = "#F2C76A" }, new MainShop { Name = "Kpop Corner", Color = "#5B5FC7", Kind = "toys", Frame = "#EDEBFA", Awning = "#E07FD0" }, new MainShop { Name = "Glow Skin Lab", Color = "#4FB3BF", Kind = "pharmacy", Frame = "#F2FAFA", Awning = "#9FDDE3" }, new MainShop { Name = "Wilshire Karaoke", Color = "#7C2FC0", Kind = "tech", Frame = "#1D1826" },
            new MainShop { Name = "Spring St Coffee", Color = "#2E2A26", Kind = "deli", Frame = "#E9DFC8", Awning = "#5A4A3A" }, new MainShop { Name = "Grand Avenue Deli", Color = "#A83A2A", Kind = "deli", Frame = "#F3ECDD", Awning = "#C8562F" }, new MainShop { Name = "Hill St Tailors", Color = "#2F4058", Kind = "clothes", Frame = "#D9D3C6", Awning = "#40607A" }, new MainShop { Name = "Bunker Hill Books", Color = "#6B2F2A", Kind = "books", Frame = "#EFE6D3", Awning = "#8C4A38" }, new MainShop { Name = "Sakura Sweets", Color = "#E58AAB", Kind = "bakery", Frame = "#FFF4F4", Awning = "#F4C4D4" }, new MainShop { Name = "Little Tokyo Toys", Color = "#C8202F", Kind = "toys", Frame = "#FBF8F0", Awning = "#E5482D" },
            // 856 and up: Palmdale and Lancaster.
            new MainShop { Name = "Joshua Tree Diner", Color = "#B5442E", Kind = "diner", Frame = "#F4E6C6", Awning = "#E0762B" }, new MainShop { Name = "High Desert Feed", Color = "#7A5A34", Kind = "parts", Frame = "#E9DFC8" }, new MainShop { Name = "Mach 3 Hobbies", Color = "#26324F", Kind = "toys", Frame = "#D9DEE2", Awning = "#C8202F" }, new MainShop { Name = "Poppy Fields Florist", Color = "#E8812B", Kind = "flowers", Frame = "#FBF3E0", Awning = "#F2A84A" },
            new MainShop { Name = "BLVD Coffee Roasters", Color = "#4A3226", Kind = "deli", Frame = "#EFE6D3", Awning = "#A8702F" }, new MainShop { Name = "Dry Lake Denim", Color = "#3A5A78", Kind = "clothes", Frame = "#EADFC8", Awning = "#6F8FA8" }, new MainShop { Name = "Antelope Drugs", Color = "#2A7A6B", Kind = "pharmacy", Frame = "#E6EEE8" },
            // 863 and up: the Stockyards, Fort Worth, Dallas, Deep Ellum, Cedar Gap.
            new MainShop { Name = "Trail Boss Boots", Color = "#6B3E22", Kind = "clothes", Frame = "#E9D9B8", Awning = "#A8552F" }, new MainShop { Name = "Cowtown Feed & Seed", Color = "#3F6E3A", Kind = "parts", Frame = "#EADFC8" }, new MainShop { Name = "Longhorn Leather", Color = "#8A4B24", Kind = "clothes", Frame = "#2D201A", Awning = "#C98A4B" }, new MainShop { Name = "Silver Spur Saloon", Color = "#5E2620", Kind = "diner", Frame = "#E9C98E", Awning = "#7A3E2A" }, new MainShop { Name = "Rusty Star Antiques", Color = "#B5702E", Kind = "books", Frame = "#EFE6D3" }, new MainShop { Name = "Brisket Bros. BBQ", Color = "#B5281E", Kind = "diner", Frame = "#26201C", Awning = "#E0762B" },
            new MainShop { Name = "Lone Star Drugs", Color = "#1F4E8C", Kind = "pharmacy", Frame = "#F4F1E8", Awning = "#B5281E" }, new MainShop { Name = "Trinity Cycles", Color = "#2A8C8C", Kind = "parts", Frame = "#22303A" }, new MainShop { Name = "Bluebonnet Bakery", Color = "#4A56B8", Kind = "bakery", Frame = "#FBF3E0", Awning = "#A9B2EE" }, new MainShop { Name = "Main Street Hatters", Color = "#3A2A20", Kind = "clothes", Frame = "#D9C6A0", Awning = "#8A6A4C" }, new MainShop { Name = "Big D Tacos", Color = "#E2A83A", Kind = "diner", Frame = "#1F5F5A", Awning = "#C8452F" }, new MainShop { Name = "Neiman Row", Color = "#1B1B1D", Kind = "clothes", Frame = "#E9DFC8", Awning = "#1B1B1D" }, new MainShop { Name = "Pegasus Coffee", Color = "#B5281E", Kind = "deli", Frame = "#F4F1E8", Awning = "#26324F" },
            new MainShop { Name = "Ellum Records", Color = "#7C2FC0", Kind = "books", Frame = "#1D1826" }, new MainShop { Name = "Blind Lemon Guitars", Color = "#C98A2B", Kind = "tech", Frame = "#26201C", Awning = "#E2B45A" }, new MainShop { Name = "Good Ink Tattoo", Color = "#16181B", Kind = "salon", Frame = "#C8452F", Awning = "#30343A" }, new MainShop { Name = "Cedar Gap Hardware", Color = "#B5382E", Kind = "parts", Frame = "#F4F1E8" }, new MainShop { Name = "Dairy Star Drive-In", Color = "#2F7FB8", Kind = "diner", Frame = "#FBF8F0", Awning = "#E5482D" }, new MainShop { Name = "Shear Country Salon", Color = "#D98AA0", Kind = "salon", Frame = "#FFF6EC", Awning = "#EBC0CB" },
            // The mountains (882 on): Steamboat, then Breckenridge.
            new MainShop { Name = "F. M. Bright & Sons", Color = "#C9A227", Kind = "clothes", Frame = "#3A2A1C", Awning = "#C9A227" }, new MainShop { Name = "Yampa River Tap", Color = "#5B3A22", Kind = "diner", Frame = "#2A1E16", Awning = "#8E5A3A" }, new MainShop { Name = "Champagne Powder Skis", Color = "#1F5FA8", Kind = "parts", Frame = "#E9ECEE", Awning = "#2D6CDF" },
            new MainShop { Name = "Off the Trail Books", Color = "#4F6E58", Kind = "books", Frame = "#2B3B2C", Awning = "#6F8F86" }, new MainShop { Name = "Winona's Cinnamon Rolls", Color = "#B5532A", Kind = "bakery", Frame = "#F6EBD6", Awning = "#C97F4E" }, new MainShop { Name = "Ski Town Drug", Color = "#2F7A4B", Kind = "pharmacy", Frame = "#F4F0E4", Awning = "#3E7A55" },
            new MainShop { Name = "Routt County Tack", Color = "#7A4F2C", Kind = "clothes", Frame = "#4A2F1C", Awning = "#A8764A" }, new MainShop { Name = "The Gold Pan Saloon", Color = "#7A2E22", Kind = "diner", Frame = "#C9A66B", Awning = "#7A2E22" }, new MainShop { Name = "Ten Mile Boards", Color = "#22272E", Kind = "parts", Frame = "#E3AE1E", Awning = "#C8372D" },
            new MainShop { Name = "Crepes on Main", Color = "#A83A5A", Kind = "bakery", Frame = "#FBF6E8", Awning = "#D9577F" }, new MainShop { Name = "Blue River Wool", Color = "#5B4A72", Kind = "clothes", Frame = "#F3ECE4", Awning = "#8573A8" }, new MainShop { Name = "Peak Toys", Color = "#C8452F", Kind = "toys", Frame = "#F6E7B8", Awning = "#E3B62E" },
            new MainShop { Name = "Dredge Deli", Color = "#33586B", Kind = "deli", Frame = "#E3D8C2", Awning = "#4F6472" }, new MainShop { Name = "Summit Barbers", Color = "#234C57", Kind = "salon", Frame = "#E7DCC2", Awning = "#2F6F80" }, new MainShop { Name = "Alpenglow Flowers", Color = "#C97F4E", Kind = "flowers", Frame = "#33503F", Awning = "#7FA86B" },
        };
        static readonly int[] WestPick = { 800, 801, 802, 803, 804, 805, 806, 807, 808, 809, 810, 811 }, WestPromenade = { 812, 813, 814, 815, 816, 817, 800, 803, 808, 810 }, VillagePick = { 818, 819, 820, 821, 822, 823, 805, 808, 811 };
        static readonly int[] WestTall = { 8, 7, 9, 4, 8, 5, 1, 7 }, WestLow = { 9, 11, 8, 1, 9, 2 };

        public readonly List<Parcel> WestParcels = new List<Parcel>();
        readonly Dictionary<string, GameObject> westFar = new Dictionary<string, GameObject>();

        /// The simple shapes of a whole neighborhood in one piece, for when you are far away from all of it.
        class FarTown { public Kit Kit = new Kit { Chart = true, Far = true }; public readonly List<string> Of = new List<string>(); public Rect Box = Rect.MinMaxRect(1e6f, 1e6f, -1e6f, -1e6f); public GameObject Go; public bool On; }
        readonly Dictionary<string, FarTown> farTowns = new Dictionary<string, FarTown>(), farTownOf = new Dictionary<string, FarTown>(); readonly HashSet<string> westStands = new HashSet<string>();

        FarTown FarTownFor(string town, string far) { if (farTownOf.TryGetValue(far, out var had)) return had; if (!farTowns.TryGetValue(town, out var w)) farTowns[town] = w = new FarTown(); farTownOf[far] = w; w.Of.Add(far); return w; }
        void FarHouse(FarTown w, Rect foot, int look, int floors, int joined, int seed, float y) { FarHouse(w.Kit, foot, look, floors, joined, seed, y); FarGrow(w, foot); }
        static void FarGrow(FarTown w, Rect r) => w.Box = Rect.MinMaxRect(Mathf.Min(w.Box.xMin, r.xMin), Mathf.Min(w.Box.yMin, r.yMin), Mathf.Max(w.Box.xMax, r.xMax), Mathf.Max(w.Box.yMax, r.yMax));

        /// The real block behind a simple one has gone up or come down.
        void FarStands(string far, bool up) { if (up) westStands.Add(far); else westStands.Remove(far); FarTell(far); }
        void FarTell(string far) { if (westFar.TryGetValue(far, out var g) && g != null) g.SetActive(!westStands.Contains(far) && !(farTownOf.TryGetValue(far, out var w) && w.On) && !(farRowOf.TryGetValue(far, out var line) && line.On)); }

        /// The simple blocks of one stretch of downtown, all its rows in one piece: the very same look for a fifth of the draws, while none of the real ones stands.
        class FarRow { public Kit Kit = new Kit { Chart = true }; public readonly List<string> Of = new List<string>(); public GameObject Go; public bool On; }
        readonly Dictionary<string, FarRow> farRowOf = new Dictionary<string, FarRow>(); readonly List<FarRow> farRows = new List<FarRow>();

        IEnumerator FarTownSteps(Transform holder)
        {
            foreach (var w in farRows) { var steps = w.Kit.BuildSteps(holder, "Far block", true, true); while (steps.MoveNext()) yield return null; w.Go = w.Kit.Built; w.Kit = null; w.Go.transform.localPosition = V(0, West.TownY, 0); w.Go.SetActive(false); }
            foreach (var w in farTowns.Values) { var steps = w.Kit.BuildSteps(holder, "Far town", false, true); while (steps.MoveNext()) yield return null; w.Go = w.Kit.Built; w.Kit = null; w.Go.SetActive(false); }
        }

        void FarTownTick(Vector3 cam)
        {
            var s = West.S(cam.x, cam.z);
            foreach (var w in farTowns.Values)
            {
                if (w.Go == null) continue; float dx = Mathf.Max(0, Mathf.Max(w.Box.xMin - s.x, s.x - w.Box.xMax)), dz = Mathf.Max(0, Mathf.Max(w.Box.yMin - s.y, s.y - w.Box.yMax)), d = Mathf.Sqrt(dx * dx + dz * dz); bool on = d > (w.On ? 480 : 540); if (on) foreach (var f in w.Of) if (westStands.Contains(f)) { on = false; break; }
                if (on == w.On) continue; w.On = on; w.Go.SetActive(on); foreach (var f in w.Of) FarTell(f);
            }
            foreach (var w in farRows)
            {
                if (w.Go == null) continue; bool on = !(farTownOf.TryGetValue(w.Of[0], out var town) && town.On); if (on) foreach (var f in w.Of) if (westStands.Contains(f)) { on = false; break; }
                if (on == w.On) continue; w.On = on; w.Go.SetActive(on); foreach (var f in w.Of) FarTell(f);
            }
        }
        Transform westRoot;

        static Rect ShoreBox(float x0, float z0, float x1, float z1) => West.W(Rect.MinMaxRect(x0, z0, x1, z1));

        Parcel Put(string name, float x0, float z0, float x1, float z1, float up, float y, System.Func<Town, IEnumerator> make, float dx = 0, float dz = 0)
        {
            var p = new Parcel { Name = name, Box = ShoreBox(x0, z0, x1, z1), Up = up, Make = make, At = West.W(dx, y, dz), Yaw = West.Yaw, Lo = y > 3 ? -5 : -3, Hi = y > 3 ? 1e5f : 5.4f };
            WestParcels.Add(p); return p;
        }

        /// Lists every piece of the mile. Costs nothing: they're made when you come near.
        public IEnumerator PlanWestSteps()
        {
            WestParcels.Clear(); MoreUnits[8] = WestShops; MoreUnits[90] = VaShops; MoreUnits[WestEstate.Table] = WestEstateUnits(); foreach (var s in WestShops) s.Ajar = true; foreach (var s in VaShops) s.Ajar = true;
            foreach (var r in West.Roads)
                for (float s = 0; s < r.Len - 0.5f && !West.Free(r); s += 120)
                {
                    float a = s, b = Mathf.Min(s + 120, r.Len); var m = r.At((a + b) / 2, out _); var road = r;
                    Put(r.Name, m.x - 62, m.z - 62, m.x + 62, m.z + 62, 760, 0, t => t.WestRoadSteps(road, a, b)).First = 200; if (Pace.Long) yield return null;
                }
            for (int i = -1; i < 8; i++)
            {
                int n = i; float x0 = West.StreetX(i + 1) + 10, x1 = West.StreetX(i) - 10;
                for (int row = 0; row < WestRowZ.Length; row++) { int w = row; string far = "block" + n + "-" + w; var (z0, z1) = WestRowZ[w]; var p = Put("Santa Monica " + n + " row " + w, x0, z0, x1, z1, w < 2 ? 300 : 250, West.TownY, t => t.WestBlockSteps(n, w)); p.Shown = (q, up) => { FarStands(far, up); }; }
                Put("Palisades Park " + n, x0 - 10, 26, x1 + 10, 56, 330, West.TownY, t => t.WestParkSteps(n));
            }
            PlanWestDowntown(); PlanWestStreetLife(); if (Pace.Long) yield return null; PlanWestVenice(); PlanWestVillage(); if (Pace.Long) yield return null; PlanWestMalibu(); if (Pace.Long) yield return null; var la = PlanWestLASteps(); while (la.MoveNext()) yield return null; PlanWestCurbs(); PlanWestYards(); if (Pace.Long) yield return null;
            Put("Pier bridge", -8, PierBridgeEnd, 8, 56, 560, 0, t => t.WestPierBridgeSteps()); Put("Pier deck", -88, West.PierTip, 48, West.PierFoot, 900, 0, t => t.WestPierSteps()).Lo = 5.5f;
            Put("Pier coaster", -86, -262, -11, -104, 1100, West.PierY, t => t.WestCoasterSteps(), -CoasterOffX, -CoasterOffZ).Hi = 60; Put("Pier wheel", 12, -236, 46, -164, 1300, West.PierY, t => t.WestWheelSteps()).Hi = 60;
            Put("Pier stands", -11, West.PierTip, 11, West.PierFoot, 260, West.PierY, t => t.WestStandSteps()).Hi = 60; Put("Pier life", -42, West.PierTip, 42, West.PierFoot, 240, West.PierY, t => t.WestPierLifeSteps()).Hi = 60; Put("Pier end", -13, West.PierTip, 16, -262, 240, West.PierY, t => t.PierEndSteps()).Hi = 60; PlanPierFun(); PlanWestShore(); PlanShoreLife(); PlanRoadLife(); Put("Footbridge", -304, -46, -296, 48, 420, 0, t => t.WestFootbridgeSteps());
            // Houses on the sand, four to a piece.
            for (int i = 0; i < WestHomes; i += 4) { int n = i; float a = HomeX(Mathf.Min(i + 3, WestHomes - 1)), b = HomeX(i), hz = HomeZ(i); Put("Beach houses " + n, a - 10, hz - 45, b + 10, hz - 16, 820, 0, t => t.WestHomeSteps(n)).Hi = 1e5f; }
            foreach (var h in WestEstate.Homes) if (h.Look == "beach") PutCourt(h, h.Court, 1, 9.6f);
            yield return null; PlanWestEdge(); PlanWestRamps(); yield return null;
            // The beach, sixty metres at a time, and what grows on the bluffs.
            for (int i = -18; i < 104; i++) { int n = i; float x1 = -60 * i, x0 = x1 - 60; if (x1 > West.DumeX0 - 30 && x0 < West.DumeX1 + 30) continue; float c = West.C(x0 + 30); Put("Beach " + n, x0, c - 125, x1, c - 46, 330, 0, t => t.WestBeachSteps(n)); }
            for (int i = -5; i < 62; i++) { int n = i; float x1 = -100 * i, x0 = x1 - 100, c = West.C(x0 + 50); Put("Bluffs " + n, x0, c + 12, x1, c + 60, 360, 0, t => t.WestBluffSteps(n)); }
            for (int i = 0; i < 48; i++) { int n = i; float x1 = 60 - 130 * i, x0 = x1 - 130, c = West.C(x0 + 65); Put("Highway side " + n, x0, c - 18, x1, c + 18, 520, 0, t => t.WestHighwaySteps(n)); }
            Put("Beach lot pier", -186, -40, -94, -15, 420, 0, t => t.WestLotSteps(Rect.MinMaxRect(-184, -39, -129, -17), 0, 0)); Put("Beach lot Will Rogers", -960, -48, -872, -18, 420, 0, t => t.WestLotSteps(new Rect(-924, -39, 50, 21), 0, West.C(-900) - 4));
            Put("Tunnel", West.TubeX - 30, West.PortalZ - 12, West.TubeX + 30, West.TubeEnd + 4, 700, 0, t => t.WestTubeSteps()).First = 300;
            Put("Road works", West.NorthEnd - 40, West.C(West.NorthEnd) - 20, West.NorthEnd + 30, West.C(West.NorthEnd) + 24, 500, 0, t => t.WestClosedSteps());
        }

        // ---------- Always there: land, sea and the city on the horizon ----------

        /// What of the always-there part is being made, for the test drive's list of slow steps.
        public static string WestStage = "";

        IEnumerator WestFarSteps(Transform holder)
        {
            WestStage = "far blocks";
            for (int i = -1; i < 8; i++)
            {
                var line = new FarRow(); farRows.Add(line);
                for (int row = 0; row < WestRowZ.Length; row++)
                {
                    var k = new Kit { Chart = true }; line.Of.Add("block" + i + "-" + row); farRowOf["block" + i + "-" + row] = line; var town = FarTownFor("monica" + (i + 1) / 3, "block" + i + "-" + row);
                    foreach (var (foot, look, floors, streets, joined, seed) in WestBlock(i, row)) { FarHouse(k, foot, look, floors, joined, seed); FarHouse(line.Kit, foot, look, floors, joined, seed); FarHouse(town, foot, look, floors, joined, seed, West.TownY); }
                    var steps = k.BuildSteps(holder, "Far block", true, true); while (steps.MoveNext()) yield return null; k.Built.transform.localPosition = V(0, West.TownY, 0); westFar["block" + i + "-" + row] = k.Built;
                }
            }
            // Behind 5th Street Los Angeles begins (WestLA.cs). South of both the flat city goes on into the haze.
            var rng = new System.Random(26);
            {
                // South of the pier, on both sides of the highway's cut: low blocks, so the cut runs through a town.
                var k = new Kit { Chart = true };
                foreach (var (x0, x1, z0) in new[] { (112f, 176f, 118f), (256f, 420f, 118f) })
                    for (float z = z0; z < 390; z += 34)
                        for (float x = x0; x + 24 < x1; x += 27) FarHouse(k, new Rect(x, z, 22 + rng.Next(4), 18 + rng.Next(7)), WestLow[rng.Next(6)], 1 + rng.Next(3), 0, rng.Next(400), West.Ground(x + 12, z + 10) - West.TownY - 1);
                var steps = k.BuildSteps(holder, "South side", false, true); while (steps.MoveNext()) yield return null; k.Built.transform.localPosition = V(0, West.TownY, 0);
            }
            { var venice = VeniceFar(holder); while (venice.MoveNext()) yield return null; var village = VillageFar(holder); while (village.MoveNext()) yield return null; var malibu = MalibuFar(holder); while (malibu.MoveNext()) yield return null; var towns = FarTownSteps(holder); while (towns.MoveNext()) yield return null; var desert = DesertFar(holder); while (desert.MoveNext()) yield return null; }
            {
                var k = new Kit { Chart = true }; string[] wall = { "#D9CDB9", "#E6DFD0", "#C9B49A", "#BFC4C6", "#D8B79A", "#EFE8DA" }; string[] roof = { "#B0603F", "#8C8478", "#A8A296", "#7E6A58" }; var leaf = new[] { Pt("#5E7A44", 0.1f), Pt("#6F8A4C", 0.1f), Pt("#4F6B3E", 0.1f) };
                WestStage = "horizon"; for (int i = 0; i < 900; i++)
                {
                    float x = 470 + (float)rng.NextDouble() * 2300, z = 420 + (float)rng.NextDouble() * 3700, y = West.Ground(x, z) - 0.5f; if (West.InLA(x, z, 30)) continue; float w = 10 + rng.Next(22), d = 9 + rng.Next(16), h = rng.Next(14) == 0 ? 18 + rng.Next(30) : 5 + rng.Next(7);
                    k.Block(Pt(wall[rng.Next(6)], 0.2f), V(x, y, z), V(w, h, d), 0, 0.5f, false); k.Block(Pt(roof[rng.Next(4)], 0.15f), V(x, y + h, z), V(w + 0.6f, 0.7f, d + 0.6f)); if (i % 2 == 0) k.Dome(leaf[i % 3], V(x + w * 0.7f, y + 1, z + 3), 5, 7, 6, 2);
                    if (i % 60 == 59) yield return null;
                }
                var steps = k.BuildSteps(holder, "City to the horizon", false, true); while (steps.MoveNext()) yield return null;
            }
            // Homes in the hills over the highway.
            {
                WestStage = "hills";
                var k = new Kit { Chart = true }; var leaf = new[] { Pt("#58713F", 0.1f), Pt("#667F49", 0.1f), Pt("#4A6238", 0.1f) };
                for (int i = 0; i < 700; i++)
                {
                    float x = -1020 - (float)rng.NextDouble() * 5400, z = West.C(x) + 360 + (float)rng.NextDouble() * 900, y = West.Ground(x, z); if (West.RoadAt(x, z, i % 3 == 0 ? 85 : 60) != null || West.InVillage(x, z, 30) || West.InLA(x, z, 30)) continue;
                    if (i % 3 == 0) { float w = 14 + rng.Next(10); k.Block(Pt(i % 2 == 0 ? "#EFE9DD" : "#D8CDB9", 0.2f), V(x, y - 3, z), V(w, 9 + rng.Next(4), 12), 0, 0.5f, false); k.Block(Pt(i % 4 == 0 ? "#A8603F" : "#7C776E", 0.15f), V(x, y + 6 + i % 4, z), V(w + 1.4f, 0.6f, 13.4f)); k.Box(FarPane, V(x, y + 3, z - 6.05f), V(w * 0.8f, 2.6f, 0.05f)); }
                    for (int j = 0; j < 3; j++) { float tx = x + rng.Next(-24, 24), tz = z + rng.Next(-24, 24); if (West.RoadAt(tx, tz, 55) == null) k.Dome(leaf[(i + j) % 3], V(tx, West.Ground(tx, tz) - 0.5f, tz), 3 + rng.Next(3), 4 + rng.Next(5), 6, 2); }
                    if (i % 40 == 39) yield return null;
                }
                // The hills round the Valley: oaks and brush on every slope, houses on the Hollywood side.
                var dice = new System.Random(77); float D(float q0, float q1) => q0 + (float)dice.NextDouble() * (q1 - q0);
                foreach (var (x0, x1, z0, z1, many, built) in new[] { (-1680f, -1330f, 620f, 3560f, 620, true), (-2500f, -2270f, 1600f, 3560f, 260, false), (-3010f, -2705f, 1560f, 3500f, 380, false) })
                    for (int i = 0; i < many; i++)
                    {
                        if (Pace.Long) yield return null; float x = D(x0, x1), z = D(z0, z1), y = West.Ground(x, z); if (y < West.TownY + 3 || West.InLA(x, z, 24) || x > -1700 && x < -1520 && (z > 2230 && z < 2480 || z > 2760 && z < 2940) || West.RoadAt(x, z, 36) != null) continue;
                        if (built && i % 6 == 0 && West.RoadAt(x, z, 60) == null) { float w = D(13, 22); k.Block(Pt(i % 4 == 0 ? "#EFE9DD" : "#D8CDB9", 0.2f), V(x, y - 5, z), V(w, 11 + i % 4, 12), 0, 0.5f, false); k.Block(Pt(i % 5 == 0 ? "#A8603F" : "#7C776E", 0.15f), V(x, y + 6 + i % 4, z), V(w + 1.4f, 0.6f, 13.4f)); foreach (int e in new[] { -1, 1 }) k.Box(FarPane, V(x, y + 3.4f, z + e * 6.05f), V(w * 0.8f, 2.6f, 0.05f)); }
                        for (int j = 0; j < 4; j++) { float tx = x + D(-20, 20), tz = z + D(-20, 20), ty = West.Ground(tx, tz); if (ty < West.TownY + 2 || West.RoadAt(tx, tz, 30) != null) continue; float s = D(1.6f, 4.2f); k.Dome(leaf[(i + j) % 3], V(tx, ty - 0.9f, tz), s, s * D(0.8f, 1.4f) + 0.6f, 6, 2); }
                    }
                var steps = k.BuildSteps(holder, "Hills", false, true); while (steps.MoveNext()) yield return null;
            }
        }

        static void FarHouse(Kit k, Rect foot, int look, int floors, int joined, int seed, float y = 0)
        {
            var s = LookOf(look); Shaft(k, s, foot, y, 1, seed + 1, 0, false); if (s.Cell.y < ShopTall) k.Block(s.Stone, V(foot.center.x, y + s.Cell.y - 0.05f, foot.center.y), V(foot.width, ShopTall - s.Cell.y + 0.08f, foot.height), 0, 0.5f, false); Shaft(k, s, foot, y + ShopTall, floors, seed, joined, false); float top = y + ShopTall + floors * s.Cell.y; if (s.Top >= Crown.Front) { FarSnowRoof(k, s, foot, top, s.Top == Crown.Gable); return; }
            k.Block(s.Stone, V(foot.center.x, top, foot.center.y), V(foot.width + 0.3f, 0.7f, foot.height + 0.3f)); if (floors > 3) k.Block(Pt("#8D959B", 0.3f), V(foot.center.x, top + 0.7f, foot.center.y), V(foot.width * 0.4f, 2.6f, foot.height * 0.4f));
        }

        // ---------- Santa Monica ----------

        /// A grown street tree, its trunk clear of people's heads.
        void StreetTree(Vector3 at, int seed)
        {
            trunks.Add(new Vector2(at.x, at.z));
            var go = new GameObject("Street tree").transform; go.SetParent(root, false); go.localPosition = at; go.localRotation = Quaternion.Euler(0, seed * 47 % 360, 0);
            Trees.Grow(go, Trees.Kind.Linden, V(4.6f, 7.5f + Mathf.Abs(seed) % 3 * 0.5f, 4.6f), seed); if (parcel != null) Grove.Take(go.gameObject);
        }

        // ---------- Palisades Park ----------

        IEnumerator WestParkSteps(int i)
        {
            float x1 = West.StreetX(i), x0 = x1 - 100; var k = new Kit { Chart = true }; var lit = new Kit(); var fronts = OpenFronts(Rect.MinMaxRect(x0, 26, x1, 56)); fronts.Pick = WestPick; float Y(float x, float z) => West.Ground(x, z) - West.TownY; bool Free(float x, float z, float r) => Mathf.Abs(Y(x, z)) < 0.5f && West.RoadAt(x, z, r + 1.5f) == null && Mathf.Abs(x + 300) > 2.4f + r && Mathf.Abs(x) > 6.5f + r;
            // A winding path of pale decomposed granite, two rows of old palms, lamps and benches facing the sea.
            var path = Sf("gravel", "#D9CBAE"); float Mid(float x) => 48.5f + Mathf.Sin(x * 0.045f) * 1.6f;
            for (float x = x0; x < x1; x += 2.5f) if (Pace.Long) { yield return null; x -= 2.5f; } else if (Free(x, Mid(x), 1.5f)) k.Quad(path, V(x, 0.03f, Mid(x) - 1.6f), V(x, 0.03f, Mid(x) + 1.6f), V(x + 2.5f, 0.03f, Mid(x + 2.5f) + 1.6f), V(x + 2.5f, 0.03f, Mid(x + 2.5f) - 1.6f), new Vector2(x, 0) / 2, new Vector2(x, 3.2f) / 2, new Vector2(x + 2.5f, 3.2f) / 2, new Vector2(x + 2.5f, 0) / 2);
            for (float x = x0 + 4; x < x1; x += 11) { if (Pace.Long) yield return null; if (Free(x, 53.6f, 0.8f)) Palm(V(x, 0, 53.6f), 13 + (int)Mathf.Abs(x) % 4); if (Free(x + 5, 44.6f, 0.8f)) Palm(V(x + 5, 0, 44.6f), 11 + (int)Mathf.Abs(x) % 5); }
            yield return null;
            // The rough concrete-log fence along the edge.
            var log = Sf("concrete", "#A89A84"); float last = float.NaN, lx = 0;
            for (float x = x0; x <= x1 + 0.1f; x += 2.5f)
            {
                if (Pace.Long) yield return null; float z = 46; while (z > 28 && Y(x, z - 0.8f) > -0.25f) z -= 0.4f; z += 0.5f; bool ok = Free(x, z, 0.6f) && z < 45.5f;
                if (ok) { k.Tube(log, V(x, -0.2f, z), V(x, 1.05f, z), 0.09f, 7); if (!float.IsNaN(last)) foreach (float y in new[] { 0.45f, 0.9f }) k.Tube(log, V(lx, y, last), V(x, y, z), 0.065f, 7, false); }
                // Where the rail runs at a slant it blocks in steps, not as one big square.
                if (ok && !float.IsNaN(last)) { int n = Mathf.Max(1, (int)(Mathf.Abs(z - last) / 0.9f)); for (int j = 0; j < n; j++) { float za = Mathf.Lerp(last, z, j / (float)n), zb = Mathf.Lerp(last, z, (j + 1f) / n); Solids.Add(Rect.MinMaxRect(Mathf.Lerp(lx, x, j / (float)n), Mathf.Min(za, zb) - 0.15f, Mathf.Lerp(lx, x, (j + 1f) / n), Mathf.Max(za, zb) + 0.15f)); } }
                if (ok) { last = z; lx = x; } else last = float.NaN;
            }
            for (float x = x0 + 9; x < x1; x += 20) if (Free(x, 51.2f, 0.5f)) GlobeLamp(k, V(x, 0, 51.2f), 3.9f);
            fronts.Details.Add(d =>
            {
                var p = PenAt(d, Vector3.zero);
                for (float x = x0 + 6; x < x1; x += 14) { if (Free(x, 43.4f, 1)) Bench(p, x, 43.4f, 0); if (Free(x + 6, 51.5f, 1.2f)) { Agave(p, x + 6, 51.5f, 1.0f, (int)x); Shrub(p, x + 7.4f, 51.9f, 0.5f, "6F8F4A", "#E07FA0", (int)x); Shrub(p, x + 4.8f, 52, 0.42f, "5B8B45", "#F0B03C", (int)x + 4); } }
            });
            if (i == 1) Rose(k, lit);
            var close = CloseFrontsSteps(fronts, k, lit, "Park"); while (close.MoveNext()) yield return null;
            void Rose(Kit kk, Kit ll) { var wood = Sf("timber", "#8E7250"); for (int a = 0; a < 6; a++) { float x = -150 + a * 2.4f; foreach (float z in new[] { 50.4f, 53 }) kk.Box(wood, V(x, 1.35f, z), V(0.16f, 2.7f, 0.16f)); kk.Box(wood, V(x, 2.78f, 51.7f), V(0.14f, 0.18f, 3.6f), 0, 0.5f, true, true); } foreach (float z in new[] { 50.4f, 53 }) kk.Box(wood, V(-144, 2.62f, z), V(12.6f, 0.16f, 0.12f), 0, 0.5f, true, true); }
        }

        // ---------- Houses ----------

        const int WestHomes = 68;
        /// Where the houses stand: a stretch from Broadway to California, then up to the canyon.
        static float HomeX(int i) => i < 18 ? -206 - i * 19.5f : i < 28 ? -640 - (i - 18) * 19.5f : i < 52 ? -3440 - (i - 28) * 19.5f : -4310 - (i - 52) * 19.5f;     // then Carbon Beach and the Colony
        static float HomeZ(int i) => i < 28 ? 0 : West.C(-4000);
        static HomeLot ShoreLot(int i) => i % 3 == 0 ? HillLots[0][(i * 7 + 2) % 10] : i % 3 == 1 ? HillLots[1][(i * 3 + 1) % 10] : HillLots[2][(i * 5 + 4) % 10];

        FrontGarage WestHouse(HomeLot lot, string kind, Vector3 at, float yaw, WestEstate.House own = null)
        {
            Dictionary<string, string> paint = null; if (lot.Paint != null && lot.Paint.Length > 0) { paint = new Dictionary<string, string>(); for (int i = 0; i + 1 < lot.Paint.Length; i += 2) paint[lot.Paint[i]] = lot.Paint[i + 1]; }
            var h = Malibu(lot.Model + "-" + kind, root, at, yaw, lot.Flip, paint); if (h == null) return null; var (half, top) = HouseSize[lot.Model];
            var far = Deep(h.transform, "Far"); if (far != null) { far.SetParent(root, true); if (parcel != null) { /* only one of the two at a time, also when you turn up right in front of it */ far.gameObject.SetActive(false); parcel.Swaps.Add((h, far.gameObject, at, 105)); } }
            if (kind == "beach") Slats(root, at, half, BeachDeck[lot.Model].deck); else if (yaw < 90) BackSlats(root, at, half, BeachDeck[lot.Model].deck);
            float z0 = yaw < 90 ? at.z - 25.5f : at.z - 0.2f, z1 = yaw < 90 ? at.z + 0.2f : at.z + 25.5f;
            // Some are shallower than their lot: what stops you ends where the house does.
            float b0 = 1e9f, b1 = -1e9f; foreach (var f in h.GetComponentsInChildren<MeshFilter>(true)) { if (f.sharedMesh == null) continue; var m = root.worldToLocalMatrix * f.transform.localToWorldMatrix; var b = f.sharedMesh.bounds; for (int i = 0; i < 8; i++) { float z = m.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents, V((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1))).z; b0 = Mathf.Min(b0, z); b1 = Mathf.Max(b1, z); } }
            if (b1 > b0) { z0 = Mathf.Max(z0, b0); z1 = Mathf.Min(z1, b1); }
            FrontGarage garage = null;
            if (kind == "beach" || yaw < 90)
            {
                // What stops you ends with the deck; only its stairs come further out onto the sand.
                var (deck, stairs) = BeachDeck[lot.Model]; float sx = at.x + (lot.Flip ? -stairs : stairs);
                Solids.Add(Rect.MinMaxRect(sx - 1.1f, z0, sx + 1.1f, at.z - deck)); if (own != null) { garage = OpenGarage(own, lot, h, at, half, at.z - deck, z1, kind == "beach" ? 0.095f : 0.125f); } else Solids.Add(Rect.MinMaxRect(at.x - half, at.z - deck, at.x + half, z1));
            }
            else Solids.Add(Rect.MinMaxRect(at.x - half, z0, at.x + half, z1));
            Roofs.Add((Rect.MinMaxRect(at.x - half, z0, at.x + half, z1), at.y + top)); Map.Add((Rect.MinMaxRect(at.x - half, z0, at.x + half, z1), Shapes.Hex("#EFE9DD"), 3)); return garage;
        }

        IEnumerator WestHomeSteps(int from)
        {
            var k = new Kit { Chart = true };
            for (int i = from; i < Mathf.Min(from + 4, WestHomes); i++)
            {
                float x = HomeX(i); if (Mathf.Abs(x + 300) < 12) { for (int j = 0; j < 14; j++) k.Box(Sf("timber", "#A8906F"), V(x + 5, 0.05f, -20 - j * 2), V(2.4f, 0.06f, 1.8f)); continue; }
                float hz = HomeZ(i); if (WestEstate.CourtAt(V(x, 0, hz - 17)) != null) continue; var garage = WestHouse(ShoreLot(i), "beach", V(x, 0, hz - 17), 0, WestEstate.ForSale(V(x, 0, hz - 17))); yield return null; if (garage != null) { var inside = FrontGarageSteps(garage, ShoreLot(i).Model); while (inside.MoveNext()) yield return null; }
                k.Box(Sf("slabs", "#D8D2C6"), V(x, 0.05f, hz - 16), V(18.6f, 0.08f, 2.1f));
            }
            var steps = k.BuildSteps(root, "Aprons", false, true); while (steps.MoveNext()) yield return null;
        }

        // ---------- The beach and the bluffs ----------

        static readonly float[] BeachFrom = { 10, 90, 180, 380, 440, 10, 500, 180 };
        IEnumerator WestBeachSteps(int i)
        {
            // The beach at Palm Shores, moved here a stretch at a time: its own x and z are kept so its towers and courts fit.
            int pick = ((i % 8) + 8) % 8; float a = BeachFrom[pick], b = a + 60, x0 = -60 * i - 60, c = West.C(x0 + 30); var shift = V(x0 - a, 0, 560 + c); bool pier = x0 < 60 && x0 + 60 > -100 || x0 + 60 > 765 && x0 < 835 || x0 < -3900 && West.MalibuKeep(x0, x0 + 60);
            var hold = new GameObject("Sand").transform; hold.SetParent(root, false); parcel.Hold = root = hold;
            var k = new Kit { Chart = true }; var lit = new Kit(); var fronts = OpenFronts(Rect.MinMaxRect(a, -686, b, -606)); fronts.Shift = shift;
            int s0 = Solids.Count; if (!pier) BeachCamps(k, fronts, a, b, i + 40); yield return null;
            foreach (float l in LifeguardX) if (!pier && l >= a && l < b) LifeguardTower(k, fronts, V(l, 0, -668), i); foreach (float v in new[] { 110f, 160f }) if (!pier && v >= a && v < b) VolleyCourt(k, fronts, V(v, 0, -676), v < 130); yield return null;
            // The bike path down the whole coast.
            var way = Sf("concrete", "#CFC7B6"); var line = Pt("#F2B92E", 0.2f);
            for (int j = 0; j < 15; j++) { float x = a + j * 4, z0 = -610.5f + West.C(x0 + j * 4) - c, z1 = -610.5f + West.C(x0 + j * 4 + 4) - c; k.Quad(way, V(x, 0.05f, z0 - 2.2f), V(x, 0.05f, z0 + 2.2f), V(x + 4, 0.05f, z1 + 2.2f), V(x + 4, 0.05f, z1 - 2.2f), new Vector2(x, 0) / 2, new Vector2(x, 4.4f) / 2, new Vector2(x + 4, 4.4f) / 2, new Vector2(x + 4, 0) / 2); if (j % 2 == 0) k.Quad(line, V(x, 0.06f, z0 - 0.06f), V(x, 0.06f, z0 + 0.06f), V(x + 2.4f, 0.06f, z0 + 0.06f), V(x + 2.4f, 0.06f, z0 - 0.06f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); }
            if (!pier) for (int j = 0; j < 3; j++) Palm(V(a + 8 + j * 22, 0, -614.5f), 8 + (i + j & 3));
            var close = CloseFrontsSteps(fronts, k, lit, "Beach"); while (close.MoveNext()) yield return null;
            parcel.Hold = null; hold.localPosition = shift; for (int s = s0; s < Solids.Count; s++) { var r = Solids[s]; r.x += shift.x; r.y += shift.z; Solids[s] = r; } fronts.Area = new Rect(fronts.Area.x + shift.x, fronts.Area.y + shift.z, fronts.Area.width, fronts.Area.height);
        }

        static readonly List<Mesh[]> scrub = new List<Mesh[]>();

        /// A band of low plants, six metres along the hill and not much deeper than one bush.
        static List<Trees.Spot> ScrubSpots(int g)
        {
            var rng = new System.Random(g * 17 + 5); float R(float a, float b) => a + (float)rng.NextDouble() * (b - a); var l = new List<Trees.Spot>();
            for (int n = 0; n < 5; n++) l.Add(new Trees.Spot { Kind = n == g ? Trees.Kind.Bloom : n % 3 == 2 ? Trees.Kind.Meadow : Trees.Kind.Shrub, Which = n + g, At = V(-2.6f + n * 1.3f + R(-0.3f, 0.3f), 0, R(-0.35f, 0.35f)), Yaw = R(0, 360), Size = R(0.6f, 1.25f) });
            return l;
        }

        IEnumerator WestBluffSteps(int i)
        {
            float x1 = -100 * i, x0 = x1 - 100; var k = new Kit { Chart = true }; var rng = new System.Random(i * 31 + 900);
            if (Trees.Material != null)
            {
                // Coyote brush and sage in bands along the slope: each stand follows the hill, so nothing hangs in the air.
                while (scrub.Count < 4) { scrub.Add(Trees.Clump("Scrub " + scrub.Count, ScrubSpots(scrub.Count))); yield return null; }
                for (int n = 0; n < 58; n++)
                {
                        if (Pace.Long) yield return null; float x = x0 + (float)rng.NextDouble() * 100, d = 17.4f + (float)rng.NextDouble() * 32, z = West.C(x) + d; if (x > 108 && x < 246 || x < -2100 && West.PadAt(x, d) > 0.15f || West.RoadAt(x, z, 5.5f) != null || West.AtMouth(x, z, 3) || Mathf.Abs(x + 300) < 5) continue;
                    float y = West.Ground(x, z), e0 = West.Ground(x - 2, z), e1 = West.Ground(x + 2, z), slope = Mathf.Abs(West.Ground(x, z + 1) - y); if (y > West.Top(x) - 0.4f || slope > 1.7f || Mathf.Abs(e0 - e1) > 1.8f) continue;
                    var go = Trees.Stand(root, scrub[n % 4], V(x, Mathf.Min(y, (e0 + e1) / 2) - 0.12f, z), 0, 0.75f + (float)rng.NextDouble() * 0.5f, "Scrub", 0.3f, 0.1f); go.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(e1 - e0, 4) * Mathf.Rad2Deg);
                    if (n % 8 == 7) yield return null;
                }
            }
            var face = BluffFaceSteps(i, x0, x1); while (face.MoveNext()) yield return null;
            // Fallen rock along the foot, held back by the highway's low concrete wall.
            var wall = Sf("concrete", "#C4BEB0");
            for (float x = x0; x < x1; x += 4) { if (Pace.Long) yield return null; var m = V(x + 2, 0, West.C(x + 2) + 15.4f); if (x > 92 || West.RoadAt(m.x, m.z, 2.5f) is West.Road r && r != West.Pch || West.Top(x) < 8 || x < -2100 && West.PadAt(x + 2, 17) > 0.15f) continue; float yaw = Mathf.Atan2(West.C(x + 4) - West.C(x), 4) * Mathf.Rad2Deg; k.Block(wall, m, V(4.02f, 0.5f, 0.62f), -yaw); k.Block(wall, m + Vector3.up * 0.5f, V(4.02f, 0.42f, 0.26f), -yaw); if (rng.Next(3) == 0) Boulder(k, V(m.x, -0.05f, m.z + 1.3f), 0.5f, 0.45f, rng.Next(99), "#B79A6C"); }
            var steps = k.BuildSteps(root, "Bluff", true, true); while (steps.MoveNext()) yield return null;
        }

        static Material bluffStone; static Material BluffStone => bluffStone != null ? bluffStone : bluffStone = Surf.Get("rock", "#CDA873", 1);
        /// The sandstone that rain has cut into ribs and gullies, standing out of the loose earth, with sage and buckwheat in the hollows.
        IEnumerator BluffFaceSteps(int i, float x0, float x1)
        {
            const int Nu = 73, Nv = 15; var at = new Vector3[Nu, Nv]; var room = new float[Nu]; float step = (x1 - x0) / (Nu - 1); bool any = false; for (int c = 0; c < Nu; c++)
            {
                if (Pace.Long) yield return null; float x = x0 + c * step, mid = West.C(x), top = West.Top(x), far = 0; bool ok = top > 9 && !(x > 100 && x < 254); for (float d = 20; ok && d < 50; d += 1.5f) if (West.Ground(x, mid + d) > top - 0.7f) { far = d; break; }
                ok &= far > 22; for (float d = 18; ok && d <= far; d += 5) ok = West.RoadAt(x, mid + d, 6.5f) == null && !West.AtMouth(x, mid + d, 5) && !(x < -2100 && West.PadAt(x, d) > 0.1f); ok &= Mathf.Abs(x + 300) > 6; if (!ok) far = 30; room[c] = ok ? 1 : 0; any |= ok;
                for (int j = 0; j < Nv; j++) { float d = Mathf.Lerp(17.8f, far, j / (Nv - 1f)), z = mid + d; at[c, j] = V(x, ok ? West.Ground(x, z) : -3, z); }
            }
            if (!any) yield break; var pile = new SnowPile(); float Room(int c) { float m = 1; for (int q = -4; q <= 4; q++) m = Mathf.Min(m, room[Mathf.Clamp(c + q, 0, Nu - 1)] + Mathf.Abs(q) / 5f); return m; } float P(float u, float v) => Mathf.PerlinNoise(u + 310, v + 120);
            float Out(float x, float y, float t) { float bend = x + (P(x * 0.05f, y * 0.12f) - 0.5f) * 5, rib = 1 - Mathf.Abs(2 * P(bend * 0.19f, y * 0.035f) - 1), fine = 1 - Mathf.Abs(2 * P(bend * 0.55f, y * 0.09f + 40) - 1), bed = Mathf.Repeat(y / 2.6f + P(x * 0.03f, 9) * 2, 1); return (rib * rib * 1.55f + fine * fine * 0.4f + (bed < 0.3f ? 0.22f : 0) - 0.85f) * Mathf.Clamp01(Mathf.Min(t, 1 - t) * 5) - 0.12f; }
            pile.Sheet(Nu, Nv, (c, j) => { var p = at[c, j]; float t = j / (Nv - 1f), m = Room(c), o = Mathf.Lerp(-0.9f, Out(p.x, p.y, t), m); return p + V(0, 0.62f, -0.78f) * o; }, V(0, 0.6f, -0.8f)); pile.Build(root, BluffStone, "Sandstone"); yield return null;
            // Low growth where the earth stays.
            var k = new Kit { Chart = true }; var rng = new System.Random(i * 77 + 41); float R() => (float)rng.NextDouble(); string[,] hue = { { "#8C9A78", "#9DAA88", "#74835F" }, { "#6F8A4A", "#82A05A", "#5C743C" }, { "#A58A5C", "#B79C6C", "#8C7148" } };
            for (int n = 0; n < 95; n++)
            {
                if (Pace.Long) yield return null; int c = rng.Next(1, Nu - 1); float t = 0.05f + R() * 0.93f, q = t * (Nv - 1); int j = (int)q; if (room[c] < 1) continue; var p = Vector3.Lerp(at[c, j], at[c, Mathf.Min(j + 1, Nv - 1)], q - j); float o = Out(p.x, p.y, t); if (o > 0.25f) continue; p += V(0, 0.62f, -0.78f) * Mathf.Max(0, o); float r = 0.32f + R() * 0.5f; int h = n % 7 == 0 ? 2 : n % 2; for (int b = 0; b < 15; b++) { float a = R() * 6.28f, u = Mathf.Sqrt(R()), up = (1 - u * u * 0.7f) * (0.15f + 0.85f * R()); LeafBit(k, Pt(hue[h, b % 3], 0.1f), p + V(Mathf.Cos(a) * u * r, up * r * 0.95f, Mathf.Sin(a) * u * r), r * (0.17f + R() * 0.1f), R() * 90 - 45, a * -57.3f + 90, R() * 360); }
                if (n % 9 == 0) for (int b = 0; b < 6; b++) { float a = R() * 6.28f; var f = p + V(Mathf.Cos(a) * r * 0.6f, r * (0.8f + R() * 0.5f), Mathf.Sin(a) * r * 0.6f); LeafBit(k, Pt(n % 2 == 0 ? "#D8569A" : "#E8C84A", 0.2f), f, 0.07f, 40, a * 57, 0); }
            }
            var up2 = k.BuildSteps(root, "Bluff brush", false, true); while (up2.MoveNext()) yield return null;
        }

        // ---------- Beside the highway ----------

        IEnumerator WestHighwaySteps(int i)
        {
            float x1 = 60 - 130 * i, x0 = x1 - 130; var k = new Kit { Chart = true };
            for (float x = x0 + 12; x < x1; x += 43) { float c = West.C(x); var over = V(0, 0, -1); if (West.RoadAt(x, c + 13.4f, 0.5f) is var r && (r == null || r == West.Pch)) RoadLamp(k, V(x, 0.12f, c + 13.5f), over, 9.4f); }
            var steel = Pt("#A9B0B4", 0.6f); void Post(float x, float z) { k.Tube(steel, V(x, 0, z), V(x, 3.4f, z), 0.045f, 8); }
            if (i % 4 == 1) { float x = x0 + 60, z = West.C(x) + 13.6f; Post(x, z); Sign(V(x - 0.06f, 3, z), 270, "1", "#1F6B45", 0.75f, 0.75f, root); Sign(V(x - 0.06f, 2.35f, z), 270, "PACIFIC COAST HWY", "#1F6B45", 1.9f, 0.42f, root); }
            if (i % 4 == 2) { float x = x0 + 40, z = West.C(x) - 13.6f; Post(x, z); Sign(V(x + 0.06f, 3, z), 90, "SPEED LIMIT 45", "#30343A", 0.9f, 1.0f, root); }
            foreach (var (at, name) in new[] { (-775f, "California Incline"), (-900f, "Channel Rd"), (-1720f, "Sunset Blvd"), (-2300f, "Topanga Canyon Blvd"), (-4262f, "Cross Creek Rd"), (-4450f, "Webb Way"), (-4640f, "Malibu Canyon Rd"), (-5090f, "John Tyler Dr") }) if (at >= x0 && at < x1) foreach (int e in new[] { -1, 1 }) Signal(k, V(at + e * 13, 0.1f, West.C(at) - e * 13.4f), e, name);
            var steps = k.BuildSteps(root, "Highway side", true, true); while (steps.MoveNext()) yield return null;
        }

        /// A signal on its arm over the highway, with the cross street's name. PCH has the green.
        void Signal(Kit k, Vector3 at, int e, string street)
        {
            var steel = Pt("#8E959A", 0.55f); var dark = Pt("#23262A", 0.4f); k.Cyl(steel, at, 0.16f, 6.4f, 10, true, 0.5f, 0.11f); var tip = at + V(0, 6.6f, e * 9); k.Tube(steel, at + V(0, 6.1f, 0), tip, 0.09f, 8, true, 0.05f);
            foreach (float u in new[] { 0.5f, 0.95f }) { var c = Vector3.Lerp(at + V(0, 6.1f, 0), tip, u); k.Box(dark, c + V(e * 0.12f, -0.1f, 0), V(0.24f, 1.05f, 0.36f), 0, 0.5f, true, true); for (int j = 0; j < 3; j++) k.Box(j == 2 ? Shapes.Glow(Shapes.Hex("#4BE38A")) : Pt(j == 0 ? "#5A1C1C" : "#5A4A1A", 0.5f), c + V(e * 0.25f, 0.22f - j * 0.32f, 0), V(0.03f, 0.22f, 0.22f), 0, 0.5f, true, true); }
            var s = Vector3.Lerp(at + V(0, 6.1f, 0), tip, 0.72f); Sign(s + V(e * 0.12f, 0.1f, 0), e > 0 ? 90 : 270, street.ToUpper(), "#1F5FA8", 2.6f, 0.5f, root);
        }

        IEnumerator WestLotSteps(Rect r, float dx, float dz)
        {
            var k = new Kit { Chart = true }; var lit = new Kit(); r = new Rect(r.x + dx, r.y + dz, r.width, r.height); var fronts = OpenFronts(r); fronts.Pick = WestPick; CoastLot(k, lit, fronts, r); yield return null; Sign(V(r.xMax - 4, 2.6f, r.yMax + 0.6f), 180, "BEACH PARKING", "#1F6FB2", 2.6f, 0.6f, root); k.Tube(Pt("#A9B0B4", 0.6f), V(r.xMax - 4, 0, r.yMax + 0.5f), V(r.xMax - 4, 2.9f, r.yMax + 0.5f), 0.05f, 8);
            var close = CloseFrontsSteps(fronts, k, lit, "Lot"); while (close.MoveNext()) yield return null;
        }

        IEnumerator WestClosedSteps()
        {
            // Where the slide took the highway: barriers, cones, a sign, and the hillside across the road.
            var k = new Kit { Chart = true }; float x = West.NorthEnd + 4, c = West.C(x); var wall = Sf("concrete", "#C4BEB0"); string[] tape = { "#F08A2E", "#FBF8F0" };
            for (int i = -6; i <= 6; i++) { var m = V(x, 0, c + i * 2.3f); Solids.Add(new Rect(x - 0.35f, m.z - 1.2f, 0.7f, 2.4f)); k.Block(wall, m, V(0.62f, 0.5f, 2.2f)); k.Block(wall, m + Vector3.up * 0.5f, V(0.26f, 0.45f, 2.2f)); if (i % 2 == 0) for (int j = 0; j < 8; j++) k.Box(Pt(tape[j % 2], 0.4f), m + V(1.6f, 1.05f, -0.9f + j * 0.25f), V(0.05f, 0.24f, 0.25f), 0, 0.5f, true, true); }
            for (int i = 0; i < 9; i++) { var p = V(x + 6 + i * 2.2f, 0.03f, c - 10 + i * 2.4f); k.Cyl(Pt("#F0702A", 0.35f), p, 0.19f, 0.72f, 12, true, 0.5f, 0.03f); k.Cyl(Pt("#F0702A", 0.35f), p, 0.27f, 0.04f, 4); }
            Sign(V(x + 2.2f, 2.6f, c + 5), 90, "SLIDE AREA  ROAD CLOSED", "#D9641E", 6.4f, 1.2f, root); foreach (float z in new[] { 2.2f, 7.8f }) k.Tube(Pt("#8E959A", 0.5f), V(x + 2.1f, 0, c + z), V(x + 2.1f, 3.2f, c + z), 0.06f, 8);
            var rng = new System.Random(5); for (int i = 0; i < 70; i++) { float bx = x - 4 - (float)rng.NextDouble() * 30, bz = c - 12 + (float)rng.NextDouble() * 28; Boulder(k, V(bx, -0.2f, bz), 0.6f + (float)rng.NextDouble() * 1.8f, 0.6f + (float)rng.NextDouble() * 1.4f, i, i % 2 == 0 ? "#B79A6C" : "#A48A60"); if (i % 24 == 23) yield return null; }
            k.Dome(WestScree, V(x - 20, -1, c + 6), 15, 6, 18, 5); var steps = k.BuildSteps(root, "Slide", true, true); while (steps.MoveNext()) yield return null;
        }

        IEnumerator WestTubeSteps()
        {
            var mid = new Way { Name = "I-10 West" }; for (float z = West.PortalZ - 10; z <= West.TubeEnd + 4; z += 2) mid.P.Add(V(West.TubeX, (z > West.PortalZ ? West.TubeY(West.TubeEnd - z) : 0) + 0.3f, z)); mid.S.Add(0); for (int i = 1; i < mid.P.Count; i++) mid.S.Add(mid.S[i - 1] + 2);
            int m = mouths.Count; Tunnel(root, mid, 10, mid.S[mid.S.Count - 1] + 40, "I-10  ·  LOS ANGELES"); mouths.RemoveRange(m, mouths.Count - m); yield return null;
            // The other end is only daylight: nobody gets that far, the road is home by then.
            WestDaylight = Shapes.Box(root, V(West.TubeX, 3.6f, West.TubeEnd + 0.5f), V(27, 7.6f, 0.2f), DaylightPaint != null ? DaylightPaint : (DaylightPaint = new Material(Shapes.Glow(Color.white))), "Daylight").GetComponent<Renderer>();
        }

        public Renderer WestDaylight; static Material DaylightPaint;

        /// What the buildings of a street hide isn't drawn: the same as in the city at home, a whole piece of land at a time.
        public readonly Horizon WestSight = new Horizon { KeepShade = true };
        readonly Dictionary<Parcel, int> westSeen = new Dictionary<Parcel, int>(); readonly List<(Rect foot, float top)> westWalls = new List<(Rect, float)>(); readonly List<Parcel> westGone = new List<Parcel>();

        /// What a piece is made of right now: shops are put out and taken in while it stands.
        static int MadeOf(Parcel p) { int n = p.Root.GetInstanceID(); foreach (CityFronts f in p.Fronts) n = n * 31 + (f.Ready ? f.Made + 1 : 0); return n; }

        /// For the wall scan: everything stays drawn, or what stands behind a building reads as nothing at all.
        public static bool WestHideOff;
        void WestHideTick(Vector3 eye)
        {
            if (WestHideOff) return;
            Grove.Hid ??= (p, wide, top) => Abroad.Here != null && Abroad.Here == Abroad.Coast && I != null && I.WestSight.Behind(p, wide, top);
            bool walls = false; westGone.Clear(); foreach (var p in westSeen.Keys) if (!p.Ready || p.Root == null) westGone.Add(p);
            foreach (var p in westGone) { WestSight.Drop(p); westSeen.Remove(p); walls = true; }
            foreach (var p in WestParcels)
            {
                if (!p.Ready || p.Root == null) continue; int now = MadeOf(p); bool had = westSeen.TryGetValue(p, out int was); if (had && was == now) continue;
                if (had) WestSight.Drop(p); WestSight.Add(p.Root.gameObject, p); westSeen[p] = now; if (!had) walls = true;
            }
            if (walls)
            {
                // Only what's taller than two floors and stands square to the land: its box is then really its walls.
                westWalls.Clear(); foreach (var p in westSeen.Keys) if (Mathf.Abs(Mathf.Sin(p.Yaw * 2 * Mathf.Deg2Rad)) < 0.01f) foreach (var (foot, top) in p.Roofs) if (top > 8) westWalls.Add((p.W(foot), p.At.y + top));
                WestSight.Walls(westWalls);
            }
            WestSight.Look(eye);
        }

        /// Stand-in houses for real ones as you come and go, and the wheel turning.
        public void WestTick(Vector3 me)
        {
            foreach (var p in WestParcels)
            {
                if (!p.Ready) continue;
                foreach (var (near, far, at, within) in p.Swaps) { if (near == null) continue; float d = (p.W(at) - me).magnitude; bool on = near.activeSelf ? d < within + 12 : d < within; if (near.activeSelf != on) { near.SetActive(on); far.SetActive(!on); } }
                foreach (var t in p.Ticks) t(Time.time);
            }
            LandTick(me); WideTick(me); FarTownTick(me); WestHideTick(me); ScrubTick(me);
            if (WestDaylight != null) Shapes.SetColor(WestDaylight.sharedMaterial, RenderSettings.fogColor);
        }
    }
}

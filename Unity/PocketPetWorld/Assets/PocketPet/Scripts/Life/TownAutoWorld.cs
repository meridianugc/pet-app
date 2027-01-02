using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Auto World: the dealership with every brand, on the field between Sidewinder Drift Park and I-10, off Loop 1 West.
    /// A tall glass lobby with a turntable, then a long skylit concourse with a brand's own hall on either side.
    /// A Place: the shell, roof, signs and yard are up from launch (Far); the halls are dressed as you come near (Near).
    /// The trucks and cars themselves come and go with you (LifeAutoWorld.cs).
    public partial class Town
    {
        /// One brand hall: up to eight cars, four down each side wall, noses to the aisle.
        public class BrandHall
        {
            public string Name, Sub, Hex; public int Style; public string[] Kits;
            public int Col, Side;                       // which 20 m bay west of the lobby; +1 north of the concourse, -1 south
            public float X => WorldFirstX - Col * WorldBay;
            /// u along the concourse from the hall's middle, w in from the concourse.
            public Vector3 At(float u, float y, float w) => new Vector3(X + u, y, WorldMidZ + Side * (WorldAisle + w));
            public Rect Floor => Rect.MinMaxRect(X - WorldBay / 2, Side > 0 ? WorldMidZ + WorldAisle : WorldMidZ - WorldAisle - WorldBay, X + WorldBay / 2, Side > 0 ? WorldMidZ + WorldAisle + WorldBay : WorldMidZ - WorldAisle);
        }

        public const float WorldMidZ = 48, WorldAisle = 5, WorldBay = 20, WorldFront = -196, WorldLobby = -218, WorldFirstX = -228, WorldTop = 7, WorldLobbyTop = 10;
        public const int WorldCols = 9;
        public const float WorldBack = WorldLobby - WorldCols * WorldBay;
        public static readonly Rect WorldArea = Rect.MinMaxRect(WorldBack - 5, 2, -179, 95);
        public static readonly Rect WorldHall = Rect.MinMaxRect(WorldBack, WorldMidZ - WorldAisle - WorldBay, WorldFront, WorldMidZ + WorldAisle + WorldBay);
        public static readonly Vector3 WorldExit = new Vector3(-186.5f, 0, 62);         // where test drives start and bought cars wait
        public const float WorldExitYaw = 180;
        public static readonly Vector3 WorldStage = new Vector3(-207.2f, 0.18f, 62.2f), WorldDesk = new Vector3(-211.5f, 0, 36.5f);

        public static readonly BrandHall[] BrandHalls =
        {
            new BrandHall { Name = "FORD", Sub = "BUILT TOUGH SINCE 1903", Hex = "#3F86FF", Style = 0, Col = 0, Side = 1, Kits = new[] { "f150", "raptorr", "f250", "ranger", "maverick" } },
            new BrandHall { Name = "BRONCO", Sub = "1969  ·  1996  ·  TODAY", Hex = "#FF8A2E", Style = 1, Col = 0, Side = -1, Kits = new[] { "broncoraptor", "bronco2", "bronco69", "bronco96", "broncosport" } },
            new BrandHall { Name = "JEEP", Sub = "WILLYS TO WRANGLER", Hex = "#8FCB3B", Style = 1, Col = 1, Side = 1, Kits = new[] { "wrangler4", "wrangler2", "gladiator", "cj7", "willys", "xj", "woody", "renegade" } },
            new BrandHall { Name = "MOPAR", Sub = "RAM  ·  DODGE  ·  CHRYSLER  ·  PLYMOUTH  ·  JEEP SRT", Hex = "#FF3B35", Style = 3, Col = 1, Side = -1, Kits = new[] { "trx", "charger22", "cuda", "trackhawk", "powerwagon", "300", "grandwagoneer" } },
            new BrandHall { Name = "CHEVROLET", Sub = "LIKE A ROCK", Hex = "#FFC23A", Style = 0, Col = 2, Side = 1, Kits = new[] { "silverado", "stingray63", "chevelle", "c10", "k5", "colorado", "tahoe" } },
            new BrandHall { Name = "GMC  +  CADILLAC", Sub = "HUMMER  ·  BUICK  ·  PONTIAC", Hex = "#FF4A3C", Style = 3, Col = 2, Side = -1, Kits = new[] { "hummerev", "ct5v", "h1", "gnx", "h2", "transam", "sierra", "canyon" } },
            new BrandHall { Name = "LAND CRUISER", Sub = "GOES THERE. COMES BACK.", Hex = "#F2D9A0", Style = 1, Col = 3, Side = 1, Kits = new[] { "fj40", "landcruiser", "lc80", "lc300", "fjcruiser" } },
            new BrandHall { Name = "TOYOTA", Sub = "TACOMA  ·  TUNDRA  ·  SUPRA  ·  GR COROLLA", Hex = "#FF4B4B", Style = 3, Col = 3, Side = -1, Kits = new[] { "tacoma", "grsupra", "hilux85", "grcorolla", "tundra", "4runner", "sequoia" } },
            new BrandHall { Name = "LEXUS", Sub = "GX  ·  LX  ·  LC  ·  LFA", Hex = "#BFD6EE", Style = 2, Col = 4, Side = 1, Kits = new[] { "gx550", "lfa", "lx600", "lc500", "gx470", "gx460" } },
            new BrandHall { Name = "MERCEDES  +  LAND ROVER", Sub = "G-CLASS  ·  AMG  ·  DEFENDER  ·  GRENADIER", Hex = "#46D08A", Style = 2, Col = 4, Side = -1, Kits = new[] { "g63", "amggtr", "g4x4", "rangerover", "s580", "defender110", "grenadier", "defender90" } },
            new BrandHall { Name = "ELECTRIC  +  LUXURY", Sub = "TESLA  ·  LUCID  ·  RIVIAN  ·  ESCALADE  ·  LINCOLN", Hex = "#4FE3FF", Style = 2, Col = 5, Side = 1, Kits = new[] { "cybertruck", "lucid", "plaid", "escalade", "r1t", "navigator", "model3", "r1s" } },
            new BrandHall { Name = "WILD CARDS", Sub = "DELOREAN  ·  SCOUT  ·  SUZUKI  ·  NISSAN  ·  HYUNDAI", Hex = "#C48BFF", Style = 0, Col = 5, Side = -1, Kits = new[] { "scout", "delorean", "jimny", "patrol", "titan", "frontier", "ridgeline", "santacruz" } },
            new BrandHall { Name = "HONDA  +  NISSAN", Sub = "ACURA  ·  INFINITI  ·  DATSUN", Hex = "#FF5A4F", Style = 3, Col = 6, Side = 1, Kits = new[] { "civicr", "gtr35", "nsx22", "240z", "ek9", "z23", "integra", "q60" } },
            new BrandHall { Name = "JAPAN  +  KOREA", Sub = "SUBARU  ·  MAZDA  ·  MITSUBISHI  ·  HYUNDAI  ·  KIA  ·  GENESIS", Hex = "#5AA9FF", Style = 0, Col = 6, Side = -1, Kits = new[] { "miata", "ioniq5n", "brz", "stinger", "eclipse", "g70" } },
            new BrandHall { Name = "BMW  +  AUDI  +  VW", Sub = "MADE FOR THE AUTOBAHN", Hex = "#6FB7FF", Style = 2, Col = 7, Side = 1, Kits = new[] { "m3g80", "r8", "m3e46", "rs6", "i8", "golfr", "beetle", "v60" } },
            new BrandHall { Name = "PORSCHE  +  ALFA", Sub = "MASERATI  ·  FIAT  ·  MINI", Hex = "#FFD23A", Style = 2, Col = 7, Side = -1, Kits = new[] { "918", "mc20", "930", "giulia", "taycan", "abarth", "mini64", "minijcw" } },
            new BrandHall { Name = "EXOTICS", Sub = "FERRARI  ·  LAMBORGHINI  ·  PAGANI  ·  KOENIGSEGG  ·  RIMAC", Hex = "#FF3B35", Style = 2, Col = 8, Side = 1, Kits = new[] { "laferrari", "huracan", "sf90", "huayra", "testarossa", "jesko", "urus", "nevera" } },
            new BrandHall { Name = "BRITAIN", Sub = "ASTON  ·  JAGUAR  ·  BENTLEY  ·  LOTUS  ·  MCLAREN  ·  ROLLS", Hex = "#3FCF8E", Style = 0, Col = 8, Side = -1, Kits = new[] { "p1", "vantage", "etype", "db5", "emira", "ftype", "continental", "ghost" } },
        };

        /// Every display spot, hall by hall.
        public static readonly List<(string kit, BrandHall hall, Vector3 at, float yaw)> WorldSpots = LayWorldSpots();
        static List<(string, BrandHall, Vector3, float)> LayWorldSpots()
        {
            var l = new List<(string, BrandHall, Vector3, float)>();
            foreach (var h in BrandHalls)
                for (int i = 0; i < h.Kits.Length; i++) { int e = i % 2 == 0 ? -1 : 1; l.Add(("bl-" + h.Kits[i], h, h.At(e * 6.35f, 0.07f, 3.6f + i / 2 * 4.6f), e < 0 ? 90 : 270)); }
            return l;
        }

        /// The three on the rocks out front, seen from I-10: kit, middle, yaw.
        public static readonly (string kit, Vector3 at, float yaw)[] WorldRocks = { ("bl-raptorr", new Vector3(-222, 0, 12.5f), 118), ("bl-wrangler4", new Vector3(-262, 0, 12.5f), 118), ("bl-g4x4", new Vector3(-302, 0, 12.5f), 118), ("bl-defender90", new Vector3(-342, 0, 12.5f), 118), ("bl-trx", new Vector3(-382, 0, 12.5f), 118) };
        public const float WorldRockTilt = 11, WorldRockHigh = 1.25f;

        public Transform WorldRoof, WorldCeiling;       // out of the way when the camera looks down from above
        /// The elevator in the lobby, there while the inside of the building is.
        public HomeLift WorldLift;
        public readonly List<Light> WorldLights = new List<Light>();
        public Place WorldPlace;

        // ---------- What the walls hide ----------

        // What's switched off, where it is, and its number in both lists.
        readonly List<Renderer> worldHid = new List<Renderer>(); readonly List<Bounds> worldHidAt = new List<Bounds>(); readonly Dictionary<Renderer, int> worldHidNo = new Dictionary<Renderer, int>();
        readonly List<MeshRenderer> worldPart = new List<MeshRenderer>(); readonly List<int> worldBack = new List<int>();
        System.Threading.Tasks.Task worldWork; int worldTurn; Vector3 worldSeen = new Vector3(1e6f, 0, 0);
        public int WorldHidden => worldHid.Count;

        /// Standing in the concourse or a hall, the town outside only shows through the strip of high windows, the skylight and
        /// the opening to the lobby. What can't be seen through any of them isn't drawn. Goes round the town a piece a frame.
        public void WorldBlinds(Vector3 eye)
        {
            var H = WorldHall;
            // Up the concourse it stops five meters short of the lobby, so all of the town is back before you see it through the glass there.
            bool inside = eye.x < WorldLobby - (Mathf.Abs(eye.z - WorldMidZ) < WorldAisle + 1 ? 5 : 1) && eye.x > H.xMin + 0.5f && eye.z > H.yMin + 0.5f && eye.z < H.yMax - 0.5f && eye.y > 0 && eye.y < WorldTop - 0.5f && WorldPlace != null && WorldPlace.Up;
            if (!inside)
            {
                if (worldHid.Count == 0 && worldWork == null) return;
                if (worldWork != null) { var w = worldWork; worldWork = null; w.Wait(); }
                // A few thousand a frame when you walk out; all of it at once after a jump, when the picture changes anyway.
                worldBack.Clear(); for (int n = (eye - worldSeen).sqrMagnitude > 12 * 12 ? int.MaxValue : 5000; n > 0 && worldHid.Count > 0; n--) WorldShow(worldHid.Count - 1);
                if (worldHid.Count == 0) worldSeen = new Vector3(1e6f, 0, 0); return;
            }
            // Moved: whatever comes into view shows again. That's tens of thousands of pieces to go through, so another core does it,
            // and the lists stay as they are until it's done. After a jump, or if it's late, it's waited for.
            float moved = (eye - worldSeen).sqrMagnitude;
            if (worldWork != null && (worldWork.IsCompleted || moved > 1.4f * 1.4f)) WorldShowAgain();
            if (worldWork == null && moved > 0.6f * 0.6f && worldHid.Count > 0)
            {
                var from = eye; bool jump = moved > 1.4f * 1.4f; worldSeen = eye; worldBack.Clear();
                worldWork = System.Threading.Tasks.Task.Run(() => { for (int i = 0; i < worldHidAt.Count; i++) if (!WorldUnseen(worldHidAt[i], from)) worldBack.Add(i); });
                if (jump) WorldShowAgain();
            }
            if (worldWork != null) return;
            for (int n = 0, left = Mathf.Min(root.childCount, 60); n < 400 && left > 0; left--)
            {
                worldTurn = (worldTurn + 1) % root.childCount; root.GetChild(worldTurn).GetComponentsInChildren(false, worldPart); n += worldPart.Count + 4;
                foreach (var r in worldPart)
                {
                    bool mine = worldHidNo.TryGetValue(r, out int no); if (r.forceRenderingOff && !mine) continue;       // somebody else's
                    var b = r.bounds; bool hide = PocketPet.Num.Max(b.min.x - H.xMax, H.xMin - b.max.x, Mathf.Max(b.min.z - H.yMax, H.yMin - b.max.z)) > 40 && WorldUnseen(b, eye);
                    if (hide && mine) worldHidAt[no] = b;
                    else if (hide) { worldHidNo[r] = worldHid.Count; worldHid.Add(r); worldHidAt.Add(b); r.forceRenderingOff = true; }
                    else if (mine) WorldShow(no);
                }
            }
            worldPart.Clear();
        }

        void WorldShowAgain()
        {
            var done = worldWork; worldWork = null; done.Wait();       // let go of it first, or a mistake in there would come back every frame
            for (int i = worldBack.Count - 1; i >= 0; i--) WorldShow(worldBack[i]);        // from the back: the last one fills each gap
            worldBack.Clear();
        }

        void WorldShow(int no)
        {
            var r = worldHid[no]; int last = worldHid.Count - 1; worldHidNo.Remove(r); if (r != null) r.forceRenderingOff = false;
            if (no != last) { worldHid[no] = worldHid[last]; worldHidAt[no] = worldHidAt[last]; worldHidNo[worldHid[no]] = no; }
            worldHid.RemoveAt(last); worldHidAt.RemoveAt(last);
        }

        /// From here and from a step to every side of here.
        static bool WorldUnseen(Bounds b, Vector3 eye)
        {
            var H = WorldHall; const float Step = 1.6f;
            for (int i = 0; i < 5; i++)
            {
                var e = eye; if (i == 1) e.x -= Step; else if (i == 2) e.x += Step; else if (i == 3) e.z -= Step; else if (i == 4) e.z += Step;
                e.x = Mathf.Clamp(e.x, H.xMin + 0.4f, WorldLobby - 0.4f); e.z = Mathf.Clamp(e.z, H.yMin + 0.45f, H.yMax - 0.45f);
                if (WorldInView(b, e)) return false;
            }
            return true;
        }

        /// Is there a straight line from e to any part of b through glass? t is how far along that line the glass is. Never says no by mistake.
        static bool WorldInView(Bounds b, Vector3 e)
        {
            const float Sill = 5.2f; var H = WorldHall; float up = Mathf.Max(b.max.y - e.y, 0), z0 = WorldMidZ - WorldAisle - 0.5f, z1 = WorldMidZ + WorldAisle + 0.5f;
            // Past this much of the way the line has left by the end of the building.
            float end = b.min.x > WorldLobby ? (WorldLobby - e.x) / (b.min.x - e.x) : b.max.x < H.xMin ? (H.xMin - e.x) / (b.max.x - e.x) : 1;
            // The high windows, south and north.
            if (b.min.z < H.yMin) { float g = e.z - H.yMin, most = g / (e.z - Mathf.Min(b.max.z, H.yMin)), least = g / (e.z - b.min.z); if (least <= end && e.y + Mathf.Min(most, end) * up > Sill) return true; }
            if (b.max.z > H.yMax) { float g = H.yMax - e.z, most = g / (Mathf.Max(b.min.z, H.yMax) - e.z), least = g / (b.max.z - e.z); if (least <= end && e.y + Mathf.Min(most, end) * up > Sill) return true; }
            // Out through the lobby.
            if (b.max.x > WorldLobby)
            {
                float g = WorldLobby - e.x, ta = g / (Mathf.Max(b.min.x, WorldLobby) - e.x), tb = g / (b.max.x - e.x), a = b.min.z - e.z, c = b.max.z - e.z;
                if (e.z + Mathf.Min(Mathf.Min(ta * a, tb * a), Mathf.Min(ta * c, tb * c)) < z1 && e.z + Mathf.Max(Mathf.Max(ta * a, tb * a), Mathf.Max(ta * c, tb * c)) > z0) return true;
            }
            // Up through the skylight: high enough by the time the line leaves the concourse again.
            if (b.max.y > WorldTop)
            {
                float roof = (WorldTop - e.y) / up; if (roof > end) return false;
                float Leaves(float z) { float d = z - e.z; if (Mathf.Abs(d) < 0.01f) return e.z > z0 && e.z < z1 ? 1 : -1; float edge = ((d > 0 ? z1 : z0) - e.z) / d; return edge < 0 ? -1 : edge; }
                if (Mathf.Max(Leaves(b.min.z), Leaves(b.max.z), Leaves(Mathf.Clamp(e.z, b.min.z, b.max.z)), Leaves(Mathf.Clamp(z0, b.min.z, b.max.z)), Leaves(Mathf.Clamp(z1, b.min.z, b.max.z))) >= roof) return true;
            }
            return false;
        }

        void AutoWorldRoads()
        {
            Roads.Add(new Road { Name = "Auto World Drive", Horizontal = true, At = WorldMidZ, From = -186, To = LoopW, Width = 10 });
            Places.Add(WorldPlace = new Place { Id = "Auto World", Area = WorldHall, Range = 170, Far = AutoWorldShell, Near = AutoWorldInside });
        }

        static void WorldLetters(Transform parent, Vector3 at, float yaw, string text, float size, string hex, float width) => Letters(parent, at, yaw, text, size, hex, width);

        // ---------- Outside ----------

        /// The trailer yard at the west end of the north lot (LifeTow): where the ones for sale stand, and where its gravel stops.
        public const float YardEnd = -354, YardX = -391.5f; public static readonly float[] YardZ = { 90.2f, 80.4f };

        IEnumerator AutoWorldShell(Transform holder)
        {
            var H = WorldHall; float mid = WorldMidZ;
            Map.Add((WorldArea, Shapes.Hex("#8FA67C"), 1)); Map.Add((H, MapBlock, 3)); Pins.Add((new Vector2(-207, mid), Shapes.Hex("#FF8A2E"), "Auto World"));
            var panel = Surf.Get("corrugated", "#2E3238"); var slab = Surf.Get("concrete", "#A7A39B"); var timber = Surf.Get("timber", "#7A5232"); var white = Surf.Get("plaster", "#E9E6DF"); var steel = Surf.Get("brushed", "#A9AFB6");
            var black = Pt("#15171B", 0.55f); var orange = Pt("#E8692A", 0.5f); var paint = Surf.Get("marks", "#F1EFE8"); var gravel = Surf.Get("gravel", "#77736B"); var lamp = Shapes.Glow(Shapes.Hex("#FFF3DC")); var amber = Shapes.Glow(Shapes.Hex("#FF9A3C"));
            var k = new Kit { Chart = true };
            void Flush(string name, bool shadows = true, Transform to = null) => k.Build(to != null ? to : holder, name, shadows);
            void B(Material m, float x0, float x1, float y0, float y1, float z0, float z1) { if (x1 - x0 > 0.005f && y1 - y0 > 0.005f && z1 - z0 > 0.005f) k.Box(m, V((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), V(x1 - x0, y1 - y0, z1 - z0), 0, 0.5f, true, true); }

            // ----- Ground: the lot in front, a customer lot along the north side, a walk under the canopy, grass to the south.
            var front = Rect.MinMaxRect(WorldFront + 3.2f, 8, -179.4f, 94); var north = Rect.MinMaxRect(H.xMin, 76, front.xMin, 94);
            Look.Ground(holder, H, 0.014f, Look.Concrete(0.4f), "Auto World slab");       // or meadow grass comes up through the floors inside, which go up later
            foreach (var r in new[] { front, north }) { Look.Ground(holder, r, 0.018f, Look.Asphalt(), "Auto World lot"); Parking.Add(r); Map.Add((r, MapLot, 2)); }
            Look.Ground(holder, Rect.MinMaxRect(WorldFront, H.yMin - 2, front.xMin, 76), 0.03f, Surf.Get("slabs", "#B9B3A6"), "Auto World walk");
            Look.Ground(holder, Rect.MinMaxRect(H.xMin, H.yMax, WorldFront, 76), 0.03f, Look.Concrete(0.4f), "Auto World north walk");
            // Bays: along the front of the lot by the road, and down the north fence.
            for (float z = 10; z < 93; z += 3.2f) if (Mathf.Abs(z - mid) > 7.5f) k.Box(paint, V(-182.2f, 0.028f, z), V(5.2f, 0.01f, 0.11f));
            for (float x = H.xMin + 3; x < front.xMin - 2; x += 3.2f) if (x > YardEnd && (x < -222 || x > -198)) k.Box(paint, V(x, 0.028f, 91.2f), V(0.11f, 0.01f, 5.2f));
            foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 3; i++) k.Box(paint, V(-189.2f - i * 0.9f, 0.029f, mid + e * (6.6f + i * 0.5f)), V(0.5f, 0.01f, 2.2f), Quaternion.Euler(0, e * 35, 0), Vector2.one * 0.5f);
            // Kerbed islands with lamp posts, at the lot's corners and between the two lots.
            foreach (var p in new[] { V(-190.6f, 0, 12), V(-190.6f, 0, 32), V(-190.6f, 0, 90.4f), V(-226, 0, 82), V(-262, 0, 82), V(-298, 0, 82), V(-334, 0, 82), V(YardEnd, 0, 77.6f), V(H.xMin + 1.5f, 0, 85) })
            {
                k.Cyl(slab, p, 0.8f, 0.16f, 20); k.Cyl(black, p, 0.09f, 7.2f, 12, true, 0.5f, 0.06f); k.Box(black, p + V(0, 7.2f, 0), V(2.6f, 0.09f, 0.22f)); k.Box(lamp, p + V(0, 7.13f, 0), V(2.4f, 0.03f, 0.16f), 0, 0.5f, false, true);
                Solids.Add(new Rect(p.x - 0.7f, p.z - 0.7f, 1.4f, 1.4f));
            }
            Flush("Auto World lot paint", false);
            // The trailer yard at the far end: gravel, a timber curb, a sign over the way in.
            Look.Ground(holder, Rect.MinMaxRect(H.xMin + 0.3f, 76.4f, YardEnd - 0.4f, 93.6f), 0.024f, gravel, "Trailer yard gravel");
            foreach (float z in new[] { 76.4f, 93.6f }) k.Box(timber, V((H.xMin + YardEnd) / 2, 0.09f, z), V(YardEnd - H.xMin - 1, 0.16f, 0.16f), 0, 0.5f, true, true);
            foreach (float z in new[] { 76.9f, 93.3f }) { k.Box(slab, V(YardEnd - 0.4f, 0.2f, z), V(0.7f, 0.4f, 0.7f)); k.Box(black, V(YardEnd - 0.4f, 2.9f, z), V(0.24f, 5.4f, 0.24f)); Solids.Add(new Rect(YardEnd - 0.75f, z - 0.35f, 0.7f, 0.7f)); }
            k.Box(black, V(YardEnd - 0.4f, 5.5f, 85.1f), V(0.2f, 1.15f, 16.6f)); k.Box(orange, V(YardEnd - 0.4f, 4.88f, 85.1f), V(0.24f, 0.08f, 16.6f));
            Flush("Trailer yard"); WorldLetters(holder, V(YardEnd - 0.27f, 5.5f, 85.1f), 90, "TRAILERS", 0.9f, "#FFB04A", 12);
            yield return null;

            // ----- The halls' outer walls: ribbed dark metal on a concrete base, a timber band, a strip of high windows, a fin between brands.
            const float T = 0.4f, Par = 8.4f, WinLo = 5.35f, WinHi = 6.75f;
            foreach (int s in new[] { -1, 1 })
            {
                float z = s < 0 ? H.yMin : H.yMax, z0 = s < 0 ? z : z - T, z1 = z0 + T, o = z + s * 0.03f;
                B(slab, H.xMin, WorldLobby, 0, 0.7f, z0 - 0.06f, z1 + 0.06f); B(panel, H.xMin, WorldLobby, 0.7f, WinLo, z0, z1); B(panel, H.xMin, WorldLobby, WinHi, Par, z0, z1);
                B(timber, H.xMin, WorldLobby, 4.35f, 5.15f, o - 0.05f, o + 0.05f); B(black, H.xMin - 0.1f, WorldLobby, Par, Par + 0.16f, z0 - 0.12f, z1 + 0.12f);
                for (int c = 0; c <= WorldCols; c++) B(orange, H.xMin + c * WorldBay - 0.2f, H.xMin + c * WorldBay + 0.2f, 0, Par + 0.5f, Mathf.Min(z, z + s * 0.55f), Mathf.Max(z, z + s * 0.55f));
                for (int c = 0; c < WorldCols; c++)
                {
                    float x0 = H.xMin + c * WorldBay, x1 = x0 + WorldBay;
                    B(panel, x0, x0 + 1.2f, WinLo, WinHi, z0, z1); B(panel, x1 - 1.2f, x1, WinLo, WinHi, z0, z1);
                    for (int i = 0; i <= 8; i++) B(black, x0 + 1.2f + i * 2.2f - 0.04f, x0 + 1.2f + i * 2.2f + 0.04f, WinLo, WinHi, z0 + 0.1f, z1 - 0.1f);
                    B(black, x0 + 1.2f, x1 - 1.2f, WinLo, WinLo + 0.07f, z0 + 0.06f, z1 - 0.06f); B(black, x0 + 1.2f, x1 - 1.2f, WinHi - 0.07f, WinHi, z0 + 0.06f, z1 - 0.06f);
                    // Wall washers over the brand's name.
                    for (int i = 0; i < 3; i++) { float x = x0 + 5 + i * 5; B(black, x - 0.09f, x + 0.09f, 4.0f, 4.3f, Mathf.Min(z, z + s * 0.34f), Mathf.Max(z, z + s * 0.34f)); B(lamp, x - 0.07f, x + 0.07f, 3.98f, 4.0f, Mathf.Min(z + s * 0.08f, z + s * 0.3f), Mathf.Max(z + s * 0.08f, z + s * 0.3f)); }
                }
                Solids.Add(Rect.MinMaxRect(H.xMin, z0 - 0.06f, WorldLobby, z1 + 0.06f));
                for (int c = 0; c <= WorldCols; c++) Solids.Add(Rect.MinMaxRect(H.xMin + c * WorldBay - 0.2f, Mathf.Min(z, z + s * 0.55f), H.xMin + c * WorldBay + 0.2f, Mathf.Max(z, z + s * 0.55f)));
                Flush("Auto World wall " + (s < 0 ? "south" : "north"));
                var pane = Shapes.Box(holder, V((H.xMin + WorldLobby) / 2, (WinLo + WinHi) / 2, (z0 + z1) / 2), V(WorldLobby - H.xMin - 0.4f, WinHi - WinLo, 0.02f), Pane, "Auto World high windows"); pane.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                yield return null;
            }
            foreach (var h in BrandHalls) WorldLetters(holder, V(h.X, 2.7f, (h.Side > 0 ? H.yMax : H.yMin) + h.Side * 0.09f), h.Side > 0 ? 0 : 180, h.Name, h.Name.Length > 14 ? 1.15f : 1.75f, h.Hex, 17);
            // West end.
            B(slab, H.xMin - 0.06f, H.xMin + T + 0.06f, 0, 0.7f, H.yMin, H.yMax); B(panel, H.xMin, H.xMin + T, 0.7f, Par, H.yMin, H.yMax); B(timber, H.xMin - 0.08f, H.xMin, 4.35f, 5.15f, H.yMin, H.yMax); B(black, H.xMin - 0.12f, H.xMin + T + 0.12f, Par, Par + 0.16f, H.yMin, H.yMax);
            Solids.Add(Rect.MinMaxRect(H.xMin - 0.06f, H.yMin, H.xMin + T + 0.06f, H.yMax));

            // ----- Walls between the halls, white, finished in the hall's own way from inside. Open to the concourse in front.
            for (int c = 0; c <= WorldCols; c++)
                foreach (int s in new[] { -1, 1 })
                {
                    float x = WorldLobby - c * WorldBay, a = mid + s * WorldAisle, b = mid + s * (WorldAisle + WorldBay - T), z0 = Mathf.Min(a, b), z1 = Mathf.Max(a, b);
                    if (c < WorldCols) { B(white, x - 0.2f, x + 0.2f, 0, c == 0 ? WorldLobbyTop : WorldTop, z0, z1); Solids.Add(Rect.MinMaxRect(x - 0.2f, z0, x + 0.2f, z1)); }
                    // A steel-clad pier at the mouth of each.
                    float p = a + s * 0.35f; B(black, x - 0.55f, x + 0.55f, 0, WorldTop, p - 0.4f, p + 0.4f); B(amber, x - 0.57f, x + 0.57f, 2.9f, 2.96f, p - 0.42f, p + 0.42f); B(steel, x - 0.58f, x + 0.58f, 0, 0.5f, p - 0.43f, p + 0.43f);
                    Solids.Add(Rect.MinMaxRect(x - 0.58f, p - 0.43f, x + 0.58f, p + 0.43f));
                }
            Flush("Auto World partitions");
            yield return null;

            // ----- The lobby: three sides of glass ten meters high, steel mullions, a doorway eight meters wide.
            const float Door = 4.2f; float top = WorldLobbyTop;
            foreach (int s in new[] { -1, 1 })
            {
                float z = s < 0 ? H.yMin : H.yMax, za = s < 0 ? z : z - 0.3f, zb = za + 0.3f; B(slab, WorldLobby, WorldFront, 0, 0.35f, za, zb); B(black, WorldLobby, WorldFront, top - 0.3f, top, za, zb);
                for (int i = 0; i <= 9; i++) { float x = Mathf.Lerp(WorldLobby + 0.1f, WorldFront - 0.1f, i / 9f); B(black, x - 0.07f, x + 0.07f, 0.35f, top - 0.3f, za + 0.02f, zb - 0.02f); }
                foreach (float y in new[] { 3.4f, 6.6f }) B(black, WorldLobby, WorldFront, y - 0.05f, y + 0.05f, za + 0.06f, zb - 0.06f);
                Solids.Add(Rect.MinMaxRect(WorldLobby, za, WorldFront, zb));
                var side = Shapes.Box(holder, V((WorldLobby + WorldFront) / 2, top / 2, (za + zb) / 2), V(WorldFront - WorldLobby - 0.2f, top - 0.7f, 0.02f), Pane, "Auto World glass"); side.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                // East front, either side of the door.
                float e0 = s < 0 ? H.yMin : mid + Door, e1 = s < 0 ? mid - Door : H.yMax, fx = WorldFront;
                B(slab, fx - 0.3f, fx, 0, 0.35f, e0, e1);
                for (int i = 0; i <= 8; i++) { float zz = Mathf.Lerp(e0 + 0.08f, e1 - 0.08f, i / 8f); B(black, fx - 0.26f, fx - 0.04f, 0.35f, top - 0.3f, zz - 0.07f, zz + 0.07f); }
                foreach (float y in new[] { 3.4f, 6.6f }) B(black, fx - 0.24f, fx - 0.06f, y - 0.05f, y + 0.05f, e0, e1);
                Solids.Add(Rect.MinMaxRect(fx - 0.3f, e0, fx, e1));
                var glass = Shapes.Box(holder, V(fx - 0.15f, top / 2, (e0 + e1) / 2), V(0.02f, top - 0.7f, e1 - e0 - 0.1f), Pane, "Auto World glass"); glass.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                // The portal's own posts.
                B(orange, fx - 0.55f, fx + 0.45f, 0, 5.2f, mid + s * Door - 0.3f, mid + s * Door + 0.3f); Solids.Add(Rect.MinMaxRect(fx - 0.55f, mid + s * Door - 0.3f, fx + 0.45f, mid + s * Door + 0.3f));
            }
            B(orange, WorldFront - 0.55f, WorldFront + 0.45f, 5.2f, 5.8f, mid - Door - 0.3f, mid + Door + 0.3f); B(amber, WorldFront - 0.5f, WorldFront + 0.4f, 5.17f, 5.2f, mid - Door + 0.3f, mid + Door - 0.3f);
            B(black, WorldFront - 0.3f, WorldFront, top - 0.3f, top, H.yMin, H.yMax);
            var over = Shapes.Box(holder, V(WorldFront - 0.15f, (5.8f + top - 0.3f) / 2, mid), V(0.02f, top - 6.1f, Door * 2), Pane, "Auto World glass"); over.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            // A canopy out over the walk on raking steel, and the name in lights above it.
            B(black, WorldFront, WorldFront + 3.6f, 6.05f, 6.3f, mid - 13, mid + 13); B(timber, WorldFront + 0.05f, WorldFront + 3.5f, 6.0f, 6.05f, mid - 12.9f, mid + 12.9f); B(amber, WorldFront + 3.6f, WorldFront + 3.63f, 6.1f, 6.16f, mid - 13, mid + 13);
            for (int i = 0; i < 5; i++) { float z = mid - 12 + i * 6; if (Mathf.Abs(z - mid) > 1) k.Tube(steel, V(WorldFront - 0.05f, 9.2f, z), V(WorldFront + 3.4f, 6.3f, z), 0.05f, 10); else k.Tube(steel, V(WorldFront - 0.05f, 9.2f, z), V(WorldFront + 3.4f, 6.3f, z), 0.05f, 10); for (int j = 0; j < 2; j++) B(lamp, WorldFront + 1.0f + j * 1.5f, WorldFront + 1.2f + j * 1.5f, 5.985f, 6.0f, z + 1, z + 3); }
            B(black, WorldLobby - 0.4f, WorldFront + 0.6f, top, top + 2.7f, H.yMin - 0.5f, H.yMin + 0.1f); B(black, WorldLobby - 0.4f, WorldFront + 0.6f, top, top + 2.7f, H.yMax - 0.1f, H.yMax + 0.5f); B(black, WorldFront, WorldFront + 0.6f, top, top + 2.7f, H.yMin - 0.5f, H.yMax + 0.5f); B(black, WorldLobby - 0.4f, WorldLobby, top, top + 2.7f, H.yMin, H.yMax);
            foreach (float y in new[] { top + 0.04f, top + 2.6f }) { B(amber, WorldLobby - 0.4f, WorldFront + 0.63f, y, y + 0.06f, H.yMin - 0.53f, H.yMin - 0.5f); B(amber, WorldLobby - 0.4f, WorldFront + 0.63f, y, y + 0.06f, H.yMax + 0.5f, H.yMax + 0.53f); B(amber, WorldFront + 0.6f, WorldFront + 0.63f, y, y + 0.06f, H.yMin - 0.53f, H.yMax + 0.53f); }
            Flush("Auto World front");
            WorldLetters(holder, V(WorldFront + 0.66f, top + 1.35f, mid), 90, "AUTO WORLD", 2.6f, "#FFF3DC", 26); WorldLetters(holder, V(WorldFront + 0.66f, top + 1.35f, mid - 18.5f), 90, "CARS", 1.1f, "#FF9A3C", 9); WorldLetters(holder, V(WorldFront + 0.66f, top + 1.35f, mid + 18.5f), 90, "TRUCKS", 1.1f, "#FF9A3C", 9);
            WorldLetters(holder, V((WorldLobby + WorldFront) / 2, top + 1.35f, H.yMin - 0.56f), 180, "AUTO WORLD", 2.1f, "#FFF3DC", 20); WorldLetters(holder, V((WorldLobby + WorldFront) / 2, top + 1.35f, H.yMax + 0.56f), 0, "AUTO WORLD", 2.1f, "#FFF3DC", 20);
            yield return null;

            // ----- The big sign on the roof for I-10: letters on a steel frame, and a pylon at the turning off Loop 1.
            float sx = -310, sz = H.yMin + 3;
            for (int i = 0; i <= 10; i++) { float x = sx - 25 + i * 5; k.Tube(steel, V(x, Par, sz), V(x, Par + 6.2f, sz), 0.07f, 8); k.Tube(steel, V(x, Par, sz + 3), V(x, Par + 5.2f, sz), 0.05f, 8); if (i < 10) k.Tube(steel, V(x, Par + 1.0f, sz), V(x + 5, Par + 5.8f, sz), 0.035f, 6); }
            foreach (float y in new[] { 1.0f, 3.4f, 5.8f }) k.Tube(steel, V(sx - 25, Par + y, sz), V(sx + 25, Par + y, sz), 0.055f, 8);
            Flush("Auto World roof sign");
            WorldLetters(holder, V(sx, Par + 3.5f, sz - 0.25f), 180, "AUTO  WORLD", 5.2f, "#FFB04A", 50);
            var py = V(-181.6f, 0, 57.5f); B(slab, py.x - 1.0f, py.x + 1.0f, 0, 0.5f, py.z - 2.2f, py.z + 2.2f); B(black, py.x - 0.4f, py.x + 0.4f, 0.5f, 11.5f, py.z - 1.9f, py.z + 1.9f); B(orange, py.x - 0.44f, py.x + 0.44f, 11.5f, 11.9f, py.z - 1.95f, py.z + 1.95f); B(amber, py.x - 0.42f, py.x + 0.42f, 0.9f, 0.96f, py.z - 1.92f, py.z + 1.92f);
            Solids.Add(Rect.MinMaxRect(py.x - 1.0f, py.z - 2.2f, py.x + 1.0f, py.z + 2.2f));
            Flush("Auto World pylon");
            foreach (int e in new[] { -1, 1 })
            {
                float x = py.x + e * 0.43f, yaw = e > 0 ? 90 : 270; WorldLetters(holder, V(x, 9.9f, py.z), yaw, "AUTO", 1.35f, "#FFF3DC", 3.8f); WorldLetters(holder, V(x, 8.5f, py.z), yaw, "WORLD", 1.05f, "#FFF3DC", 3.8f);
                string[] names = { "FORD", "JEEP", "CHEVROLET", "TOYOTA", "LEXUS", "MERCEDES", "TESLA" }; for (int i = 0; i < names.Length; i++) WorldLetters(holder, V(x, 7.1f - i * 0.82f, py.z), yaw, names[i], 0.5f, "#FF9A3C", 3.6f);
            }
            yield return null;

            // ----- The trucks' rocks, on the grass toward I-10: a rough ramp with boulders round it.
            var rock = Surf.Get("rock", "#8A7E6E"); var dirt = Surf.Get("dirt", "#7A5F42");
            for (int n = 0; n < WorldRocks.Length; n++)
            {
                var (_, c, yaw) = WorldRocks[n]; var q = Quaternion.Euler(0, yaw, 0); float rise = Mathf.Tan(WorldRockTilt * Mathf.Deg2Rad); Vector3 L(float x, float y, float z) => c + q * V(x, y, z);
                float Top(float z) => WorldRockHigh + z * rise; const float W = 1.75f, D = 3.7f;
                k.Face(dirt, L(-W, Top(-D), -D), L(-W, Top(D), D), L(W, Top(D), D), L(W, Top(-D), -D), Vector2.one * 0.4f);
                foreach (int e in new[] { -1, 1 }) { var a = L(e * W, 0, -D); var b = L(e * W, Top(-D), -D); var cc = L(e * W, Top(D), D); var d = L(e * W, 0, D); if (e < 0) k.Face(rock, a, d, cc, b, Vector2.one * 0.4f); else k.Face(rock, a, b, cc, d, Vector2.one * 0.4f); }
                k.Face(rock, L(-W, 0, D), L(W, 0, D), L(W, Top(D), D), L(-W, Top(D), D), Vector2.one * 0.4f); k.Face(rock, L(W, 0, -D), L(-W, 0, -D), L(-W, Top(-D), -D), L(W, Top(-D), -D), Vector2.one * 0.4f);
                // Boulders: lopsided lumps packed against the sides, biggest under the nose.
                var rng = new System.Random(n * 7 + 3); float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
                for (int i = 0; i < 18; i++)
                {
                    int e = i % 2 == 0 ? -1 : 1; float z = i < 14 ? -D + 0.3f + i / 2 * 1.15f : D + 0.2f, x = i < 14 ? e * (W + R(0.0f, 0.35f)) : R(-1.3f, 1.3f), r = i < 14 ? Mathf.Lerp(0.45f, 1.15f, Mathf.InverseLerp(-D, D, z)) * R(0.8f, 1.15f) : R(0.7f, 1.1f);
                    Boulder(k, rock, L(x, r * 0.35f, z), r, rng);
                }
                for (int i = -2; i <= 2; i++) { var p = L(0, 0, i * 1.1f + 0.1f); Solids.Add(new Rect(p.x - 1.75f, p.z - 1.75f, 3.5f, 3.5f)); }      // in steps along the slant: one big box would stop you on open grass at its corners
                Look.Ground(holder, new Rect(c.x - 6, c.z - 4.6f, 12, 9.2f), 0.012f, gravel, "Auto World gravel");
            }
            Flush("Auto World rocks");
            // Flags between them, a low hedge along the walk.
            for (int i = 0; i < 9; i++)
            {
                var p = V(-203 - i * 23.8f, 0, 18.2f); k.Cyl(slab, p, 0.3f, 0.2f, 16); k.Tube(steel, p, p + V(0, 8.4f, 0), 0.05f, 10); k.Box(i % 2 == 0 ? orange : white, p + V(-0.86f, 6.4f, 0), V(1.6f, 3.6f, 0.02f)); Solids.Add(new Rect(p.x - 0.3f, p.z - 0.3f, 0.6f, 0.6f));
            }
            Flush("Auto World flags");
            for (int i = 0; i < 9; i++) foreach (int e in new[] { -1, 1 }) WorldLetters(holder, V(-203.86f - i * 23.8f, 6.6f, 18.2f + e * 0.02f), e > 0 ? 0 : 180, i % 2 == 0 ? "AUTO\nWORLD" : i % 4 == 1 ? "4X4" : "EVERY\nBRAND", 0.42f, i % 2 == 0 ? "#FFF3DC" : "#E8692A", 1.6f);
            yield return null;

            // ----- The roof: gravel, a long skylight over the concourse, vents and air conditioners. Lifted away from above.
            WorldRoof = new GameObject("Auto World roof").transform; WorldRoof.SetParent(holder, false);
            foreach (int s in new[] { -1, 1 }) { float a = mid + s * (WorldAisle - 1.4f), b = mid + s * (WorldAisle + WorldBay); B(gravel, H.xMin + T, WorldLobby, WorldTop + 0.12f, WorldTop + 0.42f, Mathf.Min(a, b), Mathf.Max(a, b)); }
            B(gravel, WorldLobby, WorldFront, top + 0.12f, top + 0.42f, H.yMin, H.yMax); B(black, WorldLobby, WorldFront, top + 0.02f, top + 0.12f, H.yMin, H.yMax);
            for (float x = H.xMin + T; x < WorldLobby - 0.5f; x += 2.5f) { B(steel, x, x + 0.1f, WorldTop + 0.1f, WorldTop + 0.55f, mid - WorldAisle + 1.3f, mid + WorldAisle - 1.3f); }
            foreach (int s in new[] { -1, 1 }) B(steel, H.xMin + T, WorldLobby, WorldTop + 0.1f, WorldTop + 0.65f, mid + s * (WorldAisle - 1.35f) - 0.08f, mid + s * (WorldAisle - 1.35f) + 0.08f);
            Flush("Auto World roof slab", true, WorldRoof);
            var sky = Shapes.Box(WorldRoof, V((H.xMin + WorldLobby) / 2, WorldTop + 0.6f, mid), V(WorldLobby - H.xMin - T, 0.02f, WorldAisle * 2 - 2.7f), Pane, "Auto World skylight"); sky.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            for (int i = 0; i < 9; i++) Fit.Make(WorldRoof, "acUnit", V(-232 - i * 19, WorldTop + 0.42f, mid + (i % 2 == 0 ? 15 : -10)), 0, V(2.2f, 1.4f, 1.6f), i);
        }

        /// A lopsided lump of rock: a ball of flat facets pushed in and out.
        static void Boulder(Kit k, Material m, Vector3 at, float r, System.Random rng)
        {
            const int N = 9, M = 6; var p = new Vector3[N, M + 1]; var turn = Quaternion.Euler(0, (float)rng.NextDouble() * 360, 0); float sx = 0.85f + (float)rng.NextDouble() * 0.5f, sy = 0.65f + (float)rng.NextDouble() * 0.3f;
            for (int j = 0; j <= M; j++) for (int i = 0; i < N; i++)
            {
                float a = i * Mathf.PI * 2 / N, b = j * Mathf.PI / M - Mathf.PI / 2, f = j == 0 || j == M ? 1 : 0.8f + (float)rng.NextDouble() * 0.34f;
                p[i, j] = at + turn * new Vector3(Mathf.Cos(a) * Mathf.Cos(b) * r * f * sx, Mathf.Sin(b) * r * f * sy, Mathf.Sin(a) * Mathf.Cos(b) * r * f);
            }
            for (int j = 0; j < M; j++) for (int i = 0; i < N; i++) { int n = (i + 1) % N; k.Face(m, p[i, j], p[i, j + 1], p[n, j + 1], p[n, j], Vector2.one * 0.4f); }
        }

        // ---------- Inside ----------

        IEnumerator AutoWorldInside(Transform holder)
        {
            WorldLights.Clear();
            WorldCeiling = new GameObject("Auto World ceiling").transform; WorldCeiling.SetParent(holder, false);
            var H = WorldHall; float mid = WorldMidZ, top = WorldLobbyTop; const float T = 0.4f;
            var black = Pt("#17191D", 0.55f); var steel = Surf.Get("brushed", "#A9AFB6"); var brass = Surf.Get("brushed", "#C79A55"); var timber = Surf.Get("timber", "#8A5F3A"); var slab = Surf.Get("concrete", "#9C9992"); var lamp = Shapes.Glow(Shapes.Hex("#FFF6E6")); var amber = Shapes.Glow(Shapes.Hex("#FF9A3C")); var deck = Pt("#3A3E45", 0.4f);
            var k = new Kit();
            void Flush(string name, bool shadows = true, Transform to = null) => k.Build(to != null ? to : holder, name, shadows);
            void B(Material m, float x0, float x1, float y0, float y1, float z0, float z1) { if (x1 - x0 > 0.005f && y1 - y0 > 0.005f && z1 - z0 > 0.005f) k.Box(m, V((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), V(x1 - x0, y1 - y0, z1 - z0), 0, 0.5f, true, true); }
            void Lamp(Vector3 at, float range, float power, string hex) { var l = new GameObject("Auto World light").AddComponent<Light>(); l.transform.SetParent(holder, false); l.transform.position = at; l.type = LightType.Point; l.range = range; l.intensity = power; l.color = Shapes.Hex(hex); l.shadows = LightShadows.None; l.enabled = false; WorldLights.Add(l); }
            void Put(string n, Vector3 at, float yaw, Vector3 size, int seed = 1) => Fit.Make(holder, n, at, yaw, size, seed);

            // ----- Lobby floor and turntable.
            k.Ground(Surf.Get("marble", "#E2DDD2"), Rect.MinMaxRect(WorldLobby, H.yMin + 0.3f, WorldFront, H.yMax - 0.3f), 0.034f, 0.5f);
            k.Ground(Surf.Get("terrazzo", "#5B5E63"), Rect.MinMaxRect(WorldLobby, mid - 4.2f, WorldFront, mid + 4.2f), 0.038f, 0.5f);
            foreach (int e in new[] { -1, 1 }) B(brass, WorldLobby, WorldFront - 0.3f, 0.03f, 0.044f, mid + e * 4.25f - 0.05f, mid + e * 4.25f + 0.05f);
            var st = V(WorldStage.x, 0, WorldStage.z);
            k.Cyl(black, st, 4.35f, 0.10f, 72); k.Cyl(amber, st + V(0, 0.10f, 0), 4.28f, 0.025f, 72); k.Cyl(steel, st + V(0, 0.125f, 0), 4.2f, 0.05f, 72); k.Cyl(Pt("#22252A", 0.8f), st + V(0, 0.17f, 0), 3.95f, 0.01f, 72);
            for (int i = 0; i < 24; i++) { float a = i * Mathf.PI / 12; k.Box(steel, st + V(Mathf.Cos(a) * 3.3f, 0.182f, Mathf.Sin(a) * 3.3f), V(0.9f, 0.006f, 0.03f), Quaternion.Euler(0, -a * Mathf.Rad2Deg, 0), Vector2.one * 0.5f); }
            Flush("Auto World lobby floor", false);
            // Rings of light hung over it, and long fins along the rest of the lobby ceiling.
            foreach (var (r, y) in new[] { (3.7f, 7.4f), (2.7f, 8.0f), (1.7f, 8.6f) })
            {
                const int N = 40; for (int i = 0; i < N; i++) { float a = i * Mathf.PI * 2 / N; var p = st + V(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r); var q = Quaternion.Euler(0, -a * Mathf.Rad2Deg + 90, 0); float len = r * 2 * Mathf.PI / N * 1.04f; k.Box(black, p + V(0, 0.07f, 0), V(len, 0.1f, 0.16f), q, Vector2.one * 0.5f, true, true); k.Box(lamp, p, V(len, 0.04f, 0.12f), q, Vector2.one * 0.5f, true, true); }
                for (int i = 0; i < 4; i++) { float a = i * Mathf.PI / 2 + 0.4f; k.Tube(steel, st + V(Mathf.Cos(a) * r, y + 0.1f, Mathf.Sin(a) * r), st + V(Mathf.Cos(a) * r, top, Mathf.Sin(a) * r), 0.012f, 5, false); }
            }
            for (int i = 0; i < 18; i++) { float x = WorldLobby + 0.9f + i * 1.2f; B(timber, x - 0.05f, x + 0.05f, top - 0.55f, top, H.yMin + 0.4f, 54); if (i % 3 == 1) B(lamp, x + 0.5f, x + 0.62f, top - 0.2f, top - 0.16f, H.yMin + 2, 52); }
            Flush("Auto World lobby ceiling", false, WorldCeiling);
            yield return null;

            // The wall behind the turntable: timber slats with every badge we carry. The wall over the desk: the picture wall.
            float wx = WorldLobby + 0.2f;
            for (int i = 0; i < 56; i++) B(timber, wx, wx + 0.09f, 0.1f, 6.9f, 53.4f + i * 0.345f, 53.6f + i * 0.345f); B(black, wx, wx + 0.03f, 0, 7.1f, 53.2f, H.yMax - 0.3f);
            B(black, wx, wx + 0.16f, 1.1f, 6.4f, 26.5f, 40.5f); B(amber, wx + 0.02f, wx + 0.18f, 6.4f, 6.44f, 26.5f, 40.5f); B(amber, wx + 0.02f, wx + 0.18f, 1.06f, 1.1f, 26.5f, 40.5f);
            Flush("Auto World lobby walls");
            WorldLetters(holder, V(wx + 0.14f, 5.7f, 62.8f), 90, "EVERY BRAND", 1.5f, "#FFF3DC", 18); WorldLetters(holder, V(wx + 0.14f, 4.2f, 62.8f), 90, "ONE ROOF", 1.5f, "#FF9A3C", 18);
            {
                // One tile per hall, each with its first vehicle.
                for (int i = 0; i < BrandHalls.Length; i++)
                {
                    var h = BrandHalls[i]; var c = V(wx + 0.17f, 5.45f - i / 6 * 1.7f, 27.7f + i % 6 * 2.32f);
                    var go = new GameObject("Tile " + h.Name, typeof(RectTransform)); go.transform.SetParent(holder, false); go.transform.SetPositionAndRotation(c, Quaternion.Euler(0, 270, 0)); go.AddComponent<Canvas>().renderMode = RenderMode.WorldSpace; var rt = (RectTransform)go.transform; rt.sizeDelta = new Vector2(224, 158); rt.localScale = Vector3.one * 0.01f;
                    var bg = Ui.Panel("Back", rt, Color.Lerp(Shapes.Hex(h.Hex), Color.black, 0.62f), false, 3f); Ui.Stretch(bg.rectTransform);
                    var pic = CarTiles.Get("bl-" + h.Kits[0]); if (pic != null) { var im = new GameObject("Car", typeof(RectTransform)).AddComponent<UnityEngine.UI.Image>(); im.transform.SetParent(rt, false); im.sprite = pic; im.preserveAspect = true; Ui.Place(im.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 14), new Vector2(214, 124)); }
                    var l = Ui.Label("Name", rt, h.Name, 26, Color.white, true); l.resizeTextForBestFit = true; l.resizeTextMinSize = 12; l.resizeTextMaxSize = 26; Ui.Place(l.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 4), new Vector2(214, 32));
                }
            }
            yield return null;

            // The desk, the lounge and the coffee bar.
            var d = WorldDesk; B(timber, d.x - 0.45f, d.x + 0.45f, 0.1f, 1.02f, d.z - 2.6f, d.z + 2.6f); B(Surf.Get("marble", "#F0EDE6"), d.x - 0.55f, d.x + 0.55f, 1.02f, 1.09f, d.z - 2.7f, d.z + 2.7f); B(amber, d.x + 0.45f, d.x + 0.47f, 0.12f, 0.17f, d.z - 2.6f, d.z + 2.6f); B(black, d.x - 0.4f, d.x + 0.4f, 0, 0.1f, d.z - 2.5f, d.z + 2.5f);
            Flush("Auto World desk"); WorldLetters(holder, d + V(0.49f, 0.62f, 0), 90, "AUTO WORLD", 0.42f, "#FFF3DC", 4);
            foreach (int e in new[] { -1, 1 }) Put("computerScreen", d + V(-0.1f, 1.09f, e * 1.3f), 270, V(0.6f, 0.45f, 0.2f)); Put("plantSmall2", d + V(0, 1.09f, 2.3f), 0, V(0.3f, 0.35f, 0.3f));
            foreach (var (n, at, yaw, size) in new[] {
                ("loungeSofaLong", V(-201.2f, 0.04f, 25.2f), 0f, V(3.4f, 0.8f, 0.95f)), ("loungeDesignChair", V(-204.0f, 0.04f, 28.6f), 90f, V(0.9f, 0.85f, 0.9f)), ("loungeDesignChair", V(-198.4f, 0.04f, 28.6f), 270f, V(0.9f, 0.85f, 0.9f)), ("tableCoffee", V(-201.2f, 0.04f, 28.0f), 0f, V(1.5f, 0.42f, 0.8f)),
                ("palmPot", V(-197.6f, 0.04f, 24.8f), 0f, V(1.1f, 2.8f, 1.1f)), ("palmPot", V(-216.6f, 0.04f, 24.8f), 0f, V(1.1f, 2.8f, 1.1f)), ("palmPot", V(-197.6f, 0.04f, 71.2f), 0f, V(1.1f, 2.8f, 1.1f)), ("palmPot", V(-216.6f, 0.04f, 71.2f), 0f, V(1.1f, 2.8f, 1.1f)),
                ("planterBox", V(-197.4f, 0.04f, 41.0f), 90f, V(2.4f, 0.9f, 0.6f)), ("planterBox", V(-197.4f, 0.04f, 55.0f), 90f, V(2.4f, 0.9f, 0.6f)) }) Put(n, at, yaw, size);
            // The elevator down to the garage: a steel and timber box of its own by the south glass.
            {
                var at = V(-213.6f, 0, 26.0f); var pod = new GameObject("Auto World elevator").transform; pod.SetParent(holder, false); pod.SetPositionAndRotation(at, Quaternion.Euler(0, 90, 0)); WorldLift = HomeLift.Build(pod);
                float w = HomeLift.Wide / 2 + 0.13f, o = 1.2f; foreach (int e in new[] { -1, 1 }) { B(timber, Mathf.Min(at.x + e * w, at.x + e * o), Mathf.Max(at.x + e * w, at.x + e * o), 0, 3.3f, at.z - 0.3f, at.z); B(steel, Mathf.Min(at.x + e * 0.95f, at.x + e * o), Mathf.Max(at.x + e * 0.95f, at.x + e * o), 0, 3.3f, at.z - 2.15f, at.z - 0.3f); }
                B(steel, at.x - o, at.x + o, 0, 3.3f, at.z - 2.25f, at.z - 2.15f); B(timber, at.x - w, at.x + w, 2.82f, 3.3f, at.z - 0.3f, at.z); B(black, at.x - o - 0.08f, at.x + o + 0.08f, 3.3f, 3.4f, at.z - 2.33f, at.z + 0.08f); B(amber, at.x - o, at.x + o, 3.28f, 3.3f, at.z + 0.0f, at.z + 0.03f);
                Flush("Auto World elevator box");
            }
            Lamp(st + V(0, 6.4f, 0), 15, 9, "#FFF4E2"); Lamp(V(-207, 6.5f, 33), 16, 7, "#FFEBCF"); Lamp(V(-207, 7, mid), 13, 5, "#FFF4E2");
            yield return null;

            // ----- The concourse: terrazzo with a brass line down each side, benches and trees up the middle, lamps between the skylight ribs.
            k.Ground(Surf.Get("terrazzo", "#C9C4BA"), Rect.MinMaxRect(H.xMin + T, mid - WorldAisle, WorldLobby, mid + WorldAisle), 0.034f, 0.5f);
            foreach (int e in new[] { -1, 1 }) { B(brass, H.xMin + T, WorldLobby, 0.03f, 0.041f, mid + e * 3.6f - 0.04f, mid + e * 3.6f + 0.04f); B(Surf.Get("terrazzo", "#55585D"), H.xMin + T, WorldLobby, 0.028f, 0.038f, mid + e * 4.5f - 0.5f, mid + e * 4.5f + 0.5f); }
            for (int i = 0; i < WorldCols; i++)
            {
                float x = WorldFirstX - WorldBay * i - WorldBay / 2; if (i == WorldCols - 1) break;
                B(slab, x - 1.7f, x + 1.7f, 0.03f, 0.5f, mid - 0.6f, mid + 0.6f); B(Surf.Get("dirt", "#4A3828"), x - 1.6f, x + 1.6f, 0.5f, 0.51f, mid - 0.5f, mid + 0.5f); foreach (int e in new[] { -1, 1 }) B(timber, x - 1.7f, x + 1.7f, 0.44f, 0.51f, mid + e * 0.86f - 0.24f, mid + e * 0.86f + 0.24f); foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) B(black, x + f * 1.4f - 0.05f, x + f * 1.4f + 0.05f, 0.03f, 0.44f, mid + e * 0.86f - 0.2f, mid + e * 0.86f + 0.2f);
                Put("palmPot", V(x - 0.9f, 0.4f, mid), 40 * i, V(1.1f, 3.0f, 1.1f), i); Put("palmPot", V(x + 0.9f, 0.4f, mid), 70 * i, V(1.0f, 2.4f, 1.0f), i + 1);
            }
            Flush("Auto World concourse floor", false);
            for (float x = H.xMin + 3; x < WorldLobby - 1; x += 5) foreach (int e in new[] { -1, 1 }) { B(black, x - 0.9f, x + 0.9f, WorldTop - 0.28f, WorldTop - 0.18f, mid + e * 3.0f - 0.07f, mid + e * 3.0f + 0.07f); B(lamp, x - 0.88f, x + 0.88f, WorldTop - 0.3f, WorldTop - 0.28f, mid + e * 3.0f - 0.05f, mid + e * 3.0f + 0.05f); }
            foreach (int e in new[] { -1, 1 }) B(deck, H.xMin + T, WorldLobby, WorldTop, WorldTop + 0.12f, Mathf.Min(mid + e * 3.6f, mid + e * WorldAisle), Mathf.Max(mid + e * 3.6f, mid + e * WorldAisle));
            Flush("Auto World concourse lamps", false, WorldCeiling);
            // The far end: a mural wall and a snack corner.
            float ex = H.xMin + T; B(Surf.Get("brick", "#7A3F2E"), ex, ex + 0.06f, 0, WorldTop, mid - WorldAisle, mid + WorldAisle); Flush("Auto World end wall");
            WorldLetters(holder, V(ex + 0.1f, 4.6f, mid), 90, "DRIVE IT HOME", 1.0f, "#FF9A3C", 9.5f); Put("vending", V(ex + 0.55f, 0.04f, mid - 3), 90, V(1.0f, 1.9f, 0.8f)); Put("vending", V(ex + 0.55f, 0.04f, mid - 1.9f), 90, V(1.0f, 1.9f, 0.8f), 2); Put("bench", V(ex + 0.6f, 0.04f, mid + 2), 90, V(2.4f, 0.5f, 0.6f));
            for (int i = 0; i < 4; i++) Lamp(V(-238 - i * 44, 6, mid), 15, 4, "#FFF4E2");
            yield return null;

            foreach (var h in BrandHalls) { DressBrandHall(holder, k, h, Lamp); yield return null; }
        }

        /// Floor, walls, ceiling, sign and furniture of one hall, in one of four moods.
        void DressBrandHall(Transform holder, Kit k, BrandHall h, System.Action<Vector3, float, float, string> lamp)
        {
            // garage: brick, sealed concrete, timber trusses. trail: slats, dirt and stone. gallery: white, dark mirror floor. steel: ribbed metal, checker plate.
            var black = Pt("#17191D", 0.55f); var steel = Surf.Get("brushed", "#A9AFB6"); var neon = Shapes.Glow(Shapes.Hex(h.Hex)); var glow = Shapes.Glow(Shapes.Hex("#FFF6E6")); var timber = Surf.Get("timber", h.Style == 1 ? "#9A6B40" : "#5E4029");
            var floor = h.Style switch { 0 => Surf.Get("concrete", "#8E8B85"), 1 => Surf.Get("concrete", "#B09A7C"), 2 => Surf.Get("tile", "#2B2E34", 0.6f), _ => Surf.Get("concrete", "#5D6066") };
            var back = h.Style switch { 0 => Surf.Get("brick", "#8C4A35"), 1 => Surf.Get("planks", "#8A6240"), 2 => Surf.Get("plaster", "#EDEBE6"), _ => Surf.Get("corrugated", "#565C64") };
            var stand = h.Style switch { 0 => Surf.Get("tile", "#D8D4CA", 0.8f), 1 => Surf.Get("sand", "#C09A68"), 2 => Pt("#101216", 0.85f), _ => Surf.Get("brushed", "#7C838B") };
            float s = h.Side, half = WorldBay / 2 - 0.2f, deep = WorldBay - 0.4f, top = WorldTop;
            void Flush(string name, bool shadows, Transform to) => k.Build(to, name, shadows);
            // A box given in the hall's own terms: u across, y up, w in from the concourse.
            void B(Material m, float u0, float u1, float y0, float y1, float w0, float w1) { var a = h.At(u0, y0, w0); var b = h.At(u1, y1, w1); k.Box(m, (a + b) / 2, V(Mathf.Abs(b.x - a.x), Mathf.Abs(b.y - a.y), Mathf.Abs(b.z - a.z)), 0, 0.5f, true, true); }
            void Put(string n, float u, float w, float yaw, Vector3 size, int seed = 1, float y = 0.04f) => Fit.Make(holder, n, h.At(u, y, w), s > 0 ? yaw : 180 - yaw, size, seed);      // yaw 180: faces the concourse
            float face = s > 0 ? 180 : 0;

            k.Ground(floor, h.Floor, 0.036f, 0.5f);
            // Cladding inside the shell: back wall, and the lower part of the side walls.
            B(back, -half, half, 0.04f, 5.3f, deep - 0.05f, deep); B(back, -half, half, 6.8f, top, deep - 0.05f, deep);
            foreach (int e in new[] { -1, 1 }) { B(back, e * half, e * (half - 0.05f), 0.04f, h.Style == 2 ? top : 3.0f, 0.8f, deep); B(h.Style == 2 ? neon : steel, e * half, e * (half - 0.08f), 3.0f, 3.06f, 0.8f, deep); B(black, e * half, e * (half - 0.07f), 0.04f, 0.22f, 0.8f, deep); }
            B(black, -half, half, 0.04f, 0.22f, deep - 0.07f, deep);

            // A stand under each vehicle with a line of the brand's light round it; empty ones are left as floor.
            for (int i = 0; i < h.Kits.Length; i++) { int e = i % 2 == 0 ? -1 : 1; float w = 3.6f + i / 2 * 4.6f; B(neon, e * 3.0f, e * 9.72f, 0.036f, 0.056f, w - 1.62f, w + 1.62f); B(stand, e * 3.05f, e * 9.72f, 0.036f, 0.07f, w - 1.57f, w + 1.57f); }
            Flush("Hall floor " + h.Name, false, holder);

            // A framed picture of each vehicle on the wall over it.
            for (int i = 0; i < h.Kits.Length; i++)
            {
                var pic = CarTiles.Get("bl-" + h.Kits[i]); if (pic == null) continue;
                int e = i % 2 == 0 ? -1 : 1; float w = 3.6f + i / 2 * 4.6f, y = 4.36f, wall = e * (h.Style == 2 ? half - 0.05f : half);
                B(black, wall, wall - e * 0.07f, y - 1.02f, y + 1.02f, w - 1.72f, w + 1.72f); B(neon, wall, wall - e * 0.05f, y - 1.06f, y + 1.06f, w - 1.76f, w + 1.76f);
                var go = new GameObject("Picture " + h.Kits[i], typeof(RectTransform)); go.transform.SetParent(holder, false); go.transform.SetPositionAndRotation(h.At(wall - e * 0.085f, y, w), Quaternion.Euler(0, e > 0 ? 90 : 270, 0));
                go.AddComponent<Canvas>().renderMode = RenderMode.WorldSpace; var rt = (RectTransform)go.transform; rt.sizeDelta = new Vector2(330, 190); rt.localScale = Vector3.one * 0.01f;
                var bg = Ui.Panel("Back", rt, Color.Lerp(Shapes.Hex(h.Hex), Color.black, 0.6f), false, 6f); Ui.Stretch(bg.rectTransform);
                var im = new GameObject("Car", typeof(RectTransform)).AddComponent<UnityEngine.UI.Image>(); im.transform.SetParent(rt, false); im.sprite = pic; im.preserveAspect = true; Ui.Place(im.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(316, 178));
            }
            Flush("Hall frames " + h.Name, false, holder);

            // The brand on the back wall, on a dark board framed in its color, and over the mouth of the hall.
            B(black, -7.2f, 7.2f, 2.3f, 5.2f, deep - 0.18f, deep - 0.05f); foreach (float y in new[] { 2.26f, 5.2f }) B(neon, -7.2f, 7.2f, y, y + 0.04f, deep - 0.2f, deep - 0.05f); foreach (int e in new[] { -1, 1 }) B(neon, e * 7.2f, e * 7.24f, 2.26f, 5.24f, deep - 0.2f, deep - 0.05f);
            Flush("Hall board " + h.Name, false, holder);
            float big = h.Name.Length > 14 ? 1.0f : h.Name.Length > 9 ? 1.35f : 1.7f;
            WorldLetters(holder, h.At(0, 4.05f, deep - 0.22f), face, h.Name, big, "#FFFFFF", 14); WorldLetters(holder, h.At(0, 2.85f, deep - 0.22f), face, h.Sub, 0.42f, h.Hex, 14);
            B(black, -half + 0.4f, half - 0.4f, 4.75f, 6.35f, 0.1f, 0.42f); B(neon, -half + 0.4f, half - 0.4f, 4.7f, 4.75f, 0.08f, 0.44f); foreach (int e in new[] { -1, 1 }) B(steel, e * 6 - 0.03f, e * 6 + 0.03f, 6.35f, top, 0.22f, 0.28f);
            Flush("Hall sign " + h.Name, false, WorldCeiling);
            WorldLetters(WorldCeiling, h.At(0, 5.55f, 0.07f), face, h.Name, h.Name.Length > 14 ? 0.95f : 1.25f, "#FFFFFF", 16); WorldLetters(WorldCeiling, h.At(0, 5.55f, 0.45f), face + 180, h.Name, 0.95f, h.Hex, 16);

            // Overhead: the deck, then trusses, beams, light rings or open steel with ducts.
            B(h.Style == 2 ? Surf.Get("plaster", "#DAD8D2") : h.Style == 1 ? Surf.Get("planks", "#7E5A3A") : Pt("#33373D", 0.3f), -half - 0.2f, half + 0.2f, top, top + 0.1f, 0, deep);
            if (h.Style <= 1) for (int i = 0; i < 4; i++)
            {
                float w = 3.0f + i * 4.8f; B(timber, -half, half, top - 0.28f, top - 0.04f, w - 0.11f, w + 0.11f); B(timber, -half, half, top - 1.2f, top - 1.0f, w - 0.09f, w + 0.09f);
                for (int j = 0; j < 8; j++) { float u = -half + 0.3f + j * 2.42f; bool up = j % 2 == 0; k.Tube(timber, h.At(u, up ? top - 1.1f : top - 0.16f, w), h.At(u + 2.42f, up ? top - 0.16f : top - 1.1f, w), 0.065f, 6); }
            }
            if (h.Style == 3) { foreach (int e in new[] { -1, 1 }) { k.Tube(steel, h.At(e * 8.2f, top - 0.55f, 0.9f), h.At(e * 8.2f, top - 0.55f, deep - 0.2f), 0.32f, 18); for (int i = 0; i < 6; i++) k.Tube(black, h.At(e * 8.2f, top - 0.55f, 2 + i * 3.1f), h.At(e * 8.2f, top - 0.55f, 2.07f + i * 3.1f), 0.34f, 18); } for (int i = 0; i < 5; i++) { float w = 1.8f + i * 4.2f; B(black, -half, half, top - 0.24f, top - 0.2f, w - 0.1f, w + 0.1f); B(black, -half, half, top - 0.2f, top - 0.02f, w - 0.02f, w + 0.02f); } }
            if (h.Style == 2)
                // Hexagons of light over the aisle and the stands.
                for (int i = 0; i < 3; i++) for (int j = -1; j <= 1; j++) { float u = j * 5.2f, w = 4.2f + i * 5.6f + (j == 0 ? 0 : 1.4f); for (int n = 0; n < 6; n++) { float a = n * 60 * Mathf.Deg2Rad, b = (n + 1) * 60 * Mathf.Deg2Rad; k.Tube(glow, h.At(u + Mathf.Cos(a) * 1.75f, top - 0.18f, w + Mathf.Sin(a) * 1.75f), h.At(u + Mathf.Cos(b) * 1.75f, top - 0.18f, w + Mathf.Sin(b) * 1.75f), 0.045f, 6); } }
            else
                for (int i = 0; i < 4; i++) foreach (int e in new[] { -1, 1 }) { float w = 3.6f + i * 4.6f, y = h.Style == 3 ? top - 1.3f : top - 1.55f; B(black, e * 4.0f, e * 8.0f, y, y + 0.09f, w - 0.13f, w + 0.13f); B(glow, e * 4.05f, e * 7.95f, y - 0.02f, y, w - 0.1f, w + 0.1f); foreach (float u in new[] { 4.4f, 7.6f }) k.Tube(black, h.At(e * u, y + 0.09f, w), h.At(e * u, top, w), 0.01f, 5, false); }
            Flush("Hall ceiling " + h.Name, false, WorldCeiling);

            // Between the last two rows, against the back wall: somewhere to sit, and things that belong with the trucks.
            Put("loungeSofaLong", 0, deep - 0.75f, 180, V(3.0f, 0.8f, 0.95f)); Put("tableCoffee", 0, deep - 2.3f, 0, V(1.3f, 0.42f, 0.7f));
            foreach (int e in new[] { -1, 1 }) Put("pottedPlant", e * 2.25f, deep - 0.6f, 0, V(0.7f, 1.6f, 0.7f), e + 2);
            var free = new List<(int e, float w)>(); for (int i = h.Kits.Length; i < 8; i++) free.Add((i % 2 == 0 ? -1 : 1, 3.6f + i / 2 * 4.6f));
            int g = 0;
            foreach (var (e, w) in free)
            {
                float yaw = e < 0 ? 90 : 270, u = e * (half - 0.5f);
                switch ((h.Col * 2 + (h.Side > 0 ? 0 : 1) + g++) % 4)
                {
                    case 0:     // the tool wall
                        Put("workbench", u, w, yaw, V(3.0f, 0.95f, 0.8f)); Put("pegTools", e * (half - 0.07f), w, yaw, V(3.0f, 1.3f, 0.05f), 1, 1.4f); Put("toolChest", e * (half - 0.45f), w + 1.4f, yaw, V(1.1f, 1.35f, 0.6f)); break;
                    case 1:     // tires, stacked
                        for (int n = 0; n < 4; n++) for (int y = 0; y < 4 - n % 2; y++) Put("debris-tire", e * (half - 0.6f - n % 2 * 0.95f), w - 1.0f + n * 0.72f, 30 * y, V(0.86f, 0.28f, 0.86f), n, 0.04f + y * 0.28f); break;
                    case 2:     // camp: chairs round a fire pit under a string of lights
                        Put("firePit", e * 6.6f, w, 0, V(1.1f, 0.45f, 1.1f)); Put("loungeChairRelax", e * 8.2f, w - 0.8f, yaw, V(0.8f, 0.9f, 0.9f)); Put("loungeChairRelax", e * 8.2f, w + 0.8f, yaw, V(0.8f, 0.9f, 0.9f), 2); break;
                    default:    // signing table
                        Put("tableRound", e * 6.8f, w, 0, V(1.3f, 0.75f, 1.3f)); Put("chairModernCushion", e * 8.0f, w, yaw, V(0.6f, 0.9f, 0.6f)); Put("chairModernCushion", e * 5.6f, w, yaw + 180, V(0.6f, 0.9f, 0.6f)); Put("cup-coffee", e * 6.8f, w, 0, V(0.12f, 0.14f, 0.12f), 1, 0.8f); break;
                }
            }
            lamp(h.At(0, 5.0f, 6.0f), 14, h.Style == 2 ? 8 : 7, h.Style == 2 ? "#FFFFFF" : "#FFEBCF"); lamp(h.At(0, 5.0f, 14.5f), 13, h.Style == 2 ? 7 : 6, h.Style == 2 ? "#FFFFFF" : "#FFEBCF");
        }
    }

    /// Pictures of the cars sold at Auto World (Resources/PocketPet/CarTiles, made by Tools/blender/tiles.py).
    public static class CarTiles
    {
        static readonly Dictionary<string, Sprite> made = new Dictionary<string, Sprite>();
        static readonly Dictionary<string, ResourceRequest> coming = new Dictionary<string, ResourceRequest>();
        /// Reads one in on the side: Get on a picture that isn't here waits for everything else being read in at that moment.
        public static IEnumerable<int> Fetch(string kit)
        {
            if (made.TryGetValue(kit, out var s) && s != null) yield break;
            if (!coming.TryGetValue(kit, out var r)) coming[kit] = r = Resources.LoadAsync<Texture2D>("PocketPet/CarTiles/" + kit.Substring(3));
            // Someone who wants it all now, without letting a picture go by, doesn't get it that way: then Get waits for it.
            int frame = Time.frameCount; float from = Time.realtimeSinceStartup; while (!r.isDone && (Time.frameCount != frame || Time.realtimeSinceStartup - from < 0.05f)) { if (Time.frameCount != frame) { frame = Time.frameCount; from = Time.realtimeSinceStartup; } yield return 0; }
        }
        public static Sprite Get(string kit)
        {
            if (made.TryGetValue(kit, out var s) && s != null) return s;
            Texture2D t; if (coming.TryGetValue(kit, out var r)) { t = r.asset as Texture2D; coming.Remove(kit); } else t = Resources.Load<Texture2D>("PocketPet/CarTiles/" + kit.Substring(3));
            // The picture is the middle 384 x 216 of 512 x 256: the phone only squeezes pictures with small copies when
            // their sides are powers of two (these took 68 MB before).
            return made[kit] = t != null ? Sprite.Create(t, new Rect((t.width - 384) / 2, (t.height - 216) / 2, 384, 216), new Vector2(0.5f, 0.5f), 100) : null;
        }
    }
}

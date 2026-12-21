using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Life in Italia, the city side: the buildings that hold the six Italian businesses and
    /// the six homes you can buy, their front doors and signs, the winery in the Val d'Oro,
    /// the gondola office on the lagoon, café counters, the vineyard and lemon jobs, and the
    /// locals who walk the streets (built once with the rest of the country).
    public static partial class Aurelia
    {
        public struct DoorSpot { public Vector3 Door, Stand; public float Face; public bool Ok; }

        /// Door spots by id: the six businesses (their BizDef ids) and "home0".."home5".
        public static readonly Dictionary<string, DoorSpot> Doors = new Dictionary<string, DoorSpot>();
        /// Little counters you can use (espresso, gelato, pizza, spritz, lemon granita).
        public static readonly List<(string kind, DoorSpot at)> Counters = new List<(string, DoorSpot)>();
        /// Job spots: grape harvest, lemon picking, the tour guide desk.
        public static readonly Dictionary<string, DoorSpot> Jobs = new Dictionary<string, DoorSpot>();
        /// Paths the walking locals follow (world points).
        public static readonly List<(Vector3 a, Vector3 b)> Strolls = new List<(Vector3, Vector3)>();

        public static readonly string[] HomeNames = { "Attico Navona", "Casa Oltrefiume", "Villa Limonaia", "Torre Montecielo", "Podere Val d'Oro", "Palazzo sul Canale" };
        public static readonly string[] HomeAbout =
        {
            "A top-floor apartment over the Rotonda with a roof terrace of lemon trees and a view of every dome in Aurelia.",
            "A painted house across the river, on a lane of trattorias and ivy, with a courtyard and a rooftop table for eight.",
            "A white villa on the cliffs above Positina: lemon terraces, a pool over the sea and the whole coast at sunset.",
            "A medieval stone tower inside Montecielo's walls, four floors up a spiral stair, with the valley under your windows.",
            "A stone farmhouse in the vines of the Val d'Oro with cypress lanes, an olive press and your own wine cellar.",
            "A Gothic palazzo on the Laguna's grand canal with a water gate, a piano nobile and a boat at your door.",
        };
        public static readonly int[] HomePrice = { 680000, 420000, 1250000, 560000, 890000, 1600000 };

        static void LifeSpots()
        {
            Doors.Clear(); Counters.Clear(); Jobs.Clear(); Strolls.Clear();

            // The businesses, on the best corners in town.
            Doors["trattoria"] = FrontDoor(-104, -250, "Trattoria da Nonna Rosa", "#F3E3C0", "#8E2A2A");
            Doors["gelato"] = FrontDoor(350, 150, "Gelateria del Ponte", "#FFF4F7", "#C9547A");
            Doors["moda"] = FrontDoor(4, -300, "MODA AURELIA", "#F2F0EA", "#1C1C22");
            Doors["hotelf"] = FrontDoor(-250, 506, "Hotel Fontana", "#E9C46A", "#3A2A1A");
            Winery(1902, 620);
            Doors["cantina"] = FrontDoor(1902, 607, "Cantina Val d'Oro", "#F1E3C3", "#6B2737");
            Doors["gondole"] = GondolaOffice();

            // The homes.
            Doors["home0"] = FrontDoor(-150, -92, HomeNames[0], "#F2F0EA", "#3E5E3A");
            Doors["home1"] = FrontDoor(650, -292, HomeNames[1], "#F2F0EA", "#6B4A32");
            House(Rect.MinMaxRect(-2392, 950, -2368, 966), EuroTex.Stucco("#F6F2EA"), 2, roof, true);
            Doors["home2"] = FrontDoor(-2380, 946, HomeNames[2], "#2E5E7E", "#F6F2EA");
            Doors["home3"] = FrontDoor(2322, 1010, HomeNames[3], "#F2F0EA", "#5B4A3A");
            House(Rect.MinMaxRect(2040, 728, 2062, 740), EuroTex.Stone("#C9B08A"), 2, roof, false);
            House(Rect.MinMaxRect(2062, 730, 2070, 738), EuroTex.Stone("#C9B08A"), 1, roof, false);
            Doors["home4"] = FrontDoor(2050, 724, HomeNames[4], "#F2F0EA", "#5B4A3A");
            Doors["home5"] = FrontDoor(2240, -572, HomeNames[5], "#E9C46A", "#3A2A1A");

            // Counters: an espresso bar, gelato, pizza al taglio and a spritz bar around town.
            Counters.Add(("espresso", FrontDoor(-40, -96, "Bar Centrale", "#F2F0EA", "#2B2723")));
            Counters.Add(("pizza", FrontDoor(-196, 300, "Pizza al Taglio", "#F2F0EA", "#A8452F")));
            Counters.Add(("spritz", FrontDoor(446, -100, "Spritz & Co.", "#F2F0EA", "#E06A1B")));
            Counters.Add(("gelato", FrontDoor(-96, 520, "Gelato", "#FFF4F7", "#C9547A")));
            Counters.Add(("espresso", FrontDoor(2400, -960, "Caffè del Leone", "#E9C46A", "#3A2A1A")));
            Counters.Add(("granita", FrontDoor(-2390, 600, "Limoncello", "#F6E05E", "#2E5E3A")));

            // Jobs.
            Jobs["harvest"] = Spot(1840, 612, 0);       // the vineyard gate, across the road from the cantina
            Jobs["lemons"] = Spot(-2330, 500, 90);      // the lemon terraces above Positina
            Jobs["guide"] = Spot(-500, 214, 0);         // the Arena's south gap

            // Walking routes: along the avenues, Piazza Lunga, the embankment, the Laguna fondamenta.
            void S(float x0, float z0, float x1, float z1) => Strolls.Add((P(x0, z0), P(x1, z1)));
            S(-90, -390, -90, -110); S(-10, -110, -10, -390); S(-60, -380, -60, -120);
            S(-395, -1200, -395, 1000); S(5, -1200, 5, 1000); S(805, -1200, 805, 1000);
            S(-1200, 5, 1200, 5); S(-1200, -395, 1200, -395); S(-1200, 405, 1200, 405);
            S(347, -1100, 347, 1000); S(453, -1000, 453, 1000);
            S(-560, 230, -440, 230); S(-300, 395, -200, 395); S(-95, 495, -5, 495);
            S(2390, -1130, 2600, -1130); S(2390, -960, 2600, -960); S(1850, -570, 2600, -570); S(1850, -508, 2600, -508);
            S(2240, 940, 2360, 1090); S(-2540, 640, -2540, 300);
        }

        static DoorSpot Spot(float x, float z, float face)
        {
            float h = Height(x, z);
            return new DoorSpot { Door = P(x, h, z), Stand = P(x, h, z), Face = face, Ok = true };
        }

        /// The front door of the building nearest local (x, z), on the side that faces the
        /// point, with a sign over it. Picks a wall you can actually stand in front of.
        static DoorSpot FrontDoor(float x, float z, string sign, string signHex, string boardHex)
        {
            var q = new Vector2(L.Origin.x + x, L.Origin.y + z);
            DoorSpot best = default; float bestD = 60;
            foreach (var r in L.Solids)
            {
                if (r.width < 5 || r.height < 5 || r.width > 140 || r.height > 140) continue;
                if (r.xMin > q.x + 60 || r.xMax < q.x - 60 || r.yMin > q.y + 60 || r.yMax < q.y - 60) continue;
                // The four walls; take the nearest one whose outside is open ground.
                for (int side = 0; side < 4; side++)
                {
                    Vector2 n = side == 0 ? Vector2.left : side == 1 ? Vector2.right : side == 2 ? Vector2.down : Vector2.up;
                    Vector2 e;
                    if (side < 2) e = new Vector2(side == 0 ? r.xMin : r.xMax, Mathf.Clamp(q.y, r.yMin + 1.6f, r.yMax - 1.6f));
                    else e = new Vector2(Mathf.Clamp(q.x, r.xMin + 1.6f, r.xMax - 1.6f), side == 2 ? r.yMin : r.yMax);
                    float d = (q - e).magnitude + (Vector2.Dot(q - e, n) < 0 ? 25 : 0);
                    if (d >= bestD) continue;
                    var st = e + n * 1.3f;
                    if (L.Hit(st) || L.OnWater(st) || L.Hit(e + n * 0.6f)) continue;
                    bestD = d;
                    float lx = e.x - L.Origin.x, lz = e.y - L.Origin.y;
                    float h = Height(lx + n.x * 1.3f, lz + n.y * 1.3f);
                    best = new DoorSpot
                    {
                        Door = new Vector3(e.x + n.x * 0.08f, h, e.y + n.y * 0.08f),
                        Stand = new Vector3(st.x, h, st.y),
                        Face = Mathf.Atan2(-n.x, -n.y) * Mathf.Rad2Deg,
                        Ok = true,
                    };
                }
            }
            if (!best.Ok) { var s = Spot(x, z, 0); return s; }
            // The door, a sign board and the name over it (on the tile the door is in).
            var nn = new Vector3(-Mathf.Sin(best.Face * Mathf.Deg2Rad), 0, -Mathf.Cos(best.Face * Mathf.Deg2Rad));
            var k = K(best.Door.x - L.Origin.x, best.Door.z - L.Origin.y);
            var side3 = Vector3.Cross(Vector3.up, nn);
            var c = best.Door;
            k.Box(Shapes.Mat(Shapes.Hex("#3B2A1E"), 0.35f), c + Vector3.up * 1.25f + nn * 0.04f, new Vector3(1.8f, 2.5f, 0.12f), Quaternion.LookRotation(nn), Vector2.one);
            k.Box(Shapes.Mat(Shapes.Hex("#C9A227"), 0.8f), c + Vector3.up * 1.2f + nn * 0.12f + side3 * 0.6f, new Vector3(0.08f, 0.08f, 0.08f), Quaternion.LookRotation(nn), Vector2.one);
            k.Box(Shapes.Mat(Shapes.Hex(boardHex), 0.3f), c + Vector3.up * 3.05f + nn * 0.1f, new Vector3(Mathf.Clamp(sign.Length * 0.32f + 0.8f, 2.6f, 7f), 0.62f, 0.12f), Quaternion.LookRotation(nn), Vector2.one);
            var holder = new GameObject("Sign " + sign).transform;
            holder.SetParent(L.Tile(c), false);
            holder.position = c + Vector3.up * 3.05f + nn * 0.17f;
            float yaw = Mathf.Atan2(nn.x, nn.z) * Mathf.Rad2Deg;
            Jet.Letters(holder, Vector3.zero, yaw, sign, signHex, Mathf.Clamp(sign.Length * 0.32f + 0.6f, 2.4f, 6.8f), 0.46f);
            return best;
        }

        /// Cantina Val d'Oro: a long stone winery with a loggia, barrels and a tasting terrace.
        static void Winery(float x, float z)
        {
            var wallM = EuroTex.Stone("#C8AE86");
            House(Rect.MinMaxRect(x - 14, z - 8, x + 14, z + 8), wallM, 2, roof, false);
            House(Rect.MinMaxRect(x + 14, z - 6, x + 24, z + 4), wallM, 1, roof, false);
            var k = K(x, z);
            float h = Height(x, z - 10);
            var oak = Shapes.Mat(Shapes.Hex("#7A4E2D"), 0.3f); var hoop = Shapes.Mat(Shapes.Hex("#3A3A3A"), 0.6f);
            for (int i = 0; i < 6; i++)
            {
                var at = P(x - 12 + i * 1.6f, h + 0.5f, z - 8.9f);
                k.Cyl(oak, at - Vector3.up * 0.5f, 0.5f, 1.05f, 10, true);
                k.Cyl(hoop, at - Vector3.up * 0.2f, 0.52f, 0.06f, 10, false);
                k.Cyl(hoop, at + Vector3.up * 0.3f, 0.52f, 0.06f, 10, false);
            }
            // Tasting terrace: tables under a pergola.
            var white2 = Shapes.Mat(Shapes.Hex("#F2F0EA"), 0.3f);
            for (int i = 0; i < 3; i++)
            {
                var t = P(x + 4 + i * 3.2f, h, z - 11.5f);
                k.Cyl(white2, t, 0.06f, 0.75f, 6, false);
                k.Cyl(white2, t + Vector3.up * 0.75f, 0.6f, 0.04f, 10, true);
            }
            for (int i = 0; i < 4; i++) k.Cyl(bark, P(x + 2 + i * 3.6f, h, z - 13), 0.1f, 2.6f, 6, false);
            k.Box(vine, P(x + 7.4f, h + 2.65f, z - 11.5f), new Vector3(12, 0.25f, 3.6f), 0, 0.5f);
        }

        /// The gondola company's booth on the quay by Piazza del Leone.
        static DoorSpot GondolaOffice()
        {
            if (GondolaDock == Vector3.zero) return default;
            var c = GondolaDock + new Vector3(10, 0, 3.4f);
            var k = K(c.x - L.Origin.x, c.z - L.Origin.y);
            k.Box(Shapes.Mat(Shapes.Hex("#2B2723"), 0.35f), c + Vector3.up * 1.3f, new Vector3(3.2f, 2.6f, 2.2f), 0, 0.5f);
            k.Box(Shapes.Mat(Shapes.Hex("#E9E2D0"), 0.3f), c + Vector3.up * 2.75f, new Vector3(3.6f, 0.3f, 2.6f), 0, 0.5f);
            k.Box(Shapes.Mat(Shapes.Hex("#C9A227"), 0.6f), c + new Vector3(0, 1.1f, -1.12f), new Vector3(2.4f, 0.08f, 0.04f), 0, 0.5f);
            L.Solid(Rect.MinMaxRect(c.x - 1.6f, c.z - 1.1f, c.x + 1.6f, c.z + 1.1f));
            var holder = new GameObject("Sign Gondole Serena").transform;
            holder.SetParent(L.Tile(c), false);
            holder.position = c + new Vector3(0, 2.2f, -1.14f);
            Jet.Letters(holder, Vector3.zero, 180, "Gondole Serena", "#E9C46A", 3.0f, 0.36f);
            return new DoorSpot { Door = c + new Vector3(0, 0, -1.15f), Stand = c + new Vector3(0, 0, -2.4f), Face = 0, Ok = true };
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Life in Sverige, the Norrhamn side: front doors and signs for the six Swedish
    /// businesses and the homes you can buy, fika counters, a korv stand, the boat rental
    /// on the Norrmalm quay and the archipelago ferry job (built once with the city).
    public static partial class Norrhamn
    {
        public static readonly Dictionary<string, Aurelia.DoorSpot> Doors = new Dictionary<string, Aurelia.DoorSpot>();
        public static readonly List<(string kind, Aurelia.DoorSpot at)> Counters = new List<(string, Aurelia.DoorSpot)>();
        public static readonly Dictionary<string, Aurelia.DoorSpot> Jobs = new Dictionary<string, Aurelia.DoorSpot>();
        /// Where the rental motorboat waits (on the water by the Norrmalm quay) and its heading.
        public static Vector3 BoatAt; public static float BoatYaw = 90;

        /// Homes 0-4 are around Norrhamn, home 5 is the fell cabin up in Kiruvik (Norrland.Doors).
        public static readonly string[] HomeNames = { "Våning på Gamla Öya", "Söderloftet", "Villa Djurö", "Stugan vid sjön", "Skärgårdsvillan", "Fjällstugan" };
        public static readonly string[] HomeAbout =
        {
            "A crooked old-town apartment over a cobbled lane: beams in the ceiling, a tiled stove and church bells at noon.",
            "A loft up on Söder with a wall of windows over the whole city, the water and the copper roofs.",
            "A yellow villa in the oaks on Djurö with a glassed-in veranda, a jetty and the tivoli lights across the water.",
            "A red cabin with white trim on a still forest lake, a wood-fired sauna and a jetty to jump off.",
            "A summer house alone on a granite islet in the archipelago. You get there by boat. Nobody else does.",
            "A timber cabin in Kiruvik under the northern lights, with a fireplace, reindeer skins and the fells out back.",
        };
        public static readonly int[] HomePrice = { 740000, 460000, 1150000, 380000, 1450000, 320000 };
        public static readonly string[] HomeWhere = { "Norrhamn, Gamla Öya", "Norrhamn, Söder", "Norrhamn, Djurö", "Sjöskogen lakes", "Skärgården", "Kiruvik, far north" };

        static void LifeSpots()
        {
            Doors.Clear(); Counters.Clear(); Jobs.Clear();

            // The businesses.
            Doors["fika"] = FrontDoor(350, 152, "Fikabaren Kanel", "#F6EBD9", "#7A4A2A");
            Doors["krogen"] = FrontDoor(-80, -60, "Gamla Krogen", "#E9C46A", "#2B2723");
            Doors["nordstjarna"] = FrontDoor(300, 300, "Hotell Nordstjärnan", "#E9C46A", "#1E2A3A");
            Doors["norrsken"] = FrontDoor(450, 250, "NORRSKEN DESIGN", "#F2F0EA", "#1C1C22");
            Doors["bryggeri"] = FrontDoor(60, -518, "Bryggeri Söder", "#F1E3C3", "#3A5A3A");
            Doors["skargard"] = Kiosk(860, 154, "Skärgårdsbåtar", "#F2F0EA", "#1E3A5F");
            BoatAt = P(850, Town.OceanY + 0.1f, 136); BoatYaw = 90;

            // The homes (home 5 is in Kiruvik).
            Doors["home0"] = FrontDoor(150, -60, HomeNames[0], "#F2F0EA", "#5B3A2A", true);
            Doors["home1"] = FrontDoor(-250, -616, HomeNames[1], "#F2F0EA", "#2B2F36", true);
            Villa(Rect.MinMaxRect(660, 72, 682, 88));
            Doors["home2"] = FrontDoor(671, 68, HomeNames[2], "#F2F0EA", "#3A5A3A", true);
            var lake = Lakes[0];
            Doors["home3"] = FrontDoor(lake.center.x - 9, lake.yMin - 13, HomeNames[3], "#F2F0EA", "#8E2A20", true);
            foreach (var r in Islets)
            {
                int i = Islets.IndexOf(r);
                if (i % 3 != 0 || r.width <= 50 || r.height <= 40) continue;
                Doors["home4"] = FrontDoor(r.center.x - 2, r.center.y - 5.5f, HomeNames[4], "#F2F0EA", "#2D5DA8", true);
                break;
            }

            // Counters.
            Counters.Add(("fika", FrontDoor(-30, -108, "Kaffestugan", "#F6EBD9", "#7A4A2A")));
            Counters.Add(("fika", FrontDoor(620, 352, "Konditori Ljung", "#F6EBD9", "#6B2737")));
            Counters.Add(("korv", Kiosk(250, 156, "Korvkiosken", "#F2F0EA", "#C8322E")));
            Counters.Add(("glass", Kiosk(1000, 98, "Glass", "#FFF4F7", "#2D5DA8")));
            Counters.Add(("smorgas", FrontDoor(-210, -616, "Räkmackan", "#F2F0EA", "#E07A2E")));

            // Jobs.
            Jobs["ferry"] = Spot(-60, 70, 180);          // the old-town quay, where the archipelago ferries leave
            Jobs["forest"] = Spot(-2150, -600, 90);      // the forestry yard by the airport road
            if (SaunaDoor != Vector3.zero) Jobs["sauna"] = new Aurelia.DoorSpot { Door = SaunaDoor, Stand = SaunaDoor, Face = 180, Ok = true };
        }

        static Aurelia.DoorSpot FrontDoor(float x, float z, string sign, string signHex, string boardHex, bool home = false) => Abroad.FrontDoor(L, K, Height, x, z, sign, signHex, boardHex, home);

        static Aurelia.DoorSpot Spot(float x, float z, float face)
        {
            var at = P(x, Height(x, z), z);
            return new Aurelia.DoorSpot { Door = at, Stand = at, Face = face, Ok = true };
        }

        /// A little booth on the quay (or a park path) facing north, with a sign.
        static Aurelia.DoorSpot Kiosk(float x, float z, string sign, string signHex, string boardHex)
        {
            float h = Height(x, z);
            var c = P(x, h, z + 2.4f);
            var k = K(x, z + 2.4f);
            var board = Shapes.Mat(Shapes.Hex(boardHex), 0.35f);
            k.Box(board, c + Vector3.up * 1.3f, new Vector3(3.2f, 2.6f, 2.2f), 0, 0.5f);
            k.Box(white, c + Vector3.up * 2.75f, new Vector3(3.6f, 0.3f, 2.6f), 0, 0.5f);
            k.Box(Shapes.Mat(Shapes.Hex("#D9B24A"), 0.6f), c + new Vector3(0, 1.1f, -1.12f), new Vector3(2.4f, 0.08f, 0.04f), 0, 0.5f);
            Solid(x - 1.6f, z + 1.3f, x + 1.6f, z + 3.5f);
            var holder = new GameObject("Sign " + sign).transform;
            holder.SetParent(L.Tile(c), false);
            holder.position = c + new Vector3(0, 2.2f, -1.14f);
            Jet.Letters(holder, Vector3.zero, 180, sign, signHex, Mathf.Clamp(sign.Length * 0.24f, 1.6f, 3.1f), 0.34f);
            return new Aurelia.DoorSpot { Door = c + new Vector3(0, 0, -1.15f), Stand = c + new Vector3(0, 0, -2.4f), Face = 0, Ok = true };
        }

        /// Villa Djurö: a yellow wooden villa with white trim, a veranda and a black roof.
        static void Villa(Rect r)
        {
            var k = K(r.center.x, r.center.y);
            var wall = EuroTex.Siding("#E6C566");
            const float H = 6.4f;
            var c = new[] { new Vector2(r.xMin, r.yMin), new Vector2(r.xMax, r.yMin), new Vector2(r.xMax, r.yMax), new Vector2(r.xMin, r.yMax) };
            for (int i = 0; i < 4; i++) Wall(k, wall, c[i], c[(i + 1) % 4], 0, H, new Vector2(1 / 2f, 1 / 3.2f));
            k.Gable(dark, wall, P(r.center.x, H, r.center.y), r.width, r.height, r.height * 0.45f, 0, 0.4f, 1f);
            var win = Shapes.Mat(Shapes.Hex("#3A4656"), 0.8f);
            for (float x = r.xMin + 2.5f; x < r.xMax - 1.5f; x += 3.2f)
                foreach (float y in new[] { 1.6f, 4.6f })
                    foreach (var (z, o) in new[] { (r.yMin, -1f), (r.yMax, 1f) })
                    {
                        k.Box(white, P(x, y, z + o * 0.04f), new Vector3(1.2f, 1.5f, 0.05f), 0, 0.5f);
                        k.Box(win, P(x, y, z + o * 0.07f), new Vector3(0.95f, 1.25f, 0.04f), 0, 0.5f);
                    }
            foreach (var cx in new[] { r.xMin, r.xMax }) foreach (var cz in new[] { r.yMin, r.yMax }) k.Box(white, P(cx, H / 2, cz), new Vector3(0.25f, H, 0.25f), 0, 0.5f);
            // The glassed-in veranda on the east end.
            k.Box(white, P(r.xMax + 2, 0.25f, r.center.y), new Vector3(4, 0.5f, 8), 0, 0.5f);
            k.Box(glass, P(r.xMax + 2, 1.8f, r.center.y), new Vector3(3.8f, 2.6f, 7.8f), 0, 0.5f, false);
            k.Box(white, P(r.xMax + 2, 3.2f, r.center.y), new Vector3(4.2f, 0.2f, 8.2f), 0, 0.5f);
            Solid(r.xMin, r.yMin, r.xMax + 4, r.yMax);
            // A jetty out over the water to the north.
            k.Box(wood, P(r.center.x, 0.35f, 100 + 9), new Vector3(2.4f, 0.12f, 18), 0, 0.5f);
            L.Dry.Add(L.R(r.center.x - 1.2f, 99, r.center.x + 1.2f, 118));
        }
    }
}

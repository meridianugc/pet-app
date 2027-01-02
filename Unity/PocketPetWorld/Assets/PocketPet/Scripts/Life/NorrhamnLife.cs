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
        public static readonly string[] HomeNames = { "Våning på Gamla Öya", "Söderloftet", "Villa Djurö", "Stugan vid sjön", "Skärgårdsvillan", "Fjällstugan", "Våningen i Haga", "Lägenheten vid sundet", "Lejlighed på Nyhavn" };
        /// The country or city each one stands in.
        public static string HomeLand(int i) => i == 5 ? "norrland" : i == 6 ? "gothenburg" : i == 7 ? "malmo" : i == 8 ? "copenhagen" : "sweden";
        public static readonly string[] HomeAbout =
        {
            "A crooked old-town apartment over a cobbled lane: beams in the ceiling, a tiled stove and church bells at noon.",
            "A loft up on Söder with a wall of windows over the whole city, the water and the copper roofs.",
            "A yellow villa in the oaks on Djurö with a glassed-in veranda, a jetty and the tivoli lights across the water.",
            "A red cabin with white trim on a still forest lake, a wood-fired sauna and a jetty to jump off.",
            "A summer house alone on a granite islet in the archipelago. You get there by boat. Nobody else does.",
            "A timber cabin in Kiruna under the northern lights, with a fireplace, reindeer skins and the fells out back.",
            "The top floor of a landshövdingehus in Haga: wide floorboards, a tiled stove and cinnamon buns the size of plates downstairs.",
            "A bright apartment by the sound in Malmö with a glass balcony, the turning tower next door and the bridge at sunset.",
            "Three crooked rooms behind a blue gable on Nyhavn, with the masts of the old ships right outside your windows.",
        };
        public static readonly int[] HomePrice = { 740000, 460000, 1150000, 380000, 1450000, 320000, 520000, 610000, 1280000 };
        public static readonly string[] HomeWhere = { "Stockholm, Gamla Öya", "Stockholm, Söder", "Stockholm, Djurö", "Sjöskogen lakes", "Skärgården", "Kiruna, far north", "Gothenburg, Haga", "Malmö, Västra Hamnen", "Copenhagen, Nyhavn" };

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
            Jobs["forest"] = Spot(-2167, -574, 0);       // the forestry yard by the airport road
            Counters.Add(("fika", FrontDoor(1690, 676, "Lanthandeln Ekby", "#F6EBD9", "#2F5F3E")));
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
            // Boarded walls, a hatch over a counter, a striped awning, jars and a menu, a tin roof with a ball on top.
            var up = Vector3.up; void B(Material m, float cx, float y, float cz, float sx, float sy, float sz) => k.Box(m, c + new Vector3(cx, y, cz), new Vector3(sx, sy, sz), 0, 0.5f, true, true); var skin = Surf.Get("boards", boardHex) ?? board; var brass = Shapes.Mat(Shapes.Hex("#D9B24A"), 0.7f);
            B(granite, 0, 0.08f, 0, 3.4f, 0.16f, 2.4f); foreach (int e in new[] { -1, 1 }) { B(skin, e * 1.55f, 1.4f, 0, 0.1f, 2.6f, 2.2f); foreach (int f in new[] { -1, 1 }) B(white, e * 1.55f, 1.4f, f * 1.05f, 0.16f, 2.6f, 0.16f); } B(skin, 0, 1.4f, 1.05f, 3.1f, 2.6f, 0.1f); B(skin, 0, 0.62f, -1.05f, 3.1f, 1.0f, 0.1f); B(skin, 0, 2.5f, -1.05f, 3.1f, 0.42f, 0.1f); B(white, 0, 1.14f, -1.16f, 3.2f, 0.07f, 0.5f); B(dark, 0, 1.4f, 0.98f, 3, 2.4f, 0.03f);
            foreach (float y in new[] { 1.5f, 1.95f }) { B(wood, 0, y, 0.85f, 2.8f, 0.04f, 0.26f); for (int i = 0; i < 13; i++) k.Cyl(Shapes.Mat(Shapes.Hex(new[] { "#C8322E", "#E0B330", "#F1ECE4", "#6E9A3E", "#7A4A2A" }[(i * 3 + (int)(y * 10)) % 5]), 0.5f), c + new Vector3(-1.3f + i * 0.215f, y + 0.02f, 0.85f), 0.07f, 0.2f, 8); }
            for (int i = 0; i < 12; i++) { float ax = -1.8f + i * 0.3f; var m = i % 2 == 0 ? board : white; k.Quad(m, c + new Vector3(ax, 2.35f, -2.0f), c + new Vector3(ax, 2.75f, -1.05f), c + new Vector3(ax + 0.3f, 2.75f, -1.05f), c + new Vector3(ax + 0.3f, 2.35f, -2.0f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); k.Quad(m, c + new Vector3(ax + 0.3f, 2.34f, -2.0f), c + new Vector3(ax + 0.3f, 2.74f, -1.05f), c + new Vector3(ax, 2.74f, -1.05f), c + new Vector3(ax, 2.34f, -2.0f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); B(m, ax + 0.15f, 2.26f, -2.0f, 0.3f, 0.2f, 0.02f); }
            B(white, 0, 2.78f, 0, 3.6f, 0.16f, 2.6f); k.Hip(tin, c + up * 2.86f, 3.5f, 2.5f, 0.7f, 0, 0.12f, 0.5f); k.Dome(brass, c + up * 3.55f, 0.14f, 0.26f, 8, 3); foreach (int e in new[] { -1, 1 }) k.Box(Shapes.Glow(Shapes.Hex("#FFE3A8")), c + new Vector3(e * 1.1f, 2.6f, -0.2f), new Vector3(0.2f, 0.12f, 0.2f)); B(dark, 1.95f, 0.55f, -1.5f, 0.6f, 1.0f, 0.05f); B(brass, -1.0f, 1.24f, -1.2f, 0.3f, 0.16f, 0.2f);
            Solid(x - 1.6f, z + 1.3f, x + 1.6f, z + 3.5f);
            var holder = new GameObject("Sign " + sign).transform;
            holder.SetParent(L.Tile(c), false);
            holder.position = c + new Vector3(0, 2.98f, -1.42f);
            Jet.Letters(holder, Vector3.zero, 180, sign, signHex, Mathf.Clamp(sign.Length * 0.24f, 1.6f, 3.1f), 0.34f);
            return new Aurelia.DoorSpot { Door = c + new Vector3(0, 0, -1.15f), Stand = c + new Vector3(0, 0, -2.4f), Face = 0, Ok = true };
        }

        /// Villa Djurö: a yellow wooden villa with white trim, a glassed veranda, a garden and a jetty.
        static void Villa(Rect r)
        {
            Town.EuroCottage(L, r, 0, 0, "#E6C566", 2, 2, 4, false);
            for (int i = 0; i < 6; i++) { float x = r.xMin - 6 + i * 6.8f; if (Mathf.Abs(x - r.center.x) > 4) Town.EuroTree(L, P(x, r.yMin - 4.2f), i % 2 == 0 ? Town.EuroPlant.Flowers : Town.EuroPlant.Bush, 1.1f); }
            foreach (int e in new[] { -1, 1 }) { Town.EuroFence(L, P(r.center.x + e * 1.3f, r.yMin - 5.4f), P(r.center.x + e * 8, r.yMin - 5.4f), "#F2F0EA", false); Town.EuroTree(L, P(r.center.x + e * 16, r.center.y), Town.EuroPlant.Birch, 11); } Town.EuroCafe(L, P(r.xMin - 4, r.center.y - 2), 0, "#F2EEE6", true);
            Jetty(P(r.center.x, 100), 18, false);
            L.Dry.Add(L.R(r.center.x - 1.2f, 99, r.center.x + 1.2f, 118));
        }
    }
}

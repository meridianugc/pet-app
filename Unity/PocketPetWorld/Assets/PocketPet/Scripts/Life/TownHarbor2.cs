using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Harbor part 2, the world side: the Harbor's sheds open as businesses (Harbor Fish Co. is the
    /// seafood shack, Bait & Tackle is Reel Deal Charters, the Marina Office is Bayside Yachts),
    /// yacht models built from the Harbor's own boat maker, a sea view for rooms on the water,
    /// and the seafood fittings (an iced fish case and a lobster tank).
    public partial class Town
    {
        /// Each Harbor shed's front, by its sign: the middle of the street side and which way it looks.
        public static readonly Dictionary<string, (Vector3 door, float face)> ShedDoors = new Dictionary<string, (Vector3, float)>();

        static readonly Dictionary<string, string> ShedBiz = new Dictionary<string, string> { { "HARBOR FISH CO.", "harborfish" }, { "BAIT & TACKLE", "reeldeal" }, { "MARINA OFFICE", "yachts" } };

        /// Called by HarborShed: the shed's front door becomes a business door.
        static void HarborShedDoor(Rect foot, bool north, string name)
        {
            if (name == null) return;
            // The shed's main side faces south (toward the boats) unless it's on the north side.
            var door = north ? new Vector3(foot.center.x, 0, foot.yMax) : new Vector3(foot.center.x, 0, foot.yMin);
            float face = north ? 180 : 0;
            ShedDoors[name] = (door, face);
            if (ShedBiz.TryGetValue(name, out var id))
            {
                var s = Site(id);
                if (s != null) { s.Door = door; s.Face = face; s.Stand = door + Quaternion.Euler(0, face, 0) * new Vector3(0, 0, -1.4f); }
            }
        }

        static void RunThrough(IEnumerator e) { while (e.MoveNext()) if (e.Current is IEnumerator inner) RunThrough(inner); }

        /// A yacht from the Harbor's boat maker, scaled up: kind 0 sails, 1 motor yacht, 2 center
        /// console, 3 runabout. Bow toward +z, waterline at y = 0.
        public static GameObject YachtModel(Transform parent, int kind, float len, string hull, int seed, float scale)
        {
            // The same boats you can walk on (TownShipBoats.cs), without the rooms. A model on a desk keeps the shape and shrinks.
            float full = scale >= 0.9f ? len * scale : len, b = BoatBeam(kind, full); var go = new GameObject("Yacht"); go.transform.SetParent(parent, false);
            var v = new Vessel("model", "", Vector3.zero, 0, 1.35f); var y = new ShipYard(new ShipStop { V = v, G = go.transform }, go.transform);
            BoatShell(y, kind, full, b, hull, seed, 1, b + 0.55f, false); y.K.Build(go.transform, "Hull", true, true); y.Glass.Build(go.transform, "Glass", false, true); y.K = new Kit { Chart = true }; y.Glass = new Kit(); y.Layer = 1; RunThrough(BoatDeck(y, kind, full, b, seed, 0));
            go.transform.localScale = Vector3.one * (scale >= 0.9f ? 1 : scale);
            return go;
        }

        public static partial class Fit
        {
            /// Out of a window on the water: the harbor, boats riding at anchor, the far shore.
            static void Sea(Pen p, float len, int seed)
            {
                float x0 = -40, x1 = len + 40; const float y = -1.1f;
                Face4(p.K, Pt("#2F6F8C", 0.9f), p.P(x0, y, 0.25f), p.P(x0, y, 160), p.P(x1, y, 160), p.P(x1, y, 0.25f), Vector3.up);
                for (int i = 0; i < 9; i++) p.Box(Pt("#5E9AB4", 0.9f), x0 + (i * 37 + seed * 11) % (x1 - x0), y + 0.01f, 6 + (i * 13) % 40, 4 + i % 3 * 2, 0.005f, 0.12f);
                // The far shore: hills and a line of white town.
                for (float x = x0; x < x1; x += 14) { int i = Mathf.Abs(Mathf.RoundToInt(x) + seed); p.K.Dome(Pt(i % 2 == 0 ? "#6F8A6A" : "#7E9677", 0.1f), p.P(x, y, 150 + i % 3 * 4), 14, 7 + i % 4 * 2, 10, 3); }
                for (float x = x0; x < x1; x += 2.6f) { int i = Mathf.Abs(Mathf.RoundToInt(x * 3) + seed); p.Box(Pt(i % 3 == 0 ? "#E9E2D2" : "#F4F0E6", 0.2f), x, y + 0.8f, 142, 2.0f, 1.6f + i % 3 * 0.8f, 2); }
                // A few boats out on the water.
                float yaw = p.Turn.eulerAngles.y + 90;
                for (int i = 0; i < 4; i++)
                {
                    float bx = Mathf.Lerp(x0 + 20, x1 - 20, (i + 0.3f) / 4f) + (seed * 7 + i * 5) % 6, bz = 14 + i * 9 + (seed + i) % 5;
                    var at = p.P(bx, y, bz);
                    Boat(new Pen(p.K, at.x, at.z, yaw + (i % 2) * 180, at.y), i % 3 == 0 ? 0 : 1, 9 + i * 1.5f, HullPaint[(seed + i) % 6], seed + i);
                }
            }

            /// An iced seafood case: a white cabinet, a slanted glass front, fish laid out on ice
            /// with lemons and price flags. Front toward -z.
            static void FishCase(Pen p, float w, float h, float d, int seed)
            {
                float b = h * 0.62f;
                p.Box(White, 0, b / 2, 0, w, b, d);
                p.Box(Steel, 0, 0.06f, -d / 2 - 0.01f, w, 0.12f, 0.02f);
                p.Box(Pt("#2F6F8C", 0.5f), 0, b - 0.08f, -d / 2 - 0.012f, w, 0.06f, 0.01f);
                p.Box(Pt("#EEF4F6", 0.15f), 0, b + 0.04f, 0.02f, w - 0.06f, 0.08f, d - 0.12f);
                // Fish on the ice, in rows, nose to tail.
                string[] skin = { "#B9C4CC", "#D99A8A", "#8FA2AE", "#E8C2A8", "#C9D2D8" };
                int n = Mathf.Max(3, Mathf.RoundToInt(w / 0.26f));
                for (int i = 0; i < n; i++)
                    for (int r = 0; r < 2; r++)
                    {
                        float x = -w / 2 + 0.14f + i * (w - 0.28f) / (n - 1), z = -d * 0.18f + r * d * 0.34f;
                        var c = skin[(i + r * 2 + seed) % skin.Length];
                        var at = p.P(x, b + 0.09f, z);
                        p.K.Dome(Pt(c, 0.8f), at, 0.055f, 0.05f, 8, 2);
                        p.Box(Pt(c, 0.8f), x, b + 0.1f, z, 0.07f, 0.05f, 0.2f);
                        p.Box(Pt(c, 0.8f), x, b + 0.1f, z + 0.13f, 0.09f, 0.04f, 0.03f);
                        if ((i + r) % 3 == 0) p.K.Dome(Pt("#F2D64A", 0.4f), p.P(x + 0.07f, b + 0.08f, z - 0.06f), 0.03f, 0.03f, 6, 2);
                        if (r == 0 && i % 2 == 0) { p.Box(Steel, x, b + 0.15f, -d / 2 + 0.06f, 0.006f, 0.14f, 0.006f); p.Box(Pt("#F6F3EE", 0.2f), x + 0.03f, b + 0.21f, -d / 2 + 0.06f, 0.06f, 0.04f, 0.004f); }
                    }
                // Shrimp and oysters at the ends.
                for (int i = 0; i < 6; i++) p.K.Dome(Pt("#F08A6A", 0.6f), p.P(-w / 2 + 0.12f + (i % 3) * 0.06f, b + 0.09f, d * 0.24f + i / 3 * 0.05f), 0.025f, 0.02f, 6, 2);
                for (int i = 0; i < 6; i++) p.K.Dome(Pt("#8C8A84", 0.3f), p.P(w / 2 - 0.12f - (i % 3) * 0.07f, b + 0.09f, d * 0.24f + i / 3 * 0.06f), 0.03f, 0.015f, 7, 2);
                // The slanted glass front and the lamp over it.
                Sheet(At(p, 0, b, -d / 2 + 0.02f, 0), Pane, -w / 2, w / 2, 0, h - b, 0);
                p.Box(Pane, 0, h, 0.0f, w, 0.012f, d * 0.6f);
                p.Box(Glow("#FFF6E8"), 0, h - 0.02f, 0.08f, w - 0.1f, 0.015f, 0.04f);
            }

            /// A lobster tank: glass on a stand, blue water, a rock bed, lobsters and crabs, bubbles.
            static void LobsterTank(Pen p, float w, float h, float d, int seed)
            {
                float b = h * 0.42f;
                p.Box(Pt("#2B3034", 0.4f), 0, b / 2, 0, w, b, d);
                p.Box(Pt("#3A6E8A", 0.2f), 0, b + 0.03f, 0, w - 0.04f, 0.06f, d - 0.04f);
                for (int i = 0; i < 12; i++) p.K.Dome(Pt(i % 2 == 0 ? "#7A746A" : "#9A9284", 0.2f), p.P(-w / 2 + 0.08f + (i * 0.37f) % (w - 0.16f), b + 0.05f, -d / 2 + 0.08f + (i * 0.23f) % (d - 0.16f)), 0.05f, 0.04f, 7, 2);
                for (int i = 0; i < 5; i++)
                {
                    float x = -w / 2 + 0.18f + i * (w - 0.36f) / 4, z = (i % 2 - 0.5f) * d * 0.35f;
                    var red = Pt(i % 3 == 2 ? "#C9572E" : "#2F3E46", 0.6f);
                    p.Box(red, x, b + 0.1f, z, 0.07f, 0.05f, 0.24f);
                    foreach (int e in new[] { -1, 1 }) p.Box(red, x + e * 0.06f, b + 0.1f, z - 0.15f, 0.05f, 0.03f, 0.1f);
                }
                p.Box(Shapes.Mat(new Color(0.45f, 0.72f, 0.86f, 0.35f), 0.95f), 0, (b + h) / 2, 0, w - 0.03f, h - b - 0.06f, d - 0.03f);
                foreach (int f in new[] { -1, 1 }) Sheet(At(p, 0, 0, 0, f < 0 ? 0 : 180), Pane, -w / 2, w / 2, b, h, -d / 2 + 0.004f);
                for (int i = 0; i < 8; i++) p.Ball(Pt("#E8F4FA", 0.9f), w / 2 - 0.1f, b + 0.15f + i * (h - b - 0.25f) / 8, 0, 0.012f + (i % 3) * 0.004f, 6);
                p.Box(Pt("#2B3034", 0.4f), 0, h + 0.02f, 0, w + 0.02f, 0.04f, d + 0.02f);
            }

            /// A mounted trophy fish on a board, for a charter office wall. Back at z = 0.
            static void TrophyFish(Pen p, float w, float h, float d, int seed)
            {
                p.Box(Sf("timber", "#6E4A30"), 0, h / 2, -0.02f, w, h, 0.04f);
                var c = Pt(seed % 2 == 0 ? "#3E6A8A" : "#8FA2AE", 0.85f);
                p.Box(c, 0, h / 2, -0.08f, w * 0.7f, h * 0.36f, 0.06f);
                p.K.Dome(c, p.P(w * 0.35f, h / 2, -0.08f), h * 0.16f, 0.06f, 8, 2);
                p.Box(c, -w * 0.4f, h / 2, -0.08f, w * 0.1f, h * 0.5f, 0.03f);
                p.Box(Pt("#F2EEE2", 0.3f), 0, h * 0.12f, -0.05f, w * 0.4f, h * 0.1f, 0.01f);
            }
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The garage you dug under a home you built: the same kind as under the other homes, but where its ramp and its
    /// elevator are is up to you, and the hall is as wide as the lot. Its plan is the lot's own: x 0 down the middle, z 0 at the street.
    public partial class Basement
    {
        /// Past the numbers of the West, short of the trailers.
        public const int FirstBuilt = 1500;
        public bool Built => Id >= FirstBuilt && Id < Trailer.FirstId;
        /// The ones in your save. Asked every time the garages are planned, so a car parked there is found when the game starts.
        public static Func<List<Basement>> Yours;
        static void BuiltPlan() { if (Yours != null) All.AddRange(Yours()); }

        /// How a garage you build can be dressed: GarageStyle, its stone and its color.
        public static readonly (string name, string style, string stone, string accent)[] Looks =
        {
            ("Smooth concrete", "city", "#C4C6C8", "#23282E"), ("Brick and white", "lane", "#9A5A44", "#2E6FBF"), ("Stone and brass", "tower", "#D8CFBC", "#8A6A3C"), ("White stucco", "shore", "#F4EFE3", "#1F8FB2"),
            ("Logs and stone", "pine", "#8B867C", "#5B3C26"), ("Steel and concrete", "port", "#A6A9AB", "#C2701E"), ("Adobe", "desert", "#D9A878", "#8E4A2E"), ("Italian arch", "roma", "#E8DDC8", "#9E3B2E"),
        };

        /// Under lot n. rampX: the middle of the ramp; liftX: the house's elevator, which the one down here stands as near under as it can.
        public static Basement UnderLot(int n, string home, string name, Vector3 at, float yaw, float wide, float rampX, float liftX, int look)
        {
            var (_, style, stone, accent) = Looks[Mathf.Clamp(look, 0, Looks.Length - 1)]; float w = wide / 2 - 0.3f; const float Half = 1.85f, Wall = 2.05f, B = 20.5f, Gap = 4.6f, Most = 2.1f;
            float a = Mathf.Clamp(liftX, -w + Most, w - Most); if (Mathf.Abs(a - rampX) < Gap) { float l = rampX - Gap, r = rampX + Gap; bool lo = l >= -w + Most, hi = r <= w - Most; a = lo && (!hi || a <= rampX) ? l : r; }
            float room = Mathf.Min(3.5f, Mathf.Abs(a - rampX) - Wall - 0.3f); float l0 = Mathf.Max(-w, a - (rampX < a ? room : 3.5f)), l1 = Mathf.Min(w, a + (rampX > a ? room : 3.5f));
            int count = Mathf.FloorToInt((w * 2 - 1.2f) / 2.9f); var bays = new Bay[count]; for (int i = 0; i < count; i++) bays[i] = new Bay { At = new Vector2((count - 1) * 1.45f - i * 2.9f, 32.8f), Yaw = 0, Mine = true }; float way = a > rampX ? 1 : -1;
            return new Basement
            {
                Id = FirstBuilt + n, Homes = new[] { home }, Name = name + " garage", Origin = at, Yaw = yaw, Street = -2.4f, Style = style, Stone = stone, Accent = accent, Sign = name.ToUpperInvariant(), Plate = "PRIVATE", LiftSign = "HOME  ·  VAULT",
                Deep = 4.4f, Clear = 3.4f, Half = Half, Wall = Wall, RampX = rampX, RampA = 0.5f, RampB = B, Roof = 16.06f, Busy = 0,
                Rooms = new[] { Rect.MinMaxRect(-w, B - 0.1f, w, 35.8f) }, Cab = Rect.MinMaxRect(a - 1.6f, B - 3.2f, a + 1.6f, B), Lobby = Rect.MinMaxRect(l0, B - 0.1f, l1, B + 3.1f),
                Posts = new Rect[0], Bays = bays, Arrows = new[] { (rampX, 25.6f, Vector2.up), (rampX + way * 5.5f, 27.4f, Vector2.right * way) },
            }.Ready();
        }
    }

    public partial class Town
    {
        /// The ramp, hall and driveway of a garage you built, all under one group that can be taken away again.
        public Transform BuiltGarage(Basement b, Transform parent) { var g = new GameObject(b.Name + " built").transform; g.SetParent(parent, false); g.SetPositionAndRotation(Vector3.zero, Quaternion.identity); BuildBasement(b, g); Driveway(b, g); return g; }

        /// The lot's own grass, left open over the ramp. The town's lawn has a hole where the lot is.
        public Transform LotLawn(Rect area, Transform parent)
        {
            var g = new GameObject("Lot lawn").transform; g.SetParent(parent, false); g.SetPositionAndRotation(Vector3.zero, Quaternion.identity); Look.Ground(g, area, -0.012f, Look.Lawn(0.35f), "Town lawn"); return g;
        }

        /// The ramp for the wheel: a cut in the grass with its walls, going down to a lit garage door.
        public static GameObject RampModel(Transform on)
        {
            var g = new GameObject("Ramp"); g.transform.SetParent(on, false); g.transform.localRotation = Quaternion.Euler(0, 180, 0); var k = new Kit { Chart = true }; var wall = Surf.Get(GarageStyle.All["city"].Wall, "#C4C6C8"); Material grass = Shapes.Mat(Shapes.Hex("#6FA356"), 0.1f), road = Shapes.Mat(Shapes.Hex("#4A4E54"), 0.2f), dark = Shapes.Mat(Shapes.Hex("#1B2026"), 0.4f), line = Shapes.Glow(Shapes.Hex("#FFD166")), glow = Shapes.Glow(Shapes.Hex("#FFF1CF"));
            foreach (int s in new[] { -1, 1 }) { k.Box(grass, V(s * 2.5f, 1.3f, 0), V(1.6f, 0.2f, 6)); k.Box(wall, V(s * 1.6f, 0.75f, 0), V(0.25f, 1.6f, 6)); }
            k.Box(grass, V(0, 1.3f, 2.6f), V(3.2f, 0.2f, 0.9f)); k.Box(wall, V(0, 1.15f, 2.1f), V(3.2f, 0.45f, 0.25f)); k.Box(dark, V(0, 0.45f, 2.4f), V(2.95f, 1.1f, 0.1f)); k.Box(glow, V(0, 0.86f, 2.0f), V(2.2f, 0.08f, 0.08f));
            for (int i = 0; i < 10; i++) { float y = 1.26f - i * 0.135f, z = -2.75f + i * 0.5f; k.Box(road, V(0, y, z), V(2.95f, 0.14f, 0.52f)); if (i % 2 == 0) k.Box(line, V(0, y + 0.075f, z), V(0.12f, 0.02f, 0.4f)); }
            k.Build(g.transform, "Ramp", false, true); return g;
        }

        /// A bit of the wall along the ramp, for the wheel: its stone, its cap, the painted band and a light.
        public static GameObject GarageSample(Transform on, int i)
        {
            var (_, style, hex, tint) = Basement.Looks[i]; var st = GarageStyle.All[style]; var g = new GameObject("Garage look"); g.transform.SetParent(on, false); var k = new Kit { Chart = true }; var stone = Surf.Get(st.Wall, hex); var trim = Surf.Get(st.Trim, st.TrimHex); var inside = Surf.Get(st.Inside, st.InsideHex); var accent = Shapes.Mat(Shapes.Hex(tint), 0.45f); var metal = Shapes.Mat(Shapes.Hex(st.Metal), 0.85f); var glow = Shapes.Glow(Shapes.Hex(st.Glow)); var floor = Surf.Get(st.Lobby, st.LobbyHex);
            k.Box(floor, V(0, 0.05f, 0), V(3.2f, 0.1f, 2.4f)); k.Box(stone, V(-1.5f, 1.15f, 0), V(0.3f, 2.1f, 2.4f)); k.Box(trim, V(-1.5f, 2.26f, 0), V(0.44f, 0.14f, 2.5f)); k.Box(inside, V(0.15f, 1.15f, 1.05f), V(3.0f, 2.1f, 0.3f)); k.Box(accent, V(0.15f, 1.15f, 0.89f), V(3.0f, 0.5f, 0.03f)); k.Box(metal, V(0.15f, 1.43f, 0.88f), V(3.0f, 0.06f, 0.04f)); k.Box(glow, V(0.15f, 2.0f, 0.86f), V(2.2f, 0.1f, 0.06f)); k.Box(trim, V(0.15f, 2.26f, 1.05f), V(3.0f, 0.14f, 0.44f));
            k.Build(g.transform, "Sample", false, true); return g;
        }
    }
}

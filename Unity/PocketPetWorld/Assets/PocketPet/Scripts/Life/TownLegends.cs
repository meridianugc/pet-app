using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Legends: a glass showroom for real legends of every kind, on the open land beside Redline
    /// Dragway. Pinecrest Pass runs past the front; six aisles, one per category, four cars each
    /// on lit turntables under a neon sign. The cars themselves come and go with you (LifeLegends).
    public partial class Town
    {
        public static readonly Rect LegendsArea = Rect.MinMaxRect(-226, 406, -160, 494);
        public static readonly Rect LegendsHall = Rect.MinMaxRect(-224, 438, -166, 486);
        public static readonly Vector3 LegendsExit = new Vector3(-181, 0, 421);      // where test drives start and bought cars wait
        public const float LegendsExitYaw = 180, LegendsDoorX = -195, LegendsTop = 6.6f;
        public static readonly Vector3 LegendsDesk = new Vector3(-195, 0, 445.4f);

        public static readonly (string name, string hex, int first)[] LegendAisles =
        {
            ("JDM", "#FF3B4E", 17), ("TUNER", "#B45CFF", 21), ("MUSCLE", "#FF9A2E", 25), ("AMERICAN", "#3FA9FF", 29), ("EURO", "#46E39A", 33), ("EXOTIC", "#FFD23E", 37),
        };

        /// Where display car i stands (0 to 23: aisle by aisle, front to back), nose toward the doors.
        public static Vector3 LegendSpot(int i) => new Vector3(LegendsDoorX + (i / 4 - 2.5f) * 9.2f, 0.05f, 450.4f + (i % 4) * 9.4f);

        public Transform LegendsRoot, LegendsRoof;
        public readonly List<Light> LegendsLights = new List<Light>();

        void LegendsRoads()
        {
            Roads.Add(new Road { Name = "Legends Way", Horizontal = false, At = LegendsDoorX, From = 400, To = 416, Width = 9 });
        }

        void Legends()
        {
            LegendsRoot = new GameObject("Legends").transform;
            LegendsRoot.SetParent(root, false);
            LegendsRoof = new GameObject("Legends roof").transform;
            LegendsRoof.SetParent(LegendsRoot, false);
            var holder = LegendsRoot;
            var floor = Shapes.Mat(Shapes.Hex("#24262C"), 0.72f);
            var tile = Shapes.Mat(Shapes.Hex("#2C2F36"), 0.76f);
            var white = Shapes.Mat(Shapes.Hex("#F1F1EE"), 0.4f);
            var black = Shapes.Mat(Shapes.Hex("#101217"), 0.6f);
            var steel = Shapes.Mat(Shapes.Hex("#8E96A3"), 0.8f);
            var gold = Shapes.Mat(Shapes.Hex("#D6A435"), 0.85f);
            var wood = Look.Wood("#6B4A2E", 1);
            var lamp = Shapes.Glow(Shapes.Hex("#FFF8EA"));
            var plate = Shapes.Mat(Shapes.Hex("#3A3E47"), 0.95f);
            var template = Resources.Load<Material>("PocketPet/Water");
            var glass = template != null ? new Material(template) : new Material(Shapes.Mat(new Color(0.7f, 0.85f, 0.95f), 0.95f));
            Shapes.SetColor(glass, new Color(0.62f, 0.78f, 0.88f, 0.2f));
            if (glass.HasProperty("_Smoothness")) glass.SetFloat("_Smoothness", 0.97f);
            var H = LegendsHall; float top = LegendsTop, dx = LegendsDoorX;
            var k = new Kit();
            void Flush(string name, bool shadows = true, Transform to = null) { k.Build(to != null ? to : holder, name, shadows); }

            Map.Add((LegendsArea, Shapes.Hex("#8FA67C"), 1));
            Map.Add((H, MapBlock, 3));
            Pins.Add((new Vector2(dx, 452), Shapes.Hex("#D6A435"), "Legends"));

            // ----- Outside: the lot, bays each side of the drive, planters and flags.
            var lot = Rect.MinMaxRect(-222, 411, -168, 433);
            Look.Ground(holder, lot, 0.02f, Look.Asphalt(), "Legends lot");
            Parking.Add(Rect.MinMaxRect(LegendsArea.xMin, 404, LegendsArea.xMax, 437));
            Map.Add((lot, MapLot, 2));
            Look.Ground(holder, Rect.MinMaxRect(H.xMin, 433, H.xMax, 438), 0.03f, Look.Concrete(0.3f), "Legends walk");
            for (int s = -1; s <= 1; s += 2) for (int i = 0; i <= 6; i++) k.Box(white, V(dx + s * (7 + i * 3.1f), 0.03f, 429.2f), V(0.12f, 0.01f, 6.4f), 0, 0.5f);
            for (int s = -1; s <= 1; s += 2)
            {
                k.Block(black, V(dx + s * 5.6f, 0, 435.6f), V(1.4f, 0.55f, 1.4f), 0, 0.5f);
                Solids.Add(new Rect(dx + s * 5.6f - 0.7f, 434.9f, 1.4f, 1.4f));
                Shapes.Ball(holder, V(dx + s * 5.6f, 1.05f, 435.6f), 1.25f, Shapes.Mat(Shapes.Hex("#3E7A45"), 0.1f), "Legends topiary");
            }
            Flush("Legends lot paint");

            // ----- The hall: dark polished floor, white walls, a wall of glass across the front.
            k.Ground(floor, H, 0.035f, 0.25f);
            for (int a = 0; a < 7; a++)
            {
                float x = dx + (a - 3) * 9.2f;
                k.Ground(tile, Rect.MinMaxRect(Mathf.Max(H.xMin + 0.3f, x - 1.3f), H.yMin + 0.3f, Mathf.Min(H.xMax - 0.3f, x + 1.3f), H.yMax - 0.3f), 0.04f, 0.25f);
            }
            Flush("Legends floor", false);
            k.Block(white, V(H.center.x, 0, H.yMax - 0.15f), V(H.width, top, 0.3f), 0, 0.5f);
            foreach (float x in new[] { H.xMin + 0.15f, H.xMax - 0.15f }) k.Block(white, V(x, 0, H.center.y), V(0.3f, top, H.height), 0, 0.5f);
            k.Block(black, V(H.center.x, 0, H.yMax - 0.34f), V(H.width - 0.6f, 0.5f, 0.1f), 0, 0.5f);
            // Front frame: posts, a sill and a header, open in the middle.
            const float Door = 3.6f;
            for (float x = H.xMin + 0.15f; x < H.xMax; x += (H.width - 0.3f) / 14f)
                if (Mathf.Abs(x - dx) > Door - 0.2f) k.Block(black, V(x, 0, H.yMin + 0.12f), V(0.16f, top, 0.24f), 0, 0.5f);
            foreach (int s in new[] { -1, 1 })
            {
                k.Block(gold, V(dx + s * Door, 0, H.yMin + 0.12f), V(0.3f, 4.3f, 0.34f), 0, 0.5f);
                float edge = s < 0 ? H.xMin : H.xMax, w = Mathf.Abs(edge - (dx + s * Door)), mid = (edge + dx + s * Door) / 2;
                k.Block(black, V(mid, 0, H.yMin + 0.12f), V(w, 0.22f, 0.22f), 0, 0.5f);
                var pane = Shapes.Box(holder, V(mid, top / 2, H.yMin + 0.12f), V(w, top - 0.2f, 0.04f), glass, "Legends window");
                pane.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                Solids.Add(Rect.MinMaxRect(Mathf.Min(edge, dx + s * Door), H.yMin - 0.1f, Mathf.Max(edge, dx + s * Door), H.yMin + 0.35f));
            }
            k.Box(gold, V(dx, 4.4f, H.yMin + 0.12f), V(Door * 2 + 0.3f, 0.3f, 0.4f), 0, 0.5f, true, true);
            Solids.Add(Rect.MinMaxRect(H.xMin, H.yMax - 0.4f, H.xMax, H.yMax + 0.1f));
            Solids.Add(Rect.MinMaxRect(H.xMin - 0.1f, H.yMin, H.xMin + 0.4f, H.yMax));
            Solids.Add(Rect.MinMaxRect(H.xMax - 0.4f, H.yMin, H.xMax + 0.1f, H.yMax));
            Flush("Legends walls");

            // ----- Facade: a black band with the name in gold light, readable from the road.
            k.Box(black, V(H.center.x, top + 0.75f, H.yMin - 0.1f), V(H.width + 1.2f, 1.7f, 1.0f), 0, 0.5f, true, true);
            k.Box(Shapes.Glow(Shapes.Hex("#FFD27A")), V(H.center.x, top - 0.13f, H.yMin - 0.45f), V(H.width + 1.2f, 0.07f, 0.08f), 0, 0.5f, true, true);
            Flush("Legends facade");
            Letters(holder, V(dx, top + 0.78f, H.yMin - 0.63f), 180, "LEGENDS", 1.55f, "#FFC94A", 16);
            Letters(holder, V(-213, top + 0.78f, H.yMin - 0.63f), 180, "JDM  ·  TUNER  ·  MUSCLE", 0.62f, "#F2F2F2", 14);
            Letters(holder, V(-177, top + 0.78f, H.yMin - 0.63f), 180, "AMERICAN  ·  EURO  ·  EXOTIC", 0.62f, "#F2F2F2", 14);

            // ----- Roof and light rails. It gets out of the way when the camera looks down from above.
            k.Box(black, V(H.center.x, top + 0.15f, H.center.y), V(H.width, 0.3f, H.height), 0, 0.5f, true, true);
            for (int a = 0; a < 6; a++)
            {
                float x = dx + (a - 2.5f) * 9.2f;
                foreach (int s in new[] { -1, 1 }) k.Box(lamp, V(x + s * 1.5f, top - 0.05f, H.center.y + 1), V(0.16f, 0.06f, H.height - 8), 0, 0.5f, true, true);
                for (int r = 0; r < 4; r++)
                {
                    var p = LegendSpot(a * 4 + r);
                    // A lit ring over every car.
                    for (int i = 0; i < 20; i++) { float g = i * Mathf.PI / 10; k.Box(lamp, new Vector3(p.x + Mathf.Cos(g) * 2.5f, top - 0.32f, p.z + Mathf.Sin(g) * 2.5f), new Vector3(0.84f, 0.06f, 0.09f), Quaternion.Euler(0, -g * Mathf.Rad2Deg + 90, 0), Vector2.one * 0.5f, true, true); }
                }
            }
            Flush("Legends ceiling", false, LegendsRoof);

            // ----- Aisles: turntables edged in the aisle's color, and its neon name hanging at the front and on the back wall.
            for (int a = 0; a < 6; a++)
            {
                var (name, hex, _) = LegendAisles[a];
                var neon = Shapes.Glow(Shapes.Hex(hex));
                float x = dx + (a - 2.5f) * 9.2f;
                for (int r = 0; r < 4; r++)
                {
                    var p = LegendSpot(a * 4 + r); p.y = 0;
                    k.Cyl(neon, p, 2.98f, 0.045f, 44, true, 0.5f);
                    k.Cyl(plate, p, 2.9f, 0.05f, 44, true, 0.5f);
                }
                k.Box(neon, V(x, 5.72f, H.yMax - 0.32f), V(6.6f, 0.06f, 0.05f), 0, 0.5f, true, true);
                k.Box(neon, V(x, 4.36f, H.yMax - 0.32f), V(6.6f, 0.06f, 0.05f), 0, 0.5f, true, true);
                Flush("Legends aisle " + name, false);
                Letters(holder, V(x, 5.04f, H.yMax - 0.34f), 180, name, 1.15f, hex, 8);
                Letters(LegendsRoof, V(x, 5.3f, H.yMin + 3.17f), 180, name, 0.85f, hex, 7);
                Letters(LegendsRoof, V(x, 5.3f, H.yMin + 3.27f), 0, name, 0.85f, hex, 7);
                // The board between the two faces, hung on rods.
                k.Box(black, V(x, 5.3f, H.yMin + 3.22f), V(5.4f, 1.0f, 0.07f), 0, 0.5f, true, true);
                foreach (int s in new[] { -1, 1 }) k.Box(steel, V(x + s * 2.4f, 6.15f, H.yMin + 3.22f), V(0.04f, 0.8f, 0.04f), 0, 0.5f, true, true);
                Flush("Legends sign " + name, false, LegendsRoof);
            }
            for (int i = 0; i < 6; i++)
            {
                var l = new GameObject("Legends light").AddComponent<Light>();
                l.transform.SetParent(holder, false);
                l.transform.position = V(dx + (i % 3 - 1) * 18.4f, 5.6f, i < 3 ? 453 : 473);
                l.type = LightType.Point; l.range = 21; l.intensity = 6.5f; l.color = Shapes.Hex("#FFF6E6"); l.shadows = LightShadows.None; l.enabled = false;
                LegendsLights.Add(l);
            }

            // ----- The desk, just inside the doors.
            var d = LegendsDesk;
            k.Block(wood, d, V(3.4f, 1.0f, 0.8f), 0, 0.5f);
            k.Box(black, d + V(0, 1.03f, 0), V(3.6f, 0.07f, 0.95f), 0, 0.5f, true, true);
            k.Box(gold, d + V(0, 0.16f, -0.42f), V(3.4f, 0.08f, 0.03f), 0, 0.5f, true, true);
            k.Box(black, d + V(0.9f, 1.32f, 0.05f), new Vector3(0.62f, 0.4f, 0.03f), Quaternion.Euler(-8, 180, 0), Vector2.one * 0.5f, true, true);
            Letters(holder, d + V(0, 0.58f, -0.42f), 180, "LEGENDS", 0.34f, "#FFC94A", 3);
            Solids.Add(new Rect(d.x - 1.8f, d.z - 0.5f, 3.6f, 1.0f));
            // Two lounge corners by the glass.
            foreach (int s in new[] { -1, 1 })
            {
                var c = V(dx + s * 25.6f, 0, H.yMin + 2.2f);
                k.Block(black, c + V(0, 0.12f, 0.5f), V(2.6f, 0.34f, 0.9f), 0, 0.5f); k.Block(black, c + V(0, 0.4f, 0.98f), V(2.6f, 0.5f, 0.2f), 0, 0.5f);
                Solids.Add(new Rect(c.x - 1.3f, c.z, 2.6f, 1.2f));
            }
            Flush("Legends furniture");
        }

        /// Loose glowing letters with no board behind them.
        static void Letters(Transform parent, Vector3 at, float yaw, string text, float size, string hex, float width)
        {
            var go = new GameObject("Letters " + text, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw + 180, 0));
            go.AddComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = new Vector2(width * 100, size * 135); rt.localScale = Vector3.one * 0.01f;
            var l = Ui.Label("Text", rt, text, Mathf.RoundToInt(size * 100), Shapes.Hex(hex), true);
            Ui.Stretch(l.rectTransform);
            l.horizontalOverflow = HorizontalWrapMode.Overflow; l.verticalOverflow = VerticalWrapMode.Overflow;
        }
    }
}

using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// The fast train abroad, inside and out: five cars you can walk through from end to end, seats at tables by the
    /// window, a bar in the middle and a driver's cab at both ends. A car's own space: z along the train, y from the
    /// rails' bed, x across it.
    public partial class Town
    {
        /// Japan's: white with a blue line, and a nose like a duck's bill. Read while the cars are made.
        public static bool Bullet { get => bulletLand && !Heron; set => bulletLand = value; } static bool bulletLand, panoLand;
        /// Switzerland's: red with a white band, and glass from your elbow right over your head.
        public static bool Panorama { get => panoLand && !Heron; set => panoLand = value; }

        /// Somewhere to sit: where the cushion's middle is, and which way you face.
        public struct TrainSeat { public Vector3 At; public float Yaw; public bool Bar, Bed; }

        public class TrainCarPlan
        {
            public readonly List<Rect> In = new List<Rect>();       // what's in your way: x and z
            public readonly List<TrainSeat> Seats = new List<TrainSeat>();
        }

        /// 0 a cab at its front end, 1 seats, 2 the bar.
        static readonly int[] TrainKinds = { 0, 1, 2, 1, 0 };
        public static readonly TrainCarPlan[] TrainPlans = { SeatPlan(), SeatPlan(), BarPlan(), LoungePlan(), SleeperPlan(), BarPlan(), OwnPlan() };
        public static int TrainKind(int car) => TrainKinds[car];
        /// The last car is the first one, turned round.
        public static bool TrainTurned(int car) => car == 0;
        public const float TrainDoorZ = 11.4f, TrainDoorHalf = 0.65f, TrainInner = 1.38f, TrainHalf = EuroRail.CarLength / 2, TrainAisle = 0.29f;
        const float TrainF = EuroRail.FloorY, SeatHigh = 0.45f, BayDeep = 2.2f, TrainSaloon = 10.15f; public const float TrainSaloonEnd = TrainSaloon;

        static void Ends(TrainCarPlan p) { foreach (int e in new[] { -1, 1 }) { p.In.Add(new Rect(-1.4f, e * TrainSaloon - 0.05f, 1.24f, 0.1f)); p.In.Add(new Rect(0.76f, e * TrainSaloon - 0.05f, 0.64f, 0.1f)); } }
        static void Bay(TrainCarPlan p, float z) { foreach (int e in new[] { -1, 1 }) foreach (float x in new[] { -1.08f, -0.48f, 1.07f }) p.Seats.Add(new TrainSeat { At = new Vector3(x, TrainF + SeatHigh, z + e * 0.74f), Yaw = e < 0 ? 0 : 180 }); }
        static TrainCarPlan SeatPlan()
        {
            var p = new TrainCarPlan(); Ends(p); for (int i = 0; i < 9; i++) Bay(p, (i - 4) * BayDeep);
            p.In.Add(new Rect(-1.4f, -9.95f, 1.22f, 19.9f)); p.In.Add(new Rect(0.77f, -9.95f, 0.63f, 19.9f)); return p;
        }
        static TrainCarPlan BarPlan()
        {
            var p = new TrainCarPlan(); Ends(p);
            foreach (int e in new[] { -1, 1 }) { Bay(p, e * 5.4f); Bay(p, e * 7.6f); float a = e < 0 ? -9.9f : 4.25f; p.In.Add(new Rect(-1.4f, a, 1.22f, 5.65f)); p.In.Add(new Rect(0.77f, a, 0.63f, 5.65f)); }
            p.In.Add(new Rect(-1.4f, -3.5f, 1.2f, 7)); p.In.Add(new Rect(1.04f, -3.3f, 0.36f, 6.6f)); return p;
        }

        /// The boards over the doors at both ends of the car, filled in by Life.
        public static IEnumerator EuroTrainCar(Transform on, int kind, List<Text> boards)
        {
            var k = new Kit { Chart = true };
            var red = Pt(Bullet ? "#F4F6F8" : Panorama ? "#C4161F" : "#A8142B", 0.75f); var pearl = Pt(Bullet ? "#1D4FA6" : Panorama ? "#F7F6F2" : "#E6E7E8", 0.6f); var black = Pt("#17191D", 0.8f); var roofM = Pt(Bullet ? "#E9ECEF" : "#B4BAC0", 0.45f); var dark = Pt("#24272B", 0.3f); var steel = Pt("#C4C9CD", 0.8f);
            var liner = Pt("#EFEBE3", 0.35f); var wood = Look.Wood("#8A5A38", 1); var carpet = Surf.Get("carpet", "#4A3438") ?? Pt("#4A3438", 0.05f); var rubber = Pt("#3A3D42", 0.2f); var leather = Pt("#33373F", 0.35f); var cream = Pt("#E9DFCD", 0.2f); var glow = Shapes.Glow(Shapes.Hex("#FFF1D6")); var glass = Fit.HouseGlass; var brass = Pt("#C49A4A", 0.85f);
            const float H = TrainHalf, F = TrainF, Z = 13.06f, D0 = TrainDoorZ - TrainDoorHalf, D1 = TrainDoorZ + TrainDoorHalf, Sill = F + 0.68f, Head = F + 1.72f, Top = 3.02f, DoorTop = F + 2.12f; var one = Vector2.one * 0.5f; bool cab = TrainCab(kind), seats = kind < 3 || kind == 5; var ceiling = liner;
            if (Heron) { int h = HeronStyle; bool worn = h == 0; red = Pt(worn ? "#3A404A" : "#14203C", worn ? 0.15f : 0.9f); pearl = worn ? Pt("#7E7868", 0.2f) : Pt("#D2A24C", 0.9f); roofM = Pt(worn ? "#7C7A74" : "#D9D2C0", 0.35f); liner = Look.Wood(worn ? "#857C6C" : "#7A4024", 1); ceiling = Pt(worn ? "#9C968A" : "#F3EBDA", 0.25f); wood = Look.Wood(worn ? "#6E6558" : "#5A2C18", 1); carpet = Surf.Get("carpet", HeronRug[h]) ?? Pt(HeronRug[h], 0.05f); leather = Pt(HeronCloth[h], 0.3f); brass = worn ? pearl : Pt("#D2A24C", 0.9f); if (worn) glow = Pt("#9A9484", 0.1f); }
            void B(Material m, float x0, float x1, float y0, float y1, float z0, float z1, bool under = true) => k.Box(m, V((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), V(x1 - x0, y1 - y0, z1 - z0), Quaternion.identity, one, true, under);
            void Side(int e, Material outer, Material inner, float y0, float y1, float z0, float z1) { B(outer, e < 0 ? -1.47f : 1.43f, e < 0 ? -1.43f : 1.47f, y0, y1, z0, z1); if (inner != null) B(inner, e < 0 ? -1.43f : TrainInner, e < 0 ? -TrainInner : 1.43f, y0, y1, z0, z1); }

            // ---------- The shell ----------
            B(dark, -1.36f, 1.36f, 0.36f, F - 0.06f, -Z, Z); B(rubber, -1.42f, 1.42f, F - 0.06f, F, -H, H); B(carpet, -1.36f, 1.36f, F, F + 0.012f, -10.1f, 10.1f);
            foreach (int e in new[] { -1, 1 })
            {
                foreach (var (a, b) in new[] { (-Z, -D1), (-D0, D0), (D1, Z) })
                {
                    Side(e, red, null, 0.42f, F, a, b); Side(e, red, liner, F, F + 0.4f, a, b); Side(e, pearl, liner, F + 0.4f, F + 0.5f, a, b); Side(e, red, liner, F + 0.5f, Sill, a, b); if (!Panorama || b - a < 2) Side(e, red, liner, Head, Top, a, b);
                    if (b - a < 2) Side(e, black, liner, Sill, Head, a, b);
                }
                foreach (float z in new[] { -TrainDoorZ, TrainDoorZ }) { Side(e, red, liner, DoorTop, Top, z - TrainDoorHalf, z + TrainDoorHalf); B(steel, e < 0 ? -1.5f : 1.36f, e < 0 ? -1.36f : 1.5f, F - 0.05f, F + 0.015f, z - TrainDoorHalf, z + TrainDoorHalf); B(steel, e < 0 ? -1.72f : 1.46f, e < 0 ? -1.46f : 1.72f, F - 0.24f, F - 0.17f, z - 0.6f, z + 0.6f); }
                // One long dark band of glass with a post between every two tables.
                B(glass, e * 1.44f - 0.006f, e * 1.44f + 0.006f, Sill, Head, -D0, D0);
                for (int i = 0; i <= 9; i++) { float z = (i - 4.5f) * BayDeep; Side(e, black, liner, Sill, Head, z - 0.09f, z + 0.09f); } Side(e, black, liner, Sill, Head, -D0, -10); Side(e, black, liner, Sill, Head, 10, D0);
                if (Panorama)
                {
                    // The pane goes on up to the roof, bends, and meets a narrow strip along the middle.
                    B(glass, e * 1.44f - 0.006f, e * 1.44f + 0.006f, Head, Top, -10, 10); foreach (int s in new[] { -1, 1 }) Side(e, red, liner, Head, Top, s < 0 ? -D0 : 10, s < 0 ? -10 : D0); for (int i = 0; i <= 9; i++) { float z = (i - 4.5f) * BayDeep; Side(e, black, liner, Head, Top, z - 0.05f, z + 0.05f); k.Tube(liner, V(e * 1.43f, Top - 0.02f, z), V(e * 1.29f, 3.46f, z), 0.045f, 6); k.Tube(liner, V(e * 1.29f, 3.46f, z), V(e * 0.8f, 3.76f, z), 0.045f, 6); }
                }
                else B(pearl, e * 1.475f - 0.006f, e * 1.475f + 0.006f, Head + 0.12f, Head + 0.18f, -D0, D0); B(wood, e < 0 ? -1.4f : 1.3f, e < 0 ? -1.3f : 1.4f, Sill - 0.03f, Sill + 0.01f, -10, 10);
                // The roof: three slopes a side.
                var pr = new[] { (1.47f, Top), (1.32f, 3.48f), (0.82f, 3.8f), (0f, 3.9f) };
                for (int i = 0; i + 1 < pr.Length; i++) { var (w0, y0) = pr[i]; var (w1, y1) = pr[i + 1]; Vector3 a = V(e * w0, y0, -Z), b = V(e * w1, y1, -Z), c = V(e * w1, y1, Z), d = V(e * w0, y0, Z); var m = i == 0 ? red : roofM; void Slope(Material mm, float z0, float z1, bool both) { a.z = b.z = z0; c.z = d.z = z1; if (e > 0 || both) k.Face(mm, a, b, c, d, one); if (e < 0 || both) k.Face(mm, d, c, b, a, one); } if (Panorama && i < 2) { Slope(m, -Z, -10, true); Slope(glass, -10, 10, true); Slope(m, 10, Z, true); } else Slope(m, -Z, Z, Panorama); }
                // Wheels.
                foreach (float z in new[] { -10.6f, -7.9f, 7.9f, 10.6f }) k.Tube(steel, V(e * 0.68f, 0.35f, z), V(e * 0.82f, 0.35f, z), 0.32f, 14);
            }
            foreach (float z in new[] { -9.25f, 9.25f }) B(dark, -1.0f, 1.0f, 0.36f, 0.68f, z - 1.9f, z + 1.9f); for (int i = 0; i < 4; i++) k.Block(roofM, V(0, 3.82f, -8 + i * 5.3f), V(1.3f, 0.24f, 2.6f), 0, 0.5f);
            if (Panorama) { foreach (int s in new[] { -1, 1 }) { B(liner, -TrainInner, TrainInner, 2.98f, 3.02f, s < 0 ? -Z : 10.1f, s < 0 ? -10.1f : Z); B(liner, -1.36f, 1.36f, 2.98f, 3.34f, s * 10.1f - 0.04f, s * 10.1f + 0.04f); B(liner, -0.96f, 0.96f, 3.34f, 3.68f, s * 10.1f - 0.04f, s * 10.1f + 0.04f); } B(liner, -0.82f, 0.82f, 3.7f, 3.74f, -10.1f, 10.1f); foreach (float x in new[] { -0.7f, 0.7f }) B(glow, x - 0.04f, x + 0.04f, 3.675f, 3.7f, -9.9f, 9.9f); }
            else B(ceiling, -TrainInner, TrainInner, 2.98f, 3.02f, -Z, Z); if (!Panorama && !Heron) foreach (float x in new[] { -0.62f, 0.86f }) B(glow, x - 0.05f, x + 0.05f, 2.955f, 2.98f, -9.9f, 9.9f); foreach (float z in new[] { -11.6f, 11.6f }) B(glow, -0.3f, 0.3f, 2.955f, 2.98f, z - 0.3f, z + 0.3f);
            yield return null;
            foreach (int e in new[] { -1, 1 })
            {
                bool shut = cab && e > 0; float z0 = e < 0 ? -Z : Z - 0.08f, z1 = z0 + 0.08f;
                foreach (int s in new[] { -1, 1 }) { B(liner, s < 0 ? -1.43f : 0.5f, s < 0 ? -0.5f : 1.43f, F, Top, z0, z1); if (!shut) B(rubber, s < 0 ? -0.66f : 0.5f, s < 0 ? -0.5f : 0.66f, F, 2.9f, e < 0 ? -H - 0.02f : Z, e < 0 ? -Z : H + 0.02f); }
                // Dark from outside, where the cars meet.
                float o0 = e < 0 ? -Z - 0.015f : Z, o1 = o0 + 0.015f; foreach (int s in new[] { -1, 1 }) B(dark, s < 0 ? -1.47f : 0.5f, s < 0 ? -0.5f : 1.47f, 0.42f, Top, o0, o1); B(dark, -0.5f, 0.5f, 2.8f, Top, o0, o1); B(dark, -0.5f, 0.5f, 0.42f, F, o0, o1);
                B(liner, -0.5f, 0.5f, 2.8f, Top, z0, z1); k.Tri(dark, V(e * -1.47f, Top, e * Z), V(0, 3.9f, e * Z), V(e * 1.47f, Top, e * Z), Vector2.zero, Vector2.up, Vector2.right);
                if (shut) { B(steel, -0.5f, 0.5f, F, 2.8f, z0 + 0.02f, z1); B(black, -0.24f, 0.24f, F + 1.1f, F + 1.8f, z0, z0 + 0.03f); B(brass, 0.32f, 0.36f, F + 0.95f, F + 1.15f, z0 - 0.04f, z0 + 0.02f); } else B(rubber, -0.66f, 0.66f, 2.8f, 2.92f, e < 0 ? -H - 0.02f : Z, e < 0 ? -Z : H + 0.02f);
                // The glass screen between the doors and the seats, with the sign over it.
                float w = e * TrainSaloon; foreach (var (a, b) in new[] { (-TrainInner, -0.16f), (0.76f, TrainInner) }) { B(wood, a, b, F, F + 0.95f, w - 0.04f, w + 0.04f); B(glass, a, b, F + 0.95f, 2.6f, w - 0.006f, w + 0.006f); } foreach (float x in new[] { -0.18f, 0.76f }) B(steel, x - 0.03f + (x < 0 ? 0 : 0.03f), x + 0.03f, F, 2.62f, w - 0.045f, w + 0.045f); B(liner, -TrainInner, TrainInner, 2.6f, 2.98f, w - 0.045f, w + 0.045f); B(black, -0.42f, 1.0f, 2.66f, 2.92f, w - 0.07f, w + 0.07f);
                // A pole to hold on to, and a rack with cases by the doors.
                k.Cyl(brass, V(-0.75f, F, e * 12.55f), 0.022f, 2.2f, 8, false);
            }
            var plan = TrainPlans[kind];
            void Seat(TrainSeat s)
            {
                float f = s.Yaw < 90 ? 1 : -1; float x = s.At.x, z = s.At.z; k.Box(leather, V(x, F + SeatHigh - 0.07f, z), V(0.52f, 0.14f, 0.5f), Quaternion.identity, one, true, true); k.Box(dark, V(x, F + 0.19f, z - f * 0.05f), V(0.36f, 0.38f, 0.1f), Quaternion.identity, one);
                var lean = Quaternion.Euler(-9 * f, 0, 0); k.Box(leather, V(x, F + 0.82f, z - f * 0.29f), V(0.5f, 0.78f, 0.12f), lean, one, true, true); k.Box(red, V(x, F + 1.13f, z - f * 0.265f), V(0.36f, 0.2f, 0.12f), lean, one, true, true);
            }
            if (seats) foreach (var s in plan.Seats) Seat(s);
            if (seats) foreach (int e in new[] { -1, 1 }) foreach (var (x, inner) in new[] { (-0.2f, 0f), (0.79f, 0f) }) foreach (var s in plan.Seats) if (Mathf.Abs(s.At.x - (x < 0 ? -0.48f : 1.07f)) < 0.01f && (s.Yaw < 90) == (e < 0)) B(dark, x - 0.02f, x + 0.03f, F + 0.6f, F + 0.66f, s.At.z - 0.24f, s.At.z + 0.2f);
            yield return null;
            // Tables, with what people leave on them.
            int n = 0; if (seats) foreach (var s in plan.Seats)
            {
                if (s.Yaw > 90 || Mathf.Abs(s.At.x + 0.48f) > 0.01f) continue; float z = s.At.z + 0.74f; n++; var top = TrainBar(kind) ? Pt("#F4F1EA", 0.15f) : wood;
                B(top, -1.36f, -0.24f, F + 0.7f, F + 0.735f, z - 0.3f, z + 0.3f); B(top, 0.82f, 1.36f, F + 0.7f, F + 0.735f, z - 0.3f, z + 0.3f); B(steel, -0.86f, -0.78f, F, F + 0.7f, z - 0.04f, z + 0.04f); B(steel, 1.06f, 1.13f, F, F + 0.7f, z - 0.04f, z + 0.04f);
                foreach (float x in new[] { -1.27f, 1.28f }) { k.Cyl(brass, V(x, F + 0.735f, z), 0.045f, 0.02f, 10); k.Cyl(brass, V(x, F + 0.75f, z), 0.01f, 0.14f, 6, false); k.Cyl(glow, V(x, F + 0.87f, z), 0.06f, 0.09f, 10, true, 0.5f, 0.04f); }
                if (!Heron && (kind == 2 || n % 3 == 0)) { k.Cyl(pearl, V(-0.6f, F + 0.735f, z - 0.14f), 0.035f, 0.07f, 10); k.Cyl(Pt("#4A2A18"), V(-0.6f, F + 0.8f, z - 0.14f), 0.03f, 0.006f, 10); } if (n % 4 == 1 && !Heron) k.Box(Pt("#2D5C8A"), V(-0.9f, F + 0.75f, z + 0.1f), V(0.17f, 0.025f, 0.24f), 24); if (n % 4 == 2 && !Heron) k.Box(Pt("#C9CDD2", 0.7f), V(1.05f, F + 0.745f, z + 0.08f), V(0.3f, 0.016f, 0.21f), -6);
                // The rack over the windows, a case or two on it.
                if (!Panorama && !Heron) foreach (int e in new[] { -1, 1 }) { B(glass, e < 0 ? -1.36f : 0.98f, e < 0 ? -0.98f : 1.36f, 2.52f, 2.535f, z - 1.08f, z + 1.08f); B(steel, e * 0.98f - 0.012f, e * 0.98f + 0.012f, 2.51f, 2.56f, z - 1.1f, z + 1.1f); if ((n * 5 + e) % 3 == 0) k.Block(Pt(new[] { "#7A1F24", "#1F3E6B", "#3B5D3A", "#C8A46A" }[(n + e + 4) % 4], 0.4f), V(e * 1.17f, 2.54f, z + 0.2f * e), V(0.32f, 0.26f, 0.62f)); }
            }
            if (TrainBar(kind)) Bar(k); if (Heron) { yield return null; HeronInside(k, kind, HeronStyle); }
            if (cab) Nose(k, red, pearl, black, dark, roofM);
            yield return null;
            var steps = k.BuildSteps(on, "Car", true, true); while (steps.MoveNext()) yield return null;
            // The signs over the screens.
            foreach (int e in new[] { -1, 1 })
            {
                var go = new GameObject("Sign", typeof(RectTransform)); go.transform.SetParent(on, false); var canvas = go.AddComponent<Canvas>(); canvas.renderMode = RenderMode.WorldSpace; var rt = (RectTransform)go.transform; rt.sizeDelta = new Vector2(560, 100); rt.localScale = Vector3.one * 0.0025f; rt.localPosition = V(0.29f, 2.79f, e * (TrainSaloon - 0.078f)); rt.localRotation = Quaternion.Euler(0, e < 0 ? 180 : 0, 0);
                var t = Ui.Label("Next", rt, "", 44, Shapes.Hex("#FFB347"), true, TextAnchor.MiddleCenter); Ui.Stretch(t.rectTransform); t.horizontalOverflow = HorizontalWrapMode.Overflow; boards.Add(t);
            }
        }

        /// The bar: a counter, a coffee machine, a case of cornetti and panini, bottles on a lit shelf, and a ledge to lean on across from it.
        static void Bar(Kit k)
        {
            const float F = TrainF; var red = Pt(Heron ? HeronCloth[HeronStyle] : "#A8142B", 0.6f); var marble = Surf.Get("marble", "#EEEAE2") ?? Pt("#EEEAE2", 0.6f); var steel = Pt("#C4C9CD", 0.85f); var wood = Look.Wood("#6E4428", 1); var glow = Shapes.Glow(Shapes.Hex("#FFE0A8")); var dark = Pt("#1E2024", 0.5f); var glass = Fit.HouseGlass; var brass = Pt("#C49A4A", 0.85f);
            void B(Material m, float x0, float x1, float y0, float y1, float z0, float z1) => k.Box(m, V((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), V(x1 - x0, y1 - y0, z1 - z0), Quaternion.identity, Vector2.one * 0.5f, true, true);
            B(red, -0.56f, -0.26f, F, F + 1.0f, -3.4f, 3.4f); B(marble, -0.68f, -0.2f, F + 1.0f, F + 1.05f, -3.46f, 3.46f); B(brass, -0.24f, -0.21f, F + 0.16f, F + 0.19f, -3.3f, 3.3f); for (int i = 0; i < 9; i++) B(brass, -0.262f, -0.25f, F + 0.25f, F + 0.92f, -3.24f + i * 0.8f, -3.2f + i * 0.8f); foreach (int e in new[] { -1, 1 }) B(wood, -1.38f, -0.56f, F, F + 1.0f, e * 3.4f - 0.04f, e * 3.4f + 0.04f);
            // Shelves over the windowsill behind it.
            B(wood, -1.38f, -1.16f, F, F + 0.66f, -3.3f, 3.3f); foreach (float y in new[] { F + 1.76f, F + 2.0f }) B(wood, -1.38f, -1.2f, y, y + 0.025f, -3.3f, 3.3f); B(glow, -1.375f, -1.36f, F + 1.79f, F + 1.97f, -3.3f, 3.3f);
            string[] wines = { "#3E1420", "#214A2E", "#C9A24A", "#7A1F24", "#E9DFCD", "#2D5C8A" }; for (int i = 0; i < 30; i++) { var c = Pt(wines[i * 7 % 6], 0.8f); var p = V(-1.28f, F + (i % 2 == 0 ? 1.785f : 2.025f), -3.15f + i * 0.215f); k.Cyl(c, p, 0.034f, 0.12f, 8); k.Cyl(c, p + V(0, 0.12f, 0), 0.034f, 0.05f, 8, false, 0.5f, 0.012f); }
            // The espresso machine, cups on top of it, the grinder, the till.
            B(steel, -1.36f, -0.98f, F + 0.66f, F + 1.1f, -2.6f, -1.5f); B(red, -1.0f, -0.97f, F + 0.94f, F + 1.08f, -2.58f, -1.52f); foreach (float z in new[] { -2.35f, -2.05f, -1.75f }) { k.Cyl(steel, V(-0.93f, F + 0.84f, z), 0.035f, 0.07f, 10); k.Tube(dark, V(-0.93f, F + 0.86f, z), V(-0.78f, F + 0.84f, z), 0.014f, 6); } for (int i = 0; i < 12; i++) k.Cyl(marble, V(-1.28f + i % 2 * 0.1f, F + 1.1f, -2.5f + i / 2 * 0.17f), 0.035f, 0.06f, 8, false); k.Cyl(dark, V(-1.2f, F + 0.66f, -1.2f), 0.08f, 0.3f, 10); k.Cyl(glass, V(-1.2f, F + 0.96f, -1.2f), 0.06f, 0.18f, 10, true, 0.5f, 0.1f); B(dark, -0.6f, -0.36f, F + 1.05f, F + 1.3f, 2.5f, 2.8f); B(glow, -0.352f, -0.348f, F + 1.13f, F + 1.27f, 2.54f, 2.76f);
            // Cornetti and panini under glass.
            var bread = Pt("#C98A45", 0.25f); B(steel, -0.62f, -0.26f, F + 1.05f, F + 1.07f, -0.9f, 1.3f); for (int i = 0; i < 12; i++) { float z = -0.75f + i * 0.17f; if (i < 6) { k.Tube(bread, V(-0.52f, F + 1.105f, z), V(-0.36f, F + 1.105f, z), 0.035f, 8); k.Tube(bread, V(-0.48f, F + 1.115f, z), V(-0.4f, F + 1.115f, z), 0.045f, 8); } else { k.Box(bread, V(-0.44f, F + 1.105f, z), V(0.2f, 0.07f, 0.11f)); k.Box(Pt("#5E8F3A"), V(-0.44f, F + 1.105f, z), V(0.21f, 0.012f, 0.12f)); } } B(glass, -0.265f, -0.255f, F + 1.05f, F + 1.35f, -0.9f, 1.3f); B(glass, -0.62f, -0.255f, F + 1.35f, F + 1.36f, -0.9f, 1.3f);
            // Lamps over the counter, and the ledge by the other window.
            foreach (float z in new[] { -2.4f, -0.8f, 0.8f, 2.4f }) { k.Tube(brass, V(-0.42f, Panorama ? 3.7f : 2.98f, z), V(-0.42f, 2.6f, z), 0.008f, 4); k.Cyl(red, V(-0.42f, 2.46f, z), 0.12f, 0.14f, 12, true, 0.5f, 0.05f); k.Cyl(glow, V(-0.42f, 2.45f, z), 0.08f, 0.02f, 12); }
            B(marble, 1.06f, 1.38f, F + 1.0f, F + 1.04f, -3.3f, 3.3f); foreach (float z in new[] { -3.1f, 0, 3.1f }) B(brass, 1.12f, 1.16f, F, F + 1.0f, z - 0.02f, z + 0.02f);
        }

        /// The driver's end: a long low nose, a raked windscreen, headlights.
        static void Nose(Kit k, Material red, Material pearl, Material black, Material dark, Material roofM)
        {
            // Rings of the body from the saloon to the tip: how wide, the top, the shoulder.
            var rings = new[] { (z: 13.06f, w: 1.47f, low: 0.42f, belt: 1.5f, shoulder: 3.02f, top: 3.9f, roof: 0.55f), (z: 14.3f, w: 1.44f, low: 0.42f, belt: 1.5f, shoulder: 2.95f, top: 3.74f, roof: 0.52f), (z: 15.6f, w: 1.3f, low: 0.42f, belt: 1.35f, shoulder: 2.1f, top: 2.62f, roof: 0.55f), (z: 16.7f, w: 1.02f, low: 0.45f, belt: 1.1f, shoulder: 1.5f, top: 1.7f, roof: 0.6f), (z: 17.3f, w: 0.62f, low: 0.52f, belt: 0.9f, shoulder: 1.12f, top: 1.2f, roof: 0.6f) };
            if (Bullet) rings = new[] { rings[0], (z: 14.5f, w: 1.45f, low: 0.42f, belt: 1.5f, shoulder: 2.9f, top: 3.72f, roof: 0.5f), (z: 16.1f, w: 1.42f, low: 0.42f, belt: 1.3f, shoulder: 1.95f, top: 2.75f, roof: 0.42f), (z: 18.4f, w: 1.3f, low: 0.42f, belt: 1.05f, shoulder: 1.4f, top: 1.78f, roof: 0.4f), (z: 20.2f, w: 1.02f, low: 0.45f, belt: 0.85f, shoulder: 1.08f, top: 1.26f, roof: 0.45f), (z: 21f, w: 0.6f, low: 0.52f, belt: 0.74f, shoulder: 0.88f, top: 0.98f, roof: 0.5f) };
            for (int i = 0; i + 1 < rings.Length; i++)
            {
                var a = rings[i]; var b = rings[i + 1];
                foreach (int e in new[] { -1, 1 })
                {
                    Vector3[] Pts((float z, float w, float low, float belt, float shoulder, float top, float roof) r) => new[] { V(e * r.w * 0.94f, r.low, r.z), V(e * r.w, r.belt, r.z), V(e * r.w * 0.97f, r.shoulder, r.z), V(e * r.w * r.roof, r.top, r.z), V(0, r.top + 0.04f, r.z) };
                    var p = Pts(a); var q = Pts(b); var skin = new[] { red, red, i == 1 ? black : red, i == 1 ? black : i == 0 ? roofM : red };
                    for (int j = 0; j < 4; j++) if (e > 0) k.Face(skin[j], p[j], p[j + 1], q[j + 1], q[j], Vector2.one * 0.5f); else k.Face(skin[j], q[j], q[j + 1], p[j + 1], p[j], Vector2.one * 0.5f);
                    if (i == 3) { var lamp = Shapes.Glow(Shapes.Hex("#FFF8E8")); var c = Vector3.Lerp(p[1], q[1], 0.35f); k.Box(lamp, c + V(e * 0.01f, 0.14f, 0), V(0.1f, 0.09f, 0.42f), Quaternion.Euler(0, e * -34, 0), Vector2.one); k.Box(pearl, c + V(e * 0.015f, -0.08f, 0), V(0.06f, 0.05f, 0.8f), Quaternion.Euler(0, e * -34, 0), Vector2.one); }
                }
            }
            var t = rings[rings.Length - 1]; k.Box(Bullet ? red : dark, V(0, Bullet ? 0.74f : 0.84f, t.z), V(1.1f, Bullet ? 0.4f : 0.6f, 0.06f), Quaternion.identity, Vector2.one); k.Box(dark, V(0, 0.42f, 16.2f), V(1.9f, 0.3f, 1.6f), Quaternion.identity, Vector2.one, true, true);
        }

        /// One leaf of the side doors; it stands in the opening and slides away along the outside.
        public static GameObject EuroTrainDoor(Transform on)
        {
            var k = new Kit { Chart = true }; var red = Pt(Bullet ? "#F4F6F8" : Panorama ? "#C4161F" : "#A8142B", 0.75f); var pearl = Pt(Bullet ? "#1D4FA6" : Panorama ? "#F7F6F2" : "#E6E7E8", 0.6f); var liner = Pt("#D8DBDE", 0.5f); var black = Pt("#17191D", 0.8f); if (Heron) { red = Pt("#14203C", 0.9f); pearl = Pt("#D2A24C", 0.9f); liner = Look.Wood("#7A4024", 1); }
            void B(Material m, float w, float y0, float y1, float z0, float z1) => k.Box(m, V(0, (y0 + y1) / 2, (z0 + z1) / 2), V(w, y1 - y0, z1 - z0), Quaternion.identity, Vector2.one, true, true);
            B(red, 0.05f, 0, 0.75f, -0.66f, 0.66f); B(pearl, 0.056f, 0.4f, 0.5f, -0.66f, 0.66f); B(red, 0.05f, 1.72f, 2.12f, -0.66f, 0.66f); foreach (int e in new[] { -1, 1 }) B(black, 0.05f, 0.75f, 1.72f, e * 0.52f - 0.14f, e * 0.52f + 0.14f); B(Fit.HouseGlass, 0.012f, 0.75f, 1.72f, -0.38f, 0.38f); B(liner, 0.07f, 0.9f, 1.02f, 0.42f, 0.5f);
            return k.Build(on, "Side door", false, true);
        }

        /// A gate of iron bars across one track, 3.9 m wide, hung at its left end.
        public static GameObject EuroRailGate(Transform on)
        {
            var k = new Kit { Chart = true }; var white = Pt("#F2F0EA", 0.4f); var red = Pt("#C8322E", 0.4f); foreach (float y in new[] { 0.45f, 1.1f, 1.75f }) for (int i = 0; i < 6; i++) k.Box(i % 2 == 0 ? red : white, V(0.33f + i * 0.65f, y, 0), V(0.65f, 0.09f, 0.07f), Quaternion.identity, Vector2.one, true, true);
            for (int i = 0; i <= 13; i++) k.Box(i % 13 == 0 ? red : white, V(0.03f + i * 0.295f, 1.1f, 0), V(0.045f, 1.4f, 0.045f), Quaternion.identity, Vector2.one, true, true); return k.Build(on, "Gate", false, true);
        }
    }
}

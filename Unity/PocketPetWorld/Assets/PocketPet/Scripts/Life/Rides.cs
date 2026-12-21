using UnityEngine;

namespace PocketPet
{
    /// Off-road rides built from shapes (no pack has them): the Sandline Rattler
    /// side-by-side and the Sandline Hornet four-wheeler.
    public static class Rides
    {
        static Transform Wheel(Car c, Vector3 at, float radius, float width, bool front, Material tire, Material rim)
        {
            var w = new GameObject(front ? "Wheel front" : "Wheel rear").transform;
            w.SetParent(c.Body, false);
            w.localPosition = at;
            var t = Shapes.Cylinder(w, Vector3.zero, new Vector3(radius * 2, width / 2, radius * 2), tire, "Tire");
            t.transform.localRotation = Quaternion.Euler(0, 0, 90);
            // Knobby tread blocks so you can see the wheel turn.
            for (int k = 0; k < 10; k++)
            {
                var q = Quaternion.Euler(k * 36, 0, 0);
                var b = Shapes.Box(w, q * new Vector3(0, radius, 0), new Vector3(width * 1.02f, 0.07f, 0.12f), tire, "Knob");
                b.transform.localRotation = q;
            }
            var hub = Shapes.Cylinder(w, new Vector3(Mathf.Sign(at.x) * width * 0.26f, 0, 0), new Vector3(radius * 1.15f, 0.03f, radius * 1.15f), rim, "Rim");
            hub.transform.localRotation = Quaternion.Euler(0, 0, 90);
            c.AddWheel(w, front);
            return w;
        }

        static void Pipe(Transform parent, Vector3 a, Vector3 b, float r, Material m)
        {
            var p = Shapes.Cylinder(parent, (a + b) / 2, new Vector3(r * 2, (b - a).magnitude / 2, r * 2), m, "Tube");
            p.transform.localRotation = Quaternion.FromToRotation(Vector3.up, b - a);
        }

        /// Two seats, a roll cage, long-travel wheels and a light bar.
        public static void Rattler(Car c)
        {
            var paint = Shapes.Mat(Shapes.Hex(c.Spec.Paint), 0.55f);
            var black = Shapes.Mat(Shapes.Hex("#1C1D22"), 0.35f);
            var tire = Shapes.Mat(Shapes.Hex("#202024"), 0.05f);
            var rim = Shapes.Mat(Shapes.Hex("#C9CCD2"), 0.8f);
            var seat = Shapes.Mat(Shapes.Hex("#2A2D35"), 0.2f);
            var b = c.Body;
            Shapes.RoundedBox(b, new Vector3(0, 0.62f, 0), new Vector3(1.5f, 0.3f, 3.0f), black, "Floor", false, 0.08f);
            Shapes.RoundedBox(b, new Vector3(0, 0.86f, 1.15f), new Vector3(1.45f, 0.42f, 0.9f), paint, "Hood", false, 0.16f);
            Shapes.RoundedBox(b, new Vector3(0, 0.9f, -1.2f), new Vector3(1.4f, 0.4f, 0.7f), paint, "Bed", false, 0.12f);
            foreach (var x in new[] { -0.72f, 0.72f }) Shapes.RoundedBox(b, new Vector3(x, 0.9f, 0.05f), new Vector3(0.1f, 0.34f, 1.3f), paint, "Door net", false, 0.04f);
            foreach (var x in new[] { -0.34f, 0.34f })
            {
                Shapes.RoundedBox(b, new Vector3(x, 0.95f, -0.15f), new Vector3(0.5f, 0.16f, 0.5f), seat, "Seat", false, 0.06f);
                Shapes.RoundedBox(b, new Vector3(x, 1.3f, -0.42f), new Vector3(0.5f, 0.6f, 0.12f), seat, "Seat back", false, 0.06f);
            }
            Shapes.Cylinder(b, new Vector3(-0.34f, 1.25f, 0.45f), new Vector3(0.36f, 0.02f, 0.36f), black, "Wheel").transform.localRotation = Quaternion.Euler(-60, 0, 0);
            // Roll cage.
            float top = 1.95f;
            foreach (var x in new[] { -0.68f, 0.68f })
            {
                Pipe(b, new Vector3(x, 0.75f, 0.75f), new Vector3(x * 0.92f, top, 0.25f), 0.035f, black);
                Pipe(b, new Vector3(x, 0.75f, -0.65f), new Vector3(x * 0.92f, top, -0.55f), 0.035f, black);
                Pipe(b, new Vector3(x * 0.92f, top, 0.25f), new Vector3(x * 0.92f, top, -0.55f), 0.035f, black);
            }
            Pipe(b, new Vector3(-0.63f, top, 0.25f), new Vector3(0.63f, top, 0.25f), 0.035f, black);
            Pipe(b, new Vector3(-0.63f, top, -0.55f), new Vector3(0.63f, top, -0.55f), 0.035f, black);
            Shapes.RoundedBox(b, new Vector3(0, top + 0.05f, -0.15f), new Vector3(1.3f, 0.05f, 0.9f), paint, "Roof", false, 0.03f);
            // LED light bar on the roof.
            Shapes.RoundedBox(b, new Vector3(0, top + 0.13f, 0.22f), new Vector3(1.0f, 0.1f, 0.1f), Shapes.Glow(Shapes.Hex("#FFF3C4")), "Light bar", false, 0.03f);
            // Spare tire in the bed.
            var spare = Shapes.Cylinder(b, new Vector3(0, 1.25f, -1.3f), new Vector3(0.62f, 0.12f, 0.62f), tire, "Spare");
            spare.transform.localRotation = Quaternion.Euler(70, 0, 0);
            // Long-travel arms and big wheels.
            foreach (var x in new[] { -0.92f, 0.92f })
                foreach (var z in new[] { 1.05f, -1.05f })
                {
                    Pipe(b, new Vector3(x * 0.6f, 0.62f, z), new Vector3(x, 0.42f, z), 0.04f, black);
                    Wheel(c, new Vector3(x, 0.4f, z), 0.4f, 0.32f, z > 0, tire, rim);
                }
            c.Length = 3.2f; c.Width = 2.1f;
        }

        /// A sporty four-wheeler.
        public static void Hornet(Car c)
        {
            var paint = Shapes.Mat(Shapes.Hex(c.Spec.Paint), 0.55f);
            var black = Shapes.Mat(Shapes.Hex("#1C1D22"), 0.35f);
            var tire = Shapes.Mat(Shapes.Hex("#202024"), 0.05f);
            var rim = Shapes.Mat(Shapes.Hex("#C9CCD2"), 0.8f);
            var b = c.Body;
            Shapes.RoundedBox(b, new Vector3(0, 0.55f, 0), new Vector3(0.7f, 0.3f, 1.6f), black, "Frame", false, 0.08f);
            Shapes.RoundedBox(b, new Vector3(0, 0.78f, 0.62f), new Vector3(1.05f, 0.18f, 0.6f), paint, "Front fender", false, 0.08f);
            Shapes.RoundedBox(b, new Vector3(0, 0.8f, -0.6f), new Vector3(1.05f, 0.18f, 0.62f), paint, "Rear fender", false, 0.08f);
            Shapes.RoundedBox(b, new Vector3(0, 0.82f, 0.05f), new Vector3(0.6f, 0.36f, 0.7f), paint, "Tank", false, 0.14f);
            Shapes.RoundedBox(b, new Vector3(0, 0.96f, -0.3f), new Vector3(0.42f, 0.12f, 0.6f), Shapes.Mat(Shapes.Hex("#2A2D35"), 0.2f), "Seat", false, 0.05f);
            Pipe(b, new Vector3(0, 0.9f, 0.45f), new Vector3(0, 1.15f, 0.55f), 0.03f, black);
            Pipe(b, new Vector3(-0.38f, 1.15f, 0.55f), new Vector3(0.38f, 1.15f, 0.55f), 0.025f, black);
            Shapes.RoundedBox(b, new Vector3(0, 0.82f, 0.94f), new Vector3(0.36f, 0.12f, 0.06f), Shapes.Glow(Shapes.Hex("#FFF3C4")), "Headlight", false, 0.03f);
            foreach (var x in new[] { -0.5f, 0.5f })
                foreach (var z in new[] { 0.6f, -0.58f })
                    Wheel(c, new Vector3(x, 0.32f, z), 0.32f, 0.3f, z > 0, tire, rim);
            c.Length = 1.9f; c.Width = 1.2f;
        }

        /// A snowmobile: two steering skis up front, a track out back, a long seat and a windshield.
        public static void Sled(Car c)
        {
            var paint = Shapes.Mat(Shapes.Hex(c.Spec.Paint), 0.6f);
            var black = Shapes.Mat(Shapes.Hex("#1C1D22"), 0.35f);
            var steel = Shapes.Mat(Shapes.Hex("#B8BEC6"), 0.7f);
            var b = c.Body;
            // Track and bogie wheels (they spin as it goes).
            Shapes.RoundedBox(b, new Vector3(0, 0.32f, -0.55f), new Vector3(0.58f, 0.5f, 1.9f), black, "Track", false, 0.2f);
            for (int k = 0; k < 3; k++)
                foreach (var x in new[] { -0.2f, 0.2f })
                {
                    var w = new GameObject("Wheel rear").transform; w.SetParent(b, false);
                    w.localPosition = new Vector3(x, 0.2f, -1.2f + k * 0.6f);
                    Shapes.Cylinder(w, Vector3.zero, new Vector3(0.3f, 0.04f, 0.3f), steel, "Bogie").transform.localRotation = Quaternion.Euler(0, 0, 90);
                    c.AddWheel(w, false);
                }
            // The hood and body.
            Shapes.RoundedBox(b, new Vector3(0, 0.62f, 0.75f), new Vector3(1.0f, 0.45f, 1.25f), paint, "Hood", false, 0.2f);
            Shapes.RoundedBox(b, new Vector3(0, 0.5f, -0.3f), new Vector3(0.95f, 0.3f, 1.3f), paint, "Tunnel", false, 0.08f);
            Shapes.RoundedBox(b, new Vector3(0, 0.75f, -0.45f), new Vector3(0.5f, 0.2f, 1.25f), black, "Seat", false, 0.08f);
            Shapes.RoundedBox(b, new Vector3(0, 0.95f, 0.45f), new Vector3(0.75f, 0.42f, 0.06f), Shapes.Mat(new Color(0.7f, 0.82f, 0.95f, 0.6f), 0.9f), "Windshield", false, 0.03f).transform.localRotation = Quaternion.Euler(-28, 0, 0);
            Shapes.Box(b, new Vector3(0, 0.98f, 0.18f), new Vector3(0.75f, 0.04f, 0.04f), black, "Handlebar");
            Shapes.RoundedBox(b, new Vector3(0, 0.66f, 1.4f), new Vector3(0.5f, 0.12f, 0.06f), Shapes.Glow(Shapes.Hex("#FFF3C4")), "Headlight", false, 0.03f);
            Shapes.Box(b, new Vector3(0, 0.62f, -1.28f), new Vector3(0.4f, 0.08f, 0.05f), Shapes.Glow(Shapes.Hex("#FF3B30")), "Tail light");
            // Skis on struts.
            foreach (var x in new[] { -0.48f, 0.48f })
            {
                Shapes.Box(b, new Vector3(x, 0.3f, 0.95f), new Vector3(0.06f, 0.5f, 0.08f), black, "Strut");
                Shapes.RoundedBox(b, new Vector3(x, 0.06f, 1.0f), new Vector3(0.16f, 0.06f, 1.15f), black, "Ski", false, 0.03f);
                Shapes.RoundedBox(b, new Vector3(x, 0.13f, 1.6f), new Vector3(0.16f, 0.06f, 0.3f), black, "Ski tip", false, 0.03f).transform.localRotation = Quaternion.Euler(-35, 0, 0);
            }
            // A stripe down the side.
            foreach (var x in new[] { -0.51f, 0.51f }) Shapes.Box(b, new Vector3(x, 0.6f, 0.4f), new Vector3(0.02f, 0.08f, 1.5f), Shapes.Mat(Shapes.Hex("#F4F1EA"), 0.4f), "Stripe");
            c.Length = 2.9f; c.Width = 1.2f;
        }
    }
}
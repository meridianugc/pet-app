using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The four motorcycles Iron Horse Cycles sells: what they are, how they're measured, and everything that
    /// can be bolted on. The models come from Tools/blender/bikes, which uses the same numbers. DirtBike.cs is
    /// what makes one move; LifeMoto.cs is owning and riding them.
    public static class Motorcycles
    {
        public enum Slot { Exhaust, Bars, Wheels, Brakes, Intake, Body, Seat, Turbo, Nitro, Shocks, Sidecar }

        public class Part
        {
            public string Name, Sub; public int Price;
            public float Hp, Grip, Light;             // share of extra power, of extra grip, and of weight saved
            public Part(string name, string sub, int price, float hp = 0, float grip = 0, float light = 0) { Name = name; Sub = sub; Price = price; Hp = hp; Grip = grip; Light = light; }
        }

        /// Where everything is on the parked bike, in the bike's own space (z forward).
        public class Shape
        {
            public Vector3 Head, FrontHub, BackHub, Seat, Peg;
            public Vector3[] Grips, Perch;            // by bars, and where a passenger sits by seat
            public float FrontR, BackR, Rake, MaxLean, Back, Tuck, Length, Width;
            public bool Knee, LampsTurn = true;       // drags a knee; the headlamp turns with the bars
            public Vector3 Side = new Vector3(0.74f, 0, 0);    // where a sidecar goes
        }

        public class Bike
        {
            public string Id, Brand, Name, Paint, Engine, Line;
            public int Price; public float Top, Accel, Grip, Balance, Brakes = 1; public bool Slides;
            public Shape Shape;
            public Part[][] Parts;                    // by Slot; null = this bike has none
            public string Full => Brand + " " + Name;
        }

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static Part P(string n, string s, int c, float hp = 0, float grip = 0, float light = 0) => new Part(n, s, c, hp, grip, light);

        static readonly Part[] Turbos = { P("No turbo", "Breathes on its own", 0), P("Turbo kit", "Snail out in the open", 6800, 0.42f) };
        static readonly Part[] Bottles = { P("No nitrous", "Stock", 0), P("Nitrous bottle", "NOS  ·  5 s boost", 3200) };
        static readonly Part[] Springs = { P("Stock springs", "As it left the factory", 0), P("Sport shocks", "Red springs, firmer", 900, 0, 0.03f), P("Race shocks", "Gold springs, sits lower", 1900, 0, 0.06f), P("Slammed", "Black springs, right down low", 1400, 0, 0.02f) };
        static readonly Part[] Chairs = { P("No sidecar", "Two wheels", 0), P("Sidecar", "Leather seat, spare wheel, room for Mochi", 7400) };

        public static readonly Bike[] All =
        {
            new Bike
            {
                Id = "sport", Brand = "Kaze", Name = "RR 1000", Paint = "#C8101A", Engine = "inline", Line = "Screams past 12,000. Drags a knee.", Price = 24500,
                Top = 47, Accel = 18.5f, Grip = 1.38f, Balance = 50, Brakes = 1.25f,
                Shape = new Shape
                {
                    Head = V(0, 0.92f, 0.42f), FrontHub = V(0, 0.3f, 0.72f), BackHub = V(0, 0.318f, -0.69f), FrontR = 0.3f, BackR = 0.318f, Rake = 24, MaxLean = 57, Back = 40, Tuck = 16, Length = 2.02f, Width = 0.74f,
                    Seat = V(0, 0.885f, -0.27f), Peg = V(0.21f, 0.425f, -0.31f), Grips = new[] { V(0.325f, 0.945f, 0.375f), V(0.37f, 1.1f, 0.33f) }, Perch = new[] { V(0, 0.98f, -0.55f), V(0, 1.02f, -0.6f), V(0, 1.02f, -0.6f) }, Knee = true, LampsTurn = false,
                },
                Parts = new[]
                {
                    new[] { P("Factory can", "Short titanium box", 0), P("Slip-on", "Carbon, high on the right", 950, 0.03f), P("Undertail twins", "Two titanium tips under the seat", 2100, 0.05f, 0, 0.01f), P("GP megaphone", "Copper header, no baffle", 2900, 0.08f, 0, 0.02f) },
                    new[] { P("Clip-ons", "Low, elbows in", 0), P("Superbike bar", "Wide and upright", 620, 0, 0.02f) },
                    new[] { P("Black five-spokes", "Cast", 0), P("Gold ten-spokes", "Forged", 2600, 0, 0.02f, 0.02f), P("Carbon sevens", "Red hubs, half the weight", 5400, 0, 0.03f, 0.05f), P("Chrome tens", "Polished", 1900) },
                    new[] { P("Factory brakes", "Steel discs", 0), P("Race brakes", "Wave discs, red calipers", 1800, 0, 0.02f) },
                    new[] { P("Airbox", "Hidden", 0), P("Ram air", "Carbon scoops either side of the nose", 1500, 0.05f) },
                    new[] { P("Clear screen", "Stock", 0), P("Winglets", "Carbon wings and a double bubble", 2200, 0, 0.05f) },
                    new[] { P("Two-up seat", "Room for one more", 0), P("Solo hump", "Painted to match", 480, 0, 0, 0.01f), P("Race tail", "Carbon, bare foam", 1300, 0, 0.01f, 0.02f) },
                    Turbos, Bottles, Springs, null,
                },
            },
            new Bike
            {
                Id = "cruiser", Brand = "Iron Horse", Name = "Heritage 114", Paint = "#5E0F16", Engine = "vtwin", Line = "Big V-twin, chrome, miles of highway.", Price = 21900,
                Top = 35, Accel = 12.2f, Grip = 0.95f, Balance = 40,
                Shape = new Shape
                {
                    Head = V(0, 0.9f, 0.5f), FrontHub = V(0, 0.335f, 0.88f), BackHub = V(0, 0.335f, -0.8f), FrontR = 0.335f, BackR = 0.335f, Rake = 30, MaxLean = 36, Back = 4, Tuck = 5, Length = 2.42f, Width = 0.95f,
                    Seat = V(0, 0.715f, -0.3f), Peg = V(0.215f, 0.31f, 0.3f), Grips = new[] { V(0.41f, 1.07f, 0.16f), V(0.43f, 1.02f, 0.27f), V(0.4f, 1.36f, 0.2f) }, Perch = new[] { V(0, 0.8f, -0.7f), V(0, 0.8f, -0.7f), V(0, 0.8f, -0.7f) },
                },
                Parts = new[]
                {
                    new[] { P("Chrome staggered", "Factory duals", 0), P("Blacked-out duals", "Matte black", 780, 0.03f), P("Shorty copper", "Bare copper headers", 1450, 0.06f), P("Fishtails", "Chrome, past the back wheel", 1850, 0.04f) },
                    new[] { P("Beach bar", "Pulled back to you", 0), P("Drag bar", "Black, straight across", 420, 0, 0.01f), P("Ape hangers", "Fists up high", 690) },
                    new[] { P("Solid discs", "Silver", 0), P("60-spoke wires", "Chrome", 1500), P("Black nines", "Cast", 1250, 0, 0.01f, 0.01f), P("Cut fives", "Black and chrome", 1900, 0, 0.01f) },
                    new[] { P("Single disc", "Stock", 0), P("Twin discs", "Red four-piston calipers", 1600, 0, 0.02f) },
                    new[] { P("Round cleaner", "Chrome cover", 0), P("Red cone", "Open filter", 380, 0.03f), P("Velocity stack", "Polished trumpet", 760, 0.05f) },
                    new[] { P("Clean", "Nothing extra", 0), P("Saddlebags", "Studded black leather", 1200), P("Windshield", "For the long ones", 640) },
                    new[] { P("Two-up seat", "Stock", 0), P("Sprung solo", "Brown leather on coils", 760), P("Sissy bar", "Backrest for two", 980) },
                    Turbos, Bottles, Springs, Chairs,
                },
            },
            new Bike
            {
                Id = "chopper", Brand = "Iron Horse", Name = "Longfork", Paint = "#0D0E10", Engine = "chopper", Line = "Raked way out, flames on the tank.", Price = 36800,
                Top = 33, Accel = 12.6f, Grip = 0.88f, Balance = 38,
                Shape = new Shape
                {
                    Head = V(0, 1, 0.5f), FrontHub = V(0, 0.355f, 1.12f), BackHub = V(0, 0.335f, -0.84f), FrontR = 0.355f, BackR = 0.335f, Rake = 42, MaxLean = 32, Back = -2, Tuck = 4, Length = 2.68f, Width = 0.9f,
                    Seat = V(0, 0.66f, -0.33f), Peg = V(0.2f, 0.325f, 0.555f), Grips = new[] { V(0.37f, 1.33f, 0.17f), V(0.42f, 1.18f, 0.22f), V(0.36f, 1.52f, 0.16f) }, Perch = new[] { V(0, 0.8f, -0.72f), V(0, 0.8f, -0.72f), V(0, 0.78f, -0.7f) },
                },
                Parts = new[]
                {
                    new[] { P("Drag pipes", "Long, slashed at the end", 0), P("Upswept", "Chrome fishtails", 1350, 0.03f), P("Wrapped shorties", "Header wrap, all bark", 980, 0.06f), P("Shotguns", "Stacked chrome", 1500, 0.04f) },
                    new[] { P("Mini apes", "Stock", 0), P("Wide bar", "Low and wide", 460, 0, 0.01f), P("Tall apes", "Hands over your head", 820) },
                    new[] { P("60-spoke wires", "Chrome", 0), P("Twisted sixes", "Chrome billet", 2200), P("Black discs", "Solid, chrome lip", 1900), P("Gold twists", "Billet, gold", 2800) },
                    new[] { P("Single disc", "Stock", 0), P("Twin discs", "Red four-piston calipers", 1600, 0, 0.02f) },
                    new[] { P("Teardrop", "Chrome cover", 0), P("Iron cross", "Cast cover", 340), P("Velocity stack", "Polished trumpet", 760, 0.05f) },
                    new[] { P("Clean", "No front fender", 0), P("Saddlebags", "Brown leather", 1100), P("Front fender", "Painted to match", 540) },
                    new[] { P("Black solo", "Stock", 0), P("Brown solo", "Tooled leather", 620), P("King and queen", "Stepped, tall sissy bar", 1450) },
                    Turbos, Bottles, Springs, Chairs,
                },
            },
            new Bike
            {
                Id = "motard", Brand = "Cobalt", Name = "SM 450", Paint = "#1F6BFF", Engine = "motard", Line = "Light, tall and always sideways.", Price = 12800,
                Top = 35, Accel = 15.8f, Grip = 1.34f, Balance = 52, Brakes = 1.15f, Slides = true,
                Shape = new Shape
                {
                    Head = V(0, 0.95f, 0.43f), FrontHub = V(0, 0.3f, 0.76f), BackHub = V(0, 0.312f, -0.7f), FrontR = 0.3f, BackR = 0.312f, Rake = 26, MaxLean = 52, Back = 16, Tuck = 14, Length = 2.05f, Width = 0.8f,
                    Seat = V(0, 0.96f, -0.2f), Peg = V(0.15f, 0.4f, -0.11f), Grips = new[] { V(0.385f, 1.13f, 0.36f), V(0.38f, 1.06f, 0.42f), V(0.39f, 1.22f, 0.33f) }, Perch = new[] { V(0, 0.985f, -0.5f), V(0, 0.985f, -0.5f), V(0, 1.0f, -0.52f) },
                },
                Parts = new[]
                {
                    new[] { P("Factory can", "Alloy", 0), P("Hex titanium", "Carbon cap", 890, 0.05f), P("Low boy", "Copper, under the engine", 1250, 0.06f, 0.01f), P("Twin highs", "Two cans under the seat", 1700, 0.08f) },
                    new[] { P("Factory bar", "Stock", 0), P("Low gold bar", "Attack position", 360, 0, 0.02f), P("Freestyle bar", "Tall, for stunts", 390) },
                    new[] { P("Blue spokes", "Black hoops", 0), P("Gold hoops", "Red hubs", 1300, 0, 0.01f, 0.01f), P("Black sixes", "Cast", 980), P("White threes", "Cast", 1100, 0, 0, 0.01f) },
                    new[] { P("Factory brake", "Steel disc", 0), P("Big single", "Wave disc, red caliper", 1100, 0, 0.02f) },
                    new[] { P("Airbox", "Hidden", 0), P("Open pod", "Titanium pipe, red filter", 420, 0.04f) },
                    new[] { P("Bare frame", "Stock", 0), P("Carbon skid plate", "Wraps the engine", 560) },
                    new[] { P("Black seat", "Stock", 0), P("Red gripper", "Ribbed", 240, 0, 0.01f), P("Stunt tail", "Kicked up behind you", 520) },
                    Turbos, Bottles, Springs, null,
                },
            },
        };

        public static Part Fitted(OwnedMoto o, Slot s)
        {
            var row = All[o.model].Parts[(int)s];
            return row == null ? null : row[Mathf.Clamp(o.fit[(int)s], 0, row.Length - 1)];
        }

        public static int Has(OwnedMoto o, Slot s) { var row = All[o.model].Parts[(int)s]; return row == null ? 0 : Mathf.Clamp(o.fit[(int)s], 0, row.Length - 1); }

        /// The bike as the driving code knows it, with everything you've bolted on counted in.
        public static Car.Model Spec(OwnedMoto o)
        {
            o = o.Copy(); o.model = Mathf.Clamp(o.model, 0, All.Length - 1);
            var b = All[o.model]; float hp = 1, grip = 1, light = 1;
            for (int s = 0; s < b.Parts.Length; s++) { var p = Fitted(o, (Slot)s); if (p == null) continue; hp += p.Hp; grip += p.Grip; light += p.Light; }
            bool chair = Has(o, Slot.Sidecar) > 0, loud = Has(o, Slot.Exhaust) > 0;
            return new Car.Model
            {
                Brand = b.Brand, Name = b.Name, Kit = "bl-moto-" + b.Id, Engine = b.Engine, Bike = true, Width = chair ? 1.7f : b.Shape.Width, Price = b.Price,
                TopSpeed = b.Top * Mathf.Pow(hp, 0.35f) * (chair ? 0.86f : 1), Accel = b.Accel * Mathf.Pow(hp, 0.65f) * light * (chair ? 0.72f : 1), Chassis = light,
                Grip = b.Grip * grip * (chair ? 0.78f : 1), Drift = b.Slides ? 1.25f : 1, Drag = 0.95f, BrakePower = b.Brakes * (Has(o, Slot.Brakes) > 0 ? 1.18f : 1), Loud = loud ? 1.3f : 1,
                Paint = string.IsNullOrEmpty(o.paint) ? b.Paint : o.paint, Slides = b.Slides && !chair, Balance = chair ? 0 : b.Balance,
                Build = c => c.gameObject.AddComponent<DirtBike>().Make(c, o),
            };
        }

        // ---------- Two players: the whole bike in one number ----------

        const int CodeFrom = 1000;
        static readonly int[] Bits = { 2, 2, 2, 1, 2, 2, 2, 1, 1, 2, 1 };
        public static readonly string[] CodePaints = { "", "#C8101A", "#F06A1A", "#F9C80E", "#4FA83D", "#1B4FC4", "#3A1D5C", "#F2F2F2", "#8A8F96", "#0D0E10", "#F2379A", "#6FD0C6", "#C2A36B", "#5E0F16", "#1FA8D8", "#7DBE1E" };

        public static int Code(OwnedMoto o)
        {
            int n = o.model, at = 2;
            for (int i = 0; i < Bits.Length; i++) { n |= Has(o, (Slot)i) << at; at += Bits[i]; }
            int best = 0; float gap = 9;
            if (!string.IsNullOrEmpty(o.paint)) for (int i = 1; i < CodePaints.Length; i++) { Color a = Shapes.Hex(o.paint), b = Shapes.Hex(CodePaints[i]); float d = Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b); if (d < gap) { gap = d; best = i; } }
            return CodeFrom + (n | best << at);
        }

        public static bool IsCode(int kind) => kind >= CodeFrom;

        public static OwnedMoto FromCode(int kind)
        {
            int n = kind - CodeFrom, at = 2; var o = new OwnedMoto { model = n & 3 };
            for (int i = 0; i < Bits.Length; i++) { o.fit[i] = n >> at & (1 << Bits[i]) - 1; at += Bits[i]; }
            o.paint = CodePaints[n >> at & 15];
            return o;
        }
    }
}

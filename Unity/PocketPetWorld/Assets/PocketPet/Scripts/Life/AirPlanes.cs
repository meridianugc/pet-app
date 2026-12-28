using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// A plane that's yours, or that you lease: what it is, how it's painted, where you left it.
    [Serializable]
    public class OwnedPlane
    {
        public string id, tail; public bool prize;                                          // the model, and the number on its side
        public string name = "", body = "#F4F5F7", fin = "#12315E", stripe = "#2D6CDF", engine = "#12315E";
        public int stand;                                               // her number on Fleet Row, counted from 1
        public int gate;                                                // her gate at Maple International, counted from 1, if you rent her one
        public int find;                                                // one of the ten lost planes, counted from 1
        public string nick = ""; public int quirk, quirkAt, nickAt, dents, best = -1; public float fame; public List<string> log = new List<string>();
        public bool leased; public int paid, daily, missed, shopDay, since, flights; public float hours;
        public float x, z, yaw, fuel = 1; public string land = ""; public int landDay;      // the country you left her in, and when
        public List<AirSlot> slots = new List<AirSlot>(); public AirTrip trip;      // her day wheel, and where she is on it right now (AirlineSave)
        public int hid, hidGood, hidCover, hidPay; public bool hidHeld, hidSold;      // what's in her hold that isn't on the paper (AirTrade)
        public AirFit fit = new AirFit(); [NonSerialized] AirSpec built; [NonSerialized] int builtKey = -1;      // what's been bolted on, and how worn she is (AirFit)
        public AirSpec Spec { get { fit ??= new AirFit(); if (fit.worn == null || fit.worn.Length != 5) fit.worn = new float[5]; int key = fit.Key; if (built == null || key != builtKey || built.Id != id) { built = AirSpec.Fitted(id, fit); builtKey = key; } return built; } }
        public Vector3 At { get => new Vector3(x, 0, z); set { x = value.x; z = value.z; } }
        public Jet.Livery Paint => new Jet.Livery { Name = name, Body = body, Tail = fin, Stripe = stripe, Engine = engine, Text = fin, Scars = Mathf.Min(dents, 7) };
    }

    public partial class AirSpec
    {
        /// What one costs, how much runway it wants in meters, how many people fit, how fast it cruises here, and a line about it.
        public (int price, int need, int seats, int knots, string say) Card { get { var c = Stock; if (Fit != null) { c.need = Mathf.RoundToInt(c.need * Fit.Need / 10) * 10; c.seats = Fit.Seats(c.seats); } return c; } }
        public (int price, int need, int seats, int knots, string say) Stock
        {
            get
            {
                switch (Id)
                {
                    case "sr22": return (620000, 500, 4, 180, "Leather seats, a stick at your side, and a parachute for the whole plane.");
                    case "baron": return (880000, 500, 6, 200, "Two engines, six seats. The one every pilot learns twins on.");
                    case "caravan": return (2400000, 650, 10, 165, "Lands on grass, hauls anything, never complains.");
                    case "kingair": return (3900000, 650, 9, 260, "Two turboprops and a club cabin. Half the ranchers in Texas own one.");
                    case "cj4": return (8500000, 850, 8, 300, "Your first jet. You can fly it by yourself.");
                    case "g650": return (29500000, 850, 14, 340, "Two living rooms and a bed. This is the one in the music videos.");
                    case "atr72": return (19000000, 1150, 70, 250, "Seventy seats on two propellers. Cheap to run on short hops.");
                    case "e175": return (31000000, 1150, 76, 320, "Seventy-six seats and not one of them in the middle.");
                    case "737": return (48000000, 1250, 162, 330, "The one that's always at the next gate. It pays its way.");
                    case "a320": return (52000000, 1250, 174, 330, "A little wider, a little quieter, and it flies with a side stick.");
                    case "787": return (98000000, 1400, 290, 345, "Crosses oceans with the windows dimmed blue.");
                    case "dhc6": return (3200000, 500, 8, 155, "Stops in the length of a football field. Bush pilots cry when one is lost.");
                    case "lear": return (5200000, 850, 6, 320, "Loud, fast, and built off a fighter's wing. Every singer had one in 1974.");
                    case "c130": return (34000000, 850, 90, 255, "It has landed on ice, sand, and an aircraft carrier.");
                    case "cv440": return (4800000, 1150, 52, 230, "Two radials, 1956. They don't make a sound like that anymore.");
                    case "p51": return (2600000, 900, 1, 365, "1944. Fifteen hundred horses and a noise you feel in your teeth. They only race them now.");
                    case "pitts": return (190000, 350, 1, 180, "A biplane the size of a car. Points wherever you look.");
                    case "extra": return (520000, 350, 1, 215, "Carbon, three hundred horses, and it doesn't care which way is up.");
                    case "geebee": return (1900000, 850, 1, 255, "An engine with a pilot sitting on its tail. The fastest thing in the sky in 1932, and the rudest.");
                    case "cub": return (62000, 500, 2, 75, "Yellow or not, everybody waves at a Cub. Fly it with the door open.");
                    case "a5": return (390000, 500, 2, 95, "Half boat, half sports car. It can sit down on the ocean.");
                    case "kestrel": return (640000, 500, 6, 165, "Two props, six seats, one careful owner. They all say that.");
                    case "kodiak": return (2300000, 650, 8, 170, "Built by people who fly where there aren't any roads.");
                    case "dhc6s": return (3600000, 500, 8, 160, "The old bush hero with glass screens and four blades a side.");
                    case "pc12": return (3950000, 650, 8, 255, "One engine, a cargo door, and a cabin like a jet's.");
                    case "dc3": return (1400000, 650, 28, 140, "1943. She sits on her tail and smells of oil. Nothing else flies like history.");
                    case "sf50": return (3100000, 850, 5, 285, "One little engine on the roof and a V for a tail. The smallest jet you can buy.");
                    case "lear45": return (6400000, 850, 8, 325, "The one that made the name. Rock bands and heart surgeons.");
                    case "cl650": return (17500000, 850, 10, 325, "You can stand up in it. You can also fall asleep in it.");
                    case "f8x": return (26500000, 850, 14, 340, "Three engines, because the French thought two looked lonely.");
                    case "dash8": return (17000000, 1150, 76, 265, "The fastest propellers in the business.");
                    case "crj7": return (12500000, 1150, 68, 320, "Long, thin, and home before dinner.");
                    case "a220": return (33000000, 1150, 125, 330, "The one passengers ask for by name. Big windows, only one middle seat.");
                    case "max8": return (54000000, 1250, 166, 330, "Same plane, new engines, split tips. Burns a seventh less.");
                    case "a321": return (58000000, 1250, 206, 330, "The long one. Two hundred seats and one aisle.");
                    case "757": return (36000000, 1250, 200, 335, "Climbs like it's angry. Pilots still talk about it.");
                    case "767": return (76000000, 1400, 230, 335, "Two aisles, and nobody's ever more than one seat from one.");
                    case "a330": return (89000000, 1400, 285, 340, "Quiet, roomy, and in the air right now somewhere over water.");
                    case "777": return (142000000, 1400, 352, 345, "Two engines, each as wide as a 737 is round.");
                    case "737f": return (39000000, 1250, 210, 330, "No windows, no complaints. Boxes don't recline.");
                    case "767f": return (84000000, 1400, 420, 335, "Fifty-nine tons of other people's shopping, overnight.");
                    case "747f": return (165000000, 1400, 800, 345, "A hundred and twelve tons. You could mail a building.");
                    case "conc": return (150000000, 1400, 100, 620, "New York for breakfast, before you left. There will never be another one.");
                    default: return (156000000, 1400, 349, 345, "Two decks, four engines, a stair in the nose. The Queen.");
                }
            }
        }
        /// Ten percent now, and this much every day.
        public int Down => Card.price / 10;
        public int Daily => Mathf.Max(500, Mathf.RoundToInt(Card.price * 0.002f / 100) * 100);
        /// Fine on grass.
        public bool Grass => Power != Drive.Tail && U < 0.5f || Id == "dc3";
        /// How high the ground is under a spot this far from the wheels, in the plane's own space: only one that sits on its tail has it anywhere but at nothing.
        public float Ground(float z) => Sit > 0 ? -z * Mathf.Tan(Sit * Mathf.Deg2Rad) : 0;
        /// Where the front of an engine is, this far out from the middle.
        public float EngineFront(float x) => Delta ? Z(39.4f) : TopEngine || Power == Drive.Push || Power == Drive.Tail ? Z(EngineD) : Z(WingD + (x - Half) * Mathf.Tan(Sweep * Mathf.Deg2Rad)) + EngineAhead;

        /// What stands in your way on foot, in the plane's own space (x across, y along, nose up): low things only. You walk under the wings of the big ones.
        public IEnumerable<Rect> Footprint()
        {
            float body = Belly > 1.1f ? 0.58f * Half : 0.92f * Half; if (Belly >= 1.9f) yield return new Rect(-NoseR * 1.6f, NoseGear - NoseR * 1.2f, NoseR * 3.2f, NoseR * 2.4f);      // the biggest ones: you walk right under them, round the wheels
            else yield return Rect.MinMaxRect(-body, Z(Length - TailLen * (Belly > 1.1f ? 0.68f : 0.45f)), body, Z(U < 0.5f ? 0.1f : 1.5f));
            foreach (int e in new[] { -1, 1 })
            {
                yield return new Rect(e * GearX - WheelR * 0.9f, -WheelR * 1.1f, WheelR * 1.8f, WheelR * 2.2f); if (MoreLegs != null) foreach (var leg in MoreLegs) yield return new Rect(e * leg.x - WheelR * 0.9f, leg.y - WheelR * 1.1f, WheelR * 1.8f, WheelR * 2.2f);
                if (Power != Drive.Tail && Power != Drive.Nose && Power != Drive.Push && EngineY - EngineR < 1.7f) foreach (float x in Engine2X > 0 ? new[] { EngineX, Engine2X } : new[] { EngineX }) { float lead = EngineFront(x); yield return Rect.MinMaxRect(e * x - EngineR, lead - EngineLong, e * x + EngineR, lead + (Props ? 0.3f : 0)); }
                if (WingY < 1.55f) for (int i = 0; i < 4; i++)
                {
                    // In four lengths, each as far back and as deep as the wing is there.
                    float x0 = Mathf.Lerp(Half * 0.8f, Span, i / 4f), x1 = Mathf.Lerp(Half * 0.8f, Span, (i + 1) / 4f), mid = (x0 + x1) / 2, front = WingD + Mathf.Max(0, mid - Half) * Mathf.Tan(Sweep * Mathf.Deg2Rad), deep = Mathf.Lerp(Root, Tip, Mathf.InverseLerp(Half, Span, mid)) * 0.92f;
                    yield return e > 0 ? Rect.MinMaxRect(x0, Z(front + deep), x1, Z(front)) : Rect.MinMaxRect(-x1, Z(front + deep), -x0, Z(front));
                }
                if (TailY < 1.7f && !HighTail) yield return e > 0 ? Rect.MinMaxRect(0.1f, Z(TailD + TailRoot), TailSpan, Z(TailD)) : Rect.MinMaxRect(-TailSpan, Z(TailD + TailRoot), -0.1f, Z(TailD));
            }
        }

        // ---------- Getting in ----------

        /// The stairs are on wheels where the door is high up, and fold out of the plane itself where it isn't.
        public bool RollUp => Floor - Rung > 1.9f;
        /// The ground at the bottom of the steps, for one that sits on its tail: the door at the back is close to it.
        float Rung => Sit > 0 ? Ground(Z(Entry)) : 0;
        /// Where the bottom step is, in the plane's own space.
        public Vector3 Foot => new Vector3(-(Half + (RollUp ? Floor / 0.62f + 3.05f : Mathf.Max(0.8f, (Floor - Rung) * 0.85f + 0.55f))), 0, Z(Entry));

        /// The steps up to the door, and the door standing open.
        public void Steps(Kit k, string color)
        {
            var at = new Vector3(0, 0, Z(Entry)); Material M(string hex, float shine) => Shapes.Mat(Shapes.Hex(hex), shine); if (SitOnly) return;
            // The doorway: dark inside, with a lit edge. It follows the round of the body from the sill up.
            float tall = Mathf.Min(1.86f, Belly + Tall - Floor - 0.30f), wide = Mathf.Min(0.86f, 0.5f + U * 0.4f), mid = Mid, b = Tall / 2; const int N = 6; float X(float y) { float c = Mathf.Clamp((y - mid) / b, -1, 1); return Half * Mathf.Sqrt(1 - c * c); }
            var inside = M("#22262C", 0.3f); var warm = Shapes.Glow(new Color(0.95f, 0.86f, 0.68f)); var alloy = M("#C9CED4", 0.75f);
            for (int i = 0; i < N; i++)
            {
                float y0 = Floor + tall * i / N, y1 = Floor + tall * (i + 1) / N, a0 = X(y0) + 0.02f, a1 = X(y1) + 0.02f, z0 = at.z - wide / 2, z1 = at.z + wide / 2; var o = Vector2.zero; var m = i >= N - 1 ? warm : inside;
                k.Quad(m, new Vector3(-a0, y0, z1), new Vector3(-a1, y1, z1), new Vector3(-a1, y1, z0), new Vector3(-a0, y0, z0), o, o, o, o);
                foreach (float z in new[] { z0, z1 }) k.Tube(alloy, new Vector3(-a0 - 0.01f, y0, z), new Vector3(-a1 - 0.01f, y1, z), 0.035f, 5, false);
            }
            if (RollUp)
            {
                // The door swung forward against the body, and the stairs at the sill.
                float run = Floor / 0.62f, ahead = at.z + wide / 2 + 0.52f; for (int i = 0; i < N; i++) { float y0 = Floor + tall * i / N, y1 = Floor + tall * (i + 1) / N; var o = Vector2.zero; float a0 = X(y0) + 0.16f, a1 = X(y1) + 0.16f; var p = new[] { new Vector3(-a0, y0, ahead + 0.44f), new Vector3(-a1, y1, ahead + 0.44f), new Vector3(-a1, y1, ahead - 0.44f), new Vector3(-a0, y0, ahead - 0.44f) }; k.Quad(alloy, p[0], p[1], p[2], p[3], o, o, o, o); k.Quad(alloy, p[3], p[2], p[1], p[0], o, o, o, o); }
                RampGear.Stairs(k, new Vector3(-(Half + 0.06f + run / 2 + 1.0f), 0, at.z), 90, Floor - 0.03f, color); return;
            }
            // A door that folds down: its steps, two rails, and the cables it hangs on.
            float low = Rung, tallUp = Floor - low; int steps = Mathf.Max(2, Mathf.RoundToInt(tallUp / 0.27f)); float reach = tallUp * 0.85f + 0.1f, x0 = X(Floor); var dark = M("#2A2E34", 0.35f);
            for (int i = 0; i < steps; i++) { float t = (i + 0.5f) / steps; k.Box(alloy, new Vector3(-(x0 + reach * (1 - t)), low + tallUp * t, at.z), new Vector3(0.26f, 0.04f, wide * 0.86f), 0, 0.5f, true, true); k.Box(dark, new Vector3(-(x0 + reach * (1 - t)), low + tallUp * t + 0.022f, at.z), new Vector3(0.22f, 0.006f, wide * 0.8f)); }
            foreach (int e in new[] { -1, 1 }) { float z = at.z + e * wide * 0.44f; k.Tube(alloy, new Vector3(-(x0 + reach), low + 0.04f, z), new Vector3(-x0, Floor - 0.02f, z), 0.035f, 6); k.Tube(alloy, new Vector3(-(x0 + reach * 0.86f), low + 0.86f, z), new Vector3(-x0 - 0.04f, Floor + 0.80f, z), 0.016f, 6); k.Tube(alloy, new Vector3(-(x0 + reach * 0.86f), low + 0.12f, z), new Vector3(-(x0 + reach * 0.86f), low + 0.86f, z), 0.016f, 6); }
        }
    }
}

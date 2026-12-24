using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The Stack: a five-level interchange in the open land north of Loop 1 and west of the I-5,
    /// like the big ones in Dallas. Stack Parkway runs along the ground; SR 75 crosses over it at
    /// 7 m, I-30 at 14 m, US 45 at 21 m and I-20 on top at 28 m. Every level goes somewhere:
    /// SR 75 and US 45 run from Loop 1 north to Ridge Road; I-30 and I-20 run from Stack Road
    /// east to join the raised I-5. Ramps are long and steady (no more than about 15%).
    public partial class Town
    {
        public const float StackRoadX = -150, SummitX = 200, RidgeZ = 480, ParkwayZ = 290;
        public const float SR75X = 58, US45X = 82, I30Z = 255, I20Z = 325, LevelH = 7;
        public static readonly Vector3 StackCenter = new Vector3((SR75X + US45X) / 2, 0, ParkwayZ);

        void StackRoads()
        {
            // Ground streets around the stack.
            // Stack Road starts where I-45 ends (z 240): south of there I-45's carriageways curve away over its line,
            // and a street under them ran straight into the ramp's side.
            Roads.Add(new Road { Name = "Stack Road", Horizontal = false, At = StackRoadX, From = 232, To = RidgeZ, Width = 9 });
            Roads.Add(new Road { Name = "Summit Road", Horizontal = false, At = SummitX, From = LoopN, To = RidgeZ, Width = 9 });
            Roads.Add(new Road { Name = "Ridge Road", Horizontal = true, At = RidgeZ, From = StackRoadX, To = SummitX, Width = 9 });
            Roads.Add(new Road { Name = "Stack Parkway", Horizontal = true, At = ParkwayZ, From = StackRoadX, To = SummitX, Width = 9 });
            // The four freeways, two lanes each way.
            Roads.Add(new Road { Name = "SR 75", Horizontal = false, At = SR75X, From = LoopN, To = RidgeZ, Width = 16, Highway = true, Sky = true });
            Roads.Add(new Road { Name = "US 45", Horizontal = false, At = US45X, From = LoopN, To = RidgeZ, Width = 16, Highway = true, Sky = true });
            Roads.Add(new Road { Name = "I-30", Horizontal = true, At = I30Z, From = StackRoadX, To = RingW, Width = 16, Highway = true, Sky = true });
            Roads.Add(new Road { Name = "I-20", Horizontal = true, At = I20Z, From = StackRoadX, To = RingW, Width = 16, Highway = true, Sky = true });
        }

        void PlanStack()
        {
            Road R(string name) => Roads.Find(o => o.Sky && o.Name == name);
            float stackW0 = SR75X - 14, stackW1 = US45X + 14, stackS0 = I30Z - 14, stackS1 = I20Z + 14;
            float westFoot = StackRoadX + 4.5f + 4, eastJoin = RingW - RingWidth / 2;
            float southFoot = LoopN + 8 + 4, northFoot = RidgeZ - 4.5f - 4;
            // East-west: up from Stack Road, over the stack, then down to the I-5's height to join it.
            foreach (var (name, level) in new[] { ("I-30", 2), ("I-20", 4) })
            {
                var r = R(name);
                if (r == null) continue;
                Spans.Add(new Span { R = r, A = stackW0, B = stackW1, H = level * LevelH, L = stackW0 - westFoot, LB = eastJoin - stackW1, HB = FreewayH, E = 0.25f });
                Spans.Add(new Span { R = r, A = eastJoin, B = r.To + 30, H = FreewayH, L = 1 });
            }
            // North-south: up from Loop 1, over the stack, and back down to Ridge Road.
            foreach (var (name, level) in new[] { ("SR 75", 1), ("US 45", 3) })
            {
                var r = R(name);
                if (r == null) continue;
                Spans.Add(new Span { R = r, A = stackS0, B = stackS1, H = level * LevelH, L = stackS0 - southFoot, LB = northFoot - stackS1, E = 0.25f });
            }
        }

        /// Big green signs over the lanes on every level, and a name on the stack itself.
        void StackDressing()
        {
            Road R(string name) => Roads.Find(o => o.Sky && o.Name == name);
            SkyGantry(R("I-30"), 150, 1, "I-5  ·  SKYLINE DOWNTOWN", "I-30 EAST");
            SkyGantry(R("I-30"), -40, -1, "STACK ROAD  ·  LOOP 1", "I-30 WEST");
            SkyGantry(R("I-20"), 165, 1, "I-5  ·  SKYLINE DOWNTOWN", "I-20 EAST");
            SkyGantry(R("I-20"), -30, -1, "STACK ROAD  ·  WEST", "I-20 WEST");
            SkyGantry(R("SR 75"), 190, 1, "RIDGE ROAD", "SR 75 NORTH");
            SkyGantry(R("SR 75"), 380, -1, "LOOP 1  ·  MAPLE CITY", "SR 75 SOUTH");
            SkyGantry(R("US 45"), 200, 1, "RIDGE ROAD", "US 45 NORTH");
            SkyGantry(R("US 45"), 370, -1, "LOOP 1  ·  MAPLE CITY", "US 45 SOUTH");
            // Ground-level signs pointing up to each freeway.
            Sign(V(StackRoadX + 7, 4.2f, I30Z - 12), 0, "I-30 EAST", "#1F6B45", 4.2f, 1.0f);
            Sign(V(StackRoadX + 7, 4.2f, I20Z - 12), 0, "I-20 EAST", "#1F6B45", 4.2f, 1.0f);
            foreach (var (x, z) in new[] { (StackRoadX + 7f, I30Z - 12f), (StackRoadX + 7f, I20Z - 12f) })
            {
                Shapes.Cylinder(root, V(x, 1.8f, z), V(0.16f, 1.8f, 0.16f), Pole, "Sign post");
                Solids.Add(new Rect(x - 0.25f, z - 0.25f, 0.5f, 0.5f));
            }
            Pins.Add((new Vector2(StackCenter.x, StackCenter.z), Shapes.Hex("#1F6B45"), "The Stack"));
        }

        /// An overhead sign on a raised road: posts on the parapets, a beam across and two green
        /// panels over the drivers' own lanes (travel dir = +1 along the road or -1).
        void SkyGantry(Road r, float s, int dir, string text, string shield)
        {
            if (r == null || s < r.From + 10 || s > r.To - 10) return;
            float lift = DeckOn(r, s), w = r.Width / 2;
            var travel = r.Horizontal ? V(dir, 0, 0) : V(0, 0, dir);
            var across = V(travel.z, 0, -travel.x);
            var at = P(r, s, 0, lift);
            float half = lift > 0.05f ? w - 0.15f : w + 0.7f;
            foreach (int side in new[] { -1, 1 })
            {
                var post = at + across * side * half;
                Shapes.Box(root, post + V(0, 3.9f, 0), V(0.4f, 7.8f, 0.4f), Pole, "Post");
                if (lift <= 0.05f) Solids.Add(new Rect(post.x - 0.3f, post.z - 0.3f, 0.6f, 0.6f));
            }
            Shapes.Box(root, at + V(0, 7.5f, 0), r.Horizontal ? V(0.45f, 0.45f, half * 2 + 0.4f) : V(half * 2 + 0.4f, 0.45f, 0.45f), Pole, "Beam");
            float yaw = Quaternion.LookRotation(-travel).eulerAngles.y;
            Sign(at + across * w * 0.5f + V(0, 6.2f, 0) - travel * 0.3f, yaw, text, "#1F6B45", w - 0.6f, 1.7f);
            Sign(at - across * w * 0.5f + V(0, 6.4f, 0) - travel * 0.3f, yaw, shield, "#1F4FA3", 4.2f, 1.3f);
        }
    }
}

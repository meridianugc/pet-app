using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Inside the Gilded Lounge, an upscale gentlemen's club (kept non-explicit: everyone
    /// stays dressed). A 24 by 16 meter room: a mirrored main stage at the back with a
    /// runway out into the room, stage-side seats, lounge tables, a bar on the left,
    /// curtained VIP booths on the right, gold chandeliers and warm stage lights.
    public partial class Workplace
    {
        public const float LoungeW = 24, LoungeD = 16;
        public Thing StageSeat, LoungeBar, Booth, Vivian, LoungeOffice, Mc;
        public Transform LoungeCrowd;
        public readonly List<Avatar> Performers = new List<Avatar>();
        public readonly List<Vector3> PerformerHome = new List<Vector3>();
        public readonly List<Light> StageLights = new List<Light>();
        public Material StageEdge;
        public Vector3 BoothFront => P(20.4f, 0, 8.0f);

        static readonly string[] PerformerBodies = { "Casual2_Female", "Casual3_Female", "Suit_Female", "Casual2_Female", "Casual3_Female" };

        void Lounge()
        {
            var wall = Shapes.Mat(Shapes.Hex("#3A0F1C"), 0.3f);
            var gold = Shapes.Mat(Shapes.Hex("#C9A227"), 0.9f);
            var black = Shapes.Mat(Shapes.Hex("#121014"), 0.5f);
            var velvet = Shapes.Mat(Shapes.Hex("#6E1426"), 0.15f);
            StageEdge = new Material(Shapes.Glow(Shapes.Hex("#FF6FAE")));

            Shapes.Box(root, P(W / 2, -0.26f, D / 2), V(W + 1.2f, 0.5f, D + 1.2f), Shapes.Mat(Shapes.Hex("#140E12"), 0.3f), "Slab");
            Look.Ground(root, new Rect(O.x, O.z, W, D), 0.0f, Look.Wood("#3B2418", 1), "Floor");
            Look.Ground(root, new Rect(O.x + 6.5f, O.z + 2.0f, 11, 9), 0.006f, Look.Carpet("#4A1424"), "Carpet");
            Shapes.Box(root, P(-0.15f, 1.9f, D / 2), V(0.3f, 3.8f, D + 0.3f), wall, "Left wall");
            Shapes.Box(root, P(W + 0.15f, 1.9f, D / 2), V(0.3f, 3.8f, D + 0.3f), wall, "Right wall");
            Shapes.Box(root, P(W / 2, 1.9f, D + 0.15f), V(W + 0.6f, 3.8f, 0.3f), wall, "Back wall");
            Shapes.Box(root, P(W / 2, 0.15f, -0.1f), V(W + 0.6f, 0.3f, 0.2f), black, "Front curb");
            foreach (var x in new[] { 0.02f, W - 0.02f }) Shapes.Box(root, P(x, 3.6f, D / 2), V(0.06f, 0.08f, D), gold, "Crown");
            Shapes.Box(root, P(W / 2, 3.6f, D - 0.02f), V(W, 0.08f, 0.06f), gold, "Crown");
            foreach (var x in new[] { 0.02f, W - 0.02f }) Shapes.Box(root, P(x, 1.0f, D / 2), V(0.05f, 0.05f, D), gold, "Chair rail");

            var door = Group("Exit door", V(0.05f, 0, 2.2f));
            Shapes.Box(door.transform, V(0, 1.1f, 0), V(0.08f, 2.2f, 1.2f), Look.Wood("#2A1A12", 1), "Door");
            Shapes.Box(door.transform, V(0.02f, 2.3f, 0), V(0.1f, 0.12f, 1.4f), gold, "Frame");
            Shapes.RoundedBox(door.transform, V(0.08f, 2.62f, 0), V(0.04f, 0.2f, 0.6f), Shapes.Glow(Shapes.Hex("#3DDC97")), "Exit sign", false, 0.02f);
            Exit = MakeThing(door, "exit", "Way out", V(1.1f, 0, 2.2f), 270);

            LoungeStage(gold, black);
            LoungeBarArea(gold, black);
            LoungeBooths(gold, velvet);
            LoungeTables(gold);

            // Gold chandeliers with warm light.
            foreach (var p in new[] { V(5, 3.2f, 8), V(12, 3.3f, 4.5f), V(19, 3.2f, 8) })
            {
                Shapes.Cylinder(root, O + p + Vector3.up * 0.35f, V(0.02f, 0.3f, 0.02f), gold, "Chain");
                Shapes.Cylinder(root, O + p, V(0.9f, 0.05f, 0.9f), gold, "Ring");
                for (int i = 0; i < 8; i++)
                {
                    var a = i * Mathf.PI / 4;
                    Shapes.Ball(root, O + p + new Vector3(Mathf.Cos(a) * 0.42f, 0.1f, Mathf.Sin(a) * 0.42f), 0.1f, Shapes.Glow(Shapes.Hex("#FFE2A8")), "Candle");
                }
                var l = new GameObject("Chandelier").AddComponent<Light>();
                l.transform.SetParent(root, false); l.transform.position = O + p - Vector3.up * 0.3f;
                l.type = LightType.Point; l.range = 8; l.intensity = 0.9f; l.color = Shapes.Hex("#FFC98A"); l.shadows = LightShadows.None;
            }
            LoungeCrowd = new GameObject("Lounge crowd").transform;
            LoungeCrowd.SetParent(root, false);
            LoungePeople();
        }

        void LoungeStage(Material gold, Material black)
        {
            var top = Shapes.Mat(Shapes.Hex("#1B1418"), 0.85f);
            // Main stage across the back, a runway out to a round end with a brass pole.
            Shapes.Box(root, P(12, 0.25f, 13.3f), V(9, 0.5f, 4.6f), top, "Stage");
            Shapes.Box(root, P(12, 0.25f, 9.0f), V(2.0f, 0.5f, 4.2f), top, "Runway");
            Shapes.Cylinder(root, P(12, 0.25f, 6.9f), V(2.8f, 0.25f, 2.8f), top, "Runway end");
            Shapes.Box(root, P(12, 0.03f, 11.0f), V(9.1f, 0.06f, 0.06f), StageEdge, "Edge");
            foreach (var x in new[] { 11.0f, 13.0f }) Shapes.Box(root, P(x, 0.03f, 9.0f), V(0.06f, 0.06f, 4.2f), StageEdge, "Edge");
            Shapes.Cylinder(root, P(12, 0.02f, 6.9f), V(2.9f, 0.02f, 2.9f), StageEdge, "Edge ring");
            Shapes.Cylinder(root, P(12, 2.1f, 6.9f), V(0.07f, 1.6f, 0.07f), gold, "Pole");
            Block(V(12, 0, 13.3f), 0, V(9, 1, 4.6f));
            Block(V(12, 0, 8.9f), 0, V(2.1f, 1, 4.4f));
            Block(V(12, 0, 6.9f), 0, V(2.8f, 1, 2.8f));
            // Mirror wall with gold frame and curtains at the sides.
            Shapes.Box(root, P(12, 2.0f, D - 0.05f), V(8.6f, 3.0f, 0.04f), Shapes.Mat(Shapes.Hex("#B8C2D6"), 1f), "Mirror");
            Shapes.Box(root, P(12, 3.55f, D - 0.07f), V(9.0f, 0.12f, 0.08f), gold, "Frame");
            foreach (var x in new[] { 7.3f, 16.7f })
                Shapes.Box(root, P(x, 1.9f, D - 0.25f), V(0.9f, 3.7f, 0.25f), Shapes.Mat(Shapes.Hex("#7A1530"), 0.15f), "Curtain");
            Town.Sign(P(12, 3.2f, D - 0.1f), 180, "THE GILDED LOUNGE", "#2A0E18", 4.4f, 0.55f, root);
            // Stage lights from the front truss.
            Shapes.Box(root, P(12, 3.7f, 5.0f), V(10, 0.15f, 0.15f), black, "Truss");
            string[] tint = { "#FF6FAE", "#FFC27A", "#B57BFF", "#FFC27A" };
            int i = 0;
            foreach (var x in new[] { 8.5f, 10.8f, 13.2f, 15.5f })
            {
                Shapes.Box(root, P(x, 3.6f, 5.0f), V(0.3f, 0.3f, 0.3f), black, "Can light");
                var l = new GameObject("Stage light").AddComponent<Light>();
                l.transform.SetParent(root, false); l.transform.position = P(x, 3.5f, 5.0f);
                l.type = LightType.Spot; l.spotAngle = 40; l.range = 12; l.intensity = 3.0f; l.color = Shapes.Hex(tint[i++]); l.shadows = LightShadows.None;
                l.transform.rotation = Quaternion.LookRotation(P(12, 0.6f, 10.5f) - l.transform.position);
                StageLights.Add(l);
            }
            // Seats along the runway, facing it.
            for (int k = 0; k < 3; k++)
            {
                float z = 7.8f + k * 1.3f;
                Put(new[] { "chairCushion", "chairModernCushion", "chair" }, V(9.9f, 0, z), 90, V(0.55f, 0.9f, 0.55f));
                Put(new[] { "chairCushion", "chairModernCushion", "chair" }, V(14.1f, 0, z), 270, V(0.55f, 0.9f, 0.55f));
            }
            Shapes.Box(root, P(10.75f, 0.56f, 9.1f), V(0.25f, 0.04f, 4.0f), gold, "Rail");
            Shapes.Box(root, P(13.25f, 0.56f, 9.1f), V(0.25f, 0.04f, 4.0f), gold, "Rail");
            var seat = Group("Stage seat", V(9.9f, 0, 9.1f));
            var box = seat.AddComponent<BoxCollider>(); box.center = V(0, 0.45f, 0); box.size = V(0.7f, 0.9f, 0.7f);
            StageSeat = MakeThing(seat, "stageseat", "Seat by the stage", V(9.0f, 0, 9.1f), 90);
            StageSeat.Seat = P(9.9f, 0, 9.1f); StageSeat.SeatYaw = 90; StageSeat.SeatHeight = 0.45f;
            // The MC's booth in the back left corner.
            Shapes.Box(root, P(3.6f, 0.55f, 14.2f), V(2.2f, 1.1f, 0.8f), black, "MC booth");
            Shapes.Box(root, P(3.6f, 0.55f, 13.79f), V(2.0f, 0.7f, 0.02f), StageEdge, "MC glow");
            Block(V(3.6f, 0, 14.2f), 0, V(2.2f, 1, 0.8f));
        }

        void LoungeBarArea(Material gold, Material black)
        {
            Shapes.Box(root, P(0.3f, 1.7f, 8.5f), V(0.4f, 2.6f, 6.6f), Look.Wood("#2A1A12", 1), "Back bar");
            Shapes.Box(root, P(0.52f, 1.75f, 8.5f), V(0.04f, 2.2f, 6.2f), Shapes.Glow(Shapes.Hex("#FFB35C")), "Back glow");
            string[] glass = { "#C9A227", "#8E1B2E", "#E8E1D5", "#3E9E5C", "#B5523B" };
            int g = 0;
            foreach (var y in new[] { 1.0f, 1.7f })
                for (float z = 5.6f; z < 11.4f; z += 0.45f)
                {
                    var c = Shapes.Hex(glass[g++ % glass.Length]);
                    Shapes.Cylinder(root, P(0.64f, y + 0.14f, z), V(0.09f, 0.14f, 0.09f), Shapes.Mat(c, 0.95f), "Bottle");
                }
            Shapes.Box(root, P(2.8f, 0.52f, 8.5f), V(0.8f, 1.04f, 6.4f), Look.Wood("#3B2418", 1), "Bar");
            Shapes.Box(root, P(2.8f, 1.08f, 8.5f), V(1.05f, 0.08f, 6.7f), Shapes.Mat(Shapes.Hex("#1B1418"), 0.9f), "Bar top");
            Shapes.Box(root, P(3.22f, 0.2f, 8.5f), V(0.03f, 0.04f, 6.4f), gold, "Foot rail");
            Block(V(2.8f, 0, 8.5f), 0, V(1.0f, 1, 6.7f));
            Block(V(1.2f, 0, 8.5f), 0, V(2.0f, 1, 6.8f));
            for (float z = 6.2f; z < 11.2f; z += 1.2f) Put(new[] { "stoolBar", "stoolBarSquare" }, V(3.65f, 0, z), 90, V(0.45f, 0.78f, 0.45f));
            var bar = Group("Bar thing", V(2.8f, 0, 8.5f));
            var box = bar.AddComponent<BoxCollider>(); box.center = V(0, 0.7f, 0); box.size = V(1.1f, 1.4f, 6.7f);
            LoungeBar = MakeThing(bar, "bar", "The bar", V(4.1f, 0, 5.4f), 270);
        }

        void LoungeBooths(Material gold, Material velvet)
        {
            foreach (var z in new[] { 4.0f, 8.0f, 12.0f })
            {
                Put(new[] { "loungeSofa", "loungeSofaLong", "loungeDesignSofa" }, V(23.2f, 0, z), 270, V(1.0f, 0.85f, 2.2f));
                Put(new[] { "tableCoffee", "tableCoffeeGlass" }, V(21.6f, 0, z), 90, V(0.6f, 0.42f, 1.0f));
                Shapes.Cylinder(root, P(21.6f, 0.5f, z + 0.2f), V(0.05f, 0.07f, 0.05f), Shapes.Mat(Shapes.Hex("#FFC86B"), 0.95f), "Glass");
                // Curtains between booths.
                foreach (var dz in new[] { -1.7f, 1.7f })
                    Shapes.Box(root, P(22.4f, 1.6f, z + dz), V(3.0f, 3.2f, 0.12f), velvet, "Curtain");
                Shapes.Box(root, P(22.4f, 3.25f, z), V(3.1f, 0.08f, 3.5f), gold, "Rod");
                var l = new GameObject("Booth light").AddComponent<Light>();
                l.transform.SetParent(root, false); l.transform.position = P(22.4f, 2.4f, z);
                l.type = LightType.Point; l.range = 3.2f; l.intensity = 0.9f; l.color = Shapes.Hex("#FF8FB8"); l.shadows = LightShadows.None;
            }
            foreach (var z in new[] { 2.3f, 5.7f, 6.3f, 9.7f, 10.3f, 13.7f })
                for (float x = 21f; x < 24f; x += 0.9f) Grid.Block(HouseGrid.ToCell(P(x, 0, z)));
            Town.Sign(P(W - 0.05f, 3.2f, 8.0f), 270, "VIP", "#C9A227", 1.4f, 0.45f, root);
            var b = Group("VIP booth", V(23.2f, 0, 8.0f));
            var box = b.AddComponent<BoxCollider>(); box.center = V(0, 0.5f, 0); box.size = V(1.1f, 1.0f, 2.2f);
            Booth = MakeThing(b, "booth", "VIP booth", V(22.4f, 0, 8.6f), 90);
            Booth.Seat = P(23.0f, 0, 8.0f); Booth.SeatYaw = 270; Booth.SeatHeight = 0.42f;
            var of = Group("Office door", V(W - 2.4f, 0, D - 0.06f));
            Shapes.Box(of.transform, V(0, 1.05f, 0), V(1.0f, 2.1f, 0.08f), Look.Wood("#2A1A12", 1), "Door");
            Town.Sign(of.transform.position + V(0, 2.35f, -0.08f), 180, "PRIVATE", "#2A0E18", 0.9f, 0.22f, root);
            LoungeOffice = MakeThing(of, "office", "Office", V(W - 2.4f, 0, D - 1.1f), 0);
        }

        void LoungeTables(Material gold)
        {
            foreach (var (x, z) in new[] { (7.6f, 4.2f), (16.4f, 4.2f), (7.4f, 10.6f), (16.6f, 10.6f) })
            {
                Shapes.Cylinder(root, P(x, 0.36f, z), V(0.07f, 0.36f, 0.07f), gold, "Table post");
                Shapes.Cylinder(root, P(x, 0.73f, z), V(0.8f, 0.03f, 0.8f), Shapes.Mat(Shapes.Hex("#1B1418"), 0.9f), "Table top");
                Shapes.Ball(root, P(x, 0.82f, z), 0.12f, Shapes.Glow(Shapes.Hex("#FFC27A")), "Candle");
                Put(new[] { "loungeChair", "chairCushion" }, V(x - 0.85f, 0, z), 90, V(0.8f, 0.8f, 0.8f));
                Put(new[] { "loungeChair", "chairCushion" }, V(x + 0.85f, 0, z), 270, V(0.8f, 0.8f, 0.8f));
                Block(V(x, 0, z), 0, V(0.8f, 1, 0.8f));
            }
        }

        void LoungePeople()
        {
            var rng = new System.Random(77);
            Avatar Guest(int k, Vector3 local, float yaw, float seat)
            {
                var r = new System.Random(k * 6151 + 5);
                string body = new[] { "Suit_Male", "Casual_Male", "Casual3_Male", "Casual_Bald", "Suit_Male", "Casual2_Male", "Suit_Female" }[r.Next(7)];
                var a = Avatar.Spawn(LoungeCrowd, body, r.Next(6), r.Next(8), new[] { 1, 0, 11, 3, 7 }[r.Next(5)], r.Next(8), "Guest " + k);
                a.transform.position = O + local + Vector3.up * (seat + Sim.SitLift);
                a.transform.rotation = Quaternion.Euler(0, yaw, 0);
                a.Freeze("sitdown");
                return a;
            }
            int n = 0;
            // Stage-side seats (one left free for you), lounge tables, the bar and two booths.
            for (int k = 0; k < 3; k++)
            {
                float z = 7.8f + k * 1.3f;
                if (k != 1) Drink(Seated(Guest(n++, V(9.9f, 0, z), 90, 0.45f), k % 2 == 0));
                Drink(Seated(Guest(n++, V(14.1f, 0, z), 270, 0.45f), k % 2 == 1));
            }
            foreach (var (x, z) in new[] { (7.6f, 4.2f), (16.4f, 4.2f), (16.6f, 10.6f) })
            {
                var a = Guest(n++, V(x - 0.85f, 0, z), 90, 0.42f); var b = Guest(n++, V(x + 0.85f, 0, z), 270, 0.42f);
                Drink(Seated(a, true)); Seated(b, false);
                a.LookAt = b.transform.position + Vector3.up * 1.2f; b.LookAt = a.transform.position + Vector3.up * 1.2f;
            }
            for (float z = 6.2f; z < 11.2f; z += 2.4f) Drink(Seated(Guest(n++, V(3.65f, 0, z), 270, 0.72f), true));
            foreach (var z in new[] { 4.0f, 12.0f }) Drink(Seated(Guest(n++, V(23.0f, 0, z - 0.5f), 270, 0.42f), false), "#FFE27A");

            // Performers: three on stage, two working the room. All dressed.
            var stage = new[] { P(12, 0.5f, 7.0f), P(9.6f, 0.5f, 13.0f), P(14.4f, 0.5f, 13.0f) };
            string[] tops = { "#C9A227", "#E05A8A", "#E8E4DC", "#8E6CDE", "#111111" };
            for (int i = 0; i < 5; i++)
            {
                var a = Avatar.Spawn(i < 3 ? root : LoungeCrowd, PerformerBodies[i], rng.Next(6), rng.Next(8), new[] { 5, 7, 0, 6, 1 }[i], new[] { 7, 5, 0, 1, 1 }[i], "Performer " + i);
                var home = i < 3 ? stage[i] : P(i == 3 ? 8.6f : 15.4f, 0, i == 3 ? 6.4f : 6.4f);
                a.transform.position = home;
                a.transform.rotation = Quaternion.Euler(0, 180 + (i == 1 ? 25 : i == 2 ? -25 : 0), 0);
                a.Play("idle");
                var g = a.gameObject.AddComponent<Groove>();
                g.Now = Groove.Mode.Dance; g.Style = new[] { 1, 3, 3, 1, 3 }[i]; g.Energy = 0.7f;
                g.Face = home + Vector3.back * 3;
                if (i >= 3)
                {
                    var w = a.gameObject.AddComponent<ClubWalker>();
                    w.Spots = new List<Vector3> { P(8.6f, 0, 6.4f), P(15.4f, 0, 6.4f), P(12, 0, 3.0f), P(19.6f, 0, 5.8f), P(5.6f, 0, 7.6f) };
                    w.DanceAt = new List<bool> { true, true, true, false, false };
                }
                Performers.Add(a);
                PerformerHome.Add(home);
            }
            var tender = Avatar.Spawn(LoungeCrowd, "Casual2_Male", 1, 1, 1, 1, "Bartender");
            tender.transform.position = P(1.5f, 0, 7.5f); tender.transform.rotation = Quaternion.Euler(0, 90, 0);
            tender.gameObject.AddComponent<Groove>().Now = Groove.Mode.Chat;
            var mc = Avatar.Spawn(LoungeCrowd, "Suit_Male", 3, 0, 1, 1, "MC Ray");
            mc.transform.position = P(3.6f, 0, 14.9f); mc.transform.rotation = Quaternion.Euler(0, 180, 0);
            mc.gameObject.AddComponent<Groove>().Now = Groove.Mode.Dj;
            var viv = Avatar.Spawn(root, "Suit_Female", 2, 3, 1, 0, "Vivian");
            viv.transform.position = P(W - 3.6f, 0, D - 1.2f); viv.transform.rotation = Quaternion.Euler(0, 200, 0);
            viv.Play("idle");
            var vc = viv.gameObject.AddComponent<CapsuleCollider>(); vc.center = V(0, 0.8f, 0); vc.height = 1.6f; vc.radius = 0.35f;
            Vivian = MakeThing(viv.gameObject, "vivian", "Vivian (manager)", V(W - 3.6f, 0, D - 2.4f), 0);
            Grid.Block(HouseGrid.ToCell(P(W - 3.6f, 0, D - 1.2f)));
        }

        Avatar Seated(Avatar a, bool sip)
        {
            var g = a.gameObject.AddComponent<Groove>();
            g.Now = sip ? Groove.Mode.Sip : Groove.Mode.Chat;
            return a;
        }

        static Avatar Drink(Avatar a) { Drink(a, "#FFC86B"); return a; }
    }
}

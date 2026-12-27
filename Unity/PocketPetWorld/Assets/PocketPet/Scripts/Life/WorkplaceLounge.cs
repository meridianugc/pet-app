using System.Collections;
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

        IEnumerator LoungeSteps()
        {
            var gold = Shapes.Mat(Shapes.Hex("#C9A227"), 0.9f);
            var black = Shapes.Mat(Shapes.Hex("#121014"), 0.5f);
            var velvet = Shapes.Mat(Shapes.Hex("#6E1426"), 0.15f);
            StageEdge = new Material(Shapes.Glow(Shapes.Hex("#FF6FAE")));

            Enclose(new Town.RoomLook
            {
                Floor = "planks", FloorHex = "#4E3222", Wall = "weave", WallHex = "#64192C", Back = "boards", BackHex = "#3E2418", Dado = "panel", DadoHex = "#33201A", DadoH = 1.1f, Trim = "#A8813E", Frame = "#1F1512",
                Ceil = "beams", CeilHex = "#4A2A2A", H = 4.3f, Lamp = "none", View = null, Power = 0, Decor = Furnish("#3E2418", "#33201A", "#FF6FAE", "#3A2E36", "#7A1F34", "#B8924A", false, 0)
            }, 0, W, Doorway(2, 2.2f), Doorway(0, W - 2.4f));
            yield return null;
            Look.Ground(root, new Rect(O.x + 6.5f, O.z + 2.0f, 11, 9), 0.006f, Look.Carpet("#4A1424"), "Carpet");

            yield return null;
            var door = Group("Exit door", V(0.05f, 0, 2.2f));
            Town.Fit.Door(door.transform, V(-0.05f, 0, 0), 270, "#2A1A12", false, "EXIT", "#1F9D5C"); Rug(V(1.5f, 0.012f, 2.2f), V(1.4f, 0.01f, 1.8f), "#7A1F34");
            yield return null;
            Exit = MakeThing(door, "exit", "Way out", V(1.1f, 0, 2.2f), 270);

            LoungeStage(gold, black);
            yield return null;
            LoungeBarArea(gold, black);
            yield return null;
            LoungeBooths(gold, velvet);
            yield return null;
            LoungeTables(gold);

            yield return null;
            // Gold chandeliers with warm light.
            foreach (var p in new[] { V(5, 3.2f, 8), V(12, 3.3f, 4.5f), V(19, 3.2f, 8) })
            {
                yield return null;
                Put(new[] { "chandelier" }, p, 0, V(1.3f, Skin.H - 0.2f - p.y, 1.3f), false);
                var l = new GameObject("Chandelier").AddComponent<Light>();
                l.transform.SetParent(root, false); l.transform.position = O + p - Vector3.up * 0.3f;
                l.type = LightType.Point; l.range = 8; l.intensity = 0.9f; l.color = Shapes.Hex("#FFC98A"); l.shadows = LightShadows.None;
            }
            yield return null;
            LoungeCrowd = new GameObject("Lounge crowd").transform;
            LoungeCrowd.SetParent(root, false);
            for (var part = LoungePeopleSteps(); part.MoveNext();) yield return null;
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
            Shapes.Box(root, P(12, 2.0f, D - 0.05f), V(8.6f, 3.0f, 0.04f), Shapes.Mat(Shapes.Hex("#2E1B26"), 0.6f), "Mirror back");
            var bulb = Shapes.Glow(Shapes.Hex("#FFD9A0")); string[] smoke = { "#5B4450", "#4B3844", "#6A505C" };
            var wall = new Kit { Chart = true };
            for (int c = 0; c < 8; c++) for (int r = 0; r < 3; r++) wall.Box(Shapes.Mat(Shapes.Hex(smoke[(c * 2 + r) % 3]), 0.92f), P(12 - 3.76f + c * 1.075f, 1.0f + r * 1.0f, D - 0.08f), V(1.03f, 0.95f, 0.03f));
            for (int c = 0; c <= 8; c++) wall.Box(gold, P(12 - 4.3f + c * 1.075f, 2.0f, D - 0.09f), V(0.035f, 3.0f, 0.05f));
            for (int c = 0; c < 22; c++) wall.Box(bulb, P(12 - 4.2f + c * 0.4f, 3.55f, D - 0.13f), V(0.07f, 0.07f, 0.05f));
            wall.Build(root, "Mirror wall", false, true);
            Shapes.Box(root, P(12, 3.55f, D - 0.07f), V(9.0f, 0.12f, 0.08f), gold, "Frame");
            foreach (var x in new[] { 7.3f, 16.7f })
                Put(new[] { "drape" }, V(x, 0, D - 0.25f), 180, V(1.0f, 3.7f, 0.2f), false);
            Town.Sign(P(12, 3.2f, D - 0.2f), 180, "THE GILDED LOUNGE", "#2A0E18", 4.4f, 0.55f, root);
            // Stage lights from the front truss.
            Put(new[] { "boxTruss" }, V(12, 3.62f, 5.0f), 0, V(10.0f, 0.26f, 0.26f), false);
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
            Put(new[] { "backBar" }, V(0.35f, 0, 8.5f), 90, V(6.4f, 2.9f, 0.66f), false);
            Put(new[] { "longBar" }, V(2.8f, 0, 8.5f), 90, V(6.5f, 1.12f, 0.8f), false);
            Block(V(2.8f, 0, 8.5f), 0, V(1.0f, 1, 6.7f));
            Block(V(0.4f, 0, 8.5f), 0, V(0.8f, 1, 6.8f));   // the bottle wall; you can walk along behind the bar
            for (float z = 6.2f; z < 11.2f; z += 1.2f) Put(new[] { "stoolBar", "stoolBarSquare" }, V(3.65f, 0, z), 90, V(0.45f, 0.78f, 0.45f));
            var bar = Group("Bar thing", V(2.8f, 0, 8.5f));
            var box = bar.AddComponent<BoxCollider>(); box.center = V(0, 0.7f, 0); box.size = V(1.1f, 1.4f, 6.7f);
            LoungeBar = MakeThing(bar, "bar", "The bar", V(4.1f, 0, 5.4f), 270);
        }

        void LoungeBooths(Material gold, Material velvet)
        {
            Town.Fit.Look.Accent = "#7A1530";
            foreach (var z in new[] { 4.0f, 8.0f, 12.0f })
            {
                Put(new[] { "loungeSofa", "loungeSofaLong", "loungeDesignSofa" }, V(23.2f, 0, z), 270, V(1.0f, 0.85f, 2.2f));
                Put(new[] { "tableCoffee", "tableCoffeeGlass" }, V(21.6f, 0, z), 90, V(0.6f, 0.42f, 1.0f));
                Put(new[] { "bottleService" }, V(21.6f, 0.42f, z), 0, V(0.42f, 0.5f, 0.5f), false);
                // Curtains between booths.
                foreach (var dz in new[] { -1.7f, 1.7f }) Put(new[] { "drape" }, V(22.5f, 0, z + dz), 0, V(2.8f, 3.1f, 0.2f), false);
                Tint(Put(new[] { "drape" }, V(20.9f, 0, z + 1.45f), 270, V(0.7f, 3.1f, 0.2f), false), Shapes.Hex("#6E1426"));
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
            Booth.Seat = P(22.65f, 0, 8.0f); Booth.SeatYaw = 270; Booth.SeatHeight = 0.26f;
            var of = Group("Office door", V(W - 2.4f, 0, D - 0.06f));
            Town.Fit.Door(of.transform, V(0, 0, 0.06f), 0, "#2A1A12", false, "PRIVATE", "#8A6A24");
            LoungeOffice = MakeThing(of, "office", "Office", V(W - 2.4f, 0, D - 1.1f), 0);
        }

        void LoungeTables(Material gold)
        {
            foreach (var (x, z) in new[] { (7.6f, 4.2f), (16.4f, 4.2f), (7.4f, 10.6f), (16.6f, 10.6f) })
            {
                Put(new[] { "tableRound" }, V(x, 0, z), 0, V(0.8f, 0.74f, 0.8f), false); Put(new[] { "candles" }, V(x, 0.75f, z), 0, V(0.24f, 0.16f, 0.14f), false);
                Put(new[] { "loungeChair", "chairCushion" }, V(x - 0.85f, 0, z), 90, V(0.8f, 0.8f, 0.8f));
                Put(new[] { "loungeChair", "chairCushion" }, V(x + 0.85f, 0, z), 270, V(0.8f, 0.8f, 0.8f));
                Block(V(x, 0, z), 0, V(0.8f, 1, 0.8f));
            }
        }

        IEnumerator LoungePeopleSteps()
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
            yield return null;
            int n = 0;
            // Stage-side seats (one left free for you), lounge tables, the bar and two booths.
            for (int k = 0; k < 3; k++)
            {
                yield return null;
                float z = 7.8f + k * 1.3f;
                if (k != 1) Drink(Seated(Guest(n++, V(9.9f, 0, z), 90, 0.45f), k % 2 == 0));
                Drink(Seated(Guest(n++, V(14.1f, 0, z), 270, 0.45f), k % 2 == 1));
            }
            yield return null;
            foreach (var (x, z) in new[] { (7.6f, 4.2f), (16.4f, 4.2f), (16.6f, 10.6f) })
            {
                yield return null;
                var a = Guest(n++, V(x - 0.85f, 0, z), 90, 0.42f); var b = Guest(n++, V(x + 0.85f, 0, z), 270, 0.42f);
                Drink(Seated(a, true)); Seated(b, false);
                a.LookAt = b.transform.position + Vector3.up * 1.2f; b.LookAt = a.transform.position + Vector3.up * 1.2f;
            }
            yield return null;
            for (float z = 6.2f; z < 11.2f; z += 2.4f) Drink(Seated(Guest(n++, V(3.65f, 0, z), 270, 0.72f), true));
            yield return null;
            foreach (var z in new[] { 4.0f, 12.0f }) Drink(Seated(Guest(n++, V(22.65f, 0, z), 270, 0.26f), false), "#FFE27A");

            yield return null;
            // Performers: three on stage, two working the room. All dressed.
            var stage = new[] { P(12, 0.5f, 7.0f), P(9.6f, 0.5f, 13.0f), P(14.4f, 0.5f, 13.0f) };
            string[] tops = { "#C9A227", "#E05A8A", "#E8E4DC", "#8E6CDE", "#111111" };
            for (int i = 0; i < 5; i++)
            {
                yield return null;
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
            yield return null;
            var tender = Avatar.Spawn(LoungeCrowd, "Casual2_Male", 1, 1, 1, 1, "Bartender");
            yield return null;
            tender.transform.position = P(1.5f, 0, 7.5f); tender.transform.rotation = Quaternion.Euler(0, 90, 0);
            tender.gameObject.AddComponent<Groove>().Now = Groove.Mode.Chat;
            var mc = Avatar.Spawn(LoungeCrowd, "Suit_Male", 3, 0, 1, 1, "MC Ray");
            yield return null;
            mc.transform.position = P(3.6f, 0, 14.9f); mc.transform.rotation = Quaternion.Euler(0, 180, 0);
            mc.gameObject.AddComponent<Groove>().Now = Groove.Mode.Dj;
            var viv = Avatar.Spawn(root, "Suit_Female", 2, 3, 1, 0, "Vivian");
            yield return null;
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

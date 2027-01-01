using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Eastgate International, the inside. You walk in from the curb with no loading: each room's furniture and people go up
    /// as you come near and are put away when you've gone (AirInside.cs draws them). Here's also what you can do in there,
    /// the lights that follow you, and the escalators and moving walkways that carry you.
    public partial class Life
    {
        class FieldPart
        {
            public string Name; public Rect Area; public float Near; public bool Up, Down, Known; public Action<AirYard> Draw; public GameObject Root; public FolkGroup Folk; public float Took;
            public float Away(Vector3 p) { float dx = PocketPet.Num.Max(Area.xMin - p.x, p.x - Area.xMax, 0), dz = PocketPet.Num.Max(Area.yMin - p.z, p.z - Area.yMax, 0); return Mathf.Sqrt(dx * dx + dz * dz); }
        }
        readonly List<FieldPart> fieldParts = new List<FieldPart>(); AirYard.Plan fieldPlan; AirHouse fieldHouse, towerHouse; float fieldPartDue; GameObject fieldInside; readonly Dictionary<string, Thing> fieldSpots = new Dictionary<string, Thing>();
        readonly List<Light> fieldLamps = new List<Light>(); readonly List<Vector3> fieldLampAt = new List<Vector3>();
        static readonly Vector3 JackedAt = new Vector3(1609.6f, AirYard.OnJacks, 1444);
        static readonly Vector3 TowerFoot = new Vector3(1600, 0, 1046); const float TowerHigh = 30, TowerR = 5.4f;
        bool InField => fieldHouse != null && You != null && AirHouse.At(You.transform.position) != null;

        void ClearFieldIn()
        {
            foreach (var p in fieldParts) if (p.Folk != null) DropFolk(p.Folk); fieldParts.Clear(); fieldSpots.Clear(); if (fieldHouse != null) AirHouse.All.Remove(fieldHouse); if (towerHouse != null) AirHouse.All.Remove(towerHouse); fieldHouse = towerHouse = null; fieldPlan = null; fieldInside = null; foreach (var l in fieldLamps) if (l != null) Destroy(l.gameObject); fieldLamps.Clear(); fieldLampAt.Clear();
        }

        /// The rooms of the big terminal, the pier and the tower, and where they are. Nothing's drawn yet.
        void PlanFieldIn(Transform root, AirYard.Plan p, AirHouse house, AirHouse tower)
        {
            fieldPlan = p; fieldHouse = house; towerHouse = tower; AirHouse.All.Add(house); AirHouse.All.Add(tower); fieldInside = new GameObject("Inside"); fieldInside.transform.SetParent(root, false);
            float D = p.Door, core = p.Core, n = p.Z1; void Part(string name, float x0, float z0, float x1, float z1, float near, Action<AirYard> draw, bool up = false, bool down = false) => fieldParts.Add(new FieldPart { Name = name, Area = Rect.MinMaxRect(x0, z0, x1, z1), Near = near, Draw = draw, Up = up, Down = down });
            Part("Check-in", p.X0, p.Z0, p.X1, core, 90, y => y.InHall(p)); Part("Security", D - 26, core, p.Hq, n, 52, y => y.InSecurity(p), true); Part("Baggage claim", p.X0 + 2, core, D - 4, n, 26, y => y.InClaim(p), false, true); Part("Crew room", D + 4, core, D + 32, n, 26, y => y.InCrew(p), false, true);
            Part("Market", p.X0, core, D - 26, n, 44, y => y.InMarket(p), true); Part("Lounge", D - 26, core + 11, D - 6, n, 32, y => y.InLounge(p), true); Part("Operations", p.Hq, core, p.X1, n, 34, y => y.InOps(p), true); Part("Office", p.Hq + 18, core, p.X1, core + 9, 30, y => y.InOffice(p), true);
            for (int i = 0; i < AirYard.Shops; i++) { int s = i; float z = AirYard.ShopZ(p, i); if (z + 7 < p.PierZ1) Part("Shop " + i, p.PierX0, z - 7, p.PierX0 + 8, z + 7, 46, y => y.InShop(p, s), true); }
            for (int i = 0; i < p.Gates.Length; i++) { int g = i; Part("Gate " + (i + 1), p.PierX1 - 8, p.Gates[i] - 16, p.PierX1, p.Gates[i] + 24, 44, y => y.InGate(p, g), true); }
            Part("Tower", TowerFoot.x - 7, TowerFoot.z - 6, TowerFoot.x + 7, TowerFoot.z + 6, 40, y => y.InTower(TowerFoot, TowerHigh, TowerR, p.Hex));
            Part("Hangar 1", 1582, 1416, 1632, 1472, 70, y => y.InHangar1(1582, 1416, 1632, 1472, JackedAt, 270, AirSpec.Medium, EastgateAir.Engine, p.Hex)); Part("Hangar 2", 1582, 1484, 1632, 1540, 70, y => y.InHangar2(1582, 1484, 1632, 1540, p.Hex));
            MapleBayPart();
            // Where the lamps are: rows in the hall, down below, upstairs, and along the pier.
            for (float x = p.X0 + 8; x < p.X1; x += 11) { fieldLampAt.Add(V3(x, 6.5f, p.Z0 + 5)); fieldLampAt.Add(V3(x, 6.5f, p.Z0 + 13)); foreach (float z in new[] { core + 5, core + 16 }) { fieldLampAt.Add(V3(x, AirYard.Lift0 + 3.6f, z)); if (x < D + 32) fieldLampAt.Add(V3(x, 2.7f, z)); } } for (float z = n + 6; z < p.PierZ1; z += 11) { fieldLampAt.Add(V3(p.PierX0 + 5, AirYard.Lift0 + 2.6f, z)); fieldLampAt.Add(V3(p.PierX0 + 15, AirYard.Lift0 + 4.4f, z)); }
            foreach (float e in new[] { -4.2f, 4.2f }) fieldLampAt.Add(TowerFoot + V3(e, 3.4f, 0)); for (float y = 3; y < TowerHigh - 2; y += 6.77f) fieldLampAt.Add(TowerFoot + V3(1.2f, y, 0)); fieldLampAt.Add(TowerFoot + V3(0, TowerHigh + 3.4f, 0));
            FieldStations(p); SimStation();
        }

        /// The smaller fields: what's going on in their hangars.
        void PlanFieldSmall(Transform root, int tier)
        {
            fieldInside = new GameObject("Inside"); fieldInside.transform.SetParent(root, false); void Part(string name, float x0, float z0, float x1, float z1, bool old) => fieldParts.Add(new FieldPart { Name = name, Area = Rect.MinMaxRect(x0, z0, x1, z1), Near = 60, Draw = y => y.InStripHangar(x0, z0, x1, z1, tier == 2 ? "#1F4E8C" : "#2D6CDF", old) });
            if (tier <= 1) Part("Hangar 1", 1598, 696, 1634, 728, tier == 0); else { Part("Hangar 1", 1590, 806, 1638, 836, false); Part("Hangar 3", 1590, 872, 1638, 902, false); }
            MapleBayPart();
        }

        /// The hangar at Maple International has the same kind of insides, whatever your own field looks like.
        void MapleBayPart() { var b = PocketPet.Town.MapleBay; fieldParts.Add(new FieldPart { Name = "Maple hangar", Area = b, Near = 70, Draw = y => y.InHangar1(b.xMin, b.yMin, b.xMax, b.yMax, PocketPet.Town.MapleJacked, 270, AirSpec.Medium, Jet.MapleAir.Engine, "#C8372D") }); }

        FolkGroup summitFolk;
        /// Summit's people, somebody walking the row with a clipboard, and Walt's crew next door at Second Wind.
        void SummitPeople()
        {
            var on = PocketPet.Town.SummitOn; summitFolk = AddFolk(on, PocketPet.Town.SummitFolk); AirYard.Person P(float x, float z, float yaw, PocketPet.Gesture.Kind does, string model, int look) => new AirYard.Person { At = V3(x, 0, z), Yaw = yaw, Does = does, Model = model, Look = look };
            Stroll(summitFolk, V3(1494, 0, 1688), V3(1384, 0, 1690), "Suit_Female", 7); Stroll(summitFolk, V3(1530, 0, 1652), V3(1497, 0, 1653), "Casual_Male", 9); Stroll(summitFolk, V3(1290, 0, 1691), V3(1360, 0, 1687), "Suit_Male", 12);
            AddFolk(on, new[] { P(1113.4f, 1690.6f, 90, PocketPet.Gesture.Kind.Arms, "OldClassy_Male", 3), P(1104, 1680, 300, PocketPet.Gesture.Kind.Wipe, "Worker_Male", 5), P(1100.6f, 1703, 180, PocketPet.Gesture.Kind.Clipboard, "Worker_Female", 8), P(1455.8f, 1652.4f, 200, PocketPet.Gesture.Kind.Wipe, "Worker_Male", 11), P(1404, 1712.4f, 0, PocketPet.Gesture.Kind.Watch, "Casual2_Male", 14) });
        }

        void DrawPart(FieldPart p)
        {
            TermNow(); var clock = System.Diagnostics.Stopwatch.StartNew(); p.Root = new GameObject(p.Name); p.Root.transform.SetParent(fieldInside.transform, false); var y = FieldYard(p.Root.transform); if (!p.Known) y.House = p.Name == "Tower" ? towerHouse : fieldHouse; y.Firm = !p.Known; p.Known = true; p.Draw(y); p.Folk = AddFolk(p.Root.transform, y.People); FieldStrollers(p); Reach.Sort(p.Root.transform); p.Took = (float)clock.Elapsed.TotalMilliseconds;
        }

        /// Everything up at once and staying up: for the wall scan, which looks at all of it from far off.
        bool fieldPartsAll; void AllFieldParts() { fieldPartsAll = true; foreach (var p in fieldParts) if (p.Root == null) DrawPart(p); }

        void DropPart(FieldPart p) { DropFolk(p.Folk); p.Folk = null; FreePlane(p.Root.transform); p.Root = null; }

        /// People on their way somewhere.
        void FieldStrollers(FieldPart p)
        {
            var f = fieldPlan; if (f == null) return; float y = AirYard.Lift0, w = AirYard.WalkX(f), d = f.Door, c = f.Core; if (p.Name == "Check-in") { Stroll(p.Folk, V3(d + 1.2f, 0, f.Z0 + 2.6f), V3(d + 1.2f, 0, c - 10), "Suit_Male", 3); Stroll(p.Folk, V3(d - 30, 0, c - 6.6f), V3(d - 7, 0, c - 6.6f), "Casual_Female", 5); Stroll(p.Folk, V3(d + 36, 0, c - 6.6f), V3(d + 9, 0, c - 6.6f), "Casual2_Male", 8); }
            if (p.Name == "Security") Stroll(p.Folk, V3(d + 1, y, c + 4), V3(d + 1, y, c + 13), "Casual3_Female", 4); if (p.Name == "Market") Stroll(p.Folk, V3(f.X0 + 10.6f, y, c + 9), V3(f.X0 + 10.6f, y, f.Z1 - 2), "Casual_Male", 6);
            if (p.Name.StartsWith("Gate ")) { float z = p.Area.yMin + 4; int i = p.Name[5] - '1'; Stroll(p.Folk, V3(f.PierX0 + 9.4f, y, z), V3(f.PierX0 + 9.4f, y, Mathf.Min(z + 32, f.PierZ1 - 3)), i % 2 == 0 ? "Suit_Female" : "Casual2_Male", 2 + i); if (i % 2 == 1) Stroll(p.Folk, V3(w + 2.4f, y, Mathf.Min(z + 30, f.PierZ1 - 3)), V3(w + 2.4f, y, z + 6), "Casual_Female", 9 + i); }
        }

        void FieldInTick()
        {
            if (summitFolk == null && PocketPet.Town.SummitFolk != null) SummitPeople(); FolkTick(); if (fieldInside == null) return; bool here = Abroad.Here == null && !(Inside && !InField) && !InCabin; var me = InCar && MyCar != null ? MyCar.transform.position : You.gameObject.activeInHierarchy ? You.transform.position : Rig.Cam.transform.position; float feet = ParkingGarage.FootY; bool camera = !You.gameObject.activeInHierarchy && !InCar; if (camera) feet = me.y - 1.6f;
            if (!fieldPartsAll && Time.time >= fieldPartDue)
            {
                fieldPartDue = Time.time + 0.12f; FieldPart next = null; float best = 1e9f; bool gone = false; float far = InPlane || InCar && Mathf.Abs(MyCar.Speed) > 22 ? 0.6f : 1;
                foreach (var p in fieldParts)
                {
                    float d = p.Away(me), near = p.Near * far; if (p.Down && feet > 2) near = 4; else if (p.Up && feet < 2) near = Mathf.Max(18, near * 0.6f); if (!here) near = -1;
                    if (p.Root != null && !gone && d > near + 14) { DropPart(p); gone = true; } else if (p.Root == null && d < near && d < best) { best = d; next = p; }
                }
                if (next != null) DrawPart(next);
            }
            if (fieldPlan == null) return; FieldLights(me, feet, here && (InField || camera)); if (!InField || InCar || !here) return; if (You.Current == null) FieldCarry();
        }

        /// Four lamps that are always the ones nearest to you; they fade over from one spot to the next.
        void FieldLights(Vector3 me, float feet, bool on)
        {
            if (!on && fieldLamps.Count == 0) return; while (fieldLamps.Count < 4) { var l = new GameObject("Field lamp").AddComponent<Light>(); l.transform.SetParent(fieldInside.transform, false); l.type = LightType.Point; l.range = 15; l.color = new Color(1, 0.93f, 0.82f); l.intensity = 0; l.shadows = LightShadows.None; fieldLamps.Add(l); }
            float Far(Vector3 v) { float dy = v.y - feet - 2.6f; return (v.x - me.x) * (v.x - me.x) + (v.z - me.z) * (v.z - me.z) + dy * dy * 9; }
            fieldLampNear.Clear(); if (on) foreach (var v in fieldLampAt) { float d = Far(v); if (d > 26 * 26) continue; int i = fieldLampNear.Count; while (i > 0 && Far(fieldLampNear[i - 1]) > d) i--; if (i < 4) { fieldLampNear.Insert(i, v); if (fieldLampNear.Count > 4) fieldLampNear.RemoveAt(4); } }
            float full = Mathf.Lerp(5, 11, darkness), step = Time.deltaTime * 16;
            foreach (var l in fieldLamps)
            {
                int at = fieldLampNear.FindIndex(v => (v - l.transform.position).sqrMagnitude < 0.01f); if (at >= 0) { l.intensity = Mathf.MoveTowards(l.intensity, full, step); l.enabled = true; fieldLampNear.RemoveAt(at); continue; }
                l.intensity = Mathf.MoveTowards(l.intensity, 0, step * 2); if (l.intensity > 0) continue; l.enabled = false;
            }
            foreach (var l in fieldLamps) if (!l.enabled && fieldLampNear.Count > 0) { l.transform.position = fieldLampNear[0]; fieldLampNear.RemoveAt(0); l.enabled = true; }
        }
        readonly List<Vector3> fieldLampNear = new List<Vector3>();

        /// The escalators either side of the big stairs (keep right), and the walkways along the pier.
        void FieldCarry()
        {
            var p = fieldPlan; var me = You.transform.position; float push = 0, feet = ParkingGarage.FootY; float ex = me.x - p.Door;
            if (Mathf.Abs(Mathf.Abs(ex) - 3.1f) < 0.62f && me.z > p.Core - 9 && me.z < p.Core + 0.5f) push = ex > 0 ? 0.7f : -0.7f;
            else if (feet > 3 && me.z > p.Z1) { float o = me.x - AirYard.WalkX(p); if (Mathf.Abs(Mathf.Abs(o) - 0.76f) < 0.62f) foreach (float g in p.Gates) if (me.z > g + 4 && me.z < Mathf.Min(g + 36, p.PierZ1 - 6)) { push = o > 0 ? 1 : -1; break; } }
            if (push == 0) return; var to = me + V3(0, 0, push * Mathf.Min(Time.deltaTime, 0.1f)); if (!fieldHouse.Stops(me, to, feet)) You.transform.position = to;
        }

        /// In through the front doors, however you got here.
        void EnterField()
        {
            var b = E.Get("eastgate"); if (b != null) b.visit = Save.day; You.ResetAll(); You.Grid = null; ParkingGarage.FootY = 0; You.Place(V3(fieldPlan.Door, 0, fieldPlan.Z0 + 3), 0); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Focus = You.transform.position; Rig.Yaw = 0; Rig.Snap();
        }

        // ---------- What there is to do ----------

        Thing FieldSpot2(string id, string title, Vector3 stand, float face, Vector3 size, float reach = 0.9f)
        {
            var go = new GameObject(title); go.transform.SetParent(fieldInside.transform, false); var at = stand + Quaternion.Euler(0, face, 0) * Vector3.forward * reach; go.transform.SetPositionAndRotation(at, Quaternion.Euler(0, face, 0)); var box = go.AddComponent<BoxCollider>(); box.center = V3(0, size.y / 2, 0); box.size = size; box.isTrigger = true; var t = go.AddComponent<Thing>(); t.Id = id; t.Title = title; t.Stand = stand; t.Face = face; t.Seat = stand; t.SeatYaw = face; t.Touch = at + Vector3.up * 1.05f; return t;
        }

        void FieldStations(AirYard.Plan p)
        {
            float D = p.Door, c = p.Core, y = AirYard.Lift0, hq = p.Hq + 0.1f, off = p.Hq + 18.2f, x1 = p.X1 - 0.2f, lx = D - 25.9f, lz = c + 11.4f, n = p.Z1 - 0.3f; var d = Ceo.Def("eastgate"); var size = V3(1.6f, 1.6f, 0.9f);
            Thing Spot(string id, string title, float x, float h, float z, float face, params Act[] acts) { var t = FieldSpot2("field" + id, title, V3(x, h, z), face, size); foreach (var a in acts) t.Add(a); fieldSpots[id] = t; return t; }
            Thing Sit(string id, string title, float x, float h, float z, float face, float seat, params Act[] acts) { var t = Spot(id, title, x, h, z, face, acts); var f = Quaternion.Euler(0, face, 0) * Vector3.forward; t.Stand = V3(x, h, z) + f * 0.75f; t.Seat = V3(x, h, z); t.SeatHeight = h + seat; t.SeatYaw = face; return t; }
            Act Eat(string say, int cost, Need main, float gain, string prop, string line) => new Act { Name = say + " · $" + cost, Minutes = 15, Cost = cost, Main = main, Gain = gain, Prop = prop, Line = line };
            // Your own rooms.
            Spot("ceo", "Your desk", x1 - 3.3f, y, c + 5.8f, 270); Spot("ops", "The dial table", hq + 9.2f, y, c + 6.3f, 180); Spot("work", "Flight desk", hq + 7.15f, y, c + 11.8f, 270); var hank = Spot("boss", d.Boss, hq + 12.1f, y, c + 5.4f, 260);
            Spot("buy", "Check-in", D - 17.8f, 0, c - 3.7f, 0); Spot("board", "Departures", D, 0, c - 10.2f, 0);
            Sit("seat", "A chair over the ramp", lx + 7.95f, y, n - 2.4f, 15, 0.44f); DressStations(fieldSpots, hank, () => FolkNear2(hank.transform.position), d);
            // The lounge, the market and the crew's coffee.
            Spot("bar", "Sky Lounge bar", lx + 7.8f, y, lz + 2.75f, 180, Eat("Order a ginger ale", 6, Need.Fun, 60, "mug", "Lots of ice."), new Act { Name = "Order a whiskey · $18", Minutes = 15, Cost = 18, Main = Need.Fun, Gain = 90, Prop = "mug", Line = "Something old, please.", OnDone = l => l.Sip(1) });
            Spot("buffet", "Lounge buffet", lx + 13.6f, y, lz + 1.6f, 180, new Act { Name = "Help yourself", Minutes = 15, Main = Need.Hunger, Gain = 220, Prop = "plate", Line = "One of everything." }); Spot("piano", "The piano", lx + 16.4f, y, n - 3.4f, 50, new Act { Name = "Play something", Minutes = 20, Main = Need.Fun, Gain = 90, Trains = Skill.Creativity, Xp = 40, Move = "Type", Line = "This one's for the red-eye crowd." });
            Spot("burger", "First Class Burgers", p.X0 + 4.4f, y, c + 4.2f, 0, Eat("Order a First Class burger", 14, Need.Hunger, 240, "plate", "Everything on it.")); Spot("duty", "Duty free", p.X0 + 4.2f, y, n - 2.2f, 0, new Act { Name = "Buy a bottle of perfume · $85", Minutes = 5, Cost = 85, Main = Need.Fun, Gain = 200, Line = "Smells like somewhere warm." });
            Spot("crew", "Crew coffee", D + 14.4f, 0, n - 1.4f, 0, new Act { Name = "Pour a coffee", Minutes = 5, Main = Need.Energy, Gain = 260, Also = new[] { (Need.Bladder, -20f) }, Prop = "mug", Line = "Crew blend. Tastes like a tire." }); Spot("lost", "Lost bags", D - 6.3f, 0, n - 3.4f, 0, new Act { Name = "Ask about a lost bag", Minutes = 3, Main = Need.Social, Gain = 40, Move = "Talk", Line = "It's black. With wheels.", Done = "\"We have four hundred of those.\"" });
            // Along the pier.
            float S(int i) => AirYard.ShopZ(p, i); float sx = p.PierX0 + 0.3f; void Shop(int kind, string title, float x, float dz, float face, params Act[] acts) { for (int i = 0; i < AirYard.Shops; i++) if (p.Room(i) == kind && S(i) + 7 < p.PierZ1) Spot("shop" + i, title, sx + x, y, S(i) + dz, face, acts); }
            Shop(0, "Runway Coffee", 3.6f, 0, 270, Eat("Order a latte", 6, Need.Energy, 300, "mug", "Extra shot, please.")); Shop(1, "Cloud Nine Books", 3.2f, 5, 270, new Act { Name = "Read the first chapter", Minutes = 20, Main = Need.Fun, Gain = 70, Trains = Skill.Creativity, Xp = 20, Prop = "book" }); Shop(2, "Little Wings Toys", 2.2f, 1, 270, new Act { Name = "Buy a model plane · $40", Minutes = 4, Cost = 40, Main = Need.Fun, Gain = 400, Line = "It's for my nephew." }); Shop(3, "Noodle Hangar", 4.6f, 0, 270, Eat("Order dan dan noodles", 13, Need.Hunger, 240, "plate", "As hot as you make it."));
            for (int i = 0, first = 1; i < AirYard.Shops; i++) if (p.Room(i) == 4 && S(i) + 7 < p.PierZ1) { foreach (int e in new[] { -1, 1 }) Spot("wc" + (first == 1 ? "" : i + "/") + e, "Restroom", sx + 2.3f, y, S(i) + e * 2.4f, 270, new Act { Name = "Use the restroom", Minutes = 5, Main = Need.Bladder, Gain = 1200, Line = "Finally." }); first = 0; } Shop(5, "Shades", 4.6f, 0, 270, new Act { Name = "Buy aviators · $160", Minutes = 5, Cost = 160, Main = Need.Fun, Gain = 300, Line = "Do I look like a pilot?", Done = "You look exactly like a pilot." });
            Shop(8, "The Holding Pattern", 3.8f, 0, 270, new Act { Name = "Order a pint · $9", Minutes = 15, Cost = 9, Main = Need.Fun, Gain = 120, Prop = "mug", Line = "I've got time.", OnDone = l => l.Sip(1) }); Shop(9, "Pinecrest Outfitters", 3.4f, 0, 270, new Act { Name = "Try on a parka", Minutes = 6, Main = Need.Fun, Gain = 120, Line = "It's eighty degrees outside." }); Shop(10, "Before the Jets", 3.6f, 0, 270, new Act { Name = "Look at the old photos", Minutes = 10, Main = Need.Fun, Gain = 120, Done = "This was all grass once. You remember." }); Shop(11, "Quiet Room", 3.6f, 0, 270, new Act { Name = "Close your eyes for a bit", Minutes = 25, Main = Need.Energy, Gain = 160 });
            // The ones you put there yourself.
            Shop(12, "Slice of Sky", 3.9f, 0.6f, 270, Eat("Order a slice", 7, Need.Hunger, 200, "plate", "The one with everything.")); Shop(13, "Golden Hour", 3.7f, 3.1f, 270, new Act { Name = "Have one by the fire", Minutes = 20, Main = Need.Fun, Gain = 200, Also = new[] { (Need.Energy, 60f) }, Prop = "mug", Line = "I own the place. Quietly.", OnDone = l => l.Sip(1) }); Shop(14, "Sky Spa", 3.9f, -3.0f, 270, new Act { Name = "Twenty minutes on your shoulders · $75", Minutes = 20, Cost = 75, Main = Need.Energy, Gain = 420, Also = new[] { (Need.Fun, 160f) }, Line = "Lower. Lower. There." });
            Shop(15, "Petals & Stem", 3.6f, 0, 270, new Act { Name = "Buy a bunch of flowers · $35", Minutes = 5, Cost = 35, Main = Need.Social, Gain = 220, Line = "For somebody at arrivals." }); Shop(16, "Free Play", 2.1f, -1.1f, 270, new Act { Name = "Play until you lose · $5", Minutes = 15, Cost = 5, Main = Need.Fun, Gain = 320, Move = "Type", Line = "One more. This one doesn't count." });
            for (int i = 0; i < p.Gates.Length; i++) { float z = p.Z1 + 3 + Mathf.Round((p.Gates[i] + 7 - p.Z1 - 3) / 5.4f) * 5.4f + 0.7f; if (z < p.PierZ1 - 3 && p.Gate(i) != 5) Sit("gate" + i, "Gate " + (i + 1), p.PierX1 - 1.6f, y, z, 270, 0.5f, new Act { Name = "Sit and watch the planes", Minutes = 30, Main = Need.Fun, Gain = 60, Also = new[] { (Need.Energy, 30f) }, Pose = Pose.Sit, Line = "That one's ours." }); }
            Spot("tower", "The empty desk", AtcSit.x, TowerHigh + 0.45f, AtcSit.z, 100, new Act { Name = "Work the tower", Minutes = 0, Dial = true, OnDone = l => l.AtcDial(true) });
            // The two lookouts up in the tower.
            foreach (var (a, id) in new[] { (225f, "scope"), (45f, "lamp") }) { var o = Quaternion.Euler(0, a, 0) * V3(0, 0, TowerR * 0.9f - 1.35f); Spot(id, a > 100 ? "Tower binoculars" : "The light gun", TowerFoot.x + o.x, TowerHigh + 0.45f, TowerFoot.z + o.z, a, a > 100 ? new Act { Name = "Look round the field", Minutes = 5, Main = Need.Fun, Gain = 160, Line = "You can see the whole city from here." } : new Act { Name = "Flash a green light", Minutes = 2, Main = Need.Fun, Gain = 200, Move = "Point", Line = "Green means go.", Done = "Somebody out there rocked their wings." }); }
        }

        Avatar FolkNear2(Vector3 at) { Avatar best = null; float low = 9; foreach (var g in folkGroups) foreach (var f in g.All) if (f.Who != null) { float d = (f.Who.transform.position - at).sqrMagnitude; if (d < low) { low = d; best = f.Who; } } return best; }
    }
}

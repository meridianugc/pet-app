using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The inside of Hearth Kitchen, Wrench & Co., Maple Clinic or Maple Police: an 18 by 12
    /// meter room with the stations you work at, your boss and coworkers, a staff corner
    /// and the door back out to Main Street. Built away from town like the office.
    public partial class Workplace : MonoBehaviour
    {
        public float W { get; private set; } = 18;
        public float D { get; private set; } = 12;
        public string Id { get; private set; }
        public Vector3 O { get; private set; }
        public HouseGrid Grid { get; private set; }
        public readonly List<Thing> Things = new List<Thing>();
        public readonly Dictionary<string, Avatar> People = new Dictionary<string, Avatar>();
        public readonly Dictionary<string, Thing> St = new Dictionary<string, Thing>();   // stations by id
        public readonly List<Thing> Crew = new List<Thing>();
        public Thing Boss, Exit, Coffee, Snacks, Restroom;
        public Vector3 Entry => entryAt ?? O + new Vector3(1.4f, 0, 2.2f);
        public Vector3 Center => centerAt ?? O + new Vector3(W / 2, 0, D / 2 + 0.4f);
        Vector3? entryAt, centerAt;   // rooms that aren't one plain box (the hideout and its tunnel)
        public Rect Bounds => Id == "tower" ? new Rect(O.x - 2, O.z - 2, W + 4, PlateD + 4) : new Rect(O.x + 2, O.z + 1, W - 4, D - 3);
        Material windows;
        Transform root;

        /// Interiors are built far away from the drivable world: past anything the town, the beltway
        /// (z 1340) and the hills behind it (z 1560) can reach or see. At z 1400 the airport's bigger
        /// map had trees standing in the clinic.
        /// The town ends at z 2480 and its last ground at about 2620: past 2650 there are only rooms.
        public const float Lift = 3600, From = 2650;

        /// slowly: hand the room back unfinished, to be put together a piece at a time (BuildSome).
        public static Workplace Build(Transform parent, string id, Vector3 origin, bool slowly = false)
        {
            PerfLog.Did("built " + (id == "biz" ? NextBizId : id));
            var go = new GameObject("Workplace " + id);
            go.transform.SetParent(parent, false);
            var w = go.AddComponent<Workplace>();
            origin.z += Lift;   // interiors sit far north of downtown, clear of every street
            w.root = go.transform; w.Id = id; w.O = origin;
            if (id == "club") { w.W = ClubW; w.D = ClubD; }
            if (id == "lounge") { w.W = LoungeW; w.D = LoungeD; }
            if (id == "bowl") { w.W = BowlW; w.D = BowlD; }
            if (id == "biz" && NextBizRoom == "casino") { w.W = CasinoW; w.D = AceD; }
            if (id == "biz" && NextBizRoom == "bank") w.D = BankD;
            if (id == "biz" && NextBizRoom == "field") { w.W = FieldRoomSize.x; w.D = FieldRoomSize.y; }
            if (id == "gunroom") { w.W = HideTunnel + HideW; w.D = HideD; }
            if (id == "tower") { w.W = TowerW; w.D = TowerD; }
            if (id == "warehouse") { w.W = WareW; w.D = WareD; }
            if (id == "station") { w.W = StationW; w.D = StationD; }
            if (id == "residence") { w.W = ResW; w.D = ResD; }
            if (id == "gala") { w.W = GalaW; w.D = GalaD; }
            if (id == "evidence") { w.W = EvW; w.D = EvD; }
            if (id == "skyvault") { w.W = SkyW; w.D = BankD; } if (id == "siteten") { w.W = TenW; w.D = TenD; } if (id == "rodeo") { w.W = RodeoW; w.D = RodeoD; } if (id == "lodge") { w.W = LodgeW; w.D = LodgeD; }
            if (id == "hold") { w.W = HoldW; w.D = HoldD; }
            if (id == "house") { w.W = HouseW; w.D = HouseD; }
            if (id == "lockup") { w.W = LockW; w.D = LockD; }
            if (id == "prison") { w.W = PenW; w.D = PenD; }
            if (id == "army") { w.W = CampW; w.D = CampD; }
            if (id.StartsWith("deploy")) { w.W = DeployW; w.D = DeployD; }
            if (id == "karsa" || id == "pass" || id == "port" || id == "front") { w.W = KarsaW; w.D = KarsaD; }
            if (id == "drylake") { w.W = LakeW; w.D = LakeD; }
            if (id == "mine") { w.W = MineW; w.D = MineD; }
            if (id == "road") { w.W = RoadW; w.D = RoadD; }
            if (id == "climb") { w.W = ClimbW; w.D = ClimbD; }
            if (id == "saltflat") { w.W = FlatW; w.D = FlatD; }
            if (id == "ice") { w.W = IceW; w.D = IceD; }
            if (id == "aloft") { w.W = ShipW; w.D = ShipD; }
            if (id == "fleet") { w.W = FleetW; w.D = FleetD; }
            if (id == "airport") { w.W = AirHallW; w.D = AirHallD; }
            if (id == "greathall") { w.W = HallW; w.D = HallD; }
            if (id == "airhotel") { w.W = HotelW; w.D = HotelD; }
            if (id.StartsWith("concourse")) { w.W = ConW; w.D = ConD; }
            if (id == "airbridge") { w.W = BridgeW; w.D = BridgeD; }
            if (id == "airtrain") { w.W = TrainW; w.D = TrainD; }
            if (id == "citytrain") { w.W = CityW; w.D = CityD; }
            if (id == "towercab") { w.W = CabW; w.D = CabW; }
            if (id == "cabin") { w.W = CabinW; w.D = CabinD; }
            if (id.StartsWith("under")) { var size = UnderSize(id); w.W = size.x; w.D = size.y; }
            w.Grid = new HouseGrid((int)origin.x, (int)origin.z, (int)w.W, (int)w.D);
            for (int x = 0; x < w.W; x++) for (int z = 0; z < w.D; z++) w.Grid.SetFloor(new Vector2Int((int)origin.x + x, (int)origin.z + z), true);
            switch (id)
            {
                case "chef": w.steps = w.KitchenSteps(); break;
                case "mechanic": w.steps = w.GarageSteps(); break;
                case "medical": w.steps = w.ClinicSteps(); break;
                case "police": w.steps = w.StationSteps(); break;
                case "pharmacy": w.steps = w.PharmacySteps(); break;
                case "guns": w.steps = w.OutfittersSteps(); break;
                case "villa": w.steps = w.VillaInsideSteps(); break;
                case "vault": w.Vault(); break;
                case "warehouse": w.steps = w.WarehouseSteps(); break;
                case "station": w.steps = w.TunnelStationSteps(); break;
                case "residence": w.steps = w.ResidenceSteps(); break;
                case "gala": w.steps = w.GalaSteps(); break;
                case "evidence": w.steps = w.EvidenceSteps(); break;
                case "skyvault": w.steps = w.SkyVaultSteps(); break;
                case "siteten": w.steps = w.SiteTenSteps(); break;
                case "rodeo": w.steps = w.RodeoSteps(); break;
                case "lodge": w.steps = w.LodgeSteps(); break;
                case "hold": w.steps = w.HoldSteps(); break;
                case "house": w.steps = w.HouseSteps(); break;
                case "lockup": w.steps = w.LockupSteps(); break;
                case "prison": w.steps = w.PrisonSteps(); break;
                case "gunroom": w.GunRoom(); break;
                case "club": w.steps = w.ClubSteps(); break;
                case "lounge": w.steps = w.LoungeSteps(); break;
                case "cottage": w.steps = w.CottageInsideSteps(); break;
                case "bowl": w.steps = w.BowlingSteps(); break;
                case "tower": w.TowerBase(); break;
                case "army": w.Camp(); break;
                case "deploy": case "deploysnow": case "deployjungle": w.Deploy(); break;
                case "karsa": w.Karsa(); break;
                case "pass": w.Narrows(); break;
                case "port": w.PortSelka(); break;
                case "front": w.Sorvin(); break;
                case "drylake": w.DryLake(); break;
                case "mine": w.Mine(); break;
                case "road": w.Road(); break;
                case "climb": w.Climb(); break;
                case "saltflat": w.SaltFlat(); break;
                case "ice": w.UnderIce(); break;
                case "aloft": w.Equinox(); break;
                case "fleet": w.Fleet(); break;
                case "biz": w.steps = w.BizRoomSteps(); break;
                case "airport": w.Air = NextAir; w.steps = w.AbroadHallSteps(); break;
                case "greathall": w.GreatHall(); break;
                case "airhotel": w.steps = w.HotelInsideSteps(); break;
                case "concourse0": case "concourse1": case "concourse2": w.steps = w.ConcourseSteps(); break;
                case "airbridge": w.steps = w.BridgeSteps(); break;
                case "airtrain": w.steps = w.TrainSteps(); break;
                case "citytrain": w.steps = w.CitySteps(); break;
                case "towercab": w.TowerCab(); break;
                case "cabin": w.Cabin(); break;
                case var u when u.StartsWith("under"): w.steps = w.UnderSteps(); break;
            }
            // The airport's own places are always built a piece at a time by whoever asks for them.
            if (!slowly && !id.StartsWith("air") && !id.StartsWith("concourse") && id != "citytrain" && id != "greathall" && !id.StartsWith("under") || !slowly && id == "airhotel") w.FinishBuilding();
            return w;
        }

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        /// A spot in this room, for the code that sets the room up.
        public Vector3 P0(float x, float y, float z) => P(x, y, z);
        Vector3 P(float x, float y, float z) => O + new Vector3(x, y, z);

        // ---------- Helpers ----------

        GameObject Put(string[] names, Vector3 local, float facing, Vector3 size, bool block = true)
        {
            var go = Fitted(names, local, facing, size) ?? Loose(names, local, facing + 180, size);
            if (names[0] == "punchBag") go.AddComponent<BagSway>();
            if (block) Block(local, facing, size);
            return go;
        }

        /// Models from the car and food packs face +Z, so no flip.
        /// One of the cars you can drive, parked in here in this color. facing 0 looks at the back wall.
        void RoadCar(string kit, Vector3 local, float facing, string paint, float width)
        {
            var prefab = Catalog.Find(kit); if (prefab == null) { Model(new[] { "sedan", "suv" }, local, facing, V(width, 1.5f, 4.3f), false); return; }
            var h = new GameObject("Car").transform; h.SetParent(root, false); h.localPosition = O + local; h.localRotation = Quaternion.Euler(0, facing, 0);
            var m = Object.Instantiate(prefab, h, false); BlenderCar.Dress(m, Shapes.Hex(paint)); Catalog.Fit(h, m.transform, V(width, 0, 20f), true);
        }

        GameObject Model(string[] names, Vector3 local, float facing, Vector3 size, bool block = true)
        {
            var go = Fitted(names, local, facing + 180, size) ?? Loose(names, local, facing, size);
            if (block) Block(local, facing, size);
            return go;
        }

        /// The detailed piece of that name, in this room's colors. Its front faces the way it's put.
        GameObject Fitted(string[] names, Vector3 local, float facing, Vector3 size)
        {
            foreach (var n in names)
                if (Town.Fit.Knows(n)) return Town.Fit.Make(root, n, O + local, facing + 180, size, Mathf.RoundToInt(local.x * 3 + local.z * 7));
            return null;
        }

        GameObject Loose(string[] names, Vector3 local, float yaw, Vector3 size)
        {
            var go = Catalog.Spawn(root, names, O + local, yaw, size, true, names[0]);
            foreach (var r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            return go;
        }

        void Block(Vector3 local, float facing, Vector3 size)
        {
            var at = O + local;
            var rot = Quaternion.Euler(0, facing, 0);
            for (int x = Mathf.FloorToInt(at.x - 3); x <= at.x + 3; x++)
                for (int z = Mathf.FloorToInt(at.z - 3); z <= at.z + 3; z++)
                {
                    var c = new Vector2Int(x, z);
                    var l = Quaternion.Inverse(rot) * (HouseGrid.ToWorld(c) - new Vector3(at.x, 0, at.z));
                    if (Mathf.Abs(l.x) < size.x / 2 + 0.1f && Mathf.Abs(l.z) < size.z / 2 + 0.1f) Grid.Block(c);
                }
        }

        Thing MakeThing(GameObject go, string id, string title, Vector3 standLocal, float face)
        {
            var t = go.GetComponent<Thing>() ?? go.AddComponent<Thing>();
            t.Id = id; t.Title = title;
            t.Stand = O + standLocal; t.Face = face;
            t.Seat = t.Stand;
            if (go.GetComponent<Collider>() == null && go.GetComponentInChildren<Renderer>(true) == null)
            {
                // Just a spot, with the furniture standing beside it in the room: once that's all there
                // (FitSpots), the part you can tap grows to cover it.
                var spot = go.AddComponent<BoxCollider>(); spot.center = V(0, 0.25f, 0); spot.size = V(1.6f, 0.5f, 1.6f);
                spots.Add(spot);
            }
            else if (go.GetComponent<Collider>() == null)
            {
                var box = go.AddComponent<BoxCollider>();
                var b = Catalog.LocalBounds(go.transform, go.transform);
                box.center = b.center;
                box.size = b.size + Vector3.one * 0.1f;
            }
            Things.Add(t);
            return t;
        }

        readonly List<BoxCollider> spots = new List<BoxCollider>();

        /// Grows every spot over the desk, counter or shelf it stands for, so a tap on what you see works.
        void FitSpots()
        {
            if (spots.Count == 0) return;
            var pieces = new List<Bounds>();
            foreach (Transform c in root)
            {
                if (c.GetComponent<Thing>() != null || c.GetComponentInChildren<Avatar>(true) != null) continue;
                Bounds b = default; bool any = false;
                foreach (var r in c.GetComponentsInChildren<MeshRenderer>()) { if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
                // Furniture: not rugs, walls, ceilings, or things hung up high.
                if (any && b.max.y > O.y + 0.2f && b.min.y < O.y + 1.5f && b.size.x < 6 && b.size.z < 6 && b.size.y < 3) pieces.Add(b);
            }
            foreach (var box in spots)
            {
                if (box == null) continue;
                var at = box.transform.position; Bounds all = default; bool any = false;
                foreach (var p in pieces)
                {
                    if (at.x < p.min.x - 0.35f || at.x > p.max.x + 0.35f || at.z < p.min.z - 0.35f || at.z > p.max.z + 0.35f) continue;
                    if (!any) { all = p; any = true; } else all.Encapsulate(p);
                }
                if (!any) continue;
                var lo = Vector3.Max(all.min, at - V(3, 0, 3)); var hi = Vector3.Min(all.max, at + V(3, 0, 3));
                lo.y = O.y; hi.y = Mathf.Clamp(hi.y, O.y + 1.1f, O.y + 2.4f);
                var size = hi - lo; size.x = Mathf.Max(size.x, 0.9f); size.z = Mathf.Max(size.z, 0.9f);
                box.center = box.transform.InverseTransformPoint((lo + hi) / 2); box.size = size + Vector3.one * 0.1f;
            }
            spots.Clear();
        }

        Thing Station(GameObject go, string id, string title, Vector3 standLocal, float face)
        {
            var t = MakeThing(go, id, title, standLocal, face);
            St[id] = t;
            return t;
        }

        /// A place in the room as a group's own children need it. P is the place itself: under a group that has
        /// already been moved there, it lands the piece kilometres outside the room.
        Vector3 In(GameObject group, float x, float y, float z) => P(x, y, z) - group.transform.position;

        GameObject Group(string name, Vector3 local)
        {
            var g = new GameObject(name);
            g.transform.SetParent(root, false);
            g.transform.position = O + local;
            return g;
        }

        Avatar Person(string id, string name, string model, int skin, int hair, int top, int bottom, Vector3 local, float yaw, bool sitting, float seat = 0.48f)
        {
            var a = Avatar.Spawn(root, model, skin, hair, top, bottom, name); if (id.StartsWith("clerk") || id.StartsWith("cashier") || id.StartsWith("barista") || id.StartsWith("teller")) Keeper.On(a, id.StartsWith("teller"));
            var at = O + local;
            a.transform.position = sitting ? at + Vector3.up * (seat + Sim.SitLift) : at;
            a.transform.rotation = Quaternion.Euler(0, yaw, 0);
            if (sitting) a.Freeze("sitdown"); else a.Play("idle", false, true);
            var col = a.gameObject.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0, 0.8f, 0); col.height = 1.6f; col.radius = 0.35f;
            People[id] = a;
            if (!sitting) Grid.Block(HouseGrid.ToCell(at));
            return a;
        }

        Thing Mate(string id, string name, string model, int skin, int hair, int top, int bottom, Vector3 local, float yaw, Vector3 standLocal, float face)
        {
            var a = Person(id, name, model, skin, hair, top, bottom, local, yaw, false);
            var t = MakeThing(a.gameObject, id, name, standLocal, face);
            Crew.Add(t);
            return t;
        }

        /// A low wall along x (at row z) from x0 to x1, leaving the cells in gaps open.
        void WallX(int z, int x0, int x1, params int[] gaps)
        {
            for (int x = x0; x < x1; x++) if (System.Array.IndexOf(gaps, x) < 0) Grid.SetWall(new Vector2Int((int)O.x + x, (int)O.z + z - 1), new Vector2Int((int)O.x + x, (int)O.z + z), true);
        }

        void WallZ(int x, int z0, int z1, params int[] gaps)
        {
            for (int z = z0; z < z1; z++) if (System.Array.IndexOf(gaps, z) < 0) Grid.SetWall(new Vector2Int((int)O.x + x - 1, (int)O.z + z), new Vector2Int((int)O.x + x, (int)O.z + z), true);
        }

        public void Daylight(float dark) { if (Id == "prison") PrisonDaylight(dark); if (Id == "army") CampDaylight(dark); if (Id.StartsWith("deploy")) DeployDaylight(dark); if (Id == "fleet") FleetDaylight(dark); if (TowerKind >= 0 || Id == "tower") TowerDaylight(dark); if (windows != null) Shapes.SetColor(windows, Color.Lerp(Shapes.Hex("#CBE8F7"), Shapes.Hex("#1E2A50"), dark)); }

        // ---------- Hearth Kitchen ----------

        IEnumerator KitchenSteps()
        {
            Shell("tile", "#F1ECE4", "#D9CFC2", "#F3E6D3", "#5B3A29", "Hearth Kitchen", "#C9452F", 0.8f);
            yield return null;
            // Warm wood dining room up front, kitchen tile behind the pass.
            Look.Ground(root, new Rect(O.x + 7, O.z, 11, 5.6f), 0.005f, Look.Wood("#8A5A38", 1), "Dining floor");
            yield return null;
            // The pass: a long counter with a heat lamp between the kitchen and the dining room.
            var pass = Group("Pass", V(9.5f, 0, 6.2f));
            foreach (var x in new[] { -1.5f, -0.5f, 0.5f, 1.5f }) Put(new[] { "kitchenBar", "kitchenCabinet" }, V(9.5f + x, 0, 6.2f), 0, V(1.0f, 1.0f, 0.7f));
            yield return null;
            Put(new[] { "passShelf" }, V(9.5f, 1.0f, 6.25f), 180, V(4.0f, 0.85f, 0.42f), false);
            yield return null;
            Model(new[] { "pie" }, V(8.6f, 1.02f, 6.2f), 0, V(0.34f, 0.12f, 0.34f), false);
            yield return null;
            Model(new[] { "sandwich" }, V(10.1f, 1.02f, 6.2f), 0, V(0.3f, 0.14f, 0.3f), false);
            yield return null;
            var tl = new GameObject("Lamp light").AddComponent<Light>();
            tl.transform.SetParent(root, false); tl.transform.position = P(9.5f, 1.5f, 6.2f);
            tl.type = LightType.Point; tl.range = 3.5f; tl.intensity = 1.2f; tl.color = Shapes.Hex("#FFB25A"); tl.shadows = LightShadows.None;
            var passBox = pass.AddComponent<BoxCollider>(); passBox.center = V(0, 0.9f, 0); passBox.size = V(4.1f, 1.8f, 0.8f);
            Station(pass, "pass", "The pass", V(9.5f, 0, 7.2f), 180);

            yield return null;
            // The line along the back wall: two stoves under a hood, the fridge and the prep counter.
            var stove = Put(new[] { "kitchenStove", "kitchenStoveElectric" }, V(7.6f, 0, 11.5f), 180, V(1.0f, 0.95f, 0.8f));
            yield return null;
            Put(new[] { "kitchenStoveElectric", "kitchenStove" }, V(8.6f, 0, 11.5f), 180, V(1.0f, 0.95f, 0.8f));
            yield return null;
            Put(new[] { "hoodLarge", "hoodModern" }, V(8.1f, 1.75f, 11.6f), 180, V(2.0f, 0.7f, 0.7f), false);
            yield return null;
            Model(new[] { "pie" }, V(7.6f, 0.96f, 11.4f), 0, V(0.3f, 0.08f, 0.3f), false);
            yield return null;
            Station(stove, "stove", "Stove", V(8.1f, 0, 10.4f), 0);
            yield return null;
            Put(new[] { "kitchenFridgeLarge", "kitchenFridge" }, V(5.4f, 0, 11.45f), 180, V(1.1f, 2.0f, 0.8f));
            yield return null;
            var prep = Put(new[] { "kitchenCabinetDrawer", "kitchenCabinet" }, V(11.2f, 0, 11.5f), 180, V(1.0f, 0.9f, 0.8f));
            yield return null;
            Put(new[] { "kitchenCabinet" }, V(12.2f, 0, 11.5f), 180, V(1.0f, 0.9f, 0.8f));
            yield return null;
            Put(new[] { "chopBoard" }, V(11.35f, 0.9f, 11.38f), 180, V(0.62f, 0.1f, 0.42f), false);
            yield return null;
            Model(new[] { "cheese" }, V(12.1f, 0.92f, 11.45f), 0, V(0.22f, 0.12f, 0.22f), false);
            yield return null;
            Model(new[] { "bread", "loaf" }, V(12.5f, 0.92f, 11.45f), 0, V(0.3f, 0.12f, 0.15f), false);
            yield return null;
            Station(prep, "prep", "Prep counter", V(11.7f, 0, 10.4f), 0);
            yield return null;
            var sink = Put(new[] { "kitchenSink" }, V(14.6f, 0, 11.5f), 180, V(1.0f, 0.9f, 0.8f));
            yield return null;
            Put(new[] { "kitchenCabinet" }, V(15.6f, 0, 11.5f), 180, V(1.0f, 0.9f, 0.8f));
            yield return null;
            Put(new[] { "plateStack" }, V(15.45f, 0.9f, 11.45f), 0, V(0.27f, 0.17f, 0.27f), false); Put(new[] { "plateStack" }, V(15.8f, 0.9f, 11.5f), 0, V(0.22f, 0.1f, 0.22f), false);
            yield return null;
            // Over the line: hanging pots, the knife strip, and shelves of oils and jars.
            Put(new[] { "potRack" }, V(11.7f, 2.0f, 10.9f), 0, V(2.2f, 1.2f, 0.4f), false);
            yield return null;
            Put(new[] { "knifeStrip" }, V(11.7f, 1.15f, 11.98f), 180, V(1.3f, 0.5f, 0.05f), false);
            yield return null;
            Put(new[] { "pillShelf" }, V(14.9f, 1.45f, 11.98f), 180, V(2.2f, 0.62f, 0.24f), false);
            yield return null;
            Put(new[] { "bookcaseOpen" }, V(17.3f, 0, 11.6f), 180, V(1.2f, 2.0f, 0.5f));
            yield return null;
            Put(new[] { "whiteboard" }, V(4.2f, 1.2f, 11.98f), 180, V(1.0f, 0.75f, 0.04f), false);
            yield return null;
            Station(sink, "sink", "Dish pit", V(14.6f, 0, 10.4f), 0);
            yield return null;
            // Chef's little desk with the menu book.
            var desk = Put(new[] { "desk", "table" }, V(4.4f, 0, 7.6f), 90, V(1.4f, 0.78f, 0.8f));
            yield return null;
            Put(new[] { "chairDesk", "chair" }, V(5.3f, 0, 7.6f), 270, V(0.6f, 1.0f, 0.6f), false);
            yield return null;
            Model(new[] { "cup-coffee", "mug" }, V(4.2f, 0.78f, 7.3f), 0, V(0.1f, 0.14f, 0.1f), false);
            yield return null;
            Put(new[] { "laptop" }, V(4.35f, 0.78f, 7.75f), 90, V(0.36f, 0.24f, 0.26f), false);
            yield return null;
            var d = Station(desk, "desk", "Chef's desk", V(5.4f, 0, 7.6f), 270);
            d.Seat = P(5.3f, 0, 7.6f); d.SeatYaw = 270; d.SeatHeight = 0.48f;

            // The dining room: three tables with diners.
            int n = 0;
            foreach (var (x, z) in new[] { (9.0f, 2.4f), (12.4f, 2.4f), (15.6f, 2.4f) })
            {
                yield return null;
                Put(new[] { "tableCloth", "table" }, V(x, 0, z), 0, V(1.3f, 0.78f, 1.0f));
                Put(new[] { "chairCushion", "chair" }, V(x - 0.95f, 0, z), 90, V(0.55f, 0.95f, 0.55f), false);
                Put(new[] { "chairCushion", "chair" }, V(x + 0.95f, 0, z), 270, V(0.55f, 0.95f, 0.55f), false);
                Model(new[] { n == 0 ? "pizza-box" : n == 1 ? "cake-birthday" : "croissant" }, V(x, 0.78f, z), 0, V(0.3f, 0.15f, 0.3f), false);
                if (n != 1) Person("diner" + n, "Guest", n == 0 ? "Casual2_Female" : "OldClassy_Female", n + 1, n + 2, n + 5, n, V(x - 0.95f, 0, z), 90, true, 0.45f);
                if (n == 1) Person("diner" + n, "Guest", "Casual3_Male", 3, 1, 2, 3, V(x + 0.95f, 0, z), 270, true, 0.45f);
                n++;
            }
            yield return null;
            Put(new[] { "pottedPlant" }, V(17.3f, 0, 5.0f), 0, V(0.7f, 1.4f, 0.7f));
            yield return null;
            Put(new[] { "bookcaseOpen" }, V(17.7f, 0, 7.4f), 270, V(1.6f, 2.1f, 0.42f));   // the wine wall
            yield return null;
            Put(new[] { "pottedPlant" }, V(7.4f, 0, 0.6f), 0, V(0.6f, 1.2f, 0.6f));

            yield return null;
            Boss = MakeThing(Person("boss", "Chef Lucia", "Chef_Female", 2, 0, 0, 1, V(12.4f, 0, 7.6f), 200, false).gameObject, "boss", "Chef Lucia Ruiz", V(12.0f, 0, 8.8f), 160);
            yield return null;
            Mate("kai", "Kai", "Casual_Male", 1, 2, 0, 1, V(9.8f, 0, 10.6f), 20, V(10.6f, 0, 9.6f), 300);
            yield return null;
            Mate("tess", "Tess", "Casual2_Female", 3, 3, 1, 1, V(13.9f, 0, 4.6f), 200, V(13.9f, 0, 3.6f), 0);
        }

        // ---------- Wrench & Co. ----------

        IEnumerator GarageSteps()
        {
            Shell("tile", "#9EA3AA", "#8D9299", "#D9DCE1", "#2E3340", "Wrench & Co.", "#3B4A63", 0.2f);
            yield return null;
            var yellow = Shapes.Mat(Shapes.Hex("#F2C14E"), 0.4f);
            // Bay lines painted on the floor.
            foreach (var x in new[] { 3.6f, 8.4f, 9.6f, 14.4f })
                Shapes.Box(root, P(x, 0.012f, 6.2f), V(0.1f, 0.01f, 6.4f), yellow, "Bay line");

            yield return null;
            // Lift 1: a car up on a two-post lift.
            var lift = Group("Lift", V(6, 0, 6.2f));
            Put(new[] { "carLift" }, V(6, 0, 6.2f), 0, V(3.5f, 3.9f, 2.2f), false);
            yield return null;
            var liftBox = lift.AddComponent<BoxCollider>(); liftBox.center = V(0, 1.4f, 0); liftBox.size = V(3.5f, 2.8f, 4.3f);
            RoadCar("bl-wagon", V(6, 1.1f, 6.2f), 0, "#3E5E7A", 1.95f);
            yield return null;
            Block(V(6, 0, 6.2f), 0, V(3.4f, 1, 4.4f));
            yield return null;
            Model(new[] { "debris-tire" }, V(4.2f, 0, 8.6f), 0, V(0.7f, 0.25f, 0.7f), false); Put(new[] { "drainPan" }, V(6, 0, 4.9f), 0, V(0.6f, 0.13f, 0.6f), false);
            yield return null;
            Station(lift, "lift", "Lift 1", V(3.6f, 0, 5.2f), 90);

            yield return null;
            // Bay 2: a car on the floor with a jack and a tire off.
            var bay = Group("Bay 2", V(12, 0, 6.2f));
            RoadCar("bl-hatch", V(12, 0, 6.2f), 0, "#B23A2E", 1.95f);
            yield return null;
            Block(V(12, 0, 6.2f), 0, V(2.2f, 1, 4.3f));
            yield return null;
            Model(new[] { "wheel-default", "debris-tire" }, V(13.7f, 0.33f, 7.6f), 90, V(0.25f, 0.66f, 0.66f), false);
            yield return null;
            Put(new[] { "floorJack" }, V(12.2f, 0, 3.6f), 180, V(0.42f, 0.24f, 0.95f), false);
            yield return null;
            var bayBox = bay.AddComponent<BoxCollider>(); bayBox.center = V(0, 0.7f, 0); bayBox.size = V(2.2f, 1.4f, 4.3f);
            Put(new[] { "oilDrum" }, V(10.6f, 0, 9.3f), 0, V(0.58f, 0.88f, 0.58f)); Put(new[] { "compressor" }, V(17.3f, 0, 10.3f), 270, V(1.1f, 0.95f, 0.5f));
            yield return null;
            Station(bay, "bay", "Bay 2", V(14.6f, 0, 5.2f), 270);

            yield return null;
            // Parts wall along the back: shelves of boxes, tires and a red tool chest.
            var parts = Group("Parts wall", V(8.2f, 0, 11.6f));
            foreach (var x in new[] { 6.6f, 8.2f, 9.8f })
            {
                yield return null;
                Put(new[] { "bookcaseOpen", "bookcaseOpenLow" }, V(x, 0, 11.6f), 180, V(1.5f, 2.0f, 0.5f));
            }
            yield return null;
            Station(parts, "parts", "Parts wall", V(8.2f, 0, 10.5f), 0);
            yield return null;
            for (int i = 0; i < 4; i++) Model(new[] { "debris-tire", "wheel-dark" }, V(12.6f, 0.0f + i * 0.24f, 11.4f), 0, V(0.7f, 0.25f, 0.7f), false);
            yield return null;
            Block(V(12.6f, 0, 11.4f), 0, V(0.8f, 1, 0.8f));
            yield return null;
            Put(new[] { "toolChest" }, V(14.6f, 0, 11.55f), 180, V(1.4f, 1.45f, 0.6f), false);
            yield return null;
            Put(new[] { "pegTools" }, V(14.6f, 1.6f, 11.98f), 180, V(2.4f, 1.15f, 0.06f), false);
            yield return null;
            Put(new[] { "workbench" }, V(16.8f, 0, 11.55f), 180, V(1.9f, 0.92f, 0.7f));
            yield return null;
            Put(new[] { "locker" }, V(5.3f, 0, 11.7f), 180, V(0.46f, 1.9f, 0.45f)); Put(new[] { "locker" }, V(4.8f, 0, 11.7f), 180, V(0.46f, 1.9f, 0.45f));
            yield return null;
            Block(V(14.6f, 0, 11.5f), 0, V(1.4f, 1, 0.6f));

            yield return null;
            // Front counter where customers wait.
            var counter = Group("Counter", V(15.4f, 0, 2.6f));
            Put(new[] { "kitchenBar", "desk" }, V(15.4f, 0, 2.6f), 0, V(2.2f, 1.05f, 0.7f));
            yield return null;
            Put(new[] { "computerScreen" }, V(15.0f, 1.05f, 2.7f), 180, V(0.5f, 0.4f, 0.15f), false);
            yield return null;
            Model(new[] { "cup-coffee", "mug" }, V(16.0f, 1.05f, 2.6f), 0, V(0.1f, 0.14f, 0.1f), false);
            yield return null;
            Station(counter, "counter", "Front counter", V(15.4f, 0, 3.6f), 180);
            yield return null;
            Person("customer", "Customer", "OldClassy_Female", 1, 5, 4, 0, V(15.4f, 0, 1.4f), 0, false);
            yield return null;
            Put(new[] { "chair" }, V(12.6f, 0, 0.7f), 0, V(0.55f, 0.9f, 0.55f), false);
            yield return null;
            Put(new[] { "chair" }, V(13.3f, 0, 0.7f), 0, V(0.55f, 0.9f, 0.55f), false);
            yield return null;
            Put(new[] { "waterCooler" }, V(17.6f, 0, 0.8f), 270, V(0.34f, 1.25f, 0.34f)); Put(new[] { "tableCoffee" }, V(13.0f, 0, 1.7f), 0, V(0.8f, 0.42f, 0.5f), false);
            yield return null;
            Put(new[] { "trashcan" }, V(17.4f, 0, 5.2f), 0, V(0.5f, 0.8f, 0.5f));

            yield return null;
            Boss = MakeThing(Person("boss", "Gus", "Casual_Bald", 3, 0, 10, 0, V(16.6f, 0, 8.6f), 230, false).gameObject, "boss", "Gus Moreno", V(15.8f, 0, 7.8f), 50);
            yield return null;
            Mate("rae", "Rae", "Worker_Female", 1, 4, 3, 0, V(10.2f, 0, 3.4f), 60, V(10.2f, 0, 2.4f), 0);
        }

        // ---------- Maple Clinic ----------

        IEnumerator ClinicSteps()
        {
            Shell("tile", "#EEF3F2", "#D5E2E0", "#F4F7F7", "#2E6F6A", "Maple Clinic", "#3FA8A0", 0.1f);
            yield return null;
            // Waiting room up front with a reception desk.
            Look.Ground(root, new Rect(O.x, O.z, 11, 4.6f), 0.005f, Look.Carpet("#6FA8A3"), "Waiting carpet");
            yield return null;
            Put(new[] { "kitchenBar", "desk" }, V(5.2f, 0, 2.6f), 0, V(2.4f, 1.05f, 0.7f));
            yield return null;
            Put(new[] { "computerScreen" }, V(5.6f, 1.05f, 2.7f), 180, V(0.5f, 0.4f, 0.15f), false);
            yield return null;
            Person("leah", "Leah", "Casual3_Female", 2, 1, 8, 7, V(5.2f, 0, 3.3f), 180, false);
            yield return null;
            Crew.Add(MakeThing(People["leah"].gameObject, "leah", "Leah", V(6.8f, 0, 3.6f), 250));
            foreach (var x in new[] { 7.8f, 8.6f, 9.4f })
                Put(new[] { "chairModernCushion", "chair" }, V(x, 0, 0.6f), 0, V(0.55f, 0.9f, 0.55f), false);
            yield return null;
            Person("waiting", "Patient", "Casual2_Male", 4, 0, 5, 3, V(8.6f, 0, 0.6f), 0, true, 0.45f);
            yield return null;
            Put(new[] { "pottedPlant" }, V(10.3f, 0, 0.6f), 0, V(0.6f, 1.2f, 0.6f));
            yield return null;
            Put(new[] { "tableCoffee" }, V(2.6f, 0, 0.7f), 0, V(0.9f, 0.4f, 0.6f)); Put(new[] { "waterCooler" }, V(11.2f, 0, 0.6f), 180, V(0.34f, 1.25f, 0.34f)); Put(new[] { "filing" }, V(9.6f, 0, 11.6f), 180, V(0.5f, 1.35f, 0.55f)); Put(new[] { "filing" }, V(10.15f, 0, 11.6f), 180, V(0.5f, 1.35f, 0.55f));

            yield return null;
            // Exam room at the back right behind glass, with a patient on the bed.
            Look.Ground(root, new Rect(O.x + 12, O.z + 6.5f, 6, 5.5f), 0.005f, Look.Tile("#FFFFFF", "#E3ECEB", 0.5f), "Exam floor");
            yield return null;
            Glass(V(12, 0.6f, 7.75f), V(0.06f, 1.2f, 2.5f));
            yield return null;
            Glass(V(12, 0.6f, 11.5f), V(0.06f, 1.2f, 1.0f));
            yield return null;
            Glass(V(15, 0.6f, 6.5f), V(6.0f, 1.2f, 0.06f));
            yield return null;
            WallZ(12, 6, 12, 9, 10);
            yield return null;
            WallX(6, 12, 18);
            yield return null;
            var bed = Put(new[] { "examTable" }, V(15.6f, 0, 9.6f), 180, V(2.0f, 0.62f, 0.8f));
            yield return null;
            Person("patient", "Patient", "Casual2_Female", 1, 3, 6, 4, V(15.2f, 0, 8.9f), 180, true, 0.6f);
            yield return null;
            Put(new[] { "medCart" }, V(17.3f, 0, 11.4f), 180, V(0.7f, 0.95f, 0.46f));
            yield return null;
            Put(new[] { "vitals" }, V(17.1f, 0, 8.4f), 300, V(0.5f, 1.55f, 0.5f)); Put(new[] { "eyeChart" }, V(14.2f, 1.2f, 11.98f), 180, V(0.55f, 0.95f, 0.03f), false);
            yield return null;
            Put(new[] { "kitchenSink" }, V(12.8f, 0, 11.5f), 180, V(1.0f, 0.9f, 0.8f)); Put(new[] { "pillShelf" }, V(16.2f, 1.45f, 11.98f), 180, V(1.8f, 0.62f, 0.22f), false);
            yield return null;
            Put(new[] { "wheelchair" }, V(17.2f, 0, 5.2f), 300, V(0.64f, 0.92f, 0.9f));
            yield return null;
            Station(bed, "exam", "Exam room", V(13.6f, 0, 9.0f), 90);

            yield return null;
            // Lab bench along the back with a microscope and sample rack.
            var lab = Group("Lab", V(5.2f, 0, 11.5f));
            foreach (var x in new[] { 4.7f, 5.7f }) Put(new[] { "kitchenCabinet" }, V(x, 0, 11.5f), 180, V(1.0f, 0.9f, 0.8f));
            yield return null;
            Put(new[] { "labKit" }, V(5.2f, 0.9f, 11.5f), 180, V(1.5f, 0.4f, 0.5f), false); Put(new[] { "pillShelf" }, V(5.2f, 1.5f, 11.98f), 180, V(2.0f, 0.62f, 0.22f), false);
            yield return null;
            var labBox = lab.AddComponent<BoxCollider>(); labBox.center = V(0, 0.7f, 0); labBox.size = V(2.0f, 1.4f, 0.8f);
            Station(lab, "lab", "Lab bench", V(5.2f, 0, 10.4f), 0);

            yield return null;
            // Supply closet and the nurse station.
            var closet = Put(new[] { "bookcaseClosedDoors", "bookcaseClosed" }, V(8.4f, 0, 11.6f), 180, V(1.4f, 2.0f, 0.5f));
            yield return null;
            Shapes.Box(root, P(8.4f, 1.6f, 11.33f), V(0.3f, 0.3f, 0.02f), Shapes.Mat(Shapes.Hex("#E2463A"), 0.4f), "Red cross");
            Station(closet, "supply", "Supply closet", V(8.4f, 0, 10.4f), 0);
            yield return null;
            var ns = Put(new[] { "deskCorner", "desk" }, V(7.4f, 0, 7.2f), 0, V(1.8f, 0.78f, 0.9f));
            yield return null;
            Put(new[] { "computerScreen" }, V(7.2f, 0.78f, 7.0f), 0, V(0.55f, 0.42f, 0.18f), false);
            yield return null;
            Put(new[] { "chairDesk", "chair" }, V(7.4f, 0, 8.1f), 180, V(0.6f, 1.0f, 0.6f), false);
            yield return null;
            var nsT = Station(ns, "station", "Nurse station", V(8.4f, 0, 8.2f), 180);
            nsT.Seat = P(7.4f, 0, 8.05f); nsT.SeatYaw = 180; nsT.SeatHeight = 0.48f;

            // A recovery bed by the left wall for rounds.
            var rec = Put(new[] { "wardBed" }, V(3.0f, 0, 8.4f), 180, V(2.0f, 0.6f, 0.95f));
            yield return null;
            Person("resting", "Patient", "Casual_Male", 0, 5, 4, 1, V(3.4f, 0, 9.0f), 180, true, 0.6f);
            yield return null;
            Put(new[] { "dripPole" }, V(4.4f, 0, 9.4f), 180, V(0.5f, 1.85f, 0.5f), false); Put(new[] { "vitals" }, V(1.3f, 0, 9.3f), 150, V(0.5f, 1.5f, 0.5f), false); Put(new[] { "wardCurtain" }, V(3.0f, 0, 9.9f), 0, V(3.0f, 2.5f, 0.1f), false);
            yield return null;
            Station(rec, "ward", "Recovery bed", V(3.0f, 0, 6.4f), 0);

            yield return null;
            Boss = MakeThing(Person("boss", "Dr. Shah", "Doctor_Female_Young", 4, 0, 0, 0, V(10.4f, 0, 9.4f), 200, false).gameObject, "boss", "Dr. Imani Shah", V(10.4f, 0, 8.2f), 0);
        }

        // ---------- Maple Police ----------

        IEnumerator StationSteps()
        {
            Shell("tile", "#C9CFD8", "#B6BDC8", "#E8ECF2", "#1B2A4A", "Maple Police", "#2D6CDF", 0.3f);
            yield return null;
            // Front desk with a visitor waiting.
            var desk = Group("Front desk", V(5.2f, 0, 2.6f));
            Put(new[] { "kitchenBar", "desk" }, V(4.7f, 0, 2.6f), 0, V(1.0f, 1.05f, 0.7f));
            yield return null;
            Put(new[] { "kitchenBar", "desk" }, V(5.7f, 0, 2.6f), 0, V(1.0f, 1.05f, 0.7f));
            yield return null;
            Shapes.Cylinder(desk.transform, V(0, 0.58f, -0.39f), V(0.36f, 0.01f, 0.36f), Shapes.Mat(Shapes.Hex("#D8A93A"), 0.85f), "Badge").transform.localRotation = Quaternion.Euler(90, 0, 0);
            Put(new[] { "computerScreen" }, V(4.6f, 1.05f, 2.65f), 180, V(0.5f, 0.4f, 0.18f), false); Put(new[] { "flagStand" }, V(3.7f, 0, 0.7f), 0, V(0.5f, 2.3f, 0.3f), false);
            yield return null;
            var deskBox = desk.AddComponent<BoxCollider>(); deskBox.center = V(0, 0.55f, 0); deskBox.size = V(2.1f, 1.1f, 0.8f);
            Station(desk, "front", "Front desk", V(5.2f, 0, 3.6f), 180);
            yield return null;
            Person("visitor", "Visitor", "Casual3_Male", 2, 3, 6, 4, V(5.2f, 0, 1.4f), 0, false);
            yield return null;
            foreach (var x in new[] { 8.6f, 9.4f }) Put(new[] { "chairModernCushion", "chair" }, V(x, 0, 0.6f), 0, V(0.55f, 0.9f, 0.55f), false);
            yield return null;
            Put(new[] { "pottedPlant" }, V(10.4f, 0, 0.6f), 0, V(0.6f, 1.2f, 0.6f));
            yield return null;
            Glass(V(7.5f, 0.6f, 3.8f), V(0.06f, 1.2f, 1.6f));

            yield return null;
            // Desks: yours and the dispatch radio.
            var mine = Put(new[] { "desk", "table" }, V(5.0f, 0, 7.0f), 0, V(1.7f, 0.78f, 0.85f));
            yield return null;
            Put(new[] { "computerScreen" }, V(4.85f, 0.78f, 6.9f), 0, V(0.6f, 0.45f, 0.2f), false);
            yield return null;
            Put(new[] { "chairDesk", "chair" }, V(5.0f, 0, 7.85f), 180, V(0.6f, 1.0f, 0.6f), false);
            yield return null;
            var my = Station(mine, "mydesk", "Your desk", V(5.95f, 0, 7.85f), 180);
            my.Seat = P(5.0f, 0, 7.78f); my.SeatYaw = 180; my.SeatHeight = 0.48f;
            Town.Sign(P(4.5f, 0.86f, 6.6f), 180, "Your desk", "#3DDC97", 0.5f, 0.12f, root);
            yield return null;
            var disp = Put(new[] { "desk", "table" }, V(9.0f, 0, 7.0f), 0, V(1.7f, 0.78f, 0.85f));
            yield return null;
            Put(new[] { "radio", "speakerSmall" }, V(8.7f, 0.78f, 6.9f), 0, V(0.4f, 0.25f, 0.2f), false);
            yield return null;
            Put(new[] { "computerScreen" }, V(9.3f, 0.78f, 6.9f), 0, V(0.6f, 0.45f, 0.2f), false);
            yield return null;
            Shapes.Box(root, P(9.6f, 1.05f, 6.8f), V(0.03f, 0.5f, 0.03f), Shapes.Mat(Shapes.Hex("#2E3340"), 0.5f), "Antenna");
            Shapes.Ball(root, P(9.6f, 1.32f, 6.8f), 0.05f, Shapes.Glow(Shapes.Hex("#E2463A")), "Radio light");
            Put(new[] { "chairDesk", "chair" }, V(9.0f, 0, 7.85f), 180, V(0.6f, 1.0f, 0.6f), false);
            yield return null;
            var dt = Station(disp, "radio", "Dispatch radio", V(9.95f, 0, 7.85f), 180);
            dt.Seat = P(9.0f, 0, 7.78f); dt.SeatYaw = 180; dt.SeatHeight = 0.48f;

            // The case board on the back wall: photos, notes and red string.
            var board = Group("Case board", V(8.0f, 0, 11.85f));
            Put(new[] { "caseBoard" }, V(8.0f, 0.85f, 11.98f), 180, V(2.7f, 1.45f, 0.06f), false);
            yield return null;
            var boardBox = board.AddComponent<BoxCollider>(); boardBox.center = V(0, 1.55f, 0); boardBox.size = V(2.7f, 1.5f, 0.2f);
            Block(V(8.0f, 0, 11.7f), 0, V(2.6f, 1, 0.3f));
            yield return null;
            Station(board, "board", "Case board", V(8.0f, 0, 10.6f), 0);

            yield return null;
            EvidenceDoorway(); yield return null;
            // The garage at the right with the cruiser.
            Look.Ground(root, new Rect(O.x + 12.5f, O.z + 3.2f, 5.5f, 6.4f), 0.005f, Look.Tile("#8D9299", "#7E848C", 1f), "Garage floor");
            yield return null;
            foreach (var z in new[] { 3.3f, 9.5f }) Shapes.Box(root, P(15.25f, 0.012f, z), V(5.4f, 0.01f, 0.1f), Shapes.Mat(Shapes.Hex("#F2C14E"), 0.4f), "Line");
            yield return null;
            var car = Model(new[] { "police", "sedan" }, V(15.3f, 0, 6.4f), 0, V(2.0f, 1.5f, 4.3f), false);
            yield return null;
            Block(V(15.3f, 0, 6.4f), 0, V(2.2f, 1, 4.4f));
            yield return null;
            Station(car, "cruiser", "Cruiser", V(13.4f, 0, 6.4f), 90);

            yield return null;
            // A small gym corner: a punching bag and a bench.
            var bag = Group("Punching bag", V(4.6f, 0, 10.2f));
            Put(new[] { "punchBag" }, V(4.6f, 0, 10.2f), 180, V(0.42f, 3.5f, 0.42f), false); Put(new[] { "yogaMat" }, V(4.6f, 0, 10.2f), 0, V(2.0f, 0, 2.0f), false);
            yield return null;
            var bagBox = bag.AddComponent<BoxCollider>(); bagBox.center = V(0, 1.2f, 0); bagBox.size = V(0.6f, 1.6f, 0.6f);
            Grid.Block(HouseGrid.ToCell(P(4.6f, 0, 10.2f)));
            Put(new[] { "bench" }, V(6.0f, 0, 11.5f), 0, V(1.4f, 0.45f, 0.45f));
            yield return null;
            Station(bag, "gym", "Punching bag", V(4.6f, 0, 9.2f), 0);
            yield return null;
            // Lockers on the left of the back wall.
            for (int i = 0; i < 4; i++) Put(new[] { "locker" }, V(10.6f + i * 0.5f, 0, 11.7f), 180, V(0.48f, 1.95f, 0.45f), false);
            yield return null;
            Put(new[] { "filing" }, V(13.0f, 0, 11.65f), 180, V(0.5f, 1.35f, 0.55f)); Put(new[] { "copier" }, V(14.1f, 0, 11.55f), 180, V(1.0f, 1.1f, 0.65f)); Put(new[] { "waterCooler" }, V(15.3f, 0, 11.7f), 180, V(0.34f, 1.25f, 0.34f)); Put(new[] { "whiteboard" }, V(16.6f, 1.1f, 11.98f), 180, V(1.9f, 1.1f, 0.05f), false);
            yield return null;
            Block(V(11.35f, 0, 11.7f), 0, V(2.0f, 1, 0.45f));

            yield return null;
            Boss = MakeThing(Person("boss", "Sgt. Diaz", "Suit_Female", 3, 0, 2, 0, V(11.6f, 0, 8.8f), 220, false).gameObject, "boss", "Sergeant Ana Diaz", V(10.9f, 0, 9.8f), 140);
            yield return null;
            Mate("cole", "Officer Cole", "Suit_Male", 1, 1, 10, 0, V(2.8f, 0, 4.6f), 120, V(3.6f, 0, 5.2f), 230);
        }
    }
}

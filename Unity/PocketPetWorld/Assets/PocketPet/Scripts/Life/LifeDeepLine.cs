using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The Deep Line: a private train from the Ark to a door inside Pinecrest's mountain, to Silver Bay, and to your
    /// own vault once you own the hideout. You sit down, the doors shut, and the tunnel goes by for as long as the
    /// other end needs to be put together. The two doors on the map work both ways, police or no police.
    public partial class Life
    {
        /// The small station you're riding to, standing in, or walking up to from outside.
        Workplace farStop; string farKey = "";

        class DeepDoor { public string Key; public Vector3 At; public float Yaw; public GameObject Go; public Thing Door; public readonly List<Rect> Solids = new List<Rect>(); }
        /// Found with a search over the map and checked in pictures. The door faces yaw + 180.
        static readonly (string key, float x, float z, float yaw)[] DeepSpots = { ("pine", -1339, 476, 0), ("bay", 984, 65, 90) };
        readonly List<DeepDoor> deepDoors = new List<DeepDoor>(); Thing vaultDeep; float deepLook;

        bool FoundStop(string key) => (Save.deepStops >> DeepIndex(key) & 1) != 0;
        static int DeepIndex(string key) => Array.FindIndex(Workplace.DeepEnds, e => e.Key == key);
        bool DeepReady(string key) => key == "ark" ? UnderReady : farStop != null && farKey == key && !farStop.Unfinished;

        // ---------- Loading ----------

        void PlanStop(string key)
        {
            if (farStop != null && farKey == key) return;
            TakeDown(ref farStop); Workplace.DeepStop = farKey = key;
            farStop = Workplace.Build(transform, "understop", new Vector3(7600, 0, 30), true);
        }

        void DeepTick()
        {
            if (farStop != null && farStop.Unfinished)
            {
                var clock = System.Diagnostics.Stopwatch.StartNew(); double room = Shooting ? 12 : 2;
                do farStop.BuildSome(); while (farStop.Unfinished && clock.Elapsed.TotalMilliseconds < room);
                if (!farStop.Unfinished) WireStop(farStop, farKey);
            }
            if (garageRide) return;
            if (farStop != null && ShopIn == farStop) { TrainWaits(farStop, Time.deltaTime); return; }
            deepLook -= Time.unscaledDeltaTime; if (deepLook > 0) return; deepLook = 0.4f;
            VaultDeepDoor();
            string near = ShopIn == Vault && vaultDeep != null ? "vault" : null; var me = InCar && MyCar != null ? MyCar.transform.position : You.transform.position;
            if (!Inside && Abroad.Here == null) foreach (var s in DeepSpots) { float d = new Vector2(me.x - s.x, me.z - s.z).magnitude; DeepDoorNear(s, d); if (FoundStop(s.key) && !InCar && d < (farKey == s.key ? 45 : 30)) near = s.key; }
            // On the hangar's floor by the steel door: the small station behind it is put together before you reach it.
            if (ShopIn == under && under != null && under.UnderLevel == 7 && !under.Unfinished && (Flat(me) - Flat(under.St["metro"].Stand)).sqrMagnitude < 14 * 14) near = "zero";
            if (near != null) PlanStop(near); else if (farStop != null) { TakeDown(ref farStop); farKey = ""; }
        }

        // ---------- The doors on the map ----------

        void DeepDoorNear((string key, float x, float z, float yaw) s, float far)
        {
            var d = deepDoors.Find(q => q.Key == s.key);
            if (far > 260) { if (d != null) DropDeepDoor(d); return; }
            if (d != null || far > 230) return;
            d = new DeepDoor { Key = s.key, At = new Vector3(s.x, DeepStep(s.x, s.z, s.yaw), s.z), Yaw = s.yaw }; deepDoors.Add(d); RaiseDeepDoor(d);
        }

        /// How high the ground is right in front of the door; the hill behind is left to bury the rest.
        static float DeepStep(float x, float z, float yaw)
        {
            var rot = Quaternion.Euler(0, yaw, 0); float hi = float.MinValue; for (int i = -1; i <= 1; i++) for (int j = 0; j < 2; j++) { var p = new Vector3(x, 0, z) + rot * new Vector3(i, 0, -1.2f - j * 0.7f); hi = Mathf.Max(hi, GroundAt(p.x, p.z)); }
            return hi;
        }

        void DropDeepDoor(DeepDoor d)
        {
            foreach (var r in d.Solids) { Car.Solids.Remove(r); Town.Solids.Remove(r); }
            foreach (var f in d.Go.GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh != null && f.sharedMesh.name == Kit.KitMesh) Destroy(f.sharedMesh);
            Destroy(d.Go); deepDoors.Remove(d);
        }

        void RaiseDeepDoor(DeepDoor d)
        {
            var end = Workplace.DeepTo(d.Key); var root = new GameObject("Deep Line door " + d.Key).transform; root.SetParent(Town.transform, false); root.SetPositionAndRotation(d.At, Quaternion.Euler(0, d.Yaw, 0)); d.Go = root.gameObject;
            DeepDoorLook(root, d.Key, d.Yaw); Meadow.Learn(root);
            Vector3 a = root.TransformPoint(new Vector3(-2.2f, 0, -0.9f)), b = root.TransformPoint(new Vector3(2.2f, 0, 3)); var r = Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.z, b.z), Mathf.Max(a.x, b.x), Mathf.Max(a.z, b.z));
            d.Solids.Add(r); Car.Solids.Add(r); Town.Solids.Add(r);
            var go = new GameObject("Deep Line " + d.Key); go.transform.SetParent(root, false); go.transform.localPosition = new Vector3(0, 1.2f, -1.0f); var box = go.AddComponent<BoxCollider>(); box.size = new Vector3(1.8f, 2.4f, 0.6f);
            d.Door = go.AddComponent<Thing>(); d.Door.Id = "deep_" + d.Key; d.Door.Title = d.Key == "pine" ? "A steel door in the rock" : "Pump room 9"; var st = root.TransformPoint(new Vector3(0, 0, -1.9f)); st.y = 0; d.Door.Stand = d.Door.Seat = st; d.Door.Face = d.Yaw;
            string key = d.Key; d.Door.Add(new Act { Name = "Go down to the train", Door = true, Minutes = 0, Blocked = s => FoundStop(key) ? null : "No handle on this side. Something hums a long way down.", OnDone = l => l.StartCoroutine(l.DeepDoorIn(key)) });
            _ = end;
        }

        /// A steel door in a frame of old concrete, with a lamp over it that nobody pays for.
        void DeepDoorLook(Transform root, string key, float yaw)
        {
            Vector3 V(float x, float y, float z) => new Vector3(x, y, z); var k = new Kit(); bool pine = key == "pine";
            var shell = pine ? PocketPet.Surf.Get("ashlar", "#7E8078", 0.8f) : PocketPet.Surf.Get("concrete", "#A9ACA8", 0.6f); var trim = PocketPet.Surf.Get("concrete", "#8B8E8A", 1); var steel = PocketPet.Surf.Get("brushed", pine ? "#5F6E68" : "#5B7282", 1); var dark = Shapes.Mat(Shapes.Hex("#23282B"), 0.5f); var yellow = Shapes.Mat(Shapes.Hex("#D9AE35"), 0.3f); var bronze = Shapes.Mat(Shapes.Hex("#A87B44"), 0.85f); var glow = Shapes.Glow(Shapes.Hex("#FFD9A0"));
            foreach (var s in new[] { -1, 1 }) { k.Box(shell, V(s * 1.55f, 1.35f, 1.0f), V(1.3f, 3.6f, 3.8f), 0, 0.5f); k.Box(trim, V(s * 0.98f, 1.2f, -0.98f), V(0.22f, 2.9f, 0.3f), 0, 0.5f, true, true); }
            k.Box(shell, V(0, 2.85f, 1.0f), V(4.4f, 0.75f, 3.8f), 0, 0.5f, true, true); k.Box(trim, V(0, 2.55f, -1.0f), V(2.4f, 0.24f, 0.36f), 0, 0.5f, true, true); k.Box(trim, V(0, 3.28f, 0.95f), V(4.8f, 0.16f, 4.2f), 0, 0.5f, true, true); k.Box(trim, V(0, -0.2f, -1.35f), V(2.6f, 0.44f, 1.3f), 0, 0.5f);
            k.Box(steel, V(0, 1.22f, -0.6f), V(1.74f, 2.44f, 0.12f), 0, 0.5f); foreach (var y in new[] { 0.45f, 1.22f, 2.0f }) k.Box(dark, V(0, y, -0.68f), V(1.62f, 0.1f, 0.05f), 0, 0.5f, true, true);
            for (int i = 0; i < 9; i++) foreach (var s in new[] { -1, 1 }) k.Dome(dark, V(s * 0.8f, 0.2f + i * 0.26f, -0.665f), 0.025f, 0.02f, 6, 2);
            for (int i = 0; i < 9; i++) k.Box(i % 2 == 0 ? yellow : dark, V(-0.76f + i * 0.19f, 0.06f, -0.672f), V(0.19f, 0.11f, 0.02f), 0, 0.5f, true, true);
            for (int i = 0; i < 16; i++) { float a = i * Mathf.PI / 8, b = (i + 1) * Mathf.PI / 8; k.Tube(bronze, V(Mathf.Cos(a) * 0.24f, 1.32f + Mathf.Sin(a) * 0.24f, -0.82f), V(Mathf.Cos(b) * 0.24f, 1.32f + Mathf.Sin(b) * 0.24f, -0.82f), 0.022f, 6, false); if (i % 4 == 0) k.Tube(bronze, V(0, 1.32f, -0.8f), V(Mathf.Cos(a) * 0.24f, 1.32f + Mathf.Sin(a) * 0.24f, -0.82f), 0.016f, 6, false); } k.Tube(dark, V(0, 1.32f, -0.66f), V(0, 1.32f, -0.83f), 0.05f, 10);
            k.Tube(dark, V(0, 2.75f, -1.1f), V(0, 2.92f, -1.4f), 0.025f, 6); k.Cyl(dark, V(0, 2.8f, -1.42f), 0.17f, 0.12f, 14); k.Cyl(glow, V(0, 2.76f, -1.42f), 0.1f, 0.05f, 12);
            if (pine) { var rng = new System.Random(9); var rock = PocketPet.Surf.Get("dirt", "#77736A", 0.4f); foreach (var (x, y, z, r) in new[] { (-2.7f, 0.2f, -0.4f, 0.9f), (2.8f, 0.1f, -0.2f, 1.0f), (-2.5f, 1.4f, 0.8f, 1.0f), (2.6f, 1.5f, 1.1f, 1.1f), (-1.6f, 3.4f, 1.4f, 0.9f), (0.3f, 3.6f, 1.8f, 1.1f), (1.9f, 3.3f, 1.2f, 0.8f), (-3.2f, -0.1f, -1.2f, 0.5f), (3.3f, -0.1f, -1.2f, 0.45f) }) Boulder(k, rock, V(x, y, z), r, rng); }
            else { foreach (var s in new[] { -1, 1 }) { k.Tube(steel, V(s * 2.35f, -0.2f, 0.4f), V(s * 2.35f, 2.5f, 0.4f), 0.13f, 12); k.Tube(steel, V(s * 2.35f, 2.5f, 0.4f), V(s * 1.9f, 2.8f, 0.4f), 0.13f, 12); foreach (var y in new[] { 0.6f, 1.8f }) k.Tube(dark, V(s * 2.35f, y, 0.4f), V(s * 2.35f, y + 0.1f, 0.4f), 0.17f, 12); } }
            k.Build(root, "Deep Line door", true, true);
            Town.Sign(root.TransformPoint(V(0, 3.29f, -1.175f)), yaw + 180, pine ? "MOUNTAIN SERVICE  ·  KEEP OUT" : "PUMP ROOM 9  ·  KEEP OUT", "#20262B", 2.6f, 0.3f, root);
            var l = new GameObject("Door light").AddComponent<Light>(); l.transform.SetParent(root, false); l.transform.localPosition = V(0, 2.5f, -1.8f); l.type = LightType.Point; l.range = 6; l.intensity = 1.4f; l.color = Shapes.Hex("#FFD9A0"); l.shadows = LightShadows.None;
        }

        /// A lump of rock: a ball of twelve sides with every corner pushed in or out a little.
        static void Boulder(Kit k, Material m, Vector3 at, float r, System.Random rng)
        {
            const int n = 9, rows = 5; var p = new Vector3[rows + 1, n]; for (int i = 0; i <= rows; i++) for (int j = 0; j < n; j++) { float v = Mathf.PI * i / rows, u = Mathf.PI * 2 * j / n, q = r * (0.82f + 0.3f * (float)rng.NextDouble()); if ((i == 0 || i == rows) && j > 0) { p[i, j] = p[i, 0]; continue; } p[i, j] = at + new Vector3(Mathf.Sin(v) * Mathf.Cos(u), Mathf.Cos(v) * 0.8f, Mathf.Sin(v) * Mathf.Sin(u)) * q; }
            for (int i = 0; i < rows; i++) for (int j = 0; j < n; j++) { int e = (j + 1) % n; k.Quad(m, p[i + 1, j], p[i, j], p[i, e], p[i + 1, e], new Vector2(j, i) * 0.5f, new Vector2(j, i + 1) * 0.5f, new Vector2(j + 1, i + 1) * 0.5f, new Vector2(j + 1, i) * 0.5f); }
        }

        IEnumerator DeepDoorIn(string key)
        {
            if (garageRide || InCar || ShopIn != null) yield break;
            garageRide = true; bool chased = Save.wanted > 0; PlanStop(key); AirSounds.Under("latch", 0.8f); while (!DeepReady(key)) yield return null;
            AirSounds.Under("door", 0.7f); MochiAway = true; WalkInto(farStop, farStop.St["way"]); garageRide = false;
            if (chased) Hud.Say("They ran right past the door.", Hud.Gold, 3);
        }

        /// Out of the steel door: onto the map, or into your vault.
        void DeepWayOut(string key)
        {
            AirSounds.Under("door", 0.7f); airIn = null; Hall.In = null; Hall.FootY = ParkingGarage.FootY = 0; MochiAway = false;
            if (key == "vault") { CrossTo(Vault, vaultDeep != null ? vaultDeep.Stand : Vault.O + new Vector3(9, 0, 1.9f), 0, true); return; }
            var s = Array.Find(DeepSpots, q => q.key == key); var d = deepDoors.Find(q => q.Key == key); if (d == null) { DeepDoorNear(s, 0); d = deepDoors.Find(q => q.Key == key); }
            StepOutside(d.Door.Stand, d.Yaw + 180); if (Save.wanted > 0) Toast("Wrong side of the map for them.");
        }

        /// The vault's own door to the line, standing against the front wall between the bays and the lounge.
        void VaultDeepDoor()
        {
            if (vaultDeep != null || !Save.gunRoom || !BeenTo(6) || Vault == null) return;
            var k = new Kit(); var steel = PocketPet.Surf.Get("brushed", "#7C848B", 1); var bronze = Shapes.Mat(Shapes.Hex("#A87B44"), 0.85f); var dark = Shapes.Mat(Shapes.Hex("#191B1F"), 0.5f); var glow = Shapes.Glow(Shapes.Hex("#E9C27A")); Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
            foreach (var s in new[] { -1, 1 }) k.Box(dark, V(s * 0.82f, 1.3f, 0.3f), V(0.24f, 2.6f, 0.6f), 0, 0.5f); k.Box(dark, V(0, 2.5f, 0.3f), V(1.88f, 0.3f, 0.6f), 0, 0.5f, true, true); k.Box(steel, V(0, 1.18f, 0.28f), V(1.42f, 2.34f, 0.1f), 0, 0.5f); foreach (var s in new[] { -1, 1 }) k.Box(glow, V(s * 0.69f, 1.18f, 0.61f), V(0.03f, 2.3f, 0.02f), 0, 0.5f, true, true); k.Box(glow, V(0, 2.34f, 0.61f), V(1.4f, 0.03f, 0.02f), 0, 0.5f, true, true);
            for (int i = 0; i < 24; i++) { float a = i * Mathf.PI / 12, b = (i + 1) * Mathf.PI / 12; k.Tube(bronze, V(Mathf.Cos(a) * 0.3f, 1.3f + Mathf.Sin(a) * 0.3f, 0.42f), V(Mathf.Cos(b) * 0.3f, 1.3f + Mathf.Sin(b) * 0.3f, 0.42f), 0.024f, 6, false); if (i % 6 == 0) k.Tube(bronze, V(0, 1.3f, 0.4f), V(Mathf.Cos(a) * 0.3f, 1.3f + Mathf.Sin(a) * 0.3f, 0.42f), 0.018f, 6, false); } k.Tube(dark, V(0, 1.3f, 0.33f), V(0, 1.3f, 0.44f), 0.06f, 12);
            var go = new GameObject("Deep Line door"); go.transform.SetParent(Vault.transform, false); go.transform.position = Vault.O + V(9, 0, 0.05f); k.Build(go.transform, "Door", true, true).transform.localPosition = Vector3.zero; Town.Sign(Vault.O + V(9, 2.86f, 0.5f), 0, "DEEP LINE", "#A5803A", 1.5f, 0.28f, go.transform);
            var box = go.AddComponent<BoxCollider>(); box.center = V(0, 1.25f, 0.3f); box.size = V(1.9f, 2.5f, 0.7f); vaultDeep = go.AddComponent<Thing>(); vaultDeep.Id = "deep_vault"; vaultDeep.Title = "Your own stop on the Deep Line"; vaultDeep.Stand = vaultDeep.Seat = Vault.O + V(9, 0, 1.7f); vaultDeep.Face = 180; Vault.Grid.Block(HouseGrid.ToCell(Vault.O + V(8.5f, 0, 0.5f))); Vault.Grid.Block(HouseGrid.ToCell(Vault.O + V(9.5f, 0, 0.5f)));
            vaultDeep.Add(new Act { Name = "Spin the wheel", Minutes = 0, OnDone = l => l.StartCoroutine(l.VaultToStop()) });
        }

        IEnumerator VaultToStop()
        {
            if (garageRide) yield break;
            garageRide = true; PlanStop("vault"); AirSounds.Under("latch", 0.9f); while (!DeepReady("vault")) yield return null;
            Save.deepStops |= 1 << DeepIndex("vault"); AirSounds.Under("door", 0.7f); MochiAway = true; WalkInto(farStop, farStop.St["way"]); garageRide = false;
        }

        void PinDeep()
        {
            Town.Pins.RemoveAll(p => p.label == "Deep Line, Pinecrest" || p.label == "Deep Line, Silver Bay");
            foreach (var s in DeepSpots) if (FoundStop(s.key)) Town.Pins.Add((new Vector2(s.x, s.z), Shapes.Hex(Workplace.DeepTo(s.key).Hex), s.key == "pine" ? "Deep Line, Pinecrest" : "Deep Line, Silver Bay"));
        }

        // ---------- The stations ----------

        float trainOpen; Workplace trainAt;

        /// The car waits with its doors open while you're near it.
        void TrainWaits(Workplace w, float dt)
        {
            if (w.DeepCar == null) return; if (trainAt != w) { trainAt = w; trainOpen = 0; w.TrainDoors(-1, 0); }
            float want = (Flat(You.transform.position) - Flat(w.St["train"].Stand)).sqrMagnitude < 6.5f * 6.5f ? 1 : 0; if (trainOpen == want) return;
            if (trainOpen == 0 || trainOpen == 1) AirSounds.Under("lift_doors", 0.45f); trainOpen = Mathf.MoveTowards(trainOpen, want, dt * 1.5f); w.TrainDoors(-1, trainOpen);
        }

        void WireTrain(Workplace w, string here) => w.St["train"].Add(new Act { Name = "Ride the Deep Line", Minutes = 0, Blocked = _ => lockedDown ? "Nothing leaves during a lockdown" : null, OnDone = l => l.DeepDial(here) });

        void WireStop(Workplace w, string key)
        {
            WireTrain(w, key); if (key == "zero") { w.St["way"].Add(new Act { Name = "Go through the steel door", Door = true, Minutes = 0, OnDone = l => l.StartCoroutine(l.ZeroIn()) }); return; }
            string name = key == "vault" ? "Go into your vault" : "Go outside";
            w.St["way"].Add(new Act { Name = name, Door = true, Minutes = 0, OnDone = l => l.DeepWayOut(key) });
        }

        void DeepDial(string here)
        {
            var items = new List<RadialDial.Item>();
            foreach (var e in Workplace.DeepEnds)
            {
                var to = e; bool at = e.Key == here, vault = e.Key == "vault", zero = e.Key == "zero", ok = zero ? Save.zeroTold || BeenTo(7) : !vault || Save.gunRoom;
                string sub = at ? "You're here" : e.Key == "ark" ? "Level 6. Garden, theater, baths, and a very thick door." : e.Key == "pine" ? "A steel door in the mountain, and then snow." : e.Key == "bay" ? "Pump room 9, and then the city." : zero ? ok ? "Past the last station on the map. Hangar Zero." : "The light for this one is painted over. Somebody on the platform might know why." : ok ? "Straight into your own vault. Nobody else has this stop." : "A stop with no name on it. It needs a hideout at the other end: the secret room off your vault.";
                items.Add(new RadialDial.Item { Label = vault ? "Your vault" : zero && !ok ? "?" : Title5(e.Name), Icon = e.Icon, Sub = sub, Current = at, Enabled = ok && !at, Tint = Shapes.Hex(e.Hex), Pick = () => StartCoroutine(DeepRide(to.Key)) });
            }
            Hud.OpenDial("The Deep Line", items, new RadialDial.Options { Icon = "railway-track", Text = Save.wanted > 0 ? "No police have ever been on this train." : null });
        }

        static string Title5(string s) => System.Globalization.CultureInfo.InvariantCulture.TextInfo.ToTitleCase(s.ToLowerInvariant());

        // ---------- The ride ----------

        /// You in the armchair, seen from across the aisle, looking the way you're going.
        void TrainFrame(Workplace w, float yaw, float sway, float ease = 1, Vector3 from = default, Quaternion was = default)
        {
            var rot = Quaternion.Euler(0, yaw, 0); var seat = w.TrainSeat(yaw); SitHere(seat, rot);
            var at = seat + rot * new Vector3(0.95f, 1.2f, -1.35f); var look = Quaternion.LookRotation(rot * new Vector3(-0.2f, -0.13f, 1), Vector3.up) * Quaternion.Euler(0, 0, sway); var cam = Rig.Cam.transform;
            if (ease < 1) cam.SetPositionAndRotation(Vector3.Lerp(from, at, ease), Quaternion.Slerp(was, look, ease)); else cam.SetPositionAndRotation(at, look); Rig.Cam.fieldOfView = 62; Rig.Focus = seat;
        }

        IEnumerator DeepRide(string key)
        {
            var from = ShopIn; if (garageRide || from == null || from.DeepCar == null) yield break;
            bool home = key == "ark"; float yaw = from == under && from.UnderLevel == 6 ? 90 : 270, back = home ? 270 : 90; BeginUnderRide(); StartCoroutine(BuildWay("undertrain"));
            float open = trainAt == from ? trainOpen : 0; if (open < 1) AirSounds.Under("lift_doors", 0.6f); yield return Over(Mathf.Max(0.05f, (1 - open) * 0.7f), t => from.TrainDoors(-1, Mathf.Lerp(open, 1, t)));
            yield return Walk(from.TrainStep, 5); yield return Walk(from.TrainAisle, 3); yield return Walk(from.TrainAisle + Quaternion.Euler(0, yaw, 0) * Vector3.back * 3.9f, 4);
            var cam = Rig.Cam.transform; Vector3 c0 = cam.position; var r0 = cam.rotation; BeltSeat(true); AirSounds.Under("lift_doors", 0.6f);
            yield return Over(0.8f, t => { from.TrainDoors(-1, 1 - t); TrainFrame(from, yaw, 0, Mathf.SmoothStep(0, 1, t), c0, r0); });
            Hud.Say(home ? "Next stop, the Ark." : key == "vault" ? "Next stop, yours." : "Next stop, " + Title5(Workplace.DeepTo(key).Name) + ".", Hud.Gold, 2.5f);
            const float leave = 5, slow = 5.5f;
            for (float t = 0; t < leave; t += Time.deltaTime) { float u = t / leave; from.MoveTrain(u * u); TrainFrame(from, yaw, 0); AirSounds.Ride("deep", 0.15f + 0.4f * u); yield return null; }
            while (underWay == null || underWay.Unfinished) { from.MoveTrain(1); TrainFrame(from, yaw, 0); yield return null; }
            // In the tunnel. What's behind you goes, and what's ahead gets put together.
            NowIn(underWay); trainAt = null; Underground = home || key == "zero";
            if (home) { TakeDown(ref farStop); farKey = ""; PlanUnder(6); } else { ClearArk(); TakeDown(ref under); PlanStop(key); }
            float v = 2 * Workplace.TrainAway / leave, end = 2 * Workplace.TrainAway / slow, gone = 0, eyes = 90; bool stop = false;
            while (!stop || v > end + 0.2f)
            {
                float dt = Mathf.Min(Time.deltaTime, 0.1f); gone += dt; stop = gone > UnderRideLeast + 2 && DeepReady(key);
                v = Mathf.MoveTowards(v, stop ? end : 46, dt * (stop ? 22 : 11)); underWay.SlideShaft(v * dt); AirSounds.Ride("deep", 0.3f + v / 66);
                if (gone > 2.6f && eyes > -60) { eyes = eyes > 80 ? 46 : eyes - v * dt; underWay.Watcher.localPosition = new Vector3(0, eyes < -46 ? -60 : 0, eyes); }
                TrainFrame(underWay, 0, Mathf.Sin(gone * 2.1f) * 0.35f * v / 46); yield return null;
            }
            var to = home ? under : farStop; NowIn(to);
            for (float t = 0; t < slow; t += Time.deltaTime) { float u = 1 - t / slow; to.MoveTrain(u * u); TrainFrame(to, back, 0); AirSounds.Ride("deep", 0.12f + 0.4f * u); yield return null; }
            to.MoveTrain(0); TrainFrame(to, back, 0); AirSounds.Ride("deep", 0); AirSounds.Under("lift_doors", 0.6f); yield return Over(0.7f, t => { to.TrainDoors(-1, t); TrainFrame(to, back, 0); });
            UnderStand(to, to.TrainAisle, 0); yield return Walk(to.TrainStep, 4); yield return Walk(to.St["train"].Stand + new Vector3(-0.5f, 0, 1.2f), 4);
            trainAt = to; trainOpen = 1; garageRide = false; TakeDown(ref underWay);
            if (key == "zero") PlanUnder(7); if (home) Arrived(6); else if (!FoundStop(key)) { Save.deepStops |= 1 << DeepIndex(key); PinDeep(); Sfx("jingle_skill", 0.5f); if (key == "zero") Toast("No posters, no bench, one steel door. Whatever is behind it wasn't meant to have visitors."); else if (key != "vault") Toast("The steel door goes out to " + Title5(Workplace.DeepTo(key).Name) + ". It opens from both sides now, even with the police behind you."); }
        }

        // ---------- The stairs down from Lost Avenue ----------

        IEnumerator MetroDown() => WindDown("metro", Vector3.forward * 1.0f, "undermetro", 6, "metro", "metro", null);
        IEnumerator MetroUp() => WindUp("metro", Vector3.forward * 1.0f, "undermetro", 5, "metro", "metro", null);
    }
}

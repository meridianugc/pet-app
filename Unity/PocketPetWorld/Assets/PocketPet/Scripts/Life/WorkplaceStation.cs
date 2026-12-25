using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The tunnel station beside the vault. One platform stands for every stop on the line: the pod leaves
    /// through the round gate, and by the time it comes back in the name on the wall is where you've got to.
    public partial class Workplace
    {
        public const float StationW = 29, StationD = 12, StationH = 4.6f;
        public const float StationDoorAt = 6f, StationDoorW = 1.6f, StationDoorH = 2.35f;   // in the vault's left wall
        const float TrackZ = 9.6f;
        /// Halfway down the dark, where the pod seems to run on while the light rings go by.
        public Vector3 PodDeep => O + V(-20f, 0, TrackZ);
        public Vector3 PodStop => O + V(15f, 0, TrackZ);
        public Vector3 PodStand => O + V(15f, 0, 6.4f);
        public Transform PodCar { get; private set; }
        public Transform PodSeat { get; private set; }
        public Thing PodThing { get; private set; }
        public Thing StationStairs { get; private set; }
        Transform podDoorL, podDoorR, gateNear, gateFar, glassDoorL, glassDoorR; readonly List<Transform> rings = new List<Transform>();
        Transform stationName; GameObject vaultShut; float ringAt;
        public Transform StationLeaf; public Thing VaultStationDoor { get; private set; }

        IEnumerator TunnelStationSteps()
        {
            var white = Shapes.Mat(Shapes.Hex("#EDEFF3"), 0.5f); var dark = Shapes.Mat(Shapes.Hex("#15181E"), 0.5f); var steel = Shapes.Mat(Shapes.Hex("#9BA2AD"), 0.85f);
            var glow = Shapes.Glow(Shapes.Hex("#E4F4FF")); var cyan = Shapes.Glow(Shapes.Hex("#5CE1E6")); var yellow = Shapes.Mat(Shapes.Hex("#F2C14E"), 0.4f);
            Enclose(new Town.RoomLook
            {
                Floor = "terrazzo", FloorHex = "#7C828C", Wall = "tile", WallHex = "#E4E7EA", Back = "slabs", BackHex = "#3A3F4A", Dado = "tile", DadoHex = "#1F5C73", DadoH = 1.05f, Trim = "#C9CED6", Frame = "#1A1C20",
                Ceil = "plaster", CeilHex = "#C9CED6", H = StationH, Lamp = "panel", Glow = "#F2F8FF", Light = "#EAF4FF", View = null, Power = 2.3f, BareLeft = true, BareRight = true, Decor = Furnish("#6B4A33", "#2B3038", "#1F5C73", "#C9CED2", "#2F3542", "#25272B", true, 1)
            }, 0, W, Doorway(3, StationDoorAt, StationDoorW, StationDoorH), Doorway(2, TrackZ, 3.6f, 3.4f));
            entryAt = O + V(W - 1.3f, 0, StationDoorAt); centerAt = O + V(W / 2, 0, 5.4f);
            yield return null;
            // Ribs arching over the platform and the track, with a light line along each.
            var k = new Kit();
            for (float x = 1.6f; x < W; x += 3.25f)
                for (int i = 0; i < 12; i++)
                {
                    float a = Mathf.PI * i / 12, b = Mathf.PI * (i + 1) / 12; var p = V(x, 2.4f + Mathf.Sin(a) * 2.05f, D / 2 - Mathf.Cos(a) * (D / 2 - 0.12f)); var q = V(x, 2.4f + Mathf.Sin(b) * 2.05f, D / 2 - Mathf.Cos(b) * (D / 2 - 0.12f));
                    k.Tube(white, p, q, 0.09f, 8); k.Tube(glow, p + V(0.1f, -0.03f, 0), q + V(0.1f, -0.03f, 0), 0.022f, 5);
                }
            foreach (float x in new[] { 1.6f, 11.35f, 21f }) { k.Cyl(steel, V(x, 0, 0.35f), 0.13f, 2.5f, 14); }
            k.Build(root, "Station ribs", false, true).transform.position = O;
            yield return null;
            // The guideway the pod floats over, and the platform edge.
            var t = new Kit();
            t.Box(dark, V(W / 2, 0.02f, TrackZ), V(W, 0.04f, 3.3f)); t.Box(steel, V(W / 2 - 1, 0.16f, TrackZ), V(W - 2, 0.26f, 0.7f)); t.Box(cyan, V(W / 2 - 1, 0.2f, TrackZ - 0.36f), V(W - 2, 0.03f, 0.02f), 0, 0.5f, true, true); t.Box(cyan, V(W / 2 - 1, 0.2f, TrackZ + 0.36f), V(W - 2, 0.03f, 0.02f), 0, 0.5f, true, true);
            t.Box(yellow, V(W / 2, 0.015f, 7.35f), V(W, 0.01f, 0.24f)); for (float x = 0.2f; x < W; x += 0.3f) t.Box(steel, V(x, 0.022f, 7.35f), V(0.1f, 0.012f, 0.1f));
            t.Box(steel, V(W - 1.5f, 0.55f, TrackZ), V(0.3f, 1.1f, 2.2f)); for (int i = 0; i < 6; i++) t.Box(i % 2 == 0 ? yellow : dark, V(W - 1.66f, 0.8f, TrackZ - 0.9f + i * 0.36f), V(0.02f, 0.36f, 0.36f));
            t.Build(root, "Guideway", false, true).transform.position = O;
            // Glass along the edge with a sliding pair where the pod's door stops.
            foreach (var (x0, x1) in new[] { (0.4f, 14.1f), (15.9f, W - 0.6f) }) for (float x = x0; x < x1 - 0.1f; x += (x1 - x0) / 5) Glass(V(x + (x1 - x0) / 10, 0.72f, 7.7f), V((x1 - x0) / 5 - 0.03f, 1.4f, 0.05f));
            glassDoorL = Pane(V(14.55f, 0, 7.7f), steel); glassDoorR = Pane(V(15.45f, 0, 7.7f), steel);
            for (int x = 0; x < (int)W; x++) for (int z = 7; z < (int)D; z++) Grid.Block(new Vector2Int((int)O.x + x, (int)O.z + z));
            yield return null;
            PodTunnel(dark, steel, glow, cyan);
            yield return null;
            BuildPod(white, dark, steel, glow, cyan);
            yield return null;

            // Benches, a map of the line, plants, the way up.
            foreach (float x in new[] { 5.2f, 9.2f, 20.8f }) { Put(new[] { "bench" }, V(x, 0, 0.75f), 0, V(1.8f, 0.85f, 0.6f)); }
            Put(new[] { "pottedPlant" }, V(7.2f, 0, 0.7f), 0, V(0.7f, 1.5f, 0.7f)); Put(new[] { "pottedPlant" }, V(26.4f, 0, 0.8f), 0, V(0.7f, 1.5f, 0.7f)); Put(new[] { "vending" }, V(23.6f, 0, 0.6f), 0, V(1.0f, 1.9f, 0.8f)); Put(new[] { "trashcan" }, V(11.8f, 0, 0.6f), 0, V(0.45f, 0.8f, 0.45f));
            var vend = Group("Vending spot", V(23.6f, 0, 0.6f)); MakeThing(vend, "stationvend", "Vending machine", V(23.6f, 0, 1.7f), 180).Add(new Act { Name = "Grab a snack · $3", Minutes = 5, Cost = 3, Main = Need.Hunger, Gain = 90, Anim = "pickup", Loop = false, Line = "B4. Always B4." });
            LineMap(V(15f, 1.75f, 0.05f), dark, steel);
            // Stairs up at the left end.
            var st = new Kit(); var step = Surf.Get("concrete", "#A8ADB5", 1);
            for (int i = 0; i < 9; i++) { st.Block(step, V(2.4f - i * 0.0f, 0, 1.0f) + V(-i * 0.24f, 0, 0), V(0.26f, 0.2f + i * 0.2f, 1.7f)); st.Box(yellow, V(2.52f - i * 0.24f, 0.2f + i * 0.2f + 0.004f, 1.0f), V(0.03f, 0.008f, 1.7f)); }
            foreach (int e in new[] { -1, 1 }) st.Tube(steel, V(2.5f, 1.05f, 1.0f + e * 0.9f), V(0.3f, 2.85f, 1.0f + e * 0.9f), 0.03f, 8); st.Box(dark, V(0.02f, 3.0f, 1.0f), V(0.03f, 2.2f, 1.7f), 0, 0.5f, true, true); st.Box(glow, V(0.05f, 4.0f, 1.0f), V(0.03f, 0.06f, 1.6f), 0, 0.5f, true, true);
            st.Build(root, "Stairs up", true, true).transform.position = O; Town.Sign(P(1.6f, 3.4f, 2.05f), 0, "WAY OUT", "#1F9D5C", 1.6f, 0.34f, root);
            for (int z = 0; z < 2; z++) for (int x = 0; x < 3; x++) Grid.Block(new Vector2Int((int)O.x + x, (int)O.z + z));
            var sg = Group("Stairs spot", V(1.4f, 0, 1.0f)); var sb = sg.AddComponent<BoxCollider>(); sb.center = V(0, 1.2f, 0); sb.size = V(2.6f, 2.4f, 1.9f);
            StationStairs = MakeThing(sg, "stationstairs", "Stairs up", V(3.6f, 0, 1.4f), 270);
            // The door to the vault: shut at stops that aren't one of your homes.
            var ex = Group("Vault door", V(W, 0, StationDoorAt)); var eb = ex.AddComponent<BoxCollider>(); eb.center = V(-0.1f, 1.2f, 0); eb.size = V(0.4f, 2.4f, 1.7f);
            Exit = MakeThing(ex, "exit", "Door to the vault", V(W - 1.3f, 0, StationDoorAt), 90);
            vaultShut = new GameObject("Shut"); vaultShut.transform.SetParent(ex.transform, false); var sh = new Kit(); sh.Box(steel, V(0.02f, StationDoorH / 2, 0), V(0.08f, StationDoorH, StationDoorW)); for (int i = 0; i < 4; i++) sh.Box(dark, V(-0.03f, 0.35f + i * 0.55f, 0), V(0.02f, 0.04f, StationDoorW - 0.2f)); sh.Build(vaultShut.transform, "Shutter", false, true);
            Town.Sign(P(W - 0.04f, StationDoorH + 0.4f, StationDoorAt), 270, "VAULT", "#5CE1E6", 1.5f, 0.32f, root);
            stationName = Group("Station name", V(0, 0, 0)).transform;
            NameStation("MAPLE LANE", "#1F5C73", true);
        }

        Transform Pane(Vector3 at, Material steel)
        {
            var h = Group("Platform door", at).transform; Town.Fit.Glazing(h, V(0, 0.72f, 0), V(0.86f, 1.4f, 0.05f)); return h;
        }

        void PodTunnel(Material dark, Material steel, Material glow, Material cyan)
        {
            var g = Group("Tunnel", V(0, 0, TrackZ)); var c = PodDeep - g.transform.position; const float L = 20f;
            var tube = new Kit(); var wall = Surf.Get("concrete", "#4A4F58", 1);
            // A round bore, the same both ways from its middle.
            const int N = 14; for (int i = 0; i < N; i++)
            {
                float a = Mathf.PI * (1.12f * i / N - 0.06f), b = Mathf.PI * (1.12f * (i + 1) / N - 0.06f); Vector3 At(float r, float x) => c + V(x, 0.55f + Mathf.Sin(r) * 2.1f, Mathf.Cos(r) * 2.1f);
                tube.Face(wall, At(a, -L), At(b, -L), At(b, L), At(a, L), V(0.4f, 0.4f, 0)); tube.Face(wall, At(a, L), At(b, L), At(b, -L), At(a, -L), V(0.4f, 0.4f, 0));
            }
            tube.Box(dark, c + V(0, 0.02f, 0), V(L * 2, 0.04f, 4.2f)); tube.Box(steel, c + V(0, 0.16f, 0), V(L * 2, 0.26f, 0.7f)); foreach (int e in new[] { -1, 1 }) tube.Box(cyan, c + V(0, 0.2f, e * 0.36f), V(L * 2, 0.03f, 0.02f), 0, 0.5f, true, true);
            tube.Build(g.transform, "Bore", false, true);
            for (int i = 0; i < 10; i++)
            {
                var r = new GameObject("Light ring").transform; r.SetParent(g.transform, false); var rk = new Kit();
                for (int j = 0; j < 16; j++) { float a = Mathf.PI * (1.1f * j / 16 - 0.05f), b = Mathf.PI * (1.1f * (j + 1) / 16 - 0.05f); rk.Tube(glow, V(0, 0.55f + Mathf.Sin(a) * 2.0f, Mathf.Cos(a) * 2.0f), V(0, 0.55f + Mathf.Sin(b) * 2.0f, Mathf.Cos(b) * 2.0f), 0.045f, 6); }
                rk.Build(r, "Ring", false, true); rings.Add(r);
            }
            for (int i = 0; i < 3; i++) { var l = new GameObject("Tunnel light").AddComponent<Light>(); l.transform.SetParent(g.transform, false); l.transform.localPosition = c + V(-9 + i * 9, 2.0f, 0); tunnelLights.Add(l); l.type = LightType.Point; l.range = 11; l.intensity = 1.8f; l.color = Shapes.Hex("#DCEBFF"); l.shadows = LightShadows.None; }
            gateNear = Gate(g.transform, c + V(L, 0, 0), steel, dark); gateFar = Gate(g.transform, c - V(L, 0, 0), steel, dark);
            ScrollRings(0);
        }

        Transform Gate(Transform parent, Vector3 at, Material steel, Material dark)
        {
            var g = new GameObject("Gate").transform; g.SetParent(parent, false); g.localPosition = at; var k = new Kit(); k.Box(dark, V(0, 1.75f, 0), V(0.16f, 3.5f, 4.3f), 0, 0.5f, true, true);
            foreach (int e in new[] { -1, 1 }) { for (int i = 0; i < 5; i++) k.Box(steel, V(e * 0.09f, 0.4f + i * 0.68f, 0), V(0.03f, 0.08f, 4.0f), 0, 0.5f, true, true); }
            k.Build(g, "Leaf", false, true); return g;
        }

        void BuildPod(Material white, Material dark, Material steel, Material glow, Material cyan)
        {
            PodCar = Group("Tunnel pod", V(15, 0, TrackZ)).transform; var k = new Kit(); const float l = 5.6f, w = 1.05f; var seat = Shapes.Mat(Shapes.Hex("#7A1F22"), 0.4f);
            // The hull: a smooth lozenge, the same at both ends, open glass from the waist up.
            Vector3 Hull(float u, float a, float grow = 0) { float f = Mathf.Pow(Mathf.Max(0, 1 - Mathf.Pow(Mathf.Abs(u), 3.2f)), 0.5f); return V(u * (l / 2 + grow), 1.18f + Mathf.Sin(a) * (0.78f + grow) * Mathf.Lerp(0.35f, 1, f), Mathf.Cos(a) * (w + grow) * Mathf.Lerp(0.16f, 1, f)); }
            const int U = 18, A = 20;
            for (int i = 0; i < U; i++) for (int j = 0; j < A; j++)
                {
                    float u0 = -1 + 2f * i / U, u1 = -1 + 2f * (i + 1) / U, a0 = 2 * Mathf.PI * j / A, a1 = 2 * Mathf.PI * (j + 1) / A; float mid = Mathf.Sin((a0 + a1) / 2);
                    if (mid > 0.12f && mid < 0.93f) continue;                                 // glass here
                    var m = mid > 0.9f ? white : mid < -0.55f ? dark : white;
                    k.Face(m, Hull(u0, a0), Hull(u0, a1), Hull(u1, a1), Hull(u1, a0), V(1, 1, 0)); k.Face(dark, Hull(u1, a0, -0.03f), Hull(u1, a1, -0.03f), Hull(u0, a1, -0.03f), Hull(u0, a0, -0.03f), V(1, 1, 0));
                }
            foreach (int e in new[] { -1, 1 }) for (int i = 1; i < U - 1; i++) { float u0 = -1 + 2f * i / U, u1 = -1 + 2f * (i + 1) / U; float a = e > 0 ? 0.13f : Mathf.PI - 0.13f; k.Tube(cyan, Hull(u0, a, 0.01f), Hull(u1, a, 0.01f), 0.014f, 5); }
            foreach (float u in new[] { -0.62f, -0.2f, 0.2f, 0.62f }) for (int j = 0; j < 10; j++) { float a = Mathf.PI * j / 10, b = Mathf.PI * (j + 1) / 10; k.Tube(steel, Hull(u, a, 0.005f), Hull(u, b, 0.005f), 0.028f, 6); }
            foreach (int e in new[] { -1, 1 }) { k.Box(glow, V(e * (l / 2 - 0.12f), 1.0f, 0), V(0.12f, 0.06f, 0.5f), 0, 0.5f, true, true); k.Box(dark, V(0, 0.42f, e * 0.5f), V(3.6f, 0.14f, 0.16f)); }
            k.Box(dark, V(0, 0.6f, 0), V(4.2f, 0.06f, 1.5f)); k.Box(seat, V(0, 0.82f, 0.42f), V(2.6f, 0.36f, 0.55f)); k.Box(seat, V(0, 1.2f, 0.72f), V(2.6f, 0.6f, 0.14f)); k.Box(glow, V(0, 1.87f, 0), V(2.6f, 0.02f, 0.12f), 0, 0.5f, true, true);
            k.Build(PodCar, "PodCar hull", true, true);
            PodSeat = new GameObject("Seat").transform; PodSeat.SetParent(PodCar, false); PodSeat.localPosition = V(0, 0.52f, 0.36f); PodSeat.localRotation = Quaternion.Euler(0, 180, 0);
            podDoorL = PodLeaf(-1, white, steel); podDoorR = PodLeaf(1, white, steel);
            var box = PodCar.gameObject.AddComponent<BoxCollider>(); box.center = V(0, 1.1f, 0); box.size = V(5.6f, 1.8f, 2.2f);
            PodThing = MakeThing(PodCar.gameObject, "pod", "Tunnel pod", V(15, 0, 6.4f), 0);
        }

        Transform PodLeaf(int e, Material white, Material steel)
        {
            var t = new GameObject("PodCar door").transform; t.SetParent(PodCar, false); t.localPosition = V(e * 0.42f, 0, -1.04f); var k = new Kit();
            k.Box(white, V(0, 0.95f, 0), V(0.82f, 0.62f, 0.05f), 0, 0.5f, true, true); foreach (int f in new[] { -1, 1 }) k.Box(steel, V(f * 0.39f, 1.42f, 0.03f), V(0.05f, 0.5f, 0.05f), 0, 0.5f, true, true); k.Build(t, "Leaf", true, true); return t;
        }

        /// The line on the wall, a dot for every kind of stop.
        void LineMap(Vector3 at, Material dark, Material steel)
        {
            var k = new Kit(); k.Box(steel, at, V(4.4f, 1.5f, 0.05f)); k.Box(dark, at + V(0, 0, 0.03f), V(4.25f, 1.36f, 0.02f)); var hues = new[] { "#5CE1E6", "#F2C14E", "#FF6F61", "#3DDC97", "#B06CFF" };
            for (int r = 0; r < 5; r++)
            {
                var m = Shapes.Glow(Shapes.Hex(hues[r])); float y = 0.5f - r * 0.25f; Vector3 a = at + V(-1.95f, y, 0.045f), b = at + V(-0.6f + r * 0.24f, y, 0.045f), c = b + V(0.4f, (r % 2 == 0 ? -0.12f : 0.12f), 0), d = V(at.x + 1.95f, c.y, a.z);
                k.Tube(m, a, b, 0.014f, 6); k.Tube(m, b, c, 0.014f, 6); k.Tube(m, c, d, 0.014f, 6);
                for (int i = 0; i < 6; i++) { var p = i < 3 ? Vector3.Lerp(a, b, i / 2f) : Vector3.Lerp(c, d, (i - 3) / 2f); k.Box(Shapes.Mat(Color.white, 0.4f), p + V(0, 0, 0.012f), V(0.07f, 0.07f, 0.01f), 0, 0.5f, true, true); }
            }
            k.Build(root, "Line map", false, true).transform.position = O;
        }

        // ---------- Moving parts ----------

        public void NameStation(string name, string hex, bool home)
        {
            for (int i = stationName.childCount - 1; i >= 0; i--) Destroy(stationName.GetChild(i).gameObject);
            float w = Mathf.Clamp(name.Length * 0.42f, 3.2f, 8.5f);
            Town.Sign(P(6.4f, 2.95f, D - 0.05f), 180, name, hex, w, 0.72f, stationName); Town.Sign(P(22.4f, 2.95f, D - 0.05f), 180, name, hex, w, 0.72f, stationName); Town.Sign(P(8.0f, 3.1f, 0.05f), 0, name, hex, w * 0.8f, 0.56f, stationName);
            vaultShut.SetActive(!home);
        }
        public void PodDoors(float open)
        {
            float k = Mathf.SmoothStep(0, 1, open) * 0.8f; podDoorL.localPosition = V(-0.42f - k, 0, -1.04f - Mathf.Min(k, 0.1f)); podDoorR.localPosition = V(0.42f + k, 0, -1.04f - Mathf.Min(k, 0.1f));
            glassDoorL.position = P(14.55f - k, 0, 7.7f - Mathf.Min(k, 0.08f)); glassDoorR.position = P(15.45f + k, 0, 7.7f - Mathf.Min(k, 0.08f));
        }
        public void StationGate(float open) { var p = gateNear.localPosition; p.y = Mathf.SmoothStep(0, 1, open) * 3.6f; gateNear.localPosition = p; gateNear.gameObject.SetActive(open < 0.99f); }
        /// The stretch between two stations has no lights.
        public void TunnelDark(bool on) { foreach (var r in rings) r.gameObject.SetActive(!on); foreach (var l in tunnelLights) l.enabled = !on; }
        readonly List<Light> tunnelLights = new List<Light>();

        /// The rings run past; meters since the last frame, positive toward the station.
        public void ScrollRings(float by)
        {
            ringAt = Mathf.Repeat(ringAt + by, 4); float x0 = PodDeep.x - (O.x);
            for (int i = 0; i < rings.Count; i++) { float x = -20 + i * 4 + ringAt; rings[i].localPosition = V(x0 + x, 0, 0); float s = Mathf.Clamp01((19.5f - Mathf.Abs(x)) / 2.5f); rings[i].gameObject.SetActive(s > 0.02f); }
        }

        // ---------- The vault's side ----------

        void StationDoors()
        {
            var steel = Surf.Get("brushed", "#6A7079", 1); var dark = Shapes.Mat(Shapes.Hex("#1B1E24"), 0.5f); var cyan = Shapes.Glow(Shapes.Hex("#5CE1E6")); float hw = StationDoorW / 2;
            var g = Group("Tunnel station door", V(0, 0, StationDoorAt)); var k = new Kit();
            foreach (int e in new[] { -1, 1 }) { k.Box(dark, V(0.03f, StationDoorH / 2, e * (hw + 0.08f)), V(0.3f, StationDoorH, 0.16f)); k.Box(cyan, V(0.19f, StationDoorH / 2, e * (hw + 0.08f)), V(0.02f, StationDoorH - 0.2f, 0.04f)); k.Box(dark, V(-0.5f, StationDoorH / 2, e * (hw + 0.1f)), V(0.9f, StationDoorH, 0.2f)); }
            k.Box(dark, V(-0.4f, StationDoorH + 0.1f, 0), V(1.2f, 0.2f, StationDoorW + 0.4f), 0, 0.5f, true, true); k.Box(dark, V(-0.5f, -0.05f, 0), V(1.1f, 0.1f, StationDoorW)); k.Build(g.transform, "Frame", true, true);
            StationLeaf = new GameObject("Leaf").transform; StationLeaf.SetParent(g.transform, false); var d = new Kit(); d.Box(steel, V(0, StationDoorH / 2, 0), V(0.08f, StationDoorH, StationDoorW)); for (int r = 0; r < 4; r++) d.Box(dark, V(0.045f, 0.35f + r * 0.55f, 0), V(0.02f, 0.04f, StationDoorW - 0.2f)); d.Box(cyan, V(0.05f, 1.3f, 0), V(0.02f, 0.5f, 0.08f)); d.Build(StationLeaf, "Leaf", true, true);
            Town.Sign(P(0.05f, StationDoorH + 0.4f, StationDoorAt), 90, "TUNNEL LINE", "#1F5C73", 1.7f, 0.3f, root);
            var box = g.AddComponent<BoxCollider>(); box.center = V(0.05f, 1.2f, 0); box.size = V(0.5f, 2.4f, StationDoorW);
            VaultStationDoor = MakeThing(g, "stationdoor", "Tunnel station", V(1.4f, 0, StationDoorAt), 270);
        }
        public float StationDoorOpen { get; private set; }
        public void SetStationDoor(float open) { StationDoorOpen = open; StationLeaf.localPosition = V(-0.12f, 0, Mathf.SmoothStep(0, 1, open) * (StationDoorW + 0.02f)); }
    }
}

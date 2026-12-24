using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// More Pump &amp; Go stations all over the map (Maple City, the Stack, Silver Bay, Palm Shores,
    /// Pinecrest...). The world is built first; then we walk every street looking for an empty,
    /// flat spot beside it, away from corners, buildings, lots and water, and drop a station
    /// there: canopy, two pump islands, a little shop and the tall price sign.
    public partial class Town
    {
        /// Every place you can fill up (the first is the original Pump &amp; Go on Main Street).
        public readonly List<Rect> GasZones = new List<Rect>();
        public readonly List<Vector3> GasStops = new List<Vector3>();   // a spot to drop a towed car at each one

        public bool AtPump(Vector2 q)
        {
            foreach (var g in GasZones) if (g.Contains(q)) return true;
            return false;
        }

        /// The nearest station's drop-off spot and the yaw to park at.
        public (Vector3 at, float yaw) NearestGas(Vector3 p)
        {
            int best = 0; float bd = float.MaxValue;
            for (int i = 0; i < GasStops.Count; i++) { float d = (GasStops[i] - p).sqrMagnitude; if (d < bd) { bd = d; best = i; } }
            if (GasStops.Count == 0) return (new Vector3(52, 0, -49), 90);
            return (GasStops[best], gasYaw[best]);
        }

        readonly List<float> gasYaw = new List<float>();

        const float PadLong = 26f, PadDeep = 15f;

        /// Finds spots and builds the stations. Call once everything else in the world exists.
        public int AddGasStations(List<Rect> carSolids)
        {
            var near = new List<int>();
            int built = 0;
            // Redline Dragway has its own, in the paddock beside the way in (facing the pits).
            BuildGasStation(new Road { Name = "Paddock", Horizontal = true, At = 438, From = -320, To = -250, Width = 4 }, -290, -1, carSolids);
            built++;
            // ...and one on the way in to Eastgate Field, just off the boulevard.
            BuildGasStation(Roads.Find(o => o.Name == "Airfield Road"), FieldGasX, -1, carSolids);
            built++;
            const float Step = 340f;
            var cands = new List<(Road r, float s, float d)>();
            for (float ax = World.xMin + Step / 2; ax < World.xMax; ax += Step)
                for (float az = -880 + Step / 2; az < World.yMax; az += Step)
                {
                    var anchor = new Vector2(ax, az);
                    cands.Clear();
                    foreach (var r in Roads)
                    {
                        if (r.Highway || r.Sky || r.Mountain || r.Wide) continue;
                        for (float s = r.From + 22; s <= r.To - 22; s += 6)
                        {
                            var c = r.Horizontal ? new Vector2(s, r.At) : new Vector2(r.At, s);
                            float d = (c - anchor).magnitude;
                            if (d <= 160) cands.Add((r, s, d));
                        }
                    }
                    cands.Sort((a, b) => a.d.CompareTo(b.d));
                    bool done = false;
                    foreach (var (r, s, _) in cands)
                    {
                        foreach (int side in new[] { 1, -1 })
                            if (GasSpotOk(r, s, side, carSolids, near)) { BuildGasStation(r, s, side, carSolids); built++; done = true; break; }
                        if (done) break;
                    }
                }
            return built;
        }

        Rect GasPad(Road r, float s, int side, out Vector3 center, out float yaw)
        {
            float off = r.Width / 2 + Sidewalk + 0.4f + PadDeep / 2;
            if (r.Horizontal)
            {
                center = new Vector3(s, 0, r.At + side * off);
                yaw = side > 0 ? 0 : 180;
                return new Rect(s - PadLong / 2, center.z - PadDeep / 2, PadLong, PadDeep);
            }
            center = new Vector3(r.At + side * off, 0, s);
            yaw = side > 0 ? 90 : 270;
            return new Rect(center.x - PadDeep / 2, s - PadLong / 2, PadDeep, PadLong);
        }

        bool GasSpotOk(Road r, float s, int side, List<Rect> carSolids, List<int> near)
        {
            var pad = GasPad(r, s, side, out var center, out _);
            var room = Rect.MinMaxRect(pad.xMin - 1.5f, pad.yMin - 1.5f, pad.xMax + 1.5f, pad.yMax + 1.5f);
            if (!World.Contains(new Vector2(room.xMin, room.yMin)) || !World.Contains(new Vector2(room.xMax, room.yMax))) return false;
            // Spread out over the map.
            foreach (var g in GasZones) if ((g.center - pad.center).magnitude < 260) return false;
            // Not at a corner.
            foreach (var n in Nodes)
            {
                if ((r.Horizontal ? n.H : n.V) != r) continue;
                var other = r.Horizontal ? n.V : n.H;
                if (Mathf.Abs((r.Horizontal ? n.P.x : n.P.z) - s) < other.Width / 2 + PadLong / 2 + 10) return false;
            }
            // Flat, dry ground, out of the dunes, the mountains and off every deck.
            foreach (var p in new[] { pad.center, pad.min, pad.max, new Vector2(pad.xMin, pad.yMax), new Vector2(pad.xMax, pad.yMin) })
            {
                var v = new Vector3(p.x, 0, p.y);
                if (Mathf.Abs(GroundY(p.x, p.y, 0)) > 0.05f) return false;
                if (p.x < Mtn.East && !Mtn.Valley.Contains(p)) return false;
                if (Dunes.OnSand(v) || BoatWater(v)) return false;
                if (p.y < SandEdge + 30) return false;
                if ((p - Mtn.LakeC).magnitude < Mtn.LakeR.x + 25) return false;
            }
            foreach (var o in Roads) if (o.Area.Overlaps(room)) return false;
            foreach (var x in Solids) if (x.Overlaps(room)) return false;
            foreach (var x in carSolids) if (x.Overlaps(room)) return false;
            foreach (var x in Parking) if (x.Overlaps(room)) return false;
            foreach (var x in Roofs) if (x.foot.Overlaps(room)) return false;
            foreach (var m in Map) if (m.layer >= 2 && m.area.Overlaps(room)) return false;
            // Leave named places alone (lots for sale, businesses, homes).
            foreach (var pin in Pins) if ((pin.at - pad.center).magnitude < 40) return false;
            // Nothing standing there: trees, benches, fences, anything.
            FeetIn(room, 0, near, 140);
            return near.Count == 0 && !UprightIn(room);
        }

        static readonly string[] GasNames = { "Pump & Go" };

        void BuildGasStation(Road r, float s, int side, List<Rect> carSolids)
        {
            var pad = GasPad(r, s, side, out var center, out float yaw);
            var g = new GameObject("Pump & Go station").transform;
            g.SetParent(root, false);
            g.position = center;
            g.rotation = Quaternion.Euler(0, yaw, 0);
            Look.Ground(root, pad, 0.025f, Look.Concrete(0.3f), "Station pad");
            // A driveway apron across the sidewalk so it reads as an entrance.
            var apron = r.Horizontal
                ? Rect.MinMaxRect(pad.xMin + 1, side > 0 ? r.At + r.Width / 2 : pad.yMax, pad.xMax - 1, side > 0 ? pad.yMin : r.At - r.Width / 2)
                : Rect.MinMaxRect(side > 0 ? r.At + r.Width / 2 : pad.xMax, pad.yMin + 1, side > 0 ? pad.xMin : r.At - r.Width / 2, pad.yMax - 1);
            Look.Ground(root, apron, 0.03f, Look.Concrete(0.3f), "Station apron");
            Map.Add((pad, MapLot, 2));
            Pins.Add((pad.center, Shapes.Hex("#FFD166"), "Pump & Go"));

            var red = Shapes.Mat(Shapes.Hex("#E2463A"), 0.5f);
            var whiteRoof = Shapes.Mat(Shapes.Hex("#F6F4F0"), 0.4f);
            var dark = Shapes.Mat(Shapes.Hex("#2A2F38"), 0.5f);
            var glass = Shapes.Mat(Shapes.Hex("#8FB8D8"), 0.9f);
            // Local frame: x runs along the street, -z faces it.
            const float cz = -1.5f;
            var solidsHere = new List<Rect>();
            void Solid(Vector3 local, float sx, float sz)
            {
                var a = g.TransformPoint(local - new Vector3(sx / 2, 0, sz / 2));
                var b = g.TransformPoint(local + new Vector3(sx / 2, 0, sz / 2));
                solidsHere.Add(Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.z, b.z), Mathf.Max(a.x, b.x), Mathf.Max(a.z, b.z)));
            }
            foreach (var x in new[] { -6.5f, 6.5f })
                foreach (var z in new[] { cz - 2.5f, cz + 2.5f })
                {
                    Shapes.RoundedBox(g, new Vector3(x, 2.4f, z), new Vector3(0.45f, 4.8f, 0.45f), whiteRoof, "Column", false, 0.08f);
                    Solid(new Vector3(x, 0, z), 0.6f, 0.6f);
                }
            Shapes.RoundedBox(g, new Vector3(0, 5.0f, cz), new Vector3(16, 0.5f, 8.5f), whiteRoof, "Canopy", false, 0.1f);
            Shapes.RoundedBox(g, new Vector3(0, 5.0f, cz - 4.27f), new Vector3(16.05f, 0.55f, 0.06f), red, "Stripe", false, 0.02f);
            Shapes.RoundedBox(g, new Vector3(0, 5.0f, cz + 4.27f), new Vector3(16.05f, 0.55f, 0.06f), red, "Stripe", false, 0.02f);
            foreach (var x in new[] { -4.5f, 0f, 4.5f })
            {
                var glow = Shapes.Box(g, new Vector3(x, 4.73f, cz), new Vector3(2.6f, 0.03f, 6f), Shapes.Glow(Shapes.Hex("#FFF6E0")), "Panel");
                LampGlows.Add(glow.GetComponent<Renderer>());
            }
            var light = new GameObject("Canopy light").AddComponent<Light>();
            light.transform.SetParent(g, false);
            light.transform.localPosition = new Vector3(0, 4.4f, cz);
            light.type = LightType.Point; light.range = 14; light.intensity = 1.2f; light.color = Shapes.Hex("#FFF1D6");
            StreetLights.Add(light);
            // Two pump islands, pumps on both sides, under the canopy (islands run toward the street).
            foreach (var x in new[] { -3f, 3f })
            {
                Shapes.RoundedBox(g, new Vector3(x, 0.12f, cz), new Vector3(1.1f, 0.24f, 4.2f), Look.Concrete(1), "Island", false, 0.06f);
                foreach (var z in new[] { cz - 1.1f, cz + 1.1f })
                {
                    var pump = new GameObject("Pump").transform;
                    pump.SetParent(g, false);
                    pump.localPosition = new Vector3(x, 0.24f, z);
                    Shapes.RoundedBox(pump, new Vector3(0, 0.85f, 0), new Vector3(0.75f, 1.7f, 0.55f), red, "Body", false, 0.08f);
                    Shapes.RoundedBox(pump, new Vector3(0, 1.75f, 0), new Vector3(0.8f, 0.2f, 0.6f), whiteRoof, "Top", false, 0.05f);
                    Shapes.Box(pump, new Vector3(0.38f, 1.25f, 0), new Vector3(0.02f, 0.35f, 0.4f), Shapes.Glow(Shapes.Hex("#9FE8FF")), "Screen");
                    Shapes.Box(pump, new Vector3(-0.38f, 1.25f, 0), new Vector3(0.02f, 0.35f, 0.4f), Shapes.Glow(Shapes.Hex("#9FE8FF")), "Screen");
                    Shapes.Cylinder(pump, new Vector3(0.42f, 0.8f, 0.15f), new Vector3(0.08f, 0.2f, 0.08f), dark, "Nozzle");
                }
                Solid(new Vector3(x, 0, cz), 1.1f, 4.2f);
            }
            // The shop at the back: walls, a glass front facing the pumps, a red band and a lit sign.
            const float sz = 5.0f;
            Shapes.RoundedBox(g, new Vector3(0, 1.8f, sz + 0.6f), new Vector3(11, 3.6f, 3.2f), Shapes.Mat(Shapes.Hex("#EDE7DC"), 0.3f), "Station shop", false, 0.08f);
            Shapes.Box(g, new Vector3(0, 1.4f, sz - 1.02f), new Vector3(7.5f, 2.2f, 0.06f), glass, "Shop glass");
            Shapes.Box(g, new Vector3(3.2f, 1.1f, sz - 1.04f), new Vector3(1.1f, 2.1f, 0.06f), dark, "Shop door");
            Shapes.Box(g, new Vector3(0, 3.35f, sz - 1.03f), new Vector3(11.05f, 0.5f, 0.08f), red, "Shop band");
            Shapes.Box(g, new Vector3(0, 3.7f, sz + 0.6f), new Vector3(11.3f, 0.15f, 3.5f), dark, "Shop roof");
            var shopLight = Shapes.Box(g, new Vector3(0, 2.7f, sz - 1.0f), new Vector3(7.2f, 0.05f, 0.1f), Shapes.Glow(Shapes.Hex("#FFF1CF")), "Window light");
            LampGlows.Add(shopLight.GetComponent<Renderer>());
            Sign(g.TransformPoint(new Vector3(0, 3.35f, sz - 1.1f)), yaw + 180, "Pump & Go", "#E2463A", 4.6f, 0.9f, g);
            Solid(new Vector3(0, 0, sz + 0.6f), 11.2f, 3.4f);
            // Ice chest and an air pump out front of the shop.
            Shapes.RoundedBox(g, new Vector3(-4.4f, 0.5f, sz - 1.6f), new Vector3(1.4f, 1.0f, 0.8f), Shapes.Mat(Shapes.Hex("#3C7DD9"), 0.4f), "Ice chest", false, 0.06f);
            Shapes.RoundedBox(g, new Vector3(5.2f, 0.6f, sz - 1.6f), new Vector3(0.5f, 1.2f, 0.4f), red, "Air pump", false, 0.05f);
            // Tall price sign by the street.
            Shapes.Cylinder(g, new Vector3(11.5f, 3.2f, -PadDeep / 2 + 1.2f), new Vector3(0.22f, 3.2f, 0.22f), Pole, "Sign post");
            float price = 3.29f + (GasZones.Count % 5) * 0.1f;
            Sign(g.TransformPoint(new Vector3(11.5f, 6.8f, -PadDeep / 2 + 1.2f)), yaw + 180, "Pump & Go  $" + price.ToString("0.00"), "#E2463A", 4.2f, 1.1f, g);
            Solid(new Vector3(11.5f, 0, -PadDeep / 2 + 1.2f), 0.6f, 0.6f);

            foreach (var x in solidsHere) if (!Small(x) && Mathf.Min(x.width, x.height) > 0.7f) { Solids.Add(x); carSolids.Add(x); }   // props are pass-through; only the shop stops you
            // Where you can fill up: the lanes under the canopy.
            var z0 = g.TransformPoint(new Vector3(-9.5f, 0, cz - 4.5f)); var z1 = g.TransformPoint(new Vector3(9.5f, 0, cz + 4.5f));
            GasZones.Add(Rect.MinMaxRect(Mathf.Min(z0.x, z1.x), Mathf.Min(z0.z, z1.z), Mathf.Max(z0.x, z1.x), Mathf.Max(z0.z, z1.z)));
            GasStops.Add(g.TransformPoint(new Vector3(-6f, 0, cz - 4.3f)));
            gasYaw.Add(yaw + 90);
        }
    }
}

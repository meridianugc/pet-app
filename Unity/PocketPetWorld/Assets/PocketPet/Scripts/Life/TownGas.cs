using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Where the gas stations stand: the one on Main Street, the drag strip's, Eastgate Field's, the two truck
    /// stops, and more wherever there's room. The world is built first; then we walk every street looking for an
    /// empty, flat spot beside it, away from corners, buildings, lots and water. What a station looks like is in
    /// TownGasLook.cs, the shop you walk into in TownGasShop.cs, filling up in LifeGas.cs.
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

        // A full station has its shop behind the pumps; on a shallow lot the shop stands beside them.
        const float PadLong = 26f, PadDeep = 15f, FullLong = 31f, FullDeep = 23f;

        /// Stations with a place of their own, laid out with the rest of the town and built with the others.
        readonly List<(Vector3 at, float yaw, GasLayout plan, int look, string name)> gasPlans = new List<(Vector3, float, GasLayout, int, string)>();
        public readonly List<string> GasReport = new List<string>();

        /// Finds spots and builds the stations. Call once everything else in the world exists.
        public int AddGasStations(List<Rect> carSolids)
        {
            var near = new List<int>();
            foreach (var p in gasPlans) BuildStation(p.at, p.yaw, p.plan, p.look, p.name, carSolids);
            int built = gasPlans.Count;
            // Redline Dragway has its own, in the paddock beside the way in (facing the pits).
            StationBy(new Road { Name = "Paddock", Horizontal = true, At = 438, From = -320, To = -250, Width = 4 }, -290, -1, false, carSolids);
            built++;
            // ...and one on the way in to Eastgate Field, just off the boulevard.
            StationBy(Roads.Find(o => o.Name == "Airfield Road"), FieldGasX, -1, false, carSolids);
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
                    foreach (bool full in new[] { true, false })
                    {
                        foreach (var (r, s, _) in cands)
                        {
                            foreach (int side in new[] { 1, -1 })
                                if (GasSpotOk(r, s, side, full, carSolids, near)) { StationBy(r, s, side, full, carSolids); built++; done = true; break; }
                            if (done) break;
                        }
                        if (done) break;
                    }
                }
            // The mountain town, the beach and the desert each get one of their own kind, wherever the others went.
            // Two roads can share a name, so they're picked by where they run. The later line is the second choice.
            var own = new[]
            {
                new[] { ("Elk Street", ElkX, 225f, 225f, 1, true) },
                new[] { ("Harbor Avenue", 720f, -508f, -488f, 1, true), ("Bluff Road", -460f, -560f, -500f, -1, true) },
                new[] { ("Dune Road", Dunes.RoadZ, -194f, -192f, 1, false) },   // the corner by the rental shack; the buggies park across the road
            };
            foreach (var picks in own)
            {
                string first = null; bool done = false;
                foreach (var (name, at, from, to, side, full) in picks)
                {
                    var r = Roads.Find(o => o.Name == name && Mathf.Abs(o.At - at) < 0.5f && o.From < from && o.To > from);
                    if (r == null) { first ??= "no road there"; continue; }
                    for (int i = 0; i <= 10 && !done; i++)
                    {
                        float s = Mathf.Lerp(from, to, i / 10f); string why = GasSpotBlocked(r, s, side, full, carSolids, near); first ??= why;
                        if (why == null) { StationBy(r, s, side, full, carSolids); built++; done = true; }
                    }
                    if (done) break;
                }
                if (!done) GasReport.Add("NO SPOT on " + picks[0].Item1 + ": " + first);
            }
            return built;
        }

        /// What's in the way of a lot beside a road that was picked by hand, or null.
        string GasSpotBlocked(Road r, float s, int side, bool full, List<Rect> carSolids, List<int> near)
        {
            var pad = GasPad(r, s, side, full, out _, out _); var room = Rect.MinMaxRect(pad.xMin - 0.5f, pad.yMin - 0.5f, pad.xMax + 0.5f, pad.yMax + 0.5f);
            foreach (var o in Roads) if (o != r && o.Area.Overlaps(room)) return "road " + o.Name;
            foreach (var x in Solids) if (x.Overlaps(room)) return "solid " + x;
            foreach (var x in carSolids) if (x.Overlaps(room)) return "car solid " + x;
            foreach (var x in Roofs) if (x.foot.Overlaps(room)) return "roof " + x.foot;
            foreach (var m in Map) if (m.layer >= 2 && m.area.Overlaps(room)) return "lot " + m.area;
            // The strip along the road doesn't count: snowbanks and street lamps come in long pieces that reach past where they stand.
            var inner = r.Horizontal
                ? Rect.MinMaxRect(room.xMin, room.yMin + (side > 0 ? 4 : 0), room.xMax, room.yMax - (side > 0 ? 0 : 4))
                : Rect.MinMaxRect(room.xMin + (side > 0 ? 4 : 0), room.yMin, room.xMax - (side > 0 ? 0 : 4), room.yMax);
            FeetIn(inner, 0, near, 140);
            // Nor do pieces over 30 m: the pines and their snow are one shape per 70 m of valley, trees or no trees. Buildings that long are solid, and checked above.
            near.RemoveAll(i => feet[i].R.width > 30 || feet[i].R.height > 30);
            if (near.Count == 0) return null;
            string all = ""; foreach (int i in near) all += feet[i].Name + " " + feet[i].R + "; ";
            return all;
        }

        Rect GasPad(Road r, float s, int side, bool full, out Vector3 center, out float yaw)
        {
            float wide = full ? FullLong : PadLong, deep = full ? FullDeep : PadDeep, off = r.Width / 2 + Sidewalk + 0.4f + deep / 2;
            if (r.Horizontal)
            {
                center = new Vector3(s, 0, r.At + side * off);
                yaw = side > 0 ? 0 : 180;
                return new Rect(s - wide / 2, center.z - deep / 2, wide, deep);
            }
            center = new Vector3(r.At + side * off, 0, s);
            yaw = side > 0 ? 90 : 270;
            return new Rect(center.x - deep / 2, s - wide / 2, deep, wide);
        }

        void StationBy(Road r, float s, int side, bool full, List<Rect> carSolids)
        {
            var pad = GasPad(r, s, side, full, out var center, out float yaw);
            // A driveway across the sidewalk so it reads as an entrance.
            var apron = r.Horizontal
                ? Rect.MinMaxRect(pad.xMin + 1, side > 0 ? r.At + r.Width / 2 : pad.yMax, pad.xMax - 1, side > 0 ? pad.yMin : r.At - r.Width / 2)
                : Rect.MinMaxRect(side > 0 ? r.At + r.Width / 2 : pad.xMax, pad.yMin + 1, side > 0 ? pad.xMin : r.At - r.Width / 2, pad.yMax - 1);
            Look.Ground(root, apron, 0.03f, Look.Concrete(0.3f), "Station apron");
            BuildStation(center, yaw, full ? GasLayout.Full : GasLayout.Compact, LookFor(center), "Pump & Go", carSolids);
        }

        /// Every part of the map has its own kind of station.
        static int LookFor(Vector3 p)
        {
            if (StripArea.Contains(new Vector2(p.x, p.z)) || p.x > LoopE + 12) return GasBay;
            if (p.x < Mtn.East + 20) return GasPine;
            if (p.z < LoopS - 14) return GasBeach;
            if (p.x < LoopW - 10) return GasDesert;
            return GasCity;
        }

        bool GasSpotOk(Road r, float s, int side, bool full, List<Rect> carSolids, List<int> near)
        {
            var pad = GasPad(r, s, side, full, out var center, out _);
            var room = Rect.MinMaxRect(pad.xMin - 1.5f, pad.yMin - 1.5f, pad.xMax + 1.5f, pad.yMax + 1.5f);
            if (!World.Contains(new Vector2(room.xMin, room.yMin)) || !World.Contains(new Vector2(room.xMax, room.yMax))) return false;
            // Spread out over the map.
            foreach (var g in GasZones) if ((g.center - pad.center).magnitude < 260) return false;
            // Not at a corner.
            foreach (var n in Nodes)
            {
                if ((r.Horizontal ? n.H : n.V) != r) continue;
                var other = r.Horizontal ? n.V : n.H;
                if (Mathf.Abs((r.Horizontal ? n.P.x : n.P.z) - s) < other.Width / 2 + (full ? FullLong : PadLong) / 2 + 10) return false;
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
    }
}

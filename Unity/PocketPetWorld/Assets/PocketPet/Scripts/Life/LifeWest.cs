using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Getting to the West and back, and putting its pieces up round you. There's no loading: the land is laid out
    /// while you drive up to the tunnel, and the road goes on over there while you're under the ground.
    public partial class Life
    {
        const float WestNear = 620, WestDrop = 900;
        readonly Stack<IEnumerator> westSteps = new Stack<IEnumerator>(); readonly System.Diagnostics.Stopwatch westClock = new System.Diagnostics.Stopwatch();
        /// The longest single step of each kind of piece, in ms (test tours).
        static readonly Dictionary<string, float> WestSlow = new Dictionary<string, float>();
        bool westWhole; public static float WestWorst; public int WestUp { get; private set; }

        /// Everywhere worth finding, in shore metres. The map file (Maps/west.json) has the same list: bake it again when this changes.
        static void WestSpots(System.Action<string, float, float, float, float> spot)
        {
            spot("Santa Monica Pier", 0, West.PierY, -60, 270); spot("Pacific Wheel", 14, West.PierY, -200, 90); spot("Venice Boardwalk", 790, 0, -7, 270); spot("Venice Canals", 950, 0, 107, 270); spot("Third Street Promenade", -120, West.TownY, 214, 0); spot("Santa Monica Place", -28, West.TownY, 208.8f, 0); MalibuSpots(spot); LaSpots(spot); ValleySpots(spot); DesertSpots(spot); TexasSpots(spot); MountainSpots(spot); GasSpots(spot); spot("Palisades Village", -1295, West.BluffY, 250, 0); spot("Palisades Park", -350, West.TownY, 50, 270); spot("Pacific Palisades", -1300, West.BluffY, West.C(-1300) + 78, 270); spot("Will Rogers Beach", -1100, 0, West.C(-1100) - 60, 270); spot("Venice Fishing Pier", West.FishX, 0, -9, 270); spot("Marina del Rey", 1108, 0, 250, 90); spot("Beverly Hills", -868, West.TownY, 1671, 180);
        }

        /// Lays out the land (instant), then makes the ground and the far city, a little at a time.
        IEnumerator BuildWest(Abroad.Land land)
        {
            if (land.Root == null) { land.Root = new GameObject("The West").transform; land.Root.SetParent(transform, false); }
            land.Root.gameObject.SetActive(Abroad.Here == land); land.Built = true; westWhole = false;
            PocketPet.Surf.Warm("concrete", "slabs", "asphalt", "marks", "grass", "stucco", "brick", "plaster", "siding", "shingle", "rooftile", "ashlar", "timber", "boards", "brushed", "corrugated", "gravel", "dirt", "paving", "marble", "terrazzo", "planks");
            West.Road.Quick = false; Town.WestStage = "plan of the land"; var plan = West.PlanSteps(land); while (plan.MoveNext()) yield return null; West.Road.Quick = true; yield return null; land.Arrive = West.W(14, West.TownY, 57); land.ArriveYaw = 270; Town.WestStage = "plan of the pieces"; plan = Town.PlanWestSteps(); while (plan.MoveNext()) yield return null; yield return null;
            WestSpots((n, x, y, z, yaw) => land.Spots.Add((n, West.W(x, y, z), yaw)));
            WireCliffHouse(land); WireWestEstate(land); yield return null;
            yield return Town.WestGround(land.Root); westWhole = true;
        }

        static bool Advance(Stack<IEnumerator> s)
        {
            Pace.Begin();
            while (s.Count > 0) { var top = s.Peek(); if (!top.MoveNext()) { s.Pop(); continue; } if (top.Current is IEnumerator inner) { s.Push(inner); continue; } return true; }
            return false;
        }

        /// Every frame, at home and there. True when it moved you through the tunnel.
        bool WestDrive(Vector3 me)
        {
            var land = Abroad.Coast; bool there = Abroad.Here == land; float gap = there ? 0 : Abroad.Here != null || Inside || suitOn && !SuitHeadsWest ? 1e6f : (Flat(me) - Flat(WestDive.Mouth)).magnitude;
            if (!there && gap > WestDrop) { if (land.Built) { westSteps.Clear(); westNear.Clear(); westPieces = 0; Abroad.Unload(land); } return false; }
            if (!land.Built) { if (gap > (suitOn ? WestNear + 250 : WestNear)) return false; westSteps.Clear(); westWhole = false; westSteps.Push(BuildWest(land)); }
            bool moved = false;
            if (!suitOn && !there && gap < 260 && WestDive.InTube(me.x, me.z, out _) && WestDive.In(me) > WestDive.Out && me.y < 2) { while (!westWhole && Advance(westSteps)) { } CrossOver(land, WestDive.By); moved = there = true; me += WestDive.By; }
            else if (!suitOn && there && West.TubeEnd - (me.x - West.O.x) < WestDive.Back && Abroad.TunnelAt(me) != null) { CrossOver(null, -WestDive.By); WestPeopleTick(false, me); WestSittersTick(false, me); WestSkiTick(false, me); StudioTick(false, me); OddJobsTick(false, me); BallTick(false, me); WestRideTick(false, me); return true; }
            // Coming up to the tunnel, what stands at its far end goes up first.
            var at = there ? me : West.W(West.TubeX, 0, West.PortalZ - 20); float budget = InClouds ? Mathf.Clamp(Time.unscaledDeltaTime * 600, 28, 80) : there ? westWhole ? 2.6f : 8 : suitOn ? 6 : gap < 350 ? 7 : 3;
            westClock.Restart(); float t0 = Time.realtimeSinceStartup;
            while (westSteps.Count > 0 && westClock.Elapsed.TotalMilliseconds < budget) { double was = westClock.Elapsed.TotalMilliseconds; Advance(westSteps); if (Shooting) SlowStep("land: " + Town.WestStage, (float)(westClock.Elapsed.TotalMilliseconds - was)); }
            if (westWhole || there) WestParcelsTick(at, there, budget);
            WestWorst = Mathf.Max(WestWorst, (float)westClock.Elapsed.TotalMilliseconds);
            if (there) { Town.WestTick(Rig.Cam.transform.position); MileTick(); } WestPeopleTick(there, me); WestSittersTick(there, me); WestSkiTick(there, me); StudioTick(there, me); OddJobsTick(there, me); BallTick(there, me); WestRideTick(there, me);
            return moved;
        }

        /// The nearest missing piece gets this frame's time; one that's far behind you comes down.
        /// Somewhere far off the story is about to look at: it's put up too, a little at a time, before the camera goes there.
        Vector3? westLook;
        /// The garage an elevator is on its way to: it may not be put away while you're still in the room upstairs, which is nowhere near it.
        Vector3? westRide;
        void WestParcelsTick(Vector3 at, bool there, float budget)
        {
            var keep = garageRide && westRide != null ? westRide : westLook;
            // Which way you're going, and where you'll be in three seconds: what stands there is as near as what stands here.
            float dt = Mathf.Max(Time.deltaTime, 0.001f); var step = Flat(at - westWas); westWas = at; if (step.magnitude > 20) { step = Vector3.zero; westPace = Vector3.zero; westNearAt = Vector3.one * 1e9f; } westPace = Vector3.Lerp(westPace, step / dt, Mathf.Min(1, dt * 2)); var soon = at + Vector3.ClampMagnitude(westPace * 3, 160);
            // Of the ten thousand pieces only those round here are looked at every frame.
            if (westPieces != Town.WestParcels.Count || westPieces > 0 && westFirst != Town.WestParcels[0] || keep != null || Flat(at - westNearAt).sqrMagnitude > 900)
            {
                westPieces = Town.WestParcels.Count; westFirst = westPieces > 0 ? Town.WestParcels[0] : null; westNearAt = at; westNear.Clear();
                foreach (var p in Town.WestParcels) if (p.Root != null || p.Far(at) < p.Up + 200 || keep != null && p.Far(keep.Value) < p.Up) westNear.Add(p);
            }
            float best = 0; Town.Parcel Next()
            {
                Town.Parcel next = null; best = 1e9f;
                foreach (var p in westNear)
                {
                    if (p.Ready) continue; float d = p.Far(at); if (keep != null) d = Mathf.Min(d, p.Far(keep.Value) + 40); if (d >= p.Up) continue;
                    float need = Mathf.Min(d, p.Far(soon)) - p.First + (p.Root != null ? -25 : 0); if (need < best) { best = need; next = p; }
                }
                return next;
            }
            Town.Parcel gone = null; float far = 0; int up = 0;
            foreach (var p in westNear) { if (p.Ready) up++; if (p.Root == null) continue; float d = p.Far(at); if (keep != null) d = Mathf.Min(d, p.Far(keep.Value) + 40); if (d > p.Up + 130 && d - p.Up > far) { far = d - p.Up; gone = p; } }
            WestUp = up; if (gone != null) Town.ParcelDown(gone);
            var now = Next(); if (now == null) return;
            // The closer the missing piece, the more of the frame it gets. It never waits for a kit being worked out: that's on another core.
            budget = Mathf.Max(budget, best < 30 ? there ? 9 : 5 : best < 110 ? there ? 6 : 4 : 0);
            Pace.Aside = !AsideOff; Pace.Waiting = false;
            try
            {
                while (now != null && westClock.Elapsed.TotalMilliseconds < budget)
                {
                    double was = westClock.Elapsed.TotalMilliseconds; string name = now.Name; bool whole = Town.ParcelStep(now); if (whole) Settle(now);
                    float took = (float)(westClock.Elapsed.TotalMilliseconds - was); if (Shooting) SlowStep(System.Text.RegularExpressions.Regex.Replace(name, "[0-9]+", "").Trim(), took);
                    if (whole) now = Next(); if (Pace.Waiting) break;
                }
            }
            finally { Pace.Aside = false; Pace.Waiting = false; }
        }
        Vector3 westWas, westPace, westNearAt = Vector3.one * 1e9f; int westPieces; Town.Parcel westFirst; readonly List<Town.Parcel> westNear = new List<Town.Parcel>();
        /// Everything on the main thread again (to compare).
        public static bool AsideOff;

        static void SlowStep(string name, float took) { if (!WestSlow.TryGetValue(name, out float worst) || took > worst) WestSlow[name] = took; }

        void Settle(Town.Parcel p) { var land = Abroad.Coast; p.Root.SetParent(land.Root, true); Town.FileParcel(p, land); if (p.Ramp != null) WireBasements(true); }

        /// Tests and arrivals out of nowhere: everything round a spot at once.
        void WestRush(Vector3 at, float within = 1e6f)
        {
            while (!westWhole && Advance(westSteps)) { }
            foreach (var p in Town.WestParcels) { float d = p.Far(at); if (d > p.Up + 130 && p.Root != null) Town.ParcelDown(p); if (d > Mathf.Min(p.Up, within) || p.Ready) continue; while (!Town.ParcelStep(p)) { } Settle(p); }
        }

        /// The change itself: you, your car and the camera move by the same amount, mid-tunnel, at speed.
        void CrossOver(Abroad.Land to, Vector3 by)
        {
            var coast = Abroad.Coast; if (InCar && MyCar != null) MyCar.transform.position += by;
            You.transform.position += by; Abroad.Feet = InCar && MyCar != null ? MyCar.transform.position.y : SandFeet.Ground(You.transform.position); if (Mochi != null && !Mochi.Riding) Mochi.transform.position += by;
            Abroad.Here = to; Save.abroad = to == null ? "" : to.Id; coast.Root.gameObject.SetActive(to == coast); Rig.Carry(by); Rig.Bounds = Town.CamBounds; Physics.SyncTransforms();
            if (to == coast && Save.First("west")) Toast("Santa Monica. The Pacific Coast Highway starts at the end of the tunnel.");
        }

        /// Loading a save made over there: your car waits at the curb by the pier.
        void ParkInWest() { WestRush(MePos, 160); Abroad.Feet = West.TownY; if (MyCar == null) return; if (CarBays.ById(Save.carGarage) is Basement g && g.West && g.Valid(Save.carBay)) { MyCar.transform.SetPositionAndRotation(g.BaySpot(Save.carBay), Quaternion.Euler(0, g.BayYaw(Save.carBay), 0)); MyCar.Stop(); PlaceCarThing(); return; } MyCar.transform.SetPositionAndRotation(West.W(-14, West.TownY, 69.5f), Quaternion.Euler(0, 0, 0)); MyCar.Stop(); PlaceCarThing(); }
    }

    public partial class Town
    {
        /// The ground and the horizon, in the parcels' way of building (their own root, moved into place).
        public IEnumerator WestGround(Transform land)
        {
            foreach (var make in new System.Func<Town, IEnumerator>[] { t => t.WestLandSteps(t.root), t => t.EastLandSteps(t.root), t => t.WestFarSteps(t.root) })
            {
                var p = new Parcel { Name = "The West's land", Make = make, At = West.W(0, 0, 0), Yaw = West.Yaw }; westAlways.Add(p);
                while (!ParcelStep(p)) yield return null; p.Root.SetParent(land, true);
            }
            foreach (var q in WestParcels) if (q.Ready) q.Shown?.Invoke(q, true);
        }
        readonly List<Parcel> westAlways = new List<Parcel>();

        /// The first time a parcel is up, its walls and its place on the map stay known. Trunks and posts stop nobody.
        public void FileParcel(Parcel p, Abroad.Land l)
        {
            if (p.Filed) return; p.Filed = true;
            foreach (var r in p.Solids) if (r.width >= 1 || r.height >= 1) l.Solid(p.W(r), p.At.y + p.Lo, p.At.y + p.Hi);
            foreach (var r in p.Firm) l.Solid(p.W(r), p.At.y + p.Lo, p.At.y + p.Hi);
            foreach (var r in p.Parking) l.Parking.Add(p.W(r));
            foreach (var (r, c, n) in p.Map) l.Map.Add((p.W(r), c, n));
        }

        /// The land is being let go: everything in it with it.
        public void WestDown()
        {
            foreach (var p in WestParcels) { ParcelDown(p); p.Filed = false; } foreach (var p in westAlways) ParcelDown(p); westAlways.Clear(); westFar.Clear(); farTowns.Clear(); farTownOf.Clear(); farRows.Clear(); farRowOf.Clear(); westStands.Clear(); WestDaylight = null;
        }
    }
}

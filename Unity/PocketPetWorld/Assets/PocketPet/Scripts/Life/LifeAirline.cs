using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Your airline in the world: it runs at the pace you work at, planes on a trip are really gone from their stands, and the
    /// ones that leave or come home while you're near taxi, take off and land outside. What it's about is in Airline.cs, the
    /// people in AirLives.cs, the map and the wheel in LifeAirlineMap.cs.
    public partial class Life
    {
        Airline airline;
        public Airline Air
        {
            get
            {
                if (airline != null && airline.A == Save.airline) return airline; Save.airline ??= new AirlineSave(); foreach (var p in Save.planes) { p.slots ??= new List<AirSlot>(); p.land ??= ""; if (p.trip != null && (p.trip.route <= 0 || p.trip.mine && !p.trip.there)) p.trip = null; }
                var a = new Airline { A = Save.airline, Planes = Save.planes }; airline = a;
                a.Stage = () => Mathf.Max(1, FieldTier); a.Base = BaseOf; a.Busy = AirBusy; a.Month = () => Season.Plain ? 6 : Season.Now.Month; a.Rush = () => !Season.Plain && Season.Dressed != Season.Day.None;
                a.Tower = p => AtcHelp(p);
                a.Storm = () => { if (Season.Plain) return 0; var k = Weather.Of(Save.day); return k == Weather.Kind.Blizzard ? 0.85f : k == Weather.Kind.Snowfall ? 0.35f : k == Weather.Kind.Hail || k == Weather.Kind.Wind ? 0.3f : k == Weather.Kind.Fog ? 0.2f : k == Weather.Kind.Shower ? 0.08f : 0; };
                a.Say = (key, from, text) => { if (!airQuiet) Notify(key, from, text, null, null, 5); }; a.Ask = AirAsks; a.PayOut = n => { Save.fieldEarned += n; airOwed += n; }; a.Left = AirLeft; a.Home = AirHome; a.Taken = TakePrize; a.Lost = AirLost; a.Night = NightSold; a.Busted = NightBusted; return a;
            }
        }
        string AirName => string.IsNullOrEmpty(Save.airline.name) ? "EASTGATE AIR" : Save.airline.name;
        bool AirOn => OwnField && Save.airline != null && Save.airline.open;
        bool airQuiet; int airOwed; float airOwedAt;

        static string BaseOf(OwnedPlane p) => !string.IsNullOrEmpty(p.land) ? "" : PocketPet.Town.FieldArea.Contains(new Vector2(p.x, p.z)) ? "EAS" : "MPL";
        bool AirBusy(OwnedPlane p) => flight != null && flight.Own == p || inCabin != null && inCabin.St.Own == p || p.shopDay > Save.day || airMoving.Contains(p.tail) || !string.IsNullOrEmpty(p.land) || p.trip != null && p.trip.mine;
        /// Out on a trip with your crew: not on her stand, and not yours to fly until she's back.
        bool AirAway(OwnedPlane p) => p != null && (p.trip != null && p.trip.route > 0 && !p.trip.mine || airMoving.Contains(p.tail));

        /// Why this plane can't work this route, counting where she lives and what else is on her wheel.
        string AirNo(OwnedPlane p, AirRoute r)
        {
            var no = Air.Cannot(p.Spec, r); if (no != null) return no; if (p.slots.Count > 0) { var o = Air.Route(p.slots[0].route); if (o != null && o.from != r.from) return "She works out of " + o.A.Name + ". Clear her wheel to move her."; }
            if (BaseOf(p) != r.from && r.from == "EAS" && FieldSpot(p) == null) return p.Spec.Length > 42 ? "Too big for the stands at Eastgate. Fly her from Maple." : "Every stand at Eastgate is taken."; return null;
        }
        /// The crew flies her over to the airport the route starts from.
        void AirMove(OwnedPlane p, AirRoute r)
        {
            if (BaseOf(p) == r.from || BaseOf(p) == "") return; var to = r.from == "EAS" ? FieldSpot(p) : HomeOf(p); if (to == null) return; var st = stood.Find(s => s.Own == p); if (st != null) Unstand(st); p.At = to.Value.at; p.yaw = to.Value.yaw; if (st != null) { st.At = p.At; st.Yaw = p.yaw; } stoodFor = null;
        }

        /// Work time, so a day on the wheel is about forty minutes of play, and a night's sleep is a night.
        void AirlineTick(float minutes)
        {
            if (Town == null) return; AirWallTick(); if (!AirOn) return; airQuiet = minutes > 5; Air.Run(minutes); airQuiet = false;
            // What it made comes to you once in a while, not in a shower of small change.
            if (airOwed > 0 && Time.unscaledTime > airOwedAt && !Hud.Covered && (You.Current == null || !You.Current.Act.Asleep)) { int n = airOwed; airOwed = 0; airOwedAt = Time.unscaledTime + 60; Earn(n, AirName); }
        }

        // ---------- What they ask you ----------

        readonly Dictionary<string, AirAsk> airAsks = new Dictionary<string, AirAsk>();
        void AirAsks(AirAsk a)
        {
            if (airAsks.Count > 5) { string old = null; foreach (var k in airAsks.Keys) { old = k; break; } var gone = airAsks[old]; airAsks.Remove(old); gone.Lapse?.Invoke(); } string key = a.Key; airAsks[key] = a; Notify(key, a.From, a.Text, "Answer", () => AirAnswer(key), 8, () => airAsks.ContainsKey(key));
        }
        void AirAnswer(string key)
        {
            if (!airAsks.TryGetValue(key, out var a)) return; var items = new List<RadialDial.Item>(); foreach (var w in a.Ways) { var way = w; items.Add(new RadialDial.Item { Label = w.Label, Sub = w.Sub, Icon = w.Icon, Tag = w.Cost > 0 ? "$" + w.Cost.ToString("N0") : null, Enabled = w.Cost <= 0 || Funds >= w.Cost, Pick = () => { airAsks.Remove(key); if (way.Cost > 0) Spend(way.Cost, AirName); string end = way.Pick(); if (!string.IsNullOrEmpty(end)) { Air.News(end); Notify(key + "end", AirName, end, null, null, 7); } if (!Shooting) Save.Write(); } }); }
            Hud.OpenDial(a.From, items, new RadialDial.Options { Icon = a.Icon, Text = a.Text, Confirm = true });
        }

        // ---------- Out the window ----------

        readonly HashSet<string> airMoving = new HashSet<string>(); readonly List<(OwnedPlane p, bool out1)> airQueue = new List<(OwnedPlane, bool)>();
        bool AirNear(OwnedPlane p, float r) { var me = InPlane && flyer != null ? flyer.Pos : InCar && MyCar != null ? MyCar.transform.position : You.transform.position; return Abroad.Here == null && Flat(p.At - me).magnitude < r; }
        void AirLeft(OwnedPlane p, AirTrip t) { var st = stood.Find(s => s.Own == p); if (st != null && st.Up && !airQuiet && !Hud.Covered && AirNear(p, 650) && FieldTier >= 2 | BaseOf(p) == "MPL") { airMoving.Add(p.tail); StartCoroutine(AirGo(p, st, true)); } else if (st != null) Unstand(st); }
        void AirHome(OwnedPlane p, AirTrip t) { p.fuel = 1; if (t.mine || airQuiet || Hud.Covered || airMoving.Contains(p.tail) || !AirNear(p, 900) || !(FieldTier >= 2 || BaseOf(p) == "MPL")) return; airMoving.Add(p.tail); StartCoroutine(AirGo(p, stood.Find(s => s.Own == p), false)); }

        int airRunBusy;       // one plane at a time on a runway: bit 1 Eastgate, bit 2 Maple
        IEnumerator AirGo(OwnedPlane p, Stood st, bool leaving)
        {
            bool east = BaseOf(p) == "EAS"; int bit = east ? 1 : 2; float wait = 0; while ((airRunBusy & bit) != 0 || east && fieldTraffic != null || InPlane && AirNear(p, 900)) { wait += Time.deltaTime; if (wait > 150) { airMoving.Remove(p.tail); if (leaving && st != null) Unstand(st); yield break; } yield return null; }
            airRunBusy |= bit; if (east) fieldNextTraffic = Time.time + 90; var s = p.Spec; bool small = Airline.Small(s); float roll = small ? 7 : 8, fast = Mathf.Clamp(Airline.Legs(s.Id).kmh * 0.085f, 34, 74); var at = p.At; var q = Quaternion.Euler(0, p.yaw, 0); var face = q * Vector3.forward; var dock = DockOf(p);
            // In the plane's order: her stand, out in front of it, the taxiway, the runway.
            var pts = new List<Vector3>(); var sp = new List<float>(); var back = new HashSet<int>(); void A(float x, float y, float z, float v) { pts.Add(V3(x, y, z)); sp.Add(v); } void Put(Vector3 v, float speed) => A(v.x, v.y, v.z, speed); Transform pl;
            if (leaving)
            {
                if (st == null || !st.Up) { airRunBusy &= ~bit; airMoving.Remove(p.tail); yield break; }
                // On a freezing day she's sprayed first, or nobody goes anywhere.
                if (!small && !Season.Plain && (Season.Deep > 0.15f || Season.Freezing(Save.day))) yield return AirIce(p, st);
                Unstand(st); pl = Airframe.Parked(transform, s.Name, at, p.yaw, s, p.Paint); Put(at, 1.5f);
                if (east)
                {
                    int t = FieldTier; float tx = TaxiX(t), x = PocketPet.Town.FieldRunX, z0 = RunZ0(t), z1 = Mathf.Max(RunOut(t), at.z + 60); A(Mathf.Lerp(at.x, tx, 0.5f), 0, at.z, 4); A(tx - 4, 0, at.z + 8, roll); A(tx, 0, at.z + 30, roll); A(tx, 0, z1 - 20, roll); A(x - 6, 0, z1 - 6, 6); A(x + 3, 0, z1 - 14, 5); A(x, 0, z1 - 34, 6); A(x, 0, z1 - 210, fast * 0.6f); A(x, 0, z1 - 430, fast * 0.95f); A(x, 26, z0 - 10, fast * 1.1f); A(x, 95, 330, fast * 1.2f); A(x + 40, 230, -300, fast * 1.25f);
                }
                else if (dock != null)
                {
                    // Pushed back onto the lane, west and north round to the long runway, off to the east.
                    float x = OnTheLane(dock).at.x, z = OnTheLane(dock).at.z, run = PocketPet.Town.LongZ, tx = PocketPet.Town.LongTaxiX; back.Add(0); A(x, 0, z, 2.5f); if (dock.Yaw != 90) { A(x - 14, 0, z, 4); A(LaneWest + 14, 0, z, 14); } A(LaneWest, 0, z + 16, 9); A(LaneWest, 0, PocketPet.Town.TaxiZ - 10, 12); A(LaneWest - 16, 0, PocketPet.Town.RunwayZ, 9); A(tx + 16, 0, PocketPet.Town.RunwayZ, 12); A(tx, 0, PocketPet.Town.RunwayZ + 16, 9); A(tx, 0, run - 16, 15); A(tx + 10, 0, run - 3, 7); A(tx + 34, 0, run, 9);
                    A(tx + 240, 0, run, fast * 0.6f); A(tx + 470, 0, run, fast * 0.95f); A(tx + 830, 24, run, fast * 1.1f); A(tx + 1310, 95, run, fast * 1.2f); A(tx + 2010, 230, run + 60, fast * 1.25f);
                }
                else
                {
                    const float Lane = 1688, Run = PocketPet.Town.LongZ; float Out = at.x < 1072 ? PocketPet.Town.FleetOutX : 1360; float lead = Mathf.Abs(face.z) > 0.5f ? at.x : 1490; if (Mathf.Abs(face.z) > 0.5f) A(at.x, 0, Mathf.Lerp(at.z, Lane, 0.6f), 3); else A(1496, 0, at.z, 4); float dir = Mathf.Sign(Out - lead); A(lead + dir * 16, 0, Lane, 5); if (Mathf.Abs(Out - lead) > 50) A(Out - dir * 16, 0, Lane, roll); A(Out, 0, Lane - 18, roll); A(Out, 0, Run + 46, roll); A(Out - 8, 0, Run + 8, 6); A(Out - 34, 0, Run, 8); A(Out - 230, 0, Run, fast * 0.6f); A(Out - 460, 0, Run, fast * 0.95f); A(Out - 820, 24, Run, fast * 1.1f); A(Out - 1300, 95, Run, fast * 1.2f); A(Out - 2000, 230, Run + 60, fast * 1.25f);
                }
            }
            else
            {
                Vector3 way = face * Mathf.Min(22, 12 + s.NoseD);
                if (east)
                {
                    int t = FieldTier; float tx = TaxiX(t), x = PocketPet.Town.FieldRunX, z0 = RunZ0(t); A(x, 250, z0 - 1500, fast * 1.2f); A(x, 120, z0 - 800, fast * 1.1f); A(x, 42, z0 - 280, fast); A(x, 7, z0 - 20, fast * 0.9f); A(x, 0, z0 + 90, fast * 0.85f); float stop = Mathf.Min(RunZ1(t) - 60, Mathf.Max(z0 + (small ? 260 : 470), Mathf.Min(at.z - 60, RunOut(t) - 30))); if (stop - z0 > 700) A(x, 0, z0 + 480, 30); A(x, 0, stop, 11); A(x - 6, 0, stop + 16, roll); A(tx, 0, stop + 26, roll); float dz = Mathf.Sign(at.z - stop - 26); A(tx, 0, at.z - dz * 14, roll); A(tx - 3, 0, at.z + dz * 5, 4);
                }
                else if (dock != null)
                {
                    float x = OnTheLane(dock).at.x, z = OnTheLane(dock).at.z, run = PocketPet.Town.LongZ, tx = PocketPet.Town.LongTaxiX; A(3000, 260, run, fast * 1.2f); A(2200, 120, run, fast * 1.1f); A(1680, 38, run, fast); A(1440, 5, run, fast * 0.9f); A(1320, 0, run, fast * 0.85f); A(700, 0, run, 34); A(tx + 60, 0, run, 14); A(tx, 0, run - 18, 9); A(tx, 0, PocketPet.Town.RunwayZ + 16, 15); A(tx + 16, 0, PocketPet.Town.RunwayZ, 9); A(LaneWest - 14, 0, PocketPet.Town.RunwayZ, 12); A(LaneWest, 0, PocketPet.Town.TaxiZ, 9); if (dock.Yaw == 90) A(LaneWest, 0, z + 20, 9); else { A(LaneWest, 0, z + 16, 12); A(LaneWest + 16, 0, z, 9); A(x - 18, 0, z, 12); }
                }
                else
                {
                    const float Lane = 1688, Run = PocketPet.Town.LongZ; float Out = at.x < 1072 ? PocketPet.Town.FleetOutX : 1360; A(-1700, 260, Run, fast * 1.2f); A(-900, 120, Run, fast * 1.1f); A(-380, 38, Run, fast); A(-140, 5, Run, fast * 0.9f); A(-20, 0, Run, fast * 0.85f); A(Mathf.Min(420, Out - 460), 0, Run, 34); A(Out - 120, 0, Run, 16); A(Out - 22, 0, Run + 3, 8); A(Out, 0, Run + 34, roll); A(Out, 0, Lane - 18, roll); bool tall = Mathf.Abs(face.z) > 0.5f; float lead = tall ? at.x : 1490, dir = Mathf.Sign(lead - Out); A(Out + dir * 16, 0, Lane, 6); if (Mathf.Abs(lead - Out) > 40) A(lead - dir * 6, 0, Lane, roll); if (!tall) A(1494, 0, Mathf.Lerp(Lane, at.z, 0.5f), 4);
                }
                // Past her stand, then a tug pushes her in tail first. At a gate she noses in.
                int turn = pts.Count; if (dock != null) { Put(at - face * 14, 4); Put(at, 1.2f); } else { Put(at + way * 1.5f + (east ? Vector3.zero : Vector3.zero), 2.5f); back.Add(turn); Put(at + way * 0.6f, 2); back.Add(turn + 1); Put(at, 1); } pl = Airframe.Parked(transform, s.Name, pts[0], 0, s, p.Paint); pl.rotation = Quaternion.LookRotation(Flat(pts[1] - pts[0]));
            }
            var hum = pl.gameObject.AddComponent<AudioSource>(); hum.clip = s.Power == AirSpec.Drive.Nose || s.Props ? CarSound.Clip("propeller") : AirSounds.Clip("takeoff"); hum.spatialBlend = 1; hum.minDistance = 26; hum.maxDistance = 900; hum.rolloffMode = AudioRolloffMode.Logarithmic; hum.loop = true; hum.volume = 0; if (hum.clip != null) hum.Play(); var last = pl.position;
            yield return FlyAlong(pl, pts, sp, null, back, () => { float v = (pl.position - last).magnitude / Mathf.Max(0.001f, Time.deltaTime); last = pl.position; hum.volume = Mathf.MoveTowards(hum.volume, Mathf.Clamp01(0.12f + v / fast * 0.8f) * 0.8f, Time.deltaTime * 0.5f); hum.pitch = Mathf.Lerp(0.7f, 1.05f, v / fast); });
            if (pl != null) FreePlane(pl); airRunBusy &= ~bit; airMoving.Remove(p.tail); stoodDue = 0;
        }

        /// The de-icing truck: a man in a bucket, orange steam down both wings, twelve seconds of it.
        IEnumerator AirIce(OwnedPlane p, Stood st)
        {
            var s = p.Spec; var truck = new GameObject("De-icing truck").transform; truck.SetParent(transform, false); var q = Quaternion.Euler(0, p.yaw, 0); float high = Mathf.Max(4.2f, s.WingY + 3.4f); var from = p.At + q * V3(s.Span + 4, 0, s.Z(s.WingD) + 9); truck.SetPositionAndRotation(from, q * Quaternion.Euler(0, 180, 0)); Material M(string hex, float shine = 0.4f) => Shapes.Mat(Shapes.Hex(hex), shine);
            var k = new Kit { Chart = true }; var cab = M("#F2F2EC"); var dark = M("#22272D"); var band = M("#E8742A"); k.Box(cab, V3(0, 1.5f, 2.6f), V3(2.3f, 1.9f, 1.9f)); k.Box(dark, V3(0, 1.9f, 3.57f), V3(2.0f, 0.8f, 0.04f)); k.Box(dark, V3(0, 0.62f, 0), V3(2.2f, 0.3f, 7.0f)); k.Tube(cab, V3(0, 1.75f, -3.1f), V3(0, 1.75f, 1.2f), 0.95f, 18); k.Box(band, V3(0, 1.75f, -1), V3(1.94f, 0.3f, 4.2f)); foreach (int e in new[] { -1, 1 }) foreach (float z in new[] { 2.5f, -1.4f, -2.5f }) k.Tube(dark, V3(e * 0.85f, 0.48f, z), V3(e * 1.15f, 0.48f, z), 0.48f, 16);
            k.Cyl(band, V3(0, 2.6f, -0.4f), 0.4f, 0.5f, 14); var tip = V3(3.4f, high, 0.4f); k.Tube(band, V3(0, 3.0f, -0.4f), tip - V3(0, 0.3f, 0), 0.16f, 10, true, 0.11f); k.Box(cab, tip + V3(0, 0.05f, 0), V3(1.0f, 1.0f, 1.0f)); k.Dome(G("#FFB02E"), V3(0, 2.46f, 2.6f), 0.14f, 0.16f, 12, 4); k.Build(truck, "Truck", true, true);
            var man = Avatar.Spawn(truck, "Worker_Male", 2, 1, 107, 1, "Ice man"); man.transform.localPosition = tip + V3(0, 0.35f, 0); man.transform.localRotation = Quaternion.Euler(0, 90, 0); var fog = Mist(truck, 1.1f, 3.2f, 1.5f, -0.6f, 90, 0.5f); fog.transform.localPosition = tip + V3(0.8f, 0.6f, 0); fog.transform.localRotation = Quaternion.Euler(12, 90, 0); var look = fog.main; look.startSpeed = 6; look.startColor = new Color(1, 0.86f, 0.7f, 0.5f); var rate = fog.emission; rate.rateOverTime = 45; fog.Play();
            for (float t = 0; t < 12 && AirNear(p, 700); t += Time.deltaTime) { truck.position = from + q * V3(0, 0, -t * 0.9f); yield return null; } foreach (var f in truck.GetComponentsInChildren<MeshFilter>()) if (f.sharedMesh != null && f.sharedMesh.name == Kit.KitMesh) Destroy(f.sharedMesh); Destroy(truck.gameObject);
        }
        static Material G(string hex) => Shapes.Glow(Shapes.Hex(hex));

        // ---------- The board in the hall ----------

        /// The next flights out, the way the board says them.
        string AirBoard()
        {
            var list = new List<(int wait, string line)>(); foreach (var p in Save.planes) if (p.slots != null) foreach (var s in p.slots) { var r = Air.Route(s.route); if (r == null || r.from != "EAS") continue; int wait = (s.at - Air.Minute + 1440) % 1440; list.Add((wait, r.B.Name + "  ·  " + (p.trip != null && p.trip.route == r.id && p.trip.late > 0 ? "delayed" : wait < 40 ? "boarding" : Clock(s.at)))); }
            list.Sort((a, b) => a.wait.CompareTo(b.wait)); if (list.Count == 0) return null; string all = ""; for (int i = 0; i < Mathf.Min(4, list.Count); i++) all += (i > 0 ? "   |   " : "") + list[i].line; return all;
        }
        static string Clock(int minute) { int h = minute / 60 % 24, m = minute % 60; return (h % 12 == 0 ? 12 : h % 12) + ":" + m.ToString("00") + (h < 12 ? " AM" : " PM"); }
    }
}

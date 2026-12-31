using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace PocketPet
{
    /// The test tours of the cities you reach by rail (EuroCity.cs). "euroflorence", "euromilan", "euronaples": pictures of the
    /// station, every sight, the streets and the city from the air, what can be reached, what it costs, and the city's map
    /// file (map.txt). "traincross": from Rome to Florence with every meter of the way, then on to the other cities.
    /// "trainnorth": the same through Sweden and over the sound to Copenhagen, and the night train to Kiruna and back.
    public partial class Life
    {
        IEnumerator EuroCityShots(Func<string, float, IEnumerator> snap, string folder, EuroCity city)
        {
            var log = new System.Text.StringBuilder(); int shot = 1500 + EuroCity.All.IndexOf(city) * 40; void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "city-report.txt"), log.ToString()); }
            Hud.CloseModal(); You.ResetAll(); if (InCar) ExitCar(); SetSpeed(1); Save.day = 8; Save.minute = 13 * 60; Save.wanted = 0;
            var land = LandOf(city.Id); float began = Time.realtimeSinceStartup, worst = 0; var watch = StartCoroutine(Worst()); IEnumerator Worst() { yield return null; while (true) { yield return null; worst = Mathf.Max(worst, Time.unscaledDeltaTime); } }
            yield return BuildLand(land, null); StopCoroutine(watch); Abroad.Here = land; Save.abroad = land.Id; land.Root.gameObject.SetActive(true); Note($"{land.Name} built in {Time.realtimeSinceStartup - began:0.0} s, longest frame {worst * 1000:0} ms, {PerfLog.UsedGb:0.00} GB used, {Abroad.MemMB} MB reserved"); DoorChecks(land, log);
            File.WriteAllText(Path.Combine(folder, "map.txt"), JsonUtility.ToJson(ReadLand(land, city.Doors)));
            foreach (var home in land.Spots) Note($"    spot {home.name}: {home.at.x - land.Origin.x:0},{home.at.z - land.Origin.y:0}");
            IEnumerator Look(string name, Vector3 eye, Vector3 target, float fov, float hour)
            {
                Save.minute = hour * 60; var back = eye; You.ResetAll(); You.Grid = null; You.Place(new Vector3(back.x, Abroad.H(back.x, back.z), back.z), 0); You.Look.gameObject.SetActive(false); Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null; Rig.Focus = target; Rig.Cam.fieldOfView = fov; Rig.Cam.nearClipPlane = 0.3f; Rig.Cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(target - eye)); yield return null;
                Abroad.Stream(back, true); PocketPet.Town.EuroRush = true; for (int i = 0; i < 400; i++) { PocketPet.Town.EuroTick(land, back, false); if (!PocketPet.Town.EuroBusy) break; if (i % 4 == 3) yield return null; } PocketPet.Town.EuroRush = false; yield return snap(shot++ + "-" + name, 1.2f); You.Look.gameObject.SetActive(true);
            }
            float sx = city.StationAt.x, sz = city.StationAt.y; Vector3 W(float x, float y, float z) => land.W(x, Abroad.H(land.Origin.x + x, land.Origin.y + z) + y, z); euroTime = 12;
            if (city.Rails) { yield return Look("station-front", W(sx + 22, 1.7f, sz - 112), W(sx, 10, sz - 46), 76, 13); yield return Look("station-hall", W(sx - 30, 1.7f, sz - 38), W(sx + 14, 7, sz - 18), 80, 13); yield return Until2(() => EuroReady, 60);
            yield return Look("station-platforms", W(sx, 1.7f, sz + 3), W(sx, 3.4f, sz + 40), 78, 13); yield return Look("station-tracks", W(sx - 16, 5, sz + 172), W(sx, 5, sz + 110), 66, 13); yield return Look("station-tunnel", W(sx + 6.5f, 2.4f, sz + 300), W(sx, 4, sz + 416), 60, 13); yield return Look("station-air", W(sx + 120, 70, sz - 150), W(sx, 5, sz + 40), 60, 16.6f); }
            yield return Look("city-air", W(-420, 170, -640), W(20, 0, 20), 62, 16.6f); yield return Look("city-air-back", W(430, 150, 560), W(-60, 0, -80), 62, 10);
            foreach (var (name, at, yaw) in land.Spots)
            {
                if (name == land.Airport) continue; var turn = Quaternion.Euler(0, yaw, 0); string plain = ""; foreach (char c in name.ToLowerInvariant()) plain += c < 128 && char.IsLetterOrDigit(c) ? c : '-'; var eye = new Vector3(at.x, Abroad.H(at.x, at.z) + 1.7f, at.z);
                yield return Look(plain, eye, eye + turn * new Vector3(0, 6, 30), 78, 13); yield return Look(plain + "-back", eye, eye + turn * new Vector3(0, 4, -30), 78, 13);
            }
            int walks = 0; foreach (var (a, b) in city.Strolls) { if (walks++ == 4) break; var m = Vector3.Lerp(a, b, 0.3f); yield return Look("street-" + walks, m + Vector3.up * 1.7f, b + Vector3.up * 5, 74, walks == 4 ? 21.3f : 13); }
            foreach (var c in city.Counters) if (c.at.Ok) { var out2 = Quaternion.Euler(0, c.at.Face, 0) * Vector3.back; yield return Look("shop", c.at.Stand + out2 * 5 + Vector3.up * 1.7f, c.at.Door + Vector3.up * 2.2f, 74, 13); break; }
            foreach (var d in city.Doors) if (d.Value.Ok) { var out2 = Quaternion.Euler(0, d.Value.Face, 0) * Vector3.back; yield return Look("home", d.Value.Stand + out2 * 7 + Vector3.up * 1.7f, d.Value.Door + Vector3.up * 3, 74, 13); break; }
            int more = 0; void Test(string what, bool ok) { if (!ok) more++; Note((ok ? "ok    " : "FAIL  ") + what); } if (city is Paris) yield return ParisShots(Look, Test, W); if (city is Riviera) yield return RivieraShots(Look, Test, W, snap); if (city is Zermatt) yield return ZermattShots(Look, Test, W, snap); if (city is Chamonix) yield return AlpsShots(Look, Test, W, snap); if (city is London) yield return LondonShots(Look, Test, W, snap); if (city is Tokyo) yield return TokyoShots(Look, Test, W, snap); if (city is Hakone) yield return HakoneShots(Look, Test, W, snap); if (city is Garmisch) yield return GarmischShots(Look, Test, W, snap); if (city is Zurich) yield return VaultShots(Look, Test); if (city is Vienna) { yield return WheelRound(Test, snap, 2164, 50); yield return OperaShots(Look, Test, snap); } if (city is Salzburg) yield return SalzburgShots(Look, Test, snap); if (city is NewYork) yield return NewYorkShots(Look, Test, snap); if (city is Dubai) yield return DubaiShots(Look, Test, snap); if (city is Barcelona) yield return BarcelonaShots(Look, Test, snap); if (city is Madrid) yield return MadridShots(Look, Test, snap); if (city is Seville) yield return SevilleShots(Look, Test, snap); if (city is Ibiza) yield return IbizaShots(Look, Test, snap); if (city is Lisbon) yield return LisbonShots(Look, Test, snap); if (city is Porto) yield return PortoShots(Look, Test, snap); if (city is Oslo) yield return OsloShots(Look, Test, snap); if (city is Bergen) yield return BergenShots(Look, Test, snap); if (city is Helsinki) yield return HelsinkiShots(Look, Test, snap); if (city is Reykjavik) yield return ReykjavikShots(Look, Test, snap); if (city is Athens) yield return AthensShots(Look, Test, snap); if (city is Santorini) yield return SantoriniShots(Look, Test, snap); if (city is Dubrovnik) yield return DubrovnikShots(Look, Test, snap); if (city is Belgrade) yield return BelgradeShots(Look, Test, snap); if (city is Bucharest) yield return BucharestShots(Look, Test, snap); if (city is Istanbul) yield return IstanbulShots(Look, Test, snap); if (city is Capital capital) yield return CapitalShots(capital, Look, Test, snap); if (city is Krakow) yield return KrakowShots(Look, Test, snap); if (city is Warsaw) yield return WarsawShots(Look, Test, snap); if (city is Budapest) yield return BudapestShots(Look, Test, snap); if (city is Prague) yield return PragueShots(Look, Test, snap); if (city is Inverness) yield return HighlandShots(Look, Test, W); if (city.Parties.Count > 0) yield return PartyShots(city, Test, snap);
            Rig.Cam.fieldOfView = 60; Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Hud.Root.gameObject.SetActive(true); You.Place(land.Arrive, land.ArriveYaw); Rig.Snap(); yield return null; Abroad.Stream(land.Arrive, true); OpenMap(); yield return snap(shot++ + "-map", 1.5f); Hud.CloseModal(); OpenTravelApp(); yield return snap(shot++ + "-travel", 1.5f); Hud.CloseModal();
            // On foot from the square to both platforms.
            var line = land.Line; int bad = 0; for (int t = 0; t < 2 && line != null; t++) { You.Place(line.Stops[0].Front, 0); yield return null; var to = line.Stops[0].Places[t]; You.WalkTo(to); float best = 1e9f, time = 0; while (time < 60 && best >= 1.5f) { time += Time.deltaTime; best = Mathf.Min(best, Flat(You.transform.position - to).magnitude); yield return null; } if (best >= 1.5f) bad++; Note((best < 1.5f ? "ok    " : "FAIL  ") + $"walked from the square to platform {t + 1}" + (best < 1.5f ? "" : $", got to {You.transform.position.x - land.Origin.x - sx:0.0},{You.transform.position.z - land.Origin.y - sz:0.0} from the tracks")); }
            Note($"{PerfLog.UsedGb:0.00} GB used, {Abroad.MemMB} MB reserved at the end, worst street step {PocketPet.Town.EuroWorst:0} ms"); bad += more; Note(bad == 0 ? "PASS" : "FAILED: " + bad);
        }

        static IEnumerator Until2(Func<bool> done, float limit) { float c = 0; while (!done() && c < limit) { c += Time.unscaledDeltaTime; yield return null; } }

        IEnumerator EuroCrossShots(Func<string, float, IEnumerator> snap, string folder, string start, params string[] stops)
        {
            var log = new System.Text.StringBuilder(); int bad = 0, shot = 1450; void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "cross-report.txt"), log.ToString()); } void Check(string what, bool ok) { if (!ok) bad++; Note((ok ? "ok    " : "FAIL  ") + what); }
            Hud.CloseModal(); You.ResetAll(); if (InCar) ExitCar(); SetSpeed(1); Save.day = 8; Save.minute = 11 * 60; Save.money = Mathf.Max(Save.money, 5000); Save.wanted = 0; var land = LandOf(EuroNet.Of(start).Land); Rig.Cam.enabled = false; yield return BuildLand(land, null); Rig.Cam.enabled = true; Abroad.Here = land; Save.abroad = land.Id; land.Root.gameObject.SetActive(true); Hud.Root.gameObject.SetActive(true);
            You.Place(land.Line.Stops[0].Front, land.Line.Stops[0].FrontYaw); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Snap(); Abroad.Stream(You.transform.position, true); yield return Until2(() => EuroReady, 120); Check("trains stand", EuroReady); Note($"{PerfLog.UsedGb:0.00} GB used in {start}");
            string at = start; bool first = true;
            foreach (var to in stops)
            {
                var line = Abroad.Here?.Line; int stop = line == null ? -1 : EuroStopOf(line, at); if (stop < 0) { Check("there are rails in " + at, false); yield break; }
                // Ask for it the way the phone does, then board that train.
                You.Place(line.Stops[stop].Track, 0); yield return null; RailTo(to); int track = -1; foreach (var pick in euroPicks) for (int t = 0; t < 2; t++) if (pick.Key.stop == stop && EuroTurn(line, t, stop) <= pick.Key.k && (pick.Key.k - EuroTurn(line, t, stop)) % 2 == 0) track = t; Check(at + ": the phone finds a train to " + to, track >= 0); if (track < 0) yield break;
                float soon = 1e9f; for (int i = 0; i < 400 && !(euroDo[track].Stop == stop && EuroHeading(line, track) == to); i++) { euroTime += 1; yield return null; soon = i; } Check(at + ": it comes in", euroDo[track].Stop == stop && EuroHeading(line, track) == to); euroTime += Mathf.Max(0, euroDo[track].Left - 6); yield return null;
                int money = Save.money; float day = Save.day * 1440 + Save.minute; EuroOn(track, 1, new Vector3(Town.TrainAisle, EuroRail.FloorY, 2)); yield return null; int seat = EuroFreeSeat(euroCars[track, 1]); if (seat >= 0) EuroSit(seat); yield return null; Check(at + ": aboard", EuroAboard); if (!EuroAboard) yield break;
                yield return Until2(() => euroDo[euroTrain].V > 3, 20); var hop = EuroNet.Between(at, to); Check("fare to " + to + " taken", Save.money == money - hop.Fare); CameraRig.ThirdPerson = false; var side = euroCars[track, 1].T; Rig.Yaw = side.eulerAngles.y + (euroLocal.x > 0 ? 66 : -66); Rig.Pitch = 3; Rig.Snap();
                if (first) { float veil = 0; for (int i = 0; i < 4000 && euroTrip == null; i++) { veil += Time.deltaTime; yield return null; } Note($"into the dark after {veil:0} s"); } else { skipFlight = true; yield return null; yield return null; }
                Check("crossing to " + to, euroTrip != null); if (euroTrip == null) yield break; float worst = 0, time = 0, worstAt = 0, sum = 0; int frames = 0, over = 0; bool skipped = euroTrip.Skip; if (skipped && to != "Venice" && to != "Rome" && to != "Stockholm") euroTrip.Skip = false; float next = 7; int pictures = 0;
                while (euroTrip != null && time < 1200)
                {
                    float dt = Time.unscaledDeltaTime; time += dt; if (dt > worst) { worst = dt; worstAt = time; } if (dt > 0.05f) over++; sum += dt; frames++;
                    if (euroTrip.Gone > next * 64 && !euroTrip.Way.Dark(euroTrip.Gone) && pictures < 6) { float gone = euroTrip.Gone; Rig.Yaw = side.eulerAngles.y + (pictures % 2 == 0 ? 66 : -66) * (euroLocal.x > 0 ? 1 : -1); Rig.Pitch = 2; Rig.Snap(); pictures++; next = gone / 64 + 5.5f; var trip = euroTrip; yield return snap(shot++ + "-" + at.ToLower() + "-" + to.ToLower() + "-" + pictures, 0.1f); if (pictures == 3 && euroTrip == trip) { var eye = new Vector3(-60, 34, EuroCross.MidZ - 90); var mode = Rig.Mode; Rig.Mode = CameraRig.View.Scope; Rig.Cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(new Vector3(30, 0, EuroCross.MidZ + 20) - eye)); yield return snap(shot++ + "-" + at.ToLower() + "-" + to.ToLower() + "-outside", 0.1f); Rig.Mode = mode; Rig.Snap(); } yield return null; }
                    yield return null;
                }
                Note($"{at} to {to}: {time:0} s outside, longest frame {worst * 1000:0} ms at {worstAt:0} s, {over} over 50 ms, {frames / Mathf.Max(0.01f, sum):0} frames a second, {PerfLog.UsedGb:0.00} GB"); Check("came out near " + to, Abroad.Here != null && Abroad.Here.Id == EuroNet.Of(to).Land && Save.abroad == EuroNet.Of(to).Land); Check("still in your seat", EuroAboard && euroSeat >= 0); if (Abroad.Here == null) yield break;
                yield return snap(shot++ + "-into-" + to.ToLower(), 1.5f); line = Abroad.Here.Line; yield return Until2(() => euroDo[track].Stop >= 0, 240); int s = EuroStopOf(line, to); Check("stands in " + to, euroDo[track].Stop == s); float gone2 = Save.day * 1440 + Save.minute - day; Check($"the clock moved {gone2:0} minutes, really {hop.Minutes:0}", Mathf.Abs(gone2 - hop.Minutes) < 14);
                yield return Until2(() => euroOpen[track] > 0.9f, 10); EuroStand(); yield return null; int c = euroCar, door = EuroSide(line, track, c, s); euroLocal = new Vector3(door * 1.1f, EuroRail.FloorY, Town.TrainDoorZ); euroLast = You.transform.position = euroCars[track, c].T.TransformPoint(euroLocal); var leave = Flat(euroCars[track, c].T.TransformDirection(new Vector3(door, 0, 0))); float walked = 0; while (EuroAboard && walked < 3) { walked += 0.06f; You.transform.position += leave.normalized * 0.06f; yield return null; }
                Check("stepped off in " + to, !EuroAboard && Town.Walkable(You.transform.position)); CameraRig.ThirdPerson = true; Rig.Yaw = Mathf.Atan2(leave.x, leave.z) * Mathf.Rad2Deg; Rig.Snap(); yield return snap(shot++ + "-off-in-" + to.ToLower(), 1f); at = to; first = false;
            }
            Note($"{PerfLog.UsedGb:0.00} GB used, {Abroad.MemMB} MB reserved at the end"); Note(bad == 0 ? "PASS" : "FAILED: " + bad);
        }
    }
}

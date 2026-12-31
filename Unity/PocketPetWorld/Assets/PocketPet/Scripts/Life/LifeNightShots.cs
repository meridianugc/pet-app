using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tours "nightmeet" (1400-1419: the four lots, who's there, choosing, betting, the police, what it costs a frame) and
    /// "nightrace" (1420-1439: the ways round, whole races won and lost, the keys, cops on your tail).
    public partial class Life
    {
        /// Tour "westrace" (1460-1479): the same under the freeways of Los Angeles.
        IEnumerator WestMeets()
        {
            var land = Abroad.Coast; westSteps.Clear(); westSteps.Push(BuildWest(land)); while (!westWhole && Advance(westSteps)) { } Abroad.Here = land; Save.abroad = "west"; land.Root.gameObject.SetActive(true); You.ResetAll(); You.Grid = null;
            // You stand out there, or the game puts the West away again.
            var at = West.W(14, 0, 57); at.y = Abroad.Level(at.x, at.z, 60); Abroad.Feet = at.y; You.Place(at, 0); yield return null;
        }

        IEnumerator NightShots(Func<string, float, IEnumerator> snap, string folder, bool races)
        {
            var log = new StringBuilder(); int bad = 0;
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, (OnlyShots == "westrace" ? "westrace" : races ? "nightrace" : "nightmeet") + "-report.txt"), log.ToString()); }
            void Check(string what, bool ok, string more = "") { if (!ok) bad++; Note((ok ? "ok    " : "WRONG ") + what + (more != "" ? ": " + more : "")); }
            Application.LogCallback hook = (msg, trace, type) => { if (type == LogType.Error || type == LogType.Exception) { bad++; Note("ERROR " + msg + "\n" + trace); } };
            Application.logMessageReceived += hook;
            IEnumerator Fast(float secs) { Rig.Cam.enabled = false; Time.captureDeltaTime = 1 / 30f; for (int i = 0; i < secs * 30; i++) yield return null; Time.captureDeltaTime = 0; Rig.Cam.enabled = true; }
            IEnumerator Until(Func<bool> done, float secs) { Rig.Cam.enabled = false; Time.captureDeltaTime = 1 / 30f; for (int i = 0; i < secs * 30 && !done(); i++) yield return null; Time.captureDeltaTime = 0; Rig.Cam.enabled = true; }
            IEnumerator Still(string name) { yield return null; Time.timeScale = 0; yield return snap(name, 0.3f); Time.timeScale = 1; }
            void Cam(Vector3 eye, Vector3 target, float fov = 55) { Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null; Rig.Focus = target; Rig.Cam.fieldOfView = fov; Rig.Cam.nearClipPlane = 0.08f; Rig.Cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(target - eye)); }
            IEnumerator Go(int place)      // drive in and let them all turn up
            {
                if (race != RacePhase.Off) NightEnd(); DropMeet(); ForceMeet = place; Save.nightBusted = -1; Save.wanted = 0; meetRaid = 9999; if (InCar) { MyCar.Stop(); ExitCar(); }
                var floor = MeetFloor(place); if (floor == null) yield break; if (place >= HomeMeets) { Abroad.Feet = Town.GroundY(floor.Value.x, floor.Value.z, 0); WestRush(floor.Value, 260); }
                MyCar.transform.SetPositionAndRotation(floor.Value + Vector3.up * Town.GroundY(floor.Value.x, floor.Value.z, 0), Quaternion.Euler(0, 90, 0)); MyCar.Stop(); EnterCar(); yield return Until(() => meetBuilt >= 14, 20); meetRaid = 9999; yield return Fast(0.5f);
            }
            Hud.CloseModal(); You.ResetAll(); SetSpeed(1); Save.wanted = 0; Save.minute = 23 * 60; Save.money = 900000; Save.carClaimed = true; Save.car = 13; Save.fleet.Clear(); Save.fleet.Add(new OwnedCar { model = 14 }); Save.radio = -1; if (InCar) { MyCar.Stop(); ExitCar(); } Car.All.Remove(MyCar); Destroy(MyCar.gameObject); SpawnMyCar(); Rig.Bounds = Town.CamBounds; yield return null;

            bool west = OnlyShots == "westrace"; int from = west ? HomeMeets : 0, to = west ? MeetPlaces.Length : HomeMeets, first = west ? NightRacer.West : 0;
            if (west) yield return WestMeets();
            if (!races)
            {
                for (int i = from; i < to; i++)
                {
                    var clock = System.Diagnostics.Stopwatch.StartNew(); var at = MeetFloor(i); Check("room for a meet in " + MeetPlaces[i].name, at != null, (at?.ToString() ?? "") + " found in " + clock.ElapsedMilliseconds + " ms"); if (at == null) continue;
                    float worst = 0; yield return Go(i); Check("everybody's here", meetCars.Count == 6 && meetFans.Count == 8, meetCars.Count + " cars, " + meetFans.Count + " people");
                    Cam(raceMeetAt + new Vector3(-21, 7, -17), raceMeetAt + Vector3.up, 58); yield return Still("140" + i + "-meet"); Note("      worst step " + worst);
                }
                yield return Go(0); You.gameObject.SetActive(false);
                Cam(raceMeetAt + new Vector3(-7, 1.65f, 0), raceMeetAt + new Vector3(4, 0.9f, 8), 66); yield return Still("1404-eye-level");
                Cam(raceMeetAt + new Vector3(7, 1.65f, 1), raceMeetAt + new Vector3(-6, 0.9f, -8), 66); yield return Still("1405-eye-level");
                Cam(raceMeetAt + new Vector3(-9.5f, 1.6f, 1.6f), raceMeetAt + new Vector3(-12.6f, 1.3f, 0), 50); yield return Still("1406-money");
                // What they cost while nothing happens.
                Rig.Cam.enabled = false; Time.captureDeltaTime = 1 / 30f; var t = new List<double>(); var c = System.Diagnostics.Stopwatch.StartNew(); for (int i = 0; i < 300; i++) { double was = c.Elapsed.TotalMilliseconds; yield return null; t.Add(c.Elapsed.TotalMilliseconds - was); } t.Sort(); double with = t[150]; Time.captureDeltaTime = 0;
                meetRoot.gameObject.SetActive(false); t.Clear(); for (int i = 0; i < 300; i++) { double was = c.Elapsed.TotalMilliseconds; yield return null; t.Add(c.Elapsed.TotalMilliseconds - was); } t.Sort(); meetRoot.gameObject.SetActive(true); Rig.Cam.enabled = true; Note($"      a frame with the meet {with:0.00} ms, without {t[150]:0.00} ms (no drawing)");
                // Choosing.
                Check("Race on the dash", NightAction(out var text, out _) && text == "Race"); OpenNightPick(); yield return snap("1407-pick", 1.5f); NightFlip(1); yield return snap("1408-pick-next", 1.5f);
                Check("keys need a win first", KeysBlocked(meetCars[racePick]) != null); Save.nightBeat = 255; raceStakes = 2; ShowNight(false); yield return snap("1409-for-the-keys", 1.2f); NightGo(); yield return snap("1410-asked-twice", 1); Hud.CloseModal(); yield return null; NightEnd(); Save.nightBeat = 0; Check("back to driving", race == RacePhase.Off);
                // They race each other.
                MyCar.Stop(); ExitCar(); You.Place(raceMeetAt + new Vector3(-10.5f, 0, 1), 250); meetNext = 0; yield return Until(() => meetBet == 1, 10); Check("bets open", meetBet == 1); OpenSideBet(); yield return snap("1411-side-bet", 1); Hud.CloseModal(); yield return null;
                int had = Save.money; Spend(500, "Side bet"); sideStake = 500; sideOdds = 2; sidePick = sideA; yield return Until(() => meetBet == 2, 40); yield return Fast(1.5f); if (runA != null) { var p = runA.Car.transform.position; Cam(p + Quaternion.Euler(0, runA.Car.transform.eulerAngles.y, 0) * new Vector3(3, 1.8f, 7), p + Vector3.up * 0.6f); yield return Still("1412-off-they-go"); }
                yield return Until(() => meetBet == 0, 240); Check("side race finished", meetBet == 0); Check("bet settled", sideStake == 0 && (Save.money == had - 500 || Save.money == had + 500), (Save.money - had).ToString()); Check("both back in their spots", meetCars.TrueForAll(m => !m.Out));
                // The police.
                You.Place(raceMeetAt + new Vector3(-9, 0, 1), 90); Cam(raceMeetAt + new Vector3(-19, 6, -15), raceMeetAt, 60); Scatter("COPS! Go, go, go!"); yield return Fast(1.4f); yield return Still("1413-scatter"); yield return Fast(2.5f); yield return Still("1414-scatter-later"); int most = 0; yield return Until(() => { most = Mathf.Max(most, Save.wanted); return meetRoot == null; }, 60); Check("lot empty again", meetRoot == null); Check("caught standing there", most > 0); Save.wanted = 0; ClearCruisers();
                yield return Fast(1); Check("no more tonight", meetRoot == null);
            }
            else
            {
                for (int i = from; i < to; i++)
                {
                    yield return Go(i); if (meetRoot == null) { Check("meet " + i, false); continue; }
                    if (west)
                    {
                        int shut = 0; var c = raceMeetAt; c.y = Town.GroundY(c.x, c.z, 0); Abroad.Feet = c.y; for (float a = -15; a <= 15; a += 1.5f) for (float b = -13; b <= 13; b += 1.5f) { var q = c + new Vector3(a, 0, b); if (!Town.Walkable(q) || Town.OnRoad(q) || Mathf.Abs(Town.GroundY(q.x, q.z, c.y) - c.y) > 0.4f) shut++; }
                        Check("clear floor, " + MeetPlaces[i].name, shut == 0, shut + " squares in the way"); Check("everybody's here", meetCars.Count == 6 && meetFans.Count == 8, meetCars.Count + " cars, " + meetFans.Count + " people"); You.gameObject.SetActive(false);
                        Cam(c + new Vector3(-21, 5, -15), c + Vector3.up, 62); yield return Still("146" + (i - from) * 2 + "-meet"); Cam(c + new Vector3(-7, 1.65f, 0), c + new Vector3(4, 0.9f, 8), 66); yield return Still("146" + ((i - from) * 2 + 1) + "-eye-level"); You.gameObject.SetActive(true);
                    }
                    for (int k = first; k < first + (west ? 6 : 8); k++)
                    {
                        var clock = System.Diagnostics.Stopwatch.StartNew(); var line = NightRoute(Save.day * 8 + k, 1300, 3200); if (line == null) { Check("way " + k + " from " + MeetPlaces[i].name, false); continue; }
                        int off = 0, steep = 0; var where = ""; for (int s = 0; s < line.P.Count; s++) { var p = line.P[s] + RaceLine.Right(line.Way(s * RaceLine.Gap)) * RaceLine.Side; Abroad.Feet = p.y; if (west ? Abroad.CarBlocked(new Vector2(p.x, p.z), false) : p.y < 0.3f && Car.Solids.Exists(r => r.Contains(new Vector2(p.x, p.z)))) { off++; if (where.Length < 60) where += $" ({p.x:0},{p.z:0})"; } if (s > 0 && Mathf.Abs(line.P[s].y - line.P[s - 1].y) > 0.9f) { steep++; where += $" jump ({p.x:0},{p.z:0})"; } }
                        Check($"way {k} from {MeetPlaces[i].name}", line.Length > 900 && line.Length < 6000 && off < 3 && steep == 0, $"{line.Length:0} m, {off} blocked spots{where}, {steep} jumps in height, {clock.ElapsedMilliseconds} ms");
                    }
                }
                yield return Go(from);
                IEnumerator Race(int who, int stakes, float botPush, string shot, float cops = 9)
                {
                    int at = meetCars.FindIndex(m => m.Who == who); if (at < 0) { Check("racer " + who + " is here", false); yield break; }
                    MyCar.Stop(); OpenNightPick(); racePick = at; raceStakes = stakes; RaceBot = true; NightLineUp(meetCars[at]); if (race != RacePhase.Line) { Check("line up", false); yield break; }
                    MyCar.Ai = true; raceBot.Push = botPush; raceBot.Accel *= botPush; raceBot.Top *= botPush; raceCops = cops; if (shot != null) yield return snap(shot + "-line-up", 0.3f);
                    yield return Until(() => race == RacePhase.Go && raceT > 5 || race == RacePhase.Off, 14); if (shot != null) yield return Still(shot + "-racing");
                    yield return Until(() => race == RacePhase.After || race == RacePhase.Off, 400); Note($"      {NightRacer.All[who].Name}: {(raceWon ? "won" : "lost")} at {raceMine:0} / {raceLine.Length:0} m, them {raceAi.S:0} m, {raceT:0} s in"); Save.wanted = 0; ClearCruisers();
                    if (shot != null) yield return Still(shot + "-done"); MyCar.Ai = false; MyCar.Stop(); yield return Until(() => race == RacePhase.Off, 12); RaceBot = false; Hud.CloseModal();
                }
                if (west)
                {
                    int cash = Save.money; yield return Race(first, 1, 1.25f, "1470"); Check("won and paid", raceWon && Save.money >= cash + 1000 && RaceBeat(first), (Save.money - cash).ToString());
                    yield return Go(from + 1); yield return Race(first + 1, 1, 1.25f, "1473", 0.3f); Check("cops came", raceCopsCame);
                    yield return Go(from + 2); You.gameObject.SetActive(false); Cam(raceMeetAt + new Vector3(-19, 25, -15), raceMeetAt + Vector3.up * 18, 60); Scatter("COPS! Go, go, go!"); yield return Fast(1.4f); yield return Still("1476-scatter"); yield return Until(() => meetRoot == null, 60); Check("lot empty again", meetRoot == null);
                    ForceMeet = -1; Application.logMessageReceived -= hook; Note(bad == 0 ? "ALL GOOD" : bad + " WRONG"); yield break;
                }
                int had = Save.money; yield return Race(0, 1, 1.25f, "1420"); Check("won and paid", raceWon && Save.money >= had + 300 && RaceBeat(0), (Save.money - had).ToString());
                yield return Go(0); had = Save.money; yield return Race(1, 1, 0.6f, "1423"); Check("lost and paid", !raceWon && Save.money <= had - 600 && !RaceBeat(1), (Save.money - had).ToString());
                yield return Go(0); int cars = Save.fleet.Count; yield return Race(0, 2, 1.25f, null); Check("won the keys", raceWon && Save.fleet.Count == cars + 1, Save.fleet.Count + " in the vault");
                yield return Go(0); int mine = Save.car; cars = Save.fleet.Count; Save.nightBeat |= 2; yield return Race(1, 2, 0.6f, "1426"); Check("lost the keys", !raceWon && Save.fleet.Count == cars - 1 && Save.car != mine && Save.nightLost.Count == 1 && !InCar, "on foot " + !InCar + ", drove " + mine + ", now " + Save.car + ", " + Save.fleet.Count + " in the vault");
                yield return Go(0); yield return null; var has = meetCars.Find(m => m.Who == 1); Check("they drive your car", has?.Yours != null && has.Model == mine); if (has != null) { Cam(has.At + Quaternion.Euler(0, has.Yaw - 25, 0) * new Vector3(0, 1.5f, 7), has.At + Vector3.up * 0.6f); yield return Still("1429-your-car"); }
                yield return Race(1, 2, 1.3f, null); Check("won it back", raceWon && Save.nightLost.Count == 0 && Save.fleet.Exists(f => f.model == mine));
                yield return Go(0); yield return Race(2, 1, 1.25f, "1430", 0.3f); Check("cops came", raceCopsCame);
            }
            ForceMeet = -1; Application.logMessageReceived -= hook; Note(bad == 0 ? "ALL GOOD" : bad + " WRONG");
        }
    }
}

using System;
using System.Collections;
using UnityEngine;

namespace PocketPet
{
    /// What only the Riviera has, for the "euroriviera" tour: the beach, the hill, the harbor, the casino's hall, the vines,
    /// and a whole race driven to the flag.
    public partial class Life
    {
        IEnumerator RivieraShots(Func<string, Vector3, Vector3, float, float, IEnumerator> look, Action<string, bool> test, Func<float, float, float, Vector3> at, Func<string, float, IEnumerator> snap)
        {
            yield return look("beach", at(-700, 1.6f, -412), at(-300, 2, -404), 74, 13); yield return look("beach-back", at(-420, 1.6f, -418), at(-470, 9, -370), 80, 13); yield return look("bay", at(-300, 1.7f, -399), at(142, 30, -300), 66, 16.6f); yield return look("promenade-air", at(-640, 60, -620), at(-400, 0, -380), 62, 16.6f); yield return look("old-town", at(-110, 1.7f, -100), at(-110, 6, -200), 80, 13);
            yield return look("castle-view", at(130, 1.7f, -286), at(-500, 0, -380), 70, 16.6f); yield return look("castle-fall", at(52, 1.7f, -290), at(80, 20, -300), 76, 13); yield return look("villefranche", at(250, 30, -520), at(340, 4, -360), 66, 16.6f); yield return look("corniche", at(420, 1.7f, -392), at(470, 14, -300), 76, 13);
            yield return look("monaco-air", at(640, 150, -640), at(800, 20, -180), 66, 16.6f); yield return look("monaco-air-east", at(1330, 120, -480), at(900, 10, -160), 66, 10); yield return look("monaco-night", at(700, 90, -520), at(860, 20, -150), 66, 21.5f); yield return look("rock", at(536, 1.7f, -275), at(530, 8, -320), 80, 13); yield return look("rock-view", at(590, 1.7f, -262), at(800, 0, -200), 74, 16.6f); yield return look("jetty", at(760, 1.7f, -312), at(780, 14, -170), 78, 13);
            yield return look("grid", at(650, 1.7f, -164), at(720, 5, -170), 74, 17.5f); yield return look("hairpin", at(1172, 3, -214), at(1196, 0, -248), 80, 13); yield return look("tunnel-in", at(1090, 1.7f, -392), at(1040, 3, -396), 78, 13); yield return look("tunnel", at(1020, 1.7f, -398), at(940, 2, -396), 78, 13); yield return look("casino-square", at(1030, 1.7f, -106), at(1030, 10, -160), 78, 13); yield return look("casino-night", at(1052, 1.7f, -118), at(1026, 9, -158), 78, 21.5f);
            Vector3 H(float x, float y, float z) => new Vector3(Riviera.WheelAt.x - 1027.6f + x, Riviera.WheelAt.y - 1.02f + y, Riviera.WheelAt.z + 168 + z); yield return look("casino-hall", H(1030, 1.7f, -158), H(1030, 3, -190), 86, 21.5f); yield return look("casino-wheel", H(1024.6f, 1.9f, -165.4f), H(1029, 0.9f, -168), 70, 21.5f); yield return look("casino-cards", H(1020, 1.7f, -172), H(1014, 1, -170), 74, 21.5f);
            yield return look("vines", at(-1700, 1.7f, 240), at(-1640, 4, 180), 74, 16.6f); yield return look("chateau", at(-1640, 1.7f, 120), at(-1640, 7, 170), 80, 13); yield return look("lavender", at(-1572, 1.7f, 64), at(-1480, 0, 110), 74, 13); yield return look("vines-air", at(-1420, 90, -60), at(-1640, 30, 180), 62, 16.6f); yield return look("runway-air", at(-1300, 80, -820), at(-1900, 0, -500), 66, 13);

            // The race: walk up, pay, three laps with the car driving itself the way the others do.
            Hud.Root.gameObject.SetActive(true); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Cam.fieldOfView = 60; Save.minute = 18 * 60; Save.lapDay = -1; You.ResetAll(); You.Place(LapStart + new Vector3(-1, 0, 5.8f), 0); Abroad.Stream(LapStart, true); float t = 0; while (lapRivals.Count < LapField.Length && t < 30) { t += Time.deltaTime; yield return null; }
            test($"five cars on the grid after {t:0} s", lapRivals.Count == LapField.Length); yield return snap("1950-grid-foot", 1); var mine = MyCar; int cash = Save.money; LapBot = true; LapGo(); test("in a team car", LapOn && InCar && MyCar == lapCar); if (!LapOn) yield break; yield return snap("1951-race-line", 0.8f); t = 0; bool shot = false, shot2 = false; float slow = 0, high = 0;
            while (lapPhase == LapPhase.Line || lapPhase == LapPhase.Go) { t += Time.deltaTime; if (t > 420) break; if (!shot && lapMine > 300) { shot = true; yield return snap("1952-race-hill", 0.1f); } if (!shot2 && lapMine > 900) { shot2 = true; yield return snap("1953-race-tunnel", 0.1f); } float v = lapBot?.V ?? 0; high = Mathf.Max(high, v); if (lapPhase == LapPhase.Go && lapT > 6 && v < 2) slow += Time.deltaTime; yield return null; }
            test($"three laps of {(lapLine.Length - LapRunIn - LapRunOut) / LapCount:0} m in {t:0} s, top {high * 3.6f:0} km/h, {slow:0} s stuck, place {lapPlace}", lapPhase == LapPhase.After && slow < 3); int due = lapPlace <= LapPrize.Length ? LapPrize[lapPlace - 1] : 0; test("paid $" + due, Save.money == cash + due); yield return snap("1954-race-done", 1); t = 0; while (LapOn && t < 20) { t += Time.deltaTime; yield return null; } yield return null;
            test("the team has its car back and you're on foot", !LapOn && !InCar && MyCar == mine && !renting && Town.Walkable(You.transform.position)); LapBot = false; Save.minute = 13 * 60;
            // The hall is walked into through its open door.
            foreach (var pair in Riviera.Tables) { You.ResetAll(); var door = H(1030, 0, -146); You.Place(new Vector3(door.x, Abroad.H(door.x, door.z), door.z), 180); yield return null; var to = pair.Value.Stand; if (pair.Key == "slots") { var aisle = H(1021.2f, 0, -159); You.WalkTo(aisle); t = 0; while (t < 60 && Flat(You.transform.position - aisle).magnitude > 1.2f) { t += Time.deltaTime; yield return null; } } You.WalkTo(to); t = 0; while (t < 90 && Flat(You.transform.position - to).magnitude > 1.2f) { t += Time.deltaTime; yield return null; } test("from the square to the casino's " + pair.Key, Flat(You.transform.position - to).magnitude <= 1.2f); }
        }
    }
}

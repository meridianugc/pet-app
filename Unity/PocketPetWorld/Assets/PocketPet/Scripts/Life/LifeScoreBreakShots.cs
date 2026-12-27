using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tour "breakoutjob" (1930-1959): visiting Red Mesa, the model, the break through the wall, through the drain and through the
    /// front door, and the crew coming for you.
    public partial class Life
    {
        IEnumerator BreakoutShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); int bad = 0;
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "breakoutjob-report.txt"), log.ToString()); }
            void Check(string what, bool ok, string more = "") { if (!ok) bad++; Note((ok ? "ok    " : "WRONG ") + what + (more != "" ? ": " + more : "")); }
            Application.LogCallback hook = (msg, trace, type) => { if (type == LogType.Error || type == LogType.Exception) { bad++; Note("ERROR " + msg + "\n" + trace); } }; Application.logMessageReceived += hook;
            IEnumerator Until(Func<bool> done, float secs) { Rig.Cam.enabled = false; Time.captureDeltaTime = 1 / 30f; for (int i = 0; i < secs * 30 && !done(); i++) yield return null; Time.captureDeltaTime = 0; Rig.Cam.enabled = true; }
            IEnumerator Fast(float secs) => Until(() => false, secs);
            IEnumerator Still(string name) { yield return null; Time.timeScale = 0; yield return snap(name, 0.3f); Time.timeScale = 1; }
            void Cam(Vector3 eye, Vector3 look, float fov = 60) { Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null; Rig.Focus = look; Rig.Cam.fieldOfView = fov; Rig.Cam.nearClipPlane = 0.06f; Rig.Cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(look - eye)); }
            void Eyes() { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Focus = You.transform.position; }
            void At(Vector3 p, float yaw = 0) { You.ResetAll(); You.Place(p, yaw); }
            void Hideout(bool go) { if (go) { ShopIn = SecretRoom; You.ResetAll(); You.Grid = SecretRoom.Grid; You.Place(SecretRoom.PlanTable.Stand, 0); Rig.EnterRoom(50); } else { ShopIn = null; You.ResetAll(); You.Grid = null; At(new Vector3(-784, 0, -411)); Rig.Mode = CameraRig.View.Overview; } }
            string Me() { var p = You.transform.position; return (ShopIn != null ? ShopIn.Id + " " + (p - ShopIn.O).ToString("0.0") : "town " + p.ToString("0.0")) + ", " + job + ", $" + jobBag + ", pal " + breakPalState; }
            IEnumerator Built() => Until(() => pen != null && !pen.Unfinished && breakFull, 240);

            SetSpeed(1); Save.wanted = 0; Save.day = 40; Save.minute = 14 * 60; Save.money = 900000; Save.dirty = 100000; Save.gunRoom = true; Save.career = null; Save.scores.Clear(); Save.heldHand = -1; Save.owesYou.Clear(); Rig.Bounds = Town.CamBounds; if (InCar) { MyCar.Stop(); ExitCar(); }
            for (int i = 0; i < BreakScore; i++) { var done = Score(i); done.told = 20; done.times = 1; done.doneDay = 30; done.driver = 0; } var s = Score(BreakScore); Check("it's the next one you'd hear about", NextTip() == BreakScore, NextTip().ToString());
            s.told = 40; s.photos = 31; sc = BreakScore; Hideout(true); s.approach = 0; yield return Fast(0.5f); OpenTable(); Check("the one inside can't drive", s.driver != InsideNow, s.driver + " and " + InsideNow); yield return Fast(0.8f); yield return Still("1930-plan"); PickWay(1); yield return Fast(0.3f); yield return Still("1930b-plan-night"); Cam(OnTable(9, 13, -7), OnTable(13, 1, 8), 46); tableOpen = false; tableUi.gameObject.SetActive(false); yield return Still("1931-model"); tableOpen = true; tableUi.gameObject.SetActive(true); PlanDone(); Hideout(false); s.photos = 0; s.planned = false;

            // Casing it, and a visit.
            yield return Built(); Check("the building's ready behind the door", breakFull && breakPal != null, Me()); if (!breakFull) yield break;
            foreach (int n in new[] { 0, 1, 2, 3 })
            {
                var stand = n == 0 ? BreakWall + new Vector3(3, 0, -11) : n == 1 ? new Vector3(-784, 0, -455) : n == 2 ? BreakDrain + new Vector3(3, 0, 7) : new Vector3(-780, 0, -424); At(stand); yield return Fast(0.3f); var (at, reach) = BreakShot(n); Cam(You.transform.position + Vector3.up * 1.6f, at); yield return Still("1932" + "abcd"[n]); snapBusy = 0; int seen = ShotInView(BreakScore); Check("can photograph " + Plan.Shots[n], seen == n, "saw " + seen + ", " + (at - You.transform.position).magnitude.ToString("0.0") + " m of " + reach); if (seen >= 0) s.photos |= 1 << n;
            }
            Eyes(); At(new Vector3(-768.2f, 0, -411), 90); yield return Fast(0.3f); if (!BreakInside) At(new Vector3(-767.4f, 0, -411), 90); yield return Fast(0.6f); Check("you walk in at the visitors' door", BreakInside, Me()); if (!BreakInside) yield break; Check("a visitor isn't a prisoner", !InPrison && !Locked);
            Cam(pen.P0(51.3f, 1.65f, 23.0f), pen.P0(48.2f, 1.2f, 26.2f), 74); yield return Still("1933-visit"); { var (at, _) = BreakShot(4); Cam(You.transform.position + Vector3.up * 1.6f, at); yield return Still("1933b-friend"); snapBusy = 0; Check("can photograph your friend", ShotInView(BreakScore) == 4, $"saw {ShotInView(BreakScore)}, {(at - You.transform.position - Vector3.up * 1.6f).magnitude:0.0} m, has {HasShot(BreakScore, 4)}, sees {BreakSees(4, You.transform.position)}, walking {Hud.Walking}, busy {Hud.Busy}, {Me()}"); }
            Eyes(); At(pen.P0(50.0f, 0, 25.5f)); yield return Fast(0.3f); At(pen.P0(51.3f, 0, 25.5f)); yield return Fast(0.4f); Check("and walk out again", ShopIn == null, Me());

            foreach (int way in new[] { 0, 1, 2 })
            {
                string n = way == 0 ? "wall" : way == 1 ? "drain" : "papers"; if (ScoreOn) EndJobQuietly(); Save.wanted = 0; ClearCruisers(); ClearFoes(); Save.day += 9; Save.minute = way == 0 ? 14 * 60 : way == 1 ? 100 : 11 * 60; Save.hp = 100; s.photos = 31; s.approach = way; s.driver = FreeHands(ScoreHand.Job.Driver)[0]; s.partner = FreeHands(PartnerFor(way))[0]; s.planned = s.gear = true; s.bag = 0; sc = BreakScore; Eyes(); ShopIn = null;
                var wait = Plan.Wait(); At(wait + new Vector3(4, 0, -4)); yield return Until(() => crewDriver != null, 30); Check(n + ": they're waiting", crewDriver != null, Me()); if (crewDriver == null) continue; if (way == 0) { Cam(wait + new Vector3(6, 1.8f, -6), wait + new Vector3(0, 0.9f, 0)); yield return Still("1934-crew"); } Check(n + ": a road out", AwayRoute(false) is { } road && road.P.Count > 20); int held = InsideNow; StartJob(); Check(n + ": on", ScoreOn); yield return Built(); yield return Fast(0.4f); Check(n + ": your friend's in there", breakPal != null && held >= 0, PalName); if (breakPal == null) continue;
                if (way == 0)
                {
                    At(BreakWall + new Vector3(0, 0, -2.1f)); yield return Fast(0.3f); Check("wall: the charge", jobButtonUp && scoreArt == "bomb", scoreArt + ", " + Me()); jobHeld = true; yield return Until(() => breakFuse > 0, 6); jobHeld = false; Cam(BreakWall + new Vector3(2.6f, 1.6f, -3.4f), BreakWall + new Vector3(0, 1, 0)); yield return Still("1935-charge"); At(BreakWall + new Vector3(6, 0, -10)); yield return Until(() => breakBlown, 8); Check("wall: down it comes", breakBlown && jobAlarm, scoreClock.ToString("0")); Cam(BreakWall + new Vector3(6, 2.2f, -11), BreakWall + new Vector3(0, 1.6f, 0)); yield return Fast(0.25f); yield return Still("1936-blast"); yield return Fast(4); Cam(BreakWall + new Vector3(1.6f, 1.65f, -5), BreakWall + new Vector3(0, 1.2f, 0)); yield return Still("1937-hole");
                    Eyes(); At(BreakWall + new Vector3(0, 0, -1.2f)); yield return Fast(0.3f); Check("wall: you walk through it", BreakInside, Me()); if (!BreakInside) continue; Cam(pen.P0(14, 1.7f, 8), pen.P0(YardHoleX, 1.1f, 0)); yield return Still("1938-hole-from-the-yard"); Cam(pen.P0(6, 2.4f, 3), pen.P0(20, 0.8f, 11), 70); yield return Still("1939-the-yard");
                    yield return Until(() => foes.Count > 0, 14); Check("wall: the guards come", foes.Count >= 2, foes.Count.ToString()); ClearFoes(); Eyes(); At(breakPal.transform.position + new Vector3(-2, 0, 0)); yield return Fast(0.4f); Check("wall: your friend's with you", breakPalState == 1);
                    At(pen.P0(YardHoleX, 0, 4)); yield return Fast(2.5f); Check("wall: right behind you", Flat(breakPal.transform.position - You.transform.position).magnitude < 5, (breakPal.transform.position - pen.O).ToString("0.0")); Save.hp = 100; At(pen.P0(YardHoleX, 0, 0.7f)); yield return Fast(0.6f);
                }
                else if (way == 1)
                {
                    At(BreakDrain + new Vector3(0, 0, 2.0f), 180); yield return Fast(0.3f); Cam(BreakDrain + new Vector3(2.2f, 1.6f, 4.6f), BreakDrain + new Vector3(0, 0.8f, 0.4f)); yield return Still("1941-drain"); Check("drain: the grate", jobButtonUp && scoreArt == "wrench", scoreArt + ", " + Me()); jobHeld = true; yield return Until(() => breakDrain, 8); jobHeld = false; Eyes(); At(BreakDrain + new Vector3(0, 0, 1.55f), 180); yield return Until(() => BreakInside, 2); Check("drain: you come up in the laundry", BreakInside, Me()); if (!BreakInside) continue; Cam(pen.P0(43, 1.7f, 37), pen.P0(39.6f, 0.6f, 41.8f)); yield return Still("1942-laundry");
                    Check("drain: the cells are shut", !pen.Gates[Workplace.MyCell].Open && !pen.YardGate.Open); foreach (var c in cons) if (c.Guard) { c.Goal = pen.P0(46, 0, 8); c.Look.transform.position = pen.P0(46, 0, 8); c.There = true; c.NextAt = Time.time + 999; } At(pen.P0(Workplace.MyCell * 3 + 1.5f, 0, 37.0f)); yield return Fast(0.4f); Check("drain: the lock", jobButtonUp && scoreArt == "key", scoreArt + ", " + Me()); Cam(pen.P0(12.4f, 1.6f, 35.2f), pen.P0(10, 0.9f, 40)); yield return Still("1943-asleep"); jobHeld = true; yield return Until(() => breakPalState == 1, 9); jobHeld = false; Check("drain: out of the cell", breakPalState == 1); yield return Fast(1.3f); yield return Still("1944-awake"); Check("drain: nobody's noticed", !jobAlarm);
                    Eyes(); At(pen.P0(10.5f, 0, 33)); yield return Fast(3); Check("drain: right behind you", Flat(breakPal.transform.position - You.transform.position).magnitude < 5, (breakPal.transform.position - pen.O).ToString("0.0")); At(pen.P0(42, 0, 38)); yield return Fast(0.5f); At(pen.P0(39.6f, 0, 41.3f)); yield return Fast(0.6f);
                }
                else
                {
                    Check("papers: in uniform", breakUniform); At(wait + new Vector3(4, 0, 2), 300); Cam(You.transform.position + new Vector3(-2.2f, 1.7f, 3.0f), You.transform.position + Vector3.up * 1.0f); yield return Still("1946-uniforms"); Eyes(); At(new Vector3(-767.4f, 0, -411), 90); yield return Fast(0.7f); Check("papers: in at the front", BreakInside, Me()); if (!BreakInside) continue; At(pen.P0(49.9f, 0, 25.4f), 30); yield return Fast(0.4f); Check("papers: the desk", jobButtonUp && scoreArt == "speech-balloon", scoreArt); scorePress?.Invoke(); yield return Until(() => Hud.Busy, 8); yield return Still("1947-question");
                    for (int q = 0; q < 3; q++) { yield return Until(() => Hud.Busy, 8); Hud.CloseModal(); Answer(q, true); } yield return Fast(0.3f); Check("papers: signed for", breakSigned); yield return Until(() => breakPal.transform.position.x - pen.O.x > 44, 20); Cam(pen.P0(50.6f, 1.65f, 23.2f), pen.P0(45, 1.1f, 25.8f), 66); yield return Still("1948-up-the-line"); Eyes(); yield return Until(() => breakPalState == 1, 12); Check("papers: through the gate", breakPalState == 1 && pen.FreeGate.Open); Check("papers: no alarm", !jobAlarm); yield return Fast(2.5f); At(pen.P0(51.3f, 0, 25.5f)); yield return Fast(0.6f);
                }
                Check(n + ": outside, both of you", ShopIn == null && breakPalState == 1 && jobBag > 0, Me()); if (ShopIn != null) continue; Check(n + ": your friend's in the open", breakPal != null && Flat(breakPal.transform.position - You.transform.position).magnitude < 7 && Town.Walkable(You.transform.position), breakPal != null ? breakPal.transform.position.ToString("0.0") : "gone"); Cam(You.transform.position + new Vector3(-3.2f, 1.9f, way == 0 ? -4.6f : 4.6f), You.transform.position + Vector3.up * 0.9f, 66); yield return Still((way == 0 ? "1940" : way == 1 ? "1945" : "1949") + "-out"); Eyes();
                At(Flat(crewCar.transform.position) + new Vector3(0, 0, 2.6f)); yield return Fast(0.6f); Check(n + ": the car", jobButtonUp && scoreArt == "key", scoreArt + ", " + job); GetIn(); Check(n + ": in it", InCar && crewRide); float t = 0; yield return Until(() => { t += Time.deltaTime; return !ScoreOn; }, 420); Check(n + ": away", !ScoreOn && s.bag > 0, t.ToString("0") + " s, $" + s.bag); Check(n + ": they owe you", Save.owesYou.Contains(held) && CutOf(held) == 0 && Save.heldHand < 0, string.Join(",", Save.owesYou)); Check(n + ": your own clothes", !breakUniform); s.times = way == 2 ? 1 : 0; s.doneDay = Save.day - 20; s.bag = 0; Score(BreakScore - 1).driver = way + 1; if (InCar) { MyCar.Stop(); ExitCar(); }
            }

            // The other way round: you're the one inside.
            if (ScoreOn) EndJobQuietly(); Save.wanted = 0; ClearCruisers(); ClearFoes(); At(Town.PrisonGate + new Vector3(-420, 0, -9)); yield return Fast(1); Check("nothing left standing behind you", pen == null && breakProps == null, Me()); Save.minute = 13 * 60 + 5; Save.jail = "pen"; Save.jailUntil = AbsMinute + 3 * 1440; Save.sentence = 3; yield return GetRoom("prison", w => pen = w, 60); GoInside(false); yield return Fast(0.5f); Check("yourself: inside", InPrison, Me()); Check("yourself: they'll take the call", CrewBlocked() == null, CrewBlocked() ?? ""); int cash = Save.dirty; CallCrew(); Check("yourself: paid up front", Save.dirty == cash - CrewPrice);
            StepInto(pen, pen.P0(20, 0, 9), 220); yield return Until(() => selfHole, 20); Check("yourself: the wall goes", selfHole, Me()); Cam(pen.P0(19, 1.7f, 9), pen.P0(YardHoleX, 1.2f, 0)); yield return Fast(0.3f); yield return Still("1950-for-you"); Eyes(); You.Place(pen.P0(YardHoleX, 0, 0.8f), 180); yield return Until(() => ShopIn == null && ScoreOn, 6); Check("yourself: out, and they're there", ShopIn == null && ScoreOn && crewCar != null && Save.jail == "", Me()); if (crewCar != null) { yield return Fast(0.5f); Cam(You.transform.position + new Vector3(-3, 1.8f, -4), You.transform.position + Vector3.up); yield return Still("1951-in-orange"); Eyes(); At(Flat(crewCar.transform.position) + new Vector3(0, 0, 2.6f)); yield return Fast(0.6f); GetIn(); Check("yourself: in the car", InCar); yield return Until(() => !ScoreOn, 200); Check("yourself: away", !ScoreOn && !breakSelf && Save.wanted == 0, Me()); }
            Note(bad == 0 ? "ALL GOOD" : bad + " things wrong"); Application.logMessageReceived -= hook;
        }
    }
}

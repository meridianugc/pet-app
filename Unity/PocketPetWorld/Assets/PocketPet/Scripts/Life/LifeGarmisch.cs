using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// The Bavarian Alps (CityGarmisch.cs): the race on the forest track, your own laps on it against the clock, and the
    /// camera over the Autobahn that shows how fast you came through.
    public partial class Life
    {
        static readonly LapPlace lapForest = new LapPlace
        {
            Land = "garmisch", Title = "Wettersteinring", Act = "Race today  ·  $1,500", Shut = "They race here from 10 in the morning till 8", Won = "You won in the forest!", Car = "911 GT3 RS", Paint = "#E8762C", Start = new Vector3(Garmisch.OX + Garmisch.LineX, 0, Garmisch.OZ + Garmisch.LineZ), Desk = new Vector3(-34, 0, 34), Yaw = -90, Laps = 1, Fee = 1500, From = 10, To = 20, Prize = new[] { 45000, 18000, 7000 }, Ring = true, Round = ForestRound,
            Field = new[] { ("Hartwig", "#4F8BFF", "M3 GTR", "#C9CED3", 1f), ("Resi", "#FF4B3A", "Sport quattro S1", "#F2F4F6", 0.985f), ("Vroni", "#8CF08C", "911 GT3 RS", "#3FA34D", 0.965f), ("Kowalczyk", "#F2C230", "Viper GTS", "#1F4E8C", 0.94f), ("Old Alois", "#FFFFFF", "300 SL Gullwing", "#B9BEC4", 0.9f) }
        };
        static IEnumerable<Vector3> ForestRound() { var p = Garmisch.Ring.P; for (int i = 1; i < p.Count - 1; i++) yield return new Vector3(p[i].x, 0, p[i].y); }

        Text[] trapSigns; Vector3 trapWas; RaceLine forestLine; float forestS = -1, forestT, forestOff; Vector3 forestWas;

        void WireForest(Abroad.Land land)
        {
            WireLap(land, lapForest); forestLine = null; forestS = -1;
            // Both boards over the motorway: what you did on top, the best anybody has seen below.
            trapSigns = new Text[4]; for (int i = 0; i < 2; i++) { int e = i == 0 ? -1 : 1; Vector3 At(float y) => new Vector3(Garmisch.TrapX + e * 0.56f, y, Garmisch.TrapZ + e * 7); trapSigns[i * 2] = Jet.Letters(land.Root, At(8.3f), e * 90, "0 km/h", "#6CF2A8", 10, 2.2f).GetComponentInChildren<Text>(); trapSigns[i * 2 + 1] = Jet.Letters(land.Root, At(6.4f), e * 90, TrapBest(), "#FFC23A", 10, 1.2f).GetComponentInChildren<Text>(); }
        }
        string TrapBest() => "REKORD " + Mathf.RoundToInt(Mathf.Max(Save.trapBest, 0));

        void ForestTick()
        {
            var land = Abroad.Here; if (land == null || land.Id != "garmisch" || !land.Built || !InCar || MyCar == null) { forestS = -1; trapWas = forestWas = Vector3.zero; return; }
            var p = MyCar.transform.position; TrapWatch(land, p); if (!LapOn) ForestClock(p); else forestS = -1;
        }

        void TrapWatch(Abroad.Land land, Vector3 p)
        {
            float x = p.x - land.Origin.x, z = p.z - land.Origin.y - Garmisch.TrapZ, was = trapWas == Vector3.zero ? x : trapWas.x - land.Origin.x; trapWas = p; if (Mathf.Abs(z) > 14 || Mathf.Abs(x - was) > 12 || (was < Garmisch.TrapX) == (x < Garmisch.TrapX)) return;
            int kmh = Mathf.RoundToInt(Mathf.Abs(MyCar.Speed) * 3.6f); if (kmh < 20) return; bool best = kmh > Mathf.RoundToInt(Save.trapBest); if (best) Save.trapBest = kmh;
            if (trapSigns != null && trapSigns[0] != null) for (int i = 0; i < 2; i++) { trapSigns[i * 2].text = kmh + " km/h"; trapSigns[i * 2].color = kmh >= 250 ? Hud.Gold : Shapes.Hex("#6CF2A8"); trapSigns[i * 2 + 1].text = TrapBest(); }
            Sfx("ui_click_002", 0.8f); if (!best) { Toast(kmh + " km/h"); return; }
            // The truckers at the rest stop bet on the board. Whoever makes it jump gets the pot.
            var steps = new[] { (200, 2000), (250, 6000), (300, 20000), (350, 60000) }; int won = 0; while (Save.trapTier < steps.Length && kmh >= steps[Save.trapTier].Item1) won += steps[Save.trapTier++].Item2;
            Toast(kmh + " km/h. Your best!" + (won > 0 ? "  The truckers' pot is yours." : "")); if (won > 0) { Earn(won, "The board on the A 95"); Sfx("jingle_skill", 0.7f); GainXp(Skill.Driving, 25); } if (!Shooting) Save.Write();
        }

        /// Your own car, your own lap: the clock starts when you cross the line and stops when you're round.
        void ForestClock(Vector3 p)
        {
            var from = lapForest.Start; float ahead = from.x - p.x, side = Mathf.Abs(p.z - from.z), before = forestWas == Vector3.zero ? ahead : from.x - forestWas.x; forestWas = p; bool crossed = side < 8 && before < 0 && ahead >= 0 && ahead - before < 12;
            if (forestS >= 0)
            {
                float whole = forestLine.Length; forestT += Time.deltaTime; forestS = Mathf.Max(forestS, forestLine.Find(p, forestS, out float off)); forestOff = off > 24 ? forestOff + Time.deltaTime : 0;
                if (forestOff > 12) { forestS = -1; Toast("Lap called off"); return; }
                if (!crossed || forestS < whole - 40) return; bool best = Save.ringBest <= 0 || forestT < Save.ringBest; if (best) Save.ringBest = forestT;
                Toast(LapText(forestT) + (best ? "   Your best lap!" : "   Best " + LapText(Save.ringBest))); Sfx(best ? "jingle_skill" : "ui_confirmation_002", 0.7f); GainXp(Skill.Driving, best ? 40 : 15); Save[Need.Fun] += 8; if (!Shooting) Save.Write(); forestS = -1;
            }
            if (!crossed) return; if (forestLine == null) { var c = new List<Vector3> { from }; c.AddRange(ForestRound()); c.Add(from); forestLine = RaceLine.Of(c, 0); }
            forestS = 0; forestT = forestOff = 0; Sfx("ui_click_002", 0.6f);
        }

        IEnumerator GarmischShots(Func<string, Vector3, Vector3, float, float, IEnumerator> look, Action<string, bool> test, Func<float, float, float, Vector3> at, Func<string, float, IEnumerator> snap)
        {
            float H(float x, float z) => Abroad.H(Garmisch.OX + x, Garmisch.OZ + z); Vector3 On(float x, float up, float z) => at(x, H(x, z) + up, z);
            yield return look("peaks", On(-24, 40, 250), at(-100, 60, -900), 66, 16.6f); yield return look("autobahn", On(300, 1.7f, 184), On(640, 6, 190), 70, 13); yield return look("trap", On(600, 1.7f, 183), at(640, 7, 184), 70, 13); yield return look("pits", On(220, 1.7f, 26), On(320, 3, 14), 78, 13); yield return look("grid", On(352, 1.7f, -30), On(300, 4, -30), 74, 13); yield return look("forest", On(-440, 1.7f, 96), On(-540, 1, 80), 74, 16.6f);
            yield return look("castle", On(-790, 1.7f, -790), On(-690, 16, -790), 78, 16.6f); yield return look("throne", On(-684, 1.7f, -794), On(-634, 4, -794), 80, 13); yield return look("alm", On(440, 1.7f, -884), On(440, 3, -840), 78, 16.6f); yield return look("alm-view", On(440, 2, -784), at(200, 0, -100), 70, 16.6f); yield return look("lake", On(-700, 1.7f, 442), at(-760, 2, 640), 72, 16.6f); yield return look("abbey", On(780, 1.7f, 480), On(780, 14, 560), 76, 13); yield return look("jump", On(640, 1.7f, 925), at(640, 50, 1100), 74, 13); yield return look("night", On(-24, 60, 250), at(-60, 0, 560), 70, 21.5f);
            // A race to the flag, with the car driving itself the way the others do.
            Hud.Root.gameObject.SetActive(true); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Cam.fieldOfView = 60; Save.minute = 14 * 60; Save.ringDay = -1; You.ResetAll(); LapHere(); var foot = LapStart + new Vector3(4, 0, 6.4f); foot.y = Abroad.H(foot.x, foot.z); You.Place(foot, 0); Abroad.Stream(foot, true); float t = 0; while (lapRivals.Count < LapField.Length && t < 30) { t += Time.deltaTime; yield return null; }
            test($"five cars on the grid after {t:0} s", lapRivals.Count == LapField.Length); yield return snap("2150-grid-foot", 1); var mine = MyCar; int cash = Save.money; LapBot = true; LapGo(); test("in a team car", LapOn && InCar && MyCar == lapCar); if (!LapOn) yield break; yield return snap("2151-race-line", 0.8f); t = 0; bool a = false, b = false; float slow = 0, high = 0, next = 1300;
            while (lapPhase == LapPhase.Line || lapPhase == LapPhase.Go) { t += Time.deltaTime; if (t > 420) break; if (!a && lapMine > 900) { a = true; yield return snap("2152-race-forest", 0.1f); } if (!b && lapMine > 3000) { b = true; yield return snap("2153-race-back", 0.1f); } if (lapMine > next) { next += 450; yield return snap("2153-race-at-" + (int)lapMine, 0.05f); } float v = lapBot?.V ?? 0; high = Mathf.Max(high, v); if (lapPhase == LapPhase.Go && lapT > 6 && v < 2) slow += Time.deltaTime; yield return null; }
            test($"a lap of {lapLine.Length - LapRunIn - LapRunOut:0} m in {t:0} s, top {high * 3.6f:0} km/h, {slow:0} s stuck, place {lapPlace}", lapPhase == LapPhase.After && slow < 3); int due = lapPlace <= LapPrize.Length ? LapPrize[lapPlace - 1] : 0; test("paid $" + due, Save.money == cash + due); yield return snap("2154-race-done", 1); t = 0; while (LapOn && t < 20) { t += Time.deltaTime; yield return null; } yield return null;
            test("the team has its car back and you're on foot", !LapOn && !InCar && MyCar == mine && Town.Walkable(You.transform.position)); LapBot = false; Save.minute = 13 * 60;
        }
    }
}

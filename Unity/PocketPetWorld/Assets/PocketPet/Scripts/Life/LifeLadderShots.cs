using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;

namespace PocketPet
{
    /// Test tours of the ladders that aren't on a shop or a fire escape: "ladders" in third person and "eyesladders" in
    /// first (pictures 1160-1199). Silos, the hatch's tank, the hangar's step ladder, your pool, the camp's lookout, the
    /// masts and the quay on duty, a tower's step ladder and pool, the moorings and jetties of Norrhamn; and a picture
    /// of every fence the "climb" tour couldn't get over. Up, hold on, down again. Writes ladder-report.txt.
    public partial class Life
    {
        IEnumerator LadderShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); int bad = 0;
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "ladder-report.txt"), log.ToString()); }
            void Check(string what, bool ok, string more = "") { if (!ok) bad++; Note((ok ? "PASS  " : "FAIL  ") + what + (more == "" ? "" : "  (" + more + ")")); }
            string At(Vector3 p) => p.x.ToString("0.0") + ", " + p.y.ToString("0.0") + ", " + p.z.ToString("0.0");
            var errors = new List<string>();
            Application.logMessageReceived += (msg, stack, type) => { if (type == LogType.Exception && errors.Count < 10) { errors.Add(msg); Note("ERROR " + msg + "\n" + stack); } };
            Time.captureDeltaTime = 1 / 20f;
            IEnumerator Play(float seconds) { for (float t = 0; t < seconds; t += Time.deltaTime) yield return null; }
            IEnumerator Fast(float seconds) { Rig.Cam.enabled = false; yield return Play(seconds); Rig.Cam.enabled = true; }
            IEnumerator Still(string name) { float was = Time.captureDeltaTime; Rig.Cam.enabled = true; yield return null; Time.timeScale = 0; yield return snap(name, 0.1f); Time.timeScale = 1; Time.captureDeltaTime = was; }
            float unit = Hud.Canvas.scaleFactor; var thumb = new Vector2(150 * unit, 150 * unit);
            IEnumerator Push(Vector2 way) { Hud.Stick.ShotThumb = thumb; yield return null; yield return null; Hud.Stick.ShotThumb = thumb + way * 90 * unit; yield return null; }
            IEnumerator Free() { Hud.Stick.ShotThumb = null; yield return null; yield return null; }
            void Press() { var e = new PointerEventData(EventSystem.current); ExecuteEvents.Execute(jumpImg.gameObject, e, ExecuteEvents.pointerDownHandler); ExecuteEvents.Execute(jumpImg.gameObject, e, ExecuteEvents.pointerUpHandler); }
            void Stand(Vector3 at, float yaw, float pitch = 4)
            {
                if (OnLadder) DropLadder();
                Hud.CloseModal(); Hud.CloseMenu(); You.ResetAll(); Rooftops.On = null; You.Place(new Vector3(at.x, 0, at.z), yaw); ParkingGarage.FootY = 0;
                Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Yaw = yaw; Rig.ShoulderPitch = pitch; Rig.Snap(); Save.hp = 100; Save.wanted = 0; gunOut = false;
            }
            bool eyes = OnlyShots.StartsWith("eyes"); int pic = eyes ? 1180 : 1160; string Pic(string name) => (pic++) + "-" + name;

            // On, along it, a picture, and back to where you stood.
            IEnumerator Try(string what, Rooftops.Climb c, bool picture = true)
            {
                if (c == null) { Check(what, false, "no ladder there"); yield break; }
                var spot = c.Dip ? c.Land : c.Foot; Stand(spot, c.Dip ? c.Yaw + 180 : c.Yaw); yield return Fast(0.4f);
                string want = c.Into != null ? "Get in" : c.Dip ? "Climb down" : "Climb";
                if (JumpOffer.word != want) { Check(what, false, "the button says " + JumpOffer.word + " at " + At(You.transform.position) + ", ladder at " + At(c.A)); yield break; }
                Press();
                if (c.Into != null)
                {
                    for (float t = 0; t < 12 && (You.Current == null || You.OnPath); t += Time.deltaTime) yield return null;
                    yield return Play(3); if (picture) yield return Still(Pic(what.Replace(' ', '-')));
                    Check(what, You.Current != null, At(You.transform.position)); You.ResetAll(); yield break;
                }
                for (float t = 0; t < 1.5f && !OnLadder; t += Time.deltaTime) yield return null;
                if (!OnLadder) { Check(what, false, "never got on"); yield break; }
                bool took = false; Rig.Cam.enabled = false;
                bool there() => c.Dip ? ladderPart == 1 && ladderAt <= 0.01f : c.End ? ladderPart == 1 && ladderAt >= c.Long - 0.01f : !OnLadder;
                for (float t = 0; t < 60 && !there(); t += Time.deltaTime)
                {
                    if (picture && !took && ladderPart == 1 && (c.Dip ? ladderAt < c.Long * 0.3f : ladderAt > c.Long * 0.5f)) { took = true; yield return Still(Pic(what.Replace(' ', '-'))); Rig.Cam.enabled = false; }
                    yield return null;
                }
                if (!there()) { Check(what, false, "stuck part way at " + At(You.transform.position)); DropLadder(); yield break; }
                var end = You.transform.position; bool onTop = c.Dip || c.End || Rooftops.On == c.High && c.High != null;
                yield return Play(1.5f); bool holds = c.Dip || c.End ? OnLadder && (You.transform.position - end).magnitude < 0.05f : onTop;
                if (picture && !c.Dip) yield return Still(Pic(what.Replace(' ', '-') + "-top"));
                Rig.Cam.enabled = false;
                if (c.Dip) Press();
                else if (c.End) yield return Push(Vector2.down);
                else { You.transform.position = upLast = c.Land; Rig.Yaw = c.Yaw + 180; Rig.ShoulderPitch = 35; yield return Play(0.4f); Press(); yield return Play(0.3f); }
                for (float t = 0; t < 60 && OnLadder; t += Time.deltaTime) yield return null;
                yield return Free(); Rig.Cam.enabled = true; yield return Play(0.3f);
                var p = You.transform.position; bool back = !OnLadder && Rooftops.On == null && Mathf.Abs(p.y) < 0.05f && (Flat(p) - Flat(spot)).magnitude < 0.6f;
                bool feet = FeetOk(p, p, out _);
                Check(what, onTop && holds && back && feet, "got to " + At(end) + (holds ? "" : ", didn't hold on") + (back ? "" : ", ended at " + At(p)) + (feet ? "" : ", can't stand there"));
            }
            Rooftops.Climb Near(Vector3 p, Predicate<Rooftops.Climb> which)
            {
                Rooftops.Climb best = null; foreach (var c in Rooftops.Climbs) if (!c.Gone && which(c) && (best == null || Flat(c.A - p).sqrMagnitude < Flat(best.A - p).sqrMagnitude)) best = c; return best;
            }

            Hud.CloseModal(); You.ResetAll(); if (InCar) ExitCar();
            SetSpeed(1); Save.minute = 11 * 60; Rig.Bounds = Town.CamBounds; Save.money = Mathf.Max(Save.money, 50000);
            Stand(new Vector3(-4, 0, -16.6f), 270); yield return Play(1.5f);
            Check("the right view", Rig.Eyes == eyes);

            // ----- Fences the other tour didn't get over: what's there? -----
            foreach (var (x, z) in new[] { (56.1f, -42.7f), (121.5f, -21.8f), (622.7f, 0.3f), (224.3f, 450.5f), (741.0f, -505.1f), (-39.0f, -54.8f) })
            {
                var r = Town.Solids.Find(s => (s.center - new Vector2(x, z)).magnitude < 0.15f); if (r.width == 0) { Note("      nothing at " + x + ", " + z); continue; }
                bool alongX = r.width > r.height; var dir = Quaternion.Euler(0, alongX ? 0 : 90, 0) * Vector3.forward; float deep = alongX ? r.height : r.width;
                Stand(new Vector3(x, 0, z) - dir * (deep / 2 + 1.5f), alongX ? 0 : 90); tops.Clear(); asking.Clear(); yield return Fast(0.3f); yield return Push(Vector2.up); yield return Fast(1.3f);
                string seen = ""; foreach (var s in tops) seen += " " + s.Value.top.ToString("0.00"); string roofs = "";
                foreach (var (foot, top) in Town.Roofs) if (foot.Contains(new Vector2(x, z)) || foot.Contains(new Vector2(You.transform.position.x, You.transform.position.z))) roofs += " " + foot + " " + top.ToString("0.0") + " m";
                Note("      " + x + ", " + z + ": " + r + ", tall" + (seen == "" ? " not seen" : seen) + ", guess " + Guess(You.transform.position, dir, 0.4f, 0.4f + deep, false).ToString("0.0") + ", said " + JumpOffer.word + ", buildings" + (roofs == "" ? " none" : roofs));
                yield return Free(); if (!eyes) { Rig.Yaw += 25; yield return Still(Pic("fence-" + Mathf.RoundToInt(x) + "-" + Mathf.RoundToInt(z))); }
            }

            // ----- Town and home -----
            var farm = new List<Rooftops.Climb>(Rooftops.Climbs.FindAll(c => c.End && c.Long > 8)); Note("      " + farm.Count + " silos");
            if (farm.Count > 0) yield return Try("up a silo", farm[0]);
            for (int i = 1; i < farm.Count; i++) yield return Try("silo " + (i + 1), farm[i], false);
            yield return Try("the fuel tank", Rooftops.Climbs.Find(c => !c.Gone && c.Low == null && c.High != null && Mathf.Abs(c.High.Y - 3.7f) < 0.01f && c.High.Area.width < 2.3f));
            yield return Try("the hangar step ladder", Rooftops.Climbs.Find(c => c.End && c.Long < 2 && !c.Gone && You.InTown(c.A)));
            Home.SetEstate(1); yield return null;
            yield return Try("your pool", Rooftops.Climbs.Find(c => c.Into != null && !c.Gone));

            // ----- A tower: the step ladder on a floor being fitted out, and the pool -----
            foreach (var (kind, floor, name) in new[] { (1, 2, "a tower pool"), (2, 0, "a tower step ladder"), (3, 0, "a tower step ladder"), (4, 0, "a tower step ladder") })
            {
                Rooftops.Climb c = null;
                for (int f = floor == 0 ? 3 : floor; f <= (floor == 0 ? 24 : floor) && c == null; f++)
                {
                    if (!InTower || towerIn != kind) { if (InTower) LeaveTower(); EnterTower(kind, f); } else BuildFloor(kind, f);
                    You.ResetAll(); You.Grid = Tower.Grid; TowerCamera(true); yield return null;
                    c = Rooftops.Climbs.Find(q => !q.Gone && (floor == 0 ? q.End : q.Into != null) && q.A.z > 1500);
                }
                if (floor == 0 && c == null) { Note("      no floor being fitted out in tower " + kind); continue; }
                yield return Try(name, c); if (floor == 0) break;
            }
            if (InTower) LeaveTower();

            // ----- Camp, then on duty: the base and the fleet -----
            Save.career = "army"; Save.army = 2; Save.careerLevel = 3; Save.perf = 70; Save.day = 8; Save.minute = 9 * 60 + 5; Save.endedDay = -1; Save.taskDay = -1; Save.lastWorkedDay = -1; Save.hiredDay = 1;
            foreach (var route in new[] { "rifleman", "captain" })
            {
                Save.armyRoute = route; You.ResetAll(); You.Place(new Vector3(31, 0, -56.7f), 0); EnterOffice(); Hud.CloseModal(); yield return Play(0.5f);
                if (route == "rifleman") yield return Try("the camp lookout", Rooftops.Climbs.Find(c => c.High != null && Mathf.Abs(c.High.Y - 4.9f) < 0.01f && !c.Gone));
                ShipOut(); yield return Play(1); Hud.CloseModal(); yield return FlyOut(); yield return Play(1); Hud.CloseModal();
                var o = deployMap.O; DeployCamera(0);
                if (route == "rifleman") { int n = 0; foreach (var c in Rooftops.Climbs.FindAll(q => q.End && !q.Gone && Flat(q.A - o).magnitude < 400)) yield return Try("a radio mast " + ++n, c, n == 1); Check("masts on the base", n >= 2, n.ToString()); }
                else
                {
                    yield return Try("a quay ladder", Near(fleetMap.FleetSpawn, q => q.Dip));
                    int n = 0, tried = 0; foreach (var c in Rooftops.Climbs.FindAll(q => q.Dip && !q.Gone && q.A.z > -5000)) { tried++; n += deployMap.Grid.Walkable(HouseGrid.ToCell(c.Land)) ? 1 : 0; }
                    Check("room to stand by the quay ladders", n >= tried * 0.8f, n + " of " + tried);
                    yield return Try("the fleet fuel tank", Near(fleetMap.FleetSpawn, q => q.High != null && Mathf.Abs(q.High.Y - 8) < 1.5f));
                }
                if (OnLadder) DropLadder(); Rooftops.On = null; FlyBackToCamp();
                yield return Play(1);
            }

            // ----- Norrhamn -----
            var land = Abroad.Lands.Find(l => l.Id == "sweden");
            yield return BuildLand(land, null); Abroad.Here = land; Save.abroad = land.Id; land.Root.gameObject.SetActive(true); You.ResetAll(); You.Grid = null;
            var wet = Rooftops.Climbs.FindAll(c => c.Dip && c.A.z < -5000); Note("      " + wet.Count + " mooring ladders in Norrhamn");
            int shut = 0; foreach (var c in wet) if (!FeetOk(c.Land, c.Land, out _)) shut++; Check("room to stand by the mooring ladders", wet.Count > 0 && shut <= wet.Count / 5, shut + " of " + wet.Count + " blocked");
            for (int kind = 0; kind < 2; kind++)
            {
                var some = wet.FindAll(c => (c.Long > 1.2f) == (kind == 0) && FeetOk(c.Land, c.Land, out _)); Note("      " + some.Count + (kind == 0 ? " on the quays" : " on jetties"));
                for (int i = 0; i < 3 && some.Count > 0; i++)
                {
                    var c = some[i * (some.Count - 1) / 2]; You.Place(c.Land, 0); yield return null; Abroad.Stream(c.Land); PocketPet.Town.EuroRush = true;
                    for (int j = 0; j < 400; j++) { PocketPet.Town.EuroTick(land, c.Land, false); if (!PocketPet.Town.EuroBusy) break; if (j % 4 == 3) yield return null; }
                    PocketPet.Town.EuroRush = false; Note("      ground " + SandFeet.Ground(c.Land).ToString("0.00") + ", rungs from " + c.A.y.ToString("0.00") + " to " + c.B.y.ToString("0.00"));
                    yield return Try((kind == 0 ? "a mooring ladder " : "a jetty ladder ") + (i + 1), c, i == 0);
                }
            }
            Check("no errors", errors.Count == 0, string.Join(" | ", errors));
            Note(bad == 0 ? "ALL PASSED" : bad + " FAILED");
            Time.captureDeltaTime = 0;
        }
    }
}

using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// "eyeslifts" (2700-2769): what every elevator looks like. The glass ones on the towers from the street, the whole ride
    /// up and down The Vantage through your own eyes and from outside, then the parking garages', the residents' garage,
    /// a home's, the hotel's and the control tower's. Report: lifts-report.txt.
    public partial class Life
    {
        IEnumerator LiftLookShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); int bad = 0;
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "lifts-report.txt"), log.ToString()); }
            void Check(string what, bool ok, string more = "") { if (!ok) bad++; Note((ok ? "PASS  " : "FAIL  ") + what + (more == "" ? "" : "  (" + more + ")")); }
            var errors = new List<string>();
            Application.LogCallback hook = (msg, stack, type) => { if (type == LogType.Exception && errors.Count < 30) errors.Add(msg + "\n" + stack); };
            Application.logMessageReceived += hook;
            Time.captureDeltaTime = 1 / 15f;
            IEnumerator Play(float s) { for (float t = 0; t < s; t += Time.deltaTime) yield return null; }
            IEnumerator Fast(float s) { Rig.Cam.enabled = false; yield return Play(s); Rig.Cam.enabled = true; }
            IEnumerator Until(Func<bool> ok, float most) { Rig.Cam.enabled = false; for (float t = 0; !ok() && t < most; t += Time.deltaTime) yield return null; Rig.Cam.enabled = true; }
            IEnumerator Still(string name) { yield return null; yield return null; Time.timeScale = 0; yield return snap(name, 0.3f); Time.timeScale = 1; }
            void Look(float yaw, float pitch) { Rig.Yaw = yaw; Rig.ShoulderPitch = pitch; Rig.Snap(); }
            // From a spot in the world, with the rig out of the way.
            IEnumerator From(string name, Vector3 at, Vector3 to, float fov = 55)
            {
                Rig.FollowTarget = null; yield return null; Rig.enabled = false; Rig.Cam.fieldOfView = fov;
                Rig.Cam.transform.SetPositionAndRotation(at, Quaternion.LookRotation(to - at)); yield return null; yield return Still(name);
                Rig.enabled = true;
            }
            Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

            Hud.CloseModal(); if (InCar) ExitCar(); You.ResetAll(); SetSpeed(1); Save.day = 10; Save.minute = 14 * 60; Save.money = 3000000; Save.wanted = 0; Save.heat = 0;
            BuyTower(0, true); BuyTower(1, false); Hud.CloseModal();

            // ----- From the street -----
            for (int kind = 1; kind >= 0; kind--)
            {
                var hr = Town.HighRises[kind]; int slot = -1; float best = 1e9f;
                for (int i = 0; i < Town.TowerCabs.Count; i++) { float d = Flat(Town.TowerCabs[i].cab.position - hr.Door).magnitude; if (d < best) { best = d; slot = i; } }
                var cab = Town.TowerCabs[slot].cab; string n = (kind == 1 ? 2700 : 2706).ToString();
                You.Place(hr.Stand + V(6, 0, -9), 0); Rig.Bounds = Town.CamBounds; yield return Fast(3);
                float x = cab.position.x, z = cab.position.z;
                yield return Until(() => cab.position.y < 7 && cab.position.y > 1, 90); yield return From(n + "-street", V(x - 7, 1.7f, z - 15), V(x - 1, 5, z));
                yield return Until(() => cab.position.y > 40 && cab.position.y < 60, 90); float y = cab.position.y; yield return From(n + "b-half-way", V(x + 5, y + 1.5f, z - 8), V(x, y + 1.2f, z));
                yield return Until(() => cab.position.y > 94, 90); y = cab.position.y; yield return From(n + "c-top", V(x + 8, y + 5, z - 13), V(x - 1, y, z + 2));
                yield return From(n + "d-whole", V(x - 34, 30, z - 80), V(x - 6, 50, z), 65);
                if (kind == 1) { Save.minute = 21 * 60 + 30; yield return Fast(1); yield return From(n + "e-night", V(x + 9, y - 4, z - 14), V(x, y + 1, z)); yield return From(n + "f-night-base", V(x - 7, 1.7f, z - 13), V(x - 1, 4, z)); Save.minute = 14 * 60; yield return Fast(1); }
            }

            // ----- The Vantage, lobby to the penthouse, through your eyes -----
            Rig.enabled = true; EnterTower(1, 1); You.Place(Tower.O + V(14, 0, 13.4f), 0); Rig.FollowTarget = You.transform; Look(0, 2); yield return Fast(0.6f); Look(0, 2); yield return Still("2710-lobby-doors");
            float longest = 0;
            IEnumerator Trip(string tag, int from, int to, bool eyes, params (float at, string name, float yaw, float pitch)[] pics)
            {
                Rig.SetFirstPerson(eyes); Rig.FollowTarget = You.transform; You.Place(Tower.CabOutside + V(0, 0, -1), 0); Look(0, 2); yield return Fast(0.5f);
                StartCoroutine(RideTo(to)); yield return null; int next = 0; float t = 0; longest = 0; Rig.Cam.enabled = false;
                while (towerRide && t < 60)
                {
                    float before = Time.realtimeSinceStartup; yield return null; longest = Mathf.Max(longest, Time.realtimeSinceStartup - before); t += Time.deltaTime;
                    if (next < pics.Length && t >= pics[next].at)
                    {
                        var p = pics[next++]; Rig.Cam.enabled = true; yield return null; float yaw = Rig.Yaw, pitch = Rig.ShoulderPitch;
                        if (p.yaw > -999) Look(p.yaw, p.pitch);
                        Note($"      {p.name}: {t:0.0} s, view {Rig.Yaw:0} eyes {Rig.Eyes}, body {You.transform.eulerAngles.y:0} at {(You.transform.position - Tower.O):0.0}");
                        yield return Still(p.name); if (p.yaw > -999) Look(yaw, pitch); Rig.Cam.enabled = false;
                    }
                }
                Rig.Cam.enabled = true; Check(tag + ": out on floor " + to, Tower.OnFloor == to && !towerRide && !Hud.StickAway, t.ToString("0.0") + " s, longest frame " + (longest * 1000).ToString("0") + " ms");
                yield return Fast(0.4f);
            }
            const float As = -1000;
            yield return Trip("up", 1, 24, true, (1.6f, "2711-doors-open", As, 0), (3.6f, "2712-in-the-cab", As, 0), (5.2f, "2713-leaving", As, 0), (7.5f, "2714-out", 0, 8), (8.2f, "2715-down", 20, 60), (8.8f, "2716-back", 180, 4), (9.3f, "2717-side", 100, 4), (9.8f, "2718-up", 200, -50), (12.5f, "2719-high", 0, 14), (15.5f, "2720-coming-in", As, 0));
            yield return Still("2721-penthouse-floor");
            Save.minute = 21 * 60 + 30; yield return Fast(0.5f);
            yield return Trip("down at night", 24, 6, true, (6.5f, "2722-night-out", 0, 12), (8f, "2723-night-back", 190, 4));
            Save.minute = 14 * 60; yield return Fast(0.5f);
            yield return Trip("third person", 6, 20, false, (1.5f, "2724-third-doors", As, 0), (5.2f, "2725-third-leaving", As, 0), (7.5f, "2726-third-half", As, 0), (10f, "2727-third-late", As, 0));
            yield return Trip("one floor", 20, 21, true, (5f, "2728-one-floor", As, 0));
            yield return Trip("to the roof", 21, 25, true); yield return Still("2729-roof"); Look(0, 4); You.Place(Tower.O + V(14, 0, 13.4f), 0); Look(0, 4); yield return Fast(0.3f); Look(0, 4); yield return Still("2730-roof-doors");
            BuildFloor(1, 12); You.Place(Tower.O + V(14, 0, 15.4f), 0); Look(0, 4); yield return Fast(0.4f); Look(0, 4); yield return Still("2731-hall-doors");
            LeaveTower(); EnterTower(0, 12); You.Place(Tower.O + V(14, 0, 14.4f), 0); Rig.FollowTarget = You.transform; Look(0, 4); yield return Fast(0.4f); Look(0, 4); yield return Still("2732-halden-doors");
            yield return Trip("Halden", 12, 3, true, (6f, "2733-halden-out", 0, 10), (7f, "2734-halden-back", 180, 4)); LeaveTower();

            // ----- The parking garages' glass one -----
            foreach (var g in ParkingGarage.All)
            {
                string n = "274" + g.Id; You.ResetAll(); ParkingGarage.FootY = 0; You.Place(g.LiftStand, 180); Rig.FollowTarget = You.transform; Look(180, 0); yield return Fast(2); Look(180, 0); yield return Still(n + "-garage-doors");
                var mid = g.LiftCab; yield return From(n + "b-garage-street", mid + V(-8, 1.7f, -13), mid + V(0, 4, 0)); Rig.FollowTarget = You.transform; Look(180, 0);
                StartCoroutine(GarageRide(g, g.Levels - 1)); yield return Until(() => garageRide && ParkingGarage.FootY > ParkingGarage.H * 0.9f, 20); Look(180, 6); yield return Still(n + "c-garage-ride"); Look(0, 4); yield return Still(n + "d-garage-ride-doors"); yield return Until(() => !garageRide, 25);
                Check("garage " + g.Id + " ride", !garageRide && ParkingGarage.FootY > 1); yield return GarageRide(g, 0); if (g.Id >= 2) break;
            }

            // ----- Under The Vantage, and a home's -----
            var b = Basement.ById(Basement.FirstId);
            if (b != null)
            {
                StartCoroutine(RideFromGarage(b, 1)); yield return Until(() => !garageRide && !towerRide, 40); Check("garage to the lobby", InTower && Tower.OnFloor == 1);
                StartCoroutine(RideToGarage(b)); yield return Until(() => garageRide && ParkingGarage.FootY < -3.2f, 40); Look(b.LiftOut, 4); yield return Still("2750-basement-cab"); Look(b.LiftOut, 30); yield return Still("2750b-basement-cab-down"); yield return Until(() => !garageRide && !towerRide, 40);
                Check("back down to the cars", Basement.Here == b); You.Place(b.LiftStand, b.LiftOut + 180); Look(b.LiftOut + 180, 2); yield return Fast(1.2f); Look(b.LiftOut + 180, 2); yield return Still("2751-basement-doors");
                Basement.Here = null; ParkingGarage.FootY = 0; You.Place(Town.VantageStand, 180); yield return Fast(0.5f);
            }

            // ----- The hotel and the control tower -----
            EnterSummit(); yield return Until(() => summit != null && !summit.Unfinished, 30);
            if (summit != null)
            {
                var s = Flat(summit.St["lift0"].Stand); You.Place(s + V(0, 0, -1.6f), 0); Look(0, 2); yield return Fast(0.4f); Look(0, 2); yield return Still("2755-hotel-doors");
                StartCoroutine(SummitRide(summit, 1)); yield return Until(() => You.transform.position.z > s.z + 1.7f, 10); yield return Until(() => ridePill != null && ridePill.gameObject.activeSelf, 6); Look(180, 2); yield return Still("2756-hotel-cab"); Look(20, -10); yield return Still("2757-hotel-cab-back"); Look(180, 2); yield return Until(() => !garageRide, 20); var r = Flat(summit.St["lift1"].Stand); You.Place(r + V(0, 0, -2.6f), 0); Look(0, -4); yield return Fast(0.4f); Look(0, -4); yield return Still("2758-hotel-floor-9");
            }
            PlanConcourse(2); var c = Concourse(2); yield return Until(() => !c.Unfinished, 40); EnterTerminal(c, c.TowerDoor.Stand, 90); Look(90, 2); yield return Fast(0.4f); Look(90, 2); yield return Still("2760-tower-lift-door");
            StartCoroutine(TowerLiftRide(true)); yield return Until(() => garageRide && You.transform.position.x > c.TowerLift.Out.x + 2.9f, 10); yield return Fast(0.9f); yield return Still("2760b-tower-lift-cab"); yield return Until(() => towerCab != null && ShopIn == towerCab, 30); yield return Still("2760c-tower-lift-coming"); yield return Until(() => !garageRide, 30);
            Check("control tower: up", ShopIn == towerCab && !Hud.StickAway && !garageRide); yield return Still("2761-tower-top"); You.Place(Flat(towerCab.S + V(8, 0, 5.4f)), 0); Look(0, 0); yield return Fast(0.6f); Look(0, 0); yield return Still("2761b-tower-top-doors");
            yield return TowerLiftRide(false); Check("control tower: back down", ShopIn != null && ShopIn == Concourse(2) && !Hud.StickAway && !garageRide); Look(270, 2); yield return Still("2762-back-in-the-concourse");

            // ----- A home's -----
            foreach (var h in Homes.FindAll(x => x.Kind == "beach" && x.Residence)) { EnterResidence(h); yield return Until(() => ShopIn != null && !ShopIn.Unfinished && ShopIn.Elevator != null, 20); var l = ShopIn != null ? ShopIn.Elevator : null; if (l == null) { Note("      " + h.Name + ": no elevator"); continue; } You.Place(l.Out, l.OutYaw + 180); Look(l.OutYaw + 180, 2); yield return Fast(1.4f); Look(l.OutYaw + 180, 2); yield return Still("2765-home-elevator"); break; }

            Application.logMessageReceived -= hook; foreach (var e in errors) Note("ERROR " + e); Time.captureDeltaTime = 0; Rig.SetFirstPerson(true);
            Note(bad == 0 && errors.Count == 0 ? "ALL PASS" : bad + " FAILED, " + errors.Count + " errors");
        }
    }
}

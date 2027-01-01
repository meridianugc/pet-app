using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

namespace PocketPet
{
    /// The "trainjobs" test tour: Rome to Florence with the silver case and the strongbox on the way, paid on the platform,
    /// then a roof in Florence and somebody who steps off the next train.
    public partial class Life
    {
        IEnumerator EuroJobShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new System.Text.StringBuilder(); int bad = 0;
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "jobs-report.txt"), log.ToString()); }
            void Check(string what, bool ok) { if (!ok) bad++; Note((ok ? "ok    " : "FAIL  ") + what); }
            Hud.CloseModal(); You.ResetAll(); if (InCar) ExitCar(); SetSpeed(1); Save.day = 8; Save.minute = 11 * 60; Save.money = 50000; Save.wanted = 0; Save.heat = 0; Save.trainJobDay = -1; Save.abroad = "italy"; CameraRig.ThirdPerson = false; copForce = 0;
            var land = LandOf("italy"); yield return BuildLand(land, null); Abroad.Here = land; land.Root.gameObject.SetActive(true); Hud.Root.gameObject.SetActive(true); var line = land.Line; You.Place(line.Stops[0].Track, 0); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Snap(); Abroad.Stream(You.transform.position, true); yield return Until2(() => EuroReady, 120); Check("trains stand", EuroReady); if (!EuroReady) yield break;
            for (int k = -4; k < 40; k++) euroPicks[(0, k)] = "Florence"; for (int i = 0; i < 400 && !(euroDo[0].Stop == 0 && EuroHeading(line, 0) == "Florence"); i++) { euroTime += 1; yield return null; } Check("a train to Florence", euroDo[0].Stop == 0); euroTime += Mathf.Max(0, euroDo[0].Left - 6); yield return null; EuroOn(0, 1, new Vector3(Town.TrainAisle, EuroRail.FloorY, 2)); yield return null; Check("aboard", EuroAboard); if (!EuroAboard) yield break;
            yield return Until2(() => euroDo[0].V > 3, 30); skipFlight = true; yield return null; yield return null; for (int i = 0; i < 600 && euroTrip == null; i++) yield return null; Check("out in the country", euroTrip != null); if (euroTrip == null) yield break; euroTrip.Skip = false; euroTrip.Whole = 64 * 400;
            void Be(int car, float x, float z, float yaw) { euroCar = car; euroLocal = new Vector3(x, EuroRail.FloorY, z); var t = euroCars[0, car].T; euroLast = You.transform.position = t.TransformPoint(euroLocal); Rig.Yaw = t.eulerAngles.y + yaw; Rig.Pitch = 8; Rig.Snap(); }
            Be(2, 0.4f, 0.8f, 230); yield return Until2(() => euroFolk.Count > 8, 40); Be(2, 0.4f, 0.8f, 230); yield return null; Check("there's work behind the bar", TrainOfferOpen && euroFolk.Exists(f => f.Bar)); TrainOffer(); yield return null; yield return snap("2816-the-offer", 0.6f); Hud.CloseModal(); if (Hud.Dial != null) Destroy(Hud.Dial.gameObject); yield return null;

            // ----- The case.
            TrainStart(TrainTask.Swap); var r = rideJob; Check("the case is there", r != null && r.Thing != null); if (r == null) yield break; Be(r.Car, 0.35f, r.At.z + 0.5f, r.At.x < 0 ? 215 : 145); yield return null; yield return snap("2817-the-case", 0.4f); float time = 0; while (rideJob == r && !r.Got && time < 120) { time += Time.unscaledDeltaTime; r.Busy = r.Look > 0.7f; yield return null; } Check($"swapped while they looked away ({time:0} s)", r.Got && trainPay == "Florence");
            int cash = Save.money; TrainPayDay("Florence"); Check("paid for it", Save.money == cash + 22000);

            // ----- The strongbox.
            Save.trainJobDay = -1; if (euroTrip == null) { Check("still on the way", false); yield break; } TrainStart(TrainTask.Box); r = rideJob; Check("the strongbox is there", r != null); if (r == null) yield break; Be(r.Car, 0.25f, r.At.z + 0.7f, 150); yield return null; yield return snap("2818-the-strongbox", 0.4f); time = 0; bool shot = false; while (rideJob == r && !r.Got && time < 240) { time += Time.unscaledDeltaTime; r.Busy = r.Loud > 0.2f; if (!shot && r.Mark != null && Mathf.Abs(r.GuardZ) < 2) { shot = true; Rig.Yaw = euroCars[0, r.Car].T.eulerAngles.y; Rig.Snap(); yield return snap("2819-the-guard", 0.1f); } yield return null; } Check($"open, drilling only when it's loud ({time:0} s, heard {r.Heat:0.00})", r.Got);
            int dirty = Save.dirty; if (euroTrip != null) euroTrip.Skip = true; yield return Until2(() => euroTrip == null && euroDo[euroTrain < 0 ? 0 : euroTrain].Stop >= 0, 240); yield return null; yield return null; Check("in Florence", Abroad.Here != null && Abroad.Here.Id == "florence"); Check("the stranger pays", Save.dirty > dirty); Note($"{PerfLog.UsedGb:0.00} GB in Florence"); if (EuroAboard) EuroOff(); yield return null;

            // ----- Ninety seconds.
            land = Abroad.Here; line = land.Line; var front = line.Stops[0].Front; CityNest nest = new CityNest { Id = "station", Name = "By the station", Land = land.Id, In = _ => true, Lo = 7, Hi = 45 }; var roof = PocketPet.Town.EuroFlatRoofs.Where(f => land.Area.Overlaps(f.foot) && f.foot.width > 6 && f.foot.height > 6 && f.foot.width < 21 && f.foot.height < 21 && f.top > 7).OrderBy(f => Mathf.Abs((f.foot.center - new Vector2(front.x, front.z)).magnitude - 90)).FirstOrDefault(); Note($"a roof {(roof.foot.center - new Vector2(front.x, front.z)).magnitude:0} m from the station, {roof.top:0} m up");
            var at = new Vector3(roof.foot.center.x, roof.top, roof.foot.center.y); var look = front - at; float yaw = Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg; yield return GoSee(new Vector3(at.x, 0, at.z)); You.ResetAll(); You.Place(at, yaw); Rooftops.Found.Y = at.y; Rooftops.On = Rooftops.Found; Rooftops.Aloft = true; RoofMap.Look(at, true); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Yaw = yaw; Rig.Snap(); for (int i = 0; i < 30; i++) yield return null; int rifle = System.Array.FindIndex(Arms.Guns, g => g.Sniper); Save.guns = new System.Collections.Generic.List<int> { rifle }; Save.gun = rifle; Save.ammo[3] = 200; GoProne(); for (int i = 0; i < 20; i++) yield return null; if (!Sniping) Note($"free {OnFootFree}, feet {OnFeet}, no {NestBlocked(Save)}, on a roof {ProneOnRoof}, deck {(Rooftops.On == null ? "none" : Rooftops.On.Y.ToString("0.0") + (Rooftops.On.Mapped ? " mapped" : ""))}, open {RoofMap.Open(You.transform.position, at.y)}, me {You.transform.position}, a nest {NestAtFeet() != null}"); Check("lying on the roof", Sniping); if (!Sniping) { Note("FAILED: " + (bad)); yield break; }
            Save.dealOn = true; contractCool = 0; trainMarkForce = 1; TakeContract(); Check("somebody's on the next train", trainMark != null); if (trainMark == null) Note($"    {lanes.Count} pavements, nearest {(lanes.Count == 0 ? 0 : lanes.Min(l => Flat(l.a - front).magnitude)):0} m from the station"); else { var lane = trainMark.Lane; yield return Until2(() => contract != null, 90); Check("stepped off", contract != null); Check("ninety seconds", contractUntil - Time.time > 60 && contractUntil - Time.time <= 90); if (contract != null) { scoped = true; zoomIx = 1; AimAt(contract.Pos + Vector3.up * 1.2f); yield return snap("2820-ninety-seconds", 0.6f); } }
            LeaveNest(false); copForce = trainMarkForce = -1; Note($"{PerfLog.UsedGb:0.00} GB used at the end"); Note(bad == 0 ? "PASS" : "FAILED: " + bad);
        }
    }
}

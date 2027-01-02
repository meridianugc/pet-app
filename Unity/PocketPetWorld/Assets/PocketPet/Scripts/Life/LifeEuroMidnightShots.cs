using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace PocketPet
{
    /// The "trainmidnight" test tour: a full passport, the letter, a train after eleven, the people on it, the northern
    /// lights, the conductor, and the morning at the other end.
    public partial class Life
    {
        IEnumerator MidnightShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new System.Text.StringBuilder(); int bad = 0;
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "midnight-report.txt"), log.ToString()); }
            void Check(string what, bool ok) { if (!ok) bad++; Note((ok ? "ok    " : "FAIL  ") + what); }
            Hud.CloseModal(); You.ResetAll(); if (InCar) ExitCar(); SetSpeed(1); Save.day = 8; Save.money = 5000; Save.wanted = 0; Save.heat = 0; CameraRig.ThirdPerson = false; copForce = 0; Save.midnight = 0; Save.stamps.Clear(); var pages = PassportPages; Note(pages.Count + " countries in the passport");
            for (int i = 1; i < pages.Count; i++) Save.stamps.Add(pages[i]); Check("one empty page left", PassportLeft == 1); midnightLook = 0; MidnightTick(0.1f); Check("no letter yet", Save.midnight == 0); Save.stamps.Add(pages[0]); midnightLook = 0; MidnightTick(0.1f); Check("the letter comes", Save.midnight == 1); yield return snap("2830-the-letter", 1f);
            Save.minute = 23 * 60 + 20; Save.abroad = "italy"; var land = LandOf("italy"); yield return BuildLand(land, null); Abroad.Here = land; land.Root.gameObject.SetActive(true); Hud.Root.gameObject.SetActive(true); var line = land.Line; You.Place(line.Stops[0].Track, 0); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Snap(); Abroad.Stream(You.transform.position, true); yield return Until2(() => EuroReady, 120); Check("trains stand", EuroReady); if (!EuroReady) yield break; midnightLook = 0; yield return null; Check("tonight's the night", MidnightDue);
            for (int k = -4; k < 40; k++) euroPicks[(0, k)] = "Florence"; for (int i = 0; i < 400 && !(euroDo[0].Stop == 0 && EuroHeading(line, 0) == "Florence"); i++) { euroTime += 1; yield return null; } midnightLong = 2600; Save.minute = 23 * 60 + 30; euroTime += Mathf.Max(0, euroDo[0].Left - 6); yield return null; EuroOn(0, 1, new Vector3(Town.TrainAisle, EuroRail.FloorY, 2)); yield return null; Check("aboard", EuroAboard); if (!EuroAboard) yield break; int seat = EuroFreeSeat(euroCars[0, 1]); if (seat >= 0) EuroSit(seat); void Rest() => midnightLong = 230;
            yield return Until2(() => euroDo[0].V > 3, 30); skipFlight = true; yield return null; yield return null; for (int i = 0; i < 900 && euroTrip == null; i++) yield return null; Check("the last trip", MidnightOn); if (!MidnightOn) yield break; euroTrip.Skip = false; yield return Until2(() => euroFolk.Count > 8, 60); int known = 0; foreach (var f in euroFolk) if (f.Say != null) known++; Check("you know everybody", known >= 8); Note($"{known} people, {euroLeft:0} minutes to go");
            void Look(float yaw, float pitch) { Rig.Yaw = euroCars[0, euroCar].T.eulerAngles.y + yaw; Rig.Pitch = pitch; Rig.Snap(); } yield return Until2(() => midnightSky != null && midnightSky.Strength > 0.9f, 60); Rig.Yaw = You.transform.eulerAngles.y; Rig.Pitch = 2; yield return Until2(() => euroFolk.Count > 11, 60); Rig.Snap(); yield return snap("2831-everybody", 0.2f); Look(euroLocal.x < 0 ? -90 : 90, -9); yield return snap("2832-northern-lights", 0.2f);
            euroTrip.Gone = Mathf.Max(euroTrip.Gone, euroTrip.Whole * 0.46f); yield return Until2(() => conductorStep >= 2, 90); Check("the conductor stops at your seat", conductorStep >= 2 && conductor != null && Flat(conductor.transform.position - You.transform.position).magnitude < 2.6f); Note($"step {conductorStep}, {(conductor == null ? -1 : Flat(conductor.transform.position - You.transform.position).magnitude):0.0} m away"); if (conductor != null) { var to = Flat(conductor.transform.position - You.transform.position); Rig.Yaw = Quaternion.LookRotation(to).eulerAngles.y; Rig.Pitch = -4; Rig.Snap(); } yield return snap("2833-tickets-please", 0.2f); int cash = Save.money; yield return Until2(() => Save.midnight == 2, 60); Check("the golden ticket", Save.midnight == 2 && Save.money >= 250000 && Knows("italy")); Rest(); yield return Until2(() => conductor == null, 90); Check("and he walks on", conductor == null);
            if (euroTrip != null) euroTrip.Skip = true; yield return Until2(() => euroTrip == null && euroDo[euroTrain < 0 ? 0 : euroTrain].Stop >= 0, 240); yield return null; yield return null; Check($"morning in Florence ({Save.minute / 60:0.0})", Abroad.Here != null && Abroad.Here.Id == "florence" && Save.minute > 5 * 60 && Save.minute < 9 * 60); Check("only once", !MidnightDue && midnightRide == null); EuroOff(); yield return null; yield return snap("2834-morning", 0.4f); Note($"{PerfLog.UsedGb:0.00} GB used"); Note(bad == 0 ? "PASS" : "FAILED: " + bad);
        }
    }
}

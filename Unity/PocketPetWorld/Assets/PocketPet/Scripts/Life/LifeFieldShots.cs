using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tour "field" (shots 1270-1295): Eastgate Field for sale, bought (the airstrip), a
    /// scenic flight from taxi to the flare, Eastgate Regional with a turboprop landing, then
    /// Eastgate International with jets at the gates, an arrival, the rooms, the dials and the
    /// Hustles page. The report lists what was built and how each flight and arrival went.
    public partial class Life
    {
        IEnumerator FieldShots(Func<string, float, IEnumerator> snap, string folder)
        {
            void Cam(Vector3 focus, float yaw, float pitch, float dist) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = focus; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = dist; }
            var log = new StringBuilder();
            void Report() => File.WriteAllText(Path.Combine(folder, "field-report.txt"), log.ToString());
            Hud.CloseModal(); You.ResetAll();
            if (InCar) ExitCar();
            SetSpeed(1);
            Save.wanted = 0; Save.heat = 0; Save.money = Mathf.Max(Save.money, 12000000);
            Save.day = 23; Save.minute = 14 * 60;
            Rig.Bounds = Town.CamBounds;
            var door = Town.FieldStand;
            var site = Town.Site("eastgate");
            log.AppendLine("site " + (site != null ? site.Door + " stand " + site.Stand : "MISSING"));
            log.AppendLine("roads: " + string.Join(", ", Town.Roads.FindAll(r => r.Name == "Airfield Road" || r.Name == "Eastgate Boulevard").ConvertAll(r => r.Name + " " + r.At + " " + r.From + ".." + r.To)));
            int Count() { int n = 0; foreach (var r in Town.Solids) if (r.Overlaps(Town.FieldArea)) n++; return n; }

            // Stage 0: for sale.
            You.Place(door, 0);
            Cam(new Vector3(1690, 0, 800), 205, 34, 150);
            yield return snap("1270-field-for-sale", 3.2f);
            Cam(door + new Vector3(0, 3, 0), 180, 12, 30);
            yield return snap("1271-field-office", 1.8f);
            log.AppendLine("stage " + FieldTier + " built " + fieldBuilt + ", solids in the field " + Count());
            // The road in, from the I-25 stack.
            Cam(new Vector3(1830, 0, 560), 150, 22, 90);
            yield return snap("1272-road-in", 2.2f);

            // Stage 1: bought.
            BuyBiz("eastgate"); Hud.CloseModal();
            FieldTick();
            log.AppendLine("bought: owned " + OwnField + ", stage " + FieldTier + ", plane " + (fieldPlane != null) + ", solids " + Count());
            Cam(new Vector3(1690, 0, 790), 210, 34, 130);
            yield return snap("1273-airstrip", 2.8f);
            if (fieldPlane != null) { Cam(fieldPlane.position + Vector3.up * 1.5f, fieldParkYaw + 220, 14, 13); yield return snap("1274-skylark", 1.6f); }
            EnterBiz("eastgate");
            if (bizRooms.TryGetValue("eastgate", out var room1)) log.AppendLine("office stations: " + string.Join(", ", room1.St.Keys) + " size " + room1.W + "x" + room1.D);
            yield return snap("1275-pilots-office", 2.2f);
            LeaveBiz();

            // A scenic flight, from the hangar to the flare.
            int m0 = Save.money;
            StartCoroutine(FieldFlight(0, false));
            yield return snap("1276-taxi", 4.0f);
            float w = 0;
            while (fieldFlying && (fieldPlane == null || fieldPlane.position.y < 12) && w < 60) { w += Time.unscaledDeltaTime; yield return null; }
            yield return snap("1277-takeoff", 0.2f);
            w = 0; while (fieldFlying && (fieldPlane == null || fieldPlane.position.z > 300) && w < 90) { w += Time.unscaledDeltaTime; yield return null; }
            yield return snap("1278-over-silver-bay", 0.2f);
            w = 0; while (fieldFlying && (miniPanel == null || !miniPanel.gameObject.activeInHierarchy) && w < 90) { w += Time.unscaledDeltaTime; yield return null; }
            yield return snap("1279-flare", 0.4f);
            w = 0; while (fieldFlying && w < 90) { w += Time.unscaledDeltaTime; yield return null; }
            log.AppendLine("scenic flight: done " + !fieldFlying + " in " + w.ToString("F0") + "s after the flare, paid " + (Save.money - m0) + ", flights " + Save.fieldFlights);
            yield return snap("1280-back-at-the-hangar", 1.2f);

            // Stage 2: Eastgate Regional, and a turboprop coming in.
            Save.fieldTier = 2; if (bizRooms.TryGetValue("eastgate", out var r1)) { bizRooms.Remove("eastgate"); Destroy(r1.gameObject); }
            ApplyField();
            log.AppendLine("regional: built " + fieldBuilt + ", solids " + Count());
            Cam(new Vector3(1680, 0, 860), 215, 36, 170);
            yield return snap("1281-regional", 3.0f);
            Cam(door + new Vector3(0, 4, 0), 185, 14, 46);
            yield return snap("1282-regional-terminal", 1.6f);
            EnterBiz("eastgate");
            yield return snap("1283-regional-inside", 2.2f);
            LeaveBiz();
            You.Place(door, 0);
            fieldNextTraffic = 0; FieldTick();
            log.AppendLine("traffic started " + (fieldTraffic != null));
            w = 0; while (fieldMover != null && fieldMover.transform.position.y > 16 && w < 40) { w += Time.unscaledDeltaTime; yield return null; }
            if (fieldMover != null) { Cam(fieldMover.transform.position, 250, 12, 60); }
            yield return snap("1284-turboprop-landing", 0.3f);
            w = 0; while (fieldTraffic != null && w < 90) { w += Time.unscaledDeltaTime; yield return null; }
            log.AppendLine("turboprop arrival done " + (fieldTraffic == null) + " gate full " + fieldGateFull + " in " + w.ToString("F0") + "s");
            Cam(new Vector3(1650, 0, 760), 200, 28, 50);
            yield return snap("1285-turboprop-at-stand", 1.2f);

            // Stage 3: Eastgate International.
            Save.fieldTier = 3; if (bizRooms.TryGetValue("eastgate", out var r2)) { bizRooms.Remove("eastgate"); Destroy(r2.gameObject); }
            ApplyField();
            log.AppendLine("international: built " + fieldBuilt + ", solids " + Count());
            Cam(new Vector3(1680, 0, 940), 220, 40, 260);
            yield return snap("1286-international", 3.4f);
            Cam(door + new Vector3(0, 7, 0), 185, 12, 70);
            yield return snap("1287-international-front", 1.8f);
            Cam(new Vector3(1630, 4, 860), 120, 22, 70);
            yield return snap("1288-jet-gates", 1.6f);
            Cam(new Vector3(1610, 10, 1100), 140, 24, 90);
            yield return snap("1289-tower-and-cargo", 1.6f);
            EnterBiz("eastgate");
            if (bizRooms.TryGetValue("eastgate", out var room3)) log.AppendLine("hall stations: " + string.Join(", ", room3.St.Keys) + " size " + room3.W + "x" + room3.D);
            yield return snap("1290-international-hall", 2.4f);
            LeaveBiz();
            You.Place(door, 0);
            fieldNextTraffic = 0; FieldTick();
            w = 0; while (fieldMover != null && fieldMover.transform.position.y > 20 && w < 40) { w += Time.unscaledDeltaTime; yield return null; }
            if (fieldMover != null) Cam(fieldMover.transform.position, 245, 10, 90);
            yield return snap("1291-jet-landing", 0.3f);
            w = 0; while (fieldTraffic != null && w < 120) { w += Time.unscaledDeltaTime; yield return null; }
            log.AppendLine("jet arrival done " + (fieldTraffic == null) + " gate full " + fieldGateFull + " in " + w.ToString("F0") + "s");
            Cam(new Vector3(1630, 4, 860), 140, 20, 60);
            yield return snap("1292-jet-at-gate-4", 1.0f);

            // The dials and the Hustles page.
            FlyDial();
            yield return snap("1293-fly-dial", 3.5f);
            Hud.Dial?.Close();
            FieldGrowDial();
            yield return snap("1294-grow-dial", 3.5f);
            Hud.Dial?.Close();
            int before = Save.money; Save.fieldLeaseDay = -1; FieldNewDay();
            log.AppendLine("gate rent " + (Save.money - before));
            hustlePage = AirPage; OpenHustles();
            yield return snap("1295-hustles-airfield", 1.6f);
            Hud.CloseModal();
            Report();
        }
    }
}

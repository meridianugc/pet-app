using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tour "eastgate" (shots 1440-1479): the outside of Eastgate International at eye level, by day and by night: terminal,
    /// gates, tower, cargo, fire station, hangars, stands, the far side of the runway. Then the regional field's new tower, a
    /// minute of ramp traffic (does it move, does it stop for you), and how long the field takes to go up.
    public partial class Life
    {
        IEnumerator EastgateShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "eastgate-report.txt"), log.ToString()); }
            Hud.CloseModal(); You.ResetAll(); if (InCar) ExitCar(); Hud.Safe.gameObject.SetActive(false); SetSpeed(1); Save.wanted = 0; Save.heat = 0; Save.money = Mathf.Max(Save.money, 12000000); Save.day = 23; Save.minute = 14 * 60;
            You.Place(Town.FieldStand, 0); BuyBiz("eastgate"); Hud.CloseModal(); Save.fieldTier = 3; var clock = System.Diagnostics.Stopwatch.StartNew(); ApplyField(); Note($"the field went up in {clock.ElapsedMilliseconds} ms"); FieldTick();
            { long tris = 0; int calls = 0; foreach (var f in fieldRoot.GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh != null) { tris += f.sharedMesh.GetIndexCount(0) / 3; calls++; } Note($"shapes {calls}, triangles {tris}, solids {fieldSolids.Count}, tops {fieldTops.Count}"); }
            Rig.Bounds = new Rect(-3000, -3000, 6000, 6000); Rig.MaxDistanceOverride = 2600;
            IEnumerator From(string name, Vector3 eye, Vector3 at, float fov = 64)
            {
                You.Place(new Vector3(eye.x, 0, eye.z), 0); You.gameObject.SetActive(false); Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null; Rig.Focus = eye;
                for (int i = 0; i < 150; i++) { Rig.Cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(at - eye)); Rig.Cam.fieldOfView = fov; yield return null; }
                yield return snap(name, 1); Note($"{name}: {fieldCrewUp} crew, {1 / Mathf.Max(Time.smoothDeltaTime, 0.001f):0} fps");
            }
            yield return From("1440-front", new Vector3(1622, 1.7f, 640), new Vector3(1645, 7, 680), 70);
            yield return From("1441-hall-through-glass", new Vector3(1628, 1.7f, 665), new Vector3(1648, 3.6f, 680), 74);
            yield return From("1442-gates", new Vector3(1674, 1.7f, 760), new Vector3(1612, 4, 830));
            yield return From("1443-jet-bridge", new Vector3(1622.5f, 1.7f, 757), new Vector3(1613, 3.6f, 778), 70);
            yield return From("1444-under-the-wing", new Vector3(1640, 1.7f, 793), new Vector3(1618, 2, 784), 70);
            yield return From("1445-marshaller", new Vector3(1622, 1.7f, 866), new Vector3(1608, 1.6f, 859), 56);
            yield return From("1446-tower", new Vector3(1652, 1.7f, 1010), new Vector3(1602, 21, 1046), 70);
            yield return From("1447-cargo", new Vector3(1676, 1.7f, 1080), new Vector3(1648, 4, 1116), 70);
            yield return From("1448-fire-station", new Vector3(1658, 1.7f, 1232), new Vector3(1612, 3.6f, 1245));
            yield return From("1449-headquarters-works", new Vector3(1668, 1.7f, 1330), new Vector3(1606, 12, 1376), 70);
            yield return From("1450-hangar-1", new Vector3(1676, 1.7f, 1424), new Vector3(1612, 7, 1446), 70);
            yield return From("1451-in-hangar-1", new Vector3(1628, 1.7f, 1423), new Vector3(1594, 5, 1450), 76);
            yield return From("1452-hangar-1-office", new Vector3(1597, 1.7f, 1456), new Vector3(1585, 1.7f, 1467), 70);
            yield return From("1453-in-hangar-2", new Vector3(1629, 1.7f, 1534), new Vector3(1600, 3.6f, 1506), 76);
            yield return From("1454-stands", new Vector3(1662, 1.7f, 1552), new Vector3(1616, 3, 1586));
            yield return From("1455-ramp-crew", new Vector3(1611, 1.7f, 1594), new Vector3(1617, 1.4f, 1587), 66);
            yield return From("1456-fuel-farm", new Vector3(1652, 1.7f, 1772), new Vector3(1602, 4, 1800));
            yield return From("1457-run-up", new Vector3(1690, 1.7f, 1836), new Vector3(1646, 2.4f, 1866));
            yield return From("1458-runway-side", new Vector3(1750, 1.7f, 950), new Vector3(1765, 3.5f, 992), 66);
            yield return From("1459-radar", new Vector3(1757, 1.7f, 1520), new Vector3(1778, 8, 1546), 62);
            yield return From("1460-taxi-signs", new Vector3(1690, 1.7f, 872), new Vector3(1704, 0.8f, 892), 60);
            yield return From("1461-from-above", new Vector3(1800, 130, 600), new Vector3(1630, 0, 880), 62);
            yield return From("1462-north-from-above", new Vector3(1800, 120, 1300), new Vector3(1620, 0, 1560), 62);
            Save.minute = 21 * 60 + 30; yield return null;
            yield return From("1465-front-night", new Vector3(1622, 1.7f, 640), new Vector3(1645, 7, 680), 70); yield return From("1466-gates-night", new Vector3(1674, 1.7f, 760), new Vector3(1612, 4, 830)); yield return From("1467-hangar-night", new Vector3(1676, 1.7f, 1424), new Vector3(1612, 7, 1446), 70); yield return From("1468-stands-night", new Vector3(1662, 1.7f, 1552), new Vector3(1616, 3, 1586)); yield return From("1469-tower-night", new Vector3(1652, 1.7f, 1010), new Vector3(1602, 21, 1046), 70);
            Save.minute = 14 * 60;
            {
                // Vehicles: they drive while you're aside, and wait when you stand in their lane.
                You.Place(new Vector3(1675, 0, 860), 0); Rig.Cam.transform.position = new Vector3(1675, 1.7f, 860); var r = fieldRigs[0]; float d0 = r.D, t0 = Time.time; while (Time.time - t0 < 10) { Rig.Cam.transform.position = new Vector3(1675, 1.7f, 860); yield return null; } float went = r.D - d0; Note((went > 25 ? "PASS" : "FAIL") + $"  a bag train drove {went:0} m in 10 s");
                var ahead = OnLoop(r, r.D + 24).at; You.Place(ahead, 0); t0 = Time.time; while (Time.time - t0 < 9) { Rig.Cam.transform.position = ahead + Vector3.up * 1.7f; yield return null; } float gap = (r.T.localPosition - ahead).magnitude; Note((r.Now < 0.1f && gap > 2.5f ? "PASS" : "FAIL") + $"  it stopped {gap:0.0} m from you");
            }
            Save.fieldTier = 2; ApplyField(); FieldTick(); yield return From("1470-regional-tower", new Vector3(1650, 1.7f, 905), new Vector3(1610, 9, 932), 66); yield return From("1471-regional-ramp", new Vector3(1686, 1.7f, 712), new Vector3(1630, 3, 750), 66);
            Save.fieldTier = 1; ApplyField(); FieldTick(); yield return From("1472-airstrip", new Vector3(1680, 1.7f, 690), new Vector3(1630, 3, 704), 66); Hud.Safe.gameObject.SetActive(true); Note("done");
        }
    }
}

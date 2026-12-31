using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tour "runways" (shots 1400-1429): the long runways at Eastgate and Maple International from above and at
    /// eye level, I-410 where it goes round them, and the runways in Italy and Sweden.
    public partial class Life
    {
        IEnumerator RunwayShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "runways-report.txt"), log.ToString()); }
            Hud.CloseModal(); You.ResetAll(); if (InCar) ExitCar(); Hud.Safe.gameObject.SetActive(false);
            SetSpeed(1); Save.wanted = 0; Save.heat = 0; Save.money = Mathf.Max(Save.money, 12000000); Save.day = 23; Save.minute = 14 * 60;
            You.Place(Town.FieldStand, 0); BuyBiz("eastgate"); Hud.CloseModal(); Save.fieldTier = 3; ApplyField(); FieldTick();
            Rig.Bounds = new Rect(-3000, -3000, 6000, 6000); Rig.MaxDistanceOverride = 2600; float far = Rig.Cam.farClipPlane, fog0 = RenderSettings.fogStartDistance, fog1 = RenderSettings.fogEndDistance;
            IEnumerator From(string name, Vector3 eye, Vector3 at, float fov, bool high, bool fly = false)
            {
                // You stand by the camera, so what comes and goes with you is there.
                You.Place(new Vector3(eye.x, 0, eye.z), 0); You.gameObject.SetActive(false); Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null;
                Rig.Cam.farClipPlane = high ? 2700 : Reach.Far; RenderSettings.fogStartDistance = high ? 420 : Reach.FogNear; RenderSettings.fogEndDistance = high ? 2550 : Reach.FogFar;
                Rig.Cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(at - eye)); Rig.Cam.fieldOfView = fov; Rig.Focus = eye; for (int i = 0; i < 12; i++) yield return null;
                Rig.Cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(at - eye)); yield return snap(name, 1.5f); Note($"{name}: camera {Rig.Cam.transform.position}");
            }
            float x = Town.FieldRunX, z = PocketPet.Town.LongZ, w0 = PocketPet.Town.LongW0, w1 = PocketPet.Town.LongW1;
            Note($"Eastgate {RunZ0(3)}..{RunZ1(3)} at x {x}, Maple {w0}..{w1} at z {z}, world {Town.World}");
            Beyond.Prepare(Town); float wait = Time.realtimeSinceStartup; while (!Beyond.Built && Time.realtimeSinceStartup - wait < 240) yield return null; Beyond.Show(Town, true); HideRooms(true);
            yield return From("1400-both-airports", new Vector3(500, 520, 700), new Vector3(800, 0, 1650), 62, true);
            yield return From("1401-eastgate-from-south", new Vector3(x + 6, 90, 420), new Vector3(x, 0, 1400), 56, true);
            yield return From("1402-eastgate-from-north", new Vector3(x - 60, 110, 2460), new Vector3(x, 0, 1500), 60, true);
            yield return From("1403-maple-long-from-west", new Vector3(w0 - 240, 70, z), new Vector3(w0 + 600, 0, z), 56, true);
            yield return From("1404-maple-long-from-east", new Vector3(w1 + 260, 80, z + 20), new Vector3(w1 - 700, 0, z), 56, true);
            yield return From("1405-belt-north", new Vector3(300, 120, 2150), new Vector3(900, 0, 2420), 62, true);
            yield return From("1406-belt-west", new Vector3(-240, 120, 1250), new Vector3(-420, 0, 1800), 62, true);
            yield return From("1407-tunnel-taxiway", new Vector3(-60, 60, 1140), new Vector3(-190, 0, 1330), 62, true);
            yield return From("1408-north-field-road", new Vector3(1250, 90, 1330), new Vector3(1560, 0, 1700), 62, true);
            yield return From("1409-exit-72", new Vector3(960, 90, 2200), new Vector3(1130, 0, 2400), 62, true);
            Beyond.Show(Town, false); HideRooms(false); yield return null;
            yield return From("1410-eastgate-threshold", new Vector3(x - 3, 1.8f, RunZ0(3) - 6), new Vector3(x, 0.6f, RunZ0(3) + 200), 62, false);
            yield return From("1411-eastgate-middle", new Vector3(x - 24, 1.8f, 1500), new Vector3(x + 10, 0.4f, 1640), 66, false);
            yield return From("1412-eastgate-end", new Vector3(x + 2, 1.8f, 2080), new Vector3(x, 0.4f, 2260), 62, false);
            yield return From("1413-maple-threshold", new Vector3(w0 - 8, 1.8f, z - 3), new Vector3(w0 + 200, 0.4f, z), 62, false);
            yield return From("1414-maple-middle", new Vector3(640, 1.8f, z - 30), new Vector3(760, 0.4f, z + 6), 66, false);
            yield return From("1415-maple-taxiway", new Vector3(500, 1.8f, 1478), new Vector3(640, 0.6f, 1486), 66, false);
            yield return From("1416-pastures", new Vector3(300, 1.8f, 1760), new Vector3(420, 4, 1960), 66, false);
            yield return From("1417-north-field-road-eye", new Vector3(1571, 1.8f, 1600), new Vector3(1571, 1.5f, 1760), 66, false);
            yield return From("1418-belt-eye", new Vector3(500, 6, 2372), new Vector3(700, 4, 2410), 66, false);
            yield return From("1419-by-the-fence", new Vector3(1130, 1.8f, 2300), new Vector3(1130, 5, 2400), 66, false);
            Save.minute = 21 * 60 + 30; yield return null;
            yield return From("1420-eastgate-night", new Vector3(x + 4, 40, 520), new Vector3(x, 0, 1100), 56, true); yield return From("1421-maple-night", new Vector3(w0 - 160, 40, z), new Vector3(w0 + 500, 0, z), 56, true); Save.minute = 14 * 60;
            foreach (var id in new[] { "italy", "sweden" })
            {
                var land = Abroad.Lands.Find(l => l.Id == id); if (!land.Built) yield return BuildLand(land, null); Abroad.Here = land; Save.abroad = id; land.Root.gameObject.SetActive(true); Abroad.Sight = 1400;
                string n = id == "italy" ? "142" : "143"; Vector3 mid = (land.RunwayA + land.RunwayB) / 2; Note($"{id}: runway {land.RunwayA}..{land.RunwayB}");
                Abroad.Stream(mid, true); yield return From(n + "2-" + id + "-air", mid + new Vector3(-820, 130, -90), mid + new Vector3(100, 0, 0), 60, true);
                Abroad.Stream(land.RunwayB, true); yield return From(n + "3-" + id + "-east-end", land.RunwayB + new Vector3(240, 60, 150), land.RunwayB + new Vector3(-250, 0, 0), 62, true);
                Abroad.Stream(land.RunwayA, true); yield return From(n + "4-" + id + "-west-end", land.RunwayA + new Vector3(-60, 30, 60), land.RunwayA + new Vector3(300, 0, 0), 62, true); land.Root.gameObject.SetActive(false);
            }
            Abroad.Here = null; Save.abroad = ""; Rig.Cam.farClipPlane = far; RenderSettings.fogStartDistance = fog0; RenderSettings.fogEndDistance = fog1; Hud.Safe.gameObject.SetActive(true); Note("done");
        }
    }
}

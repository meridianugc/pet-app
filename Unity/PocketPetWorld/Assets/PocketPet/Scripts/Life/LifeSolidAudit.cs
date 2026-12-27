using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// After the whole world is built: add the extra gas stations, then clear out the invisible
    /// walls (see TownSolidAudit). The screenshot tour "walls" saves the report, a map of every
    /// solid, a look at the new stations and a drift test log.
    public partial class Life
    {
        string solidsReport = "";
        int gasBuilt;

        void CleanUpWorld()
        {
            float t0 = Time.realtimeSinceStartup;
            Town.IndexFootprints();
            solidsReport = Town.AuditSolids(Car.Solids, out int removed, out int shrunk);
            float t1 = Time.realtimeSinceStartup;
            gasBuilt = Town.AddGasStations(Car.Solids);
            Town.FitSolids(Car.Solids);   // walls that stand further out than what you see, cut to its outline
            Town.FenceLimits();      // whatever edge of the map you can walk up to gets a fence
            float t2 = Time.realtimeSinceStartup;
            solidsReport = "Gas stations added: " + gasBuilt + " (" + ((t2 - t1) * 1000).ToString("0") + " ms), index+audit " + ((t1 - t0) * 1000).ToString("0") + " ms\n" + solidsReport;
            Debug.Log("PocketPet " + solidsReport.Split('\n')[0] + " | " + solidsReport.Split('\n')[1]);
        }

        IEnumerator WallShots(Func<string, float, IEnumerator> snap)
        {
            string folder = Path.Combine(Application.persistentDataPath, "shots");
            var log = new StringBuilder(solidsReport);
            // The whole map, in four slices so each picture stays a sane size.
            int slices = 4; float sw = Town.World.width / slices;
            for (int i = 0; i < slices; i++)
            {
                var area = new Rect(Town.World.xMin + sw * i, Town.World.yMin, sw, Town.World.height);
                var part = Town.SolidsMap(area, Town.AuditGhosts, Town.AuditShrunk, 0.5f);
                File.WriteAllBytes(Path.Combine(folder, "600-solids-map-" + (i + 1) + ".png"), part.EncodeToPNG());
                Destroy(part);
                yield return null;
            }
            log.AppendLine("Map: 0.5 m per pixel, x from " + Town.World.xMin + ", z from " + Town.World.yMin + " (north is up), slice width " + sw + " m");

            // The new gas stations.
            void Cam(Vector3 focus, float yaw, float pitch, float dist) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = focus; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = dist; }
            Hud.CloseModal();
            You.ResetAll();
            if (InCar) ExitCar();
            Save.minute = 15 * 60;
            Rig.Bounds = new Rect(-3000, -2000, 6000, 6000);
            Rig.Cam.farClipPlane = 900; RenderSettings.fogStartDistance = 300; RenderSettings.fogEndDistance = 850;
            for (int i = 0; i < Town.GasStops.Count; i++)
            {
                var z = Town.GasZones[i];
                log.AppendLine("Gas " + i + ": " + z.center + " " + Town.District(new Vector3(z.center.x, 0, z.center.y)));
            }
            for (int i = 1; i < Town.GasStops.Count && i <= 6; i++)
            {
                var c = Town.GasZones[i].center;
                Cam(new Vector3(c.x, 2, c.y), 35 + i * 50, 24, 30);
                yield return snap("60" + (i + 1) + "-gas-" + i, 2.5f);
            }

            // Drift test: hold the drift button with full lock and log the slide.
            if (MyCar != null)
            {
                if (!InCar) EnterCar();
                var at = new Vector3(200, 0, Town.LoopS + 1.9f);
                MyCar.transform.SetPositionAndRotation(at, Quaternion.Euler(0, 90, 0));
                MyCar.Stop();
                MyCar.Launch(24);
                Rig.Snap();
                Dash.ShotGas = 1; Dash.ShotSteer = 0;
                yield return new WaitForSeconds(0.4f);
                Dash.ShotSteer = 1; Dash.ShotDrift = true;
                float maxSlip = 0; bool snapped = false; float lastSlip = 0;
                log.AppendLine("Drift test (t, speed m/s, slip deg, drifting):");
                for (float t = 0; t < 3.2f; t += Time.deltaTime)
                {
                    float sl = Mathf.Abs(MyCar.Slip);
                    if (sl > maxSlip) maxSlip = sl;
                    if (lastSlip > 40 && sl < lastSlip - 25) snapped = true;
                    lastSlip = sl;
                    if (Mathf.Repeat(t, 0.2f) < Time.deltaTime) log.AppendLine("  " + t.ToString("0.0") + "  " + MyCar.Speed.ToString("0.0") + "  " + MyCar.Slip.ToString("0") + "  " + MyCar.Drifting);
                    if (t > 1.4f && t < 1.4f + Time.deltaTime) yield return snap("608-deep-drift", 0f);
                    yield return null;
                }
                Dash.ShotDrift = false; Dash.ShotSteer = 0; Dash.ShotGas = 0;
                log.AppendLine("Max slip " + maxSlip.ToString("0") + ", snapped straight: " + snapped);
                yield return new WaitForSeconds(1.5f);
                MyCar.Stop(); Dash.ShotGas = -1;
                ExitCar();
            }
            File.WriteAllText(Path.Combine(folder, "solids-report.txt"), log.ToString());
        }
    }
}

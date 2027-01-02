using System;
using System.Collections;
using UnityEngine;

namespace PocketPet
{
    /// Every Pump & Go of the West: driven into over the sidewalk, filled up at, walked into with the stick and out again,
    /// by day and at night. OnlyShots "westgas" is the coast with Santa Monica, "westgas2" Los Angeles, "westgas3" the rest.
    /// Part of the West tour (LifeWestShots.cs), so it writes the same report.
    public partial class Life
    {
        IEnumerator WestGasTour(Func<string, float, IEnumerator> snap, Action<string> note)
        {
            var land = Abroad.Coast; westSteps.Clear(); westSteps.Push(BuildWest(land)); while (!westWhole && Advance(westSteps)) { }
            Abroad.Here = land; Save.abroad = "west"; land.Root.gameObject.SetActive(true); You.ResetAll(); You.Grid = null; Rig.Bounds = Town.CamBounds; MyCar.gameObject.SetActive(true);
            foreach (var m in West.GasMissed) note("FAIL  no room for " + m); int part = OnlyShots == "westgas2" ? 1 : OnlyShots == "westgas3" ? 2 : 0, shot = 2400; var cam = Rig.Cam.transform;
            void Check(string what, bool ok) => note((ok ? "PASS  " : "FAIL  ") + what);
            foreach (var site in West.GasSites)
            {
                if (site.Deal != null) continue; shot += 10; bool city = site.In != null && site.Z > 600 && site.Z < 4000 && site.X > -2000, coast = site.In == null || site.Z < 600; if ((coast ? 0 : city ? 1 : 2) != part) continue;
                var home = West.W(site.X, site.Y, site.Z); Abroad.Feet = site.Y; You.Place(Flat(home), 0); WestRush(home, 150); yield return null; int i = Town.GasNamed(site.Name); if (i < 0) { Check(site.Name + " stands there", false); continue; }
                var (g, door, canopy, deep) = Town.GasSpot(i); string n = shot.ToString().Substring(0, 3), name = site.Name.ToLowerInvariant().Replace(' ', '-').Replace(".", ""); float yaw = g.eulerAngles.y;
                void Look(Vector3 from, Vector3 at) { Rig.enabled = false; Rig.Cam.enabled = true; cam.position = g.TransformPoint(from); cam.LookAt(g.TransformPoint(at)); }
                Save.minute = 14 * 60; if (InCar) ExitCar(); Hud.CloseModal();
                Look(canopy + new Vector3(17, 3.4f, -17), canopy + new Vector3(0, 2.4f, 2)); float began = Time.realtimeSinceStartup; while (Town.GasState(i).Contains("parts False") && Time.realtimeSinceStartup - began < 60) yield return null; yield return snap(n + "0-" + name, 2);

                // In from the street, over the sidewalk, to beside the pumps.
                float drive = site.Full ? -8 : -8.4f, edge = -site.Size.y / 2; if (!InCar) EnterCar(); Rig.enabled = true; Rig.Mode = CameraRig.View.Chase; Rig.Walker = MyCar.transform; Dash.ShotSteer = 0;
                MyCar.transform.SetPositionAndRotation(g.TransformPoint(new Vector3(drive, 0.05f, edge - site.Walk - 1.2f)), g.rotation); MyCar.Stop(); reverseGear = false; MyCar.Fuel = 30; Rig.Snap(); yield return null;
                float most = 0; Time.captureDeltaTime = 1 / 20f; Dash.ShotGas = 1; for (float t = 0; t < 9 && most < site.Walk + 7; t += Time.deltaTime) { yield return null; most = Mathf.Max(most, g.InverseTransformPoint(MyCar.transform.position).z - edge + site.Walk + 1.2f); } Dash.ShotGas = -1; for (int q = 0; q < 12; q++) yield return null; Dash.ShotGas = 0; Time.captureDeltaTime = 0;
                Check(site.Name + ": drove in " + most.ToString("0.0") + " m", most >= site.Walk + 7);

                // At the pump, on foot of the first island, the hose in the car.
                MyCar.transform.SetPositionAndRotation(g.TransformPoint(canopy + new Vector3(-1.25f, 0.03f, -0.2f)), g.rotation); MyCar.Stop(); Rig.Snap(); yield return new WaitForSeconds(0.6f);
                int before = Save.money; bool here = Town.PumpBy(MyCar.transform.position, out var pump, out _, out _); Check(site.Name + ": the pumps are here, " + (pump.y - site.Y).ToString("0.00") + " m up", here && Mathf.Abs(pump.y - site.Y - 0.2f) < 0.15f);
                if (here) { var held = Town.FuelHose(pump, g.rotation, MyCar); Look(canopy + new Vector3(-2.3f, 2.1f, -4.3f), canopy + new Vector3(-2.2f, 1.0f, -1.6f)); yield return snap(n + "1-hose", 0.6f); Town.PutBack(held); }
                Rig.enabled = true; FillUp(); for (float t = 0; t < 8 && filling; t += Time.unscaledDeltaTime) yield return null; Check(site.Name + ": tank " + MyCar.Fuel.ToString("0") + ", paid $" + (before - Save.money), MyCar.Fuel > 98 && before > Save.money);
                ExitCar(); yield return null;

                // Through the open door to the shelves, and out again.
                float unit = Hud.Canvas.scaleFactor; var thumb = new Vector2(150 * unit, 150 * unit); CameraRig.ThirdPerson = false;
                IEnumerator Walk(Vector3 from, float turn, float seconds)
                {
                    var p = g.TransformPoint(door + from); Abroad.Feet = site.Y; You.ResetAll(); You.Place(Flat(p), turn); Rig.enabled = true; Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Focus = YouAt; Rig.Yaw = turn; Rig.Snap(); for (int q = 0; q < 6; q++) yield return null; Rig.Yaw = turn;
                    Time.captureDeltaTime = 1 / 15f; Hud.Stick.ShotThumb = thumb; yield return null; Hud.Stick.ShotThumb = thumb + Vector2.up * (85 * unit); for (float t = 0; t < seconds; t += Time.deltaTime) yield return null; Hud.Stick.ShotThumb = null; yield return null; Time.captureDeltaTime = 0;
                }
                Vector3 Got() { var p = g.InverseTransformPoint(You.transform.position) - door; p.y = 0; return p; }
                yield return Walk(new Vector3(0.2f, 0, -3), yaw, 3); var at = Got(); Check(site.Name + ": walked in to " + at.x.ToString("0.0") + "," + at.z.ToString("0.0") + ", in a room " + Town.RoomAt(You.transform.position, out _, out _) + ", feet " + (YouAt.y - site.Y).ToString("0.00"), at.z > 1.5f && at.z < deep && Mathf.Abs(YouAt.y - site.Y) < 0.4f);
                began = Time.realtimeSinceStartup; while (Town.GasState(i).Contains("room False") && Time.realtimeSinceStartup - began < 60) yield return null; yield return snap(n + "2-in-the-shop", 1.5f);
                if (part == 0) { Look(door + new Vector3(0.9f, 1.65f, deep - 2.2f), door + new Vector3(3, 1.2f, 1.6f)); yield return snap(n + "3-counter", 1); }
                yield return Walk(new Vector3(-0.2f, 0, 1.6f), yaw + 180, 2.5f); at = Got(); Check(site.Name + ": walked out to " + at.x.ToString("0.0") + "," + at.z.ToString("0.0"), at.z < -0.8f);
                yield return Walk(new Vector3(3.2f, 0, -1.9f), yaw, 2); at = Got(); Check(site.Name + ": the glass stops you at " + at.z.ToString("0.0"), at.z < 0.2f);
                foreach (var t in FindObjectsOfType<Thing>()) if (t.Id != null && t.Id.StartsWith("gas" + (100 + West.GasSites.IndexOf(site)) + "-")) Check("  " + t.Title + " can be reached", Town.Walkable(t.Stand));
                if (site.In == null || part == 2) { Save.minute = 21 * 60 + 30; Look(canopy + new Vector3(-15, 2.4f, -15), canopy + new Vector3(1, 2.4f, 2)); yield return snap(n + "4-night", 3); }
                Rig.enabled = true;
            }
            Save.minute = 14 * 60; note("done");
        }
    }
}

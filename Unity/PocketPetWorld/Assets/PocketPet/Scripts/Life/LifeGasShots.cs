using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Every gas station from the street, at the pumps and in its shop, by day and at night; then a car is driven
    /// in and filled up, and a pretend thumb walks into each shop, over to the counter and back out.
    /// OnlyShots "gas". Writes gas-report.txt.
    public partial class Life
    {
        IEnumerator GasShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); int bad = 0;
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "gas-report.txt"), log.ToString()); }
            void Check(string what, bool ok) { if (!ok) bad++; Note((ok ? "ok    " : "FAILED ") + what); }
            Hud.CloseModal(); You.ResetAll(); if (InCar) ExitCar();
            SetSpeed(1); Save.money = Mathf.Max(Save.money, 50000); Save.wanted = 0; Save.minute = 14 * 60;
            Rig.Bounds = new Rect(-4000, -6000, 8000, 9000);
            foreach (var s in Town.GasReport) Note(s);
            int count = Town.GasStops.Count; Note(count + " stations");
            var cam = Rig.Cam.transform;
            void Look(Transform g, Vector3 from, Vector3 at) { Rig.enabled = false; Rig.Cam.enabled = true; cam.position = g.TransformPoint(from); cam.LookAt(g.TransformPoint(at)); }

            // Coming up on a few of them the way a car does: no step of putting one up may hold the game.
            foreach (int i in new[] { 0, 1, 3, count - 3, count - 2 })
            {
                var (g, door, _, _) = Town.GasSpot(i); You.Place(Flat(g.TransformPoint(door + new Vector3(0, 0, -6))), g.eulerAngles.y);
                for (float far = 104; far > 30; far -= 2) { Look(g, door + new Vector3(0, 1.7f, -far), door + new Vector3(0, 1.6f, 0)); yield return null; if (far > 103) { yield return null; yield return null; Town.GasLongest(); } }
                float began = Time.realtimeSinceStartup; while (Town.GasState(i).Contains("False") && Time.realtimeSinceStartup - began < 90) yield return null;
                string longest = Town.GasLongest(); Note("coming up on " + Town.GasState(i) + ", longest step " + longest); Check("no step over 20 ms at " + i, float.Parse(longest.Split(' ')[0], System.Globalization.CultureInfo.InvariantCulture) < 20);
            }

            // Pictures of one of each kind (all of them would take most of an hour).
            var kinds = new List<int> { 0 }; for (int i = Mathf.Max(4, count - 3); i < count; i++) kinds.Add(i);
            foreach (int i in kinds)
            {
                var (g, door, canopy, deep) = Town.GasSpot(i); string n = (1000 + i * 10).ToString(); bool truck = deep > 9;
                You.Place(Flat(g.TransformPoint(door + new Vector3(0, 0, -6))), g.eulerAngles.y);
                float far = truck ? 1.7f : 1;
                Look(g, canopy + new Vector3(15, 3.4f, -14) * far, canopy + new Vector3(0, 2.6f, 2)); float began = Time.realtimeSinceStartup;
                yield return snap(n + "-street", 4f);
                Look(g, canopy + new Vector3(-1.0f, 1.75f, truck ? -7 : -4.6f), canopy + new Vector3(truck ? -4.2f : -3.2f, 1.2f, -0.2f)); yield return snap(n + 1 + "-pumps", 1f);
                Look(g, door + new Vector3(-2.2f, 1.7f, -4.2f), door + new Vector3(0.3f, 1.6f, 2)); yield return snap(n + 2 + "-front", 1.5f);
                You.Place(Flat(g.TransformPoint(door + new Vector3(0, 0, 1.2f))), g.eulerAngles.y); You.gameObject.SetActive(true);
                Look(g, door + new Vector3(-0.3f, 1.7f, 0.5f), door + new Vector3(0.6f, 1.25f, 7)); yield return snap(n + 3 + "-inside", 2f);
                if (i < 2 || truck) { Look(g, door + new Vector3(0.9f, 1.65f, deep - 2.2f), door + new Vector3(-5, 1.2f, 1.6f)); yield return snap(n + 4 + "-coffee", 1f); Look(g, door + new Vector3(0.4f, 1.65f, 1.0f), door + new Vector3(deep / 2 + 0.6f, 1.1f, 3)); yield return snap(n + 5 + "-counter", 1f); }
                Note(Town.GasState(i));
            }

            // At night.
            Save.minute = 22 * 60;
            foreach (int i in kinds)
            {
                var (g, door, canopy, deep) = Town.GasSpot(i); float far = deep > 9 ? 1.7f : 1;
                You.Place(Flat(g.TransformPoint(door + new Vector3(0, 0, -6))), g.eulerAngles.y);
                Look(g, canopy + new Vector3(-13, 2.6f, -13) * far, canopy + new Vector3(1, 2.4f, 2)); yield return snap(1000 + i * 10 + 6 + "-night", 3.5f);
            }
            Save.minute = 14 * 60;

            // Fill up at the first one, the pump running.
            Rig.enabled = true;
            if (!Save.carClaimed) { ClaimCar(); Hud.CloseModal(); }
            {
                var (g, door, canopy, _) = Town.GasSpot(0);
                You.Place(MyCar.DriverDoor, 0); yield return null; EnterCar(); Dash.ShotGas = 0; Dash.ShotSteer = 0;
                MyCar.transform.SetPositionAndRotation(g.TransformPoint(canopy + new Vector3(-1.25f, 0, -0.2f)), g.rotation); MyCar.Stop(); MyCar.Fuel = 30; Rig.Mode = CameraRig.View.Chase; Rig.Walker = MyCar.transform; Rig.Snap();
                yield return new WaitForSeconds(1.5f);
                int before = Save.money; Check("the pumps are here", Town.PumpBy(MyCar.transform.position, out var pump, out _, out _)); Note("pump " + pump);
                yield return snap("1200-ready", 0.5f);
                var held = Town.FuelHose(pump, g.rotation, MyCar);     // held still for the picture: filling up is over before this machine draws it
                Look(g, canopy + new Vector3(-2.3f, 2.1f, -4.3f), canopy + new Vector3(-2.2f, 1.0f, -1.6f)); yield return snap("1201-hose", 0.6f); Look(g, canopy + new Vector3(-2.0f, 2.3f, 2.6f), canopy + new Vector3(-2.4f, 0.9f, -1.6f)); yield return snap("1201b-hose", 0.6f); Town.PutBack(held); yield return null;
                FillUp();
                Rig.enabled = true; yield return new WaitForSeconds(3.5f);
                Check("tank full (" + MyCar.Fuel.ToString("0") + "), paid $" + (before - Save.money), MyCar.Fuel > 98 && before > Save.money); Check("the hose was put away", GameObject.Find("Fuel hose") == null);
                yield return snap("1202-filled", 0.5f); Dash.ShotGas = -1; ExitCar(); yield return new WaitForSeconds(0.5f);
            }

            // Walk into every shop with the stick, no taps: from the walk to the shelves, then out again.
            Time.captureDeltaTime = 1 / 15f; float unit = Hud.Canvas.scaleFactor; var thumb = new Vector2(150 * unit, 150 * unit);
            for (int i = 0; i < count; i++)
            {
                var (g, door, _, deep) = Town.GasSpot(i); Hud.CloseModal(); Hud.CloseMenu(); You.ResetAll();
                IEnumerator Walk(Vector3 from, float yaw, float seconds)
                {
                    You.Place(Flat(g.TransformPoint(door + from)), yaw); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Focus = You.transform.position; Rig.Yaw = yaw; Rig.Snap();
                    for (int q = 0; q < 6; q++) yield return null; Rig.Yaw = yaw;
                    Hud.Stick.ShotThumb = thumb; yield return null; Hud.Stick.ShotThumb = thumb + Vector2.up * (85 * unit);
                    for (float t = 0; t < seconds; t += Time.deltaTime) yield return null; Hud.Stick.ShotThumb = null; yield return null;
                }
                yield return Walk(new Vector3(0.2f, 0, -3), g.eulerAngles.y, 3);
                var at = g.InverseTransformPoint(You.transform.position) - door; Check("walked into " + i + ", got to " + at.ToString("0.0") + ", in a room " + Town.RoomAt(You.transform.position, out _, out _), at.z > 1.5f && at.z < deep);
                yield return Walk(new Vector3(-0.2f, 0, 1.6f), g.eulerAngles.y + 180, 2.5f);
                at = g.InverseTransformPoint(You.transform.position) - door; Check("walked out of " + i + ", got to " + at.ToString("0.0"), at.z < -0.8f);
                yield return Walk(new Vector3(3.2f, 0, -1.2f), g.eulerAngles.y, 2); at = g.InverseTransformPoint(You.transform.position) - door; Check("the glass stops you at " + i + " (" + at.z.ToString("0.0") + ")", at.z < 0.1f);
                foreach (var t in FindObjectsOfType<Thing>()) if (t.Id != null && t.Id.StartsWith("gas" + i + "-")) Check("  " + t.Title + " can be reached", Town.Walkable(t.Stand));
            }
            Time.captureDeltaTime = 0; Note(bad + " failed"); Note("done");
        }
    }
}

using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Screenshot tour "autorow": the Row Motors lot, then each of its cars up close, stock and with shop parts on.
    public partial class Life
    {
        IEnumerator AutoRowShots(Func<string, float, IEnumerator> snap, string folder)
        {
            void Cam(Vector3 focus, float yaw, float pitch, float dist) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = focus; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = dist; Rig.Snap(); }
            void Hold(Vector3 eye, Vector3 target, float fov) { Rig.Mode = CameraRig.View.Scope; Rig.Cam.fieldOfView = fov; Rig.Cam.nearClipPlane = 0.05f; Rig.Cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(target - eye)); }
            var report = new StringBuilder();
            Hud.CloseModal();
            You.ResetAll();
            if (InCar) ExitCar();
            Save.minute = 13 * 60; Save.money = 500000;
            You.transform.position = BayAt + new Vector3(-30, 0, 12);

            // The lot from the street, standing height, then from above.
            Hold(new Vector3(112f, 1.9f, -58f), new Vector3(124f, 0.8f, -46f), 50);
            yield return snap("940-lot-street", 2.5f);
            Hold(new Vector3(112f, 1.9f, -36f), new Vector3(124f, 0.8f, -45f), 50);
            yield return snap("941-lot-street-north", 1.5f);
            Hold(new Vector3(125.2f, 1.7f, -60f), new Vector3(129.5f, 0.7f, -44f), 55);
            yield return snap("942-lot-aisle", 1.5f);
            Cam(new Vector3(127, 0, -44), 110, 40, 20f);
            yield return snap("943-lot-above", 1.5f);

            Hold(new Vector3(134f, 1.8f, -63.5f), new Vector3(142f, 0.9f, -55.5f), 55);
            yield return snap("944-fixer-uppers", 1.5f);

            HideBayWalls(true);
            EnsurePerf();
            int n = 0;
            for (int idx = 0; idx <= 16; idx++)
            {
                var spec = Car.Lineup[idx];
                if (!BlenderCar.Is(spec.Kit)) continue;
                string name = spec.Kit.Substring(3), num = "95" + (char)('a' + n++);
                Save.car = idx; Save.carClaimed = true; Save.carPaint = ""; Save.carGlow = ""; Save.kitFinish = 0; Save.nitrous = 0; Save.carLook = new CarLook();
                Save.kit = new int[KitParts.Length]; Save.carParts = new int[PerfParts.Length];
                RebuildCar();
                if (MyCar == null) { report.AppendLine(name + ": NOT BUILT"); continue; }
                var t = MyCar.transform;
                t.SetPositionAndRotation(new Vector3(BayAt.x, 0, BayAt.z), Quaternion.Euler(0, 90, 0));
                MyCar.Stop();
                MyCar.Spec = MySpec(); ApplyMods(MyCar);
                int tris = 0; float low = 99;
                foreach (var f in MyCar.Body.GetComponentsInChildren<MeshFilter>()) if (f.sharedMesh != null) for (int s = 0; s < f.sharedMesh.subMeshCount; s++) tris += (int)f.sharedMesh.GetIndexCount(s) / 3;
                foreach (var w in MyCar.Wheels) if (w != null) low = Mathf.Min(low, w.GetComponent<Renderer>().bounds.min.y);
                report.AppendLine(name + ": length " + MyCar.Length.ToString("0.00") + ", width " + MyCar.Width.ToString("0.00") + ", wheels " + MyCar.Wheels.Count + ", wheel bottom " + low.ToString("0.000") + ", triangles " + tris + ", mid-engine " + MidEngine(MyCar));
                Vector3 At(float x, float y, float z) => t.position + t.right * x + Vector3.up * y + t.forward * z;
                float L = MyCar.Length;
                Hold(At(2.9f, 1.35f, L * 0.5f + 2.6f), At(0, 0.55f, 0.1f), 42);
                yield return snap(num + "1-" + name + "-front", 1.2f);
                Hold(At(-2.9f, 1.45f, -L * 0.5f - 2.6f), At(0, 0.6f, -0.1f), 42);
                yield return snap(num + "2-" + name + "-rear", 0.6f);

                // Shop parts: a full kit, turbo, big brakes, exhaust, glow.
                for (int c = 0; c < KitParts.Length; c++) Save.kit[c] = (n % 2 == 0 || KitParts[c].styles.Length < 3) ? KitParts[c].styles.Length - 1 : KitParts[c].styles.Length / 2;
                Save.carParts[0] = 2; Save.carParts[3] = 1; Save.carParts[4] = 3; Save.carParts[10] = 2;
                MyCar.Spec = MySpec(); ApplyMods(MyCar);
                Hold(At(2.9f, 1.35f, L * 0.5f + 2.6f), At(0, 0.55f, 0.1f), 42);
                yield return snap(num + "3-" + name + "-kit-front", 1f);
                Hold(At(-2.9f, 1.45f, -L * 0.5f - 2.6f), At(0, 0.6f, -0.1f), 42);
                yield return snap(num + "4-" + name + "-kit-rear", 0.6f);
            }
            File.WriteAllText(Path.Combine(folder, "autorow-report.txt"), report.ToString());

            // Lamps on at night.
            Save.minute = 22 * 60;
            MyCar.SetLights(true);
            Hold(MyCar.transform.position + new Vector3(6, 1.3f, 3.2f), MyCar.transform.position + Vector3.up * 0.5f, 42);
            yield return snap("980-night", 2f);
            Save.minute = 13 * 60;
            HideBayWalls(false);

            // The lighter copies that traffic drives, side by side.
            var row = new GameObject("Traffic copies");
            var kits = new[] { "bl-wagon", "bl-hatch", "bl-suv", "bl-luxe", "bl-hauler", "bl-trail", "bl-comet", "bl-sprint", "bl-v8" };
            var paints = new[] { "#D9443A", "#F2F2F2", "#2F4F6F", "#1E1E24", "#9AA0A8" };
            var at = new Vector3(112.5f, 0, -62f);
            for (int i = 0; i < kits.Length; i++)
                Car.Spawn(row.transform, new Car.Model { Brand = "", Name = kits[i], Kit = kits[i], Paint = paints[i % paints.Length] }, at + new Vector3((i % 2) * 3.4f, 0, (i / 2) * 6.6f), 180, kits[i], 2f);
            Hold(at + new Vector3(-4.5f, 2.6f, -8f), at + new Vector3(1.5f, 0.6f, 5f), 50);
            yield return snap("981-traffic-copies", 1.5f);
            Hold(at + new Vector3(8f, 2.6f, 32f), at + new Vector3(1.5f, 0.6f, 20f), 50);
            yield return snap("982-traffic-copies-rear", 1f);
            Destroy(row);
            Rig.Mode = CameraRig.View.Overview;
        }

        /// Screenshot tour "legendkit": every Legends car from behind as delivered, then with a new spoiler and a body kit on.
        IEnumerator LegendKitShots(Func<string, float, IEnumerator> snap)
        {
            void Hold(Vector3 eye, Vector3 target, float fov) { Rig.Mode = CameraRig.View.Scope; Rig.Cam.fieldOfView = fov; Rig.Cam.nearClipPlane = 0.05f; Rig.Cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(target - eye)); }
            Hud.CloseModal();
            You.ResetAll();
            if (InCar) ExitCar();
            Save.minute = 13 * 60; Save.money = 500000;
            You.transform.position = BayAt + new Vector3(-30, 0, 12);
            HideBayWalls(true);
            EnsurePerf();
            for (int idx = 17; idx <= 40 && idx < Car.Lineup.Length; idx++)
            {
                var spec = Car.Lineup[idx];
                string name = spec.Kit.Substring(3), num = "99" + (char)('a' + idx - 17);
                Save.car = idx; Save.carClaimed = true; Save.carPaint = ""; Save.carGlow = ""; Save.kitFinish = 0; Save.nitrous = 0; Save.carLook = new CarLook();
                Save.kit = new int[KitParts.Length]; Save.carParts = new int[PerfParts.Length];
                RebuildCar();
                if (MyCar == null) continue;
                var t = MyCar.transform;
                t.SetPositionAndRotation(new Vector3(BayAt.x, 0, BayAt.z), Quaternion.Euler(0, 90, 0));
                MyCar.Stop();
                float L = MyCar.Length;
                Vector3 At(float x, float y, float z) => t.position + t.right * x + Vector3.up * y + t.forward * z;
                bool wing = BlenderCar.Part(MyCar.Body, "StockWing") != null;
                // Every third winged car wears color-shift paint, which has to run on across the wing.
                Save.carLook.finish = wing && idx % 3 == 0 ? 9 : 0;
                MyCar.Spec = MySpec(); ApplyMods(MyCar);
                Hold(At(-2.9f, 1.45f, -L * 0.5f - 2.6f), At(0, 0.6f, -0.1f), 42);
                if (wing) yield return snap(num + "1-" + name + "-factory-wing", 1f);
                Save.kit[0] = 1 + idx % 2; Save.kit[4] = 1 + idx % 4; Save.kit[6] = 1 + idx % 2; Save.carParts[0] = 2;
                MyCar.Spec = MySpec(); ApplyMods(MyCar);
                yield return snap(num + "2-" + name + "-new-spoiler", 1f);
                Hold(At(2.9f, 1.35f, L * 0.5f + 2.6f), At(0, 0.55f, 0.1f), 42);
                yield return snap(num + "3-" + name + "-kit-front", 0.6f);
                // Back to stock: the factory wing has to come back.
                if (wing && idx % 5 == 0)
                {
                    Save.kit = new int[KitParts.Length]; MyCar.Spec = MySpec(); ApplyMods(MyCar);
                    Hold(At(-2.9f, 1.45f, -L * 0.5f - 2.6f), At(0, 0.6f, -0.1f), 42);
                    yield return snap(num + "4-" + name + "-back-to-stock", 1f);
                }
            }
            HideBayWalls(false);
            Rig.Mode = CameraRig.View.Overview;
        }
    }
}

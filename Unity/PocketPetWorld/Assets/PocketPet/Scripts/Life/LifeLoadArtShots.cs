using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// The pictures for the loading screen (OnlyShots "loadart"): the game's own places, at the phone's own size,
    /// with no buttons, a few people about and good cars parked where they look best. Pick the best ones,
    /// save them as .jpg in Assets/StreamingAssets/Loading and name them in loading.json there.
    public partial class Life
    {
        IEnumerator LoadArtShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder();
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "loadart-report.txt"), log.ToString()); }
            Hud.CloseModal(); You.ResetAll(); if (InCar) ExitCar();
            SetSpeed(1); Save.day = 10; Save.wanted = 0; Weather.Force = 0;
            CameraRig.ThirdPerson = true;
            Hud.Safe.gameObject.SetActive(false);
            Rig.Bounds = new Rect(-3000, -2000, 6000, 6000);

            var props = new List<GameObject>();
            // A car from the showrooms, standing on the ground there. n: its number in Car.Lineup.
            void Show(int n, float x, float z, float yaw)
            {
                var c = Car.Spawn(transform, Car.Lineup[n], new Vector3(x, Town.GroundY(x, z, 2), z), yaw);
                c.Ai = true; c.SetLights(true); props.Add(c.gameObject);
            }
            void Clear() { foreach (var g in props) if (g != null) Destroy(g); props.Clear(); }
            IEnumerator Look(string name, float hour, Vector3 eye, Vector3 to, float fov, Vector3? me = null, float yaw = 0)
            {
                eye.y += Town.GroundY(eye.x, eye.z, 99);
                Save.minute = hour * 60;
                You.ResetAll(); You.Place(me ?? new Vector3(eye.x, 0, eye.z) - (to - eye).normalized * 4, yaw);
                Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null; Rig.Focus = eye;
                Rig.Cam.fieldOfView = fov; Rig.Cam.nearClipPlane = 0.2f;
                Rig.Cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(to - eye));
                yield return snap(name, 5f);
                Note($"{name}: eye {eye:0.0}, you {You.transform.position:0.0}");
            }

            Show(18, 36, -62.4f, 118); Show(13, 24, -59, 90);
            yield return Look("2000-main-street", 18.3f, V3(42, 0.9f, -65.2f), V3(-10, 5.5f, -57), 52);
            yield return Look("2001-main-street-night", 21.3f, V3(42, 0.9f, -65.2f), V3(-10, 5.5f, -57), 52);
            Clear();
            yield return Look("2002-main-street-you", 17.8f, V3(-14, 1.5f, -58.6f), V3(-32, 2.6f, -58.4f), 50, V3(-19, 0, -57.4f), 250);
            Show(17, 448, -541.6f, 70); Show(27, 462, -538, 90);
            yield return Look("2003-strip", 18.4f, V3(441, 0.9f, -543.6f), V3(490, 8, -537), 54);
            yield return Look("2004-strip-night", 21.3f, V3(441, 0.9f, -543.6f), V3(490, 8, -537), 54);
            Clear();
            yield return Look("2005-manor", 18.2f, V3(-90, 26, -800), V3(-150, 14, -716), 50);
            yield return Look("2006-manor-day", 14f, V3(-90, 26, -800), V3(-150, 14, -716), 50);
            Show(16, 170, -109, 20); Show(35, 174, -114, 200);
            yield return Look("2007-downtown", 18.4f, V3(164, 1.0f, -116), V3(300, 34, -84), 56);
            yield return Look("2008-downtown-night", 21.3f, V3(164, 1.0f, -116), V3(300, 34, -84), 56);
            Clear();
            yield return Look("2009-skyline", 18.4f, V3(300, 60, 60), V3(500, 30, -160), 55);
            yield return Look("2010-skyline-night", 21.3f, V3(300, 60, 60), V3(500, 30, -160), 55);
            Show(14, -1200, 297.4f, 285);
            yield return Look("2011-pinecrest", 18.2f, V3(-1191, 1.0f, 294.6f), V3(-1290, 16, 303), 54);
            yield return Look("2012-pinecrest-night", 20.6f, V3(-1191, 1.0f, 294.6f), V3(-1290, 16, 303), 54);
            Clear();
            yield return Look("2013-pier-beach", 18.4f, V3(Town.PierX - 70, 2.2f, -690), V3(Town.PierX + 10, 12, -800), 58);

            // Santa Monica, on its own piece of the map.
            var land = Abroad.Coast;
            westSteps.Clear(); westSteps.Push(BuildWest(land)); while (!westWhole && Advance(westSteps)) { }
            Abroad.Here = land; Save.abroad = "west"; land.Root.gameObject.SetActive(true); You.ResetAll(); You.Grid = null;
            foreach (var (name, hour, up, from, to, fov) in new[]
            {
                ("2020-pier-arch", 18.6f, false, V3(6, 1.6f, 82), V3(0, 7, 40), 58f),
                ("2021-pier-wheel", 18.8f, false, V3(-150, 1.7f, -60), V3(0, 14, -210), 56f),
                ("2022-pier-wheel-night", 21.2f, false, V3(-150, 1.7f, -60), V3(0, 14, -210), 56f),
                ("2023-coast-road", 18.6f, false, V3(-1080, 1.7f, West.C(-1080) - 5), V3(-1240, 14, West.C(-1240)), 58f),
            })
            {
                Vector3 S(Vector3 p) => West.W(p.x, (up ? 0 : West.Ground(p.x, p.z)) + p.y, p.z);
                Vector3 eye = S(from), target = S(to); Save.minute = hour * 60;
                var back = eye - (target - eye).normalized * 3; back.y = Abroad.Level(back.x, back.z, eye.y); Abroad.Feet = back.y; You.Place(back, 0);
                Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null; Rig.Focus = target; Rig.Cam.fieldOfView = fov; Rig.Cam.nearClipPlane = 0.5f;
                Rig.Cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(target - eye));
                yield return null; WestRush(eye);
                for (int i = 0; i < 40; i++) yield return null;
                yield return snap(name, 3f);
                Note(name);
            }
            Rig.Mode = CameraRig.View.Overview;
        }
    }
}

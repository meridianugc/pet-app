using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace PocketPet
{
    /// Cloud screenshots for the light, surfaces and Main Street (OnlyShots "detail").
    public partial class Life
    {
        /// Can you walk straight from a to b? Where it stops if not.
        string WalkProbe(Vector3 a, Vector3 b)
        {
            for (int i = 0; i <= 60; i++) { var p = Vector3.Lerp(a, b, i / 60f); if (!Town.Walkable(p)) return "blocked at " + p.ToString("0.0"); }
            return "clear";
        }

        IEnumerator DetailShots(Func<string, float, IEnumerator> snap, string folder, bool everywhere)
        {
            var log = new System.Text.StringBuilder();
            void Hold(Vector3 eye, Vector3 target, float fov = 55)
            {
                Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null; Rig.Focus = target; Rig.Cam.fieldOfView = fov; Rig.Cam.nearClipPlane = 0.08f;
                Rig.Cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(target - eye));
            }
            void At(float hour) { Save.minute = hour * 60; }
            IEnumerator Shot(string name, float wait = 2f)
            {
                yield return snap(name, wait);
                log.AppendLine($"{name}: {(Perf != null ? Perf.Fps : 0):0} fps, {PerfLog.UsedGb:0.00} GB");
            }
            Hud.CloseModal();
            You.ResetAll();
            if (InCar) ExitCar();
            SetSpeed(1);
            Save.day = 10; At(13); Save.money = 20000;
            Rig.Bounds = Town.CamBounds;
            CameraRig.ThirdPerson = true;
            if (OnlyShots == "city" || OnlyShots == "hoods" || OnlyShots.StartsWith("baycity") || OnlyShots == "nature" || PalmTour)
            {
                yield return CityShots(Shot, Hold, At, log);
                Rig.Mode = CameraRig.View.Overview;
                File.WriteAllText(Path.Combine(folder, OnlyShots + "-report.txt"), log.ToString());
                yield break;
            }
            if (everywhere)
            {
                // Main Street at eye level through the day.
                You.Place(new Vector3(-30, 0, -56.7f), 90);
                Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Yaw = 90; Rig.Snap();
                yield return Shot("900-main-noon", 5f);
                Hold(new Vector3(-40, 1.65f, -56.6f), new Vector3(10, 2.6f, -60));
                yield return Shot("901-main-eye");
                At(18.6f);
                yield return Shot("902-main-golden", 7f);
                Hold(new Vector3(24, 1.65f, -56.6f), new Vector3(-30, 3f, -62));
                yield return Shot("903-main-into-sun");
                At(22);
                yield return Shot("904-main-night", 7f);
                Hold(new Vector3(-45, 1.6f, -62), new Vector3(30, 26, -62), 70);
                yield return Shot("905-night-sky");
                At(11);
                // Up close: road, curb, sidewalk, wall.
                Hold(new Vector3(-8, 1.1f, -58.6f), new Vector3(-6.2f, 0, -57.2f));
                yield return Shot("906-curb-close", 7f);
                Hold(new Vector3(-8, 1.6f, -57.4f), new Vector3(-6, 1.6f, -53));
                yield return Shot("907-wall-close");
                // Home, inside and out.
                Hold(new Vector3(-3, 2.2f, -12), new Vector3(6, 1.2f, 0));
                yield return Shot("908-home-front");
                You.Place(new Vector3(4.5f, 0, 1.8f), 180);
                Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Bounds = new Rect(-10, -20, 46, 38); Rig.Focus = Home.Center; Rig.Yaw = 28; Rig.Pitch = 50; Rig.Distance = 16; Rig.Snap();
                yield return Shot("909-home-inside", 3f);
                Hold(new Vector3(1.2f, 1.55f, 0.8f), new Vector3(6, 0.9f, 4));
                yield return Shot("910-living-eye");
                Rig.Bounds = Town.CamBounds;
                // Paint, glass and chrome.
                Hold(new Vector3(117.5f, 1.5f, -47), new Vector3(125, 0.7f, -41));
                yield return Shot("911-car-lot");
                // Water.
                Hold(new Vector3(PocketPet.Town.PierX - 34, 2f, -716), new Vector3(PocketPet.Town.PierX, 1, -800));
                yield return Shot("912-beach", 5f);
                Hold(new Vector3(-80, 1.8f, -47), new Vector3(-80, 0, -66));
                yield return Shot("913-pond");
                At(18.4f);
                Hold(new Vector3(PocketPet.Town.PierX - 60, 14f, -690), new Vector3(PocketPet.Town.PierX + 40, 0, -830));
                yield return Shot("914-sea-golden", 7f);
                // The whole town, to see how far the view carries.
                At(15);
                Hold(new Vector3(-20, 46, -170), new Vector3(60, 0, -20));
                yield return Shot("915-town-high", 7f);
                // The highway from a car's height.
                Hold(new Vector3(200, 2.2f, -60), new Vector3(200, 3, 60));
                yield return Shot("916-highway");
                PocketPet.Surf.Wet = 1;
                Hold(new Vector3(-40, 1.65f, -60.6f), new Vector3(10, 2.2f, -62));
                yield return Shot("917-wet-road");
                PocketPet.Surf.Wet = 0;
                File.WriteAllText(Path.Combine(folder, "detail-report.txt"), log.ToString());
                yield break;
            }
            // Main Street up close: storefronts, both open shops, the alley and the night.
            At(14);
            Hold(new Vector3(-33.5f, 1.6f, -61.5f), new Vector3(-35, 2.2f, -55.5f), 62);
            yield return Shot("920-cafe-front", 8f);
            Hold(new Vector3(-24, 1.7f, -63.5f), new Vector3(-24, 2.4f, -55.5f), 62);
            yield return Shot("921-grocery-front");
            Hold(new Vector3(-13, 1.7f, -57), new Vector3(-8, 2.8f, -68.5f), 62);
            yield return Shot("922-south-side", 3f);
            Hold(new Vector3(-35.6f, 1.65f, -54.9f), new Vector3(-33, 1.2f, -47.5f), 66);
            yield return Shot("923-cafe-inside");
            Hold(new Vector3(-31, 1.7f, -49.6f), new Vector3(-38, 1.1f, -55), 66);
            yield return Shot("924-cafe-tables");
            Hold(new Vector3(-24.2f, 1.65f, -55), new Vector3(-24.6f, 1.3f, -46), 66);
            yield return Shot("925-grocery-inside");
            Hold(new Vector3(14.4f, 1.65f, -66.5f), new Vector3(14.2f, 1.6f, -76), 62);
            yield return Shot("926-alley", 3f);
            // The way you'd really see it: walking in off the sidewalk.
            Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Cam.fieldOfView = 55;
            You.Place(new Vector3(-37.5f, 0, -56.6f), 90); Rig.Snap();
            yield return Shot("927-walk-up", 3f);
            You.Place(new Vector3(-35, 0, -53.2f), 0); Rig.Snap();
            yield return Shot("928-walk-in-cafe", 3f);
            You.Place(new Vector3(-24.4f, 0, -52.2f), 0); Rig.Snap();
            yield return Shot("929-walk-in-grocery", 3f);
            log.AppendLine("Walk test, sidewalk to cafe counter: " + WalkProbe(new Vector3(-35, 0, -57), new Vector3(-35, 0, -51)) + ", to grocery fridges: " + WalkProbe(new Vector3(-24, 0, -57), new Vector3(-24.6f, 0, -47.2f)));
            At(21.5f);
            Hold(new Vector3(-40, 1.65f, -59), new Vector3(-14, 3f, -60));
            yield return Shot("930-main-lights", 8f);
            Hold(new Vector3(-33.5f, 1.6f, -61.5f), new Vector3(-35, 2.2f, -55.5f), 62);
            yield return Shot("931-cafe-night");
            Rig.Mode = CameraRig.View.Overview;
            File.WriteAllText(Path.Combine(folder, "detail-report.txt"), log.ToString());
        }
    
        IEnumerator CityShots(Func<string, float, IEnumerator> shot, Action<Vector3, Vector3, float> hold, Action<float> at, System.Text.StringBuilder log)
        {
            using var draws = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Draw Calls Count");
            using var tris = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Triangles Count");
            var views = PalmTour ? PalmViews(OnlyShots) : new (string name, float hour, Vector3 eye, Vector3 target, float fov, float wait)[]
            {
                ("940-first-street", 13, V3(438, 1.7f, -56), V3(520, 7, -61), 62, 14),
                ("941-corner", 13, V3(462, 1.7f, -52), V3(480, 9, -74), 66, 4),
                ("939-main-street", 13, V3(-40, 1.7f, -60.6f), V3(10, 4, -61), 62, 10),
                ("943-lobby", 13, V3(430, 1.65f, -60), V3(434, 2.8f, -68), 66, 4),
                ("945-avenue", 13, V3(471, 1.7f, -20), V3(469, 12, -130), 62, 5),
                ("946-row", 13, V3(590, 1.7f, -205), V3(560, 5, -214), 66, 10),
                ("949-skyline-day", 13, V3(300, 60, 60), V3(500, 20, -160), 55, 8),
                ("952-golden-far", 18.4f, V3(290, 40, -170), V3(480, 25, -170), 55, 5),
                ("953-night-street", 21.5f, V3(438, 1.7f, -56), V3(520, 7, -61), 62, 12),
                ("954-night-corner", 21.5f, V3(462, 1.7f, -52), V3(480, 9, -74), 66, 4),
                ("958-city-hall", 13, V3(557, 1.8f, -148), V3(561, 9, -118), 66, 8),
                ("960-skyline-tower", 13, V3(530, 1.8f, 285), V3(500, 48, 325), 78, 10),
                ("965-halden", 13, V3(470, 1.8f, 289), V3(440, 20, 325), 74, 8),
                ("966-vantage", 17.5f, V3(590, 1.8f, 289), V3(560, 20, 325), 74, 8),
                ("967-skyline-air", 16, V3(300, 95, 130), V3(520, 30, 320), 60, 10),
                ("968-plaza", 13, V3(548, 1.8f, -150), V3(560, 2, -138), 62, 8),
                ("961-club", 21.5f, V3(492, 1.8f, -158), V3(502, 5, -172), 66, 8),
                ("962-service-row", 13, V3(362, 1.8f, 288), V3(388, 5, 303), 66, 8),
                ("963-car-wash", 13, V3(372, 1.8f, 362), V3(366, 2.5f, 340), 66, 8),
                ("964-arena", 13, V3(646, 2.2f, 204), V3(618, 6, 245), 74, 10),
                ("969-arena-night", 20.5f, V3(588, 3, 214), V3(618, 7, 245), 74, 10),
            };
            if (OnlyShots.StartsWith("baycity")) views = BayViews(OnlyShots == "baycity2", log);
            if (OnlyShots == "nature") { views = NatureViews(); log.AppendLine("Groves: " + Town.WildCount); }
            if (OnlyShots == "hoods") { views = HoodViews; HoodWalks(log); }
            foreach (var v in views)
            {
                at(v.hour); hold(v.eye, v.target, v.fov);
                You.Place(new Vector3(v.eye.x, 0, v.eye.z - 3), 0);
                Rig.Mode = CameraRig.View.Scope;
                yield return shot(v.name, v.wait);
                log.AppendLine($"    draws {draws.LastValue}, triangles {tris.LastValue}, blocks hidden {Town.Sightline.Hidden} of {Town.Sightline.Count}");
                // Who is asking for the drawing: visible pieces x materials, by what they belong to.
                var owners = new Dictionary<string, (int n, int shade)>(); int all = 0;
                foreach (var r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                {
                    if (!r.isVisible || r.forceRenderingOff) continue;
                    var t = r.transform; string path = t.name; while (t.parent != null && t.parent.parent != null && t.parent.name != "Town") { t = t.parent; path = t.name; }
                    path = System.Text.RegularExpressions.Regex.Replace(path, "[0-9(),. -]+", " ").Trim();
                    owners.TryGetValue(path, out var o); int m = r.sharedMaterials.Length; all += m; owners[path] = (o.n + m, o.shade + (r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off ? m : 0));
                }
                var top = new List<KeyValuePair<string, (int n, int shade)>>(owners); top.Sort((a, b) => b.Value.n - a.Value.n);
                log.Append($"    {all} pieces:"); for (int i = 0; i < Mathf.Min(16, top.Count); i++) log.Append($" {top[i].Key} {top[i].Value.n}/{top[i].Value.shade},"); log.AppendLine();
            }
        }

        static (string, float, Vector3, Vector3, float, float)[] NatureViews() => new (string, float, Vector3, Vector3, float, float)[]
        {
            ("970-park", 13, V3(-70, 1.7f, -98), V3(-90, 2.2f, -80), 62, 12),
            ("971-pond", 10, V3(-62, 1.7f, -56), V3(-84, 0.6f, -66), 62, 5),
            ("972-pond-edge", 10, V3(-66, 1.2f, -55), V3(-72, 0, -60), 60, 4),
            ("973-grass-close", 13, V3(-90, 0.7f, -90), V3(-94, 0.1f, -88), 60, 4),
            ("974-tree-close", 15, V3(-104, 1.7f, -30), V3(-98, 4, -40), 70, 4),
            ("975-park-golden", 18.4f, V3(-70, 1.7f, -98), V3(-90, 3, -80), 62, 6),
            ("976-home-yard", 13, V3(-6, 1.7f, 22), V3(6, 1, 12), 62, 8),
            ("977-open-land", 13, V3(-190, 1.7f, 40), V3(-250, 2, 10), 62, 10),
            ("978-open-land-air", 13, V3(-160, 40, 60), V3(-300, 0, 220), 60, 5),
            ("979-meadow", 9, V3(-220, 1.5f, 300), V3(-260, 0.5f, 320), 62, 8),
            ("980-far-edge", 13, V3(-250, 4, 420), V3(-260, 12, 560), 62, 8),
            ("981-highway-side", 13, V3(330, 1.7f, -380), V3(360, 3, -340), 62, 8),
            ("982-willow", 13, V3(72, 1.7f, -186), V3(80, 2, -170), 66, 8),
            ("983-city-tree", 13, V3(462, 1.7f, -52), V3(480, 5, -58), 62, 10),
            ("984-pinecrest", 13, V3(-1180, 1.7f, 300), V3(-1260, 6, 302), 62, 12),
            ("985-ski-woods", 13, V3(-1100, 14, 180), V3(-1240, 30, 40), 62, 6),
            ("986-lake", 10, V3(-1200, 2.5f, 140), V3(-1220, 0, 60), 62, 6),
            ("987-beach", 13, V3(200, 1.7f, -668), V3(230, 0, -700), 62, 10),
            ("988-cliffs", 17, V3(-140, 12, -690), V3(-280, 8, -660), 62, 8),
            ("989-park-night", 22, V3(-70, 1.7f, -98), V3(-90, 2.2f, -80), 62, 6),
        };

        static Vector3 V3(float x, float y, float z) => new Vector3(x, y, z);
    }
}

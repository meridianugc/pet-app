using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace PocketPet
{
    /// The long views, always from the same spots, so two builds can be laid side by side: the
    /// mountains and the other cities have to look the same after a change as before it.
    /// OnlyShots "viewsday", "viewssunset", "viewsnight" and "viewsrain" (shots 1500-1530),
    /// and "viewsolder": the day views the way an older iPhone draws them (PerfLog.OlderPhone).
    /// "viewsall" (and "viewsallnight") takes every view twice at the same moment: with the shapes ShapeShelf holds there, and with all of
    /// them (same name plus "-all"). The two have to be the same picture.
    /// "viewsshade" takes every view with today's shading and with 380's (name plus "-was").
    /// Cars, people and the buttons are left out, because they're never in the same place twice.
    public partial class Life
    {
        /// How far the game lets you see there: on foot (it decides by itself), from a tower,
        /// through a rifle scope, from the airport's tower and from a plane.
        enum Sight { Foot, Tower, Scope, Cab, Plane }

        /// Eye heights are above whatever you'd be standing on there, bridges included. With `air`, above sea level.
        struct FarView { public string Name; public Vector3 Eye, To; public float Fov; public Sight Sight; public bool Air; }

        static List<FarView> FarViews()
        {
            var l = new List<FarView>();
            void Add(string name, Vector3 eye, Vector3 to, float fov = 58, Sight sight = Sight.Foot, bool air = false) =>
                l.Add(new FarView { Name = name, Eye = eye, To = to, Fov = fov, Sight = sight, Air = air });
            void Facing(string name, Vector3 eye, float yaw) => Add(name, eye, eye + Quaternion.Euler(0, yaw, 0) * Vector3.forward * 400, 58, Sight.Foot, true);

            Add("home-street-west", V3(-4, 1.7f, -16.6f), V3(-600, 60, 10));
            Add("main-street-west", V3(30, 1.7f, -60.6f), V3(-600, 45, -61));
            Add("main-street-east", V3(-40, 1.7f, -60.6f), V3(520, 30, -62));
            Add("park-to-mountains", V3(-104, 1.7f, -30), V3(-700, 90, 60));
            Add("willow-heights", V3(20, 1.7f, -160), V3(-600, 70, -60));
            Facing("stack-i10-i410-west", V3(1784, 22.5f, -139), 260);
            Facing("stack-i25-i410-southwest", V3(1784, 22.5f, 381), 235);
            Facing("beltway-northwest", V3(-400, 13.5f, 1300), 160);
            Add("midtown-stack-east", V3(170, 1.6f, -112), V3(560, 40, -60));
            Add("midtown-stack-west", V3(170, 1.6f, -112), V3(-600, 80, 0));
            Add("silver-bay-west", V3(438, 1.7f, -56), V3(-600, 60, -40));
            Add("silver-bay-skyline", V3(300, 60, 60), V3(500, 20, -160), 55, Sight.Foot, true);
            Add("tower-window-west", V3(430, 84, 270), V3(-600, 40, 0), 62, Sight.Tower, true);
            Add("tower-window-south", V3(430, 84, 270), V3(330, 0, -700), 62, Sight.Tower, true);
            Add("scope-to-silver-bay", V3(240, 60, 60), V3(500, 34, -160), 9, Sight.Scope, true);
            Add("scope-to-mountains", V3(20, 14, -50), V3(-620, 90, 60), 9, Sight.Scope, true);
            Add("pier-to-shore", V3(Town.PierX, 3.2f, -850), V3(120, 30, 0));
            Add("palm-shores-cliffs", V3(-140, 12, -690), V3(-600, 60, -560), 58, Sight.Foot, true);
            Add("coast-to-mountains", V3(150, 1.7f, -668), V3(-700, 70, -300));
            Add("pinecrest-main-street", V3(-1190, 1.7f, 299), V3(-1700, 110, 306));
            Add("pinecrest-lookout", Town.LookoutTop + Vector3.up * 1.7f, V3(-1100, 10, 200), 62, Sight.Foot, true);
            Add("ski-summit-east", V3(-1695, 1.8f, 306), V3(-1100, 20, 260), 62);
            Add("pass-summit-to-city", V3(-615, 1.8f, 210), V3(200, 10, 100), 62);
            Add("pass-over-pinecrest", V3(-940, 1.8f, 357), V3(-1300, 0, 280), 62);
            Add("airport-tower-city", V3(560, Workplace.CabY + 1.7f, 1160), V3(300, 0, 0), 62, Sight.Cab, true);
            Add("airport-tower-mountains", V3(560, Workplace.CabY + 1.7f, 1160), V3(-900, 60, 500), 62, Sight.Cab, true);
            Add("airport-road-south", V3(300, 1.7f, 480), V3(300, 20, 0));
            Add("eastgate-to-silver-bay", V3(1600, 1.7f, 640), V3(600, 40, 0));
            Add("plane-over-airport", V3(700, 240, 1500), V3(-500, 40, 200), 62, Sight.Plane, true);
            Add("plane-over-coast", V3(700, 200, -1100), V3(100, 20, 0), 62, Sight.Plane, true);
            Add("plane-over-mountains", V3(-500, 260, 900), V3(-1300, 30, 200), 62, Sight.Plane, true);
            return l;
        }

        IEnumerator ViewShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new System.Text.StringBuilder();
            string look = OnlyShots.Substring("views".Length);
            Hud.CloseModal(); You.ResetAll();
            if (InCar) ExitCar();
            SetSpeed(1);
            Save.day = 10;
            Weather.Force = look == "rain" ? 0.7f : 0;
            float hour = look == "sunset" ? 18.4f : look.EndsWith("night") ? 22 : look == "rain" ? 15 : 13;
            Hud.Safe.gameObject.SetActive(false);
            if (Traffic != null) Traffic.gameObject.SetActive(false);
            MochiAway = true;
            Rig.Bounds = new Rect(-3000, -2000, 6000, 6000);
            Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null;
            float far = Rig.Cam.farClipPlane, fog0 = RenderSettings.fogStartDistance, fog1 = RenderSettings.fogEndDistance;
            using var draws = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Draw Calls Count");
            using var tris = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Triangles Count");
            int shot = 1500;
            foreach (var v in FarViews())
            {
                var eye = v.Eye;
                if (!v.Air) eye.y += Town.GroundY(eye.x, eye.z, 99);
                Save.minute = hour * 60;
                You.Place(new Vector3(eye.x, 0, eye.z), 0);
                Rig.Focus = eye;
                Rig.Cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(v.To - eye));
                Rig.Cam.fieldOfView = v.Fov; Rig.Cam.nearClipPlane = 0.2f;
                pineViewLock = v.Sight != Sight.Foot;
                var (reach, clear, thick) = v.Sight == Sight.Tower ? (1000f, 170f, 760f) : v.Sight == Sight.Scope ? (900f, 180f, 820f) : v.Sight == Sight.Cab ? (1300f, 500f, 1300f)
                    : v.Sight == Sight.Plane ? (2600f, 400f, 2400f) : (far, fog0, fog1);
                Rig.Cam.farClipPlane = reach; RenderSettings.fogStartDistance = clear; RenderSettings.fogEndDistance = thick;
                yield return new WaitForSecondsRealtime(2.5f);
                foreach (var r in FindObjectsByType<SkinnedMeshRenderer>(FindObjectsSortMode.None)) r.forceRenderingOff = true;
                string name = shot++ + "-" + v.Name + "-" + look;
                if (look.StartsWith("all"))
                {
                    // Let it put away all it wants to from here. Nothing gets drawn meanwhile, which is quicker.
                    int mask = Rig.Cam.cullingMask; Rig.Cam.cullingMask = 0;
                    for (int i = 0; i < 90; i++) yield return null;
                    Rig.Cam.cullingMask = mask; Time.timeScale = 0;
                    string held = ShapeShelf.Word;
                    yield return snap(name, 1.5f);
                    ShapeShelf.Everything = Reach.FineAlways = true; Reach.Apply(Rig.Cam, 0); Rig.Cam.cullingMask = 0;
                    for (int i = 0; i < 600 && ShapeShelf.Held < ShapeShelf.Total; i++) yield return null;
                    Rig.Cam.cullingMask = mask;
                    log.Append(held.TrimStart(',', ' ')).Append(" there, ").Append(ShapeShelf.Held >> 20).Append(" for the second.  ");
                    yield return snap(name + "-all", 1.5f);
                    ShapeShelf.Everything = Reach.FineAlways = false; Reach.Apply(Rig.Cam, 0); Time.timeScale = 1;
                }
                else if (look == "shade")
                {
                    // The same moment with the corner shading and shadow edges as they were in 380.
                    Time.timeScale = 0; yield return snap(name, 1.5f);
                    Lighting.FastShade(false); yield return snap(name + "-was", 1.5f);
                    Lighting.FastShade(true); Time.timeScale = 1;
                }
                else yield return snap(name, 1.5f);
                log.AppendLine($"{name}: eye {eye:0.0}, view {Rig.Cam.farClipPlane:0} m, draws {draws.LastValue}, triangles {tris.LastValue / 1000}k, {UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / 1048576} MB");
                File.WriteAllText(Path.Combine(folder, "views-report.txt"), log.ToString());
            }
        }
    }
}

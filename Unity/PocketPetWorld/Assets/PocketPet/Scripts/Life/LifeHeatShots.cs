using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace PocketPet
{
    public partial class Life
    {
        /// Test tour "heat" (pictures 1860-1869), at the phone's own size. heat-report.txt says which words, bars and
        /// pictures on the screen get drawn anew while you just stand there (each one makes the phone lay the whole
        /// screen out again), and the pictures show the lighter ways of drawing beside today's, with the edges smoothed
        /// four times as on the phone.
        IEnumerator HeatShots(Func<string, float, IEnumerator> snap, string folder)
        {
            Hud.CloseModal(); You.ResetAll(); if (InCar) ExitCar();
            Save.day = 10; Save.minute = 14 * 60; Weather.Force = 0;
            string report = "";
            const BindingFlags Any = BindingFlags.Instance | BindingFlags.NonPublic;
            var layouts = typeof(CanvasUpdateRegistry).GetField("m_LayoutRebuildQueue", Any); var graphics = typeof(CanvasUpdateRegistry).GetField("m_GraphicRebuildQueue", Any);
            var seen = new Dictionary<string, int>(); bool counting = false;
            string Path(Component c) { if (c == null) return "gone"; var t = c.transform; string s = t.name; for (int i = 0; i < 4 && t.parent != null; i++) { t = t.parent; s = t.name + "/" + s; } return s; }
            void Count(string what) { seen.TryGetValue(what, out int n); seen[what] = n + 1; }
            void Before()
            {
                if (!counting) return;
                foreach (var (f, kind) in new[] { (layouts, "laid out "), (graphics, "redrawn ") })
                {
                    if (!(f?.GetValue(CanvasUpdateRegistry.instance) is IList<ICanvasElement> list)) continue;
                    for (int i = 0; i < list.Count; i++) if (list[i] != null) Count(kind + Path(list[i].transform));
                }
            }
            Canvas.preWillRenderCanvases += Before;
            IEnumerator Watch(string where)
            {
                yield return new WaitForSecondsRealtime(4);
                var rects = FindObjectsByType<RectTransform>(FindObjectsSortMode.None).Where(r => { var c = r.GetComponentInParent<Canvas>(); return c != null && c.rootCanvas.renderMode != RenderMode.WorldSpace; }).ToArray();
                foreach (var r in rects) r.hasChanged = false;
                seen.Clear(); counting = true; int frames = 0;
                for (float until = Time.realtimeSinceStartup + 4; Time.realtimeSinceStartup < until; frames++)
                {
                    yield return null;
                    foreach (var r in rects) if (r != null && r.hasChanged) { r.hasChanged = false; if (r.parent == null || !r.parent.hasChanged) Count("moved " + Path(r)); }
                }
                counting = false;
                report += $"\n{where}: {frames} frames, {rects.Length} things on the screen's sheets\n" + string.Join("\n", seen.OrderByDescending(p => p.Value).Take(25).Select(p => $"  {p.Value * 100 / Mathf.Max(1, frames)}% of frames: {p.Key}")) + "\n";
            }
            yield return Watch("standing at home");
            ShopIn = SecretRoom; You.ResetAll(); You.Grid = SecretRoom.Grid; You.Place(SecretRoom.Entry, SecretRoom.EntryYaw); Rig.Bounds = SecretRoom.Bounds; Rig.EnterRoom(SecretRoom.EntryYaw);
            yield return Watch("standing in the gun room"); yield return snap("1860-gun-room", 0.5f);

            // The lighter ways, on frozen moments.
            var asset = (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline; var data = Rig.Cam.GetUniversalAdditionalCameraData();
            var edges = data.antialiasing; asset.msaaSampleCount = 4;
            IEnumerator Ways(string name)
            {
                Time.timeScale = 0;
                foreach (var (scale, tidy) in new[] { (1f, true), (0.9f, true), (0.9f, false), (0.75f, true), (0.75f, false), (0.7f, false) })
                {
                    sharpPin = scale; Lighting.DrawAt(scale); data.antialiasing = tidy ? edges : AntialiasingMode.None;
                    yield return snap($"{name}-{Mathf.RoundToInt(scale * 100)}{(tidy ? "" : "-no-edge-pass")}", 0.6f);
                }
                data.antialiasing = edges; Time.timeScale = 1;
            }
            yield return Ways("1861-gun-room");
            foreach (int map in new[] { 4096, 2048 }) { asset.mainLightShadowmapResolution = map; Time.timeScale = 0; sharpPin = 1; Lighting.DrawAt(1); yield return snap("1862-gun-room-shadows-" + map, 0.6f); Time.timeScale = 1; }
            asset.mainLightShadowmapResolution = 4096;
            ShopIn = null; You.Grid = null; MochiAway = true;
            Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null; Rig.Cam.fieldOfView = 60; Rig.Cam.nearClipPlane = 0.08f;
            foreach (var (name, eye, look) in new[]
            {
                ("1863-street", new Vector3(14, 1.7f, -62.5f), new Vector3(60, 3, -58)), ("1864-mountains", new Vector3(-60, 9, -62), new Vector3(-400, 30, 20)), ("1865-face", new Vector3(21.5f, 1.6f, -61.5f), new Vector3(20, 1.45f, -62)),
            })
            {
                You.Place(new Vector3(20, 0, -62), 90); Rig.Focus = new Vector3(20, 0, -62); Rig.Cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(look - eye));
                yield return new WaitForSecondsRealtime(6); yield return Ways(name);
            }
            asset.msaaSampleCount = 1; sharpPin = 0; Canvas.preWillRenderCanvases -= Before;
            Debug.Log("[PocketPet] HEAT\n" + report); File.WriteAllText(System.IO.Path.Combine(folder, "heat-report.txt"), report);
        }
    }
}

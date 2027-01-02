using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tour "outofsight": what OutOfSight.cs leaves out must never have been in the picture. Standing still, driving
    /// and turning, the same picture is drawn with and without the hidden things. Report: outofsight-report.txt.
    public partial class Life
    {
        IEnumerator OutOfSightShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "outofsight-report.txt"), log.ToString()); }
            const int W = 960, H = 540; int bad = 0, checks = 0, shown = 0; RenderTexture rt = new RenderTexture(W, H, 24); var read = new Texture2D(W, H, TextureFormat.RGBA32, false);
            Color32[] Shot()
            {
                var was = Rig.Cam.targetTexture; Rig.Cam.targetTexture = rt; Rig.Cam.Render(); Rig.Cam.targetTexture = was;
                var on = RenderTexture.active; RenderTexture.active = rt; read.ReadPixels(new Rect(0, 0, W, H), 0, 0); RenderTexture.active = on; return read.GetPixels32();
            }
            int Apart(Color32 p, Color32 q) => Mathf.Abs(p.r - q.r) + Mathf.Abs(p.g - q.g) + Mathf.Abs(p.b - q.b);
            // Whole, hidden, hidden, whole (some effects take every other picture, so each kind gets one of both): a dot counts when both whole ones agree, both hidden ones agree, and the two kinds don't.
            (int off, int patch, int px, int py) Odd(Color32[] b, Color32[] a, Color32[] d, Color32[] c)
            {
                var odd = new bool[a.Length]; int off = 0; for (int i = 0; i < a.Length; i++) if (Apart(b[i], c[i]) < 12 && Apart(a[i], d[i]) < 12 && Apart(a[i], b[i]) > 30) { off++; odd[i] = true; }
                int patch = 0, px = 0, py = 0; var heap = new Stack<int>();
                for (int i = 0; i < odd.Length; i++)
                {
                    if (!odd[i]) continue; int n = 0; odd[i] = false; heap.Push(i);
                    while (heap.Count > 0) { int j = heap.Pop(); n++; for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) { int u = j % W + dx, v = j / W + dy; if (u < 0 || v < 0 || u >= W || v >= H) continue; int q = v * W + u; if (odd[q]) { odd[q] = false; heap.Push(q); } } }
                    if (n > patch) { patch = n; px = i % W; py = i / W; }
                }
                return (off, patch, px, py);
            }
            void Same(string what)
            {
                int hid = OutOfSight.Hidden; OutOfSight.Hold = true; Lighting.FarInTurn = false;
                OutOfSight.ShowAll(); Shot(); var b = Shot(); OutOfSight.HideAgain(); var a = Shot(); var d = Shot(); OutOfSight.ShowAll(); var c = Shot(); var e = Shot(); var f = Shot(); var g = Shot(); OutOfSight.HideAgain();
                Lighting.FarInTurn = true; OutOfSight.Hold = false; checks++;
                var (off, patch, px, py) = Odd(b, a, d, c); var noise = Odd(c, e, f, g);
                bool fine = patch < 7 || hid == 0 || patch <= noise.patch + 6; if (!fine) bad++;
                Note($"  {(fine ? "PASS" : "FAIL")}  {what}: {hid} left out, {off} dots differ, the largest patch {patch} at {px * 100 / W}% across, {py * 100 / H}% up (with nothing changed {noise.off}, {noise.patch})");
                if (fine || shown++ > 7) return;
                void Keep(Color32[] of, string name) { var t = new Texture2D(W, H, TextureFormat.RGBA32, false); t.SetPixels32(of); File.WriteAllBytes(Path.Combine(folder, $"198-{checks}-{name}.png"), t.EncodeToPNG()); Destroy(t); }
                Keep(b, "whole"); Keep(a, "hidden");
            }
            Hud.CloseModal(); You.ResetAll(); if (InCar) ExitCar(); SetSpeed(1); Weather.Force = 0; Save.minute = 14 * 60;
            using var tris = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Triangles Count"); using var draws = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Draw Calls Count");
            for (int i = 0; i < 60; i++) yield return null;
            OutOfSight.On = true; Time.captureDeltaTime = 1 / 30f;
            var places = new[] { ("Lane east", new Vector3(123, 0, -12), 270f), ("Street north", new Vector3(99, 0, 152), 180f), ("Street north up", new Vector3(99, 0, 152), 0f), ("Main Street", new Vector3(-22, 0, -57), 90f), ("Showroom street", new Vector3(-190, 0, 375), 0f), ("North west", new Vector3(-149, 0, 254), 180f), ("Pinecrest street", new Vector3(-1096, 0, 158), 90f) };
            int n = 0;
            foreach (var (name, at, yaw) in places)
            {
                You.ResetAll(); You.Place(at, yaw); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.ShoulderFrom(yaw); Rig.Snap();
                for (int i = 0; i < 70; i++) yield return null;
                long less = tris.LastValue, fewer = draws.LastValue; Note($"=== {name}{OutOfSight.Word}"); Note("     " + OutOfSight.Why()); if (n < 4) Note(OutOfSight.Map()); Same("standing still"); yield return snap($"197{n++}-{name.ToLowerInvariant().Replace(' ', '-')}", 0.3f);
                OutOfSight.On = false; for (int i = 0; i < 5; i++) yield return null; long all = tris.LastValue, whole = draws.LastValue; OutOfSight.On = true; for (int i = 0; i < 20; i++) yield return null;
                Note($"     {all / 1000}k triangles in {whole} draws, with it {less / 1000}k in {fewer}");
                // 15 meters a second straight on, then sideways (what's behind a house's edge comes out fastest), then turning.
                var ahead = Quaternion.Euler(0, yaw, 0) * Vector3.forward; var side = Quaternion.Euler(0, yaw, 0) * Vector3.right;
                foreach (var (way, step, turn) in new[] { ("driving", ahead * 0.5f, 0f), ("sliding sideways", side * 0.25f, 0f), ("turning", Vector3.zero, 3f) })
                {
                    var p = at; float y = yaw; You.Place(p, y); Rig.ShoulderFrom(y); Rig.Snap(); for (int i = 0; i < 15; i++) yield return null;
                    for (int i = 1; i <= 40; i++) { p += step; y += turn; You.Place(p, y); Rig.ShoulderFrom(y); Rig.Snap(); yield return null; if (i == 20 || i == 40) Same(way + " " + i); } Note("     " + OutOfSight.Why());
                }
            }
            Time.captureDeltaTime = 0; Destroy(rt); Destroy(read); Note(bad == 0 ? $"ALL PASS ({checks} pictures)" : $"{bad} of {checks} FAILED"); Note("DONE");
        }
    }
}

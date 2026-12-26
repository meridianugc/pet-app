using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Profiling;

namespace PocketPet
{
    /// Test tours "memwhat", "memsmall" and "memtiny": at home, right after launch, take one kind of thing after another out of
    /// the game and note how much memory each gave back. That says what's worth putting away. The last two run the game with
    /// smaller blocks of engine memory (tours.yml), to see how much less stays set aside for nothing. The game is a wreck afterwards.
    public partial class Life
    {
        IEnumerator MemWhatShots(Func<string, float, IEnumerator> snap, string folder)
        {
            static long MB(long b) => b / 1048576;
            var log = new StringBuilder(); long wasGame = 0, wasAll = 0, wasScripts = 0;
            IEnumerator Note(string what, int n)
            {
                for (int k = 0; k < 2; k++) { var op = Resources.UnloadUnusedAssets(); while (!op.isDone) yield return null; GC.Collect(); GC.WaitForPendingFinalizers(); yield return null; }
                yield return new WaitForSecondsRealtime(1);
                long game = Profiler.GetTotalAllocatedMemoryLong(), all = HeldMB(), scripts = GC.GetTotalMemory(true);
                log.AppendLine($"{what} ({n}): ALL {all} MB ({all - wasAll:+0;-0;0}), engine {MB(game)} ({(game - wasGame) / 1048576f:+0.0;-0.0;0}) of {MB(Profiler.GetTotalReservedMemoryLong())} set aside, scripts {MB(scripts)} ({(scripts - wasScripts) / 1048576f:+0.0;-0.0;0}) of {MB(Profiler.GetMonoHeapSizeLong())}");
                wasGame = game; wasAll = all; wasScripts = scripts; File.WriteAllText(Path.Combine(folder, "memwhat-report.txt"), log.ToString());
            }
            Hud.CloseModal(); yield return new WaitForSecondsRealtime(15);
            yield return snap("1770-home", 1);
            yield return Note("as it is", 0);
            log.AppendLine(Inventory.Take());
            try { log.AppendLine(ScriptsHeld.Take()); } catch (Exception e) { log.AppendLine("SCRIPTS HOLD: " + e); }
            enabled = false; var me = You.transform.position;
            foreach (var b in FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (b != this && b != null) b.enabled = false;
            yield return Note("scripts stopped", 0);

            // The biggest families of things standing far away.
            var far = new List<GameObject>(); int farThings = 0;
            foreach (var r in FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if ((r.transform.position - me).magnitude > 500 && r.transform.position.z < 2400) far.Add(r.gameObject);
            int renderers = 0; foreach (var g in far) if (g != null && g.TryGetComponent<MeshRenderer>(out var r)) { DestroyImmediate(r); renderers++; }
            yield return Note("renderers farther than 500 m", renderers);
            int filters = 0; foreach (var g in far) if (g != null && g.TryGetComponent<MeshFilter>(out var f)) { DestroyImmediate(f); filters++; }
            yield return Note("their mesh holders, and shapes nobody else uses", filters);
            foreach (var g in far) if (g != null && g.transform.childCount == 0) { DestroyImmediate(g); farThings++; }
            yield return Note("the empty things themselves", farThings);
            int n = 0;
            foreach (var t in Resources.FindObjectsOfTypeAll<Texture2D>()) if (t.isReadable && t.width * t.height > 16) try { t.Apply(false, true); n++; } catch (Exception) { }
            yield return Note("second copies of pictures", n); n = 0;
            foreach (var m in Resources.FindObjectsOfTypeAll<Mesh>()) if (m.isReadable && m.vertexCount > 0) { m.UploadMeshData(true); n++; }
            yield return Note("second copies of shapes", n); n = 0;
            foreach (var a in FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None)) { DestroyImmediate(a); n++; }
            foreach (var a in Resources.FindObjectsOfTypeAll<AudioClip>()) if (!a.UnloadAudioData()) n++;
            yield return Note("sounds", n); n = 0;
            foreach (var a in FindObjectsByType<Animator>(FindObjectsInactive.Include, FindObjectsSortMode.None)) { DestroyImmediate(a); n++; }
            yield return Note("people's moves", n); n = 0;
            foreach (var a in FindObjectsByType<SkinnedMeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) { DestroyImmediate(a.gameObject); n++; }
            yield return Note("people", n); n = 0;
            foreach (var a in FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (a != null && a.renderMode == RenderMode.WorldSpace) { DestroyImmediate(a.gameObject); n++; }
            yield return Note("signs out in the world", n); n = 0;
            foreach (var a in FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (a != null) { DestroyImmediate(a.gameObject); n++; }
            yield return Note("screens", n); n = 0;
            foreach (var r in FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (r != null) { DestroyImmediate(r); n++; }
            foreach (var f in FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None)) DestroyImmediate(f);
            yield return Note("everything else drawn", n); n = 0;
            foreach (var t in FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (t != null && t.root != transform.root && t.parent == null && t.GetComponentInChildren<Camera>(true) == null) { DestroyImmediate(t.gameObject); n++; }
            yield return Note("every other thing", n);
            File.WriteAllText(Path.Combine(folder, "done.txt"), "ok");
            yield return new WaitForSecondsRealtime(1); Application.Quit();
        }
    }
}

using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Profiling;

namespace PocketPet
{
    /// Test tour "gunmem" (pictures 980-989): memory with a save like Trenton's (every gun, a vest,
    /// a full stash), through the moves that crashed the app: running out of the house into town,
    /// the gun shop's pages, and the secret room and gun wall again and again. Each step logs the
    /// memory Unity holds, the objects alive and the textures loaded. Report: gunmem-report.txt.
    public partial class Life
    {
        /// Where the memory goes: meshes by the place that holds them, the biggest textures, and
        /// meshes no renderer uses at all (left behind).
        static void Breakdown(StringBuilder log)
        {
            long MBf(long b) => b / (1024 * 1024);
            var seen = new HashSet<Mesh>();
            var byPlace = new Dictionary<string, long>();
            var byPlaceOff = new Dictionary<string, long>();
            foreach (var f in Resources.FindObjectsOfTypeAll<MeshFilter>())
            {
                var m = f.sharedMesh;
                if (m == null || !f.gameObject.scene.IsValid() || !seen.Add(m)) continue;
                long size = Profiler.GetRuntimeMemorySizeLong(m);
                var t = f.transform; var path = new List<string>();
                while (t != null) { path.Insert(0, t.name); t = t.parent; }
                string place = string.Join("/", path.GetRange(0, Mathf.Min(3, path.Count - 1)));
                var dict = f.gameObject.activeInHierarchy ? byPlace : byPlaceOff;
                dict.TryGetValue(place, out long had); dict[place] = had + size;
            }
            long all = 0, orphans = 0, readable = 0, built = 0; int orphanCount = 0, readCount = 0;
            foreach (var m in Resources.FindObjectsOfTypeAll<Mesh>())
            {
                long size = Profiler.GetRuntimeMemorySizeLong(m); all += size;
                if (!seen.Contains(m)) { orphans += size; orphanCount++; }
                if (m.isReadable) { readable += size; readCount++; if (m.GetInstanceID() < 0) built += size; }
            }
            log.AppendLine("READABLE " + MBf(readable) + " MB in " + readCount + " meshes still keep a spare copy (" + MBf(built) + " MB of them built in code)");
            log.AppendLine("MESHES " + MBf(all) + " MB in all; " + MBf(orphans) + " MB in " + orphanCount + " meshes no renderer in the scene uses");
            void Top(string title, Dictionary<string, long> d)
            {
                var list = new List<KeyValuePair<string, long>>(d); list.Sort((x, y) => y.Value.CompareTo(x.Value));
                long sum = 0; foreach (var kv in list) sum += kv.Value;
                log.AppendLine(title + " (" + MBf(sum) + " MB)");
                for (int i = 0; i < Mathf.Min(45, list.Count); i++) log.AppendLine("   " + MBf(list[i].Value).ToString().PadLeft(5) + " MB  " + list[i].Key);
            }
            Top("Meshes shown, by place", byPlace);
            Top("Meshes hidden (inactive), by place", byPlaceOff);
            var tex = new List<(long, string)>();
            long texAll = 0;
            foreach (var t in Resources.FindObjectsOfTypeAll<Texture>()) { long s = Profiler.GetRuntimeMemorySizeLong(t); texAll += s; tex.Add((s, t.name + " " + t.width + "x" + t.height)); }
            tex.Sort((x, y) => y.Item1.CompareTo(x.Item1));
            log.AppendLine("TEXTURES " + MBf(texAll) + " MB in " + tex.Count);
            for (int i = 0; i < Mathf.Min(25, tex.Count); i++) log.AppendLine("   " + MBf(tex[i].Item1).ToString().PadLeft(5) + " MB  " + tex[i].Item2);
            long audio = 0; foreach (var a in Resources.FindObjectsOfTypeAll<AudioClip>()) audio += Profiler.GetRuntimeMemorySizeLong(a);
            log.AppendLine("AUDIO " + MBf(audio) + " MB");
        }

        IEnumerator GunMemShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder();
            int bad = 0;
            void Write() => File.WriteAllText(Path.Combine(folder, "gunmem-report.txt"), log.ToString());
            void Check(string what, bool ok, string more) { if (!ok) bad++; log.AppendLine((ok ? "PASS  " : "FAIL  ") + what + "  (" + more + ")"); Write(); }
            IEnumerator Play(float seconds) { float end = Time.time + seconds; while (Time.time < end) yield return null; }
            long MB(long b) => b / (1024 * 1024);
            long used = 0;
            IEnumerator Mem(string step, bool clean = false)
            {
                if (clean) { var op = Resources.UnloadUnusedAssets(); while (!op.isDone) yield return null; GC.Collect(); yield return null; }
                used = Profiler.GetTotalAllocatedMemoryLong();
                log.AppendLine("MEM   " + step.PadRight(34) + "  unity " + MB(used) + " MB, reserved " + MB(Profiler.GetTotalReservedMemoryLong())
                    + " MB, scripts " + MB(GC.GetTotalMemory(false)) + " MB, textures " + MB((long)Texture.currentTextureMemory)
                    + " MB | meshes " + Resources.FindObjectsOfTypeAll<Mesh>().Length + ", materials " + Resources.FindObjectsOfTypeAll<Material>().Length
                    + ", textures " + Resources.FindObjectsOfTypeAll<Texture2D>().Length + ", objects " + Resources.FindObjectsOfTypeAll<GameObject>().Length);
                Write();
            }

            Hud.CloseModal(); Hud.CloseMenu();
            if (InCar) ExitCar();
            You.ResetAll();
            SetSpeed(1);
            Save.day = 29; Save.minute = 5 * 60 + 12;
            Save.dealOn = true; Save.gunRoom = true; Save.permit = true;
            Save.guns = new List<int>();
            for (int g = 0; g < Arms.Guns.Length; g++) Save.guns.Add(g);
            Save.gun = 0; Save.ammo = new[] { 400, 400, 120, 400 };
            Save.armorKind = 2; Save.armor = Arms.Armor[2].max; Save.hp = 100;
            Save.money = 90000; Save.dirty = 4329; Save.dealStock[Crystal] = 1419;
            ApplyGunRoom();
            var home = Home.FrontDoor + new Vector3(0, 0, 2.6f);
            You.Place(home, 0); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Snap();
            yield return Play(3f);
            yield return Mem("at home", true);
            long start = used;
            Breakdown(log); Write();

            // Run out of the house and down the street.
            You.Run = true;
            var path = new[] { Home.FrontDoor + new Vector3(0, 0, -4), new Vector3(-4, 0, -16.6f), new Vector3(-40, 0, -16.6f), new Vector3(-40, 0, -62), new Vector3(20, 0, -62) };
            foreach (var p in path) { You.Place(p, 270); Rig.Snap(); yield return Play(2.5f); }
            yield return snap("980-out-in-town", 0.5f);
            yield return Mem("out in town");
            You.Run = false;

            // The gun shop and every page.
            EnterShop(); yield return Play(2f);
            yield return Mem("in the gun shop");
            for (int t = 0; t < Arms.Types.Length; t++) { OpenGunRack(t); yield return null; yield return null; }
            for (int g = 0; g < Arms.Guns.Length; g++) { OpenGunPage(g, false); yield return null; }
            yield return snap("981-gun-page", 0.5f);
            Hud.CloseModal(); gunPage = -1;
            yield return Mem("after every gun page");
            for (int k = 0; k < 5; k++) { OpenVicArms(); yield return null; yield return null; Hud.CloseModal(); yield return null; }
            yield return Mem("Vic's back room five times");
            LeaveShop(); yield return Play(2f);
            yield return Mem("left the gun shop", true);

            // Home, the secret room and the gun wall, five times.
            long firstRoom = 0;
            for (int k = 0; k < 5; k++)
            {
                You.ResetAll(); You.Grid = null; You.Place(home, 0); Rig.FollowTarget = You.transform; Rig.Snap();
                yield return Play(1f);
                yield return EnterSecretRoom();
                yield return Play(1f);
                OpenGunWall(); yield return null; yield return null;
                if (k == 0) yield return snap("982-gun-wall", 0.5f);
                Hud.CloseModal();
                CarryGun(Save.guns[k * 7 % Save.guns.Count]);
                RefreshGunWall(); yield return null;
                yield return LeaveSecretRoom();
                yield return Play(1f);
                yield return Mem("gun room visit " + (k + 1), true);
                if (k == 0) firstRoom = used;
            }
            Check("gun room visits don't keep adding memory", used - firstRoom < 60L * 1024 * 1024, MB(used - firstRoom) + " MB more after 4 more visits");
            Check("whole tour stays under 1.4 GB in Unity", used < 1400L * 1024 * 1024, MB(used) + " MB");
            log.AppendLine("Growth from home to the end: " + MB(used - start) + " MB");
            log.AppendLine(bad == 0 ? "ALL PASSED" : bad + " FAILED");
            Write();
        }
    }
}

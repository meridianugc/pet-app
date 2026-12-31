using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Profiling;

namespace PocketPet
{
    /// Test tour "flymem": what a flight from Eastgate adds to the game's memory, and whether all of it is given back. The game's own
    /// list of pictures and shapes is taken at home, beside a plane, up in the air, back on the ramp and home again.
    public partial class Life
    {
        IEnumerator FlyMemShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); long first = 0, home = 0; int bad = 0;
            void Write(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "flymem-report.txt"), log.ToString()); }
            void Check(bool ok, string s) { if (!ok) bad++; Write((ok ? "PASS " : "FAIL ") + s); }
            IEnumerator Rest(float seconds) { float t = 0; while (t < seconds) { t += Time.unscaledDeltaTime; yield return null; } }
            long now = 0;
            IEnumerator Weigh(string where)
            {
                var op = Resources.UnloadUnusedAssets(); while (!op.isDone) yield return null; GC.Collect(); yield return null;
                now = HeldMB(); if (first == 0) first = now;
                Write($"===== {where}: ALL {now} MB ({now - first:+0;-0;0}), engine {Profiler.GetTotalAllocatedMemoryLong() >> 20}, set aside {Profiler.GetTotalReservedMemoryLong() >> 20}, scripts {GC.GetTotalMemory(false) >> 20} of {Profiler.GetMonoHeapSizeLong() >> 20}; beyond the map {(Beyond.Built ? "up" : "not up")}, far view {ShapeShelf.FarPieces} pieces, {ShapeShelf.FarBytes >> 20} MB, by how far off: {string.Join(" ", System.Array.ConvertAll(ShapeShelf.FarTiers, x => (x >> 20).ToString()))}");
                Write(Inventory.Take()); Write("");
            }
            Hud.CloseModal(); You.ResetAll(); if (InCar) ExitCar(); Save.wanted = 0; Save.heat = 0; Save.money = 90000000; Save.day = 23; Save.minute = 14 * 60; Rig.Bounds = Town.CamBounds;
            var door = new Vector3(4, 0, -12); var ramp = new Vector3(1664, 0, 1040);
            BuyBiz("eastgate"); Hud.CloseModal(); Save.fieldTier = 3; ApplyField(); FieldTick();
            void Stand(Vector3 at) { You.Place(at, 0); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Snap(); }
            Stand(door); yield return Rest(100); yield return Weigh("home, fresh"); long fresh = now;
            // A trip out there and back with no flying at all: what that leaves isn't the plane's doing.
            Stand(ramp); yield return Rest(100); Stand(door); yield return Rest(130); yield return Weigh("home"); home = now; Write($"  being out at Eastgate and back, no flying: {home - fresh:+0;-0;0} MB");
            Stand(ramp); yield return Rest(100); yield return snap("2900-the-ramp", 1); yield return Weigh("on the ramp at Eastgate"); long beside = now; var stood0 = StandCount();
            foreach (var id in new[] { "sr22", "737" })
            {
                var s = AirSpec.Of(id); if (s == null) { Check(false, "no plane called " + id); continue; }
                if (!Lend(s, OddWhite, new Vector3(1728, s.Belly, 800), 0)) { Check(false, "couldn't get into the " + s.Name); continue; }
                Fling(new Vector3(1728, 420, 1100), 200, 1.7f, 0.6f); AutoOn(true);
                for (float t = 0; t < 150 && InPlane; t += Time.unscaledDeltaTime) { if (flyer != null) flyFuel = 1; yield return null; }
                Check(InPlane && !flyCrashed, "still up in the " + s.Name); yield return snap("290" + (id == "737" ? 2 : 1) + "-up-in-the-" + id, 0.2f); yield return Weigh("up in the " + s.Name); Check(now - beside < 100, $"a flight adds {now - beside} MB");
                LeavePlane(); Hud.CloseModal(); Stand(ramp); yield return Rest(140); yield return Weigh("on the ramp after the " + s.Name); { var n = StandCount(); Write(WhoGrew(stood0, n)); stood0 = n; } Check(now - beside < 40, $"{now - beside} MB of it stays");
            }
            Stand(door); yield return Rest(130); yield return Weigh("home again"); Check(now - home < 60, $"{now - home} MB more than when you left"); Write(bad == 0 ? "ALL PASS" : bad + " FAILED");
        }
    }
}

using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test flights (OnlyShots "fly"): real flights through the airports there and back to
    /// both countries, picking every in-flight choice while the country builds, with memory
    /// logged at each step to fly-report.txt (shots 720-749).
    public partial class Life
    {
        IEnumerator FlyShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder();
            void Note(string s)
            {
                string line = Time.realtimeSinceStartup.ToString("0") + "s  " + s + "  [" + (UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / (1024 * 1024)) + " MB used / " + Abroad.MemMB + " MB reserved]";
                log.AppendLine(line);
                File.WriteAllText(Path.Combine(folder, "fly-report.txt"), log.ToString() + "\n--- crumbs ---\n" + Abroad.CrumbLog);
            }
            int Verts(Abroad.Land l)
            {
                if (l == null || l.Root == null) return 0;
                long v = 0;
                foreach (var mf in l.Root.GetComponentsInChildren<MeshFilter>(true)) if (mf.sharedMesh != null) v += mf.sharedMesh.vertexCount;
                return (int)v;
            }
            Hud.CloseModal();
            You.ResetAll();
            if (InCar) ExitCar();
            SetSpeed(1);
            Save.money = Mathf.Max(Save.money, 50000);
            Save.guns = new System.Collections.Generic.List<int> { 0 }; Save.gun = 0;
            Note("start, phone memory " + SystemInfo.systemMemorySize + " MB");

            string[] route = { "italy", "", "sweden", "", "italy", "" };
            int shot = 720;
            for (int leg = 0; leg < route.Length; leg++)
            {
                string from = Save.abroad, to = route[leg];
                string name = (from == "" ? "home" : from) + "-to-" + (to == "" ? "home" : to);
                Note("leg " + leg + ": " + name);
                var w = TerminalFor(from);
                EnterTerminal(w, w.Entry, 0);
                BuyTicket(to, leg % 3);
                CheckInNow();
                Save.cleared = true;
                Board();
                yield return new WaitForSecondsRealtime(1f);
                StartCoroutine(Flight());
                yield return snap((shot++) + "-" + name + "-takeoff", 4f);
                float wait = 0;
                while ((clouds == null || !clouds.gameObject.activeSelf) && wait < 90) { wait += Time.unscaledDeltaTime; yield return null; }
                Note("cruise");
                yield return new WaitForSecondsRealtime(3f);
                yield return snap((shot++) + "-" + name + "-menu", 0.5f);
                // Every choice on the in-flight dial (the same actions the wedges run), with the
                // country still building underneath.
                var items = InFlightItems();
                for (int i = 0; i < items.Count - 1; i++)
                {
                    int k = (i + leg) % (items.Count - 1);
                    Hud.CloseModal();
                    items[k].Item4?.Invoke();
                    Note("picked " + items[k].Item1);
                    yield return new WaitForSecondsRealtime(1.5f);
                    InFlightMenu();
                    yield return new WaitForSecondsRealtime(1f);
                }
                Hud.CloseModal();
                items[items.Count - 1].Item4?.Invoke();   // skip to landing
                Note("picked skip");
                var land = LandOf(to);
                wait = 0;
                while (Abroad.Here != land && wait < 400) { wait += Time.unscaledDeltaTime; yield return null; }
                Note("landing (waited " + wait.ToString("0") + "s), " + (land != null ? Verts(land) + " verts in " + land.Id : "home"));
                yield return snap((shot++) + "-" + name + "-landing", 4f);
                wait = 0;
                while (flying && wait < 90) { wait += Time.unscaledDeltaTime; yield return null; }
                Note("at the gate, flying " + flying);
                var aw = TerminalFor(to);
                PassportDone(aw, to);
                LeaveTerminal();
                yield return new WaitForSecondsRealtime(2f);
                System.GC.Collect();
                yield return Resources.UnloadUnusedAssets();
                string built = "";
                foreach (var l in Abroad.Lands) built += l.Id + (l.Built ? " built" : " free") + " ";
                Note("outside " + (to == "" ? "Maple International" : land.Airport) + ": " + built + ", guns " + Save.guns.Count);
                yield return snap((shot++) + "-" + name + "-arrived", 2f);
            }
            Note("done");
        }
    }
}

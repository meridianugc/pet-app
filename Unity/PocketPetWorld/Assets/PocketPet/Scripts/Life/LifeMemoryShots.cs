using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Profiling;

namespace PocketPet
{
    /// The check every build has to pass (OnlyShots "memory"): once around every city and into every
    /// kind of room, three times over. Logs the memory at each stop, how long each door holds the game
    /// up, and every error the game prints. It fails if memory keeps growing from round to round.
    /// Linux numbers aren't phone numbers: compare them with the last build's report. Report: memory-report.txt.
    public partial class Life
    {
        IEnumerator MemoryShots(Func<string, float, IEnumerator> snap, string folder)
        {
            const int Rounds = 3;
            const long GrowthMB = 50;
            var log = new StringBuilder();
            var errors = new Dictionary<string, int>();
            var peaks = new Dictionary<string, long>();
            int bad = 0, round = 0;
            void Write() => File.WriteAllText(Path.Combine(folder, "memory-report.txt"), log.ToString());
            void Note(string s) { log.AppendLine(s); Write(); }
            void Check(string what, bool ok, string more) { if (!ok) bad++; Note((ok ? "PASS  " : "FAIL  ") + what + "  (" + more + ")"); }
            void Heard(string text, string stack, LogType type)
            {
                if (type != LogType.Exception && type != LogType.Error && type != LogType.Assert) return;
                string key = text.Split('\n')[0] + "  @ " + (stack ?? "").Split('\n')[0];
                errors.TryGetValue(key, out int n); errors[key] = n + 1;
            }
            IEnumerator Play(float seconds) { float end = Time.unscaledTime + seconds; while (Time.unscaledTime < end) yield return null; for (int i = 0; i < 6; i++) yield return null; }
            IEnumerator Clean() { var op = Resources.UnloadUnusedAssets(); while (!op.isDone) yield return null; GC.Collect(); yield return null; }
            long Unity() => Profiler.GetTotalAllocatedMemoryLong() / 1048576;
            long Card() => Profiler.GetAllocatedMemoryForGraphicsDriver() / 1048576;
            void Step(string where, double held = -1)
            {
                long all = Unity() + Card();
                peaks.TryGetValue(where, out long top); peaks[where] = Math.Max(top, all);
                if (round == 1 || round == Rounds)
                    Note($"round {round}  {where,-34} {Unity(),5} MB game, {Card(),5} MB graphics, {GC.GetTotalMemory(false) / 1048576,4} MB scripts" + (held >= 0 ? $", held the game {held:0} ms" : ""));
                else Write();   // the test machine takes a report nobody touches for a stuck tour
            }
            // In through a door, a moment inside, and out again.
            IEnumerator Room(string name, Action enter, Action leave)
            {
                var clock = Stopwatch.StartNew(); double held = 0;
                try { enter(); held = clock.Elapsed.TotalMilliseconds; } catch (Exception e) { UnityEngine.Debug.LogException(e); }
                yield return Play(1f);
                if (ShopIn == null && Hall.In == null && !AtWork) { if (round == 1) Note("  never got into " + name); }
                Hud.CloseModal();
                Step(name, held);
                var here = ShopIn != null ? ShopIn : AtWork ? Job : null;
                if (round == 1 && here != null) Note($"           longest single piece {here.LongestPiece:0} ms");
                try { leave(); } catch (Exception e) { UnityEngine.Debug.LogException(e); }
                yield return Play(0.5f);
            }

            Application.logMessageReceived += Heard;
            Hud.CloseModal(); You.ResetAll();
            if (InCar) ExitCar();
            SetSpeed(1);
            Save.day = 8; Save.minute = 13 * 60; Save.money = 900000; Save.wanted = 0;
            while (!Careers.IsWorkday(Save.day)) Save.day++;
            Save.dealOn = true; Save.permit = true; Save.gunRoom = true; Save.garage = 2;
            Save.guns = new List<int> { 0, 1, 2 }; Save.gun = 0;
            ApplyGunRoom();
            CameraRig.ThirdPerson = true;
            yield return Play(3f);
            yield return Clean();
            Step("at home, just started");
            Note($"at home, just started: {Unity()} MB game, {Card()} MB graphics");
            Breakdown(log); Write();

            var streets = new (string name, Vector3 at, float yaw)[]
            {
                ("home street", V3(-4, 0, -16.6f), 270), ("Main Street", V3(-30, 0, -56.7f), 90), ("the park", V3(-62, 0, -55), 250), ("Willow Heights", V3(72, 0, -186), 0),
                ("the Flats", V3(262, 0, -170), 90), ("Silver Bay", V3(462, 0, -52), 130), ("Silver Bay north", V3(530, 0, 285), 340), ("the race circuit side", V3(1600, 0, 640), 270),
                ("the airport", V3(300, 0, 640), 0), ("the pier", V3(Town.PierX, 0, -700), 180), ("Palm Shores", V3(120, 0, -640), 270), ("the coast", V3(-240, 0, -640), 270),
                ("Pinecrest", V3(-1190, 0, 299), 270), ("the lake", V3(-1200, 0, 140), 200),
            };
            var ends = new List<long>();
            for (round = 1; round <= Rounds; round++)
            {
                foreach (var s in streets)
                {
                    var at = s.at; at.y = Town.GroundY(at.x, at.z, 99);
                    You.ResetAll(); You.Grid = null; You.Place(at, s.yaw);
                    Rig.Mode = CameraRig.View.Overview; Rig.Bounds = Town.CamBounds; Rig.FollowTarget = You.transform; Rig.Focus = at; Rig.Yaw = s.yaw; Rig.Pitch = 8; Rig.Distance = 5; Rig.Snap();
                    yield return Play(1.5f);
                    if (round == 1 || round == Rounds) yield return snap(1600 + (round == 1 ? 0 : 50) + Array.IndexOf(streets, s) + "-round" + round + "-" + s.name.Replace(' ', '-'), 0.2f);
                    Step(s.name);
                }
                foreach (var id in new[] { "chef", "mechanic", "medical", "police", "pharmacy" })
                {
                    Save.career = id; Save.minute = 10 * 60; Save.endedDay = -1;
                    yield return Room("work: " + id, EnterOffice, LeaveOffice);
                }
                Save.career = "business"; Save.minute = 10 * 60; Save.endedDay = -1;
                yield return Room("work: office", EnterOffice, LeaveOffice);
                Save.career = "";
                foreach (var d in Ceo.Defs) yield return Room("business: " + d.Id, () => EnterBiz(d.Id), LeaveBiz);
                yield return Room("gun shop", EnterShop, LeaveShop);
                Save.minute = 22 * 60;
                yield return Room("nightclub", EnterClub, LeaveClub);
                yield return Room("lounge", EnterLounge, LeaveLounge);
                Save.minute = 13 * 60;
                yield return Room("bowling alley", EnterBowl, LeaveBowl);
                yield return Room("cottage", () => EnterCottage(true), LeaveCottage);
                yield return Room("villa", () => EnterVilla(true), LeaveVilla);
                yield return Room("car vault", () => EnterVault(false), () => ExitVault(Home.FrontDoor + new Vector3(0, 0, -4)));
                You.Place(Home.FrontDoor + new Vector3(0, 0, 2.6f), 0);
                yield return EnterSecretRoom(); yield return Play(1f); Step("secret gun room"); yield return LeaveSecretRoom();
                for (int k = 0; k < 5; k++) { int kind = k; if (Town.HighRises[k] != null) yield return Room("tower " + k, () => EnterTower(kind, 1), LeaveTower); }
                yield return Room("airport hall", () => EnterTerminal(airHome, airHome.Entry, 0), () => { });
                for (int k = 0; k < 3; k++) { int n = k; yield return Room("concourse " + "ABC"[k], () => { var c = Concourse(n); EnterTerminal(c, c.Entry, 0); }, () => { }); }
                LeaveTerminal();
                yield return Room("airport hotel", EnterSummit, LeaveSummit);
                yield return Room("city train", () => EnterStation(0), LeaveStation);
                var door = V3(-4, 0, -16.6f); You.ResetAll(); You.Grid = null; You.Place(door, 270); Rig.Mode = CameraRig.View.Overview; Rig.Bounds = Town.CamBounds; Rig.FollowTarget = You.transform; Rig.Snap();
                yield return Play(2f);
                yield return Clean();
                ends.Add(Unity() + Card());
                Note($"ROUND {round} done, home again: {Unity()} MB game, {Card()} MB graphics, {Resources.FindObjectsOfTypeAll<Mesh>().Length} meshes, {Resources.FindObjectsOfTypeAll<Texture2D>().Length} textures, {Resources.FindObjectsOfTypeAll<Material>().Length} materials, {Resources.FindObjectsOfTypeAll<GameObject>().Length} objects");
            }
            round = 0;
            // Walking up to a door: the room should be waiting by the time you're there.
            Save.minute = 22 * 60;
            TakeDown(ref clubRoom); TakeDown(ref gunShop); TakeDown(ref bowlRoom); DropBiz("coffee"); yield return null;   // still there from the rounds
            foreach (var (name, key, stand, enter, leave) in new (string, string, Vector3, Action, Action)[]
            {
                ("nightclub", "club", Town.ClubStand, EnterClub, LeaveClub), ("gun shop", "guns", OutfittersStand, EnterShop, LeaveShop),
                ("bowling alley", "bowl", Town.BowlStand, EnterBowl, LeaveBowl), ("coffee shop", "biz:coffee", Town.Site("coffee").Stand, () => EnterBiz("coffee"), LeaveBiz),
            })
            {
                You.ResetAll(); You.Grid = null; You.Place(stand + new Vector3(0, 0, 3), 180);
                yield return Play(1.5f);
                float from = Time.unscaledTime;
                while ((warm == null || warmKey != key || warm.Unfinished) && Time.unscaledTime - from < 240) yield return null;
                bool waiting = warm != null && warmKey == key && !warm.Unfinished; double piece = waiting ? warm.LongestPiece : 0;
                var clock = Stopwatch.StartNew(); enter(); double held = clock.Elapsed.TotalMilliseconds;
                yield return Play(1f);
                Check("the " + name + " is ready at the door", waiting && ShopIn != null, $"longest piece {piece:0} ms, held the game {held:0} ms going in");
                leave(); yield return Play(0.5f);
            }
            Application.logMessageReceived -= Heard;
            Breakdown(log);
            var list = new List<KeyValuePair<string, long>>(peaks); list.Sort((a, b) => b.Value.CompareTo(a.Value));
            Note("HIGHEST"); for (int i = 0; i < Mathf.Min(12, list.Count); i++) Note("   " + list[i].Value.ToString().PadLeft(5) + " MB  " + list[i].Key);
            // The first round builds what's kept on purpose, so growth counts from its end.
            Check("memory stays put after " + Rounds + " rounds", ends[Rounds - 1] - ends[0] < GrowthMB, (ends[Rounds - 1] - ends[0]) + " MB more than after the first round, limit " + GrowthMB);
            foreach (var e in errors) Note("ERROR x" + e.Value + "  " + e.Key);
            Check("no errors", errors.Count == 0, errors.Count + " kinds");
            Note(bad == 0 ? "ALL PASSED" : bad + " FAILED");
        }
    }
}

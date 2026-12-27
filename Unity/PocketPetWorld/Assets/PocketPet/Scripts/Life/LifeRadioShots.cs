using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tour "radio" (1380-1399): every station plays, DJs talk about what you did, your ads and the morning news,
    /// silence when you get out, and what it all costs in memory.
    public partial class Life
    {
        IEnumerator RadioShots(Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder(); int bad = 0;
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "radio-report.txt"), log.ToString()); }
            void Check(string what, bool ok, string more = "") { if (!ok) bad++; Note((ok ? "ok    " : "WRONG ") + what + (more != "" ? ": " + more : "")); }
            Application.LogCallback hook = (msg, trace, type) => { if (type == LogType.Error || type == LogType.Exception) { bad++; Note("ERROR " + msg + "\n" + trace); } };
            Application.logMessageReceived += hook;
            long Mb() => UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / 1048576;
            // Quick frames, no drawing: the radio runs on real time.
            IEnumerator Wait(float secs) { Rig.Cam.enabled = false; float end = Time.unscaledTime + secs; while (Time.unscaledTime < end) yield return null; Rig.Cam.enabled = true; }
            Hud.CloseModal(); You.ResetAll(); SetSpeed(1); Save.wanted = 0; Save.minute = 14 * 60; Save.carClaimed = true; Save.radio = 0; Save.radioDid.Clear(); Rig.Bounds = Town.CamBounds;
            Check("silent on foot", !InCar && (radio == null || !radio.isPlaying));
            if (!InCar) EnterCar();
            Save.radio = -1; yield return Wait(2); long before = Mb();
            for (int i = 0; i < Station.All.Length; i++)
            {
                var s = Station.All[i]; Save.radio = i; RadioSpoken.Clear(); yield return Wait(5);
                Check(s.Name + " plays", radio.isPlaying && radio.clip != null, (radio.clip != null ? radio.clip.name + " " + radio.clip.length.ToString("0") + " s at " + radio.time.ToString("0.0") : "nothing") + ", volume " + radio.volume.ToString("0.00"));
                Check(s.Name + " badge", s.Badge != null); Check(s.Name + " says hello", RadioSpoken.Count > 0, RadioSpoken.Count > 0 ? RadioSpoken[0] : "");
                yield return snap("138" + i + "-" + s.Id, 0.6f);
            }
            // It kept going while you were elsewhere.
            float left = Station.All[0].At; int song0 = Station.All[0].Song; Save.radio = 0; yield return Wait(2); Check("the broadcast ran on", radio.time > left + 10 || Station.All[0].Song != song0, left.ToString("0") + " -> " + radio.time.ToString("0"));
            // The end of a song: DJ, ad, next song.
            foreach (var id in new[] { "bolt", "pawn", "gym" }) if (Save.empire.Get(id) == null) Save.empire.owned.Add(new BizState { id = id, bought = Save.day });
            yield return Wait(2); RadioSpoken.Clear(); int song = Tuned.Song; radio.time = radio.clip.length - 1; yield return Wait(12);
            Check("next song", Tuned.Song != song && radio.isPlaying, radio.clip != null ? radio.clip.name : "nothing"); Check("talk between songs", RadioSpoken.Count > 0); foreach (var l in RadioSpoken) Note("      " + l);
            // Something wild, on the air a few seconds later.
            RadioSpoken.Clear(); radioFresh = null; radioWildAt = -99; radioSpoke = -999; radioLines.Clear(); radioTalk = 0; Wild("drift"); yield return Wait(8); Check("talks about your drift", RadioSpoken.Exists(l => l.Contains(Town.District(MyCar.transform.position))), string.Join(" / ", RadioSpoken)); yield return snap("1386-talking", 0.3f);
            foreach (var k in Station.Did) { foreach (var l in k.Value.now) Note("      now  " + k.Key + ": " + string.Format(l, "Main Street")); foreach (var l in k.Value.news) Note("      news " + k.Key + ": " + string.Format(l, "Main Street")); }
            // Tomorrow morning it's news.
            Wild("police chase"); Save.day++; Save.minute = 7 * 60; RadioSpoken.Clear(); Save.radio = 5; yield return Wait(24); Check("morning news", RadioSpoken.Exists(l => l.Contains("last night")), string.Join(" / ", RadioSpoken));
            for (int i = 0; i < 8; i++) Note("      ad: " + RadioAd());
            RadioDial(); yield return snap("1387-dial", 1.2f); Hud.CloseModal();
            Save.radio = -1; yield return Wait(1); Check("off is off", !radio.isPlaying && radio.clip == null); yield return snap("1388-off", 0.3f);
            for (int round = 0; round < 3; round++) for (int i = 0; i < Station.All.Length; i++) { Save.radio = i; yield return Wait(1.2f); }
            var held = new List<string>(); foreach (var c in Resources.FindObjectsOfTypeAll<AudioClip>()) foreach (var s in Station.All) if (Array.Exists(s.Songs, n => n.EndsWith("/" + c.name))) { held.Add(c.name); break; }
            Check("one song held at a time", held.Count <= 2, string.Join(", ", held)); Check("memory after 3 rounds of the dial", Mb() - before < 25, before + " -> " + Mb() + " MB");
            // What a frame of radio costs.
            var clock = new System.Diagnostics.Stopwatch(); clock.Start(); for (int i = 0; i < 500; i++) RadioTick(); clock.Stop(); Check("time a frame", clock.Elapsed.TotalMilliseconds / 500 < 0.15f, (clock.Elapsed.TotalMilliseconds / 500).ToString("0.000") + " ms");
            MyCar.Stop(); ExitCar(); yield return Wait(1); Check("silent when you get out", !InCar && !radio.isPlaying && radio.clip == null);
            Application.logMessageReceived -= hook; Note(bad == 0 ? "ALL GOOD" : bad + " WRONG");
        }
    }
}

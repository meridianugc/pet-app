using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// From one city to another by train. Every departure has a city on the board; a train you're on that goes further than
    /// this country's own rails runs into the dark (EuroRail.Veil), crosses the land outside (EuroCross.cs) while the city
    /// behind you is packed up and the one ahead is built, and comes out of the dark on its rails. Nothing stops, nothing goes
    /// black: you keep your seat all the way.
    public partial class Life
    {
        class EuroTrip { public string From, To; public Abroad.Land Land; public EuroCross Way; public EuroWorks Stand; public float V, Gone, Whole, Slow = 22, Other = 700, Clock; public bool Ready, Skip; }

        EuroTrip euroTrip; EuroCross euroNext; readonly string[] euroTo = new string[2]; readonly Dictionary<(int stop, int k), string> euroPicks = new Dictionary<(int, int), string>(); float euroLeft, euroFog0, euroFog1, euroFar;
        /// Laid the other way round: its nose points back along the line. A train that came in one way keeps its seats when it leaves the other.
        readonly bool[] euroFlip = new bool[2];

        // ---------- Which train goes where ----------

        /// The number of the train that leaves this stop next on this track, counted from the start of the clock.
        int EuroTurn(EuroRail line, int t, int stop) => Mathf.RoundToInt((euroTime + line.LeavesIn(t, stop, euroTime) - stop * (line.Ride + EuroRail.Dwell) - EuroRail.Dwell) / (line.Round / 2));

        /// The city on the board for one departure: the one you asked for, or the next in turn.
        string EuroCityFor(EuroRail line, int stop, int k)
        {
            if (euroPicks.TryGetValue((stop, k), out var picked)) return picked; var goes = line.Goes[stop]; return goes.Count == 0 ? line.Count > 1 ? line.Stops[1 - stop].City : line.Stops[stop].City : goes[(k % goes.Count + goes.Count) % goes.Count];
        }

        /// Where the train on this track is going now, or goes next.
        string EuroHeading(EuroRail line, int t) => euroTo[t] ?? (line.Open ? "" : line.Stops[line.Tunnel ? 0 : euroDo[t].Way > 0 ? 1 : 0].City);

        static int EuroStopOf(EuroRail line, string city) { for (int s = 0; s < line.Count; s++) if (line.Stops[s].City == city) return s; return -1; }

        /// You want to go to this city: the next train you can still catch goes there, and the way to its track is on your map.
        void RailTo(string city)
        {
            var line = Abroad.Here != null && Abroad.Here.Built ? Abroad.Here.Line : null; if (line == null || line.Open || EuroAboard) return; var me = MePos; int stop = 0; for (int s = 1; s < line.Count; s++) if (Flat(line.Stops[s].Front - me).sqrMagnitude < Flat(line.Stops[stop].Front - me).sqrMagnitude) stop = s;
            var here = line.Stops[stop]; if (here.City == city) { SetWaypoint(here.Front, here.Name); return; } var hop = EuroNet.Between(here.City, city); if (hop == null) return;
            float walk = Mathf.Min(Flat(here.Front - me).magnitude, 400) / 5 + 14; int track = 0; float soon = 1e9f; for (int t = 0; t < 2; t++) { float left = line.LeavesIn(t, stop, euroTime); if (left < walk) left += line.Round; if (left < soon) { soon = left; track = t; } }
            int k = EuroTurn(line, track, stop); if (line.LeavesIn(track, stop, euroTime) < walk) k += 2; foreach (var old in new List<(int stop, int k)>(euroPicks.Keys)) if (old.stop == stop) euroPicks.Remove(old); euroPicks[(stop, k)] = city; euroBoardAt = 0;
            bool near = Flat(here.Track - me).sqrMagnitude < 90 * 90; SetWaypoint(near ? here.Places[track] : here.Front, near ? city + ", track " + (track + 1) : here.Name + ", then track " + (track + 1)); int wait = Mathf.CeilToInt(soon); Hud.Say(city + "   ·   track " + (track + 1) + "   ·   " + wait / 60 + ":" + (wait % 60).ToString("00"), Hud.Gold, 4);
        }

        // ---------- The way there ----------

        /// Seconds until a train that leaves this country reaches the dark.
        static float EuroToVeil(EuroRail line, EuroRail.Doing d) => Mathf.Max(0, d.Way > 0 ? line.Takes(line.Veil) - (line.Ride - d.Left) : d.Left - line.Takes(line.Veil));

        bool EuroBeyond(EuroRail line, int t) => euroTo[t] != null && line.Veil > 0 && EuroStopOf(line, euroTo[t]) < 0;

        /// Aboard a train to another city: get the country outside ready, and cross over once it's dark.
        void EuroBeyondTick(EuroRail line)
        {
            if (euroTrip != null || line.Open || !EuroAboard) { if (euroNext != null && euroTrip == null) { euroNext.Gone(); euroNext = null; } return; }
            int t = euroTrain; var d = euroDo[t]; if (d.Stop >= 0 || !EuroBeyond(line, t)) return; string from = euroFrom; if (EuroNet.Between(from, euroTo[t]) == null || LandOf(EuroNet.Of(euroTo[t]).Land) == null) return;
            if (euroNext == null) euroNext = new EuroCross(transform, MidnightDue ? MidnightLooks : EuroNet.Looks(from, euroTo[t]), from, euroTo[t]); euroNext.Step(3);
            if (skipFlight || d.Gone || (d.Way > 0 ? d.S >= line.Veil : d.S <= line.Veil)) EuroTripStart(line, from, euroTo[t], d);
        }

        void EuroTripStart(EuroRail line, string from, string to, EuroRail.Doing d)
        {
            int t = euroTrain; var hop = EuroNet.Between(from, to); if (renting) ReturnRental();
            var p = euroTrip = new EuroTrip { From = from, To = to, Land = LandOf(EuroNet.Of(to).Land), Way = euroNext, V = Mathf.Max(24, d.V), Whole = (MidnightDue ? midnightLong : Mathf.Clamp(hop.Minutes / 60 * 20, 35, 150)) * 64, Skip = skipFlight }; euroNext = null; skipFlight = false;
            if (d.Way < 0) euroFlip[t] = !euroFlip[t]; Abroad.Crumb("train to " + to); euroFog0 = RenderSettings.fogStartDistance; euroFog1 = RenderSettings.fogEndDistance; euroFar = Rig.Cam.farClipPlane; RenderSettings.fogStartDistance = 260; RenderSettings.fogEndDistance = 2100; Rig.Cam.farClipPlane = 2300;
            p.Way.Begin(p.Whole); var old = Abroad.Here; Abroad.Here = p.Way.Road; if (old != null && old.Root != null) old.Root.gameObject.SetActive(false); euroLine = p.Way.Line; EuroStandDown(euroStand); euroStand = null; euroPicks.Clear(); Rig.Bounds = Town.CamBounds;
            if (MidnightDue) MidnightLeaves(); StartCoroutine(EuroTripBuild(p));
        }

        IEnumerator EuroTripBuild(EuroTrip p)
        {
            yield return null; yield return null; Abroad.UnloadAllBut(null); yield return null; yield return BuildLand(p.Land, null); if (euroTrip != p) yield break;
            var line = p.Land.Line; p.Stand = EuroStandUp(p.Land, line); while (p.Stand.Steps.MoveNext()) yield return null; p.Stand.Steps = null;
            // The streets round the station, while they're still out of sight.
            var at = line.Stops[EuroStopOf(line, p.To)].Track; PocketPet.Town.EuroAhead = true; for (int i = 0; i < 3000 && euroTrip == p; i++) { PocketPet.Town.EuroTick(p.Land, at, false); if (!PocketPet.Town.EuroBusy) break; yield return null; } PocketPet.Town.EuroAhead = false; if (euroTrip != p) yield break;
            // How fast it'll be going when it comes out of the dark there.
            int s = EuroStopOf(line, p.To); p.Slow = line.Train(0, line.When(0, line.Veil, s == 0 ? -1 : 1)).V; Abroad.Crumb(null); p.Ready = true;
        }

        void EuroTripTick(float dt)
        {
            var p = euroTrip; if (p == null) return; if (Abroad.Here != p.Way.Road || !EuroAboard) { EuroTripOff(); return; } p.Clock += dt;
            if (p.Ready && p.Way.End == int.MaxValue && p.Gone + 960 > p.Whole) p.Way.End = Mathf.CeilToInt((p.Gone + 900) / EuroCross.Long);
            float end = p.Way.End == int.MaxValue ? Mathf.Max(p.Whole + 240, p.Gone + 1400) : (p.Way.End + 1) * EuroCross.Long, slow = Mathf.Max(12, p.Slow), most = Mathf.Min(64, Mathf.Sqrt(slow * slow + 2 * 2 * Mathf.Max(0, end - p.Gone))); if (euroCab != null && p.Gone + 700 < end) p.V = Mathf.Clamp(p.V + EuroPush(euroCab.Hand) * dt, 16, most); else p.V = Mathf.MoveTowards(p.V, most, dt * 2.4f); if (p.V > most) p.V = most; p.Gone += p.V * dt; p.Way.Move(p.Gone);
            // Another train comes the other way now and then.
            p.Other -= (p.V + 60) * dt; if (p.Other < -900) p.Other = 2400 + p.Whole * 0.4f;
            if (skipFlight) { skipFlight = false; p.Skip = true; }
            euroLeft = Mathf.Max(0, euroLeft - EuroSpend(dt, (end - p.Gone) / 60 + 22)); if (p.Ready && (p.Skip || p.Gone >= end)) EuroTripEnd(p.Skip);
        }

        /// What the two trains are doing: by the timetable, or out in the open country.
        EuroRail.Doing EuroNow(EuroRail line, int t)
        {
            var p = euroTrip; if (p == null) { var c = euroCab; if (c == null || !c.On || t != euroTrain) return line.Train(t, euroTime); float to = float.IsNaN(c.Mark) ? line.Veil : c.Mark; return new EuroRail.Doing { S = c.S, V = c.V, Way = c.Way, Stop = -1, Left = Mathf.Max(1, Mathf.Abs(to - c.S) / Mathf.Max(6, c.V)) }; } float mid = line.Length / 2; if (t == euroTrain) return new EuroRail.Doing { S = mid, V = p.V, Way = 1, Stop = -1, Left = 99 };
            return new EuroRail.Doing { S = Mathf.Clamp(mid + p.Other, 90, line.Length - 90), V = 60, Way = -1, Stop = -1, Left = 99, Gone = Mathf.Abs(p.Other) > 600 };
        }

        void EuroTripEnd(bool toPlatform)
        {
            var p = euroTrip; var line = p.Land.Line; int t = euroTrain, s = EuroStopOf(line, p.To), way = s == 0 ? -1 : 1; euroTime = line.When(t, line.Veil, way); if (toPlatform) { AddMinutes(euroLeft); euroLeft = 0; euroTime += line.Train(t, euroTime).Left + 0.05f; } if (way < 0) euroFlip[t] = !euroFlip[t];
            euroTrip = null; Abroad.Here = p.Land; Save.abroad = p.Land.Id; Stamp(p.Land.Id); p.Land.Root.gameObject.SetActive(true); euroLine = line; euroStand = p.Stand; euroTo[1 - t] = null; euroPicks.Clear(); Rig.Bounds = Town.CamBounds; RenderSettings.fogStartDistance = euroFog0; RenderSettings.fogEndDistance = euroFog1; Rig.Cam.farClipPlane = euroFar;
            EuroMove(line, 0); Abroad.Sight = Abroad.ShowRadius; Abroad.Sight = 560; Abroad.Stream(You.transform.position); p.Way.Gone(); if (toPlatform) Rig.Snap(); Physics.SyncTransforms(); Save.Write();
        }

        /// Called off: you're somewhere else altogether.
        void EuroTripOff()
        {
            var p = euroTrip; if (p == null) return; euroTrip = null; p.Way.Gone(); RenderSettings.fogStartDistance = euroFog0; RenderSettings.fogEndDistance = euroFog1; Rig.Cam.farClipPlane = euroFar; if (Abroad.Here == p.Way.Road) { Abroad.Here = p.Land.Built ? p.Land : null; Save.abroad = Abroad.Here?.Id ?? ""; } EuroGone();
        }

        /// The real trip's minutes, spread evenly over the seconds that are left. Gives back what went by.
        float EuroSpend(float dt, float seconds) { float m = euroLeft * Mathf.Min(1, dt / Mathf.Max(dt + 0.01f, seconds)); AddMinutes(Mathf.Max(0, m - dt / 30)); return m; }
    }
}

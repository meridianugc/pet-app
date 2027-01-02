using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Tours "westarlington" (pictures 3600-3623: the theme park, the neighborhood, game day) and "westrides" (3630 on: walks to every
    /// ride's gate, rides it to the end and steps off).
    public partial class Life
    {
        static (string, float, bool, Vector3, Vector3, float)[] ArlingtonViews()
        {
            (string, float, bool, Vector3, Vector3, float) At(string name, float x, float z, float tx, float ty, float tz, float fov = 72, float hour = 13) => (name, hour, false, new Vector3(x, 1.7f, z), new Vector3(tx, ty, tz), fov);
            (string, float, bool, Vector3, Vector3, float) Up(string name, float x, float y, float z, float tx, float ty, float tz, float hour = 13) => (name, hour, true, new Vector3(x, y, z), new Vector3(tx, ty, tz), 62);
            return new[]
            {
                At("3600-park-gate", -529, 7322, -529, 7, 7342, 84), At("3601-main-walk", -529, 7352, -529, 8, 7420, 76), At("3602-titan-up-close", -532, 7476, -560, 24, 7520, 84), At("3603-desert-fang", -598, 7344.5f, -630, 14, 7380, 84), At("3604-splashwater", -594, 7422, -630, 8, 7445, 80), At("3605-derrick-drop", -488, 7422, -470, 34, 7424, 88), At("3606-carousel-walk", -520, 7447, -490, 4, 7440, 76), At("3607-cups-and-bumpers", -392, 7410, -388, 3, 7440, 80), At("3608-back-walk", -670, 7479, -500, 8, 7481, 72), At("3609-east-walk", -372, 7346, -500, 10, 7350, 72),
                Up("3610-park-from-above", -300, 110, 7280, -540, 14, 7460), Up("3611-park-from-the-north", -700, 80, 7620, -500, 10, 7420), At("3612-park-at-night", -529, 7352, -529, 8, 7420, 76, 21.4f), Up("3613-park-night-above", -340, 90, 7290, -540, 14, 7460, 21.4f),
                At("3614-house-street", -358, 7010, -330, 3, 7040, 76), At("3615-houses-abram", -300, 7073, -250, 3, 7090, 76), At("3616-houses-west", -642, 7120, -610, 3, 7150, 76), At("3617-shops-cooper", -498, 7180, -470, 5, 7150, 76), At("3618-collins", -122, 7180, -90, 6, 7230, 76), Up("3619-neighborhood-above", -300, 90, 6900, -420, 18, 7100), Up("3620-arlington-high", 180, 240, 6900, -380, 18, 7300),
                At("3621-tailgate-south", -60, 7372, -50, 2, 7410, 78), At("3622-tailgate-north", -300, 7466, -314, 2, 7500, 78), Up("3623-stadium-lots", -20, 70, 7300, -185, 18, 7445),
            };
        }

        /// Every ride by its gate's name: the way in from the street, the whole ride from the front row, and off again on solid ground.
        IEnumerator WestRidesTour(Func<string, float, IEnumerator> snap, Action<string> note)
        {
            var land = Abroad.Coast; westSteps.Clear(); westSteps.Push(BuildWest(land)); while (!westWhole && Advance(westSteps)) { } Abroad.Here = land; Save.abroad = "west"; land.Root.gameObject.SetActive(true); You.ResetAll(); You.Grid = null; if (InCar) { MyCar.Stop(); ExitCar(); } Save.minute = 13 * 60; Hud.CloseModal(); const float T = West.TownY; int pic = 3630;
            foreach (var (name, from, at) in new[] { ("TEXAS TITAN", new Vector2(-529, 7331), new Vector2(-540, 7480)), ("DESERT FANG", new Vector2(-529, 7331), new Vector2(-606, 7345)), ("SPLASHWATER", new Vector2(-529, 7331), new Vector2(-601, 7422)), ("DERRICK DROP", new Vector2(-529, 7331), new Vector2(-482, 7424)), ("THE LASSO", new Vector2(-529, 7331), new Vector2(-434, 7418)), ("TEXAS TORNADO", new Vector2(0, 9262), new Vector2(-4, 9532)), ("PACIFIC PLUNGE", new Vector2(0, 30), new Vector2(0, 0)) })
            {
                WestRide ride = null; WestRide Find() { foreach (var r in Town.Rides) if (r.Root != null && string.Equals(r.Name, name, StringComparison.OrdinalIgnoreCase)) return r; return null; }
                IEnumerator Stand(Vector3 w) { Abroad.Feet = Abroad.Level(w.x, w.z, w.y); You.Place(new Vector3(w.x, 0, w.z), 0); Rig.Bounds = Town.CamBounds; for (int j = 0; j < 2; j++) { WestRush(w, 200); Town.FrontsNow(w); for (int i = 0; i < 40; i++) yield return null; } }
                var spot = name == "PACIFIC PLUNGE" ? Town.CoasterStop + new Vector3(0, 0, 8) : new Vector3(at.x, T, at.y); yield return Stand(West.W(spot)); ride = Find(); if (ride == null) { var have = new List<string>(); foreach (var r in Town.Rides) have.Add(r.Name); note($"FAIL  {name}: no such ride here, only {string.Join(", ", have)}"); continue; }
                Vector3 gate = RideSpot(ride, ride.Gate), exit = RideSpot(ride, ride.Exit); Abroad.Feet = Abroad.Level(exit.x, exit.z, exit.y); if (!Town.Walkable(new Vector3(exit.x, 0, exit.z))) note($"FAIL  {name}: you step off into something");
                // On foot over every open square from where you step off, until the gate and the way in have both been reached.
                const float cell = 0.4f; var seen = new HashSet<(int, int)>(); var line = new Queue<(int, int, float)>(); line.Enqueue((0, 0, Abroad.Feet)); seen.Add((0, 0)); var start = West.W(from.x, T, from.y); bool toGate = false, toStreet = name == "PACIFIC PLUNGE"; float nearest = 999; int looked = 0;
                while (line.Count > 0 && !(toGate && toStreet) && looked < 1400000)
                {
                    var (cx, cz, h) = line.Dequeue(); looked++; if (looked % 4000 == 0) yield return null; var p = new Vector3(exit.x + cx * cell, 0, exit.z + cz * cell); float g = new Vector2(p.x - gate.x, p.z - gate.z).magnitude; if (g < 0.8f) toGate = true; nearest = Mathf.Min(nearest, new Vector2(p.x - start.x, p.z - start.z).magnitude); if (nearest < 3) toStreet = true;
                    foreach (var (ox, oz) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }) { var n = (cx + ox, cz + oz); if (seen.Contains(n)) continue; var q = new Vector3(p.x + ox * cell, 0, p.z + oz * cell); Abroad.Feet = h; if (!Town.Walkable(q) || !Abroad.StepsTo(p, q, h)) continue; seen.Add(n); line.Enqueue((n.Item1, n.Item2, Abroad.Level(q.x, q.z, h))); }
                }
                note($"{(toGate && toStreet ? "PASS" : "FAIL")}  {name}: on foot from the way off to the gate {(toGate ? "yes" : "no")}, to the street {(toStreet ? "yes" : $"no, {nearest:0} m short")} ({looked} squares)");
                yield return Stand(new Vector3(exit.x, exit.y, exit.z)); float money = Save.money; westRideArmed = true; Abroad.Feet = Abroad.Level(gate.x, gate.z, gate.y); You.Place(new Vector3(gate.x, 0, gate.z), 0); for (int i = 0; i < 400 && westRiding == null; i++) yield return null; if (westRiding == null) { note($"FAIL  {name}: stood at the gate and nothing happened"); continue; }
                float[] stops = ride.Timed ? new[] { 0.2f, 0.49f, 0.8f } : new[] { 0.02f, 0.16f, 0.3f, 0.48f, 0.66f, 0.84f }; int next = 0; float took = 0, fast = 0; int frames = 0;
                while (westRiding != null && frames++ < 9000) { took += Mathf.Min(Time.deltaTime, 0.3f); fast = Mathf.Max(fast, ride.Speed(ride.Run)); if (next < stops.Length && ride.Run > ride.Length * stops[next]) { westRideHold = true; for (int i = 0; i < 12; i++) yield return null; yield return snap($"{pic++}-{name.ToLowerInvariant().Replace(' ', '-')}-{next++}", 1); westRideHold = false; } yield return null; }
                for (int i = 0; i < 20; i++) yield return null; var me = You.transform.position; float off = new Vector2(me.x - exit.x, me.z - exit.z).magnitude; note($"{(westRiding == null && off < 3 && Town.Walkable(new Vector3(me.x, 0, me.z)) ? "PASS" : "FAIL")}  {name}: {took:0} s, {ride.Length:0} m, top speed {fast * 2.237f:0} mph, stepped off {off:0.0} m from the exit, paid ${money - Save.money:0}"); westRideHold = false;
            }
            Rig.Mode = CameraRig.View.Overview;
        }
    }
}

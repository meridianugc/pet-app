using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// Test tour "camera": drives through every city, on the highways and up the pass with uneven frames, like a
    /// phone that can't quite hold its speed, and writes down every time the view behind the car jumps, swings
    /// or ducks in, where that was and what caused it. Report: camera-report.txt.
    public partial class Life
    {
        IEnumerator CameraShots(System.Func<string, float, IEnumerator> snap, string folder)
        {
            var log = new StringBuilder();
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "camera-report.txt"), log.ToString()); }
            Hud.CloseModal(); You.ResetAll();
            if (InCar) ExitCar();
            SetSpeed(1);
            Save.day = 8; Save.minute = 13 * 60; Save.money = 50000; Save.wanted = 0;
            if (!Save.carClaimed) { ClaimCar(); Hud.CloseModal(); }
            yield return new WaitForSecondsRealtime(3f);
            EnterCar(); Hud.CloseModal();
            Traffic.Paused = true;
            Vector3 Pin(string word, Vector3 or) => Town.Pins.Where(p => p.label.Contains(word)).Select(p => new Vector3(p.at.x, 0, p.at.y)).DefaultIfEmpty(or).First();
            var stops = new List<(string name, Vector3 at)>
            {
                ("Main Street", new Vector3(-60, 0, -62)), ("Downtown", new Vector3(470, 0, -106.5f)), ("Downtown south", new Vector3(560, 0, -250)), ("Downtown back streets", new Vector3(400, 0, -200)),
                ("Silver Bay", new Vector3(1200, 0, -140)), ("Eastgate", new Vector3(1700, 0, 230)), ("Palm Shores", Pin("Pier", new Vector3(900, 0, 700))),
                ("Airport", Pin("Airport", new Vector3(-300, 0, 600))), ("Pinecrest", new Vector3(Mtn.East - 700, 0, -112)), ("Home", new Vector3(20, 0, -16)),
            };
            int mask = Rig.Cam.cullingMask;
            var pace = new System.Random(7);
            float allTime = 0, allIn = 0; int allDucks = 0, allJumps = 0;
            foreach (var (name, at) in stops)
            {
                var route = RoadRoute(MyCar.transform.position, at);
                Note($"-- to {name}: {PathLength(route):0} m");
                var jumps = new List<(float size, string text)>();
                int k = 1, hops = 0, ducks = 0, settle = 10; float still = 0, clock = 0, best = 1e9f, inside = 0, wait = 0; bool ducked = false;
                Vector3 seenWas = Vector3.zero, seenV = Vector3.zero; float turnWas = 0, camYaw = 0, carYaw = 0, carTurnWas = 0; double shake = 0; int frames = 0;
                while (k < route.Count && clock < 170)
                {
                    var p = MyCar.transform.position; var to = route[k]; var flat = new Vector2(to.x - p.x, to.z - p.z);
                    if (flat.magnitude < 9) { k++; still = 0; best = 1e9f; continue; }
                    var from = route[k - 1]; var dir = to - from; dir.y = 0; float len = dir.magnitude; dir /= Mathf.Max(len, 0.01f);
                    float along = Mathf.Clamp(Vector3.Dot(p - from, dir), 0, len);
                    var aim = from + dir * Mathf.Min(along + 14 + Mathf.Abs(MyCar.Speed) * 0.3f, len); aim.y = p.y;
                    Dash.ShotSteer = GarageTour.Steer(p, MyCar.transform.eulerAngles.y, aim);
                    float top = Mathf.Abs(Dash.ShotSteer) > 0.5f ? 9 : Mathf.Min(26, 8 + (len - along) * 0.35f);
                    Dash.ShotGas = MyCar.Speed < top ? 1 : 0; Dash.ShotBrake = MyCar.Speed > top + 2;
                    MyCar.Fuel = 100; Save.wanted = 0;
                    if (flat.magnitude < best - 2) { best = flat.magnitude; still = 0; } else still += Time.deltaTime;
                    if (still > 3)
                    {
                        hops++; still = 0; best = 1e9f; settle = 10;
                        along = Mathf.Min(along + 25, len); var put = from + dir * along; put.y = p.y;
                        MyCar.Stop(); MyCar.transform.SetPositionAndRotation(put + Vector3.up * 0.05f, Quaternion.LookRotation(dir)); Rig.Snap();
                        if (along >= len - 1) k++;
                    }
                    // About 45 frames a second, the way the phone does it: some short, some long.
                    Time.captureDeltaTime = pace.NextDouble() < 0.6 ? 1 / 60f : 1 / 30f;
                    Rig.Cam.cullingMask = 0;
                    yield return new WaitForEndOfFrame();
                    float dt = Time.deltaTime; clock += dt; wait -= dt;
                    // Where the car sits in the picture (degrees across, degrees down, meters off), and how fast that changes.
                    var cam = Rig.Cam.transform; var q = cam.InverseTransformPoint(MyCar.transform.position + Vector3.up * 0.7f);
                    var seen = new Vector3(Mathf.Atan2(q.x, q.z) * Mathf.Rad2Deg, Mathf.Atan2(q.y, q.z) * Mathf.Rad2Deg, q.z);
                    float yaw = cam.eulerAngles.y, cy = MyCar.transform.eulerAngles.y;
                    var v = (seen - seenWas) / dt; float turn = Mathf.DeltaAngle(camYaw, yaw) / dt, carTurn = Mathf.DeltaAngle(carYaw, cy) / dt;
                    seenWas = seen; camYaw = yaw; carYaw = cy;
                    if (settle > 0) { settle--; seenV = v; turnWas = turn; carTurnWas = carTurn; continue; }
                    frames++;
                    if (frames % 600 == 0) File.WriteAllText(Path.Combine(folder, "progress.txt"), name + " " + frames);     // a long leg isn't stuck
                    float across = Mathf.Abs(v.x - seenV.x), down = Mathf.Abs(v.y - seenV.y), off = Mathf.Abs(v.z - seenV.z), swing = Mathf.Abs(turn - turnWas), twitch = Mathf.Abs(carTurn - carTurnWas);
                    seenV = v; turnWas = turn; carTurnWas = carTurn;
                    shake += across + down + swing;
                    float push = Rig.Squeeze.magnitude;
                    if (push > 0.25f) { inside += dt; if (!ducked) { ducked = true; ducks++; } } else if (push < 0.05f) ducked = false;
                    // Worth a line: the picture changes speed all at once, or slides quickly.
                    float size = Mathf.Max(across / 12, down / 12, off / 2.5f, swing / 14, twitch / 20, Mathf.Abs(v.x) / 45, Mathf.Abs(v.y) / 25, Mathf.Abs(v.z) / 7);
                    if (size > 1 && wait <= 0)
                    {
                        wait = 0.5f;
                        jumps.Add((size, $"{size,5:0.0}  ({p.x:0},{p.y:0.0},{p.z:0}) {MyCar.Speed:0} m/s, car in view {v.x:0} {v.y:0} deg/s {v.z:0.0} m/s, jolt {across:0} {down:0} {off:0.0}, camera swings {turn:0} (jolt {swing:0}), car turns {carTurn:0} (jolt {twitch:0}), pushed {push:0.0} m by {Rig.SqueezedBy}{(MyCar.Airborne ? ", in the air" : "")}{(MyCar.Touching ? ", touching" : "")}"));
                    }
                }
                Dash.ShotGas = 0; Dash.ShotSteer = 0; Dash.ShotBrake = false; MyCar.Stop();
                if (k < route.Count) { var end = route[route.Count - 1]; end.y = MyCar.transform.position.y; MyCar.transform.position = end; Rig.Snap(); }
                Note($"   {clock:0} s, {hops} hops, shake {shake / Mathf.Max(frames, 1):0.00}, ducked in {ducks} times for {inside:0.0} s, {jumps.Count} jumps");
                foreach (var j in jumps.OrderByDescending(j => j.size).Take(14)) Note("   " + j.text);
                Time.captureDeltaTime = 0; Rig.Cam.cullingMask = mask;
                yield return snap("95" + stops.FindIndex(x => x.name == name) + "-" + name.ToLowerInvariant().Replace(' ', '-'), 0.5f);
                allTime += clock; allIn += inside; allDucks += ducks; allJumps += jumps.Count;
            }
            Note($"ALL: {allTime:0} s of driving, ducked in {allDucks} times for {allIn:0} s, {allJumps} jumps");
            Time.captureDeltaTime = 0; Rig.Cam.cullingMask = mask; Dash.ShotGas = -1; Traffic.Paused = false;
        }
    }
}

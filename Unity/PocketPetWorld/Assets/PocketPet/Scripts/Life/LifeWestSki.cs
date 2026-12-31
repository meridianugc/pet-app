using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Skiing in Steamboat and Breckenridge: walk up to the foot of any lift, pick skis or a snowboard, ride to the top and ski
    /// down wherever you like. Your thumbs carve, both together brake, a drop throws you into the air, and trees don't move.
    /// Howelsen Hill also has its jumps, floodlit at night. The day ticket is the one from Pinecrest: buy it once a day, or have the pass.
    public partial class Life
    {
        const int WestLifts = 7, HowelsenLift = 2;
        readonly Thing[] westLiftThings = new Thing[WestLifts]; bool westSkiing; float westSkiAt, westSkiSpeed, westAir, westSkiSteer; int westFalls; Vector3 westSkiPos;

        /// The middle of the run beside a lift, `t` from its top (0) to its foot (1), in shore metres.
        static Vector2 WestRunAt(int lift, float t)
        {
            var (_, a, b, _) = West.Lifts[lift]; if (lift == HowelsenLift) return new Vector2(Mathf.Lerp(b.x + 6, a.x - 14, t), 5622);
            if (a.y == b.y) { float x = Mathf.Lerp(b.x - 6, a.x - 6, t); return new Vector2(x, West.WernerZ - 16 * Mathf.Sin(x * 0.013f) + (a.y > West.WernerZ ? 92 : 0)); }
            float z = Mathf.Lerp(b.y + 6, a.y + 18, t); float Lane(int k) => -4320 + 124 * k - 14 * Mathf.Sin(z * 0.012f); return new Vector2(Lane(Mathf.RoundToInt((a.x + 4360) / 124)) + (lift == 3 ? 13 : 0), z);
        }

        /// The lifts near you can be tapped.
        void WestSkiTick(bool there, Vector3 me)
        {
            if (!there) { for (int i = 0; i < WestLifts; i++) if (westLiftThings[i] != null) { Destroy(westLiftThings[i].gameObject); westLiftThings[i] = null; } return; }
            if (Time.time < westSkiAt) return; westSkiAt = Time.time + 1; var s = West.S(me.x, me.z);
            for (int i = 0; i < WestLifts; i++)
            {
                var (name, a, b, cabins) = West.Lifts[i]; bool near = (a - s).sqrMagnitude < 170 * 170; if (near == (westLiftThings[i] != null)) continue; if (!near) { if (!palmBusy) { Destroy(westLiftThings[i].gameObject); westLiftThings[i] = null; } continue; }
                if (!Town.LiftLines.ContainsKey(i)) continue; Vector3 At(Vector2 q) => West.W(q.x, West.Ground(q.x, q.y), q.y); var d = (b - a).normalized; var side = new Vector2(d.y, -d.x); var foot = At(a); var stand = foot; bool ok = false;
                foreach (float along in new[] { 5f, 8, 1, 12 }) { foreach (float off in new[] { 5.5f, -5.5f, 7.5f, -7.5f, 2.5f }) { var q = At(a + d * along + side * off); if (!Town.Walkable(q)) continue; stand = q; ok = true; break; } if (ok) break; } if (!ok) continue;
                int n = i; var t = westLiftThings[i] = PalmSpot("westlift" + i, name[0] + name.Substring(1).ToLowerInvariant(), foot, new Vector3(9, 6, 9), stand, Yaw(stand, foot));
                string Price() => HasLift(Save) ? "" : " · $" + SkiDayPrice; string No(LifeSave v) => PalmBlocked() ?? (!HasLift(v) && !CanBuy(v, SkiDayPrice) ? "Needs $" + SkiDayPrice : null);
                t.Add(new Act { Name = "Ski" + Price(), Minutes = 0.5f, Anim = "idle", Blocked = No, OnDone = l => l.StartCoroutine(l.WestLift(n, 1)) });
                t.Add(new Act { Name = "Snowboard" + Price(), Minutes = 0.5f, Anim = "idle", Blocked = No, OnDone = l => l.StartCoroutine(l.WestLift(n, 2)) });
                if (n == HowelsenLift) for (int j = 0; j < 3; j++) { int size = j; t.Add(new Act { Name = new[] { "Ski jump, small", "Ski jump, middle", "Ski jump, big" }[j] + Price(), Minutes = 0.5f, Anim = "idle", Blocked = No, OnDone = l => l.StartCoroutine(l.WestLift(n, 3 + size)) }); }
            }
        }

        /// Up the hill on the lift that turns there anyway. A tap takes you to the top at once.
        IEnumerator WestLift(int n, int how)
        {
            if (palmBusy || !Town.LiftLines.TryGetValue(n, out var line)) yield break; if (!HasLift(Save)) { if (!CanBuy(Save, SkiDayPrice)) yield break; Spend(SkiDayPrice, "Lift ticket and rentals"); Save.skiDay = Save.skiGearDay = Save.day; Sfx("jingle_money", 0.5f); }
            BeginPalmGame(); westSkiing = true; ShowSteer(true, false); shieldTapped = false; var (_, a, b, cabins) = West.Lifts[n]; float len = (b - a).magnitude; var seat = PocketPet.Town.LiftSeat(transform, cabins, n); var dir = Flat(West.W(b.x, 0, b.y) - West.W(a.x, 0, a.y)).normalized; var turn = Quaternion.LookRotation(dir); float yaw = turn.eulerAngles.y;
            for (float s = 4, v = 0; s < len - 5 && !shieldTapped;)
            {
                float dt = Mathf.Min(Time.deltaTime, 0.05f); v = Mathf.MoveTowards(v, len / (Shooting ? 9f : 20f), 12 * dt); s += v * dt; var p = line(s); seat.SetPositionAndRotation(p, turn); var sit = p + (cabins ? new Vector3(0, -3.05f, 0) : seat.TransformVector(PocketPet.Town.LiftSitAt)); SitHere(sit, turn);
                float k = s / len; PalmCam(sit + Vector3.up * 0.9f, yaw + Mathf.Lerp(-28, 145, Mathf.SmoothStep(0, 1, k)), Mathf.Lerp(8, 16, k), cabins ? 12 : 9); WestSkiLand(sit); if (SkiPace()) yield return null;
            }
            Destroy(seat.gameObject); ShowSteer(false); if (how < 3) yield return WestSkiDown(n, how == 2); else yield return WestJump(how - 3); westSkiing = false;
        }

        /// The test machine draws two pictures a second: there, six steps go into each one, or a run would take it a quarter of an hour.
        int skiStep; bool SkiPace() => !Shooting || shotHands || ++skiStep % 6 == 0;

        /// The land and its trees have to be there before you are.
        void WestSkiLand(Vector3 at) { Abroad.Feet = at.y; }

        Transform SkiGear(bool board)
        {
            var g = new GameObject(board ? "Snowboard" : "Skis").transform; g.SetParent(transform, false); var red = Shapes.Mat(Shapes.Hex("#E2463F"), 0.6f);
            if (board) { Shapes.RoundedBox(g, new Vector3(0, 0.03f, 0), new Vector3(0.3f, 0.04f, 1.55f), Shapes.Mat(Shapes.Hex("#1C1D22"), 0.6f), "Board", false, 0.12f); Shapes.Box(g, new Vector3(0, 0.055f, 0), new Vector3(0.1f, 0.012f, 1.3f), Shapes.Mat(Shapes.Hex("#F2C230"), 0.4f), "Stripe"); }
            else foreach (var x in new[] { -0.13f, 0.13f }) { Shapes.Box(g, new Vector3(x, 0.03f, 0.1f), new Vector3(0.09f, 0.03f, 1.75f), red, "Ski"); Shapes.Box(g, new Vector3(x, 0.07f, 0.95f), new Vector3(0.09f, 0.03f, 0.2f), red, "Ski tip").transform.localRotation = Quaternion.Euler(-25, 0, 0); }
            return g;
        }

        bool SkiHits(Vector3 p) { var land = Abroad.Here; if (land == null) return true; foreach (var o in SkiFeel) if (land.Hit(new Vector2(p.x + o.x, p.z + o.y), p.y)) return true; return false; }
        static readonly Vector2[] SkiFeel = { new Vector2(0.25f, 0), new Vector2(-0.25f, 0), new Vector2(0, 0.25f), new Vector2(0, -0.25f) };

        IEnumerator WestSkiDown(int lift, bool board)
        {
            Vector3 Mid(float t) { var q = WestRunAt(lift, t); return West.W(q.x, West.Ground(q.x, q.y), q.y); } var gear = SkiGear(board); var pos = Footing(Mid(0)); float yaw = Yaw(Mid(0), Mid(0.03f)), v = 4, vy = 0, lean = 0, stop = 0, fall = 0, air = 0, time = 0, far = 0, camYaw = yaw, camPitch = 16; int gates = 0, at = 0, falls = 0; bool flying = false; var before = pos;
            // Gates down the middle: they don't have to be taken, but every one of them gives speed.
            float len = (Mid(1) - Mid(0)).magnitude; int many = Mathf.Max(4, Mathf.RoundToInt(len / 48)); var flags = new List<(Vector3 at, GameObject go)>(); var red = Shapes.Mat(Shapes.Hex("#E2463F"), 0.4f); var blue = Shapes.Mat(Shapes.Hex("#2D6CDF"), 0.4f);
            for (int i = 1; i < many; i++)
            {
                float t = i / (float)many * 0.94f; var c = Mid(t); var along = Flat(Mid(t + 0.01f) - Mid(t - 0.01f)).normalized; var side = Vector3.Cross(Vector3.up, along); c = Footing(c + side * (i % 2 == 0 ? 7 : -7)); var go = new GameObject("Gate"); go.transform.SetParent(transform, false); go.transform.position = c; var m = i % 2 == 0 ? red : blue;
                foreach (int e in new[] { -1, 1 }) { var q = Footing(c + side * e * 2.4f) - c; Shapes.Cylinder(go.transform, q + Vector3.up * 0.9f, new Vector3(0.05f, 0.9f, 0.05f), m, "Pole"); var f = Shapes.Box(go.transform, q + Vector3.up * 1.45f - side * e * 0.32f, new Vector3(0.6f, 0.55f, 0.03f), m, "Flag"); f.transform.rotation = Quaternion.LookRotation(along); } flags.Add((c, go));
            }
            ShowSteer(true); Sfx("ui_open_002", 0.4f); var body = You.Look.Body; westFalls = 0;
            while (true)
            {
                float dt = Mathf.Min(Time.deltaTime, 0.05f); if (dt <= 0) { yield return null; continue; } time += dt; bool left = steerL || Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A), right = steerR || Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D), brake = left && right; float steer = brake ? 0 : left ? -1 : right ? 1 : 0;
                if (Shooting && !shotHands) { while (at < flags.Count && Vector3.Dot(Flat(flags[at].at - pos), Flat(Mid((at + 2f) / many * 0.94f) - Mid((at + 1f) / many * 0.94f))) < 6) at++; steer = Mathf.Clamp(Mathf.DeltaAngle(yaw, Yaw(pos, at < flags.Count ? flags[at].at : Mid(1))) / 12, -1, 1); }
                var fwd = Quaternion.Euler(0, yaw, 0) * Vector3.forward; float G(Vector3 p) => Footing(new Vector3(p.x, p.y + 0.6f, p.z)).y; float ground = G(pos), grade = (G(pos - fwd * 1.6f) - G(pos + fwd * 1.6f)) / 3.2f;
                if (fall > 0) { fall -= dt; v = Mathf.MoveTowards(v, 0, 14 * dt); if (fall <= 0) { v = 2; body.localRotation = Quaternion.identity; } }
                else if (!flying)
                {
                    // Which way is down? Standing still you turn that way by yourself.
                    if (v < 2.5f && !brake) { float best = -1, to = yaw; for (int i = 0; i < 12; i++) { var q = Quaternion.Euler(0, i * 30, 0) * Vector3.forward; float g = (ground - G(pos + q * 3)) / 3; if (g > best && !SkiHits(pos + q * 1.5f)) { best = g; to = i * 30; } } if (best > 0.05f) { yaw = Mathf.MoveTowardsAngle(yaw, to, 100 * dt); v = Mathf.Max(v, 1.6f); } }
                    float a = 9.8f * grade * 0.92f - 0.0125f * v * v - 0.3f - Mathf.Abs(steer) * 1.3f; if (brake) a = -11; v = Mathf.Clamp(v + a * dt, 0, 30); yaw += steer * Mathf.Lerp(88, 42, v / 26) * dt * Mathf.Clamp01(v / 2);
                }
                else yaw += steer * 40 * dt;
                lean = Mathf.Lerp(lean, steer * Mathf.Clamp01(v / 9), dt * 6); fwd = Quaternion.Euler(0, yaw, 0) * Vector3.forward; var next = pos + fwd * v * dt; far += v * dt;
                if (!flying && SkiHits(next) || flying && pos.y - ground < 2.5f && SkiHits(next)) { if (v > 5 && fall <= 0) { fall = 1.5f; falls++; Sfx("impactPlank_medium_000", 0.7f); Buzz(); } v = 0; next = pos; for (int i = 1; i < 12; i++) { float off = (i % 2 == 0 ? 1 : -1) * i * 15; if (!SkiHits(pos + Quaternion.Euler(0, yaw + off, 0) * Vector3.forward * 1.6f)) { yaw += off; break; } } }
                float below = G(next); if (flying) { vy -= 9.8f * dt; next.y = pos.y + vy * dt; air += dt; if (next.y <= below) { next.y = below; flying = false; if (air > 0.5f) { Hud.Say(air.ToString("0.0") + " s", Hud.Gold, 1.2f); Sfx("ui_close_002", 0.5f); Buzz(); westAir = Mathf.Max(westAir, air); } } }
                else { float drop = (below - pos.y) / dt; if (v > 9 && fall <= 0 && drop < vy - 9.8f * dt - 2.2f) { flying = true; air = 0; next.y = pos.y + vy * dt; } else { next.y = below; vy = Mathf.Lerp(vy, drop, 0.4f); } }
                pos = next; for (int i = 0; i < flags.Count; i++) if (flags[i].go != null && Flat(flags[i].at - pos).sqrMagnitude < 2.6f * 2.6f && pos.y - flags[i].at.y < 3) { gates++; v = Mathf.Min(30, v + 1.4f); Sfx("ui_select_003", 0.35f); Destroy(flags[i].go); }
                // How you stand on them, the snow you throw up, and the camera behind you.
                var up = new Vector3(0, 1, 0); if (!flying) { var r = Vector3.Cross(Vector3.up, fwd); up = Vector3.Cross(new Vector3(fwd.x, -grade, fwd.z), r).normalized; } var face = Quaternion.LookRotation(Vector3.ProjectOnPlane(fwd, up), up); gear.SetPositionAndRotation(pos + up * 0.03f, face * Quaternion.Euler(0, 0, -lean * 26)); You.Sitting = true; if (You.Look.Current != "idle") You.Look.Play("idle");
                You.transform.SetPositionAndRotation(pos + up * 0.06f, Quaternion.Euler(0, yaw + (board ? 78 : 0), 0)); body.localRotation = fall > 0 ? Quaternion.Euler(80, fall * 300, 0) : board ? Quaternion.Euler(lean * 22, 0, 10 + (brake ? 12 : 0)) : Quaternion.Euler(14 + (brake ? -18 : 0), 0, -lean * 24);
                skiSpray.transform.position = pos + Vector3.up * 0.1f; skiSpray.transform.rotation = Quaternion.LookRotation(-fwd + Vector3.up * 0.6f); if (!flying) skiSpray.Emit(Mathf.RoundToInt(v * (brake ? 0.5f : Mathf.Abs(lean) * 0.3f) + (fall > 0 ? 5 : 0)));
                camYaw = Mathf.LerpAngle(camYaw, yaw, dt * 3.5f); camPitch = Mathf.Lerp(camPitch, 13 + Mathf.Atan(Mathf.Max(0, grade)) * Mathf.Rad2Deg * 0.8f, dt * 2); PalmCam(pos + Vector3.up * 1.5f, camYaw, camPitch, 7 + v * 0.11f); WestSkiLand(pos); westSkiPos = pos; westSkiSpeed = v; westSkiSteer = steer; westFalls = falls;
                // Down on the flat, or standing on the brakes for a moment: skis off.
                bool flat = grade < 0.05f && v < 1.2f && fall <= 0 && !flying; stop = flat || brake && v < 0.3f ? stop + dt : 0; if (stop > (flat ? 0.7f : 1.4f) && time > 4 || Abroad.Here == null || time > 400) break; if (SkiPace()) yield return null;
            }
            ShowSteer(false); foreach (var (_, go) in flags) if (go != null) Destroy(go); Destroy(gear.gameObject); body.localRotation = Quaternion.identity; Save.skiRuns++; Save.skiGates += gates; Save[Need.Fun] += 30 + gates * 2; Save[Need.Energy] -= 5; Save.skills[(int)Skill.Fitness] += 4;
            EndPalmGame(Spot(pos, 0.5f, false), yaw); Hud.Say(time.ToString("0") + " s   ·   " + gates + "/" + (many - 1), Hud.Gold, 3.5f); Sfx("jingle_skill", 0.5f);
        }

        /// Off one of Howelsen's jumps: crouch down the track, tap at the lip, and hold yourself straight in the air.
        IEnumerator WestJump(int size)
        {
            var gear = SkiGear(false); Vector3 On(float t) { var p = PocketPet.Town.JumpTrack(size, t); p.y += West.TownY + 0.25f; return West.W(p); } var body = You.Look.Body; float t = 0, v = 1, len = 0; for (int i = 0; i < 40; i++) len += (On((i + 1) / 40f) - On(i / 40f)).magnitude; float yaw = Yaw(On(0), On(1)); var fwd = Quaternion.Euler(0, yaw, 0) * Vector3.forward; float push = 0; bool tapped = false; shieldTapped = false; ShowSteer(true); Vector3 pos = On(0), vel = fwd;
            void Pose(Vector3 p, Vector3 way, float crouch, float lean) { You.Sitting = true; if (You.Look.Current != "idle") You.Look.Play("idle"); You.transform.SetPositionAndRotation(p + Vector3.up * 0.05f, Quaternion.Euler(0, yaw, 0)); body.localRotation = Quaternion.Euler(crouch, 0, -lean * 30); gear.SetPositionAndRotation(p, Quaternion.LookRotation(way) * Quaternion.Euler(0, 0, -lean * 30)); WestSkiLand(p); westSkiPos = p; }
            for (float hold = 0; hold < (Shooting ? 0.4f : 1.2f); hold += Time.deltaTime) { Pose(On(0), On(0.03f) - On(0), 10, 0); PalmCam(On(0.1f) + Vector3.up, yaw - 24, 14, 11); yield return null; } shieldTapped = false; Sfx("ui_open_002", 0.4f);
            while (t < 1) { float dt = Mathf.Min(Time.deltaTime, 0.05f); westSkiSpeed = v; var a = On(t); var b = On(Mathf.Min(1, t + 0.02f)); var d = (b - a).normalized; v += (9.8f * -d.y * 0.97f + 0.6f - 0.003f * v * v) * dt; t += Mathf.Max(v, 2) * dt / len; float togo = (1 - t) * len / Mathf.Max(v, 1); if (shieldTapped || Shooting && togo < 0.1f) { shieldTapped = false; if (!tapped) { tapped = true; push = togo < 0.12f ? 1 : togo < 0.3f ? 0.75f : togo < 0.6f ? 0.4f : 0; Sfx("ui_select_003", 0.4f); } } pos = On(Mathf.Min(t, 1)); vel = d * v; Pose(pos, d, tapped ? 24 : 46, 0); PalmCam(pos + Vector3.up * 1.2f, yaw, 16, 7.5f); yield return null; }
            // In the air: a gust leans on you, and the straighter you hold, the further you float.
            var lip = pos; vel = new Vector3(vel.x, Mathf.Max(vel.y, -1) + 1.4f + push * 2.6f, vel.z); float leaning = 0, straight = 0, air = 0, gust = UnityEngine.Random.value * 6; float ground = 0;
            while (true)
            {
                float dt = Mathf.Min(Time.deltaTime, 0.05f); air += dt; float steer = (steerL ? -1 : 0) + (steerR ? 1 : 0); if (Shooting && !shotHands) steer = Mathf.Clamp(-leaning * 3, -1, 1); leaning = Mathf.Clamp(leaning + (Mathf.Sin(air * 2.1f + gust) * 0.55f + leaning * 0.7f + steer * 1.5f) * dt, -1, 1); straight += (1 - Mathf.Abs(leaning)) * dt; float carry = 1 - Mathf.Abs(leaning);
                vel += Vector3.down * (9.8f - carry * 3.4f) * dt; pos += vel * dt; ground = Footing(new Vector3(pos.x, pos.y + 0.6f, pos.z)).y; Pose(pos, Vector3.Lerp(vel.normalized, fwd, 0.6f), 58, leaning); PalmCam(pos + Vector3.up, yaw - Mathf.Min(38, air * 26), 9, 8.5f); if (pos.y <= ground || air > 9) break; yield return null;
            }
            float metres = Flat(pos - lip).magnitude; bool stuck = Mathf.Abs(leaning) < 0.75f, best = metres > Save.jumpBest && stuck; if (best) Save.jumpBest = metres; Sfx(stuck ? "ui_close_002" : "impactPlank_medium_000", 0.6f); Buzz(); if (stuck) { Hud.Say(metres.ToString("0.0") + " m" + (best ? "  ★" : ""), best ? Hud.Gold : Hud.Mint, 3.5f); if (best) Sfx("jingle_skill", 0.6f); }
            // The run-out: down to the flat, on your feet or not.
            float speed = new Vector2(vel.x, vel.z).magnitude, down = 0; pos.y = ground; for (float s = 0; speed > 0.8f && s < 12; s += Time.deltaTime) { float dt = Mathf.Min(Time.deltaTime, 0.05f); down += dt; speed = Mathf.MoveTowards(speed, 0, (stuck ? 5.5f : 9) * dt); var next = Footing(pos + fwd * speed * dt + Vector3.up * 0.6f); if (SkiHits(next)) break; pos = next; Pose(pos, fwd, stuck ? 12 : 80, stuck ? 0 : Mathf.Sin(down * 6)); if (!stuck) skiSpray.Emit(5); skiSpray.transform.position = pos; PalmCam(pos + Vector3.up * 1.2f, yaw - 38, 12, 9); yield return null; }
            ShowSteer(false); Destroy(gear.gameObject); body.localRotation = Quaternion.identity; Save.skiRuns++; Save[Need.Fun] += 35 + metres * 0.2f; Save[Need.Energy] -= 4; EndPalmGame(Spot(pos, 0.5f, false), yaw); westAir = metres;
        }

        // ---------- Tests ----------

        /// Test tour "westski": up every lift and down again with nobody's hands on it, and off all three jumps.
        IEnumerator WestSkiTour(Func<string, float, IEnumerator> snap, Action<string> note)
        {
            var land = Abroad.Coast; westSteps.Clear(); westSteps.Push(BuildWest(land)); while (!westWhole && Advance(westSteps)) { } Abroad.Here = land; Save.abroad = "west"; land.Root.gameObject.SetActive(true); You.ResetAll(); You.Grid = null;
            Save.skiPass = true; if (InCar) ExitCar(); int bad = 0;
            for (int i = 0; i < WestLifts; i++)
            {
                var (name, a, b, _) = West.Lifts[i]; var foot = West.W(a.x - 0, West.Ground(a.x, a.y), a.y); Abroad.Feet = foot.y; You.Place(Spot(foot, 0.5f, false), 0); Hud.CloseModal(); Rig.Bounds = Town.CamBounds; Rig.Mode = CameraRig.View.Overview; Rig.Snap(); WestRush(foot, 200); westSkiAt = 0; for (int f = 0; f < 90 && westLiftThings[i] == null; f++) yield return null;
                if (westLiftThings[i] == null) { bad++; note("FAIL  " + name + ": nothing to tap at its foot"); continue; } if (i % 3 == 0) yield return snap($"264{i}-lift-foot-{i}", 1);
                for (int how = 1; how <= (i == HowelsenLift ? 5 : 1); how++)
                {
                    if (how == 2 && i == HowelsenLift) continue; int kind = i % 2 == 1 && how == 1 ? 2 : how; westAir = 0; westFalls = 0; float t = 0; var from = West.W(b.x, West.Ground(b.x, b.y), b.y); StartCoroutine(WestLift(i, kind)); yield return null; int shot = 0; float top = 0; Vector3 low = from;
                    westSkiSpeed = 0; while (palmBusy && t < 260) { t += Time.deltaTime; top = Mathf.Max(top, westSkiSpeed); if (shot == 0 && t > 4) { shot++; yield return snap($"265{i}-on-the-lift-{i}-{how}", 0); } else if (shot == 1 && westSkiSpeed > (how > 2 ? 14 : 8)) { shot++; yield return snap($"266{i}-going-down-{i}-{how}", 0); } else yield return null; }
                    low = MePos; float drop = from.y - low.y; bool ok = !palmBusy && (how > 2 ? westAir > 15 : drop > (from.y - foot.y) * 0.7f && westFalls < 3); if (!ok) bad++; note($"{(ok ? "PASS" : "FAIL")}  {name} {(how > 2 ? "jump " + (how - 2) + ": " + westAir.ToString("0.0") + " m" : "run: down " + drop.ToString("0") + " of " + (from.y - foot.y).ToString("0") + " m, " + Flat(low - foot).magnitude.ToString("0") + " m from the foot, falls " + westFalls)}, {t:0} s, top speed {top:0} m/s"); westSkiSpeed = 0; if (palmBusy) yield break;
                }
            }
            note(bad == 0 ? "ALL GOOD" : bad + " wrong");
        }
    }
}

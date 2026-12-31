using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// What the story does on the ranch: a horse you swing up on and ride like you'd drive (Beast.cs), somebody riding beside you,
    /// a race on horseback, longhorns that move off when you come close, and eight seconds on a bull.
    public partial class Life
    {
        Car steed; GameObject stirrup; Thing stirrupThing;
        bool OnHorse => InCar && steed != null && MyCar == steed;

        // ---------- Up and down ----------

        Vector3 SteedSide() { var t = steed.transform; foreach (float x in new[] { -1.15f, 1.15f, -1.8f, 1.8f }) { var p = t.position + t.right * x; if (Town.Walkable(Flat(p))) return Footing(p); } return Spot(t.position, 0.4f); }

        /// Your horse stands there. Walk up to it and swing into the saddle.
        IEnumerator SaddleUp(Vector3 at, float yaw, string text, string place)
        {
            if (OnHorse) yield break; pilot = Pilot.None; Goal("barn", text, at, place); while (FarFrom(at) > 90) yield return null;
            if (steed == null) { at = Spot(at, 1.4f, false); steed = Mine_(Car.Spawn(Town.transform, Beast.Mount, at, yaw)); } MarkNear(at, 8); goalAt = at; ShowWay(); yield return MountUp(text);
        }

        IEnumerator MountUp(string text)
        {
            bool up = false; if (stirrup == null) { stirrup = Prop("Stirrup", steed.transform.position, 0); stirrupThing = StoryReachable(stirrup, "horse", "Your horse", steed.transform.position, 0); } bool sled = steed.GetComponent<Beast>() == null; stirrupThing.Title = sled ? "The snowmobile" : "Your horse";
            stirrupThing.Acts.Clear(); stirrupThing.Add(new Act { Name = sled ? "Get on" : "Swing up", Minutes = 0, Blocked = s => InFight ? "Not while they're shooting" : null, OnDone = l => up = true });
            { var side = SteedSide(); stirrup.transform.SetPositionAndRotation(steed.transform.position, steed.transform.rotation); stirrupThing.Stand = side; stirrupThing.Face = Yaw(side, steed.transform.position); stirrupThing.Touch = steed.transform.position + Vector3.up * 1.4f; stirrup.SetActive(true); }
            GoalText(text); goalAt = steed.transform.position; pilot = Pilot.Use; pilotUse = "horse"; while (!up) { if (InCar) { yield return null; continue; } yield return null; } pilot = Pilot.None; BoardHorse();
        }

        void BoardHorse()
        {
            if (InCar || boating || steed == null) return; stirrup.SetActive(false); boatOld = MyCar; MyCar = steed; boating = true; steed.Fuel = 100; EnterCar(); if (!OnHorse) return; var b = steed.GetComponent<Beast>(); if (b == null) { BoardSled(); return; } var l = You.Look;
            b.Seat(l.Model, l.Skin, l.Hair, l.Top, l.Bottom, l.Under, l.Socks, l.Shoes, "#C9AE82"); b.Loud = 0.75f; Mochi.Ride(steed.transform, b.Perch); Dash.Bike(true, "REAR UP");
        }

        void OffHorse() { if (OnHorse) { MyCar.Stop(); ExitCar(); } }

        void SteedTick() { if (steed == null) return; var b = steed.GetComponent<Beast>(); if (OnHorse) steed.Fuel = 100; else if (b != null && b.Rider != null) { b.Empty(); b.Loud = 0; b.Graze = true; } if (b == null) { if (!OnHorse && steed.TryGetComponent<SledSeat>(out var s)) s.Empty(); return; } if (OnHorse) b.Graze = false; }

        // ---------- Others on horseback ----------

        class Cowhand { public Beast B; public Vector3 To; public float V, Top, Turn; }

        Cowhand OnHorseback(Who w, Vector3 at, float yaw, int coat, string felt = "#6B4A30") { at = Spot(at, 1, true); var b = Mine_(Beast.Spawn(Town.transform, Beast.Kind.Horse, at, yaw, coat, true)); b.Seat(w.Model, w.Skin, w.Hair, w.Top, w.Bottom, -1, -1, -1, felt); return new Cowhand { B = b, To = at, Top = 6 }; }

        /// One step towards where it's headed, round what's in the way.
        void Canter(Cowhand h, float dt)
        {
            if (h.B == null || dt <= 0) return; var t = h.B.transform; var to = Flat(h.To - t.position); float d = to.magnitude, want = d < 1.6f ? 0 : Mathf.Min(h.Top, 1.5f + d * 0.8f), yaw = t.eulerAngles.y, aim = d < 1 ? yaw : Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
            bool Open(float a, float far) { var p = t.position + Quaternion.Euler(0, a, 0) * Vector3.forward * far; return !Abroad.CarBlocked(new Vector2(p.x, p.z), false); }
            if (h.V > 0.3f || want > 0) foreach (float off in new[] { 0f, 18, -18, 38, -38, 62, -62, 95, -95 }) if (Open(aim + off, 3) && Open(aim + off, 7)) { aim += off; break; }
            float turn = Mathf.DeltaAngle(yaw, aim); h.Turn = Mathf.MoveTowards(h.Turn, Mathf.Clamp(turn * 3, -120, 120), dt * 420); if (Mathf.Abs(turn) > 50) want = Mathf.Min(want, 3.4f); h.V = Mathf.MoveTowards(h.V, want, dt * (want < h.V ? 7 : 4.6f)); t.rotation = Quaternion.Euler(0, yaw + h.Turn * dt * Mathf.Clamp01(h.V), 0); t.position = Footing(t.position + t.forward * h.V * dt); h.B.Speed = h.V; h.B.Graze = h.V < 0.1f; h.B.Loud = Mathf.Clamp01(1.1f - Flat(t.position - MePos).magnitude / 34) * 0.4f;
        }

        /// Ride somewhere, stop by stop, with somebody riding beside you.
        IEnumerator RideTo(Vector3[] stops, string place, string text, Who with, int coat, string start, string[] talk)
        {
            var side = with == null ? null : OnHorseback(with, steed.transform.position + steed.transform.right * 3.4f, steed.transform.eulerAngles.y, coat); if (start != null) StoryLine(with, start); float chat = Time.time + 13, off = 0; int said = 0, n = 0; pilot = Pilot.Horse; Goal("barn", text, stops[0], place);
            while (true)
            {
                if (!OnHorse && !dying) { if (off == 0) { off = Time.time; yield return MountUp("Back on your horse"); off = 0; pilot = Pilot.Horse; Goal("barn", text, stops[n], place); } }
                if (FarFrom(stops[n]) < 13) { if (++n == stops.Length) break; Sfx("ui_open_002", 0.4f); Goal("barn", text, stops[n], place); }
                if (side != null)
                {
                    // Beside you and a little ahead, so you can hear each other.
                    var me = MyCar.transform; var way = Flat(stops[n] - me.position).normalized; float lead = Vector3.Dot(Flat(side.B.transform.position - me.position), way); side.To = me.position + way * (MyCar.Speed > 1 ? 26 : 5) + Right(way) * 3.6f; side.Top = Mathf.Clamp(MyCar.Speed + (lead > 7 ? -2.5f : lead < 1 ? 3 : 0), 0, 16); if (MyCar.Speed < 0.6f && lead > 2) side.Top = 0; Canter(side, Time.deltaTime);
                }
                if (talk != null && Time.time > chat && said < talk.Length) { var l = talk[said++]; chat = Time.time + LineTime(l) + 7; StoryLine(with, l); } yield return null;
            }
            pilot = Pilot.None; ClearWaypoint(false, true); GoalText("Whoa. Pull her up"); while (OnHorse && Mathf.Abs(MyCar.Speed) > 0.9f) { if (storyTest) MyCar.Stop(); yield return null; } yield return Hold_(0.4f); OffHorse(); if (side != null) { side.Top = 0; side.B.Speed = 0; } yield return Hold_(0.6f);
        }

        // ---------- A race on horseback ----------

        GameObject Flags(Vector3 at, float yaw, bool finish)
        {
            var g = Prop("Race flags", Footing(at), yaw); var t = g.transform; var wood = Shapes.Mat(Shapes.Hex("#8A6A4C"), 0.2f); var red = Shapes.Glow(Shapes.Hex(finish ? "#FFFFFF" : "#FFB02E")); foreach (int s in new[] { -1, 1 }) { Shapes.Cylinder(t, new Vector3(s * 6, 2.1f, 0), new Vector3(0.14f, 2.1f, 0.14f), wood, "Pole"); for (int i = 0; i < 3; i++) Shapes.Box(t, new Vector3(s * (6 + 0.35f + i * 0.5f), 3.8f - i * 0.05f, 0), new Vector3(0.5f, 0.75f - i * 0.18f, 0.03f), red, "Flag"); }
            if (finish) { Shapes.Box(t, new Vector3(0, 4.3f, 0), new Vector3(12, 0.6f, 0.05f), Shapes.Mat(Shapes.Hex("#F1ECE0"), 0.2f), "Banner"); for (int i = 0; i < 12; i++) Shapes.Box(t, new Vector3(-5.5f + i, 4.3f + (i % 2 == 0 ? 0.15f : -0.15f), 0), new Vector3(1, 0.3f, 0.07f), Shapes.Mat(Shapes.Hex("#17181A"), 0.2f), "Check"); } return g;
        }

        IEnumerator HorseRace(Vector3[] gates, string start, Who[] rivals, string lost)
        {
            float yaw = Yaw(gates[0], gates[1]); var f = Quaternion.Euler(0, yaw, 0) * Vector3.forward; yield return SaddleUp(gates[0], yaw, "Get on your horse", start); MyCar.Stop(); MyCar.transform.SetPositionAndRotation(Footing(gates[0]), Quaternion.Euler(0, yaw, 0)); string[] hats = { "#22252B", "#E9E2D0", "#6B4A30" }; var run = new List<(Cowhand h, int gate, float feel)>();
            for (int i = 0; i < rivals.Length; i++) { var h = OnHorseback(rivals[i], gates[0] + Right(f) * (2.6f * ((i & 1) == 0 ? 1 : -1) * (i / 2 + 1)), yaw, i + 2, hats[i % 3]); h.To = h.B.transform.position; run.Add((h, 1, i * 2.1f)); } ClearWaypoint(false, true); Goal("horse", "Wait for the flag"); Rig.Snap();
            for (int n = 3; n > 0; n--) { Hud.Say(n.ToString(), Hud.Gold, 0.9f); Sfx("ui_select_003", 0.7f); for (float t = 0; t < 1; t += Time.deltaTime) { if (OnHorse) MyCar.Stop(); yield return null; } } Hud.Say("GO!", Hud.Mint, 1); PlayClip(Beast.Sound("cheer_1"), 0.6f); int mine = 1, last = gates.Length - 1, shown = 0; GameObject arch = Flags(gates[1], yaw, last == 1); pilot = Pilot.Horse; Goal("racing-car", "Through the flags", gates[1], "Flags 1");
            while (true)
            {
                if (!OnHorse && !dying) { StoryFail("You got off your horse"); yield return null; } float left = FarFrom(gates[mine]), dt = Time.deltaTime; int place = 1;
                if (left < 9) { Sfx("ui_open_002", 0.7f); Drop(arch); storyThings.Remove(arch); if (mine == last) break; mine++; arch = Flags(gates[mine], Yaw(gates[mine - 1], gates[mine]), mine == last); goalAt = gates[mine]; goalName = mine == last ? "The finish" : "Flags " + mine; ShowWay(); left = FarFrom(gates[mine]); }
                for (int i = 0; i < run.Count; i++)
                {
                    var (h, gate, feel) = run[i]; float their = Flat(h.B.transform.position - gates[gate]).magnitude; if (their < 8) { if (gate == last) { StoryFail(rivals[i].Name.Split(' ')[0] + " won. " + lost); yield return null; continue; } gate++; their = Flat(h.B.transform.position - gates[gate]).magnitude; run[i] = (h, gate, feel); }
                    bool ahead = gate > mine || gate == mine && their < left; if (ahead) place++; float gap = gate == mine ? left - their : ahead ? 60 : -60; h.To = gates[gate] + Right(Flat(gates[gate] - gates[gate - 1]).normalized) * (i * 3 - 1.5f); h.Top = Mathf.Clamp(12.6f + Mathf.Sin(Time.time * 0.35f + feel) * 1.1f - gap * 0.045f, 9.5f, 15.2f); Canter(h, dt);
                }
                if (place != shown || Time.frameCount % 20 == 0) { shown = place; chipText.text = (mine == last ? "To the finish" : "Flags " + mine + " of " + last) + "   " + (place == 1 ? "1st" : place == 2 ? "2nd" : place == 3 ? "3rd" : place + "th"); } if (place > 1 && mine > last / 2 + 1) Tale.style = false; yield return null;
            }
            pilot = Pilot.None; ClearWaypoint(false, true); Hud.Say("You won!", Hud.Mint, 2.5f); PlayClip(Beast.Sound("cheer_0"), 0.7f); for (float t = 0; t < 2.4f; t += Time.deltaTime) { foreach (var (h, _, _) in run) { h.Top = Mathf.Max(0, 9 - t * 4); Canter(h, Time.deltaTime); } if (storyTest && t > 1 && OnHorse) MyCar.Stop(); yield return null; }
            GoalText("Whoa. Pull her up"); while (OnHorse && Mathf.Abs(MyCar.Speed) > 0.9f) yield return null; OffHorse(); foreach (var (h, _, _) in run) h.B.Speed = 0; yield return Hold_(0.6f);
        }

        // ---------- Longhorns ----------

        class Cow_ { public Beast B; public Vector3 V, Pen; public bool In, Lost; public float Still; }
        readonly List<Cow_> herd = new List<Cow_>(); float mooAt; Vector3 pilotPush;

        /// Moves a herd along a way, from its first point to its last. They go away from you and along the way when you come close.
        IEnumerator Herd(Vector3[] way, int count, float room, string text, string place, Who with, int coat, string start, string[] talk)
        {
            herd.Clear(); var end = way[way.Length - 1]; for (int i = 0; i < count; i++) { float a = i * 2.4f, q = Mathf.Sqrt(i + 0.5f) * 2.5f; var at = Spot(way[0] + new Vector3(Mathf.Cos(a) * q, 0, Mathf.Sin(a) * q), 0.7f); float p = i * 2.4f, r = Mathf.Min(room - 3, Mathf.Sqrt(i + 0.5f) * 2.7f); herd.Add(new Cow_ { B = Mine_(Beast.Spawn(Town.transform, Beast.Kind.Longhorn, at, i * 77 % 360, i * 5 + 1)), Pen = end + new Vector3(Mathf.Cos(p) * r, 0, Mathf.Sin(p) * r) }); }
            var side = with == null ? null : OnHorseback(with, steed.transform.position + steed.transform.right * 3.4f, steed.transform.eulerAngles.y, coat); if (start != null) StoryLine(with, start); Goal("barn", text, way[0], place); while (FarFrom(way[0]) > 34) { if (side != null) { side.To = MePos + Right(MyCar.transform.forward) * 4 + MyCar.transform.forward * 8; side.Top = 14; Canter(side, Time.deltaTime); } HerdTick(way, Time.deltaTime, room); if (!OnHorse && !dying) yield return MountUp("Back on your horse"); pilot = Pilot.Horse; yield return null; }
            float chat = Time.time + 9; int said = 0, shown = -1; bool warned = false; ClearWaypoint(false, true); goalAt = end; goalName = place; ShowWay();
            while (true)
            {
                HerdTick(way, Time.deltaTime, room); int inside = 0; var mid = Vector3.zero; int still = 0; Cow_ stray = null; foreach (var c in herd) { if (c.In) inside++; else { mid += c.B.transform.position; still++; if (c.Lost) stray = c; } } if (still == 0) break; mid /= still; pilot = Pilot.Horse; pilotPush = mid - WayAhead(way, mid) * 9;
                if (inside != shown) { shown = inside; Goal("barn", text + "  " + inside + " of " + count, end, place); GoalBar(inside / (float)count, Hud.Mint); if (inside > 0) Sfx("ui_open_002", 0.4f); }
                if (stray != null && !warned) { warned = true; Tale.style = false; Hud.Say("One's wandering off. Ride round behind it", Hud.Gold, 2.4f); } else if (stray == null) warned = false;
                if (side != null) { var d = WayAhead(way, mid); side.To = mid - d * 11 + Right(d) * 8; side.Top = 9; Canter(side, Time.deltaTime); } if (!OnHorse && !dying) { yield return MountUp("Back on your horse"); shown = -1; }
                if (talk != null && Time.time > chat && said < talk.Length) { var l = talk[said++]; chat = Time.time + LineTime(l) + 8; StoryLine(with, l); } yield return null;
            }
            GoalBar(-1, default); pilot = Pilot.None; ClearWaypoint(false, true); Hud.Say("That's all of them!", Hud.Mint, 2.4f); PlayClip(Beast.Sound("moo_0"), 0.6f); GoalText("Whoa. Pull her up"); while (OnHorse && Mathf.Abs(MyCar.Speed) > 0.9f) { if (storyTest) MyCar.Stop(); HerdTick(way, Time.deltaTime, room); yield return null; } OffHorse(); storyWalk.Add(HerdRest(way, room)); yield return Hold_(0.6f);
        }

        IEnumerator HerdRest(Vector3[] way, float room) { while (herd.Count > 0) { HerdTick(way, Time.deltaTime, room); yield return null; } }

        /// Which way it goes on from there, and how far off the way that is.
        static Vector3 WayAhead(Vector3[] way, Vector3 p) => WayAhead(way, p, out _);
        static Vector3 WayAhead(Vector3[] way, Vector3 p, out float off)
        {
            off = 1e6f; int leg = 0; float on = 0; for (int i = 0; i + 1 < way.Length; i++) { var a = Flat(way[i]); var d = Flat(way[i + 1]) - a; float u = Mathf.Clamp01(Vector3.Dot(Flat(p) - a, d) / Mathf.Max(0.01f, d.sqrMagnitude)), q = (Flat(p) - a - d * u).magnitude; if (q < off - 0.01f) { off = q; leg = i; on = u; } }
            float left = 12; var at = Vector3.Lerp(Flat(way[leg]), Flat(way[leg + 1]), on); for (int i = leg; i + 1 < way.Length; i++) { var to = Flat(way[i + 1]); float len = (to - at).magnitude; if (len >= left || i + 2 == way.Length) { at = Vector3.MoveTowards(at, to, left); break; } left -= len; at = to; } var go = at - Flat(p); return go.magnitude < 0.5f ? Vector3.zero : go.normalized;
        }

        void HerdTick(Vector3[] way, float dt, float room)
        {
            if (dt <= 0 || herd.Count == 0) return; dt = Mathf.Min(dt, 0.1f); var me = Flat(MePos); var end = Flat(way[way.Length - 1]); var mean = Vector3.zero; var mid = Vector3.zero; int n = 0; foreach (var c in herd) if (c.B != null) { mean += c.V; mid += Flat(c.B.transform.position); n++; } if (n == 0) return; mean /= n; mid /= n;
            foreach (var c in herd)
            {
                if (c.B == null) continue; var t = c.B.transform; var p = Flat(t.position); var want = Vector3.zero; float top = 5.6f;
                if (c.In) { var home = Flat(c.Pen) - p; if (home.magnitude > 1.2f) want = home.normalized * Mathf.Min(1.7f, home.magnitude); }
                else
                {
                    var from = p - me; float d = from.magnitude, press = Mathf.Clamp01(1.15f - d / 17) * (InCar ? 1 : 0.6f); var on = WayAhead(way, p, out float off); c.Lost = off > 30; if (press > 0) want += (from.normalized * 0.75f + on * 0.85f) * Mathf.Lerp(1.4f, 6.4f, press); want += mean * (0.45f * Mathf.Clamp01(1.4f - (p - mid).magnitude / 22)); if ((p - mid).magnitude > 9 && mean.magnitude > 0.6f) want += (mid - p).normalized * 0.9f; if (off > 9 && press > 0) want += on * 1.6f;
                    if ((p - end).magnitude < room * 0.72f) { c.In = true; c.Lost = false; }
                }
                foreach (var o in herd) if (o != c && o.B != null) { var q = p - Flat(o.B.transform.position); float d = q.magnitude; if (d < 2.6f && d > 0.01f) want += q / d * (2.6f - d) * 1.5f; } if (InCar) { var q = p - me; float d = q.magnitude; if (d < 2.2f && d > 0.01f) want += q / d * (2.2f - d) * 5; }
                if (want.magnitude < 0.35f) want = Vector3.zero; want = Vector3.ClampMagnitude(want, top); c.V = Vector3.MoveTowards(c.V, want, dt * (want.sqrMagnitude > c.V.sqrMagnitude ? 5 : 3)); float v = c.V.magnitude; c.Still = v < 0.15f ? c.Still + dt : 0; c.B.Graze = c.Still > 1.5f + t.GetSiblingIndex() % 4;
                if (v > 0.15f)
                {
                    // It walks the way it faces, turning as it goes.
                    float aim = Mathf.Atan2(c.V.x, c.V.z) * Mathf.Rad2Deg; bool open = false; foreach (float a in new[] { 0f, 25, -25, 55, -55, 90, -90 }) { var q = t.position + Quaternion.Euler(0, aim + a, 0) * Vector3.forward * 1.8f; if (!Abroad.CarBlocked(new Vector2(q.x, q.z), false)) { aim += a; open = true; break; } }
                    float yaw = Mathf.MoveTowardsAngle(t.eulerAngles.y, aim, dt * 170), go = open ? v * Mathf.Clamp01(Vector3.Dot(Quaternion.Euler(0, yaw, 0) * Vector3.forward, Quaternion.Euler(0, aim, 0) * Vector3.forward) + 0.15f) : 0; t.rotation = Quaternion.Euler(0, yaw, 0); if (go > 0) t.position = Footing(t.position + t.forward * go * dt); c.B.Speed = go; c.B.Loud = Mathf.Clamp01(1 - (t.position - MePos).magnitude / 26) * 0.12f;
                }
                else c.B.Speed = 0;
            }
            if (Time.time > mooAt) { mooAt = Time.time + UnityEngine.Random.Range(3f, 8f); var c = herd[UnityEngine.Random.Range(0, herd.Count)]; if (c.B != null) PlayClip(Beast.Sound(UnityEngine.Random.value < 0.6f ? "moo_0" : "moo_1"), Mathf.Clamp01(1 - (c.B.transform.position - MePos).magnitude / 60) * 0.45f); }
        }

        // ---------- Eight seconds ----------

        bool bullOn; Beast bull; float bullNear, bullFov; Vector3 bullDown; float bullYaw;

        void BullUp(Vector3 at, float yaw)
        {
            You.ResetAll(); You.gameObject.SetActive(false); bullOn = true; bullNear = Rig.Cam.nearClipPlane; bullFov = Rig.Cam.fieldOfView; Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null; bullDown = at; bullYaw = yaw; var l = You.Look; bull.Seat(l.Model, l.Skin, l.Hair, l.Top, l.Bottom, l.Under, l.Socks, l.Shoes, "#C9AE82");
        }

        /// Off it, one way or the other, and on your feet in the dirt.
        void BullOver()
        {
            if (!bullOn) return; bullOn = false; CrowdBob.Wild = 0; if (bull != null) { bull.Empty(); bull.Buck = 0; } Rig.Cam.nearClipPlane = bullNear; Rig.Cam.fieldOfView = bullFov; You.gameObject.SetActive(true); You.Place(bullDown, bullYaw); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.ShoulderFrom(bullYaw); Rig.Snap();
        }

        void BullCamera(float dt, bool cut)
        {
            var t = bull.transform; bullYaw = Mathf.MoveTowardsAngle(bullYaw, bullYaw + 14, dt * 14); var at = t.position + Vector3.up * 1.7f; var c = Rig.Cam.transform; var want = at + Quaternion.Euler(0, bullYaw, 0) * Vector3.back * 6.4f + Vector3.up * 0.7f; c.position = cut ? want : Vector3.Lerp(c.position, want, 1 - Mathf.Exp(-dt * 3.4f)); c.rotation = Quaternion.LookRotation(at - c.position + Vector3.up * (Mathf.PerlinNoise(Time.time * 7, 0) - 0.5f) * 0.12f); Rig.Cam.fieldOfView = 58; Rig.Cam.nearClipPlane = 0.2f; Rig.Focus = t.position; Rig.Yaw = c.eulerAngles.y;
        }

        /// Stay on. The stick is your weight: lean against the way you're sliding. Thrown? You get up and go again.
        IEnumerator BullRide(Beast b, Vector3 chute, float chuteYaw, Vector3 middle, float ring, float seconds, Vector3 rail, Action<float> gate)
        {
            bull = b; int tries = 0; bool climb;
            while (true)
            {
                b.transform.SetPositionAndRotation(chute, Quaternion.Euler(0, chuteYaw, 0)); b.Buck = 0; b.Speed = 0; climb = false; gate(0); CrowdBob.Wild = 0; var g = Prop("Bull", chute, chuteYaw); var on = StoryReachable(g, "bull", "The bull", rail, Yaw(rail, chute)); on.Stand = rail; on.Add(new Act { Name = tries == 0 ? "Climb on" : "Climb back on", Minutes = 0, OnDone = l => climb = true });
                Goal("crown", tries == 0 ? "Climb onto the bull" : "Climb back on"); pilot = Pilot.Room; pilotSpot = rail; pilotUse = "bull"; while (!climb) { if (!SkyFight) { StoryFail("You walked out on the bull"); yield return null; } yield return null; } Drop(g); storyThings.Remove(g); pilot = Pilot.Bull; pilotSpot = null; BullUp(rail, chuteYaw + 200); BullCamera(0, true); CrowdBob.Wild = 1;
                Goal("crown", "The stick is your weight. Lean against the slide"); for (float t = 0; t < 2.2f; t += Time.deltaTime) { b.BuckAt = 0.5f; b.Buck = 0.08f + 0.05f * Mathf.Sin(t * 11); BullCamera(Time.deltaTime, false); yield return null; } Hud.Say("Out of the chute!", Hud.Gold, 1.2f); PlayClip(Beast.Sound("cheer_1"), 0.6f); PlayClip(Beast.Sound("moo_1"), 0.7f);
                float s = 0, sv = 0, clock = 0, yaw = chuteYaw, spin = 0, spinTo = 0, spinAt = 0, steady = 0, wild = Mathf.Max(0.62f, 1 - tries * 0.13f), told = 0; bool off = false; var pos = chute; b.BuckAt = 0;
                while (clock < seconds)
                {
                    float dt = Mathf.Min(Time.deltaTime, 0.05f); clock += dt; gate(Mathf.Clamp01(clock * 4)); float hard = Mathf.Lerp(0.55f, 1, clock / seconds) * wild, before = b.BuckAt; b.Buck = Mathf.MoveTowards(b.Buck, 0.72f + 0.28f * clock / seconds, dt * 2); b.BuckAt += dt * Mathf.Lerp(1.15f, 1.5f, clock / seconds);
                    if (Mathf.Floor(before) != Mathf.Floor(b.BuckAt)) { sv += (UnityEngine.Random.value < 0.5f ? -1 : 1) * UnityEngine.Random.Range(0.7f, 1.5f) * hard; Haptics.Hit(0.5f); PlayClip(CarSound.Any("thud"), 0.35f); for (int i = 0; i < 2; i++) PlayClip(Beast.Sound("hoof_" + UnityEngine.Random.Range(0, 8)), 0.8f); Bullets.Burst(b.transform.position, Vector3.up, Vector3.up, Bullets.Kind.Soft, 3); }
                    if (clock > spinAt) { spinAt = clock + UnityEngine.Random.Range(1.1f, 2.1f); spinTo = UnityEngine.Random.Range(50f, 150f) * (spinTo > 0 ? -1 : 1) * Mathf.Max(0.7f, wild); } spin = Mathf.MoveTowards(spin, spinTo, dt * 260); var out_ = Flat(middle - pos); if (clock > 0.8f) yaw += spin * dt; if (out_.magnitude > ring * 0.62f) yaw = Mathf.MoveTowardsAngle(yaw, Mathf.Atan2(out_.x, out_.z) * Mathf.Rad2Deg, dt * 200);
                    pos += Quaternion.Euler(0, yaw, 0) * Vector3.forward * (clock < 0.9f ? 5.5f : 2.6f) * dt; b.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
                    float stick = Shooting && storyTest ? Mathf.Clamp(-s * 3.2f - sv * 1.1f, -1, 1) : Hud.Busy ? 0 : Hud.Stick.Value.x; sv += (s * 2.3f + (Mathf.PerlinNoise(clock * 1.7f, tries * 9.1f) - 0.5f) * 4.2f * hard - Mathf.Clamp(spin, -90, 90) * 0.006f + stick * 5.2f) * dt; sv *= Mathf.Exp(-dt * 1.3f); s += sv * dt; steady += Mathf.Abs(s) * dt; b.Slide = s * 52;
                    if (Mathf.Abs(s) > 0.5f && Time.time > told) { told = Time.time + 0.9f; GoalText(s > 0 ? "Lean left!" : "Lean right!"); } GoalBar(clock / seconds, Mathf.Abs(s) > 0.55f ? Hud.Coral : Hud.Mint); chip.localScale = Vector3.one; chipFar.text = clock.ToString("0.0") + " s"; You.transform.position = new Vector3(pos.x, You.transform.position.y, pos.z); BullCamera(dt, false); if (Mathf.Abs(s) > 1) { off = true; break; } yield return null;
                }
                GoalBar(-1, default); b.Slide = 0; bullDown = new Vector3(pos.x, rail.y, pos.z) + Rig.Cam.transform.right * (s > 0 ? 1.8f : -1.8f);
                if (!off)
                {
                    int score = Mathf.Clamp(Mathf.RoundToInt(97 - steady / seconds * 40), 62, 97); pilot = Pilot.None; Hud.Say(seconds.ToString("0") + " seconds!  Score " + score, Hud.Gold, 3.4f); PlayClip(Beast.Sound("cheer_0"), 1); Sfx("jingle_skill", 0.7f); Haptics.Hit(0.4f); if (tries > 0) Tale.style = false; for (float t = 0; t < 2.6f; t += Time.deltaTime) { b.Buck = Mathf.Lerp(0.9f, 0.05f, t / 2.2f); b.BuckAt += Time.deltaTime * 1.1f; BullCamera(Time.deltaTime, false); yield return null; }
                    bullDown = new Vector3(pos.x, rail.y, pos.z) + b.transform.right * 1.6f; BullOver(); b.Buck = 0; CrowdBob.Wild = 1; storyWalk.Add(BullHome(b, chute)); yield return Hold_(2.4f); CrowdBob.Wild = 0; yield break;
                }
                // Thrown. The hat stays on, the pride doesn't.
                tries++; PlayClip(CarSound.Any("thud"), 1); Haptics.Hit(1); Hud.Say(clock.ToString("0.0") + " seconds. Dust yourself off", Hud.Coral, 2.6f); PlayClip(Beast.Sound("cheer_1"), 0.35f); BullOver(); Bullets.Burst(bullDown, Vector3.up, Vector3.up, Bullets.Kind.Soft, 8); for (float t = 0; t < 1.6f; t += Time.deltaTime) { b.Buck = Mathf.Lerp(0.9f, 0, t / 1.6f); b.BuckAt += Time.deltaTime * 1.3f; yield return null; }
                var dark = Dark("Again", false); for (float t = 0; t < 0.35f; t += Time.unscaledDeltaTime) { Shade(dark, t / 0.35f); yield return null; } Shade(dark, 1); You.ResetAll(); You.Place(rail + Vector3.left * 1.2f, 90); Rig.ShoulderFrom(90); Rig.Snap(); StartCoroutine(Lift(dark)); yield return null;
            }
        }

        IEnumerator BullHome(Beast b, Vector3 chute) { while (b != null && Flat(chute - b.transform.position).magnitude > 0.5f) { var d = Flat(chute - b.transform.position); b.transform.rotation = Quaternion.RotateTowards(b.transform.rotation, Quaternion.LookRotation(d), Time.deltaTime * 150); b.transform.position += b.transform.forward * Time.deltaTime * 1.8f; b.Speed = 1.8f; yield return null; } if (b != null) b.Speed = 0; }
    }

    /// Keeps a hat on somebody's head.
    [DefaultExecutionOrder(80)]
    public class HatOn : MonoBehaviour
    {
        Transform hat, head;
        public static void Put(Avatar a, string felt) { var h = a.gameObject.AddComponent<HatOn>(); h.hat = Beast.Hat(a.transform, felt); }
        void LateUpdate() { if (hat == null) return; if (head == null) { foreach (var t in GetComponentsInChildren<Transform>()) if (t.name == "Head") { head = t; break; } if (head == null) return; } var f = Quaternion.LookRotation(Vector3.ProjectOnPlane(transform.forward, Vector3.up), Vector3.Slerp(transform.up, Vector3.up, 0.3f)); hat.SetPositionAndRotation(head.position + f * new Vector3(0, 0.03f, 0.012f), f); }
    }
}

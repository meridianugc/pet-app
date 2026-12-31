using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// What the story does in the snow: a snowmobile you get on and ride like you'd drive, somebody riding beside you, Crane's
    /// people on sleds of their own behind you, a mountainside that comes down after you, and a storm you can't see through.
    /// Getting on and off is the ranch horse's (LifeStoryHorse.cs): for the story, `steed` is whichever of the two you're on.
    public partial class Life
    {
        /// Your sled stands there. Walk up to it and get on.
        IEnumerator SledUp(Vector3 at, float yaw, string text, string place)
        {
            if (OnHorse) yield break; pilot = Pilot.None; Goal("snowflake", text, at, place); while (FarFrom(at) > 90) yield return null;
            if (steed == null) { at = Spot(at, 1.6f, false); steed = Mine_(Car.Spawn(Town.transform, SledModels[0], at, yaw)); steed.SetUpSound(); steed.Running = false; } MarkNear(at, 8); goalAt = at; ShowWay(); yield return MountUp(text);
        }

        void BoardSled()
        {
            steed.SetUpSound(); if (!steed.TryGetComponent<SledSeat>(out var s)) s = steed.gameObject.AddComponent<SledSeat>(); var l = You.Look; s.Sit(steed.Body, l.Model, l.Skin, l.Hair, l.Top, l.Bottom, l.Under, l.Socks, l.Shoes); Mochi.Ride(steed.transform, s.Perch); Dash.Bike(false);
        }

        // ---------- Others on sleds ----------

        class Sledder { public Car C; public Vector3 To; public float V, Top, Turn, Off, Until, ShotAt; public bool Down; }
        readonly List<Sledder> sledders = new List<Sledder>();

        Sledder OnSled(string model, int skin, int hair, int top, int bottom, Vector3 at, float yaw, int look)
        {
            at = Spot(at, 1.2f, true); var c = Mine_(Car.Spawn(Town.transform, SledModels[look % SledModels.Length], at, yaw)); c.Ai = true; c.SetLights(true); c.gameObject.AddComponent<SledSeat>().Sit(c.Body, model, skin, hair, top, bottom, -1, -1, -1); return new Sledder { C = c, To = at, Top = 12 };
        }

        /// One step towards where it's headed, round what's in the way, tipped with the slope.
        void Glide(Sledder s, float dt)
        {
            if (s.C == null || dt <= 0) return; var t = s.C.transform; var to = Flat(s.To - t.position); float d = to.magnitude, yaw = t.eulerAngles.y, want = s.Down || d < 2 ? 0 : Mathf.Min(s.Top, 2 + d), aim = d < 1.5f || s.Down ? yaw : Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
            bool Open(float a, float far) { var p = t.position + Quaternion.Euler(0, a, 0) * Vector3.forward * far; return !Abroad.CarBlocked(new Vector2(p.x, p.z), false); }
            if (s.V > 0.3f || want > 0) foreach (float off in new[] { 0f, 14, -14, 30, -30, 52, -52, 85, -85 }) if (Open(aim + off, 4) && Open(aim + off, 9)) { aim += off; break; }
            float turn = Mathf.DeltaAngle(yaw, aim); s.Turn = Mathf.MoveTowards(s.Turn, Mathf.Clamp(turn * 3, -110, 110), dt * 420); if (Mathf.Abs(turn) > 50) want = Mathf.Min(want, 7); s.V = Mathf.MoveTowards(s.V, want, dt * (want < s.V ? 12 : 9)); yaw += s.Turn * dt * Mathf.Clamp01(s.V);
            var f = Quaternion.Euler(0, yaw, 0) * Vector3.forward; var at = Footing(t.position + f * s.V * dt); var fore = Footing(at + f * 1.3f) - Footing(at - f * 1.3f); var side = Footing(at + Right(f) * 0.6f) - Footing(at - Right(f) * 0.6f); if (Mathf.Abs(fore.y) > 3) fore = f; if (Mathf.Abs(side.y) > 1.6f) side = Right(f);
            s.C.Drive(at, Quaternion.LookRotation(fore, Vector3.Cross(fore, side)) * Quaternion.Euler(0, 0, s.Down ? 78 : -s.Turn * 0.12f), s.V, want < s.V - 1);
        }

        /// Crane's people on sleds: they come up behind you, shoot when they're close, and sooner or later one of them finds a tree.
        void SledderTick(float dt, Vector3 ahead)
        {
            if (!OnHorse) return; var me = MyCar.transform; var way = Flat(ahead - me.position).normalized; int up = 0;
            foreach (var s in sledders)
            {
                if (s.C == null) continue; float d = Flat(s.C.transform.position - me.position).magnitude;
                if (!s.Down && (Time.time > s.Until && d < 60 || Time.time > s.Until + 14)) { s.Down = true; var at = s.C.transform.position; for (int i = 0; i < 3; i++) Bullets.Burst(at + Vector3.up * (0.4f + i * 0.5f), Vector3.up, Vector3.up, Bullets.Kind.Stone, 3); if (s.C.TryGetComponent<SledSeat>(out var seat)) seat.Empty(); Sfx("impactPlate_light_000", 0.6f); Hud.Say(up == 0 && sledders.FindAll(x => !x.Down).Count == 0 ? "That's the last of them!" : "One of them found a tree!", Hud.Mint, 1.8f); }
                if (s.Down) { Glide(s, dt); continue; } up++; s.To = me.position - way * (7 + up * 4) + Right(way) * (s.Off + Mathf.Sin(Time.time * 0.7f + s.Off) * 4) + way * (d > 16 ? 14 : 0); s.Top = Mathf.Clamp(Mathf.Max(MyCar.Speed, 8) + (d > 45 ? 9 : d > 20 ? 4 : d < 9 ? -3 : 0), 6, 30); Glide(s, dt);
                if (d < 30 && Time.time > s.ShotAt) { s.ShotAt = Time.time + UnityEngine.Random.Range(1.6f, 3.4f); var f = s.C.transform.forward; var gun = Arms.Guns[Arms.OfType(Arms.Pistol, true)[0]]; var start = s.C.transform.position + Vector3.up * 1.3f + f * 0.9f; var aim = MePos + Vector3.up * 0.9f; bool hit = UnityEngine.Random.value < Mathf.Lerp(0.36f, 0.12f, d / 30); if (!hit) aim += UnityEngine.Random.insideUnitSphere * 1.8f; Shot(start, aim, gun, false); if (hit) { Hurt(6, aim); Tale.style = false; } }
            }
        }

        void Behind(int many, Vector3 back)
        {
            string[] body = { "Casual3_Male", "Casual_Bald", "Casual2_Male" }; for (int i = 0; i < many; i++) { var s = OnSled(body[i % 3], i % 4, i % 3, 1, 1, back + Quaternion.Euler(0, i * 77, 0) * Vector3.forward * (3 + i * 2.5f), Yaw(back, MePos), i + 1); s.Off = (i % 2 == 0 ? 1 : -1) * (4 + i * 1.6f); s.Until = Time.time + 16 + i * 9; s.ShotAt = Time.time + 4 + i; sledders.Add(s); }
            if (many > 0) Hud.Say("Sleds, behind you!", Hud.Coral, 2);
        }

        // ---------- Going somewhere ----------

        /// Ride somewhere, stop by stop. Somebody may ride beside you, and somebody else may not want you to get there.
        IEnumerator SledTo(Vector3[] stops, string place, string text, Who with = null, string start = null, string[] talk = null, int chasers = 0)
        {
            var side = with == null ? null : OnSled(with.Model, with.Skin, with.Hair, with.Top, with.Bottom, steed.transform.position + steed.transform.right * 3.4f, steed.transform.eulerAngles.y, 2); if (start != null && with != null) StoryLine(with, start); float chat = Time.time + 12, sent = Time.time + 6; int said = 0, n = 0; bool off = false; pilot = Pilot.Horse; Goal("snowflake", text, stops[0], place);
            while (true)
            {
                if (!OnHorse && !dying && !off) { off = true; yield return MountUp("Back on the snowmobile"); off = false; pilot = Pilot.Horse; Goal("snowflake", text, stops[n], place); }
                if (FarFrom(stops[n]) < 14) { if (++n == stops.Length) break; Sfx("ui_open_002", 0.4f); Goal("snowflake", text, stops[n], place); }
                if (chasers > 0 && Time.time > sent) { Behind(chasers, MePos - Flat(stops[n] - MePos).normalized * 34); chasers = 0; }
                if (side != null && OnHorse)
                {
                    var me = MyCar.transform; var way = Flat(stops[n] - me.position).normalized; float lead = Vector3.Dot(Flat(side.C.transform.position - me.position), way); side.To = me.position + way * (MyCar.Speed > 1 ? 30 : 4) + Right(way) * 4; side.Top = Mathf.Clamp(MyCar.Speed + (lead > 8 ? -4 : lead < 1 ? 4 : 0), 0, 28); if (MyCar.Speed < 0.6f && lead > 2) side.Top = 0; Glide(side, Time.deltaTime);
                }
                SledderTick(Time.deltaTime, stops[n]); if (talk != null && with != null && Time.time > chat && said < talk.Length) { var l = talk[said++]; chat = Time.time + LineTime(l) + 7; StoryLine(with, l); } yield return null;
            }
            foreach (var s in sledders) s.Until = 0; pilot = Pilot.None; ClearWaypoint(false, true); yield return SledStop(side); foreach (var s in sledders) if (s.C != null) s.Down = true; sledders.Clear();
        }

        IEnumerator SledStop(Sledder side)
        {
            GoalText("Stop the sled"); while (OnHorse && Mathf.Abs(MyCar.Speed) > 0.9f) { if (storyTest) MyCar.Stop(); if (side != null) { side.Top = MyCar.Speed; Glide(side, Time.deltaTime); } yield return null; } yield return Hold_(0.4f); OffHorse(); if (side != null) side.C.Drive(side.C.transform.position, side.C.transform.rotation, 0, false); yield return Hold_(0.5f);
        }

        // ---------- The mountain comes down ----------

        /// Get to the bottom before the snow does. It keeps up with you, and it doesn't get tired.
        IEnumerator Slide(Vector3[] stops, string place, string text)
        {
            var wall = Prop("Avalanche", MePos, 0); wall.AddComponent<SnowWall>().Make(); int n = 0; float gap = 74, bang = 0; bool off = false; pilot = Pilot.Horse; Goal("snowflake", text, stops[0], place); Hud.Say("The whole mountain's moving. GO!", Hud.Coral, 2.6f);
            while (true)
            {
                if (!OnHorse && !dying && !off) { off = true; yield return MountUp("Back on the snowmobile"); off = false; pilot = Pilot.Horse; Goal("snowflake", text, stops[n], place); }
                if (FarFrom(stops[n]) < 16) { if (++n == stops.Length) break; Goal("snowflake", text, stops[n], place); }
                float dt = Time.deltaTime, mine = OnHorse ? Mathf.Max(0, MyCar.Speed) * Mathf.Clamp01(Vector3.Dot(MyCar.transform.forward, Flat(stops[n] - MePos).normalized)) : 0, its = gap > 58 ? 25 : gap > 26 ? 18.5f : 14; if (storyTest) its = Mathf.Min(its, mine + 1.2f);
                gap = Mathf.Min(gap + (mine - its) * dt, 90); if (gap < 30) Tale.style = Tale.style && gap > 14; if (gap < 5) { StoryFail("The snow caught you"); yield return null; }
                var way = Flat(stops[n] - MePos).normalized; wall.transform.SetPositionAndRotation(Footing(MePos - way * (gap + 6)), Quaternion.LookRotation(way)); GoalBar(Mathf.Clamp01(gap / 80), gap > 34 ? Hud.Mint : Hud.Coral);
                if (Time.time > bang) { bang = Time.time + UnityEngine.Random.Range(1.6f, 3); ambience?.Thunder(Mathf.Clamp01(gap / 160)); Buzz(); } yield return null;
            }
            GoalBar(-1, default); pilot = Pilot.None; ClearWaypoint(false, true); float roll = 0; var stop = wall.transform.position; var on = Flat(MePos - stop).normalized; while (roll < 1) { roll += Time.deltaTime / 2.4f; if (wall == null) break; wall.transform.position = Footing(stop + on * Mathf.Lerp(0, Mathf.Max(0, gap - 22), 1 - (1 - roll) * (1 - roll))); wall.transform.localScale = new Vector3(1, Mathf.Lerp(1, 0.35f, roll), 1); yield return null; }
            if (wall != null && wall.TryGetComponent<SnowWall>(out var w)) w.Still = true; yield return SledStop(null);
        }

        // ---------- The storm ----------

        /// 0 is a clear day in the mountains, 1 is a whiteout: you see your hands and the next tree.
        float stormNow, stormTo;
        void Storm(float how) => stormTo = how;
        /// How far you see through it, and how thick it falls (PinecrestTick asks).
        bool StormView(out float near, out float far, out float falls) { stormNow = Mathf.MoveTowards(stormNow, StoryOn ? stormTo : 0, Time.deltaTime * 0.12f); float u = 1 - (1 - stormNow) * (1 - stormNow); near = Mathf.Lerp(500, 6, u); far = Mathf.Lerp(3500, 120, Mathf.Sqrt(u)); falls = stormNow * 1500; return stormNow > 0.01f; }
    }

    /// Somebody sitting on a snowmobile: feet on the boards, hands on the bars, leaning into it as it goes.
    public class SledSeat : MonoBehaviour
    {
        public Transform Perch { get; private set; }
        Avatar rider; Transform frame; Car car; readonly RiderRig bones = new RiderRig(); float lean, yawWas;

        public void Sit(Transform on, string model, int skin, int hair, int top, int bottom, int under, int socks, int shoes)
        {
            Empty(); car = GetComponent<Car>(); frame = on; if (Perch == null) { Perch = new GameObject("Perch").transform; Perch.SetParent(on, false); Perch.localPosition = new Vector3(0, 0.86f, -0.95f); }
            rider = Avatar.Spawn(on, model, skin, hair, top, bottom, "Rider", under, socks, shoes); rider.AutoLook = false; rider.Fade = 1000; rider.Play("sitdown"); rider.Freeze("sitdown"); bones.Find(rider); yawWas = transform.eulerAngles.y; Pose(0);
        }
        public void Empty() { if (rider != null) Destroy(rider.gameObject); rider = null; }
        void LateUpdate() { if (rider != null) Pose(Time.deltaTime); }

        void Pose(float dt)
        {
            if (rider.Current != "sitdown") rider.Freeze("sitdown"); if (!bones.Ready) bones.Find(rider); var b = rider.Body; if (b == null) return; float yaw = transform.eulerAngles.y, turn = dt > 0 ? Mathf.Clamp(Mathf.DeltaAngle(yawWas, yaw) / dt, -120, 120) : 0; yawWas = yaw; lean = Mathf.Lerp(lean, -turn * 0.16f, 1 - Mathf.Exp(-dt * 6)); float v = car != null ? Mathf.Abs(car.Speed) : 0;
            b.localPosition = new Vector3(-lean * 0.006f, 0.95f, -0.42f); b.localRotation = Quaternion.Euler(0, 0, lean); Vector3 Grip(int e) => frame.TransformPoint(new Vector3(e * 0.33f, 1.02f, 0.16f));
            bones.Lean(frame, 10 + Mathf.Clamp(v, 0, 22) * 0.9f, Grip(-1), Grip(1)); foreach (int e in new[] { -1, 1 }) { bones.Leg(e, frame, frame.TransformPoint(new Vector3(e * 0.4f, 0.72f, 0.12f)), 0.7f); bones.Hand(e, frame, Grip(e), 0.3f, 0.6f); }
        }
    }

    /// Snow coming down a mountain: a front of tumbling lumps sixty metres across, clouds of it standing up behind.
    public class SnowWall : MonoBehaviour
    {
        /// It has stopped, and lies there.
        public bool Still;
        readonly List<(Transform t, Vector3 at, float size, float speed, float off)> lumps = new List<(Transform, Vector3, float, float, float)>();

        public void Make()
        {
            var white = Shapes.Mat(Shapes.Hex("#F3F7FC"), 0.05f); var cloud = Shapes.Mat(new Color(0.96f, 0.98f, 1, 0.34f), 0); var rng = new System.Random(7); float R() => (float)rng.NextDouble();
            Transform One(string name, Material m) { var k = new Kit(); for (int i = 0; i < 5; i++) { float a = i * 1.257f, r = i == 0 ? 0 : 0.55f; k.Dome(m, new Vector3(Mathf.Cos(a) * r, i == 0 ? 0 : -0.15f, Mathf.Sin(a) * r), i == 0 ? 0.8f : 0.5f, i == 0 ? 0.85f : 0.55f, 11, 5); } var g = new GameObject(name).transform; g.SetParent(transform, false); k.Build(g, name, false, true); return g; }
            var lump = One("Lump", white); var puff = One("Cloud", cloud);
            for (int i = 0; i < 44; i++) { bool front = i < 26; var t = i == 0 ? lump : i == 26 ? puff : Instantiate((front ? lump : puff).gameObject, transform).transform; float x = front ? (i - 12.5f) * 2.5f : (i - 34.5f) * 3.6f; lumps.Add((t, new Vector3(x + R() * 1.5f, front ? 0 : 3 + R() * 5, (front ? -R() * 7 : -8 - R() * 9) - x * x * 0.006f), front ? 2.4f + R() * 2.6f : 6 + R() * 5, 1.6f + R() * 1.8f, R() * 7)); }
            Update();
        }

        void Update()
        {
            foreach (var (t, at, size, speed, off) in lumps) { if (t == null) continue; float u = Still ? off : Time.time * speed + off, bob = Mathf.Abs(Mathf.Sin(u)); t.localPosition = at + new Vector3(Mathf.Sin(u * 0.7f) * 0.8f, bob * size * 0.35f - 0.4f, Mathf.Cos(u) * 1.2f); t.localRotation = Quaternion.Euler(Still ? 0 : u * 22 % 40 - 20, off * 50, 0); t.localScale = Vector3.one * size * (0.8f + 0.25f * bob); if (Still && at.y > 1) t.localScale = Vector3.zero; }
        }
    }
}

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Everywhere you can put a plane down on purpose: your own field, Maple International's three runways, the
    /// Mesa Airstrip up on its shelf, and a stretch of hard sand on Main Beach. Each has the four approach lights
    /// beside both ends while you fly, lights along the edges after dark, and a windsock that shows the wind you're
    /// really flying in. Also the fuel: a tank lasts about a quarter of an hour, and there's a pump at three of them.
    public partial class Life
    {
        class Strip
        {
            public string Name, Icon; public Vector3 A, B; public float Half, In; public bool Paved, Pump; public int Bonus;
            /// The way you land when you come in over end 0 (A) or end 1 (B).
            public Vector3 Way(int end) { var d = end == 0 ? B - A : A - B; d.y = 0; return d.normalized; }
            public float Yaw(int end) => Quaternion.LookRotation(Way(end)).eulerAngles.y;
            /// Where the wheels should meet it.
            public Vector3 Aim(int end) => (end == 0 ? A : B) + Way(end) * Mark[end];
            /// How far in the wheels should meet it from each end, and how steeply you come down to there.
            public readonly float[] Mark = new float[2], Glide = { Gentle, Gentle };
            /// The end with the easier way in.
            public int Easy => Glide[0] <= Glide[1] + 0.05f ? 0 : 1;
            public Vector3 Mid => (A + B) / 2;
            public float Long => Vector3.Distance(A, B);
            /// A second, shorter runway of the same airport. Nobody guides you onto it, but it counts.
            public (Vector3 a, Vector3 b, float half)? Old;
            public bool Over(Vector3 p, float pad = 0) => On(p, A, B, Half, pad) || Old is var (a, b, half) && On(p, a, b, half, pad);
            static bool On(Vector3 p, Vector3 a, Vector3 b, float half, float pad)
            {
                if (Mathf.Abs(p.y - a.y) > 3) return false;
                var d = (b - a).normalized; var r = p - a; float along = r.x * d.x + r.z * d.z, side = Mathf.Abs(r.x * d.z - r.z * d.x);
                return along > -pad && along < Vector3.Distance(a, b) + pad && side < half + pad;
            }
        }

        readonly List<Strip> strips = new List<Strip>(); int stripsFor = -1;
        const float BeachRunZ = -689, BeachRun0 = -80, BeachRun1 = 246;

        readonly List<Strip> awayStrips = new List<Strip>(); Abroad.Land awayStripsFor;
        /// The one runway of the country you're in.
        List<Strip> AwayStrips(Abroad.Land l)
        {
            if (awayStripsFor == l && awayStrips.Count > 0) return awayStrips; awayStripsFor = l; awayStrips.Clear(); var d = (l.RunwayB - l.RunwayA).normalized; Vector3 On1(Vector3 p) { p.y = Abroad.H(p.x, p.z); return p; }
            var s = new Strip { Name = l.Airport, Icon = "airplane-arrival", A = On1(l.RunwayA - d * 70), B = On1(l.RunwayB + d * 70), Half = 22, In = 200, Paved = true, Pump = true }; awayStrips.Add(s); for (int e = 0; e < 2; e++) WayIn(s, e); return awayStrips;
        }

        List<Strip> Strips()
        {
            if (Abroad.Here is Abroad.Land l && l.RunwayA != l.RunwayB) return AwayStrips(l); int t = FieldTier, key = t + (BeenTo(7) ? 8 : 0); if (stripsFor == key && strips.Count > 0) return strips;
            stripsFor = key; strips.Clear(); float my = Mtn.MesaH + 0.08f, mz = Mtn.Mesa.center.y - 5;
            strips.Add(new Strip { Name = FieldTiers[t].name, Icon = "airplane", A = V3(Town.FieldRunX, 0, RunZ0(t)), B = V3(Town.FieldRunX, 0, RunZ1(t)), Half = RunHalf(t), In = t >= 3 ? 180 : t >= 2 ? 110 : 45, Paved = t >= 2, Pump = true });
            strips.Add(new Strip { Name = "Maple International", Icon = "airplane-arrival", A = V3(PocketPet.Town.LongW0, 0, PocketPet.Town.LongZ), B = V3(PocketPet.Town.LongW1, 0, PocketPet.Town.LongZ), Half = 25, In = 200, Old = (V3(PocketPet.Town.RunwayW0, 0, PocketPet.Town.RunwayZ), V3(PocketPet.Town.RunwayW1, 0, PocketPet.Town.RunwayZ), 21), Paved = true, Pump = true, Bonus = 1500 });
            strips.Add(new Strip { Name = "Mesa Airstrip", Icon = "snow-capped-mountain", A = V3(Mtn.Mesa.xMin + 8, my, mz), B = V3(Mtn.Mesa.xMax - 8, my, mz), Half = 6, In = 12, Pump = true, Bonus = 4000 });
            strips.Add(new Strip { Name = "Main Beach", Icon = "beach-with-umbrella", A = V3(BeachRun0, 0, BeachRunZ), B = V3(BeachRun1, 0, BeachRunZ), Half = 5, In = 25, Bonus = 2500 });
            // The runway beside the hatch: only somebody who has been in Hangar Zero lands there on purpose.
            if (BeenTo(7)) strips.Add(new Strip { Name = "The hatch", Icon = "night-with-stars", A = V3(PocketPet.Town.SideW, 0, PocketPet.Town.SideS), B = V3(PocketPet.Town.SideW, 0, PocketPet.Town.SideN), Half = 21, In = 60, Paved = true, Bonus = 5000 });
            foreach (var s in strips) for (int e = 0; e < 2; e++) WayIn(s, e);
            return strips;
        }

        /// What stands under the way in decides how you come down: as gently as clears the hills and the headland. Where
        /// that would be steep, the mark moves down the runway, as long as there's room left to stop. (Up at the mesa you turn
        /// in over Red Mesa's valley, so only that much of the way counts.)
        void WayIn(Strip s, int e)
        {
            var d = s.Way(e); var from = e == 0 ? s.A : s.B; float best = 99, far = s.Long < 200 ? 240 : 420; float room = Mathf.Min(s.Long - 175, s.Long * 0.4f);
            for (float mark = s.In; mark <= Mathf.Max(s.In, room); mark += 8)
            {
                float need = Gentle; for (float back = 20; back <= far; back += 8) { var p = from + d * (mark - back); p.y = 400; need = Mathf.Max(need, Mathf.Atan2(FlyFloor(p) + Mathf.Min(9, back * 0.06f) - s.A.y, back) * Mathf.Rad2Deg); }
                if (need < best - 0.3f || best > 90) { best = need; s.Mark[e] = mark; s.Glide[e] = Mathf.Min(need, 9); } if (need < 5.2f) break;
            }
        }

        Strip StripAt(Vector3 p, float pad = 0) { foreach (var s in Strips()) if (s.Over(p, pad)) return s; return null; }

        /// Where each end's wheels should meet your own runway.
        Vector3 Aim(int end) => Strips()[0].Aim(end);

        // ---------- Lined up ----------

        /// How steeply you come down where nothing's in the way.
        const float Gentle = 4.2f;
        static int Whites(float angle, float glide) => angle > glide + 1.3f ? 4 : angle > glide + 0.5f ? 3 : angle > glide - 0.5f ? 2 : angle > glide - 1.3f ? 1 : 0;

        /// Lined up with one end of a runway, coming in. angle: how steeply you look down at it.
        bool Approach(out float angle, out Strip to, out int end)
        {
            angle = 0; end = 0; to = null; var f = flyer; float best = 1500;
            if (f == null || f.OnGround || FieldTier < 1 && !PlaneDark || flyAloft < 12) return false;
            foreach (var s in Strips()) for (int e = 0; e < 2; e++)
            {
                var d = s.Way(e); var r = s.Aim(e) - f.Pos; float away = r.x * d.x + r.z * d.z, side = Mathf.Abs(r.x * d.z - r.z * d.x);
                if (away < 25 || away > best || side > 40 + away * 0.35f || Mathf.Abs(Mathf.DeltaAngle(f.Yaw, s.Yaw(e))) > 40) continue;
                best = away; to = s; end = e; angle = Mathf.Atan2(f.Pos.y - s.A.y, away) * Mathf.Rad2Deg;
            }
            return to != null;
        }

        GameObject papiRoot, edgeRoot; readonly Renderer[,] papi = new Renderer[2, 4]; int papiShown = -1; Strip papiAt; readonly List<Transform> edges = new List<Transform>(); int edgeNext;

        /// Four real lamps beside each end of the runway you're nearest, and its edge lights at night.
        void PapiLights(bool on)
        {
            if (papiRoot != null) Destroy(papiRoot); papiRoot = null; papiShown = -1; papiAt = null; edges.Clear(); edgeRoot = null;
        }

        void PapiPlace(Strip s)
        {
            PapiLights(false); papiAt = s; papiRoot = new GameObject("Approach lights"); papiRoot.transform.SetParent(Town.transform, false); papiRoot.transform.position = Vector3.up * s.A.y;
            var housing = FM("#E8742A", 0.4f); var foot = FM("#5A6068");
            for (int e = 0; e < 2; e++)
            {
                // Always on the pilot's left, reading white from the outside in.
                var d = s.Way(e); var left = new Vector3(-d.z, 0, d.x); var turn = Quaternion.LookRotation(d);
                for (int i = 0; i < 4; i++)
                {
                    var p = s.Aim(e) + left * (s.Half + 5 + (3 - i) * 3.2f); p.y = s.A.y;
                    Shapes.Box(papiRoot.transform, p + Vector3.up * 0.45f, new Vector3(1.1f, 0.5f, 0.9f), housing, "Lamp housing").transform.rotation = turn; Shapes.Box(papiRoot.transform, p + Vector3.up * 0.12f, new Vector3(0.14f, 0.24f, 0.5f), foot, "Lamp foot").transform.rotation = turn;
                    papi[e, i] = Shapes.Ball(papiRoot.transform, p + Vector3.up * 0.5f - d * 0.4f, 0.85f, Shapes.Glow(Color.white), "Lamp").GetComponent<Renderer>();
                }
            }
            // Along both edges: warm white, green where it starts, red where it ends, as you see them coming in.
            edgeRoot = new GameObject("Edge lights"); edgeRoot.transform.SetParent(papiRoot.transform, false); edgeRoot.SetActive(false);
            var warm = Shapes.Glow(new Color(2.0f, 1.55f, 0.95f)); var green = Shapes.Glow(new Color(0.25f, 2.0f, 0.75f)); var way = s.Way(0); var over = new Vector3(way.z, 0, -way.x); int n = Mathf.Max(4, Mathf.RoundToInt(s.Long / 30));
            void Lamp(Vector3 p, Material m) { p.y = s.A.y + 0.3f; edges.Add(Shapes.Ball(edgeRoot.transform, p, 0.3f, m, "Edge light").transform); }
            for (int i = 0; i <= n; i++) foreach (int e in new[] { -1, 1 }) Lamp(s.A + way * (s.Long * i / n) + over * e * (s.Half + 1), warm);
            for (int q = -2; q <= 2; q++) { Lamp(s.A - way * 1.5f + over * q * s.Half / 2.5f, green); Lamp(s.B + way * 1.5f + over * q * s.Half / 2.5f, green); }
        }

        float FlyDark => Shader.GetGlobalFloat("_CityNight");

        void PapiTick()
        {
            Strip near = null; float best = 1e9f; foreach (var s in Strips()) { var r = s.Mid - flyer.Pos; r.y = 0; float d = r.sqrMagnitude * (s == papiAt ? 0.8f : 1); if (d < best) { best = d; near = s; } }
            if (near != papiAt || papiRoot == null) PapiPlace(near);
            var eye = Rig.Cam.transform.position; int code = 0; var white = Shapes.Glow(new Color(1.8f, 1.8f, 1.7f)); var red = Shapes.Glow(new Color(2.0f, 0.12f, 0.08f));
            for (int e = 0; e < 2; e++)
            {
                var d = near.Way(e); var r = near.Aim(e) - eye; float away = r.x * d.x + r.z * d.z; code = code * 5 + (away > 10 ? Whites(Mathf.Atan2(eye.y - near.A.y, away) * Mathf.Rad2Deg, near.Glide[e]) : 4);
                // From far off a lamp is still a bright dot, not a hundredth of a pixel.
                float size = Mathf.Clamp(r.magnitude * 0.0036f, 0.7f, 3.4f); for (int i = 0; i < 4; i++) papi[e, i].transform.localScale = Vector3.one * size;
            }
            On(edgeRoot, FlyDark > 0.35f);
            if (edgeRoot.activeSelf) for (int i = 0; i < 16 && edges.Count > 0; i++) { var t = edges[edgeNext = (edgeNext + 1) % edges.Count]; t.localScale = Vector3.one * Mathf.Clamp((t.position - eye).magnitude * 0.0028f, 0.3f, 3); }
            if (code == papiShown) return; papiShown = code;
            for (int e = 0; e < 2; e++) { int n = e == 0 ? code / 5 : code % 5; for (int i = 0; i < 4; i++) papi[e, i].sharedMaterial = i >= 4 - n ? white : red; }
        }

        // ---------- The wind ----------

        /// Test tours set this.
        Vector3? flyWindSet;

        /// Which way the air moves today, metres a second: a breeze most days, more when it rains, a gale in a storm.
        /// The same day always has the same wind, and it shifts a little by the hour.
        Vector3 AirWind()
        {
            if (flyWindSet is Vector3 set) return set;
            if (odd != null && (odd.Away || oddWind != Vector3.zero)) return oddWind; if (Shooting) return Vector3.zero;
            float Roll(float salt) => Mathf.Repeat(Mathf.Sin(Save.day * 53.17f + salt) * 24634.6345f, 1);
            float yaw = Roll(2.3f) * 360 + 25 * Mathf.Sin(Save.minute * 0.011f + Roll(8.8f) * 6), speed = 0.8f + 4.2f * Roll(4.9f) + 5 * Weather.Rain;
            speed *= 0.8f + 0.45f * Mathf.PerlinNoise(Time.time * 0.16f, 3.7f);
            return Quaternion.Euler(0, yaw, 0) * Vector3.forward * speed;
        }

        readonly List<Windsock> socks = new List<Windsock>(); float sockAt; Town stripsIn;

        /// The socks on the poles at the other fields (your own comes with the field), and what marks the sand.
        void SetUpStrips()
        {
            var t = Town.transform; float h = Mtn.MesaH; var m = Mtn.Mesa;
            socks.Add(Windsock.Put(t, V3(m.xMax - 10, h + 5.8f, m.yMax - 3))); foreach (var p in new[] { V3(-60, 5.8f, 1204), V3(662, 5.8f, 1204), V3(-66, 5.8f, 1000), V3(-160, 5.8f, 1612), V3(1440, 5.8f, 1612) }) socks.Add(Windsock.Put(t, p));
            // Main Beach: cones down the inland side of the hard sand, a sock on a driftwood pole, a board that says what it's for.
            foreach (float x in new[] { -160f, 1440 }) { var pole1 = new Kit(); pole1.Cyl(FM("#D9DCE0", 0.6f), V3(x, 0, 1612), 0.07f, 6, 8); pole1.Build(t, "Sock pole"); }
            var k = new Kit(); var orange = FM("#F2641E", 0.35f); var band = FM("#F6F4EC", 0.4f); var rubber = FM("#2A2B2E", 0.2f); var wood = PocketPet.Surf.Get("timber", "#A48A66", 1);
            for (float x = BeachRun0; x <= BeachRun1 + 1; x += (BeachRun1 - BeachRun0) / 9)
            {
                var p = V3(x, 0, BeachRunZ + 6.6f); k.Block(rubber, p, V3(0.44f, 0.05f, 0.44f), x * 7 % 30); k.Cyl(orange, p + V3(0, 0.05f, 0), 0.17f, 0.24f, 14, true, 0, 0.125f); k.Cyl(band, p + V3(0, 0.29f, 0), 0.125f, 0.13f, 14, false, 0, 0.09f); k.Cyl(orange, p + V3(0, 0.42f, 0), 0.09f, 0.22f, 14, true, 0, 0.035f);
            }
            var pole = V3(BeachRun0 - 6, 0, BeachRunZ + 9); k.Cyl(wood, pole, 0.09f, 6, 9); for (int i = 0; i < 3; i++) k.Tube(FM("#D8CBA8", 0.1f), pole + V3(-0.12f, 1.1f + i * 0.09f, 0), pole + V3(0.12f, 1.12f + i * 0.09f, 0), 0.105f, 9);
            foreach (int e in new[] { -1, 1 }) k.Block(wood, pole + V3(3.2f + e * 1.1f, 0, 0.8f), V3(0.12f, 1.75f, 0.12f)); k.Box(wood, pole + V3(3.2f, 1.35f, 0.8f), V3(2.6f, 0.95f, 0.07f)); k.Build(t, "Beach runway");
            Town.Sign(pole + V3(3.2f, 1.35f, 0.74f), 180, "PLANES LAND HERE", "#1F4E8C", 2.4f, 0.6f, t); FieldSolidForever(new Rect(pole.x - 0.2f, pole.z - 0.2f, 0.4f, 0.4f)); FieldSolidForever(new Rect(pole.x + 1.9f, pole.z + 0.7f, 2.6f, 0.25f));
            socks.Add(Windsock.Put(t, pole + V3(0, 5.8f, 0)));
        }
        void FieldSolidForever(Rect r) { Town.Solids.Add(r); Car.Solids.Add(r); }

        /// Every frame, cheaply: only a sock you could see moves.
        void SockTick()
        {
            if (Time.time < sockAt) return; sockAt = Time.time + 0.5f; if (stripsIn != Town) { stripsIn = Town; SetUpStrips(); } var w = AirWind(); var eye = Rig.Cam.transform.position;
            for (int i = socks.Count - 1; i >= 0; i--) { var s = socks[i]; if (s == null) { socks.RemoveAt(i); continue; } bool see = (s.transform.position - eye).sqrMagnitude < 700 * 700; if (s.enabled != see) s.enabled = see; s.Wind = w; }
        }

        // ---------- Fuel ----------

        float flyFuel = 1; float flyFuelTold;
        const float TankMinutes = 14;

        void FuelTick(float dt)
        {
            float was = flyFuel; flyFuel = Mathf.Max(0, flyFuel - dt * Thirst * (FitNow?.Thirst ?? 1) * (0.1f + 0.9f * flyer.Power) / (TankMinutes * 60)); flyer.Dry = flyFuel <= 0;
            if (was > 0.2f && flyFuel <= 0.2f) Hud.Say(PlaneDark ? "The tanks are getting low. Take her home." : "The tank's getting low. Find a runway with a pump.", Hud.Gold, 4);
            if (was > 0 && flyFuel <= 0) { Hud.Say("Out of fuel. Keep the nose down and glide her in.", Hud.Coral, 5); Haptics.Hit(0.6f); }
        }

        string PumpBlock(LifeSave s)
        {
            if (!OwnField) return "Not your plane"; if (s.planeFuel > 0.97f) return "The tank's full";
            var at = StripAt(planeOut ? planeAt : Strips()[0].Mid, 60); bool home = !planeOut || Town.FieldArea.Contains(new Vector2(planeAt.x, planeAt.z));
            return home || at != null && at.Pump ? s.money < FuelCost(s) ? "You can't pay for it" : null : "No pump out here. Hank can bring her home";
        }
        /// Forty gallons fills her up.
        static int FuelCost(LifeSave s) => Mathf.Max(5, Mathf.CeilToInt((1 - s.planeFuel) * 40 * 6.2f));

        void FillPlane()
        {
            int cost = FuelCost(Save); if (Save.money < cost) return; Save.money -= cost; Save.planeFuel = 1;
            Sfx("ui_confirmation_002", 0.5f); Toast("Forty gallons, right to the top. $" + cost.ToString("N0")); if (!Shooting) Save.Write();
        }

        // ---------- Down somewhere new ----------

        /// Rolled out on a runway that isn't yours: the first time at each one is worth something.
        void LandedAt(Strip s, float hard)
        {
            int i = Strips().IndexOf(s); if (i <= 0) return; int bit = 1 << i;
            if ((Save.stripsSeen & bit) != 0) return;
            Save.stripsSeen |= bit; Save.money += s.Bonus; Save.fieldEarned += s.Bonus; Sfx("jingle_skill", 0.6f);
            Toast("First landing at " + s.Name + "  ·  +$" + s.Bonus.ToString("N0"));
        }

        /// Round the ring at the top of the screen: where its arrow points.
        int flyGo;
        void NextGo() { flyGo = (flyGo + 1) % Strips().Count; if (flyGo == 0 && FieldTier < 1) flyGo = 1; Sfx("ui_click_002", 0.5f); Hud.Say(Strips()[flyGo].Name, Hud.Mint, 1.6f); }
        Strip GoStrip => flyJob?.Land != null ? flyJob.Land : Strips()[Mathf.Clamp(flyGo, 0, Strips().Count - 1)];
    }

    /// A windsock: five rings of cloth, one hung from the next. It swings to where the wind blows, lifts as it
    /// blows harder and hangs down on a still day.
    public class Windsock : MonoBehaviour
    {
        public Vector3 Wind;
        readonly Transform[] parts = new Transform[5]; float yaw, lift = 80;
        static Mesh ring;

        /// at: the top of its pole.
        public static Windsock Put(Transform parent, Vector3 at)
        {
            var go = new GameObject("Windsock"); go.transform.SetParent(parent, false); go.transform.position = at; var s = go.AddComponent<Windsock>(); var on = go.transform;
            if (ring == null)
            {
                const int N = 14; var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>();
                foreach (int side in new[] { 1, -1 }) for (int i = 0; i <= N; i++) { float a = i * Mathf.PI * 2 / N; var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0); v.Add(d * 0.42f); v.Add(d * 0.365f + Vector3.forward * 0.56f); n.Add(d * side); n.Add(d * side); }
                for (int side = 0; side < 2; side++) for (int i = 0; i < N; i++) { int k = side * (N + 1) * 2 + i * 2; if (side == 0) t.AddRange(new[] { k, k + 1, k + 2, k + 2, k + 1, k + 3 }); else t.AddRange(new[] { k, k + 2, k + 1, k + 2, k + 3, k + 1 }); }
                ring = new Mesh { name = "Windsock ring" }; ring.SetVertices(v); ring.SetNormals(n); ring.SetTriangles(t, 0); ring.RecalculateBounds();
            }
            var hoop = Shapes.Mat(Shapes.Hex("#B9BEC4"), 0.6f);
            for (int i = 0; i < 5; i++)
            {
                var p = new GameObject("Cloth " + i).transform; p.SetParent(on, false); p.localPosition = i == 0 ? new Vector3(0, 0, 0.12f) : new Vector3(0, 0, 0.55f); if (i > 0) p.localScale = Vector3.one * 0.87f;
                p.gameObject.AddComponent<MeshFilter>().sharedMesh = ring; p.gameObject.AddComponent<MeshRenderer>().sharedMaterial = Shapes.Mat(Shapes.Hex(i % 2 == 0 ? "#F0641E" : "#F5F3EC"), 0.15f); s.parts[i] = p; on = p;
            }
            foreach (float a in new[] { 0f, 90f, 180f, 270f }) { var b = Shapes.Box(s.parts[0], Quaternion.Euler(0, 0, a) * new Vector3(0.21f, 0, -0.06f), new Vector3(0.44f, 0.02f, 0.02f), hoop, "Hoop arm"); b.transform.localRotation = Quaternion.Euler(0, 0, a); }
            s.Pose(1); return s;
        }

        void Update() => Pose(1 - Mathf.Exp(-Time.deltaTime * 1.6f));

        void Pose(float k)
        {
            float speed = Wind.magnitude; if (speed > 0.2f) yaw = Mathf.LerpAngle(yaw, Quaternion.LookRotation(Wind).eulerAngles.y, k);
            lift = Mathf.Lerp(lift, Mathf.Lerp(82, 3, Mathf.Clamp01(speed / 7)), k); float t = Time.time * (1.2f + speed * 0.35f) + transform.position.x;
            transform.rotation = Quaternion.Euler(0, yaw + Mathf.Sin(t) * 5, 0);
            // The first ring droops least, each one after it a little more, with a ripple running down.
            for (int i = 0; i < 5; i++) if (parts[i] != null) parts[i].localRotation = Quaternion.Euler(lift * (i == 0 ? 0.36f : 0.16f) + Mathf.Sin(t * 1.7f - i * 0.9f) * (1 + speed * 0.5f), Mathf.Sin(t * 1.3f - i * 0.8f) * (1 + speed * 0.7f), 0);
        }
    }
}

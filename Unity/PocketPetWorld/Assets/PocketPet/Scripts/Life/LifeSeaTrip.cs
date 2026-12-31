using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// From one country's harbor to another's by ferry. She lies at the quay with her gangway out; you walk on, ring the bell, and
    /// walk about on her the whole way: saloon, café, sun deck, wheelhouse. Out at sea the mist comes down, and behind it the country
    /// you left is packed up and the next one is built. In between, the islands go by. Nothing goes black, and you never sit still
    /// unless you want to.
    public partial class Life
    {
        class SeaPort
        {
            public string Land, City, To, Hello; public Vector3 Berth; public float Yaw, Shore; public Vector2 Mid;
            /// Where she lies clear of the quay before she turns, the way out from there and the way in to it (local meters).
            public Vector2 Off; public Vector2[] Out, In; public int Fare = 45, Minutes = 300;
        }
        static readonly SeaPort[] seaPorts =
        {
            new SeaPort { Land = "athens", City = "Athens", To = "santorini", Hello = "Piraeus. Taxis, shouting, and a man selling sesame rings.", Mid = new Vector2(Athens.OX, Athens.OZ), Berth = Athens.A3(-622, Athens.Low, -644.1f), Yaw = 270, Shore = 0, Off = new Vector2(-622, -692),
                Out = new[] { new Vector2(-622, -692), new Vector2(-690, -694), new Vector2(-770, -704), new Vector2(-850, -716), new Vector2(-930, -724), new Vector2(-1010, -728), new Vector2(-1110, -730) }, In = new[] { new Vector2(-1080, -842), new Vector2(-960, -842), new Vector2(-840, -842), new Vector2(-720, -842), new Vector2(-600, -840), new Vector2(-508, -826), new Vector2(-456, -782), new Vector2(-468, -724), new Vector2(-520, -698), new Vector2(-572, -692), new Vector2(-622, -692) } },
            new SeaPort { Land = "santorini", City = "Santorini", To = "athens", Hello = "Santorini. The village is that white line up there. There are steps, a donkey, or a cable car.", Mid = new Vector2(Santorini.OX, Santorini.OZ), Berth = Santorini.S3(-508.1f, Santorini.Low, -156), Yaw = 0, Shore = Santorini.Quay, Off = new Vector2(-530, -156),
                Out = new[] { new Vector2(-530, -156), new Vector2(-531, -90), new Vector2(-542, -10), new Vector2(-580, 68), new Vector2(-650, 124), new Vector2(-740, 156), new Vector2(-840, 168), new Vector2(-950, 170) }, In = new[] { new Vector2(-960, -334), new Vector2(-860, -336), new Vector2(-750, -334), new Vector2(-650, -318), new Vector2(-572, -280), new Vector2(-536, -222), new Vector2(-530, -156) } },
        };
        static SeaPort SeaPortAt(string land) { foreach (var p in seaPorts) if (p.Land == land) return p; return null; }

        enum SeaPart { Off, Out, Open, In, Tie }
        class SeaTrip { public SeaPort From, To; public SeaPart Part; public SeaLane Lane; public float S, V, T, Left, Whole = 860, Gone, Turn, Mist; public bool Ready, Skip, Built; public Abroad.Land Land, Road; public Transform Root, Pass, Pod, Water; public SeaLane Far; public int Told; public Kit K; }
        PocketPet.Town.SeaBoat seaBoat; SeaPort seaAt; SeaTrip seaTrip; Transform seaWake; float seaFar, seaFog0, seaFog1;
        /// Where she lies when there's nothing but water.
        static readonly Vector3 SeaMiddle = new Vector3(0, -4, -6200);
        const float SeaFast = 12.5f;

        /// A smooth line on the water, and which way she points along it.
        class SeaLane
        {
            readonly List<Vector2> p = new List<Vector2>(); public float Len => (p.Count - 1) * Step; const float Step = 4;
            public SeaLane(Vector2[] by, Vector2 mid)
            {
                var raw = new List<Vector2>(); for (int i = 0; i + 1 < by.Length; i++) for (int j = 0; j < 24; j++) { float t = j / 24f; Vector2 a = by[Mathf.Max(0, i - 1)], b = by[i], c = by[i + 1], d = by[Mathf.Min(by.Length - 1, i + 2)]; raw.Add(0.5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t)); } raw.Add(by[by.Length - 1]);
                float left = 0; p.Add(raw[0] + mid); for (int i = 1; i < raw.Count; i++) { float d = (raw[i] - raw[i - 1]).magnitude, at = 0; while (left + d - at >= Step) { at += Step - left; left = 0; p.Add(Vector2.Lerp(raw[i - 1], raw[i], at / d) + mid); } left += d - at; } if (left > 0.5f) p.Add(raw[raw.Count - 1] + mid);
            }
            public Vector2 At(float s) { float f = s / Step; int i = Mathf.Clamp((int)f, 0, p.Count - 2); return Vector2.LerpUnclamped(p[i], p[i + 1], f - i); }
            /// Averaged over her own length, so she swings and never snaps round.
            public float Yaw(float s) { var d = At(Mathf.Min(Len, s + 16)) - At(Mathf.Max(0, s - 16)); return Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg; }
        }

        // ---------- At the quay ----------

        void SeaTick()
        {
            if (seaTrip != null) { SeaTripTick(Mathf.Min(Time.deltaTime, 0.1f)); return; }
            var land = Abroad.Here; var port = land != null && land.Built && land.Root != null ? SeaPortAt(land.Id) : null; var me = InCar ? MePos : You.transform.position; if (seaAt != null && (port != seaAt || seaBoat == null || seaBoat.G == null)) SeaGone(); if (port == null) return; float far = Flat(me - port.Berth).magnitude;
            if (seaBoat == null) { if (far < 260 && !InCar | far < 200) { seaAt = port; seaBoat = PocketPet.Town.MoorSea(transform, "Nefeli", port.Berth, port.Yaw, port.Shore); } return; }
            if (far > 330) { SeaGone(); return; }
            seaBoat.G.position = port.Berth + Vector3.up * Mathf.Sin(Time.time * 0.8f) * 0.012f; if (InCar || Hud.Busy || gunOut || !seaBoat.Holds(me)) return; var to = SeaPortAt(port.To); if (Save.First("seaferry")) Hud.Say("The Nefeli, to " + to.City + ". Ring the bell when you want to go, and walk around as long as you like.", Hud.Gold, 6); JobButton("bell", SeaGo, 1, Hud.Gold);
        }
        void SeaGone() { if (seaBoat != null) { if (Vessel.Here == seaBoat.V) { Vessel.Here = null; ParkingGarage.FootY = 0; } if (seaBoat.G != null) Destroy(seaBoat.G.gameObject); } seaBoat = null; seaAt = null; seaWake = null; }

        void SeaGo()
        {
            if (seaTrip != null || seaBoat == null || seaAt == null || !seaBoat.Holds(You.transform.position)) return; var to = SeaPortAt(seaAt.To); if (LandOf(to.Land) == null) return; if (!CanBuy(Save, seaAt.Fare)) { Hud.Say("The purser looks at your empty wallet, then at the gangway.", Hud.Coral, 3); return; } if (renting) ReturnRental(); if (Speed == 0) SetSpeed(1);
            Spend(seaAt.Fare, "Ferry to " + to.City); PocketPet.Town.Untie(seaBoat); Sfx("horn_ship", 0.8f); Haptics.Hit(0.4f); skipFlight = false; Hud.Say(to.City + "   ·   " + seaAt.Minutes / 60 + " hours", Hud.Mint, 4); Abroad.Crumb("ferry to " + to.City);
            seaTrip = new SeaTrip { From = seaAt, To = to, Left = seaAt.Minutes, Lane = new SeaLane(seaAt.Out, seaAt.Mid), Land = LandOf(to.Land) }; seaFar = Rig.Cam.farClipPlane; seaFog0 = RenderSettings.fogStartDistance; seaFog1 = RenderSettings.fogEndDistance; pineViewLock = true; SeaWake();
        }

        void SeaWake()
        {
            seaWake = new GameObject("Wake").transform; seaWake.SetParent(seaBoat.G, false); var k = new Kit { Chart = true }; var foam = Shapes.Mat(Shapes.Hex("#EDF4F6"), 0.3f); var r = new System.Random(4); float R(float a, float b) => a + (float)r.NextDouble() * (b - a);
            foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 26; i++) { float z = 10 - i * 3.2f, x = e * (2.6f + Mathf.Max(0, 8 - z) * 0.17f + R(-0.2f, 0.2f)); k.Box(foam, new Vector3(x, 0.05f, z), new Vector3(R(0.3f, 0.9f), 0.05f, R(2, 4)), e * -10 + R(-6, 6), 1, false, true); } for (int i = 0; i < 40; i++) k.Box(foam, new Vector3(R(-2.2f, 2.2f) * (1 + i * 0.02f), 0.04f, -14 - i * 1.4f), new Vector3(R(0.4f, 1.6f), 0.04f, R(0.8f, 2.6f)), R(-20, 20), 1, false, true); k.Build(seaWake, "Wake", false, true); seaWake.localScale = new Vector3(1, 1, 0.02f);
        }

        // ---------- Under way ----------

        /// She goes there and takes with her whoever's aboard, what they can use and the way they were walking.
        void SeaCarry(Vector3 to, float yaw)
        {
            var v = seaBoat.V; var was = v.Origin; float turn = Mathf.DeltaAngle(v.Yaw, yaw); var q = Quaternion.Euler(0, turn, 0); Vector3 By(Vector3 p, bool up) { var d = p - was; var w = to + q * new Vector3(d.x, 0, d.z); w.y = up ? p.y + to.y - was.y : p.y; return w; }
            bool on = Vessel.Here == v; if (on) { var me = You.transform; me.SetPositionAndRotation(By(me.position, Vessel.Seated || Mathf.Abs(me.position.y) > 0.05f), q * me.rotation); You.CarryAlong(p => By(p, false)); upLast = me.position; ParkingGarage.FootY += to.y - was.y; Rig.Yaw += turn; }
            foreach (var t in Vessel.Things) if (t != null && t.transform.IsChildOf(seaBoat.G)) { bool seat = Mathf.Abs(t.Seat.y) > 0.05f; t.Stand = By(t.Stand, false); t.Seat = By(t.Seat, seat); if (seat) t.SeatHeight = t.Seat.y; t.Face = Mathf.Repeat(t.Face + turn, 360); t.SeatYaw = Mathf.Repeat(t.SeatYaw + turn, 360); if (t.Touch.HasValue) t.Touch = By(t.Touch.Value, true); }
            seaBoat.Move(to, yaw); if ((to - was).sqrMagnitude > 400) { Physics.SyncTransforms(); if (on) Rig.Snap(); }
        }
        Vector3 SeaSpot(SeaPort port, Vector2 q) => new Vector3(q.x, port.Berth.y, q.y);

        /// 0: clear to the horizon. 1: you can't see the bow.
        void SeaMist(float m)
        {
            var p = seaTrip; p.Mist = m; float k = m * m * (3 - 2 * m); RenderSettings.fogStartDistance = Mathf.Lerp(480, 5, Mathf.Sqrt(k)); RenderSettings.fogEndDistance = Mathf.Exp(Mathf.Lerp(Mathf.Log(3300), Mathf.Log(62), k)); Rig.Cam.farClipPlane = RenderSettings.fogEndDistance + 90;
        }

        void SeaTripTick(float dt)
        {
            var p = seaTrip; var road = p.Part == SeaPart.Open; if (seaBoat == null || seaBoat.G == null || InCar || Abroad.Here == null || Abroad.Here != (road ? p.Road : p.Part == SeaPart.Off || p.Part == SeaPart.Out ? LandOf(p.From.Land) : p.Land)) { SeaOff(); return; }
            if (Vessel.Here != seaBoat.V) { You.ResetAll(); Rooftops.On = null; Rooftops.Aloft = false; You.transform.position = PocketPet.Town.AboardSpot(seaBoat); upLast = You.transform.position; Rig.Snap(); }      // nobody falls off a ferry
            if (Speed == 0) return; p.T += dt; if (skipFlight) { skipFlight = false; p.Skip = true; } float go = Mathf.Min(1, p.V / SeaFast); NyHum("tug", 0.16f + go * 0.2f); if (seaWake != null) { bool wet = p.V > 1; if (seaWake.gameObject.activeSelf != wet) seaWake.gameObject.SetActive(wet); seaWake.localScale = new Vector3(1, 1, Mathf.Max(0.02f, go)); }
            float ahead = (p.Part == SeaPart.Off ? 100 : p.Part == SeaPart.Out ? (p.Lane.Len - p.S) / SeaFast + 95 : p.Part == SeaPart.Open ? Mathf.Max(0, p.Whole - p.Gone) / SeaFast + 48 : p.Part == SeaPart.In ? (p.Lane.Len - p.S) / 9 + 10 : 4); float spent = p.Left * Mathf.Min(1, dt / Mathf.Max(dt + 0.01f, ahead)); p.Left -= spent; AddMinutes(Mathf.Max(0, spent - dt / 30)); if (!p.Skip) JobButton("stopwatch", () => { if (seaTrip != null) seaTrip.Skip = true; }, 1 - p.Left / p.From.Minutes, Hud.Mint);
            switch (p.Part)
            {
                case SeaPart.Off:
                    {
                        // Sideways off the quay first, engines grumbling.
                        SeaMist(0); if (p.Skip) { SeaOpen(); return; } float t = Mathf.Clamp01(p.T / 11), e = t * t * (3 - 2 * t); SeaCarry(Vector3.Lerp(p.From.Berth, SeaSpot(p.From, p.From.Off + p.From.Mid), e) + Sway(p.T, t), p.From.Yaw); if (t >= 1) { p.Part = SeaPart.Out; p.T = 0; } return;
                    }
                case SeaPart.Out:
                    {
                        p.V = Mathf.MoveTowards(p.V, SeaFast, dt * 0.9f); p.S += p.V * dt; float left = p.Lane.Len - p.S; SeaMist(Mathf.InverseLerp(150, 12, left)); if (p.Skip || left < 6) { SeaOpen(); return; } SeaCarry(SeaSpot(p.From, p.Lane.At(p.S)) + Sway(Time.time, go), SeaHead(p.From.Yaw, p.Lane, p.S, false)); return;
                    }
                case SeaPart.Open: SeaOpenTick(p, dt); return;
                case SeaPart.In:
                    {
                        if (p.Skip) { SeaDone(); return; } float left = p.Lane.Len - p.S; p.V = Mathf.Min(Mathf.MoveTowards(p.V, SeaFast, dt), Mathf.Sqrt(2 * 0.7f * Mathf.Max(0, left)) + 0.25f); p.S += p.V * dt; SeaMist(1 - Mathf.Clamp01(p.T / 9)); if (p.S >= p.Lane.Len - 0.05f) { p.Part = SeaPart.Tie; p.T = 0; p.V = 0; Sfx("horn_ship", 0.7f); return; }
                        SeaCarry(SeaSpot(p.To, p.Lane.At(p.S)) + Sway(Time.time, go), SeaHead(p.To.Yaw, p.Lane, p.S, true)); if (p.Told < 9 && left < 260) { p.Told = 9; Hud.Say(p.To.City + " ahead.", Hud.Gold, 4); } return;
                    }
                default:
                    {
                        SeaMist(0); float t = Mathf.Clamp01(p.T / 12), e = t * t * (3 - 2 * t); SeaCarry(Vector3.Lerp(SeaSpot(p.To, p.To.Off + p.To.Mid), p.To.Berth, e) + Sway(p.T, 1 - t), p.To.Yaw); if (t >= 1 || p.Skip) SeaDone(); return;
                    }
            }
        }
        static Vector3 Sway(float t, float much) => Vector3.up * Mathf.Sin(t * 1.1f) * 0.05f * much;
        static float SeaHead(float berth, SeaLane lane, float s, bool coming) => Mathf.LerpAngle(berth, lane.Yaw(s), Mathf.SmoothStep(0, 1, Mathf.Clamp01((coming ? lane.Len - s : s) / 40)));

        // ---------- Open water ----------

        /// The coast is gone in the mist: out here there's only the ship, and what goes by.
        void SeaOpen()
        {
            var p = seaTrip; p.Root = new GameObject("Open sea").transform; p.Root.SetParent(transform, false); p.Root.position = SeaMiddle; p.Pass = new GameObject("Islands").transform; p.Pass.SetParent(p.Root, false);
            p.Road = new Abroad.Land { Id = "sea", Name = "The Aegean", Airport = "", Code = "", Language = "Greek", Hello = "", Thanks = "", Currency = "euro", Origin = new Vector2(SeaMiddle.x, SeaMiddle.z), Area = Rect.MinMaxRect(-1000, SeaMiddle.z - 1000, 1000, SeaMiddle.z + 1000), Root = p.Root, Built = true };
            p.Water = SeaSheet(p.Root);
            // She turns from the way she came to the way she'll come in, over the whole crossing.
            float a = SeaHead(p.From.Yaw, p.Lane, p.Lane.Len, false); p.Far = new SeaLane(p.To.In, p.To.Mid); float b = p.Far.Yaw(0); p.Turn = Mathf.DeltaAngle(a, b); p.T = 0; p.Gone = 0; var by = new List<Vector2> { Vector2.zero }; var at = Vector2.zero; for (int i = 0; i < 12; i++) { float yaw = (a + p.Turn * Mathf.SmoothStep(0, 1, (i + 0.5f) / 12)) * Mathf.Deg2Rad; at += new Vector2(Mathf.Sin(yaw), Mathf.Cos(yaw)) * p.Whole / 12; by.Add(at); } float last = (a + p.Turn) * Mathf.Deg2Rad; by.Add(at + new Vector2(Mathf.Sin(last), Mathf.Cos(last)) * 1600); p.Lane = new SeaLane(by.ToArray(), Vector2.zero);
            var old = Abroad.Here; p.Part = SeaPart.Open; Abroad.Here = p.Road; SeaCarry(SeaMiddle, a); if (old != null && old.Root != null) old.Root.gameObject.SetActive(false); Rig.Bounds = Town.CamBounds; SeaMist(1); StartCoroutine(SeaPassing(p)); StartCoroutine(SeaBuild(p));
        }

        IEnumerator SeaBuild(SeaTrip p)
        {
            yield return null; yield return null; Abroad.UnloadAllBut(null); yield return null; yield return BuildLand(p.Land, null); if (seaTrip != p) yield break; var at = p.To.Berth; at.y = 0;
            PocketPet.Town.EuroAhead = true; for (int i = 0; i < 3000 && seaTrip == p; i++) { PocketPet.Town.EuroTick(p.Land, at, false); if (!PocketPet.Town.EuroBusy) break; yield return null; } PocketPet.Town.EuroAhead = false; if (seaTrip != p) yield break; Abroad.Crumb(null); p.Ready = true;
        }

        /// Water to the horizon, in small pieces near you so that the mist lies on it evenly. Its waves repeat every 20 m.
        static Transform SeaSheet(Transform root)
        {
            var t = new GameObject("Sea").transform; t.SetParent(root, false); var k = new Kit { Chart = true }; var m = EuroTex.Water("#2E6C94"); float[] half = { 0, 20, 40, 80, 120, 180, 260, 360, 500, 700, 1000, 1500, 2200, 3600 }; var at = new List<float>(); for (int i = half.Length - 1; i > 0; i--) at.Add(-half[i]); at.AddRange(half); Vector2 U(float x, float z) => new Vector2(x, z) * 0.05f; for (int i = 0; i + 1 < at.Count; i++) for (int j = 0; j + 1 < at.Count; j++) { float x0 = at[i], x1 = at[i + 1], z0 = at[j], z1 = at[j + 1]; k.Quad(m, new Vector3(x0, 0, z0), new Vector3(x0, 0, z1), new Vector3(x1, 0, z1), new Vector3(x1, 0, z0), U(x0, z0), U(x0, z1), U(x1, z1), U(x1, z0)); } k.Build(t, "Sea", false, true); return t;
        }

        /// Five islands, a lighthouse, a sail or two and streaks of foam, a little in every frame.
        static IEnumerator SeaPassing(SeaTrip p)
        {
            var rock = Shapes.Mat(Shapes.Hex("#8C7660"), 0.05f); var dry = Shapes.Mat(Shapes.Hex("#B9A578"), 0.05f); var white = Shapes.Mat(Shapes.Hex("#F6F6F2"), 0.2f); var blue = Shapes.Mat(Shapes.Hex("#2B66B4"), 0.4f); var foam = Shapes.Mat(Shapes.Hex("#DDE9EE"), 0.3f); var red = Shapes.Mat(Shapes.Hex("#C4392E"), 0.3f); var pine = Shapes.Mat(Shapes.Hex("#5E7046"), 0.05f); var sage = Shapes.Mat(Shapes.Hex("#A39A6C"), 0.05f); var r = new System.Random(p.To.City.Length * 7 + 3); float R(float a, float b) => a + (float)r.NextDouble() * (b - a);
            for (int i = 0; i < 6 && p.Root != null; i++)
            {
                float s = 130 + i * 175; int e = i % 2 == 0 ? 1 : -1; var c = p.Lane.At(s); float yaw = p.Lane.Yaw(s) * Mathf.Deg2Rad; var side = new Vector2(Mathf.Cos(yaw), -Mathf.Sin(yaw)) * e; float off = i == 3 ? 74 : R(165, 260); var t = new GameObject("Island").transform; t.SetParent(p.Pass, false); t.localPosition = new Vector3(c.x + side.x * off, 0, c.y + side.y * off); t.localRotation = Quaternion.Euler(0, yaw * Mathf.Rad2Deg + (e > 0 ? 0 : 180), 0); var k = new Kit { Chart = true };
                // Its own meters: x away from the ship, so the village looks at you.
                if (i == 3) { k.Dome(rock, new Vector3(0, -1, 0), 11, 6, 12, 5); k.Dome(rock, new Vector3(4, -1, 9), 8, 4.4f, 10, 4); k.Cyl(white, new Vector3(0, 4.6f, 0), 1.7f, 12, 14, true, 0.5f, 1.2f); for (int j = 0; j < 2; j++) k.Cyl(red, new Vector3(0, 8 + j * 4, 0), 1.58f - j * 0.14f, 1.8f, 14, false, 0.5f, 1.5f - j * 0.14f); k.Cyl(Town.Fit.HouseGlass, new Vector3(0, 16.6f, 0), 1, 1.6f, 12); k.Dome(red, new Vector3(0, 18.2f, 0), 1.3f, 1, 12, 4); k.Box(white, new Vector3(4.4f, 5.4f, 5), new Vector3(5, 3, 4)); }
                else
                {
                    // A dry hill out of the sea: a ragged coast with a rock foot, a saddle, terraces, and the village on the side that looks at you.
                    float w = R(74, 104), h = R(36, 62), sx = R(0, 90), sz = R(0, 90), bend = R(-0.5f, 0.5f); float High(float x, float z)
                    {
                        float u = (x - w * 0.55f) / w, v = (z + bend * x * 0.5f) / (w * 1.25f), d = Mathf.Sqrt(u * u + v * v) + (Mathf.PerlinNoise(x * 0.035f + sx, z * 0.035f + sz) - 0.5f) * 0.46f; if (d > 1) return Mathf.Max(-4, (1 - d) * 60); float top = 1 - Mathf.Pow(d, 1.7f), n = Mathf.PerlinNoise(x * 0.021f + sz, z * 0.021f + sx); float y = 3 + h * top * (0.45f + 0.85f * n) + Mathf.PerlinNoise(x * 0.12f, z * 0.12f) * 3; return Mathf.Lerp(y, Mathf.Round(y / 3.4f) * 3.4f, 0.55f) * Mathf.Clamp01((1 - d) * 14);
                    }
                    const float C = 7.5f; int n2 = Mathf.CeilToInt(w * 1.5f / C); for (int a = -n2; a < n2; a++) { for (int b = -n2; b < n2; b++) { float x = w * 0.55f + a * C, z = b * C, y0 = High(x, z), y1 = High(x, z + C), y2 = High(x + C, z + C), y3 = High(x + C, z); if (y0 <= -1 && y1 <= -1 && y2 <= -1 && y3 <= -1) continue; float steep = Mathf.Max(Mathf.Abs(y0 - y2), Mathf.Abs(y1 - y3)), mid = (y0 + y2) / 2; k.Quad(mid < 3.4f || steep > 7.4f ? rock : (a * 7 + b * 13 & 7) == 0 ? pine : (a + b * 3 & 3) == 0 ? sage : dry, new Vector3(x, y0, z), new Vector3(x, y1, z + C), new Vector3(x + C, y2, z + C), new Vector3(x + C, y3, z), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); } if (a % 6 == 0) yield return null; }
                    float cz = R(-24, 24); int put = 0; for (int j = 0; j < 260 && put < 46; j++) { float z = cz + R(-34, 34), x = R(-w * 0.5f, w * 0.45f), y = High(x, z); if (y < 4 || y > h * 0.8f || High(x + 5, z) - y < 0.6f) continue; put++; float a = R(3.4f, 6); k.Box(j % 11 == 3 ? dry : white, new Vector3(x, y + a * 0.15f, z), new Vector3(a, a * R(0.8f, 1.3f), a * R(0.9f, 1.4f)), 0, 1, true); k.Box(blue, new Vector3(x - a * 0.5f - 0.03f, y + 0.3f, z), new Vector3(0.06f, 1, 0.8f)); if (put % 14 == 5) { k.Cyl(white, new Vector3(x, y + a * 0.5f, z), a * 0.4f, a * 0.4f, 12); k.Dome(blue, new Vector3(x, y + a * 0.9f, z), a * 0.42f, a * 0.44f, 14, 5); } } yield return null;
                    for (int j = 0; j < 50; j++) { float z = R(-w, w), x = R(-w * 0.3f, w), y = High(x, z); if (y > 4) k.Dome(pine, new Vector3(x, y - 0.7f, z), R(1.4f, 3), R(1.6f, 3), 7, 3); } 
                }
                if (i == 3) for (int j = 0; j < 14; j++) { float a = j / 14f * Mathf.PI * 2, q = i == 3 ? 13 : 92; k.Box(foam, new Vector3((i == 3 ? 1 : 34) + Mathf.Cos(a) * q, 0.06f, Mathf.Sin(a) * q), new Vector3(q * 0.4f, 0.08f, 1.3f), -a * Mathf.Rad2Deg + 90, 1, false, true); } k.Build(t, "Island", false, true); yield return null;
            }
            for (int n = 0; n < 7 && p.Root != null; n++)
            {
                var k = new Kit { Chart = true }; var t = new GameObject("Foam").transform; t.SetParent(p.Pass, false); for (int j = 0; j < 40; j++) { var c = p.Lane.At(n * 200 + R(0, 200)) + new Vector2(R(-190, 190), R(-190, 190)); k.Box(foam, new Vector3(c.x, 0.03f, c.y), new Vector3(R(2, 7), 0.05f, 0.4f), R(-25, 25), 1, false, true); } if (n % 2 == 1) { var c = p.Lane.At(n * 150 + 60); float yaw = p.Lane.Yaw(n * 150 + 60) * Mathf.Deg2Rad; var q = c + new Vector2(Mathf.Cos(yaw), -Mathf.Sin(yaw)) * (n % 4 == 1 ? -52 : 60); PocketPet.Town.EuroYacht(k, new Vector3(q.x, 0, q.y), R(0, 360), true); } k.Build(t, "Foam", false, true); yield return null;
            }
            // Three dolphins who've seen ferries before.
            p.Pod = new GameObject("Dolphins").transform; p.Pod.SetParent(p.Root, false); for (int i = 0; i < 3 && p.Root != null; i++) { var t = new GameObject("Dolphin").transform; t.SetParent(p.Pod, false); var k = new Kit(); var gray = Shapes.Mat(Shapes.Hex("#5F7482"), 0.8f); var pale = Shapes.Mat(Shapes.Hex("#D5DEE2"), 0.7f); Vector3 V(float x, float y, float z) => new Vector3(x, y, z); float[] zs = { 1.25f, 1.02f, 0.94f, 0.6f, 0.1f, -0.5f, -1 }, rs = { 0.035f, 0.055f, 0.15f, 0.24f, 0.27f, 0.17f, 0.06f }; for (int j = 0; j + 1 < zs.Length; j++) { k.Tube(gray, V(0, 0, zs[j + 1]), V(0, 0, zs[j]), rs[j + 1], 12, j == 0 || j == zs.Length - 2, rs[j]); k.Tube(pale, V(0, -0.045f, zs[j + 1]), V(0, -0.045f, zs[j]), rs[j + 1] * 0.94f, 12, false, rs[j] * 0.94f); } k.Tube(gray, V(0, 0.2f, 0), V(0, 0.52f, -0.24f), 0.13f, 6, true, 0.02f); foreach (int e in new[] { -1, 1 }) { k.Tube(gray, V(e * 0.18f, -0.1f, 0.42f), V(e * 0.5f, -0.24f, 0.14f), 0.08f, 6, true, 0.02f); k.Tube(gray, V(0, 0, -1), V(e * 0.34f, 0, -1.3f), 0.07f, 6, true, 0.02f); } k.Build(t, "Dolphin", true, true); }
        }

        /// What goes by, on its own, for the preview tool.
        public static IEnumerator SeaPreview(Transform root)
        {
            var p = new SeaTrip { To = seaPorts[1], Root = root, Pass = root, Lane = new SeaLane(new[] { Vector2.zero, new Vector2(0, 700), new Vector2(0, 1400) }, Vector2.zero) }; SeaSheet(root); return SeaPassing(p);
        }
        public static void SantoriniPreview(Transform root, bool boat) { if (boat) CaiqueDraw(root); else MakeDonkey(root); }

        void SeaOpenTick(SeaTrip p, float dt)
        {
            float to = p.Whole - 60, before = p.Gone; p.V = Mathf.MoveTowards(p.V, SeaFast, dt * 2); p.Gone += p.V * dt; bool late = p.Gone > to && !p.Ready || p.Skip; float yaw = p.Lane.Yaw(Mathf.Min(p.Gone, p.Lane.Len - 40)); var at = p.Lane.At(Mathf.Min(p.Gone, p.Lane.Len - 8)); p.Pass.localPosition = new Vector3(-at.x, 0, -at.y); p.Water.localPosition = new Vector3(-Mathf.Repeat(at.x, 20), 0, -Mathf.Repeat(at.y, 20));
            SeaCarry(SeaMiddle + Sway(Time.time, 1.6f), yaw); float open = Mathf.InverseLerp(0.5f, 8, p.T) * (1 - Mathf.InverseLerp(p.Whole - 140, p.Whole - 20, p.Gone)); if (late) open = Mathf.Min(open, 0); SeaMist(Mathf.MoveTowards(p.Mist, 1 - open, dt * (p.Skip ? 2 : 0.4f)));
            if (p.Pod != null && !late)
            {
                // Alongside for a while, off the side you're on.
                float u = Mathf.InverseLerp(p.Whole * 0.3f, p.Whole * 0.3f + 200, p.Gone); bool on = u > 0 && u < 1; if (p.Pod.gameObject.activeSelf != on) p.Pod.gameObject.SetActive(on); if (on) { if (p.Told < 2) { p.Told = 2; p.Turn = seaBoat.V.Local(You.transform.position).x < 0 ? -1 : 1; Hud.Say("Dolphins! " + (p.Turn > 0 ? "Right" : "Left") + " side!", Hud.Mint, 4); Save[Need.Fun] += 16; if (Save.First("dolphins")) GainXp(Skill.Creativity, 10); } p.Pod.localRotation = Quaternion.Euler(0, yaw, 0); for (int i = 0; i < p.Pod.childCount; i++) { float c = Time.time * 0.42f + i * 0.37f, f = Mathf.Repeat(c, 1); var d = p.Pod.GetChild(i); float y = Mathf.Sin(f * Mathf.PI * 2) * 1.35f - 0.35f; d.localPosition = new Vector3(p.Turn * (8 + i * 1.7f), y, Mathf.Lerp(-22, 9, Mathf.Sin(u * Mathf.PI)) + i * 2.4f); d.localRotation = Quaternion.Euler(-Mathf.Cos(f * Mathf.PI * 2) * 48, 0, 0); } }
            }
            else if (p.Pod != null && p.Pod.gameObject.activeSelf) p.Pod.gameObject.SetActive(false);
            if (p.Ready && p.Mist > 0.98f && (p.Skip || p.Gone >= p.Whole)) SeaArrive();
        }

        // ---------- Coming in ----------

        void SeaArrive()
        {
            var p = seaTrip; p.Lane = p.Far; p.Part = SeaPart.In; p.S = 0; p.T = 0; Abroad.Here = p.Land; Save.abroad = p.Land.Id; Stamp(p.Land.Id); p.Land.Root.gameObject.SetActive(true); Rig.Bounds = Town.CamBounds; SeaCarry(SeaSpot(p.To, p.Lane.At(0)), p.Lane.Yaw(0)); SeaClear(p); Abroad.Sight = 560; Abroad.Stream(You.transform.position); if (p.Skip) SeaDone();
        }
        void SeaDone()
        {
            var p = seaTrip; seaTrip = null; SeaCarry(p.To.Berth, p.To.Yaw); PocketPet.Town.Tie(seaBoat, p.To.Shore); seaAt = p.To; AddMinutes(p.Left); SeaBack(); Abroad.Feet = p.To.Shore; Abroad.Sight = Abroad.ShowRadius; Abroad.Stream(You.transform.position, true); Rig.Snap(); Hud.Say(p.To.Hello, Hud.Gold, 5); Save[Need.Fun] += 12; Save.Write();
        }
        static void SeaClear(SeaTrip p) { if (p.Root == null) return; foreach (var f in p.Root.GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh != null && f.sharedMesh.name == Kit.KitMesh) Destroy(f.sharedMesh); Destroy(p.Root.gameObject); p.Root = null; }
        void SeaBack() { pineViewLock = false; NyHum("tug", 0); skipFlight = false; if (seaWake != null) Destroy(seaWake.gameObject); seaWake = null; Rig.Cam.farClipPlane = seaFar; RenderSettings.fogStartDistance = seaFog0; RenderSettings.fogEndDistance = seaFog1; Abroad.Crumb(null); }
        /// Called off: you're somewhere else altogether.
        void SeaOff() { var p = seaTrip; if (p == null) return; seaTrip = null; SeaClear(p); SeaBack(); if (Abroad.Here == p.Road && p.Road != null) { Abroad.Here = p.Land.Built ? p.Land : null; Save.abroad = Abroad.Here?.Id ?? ""; if (p.Land.Built) p.Land.Root.gameObject.SetActive(true); } SeaGone(); }
    }
}

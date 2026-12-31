using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The time of year and the bigger weather out on the street: what the sky, the snow and the wind get told each frame,
    /// power cuts, the gate on the pass, and the small things that come with them: steam from the manholes on cold mornings,
    /// your breath, sprinklers at six, snow shoveled to the curb, snowmen on lawns, pigeons, and a paper box with your headline.
    public partial class Life
    {
        bool dimTown, blackoutSaid; Transform wintry, passGate, passArm; readonly List<Renderer> passLamps = new List<Renderer>(); float seasonClock, breathNext, windShown = -1; int weatherSaid = -1;
        ParticleSystem myBreath; readonly List<ParticleSystem> steams = new List<ParticleSystem>(), sprinklers = new List<ParticleSystem>(); static Material mistMat;
        readonly List<Vector3> snowmenAt = new List<Vector3>(); bool lawnsKnown; readonly List<Vector3> lawnsAt = new List<Vector3>();
        /// Tests: the lights go out now.
        bool forceBlackout;

        void SeasonTick(float hour, bool room, Vector3 cam, bool mountains)
        {
            bool away = Abroad.Here != null || Underground, inside = room || Indoors(cam); int day = Save.day;
            Season.Tick(day, hour, away ? 0 : Weather.HeatAt(day, hour), Sky.Haze);
            SnowCover.Tick(Rig.Focus, away || inside && cam.z > Workplace.From ? 0 : Season.Deep, Shooting);
            // Fog comes off the water: thickest by the bay and the beach, thinner the farther inland.
            float bay = away || mountains ? 0 : Mathf.Lerp(0.72f, 1, Mathf.Max(Mathf.InverseLerp(500, 60, Mathf.Abs(cam.x - Town.BayW)), Mathf.InverseLerp(-250, -520, cam.z)));
            float white = mountains && Weather.Of(day) == Weather.Kind.Blizzard ? Weather.At(day, hour) : Mathf.Max(Weather.Whiteout, Weather.Snow * 0.22f);
            Veil.Set(room || Underground || InPlane ? 0 : Mathf.Clamp01(Mathf.Max(Weather.Mist * bay * 0.95f, white * 0.92f)));
            // Leaves, petals and paper on the wind.
            bool here = !away && cam.z > -470 && cam.z < Workplace.From && !mountains; float gust = Weather.Gust, leaves = here ? Season.Falling * (0.4f + 0.9f * gust) : 0;
            float litter = Season.Plain || !here || Season.Deep > 0.25f || Weather.Rain > 0.2f ? 0 : 0.015f + 0.16f * Mathf.Max(0, gust - 0.2f), much = leaves + litter;
            Breeze.Tick(Rig.Cam, You.transform.position.y, much, Season.Petals, much > 0 ? litter / much : 0, gust, !inside && !InPlane);
            if (Trees.Material != null && Mathf.Abs(gust - windShown) > 0.03f) { windShown = gust; float how = Season.Plain ? 1 : 0.6f + 2.2f * gust; Trees.Material.SetFloat("_Wind", how); if (Trees.Snowy != null) Trees.Snowy.SetFloat("_Wind", how); }

            Outage(day, hour, away);
            if (Town == null || away) return;
            PassTick(hour); ColdTick(hour, inside); HolidayTick(hour, cam); NeonTick(cam, hour);
            if ((seasonClock -= Time.deltaTime) > 0) return; seasonClock = 0.5f;
            LawnTick(hour); WinterStreet(cam); PigeonHome(); PaperTick();
            if (!Season.Plain && !Shooting && weatherSaid != day && hour > 7) { weatherSaid = day; Warned(day); }
        }

        // ---------- Said about it ----------

        /// Today's weather the way a person would say it.
        string Forecast()
        {
            int t = Mathf.RoundToInt(Season.Temperature(Save.day)); string high = "High of " + t + ".";
            return Weather.Of(Save.day) switch
            {
                Weather.Kind.Shower => Weather.Rain > 0.12f ? "And it's raining. Wipers on, everybody." : high + " There's a shower in it somewhere, so take a jacket.",
                Weather.Kind.Snowfall => Weather.Snow > 0.1f ? "Look out the window, it's snowing. Leave early and brake even earlier." : high + " Snow today. The plows are gassed up.",
                Weather.Kind.Blizzard => "This is a real one, folks. Blizzard. Pinecrest Pass is closed, and if you don't have to drive, don't.",
                Weather.Kind.Fog => "Fog's rolling in off the bay. Low beams, and go easy till it burns off.",
                Weather.Kind.Heat => high + " It's a scorcher. The road out there looks like a lake, and it isn't one.",
                Weather.Kind.Hail => "Hail this afternoon. If you love your car, put a roof over it.",
                Weather.Kind.Wind => "Hold on to your hat. Wind all day, and the power company is already sweating.",
                _ => Season.Plain ? "And that's the news. The sky is doing its job today." : high + (t < 40 ? " Clear and cold." : t > 82 ? " Sun all day. Drink some water." : " Not a thing wrong with it."),
            };
        }

        void Warned(int day)
        {
            var kind = Weather.Of(day);
            if (kind == Weather.Kind.Blizzard) Notify("storm", "Maple Weather", "Blizzard warning until tonight. Pinecrest Pass is closed at the bottom.", null, null, 6);
            else if (kind == Weather.Kind.Hail) Notify("storm", "Maple Weather", "Hail this afternoon. Park under a roof if you can.", null, null, 6);
            else if (kind == Weather.Kind.Wind) Notify("storm", "Maple Weather", "High wind until tonight. Watch for blowing trash and tree branches.", null, null, 6);
        }

        void Outage(int day, float hour, bool away)
        {
            bool dark = !away && (forceBlackout || Weather.DarkAt(day, hour)); if (dark == dimTown) return;
            dimTown = dark; glowsDue = 0; bool near = Town != null && !Underground;
            if (dark) { if (near) { var off = AirSounds.Clip("under_breaker"); if (off != null) PlayClip(off, 0.7f); } if (!Shooting) Notify("power", "Maple Power", "We lost a line in the storm. Crews are on it. Two hours, maybe less.", null, null, 6); }
            else if (near && !Shooting) Toast("The lights are back.");
        }

        // ---------- The pass ----------

        bool PassClosed => !Season.Plain && Weather.Of(Save.day) == Weather.Kind.Blizzard;
        static readonly Vector3 PassGateAt = new Vector3(-470, 0, 400);

        /// A gate across the uphill lanes at the foot of the pass, down while there's a blizzard up there.
        void PassTick(float hour)
        {
            float d = Flat(Rig.Focus - PassGateAt).magnitude;
            if (passGate == null) { if (d > 320 || !PassClosed) return; MakePassGate(); }
            if (d > 380) { Destroy(passGate.gameObject); passGate = null; passLamps.Clear(); return; }
            float want = PassClosed ? 0 : 84, now = Mathf.MoveTowardsAngle(passArm.localEulerAngles.x > 180 ? 360 - passArm.localEulerAngles.x : passArm.localEulerAngles.x, want, Time.deltaTime * 22); passArm.localRotation = Quaternion.Euler(now, 0, 0);
            passArm.GetComponent<Collider>().enabled = now < 20; bool on = PassClosed && Time.time % 1 < 0.5f; for (int i = 0; i < passLamps.Count; i++) passLamps[i].enabled = PassClosed && (i % 2 == 0) == on;
        }

        void MakePassGate()
        {
            passGate = new GameObject("Pass gate").transform; passGate.SetParent(Town.transform, false); passGate.position = PassGateAt;
            var steel = Mt("#8F9499", 0.7f); var yellow = Mt("#E9B52A", 0.4f); var black = Mt("#17181B", 0.3f); var red = Mt("#C3281E", 0.5f); var white = Mt("#F1F1EC", 0.5f);
            // The post beside the uphill lanes, its counterweight, and a board over the shoulder.
            FolkKit(passGate, "Gate post", k =>
            {
                k.Box(Mt("#8A867D", 0.2f), new Vector3(0, 0.15f, 7.3f), new Vector3(0.9f, 0.3f, 0.9f)); k.Tube(steel, new Vector3(0, 0.3f, 7.3f), new Vector3(0, 1.5f, 7.3f), 0.13f, 14); k.Box(yellow, new Vector3(0, 1.2f, 7.3f), new Vector3(0.46f, 0.7f, 0.42f));
                foreach (int s in new[] { -1, 1 }) k.Tube(steel, new Vector3(6, 0, 9.2f + s * 1.5f), new Vector3(6, 4.7f, 9.2f + s * 1.5f), 0.07f, 10);
                k.Box(black, new Vector3(6, 3.7f, 9.2f), new Vector3(0.2f, 1.9f, 3.9f)); k.Box(yellow, new Vector3(6.02f, 3.7f, 9.2f), new Vector3(0.18f, 2.0f, 4.0f));
            });
            var board = new GameObject("Board").transform; board.SetParent(passGate, false); board.localPosition = new Vector3(6.13f, 3.7f, 9.2f); board.localRotation = Quaternion.Euler(0, 90, 0); Print(board, new Vector3(0, 0.38f, 0), "PINECREST PASS", "#17181B", 3.6f, 0.75f); Print(board, new Vector3(0, -0.4f, 0), "CLOSED", "#A3160F", 3.4f, 0.95f);
            var arm = FolkKit(passGate, "Gate arm", k => { for (int i = 0; i < 9; i++) k.Box(i % 2 == 0 ? red : white, new Vector3(0, 0, -0.45f - i * 0.8f), new Vector3(0.07f, 0.15f, 0.8f), 0, 0.5f, true, true); k.Box(black, new Vector3(0, 0, 0.75f), new Vector3(0.3f, 0.34f, 0.5f), 0, 0.5f, true, true); k.Box(steel, new Vector3(0, 0, 0.2f), new Vector3(0.09f, 0.12f, 0.7f), 0, 0.5f, true, true); k.Box(red, new Vector3(0.03f, -0.36f, -3.6f), new Vector3(0.03f, 0.5f, 0.5f), 0, 0.5f, true, true); });
            passArm = arm.transform; passArm.localPosition = new Vector3(0, 1.15f, 7.3f); var box = arm.AddComponent<BoxCollider>(); box.center = new Vector3(0, -0.2f, -3.6f); box.size = new Vector3(0.3f, 1.2f, 7.4f);
            for (int i = 0; i < 4; i++) passLamps.Add(Shapes.Ball(passArm, new Vector3(0.05f, 0.16f, -1.2f - i * 1.9f), 0.16f, Shapes.Glow(Shapes.Hex("#FF3B26")), "Gate lamp").GetComponent<Renderer>());
        }

        // ---------- Breath and steam ----------

        ParticleSystem Mist(Transform parent, float size, float grow, float life, float up, int most, float alpha)
        {
            var go = new GameObject("Steam"); go.transform.SetParent(parent, false); var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main; m.loop = true; if (Shooting) m.cullingMode = ParticleSystemCullingMode.AlwaysSimulate; m.simulationSpace = ParticleSystemSimulationSpace.World; m.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.7f, life); m.startSpeed = up; m.startSize = new ParticleSystem.MinMaxCurve(size * 0.7f, size); m.startColor = new Color(0.93f, 0.95f, 0.98f, alpha); m.maxParticles = most; m.startRotation = new ParticleSystem.MinMaxCurve(0, 6.28f);
            var e = ps.emission; e.rateOverTime = 0; var s = ps.shape; s.shapeType = ParticleSystemShapeType.Cone; s.angle = 9; s.radius = size * 0.3f;
            var g = ps.sizeOverLifetime; g.enabled = true; g.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 0.35f, 1, grow));
            var c = ps.colorOverLifetime; c.enabled = true; c.color = new ParticleSystem.MinMaxGradient(new Gradient { colorKeys = new[] { new GradientColorKey(Color.white, 0) }, alphaKeys = new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.2f), new GradientAlphaKey(0, 1) } });
            var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = Resources.Load<Material>("PocketPet/Particle"); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return ps;
        }

        void ColdTick(float hour, bool inside)
        {
            bool cold = !Season.Plain && Season.Temperature(Save.day) < 50;
            // Your breath, every few seconds, faster when you run.
            if (cold && !inside && !InCar )
            {
                if (myBreath == null) myBreath = Mist(transform, 0.16f, 1.9f, 1.3f, 0.45f, 24, 0.30f);
                if ((breathNext -= Time.deltaTime) <= 0) { breathNext = You.Moving ? 1.4f : 2.9f; var f = You.transform.forward; myBreath.transform.SetPositionAndRotation(You.Head + f * 0.24f - Vector3.up * 0.42f, Quaternion.LookRotation(f + Vector3.up * 0.25f)); myBreath.Emit(4); }
            }
            // Manholes on Main Street steam until the sun has been up a while.
            bool steam = cold && (hour < 10.5f || hour > 19) && Flat(Rig.Focus - new Vector3(30, 0, -62)).magnitude < 150;
            if (steam && steams.Count == 0) foreach (var at in Town.Manholes) { if (steams.Count >= 6) break; var s = Mist(Town.transform, 0.9f, 2.6f, 3.6f, 0.75f, 26, 0.16f); s.transform.SetPositionAndRotation(at, Quaternion.Euler(-90, 0, 0)); steams.Add(s); }
            foreach (var s in steams) if (s != null && s.isPlaying != steam) { var e = s.emission; e.rateOverTime = steam ? 6 : 0; if (steam) s.Play(); else s.Stop(true, ParticleSystemStopBehavior.StopEmitting); }
        }

        // ---------- Lawns ----------

        /// Sprinklers at six in the warm months, snowmen when there's enough to roll.
        void LawnTick(float hour)
        {
            if (Season.Plain || Town.Net == null || !Town.Net.Ready) return;
            if (!lawnsKnown)
            {
                lawnsKnown = true;
                foreach (var p in Town.Net.Places) if (p.K == WalkNet.Kind.Home && p.Trade != "lobby" && Mathf.Abs(p.Door.y) < 2.5f && p.Door.z > -460) { var side = Vector3.Cross(Vector3.up, p.Into).normalized; var at = Flat(p.Door) - p.Into * 4.6f + side * 3.4f; if (Town.Walkable(at) && !Town.OnRoad(at)) lawnsAt.Add(at); }
            }
            var me = You.transform.position; bool wet = Season.Of != Season.Part.Winter && Season.Deep < 0.05f && Weather.Rain < 0.05f && hour >= 6 && hour < 7;
            if (wet || sprinklers.Count > 0)
            {
                if (sprinklers.Count == 0) for (int i = 0; i < 3; i++)
                    {
                        var s = Mist(Town.transform, 0.09f, 1.6f, 0.95f, 5.4f, 420, 0.8f); var m = s.main; m.gravityModifier = 1.1f; var sh = s.shape; sh.angle = 4; sh.radius = 0.02f; var r = s.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Stretch; r.lengthScale = 2.2f; r.velocityScale = 0.05f; s.gameObject.AddComponent<Turner>(); sprinklers.Add(s);
                    }
                lawnsAt.Sort((a, b) => (a - me).sqrMagnitude.CompareTo((b - me).sqrMagnitude));
                for (int i = 0; i < 3; i++) { bool on = wet && i < lawnsAt.Count && (lawnsAt[i] - me).sqrMagnitude < 70 * 70; var s = sprinklers[i]; var e = s.emission; e.rateOverTime = on ? 300 : 0; if (on) { s.GetComponent<Turner>().At = lawnsAt[i] + Vector3.up * 0.12f; if (!s.isPlaying) s.Play(); } }
            }
        }

        /// A sprinkler head: back and forth, not all the way round.
        class Turner : MonoBehaviour { public Vector3 At; void Update() => transform.SetPositionAndRotation(At, Quaternion.Euler(-38, Mathf.PingPong(Time.time * 55, 230), 0)); }

        // ---------- Snow on the street ----------

        /// Main Street after a few days of it: shoveled into long banks on the curb, a snowman or two on the lawns nearby.
        void WinterStreet(Vector3 cam)
        {
            bool want = Season.Deep > 0.3f && Flat(cam - new Vector3(30, 0, -62)).magnitude < 320;
            if (!want) { if (wintry != null && (Season.Deep < 0.2f || Flat(cam - new Vector3(30, 0, -62)).magnitude > 380)) { Destroy(wintry.gameObject); wintry = null; } return; }
            if (wintry != null) return;
            wintry = new GameObject("Winter").transform; wintry.SetParent(Town.transform, false); var snow = PocketPet.Surf.Get("snow", "#E4E9F0", 1, true) ?? Mt("#E4E9F0", 0.2f); var grey = PocketPet.Surf.Get("snow", "#AEB2B8", 1, true) ?? snow; var rng = new System.Random(12); float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            foreach (var (x0, x1) in new[] { (-39f, -4f), (-4f, 34f), (46f, 75f), (75f, 105f) })
                FolkKit(wintry, "Snow banks", k =>
                {
                    foreach (int side in new[] { -1, 1 })
                    {
                        float z = side > 0 ? -57.85f : -66.15f;
                        for (float x = x0; x < x1;)
                        {
                            float len = R(2.6f, 5.5f); if (Town.MainDoorNear(x + len / 2, side > 0, len / 2 + 0.9f)) { x += 1; continue; }
                            Bank(k, snow, grey, x, Mathf.Min(x1, x + len), z, side, R(0.22f, 0.46f), rng); x += len + R(0.4f, 2.2f);
                        }
                    }
                });
            // Snowmen on the three lawns closest to Main Street, each a little different.
            lawnsAt.Sort((a, b) => (a - new Vector3(-60, 0, 0)).sqrMagnitude.CompareTo((b - new Vector3(-60, 0, 0)).sqrMagnitude));
            for (int i = 0; i < 5 && i < lawnsAt.Count; i++) if (i != 2) { var man = Snowman(wintry, i, snow); var at = lawnsAt[i] + new Vector3(0.8f, 0, 0); at.y = Town.GroundY(at.x, at.z, 0); man.transform.SetPositionAndRotation(at, Quaternion.Euler(0, 160 + i * 47, 0)); }
        }

        /// A long heap with a soft uneven back, dirty where the plow threw it.
        static void Bank(Kit k, Material snow, Material grey, float x0, float x1, float z, int side, float high, System.Random rng)
        {
            const int Across = 6; int n = Mathf.Max(4, Mathf.RoundToInt((x1 - x0) / 0.35f)); var g = new Vector3[n + 1, Across + 1]; float seed = (float)rng.NextDouble() * 50;
            for (int i = 0; i <= n; i++) for (int j = 0; j <= Across; j++)
                {
                    float t = i / (float)n, u = j / (float)Across * 2 - 1, end = Mathf.Sqrt(Mathf.Clamp01(1 - Mathf.Pow(Mathf.Abs(t * 2 - 1), 5))), x = Mathf.Lerp(x0, x1, t), rough = 0.72f + 0.56f * Mathf.PerlinNoise(x * 1.9f + seed, u * 1.7f + seed);
                    g[i, j] = new Vector3(x, 0.02f + high * end * Mathf.Pow(Mathf.Clamp01(1 - u * u), 0.7f) * rough, z + u * 0.5f * (0.55f + 0.45f * end));
                }
            k.Sheet(g, (i, j) => (side > 0 ? j < 2 : j >= Across - 2) ? grey : snow);
        }

        GameObject Snowman(Transform parent, int which, Material snow)
        {
            var coal = Mt("#17181B", 0.35f); var carrot = Mt("#E9782A", 0.35f); var stick = Mt("#5B432E", 0.15f); var scarf = Mt(new[] { "#C2322B", "#2C6E9B", "#2F7D4B", "#D9A62E", "#7A3E8F" }[which % 5], 0.15f);
            return FolkKit(parent, "Snowman", k =>
            {
                void Roll(float y, float r) { k.Dome(snow, new Vector3(0, y, 0), r, r * 0.92f, 22, 8); var ring = new Vector3[9, 23]; for (int a = 0; a <= 8; a++) for (int b = 0; b <= 22; b++) { float p = a / 8f * Mathf.PI / 2, q = b / 22f * Mathf.PI * 2; ring[a, b] = new Vector3(Mathf.Cos(q) * Mathf.Cos(p) * r, y - Mathf.Sin(p) * r * 0.85f, Mathf.Sin(q) * Mathf.Cos(p) * r); } k.Sheet(ring, (a, b) => snow); }
                Roll(0.40f, 0.48f); Roll(1.02f, 0.34f); Roll(1.50f, 0.235f);
                foreach (int s in new[] { -1, 1 }) { k.Dome(coal, new Vector3(s * 0.08f, 1.55f, 0.205f), 0.028f, 0.03f, 8, 3); k.Tube(stick, new Vector3(s * 0.28f, 1.10f, 0), new Vector3(s * 0.78f, 1.36f + which * 0.03f, 0.08f), 0.017f, 6, true, 0.011f); k.Tube(stick, new Vector3(s * 0.66f, 1.30f, 0.06f), new Vector3(s * 0.74f, 1.47f, 0.02f), 0.010f, 5); k.Tube(stick, new Vector3(s * 0.66f, 1.30f, 0.06f), new Vector3(s * 0.83f, 1.28f, 0.15f), 0.010f, 5); }
                k.Tube(carrot, new Vector3(0, 1.49f, 0.21f), new Vector3(0.01f, 1.47f, 0.42f), 0.034f, 10, true, 0.006f); for (int i = -2; i <= 2; i++) k.Dome(coal, new Vector3(i * 0.038f, 1.395f + i * i * 0.008f, 0.212f), 0.013f, 0.014f, 6, 2);
                for (int i = 0; i < 3; i++) k.Dome(coal, new Vector3(0, 0.92f + i * 0.11f, 0.335f - Mathf.Abs(i - 1) * 0.015f), 0.022f, 0.022f, 8, 3);
                k.Ring(scarf, new Vector3(0, 1.27f, 0), 0.225f, 0.09f, 22); k.Tube(scarf, new Vector3(0.12f, 1.31f, 0.18f), new Vector3(0.17f, 0.94f, 0.33f), 0.045f, 8);
                if (which % 2 == 0) { k.Cyl(coal, new Vector3(0, 1.70f, 0), 0.25f, 0.022f, 20); k.Cyl(coal, new Vector3(0, 1.72f, 0), 0.165f, 0.24f, 20, true, 0.5f, 0.175f); k.Ring(scarf, new Vector3(0, 1.725f, 0), 0.171f, 0.05f, 20); }
                else { k.Dome(scarf, new Vector3(0, 1.62f, 0), 0.215f, 0.2f, 18, 6); k.Dome(snow, new Vector3(0, 1.80f, 0), 0.05f, 0.06f, 10, 4); }
            });
        }
    }
}

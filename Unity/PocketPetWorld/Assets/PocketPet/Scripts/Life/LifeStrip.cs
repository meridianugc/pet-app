using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Racing at Redline Dragway. Pull in, stop, tap Race: the camera walks the pits and you swipe
    /// through the regulars and their real cars (no menus). Heat the tires in the water box, roll to
    /// the line, launch on the green. Real reaction times, 60 ft, eighth, quarter mile and trap speed.
    public partial class Life
    {
        class Racer
        {
            public string Name, Tint, Paint, Body, Glow; public int Stake, Skin, Hair, Top, Bottom;
            public int[] Cars;                 // what they bring to each class: Street, Pro, Outlaw
            public float React, Edge;          // reaction time, and how far off your car's perfect pass they run
            public float[] Par;                // the slowest they'll ever run in each class
            public Car Ride; public Avatar Who; public Car.Model Spec; public int Showing = -1;
            public List<float> X, V;   // their run, worked out ahead: distance and speed every 60th of a second
            public float Et, Sixty, Eighth, Mph;
        }

        // Everyone tunes to the car you bring: Edge is their quarter mile against the best pass your car
        // could possibly make. The first few forgive a messy run. Rita leaves you nothing but a clean light,
        // a launch in the green and every shift on the money. Par keeps a slow car from beating the top of a class.
        static readonly Racer[] rivals =
        {
            new Racer { Name = "BIG EARL", Tint = "#C8322B", Paint = "#7A4A2B", Cars = new[] { 4, 8, 8 }, Stake = 200, React = 0.25f, Edge = 0.085f, Par = new[] { 27f, 13.4f, 10.2f }, Body = "Casual_Bald", Skin = 1, Hair = 1, Top = 3, Bottom = 1 },
            new Racer { Name = "PENNY LANE", Tint = "#2D6CDF", Paint = "#E86FA8", Cars = new[] { 1, 5, 16 }, Stake = 500, React = 0.22f, Edge = 0.068f, Par = new[] { 18f, 13f, 9.9f }, Body = "Casual2_Female", Skin = 2, Hair = 3, Top = 5, Bottom = 2 },
            new Racer { Name = "SMOOTH ROY", Tint = "#F2C14E", Paint = "#1F6F5C", Cars = new[] { 7, 8, 5 }, Stake = 1000, React = 0.2f, Edge = 0.054f, Par = new[] { 16.2f, 12.5f, 9.7f }, Body = "Suit_Male", Skin = 4, Hair = 0, Top = 1, Bottom = 0 },
            new Racer { Name = "MAMA TORQUE", Tint = "#3E9E5C", Paint = "#5B2C83", Cars = new[] { 9, 9, 9 }, Stake = 2000, React = 0.18f, Edge = 0.042f, Par = new[] { 14.8f, 11.9f, 9.5f }, Body = "Worker_Female", Skin = 3, Hair = 2, Top = 7, Bottom = 3 },
            new Racer { Name = "RALLY KAT", Tint = "#8E6CDE", Paint = "#F4F3EF", Cars = new[] { 14, 12, 12 }, Stake = 4000, React = 0.16f, Edge = 0.031f, Par = new[] { 14f, 11.2f, 9.3f }, Body = "Casual3_Female", Skin = 1, Hair = 5, Top = 2, Bottom = 4 },
            new Racer { Name = "ACE CALLOWAY", Tint = "#E07A1F", Paint = "#C8322B", Cars = new[] { 15, 13, 13 }, Stake = 7500, React = 0.14f, Edge = 0.021f, Par = new[] { 13.4f, 10.6f, 9.1f }, Body = "Casual2_Male", Skin = 2, Hair = 1, Top = 0, Bottom = 1 },
            new Racer { Name = "GHOST", Tint = "#1F9EA8", Paint = "#DDE3EA", Cars = new[] { 6, 12, 16 }, Stake = 15000, React = 0.12f, Edge = 0.012f, Par = new[] { 12.8f, 10.1f, 8.9f }, Body = "Casual3_Male", Skin = 0, Hair = 4, Top = 6, Bottom = 0, Glow = "#5AB8FF" },
            new Racer { Name = "REDLINE RITA", Tint = "#FF4B3A", Paint = "#16181D", Cars = new[] { 13, 16, SuperCar }, Stake = 30000, React = 0.09f, Edge = 0.004f, Par = new[] { 12.2f, 9.6f, 8.7f }, Body = "Suit_Female", Skin = 3, Hair = 0, Top = 9, Bottom = 0, Glow = "#FF2F2F" },
        };
        const int SuperCar = -1;   // the hypercar, which isn't on the dealer's lot
        static readonly string[] ClassName = { "STREET", "PRO", "OUTLAW" };
        static readonly float[] ClassStake = { 1, 1.5f, 2.5f };
        static readonly int[] ClassCrown = { 25000, 50000, 100000 };
        static readonly int[] RaceKit = { 1, 1, 0, 0, 2, 0, 1 };
        int stripClass; float stripBestCar = 17, stripTrap = 35;   // your car's class, its best possible quarter mile, and the speed there

        static int ClassOf(float et) => et > 12 ? 0 : et > 9.5f ? 1 : 2;
        int StakeOf(int i) => Mathf.RoundToInt(rivals[i].Stake * ClassStake[stripClass]);
        int BeatMask { get => stripClass == 0 ? Save.stripBeat : stripClass == 1 ? Save.stripBeatPro : Save.stripBeatOutlaw; set { if (stripClass == 0) Save.stripBeat = value; else if (stripClass == 1) Save.stripBeatPro = value; else Save.stripBeatOutlaw = value; } }

        static string Strength(Car.Model m) => m.Drag >= 1.05f ? "BUILT FOR STRAIGHTS" : m.Drift >= 1.1f ? "BUILT FOR DRIFTING" : "ALL-ROUNDER";

        enum StripPhase { Off, Pick, Burnout, Stage, Tree, Run, Done }
        StripPhase strip;
        bool StripOn => strip != StripPhase.Off;
        Transform stripRoot;
        int stripPick;                       // 0 is a solo pass, 1..8 the rivals
        Racer foe; int stripStake;
        float stripClock, stripHeat, stripRoll, stripMoved, foeReact, foeX;
        float runSixty, runEighth, runEt, runMph, runReact, stripWait;
        bool stripRed, foeRed, stripCrossed, stripPaid, stripChute, stripSlipUp, stripWon;
        Car stripCar;

        void SetUpStrip()
        {
            stripRoot = new GameObject("Dragway regulars").transform;
            stripRoot.SetParent(transform, false);
            foreach (var r in rivals) { r.Ride = null; r.Who = null; r.Showing = -1; }
            MeetTheCar(Car.Lineup[8], 0);
        }

        /// Everyone's cars and times, set against the car you brought.
        void MeetTheCar(Car.Model mine, float nitro)
        {
            // Times from before cars had their real power can't be matched any more: start the record over, once.
            if (!Save.stripReal) { Save.stripReal = true; Save.stripBest = Save.stripBestMph = 0; }
            stripBestCar = Pass(mine, 1, nitro, null, out stripTrap);
            stripClass = ClassOf(stripBestCar);
            for (int i = 0; i < rivals.Length; i++)
            {
                var r = rivals[i];
                int which = r.Cars[stripClass];
                var like = which == SuperCar ? SuperSpec : Car.Lineup[which];
                float target = Mathf.Min(stripBestCar * (1 + r.Edge), r.Par[stripClass]);
                // Find the build that runs exactly that: more engine and more top end together.
                float lo = 0.25f, hi = 5;
                for (int n = 0; n < 26; n++) { float mid = (lo + hi) / 2; if (Pass(mine, mid, 0, null, out _) > target) lo = mid; else hi = mid; }
                if (mine.Real) { r.Spec = mine.Copy(); r.Spec.Pace = mine.Pace * hi; }
                else r.Spec = new Car.Model { Accel = mine.Accel * mine.Drag * hi * hi, TopSpeed = mine.TopSpeed * hi };
                r.Spec.Brand = like.Brand; r.Spec.Name = like.Name; r.Spec.Kit = like.Kit; r.Spec.Engine = like.Engine; r.Spec.Width = like.Width; r.Spec.Grip = like.Grip; r.Spec.Paint = r.Paint; r.Spec.Loud = 1.2f; r.Spec.Drag = 1; r.Spec.Build = like.Build;
                Pass(r.Spec, 1, 0, r, out _);
                if (r.Ride != null && r.Showing != which) { Destroy(r.Ride.gameObject); r.Ride = null; SpawnRacer(i); }
                else if (r.Ride != null) r.Ride.Spec = r.Spec;
            }
        }

        /// A perfect pass with this much car, using the same engine and drag math the cars drive with.
        /// Returns the quarter-mile time; fills in the racer's run when you hand one over.
        static float Pass(Car.Model m, float scale, float nitro, Racer r, out float trap)
        {
            var real = m.Real ? m.Power : null;
            float accel = real != null ? 0 : m.Accel * m.Drag * scale * scale, topSpeed = real != null ? 0 : m.TopSpeed * scale;
            if (r != null) { r.X = new List<float>(); r.V = new List<float>(); r.Sixty = r.Eighth = r.Et = 0; }
            float v = 0, x = 0; const float dt = 1 / 60f;
            for (int i = 0; i < 4200; i++)
            {
                if (r != null) { r.X.Add(x); r.V.Add(v); }
                bool boost = nitro > 0 && i > 36;
                if (boost) nitro -= dt;
                if (real != null) v = Mathf.Max(0, v + real.Net(v / scale, boost) * scale * scale * dt);
                else
                {
                    float top = topSpeed * 1.25f * (boost ? 1.3f : 1);
                    v += accel * (boost ? 2.3f : 1) * (1 - Mathf.Clamp01(v / top) * 0.85f) * dt;
                    v = Mathf.Clamp(v - (0.6f + v * 0.04f) * dt, 0, top);
                }
                x += v * dt;
                float now = (i + 1) * dt;
                if (r != null && r.Sixty == 0 && x >= 18.29f) r.Sixty = now - (x - 18.29f) / v;
                if (r != null && r.Eighth == 0 && x >= 201.17f) r.Eighth = now - (x - 201.17f) / v;
                if (x >= Town.StripMile)
                {
                    trap = v;
                    float et = now - (x - Town.StripMile) / v;
                    if (r != null) { r.Et = et; r.Mph = v * 2.237f; r.X.Add(x); r.V.Add(v); }
                    return et;
                }
            }
            trap = v;
            if (r != null) { r.Et = 70; r.Mph = v * 2.237f; r.Sixty = r.Eighth = 70; }
            return 70;
        }

        static float RunAt(List<float> list, float t)
        {
            float f = Mathf.Clamp(t * 60, 0, list.Count - 1.001f); int i = (int)f;
            return Mathf.Lerp(list[i], list[i + 1], f - i);
        }

        bool Beat(int i) => (BeatMask & (1 << i)) != 0;
        int RacedBit(int i) => 1 << (i + stripClass * 8);
        bool RacedToday(int i) => Save.stripDay == Save.day && (Save.stripRaced & RacedBit(i)) != 0;
        bool RacerOpen(int i) => i == 0 || Beat(i - 1);

        /// The dash button when you're stopped inside the grounds.
        bool StripAction(out string text, out System.Action act)
        {
            text = null; act = null;
            var p = MyCar.transform.position;
            if (StripOn || boating || Abroad.Here != null || Mathf.Abs(MyCar.Speed) > 0.6f || !Town.StripArea.Contains(new Vector2(p.x, p.z))) return false;
            text = "Race"; act = OpenPits;
            return true;
        }

        // ---------- Every frame ----------

        readonly List<Vector3>[] cruisePath = new List<Vector3>[2];
        readonly Racer[] cruise = new Racer[2];
        int cruiseStage; float cruiseClock, cruiseWait; int cruiseTurn;

        void StripTick()
        {
            if (stripRoot == null || Town == null) return;
            var at = InCar ? MyCar.transform.position : You.transform.position;
            bool near = Abroad.Here == null && at.x > Town.StripArea.xMin - 260 && at.x < Town.StripArea.xMax + 260 && at.z > 180 && at.z < Town.StripArea.yMax + 60;
            if (stripRoot.gameObject.activeSelf != near) stripRoot.gameObject.SetActive(near);
            float flood = near ? Mathf.Clamp01((darkness - 0.05f) / 0.6f) : 0;
            foreach (var l in Town.StripLights) { bool on = flood > 0.01f; if (l.enabled != on) l.enabled = on; if (on) l.intensity = flood * 22; }
            // The whole place is floodlit at night: lift the light around you as you come in.
            float inside = flood * Mathf.Clamp01(1 - Mathf.Max(Mathf.Abs(at.x - Town.StripArea.center.x) - Town.StripArea.width / 2, Mathf.Abs(at.z - Town.StripArea.center.y) - Town.StripArea.height / 2) / 40);
            if (inside > 0.01f)
            {
                RenderSettings.ambientSkyColor = Color.Lerp(RenderSettings.ambientSkyColor, Shapes.Hex("#AEB8CC"), inside * 0.6f);
                RenderSettings.ambientEquatorColor = Color.Lerp(RenderSettings.ambientEquatorColor, Shapes.Hex("#C9BFB2"), inside * 0.6f);
                RenderSettings.ambientGroundColor = Color.Lerp(RenderSettings.ambientGroundColor, Shapes.Hex("#6E665C"), inside * 0.6f);
                if (Lighting.Sun != null) { Lighting.Sun.intensity = Mathf.Lerp(Lighting.Sun.intensity, 0.75f, inside); Lighting.Sun.color = Color.Lerp(Lighting.Sun.color, Shapes.Hex("#FFF1D6"), inside); }
            }
            if (!near) { if (StripOn) StripQuit(false); return; }
            // The regulars show up one per frame, so driving past never hitches.
            if (rivals[0].Ride == null && MyCar != null) MeetTheCar(MyCar.Spec, MyCar.NitroCap);
            for (int i = 0; i < rivals.Length; i++)
                if (rivals[i].Ride == null) { SpawnRacer(i); break; }
            if (InCar && Town.StripArea.Contains(new Vector2(at.x, at.z)) && !StripOn && Save.First("redline dragway"))
                Toast("Welcome to Redline Dragway! Stop anywhere in here and tap Race.");
            if (StripOn) StripRace(); else Cruise();
        }

        void SpawnRacer(int i)
        {
            var r = rivals[i];
            var p = Town.StripPit(i);
            r.Ride = Car.Spawn(stripRoot, r.Spec, p, 180);
            r.Ride.Ai = true;
            r.Ride.SetUpSound();
            r.Ride.EngineMods(new EngineParts { Cam = 1 + i % 3, Exhaust = 3, ExhaustName = i % 2 == 0 ? "Kooks" : "Borla ATAK", Intake = 2 });   // race cars: open pipes, choppy idles
            if (BlenderCar.Is(r.Spec.Kit)) BlenderCar.ApplyKit(r.Ride, stripClass > 0 || i >= 4 ? RaceKit : null, r.Glow);
            r.Showing = r.Cars[stripClass];
            if (r.Who != null) return;
            r.Who = Avatar.Spawn(stripRoot, r.Body, r.Skin, r.Hair, r.Top, r.Bottom, r.Name);
            r.Who.transform.SetPositionAndRotation(p + new Vector3(1.95f, 0, -2.6f), Quaternion.Euler(0, 200, 0));
            r.Who.Play("idle", false, true);
        }

        void ParkRacer(Racer r)
        {
            if (r?.Ride == null) return;
            r.Ride.StripRun = r.Ride.Burning = false; r.Ride.Heard = 0;
            r.Ride.Drive(Town.StripPit(System.Array.IndexOf(rivals, r)), Quaternion.Euler(0, 180, 0), 0, false);
        }

        /// When you're not racing, the regulars make passes of their own: out of the pits, up to the
        /// tree, down the track, and home along the return road.
        void Cruise()
        {
            if (rivals[7].Ride == null) return;
            float dt = Time.deltaTime;
            cruiseClock += dt;
            float lineZ(Racer r) => Town.StripStart - r.Ride.Length / 2;
            if (cruiseStage == 0)
            {
                if (cruiseClock < 4) return;
                int a = cruiseTurn % 4; cruiseTurn++;
                cruise[0] = rivals[a]; cruise[1] = rivals[a + 4];
                for (int i = 0; i < 2; i++)
                {
                    float x = Town.StripX + (i == 0 ? -1 : 1) * Town.StripLane;
                    var pit = Town.StripPit(System.Array.IndexOf(rivals, cruise[i]));
                    cruisePath[i] = new List<Vector3> { new Vector3(pit.x, 0, 457), new Vector3(Mathf.MoveTowards(pit.x, x, 6), 0, 453), new Vector3(Mathf.MoveTowards(x, pit.x, 5), 0, 455), new Vector3(x, 0, 464), new Vector3(x, 0, lineZ(cruise[i])) };
                }
                cruiseStage = 1; cruiseClock = 0;
            }
            else if (cruiseStage == 1)
            {
                bool there = true;
                for (int i = 0; i < 2; i++) there &= Follow(cruise[i].Ride, cruisePath[i], 8, dt);
                if (there) { cruiseStage = 2; cruiseClock = 0; }
            }
            else if (cruiseStage == 2)
            {
                // Nobody launches while you're out on the track.
                if (cruiseClock < 2.5f && InCar && Mathf.Abs(MyCar.transform.position.x - Town.StripX) < 9.4f && MyCar.transform.position.z > Town.StripBoxZ - 8 && MyCar.transform.position.z < Town.StripEndZ) cruiseClock = 0;
                float t = cruiseClock - 1;
                bool go = t >= 1.5f;
                for (int i = 0; i < 2; i++)
                {
                    Town.SetTree(i, true, true, go || t < 0 ? 0 : 1 + (int)(t / 0.5f), go, false);
                    float run = t - 1.5f - cruise[i].React;
                    if (run > 0) RunPass(cruise[i], run, i, 0.5f);
                }
                if (t - 1.5f > Mathf.Max(cruise[0].Et, cruise[1].Et) + 7)
                {
                    cruiseStage = 3; cruiseClock = 0;
                    for (int i = 0; i < 2; i++)
                    {
                        Town.SetTree(i, false, false, 0, false, false);
                        cruise[i].Ride.StripRun = false; cruise[i].Ride.Heard = 0;
                        var pit = Town.StripPit(System.Array.IndexOf(rivals, cruise[i]));
                        float x = cruise[i].Ride.transform.position.x, ret = Town.StripReturnX;
                        cruisePath[i] = new List<Vector3> { new Vector3(x, 0, 1166), new Vector3(x - 5, 0, 1175), new Vector3(ret + 6, 0, 1176), new Vector3(ret, 0, 1168), new Vector3(ret, 0, 470), new Vector3(Mathf.MoveTowards(ret, pit.x, 6), 0, 455), new Vector3(Mathf.MoveTowards(pit.x, ret, 5), 0, 453), new Vector3(pit.x, 0, 450) };
                    }
                }
            }
            else
            {
                bool home = true;
                // The right-lane car follows the other one back.
                if (cruiseClock > 0) home &= Follow(cruise[0].Ride, cruisePath[0], 20, dt);
                home &= cruiseClock > 4 && Follow(cruise[1].Ride, cruisePath[1], 20, dt);
                if (home) { CruiseReset(); }
            }
        }

        void CruiseReset()
        {
            if (cruiseStage != 0) foreach (var r in cruise) ParkRacer(r);
            cruiseStage = 0; cruiseClock = 0;
            for (int i = 0; i < 2; i++) Town.SetTree(i, false, false, 0, false, false);
        }

        /// Drives a car along a line of points; true once it's at the last one.
        bool Follow(Car c, List<Vector3> path, float speed, float dt)
        {
            if (path.Count == 0) { c.Drive(c.transform.position, c.transform.rotation, 0, true); return true; }
            var p = c.transform.position; var to = path[0] - p; to.y = 0;
            // Wait for you if you're in the way, but not forever.
            var ahead = MyCar != null && InCar ? MyCar.transform.position - p : Vector3.one * 99;
            bool blocked = ahead.magnitude < 9 && Vector3.Dot(ahead.normalized, c.transform.forward) > 0.7f;
            if (!blocked) cruiseWait = Mathf.Max(0, cruiseWait - dt * 0.3f); else cruiseWait += dt;
            if (blocked && cruiseWait < 6) { c.Drive(p, c.transform.rotation, 0, true); return false; }
            float want = path.Count == 1 ? Mathf.Clamp(to.magnitude * 1.2f, 1, speed) : Mathf.Abs(Vector3.SignedAngle(c.transform.forward, to, Vector3.up)) > 12 || to.magnitude < 10 ? Mathf.Min(speed, 7) : speed;
            float v = Mathf.MoveTowards(c.Speed, want, 9 * dt), step = v * dt;
            if (to.magnitude <= Mathf.Max(step, path.Count > 1 ? 1.5f : 0.05f)) { path.RemoveAt(0); return false; }
            float yaw = Mathf.MoveTowardsAngle(c.transform.eulerAngles.y, Quaternion.LookRotation(to).eulerAngles.y, 110 * dt);
            c.Drive(p + to.normalized * step, Quaternion.Euler(0, yaw, 0), v, v < c.Speed - 0.02f);
            return false;
        }

        /// Puts a rival where their pass has them, t seconds after they left the line.
        void RunPass(Racer r, float t, int lane, float heard)
        {
            var c = r.Ride;
            float x, v; bool braking = false;
            if (t < r.Et) { x = RunAt(r.X, t); v = RunAt(r.V, t); }
            else
            {
                // Shutdown: brake evenly to a stop before the turnoff.
                float v0 = r.V[r.V.Count - 1], room = 200, a = v0 * v0 / (2 * room), s = Mathf.Min(t - r.Et, v0 / a);
                x = Town.StripMile + v0 * s - a * s * s / 2; v = v0 - a * s; braking = true;
                if (t < r.Et + 0.2f) Town.SetStripBoard(lane, r.Et.ToString("0.000") + "\n" + Mathf.RoundToInt(r.Mph) + " MPH");
            }
            c.StripRun = true; c.AiGas = braking ? 0 : 1; c.Heard = heard;
            float lx = Town.StripX + (lane == 0 ? -1 : 1) * Town.StripLane;
            c.Drive(new Vector3(lx, 0, Town.StripStart - c.Length / 2 + x), Quaternion.identity, v, braking);
        }

        // ---------- The pits: pick who to race by looking at their car ----------

        RectTransform pitsUi; Text pitName, pitCar, pitStake, pitEt; Image[] pitPips; Image[] pitArcs; Image pitGo; Image pitGoIcon;
        Vector3 pitEye, pitLook; float pitOrbit; float pitSwipe = float.NaN;

        void OpenPits()
        {
            if (Save.wanted > 0) { Toast("Lose the police first. They don't let you race with cops outside.", true); return; }
            if (MyCar.Fuel < 6) { Toast("You need a little gas in the tank to race.", true); return; }
            StripClean();
            foe = null;
            if (cruiseStage != 0) CruiseReset();
            MeetTheCar(MyCar.Spec, MyCar.NitroCap);
            for (int i = 0; i < rivals.Length; i++) if (rivals[i].Ride == null) SpawnRacer(i);
            strip = StripPhase.Pick;
            stripCar = MyCar;
            MyCar.Stop();
            Dash.SetAction(null, null);
            Dash.Show(false);
            // Bring your car into the paddock, out in the aisle where they can all see it.
            MyCar.transform.SetPositionAndRotation(new Vector3(-336, 0, 466), Quaternion.Euler(0, 200, 0));
            MyCar.Stop();
            stripPick = 0;
            for (int i = 0; i < rivals.Length; i++) if (RacerOpen(i) && !Beat(i)) stripPick = i + 1;
            if (Beat(rivals.Length - 1)) stripPick = rivals.Length;
            Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null;
            Rig.Cam.fieldOfView = 44;
            BuildPits();
            ShowPit(true);
            Sfx("ui_open_002", 0.5f);
        }

        static Text Lit(Transform parent, string text, int size, Color color, Vector2 anchor, Vector2 pos, Vector2 box, TextAnchor align = TextAnchor.MiddleCenter)
        {
            var t = Ui.Label("Text", parent, text, size, color, true, align);
            Ui.Place(t.rectTransform, anchor, anchor, pos, box);
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            var s = t.gameObject.AddComponent<Shadow>(); s.effectColor = new Color(0, 0, 0, 0.75f); s.effectDistance = new Vector2(2, -3);
            return t;
        }

        static Image Gauge(Transform parent, Color color, Vector2 anchor, Vector2 pos, float size, string icon)
        {
            Image Ring(Color c, float fill)
            {
                var img = new GameObject("Ring", typeof(RectTransform)).AddComponent<Image>();
                img.transform.SetParent(parent, false);
                img.sprite = Icons.Ring(0.13f); img.color = c; img.raycastTarget = false;
                img.type = Image.Type.Filled; img.fillMethod = Image.FillMethod.Radial360; img.fillOrigin = (int)Image.Origin360.Bottom; img.fillClockwise = true; img.fillAmount = fill;
                Ui.Place(img.rectTransform, anchor, new Vector2(0.5f, 0.5f), pos, Vector2.one * size);
                return img;
            }
            var back = Ui.Panel("Back", parent, new Color(0.05f, 0.06f, 0.1f, 0.62f), true);
            back.type = Image.Type.Simple; back.raycastTarget = false;
            Ui.Place(back.rectTransform, anchor, new Vector2(0.5f, 0.5f), pos, Vector2.one * size);
            Ring(new Color(1, 1, 1, 0.14f), 1);
            var fillRing = Ring(color, 0);
            var ic = new GameObject("Icon", typeof(RectTransform)).AddComponent<Image>();
            ic.transform.SetParent(parent, false);
            ic.sprite = Icons.Get(icon); ic.color = Color.white; ic.raycastTarget = false;
            Ui.Place(ic.rectTransform, anchor, new Vector2(0.5f, 0.5f), pos, Vector2.one * size * 0.46f);
            return fillRing;
        }

        /// A picture button that stays a true circle at any size.
        static void Round(Transform parent, string icon, Color bg, Color fg, float size, System.Action click, out Image image)
        {
            Hud.RoundButton(parent, icon, bg, fg, size, click, out image);
            image.type = Image.Type.Simple;
        }

        void BuildPits()
        {
            pitsUi = Ui.Rect("Pits", Hud.Safe);
            Ui.Stretch(pitsUi);
            var bottom = new Vector2(0.5f, 0);
            pitName = Lit(pitsUi, "", 92, Color.white, bottom, new Vector2(0, 132), new Vector2(1100, 110));
            pitName.fontStyle = FontStyle.Italic;
            pitCar = Lit(pitsUi, "", 30, new Color(1, 1, 1, 0.85f), bottom, new Vector2(0, 246), new Vector2(1500, 40));
            pitStake = Lit(pitsUi, "", 60, Hud.Gold, bottom, new Vector2(0, 26), new Vector2(700, 76));
            // Three dials for what you're up against: power, top end, quarter mile.
            pitArcs = new[]
            {
                Gauge(pitsUi, Hud.Coral, Vector2.zero, new Vector2(110, 110), 128, "bolt"),
                Gauge(pitsUi, Shapes.Hex("#5AB8FF"), Vector2.zero, new Vector2(256, 110), 128, "run"),
                Gauge(pitsUi, Hud.Mint, Vector2.zero, new Vector2(402, 110), 128, "blank"),
            };
            pitEt = Lit(pitsUi, "", 32, Color.white, Vector2.zero, new Vector2(402, 110), new Vector2(128, 60));
            pitEt.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            Round(pitsUi, "back", Hud.Glass, Color.white, 110, () => Flip(-1), out var l);
            Ui.Place(l.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(26, 20), Vector2.one * 110);
            Round(pitsUi, "play1", Hud.Glass, Color.white, 110, () => Flip(1), out var r);
            Ui.Place(r.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-26, 20), Vector2.one * 110);
            Round(pitsUi, "flag", Hud.Mint, Hud.Ink, 176, PickRace, out pitGo);
            Ui.Place(pitGo.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-44, 34), Vector2.one * 176);
            pitGoIcon = pitGo.transform.Find("Icon").GetComponent<Image>();
            Round(pitsUi, "close", Hud.Glass, Color.white, 86, () => StripQuit(true), out var x);
            Ui.Place(x.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-250, 40), Vector2.one * 86);
            // The ladder: a badge per racer, lit when you've beaten them.
            pitPips = new Image[rivals.Length + 1];
            for (int i = 0; i <= rivals.Length; i++)
            {
                int pick = i;
                bool open = i == 0 || RacerOpen(i - 1), beaten = i > 0 && Beat(i - 1);
                var tint = i == 0 ? Color.white : Shapes.Hex(rivals[i - 1].Tint);
                Round(pitsUi, i == 0 ? "car" : beaten ? "check" : open ? "flag" : "lock", open ? tint : new Color(0.16f, 0.18f, 0.25f, 0.85f), i == 0 ? Hud.Ink : Color.white, 62, () => { stripPick = pick; ShowPit(false); }, out var pip);
                Ui.Place(pip.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2((i - rivals.Length / 2f) * 80, -178), Vector2.one * 62);
                pitPips[i] = pip;
            }
        }

        void Flip(int by) { stripPick = (stripPick + by + rivals.Length + 1) % (rivals.Length + 1); ShowPit(false); }

        void ShowPit(bool snap)
        {
            bool solo = stripPick == 0;
            int i = stripPick - 1;
            var r = solo ? null : rivals[i];
            bool open = solo || RacerOpen(i);
            for (int j = 0; j < pitPips.Length; j++) pitPips[j].rectTransform.localScale = Vector3.one * (j == stripPick ? 1.35f : 0.92f);
            var spec = solo ? MyCar.Spec : r.Spec;
            pitName.text = solo ? "SOLO RUN" : r.Name;
            pitName.color = solo ? Color.white : Color.Lerp(Shapes.Hex(r.Tint), Color.white, 0.35f);
            pitCar.text = solo ? ClassName[stripClass] + "   ·   YOUR " + spec.Name.ToUpperInvariant() + "   ·   " + Horsepower(spec).ToString("N0") + " HP   ·   " + Strength(spec) + (Save.stripBest > 0 ? "   ·   BEST " + Save.stripBest.ToString("0.00") : "") : ClassName[stripClass] + "   ·   " + spec.Full.ToUpperInvariant() + "   ·   " + Horsepower(spec).ToString("N0") + " HP" + (r.Et < stripBestCar ? (MyCar.NitroCap <= 0 ? "   ·   YOU'LL NEED NITROUS OR MORE POWER" : "   ·   YOU'LL NEED MORE POWER") : "");
            stripStake = solo || !open || RacedToday(i) ? 0 : StakeOf(i);
            pitStake.text = solo ? "FREE" : !open ? "BEAT " + rivals[i - 1].Name : stripStake == 0 ? "FOR FUN" : "$" + StakeOf(i).ToString("N0") + (i == rivals.Length - 1 && !Beat(i) ? "  +  CROWN" : "");
            pitStake.color = open ? Hud.Gold : Hud.Coral;
            pitArcs[0].fillAmount = spec.Real ? Mathf.InverseLerp(11, 1.3f, ZeroToSixty(spec)) : Mathf.Clamp01(spec.Accel / 46f);
            pitArcs[1].fillAmount = Mathf.Clamp01(spec.TopSpeed / (spec.Real ? 135f : 85f));
            float et = solo ? stripBestCar : r.Et;
            pitArcs[2].fillAmount = et > 0 ? Mathf.InverseLerp(20, 4, et) : 0;
            pitEt.text = et > 0 ? et.ToString("0.0") : "?";
            pitGo.color = open ? Hud.Mint : new Color(0.16f, 0.18f, 0.25f, 0.9f);
            pitGoIcon.sprite = Icons.Get(open ? "flag" : "lock");
            pitGoIcon.color = open ? Hud.Ink : Color.white;
            pitOrbit = 0;
            if (!solo && r.Who != null) r.Who.Play(open ? "victory" : "idle", true, !open);
            if (snap) PitsCamera(true);
        }

        void PitsCamera(bool snap)
        {
            var c = stripPick == 0 ? MyCar : rivals[stripPick - 1].Ride;
            pitOrbit += Time.unscaledDeltaTime * 5;
            float yaw = c.transform.eulerAngles.y + 14 + Mathf.Sin(pitOrbit * 0.05f) * 5;
            var look = c.transform.position + Vector3.up * 0.55f;
            var eye = c.transform.position + Quaternion.Euler(0, yaw, 0) * new Vector3(0, 1.45f, 7.6f);
            float k = snap ? 1 : 1 - Mathf.Exp(-Time.unscaledDeltaTime * 7);
            pitEye = Vector3.Lerp(pitEye, eye, k); pitLook = Vector3.Lerp(pitLook, look, k);
            Rig.Cam.nearClipPlane = 0.2f;
            Rig.Cam.transform.SetPositionAndRotation(pitEye, Quaternion.LookRotation(pitLook - pitEye));
        }

        void PitsSwipe()
        {
            float x = Input.touchCount > 0 ? Input.GetTouch(0).position.x : Input.mousePosition.x;
            bool held = Input.touchCount > 0 || Input.GetMouseButton(0);
            if (!held) { pitSwipe = float.NaN; return; }
            if (float.IsNaN(pitSwipe)) { pitSwipe = x; return; }
            float moved = (x - pitSwipe) / Screen.width;
            if (Mathf.Abs(moved) > 0.12f) { Flip(moved < 0 ? 1 : -1); Sfx("ui_click_002", 0.4f); pitSwipe = float.PositiveInfinity; }
            else if (float.IsInfinity(pitSwipe)) { }
        }

        void PickRace()
        {
            int i = stripPick - 1;
            if (i >= 0 && !RacerOpen(i)) { Toast("Beat " + rivals[i - 1].Name + " first.", true); return; }
            stripStake = i < 0 || RacedToday(i) ? 0 : StakeOf(i);
            if (stripStake > 0 && !CanBuy(Save, stripStake)) { Toast("You need $" + stripStake.ToString("N0") + " to put up.", true); return; }
            foe = i < 0 ? null : rivals[i];
            ToTheBox();
        }

        // ---------- The race ----------

        /// Lines both cars up at the water box.
        void ToTheBox()
        {
            StripClean();
            strip = StripPhase.Burnout;
            stripClock = stripHeat = stripRoll = stripWait = foeX = 0;
            runSixty = runEighth = runEt = runMph = runReact = 0;
            stripRed = foeRed = stripCrossed = stripChute = stripSlipUp = stripWon = false;
            stripMoved = -1;
            stripRevs = 0; stripGear = 0; stripCut = stripLimit = 0; stripCutPower = 1; shiftsPerfect = shiftsDone = 0; stripWaver = Random.value * 50;
            MyCar.StripPower = 1; MyCar.StripSpin = false;
            stripPaid = stripStake > 0;
            if (stripPaid)
            {
                Spend(stripStake, "Race stake");
                if (Save.stripDay != Save.day) { Save.stripDay = Save.day; Save.stripRaced = 0; }
                Save.stripRaced |= RacedBit(System.Array.IndexOf(rivals, foe));
            }
            if (foe != null)
            {
                foeRed = Random.value < 0.02f;
                foeReact = foeRed ? -0.04f : foe.React + Random.Range(-0.03f, 0.03f);
                foe.Ride.Drive(new Vector3(Town.StripX - Town.StripLane, 0, Town.StripBoxZ), Quaternion.identity, 0, true);
            }
            reverseGear = false;
            MyCar.transform.SetPositionAndRotation(new Vector3(Town.StripX + Town.StripLane, 0, Town.StripBoxZ), Quaternion.identity);
            MyCar.Stop();
            MyCar.StripRun = true;
            MyCar.NitroLeft = MyCar.NitroCap;
            for (int i = 0; i < 2; i++) { Town.SetTree(i, false, false, 0, false, false); Town.SetStripBoard(i, "0.000\n0 MPH"); }
            Dash.Show(true);
            Rig.Mode = CameraRig.View.Chase; Rig.Walker = MyCar.transform; Rig.Yaw = 0; Rig.LookPitch = 14;
            Rig.Snap();
            BuildRaceUi();
        }

        /// Called from the driving code while a race is on: decides what the pedals do in each phase.
        void StripControls(float g, float b)
        {
            var c = MyCar;
            reverseGear = false; reverseHold = 0;
            c.Reverse = false; c.Handbrake = false; c.Burning = c.Held = false; c.Nitro = false;
            c.Throttle = 0; c.Brake = 1; c.Steer = 0;
            float nose = c.transform.position.z + c.Length / 2;
            switch (strip)
            {
                case StripPhase.Burnout:
                    // The line lock holds the front wheels: gas just spins the backs. Let off with the tires in
                    // the green. Too cold slips, and cooked rubber slips too.
                    if (stripBot >= 0) g = stripHeat < 0.88f ? 1 : 0;
                    c.Throttle = g; c.Burning = g > 0.3f;
                    if (c.Burning) stripHeat = Mathf.Min(1.35f, stripHeat + Time.deltaTime / 2.1f);
                    if (stripHeat >= 1.35f || (stripHeat > 0.12f && g < 0.05f) || (b > 0.5f && g < 0.05f)) strip = StripPhase.Stage;
                    break;
                case StripPhase.Stage:
                {
                    // Rolls up and stops itself on the beam.
                    float left = Town.StripStart - nose;
                    float want = left < 0.02f ? 0 : Mathf.Clamp(left * 1.6f, 0.4f, 9);
                    if (c.Speed < want) { c.Launch(Mathf.MoveTowards(c.Speed, want, 10 * Time.deltaTime)); c.Brake = 0; }
                    else c.Launch(want);
                    if (left < 0.02f) c.Stop();
                    HoldRevs(g);
                    break;
                }
                case StripPhase.Tree:
                    HoldRevs(g);
                    break;
                case StripPhase.Run:
                    c.LaunchGrip = TireGrip(stripHeat);
                    c.Nitro = stripBot >= 0 ? stripGear >= 1 : Dash.Nitro;
                    Gearbox(Time.deltaTime);
                    c.Throttle = 1; c.Brake = b;          // your foot stays down; lift with the brake
                    float steer = Dash.ShotGas >= 0 ? Dash.ShotSteer : TipsySteer(Dash.Steer);
                    // Gentle hands at speed: full lock on the strip turns the car about ten degrees a second.
                    float lockRate = c.Speed / Mathf.Max(c.Length * 0.62f, 1) * Mathf.Tan(Mathf.Lerp(34, 13, Mathf.Clamp01(c.Speed / 26)) * c.Spec.Grip * Mathf.Deg2Rad) * Mathf.Rad2Deg;
                    c.Steer = steer * Mathf.Min(0.3f, 10 / Mathf.Max(lockRate, 1));
                    // Big power wanders. It won't hold itself perfectly straight; you do that.
                    float wander = (Mathf.PerlinNoise(stripWaver, stripClock * 0.9f) - 0.5f) * 2 * Mathf.Clamp(c.Spec.Accel / (c.Spec.Real ? 28f : 40f), 0.15f, 1.2f) * 1.6f;
                    c.transform.Rotate(0, wander * Time.deltaTime, 0);
                    if (Mathf.Abs(steer) < 0.15f) c.transform.rotation = Quaternion.RotateTowards(c.transform.rotation, Quaternion.identity, 0.9f * Time.deltaTime);
                    break;
                case StripPhase.Done:
                    if (c.transform.position.z > Town.StripFinish)
                    {
                        float room = Mathf.Max(4, Town.StripStop - 14 - c.transform.position.z), need = c.Speed * c.Speed / (2 * room);
                        c.Brake = Mathf.Max(0.35f, need / c.Spec.Stopping);
                        c.transform.rotation = Quaternion.RotateTowards(c.transform.rotation, Quaternion.identity, 20 * Time.deltaTime);
                    }
                    break;
            }
        }

        // ---------- Launch and gears: where races are won ----------

        float stripRevs, stripCut, stripCutPower = 1, stripWaver; int stripGear, shiftsPerfect, shiftsDone;
        float stripBot = -1;                 // the screenshot tour's driver: 0 perfect, 1 sloppy
        static readonly float[] GearEnds = { 0.3f, 0.5f, 0.68f, 0.86f, 9f };   // share of the car's trap speed where each gear runs out

        /// Best between 75% and 100% heat, worse either side.
        static float TireGrip(float heat) => heat < 0.75f ? Mathf.Lerp(0.6f, 1, heat / 0.75f) : Mathf.Lerp(1, 0.68f, (heat - 1) / 0.35f);

        const float RevMid = 0.7f;
        float RevBand => Mathf.Lerp(0.13f, 0.09f, Mathf.Clamp01(MyCar.Spec.Accel / (MyCar.Spec.Real ? 29f : 42f))) + 0.002f * Skills.Level(Save.skills[(int)Skill.Driving]);
        float ShiftWindow => 0.16f + 0.006f * Skills.Level(Save.skills[(int)Skill.Driving]);

        /// On the line, gas works the revs against the brakes. Keep the needle in the green: it moves slower
        /// in there, so feathering the pedal holds it. Flat on the floor still runs out the top.
        void HoldRevs(float g)
        {
            if (stripBot >= 0) g = stripRevs < RevMid ? 1 : 0;
            bool near = Mathf.Abs(stripRevs - RevMid) < RevBand + 0.03f;
            stripRevs = Mathf.Clamp(stripRevs + (g > 0.3f ? (near ? 0.42f : 0.95f) : (near ? -0.3f : -0.55f)) * Time.deltaTime, 0.12f, 1.1f);
            if (MyCar.Speed < 0.05f) { MyCar.Held = true; MyCar.Throttle = g; }   // heard, not felt, until you launch
        }

        /// How hard the car is pulling right now, m/s each second, in a gear with full power.
        static float Pull(Car c)
        {
            if (c.Spec.Real) return Mathf.Max(0.3f, c.Spec.Power.Net(c.Speed, c.Boosting));
            float top = c.Spec.TopSpeed * 1.25f * (c.Boosting ? 1.3f : 1);
            return Mathf.Max(0.3f, c.Spec.Accel * c.Spec.Drag * (c.Boosting ? 2.3f : 1) * (1 - Mathf.Clamp01(c.Speed / top) * 0.85f) - 0.6f - c.Speed * 0.04f);
        }

        float GearTop => GearEnds[stripGear] * stripTrap;
        /// Seconds until this gear hits the limiter.
        float ToRedline => (GearTop - MyCar.Speed) / Pull(MyCar);

        void Gearbox(float dt)
        {
            var c = MyCar;
            float power = 1;
            c.StripSpin = false;
            if (stripCut > 0) { stripCut -= dt; power = stripCutPower; c.StripSpin = stripSpinning; }
            if (c.Nitro && c.NitroLeft > 0 && stripGear == 0) { power *= 0.38f; c.StripSpin = true; }   // nitrous in first just lights up the tires
            if (stripGear < GearEnds.Length - 1)
            {
                float left = ToRedline;
                bool tap = stripBot >= 0 ? left < (stripBot > 0 ? 0.3f : 0.07f) : Tapped(shiftPad);
                stripLimit = left <= 0.05f ? stripLimit + dt : 0;      // bouncing on the limiter counts, not just touching it
                if (tap || stripLimit > 0.7f)          // miss it completely and the box grabs the next gear for you
                {
                    shiftsDone++; stripSpinning = false; stripLimit = 0;
                    if (left <= 0.001f) { Flash("TOO LATE", Hud.Coral); Cut(0.16f, 0); }
                    else if (left <= ShiftWindow) { shiftsPerfect++; Flash("PERFECT", Hud.Mint); }
                    else if (left <= ShiftWindow + 0.22f) { Flash("GOOD", Hud.Gold); Cut(0.1f, 0); }
                    else { Flash("EARLY", Hud.Coral); Cut(0.38f, 0.4f); }
                    Sfx("ui_click_005", 0.6f);
                    stripGear++;
                }
                else if (left <= 0) power = 0;       // bouncing off the limiter
            }
            c.StripPower = power;
            stripRevs = Mathf.Clamp(c.Speed / Mathf.Max(1, stripGear == GearEnds.Length - 1 ? stripTrap * 1.1f : GearTop), 0.12f, 1.02f);
        }

        bool stripSpinning; float stripLimit;
        void Cut(float seconds, float power) { stripCut = seconds; stripCutPower = power; }

        /// Drops the hammer: in the green it hooks, under it the engine bogs, over it the tires go up in smoke.
        void LaunchNow()
        {
            float off = stripRevs - RevMid;
            stripSpinning = false; stripCut = 0;
            if (off < -RevBand) { Cut(0.45f, 0.6f); launchSaid = "BOGGED"; }
            else if (off > RevBand) { Cut(0.55f, 0.55f); stripSpinning = true; launchSaid = "WHEELSPIN"; }
            else launchSaid = "";
            stripGear = 0;
        }
        string launchSaid = "";

        RectTransform launchPad, shiftPad; Text launchText;
        static Vector2? stripTap;            // the screenshot tour's finger
        static bool Tapped(RectTransform r)
        {
            if (r == null || !r.gameObject.activeInHierarchy) return false;
            if (stripTap != null) return RectTransformUtility.RectangleContainsScreenPoint(r, stripTap.Value, null);
            for (int i = 0; i < Input.touchCount; i++)
            {
                var t = Input.GetTouch(i);
                if (t.phase == TouchPhase.Began && RectTransformUtility.RectangleContainsScreenPoint(r, t.position, null)) return true;
            }
            return Input.touchCount == 0 && Input.GetMouseButtonDown(0) && RectTransformUtility.RectangleContainsScreenPoint(r, Input.mousePosition, null);
        }

        void StripRace()
        {
            if (!InCar || MyCar != stripCar) { StripQuit(false); return; }
            if (strip == StripPhase.Pick) { PitsSwipe(); PitsCamera(false); return; }
            float dt = Time.deltaTime;
            var c = MyCar;
            float nose = c.transform.position.z + c.Length / 2, dist = nose - Town.StripStart;
            FoeRolls(dt);
            TachTick();
            switch (strip)
            {
                case StripPhase.Burnout:
                    Say2(stripHeat <= 0 ? "HOLD GAS TO HEAT THE TIRES" : stripHeat < 0.75f ? "" : stripHeat <= 1 ? "LET GO" : "TOO HOT");
                    raceHeat.fillAmount = stripHeat / 1.35f;
                    raceHeat.color = stripHeat < 0.75f ? Shapes.Hex("#5AB8FF") : stripHeat <= 1 ? Hud.Mint : Shapes.Hex("#FF4B3A");
                    break;
                case StripPhase.Stage:
                {
                    bool staged = dist > -0.05f, foeSet = foe == null || foeX >= 1;
                    Lights(1, dist > -0.95f, staged, 0, false, false);
                    if (foe != null) Lights(0, foeX > 0.92f, foeX >= 1, 0, false, false);
                    Say2(stripRevs < RevMid - RevBand ? "HOLD GAS" : stripRevs > RevMid + RevBand ? "EASE OFF" : "HOLD IT THERE");
                    if (stripBot < 0 && Tapped(launchPad)) { Flash("WAIT FOR THE LIGHTS", Hud.Gold); Sfx("ui_click_002", 0.4f); }
                    if (staged && foeSet) stripWait += dt;
                    if (stripWait > stripHold) { strip = StripPhase.Tree; stripClock = 0; }
                    break;
                }
                case StripPhase.Tree:
                case StripPhase.Run:
                    stripClock += dt;
                    RaceTick(dist);
                    break;
                case StripPhase.Done:
                    stripClock += dt;
                    if (foe != null && !foeRed) FoeRuns();
                    if (!stripSlipUp && stripClock > stripWait) { stripSlipUp = true; ShowSlip(); }
                    break;
            }
            if (raceMe != null)
            {
                raceMe.anchoredPosition = new Vector2(Mathf.Clamp01(dist / Town.StripMile) * 500, 0);
                if (foe != null) raceFoe.anchoredPosition = new Vector2(Mathf.Clamp01((foe.Ride.transform.position.z + foe.Ride.Length / 2 - Town.StripStart) / Town.StripMile) * 500, 0);
            }
            if (raceBig != null) raceBig.color = new Color(raceBig.color.r, raceBig.color.g, raceBig.color.b, Mathf.MoveTowards(raceBig.color.a, 0, dt * 0.55f));
        }

        /// Street gets the full countdown. Pro and Outlaw run the pro tree: all three ambers at once, green 0.4 s later.
        float Green => stripClass == 0 ? 1.5f : 0.4f;
        float stripHold = 1.1f;

        void RaceTick(float dist)
        {
            var c = MyCar;
            float t = stripClock;
            bool green = t >= Green;
            int amber = green ? 0 : stripClass > 0 ? 4 : 1 + (int)(t / 0.5f);
            Lights(1, true, true, stripRed ? 0 : amber, green && !stripRed, stripRed);
            if (foe != null)
            {
                bool red = foeRed && t >= Green + foeReact;
                Lights(0, true, true, red ? 0 : amber, green && !red, red);
                FoeRuns();
            }
            if (strip == StripPhase.Tree)
            {
                Say2(!green ? "WAIT FOR GREEN" : t > Green + 0.7f ? "TAP LAUNCH" : "GO");
                // Nobody sits at a green light forever: after a few seconds the car goes by itself, with a time to match.
                if (t > Green + 3 || (stripBot >= 0 ? t >= Green + 0.03f + stripBot * 0.25f : Tapped(launchPad)))
                {
                    strip = StripPhase.Run;
                    Say2("");
                    LaunchNow();
                    stripMoved = t; runReact = t - Green;
                    if (runReact < 0 && runReact > -0.05f) runReact = 0;       // a hair early is a perfect light
                    if (runReact < 0) { stripRed = true; Flash("RED LIGHT", Shapes.Hex("#FF2F2F")); Sfx("ui_error_004", 0.7f); }
                    else Flash(runReact.ToString("0.000") + (launchSaid != "" ? "  " + launchSaid : ""), launchSaid != "" ? Hud.Coral : runReact < 0.12f ? Hud.Mint : runReact < 0.3f ? Hud.Gold : Color.white);
                }
                return;
            }
            float run = t - stripMoved, v = Mathf.Max(1, c.Speed);
            if (runSixty == 0 && dist >= 18.29f) runSixty = run - (dist - 18.29f) / v;
            if (runEighth == 0 && dist >= 201.17f) runEighth = run - (dist - 201.17f) / v;
            // Over the center line with someone in the other lane: that's a disqualification.
            if (foe != null && !stripCrossed && c.transform.position.x - c.Width / 2 < Town.StripX - 0.2f) { stripCrossed = true; Flash("CROSSED THE LINE", Shapes.Hex("#FF2F2F")); Sfx("ui_error_004", 0.7f); }
            if (dist >= Town.StripMile)
            {
                runEt = run - (dist - Town.StripMile) / v; runMph = c.Speed * 2.237f;
                Town.SetStripBoard(1, runEt.ToString("0.000") + "\n" + Mathf.RoundToInt(runMph) + " MPH");
                bool won = foe == null || (!stripRed && !stripCrossed && (foeRed || runReact + runEt < foeReact + foe.Et));
                StripOver(won, 0.9f);
            }
            else if (run > 75) StripOver(false, 0);
        }

        void StripOver(bool won, float wait)
        {
            strip = StripPhase.Done;
            stripWon = won;
            stripWait = stripClock + wait;
            MyCar.LaunchGrip = MyCar.StripPower = 1; MyCar.StripSpin = false;
            stripChute = MyCar.Speed > 45;
            if (stripChute) Chute(MyCar);
            Say2("");
            Save.stripRuns++;
            GainXp(Skill.Driving, 12);
            bool clean = runEt > 0 && !stripRed;
            stripRecord = clean && (Save.stripBest <= 0 || runEt < Save.stripBest);
            if (stripRecord) Save.stripBest = runEt;
            if (clean && runMph > Save.stripBestMph) Save.stripBestMph = runMph;
            if (foe != null && won)
            {
                int i = System.Array.IndexOf(rivals, foe);
                bool first = !Beat(i);
                Save.stripWins++;
                BeatMask |= 1 << i;
                int pay = stripPaid ? stripStake * 2 : 0;
                stripCrown = first && i == rivals.Length - 1;
                if (stripCrown) pay += ClassCrown[stripClass];
                stripPay = pay;
                Save.money += pay;
                Flash("WIN", Hud.Mint);
                Sfx("jingle_skill", 0.7f);
                if (pay > 0) Sfx("jingle_money", 0.5f);
            }
            else
            {
                stripPay = stripPaid ? -stripStake : 0;
                if (foe != null) { Flash(stripRed ? "RED LIGHT" : "LOSS", Shapes.Hex("#FF5A4A")); Sfx("ui_close_002", 0.6f); }
                else Sfx("ui_confirmation_002", 0.6f);
            }
            stripPaid = false;   // settled
        }

        bool stripRecord, stripCrown; int stripPay;

        /// The other lane before the start: a burnout, then up to the beam.
        void FoeRolls(float dt)
        {
            if (foe == null || strip == StripPhase.Tree || strip == StripPhase.Run || strip == StripPhase.Done) return;
            var c = foe.Ride;
            float x = Town.StripX - Town.StripLane, line = Town.StripStart - c.Length / 2;
            c.StripRun = true; c.Heard = 0.45f;
            if (strip == StripPhase.Burnout && stripHeat <= 0) { c.Burning = false; c.AiGas = 0; c.Drive(new Vector3(x, 0, Town.StripBoxZ), Quaternion.identity, 0, true); return; }
            c.Burning = strip == StripPhase.Burnout;
            c.AiGas = c.Burning ? 1 : 0.2f;
            float from = c.transform.position.z, v = 0;
            if (!c.Burning) { v = Mathf.Clamp((line - from) * 1.7f, 0, 8); from = Mathf.MoveTowards(from, line, Mathf.Max(v, 0.3f) * dt); foeX = from >= line - 0.01f ? 1 : Mathf.InverseLerp(Town.StripBoxZ, line, from); }
            c.Drive(new Vector3(x, 0, from), Quaternion.identity, v, foeX >= 1);
        }

        void FoeRuns()
        {
            float t = stripClock - Green - foeReact;
            if (t > 0) RunPass(foe, t, 0, Mathf.Clamp01(1.1f - Mathf.Abs(foe.Ride.transform.position.z - MyCar.transform.position.z) / 60f) * 0.6f);
        }

        void Lights(int lane, bool pre, bool stage, int amber, bool green, bool red)
        {
            Town.SetTree(lane, pre, stage, amber, green, red);
            if (raceBulbs == null) return;
            var off = new Color(1, 1, 1, 0.1f);
            raceBulbs[lane, 0].color = pre ? Shapes.Hex("#FFF3C4") : off;
            raceBulbs[lane, 1].color = stage ? Shapes.Hex("#FFF3C4") : off;
            for (int i = 0; i < 3; i++) raceBulbs[lane, 2 + i].color = amber == i + 1 || amber == 4 ? Shapes.Hex("#FFAA1E") : off;
            raceBulbs[lane, 5].color = green ? Shapes.Hex("#2BF06A") : off;
            raceBulbs[lane, 6].color = red ? Shapes.Hex("#FF2F2F") : off;
        }

        // ---------- What you see while racing ----------

        RectTransform raceUi, raceMe, raceFoe; Image raceHeat; Text raceMsg, raceBig; Image[,] raceBulbs;

        void Say2(string text) { if (raceMsg != null && raceMsg.text != text) raceMsg.text = text; }
        void Flash(string text, Color color) { if (raceBig == null) return; raceBig.text = text; raceBig.color = color; }

        void BuildRaceUi()
        {
            stripHold = Random.Range(1.3f, 2.9f);
            raceUi = Ui.Rect("Race", Hud.Safe);
            Ui.Stretch(raceUi);
            var top = new Vector2(0.5f, 1);
            raceMsg = Lit(raceUi, "", 44, Color.white, top, new Vector2(0, -150), new Vector2(900, 60));
            raceBig = Lit(raceUi, "", 76, new Color(1, 1, 1, 0), top, new Vector2(0, -200), new Vector2(1200, 150));
            raceBig.fontStyle = FontStyle.Italic;
            // How the race is going: both cars on a little track.
            var track = Ui.Panel("Track", raceUi, new Color(0.05f, 0.06f, 0.1f, 0.6f), false, 5f);
            track.raycastTarget = false;
            Ui.Place(track.rectTransform, top, top, new Vector2(0, -92), new Vector2(560, 40));
            for (int i = 0; i < 6; i++)
            {
                var sq = Ui.Panel("Finish", track.transform, i % 2 == 0 ? Color.white : Color.black); sq.sprite = null; sq.raycastTarget = false;
                Ui.Place(sq.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(i / 3 == 0 ? -20 : -13, (i % 3) * 13.3f), new Vector2(7, 13.3f));
                if (i >= 3) sq.color = i % 2 == 0 ? Color.white : Color.black;
            }
            RectTransform Dot(Color color, float y)
            {
                var d = Ui.Panel("Car", track.transform, color, true); d.type = Image.Type.Simple; d.raycastTarget = false;
                var h = Ui.Rect("Holder", track.transform); Ui.Place(h, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(18, y), Vector2.zero);
                d.transform.SetParent(h, false);
                Ui.Place(d.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(18, 18));
                return d.rectTransform;
            }
            raceFoe = foe != null ? Dot(Shapes.Hex(foe.Tint), 10) : null;
            raceMe = Dot(Hud.Mint, foe != null ? -10 : 0);
            // The tree, big enough to stage by.
            var mast = Ui.Panel("Tree", raceUi, new Color(0.04f, 0.05f, 0.08f, 0.8f), false, 3f);
            mast.raycastTarget = false;
            Ui.Place(mast.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(330, 60), new Vector2(136, 330));
            raceBulbs = new Image[2, 7];
            for (int lane = 0; lane < 2; lane++)
            {
                float y = 142;
                for (int i = 0; i < 7; i++)
                {
                    float d = i < 2 ? 22 : 44;
                    var b = Ui.Panel("Bulb", mast.transform, new Color(1, 1, 1, 0.1f), true); b.type = Image.Type.Simple; b.raycastTarget = false;
                    Ui.Place(b.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(lane == 0 ? -31 : 31, y), Vector2.one * d);
                    raceBulbs[lane, i] = b;
                    y -= i < 1 ? 27 : i == 1 ? 42 : 51;
                }
            }
            raceHeat = Gauge(raceUi, Shapes.Hex("#5AB8FF"), new Vector2(0.5f, 0.5f), new Vector2(-330, 60), 190, "tire");
            // Where the rubber's just right, marked on the ring.
            var right = Instantiate(raceHeat, raceUi); right.name = "Ring";
            right.color = new Color(Hud.Mint.r, Hud.Mint.g, Hud.Mint.b, 0.45f); right.fillAmount = 0.25f / 1.35f;
            right.rectTransform.localRotation = Quaternion.Euler(0, 0, -0.75f / 1.35f * 360);
            right.transform.SetSiblingIndex(raceHeat.transform.GetSiblingIndex());
            BuildTach();
        }

        // The tachometer: a needle, the green zone, the gear, and a row of shift lights that fill as the
        // limiter comes up. Launch pad on the left, shift pad where the gas was.
        RectTransform tach, tachNeedle; Text tachGear; Image tachZone; readonly Image[] shiftLights = new Image[6]; Image launchImg, shiftImg;
        const float TachSweep = 270;

        void BuildTach()
        {
            var mid = new Vector2(0.5f, 0.5f);
            tach = Ui.Rect("Tach", raceUi);
            Ui.Place(tach, mid, mid, new Vector2(-330, 60), new Vector2(230, 230));
            var back = Ui.Panel("Dial", tach, new Color(0.04f, 0.05f, 0.08f, 0.85f), true); back.type = Image.Type.Simple; back.raycastTarget = false;
            Ui.Stretch(back.rectTransform);
            Image Arc(Color color, float from, float to)
            {
                var img = new GameObject("Arc", typeof(RectTransform)).AddComponent<Image>();
                img.transform.SetParent(tach, false);
                img.sprite = Icons.Ring(0.12f); img.color = color; img.raycastTarget = false;
                img.type = Image.Type.Filled; img.fillMethod = Image.FillMethod.Radial360; img.fillOrigin = (int)Image.Origin360.Bottom; img.fillClockwise = true;
                img.fillAmount = (to - from) * TachSweep / 360 / 1.1f;
                Ui.Stretch(img.rectTransform, 10, 10, 10, 10);
                img.rectTransform.localRotation = Quaternion.Euler(0, 0, -45 - from / 1.1f * TachSweep);
                return img;
            }
            Arc(new Color(1, 1, 1, 0.16f), 0, 1.1f);
            Arc(Shapes.Hex("#FF3B30"), 1f, 1.1f);
            tachZone = Arc(Hud.Mint, RevMid - RevBand, RevMid + RevBand);
            tachNeedle = Ui.Rect("Needle", tach);
            Ui.Place(tachNeedle, mid, mid, Vector2.zero, Vector2.zero);
            var bar = Ui.Panel("Bar", tachNeedle, Shapes.Hex("#FF5A3C")); bar.sprite = null; bar.raycastTarget = false;
            Ui.Place(bar.rectTransform, mid, new Vector2(0.5f, 0), new Vector2(0, 34), new Vector2(7, 66));
            tachGear = Lit(tach, "N", 62, Color.white, mid, Vector2.zero, new Vector2(120, 80));
            for (int i = 0; i < shiftLights.Length; i++)
            {
                var l = Ui.Panel("Shift light", raceUi, new Color(1, 1, 1, 0.1f), true); l.type = Image.Type.Simple; l.raycastTarget = false;
                Ui.Place(l.rectTransform, mid, mid, new Vector2((i - 2.5f) * 52, 195), Vector2.one * 40);
                shiftLights[i] = l;
            }
            Image Pad(string text, Vector2 anchor, Vector2 pos, Vector2 size, bool round)
            {
                var p = Ui.Panel(text, raceUi, new Color(0.1f, 0.12f, 0.18f, 1), round, round ? 1f : 2.2f);
                if (round) p.type = Image.Type.Simple;
                Ui.Place(p.rectTransform, anchor, anchor, pos, size);
                var label = Lit(p.transform, text, 36, Color.white, mid, Vector2.zero, size);
                if (round) launchText = label;
                return p;
            }
            launchImg = Pad("LAUNCH", Vector2.zero, new Vector2(50, 40), new Vector2(250, 250), true); launchPad = launchImg.rectTransform;
            shiftImg = Pad("SHIFT", new Vector2(1, 0), new Vector2(-24, 24), new Vector2(152, 252), false); shiftPad = shiftImg.rectTransform;
        }

        void TachTick()
        {
            if (tach == null) return;
            bool line = strip == StripPhase.Stage || strip == StripPhase.Tree, run = strip == StripPhase.Run;
            raceHeat.transform.parent.Find("Back").gameObject.SetActive(strip == StripPhase.Burnout);
            foreach (Transform t in raceUi) if (t.name == "Ring" || t.name == "Icon") t.gameObject.SetActive(strip == StripPhase.Burnout);
            tach.gameObject.SetActive(line || run);
            launchPad.gameObject.SetActive(line);
            shiftPad.gameObject.SetActive(run);
            tachZone.enabled = line;
            tachNeedle.localRotation = Quaternion.Euler(0, 0, 135 - stripRevs / 1.1f * TachSweep);
            tachGear.text = run ? (stripGear + 1).ToString() : "N";
            bool ready = Mathf.Abs(stripRevs - RevMid) <= RevBand, go = strip == StripPhase.Tree && stripClock >= Green;
            tachZone.color = ready ? Color.Lerp(Hud.Mint, Color.white, 0.45f) : Hud.Mint;
            // The pad only turns green when the light does. Until then a tap does nothing (or, once the ambers start, fouls).
            launchImg.color = go ? Shapes.Hex("#1FA85A") : new Color(0.1f, 0.12f, 0.18f, 1);
            launchText.color = strip == StripPhase.Stage ? new Color(1, 1, 1, 0.35f) : Color.white;
            launchPad.localScale = Vector3.one * (go ? 1.06f : 1);
            float left = run && stripGear < GearEnds.Length - 1 ? ToRedline : 9;
            bool now = left <= ShiftWindow;
            for (int i = 0; i < shiftLights.Length; i++)
            {
                shiftLights[i].gameObject.SetActive(run);
                bool lit = left < ShiftWindow + 0.5f * (1 - i / 5f) || now;
                shiftLights[i].color = left <= 0 ? Shapes.Hex("#FF2F2F") : now ? Shapes.Hex("#2BF06A") : lit ? Hud.Gold : new Color(1, 1, 1, 0.12f);
            }
            shiftImg.color = left <= 0 ? Shapes.Hex("#C8322B") : now ? Shapes.Hex("#1FA85A") : new Color(0.1f, 0.12f, 0.18f, 1);
        }

        // ---------- The time slip ----------

        void ShowSlip()
        {
            var p = Ui.Panel("Slip", raceUi, new Color(0.03f, 0.035f, 0.05f, 0.93f), false, 1.8f).rectTransform;
            foreach (Transform t in raceUi) if (t != p) t.gameObject.SetActive(false);
            Ui.Place(p, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(foe != null ? 860 : 620, 548));
            var led = Shapes.Hex("#FF9F2E");
            var top = new Vector2(0.5f, 1);
            string head = foe == null ? (stripRecord ? "NEW BEST" : runEt > 0 ? runEt.ToString("0.000") : "NO TIME") : stripRed ? "RED LIGHT" : stripCrossed ? "CROSSED OVER" : stripWon ? (stripCrown ? "KING OF THE STRIP" : "YOU WIN") : "YOU LOSE";
            var hue = foe == null || stripWon ? Hud.Mint : Shapes.Hex("#FF5A4A");
            var h = Lit(p, head, 66, hue, top, new Vector2(0, -20), new Vector2(820, 80)); h.fontStyle = FontStyle.Italic;
            if (foe != null) Lit(p, stripPay == 0 ? "FOR FUN" : (stripPay > 0 ? "+$" : "-$") + Mathf.Abs(stripPay).ToString("N0"), 44, stripPay < 0 ? Shapes.Hex("#FF5A4A") : Hud.Gold, top, new Vector2(0, -98), new Vector2(600, 54));
            float y0 = foe != null ? -166 : -120;
            float me = foe != null ? 250 : 130, them = -250;
            if (foe != null)
            {
                Lit(p, foe.Name, 26, Color.Lerp(Shapes.Hex(foe.Tint), Color.white, 0.3f), top, new Vector2(them, y0), new Vector2(320, 34));
                Lit(p, "YOU", 26, Hud.Mint, top, new Vector2(me, y0), new Vector2(320, 34));
                y0 -= 40;
            }
            string F(float v, string f) => v > 0 ? v.ToString(f) : "-";
            var rows = new (string name, string mine, string theirs, float a, float b)[]
            {
                ("REACTION", stripMoved < 0 ? "-" : runReact.ToString("0.000"), foe != null ? foeReact.ToString("0.000") : "", stripRed ? 9 : runReact, foeRed ? 9 : foeReact),
                ("60 FT", F(runSixty, "0.000"), foe != null ? foe.Sixty.ToString("0.000") : "", runSixty, foe?.Sixty ?? 0),
                ("1/8 MILE", F(runEighth, "0.000"), foe != null ? foe.Eighth.ToString("0.000") : "", runEighth, foe?.Eighth ?? 0),
                ("1/4 MILE", F(runEt, "0.000"), foe != null ? foe.Et.ToString("0.000") : "", runEt, foe?.Et ?? 0),
                ("MPH", F(runMph, "0.0"), foe != null ? foe.Mph.ToString("0.0") : "", -runMph, -(foe?.Mph ?? 0)),
                ("CLEAN SHIFTS", shiftsPerfect + "/" + shiftsDone, "", 0, 0),
            };
            for (int i = 0; i < rows.Length; i++)
            {
                float y = y0 - i * (foe != null ? 54 : 64);
                Lit(p, rows[i].name, 22, new Color(1, 1, 1, 0.6f), top, new Vector2(foe != null ? 0 : -130, y - 8), new Vector2(220, 34));
                bool mineBetter = foe == null || (rows[i].mine != "-" && rows[i].a <= rows[i].b);
                Lit(p, rows[i].mine, 42, mineBetter ? led : new Color(led.r, led.g, led.b, 0.5f), top, new Vector2(me, y), new Vector2(300, 50));
                if (foe != null) Lit(p, rows[i].theirs, 42, !mineBetter ? led : new Color(led.r, led.g, led.b, 0.5f), top, new Vector2(them, y), new Vector2(300, 50));
            }
            // Three big picture buttons: go again, back to the pits, drive off.
            void B(string icon, Color bg, Color fg, float x, float size, System.Action act)
            {
                Round(raceUi, icon, bg, fg, size, act, out var img);
                Ui.Place(img.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, -304), Vector2.one * size);
            }
            Dash.Show(false);
            B("redo", Hud.Mint, Hud.Ink, 0, 136, RunAgain);
            B("flag", Hud.Gold, Hud.Ink, -170, 112, OpenPits);
            B("close", Hud.Glass, Color.white, 170, 112, () => StripQuit(true));
        }

        void RunAgain()
        {
            int i = foe == null ? -1 : System.Array.IndexOf(rivals, foe);
            if (MyCar.Fuel < 6) { Toast("You're nearly out of gas.", true); return; }
            stripStake = i < 0 || RacedToday(i) ? 0 : StakeOf(i);
            ToTheBox();
        }

        /// A braking parachute off the back of the car.
        GameObject chute;
        void Chute(Car c)
        {
            if (chute != null) Destroy(chute);
            chute = new GameObject("Parachute");
            chute.transform.SetParent(c.transform, false);
            chute.transform.localPosition = new Vector3(0, 0.9f, -c.Length / 2);
            var k = new Kit();
            var red = Shapes.Mat(Shapes.Hex("#E5333A"), 0.1f); var white = Shapes.Mat(Shapes.Hex("#F4F3EF"), 0.1f); var line = Shapes.Mat(Shapes.Hex("#22242B"), 0.1f);
            const int N = 12;
            Vector3 P(int i, int ring)
            {
                float a = i * Mathf.PI * 2 / N, r = ring == 0 ? 0.25f : ring == 1 ? 0.95f : 1.25f, z = ring == 0 ? -6.1f : ring == 1 ? -5.8f : -5.0f;
                return new Vector3(Mathf.Cos(a) * r, 0.7f + Mathf.Sin(a) * r, z);
            }
            for (int i = 0; i < N; i++)
            {
                var m = i % 2 == 0 ? red : white;
                for (int ring = 0; ring < 2; ring++)
                {
                    Vector3 a = P(i, ring), b = P(i + 1, ring), d = P(i + 1, ring + 1), e = P(i, ring + 1);
                    k.Quad(m, a, b, d, e, Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
                    k.Quad(m, e, d, b, a, Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
                }
                if (i % 2 == 0) k.Tube(line, Vector3.zero, P(i, 2), 0.012f, 4, false);
            }
            k.Build(chute.transform, "Canopy");
        }

        // ---------- Cleaning up ----------

        void StripClean()
        {
            if (pitsUi != null) Destroy(pitsUi.gameObject);
            if (raceUi != null) Destroy(raceUi.gameObject);
            if (chute != null) Destroy(chute);
            pitsUi = raceUi = null; raceMsg = raceBig = null; raceMe = raceFoe = null; raceHeat = null; raceBulbs = null; chute = null;
            if (stripCar != null) { stripCar.StripRun = stripCar.Burning = stripCar.Held = false; stripCar.StripSpin = false; stripCar.LaunchGrip = stripCar.StripPower = 1; }
            if (foe != null) ParkRacer(foe);
        }

        /// Back to normal driving. tidy: you left on purpose, so your car waits by the gate.
        void StripQuit(bool tidy)
        {
            // Walking away before the lights drop gives the stake back; after that it's lost.
            if (stripPaid && (strip == StripPhase.Burnout || strip == StripPhase.Stage))
            {
                Save.money += stripStake;
                Save.stripRaced &= ~RacedBit(System.Array.IndexOf(rivals, foe));
            }
            stripPaid = false;
            StripClean();
            strip = StripPhase.Off; foe = null;
            for (int i = 0; i < 2; i++) Town.SetTree(i, false, false, 0, false, false);
            cruiseStage = 0; cruiseClock = 0;
            if (!InCar) return;
            if (tidy)
            {
                MyCar.transform.SetPositionAndRotation(new Vector3(Town.StripRoadX, 0, 428), Quaternion.Euler(0, 180, 0));
                MyCar.Stop();
            }
            Dash.Show(true);
            Rig.Mode = CameraRig.View.Chase; Rig.Walker = MyCar.transform; Rig.Yaw = 0;
            Rig.Snap();
            SaveCar();
        }
    }
}

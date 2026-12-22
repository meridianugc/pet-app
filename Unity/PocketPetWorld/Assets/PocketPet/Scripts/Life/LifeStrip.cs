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
            public string Name, Tint, Paint, Body, Glow; public int Car, Stake, Skin, Hair, Top, Bottom;
            public float Accel, TopSpeed, React; public int[] Kit;
            public Car Ride; public Avatar Who; public Car.Model Spec;
            public List<float> X, V;   // their run, worked out ahead: distance and speed every 60th of a second
            public float Et, Sixty, Eighth, Mph;
        }

        static readonly Racer[] rivals =
        {
            new Racer { Name = "BIG EARL", Tint = "#C8322B", Paint = "#7A4A2B", Car = 4, Stake = 200, Accel = 8.2f, TopSpeed = 25, React = 0.36f, Body = "Casual_Bald", Skin = 1, Hair = 1, Top = 3, Bottom = 1 },
            new Racer { Name = "PENNY LANE", Tint = "#2D6CDF", Paint = "#E86FA8", Car = 1, Stake = 500, Accel = 9.3f, TopSpeed = 29, React = 0.31f, Body = "Casual2_Female", Skin = 2, Hair = 3, Top = 5, Bottom = 2 },
            new Racer { Name = "SMOOTH ROY", Tint = "#F2C14E", Paint = "#1F6F5C", Car = 7, Stake = 1000, Accel = 10.8f, TopSpeed = 33, React = 0.27f, Body = "Suit_Male", Skin = 4, Hair = 0, Top = 1, Bottom = 0 },
            new Racer { Name = "MAMA TORQUE", Tint = "#3E9E5C", Paint = "#5B2C83", Car = 9, Stake = 2000, Accel = 12.8f, TopSpeed = 36, React = 0.24f, Body = "Worker_Female", Skin = 3, Hair = 2, Top = 7, Bottom = 3 },
            new Racer { Name = "RALLY KAT", Tint = "#8E6CDE", Paint = "#F4F3EF", Car = 14, Stake = 4000, Accel = 15.5f, TopSpeed = 41, React = 0.2f, Body = "Casual3_Female", Skin = 1, Hair = 5, Top = 2, Bottom = 4, Kit = new[] { 1, 1, 0, 0, 2, 0, 1 } },
            new Racer { Name = "ACE CALLOWAY", Tint = "#E07A1F", Paint = "#C8322B", Car = 13, Stake = 7500, Accel = 19.5f, TopSpeed = 46, React = 0.17f, Body = "Casual2_Male", Skin = 2, Hair = 1, Top = 0, Bottom = 1, Kit = new[] { 1, 1, 0, 0, 1, 0, 1 } },
            new Racer { Name = "GHOST", Tint = "#1F9EA8", Paint = "#DDE3EA", Car = 12, Stake = 15000, Accel = 25, TopSpeed = 55, React = 0.13f, Body = "Casual3_Male", Skin = 0, Hair = 4, Top = 6, Bottom = 0, Kit = new[] { 1, 1, 0, 0, 2, 0, 1 }, Glow = "#5AB8FF" },
            new Racer { Name = "REDLINE RITA", Tint = "#FF4B3A", Paint = "#16181D", Car = 16, Stake = 30000, Accel = 33, TopSpeed = 68, React = 0.1f, Body = "Suit_Female", Skin = 3, Hair = 0, Top = 9, Bottom = 0, Glow = "#FF2F2F" },
        };
        const int StripCrown = 25000;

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
            foreach (var r in rivals)
            {
                var like = Car.Lineup[r.Car];
                r.Spec = new Car.Model { Brand = like.Brand, Name = like.Name, Kit = like.Kit, Accel = r.Accel, TopSpeed = r.TopSpeed, Grip = like.Grip, Paint = r.Paint, Loud = 1.2f };
                r.Ride = null; r.Who = null;
                WorkOutRun(r);
            }
        }

        /// The rival's pass uses the same engine, traction and drag as your car, so it's a fair fight.
        static void WorkOutRun(Racer r)
        {
            r.X = new List<float>(); r.V = new List<float>();
            float v = 0, x = 0, top = r.TopSpeed * 1.25f; const float dt = 1 / 60f;
            r.Sixty = r.Eighth = r.Et = 0;
            for (int i = 0; i < 3000; i++)
            {
                r.X.Add(x); r.V.Add(v);
                if (r.Et > 0) break;
                v += r.Accel * (1 - Mathf.Clamp01(v / top) * 0.85f) * dt;
                v = Mathf.Clamp(v - (0.6f + v * 0.04f) * dt, 0, top);
                x += v * dt;
                float now = (i + 1) * dt;
                if (r.Sixty == 0 && x >= 18.29f) r.Sixty = now - (x - 18.29f) / v;
                if (r.Eighth == 0 && x >= 201.17f) r.Eighth = now - (x - 201.17f) / v;
                if (x >= Town.StripMile) { r.Et = now - (x - Town.StripMile) / v; r.Mph = v * 2.237f; }
            }
        }

        static float RunAt(List<float> list, float t)
        {
            float f = Mathf.Clamp(t * 60, 0, list.Count - 1.001f); int i = (int)f;
            return Mathf.Lerp(list[i], list[i + 1], f - i);
        }

        bool Beat(int i) => (Save.stripBeat & (1 << i)) != 0;
        bool RacedToday(int i) => Save.stripDay == Save.day && (Save.stripRaced & (1 << i)) != 0;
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
            if (BlenderCar.Is(r.Spec.Kit)) BlenderCar.ApplyKit(r.Ride, r.Kit, r.Glow);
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
            for (int i = 0; i < rivals.Length; i++) if (rivals[i].Ride == null) SpawnRacer(i);
            StripClean();
            if (cruiseStage != 0) CruiseReset();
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
            pitCar = Lit(pitsUi, "", 30, new Color(1, 1, 1, 0.85f), bottom, new Vector2(0, 100), new Vector2(900, 40));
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
            pitCar.text = solo ? "YOUR " + spec.Name.ToUpperInvariant() + (Save.stripBest > 0 ? "   ·   BEST " + Save.stripBest.ToString("0.00") : "") : spec.Full.ToUpperInvariant();
            stripStake = solo || !open || RacedToday(i) ? 0 : r.Stake;
            pitStake.text = solo ? "FREE" : !open ? "BEAT " + rivals[i - 1].Name : stripStake == 0 ? "FOR FUN" : "$" + r.Stake.ToString("N0") + (i == rivals.Length - 1 && !Beat(i) ? "  +  CROWN" : "");
            pitStake.color = open ? Hud.Gold : Hud.Coral;
            pitArcs[0].fillAmount = Mathf.Clamp01(spec.Accel / 34f);
            pitArcs[1].fillAmount = Mathf.Clamp01(spec.TopSpeed / 70f);
            float et = solo ? Save.stripBest : r.Et;
            pitArcs[2].fillAmount = et > 0 ? Mathf.InverseLerp(26, 6, et) : 0;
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
            stripStake = i < 0 || RacedToday(i) ? 0 : rivals[i].Stake;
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
            stripPaid = stripStake > 0;
            if (stripPaid)
            {
                Spend(stripStake, "Race stake");
                if (Save.stripDay != Save.day) { Save.stripDay = Save.day; Save.stripRaced = 0; }
                Save.stripRaced |= 1 << System.Array.IndexOf(rivals, foe);
            }
            if (foe != null)
            {
                foeRed = Random.value < 0.04f;
                foeReact = foeRed ? -0.04f : foe.React + Random.Range(-0.04f, 0.05f);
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
            c.Reverse = false; c.Handbrake = false; c.Burning = false; c.Nitro = false;
            c.Throttle = 0; c.Brake = 1; c.Steer = 0;
            float nose = c.transform.position.z + c.Length / 2;
            switch (strip)
            {
                case StripPhase.Burnout:
                    // The line lock holds the front wheels: gas just spins the backs.
                    c.Throttle = g; c.Burning = g > 0.3f;
                    if (c.Burning) stripHeat = Mathf.Min(1, stripHeat + Time.deltaTime / 1.9f);
                    if (stripHeat >= 1 || (stripHeat > 0.12f && g < 0.05f) || (b > 0.5f && g < 0.05f)) strip = StripPhase.Stage;
                    break;
                case StripPhase.Stage:
                {
                    // Rolls up and stops itself on the beam.
                    float left = Town.StripStart - nose;
                    float want = left < 0.02f ? 0 : Mathf.Clamp(left * 1.6f, 0.4f, 9);
                    if (c.Speed < want) { c.Launch(Mathf.MoveTowards(c.Speed, want, 10 * Time.deltaTime)); c.Brake = 0; }
                    else c.Launch(want);
                    if (left < 0.02f) c.Stop();
                    break;
                }
                case StripPhase.Run:
                    c.LaunchGrip = Mathf.Lerp(0.62f, 1, stripHeat);
                    c.Throttle = g; c.Brake = b; c.Nitro = Dash.Nitro;
                    float steer = Dash.ShotGas >= 0 ? Dash.ShotSteer : TipsySteer(Dash.Steer);
                    c.Steer = steer * 0.3f;
                    // The car wants to track straight when you let go of the wheel.
                    if (Mathf.Abs(steer) < 0.15f) c.transform.rotation = Quaternion.RotateTowards(c.transform.rotation, Quaternion.identity, 14 * Time.deltaTime);
                    break;
                case StripPhase.Done:
                    if (c.transform.position.z > Town.StripFinish)
                    {
                        float room = Mathf.Max(4, Town.StripStop - 14 - c.transform.position.z), need = c.Speed * c.Speed / (2 * room);
                        c.Brake = Mathf.Max(0.35f, need / (14 * c.Spec.BrakePower));
                        c.transform.rotation = Quaternion.RotateTowards(c.transform.rotation, Quaternion.identity, 20 * Time.deltaTime);
                    }
                    break;
            }
        }

        void StripRace()
        {
            if (!InCar || MyCar != stripCar) { StripQuit(false); return; }
            if (strip == StripPhase.Pick) { PitsSwipe(); PitsCamera(false); return; }
            float dt = Time.deltaTime;
            var c = MyCar;
            float nose = c.transform.position.z + c.Length / 2, dist = nose - Town.StripStart;
            FoeRolls(dt);
            switch (strip)
            {
                case StripPhase.Burnout:
                    Say2(stripHeat > 0 ? "KEEP IT PINNED" : "HOLD GAS TO HEAT THE TIRES");
                    raceHeat.fillAmount = stripHeat;
                    raceHeat.color = Color.Lerp(Shapes.Hex("#5AB8FF"), Shapes.Hex("#FF4B3A"), stripHeat);
                    break;
                case StripPhase.Stage:
                {
                    bool staged = dist > -0.05f, foeSet = foe == null || foeX >= 1;
                    Lights(1, dist > -0.95f, staged, 0, false, false);
                    if (foe != null) Lights(0, foeX > 0.92f, foeX >= 1, 0, false, false);
                    if (staged && foeSet && Dash.Gas > 0.1f) { Say2("LET OFF THE GAS"); stripWait = 0; }
                    else { Say2(staged ? "GO ON GREEN" : ""); if (staged && foeSet) stripWait += dt; }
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

        const float Green = 1.5f;
        float stripHold = 1.1f;

        void RaceTick(float dist)
        {
            var c = MyCar;
            float t = stripClock;
            bool green = t >= Green;
            int amber = green ? 0 : 1 + (int)(t / 0.5f);
            Lights(1, true, true, stripRed ? 0 : amber, green && !stripRed, stripRed);
            if (foe != null)
            {
                bool red = foeRed && t >= Green + foeReact;
                Lights(0, true, true, red ? 0 : amber, green && !red, red);
                FoeRuns();
            }
            if (strip == StripPhase.Tree)
            {
                Say2("");
                if (Dash.Gas > 0.1f)
                {
                    strip = StripPhase.Run;
                    stripMoved = t; runReact = t - Green;
                    if (runReact < 0) { stripRed = true; Flash("RED LIGHT", Shapes.Hex("#FF2F2F")); Sfx("ui_error_004", 0.7f); }
                    else Flash(runReact.ToString("0.000"), runReact < 0.12f ? Hud.Mint : runReact < 0.3f ? Hud.Gold : Color.white);
                }
                else if (t > Green + 8) { StripOver(false, 0); return; }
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
            MyCar.LaunchGrip = 1;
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
                Save.stripBeat |= 1 << i;
                int pay = stripPaid ? stripStake * 2 : 0;
                stripCrown = first && i == rivals.Length - 1;
                if (stripCrown) pay += StripCrown;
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
            for (int i = 0; i < 3; i++) raceBulbs[lane, 2 + i].color = amber == i + 1 ? Shapes.Hex("#FFAA1E") : off;
            raceBulbs[lane, 5].color = green ? Shapes.Hex("#2BF06A") : off;
            raceBulbs[lane, 6].color = red ? Shapes.Hex("#FF2F2F") : off;
        }

        // ---------- What you see while racing ----------

        RectTransform raceUi, raceMe, raceFoe; Image raceHeat; Text raceMsg, raceBig; Image[,] raceBulbs;

        void Say2(string text) { if (raceMsg != null && raceMsg.text != text) raceMsg.text = text; }
        void Flash(string text, Color color) { if (raceBig == null) return; raceBig.text = text; raceBig.color = color; }

        void BuildRaceUi()
        {
            stripHold = Random.Range(0.6f, 1.4f);
            raceUi = Ui.Rect("Race", Hud.Safe);
            Ui.Stretch(raceUi);
            var top = new Vector2(0.5f, 1);
            raceMsg = Lit(raceUi, "", 44, Color.white, top, new Vector2(0, -150), new Vector2(900, 60));
            raceBig = Lit(raceUi, "", 120, new Color(1, 1, 1, 0), top, new Vector2(0, -200), new Vector2(1200, 150));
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
            raceHeat = Gauge(raceUi, Shapes.Hex("#5AB8FF"), new Vector2(0.5f, 0.5f), new Vector2(-330, 60), 150, "tire");
        }

        // ---------- The time slip ----------

        void ShowSlip()
        {
            var p = Ui.Panel("Slip", raceUi, new Color(0.03f, 0.035f, 0.05f, 0.93f), false, 1.8f).rectTransform;
            foreach (Transform t in raceUi) if (t != p) t.gameObject.SetActive(false);
            Ui.Place(p, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(foe != null ? 860 : 620, 500));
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
            };
            for (int i = 0; i < rows.Length; i++)
            {
                float y = y0 - i * (foe != null ? 56 : 66);
                Lit(p, rows[i].name, 22, new Color(1, 1, 1, 0.6f), top, new Vector2(foe != null ? 0 : -130, y - 8), new Vector2(220, 34));
                bool mineBetter = foe == null || (rows[i].mine != "-" && rows[i].a <= rows[i].b);
                Lit(p, rows[i].mine, 42, mineBetter ? led : new Color(led.r, led.g, led.b, 0.5f), top, new Vector2(me, y), new Vector2(300, 50));
                if (foe != null) Lit(p, rows[i].theirs, 42, !mineBetter ? led : new Color(led.r, led.g, led.b, 0.5f), top, new Vector2(them, y), new Vector2(300, 50));
            }
            // Three big picture buttons: go again, back to the pits, drive off.
            void B(string icon, Color bg, Color fg, float x, float size, System.Action act)
            {
                Round(raceUi, icon, bg, fg, size, act, out var img);
                Ui.Place(img.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, -278), Vector2.one * size);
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
            stripStake = i < 0 || RacedToday(i) ? 0 : foe.Stake;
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
            if (stripCar != null) { stripCar.StripRun = stripCar.Burning = false; stripCar.LaunchGrip = 1; }
            if (foe != null) ParkRacer(foe);
        }

        /// Back to normal driving. tidy: you left on purpose, so your car waits by the gate.
        void StripQuit(bool tidy)
        {
            // Walking away before the lights drop gives the stake back; after that it's lost.
            if (stripPaid && (strip == StripPhase.Burnout || strip == StripPhase.Stage))
            {
                Save.money += stripStake;
                Save.stripRaced &= ~(1 << System.Array.IndexOf(rivals, foe));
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

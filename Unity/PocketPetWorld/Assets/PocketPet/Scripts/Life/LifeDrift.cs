using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Judged drifting at Sidewinder Drift Park. Stop in the park, tap Drift, swipe through the regulars'
    /// real cars, then slide five corners: judges score angle, line and style, and in a battle you chase
    /// your rival's door. A drift car hangs at angles a drag car spins out of, so the top of the ladder
    /// takes the right car and clean driving.
    public partial class Life
    {
        class Slider
        {
            public string Name, Tint, Paint, Body, Glow; public int Car, Stake, Skin, Hair, Top, Bottom;
            public float Score;                // what the judges give them
            public float Pace;                 // how quick they lead
            public Car Ride; public Avatar Who; public Car.Model Spec;
        }

        // Best possible with your rival right on the door: stock Mustang 84, 370Z 89, built 370Z 91. A built Mustang just spins.
        static readonly Slider[] sliders =
        {
            new Slider { Name = "COUSIN DALE", Tint = "#12B5A6", Paint = "#7A8C5A", Car = 8, Stake = 300, Score = 44, Pace = 0.82f, Body = "Casual_Bald", Skin = 2, Hair = 0, Top = 4, Bottom = 2 },
            new Slider { Name = "JUNE BUG", Tint = "#6B4DE6", Paint = "#F2C14E", Car = 1, Stake = 800, Score = 54, Pace = 0.87f, Body = "Casual2_Female", Skin = 1, Hair = 4, Top = 6, Bottom = 1 },
            new Slider { Name = "TOFU TONY", Tint = "#F2C14E", Paint = "#F4F3EF", Car = 7, Stake = 2000, Score = 64, Pace = 0.92f, Body = "Casual2_Male", Skin = 3, Hair = 2, Top = 1, Bottom = 0 },
            new Slider { Name = "SIDEWAYS SAL", Tint = "#E5484D", Paint = "#D9443A", Car = 6, Stake = 5000, Score = 73, Pace = 0.96f, Body = "Worker_Female", Skin = 4, Hair = 3, Top = 8, Bottom = 3 },
            new Slider { Name = "KAIDO KEN", Tint = "#2D6CDF", Paint = "#2A2F6B", Car = 12, Stake = 12000, Score = 81, Pace = 1f, Body = "Casual3_Male", Skin = 1, Hair = 1, Top = 2, Bottom = 4, Glow = "#5AB8FF" },
            new Slider { Name = "SMOKE SHOW", Tint = "#C04CFF", Paint = "#17131F", Car = 15, Stake = 25000, Score = 87, Pace = 1.04f, Body = "Suit_Female", Skin = 3, Hair = 5, Top = 9, Bottom = 0, Glow = "#C04CFF" },
        };
        const int DriftCrown = 40000;
        const float SlideLine = 38, SlideFoeLead = 11;

        enum SlidePhase { Off, Pick, Count, Run, Done }
        SlidePhase slide;
        bool SlideOn => slide != SlidePhase.Off;
        Transform slideRoot;
        int slidePick, slideStake, slidePay; Slider slider; Car slideCar;
        float slideClock, slideFoeAt, slideFoeV, slideFoeScore, slideAway;
        bool slidePaid, slideWon, slideRecord, slideKing, slideCard;

        bool SlideBeat(int i) => (Save.driftBeat & (1 << i)) != 0;
        bool SlideOpen(int i) => i == 0 || SlideBeat(i - 1);
        bool SlidToday(int i) => Save.driftDay == Save.day && (Save.driftRaced & (1 << i)) != 0;

        void SetUpSlide()
        {
            slideRoot = new GameObject("Drift regulars").transform;
            slideRoot.SetParent(transform, false);
            foreach (var r in sliders)
            {
                var b = Car.Lineup[r.Car];
                r.Ride = null; r.Who = null;
                r.Spec = new Car.Model { Brand = b.Brand, Name = b.Name, Kit = b.Kit, Accel = b.SlideAccel * 1.5f, TopSpeed = b.StreetSpeed, Grip = b.Grip, Drift = Mathf.Max(b.Drift, 1.1f), Paint = r.Paint, Loud = 1.2f };
            }
            PlanSlide();
        }

        // ---------- The line everyone drives ----------

        float[] planSide, planSlip, planPace;    // per meter: offset from the middle, how sideways, how fast

        void PlanSlide()
        {
            int n = Town.DriftLength;
            planSide = new float[n]; planSlip = new float[n]; planPace = new float[n];
            var stops = new List<(float s, float x)> { (0, 0), (Town.DriftGo, 0) };
            foreach (var m in Town.DriftMarks) { stops.Add((m.from, m.side * (m.from == m.to ? 4.7f : 4.5f))); if (m.from != m.to) stops.Add((m.to, m.side * 4.5f)); }
            stops.Add((Town.DriftEnd, 0)); stops.Add((n, 0));
            for (int i = 0, k = 0; i < n; i++)
            {
                while (stops[k + 1].s <= i && k < stops.Count - 2) k++;
                planSide[i] = Mathf.SmoothStep(stops[k].x, stops[k + 1].x, Mathf.InverseLerp(stops[k].s, stops[k + 1].s, i));
                // Averaged over the road ahead, so the car is already sideways as the corner starts.
                float bend = 0, tight = 0;
                for (int j = -8; j <= 20; j++) { bend += Town.DriftBend(i + j) / 29; tight = Mathf.Max(tight, Mathf.Abs(Town.DriftBend(i + j))); }
                planSlip[i] = Mathf.Clamp(bend * 34, -50, 50);
                planPace[i] = Mathf.Lerp(24, 14.5f, Mathf.Clamp01(tight / 2.7f));
            }
        }

        /// Puts a regular's car on the line, as sideways as the corner asks for.
        void PlaceSlider(Slider r, float at, float v, bool braking, float heard)
        {
            int n = Town.DriftLength, i = ((Mathf.FloorToInt(at) % n) + n) % n; float f = at - Mathf.Floor(at);
            float side = Mathf.Lerp(planSide[i], planSide[(i + 1) % n], f), slip = Mathf.Lerp(planSlip[i], planSlip[(i + 1) % n], f) * Mathf.Clamp01(v / 11);
            var c = r.Ride;
            c.AiSlip = Mathf.Abs(slip) < 1 ? 0 : slip; c.AiGas = braking ? 0 : 0.9f; c.Heard = heard;
            c.Drive(Town.DriftAt(at, side), Quaternion.Euler(0, Town.DriftHeading(at) + slip, 0), v, braking);
        }

        void SpawnSlider(int i)
        {
            var r = sliders[i];
            var p = Town.DriftPit(i);
            r.Ride = Car.Spawn(slideRoot, r.Spec, p, 180);
            r.Ride.Ai = true;
            r.Ride.SetUpSound();
            r.Ride.EngineMods(new EngineParts { Cam = i % 3, Exhaust = 2, ExhaustName = i % 2 == 0 ? "HKS Hi-Power" : "Tomei Expreme Ti", Intake = 1 });
            if (BlenderCar.Is(r.Spec.Kit)) BlenderCar.ApplyKit(r.Ride, i >= 2 ? RaceKit : null, r.Glow);
            r.Who = Avatar.Spawn(slideRoot, r.Body, r.Skin, r.Hair, r.Top, r.Bottom, r.Name);
            r.Who.transform.SetPositionAndRotation(p + new Vector3(2.1f, 0, -2.8f), Quaternion.Euler(0, 200, 0));
            r.Who.Play("idle", false, true);
        }

        void ParkSlider(int i)
        {
            var c = sliders[i].Ride;
            if (c == null) return;
            c.AiSlip = 0; c.AiGas = c.Heard = 0; c.Ghost = false;
            c.Drive(Town.DriftPit(i), Quaternion.Euler(0, 180, 0), 0, false);
        }

        /// The dash button when you're stopped inside the park.
        bool SlideAction(out string text, out System.Action act)
        {
            text = null; act = null;
            var p = MyCar.transform.position;
            if (SlideOn || StripOn || boating || Abroad.Here != null || Mathf.Abs(MyCar.Speed) > 0.6f || !Town.DriftArea.Contains(new Vector2(p.x, p.z))) return false;
            text = "Drift"; act = OpenSlide;
            return true;
        }

        // ---------- Every frame ----------

        readonly int[] lapPair = { 1, 3 }; float lapAt = -1, lapWait; readonly float[] lapV = new float[2]; readonly float[] lapS = new float[2];

        void SlideTick()
        {
            if (slideRoot == null || Town == null) return;
            var at = InCar ? MyCar.transform.position : You.transform.position;
            var A = Town.DriftArea;
            bool near = Abroad.Here == null && at.x > A.xMin - 200 && at.x < A.xMax + 200 && at.z > A.yMin - 160 && at.z < A.yMax + 160;
            if (slideRoot.gameObject.activeSelf != near) slideRoot.gameObject.SetActive(near);
            bool inside = near && InCar && !riding && !boating && A.Contains(new Vector2(at.x, at.z));
            if (MyCar != null)
            {
                bool pits = Town.DriftPits.Contains(new Vector2(at.x, at.z));
                MyCar.Park = inside && !pits;
                MyCar.OffTrack = false;
                if (MyCar.Park && slide != SlidePhase.Pick)
                {
                    Town.DriftNear(at, -1, out float right);
                    MyCar.OffTrack = Mathf.Abs(right) > Town.DriftHalf + 4 && at.z < 341;
                }
                Rig.ChaseSlip = MyCar.Park && !MyCar.Spinning ? MyCar.Slip : 0;
            }
            if (near) FloodPark(at);
            if (!near) { if (SlideOn) SlideQuit(false); lapAt = -1; return; }
            // One a frame, so driving past never hitches.
            for (int i = 0; i < sliders.Length; i++)
                if (sliders[i].Ride == null) { SpawnSlider(i); break; }
            if (inside && !SlideOn && Save.First("sidewinder")) Toast("Welcome to Sidewinder! Stop anywhere in here and tap Drift.");
            if (SlideOn) SlideRace(); else Laps(at);
        }

        /// Floodlit at night, like the dragway.
        void FloodPark(Vector3 at)
        {
            var A = Town.DriftArea;
            float lit = Mathf.Clamp01((darkness - 0.05f) / 0.6f) * Mathf.Clamp01(1 - Mathf.Max(Mathf.Abs(at.x - A.center.x) - A.width / 2, Mathf.Abs(at.z - A.center.y) - A.height / 2) / 40);
            if (lit < 0.01f) return;
            RenderSettings.ambientSkyColor = Color.Lerp(RenderSettings.ambientSkyColor, Shapes.Hex("#AEB8CC"), lit * 0.6f);
            RenderSettings.ambientEquatorColor = Color.Lerp(RenderSettings.ambientEquatorColor, Shapes.Hex("#C9BFB2"), lit * 0.6f);
            RenderSettings.ambientGroundColor = Color.Lerp(RenderSettings.ambientGroundColor, Shapes.Hex("#6E665C"), lit * 0.6f);
            if (Lighting.Sun != null) { Lighting.Sun.intensity = Mathf.Lerp(Lighting.Sun.intensity, 0.75f, lit); Lighting.Sun.color = Color.Lerp(Lighting.Sun.color, Shapes.Hex("#FFF1D6"), lit); }
        }

        /// When you're not running, two of the regulars slide the lap together, nose to door.
        void Laps(Vector3 you)
        {
            if (sliders[sliders.Length - 1].Ride == null) return;
            float dt = Time.deltaTime;
            if (lapAt < 0) { lapAt = 0; lapS[0] = 300; lapS[1] = 289; lapV[0] = lapV[1] = 6; }
            bool held = false;
            for (int i = 0; i < 2; i++)
            {
                var c = sliders[lapPair[i]].Ride;
                var to = you - c.transform.position; to.y = 0;
                held |= to.magnitude < 13 && Vector3.Dot(to.normalized, Quaternion.Euler(0, Town.DriftHeading(lapS[i]), 0) * Vector3.forward) > 0.5f;
            }
            // They pull up for you if you're in the way, but not forever.
            lapWait = held ? lapWait + dt : Mathf.Max(0, lapWait - dt * 0.4f);
            for (int i = 0; i < 2; i++)
            {
                float want = held && lapWait < 6 ? 0 : planPace[(int)lapS[i] % planPace.Length] * 0.9f;
                if (i == 1) want = Mathf.Max(0, want + (lapS[0] - lapS[1] - 8) * 0.8f);      // the second car keeps the gap
                lapV[i] = Mathf.MoveTowards(lapV[i], want, (want < lapV[i] ? 14 : 8) * dt);
                lapS[i] += lapV[i] * dt;
                float far = (sliders[lapPair[i]].Ride.transform.position - you).magnitude;
                PlaceSlider(sliders[lapPair[i]], lapS[i], lapV[i], want < lapV[i] - 1, Mathf.Clamp01(1.1f - far / 70) * 0.5f);
            }
        }

        // ---------- The pits: pick who to battle by looking at their car ----------

        RectTransform slidePits; Text slideName, slideInfo, slideMoney, slideTarget; Image[] slidePips, slideArcs; Image slideGo, slideGoIcon;

        void OpenSlide()
        {
            if (Save.wanted > 0) { Toast("Lose the police first. They don't let you drift with cops outside.", true); return; }
            if (MyCar.Fuel < 8) { Toast("You need a little gas in the tank to drift.", true); return; }
            SlideClean();
            slider = null; lapAt = -1;
            for (int i = 0; i < sliders.Length; i++) { if (sliders[i].Ride == null) SpawnSlider(i); ParkSlider(i); }
            slide = SlidePhase.Pick;
            slideCar = MyCar;
            Dash.SetAction(null, null);
            Dash.Show(false);
            MyCar.transform.SetPositionAndRotation(new Vector3(-290, 0, 362), Quaternion.Euler(0, 160, 0));
            MyCar.Stop();
            slidePick = 0;
            for (int i = 0; i < sliders.Length; i++) if (SlideOpen(i)) slidePick = i + 1;
            Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null;
            Rig.Cam.fieldOfView = 44;
            BuildSlidePits();
            ShowSlider(true);
            Sfx("ui_open_002", 0.5f);
        }

        void BuildSlidePits()
        {
            slidePits = Ui.Rect("Drift pits", Hud.Safe);
            Ui.Stretch(slidePits);
            var bottom = new Vector2(0.5f, 0);
            slideName = Lit(slidePits, "", 92, Color.white, bottom, new Vector2(0, 132), new Vector2(1100, 110)); slideName.fontStyle = FontStyle.Italic;
            slideInfo = Lit(slidePits, "", 30, new Color(1, 1, 1, 0.85f), bottom, new Vector2(0, 100), new Vector2(900, 40));
            slideMoney = Lit(slidePits, "", 60, Hud.Gold, bottom, new Vector2(0, 26), new Vector2(700, 76));
            // How far over the car hangs, how much it fights you, and the score to beat.
            slideArcs = new[]
            {
                Gauge(slidePits, Shapes.Hex("#C04CFF"), Vector2.zero, new Vector2(110, 110), 128, "swap"),
                Gauge(slidePits, Shapes.Hex("#5AB8FF"), Vector2.zero, new Vector2(256, 110), 128, "tire"),
                Gauge(slidePits, Hud.Mint, Vector2.zero, new Vector2(402, 110), 128, "blank"),
            };
            slideTarget = Lit(slidePits, "", 38, Color.white, Vector2.zero, new Vector2(402, 110), new Vector2(128, 60));
            slideTarget.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            Round(slidePits, "back", Hud.Glass, Color.white, 110, () => FlipSlide(-1), out var l);
            Ui.Place(l.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(26, 20), Vector2.one * 110);
            Round(slidePits, "play1", Hud.Glass, Color.white, 110, () => FlipSlide(1), out var r);
            Ui.Place(r.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-26, 20), Vector2.one * 110);
            Round(slidePits, "flag", Hud.Mint, Hud.Ink, 176, PickSlide, out slideGo);
            Ui.Place(slideGo.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-44, 34), Vector2.one * 176);
            slideGoIcon = slideGo.transform.Find("Icon").GetComponent<Image>();
            Round(slidePits, "close", Hud.Glass, Color.white, 86, () => SlideQuit(true), out var x);
            Ui.Place(x.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-250, 40), Vector2.one * 86);
            slidePips = new Image[sliders.Length + 1];
            for (int i = 0; i <= sliders.Length; i++)
            {
                int pick = i;
                bool open = i == 0 || SlideOpen(i - 1), beaten = i > 0 && SlideBeat(i - 1);
                var tint = i == 0 ? Color.white : Shapes.Hex(sliders[i - 1].Tint);
                Round(slidePits, i == 0 ? "car" : beaten ? "check" : open ? "flag" : "lock", open ? tint : new Color(0.16f, 0.18f, 0.25f, 0.85f), i == 0 ? Hud.Ink : Color.white, 62, () => { slidePick = pick; ShowSlider(false); }, out var pip);
                Ui.Place(pip.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2((i - sliders.Length / 2f) * 80, -178), Vector2.one * 62);
                slidePips[i] = pip;
            }
        }

        void FlipSlide(int by) { slidePick = (slidePick + by + sliders.Length + 1) % (sliders.Length + 1); ShowSlider(false); }

        void ShowSlider(bool snap)
        {
            bool solo = slidePick == 0; int i = slidePick - 1;
            var r = solo ? null : sliders[i];
            bool open = solo || SlideOpen(i);
            for (int j = 0; j < slidePips.Length; j++) slidePips[j].rectTransform.localScale = Vector3.one * (j == slidePick ? 1.35f : 0.92f);
            var spec = solo ? MyCar.Spec : r.Spec;
            slideName.text = solo ? "SOLO RUN" : r.Name;
            slideName.color = solo ? Color.white : Color.Lerp(Shapes.Hex(r.Tint), Color.white, 0.35f);
            string mood = Car.WildOf(spec) > 0.8f ? "TOO MUCH POWER, IT WANTS TO SPIN" : spec.Drift >= 1.1f ? "BUILT FOR DRIFTING" : spec.Drag >= 1.05f ? "BUILT FOR STRAIGHTS" : "ALL-ROUNDER";
            slideInfo.text = solo ? "YOUR " + spec.Name.ToUpperInvariant() + "   ·   " + mood + (Save.driftBest > 0 ? "   ·   BEST " + Save.driftBest.ToString("0") : "") : spec.Full.ToUpperInvariant();
            int stake = solo || !open || SlidToday(i) ? 0 : r.Stake;
            slideMoney.text = solo ? "FREE" : !open ? "BEAT " + sliders[i - 1].Name : stake == 0 ? "FOR FUN" : "$" + stake.ToString("N0") + (i == sliders.Length - 1 && !SlideBeat(i) ? "  +  CROWN" : "");
            slideMoney.color = open ? Hud.Gold : Hud.Coral;
            slideArcs[0].fillAmount = Mathf.InverseLerp(0.6f, 1.4f, spec.Drift);
            slideArcs[1].fillAmount = 1 - Mathf.Clamp01(solo ? Car.WildOf(spec) * 0.8f : 0.05f);
            float score = solo ? Save.driftBest : r.Score;
            slideArcs[2].fillAmount = score / 100;
            slideTarget.text = score > 0 ? score.ToString("0") : "?";
            slideGo.color = open ? Hud.Mint : new Color(0.16f, 0.18f, 0.25f, 0.9f);
            slideGoIcon.sprite = Icons.Get(open ? "flag" : "lock");
            slideGoIcon.color = open ? Hud.Ink : Color.white;
            pitOrbit = 0;
            if (!solo && r.Who != null) r.Who.Play(open ? "victory" : "idle", true, !open);
            if (snap) SlideCamera(true);
        }

        void SlideCamera(bool snap)
        {
            var c = slidePick == 0 ? MyCar : sliders[slidePick - 1].Ride;
            pitOrbit += Time.unscaledDeltaTime * 5;
            float yaw = c.transform.eulerAngles.y + 24 + Mathf.Sin(pitOrbit * 0.05f) * 5;
            var look = c.transform.position + Vector3.up * 0.55f;
            var eye = c.transform.position + Quaternion.Euler(0, yaw, 0) * new Vector3(0, 1.45f, 7.6f);
            float k = snap ? 1 : 1 - Mathf.Exp(-Time.unscaledDeltaTime * 7);
            pitEye = Vector3.Lerp(pitEye, eye, k); pitLook = Vector3.Lerp(pitLook, look, k);
            Rig.Cam.nearClipPlane = 0.2f;
            Rig.Cam.transform.SetPositionAndRotation(pitEye, Quaternion.LookRotation(pitLook - pitEye));
        }

        float slideSwipe = float.NaN;
        void SlideSwipe()
        {
            float x = Input.touchCount > 0 ? Input.GetTouch(0).position.x : Input.mousePosition.x;
            if (Input.touchCount == 0 && !Input.GetMouseButton(0)) { slideSwipe = float.NaN; return; }
            if (float.IsNaN(slideSwipe)) { slideSwipe = x; return; }
            if (float.IsInfinity(slideSwipe)) return;
            float moved = (x - slideSwipe) / Screen.width;
            if (Mathf.Abs(moved) > 0.12f) { FlipSlide(moved < 0 ? 1 : -1); Sfx("ui_click_002", 0.4f); slideSwipe = float.PositiveInfinity; }
        }

        void PickSlide()
        {
            int i = slidePick - 1;
            if (i >= 0 && !SlideOpen(i)) { Toast("Beat " + sliders[i - 1].Name + " first.", true); return; }
            slider = i < 0 ? null : sliders[i];
            StartSlide();
        }

        // ---------- The run ----------

        int slideI; float slideRight;                         // where you are on the lap
        float sumAngle, sumSpeed, sumChase, lineScore, linkScore, spinLoss, touchLoss, touchWait; int judged, judgeTotal, spinsSeen, cornerNow; bool cornerClean;
        readonly float[] markGot = new float[7]; readonly bool[] markDone = new bool[7]; float zoneIn; int zoneSeen;

        float AngleScore => 40 * sumAngle / judgeTotal;
        float StyleScore => 12 * sumSpeed / judgeTotal + linkScore;
        float ChaseScore => slider == null ? 0 : 10 * sumChase / judgeTotal;
        float SlideScore => Mathf.Max(0, AngleScore + lineScore + StyleScore + ChaseScore - spinLoss - touchLoss);

        void StartSlide()
        {
            int i = slider == null ? -1 : System.Array.IndexOf(sliders, slider);
            slideStake = i < 0 || SlidToday(i) ? 0 : slider.Stake;
            if (slideStake > 0 && !CanBuy(Save, slideStake)) { Toast("You need $" + slideStake.ToString("N0") + " to battle " + slider.Name + ".", true); return; }
            SlideClean();
            slide = SlidePhase.Count;
            slideClock = 0; slideAway = 0; slideCard = slideWon = slideKing = slideRecord = false; slidePay = 0;
            sumAngle = sumSpeed = sumChase = lineScore = linkScore = spinLoss = touchLoss = touchWait = zoneIn = 0; judged = zoneSeen = 0; cornerNow = 0; cornerClean = true;
            judgeTotal = 0; foreach (var c in Town.DriftCorners) judgeTotal += c.to - c.from + 1;
            for (int m = 0; m < markGot.Length; m++) { markGot[m] = 0; markDone[m] = false; Town.SetDriftMark(m, false); }
            slidePaid = slideStake > 0;
            if (slidePaid)
            {
                Spend(slideStake, "Drift stake");
                if (Save.driftDay != Save.day) { Save.driftDay = Save.day; Save.driftRaced = 0; }
                Save.driftRaced |= 1 << i;
            }
            slideFoeScore = slider == null ? 0 : slider.Score + Random.Range(-1.5f, 1.5f);
            slideFoeAt = SlideLine + SlideFoeLead; slideFoeV = 0;
            if (slider != null) { slider.Ride.Ghost = true; PlaceSlider(slider, slideFoeAt, 0, true, 0.4f); }
            reverseGear = false;
            MyCar.transform.SetPositionAndRotation(Town.DriftAt(SlideLine - 3), Quaternion.Euler(0, Town.DriftHeading(SlideLine), 0));
            MyCar.Stop();
            MyCar.NitroLeft = MyCar.NitroCap;
            slideI = (int)SlideLine - 3; spinsSeen = MyCar.Spins;
            Dash.Show(true);
            Rig.Mode = CameraRig.View.Chase; Rig.Walker = MyCar.transform; Rig.Yaw = 0; Rig.LookPitch = 14;
            Rig.Snap();
            BuildSlideUi();
        }

        /// Called from the driving code while a run is on. You drive it yourself; this only holds the car at the line and after the finish.
        void SlideControls()
        {
            if (slide == SlidePhase.Run) { if (slideBot >= 0) SlideBot(); return; }
            reverseGear = false; reverseHold = 0;
            MyCar.Reverse = MyCar.Handbrake = MyCar.Nitro = false;
            MyCar.Throttle = 0; MyCar.Steer = 0;
            MyCar.Brake = slide == SlidePhase.Done ? 0.6f : 1;
        }

        void SlideRace()
        {
            if (!InCar || MyCar != slideCar) { SlideQuit(false); return; }
            if (slide == SlidePhase.Pick) { SlideSwipe(); SlideCamera(false); return; }
            float dt = Time.deltaTime;
            float was = slideClock; slideClock += dt;
            if (slide == SlidePhase.Count)
            {
                // Three reds, then green.
                for (int i = 0; i < 3; i++) slideLamps[i].color = slideClock > 2.4f ? Shapes.Hex("#2BF06A") : slideClock > 0.6f + i * 0.6f ? Shapes.Hex("#FF2F2F") : new Color(1, 1, 1, 0.12f);
                for (int i = 0; i < 3; i++) if (was < 0.6f + i * 0.6f && slideClock >= 0.6f + i * 0.6f) Sfx("ui_click_002", 0.5f);
                if (slideClock > 2.4f) { slide = SlidePhase.Run; slideClock = 0; Sfx("ui_confirmation_002", 0.7f); SlideSay("GO", Hud.Mint); }
            }
            else
            {
                if (slide == SlidePhase.Run && slideClock > 0.8f) foreach (var l in slideLamps) if (l.gameObject.activeSelf) l.gameObject.SetActive(false);
                FoeSlides(dt);
                if (slide == SlidePhase.Run) Judge(dt);
                else if (!slideCard && slideClock > 1.1f) { slideCard = true; ShowSlideCard(); }
            }
            SlideUiTick(dt);
        }

        /// They lead. Quicker rivals leave less room to hide, and nobody waits for you.
        void FoeSlides(float dt)
        {
            if (slider == null) return;
            bool past = slideFoeAt > Town.DriftEnd + 25;
            float want = past ? 0 : planPace[(int)slideFoeAt] * slider.Pace;
            float v0 = slideFoeV, room = slideFoeAt - slideI, pull = 9.5f;
            // They're leading: get on their door and they push harder, so only a real lunge ends in contact.
            if (!past && room < 10) { want = Mathf.Max(want, MyCar.Speed + (10 - room) * 0.9f); pull = 18; }
            slideFoeV = Mathf.MoveTowards(slideFoeV, want, (want < slideFoeV ? 12 : pull) * dt);
            slideFoeAt += slideFoeV * dt;
            float gap = (slider.Ride.transform.position - MyCar.transform.position).magnitude;
            PlaceSlider(slider, slideFoeAt, slideFoeV, slideFoeV < v0 - 0.01f, Mathf.Clamp01(1.1f - gap / 60) * 0.6f);
        }

        void Judge(float dt)
        {
            var c = MyCar; var p = c.transform.position;
            int now = Town.DriftNear(p, slideI, out slideRight);
            int ahead = now - slideI;
            bool lost = Mathf.Abs(slideRight) > 26 || slideClock > 110;
            slideAway = lost ? slideAway + dt : Mathf.Abs(slideRight) > 13 ? slideAway + dt * 0.35f : 0;
            if (slideAway > 2.5f || slideClock > 112) { SlideSay("OFF COURSE", Shapes.Hex("#FF5A4A")); SlideOver(true); return; }
            bool sliding = c.Drifting && !c.Spinning && Mathf.Abs(slideRight) < Town.DriftHalf + 1.1f;
            // Every spin costs you.
            if (c.Spins > spinsSeen) { spinsSeen = c.Spins; spinLoss += 10; SlideSay("SPUN OUT  -10", Shapes.Hex("#FF5A4A")); Sfx("ui_error_004", 0.6f); }
            if (slider != null)
            {
                float gap = (slider.Ride.transform.position - p).magnitude;
                touchWait -= dt;
                if (gap < 2.3f && touchWait <= 0) { touchWait = 1.6f; touchLoss += 5; SlideSay("CONTACT  -5", Hud.Coral); Sfx("impactSoft_medium_000", 0.7f); }
            }
            for (int s = slideI + 1; s <= now && ahead < 60; s++) JudgeAt(s, sliding);
            if (ahead > 0) slideI = now;
            if (slideI >= Town.DriftEnd) SlideOver(false);
        }

        /// One meter of the course, as the judges see it.
        void JudgeAt(int s, bool sliding)
        {
            var c = MyCar;
            if (cornerNow < Town.DriftCorners.Length)
            {
                var (from, to, turn) = Town.DriftCorners[cornerNow];
                if (s >= from && s <= to)
                {
                    judged++;
                    if (sliding)
                    {
                        sumAngle += Mathf.Clamp01((c.Slip * turn - 12) / 46);
                        sumSpeed += Mathf.Clamp01((c.Speed - 8) / 12);
                    }
                    if (slider != null) sumChase += sliding ? Mathf.Clamp01((18 - (slider.Ride.transform.position - c.transform.position).magnitude) / 11) : 0;
                }
                if (s > from + 12 && !sliding) cornerClean = false;      // straightened up, spun or ran wide
                if (s > to)
                {
                    if (cornerClean) { linkScore += 2.6f; if (cornerNow > 0) SlideSay("LINKED", Hud.Gold); }
                    cornerNow++; cornerClean = sliding;
                }
            }
            for (int m = 0; m < markDone.Length; m++)
            {
                if (markDone[m]) continue;
                var (from, to, side) = Town.DriftMarks[m];
                if (from == to)
                {
                    if (s < from - 4) break;
                    float miss = Town.DriftHalf + 0.1f - slideRight * side;                         // from the middle of the car to the inside edge
                    if (sliding && miss > -0.9f) markGot[m] = Mathf.Max(markGot[m], Mathf.Clamp01(1 - (miss - 1.6f) / 3.4f));
                    if (s < from + 4) break;
                    MarkDone(m, "CLIP");
                }
                else
                {
                    if (s < from) break;
                    zoneSeen++;
                    if (sliding && slideRight * side > 2.9f) zoneIn++;
                    if (s < to) break;
                    markGot[m] = Mathf.Clamp01(zoneIn / zoneSeen / 0.8f);
                    zoneIn = zoneSeen = 0;
                    MarkDone(m, "ZONE");
                }
            }
        }

        void MarkDone(int m, string what)
        {
            markDone[m] = true;
            lineScore += 5 * markGot[m];
            if (markGot[m] > 0.35f) { Town.SetDriftMark(m, true); SlideSay((markGot[m] > 0.85f ? "PERFECT " : "") + what + "  +" + (5 * markGot[m]).ToString("0"), Hud.Mint); Sfx("ui_confirmation_002", 0.5f); }
            else SlideSay("MISSED " + what, Hud.Coral);
        }

        void SlideOver(bool gaveUp)
        {
            slide = SlidePhase.Done; slideClock = 0;
            float score = gaveUp ? 0 : SlideScore;
            slideWon = slider != null && !gaveUp && score > slideFoeScore;
            slideFailed = gaveUp;
            Save.driftRuns++;
            GainXp(Skill.Driving, 14);
            slideRecord = !gaveUp && score - ChaseScore > Save.driftBest;
            if (slideRecord) Save.driftBest = score - ChaseScore;
            if (slider != null && slideWon)
            {
                int i = System.Array.IndexOf(sliders, slider);
                bool first = !SlideBeat(i);
                Save.driftWins++; Save.driftBeat |= 1 << i;
                slidePay = slidePaid ? slideStake * 2 : 0;
                slideKing = first && i == sliders.Length - 1;
                if (slideKing) slidePay += DriftCrown;
                Save.money += slidePay;
                SlideSay("WIN", Hud.Mint); Sfx("jingle_skill", 0.7f);
                if (slidePay > 0) Sfx("jingle_money", 0.5f);
            }
            else
            {
                slidePay = slidePaid ? -slideStake : 0;
                if (slider != null) { SlideSay("LOSS", Shapes.Hex("#FF5A4A")); Sfx("ui_close_002", 0.6f); }
                else Sfx("ui_confirmation_002", 0.6f);
            }
            slidePaid = false;
        }
        bool slideFailed;

        // ---------- What you see while sliding ----------

        RectTransform slideUi, slideNeedle; Text slideBig, slideMine, slideTheirs, slideHint; Image[] slideMarks, slideLamps; Image slideBarMine, slideBarFoe, slideHot;

        void SlideSay(string text, Color color) { if (slideBig == null) return; slideBig.text = text; slideBig.color = color; }

        static Image SlideArc(Transform parent, Color color, float from, float to, float size, float thick)
        {
            // Degrees sideways, -90 on the left to 90 on the right, drawn over the top of a circle.
            var img = new GameObject("Arc", typeof(RectTransform)).AddComponent<Image>();
            img.transform.SetParent(parent, false);
            img.sprite = Icons.Ring(thick); img.color = color; img.raycastTarget = false;
            img.type = Image.Type.Filled; img.fillMethod = Image.FillMethod.Radial360; img.fillOrigin = (int)Image.Origin360.Top; img.fillClockwise = true;
            img.fillAmount = (to - from) / 360;
            Ui.Place(img.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * size);
            img.rectTransform.localRotation = Quaternion.Euler(0, 0, -from);
            return img;
        }

        void BuildSlideUi()
        {
            slideUi = Ui.Rect("Drift run", Hud.Safe);
            Ui.Stretch(slideUi);
            var top = new Vector2(0.5f, 1); var mid = new Vector2(0.5f, 0.5f);
            // The angle dial: green where the judges like it, red where this car lets go.
            var dial = Ui.Rect("Angle", slideUi);
            Ui.Place(dial, top, mid, new Vector2(0, -262), new Vector2(300, 300));
            float limit = Car.SpinAngle(MyCar.Spec), good = Mathf.Min(38, limit - 8);
            SlideArc(dial, new Color(0.05f, 0.06f, 0.1f, 0.62f), -90, 90, 330, 0.24f);
            SlideArc(dial, new Color(1, 1, 1, 0.16f), -90, 90, 300, 0.12f);
            foreach (int s in new[] { -1, 1 })
            {
                SlideArc(dial, Hud.Mint, s < 0 ? -limit : good, s < 0 ? -good : limit, 300, 0.12f);
                SlideArc(dial, Shapes.Hex("#FF3B30"), s < 0 ? -90 : limit, s < 0 ? -limit : 90, 300, 0.12f);
            }
            slideNeedle = Ui.Rect("Needle", dial);
            Ui.Place(slideNeedle, mid, mid, Vector2.zero, Vector2.zero);
            slideHot = Ui.Panel("Tip", slideNeedle, Color.white, false, 4f); slideHot.raycastTarget = false;
            Ui.Place(slideHot.rectTransform, mid, new Vector2(0.5f, 0), new Vector2(0, 104), new Vector2(12, 50));
            slideMine = Lit(slideUi, "0", 84, Color.white, top, new Vector2(0, -186), new Vector2(200, 92));
            slideTheirs = null; slideBarFoe = null;
            if (slider != null)
            {
                // Both scores climbing side by side.
                Image Bar(Color color, float y)
                {
                    var back = Ui.Panel("Bar", slideUi, new Color(0.05f, 0.06f, 0.1f, 0.6f), false, 4f); back.raycastTarget = false;
                    Ui.Place(back.rectTransform, top, new Vector2(1, 1), new Vector2(-190, y), new Vector2(330, 24));
                    var fill = Ui.Panel("Fill", back.transform, color, false, 4f); fill.raycastTarget = false;
                    Ui.Place(fill.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(3, 0), new Vector2(18, 18));
                    return fill;
                }
                slideBarMine = Bar(Hud.Mint, -156); slideBarFoe = Bar(Shapes.Hex(slider.Tint), -190);
                slideTheirs = Lit(slideUi, slider.Name, 24, Color.Lerp(Shapes.Hex(slider.Tint), Color.white, 0.4f), top, new Vector2(-355, -218), new Vector2(330, 32));
            }
            else slideBarMine = null;
            // The seven things the line judge wants: rounds are posts, bars are zones.
            slideMarks = new Image[7];
            for (int i = 0; i < 7; i++)
            {
                bool post = Town.DriftMarks[i].from == Town.DriftMarks[i].to;
                var m = Ui.Panel("Mark", slideUi, new Color(1, 1, 1, 0.22f), post, 4f); m.raycastTarget = false;
                if (post) m.type = Image.Type.Simple;
                Ui.Place(m.rectTransform, top, mid, new Vector2((i - 3) * 46, -286), post ? new Vector2(28, 28) : new Vector2(38, 16));
                slideMarks[i] = m;
            }
            slideBig = Lit(slideUi, "", 76, new Color(1, 1, 1, 0), top, new Vector2(0, -318), new Vector2(1200, 100)); slideBig.fontStyle = FontStyle.Italic;
            slideHint = Lit(slideUi, "", 30, Color.white, top, new Vector2(-70, -420), new Vector2(900, 50));
            slideLamps = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                var b = Ui.Panel("Lamp", slideUi, new Color(1, 1, 1, 0.12f), true); b.type = Image.Type.Simple; b.raycastTarget = false;
                Ui.Place(b.rectTransform, top, mid, new Vector2((i - 1) * 120, -370), Vector2.one * 96);
                slideLamps[i] = b;
            }
        }

        void SlideUiTick(float dt)
        {
            if (slideBig == null || slideCard) return;
            var c = MyCar;
            slideNeedle.localRotation = Quaternion.Euler(0, 0, -Mathf.Clamp(c.Slip, -90, 90));
            float over = Mathf.Abs(c.Slip) - Car.SpinAngle(c.Spec);
            slideHot.color = over > 0 ? Shapes.Hex("#FF3B30") : over > -22 && Mathf.Abs(c.Slip) > 25 ? Hud.Mint : Color.white;
            slideMine.text = SlideScore.ToString("0");
            float share = judgeTotal > 0 ? judged / (float)judgeTotal : 0;
            if (slideBarFoe != null)
            {
                slideBarMine.rectTransform.sizeDelta = new Vector2(Mathf.Max(18, 324 * Mathf.Clamp01(SlideScore / 110)), 18);
                slideBarFoe.rectTransform.sizeDelta = new Vector2(Mathf.Max(18, 324 * slideFoeScore * share / 110), 18);
            }
            for (int i = 0; i < 7; i++) slideMarks[i].color = !markDone[i] ? new Color(1, 1, 1, 0.22f) : markGot[i] > 0.35f ? Color.Lerp(Hud.Gold, Hud.Mint, markGot[i]) : Shapes.Hex("#FF5A4A");
            // A word of help on your first few runs, only while it matters.
            string hint = "";
            if (Save.driftRuns < 4 && slide == SlidePhase.Run && !c.Drifting)
                hint = slideI > 70 && slideI < 200 ? "TAP DRIFT AND STEER INTO THE CORNER, THEN STAY ON THE GAS" : slideI >= 200 ? "TAP DRIFT TO GET SIDEWAYS AGAIN" : "";
            else if (Save.driftRuns < 4 && slide == SlidePhase.Run && over > -3) hint = "TOO FAR! LET OFF THE GAS AND STRAIGHTEN THE STICK";
            if (slideHint.text != hint) slideHint.text = hint;
            slideBig.color = new Color(slideBig.color.r, slideBig.color.g, slideBig.color.b, Mathf.MoveTowards(slideBig.color.a, 0, dt * 0.7f));
        }

        // ---------- The judges' cards ----------

        void ShowSlideCard()
        {
            foreach (Transform t in slideUi) t.gameObject.SetActive(false);
            var p = Ui.Panel("Card", slideUi, new Color(0.03f, 0.035f, 0.05f, 0.93f), false, 1.8f).rectTransform;
            var mid = new Vector2(0.5f, 0.5f); var top = new Vector2(0.5f, 1);
            Ui.Place(p, mid, mid, new Vector2(0, 50), new Vector2(1000, 530));
            float score = slideFailed ? 0 : SlideScore;
            string head = slideFailed ? "OFF COURSE" : slider == null ? (slideRecord ? "NEW BEST" : "JUDGED") : slideWon ? (slideKing ? "KING OF SIDEWAYS" : "YOU WIN") : "YOU LOSE";
            var h = Lit(p, head, 62, slideWon || slider == null && !slideFailed ? Hud.Mint : Shapes.Hex("#FF5A4A"), top, new Vector2(0, -18), new Vector2(900, 76)); h.fontStyle = FontStyle.Italic;
            // Your score against theirs.
            Lit(p, score.ToString("0.0"), 116, Color.white, top, new Vector2(slider != null ? -220 : 0, -92), new Vector2(420, 126));
            if (slider != null)
            {
                Lit(p, slideFoeScore.ToString("0.0"), 116, Color.Lerp(Shapes.Hex(slider.Tint), Color.white, 0.3f), top, new Vector2(220, -92), new Vector2(420, 126));
                Lit(p, "YOU", 24, Hud.Mint, top, new Vector2(-220, -212), new Vector2(300, 32));
                Lit(p, slider.Name, 24, Color.Lerp(Shapes.Hex(slider.Tint), Color.white, 0.3f), top, new Vector2(220, -212), new Vector2(300, 32));
                Lit(p, slidePay == 0 ? "FOR FUN" : (slidePay > 0 ? "+$" : "-$") + Mathf.Abs(slidePay).ToString("N0"), 40, slidePay < 0 ? Shapes.Hex("#FF5A4A") : Hud.Gold, top, new Vector2(0, -206), new Vector2(300, 50));
            }
            // A dial for each judge.
            float lost = spinLoss + touchLoss;
            var dials = new List<(string name, float got, float of, Color color)>
            {
                ("ANGLE", AngleScore, 40, Shapes.Hex("#C04CFF")), ("LINE", lineScore, 35, Hud.Gold), ("STYLE", StyleScore, 25, Shapes.Hex("#5AB8FF")),
            };
            if (slider != null) dials.Add(("CHASE", ChaseScore, 10, Hud.Mint));
            if (lost > 0) dials.Add(("MISTAKES", lost, 30, Shapes.Hex("#FF5A4A")));
            for (int i = 0; i < dials.Count; i++)
            {
                var (name, got, of, color) = dials[i];
                float x = (i - (dials.Count - 1) / 2f) * 186;
                var ring = Gauge(p, color, new Vector2(0.5f, 0), new Vector2(x, 152), 156, "blank");
                ring.fillAmount = Mathf.Clamp01(got / of);
                var n = Lit(p, (name == "MISTAKES" ? "-" : "") + got.ToString("0"), 52, Color.white, new Vector2(0.5f, 0), new Vector2(x, 152), new Vector2(150, 64));
                n.rectTransform.pivot = mid;
                Lit(p, name, 22, new Color(1, 1, 1, 0.7f), new Vector2(0.5f, 0), new Vector2(x, 30), new Vector2(180, 30));
            }
            void B(string icon, Color bg, Color fg, float x, float size, System.Action act)
            {
                Round(slideUi, icon, bg, fg, size, act, out var img);
                Ui.Place(img.rectTransform, mid, mid, new Vector2(x, -304), Vector2.one * size);
            }
            Dash.Show(false);
            B("redo", Hud.Mint, Hud.Ink, 0, 136, SlideAgain);
            B("flag", Hud.Gold, Hud.Ink, -170, 112, OpenSlide);
            B("close", Hud.Glass, Color.white, 170, 112, () => SlideQuit(true));
        }

        void SlideAgain()
        {
            if (MyCar.Fuel < 8) { Toast("You're nearly out of gas.", true); return; }
            StartSlide();
        }

        // ---------- Cleaning up ----------

        void SlideClean()
        {
            if (slidePits != null) Destroy(slidePits.gameObject);
            if (slideUi != null) Destroy(slideUi.gameObject);
            slidePits = slideUi = null; slideBig = null;
            for (int m = 0; m < 7; m++) Town.SetDriftMark(m, false);
            if (slider != null) ParkSlider(System.Array.IndexOf(sliders, slider));
        }

        /// Back to normal driving. tidy: you left on purpose, so your car waits by the gate.
        void SlideQuit(bool tidy)
        {
            // Walking away before the green gives the stake back; after that it's lost.
            if (slidePaid && slide == SlidePhase.Count) { Save.money += slideStake; Save.driftRaced &= ~(1 << System.Array.IndexOf(sliders, slider)); }
            slidePaid = false;
            SlideClean();
            slide = SlidePhase.Off; slider = null; lapAt = -1;
            if (!InCar) return;
            if (tidy)
            {
                MyCar.transform.SetPositionAndRotation(new Vector3(Town.DriftGateX, 0, 360), Quaternion.identity);
                MyCar.Stop();
            }
            Dash.Show(true);
            Rig.Mode = CameraRig.View.Chase; Rig.Walker = MyCar.transform; Rig.Yaw = 0;
            Rig.Snap();
            SaveCar();
        }

        // ---------- The screenshot tour's driver ----------

        float slideBot = -1, slideBotWant = 48, botSteer, botErr, botThink; bool botHand; float botGas;   // slideBot: 0 clumsy to 1 perfect

        void SlideBot()
        {
            var c = MyCar; float dt = Time.deltaTime;
            botErr += -botErr * 1.2f * dt + (Random.value + Random.value + Random.value - 1.5f) * 2 * Mathf.Sqrt(dt) * (1 - slideBot) * 0.55f;
            botThink -= dt;
            if (botThink <= 0)
            {
                botThink = 0.1f + 0.12f * (1 - slideBot);
                int look = slideI + (int)(6 + c.Speed * 0.55f), n = planSide.Length;
                var to = Town.DriftAt(look, planSide[Mathf.Min(look, n - 1)]) - c.transform.position; to.y = 0;
                float moving = c.transform.eulerAngles.y - c.Slip;
                float off = Mathf.DeltaAngle(moving, Quaternion.LookRotation(to).eulerAngles.y);
                float rate = 2 * c.Speed * Mathf.Sin(off * Mathf.Deg2Rad) / to.magnitude * Mathf.Rad2Deg;
                float g = Car.SlideGrip(c.Spec, botGas) * Car.SlidePace(c.Speed), slip = rate / g;
                float tight = 0.9f; for (int q = 0; q < c.Speed + 4; q += 3) tight = Mathf.Max(tight, Mathf.Abs(Town.DriftBend(slideI + q)));
                float pace = Mathf.Min(24, slideBotWant * g / tight);
                botGas = c.Speed < pace ? 1 : 0;
                bool corner = false, soon = false;
                foreach (var k in Town.DriftCorners) { corner |= slideI >= k.from && slideI <= k.to; soon |= slideI >= k.from - 18 && slideI <= k.to; }
                if (c.Drifting) { botSteer = slip / 78 + botErr; botHand = Mathf.Abs(c.Slip) < 20 && corner && slideBot > 0.5f && Mathf.Abs(slip) > 30; }
                else { botHand = soon; botSteer = (soon ? Mathf.Sign(slip) * 0.6f : rate / 80) + botErr; }
            }
            reverseGear = false;
            c.Reverse = c.Nitro = false; c.Throttle = botGas; c.Brake = 0; c.Handbrake = botHand; c.Steer = Mathf.Clamp(botSteer, -1, 1);
        }
    }
}

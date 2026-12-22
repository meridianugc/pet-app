using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Formula 1 at Silver Bay International Circuit. Stop in the paddock and tap Race: the camera
    /// walks the garages and you swipe through the real cars (no menus). Street cars don't race here;
    /// you sign for one of five teams' F1 cars. Set a licence lap, then the Rookie Cup, the Grand
    /// Prix and the World Final, each with a qualifying lap, a lights-out start and nine rivals who
    /// know the line. How it drives is in FormulaSim, how races run is in FormulaRace.
    public partial class Life
    {
        class GpTier
        {
            public string Name, Art; public int Laps, Entry, Start; public float Slow, Fast; public int[] Pays; public bool MustStop, Line;
        }

        const float LicenceLap = 82f;
        const int FinalBonus = 100000;
        static readonly GpTier[] gpTiers =
        {
            new GpTier { Name = "SUPER LICENCE", Art = "stadium", Laps = 99, Start = 1, Line = true },
            new GpTier { Name = "ROOKIE CUP", Art = "horizontal-traffic-light", Laps = 3, Entry = 2000, Start = 1, Slow = 0.795f, Fast = 0.848f, Pays = new[] { 10000, 6000, 4000, 2000, 2000, 1000 }, Line = true },
            new GpTier { Name = "GRAND PRIX", Art = "trophy", Laps = 5, Entry = 10000, Start = 1, Slow = 0.842f, Fast = 0.892f, Pays = new[] { 50000, 28000, 16000, 8000, 5000, 2000 } },
            new GpTier { Name = "WORLD FINAL", Art = "crown", Laps = 7, Entry = 30000, Start = 0, Slow = 0.885f, Fast = 0.932f, Pays = new[] { 150000, 80000, 45000, 20000, 10000, 5000 }, MustStop = true },
        };

        enum GpPhase { Off, Pick, Lap, Grid, Race, Done, Results }
        GpPhase gp;
        bool GpOn => gp != GpPhase.Off;

        class GpCar { public Car C; public int Team; public bool Second; public List<(Renderer r, int i)> Bands = new List<(Renderer, int)>(); public Transform Flap; public Vector3 FlapP; public Quaternion FlapR; public bool FlapOpen; public int Kind = -1; }
        readonly GpCar[] gpCars = new GpCar[10];
        Transform gpRoot;
        int gpTier, gpTeam, gpTire = 1, gpStake, gpPay, gpPlace;
        FormulaRace race1; FormulaSim sim1; GpCar mine1;
        float gpHold, gpClock, gpStuck, gpBad, gpTower, gpBrake, gpShake, gpAuto = -1, gpShotSteer;
        int gpWarnings, gpLapSeen, gpPlaceSeen; bool gpOff, gpLapBad, gpJumped, gpTcam, gpFirst, gpChampion, gpRecord, gpPaid;
        bool gpNoCam;                                   // screenshots: someone else has the camera

        void SetUpCircuit()
        {
            gpRoot = new GameObject("Formula cars").transform;
            gpRoot.SetParent(transform, false);
        }

        static int GpBit(int tier) => 1 << tier;
        bool GpOpen(int tier) => tier == 0 || tier == 1 && Save.f1Licence || tier > 1 && (Save.f1Podium & GpBit(tier - 1)) != 0;
        bool GpRacedToday(int tier) => Save.f1Day == Save.day && (Save.f1Raced & GpBit(tier)) != 0;

        /// The dash button when you're stopped in the paddock.
        bool CircuitAction(out string text, out System.Action act)
        {
            text = null; act = null;
            var p = MyCar.transform.position;
            if (GpOn || boating || Abroad.Here != null || Mathf.Abs(MyCar.Speed) > 0.6f || p.z < 505 || p.z > 586 || p.x < 1086 || p.x > 1398) return false;
            text = "Race"; act = OpenGarages;
            return true;
        }

        // ---------- Every frame ----------

        void CircuitTick()
        {
            if (gpRoot == null || Town == null) return;
            var at = InCar && MyCar != null ? MyCar.transform.position : You.transform.position;
            var A = Circuit.Area;
            bool near = Abroad.Here == null && at.x > A.xMin - 330 && at.x < A.xMax + 60 && at.z > 190 && at.z < A.yMax + 60;
            Town.ShowCircuit(near || GpOn);
            if (gpRoot.gameObject.activeSelf != near) gpRoot.gameObject.SetActive(near);
            float flood = near ? Mathf.Clamp01((darkness - 0.05f) / 0.6f) : 0;
            foreach (var l in Town.CircuitLights) { bool on = flood > 0.01f; if (l.enabled != on) l.enabled = on; if (on) l.intensity = flood * 24; }
            float inside = flood * (GpOn ? 1 : Mathf.Clamp01(1 - Mathf.Max(Mathf.Abs(at.x - A.center.x) - A.width / 2, Mathf.Abs(at.z - A.center.y) - A.height / 2) / 40));
            if (inside > 0.01f)
            {
                // A night race is run under floodlights.
                RenderSettings.ambientSkyColor = Color.Lerp(RenderSettings.ambientSkyColor, Shapes.Hex("#B9C3D8"), inside * 0.75f);
                RenderSettings.ambientEquatorColor = Color.Lerp(RenderSettings.ambientEquatorColor, Shapes.Hex("#CFC8BE"), inside * 0.75f);
                RenderSettings.ambientGroundColor = Color.Lerp(RenderSettings.ambientGroundColor, Shapes.Hex("#77716A"), inside * 0.7f);
                if (Lighting.Sun != null) { Lighting.Sun.intensity = Mathf.Lerp(Lighting.Sun.intensity, 1.0f, inside); Lighting.Sun.color = Color.Lerp(Lighting.Sun.color, Shapes.Hex("#FFF6E6"), inside); }
            }
            if (!near) { if (GpOn) GpQuit(); return; }
            for (int i = 0; i < 10; i++) if (gpCars[i] == null) { SpawnGpCar(i); break; }
            if (InCar && at.z > 505 && A.Contains(new Vector2(at.x, at.z)) && !GpOn && Save.First("f1 circuit"))
                Toast("Welcome to Silver Bay Circuit! Stop in the paddock and tap Race.");
            if (GpOn) GpFrame();
        }

        void SpawnGpCar(int i)
        {
            int team = i / 2; bool second = i % 2 == 1; var t = F1Teams.All[team];
            var spec = new Car.Model { Brand = t.Name, Name = "F1", Kit = "bl-f1", Paint = t.Paint, Accel = 30, TopSpeed = 94, Grip = 3, Loud = 1.05f };
            var c = Car.Spawn(gpRoot, spec, Town.Garage(team, second), 0, null, 2.0f);
            c.Ai = true; c.StripRun = true; c.Heard = 0;
            c.SetUpSound();
            var g = new GpCar { C = c, Team = team, Second = second };
            var stripe = Shapes.Mat(Shapes.Hex(t.Stripe), 0.8f); var accent = Shapes.Mat(Shapes.Hex(t.Accent), 0.75f); var helmet = Shapes.Mat(Shapes.Hex(t.Helmets[second ? 1 : 0]), 0.9f);
            foreach (var r in c.Body.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int j = 0; j < mats.Length; j++)
                {
                    string n = mats[j] == null ? "" : mats[j].name.Split(' ')[0].Split('.')[0].Split('#')[0];
                    if (n == "Stripe") mats[j] = stripe; else if (n == "Accent") mats[j] = accent; else if (n == "Helmet") mats[j] = helmet; else if (n == "Band") g.Bands.Add((r, j));
                }
                r.sharedMaterials = mats;
            }
            g.Flap = BlenderCar.Part(c.Body, "DrsFlap");
            if (g.Flap != null) { g.FlapP = g.Flap.localPosition; g.FlapR = g.Flap.localRotation; }
            gpCars[i] = g;
            Band(g, 1);
            ParkGpCar(g);
        }

        static void ParkGpCar(GpCar g)
        {
            if (g == null) return;
            g.C.Heard = 0; g.C.AiGas = 0; g.C.Burning = false;
            g.C.Drive(Town.Garage(g.Team, g.Second), Quaternion.identity, 0, false);
            Flap(g, false);
        }

        /// The colored ring on the tires says which kind is on.
        static void Band(GpCar g, int kind)
        {
            if (g.Kind == kind) return;
            g.Kind = kind;
            var m = Shapes.Mat(Shapes.Hex(FormulaSim.Tires[kind].Color), 0.5f);
            foreach (var (r, i) in g.Bands) { var mats = r.sharedMaterials; mats[i] = m; r.sharedMaterials = mats; }
        }

        static void Flap(GpCar g, bool open)
        {
            if (g.Flap == null || g.FlapOpen == open) return;
            g.FlapOpen = open;
            g.Flap.localPosition = g.FlapP; g.Flap.localRotation = g.FlapR;
            if (!open) return;
            var r = g.Flap.GetComponent<Renderer>();
            if (r != null) g.Flap.RotateAround(r.bounds.center, g.C.Body.right, -42);
        }

        // ---------- The garages: pick an event, a car and tires ----------

        RectTransform gpUi; Text gpName, gpSub, gpMoney; Image[] gpArcs, gpPips, gpTires; Image gpGo, gpGoIcon; float gpOrbit, gpSwipe = float.NaN; Vector3 gpEye, gpLook;

        void OpenGarages()
        {
            if (Save.wanted > 0) { Toast("Lose the police first. They won't let you past the gate with cops outside.", true); return; }
            for (int i = 0; i < 10; i++) if (gpCars[i] == null) SpawnGpCar(i);
            GpClean();
            gp = GpPhase.Pick;
            race1 = null; sim1 = null; mine1 = null;
            foreach (var g in gpCars) ParkGpCar(g);
            Dash.SetAction(null, null); Dash.Show(false);
            MyCar.transform.SetPositionAndRotation(Town.PaddockSpot, Quaternion.Euler(0, 200, 0));
            MyCar.Stop(); MyCar.Running = false;
            gpTier = 0; for (int i = 1; i < gpTiers.Length; i++) if (GpOpen(i)) gpTier = i;
            gpTeam = Mathf.Clamp(Save.f1Team, 0, 4);
            gpTire = gpTiers[gpTier].Start;
            GpView(true);
            BuildGarages(); ShowGarage(true);
            Sfx("ui_open_002", 0.5f);
        }

        void GpView(bool on)
        {
            if (on) { Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null; Rig.Cam.farClipPlane = 760; RenderSettings.fogStartDistance = 190; RenderSettings.fogEndDistance = 720; }
            else { Rig.Cam.farClipPlane = 320; RenderSettings.fogStartDistance = 60; RenderSettings.fogEndDistance = 210; }
        }

        static void Picture(Image button, Sprite art, float size)
        {
            var ic = button.transform.Find("Icon").GetComponent<Image>();
            if (art != null) { ic.sprite = art; ic.color = Color.white; }
            ic.rectTransform.sizeDelta = Vector2.one * size;
        }

        /// A tire you can tap: black rubber with the compound's color on the sidewall.
        static Image TireButton(Transform parent, int kind, Vector2 anchor, Vector2 pos, float size, System.Action act)
        {
            Round(parent, "tire", Shapes.Hex("#121316"), Color.white, size, act, out var img);
            Ui.Place(img.rectTransform, anchor, new Vector2(0.5f, 0.5f), pos, Vector2.one * size);
            var ring = new GameObject("Compound", typeof(RectTransform)).AddComponent<Image>();
            ring.transform.SetParent(img.transform, false); ring.sprite = Icons.Ring(0.1f); ring.raycastTarget = false; ring.color = Shapes.Hex(FormulaSim.Tires[kind].Color);
            Ui.Stretch(ring.rectTransform, size * 0.09f, size * 0.09f, size * 0.09f, size * 0.09f);
            var ic = img.transform.Find("Icon").GetComponent<Image>(); ic.color = ring.color; ic.rectTransform.sizeDelta = Vector2.one * size * 0.52f;
            return img;
        }

        void BuildGarages()
        {
            gpUi = Ui.Rect("Garages", Hud.Safe); Ui.Stretch(gpUi);
            var bottom = new Vector2(0.5f, 0);
            gpName = Lit(gpUi, "", 86, Color.white, bottom, new Vector2(0, 132), new Vector2(1100, 104)); gpName.fontStyle = FontStyle.Italic;
            gpSub = Lit(gpUi, "", 28, new Color(1, 1, 1, 0.85f), bottom, new Vector2(0, 100), new Vector2(900, 38));
            gpMoney = Lit(gpUi, "", 42, Hud.Gold, bottom, new Vector2(0, 30), new Vector2(800, 70));
            // What this car is good at: straight-line power, cornering grip, how forgiving it is.
            gpArcs = new[]
            {
                Gauge(gpUi, Hud.Coral, Vector2.zero, new Vector2(110, 110), 128, "bolt"),
                Gauge(gpUi, Shapes.Hex("#5AB8FF"), Vector2.zero, new Vector2(256, 110), 128, "tire"),
                Gauge(gpUi, Hud.Mint, Vector2.zero, new Vector2(402, 110), 128, "shield"),
            };
            Round(gpUi, "back", Hud.Glass, Color.white, 110, () => GpFlip(-1), out var l);
            Ui.Place(l.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(26, 20), Vector2.one * 110);
            Round(gpUi, "play1", Hud.Glass, Color.white, 110, () => GpFlip(1), out var r);
            Ui.Place(r.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-26, 20), Vector2.one * 110);
            Round(gpUi, "flag", Hud.Mint, Hud.Ink, 176, GpEnter, out gpGo);
            Ui.Place(gpGo.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-44, 34), Vector2.one * 176);
            gpGoIcon = gpGo.transform.Find("Icon").GetComponent<Image>();
            Round(gpUi, "close", Hud.Glass, Color.white, 86, GpQuit, out var x);
            Ui.Place(x.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-250, 40), Vector2.one * 86);
            gpTires = new Image[3];
            for (int i = 0; i < 3; i++) { int k = i; gpTires[i] = TireButton(gpUi, i, new Vector2(1, 0), new Vector2(-(212 - i * 80), 262), 72, () => { gpTire = k; ShowGarage(false); }); }
            // The ladder: licence, rookie cup, grand prix, world final.
            gpPips = new Image[gpTiers.Length];
            for (int i = 0; i < gpTiers.Length; i++)
            {
                int pick = i; bool open = GpOpen(i), done = i == 0 ? Save.f1Licence : (Save.f1Won & GpBit(i)) != 0;
                Round(gpUi, open ? "flag" : "lock", open ? new Color(0.95f, 0.96f, 1f, 0.95f) : new Color(0.16f, 0.18f, 0.25f, 0.88f), Color.white, 92, () => { gpTier = pick; gpTire = gpTiers[pick].Start; ShowGarage(false); }, out gpPips[i]);
                Ui.Place(gpPips[i].rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2((i - 1.5f) * 122, -160), Vector2.one * 92);
                if (open) Picture(gpPips[i], ActIcons.Art(gpTiers[i].Art), 64);
                if (done) { var tick = Ui.Panel("Done", gpPips[i].transform, Hud.Mint, true); tick.type = Image.Type.Simple; tick.raycastTarget = false; Ui.Place(tick.rectTransform, new Vector2(1, 0), new Vector2(0.5f, 0.5f), new Vector2(-8, 8), Vector2.one * 34); var c = new GameObject("Icon", typeof(RectTransform)).AddComponent<Image>(); c.transform.SetParent(tick.transform, false); c.sprite = Icons.Get("check"); c.color = Hud.Ink; c.raycastTarget = false; Ui.Stretch(c.rectTransform, 7, 7, 7, 7); }
            }
        }

        void GpFlip(int by) { gpTeam = (gpTeam + by + 5) % 5; ShowGarage(false); }

        void ShowGarage(bool snap)
        {
            var t = F1Teams.All[gpTeam]; var e = gpTiers[gpTier]; bool open = GpOpen(gpTier);
            for (int i = 0; i < gpPips.Length; i++) gpPips[i].rectTransform.localScale = Vector3.one * (i == gpTier ? 1.3f : 0.9f);
            for (int i = 0; i < 3; i++) gpTires[i].rectTransform.localScale = Vector3.one * (i == gpTire ? 1.18f : 0.86f);
            for (int i = 0; i < 3; i++) gpTires[i].color = i == gpTire ? Shapes.Hex("#30343F") : Shapes.Hex("#121316");
            gpName.text = t.Name.ToUpperInvariant();
            gpName.color = Color.Lerp(Shapes.Hex(t.Paint), Color.white, 0.55f);
            gpStake = !open || GpRacedToday(gpTier) ? 0 : e.Entry;
            gpSub.text = e.Name + (gpTier == 0 ? Save.f1Best > 0 ? "   ·   BEST " + LapText(Save.f1Best) : "" : "   ·   " + e.Laps + " LAPS" + (e.MustStop ? "   ·   PIT STOP REQUIRED" : ""));
            gpMoney.text = !open ? (gpTier == 1 ? "LICENCE FIRST" : "PODIUM IN THE " + gpTiers[gpTier - 1].Name) : gpTier == 0 ? (Save.f1Licence ? "FREE LAPS" : "BEAT " + LapText(LicenceLap)) : gpStake == 0 ? "FOR FUN" : "WIN $" + (e.Pays[0] + (gpTier == 3 && !Save.f1Champion ? FinalBonus : 0)).ToString("N0") + "   ·   ENTRY $" + e.Entry.ToString("N0");
            gpMoney.color = open ? Hud.Gold : Hud.Coral;
            gpArcs[0].fillAmount = Mathf.InverseLerp(0.97f, 1.025f, t.Power); gpArcs[1].fillAmount = Mathf.InverseLerp(0.975f, 1.022f, t.Grip); gpArcs[2].fillAmount = Mathf.InverseLerp(0.75f, 1.36f, t.Calm);
            gpGo.color = open ? Hud.Mint : new Color(0.16f, 0.18f, 0.25f, 0.9f);
            gpGoIcon.sprite = Icons.Get(open ? "flag" : "lock"); gpGoIcon.color = open ? Hud.Ink : Color.white;
            Band(gpCars[gpTeam * 2], gpTire);
            gpOrbit = 0;
            if (snap) GarageCamera(true);
        }

        void GarageCamera(bool snap)
        {
            var c = gpCars[gpTeam * 2].C.transform;
            gpOrbit += Time.unscaledDeltaTime * 6;
            float yaw = 32 + Mathf.Sin(gpOrbit * 0.06f) * 12;
            var look = c.position + new Vector3(0, 0.5f, 0.2f);
            var eye = c.position + Quaternion.Euler(0, yaw, 0) * new Vector3(0, 1.55f, 7.4f);
            float k = snap ? 1 : 1 - Mathf.Exp(-Time.unscaledDeltaTime * 7);
            gpEye = Vector3.Lerp(gpEye, eye, k); gpLook = Vector3.Lerp(gpLook, look, k);
            Rig.Cam.nearClipPlane = 0.2f; Rig.Cam.fieldOfView = 44;
            Rig.Cam.transform.SetPositionAndRotation(gpEye, Quaternion.LookRotation(gpLook - gpEye));
        }

        void GarageSwipe()
        {
            float x = Input.touchCount > 0 ? Input.GetTouch(0).position.x : Input.mousePosition.x;
            bool held = Input.touchCount > 0 || Input.GetMouseButton(0);
            if (!held) { gpSwipe = float.NaN; return; }
            if (float.IsNaN(gpSwipe)) { gpSwipe = x; return; }
            float moved = (x - gpSwipe) / Screen.width;
            if (Mathf.Abs(moved) > 0.12f) { GpFlip(moved < 0 ? 1 : -1); Sfx("ui_click_002", 0.4f); gpSwipe = float.PositiveInfinity; }
        }

        static string LapText(float t) => t <= 0 ? "-" : (int)(t / 60) + ":" + (t % 60).ToString("00.000");

        void GpEnter()
        {
            if (!GpOpen(gpTier)) { Toast(gpTier == 1 ? "Set a licence lap first." : "Finish on the podium in the " + gpTiers[gpTier - 1].Name + " first.", true); return; }
            gpStake = GpRacedToday(gpTier) ? 0 : gpTiers[gpTier].Entry;
            if (gpStake > 0 && !CanBuy(Save, gpStake)) { Toast("The entry is $" + gpStake.ToString("N0") + ".", true); return; }
            Save.f1Team = gpTeam;
            GpLap();
        }

        // ---------- Getting out on track ----------

        void NewSim()
        {
            var t = F1Teams.All[gpTeam];
            sim1 = new FormulaSim { Kind = gpTire, TeamPower = t.Power, TeamGrip = t.Grip, TeamCalm = t.Calm };
            mine1 = gpCars[gpTeam * 2];
            gpWarnings = 0; gpOff = gpLapBad = gpJumped = gpFirst = gpChampion = gpRecord = false; gpStuck = gpBad = gpBrake = gpShake = 0; gpLapSeen = -1; gpPlaceSeen = 0; gpClock = 0;
        }

        string MyCode() { string n = (Save.name ?? "").ToUpperInvariant().Replace(" ", ""); return n.Length >= 3 ? n.Substring(0, 3) : "YOU"; }

        /// A flying lap on your own: the licence test, or qualifying for the race.
        void GpLap()
        {
            GpClean();
            foreach (var g in gpCars) ParkGpCar(g);
            NewSim();
            race1 = new FormulaRace(99, 1);
            race1.Add(MyCode(), gpTeam, false, 0, 1, 0, gpTire, true);
            race1.Sim = sim1; race1.Clock = 0;
            sim1.Place(Circuit.Length - 190, 0, 55);
            race1.Me.S = sim1.S; race1.Me.Off = 0; race1.Me.V = 55; race1.Me.Yaw = sim1.Heading;
            gp = GpPhase.Lap;
            Dash.Show(true); Dash.Formula(true);
            BuildGpHud();
            GpCamera(true);
            Say1(gpTier == 0 ? (Save.f1Licence ? "FREE LAPS" : "BEAT " + LapText(LicenceLap)) : "QUALIFYING  ·  ONE LAP");
        }

        /// Everyone on the grid. place: 0 is pole.
        void GpGrid(int place)
        {
            GpClean();
            NewSim();
            var e = gpTiers[gpTier];
            gpStake = GpRacedToday(gpTier) ? 0 : e.Entry;
            gpPaid = gpStake > 0;
            if (gpPaid)
            {
                if (!CanBuy(Save, gpStake)) { Toast("The entry is $" + gpStake.ToString("N0") + ".", true); OpenGarages(); return; }
                Spend(gpStake, "Race entry");
                if (Save.f1Day != Save.day) { Save.f1Day = Save.day; Save.f1Raced = 0; }
                Save.f1Raced |= GpBit(gpTier);
            }
            race1 = new FormulaRace(e.Laps, Random.Range(1, 99999)) { MustStop = e.MustStop };
            var field = GpField();
            int put = 0;
            for (int slot = 0; slot < 10; slot++)
            {
                if (slot == place) { race1.Add(MyCode(), gpTeam, false, slot, 1, 0, gpTire, true); continue; }
                var (team, second, pace) = field[put++];
                int kind = e.MustStop ? Random.Range(0, 3) : e.Laps <= 3 ? Random.Range(0, 2) : 1;
                race1.Add(F1Teams.All[team].Codes[second ? 1 : 0], team, second, slot, pace, Random.Range(0.16f, 0.42f), kind, false);
            }
            race1.Sim = sim1;
            sim1.Place(race1.Me.S, race1.Me.Off, 0);
            race1.PitKind = gpTire == 1 ? 0 : 1;
            gpHold = 5 * 0.9f + Random.Range(0.7f, 1.9f);
            race1.Clock = -gpHold - 1.2f;
            gp = GpPhase.Grid;
            Dash.Show(true); Dash.Formula(true);
            BuildGpHud();
            GpCamera(true);
        }

        List<(int team, bool second, float pace)> gpField;
        /// Who's quick this weekend: strong teams tend to be, but the order changes. Fastest first.
        List<(int team, bool second, float pace)> GpField()
        {
            if (gpField != null) return gpField;
            var e = gpTiers[gpTier];
            var all = new List<(int team, bool second, float rank)>();
            for (int i = 0; i < 10; i++) if (i != gpTeam * 2) all.Add((i / 2, i % 2 == 1, F1Teams.All[i / 2].Power + F1Teams.All[i / 2].Grip + Random.Range(-0.025f, 0.025f)));
            all.Sort((a, b) => b.rank.CompareTo(a.rank));
            gpField = new List<(int, bool, float)>();
            for (int i = 0; i < 9; i++) gpField.Add((all[i].team, all[i].second, Mathf.Lerp(e.Fast, e.Slow, i / 8f)));
            return gpField;
        }

        int QualiPlace(float lap)
        {
            if (lap <= 0) return 9;
            int place = 0;
            foreach (var f in GpField()) if (FormulaRace.LapAt(f.pace) + 0.6f < lap) place++;
            return place;
        }

        // ---------- Racing ----------

        void GpFrame()
        {
            if (!InCar || MyCar == null) { GpQuit(); return; }
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            gpClock += dt;
            if (gp == GpPhase.Pick) { GarageSwipe(); if (!gpNoCam) GarageCamera(false); return; }
            if (gp == GpPhase.Results) { if (!gpNoCam) PodiumCamera(); return; }
            float g = Dash.Gas, b = Dash.Brake, s = Dash.ShotGas >= 0 ? gpShotSteer : TipsySteer(Dash.Steer); bool boost = Dash.Drift;
            if (gpAuto > 0 && sim1 != null) sim1.Auto(gpAuto, out g, out b, out s, race1.WantPit && sim1.S > Circuit.Length - 330 ? -6.3f - Circuit.At(Circuit.Line, sim1.S + 10) : 0);
            // The brake builds up over a moment, so a stab is not a stamp.
            gpBrake = Mathf.MoveTowards(gpBrake, b, dt * (b > gpBrake ? 6 : 14));
            if (gp == GpPhase.Done) { sim1.Auto(0.62f, out g, out gpBrake, out s); boost = false; }
            if (gp == GpPhase.Grid) GpLights(ref g);
            float before = race1.Clock;
            race1.Tick(dt, g, gpBrake, s, boost);
            if (before < 0 && race1.Clock >= 0) { gp = GpPhase.Race; Town.SetStartLights(0); Flash1("GO", Hud.Mint); Sfx("ui_confirmation_002", 0.9f); }
            PlaceGpCars(g);
            GpRules(dt, g);
            if (!gpNoCam) GpCamera(false);
            GpHud(dt);
            if (gp == GpPhase.Done && gpClock > 4.5f) GpResults();
        }

        void GpLights(ref float g)
        {
            float t = race1.Clock + gpHold;                 // seconds since the first pair could light
            int lit = Mathf.Clamp(Mathf.CeilToInt(t / 0.9f), 0, 5);
            if (lit > gpLapSeen && lit > 0) { gpLapSeen = lit; Sfx("ui_pluck_001", 0.8f); }
            Town.SetStartLights(lit);
            Say1(lit == 5 ? "" : g > 0.1f ? "LET OFF THE GAS" : "GO WHEN THE LIGHTS GO OUT");
            if (lit == 5 && t > 5 * 0.9f && g > 0.35f && !gpJumped) { gpJumped = true; race1.Me.Penalty += 5; Flash1("JUMP START  +5s", Hud.Coral); Sfx("ui_error_004", 0.7f); }
            g = 0;
        }

        void PlaceGpCars(float gas)
        {
            // Hear the two closest rivals.
            float n1 = 999, n2 = 999; FormulaRace.Runner r1 = null, r2 = null;
            foreach (var r in race1.Cars)
            {
                if (r.Me) continue;
                float d = Mathf.Abs(Circuit.Ahead(race1.Me.S, r.S));
                if (d < n1) { n2 = n1; r2 = r1; n1 = d; r1 = r; } else if (d < n2) { n2 = d; r2 = r; }
            }
            foreach (var r in race1.Cars)
            {
                var g = r.Me ? mine1 : Seat(r);
                if (g == null) continue;
                var p = r.Me && !r.Pitting ? new Vector3(sim1.P.x, 0, sim1.P.y) : Circuit.P3(r.S, r.Off);
                if (r.Me && gpShake > 0.01f) p.y += Random.value * 0.02f * gpShake;
                g.C.AiGas = r.Me ? gas : r.Braking || r.V < 1 ? 0 : 0.85f;
                g.C.Heard = r.Me ? 1 : r == r1 ? Mathf.Clamp01(1 - n1 / 55) * 0.55f : r == r2 ? Mathf.Clamp01(1 - n2 / 55) * 0.4f : 0;
                g.C.Burning = r.Me && !r.Pitting && (sim1.Slide > 0.55f || sim1.Spin > 0) && r.V > 4;
                g.C.Drive(p, Quaternion.Euler(0, r.Yaw + (r.Me ? sim1.Slip * 0.7f + (sim1.Spin > 0 ? (1.9f - sim1.Spin) * 190 : 0) : 0), 0), r.V, r.Braking);
                Flap(g, r.Me ? sim1.DrsOpen : r.Drs && !r.Braking);
                Band(g, r.Kind);
            }
        }

        GpCar Seat(FormulaRace.Runner r)
        {
            var codes = F1Teams.All[r.Team].Codes;
            return gpCars[r.Team * 2 + (r.Code == codes[1] ? 1 : 0)];
        }

        /// Track limits, getting stuck, laps and the flag.
        void GpRules(float dt, float gas)
        {
            var me = race1.Me;
            gpShake = Mathf.MoveTowards(gpShake, sim1.Rumble || sim1.OnGrass > 0.2f ? 1 : 0, dt * 8);
            if (sim1.Hit > 2) { Sfx("impactPlate_light_000", Mathf.Clamp01(sim1.Hit / 12)); Sfx("impactTin_medium_001", Mathf.Clamp01(sim1.Hit / 16)); if (sim1.Hit > 6) { Buzz(); gpShake = 3; } }
            sim1.Hit = 0;
            if (race1.Contact > 2.5f) { Sfx("impactPlate_light_000", Mathf.Clamp01(race1.Contact / 9)); if (race1.Contact > 5) Buzz(); }
            race1.Contact = 0;
            if (gp != GpPhase.Lap && gp != GpPhase.Race) return;

            // All four wheels off is a track-limits strike; the lap doesn't count when you're alone out there.
            bool off = !me.Pitting && sim1.OnGrass > 0.95f;
            if (off && !gpOff)
            {
                if (gp == GpPhase.Lap) { if (me.Lap >= 0 && !gpLapBad) { gpLapBad = true; Flash1("LAP DELETED", Hud.Coral); Sfx("ui_error_004", 0.6f); } }
                else if (sim1.V > 14)
                {
                    gpWarnings++;
                    if (gpWarnings > 3) { me.Penalty += 5; Flash1("TRACK LIMITS  +5s", Hud.Coral); Sfx("ui_error_004", 0.7f); }
                    else Flash1("TRACK LIMITS " + gpWarnings + "/3", Hud.Gold);
                }
            }
            gpOff = off;

            // Beached, or facing the wrong way: the marshals put you back.
            float turned = Mathf.Abs(Mathf.DeltaAngle(sim1.Heading, Circuit.Yaw(sim1.S)));
            gpStuck = !me.Pitting && sim1.Spin <= 0 && gas > 0.3f && sim1.V < 5 && (gp == GpPhase.Lap || race1.Clock > 4) ? gpStuck + dt : 0;
            gpBad = !me.Pitting && turned > 105 && sim1.Spin <= 0 ? gpBad + dt : 0;
            if (gpStuck > 2.6f || gpBad > 1.3f)
            {
                sim1.Place(sim1.S, Mathf.Clamp(Circuit.At(Circuit.Line, sim1.S), -4, 4), 14);
                gpStuck = gpBad = 0; Flash1("MARSHALS", Hud.Gold);
            }

            int lap = me.Lap;
            if (lap != gpLapSeen)
            {
                if (gp == GpPhase.Lap && lap >= 1 && lap > gpLapSeen)
                {
                    bool bad = gpLapBad; gpLapBad = false;
                    if (!bad && (Save.f1Best <= 0 || me.Last < Save.f1Best)) { Save.f1Best = me.Last; gpRecord = true; }
                    if (gpTier == 0)
                    {
                        if (bad) Flash1("LAP DELETED", Hud.Coral);
                        else if (!Save.f1Licence && me.Last <= LicenceLap) { Save.f1Licence = true; gpFirst = true; gpPlace = 0; gpPay = 0; gp = GpPhase.Done; gpClock = 0; Flash1("LICENCE EARNED", Hud.Mint); Sfx("jingle_skill", 0.8f); GainXp(Skill.Driving, 60); }
                        else { Flash1(LapText(me.Last), me.Last <= LicenceLap ? Hud.Mint : Hud.Coral); Sfx("ui_select_003", 0.6f); }
                    }
                    else if (!bad) { int p = QualiPlace(me.Last); Sfx("ui_confirmation_002", 0.7f); GpGrid(p); Flash1(LapText(me.Last) + "   P" + (p + 1), p == 0 ? Hud.Mint : Hud.Gold); return; }
                    else Say1("QUALIFYING  ·  ONE LAP");
                }
                else if (gp == GpPhase.Lap && lap == 0) Say1("");
                if (gp == GpPhase.Race && lap >= 1)
                {
                    if (me.Best > 0 && (Save.f1Best <= 0 || me.Best < Save.f1Best)) { Save.f1Best = me.Best; gpRecord = true; }
                    if (me.Done < 0) { if (lap == race1.Laps - 1) Flash1("FINAL LAP", Color.white); else Flash1(LapText(me.Last), Color.white); }
                }
                gpLapSeen = lap;
            }
            if (gp == GpPhase.Race && me.Done >= 0) GpFlag();
        }

        void GpFlag()
        {
            race1.RunHome();
            gp = GpPhase.Done; gpClock = 0;
            var e = gpTiers[gpTier];
            gpPlace = race1.Place(race1.Me) - 1;
            Save.f1Races++;
            GainXp(Skill.Driving, 40);
            gpPay = gpPaid && gpPlace < e.Pays.Length ? e.Pays[gpPlace] : 0;
            if (gpPlace < 3) { gpFirst = (Save.f1Podium & GpBit(gpTier)) == 0; Save.f1Podium |= GpBit(gpTier); }
            if (gpPlace == 0)
            {
                Save.f1Wins++; Save.f1Won |= GpBit(gpTier);
                if (gpTier == 3 && !Save.f1Champion) { Save.f1Champion = true; gpChampion = true; gpPay += FinalBonus; }
            }
            if (gpPay > 0) { Save.money += gpPay; Sfx("jingle_money", 0.6f); }
            gpPaid = false;
            Flash1(gpPlace == 0 ? (gpChampion ? "WORLD CHAMPION" : "WINNER") : "P" + (gpPlace + 1), gpPlace < 3 ? Hud.Mint : Color.white);
            Sfx(gpPlace < 3 ? "jingle_skill" : "ui_close_002", 0.8f);
        }

        /// Behind the car, swinging round with it and pulling back with speed; or the camera over the driver's head.
        float gpYaw, gpFov = 62;
        void GpCamera(bool snap)
        {
            var t = mine1.C.transform; float v = race1.Me.V, dt = Time.deltaTime;
            float head = race1.Me.Pitting ? race1.Me.Yaw : sim1.Spin > 0 ? gpYaw : sim1.Heading;
            if (snap) { gpYaw = head = Circuit.Yaw(race1.Me.S); mine1.C.Drive(Circuit.P3(race1.Me.S, race1.Me.Off), Quaternion.Euler(0, head, 0), v, false); }
            gpYaw = snap ? head : Mathf.LerpAngle(gpYaw, head, 1 - Mathf.Exp(-dt * (gpTcam ? 16 : 8)));
            var q = Quaternion.Euler(0, gpYaw, 0);
            var jolt = gpShake > 0.01f ? new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 1f), 0) * 0.012f * gpShake : Vector3.zero;
            float far = Mathf.Clamp01(v / 85);
            Vector3 eye, look;
            if (gpTcam) { eye = t.position + q * new Vector3(0, 1.18f, -0.55f) + jolt; look = t.position + q * new Vector3(0, 0.55f, 14); }
            else { eye = t.position + q * new Vector3(0, Mathf.Lerp(2.15f, 2.0f, far), -Mathf.Lerp(6.2f, 7.4f, far)) + jolt; look = t.position + q * new Vector3(0, 0.75f, 9); }
            gpFov = Mathf.Lerp(snap ? 62 : gpFov, (gpTcam ? 74 : 60) + far * 17 + (sim1.Boosting ? 4 : 0), snap ? 1 : 1 - Mathf.Exp(-dt * 4));
            Rig.Cam.nearClipPlane = 0.12f; Rig.Cam.fieldOfView = gpFov;
            Rig.Cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(look - eye));
        }

        // ---------- What you see while racing ----------

        Text gpSay, gpBig, gpLapLabel, gpTimeLabel, gpPosLabel; Image gpWear, gpBatt, gpWing, gpDrs, gpArrow, gpPit, gpPitRing, gpPitIcon; Image[] gpTurnBars; GameObject gpWingHolder;
        class TowerRow { public RectTransform Box; public Image Back, Chip, Tire; public Text Pos, Code, Gap; }
        TowerRow[] gpRows; RectTransform[] gpDots; Transform gpChevrons; readonly List<Renderer> gpChevs = new List<Renderer>();

        void Say1(string t) { if (gpSay != null && gpSay.text != t) gpSay.text = t; }
        void Flash1(string t, Color c) { if (gpBig == null) return; gpBig.text = t; gpBig.color = c; }

        void BuildGpHud()
        {
            gpUi = Ui.Rect("Formula", Hud.Safe); Ui.Stretch(gpUi);
            var top = new Vector2(0.5f, 1); var mid = new Vector2(0.5f, 0.5f);
            bool field = race1.Cars.Count > 1;
            // Lap, time and place, top center.
            var card = Hud.Card("Lap", gpUi, Hud.Glass); card.raycastTarget = false;
            Ui.Place(card.rectTransform, top, top, new Vector2(0, -18), new Vector2(field ? 430 : 330, 82));
            gpPosLabel = Lit(card.transform, "", 58, Color.white, new Vector2(0, 0.5f), new Vector2(18, 0), new Vector2(120, 70)); gpPosLabel.fontStyle = FontStyle.Italic; gpPosLabel.gameObject.SetActive(field);
            gpLapLabel = Lit(card.transform, "", 24, new Color(1, 1, 1, 0.75f), new Vector2(1, 1), new Vector2(-22, -10), new Vector2(270, 28), TextAnchor.MiddleRight);
            gpTimeLabel = Lit(card.transform, "", 36, Color.white, new Vector2(1, 0), new Vector2(-22, 8), new Vector2(270, 42), TextAnchor.MiddleRight);
            gpSay = Lit(gpUi, "", 38, Color.white, top, new Vector2(0, -196), new Vector2(1000, 52));
            gpBig = Lit(gpUi, "", 96, new Color(1, 1, 1, 0), top, new Vector2(0, -236), new Vector2(1300, 120)); gpBig.fontStyle = FontStyle.Italic;
            // The next corner: which way, and bars that fill up to the braking point.
            var turn = Ui.Rect("Corner", gpUi); Ui.Place(turn, top, top, new Vector2(0, -112), new Vector2(360, 76));
            gpArrow = new GameObject("Arrow", typeof(RectTransform)).AddComponent<Image>(); gpArrow.transform.SetParent(turn, false); gpArrow.sprite = Icons.Get("play1"); gpArrow.raycastTarget = false;
            Ui.Place(gpArrow.rectTransform, mid, mid, Vector2.zero, Vector2.one * 58); gpArrow.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(2, -3);
            gpTurnBars = new Image[6];
            for (int i = 0; i < 6; i++)
            {
                int s = i < 3 ? -1 : 1; var bar = Ui.Panel("Bar", turn, Color.white, false, 4f); bar.raycastTarget = false; gpTurnBars[i] = bar;
                Ui.Place(bar.rectTransform, mid, mid, new Vector2(s * (54 + (i % 3) * 36), 0), new Vector2(28, 16));
            }
            // Tires, battery, wing, beside the dial.
            var b0 = new Vector2(0.5f, 0);
            gpWear = Gauge(gpUi, Color.white, b0, new Vector2(-222, 74), 104, "tire");
            gpBatt = Gauge(gpUi, Shapes.Hex("#5AB8FF"), b0, new Vector2(-222, 188), 104, "bolt");
            gpWingHolder = new GameObject("Wing", typeof(RectTransform)); gpWingHolder.transform.SetParent(gpUi, false); Ui.Stretch((RectTransform)gpWingHolder.transform);
            gpWing = Gauge(gpWingHolder.transform, Hud.Coral, b0, new Vector2(-222, 296), 92, "crosshair"); gpWingHolder.SetActive(false);
            var drs = Ui.Panel("DRS", gpUi, new Color(0.05f, 0.06f, 0.1f, 0.62f), false, 2f); drs.raycastTarget = false; gpDrs = drs;
            Ui.Place(drs.rectTransform, b0, mid, new Vector2(-400, 268), new Vector2(116, 44));
            Lit(drs.transform, "DRS", 26, Color.white, mid, Vector2.zero, new Vector2(110, 40));
            // Pit call, camera and out, over the pedals.
            Round(gpUi, "tire", Shapes.Hex("#121316"), new Color(1, 1, 1, 0.55f), 92, PitCall, out gpPit);
            Ui.Place(gpPit.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-34, 296), Vector2.one * 92);
            gpPitIcon = gpPit.transform.Find("Icon").GetComponent<Image>(); gpPitIcon.rectTransform.sizeDelta = Vector2.one * 50;
            gpPitRing = new GameObject("Compound", typeof(RectTransform)).AddComponent<Image>(); gpPitRing.transform.SetParent(gpPit.transform, false); gpPitRing.sprite = Icons.Ring(0.1f); gpPitRing.raycastTarget = false; Ui.Stretch(gpPitRing.rectTransform, 8, 8, 8, 8);
            gpPit.gameObject.SetActive(field);
            Round(gpUi, "car", Hud.Glass, Color.white, 80, () => { gpTcam = !gpTcam; }, out var cam);
            Ui.Place(cam.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(field ? -140 : -34, 300), Vector2.one * 80);
            Round(gpUi, gp == GpPhase.Lap && gpTier > 0 ? "flag" : "close", Hud.Glass, Color.white, 80, () => { if (gp == GpPhase.Lap && gpTier > 0) GpGrid(9); else OpenGarages(); }, out var leave);
            Ui.Place(leave.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(field ? -234 : -128, 300), Vector2.one * 80);
            // The timing tower.
            gpRows = null;
            if (field)
            {
                gpRows = new TowerRow[10];
                for (int i = 0; i < 10; i++)
                {
                    var bg = Ui.Panel("Row", gpUi, new Color(0.04f, 0.05f, 0.08f, 0.72f), false, 5f); bg.raycastTarget = false;
                    Ui.Place(bg.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -152 - i * 35), new Vector2(250, 33));
                    var chip = Ui.Panel("Team", bg.transform, Color.white, false, 5f); chip.raycastTarget = false; Ui.Place(chip.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(40, 0), new Vector2(8, 24));
                    var tire = new GameObject("Tire", typeof(RectTransform)).AddComponent<Image>(); tire.transform.SetParent(bg.transform, false); tire.sprite = Icons.Ring(0.2f); tire.raycastTarget = false; Ui.Place(tire.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-8, 0), new Vector2(22, 22));
                    gpRows[i] = new TowerRow { Box = bg.rectTransform, Back = bg, Chip = chip, Tire = tire, Pos = Lit(bg.transform, (i + 1).ToString(), 21, Color.white, new Vector2(0, 0.5f), new Vector2(4, 0), new Vector2(34, 30)), Code = Lit(bg.transform, "", 22, Color.white, new Vector2(0, 0.5f), new Vector2(58, 0), new Vector2(70, 30), TextAnchor.MiddleLeft), Gap = Lit(bg.transform, "", 19, new Color(1, 1, 1, 0.85f), new Vector2(1, 0.5f), new Vector2(-38, 0), new Vector2(100, 30), TextAnchor.MiddleRight) };
                }
            }
            // The lap from above, where the minimap was.
            var map = Ui.Panel("Track map", gpUi, new Color(0.04f, 0.05f, 0.08f, 0.6f), false, 1.6f); map.raycastTarget = false;
            Ui.Place(map.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-30, -152), new Vector2(222, 246));
            Vector2 M(Vector2 p) => (p - Circuit.Area.center - new Vector2(0, 45)) * 0.31f;
            for (int i = 0; i < Circuit.N; i += 8)
            {
                Vector2 a = M(Circuit.C[i]), b = M(Circuit.C[(i + 8) % Circuit.N]); var d = b - a;
                var seg = Ui.Panel("Seg", map.transform, Circuit.InDrs(i * Circuit.Step) ? Shapes.Hex("#46E08A") : new Color(1, 1, 1, 0.9f)); seg.sprite = null; seg.raycastTarget = false;
                Ui.Place(seg.rectTransform, mid, mid, (a + b) / 2, new Vector2(d.magnitude + 2, 5)); seg.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            }
            var line = Ui.Panel("Line", map.transform, Hud.Coral); line.sprite = null; line.raycastTarget = false; Ui.Place(line.rectTransform, mid, mid, M(Circuit.C[0]), new Vector2(4, 16));
            gpDots = new RectTransform[race1.Cars.Count];
            for (int i = 0; i < gpDots.Length; i++)
            {
                var r = race1.Cars[i];
                var dot = Ui.Panel("Dot", map.transform, r.Me ? Color.white : Color.black, true); dot.type = Image.Type.Simple; dot.raycastTarget = false;
                Ui.Place(dot.rectTransform, mid, mid, Vector2.zero, Vector2.one * (r.Me ? 21 : 16));
                var fill = Ui.Panel("Fill", dot.transform, Shapes.Hex(F1Teams.All[r.Team].Paint), true); fill.type = Image.Type.Simple; fill.raycastTarget = false; Ui.Stretch(fill.rectTransform, 3, 3, 3, 3);
                gpDots[i] = dot.rectTransform;
            }
            for (int i = 0; i < gpDots.Length; i++) if (race1.Cars[i].Me) gpDots[i].SetAsLastSibling();
            BuildChevrons();
            gpTower = 0;
        }

        /// In the first two events, arrows on the road show the line: green go, red brake.
        void BuildChevrons()
        {
            gpChevs.Clear();
            if (gpChevrons != null) Destroy(gpChevrons.gameObject);
            gpChevrons = null;
            if (!gpTiers[gpTier].Line) return;
            gpChevrons = new GameObject("Racing line").transform; gpChevrons.SetParent(gpRoot, false);
            var mesh = new Mesh();
            mesh.SetVertices(new[] { new Vector3(-0.55f, 0, -0.7f), new Vector3(0, 0, 0.1f), new Vector3(0, 0, 0.75f), new Vector3(-0.55f, 0, -0.05f), new Vector3(0.55f, 0, -0.7f), new Vector3(0.55f, 0, -0.05f) });
            mesh.SetTriangles(new[] { 0, 3, 2, 0, 2, 1, 1, 2, 5, 1, 5, 4 }, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            for (int i = 0; i < 26; i++)
            {
                var g = new GameObject("Arrow"); g.transform.SetParent(gpChevrons, false);
                g.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = g.AddComponent<MeshRenderer>(); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
                gpChevs.Add(r);
            }
        }

        void Chevrons()
        {
            if (gpChevrons == null) return;
            const float Gap = 6; float v = sim1.V;
            float first = Mathf.Ceil((sim1.S + 7) / Gap) * Gap;
            for (int i = 0; i < gpChevs.Count; i++)
            {
                float s = first + i * Gap, d = Circuit.Wrap(s - sim1.S);
                // Too fast to make that speed by there, even braking hard from here?
                float pace = Circuit.At(Circuit.Pace, s) * 0.93f, can = Mathf.Sqrt(Mathf.Max(0, v * v - 2 * FormulaSim.Stop(v) * 0.72f * d));
                gpChevs[i].sharedMaterial = can > pace + 1 ? ChevRed : v > pace ? ChevGold : ChevGreen;
                gpChevs[i].transform.SetPositionAndRotation(Circuit.P3(s, Circuit.At(Circuit.Line, s), 0.055f), Quaternion.Euler(0, Circuit.Yaw(s), 0));
            }
        }
        static Material ChevRed => Shapes.Glow(Shapes.Hex("#FF3B30"));
        static Material ChevGold => Shapes.Glow(Shapes.Hex("#FFC22E"));
        static Material ChevGreen => Shapes.Glow(Shapes.Hex("#39E07A"));

        /// Tap the tire to call a stop and go through the kinds; past the last one calls it off.
        void PitCall()
        {
            if (race1 == null || gp != GpPhase.Race || race1.Me.Pitting) return;
            if (!race1.WantPit) { race1.WantPit = true; race1.PitKind = sim1.Kind == 0 ? 1 : 0; }
            else
            {
                int next = race1.PitKind + 1;
                if (next > 2) { race1.WantPit = false; } else race1.PitKind = next;
            }
        }

        void GpHud(float dt)
        {
            if (gpUi == null || race1 == null) return;
            var me = race1.Me;
            gpBig.color = new Color(gpBig.color.r, gpBig.color.g, gpBig.color.b, Mathf.MoveTowards(gpBig.color.a, 0, dt * 0.45f));
            int place = race1.Place(me);
            gpPosLabel.text = "P" + place;
            if (gp == GpPhase.Race && gpPlaceSeen > 0 && place < gpPlaceSeen && race1.Clock > 3) { gpPosLabel.rectTransform.localScale = Vector3.one * 1.5f; Sfx("ui_select_003", 0.35f); }
            gpPosLabel.rectTransform.localScale = Vector3.Lerp(gpPosLabel.rectTransform.localScale, Vector3.one, dt * 6); gpPlaceSeen = place;
            gpLapLabel.text = gp == GpPhase.Lap ? (gpTier == 0 && !Save.f1Licence ? "TARGET " + LapText(LicenceLap) : Save.f1Best > 0 ? "BEST " + LapText(Save.f1Best) : "") : "LAP " + Mathf.Clamp(me.Lap + 1, 1, race1.Laps) + " / " + race1.Laps;
            gpTimeLabel.text = me.Lap < 0 ? "0:00.000" : LapText(me.Done >= 0 ? me.Last : race1.Clock - me.LapStart);
            gpTimeLabel.color = gpLapBad ? Hud.Coral : Color.white;

            var bend = Circuit.NextBend(sim1.S, out float toBrake);
            bool show = bend != null && !me.Pitting && gp != GpPhase.Grid && gp != GpPhase.Done;
            gpArrow.transform.parent.gameObject.SetActive(show);
            if (show)
            {
                float now = toBrake - sim1.V * 0.25f; bool tight = bend.Speed < sim1.V - 3;
                int full = !tight ? 0 : now < 0 ? 3 : now < 40 ? 2 : now < 90 ? 1 : 0;
                var hue = full == 3 ? Shapes.Hex("#FF3B30") : full > 0 ? Hud.Gold : Color.white;
                gpArrow.color = hue; gpArrow.rectTransform.localRotation = Quaternion.Euler(0, 0, (bend.Left ? 180 : 0) + (bend.Speed < 30 ? 0 : bend.Left ? -35 : 35));
                for (int i = 0; i < 6; i++) gpTurnBars[i].color = 2 - i % 3 < full ? hue : new Color(1, 1, 1, 0.2f);
            }
            gpWear.fillAmount = Mathf.Clamp01(1 - sim1.Wear); gpWear.color = sim1.Wear > 0.8f && Mathf.Repeat(Time.time, 0.6f) < 0.3f ? Hud.Coral : Shapes.Hex(FormulaSim.Tires[sim1.Kind].Color);
            gpBatt.fillAmount = sim1.Battery; gpBatt.color = sim1.Boosting ? Color.white : Shapes.Hex("#5AB8FF");
            gpWingHolder.SetActive(sim1.Damage > 0.04f); gpWing.fillAmount = sim1.Damage;
            gpDrs.color = sim1.DrsOpen ? Shapes.Hex("#1FC463") : me.Drs || Circuit.InDrs(sim1.S) && race1.CanDrs() ? Shapes.Hex("#2C6B48") : new Color(0.05f, 0.06f, 0.1f, 0.62f);
            bool want = race1.WantPit; var tint = want ? Shapes.Hex(FormulaSim.Tires[race1.PitKind].Color) : new Color(1, 1, 1, 0.35f);
            gpPitRing.color = tint; gpPitIcon.color = tint;
            gpPit.rectTransform.localScale = Vector3.one * (want ? 1.08f + Mathf.Sin(Time.time * 6) * 0.05f : 1);
            if (gp == GpPhase.Race)
            {
                bool due = race1.MustStop && (me.Used & (me.Used - 1)) == 0;
                bool coming = want && sim1.S > Circuit.Length - 420;
                Say1(me.Pitting ? (me.BoxLeft > 0 ? me.BoxLeft.ToString("0.0") : "PIT LANE") : coming ? "KEEP RIGHT FOR THE PITS" : due && me.Lap >= race1.Laps - 2 && !want ? "YOU STILL HAVE TO PIT" : sim1.Wear > 0.92f && !want ? "TIRES ARE GONE" : "");
            }
            else if (gp == GpPhase.Done) Say1("");
            Chevrons();

            Vector2 M(Vector2 p) => (p - Circuit.Area.center - new Vector2(0, 45)) * 0.31f;
            for (int i = 0; i < gpDots.Length; i++) { var r = race1.Cars[i]; gpDots[i].anchoredPosition = M(Circuit.Point(r.S, r.Off)); }
            Dash.Refresh(mine1.C, "", mine1.C.transform.position, mine1.C.transform.eulerAngles.y);

            gpTower -= dt;
            if (gpRows == null || gpTower > 0) return;
            gpTower = 0.25f;
            for (int i = 0; i < 10; i++)
            {
                var r = race1.Order[i]; var w = gpRows[i];
                w.Chip.color = Shapes.Hex(F1Teams.All[r.Team].Paint); w.Code.text = r.Code; w.Tire.color = Shapes.Hex(FormulaSim.Tires[r.Kind].Color);
                w.Back.color = r.Me ? new Color(0.92f, 0.94f, 0.98f, 0.95f) : new Color(0.04f, 0.05f, 0.08f, 0.72f);
                w.Pos.color = w.Code.color = r.Me ? Hud.Ink : Color.white; w.Gap.color = r.Me ? Hud.Ink : new Color(1, 1, 1, 0.85f);
                foreach (var t in new[] { w.Pos, w.Code, w.Gap }) t.GetComponent<Shadow>().enabled = !r.Me;
                w.Gap.text = r.Pitting ? "PIT" : i == 0 ? "" : "+" + race1.Gap(race1.Order[i - 1], r).ToString("0.0");
            }
        }

        // ---------- The podium ----------

        readonly List<Avatar> gpPeople = new List<Avatar>();
        ParticleSystem gpConfetti;

        void GpResults()
        {
            bool licence = gpTier == 0, podium = licence || gpPlace < 3;
            var order = race1 != null ? new List<FormulaRace.Runner>(race1.Order) : new List<FormulaRace.Runner>();
            float best = race1.Me.Best, last = race1.Me.Last;
            GpClean();
            gp = GpPhase.Results; gpOrbit = 0;
            Dash.Formula(false); Dash.Show(false);
            foreach (var g in gpCars) ParkGpCar(g);
            // The top three stand on the steps; the winner's cars wait below.
            Vector3 P(int i) => Town.PodiumAt + new Vector3(new[] { 0f, 3f, -3f }[i], 1.12f + new[] { 1.0f, 0.62f, 0.38f }[i], -1);
            string[] bodies = { "Casual_Bald", "Casual2_Female", "Casual3_Male", "Casual3_Female", "Casual2_Male" };
            int people = licence ? 1 : 3;
            for (int i = 0; i < people; i++)
            {
                var r = licence ? race1.Me : order[i];
                Avatar a;
                if (r.Me) a = Avatar.Spawn(gpRoot, Save.body, Save.skin, Save.hair, Save.top, Save.bottom, "You");
                else { int k = r.Team * 2 + (r.Code == F1Teams.All[r.Team].Codes[1] ? 1 : 0); a = Avatar.Spawn(gpRoot, bodies[k % 5], k % 6, k % 8, new[] { 3, 8, 9, 10, 4 }[r.Team], 1, r.Code); }
                a.transform.SetPositionAndRotation(P(i), Quaternion.identity);
                a.Play("victory", true, true);
                gpPeople.Add(a);
                var car = r.Me ? gpCars[gpTeam * 2] : Seat(r);
                if (i < 3 && car != null) car.C.Drive(Town.PodiumAt + new Vector3(new[] { 0f, 5.2f, -5.2f }[i], 0, 7.6f), Quaternion.Euler(0, new[] { 0f, -14f, 14f }[i], 0), 0, false);
            }
            if (podium) gpConfetti = Confetti(Town.PodiumAt + new Vector3(0, 8, 0));

            gpUi = Ui.Rect("Podium", Hud.Safe); Ui.Stretch(gpUi);
            var top = new Vector2(0.5f, 1); var bottom = new Vector2(0.5f, 0);
            string head = licence ? "SUPER LICENCE" : gpPlace == 0 ? (gpChampion ? "WORLD CHAMPION" : "YOU WIN") : "P" + (gpPlace + 1);
            var h = Lit(gpUi, head, 100, podium ? Hud.Mint : Color.white, bottom, new Vector2(0, 222), new Vector2(1200, 120)); h.fontStyle = FontStyle.Italic;
            Lit(gpUi, licence ? LapText(last) + "   ·   ROOKIE CUP OPEN" : (gpPay > 0 ? "+$" + gpPay.ToString("N0") : gpStake > 0 ? "NO PRIZE MONEY" : "FOR FUN") + (gpRecord ? "   ·   BEST LAP " + LapText(best) : ""), 42, Hud.Gold, bottom, new Vector2(0, 176), new Vector2(1100, 54));
            if (!licence && gpFirst && gpTier < 3)
            {
                Round(gpUi, "flag", new Color(0.95f, 0.96f, 1f, 0.95f), Color.white, 120, () => { }, out var next); Picture(next, ActIcons.Art(gpTiers[gpTier + 1].Art), 84);
                Ui.Place(next.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-70, 40), Vector2.one * 120);
                Lit(next.transform, "UNLOCKED", 22, Hud.Mint, new Vector2(0.5f, 0), new Vector2(0, -34), new Vector2(200, 28));
            }
            if (!licence)
                for (int i = 0; i < order.Count; i++)
                {
                    var r = order[i];
                    var bg = Ui.Panel("Row", gpUi, r.Me ? new Color(0.92f, 0.94f, 0.98f, 0.95f) : new Color(0.04f, 0.05f, 0.08f, 0.78f), false, 5f); bg.raycastTarget = false;
                    Ui.Place(bg.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -152 - i * 41), new Vector2(330, 38));
                    var ink = r.Me ? Hud.Ink : Color.white;
                    var chip = Ui.Panel("Team", bg.transform, Shapes.Hex(F1Teams.All[r.Team].Paint), false, 5f); chip.raycastTarget = false; Ui.Place(chip.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(46, 0), new Vector2(10, 28));
                    var ts = new[] { Lit(bg.transform, (i + 1).ToString(), 24, ink, new Vector2(0, 0.5f), new Vector2(6, 0), new Vector2(38, 34)), Lit(bg.transform, r.Code, 25, ink, new Vector2(0, 0.5f), new Vector2(68, 0), new Vector2(90, 34), TextAnchor.MiddleLeft), Lit(bg.transform, i == 0 ? LapText(r.Done + r.Penalty) : r.DoneLap < order[0].DoneLap ? "+" + (order[0].DoneLap - r.DoneLap) + " LAP" : "+" + (r.Done + r.Penalty - order[0].Done - order[0].Penalty).ToString("0.000"), 22, ink, new Vector2(1, 0.5f), new Vector2(-14, 0), new Vector2(170, 34), TextAnchor.MiddleRight) };
                    if (r.Me) foreach (var t in ts) t.GetComponent<Shadow>().enabled = false;
                }
            void B(string icon, Color bg, Color fg, float x, float size, System.Action act) { Round(gpUi, icon, bg, fg, size, act, out var img); Ui.Place(img.rectTransform, bottom, new Vector2(0.5f, 0.5f), new Vector2(x, 92), Vector2.one * size); }
            B(licence ? "flag" : "redo", Hud.Mint, Hud.Ink, 0, 128, () => { if (gpTier == 0) OpenGarages(); else GpEnter(); });
            if (!licence) B("flag", Hud.Gold, Hud.Ink, -160, 104, OpenGarages);
            B("close", Hud.Glass, Color.white, 160, 104, GpQuit);
            gpField = null;
            PodiumCamera();
        }

        void PodiumCamera()
        {
            gpOrbit += Time.unscaledDeltaTime;
            var look = Town.PodiumAt + new Vector3(0, 2.2f, 0);
            var eye = Town.PodiumAt + Quaternion.Euler(0, Mathf.Sin(gpOrbit * 0.25f) * 16, 0) * new Vector3(0, 3.0f, 17.5f);
            Rig.Cam.nearClipPlane = 0.2f; Rig.Cam.fieldOfView = 42;
            Rig.Cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(look - eye));
        }

        ParticleSystem Confetti(Vector3 at)
        {
            var go = new GameObject("Confetti"); go.transform.SetParent(gpRoot, false); go.transform.position = at;
            var ps = go.AddComponent<ParticleSystem>(); ps.Stop();
            var main = ps.main; main.duration = 6; main.loop = true; main.startLifetime = 5; main.startSpeed = 0.6f; main.startSize = new ParticleSystem.MinMaxCurve(0.09f, 0.2f); main.gravityModifier = 0.12f; main.maxParticles = 700;
            main.startColor = new ParticleSystem.MinMaxGradient(new Gradient { colorKeys = new[] { new GradientColorKey(Shapes.Hex("#FF4B3A"), 0), new GradientColorKey(Shapes.Hex("#FFC22E"), 0.35f), new GradientColorKey(Shapes.Hex("#39E07A"), 0.65f), new GradientColorKey(Shapes.Hex("#5AB8FF"), 1) }, alphaKeys = new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, 1) } }) { mode = ParticleSystemGradientMode.RandomColor };
            var em = ps.emission; em.rateOverTime = 95;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(20, 0.5f, 8);
            var noise = ps.noise; noise.enabled = true; noise.strength = 0.5f;
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = Resources.Load<Material>("PocketPet/Particle");
            ps.Play();
            return ps;
        }

        // ---------- Cleaning up ----------

        void GpClean()
        {
            if (gpUi != null) Destroy(gpUi.gameObject);
            gpUi = null; gpBig = gpSay = null; gpRows = null;
            if (gpChevrons != null) Destroy(gpChevrons.gameObject);
            gpChevrons = null; gpChevs.Clear();
            foreach (var a in gpPeople) if (a != null) Destroy(a.gameObject);
            gpPeople.Clear();
            if (gpConfetti != null) Destroy(gpConfetti.gameObject);
            gpConfetti = null;
            if (Town != null) Town.SetStartLights(0);
        }

        void GpQuit()
        {
            // Leaving on the grid gives the entry back; once the lights are out it's spent.
            if (gpPaid && gp == GpPhase.Grid) { Save.money += gpStake; Save.f1Raced &= ~GpBit(gpTier); }
            gpPaid = false;
            GpClean();
            gp = GpPhase.Off; race1 = null; sim1 = null; gpField = null;
            foreach (var g in gpCars) ParkGpCar(g);
            Dash.Formula(false);
            GpView(false);
            if (!InCar || MyCar == null) return;
            MyCar.transform.SetPositionAndRotation(Town.PaddockSpot, Quaternion.Euler(0, 180, 0));
            MyCar.Stop(); MyCar.Running = true;
            Dash.Show(true);
            Rig.Mode = CameraRig.View.Chase; Rig.Walker = MyCar.transform; Rig.Yaw = 0; Rig.LookPitch = 14;
            Rig.Snap();
            SaveCar();
        }
    }
}

using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Walking around Legends: the cars roll out one at a time as you get close, tap one to step up
    /// to it (orbit it, hear it, try paint on it, flip to the next), test drive it, or make a deal.
    public partial class Life
    {
        const int LegendFirst = 17;
        static bool IsLegend(int index) => index >= LegendFirst && index < LegendFirst + 24;
        readonly Car[] legendCars = new Car[24];
        ResourceRequest legendLoad; int legendLoading = -1;
        bool legendSolid;
        Avatar legendHost;

        RectTransform legendRoot;
        int legendNow = -1; string legendPaint, legendWant;   // the color being tried on, and the one taken to the deal
        bool legendLit;
        Text legendName, legendPrice; RectTransform legendBars, legendDots; Image legendTag; Text legendTagText;

        // Where a dealer's cars leave from and come back to.
        Vector3 LotExit(int index) => IsLegend(index) ? Town.LegendsExit : Town.DealerExit;
        float LotYaw(int index) => IsLegend(index) ? Town.LegendsExitYaw : Town.DealerExitYaw;
        Rect LotOf(int index) => IsLegend(index) ? Town.LegendsArea : Town.Lot;
        static string LotName(int index) => IsLegend(index) ? "Legends" : "Row Motors";
        static string SellerName(int index) => IsLegend(index) ? "Marco" : "Rory";
        static (string name, string hex, int first) AisleOf(int i) => Town.LegendAisles[Mathf.Clamp(i / 4, 0, 5)];

        void SetUpLegends()
        {
            var go = new GameObject("Legends desk");
            go.transform.SetParent(Town.LegendsRoot, false);
            go.transform.position = Town.LegendsDesk;
            var box = go.AddComponent<BoxCollider>(); box.center = new Vector3(0, 0.9f, 0.3f); box.size = new Vector3(3.6f, 1.9f, 1.6f);
            var t = go.AddComponent<Thing>();
            t.Id = "legenddesk"; t.Title = "Legends"; t.Stand = Town.LegendsDesk + new Vector3(0, 0, -1.2f); t.Face = 0;
            t.Add(new Act { Name = "See every car", Minutes = 0, Line = "Show me the good stuff.", OnDone = l => l.OpenLegend(0) });
        }

        void LegendsTick()
        {
            if (Town == null || Town.LegendsRoot == null) return;
            var at = InCar && MyCar != null ? MyCar.transform.position : You.transform.position;
            float far = Abroad.Here != null || Inside ? 9999 : Mathf.Max(Mathf.Abs(at.x - Town.LegendsHall.center.x) - Town.LegendsHall.width / 2, Mathf.Abs(at.z - Town.LegendsHall.center.y) - Town.LegendsHall.height / 2);
            bool see = far < 280;
            if (Town.LegendsRoot.gameObject.activeSelf != see) Town.LegendsRoot.gameObject.SetActive(see);
            if (!legendSolid)
            {
                // The display cars, solid from the start (added after the clean-up that removes walls with nothing in them).
                legendSolid = true;
                for (int i = 0; i < 24; i++) { var p = Town.LegendSpot(i); var r = new Rect(p.x - 1.05f, p.z - 2.45f, 2.1f, 4.9f); Town.Solids.Add(r); Car.Solids.Add(r); }
            }
            if (far > 130) { if (legendCars[0] != null || legendHost != null) ClearLegends(); return; }
            if (far < 75) RollOutLegend(at);

            // Bright inside day and night, and no roof between you and a camera looking down.
            float inside = Mathf.Clamp01(1 - far / 12);
            foreach (var l in Town.LegendsLights) { bool on = far < 45; if (l.enabled != on) l.enabled = on; }
            if (inside > 0.01f)
            {
                RenderSettings.ambientSkyColor = Color.Lerp(RenderSettings.ambientSkyColor, Shapes.Hex("#C9CDD6"), inside * 0.75f);
                RenderSettings.ambientEquatorColor = Color.Lerp(RenderSettings.ambientEquatorColor, Shapes.Hex("#B9B4AC"), inside * 0.75f);
                RenderSettings.ambientGroundColor = Color.Lerp(RenderSettings.ambientGroundColor, Shapes.Hex("#77716A"), inside * 0.75f);
            }
            var cam = Rig.Cam.transform.position;
            bool roof = cam.y < Town.LegendsTop - 0.1f || !Town.LegendsHall.Contains(new Vector2(Rig.Focus.x, Rig.Focus.z));
            if (Town.LegendsRoof.gameObject.activeSelf != roof) Town.LegendsRoof.gameObject.SetActive(roof);

            // Cabins only matter up close.
            int look = Time.frameCount % 24;
            if (legendCars[look] != null)
            {
                bool close = (legendCars[look].transform.position - cam).sqrMagnitude < 13 * 13;
                foreach (Transform part in legendCars[look].Body.GetComponentsInChildren<Transform>(true)) if (part.name == "Interior") { if (part.gameObject.activeSelf != close) part.gameObject.SetActive(close); break; }
            }
            if (legendRoot != null)
            {
                if (Rig.Dragged) legendLit = true;
                if (!legendLit) Rig.Yaw += Time.unscaledDeltaTime * 9;      // turns slowly until you take over
                var c = legendCars[legendNow];
                if (c != null) c.ShowroomSound(Time.deltaTime);
            }
        }

        /// One car every few frames, nearest first, loaded in the background so nothing hitches.
        void RollOutLegend(Vector3 at)
        {
            if (legendHost == null)
            {
                legendHost = Avatar.Spawn(Town.LegendsRoot, "Suit_Male", 2, 1, 1, 0, "Marco");
                legendHost.transform.SetPositionAndRotation(Town.LegendsDesk + new Vector3(-0.6f, 0, 0.85f), Quaternion.Euler(0, 180, 0));
                legendHost.Play("idle", false, true);
                return;
            }
            if (legendLoad != null)
            {
                if (!legendLoad.isDone) return;
                SpawnLegend(legendLoading);
                legendLoad = null;
                return;
            }
            int pick = -1; float best = float.MaxValue;
            for (int i = 0; i < 24; i++)
            {
                if (legendCars[i] != null) continue;
                float d = i == legendNow ? -1 : (Town.LegendSpot(i) - at).sqrMagnitude;
                if (d < best) { best = d; pick = i; }
            }
            if (pick < 0) return;
            legendLoading = pick;
            legendLoad = Resources.LoadAsync<GameObject>("Packs/Vehicles/" + Car.Lineup[LegendFirst + pick].Kit);
        }

        void SpawnLegend(int i)
        {
            if (legendCars[i] != null) return;
            int index = LegendFirst + i;
            var spec = Car.Lineup[index];
            var c = Car.Spawn(Town.LegendsRoot, spec, Town.LegendSpot(i), 180);
            c.Running = false; c.Player = false; c.Stop();
            c.enabled = false;
            Car.All.Remove(c);
            foreach (var r in c.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            legendCars[i] = c;
            var t = c.gameObject.AddComponent<Thing>();
            t.Id = "legend" + i; t.Title = spec.Full;
            t.Stand = Town.LegendSpot(i) + new Vector3(-1.9f, -0.05f, -0.4f); t.Face = 90;
            t.Add(new Act { Name = "Look it over", Minutes = 0, Line = "Ooh, look at this one.", OnDone = l => l.OpenLegend(i) });
            t.Add(new Act { Name = "Test drive", Minutes = 0, Line = "Mind if I take it for a spin?", Blocked = s => testing ? "Already test driving" : null, OnDone = l => l.StartTestDrive(index) });
            t.Add(new Act { Name = "Make a deal", Minutes = 0, Line = "Let's talk numbers.", Blocked = s => s.car == index && s.carClaimed ? "You already drive one" : null, OnDone = l => { l.legendWant = null; l.OpenDeal(index); } });
        }

        void ClearLegends()
        {
            for (int i = 0; i < 24; i++) if (legendCars[i] != null) { Destroy(legendCars[i].gameObject); legendCars[i] = null; }
            if (legendHost != null) Destroy(legendHost.gameObject);
            legendHost = null; legendLoad = null;
        }

        // ---------- Up close ----------

        void OpenLegend(int i)
        {
            if (InCar) return;
            legendRoot = Hud.OpenOverlay("Legend");
            legendRoot.gameObject.AddComponent<UiGone>().Gone = LegendGone;
            Sfx("ui_maximize_003", 0.45f);

            var head = Hud.Card("Head", legendRoot, Hud.Glass);
            Ui.Place(head.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -150), new Vector2(620, 400));
            legendTag = Ui.Panel("Aisle", head.transform, Color.white, false, 2f);
            Ui.Place(legendTag.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(26, -22), new Vector2(170, 38));
            legendTagText = Ui.Label("Text", legendTag.transform, "", 20, Hud.Ink, true); Ui.Stretch(legendTagText.rectTransform);
            legendName = Ui.Label("Name", head.transform, "", 38, Color.white, true, TextAnchor.UpperLeft);
            Hud.Fit(legendName, 20);
            Ui.Place(legendName.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(26, -68), new Vector2(568, 50));
            legendPrice = Ui.Label("Price", head.transform, "", 34, Hud.Gold, true, TextAnchor.UpperLeft);
            Ui.Place(legendPrice.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(26, -118), new Vector2(568, 44));
            legendBars = Ui.Rect("Bars", head.transform);
            Ui.Place(legendBars, new Vector2(0, 1), new Vector2(0, 1), new Vector2(26, -176), new Vector2(568, 210));
            Hud.RoundButton(legendRoot, "close", Hud.Glass, Color.white, 84, () => Hud.CloseModal(), out var close);
            Ui.Place(close.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-40, -36), new Vector2(84, 84));

            // Paint to try on, along the bottom, then what you can do, as pictures.
            legendDots = Ui.Rect("Paints", legendRoot);
            Ui.Place(legendDots, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 196), new Vector2(1000, 70));
            void Do(float x, string icon, string label, Color bg, Action act, float size = 120)
            {
                var b = Ui.Panel(label, legendRoot, bg, true);
                Ui.Shadow(b, 0.35f, 5);
                Ui.Place(b.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(x, 58), new Vector2(size, size));
                b.gameObject.AddComponent<Button>().onClick.AddListener(() => { Sfx("ui_click_002", 0.5f); act(); });
                Hud.Art(b.transform, ActIcons.Art(icon), Vector2.zero, size * 0.62f);
                Hud.AddCaption(b.transform, label);
            }
            Do(-420, "left-arrow", "Last one", Hud.Glass, () => ShowLegend(legendNow - 1), 100);
            Do(-210, "megaphone", "Rev it", Hud.Glass, () => { if (legendCars[legendNow] != null) legendCars[legendNow].RevUp(); });
            Do(0, "key", "Test drive", new Color(Hud.Mint.r, Hud.Mint.g, Hud.Mint.b, 0.75f), () => { int n = LegendFirst + legendNow; Hud.CloseModal(); if (!testing) StartTestDrive(n); });
            Do(210, "handshake", "Make a deal", new Color(Hud.Gold.r, Hud.Gold.g, Hud.Gold.b, 0.75f), () =>
            {
                int n = LegendFirst + legendNow;
                if (Save.car == n && Save.carClaimed) { Toast("You already drive one of these.", true); return; }
                legendWant = legendPaint; Hud.CloseModal(); OpenDeal(n);
            });
            Do(420, "right-arrow", "Next one", Hud.Glass, () => ShowLegend(legendNow + 1), 100);
            legendNow = -1;
            ShowLegend(i);
        }

        void ShowLegend(int i)
        {
            i = (i + 24) % 24;
            RestLegend();
            legendNow = i; legendPaint = null; legendLit = false;
            if (legendCars[i] == null) SpawnLegend(i);
            var spec = Car.Lineup[LegendFirst + i];
            var (aisle, hex, _) = AisleOf(i);
            legendTag.color = Shapes.Hex(hex); legendTagText.text = aisle;
            legendName.text = spec.Full; legendPrice.text = "$" + spec.Price.ToString("N0") + "   ·   " + Horsepower(spec) + " hp";
            foreach (Transform t in legendBars) Destroy(t.gameObject);
            MiniBar(legendBars, 0, 0, 268, "Top speed  ·  " + Mathf.RoundToInt(spec.TopSpeed * 2.237f) + " mph", Mathf.InverseLerp(24, 47, spec.TopSpeed));
            MiniBar(legendBars, 300, 0, 268, "Acceleration  ·  " + Sixty(spec), Mathf.InverseLerp(6, 17.6f, spec.Accel));
            MiniBar(legendBars, 0, 66, 268, "Grip in corners", Mathf.InverseLerp(0.8f, 1.34f, spec.Grip));
            MiniBar(legendBars, 300, 66, 268, "Drag strip launch", Mathf.InverseLerp(0.7f, 1.26f, spec.Drag));
            MiniBar(legendBars, 0, 132, 268, "Drifting", Mathf.InverseLerp(0.7f, 1.42f, spec.Drift));
            MiniBar(legendBars, 300, 132, 268, "Braking", Mathf.InverseLerp(0.5f, 1.4f, spec.Grip));
            LegendDots(spec);
            // Three-quarter view from the front, low, with the car in the clear part of the screen.
            var p = Town.LegendSpot(i);
            Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.PanOnDrag = false;
            Rig.Focus = p + new Vector3(0, 0.35f, 0); Rig.Yaw = 325; Rig.Pitch = 13; Rig.Distance = 7.2f; Rig.Snap();
            legendCars[i].SetLights(true);
            Sfx("ui_click_002", 0.4f);
        }

        /// Factory color first, then nine that suit anything. Whatever you leave it in is the color you drive home.
        void LegendDots(Car.Model spec)
        {
            foreach (Transform t in legendDots) Destroy(t.gameObject);
            var hexes = new List<string> { spec.Paint, "#C8101A", "#F06A1A", "#F9C80E", "#4FA83D", "#1B4FC4", "#3A1D5C", "#F2F2F2", "#8A8F96", "#0D0E10" };
            for (int i = 0; i < hexes.Count; i++)
            {
                string hex = hexes[i]; bool factory = i == 0;
                bool on = factory ? legendPaint == null : legendPaint == hex;
                var ring = Ui.Panel("Ring", legendDots, on ? Color.white : new Color(0, 0, 0, 0.45f), true);
                Ui.Place(ring.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2((i - (hexes.Count - 1) / 2f) * 84, 0), Vector2.one * 68);
                var dot = Ui.Panel("Dot", ring.transform, Shapes.Hex(hex), true); dot.raycastTarget = false;
                Ui.Place(dot.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * 56);
                ring.gameObject.AddComponent<Button>().onClick.AddListener(() =>
                {
                    legendPaint = factory ? null : hex;
                    if (legendCars[legendNow] != null) BlenderCar.SetPaint(legendCars[legendNow].Body.gameObject, Shapes.Hex(hex));
                    NoShadow(legendCars[legendNow]);
                    Sfx("ui_click_002", 0.45f);
                    LegendDots(spec);
                });
            }
        }

        static void NoShadow(Car c) { if (c != null) foreach (var r in c.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }

        /// Lights off and back in its own color when you step away.
        void RestLegend()
        {
            if (legendNow < 0 || legendCars[legendNow] == null) return;
            var c = legendCars[legendNow];
            c.SetLights(false); c.QuietDown();
            if (legendPaint != null) { BlenderCar.SetPaint(c.Body.gameObject, Shapes.Hex(c.Spec.Paint)); NoShadow(c); }
        }

        void LegendGone()
        {
            if (this == null || Rig == null) return;
            RestLegend();
            legendRoot = null; legendNow = -1; legendPaint = null;
            if (InCar) return;
            Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Pitch = 46; Rig.Distance = 13; Rig.Snap();
        }

        // ---------- Screenshot tour ----------

        IEnumerator LegendsShots(Func<string, float, IEnumerator> snap, string folder)
        {
            void Cam(Vector3 focus, float yaw, float pitch, float dist) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = focus; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = dist; Rig.Snap(); }
            var log = new StringBuilder();
            void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "legends-report.txt"), log.ToString()); }
            Application.LogCallback hook = (msg, trace, type) => { if (type == LogType.Error || type == LogType.Exception) Note(type + ": " + msg + "\n" + trace); };
            Application.logMessageReceived += hook;
            Hud.CloseModal(); You.ResetAll();
            Save.minute = 13 * 60; Save.money = 9000000; Save.day = 9;
            if (!Save.carClaimed) { ClaimCar(); Hud.CloseModal(); }
            Rig.Bounds = Town.CamBounds; Rig.MaxDistanceOverride = 260;
            You.Place(new Vector3(-195, 0, 436), 0);
            Cam(new Vector3(-195, 2, 432), 0, 60, 105);
            yield return snap("860-legends-site", 5f);
            float until = Time.realtimeSinceStartup + 60;
            while (Array.Exists(legendCars, c => c == null) && Time.realtimeSinceStartup < until) yield return null;
            Note("cars out: " + Array.FindAll(legendCars, c => c != null).Length + " in " + (60 - until + Time.realtimeSinceStartup).ToString("0.0") + " s");
            for (int i = 0; i < 24; i++) if (legendCars[i] != null) { var c = legendCars[i]; Note(c.Spec.Full + ": " + c.Width.ToString("0.00") + " x " + c.Length.ToString("0.00") + ", wheels " + c.Wheels.Count + ", plate " + (BlenderCar.Part(c.Body, "Anchor_Plate") != null) + ", mid " + MidEngine(c)); }
            Cam(new Vector3(-195, 3, 440), 0, 7, 34);
            yield return snap("861-legends-front", 2f);
            Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; You.Place(new Vector3(-195, 0, 441), 0); Rig.Yaw = 0; Rig.Snap();
            yield return snap("862-legends-walk-in", 2f);
            Cam(new Vector3(-199, 1.2f, 455), 330, 10, 14);
            yield return snap("863-legends-aisles", 1.5f);
            Cam(new Vector3(-195, 0, 464), 0, 58, 58);
            yield return snap("864-legends-from-above", 1.5f);
            Save.minute = 22 * 60;
            Cam(new Vector3(-195, 3, 440), 20, 8, 36);
            yield return snap("865-legends-night", 3f);
            Save.minute = 13 * 60;
            // Every car up close.
            for (int i = 0; i < 24; i++)
            {
                if (i == 0) OpenLegend(0); else ShowLegend(i);
                legendLit = true;
                yield return snap("87" + (char)('a' + i) + "-" + Car.Lineup[LegendFirst + i].Kit.Substring(3), i == 0 ? 2.5f : 0.7f);
            }
            legendCars[23].RevUp();
            yield return snap("866-legends-rev", 0.6f);
            Hud.CloseModal();
            OpenDeal(LegendFirst + 1);
            yield return snap("867-legends-deal", 2f);
            Hud.CloseModal();
            StartTestDrive(LegendFirst + 20);
            yield return snap("868-legends-test-drive", 2f);
            Note("test drive in " + MyCar.Spec.Full + " at " + MyCar.transform.position);
            ExitCar();
            Note("back: testing " + testing + ", car " + MyCar.Spec.Full);
            yield return snap("869-legends-back", 1.5f);
            yield return CustomShots(snap, Note, Cam);
            Application.logMessageReceived -= hook;
            Note("done");
        }

        IEnumerator CustomShots(Func<string, float, IEnumerator> snap, Action<string> note, Action<Vector3, float, float, float> cam)
        {
            Save.minute = 13 * 60;
            EnsurePerf(); EnsureKit();
            Vector3 stage = new Vector3(-181, 0, 421);
            IEnumerator Wear(int index, string name, Action look, float yaw = 145, float pitch = 12, float dist = 6.6f, float up = 0.55f)
            {
                BuyCarFor(index, 0, 0, 0);
                Save.fleet.Clear();
                look();
                MyCar.Spec = MySpec(); ShopApplyLook();
                MyCar.transform.SetPositionAndRotation(stage, Quaternion.Euler(0, 180, 0));
                cam(stage + Vector3.up * up, yaw + 180, pitch, dist);
                yield return snap("88" + name, 1.2f);
            }
            var k = (Func<CarLook>)(() => Look0);
            yield return Wear(17, "0-supra-wrap", () => { k().livery = 6; k().liveryColor = 3; Save.carPaint = "#57B8F2"; Save.carRim = 5; k().height = 2; k().number = "23"; });
            yield return Wear(18, "1-r34-chameleon", () => { k().finish = 9; Save.carPaint = "#3A1D5C"; Save.carRim = 2; k().letters = 4; k().height = 3; k().wheelSize = 1; });
            yield return Wear(19, "2-rx7-sakura", () => { k().livery = 16; Save.carPaint = "#3A1D5C"; Save.carRim = 13; k().camber = 3; k().height = 3; k().spacer = 2; });
            yield return Wear(20, "3-nsx-carbon-roof", () => { k().roof = 1; k().hood = 1; Save.carPaint = "#F3EFDD"; Save.carRim = 9; });
            yield return Wear(25, "4-charger-flames", () => { k().livery = 7; Save.carRim = 10; k().letters = 1; Save.carParts[1] = 3; }, 145, 18);
            yield return Wear(27, "5-camaro-lemans", () => { k().livery = 1; k().liveryColor = 0; Save.carRim = 10; k().letters = 8; Save.carParts[0] = 3; Save.carParts[4] = 3; }, 150, 26);
            yield return Wear(28, "6-demon-matte-rear", () => { k().finish = 6; Save.carParts[4] = 3; k().plate = "NO LIFT"; k().tail = 1; Save.nitrous = 2; Save.kit[4] = 2; }, 28, 12);
            yield return Wear(38, "7-countach-galaxy", () => { k().livery = 19; Save.carRim = 14; });
            yield return Wear(37, "8-f40-twin-turbo-rear", () => { Save.carParts[0] = 3; Save.carParts[4] = 3; k().plate = "BOOSTED"; }, 28, 26);
            yield return Wear(33, "9-gt3rs-camo-widebody", () => { k().livery = 9; k().liveryColor = 1; Save.kit[2] = 2; Save.carRim = 14; Save.carParts[10] = 3; k().wheelSize = 2; });
            yield return Wear(21, "a-s15-stance-front", () => { k().camber = 4; k().height = 3; k().spacer = 3; Save.carRim = 5; k().wheelColor = 12; k().finish = 4; Save.kit[2] = 2; k().head = 2; MyCar.SetLights(true); }, 178, 6);
            yield return Wear(40, "b-chiron-chrome", () => { k().finish = 8; Save.carRim = 15; });
            yield return Wear(31, "c-fordgt-tristripe", () => { k().livery = 14; Save.carPaint = "#F2F2F2"; Save.carRim = 13; });
            yield return Wear(12, "d-old-rspec-slash", () => { k().livery = 18; k().liveryColor = 3; Save.carRim = 2; k().height = 2; k().letters = 3; });
            yield return Wear(13, "e-old-mustang-wrap", () => { k().livery = 6; k().liveryColor = 2; Save.carRim = 7; Save.carParts[0] = 2; });
            yield return Wear(23, "f-s2000-seats-wheel", () => { k().seats = 1; Save.carRim = 6; k().letters = 5; }, 120, 30);
            // Wheels close up, one design after another on one car.
            BuyCarFor(17, 0, 0, 0); Save.fleet.Clear();
            for (int w = 0; w < WheelSets.Length; w++)
            {
                Save.carRim = w; Save.carCaliper = 1; Look0.letters = w % TireLooks.Length; ShopApplyLook();
                MyCar.transform.SetPositionAndRotation(stage, Quaternion.Euler(0, 180, 0));
                cam(stage + new Vector3(0.9f, 0.32f, -1.35f), 270, 4, 2.1f);
                yield return snap("89" + (char)('a' + w) + "-wheel", 0.5f);
            }
            // The shop itself, every new row.
            SaveCar(); EnterCar();
            MyCar.transform.SetPositionAndRotation(new Vector3(121.3f, 0, -25.3f), Quaternion.Euler(0, 90, 0)); MyCar.Stop();
            yield return snap("8a0-bay", 2.5f);
            Hud.CloseModal();
            OpenGarage();
            for (int g = 0; g < shopGroups.Length; g++)
            {
                if (g == 2 || g == 3) continue;
                ShopPickGroup(g);
                for (int s = 0; s < shopGroups[g].Count; s++)
                {
                    ShopPickSlot(s);
                    int card = Mathf.Min(3, CurSlot.Cards().Count - 1);
                    shopCards.Show(Owned(() => CurSlot.Cards()), card, CurSlot.Name); ShopFocus(card); shopCards.RefreshButton();
                    yield return snap("8b" + g + (char)('a' + s) + "-" + CurSlot.Name.ToLowerInvariant().Replace(' ', '-'), 1.0f);
                    note("slot " + CurSlot.Name + ": " + CurSlot.Cards().Count + " cards");
                }
            }
            string before = PackCurrent().look.Key;
            ShopPickSlot(0);
            note("preview undone: " + (PackCurrent().look.Key == shopKept.look.Key) + " " + (before == shopKept.look.Key));
            ShopPickGroup(4);
            int plateAt = shopGroups[4].FindIndex(x => x.Name == "Plate");
            if (plateAt >= 0) { ShopPickSlot(plateAt); AskText("Type your plate", "FAST 1", 8, false, v => { }); yield return snap("8c0-type-plate", 1f); }
            Hud.CloseModal();
            ExitCar();
        }
    }
}

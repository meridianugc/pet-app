using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Building your own home on a lot you bought. You look down on the lot, pick a piece from the picture wheel and draw it
    /// where you want it: rooms, walls, doors, windows, stairs. It's all real at once: step inside any time and look round.
    /// Nothing is paid until you say it's done, so undoing costs nothing. The rules are in HomePlan.cs, the looks in TownBuiltHome.cs.
    public partial class Life
    {
        public class HomeLot { public string Key, Name; public Vector3 At; public float Yaw; public int NX, NZ, Price; public Transform Root, Signs, Ground; public string Dug; public Town.BuiltLook Look; public HomePlan Plan; public readonly List<Rect> Solids = new List<Rect>(); public bool Stood, Deep; }
        List<HomeLot> homeLots; HomeLot buildLot; BuiltHome buildSave; HomePlan buildPlan;
        public List<HomeLot> HomeLots { get { if (homeLots != null) return homeLots; homeLots = new List<HomeLot>(); foreach (var s in PocketPet.Town.HomeLotPlots) homeLots.Add(new HomeLot { Key = s.Key, Name = s.Name, At = s.At, Yaw = s.Yaw, NX = s.NX, NZ = s.NZ, Price = s.Price }); return homeLots; } }
        public BuiltHome HomeOn(HomeLot lot) { Save.builtHomes ??= new List<BuiltHome>(); var h = Save.builtHomes.Find(b => b.lot == lot.Key); if (h == null) Save.builtHomes.Add(h = new BuiltHome { lot = lot.Key }); return h; }

        /// The building screen has the picture.
        public bool Building => buildLot != null && !buildPeek;
        bool buildPeek, buildDriven;     // buildDriven: a test has the finger

        // ---------- The lot, day to day ----------

        void HomeLotTick()
        {
            if (Town == null) return;
            foreach (var lot in HomeLots)
            {
                if (lot.Root == null) { lot.Stood = false; lot.Look = null; lot.Signs = null; lot.Solids.Clear(); lot.Dug = null; lot.Root = new GameObject(lot.Name).transform; lot.Root.SetParent(Town.transform, false); lot.Root.SetPositionAndRotation(lot.At, Quaternion.Euler(0, lot.Yaw, 0)); }
                if (!lot.Stood) { lot.Stood = true; var h = HomeOn(lot); lot.Plan = new HomePlan(lot.NX, lot.NZ).Read(h); StandHome(lot, lot.Plan); HomeSigns(lot); return; }
                if (lot.Look != null) { HomeDoorsTick(lot); HomeLampsTick(lot); }
            }
            if (buildLot != null) BuildTick();
        }

        /// Takes the old house down and puts this one up.
        void StandHome(HomeLot lot, HomePlan plan)
        {
            foreach (var r in lot.Solids) { Town.Solids.Remove(r); Car.Solids.Remove(r); } lot.Solids.Clear(); bool on = Vessel.Here != null && lot.Look != null && Vessel.Here == lot.Look.V; if (lot.Look != null) { var was = lot.Look; foreach (var t in was.Calls) if (t != null) Vessel.Things.Remove(t); Vessel.Clear(v => v == was.V); PocketPet.Town.LetGo(was.Root.gameObject); }
            if (lot.Look != null && lot.Deep) ForgetStrong(lot.Look); if (!lot.Deep) DigHome(lot, plan); lot.Look = PocketPet.Town.BuildHome(lot.Root, plan, lot.Key, lot.At, lot.Yaw); lot.Look.V.Name = lot.Deep ? lot.Name : "Your home on " + lot.Name; if (lot.Deep) WireStrong(lot); else WireBuiltLifts(lot); Reach.Sort(lot.Look.Root); if (on && lot.Look.V.Gates.Count > 0) Vessel.Here = lot.Look.V; if (lot.Deep) return;
            foreach (var r in lot.Look.Solids) { Vector3 a = lot.Look.V.World(r.xMin, 0, r.yMin), b = lot.Look.V.World(r.xMax, 0, r.yMax); var w = Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.z, b.z), Mathf.Max(a.x, b.x), Mathf.Max(a.z, b.z)); lot.Solids.Add(w); Town.Solids.Add(w); Car.Solids.Add(w); }
        }

        /// Doors open by themselves as you walk up, away from you.
        void HomeDoorsTick(HomeLot lot)
        {
            var v = lot.Look.V; if (lot.Look.Leaves.Count == 0) return; var me = You.transform.position; if (v.Far(me) > 12 && v.Far(Rig.Cam.transform.position) > 40) return; var q = v.Local(me); float feet = Vessel.Here == v ? ParkingGarage.FootY : 0; var dog = Mochi != null ? v.Local(Mochi.transform.position) : new Vector2(1e6f, 0);
            foreach (var d in lot.Look.Leaves)
            {
                if (d.T == null) continue; float near = d.Heavy ? 3.4f : d.Wide ? 2.4f : 1.9f; bool Close(Vector2 p) => (p - new Vector2(d.At.x, d.At.z)).sqrMagnitude < near * near; bool open = !InCar && Mathf.Abs(feet - d.At.y) < 1.3f && Close(q) || Mochi != null && Mathf.Abs(Vessel.With(Mochi.transform.position, out float dy) ? dy - d.At.y : -d.At.y) < 1.3f && Close(dog); if (Building) open = false;
                if (open && d.Open <= 0.001f) { d.Side = Vector2.Dot(q - new Vector2(d.At.x, d.At.z), new Vector2(d.Out.x, d.Out.z)) >= 0 ? 1 : -1; if (!Shooting) Sfx(d.Heavy ? "metal_hit" : d.Swing == 0 ? "gate_slide" : "impactWood_light_000", d.Heavy ? 0.35f : d.Swing == 0 ? 0.12f : 0.2f); }
                float to = open ? 1 : 0; if (Mathf.Approximately(d.Open, to)) continue; d.Open = Mathf.MoveTowards(d.Open, to, Time.unscaledDeltaTime * (d.Heavy ? open ? 1.1f : 0.6f : open ? 3.4f : 1.5f)); float s = Mathf.SmoothStep(0, 1, d.Open);
                if (d.Swing != 0) d.T.localRotation = Quaternion.Euler(0, d.Side * d.Swing * 96 * s, 0) * d.Turn; else d.T.localPosition = d.Shut + d.Slide * s;
            }
        }

        readonly List<(float d, Light l)> homeNear = new List<(float, Light)>();
        /// The eight lamps nearest you, on your own floor: that's what one shape can be lit by.
        void HomeLampsTick(HomeLot lot)
        {
            var cam = Rig.Cam.transform.position; bool close = lot.Look.V.Far(cam) < 22; homeNear.Clear();
            foreach (var l in lot.Look.Lamps) { if (l == null) continue; if (!close || Building) { if (l.enabled != Building) l.enabled = Building; continue; } var p = l.transform.position; homeNear.Add(((p - cam).sqrMagnitude + (Mathf.Abs(p.y - cam.y) > 3 ? 400 : 0), l)); }
            homeNear.Sort((a, b) => a.d.CompareTo(b.d)); for (int i = 0; i < homeNear.Count; i++) { bool on = i < 8; if (homeNear[i].l.enabled != on) homeNear[i].l.enabled = on; }
        }

        void HomeSigns(HomeLot lot)
        {
            var h = HomeOn(lot); if (lot.Signs != null) PocketPet.Town.LetGo(lot.Signs.gameObject); lot.Signs = new GameObject("Signs").transform; lot.Signs.SetParent(lot.Root, false);
            var t = Town.HomeSign(lot.Signs, "homelot-" + lot.Key, h.owned, h.Empty, lot.NX * HomePlan.Cell, lot.NZ * HomePlan.Cell, lot.Price); Reach.Sort(lot.Signs);
            t.Add(new Act { Name = h.owned ? "Build your home" : "Buy this lot · $" + lot.Price.ToString("N0"), App = true, Minutes = 0, OnDone = l => l.OpenHomeLot(lot) });
        }

        /// The sign out front: buy the lot, or start building.
        void OpenHomeLot(HomeLot lot)
        {
            var h = HomeOn(lot); if (h.owned) { StartBuild(lot); return; }
            bool can = CanBuy(Save, lot.Price);
            Hud.OpenDial("Lot for sale", new List<RadialDial.Item>
            {
                new RadialDial.Item { Label = "Buy the lot", Tag = "$" + lot.Price.ToString("N0"), Sub = can ? Mathf.RoundToInt(lot.NX * 0.5f * 3.281f) + " by " + Mathf.RoundToInt(lot.NZ * 0.5f * 3.281f) + " feet, yours to build on" : ShortBy(Save, lot.Price), Icon = "house-with-garden", Enabled = can, Tint = Hud.Mint, Pick = () => BuyHomeLot(lot) },
                new RadialDial.Item { Label = "Not now", Sub = "It'll still be here", Icon = "waving-hand", Pick = () => { } },
            });
        }
        public void BuyHomeLot(HomeLot lot)
        {
            var h = HomeOn(lot); if (h.owned || !CanBuy(Save, lot.Price)) return; PayBusiness(lot.Price, lot.Name); h.owned = true; h.spent = lot.Price; if (!Shooting) Save.Write(); Sfx("jingle_money", 0.6f); HomeSigns(lot); StartBuild(lot);
        }

        // ---------- In and out of the building screen ----------

        public enum BuildTool { Hand, Room, Wall, Gap, Stairs, Floor, Paint, Take, Ramp, Lift, Fix }
        BuildTool buildTool; int buildLevel, buildGap, buildTurn; int buildClad, buildPaint, buildFloor, buildFrame, buildLeaf; int paintWhat; bool buildRoof, paintAll;
        Dictionary<long, int> buildWas; BuiltHome buildPaid; readonly List<BuiltHome> buildUndo = new List<BuiltHome>(); int buildBill;
        Vector3 buildFocus; float buildYaw, buildPitch = 56, buildFar = 40; bool buildCamSet;

        public void StartBuild(HomeLot lot)
        {
            if (InCar || Building) return; if (lot == null || Save.wanted > 0) { if (lot != null) Toast("Lose the police first.", true); return; }
            if (raidSceneStage == 2) return; Hud.CloseModal(); if (buildPlan == null || buildPlan.Deep != lot.Deep) { buildClad = buildPaint = buildFloor = buildFrame = buildLeaf = 0; buildGap = 0; } buildLot = lot; buildPeek = false; buildSave = HomeOn(lot); buildPaid = NewPlan(lot).Read(buildSave).Write(new BuiltHome()); buildWas = NewPlan(lot).Read(buildSave).Pieces(); buildUndo.Clear();
            buildPlan = NewPlan(lot); BuiltHome from = buildSave; if (!string.IsNullOrEmpty(buildSave.draft)) try { from = JsonUtility.FromJson<BuiltHome>(buildSave.draft) ?? buildSave; } catch (Exception) { from = buildSave; }
            buildPlan.Read(from); buildLevel = 0; buildRoof = false; buildTool = BuildTool.Hand; buildCamSet = false;
            WaitForBuild(lot); OpenBuildScreen(); BuildChanged(false);
            if (!lot.Deep && from.Empty) OfferStarter();
        }

        void OfferStarter() => Hud.OpenDial("How do you want to start?", new List<RadialDial.Item>
        {
            new RadialDial.Item { Label = "Empty lot", Sub = "Draw it all yourself", Icon = "pencil", Pick = () => { PickTool(BuildTool.Room); } },
            new RadialDial.Item { Label = "Ready-made", Sub = "A modern two-story house. Change anything you like", Tag = "$" + StarterPrice().ToString("N0"), Model = g => HomePhoto(g, null), ModelKey = "home-starter", Pick = () => { Remember(); buildPlan.Starter(); BuildChanged(); buildRoof = true; ShowLevels(); } },
        });
        int StarterPrice() { var p = new HomePlan(buildPlan.NX, buildPlan.NZ); p.Starter(); return HomePlan.Bill(new Dictionary<long, int>(), p.Pieces()); }

        void OpenBuildScreen()
        {
            buildPeek = false; if (link == null) SetSpeed(0); Hud.SetGameUi(true); Hud.ShowCorner(false); Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null; Rig.IgnoreFinger = -99; if (buildNear <= 0) buildNear = Rig.Cam.nearClipPlane; Rig.Cam.fieldOfView = 42;
            if (!buildCamSet) { buildCamSet = true; buildYaw = buildLot.Yaw + 25; buildPitch = 56; buildFar = buildLot.Deep ? 42 : 47; buildFocus = buildLot.Root.TransformPoint(new Vector3(0, 0, buildLot.NZ * 0.25f - 4)); }
            MakeBuildUi(); ShowLevels(); BuildCamera();
        }
        void CloseBuildScreen()
        {
            DropBelow();
            if (buildUi != null) Destroy(buildUi.gameObject); buildUi = null; if (buildGhost != null) Destroy(buildGhost.gameObject); buildGhost = null; stroke = 0; Hud.ShowCorner(true); Hud.SetGameUi(false); SetSpeed(1);
            if (buildNear > 0) { Rig.Cam.nearClipPlane = buildNear; buildNear = 0; } Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Pitch = 46; Rig.Distance = 13; Rig.Snap(); if (buildLot != null && buildLot.Look != null) ShowAll(buildLot.Look);
        }
        static void ShowAll(Town.BuiltLook look) { foreach (var t in look.Floor) if (t != null) t.gameObject.SetActive(true); foreach (var t in look.Cap) if (t != null) t.gameObject.SetActive(true); }

        /// The floor you're on with its roof off, everything below, nothing above.
        void ShowLevels()
        {
            var look = buildLot?.Look; if (look == null) return;
            for (int l = 0; l < HomePlan.Levels; l++) { look.Floor[l].gameObject.SetActive(buildRoof || l <= buildLevel); look.Cap[l].gameObject.SetActive(buildRoof || l < buildLevel); }
            BuildLabels(); GridAt();
        }

        void Remember() { buildUndo.Add(buildPlan.Write(new BuiltHome())); if (buildUndo.Count > 80) buildUndo.RemoveAt(0); }

        /// After every change: is it affordable, then the house goes up again.
        bool BuildChanged(bool check = true)
        {
            int bill = HomePlan.Bill(buildWas, buildPlan.Pieces()); if (buildPlan.Deep) bill = Mathf.Max(0, bill);      // the ready-made rooms came with it: taking them down pays nothing
            if (check && bill > Mathf.Max(buildBill, 0) && !CanBuy(Save, bill)) { Toast(ShortBy(Save, bill), true); Sfx("ui_error_004", 0.4f); if (buildUndo.Count > 0) { buildPlan.Read(buildUndo[buildUndo.Count - 1]); buildUndo.RemoveAt(buildUndo.Count - 1); } return false; }
            buildBill = bill; StandHome(buildLot, buildPlan); buildSave.draft = JsonUtility.ToJson(buildPlan.Write(new BuiltHome())); ShowLevels(); if (belowOn) StandBelow(); return true;
        }
        public void BuildUndo() { if (buildUndo.Count == 0) { Sfx("ui_error_004", 0.3f); return; } buildPlan.Read(buildUndo[buildUndo.Count - 1]); buildUndo.RemoveAt(buildUndo.Count - 1); BuildChanged(false); Sfx("ui_close_002", 0.4f); }

        void AskBuildDone()
        {
            if (buildUndo.Count == 0 && buildBill == 0) { EndBuild(true); return; }
            Hud.OpenDial(buildBill > 0 ? "Build it for $" + buildBill.ToString("N0") + "?" : buildBill < 0 ? "You get $" + (-buildBill).ToString("N0") + " back" : "Keep it like this?", new List<RadialDial.Item>
            {
                new RadialDial.Item { Label = "Build it", Tag = buildBill > 0 ? "$" + buildBill.ToString("N0") : buildBill < 0 ? "+$" + (-buildBill).ToString("N0") : null, Sub = "It's all yours right away", Icon = "check-mark-button", Tint = Hud.Mint, Pick = () => EndBuild(true) },
                new RadialDial.Item { Label = "Keep going", Sub = "Back to the drawing", Icon = "hammer", Pick = () => { } },
                new RadialDial.Item { Label = "Put it all back", Sub = "Everything as it was before. Costs nothing", Icon = "broom", Pick = () => EndBuild(false) },
                new RadialDial.Item { Label = "Save for later", Sub = "Keeps your drawing at the sign, nothing is paid", Icon = "clipboard", Pick = () => LeaveBuild() },
            });
        }

        public void EndBuild(bool keep)
        {
            var lot = buildLot; if (lot == null) return;
            if (keep && buildBill > 0 && !CanBuy(Save, buildBill)) { Toast(ShortBy(Save, buildBill), true); return; }
            if (keep) { if (buildBill > 0) PayBusiness(buildBill, lot.Deep ? "Inner vault" : "Your home on " + lot.Name); else if (buildBill < 0) Earn(-buildBill, "Sold building pieces"); buildPlan.Write(buildSave); buildSave.spent += buildBill; }
            buildSave.draft = ""; if (!keep) buildPlan.Read(buildPaid); lot.Plan = buildPlan; if (!keep) StandHome(lot, buildPlan); CloseBuildScreen(); buildLot = null; buildPeek = false; if (!lot.Deep) { HomeSigns(lot); SettleBuiltCars(lot); } if (!Shooting) Save.Write(); if (keep && !buildSave.Empty) { Sfx("jingle_skill", 0.5f); Toast(lot.Deep ? "Your inner vault is ready. Walk right in." : "Your home is ready. Walk right in."); }
        }
        /// Puts the drawing away unpaid. What stands there is what you paid for.
        void LeaveBuild()
        {
            var lot = buildLot; if (lot == null) return; bool same = buildUndo.Count == 0 && buildBill == 0; lot.Plan = NewPlan(lot).Read(buildPaid); if (!same) StandHome(lot, lot.Plan); else buildSave.draft = ""; CloseBuildScreen(); buildLot = null; buildPeek = false; if (!lot.Deep) { HomeSigns(lot); SettleBuiltCars(lot); } if (!Shooting) Save.Write(); if (!same) Toast(lot.Deep ? "Your drawing is waiting on the board." : "Your drawing is waiting at the sign.");
        }

        // ---------- Step inside ----------

        /// Down to eye level, in the middle of what you're looking at.
        public void StepInsideHome()
        {
            var v = buildLot.Look.V; var q = v.Local(buildFocus); int l = buildLevel; int bx = -1, bz = 0; float best = 1e9f;
            for (int pass = 0; pass < 2 && bx < 0; pass++, l = 0) for (int x = 1; x + 1 < buildPlan.NX; x++) for (int z = 1; z + 1 < buildPlan.NZ; z++)
                    {
                        bool ok = true; for (int i = -1; i <= 1 && ok; i++) for (int k = -1; k <= 1 && ok; k++) ok = buildPlan.HasFloor(l, x + i, z + k) && buildPlan.Inside(l, x + i, z + k) && buildPlan.Room[l, x + i, z + k] == buildPlan.Room[l, x, z] && buildPlan.StairOver(l, x + i, z + k) == null; if (!ok) continue;
                        float d = (new Vector2(buildPlan.X(x + 0.5f), buildPlan.Z(z + 0.5f)) - q).sqrMagnitude; if (d < best) { best = d; bx = x; bz = z; if (pass > 0) buildLevel = 0; }
                    }
            CloseBuildScreen(); buildPeek = true; buildRoof = false;
            if (bx >= 0) { var at = new Vector2(buildPlan.X(bx + 0.5f), buildPlan.Z(bz + 0.5f)); You.Place(v.Board(at, HomePlan.FloorY(buildLevel) + 0.1f), Rig.Yaw = buildYaw); } else Toast("Close a room off with four walls to step into it. For now, have a look from the street.");
            Rig.ShoulderFrom(buildYaw); Rig.Snap(); PeekButton();
        }
        void PeekButton()
        {
            buildUi = Ui.Rect("Back to building", Hud.Root); Ui.Stretch(buildUi); var safe = Hud.SafeArea(buildUi); BuildButton(safe, "Keep building", "hammer", Hud.Gold, new Vector2(0.5f, 1), new Vector2(0, -92), 112, () => { Destroy(buildUi.gameObject); int l = Vessel.Here == buildLot.Look.V ? Mathf.Clamp(Mathf.FloorToInt((ParkingGarage.FootY + 0.6f) / HomePlan.Story), 0, HomePlan.Levels - 1) : 0; var me = You.transform.position; WaitForBuild(buildLot); buildLevel = l; buildFocus = me; buildYaw = Rig.Yaw; ClampFocus(); OpenBuildScreen(); });
        }

        void BuildTick()
        {
            if (buildPeek)
            {
                // Walked or driven off: the drawing goes back to the sign.
                if (InCar || (buildLot.Deep ? ShopIn != Vault || garageRide : Inside) || InTower || buildLot.Look.V.Far(You.transform.position) > 45) { LeaveBuild(); return; }
                if (buildUi != null) { bool show = !Hud.Busy; if (buildUi.gameObject.activeSelf != show) buildUi.gameObject.SetActive(show); } return;
            }
            if (!Hud.StickAway) { Hud.SetGameUi(true); Hud.ShowCorner(false); } Rig.Mode = CameraRig.View.Scope; BuildCamera(); if (buildUi != null) { bool show = !Hud.Busy; if (buildUi.gameObject.activeSelf != show) buildUi.gameObject.SetActive(show); }
        }

        // ---------- The view from above ----------

        void ClampFocus() { var q = buildLot.Root.InverseTransformPoint(buildFocus); q.x = Mathf.Clamp(q.x, -buildLot.NX * 0.25f - 2, buildLot.NX * 0.25f + 2); q.z = Mathf.Clamp(q.z, -2, buildLot.NZ * 0.5f + 2); q.y = 0; buildFocus = buildLot.Root.TransformPoint(q); }
        float buildUp, buildNear;
        void BuildCamera()
        {
            if (belowOn && belowStage != null) { BelowCamera(); return; }
            buildPitch = Mathf.Clamp(buildPitch, 22, 88); buildFar = Mathf.Clamp(buildFar, 9, 62); buildUp = Mathf.MoveTowards(buildUp, HomePlan.FloorY(buildLevel), Time.unscaledDeltaTime * 14); var rot = Quaternion.Euler(buildPitch, buildYaw, 0); var look = buildFocus + Vector3.up * (buildUp + 0.8f);
            Rig.Cam.transform.SetPositionAndRotation(look - rot * Vector3.forward * buildFar, rot); Rig.Focus = buildFocus; Rig.Cam.nearClipPlane = Mathf.Max(0.3f, buildFar - 27);      // looks through a building across the street that's in the way
            if (Rig.Cam.fieldOfView != 42) Rig.Cam.fieldOfView = 42;
        }

        // ---------- Fingers ----------

        int stroke;                 // 0 none, 1 drawing with a tool, 2 turning the view, 3 moving a piece, 4 two fingers
        Vector2 strokeAt, strokeLast; Vector3 strokeFrom; float buildPinch, buildTwist; Vector2 buildMid; BuiltGap movingGap, movingNew; bool strokeOk; BuiltStair ghostStair; BuiltLift ghostLift; int ghostRamp; BuiltGap ghostGap; (bool z, int at, int a, int b) ghostWall; RectInt ghostRect;

        void BuildInput()
        {
            if (Hud.Busy) { stroke = 0; HideGhost(); return; } if (belowOn) { BelowInput(); return; }
            if (Input.touchCount >= 2)
            {
                Vector2 a = Input.GetTouch(0).position, b = Input.GetTouch(1).position, mid = (a + b) / 2; float pinch = Mathf.Max(10, Vector2.Distance(a, b)), twist = Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg;
                if (stroke != 4) { stroke = 4; HideGhost(); movingGap = null; }
                else { buildFar *= Mathf.Clamp(buildPinch / pinch, 0.8f, 1.25f); buildYaw += Mathf.DeltaAngle(buildTwist, twist); PanBuild(mid - buildMid); }
                buildPinch = pinch; buildTwist = twist; buildMid = mid; return;
            }
            Vector2 pos; bool down, up;
            if (Input.touchCount == 1) { var t = Input.GetTouch(0); pos = t.position; down = t.phase == TouchPhase.Began; up = t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled; } else { pos = Input.mousePosition; down = Input.GetMouseButtonDown(0); up = Input.GetMouseButtonUp(0); float wheel = Input.mouseScrollDelta.y; if (Mathf.Abs(wheel) > 0.01f) buildFar *= 1 - wheel * 0.08f; }
            if (stroke == 4) { if (Input.touchCount == 0) stroke = 0; return; }
            if (down) { if (!Hud.OverUi(pos)) BuildDown(pos); return; }
            if (stroke == 0) return; if (up) { BuildDrag(pos); BuildUp(pos); return; }
            if (Input.touchCount == 0 && !Input.GetMouseButton(0)) { stroke = 0; HideGhost(); return; }
            BuildDrag(pos);
        }
        void PanBuild(Vector2 d) { float m = buildFar * 0.77f / Screen.height; var turn = Quaternion.Euler(0, buildYaw, 0); buildFocus -= turn * new Vector3(d.x * m, 0, d.y * m / Mathf.Max(0.5f, Mathf.Sin(buildPitch * Mathf.Deg2Rad))); ClampFocus(); }
        static float TapSlop => Screen.dpi * 0.08f + 8;

        public void BuildDown(Vector2 pos)
        {
            strokeAt = strokeLast = pos; movingGap = null; strokeOk = false; if (!OnFloor(pos, out strokeFrom)) { stroke = 2; return; }
            if (buildTool == BuildTool.Hand || buildTool == BuildTool.Paint) { var hit = PickAt(pos); if (hit.Gap != null && buildTool == BuildTool.Hand) { stroke = 3; movingGap = hit.Gap; movingNew = hit.Gap.Copy(); } else stroke = 2; return; }
            if (buildTool != BuildTool.Take && !OnBuildable(strokeFrom, buildTool == BuildTool.Ramp ? 3 : 1)) { stroke = 2; return; }      // off the lot: turns the view
            stroke = 1; BuildDrag(pos);
        }

        bool OnBuildable(Vector3 p, float pad) => p.x > buildPlan.X(HomePlan.Side) - pad && p.x < buildPlan.X(buildPlan.NX - HomePlan.Side) + pad && p.z > buildPlan.Z(buildPlan.FrontLine) - pad && p.z < buildPlan.Z(buildPlan.NZ - HomePlan.Side) + pad;
        bool strokeEdge;            // the finger went past the lot line

        public void BuildDrag(Vector2 pos)
        {
            var step = pos - strokeLast; strokeLast = pos; bool moved = (pos - strokeAt).magnitude > TapSlop; if (stroke == 2) { if (moved) { float s = 1080f / Mathf.Max(1, Screen.height); buildYaw += step.x * 0.2f * s; buildPitch -= step.y * 0.12f * s; } return; }
            if (!OnFloor(pos, out var at)) return;
            if (stroke == 3) { if (!moved) return; if (SnapGap(pos, movingNew.k, movingGap, out var g)) { movingNew = g; g.f = movingGap.f; g.d = movingGap.d; } strokeOk = buildPlan.GapNo(movingNew, movingGap) == null; ShowGap(movingNew, strokeOk); return; }
            if (stroke != 1) return;
            int Gx(Vector3 p) => Mathf.Clamp(Mathf.RoundToInt(p.x / HomePlan.Cell + buildPlan.NX * 0.5f), HomePlan.Side, buildPlan.NX - HomePlan.Side); int Gz(Vector3 p) => Mathf.Clamp(Mathf.RoundToInt(p.z / HomePlan.Cell), buildPlan.FrontLine, buildPlan.NZ - HomePlan.Side);
            int x0 = Gx(strokeFrom), z0 = Gz(strokeFrom), x1 = Gx(at), z1 = Gz(at);
            strokeEdge = moved && !OnBuildable(at, 0.3f);
            switch (buildTool)
            {
                case BuildTool.Room: case BuildTool.Floor: case BuildTool.Take:
                    if (!moved) { strokeOk = false; if (buildTool == BuildTool.Take) ShowDoomed(PickAt(pos)); else HideGhost(); break; }      // a tap never puts anything down
                    ghostRect = new RectInt(Mathf.Min(x0, x1), Mathf.Min(z0, z1), Mathf.Abs(x1 - x0), Mathf.Abs(z1 - z0)); int least = buildTool == BuildTool.Room ? 4 : 1; strokeOk = ghostRect.width >= least && ghostRect.height >= least && (buildTool == BuildTool.Take || UpNo(ghostRect) == null); ShowRect(ghostRect, strokeOk && buildTool != BuildTool.Take, buildTool == BuildTool.Room); break;
                case BuildTool.Wall:
                    bool z = Mathf.Abs(z1 - z0) > Mathf.Abs(x1 - x0); ghostWall = z ? (true, x0, Mathf.Min(z0, z1), Mathf.Max(z0, z1)) : (false, z0, Mathf.Min(x0, x1), Mathf.Max(x0, x1)); strokeOk = moved && ghostWall.b > ghostWall.a; if (strokeOk) ShowWall(ghostWall); else HideGhost(); break;
                case BuildTool.Gap:
                    if (!moved && (PickAt(pos) is var on) && (on.Gap != null || !on.Wall)) { strokeOk = false; HideGhost(); break; }
                    if (SnapGap(pos, buildGap, null, out ghostGap)) { ghostGap.f = buildFrame; ghostGap.d = buildLeaf; strokeOk = buildPlan.GapNo(ghostGap) == null; ShowGap(ghostGap, strokeOk); } else { strokeOk = false; HideGhost(); } break;
                case BuildTool.Stairs: if (!moved && PickAt(pos).Stair != null) { strokeOk = false; HideGhost(); break; } ghostStair = FitStairs(at); strokeOk = buildPlan.StairNo(ghostStair, true) == null; ShowStairs(ghostStair, strokeOk); break;
                case BuildTool.Fix: if (moved) { ghostFix = FitFix(at); strokeOk = buildPlan.FixNo(ghostFix, buildPlan.Fixes.Find(f => f.k == buildFix)) == null; ShowFix(ghostFix, strokeOk); } else { strokeOk = false; HideGhost(); } break;
                case BuildTool.Lift: ghostLift = FitLift(at); strokeOk = buildPlan.LiftNo(ghostLift) == null; ShowLift(ghostLift, strokeOk); break;
                case BuildTool.Ramp: ghostRamp = buildPlan.FitRamp(Mathf.RoundToInt(at.x / HomePlan.Cell + buildPlan.NX * 0.5f)); strokeOk = buildPlan.RampNo(ghostRamp) == null; ShowRamp(ghostRamp, strokeOk); break;
            }
        }

        public void BuildUp(Vector2 pos)
        {
            int was = stroke; stroke = 0; bool moved = (pos - strokeAt).magnitude > TapSlop; HideGhost(); var like = new HomePlan.Edge { O = (byte)buildClad, P = (byte)buildPaint, Q = (byte)buildPaint };
            if (was == 3) { if (moved) { if (strokeOk && (movingNew.at != movingGap.at || movingNew.m != movingGap.m || movingNew.z != movingGap.z)) { Remember(); buildPlan.Gaps.Remove(movingGap); buildPlan.Gaps.Add(movingNew); buildPlan.Clean(); if (BuildChanged()) Sfx("wood_drop", 0.4f); } else if (!strokeOk) No(buildPlan.GapNo(movingNew, movingGap)); } else PieceDial(PickAt(pos)); return; }
            if (was == 2) { if (moved) return; var hit = PickAt(pos); if (buildTool == BuildTool.Paint) PaintAt(hit); else if (hit.Any) PieceDial(hit); else if (buildTool != BuildTool.Hand) No("Build inside the yellow line"); return; }
            if (was != 1) return;
            if (buildTool == BuildTool.Take && !moved) { TakeOut(PickAt(pos)); return; }
            // Tapping something that's there already is about that piece, whatever you were about to put down.
            if (!moved && !strokeOk) { var hit = PickAt(pos); if (hit.Any) { PieceDial(hit); return; } if (buildTool < BuildTool.Ramp && buildTool != BuildTool.Stairs || buildTool == BuildTool.Fix) { No(buildTool == BuildTool.Fix ? "Drag it to a wall and let go" : buildTool == BuildTool.Wall ? "Drag a line to draw a wall" : buildTool == BuildTool.Gap ? "Put it on a wall" : "Drag a box to draw it"); return; } }
            if (!strokeOk) { No(buildTool == BuildTool.Fix ? buildPlan.FixNo(ghostFix, buildPlan.Fixes.Find(f => f.k == buildFix)) : buildTool == BuildTool.Ramp ? buildPlan.RampNo(ghostRamp) : buildTool == BuildTool.Lift ? buildPlan.LiftNo(ghostLift) : buildTool == BuildTool.Gap ? (ghostGap == null ? "Put it on a wall" : buildPlan.GapNo(ghostGap)) : buildTool == BuildTool.Stairs ? buildPlan.StairNo(ghostStair, true) : buildTool == BuildTool.Wall ? "Drag to draw a wall" : UpNo(ghostRect) ?? "Drag a bigger box"); return; }
            Remember(); string sound = "wood_drop";
            switch (buildTool)
            {
                case BuildTool.Room: buildPlan.AddRoom(buildLevel, ghostRect, buildFloor, like); break;
                case BuildTool.Floor: buildPlan.Floor(buildLevel, ghostRect, buildFloor, true); break;
                case BuildTool.Take: buildPlan.TakeAll(buildLevel, ghostRect); TakeBelow(ghostRect); buildPlan.Unheld(); sound = "wood_break"; break;
                case BuildTool.Wall: buildPlan.AddWall(buildLevel, ghostWall.z, ghostWall.at, ghostWall.a, ghostWall.b, like); break;
                case BuildTool.Gap: buildPlan.Gaps.Add(ghostGap); buildPlan.Clean(); sound = "impactGlass_light_001"; break;
                case BuildTool.Stairs: ghostStair.f = buildFloor; buildPlan.AddStairs(ghostStair, buildFloor, like); break;
                case BuildTool.Fix: buildPlan.Fixes.RemoveAll(f => f.k == buildFix); buildPlan.Fixes.Add(ghostFix); buildPlan.Clean(); break;
                case BuildTool.Lift: buildPlan.Lift = ghostLift; buildPlan.Clean(); break;
                case BuildTool.Ramp: buildPlan.Ramp = ghostRamp + 1; buildPlan.Clean(); sound = "metal_hit"; break;
            }
            if (BuildChanged()) Sfx(sound, 0.4f); if (buildTool == BuildTool.Stairs || buildTool >= BuildTool.Ramp) PickTool(BuildTool.Hand);
        }
        void No(string why) { Sfx("ui_error_004", 0.35f); if (why != null) Toast(why + ".", true); }
        /// Upstairs something has to be under it.
        string UpNo(RectInt r)
        {
            if (buildPlan.Deep) return null;
            if (buildLevel == 0) return buildPlan.Ramp > 0 && buildPlan.RampCells.Overlaps(r) ? "The ramp is in the way" : null; for (int x = r.xMin; x < r.xMax; x++) for (int z = r.yMin; z < r.yMax; z++) if (buildPlan.Inside(buildLevel - 1, x, z)) return null; return "Up here it has to rest on a room below";
        }

        // ---------- What's under your finger ----------

        /// The spot on this story's floor under the finger, in the lot's own meters.
        bool OnFloor(Vector2 pos, out Vector3 at)
        {
            var ray = Rig.Cam.ScreenPointToRay(pos); at = default; float y = HomePlan.FloorY(buildLevel); if (ray.direction.y > -0.02f) return false; float t = (y - ray.origin.y) / ray.direction.y; if (t <= 0 || t > 300) return false; at = buildLot.Root.InverseTransformPoint(ray.GetPoint(t)); return true;
        }

        BuiltFix ghostFix; int buildFix;
        public class BuildHit { public BuiltGap Gap; public BuiltStair Stair; public BuiltFix Fix; public bool Wall, Floor, Z, Ramp, Lift; public int At, A, B, U, Side, X, Zc; public bool Any => Gap != null || Stair != null || Fix != null || Wall || Floor || Ramp || Lift; }

        BuildHit PickAt(Vector2 pos)
        {
            var hit = new BuildHit(); var ray = Rig.Cam.ScreenPointToRay(pos); Vector3 o = buildLot.Root.InverseTransformPoint(ray.origin), d = buildLot.Root.InverseTransformDirection(ray.direction); float F = HomePlan.FloorY(buildLevel), best = 1e9f; if (OnFloor(pos, out var fl)) { best = (fl - o).magnitude; int x = Mathf.FloorToInt(fl.x / HomePlan.Cell + buildPlan.NX * 0.5f), z = Mathf.FloorToInt(fl.z / HomePlan.Cell); hit.X = x; hit.Zc = z; hit.Floor = buildPlan.Ok(buildLevel, x, z) && buildPlan.Slab[buildLevel, x, z] > 0; hit.Stair = buildPlan.StairOver(buildLevel, x, z); hit.Ramp = buildLevel == 0 && buildPlan.Ramp > 0 && buildPlan.RampCells.Contains(new Vector2Int(x, z)); }
            if (buildPlan.Lift != null && buildPlan.LiftAt[buildLevel]) { var r = HomePlan.Foot(buildPlan.Lift); if (RayBox(o, d, new Vector3(buildPlan.X(r.xMin), F, buildPlan.Z(r.yMin)), new Vector3(buildPlan.X(r.xMax), F + HomePlan.Story, buildPlan.Z(r.yMax)), out float t) && t < best) { best = t; hit.Lift = true; hit.Floor = hit.Ramp = false; hit.Stair = null; } }
            if (buildPlan.Deep) foreach (var f in buildPlan.Fixes) if (!f.off && buildPlan.Ups[f.k] > 0) { var r = HomePlan.Foot(f); if (RayBox(o, d, new Vector3(buildPlan.X(r.xMin), F, buildPlan.Z(r.yMin)), new Vector3(buildPlan.X(r.xMax), F + 2.3f, buildPlan.Z(r.yMax)), out float t) && t < best) { best = t; hit.Fix = f; hit.Lift = hit.Floor = false; } }
            const float T = HomePlan.T + 0.04f;
            foreach (var (z, at, a, b) in buildPlan.Runs(buildLevel))
            {
                float line = z ? buildPlan.X(at) : buildPlan.Z(at), u0 = z ? buildPlan.Z(a) : buildPlan.X(a), u1 = z ? buildPlan.Z(b) : buildPlan.X(b); var lo = z ? new Vector3(line - T, F, u0) : new Vector3(u0, F, line - T); var hi = z ? new Vector3(line + T, F + HomePlan.Story, u1) : new Vector3(u1, F + HomePlan.Story, line + T); if (!RayBox(o, d, lo, hi, out float t) || t >= best) continue;
                best = t; hit.Lift = hit.Ramp = false; hit.Fix = null; var p = o + d * t; float u = z ? p.z : p.x + buildPlan.NX * 0.25f; hit.Wall = true; hit.Floor = false; hit.Stair = null; hit.Z = z; hit.At = at; hit.A = a; hit.B = b; hit.U = Mathf.Clamp(Mathf.FloorToInt(u * 2), a, b - 1); hit.Side = (z ? o.x : o.z) > line ? 1 : 0; hit.Gap = null;
                foreach (var g in buildPlan.Gaps) if (g.l == buildLevel && g.z == z && g.at == at) { HomePlan.Span(g, out float s0, out float s1); if (u > s0 - 0.12f && u < s1 + 0.12f) hit.Gap = g; }
            }
            return hit;
        }
        static bool RayBox(Vector3 o, Vector3 d, Vector3 lo, Vector3 hi, out float t)
        {
            float a = 0, b = 1e9f; t = 0; for (int i = 0; i < 3; i++) { if (Mathf.Abs(d[i]) < 1e-6f) { if (o[i] < lo[i] || o[i] > hi[i]) return false; continue; } float p = (lo[i] - o[i]) / d[i], q = (hi[i] - o[i]) / d[i]; if (p > q) (p, q) = (q, p); a = Mathf.Max(a, p); b = Mathf.Min(b, q); if (a > b) return false; } t = a; return true;
        }

        /// The place on a wall nearest the finger where this door or window fits.
        bool SnapGap(Vector2 pos, int kind, BuiltGap but, out BuiltGap got)
        {
            got = null; var hit = PickAt(pos); bool z; int at; float u;
            if (hit.Wall) { z = hit.Z; at = hit.At; u = hit.U * 0.5f + 0.25f; if (OnFloor(pos, out var f0)) { var ray = Rig.Cam.ScreenPointToRay(pos); Vector3 o = buildLot.Root.InverseTransformPoint(ray.origin), d = buildLot.Root.InverseTransformDirection(ray.direction); float line = z ? buildPlan.X(at) : buildPlan.Z(at), t = z ? (line - o.x) / d.x : (line - o.z) / d.z; if (t > 0 && t < 400) { var p = o + d * t; if (p.y > HomePlan.FloorY(buildLevel) - 1 && p.y < HomePlan.FloorY(buildLevel) + 4) u = z ? p.z : p.x + buildPlan.NX * 0.25f; } } }
            else
            {
                if (!OnFloor(pos, out var f)) return false; float best = 2.2f; z = false; at = 0; u = 0; bool any = false; float fx = f.x + buildPlan.NX * 0.25f;
                foreach (var (rz, ra, a, b) in buildPlan.Runs(buildLevel)) { float along = Mathf.Clamp(rz ? f.z : fx, a * 0.5f, b * 0.5f), dist = new Vector2((rz ? fx : f.z) - ra * 0.5f, (rz ? f.z : fx) - along).magnitude; if (dist < best) { best = dist; z = rz; at = ra; u = along; any = true; } }
                if (!any) return false;
            }
            int m = Mathf.RoundToInt(u * 4); for (int i = 0; i <= 10; i++) foreach (int s in new[] { 1, -1 }) { var g = new BuiltGap { l = buildLevel, z = z, at = at, m = m + i * s, k = kind }; got ??= g; if (buildPlan.GapNo(g, but) == null) { got = g; return true; } }
            return true;
        }

        /// Stairs under the finger, turned the way you chose; when that doesn't fit, whichever way does.
        BuiltStair FitStairs(Vector3 at)
        {
            BuiltStair first = null; for (int i = 0; i < 4; i++) { var s = new BuiltStair { l = buildLevel, t = (buildTurn + i) & 3 }; var r = HomePlan.Foot(s); s.x = Mathf.RoundToInt(at.x / HomePlan.Cell + buildPlan.NX * 0.5f - r.width / 2f); s.z = Mathf.RoundToInt(at.z / HomePlan.Cell - r.height / 2f); first ??= s; for (int n = 0; n < 9; n++) { var c = s.Copy(); c.x += n % 3 == 1 ? 1 : n % 3 == 2 ? -1 : 0; c.z += n / 3 == 1 ? 1 : n / 3 == 2 ? -1 : 0; if (buildPlan.StairNo(c, true) == null) return c; } }
            return first;
        }

        // ---------- What a tap does ----------

        void TakeOut(BuildHit hit)
        {
            if (!hit.Any) { No(buildPlan.Deep ? "Nothing to delete there" : "Nothing to delete there on this story"); return; } string stays = Stays(hit); if (stays != null) { No(stays); return; } Remember();
            if (hit.Fix != null) { hit.Fix.off = true; if (BuildChanged()) { Sfx("wood_break", 0.35f); Toast(VaultUp.All[hit.Fix.k].Name + " is put away. It's yours for good: put it back from Pieces any time."); } return; }
            if (hit.Gap != null) { buildPlan.Gaps.Remove(hit.Gap); buildPlan.Clean(); } else if (hit.Stair != null) { buildPlan.Stairs.Remove(hit.Stair); buildPlan.Clean(); } else if (hit.Lift) buildPlan.Lift = null; else if (hit.Ramp) buildPlan.Ramp = 0; else if (hit.Wall) buildPlan.TakeWall(buildLevel, hit.Z, hit.At, hit.A, hit.B);
            else buildPlan.TakeRoom(buildLevel, hit.X, hit.Zc);
            if (hit.Lift || hit.Ramp) buildPlan.Clean(); if (BuildChanged()) Sfx("wood_break", 0.35f);
        }
        /// What can't go: the vault's hall with its elevator, the big door, and walls with rock behind them.
        string Stays(BuildHit hit)
        {
            if (!buildPlan.Deep) return null; if (hit.Lift) return "The elevator stays in the hall"; if (hit.Gap != null) return hit.Gap.k == HomePlan.RoundDoor ? "The big door always stays" : hit.Gap.at == HomePlan.Hall.yMin && !hit.Gap.z ? "That's the way in" : null;
            if (hit.Fix != null) return null; if (hit.Wall) { var lo = buildPlan.Beside(hit.Z, hit.At, hit.U, 0); var hi = buildPlan.Beside(hit.Z, hit.At, hit.U, 1); bool In(int x, int z) => buildPlan.Ok(0, x, z) && buildPlan.Slab[0, x, z] > 0; if (HomePlan.Hall.Contains(new Vector2Int(lo.x, lo.z)) || HomePlan.Hall.Contains(new Vector2Int(hi.x, hi.z))) return "The hall always stays"; return In(lo.x, lo.z) && In(hi.x, hi.z) ? null : "There's rock behind that wall. Drag a room there to dig it out"; }
            return hit.Floor && HomePlan.Hall.Contains(new Vector2Int(hit.X, hit.Zc)) ? "The hall always stays" : null;
        }
        /// The upgrade under the finger, its back to the nearest wall; else the way you turned it.
        BuiltFix FitFix(Vector3 at)
        {
            BuiltFix first = null, best = null; float most = 1e9f; var but = buildPlan.Fixes.Find(f => f.k == buildFix); for (int i = 0; i < 4; i++) { var s = new BuiltFix { k = buildFix, t = (buildTurn + i) & 3 }; var r = HomePlan.Foot(s); int x0 = Mathf.RoundToInt(at.x / HomePlan.Cell + buildPlan.NX * 0.5f - r.width / 2f), z0 = Mathf.RoundToInt(at.z / HomePlan.Cell - r.height / 2f); s.x = x0; s.z = z0; first ??= s; for (int dx = -4; dx <= 4; dx++) for (int dz = -4; dz <= 4; dz++) { var c = s.Copy(); c.x += dx; c.z += dz; float far = new Vector2(dx, dz).magnitude - (buildPlan.Against(c) ? 3.2f : 0) + i * 0.35f; if (far < most && buildPlan.FixNo(c, but) == null) { most = far; best = c; } } }
            return best ?? first;
        }
        void ShowFix(BuiltFix f, bool ok)
        {
            var r = HomePlan.Foot(f); float F = HomePlan.FloorY(0), x0 = buildPlan.X(r.xMin), x1 = buildPlan.X(r.xMax), z0 = buildPlan.Z(r.yMin), z1 = buildPlan.Z(r.yMax), xm = (x0 + x1) / 2, zm = (z0 + z1) / 2, w = x1 - x0, d = z1 - z0; var ahead = f.t == 0 ? V3(0, 0, -1) : f.t == 1 ? V3(-1, 0, 0) : f.t == 2 ? V3(0, 0, 1) : V3(1, 0, 0); var lip = V3(xm, F + 0.05f, zm) + ahead * ((f.t & 1) == 0 ? d / 2 + 0.3f : w / 2 + 0.3f);
            Ghost(ok, VaultUp.All[f.k].Name, (V3(xm, F + 1.1f, zm), V3(w, 2.2f, d), true), (V3(xm, F + 0.04f, zm), V3(w + 0.1f, 0.08f, d + 0.1f), false), (V3(xm, F + 2.22f, zm), V3(w + 0.06f, 0.06f, d + 0.06f), false), (lip, (f.t & 1) == 0 ? V3(w * 0.6f, 0.06f, 0.12f) : V3(0.12f, 0.06f, d * 0.6f), false));
        }
        /// A box drawn round the elevator, or over most of the ramp, takes those as well.
        void TakeBelow(RectInt r)
        {
            if (buildPlan.Lift != null && buildPlan.LiftAt[buildLevel]) { var f = HomePlan.Foot(buildPlan.Lift); if (r.Contains(new Vector2Int(f.xMin + f.width / 2, f.yMin + f.height / 2))) buildPlan.Lift = null; }
            if (buildLevel == 0 && buildPlan.Ramp > 0) { var f = buildPlan.RampCells; int w = Mathf.Min(r.xMax, f.xMax) - Mathf.Max(r.xMin, f.xMin), d = Mathf.Min(r.yMax, f.yMax) - Mathf.Max(r.yMin, f.yMin); if (w > 0 && d > 0 && w * d * 2 > f.width * f.height) buildPlan.Ramp = 0; }
            buildPlan.Clean();
        }

        /// The elevator under the finger, its doors the way you turned it; when that doesn't fit, whichever way does.
        BuiltLift FitLift(Vector3 at)
        {
            BuiltLift first = null; for (int i = 0; i < 4; i++) { var s = new BuiltLift { t = (buildTurn + i) & 3 }; var r = HomePlan.Foot(s); s.x = Mathf.RoundToInt(at.x / HomePlan.Cell + buildPlan.NX * 0.5f - r.width / 2f); s.z = Mathf.RoundToInt(at.z / HomePlan.Cell - r.height / 2f); first ??= s; for (int n = 0; n < 25; n++) { var c = s.Copy(); int a = n % 5, b = n / 5; c.x += (a + 1) / 2 * (a % 2 == 0 ? -1 : 1); c.z += (b + 1) / 2 * (b % 2 == 0 ? -1 : 1); if (buildPlan.LiftNo(c) == null) return c; } }
            return first;
        }

        /// Red round what goes if you let go now.
        void ShowDoomed(BuildHit hit)
        {
            if (buildPlan.Deep && Stays(hit) != null) { HideGhost(); return; } if (hit.Fix != null) { ShowFix(hit.Fix, false); return; }
            if (hit.Gap != null) ShowGap(hit.Gap, false); else if (hit.Stair != null) ShowStairs(hit.Stair, false); else if (hit.Lift) ShowLift(buildPlan.Lift, false); else if (hit.Ramp) ShowRamp(buildPlan.Ramp - 1, false); else if (hit.Wall) ShowWall((hit.Z, hit.At, hit.A, hit.B), false);
            else if (hit.Floor) { float F = HomePlan.FloorY(buildLevel); int room = buildPlan.Room[buildLevel, hit.X, hit.Zc]; if (room == 0) { Ghost(false, "Patio", (V3(buildPlan.X(hit.X) + 0.25f, F + 0.06f, buildPlan.Z(hit.Zc) + 0.25f), V3(1, 0.04f, 1), true)); return; } var list = new List<(Vector3, Vector3, bool)>();
                foreach (var (r, _) in buildPlan.Areas((x, z) => buildPlan.Room[buildLevel, x, z] == room ? 1 : 0))
                {
                    float x0 = buildPlan.X(r.xMin) - 0.12f, x1 = buildPlan.X(r.xMax) + 0.12f, z0 = buildPlan.Z(r.yMin) - 0.12f, z1 = buildPlan.Z(r.yMax) + 0.12f, top = F + HomePlan.Story; list.Add((V3((x0 + x1) / 2, (F + top) / 2, (z0 + z1) / 2), V3(x1 - x0, top - F, z1 - z0), true));
                    foreach (float z in new[] { z0, z1 }) list.Add((V3((x0 + x1) / 2, top, z), V3(x1 - x0 + 0.12f, 0.12f, 0.12f), false)); foreach (float x in new[] { x0, x1 }) list.Add((V3(x, top, (z0 + z1) / 2), V3(0.12f, 0.12f, z1 - z0), false));
                }
                Ghost(false, "This room", list.ToArray()); }
            else HideGhost();
        }

        void PaintAt(BuildHit hit)
        {
            if (paintWhat == 3 || paintWhat == 4) { if (hit.Gap == null && !paintAll) { No(paintWhat == 3 ? "Tap a door or window" : "Tap a door"); return; } }
            else if (paintWhat == 2 ? !hit.Floor && !paintAll : !hit.Wall && !paintAll) { No(paintWhat == 2 ? "Tap a floor" : "Tap a wall"); return; }
            Remember();
            if (paintWhat < 2) { for (int l = 0; l < HomePlan.Levels; l++) foreach (var (z, at, a, b) in buildPlan.Runs(l)) if (paintAll || l == buildLevel && z == hit.Z && at == hit.At && a == hit.A) buildPlan.Paint(l, z, at, a, b, paintAll ? 2 : paintWhat == 0 && buildPlan.Inside(l, buildPlan.Beside(z, at, hit.U, hit.Side).x, buildPlan.Beside(z, at, hit.U, hit.Side).z) || paintWhat == 1 && !buildPlan.Inside(l, buildPlan.Beside(z, at, hit.U, hit.Side).x, buildPlan.Beside(z, at, hit.U, hit.Side).z) ? 1 - hit.Side : hit.Side, paintWhat == 0 ? buildClad : -1, paintWhat == 1 ? buildPaint : -1); }
            else if (paintWhat == 2) { if (paintAll) { for (int l = 0; l < HomePlan.Levels; l++) for (int x = 0; x < buildPlan.NX; x++) for (int z = 0; z < buildPlan.NZ; z++) if (buildPlan.Slab[l, x, z] > 0 && buildPlan.Inside(l, x, z)) buildPlan.Slab[l, x, z] = (byte)(buildFloor + 1); foreach (var s in buildPlan.Stairs) s.f = buildFloor; } else buildPlan.PaintFloor(buildLevel, hit.X, hit.Zc, buildFloor); }
            else foreach (var g in buildPlan.Gaps) if (paintAll || g == hit.Gap) { if (paintWhat == 3) g.f = buildFrame; else g.d = buildLeaf; }
            if (BuildChanged()) Sfx("ui_drop_002", 0.5f);
        }

        /// Everything you can do with the piece you tapped.
        void PieceDial(BuildHit hit)
        {
            var list = new List<RadialDial.Item>(); void Add(string label, string icon, string sub, Action pick, Func<Transform, GameObject> model = null, string key = null) => list.Add(new RadialDial.Item { Label = label, Icon = icon, Sub = sub, Pick = pick, Model = model, ModelKey = key });
            if (buildPlan.Deep && hit.Fix != null)
            {
                int k = hit.Fix.k, lv = buildPlan.Ups[k]; var u = VaultUp.All[k]; Add("Put it away", "wastebasket", "It stays yours. Put it back any time", () => TakeOut(hit)); list[0].Tint = Hud.Coral; Add("Move or turn it", "right-arrow", "Drag it to another wall", () => { buildFix = k; buildTurn = hit.Fix.t; PickTool(BuildTool.Fix); });
                if (lv < 3) Add(u.Levels[lv], null, u.Does[lv], () => BuyVaultUp(k), g => VaultUpModel(g, k, lv + 1), "vaultup-" + k + "-" + (lv + 1)); if (lv < 3) { list[2].Tag = "$" + u.Price[lv].ToString("N0"); list[2].Enabled = CanBuy(Save, u.Price[lv]); } Hud.OpenDial(u.Name + " · " + u.Levels[lv - 1], list); return;
            }
            string stays = Stays(hit); if (stays != null && !hit.Wall && !hit.Floor) { if (hit.Gap != null && hit.Gap.k == HomePlan.RoundDoor && buildPlan.Ups[VaultUp.Door] < 3) { OpenVaultUps(); return; } No(stays); return; }
            string title; bool inside = hit.Floor && buildPlan.Inside(buildLevel, hit.X, hit.Zc); if (stays == null) Add(hit.Gap != null ? HomePlan.Kinds[hit.Gap.k].Door ? "Delete door" : "Delete window" : hit.Stair != null ? "Delete stairs" : hit.Lift ? "Delete elevator" : hit.Ramp ? "Delete ramp" : hit.Wall ? "Delete wall" : inside ? "Delete room" : "Delete patio", "wastebasket", hit.Ramp ? "The garage under your home goes with it. Your cars wait at the curb" : inside && !hit.Lift ? "The floor, its walls and everything in them" : buildPlan.Deep ? "Undo brings it back" : "New pieces cost nothing to delete, old ones pay half", () => TakeOut(hit)); if (stays == null) list[0].Tint = Hud.Coral;
            if (hit.Gap != null)
            {
                var g = hit.Gap; var kind = HomePlan.Kinds[g.k]; title = kind.Name; Add("Frame color", "artist-palette", "Black, white or bronze", () => FinishDial(3, false, g)); if (kind.Door && kind.Key != "open" && kind.Key != "slider" && kind.Key != "double") Add("Door color", "door", "Six colors", () => FinishDial(4, false, g));
                Add("Another kind", "puzzle-piece", "Swap it for something else", () => GapDial(kind.Door, g));
            }
            else if (hit.Stair != null) { title = "Stairs"; }
            else if (hit.Lift) { title = "Elevator"; Add("Move or turn it", "elevator", "Drag it to another spot", () => { buildTurn = buildPlan.Lift.t; PickTool(BuildTool.Lift); }); }
            else if (hit.Ramp) { title = "Ramp and garage"; Add("Move it", "automobile", "Slide it along the street", () => PickTool(BuildTool.Ramp)); Add("Garage walls", "artist-palette", Basement.Looks.Length + " looks", GarageDial); }
            else if (hit.Wall && buildPlan.Deep) { title = "Wall"; Add("Panels", "artist-palette", "Steel, carbon, gold, leather, walnut", () => FinishDial(1, false)); Add("Door", "door", "Pick one to put in", () => GapDial(true)); Add("Window", "mirror", "A look into the next room", () => GapDial(false)); }
            else if (hit.Wall) { title = "Wall"; Add("Outside", "house", "Stucco, cedar, stone, brick", () => FinishDial(0, false)); Add("Inside", "paintbrush", "Wall colors", () => FinishDial(1, false)); Add("Door", "door", "Pick one to put in", () => GapDial(true)); Add("Window", "mirror", "Pick one to put in", () => GapDial(false)); }
            else if (hit.Floor) { title = inside ? "Room" : "Patio"; Add("New floor", "wood", buildPlan.Deep ? "Black mirror, marble, steel, carpet" : "Wood, marble, tile, stone", () => FinishDial(2, false)); }
            else return;
            Hud.OpenDial(title, list);
        }

        // ---------- The wheels ----------

        public void OpenPieceDial()
        {
            RadialDial.Item It(string label, string sub, string tag, string key, Action pick, BuildTool tool) => new RadialDial.Item { Label = label, Sub = sub, Tag = tag, Model = g => PiecePhoto(g, key), ModelKey = "home-piece-" + key, Current = buildTool == tool, Pick = pick };
            if (buildPlan.Deep)
            {
                int owned = buildPlan.Ups.Count(l => l > 0); Hud.OpenDial("Pick a piece", new List<RadialDial.Item>
                {
                    It("Room", "Drag a box: it's dug out of the rock", null, "room", () => PickTool(BuildTool.Room), BuildTool.Room), It("Wall", "Drag a line", null, "wall", () => PickTool(BuildTool.Wall), BuildTool.Wall), It("Doors", "From room to room", null, "inside", () => GapDial(true), BuildTool.Hand), It("Windows", "A look into the next room", null, "picture", () => GapDial(false), BuildTool.Hand),
                    new RadialDial.Item { Label = "Equipment", Sub = owned + " of " + VaultUp.All.Length + " upgrades here. Place them or add more", Model = g => VaultUpModel(g, VaultUp.Gold, 3), ModelKey = "vaultup-2-3", Current = buildTool == BuildTool.Fix, Pick = FixDial }, new RadialDial.Item { Label = "Colors", Sub = "Panels, floors, the ceiling lights and their color", Icon = "artist-palette", Current = buildTool == BuildTool.Paint, Pick = ColorDial },
                    new RadialDial.Item { Label = "Delete", Sub = "Tap a piece or a room, or drag a box round what has to go", Icon = "wastebasket", Current = buildTool == BuildTool.Take, Pick = () => PickTool(BuildTool.Take) }, new RadialDial.Item { Label = "Ready-made", Sub = "The layout it came with, everything back in its place", Model = StrongModel, ModelKey = "strongroom", Pick = () => { Remember(); buildPlan.StrongStarter(); for (int k = 0; k < buildPlan.Ups.Length; k++) if (buildPlan.Ups[k] > 0 && VaultUp.All[k].Stands) buildPlan.PlaceFix(k); buildPlan.Clean(); BuildChanged(); } },
                });
                return;
            }
            Hud.OpenDial("Pick a piece", new List<RadialDial.Item>
            {
                It("Room", "Drag a box: floor and four walls", null, "room", () => PickTool(BuildTool.Room), BuildTool.Room), It("Wall", "Drag a line", null, "wall", () => PickTool(BuildTool.Wall), BuildTool.Wall),
                It("Doors", "Front doors, glass sliders, inside doors", null, "front", () => GapDial(true), BuildTool.Hand), It("Windows", "Five kinds, up to whole glass walls", null, "picture", () => GapDial(false), BuildTool.Hand),
                It("Stairs", "Up to the next story. It builds one if there's none", "$" + HomePlan.StairPrice.ToString("N0"), "stairs", () => PickTool(BuildTool.Stairs), BuildTool.Stairs), It("Patio", "Floor without walls: a patio, or a terrace upstairs", null, "patio", () => PickTool(BuildTool.Floor), BuildTool.Floor),
                It("Ramp", "Down from the street to your own parking garage", "$" + HomePlan.RampPrice.ToString("N0"), "ramp", () => PickTool(BuildTool.Ramp), BuildTool.Ramp), It("Elevator", "To every story, your garage and everything below", "$" + HomePlan.LiftPrice.ToString("N0"), "lift", () => PickTool(BuildTool.Lift), BuildTool.Lift),
                new RadialDial.Item { Label = "Colors", Sub = "Walls, floors, frames, doors and the roof", Icon = "artist-palette", Current = buildTool == BuildTool.Paint, Pick = ColorDial }, new RadialDial.Item { Label = "Delete", Sub = "Tap a piece or a room, or drag a box round what has to go", Icon = "wastebasket", Current = buildTool == BuildTool.Take, Pick = () => PickTool(BuildTool.Take) },
                new RadialDial.Item { Label = "Ready-made", Sub = "Clears the lot and puts up a modern two-story house", Model = g => HomePhoto(g, null), ModelKey = "home-starter", Pick = () => { ShowBelow(false); Remember(); buildPlan.Starter(); buildLevel = 0; BuildChanged(); } },
                new RadialDial.Item { Label = "Clear the lot", Sub = "Everything goes. Undo brings it back", Icon = "broom", Pick = () => { Remember(); buildPlan.Read(new BuiltHome { roof = buildPlan.Roof }); buildLevel = 0; BuildChanged(); } },
            });
        }
        /// Everything that can stand in the vault: what you own goes where you drag it, the rest shows what it costs.
        void FixDial()
        {
            var list = new List<RadialDial.Item>(); for (int i = 0; i < VaultUp.All.Length; i++) { int k = i, lv = buildPlan.Ups[i]; var u = VaultUp.All[i]; if (!u.Stands) continue; var f = buildPlan.Fixes.Find(q => q.k == k); bool has = lv > 0, can = has || CanBuy(Save, u.Price[0]); int show = Mathf.Max(1, lv); list.Add(new RadialDial.Item { Label = u.Name, Sub = has ? f != null && !f.off ? "Drag it to another spot" : "Put away. Drag it to a wall" : u.Does[0], Tag = has ? f != null && !f.off ? "Placed" : "Yours" : "$" + u.Price[0].ToString("N0"), Enabled = can, Model = g => VaultUpModel(g, k, show), ModelKey = "vaultup-" + k + "-" + show, Pick = () => { if (!has) { BuyVaultUp(k); return; } buildFix = k; PickTool(BuildTool.Fix); } }); }
            Hud.OpenDial("Equipment", list, new RadialDial.Options { Icon = "gem-stone", Confirm = true });
        }
        void GlowDial(bool color)
        {
            var list = new List<RadialDial.Item>(); int n = color ? PocketPet.Town.VaultGlows.Length : PocketPet.Town.VaultLamps.Length; for (int i = 0; i < n; i++) { int k = i; var it = new RadialDial.Item { Label = color ? PocketPet.Town.VaultGlows[i].name : PocketPet.Town.VaultLamps[i], Current = (color ? buildPlan.Glow : buildPlan.Lamp) == i, Pick = () => { Remember(); if (color) buildPlan.Glow = k; else buildPlan.Lamp = k; if (BuildChanged()) Sfx("ui_drop_002", 0.5f); } }; if (color) it.Swatch = Shapes.Hex(PocketPet.Town.VaultGlows[i].hex); else { it.Model = g => PocketPet.Town.LampSample(g, k); it.ModelKey = "vault-lamp-" + i; } list.Add(it); }
            Hud.OpenDial(color ? "Light color" : "Ceiling lights", list);
        }
        void GapDial(bool doors, BuiltGap swap = null)
        {
            var list = new List<RadialDial.Item>(); for (int i = 0; i < HomePlan.Kinds.Length; i++)
            {
                int k = i; var kind = HomePlan.Kinds[i]; if (kind.Door != doors || i == HomePlan.RoundDoor) continue; list.Add(new RadialDial.Item { Label = kind.Name, Sub = Ft(kind.W) + " wide, " + Ft(kind.H) + " high", Tag = "$" + kind.Price.ToString("N0"), Model = g => PiecePhoto(g, kind.Key), ModelKey = "home-piece-" + kind.Key, Current = swap != null ? swap.k == i : buildTool == BuildTool.Gap && buildGap == i, Pick = () =>
                {
                    if (swap == null) { buildGap = k; PickTool(BuildTool.Gap); return; } var g = swap.Copy(); g.k = k; for (int s = 0; s < 9 && buildPlan.GapNo(g, swap) != null; s++) g.m = swap.m + (s % 2 == 0 ? s / 2 + 1 : -(s / 2 + 1)); string no = buildPlan.GapNo(g, swap); if (no != null) { No(no); return; } Remember(); buildPlan.Gaps.Remove(swap); buildPlan.Gaps.Add(g); buildPlan.Clean(); BuildChanged();
                } });
            }
            Hud.OpenDial(doors ? "Doors" : "Windows", list);
        }
        void ColorDial()
        {
            RadialDial.Item It(string label, string icon, string sub, Action pick) => new RadialDial.Item { Label = label, Icon = icon, Sub = sub, Pick = pick };
            if (buildPlan.Deep) { Hud.OpenDial("Colors", new List<RadialDial.Item> { It("Wall panels", "paintbrush", "Eight looks", () => FinishDial(1, false)), It("Floors", "wood", "Black mirror, marble, steel, carpet", () => FinishDial(2, false)), It("Ceiling lights", "light-bulb", "Hexagons, strips or rings", () => GlowDial(false)), It("Light color", "sparkles", "Six colors", () => GlowDial(true)), It("Frames", "mirror", "Windows and glass doors", () => FinishDial(3, false)), It("Doors", "door", "From room to room", () => FinishDial(4, false)) }); return; }
            Hud.OpenDial("Colors", new List<RadialDial.Item> { It("Outside walls", "house", "Stucco, cedar, stone, brick", () => FinishDial(0, false)), It("Inside walls", "paintbrush", "Eight colors", () => FinishDial(1, false)), It("Floors", "wood", "Wood, marble, tile, stone", () => FinishDial(2, false)), It("Frames", "mirror", "Windows and glass doors", () => FinishDial(3, false)), It("Doors", "door", "Front and inside doors", () => FinishDial(4, false)), It("Roof", "derelict-house", "Three modern roofs", RoofDial) });
        }
        void RoofDial()
        {
            var list = new List<RadialDial.Item>(); for (int i = 0; i < PocketPet.Town.HomeRoofs.Length; i++) { int k = i; list.Add(new RadialDial.Item { Label = PocketPet.Town.HomeRoofs[i], Sub = new[] { "A white band all round, half a meter past the walls", "Straight up past the roof, gravel on top", "A thin dark edge with warm wood underneath, a meter out" }[i], Current = buildPlan.Roof == i, Model = g => HomePhoto(g, k), ModelKey = "home-roof-" + i, Pick = () => { Remember(); buildPlan.Roof = k; buildRoof = true; BuildChanged(); } }); }
            Hud.OpenDial("Roof", list);
        }
        /// what: 0 outside, 1 inside, 2 floors, 3 frames, 4 doors. With `one` only that door or window changes.
        void FinishDial(int what, bool all, BuiltGap one = null)
        {
            bool deep = buildPlan.Deep; var walls = deep ? PocketPet.Town.VaultWalls : PocketPet.Town.HomePaint; var floors = deep ? PocketPet.Town.VaultFloors : PocketPet.Town.HomeFloors; var list = new List<RadialDial.Item>(); int n = what == 0 ? PocketPet.Town.HomeClad.Length : what == 1 ? walls.Length : what == 2 ? floors.Length : what == 3 ? PocketPet.Town.HomeFrames.Length : PocketPet.Town.HomeLeaves.Length;
            for (int i = 0; i < n; i++)
            {
                int k = i; var it = new RadialDial.Item { Label = what == 0 ? PocketPet.Town.HomeClad[i].Name : what == 1 ? walls[i].Name : what == 2 ? floors[i].Name : what == 3 ? PocketPet.Town.HomeFrames[i].name : PocketPet.Town.HomeLeaves[i].name, Current = k == (what == 0 ? buildClad : what == 1 ? buildPaint : what == 2 ? buildFloor : what == 3 ? buildFrame : buildLeaf) };
                if (what < 3) { it.Model = g => PocketPet.Town.HomeSample(g, what, k, deep); it.ModelKey = (deep ? "vault-finish-" : "home-finish-") + what + "-" + k; } else it.Swatch = Shapes.Hex(what == 3 ? PocketPet.Town.HomeFrames[i].hex : PocketPet.Town.HomeLeaves[i].hex);
                it.Pick = () => { if (what == 0) buildClad = k; else if (what == 1) buildPaint = k; else if (what == 2) buildFloor = k; else if (what == 3) buildFrame = k; else buildLeaf = k; if (one != null) { Remember(); if (what == 3) one.f = k; else one.d = k; BuildChanged(); return; } paintWhat = what; paintAll = false; PickTool(BuildTool.Paint); }; list.Add(it);
            }
            Hud.OpenDial(new[] { "Outside walls", "Inside walls", "Floors", "Frames", "Doors" }[what], list);
        }
        /// How the garage and the ramp's walls are dressed.
        void GarageDial()
        {
            var list = new List<RadialDial.Item>(); for (int i = 0; i < Basement.Looks.Length; i++) { int k = i; list.Add(new RadialDial.Item { Label = Basement.Looks[i].name, Current = buildPlan.Garage == i, Model = g => PocketPet.Town.GarageSample(g, k), ModelKey = "home-garage-" + i, Pick = () => { if (buildPlan.Garage == k) return; Remember(); buildPlan.Garage = k; if (BuildChanged()) Sfx("ui_drop_002", 0.5f); } }); }
            Hud.OpenDial("Garage walls", list);
        }
        public void PickTool(BuildTool t) { ShowBelow(false); if (t == BuildTool.Ramp || t == BuildTool.Lift) buildLevel = 0; buildTool = t; if (t != BuildTool.Hand && t != BuildTool.Paint) buildRoof = false; ShowLevels(); }
        void PaintEverywhere() { paintAll = true; PaintAt(new BuildHit()); paintAll = false; }
        public void BuildLevelBy(int d) { if (buildPlan.Deep) return; if (belowOn) { if (d > 0) ShowBelow(false); else No("That's as deep as it goes"); return; } int l = Mathf.Clamp(buildLevel + d, 0, HomePlan.Levels - 1); if (l == buildLevel) { if (d > 0) No("Three stories is the most"); else ShowBelow(true); return; } buildLevel = l; buildRoof = false; Sfx("ui_select_003", 0.4f); ShowLevels(); }

        /// A photo of one piece: the same shapes that go in the house.
        static GameObject PiecePhoto(Transform on, string key)
        {
            var p = new HomePlan(28, 28); var like = new HomePlan.Edge { O = 0 }; int k = Array.FindIndex(HomePlan.Kinds, q => q.Key == key);
            if (key == "room") { p.AddRoom(0, new RectInt(8, 8, 10, 8), 0, like); p.Gaps.Add(new BuiltGap { l = 0, z = true, at = 8, m = 24, k = 5 }); p.Work(); }
            else if (key == "ramp") return PocketPet.Town.RampModel(on);
            else if (key == "lift") { p.AddRoom(0, new RectInt(10, 8, 8, 10), 0, like); p.Lift = new BuiltLift { x = 12, z = 13, t = 0 }; p.TakeWall(0, false, 8, 10, 18); p.Work(); }
            else if (key == "patio") p.Floor(0, new RectInt(8, 8, 10, 8), 6);
            else if (key == "stairs") { p.Floor(0, new RectInt(8, 6, 3, 13), 3); p.Floor(1, new RectInt(8, 8, 3, 11), 3); p.Stairs.Add(new BuiltStair { l = 0, x = 8, z = 8, t = 0 }); p.Work(); }
            else { int half = k >= 0 && HomePlan.Kinds[k].W > 2.5f ? 5 : 3; like.O = (byte)(k >= 0 && HomePlan.Kinds[k].Door ? 0 : 2); p.AddWall(0, false, 14, 14 - half, 14 + half, like); if (k >= 0) p.Gaps.Add(new BuiltGap { l = 0, z = false, at = 14, m = 28, k = k }); p.Work(); }
            return PocketPet.Town.HomeModel(on, p, key == "room" || key == "patio" || key == "lift" ? false : true);
        }
        static GameObject HomePhoto(Transform on, int? roof) { var p = new HomePlan(52, 80); p.Starter(); if (roof.HasValue) p.Roof = roof.Value; return PocketPet.Town.HomeModel(on, p, true); }

        // ---------- What's on the screen ----------

        RectTransform buildUi; Text billText, sizeText, hintText, levelText; Image toolRing; Text toolText; GameObject turnButton, allButton; RectTransform sizeTag; Text sizeTagText; Image roofRing, hintCard, deleteRing;
        static string Ft(float m) { int inches = Mathf.RoundToInt(m * 39.37f); return inches % 12 == 0 ? inches / 12 + " ft" : inches / 12 + " ft " + inches % 12 + " in"; }

        Image BuildButton(Transform on, string label, string icon, Color back, Vector2 anchor, Vector2 at, float size, Action act)
        {
            var b = Ui.Panel(label, on, back, true); b.type = Image.Type.Simple; Ui.Shadow(b, 0.3f, 5); Ui.Place(b.rectTransform, anchor, anchor, at, new Vector2(size, size)); b.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            b.gameObject.AddComponent<Button>().onClick.AddListener(() => { Sfx("ui_click_002", 0.5f); act(); }); Hud.Art(b.transform, ActIcons.Art(icon), Vector2.zero, size * 0.6f); Hud.AddCaption(b.transform, label); return b;
        }

        void MakeBuildUi()
        {
            if (buildUi != null) Destroy(buildUi.gameObject); buildUi = Ui.Rect("Building", Hud.Root); buildUi.SetAsFirstSibling(); Ui.Stretch(buildUi); var safe = Hud.SafeArea(buildUi); var glass = Hud.Glass;
            // Top left: done and undo. Top middle: what it costs so far.
            BuildButton(safe, "Done", "check-mark-button", new Color(Hud.Mint.r, Hud.Mint.g, Hud.Mint.b, 0.85f), new Vector2(0, 1), new Vector2(92, -84), 112, AskBuildDone); BuildButton(safe, "Undo", "left-arrow", glass, new Vector2(0, 1), new Vector2(228, -78), 96, BuildUndo);
            var card = Hud.Card("Bill", safe, glass); card.raycastTarget = false; Ui.Place(card.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -20), new Vector2(440, 92)); billText = Ui.Label("Cost", card.transform, "", 36, Hud.Gold, true); Ui.Place(billText.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -8), new Vector2(420, 44)); sizeText = Ui.Label("Size", card.transform, "", 22, Color.white, true); Ui.Place(sizeText.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 8), new Vector2(420, 28)); Hud.Fit(sizeText, 12);
            // Right: which story, the roof, step inside.
            BuildButton(safe, "Up", "elevator", glass, new Vector2(1, 0.5f), new Vector2(-88, 236), 92, () => BuildLevelBy(1)); var lv = Hud.Card("Story", safe, glass); Ui.Place(lv.rectTransform, new Vector2(1, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-88, 134), new Vector2(150, 56)); levelText = Ui.Label("Level", lv.transform, "", 24, Color.white, true); Ui.Stretch(levelText.rectTransform); Hud.Fit(levelText, 12); var swipe = lv.gameObject.AddComponent<BuildSwipe>(); swipe.Moved = BuildLevelBy;
            BuildButton(safe, "Down", "ladder", glass, new Vector2(1, 0.5f), new Vector2(-88, 46), 92, () => BuildLevelBy(-1)); roofRing = BuildButton(safe, "Roof", "house", glass, new Vector2(1, 0.5f), new Vector2(-88, -84), 92, () => { ShowBelow(false); buildRoof = !buildRoof; ShowLevels(); }); BuildButton(safe, "Step inside", "man-standing", new Color(Hud.Gold.r, Hud.Gold.g, Hud.Gold.b, 0.85f), new Vector2(1, 0), new Vector2(-100, 128), 124, StepInsideHome);
            // Bottom: the wheel, and the free hand for looking round and moving pieces.
            toolRing = BuildButton(safe, "Pieces", "building-construction", new Color(Hud.Gold.r, Hud.Gold.g, Hud.Gold.b, 0.85f), new Vector2(0.5f, 0), new Vector2(0, 110), 132, OpenPieceDial); toolText = toolRing.transform.Find("Caption").GetComponent<Text>(); BuildButton(safe, "Look and move", "compass", glass, new Vector2(0.5f, 0), new Vector2(-170, 100), 100, () => PickTool(BuildTool.Hand)); turnButton = BuildButton(safe, "Turn", "right-arrow", glass, new Vector2(0.5f, 0), new Vector2(312, 100), 100, () => { buildTurn = (buildTurn + 1) & 3; }).gameObject; deleteRing = BuildButton(safe, "Delete", "wastebasket", glass, new Vector2(0.5f, 0), new Vector2(170, 100), 112, () => PickTool(buildTool == BuildTool.Take ? BuildTool.Hand : BuildTool.Take)); allButton = BuildButton(safe, "Everywhere", "house-with-garden", glass, new Vector2(0.5f, 0), new Vector2(312, 100), 100, PaintEverywhere).gameObject;
            hintCard = Hud.Card("Hint", safe, new Color(0.07f, 0.09f, 0.14f, 0.8f)); hintCard.raycastTarget = false; Ui.Place(hintCard.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -122), new Vector2(900, 44)); hintText = Ui.Label("Words", hintCard.transform, "", 22, Color.white, true); Ui.Stretch(hintText.rectTransform); hintText.raycastTarget = false; Hud.Fit(hintText, 12);
            var tag = Hud.Card("Measure", buildUi, new Color(0.07f, 0.09f, 0.14f, 0.92f)); tag.raycastTarget = false; sizeTag = tag.rectTransform; sizeTag.anchorMin = sizeTag.anchorMax = Vector2.zero; sizeTag.pivot = new Vector2(0.5f, 0); sizeTag.sizeDelta = new Vector2(300, 54); sizeTagText = Ui.Label("Feet", tag.transform, "", 28, Color.white, true); Ui.Stretch(sizeTagText.rectTransform); Hud.Fit(sizeTagText, 14); tag.gameObject.SetActive(false); BuildLabels();
        }

        void BuildLabels()
        {
            if (buildUi == null || buildPeek || billText == null) return; billText.text = buildBill > 0 ? "$" + buildBill.ToString("N0") : buildBill < 0 ? "+$" + (-buildBill).ToString("N0") + " back" : "Nothing to pay"; int feet = buildPlan.Feet(); sizeText.text = feet > 0 ? feet.ToString("N0") + " sq ft  ·  pay when you're done" : "Pay when you're done";
            levelText.text = belowOn ? "Below" : buildPlan.Deep ? "Inner vault" : buildLevel == 0 ? "Ground" : buildLevel == 1 ? "2nd story" : "3rd story"; toolText.text = buildTool == BuildTool.Hand || buildTool == BuildTool.Take ? "Pieces" : buildTool == BuildTool.Gap ? HomePlan.Kinds[buildGap].Name : buildTool == BuildTool.Fix ? VaultUp.All[buildFix].Name : buildTool == BuildTool.Lift ? "Elevator" : buildTool == BuildTool.Floor ? "Patio" : buildTool == BuildTool.Paint ? "Colors" : buildTool.ToString();
            hintText.text = belowOn ? "Tap a part to add it, move it or change its look. Drag to look along" : buildTool == BuildTool.Fix ? "Drag it to a wall and let go" : buildTool == BuildTool.Hand ? "Drag to look round. Slide a door or window along its wall, or tap any piece to change it" : buildTool == BuildTool.Room ? "Drag a box for the room. Tap a room to change or delete it" : buildTool == BuildTool.Wall ? "Drag a line for the wall" : buildTool == BuildTool.Gap ? "Drag it onto a wall and let go" : buildTool == BuildTool.Stairs ? "Drag the stairs into place and let go" : buildTool == BuildTool.Lift ? "Drag the elevator to a spot in a room and let go" : buildTool == BuildTool.Ramp ? "Slide the ramp along the street and let go" : buildTool == BuildTool.Floor ? (buildLevel == 0 ? "Drag a box for the patio" : "Drag a box for the terrace") : buildTool == BuildTool.Paint ? (paintWhat == 2 ? "Tap a floor" : paintWhat >= 3 ? "Tap a door or window" : "Tap a wall") + ", or do it everywhere at once" : "Tap a wall, door, window, stairs or room to delete it";
            // Below the house the picture is the tool: only Done, Undo and Up stay, and the hint moves out of its way.
            foreach (Transform b in toolRing.transform.parent) if (b.name == "Pieces" || b.name == "Look and move" || b.name == "Delete" || b.name == "Roof" || b.name == "Step inside" || b.name == "Down") b.gameObject.SetActive(!belowOn); var hint = hintCard.rectTransform; hint.anchorMin = hint.anchorMax = new Vector2(0.5f, belowOn ? 0 : 1); hint.anchoredPosition = new Vector2(0, belowOn ? 62 : -122);
            hintCard.rectTransform.sizeDelta = new Vector2(Mathf.Clamp(hintText.text.Length * 11.5f + 50, 260, 1050), 44); turnButton.SetActive(buildTool == BuildTool.Stairs || buildTool == BuildTool.Lift || buildTool == BuildTool.Fix); allButton.SetActive(buildTool == BuildTool.Paint); deleteRing.color = buildTool == BuildTool.Take ? new Color(1, 0.95f, 0.93f, 0.97f) : Hud.Glass; roofRing.color = buildRoof ? new Color(Hud.Gold.r, Hud.Gold.g, Hud.Gold.b, 0.85f) : Hud.Glass;
        }

        // ---------- What you're about to put down ----------

        Transform buildGhost, buildGrid; readonly List<Transform> ghostBars = new List<Transform>(); static Material ghostYes, ghostNo, ghostFill, ghostBad;
        void HideGhost() { foreach (var b in ghostBars) if (b != null) b.gameObject.SetActive(false); if (sizeTag != null) sizeTag.gameObject.SetActive(false); }
        void EnsureGhost()
        {
            if (ghostYes == null) { ghostYes = Shapes.Glow(Shapes.Hex("#3DDC97")); ghostNo = Shapes.Glow(Shapes.Hex("#FF6B6B")); ghostFill = PocketPet.Town.Tinted(new Color(0.24f, 0.86f, 0.6f, 0.35f)); ghostBad = PocketPet.Town.FlatTint(new Color(1, 0.16f, 0.16f, 0.45f)); }
            if (buildGhost != null) return; buildGhost = new GameObject("Ghost").transform; buildGhost.SetParent(buildLot.Root, false); ghostBars.Clear(); buildGrid = PocketPet.Town.HomeGrid(buildGhost, buildLot.NX, buildLot.NZ, buildPlan.FrontLine); PocketPet.Town.HomeLotLine(buildGhost, buildLot.NX, buildLot.NZ, buildPlan.FrontLine); GridAt();
        }
        void GridAt() { if (buildLot == null || buildPeek || !Building) return; if (buildGhost == null) { EnsureGhost(); return; } if (buildGrid != null) { buildGrid.localPosition = Vector3.up * (buildLevel == 0 ? 0.03f : HomePlan.FloorY(buildLevel) + 0.02f); buildGrid.gameObject.SetActive(!buildRoof); } }
        /// Boxes: middle, size, and whether it's a line or the see-through part.
        void Ghost(bool ok, string text, params (Vector3 c, Vector3 s, bool fill)[] boxes)
        {
            EnsureGhost(); for (int i = 0; i < Mathf.Max(boxes.Length, ghostBars.Count); i++)
            {
                if (i >= ghostBars.Count) ghostBars.Add(Shapes.Make(PrimitiveType.Cube, buildGhost, Vector3.zero, Vector3.one, ghostYes, "Ghost").transform); var b = ghostBars[i]; bool on = i < boxes.Length; b.gameObject.SetActive(on); if (!on) continue; b.localPosition = boxes[i].c; b.localScale = boxes[i].s; var r = b.GetComponent<MeshRenderer>(); r.sharedMaterial = boxes[i].fill ? ok ? ghostFill : ghostBad : ok ? ghostYes : ghostNo; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            if (sizeTag == null) return; sizeTag.gameObject.SetActive(text != null); if (text == null) return; sizeTagText.text = text; sizeTag.sizeDelta = new Vector2(Mathf.Max(300, text.Length * 15 + 40), 54); float unit = Hud.Canvas.scaleFactor; var p = strokeLast / unit + new Vector2(0, 90); sizeTag.anchoredPosition = new Vector2(Mathf.Clamp(p.x, 170, Screen.width / unit - 170), Mathf.Clamp(p.y, 60, Screen.height / unit - 170));
        }
        void ShowRect(RectInt r, bool ok, bool walls)
        {
            float F = HomePlan.FloorY(buildLevel) + 0.05f, h = walls ? 2.6f : 0.06f, x0 = buildPlan.X(r.xMin), x1 = buildPlan.X(r.xMax), z0 = buildPlan.Z(r.yMin), z1 = buildPlan.Z(r.yMax), xm = (x0 + x1) / 2, zm = (z0 + z1) / 2, w = x1 - x0, d = z1 - z0; const float t = 0.09f; string text = Ft(w) + "  ×  " + Ft(d) + (strokeEdge ? "  ·  edge of your lot" : "");
            var list = new List<(Vector3, Vector3, bool)> { (V3(xm, F, zm), V3(w, 0.02f, d), true) }; foreach (float y in walls ? new[] { F, F + h } : new[] { F }) { list.Add((V3(xm, y, z0), V3(w + t, t, t), false)); list.Add((V3(xm, y, z1), V3(w + t, t, t), false)); list.Add((V3(x0, y, zm), V3(t, t, d + t), false)); list.Add((V3(x1, y, zm), V3(t, t, d + t), false)); }
            if (walls) foreach (float x in new[] { x0, x1 }) foreach (float z in new[] { z0, z1 }) list.Add((V3(x, F + h / 2, z), V3(t, h, t), false)); Ghost(ok, text, list.ToArray());
        }
        void ShowWall((bool z, int at, int a, int b) w, bool ok = true) { float F = HomePlan.FloorY(buildLevel), line = w.z ? buildPlan.X(w.at) : buildPlan.Z(w.at), u0 = w.z ? buildPlan.Z(w.a) : buildPlan.X(w.a), u1 = w.z ? buildPlan.Z(w.b) : buildPlan.X(w.b), m = (u0 + u1) / 2, len = u1 - u0; Vector3 C(float y) => w.z ? V3(line, y, m) : V3(m, y, line); Vector3 S(float t, float h) => w.z ? V3(t, h, len) : V3(len, h, t); Ghost(ok, ok ? Ft(len) + (strokeEdge ? "  ·  edge of your lot" : "") : "Wall", (C(F + 1.4f), S(0.16f, 2.8f), true), (C(F + 0.05f), S(0.2f, 0.08f), false), (C(F + 2.84f), S(0.2f, 0.08f), false)); }
        void ShowGap(BuiltGap g, bool ok)
        {
            var k = HomePlan.Kinds[g.k]; float F = HomePlan.FloorY(g.l) + k.Sill, line = g.z ? buildPlan.X(g.at) : buildPlan.Z(g.at), m = g.z ? g.m * 0.25f : g.m * 0.25f - buildPlan.NX * 0.25f, d = 0.34f, t = 0.08f; Vector3 C(float u, float y) => g.z ? V3(line, F + y, m + u) : V3(m + u, F + y, line); Vector3 S(float w, float h) => g.z ? V3(d, h, w) : V3(w, h, d);
            Ghost(ok, k.Name + "  ·  " + Ft(k.W), (C(0, k.H / 2), S(k.W, k.H), true), (C(-k.W / 2, k.H / 2), S(t, k.H + t), false), (C(k.W / 2, k.H / 2), S(t, k.H + t), false), (C(0, 0), S(k.W, t), false), (C(0, k.H), S(k.W, t), false));
        }
        void ShowStairs(BuiltStair s, bool ok)
        {
            var r = HomePlan.Foot(s); float F = HomePlan.FloorY(s.l); var list = new List<(Vector3, Vector3, bool)>(); int n = 9; bool z = (s.t & 1) == 0; for (int i = 0; i < n; i++) { float u = (s.t < 2 ? i : n - 1 - i) + 0.5f, y = F + HomePlan.Story * (i + 1) / n; float w = r.width * 0.5f, d = r.height * 0.5f; list.Add((z ? V3((buildPlan.X(r.xMin) + buildPlan.X(r.xMax)) / 2, y, buildPlan.Z(r.yMin) + d * u / n) : V3(buildPlan.X(r.xMin) + w * u / n, y, (buildPlan.Z(r.yMin) + buildPlan.Z(r.yMax)) / 2), z ? V3(w, 0.07f, d / n) : V3(w / n, 0.07f, d), false)); }
            Ghost(ok, "Stairs up", list.ToArray());
        }
        /// The shaft, and the spot in front of the doors that has to stay free.
        void ShowLift(BuiltLift s, bool ok)
        {
            var r = HomePlan.Foot(s); var f = HomePlan.Landing(s); float F = HomePlan.FloorY(buildLevel), H = 2.9f, x0 = buildPlan.X(r.xMin), x1 = buildPlan.X(r.xMax), z0 = buildPlan.Z(r.yMin), z1 = buildPlan.Z(r.yMax), xm = (x0 + x1) / 2, zm = (z0 + z1) / 2, fx = (buildPlan.X(f.xMin) + buildPlan.X(f.xMax)) / 2, fz = (buildPlan.Z(f.yMin) + buildPlan.Z(f.yMax)) / 2; const float t = 0.08f; var list = new List<(Vector3, Vector3, bool)> { (V3(xm, F + H / 2, zm), V3(x1 - x0, H, z1 - z0), true), (V3(fx, F + 0.05f, fz), V3(f.width * 0.5f - 0.1f, 0.04f, f.height * 0.5f - 0.1f), false) };
            foreach (float x in new[] { x0, x1 }) foreach (float z in new[] { z0, z1 }) list.Add((V3(x, F + H / 2, z), V3(t, H, t), false)); foreach (float z in new[] { z0, z1 }) list.Add((V3(xm, F + H, z), V3(x1 - x0, t, t), false)); foreach (float x in new[] { x0, x1 }) list.Add((V3(x, F + H, zm), V3(t, t, z1 - z0), false));
            Ghost(ok, "Elevator", list.ToArray());
        }
        /// The strip it takes up, with arrows pointing down it.
        void ShowRamp(int mid, bool ok)
        {
            float x = buildPlan.X(mid), w = HomePlan.RampW * 0.5f, d = HomePlan.RampN * 0.5f; const float t = 0.1f, y = 0.1f; var list = new List<(Vector3, Vector3, bool)> { (V3(x, y, d / 2), V3(w, 0.03f, d), true), (V3(x - w / 2, y, d / 2), V3(t, t, d), false), (V3(x + w / 2, y, d / 2), V3(t, t, d), false), (V3(x, y, 0), V3(w, t, t), false), (V3(x, y, d), V3(w, t, t), false) };
            for (int i = 0; i < 4; i++) list.Add((V3(x, y + 0.03f, 2.5f + i * 3.6f), V3(w * (0.6f - i * 0.1f), 0.05f, 0.35f), false)); Ghost(ok, "Ramp down to your garage", list.ToArray());
        }
    }

    /// A little card you can swipe up or down.
    public class BuildSwipe : MonoBehaviour, UnityEngine.EventSystems.IPointerDownHandler, UnityEngine.EventSystems.IPointerUpHandler
    {
        public Action<int> Moved; Vector2 from; public void OnPointerDown(UnityEngine.EventSystems.PointerEventData e) => from = e.position;
        public void OnPointerUp(UnityEngine.EventSystems.PointerEventData e) { float d = e.position.y - from.y; if (Mathf.Abs(d) > 20) Moved?.Invoke(d > 0 ? 1 : -1); }
    }
}

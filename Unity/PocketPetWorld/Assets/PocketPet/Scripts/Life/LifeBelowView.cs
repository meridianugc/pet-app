using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// One story under the ground floor on the building screen: the ground cut open, with the garage, the elevator, the vault and the
    /// car warehouse in it. Tap a part to add it, move it or dress it. What isn't there yet is a dashed outline with its price.
    public partial class Life
    {
        const float BelowHigh = 320; bool belowOn; Transform belowStage; Town.Below below; Vector2 belowAt; float belowFar; Coroutine belowFill; readonly List<(string part, RectTransform tag)> belowTags = new List<(string, RectTransform)>(); float belowNight = -1;

        HomePlace BelowHome => HomeOf(BuiltKey(HomeLots.IndexOf(buildLot)));
        void ShowBelow(bool on)
        {
            if (belowOn == on) return; belowOn = on; stroke = 0; HideGhost(); Sfx("ui_select_003", 0.4f); if (on) { buildTool = BuildTool.Hand; buildRoof = false; belowFar = 0; StandBelow(); } else DropBelow(); ShowLevels();
        }
        void DropBelow()
        {
            belowOn = false; if (belowFill != null) StopCoroutine(belowFill); belowFill = null; if (belowStage != null) PocketPet.Town.LetGo(belowStage.gameObject); belowStage = null; foreach (var (_, t) in belowTags) if (t != null) Destroy(t.gameObject); belowTags.Clear();
        }

        /// Puts the cut up again, the way the drawing and your upgrades are now.
        void StandBelow()
        {
            if (belowFill != null) StopCoroutine(belowFill); belowFill = null; if (belowStage != null) PocketPet.Town.LetGo(belowStage.gameObject); var h = BelowHome; var lift = buildPlan.Lift; bool vault = HasUp(h, UpVault), strong = Save.strongroom; float was = below == null ? 0 : below.ShaftX;
            belowStage = new GameObject("Below").transform; belowStage.SetParent(buildLot.Root, false); belowStage.localPosition = Vector3.up * BelowHigh;
            below = new Town.Below
            {
                Garage = buildPlan.Ramp > 0, Lift = lift != null, Vault = vault, Tunnel = HasUp(h, UpTunnel), Warehouse = vault && HasWare(WareHall), Stacks = HasWare(WareStacks), Platforms = HasWare(WarePlatforms), Look = buildPlan.Garage, Hex = Save.hexLight, ShaftX = lift == null ? 0 : Mathf.Clamp(buildPlan.X(0) + HomePlan.Foot(lift).center.x * HomePlan.Cell, -5, 5),
                Gold = strong ? GoldFull : 0, Cash = Mathf.Clamp01(Save.dirty / 2000000f),
            };
            PocketPet.Town.BelowStage(belowStage, buildPlan, below); if (belowFar <= 0) belowAt = new Vector2(below.ShaftX + 2.5f, 0); else belowAt.x += below.ShaftX - was; MakeBelowTags(); belowFill = StartCoroutine(FillBelow(below));
        }
        /// Your own cars, one a picture: what's parked in this garage, what stands in the warehouse, and the one you drive on the ramp.
        IEnumerator FillBelow(Town.Below b)
        {
            int id = Basement.FirstBuilt + HomeLots.IndexOf(buildLot); var up = new Queue<int>(); var under = new Queue<int>(); for (int i = 0; i < Save.fleet.Count; i++) { if (Save.fleet[i].garage == id) up.Enqueue(i); else if (fleetSpot.ContainsKey(i)) under.Enqueue(i); } yield return null;
            foreach (string set in new[] { "ramp", "floor", "garage", "deck" }) foreach (var (s, at, turn) in b.Cars)
                {
                    if (s != set || b.Root == null) continue; int i = -1; if (set == "ramp") { if (!Save.carClaimed) continue; } else { var q = set == "garage" ? up : under; if (q.Count == 0) continue; i = q.Dequeue(); } BelowCar(b.Root, i, at, turn); yield return null;
                }
            belowFill = null;
        }
        void BelowCar(Transform on, int i, Vector3 at, Quaternion turn)
        {
            int model = i < 0 ? Save.car : Save.fleet[i].model; var car = Car.Spawn(on, Car.Lineup[Mathf.Clamp(model, 0, Car.Lineup.Length - 1)], on.TransformPoint(at), 0); car.Running = false; car.Player = false; car.Stop(); if (i < 0) ApplyMods(car); else { var mine = PackCurrent(); Unpack(Save.fleet[i]); ApplyMods(car); Unpack(mine); }
            car.enabled = false; Car.All.Remove(car); car.transform.SetPositionAndRotation(on.TransformPoint(at), on.rotation * turn); if (!car.Spec.Bike) { float over = car.WheelsOver(); if (Mathf.Abs(over) < 0.15f) car.transform.position -= car.transform.up * over; }
        }

        // ---------- Looking at it ----------

        bool StoryUp(int l) { for (int x = 0; x < buildPlan.NX; x++) for (int z = 0; z < buildPlan.NZ; z++) if (buildPlan.Slab[l, x, z] > 0) return true; return false; }
        float BelowTop => buildPlan.Feet() == 0 ? 6 : StoryUp(2) ? 15.6f : StoryUp(1) ? 12.4f : 9f;
        void BelowCamera()
        {
            float tan = Mathf.Tan(21 * Mathf.Deg2Rad), whole = (BelowTop + 20) / 2 / tan; if (belowFar <= 0) { belowFar = whole; belowAt.y = (BelowTop - 20) / 2; } belowFar = Mathf.Clamp(belowFar, 16, whole * 1.25f); belowAt.x = Mathf.Clamp(belowAt.x, below.ShaftX - 24, below.ShaftX + 27); belowAt.y = Mathf.Clamp(belowAt.y, -15, 8);
            var t = Rig.Cam.transform; t.SetPositionAndRotation(belowStage.TransformPoint(new Vector3(belowAt.x, belowAt.y, -belowFar)), belowStage.rotation); Rig.Focus = buildFocus; Rig.Cam.nearClipPlane = 0.3f; if (Rig.Cam.fieldOfView != 42) Rig.Cam.fieldOfView = 42;
            foreach (var (part, tag) in belowTags) { if (tag == null) continue; var s = Rig.Cam.WorldToScreenPoint(belowStage.TransformPoint(BelowTagAt(part))); tag.position = new Vector3(s.x, s.y, 0); }
        }
        Vector3 BelowTagAt(string part) { float s = below.ShaftX; return part == "garage" ? new Vector3(s + 8.5f, PocketPet.Town.GTop - 0.9f, 0) : part == "ramp" ? new Vector3(s + 22.5f, 1.9f, 0) : part == "lift" ? new Vector3(s, PocketPet.Town.VFloor - 1.3f, 0) : part == "vault" ? new Vector3(s - 11.8f, PocketPet.Town.VFloor - 1.3f, 0) : part == "tunnel" ? new Vector3(s - 24.4f, PocketPet.Town.VFloor + 5.3f, 0) : new Vector3(s + 15, PocketPet.Town.WFloor - 1.3f, 0); }

        void MakeBelowTags()
        {
            foreach (var (_, t) in belowTags) if (t != null) Destroy(t.gameObject); belowTags.Clear(); if (buildUi == null || below == null) return; var h = BelowHome;
            void Tag(string part, string name, int price, string no = null)
            {
                string cost = price > 0 ? no ?? "+ $" + price.ToString("N0") : null; var c = Hud.Card(name, buildUi, new Color(0.07f, 0.09f, 0.14f, 0.92f)); c.transform.SetAsFirstSibling(); c.rectTransform.anchorMin = c.rectTransform.anchorMax = Vector2.zero; c.rectTransform.pivot = new Vector2(0.5f, 0.5f); float w = Mathf.Max(name.Length, cost == null ? 0 : cost.Length) * 14.5f + 44; c.rectTransform.sizeDelta = new Vector2(w, cost == null ? 50 : 78);
                var t = Ui.Label("Name", c.transform, name, 26, Color.white, true); Ui.Place(t.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -8), new Vector2(w - 16, 34)); Hud.Fit(t, 14); t.raycastTarget = false; if (cost != null) { var p = Ui.Label("Cost", c.transform, cost, 22, no == null ? Hud.Gold : Hud.Muted, true); Ui.Place(p.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 8), new Vector2(w - 16, 28)); Hud.Fit(p, 12); p.raycastTarget = false; }
                c.raycastTarget = true; c.gameObject.AddComponent<Button>().onClick.AddListener(() => { Sfx("ui_click_002", 0.5f); BelowDial(part); }); belowTags.Add((part, c.rectTransform));
            }
            bool up = HasUp(h, UpVault); if (below.Garage) { Tag("garage", "Parking garage", 0); Tag("ramp", "Ramp from the street", 0); } else Tag("garage", "Ramp and garage", HomePlan.RampPrice + HomePlan.GarageLook); Tag("lift", "Elevator", below.Lift ? 0 : LiftBill()); Tag("vault", "Vault", up ? 0 : UpPrice(h, UpVault), up ? null : BelowNo(h, UpVault));
            if (up) { Tag("tunnel", "Tunnel", below.Tunnel ? 0 : UpPrice(h, UpTunnel), below.Tunnel ? null : BelowNo(h, UpTunnel)); } Tag("ware", "Car warehouse", below.Warehouse ? 0 : HasWare(WareHall) ? 1 : WarePrice(WareHall), below.Warehouse ? null : up ? null : "Vault first");
        }
        /// Why it can't go in yet, short enough for a tag.
        string BelowNo(HomePlace h, int bit) => !BuiltStands(h) ? "Once the house is built" : UpBlocked(h, bit);
        int LiftBill() { int n = 0; for (int l = 1; l < HomePlan.Levels; l++) if (StoryUp(l)) n++; return HomePlan.LiftPrice + n * HomePlan.LiftStory; }

        // ---------- Fingers ----------

        void BelowInput()
        {
            if (Input.touchCount >= 2)
            {
                Vector2 a = Input.GetTouch(0).position, b = Input.GetTouch(1).position, mid = (a + b) / 2; float pinch = Mathf.Max(10, Vector2.Distance(a, b)); if (stroke != 4) stroke = 4; else { belowFar *= Mathf.Clamp(buildPinch / pinch, 0.8f, 1.25f); PanBelow(mid - buildMid); } buildPinch = pinch; buildMid = mid; return;
            }
            Vector2 pos; bool down, up; if (Input.touchCount == 1) { var t = Input.GetTouch(0); pos = t.position; down = t.phase == TouchPhase.Began; up = t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled; } else { pos = Input.mousePosition; down = Input.GetMouseButtonDown(0); up = Input.GetMouseButtonUp(0); float wheel = Input.mouseScrollDelta.y; if (Mathf.Abs(wheel) > 0.01f) belowFar *= 1 - wheel * 0.08f; }
            if (stroke == 4) { if (Input.touchCount == 0) stroke = 0; return; } if (down) { if (!Hud.OverUi(pos)) { stroke = 2; strokeAt = strokeLast = pos; } return; } if (stroke == 0) return;
            if (up) { bool tap = (pos - strokeAt).magnitude <= TapSlop; stroke = 0; if (tap) BelowTap(pos); return; } if (Input.touchCount == 0 && !Input.GetMouseButton(0)) { stroke = 0; return; } if ((pos - strokeAt).magnitude > TapSlop) PanBelow(pos - strokeLast); strokeLast = pos;
        }
        void PanBelow(Vector2 d) { belowAt -= d * (belowFar * 0.77f / Screen.height); }
        public void BelowTap(Vector2 pos)
        {
            var ray = Rig.Cam.ScreenPointToRay(pos); Vector3 o = belowStage.InverseTransformPoint(ray.origin), d = belowStage.InverseTransformDirection(ray.direction); if (d.z < 0.01f) return; var p = o + d * (-o.z / d.z); var at = new Vector2(p.x, p.y);
            foreach (string part in new[] { "lift", "garage", "left", "ramp", "tunnel", "vault", "ware" }) { if (!below.Of(part).Contains(at)) continue; if (part == "lift" && !below.Lift && at.y < -3.4f && !below.Garage && !below.Vault) continue; if (part == "tunnel" && !below.Vault) continue; BelowDial(part == "left" || part == "ramp" ? "garage" : part); return; }
            if (at.y > 0) ShowBelow(false);      // the house: back up to it
        }

        /// What you can do with one part.
        public void BelowDial(string part)
        {
            var h = BelowHome; var list = new List<RadialDial.Item>(); void Add(string label, string icon, string sub, Action pick, int price = 0, string no = null) { bool rich = price <= 0 || CanBuy(Save, price); list.Add(new RadialDial.Item { Label = label, Icon = icon, Sub = no ?? (rich ? sub : ShortBy(Save, price)), Tag = price > 0 ? "$" + price.ToString("N0") : null, Enabled = no == null && rich, Pick = pick }); }
            void Again() { if (belowOn) { StandBelow(); BuildLabels(); } } string title = "Vault";
            if (part == "garage" || part == "ramp")
            {
                title = "Ramp and garage"; if (buildPlan.Ramp == 0) { int cost = HomePlan.RampPrice + HomePlan.GarageLook, all = Mathf.Max(0, buildBill) + cost; bool rich = CanBuy(Save, all); int mid = buildPlan.FitRamp(buildPlan.NX - HomePlan.Side - 4); string no = rich ? buildPlan.RampNo(mid) : ShortBy(Save, all); Add("Put it in", "automobile", "Where there's room for it beside the house", () => { Remember(); buildPlan.Ramp = mid + 1; buildPlan.Clean(); if (BuildChanged()) Sfx("metal_hit", 0.4f); }, cost, no); Add("Pick the spot", "right-arrow", "Slide it along the street yourself", () => PickTool(BuildTool.Ramp)); }
                else { Add("Garage walls", "artist-palette", Basement.Looks.Length + " looks", GarageDial); Add("Move the ramp", "right-arrow", "Slide it along the street", () => PickTool(BuildTool.Ramp)); Add("Delete it", "wastebasket", "The garage goes with it. Your cars wait at the curb", () => TakeOut(new BuildHit { Ramp = true })); list[2].Tint = Hud.Coral; }
            }
            else if (part == "lift")
            {
                title = "Elevator"; if (buildPlan.Lift == null) { int cost = LiftBill(); bool rich = CanBuy(Save, Mathf.Max(0, buildBill) + cost); var spot = rich ? SpotForLift() : null; Add("Put it in", "elevator", "In the best corner of the house", () => { Remember(); buildPlan.Lift = spot; buildPlan.Clean(); if (BuildChanged()) Sfx("metal_hit", 0.4f); }, cost, !rich ? ShortBy(Save, Mathf.Max(0, buildBill) + cost) : spot == null ? "No room is big enough for it yet" : null); Add("Pick the spot", "right-arrow", "Drag it into a room yourself", () => PickTool(BuildTool.Lift)); }
                else { Add("Move or turn it", "right-arrow", "The shaft follows, all the way down", () => { buildTurn = buildPlan.Lift.t; PickTool(BuildTool.Lift); }); Add("Delete it", "wastebasket", "Undo brings it back", () => TakeOut(new BuildHit { Lift = true })); list[1].Tint = Hud.Coral; }
            }
            else if (part == "vault")
            {
                if (!HasUp(h, UpVault)) Add(Save.garage < 2 ? "Build the vault" : "Connect your vault", "locked", Save.garage < 2 ? "One vault, under every home you own. Paid right away" : "The same vault, money and stock as at your other homes. Paid right away", () => { if (BuyUp(h, UpVault)) Again(); }, UpPrice(h, UpVault), BelowNo(h, UpVault));
                else { Add(Save.strongroom ? "Vault upgrades" : "Inner vault", "gem-stone", Save.strongroom ? "Cash, gold, wash room, guards and more" : "Rooms you build yourself, behind the vault", OpenVaultUps); Add("Its rooms and colors", "artist-palette", Save.strongroom ? "On the lit board in its hall: walls, floors, lights" : "Dig out the inner vault first", () => Toast("Ride down and tap the lit board in the inner vault's hall. You build it room by room there."), 0, Save.strongroom ? null : "Dig out the inner vault first"); }
            }
            else if (part == "tunnel") { title = "Tunnel"; if (!HasUp(h, UpTunnel)) Add("Add a tunnel stop", "locomotive", "Ride to your homes and all over the map. Paid right away", () => { if (BuyUp(h, UpTunnel)) Again(); }, UpPrice(h, UpTunnel), BelowNo(h, UpTunnel)); else { Toast("The tunnel stops here. Its station door is in the vault."); return; } }
            else
            {
                title = "Car warehouse"; bool up = HasUp(h, UpVault); foreach (int bit in new[] { WareHall, WarePlatforms, WareStacks }) { int k = bit; if (!HasWare(k)) Add(WareTitle(k), k == WareHall ? "racing-car" : k == WarePlatforms ? "sparkles" : "building-construction", k == WareHall ? "A drive-through hall with 11 spots. Paid right away" : k == WarePlatforms ? "Three lit platforms that turn your best cars" : "Two-level stacks, 12 more spots", () => { if (BuyWare(k)) Again(); }, WarePrice(k), !up ? "Vault first" : WareBlocked(k)); }
                if (HasWare(WareHall)) { if (!up) { Toast("It's there. Connect the vault to reach it from here."); return; } for (int i = 0; i < Workplace.HexColors.Length; i++) { int k = i; var (name, hex) = Workplace.HexColors[i]; list.Add(new RadialDial.Item { Label = name, Sub = "Ceiling lights", Swatch = Shapes.Hex(hex), Current = i == Save.hexLight, Pick = () => { Save.hexLight = k; if (warehouse != null) warehouse.HexColor(k); Sfx("ui_click_003", 0.4f); Again(); } }); } }
            }
            Hud.OpenDial(title, list);
        }
        /// A spot in a room on the ground floor, its back to a wall and as far from the street as it goes.
        BuiltLift SpotForLift()
        {
            BuiltLift best = null; float most = -1e9f; for (int t = 0; t < 4; t++) for (int x = HomePlan.Side; x < buildPlan.NX - HomePlan.Side; x++) for (int z = HomePlan.Front; z < buildPlan.NZ - HomePlan.Side; z++)
                    {
                        var s = new BuiltLift { x = x, z = z, t = t }; if (!buildPlan.Inside(0, x, z) || buildPlan.LiftNo(s) != null) continue; var r = HomePlan.Foot(s); int stops = 0; for (int l = 1; l < HomePlan.Levels; l++) if (buildPlan.Ok(l, r.xMin, r.yMin) && buildPlan.Slab[l, r.xMin, r.yMin] > 0 && buildPlan.Slab[l, r.xMax - 1, r.yMax - 1] > 0) stops++; float good = stops * 100 + z * 0.3f - Mathf.Abs(x - buildPlan.NX / 2) * 0.4f; for (int i = r.xMin; i < r.xMax; i++) { if (!buildPlan.Inside(0, i, r.yMax)) good += 2; if (!buildPlan.Inside(0, i, r.yMin - 1)) good += 1; } for (int i = r.yMin; i < r.yMax; i++) { if (!buildPlan.Inside(0, r.xMin - 1, i) || !buildPlan.Inside(0, r.xMax, i)) good += 2; } if (good > most) { most = good; best = s; }
                    }
            return best;
        }
    }
}

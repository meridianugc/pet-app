using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Going into Halden Tower or The Vantage, riding the glass elevator between floors, and
    /// everything you can do on each floor (the honest stuff and the black-hat stuff).
    public partial class Life
    {
        Workplace Tower;
        int towerIn = -1;            // 0 Halden, 1 Vantage, -1 outside
        bool towerRide;
        bool InTower => Tower != null && ShopIn == Tower;
        float farWas = 120, fogStartWas = 34, fogEndWas = 120;
        Text rideLabel; Image ridePill;
        readonly Dictionary<string, Thing> shopDoorThings = new Dictionary<string, Thing>();

        void SetUpTowers()
        {
            // Far from every street and every other interior, so the view from the top is only city.
            Tower = Workplace.Build(transform, "tower", new Vector3(2400, 0, 30));
            for (int k = 0; k < 5; k++) if (Town.HighRises[k] != null) TowerDoor(k);
            foreach (var s in Shops) ShopDoorway(s.id);
            RealtyPins();
            if (R.units.Count == 0 && R.apts) SeedUnits();
        }

        // ---------- Front doors on Summit Street ----------

        void TowerDoor(int kind)
        {
            var hr = Town.HighRises[kind];
            var go = new GameObject(hr.Name + " door");
            go.transform.SetParent(Town.transform, false);
            go.transform.position = hr.Door;
            var t = go.AddComponent<Thing>();
            t.Id = kind == 0 ? "halden" : kind == 1 ? "vantage" : "tower" + kind; t.Title = hr.Name;
            t.Stand = hr.Stand; t.Face = 0;
            var box = go.AddComponent<BoxCollider>(); box.center = new Vector3(0, 2, -0.6f); box.size = new Vector3(6, 4, 1.6f);
            // The whole building (and its glass elevator on the front) is tappable, not just the doorway.
            var whole = go.AddComponent<BoxCollider>();
            float fw = hr.Foot.width, fd = hr.Foot.height;
            whole.center = new Vector3(hr.Foot.center.x - hr.Door.x, Town.TowerHeight / 2, hr.Foot.center.y - hr.Door.z - 1.0f);
            whole.size = new Vector3(fw + 1, Town.TowerHeight + 4, fd + 3);
            t.Add(new Act { Name = "Go inside", Minutes = 1, Blocked = s => s.wanted > 0 ? "Not with the police on you" : null, OnDone = l => l.EnterTower(kind, 1) });
            // Straight in through the doors: no walking round (or through) the building to reach them.
            t.Menu = () =>
            {
                var list = new List<Hud.Choice>();
                foreach (var a in t.Acts)
                {
                    var act = a;
                    string why = a.Blocked?.Invoke(Save);
                    list.Add(new Hud.Choice { Title = a.Name, Sub = why, Enabled = why == null, Pick = () => { Hud.CloseMenu(); You.ResetAll(); act.OnDone?.Invoke(this); } });
                }
                return list;
            };
            if (kind >= 2)
            {
                t.Add(new Act { Name = "Take the elevator to the roof", Minutes = 1, Blocked = s => s.wanted > 0 ? "Not with the police on you" : null, OnDone = l => l.EnterTower(kind, 25) });
                return;
            }
            t.Add(new Act { Name = "Go up to your floor", Minutes = 1, Blocked = s => !(kind == 0 ? s.realty.office : s.realty.apts) ? "Only the owner has a key card" : s.wanted > 0 ? "Not with the police on you" : null, OnDone = l => l.EnterTower(kind, kind == 0 ? 24 : 24) });
            t.Add(new Act { Name = "Look into buying it", Minutes = 0, Blocked = s => (kind == 0 ? s.realty.office : s.realty.apts) ? "It's already yours" : null, OnDone = l => l.OpenRealtyApp(0) });
        }

        void ShopDoorway(string id)
        {
            var s = System.Array.Find(Shops, x => x.id == id);
            var go = new GameObject(s.name + " door");
            go.transform.SetParent(Town.transform, false);
            go.transform.position = Town.ShopDoor(id);
            var t = go.AddComponent<Thing>();
            t.Id = "shop_" + id; t.Title = s.name;
            t.Stand = Town.ShopStand(id); t.Face = RowFace(id);
            go.transform.rotation = Quaternion.Euler(0, t.Face, 0);
            var box = go.AddComponent<BoxCollider>(); box.center = new Vector3(0, 1.3f, 0.2f); box.size = new Vector3(2.2f, 2.6f, 1.0f);
            // The rest (checking on it, running cash through the register) is at the desk inside.
            t.Add(new Act { Name = "Go inside", Minutes = 0, Blocked = sv => sv.wanted > 0 ? "Not with the police after you" : null, OnDone = l => l.EnterRow(id) });
            t.Add(new Act { Name = "Buy " + s.name + " · $" + s.price.ToString("N0"), Minutes = 2, Line = "Who do I talk to about buying this place?", Blocked = sv => sv.realty.biz.Contains(id) ? "It's already yours" : !CanBuy(sv, s.price) ? ShortBy(sv, s.price) : null, OnDone = l => l.BuyShop(id) });
            shopDoorThings[id] = t;
        }

        static int ShopIndex(string id) => System.Array.FindIndex(Shops, x => x.id == id) + 1;

        void CheckShop(string id)
        {
            var s = System.Array.Find(Shops, x => x.id == id);
            int tip = Mathf.RoundToInt(s.daily * (0.15f + SkillLevel(Skill.Business) * 0.02f));
            Earn(tip, "Extra business today at " + s.name);
            string[] lines =
            {
                "Busy lunch rush. The new sign is working.",
                "Supplier raised prices again, but we're fine.",
                "Regulars keep asking when you'll stop by.",
                "Quiet morning, packed afternoon.",
            };
            Toast(s.name + ": \"" + lines[(Save.day + ShopIndex(id)) % lines.Length] + "\"");
        }

        /// Ring up fake sales: dirty cash goes in the register, comes out clean (12% fee).
        void ShopWash(string id)
        {
            var s = System.Array.Find(Shops, x => x.id == id);
            int amount = Mathf.Min(Save.dirty, s.clean);
            if (amount <= 0) return;
            int fee = Mathf.RoundToInt(amount * 0.12f);
            Save.dirty -= amount;
            Save.money += amount - fee;
            Save.laundered += amount - fee;
            Save.heat = Mathf.Min(100, Save.heat + 1.5f);
            R.tapDay = Save.day * 10 + ShopIndex(id);
            Sfx("jingle_money", 0.5f);
            Toast("Rang up $" + amount.ToString("N0") + " of \"sales\" at " + s.name + ". $" + (amount - fee).ToString("N0") + " came out clean.");
        }

        // ---------- In and out ----------

        void EnterTower(int kind, int floor)
        {
            if (Tower == null) return;
            if (!TowerOpen(kind)) floor = 1;
            Hud.CloseModal();
            ShopIn = Tower;
            towerIn = kind;
            BuildFloor(kind, floor);
            You.ResetAll();
            You.Grid = Tower.Grid;
            You.Place(floor == 1 ? Tower.O + new Vector3(14, 0, 2.4f) : Tower.CabOutside, floor == 1 ? 0 : 180);
            MochiAway = true;
            farWas = Rig.Cam.farClipPlane; fogStartWas = RenderSettings.fogStartDistance; fogEndWas = RenderSettings.fogEndDistance;
            Rig.Cam.farClipPlane = 1000;
            RenderSettings.fogStartDistance = 170; RenderSettings.fogEndDistance = 760;
            TowerCamera(true);
            Sfx("ui_open_002", 0.5f);
            if (kind >= 2)
            {
                if (floor != 1) Toast("Straight up to the " + (floor >= 25 ? "roof" : "floor " + floor) + " of " + TowerName(kind) + ".");
                else if (Save.First("tower" + kind))
                    Toast(TowerName(kind) + ". Elevators behind the front desk, fire stairs behind the red door. Orange rings by the windows upstairs are sniper spots.");
            }
            else if (floor != 1) Toast("You badge in and ride straight up to " + FloorName(kind, floor) + ".");
            else if (Save.First(kind == 0 ? "halden" : "vantage"))
                Toast(kind == 0
                    ? (R.office ? "Your tower. Take the glass elevator behind reception to any floor." : "Halden Tower's lobby. Marcus runs the desk. The elevators are key-card only.")
                    : (R.apts ? "Your building. Celeste runs the desk; the glass elevator goes to every floor." : "The Vantage. Residents only past the concierge."));
        }

        void LeaveTower()
        {
            if (!InTower) return;
            int kind = towerIn;
            if (Save.wanted >= 2) ClearFoes();   // the ones inside stay inside; the street ones find you
            raidNext = -1;
            ShopIn = null;
            towerIn = -1;
            Tower.TowerAway();
            You.ResetAll();
            You.Grid = null;
            var stand = Town.HighRises[kind] != null ? Town.HighRises[kind].Stand : Town.HaldenStand;
            You.Place(stand, 180);
            Rig.Cam.farClipPlane = farWas;
            RenderSettings.fogStartDistance = fogStartWas; RenderSettings.fogEndDistance = fogEndWas;
            Rig.Mode = CameraRig.View.Overview;
            Rig.Bounds = Town.CamBounds;
            Rig.Focus = stand; Rig.Yaw = 0; Rig.Pitch = 34; Rig.Distance = 26;
            Rig.FollowTarget = You.transform;
            Rig.Snap();
        }

        void TowerCamera(bool snap)
        {
            Rig.Mode = CameraRig.View.Overview;
            Rig.FollowTarget = null;
            Rig.Bounds = Tower.Bounds;
            Rig.Focus = Tower.Center + new Vector3(0, 0, -0.6f);
            Rig.Yaw = 0; Rig.Pitch = 50; Rig.Distance = 25;
            if (snap) Rig.Snap();
            Rig.EnterRoom(You.transform.eulerAngles.y);   // over your shoulder, unless you like it high
        }

        void BuildFloor(int kind, int floor)
        {
            MakeFloor(kind, floor);
            RaidNewFloor();
            Tower.TowerRide(false, floor);
        }

        /// The floor and everything you can do on it. Riding, it's made while the cab still stands behind its shut doors.
        void MakeFloor(int kind, int floor)
        {
            Tower.BuildTowerFloor(kind, floor, R);
            Tower.CabDoors(0);
            Tower.Daylight(darkness);
            TowerActs(kind, floor);
            R.lastFloor = floor; R.lastTower = kind;
        }

        public static string FloorName(int kind, int f)
        {
            if (kind >= 2) return f == 1 ? "the lobby" : f >= 25 ? "the roof" : "floor " + f + " (" + Workplace.HighriseTenant(kind, f) + ")";
            string named = kind == 0 ? (f < HaldenFloorNames.Length ? HaldenFloorNames[f] : "") : (f < VantageFloorNames.Length ? VantageFloorNames[f] : "");
            if (!string.IsNullOrEmpty(named)) return named;
            return kind == 0 ? "floor " + f : "floor " + f + " (units " + f + "A-" + f + "D)";
        }

        string FloorLabel(int kind, int f)
        {
            if (kind >= 2) return Workplace.HighriseTenant(kind, f);
            if (kind == 1) { string n = kind == 1 && f < VantageFloorNames.Length ? VantageFloorNames[f] : ""; return string.IsNullOrEmpty(n) ? "Units " + f + "A-D" : n; }
            if (!string.IsNullOrEmpty(HaldenFloorNames[f])) return HaldenFloorNames[f];
            var l = LeaseOn(f);
            return l == null ? "Vacant" : l.front ? FrontName : Companies[l.co].name;
        }

        /// The view from the street side of your tower's elevator: every few seconds the outside cabs slide up or down.
        void TowerTick()
        {
            if (Town == null) return;
            Facade.SetDark(darkness);
            float t = Time.time;
            for (int i = 0; i < Town.TowerCabs.Count; i++)
            {
                var (cab, y0, y1) = Town.TowerCabs[i];
                if (cab == null) continue;
                float cycle = 46 + i * 9, p = Mathf.Repeat(t + i * 17, cycle) / cycle;
                float k = p < 0.4f ? Smooth01(p / 0.4f) : p < 0.5f ? 1 : p < 0.9f ? 1 - Smooth01((p - 0.5f) / 0.4f) : 0;
                var lp = cab.localPosition; lp.y = Mathf.Lerp(y0, y1, k); cab.localPosition = lp;
            }
            if (InTower) RaidTick();
            if (InTower && !towerRide && !Hud.Busy && You.Current == null)
            {
                // Walking out the front doors on the lobby floor takes you outside.
                var p = You.transform.position;
                if (Tower.OnFloor == 1 && p.z < Tower.O.z + 0.7f && Mathf.Abs(p.x - Tower.O.x - 14) < 2) LeaveTower();
            }
        }

        static float Smooth01(float x) { x = Mathf.Clamp01(x); return x * x * (3 - 2 * x); }

        // ---------- The elevator ----------

        void OpenFloorPicker()
        {
            int kind = towerIn;
            if (!TowerOpen(kind)) { Toast(kind == 0 ? "Marcus: \"Key card only past this point, sorry.\"" : "Celeste: \"Residents only, I'm afraid.\"", true); return; }
            var under = Basement.UnderTower(kind);
            Hud.OpenModal(TowerName(kind) + " · elevator", new Vector2(1300, under != null ? 790 : 720), out var body);
            FloorPad(body, f => f.ToString(), f => FloorLabel(kind, f), f => kind == 0 && System.Array.IndexOf(OfficeFloors, f) >= 0 && LeaseOn(f) == null, f => { if (f != Tower.OnFloor) { Hud.CloseModal(); StartCoroutine(RideTo(f)); } }, -1, under == null ? (System.Action)null : () => { Hud.CloseModal(); StartCoroutine(RideToGarage(under)); });
        }

        /// Round brass elevator buttons, each with a picture of what's up there. Yours is lit.
        void FloorPad(RectTransform body, System.Func<int, string> number, System.Func<int, string> label, System.Func<int, bool> empty, System.Action<int> go, int at = -1, System.Action garage = null)
        {
            if (at < 0) at = Tower.OnFloor;
            float tall = garage != null ? 106 : 118;      // a sixth row for the garage
            for (int i = 0; i < (garage != null ? 26 : 25); i++)
            {
                int f = 25 - i;
                bool here = f == at, dark = f > 0 && empty(f);
                var cell = Ui.Rect("Floor " + f, body);
                Ui.Place(cell, new Vector2(0, 1), new Vector2(0, 1), new Vector2(i % 5 * 246, -(i / 5) * tall), new Vector2(240, tall - 4));
                var rim = Ui.Panel("Rim", cell, here ? Hud.Gold : new Color(0.72f, 0.76f, 0.84f, dark ? 0.25f : 0.7f), true); rim.type = Image.Type.Simple;
                Ui.Place(rim.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(4, 0), new Vector2(92, 92));
                var face = Ui.Panel("Face", rim.transform, here ? new Color(0.35f, 0.26f, 0.08f) : new Color(0.1f, 0.12f, 0.19f), true); face.type = Image.Type.Simple; face.raycastTarget = false;
                Ui.Stretch(face.rectTransform, 5, 5, 5, 5);
                var n = Ui.Label("N", rim.transform, f == 0 ? "P" : number(f), 36, here ? Hud.Gold : dark ? Hud.Muted : Color.white, true);
                Ui.Stretch(n.rectTransform);
                string what = f == 0 ? "Parking garage" : label(f);
                var art = Hud.Art(cell, ActIcons.Card(what, "tower"), new Vector2(0, 0), 44);
                art.rectTransform.anchoredPosition = new Vector2(50, 22);
                art.color = new Color(1, 1, 1, dark ? 0.3f : 1);
                var t = Ui.Label("What", cell, what, 16, dark ? Hud.Muted : Color.white, true);
                Hud.Fit(t, 10);
                Ui.Place(t.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(100, 10), new Vector2(138, 42));
                var btn = rim.gameObject.AddComponent<Button>();
                btn.onClick.AddListener(() => { Sfx("ui_click_002", 0.6f); if (f > 0) go(f); else if (!here) garage(); });
            }
        }

        IEnumerator RideTo(int target)
        {
            if (towerRide || !InTower) yield break;
            yield return RideSafely(RideSteps(target));
        }

        /// However the ride (or the climb) ends, even on an error half way, you get your stick and your feet back.
        IEnumerator RideSafely(IEnumerator ride)
        {
            // The parts of a ride (boarding, the way up, getting out) are stepped here too, so an error in one is caught.
            var steps = new Stack<IEnumerator>(); steps.Push(ride);
            while (true)
            {
                bool more;
                try { more = steps.Peek().MoveNext(); }
                catch (System.Exception e) { Broke("tower ride", e); break; }
                if (!more) { steps.Pop(); if (steps.Count == 0) yield break; continue; }
                if (steps.Peek().Current is IEnumerator part && !(part is CustomYieldInstruction)) { steps.Push(part); continue; }
                yield return steps.Peek().Current;
            }
            towerRide = false; climbing = false;
            if (garageRide) { garageRide = false; Basement.Riding = false; } OffLift();
            RideLabel(false, 1, true); AirSounds.Ride("lift", 0);
            Hud.SetGameUi(false);
            if (!InTower) yield break;
            Tower.TowerRide(false, Tower.OnFloor);
            Tower.CabDoors(0);
            You.ResetAll();
            You.Grid = Tower.Grid;
            You.Place(Tower.CabOutside, 180);
            TowerCamera(true);
        }

        /// Something put the thumbstick away and nothing on screen explains why: bring it back.
        float stickGone;
        void StickTick()
        {
            bool busy = miniPanel != null || bowling || InBootCamp || palmBusy || legendRoot != null || drillUp || towerRide || garageRide || armyScript;
            if (!Hud.StickAway || busy || Hud.Busy || Building) { stickGone = 0; return; }
            stickGone += Time.unscaledDeltaTime;
            if (stickGone < 1) return;
            stickGone = 0;
            Hud.SetGameUi(false);
            Perf?.Write("the stick was away for no reason, brought it back");
        }

        IEnumerator RideSteps(int target)
        {
            if (towerRide || !InTower) yield break;
            towerRide = true;
            int kind = towerIn;
            var T = Tower;
            float from = T.OnFloor;
            yield return TowerBoard();
            yield return TowerRun(from, target);
            yield return TowerArrive(kind, target);
        }

        /// Call the cab, walk in and turn to the glass; the doors close behind you.
        IEnumerator TowerBoard()
        {
            var T = Tower;
            Hud.CloseMenu(); Hud.SetGameUi(true);     // no stick and no buttons from the press on
            You.ResetAll();
            // Press the call button and the doors slide open.
            You.Hands?.Press(T.CallButton);
            yield return new WaitForSecondsRealtime(0.55f);
            Sfx("ui_click_002", 0.6f);
            yield return Doors(0, 1, 0.7f);
            You.WalkTo(T.CabStand);
            for (float w = 0; w < 4 && You.Moving; w += RideStep) yield return null;
            if ((You.transform.position - T.CabStand).magnitude > 0.05f) { You.StepTo(T.CabStand); for (float w = 0; w < 1 && You.Moving; w += RideStep) yield return null; }
            You.transform.position = T.CabStand;
            // Round to the doors, press the button beside them and see them shut.
            yield return RideTurn(180, 0.6f);
            You.Hands?.Press(T.CabButton);
            yield return new WaitForSecondsRealtime(0.5f);
            Sfx("ui_click_002", 0.5f);
            yield return Doors(1, 0, 0.7f);
        }

        /// The ride's own clock: a slow frame makes it wait, not jump.
        static float RideStep => Time.captureDeltaTime > 0 ? Time.deltaTime : Mathf.Min(Time.unscaledDeltaTime, 1 / 20f);

        /// Turns you on the spot; through your own eyes the view goes along.
        IEnumerator RideTurn(float yaw, float seconds)
        {
            Rig.LetBodyLead(); float from = You.transform.eulerAngles.y;
            for (float t = 0; t < 1; t += RideStep / seconds) { You.transform.rotation = Quaternion.Euler(0, Mathf.LerpAngle(from, yaw, Smooth01(t)), 0); yield return null; }
            You.transform.rotation = Quaternion.Euler(0, yaw, 0);
        }

        /// The ride. 'moving': it was already on its way up from the garage; 'on': it carries on down there.
        IEnumerator TowerRun(float from, int target, bool moving = false, bool on = false)
        {
            var T = Tower; bool eyes = CameraRig.FirstPerson;
            Hud.SetGameUi(true);     // the stick goes away for the ride...
            RideLabel(true, Mathf.RoundToInt(from), target > from);
            T.TowerRide(true, from);
            // The floor you're going to is made now, behind shut doors in a cab that stands still, so nothing stops the ride.
            if (!on && T.OnFloor != target) { yield return null; MakeFloor(towerIn, target); T.TowerRide(true, from); yield return null; }
            Rig.Mode = CameraRig.View.Overview;
            if (eyes) { Rig.FollowTarget = You.transform; Rig.LetBodyLead(); }
            else
            {
                Rig.FollowTarget = null;
                var cab = T.CabCenter;
                Rig.Bounds = new Rect(cab.x - 12, cab.z - 12, 24, 24);
                Rig.Focus = cab + new Vector3(0, 0.2f, 0); Rig.Yaw = 205; Rig.Pitch = 9; Rig.Distance = 8.5f;
            }
            float dist = Mathf.Abs(target - from), dur = 2.6f + dist * 0.38f, was = from, body = You.transform.eulerAngles.y; bool mine = false;
            float turnBack = on ? 2 : 1 - Mathf.Min(0.4f, 1.3f / dur);      // time to face the doors again
            for (float t = 0; t < 1; t += RideStep / dur)
            {
                float k = moving ? 1 - (1 - t) * (1 - t) : on ? t * t : t < 0.5f ? 2 * t * t : 1 - Mathf.Pow(-2 * t + 2, 2) / 2;
                float level = Mathf.Lerp(from, target, k), speed = RideStep > 0 ? Mathf.Abs(level - was) / RideStep : 0; was = level;
                T.TowerLevel(level);
                AirSounds.Ride("lift", 0.08f + Mathf.Clamp01(speed / 5) * 0.6f);
                RideLabel(true, Mathf.RoundToInt(level), target > from);
                // Out to the view, and back to the doors before they open. Look somewhere yourself and you stay turned that way.
                if (eyes && t < turnBack && Rig.LookedAgo < 1) { body = Rig.Yaw; mine = true; }
                else if (t >= turnBack || !mine) { float want = t < turnBack ? 0 : 180; body = Mathf.MoveTowardsAngle(body, want, RideStep * 170 * Mathf.Clamp01(Mathf.Abs(Mathf.DeltaAngle(body, want)) / 45 + 0.08f)); }
                You.transform.rotation = Quaternion.Euler(0, body, 0);
                if (!eyes) Rig.Yaw = 205 + Mathf.Sin(t * Mathf.PI) * 30;   // drift round a little to show it off
                yield return null;
            }
            T.TowerLevel(target); AirSounds.Ride("lift", 0);
        }

        IEnumerator TowerArrive(int kind, int target)
        {
            var T = Tower; bool eyes = CameraRig.FirstPerson;
            Sfx("jingle_skill", 0.35f);
            if (T.OnFloor != target) MakeFloor(kind, target);
            T.TowerRide(false, target); T.Daylight(darkness); RaidNewFloor();
            You.Grid = T.Grid;
            You.transform.position = T.CabStand;
            yield return RideTurn(180, Mathf.Abs(Mathf.DeltaAngle(You.transform.eulerAngles.y, 180)) < 3 ? 0.05f : 0.5f);
            RideLabel(false, target, true);
            Hud.SetGameUi(false);    // ...and comes back when the doors open
            if (eyes) { Rig.Mode = CameraRig.View.Overview; Rig.Bounds = T.Bounds; Rig.FollowTarget = You.transform; } else TowerCamera(false);
            yield return Doors(0, 1, 0.7f);
            You.WalkTo(T.CabOutside);
            for (float w = 0; w < 3 && You.Moving; w += RideStep) yield return null;
            yield return Doors(1, 0, 0.7f);
            towerRide = false;
            Toast(target + " · " + FloorLabel(kind, target));
        }

        IEnumerator Doors(float a, float b, float seconds)
        {
            AirSounds.Under("lift_doors", 0.5f);
            for (float t = 0; t < 1; t += RideStep / seconds) { Tower.CabDoors(Mathf.Lerp(a, b, Smooth01(t))); yield return null; }
            Tower.CabDoors(b);
        }

        void RideLabel(bool on, int floor, bool up) => RideLabel(on, floor < 1 ? "P" : floor == 1 ? "L" : floor.ToString(), up);
        void RideLabel(bool on, string floor, bool up)
        {
            if (ridePill == null)
            {
                ridePill = Ui.Panel("Floor", Hud.Root, new Color(0.08f, 0.1f, 0.16f, 0.88f), false, 1.4f);
                Ui.Place(ridePill.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -40), new Vector2(300, 110));
                rideLabel = Ui.Label("Text", ridePill.transform, "", 54, Color.white, true);
                Ui.Stretch(rideLabel.rectTransform, 10, 10, 6, 6);
            }
            ridePill.gameObject.SetActive(on);
            if (on) rideLabel.text = (up ? "▲ " : "▼ ") + floor;
        }

        // ---------- Leasing visits ----------

        /// From the floors list: ride straight to that floor.
        void VisitFloor(int kind, int floor)
        {
            bool owner = kind == 0 ? R.office : R.apts;
            if (!owner) return;
            if (InTower && towerIn == kind) { StartCoroutine(RideTo(floor)); return; }
            if (Inside || InCar) { SetWaypoint(kind == 0 ? Town.HaldenStand : Town.VantageStand, kind == 0 ? "Halden Tower" : "The Vantage"); Toast("Head to the building first. It's marked on your map."); return; }
            SetWaypoint(kind == 0 ? Town.HaldenStand : Town.VantageStand, kind == 0 ? "Halden Tower" : "The Vantage", () => EnterTower(kind, floor));
            Toast("Marked on your map. Walk in and you'll go straight up to floor " + floor + ".");
        }

        // ---------- What every floor does ----------

        Thing TT(string id) => Tower.Things.Find(t => t.Id == id);
        Avatar TP(string id) => Tower.People.TryGetValue(id, out var a) ? a : null;

        void TowerActs(int kind, int f)
        {
            var T = Tower;
            if (T.CallPanel != null)
            {
                T.CallPanel.Title = "Elevator · floor " + f;
                T.CallPanel.Add(new Act { Name = "Take the elevator", Dial = true, Minutes = 0, OnDone = l => l.OpenFloorPicker() });
            }
            var exit = TT("exit");
            if (exit != null) exit.Add(new Act { Name = kind >= 2 ? "Go out to the street" : "Go out to Summit Street", Minutes = 0, OnDone = l => l.LeaveTower() });
            if (kind == 0) HaldenActs(f); else if (kind == 1) VantageActs(f); else HighriseActs(kind, f);
            StairAndWindowActs(kind, f);
            if (kind == 1 && f == 24 && R.apts) WireHome(T, HomeOf("tower"));
        }

        void HaldenActs(int f)
        {
            Thing t;
            if ((t = TT("guard")) != null)
            {
                t.Add(new Act { Name = "Chat with Marcus", Minutes = 5, Main = Need.Social, Gain = 50, Move = "Talk", OnDone = l => l.NpcLine(l.TP("guard"), l.MarcusLine()) });
                t.Add(new Act
                {
                    Name = "Slip Marcus an envelope · $500", Minutes = 3, Move = "Shake", Line = "For the coffee fund.",
                    Blocked = s => !s.realty.office ? "He doesn't know you yet" : s.realty.envelopeDay == s.day ? "He already looked the other way today" : !CanBuy(s, 500) ? "You need $500" : null,
                    OnDone = l => { l.Spend(500, "Envelope for Marcus"); l.R.envelopeDay = l.Save.day; l.Save.heat = Mathf.Max(0, l.Save.heat - 12); l.NpcLine(l.TP("guard"), "Visitor log? Never heard of it."); l.Toast("Marcus keeps your visitors off the books today. Heat " + Mathf.RoundToInt(l.Save.heat) + "/100"); },
                });
                t.Add(new Act { Name = "Ask about buying the tower", Minutes = 0, Blocked = s => s.realty.office ? "You own it" : null, OnDone = l => l.OpenRealtyApp(0) });
            }
            if ((t = TT("directory")) != null)
                t.Add(new Act { Name = "Read the directory", Minutes = 0, OnDone = l => l.ShowDirectory() });
            if ((t = TT("coffee")) != null)
                t.Add(new Act { Name = "Grab a coffee · $6", Minutes = 6, Cost = 6, Main = Need.Energy, Gain = 60, Prop = "mug", Line = "Large oat latte, please.", Done = "Good coffee in this building." });

            if ((t = TT("packages")) != null)
            {
                t.Add(new Act { Name = "Help sort the mail", Minutes = 20, Move = "Box", Main = Need.Fun, Gain = 10, Trains = Skill.Business, Xp = 10, Line = "Where does this one go?" });
                t.Add(new Act
                {
                    Name = "Intercept a tenant's package", Minutes = 6, Move = "Box", Line = "This one's... mine now.",
                    Blocked = s => !s.realty.office ? "You'd get caught. Own the building first" : s.realty.packageDay == s.day ? "Too risky twice in one day" : null,
                    OnDone = l => l.InterceptPackage(),
                });
            }
            if ((t = TT("freight")) != null)
                t.Add(new Act
                {
                    Name = "Ship product out by freight", Minutes = 10, Move = "Box", Line = "Load it with the office supplies.",
                    Blocked = s => !s.realty.office ? "Not your loading dock" : !s.dealOn ? "Nothing to ship" : s.realty.freightDay == s.day ? "One shipment a day" : TotalStock(s) < 10 ? "You need at least 10 bags in your stash" : null,
                    OnDone = l => l.FreightShip(),
                });

            for (int i = 0; i < Workplace.Stalls.Length; i++)
                if ((t = TT("stall" + i)) != null)
                {
                    string n = Workplace.Stalls[i].name;
                    t.Add(new Act { Name = "Order lunch · $14", Minutes = 20, Cost = 14, Main = Need.Hunger, Gain = 140, Prop = "plate", Line = "One of those, please.", Done = n + " never misses." });
                }
            if ((t = TT("courtoffice")) != null)
            {
                t.Add(new Act
                {
                    Name = "Lease the stalls out · +$300/day", Minutes = 10, Move = "Write",
                    Blocked = s => !s.realty.office ? "Only the owner can" : s.realty.stalls ? "Already leased" : null,
                    OnDone = l => { l.R.stalls = true; l.Toast("Three vendors signed. The food court pays $300 a day now."); },
                });
                t.Add(new Act
                {
                    Name = "Sell under the counter", Minutes = 15, Move = "Shake",
                    Blocked = s => !s.dealOn ? "Selling what?" : s.wanted > 0 ? "Not with the police on you" : TotalStock(s) <= 0 ? "Your stash is empty" : s.realty.cookDay == s.day ? "Lunch crowd's tapped out today" : null,
                    OnDone = l => l.TowerSell("office workers on their lunch break", 3, 6, "cookDay"),
                });
            }

            if ((t = TT("treadmill")) != null)
                t.Add(new Act { Name = "Run on the treadmill", Minutes = 30, Anim = "run", Main = Need.Fun, Gain = 20, Trains = Skill.Fitness, Xp = 40, Also = new[] { (Need.Hygiene, -20f) }, Line = "Let's do 5K." });
            if ((t = TT("weights")) != null)
                t.Add(new Act { Name = "Lift weights", Minutes = 30, Move = "Lift", Main = Need.Fun, Gain = 15, Trains = Skill.Fitness, Xp = 45, Also = new[] { (Need.Hygiene, -15f) } });
            if ((t = TT("trainer")) != null)
            {
                t.Add(new Act { Name = "Book a training session · $60", Minutes = 30, Cost = 60, Move = "Lift", Trains = Skill.Fitness, Xp = 90, Line = "Push me." });
                t.Add(new Act
                {
                    Name = "Move \"supplements\" through the gym", Minutes = 15, Move = "Shake",
                    Blocked = s => !s.dealOn ? "Selling what?" : s.wanted > 0 ? "Not now" : TotalStock(s) <= 0 ? "Your stash is empty" : s.realty.phonesDay == s.day ? "Done for today" : null,
                    OnDone = l => l.TowerSell("gym rats", 2, 5, "phonesDay"),
                });
            }

            if ((t = TT("podium")) != null)
            {
                t.Add(new Act
                {
                    Name = "Host a conference · $2,000", Minutes = 45, Cost = 2000, Move = "Talk", Trains = Skill.Charisma, Xp = 60, Line = "Thank you all for coming.",
                    Blocked = s => !s.realty.office ? "Book it through the owner" : s.realty.confDay >= 0 && s.day - s.realty.confDay < 3 ? "Next one in " + (3 - (s.day - s.realty.confDay)) + " day(s)" : null,
                    OnDone = l => l.HostConference(),
                });
                t.Add(new Act
                {
                    Name = "Pitch investors on a \"sure thing\"", Minutes = 30, Move = "Talk", Trains = Skill.Charisma, Xp = 40, Line = "Ground floor. Guaranteed returns.",
                    Blocked = s => !s.realty.office ? "Not your room" : s.realty.pitchDay == s.day ? "They need a day to forget the last one" : null,
                    OnDone = l => l.PitchInvestors(),
                });
            }
            if ((t = TT("boardtable")) != null)
                t.Add(new Act { Name = "Sit in on a meeting", Minutes = 30, Move = "Write", Trains = Skill.Business, Xp = 30, Main = Need.Social, Gain = 20, Line = "Mind if I listen in?" });

            if ((t = TT("monitors")) != null)
            {
                t.Add(new Act
                {
                    Name = "Wipe today's camera footage", Minutes = 10, Move = "Type",
                    Blocked = s => !s.realty.office ? "Security won't let you" : s.realty.camDay == s.day ? "Already wiped" : null,
                    OnDone = l => { l.R.camDay = l.Save.day; l.Save.heat = Mathf.Max(0, l.Save.heat - 18); if (l.Save.wanted > 0 && l.Save.wanted <= 2) { l.Save.wanted = 0; l.ClearFoes(); } l.Toast("\"Recording error.\" Nobody saw anything. Heat " + Mathf.RoundToInt(l.Save.heat) + "/100"); },
                });
                t.Add(new Act { Name = "Watch the street cams", Minutes = 15, Move = "Point", Main = Need.Fun, Gain = 15, OnDone = l => l.Toast(l.Save.heat > 40 ? "An unmarked car circled the block twice. Somebody's watching." : "Quiet out there. No cops near the building.") });
            }
            if ((t = TT("ops")) != null)
            {
                t.Add(new Act
                {
                    Name = "Put security on your payroll · $200/day", Minutes = 5, Move = "Write",
                    Blocked = s => !s.realty.office ? "Not yours" : s.realty.guard ? "They already work for you" : null,
                    OnDone = l => { l.R.guard = true; l.Toast("Security works for you now: no visitor logs, cameras skip your floors. Heat cools faster in the building."); },
                });
                t.Add(new Act { Name = "Read the building report", Minutes = 0, OnDone = l => l.OpenOfficeBooks() });
            }

            if ((t = TT("racks")) != null)
            {
                t.Add(new Act
                {
                    Name = "Install crypto mining rigs · $25,000", Minutes = 30, Move = "Repair",
                    Blocked = s => !s.realty.office ? "Not your servers" : s.realty.mining ? "They're humming already" : !CanBuy(s, 25000) ? "You need $25,000" : null,
                    OnDone = l => { l.PayBusiness(25000, "Mining rigs"); l.R.mining = true; l.Toast("Rigs installed on the building's power. About $900 a day, and the tenants pay the electric."); l.BuildFloor(0, 21); },
                });
                t.Add(new Act { Name = "Check the rigs", Minutes = 10, Move = "Type", Blocked = s => !s.realty.mining ? "No rigs yet" : null, OnDone = l => l.Toast("Hash rate's steady. Yesterday's take was about $900.") });
            }
            if ((t = TT("tap")) != null)
                t.Add(new Act
                {
                    Name = "Tap the tenants' network", Minutes = 20, Move = "Type", Trains = Skill.Business, Xp = 30,
                    Blocked = s => !s.realty.office ? "Not your building" : s.realty.leases.Count == 0 ? "No tenants to listen to" : s.realty.tipDay == s.day ? "Already got today's dirt" : null,
                    OnDone = l => l.TapNetwork(),
                });

            if ((t = TT("terminal")) != null)
                t.Add(new Act { Name = "Trade stocks", Minutes = 0, OnDone = l => l.OpenTrading() });

            if ((t = TT("phones")) != null)
                t.Add(new Act
                {
                    Name = "Work the phones", Minutes = 30, Pose = Pose.Sit, Move = "Call", Trains = Skill.Charisma, Xp = 40, Line = "Sir, this is a once-in-a-lifetime opportunity.",
                    Blocked = s => !s.realty.office ? "Not your operation" : s.wanted > 0 ? "Not now" : null,
                    OnDone = l => l.WorkPhones(),
                });
            if ((t = TT("callboard")) != null)
            {
                t.Add(new Act
                {
                    Name = "Hire a caller · $3,000", Minutes = 5, Move = "Shake",
                    Blocked = s => !s.realty.office ? "Not your operation" : s.realty.callers >= 6 ? "Every desk is full" : !CanBuy(s, 3000) ? "You need $3,000" : null,
                    OnDone = l => { l.PayBusiness(3000, "New caller"); l.R.callers++; l.Toast("Caller #" + l.R.callers + " is dialing. Each one brings in about $260 a day, and a little heat."); l.BuildFloor(0, 23); },
                });
                t.Add(new Act
                {
                    Name = "Shut it down for a while", Minutes = 5,
                    Blocked = s => s.realty.callers <= 0 ? "Nobody's working" : null,
                    OnDone = l => { l.R.callers = 0; l.Save.heat = Mathf.Max(0, l.Save.heat - 10); l.Toast("Phones unplugged, desks cleared. The boiler room goes dark."); l.BuildFloor(0, 23); },
                });
            }

            if ((t = TT("execdesk")) != null)
            {
                t.Add(new Act { Name = "Run the building", Minutes = 0, OnDone = l => l.OpenOfficeBooks() });
                t.Add(new Act { Name = "See who wants space", Minutes = 0, OnDone = l => l.OpenProspects() });
                t.Add(new Act
                {
                    Name = "Cook the books", Minutes = 30, Pose = Pose.Sit, Move = "Type", Trains = Skill.Business, Xp = 35,
                    Blocked = s => !s.dealOn || s.dirty <= 0 ? "No dirty cash to clean" : s.realty.cookedDay == s.day ? "Once a day, or the auditors notice" : null,
                    OnDone = l => l.CookBooks(),
                });
                t.Add(new Act { Name = "Work on deals", Minutes = 45, Pose = Pose.Sit, Move = "Type", Trains = Skill.Business, Xp = 60, PayBySkill = true, Pay = 220, Line = "Let's make some money." });
            }
            if ((t = TT("safe")) != null)
            {
                t.Add(new Act { Name = "Stash dirty cash in the safe", Minutes = 3, Move = "Count", Blocked = s => s.dirty <= 0 ? "No dirty cash on you" : null, OnDone = l => { int n = l.Save.dirty; l.Save.safeCash += n; l.Save.dirty = 0; l.Toast("$" + n.ToString("N0") + " locked in the wall safe. Raids won't find it. Safe: $" + l.Save.safeCash.ToString("N0")); } });
                t.Add(new Act { Name = "Take cash out of the safe", Minutes = 3, Move = "Count", Blocked = s => s.safeCash <= 0 ? "It's empty" : null, OnDone = l => { int n = l.Save.safeCash; l.Save.dirty += n; l.Save.safeCash = 0; l.Toast("Took $" + n.ToString("N0") + " out of the safe."); } });
            }
            if ((t = TT("barcart")) != null)
                t.Add(new Act { Name = "Pour a drink", Minutes = 10, Move = "Pour", Main = Need.Fun, Gain = 40, Line = "To the top floor.", OnDone = l => l.Sip(1) });
            if ((t = TT("dana")) != null)
            {
                t.Add(new Act { Name = "Ask Dana for the numbers", Minutes = 3, Move = "Talk", OnDone = l => l.NpcLine(l.TP("dana"), l.DanaLine(), 5) });
                t.Add(new Act
                {
                    Name = "Hire a leasing broker · $350/day", Minutes = 3, Move = "Talk",
                    Blocked = s => s.realty.broker ? "Already on the job" : null,
                    OnDone = l => { l.R.broker = true; l.Toast("Dana hired a broker. Twice as many companies will come looking."); },
                });
                t.Add(new Act
                {
                    Name = "Set up a shell company on a floor", Minutes = 5, Move = "Write",
                    Blocked = s => !s.dealOn ? "You've got nothing to hide. Yet" : s.realty.leases.Exists(x => x.front) ? FrontName + " already has a floor" : FirstVacant(s.realty) < 0 ? "No vacant floor" : null,
                    OnDone = l => l.MakeFront(),
                });
            }

            if ((t = TT("heli")) != null)
            {
                t.Add(new Act
                {
                    Name = "Fly home · $2,500", Minutes = 1, Move = "Rail",
                    Blocked = s => !s.realty.office ? "Not your helicopter" : !CanBuy(s, 2500) ? "You need $2,500" : null,
                    OnDone = l => l.StartCoroutine(l.FlyHome()),
                });
                t.Add(new Act
                {
                    Name = "Meet Los Halcones", Minutes = 20, Move = "Shake", Line = "You brought it?",
                    Blocked = s => !s.dealOn ? "Who?" : s.realty.cartelDay >= 0 && s.day - s.realty.cartelDay < 3 ? "They land every third night" : s.minute < 20 * 60 && s.minute > 5 * 60 ? "They only land after 8 PM" : null,
                    OnDone = l => l.CartelMeet(),
                });
            }
            if ((t = TT("view")) != null)
                t.Add(new Act { Name = "Take in the view", Minutes = 15, Main = Need.Fun, Gain = 60, Move = "Arms", Line = "All of this. Mine." });

            if ((t = TT("tenant")) != null) TenantActs(t, f);
            if ((t = TT("manager")) != null) TenantActs(t, f);
            if ((t = TT("vacant")) != null)
            {
                t.Add(new Act { Name = "Show the floor to a company", Minutes = 0, Blocked = s => !s.realty.office ? "Not yours" : null, OnDone = l => l.OpenProspects(f) });
                t.Add(new Act
                {
                    Name = "Stage the floor · $4,000", Minutes = 30, Move = "Box",
                    Blocked = s => !s.realty.office ? "Not yours" : (s.realty.staged & (1 << f)) != 0 ? "Already staged" : !CanBuy(s, 4000) ? "You need $4,000" : null,
                    OnDone = l => { l.Spend(4000, "Staging"); l.R.staged |= 1 << f; l.Toast("Floor " + f + " is staged with furniture. Companies will pay more to see it like this."); l.BuildFloor(0, f); },
                });
            }
            if ((t = TT("counter")) != null)
                t.Add(new Act
                {
                    Name = "Run cash through " + FrontName, Minutes = 15, Move = "Count",
                    Blocked = s => !s.dealOn || s.dirty <= 0 ? "No dirty cash" : s.realty.tapDay == s.day * 10 + 9 ? "Once a day" : null,
                    OnDone = l => l.FrontWash(),
                });
        }

        void TenantActs(Thing t, int f)
        {
            var lease = LeaseOn(f);
            if (lease == null) return;
            var c = Companies[lease.co];
            t.Add(new Act { Name = "Check in with " + c.name, Minutes = 10, Move = "Shake", Main = Need.Social, Gain = 40, Trains = Skill.Charisma, Xp = 15, Line = "Everything working for you up here?", OnDone = l => l.TenantChat(f) });
            t.Add(new Act
            {
                Name = "Collect what they owe", Minutes = 5, Move = "Clipboard",
                Blocked = s => LeaseOnS(s, f)?.owed <= 0 ? "They're paid up" : null,
                OnDone = l => { var x = l.LeaseOn(f); if (x == null) return; l.Earn(x.owed, "Back rent from " + Companies[x.co].name); x.owed = 0; x.rel = Mathf.Max(0, x.rel - 4); },
            });
            t.Add(new Act { Name = "Renegotiate the lease", Minutes = 0, Blocked = s => LeaseOnS(s, f) == null ? "No lease" : null, OnDone = l => l.OpenRenegotiate(f) });
            t.Add(new Act
            {
                Name = "Plant a bug in their office", Minutes = 8, Move = "Repair",
                Blocked = s => !s.realty.office ? "Not your building" : LeaseOnS(s, f)?.bugged == true ? "Already listening" : null,
                OnDone = l => { var x = l.LeaseOn(f); if (x == null) return; x.bugged = true; l.Save.heat = Mathf.Min(100, l.Save.heat + 3); l.Toast("Bug planted in the conference room. Their deals feed your trading tips now."); },
            });
            t.Add(new Act { Name = "Evict them", Minutes = 0, OnDone = l => l.Evict(f) });
        }

        static OfficeLease LeaseOnS(LifeSave s, int f) => s.realty.leases.Find(l => l.floor == f);

        static int TotalStock(LifeSave s) { int n = 0; foreach (var x in s.dealStock) n += x; return n; }

        static int FirstVacant(RealtySave r) { foreach (var f in OfficeFloors) if (!r.leases.Exists(l => l.floor == f)) return f; return -1; }

        // ---------- The black-hat jobs ----------

        void InterceptPackage()
        {
            R.packageDay = Save.day;
            var rng = new System.Random(Save.day * 13 + 7);
            int roll = rng.Next(4);
            Save.heat = Mathf.Min(100, Save.heat + 4);
            switch (roll)
            {
                case 0: Earn(400 + rng.Next(900), "A tenant's prepaid cards, sold on"); break;
                case 1: Save.dirty += 1500; Toast("A courier envelope full of cash. +$1,500 dirty."); break;
                case 2:
                    var l = R.leases.Count > 0 ? R.leases[rng.Next(R.leases.Count)] : null;
                    if (l != null && !l.front) { R.tipCo = l.co; R.tipDay = Save.day; R.tipUp = rng.NextDouble() < 0.6; Toast("Merger paperwork from " + Companies[l.co].name + ". Trade on it today on the trading floor."); }
                    else Earn(600, "A laptop, wiped and sold");
                    break;
                default: Earn(250, "Designer sneakers, resold"); break;
            }
        }

        void FreightShip()
        {
            R.freightDay = Save.day;
            int bags = 0, cash = 0;
            for (int g = 0; g < Save.dealStock.Length; g++)
            {
                int n = Mathf.Min(Save.dealStock[g], 25);
                Save.dealStock[g] -= n; bags += n;
                cash += Mathf.RoundToInt(n * Goods[g].sell * 0.75f);
            }
            DirtyEarn(cash);
            Save.heat = Mathf.Min(100, Save.heat + 3);
            Sfx("jingle_money", 0.6f);
            Toast("Shipped " + bags + " bags out with the office supplies. +$" + cash.ToString("N0") + " dirty, buyers pay on delivery.");
        }

        void TowerSell(string who, int min, int max, string dayField)
        {
            var rng = new System.Random(Save.day * 7 + dayField.Length);
            int want = min + rng.Next(max - min + 1), sold = 0, cash = 0;
            int lane = 0;
            while (sold < want) { int g = NextLane(ref lane); if (g < 0) break; Save.dealStock[g]--; sold++; cash += Goods[g].sell; }
            DirtyEarn(cash);
            Save.heat = Mathf.Min(100, Save.heat + sold * 0.8f);
            if (dayField == "cookDay") R.cookDay = Save.day; else R.phonesDay = Save.day;
            Sfx("jingle_money", 0.5f);
            Toast("Sold " + sold + " to " + who + ". +$" + cash.ToString("N0") + " dirty.");
        }

        void HostConference()
        {
            R.confDay = Save.day;
            int pay = 6000 + SkillLevel(Skill.Charisma) * 600 + Mathf.RoundToInt(OfficeOcc * 3000);
            Earn(pay, "Ticket sales and sponsors");
            Toast("A full room. Two companies asked about leasing space afterwards.");
        }

        void PitchInvestors()
        {
            R.pitchDay = Save.day;
            float odds = 0.35f + SkillLevel(Skill.Charisma) * 0.05f;
            if (Random.value < odds)
            {
                int take = 8000 + SkillLevel(Skill.Charisma) * 1500;
                DirtyEarn(take);
                Save.heat = Mathf.Min(100, Save.heat + 8);
                Sfx("jingle_money", 0.6f);
                Toast("Three of them wired money into a company that doesn't exist. +$" + take.ToString("N0") + " dirty. Heat " + Mathf.RoundToInt(Save.heat));
            }
            else
            {
                Save.heat = Mathf.Min(100, Save.heat + 4);
                Toast("A guy in the back asked for audited financials. The room went cold. Heat +4.", true);
            }
        }

        void TapNetwork()
        {
            R.tipDay = Save.day;
            var pool = R.leases.FindAll(l => !l.front);
            if (pool.Count == 0) return;
            var bugged = pool.FindAll(l => l.bugged);
            var pick = (bugged.Count > 0 && Random.value < 0.7f ? bugged : pool)[Random.Range(0, (bugged.Count > 0 ? bugged : pool).Count)];
            R.tipCo = pick.co;
            R.tipUp = Random.value < 0.65f;
            Save.heat = Mathf.Min(100, Save.heat + 2);
            Toast("You read " + Companies[pick.co].name + "'s email: their stock is about to go " + (R.tipUp ? "UP" : "DOWN") + ". Trade it today on 22.");
        }

        void WorkPhones()
        {
            int take = 300 + Random.Range(0, 900) + SkillLevel(Skill.Charisma) * 80;
            DirtyEarn(take);
            Save.heat = Mathf.Min(100, Save.heat + 2);
            Sfx("jingle_money", 0.5f);
            Toast("A retiree bought shares in a gold mine that isn't there. +$" + take.ToString("N0") + " dirty.");
        }

        void CookBooks()
        {
            R.cookedDay = Save.day;
            int amount = Mathf.Min(Save.dirty, 8000 + SkillLevel(Skill.Business) * 800);
            int fee = Mathf.RoundToInt(amount * 0.15f);
            Save.dirty -= amount;
            Save.money += amount - fee;
            Save.laundered += amount - fee;
            Save.heat = Mathf.Min(100, Save.heat + 2);
            Sfx("jingle_money", 0.5f);
            Toast("Invoices for consulting nobody did. $" + amount.ToString("N0") + " dirty in, $" + (amount - fee).ToString("N0") + " clean out.");
        }

        void FrontWash()
        {
            R.tapDay = Save.day * 10 + 9;
            int amount = Mathf.Min(Save.dirty, 5000);
            int fee = Mathf.RoundToInt(amount * 0.1f);
            Save.dirty -= amount; Save.money += amount - fee; Save.laundered += amount - fee;
            Save.heat = Mathf.Min(100, Save.heat + 1);
            Sfx("jingle_money", 0.5f);
            Toast(FrontName + " \"billed a client\" $" + amount.ToString("N0") + ". $" + (amount - fee).ToString("N0") + " is clean.");
        }

        void MakeFront()
        {
            int f = FirstVacant(R);
            if (f < 0) return;
            R.leases.Add(new OfficeLease { floor = f, co = -1, front = true, rent = 0, days = 9999, term = 9999 });
            Toast(FrontName + " now \"rents\" floor " + f + ". It cleans up to $2,500 of dirty cash a day, and you can run more through its back office.");
        }

        void CartelMeet()
        {
            R.cartelDay = Save.day;
            Hud.OpenStory("helicopter", "Los Halcones · rooftop", new Vector2(1000, 560), out var body);
            var t = Ui.Label("Text", body, "The helicopter's rotors are still turning. Their man has three crates.\nPay with dirty cash, delivered straight to your stash.", 22, Color.white, false, TextAnchor.UpperLeft);
            Ui.Place(t.rectTransform, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(930, 120));
            var offers = new[] { (0, 120, 3000), (2, 60, 3800), (4, 40, 5200) };
            for (int i = 0; i < offers.Length; i++)
            {
                var (g, n, price) = offers[i];
                bool locked = GoodLocked(g);
                bool ok = !locked && CanBuy(Save, price);
                var b = Hud.Pill(body, (locked ? "Locked · " : "") + n + " " + Goods[g].name.ToLower() + " · $" + price.ToString("N0"), ok ? Hud.Mint : new Color(1, 1, 1, 0.08f), ok ? Hud.Ink : Hud.Muted, 21, () =>
                {
                    if (!ok) return;
                    PayBusiness(price, "Los Halcones crate");
                    Save.dealStock[g] += n;
                    Save.heat = Mathf.Min(100, Save.heat + 4);
                    Hud.CloseModal();
                    Toast("Crate unloaded. +" + n + " " + Goods[g].name.ToLower() + " in your stash.");
                });
                Ui.Place((RectTransform)b.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(i * 310, 80), new Vector2(300, 66));
            }
            var walk = Hud.Pill(body, "Not tonight", new Color(1, 1, 1, 0.1f), Color.white, 20, Hud.CloseModal);
            Ui.Place((RectTransform)walk.transform, new Vector2(0, 0), new Vector2(0, 0), Vector2.zero, new Vector2(300, 60));
        }

        IEnumerator FlyHome()
        {
            if (!CanBuy(Save, 2500)) yield break;
            Spend(2500, "Helicopter charter");
            Sfx("ui_open_002", 0.5f);
            yield return Curtain(1, 0.8f);
            LeaveTower();
            You.ResetAll();
            You.Grid = null;
            You.Place(DoorStep, 180);
            Rig.Focus = DoorStep; Rig.FollowTarget = You.transform; Rig.Snap();
            Save.minute = Mathf.Min(1439, Save.minute + 12);
            yield return Curtain(0, 0.8f);
            Toast("Twelve minutes over the city and you're home.");
        }

        void TenantChat(int f)
        {
            var l = LeaseOn(f);
            if (l == null) return;
            l.rel = Mathf.Min(100, l.rel + 6);
            var who = TP("manager") ?? TP("receptionist");
            string[] good = { "We love it up here. The views close deals.", "Honestly the best building we've been in.", "We might need another floor next year." };
            string[] bad = { "The AC on our side is still broken.", "Elevator wait times are killing us.", "We're paying a lot for this space." };
            string line = l.rel >= 60 ? good[(f + Save.day) % good.Length] : bad[(f + Save.day) % bad.Length];
            if (who != null) NpcLine(who, line, 4);
            Toast(Companies[l.co].name + " · happiness " + l.rel + "/100" + (l.days < 10 ? " · lease ends in " + l.days + " days" : ""));
        }

        void Evict(int f)
        {
            var l = LeaseOn(f);
            if (l == null) return;
            if (l.front) { R.leases.Remove(l); Toast(FrontName + " closed its office."); BuildFloor(0, f); return; }
            int fee = l.owed > 0 ? 0 : l.rent * 5;
            Hud.OpenStory("door", "Evict " + Companies[l.co].name + "?", new Vector2(900, 420), out var body);
            var t = Ui.Label("Text", body, l.owed > 0 ? "They owe $" + l.owed.ToString("N0") + ", so you can throw them out for free. Their deposit covers the back rent." : "They're paid up. Breaking the lease costs you 5 days of rent ($" + fee.ToString("N0") + ") and word gets around: your other tenants get nervous.", 22, Color.white, false, TextAnchor.UpperLeft);
            Ui.Place(t.rectTransform, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(830, 160));
            var yes = Hud.Pill(body, "Evict", Hud.Coral, Color.white, 22, () =>
            {
                if (fee > 0) { if (!CanBuy(Save, fee)) { Toast("You need $" + fee.ToString("N0"), true); return; } Spend(fee, "Lease break"); foreach (var o in R.leases) o.rel = Mathf.Max(0, o.rel - 5); }
                else Save.money += Mathf.Min(l.deposit, l.owed);
                R.leases.Remove(l);
                Hud.CloseModal();
                Toast(Companies[l.co].name + " is out of floor " + f + ".");
                if (InTower && Tower.OnFloor == f) BuildFloor(0, f);
            });
            Ui.Place((RectTransform)yes.transform, new Vector2(0, 0), new Vector2(0, 0), Vector2.zero, new Vector2(260, 62));
            var no = Hud.Pill(body, "Keep them", new Color(1, 1, 1, 0.12f), Color.white, 22, Hud.CloseModal);
            Ui.Place((RectTransform)no.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(280, 0), new Vector2(260, 62));
        }

        void ShowDirectory()
        {
            Hud.OpenModal("Halden Tower directory", new Vector2(1300, 720), out var body);
            FloorPad(body, f => f.ToString(), f => FloorLabel(0, f), f => false, f => { });
        }

        string MarcusLine()
        {
            string[] l = R.office
                ? new[] { "Morning, boss. Quiet night.", "Somebody from " + (R.leases.Count > 0 && !R.leases[0].front ? Companies[R.leases[0].co].name : "upstairs") + " lost their badge again.", "Elevators are running smooth.", "Couple of suits asked about vacant floors." }
                : new[] { "Sign in, please.", "Tenants and guests only upstairs.", "Nice day out there." };
            return l[(Save.day + Mathf.FloorToInt(Time.time / 30)) % l.Length];
        }

        string DanaLine()
        {
            int vac = OfficeFloors.Length - R.leases.Count;
            return R.leases.Count + " floors leased, " + vac + " empty. Yesterday the building made " + Money(R.lastOffice) + ". " + (Prospects().Count > 0 ? Prospects().Count + " companies want to talk." : "Nobody's looking right now.");
        }

        // ================= THE VANTAGE =================

        void VantageActs(int f)
        {
            Thing t;
            if ((t = TT("concierge")) != null)
            {
                t.Add(new Act { Name = "Ask Celeste how things are", Minutes = 3, Move = "Talk", Main = Need.Social, Gain = 40, OnDone = l => l.NpcLine(l.TP("concierge"), l.CelesteLine(), 5) });
                t.Add(new Act
                {
                    Name = "Hire Celeste full-time · $100/day", Minutes = 3, Move = "Shake",
                    Blocked = s => !s.realty.apts ? "She works for the owner" : s.realty.concierge ? "She's already yours" : null,
                    OnDone = l => { l.R.concierge = true; l.Toast("Celeste runs the desk now: units fill 15% faster and she doesn't ask about the private units."); },
                });
                t.Add(new Act { Name = "Ask about buying the building", Minutes = 0, Blocked = s => s.realty.apts ? "It's yours" : null, OnDone = l => l.OpenRealtyApp(0) });
            }
            if ((t = TT("mailboxes")) != null)
                t.Add(new Act { Name = "Check the mail", Minutes = 3, Move = "Box", OnDone = l => l.Toast(l.R.apts ? AptRented + " units rented, " + (AptRentable - AptRented) + " empty. Rent level: " + AptTierNames[l.R.aptTier] + "." : "Junk mail and a pizza menu.") });
            if ((t = TT("pool")) != null)
                t.Add(new Act { Name = "Swim laps", Minutes = 30, Pose = Pose.Lie, Main = Need.Fun, Gain = 40, Trains = Skill.Fitness, Xp = 40, Also = new[] { (Need.Hygiene, 30f) }, Blocked = s => !s.realty.apts ? "Residents only" : null });
            if ((t = TT("hottub")) != null)
                t.Add(new Act { Name = "Soak in the hot tub", Minutes = 30, Pose = Pose.Sit, Main = Need.Fun, Gain = 60, Also = new[] { (Need.Energy, 10f) }, Blocked = s => !s.realty.apts ? "Residents only" : null });
            if ((t = TT("weights")) != null)
                t.Add(new Act { Name = "Lift weights", Minutes = 30, Move = "Lift", Main = Need.Fun, Gain = 15, Trains = Skill.Fitness, Xp = 45 });
            if ((t = TT("laundry")) != null)
            {
                t.Add(new Act { Name = "Do a load of laundry", Minutes = 20, Move = "Box", Main = Need.Hygiene, Gain = 60 });
                t.Add(new Act { Name = "Empty the coin boxes", Minutes = 5, Move = "Count", Blocked = s => !s.realty.apts ? "Not your machines" : s.realty.coinDay == s.day ? "Already emptied today" : null, OnDone = l => { l.R.coinDay = l.Save.day; l.Earn(60 + l.AptRented * 3, "Coin laundry"); } });
            }
            if ((t = TT("cages")) != null)
            {
                t.Add(new Act { Name = "Rent the cages out · +$150/day", Minutes = 5, Move = "Write", Blocked = s => !s.realty.apts ? "Not yours" : s.realty.cages ? "Already rented" : null, OnDone = l => { l.R.cages = true; l.Toast("Storage cages rented to residents. +$150 a day."); } });
                t.Add(new Act { Name = "Hide product in a cage", Minutes = 5, Move = "Box", Blocked = s => !s.dealOn || TotalStock(s) <= 0 ? "Nothing to hide" : null, OnDone = l => { for (int g = 0; g < l.Save.dealStock.Length; g++) { l.Save.safeStock[g] += l.Save.dealStock[g]; l.Save.dealStock[g] = 0; } l.Toast("Your product is in a padlocked cage under somebody else's name. It counts as your safe stash."); } });
                t.Add(new Act { Name = "Take product back out", Minutes = 5, Move = "Box", Blocked = s => TotalStockSafe(s) <= 0 ? "Nothing in there" : null, OnDone = l => { for (int g = 0; g < l.Save.dealStock.Length; g++) { l.Save.dealStock[g] += l.Save.safeStock[g]; l.Save.safeStock[g] = 0; } l.Toast("Product back in your stash."); } });
            }
            for (int s = 0; s < Tower.Units.Count; s++) UnitActs(Tower.Units[s], f, s);
            if ((t = TT("skybar")) != null)
            {
                t.Add(new Act { Name = "Have a drink · $14", Minutes = 15, Cost = 14, Prop = "mug", Main = Need.Fun, Gain = 40, Also = new[] { (Need.Social, 20f) }, OnDone = l => l.Sip(1) });
                t.Add(new Act
                {
                    Name = "Sell to the party crowd", Minutes = 15, Move = "Shake",
                    Blocked = s => !s.dealOn ? "Selling what?" : TotalStock(s) <= 0 ? "Your stash is empty" : s.realty.partyDay != s.day ? "No party tonight" : s.realty.phonesDay == s.day ? "They're set for tonight" : null,
                    OnDone = l => l.TowerSell("the sky lounge party", 4, 9, "phonesDay"),
                });
            }
            if ((t = TT("djbooth")) != null)
                t.Add(new Act
                {
                    Name = "Throw a party · $3,000", Minutes = 30, Move = "Point", Main = Need.Social, Gain = 80, Also = new[] { (Need.Fun, 60f) }, Line = "Turn it up!",
                    Blocked = s => !s.realty.apts ? "Owner's lounge" : s.realty.partyDay == s.day ? "The party's on" : !CanBuy(s, 3000) ? "You need $3,000" : null,
                    OnDone = l => l.ThrowParty(),
                });
            if ((t = TT("pbed")) != null)
                t.Add(new Act { Name = "Sleep", Minutes = 480, Main = Need.Energy, Gain = 14, UntilFull = true, Pose = Pose.Lie, Asleep = true, Line = "City lights...", Done = "Morning, 24 floors up.", Blocked = s => !s.realty.apts ? "Not your bed" : null });
            if ((t = TT("ptv")) != null)
            {
                t.Add(new Act { Name = "Watch TV", Minutes = 45, Pose = Pose.Sit, Main = Need.Fun, Gain = 50, Blocked = s => !s.realty.apts ? "Not yours" : null });
                t.Add(new Act { Name = "Nap", Minutes = 90, Main = Need.Energy, Gain = 18, Pose = Pose.Sit, Asleep = true });
            }
            if ((t = TT("pkitchen")) != null)
                t.Add(new Act { Name = "Make a snack", Minutes = 15, Move = "Pour", Main = Need.Hunger, Gain = 100, Line = "Something quick." });
            if ((t = TT("pdesk")) != null)
            {
                t.Add(new Act { Name = "Run the building", Minutes = 0, OnDone = l => l.OpenAptBooks() });
                t.Add(new Act { Name = "Count the money", Minutes = 20, Pose = Pose.Sit, Move = "Count", Main = Need.Fun, Gain = 40, Line = "One more time.", OnDone = l => l.Toast("Clean $" + l.Save.money.ToString("N0") + (l.Save.dealOn ? ", dirty $" + l.Save.dirty.ToString("N0") : "") + ". Yesterday the building made " + Money(l.R.lastApts) + ".") });
            }
            if ((t = TT("psafe")) != null)
            {
                t.Add(new Act { Name = "Stash dirty cash in the safe", Minutes = 3, Move = "Count", Blocked = s => s.dirty <= 0 ? "No dirty cash on you" : null, OnDone = l => { int n = l.Save.dirty; l.Save.safeCash += n; l.Save.dirty = 0; l.Toast("$" + n.ToString("N0") + " in the closet safe. Safe: $" + l.Save.safeCash.ToString("N0")); } });
                t.Add(new Act { Name = "Take cash out of the safe", Minutes = 3, Move = "Count", Blocked = s => s.safeCash <= 0 ? "It's empty" : null, OnDone = l => { int n = l.Save.safeCash; l.Save.dirty += n; l.Save.safeCash = 0; l.Toast("Took $" + n.ToString("N0") + " out."); } });
            }
            if ((t = TT("tub")) != null)
                t.Add(new Act { Name = "Take a bubble bath", Minutes = 40, Main = Need.Hygiene, Gain = 200, Also = new[] { (Need.Fun, 14f), (Need.Energy, 6f) }, Pose = Pose.Sit, Line = "The whole city, and bubbles.", Done = "Fresh and relaxed." });
            if ((t = TT("rpool")) != null)
                t.Add(new Act { Name = "Float in the infinity pool", Minutes = 30, Pose = Pose.Lie, Main = Need.Fun, Gain = 70, Also = new[] { (Need.Hygiene, 20f) }, Blocked = s => !s.realty.apts ? "Residents only" : null });
            if ((t = TT("cabana")) != null)
                t.Add(new Act { Name = "Lounge in a cabana", Minutes = 30, Pose = Pose.Sit, Main = Need.Energy, Gain = 20, Also = new[] { (Need.Fun, 40f) } });
            if ((t = TT("firepit")) != null)
                t.Add(new Act { Name = "Sit by the fire pit", Minutes = 30, Pose = Pose.Sit, Main = Need.Fun, Gain = 50, Also = new[] { (Need.Social, 20f) }, Move = "Arms" });
            if ((t = TT("view")) != null)
                t.Add(new Act { Name = "Take in the view", Minutes = 15, Main = Need.Fun, Gain = 60, Move = "Arms", Line = "Look at that." });
        }

        static int TotalStockSafe(LifeSave s) { int n = 0; foreach (var x in s.safeStock) n += x; return n; }

        void ThrowParty()
        {
            PayBusiness(3000, "Sky lounge party");
            R.partyDay = Save.day;
            int clean = Save.dealOn ? Mathf.Min(Save.dirty, 6000) : 0;
            if (clean > 0) { Save.dirty -= clean; Save.money += Mathf.RoundToInt(clean * 0.9f); Save.laundered += Mathf.RoundToInt(clean * 0.9f); }
            foreach (var u in R.units) if (u.kind == 1) u.mood = Mathf.Min(100, u.mood + 6);
            Toast("The sky lounge is packed." + (clean > 0 ? " $" + clean.ToString("N0") + " of dirty cash went through the bar as \"ticket sales\"." : "") + " Residents are happier.");
            BuildFloor(1, 23);
        }

        string CelesteLine()
        {
            if (!R.apts) return "Welcome to The Vantage. Are you visiting someone?";
            int fixes = 0; foreach (var u in R.units) if (u.kind == 1 && u.fix >= 0) fixes++;
            int late = 0; foreach (var u in R.units) if (u.owed > 0) late++;
            return AptRented + " of " + AptRentable + " units are rented. " + (fixes > 0 ? fixes + " residents are waiting on repairs. " : "No repair requests. ") + (late > 0 ? late + " are behind on rent." : "Everyone's paid up.");
        }

        // ---------- Apartment doors ----------

        void UnitActs(Thing t, int f, int s)
        {
            var u = Unit(f, s);
            if (u == null) return;
            string code = f + "ABCD"[s].ToString();
            t.Title = "Unit " + code + " · " + (u.kind == 0 ? "vacant" : u.kind == 1 ? TenantName(u.who) : UnitKinds[u.kind].ToLower());
            if (!R.apts) { t.Add(new Act { Name = "Knock", Minutes = 2, Move = "Knock", OnDone = l => l.Toast("Nobody answers.") }); return; }
            switch (u.kind)
            {
                case 0:
                    t.Add(new Act { Name = "Show it to a renter", Minutes = 20, Move = "Point", Trains = Skill.Charisma, Xp = 20, Line = "Natural light all day.", Blocked = sv => Unit(f, s)?.shown == sv.day ? "Already showed it today" : null, OnDone = l => { var x = l.Unit(f, s); x.shown = l.Save.day; l.Toast("They loved it. Unit " + code + " will be rented by tomorrow."); } });
                    for (int k = 2; k <= 6; k++)
                    {
                        int kind = k;
                        t.Add(new Act
                        {
                            Name = "Turn into a " + UnitKinds[k].ToLower() + " · $" + UnitKindCost[k].ToString("N0"), Minutes = 20, Move = kind == 2 ? "Repair" : "Box",
                            Blocked = sv => !sv.dealOn ? "That's the after-dark life" : !CanBuy(sv, UnitKindCost[kind]) ? ShortBy(sv, UnitKindCost[kind]) : null,
                            OnDone = l => l.ConvertUnit(f, s, kind),
                        });
                    }
                    break;
                case 1:
                    t.Add(new Act { Name = "Knock and say hi", Minutes = 5, Move = "Knock", Main = Need.Social, Gain = 40, OnDone = l => l.UnitHello(f, s) });
                    t.Add(new Act
                    {
                        Name = "Collect the late rent", Minutes = 5, Move = "Knock", Line = "We need to talk about rent.",
                        Blocked = sv => (Unit(f, s)?.owed ?? 0) <= 0 ? "They're paid up" : null,
                        OnDone = l => { var x = l.Unit(f, s); bool pays = Random.value < 0.75f; if (pays) { l.Earn(x.owed, "Back rent from " + TenantName(x.who)); x.owed = 0; x.mood -= 5; } else { x.mood -= 10; l.Toast(TenantName(x.who) + ": \"Next Friday, I swear.\"", true); } },
                    });
                    t.Add(new Act
                    {
                        Name = "Fix their " + (u.fix >= 0 ? Fixes[u.fix].Substring(2) : "place"), Minutes = 25, Move = "Repair", Trains = Skill.Mechanic, Xp = 30, Line = "Let me take a look.",
                        Blocked = sv => (Unit(f, s)?.fix ?? -1) < 0 ? "Nothing's broken" : null,
                        OnDone = l => { var x = l.Unit(f, s); x.fix = -1; x.mood = Mathf.Min(100, x.mood + 20); l.Toast("Fixed. " + TenantName(x.who) + " is a lot happier."); l.BuildFloor(1, f); },
                    });
                    t.Add(new Act
                    {
                        Name = "Raise their rent 10%", Minutes = 3, Move = "Write",
                        OnDone = l => { var x = l.Unit(f, s); x.rent = Mathf.RoundToInt(x.rent * 1.1f); x.mood -= 15; l.Toast("Rent for " + code + " is now $" + x.rent + "/day. " + TenantName(x.who) + " didn't look happy."); },
                    });
                    t.Add(new Act
                    {
                        Name = "Evict", Minutes = 5, Move = "Knock", Line = "I need the unit back.",
                        OnDone = l => { var x = l.Unit(f, s); bool fair = x.owed > 0; x.kind = 0; x.owed = 0; x.fix = -1; if (!fair) { foreach (var o in l.R.units) if (o.kind == 1) o.mood -= 2; } l.Toast(fair ? "Evicted for back rent. The unit's empty." : "Evicted. The other tenants heard about it."); l.BuildFloor(1, f); },
                    });
                    break;
                case 2:
                    t.Add(new Act { Name = "Harvest the grow room", Minutes = 25, Move = "Box", Blocked = sv => Unit(f, s)?.done == sv.day ? "Harvested today" : null, OnDone = l => { var x = l.Unit(f, s); x.done = l.Save.day; l.Save.dealStock[0] += 10; l.Save.heat = Mathf.Min(100, l.Save.heat + 2); l.Toast("+10 weed from unit " + code + ". The air filters are working overtime."); } });
                    break;
                case 3:
                    t.Add(new Act { Name = "Stash product here", Minutes = 5, Move = "Box", Blocked = sv => TotalStock(sv) <= 0 ? "Nothing to stash" : null, OnDone = l => { for (int g = 0; g < l.Save.dealStock.Length; g++) { l.Save.safeStock[g] += l.Save.dealStock[g]; l.Save.dealStock[g] = 0; } l.Toast("Product locked in unit " + code + ". Counts as your safe stash."); } });
                    t.Add(new Act { Name = "Grab product", Minutes = 5, Move = "Box", Blocked = sv => TotalStockSafe(sv) <= 0 ? "It's empty" : null, OnDone = l => { for (int g = 0; g < l.Save.dealStock.Length; g++) { l.Save.dealStock[g] += l.Save.safeStock[g]; l.Save.safeStock[g] = 0; } l.Toast("Product back in your stash."); } });
                    break;
                case 4:
                    t.Add(new Act { Name = "Turn over the short-stay", Minutes = 20, Move = "Wipe", Line = "Fresh sheets, new code.", Blocked = sv => Unit(f, s)?.done == sv.day ? "Already turned over" : null, OnDone = l => { var x = l.Unit(f, s); x.done = l.Save.day; l.DirtyEarn(300); l.Toast("Cleaned it for tonight's guests. +$300 cash."); } });
                    break;
                case 5:
                    t.Add(new Act { Name = "Sit in on the card game", Minutes = 30, Pose = Pose.Stand, Move = "Count", Main = Need.Fun, Gain = 50, Trains = Skill.Charisma, Xp = 20, Blocked = sv => sv.minute < 19 * 60 && sv.minute > 4 * 60 ? "The game starts at 7 PM" : null, OnDone = l => l.CardGame() });
                    t.Add(new Act { Name = "Take the house rake", Minutes = 5, Move = "Count", Blocked = sv => Unit(f, s)?.done == sv.day ? "Already collected" : null, OnDone = l => { var x = l.Unit(f, s); x.done = l.Save.day; l.DirtyEarn(650); l.Toast("The house always wins. +$650 dirty."); } });
                    break;
                case 6:
                    t.Add(new Act
                    {
                        Name = "Lay low in the safe house", Minutes = 30, Pose = Pose.Sit, Main = Need.Energy, Gain = 20,
                        Blocked = sv => Unit(f, s)?.done == sv.day ? "Once a day" : null,
                        OnDone = l => { var x = l.Unit(f, s); x.done = l.Save.day; bool was = l.Save.wanted > 0; l.Save.wanted = 0; l.ClearFoes(); l.Save.heat = Mathf.Max(0, l.Save.heat - 25); l.Toast((was ? "The police lost you. " : "") + "Laid low for a while. Heat " + Mathf.RoundToInt(l.Save.heat) + "/100"); },
                    });
                    break;
            }
            if (u.kind >= 2)
                t.Add(new Act { Name = "Rent it out normally again", Minutes = 10, Move = "Box", OnDone = l => { var x = l.Unit(f, s); x.kind = 0; l.Toast("Unit " + code + " is cleaned out and listed again."); l.BuildFloor(1, f); } });
        }

        void ConvertUnit(int f, int s, int kind)
        {
            var u = Unit(f, s);
            if (u == null || u.kind != 0) return;
            PayBusiness(UnitKindCost[kind], UnitKinds[kind]);
            u.kind = kind; u.done = -1;
            string what = kind == 2 ? "Grow lights, carbon filters, 16 plants. About 6 bags a day show up in your stash." :
                kind == 3 ? "Reinforced door and a floor safe. Product stored here is safe from raids." :
                kind == 4 ? "Booked every night: about $320 a day in cash." :
                kind == 5 ? "A high-stakes game every night: about $650 a day for the house." :
                "Blackout curtains, monitors and a go-bag. Lie low here to lose the police and cool your heat.";
            Toast(UnitKinds[kind] + " set up in " + f + "ABCD"[s] + ". " + what);
            BuildFloor(1, f);
        }

        void UnitHello(int f, int s)
        {
            var u = Unit(f, s);
            if (u == null) return;
            u.mood = Mathf.Min(100, u.mood + 5);
            string[] good = { "Love the building!", "The view never gets old.", "Thanks for fixing the lobby lights." };
            string[] bad = { "When's someone fixing " + (u.fix >= 0 ? Fixes[u.fix] : "the hallway lights") + "?", "Rent went up again?", "The neighbors are loud." };
            var who = TP("tenant" + s);
            string line = u.mood >= 55 ? good[(f + s) % good.Length] : bad[(f + s) % bad.Length];
            if (who != null) NpcLine(who, line, 4); else Toast(TenantName(u.who) + ": \"" + line + "\"");
        }

        void CardGame()
        {
            float edge = 0.4f + SkillLevel(Skill.Charisma) * 0.03f;
            int pot = Random.Range(400, 2200);
            if (Random.value < edge) { DirtyEarn(pot); Toast("You read the table perfectly. +$" + pot.ToString("N0") + " dirty."); }
            else { int lose = Mathf.Min(Save.money, pot / 2); Save.money -= lose; Toast("Bad beat on the river. -$" + lose.ToString("N0"), true); }
        }
    }
}

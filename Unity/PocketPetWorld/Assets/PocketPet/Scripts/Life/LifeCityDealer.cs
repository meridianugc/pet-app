using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// At a city's car dealership (CityDealer.cs has the list, TownCityDealer.cs the building): its cars roll out one at a time
    /// as you come near, somebody who works there says hello, and every car can be looked over, driven and bought, like at home.
    public partial class Life
    {
        class LotCar { public int Index; public Vector3 At; public Quaternion Turn; public Car C; public bool Inside; }

        /// The dealership you're at, and the one whose car you're test driving. Null at home, where the three big ones are.
        CarLot lotNow, lotTest; CarLot LotHere => testing ? lotTest : lotNow;
        readonly List<LotCar> lotCars = new List<LotCar>(); Transform lotRoot; ResourceRequest lotLoad; LotCar lotLoading; Avatar lotHost; readonly List<Avatar> lotGuests = new List<Avatar>(); readonly List<Light> lotLamps = new List<Light>(); bool lotHello;
        const float LotNear = 75, LotGone = 105;

        /// Where the car you look over turns: Auto World's turntable, or the round stand of the dealership you're at.
        Vector3 TurntableAt => lotNow != null ? lotNow.Spots[0].at : Town.WorldStage;
        /// What the arrows leaf through: this dealership's cars, or everything Auto World sells.
        int StageStep(int index)
        {
            if (lotNow != null) { var m = lotNow.Who.Models; return m.Length == 0 ? index : Array.IndexOf(m, index) is int at && at >= 0 ? index : m[(Array.IndexOf(m, worldNow) + (index > worldNow ? 1 : -1) + m.Length) % m.Length]; }
            int n = Car.BrandCount; return Car.BrandFirst + ((index - Car.BrandFirst) % n + n) % n;
        }

        void CityDealerTick()
        {
            var me = InCar && MyCar != null ? MyCar.transform.position : You.transform.position; CarLot near = null; float best = LotGone;
            var land = Abroad.Here; var lots = land == null ? Town.TownLots : !land.Built || land.Root == null ? null : land == Abroad.Coast ? West.Lots : land.Dealers; if (lots != null && !Inside) foreach (var l in lots) { float d = Flat(me - l.Middle).magnitude; if (d < best) { best = d; near = l; } }
            if (near != lotNow) { if (near == null || best < LotNear) { LotClear(); lotNow = near; } else if (lotNow != null) LotClear(); }
            if (lotNow == null) return; var c = lotNow;
            if (lotRoot == null) LotOpen(c);
            var eye = Rig.Cam.transform.position; var local = Quaternion.Inverse(c.Q) * (me - c.O); float far = Mathf.Max(Mathf.Abs(local.x) - c.Wide / 2, Mathf.Max(c.Fore - local.z, local.z - c.Deep)); float inside = Mathf.Clamp01(1 - far / 4);
            foreach (var l in lotLamps) { bool on = far < 30; if (l.enabled != on) l.enabled = on; }
            if (inside > 0.01f)
            {
                RenderSettings.ambientSkyColor = Color.Lerp(RenderSettings.ambientSkyColor, Shapes.Hex("#C9CDD6"), inside * 0.75f);
                RenderSettings.ambientEquatorColor = Color.Lerp(RenderSettings.ambientEquatorColor, Shapes.Hex("#B9B4AC"), inside * 0.75f);
                RenderSettings.ambientGroundColor = Color.Lerp(RenderSettings.ambientGroundColor, Shapes.Hex("#77716A"), inside * 0.75f);
            }
            if (!lotHello && !InCar && far < 0.5f) { lotHello = true; Hud.Say(c.Who.Seller + ": " + c.Who.Say, Shapes.Hex(c.Who.Hex), 5); Voice.Say(c.Who.Say, c.Who.Woman, 2, 1.0f); }
            LotRollOut(c, me);
            // Cabins only matter up close.
            if (lotCars.Count > 0) { var w = lotCars[Time.frameCount % lotCars.Count]; if (w.C != null) { bool close = (w.At - eye).sqrMagnitude < 13 * 13; foreach (Transform part in w.C.Body.GetComponentsInChildren<Transform>(true)) if (part.name == "Interior") { if (part.gameObject.activeSelf != close) part.gameObject.SetActive(close); break; } } }
            if (worldUi != null)
            {
                if (Rig.Dragged) worldLit = true; if (!worldLit) Rig.Yaw += Time.unscaledDeltaTime * 9;
                Rig.Pitch = Mathf.Clamp(Rig.Pitch, 4, 20); FrameWorldCar(); if (worldStage != null) worldStage.ShowroomSound(Time.deltaTime);
            }
        }

        void LotOpen(CarLot c)
        {
            lotRoot = new GameObject(c.Who.Name).transform; lotRoot.SetParent(transform, false); lotHello = false;
            // The best one always stands on the round stand; the others take turns over the days, so there's something new when you come back.
            var m = c.Who.Models; for (int i = 0; i < c.Spots.Count && i < m.Length; i++) { var (at, yaw, inside) = c.Spots[i]; lotCars.Add(new LotCar { Index = i == 0 ? m[0] : m[1 + (i - 1 + Save.day / 2 * 3) % (m.Length - 1)], At = at, Turn = Quaternion.Euler(0, yaw, 0), Inside = inside }); }
            float hall = c.Deep - c.Fore; foreach (var (u, v) in new[] { (-c.Wide * 0.3f, 0.3f), (c.Wide * 0.3f, 0.3f), (0f, 0.62f) }) { var l = new GameObject("Hall light").AddComponent<Light>(); l.transform.SetParent(lotRoot, false); l.transform.position = c.W(u, CarLot.High - 0.9f, c.Fore + hall * v); l.type = LightType.Point; l.range = 15; l.intensity = 1.5f; l.color = Shapes.Hex("#FFF2DE"); l.shadows = LightShadows.None; l.enabled = false; lotLamps.Add(l); }
            var go = new GameObject("lotdesk"); go.transform.SetParent(lotRoot, false); go.transform.SetPositionAndRotation(c.Desk, c.Q); var box = go.AddComponent<BoxCollider>(); box.center = new Vector3(0, 0.95f, 0.2f); box.size = new Vector3(4.2f, 1.9f, 1.4f);
            var t = go.AddComponent<Thing>(); t.Id = "lotdesk"; t.Title = c.Who.Name; t.Stand = c.DeskStand; t.Face = c.Yaw; t.Add(new Act { Name = "See every car", Minutes = 0, Line = "What have you got?", OnDone = l => l.OpenLotWall() });
        }

        /// The people first, then the car you asked for, then the rest: nearest first, one at a time, loaded in the background.
        void LotRollOut(CarLot c, Vector3 me)
        {
            if (lotHost == null) { int s = c.Who.Land.Length * 7 + c.Who.Name.Length; lotHost = Avatar.Spawn(lotRoot, c.Who.Woman ? "Suit_Female" : "Suit_Male", s % 4, s % 5, s % 3, 0, c.Who.Seller); lotHost.transform.SetPositionAndRotation(c.Desk + c.Q * new Vector3(0.1f, 0.03f, 1.05f), Quaternion.Euler(0, c.Yaw + 180, 0)); lotHost.Play("idle", false, true); return; }
            if (lotGuests.Count < 2)
            {
                int i = lotGuests.Count, s = c.Who.Name.Length * 3 + i * 5 + Save.day; var g = Avatar.Spawn(lotRoot, i == 0 ? "Casual_Male" : "Casual_Female", s % 6, s % 7, s % 8, s % 5, "Guest"); var at = c.Spots[Mathf.Min(c.Spots.Count - 1, i == 0 ? 0 : 1)].at; var p = i == 0 ? c.W(-4.1f, 0.03f, c.Fore + (c.Deep - c.Fore) * 0.56f - 1.2f) : at + c.Q * new Vector3(2.5f, 0, 2.7f); p.y = c.O.y + 0.03f;
                g.transform.SetPositionAndRotation(p, Quaternion.LookRotation(Vector3.Scale(at - p, new Vector3(1, 0, 1)))); g.Play("idle", false, true); lotGuests.Add(g); return;
            }
            if (lotLoad != null)
            {
                if (!lotLoad.isDone) return; var w = lotLoading; lotLoad = null; lotLoading = null;
                if (w == null) { PutOnStage(); if (worldStage != null) worldStage.transform.rotation = Quaternion.Euler(0, c.Spots[0].yaw, 0); } else if (w.C == null) LotPut(c, w); return;
            }
            if (worldWant >= 0) { lotLoad = Resources.LoadAsync<GameObject>("Packs/Vehicles/" + Car.Lineup[worldWant].Kit); return; }
            LotCar pick = null; float best = float.MaxValue; foreach (var w in lotCars) if (w.C == null) { float d = (w.At - me).sqrMagnitude; if (d < best) { best = d; pick = w; } }
            if (pick == null) return; lotLoading = pick; lotLoad = Resources.LoadAsync<GameObject>("Packs/Vehicles/" + Car.Lineup[pick.Index].Kit);
        }

        void LotPut(CarLot c, LotCar w)
        {
            // It stays among the cars of the world: you bump into it, and it's gone again when it is.
            var car = Car.Spawn(lotRoot, Car.Lineup[w.Index], w.At, 0); car.Running = false; car.Player = false; car.Stop(); car.enabled = false; car.transform.rotation = w.Turn; w.C = car; if (w.Inside) NoShadow(car);
            int index = w.Index; var nose = w.Turn * Vector3.forward; PriceCard(car, new Vector3(w.At.x, c.O.y + 0.03f, w.At.z), w.Turn, c.Who.Hex); if (w.Inside) NoShadow(car);
            var t = car.gameObject.AddComponent<Thing>(); t.Id = "lot" + index; t.Title = car.Spec.Full; var spot = new Vector3(w.At.x, c.O.y, w.At.z); t.Stand = spot + nose * (car.Length / 2 + 0.8f); t.Face = w.Turn.eulerAngles.y + 180;
            // A long truck has its nose at the glass: then you stand by a front corner or a door, wherever there's room.
            if (!Town.Walkable(t.Stand)) foreach (var (side, on) in new[] { (1.75f, 1.6f), (-1.75f, 1.6f), (1.75f, 0f), (-1.75f, 0f), (1.75f, -1.8f), (-1.75f, -1.8f) }) { var at = spot + w.Turn * new Vector3(side, 0, on); if (!Town.Walkable(at)) continue; t.Stand = at; t.Face = Quaternion.LookRotation(w.Turn * new Vector3(-side, 0, 0)).eulerAngles.y; break; }
            t.Add(new Act { Name = "Look it over", Minutes = 0, Line = "Ooh, look at this one.", OnDone = l => l.OpenWorldCar(index) });
            t.Add(new Act { Name = "Test drive", Minutes = 0, Line = "Mind if I take it for a spin?", Blocked = s => testing ? "Already test driving" : null, OnDone = l => l.StartTestDrive(index) });
            t.Add(new Act { Name = "Make a deal", Minutes = 0, Line = "Let's talk numbers.", Blocked = s => s.car == index && s.carClaimed ? "You already drive one" : null, OnDone = l => { l.legendWant = null; l.OpenDeal(index); } });
            if (worldUi != null) car.gameObject.SetActive(false);
        }

        /// While one turns on the stand, the others step out of the picture.
        void LotAside(bool aside) { foreach (var w in lotCars) if (w.C != null && w.C.gameObject.activeSelf == aside) w.C.gameObject.SetActive(!aside); foreach (var g in lotGuests) if (g != null) g.gameObject.SetActive(!aside); }

        void LotClear()
        {
            if (lotNow == null && lotRoot == null) return; if (worldUi != null) Hud.CloseModal();
            var kits = new List<string>(); foreach (var w in lotCars) if (w.C != null) { kits.Add(w.C.Spec.Kit); Car.All.Remove(w.C); Destroy(w.C.gameObject); w.C = null; }
            lotCars.Clear(); lotGuests.Clear(); lotLamps.Clear(); lotHost = null; lotLoad = null; lotLoading = null; if (lotRoot != null) Destroy(lotRoot.gameObject); lotRoot = null; lotNow = null; foreach (var k in kits) LetGoOfKit(k);
        }

        /// The picture wall of what they sell here.
        void OpenLotWall()
        {
            if (InCar || lotNow == null) return; var who = lotNow.Who; var root = WorldWall(who.Name, who.Hex, null); Sfx("ui_maximize_003", 0.45f);
            var m = who.Models; int cols = m.Length > 12 ? 6 : m.Length > 8 ? 5 : 4, rows = (m.Length + cols - 1) / cols; float w = cols == 6 ? 292 : cols == 5 ? 346 : 372, h = rows > 2 ? 228 : 340, mid = rows > 2 ? -54 : -40;
            for (int i = 0; i < m.Length; i++) { int index = m[i], inRow = Mathf.Min(cols, m.Length - i / cols * cols); var spec = Car.Lineup[index]; WorldTile(root, new Vector2((i % cols - (inRow - 1) / 2f) * w, mid + ((rows - 1) / 2f - i / cols) * h), new Vector2(w - 16, h - 16), who.Hex, spec.Kit, spec.Name, "$" + spec.Price.ToString("N0"), () => { Hud.CloseModal(); OpenWorldCar(index); }); }
        }

        // ---------- Screenshot tour ----------

        /// "dealers": a list of cities, each from the street, inside, the wall, the stand, a test drive and a purchase.
        IEnumerator DealerShots(Func<string, float, IEnumerator> snap, string folder, int first, int count, int number)
        {
            var log = new StringBuilder(); void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "dealers-report.txt"), log.ToString()); }
            Application.LogCallback hook = (msg, trace, type) => { if (type == LogType.Error || type == LogType.Exception) Note("GLITCH " + type + ": " + msg + "\n" + trace); }; Application.logMessageReceived += hook;
            void Cam(Vector3 focus, float yaw, float pitch, float dist) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = focus; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = dist; Rig.Snap(); }
            Hud.CloseModal(); You.ResetAll(); Save.minute = 13 * 60; Save.money = 9000000; if (!Save.carClaimed) { ClaimCar(); Hud.CloseModal(); }
            // Where to go, and how to get there. "dealerswest" and "dealershome" are the ones you can drive to.
            bool west = OnlyShots == "dealerswest", home = OnlyShots == "dealershome"; int stops = west || home ? 1 : Mathf.Min(count, CityDealer.All.Length - first); if (west) number = 3100; if (home) number = 3110;
            for (int n = first; n < first + stops; n++)
            {
                string id; List<CarLot> lots; LotClear();
                if (home) { id = "home"; lots = Town.TownLots; if (lots.Count != CityDealer.Home.Length) Note("GLITCH only " + lots.Count + " at home"); }
                else if (west) { id = "west"; var coast = Abroad.Coast; westSteps.Clear(); westSteps.Push(BuildWest(coast)); while (!westWhole && Advance(westSteps)) { } Abroad.Here = coast; Save.abroad = id; coast.Root.gameObject.SetActive(true); You.ResetAll(); You.Grid = null; lots = West.Lots; foreach (var m in West.GasMissed) Note("GLITCH no room for " + m); }
                else
                {
                    id = CityDealer.All[n].Land; var land = LandOf(id); yield return BuildLand(land, null); Abroad.Here = land; Save.abroad = id; land.Root.gameObject.SetActive(true); Abroad.UnloadAllBut(land); You.Place(land.Arrive, land.ArriveYaw); Abroad.Stream(land.Arrive, true); yield return null; lots = land.Dealers;
                }
                if (lots.Count == 0) { Note("GLITCH " + id + ": no dealership"); continue; }
                foreach (var c in lots)
                {
                    Save.wanted = 0; Save.heat = 0; string tag = (number++) + "-" + (c.Who.Place ?? id).ToLowerInvariant().Replace(' ', '-'); Abroad.Feet = c.O.y; void Stand(float u, float v, float turn) { var p = c.W(u, 0, v); You.Place(p, c.Yaw + turn); var q = Quaternion.Euler(1, c.Yaw + turn, 0); Cam(p + Vector3.up * 1.65f + q * Vector3.forward * 0.5f, c.Yaw + turn, 1, 0.5f); }
                    Stand(0, -6, 0); if (west) WestRush(c.Middle, 200); else if (!home) { Abroad.Stream(c.O, true); yield return Until2(() => EuroReady, 60); } float until = Time.realtimeSinceStartup + 90; while ((lotNow != c || lotCars.Count == 0 || lotCars.Exists(w => w.C == null)) && Time.realtimeSinceStartup < until) yield return null;
                    Note(id + ": " + c.Who.Name + ", " + lotCars.Count(w => w.C != null) + " of " + lotCars.Count + " cars out: " + string.Join(", ", lotCars.Where(w => w.C != null).Select(w => w.C.Spec.Name)) + (lotNow == c && lotCars.TrueForAll(w => w.C != null) ? " PASS" : " GLITCH"));
                    string blocked = ""; for (float v = -1; v < c.Fore + 5; v += 0.25f) if (!Town.Walkable(c.W(0, 0, v))) blocked += " " + v; if (!Town.Walkable(c.DeskStand)) blocked += " desk"; foreach (var w in lotCars) { var t = w.C != null ? w.C.GetComponent<Thing>() : null; if (t != null && !Town.Walkable(t.Stand)) blocked += " " + w.C.Spec.Name + " at " + (Quaternion.Inverse(c.Q) * (t.Stand - c.O)); } Note("  on foot from the street to the desk and every car " + (blocked == "" ? "PASS" : "GLITCH, no way:" + blocked));
                    Cam(c.W(0, 3, 4), c.Yaw + 12, 8, 24); yield return snap(tag + "a-street", 2); Stand(-1.5f, c.Fore + 1.5f, 20); yield return snap(tag + "b-hall", 1.5f); Stand(c.Wide / 2 - 4, c.Deep - 4, 222); yield return snap(tag + "c-back", 1);
                    OpenLotWall(); yield return snap(tag + "d-wall", 1); Hud.CloseModal(); yield return null;
                    int index = c.Who.Models[0]; OpenWorldCar(index); until = Time.realtimeSinceStartup + 30; while (worldStage == null && Time.realtimeSinceStartup < until) yield return null; yield return snap(tag + "e-stand", 1); ShowWorldCar(worldNow + 1); Note("  next one: " + Car.Lineup[worldNow].Name + (worldNow != index && Array.IndexOf(c.Who.Models, worldNow) >= 0 ? " PASS" : " GLITCH")); until = Time.realtimeSinceStartup + 30; while ((worldStage == null || worldStage.Spec.Kit != Car.Lineup[worldNow].Kit) && Time.realtimeSinceStartup < until) yield return null; Hud.CloseModal(); yield return null;
                    int cash = Save.money; StartTestDrive(index); yield return snap(tag + "f-drive", 1.5f); bool drove = testing && InCar; ExitCar(); yield return null; Note("  test drive " + (drove && !testing && Save.money == cash ? "PASS" : "GLITCH") + ", you stand at " + (You.transform.position - c.O));
                    int had = Save.fleet.Count; BuyCarFor(index, Car.Lineup[index].Price, 0, 0); yield return null; bool there = Flat(MyCar.transform.position - c.Exit).magnitude < 3; Note("  bought " + MyCar.Spec.Name + (Save.car == index && there && Save.fleet.Count == had + 1 && Save.money < cash ? " PASS" : " GLITCH") + " at " + (MyCar.transform.position - c.O)); Cam(c.Exit + Vector3.up, c.Yaw + 30, 10, 9); yield return snap(tag + "g-yours", 1);
                    // Off the lot and into the street, by itself.
                    EnterCar(); yield return null; var start = MyCar.transform.position; Time.captureDeltaTime = 1 / 20f; Dash.ShotSteer = 0; Dash.ShotGas = 1; float most = 0; for (float t = 0; t < 8 && most < 10; t += Time.deltaTime) { yield return null; most = Mathf.Max(most, Flat(MyCar.transform.position - start).magnitude); } Dash.ShotGas = 0; Time.captureDeltaTime = 0; Note("  drove " + most.ToString("0.0") + " m off the lot " + (most >= 10 ? "PASS" : "GLITCH"));
                    // Whoever it drove into on the sidewalk calls the police a few seconds later: not for this test.
                    for (float t = 0; t < 9; t += Time.deltaTime) { Save.wanted = 0; Save.heat = 0; yield return null; } for (int i = 0; i < 20 && InCar; i++) { MyCar.Stop(); ExitCar(); yield return null; } if (InCar) Note("GLITCH still in the car");
                }
            }
            Application.logMessageReceived -= hook; Note("done");
        }
    }
}

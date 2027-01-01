using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Walking round Auto World: the vehicles nearest you roll out one at a time and leave again behind you, so the
    /// building never holds more than a couple of dozen. Tap one, or pick a brand from the picture wall, and it goes up
    /// on the turntable: try paint, hear it, test drive it, make a deal.
    public partial class Life
    {
        static bool IsBrand(int index) => index >= Car.BrandFirst && index < Car.Lineup.Length;
        static int BrandIndex(string kit) => Array.FindIndex(Car.Lineup, m => m.Kit == kit);

        class WorldCar { public string Kit; public int Index; public Town.BrandHall Hall; public Vector3 At; public Quaternion Turn; public Car C; public bool Solid, Rock; }
        readonly List<WorldCar> worldCars = new List<WorldCar>();
        Transform worldRoot;
        ResourceRequest worldLoad; WorldCar worldLoading;
        Avatar worldHost; bool worldProps; int worldOut;
        const int WorldMost = 22;                     // on show at once
        const float WorldNear = 46, WorldGone = 62;   // rolls out within, taken away beyond

        RectTransform worldUi, worldDots, worldBars; Car worldStage; int worldNow = -1; string worldPaint; bool worldLit; int worldWant = -1;
        Text worldName, worldPrice, worldTagText; Image worldTag;

        void SetUpAutoWorld()
        {
            worldRoot = new GameObject("Auto World cars").transform; worldRoot.SetParent(Town.transform, false);
            foreach (var (kit, hall, at, yaw) in Town.WorldSpots) worldCars.Add(new WorldCar { Kit = kit, Index = BrandIndex(kit), Hall = hall, At = at, Turn = Quaternion.Euler(0, yaw, 0) });
            foreach (var (kit, at, yaw) in Town.WorldRocks) worldCars.Add(new WorldCar { Kit = kit, Index = BrandIndex(kit), At = at + Vector3.up * Town.WorldRockHigh, Turn = Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(-Town.WorldRockTilt, 0, 0), Rock = true });
            Thing Spot(string id, Vector3 at, Vector3 mid, Vector3 size, Vector3 stand, float face)
            {
                var go = new GameObject(id); go.transform.SetParent(worldRoot, false); go.transform.position = at;
                var box = go.AddComponent<BoxCollider>(); box.center = mid; box.size = size;
                var t = go.AddComponent<Thing>(); t.Id = id; t.Title = "Auto World"; t.Stand = stand; t.Face = face;
                t.Add(new Act { Name = "Pick a brand", Minutes = 0, Line = "What have you got?", OnDone = l => l.OpenWorldBrands() });
                return t;
            }
            Spot("worlddesk", Town.WorldDesk, new Vector3(0, 0.9f, 0), new Vector3(1.6f, 1.9f, 5.4f), Town.WorldDesk + new Vector3(1.4f, 0, 0), 270);
            Spot("worldwall", new Vector3(Town.WorldLobby + 0.4f, 0, 33.5f), new Vector3(0, 3.7f, 0), new Vector3(0.3f, 5.4f, 14), new Vector3(Town.WorldLobby + 2.2f, 0, 33.5f), 270);
        }

        double worldBlindMs;       // what WorldBlinds took this frame, for the tour

        void AutoWorldTick()
        {
            if (Town == null || worldRoot == null) return;
            var at = InCar && MyCar != null ? MyCar.transform.position : You.transform.position; var H = Town.WorldHall;
            float far = Abroad.Here != null || Inside ? 9999 : Mathf.Max(Mathf.Abs(at.x - H.center.x) - H.width / 2, Mathf.Abs(at.z - H.center.y) - H.height / 2);
            long began = System.Diagnostics.Stopwatch.GetTimestamp(); Town.WorldBlinds(Rig.Cam.transform.position); worldBlindMs = (System.Diagnostics.Stopwatch.GetTimestamp() - began) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
            if (far > 240) { if (worldOut > 0 || worldHost != null || worldLoad != null) ClearWorld(); return; }
            WorldSolids(); WireWorldLift();

            var eye = Rig.Cam.transform.position;
            foreach (var l in Town.WorldLights) if (l != null) { bool on = far < 30 && (l.transform.position - eye).sqrMagnitude < 30 * 30; if (l.enabled != on) l.enabled = on; }
            float inside = Mathf.Clamp01(1 - far / 8);
            if (inside > 0.01f)
            {
                RenderSettings.ambientSkyColor = Color.Lerp(RenderSettings.ambientSkyColor, Shapes.Hex("#C9CDD6"), inside * 0.75f);
                RenderSettings.ambientEquatorColor = Color.Lerp(RenderSettings.ambientEquatorColor, Shapes.Hex("#B9B4AC"), inside * 0.75f);
                RenderSettings.ambientGroundColor = Color.Lerp(RenderSettings.ambientGroundColor, Shapes.Hex("#77716A"), inside * 0.75f);
            }
            // The roof lifts away only for a camera looking down into the building from above it.
            bool over = H.Contains(new Vector2(Rig.Focus.x, Rig.Focus.z)); float top = Rig.Focus.x > Town.WorldLobby ? Town.WorldLobbyTop : Town.WorldTop;
            bool roof = eye.y < top - 0.05f || !over;
            if (Town.WorldRoof != null && Town.WorldRoof.gameObject.activeSelf != roof) Town.WorldRoof.gameObject.SetActive(roof);
            if (Town.WorldCeiling != null && Town.WorldCeiling.gameObject.activeSelf != roof) Town.WorldCeiling.gameObject.SetActive(roof);

            RollOutWorld(at, far);
            // Cabins only matter up close.
            if (worldCars.Count > 0)
                for (int n = 0; n < 3; n++)
                {
                    var w = worldCars[(Time.frameCount * 3 + n) % worldCars.Count]; if (w.C == null) continue;
                    bool close = (w.At - eye).sqrMagnitude < 13 * 13;
                    foreach (Transform part in w.C.Body.GetComponentsInChildren<Transform>(true)) if (part.name == "Interior") { if (part.gameObject.activeSelf != close) part.gameObject.SetActive(close); break; }
                }
            if (worldUi != null)
            {
                if (Rig.Dragged) worldLit = true;
                if (!worldLit) Rig.Yaw += Time.unscaledDeltaTime * 9;
                FrameWorldCar();
                if (worldStage != null) worldStage.ShowroomSound(Time.deltaTime);
            }
        }

        /// Furniture blocks you once it's there: added after the clean-up that takes out walls with nothing in them.
        void WorldSolids()
        {
            if (worldProps || !Town.WorldPlace.Up) return;
            worldProps = true;
            void Add(Rect r) { Town.Solids.Add(r); Car.Solids.Add(r); }
            var near = Town.transform.Find(Town.WorldPlace.Id + " near"); if (near == null) return;
            foreach (var f in near.GetComponentsInChildren<Fitting>())
            {
                var b = new Bounds(); bool any = false; foreach (var r in f.GetComponentsInChildren<Renderer>()) { if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
                if (!any || b.min.y > 0.5f || b.size.y < 0.25f || b.size.x < 0.25f || b.size.z < 0.25f) continue;
                Vector2 c = new Vector2(b.center.x, b.center.z), s = new Vector2(b.size.x, b.size.z);
                if (f.name == "palmPot" || f.name == "pottedPlant") s = Vector2.one * Mathf.Min(0.5f, Mathf.Min(s.x, s.y) * 0.5f);     // the pot, not the leaves
                if (b.min.y > 0.3f) continue;                                                                                       // stands on something that already blocks
                Add(new Rect(c - s / 2, s));
            }
            Add(WorldPod);
            Add(Rect.MinMaxRect(Town.WorldDesk.x - 0.5f, Town.WorldDesk.z - 2.65f, Town.WorldDesk.x + 0.5f, Town.WorldDesk.z + 2.65f));
            for (int i = 0; i < Town.WorldCols - 1; i++) { float x = Town.WorldFirstX - Town.WorldBay * i - Town.WorldBay / 2; Add(Rect.MinMaxRect(x - 1.7f, Town.WorldMidZ - 1.08f, x + 1.7f, Town.WorldMidZ + 1.08f)); }
        }

        static readonly Rect WorldPod = Rect.MinMaxRect(-214.8f, 23.7f, -212.4f, 26.0f);
        Thing worldLiftDoor;

        /// The lobby's elevator works like the one beside a shop's door: walk into it.
        void WireWorldLift()
        {
            if (worldLiftDoor != null || Town.WorldLift == null) return; var garage = Basement.For(WorldKey); if (garage == null) return;
            var go = new GameObject("worldlift"); go.transform.SetParent(Town.WorldLift.transform, false); go.transform.position = new Vector3(-213.6f, 0, 26.0f);
            var box = go.AddComponent<BoxCollider>(); box.center = new Vector3(0, 1.2f, 0); box.size = new Vector3(0.3f, 2.4f, 1.6f);
            var t = worldLiftDoor = go.AddComponent<Thing>(); t.Id = "lift"; t.Title = "Elevator"; t.Stand = new Vector3(-213.6f, 0, 26.9f); t.Face = 180;
            t.Add(new Act { Name = "Take the elevator", Minutes = 0, Door = true, Dial = true, Blocked = s => garageRide ? "Already moving" : null, OnDone = l => l.OpenHomePad(garage, null, HomeStop.Shop, WorldKey) });
        }

        /// Nearest first, one at a time, loaded in the background; the farthest behind you make room.
        void RollOutWorld(Vector3 at, float far)
        {
            if (worldHost == null && far < 60)
            {
                worldHost = Avatar.Spawn(worldRoot, "Suit_Female", 2, 1, 1, 0, "Dana");
                worldHost.transform.SetPositionAndRotation(Town.WorldDesk + new Vector3(-1.0f, 0.04f, -0.6f), Quaternion.Euler(0, 90, 0));
                worldHost.Play("idle", false, true);
                return;
            }
            if (worldLoad != null)
            {
                if (!worldLoad.isDone) return;
                var w = worldLoading; worldLoad = null; worldLoading = null;
                if (w == null) PutOnStage(); else if (w.C == null) PutOut(w);
                return;
            }
            if (worldWant >= 0) { worldLoad = Resources.LoadAsync<GameObject>("Packs/Vehicles/" + Car.Lineup[worldWant].Kit); return; }
            WorldCar pick = null, drop = null; float best = float.MaxValue, worst = 0;
            foreach (var w in worldCars)
            {
                float d = (w.At - at).magnitude; bool want = w.Rock ? d < 200 : d < WorldNear && far < 25; bool gone = w.Rock ? d > 235 : d > WorldGone || far > 40;
                if (w.C != null) { if (gone && d > worst) { worst = d; drop = w; } }
                else if (want && w.Index >= 0 && d < best) { best = d; pick = w; }
            }
            if (drop != null) { TakeIn(drop); return; }
            if (pick == null) return;
            if (worldOut >= WorldMost)
            {
                // Full: the farthest one out makes room, but only for one that's clearly nearer.
                foreach (var w in worldCars) if (w.C != null && !w.Rock) { float d = (w.At - at).magnitude; if (d > worst) { worst = d; drop = w; } }
                if (drop != null && worst > best + 6) TakeIn(drop);
                return;
            }
            worldLoading = pick; worldLoad = Resources.LoadAsync<GameObject>("Packs/Vehicles/" + pick.Kit);
        }

        Car DisplayCar(int index, Vector3 at)
        {
            var c = Car.Spawn(lotRoot != null ? lotRoot : worldRoot, Car.Lineup[index], at, 0);
            c.Running = false; c.Player = false; c.Stop(); c.enabled = false; Car.All.Remove(c);
            return c;
        }

        void PutOut(WorldCar w)
        {
            var c = DisplayCar(w.Index, w.At); c.transform.rotation = w.Turn; w.C = c; worldOut++;
            if (w.Rock) return;
            NoShadow(c);
            if (!w.Solid)
            {
                w.Solid = true; float l = c.Length / 2, h = (c.Spec.Width > 0 ? c.Spec.Width - 0.12f : c.Width) / 2; var r = Rect.MinMaxRect(w.At.x - l, w.At.z - h, w.At.x + l, w.At.z + h); Town.Solids.Add(r); Car.Solids.Add(r);
            }
            int index = w.Index; var spec = c.Spec; var nose = w.Turn * Vector3.forward;
            PriceCard(c, w.At, w.Turn, w.Hall.Hex);
            NoShadow(c);

            var t = c.gameObject.AddComponent<Thing>(); t.Id = "world" + index; t.Title = spec.Full;
            t.Stand = w.At + nose * (c.Length / 2 + 0.7f); t.Face = w.Turn.eulerAngles.y + 180;
            t.Add(new Act { Name = "Look it over", Minutes = 0, Line = "Ooh, look at this one.", OnDone = l => l.OpenWorldCar(index) });
            t.Add(new Act { Name = "Test drive", Minutes = 0, Line = "Mind if I take it for a spin?", Blocked = s => testing ? "Already test driving" : null, OnDone = l => l.StartTestDrive(index) });
            t.Add(new Act { Name = "Make a deal", Minutes = 0, Line = "Let's talk numbers.", Blocked = s => s.car == index && s.carClaimed ? "You already drive one" : null, OnDone = l => { l.legendWant = null; l.OpenDeal(index); } });
        }

        /// What it is, what it makes and does, and what it costs.
        static void PriceCard(Car c, Vector3 at, Quaternion turn, string hex)
        {
            var spec = c.Spec; var nose = turn * Vector3.forward;
            // A lit card on a post by the nose: what it is, what it makes, what it does, what it costs.
            var card = new GameObject("Card").transform; card.SetParent(c.transform, false); card.position = at + nose * (c.Length / 2 + 0.25f) + Vector3.Cross(Vector3.up, nose) * 1.25f - Vector3.up * 0.03f; card.rotation = turn;
            Shapes.Box(card, new Vector3(0, 0.5f, 0), new Vector3(0.05f, 1.0f, 0.05f), Shapes.Mat(Shapes.Hex("#17191D"), 0.6f), "Post"); var plate = Shapes.Box(card, new Vector3(0, 1.14f, 0), new Vector3(0.84f, 0.56f, 0.04f), Shapes.Mat(Shapes.Hex("#17191D"), 0.6f), "Plate"); plate.transform.localRotation = Quaternion.Euler(-24, 0, 0);
            var cv = new GameObject("Text", typeof(RectTransform)); cv.transform.SetParent(plate.transform.parent, false); cv.transform.localPosition = new Vector3(0, 1.14f, 0) + Quaternion.Euler(-24, 0, 0) * new Vector3(0, 0, 0.025f); cv.transform.localRotation = Quaternion.Euler(-24, 0, 0) * Quaternion.Euler(0, 180, 0);
            cv.AddComponent<Canvas>().renderMode = RenderMode.WorldSpace; var rt = (RectTransform)cv.transform; rt.sizeDelta = new Vector2(800, 520); rt.localScale = Vector3.one * 0.001f;
            var name = Ui.Label("Name", rt, spec.Full, 64, Color.white, true); name.resizeTextForBestFit = true; name.resizeTextMinSize = 24; name.resizeTextMaxSize = 64; Ui.Place(name.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -28), new Vector2(740, 150));
            Ui.Place(Ui.Label("Power", rt, spec.HorsesNow + " hp   ·   " + Mathf.RoundToInt(spec.TopSpeed * 2.237f) + " mph", 58, Shapes.Hex(hex), true).rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -200), new Vector2(760, 90));
            Ui.Place(Ui.Label("Price", rt, "$" + spec.Price.ToString("N0"), 84, Shapes.Hex("#FFC94A"), true).rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(760, 130));
        }

        void TakeIn(WorldCar w)
        {
            if (w.C == null) return;
            Destroy(w.C.gameObject); w.C = null; worldOut--;
            LetGoOfKit(w.Kit);
        }

        /// The shapes of a vehicle nobody shows, drives or owns go out of memory; it loads again when it's wanted.
        void LetGoOfKit(string kit)
        {
            if (MyCar != null && MyCar.Spec.Kit == kit || worldStage != null && worldStage.Spec.Kit == kit || worldCars.Exists(w => w.C != null && w.Kit == kit) || Car.All.Exists(c => c != null && c.Spec != null && c.Spec.Kit == kit)) return;
            if (Save.fleet != null) foreach (var o in Save.fleet) if (o.model >= 0 && o.model < Car.Lineup.Length && Car.Lineup[o.model].Kit == kit) return;
            StartCoroutine(Later());
            IEnumerator Later()
            {
                yield return null; yield return null;
                if (worldLoading != null && worldLoading.Kit == kit || worldWant >= 0 || worldCars.Exists(w => w.C != null && w.Kit == kit)) yield break;
                var file = Resources.Load<GameObject>("Packs/Vehicles/" + kit); if (file == null) yield break;
                foreach (var f in file.GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh != null) Resources.UnloadAsset(f.sharedMesh);
            }
        }

        void ClearWorld()
        {
            foreach (var w in worldCars) if (w.C != null) TakeIn(w);
            if (worldHost != null) Destroy(worldHost.gameObject);
            worldHost = null; worldLoad = null; worldLoading = null; worldOut = 0;
            if (Town.WorldRoof != null) Town.WorldRoof.gameObject.SetActive(true);
        }

        // ---------- The picture wall: a brand, then a car ----------

        RectTransform WorldWall(string title, string hex, Action back)
        {
            var root = Hud.OpenOverlay("Auto World"); Hud.SetGameUi(true); root.gameObject.AddComponent<UiGone>().Gone = () => { if (this != null && Hud != null && worldUi == null) Hud.SetGameUi(false); };
            var dark = Ui.Panel("Dark", root, new Color(0.05f, 0.06f, 0.08f, 0.86f), false); Ui.Stretch(dark.rectTransform);
            var band = Ui.Panel("Band", root, Shapes.Hex(hex), false, 2f); Ui.Place(band.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -108), new Vector2(620, 6));
            Ui.Place(Ui.Label("Title", root, title, 46, Color.white, true).rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -36), new Vector2(1200, 64));
            Hud.RoundButton(root, "close", Hud.Glass, Color.white, 84, () => Hud.CloseModal(), out var close); Ui.Place(close.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-40, -28), new Vector2(84, 84));
            if (back != null)
            {
                var b = Ui.Panel("Back", root, Hud.Glass, true); Ui.Place(b.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -28), new Vector2(84, 84));
                b.gameObject.AddComponent<Button>().onClick.AddListener(() => { Sfx("ui_click_002", 0.5f); back(); }); Hud.Art(b.transform, ActIcons.Art("left-arrow"), Vector2.zero, 52);
            }
            return root;
        }

        /// One picture tile: the truck, big, on its brand's color.
        void WorldTile(Transform on, Vector2 at, Vector2 size, string hex, string kit, string name, string sub, Action act)
        {
            var b = Ui.Panel("Tile " + name, on, Color.Lerp(Shapes.Hex(hex), new Color(0.08f, 0.09f, 0.11f), 0.66f), false, 1.6f); Ui.Shadow(b, 0.4f, 6); Ui.Place(b.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), at, size);
            var edge = Ui.Panel("Edge", b.transform, Shapes.Hex(hex), false, 6f); edge.raycastTarget = false; Ui.Place(edge.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 0), new Vector2(size.x - 40, 5));
            var pic = CarTiles.Get(kit);
            if (pic != null) { var im = new GameObject("Car", typeof(RectTransform)).AddComponent<Image>(); im.transform.SetParent(b.transform, false); im.sprite = pic; im.preserveAspect = true; im.raycastTarget = false; Ui.Place(im.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -4), new Vector2(size.x - 14, size.y - 58)); }
            var l = Ui.Label("Name", b.transform, name, 25, Color.white, true); Hud.Fit(l, 12); Ui.Place(l.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, sub != null ? 34 : 18), new Vector2(size.x - 20, 30));
            if (sub != null) { var p = Ui.Label("Sub", b.transform, sub, 20, Hud.Gold, true); Hud.Fit(p, 11); Ui.Place(p.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 10), new Vector2(size.x - 20, 26)); }
            b.gameObject.AddComponent<Button>().onClick.AddListener(() => { Sfx("ui_click_002", 0.5f); act(); });
        }

        void OpenWorldBrands()
        {
            if (InCar) return;
            var root = WorldWall("AUTO WORLD", "#FF9A3C", null); Sfx("ui_maximize_003", 0.45f);
            for (int i = 0; i < Town.BrandHalls.Length; i++)
            {
                var h = Town.BrandHalls[i];
                WorldTile(root, new Vector2((i % 6 - 2.5f) * 256, 183 - i / 6 * 226), new Vector2(240, 214), h.Hex, "bl-" + h.Kits[0], h.Name, null, () => { Hud.CloseModal(); OpenWorldBrand(h); });
            }
        }

        void OpenWorldBrand(Town.BrandHall h)
        {
            var root = WorldWall(h.Name, h.Hex, () => { Hud.CloseModal(); OpenWorldBrands(); });
            int n = h.Kits.Length, cols = n <= 4 ? 2 : n <= 6 ? 3 : 4, rows = (n + cols - 1) / cols; float w = cols == 2 ? 560 : cols == 3 ? 470 : 372, t = 372;
            for (int i = 0; i < n; i++)
            {
                string kit = "bl-" + h.Kits[i]; int index = BrandIndex(kit); var spec = Car.Lineup[index]; int inRow = Mathf.Min(cols, n - i / cols * cols);
                WorldTile(root, new Vector2((i % cols - (inRow - 1) / 2f) * w, -40 + ((rows - 1) / 2f - i / cols) * t), new Vector2(w - 20, t - 20), h.Hex, kit, spec.Name, Mathf.RoundToInt(spec.Hp) + " hp   ·   $" + spec.Price.ToString("N0"), () => { Hud.CloseModal(); OpenWorldCar(index); });
            }
        }

        // ---------- On the turntable ----------

        static Town.BrandHall HallOf(int index) => Array.Find(Town.BrandHalls, h => Array.IndexOf(h.Kits, Car.Lineup[index].Kit.Substring(3)) >= 0) ?? Town.BrandHalls[0];

        void OpenWorldCar(int index)
        {
            if (InCar) return;
            worldUi = Hud.OpenOverlay("Turntable"); worldUi.gameObject.AddComponent<UiGone>().Gone = WorldCarGone; Hud.SetGameUi(true); LotAside(true);
            Sfx("ui_maximize_003", 0.45f);
            var head = Hud.Card("Head", worldUi, Hud.Glass); Ui.Place(head.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -150), new Vector2(620, 400));
            worldTag = Ui.Panel("Brand", head.transform, Color.white, false, 2f); Ui.Place(worldTag.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(26, -22), new Vector2(330, 38));
            worldTagText = Ui.Label("Text", worldTag.transform, "", 20, Hud.Ink, true); Ui.Stretch(worldTagText.rectTransform); Hud.Fit(worldTagText, 12);
            worldName = Ui.Label("Name", head.transform, "", 38, Color.white, true, TextAnchor.UpperLeft); Hud.Fit(worldName, 20); Ui.Place(worldName.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(26, -68), new Vector2(568, 50));
            worldPrice = Ui.Label("Price", head.transform, "", 32, Hud.Gold, true, TextAnchor.UpperLeft); Hud.Fit(worldPrice, 18); Ui.Place(worldPrice.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(26, -118), new Vector2(568, 44));
            worldBars = Ui.Rect("Bars", head.transform); Ui.Place(worldBars, new Vector2(0, 1), new Vector2(0, 1), new Vector2(26, -176), new Vector2(568, 210));
            Hud.RoundButton(worldUi, "close", Hud.Glass, Color.white, 84, () => Hud.CloseModal(), out var close); Ui.Place(close.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-40, -36), new Vector2(84, 84));
            worldDots = Ui.Rect("Paints", worldUi); Ui.Place(worldDots, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 196), new Vector2(1000, 70));
            void Do(float x, string icon, string label, Color bg, Action act, float size = 120)
            {
                var b = Ui.Panel(label, worldUi, bg, true); Ui.Shadow(b, 0.35f, 5); Ui.Place(b.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(x, 58), new Vector2(size, size));
                b.gameObject.AddComponent<Button>().onClick.AddListener(() => { Sfx("ui_click_002", 0.5f); act(); }); Hud.Art(b.transform, ActIcons.Art(icon), Vector2.zero, size * 0.62f); Hud.AddCaption(b.transform, label);
            }
            Do(-525, "left-arrow", "Last one", Hud.Glass, () => ShowWorldCar(worldNow - 1), 100);
            Do(-315, "megaphone", "Rev it", Hud.Glass, () => { if (worldStage != null) worldStage.RevUp(); });
            Do(-105, "key", "Test drive", new Color(Hud.Mint.r, Hud.Mint.g, Hud.Mint.b, 0.75f), () => { int n = worldNow; Hud.CloseModal(); if (!testing) StartTestDrive(n); });
            Do(105, "handshake", "Make a deal", new Color(Hud.Gold.r, Hud.Gold.g, Hud.Gold.b, 0.75f), () =>
            {
                int n = worldNow; if (Save.car == n && Save.carClaimed) { Toast("You already drive one of these.", true); return; }
                legendWant = worldPaint; Hud.CloseModal(); OpenDeal(n);
            });
            Do(315, "automobile", lotNow != null ? "All cars" : "All brands", Hud.Glass, () => { Hud.CloseModal(); if (lotNow != null) OpenLotWall(); else OpenWorldBrands(); });
            Do(525, "right-arrow", "Next one", Hud.Glass, () => ShowWorldCar(worldNow + 1), 100);
            worldNow = -1;
            ShowWorldCar(index);
        }

        void ShowWorldCar(int index)
        {
            if (worldUi == null) return;
            index = StageStep(index);
            worldNow = index; worldPaint = null; worldLit = false;
            var spec = Car.Lineup[index];
            worldTag.color = Shapes.Hex(lotNow != null ? lotNow.Who.Hex : HallOf(index).Hex); worldTagText.text = spec.Brand.ToUpperInvariant(); worldName.text = spec.Full; worldPrice.text = "$" + spec.Price.ToString("N0") + "   ·   " + PowerLine(spec);
            foreach (Transform t in worldBars) Destroy(t.gameObject);
            MiniBar(worldBars, 0, 0, 268, "Top speed  ·  " + Mathf.RoundToInt(spec.TopSpeed * 2.237f) + " mph", Mathf.InverseLerp(20, 125, spec.TopSpeed));
            MiniBar(worldBars, 300, 0, 268, "Acceleration  ·  " + Sixty(spec), Mathf.InverseLerp(14f, 1.8f, ZeroToSixty(spec)));
            MiniBar(worldBars, 0, 66, 268, "Torque  ·  " + Mathf.RoundToInt(spec.Torque) + " lb-ft", Mathf.InverseLerp(50, 1400, spec.Torque));
            MiniBar(worldBars, 300, 66, 268, "Weight  ·  " + Mathf.RoundToInt(spec.Weight).ToString("N0") + " lb", Mathf.InverseLerp(1300, 9700, spec.Weight));
            MiniBar(worldBars, 0, 132, 268, "Grip in corners", Mathf.InverseLerp(0.6f, 1.34f, spec.Grip));
            MiniBar(worldBars, 300, 132, 268, "Off-road", spec.OffRoad ? Mathf.InverseLerp(1.1f, 0.68f, spec.Grip) * 0.5f + 0.5f : 0.08f);
            WorldDots(spec);
            Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.PanOnDrag = false; Rig.Yaw = 325; Rig.Pitch = 11; Rig.Distance = 9.4f; if (lotNow != null) { Rig.Yaw = lotNow.Yaw + 325; Rig.Distance = Mathf.Min(9.4f, (lotNow.Deep - lotNow.Fore) * 0.44f - 0.9f); } FrameWorldCar(); Rig.Snap();
            worldWant = index; if (worldLoading != null) { worldLoading = null; worldLoad = null; }      // this one first
            Sfx("ui_click_002", 0.4f);
        }

        /// Beside the numbers and above the buttons, whichever side you look from.
        void FrameWorldCar() => Rig.Focus = TurntableAt + new Vector3(0, -0.3f, 0) - Quaternion.Euler(0, Rig.Yaw, 0) * Vector3.right * 1.5f;

        void PutOnStage()
        {
            int index = worldWant; worldWant = -1;
            var old = worldStage; worldStage = null;
            if (old != null) { string kit = old.Spec.Kit; Destroy(old.gameObject); if (index < 0 || Car.Lineup[index].Kit != kit) LetGoOfKit(kit); }
            if (worldUi == null || index < 0) return;
            worldStage = DisplayCar(index, TurntableAt); worldStage.transform.rotation = Quaternion.Euler(0, 180, 0); worldStage.SetLights(true);
            if (worldPaint != null) BlenderCar.SetPaint(worldStage.Body.gameObject, Shapes.Hex(worldPaint));
        }

        void WorldDots(Car.Model spec)
        {
            foreach (Transform t in worldDots) Destroy(t.gameObject);
            var hexes = new List<string> { spec.Paint, "#C8101A", "#F06A1A", "#F9C80E", "#4FA83D", "#1B4FC4", "#C2A36B", "#F2F2F2", "#8A8F96", "#0D0E10" };
            for (int i = 0; i < hexes.Count; i++)
            {
                string hex = hexes[i]; bool factory = i == 0, on = factory ? worldPaint == null : worldPaint == hex;
                var ring = Ui.Panel("Ring", worldDots, on ? Color.white : new Color(0, 0, 0, 0.45f), true); Ui.Place(ring.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2((i - (hexes.Count - 1) / 2f) * 84, 0), Vector2.one * 68);
                var dot = Ui.Panel("Dot", ring.transform, Shapes.Hex(hex), true); dot.raycastTarget = false; Ui.Place(dot.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * 56);
                ring.gameObject.AddComponent<Button>().onClick.AddListener(() =>
                {
                    worldPaint = factory ? null : hex; if (worldStage != null) BlenderCar.SetPaint(worldStage.Body.gameObject, Shapes.Hex(hex));
                    Sfx("ui_click_002", 0.45f); WorldDots(spec);
                });
            }
        }

        void WorldCarGone()
        {
            if (this == null || Rig == null) return;
            LotAside(false); worldUi = null; worldNow = -1; worldPaint = null; worldWant = -1; if (worldLoading == null) worldLoad = null;
            if (worldStage != null) { string kit = worldStage.Spec.Kit; Destroy(worldStage.gameObject); worldStage = null; LetGoOfKit(kit); }
            Hud.SetGameUi(false);
            if (InCar) return;
            Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Pitch = 46; Rig.Distance = 13; Rig.Snap();
        }

        // ---------- Screenshot tour ----------

        /// "autoworld": the building, every hall and the picture wall. "autoworldcars": every vehicle on the turntable, front and back.
        IEnumerator AutoWorldShots(Func<string, float, IEnumerator> snap, string folder)
        {
            void Cam(Vector3 focus, float yaw, float pitch, float dist) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = focus; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = dist; Rig.Snap(); }
            // Standing on a spot, eyes 1.65 m up, looking a way.
            void Eye(float x, float z, float yaw, float down = 2) { You.Place(new Vector3(x, 0, z), yaw); var q = Quaternion.Euler(down, yaw, 0); Cam(new Vector3(x, 1.65f, z) + q * Vector3.forward * 0.5f, yaw, down, 0.5f); }
            var log = new StringBuilder(); void Note(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, OnlyShots + "-report.txt"), log.ToString()); }
            Application.LogCallback hook = (msg, trace, type) => { if (type == LogType.Error || type == LogType.Exception) Note(type + ": " + msg + "\n" + trace); }; Application.logMessageReceived += hook;
            Hud.CloseModal(); You.ResetAll(); if (InCar) ExitCar(); Save.minute = 13 * 60; Save.money = 9000000; Save.day = 9; if (!Save.carClaimed) { ClaimCar(); Hud.CloseModal(); }
            Rig.Bounds = Town.CamBounds; Rig.MaxDistanceOverride = 320;
            IEnumerator Settle(float most) { float until = Time.realtimeSinceStartup + most; yield return null; yield return null; int calm = 0; while (Time.realtimeSinceStartup < until && calm < 12) { calm = worldLoad == null && Town.WorldPlace.Up ? calm + 1 : 0; yield return null; } }
            // What one drawn picture costs from where the camera stands. The limit inside a hall is 3.0 M triangles and 5,000 draws.
            using var drawn = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Draw Calls Count"); using var corners = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Triangles Count");
            IEnumerator Count(string what) { bool was = Rig.Cam.enabled; Rig.Cam.enabled = false; for (int i = 0; i < 240; i++) yield return null; Rig.Cam.enabled = true; for (int i = 0; i < 5; i++) yield return null; long d = drawn.LastValue, c = corners.LastValue; Rig.Cam.enabled = was; Note($"{(d > 0 && c > 0 && d <= 5000 && c <= 3000000 ? "ok   " : "OVER ")} {what}: draws {d}, triangles {c / 1000}k, {Town.WorldHidden} pieces of town not drawn"); }
            Note("before: " + PerfLog.UsedGb.ToString("0.000") + " GB, vehicles " + Car.BrandCount);
            You.Place(new Vector3(-188, 0, 48), 270); yield return Settle(40); Note("lobby up: " + PerfLog.UsedGb.ToString("0.000") + " GB, out " + worldOut);

            if (OnlyShots == "autoworldcars")
            {
                You.Place(new Vector3(-203, 0, 48), 270); yield return Settle(30);
                for (int i = Car.BrandFirst; i < Car.Lineup.Length; i++)
                {
                    if (i == Car.BrandFirst) OpenWorldCar(i); else ShowWorldCar(i);
                    worldLit = true; float until = Time.realtimeSinceStartup + 20; while ((worldStage == null || worldStage.Spec != Car.Lineup[i]) && Time.realtimeSinceStartup < until) yield return null;
                    if (worldStage == null) { Note("NOT ON STAGE " + Car.Lineup[i].Full); continue; }
                    var c = worldStage; Note(c.Spec.Full + ": " + c.Width.ToString("0.00") + " x " + c.Length.ToString("0.00") + ", wheels " + c.Wheels.Count + ", plate " + (BlenderCar.Part(c.Body, "Anchor_Plate") != null) + ", " + PowerLine(c.Spec) + ", " + Mathf.RoundToInt(c.Spec.TopSpeed * 2.237f) + " mph (real " + c.Spec.TopMph + "), 0-60 " + ZeroToSixty(c.Spec).ToString("0.0") + " (real " + c.Spec.Sixty + ")");
                    yield return snap((3000 + i) + "-" + c.Spec.Kit.Substring(3), 0.4f);
                }
                Note("after all: " + PerfLog.UsedGb.ToString("0.000") + " GB"); Hud.CloseModal(); Application.logMessageReceived -= hook; Note("done"); yield break;
            }

            Cam(new Vector3(-265, 4, 48), 0, 38, 150); yield return snap("2900-site", 3);
            Cam(new Vector3(-265, 4, 30), 20, 9, 95); yield return snap("2901-from-i10", 1);
            Cam(new Vector3(-196, 4, 48), 270, 7, 46); yield return snap("2902-front", 1);
            Cam(new Vector3(-240, 2, 14), 20, 8, 26); yield return snap("2903-rocks", 1);
            Eye(-184, 40, 285, -4); yield return snap("2904-front-on-foot", 1);
            Eye(-199, 48, 270); yield return Settle(30); yield return snap("2905-lobby", 1); yield return Count("lobby"); Eye(-199, 46, 318); yield return snap("2906-turntable", 1); Eye(-201, 44, 232); yield return snap("2907-desk", 1);
            foreach (var h in Town.BrandHalls)
            {
                var p = h.At(0, 0, -3.2f); Eye(p.x, p.z, h.Side > 0 ? 0 : 180, 1); yield return Settle(40); int nth = Array.IndexOf(Town.BrandHalls, h); string tag = (nth < 12 ? 2910 + nth * 3 : 2980 + (nth - 12) * 3).ToString();
                yield return snap(tag + "-hall-" + h.Name.ToLowerInvariant().Replace(" ", "").Replace("+", "-"), 1); yield return Count(h.Name + " from the door"); p = h.At(-2.6f, 0, 1); Eye(p.x, p.z, h.Side > 0 ? 38 : 142, 6); yield return snap(tag + "a-stand", 0.6f); yield return Count(h.Name + " at a stand"); p = h.At(2.4f, 0, 14.6f); Eye(p.x, p.z, h.Side > 0 ? 200 : 340, 3); yield return snap(tag + "b-looking-out", 0.6f); yield return Count(h.Name + " looking out");
                Note(h.Name + ": " + PerfLog.UsedGb.ToString("0.000") + " GB, out " + worldOut + ", showing " + worldCars.FindAll(w => w.Hall == h && w.C != null).Count + " of " + h.Kits.Length);
            }
            Eye(-222, 48, 270, 0); yield return Settle(30); yield return snap("2950-concourse", 1); yield return Count("concourse"); Eye(Town.WorldBack + 6, 47, 90, 0); yield return Settle(30); yield return snap("2951-concourse-back", 1); yield return Count("concourse from the back");
            // Walking the whole concourse out into the lobby, 5 m a second at 60 frames: what leaving out the hidden town costs a frame.
            {
                var ms = new List<double>(); bool was = Rig.Cam.enabled; Rig.Cam.enabled = false; for (int i = 0; i < 240; i++) yield return null;
                for (float x = Town.WorldBack + 6; x < Town.WorldLobby + 6; x += 5f / 60) { Eye(x, 47, 90, 0); yield return null; ms.Add(worldBlindMs); }
                Rig.Cam.enabled = was; int at = ms.IndexOf(ms.Max()); double most = ms[at]; ms.Sort(); Note($"walk: hiding the town takes {ms[ms.Count / 2]:0.00} ms, slow frames {ms[(int)(ms.Count * 0.98f)]:0.00}, slowest {most:0.00} (frame {at} of {ms.Count}), still hidden in the lobby {Town.WorldHidden}");
            }
            Cam(new Vector3(-262, 0, 48), 0, 62, 70); yield return snap("2952-from-above", 1);
            Eye(-203, 48, 270); yield return Settle(30); OpenWorldBrands(); yield return snap("2953-brands", 1); Hud.CloseModal(); OpenWorldBrand(Town.BrandHalls[2]); yield return snap("2954-jeep", 0.6f); Hud.CloseModal(); OpenWorldBrand(Town.BrandHalls[16]); yield return snap("2955-exotics", 0.6f); Hud.CloseModal();
            int raptor = BrandIndex("bl-raptorr"); OpenWorldCar(raptor); for (float t = 0; t < 20 && worldStage == null; t += Time.unscaledDeltaTime) yield return null; yield return snap("2956-turntable", 1);
            worldPaint = "#1B4FC4"; if (worldStage != null) { BlenderCar.SetPaint(worldStage.Body.gameObject, Shapes.Hex(worldPaint)); worldStage.RevUp(); } yield return snap("2957-blue", 0.8f);
            legendWant = worldPaint; Hud.CloseModal(); OpenDeal(raptor); yield return snap("2958-deal", 2); Hud.CloseModal();
            Save.minute = 22 * 60; Cam(new Vector3(-215, 4, 45), 300, 9, 62); yield return snap("2959-night", 3); Eye(-222, 48, 270, 0); yield return snap("2960-night-inside", 1); Save.minute = 13 * 60;
            StartTestDrive(raptor); yield return snap("2961-test-drive", 2); Note("test drive in " + MyCar.Spec.Full + " at " + MyCar.transform.position); ExitCar(); Note("back: testing " + testing);
            // Bought, then every kind of part put on: they have to fit a truck as well as they fit a coupe.
            EnsurePerf(); EnsureKit(); Hud.SetGameUi(true);
            foreach (var kit in new[] { "bl-raptorr", "bl-wrangler4", "bl-g63", "bl-cybertruck", "bl-willys", "bl-gtr35", "bl-mini64", "bl-jesko" })
            {
                BuyCarFor(BrandIndex(kit), 0, 0, 0); Save.fleet.Clear(); for (int i = 0; i < Save.kit.Length; i++) Save.kit[i] = 2; Save.carParts[0] = Save.carParts[1] = Save.carParts[3] = Save.carParts[4] = 2; Save.carRim = 5; Save.nitrous = 2;
                if (Car.Lineup[Save.car].Electric) Save.carParts[0] = Save.carParts[1] = Save.carParts[3] = Save.carParts[4] = Save.nitrous = 0;
                MyCar.Spec = MySpec(); ShopApplyLook(); var at = new Vector3(-187, 0, 48); MyCar.transform.SetPositionAndRotation(at, Quaternion.Euler(0, 180, 0));
                Cam(at + Vector3.up * 0.8f, 325, 12, 8.6f); yield return snap("297" + kit[3] + "-kitted-" + kit.Substring(3), 1.2f); Cam(at + Vector3.up * 0.8f, 145, 12, 8.6f); yield return snap("297" + kit[3] + "-kitted-" + kit.Substring(3) + "-rear", 0.6f);
                Note("kitted " + MyCar.Spec.Full + ": " + PowerLine(MyCar.Spec) + ", " + Mathf.RoundToInt(MyCar.Spec.TopSpeed * 2.237f) + " mph, seats " + CrewSeats(MyCar.Spec));
            }
            Hud.SetGameUi(false);
            You.Place(new Vector3(7, 0, -11), 0); for (float t = 0; t < 90 && (t < 8 || worldOut > 3); t += Time.unscaledDeltaTime) yield return null; yield return Resources.UnloadUnusedAssets(); yield return null; Note("home again: " + PerfLog.UsedGb.ToString("0.000") + " GB, out " + worldOut);
            Application.logMessageReceived -= hook; Note("done");
        }
    }
}

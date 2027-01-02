using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Riding a train abroad. Two trains run the line (EuroRail.cs) by one clock, whether you're there or not: they stand
    /// in the station with their doors open, leave on the second, and you walk on, sit down at a window, order at the bar
    /// and step off at the other end. While you're aboard your feet belong to the train (Town.RailStep) and you're carried
    /// along with it. The clock runs as long as the real trip takes.
    public partial class Life
    {
        class EuroCar { public Transform T; public int Kind; public readonly List<(Transform t, int e, int side)> Doors = new List<(Transform, int, int)>(); public readonly List<Text> Signs = new List<Text>(); }
        class EuroFolk { public Avatar A; public int Train, Car, Seat; public bool Bar; public string Say; }
        class EuroBoard { public int Stop; public Transform T; public readonly List<Text> Rows = new List<Text>(); public readonly string[] Was = new string[4], Is = new string[4]; public readonly float[] At = new float[4]; }

        /// What belongs to one country's stations: the gates in its yards and the departure boards.
        class EuroWorks { public Transform Root; public IEnumerator Steps; public readonly List<Transform> Gates = new List<Transform>(); public readonly List<EuroBoard> Boards = new List<EuroBoard>(); }

        EuroWorks euroStand; string euroFrom = ""; EuroRail euroLine; Transform euroRoot; IEnumerator euroSteps; readonly EuroCar[,] euroCars = new EuroCar[2, EuroRail.Cars]; readonly EuroRail.Doing[] euroDo = new EuroRail.Doing[2]; readonly float[] euroOpen = new float[2];
        List<Transform> euroGates => euroStand != null ? euroStand.Gates : euroNoGates; List<EuroBoard> euroBoards => euroStand != null ? euroStand.Boards : euroNoBoards; readonly List<Transform> euroNoGates = new List<Transform>(); readonly List<EuroBoard> euroNoBoards = new List<EuroBoard>(); readonly List<EuroFolk> euroFolk = new List<EuroFolk>(); readonly HashSet<Mesh> euroMeshes = new HashSet<Mesh>();
        AudioSource euroRoll, euroBell; Light euroLight; float euroTime = 8, euroChat, euroServed, euroBoardAt, euroFolkAt, euroBarAt; int euroTrain = -1, euroCar, euroSeat = -1, euroSaid = -1; Vector3 euroLocal, euroLast; string euroSign = "";

        bool EuroReady => euroRoot != null && euroSteps == null && euroStand != null && euroStand.Steps == null;
        /// On the train, on your feet or in a seat.
        bool EuroAboard => euroTrain >= 0;

        void EuroTrainTick()
        {
            var land = Abroad.Here; var line = land != null && land.Built ? land.Line : null;
            if (line != euroLine) { if (euroTrip != null) EuroTripOff(); EuroStandDown(euroStand); euroStand = null; euroPicks.Clear(); euroTo[0] = euroTo[1] = null; if (EuroAboard) EuroOff(false); euroLine = line; } if (line == null) { if (euroRoot != null) EuroGone(); return; }
            bool bullet = Nations.Id(land.Id) == "japan", pano = Nations.Id(land.Id) == "switzerland"; bool mine = HeronMine; if (bullet != Town.Bullet || pano != Town.Panorama || mine != heronUp) { if (euroRoot != null && !EuroAboard) EuroGone(); if (euroRoot == null) { Town.Bullet = bullet; Town.Panorama = pano; heronUp = mine; } }
            if (euroRoot == null) { euroRoot = new GameObject("Trains").transform; euroRoot.SetParent(transform, false); euroRoot.position = Vector3.zero; euroSteps = EuroBuild(); }
            if (euroStand == null && !line.Open) euroStand = EuroStandUp(land, line);
            if (!EuroReady && !line.Open) { var clock = System.Diagnostics.Stopwatch.StartNew(); while (!EuroReady && clock.Elapsed.TotalMilliseconds < 3) { if (euroSteps != null) { if (!euroSteps.MoveNext()) euroSteps = null; } else if (!euroStand.Steps.MoveNext()) euroStand.Steps = null; } if (!EuroReady) return; }
            float dt = Time.deltaTime; euroTime += dt; EuroBeyondTick(line); EuroTripTick(dt); line = euroLine; if (line == null) return; if (skipFlight && euroCab != null) EuroCabOut(); if (EuroAboard && skipFlight && euroTrip == null && euroDo[euroTrain].Stop < 0) EuroSkip(line);
            EuroCabTick(line, dt); HeronTick(line, dt); TrainRunTick(dt);
            EuroMove(line, dt); if (!EuroAboard) EuroOutside(line); else EuroRide(line, dt);
            EuroGateTick(line, dt); EuroSounds(line); MateRail(dt); EuroEyes(); EuroFolkTick(line, dt); EuroOddTick(line, dt); EuroBoardTick(line); EuroButtons(line, dt); EuroCabLook(line);
        }

        /// The two trains. They stay as long as you're in countries with rails, and carry you from one to the next.
        IEnumerator EuroBuild()
        {
            var kinds = new Transform[3]; var shed = new GameObject("Shed").transform; shed.SetParent(euroRoot, false); shed.gameObject.SetActive(false);
            for (int i = 0; i < 3; i++) { kinds[i] = new GameObject("Car " + i).transform; kinds[i].SetParent(shed, false); var s = Town.EuroTrainCar(kinds[i], i, new List<Text>()); while (s.MoveNext()) yield return null; yield return null; }
            var leaf = Town.EuroTrainDoor(shed); yield return null;
            if (heronUp) { var hers = HeronBuild(shed); while (hers.MoveNext()) yield return null; }
            for (int t = 0; t < 2; t++) for (int c = 0; c < EuroRail.Cars; c++)
            {
                if (IsHeron(t)) continue; int kind = Town.TrainKind(c); var car = new EuroCar { Kind = kind, T = Instantiate(kinds[kind], euroRoot) }; car.T.name = "Train " + t + " car " + c; car.T.GetComponentsInChildren(true, car.Signs);
                foreach (int e in new[] { -1, 1 }) foreach (int x in new[] { -1, 1 }) { var d = Instantiate(leaf, car.T).transform; car.Doors.Add((d, e, x)); }
                car.T.gameObject.SetActive(false); euroCars[t, c] = car; yield return null;
            }
            foreach (var f in euroRoot.GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh != null && f.sharedMesh.name == Kit.KitMesh) euroMeshes.Add(f.sharedMesh);
            AudioSource Source(string name, string clip, float near, float reach) { var a = new GameObject(name).AddComponent<AudioSource>(); a.transform.SetParent(euroRoot, false); a.clip = clip == null ? null : AirSounds.Clip(clip); a.playOnAwake = false; a.spatialBlend = 1; a.minDistance = near; a.maxDistance = reach; a.rolloffMode = AudioRolloffMode.Linear; return a; }
            euroRoll = Source("Wheels", "train_roll", 8, 180); euroRoll.loop = true; euroBell = Source("Horn and chime", null, 14, 260);
            euroLight = new GameObject("Cabin light").AddComponent<Light>(); euroLight.transform.SetParent(euroRoot, false); euroLight.type = LightType.Point; euroLight.range = 17; euroLight.intensity = 1.5f; euroLight.color = Shapes.Hex("#FFEBCF"); euroLight.shadows = LightShadows.None; euroLight.enabled = false;
        }

        /// Gates and boards of a country's stations, a little at a time.
        EuroWorks EuroStandUp(Abroad.Land land, EuroRail line) { var t = new GameObject("Station works").transform; t.SetParent(land.Root, false); t.position = Vector3.zero; var up = new EuroWorks { Root = t }; up.Steps = EuroStandSteps(up, line); return up; }
        IEnumerator EuroStandSteps(EuroWorks up, EuroRail line)
        {
            foreach (var g in line.Gates) { var hinge = new GameObject("Rail gate").transform; hinge.SetParent(up.Root, false); hinge.SetPositionAndRotation(g.at - Quaternion.Euler(0, g.yaw, 0) * Vector3.right * 1.95f, Quaternion.Euler(0, g.yaw, 0)); Town.EuroRailGate(hinge); up.Gates.Add(hinge); } yield return null;
            for (int s = 0; s < line.Count; s++) foreach (var (at, yaw, size) in line.Stops[s].Boards) { EuroBoardUp(up, line, s, at, yaw, size); yield return null; }
        }
        static void EuroStandDown(EuroWorks up) { if (up == null || up.Root == null) return; foreach (var f in up.Root.GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh != null && f.sharedMesh.name == Kit.KitMesh) Destroy(f.sharedMesh); Destroy(up.Root.gameObject); }

        /// The country is gone, or you are.
        void EuroGone()
        {
            if (EuroAboard) EuroOff(false); euroSteps = null; heronWork = null; heronNap = -1; euroFolk.Clear(); EuroStandDown(euroStand); euroStand = null; if (euroNext != null) { euroNext.Gone(); euroNext = null; } euroFlip[0] = euroFlip[1] = false; foreach (var m in euroMeshes) if (m != null) Destroy(m); euroMeshes.Clear(); if (euroRoot != null) Destroy(euroRoot.gameObject); euroRoot = null; for (int t = 0; t < 2; t++) for (int c = 0; c < EuroRail.Cars; c++) euroCars[t, c] = null; euroSaid = -1; euroSign = "";
        }

        // ---------- Where they are ----------

        /// Puts a car on the rails with both its ends on them, so it leans into every bend and climbs with the line.
        static void EuroPlace(EuroRail line, int train, int car, float s, bool flip, out Vector3 at, out Quaternion turn)
        {
            float m = s + ((flip ? EuroRail.Cars - 1 - car : car) - (EuroRail.Cars - 1) / 2f) * EuroRail.CarLength; var a = line.At(train, m - 9.25f); var b = line.At(train, m + 9.25f); at = (a + b) / 2; turn = Quaternion.LookRotation(b - a); if (Town.TrainTurned(car) != flip) turn *= Quaternion.Euler(0, 180, 0);
        }

        /// Which side of a car (as you see it from inside, looking ahead in it) has the platform at this stop.
        int EuroSide(EuroRail line, int train, int car, int stop) => line.Stops[stop].Side[train] * (Town.TrainTurned(car) != euroFlip[train] ? -1 : 1);

        void EuroMove(EuroRail line, float dt)
        {
            var me = InCar ? MePos : You.transform.position; var car = EuroAboard ? euroCars[euroTrain, euroCar].T : null; bool lost = false; float yawWas = 0;
            if (car != null)
            {
                // Where your own steps took you inside it since the last frame.
                if ((me - euroLast).sqrMagnitude > 16) lost = euroTrip == null;
                else if (euroSeat < 0) { if (EuroFind(euroTrain, me, out int c, out var q)) { euroCar = c; euroLocal = q; car = euroCars[euroTrain, c].T; } }
                yawWas = car.eulerAngles.y;
            }
            if (lost) { EuroOff(false); car = null; }
            var wasAt = car != null ? car.position : Vector3.zero; var wasTurn = car != null ? car.rotation : Quaternion.identity;
            for (int t = 0; t < 2; t++)
            {
                var now = euroDo[t] = EuroNow(line, t); if (now.Stop >= 0) euroTo[t] = EuroCityFor(line, now.Stop, EuroTurn(line, t, now.Stop)); bool open = now.Stop >= 0 && now.Left > 3.2f && now.Left < EuroRail.Dwell - 1.2f;
                float was = euroOpen[t]; euroOpen[t] = Mathf.MoveTowards(was, open ? 1 : 0, dt / 1.6f);
                for (int c = 0; c < EuroRail.Cars; c++)
                {
                    var k = euroCars[t, c]; EuroPlace(line, t, c, now.S, euroFlip[t], out var at, out var turn); bool near = !now.Gone && (at - me).sqrMagnitude < 560 * 560 || EuroAboard && t == euroTrain; if (k.T.gameObject.activeSelf != near) k.T.gameObject.SetActive(near); k.T.SetPositionAndRotation(at, turn); if (!near) continue;
                    int side = now.Stop >= 0 ? EuroSide(line, t, c, now.Stop) : 0; float o = Mathf.SmoothStep(0, 1, euroOpen[t]);
                    foreach (var (d, e, x) in k.Doors) { float f = x == side ? o : 0; d.localPosition = new Vector3(x * (1.455f + 0.07f * Mathf.Clamp01(f * 6)), EuroRail.FloorY, e * (Town.TrainDoorZ - 1.32f * f)); }
                }
            }
            if (car == null) { euroLight.enabled = false; return; }
            if (euroSeat < 0 && euroOpen[euroTrain] < 0.5f) euroLocal.x = Mathf.Clamp(euroLocal.x, -1.2f, 1.2f);      // the doors close behind you
            euroLocal.y = euroSeat >= 0 ? euroLocal.y : EuroRail.FloorY; var to = car.TransformPoint(euroLocal); float turned = Mathf.DeltaAngle(yawWas, car.eulerAngles.y); var from = You.transform.position;
            You.CarryAlong(p => { var q = Quaternion.Inverse(wasTurn) * (p - wasAt); q.y = 0; var w = car.TransformPoint(q); w.y = 0; return w; });
            You.transform.position = euroLast = to; You.transform.rotation = Quaternion.Euler(0, You.transform.eulerAngles.y + turned, 0); Rig.CarryBy(to - from, turned, to); Abroad.Feet = to.y;
            euroLight.enabled = true; bool hers = IsHeron(euroTrain); euroLight.range = hers ? 24 : 17; euroLight.intensity = hers ? 3.2f : 1.5f; euroLight.transform.position = car.TransformPoint(new Vector3(0.3f, 2.7f, Mathf.Clamp(euroLocal.z, -8, 8)));
        }

        /// Which car of a train a spot in the world is in, and where inside it.
        bool EuroFind(int train, Vector3 p, out int car, out Vector3 local)
        {
            car = -1; local = default; float best = 99;
            for (int c = 0; c < EuroRail.Cars; c++) { var q = euroCars[train, c].T.InverseTransformPoint(p); float z = Mathf.Abs(q.z); if (z > Town.TrainHalf + 0.05f || Mathf.Abs(q.x) > 2.6f || z >= best) continue; best = z; car = c; local = q; }
            return car >= 0;
        }

        /// A side door that's open right where q is.
        bool EuroDoorway(int train, int car, Vector3 q, float slack)
        {
            int stop = euroDo[train].Stop; if (stop < 0 || euroOpen[train] < 0.55f) return false; int side = EuroSide(euroLine, train, car, stop);
            return Mathf.Abs(Mathf.Abs(q.z) - Town.TrainDoorZ) < Town.TrainDoorHalf - slack && q.x * side > 0.5f;
        }

        /// Your feet, while you're aboard: the aisle, the ends, from car to car, and out where a door stands open.
        bool EuroStep(Vector3 from, Vector3 to)
        {
            if (!EuroAboard || !EuroFind(euroTrain, to, out int car, out var q)) return false; float z = Mathf.Abs(q.z), x = Mathf.Abs(q.x); int kind = euroCars[euroTrain, car].Kind;
            if (EuroDoorway(euroTrain, car, q, 0.18f)) return true; if (x > 1.24f) return false; bool cab = Town.TrainCab(kind) && q.z > 0;
            if (z > 12.9f) return !cab && x < 0.42f; if (cab && z > 12.75f) return false;
            foreach (var r in Town.TrainPlans[kind].In) if (q.x > r.xMin - 0.08f && q.x < r.xMax + 0.08f && q.z > r.yMin - 0.08f && q.z < r.yMax + 0.08f) return false;
            return true;
        }

        // ---------- On and off ----------

        /// On the platform: you walk in where a door stands open; everywhere else a train is as solid as it looks.
        void EuroOutside(EuroRail line)
        {
            if (Inside || flying) return; bool wheels = InCar && MyCar != null; var me = wheels ? MyCar.transform.position : You.transform.position; float half = wheels ? 2.5f : 1.72f;
            for (int t = 0; t < 2; t++) for (int c = 0; c < EuroRail.Cars; c++)
            {
                var k = euroCars[t, c]; if (!k.T.gameObject.activeSelf || (k.T.position - me).sqrMagnitude > 24 * 24) continue; var p = me; float ground = Abroad.H(me.x, me.z); if (k.T.position.y - ground > 3.2f) continue;      // it's up on the viaduct
                var q = k.T.InverseTransformPoint(new Vector3(p.x, k.T.position.y, p.z)); float ahead = Town.TrainCab(k.Kind) && q.z > 0 ? 17.6f : Town.TrainHalf; if (Mathf.Abs(q.z) > ahead || Mathf.Abs(q.x) > half) continue;
                if (!wheels && EuroDoorway(t, c, q, 0.02f)) { if (Mathf.Abs(q.x) < 1.42f) EuroOn(t, c, q); return; }
                q.x = (q.x < 0 ? -1 : 1) * (half + 0.02f); var w = k.T.TransformPoint(q); w.y = wheels ? me.y : 0;
                if (wheels) MyCar.transform.position = w; else { if (euroDo[t].V > 4) { Hurt(24, me); Haptics.Hit(0.8f); } You.transform.position = w; } return;
            }
        }

        void EuroOn(int train, int car, Vector3 q)
        {
            euroTrain = train; euroCar = car; euroSeat = -1; q.y = EuroRail.FloorY; euroLocal = q; euroLast = You.transform.position = euroCars[train, car].T.TransformPoint(q); Town.RailAboard = true; Town.RailStep = EuroStep; Sfx("impactMetal_light_001", 0.25f); Haptics.Hit(0.2f);
            CameraRig.Cabin = EuroCabin; skipFlight = false; euroChat = Time.time + 2; var d = euroDo[train]; if (d.Stop >= 0) Hud.Say(EuroHeading(euroLine, train) + " in " + Mathf.CeilToInt(d.Left) + " s", Hud.Mint, 2.6f);
        }

        /// Off it: onto the platform where you stand, or (put: false) somebody else has already moved you.
        void EuroOff(bool put = true)
        {
            if (euroCab != null) EuroCabOut(); if (dateRide != null) DateOffTrain(); bool sat = euroSeat >= 0; euroTrain = -1; euroSeat = -1; Town.RailAboard = false; Town.RailStep = null; CameraRig.Cabin = null; heronNap = -1; if (sat) { You.Mover = null; You.Look.Body.localRotation = Quaternion.identity; You.ResetAll(); } euroSaid = -1; Abroad.Sight = Abroad.ShowRadius; if (flightUi != null && flightUi.gameObject.activeSelf && !flying) ShowFlightUi(false, ""); skipFlight = false; euroSign = "";
            if (put) { var p = You.transform.position; Abroad.Feet = Abroad.H(p.x, p.z); p.y = 0; You.transform.position = p; }
        }

        /// Behind your shoulder the camera stays inside the car.
        Vector3 EuroCabin(Vector3 look, Vector3 cam)
        {
            if (!EuroAboard) return cam; var t = euroCars[euroTrain, euroCar].T; var q = t.InverseTransformPoint(cam); q.x = Mathf.Clamp(q.x, -1.2f, 1.2f); q.y = Mathf.Clamp(q.y, EuroRail.FloorY + 0.3f, 2.8f); return t.TransformPoint(q);
        }

        // ---------- The ride ----------

        void EuroRide(EuroRail line, float dt)
        {
            var d = euroDo[euroTrain]; if (euroSeat < 0 && Mathf.Abs(euroLocal.x) > 1.5f && EuroDoorway(euroTrain, euroCar, euroLocal, 0)) { EuroOff(); return; }
            if (euroSeat >= 0 && Hud.Stick != null && Hud.Stick.Value.sqrMagnitude > 0.12f) EuroStand();
            int leg = d.Stop >= 0 ? -1 : 1; string to = euroTrip != null ? euroTrip.To : EuroHeading(line, euroTrain);
            if (d.Stop >= 0) euroFrom = line.Stops[d.Stop].City;
            if (leg != euroSaid)
            {
                if (leg >= 0)
                {
                    var hop = EuroNet.Between(euroFrom, to); int fare = hop != null ? hop.Fare : line.Fare; euroLeft = hop != null ? hop.Minutes : line.RealMinutes;
                    if (IsHeron(euroTrain)) HeronLeaves(); else if (Knows(hop != null ? EuroNet.Of(to)?.Land ?? "" : Save.abroad)) Hud.Say("The conductor nods. You know somebody.", Hud.Gold, 3.4f); else if (CanBuy(Save, fare)) Spend(fare, "Train to " + to); else Hud.Say("The conductor looks at your empty wallet and walks on.", Hud.Gold, 3.4f); skipFlight = false; Abroad.Sight = 560;
                }
                else if (euroSaid >= 0) { Abroad.Sight = Abroad.ShowRadius; ShowFlightUi(false, ""); euroSign = ""; if (d.Stop >= 0) { Hud.Say(line.Stops[d.Stop].Name, Hud.Gold, 4); EuroStamp(line.Stops[d.Stop].City); if (IsHeron(euroTrain)) HeronArrives(line.Stops[d.Stop].City); } }
                euroSaid = leg;
            }
            if (leg < 0) return;
            if (euroTrip == null) euroLeft = Mathf.Max(0, euroLeft - EuroSpend(dt, EuroBeyond(line, euroTrain) ? EuroToVeil(line, d) + Mathf.Clamp(euroLeft / 3, 35, 150) + 22 : d.Left));
            if (flightUi != null) flightUi.localScale = Hud.Dial != null ? Vector3.zero : Vector3.one;      // the wheel's top slice needs the room
            int left = Mathf.Max(1, Mathf.CeilToInt(euroLeft)); string text = euroTrip != null && euroTrip.Skip ? "Next stop   ·   " + to : to + "   ·   " + (left >= 60 ? left / 60 + " h " : "") + (left % 60) + " min   ·   " + Mathf.RoundToInt(d.V * 4.2f) + " km/h"; text = EuroCabText() ?? text; if (text != euroSign) { euroSign = text; ShowFlightUi(true, text); }
        }

        void EuroStamp(string city) { EuroTubeTick(city); TrainPayDay(city); DateArrives(city); Haptics.Hit(0.2f); Save.Write(); }

        /// Straight to the platform at the other end; the clock goes on by what was left of the trip.
        void EuroSkip(EuroRail line)
        {
            skipFlight = false; float left = euroDo[euroTrain].Left; AddMinutes(euroLeft); euroLeft = 0; euroTime += left + 0.05f; EuroMove(line, 0); Abroad.Stream(You.transform.position, true); Rig.Snap();
        }

        void EuroSit(int seat)
        {
            var s = Town.TrainPlans[euroCars[euroTrain, euroCar].Kind].Seats[seat]; You.ResetAll(); euroSeat = seat; euroLocal = s.At + Vector3.up * Sim.SitLift; You.Mover = RailHold; You.Sitting = true; You.Look.Freeze("sitdown"); var t = euroCars[euroTrain, euroCar].T; You.transform.SetPositionAndRotation(t.TransformPoint(euroLocal), Quaternion.Euler(0, t.eulerAngles.y + s.Yaw, 0)); euroLast = You.transform.position; Sfx("cloth1", 0.4f); euroChat = Mathf.Max(euroChat, Time.time + 1.5f);
        }

        void EuroStand() { heronNap = -1; You.Mover = null; You.Look.Body.localRotation = Quaternion.identity; You.ResetAll(); euroSeat = -1; euroLocal = new Vector3(Town.TrainAisle, EuroRail.FloorY, euroLocal.z); euroLast = You.transform.position = euroCars[euroTrain, euroCar].T.TransformPoint(euroLocal); You.Look.Play("idle"); }

        // ---------- Who else is on it ----------

        static readonly (int car, int seat)[] EuroSeats = { (1, 3), (1, 10), (1, 15), (1, 28), (3, 6), (3, 19), (3, 34), (0, 9), (4, 14), (2, 4), (2, 17) };
        static readonly string[] EuroSmall =
        {
            "Sit on the left side. You'll see the lagoon first.", "My nonna says the train is the only honest way to arrive in Venice.", "I do this every Friday. I still look out of the window.", "Three hours. In a car it's five, and you'd miss the coffee.", "Is this seat taken? No? Then I'm keeping it.",
            "You dress like someone who tips well.", "In Venice, never eat where the menu has pictures.", "The man in the bar car knows everybody from here to the border.", "Rome is for lunch. Venice is for getting lost.", "They clean these trains twice a day. Romans, eh?", "If anyone asks, I was asleep the whole way.", "My brother drives one of these. He says the hills are the best part.",
        };

        static readonly string[] EuroSmallAny =
        {
            "I do this every Friday. I still look out of the window.", "Is this seat taken? No? Then I'm keeping it.", "You dress like someone who tips well.", "In {city}, never eat where the menu has pictures.", "The one in the bar car knows everybody from here to the border.", "If anyone asks, I was asleep the whole way.",
            "My brother drives one of these. He says the hills are the best part.", "By plane you'd still be taking your shoes off.", "First time in {city}? Walk everywhere. Then walk home another way.", "I left {city} with one suitcase. I'm coming back with the same one.", "They clean these trains twice a day. I've seen why.", "My daughter's meeting me in {city}. She's bringing the dog. I'm mostly here for the dog.",
        };

        void EuroFolkTick(EuroRail line, float dt)
        {
            int want = EuroAboard ? euroTrain : -1; var me = You.transform.position; if (want < 0 && !InCar) for (int t = 0; t < 2; t++) if (euroDo[t].Stop >= 0 && (euroCars[t, 2].T.position - me).sqrMagnitude < 95 * 95) want = t;
            if (euroFolk.Count > 0 && (want < 0 && euroFolk[0].A != null && (euroFolk[0].A.transform.position - me).sqrMagnitude > 260 * 260 || want >= 0 && euroFolk[0].Train != want)) { foreach (var f in euroFolk) if (f.A != null) Destroy(f.A.gameObject); euroFolk.Clear(); return; }
            if (want < 0 || euroFolk.Count > EuroSeatsOf(want).Count || (euroFolkAt -= dt) > 0) return; euroFolkAt = 0.12f; int n = euroFolk.Count; string[] models = { "Casual2_Female", "Suit_Male", "Casual3_Female", "Casual_Male", "OldClassy_Female", "Suit_Female", "Casual2_Male", "Casual_Bald" };
            if (n == 0) { var b = Avatar.Spawn(euroCars[want, 2].T, "Casual_Male", 2, 1, 4, 3, "Barista"); b.transform.localPosition = new Vector3(-0.87f, EuroRail.FloorY, -0.4f); b.transform.localRotation = Quaternion.Euler(0, 90, 0); b.Play("idle", false, true); euroFolk.Add(new EuroFolk { A = b, Train = want, Car = 2, Seat = -1, Bar = true }); return; }
            var (car, seat) = euroSeatsNow[n - 1]; if (IsHeron(want)) models = HeronFolk; var s = Town.TrainPlans[euroCars[want, car].Kind].Seats[seat]; bool cast = MidnightDue || MidnightOn; var who = Avatar.Spawn(euroCars[want, car].T, cast ? MidnightCast[(n - 1) % MidnightCast.Length].model : models[(n * 3 + want) % models.Length], 1 + n % 4, (n * 5 + want) % 6, n * 3 % 8, n % 5, cast ? MidnightCast[(n - 1) % MidnightCast.Length].name : "Passenger"); who.transform.localPosition = s.At + Vector3.up * Sim.SitLift; who.transform.localRotation = Quaternion.Euler(0, s.Yaw, 0); who.Freeze("sitdown"); euroFolk.Add(new EuroFolk { A = who, Train = want, Car = car, Seat = seat, Say = cast ? MidnightCast[(n - 1) % MidnightCast.Length].line : null });
        }

        void EuroButtons(EuroRail line, float dt)
        {
            if (ScoreOn || InCar || Hud.Busy) return; var me = You.transform.position;
            if (!EuroAboard)
            {
                // Under a departures board: where the next train leaves from.
                foreach (var b in euroBoards)
                {
                    if (b.T == null || Flat(b.T.position - me).sqrMagnitude > 11 * 11 || Vector3.Dot(b.T.forward, Flat(me - b.T.position)) < 0.2f) continue; int stop = b.Stop, t = line.LeavesIn(0, stop, euroTime) < line.LeavesIn(1, stop, euroTime) ? 0 : 1; if (line.LeavesIn(t, stop, euroTime) < 9) t = 1 - t; var to = line.Stops[stop].Places[t]; if (waypoint.HasValue && Flat(waypoint.Value - to).sqrMagnitude < 4 || Flat(me - to).sqrMagnitude < 64) return;
                    JobButton("locomotive", () => { SetWaypoint(to, EuroCityFor(line, stop, EuroTurn(line, t, stop)) + ", track " + (t + 1)); Sfx("click_001", 0.4f); }, 0, Hud.Gold); return;
                }
                return;
            }
            var car = euroCars[euroTrain, euroCar]; EuroFolk near = null; float best = 2.1f * 2.1f; foreach (var f in euroFolk) { if (f.A == null || f.Train != euroTrain || f.Bar) continue; float d = (f.A.transform.position - me).sqrMagnitude; if (d < best) { best = d; near = f; } }
            if (euroCab != null) { if (!euroCab.Easing) JobButton("man-standing", EuroCabOut, 0); return; }
            if (EuroAtCab(line)) { JobButton("locomotive", EuroCabIn, 0, Hud.Gold); return; }
            if (TrainJobButton()) return; if (DateButton()) return; if (EuroOddButton()) return; if (HeronButton(line)) return;
            if (Town.TrainBar(car.Kind) && euroSeat < 0 && Mathf.Abs(euroLocal.z) < 3.5f && euroLocal.x < 0.75f)
            {
                if (Time.time < euroBarAt) return; bool hungry = Save.needs[(int)Need.Hunger] < 70; int cost = hungry ? 7 : 3;
                JobButton(hungry ? "sandwich" : "hot-beverage", () =>
                {
                    if (!CanBuy(Save, cost)) { Hud.Say("You need $" + cost, Hud.Coral, 2); return; } Spend(cost, "Bar car"); euroBarAt = Time.time + 7; int need = (int)(hungry ? Need.Hunger : Need.Energy); Save.needs[need] = Mathf.Min(100, Save.needs[need] + (hungry ? 28 : 14)); Sfx("cloth1", 0.3f); if (You.Hands != null) You.Hands.Set(PocketPet.Gesture.Kind.Sip);
                    var b = euroFolk.Find(f => f.Bar); if (b != null) { bool rome = Nation(EuroLandAhead()) == "italy"; NpcLine(b.A, hungry ? rome ? "Prosciutto e mozzarella. Mind the bends." : "Toasted, both sides. Mind the bends." : rome ? "Un caffè. Drink it standing, like a Roman." : "Careful, it's hot. And we lean to the left in a minute.", 3); }
                }, 0, Hud.Mint); return;
            }
            if (euroBarAt > 0 && Time.time > euroBarAt - 3) { euroBarAt = 0; if (You.Hands != null) You.Hands.Set(PocketPet.Gesture.Kind.None); }
            if (near != null && Time.time > euroChat)
            {
                JobButton("speech-balloon", () => { euroChat = Time.time + 9; near.A.LookAt = You.Head; Save.needs[(int)Need.Social] = Mathf.Min(100, Save.needs[(int)Need.Social] + 6); var lines = IsHeron(euroTrain) ? HeronSmall : Nation(EuroLandAhead()) == "italy" ? EuroSmall : EuroSmallAny; NpcLine(near.A, near.Say ?? lines[(near.Seat * 7 + euroServedNext()) % lines.Length].Replace("{city}", euroTrip != null ? euroTrip.To : EuroHeading(line, euroTrain)), 4); }, 0, Hud.Mint); return;
            }
            if (euroSeat >= 0) { JobButton("man-standing", EuroStand, 0); return; }
            int seat = EuroFreeSeat(car); if (seat >= 0) JobButton("chair", () => { int now = EuroAboard ? EuroFreeSeat(euroCars[euroTrain, euroCar]) : -1; if (now >= 0) EuroSit(now); }, 0, Hud.Mint);
        }
        /// Whoever's looking at you aboard keeps looking at your eyes, at any speed: a spot in the world is a kilometer behind a moment later.
        void EuroEyes()
        {
            if (!EuroAboard) return; var eye = CameraRig.ThirdPerson ? You.transform.position + Vector3.up * (euroSeat >= 0 ? 0.8f : 1.62f) : Rig.Cam.transform.position; if ((eye - You.transform.position).sqrMagnitude > 9) eye = You.transform.position + Vector3.up * (euroSeat >= 0 ? 0.8f : 1.62f);
            void At(Avatar a) { if (a != null && a.LookAt.HasValue) a.LookAt = eye; } foreach (var f in euroFolk) At(f.A); if (euroOdd != null) { At(euroOdd.A); At(euroOdd.Coat); } At(borderCop); At(conductor); if (dateRide != null && dateRide.Sat && TripLove is Townie t && t.Made) { t.Look.LookAt = eye; }
        }

        int euroTalks; int euroServedNext() => euroTalks++;

        /// The nearest seat to you that nobody has, window seats first.
        int EuroFreeSeat(EuroCar car)
        {
            if (car.Kind == 4 && euroLocal.x > -0.12f) return -1; /* from the corridor the beds are behind a wall */ var seats = Town.TrainPlans[car.Kind].Seats; int at = -1; float best = 1.5f * 1.5f; for (int i = 0; i < seats.Count; i++) { var d = seats[i].At - euroLocal; d.y = 0; float far = d.sqrMagnitude - (Mathf.Abs(seats[i].At.x) > 1 ? 0.75f : 0); if (d.sqrMagnitude > 1.7f * 1.7f || far >= best || euroFolk.Exists(f => f.Train == euroTrain && f.Car == euroCar && f.Seat == i) || euroOdd != null && euroOdd.Car == euroCar && euroOdd.Seat == i) continue; best = far; at = i; } return at;
        }

        // ---------- Gates, sounds, boards ----------

        void EuroGateTick(EuroRail line, float dt)
        {
            for (int i = 0; i < euroGates.Count; i++)
            {
                var g = line.Gates[i]; var d = euroDo[g.track]; float off = Mathf.Abs(d.S - g.s); bool open = !d.Gone && off < EuroRail.TrainLength / 2 + 8 || d.Stop >= 0 && d.Left < 5 && off < 330 || d.Way != 0 && (g.s - d.S) * d.Way > 0 && off < 420;
                var turn = Quaternion.Euler(0, g.yaw + (open ? -96 : 0), 0); if (euroGates[i].rotation != turn) euroGates[i].rotation = Quaternion.RotateTowards(euroGates[i].rotation, turn, dt * 55);
            }
        }

        readonly int[] euroRang = { -9, -9 };
        void EuroSounds(EuroRail line)
        {
            var me = InCar ? MePos : You.transform.position; int t = EuroAboard ? euroTrain : 0; float best = 1e9f; Vector3 at = me;
            for (int k = 0; k < 2; k++)
            {
                if (EuroAboard && k != euroTrain) continue; for (int c = 0; c < EuroRail.Cars; c++) { var q = euroCars[k, c].T.InverseTransformPoint(me); q.z = Mathf.Clamp(q.z, -13, 13); q.x = 0; q.y = 1; var p = euroCars[k, c].T.TransformPoint(q); float d = (p - me).sqrMagnitude; if (d < best) { best = d; at = p; t = k; } }
            }
            float v = Mathf.Clamp01(euroDo[t].V / 60); euroRoll.transform.position = at; euroRoll.spatialBlend = EuroAboard ? 0 : 1; euroRoll.volume = (EuroAboard ? 0.24f : 0.9f) * Mathf.Sqrt(v); euroRoll.pitch = 0.75f + 0.6f * v; bool on = v > 0.01f && best < 190 * 190; if (on != euroRoll.isPlaying) { if (on) euroRoll.Play(); else euroRoll.Stop(); }
            for (int k = 0; k < 2; k++)
            {
                var d = euroDo[k]; int now = d.Stop >= 0 ? d.Left < 4.6f ? 1 : 0 : 2; if (now == euroRang[k]) continue; int was = euroRang[k]; euroRang[k] = now; if (was == -9) continue; var p = euroCars[k, d.Way < 0 != euroFlip[k] ? 0 : 4].T.position; if (EuroAboard ? k != euroTrain : (euroCars[k, 2].T.position - me).sqrMagnitude > 170 * 170) continue;
                euroBell.transform.position = EuroAboard ? me : Vector3.MoveTowards(euroCars[k, 2].T.position, me, 60); var clip = AirSounds.Clip(now == 2 ? "train_toot" : "chime"); if (now == 2) euroBell.transform.position = p; if (clip != null) euroBell.PlayOneShot(clip, now == 2 ? 0.7f : 0.45f);
            }
        }

        /// A black board with four rows of flaps: when, where to, which track and how long you've got.
        void EuroBoardUp(EuroWorks up, EuroRail line, int stop, Vector3 at, float yaw, float size)
        {
            var g = new GameObject("Departures").transform; g.SetParent(up.Root, false); g.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); g.localScale = Vector3.one * size; const float w = 13, h = 4.2f;
            Shapes.RoundedBox(g, new Vector3(0, 0, -0.1f), new Vector3(w + 0.5f, h + 0.5f, 0.3f), Shapes.Mat(Shapes.Hex("#15181D"), 0.6f), "Case", false, 0.1f); var b = new EuroBoard { Stop = stop, T = g }; var cgo = new GameObject("Text", typeof(RectTransform)); cgo.transform.SetParent(g, false); var canvas = cgo.AddComponent<Canvas>(); canvas.renderMode = RenderMode.WorldSpace; var rt = (RectTransform)cgo.transform; rt.sizeDelta = new Vector2(w * 60, h * 60); rt.localScale = Vector3.one / 60; rt.localPosition = new Vector3(0, 0, 0.16f); rt.localRotation = Quaternion.Euler(0, 180, 0); float row = h * 60 / 5;
            Text Cell(Transform on, string text, float x, float wide, Color c, int px) { var t = Ui.Label("Cell", on, text, px, c, true, TextAnchor.MiddleLeft); Ui.Place(t.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, 0), new Vector2(wide, row)); t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow; return t; }
            Cell(rt, line.Stops[stop].Sign, 24, 500, Shapes.Hex("#F2C230"), 34);
            for (int i = 0; i < 4; i++) { var strip = Ui.Panel("Row", rt, i % 2 == 0 ? Shapes.Hex("#1C2026") : Shapes.Hex("#171A20")); strip.sprite = null; Ui.Place(strip.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(10, -row * (i + 1)), new Vector2(w * 60 - 20, row - 4)); var t = Cell(strip.transform, "", 14, w * 60 - 40, Shapes.Hex("#FFB347"), 36); t.font = HallMoves.Mono ?? t.font; b.Rows.Add(t); b.Was[i] = b.Is[i] = ""; }
            up.Boards.Add(b);
        }

        static string EuroSignOf(string city) => EuroNet.Of(city)?.Sign ?? city.ToUpper();

        /// What a platform is called on the departures boards of the country you are standing in.
        static string EuroTrackWord() => Nations.Id(Abroad.Here?.Id ?? "") switch { "italy" => " BIN ", "france" => " VOIE ", "sweden" => " SPÅR ", "denmark" => " SPOR ", _ => " PLAT " };

        void EuroBoardTick(EuroRail line)
        {
            bool turn = (euroBoardAt -= Time.deltaTime) <= 0; if (turn) euroBoardAt = 0.25f; var me = InCar ? MePos : You.transform.position;
            foreach (var b in euroBoards)
            {
                bool near = (b.T.position - me).sqrMagnitude < 90 * 90; if (b.T.gameObject.activeSelf != near) b.T.gameObject.SetActive(near); if (!near) continue;
                if (turn)
                {
                    float a = line.LeavesIn(0, b.Stop, euroTime), c = line.LeavesIn(1, b.Stop, euroTime); int first = a < c ? 0 : 1;
                    for (int i = 0; i < 4; i++)
                    {
                        int t = (first + i) % 2; float left = (t == 0 ? a : c) + i / 2 * line.Round; int m = Mathf.FloorToInt(Mathf.Repeat(Save.minute + left / 30, 1440)), s = Mathf.CeilToInt(left); bool here = euroDo[t].Stop == b.Stop && i == 0; string text = (m / 60).ToString("00") + ":" + (m % 60).ToString("00") + "  " + EuroSignOf(EuroCityFor(line, b.Stop, EuroTurn(line, t, b.Stop) + i / 2 * 2)).PadRight(17) + EuroTrackWord() + (t + 1) + (i == 0 ? "  " + s / 60 + ":" + (s % 60).ToString("00") : "");
                        if (text == b.Is[i]) continue; bool small = b.Is[i].Length == text.Length && string.CompareOrdinal(b.Is[i], 0, text, 0, 26) == 0; b.Was[i] = small ? text : b.Is[i]; b.Is[i] = text; b.At[i] = small ? -9 : Time.time; if (small) b.Rows[i].text = text; b.Rows[i].color = here && s < 12 ? Shapes.Hex("#FF6B4A") : Shapes.Hex("#FFB347");
                    }
                }
                for (int i = 0; i < 4; i++) { float t = Time.time - b.At[i]; if (b.At[i] < 0 || t > 2) continue; b.Rows[i].text = t > 1.5f ? b.Is[i] : HallMoves.Ripple(b.Was[i], b.Is[i], t); }
            }
            if (!turn) return;
            // The signs inside the cars.
            for (int t = 0; t < 2; t++) { if (!euroCars[t, 2].T.gameObject.activeSelf) continue; string text = EuroSignOf(euroTrip != null && t == euroTrain ? euroTrip.To : EuroHeading(line, t)); for (int c = 0; c < EuroRail.Cars; c++) foreach (var s in euroCars[t, c].Signs) if (s.text != text) s.text = text; }
        }
    }
}

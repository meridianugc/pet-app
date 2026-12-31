using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// What moves in London: the great clock's hands, the wall of light at the circus, the Shard's lift, the wheel you can
    /// ride, and the black cabs. At the green hut by the river you can take one out yourself: pick people up, bring them
    /// where they want to go, and learn the city until you've got the Knowledge. The football club is in LifeFootball.cs.
    public partial class Life
    {
        TowerLift shardLift; Transform londonHands; readonly List<Transform> clockHour = new List<Transform>(), clockMinute = new List<Transform>(); readonly List<GameObject[]> londonAds = new List<GameObject[]>(); int londonAd = -1, bigBenHour = -1;

        void WireLondon(Abroad.Land land)
        {
            var t = SpotThing(land.Root, "cabhut", "Cabmen's shelter", London.CabHut, new Vector3(2, 2.4f, 1.2f));
            t.Add(new Act { Name = "Take a cab out", Minutes = 1, Line = "Where to, guv?", Blocked = s => CabOn ? "You've got one out already" : null, OnDone = l => l.CabGo() });
            t.Add(new Act { Name = "Bacon roll and a mug of tea · $6", Minutes = 15, Cost = 6, Main = Need.Hunger, Gain = 34, Also = new[] { (Need.Energy, 14f) }, Pose = Pose.Stand, Line = "Brown sauce, please.", Done = "The drivers told you three shortcuts. Two of them were real." });
            WireAlbion(land);
        }

        void LondonTick()
        {
            var land = Abroad.Here; bool here = land != null && land.Id == "london" && land.Built && land.Root != null; if (CabOn) CabTick(here);
            if (!here) { if (shardLift != null) { Rooftops.Decks.Remove(shardLift.Floor); shardLift = null; } if (land == null || land.Id is not ("vienna" or "budapest" or "newyork" or "dubai")) EyeGone(); return; }
            if (shardLift == null || shardLift.Cab == null)
            {
                if (shardLift != null) Rooftops.Decks.Remove(shardLift.Floor); var go = new GameObject("Shard lift"); go.transform.SetParent(land.Root, false); London.LiftCab(go.transform);
                shardLift = new TowerLift { Which = 3, Cab = go.transform, Low = 0, High = London.DeckY, At = London.ShardLift, Gate = London.ShardGate, HighOn = London.View, Pace = 12 }; shardLift.Floor = Rooftops.Add(new Rect(-99999, -99999, 1, 1), -9000, 1); Place(shardLift);
            }
            if (londonHands == null) { bigBenHour = -1; londonAd = -1; londonHands = London.Hands(land.Root, clockHour, clockMinute); londonAds.Clear(); for (int i = 0; i < London.Screens.Count; i++) londonAds.Add(London.Ads(land.Root, i)); }
            float dt = Time.deltaTime; if (!InCar) { LiftTick(shardLift, dt); } EyeTick(land, dt);
            float m = Save.minute % 60, h = Save.minute / 60 % 12; foreach (var t in clockMinute) t.localRotation = Quaternion.Euler(0, 0, -m * 6); foreach (var t in clockHour) t.localRotation = Quaternion.Euler(0, 0, -h * 30);
            int ad = Mathf.FloorToInt(Time.time / 6); if (ad != londonAd) { londonAd = ad; for (int i = 0; i < londonAds.Count; i++) for (int j = 0; j < londonAds[i].Length; j++) if (londonAds[i][j] != null) londonAds[i][j].SetActive(j == (ad + i * 2) % londonAds[i].Length); }
        }

        // ---------- The wheel ----------

        class EyeRide { public Transform Rim; public Transform[] Pods; public Rooftops.Deck Floor; public float Turn, V, Gone, Glide = -1, Wait; public int In = -1; public bool Out, Armed = true; public Vector3 From, To; }
        EyeRide eye; const float EyeFast = 4.2f;      // degrees a second

        /// A wheel you can ride: its hub, how far out the cabins hang, how many degrees between two, half of a cabin's floor, and who builds it.
        class EyePlace { public string Land, First, Told; public Vector3 Hub; public float R, Step, W, D0, D1; public Func<Transform, (Transform rim, Transform[] pods)> Make; }
        static readonly EyePlace[] EyePlaces =
        {
            new EyePlace { Land = "london", Hub = London.Eye, R = London.EyeR, Step = 15, W = 2.6f, D0 = -1.2f, D1 = 1.2f, First = "londoneye", Told = "Once round. Walk about in the cabin and look where you like.", Make = London.Wheel },
            new EyePlace { Land = "vienna", Hub = Vienna.Hub, R = Vienna.WheelR, Step = 24, W = 2.6f, D0 = -1.1f, D1 = 0.6f, First = "riesenrad", Told = "Once round, in a red wooden wagon from 1897. They still go up the way they did then: slowly.", Make = Vienna.Wheel },
            new EyePlace { Land = "budapest", Hub = Budapest.Hub, R = Vienna.WheelR, Step = 24, W = 2.6f, D0 = -1.1f, D1 = 0.6f, First = "budapesteye", Told = "Once round, over the roofs of Pest. The hill on the other side is Buda.", Make = r => Vienna.Wheel(r, Budapest.Hub, "#E9ECEE") },
            new EyePlace { Land = "newyork", Hub = NewYork.WheelHub, R = Vienna.WheelR, Step = 24, W = 2.6f, D0 = -1.1f, D1 = 0.6f, First = "wonderwheel", Told = "Once round, over the boardwalk. On a clear day you see the whole island.", Make = r => Vienna.Wheel(r, NewYork.WheelHub, "#C8322E") },
            new EyePlace { Land = "dubai", Hub = Dubai.EyeHub, R = Vienna.WheelR, Step = 24, W = 2.6f, D0 = -1.1f, D1 = 0.6f, First = "dubaieye", Told = "Once round, over the marina. Look for the palm when you're at the top.", Make = r => Vienna.Wheel(r, Dubai.EyeHub, "#F4F6F7") },
            new EyePlace { Land = "vegas", Hub = Vegas.WheelHub, R = Vienna.WheelR, Step = 24, W = 2.6f, D0 = -1.1f, D1 = 0.6f, First = "highwheel", Told = "Once round, over the Strip. At night you could read a newspaper up there.", Make = r => Vienna.Wheel(r, Vegas.WheelHub, "#8E2E9A") },
            new EyePlace { Land = "sydney", Hub = Sydney.WheelHub, R = Vienna.WheelR, Step = 24, W = 2.6f, D0 = -1.1f, D1 = 0.6f, First = "lunawheel", Told = "Once round, over the harbour. The bridge on one side, the opera house under it, and somebody screaming on the Wild Mouse.", Make = r => Vienna.Wheel(r, Sydney.WheelHub, "#F2C230") },
        };
        static EyePlace EyeHere => Abroad.Here != null && Abroad.Here.Id == "sydney" ? EyePlaces[6] : Abroad.Here != null && Abroad.Here.Id == "vegas" ? EyePlaces[5] : Abroad.Here != null && Abroad.Here.Id == "dubai" ? EyePlaces[4] : Abroad.Here != null && Abroad.Here.Id == "newyork" ? EyePlaces[3] : Abroad.Here != null && Abroad.Here.Id == "budapest" ? EyePlaces[2] : Abroad.Here != null && Abroad.Here.Id == "vienna" ? EyePlaces[1] : EyePlaces[0];

        void EyeGone() { if (eye == null) return; Rooftops.Decks.Remove(eye.Floor); eye = null; }

        static Vector3 EyeAt(float turn, int pod) { var w = EyeHere; float a = (turn + pod * w.Step - 90) * Mathf.Deg2Rad; return w.Hub + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * w.R; }
        /// The floor of a cabin under the point it hangs from.
        const float EyeFloor = -1.25f;
        static Vector3 EyeGate => new Vector3(EyeHere.Hub.x, 0, EyeHere.Hub.z - 5.2f);

        void EyeTick(Abroad.Land land, float dt)
        {
            if (eye == null || eye.Rim == null) { EyeGone(); eye = new EyeRide(); (eye.Rim, eye.Pods) = EyeHere.Make(land.Root); eye.Floor = Rooftops.Add(new Rect(-99999, -99999, 1, 1), -9000, 1.2f); }
            var me = You.transform.position; float near = InCar ? 999 : Flat(me - EyeGate).magnitude; bool low = me.y < 1.5f;
            // It slows and stops at a cabin when somebody wants to get on, and when you've come all the way round.
            bool want = eye.In < 0 && eye.Armed && low && near < 7 || eye.Glide >= 0 || eye.In >= 0 && eye.Gone >= 359.9f; float before = eye.Turn;
            float next = Mathf.Ceil((eye.Turn - 0.001f) / EyeHere.Step) * EyeHere.Step, left = eye.In >= 0 ? Mathf.Max(0, 360 - eye.Gone) : next - eye.Turn; bool stopping = want || eye.In >= 0 && left < 12;
            float top = stopping ? Mathf.Min(EyeFast, Mathf.Max(0.25f, Mathf.Sqrt(2 * 0.9f * left))) : EyeFast; eye.V = Mathf.MoveTowards(eye.V, top, dt * 1.6f); if (stopping) eye.V = Mathf.Min(eye.V, top); float go = eye.V * dt; if (stopping && go >= left) { go = left; eye.V = 0; } eye.Turn += go; bool still = stopping && left - go < 0.001f;
            if (eye.Turn >= 360) { eye.Turn -= 360; } eye.Rim.localRotation = Quaternion.Euler(0, 0, eye.Turn); for (int i = 0; i < eye.Pods.Length; i++) eye.Pods[i].position = EyeAt(eye.Turn, i);
            if (InCar) return;
            if (eye.Glide >= 0)
            {
                eye.Glide = Mathf.Min(1, eye.Glide + dt * 1.9f / Mathf.Max(0.5f, (eye.To - eye.From).magnitude)); var p = Vector3.Lerp(eye.From, eye.To, eye.Glide); You.InAir = true; You.transform.position = upLast = p; You.Look.Play("walk", false, true); var d = Flat(eye.To - eye.From); if (d.sqrMagnitude > 0.01f) You.transform.rotation = Quaternion.Slerp(You.transform.rotation, Quaternion.LookRotation(d), dt * 8);
                if (eye.Glide < 1) return; eye.Glide = -1; You.InAir = false; You.Look.Play("idle");
                if (!eye.Out) { eye.Gone = 0; EyeStand(); Rooftops.On = eye.Floor; Rooftops.Aloft = true; Sfx("car_door_c", 0.3f); if (Save.First(EyeHere.First)) Toast(EyeHere.Told); }
                else { eye.In = -1; eye.Armed = false; Rooftops.On = null; Rooftops.Aloft = false; eye.Floor.Area = new Rect(-99999, -99999, 1, 1); Save[Need.Fun] += 25; }
                return;
            }
            if (eye.In >= 0)
            {
                if (Rooftops.On != eye.Floor) { eye.In = -1; eye.Floor.Area = new Rect(-99999, -99999, 1, 1); return; }      // taken off it: a flight home, the hospital
                var was = EyeAt(before, eye.In); EyeStand(); var now = EyeAt(eye.Turn, eye.In); var to = me + now - was; to.y = eye.Floor.Y; You.transform.position = upLast = to; eye.Gone += go;
                if (eye.Gone >= 359.9f && still) { eye.Glide = 0; eye.Out = true; eye.From = You.transform.position; eye.To = EyeGate; eye.From.y = eye.Floor.Y; Sfx("car_door_b", 0.3f); }
                return;
            }
            if (!eye.Armed) { if (near > 3) eye.Armed = true; return; }
            if (!still || near > 1.7f || !low || !You.Moving || You.OnPath || You.Current != null || OnLadder || Leaping || You.Heading.z < 0.4f) return;
            int at = 0; float best = 1e9f; for (int i = 0; i < eye.Pods.Length; i++) if (eye.Pods[i].position.y < best) { best = eye.Pods[i].position.y; at = i; }
            if (Speed == 0) SetSpeed(1); gunOut = false; eye.In = at; eye.Glide = 0; eye.Out = false; eye.From = me; eye.To = eye.Pods[at].position + Vector3.up * (EyeFloor + 0.02f);
        }

        void EyeStand() { var c = EyeAt(eye.Turn, eye.In); eye.Floor.Y = c.y + EyeFloor + 0.02f; var w = EyeHere; eye.Floor.Area = new Rect(c.x - w.W, c.z + w.D0, w.W * 2, w.D1 - w.D0); }

        // ---------- Driving a black cab ----------

        enum CabPhase { Off, Free, ToRider, Stop, Riding, Drop }
        CabPhase cabPhase; Car cabCar, cabOld; bool cabRent; Vector3 cabFrom; Quaternion cabTurn; Avatar cabRider; string cabTo; Vector3 cabGoal; float cabT, cabKm, cabBumps, cabPar; int cabToday, cabLast = -1;
        bool CabOn => cabPhase != CabPhase.Off;
        static readonly string[] CabSays = { "Evening. {0}, please.", "{0}, and I'm terribly late.", "{0}, please. Do you know a quick way?", "Can you take me to {0}?", "{0}, mate. No rush.", "To {0}, if you'd be so kind.", "{0}! It's my first time in London." };
        static readonly string[] CabTalk = { "Is it always this gray here?", "I had that actor in the back once. No, wait, that was you.", "My gran drove a bus on this road.", "Best chips are south of the river. Fight me.", "You drive like you mean it.", "They're digging up the road again, aren't they?", "Albion are going to do it this year. I can feel it." };

        void CabGo()
        {
            if (CabOn || LapOn || Abroad.Here?.Id != "london") return; if (InCar) { ExitCar(); if (InCar) return; }
            cabOld = MyCar; cabRent = renting; cabFrom = You.transform.position; if (cabOld != null) { cabTurn = cabOld.transform.rotation; }
            var at = London.CabRank; at.y = Abroad.H(at.x, at.z); cabCar = Car.Spawn(transform, LondonCab(), at, 270); cabCar.Player = false; cabCar.Stop(); cabCar.SetUpSound(); cabCar.Fuel = 100; cabCar.Bumped += v => { if (cabPhase == CabPhase.Riding && v > 2) { cabBumps++; Toast(cabBumps == 1 ? "\"Mind the paintwork!\"" : "\"I'd like to get there in one piece.\"", true); } };
            MyCar = cabCar; renting = true; EnterCar(); MyCar.Stop(); reverseGear = false; cabPhase = CabPhase.Free; cabT = 0; cabToday = 0; if (Save.First("blackcab")) Toast("Keep left! Find your riders, then bring them where they want to go.");
        }

        List<(string name, Vector3 at, float yaw)> CabSpots() { var l = new List<(string, Vector3, float)>(); foreach (var s in Abroad.Here.Spots) if (s.name != Abroad.Here.Airport && s.name != "Cab rank" && Flat(s.at - Flat(new Vector3(Abroad.Here.Origin.x, 0, Abroad.Here.Origin.y))).magnitude < 760) l.Add(s); return l; }

        void CabCall()
        {
            var spots = CabSpots(); if (spots.Count < 3) { CabEnd(null); return; } var me = MyCar.transform.position; int from = -1; float best = 1e9f;
            for (int i = 0; i < spots.Count; i++) { float d = Flat(spots[i].at - me).magnitude; if (i == cabLast || d < 40) continue; d *= UnityEngine.Random.Range(0.6f, 1.6f); if (d < best) { best = d; from = i; } }
            if (from < 0) return; int to = from; for (int k = 0; k < 40 && (to == from || Flat(spots[to].at - spots[from].at).magnitude < 160); k++) to = UnityEngine.Random.Range(0, spots.Count); if (to == from) return;
            // Somebody they don't know yet comes up more often, so you see the whole city.
            for (int k = 0; k < 6 && Save.cabKnown.Contains(spots[to].name); k++) { int o = UnityEngine.Random.Range(0, spots.Count); if (o != from && Flat(spots[o].at - spots[from].at).magnitude > 160) to = o; }
            cabLast = to; cabTo = spots[to].name; cabGoal = spots[to].at; cabRider = Avatar.Spawn(Abroad.Here.Root, Avatar.Bodies[UnityEngine.Random.Range(0, Avatar.Bodies.Length)].model, UnityEngine.Random.Range(1, 5), UnityEngine.Random.Range(0, 6), UnityEngine.Random.Range(0, 8), UnityEngine.Random.Range(0, 5), "Rider"); cabRider.transform.SetPositionAndRotation(spots[from].at, Quaternion.Euler(0, spots[from].yaw + 180, 0)); cabRider.Play("idle");
            cabPhase = CabPhase.ToRider; cabT = 0; wayQuiet = true; SetWaypoint(spots[from].at, spots[from].name); Toast("Somebody's waving at " + spots[from].name + ".");
        }

        void CabTick(bool here)
        {
            if (!here || cabCar == null || !InCar || MyCar != cabCar) { CabEnd(here ? "You handed the cab back." : null); return; }
            float dt = Time.deltaTime; cabT += dt; var car = MyCar.transform; bool still = Mathf.Abs(MyCar.Speed) < 0.7f; float reach = wayReachCar + 5;
            switch (cabPhase)
            {
                case CabPhase.Free: if (cabT > 2.5f) { cabT = 0; CabCall(); } break;
                case CabPhase.ToRider:
                    if (cabRider == null) { cabPhase = CabPhase.Free; break; } if (Flat(cabRider.transform.position - car.position).magnitude < reach && still) { cabPhase = CabPhase.Stop; cabT = 0; ClearWaypoint(false, true); } else if (waypoint == null) { wayQuiet = true; SetWaypoint(cabRider.transform.position, "your rider"); } break;
                case CabPhase.Stop:
                {
                    if (cabRider == null) { cabPhase = CabPhase.Free; break; } if (!still) { cabRider.Play("idle"); if (Flat(cabRider.transform.position - car.position).magnitude > reach + 6) cabPhase = CabPhase.ToRider; break; }
                    var door = car.position + car.right * -1.35f - car.forward * 0.8f; if (CabWalk(door, dt) || cabT > 24) { Destroy(cabRider.gameObject); cabRider = null; Sfx("car_door_b", 0.5f); cabPhase = CabPhase.Riding; cabT = cabBumps = 0; cabKm = Flat(cabGoal - car.position).magnitude / 1000; cabPar = 25 + cabKm * 1000 / 6.5f; wayQuiet = true; SetWaypoint(cabGoal, cabTo); Toast("\"" + string.Format(CabSays[UnityEngine.Random.Range(0, CabSays.Length)], cabTo) + "\""); }
                    break;
                }
                case CabPhase.Riding:
                    if (cabT > 14 && cabT - dt <= 14 && UnityEngine.Random.value < 0.7f) Toast("\"" + CabTalk[UnityEngine.Random.Range(0, CabTalk.Length)] + "\""); if (Flat(cabGoal - car.position).magnitude < reach && still) CabPay(); else if (waypoint == null) { wayQuiet = true; SetWaypoint(cabGoal, cabTo); } break;
                case CabPhase.Drop:
                    if (cabRider == null || cabT > 9 || CabWalk(cabGoal, dt)) { if (cabRider != null) Destroy(cabRider.gameObject); cabRider = null; cabPhase = CabPhase.Free; cabT = 0; } break;
            }
        }

        /// The rider walks there. True when they've arrived.
        bool CabWalk(Vector3 to, float dt)
        {
            var t = cabRider.transform; var d = Flat(to - t.position); if (d.magnitude < 0.35f) return true; cabRider.Play("walk", false, true); var p = t.position + d.normalized * Mathf.Min(d.magnitude, 1.9f * dt); p.y = Abroad.H(p.x, p.z); t.position = p; t.rotation = Quaternion.Slerp(t.rotation, Quaternion.LookRotation(d), dt * 8); return false;
        }

        /// Every place you've brought somebody to is a place you know. Know them all, and you've got the Knowledge: better fares for good.
        void CabPay()
        {
            var car = MyCar.transform; ClearWaypoint(false, true); int all = CabSpots().Count; bool had = Save.cabKnown.Count >= all, fresh = !Save.cabKnown.Contains(cabTo); if (fresh) Save.cabKnown.Add(cabTo); bool has = Save.cabKnown.Count >= all;
            float fare = 22 + cabKm * 95; if (had) fare *= 1.5f; float quick = Mathf.Clamp01(1.4f - cabT / Mathf.Max(20, cabPar)); int tip = cabBumps > 2 ? 0 : Mathf.RoundToInt(fare * (0.1f + quick * 0.4f) * (cabBumps > 0 ? 0.5f : 1)); int pay = Mathf.RoundToInt(fare) + tip; Earn(pay, "Black cab"); GainXp(Skill.Driving, 12); GainXp(Skill.Charisma, 6); Save.cabFares++; cabToday++;
            cabRider = Avatar.Spawn(Abroad.Here.Root, Avatar.Bodies[UnityEngine.Random.Range(0, Avatar.Bodies.Length)].model, UnityEngine.Random.Range(1, 5), UnityEngine.Random.Range(0, 6), UnityEngine.Random.Range(0, 8), UnityEngine.Random.Range(0, 5), "Rider"); var p = car.position - car.right * 1.5f - car.forward * 0.8f; p.y = Abroad.H(p.x, p.z); cabRider.transform.position = p; Sfx("car_door_c", 0.5f); cabPhase = CabPhase.Drop; cabT = 0;
            if (has && !had) { Sfx("jingle_skill", 0.8f); Burst(car.position + Vector3.up * 2, Hud.Gold); Toast("You've got the Knowledge! Every street in your head, a green badge on your coat, and half as much again on every fare."); }
            else Toast("+$" + pay.ToString("N0") + (tip > 0 ? ", $" + tip + " of it a tip." : ". No tip after that ride.") + (fresh ? " The Knowledge: " + Save.cabKnown.Count + " of " + all + " places." : "")); if (!Shooting) Save.Write();
        }

        /// The dash button: hand it back when you're standing still.
        bool CabAction(out string text, out Action act) { text = null; act = null; if (!CabOn || cabPhase == CabPhase.Riding || cabPhase == CabPhase.Stop || Mathf.Abs(MyCar.Speed) > 0.8f || cabPhase == CabPhase.Free && cabToday == 0 && cabT < 1) return false; text = "Finish your shift"; act = () => CabEnd(cabToday > 0 ? cabToday + (cabToday == 1 ? " fare" : " fares") + " today. The cab's back at the rank." : "The cab's back at the rank."); return true; }

        void CabEnd(string say)
        {
            if (!CabOn) return; cabPhase = CabPhase.Off; if (cabRider != null) Destroy(cabRider.gameObject); cabRider = null; if (waypoint != null) ClearWaypoint(false, true);
            if (cabCar != null) { cabCar.Stop(); if (InCar && MyCar == cabCar) ExitCar(); Car.All.Remove(cabCar); Destroy(cabCar.gameObject); } cabCar = null; MyCar = cabOld; renting = cabRent; cabOld = null; if (say != null) Toast(say);
        }

        // ---------- Cabs and buses ----------

        static Car.Model LondonCab() => new Car.Model { Brand = "London", Name = "Black Cab", Kit = "built", Price = 58000, TopSpeed = 38, Accel = 5.2f, Grip = 1.05f, Paint = "#121316", Width = 1.86f, Build = c => LondonRides.Cab(c) };
        static Car.Model LondonBus(int n) => new Car.Model { Brand = "London", Name = "Double-decker", Kit = "built", Price = 240000, TopSpeed = 13, Accel = 2.4f, Paint = "#C1121F", Width = 2.5f, Build = c => LondonRides.Bus(c, n) };
    }

    /// The two vehicles you know London by. Each is made once and copied, so a street full of them shares its shapes.
    public static partial class LondonRides
    {
        static readonly Dictionary<string, GameObject> made = new Dictionary<string, GameObject>();
        static Material M(string hex, float shine) => Shapes.Mat(Shapes.Hex(hex), shine);

        static void Put(Car c, string key, Action<Kit> make)
        {
            if (!made.TryGetValue(key, out var g) || g == null) { var k = new Kit(); make(k); g = k.Build(null, key, true, false); g.name = key; UnityEngine.Object.DontDestroyOnLoad(g); g.SetActive(false); foreach (var f in g.GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh != null) f.sharedMesh.name = "London " + key; made[key] = g; }
            var o = UnityEngine.Object.Instantiate(g, c.Body); o.transform.localPosition = Vector3.zero; o.transform.localRotation = Quaternion.identity; o.SetActive(true);
        }

        /// A body from its side view: points (z, y, half its width there), round from the front bumper over the roof to the back.
        static void Shell(Kit k, Material m, params (float z, float y, float w)[] p)
        {
            var mid = Vector3.zero; foreach (var a in p) mid += new Vector3(0, a.y, a.z); mid /= p.Length; Vector3 V((float z, float y, float w) a, int e) => new Vector3(e * a.w, a.y, a.z);
            void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 away) { if (Vector3.Dot(Vector3.Cross(b - a, c - a), away) < 0) (b, c) = (c, b); k.Tri(m, a, b, c, new Vector2(a.z, a.y), new Vector2(b.z, b.y), new Vector2(c.z, c.y)); }
            for (int i = 0; i < p.Length; i++) { var a = p[i]; var b = p[(i + 1) % p.Length]; var away = (V(a, 1) + V(a, -1) + V(b, 1) + V(b, -1)) / 4 - mid; Tri(V(a, -1), V(b, -1), V(b, 1), away); Tri(V(a, -1), V(b, 1), V(a, 1), away); foreach (int e in new[] { -1, 1 }) Tri(V(a, e), V(b, e), new Vector3(e * (a.w + b.w) / 2, mid.y, mid.z), Vector3.right * e); }
        }

        static void Wheels(Car c, float x, float r, float wide, string rimHex, params float[] zs)
        {
            var key = "wheel " + r + rimHex; if (!made.TryGetValue(key, out var g) || g == null) { var k = new Kit(); var tire = M("#1B1B1E", 0.08f); var rim = M(rimHex, 0.75f); k.Tube(tire, Vector3.left * wide / 2, Vector3.right * wide / 2, r, 22); foreach (int e in new[] { -1, 1 }) { k.Tube(rim, Vector3.right * e * wide * 0.42f, Vector3.right * e * (wide / 2 + 0.012f), r * 0.62f, 18); k.Tube(tire, Vector3.right * e * wide * 0.5f, Vector3.right * e * (wide / 2 + 0.03f), r * 0.16f, 10); for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3; k.Tube(tire, new Vector3(e * wide * 0.5f, Mathf.Cos(a) * r * 0.42f, Mathf.Sin(a) * r * 0.42f), new Vector3(e * (wide / 2 + 0.018f), Mathf.Cos(a) * r * 0.42f, Mathf.Sin(a) * r * 0.42f), r * 0.09f, 7); } } g = k.Build(null, key, true, false); UnityEngine.Object.DontDestroyOnLoad(g); g.SetActive(false); foreach (var f in g.GetComponentsInChildren<MeshFilter>(true)) f.sharedMesh.name = "London " + key; made[key] = g; }
            foreach (float z in zs) foreach (int e in new[] { -1, 1 }) { var w = UnityEngine.Object.Instantiate(g, c.Body); w.name = z > 0 ? "Wheel front" : "Wheel rear"; w.transform.localPosition = new Vector3(e * x, r, z); w.SetActive(true); c.AddWheel(w.transform, z > 0); }
        }

        /// The black cab: round shoulders, upright glass, the orange sign.
        public static void Cab(Car c)
        {
            c.Length = 4.58f; c.Width = 1.86f; Put(c, "cab", k =>
            {
                var paint = M("#121316", 0.86f); var glass = M("#22303A", 0.95f); var chrome = M("#C9CED2", 0.9f); var black = M("#1B1C20", 0.25f); var lamp = Shapes.Glow(Shapes.Hex("#FFF6DE")); var red = M("#B8141E", 0.7f); var amber = M("#E88A1F", 0.6f);
                Shell(k, paint, (2.2f, 0.26f, 0.8f), (2.27f, 0.5f, 0.84f), (2.22f, 0.8f, 0.82f), (2.02f, 0.98f, 0.78f), (1.1f, 1.08f, 0.86f), (-2.05f, 1.08f, 0.88f), (-2.22f, 0.92f, 0.86f), (-2.27f, 0.5f, 0.84f), (-2.2f, 0.26f, 0.8f)); Shell(k, black, (2.24f, 0.2f, 0.78f), (2.24f, 0.3f, 0.86f), (-2.24f, 0.3f, 0.86f), (-2.24f, 0.2f, 0.78f));
                Shell(k, glass, (1.12f, 1.05f, 0.8f), (0.62f, 1.66f, 0.68f), (-1.72f, 1.68f, 0.68f), (-2.0f, 1.05f, 0.8f)); Shell(k, paint, (0.72f, 1.62f, 0.7f), (0.5f, 1.74f, 0.66f), (0.1f, 1.82f, 0.62f), (-1.3f, 1.83f, 0.62f), (-1.7f, 1.75f, 0.66f), (-1.84f, 1.6f, 0.71f));
                foreach (int e in new[] { -1, 1 })
                {
                    // Pillars, door lines, handles, the running board, mirrors.
                    foreach (var (z0, z1) in new[] { (1.1f, 0.64f), (0.14f, 0.1f), (-0.98f, -0.94f), (-1.98f, -1.72f) }) k.Tube(paint, new Vector3(e * 0.815f, 1.05f, z0), new Vector3(e * 0.69f, 1.68f, z1), 0.05f, 6); foreach (float z in new[] { 1.02f, 0.12f, -0.96f }) k.Box(black, new Vector3(e * 0.872f, 0.72f, z), new Vector3(0.012f, 0.68f, 0.014f)); foreach (float z in new[] { 0.3f, -0.12f }) k.Box(chrome, new Vector3(e * 0.885f, 0.94f, z), new Vector3(0.03f, 0.035f, 0.17f)); k.Box(chrome, new Vector3(e * 0.872f, 1.07f, -0.45f), new Vector3(0.02f, 0.02f, 3.1f)); k.Box(black, new Vector3(e * 0.86f, 0.3f, -0.05f), new Vector3(0.12f, 0.08f, 1.7f)); k.Dome(black, new Vector3(e * 0.98f, 1.1f, 0.86f), 0.1f, 0.16f, 8, 4); k.Tube(black, new Vector3(e * 0.8f, 1.1f, 0.88f), new Vector3(e * 0.98f, 1.14f, 0.86f), 0.02f, 5);
                    // Arches over the wheels: that shoulder line is what makes it a cab.
                    foreach (float z in new[] { 1.38f, -1.38f }) { k.Tube(black, new Vector3(e * 0.6f, 0.36f, z), new Vector3(e * 0.876f, 0.36f, z), 0.4f, 20); for (int i = 0; i < 10; i++) { float a = i * Mathf.PI / 10, b = (i + 1) * Mathf.PI / 10; k.Tube(paint, new Vector3(e * 0.875f, 0.36f + Mathf.Sin(a) * 0.43f, z + Mathf.Cos(a) * 0.43f), new Vector3(e * 0.875f, 0.36f + Mathf.Sin(b) * 0.43f, z + Mathf.Cos(b) * 0.43f), 0.045f, 6); } }
                    k.Tube(chrome, new Vector3(e * 0.6f, 0.72f, 2.12f), new Vector3(e * 0.6f, 0.72f, 2.265f), 0.135f, 16); k.Tube(lamp, new Vector3(e * 0.6f, 0.72f, 2.2f), new Vector3(e * 0.6f, 0.72f, 2.285f), 0.108f, 16); k.Tube(amber, new Vector3(e * 0.74f, 0.52f, 2.18f), new Vector3(e * 0.74f, 0.52f, 2.27f), 0.05f, 10); k.Box(red, new Vector3(e * 0.68f, 0.78f, -2.25f), new Vector3(0.14f, 0.26f, 0.05f)); k.Box(amber, new Vector3(e * 0.68f, 0.6f, -2.265f), new Vector3(0.14f, 0.09f, 0.04f));
                }
                k.Box(chrome, new Vector3(0, 0.68f, 2.255f), new Vector3(0.72f, 0.36f, 0.05f)); for (int i = 0; i < 9; i++) k.Box(black, new Vector3(-0.3f + i * 0.075f, 0.68f, 2.285f), new Vector3(0.045f, 0.3f, 0.02f)); foreach (float z in new[] { 2.3f, -2.3f }) k.Box(black, new Vector3(0, 0.4f, z), new Vector3(1.62f, 0.16f, 0.1f)); k.Box(M("#F2D23A", 0.3f), new Vector3(0, 0.62f, -2.285f), new Vector3(0.5f, 0.11f, 0.02f)); k.Box(M("#F4F4F0", 0.3f), new Vector3(0, 0.4f, 2.36f), new Vector3(0.5f, 0.11f, 0.02f));
                k.Box(black, new Vector3(0, 1.85f, 0.42f), new Vector3(0.62f, 0.16f, 0.16f)); k.Box(Shapes.Glow(Shapes.Hex("#FF9A2E")), new Vector3(0, 1.86f, 0.505f), new Vector3(0.54f, 0.1f, 0.02f));
            }); Jet.Letters(c.Body, new Vector3(0, 1.86f, 0.52f), 0, "TAXI", "#2A1604", 0.4f, 0.1f); Wheels(c, 0.78f, 0.34f, 0.2f, "#C9CED2", 1.38f, -1.38f);
        }

        static readonly (string no, string to)[] Lines = { ("11", "FULHAM"), ("15", "TOWER HILL"), ("38", "HACKNEY"), ("9", "HAMMERSMITH") };
        /// The red double-decker.
        public static void Bus(Car c, int n)
        {
            c.Length = 9.4f; c.Width = 2.5f; Put(c, "bus", k =>
            {
                var paint = M("#C1121F", 0.75f); var glass = M("#24323C", 0.95f); var black = M("#1B1C20", 0.25f); var cream = M("#F3EBD6", 0.4f); var lamp = Shapes.Glow(Shapes.Hex("#FFF6DE")); var red = M("#7E0F16", 0.7f); var seat = M("#2F4A7E", 0.2f); const float h = 4.7f;
                Shell(k, paint, (h, 0.32f, 1.18f), (h + 0.02f, 1.25f, 1.25f), (h - 0.06f, 2.4f, 1.25f), (h - 0.3f, 3.9f, 1.23f), (h - 0.55f, 4.22f, 1.12f), (h - 1, 4.34f, 0.98f), (-h + 0.7f, 4.34f, 0.98f), (-h + 0.2f, 4.2f, 1.12f), (-h, 3.8f, 1.23f), (-h, 1.2f, 1.25f), (-h + 0.05f, 0.32f, 1.18f)); k.Box(black, new Vector3(0, 0.34f, 0), new Vector3(2.3f, 0.24f, 9.1f));
                foreach (int e in new[] { -1, 1 })
                {
                    // Two rows of windows with rounded corners, the cream band between them, doors on the curb side.
                    for (int i = 0; i < 7; i++) { float z = 3.55f - i * 1.2f; foreach (float y in new[] { 1.85f, 3.3f }) { if (y < 2 && e < 0 && i == 0) continue; k.Box(black, new Vector3(e * 1.247f, y, z), new Vector3(0.03f, 0.86f, 1.12f)); k.Box(glass, new Vector3(e * 1.258f, y, z), new Vector3(0.03f, 0.78f, 1.04f)); k.Box(paint, new Vector3(e * 1.268f, y + 0.16f, z), new Vector3(0.02f, 0.03f, 1.04f)); } }
                    k.Box(cream, new Vector3(e * 1.252f, 2.6f, -0.05f), new Vector3(0.02f, 0.14f, 9.0f)); k.Box(M("#E8B93A", 0.4f), new Vector3(e * 1.254f, 1.05f, -0.4f), new Vector3(0.015f, 0.025f, 8)); foreach (float z in new[] { 2.75f, -2.75f }) { k.Tube(black, new Vector3(e * 0.9f, 0.5f, z), new Vector3(e * 1.262f, 0.5f, z), 0.58f, 22); } k.Tube(lamp, new Vector3(e * 0.92f, 0.8f, h - 0.05f), new Vector3(e * 0.92f, 0.8f, h + 0.06f), 0.13f, 14); k.Box(red, new Vector3(e * 1.02f, 0.95f, -h - 0.02f), new Vector3(0.16f, 0.34f, 0.05f)); k.Box(black, new Vector3(e * 1.42f, 2.2f, h - 0.1f), new Vector3(0.2f, 0.4f, 0.1f)); k.Tube(black, new Vector3(e * 1.2f, 2.45f, h - 0.15f), new Vector3(e * 1.42f, 2.4f, h - 0.1f), 0.025f, 5);
                }
                k.Box(glass, new Vector3(-1.262f, 1.45f, 3.6f), new Vector3(0.03f, 1.9f, 1.1f)); k.Box(black, new Vector3(-1.28f, 1.45f, 3.6f), new Vector3(0.02f, 1.9f, 0.05f)); k.Box(M("#DADADA", 0.4f), new Vector3(-1.27f, 1.9f, -0.6f), new Vector3(0.02f, 0.01f, 0.01f));
                // The front: the driver's screen, the blind over it, the big window upstairs.
                k.Box(glass, new Vector3(0, 1.75f, h + 0.0f), new Vector3(2.2f, 1.1f, 0.06f), Quaternion.Euler(-4, 0, 0), Vector2.one, true, true); k.Box(glass, new Vector3(0, 3.38f, h - 0.17f), new Vector3(2.16f, 0.9f, 0.06f), Quaternion.Euler(-9.5f, 0, 0), Vector2.one, true, true); foreach (float x in new[] { 0f }) k.Box(paint, new Vector3(x, 3.38f, h - 0.13f), new Vector3(0.08f, 0.9f, 0.05f), Quaternion.Euler(-9.5f, 0, 0), Vector2.one, true, true); k.Box(black, new Vector3(0, 2.62f, h - 0.03f), new Vector3(1.9f, 0.42f, 0.09f), Quaternion.Euler(-6, 0, 0), Vector2.one, true, true); k.Box(black, new Vector3(0, 0.62f, h + 0.04f), new Vector3(0.9f, 0.32f, 0.04f)); k.Box(M("#F4F4F0", 0.3f), new Vector3(0, 0.4f, h + 0.07f), new Vector3(0.52f, 0.11f, 0.02f));
                k.Box(glass, new Vector3(0, 3.3f, -h - 0.01f), new Vector3(2, 0.8f, 0.05f)); k.Box(glass, new Vector3(0.2f, 1.9f, -h - 0.01f), new Vector3(1.5f, 0.7f, 0.05f)); k.Box(black, new Vector3(0, 2.62f, -h - 0.01f), new Vector3(0.9f, 0.4f, 0.05f)); k.Box(M("#F2D23A", 0.3f), new Vector3(0, 0.6f, -h - 0.02f), new Vector3(0.52f, 0.11f, 0.03f)); _ = seat;
            }); var line = Lines[Mathf.Abs(n) % Lines.Length]; Jet.Letters(c.Body, new Vector3(-0.62f, 2.62f, 4.74f), 0, line.no, "#FFD23A", 0.42f, 0.3f); Jet.Letters(c.Body, new Vector3(0.24f, 2.62f, 4.74f), 0, line.to, "#FFD23A", 1.1f, 0.22f); Jet.Letters(c.Body, new Vector3(0, 2.62f, -4.75f), 180, line.no, "#FFD23A", 0.6f, 0.3f); Wheels(c, 1.08f, 0.5f, 0.3f, "#B8141E", 2.75f, -2.75f);
        }
    }

    /// The moving pieces themselves, as shapes.
    public partial class London
    {
        /// Four pairs of hands, each on a face of the clock.
        public static Transform Hands(Transform root, List<Transform> hours, List<Transform> minutes)
        {
            hours.Clear(); minutes.Clear(); var all = new GameObject("Clock hands").transform; all.SetParent(root, false); all.position = Clock; var ink = M("#1B2440", 0.4f);
            for (int f = 0; f < 4; f++)
            {
                var face = new GameObject("Face").transform; face.SetParent(all, false); face.localRotation = Quaternion.Euler(0, f * 90, 0); face.localPosition = face.localRotation * new Vector3(0, 0, -DialOut);
                foreach (bool hour in new[] { true, false }) { var hand = new GameObject(hour ? "Hour" : "Minute").transform; hand.SetParent(face, false); hand.localPosition = new Vector3(0, 0, hour ? -0.12f : -0.22f); var k = new Kit(); float len = hour ? 2.3f : 3.7f, w = hour ? 0.42f : 0.26f; k.Box(ink, new Vector3(0, len / 2 - 0.3f, 0), new Vector3(w, len + 0.6f, 0.06f), 0, 1, true, true); k.Tube(ink, new Vector3(0, 0, -0.06f), new Vector3(0, 0, 0.06f), 0.4f, 14); k.Build(hand, "Hand", false, true); (hour ? hours : minutes).Add(hand); }
            }
            return all;
        }

        static readonly (string back, string ink, string big, string small, string shape)[] Shown = { ("#D7141A", "#FFFFFF", "FIZZ!", "ice cold", "bottle"), ("#0E1A3A", "#8FD0FF", "PICO 9", "see it all", "phone"), ("#F2C230", "#1B1C20", "THE KNIGHT", "now on stage", "mask"), ("#123A2A", "#F2E3B0", "ALBION v. ROVERS", "Saturday, three o'clock", "ball"), ("#5E2F8A", "#FFFFFF", "NIGHT BUS", "home by dawn", "bus") };

        /// One panel's pictures; Life.LondonTick shows them in turn.
        public static GameObject[] Ads(Transform root, int which) => Ads(root, Screens[which], Shown);
        public static GameObject[] Ads(Transform root, (Vector3 at, float yaw, float wide, float high) screen, (string back, string ink, string big, string small, string shape)[] Shown)
        {
            var (at, yaw, wide, high) = screen; var list = new GameObject[Shown.Length]; var q = Quaternion.Euler(0, yaw, 0);
            for (int i = 0; i < Shown.Length; i++)
            {
                var ad = Shown[i]; var g = list[i] = new GameObject("Ad " + ad.big); g.transform.SetParent(root, false); g.transform.position = at + q * new Vector3(0, 0, 0.02f); g.transform.rotation = q; var k = new Kit(); Material Lit(string hex) => Shapes.Glow(Shapes.Hex(hex)); var ink = Lit(ad.ink); k.Box(Lit(ad.back), new Vector3(0, 0, 0.05f), new Vector3(wide, high, 0.08f)); float x = wide * 0.31f, s = high * 0.11f; Vector3 V(float a, float b) => new Vector3(x + a * s, b * s, 0.12f);
                void Bar(Material m, float a, float b, float w, float h) => k.Box(m, V(a, b), new Vector3(w * s, h * s, 0.05f), 0, 1, true, true); void Spot(Material m, float a, float b, float r) => k.Tube(m, V(a, b) + Vector3.back * 0.02f, V(a, b) + Vector3.forward * 0.03f, r * s, 22);
                switch (ad.shape) { case "bottle": Bar(ink, 0, -0.8f, 2, 4); Spot(ink, 0, 1.2f, 1); Bar(ink, 0, 2.4f, 0.8f, 1.8f); Bar(ink, 0, 3.5f, 1.1f, 0.4f); break; case "phone": Bar(ink, 0, 0, 3, 5.6f); Bar(Lit("#12294E"), 0, 0.2f, 2.6f, 4.4f); Spot(Lit("#FF8A5E"), 0, 0.4f, 0.9f); break; case "mask": Spot(ink, 0, 0.4f, 2.2f); Bar(ink, 0, -1.4f, 2.6f, 1.8f); Spot(Lit(ad.back), -0.8f, 0.6f, 0.45f); Spot(Lit(ad.back), 0.8f, 0.6f, 0.45f); Bar(Lit(ad.back), 0, -1.2f, 1.6f, 0.4f); break; case "ball": Spot(ink, 0, 0, 2.4f); Spot(Lit("#17191C"), 0, 0, 0.8f); for (int j = 0; j < 5; j++) { float a = j * 1.2566f; Spot(Lit("#17191C"), Mathf.Sin(a) * 1.9f, Mathf.Cos(a) * 1.9f, 0.45f); } break; default: Bar(Lit("#E3242B"), 0, 0, 4.6f, 3.6f); for (int j = 0; j < 3; j++) foreach (float y in new[] { -0.4f, 1 }) Bar(ink, -1.5f + j * 1.5f, y, 1.1f, 0.8f); Spot(Lit("#17191C"), -1.3f, -1.8f, 0.6f); Spot(Lit("#17191C"), 1.3f, -1.8f, 0.6f); break; }
                k.Build(g.transform, "Picture", false, true); Jet.Letters(g.transform, new Vector3(-wide * 0.14f, high * 0.1f, 0.16f), 0, ad.big, ad.ink, wide * 0.6f, high * 0.3f); Jet.Letters(g.transform, new Vector3(-wide * 0.14f, -high * 0.22f, 0.16f), 0, ad.small, ad.ink, wide * 0.5f, high * 0.14f); g.SetActive(false);
            }
            return list;
        }

        /// The Shard's glass cabin: open towards the street and towards the deck.
        public static void LiftCab(Transform at)
        {
            var k = new Kit(); var frame = M("#E3E9ED", 0.6f); k.Box(M("#3A3F46", 0.3f), new Vector3(0, -0.06f, 0), new Vector3(2.7f, 0.12f, 2.7f), 0, 0.5f, true, true); k.Box(frame, new Vector3(0, 2.75f, 0), new Vector3(2.8f, 0.24f, 2.8f), 0, 0.5f, true, true); k.Box(Shapes.Glow(Shapes.Hex("#EAF4FF")), new Vector3(0, 2.6f, 0), new Vector3(1.6f, 0.04f, 1.6f), 0, 1, true, true);
            foreach (int a in new[] { -1, 1 }) { foreach (int b in new[] { -1, 1 }) k.Box(frame, new Vector3(a * 1.32f, 1.3f, b * 1.32f), new Vector3(0.1f, 2.6f, 0.1f)); k.Box(Town.Fit.HouseGlass, new Vector3(a * 1.32f, 1.35f, 0), new Vector3(0.04f, 2.4f, 2.5f)); k.Tube(frame, new Vector3(a * 1.26f, 1, -1.2f), new Vector3(a * 1.26f, 1, 1.2f), 0.03f, 6); } k.Build(at, "Cabin", true, true);
        }

        /// The wheel: a rim of white tubes and cables that turns, and two dozen glass cabins that stay upright.
        public static (Transform rim, Transform[] pods) Wheel(Transform root)
        {
            var rim = new GameObject("Wheel").transform; rim.SetParent(root, false); rim.position = Eye; var w = M("#F2F4F6", 0.5f); var wire = M("#C4CCD2", 0.6f); var k = new Kit(); const int n = 48; const float outer = EyeR - 3.4f, inner = EyeR - 6.6f;
            Vector3 A(float i, float r, float z) { float a = i * Mathf.PI * 2 / n; return new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z); }
            for (int i = 0; i < n; i++) { foreach (int e in new[] { -1, 1 }) { k.Tube(w, A(i, outer, e * 1.7f), A(i + 1, outer, e * 1.7f), 0.26f, 7, false); k.Tube(w, A(i, outer, e * 1.7f), A(i + 0.5f, inner, 0), 0.12f, 5, false); k.Tube(w, A(i + 1, outer, e * 1.7f), A(i + 0.5f, inner, 0), 0.12f, 5, false); k.Tube(wire, A(i + (e < 0 ? 0 : 0.5f), inner, 0), A(i + (e < 0 ? 0 : 0.5f), 1.6f, e * 3), 0.045f, 4, false); } k.Tube(w, A(i, inner, 0), A(i + 1, inner, 0), 0.3f, 7, false); k.Tube(w, A(i, outer, -1.7f), A(i, outer, 1.7f), 0.13f, 5, false); if (i % 2 == 0) k.Tube(w, A(i, outer, 0), A(i, EyeR - 2, 0), 0.3f, 7); }
            k.Tube(w, new Vector3(0, 0, -3.4f), new Vector3(0, 0, 3.4f), 1.9f, 20); k.Tube(wire, new Vector3(0, 0, 3.4f), new Vector3(0, 0, 3.9f), 1.2f, 20); k.Build(rim, "Rim", true, true);
            var one = new GameObject("Cabin"); one.transform.SetParent(root, false); var c = new Kit(); var glass = Town.Fit.HouseGlass; var steel = M("#D9DEE2", 0.6f);
            // A glass egg on its side, 6 m long, with white hoops, a floor and a bench down the middle.
            const int m = 12; float Rad(float t) => 1.75f * Mathf.Sqrt(Mathf.Max(0.02f, 1 - Mathf.Pow(Mathf.Abs(t), 3))); for (int i = 0; i < m; i++) { float t0 = i * 2f / m - 1, t1 = (i + 1) * 2f / m - 1; for (int j = 0; j < 16; j++) { float a = j * Mathf.PI / 8, b = (j + 1) * Mathf.PI / 8; Vector3 S(float t, float g) => new Vector3(t * 3.1f, Mathf.Sin(g) * Rad(t), Mathf.Cos(g) * Rad(t)); bool low = j >= 9 && j <= 14; if (Mathf.Abs(t0 + t1) < 0.4f && (j == 6 || j == 7 || j == 8 || j == 9)) continue; var mat = low ? steel : glass; c.Face(mat, S(t0, a), S(t0, b), S(t1, b), S(t1, a), Vector2.one); c.Face(mat, S(t1, a), S(t1, b), S(t0, b), S(t0, a), Vector2.one); } if (i % 3 == 0) for (int j = 0; j < 16; j++) { float a = j * Mathf.PI / 8, b = (j + 1) * Mathf.PI / 8, r = Rad(t0) + 0.03f; c.Tube(steel, new Vector3(t0 * 3.1f, Mathf.Sin(a) * r, Mathf.Cos(a) * r), new Vector3(t0 * 3.1f, Mathf.Sin(b) * r, Mathf.Cos(b) * r), 0.05f, 5, false); } }
            c.Box(M("#5E666E", 0.3f), new Vector3(0, -1.31f, 0), new Vector3(5.2f, 0.12f, 2.3f), 0, 0.5f, true, true); c.Box(M("#B58E62", 0.3f), new Vector3(0, -0.84f, 0.1f), new Vector3(2, 0.1f, 0.6f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) c.Box(steel, new Vector3(e * 0.8f, -1.05f, 0.1f), new Vector3(0.1f, 0.4f, 0.5f)); c.Build(one.transform, "Shape", true, true);
            var pods = new Transform[24]; pods[0] = one.transform; for (int i = 1; i < 24; i++) pods[i] = UnityEngine.Object.Instantiate(one, root).transform; return (rim, pods);
        }
    }
}

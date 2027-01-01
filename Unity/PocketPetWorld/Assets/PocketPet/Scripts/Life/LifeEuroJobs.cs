using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace PocketPet
{
    /// Jobs on moving trains. The one behind the bar has something for you once a day: a silver case to swap while the
    /// one it belongs to looks out of the window, or a strongbox in the guard's car that has to be open before the next
    /// border, and a drill only nobody hears while the horn blows. And from a roof by a station, somebody who steps off
    /// the next train and is gone ninety seconds later.
    public partial class Life
    {
        enum TrainTask { None, Swap, Box }
        class RideJob { public TrainTask Kind; public EuroTrip Trip; public int Train, Car, Seat; public Avatar Mark; public Transform Thing; public float Prog, Heat, Look, Peek, Need, Horn, Loud, Say, GuardZ, GuardWait; public int GuardWay = 1; public bool Busy, Got; public Vector3 At; }

        RideJob rideJob; string trainPay = ""; int trainPayOut; bool trainPayDirty;

        // ---------- The one behind the bar ----------

        bool TrainOfferOpen => rideJob == null && trainPay == "" && Save.trainJobDay != Save.day && euroTrip != null && !euroTrip.Skip && euroTrip.Whole - euroTrip.Gone > 1500;

        bool TrainJobButton()
        {
            var r = rideJob; if (r == null)
            {
                if (!TrainOfferOpen || !Town.TrainBar(euroCars[euroTrain, euroCar].Kind) || euroSeat >= 0 || Mathf.Abs(euroLocal.z) > 3.5f || euroLocal.x > 0.75f) return false; if (!euroFolk.Exists(f => f.Bar)) return false; JobButton("detective", TrainOffer, 0, Hud.Gold); return true;
            }
            if (r.Got || euroCar != r.Car || euroSeat >= 0) return false; var d = euroLocal - r.At; d.y = 0; if (d.sqrMagnitude > 1.25f * 1.25f) return false;
            JobButton(r.Busy ? "cross-mark" : r.Kind == TrainTask.Swap ? "briefcase" : "wrench", () => { r.Busy = !r.Busy; Sfx(r.Busy ? "cloth1" : "click_001", 0.4f); }, r.Prog, r.Busy ? Hud.Mint : Hud.Gold); return true;
        }

        void TrainOffer()
        {
            var b = euroFolk.Find(f => f.Bar); if (b != null) NpcLine(b.A, "You look like you can keep your hands steady. And your mouth shut.", 4); string to = euroTrip.To; var l = new List<RadialDial.Item>
            {
                OddItem("Swap a case", "A silver case, two cars down. Put ours where theirs was, while they look out of the window.", "briefcase", () => TrainStart(TrainTask.Swap), "$22,000", euroFolk.Exists(f => !f.Bar && f.Car != euroCar && f.A != null)),
                OddItem("The strongbox", "In the guard's car, and it's nobody's before " + to + ". Drill only when the horn blows.", "locked", () => TrainStart(TrainTask.Box), "$90,000"),
                OddItem("Just a coffee", "Another time.", "hot-beverage", () => { }),
            };
            Hud.OpenDial("Before " + to, l, new RadialDial.Options { Icon = "detective", Confirm = true });
        }

        void TrainStart(TrainTask kind)
        {
            if (euroTrip == null || rideJob != null) return; var r = new RideJob { Kind = kind, Trip = euroTrip, Train = euroTrain }; Save.trainJobDay = Save.day;
            if (kind == TrainTask.Swap)
            {
                var who = euroFolk.Where(f => !f.Bar && f.Car != euroCar && f.A != null).OrderBy(f => Mathf.Abs(Town.TrainPlans[euroCars[euroTrain, f.Car].Kind].Seats[f.Seat].At.x + 0.48f)).FirstOrDefault(); if (who == null) return;
                r.Car = who.Car; r.Seat = who.Seat; r.Mark = who.A; var s = Town.TrainPlans[euroCars[euroTrain, r.Car].Kind].Seats[who.Seat].At; r.At = new Vector3(s.x < 0 ? -0.14f : 0.72f, EuroRail.FloorY, s.z); r.Need = 2.6f; r.Look = 4; r.Thing = TrainCase(euroCars[euroTrain, r.Car].T, r.At); Hud.Say("Car " + (r.Car + 1) + ". Wait till they look away.", Hud.Gold, 4);
            }
            else
            {
                r.Car = euroCar == 3 ? 1 : 3; r.At = new Vector3(0.62f, EuroRail.FloorY, -10.55f); r.Need = Mathf.Clamp((euroTrip.Whole - euroTrip.Gone) / 60 * 0.22f, 6, 13); r.Thing = TrainBox(euroCars[euroTrain, r.Car].T, r.At); r.Mark = Avatar.Spawn(euroCars[euroTrain, r.Car].T, "Suit_Male", 2, 1, 2, 2, "The guard"); r.GuardZ = 6; r.Mark.Play("walk"); r.Horn = 5; Hud.Say("Car " + (r.Car + 1) + ", by the door. Drill when it's loud.", Hud.Gold, 4);
            }
            rideJob = r;
        }

        static Transform TrainCase(Transform car, Vector3 at)
        {
            var t = new GameObject("Silver case").transform; t.SetParent(car, false); t.localPosition = at; var k = new Kit { Chart = true }; var silver = Shapes.Mat(Shapes.Hex("#C3CAD0"), 0.9f); var dark = Shapes.Mat(Shapes.Hex("#2A2E34"), 0.6f); k.Block(silver, new Vector3(0, 0.2f, 0), new Vector3(0.13f, 0.34f, 0.46f), 0, 0.5f); foreach (float y in new[] { 0.2f }) k.Block(dark, new Vector3(0, y, 0), new Vector3(0.135f, 0.012f, 0.464f), 0, 0.5f); foreach (int e in new[] { -1, 1 }) { k.Block(dark, new Vector3(0, 0.37f, e * 0.13f), new Vector3(0.05f, 0.03f, 0.05f), 0, 0.5f); k.Tube(dark, new Vector3(0, 0.38f, e * 0.08f), new Vector3(0, 0.42f, e * 0.06f), 0.01f, 5); } k.Tube(dark, new Vector3(0, 0.42f, -0.06f), new Vector3(0, 0.42f, 0.06f), 0.014f, 6); k.Build(t, "Case", false, true); return t;
        }

        static Transform TrainBox(Transform car, Vector3 at)
        {
            var t = new GameObject("Strongbox").transform; t.SetParent(car, false); t.localPosition = at + new Vector3(0.46f, 0, 0); var k = new Kit { Chart = true }; var steel = Shapes.Mat(Shapes.Hex("#3E4A44"), 0.5f); var edge = Shapes.Mat(Shapes.Hex("#8A7A4A"), 0.8f); var dial = Shapes.Mat(Shapes.Hex("#D5D2C6"), 0.7f);
            k.Block(steel, new Vector3(0, 0.45f, 0), new Vector3(0.42f, 0.86f, 0.7f), 0, 0.5f); foreach (float y in new[] { 0.04f, 0.86f }) k.Block(edge, new Vector3(0, y, 0), new Vector3(0.44f, 0.04f, 0.72f), 0, 0.5f); foreach (int e in new[] { -1, 1 }) k.Block(edge, new Vector3(-0.2f, 0.45f, e * 0.34f), new Vector3(0.05f, 0.84f, 0.04f), 0, 0.5f);
            k.Tube(dial, new Vector3(-0.21f, 0.52f, -0.08f), new Vector3(-0.25f, 0.52f, -0.08f), 0.085f, 20); k.Tube(steel, new Vector3(-0.25f, 0.52f, -0.08f), new Vector3(-0.29f, 0.52f, -0.08f), 0.035f, 12); k.Tube(edge, new Vector3(-0.25f, 0.44f, 0.18f), new Vector3(-0.25f, 0.6f, 0.18f), 0.016f, 8); k.Build(t, "Box", false, true); return t;
        }

        void TrainRunOver(bool keepMark = true)
        {
            var r = rideJob; if (r == null) return; rideJob = null; if (r.Thing != null) { foreach (var f in r.Thing.GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh != null && f.sharedMesh.name == Kit.KitMesh) Destroy(f.sharedMesh); Destroy(r.Thing.gameObject); } if (r.Kind == TrainTask.Box && r.Mark != null) Destroy(r.Mark.gameObject, keepMark ? 6 : 0); if (You.Hands != null) You.Hands.Set(PocketPet.Gesture.Kind.None);
        }

        void TrainCaught(RideJob r, string line)
        {
            if (r.Mark != null) { r.Mark.LookAt = You.Head; NpcLine(r.Mark, line, 4); } Save.heat = Mathf.Min(100, Save.heat + (r.Kind == TrainTask.Box ? 20 : 8)); int fine = Mathf.Min(Save.money, r.Kind == TrainTask.Box ? 9000 : 1500); if (fine > 0) Spend(fine, "To keep the guard quiet"); Toast("Caught. It cost you $" + fine.ToString("N0") + " to keep it on the train.", true); Buzz(); TrainRunOver();
        }

        void TrainRunTick(float dt)
        {
            var r = rideJob; if (r == null) return; if (!EuroAboard || euroTrain != r.Train || euroTrip != r.Trip || r.Trip.Skip || r.Mark == null && !r.Got) { if (!r.Got) Hud.Say("Too late. The moment's gone.", Hud.Coral, 3); TrainRunOver(false); return; }
            var d = euroLocal - r.At; d.y = 0; bool here = euroCar == r.Car && d.sqrMagnitude < 1.3f * 1.3f && euroSeat < 0; if (!here) r.Busy = false;
            if (r.Kind == TrainTask.Swap)
            {
                // Out of the window, then a glance at the case. They stir a moment before.
                r.Look -= dt; if (r.Look < 0.55f && r.Peek == 0) { r.Peek = 1; if (euroCar == r.Car) Sfx("cloth1", 0.35f); } bool looking = r.Look <= 0; r.Mark.LookAt = looking ? here ? You.Head : r.Mark.transform.position + Vector3.up * 0.4f + (r.Thing.position - r.Mark.transform.position) : r.Mark.transform.position + Vector3.up * 1.2f + euroCars[r.Train, r.Car].T.right * (r.At.x < 0.3f ? -6 : 6); if (r.Look < -1.7f) { r.Look = UnityEngine.Random.Range(3.2f, 5.6f); r.Peek = 0; }
                if (!r.Busy) return; if (looking) { TrainCaught(r, "Excuse me. That's mine. That is VERY much mine."); return; } r.Prog += dt / r.Need; if (r.Prog < 1) return; r.Got = true; TrainPaid(r.Trip.To, 22000, false, "Done. They're still looking at the cows."); return;
            }
            // The strongbox: the horn blows now and then, tunnels roar, and the other trains scream by.
            r.Horn -= dt; if (r.Horn <= 0) { r.Horn = UnityEngine.Random.Range(8.5f, 11f); r.Loud = 4.6f; var toot = AirSounds.Clip("train_toot"); if (toot != null && euroBell != null) { euroBell.transform.position = You.transform.position; euroBell.PlayOneShot(toot, 0.8f); } if (here && !r.Busy) Hud.Say("Now!", Hud.Mint, 1.2f); } r.Loud -= dt; bool loud = r.Loud > 0 || r.Trip.Way.Dark(r.Trip.Gone) || Mathf.Abs(r.Trip.Other) < 420;
            if (r.GuardWait > 0) { r.GuardWait -= dt; if (r.GuardWait <= 0) { r.GuardWay = -r.GuardWay; r.Mark.Play("walk"); } } else { r.GuardZ += r.GuardWay * dt * 1.05f; if (r.GuardZ > 8.6f || r.GuardZ < -7.4f) { r.GuardZ = Mathf.Clamp(r.GuardZ, -7.4f, 8.6f); r.GuardWait = 2.4f; r.Mark.Play("idle"); } } r.Mark.transform.localPosition = new Vector3(Town.TrainAisle, EuroRail.FloorY, r.GuardZ); r.Mark.transform.localRotation = Quaternion.Slerp(r.Mark.transform.localRotation, Quaternion.Euler(0, r.GuardWay > 0 ? 0 : 180, 0), dt * 5);
            if (r.Busy) { r.Prog += dt / r.Need; if (You.Hands != null) You.Hands.Set(PocketPet.Gesture.Kind.Repair); if (!loud) r.Heat += dt * (r.GuardZ < -2 ? 0.75f : 0.38f); if (r.Say <= 0) { r.Say = 0.9f; Sfx("impactMetal_light_001", loud ? 0.25f : 0.6f); } } else r.Heat = Mathf.Max(0, r.Heat - dt * 0.12f); r.Say -= dt; if (r.Busy && !loud && r.Heat > 0.45f && r.Peek == 0) { r.Peek = 1; NpcLine(r.Mark, "What's that noise?", 2.2f); }
            if (r.Heat >= 1) { TrainCaught(r, "Hands where I can see them. Is that a DRILL?"); return; } if (r.Prog < 1) return; r.Got = true; Save.heat = Mathf.Min(100, Save.heat + 10); TrainPaid(r.Trip.To, 90000, true, "It's open. Close it again, slowly, and walk.");
        }

        void TrainPaid(string to, int pay, bool dirty, string say) { trainPay = to; trainPayOut = pay; trainPayDirty = dirty; Hud.Say(say, Hud.Mint, 4); Sfx("jingle_skill", 0.4f); Haptics.Hit(0.5f); TrainRunOver(); }

        /// On the platform somebody you've never seen takes it off your hands.
        void TrainPayDay(string city) { if (trainPay == "" || trainPay != city) return; trainPay = ""; if (trainPayDirty) DirtyEarn(trainPayOut); else Earn(trainPayOut, "For a silver case"); Toast("A stranger bumps into you in " + city + ". Your pocket's $" + trainPayOut.ToString("N0") + " heavier."); }

        // ---------- Ninety seconds ----------

        class TrainMark { public (Vector3 a, Vector3 b, string street) Lane; public int Stop, Track; public bool FromA; public string From; }
        TrainMark trainMark; (Vector3 a, Vector3 b, string street)? trainLane; bool trainLaneA; int trainMarkForce = -1;

        /// From a roof near a station: somebody's on the next train in. False if there's no station in the glass.
        bool TrainContract(Vector3 eye)
        {
            if (trainMark != null) { Toast("Vic: \"Watch the station. The train's not in yet.\""); return true; } var line = Abroad.Here != null && Abroad.Here.Built ? Abroad.Here.Line : null; if (line == null || line.Open || !EuroReady || EuroAboard || trainMarkForce == 0 || trainMarkForce < 0 && (Shooting || UnityEngine.Random.value > 0.6f)) return false;
            float best = 130 * 130; (Vector3 a, Vector3 b, string street) lane = default; int stop = -1; for (int s = 0; s < line.Count; s++) foreach (var l in lanes) { var mid = (l.a + l.b) / 2; float d = Mathf.Min(Flat(l.a - line.Stops[s].Front).sqrMagnitude, Flat(l.b - line.Stops[s].Front).sqrMagnitude); if (d < best && (mid - eye).magnitude > 40 && (l.b - l.a).magnitude > 12) { best = d; lane = l; stop = s; } } if (stop < 0) return false;
            int track = -1; float soon = 1e9f; for (int t = 0; t < 2; t++) { float in2 = Mathf.Repeat(line.LeavesIn(t, stop, euroTime) - EuroRail.Dwell, line.Round); if (euroDo[t].Stop != stop && in2 < soon) { soon = in2; track = t; } } if (track < 0) return false; if (soon > 24) euroTime += soon - 24; float a = Flat(lane.a - line.Stops[stop].Front).sqrMagnitude, b = Flat(lane.b - line.Stops[stop].Front).sqrMagnitude; var city = line.Goes[stop].Count > 0 ? line.Goes[stop][0] : line.Stops[stop].City;
            trainMark = new TrainMark { Lane = lane, Stop = stop, Track = track, FromA = a < b, From = city }; Sfx("ui_confirmation_002", 0.5f); Toast("Vic: \"Somebody's coming in on the next train, track " + (track + 1) + ". Once the doors open you've got ninety seconds, then there's a car waiting. Glass on " + lane.street + ".\""); return true;
        }

        void TrainMarkTick()
        {
            var m = trainMark; if (m == null) return; if (!Sniping || euroLine == null || m.Stop >= euroLine.Count) { trainMark = null; return; } var d = euroDo[m.Track]; if (d.Stop != m.Stop || d.Left > EuroRail.Dwell - 6) return;
            trainMark = null; trainLane = m.Lane; trainLaneA = m.FromA; contractCool = 0; try { TakeContract(); } finally { trainLane = null; }
        }
    }
}

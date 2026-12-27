using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Hangar Zero (level 7). The captain on the Ark's platform tells you where the Deep Line really ends. The black jet goes
    /// out after dark: her plate rises up a shaft, two leaves of lawn swing open beside the west runway and she taxies out.
    /// Bring her down on that runway again and roll to a stop, and she goes back under the grass by herself.
    public partial class Life
    {
        /// The jet isn't in her place: you have her, or they're building another one.
        bool JetAway => lentOut || Save.jetBackDay > Save.day;
        static Vector3 HatchAt => PocketPet.Town.HatchAt;
        const int DuskAt = 20 * 60, DawnAt = 5 * 60;
        bool JetNight => Save.minute >= DuskAt || Save.minute < DawnAt;
        /// The lift or the crew has her, not you.
        bool jetRide; bool jetComing, jetFlew, jetDayTold, jetDaySeen; float jetDay, jetStopped, jetToldWait, hangarChatAt;

        // ---------- Finding it ----------

        void CaptainTells(Workplace w)
        {
            string line = BeenTo(7) ? CaptainSmall[Save.zeroTalks++ % CaptainSmall.Length] : Save.zeroTold ? "Zero. The last light on the train's panel. Don't touch the saucer. Everybody touches the saucer." : "You look like someone who can keep their mouth shut. The line doesn't end at the bay. Ride to Zero. Tell them the captain sent you.";
            if (w.People.TryGetValue("captain6", out var who)) NpcLine(who, line, 5);
            if (Save.zeroTold || BeenTo(7)) return;
            Save.zeroTold = true; Sfx("jingle_skill", 0.5f); if (!Shooting) Save.Write();
            StartCoroutine(After(5.5f, () => Toast("There's a new light on the Deep Line's panel: Zero.")));
        }
        static readonly string[] CaptainSmall = { "I fly nights. I sleep in the Ark. I've not seen a Tuesday in years.", "She's faster than the jets upstairs and half as loud. Be gentle on the flare.", "If the tower asks, you're weather." };

        IEnumerator After(float seconds, Action then) { yield return new WaitForSeconds(seconds); then(); }

        IEnumerator ZeroIn()
        {
            if (garageRide) yield break;
            garageRide = true; PlanUnder(7); AirSounds.Under("latch", 0.8f); while (!UnderReady) yield return null;
            AirSounds.Under("door", 0.7f); WalkInto(under, under.St["metro"]); trainAt = null; garageRide = false; Arrived(7);
        }

        IEnumerator ZeroOut()
        {
            if (garageRide) yield break;
            garageRide = true; PlanStop("zero"); AirSounds.Under("latch", 0.8f); while (!DeepReady("zero")) yield return null;
            Save.deepStops |= 1 << DeepIndex("zero"); AirSounds.Under("door", 0.7f); WalkInto(farStop, farStop.St["way"]); garageRide = false;
        }

        // ---------- The floor ----------

        void WireHangar(Workplace w)
        {
            hangarChatAt = Time.time + 5; saucerOn = 0;
            w.St["metro"].Add(new Act { Name = "Go through to the Deep Line", Door = true, Minutes = 0, OnDone = l => l.StartCoroutine(l.ZeroOut()) });
            w.St["plate"].Add(new Act { Name = "Go up in the stone lift", Door = true, Dial = true, Minutes = 0, OnDone = l => l.StartCoroutine(l.TankUp()) });
            w.St["nightjar"].Add(new Act { Name = "Fly the Nightjar", Minutes = 0, Blocked = s => JetAway ? s.jetBackDay > s.day ? "They're building another one. It'll be here on day " + s.jetBackDay + "." : "She's out" : !JetNight ? "She only goes out in the dark. Come back after 8 PM." : s.wanted > 0 ? "Not with the police looking up" : null, OnDone = l => l.JetDial() });
            w.St["nightjar"].Add(new Act { Name = "Run a hand along the wing", Minutes = 1, Main = Need.Fun, Gain = 160, OnDone = l => l.Toast(new[] { "Cold, and a little rough, like a cat's tongue. That's what eats the radar.", "No rivets, no numbers, no flag. She was never here.", "Someone has drawn a tiny lizard inside the wheel bay. It's wearing goggles." }[l.Save.zeroTalks++ % 3]) });
            w.St["saucer"].Add(new Act { Name = "Sit in the chair", Minutes = 0, Blocked = s => saucerOn > 0 ? "It's awake" : null, OnDone = l => l.StartCoroutine(l.SaucerSit(w)) });
            w.St["starmap"].Add(new Act { Name = "Look at the map", Minutes = 1, Main = Need.Fun, Gain = 140, OnDone = l => l.Toast(new[] { "Ninety stars and one red one. The red one isn't ours. We're the small white one it's looking at.", "If you turn your head the map turns too. It's been waiting for somebody to stand here.", "There's a dotted line from the red star to Denver. It stops at the parking garage." }[l.Save.zeroTalks++ % 3]) });
            w.St["bench0"].Add(new Act { Name = "Look at what fell off it", Minutes = 1, Main = Need.Fun, Gain = 120, OnDone = l => l.Toast("Bin 4: a bolt that is always warm. Bin 7: \"do not whistle near this\". Bin 9 is empty, and the label says it wasn't yesterday.") });
            w.St["toaster"].Add(new Act { Name = "Make toast", Minutes = 5, Main = Need.Hunger, Gain = 260, Line = "Engine three. They think it's engine three.", Done = "Perfectly brown on both sides, before you put the bread in." });
            w.St["flightboard"].Add(new Act { Name = "Read the board", Minutes = 1, OnDone = l => l.Toast(l.Save.jetFlights == 0 ? "Tonight: NIGHTJAR. Pilot: a blank strip of tape and a pen on a string." : l.Save.jetFlights + (l.Save.jetFlights == 1 ? " flight" : " flights") + " under your name, " + l.Save.nightLoads + " loads brought in. Weather upstairs: whatever they were told.") });
            w.St["coffee7"].Add(new Act { Name = "Night shift coffee", Minutes = 8, Main = Need.Energy, Gain = 150, Prop = "mug", Line = "You could stand a wrench up in this." });
            w.St["crack"].Add(new Act { Name = "Squeeze into the crack", Minutes = 0, OnDone = l => l.StartCoroutine(l.CrackDown()) });
            w.St["crack"].Add(new Act { Name = "Listen to it", Minutes = 1, Main = Need.Fun, Gain = 80, OnDone = l => l.Toast(l.BeenTo(8) ? "Splashing. Somebody's in the pool." : "Warm air, in and out. It smells of hot stone and salad. Far below, somebody is humming.") });
            w.St["suits"].Add(new Act { Name = "Try a helmet on", Minutes = 1, Main = Need.Fun, Gain = 120, OnDone = l => l.Toast("It's your size. There's already a strip of tape on it with your initials.") });
            w.St["tower0"].Add(new Act { Name = "Listen to the tower", Minutes = 2, Main = Need.Fun, Gain = 100, OnDone = l => l.Toast(new[] { "\"Tower, did you see that?\" \"See what?\" \"...Never mind.\"", "\"Runway one six is closed for mowing.\" It's nearly midnight.", "\"That's the third weather balloon this week.\" \"Busy week for weather.\"" }[l.Save.zeroTalks++ % 3]) });
            w.St["trucklift"].Add(new Act { Name = "Drive up to the truck tunnel", Minutes = 0, Blocked = _ => truckCar == null ? "Nothing to drive. There's a steel shutter in the truck tunnel upstairs: bring your own car down." : null, OnDone = l => l.StartCoroutine(l.TruckUp()) });
        }

        static readonly Dictionary<string, string[]> HangarChat = new Dictionary<string, string[]>
        {
            ["captain"] = new[] { "Whatever you bring back, nobody stamps it.", "Up through the grass, left onto the runway, lights off until you're over the fence.", "She lands like she's late. Flaps early." },
            ["engineer1"] = new[] { "We took it apart once. It put itself back.", "The toaster's from the galley. Theirs, not ours." },
            ["engineer2"] = new[] { "Don't sit in the chair. Fine. Sit in the chair.", "It hums a different note on Thursdays." },
            ["loader"] = new[] { "Eight hundred a load, three loads. She doesn't even notice.", "Sign here. Now eat the form." },
            ["control"] = new[] { "Upstairs thinks this runway is closed for mowing.", "I've told them you're a flock of geese." },
        };

        void HangarPlayTick(float dt)
        {
            var w = under; var me = You.transform.position; w.LampTick(me, dt); if (saucerOn <= 0) w.SaucerWake(0, Time.time);
            if (Time.time < hangarChatAt || You.Current != null || Hud.Busy) return;
            Avatar near = null; float best = 4.2f; string key = null; foreach (var id in HangarChat.Keys) { if (!w.People.TryGetValue(id, out var a) || a == null) continue; float d = Flat(a.transform.position - me).magnitude; if (d < best) { best = d; near = a; key = id; } }
            if (near == null) { hangarChatAt = Time.time + 0.5f; return; } hangarChatAt = Time.time + 15; near.LookAt = You.Head; NpcLine(near, HangarChat[key][Save.zeroTalks++ % HangarChat[key].Length], 3.6f);
        }

        // ---------- The saucer ----------

        float saucerOn;

        /// You sit, it notices. The walls go away for as long as you stay; then it puts you back where you were.
        IEnumerator SaucerSit(Workplace w)
        {
            if (garageRide || saucerOn > 0) yield break;
            BeginUnderRide(); saucerOn = 0.001f; var cam = Rig.Cam.transform; Vector3 c0 = cam.position; var r0 = cam.rotation; BeltSeat(true); AirSounds.Under("saucer", 0.8f); bool first = Save.zeroChair == 0; Save.zeroChair++;
            float t = 0; bool said = false, said2 = false; const float Up = 5, Stay = 15, Down = 4; CanLetGo("Get up");
            while (t < Up + Stay + Down && ShopIn == w)
            {
                float dt = Mathf.Min(Time.deltaTime, 0.1f); t += dt; if (LetMeGo && t < Up + Stay) t = Up + Stay + Down * (1 - Mathf.InverseLerp(0, 1, saucerOn)); saucerOn = Mathf.Max(0.001f, t < Up ? Mathf.SmoothStep(0, 1, t / Up) : t < Up + Stay ? 1 : Mathf.SmoothStep(1, 0, (t - Up - Stay) / Down)); w.SaucerWake(saucerOn, Time.time); w.LampTick(You.transform.position, dt); AirSounds.Ride("saucer", saucerOn * 0.9f);
                var body = w.SaucerBody.rotation; var seat = w.SaucerSeat; SitHere(seat, body); FlyLooking(dt);
                // First over your shoulder, then your own eyes, and you can look round.
                float ease = Mathf.SmoothStep(0, 1, t / 1.4f), leave = Mathf.InverseLerp(Up + Stay + Down - 0.8f, Up + Stay + Down, t); var eye = seat + body * new Vector3(0, 0.98f, 0.12f); var look = body * Quaternion.Euler(-9 * saucerOn + flyLookUp, flyLook + Mathf.Sin(t * 0.35f) * 16 * saucerOn, 0);
                cam.SetPositionAndRotation(Vector3.Lerp(c0, eye, ease), Quaternion.Slerp(r0, look, ease)); Rig.Cam.fieldOfView = Mathf.Lerp(62, 74, saucerOn); Rig.Focus = seat; You.Look.gameObject.SetActive(ease < 0.6f || leave > 0.6f);
                if (!said && t > Up - 1) { said = true; Haptics.Hit(0.5f); Hud.Say(first ? "It isn't flying anywhere. It's showing you where it's from." : "Hello again.", Hud.Mint, 4); }
                if (!said2 && t > Up + Stay * 0.55f) { said2 = true; Hud.Say(first ? "There's a chair like this one, a long way off, and somebody's in it." : "The other chair is empty tonight.", Hud.Gold, 4); }
                yield return null;
            }
            saucerOn = 0; AirSounds.Ride("saucer", 0); You.Look.gameObject.SetActive(true); w.SaucerWake(0, Time.time);
            if (ShopIn == w) UnderStand(w, w.St["saucer"].Stand, 180); Save[Need.Fun] = Mathf.Min(100, Save[Need.Fun] + 30); bool whole = !LetMeGo; garageRide = false; if (first && whole) { Sfx("jingle_skill", 0.6f); Toast("You sat in it for twenty-four seconds. Your watch says four hours, and then it says it doesn't."); }
        }

        // ---------- Where to tonight ----------

        void JetDial()
        {
            if (Hud.Dial != null) return; int g = HalconesGood(); int load = g >= 0 ? NightCost(g) : 0; bool ran = Save.nightRunDay == NightOf;
            var items = new List<RadialDial.Item>
            {
                new RadialDial.Item { Label = "Night cargo", Icon = "luggage", Enabled = g >= 0 && !ran && Save.money + Save.dirty >= load, Tint = Shapes.Hex("#5E3FA8"),
                    Sub = g < 0 ? "Three loads for your own stash. You'd need to be dealing for this one." : ran ? "One run a night. The sky's not a highway." : Save.money + Save.dirty < load ? "You need $" + load.ToString("N0") + " up front." : NightBags * 3 + " " + Goods[g].name.ToLower() + " for $" + load.ToString("N0") + ": far more than a plane drop, and no customs.", Pick = () => StartCoroutine(JetUp(1, g)) },
                new RadialDial.Item { Label = "The Commission's crates", Icon = "briefcase", Enabled = !ran, Tint = Shapes.Hex("#8A6A30"), Sub = ran ? "One run a night. The sky's not a highway." : "Three crates, no questions. $" + CratePay.ToString("N0") + " for each one you bring in.", Pick = () => StartCoroutine(JetUp(2, -1)) },
                new RadialDial.Item { Label = "Just fly", Icon = "night-with-stars", Enabled = true, Tint = Shapes.Hex("#3A4353"), Sub = "No orders. Be back before the sun is.", Pick = () => StartCoroutine(JetUp(0, -1)) },
            };
            Hud.OpenDial("The Nightjar", items, new RadialDial.Options { Icon = "airplane", Text = "Up through the grass, out over the city, and back on the west runway." });
        }

        // ---------- Up ----------

        /// The camera on the plate, in the corner ahead of her left wing. The shafts all look the same from there.
        void PlateFrame(Vector3 plate, float yaw, float up)
        {
            var turn = Quaternion.Euler(0, yaw, 0); var at = plate + turn * new Vector3(6.7f, 1.9f, 8.3f); var to = plate + turn * new Vector3(-0.6f, 2.3f + up, 0.6f); var c = Rig.Cam.transform; c.SetPositionAndRotation(at, Quaternion.LookRotation(to - at)); Rig.Cam.fieldOfView = 66; Rig.Cam.nearClipPlane = 0.1f; Rig.Focus = plate;
        }

        static float BandShift(float v) => Mathf.Repeat(v, 6);

        IEnumerator JetUp(int cargo, int good)
        {
            var w = under; if (garageRide || w == null || w.UnderLevel != 7 || JetAway || !JetNight) yield break;
            BeginUnderRide(); StartCoroutine(BuildWay("undershaft")); float py = 0; var mid = w.O + Workplace.PlateMid; var nose = Vector3.forward * Workplace.JetAhead;
            yield return Walk(w.St["nightjar"].Stand, 3); AirSounds.Under("latch", 0.7f);
            var cam = Rig.Cam.transform; Vector3 c0 = cam.position; var r0 = cam.rotation; Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null; You.gameObject.SetActive(false);
            // The one on show is only a shape: the one you fly takes her place.
            w.JetLeaves(); var jet = Skylark.Build(transform, mid + nose, 0, null, false, true); jet.enabled = true; jet.Close(false); jet.Rpm = 0;
            yield return Over(1.1f, t => { PlateFrame(mid, 0, 0); Vector3 at = cam.position; var rot = cam.rotation; float e = Mathf.SmoothStep(0, 1, t); cam.SetPositionAndRotation(Vector3.Lerp(c0, at, e) + Vector3.up * Mathf.Sin(e * Mathf.PI) * 0.6f, Quaternion.Slerp(r0, rot, e)); jet.Rpm = 700 * t; });
            Hud.Say("Lights off. Going up.", Hud.Mint, 2.5f); AirSounds.Under("jetlift", 0.8f); float v = 0;
            void At(Vector3 plate) { jet.transform.position = plate + nose; PlateFrame(plate, 0, 0); }
            while (py < Workplace.HangarH + 9 || underWay == null || underWay.Unfinished)
            {
                float dt = Mathf.Min(Time.deltaTime, 0.1f), most = Workplace.HangarH + Workplace.JetShaftH - 9; v = Mathf.MoveTowards(v, py > most - 4 ? 0 : 3.4f, dt * 1.7f); py = Mathf.Min(py + v * dt, most); w.JetPlate.position = mid + Vector3.up * py; At(w.JetPlate.position); AirSounds.Ride("jetlift", v / 3.4f); w.LampTick(jet.transform.position, dt); yield return null;
            }
            // Same walls, same bands, somewhere else. The hangar is let go and the town comes back while she rises.
            NowIn(underWay); LeaveCarBelow(); Underground = false; TakeDown(ref under); underWay.SlideShaft(-BandShift(py - Workplace.HangarH)); float slid = -BandShift(py - Workplace.HangarH), gone = 0; var mid2 = underWay.JetPlate.position;
            while (gone < UnderRideLeast + 0.6f) { float dt = Mathf.Min(Time.deltaTime, 0.1f); gone += Time.deltaTime; v = Mathf.MoveTowards(v, 5, dt * 2); underWay.SlideShaft(-v * dt); slid -= v * dt; At(mid2); AirSounds.Ride("jetlift", 0.9f); yield return null; }
            // Under the grass: the same place on the wall again.
            float from = BandShift(-slid) - 12; MochiAway = false; ShopIn = airIn = null; Hall.In = null; Hall.FootY = ParkingGarage.FootY = 0; You.Grid = null; Rig.Bounds = Town.CamBounds; PocketPet.Town.HatchPlate.gameObject.SetActive(true); AirTraffic.Hold = true;
            var top = HatchAt; py = from; You.gameObject.SetActive(true); You.transform.position = top; jet.transform.position = top + nose + Vector3.up * py; TakeJet(jet); TakeDown(ref underWay); flyUi.gameObject.SetActive(false); AirSounds.Under("jethatch", 0.9f); float open = 0;
            while (py < 0)
            {
                float dt = Mathf.Min(Time.deltaTime, 0.1f); open = Mathf.MoveTowards(open, 1, dt / 2.2f); PocketPet.Town.OpenHatch(open); v = Mathf.MoveTowards(v, open < 0.8f && py > -7 ? 0.6f : Mathf.Clamp(-py * 1.6f, 0.35f, 4), dt * 5); py = Mathf.Min(0, py + v * dt);
                var plate = top + Vector3.up * py; PocketPet.Town.HatchPlate.position = plate; jet.transform.position = plate + nose; PlateFrame(plate, 0, Mathf.InverseLerp(-6, 0, py) * 1.2f); AirSounds.Ride("jetlift", v / 5); jet.Rpm = Mathf.Lerp(700, 900, open); yield return null;
            }
            AirSounds.Ride("jetlift", 0); yield return Over(0.5f, _ => PlateFrame(top, 0, 1.2f));
            // North off the plate and left onto the end of the runway, as the leaves come down behind her.
            var way = new List<Vector3> { top + nose }; Bend(way, top + nose, top + new Vector3(0, 0, 26), new Vector3(PocketPet.Town.SideW, 0, top.z + 14), new Vector3(PocketPet.Town.SideW, 0, top.z + 44)); bool shut = false; var from0 = cam.position; var rot0 = cam.rotation; float blend = 0;
            yield return Taxi(way, 9, f => { if (!shut && f > 0.5f) { shut = true; StartCoroutine(HatchShuts()); } blend = Mathf.MoveTowards(blend, 1, Time.deltaTime / 1.6f); FlyCamera(Mathf.Min(Time.deltaTime, 0.1f)); float e = Mathf.SmoothStep(0, 1, blend); if (e < 1) cam.SetPositionAndRotation(Vector3.Lerp(from0, cam.position, e), Quaternion.Slerp(rot0, cam.rotation, e)); });
            flyer.Park(flyer.Pos, 0); flyUi.gameObject.SetActive(true); flyLever.Set(0); flyLast = 9; flySince = 0; jetRide = false; garageRide = false; jetFlew = jetDayTold = jetDaySeen = false; jetDay = jetStopped = 0; Save.jetFlights++; flyGo = Strips().Count - 1;
            Hud.Say("Throttle up. She lifts off at " + Mathf.RoundToInt(flyer.LiftSpeed * FlightModel.ToKnots / 5) * 5 + " knots. Bring her back to this runway and stop.", Hud.Mint, 6); if (cargo > 0) NightBegins(cargo, good);
        }

        /// She's yours for the night. Whatever plane you own is put to one side.
        void TakeJet(Skylark jet)
        {
            TwinGone(); lentPlaneOut = planeOut; lentOut = true; planeOut = false; PlaneSolid(false); keptPlane = fieldPlane; if (keptPlane != null) keptPlane.gameObject.SetActive(false); if (fieldPlaneThing != null) fieldPlaneThing.gameObject.SetActive(false);
            fieldPlane = jet.transform; jetRide = true; Board(true);
        }

        /// A curve from one place to the next, as points about a meter apart.
        static void Bend(List<Vector3> on, Vector3 a, Vector3 b, Vector3 c, Vector3 d) { int n = Mathf.Max(6, Mathf.CeilToInt((b - a).magnitude + (c - b).magnitude + (d - c).magnitude)); for (int i = 1; i <= n; i++) on.Add(Bezier(a, b, c, d, i / (float)n)); }

        /// Rolls her along a line on the ground, slow in the bends, stopping at the end of it. each: how far along she is, 0 to 1.
        IEnumerator Taxi(List<Vector3> way, float most, Action<float> each)
        {
            var far = new float[way.Count]; for (int i = 1; i < way.Count; i++) far[i] = far[i - 1] + (way[i] - way[i - 1]).magnitude; float all = far[way.Count - 1], d = 0, v = 0; int at = 0;
            while (d < all - 0.05f && flyer != null && fieldPlane != null)
            {
                float dt = Mathf.Min(Time.deltaTime, 0.1f); while (at < way.Count - 2 && far[at + 1] < d) at++; var dir = way[at + 1] - way[at]; float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg, bend = Mathf.Abs(Mathf.DeltaAngle(flyer.Yaw, yaw));
                float want = Mathf.Min(bend > 6 ? Mathf.Min(most, 8) : most, Mathf.Sqrt(2 * 3.2f * (all - d)) + 0.25f); v = Mathf.MoveTowards(v, want, dt * (want < v ? 7 : 3)); d = Mathf.Min(all, d + v * dt); while (at < way.Count - 2 && far[at + 1] < d) at++;
                var p = Vector3.Lerp(way[at], way[at + 1], Mathf.InverseLerp(far[at], far[at + 1], d)); float was = flyer.Yaw; flyer.Yaw = Mathf.LerpAngle(flyer.Yaw, yaw, 1 - Mathf.Exp(-dt * 4)); flyer.Pos = p; flyer.V = v;
                fieldPlane.SetPositionAndRotation(p, Quaternion.Euler(0, flyer.Yaw, 0)); flySky.RollSpeed = v; flySky.NoseTurn = Mathf.Clamp(Mathf.DeltaAngle(was, flyer.Yaw) / Mathf.Max(dt, 0.001f) * 0.8f, -34, 34); flySky.Rpm = Mathf.Lerp(flySky.Rpm, v > want - 1 ? 900 : 1150, dt * 2); flySky.Beam(FlyDark > 0.35f); FlyEngine(dt); You.transform.position = p; if (flyAir != null) flyAir.Follow(p, dir.normalized * v);
                each?.Invoke(d / all); yield return null;
            }
            if (flyer != null) { flyer.V = 0; flySky.RollSpeed = flySky.NoseTurn = 0; }
        }

        IEnumerator HatchShuts()
        {
            var plate = PocketPet.Town.HatchPlate; AirSounds.Under("jethatch", 0.7f); yield return Over(1.4f, t => plate.position = HatchAt + Vector3.down * 9 * Mathf.SmoothStep(0, 1, t)); yield return Over(2.4f, t => PocketPet.Town.OpenHatch(1 - t)); if (!jetComing) plate.gameObject.SetActive(false);
        }

        // ---------- While she's out ----------

        void NightjarTick(float dt)
        {
            if (!PlaneDark || flyer == null || flyBail || flyCrashed) return; var f = flyer; if (flyAloft > 6) jetFlew = true;
            // Daylight. First somebody notices, then somebody rings.
            if (!JetNight && Save.minute < DuskAt && Save.minute > DawnAt + 50)
            {
                if (!jetDayTold) { jetDayTold = true; Hud.Say("The sun's coming up. Get her under the grass before somebody looks up.", Hud.Gold, 5); }
                if (!f.OnGround) jetDay += dt; if (jetDay > 75 && !jetDaySeen && Save.wanted < 2) { jetDaySeen = true; Save.wanted = 2; lostFor = 0; Toast("Somebody filmed a black triangle over the city. The police have a helicopter up.", true); }
            }
            if (!jetFlew || !f.OnGround || jetRide) { jetStopped = 0; return; }
            var p = f.Pos; bool here = Mathf.Abs(p.x - PocketPet.Town.SideW) < 48 && p.z > PocketPet.Town.SideS - 12 && p.z < PocketPet.Town.SideN + 40; if (!here || f.V > 4 || f.Lever > 0.06f) { jetStopped = 0; return; }
            jetStopped += dt; if (jetStopped < 0.7f) return;
            if (Save.wanted > 0) { if (Time.time > jetToldWait) { jetToldWait = Time.time + 12; Hud.Say("The hatch stays shut while the police can see you. Lose them first.", Hud.Coral, 4); } return; }
            StartCoroutine(JetIn());
        }

        // ---------- Down ----------

        IEnumerator JetIn()
        {
            if (jetRide || garageRide || !InPlane) yield break;
            jetRide = garageRide = jetComing = true; var jet = flySky; var top = HatchAt; var nose = Vector3.forward * Workplace.JetAhead; var plate = PocketPet.Town.HatchPlate; flyUi.gameObject.SetActive(false); flyer.FlapSetting = 0; flySky.FlapDegrees = 0; flyCockpit = false; jet.Close(false); jet.Legs = true; Hud.Say("Hands off. They've got her.", Hud.Mint, 3); StartCoroutine(BuildWay("undershaft"));
            // Down the runway, round at the bottom end, and up onto the plate from the south, so she always stands the same way.
            var p = flyer.Pos; p.y = 0; var way = new List<Vector3> { p }; var ahead = Quaternion.Euler(0, flyer.Yaw, 0) * Vector3.forward; float x = PocketPet.Town.SideW, turn = top.z - 30; var last = p;
            void To(Vector3 b, Vector3 c, Vector3 d) { Bend(way, last, b, c, d); last = d; }
            if (p.z < turn + 14) To(p + ahead * 16, new Vector3(top.x, 0, turn - 12), new Vector3(top.x, 0, turn + 8));
            else
            {
                if (ahead.z > -0.3f) { float side = p.x > x ? -1 : 1; To(p + ahead * 14, new Vector3(p.x + side * 16, 0, p.z + 14 + Mathf.Max(0, ahead.z) * 6), new Vector3(p.x + side * 16, 0, p.z - 2)); } else To(p + ahead * 8, new Vector3(x, 0, p.z - 14), new Vector3(x, 0, p.z - 22));
                if (last.z > turn + 24) To(Vector3.Lerp(last, new Vector3(x, 0, turn + 4), 0.33f), Vector3.Lerp(last, new Vector3(x, 0, turn + 4), 0.8f) + Vector3.right * 0.01f, new Vector3(x, 0, turn + 4));
                To(last + Vector3.back * 22, new Vector3(top.x, 0, turn - 20), new Vector3(top.x, 0, turn + 6));
            }
            To(Vector3.Lerp(last, top, 0.3f), Vector3.Lerp(last, top + nose, 0.7f), top + nose); bool opened = false; plate.gameObject.SetActive(true); plate.position = top + Vector3.down * 9; float gate = 0;
            yield return Taxi(way, 19, f => { float left = (flyer.Pos - top).magnitude; if (!opened && (left < 95 || f > 0.4f)) { opened = true; AirSounds.Under("jethatch", 0.9f); } if (opened) { gate = Mathf.MoveTowards(gate, 1, Time.deltaTime / 2.4f); PocketPet.Town.OpenHatch(gate); plate.position = top + Vector3.down * 9 * (1 - Mathf.SmoothStep(0, 1, gate)); } FlyCamera(Mathf.Min(Time.deltaTime, 0.1f)); });
            PocketPet.Town.OpenHatch(1); plate.position = top; var cam = Rig.Cam.transform; Vector3 c0 = cam.position; var r0 = cam.rotation; yield return Over(1.6f, t => { PlateFrame(top, 0, 1); float e = Mathf.SmoothStep(0, 1, t); cam.SetPositionAndRotation(Vector3.Lerp(c0, cam.position, e) + Vector3.up * Mathf.Sin(e * Mathf.PI) * 4, Quaternion.Slerp(r0, cam.rotation, e)); });
            while (underWay == null || underWay.Unfinished) yield return null;
            AirSounds.Under("jetlift", 0.7f); float py = 0, v = 0, shut = 1; bool first = Save.First("jetback");
            while (py > -11) { float dt = Mathf.Min(Time.deltaTime, 0.1f); v = Mathf.MoveTowards(v, 4, dt * 1.6f); py -= v * dt; plate.position = top + Vector3.up * py; jet.transform.position = plate.position + nose; if (py < -5.5f) { shut = Mathf.MoveTowards(shut, 0, dt / 1.1f); PocketPet.Town.OpenHatch(shut); } PlateFrame(plate.position, 0, Mathf.InverseLerp(-6, 0, py)); AirSounds.Ride("jetlift", v / 4); jet.Rpm = Mathf.Max(0, jet.Rpm - dt * 220); yield return null; }
            PocketPet.Town.OpenHatch(0); plate.gameObject.SetActive(false); jetComing = false; JetHanded(); Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null;
            NowIn(underWay); MochiAway = true; float slid = BandShift(-py); underWay.SlideShaft(slid); var mid2 = underWay.JetPlate.position; float gone = 0; Underground = true; PlanUnder(7); Workplace.JetGone = true;
            while (gone < UnderRideLeast || !UnderReady) { float dt = Mathf.Min(Time.deltaTime, 0.1f); gone += Time.deltaTime; underWay.SlideShaft(v * dt); slid += v * dt; jet.transform.position = mid2 + nose; PlateFrame(mid2, 0, 0); AirSounds.Ride("jetlift", 0.8f); yield return null; }
            var w = under; NowIn(w); var mid = w.O + Workplace.PlateMid; py = Workplace.HangarH + 12 - BandShift(slid);
            while (py > 0) { float dt = Mathf.Min(Time.deltaTime, 0.1f); v = Mathf.MoveTowards(v, Mathf.Clamp(py * 1.3f, 0.3f, 4), dt * 5); py = Mathf.Max(0, py - v * dt); w.JetPlate.position = mid + Vector3.up * py; jet.transform.position = w.JetPlate.position + nose; PlateFrame(w.JetPlate.position, 0, 0); AirSounds.Ride("jetlift", v / 4); w.LampTick(jet.transform.position, dt); yield return null; }
            AirSounds.Ride("jetlift", 0); AirSounds.Under("latch", 0.7f); yield return Over(0.5f, _ => PlateFrame(mid, 0, 0)); Destroy(jet.gameObject); w.StandJet(); TakeDown(ref underWay); You.gameObject.SetActive(true); UnderStand(w, w.St["nightjar"].Stand, 270);
            Workplace.JetGone = false; AirTraffic.Hold = false; jetRide = garageRide = false; Arrived(7); if (first) Toast("Nobody upstairs saw a thing. The board has your name on it now."); if (!Shooting) Save.Write();
        }

        /// Everything the flight had on, off again, with nobody getting out: she's already in the shaft.
        void JetHanded()
        {
            InPlane = false; flyCrashed = false; if (flyJob != null) flyJob.Down = true; EndJob(false); HurtOver(false); flySky.Beam(false); HideFlyHud(); PapiLights(false); FlyViewOff(); FlySounds(false); flyAir?.Close(); flyAir = null; fieldRoot.transform.position = Vector3.zero; fieldFlying = false; fieldNextTraffic = Time.time + 25; flyer = null; flySky = null; fieldPlane = null; jetRide = true;
            PutKestrelAway(); if (fieldPlane == null) return; PlaneSolid(true); if (planeOut) { planeAt = fieldPlane.position; planeAtYaw = fieldPlane.eulerAngles.y; PlaneSpot(planeAt, planeAtYaw); } else PlaneSpot(fieldPark, fieldParkYaw);
        }

        /// You left her somewhere else, in one piece or several.
        void JetHome() { jetRide = false; }

        /// The tower keeps the runway clear until you're nowhere near it.
        void JetHoldTick() { if (AirTraffic.Hold && !lentOut && !garageRide && (ShopIn != null || Flat(MePos - HatchAt).sqrMagnitude > 700 * 700)) AirTraffic.Hold = false; }
    }
}

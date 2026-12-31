using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Six jobs at the port and in Karsa before the battle: pictures nobody wanted taken, a ship that mustn't sail, a refinery on
    /// fire, a tanker full of fuel, a walk with people who smile too much, and the last helicopter out of the city.
    public partial class Life
    {
        class PicSpot { public string Name, Says; public Vector3 At; public float Into; public bool Got; }
        readonly List<PicSpot> pics = new List<PicSpot>(); readonly List<Vector3> portBurn = new List<Vector3>(); float portClock, portNext, fuelStop, fuelBurned; PassTruck fuelBlock; int fuelBags; Escort hale; Transform haleBoat; readonly List<Escort> strouds = new List<Escort>();
        Vector3 PortXZ(float x, float z) => CityStandAt(x, z, 4);
        static string Clock(float s) => Mathf.FloorToInt(Mathf.Max(0, s) / 60) + ":" + (Mathf.FloorToInt(Mathf.Max(0, s)) % 60).ToString("00");
        void Loudly(string who, string line) { jobLoud = true; karsaFightAt = Time.time; AllIn(); foreach (var f in foes.ToArray()) if (f.Active && f.Calm) Alert(f); Side(who, line, 2.8f); }

        void PortSetUp(int k)
        {
            passSaid = hurtLost = 0; passClock = 0; ridgeSaid = 0; portNext = Time.time + 12; pics.Clear(); portBurn.Clear(); fuelBlock = null; hale = null; haleBoat = null; strouds.Clear(); corvusPart = k == JobLast ? 0.5f : k >= JobGate ? 0.72f : 0;
            switch (k)
            {
                case JobPics:
                {
                    JobStart(200, 13, 0); pics.Add(new PicSpot { Name = "the black boxes", At = CT(112, 266) + Vector3.up * 1.6f, Into = 4.4f, Says = "Black containers. No numbers. A bird." }); pics.Add(new PicSpot { Name = "what's under the tarp", At = CT(146.8f, 292) + Vector3.up * 1.5f, Into = 3.6f, Says = "That's a missile. That's a missile on a truck." }); hale = NewEscort("Ms. Hale", "Casual2_Female", 1, 5, 103, 1, 128, 214); escorts.Add(hale); var c = NewEscort("The commander", "Casual_Bald", 3, 1, 106, 103, 129.8f, 215.4f); ArmyKit.Hat(c.B, ArmyKit.Scarf, "ScarfBlack"); escorts.Add(c); c.B.transform.rotation = Quaternion.LookRotation(Flat(hale.B.transform.position - c.B.transform.position)); hale.B.transform.rotation = Quaternion.LookRotation(Flat(c.B.transform.position - hale.B.transform.position)); pics.Add(new PicSpot { Name = "who she's meeting", At = hale.B.transform.position + Vector3.up * 1.4f, Says = "Ms. Hale, and the man whose face is on our wall. She's holding his arm." });
                    Guards(About(new Vector2(112, 266), 13), 3); Guards(About(new Vector2(146.8f, 292), 12), 3); Guards(About(new Vector2(128, 214), 10), 2); Guards(About(new Vector2(200, 34), 9), 2); HoldBack(200, 9); SetObjective(pics[2].At, "Photograph who she's meeting"); Side("Imani", "Three pictures. Stay off the road, use the yard. If you can hear them breathing you're close enough.", 4.2f); break;
                }
                case JobShip:
                    JobStart(164, 28, 300); Guards(new Rect(104, 104, 18, 100), 6); for (int i = 0; i < 3; i++) { var b = WarProps.Put("crate", tourLoose); b.SetPositionAndRotation(CT(94.8f, new[] { 126f, 153f, 180f }[i]) + Vector3.up * 4.2f, Quaternion.Euler(0, 90, 0)); b.localScale = Vector3.one * 0.82f; } portClock = 420; HoldBack(130, 92); SetObjective(CT(101.6f, 113), "Up the ladder onto the Halcyon"); Side("Dalton", "Seven minutes and she's gone. We'll hold the quay. You go up and look in the boxes.", 4); break;
                case JobValves:
                    JobStart(246, 179, 90); foreach (var p in new[] { new Vector2(266, 190), new Vector2(290, 166), new Vector2(300, 198), new Vector2(318, 176), new Vector2(334, 194), new Vector2(276, 206) }) { var at = CT(p.x, p.y); portBurn.Add(at); Flames.Burn(at + Vector3.up * 0.5f, 1.7f, 9999, false, tourLoose); } PassSmoke(CT(300, 186) + Vector3.up * 9); portClock = 150; Holders(new Rect(258, 176, 60, 34), 5); NextValve(); Side("Vance", "I'm not going to say be careful. I'm going to say be quick.", 3); break;
                case JobFuel: FuelSetUp(); break;
                case JobStroud:
                    JobStart(200, 14, 0); strouds.Add(InGray("Captain Stroud", "Casual2_Male", 1, 201.5f, 20)); for (int i = 0; i < 3; i++) strouds.Add(InGray("Corvus", new[] { "Casual_Male", "Casual3_Male", "Casual3_Female" }[i], 1 + i, 197 + i * 2.4f, 9)); SetObjective(CT(114, 205), "Walk the quay with Corvus"); NpcLine(strouds[0].B, "Harrow! Good boots. Stay close, it's a maze in there. We know the way.", 4); break;
                case JobLast: LastSetUp(); break;
                case JobGate: GateSetUp(); break;
                case JobPumps: PumpsSetUp(); break;
                case JobMole: MoleSetUp(); break;
            }
        }

        void PortRun(float dt, Vector3 me, int left)
        {
            RidgeTick(dt); if (drones.Count > 0) DronesMove(dt); int ground = OnTheGround; KarsaStragglers(ground); if (RidgeLeft > 0 && RidgeLeft <= 2 && ground == 0 && wavesComing == 0 && Time.time - karsaFightAt > 50) RidgeGo();
            switch (tourJob)
            {
                case JobPics: PicsTick(dt, me, ground); break;
                case JobShip: ShipTick(dt, me, ground); break;
                case JobValves: ValvesTick(dt, me, ground); break;
                case JobFuel: FuelTick(dt, me, ground); break;
                case JobStroud: StroudTick(dt, me, ground); break;
                case JobLast: LastTick(dt, me, ground); break;
                case JobGate: GateTick(dt, me, ground); break;
                case JobPumps: PumpsTick(dt, me, ground); break;
                case JobMole: MoleTick(dt, me, ground); break;
            }
        }

        // ---------- One: three pictures ----------

        void PicsTick(float dt, Vector3 me, int ground)
        {
            if (!jobLoud && ground > 0) { Loudly("Imani", "They've seen you. Take what you've got and take it fast!"); Wave(4); var h = pics[2]; if (!h.Got && jobStep == 0) { h.Got = true; hurtLost = 1; hale.B.gameObject.SetActive(false); escorts[1].B.gameObject.SetActive(false); Side("Boone", "The woman's gone. Car door. Did you hear a car door?", 2.8f); PicNext(); } }
            if (jobStep == 1) { JobText("Get the pictures out"); if (Flat(me - objective).magnitude < 7) JobOver(true, (hurtLost > 0 ? "Two pictures. Dalton holds them up to the light and then looks at the empty place on the table where the third one goes. \"It'll do,\" he says." : "Three pictures on the table, still wet. Dalton turns the one with the woman face down, and then, after a while, face up again.") + (jobLoud ? "" : "\n\nNobody down there knows. Tomorrow they'll open the same boxes, and laugh at the same jokes."), (jobLoud ? 0 : 1500) - hurtLost * 900); return; }
            int left = pics.FindAll(p => !p.Got).Count; if (left == 0) { JobTo(1); SetObjective(CT(200, 12), "Get the pictures out"); if (jobLoud) Wave(4); else Side("Dalton", "That's all three. Same way out. Don't run until somebody shouts.", 3); return; }
            PicSpot best = null; float at = 34; var eye = You.Head; var look = Rig.Cam.transform.forward; foreach (var p in pics) { if (p.Got) continue; var to = p.At - eye; float d = to.magnitude; if (d > at || Vector3.Dot(look, to / d) < 0.94f || !FightClear(eye, eye + to / d * Mathf.Max(0.5f, d - p.Into - 0.4f))) continue; at = d; best = p; }
            JobText(best != null ? "Hold still" : "Three pictures   " + left + " to go"); if (best != null) JobButton("camera", () => TakePic(best));
        }
        void TakePic(PicSpot p)
        {
            if (p.Got) return; p.Got = true; PlayClip(Resources.Load<AudioClip>("PocketPet/AirAudio/under_shutter_click"), 0.8f); Haptics.Hit(0.3f); Hud.Say(p.Says, Hud.Gold, 4); PicNext();
        }
        void PicNext() { PicSpot n = null; float near = 1e9f; foreach (var p in pics) if (!p.Got) { float d = Flat(p.At - You.transform.position).magnitude; if (d < near) { near = d; n = p; } } if (n != null) SetObjective(new Vector3(n.At.x, 0, n.At.z), "Photograph " + n.Name); }

        // ---------- Two: the Halcyon ----------

        static readonly float[] ShipBoxes = { 126, 153, 180 };
        static readonly string[] ShipFinds = { "Rifles, in hospital blankets. The label says HOSPITAL BLANKETS.", "Uniforms. New ones. They're ours. Every one of them says Harrow.", "Papers. A list of villages, and next to each one a number, and next to each number a price." };
        void ShipTick(float dt, Vector3 me, int ground)
        {
            bool up = me.y > 3 && OnTheShip(me); if (!jobLoud && (ground > 0 || up && JobSince > 20 && passSaid > 0)) { Loudly("Dalton", "There goes the quiet. Keep opening, we've got the quay!"); HighUp(me, 5, 90, p => OnTheShip(p) && Mathf.Abs(p.z - me.z) > 14); Wave(4); }
            if (jobStep < 2) { portClock -= dt; if (portClock < 60 && saidJob < 1) { saidJob = 1; Side("Imani", "Her engines just changed. You've got a minute.", 2.6f); PlayClip(CarSound.Clip("horn_3"), 0.5f); } if (portClock <= 0) { PlayClip(CarSound.Clip("horn_3"), 0.7f); JobOver(false, "She goes out very slowly, with all her lights on, like a hotel. On the wall at the end a man with a flag waves her through."); return; } }
            switch (jobStep)
            {
                case 0:
                    var box = CT(95.9f, ShipBoxes[Mathf.Min(passSaid, 2)]); JobText((up ? "Open the boxes on her deck   " + (3 - passSaid) + " left   " : "Up the ladder onto the Halcyon   ") + Clock(portClock)); if (objBeacon != null) objBeacon.transform.position = objective = up ? box + Vector3.up * 4.2f : CT(101.6f, Flat(me - CT(101.6f, 113)).magnitude < Flat(me - CT(101.6f, 166.5f)).magnitude ? 113 : 166.5f);
                    if (up && Flat(me - box).magnitude < 2.3f && HoldFor(dt, 1.7f, "scissors", null)) { Hud.Say(ShipFinds[passSaid], Hud.Gold, 4.2f); Bullets.Burst(box + Vector3.up * 4.9f, Vector3.up, Vector3.up, Bullets.Kind.Wood, 2); passSaid++; if (passSaid == 2 && jobLoud) Wave(3); if (passSaid == 3) { JobTo(1); SetObjective(CT(101.2f, 96), "A charge under the stern"); Side("Dalton", "Seen enough? So have I. Get off her and put something under her back end.", 3.4f); } }
                    break;
                case 1: JobText("A charge under the stern   " + Clock(portClock)); if (me.y < 2 && Flat(me - CT(101.2f, 96)).magnitude < 2.3f && HoldFor(dt, 1.8f, "bomb", null)) { var c = WarProps.Put("charge", tourLoose); c.SetPositionAndRotation(CT(99.3f, 96) + Vector3.up * 0.9f, Quaternion.Euler(0, 90, 0)); JobTo(2); SetObjective(CT(150, 60), "Get back from her"); if (jobLoud) Wave(4); else Loudly("Boone", "Somebody's counting heads down there. They're one box short. They KNOW."); } break;
                case 2: { float d = Flat(me - CT(96, 96)).magnitude; JobText(d > 38 ? "Blow it" : "Get back from her   " + Mathf.CeilToInt(38 - d) + " m"); if (d > 38) JobButton("bomb", ShipGoes); break; }
                case 3: JobText(ground > 0 ? "Get out of the gate   " + ground + " behind you" : "Get out of the gate"); if (Flat(me - CT(200, 14)).magnitude < 8) JobOver(true, "She doesn't sink. There isn't enough water under her. She just sits down on the bottom, a yard lower than she was, with her nose up, and burns until Thursday.\n\nImani has the papers inside her vest. She doesn't put them down to eat.", Mathf.RoundToInt(portClock) * 4); break;
            }
        }
        void ShipGoes()
        {
            if (jobStep != 2) return; JobTo(3); PlayClip(CarSound.Clip("horn_3"), 0.5f); StartCoroutine(ShipBlows()); SetObjective(CT(200, 14), "Get out of the gate"); foreach (var r in ridgeMen.ToArray()) if (r.F.Active && OnTheShip(r.At)) HitFoe(r.F, 400, r.At + Vector3.up); Wave(4);
        }
        IEnumerator ShipBlows() { foreach (var (z, y) in new[] { (96f, 0.5f), (108f, 6f), (128f, 5f), (152f, 5f) }) { if (!OnJob) yield break; var at = CT(92, z) + Vector3.up * y; Blow(at, 9, 160, false, 3); WarLight.Flash(at + Vector3.up * 5, 80, 60, 0.4f); Flames.Burn(at + Vector3.up * 0.8f, 2, 9999, false, tourLoose); yield return new WaitForSeconds(Random.Range(0.25f, 0.8f)); } PassSmoke(CT(90, 124) + Vector3.up * 9); }

        // ---------- Three: the valves ----------

        void NextValve() { if (passSaid < 3) SetObjective(TourPlace("valve" + passSaid).at, "Shut the " + new[] { "first", "second", "last" }[passSaid] + " valve"); }
        void ValvesTick(float dt, Vector3 me, int ground)
        {
            portClock -= dt; JobText("Shut the " + new[] { "first", "second", "last" }[Mathf.Min(passSaid, 2)] + " valve   " + Clock(portClock)); if (portClock <= 0) { StartCoroutine(TanksGo()); JobOver(false, "The tanks go one after the other, without hurrying. You can read by it in Karsa. It burns for nine days."); return; }
            foreach (var b in portBurn) if (Flat(me - b).magnitude < 2.6f && Time.time > fuelBurned) { fuelBurned = Time.time + 0.7f; lastShotFrom = b; hitPart = BodyParts.Part.Leg; Hurt(8, me + Vector3.up); }
            if (Time.time > portNext) { portNext = Time.time + Random.Range(7f, 14f); var b = portBurn[Random.Range(0, portBurn.Count)] + Vector3.up * 5; if (Flat(b - me).magnitude > 11) { Flames.Blast(b, 2.4f, 0); WarLight.Flash(b, 40, 34, 0.3f); Sfx("blast_b", 0.5f); Jar(5); } }
            if (portClock < 40 && saidJob < passSaid + 1) { saidJob = passSaid + 1; Side("Vance", new[] { "The paint's coming off that tank. The PAINT is coming off it.", "Thirty seconds! Turn it! TURN it!", "It's whistling. Why's it whistling?" }[Mathf.Min(passSaid, 2)], 2.6f); }
            var at = TourPlace("valve" + passSaid).at; if (Flat(me - at).magnitude < 3 && HoldFor(dt, 3, "wrench", null)) { passSaid++; portClock += 35; Sfx("metal_hit", 0.7f); Bullets.Burst(at + Vector3.up, Vector3.up, Vector3.up, Bullets.Kind.Metal, 2); if (passSaid >= 3) { JobOver(true, "It doesn't go out. It just stops being bigger. Boone sits down on a pipe, and gets up again very quickly, because the pipe's hot.\n\nNobody has eyebrows. Vance draws some on him with a marker.", Mathf.RoundToInt(portClock) * 12); return; } Wave(2 + passSaid); if (passSaid == 1) HighUp(You.transform.position, 2, 80, _ => true); NextValve(); }
        }
        IEnumerator TanksGo() { for (int i = 0; i < 4 && OnJob; i++) { var at = CT(268 + i * 19, 268 + i % 2 * 36) + Vector3.up * 6; Flames.Blast(at, 7, 0); WarLight.Flash(at + Vector3.up * 6, 120, 80, 0.6f); Sfx("blast", 1); Jar(12); yield return new WaitForSeconds(0.6f); } }

        // ---------- Four: the fuel run ----------

        void FuelSetUp()
        {
            float s = RoadFar(CT(114, 338)); var (at, way) = RoadAt(s); JobStart(114, 336, 180); truck = SpawnRig("ram", 0, at, Quaternion.LookRotation(-way).eulerAngles.y); armor.Remove(truck); DressTruck(); WarProps.Put("tankload", truck.Root); truckFlat = false; truckJolt = 0; looseCars.Clear(); truckHp = 420; truckGunAt = truckGunRest = 0; truckTwo = null; NewTruckSound(); SquadAway(); GetInTruck();
            fuelStop = RoadFar(CT(236, 150)) + Random.Range(-14f, 14f); SetObjective(CT(200, 12), "Take the fuel out of the south gate"); Radio("Dalton", "I'm on the gun. You're sitting on six thousand liters, so drive like it's soup.", 4);
        }

        void FuelTick(float dt, Vector3 me, int ground)
        {
            if (truck == null) return; LooseCarsTick(dt); if (lakeRide) { RideTruck(dt); GunOnTheRoof(dt); } float s = RoadFar(truck.Pos); int fuel = Mathf.Clamp(Mathf.CeilToInt(truckHp / 4.2f), 0, 100);
            float[] when = { RoadFar(CT(114, 262)), RoadFar(CT(170, 223)), RoadFar(CT(222, 76)) }; if (waveJob < 3 && s < when[waveJob]) { waveJob++; HighUp(truck.Pos, 2 + waveJob, 80, _ => true); Wave(3 + waveJob, 30, 80); Radio(new[] { "Dalton", "Imani", "Dalton" }[waveJob - 1], new[] { "Contact left! Keep rolling! KEEP ROLLING!", "They're up on the containers. They're shooting at the TANK.", "Last corner! They've had all day to get ready for this one!" }[waveJob - 1], 2.8f); }
            if (fuelBlock == null && jobStep == 0 && s < fuelStop + 52) { fuelBlock = NewPassTruck("Across the road", fuelStop, false); fuelBlock.T.rotation *= Quaternion.Euler(0, 84, 0); fuelBags = bags.Count; PassBlock(fuelBlock.T.position, fuelBlock.T.eulerAngles.y, 2.4f, 5, 2.1f); }
            if (jobStep == 0 && fuelBlock != null && Flat(truck.Pos - fuelBlock.T.position).magnitude < 24) { JobTo(1); SetObjective(fuelBlock.T.position, "Get that truck out of the road"); HighUp(truck.Pos, 3, 80, _ => true); Wave(4, 28, 70); Radio("Dalton", "There's a truck across the road. That didn't park itself. Get out and move it, I'll cover you!", 3.2f); }
            if (jobStep == 1)
            {
                if (lakeRide) { JobText("Stop, and move that truck   fuel " + fuel + "%"); if (Mathf.Abs(truck.Speed) < 1.4f) JobButton("door", OutOfTheTruck); }
                else { JobText("Move that truck   fuel " + fuel + "%"); var p = fuelBlock.T.position; if (Flat(me - p).magnitude < 4.6f && HoldFor(dt, 2.8f, "delivery-truck", null)) { BlocksGone(fuelBags); var side = fuelBlock.T.forward; float w = karsa.Grid.Stand(p + side * 6.5f, 0.6f) ? 1 : -1; fuelBlock.T.position = p + side * w * 5.4f; JobTo(2); SetObjective(truck.Pos, "Back in the truck"); Sfx("impactPlate_light_000", 0.8f); Radio("Boone", "It rolls! Who leaves it in NEUTRAL?", 2.4f); } } return;
            }
            if (!lakeRide) { JobText("Back in the truck   fuel " + fuel + "%"); if (Flat(me - truck.Pos).magnitude < 4.6f) JobButton("delivery-truck", () => { BackInTheTruck(); SetObjective(CT(200, 12), "Take the fuel out of the south gate"); }); return; }
            JobText("Out of the south gate   fuel " + fuel + "%"); if (jobStep != 1 && Mathf.Abs(truck.Speed) < 1 && JobSince > 6 && ground > 0) JobButton("door", OutOfTheTruck); if (Flat(truck.Pos - CT(200, 12)).magnitude < 13) { truck.Speed = Mathf.MoveTowards(truck.Speed, 0, dt * 14); if (Mathf.Abs(truck.Speed) < 1) JobOver(true, (fuel > 75 ? "There's a drip, one, from a hole the size of a pencil. Boone puts his finger in it and stands there, very proud, for forty minutes." : "It leaks from nine places. They put a bucket under every one of them and the nurses carry the buckets in.") + "\n\nAt eight the lights come on in the hospital, a floor at a time.", (fuel - 60) * 45); }
        }

        // ---------- Five: side by side ----------

        static readonly Vector2[] StroudWay = { new Vector2(200, 30), new Vector2(190, 58), new Vector2(134, 80), new Vector2(114, 100), new Vector2(114, 150), new Vector2(114, 205) };
        static readonly (int who, string line)[] StroudTalk =
        {
            (0, "Three times what you make. Did she tell you that? Three times. And dental."), (1, "They walk well. They don't look at the windows, though. They look at us."), (0, "You were in the pass, weren't you? Shame about Varga. He was cheap."), (2, "Does anybody else feel like the fourth guy at a dinner for three?"), (0, "Pretty, isn't it? The sea. You forget it's there, with all this in front of it."),
        };
        void StroudTick(float dt, Vector3 me, int ground)
        {
            var s = strouds.Count > 0 ? strouds[0] : null;
            if (jobStep == 0)
            {
                int at = Mathf.Min(waveJob, StroudWay.Length - 1); JobText("Walk the quay with Corvus"); lakeNoGun = false; if (Flat(me - s.B.transform.position).magnitude < 15) { if (Lead(s, CityStandAt(StroudWay[at].x, StroudWay[at].y, 4), 2.1f, dt, 1.2f) && waveJob < StroudWay.Length) waveJob++; } else s.B.Play("idle", false, true); for (int i = 1; i < strouds.Count; i++) Follow(strouds[i], i + 1, dt, false);
                if (passSaid < StroudTalk.Length && JobSince > 8 + passSaid * 12) { var (who, line) = StroudTalk[passSaid++]; if (who == 0) NpcLine(s.B, line, 4); else Side(who == 1 ? "Imani" : "Boone", line, 3.4f); }
                if (waveJob >= StroudWay.Length - 1 && Save.passEnd == 1 && saidJob < 1) { saidJob = 1; Side("Imani", "Count the ones behind us. There were three. I can hear two. Get near something thick.", 4); }
                if (waveJob >= StroudWay.Length) { JobTo(1); if (Save.corvusSaid == 1) StroudAsks(); else StartCoroutine(StroudTurns()); }
                return;
            }
            if (jobStep == 2)
            {
                bool boss = foes.Exists(f => f.Active && f.Body != null && f.Body.name == "Captain Stroud"); float[] at = { 9, 30, 58 }; if (waveJob < 3 && JobSince > at[waveJob]) { waveJob++; Wave(3 + waveJob, 30, 80); if (waveJob == 2) HighUp(me, 3, 80, _ => true); Side(new[] { "Dalton", "Vance", "Boone" }[waveJob - 1], new[] { "All of them! It's ALL of them!", "They shot at the bandage bag! Who shoots at a bandage bag?", "I KNEW it! I knew it at the boots!" }[waveJob - 1], 2.8f); }
                JobText("They've turned on you   " + (ground + RidgeLeft) + " left"); if (waveJob >= 3 && ground == 0 && wavesComing == 0 && JobSince > 64) { if (RidgeLeft > 0) RidgeGo(); JobTo(3); SetObjective(CityStandAt(157, 248, 5), "Into the shed, and shut the door"); Side("Dalton", "That's the first lot. There's a second lot. The big shed, NOW.", 3); }
                return;
            }
            if (jobStep == 3) { JobText("Into the shed, and shut the door"); if (Flat(me - objective).magnitude < 5) JobOver(true, "You sit in the dark behind a wall of onions until the trucks have gone past. Eleven trucks. Every one of them has a bird on the door.\n\n\"Well,\" Dalton says, in the end. \"Now we know who we work for.\" Nobody laughs, and then everybody does.", 0); }
        }

        IEnumerator StroudTurns()
        {
            var s = strouds[0]; if (objBeacon != null) objBeacon.SetActive(false); JobText("..."); NpcLine(s.B, "This is a good spot. I'm sorry. I really did like the boots.", 3.4f); yield return new WaitForSeconds(Save.passEnd == 1 ? 4.6f : 2.7f); if (!OnJob || tourJob != JobStroud || jobEnding) yield break;
            corvusPart = 1; jobLoud = true; karsaFightAt = Time.time; for (int i = 0; i < strouds.Count; i++) { var e = strouds[i]; if (e.B == null) continue; var f = Corvus(e.B.transform.position, false, i == 0 ? 170 : 70); f.Body.transform.rotation = e.B.transform.rotation; if (i == 0) f.Body.name = "Captain Stroud"; f.NextShot = Time.time + (Save.passEnd == 1 ? 1.4f : 0.6f) + i * 0.25f; Destroy(e.B.gameObject); escorts.Remove(e); } strouds.Clear(); waveJob = 0; JobTo(2);
            HighUp(You.transform.position, 3, 80, _ => true); Side("Vance", "THEY'RE SHOOTING AT US! CORVUS IS SHOOTING AT US!", 2.8f);
        }

        void StroudAsks() => Hud.OpenDial("Captain Stroud", new List<RadialDial.Item>
        {
            new RadialDial.Item { Label = "Stand with your people", Icon = "shield", Sub = "He's got three behind you and more on the boxes", Pick = () => { Save.corvusSaid = 2; foreach (var h in OnPayroll) Trusts(h, 8); StartCoroutine(StroudTurns()); } },
            new RadialDial.Item { Label = "Walk away", Icon = "money-bag", Tag = "$30,000", Sub = "Tell them it's a trap, and that you don't know how you know", Pick = () => { Earn(30000, "Corvus Holdings"); foreach (var h in OnPayroll) Trusts(h, -18); JobOver(true, "You say \"back,\" and they come back, all of them, without asking. Nobody shoots. Stroud lifts one hand, like somebody saying goodnight.\n\nIn the truck Imani looks at you the whole way. She doesn't say it. It would be better if she said it.", -TourJobs[JobStroud].Bonus); } },
        }, new RadialDial.Options { Icon = "handshake", MustPick = true, Text = "He's stopped walking. He says it quietly, so only you can hear.\n\n\"Ms. Hale remembers an envelope. She'd like to put another one next to it. All you have to do is take your people home, now, and be surprised tomorrow.\"" });

        // ---------- Six: the last helicopter ----------

        static readonly (string name, string model, int skin, int hair, int top, int bottom)[] LastPeople = { ("Mr. Alder", "Casual2_Male", 1, 3, 103, 1), ("Nadia", "Casual2_Female", 4, 2, 0, 4), ("Yusuf", "Casual_Bald", 4, 1, 8, 4), ("Leila", "Casual3_Female", 3, 4, 9, 2), ("Mr. Haddad", "Casual_Male", 3, 5, 5, 1), ("Ines", "Casual2_Female", 2, 6, 11, 4) };
        static readonly Vector2 LastSquare = new Vector2(180.5f, 155); int lastTrip, lastGone; float lastNext;
        void LastSetUp()
        {
            JobStart(262, 32, 0); for (int i = 0; i < LastPeople.Length; i++) { var p = LastPeople[i]; escorts.Add(NewEscort(p.name, p.model, p.skin, p.hair, p.top, p.bottom, 261 + i % 3 * 1.6f, 27 - i / 3 * 1.6f)); } lastTrip = lastGone = 0; lastNext = Time.time + 9; PassSmoke(CT(214, 210) + Vector3.up * 8); SetObjective(CT(LastSquare.x, LastSquare.y), "Walk them to the clock tower square"); Side("Dalton", "Six people, one square, three trips. Everybody else in this city is going the other way.", 4);
        }
        List<Escort> LastHere => escorts.FindAll(e => !e.Down && e.Hp > 0);
        void LastTick(float dt, Vector3 me, int ground)
        {
            var at = CT(LastSquare.x, LastSquare.y); var here = LastHere;
            // The city going, all round you and never quite on top of you.
            if (Time.time > lastNext) { lastNext = Time.time + Random.Range(6f, 13f); for (int i = 0; i < 24; i++) { var o = Random.insideUnitCircle.normalized * Random.Range(17f, 38f); var p = me + new Vector3(o.x, 0, o.y); if (!WalkableHere(p) || Flat(p - at).magnitude < 13 || here.Exists(e => Flat(e.B.transform.position - p).magnitude < 9)) continue; StartCoroutine(TheirShell(p, 40)); break; } }
            foreach (var e in here) { if (foes.Exists(f => f.Team == 2 && f.Active && !f.Calm && Flat(f.Pos - e.B.transform.position).magnitude < 6)) e.Hp -= dt * 11; if (e.Hp <= 0) { hurtLost++; WoundPose.Off(e.B); e.B.Play("death", true); Gore.Pool(e.B, 0.8f); Side("Vance", e.B.name + " is down. Don't look at it. Keep the others moving!", 2.8f); } }
            if (here.Count == 0 && lastGone == 0) { JobOver(false, "Kite comes in and waits, with the door open and nobody to put in it. After a while he takes off again, light."); return; }
            switch (jobStep)
            {
                case 0:
                    JobText("Walk them to the clock tower square   " + here.Count + " with you"); for (int i = 0; i < here.Count; i++) Follow(here[i], i, dt); if (waveJob < 3 && JobSince > 14 + waveJob * 30) { waveJob++; CityPatrol(me); Side(new[] { "Imani", "Boone", "Dalton" }[waveJob - 1], new[] { "They're in the next street. They're not even hiding.", "Whose flag is that? That was OUR corner!", "Don't stop for it! The square, the square!" }[waveJob - 1], 2.6f); }
                    if (Flat(me - at).magnitude < 12 && here.TrueForAll(e => Flat(e.B.transform.position - at).magnitude < 20)) { JobTo(1); waveJob = 0; portClock = 34; karsaFightAt = Time.time; CityPatrol(me); Radio("Kite", "Two-One, Kite. I can take two at a time. She's heavy and I'm not young. Thirty seconds.", 3.6f); SetObjective(at, "Hold the square"); } break;
                case 1:
                    portClock -= dt; for (int i = 0; i < here.Count; i++) { var e = here[i]; if (Lead(e, at + Quaternion.Euler(0, 150 + i * 24, 0) * Vector3.forward * 10, 2.4f, dt, 1)) { var w = WoundPose.On(e.B); w.Now = WoundPose.Shape.Kneel; w.Arms = WoundPose.Hands.Head; } }
                    JobText("Hold the square   " + (portClock > 0 ? "Kite in " + Mathf.CeilToInt(portClock) + " s" : "Kite is coming down")); if (portClock <= 11 && passSaid == lastTrip) { passSaid++; StartCoroutine(KiteLands(at, 0)); CityPatrol(me); } if (kiteIn) { JobTo(2); foreach (var e in here) { var w = WoundPose.On(e.B); w.Now = WoundPose.Shape.None; w.Arms = WoundPose.Hands.Free; } } break;
                case 2:
                    if (here.Count == 2 && lastTrip == 2) { LastAsks(here[0], here[1]); JobTo(3); break; } JobText("Get them on board"); int on = Mathf.Min(2, here.Count); bool all = true; for (int i = 0; i < here.Count; i++) if (i < on) { if (Lead(here[i], at, 4.2f, dt, 3.2f)) { here[i].Down = true; here[i].B.gameObject.SetActive(false); lastGone++; saidJob = lastGone; } else all = false; }
                    if (all || JobSince > 16) { foreach (var e in here.GetRange(0, on)) if (!e.Down) { e.Down = true; e.B.gameObject.SetActive(false); lastGone++; } lastTrip++; StartCoroutine(KiteGoes()); if (LastHere.Count == 0) { LastOver(null, true); break; } JobTo(1); portClock = 40; CityPatrol(me); if (lastTrip == 2) CityPatrol(me); Side("Dalton", lastTrip == 1 ? "Two out! He's coming back. He said he's coming back." : "Four out! Last one! Hold what you've got!", 2.8f); } break;
                case 4: JobText("Walk out of the city"); foreach (var e in here) Follow(e, 0, dt); if (JobSince > 10 && waveJob < 9) { waveJob = 9; CityPatrol(me); CityPatrol(me); } if (Flat(me - objective).magnitude < 7) LastOver(null, false); break;
            }
        }
        IEnumerator KiteGoes()
        {
            int trip = ++kiteTrip; kiteIn = false; if (kite == null) yield break; var from = kite.position; float yaw = kite.eulerAngles.y; var f = Quaternion.Euler(0, yaw, 0) * Vector3.forward; for (float t = 0; t < 8 && kite != null && trip == kiteTrip; t += Time.deltaTime) { float k = t / 8; kite.SetPositionAndRotation(from + Vector3.up * (Mathf.SmoothStep(0, 1, Mathf.Clamp01(k * 1.5f)) * 46) + f * k * k * 160, Quaternion.Euler(Mathf.Lerp(-3, 12, Mathf.Clamp01(k * 2)), yaw, Mathf.Sin(t) * 3)); if (kiteRotor != null) kiteRotor.Rotate(0, 1200 * Time.deltaTime, 0, Space.Self); if (kiteTail != null) kiteTail.Rotate(1500 * Time.deltaTime, 0, 0, Space.Self); yield return null; }
            if (kite != null && trip == kiteTrip) { kiteSound.Stop(); kite.gameObject.SetActive(false); }
        }

        void LastAsks(Escort a, Escort b)
        {
            void Away(Escort who, bool walk) { who.Down = true; who.B.gameObject.SetActive(false); lastGone++; lastTrip++; }
            Hud.OpenDial("One seat short", new List<RadialDial.Item>
            {
                new RadialDial.Item { Label = "Take both of them", Icon = "man-running", Sub = "Give them your seat. You and the squad walk out, all the way back to the gate", Pick = () => { Away(a, true); b.Down = true; b.B.gameObject.SetActive(false); lastGone++; StartCoroutine(KiteGoes()); foreach (var h in OnPayroll) Trusts(h, 6); JobTo(4); waveJob = 0; karsaFightAt = Time.time; SetObjective(CityStandAt(180, 8, 4), "Walk out of the city"); Side("Boone", "Did you just give away my SEAT? No, it's fine. I like walking. I LOVE walking.", 3.4f); } },
                new RadialDial.Item { Label = a.B.name, Icon = "briefcase", Sub = "He's older, he can't run, and he'd never ask", Pick = () => { Away(a, false); LastOver(b, true); } },
                new RadialDial.Item { Label = b.B.name, Icon = "red-heart", Sub = "She's already said the other one should go", Pick = () => { Away(b, false); LastOver(a, true); } },
            }, new RadialDial.Options { Icon = "helicopter", MustPick = true, Text = "Kite holds up one finger. One. He's got holes in him and he's carrying five already, with you.\n\nThere are two of them left. They've both understood. Neither of them says anything." });
        }

        void LastOver(Escort stays, bool flown)
        {
            Save.cityFell = true; for (int k = 0; k < CityPlaces.Length; k++) if (CityCenter(k).y > 150) Save.karsaTaken &= ~(1 << k); string end = stays != null ? stays.B.name + " stands in the square with one hand up, and gets smaller. Somebody says they'll have gone down to the river, there are boats on the river. Nobody asks who told them that." : flown ? "From up there you can see all of it: the market, the long street, the school. The clock on the tower has stopped, or it's just that late." : "It takes two hours. People are walking the same way, with mattresses, with birds in cages, with a sewing machine. Boone carries the sewing machine.";
            JobOver(true, end + "\n\nThe north half of Karsa is gone. The gate's still ours. So is the kettle.", lastGone * 450 - hurtLost * 900);
        }
    }
}

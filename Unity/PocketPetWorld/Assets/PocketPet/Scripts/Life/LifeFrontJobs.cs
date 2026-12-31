using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Six jobs in Sorvin, and they're yours: people in a bread queue and a train that won't wait, a duel from the top of the grain
    /// elevator, their trench in the dark, a cellar full of men flying drones, the crossing with a tank coming down it, and the
    /// three guns that have been shelling the town since October.
    public partial class Life
    {
        float frontClock, frontNext; int frontAt; readonly List<Transform> frontGuns = new List<Transform>(); readonly List<int> gunsOff = new List<int>();
        /// How deep the ground is there: 0 in the street, more than a metre down in a trench.
        float Depth(Vector3 p) => OnFront && p.y < 0.3f ? SandFeet.Ground(Flat(p)) : 0;
        /// In a trench up to your chest, where a shell only gets you if it lands in it.
        bool DugIn => Depth(You.transform.position) < -0.8f;

        void FrontSetUp(int k)
        {
            passSaid = hurtLost = 0; passClock = 0; ridgeSaid = 0; corvusPart = 1; frontClock = frontNext = 0; frontAt = 0; frontShell = Time.time + 12; gunsOff.Clear(); frontGuns.Clear();
            switch (k)
            {
                case JobBread:
                    JobStart(180, 20, 0); for (int i = 0; i < 5; i++) { var e = NewEscort(new[] { "Vera", "The baker", "Anya", "Old Pavel", "The conductor" }[i], new[] { "Casual2_Female", "Casual_Bald", "Casual3_Female", "Casual_Bald", "Casual2_Male" }[i], new[] { 0, 1, 0, 0, 1 }[i], 1 + i, new[] { 0, 9, 5, 11, 4 }[i], new[] { 2, 4, 1, 2, 4 }[i], 181.5f + i * 1.7f, 101.6f - i % 2 * 0.8f); e.B.transform.rotation = Quaternion.Euler(0, 270, 0); escorts.Add(e); }
                    SetObjective(CT(183, 100), "Get to the people in the bread queue"); frontClock = 210; HighUp(CT(182, 100), 2, 120, p => p.z - CT(0, 0).z < 160); Side("Dalton", "The last train goes in three and a half minutes, and there are five people standing in a line for bread. They won't leave the line. Go and make them.", 4.6f); break;
                case JobTower:
                    JobStart(120, 118, 270); HoldBack(152, 92); frontAt = 0; NextGlint(); SetObjective(CT(63.6f, 138), "Climb the grain elevator"); Side("Imani", "He's shot nine people from somewhere out there. There's a ladder up the elevator. From the top you can see everything he can.", 4.6f); break;
                case JobLine:
                    JobStart(160, 194, 0); BelowUs(new Rect(118, 278, 24, 10), 3, true); BelowUs(new Rect(178, 278, 32, 9), 4, true); BelowUs(new Rect(236, 278, 22, 10), 3, true); HoldBack(158, 192); SetObjective(TourPlace("sap").at, "Down the old sap, as close as it goes");
                    Side("Vance", "Through our wire by the road, into the sap. After that it's a hundred feet of nothing, on your belly. When a light goes up, don't move.", 4.6f); break;
                case JobBuzz:
                    JobStart(238, 206, 0); SetObjective(CT(262, 262), "Cross the field to the farm"); passClock = Random.Range(8f, 14); Side("Boone", "If it hums, shoot it. If it stops humming, run.", 3.2f); break;
                case JobCross:
                    JobStart(184, 196, 0); bagsLeft = 5; minesLeft = 4; SetObjective(You.transform.position, "Make it ready"); if (objBeacon != null) objBeacon.SetActive(false); Side("Dalton", "They're coming down that road at first light, all of them. Bags where you want to stand, mines where you don't. The trench is the best friend you've got.", 4.6f); break;
                case JobBigGuns:
                    JobStart(10, 122, 0); Guards(new Rect(20, 268, 20, 16), 2); Guards(new Rect(232, 304, 30, 20), 4); Guards(new Rect(290, 294, 36, 24), 6); foreach (var p in new[] { new Vector2(296, 306), new Vector2(308, 304), new Vector2(320, 307) }) { var t = new GameObject("A gun").transform; t.SetParent(tourLoose, false); t.position = CT(p.x, p.y); frontGuns.Add(t); }
                    frontNext = Time.time + 9; SetObjective(TourPlace("wood").at, "Round them, through the west wood"); Side("Imani", "Nobody watches the wood. Two men, maybe. Stay in the trees until you're behind their line, and then follow the noise.", 4.6f); break;
            }
        }

        void FrontRun(float dt, Vector3 me, int left)
        {
            RidgeTick(dt); if (drones.Count > 0) DronesMove(dt); int ground = OnTheGround; KarsaStragglers(ground); if (RidgeLeft > 0 && RidgeLeft <= 2 && ground == 0 && wavesComing == 0 && Time.time - karsaFightAt > 60) RidgeGo();
            switch (tourJob)
            {
                case JobBread: BreadTick(dt, me, ground); break;
                case JobTower: TowerTick(dt, me, ground); break;
                case JobLine: LineTick(dt, me, ground); break;
                case JobBuzz: BuzzTick(dt, me, ground); break;
                case JobCross: CrossTick(dt, me, ground); break;
                case JobBigGuns: BigGunsTick(dt, me, ground); break;
            }
        }
        void FrontClear() { frontGuns.Clear(); gunsOff.Clear(); foreach (var n in nests) if (n.F != null && n.F.Body != null && foes.Contains(n.F)) { Remove(n.F); foes.Remove(n.F); } if (!aloneOn) nests.Clear(); }

        // ---------- One: the bread line ----------

        void BreadTick(float dt, Vector3 me, int ground)
        {
            frontClock -= dt; FrontShells(dt, me, 3.2f, 7.5f, 12, 32, 42); string time = "   train in " + Clock(frontClock); int with = escorts.FindAll(e => !e.Down).Count;
            foreach (var e in escorts) if (!e.Down) foreach (var f in foes) if (f.Active && f.Team == 2 && !f.Calm && Time.time - f.LastShot < 1 && Flat(f.Pos - e.B.transform.position).magnitude < 26 && Clear(f.Pos, e.B.transform.position)) { e.Hp -= dt * 5; if (e.Hp <= 0) { e.Down = true; hurtLost++; WoundPose.Off(e.B); e.B.Play("death", true); Gore.Pool(e.B, 1); Side("Vance", "One of them's down! Keep the rest moving! Keep them MOVING!", 2.6f); } }
            if (with == 0) { JobOver(false, "Nobody left to put on it. The train goes anyway, on time, with its lights off and every window empty."); return; }
            if (frontClock <= 0) { JobOver(false, "You hear it before you see it: the couplings taking up, one after the other, and then the last coach going past the end of the platform.\n\n" + (with == 1 ? "The one who's left sits" : "The " + with + " who are left sit") + " down on the bench to wait for the next one. There isn't a next one."); return; }
            if (jobStep == 0)
            {
                JobText("Get to the people in the bread queue" + time); if (Flat(me - objective).magnitude > 6) return; JobTo(1); SetObjective(CT(80, 28), "Bring them to the platform"); NpcLine(escorts[0].B, "We have been in this line since five. If I go now I lose my place.", 3.4f); StartCoroutine(SaidTo(escorts[1].B, "Vera. I'm the baker. There is no bread. I'm telling you there is no bread. GO.", 3.8f)); return;
            }
            for (int i = 0; i < escorts.Count; i++) Follow(escorts[i], i, dt); JobText("Bring them to the platform" + time);
            if (waveJob == 0 && JobSince > 16) { waveJob = 1; Wave(4, 34, 80); Side("Imani", "They're in the town. Coming down past the school.", 2.6f); } if (waveJob == 1 && JobSince > 52) { waveJob = 2; Wave(4, 34, 80); }
            if (Flat(me - objective).magnitude < 8) { int on = escorts.FindAll(e => !e.Down && Flat(e.B.transform.position - objective).magnitude < 15).Count; if (on >= with) JobOver(true, (hurtLost == 0 ? "All five." : with == 1 ? "One of five." : with + " of five.") + " The conductor counts them on, twice, and blows a whistle nobody needs to hear.\n\nVera is still holding her bag open, for the bread. The baker sits down opposite her and takes a loaf out of his coat." + (hurtLost == 0 ? "" : "\n\nThere's one coat left on the platform. Nobody says whose."), Mathf.RoundToInt(frontClock) * 12 - hurtLost * 1200); else JobText("Wait for the rest of them" + time); }
        }
        IEnumerator SaidTo(Avatar who, string line, float wait) { yield return new WaitForSeconds(wait); if (OnContract && who != null) NpcLine(who, line, 3.6f); }

        // ---------- Two: glass ----------

        /// The next place he shoots from: a roof, a long way from the last one.
        static readonly Vector2[] GlassSpots = { new Vector2(138.8f, 73), new Vector2(219.4f, 73), new Vector2(223, 149.4f), new Vector2(263, 86.4f), new Vector2(108.5f, 158.5f), new Vector2(233, 165.2f) };
        void NextGlint()
        {
            var from = nests.Count > 0 ? nests[nests.Count - 1].At : CT(120, 118); Vector3 best = Vector3.zero; float most = -1; foreach (var r in karsa.Varos.Ridges) { bool one = false; foreach (var g in GlassSpots) one |= Flat(r - CT(g.x, g.y)).magnitude < 1.5f; if (!one || nests.Exists(n => Flat(n.At - r).magnitude < 3)) continue; float d = Mathf.Min(80, Flat(r - from).magnitude) + Random.value * 40; if (d > most) { most = d; best = r; } } if (most < 0) return;
            var f = Corvus(Flat(best), true, 55); f.Body.transform.position = best; f.Post = best; f.Fight = false; f.Story = true; f.Calm = false; f.NextShot = Time.time + 9999; var t = new GameObject("Glint").transform; t.SetParent(tourLoose, false); t.position = best + Vector3.up * 1.4f; Shapes.Box(t, Vector3.zero, Vector3.one * 0.16f, Shapes.Glow(new Color(1, 0.96f, 0.8f)), "Glass").GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; t.gameObject.SetActive(false); nests.Add(new Nest { F = f, At = best, Glint = t, Next = Time.time + 5 });
        }
        void TowerTick(float dt, Vector3 me, int ground)
        {
            NestsTick(dt, me); bool up = You.transform.position.y > 12; var him = nests.Count > 0 ? nests[nests.Count - 1] : null; bool gone = him == null || !him.F.Active; const int most = 4;
            if (jobStep == 0) { JobText("Climb the grain elevator"); if (up) { JobTo(1); if (objBeacon != null) objBeacon.SetActive(false); Side("Imani", "Lie still. Look for something that shines where nothing should.", 3); } if (!gone) return; }
            if (gone && passClock <= 0) { frontAt++; passClock = Time.time + Random.Range(5f, 9); if (frontAt >= most) { JobTo(2); SetObjective(CT(97, 176), "Go and tell them it's over"); Side("Imani", "...That's him. That was all of them. Four, and we thought it was one.", 3.6f); return; } Side(frontAt % 2 == 0 ? "Imani" : "Boone", new[] { "That's one. ... That wasn't the one.", "Another! Different roof. How many roofs has he GOT?", "Three. There's somebody else. The sound was wrong." }[frontAt - 1], 3); }
            if (jobStep < 2) { if (passClock > 0 && Time.time > passClock) { passClock = 0; NextGlint(); } JobText("Find the man with the rifle   " + (most - frontAt) + " left"); if (waveJob == 0 && frontAt >= 2) { waveJob = 1; Wave(4, 40, 90); Side("Dalton", "Somebody's told them where you are. Four on foot, coming for the ladder. We've got two of them.", 3.2f); } return; }
            JobText("Go and tell them it's over"); if (Flat(me - objective).magnitude < 7) JobOver(true, "There's a woman at the bottom of the trench with a rifle older than you are. You hold up four fingers. She looks at them for a while.\n\nThen she stands up straight, all the way up, for the first time since October. Nothing happens. She stays like that.", 0);
        }

        // ---------- Three: their trench ----------

        static readonly Vector2[] LineParts = { new Vector2(197, 285), new Vector2(130, 284), new Vector2(247, 284) };
        Transform flareUp; float flareEnd;
        void LineTick(float dt, Vector3 me, int ground)
        {
            if (!jobLoud && ground > 0) { Loudly("Vance", "They're awake! In, get IN there, the trench is the safest place in this field!"); Wave(3, 30, 70); }
            // A light on a parachute, drifting: everybody can see for as long as it takes to come down.
            if (!jobLoud && Time.time > frontNext) { if (frontNext > 0 && me.z - karsa.O.z > 214) StartCoroutine(FrontFlare(me)); frontNext = Time.time + Random.Range(17f, 29); }
            if (flareUp != null && !jobLoud && You.Moving && !DugIn && me.z - karsa.O.z > 216) { flareEnd += dt; if (flareEnd > 1.1f) { foreach (var f in foes) if (f.Active && f.Calm && Flat(f.Pos - me).magnitude < 75) f.Wary = Mathf.Max(f.Wary, 0.95f); if (flareEnd > 2.4f) { var see = foes.Find(f => f.Active && f.Calm); if (see != null) Alert(see); } } } else flareEnd = 0;
            switch (jobStep)
            {
                case 0: JobText(flareUp != null ? "DON'T MOVE" : "Down the old sap"); if (Flat(me - objective).magnitude < 5) { JobTo(1); SetObjective(CT(LineParts[0].x, LineParts[0].y), "Into their trench"); } break;
                case 1:
                {
                    var at = CT(LineParts[frontAt].x, LineParts[frontAt].y); bool close = Flat(me - at).magnitude < 3.2f; JobText(flareUp != null && !DugIn ? "DON'T MOVE" : "Charges in their trench   " + (3 - frontAt) + " left"); if (!close || !HoldFor(dt, 1.8f, "bomb", null)) break;
                    var c = WarProps.Put("charge", tourLoose); c.SetPositionAndRotation(me + Vector3.up * (Depth(me) + 0.1f) + Flat(You.transform.forward) * 0.6f, Quaternion.Euler(-90, frontAt * 50, 0)); Sfx("impactPlate_light_000", 0.6f); frontAt++;
                    if (frontAt >= 3) { JobTo(2); frontClock = 75; SetObjective(CT(159, 206), "Home, before it goes"); if (!jobLoud) Side("Vance", "That's three. Seventy-five seconds. Walk like you've got two hundred.", 3); else { Wave(4, 34, 80); Side("Vance", "That's three! Seventy-five seconds! GO!", 2.6f); } } else SetObjective(CT(LineParts[frontAt].x, LineParts[frontAt].y), "Along the trench to the next dugout"); break;
                }
                case 2:
                    frontClock -= dt; JobText("Home, before it goes   " + Clock(frontClock)); bool back = me.z - karsa.O.z < 214; if (frontClock <= 0) { if (waveJob < 9) { waveJob = 9; StartCoroutine(LineGoes()); } if (back) { JobTo(3); passClock = Time.time + 5; } else if (frontClock < -4 && me.z - karsa.O.z > 262) { Hurt(400, me + Vector3.up); } else if (frontClock < -4) JobText("Home"); } else if (back) { JobTo(3); passClock = Time.time + frontClock + 6; if (objBeacon != null) objBeacon.SetActive(false); Side("Vance", "You're in. Down. Hands over your ears.", 2.8f); } break;
                case 3: { float to = passClock - 6 - Time.time; JobText(to > 0 ? "Wait for it   " + Clock(to) : "Look"); if (to <= 0 && waveJob < 9) { waveJob = 9; StartCoroutine(LineGoes()); } if (Time.time > passClock + 1) JobOver(true, "Three hundred feet of trench goes up in three places and comes down in one.\n\n" + (jobLoud ? "In the morning there's nobody in what's left of it. By evening there are again." : "They never heard you. In the morning somebody on their side puts up a sign, in big letters, toward your side. It says: HOW."), jobLoud ? 0 : 3500); break; }
            }
        }
        IEnumerator LineGoes() { foreach (var p in LineParts) { var at = CT(p.x, p.y); Blow(at, 9, 220, true, 2.4f); WarLight.Flash(at + Vector3.up * 3, 70, 46, 0.4f); Flames.Burn(at + Vector3.up * 0.3f, 1.1f, 9999, false, tourLoose); yield return new WaitForSeconds(0.55f); } }
        IEnumerator FrontFlare(Vector3 me)
        {
            var at = me + new Vector3(Random.Range(-16f, 16f), 3, Random.Range(12f, 26)); var t = Shapes.Box(tourLoose, at, Vector3.one * 0.3f, Shapes.Glow(new Color(1, 0.96f, 0.82f)), "A light").transform; t.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; var l = t.gameObject.AddComponent<Light>(); l.type = LightType.Point; l.range = 95; l.color = new Color(1, 0.95f, 0.82f); l.intensity = 0; l.shadows = LightShadows.None; flareUp = t; flareEnd = 0; PlayClip(Resources.Load<AudioClip>("PocketPet/Places/thunder_far"), 0.2f); Side("Vance", "Light. Freeze.", 1.6f);
            for (float s = 0; s < 1.1f && t != null; s += Time.deltaTime) { t.position = at + Vector3.up * Mathf.Lerp(0, 34, 1 - (1 - s / 1.1f) * (1 - s / 1.1f)); yield return null; } float next = 0;
            for (float s = 0; s < 8.5f && t != null; s += Time.deltaTime) { float k = Mathf.Clamp01(s * 3) * Mathf.Clamp01((8.5f - s) / 1.4f) * (0.88f + 0.12f * Mathf.PerlinNoise(s * 11, 0)); t.position += new Vector3(0.6f, -2.6f, 0.2f) * Time.deltaTime; l.intensity = 5.5f * k; if (Time.time > next) { next = Time.time + 0.09f; WarLight.Flash(t.position, 80, 9 * k, 0.12f); } yield return null; }
            if (t != null) Destroy(t.gameObject); if (flareUp == t) flareUp = null;
        }

        // ---------- Four: the hum ----------

        /// Where they fly them from: two desks along the wall with a chair each, crates of new ones, some half built.
        void FliersRoom()
        {
            void At(string what, float x, float z, float yaw, float size = 1, float up = 0) { var t = WarProps.Put(what, tourLoose); if (t == null) return; t.SetPositionAndRotation(CT(x, z) + Vector3.up * up, Quaternion.Euler(0, yaw, 0)); t.localScale = Vector3.one * size; }
            At("guarddesk", 274.3f, 313.3f, 270); At("guarddesk", 274.3f, 314.75f, 270); At("drone", 274.25f, 313.75f, 40, 0.8f, 0.8f); At("drone", 274.25f, 315.1f, 200, 0.8f, 0.8f); PassBlock(CT(274.3f, 314.05f), 0, 0.9f, 2.7f, 0.8f);
            At("crate", 269.8f, 313, 90, 0.8f); At("crate", 269.8f, 314.3f, 92, 0.8f); At("crate", 269.75f, 313.05f, 84, 0.8f, 0.6f); At("drone", 269.8f, 314.3f, 100, 0.8f, 0.6f); PassBlock(CT(269.8f, 313.65f), 0, 0.8f, 2.4f, 0.8f); At("ruck", 274.2f, 317.6f, 250); At("ruck", 274.3f, 318.5f, 290);
        }

        void BuzzTick(float dt, Vector3 me, int ground)
        {
            foreach (var a in squad) if (a.Active && DronesLeft > 0 && Time.time > a.NextShot + 1.2f && Random.value < dt * 0.6f) { var d = drones.Find(q => !q.Falling); Shot(a.Pos + Vector3.up * (1.4f + Depth(a.Pos)), d.T.position + Random.insideUnitSphere * 1.8f, Arms.Guns[GunKey("m4a1")], false); }
            switch (jobStep)
            {
                case 0:
                    JobText(DronesLeft > 0 ? "Shoot them down   " + DronesLeft + " up there" : "Cross the field to the farm"); if (waveJob < 3 && JobSince > passClock && DronesLeft == 0) { waveJob++; passClock = JobSince + Random.Range(9f, 16); DroneUp(1 + waveJob); if (waveJob == 1) Side("Boone", "UP! There! It's looking at us! Why is it LOOKING at us?", 2.6f); }
                    if (Flat(me - objective).magnitude < 14) { JobTo(1); waveJob = 0; Dug(236, 262, 3); Holders(new Rect(252, 298, 34, 26), 5); karsaFightAt = Time.time; SetObjective(TourPlace("farm").at, "Take the farm"); Side("Imani", "Wires, out of the cellar window, up to the roof. That's where they're sitting. All of them, in one room, wearing goggles.", 3.8f); } break;
                case 1:
                    if (waveJob < 2 && JobSince > 8 + waveJob * 22 && DronesLeft == 0) { waveJob++; DroneUp(2); } JobText("Take the farm" + (ground > 0 ? "   " + ground + " left" : "")); if (ground <= 1 && JobSince > 6 && Flat(me - objective).magnitude < 16) { JobTo(2); jobThing = WarProps.Put("crate", tourLoose); jobThing.position = CityStandAt(272, 317, 4); FliersRoom(); SetObjective(jobThing.position, "Down to the ones who fly them"); foreach (var f in PutFoes(new Rect(264, 312, 16, 10), 3, 40)) f.NextShot = Time.time + 3.5f; } break;
                case 2:
                    bool there = Flat(me - jobThing.position).magnitude < 2.4f; JobText(there ? "Pull it all out of the wall" : "Down to the ones who fly them"); if (!there || !HoldFor(dt, 2, "hammer", null)) break; foreach (var d in drones) d.Falling = true; Bullets.Burst(jobThing.position + Vector3.up * 0.4f, Vector3.up, Vector3.up, Bullets.Kind.Metal, 3); JobTo(3);
                    JobOver(true, "Two desks, six pairs of goggles, a heater, a cat. On every screen there's a field with snow on it, falling toward you, faster and faster, and then nothing.\n\nThe cat comes home with Boone. Nobody asked it, or him.", 0); break;
            }
        }

        // ---------- Five: the crossing ----------

        void CrossTick(float dt, Vector3 me, int ground)
        {
            for (int i = mines.Count - 1; i >= 0; i--) { var m = mines[i]; foreach (var f in foes) if (f.Active && f.Team == 2 && Flat(f.Pos - m.position).sqrMagnitude < 2.2f) { Blow(m.position, 5.5f, 160, true, 1.15f); Destroy(m.gameObject); mines.RemoveAt(i); break; } }
            switch (jobStep)
            {
                case 0:
                    gunOut = false; lakeNoGun = true; if (bagsLeft > 0) { JobText("Sandbags   " + bagsLeft + " left"); JobButton("shield", PlaceBags); } else if (minesLeft > 0) { JobText("Mines   " + minesLeft + " left"); JobButton("bomb", PlaceMine); } else JobButton("check-mark-button", CrossReady); if (JobSince > 100 || bagsLeft + minesLeft == 0 && JobSince > 1) CrossReady(); return;
                case 1: FrontShells(dt, me, 2.4f, 5, 9, 24, DugIn ? 26 : 62); JobText(DugIn ? "Keep down" : "Get in the trench"); if (JobSince > clockJob) { waveJob++; JobTo(2); karsaFightAt = Time.time; StartCoroutine(OverTheTop(waveJob)); Side(new[] { "Imani", "Boone", "Vance", "Dalton" }[waveJob - 1], new[] { "The shells have stopped. That's not good news. Heads up. HEADS UP!", "Here they come again! Do they know it's SNOWING?", "They're bunching up on the road! Pour it on!", "That engine. That's a tank. That's a tank on OUR road." }[waveJob - 1], 3); } break;
                case 2:
                {
                    var t = theirTank; if (waveJob == 4 && t == null) { theirTank = t = TankComes("talontank", 1, RoadFar(CT(180, 330)), false); t.Next = Time.time + 8; }
                    if (t != null && !t.Dead)
                    {
                        float to = RoadFar(CT(180, 243)); TankDrive(t, t.S > to + 0.5f ? 4 : 0, dt, false); var tp = t.R.Pos; float d = Flat(me - tp).magnitude; bool sees = d < 90 && !DugIn && !inCover && FightClear(tp + Vector3.up * 2, me + Vector3.up * 1.2f) && !Smoked(tp, me); AimTurret(t.R, sees ? me : CT(180, 200), dt, 30);
                        if (passSaid == 0 && t.S <= to + 1) { passSaid = 1; PassBlock(tp, t.R.Yaw, 3.1f, 6.2f, 2.2f); SetObjective(tp, "Put a charge on that tank"); Side("Dalton", "It's stopped right by the old sap. RIGHT by it. Somebody small and stupid could crawl up there with a charge. I'm not small.", 4); }
                        if (Time.time > t.Next) { t.Next = Time.time + Random.Range(6f, 8.5f); if (sees) { var o = Random.insideUnitCircle.normalized * Random.Range(1.9f, 4.6f); TankFires(t, me + new Vector3(o.x, 0.3f, o.y), 6, 76); } else TankFires(t, OnTheStep(180 + Random.Range(-26f, 26f), false) + new Vector3(Random.Range(-3f, 3), 0.4f, 4), 5, 40); }
                        JobText("Put a charge on that tank"); if (passSaid == 1 && d < 5.2f && HoldFor(dt, 1.5f, "bomb", null)) { passSaid = 2; var c = WarProps.Put("charge", tourLoose); var side = Flat(me - tp).normalized; c.SetPositionAndRotation(tp + side * 1.9f + Vector3.up * 1.2f, Quaternion.LookRotation(side)); SetObjective(TourPlace("sap").at, "DOWN"); StartCoroutine(CrossTankGoes()); Side("Dalton", "It's on! Back in the hole! BACK IN THE HOLE!", 1.8f); } return;
                    }
                    JobText("Hold the line" + (ground > 0 ? "   " + ground + " left" : "")); if (ground > 0 || wavesComing > 0 || JobSince < 9) break;
                    if (waveJob >= 4) { JobTo(3); JobOver(true, "By nine it's quiet enough to hear the snow. Their side sends out two men with a white cloth, and yours lets them carry people home until noon.\n\nSomebody from the town walks out along the trench with a pot of soup and a ladle, and gives it to everybody in it, one after the other. " + squad.FindAll(a => !a.Down).Count + " of yours hold out a cup.", 0); return; }
                    JobTo(1); clockJob = Random.Range(12f, 20); foreach (var a in squad) if (!a.Down) a.Hp = 100; Save.plates = PlatesMost; Side("Dalton", new[] { "Drink. Reload. Here come the shells again.", "They'll try it wider this time. I would.", "One more. There's always one more." }[waveJob - 1], 2.8f); break;
                }
            }
        }
        void CrossReady() { if (jobStep != 0) return; lakeNoGun = false; AllIn(); JobTo(1); clockJob = 16; SetObjective(CT(186, 205), "Get in the trench"); Side("Dalton", "That's the first ones. Get in the ground!", 2.4f); }
        /// Up out of their trench and across, a dozen paces apart, down in every hole there is.
        IEnumerator OverTheTop(int wave)
        {
            wavesComing++; int n = 3 + wave, job = tourJob; for (int i = 0; i < n; i++)
            {
                if (!OnJob || tourJob != job || jobEnding) break; float x = 180 + Random.Range(-46f, 46f); var at = OnTheStep(x, true); var end = CityStandAt(180 + (x - 180) * 0.55f + Random.Range(-8f, 8f), Random.Range(226f, 250), 5); var cells = karsa.Dry.FindPath(HouseGrid.ToCell(at), HouseGrid.ToCell(end)); yield return null; if (cells.Count < 5) continue;
                var way = new List<Vector3> { at }; for (int c = 1; c < cells.Count; c++) if (c == cells.Count - 1 || cells[c + 1] - cells[c] != cells[c] - cells[c - 1]) way.Add(HouseGrid.ToWorld(cells[c])); Ash(way.ToArray(), i == 0 && wave > 1); yield return new WaitForSeconds(Random.Range(0.5f, 1.9f));
            }
            wavesComing = Mathf.Max(0, wavesComing - 1); karsaFightAt = Time.time;
        }
        IEnumerator CrossTankGoes() { yield return new WaitForSeconds(4); if (!OnJob || tourJob != JobCross || theirTank == null) yield break; TankDies(theirTank); if (objBeacon != null) objBeacon.SetActive(false); Side("Boone", "It LIFTED! Did you see the lid? The lid went over the ELEVATOR!", 3); }

        // ---------- Six: the big guns ----------

        void BigGunsTick(float dt, Vector3 me, int ground)
        {
            if (!jobLoud && ground > 0) { Loudly("Imani", "They've seen us! No more quiet. Straight at the guns!"); Wave(4, 34, 80); }
            // They fire over your head at the town, one after the other, whether you're there or not.
            if (Time.time > frontNext && gunsOff.Count < 3) { frontNext = Time.time + Random.Range(6f, 10); int g = Random.Range(0, 3); if (!gunsOff.Contains(g)) { var at = frontGuns[g].position + new Vector3(0, 2.6f, -4.4f); float d = Flat(at - me).magnitude; WarLight.Flash(at, 60, 40, 0.18f); Flames.Blast(at, 0.7f, 0); PlayClip(Resources.Load<AudioClip>("PocketPet/Places/thunder_far"), Mathf.Lerp(0.9f, 0.25f, d / 200)); if (d < 40) Jar(Mathf.Lerp(9, 1, d / 40)); } }
            if (jobStep == 0) { JobText("Round them, through the west wood"); if (Flat(me - objective).magnitude < 12 || me.z - karsa.O.z > 288) { JobTo(1); SetObjective(frontGuns[0].position, "Put a charge in every gun"); Side("Imani", "Behind their line. Nobody's facing this way. Follow the noise.", 3); } return; }
            if (jobStep == 1)
            {
                JobText("Put a charge in every gun   " + (3 - gunsOff.Count) + " left"); int best = -1; float near = 5.2f, all = 1e9f; int next = -1; for (int i = 0; i < 3; i++) { if (gunsOff.Contains(i)) continue; float d = Flat(frontGuns[i].position - me).magnitude; if (d < near) { near = d; best = i; } if (d < all) { all = d; next = i; } } if (next >= 0 && objBeacon != null) objBeacon.transform.position = objective = frontGuns[next].position;
                if (best < 0 || !HoldFor(dt, 2, "bomb", null)) return; gunsOff.Add(best); var c = WarProps.Put("charge", tourLoose); var way = Flat(me - frontGuns[best].position).normalized; c.SetPositionAndRotation(frontGuns[best].position + way * 1.3f + Vector3.up * 1.2f, Quaternion.LookRotation(way)); Sfx("impactPlate_light_000", 0.6f); if (gunsOff.Count == 2) { Wave(5, 30, 80); if (!jobLoud) Loudly("Dalton", "Truck! They're coming to see why two of them went quiet!"); }
                if (gunsOff.Count == 3) { JobTo(2); SetObjective(TourPlace("north").at, "Away from the guns"); Side("Dalton", "That's three. Away! Up the road, away!", 2.4f); } return;
            }
            if (jobStep == 2) { JobText("Away from the guns"); bool far = frontGuns.TrueForAll(g => Flat(g.position - me).magnitude > 34); if (far || JobSince > 26) { JobTo(3); if (objBeacon != null) objBeacon.SetActive(false); StartCoroutine(GunsGo()); } return; }
            if (jobStep == 3) { JobText(ground > 0 ? "Finish it   " + ground + " left" : "Listen"); if (JobSince > 8 && (ground == 0 && wavesComing == 0 || JobSince > 90)) { JobTo(4); StartCoroutine(CorvusAsks()); } }
        }
        IEnumerator GunsGo() { foreach (var g in new List<Transform>(frontGuns)) { if (g == null) yield break; Blow(g.position + Vector3.up, 9, 200, true, 2.8f); WarLight.Flash(g.position + Vector3.up * 3, 80, 60, 0.4f); Flames.Burn(g.position + Vector3.up * 1.4f, 1.6f, 9999, false, tourLoose); yield return new WaitForSeconds(0.9f); } }

        /// What's left of them, in the road, with their hands where you can see them.
        IEnumerator CorvusAsks()
        {
            yield return new WaitForSeconds(1); if (!OnJob) yield break; var at = CityStand(new Vector2(You.transform.position.x, You.transform.position.z) + new Vector2(You.transform.forward.x, You.transform.forward.z) * 6, 4); var e = NewEscort("The colonel", "Suit_Male", 0, 5, 113, 113, 0, 0); e.B.transform.position = at; e.B.transform.rotation = Quaternion.LookRotation(Flat(You.transform.position - at) + Vector3.forward * 1e-3f); WoundPose.On(e.B).Arms = WoundPose.Hands.Up; escorts.Add(e); NpcLine(e.B, "Enough. Enough. We're out of shells, we're out of pay, and it's minus nineteen.", 4); yield return new WaitForSeconds(4.4f); if (!OnJob) yield break;
            Hud.OpenDial("What's left of Corvus", new List<RadialDial.Item>
            {
                new RadialDial.Item { Label = "Bring them in", Icon = "balance-scale", Sub = "All of it, to a court, with every name on every pay slip", Pick = () => CorvusEnds(1, "It takes a year, and you're in the room for one day of it. Somebody reads out the towns. It takes the whole morning.\n\nWhen they get to Sorvin, Vera stands up at the back. Nobody asked her to. She just stands there until they've finished the page.") },
                new RadialDial.Item { Label = "Hire them", Icon = "handshake", Tag = "Your payroll", Sub = "Two hundred people who know how to do this, and nobody to do it for", Pick = () => CorvusEnds(2, "\"For the same money?\" the colonel says. For less, you say, and they'll sleep better.\n\nHalf of them walk home. The other half stand in line in the snow, and Dalton asks each of them one question. You never find out what it was.") },
                new RadialDial.Item { Label = "Let them walk", Icon = "waving-hand", Sub = "No guns, no trucks, that way, and don't come back", Pick = () => CorvusEnds(3, "They go north up the road in a long line, with their collars up. One of them turns round and waves. After a moment Boone waves back.\n\n\"What?\" he says. \"He waved.\"") },
            }, new RadialDial.Options { Icon = "crossed-flags", MustPick = true, Text = "The colonel has a coat with no badge on it. There's a cleaner patch on the sleeve where a bird used to be.\n\n\"There's no company behind us any more,\" the colonel says. \"You took the contracts. You took the port. There's only you now. So. What do you do with us?\"" });
        }
        void CorvusEnds(int how, string said) { Save.corvusEnd = how; Save.corvusShare = 0; JobOver(true, said, 0); }
    }
}

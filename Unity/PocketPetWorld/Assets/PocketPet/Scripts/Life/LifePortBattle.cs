using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The big push: three parts, each of them once. The gate with a tank beside you, the control room of the refinery, and the
    /// last pier at night with somebody waiting for a boat at the end of it. Two of three takes the port. Then you go home.
    public partial class Life
    {
        // ---------- One: the gate ----------

        static readonly Vector2[] PushStops = { new Vector2(200, 12), new Vector2(204, 66), new Vector2(236, 96) };
        void GateSetUp()
        {
            JobStart(204.5f, 4, 0); ourTank = TankComes("tank", 0, RoadFar(CT(200, 6)), true); Holders(new Rect(188, 28, 26, 24), 5); HighUp(CT(200, 30), 3, 90, _ => true); passClock = 0; SetObjective(CT(200, 30), "Clear the gate for the tank"); Side("Dalton", "Everybody Harrow's got left is standing on this road. Stay by the tank. Keep people off it.", 4);
        }

        void GateTick(float dt, Vector3 me, int ground)
        {
            var t = ourTank; if (t == null) return; int stop = Mathf.Min(passSaid, PushStops.Length - 1); float goal = RoadFar(CT(PushStops[stop].x, PushStops[stop].y)); var tp = t.R.Pos;
            if (!t.Dead)
            {
                bool go = t.S < goal - 0.5f && Flat(me - tp).magnitude < 34; TankDrive(t, go ? 3.6f : 0, dt, true);
                Foe aim = null; float best = 70; foreach (var f in foes) if (f.Active && f.Team == 2 && !f.Calm) { float d = Flat(f.Pos - tp).magnitude; if (d < best && d > 9 && Clear(tp, f.Pos)) { best = d; aim = f; } if (d < 7) t.Hp -= dt * 4.5f; }
                if (theirTank != null && !theirTank.Dead) AimTurret(t.R, theirTank.R.Pos, dt, 40); else if (aim != null) AimTurret(t.R, aim.Pos, dt, 40);
                if (Time.time > t.Next && aim != null && theirTank == null) { t.Next = Time.time + Random.Range(6f, 10f); if (Flat(aim.Pos - me).magnitude > 8) TankFires(t, aim.Pos + Vector3.up * 0.4f, 5, 130); }
                else if (Time.time > t.Gun && aim != null) { t.Gun = Time.time + (Random.value < 0.1f ? 1.4f : 0.12f); RigMg(t.R, aim, aim.Pos + Vector3.up * 1.1f, 0.1f, 22); }
                if (t.Hp <= 0) { TankDies(t); JobOver(false, "They get two of the three out of it. The road's blocked now, with the thing you brought to unblock it.\n\nYou hold the gate until dark, and then you don't."); return; }
            }
            string hull = "   tank " + Mathf.CeilToInt(t.Hp) + "%";
            switch (jobStep)
            {
                case 0:
                    JobText(new[] { "Clear the gate for the tank", "Keep people off the tank", "Clear the way into the yard" }[stop] + hull);
                    if (t.S >= goal - 1 && ground <= 1 && wavesComing == 0 && JobSince > 7)
                    {
                        passSaid++; JobTo(0); foreach (var a in squad) if (a.Active) a.Hp = 100; if (RidgeLeft > 0) RidgeGo();
                        if (passSaid == 1) { Holders(new Rect(192, 66, 40, 22), 5); HighUp(CT(204, 72), 3, 80, _ => true); SetObjective(CT(206, 72), "Go with the tank"); Side("Boone", "It MOVES! Oh, I love it. I love it. I'm naming it.", 2.8f); }
                        else if (passSaid == 2) { Wave(5, 34, 80); HighUp(CT(232, 92), 4, 80, _ => true); SetObjective(CT(236, 98), "Into the yard"); Side("Imani", "The yard's full of them. Up on the boxes, both sides of the road.", 2.8f); }
                        else { JobTo(1); theirTank = TankComes("talontank", 1, RoadFar(CT(236, 206)), false); theirTank.Next = Time.time + 9; Side("Dalton", "What's that noise? That's not ours. That is NOT OURS.", 3); }
                    }
                    break;
                case 1:
                {
                    var e = theirTank; float to = RoadFar(CT(236, 160)); TankDrive(e, e.S > to + 0.5f ? 4.4f : 0, dt, false); var ep = e.R.Pos; float d = Flat(me - ep).magnitude; bool seesYou = d < 75 && !inCover && FightClear(ep + Vector3.up * 2, me + Vector3.up * 1.2f) && !Smoked(ep, me);
                    if (waveJob == 0 && e.S <= to + 1) { waveJob = 1; PassBlock(ep, e.R.Yaw, 3.1f, 6.2f, 2.2f); SetObjective(ep, "Put a charge on that tank"); Wave(4, 30, 80); Side("Dalton", "Ours is bouncing off it! Somebody's going to have to walk up to it. The boxes, go round through the BOXES!", 3.6f); }
                    bool you = seesYou && saidJob > 1; AimTurret(e.R, you ? me : tp, dt, 34); if (e.Next - Time.time < 1.3f && passClock < 1 && you) { passClock = 1; Side("Boone", "It's looking at YOU! MOVE!", 1.4f); }
                    if (Time.time > e.Next) { e.Next = Time.time + Random.Range(6.5f, 9); saidJob++; passClock = 0; if (you) { var o = Random.insideUnitCircle.normalized * Random.Range(1.8f, 4.4f); TankFires(e, me + new Vector3(o.x, 0.3f, o.y), 6, 78); } else { TankFires(e, tp + Vector3.up * 1.4f + Flat(ep - tp).normalized * 3, 4, 20); t.Hp -= 11; } if (saidJob > 4) saidJob = 0; }
                    if (Time.time > t.Next) { t.Next = Time.time + 7; FireCannon(t.R, null, ep + Vector3.up * 1.5f); Spark(ep + Vector3.up * 1.5f, true); }
                    JobText("Put a charge on that tank" + hull); if (waveJob > 0 && d < 5 && HoldFor(dt, 1.5f, "bomb", null)) { var c = WarProps.Put("charge", tourLoose); var side = Flat(me - ep).normalized; c.SetPositionAndRotation(ep + side * 1.9f + Vector3.up * 1.2f, Quaternion.LookRotation(side)); JobTo(2); StartCoroutine(TheirTankGoes()); SetObjective(me + side * 16, "RUN"); Side("Dalton", "It's on! RUN!", 1.6f); }
                    break;
                }
                case 3: JobText(ground > 0 ? "Finish it   " + ground + " left" : "The yard is quiet"); if (ground == 0 && wavesComing == 0 && JobSince > 6) JobOver(true, "Our tank pushes the other one out of the road with its nose, quite gently, like somebody moving a chair.\n\nBoone has painted a name on it. It says SUSAN. Nobody knows who Susan is, and he won't say.", Mathf.RoundToInt(t.Hp) * 40); break;
            }
        }
        IEnumerator TheirTankGoes()
        {
            yield return new WaitForSeconds(4.2f); if (!OnJob || tourJob != JobGate || theirTank == null) yield break; TankDies(theirTank); JobTo(3); if (objBeacon != null) objBeacon.SetActive(false); if (jobEnding) yield break; Side("Boone", "HA! HAAA! WITH YOUR HANDS! You did that with your HANDS!", 3);
        }

        // ---------- Two: the refinery ----------

        void PumpsSetUp()
        {
            JobStart(246, 179, 90); var e = NewEscort("Osman", "Casual_Bald", 3, 1, 5, 4, 244, 181); Vests.Wear(e.B, 1, CamoHex); escorts.Add(e); passClock = 0; Holders(new Rect(262, 150, 46, 40), 6); HighUp(CT(280, 170), 2, 90, _ => true); PassSmoke(CT(334, 194) + Vector3.up * 8); SetObjective(CityStandAt(310, 148, 5), "Walk Osman to the control room"); NpcLine(e.B, "Thirty years. They never once let me touch the big wheel. Today I touch it.", 4);
        }

        void PumpsTick(float dt, Vector3 me, int ground)
        {
            var o = escorts[0]; var p = o.B.transform.position; foreach (var f in foes) if (f.Team == 2 && f.Active && !f.Calm) { float d = Flat(f.Pos - p).magnitude; if (d < 6) o.Hp -= dt * 8; else if (Time.time - f.LastShot < 1 && d < 40 && Clear(f.Pos, p) && Flat(me - f.Pos).magnitude > d - 1) o.Hp -= dt * 1.6f; }
            if (o.Hp <= 0) { WoundPose.Off(o.B); o.B.Play("death", true); Gore.Pool(o.B, 1); JobOver(false, "Somebody else tries to read the panel. There are two hundred switches, and the labels are in Osman's own handwriting, and nobody can read it.\n\nBy evening the smoke is yellow."); return; }
            string him = o.Hp < 99 ? "   Osman " + Mathf.CeilToInt(o.Hp) + "%" : "";
            if (jobStep == 0) { Follow(o, 0, dt); JobText("Walk Osman to the control room" + him); if (waveJob == 0 && JobSince > 26) { waveJob = 1; Wave(4); } if (Flat(me - objective).magnitude < 6 && Flat(p - objective).magnitude < 9) { JobTo(1); waveJob = 0; karsaFightAt = Time.time; NpcLine(o.B, "Two minutes. Nobody talk to me. Nobody SHOOT near me.", 3); } return; }
            bool there = Lead(o, objective, 3, dt, 1.4f), close = foes.Exists(f => f.Team == 2 && f.Active && !f.Calm && Flat(f.Pos - p).magnitude < 9); var hands = HandsOf(o.B); if (there && !close) { passClock += dt / 112; WoundPose.On(o.B).Now = WoundPose.Shape.None; hands.Set(PocketPet.Gesture.Kind.Type); } else hands.Set(PocketPet.Gesture.Kind.None);
            JobText((close ? "Get them off him" : "Hold the control room") + "   pumps " + Mathf.FloorToInt(Mathf.Min(1, passClock) * 100) + "%" + him); float[] at = { 3, 26, 52, 80 }; if (waveJob < 4 && JobSince > at[waveJob]) { waveJob++; Wave(4 + waveJob / 2, 30, 80); if (waveJob == 2) DroneUp(3); if (waveJob == 3) HighUp(me, 3, 85, _ => true); Side(new[] { "Imani", "Boone", "Dalton", "Vance" }[waveJob - 1], new[] { "Both roads. They want this back.", "UP! Look UP! Mosquitoes!", "On the pipes! They're up on the PIPES!", "I'm out of everything! Throw me something! Throw me ANYTHING!" }[waveJob - 1], 2.8f); }
            if (passClock >= 1) { hands.Set(PocketPet.Gesture.Kind.None); foreach (var d in drones) d.Falling = true; JobOver(true, "It starts under your feet, very low, and then you can feel it in your teeth. The pumps.\n\nOsman puts both hands on the big wheel, and turns it, a quarter. It doesn't need turning. \"There,\" he says.", Mathf.RoundToInt(o.Hp) * 20); }
        }

        // ---------- Three: the last pier ----------

        void MoleSetUp()
        {
            JobStart(118, 84, 340); Holders(new Rect(104, 112, 18, 60), 6); HighUp(CT(110, 140), 4, 90, OnTheShip); portClock = 170; hale = NewEscort("Ms. Hale", "Casual2_Female", 1, 5, 103, 1, 42.5f, 312); escorts.Add(hale); hale.B.transform.rotation = Quaternion.Euler(0, 270, 0);
            haleBoat = Town.YachtModel(tourLoose, 3, 7.5f, "#22262B", 5, 1).transform; haleBoat.SetPositionAndRotation(CT(-420, 330) + Vector3.up * -1.7f, Quaternion.Euler(0, 92, 0)); var l = Shapes.Ball(haleBoat, new Vector3(0, 1.9f, 1.4f), 0.22f, Shapes.Glow(new Color(1, 0.95f, 0.8f)), "Her light"); l.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            SetObjective(CT(114, 170), "Take the quay"); Side("Dalton", "Quay, ship, then the wall. If you get there and we're not with you, don't wait for us.", 4);
        }

        void MoleTick(float dt, Vector3 me, int ground)
        {
            float x = me.x - CT(0, 0).x, z = me.z - CT(0, 0).z; if (jobStep == 1) { portClock -= dt; if (haleBoat != null) { float k = 1 - Mathf.Clamp01(portClock / 170); haleBoat.position = Vector3.Lerp(CT(-420, 330), CT(33, 321.5f), k) + Vector3.up * (-1.7f + Mathf.Sin(Time.time * 1.3f) * 0.12f); haleBoat.rotation = Quaternion.Euler(Mathf.Sin(Time.time * 1.1f) * 2 - (k < 0.94f ? 4 : 0), 92, Mathf.Sin(Time.time * 0.8f) * 3); } if (portClock <= 0) { hale.B.gameObject.SetActive(false); JobOver(false, "She steps down into it without looking for the step, because somebody's holding her hand. The boat has no lights. After a minute the sea has no boat."); return; } }
            switch (jobStep)
            {
                case 0:
                    JobText("Take the quay   " + (ground + RidgeLeft) + " left"); if (waveJob == 0 && JobSince > 16) { waveJob = 1; Wave(4, 30, 80); Side("Boone", "There's still people on that ship! Who's still on that ship?", 2.6f); } if (waveJob == 1 && JobSince > 40 && z > 150) { waveJob = 2; Wave(4, 30, 80); }
                    if (JobSince > 60 && RidgeLeft > 0 && ground == 0) RidgeGo(); if (waveJob > 0 && ground == 0 && wavesComing == 0 && RidgeLeft == 0 && JobSince > 22 || z > 236) { JobTo(1); waveJob = 0; SetObjective(CT(42, 311), "Get to her before the boat does"); Side("Imani", "I see her. End of the wall, under the light. And there's a boat coming in with nothing on. RUN.", 3.6f); } break;
                case 1:
                    JobText("Get to her before the boat does   " + Clock(portClock)); if (waveJob == 0 && z > 262) { waveJob = 1; Holders(new Rect(54, 307, 34, 9), 4); HighUp(CT(90, 300), 2, 90, p => p.z > CT(0, 250).z); } if (waveJob == 1 && z > 300 && x < 96) { waveJob = 2; StartCoroutine(OffTheMountain(CT(108, 300), 4, 30, 80)); Side("Dalton", "We'll hold the end of it! Go! GO!", 2); }
                    if (Flat(me - hale.B.transform.position).magnitude < 3.4f) { JobTo(2); foreach (var f in foes.ToArray()) if (f.Active && !SeenByYou(f.Pos)) { Remove(f); foes.Remove(f); } hale.B.transform.rotation = Quaternion.LookRotation(Flat(me - hale.B.transform.position)); HaleAsks(); } break;
            }
        }

        void HaleAsks() => Hud.OpenDial("Ms. Hale", new List<RadialDial.Item>
        {
            new RadialDial.Item { Label = "Bring her in", Icon = "shield", Tag = "+$20,000", Sub = "A real court, with a real door", Pick = () => { Save.haleEnd = 1; JobOver(true, "She holds out her wrists before you've asked. \"Do you know how many countries I'm on the payroll of?\" she says.\n\nThe boat waits a little way off, with its engine going. Then it isn't there.", 20000); } },
            new RadialDial.Item { Label = "The names, and she goes", Icon = "page-facing-up", Sub = "Everybody who ever signed anything. Then you never saw her", Pick = () => { Save.haleEnd = 2; JobOver(true, "It takes eleven minutes. She doesn't look anything up. You write on the back of a map, and then on the front of it.\n\nWhen you look up from the last one there's only the light going round."); } },
            new RadialDial.Item { Label = "Take her price", Icon = "briefcase", Tag = "$60,000", Sub = "It's in the bag. It was always in the bag", Pick = () => { Save.haleEnd = 3; Earn(60000, "A bag on a pier"); foreach (var h in OnPayroll) Trusts(h, -15); JobOver(true, "It's heavier than it looks. She's already in the boat. \"You see?\" she says. \"Nobody ever gets shot at twice.\"\n\nYou stand there until Dalton comes. He looks at the bag. He doesn't look at you.", -TourJobs[JobMole].Bonus); } },
        }, new RadialDial.Options { Icon = "anchor", MustPick = true, Text = "Her shoes are clean. You'd think, tonight, they wouldn't be.\n\n\"You walked all the way out here,\" she says. \"I said we'd need somebody like that. Didn't I say?\" Behind her there's an engine, getting closer, and no light." });

        // ---------- How it ended ----------

        int PortWon { get { int n = 0; for (int k = JobGate; k <= JobMole; k++) if (TourDid(k)) n++; return n; } }
        void PortOver()
        {
            bool first = !Save.portMonth, ours = PortWon >= 2; Save.portMonth = true; Save.portEnd = ours ? 1 : 2; int bonus = ours ? 40000 : 10000; if (first) Earn(bonus, "Harrow Group, end of tour"); if (!Shooting) Save.Write();
            string port = ours ? "In the morning there's a flag on the big crane. It isn't Harrow's and it isn't anybody's you know. Somebody sewed it in the night. The first ship in is full of flour." : "You leave the port the way you came in, faster. From the road you can see the cranes, and the birds on the doors of the trucks under them, going back and forth, back and forth, like nothing happened.";
            string her = Save.haleEnd == 1 ? "\n\nMs. Hale is in the papers. In the picture she's looking at the camera as if it works for her." : Save.haleEnd == 2 ? "\n\nThe list is four pages long. Imani makes a copy of it, and then a copy of the copy, and mails them to people who don't like each other." : Save.haleEnd == 3 ? "\n\nThe bag's under your bunk. You keep moving it a little further back with your foot." : "\n\nNobody has seen Ms. Hale. Nobody has seen her shoes, either.";
            Hud.OpenDial("Three months", new List<RadialDial.Item> { new RadialDial.Item { Label = "Go home", Icon = "house", Sub = "Kite's on the pad, and there are people who want to say something first", Pick = () => StartCoroutine(Farewell()) }, new RadialDial.Item { Label = "Stay on", Icon = "tent", Sub = "There's always a war. The jobs are there, at half pay", Pick = () => StartCoroutine(BackToPost("fire")) } }, new RadialDial.Options { Icon = "anchor", MustPick = true, Text = port + her + (first ? "\n\nHarrow adds $" + bonus.ToString("N0") + " for the tour." : "") });
        }
    }
}

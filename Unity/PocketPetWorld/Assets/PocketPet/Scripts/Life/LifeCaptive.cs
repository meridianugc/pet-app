using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Going down in Karsa with nobody beside you. You wake up in the back of the old fort with your hands tied. Work the rope
    /// loose while he's looking at his cards, get him to come over, take his keys, find your gun, and walk out past the ones who
    /// think you're still in there. Or, if the people at Post Nine think enough of you, they come and get you first.
    public partial class Life
    {
        const int CellStage = 70;
        /// Another story can take you somewhere else instead: return true and nothing here happens.
        internal System.Func<bool> TakenElsewhere;
        bool InTheCell => OnContract && missionStage == CellStage && cellStep < 3;
        bool MayBeTaken => InKarsaCity && !OnPass && !OnPort && karsa.Varos.Places.Count > 0 && (!Shooting || tourBlood) && (Save.captured == 0 || Random.value < 0.55f);

        const float CellX = 203.4f, BarsZ = 344.9f, RopeTakes = 7, CellGateX = 206.5f;      // the city's meters
        int cellStep, jailerDoes; float cellT, ropeT, cellCaught, jailerAt, rescueAt; bool rescued, cellLoud, cellSaidRope; Foe jailer; Transform cellDoor, cellCrate; readonly List<Vector2Int> cellBars = new List<Vector2Int>(); Vector2Int cellGate; Vector3 cellOut; readonly Escort jailerLegs = new Escort();

        void TakenPrisoner() { if (TakenElsewhere != null && TakenElsewhere()) return; StartCoroutine(IntoTheCell()); }

        IEnumerator IntoTheCell()
        {
            contractBusy = true; Hud.CloseModal(); yield return Curtain(1, 0.6f); Gore.Clean(You.Look); SquadMeets();
            TourClear(); EndMission(); ClearFoes(); TourLight(true, new Vector2(197, 331), new Vector2(210, 331), new Vector2(202, 316)); WarLight.Lamp(CT(209.6f, 341.2f) + Vector3.up * 2.4f, 12, new Color(1, 0.74f, 0.44f) * 1.7f); RadioFresh();
            mission = ContractMission; missionStage = CellStage; stageAt = karsaFightAt = Time.time; order = CrewOrder.Cover; Save.captured++; Save.tourDay++; Save.hp = 60; Save.armor = 0; Save.plates = 0; mag = -1; magGun = -1; cityTrail.Clear(); crouched = false; firing = false; gunOut = false; civHits = 0; pulledUp = true; You.ResetAll(); SquadBack(); SquadAway(); CellSetUp();
            You.Place(CityStandAt(205.2f, 346.3f, 2), 180); DeployCamera(180); Rig.ShoulderFrom(180); if (!Shooting) Save.Write(); yield return null; yield return null; yield return null; yield return Curtain(0, 1.6f); contractBusy = false;
            Hud.Say("Your hands are tied. It smells of goats.", Hud.Gold, 3.6f);
        }

        void CellSetUp()
        {
            cellStep = 0; cellT = ropeT = cellCaught = 0; rescued = cellLoud = cellSaidRope = false; lakeNoGun = true; gogglesOn = false; rescueAt = Random.Range(75f, 105f);
            WarProps.Put("cell", tourLoose).position = CT(CellX, BarsZ); cellDoor = WarProps.Put("celldoor", tourLoose); cellDoor.position = CT(CellX + 2.6f, BarsZ); var far = WarProps.Put("celldoor", tourLoose); far.position = CT(CellX + 7, BarsZ);
            var desk = WarProps.Put("guarddesk", tourLoose); desk.position = CT(209.6f, 340.5f); cellCrate = WarProps.Put("crate", tourLoose); cellCrate.position = CT(211.2f, 339.4f); cellCrate.localScale = Vector3.one * 0.6f;
            void Bar(float x, float z) { var c = HouseGrid.ToCell(CT(x, z)); karsa.Grid.Block(c); cellBars.Add(c); }
            cellGate = HouseGrid.ToCell(CT(CellGateX, 344.5f)); for (int i = 0; i < 10; i++) if (i != 3) Bar(203.5f + i, 344.5f); karsa.Grid.Block(cellGate); cellBars.Add(cellGate); for (int i = 0; i < 4; i++) Bar(207.5f, 345.5f + i); Bar(209.5f, 340.5f);
            var at = CT(209.7f, 341.5f); jailer = Talon(at, true, 60); MakeCalm(jailer, at); jailer.Story = true; jailerLegs.B = jailer.Body; jailerLegs.Way.Clear(); jailerDoes = 0; jailerAt = Time.time + Random.Range(6f, 9f); jailer.Body.transform.rotation = Quaternion.Euler(0, 180, 0);
            Guards(new Rect(191, 326, 22, 7), 4); Guards(new Rect(194, 306, 16, 12), 2); cellOut = CityStandAt(202, 286, 12); SetObjective(CT(204, 347.6f), "Rub the rope against the hook, when he isn't looking"); if (objBeacon != null) objBeacon.SetActive(false);
        }

        void CellClear() { foreach (var c in cellBars) karsa.Grid.Block(c, false); cellBars.Clear(); jailer = null; cellDoor = cellCrate = null; rescued = false; }

        // ---------- The one with the keys ----------

        /// 0 at his cards with his back to you, 1 turned round and looking, 2 on his way over, 3 leaning on the bars, 4 going back.
        void JailerTick(Foe f, float dt)
        {
            if (f.AlertAt > 0 && Time.time >= f.AlertAt && cellStep >= 3) { Alert(f); return; } f.AlertAt = -1; f.Wary = 0; var t = f.Body.transform; var me = You.transform.position; float turn = 180;
            switch (jailerDoes)
            {
                case 0: f.Body.Play("idle", false, true); if (Time.time > jailerAt) { jailerDoes = 1; jailerAt = Time.time + Random.Range(2.6f, 4.2f); if (Random.value < 0.5f) NpcLine(f.Body, new[] { "Quiet in there.", "You hungry? Me too.", "They'll come for you at six." }[Random.Range(0, 3)], 2.2f); } break;
                case 1: { f.Body.Play("idle", false, true); var l = Flat(me - f.Pos); turn = l.sqrMagnitude > 0.1f ? Quaternion.LookRotation(l).eulerAngles.y : 0; if (Time.time > jailerAt) { jailerDoes = 0; jailerAt = Time.time + Random.Range(7f, 12f); } break; }
                case 2: if (Lead(jailerLegs, CT(CellGateX, 344.0f), 1.5f, dt, 0.25f)) { jailerDoes = 3; jailerAt = Time.time + 8; NpcLine(f.Body, new[] { "Water? There's no water. There's a war.", "What. What do you want?", "Shh. I had a good hand." }[Random.Range(0, 3)], 2.6f); } return;
                case 3: f.Body.Play("idle", false, true); if (jailerAt - Time.time > 6.2f) turn = 0; if (Time.time > jailerAt) jailerDoes = 4; break;
                case 4: if (Lead(jailerLegs, CT(209.7f, 341.5f), 1.4f, dt, 0.3f)) { jailerDoes = 0; jailerAt = Time.time + Random.Range(7f, 11f); } return;
            }
            t.rotation = Quaternion.Slerp(t.rotation, Quaternion.Euler(0, turn, 0), dt * 4.5f);
        }
        bool JailerLooks => jailer != null && jailer.Active && jailerDoes == 1 && Vector3.Angle(jailer.Body.transform.forward, Flat(You.transform.position - jailer.Pos)) < 50;

        // ---------- Every frame ----------

        void CellTick(float dt, Vector3 me, int left)
        {
            jobButtonUp = false; cellT += dt; bool up = jailer != null && jailer.Active;
            if (!rescued && cellStep < 3 && grab == null && cellT > rescueAt && TheyWould) StartCoroutine(TheyCome());
            if (cellStep < 2 && !up && !rescued) { cellStep = 2; JobText("Take his keys"); }
            switch (cellStep)
            {
                case 0:
                {
                    bool near = Flat(me - CT(204, 347.3f)).magnitude < 2.1f, held = scoreHeld || jobHeld; JobText(!near ? "There's a hook in the wall. Rub the rope against it" : JailerLooks ? "He's looking. Stop" : "Rub the rope against the hook, when he isn't looking"); if (!near) break;
                    JobButton("scissors", null, ropeT / RopeTakes, JailerLooks ? Hud.Coral : Hud.Gold); if (!held) { cellCaught = Mathf.Max(0, cellCaught - dt); break; }
                    if (JailerLooks) { cellCaught += dt; if (cellCaught > 0.7f) { cellCaught = -2; ropeT = Mathf.Max(0, ropeT - 2.5f); NpcLine(jailer.Body, "Hey! Hands. Where I can see them.", 2.4f); Haptics.Hit(0.6f); Sfx("impactSoft_medium_000", 0.6f); } break; }
                    if ((int)(ropeT / 0.8f) != (int)((ropeT + dt) / 0.8f)) Sfx("impactSoft_medium_00" + Random.Range(0, 2), 0.12f); ropeT += dt; if (ropeT < RopeTakes) break; cellStep = 1; scoreHeld = false; Sfx("ui_confirmation_002", 0.4f); Haptics.Hit(0.4f); Hud.Say("Your hands are free. He doesn't have to know that.", Hud.Mint, 3); break;
                }
                case 1:
                {
                    bool near = Flat(me - CT(CellGateX, 345.6f)).magnitude < 1.7f; if (jailerDoes == 3) { bool back = jailerAt - Time.time < 5.8f; JobText(back ? near ? "Now" : "Get to the bars" : "Wait until he turns round"); if (back && near && grab == null) JobButton("boxing-glove", ThroughTheBars); break; }
                    JobText(jailerDoes == 2 ? "He's coming" : near ? "Get him to come over" : "Go to the cell door"); if (near && (jailerDoes == 0 || jailerDoes == 1)) JobButton("speech-balloon", CallHim); break;
                }
                case 2: if (Flat(me - CT(CellGateX, 345.6f)).magnitude < 1.8f) { JobText("Take his keys"); if (HoldFor(dt, 1.4f, "key", null)) OpenTheCell(); } else JobText("Go to the cell door"); break;
                case 3: if (cellCrate != null && Flat(me - cellCrate.position).magnitude < 2 && HoldFor(dt, 1.1f, "handgun", null)) GotGunBack(); break;
                case 4:
                    if (!cellLoud && foes.Exists(f => f.Team == 2 && f.Active && !f.Calm)) { cellLoud = true; karsaFightAt = Time.time; JobText(rescued ? "Get to the truck" : "They know. Run"); if (!rescued) StartCoroutine(TheyFollow()); } if (cellLoud) KarsaStragglers(left);
                    if (Flat(me - cellOut).magnitude < (rescued ? 5 : 8)) CellOver(); break;
            }
            if (!jobButtonUp && (cellStep < 4 || !Bandage(dt, me))) ShowScoreButton(null);
        }

        void CallHim() { if (jailer == null || !jailer.Active || jailerDoes > 1) return; jailerDoes = 2; jailerLegs.Way.Clear(); Hud.Say("You: Hey. Hey! Water.", Hud.Gold, 2); Sfx("ui_click_002", 0.4f); }

        /// He's got his back against the bars and your hands go through them.
        void ThroughTheBars()
        {
            if (jailer == null || !jailer.Active || grab != null) return; jailer.Body.transform.rotation = Quaternion.Euler(0, 180, 0); StartGrab(jailer, KnifeHands.Move.Choke); if (grab == null) return; float x = jailer.Pos.x; grab.Dir = Vector3.back; grab.TheirTo = new Vector3(x, 0, CT(0, 344.62f).z); grab.MyTo = new Vector3(x, 0, CT(0, 345.2f).z); ShowScoreButton(null);
        }

        void OpenTheCell()
        {
            if (cellStep >= 3) return; cellStep = 3; karsa.Grid.Block(cellGate, false); cellBars.Remove(cellGate); StartCoroutine(SwingCell()); Sfx("lock_pick", 0.6f); SetObjective(cellCrate.position, "Your gun is in the crate");
        }
        IEnumerator SwingCell() { var d = cellDoor; OmenPlay("AirAudio/under_shutter", CT(CellGateX, BarsZ) + Vector3.up, 0.25f); for (float t = 0; t < 1 && d != null; t += Time.deltaTime / 0.9f) { d.localRotation = Quaternion.Euler(0, Mathf.SmoothStep(0, 104, t), 0); yield return null; } }

        void GotGunBack() { cellStep = 4; stageAt = Time.time; lakeNoGun = false; gogglesOn = true; Save.armor = ArmorFull * 0.6f; Save.plates = 2; Sfx("ui_confirmation_002", 0.5f); PlayClip(Arms.Sound("rack"), 0.5f); SetObjective(cellOut, rescued ? "Get to the truck" : "Out by the south gate, quietly"); }

        IEnumerator TheyFollow() { yield return new WaitForSeconds(11); if (InKarsaCity && missionStage == CellStage && cellStep == 4) CityPatrol(You.transform.position); }

        // ---------- They come for you ----------

        /// Two of them at least, and one who'd walk into that fort for you.
        bool TheyWould => squad.Count >= 2 && squad.Exists(a => HandOf(a.Who) is SquadHand h && h.trust >= 55);

        IEnumerator TheyCome()
        {
            rescued = true; ParkTruck(203.5f, 298, 180); cellOut = CityStandAt(200.5f, 298, 4); var best = squad[0]; foreach (var a in squad) if (HandOf(a.Who) is SquadHand h && HandOf(best.Who) is SquadHand b && h.trust > b.trust) best = a;
            Hud.Say("A whistle, outside. Two notes. You know that whistle.", Hud.Gold, 3); yield return new WaitForSeconds(3.4f); if (missionStage != CellStage) yield break;
            var door = CT(207.7f, 336.5f); Blow(door, 4, 0, false, 1.4f); WarLight.Flash(door + Vector3.up * 2, 30, 26, 0.25f); JobText("Get down!"); foreach (var a in squad) { a.Aboard = false; a.Body.gameObject.SetActive(true); if (a.Held != null) a.Held.SetActive(true); a.Hp = 100; } AllIn(); squadGoal = null; SquadRound(CT(204, 334)); cityTrail.Clear();
            foreach (var f in foes.ToArray()) if (f.Active && f.Calm) { Alert(f); f.NextShot = Time.time + Random.Range(2.5f, 5f); } cellLoud = true; karsaFightAt = Time.time; Radio(best.Name, "GO GO GO! " + (Save.hands.Exists(h => h.lost) ? "Not another one! Not this time!" : "We're not leaving without you!"), 3); squadGoal = CT(207.7f, 340);
            for (float t = 0; t < 12 && missionStage == CellStage && (jailer != null && jailer.Active || Flat(best.Pos - CT(CellGateX, 343)).magnitude > 4.5f || t < 4); t += Time.deltaTime) { if (t > 7 && jailer != null && jailer.Active) { lastShotFrom = CT(207.7f, 338) + Vector3.up * 1.3f; lastShotPower = 1; HitFoe(jailer, 200, jailer.Pos + Vector3.up * 1.2f); } yield return null; } squadGoal = null; if (missionStage != CellStage || cellStep >= 4) yield break;
            if (cellStep < 3) OpenTheCell(); best = best.Active ? best : squad.Find(a => a.Active) ?? best; Radio(best.Name, new[] { "Did you think we'd leave you here?", "You look terrible. Here. Take this. Move.", "Nobody at the post could sleep. So. Hi." }[Random.Range(0, 3)], 3.4f); GotGunBack(); Save.hp = Mathf.Max(Save.hp, 80); JobText("Get to the truck");
        }

        // ---------- Out, or not ----------

        void CellOver()
        {
            missionStage = 99; firing = false; You.ResetAll(); if (objBeacon != null) objBeacon.SetActive(false); ShowScoreButton(null); Sfx("jingle_skill", 0.8f); string news = rescued ? SquadAfterJob(true, 0) : ""; if (rescued) foreach (var h in OnPayroll) Trusts(h, 6); int drawer = rescued ? 0 : 2400; if (drawer > 0) Earn(drawer, "What was in his crate"); if (!Shooting) Save.Write();
            Hud.OpenDial("Out", new List<RadialDial.Item> { new RadialDial.Item { Label = "Post Nine", Icon = "tent", Pick = () => StartCoroutine(BackToPost("fire")) }, new RadialDial.Item { Label = "Fly home", Icon = "airplane", Pick = LeaveKarsa } },
                new RadialDial.Options { Icon = "key", MustPick = true, Text = (rescued ? "Nobody talks in the truck. Somebody puts a jacket round you, and somebody else keeps a hand on your shoulder the whole way, as if you might fall out." + news : (cellLoud ? "You run until you can smell the river, and then you walk, because your legs have stopped asking you." : "Nobody shouts. Nobody shoots. It'll be morning before they open that door and find him in there instead of you.") + "\n\nThere was $" + drawer.ToString("N0") + " under your gun in the crate. You didn't leave that either.") });
        }

        /// Down again in there: nobody drags you back to the cell. They think you're finished.
        void CellDown()
        {
            Gore.Clean(You.Look); if (rescued) SettleWounded(false); Save.hp = 40; Save.armor = 0; HomeFromKarsa(); Sfx("ui_error_004", 0.6f);
            Hud.OpenDial("Somebody's cart", new List<RadialDial.Item> { new RadialDial.Item { Label = "Go home", Icon = "house", Pick = () => { } } }, new RadialDial.Options { Icon = "broken-heart", MustPick = true, Text = "They left you by the wall of the fort with the rest of the rubbish. That was their mistake.\n\nAn old man with a donkey has seen it before. He puts you under the melons, and he doesn't look round once." });
        }
    }
}

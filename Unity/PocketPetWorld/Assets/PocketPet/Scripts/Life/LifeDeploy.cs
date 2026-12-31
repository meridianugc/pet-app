using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Infantry deployments (Army part 2). From the command post at Camp Ironwood an infantry
    /// soldier ships out to FOB Anvil outside Saltwell, a desert market town held in part by the
    /// Red Talon militia. Captain Brooks gives the mission on a dial, then you go out on foot with
    /// your squad: Sgt. Cole, Spc. Okafor, Pvt. Ruiz and Pfc. Lindqvist.
    ///
    /// Orders matter: stay with the squad, hold fire until the sergeant says weapons free, and
    /// never hit a civilian. Each broken order is a reprimand on the debrief. Missions pay a
    /// combat bonus, count toward medals and score the "Ship out" task for the day. Go down and
    /// you're flown back to camp by medevac. Your issued rifle and its ammo are the Army's.
    public partial class Life
    {
        public bool Deployed { get; private set; }
        Workplace deployMap, desertMap, snowMap, jungleMap;   // deployMap is wherever you're deployed now: a theater or the naval station
        int theater;   // 0 Saltwell in the desert, 1 Kessel in the snow, 2 Tamaru in the jungle
        static readonly int[] TheaterLevel = { 1, 2, 3 };
        Workplace TheaterMap
        {
            get
            {
                if (theater == 1) { if (snowMap == null) snowMap = Workplace.Build(transform, "deploysnow", new Vector3(4400, 0, 1400)); return snowMap; }
                if (theater == 2) { if (jungleMap == null) jungleMap = Workplace.Build(transform, "deployjungle", new Vector3(4400, 0, 2600)); return jungleMap; }
                return Deploy;
            }
        }
        // Nobody issues contractors a uniform: everybody turns up in their own.
        static readonly int[] ContractTop = { 112, 111, 113, 104 }, ContractPants = { 112, 111, 113, 112 };
        int Camo => OnContract ? 111 : deployMap != null && deployMap.Theme == 1 ? 105 : deployMap != null && deployMap.Theme == 2 ? 112 : 111;
        string CamoHex => OnContract ? "#4B463A" : Camo == 105 ? Avatar.Uniforms[5] : Camo == 112 ? "#454C35" : "#8E7A54";
        /// Mission words name the town and base you're at.
        string Here(string s) => deployMap == null || deployMap.Theme == 0 ? s : s.Replace("Saltwell", deployMap.TownName).Replace("FOB Anvil", deployMap.BaseName);
        Workplace Deploy
        {
            get
            {
                if (desertMap == null) desertMap = Workplace.Build(transform, "deploy", new Vector3(4400, 0, 200));
                return desertMap;
            }
        }

        static readonly (string id, string name, string icon, string blurb, int level, string group)[] Missions =
        {
            ("patrol", "Patrol the market", "eyes", "Walk the Saltwell market with the squad and show the town we're here. Rules of engagement: you do not fire first. Weapons free only on the sergeant's call.", 1, "infantry"),
            ("compound", "Clear the compound", "bomb", "Red Talon is storing rifles in a walled compound in the north-east of town. Push in, clear it and put a charge on the weapons cache.", 1, "infantry"),
            ("rescue", "Rescue the aid worker", "handshake", "An aid worker from the clinic was taken last night. Intel says she's held in a house at the west end of the main street. Bring her back to the FOB alive.", 2, "infantry"),
            ("hold", "Hold the line", "shield", "Scouts see Red Talon trucks massing in the dunes. Dig in outside the gate and hold until the helicopters arrive.", 3, "infantry"),
            ("convoy", "Escort the convoy", "package", "Two Ram trucks are taking medicine and water to the Saltwell market. Your tank leads. Red Talon wants those trucks. Don't let them have them.", 1, "armor"),
            ("roadblock", "Break the roadblock", "bomb", "Red Talon threw up a roadblock at the east end of the main street with gun trucks behind it. Roll up and break it.", 2, "armor"),
            ("duel", "Tank duel", "bullseye", "Two old Red Talon tanks are crossing the dunes toward the FOB. Meet them in the open and stop them.", 3, "armor"),
            ("insert", "Troop drop", "helicopter", "Fly Sergeant Cole's squad to a landing zone north of the Red Talon compound, then cover them from the air while they take it.", 1, "aviation"),
            ("medevac", "Medevac run", "hospital", "A soldier is down in the Saltwell market and Red Talon is shooting at anyone who comes near. Land, load him and get him to the aid station.", 2, "aviation"),
            ("gunrun", "Gun run", "bomb", "Three Red Talon gun trucks and their fighters are moving on the FOB through the dunes. Hunt them down from the air.", 3, "aviation"),
            ("harbor", "Guard the harbor", "anchor", "Take the Stalwart out past the breakwater and stand guard. Red Talon fast boats have been probing the harbor. Weapons tight: fishermen work these waters.", 1, "navy"),
            ("freighter", "Stop the arms freighter", "ship", "A freighter loaded with rifles is running for the Red Talon coast with two gunboats. Catch her and sink her before she reaches the anchorage.", 2, "navy"),
            ("escort", "Escort the convoy", "package", "Two supply ships for the Saltwell garrison have to get through the strait. Red Talon will throw everything they have at them.", 3, "navy"),
            ("recon", "Silent recon", "camera", "Take Ironwood Deep up to the Red Talon anchorage without being heard, and photograph the freighter and her escort through the periscope. Look, don't shoot.", 1, "sub"),
            ("sink", "Sink the arms freighter", "bullseye", "An arms freighter is running for the Talon coast with two gunboats. Get ahead of her at periscope depth and torpedo her.", 2, "sub"),
            ("wolf", "Convoy hunt", "bomb", "A Red Talon convoy: two freighters and three gunboats hunting for you. Sink both freighters and get home.", 3, "sub"),
            ("intercept", "Intercept the bombers", "airplane", "Two Red Talon bombers and a fighter escort are coming down from the north to bomb Anvil Strip. Take off, find them and shoot them down before they get there.", 1, "jet"),
            ("dogfight", "Win the sky", "crossed-swords", "Red Talon is flying fighters over the range. Clear the sky, then deal with whatever they send next.", 2, "jet"),
            ("strike", "Strike the depot", "bomb", "Red Talon's arms depot sits in the north valley under two SAM sites and a fighter patrol. Knock out the SAMs, then put a guided bomb on the depot.", 3, "jet"),
            ("karsa", "One street in Karsa", "shield", "Walk the street to the clock tower with four people from Harrow.", 0, "contract"),
        };

        static readonly string[] ArmyNames = { "Sgt. Cole", "Spc. Okafor", "Pvt. Ruiz", "Pfc. Lindqvist" };
        string[] SquadNames => OnContract ? squadWho.ConvertAll(w => SquadFaces[w].Name).ToArray() : ArmyNames;
        static readonly string[] SquadModels = { "Casual_Bald", "Worker_Female", "Casual3_Male", "Casual2_Female" };
        static readonly Color RadioColor = new Color(0.55f, 0.78f, 0.42f);

        class Civ { public Avatar Body; public Vector3 Home, Goal; public bool Down, Fleeing; public float NextWander; }

        readonly List<Ally> squad = new List<Ally>();
        readonly List<Civ> civs = new List<Civ>();
        int mission = -1, missionStage, waveNo, issuedGun = -1, missionDowned;
        float stageAt, straggleFor, lastReprimandAt = -99, chargeAt = -1, nextWaveAt;
        bool holdFire, deployedAtNight;
        readonly List<string> reprimands = new List<string>();
        int civHits, firedEarly, straggles;
        Vector3 objective; string objectiveText = "";
        GameObject objBeacon, deployVest;
        Avatar hostage;
        RectTransform objChip; Text objLabel, objMeters;

        static int GunKey(string key) { int i = System.Array.FindIndex(Arms.Guns, g => g.Key == key); return i < 0 ? 4 : i; }

        int IssuedGun()
        {
            if (OnContract) return lakeOn ? GunKey("m4a1") : RoleGun(Save.role);
            switch (Save.armyRoute)
            {
                case "gunner": return GunKey("m60");
                case "sniper": return GunKey("m14");
                default: return GunKey("m4a1");
            }
        }

        // ---------- Shipping out and coming home ----------

        /// The act at the command post: infantry only, Private and up, one deployment a day.
        string DeployBlocked(LifeSave s)
        {
            if (s.army < 2) return "Finish boot camp first";
            if (RouteGroup == "") return "Pick a route first";
            if (s.careerLevel < 1) return "Recruits don't deploy. Make Private first";
            return null;
        }

        public void ShipOut()
        {
            var why = DeployBlocked(Save);
            if (why != null) { Toast(why, true); return; }
            if (AtSea)
            {
                Hud.OpenDial("Ship out", new List<RadialDial.Item>
                {
                    new RadialDial.Item { Label = "Report aboard", Icon = "ship", Sub = OnSub ? "Fly to Port Ironwood and join Ironwood Deep" : "Fly to Port Ironwood and join the Stalwart", Pick = () => StartCoroutine(FlyOut()) },
                    new RadialDial.Item { Label = "Not today", Icon = "door", Pick = () => { } },
                }, new RadialDial.Options { Icon = "anchor", Text = "Captain Brooks: \"The Navy's asking for you. Naval Station Port Ironwood is on the coast north of here. Red Talon runs guns by sea to the desert, and the fleet stops them. Commander Reyes has the destroyer Stalwart, XO Park the submarine Ironwood Deep. Report to the operations room.\"" });
                return;
            }
            if (Save.armyRoute == "jetpilot")
            {
                Hud.OpenDial("Ship out", new List<RadialDial.Item>
                {
                    new RadialDial.Item { Label = "Wheels up", Icon = "airplane", Sub = "Fly to FOB Anvil and the Shrike squadron", Pick = () => StartCoroutine(FlyOut()) },
                    new RadialDial.Item { Label = "Not today", Icon = "door", Pick = () => { } },
                }, new RadialDial.Options { Icon = "airplane", Text = "Captain Brooks: \"The Shrikes fly out of the strip south of FOB Anvil. Red Talon has old fighters, bombers and missile sites out there, and you're what keeps them off our people's heads. Your jet's fueled.\"" });
                return;
            }
            // Three theaters: the desert first, the mountains and the jungle as you rise.
            var go = new List<RadialDial.Item>();
            string[] names = { "Saltwell", "Kessel", "Tamaru" }, icons = { "desert", "snow-capped-mountain", "evergreen-tree" };
            string[] subs = { "Desert market town. Fly to FOB Anvil with your squad", "Mountain village in deep snow. Fly to FOB Glacier", "River village in the jungle. Fly to FOB Viper" };
            for (int t = 0; t < 3; t++)
            {
                int k = t; bool open = Save.careerLevel >= TheaterLevel[t];
                go.Add(new RadialDial.Item { Label = names[t], Icon = icons[t], Sub = open ? subs[t] : "Opens at rank " + RankName(TheaterLevel[t]), Enabled = open, Pick = () => { theater = k; StartCoroutine(FlyOut()); } });
            }
            go.Add(new RadialDial.Item { Label = "Not today", Icon = "door", Pick = () => { } });
            Hud.OpenDial("Ship out", go, new RadialDial.Options { Icon = "airplane", Text = "Captain Brooks: \"Red Talon is in three places now. Saltwell, a market town in the desert. Kessel, up in the snow in the mountains. And Tamaru, a river village in the jungle. Most people in all three just want to live in peace. Pick where you go, and I'll give you the mission on the ground.\"" });
        }

        IEnumerator FlyOut()
        {
            var map = AtSea ? Fleet : Save.armyRoute == "jetpilot" ? Deploy : TheaterMap;
            deployMap = map;
            Deployed = true;
            deployMap.gameObject.SetActive(true);
            You.ResetAll();
            if (InCar) ExitCar();
            workCard.gameObject.SetActive(false);
            // Desert kit: tan uniform, helmet, a plate carrier and the issued rifle.
            if (AtSea)
            {
                // Navy working uniform: blue shirt and trousers, a blue ball cap.
                You.Look.Rebuild(Save.body, Save.skin, Save.hair, 102, 102, 100, 1, 0);
                You.Hands?.Restart();
                var cap = ArmyKit.Hat(You.Look, ArmyKit.Cap);
                if (cap != null) ArmyKit.Tint(cap, "#22304A", 0.2f);
            }
            else
            {
                // Tan in the desert, winter white in the snow, dark green in the jungle.
                int camo = Camo;
                You.Look.Rebuild(Save.body, Save.skin, Save.hair, camo, camo, 100, 1, 0);
                You.Hands?.Restart();
                ArmyKit.Hat(You.Look, ArmyKit.Helmet);
            }
            issuedGun = IssuedGun();
            if (!Save.guns.Contains(issuedGun)) { Save.guns.Add(issuedGun); Save.armyIssued = issuedGun; }
            Save.gun = issuedGun; mag = -1; magGun = -1;
            You.Grid = map.Grid;
            You.Place(AtSea ? map.FleetSpawn : map.FobSpawn, AtSea ? 180 : 0);
            if (RouteGroup == "infantry") SpawnSquad();
            DeployCamera(AtSea ? 180 : 0);
            Sfx("ui_open_002", 0.5f);
            yield return null;
            if (!AtSea) DressDeployVest();
            OpenMissions(true);
        }

        void DeployCamera(float yaw)
        {
            var m = deployMap;
            // Wider than the map, so the over-the-shoulder camera treats it as outdoors.
            Rig.Mode = CameraRig.View.Overview;
            Rig.Bounds = new Rect(m.O.x - 60, m.O.z - 60, m.W + 120, m.D + 120);
            Rig.FollowTarget = You.transform;
            Rig.Focus = You.transform.position; Rig.Yaw = yaw; Rig.Pitch = 14; Rig.Distance = 4.5f;
            Rig.Snap();
        }

        void DressDeployVest()
        {
            if (deployVest != null) { deployVest.GetComponent<Vests>().Off(); deployVest = null; }
            if (vestLook != null) { vestLook.Off(); vestLook = null; vestKind = -1; }   // the army's vest goes on instead of your own
            deployVest = Vests.Wear(You.Look, 2, CamoHex);
        }

        /// Back to Camp Ironwood, by the C-17 or the medevac bird.
        void FlyBackToCamp()
        {
            if (OnContract) { HomeFromKarsa(); return; }
            EndMission();
            if (myShip != null) LeaveShip();
            ClearShips();
            ClearSquad();
            ClearFoes();
            Deployed = false;
            gunOut = false; firing = false; reloadUntil = 0;
            if (deployVest != null) { deployVest.GetComponent<Vests>().Off(); deployVest = null; }
            ReturnIssuedGun();
            // The theaters, the naval station and the jet range are big: drop them once you're home
            // so they don't sit in the phone's memory. They're built again next time you ship out.
            TakeDown(ref desertMap); TakeDown(ref snowMap); TakeDown(ref jungleMap); TakeDown(ref fleetMap);
            deployMap = null;
            if (jetRange != null)
            {
                foreach (var f in jetRange.GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh != null && f.sharedMesh.name == Kit.KitMesh) Destroy(f.sharedMesh);
                Destroy(jetRange); jetRange = null;
            }
            var w = Camp;
            ArmyDress(true);
            You.Grid = w.Grid;
            You.Place(w.St["brief"].Stand, w.St["brief"].Face);
            CampCamera(w);
            Rig.Snap();
            workCard.gameObject.SetActive(true);
            RefreshWorkCard();
            if (objChip != null) objChip.gameObject.SetActive(false);
        }

        void ReturnIssuedGun()
        {
            if (Save.armyIssued >= 0) { Save.guns.Remove(Save.armyIssued); Save.armyIssued = -1; }
            if (Save.gun >= 0 && !Save.guns.Contains(Save.gun)) Save.gun = Save.guns.Count > 0 ? Save.guns[0] : -1;
            mag = -1; magGun = -1;
        }

        /// Gone down out there: the squad drags you to the helicopter and you wake up at camp.
        void Medevac()
        {
            if (OnConvoy) { RoadDown(); return; }
            if (OnContract) { KarsaDown(); return; }
            Gore.Clean(You.Look);
            int lost = mission;
            bool jet = InJet;
            Save.hp = 65; Save.armor = 0;
            Save.perf = Mathf.Clamp(Save.perf - 3, 0, 100);
            FlyBackToCamp();
            You.ResetAll();
            Sfx("ui_error_004", 0.6f);
            bool sea = AtSea;
            Hud.OpenDial("Medevac", new List<RadialDial.Item> { new RadialDial.Item { Label = "Back on my feet", Icon = "hospital", Pick = () => { } } },
                new RadialDial.Options { Icon = "hospital", MustPick = true, Text = (jet ? "You pull the handle and the seat fires you out into the sky. The chute snaps open, the desert comes up fast, and a rescue helicopter is there before the dust settles." : sea ? "\"Abandon ship!\" Cold water, then a rescue swimmer's arms round you and the rotor wash of a helicopter." : "Everything goes dark. You hear rotors, then Okafor's voice: \"Stay with me!\"") + "\n\nYou wake up in the Camp Ironwood aid station. The Army covers the bill." + (lost >= 0 ? " The squad pulled back and " + Missions[lost].name.ToLower() + " will have to wait." : "") + "\n\nPerformance -3" });
        }

        // ---------- The squad ----------

        void SpawnSquad()
        {
            ClearSquad();
            var map = deployMap;
            if (OnContract) PickSquad(); var names = SquadNames;
            for (int i = 0; i < names.Length; i++)
            {
                var face = OnContract ? SquadFaces[squadWho[i]] : null;
                var body = Avatar.Spawn(map.transform, face != null ? face.Model : SquadModels[i], face != null ? face.Skin : (i * 2 + 1) % 6, face != null ? face.Hair : (i * 3) % 8, OnContract ? ContractTop[i % 4] : Camo, OnContract ? ContractPants[i % 4] : Camo, names[i], -1, 1, i % 2 == 0 ? 2 : 0);   // boots, not trainers
                body.transform.position = map.FobSpawn + new Vector3(-2.4f + i * 1.6f, 0, -1.6f - (i % 2));
                body.transform.rotation = Quaternion.identity; if (OnFront) body.gameObject.AddComponent<SandFeet>();
                body.Play("idle", false, true);
                ArmyKit.Hat(body, ArmyKit.Helmet);
                int gun = face != null ? GunKey(TradeGun(face.Does)) : i == 1 ? GunKey("m60") : GunKey("m4a1");
                var a = new Ally { Body = body, Name = names[i], Gun = gun, Strafe = i % 2 == 0 ? 1 : -1 }; if (face != null) { a.Who = squadWho[i]; SuitsTemper(a, face); }
                a.Held = Arms.Make(map.transform, gun);
                var h = a.Held.AddComponent<GunHold>(); h.Hand = body.Hand; h.Owner = body.transform;
                Vests.Wear(body, 2, CamoHex);
                squad.Add(a);
            }
        }

        void ClearSquad()
        {
            foreach (var a in squad) { HeartOff(a); if (a.Held != null) Destroy(a.Held); if (a.Stars != null) Destroy(a.Stars); if (a.Body != null) Destroy(a.Body.gameObject); }
            squad.Clear();
            if (hostage != null) { Destroy(hostage.gameObject); hostage = null; }
            foreach (var c in civs) if (c.Body != null) Destroy(c.Body.gameObject);
            civs.Clear();
        }

        Ally Cole => squad.Count > 0 ? squad[0] : null;

        void Radio(string who, string line, float secs = 3f)
        {
            line = Here(line); if (OnContract) { line = WithStands(line); who = Stand(who); }
            Hud.Say(who + ": " + line, RadioColor, secs);
            int idx = System.Array.IndexOf(SquadNames, who);
            Voice.Say(line, OnContract ? System.Array.Exists(SquadFaces, f => f.Name == who && f.Female) : idx == 1 || idx == 3, Mathf.Max(0, idx) + 2, idx == 0 ? 0.85f : 1f);
        }

        /// Red Talon shoot at whoever is closest that they can see: you or one of the squad.
        void SquadAim(Foe f, ref Vector3 me, ref bool hidden, out Ally ally)
        {
            ally = null;
            var p = f.Pos;
            float best = hidden ? 40 : Flat(me - p).magnitude;
            foreach (var a in squad)
            {
                if (!a.Active) continue;
                float d = Flat(a.Pos - p).magnitude;
                if (d < best && Clear(p, a.Pos)) { best = d; ally = a; }
            }
            if (ally != null) { me = ally.Pos; hidden = false; }
        }

        void SquadTick(float dt)
        {
            var me = squadGoal ?? You.transform.position;
            bool fight = foes.Exists(f => f.Team == 2 && f.Active);
            bool medic = OnContract ? RoleIs(FieldMedic) : Save.armyRoute == "medic";
            for (int i = 0; i < squad.Count; i++)
            {
                var a = squad[i];
                if (a.Body == null || a.Aboard) continue;
                var p = a.Pos; if (InKarsaCity && a.Held != null && a.Held.TryGetComponent(out GunHold carried)) carried.Raise = AtBase ? 0 : -1;      // nobody points a rifle about at home
                if ((lakeOn || postsOn) && !a.Down && LakeMate(i, a, dt)) continue;
                if (a.Dead) continue; if (a.Down && a.Bleeding) { BleedTick(a, dt); if (!a.Bleeding) continue; }
                if (!a.Down && HelpTick(a, dt)) continue;
                if (a.Down)
                {
                    if (!a.Frozen && Time.time - a.DownAt > 1.3f) { a.Frozen = true; if (!a.Body.Limp) a.Body.Freeze("death"); }
                    if (a.Bleeding) continue;
                    // A medic patches them up on the spot; otherwise they get themselves back up in a while.
                    bool patched = medic && Flat(me - p).magnitude < 2.2f && Time.time - a.DownAt > 1.5f;
                    if (patched || Time.time - a.DownAt > (fight ? 18 : 6))
                    {
                        a.Down = false; a.Frozen = false; a.Hp = patched ? 90 : 55;
                        Gore.GetUp(a.Body);
                        a.Body.Play("standup", true);
                        a.NextShot = Time.time + 1.4f;
                        NpcLine(a.Body, patched ? "Thanks, Doc." : "I'm good. Keep moving.", 2f);
                        if (patched) { GiveXp(Skill.Fitness, 10); Burst(a.Body.transform.position + Vector3.up * 1.6f, Hud.Mint); }
                    }
                    continue;
                }
                Foe target = null; float td = 38;
                if (fight && !holdFire)
                    foreach (var f in foes)
                    {
                        if (!f.Active || f.Team != 2 || f.Calm && OnContract) continue;
                        float d = Flat(f.Pos - p).magnitude;
                        if (d < td && Clear(p, f.Pos)) { td = d; target = f; }
                    }
                var gun = Arms.Guns[a.Gun];
                Vector3 move = Vector3.zero, face; float speed = 0; bool fires = true;
                if (target != null)
                {
                    var to = Flat(target.Pos - p);
                    face = to;
                    // On a contract they fight like people who want to go home: from behind something.
                    if (OnContract && AllyCover(a, target, td, gun, dt, out move, out speed, out fires)) { if (speed > 0 && !fires) face = move; }
                    else
                    {
                        if (Time.time > a.StrafeFlip) { a.Strafe = -a.Strafe; a.StrafeFlip = Time.time + Random.Range(1.4f, 3f); }
                        if (td > gun.Range * 0.7f) { move = to.normalized; speed = 3f; }
                        else if (td < 5) { move = -to.normalized; speed = 1.8f; }
                        else { move = Vector3.Cross(Vector3.up, to.normalized) * a.Strafe; speed = 1.0f; }
                    }
                    if (fires && Time.time >= a.NextShot && td <= gun.Range)
                    {
                        a.NextShot = Time.time + Random.Range(0.5f, 1.1f) * (gun.Auto ? 0.6f : 1) * a.Quick;
                        var from = Muzzle(a.Held, p + Vector3.up * 1.3f);
                        var aim = target.Pos + Vector3.up * 1.1f;
                        bool hit = Random.value < Mathf.Clamp(0.42f - td / gun.Range * 0.25f, 0.12f, 0.5f) * a.Aim;
                        var end = hit ? aim : aim + new Vector3(Random.Range(-1f, 1f), Random.Range(-0.5f, 0.8f), Random.Range(-1f, 1f));
                        Shot(from, end, gun, false);
                        if (hit) HitFoe(target, gun.Damage * 0.6f, end); else Spark(end, false);
                    }
                }
                else
                {
                    if (OnContract) { a.HasHide = false; if (a.Crouch > 0) { a.Crouch = Mathf.MoveTowards(a.Crouch, 0, dt * 4); GunPose.On(a.Body).Crouch = a.Crouch; } }
                    // A wedge behind you: Cole on your left shoulder, the rest fanned out.
                    var fwd = Flat(You.transform.forward).normalized;
                    if (fwd.sqrMagnitude < 0.1f) fwd = Vector3.forward;
                    var right = Vector3.Cross(Vector3.up, fwd);
                    var goal = me - fwd * (2.2f + (i / 2) * 2.4f) + right * ((i % 2 == 0 ? -1 : 1) * (1.6f + (i / 2) * 1.2f));
                    var to = Flat(goal - p); if (InKarsaCity && TrailStep(i, p, goal, out var trail)) to = Flat(trail - p).normalized * Mathf.Max(3.2f, Mathf.Min(to.magnitude, 9));
                    face = to.sqrMagnitude > 0.5f ? to : fwd;
                    if (to.magnitude > 1.0f) { move = to.normalized; speed = to.magnitude > 7 ? 4.4f : to.magnitude > 3 ? 3f : 1.6f; }
                }
                if (speed > 0)
                {
                    var step = move * speed * dt;
                    if (WalkableHere(p + step + move * 0.3f)) a.Body.transform.position = p + step;
                    else
                    {
                        var side = Vector3.Cross(Vector3.up, move) * a.Strafe;
                        if (WalkableHere(p + side * speed * dt + side * 0.3f)) a.Body.transform.position = p + side * speed * dt;
                        else { a.Strafe = -a.Strafe; speed = 0; }
                    }
                    // Fell far behind (round a building): they catch up like a real squad would.
                    if (target == null && Flat(a.Pos - me).magnitude > 30)
                    {
                        var catchUp = me - Flat(You.transform.forward).normalized * 4 + new Vector3(i - 1.5f, 0, 0);
                        if (WalkableHere(catchUp)) a.Body.transform.position = catchUp;
                    }
                }
                if (face.sqrMagnitude > 0.01f) a.Body.transform.rotation = Quaternion.Slerp(a.Body.transform.rotation, Quaternion.LookRotation(face), dt * 8);
                GunPose.On(a.Body).Strafe = target != null;
                a.Body.Play(speed > 3.2f ? "run" : speed > 0 ? "walk" : target != null ? "shoot_onehanded" : "idle", false, true);
            }
        }

        // ---------- Townspeople ----------

        void SpawnCivs(int n)
        {
            var map = deployMap;
            for (int i = 0; i < n && i < map.CivSpots.Count; i++)
            {
                var at = map.CivSpots[i];
                var model = Avatar.Bodies[(i * 5 + 3) % Avatar.Bodies.Length].model;
                var body = Avatar.Spawn(map.transform, model, (i + 2) % 6, (i * 5) % 8, new[] { 0, 9, 5, 11, 3, 6 }[i % 6], new[] { 2, 4, 1, 7 }[i % 4], "Townsperson");
                body.transform.position = at;
                body.transform.rotation = Quaternion.Euler(0, i * 67, 0);
                body.Play("idle", false, true);
                civs.Add(new Civ { Body = body, Home = at, Goal = at, NextWander = Time.time + Random.Range(1f, 5f) });
            }
        }

        void Scatter()
        {
            foreach (var c in civs)
            {
                if (c.Down || c.Fleeing || c.Body == null) continue;
                c.Fleeing = true;
                // Away down the main street, to whichever end is closer.
                if (OnContract) { c.Goal = CityStand(new Vector2(c.Body.transform.position.x, c.Body.transform.position.z) + Random.insideUnitCircle.normalized * 14, 8); continue; }
                c.Goal = deployMap.O + new Vector3(c.Body.transform.position.x - deployMap.O.x < 62 ? 4 : 120, 0, 69 + Random.Range(-2f, 2f));
            }
        }

        void CivsTick(float dt)
        {
            for (int i = civs.Count - 1; i >= 0; i--)
            {
                var c = civs[i];
                if (c.Body == null) { civs.RemoveAt(i); continue; }
                if (c.Down) continue;
                var p = c.Body.transform.position;
                if (!c.Fleeing && Time.time > c.NextWander)
                {
                    c.NextWander = Time.time + Random.Range(4f, 9f);
                    c.Goal = c.Home + new Vector3(Random.Range(-2.5f, 2.5f), 0, Random.Range(-1.2f, 1.2f));
                }
                var to = Flat(c.Goal - p);
                float speed = c.Fleeing ? 4.6f : 1.1f;
                if (to.magnitude > 0.4f)
                {
                    var step = to.normalized * speed * dt;
                    if (WalkableHere(p + step + to.normalized * 0.3f)) c.Body.transform.position = p + step;
                    else { var side = Vector3.Cross(Vector3.up, to.normalized); if (WalkableHere(p + side * speed * dt + side * 0.3f)) c.Body.transform.position = p + side * speed * dt; }
                    c.Body.transform.rotation = Quaternion.Slerp(c.Body.transform.rotation, Quaternion.LookRotation(to), dt * 6);
                    c.Body.Play(c.Fleeing ? "run" : "walk", false, true);
                }
                else
                {
                    c.Body.Play("idle", false, true);
                    if (c.Fleeing) { Destroy(c.Body.gameObject); civs.RemoveAt(i); }
                }
            }
        }

        /// A stray round of yours that lands on a townsperson.
        void StrayShot(Vector3 from, Vector3 end)
        {
            foreach (var c in civs)
            {
                if (c.Down || c.Body == null) continue;
                var q = c.Body.transform.position + Vector3.up * 1.1f;
                var seg = end - from;
                float t = Mathf.Clamp01(Vector3.Dot(q - from, seg) / Mathf.Max(0.01f, seg.sqrMagnitude));
                if ((from + seg * t - q).magnitude > 0.45f) continue;
                c.Down = true;
                var dir = seg.normalized;
                Gore.Hit(q, dir, c.Body.transform.position.y, lastShotPower);
                Gore.Wound(c.Body, q);
                c.Body.Play("death", true);
                Gore.Ragdoll(c.Body, q, dir, lastShotPower);
                Gore.Pool(c.Body, 1);
                Gore.Corpse(c.Body);
                civHits++;
                Reprimand("Civilian down! Cease fire, cease fire!", true);
                Scatter();
                return;
            }
        }

        // ---------- Orders ----------

        void Reprimand(string line, bool force = false)
        {
            if (!force && Time.time - lastReprimandAt < 6) return;
            lastReprimandAt = Time.time;
            Radio(AtSea ? Skipper : OnContract ? "Dalton" : "Sgt. Cole", line, 3.2f);
            Sfx("ui_error_004", 0.45f);
        }

        /// Called from TryFire whenever you pull the trigger out here.
        void DeployFired(Vector3 from, Vector3 end, bool hitFoe)
        {
            lakeShots++; if (InKarsaCity) TourShot(from, end);
            if (holdFire)
            {
                firedEarly++;
                Reprimand(AtSea ? "Check fire! Nobody's shot at us yet!" : "Hold your fire, Private! Nobody shot at us!", true);
                if (!AtSea) Scatter();
            }
            if (!hitFoe) StrayShot(from, end);
        }

        void OrdersTick(float dt)
        {
            if (OnContract || mission < 0 || missionStage == 0 || InTank || InHeli || InShip || InJet) return;
            // Stay with the squad.
            var cole = Cole;
            if (cole != null && cole.Body != null && !cole.Down)
            {
                float far = Flat(cole.Pos - You.transform.position).magnitude;
                if (far > 26) straggleFor += dt; else straggleFor = Mathf.Max(0, straggleFor - dt * 2);
                if (straggleFor > 10) { straggleFor = 0; straggles++; Reprimand("Where are you going? Get back on the squad!", true); }
            }
        }

        // ---------- The missions ----------

        void OpenMissions(bool first)
        {
            var items = new List<RadialDial.Item>();
            for (int i = 0; i < Missions.Length; i++)
            {
                int k = i;
                var (id, name, icon, blurb, level, group) = Missions[i];
                if (group != MissionGroup) continue;
                bool open = Save.careerLevel >= level;
                items.Add(new RadialDial.Item { Label = name, Icon = icon, Sub = open ? Here(blurb) : "Opens at rank " + RankName(level), Enabled = open, Tag = "+$" + MissionPay(k), Pick = () => StartMission(k) });
            }
            items.Add(new RadialDial.Item { Label = "Fly back to camp", Icon = "airplane", Sub = AtSea ? "Fly back to Camp Ironwood" : "Ride the C-17 back to Camp Ironwood", Pick = FlyBackToCamp });
            string done = Save.armyMissions > 0 ? "  You've done " + Save.armyMissions + " mission" + (Save.armyMissions == 1 ? "" : "s") + "." : "";
            if (AtSea)
            {
                Hud.OpenDial("Port Ironwood", items, new RadialDial.Options
                {
                    Icon = "anchor", MustPick = true, Confirm = true,
                    Text = (first ? "Salt air and gulls. " + (OnSub ? "XO Park" : "Commander Reyes") + " meets you in the operations room over the harbor chart.\n\n" : "") + "\"Pick your mission, " + JobTitle + ". " + (OnSub ? "Ironwood Deep is in the pen with steam up." : "The Stalwart is alongside Pier 1.") + " Orders are orders out there.\"" + done,
                });
                return;
            }
            Hud.OpenDial(Here("FOB Anvil"), items, new RadialDial.Options
            {
                Icon = "shield", MustPick = true, Confirm = true,
                Text = (first ? (deployMap.Theme == 1 ? "The ramp drops into a wall of cold. Snow squeaks under your boots and your breath hangs in the air. Captain Brooks meets you at the map table.\n\n" : deployMap.Theme == 2 ? "The ramp drops and the air is hot and wet as soup. Birds scream in the trees. Captain Brooks meets you at the map table.\n\n" : "The ramp drops and the heat hits you like an oven. Captain Brooks meets you at the map table.\n\n") : "") + "\"Pick your mission, " + JobTitle + ". Sergeant Cole has the squad. You follow his orders out there, understood?\"" + done,
            });
        }

        string RankName(int level) => MyCareer != null ? MyCareer.Titles[Mathf.Clamp(level, 0, MyCareer.Titles.Length - 1)] : "Private";
        int MissionPay(int k) => Missions[k].group == "contract" ? ContractPay : new[] { 250, 400, 500, 600, 450, 550, 700, 450, 550, 650, 500, 650, 800, 550, 700, 850, 600, 750, 900 }[k] + Save.careerLevel * 50;
        /// Which missions your route gets: sub crews have their own.
        string MissionGroup => Save.armyRoute == "subcrew" ? "sub" : Save.armyRoute == "jetpilot" ? "jet" : RouteGroup;

        void StartMission(int k)
        {
            EndMission();
            ClearFoes();
            mission = k; missionStage = 1; stageAt = Time.time; waveNo = 0; chargeAt = -1; missionDowned = 0;
            civHits = 0; firedEarly = 0; straggles = 0; straggleFor = 0;
            holdFire = false;
            var m = deployMap;
            if (Missions[k].group == "navy" || Missions[k].group == "sub") { Save.hp = 100; StartNavyMission(Missions[k].id); Sfx("ui_confirmation_002", 0.5f); return; }
            if (Missions[k].group == "jet") { Save.hp = 100; StartJetMission(Missions[k].id); Sfx("ui_confirmation_002", 0.5f); return; }
            // Back to the gate with the squad.
            You.Place(m.FobGate + new Vector3(0, 0, -1.5f), 0);
            for (int i = 0; i < squad.Count; i++)
            {
                var a = squad[i];
                if (a.Body == null) continue;
                if (a.Down) { Gore.GetUp(a.Body); a.Down = false; a.Frozen = false; }
                a.Hp = 100;
                a.Body.transform.position = m.FobGate + new Vector3(-2.4f + i * 1.6f, 0, -3.4f);
            }
            Save.hp = 100;
            DeployCamera(0);
            if (Missions[k].group == "contract") { StartKarsa(); Sfx("ui_confirmation_002", 0.5f); return; }
            if (Missions[k].group == "armor") { StartArmorMission(Missions[k].id); Sfx("ui_confirmation_002", 0.5f); return; }
            if (Missions[k].group == "aviation") { StartAirMission(Missions[k].id); Sfx("ui_confirmation_002", 0.5f); return; }
            switch (Missions[k].id)
            {
                case "patrol":
                    holdFire = true;
                    SpawnCivs(10);
                    SetObjective(m.Market, "Patrol to the market");
                    Radio("Sgt. Cole", "Weapons tight. Nobody fires unless I say so. Move out.");
                    break;
                case "compound":
                    SpawnCivs(6);
                    SetObjective(m.CompoundGate, "Move to the compound");
                    Radio("Sgt. Cole", "Compound's north-east. Stay on me and watch the rooftops.");
                    break;
                case "rescue":
                    SetObjective(m.HostageRoom + new Vector3(4, 0, 9), "Find the aid worker");
                    Radio("Sgt. Cole", "West end of the main street. Quiet till we're close.");
                    break;
                case "hold":
                    SetObjective(m.RidgeTop, "Dig in outside the gate");
                    Radio("Sgt. Cole", "Sandbags by the gate. Nobody gets past us.");
                    break;
            }
            Sfx("ui_confirmation_002", 0.5f);
        }

        void SetObjective(Vector3 at, string text)
        {
            objective = at; objectiveText = Here(text);
            if (objBeacon == null)
            {
                objBeacon = new GameObject("Objective");
                var col = Shapes.Cylinder(objBeacon.transform, Vector3.up * 12, new Vector3(0.5f, 12, 0.5f), Shapes.Glow(new Color(1f, 0.82f, 0.35f)), "Beam");
                col.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                Shapes.Cylinder(objBeacon.transform, Vector3.up * 0.03f, new Vector3(3.2f, 0.02f, 3.2f), Shapes.Glow(new Color(1f, 0.82f, 0.35f)), "Ring");
                var mark = Shapes.Box(objBeacon.transform, Vector3.up * 2.4f, Vector3.one * 0.2f, Shapes.Glow(new Color(1f, 0.82f, 0.35f)), "Mark"); mark.transform.localRotation = Quaternion.Euler(45, 0, 35.3f); mark.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            // On a contract nothing stands in the street that wouldn't: only a small gold mark hangs over the spot (KarsaMark).
            foreach (Transform t in objBeacon.transform) t.gameObject.SetActive(t.name == "Mark" == OnContract);
            objBeacon.SetActive(true);
            objBeacon.transform.position = at;
            ShowObjective();
        }

        void ShowObjective()
        {
            if (objChip == null)
            {
                var bg = Ui.Panel("Objective", Hud.Root, new Color(0.08f, 0.1f, 0.07f, 0.78f), false, 1.6f);
                objChip = bg.rectTransform;
                Ui.Place(objChip, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -150), new Vector2(620, 92));
                var band = Ui.Panel("Band", bg.transform, Shapes.Hex("#B49A6C"), false, 1.6f);
                Ui.Place(band.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0), new Vector2(10, 92));
                objLabel = Ui.Label("Text", bg.transform, "", 27, Color.white, true, TextAnchor.MiddleLeft);
                Ui.Stretch(objLabel.rectTransform, 30, 130, 6, 34); Hud.Fit(objLabel, 17);
                objMeters = Ui.Label("Meters", bg.transform, "", 24, new Color(1f, 0.82f, 0.35f), true, TextAnchor.MiddleRight);
                Ui.Stretch(objMeters.rectTransform, 400, 24, 8, 30);
                var orders = Ui.Label("Orders", bg.transform, "", 18, Hud.Muted, false, TextAnchor.MiddleLeft);
                orders.name = "Orders";
                Ui.Stretch(orders.rectTransform, 30, 24, 56, 4);
            }
            objChip.gameObject.SetActive(Deployed && mission >= 0 && !Hud.Busy);
            objLabel.text = objectiveText;
            var o = objChip.Find("Orders").GetComponent<Text>();
            o.text = OnContract ? AtHq ? CompanyTitle.ToUpperInvariant() + "   Dry Lake" : lakeOn ? "HARROW GROUP   Dry Lake, day " + (lakeDay + 1) : (OnFront ? (CompanyOpen ? CompanyTitle.ToUpperInvariant() : "HARROW GROUP") + "   Sorvin" : onBid != null ? CompanyTitle.ToUpperInvariant() + (OnPort ? "   Port Selka, Varos" : OnPass ? "   The Narrows, Varos" : "   Karsa, Varos") : OnPort ? "HARROW GROUP   Port Selka, Varos" : OnPass ? "HARROW GROUP   The Narrows, Varos" : "HARROW GROUP   Karsa, Varos") : holdFire ? "ORDERS: weapons tight, stay with the squad" : "ORDERS: weapons free, stay with the squad, no civilians";
        }

        void EndMission()
        {
            if (mission >= 0 && Missions[mission].group == "armor") EndArmorMission();
            if (mission >= 0 && Missions[mission].group == "aviation") EndAirMission();
            if (mission >= 0 && (Missions[mission].group == "navy" || Missions[mission].group == "sub")) EndNavyMission();
            if (mission >= 0 && Missions[mission].group == "jet") EndJetMission();
            mission = -1; missionStage = 0;
            holdFire = false;
            if (objBeacon != null) objBeacon.SetActive(false);
            if (objChip != null) objChip.gameObject.SetActive(false);
            if (hostage != null) { Destroy(hostage.gameObject); hostage = null; }
            foreach (var c in civs) if (c.Body != null) Destroy(c.Body.gameObject);
            civs.Clear();
            if (deployMap != null && deployMap.Cache != null) deployMap.Cache.gameObject.SetActive(true);
        }

        bool Near(Vector3 at, float r) => Flat(at - You.transform.position).magnitude < r;
        bool TalonLeft => foes.Exists(f => f.Team == 2 && f.Active);

        Foe Talon(Vector3 at, bool posted, float hp = 70)
        {
            if (OnContract && Random.value < corvusPart) return Corvus(at, posted, hp);
            int gun = Random.value < 0.75f ? GunKey("ak47") : GunKey("pkm");
            var f = SpawnFoe(2, at, gun, hp, true, OnContract ? new[] { 1, 103, 106 }[Random.Range(0, 3)] : 1, OnContract ? 103 : 1, OnContract ? "Ash Column" : "Red Talon");
            f.Posted = posted; f.Post = at;
            // A checked scarf wound round the head and face, their mark: red for the Talon, sand and black for the Column.
            ArmyKit.Hat(f.Body, ArmyKit.Scarf, OnContract ? Random.value < 0.6f ? "ScarfSand" : "ScarfBlack" : "ScarfRed");
            return f;
        }

        void MissionTick(float dt)
        {
            if (mission < 0) return;
            var m = deployMap;
            float since = Time.time - stageAt;
            if (Missions[mission].group == "contract") { KarsaTick(dt); return; }
            if (Missions[mission].group == "armor") { ArmorMissionTick(dt); return; }
            if (Missions[mission].group == "navy" || Missions[mission].group == "sub") { NavyMissionTick(dt); return; }
            if (Missions[mission].group == "aviation") { AirMissionTick(dt); return; }
            if (Missions[mission].group == "jet") { JetMissionTick(dt); return; }
            switch (Missions[mission].id)
            {
                case "patrol":
                    if (missionStage == 1 && Near(m.Market, 8))
                    {
                        missionStage = 2; stageAt = Time.time;
                        SetObjective(m.Market + new Vector3(-14, 0, 0), "Walk the market");
                        Radio("Pfc. Lindqvist", "Smells like oranges. Kids waving at us.");
                    }
                    else if (missionStage == 2 && (since > 9 || Near(objective, 5)))
                    {
                        missionStage = 3; stageAt = Time.time;
                        holdFire = false;
                        for (int i = 0; i < 5; i++) Talon(m.TalonSpots[i], false, 60 + Save.careerLevel * 4);
                        Scatter();
                        Radio("Sgt. Cole", "CONTACT! Rooftops and the alley! Weapons free!", 3.5f);
                        if (objBeacon != null) objBeacon.SetActive(false);
                        objectiveText = "Fight off the ambush";
                        ShowObjective();
                    }
                    else if (missionStage == 3 && !TalonLeft && since > 2)
                    {
                        missionStage = 4; stageAt = Time.time;
                        Radio("Sgt. Cole", "Market's clear. Head count, then back to the FOB.");
                        SetObjective(m.Briefing, "Return to FOB Anvil");
                    }
                    else if (missionStage == 4 && Near(m.Briefing, 4)) Debrief(true);
                    break;

                case "compound":
                    if (missionStage == 1 && Near(m.CompoundGate, 28))
                    {
                        missionStage = 2; stageAt = Time.time;
                        int n = 6 + Mathf.Min(2, Save.careerLevel / 2);
                        for (int i = 0; i < n && i < m.CompoundSpots.Count; i++) if (m.CompoundSpots[i].y < 1) Talon(m.CompoundSpots[i], true, 70 + Save.careerLevel * 4);
                        Scatter();
                        Radio("Spc. Okafor", "Movement behind the wall! They've seen us!");
                        SetObjective(m.CompoundGate, "Clear the compound");
                    }
                    else if (missionStage == 2 && !TalonLeft && since > 2)
                    {
                        missionStage = 3; stageAt = Time.time;
                        Radio("Sgt. Cole", "Compound clear. Put the charge on that cache.");
                        SetObjective(m.CacheSpot, "Plant the charge on the cache");
                    }
                    else if (missionStage == 3 && Near(m.CacheSpot, 2.6f))
                    {
                        missionStage = 4; stageAt = Time.time;
                        You.Look.Play("pickup", true);
                        Sfx("ui_confirmation_002", 0.5f);
                        Radio("Sgt. Cole", "Charge set! Everybody out, thirty meters!");
                        chargeAt = Time.time + 9;
                        SetObjective(m.CompoundGate + new Vector3(0, 0, -16), "Get clear of the blast");
                    }
                    else if (missionStage == 4 && chargeAt > 0 && Time.time >= chargeAt)
                    {
                        chargeAt = -1;
                        Blast(m.Cache.position + Vector3.up);
                        m.Cache.gameObject.SetActive(false);
                        if (Near(m.CacheSpot, 12)) { lastShotFrom = m.Cache.position; lastShotPower = 2.4f; Hurt(Near(m.CacheSpot, 6) ? 120 : 45, You.transform.position + Vector3.up); Reprimand("I said thirty meters, Private!", true); }
                        missionStage = 5; stageAt = Time.time;
                        Radio("Pvt. Ruiz", "WOO! That's a lot of rifles they won't be using.");
                        SetObjective(m.Briefing, "Return to FOB Anvil");
                    }
                    else if (missionStage == 5 && Near(m.Briefing, 4)) Debrief(true);
                    break;

                case "rescue":
                    if (missionStage == 1 && Near(m.HostageRoom, 34))
                    {
                        missionStage = 2; stageAt = Time.time;
                        foreach (var s in m.HostageSpots) Talon(s, true, 65 + Save.careerLevel * 4);
                        Radio("Sgt. Cole", "Guards on the house! Take them down, mind the windows!");
                        SetObjective(m.HostageRoom, "Take out the guards");
                    }
                    else if (missionStage == 2 && !TalonLeft && since > 2)
                    {
                        missionStage = 3; stageAt = Time.time;
                        Radio("Sgt. Cole", "Guards down. Get inside and get her out.");
                        SetObjective(m.HostageRoom, "Get the aid worker");
                        hostage = Avatar.Spawn(m.transform, "Doctor_Female_Young", 3, 2, 0, 4, "Dr. Amara Sayed");
                        hostage.transform.position = m.HostageRoom + new Vector3(0, 0, 1.4f);
                        hostage.transform.rotation = Quaternion.Euler(0, 180, 0);
                        hostage.Play("idle", false, true);
                    }
                    else if (missionStage == 3 && Near(m.HostageRoom + new Vector3(0, 0, 1.4f), 3))
                    {
                        missionStage = 4; stageAt = Time.time;
                        NpcLine(hostage, "You came! I thought nobody would come.", 3f);
                        SetObjective(m.AidStation, "Escort her to the FOB aid station");
                        // Something's left of them on the way back.
                        Talon(m.TalonSpots[4], false, 60); Talon(m.TalonSpots[5], false, 60);
                    }
                    else if (missionStage == 4)
                    {
                        FollowMe(hostage, 2.0f, dt);
                        if (Near(m.AidStation, 4) && hostage != null && Flat(hostage.transform.position - You.transform.position).magnitude < 6) Debrief(true);
                    }
                    break;

                case "hold":
                    if (missionStage == 1 && Near(m.RidgeTop, 6))
                    {
                        missionStage = 2; stageAt = Time.time; nextWaveAt = Time.time + 4;
                        Radio("Sgt. Cole", "Here they come! Three waves, maybe more. Hold!");
                        if (objBeacon != null) objBeacon.SetActive(false);
                        objectiveText = "Hold the line: wave 1 of 3"; ShowObjective();
                    }
                    else if (missionStage == 2)
                    {
                        if (!TalonLeft && Time.time >= nextWaveAt)
                        {
                            if (waveNo >= 3)
                            {
                                missionStage = 3; stageAt = Time.time;
                                Radio("Sgt. Cole", "Birds are inbound! We held, people. We held.", 3.5f);
                                objectiveText = "Report to Captain Brooks"; ShowObjective();
                                SetObjective(m.Briefing, "Report to Captain Brooks");
                                break;
                            }
                            waveNo++;
                            int n = 3 + waveNo + Mathf.Min(2, Save.careerLevel / 3);
                            for (int i = 0; i < n; i++) Talon(m.WaveSpots[(i + waveNo * 3) % m.WaveSpots.Count] + new Vector3(Random.Range(-2f, 2f), 0, Random.Range(-1.5f, 1.5f)), false, 60 + waveNo * 8);
                            objectiveText = "Hold the line: wave " + waveNo + " of 3"; ShowObjective();
                            if (waveNo > 1) Radio(SquadNames[waveNo % 4], waveNo == 3 ? "Last wave! Everything they've got!" : "Second wave, coming over the dunes!");
                            nextWaveAt = Time.time + 6;
                        }
                        else if (TalonLeft) nextWaveAt = Mathf.Max(nextWaveAt, Time.time + 5);
                    }
                    else if (missionStage == 3 && Near(m.Briefing, 4)) Debrief(true);
                    break;
            }
        }

        void FollowMe(Avatar who, float gap, float dt)
        {
            if (who == null) return;
            var me = You.transform.position;
            var p = who.transform.position;
            var to = Flat(me - Flat(You.transform.forward).normalized * gap - p);
            float speed = to.magnitude > 5 ? 4.2f : to.magnitude > 1.2f ? 2.4f : 0;
            if (speed > 0)
            {
                var step = to.normalized * speed * dt;
                if (WalkableHere(p + step + to.normalized * 0.3f)) who.transform.position = p + step;
                else if (to.magnitude > 12) who.transform.position = me - Flat(You.transform.forward).normalized * gap;
                who.transform.rotation = Quaternion.Slerp(who.transform.rotation, Quaternion.LookRotation(to), dt * 6);
            }
            who.Play(speed > 3 ? "run" : speed > 0 ? "walk" : "idle", false, true);
        }

        /// The charge going off: a flash, a fireball, dust and a ringing boom.
        void Blast(Vector3 at)
        {
            var go = new GameObject("Blast"); go.transform.position = at;
            // Fire that rolls outward and burns down to soot, with bits thrown clear of it.
            var fire = go.AddComponent<ParticleSystem>(); fire.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); var fm = fire.main; fm.loop = false; fm.duration = 0.3f; fm.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.95f); fm.startSpeed = new ParticleSystem.MinMaxCurve(3f, 13f); fm.startSize = new ParticleSystem.MinMaxCurve(1.1f, 3.2f); fm.startRotation = new ParticleSystem.MinMaxCurve(0, 6.28f); fm.startColor = new ParticleSystem.MinMaxGradient(new Color(1, 0.78f, 0.35f), new Color(1, 0.45f, 0.12f)); fm.maxParticles = 90;
            var fe = fire.emission; fe.rateOverTime = 0; fe.SetBursts(new[] { new ParticleSystem.Burst(0, 60), new ParticleSystem.Burst(0.08f, 26) }); var fs = fire.shape; fs.shapeType = ParticleSystemShapeType.Sphere; fs.radius = 0.7f; var fl = fire.limitVelocityOverLifetime; fl.enabled = true; fl.dampen = 0.16f; fl.limit = 1.6f; var fz = fire.sizeOverLifetime; fz.enabled = true; fz.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, 0.45f, 1, 1.3f));
            var fc = fire.colorOverLifetime; fc.enabled = true; fc.color = new ParticleSystem.MinMaxGradient(new Gradient { colorKeys = new[] { new GradientColorKey(new Color(1, 0.98f, 0.85f), 0), new GradientColorKey(new Color(1, 0.72f, 0.42f), 0.3f), new GradientColorKey(new Color(0.42f, 0.22f, 0.14f), 0.68f), new GradientColorKey(new Color(0.13f, 0.11f, 0.10f), 1) }, alphaKeys = new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0.85f, 0.55f), new GradientAlphaKey(0, 1) } }); var fr = go.GetComponent<ParticleSystemRenderer>(); fr.sharedMaterial = Resources.Load<Material>("PocketPet/Particle"); fr.sortingFudge = -5; fire.Play();
            var bits = new GameObject("Bits"); bits.transform.position = at; var bp = bits.AddComponent<ParticleSystem>(); bp.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); var bm = bp.main; bm.loop = false; bm.duration = 0.2f; bm.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.6f); bm.startSpeed = new ParticleSystem.MinMaxCurve(9f, 24f); bm.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.22f); bm.startColor = new ParticleSystem.MinMaxGradient(new Color(1, 0.75f, 0.35f), new Color(0.24f, 0.20f, 0.17f)); bm.gravityModifier = 1.7f; bm.maxParticles = 70; var be = bp.emission; be.rateOverTime = 0; be.SetBursts(new[] { new ParticleSystem.Burst(0, 70) }); var bs = bp.shape; bs.shapeType = ParticleSystemShapeType.Sphere; bs.radius = 0.4f; bits.GetComponent<ParticleSystemRenderer>().sharedMaterial = fr.sharedMaterial; bp.Play(); Destroy(bits, 2.5f);
            var l = go.AddComponent<Light>();
            l.type = LightType.Point; l.range = 40; l.intensity = 8; l.color = Shapes.Hex("#FFB35A"); l.shadows = LightShadows.None;
            StartCoroutine(Grow(go, 0.9f, 9));
            var smoke = new GameObject("Smoke"); smoke.transform.position = at;
            var ps = smoke.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.duration = 0.6f; main.loop = false; main.startLifetime = 4f; main.startSpeed = 5f; main.startSize = 3f;
            main.startColor = Shapes.Hex("#6B5E50"); main.gravityModifier = -0.05f;
            var em = ps.emission; em.rateOverTime = 0; em.SetBursts(new[] { new ParticleSystem.Burst(0, 40) });
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 1.5f;
            smoke.GetComponent<ParticleSystemRenderer>().sharedMaterial = Resources.Load<Material>("PocketPet/Particle");
            ps.Play();
            Destroy(smoke, 6);
            for (int i = 0; i < 3; i++) PlayClip(Arms.Sound(i == 0 ? "sniper" : "shotgun"), 1f);

        }

        IEnumerator Grow(GameObject go, float secs, float size)
        {
            float t = 0;
            var l = go.GetComponent<Light>();
            while (t < secs && go != null)
            {
                t += Time.deltaTime;
                float k = t / secs;
                if (go.GetComponent<ParticleSystem>() == null) { float s = Mathf.Lerp(2, size, Mathf.Sqrt(k)); go.transform.localScale = go.name == "Foam ring" ? new Vector3(s, 0.02f, s) : Vector3.one * s; }
                if (l != null) l.intensity = Mathf.Lerp(8, 0, k);
                yield return null;
            }
            if (go != null) Destroy(go);
        }

        // ---------- The debrief ----------

        static readonly (int missions, string name, string perk)[] Medals =
        {
            (1, "Combat Infantry Badge", "+5% Army pay"),
            (3, "Army Commendation Medal", "+2 performance after every mission"),
            (6, "Bronze Star", "+10% Army pay"),
            (10, "Silver Star", "Squads follow you: +10% hit chance out there"),
        };

        void Debrief(bool won)
        {
            int k = mission;
            if (k < 0) return;
            var (id, name, icon, blurb, level, group) = Missions[k];
            int broken = civHits + firedEarly + straggles;
            int score = !won ? -1 : broken == 0 ? 2 : broken <= 1 && civHits == 0 ? 1 : civHits > 0 ? -1 : 0;
            int pay = won ? Mathf.RoundToInt(MissionPay(k) * (broken == 0 ? 1.25f : civHits > 0 ? 0.5f : 1f)) : 0;
            EndMission();
            ClearFoes();
            if (won)
            {
                Save.armyMissions++;
                if (score >= 2) Save.armyOrders++;
                if (broken > 0) Save.armyReprimands++;
            }
            Finish("deploy", score, null);
            if (won && Save.armyMedals.Contains("Army Commendation Medal")) Save.perf = Mathf.Min(100, Save.perf + 2);
            if (pay > 0) Earn(pay, "Combat pay");
            string medal = null;
            foreach (var md in Medals)
                if (Save.armyMissions >= md.missions && !Save.armyMedals.Contains(md.name)) { Save.armyMedals.Add(md.name); medal = md.name + " (" + md.perk + ")"; break; }
            if (id == "rescue" && won && broken == 0 && !Save.armyMedals.Contains("Soldier's Medal")) { Save.armyMedals.Add("Soldier's Medal"); medal = "Soldier's Medal (for bringing Dr. Sayed home)"; }

            var lines = new List<string>();
            lines.Add(won ? (AtSea ? (OnSub ? "XO Park" : "Commander Reyes") : "Captain Brooks") + ": \"" + name + ". Mission complete.\"" : "Mission called off.");
            if (civHits > 0) lines.Add(AtSea ? "A fishing boat was hit. That will be investigated, and it's on your record." : "A civilian was hit. That will be investigated, and it's on your record.");
            if (firedEarly > 0) lines.Add("You fired before the order. Weapons tight means weapons tight.");
            if (straggles > 0) lines.Add(AtSea ? "The enemy heard the boat " + straggles + (straggles == 1 ? " time." : " times.") + " Silent means silent." : "You left the squad " + straggles + (straggles == 1 ? " time." : " times."));
            if (broken == 0 && won) lines.Add("Every order followed to the letter. That's the soldier I want. Combat pay +25%.");
            lines.Add(won ? "Combat pay $" + pay.ToString("N0") + "." : "");
            if (medal != null) lines.Add("\nYou were awarded the " + medal + "!");
            Hud.OpenDial("Debrief", new List<RadialDial.Item>
            {
                new RadialDial.Item { Label = "Next mission", Icon = "star", Pick = () => OpenMissions(false) },
                new RadialDial.Item { Label = "Fly back to camp", Icon = "airplane", Pick = FlyBackToCamp },
            }, new RadialDial.Options { Icon = medal != null ? "trophy" : icon, MustPick = true, Text = string.Join("\n", lines.FindAll(s => s != "")) });
            if (medal != null) { Sfx("jingle_skill", 0.8f); Burst(You.Head, Hud.Gold); }
            if (!Shooting) Save.Write();
        }

        /// Medals that pay: Combat Infantry Badge and Bronze Star raise Army pay.
        float MedalPay => Save.armyMedals == null ? 1 : 1 + (Save.armyMedals.Contains("Combat Infantry Badge") ? 0.05f : 0) + (Save.armyMedals.Contains("Bronze Star") ? 0.1f : 0);

        // ---------- Every frame ----------

        void DeployTick()
        {
            TheaterTick();
            if (!Deployed)
            {
                if (Save.armyIssued >= 0) ReturnIssuedGun();   // a save made while out there
                OldSquadTick(); return;
            }
            float dt = Time.deltaTime;
            if (deployMap != null) deployMap.Daylight(darkness);
            SquadTick(dt);
            CivsTick(dt);
            OrdersTick(dt);
            MissionTick(dt);
            if (objChip != null)
            {
                bool show = mission >= 0 && !Hud.Busy;
                if (objChip.gameObject.activeSelf != show) objChip.gameObject.SetActive(show);
                if (show) objMeters.text = objBeacon != null && objBeacon.activeSelf ? Mathf.RoundToInt(Flat(objective - You.transform.position).magnitude) + " m" : "";
            }
            if (objBeacon != null && objBeacon.activeSelf) objBeacon.transform.Rotate(0, dt * 30, 0);
            // Gun up the whole time you're outside the wire.
            if (InTank || InHeli || InShip || InJet || InPlane || lakeRide || lakeNoGun) gunOut = false;
            else if (mission >= 0 && !gunOut && !OnLadder && !Leaping && !InCar && Hud.Walking && !Hud.Busy) gunOut = true;
            ArmorTick();
            NavyTick();
            JetTick(dt);
        }
    }
}

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Aviation (Army part 4): the Ironwood Kite utility helicopter out of FOB Anvil.
    /// Helicopter pilots fly it: the stick moves you over the ground, UP and DOWN hold your
    /// height, and ROCKETS fires the pods at whatever is ahead. Spc. Okafor works the door gun.
    /// Door gunners ride with Capt. Hale at the controls and run the door gun themselves:
    /// swipe to look, hold GUN to fire. Land by flying low over a landing zone.
    public partial class Life
    {
        Rig3 myHeli;
        public bool InHeli => myHeli != null && Deployed;
        bool heliPilot => Save.armyRoute != "doorgunner";
        float heliAlt, heliClimb, rocketsReadyAt, landedFor;
        Vector3 heliVel;
        bool upDown, downDown, gunDown;
        RectTransform heliUi; Image rocketImg; Text rocketText, altText;
        Vector3? squadGoal;
        Vector3 lz; bool lzOn;
        Avatar wounded;

        Vector3 Helipad => MP(48, 12);

        void BoardHeli(Vector3 at, float yaw)
        {
            myHeli = SpawnRig("heli", 0, at, yaw);
            myHeli.MaxHp = myHeli.Hp = 900;
            if (myHeli.Model != null) ArmyKit.Tint(myHeli.Model.gameObject, "#6E7656", 0.45f);   // olive drab that reads in the sun
            heliAlt = 0; heliVel = Vector3.zero; heliClimb = 0;
            You.ResetAll();
            ShowPlayer(false);
            Rig.Mode = CameraRig.View.Overview;
            Rig.FollowTarget = myHeli.Root;
            Rig.Yaw = yaw; Rig.Pitch = 16; Rig.Distance = 28;
            Rig.Snap();
            rocketsReadyAt = Time.time + 1;
            BuildHeliUi();
            if (heliPilot) Radio("Spc. Okafor", "Door gun's hot. You fly, I'll keep their heads down.");
            else Radio("Capt. Hale", "I've got the stick. You've got the gun. Hold GUN to fire, swipe to aim.");
        }

        void LeaveHeli()
        {
            if (heliUi != null) heliUi.gameObject.SetActive(false);
            ShowPlayer(true);
            myHeli = null;
            upDown = downDown = gunDown = false;
            squadGoal = null;
            lzOn = false;
            if (wounded != null) { Destroy(wounded.gameObject); wounded = null; }
            foreach (var a in squad) if (a.Body != null) a.Body.gameObject.SetActive(true);
            if (Deployed) DeployCamera(0);
        }

        void BuildHeliUi()
        {
            if (heliUi != null) { heliUi.gameObject.SetActive(true); RefreshHeliButtons(); return; }
            heliUi = Ui.Rect("Heli", Hud.Safe);
            Ui.Stretch(heliUi);
            var up = Hud.RoundButton(heliUi, "plus", Hud.Glass, Hud.Mint, 96, null, out var upImg);
            up.name = "Up";
            Ui.Place(upImg.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-330, 330), new Vector2(96, 96));
            Hud.AddCaption(upImg.transform, "Up");
            up.gameObject.AddComponent<HoldButton>().Changed = d => upDown = d;
            var dn = Hud.RoundButton(heliUi, "minus", Hud.Glass, Hud.Mint, 96, null, out var dnImg);
            dn.name = "Down";
            Ui.Place(dnImg.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-330, 200), new Vector2(96, 96));
            Hud.AddCaption(dnImg.transform, "Down");
            dn.gameObject.AddComponent<HoldButton>().Changed = d => downDown = d;
            var rk = Hud.RoundButton(heliUi, "crosshair", Shapes.Hex("#E2463A"), Color.white, 140, () => playerRockets = true, out rocketImg);
            rk.name = "Rockets";
            Ui.Place(rocketImg.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-140, 260), new Vector2(140, 140));
            Hud.AddCaption(rocketImg.transform, "Rockets");
            rocketText = Ui.Label("Ready", rocketImg.transform, "", 22, Color.white, true);
            Ui.Place(rocketText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(140, 40));
            var gun = Hud.RoundButton(heliUi, "crosshair", Shapes.Hex("#E2463A"), Color.white, 140, null, out var gunImg);
            gun.name = "Gun";
            Ui.Place(gunImg.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-140, 260), new Vector2(140, 140));
            Hud.AddCaption(gunImg.transform, "Gun");
            gun.gameObject.AddComponent<HoldButton>().Changed = d => gunDown = d;
            var card = Hud.Card("Heli", heliUi, Hud.Glass);
            Ui.Place(card.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -18), new Vector2(600, 70));
            altText = Ui.Label("Alt", card.transform, "", 20, Color.white, true, TextAnchor.MiddleLeft);
            Ui.Stretch(altText.rectTransform, 20, 20, 0, 0);
            RefreshHeliButtons();
        }

        bool playerRockets;

        void RefreshHeliButtons()
        {
            foreach (Transform t in heliUi)
            {
                if (t.name == "Up" || t.name == "Down" || t.name == "Rockets") t.gameObject.SetActive(heliPilot);
                if (t.name == "Gun") t.gameObject.SetActive(!heliPilot);
            }
        }

        /// Lowest the helicopter can go here: the ground on open cells, rooftop height over buildings.
        float FloorUnder(Vector3 p)
        {
            float worst = 0;
            foreach (var d in new[] { Vector3.zero, new Vector3(2.5f, 0, 0), new Vector3(-2.5f, 0, 0), new Vector3(0, 0, 2.5f), new Vector3(0, 0, -2.5f) })
                if (!deployMap.Grid.Walkable(HouseGrid.ToCell(p + d))) worst = deployMap.Grid.InBounds(HouseGrid.ToCell(p + d)) ? 9 : 14;
            return worst;
        }

        void HeliTick(float dt)
        {
            var h = myHeli;
            if (h == null || h.Dead) return;
            // Rotors.
            if (h.Model != null)
            {
                var rotor = h.Model.Find("Rotor"); if (rotor != null) rotor.Rotate(0, 900 * dt, 0, Space.Self);
                var tail = h.Model.Find("TailRotor"); if (tail != null) tail.Rotate(1500 * dt, 0, 0, Space.Self);
            }
            Vector3 want;
            if (heliPilot)
            {
                var v = Hud.Stick.Value;
                want = Quaternion.Euler(0, Rig.Yaw, 0) * new Vector3(v.x, 0, v.y) * 22;
                heliClimb = Mathf.MoveTowards(heliClimb, upDown ? 6 : downDown ? -5 : 0, dt * 8);
            }
            else
            {
                // Capt. Hale flies the route and holds a lazy circle round the target.
                want = Vector3.zero;
                if (h.Path != null && h.Path.Count > 0)
                {
                    var goal = h.Path[Mathf.Min(h.PathAt, h.Path.Count - 1)];
                    var to = Flat(goal - h.Pos);
                    if (to.magnitude < 6 && h.Loop) h.PathAt = (h.PathAt + 1) % h.Path.Count;
                    else if (to.magnitude < 6 && h.PathAt < h.Path.Count - 1) h.PathAt++;
                    want = to.magnitude > 2 ? to.normalized * Mathf.Min(16, to.magnitude) : Vector3.zero;
                }
                heliClimb = Mathf.Clamp((autoAlt - heliAlt) * 0.8f, -5, 5);
            }
            heliVel = Vector3.MoveTowards(heliVel, want, dt * 9);
            var at = h.Pos + heliVel * dt;
            // Stay inside the map's ridges.
            var lo = deployMap.O + new Vector3(4, 0, 4); var hi = deployMap.O + new Vector3(Workplace.DeployW - 4, 0, Workplace.DeployD - 4);
            at.x = Mathf.Clamp(at.x, lo.x, hi.x); at.z = Mathf.Clamp(at.z, lo.z, hi.z);
            heliAlt = Mathf.Clamp(heliAlt + heliClimb * dt, FloorUnder(at), 60);
            at.y = deployMap.O.y + heliAlt;
            h.Root.position = at;
            // Nose into the direction of flight; bank and pitch with speed.
            if (Flat(heliVel).magnitude > 1.5f) h.Yaw = Mathf.MoveTowardsAngle(h.Yaw, Quaternion.LookRotation(Flat(heliVel)).eulerAngles.y, 70 * dt);
            var local = Quaternion.Inverse(Quaternion.Euler(0, h.Yaw, 0)) * heliVel;
            float onGround = heliAlt < 0.3f ? 0 : 1;
            h.Root.rotation = Quaternion.Euler(Mathf.Clamp(local.z * 0.7f, -14, 14) * onGround, h.Yaw, Mathf.Clamp(-local.x * 1.2f, -20, 20) * onGround + Mathf.Sin(Time.time * 1.3f) * 0.6f * onGround);
            You.transform.position = at;
            landedFor = heliAlt < 1.2f && Flat(heliVel).magnitude < 3 ? landedFor + dt : 0;

            // Weapons. Pilot: rockets ahead, Okafor on the door gun. Gunner: the door gun.
            if (heliPilot)
            {
                bool ready = Time.time >= rocketsReadyAt;
                if (playerRockets)
                {
                    playerRockets = false;
                    if (ready)
                    {
                        rocketsReadyAt = Time.time + 2.4f;
                        var target = AirTarget(h, Quaternion.Euler(0, h.Yaw, 0) * Vector3.forward, 14, out var aim);
                        if (target == null) aim = at + Quaternion.Euler(0, h.Yaw, 0) * Vector3.forward * 50 + Vector3.down * Mathf.Max(0, heliAlt - 1);
                        StartCoroutine(Rockets(h, aim, target));
                        if (holdFire) DeployFired(at, aim, target != null);
                    }
                    else Sfx("ui_error_004", 0.3f);
                }
                if (Time.time >= h.NextMg)
                {
                    var side = Quaternion.Euler(0, h.Yaw - 90, 0) * Vector3.forward;
                    var t = AirTarget(h, side, 70, out var aim);
                    if (t != null) { h.NextMg = Time.time + 0.09f; DoorGun(h, t, aim, 0.3f); }
                    else h.NextMg = Time.time + 0.3f;
                }
                rocketText.text = ready ? "READY" : "LOADING";
                rocketImg.color = ready ? Shapes.Hex("#E2463A") : Shapes.Hex("#6E3A33");
            }
            else if (gunDown && Time.time >= h.NextMg)
            {
                h.NextMg = Time.time + 0.06f;
                var look = Quaternion.Euler(0, Rig.Yaw, 0) * Vector3.forward;
                var t = AirTarget(h, look, 12, out var aim);
                if (t == null) aim = at + look * 40 + Vector3.down * heliAlt;
                DoorGun(h, t, aim, 0.45f);
                lastShotAt = Time.time;
                if (holdFire) DeployFired(at, aim, t != null);
            }
            altText.text = "ALT " + Mathf.RoundToInt(heliAlt) + " m    SPEED " + Mathf.RoundToInt(Flat(heliVel).magnitude * 3.6f) + " km/h    HULL " + Mathf.RoundToInt(100 * h.Hp / h.MaxHp) + "%" + (lzOn && Flat(lz - at).magnitude < 25 ? "    LZ " + Mathf.RoundToInt(Flat(lz - at).magnitude) + " m" : "");
            bool show = !Hud.Busy;
            if (heliUi.gameObject.activeSelf != show) heliUi.gameObject.SetActive(show);
        }

        float autoAlt = 22;

        /// The nearest Red Talon thing in a cone from the helicopter.
        object AirTarget(Rig3 h, Vector3 dir, float cone, out Vector3 aim)
        {
            object best = null; aim = Vector3.zero; float score = float.MaxValue;
            foreach (var r in armor)
            {
                if (r.Dead || r.Side == 0) continue;
                var to = r.Pos - h.Pos; float ang = Vector3.Angle(Flat(dir), Flat(to));
                if (ang > cone || to.magnitude > 110) continue;
                float s = ang + to.magnitude * 0.15f;
                if (s < score) { score = s; best = r; aim = r.Pos + Vector3.up * 1.2f; }
            }
            foreach (var f in foes)
            {
                if (!f.Active || f.Team != 2) continue;
                var to = f.Pos - h.Pos; float ang = Vector3.Angle(Flat(dir), Flat(to));
                if (ang > cone || to.magnitude > 90) continue;
                float s = ang + to.magnitude * 0.15f + 4;
                if (s < score) { score = s; best = f; aim = f.Pos + Vector3.up * 1.1f; }
            }
            return best;
        }

        void DoorGun(Rig3 h, object target, Vector3 aim, float chance)
        {
            var from = h.Pos + Quaternion.Euler(0, h.Yaw, 0) * new Vector3(-1.4f, 1.5f, 0.2f);
            bool hit = target != null && Random.value < chance;
            var end = hit ? aim : aim + new Vector3(Random.Range(-1.5f, 1.5f), Random.Range(-0.3f, 0.6f), Random.Range(-1.5f, 1.5f));
            Shot(from, end, Arms.Guns[GunKey("m60")], true);
            if (!hit) { Spark(end, false); if (Deployed) StrayShot(from, end); return; }
            if (target is Foe f) { lastShotFrom = from; HitFoe(f, 30, end); }
            else if (target is Rig3 r) HurtRig(r, 9, end);
        }

        System.Collections.IEnumerator Rockets(Rig3 h, Vector3 aim, object target)
        {
            for (int i = 0; i < 2; i++)
            {
                var from = h.Pos + Quaternion.Euler(0, h.Yaw, 0) * new Vector3(i == 0 ? 2f : -2f, 0.8f, 0.4f);
                var rk = Shapes.Ball(null, from, 0.35f, Shapes.Glow(Shapes.Hex("#FFC66A")), "Rocket");
                var l = rk.AddComponent<Light>(); l.type = LightType.Point; l.range = 6; l.intensity = 3; l.color = Shapes.Hex("#FFB35A"); l.shadows = LightShadows.None;
                var lr = rk.AddComponent<LineRenderer>();
                lr.sharedMaterial = Resources.Load<Material>("PocketPet/Particle"); lr.positionCount = 2; lr.startWidth = 0.3f; lr.endWidth = 0.05f;
                lr.startColor = new Color(0.9f, 0.85f, 0.8f, 0.8f); lr.endColor = new Color(0.6f, 0.6f, 0.6f, 0);
                PlayClip(Arms.Sound("shotgun"), 0.5f);
                StartCoroutine(Fly(rk, from, aim + Random.insideUnitSphere * (target != null ? 0.6f : 2f), i == 0 ? target : null));
                yield return new WaitForSeconds(0.18f);
            }
        }

        System.Collections.IEnumerator Fly(GameObject rk, Vector3 from, Vector3 to, object target)
        {
            float t = 0, dur = Mathf.Max(0.25f, (to - from).magnitude / 120f);
            var lr = rk.GetComponent<LineRenderer>();
            while (t < dur && rk != null)
            {
                t += Time.deltaTime;
                var p = Vector3.Lerp(from, to, t / dur);
                rk.transform.position = p;
                lr.SetPosition(0, p); lr.SetPosition(1, Vector3.Lerp(from, p, 0.7f));
                yield return null;
            }
            if (rk != null) Destroy(rk);
            if (target is Rig3 r) HurtRig(r, 520, to);
            ShellHit(to, 0);
        }

        // ---------- Aviation missions ----------

        void StartAirMission(string id)
        {
            ClearArmor();
            missionKills = 0;
            BoardHeli(Helipad, 0);
            if (!heliPilot) { myHeli.Path = new List<Vector3>(); autoAlt = 20; }
            switch (id)
            {
                case "insert":
                    SpawnSquad();
                    foreach (var a in squad) { a.Aboard = true; a.Body.gameObject.SetActive(false); }
                    lz = MP(72, 93); lzOn = true;
                    SetObjective(lz, "Fly the squad to the landing zone");
                    if (!heliPilot) myHeli.Path = new List<Vector3> { MP(60, 50), MP(72, 93) };
                    Radio("Sgt. Cole", "Squad's aboard. Drop us north of the compound.");
                    break;
                case "medevac":
                    lz = MP(46, 69); lzOn = true;
                    wounded = Avatar.Spawn(deployMap.transform, "Casual3_Male", 2, 3, Camo, Camo, "Pvt. Mendez");
                    wounded.transform.position = MP(44, 67.5f);
                    wounded.Play("defeat", false, true);
                    ArmyKit.Hat(wounded, ArmyKit.Helmet);
                    foreach (var p in new[] { deployMap.TalonSpots[0], deployMap.TalonSpots[2], deployMap.TalonSpots[6], MP(30, 75.5f) }) Talon(p, true, 60);
                    SetObjective(lz, "Land at the market and pick up the wounded");
                    if (!heliPilot) myHeli.Path = new List<Vector3> { MP(56, 45), MP(46, 69) };
                    Radio("Capt. Brooks", "Soldier down at the market. Get him out, they're shooting at the LZ.");
                    break;
                case "gunrun":
                    SpawnRig("technical", 1, MP(16, 30), 60).Path = new List<Vector3> { MP(30, 34), MP(16, 40) };
                    SpawnRig("technical", 1, MP(104, 30), 250).Path = new List<Vector3> { MP(92, 38), MP(104, 44) };
                    SpawnRig("technical", 1, MP(96, 90), 200).Path = new List<Vector3> { MP(88, 70) };
                    foreach (var p in deployMap.WaveSpots) Talon(p + new Vector3(Random.Range(-2f, 2f), 0, 0), true, 60);
                    SetObjective(MP(60, 40), "Destroy the gun trucks");
                    if (!heliPilot) { myHeli.Path = new List<Vector3> { MP(30, 36), MP(60, 54), MP(96, 38), MP(84, 80), MP(40, 60) }; myHeli.Loop = true; }
                    Radio("Capt. Brooks", "Three gun trucks moving on the FOB. Make them go away.");
                    break;
            }
            missionStage = 1; stageAt = Time.time;
        }

        void AirMissionTick(float dt)
        {
            var h = myHeli;
            if (h == null) return;
            float since = Time.time - stageAt;
            bool nearLz = lzOn && Flat(lz - h.Pos).magnitude < 9;
            if (!heliPilot && nearLz && missionStage % 2 == 1) autoAlt = 0.0f; else if (!heliPilot) autoAlt = 20;
            switch (Missions[mission].id)
            {
                case "insert":
                    if (missionStage == 1 && nearLz && landedFor > 1.2f)
                    {
                        missionStage = 2; stageAt = Time.time;
                        // Out the doors and toward the compound gate.
                        for (int i = 0; i < squad.Count; i++)
                        {
                            var a = squad[i];
                            a.Aboard = false; a.Body.gameObject.SetActive(true);
                            a.Body.transform.position = h.Pos + new Vector3((i - 1.5f) * 1.4f, 0, i % 2 == 0 ? 2.4f : -2.4f);
                            a.Body.transform.position = new Vector3(a.Body.transform.position.x, deployMap.O.y, a.Body.transform.position.z);
                        }
                        squadGoal = deployMap.CompoundGate;
                        for (int i = 0; i < 6; i++) if (deployMap.CompoundSpots[i].y < 1) Talon(deployMap.CompoundSpots[i], true, 65);
                        Radio("Sgt. Cole", "Boots on the ground! Get up there and cover us!");
                        lzOn = false;
                        SetObjective(deployMap.CompoundGate, "Cover the squad from the air");
                        if (!heliPilot) { h.Path = new List<Vector3> { MP(80, 60), MP(110, 80), MP(96, 100), MP(76, 88) }; h.Loop = true; h.PathAt = 0; }
                    }
                    else if (missionStage == 2 && !TalonLeft && since > 3)
                    {
                        missionStage = 3; stageAt = Time.time;
                        Radio("Sgt. Cole", "Compound's ours. Thanks for the cover, Kite. We'll walk home.");
                        lz = Helipad; lzOn = true;
                        SetObjective(Helipad, "Land back at FOB Anvil");
                        if (!heliPilot) { h.Path = new List<Vector3> { MP(60, 40), Helipad }; h.Loop = false; h.PathAt = 0; }
                    }
                    else if (missionStage == 3 && nearLz && landedFor > 1) Debrief(true);
                    break;
                case "medevac":
                    if (missionStage == 1 && nearLz && landedFor > 0.5f)
                    {
                        if (landedFor < 3.5f) { objectiveText = "Hold still... loading the wounded"; ShowObjective(); break; }
                        missionStage = 3; stageAt = Time.time;
                        if (wounded != null) wounded.gameObject.SetActive(false);
                        Radio("Spc. Okafor", "He's aboard! Go, go, go!");
                        lz = Helipad;
                        SetObjective(Helipad, "Fly him to the FOB aid station");
                        if (!heliPilot) { h.Path = new List<Vector3> { MP(56, 45), Helipad }; h.PathAt = 0; }
                    }
                    else if (missionStage == 3 && nearLz && landedFor > 1) Debrief(true);
                    break;
                case "gunrun":
                    if (missionStage == 1 && !armor.Exists(r => r.Side == 1 && !r.Dead) && since > 2)
                    {
                        missionStage = 3; stageAt = Time.time;
                        Radio("Capt. Brooks", "All three trucks burning. Bring the Kite home.");
                        lz = Helipad; lzOn = true;
                        SetObjective(Helipad, "Land back at FOB Anvil");
                        if (!heliPilot) { h.Path = new List<Vector3> { MP(60, 40), Helipad }; h.Loop = false; h.PathAt = 0; }
                    }
                    else if (missionStage == 3 && nearLz && landedFor > 1) Debrief(true);
                    break;
            }
        }

        void EndAirMission()
        {
            foreach (var a in squad) { a.Aboard = false; }
            ClearSquad();
            LeaveHeli();
            ClearArmor();
        }
    }
}

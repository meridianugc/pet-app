using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Two days of selection: the truck (ram the roadblock, back out of the ambush, change the wheel, bring it home) and the medic
    /// field (three people bleeding at once, then dragging the worst of them to the helicopter).
    public partial class Life
    {
        // ---------- Day 4: driving ----------

        class LooseCar { public Transform T; public Vector3 V; public float Spin; public bool Hit; }
        Rig3 truck; readonly List<LooseCar> looseCars = new List<LooseCar>(); float truckYaw, truckKill, truckSaid, truckShot, truckJolt; int truckScrapes; bool truckFlat, truckRound; Vector3 truckCam; Transform spareWheel; AudioSource truckSound;
        static readonly Vector3 WheelSpot = new Vector3(110, 0, 92);

        void DriveDay()
        {
            lakeNoGun = true; truck = SpawnRig("ram", 0, K(96, 36), 0); armor.Remove(truck); DressTruck(); truckKill = truckSaid = truckJolt = 0; truckScrapes = 0; truckFlat = truckRound = false; looseCars.Clear();
            foreach (var (x, z, yaw) in new[] { (93.9f, 74.2f, 84f), (98.3f, 75f, 98f) }) { var c = new LooseCar { T = WarProps.Put("roadcar", lakeLoose) }; c.T.SetPositionAndRotation(K(x, z), Quaternion.Euler(0, yaw, 0)); looseCars.Add(c); }
            truckSound = new GameObject("Truck engine").AddComponent<AudioSource>(); truckSound.transform.SetParent(truck.Root, false); truckSound.clip = CarSound.Clip("propidle"); truckSound.loop = true; truckSound.volume = 0.3f; truckSound.spatialBlend = 0; if (truckSound.clip != null) truckSound.Play();
            Post(1, 101, 30, 250); Post(2, 90.5f, 31, 90); Post(3, 104, 33, 240); squad[0].Body.gameObject.SetActive(false); if (squad[0].Held != null) squad[0].Held.SetActive(false); lakePosts[0] = (K(88, 28), 0); squad[0].Body.transform.position = K(88, 28);
            GetInTruck(); SetObjective(K(96, 76), "Through the roadblock"); Radio("Dalton", "I'm beside you. There's a roadblock ahead. We don't stop for roadblocks. Aim for the gap and hold it down.", 4.6f);
        }

        readonly Transform[] truckWheels = new Transform[4]; float truckRoll, truckSteer;
        /// Harrow's own truck instead of the army's: a V under it, a gun on the roof, everything they own strapped on top.
        void DressTruck()
        {
            foreach (Transform t in truck.Root) Destroy(t.gameObject); truck.Turret = truck.Gun = null; truck.Model = WarProps.Put("guntruck", truck.Root); truckRoll = truckSteer = 0;
            for (int i = 0; i < 4; i++) { truckWheels[i] = WarProps.Put("truckwheel", truck.Root); truckWheels[i].localPosition = new Vector3(i % 2 == 0 ? 1.12f : -1.12f, 0.57f, i < 2 ? 1.9f : -1.85f); } TruckWheels(0, 0);
        }

        /// They roll and steer, and the one that's gone sits on its rim with the truck leaning over it.
        void TruckWheels(float turn, float dt)
        {
            truckRoll += truck.Speed * dt / 0.57f * Mathf.Rad2Deg; truckSteer = Mathf.Lerp(truckSteer, turn * 26, 1 - Mathf.Exp(-dt * 7));
            for (int i = 0; i < 4; i++) { var w = truckWheels[i]; if (w == null) continue; bool left = i % 2 == 1, gone = truckFlat && i == 0; w.localRotation = Quaternion.Euler(0, i < 2 ? truckSteer : 0, 0) * Quaternion.Euler(truckRoll, 0, 0) * Quaternion.Euler(0, left ? 180 : 0, 0); w.localPosition = new Vector3(left ? -1.12f : 1.12f, gone ? 0.42f : 0.57f, i < 2 ? 1.9f : -1.85f); }
            if (truck.Model != null) { truck.Model.localRotation = Quaternion.Slerp(truck.Model.localRotation, Quaternion.Euler(truckFlat ? 1.6f : 0, 0, truckFlat ? -2.6f : truckSteer * Mathf.Abs(truck.Speed) * 0.008f), dt * 4); }
        }

        void GetInTruck()
        {
            lakeRide = armyScript = true; You.ResetAll(); gunOut = false; ShowPlayer(false); Rig.Mode = CameraRig.View.Scope; truckYaw = truck.Yaw; truckCam = TruckBehind(); LeaveCover(); crouched = false; TruckView(1);
        }

        void GetOutOfTruck(Vector3 at, float yaw) { lakeRide = armyScript = false; ShowPlayer(true); You.ResetAll(); You.Place(at, yaw); DeployCamera(0); Rig.ShoulderFrom(yaw); Rig.Snap(); }

        void LakeLeaveTruck()
        {
            if (lakeRide && truck != null) { ShowPlayer(true); lakeRide = armyScript = false; DeployCamera(0); }
            if (truck != null && truck.Root != null) Destroy(truck.Root.gameObject); truck = null; looseCars.Clear(); spareWheel = null; truckSound = null;
        }

        Vector3 TruckBehind() { var q = Quaternion.Euler(0, truckYaw, 0); return truck.Pos + q * new Vector3(0, 4.3f, -10.2f); }
        void TruckView(float quick)
        {
            truckYaw = Mathf.LerpAngle(truckYaw, truck.Yaw + (truck.Speed < -1.2f ? 0 : 0), quick); var at = TruckBehind(); truckCam = Vector3.Lerp(truckCam, at, Mathf.Clamp01(quick * 2.4f)); var c = Rig.Cam.transform; var look = truck.Pos + Quaternion.Euler(0, truckYaw, 0) * Vector3.forward * 4 + Vector3.up * 1.7f;
            truckJolt = Mathf.MoveTowards(truckJolt, 0, Time.deltaTime * 1.6f); c.position = truckCam + Random.insideUnitSphere * truckJolt * 0.22f; c.rotation = Quaternion.LookRotation(look - c.position); Rig.Cam.fieldOfView = Mathf.Lerp(Rig.Cam.fieldOfView, 58 + Mathf.Abs(truck.Speed) * 0.7f, quick); Rig.Focus = truck.Pos; Rig.Yaw = truck.Yaw;
        }

        /// At the wheel: the stick drives, the engine follows, and what's soft enough gets out of the way.
        void RideTruck(float dt)
        {
            var v = Hud.Busy ? Vector2.zero : Hud.Stick.Value; float was = truck.Speed, go = Mathf.Clamp(v.y * 1.4f, -1, 1), turn = Mathf.Clamp(v.x * 1.4f, -1, 1); if (truckFlat) { go *= 0.45f; turn = Mathf.Clamp(turn + 0.22f, -1, 1); truckJolt = Mathf.Max(truckJolt, Mathf.Abs(truck.Speed) * 0.05f); }
            if (lakeOn) MoveTruck(go, turn, dt); else MoveRig(truck, go, turn, dt); TruckWheels(turn, dt); if (Mathf.Abs(was) > 3.4f && Mathf.Abs(truck.Speed) < Mathf.Abs(was) * 0.5f) { truckScrapes++; truckJolt = 0.7f; PlayClip(CarSound.Any("crash"), 0.4f); Haptics.Hit(0.7f); }
            You.transform.position = truck.Pos + Vector3.up * 0.1f; if (truckSound != null) { float q = Mathf.Abs(truck.Speed) / 11; truckSound.pitch = Mathf.Lerp(truckSound.pitch, 0.62f + q * 0.75f + Mathf.Abs(go) * 0.12f, dt * 4); truckSound.volume = 0.22f + q * 0.2f; }
            if (lakeOn) ShoveCars(dt); else Ram(); TruckView(1 - Mathf.Exp(-dt * 4.2f));
        }

        void DriveTick(float dt)
        {
            float x = truck.Pos.x - karsa.O.x, z = truck.Pos.z - karsa.O.z; LooseCarsTick(dt); if (LakeSince > 1.5f || lakeStep > 0) lakeClock += dt;
            if (lakeRide)
            {
                RideTruck(dt);
            }
            switch (lakeStep)
            {
                case 0:
                    if (z > 82) { bool rammed = looseCars.Exists(c => c.Hit); truckRound = !rammed; LakeStepTo(1); SetObjective(K(96, 134), "Up the alley"); Radio("Dalton", rammed ? "Ha! Paint's coming out of your pay. Up the alley." : "Round it. Fine. In Karsa there won't be a round it.", 2.8f); }
                    break;
                case 1:
                    if (z > 117) Ambush();
                    break;
                case 2:
                    truckKill += dt; if (Time.time > truckShot) { truckShot = Time.time + 0.09f; var from = K(Random.value < 0.5f ? 90.8f : 102, Random.Range(120f, 139f)) + Vector3.up * 3.6f; var to = truck.Pos + new Vector3(Random.Range(-1.6f, 1.6f), Random.Range(0.3f, 2.2f), Random.Range(-3f, 3f)); Shot(from, to, Arms.Guns[GunKey("ak47")], false); Spark(to, true); if (Random.value < 0.3f) Sfx("impactPlate_light_000", 0.4f); }
                    if (z < 94.5f) { LakeStepTo(3); truckFlat = true; Sfx("impactTin_medium_001", 0.9f); truckJolt = 0.8f; SetObjective(K(WheelSpot.x, WheelSpot.z), "Take the cross road and stop"); Radio("Dalton", "Good. You hear that? Front right's gone. Get us behind the berm and stop.", 3.4f); }
                    else if (truckKill > 8 && truckSaid < 1) { truckSaid = 1; Radio("Dalton", "BACK! Not forward! Back the way we came!", 2.4f); }
                    break;
                case 3:
                    if (x > 105 && Mathf.Abs(z - 92) < 9) { truck.Speed = Mathf.MoveTowards(truck.Speed, 0, dt * 9); if (Mathf.Abs(truck.Speed) < 0.7f) WheelStop(); }
                    break;
                case 4:
                    var hub = WheelAt(); jobButtonUp = false; if (Flat(You.transform.position - hub).magnitude < 1.9f) { if (HoldFor(dt, 4.5f, "wrench", null)) WheelOn(); } else { ShowScoreButton(null); if (LakeSince > 6 && truckSaid < 2) { truckSaid = 2; Radio("Dalton", "Front right. It's the one that isn't round.", 2.6f); } }
                    break;
                case 5:
                    if (LakeSince > 1.1f && !lakeRide) { GetInTruck(); SetObjective(K(122, 58), "Down the hill road"); Radio("Dalton", "Under a minute? I've seen worse in a garage. Home.", 2.6f); }
                    if (lakeRide && z < 64) { LakeStepTo(6); SetObjective(K(100, 34), "Bring it home"); }
                    break;
                case 6:
                    if (Flat(truck.Pos - K(100, 35)).magnitude < 7.5f) { truck.Speed = Mathf.MoveTowards(truck.Speed, 0, dt * 14); LakeDone(100 - Mathf.Max(0, lakeClock - 78) * 0.7f - Mathf.Max(0, truckKill - 3.5f) * 4 - truckScrapes * 3 - (truckRound ? 8 : 0), "The truck ticks as it cools. Boone puts his finger in one of the holes in the door. \"" + (truckKill < 5.5f ? "Five seconds in there" : Mathf.RoundToInt(truckKill) + " seconds in there") + ",\" Dalton says. \"" + (truckKill < 5.5f ? "That's how you get old.\"" : "You want it to be five.\"")); }
                    break;
            }
        }

        void Ambush()
        {
            LakeStepTo(2); Blow(K(96, 137), 4, 0, false, 1.5f); WarLight.Flash(K(96, 134) + Vector3.up * 2, 26, 20, 0.2f); truckJolt = 1; truck.Speed *= 0.3f; truckShot = Time.time + 0.4f; var c = WarProps.Put("roadcar", lakeLoose); c.SetPositionAndRotation(K(96.4f, 133), Quaternion.Euler(0, 78, 4)); Flames.Burn(c.position + Vector3.up * 0.9f, 1.1f, 60, false, c); looseCars.Add(new LooseCar { T = c });
            Radio("Vance", "AMBUSH! On the boxes, both sides! Reverse! REVERSE!", 2.8f); objectiveText = "Back out of it"; ShowObjective(); if (objBeacon != null) { objBeacon.transform.position = K(96, 91); objective = K(96, 91); }
        }

        Vector3 WheelAt() => truck.Pos + Quaternion.Euler(0, truck.Yaw, 0) * new Vector3(1.75f, 0, 1.9f);

        void WheelStop()
        {
            LakeStepTo(4); truck.Speed = 0; var side = Quaternion.Euler(0, truck.Yaw, 0); var at = WheelAt() + side * new Vector3(1.9f, 0, -0.6f); if (!WalkableHere(at)) at = truck.Pos + side * new Vector3(2.4f, 0, 0); spareWheel = WarProps.Put("sparetire", lakeLoose); spareWheel.SetPositionAndRotation(WheelAt() + side * new Vector3(0.75f, 0.2f, 0.7f), side * Quaternion.Euler(0, 0, 82));
            GetOutOfTruck(at, truck.Yaw - 80); SetObjective(WheelAt(), "Change the wheel");
        }

        void WheelOn() { ShowScoreButton(null); LakeStepTo(5); truckFlat = false; Sfx("impactMetal_heavy_001", 0.6f); Haptics.Hit(0.5f); if (spareWheel != null) Destroy(spareWheel.gameObject); spareWheel = null; if (objBeacon != null) objBeacon.SetActive(false); }

        /// The nose against a dead car: fast enough and it goes, too slow and you're parked against it.
        void Ram()
        {
            foreach (var c in looseCars)
            {
                var local = Quaternion.Euler(0, -truck.Yaw, 0) * Flat(c.T.position - truck.Pos); bool nose = truck.Speed > 0 ? local.z > 0 : local.z < 0; if (Mathf.Abs(local.x) > 3.1f || Mathf.Abs(local.z) > 4.3f || !nose) continue; float quick = Mathf.Abs(truck.Speed);
                if (quick < 4.2f || c.T.position.z > K(0, 130).z) { truck.Speed = 0; truck.Root.position -= Quaternion.Euler(0, truck.Yaw, 0) * Vector3.forward * 0.12f * (local.z > 0 ? 1 : -1); if (truckSaid < 0.5f && lakeStep == 0 && quick > 0.5f) { truckSaid = 0.6f; Radio("Dalton", "Back up. Take a run at it.", 2.2f); } continue; }
                if (c.V.sqrMagnitude > 9) continue; c.Hit = true; var side = Quaternion.Euler(0, truck.Yaw, 0) * new Vector3(Mathf.Sign(local.x + 0.01f) * 0.75f, 0, 0.8f); c.V = side * quick * 1.15f; c.Spin = -Mathf.Sign(local.x + 0.01f) * Random.Range(70f, 130f); truck.Speed *= 0.68f; truckJolt = 1; PlayClip(CarSound.Any("crash"), 0.9f); Haptics.Hit(1); Bullets.Burst(c.T.position - side.normalized + Vector3.up, -side.normalized, side.normalized, Bullets.Kind.Metal, 2.6f); Bullets.Burst(c.T.position + Vector3.up * 0.3f, Vector3.up, Vector3.down, Bullets.Kind.Stone, 2.4f);
            }
        }

        void LooseCarsTick(float dt)
        {
            foreach (var c in looseCars) { if (c.T == null || c.V.sqrMagnitude < 0.01f) continue; c.T.position += c.V * dt; c.T.Rotate(0, c.Spin * dt, 0, Space.World); float k = Mathf.Exp(-dt * 2.1f); c.V *= k; c.Spin *= k; }
        }

        // ---------- Day 5: the medic field ----------

        class Bleeder { public Avatar Body; public string Name; public Vector3 At; public float Blood = 1, Rate; public int Done; public Image Heart, Ring; public Transform Hips; }
        readonly List<Bleeder> hurting = new List<Bleeder>(); RectTransform heartUi; float medicBoom, medicGone; bool medicSaid; Bleeder medicLast;

        void MedicDay()
        {
            lakeNoGun = true; LakeStand(60, 72, 0); medicBoom = Time.time + 5; medicSaid = false; medicLast = null; medicGone = 0; heartUi = Ui.Rect("Hearts", Hud.Safe); Ui.Stretch(heartUi); int n = 0;
            foreach (var (x, z, name, rate, model) in new[] { (50.6f, 83.4f, "Ortiz", 0.0078f, "Casual2_Male"), (63.4f, 86.6f, "Marsh", 0.0125f, "Casual3_Male"), (57.6f, 95.4f, "Lind", 0.0098f, "Casual2_Female") })
            {
                var b = Avatar.Spawn(lakeLoose, model, n * 2 + 1, n * 3 + 1, 111, 111, name, -1, 1, 2); b.transform.SetPositionAndRotation(K(x, z), Quaternion.Euler(0, 70 + n * 130, 0)); ArmyKit.Hat(b, ArmyKit.Helmet); Vests.Wear(b, 2, CamoHex); b.Play("idle", true, true);
                var h = new Bleeder { Body = b, Name = name, At = K(x, z), Rate = rate }; var back = RoundPart(name, heartUi, HudDark, 84, Vector2.zero); back.rectTransform.anchorMin = back.rectTransform.anchorMax = new Vector2(0.5f, 1); back.rectTransform.anchoredPosition = new Vector2((n - 1) * 104, -326); h.Heart = Hud.Art(back.transform, ActIcons.Art("red-heart"), Vector2.zero, 44).GetComponent<Image>(); h.Ring = RingPart("Blood", back.transform, Hud.Coral, 90, 0.1f); Hud.AddCaption(back.transform, name); hurting.Add(h); n++;
            }
            StartCoroutine(TheyFall()); Post(0, 57, 71, 20); Post(1, 62.6f, 73.4f, 0); Post(2, 74, 88, 20); Post(3, 71, 97, 0);
            SetObjective(hurting[1].At, "Three down. Stop the bleeding"); Radio("Vance", "Three down, all of them bleeding. Pressure first, then the needle. Worst one first, and don't guess: look.", 5);
        }

        IEnumerator TheyFall() { yield return null; yield return null; foreach (var h in hurting) if (h.Body != null) { Gore.Ragdoll(h.Body, h.Body.transform.position + Vector3.up, Quaternion.Euler(0, Random.Range(0, 360), 0) * Vector3.forward, 0.3f, 0); Gore.Pool(h.Body, 0.7f); } }

        void LakeHurtGone() { foreach (var h in hurting) if (h.Body != null) Destroy(h.Body.gameObject); hurting.Clear(); if (heartUi != null) Destroy(heartUi.gameObject); heartUi = null; medicLast = null; }

        static Vector3 LiesAt(Bleeder h) { if (h.Hips == null && h.Body != null) foreach (var t in h.Body.GetComponentsInChildren<Transform>()) if (t.name == "Hips") { h.Hips = t; break; } return h.Hips != null ? h.Hips.position : h.At; }

        void MedicTick(float dt)
        {
            if (lakeStep < 2) lakeClock += dt; var me = You.transform.position;
            if (Time.time > medicBoom && lakeStep < 3) { medicBoom = Time.time + Random.Range(6f, 11f); var at = me + Quaternion.Euler(0, Random.Range(-70, 70), 0) * Vector3.forward * Random.Range(17f, 30f); at.y = 0; Blow(at, 3, 0, false, 0.9f); StartCoroutine(FarBurst(Random.Range(4, 9))); }
            Bleeder near = null; float nd = 2.1f; foreach (var h in hurting) { if (h.Done < 2 && h.Blood > 0 && LakeSince + lakeStep * 99 > 4) h.Blood = Mathf.Max(0, h.Blood - h.Rate * (h.Done == 1 ? 0.35f : 1) * dt); h.Ring.fillAmount = h.Blood; h.Ring.color = h.Done == 2 ? Hud.Mint : h.Blood < 0.35f ? Hud.Coral : Hud.Gold; float beat = h.Done == 2 ? 1.1f : 1.6f; h.Heart.transform.localScale = Vector3.one * (h.Blood <= 0 ? 0.8f : 1 + 0.12f * Mathf.Max(0, Mathf.Sin(Time.time * 6.28f * beat))); h.Heart.color = h.Blood <= 0 ? new Color(0.3f, 0.3f, 0.3f, 0.7f) : Color.white; float d = Flat(LiesAt(h) - me).magnitude; if (h.Done < 2 && h.Blood > 0 && d < nd) { nd = d; near = h; } }
            jobButtonUp = false;
            switch (lakeStep)
            {
                case 0:
                    if (near != null)
                    {
                        if (HoldFor(dt, near.Done == 0 ? 2.6f : 1.5f, near.Done == 0 ? "red-heart" : "syringe", null)) { near.Done++; Haptics.Hit(0.4f); if (near.Done == 1) NpcLine(squad[1].Body, near.Name + "'s holding. Now the needle.", 1.8f); else { medicLast = near; Sfx("ui_confirmation_002", 0.5f); Radio("Vance", near.Blood > 0.55f ? near.Name + " will be complaining about the food tomorrow." : near.Name + "'s alive. That was close.", 2.4f); } }
                    }
                    else ShowScoreButton(null);
                    var next = hurting.FindAll(h => h.Done < 2 && h.Blood > 0); next.Sort((a, b) => (a.Blood / a.Rate).CompareTo(b.Blood / b.Rate)); if (next.Count > 0) SetObjective(Flat(LiesAt(near ?? next[0])), "Stop the bleeding"); else { var alive = hurting.FindAll(h => h.Done == 2); if (alive.Count == 0) { lakeBusy = true; Radio("Vance", "They're gone. All three. We do it again until they aren't.", 3); StartCoroutine(LakeOver(4)); return; } medicLast = alive[0]; foreach (var h in alive) if (h.Blood < medicLast.Blood) medicLast = h; LakeStepTo(1); MakeKite(); kite.gameObject.SetActive(true); kite.position = K(200, 60) + Vector3.up * 60; kiteSound.Play(); Radio("Imani", "Kite's inbound! Get " + medicLast.Name + " over to the flat ground!", 3); }
                    break;
                case 1:
                    dragSeen = Time.time + 99; KiteLands(Mathf.Clamp01(LakeSince / 9)); if (dragging == null) { SetObjective(Flat(LiesAt(medicLast)), "Take " + medicLast.Name + " under the arms"); if (Flat(LiesAt(medicLast) - me).magnitude < 2.1f) JobButton("handshake", () => { if (dragging == null && medicLast != null) PickUp(medicLast.Body); }); else ShowScoreButton(null); }
                    else { ShowScoreButton(null); SetObjective(KitePad + new Vector3(-2.4f, 0, 0), "To the helicopter"); if (Flat(me - KitePad).magnitude < 4.2f && LakeSince > 9) { var who = dragging; DropBody(false); who.gameObject.SetActive(false); Sfx("impactSoft_medium_000", 0.6f); LakeStepTo(2); medicGone = 0; if (heartUi != null) heartUi.gameObject.SetActive(false); if (objBeacon != null) objBeacon.SetActive(false); Radio("Vance", medicLast.Name + "'s on! Go, go!", 2.2f); } }
                    break;
                case 2:
                    KiteLands(1 - Mathf.Clamp01((LakeSince - 0.8f) / 9)); if (LakeSince > 3.4f) { int lost = hurting.FindAll(h => h.Blood <= 0).Count; float spare = 0; foreach (var h in hurting) spare += h.Blood; LakeDone(58 + spare / 3 * 52 - lost * 24 - Mathf.Max(0, lakeClock - 85) * 0.3f, (lost == 0 ? "Three went down and three are going home. Vance wipes her hands on her trousers and holds one out to you." : lost == 1 ? "Two of three. Vance sits with the third one for a while, even though he's only acting." : "One of three. Nobody says anything on the way back to the tents.") + " It took you " + Mathf.RoundToInt(lakeClock) + " seconds."); }
                    break;
            }
        }

        Vector3 KitePad => K(80.5f, 92);
        /// In over the containers, nose up, and down onto the flat: k 0 far off, 1 on the ground.
        void KiteLands(float k)
        {
            if (kite == null) return; float s = Mathf.SmoothStep(0, 1, k); var from = K(190, 40) + Vector3.up * 58; var at = Vector3.Lerp(from, KitePad + Vector3.up * 1.52f, s); at.y = Mathf.Lerp(from.y, KitePad.y + 1.52f, Mathf.Pow(s, 0.72f)); float flare = Mathf.Sin(Mathf.Clamp01(k) * Mathf.PI);
            kite.SetPositionAndRotation(at, Quaternion.Euler(-9 * flare, Mathf.Lerp(-65, 0, s), 5 * flare)); if (kiteRotor != null) kiteRotor.Rotate(0, 1100 * Time.deltaTime, 0, Space.Self); if (kiteTail != null) kiteTail.Rotate(1500 * Time.deltaTime, 0, 0, Space.Self);
            if (k > 0.8f && Random.value < Time.deltaTime * 14) { var a = Random.insideUnitCircle.normalized; Bullets.Burst(KitePad + new Vector3(a.x, 0.02f, a.y) * Random.Range(3f, 7f), new Vector3(a.x, 0.4f, a.y).normalized, Vector3.down, Bullets.Kind.Stone, 2.4f); }
        }
    }
}

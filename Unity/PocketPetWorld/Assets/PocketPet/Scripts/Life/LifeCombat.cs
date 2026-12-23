using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PocketPet
{
    /// Shooting, GTA style: blood, ragdoll falls, bodies stay down. Hold Fire and you lock onto whoever is nearest the middle
    /// of the screen; drag a second finger to swing the camera and pick someone else. Health
    /// and armor, cover behind buildings, ammo and reloads, Vipers who shoot back, and Maple
    /// Police who come after you when shots ring out. Hits bleed (Gore.cs): spray, wounds,
    /// splatter and pools, and the people you drop fall as ragdolls and stay down.
    /// It all unlocks with the after-dark life (Vic's number).
    public partial class Life
    {
        class Foe
        {
            public Avatar Body;
            public int Team;                 // 0 Viper, 1 Maple Police
            public float Hp, Armor;
            public int Gun;
            public float NextShot, LastShot = -9, DownAt = -1, StrafeFlip, Strafe = 1, ArrestClock, Engaged;   // Engaged: last time they could see or hit you
            public bool GaveUp;              // walked off because you got away (not knocked out)
            public bool Down, Leaving, Fight, Frozen, Mission, Raid, Posted;   // Posted: holds near Post (a guard on a deployment)   // Raid: a rival crew you rolled up on (Crew war)    // Fight: part of a turf shootout
            public GameObject Held, Stars;
            public Vector3 HitAt, HitDir, Post;    // where the last bullet hit them, and which way it was going
            public float HitPower = 1;
            public Vector3 Pos => Body.transform.position;
            public bool Active => Body != null && !Down && !Leaving;
        }

        // Where the last shot came from and how hard the gun hits, for blood spray and falls.
        Vector3 lastShotFrom;
        float lastShotPower = 1;
        bool dying;
        static float GorePower(Arms.Gun gun) => Mathf.Clamp(gun.Damage / 28f, 0.7f, 2.4f);
        Vector3 ShotDir(Vector3 at) { var d = at - lastShotFrom; return d.sqrMagnitude < 1e-4f ? Vector3.forward : d.normalized; }

        readonly List<Foe> foes = new List<Foe>();
        bool gunOut, firing, rangeOn, wasOutside = true;
        int mag = -1, magGun = -1, rangeGun, fightBlock = -1;
        float nextShot, reloadUntil, lastShotAt = -99, lastHurtAt = -99, lostFor, copClock, arrestShown;
        GameObject heldGun, vestLook;
        int heldKind = -1, vestKind = -1;
        Foe lockFoe;
        int lockTarget = -1;

        // Interface.
        RectTransform combatUi, statusCard;
        Image fireImg, medImg, hpBar, armorBar, reticle, hurt;
        readonly List<Image> badges = new List<Image>();
        Text gunText, rangeText, medCount, statusNote;
        GameObject gunChip;

        bool CanFight => Save.dealOn && Save.guns.Count > 0;
        int AimLevel => Skills.Level(Save.skills[(int)Skill.Aim]);
        bool InFight => foes.Exists(f => f.Active) || Save.wanted > 0;

        void SetUpCombat()
        {
            var safe = Hud.Safe;
            combatUi = Ui.Rect("Combat", safe);
            Ui.Stretch(combatUi);

            var fire = Hud.RoundButton(combatUi, "crosshair", Shapes.Hex("#E2463A"), Color.white, 124, null, out fireImg);
            Ui.Place(fireImg.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-150, 256), new Vector2(124, 124));
            Hud.AddCaption(fireImg.transform, "Fire");
            fire.gameObject.AddComponent<HoldButton>().Changed = PressFire;

            var chip = Hud.Pill(combatUi, "Gun", Hud.Glass, Color.white, 20, CycleGun);
            gunChip = chip.gameObject;
            Ui.Place((RectTransform)chip.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-138, 416), new Vector2(270, 52));
            gunText = chip.GetComponentInChildren<Text>();

            Hud.RoundButton(combatUi, "plus", Hud.Glass, Hud.Mint, 78, UseMedkit, out medImg);
            Ui.Place(medImg.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-290, 272), new Vector2(78, 78));
            medCount = Ui.Label("Count", medImg.transform, "", 18, Color.white, true);
            Ui.Place(medCount.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 1), new Vector2(0, -4), new Vector2(120, 26));

            // Health, armor and the wanted badges, top center.
            var card = Hud.Card("Status", safe, Hud.Glass);
            statusCard = card.rectTransform;
            Ui.Place(statusCard, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -18), new Vector2(470, 82));
            hpBar = StatusBar(card.transform, "heart", Hud.Coral, -14);
            armorBar = StatusBar(card.transform, "shield", Shapes.Hex("#4FA3FF"), -46);
            for (int i = 0; i < 5; i++)
            {
                var b = Ui.Panel("Badge", card.transform, Color.white);
                b.sprite = Icons.Get("badge");
                b.raycastTarget = false;
                Ui.Place(b.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(282 + i * 36, -14), new Vector2(32, 32));
                badges.Add(b);
            }
            statusNote = Ui.Label("Note", card.transform, "", 17, Hud.Muted, true, TextAnchor.MiddleLeft);
            Ui.Place(statusNote.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(282, -48), new Vector2(180, 28));
            rangeText = Ui.Label("Range", safe, "", 26, Color.white, true);
            Ui.Shadow(rangeText, 0.6f, 2);
            Ui.Place(rangeText.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -108), new Vector2(700, 40));

            // The lock-on ring and the red flash when you get hit.
            reticle = Ui.Panel("Lock", Hud.Root, Shapes.Hex("#FF5A4E"));
            reticle.sprite = Icons.Ring(0.09f);
            reticle.raycastTarget = false;
            reticle.rectTransform.sizeDelta = new Vector2(88, 88);
            reticle.gameObject.SetActive(false);   // only ever shown over a target, never by default
            hurt = Ui.Panel("Hurt", Hud.Root, new Color(0.9f, 0.1f, 0.08f, 0));
            hurt.sprite = null;
            hurt.raycastTarget = false;
            Ui.Stretch(hurt.rectTransform);
            hurt.transform.SetAsFirstSibling();

            SetUpOutfitters();
        }

        Image StatusBar(Transform card, string icon, Color color, float y)
        {
            var ic = Ui.Panel("Icon", card, color);
            ic.sprite = Icons.Get(icon);
            ic.raycastTarget = false;
            Ui.Place(ic.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(16, y), new Vector2(26, 26));
            var bg = Ui.Panel("Bg", card, new Color(1, 1, 1, 0.12f), false, 4f);
            bg.raycastTarget = false;
            Ui.Place(bg.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(52, y - 8), new Vector2(206, 12));
            var bar = Ui.Panel("Bar", bg.transform, color, false, 4f);
            bar.raycastTarget = false;
            bar.rectTransform.anchorMin = Vector2.zero; bar.rectTransform.anchorMax = Vector2.one; bar.rectTransform.pivot = new Vector2(0, 0.5f);
            bar.rectTransform.offsetMin = bar.rectTransform.offsetMax = Vector2.zero;
            return bar;
        }

        static void Fill(Image bar, float v) => bar.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(v), 1);

        // ---------- Every frame ----------

        /// Out of police sight: inside your house, a shop, work or another interior, or out past the edge of town.
        /// The street and yard in front of your house are NOT hidden.
        bool HiddenAt(Vector3 me) => !Deployed && !RaidHere && (Inside || Home.IsInside(me) || (!You.InTown(me) && !Home.Grid.InBounds(HouseGrid.ToCell(me))));

        float ffToldAt = -99;

        void CombatTick()
        {
            float dt = Time.deltaTime;
            if (ShopIn != null) ShopIn.Daylight(darkness);
            OutfittersTick();

            bool onFoot = !InCar && !InTank && !InHeli && !InShip && !InJet && Hud.Walking && creator == null && !Sniping;
            bool show = (CanFight || Deployed) && onFoot && !Hud.Busy && (Deployed || !AtWork && (rangeOn || RaidHere || InTower || (ShopIn == null && You.InTown(You.transform.position))));
            if (combatUi.gameObject.activeSelf != show) combatUi.gameObject.SetActive(show);
            if (!show) firing = false;
            bool status = (CanFight || Deployed || Save.wanted > 0) && creator == null && !Hud.Busy && (gunOut || Save.hp < 99.5f || Save.wanted > 0 || foes.Count > 0 || rangeOn || (Save.armor > 0 && show));
            if (statusCard.gameObject.activeSelf != status) statusCard.gameObject.SetActive(status);
            rangeText.gameObject.SetActive(rangeOn && !Hud.Busy);

            if (InFight && Speed > 1)
            {
                SetSpeed(1);
                if (Time.unscaledTime - ffToldAt > 6) { ffToldAt = Time.unscaledTime; Toast(Save.wanted > 0 ? "No fast-forward while the police are after you." : "No fast-forward in a fight.", true); }
            }
            if (Save.gun >= 0 && !Save.guns.Contains(Save.gun)) Save.gun = Save.guns.Count > 0 ? Save.guns[0] : -1;
            if (Save.gun < 0 && Save.guns.Count > 0) Save.gun = Save.guns[0];

            // Step back outside while the police are shooting (or Vipers are on you) and the gun
            // comes straight back out, so you're not caught empty-handed at the door.
            bool outside = onFoot && !AtWork && ((ShopIn == null && You.InTown(You.transform.position)) || RaidHere);
            if (outside && !wasOutside && !gunOut && !rangeOn && Save.gun >= 0 && CanFight
                && (Save.wanted >= 2 || foes.Exists(f => f.Active && f.Team == 0)))
            {
                gunOut = true;
                nextShot = Mathf.Max(nextShot, Time.time + 0.15f);
                Life.PlayClip(Arms.Sound("reload"), 0.35f);
            }
            wasOutside = outside;

            // Holster when you start doing something else, get in the car or go quiet for a while.
            if (gunOut && (InCar || !Deployed && ((You.Current != null && !InFight && !rangeOn) || (!rangeOn && !InFight && Time.time - lastShotAt > 9 && !firing)))) gunOut = false;
            int inHand = !gunOut ? (You.Current != null && You.Current.Act.Anim == "shoot_onehanded" ? Mathf.Max(0, Save.gun) : -1) : rangeOn ? rangeGun : Save.gun;
            HoldGun(inHand);
            WearVest();

            PickTarget();
            You.AimYaw = gunOut && !InCar && (lockFoe != null || lockTarget >= 0) ? Quaternion.LookRotation(Flat(LockPoint() - You.transform.position) + Vector3.forward * 1e-4f).eulerAngles.y : (float?)null;
            if (firing && show && Speed > 0) TryFire();
            if (reloadUntil > 0 && Time.time >= reloadUntil) FinishReload();

            FoesTick(dt);
            ChaseTick(dt);
            PoliceTick(dt);
            WantedTick(dt);
            JobTick(dt);
            RaidTick(dt);
            RangeTick(dt);
            DeployTick();

            // Out of a fight, you get your breath back.
            if (!InFight && Time.time - lastHurtAt > 6 && Save.hp < 100) Save.hp = Mathf.Min(100, Save.hp + dt * 3);
            var c = hurt.color; c.a = Mathf.MoveTowards(c.a, 0, Time.unscaledDeltaTime * 0.8f); hurt.color = c;

            if (status)
            {
                Fill(hpBar, Save.hp / 100f);
                Fill(armorBar, Save.armorKind > 0 ? Save.armor / Arms.Armor[Save.armorKind].max : 0);
                for (int i = 0; i < badges.Count; i++) badges[i].color = i < Save.wanted ? (Mathf.Repeat(Time.unscaledTime * 2, 1) < 0.5f || copSeen ? Hud.Gold : Shapes.Hex("#B08A2E")) : new Color(1, 1, 1, 0.16f);
                statusNote.text = Save.wanted > 0 ? (copSeen ? "They see you!" : "Lose them " + Mathf.CeilToInt(Mathf.Max(0, LoseTime - lostFor)) + "s") : Save.armorKind > 0 ? Arms.Armor[Save.armorKind].name : "";
            }
            if (show)
            {
                int g = rangeOn ? rangeGun : Save.gun;
                if (g >= 0)
                {
                    var gun = Arms.Guns[g];
                    int left = rangeOn || Deployed ? 999 : Save.ammo[gun.Ammo];
                    int inMag = magGun == g && mag >= 0 ? mag : Mathf.Min(gun.Mag, left);
                    gunText.text = gun.Name + "   " + (reloadUntil > 0 ? "reloading" : rangeOn || Deployed ? inMag + " / range" : inMag + " / " + Mathf.Max(0, left - inMag));
                }
                gunChip.SetActive(g >= 0);
                medImg.gameObject.SetActive(Save.medkits > 0 && !rangeOn && !Deployed);
                medCount.text = Save.medkits + " left";
                fireImg.color = reloadUntil > 0 ? Shapes.Hex("#8C3A33") : firing ? Shapes.Hex("#FF6B5E") : Shapes.Hex("#E2463A");
            }
            // The lock-on ring sits over whoever you're aiming at.
            bool ring = gunOut && show && (lockFoe != null || lockTarget >= 0);
            if (ring)
            {
                var sp = Rig.Cam.WorldToScreenPoint(LockPoint());
                ring = sp.z > 0;
                if (ring && RectTransformUtility.ScreenPointToLocalPointInRectangle(Hud.Root, sp, null, out var local))
                {
                    reticle.rectTransform.anchoredPosition = local + Hud.Root.rect.size * (Hud.Root.pivot - new Vector2(0.5f, 0.5f));
                    reticle.rectTransform.anchorMin = reticle.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                    float pulse = 1 + Mathf.Sin(Time.unscaledTime * 10) * 0.05f;
                    reticle.rectTransform.localScale = Vector3.one * pulse;
                }
            }
            if (!InTank && !InHeli && !InShip && !InJet && reticle.gameObject.activeSelf != ring) reticle.gameObject.SetActive(ring);
        }

        static Vector3 Flat(Vector3 v) { v.y = 0; return v; }

        // ---------- Your gun ----------

        void PressFire(bool down)
        {
            firing = down;
            if (!down) return;
            if (Speed == 0) SetSpeed(1);
            if (!gunOut)
            {
                if (!rangeOn && Save.gun < 0) return;
                You.CancelAll();
                gunOut = true;
                nextShot = Mathf.Max(nextShot, Time.time + 0.15f);
                Life.PlayClip(Arms.Sound("reload"), 0.35f);
            }
        }

        void CycleGun()
        {
            if (rangeOn || Save.guns.Count < 2) { Toast(Save.guns.Count < 2 ? "Buy another gun at Maple Outfitters to switch." : "Use the range gun for now."); return; }
            if (Save.guns.Count > 2) { OpenWeaponWheel(); return; }
            int i = Save.guns.IndexOf(Save.gun);
            Save.gun = Save.guns[(i + 1) % Save.guns.Count];
            mag = -1; reloadUntil = 0;
            Toast(Arms.Guns[Save.gun].Name + " in hand.");
            Life.PlayClip(Arms.Sound("reload"), 0.4f);
        }

        void UseMedkit()
        {
            if (Save.medkits <= 0) return;
            if (Save.hp >= 99) { Toast("You're already in good shape."); return; }
            Save.medkits--;
            Save.hp = Mathf.Min(100, Save.hp + 60);
            Burst(You.Head, Hud.Mint);
            Sfx("ui_confirmation_002", 0.5f);
            Toast("Patched up. Health " + Mathf.RoundToInt(Save.hp) + ".  " + Save.medkits + " med kits left.");
        }

        void HoldGun(int gun)
        {
            if (heldGun != null && (heldKind != gun || heldGun.GetComponent<GunHold>().Hand == null)) { Destroy(heldGun); heldGun = null; heldKind = -1; }
            if (gun < 0 || heldGun != null || You.Look.Hand == null) return;
            heldGun = Arms.Make(transform, gun);
            var h = heldGun.AddComponent<GunHold>();
            h.Hand = You.Look.Hand; h.Owner = You.transform;
            heldKind = gun;
        }

        void WearVest()
        {
            int want = Save.armor > 0.5f && !InCar ? Save.armorKind : 0;
            if (vestLook != null && (vestKind != want || vestLook.GetComponent<GunHold>().Hand == null)) { Destroy(vestLook); vestLook = null; vestKind = -1; }
            if (want <= 0 || vestLook != null) return;
            var chest = Chest(You.Look.Body);
            if (chest == null) return;
            vestLook = Arms.Vest(transform, want);
            vestLook.transform.localScale = new Vector3(0.95f, 0.95f, 0.85f);
            var h = vestLook.AddComponent<GunHold>();
            h.Hand = chest; h.Owner = You.transform; h.Offset = new Vector3(0, 0.02f, 0.02f);
            vestKind = want;
        }

        static Transform Chest(Transform body)
        {
            if (body == null) return null;
            Transform best = null;
            foreach (var t in body.GetComponentsInChildren<Transform>())
            {
                string n = t.name.ToLowerInvariant();
                if (n.Contains("chest")) return t;
                if (best == null && (n == "torso" || n == "spine2" || n.EndsWith("spine.002") || n == "spine1")) best = t;
            }
            return best;
        }

        void PickTarget()
        {
            lockFoe = null; lockTarget = -1;
            if (!gunOut) return;
            int g = rangeOn ? rangeGun : Save.gun;
            if (g < 0) return;
            float reach = Arms.Guns[g].Range * 1.15f;
            var me = You.transform.position;
            var look = Quaternion.Euler(0, Rig.Yaw, 0) * Vector3.forward;
            float best = float.MaxValue;
            if (rangeOn && ShopIn != null)
            {
                for (int i = 0; i < ShopIn.Targets.Count; i++)
                {
                    if (targetUp[i] < 0.8f || targetLeft[i] <= 0) continue;
                    var to = Flat(ShopIn.Targets[i].position - me);
                    float score = Vector3.Angle(look, to) + to.magnitude * 2;
                    if (score < best) { best = score; lockTarget = i; }
                }
                return;
            }
            foreach (var f in foes)
            {
                if (!f.Active) continue;
                var to = Flat(f.Pos - me);
                if (to.magnitude > reach || !Clear(me, f.Pos)) continue;
                float score = Vector3.Angle(look, to) * 0.6f + to.magnitude * 3 - (f.Fight || f.Team == 0 || f.Team == 2 ? 8 : 0);
                if (score < best) { best = score; lockFoe = f; }
            }
        }

        Vector3 LockPoint()
        {
            if (lockFoe != null) return lockFoe.Pos + Vector3.up * 1.15f;
            if (lockTarget >= 0 && ShopIn != null) return ShopIn.Targets[lockTarget].TransformPoint(new Vector3(0, 1.15f, -0.06f));
            return You.transform.position + You.transform.forward * 10 + Vector3.up * 1.2f;
        }

        void TryFire()
        {
            int g = rangeOn ? rangeGun : Save.gun;
            if (g < 0 || !gunOut || Time.time < nextShot || reloadUntil > 0) return;
            var gun = Arms.Guns[g];
            int left = rangeOn || Deployed ? 999 : Save.ammo[gun.Ammo];
            if (magGun != g || mag < 0) { magGun = g; mag = Mathf.Min(gun.Mag, left); }
            if (mag <= 0)
            {
                if (left <= 0)
                {
                    nextShot = Time.time + 0.4f;
                    PlayClip(Arms.Sound("empty"), 0.6f);
                    if (Time.time - arrestShown > 3) { arrestShown = Time.time; Toast("Out of " + Arms.Ammo[gun.Ammo].name.ToLower() + ". Maple Outfitters sells more.", true); }
                    return;
                }
                reloadUntil = Time.time + Arms.ReloadTime(g);
                PlayClip(Arms.Sound(Arms.ReloadSound(g)), 0.6f);
                return;
            }
            nextShot = Time.time + gun.Rate;
            mag--;
            if (!rangeOn && !Deployed) Save.ammo[gun.Ammo] = Mathf.Max(0, Save.ammo[gun.Ammo] - 1);
            lastShotAt = Time.time;

            var from = Muzzle(heldGun, You.transform.position + Vector3.up * 1.3f + You.transform.forward * 0.4f);
            var at = LockPoint();
            float d = Flat(at - You.transform.position).magnitude;
            float chance = gun.Accuracy + AimLevel * 0.025f + (Deployed && Save.armyMedals != null && Save.armyMedals.Contains("Silver Star") ? 0.1f : 0) - d / gun.Range * 0.3f - (You.Moving ? 0.08f : 0);
            bool locked = lockFoe != null || lockTarget >= 0;
            bool hit = locked && d <= gun.Range * 1.15f && Random.value < Mathf.Clamp(chance, 0.12f, 0.96f);
            Vector3 end = hit ? at + Random.insideUnitSphere * 0.12f : at + new Vector3(Random.Range(-0.8f, 0.8f), Random.Range(-0.5f, 0.6f), Random.Range(-0.8f, 0.8f));
            Shot(from, end, gun, true);
            if (!You.Moving && You.Current == null) You.Look.Play("shoot_onehanded", true);
            if (hit && lockFoe != null)
            {
                float dmg = gun.Damage * (gun.Type == Arms.Shotgun ? Mathf.Lerp(1, 0.35f, d / gun.Range) : 1) * (1 + AimLevel * 0.03f);
                HitFoe(lockFoe, dmg, end);
                TrainAim(3);
            }
            else if (hit && lockTarget >= 0) HitTarget(lockTarget, end);
            else if (!hit) Spark(end, false);
            if (Deployed) DeployFired(from, end, hit && lockFoe != null);
            if (rangeOn) rangeShots++;
            else if (You.InTown(You.transform.position)) ShotsFired();
        }

        void FinishReload()
        {
            reloadUntil = 0;
            int g = rangeOn ? rangeGun : Save.gun;
            if (g < 0) return;
            magGun = g;
            mag = Mathf.Min(Arms.Guns[g].Mag, rangeOn || Deployed ? 999 : Save.ammo[Arms.Guns[g].Ammo]);
        }

        static Vector3 Muzzle(GameObject gun, Vector3 fallback)
        {
            if (gun == null) return fallback;
            var m = gun.transform.Find("Muzzle");
            return m != null ? m.position : fallback;
        }

        void TrainAim(float xp)
        {
            int i = (int)Skill.Aim;
            int before = Skills.Level(Save.skills[i]);
            Save.skills[i] += xp;
            int after = Skills.Level(Save.skills[i]);
            if (after > before) { Toast("Aim skill is now level " + after + "!"); Sfx("jingle_skill", 0.6f); }
        }

        // ---------- Effects ----------

        static Material tracerMat;

        void Shot(Vector3 from, Vector3 to, Arms.Gun gun, bool mine)
        {
            int g = System.Array.IndexOf(Arms.Guns, gun);
            lastShotFrom = from; lastShotPower = GorePower(gun);
            float dist = (from - You.transform.position).magnitude;
            PlayClip(Arms.Sound(Arms.ShotSound(g)), Mathf.Clamp01(1.1f - dist / 45f) * (mine ? 0.55f : 0.42f));
            // Muzzle flash: a quick glow and a burst of light.
            var flash = Shapes.Ball(null, from, gun.Type == Arms.Shotgun || gun.Type == Arms.Lmg ? 0.3f : 0.2f, Shapes.Glow(Shapes.Hex("#FFD27A")), "Flash");
            var l = flash.AddComponent<Light>();
            l.type = LightType.Point; l.range = 5; l.intensity = 3; l.color = Shapes.Hex("#FFB35A"); l.shadows = LightShadows.None;
            Destroy(flash, 0.06f);
            // A bright tracer streak.
            if (tracerMat == null) tracerMat = Shapes.Glow(Shapes.Hex("#FFE7A3"));
            int lines = gun.Type == Arms.Shotgun ? 5 : 1;
            for (int i = 0; i < lines; i++)
            {
                var go = new GameObject("Tracer");
                var lr = go.AddComponent<LineRenderer>();
                lr.sharedMaterial = tracerMat;
                lr.positionCount = 2;
                var end = to + (i == 0 ? Vector3.zero : Random.insideUnitSphere * 0.5f);
                lr.SetPosition(0, from); lr.SetPosition(1, Vector3.Lerp(from, end, 0.92f));
                lr.startWidth = 0.05f; lr.endWidth = 0.015f;
                lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                Destroy(go, Shooting ? 0.14f : 0.07f);
            }
        }

        static void Spark(Vector3 at, bool hit)
        {
            var go = new GameObject("Spark");
            go.transform.position = at;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.duration = 0.2f; main.loop = false; main.startLifetime = 0.35f; main.startSpeed = hit ? 3.2f : 4.5f; main.startSize = hit ? 0.09f : 0.06f;
            main.startColor = hit ? Shapes.Hex("#FFFFFF") : Shapes.Hex("#FFC35A"); main.gravityModifier = 0.8f;
            var em = ps.emission; em.rateOverTime = 0; em.SetBursts(new[] { new ParticleSystem.Burst(0, hit ? 14 : 9) });
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Sphere; shape.radius = 0.05f;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = Resources.Load<Material>("PocketPet/Particle");
            ps.Play();
            Destroy(go, 1f);
            if (!hit && Random.value < 0.25f) PlayClip(Arms.Sound("ricochet"), 0.25f);
        }

        public static void PlayClip(AudioClip clip, float volume)
        {
            if (sfx != null && clip != null && volume > 0.01f) sfx.PlayOneShot(clip, volume);
        }

        // ---------- People who shoot back ----------

        Foe SpawnFoe(int team, Vector3 at, int gun, float hp, bool fight, int top = -1, int bottom = -1, string name = null)
        {
            string model = team == 1 ? (Random.value < 0.5f ? "Casual3_Male" : "Worker_Female") : Avatar.Bodies[Random.Range(0, 5)].model;
            var body = Avatar.Spawn(Town.transform, model, Random.Range(0, 6), Random.Range(0, 8), top >= 0 ? top : team == 1 ? 2 : 4, bottom >= 0 ? bottom : team == 1 ? 0 : 1, name ?? (team == 1 ? "Officer" : "Viper"));
            body.Mirror = true;
            body.transform.position = at;
            body.transform.rotation = Quaternion.LookRotation(Flat(You.transform.position - at) + Vector3.forward * 1e-4f);
            body.Play("idle", false, true);
            var f = new Foe { Body = body, Team = team, Hp = hp, Gun = gun, Fight = fight, Engaged = Time.time, NextShot = Time.time + Random.Range(0.8f, 1.8f), Strafe = Random.value < 0.5f ? -1 : 1, StrafeFlip = Time.time + Random.Range(1.5f, 3f) };
            if (team == 1)
            {
                // A navy cap and a gold badge so the police read at a glance.
                var cap = Shapes.Cylinder(body.transform, new Vector3(0, 1.82f, 0), new Vector3(0.3f, 0.06f, 0.3f), Shapes.Mat(Shapes.Hex("#1E2A50"), 0.4f), "Cap");
                Shapes.Box(cap.transform, new Vector3(0, -0.2f, 0.55f), new Vector3(0.9f, 0.3f, 0.6f), Shapes.Mat(Shapes.Hex("#1E2A50"), 0.4f), "Brim");
                cap.AddComponent<CapFollow>().Body = body;
                if (Save.wanted >= 4) f.Armor = 40;
            }
            f.Held = Arms.Make(Town.transform, gun);
            var h = f.Held.AddComponent<GunHold>(); h.Hand = body.Hand; h.Owner = body.transform;
            foes.Add(f);
            return f;
        }

        void FoesTick(float dt)
        {
            var me0 = You.transform.position;
            bool hidden0 = InCar || HiddenAt(me0) || Sniping;   // up on a roof, nobody down here can see you
            for (int i = foes.Count - 1; i >= 0; i--)
            {
                if (i >= foes.Count) continue;   // a knockout or arrest just cleared the street
                var f = foes[i];
                if (f.Body == null) { foes.RemoveAt(i); continue; }
                var p = f.Pos;
                // Rival crews go for whoever's closest: you, your crew, or the car you're sitting in.
                var me = me0; bool hidden = hidden0; Ally ally = null;
                if (f.Team == 0) RaidAim(f, ref me, ref hidden, out ally);
                else if (f.Team == 2) SquadAim(f, ref me, ref hidden, out ally);
                var to = Flat(me - p);
                float d = to.magnitude;

                if (f.Down)
                {
                    // Down for good. The body stays on the street until it cleans itself up.
                    if (!f.Frozen && Time.time - f.DownAt > 1.3f) { f.Frozen = true; if (!f.Body.Limp) f.Body.Freeze("death"); }
                    if (Time.time - f.DownAt > 75) { Remove(f); foes.RemoveAt(i); }
                    continue;
                }
                if (f.Leaving)
                {
                    if (Time.time - f.DownAt > 1.2f)
                    {
                        var away = Flat(p - me).normalized;
                        if (away.sqrMagnitude < 0.01f) away = Vector3.forward;
                        Step(f, away, 1.6f, dt, true);
                        f.Body.Play("walk", false, true);
                    }
                    if (Time.time - f.DownAt > 7 || d > 45) { Remove(f); foes.RemoveAt(i); }
                    continue;
                }

                bool arresting = f.Team == 1 && Save.wanted == 1;
                bool shooter = f.Team == 0 || f.Team == 2 || Save.wanted >= 2;
                var gun = Arms.Guns[f.Gun];

                // Vipers don't chase you forever. If you get away (inside, home, the hideout, a car,
                // or just out of their sight for a while) they give up and walk off, so the fight ends.
                if (!hidden && d <= gun.Range * 1.2f && Clear(p, me)) f.Engaged = Time.time;
                if (f.Raid)
                {
                    // A rival crew holds its spot: only over if you leave the hit for good.
                    if ((me0 - raidAt).magnitude > 85 || raidStage == 0) { GiveUp(f); continue; }
                }
                else if (f.Team == 2)
                {
                    // Red Talon fight until the mission's over: only gone if you've flown home.
                    if (!Deployed) { GiveUp(f); continue; }
                }
                else if (f.Team == 0)
                {
                    bool job = f.Fight || f.Mission;   // a turf shootout or crew job: only over if YOU leave
                    float lost = Time.time - f.Engaged;
                    if (d > (job ? 45 : 80) || (hidden && lost > 6f) || (!job && lost > 18f))
                    {
                        GiveUp(f);
                        continue;
                    }
                    // Stuck behind a wall where neither of you can get a shot: they come round the corner.
                    if (job && !hidden && lost > 14f) Flank(f, me);
                }
                float lo = arresting ? 0 : 5, hi = arresting ? 1.2f : gun.Range * 0.75f;
                Vector3 move = Vector3.zero; float speed = 0;
                if (!hidden)
                {
                    if (Time.time > f.StrafeFlip) { f.Strafe = -f.Strafe; f.StrafeFlip = Time.time + Random.Range(1.4f, 3.2f); }
                    if (d > hi) { move = to.normalized; speed = d > 12 ? 3.3f : 2.4f; }
                    else if (d < lo) { move = -to.normalized; speed = 1.8f; }
                    else if (shooter) { move = Vector3.Cross(Vector3.up, to.normalized) * f.Strafe; speed = 1.4f; }
                }
                else if (f.Team == 1 && d < 60 && !InCar)
                {
                    // Lost sight of you: search where you went, but never walk into your house.
                    // If you're home, they stake out the sidewalk in front of it until they give up.
                    bool home = Home.IsInside(me);
                    var goal = home ? new Vector3(Home.FrontDoor.x + ((i % 3) - 1) * 1.8f, 0, -10.6f - (i / 3) * 1.5f) : me;
                    var tg = Flat(goal - p);
                    if (tg.magnitude > (home ? 0.5f : 4f)) { move = tg.normalized; speed = 2.4f; }
                    if (home) to = Flat(Home.FrontDoor - p);
                }
                // A guard holds near their post unless you're right on top of them.
                if (f.Posted && speed > 0 && d > 14 && Flat(p + move - f.Post).magnitude > 5 && Vector3.Dot(move, f.Post - p) <= 0) { move = Vector3.Cross(Vector3.up, to.normalized) * f.Strafe; speed = Flat(p - f.Post).magnitude > 6 ? 0 : 1.2f; }
                var was = p;
                if (speed > 0) Step(f, move, speed, dt, false);
                if (speed > 0 && Flat(f.Pos - was).sqrMagnitude < 1e-6f) speed = 0;   // blocked: stand still instead of walking in place
                if (d > 0.05f) f.Body.transform.rotation = Quaternion.Slerp(f.Body.transform.rotation, Quaternion.LookRotation(to + Vector3.forward * 1e-4f), dt * 8);
                bool shotRecently = Time.time - f.LastShot < 0.35f;
                f.Body.Play(speed > 2.5f ? "run" : speed > 0 ? "walk" : shotRecently ? "shoot_onehanded" : "idle", false, true);

                // Cuffs at wanted level one.
                if (arresting && !hidden)
                {
                    if (d < 1.5f) { f.ArrestClock += dt; if (f.ArrestClock > 0.4f && Time.time - arrestShown > 1.2f) { arrestShown = Time.time; Hud.Say("Hands behind your back!", Hud.Coral, 1.2f); } }
                    else f.ArrestClock = Mathf.Max(0, f.ArrestClock - dt * 2);
                    if (f.ArrestClock > 2.4f) { Arrested(); return; }
                }

                // Shooting back.
                if (shooter && !hidden && Time.time >= f.NextShot && d <= gun.Range && Clear(p, me))
                {
                    f.NextShot = Time.time + Random.Range(0.7f, 1.5f) * (gun.Auto ? 0.8f : 1);
                    f.LastShot = Time.time;
                    var from = Muzzle(f.Held, p + Vector3.up * 1.3f);
                    float chance = 0.48f - d / gun.Range * 0.25f - (You.Moving ? 0.16f : 0) - AimLevel * 0.01f;
                    bool hit = Random.value < Mathf.Clamp(chance, 0.08f, 0.7f);
                    var target = (ally != null ? ally.Pos : InCar ? me : You.transform.position) + Vector3.up * 1.1f;
                    var end = hit ? target : target + new Vector3(Random.Range(-1f, 1f), Random.Range(-0.6f, 0.8f), Random.Range(-1f, 1f));
                    Shot(from, end, gun, false);
                    if (hit && ally != null) HurtAlly(ally, gun.Damage * 0.45f, end);
                    else if (hit && InCar) HurtInCar(gun.Damage * 0.45f, end);
                    else if (hit) Hurt(gun.Damage * (f.Team == 1 ? 0.5f : f.Team == 2 ? 0.3f : 0.45f), end);
                    else Spark(end, false);
                }
            }
            // A turf shootout ends when every Viper in it is down, or you walked away from it.
            if (fightBlock >= 0 && !foes.Exists(f => f.Fight && f.Team == 0 && f.Active))
            {
                if (foes.Exists(f => f.Fight && f.GaveUp)) LeftShootout();
                else WonShootout();
            }
            if (gaveUpToast && !foes.Exists(f => f.Team == 0 && f.Active))
            {
                gaveUpToast = false;
                if (fightBlock < 0) Toast("The Vipers gave up and left. You're in the clear.");
            }
        }

        bool gaveUpToast;

        void GiveUp(Foe f)
        {
            f.Leaving = true; f.GaveUp = true;
            f.DownAt = Time.time - 1.2f;      // start walking off right away
            if (lockFoe == f) lockFoe = null;
            gaveUpToast = true;
        }

        void Flank(Foe f, Vector3 me)
        {
            for (int tries = 0; tries < 16; tries++)
            {
                var spot = me + Quaternion.Euler(0, Random.Range(0, 360f), 0) * Vector3.forward * Random.Range(9f, 14f);
                if (!Town.Walkable(spot) || !Clear(spot, me)) continue;
                f.Body.transform.position = spot;
                f.Engaged = Time.time;
                return;
            }
            f.Engaged = Time.time - 8f;   // try again in a few seconds
        }

        void LeftShootout()
        {
            int b = fightBlock;
            fightBlock = -1;
            gaveUpToast = false;
            if (b >= 0 && b < Save.turf.Length) Save.turf[b] = 0;
            EndHit(false, "You left the shootout, so the Vipers took " + BlockName(b) + ". Win it back later.");
        }

        void Step(Foe f, Vector3 dir, float speed, float dt, bool loose)
        {
            var p = f.Pos;
            var step = dir * speed * dt;
            bool ok(Vector3 q) => WalkableHere(q) || (loose && !InTower);
            if (ok(p + step + dir * 0.3f)) f.Body.transform.position = p + step;
            else
            {
                var side = Vector3.Cross(Vector3.up, dir) * f.Strafe;
                if (ok(p + side * speed * dt + side * 0.3f)) f.Body.transform.position = p + side * speed * dt;
                else f.Strafe = -f.Strafe;
            }
        }

        /// Is the line between two people clear of buildings, trees and walls? (Cover works both ways.)
        bool Clear(Vector3 a, Vector3 b)
        {
            if (Town == null) return true;
            if (InTower) return true;   // open-plan floors: they see you across the room (lose them on another floor)
            var d = Flat(b - a);
            int n = Mathf.CeilToInt(d.magnitude / 0.7f);
            for (int i = 1; i < n; i++)
            {
                var q = a + d * (i / (float)n);
                if (!WalkableHere(q)) return false;
            }
            return true;
        }

        /// Outside it's the town; inside a tower it's the floor you're on (desks and walls block).
        bool WalkableHere(Vector3 q) => Deployed && deployMap != null ? deployMap.Grid.Walkable(HouseGrid.ToCell(q)) : InTower && Tower != null && Tower.Grid != null ? Tower.Grid.Walkable(HouseGrid.ToCell(q)) : Town.Walkable(q);

        void HitFoe(Foe f, float dmg, Vector3 at)
        {
            var dir = ShotDir(at);
            f.HitAt = at; f.HitDir = dir; f.HitPower = lastShotPower;
            bool vest = f.Armor > dmg * 0.5f;
            Sfx("impactSoft_medium_00" + Random.Range(0, 2), 0.5f);
            if (f.Armor > 0) { float soak = Mathf.Min(f.Armor, dmg * 0.7f); f.Armor -= soak; dmg -= soak; }
            f.Hp -= dmg;
            f.Engaged = Time.time;
            // Blood: a vest catches most of it (sparks off the plate), skin doesn't.
            if (vest) { Spark(at, true); Gore.Hit(at, dir, f.Pos.y, lastShotPower * 0.45f); }
            else { Gore.Hit(at, dir, f.Pos.y, lastShotPower); Gore.Wound(f.Body, at); }
            if (f.Team == 1 && Save.wanted < 2) { Save.wanted = 2; Toast("You shot at a cop. Now they're shooting back!", true); }
            if (f.Hp > 0) { Stagger(f.Body, dir, lastShotPower); if (!f.Body.Current.StartsWith("run")) f.Body.Play("recievehit", true); return; }
            KnockDown(f);
        }

        /// A hit knocks someone back a step before they catch themselves.
        void Stagger(Avatar body, Vector3 dir, float power)
        {
            if (body == null) return;
            var flat = Flat(dir).normalized * Mathf.Clamp(0.1f * power, 0.06f, 0.25f);
            var to = body.transform.position + flat;
            if (WalkableHere(to)) body.transform.position = to;
        }

        void KnockDown(Foe f)
        {
            f.Down = true; f.DownAt = Time.time;
            if (f.HitDir == Vector3.zero) { f.HitAt = f.Pos + Vector3.up * 1.2f; f.HitDir = -f.Body.transform.forward; f.HitPower = 1.2f; }
            // They drop where they're hit: a ragdoll fall pushed along the shot, then a pool spreads.
            f.Body.Play("death", true);
            DropGun(f.Held, f.Pos);
            f.Held = null;
            Gore.Ragdoll(f.Body, f.HitAt, f.HitDir, f.HitPower);
            Gore.Pool(f.Body, f.HitPower > 1.8f ? 1.25f : 1);
            Gore.Corpse(f.Body);
            Sfx("impactGeneric_light_000", 0.6f);
            if (f.Team == 1) { Save.wanted = Mathf.Min(5, Save.wanted + 1); Toast("Officer down! Wanted level " + Save.wanted + ".", true); }
            else if (Save.wanted == 1 && Random.value < 0.5f) Save.wanted = 2;
            if (f.Team == 0) Save.heat = Mathf.Min(100, Save.heat + 3);
        }

        void Remove(Foe f)
        {
            if (f.Held != null) Destroy(f.Held);
            if (f.Stars != null) Destroy(f.Stars);
            if (f.Body != null) Destroy(f.Body.gameObject);
        }

        /// The gun falls out of their hand onto the ground next to them.
        static void DropGun(GameObject held, Vector3 at)
        {
            if (held == null) return;
            held.transform.SetParent(null, true);
            var p = held.transform.position; p.y = at.y + 0.04f;
            p += new Vector3(Random.Range(-0.5f, 0.5f), 0, Random.Range(-0.5f, 0.5f));
            held.transform.position = p;
            held.transform.rotation = Quaternion.Euler(0, Random.Range(0f, 360f), 90);
            Destroy(held, 60);
        }

        void ClearFoes()
        {
            // The fallen stay where they fell for a while (they clean themselves up); the rest go.
            foreach (var f in foes) { if (f.Down && f.Body != null && f.Body.Limp) { if (f.Held != null) Destroy(f.Held); continue; } Remove(f); }
            foes.Clear();
            lockFoe = null;
            gaveUpToast = false;
        }

        void Hurt(float dmg, Vector3 at)
        {
            if (InTank) { HurtRig(myTank, dmg * 1.5f, at); return; }
            if (InHeli) { HurtRig(myHeli, dmg * 1.2f, at); return; }
            if (InShip) { HurtRig(myShip, dmg, at); return; }
            if (InJet) { HurtPlane(myJet, dmg * 0.2f, at); return; }
            if (dying) return;
            lastHurtAt = Time.time;
            bool vestHit = Save.armor > dmg * 0.5f;
            if (Save.armor > 0) { float soak = Mathf.Min(Save.armor, dmg * 0.7f); Save.armor -= soak; dmg -= soak; if (Save.armor <= 0.5f) { Save.armor = 0; Toast("Your vest is shot through.", true); } }
            Save.hp -= dmg;
            if (Shooting) Save.hp = Mathf.Max(Save.hp, 35);
            var c = hurt.color; c.a = Mathf.Min(0.42f, c.a + 0.22f); hurt.color = c;
            var dir = ShotDir(at);
            if (vestHit) { Spark(at, true); Gore.Hit(at, dir, You.transform.position.y, lastShotPower * 0.4f); }
            else
            {
                Gore.Hit(at, dir, You.transform.position.y, lastShotPower * 0.8f);
                if (!InCar) Gore.Wound(You.Look, at);
                Gore.ScreenHit(Hud.Root, Mathf.Clamp01(dmg / 25f));
            }
            Sfx("impactSoft_medium_000", 0.6f);
            if (!You.Moving && You.Current == null) You.Look.Play("recievehit", true);
            if (Save.hp <= 0)
            {
                if (InCar || Shooting) { KnockedOut(); return; }
                // You go down in a heap first, then everything goes dark.
                dying = true;
                Gore.Ragdoll(You.Look, at, dir, lastShotPower);
                Gore.Pool(You.Look, 0.8f);
                StartCoroutine(GoDark());
            }
        }

        System.Collections.IEnumerator GoDark()
        {
            yield return new WaitForSecondsRealtime(2.2f);
            Gore.GetUp(You.Look, false);
            dying = false;
            KnockedOut();
        }

        // ---------- Turf shootouts ----------

        static string GunBlocked(LifeSave s) => s.guns.Count == 0 ? "You need a gun (Maple Outfitters or Vic)" : s.gun >= 0 && s.ammo[Arms.Guns[s.gun].Ammo] <= 0 ? "You're out of ammo" : null;

        void ViperShootout()
        {
            int b = Save.turfHit;
            if (b < 0) return;
            fightBlock = b;
            Save.shootouts++;
            if (rival != null) rival.gameObject.SetActive(false);
            var at = BlockAt(b);
            int n = 2 + Mathf.Min(2, Save.shootouts / 3);
            for (int i = 0; i < n; i++)
            {
                var spot = at + Quaternion.Euler(0, 140 + i * 50, 0) * Vector3.forward * (6 + i * 1.5f);
                if (!Town.Walkable(spot)) spot = at + new Vector3(i * 1.2f, 0, 2);
                SpawnFoe(0, spot, i % 2 == 0 ? 5 : 6, 60 + Save.shootouts * 4, true);
            }
            gunOut = true;
            firing = false;
            SetSpeed(1);
            Sfx("ui_error_004", 0.5f);
            Hud.Say("They're pulling guns!", Hud.Coral, 2.5f);
            Toast("Shootout on " + BlockName(b) + "! Hold Fire. Drag another finger to aim, keep moving and use buildings for cover.", true);
        }

        void WonShootout()
        {
            int b = fightBlock;
            fightBlock = -1;
            Save.heat = Mathf.Min(100, Save.heat + 8);
            EndHit(true, "You won the shootout. The Vipers scattered and " + BlockName(b) + " stays yours.");
            Burst(You.Head, CrewColor);
        }

        // ---------- The police ----------

        bool copSeen;
        float LoseTime => 9 + Save.wanted * 4;

        void ShotsFired()
        {
            if (Save.wanted == 0)
            {
                Save.wanted = 1;
                lostFor = 0;
                copClock = 2.5f;
                Toast("Shots fired! Maple Police are on the way. Get out of sight to lose them.", true);
            }
            else lostFor = Mathf.Min(lostFor, LoseTime * 0.4f);
        }

        void WantedTick(float dt)
        {
            // On a sniper roof the police come to your ladder instead (see the nest), and you can't lose them up there.
            if (Sniping && Save.wanted > 0) { copSeen = false; lostFor = 0; return; }
            if (Save.wanted <= 0)
            {
                copSeen = false;
                foreach (var f in foes) if (f.Team == 1 && f.Active) { f.Leaving = true; f.DownAt = Time.time; }
                return;
            }
            var me = You.transform.position;
            bool hidden = HiddenAt(me);
            int cops = foes.FindAll(f => f.Team == 1 && f.Active).Count;
            copClock -= dt;
            if (!hidden && !InCar && cops < Mathf.Min(Save.wanted + 1, 5) && copClock <= 0)
            {
                copClock = 5.5f - Save.wanted * 0.5f;
                for (int tries = 0; tries < 14; tries++)
                {
                    var spot = me + Quaternion.Euler(0, Random.Range(0, 360f), 0) * Vector3.forward * Random.Range(22f, 30f);
                    if (!Town.Walkable(spot) || !Town.World.Contains(new Vector2(spot.x, spot.z))) continue;
                    SpawnFoe(1, spot, Save.wanted >= 4 ? 4 : Save.wanted >= 3 ? 2 : 0, 55 + Save.wanted * 10, false);
                    break;
                }
            }
            // Hiding at home: the police stake out the sidewalk where you can see them.
            bool atHome = Home.IsInside(me);
            if (atHome && !InCar && cops < Mathf.Min(Save.wanted + 1, 4) && copClock <= 0)
            {
                copClock = 3.5f;
                for (int tries = 0; tries < 6; tries++)
                {
                    var spot = new Vector3(Home.FrontDoor.x + (Random.value < 0.5f ? -1 : 1) * Random.Range(16f, 26f), 0, Random.Range(-12.5f, -10.5f));
                    if (!Town.Walkable(spot)) continue;
                    SpawnFoe(1, spot, Save.wanted >= 4 ? 4 : Save.wanted >= 3 ? 2 : 0, 55 + Save.wanted * 10, false);
                    break;
                }
            }
            bool carSeen = copSeen;   // set by the cruisers this frame
            copSeen = carSeen;
            if (!hidden)
                foreach (var f in foes)
                    if (f.Team == 1 && f.Active && Flat(f.Pos - me).magnitude < (InCar ? 14 : 26) && Clear(f.Pos, me)) { copSeen = true; break; }
            lostFor = copSeen ? 0 : lostFor + dt * (hidden ? 3 : 1);
            if (lostFor >= LoseTime)
            {
                Save.wanted = 0;
                lostFor = 0;
                Toast("You lost the police. Wanted level cleared.");
                Sfx("jingle_skill", 0.5f);
            }
        }

        void Arrested()
        {
            int level = Mathf.Max(1, Save.wanted);
            bool clean = Stock() == 0;
            int fine = clean ? 120 * level : 250 * level + 100 * Mathf.Min(10, Stock());
            bool fired = Save.career == "police";
            if (fired) { if (AtWork) LeaveOffice(); Save.career = ""; Save.careerLevel = 0; }
            Save.arrests++;
            Save.billsDue += fine;
            bool hadStreet = Save.guns.RemoveAll(g => Arms.Guns[g].Street) > 0;
            for (int g = 0; g < Save.dealStock.Length; g++) Save.dealStock[g] = Save.stash ? Save.dealStock[g] * 3 / 4 : 0;
            Save.heat = Mathf.Max(Save.heat, 40);
            AfterFight();
            // A night in the holding cell, out at 8 AM.
            float add = Save.minute >= 8 * 60 ? 1440 - Save.minute + 8 * 60 : 8 * 60 - Save.minute;
            Save.minute += add - 0.5f;
            You.Place(new Vector3(-35, 0, -66.6f), 0);
            Sfx("ui_error_004", 0.8f);
            Hud.OpenModal("Busted!", new Vector2(920, 560), out var body);
            var text = Ui.Label("Text", body, "Officer Cole snaps the cuffs on. \"You have the right to remain quiet. Use it.\"\n\nYou spend the night in a Maple Police holding cell and walk out at 8 AM. A $" + fine.ToString("N0") + " fine was added to your bills"
                + (hadStreet ? ", and they kept your street guns" : "") + (Save.stash ? "." : ". Anything you were carrying is gone.")
                + (clean ? "\n\nYou weren't carrying anything, so the fine is small." : "")
                + (fired ? "\n\nSergeant Diaz takes your badge. You're off the force." : "")
                + (Save.arrests >= 2 ? "\n\nThat's arrest number " + Save.arrests + "." : ""), 26, Color.white, false, TextAnchor.UpperLeft);
            Ui.Stretch(text.rectTransform, 0, 0, 0, 90);
            var ok = Hud.Pill(body, "Ugh", Hud.Coral, Color.white, 26, Hud.CloseModal);
            Ui.Place((RectTransform)ok.transform, new Vector2(1, 0), new Vector2(1, 0), Vector2.zero, new Vector2(220, 74));
        }

        void KnockedOut()
        {
            if (Deployed) { Medevac(); return; }
            Gore.Clean(You.Look);
            Save.knockouts++;
            Save.clinicVisits++;
            int bill = Mathf.Min(900, 350 + 50 * Save.clinicVisits);
            Save.billsDue += bill;
            string lost = "";
            if (fightBlock >= 0)
            {
                int b = fightBlock;
                fightBlock = -1;
                int cash = Save.dirty / 4;
                Save.dirty -= cash;
                Save.turf[b] = 0;
                EndHit(false, "The Vipers took " + BlockName(b) + ".");
                lost = "\n\nThe Vipers took " + BlockName(b) + (cash > 0 ? " and $" + cash.ToString("N0") + " of dirty cash." : ".");
            }
            bool wanted = Save.wanted > 0;
            AfterFight();
            Save.hp = 70;
            Save.armor = 0;
            Save.minute += 240;
            You.Place(new Vector3(-24, 0, -66.6f), 0);
            Sfx("ui_error_004", 0.7f);
            Hud.OpenModal("Lights out", new Vector2(920, 520), out var body);
            var text = Ui.Label("Text", body, "Everything goes dark...\n\nYou wake up at Maple Clinic four hours later. Dr. Shah: \"You're lucky. Try ducking next time.\" The $" + bill.ToString("N0") + " bill went in with your others."
                + (wanted ? " The police lost track of you while you were out." : "") + lost, 26, Color.white, false, TextAnchor.UpperLeft);
            Ui.Stretch(text.rectTransform, 0, 0, 0, 90);
            var ok = Hud.Pill(body, "Ow", Hud.Coral, Color.white, 26, Hud.CloseModal);
            Ui.Place((RectTransform)ok.transform, new Vector2(1, 0), new Vector2(1, 0), Vector2.zero, new Vector2(220, 74));
        }

        void AfterFight()
        {
            if (raidStage > 0) EndRaid(null);   // knocked out or busted: the crew scatters
            ClearFoes();
            ClearCruisers();
            if (jobKind >= 0) EndJob();
            if (InCar) ExitCar();
            You.ResetAll();
            Save.wanted = 0;
            lostFor = 0;
            gunOut = false; firing = false; reloadUntil = 0;
            fightBlock = -1;
            if (rival != null && Save.turfHit >= 0) rival.gameObject.SetActive(true);
            Rig.FollowTarget = You.transform;
            Rig.Mode = CameraRig.View.Overview;
        }
    }

    /// A button you hold down (Fire): reports press and release.
    public class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public System.Action<bool> Changed;
        public void OnPointerDown(PointerEventData e) => Changed?.Invoke(true);
        public void OnPointerUp(PointerEventData e) => Changed?.Invoke(false);
        void OnDisable() => Changed?.Invoke(false);
    }

    /// Keeps a police cap on a head that bobs with the walk.
    public class CapFollow : MonoBehaviour
    {
        public Avatar Body;
        Transform head;

        void LateUpdate()
        {
            if (Body == null) return;
            if (head == null)
                foreach (var t in Body.GetComponentsInChildren<Transform>())
                {
                    var n = t.name.ToLowerInvariant();
                    if (n == "head" || n.EndsWith("head")) { head = t; break; }
                }
            if (head == null) return;
            transform.SetPositionAndRotation(head.position + Vector3.up * 0.2f, Quaternion.Euler(0, Body.transform.eulerAngles.y, 0));
        }
    }
}

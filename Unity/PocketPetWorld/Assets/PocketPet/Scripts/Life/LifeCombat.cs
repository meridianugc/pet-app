using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PocketPet
{
    /// Shooting, GTA style: blood, ragdoll falls, bodies stay down. You aim with the crosshair (LifeAim.cs), crouch
    /// and use cover (LifeCover.cs), and so do they (LifeFoeCover.cs). Health
    /// and armor, ammo and reloads, Vipers who shoot back, and Maple
    /// Police who come after you when shots ring out. Hits bleed (Gore.cs): spray, wounds,
    /// splatter and pools, and the people you drop fall as ragdolls and stay down.
    /// It all unlocks with the after-dark life (Vic's number).
    public partial class Life
    {
        partial class Foe
        {
            public Avatar Body;
            public int Team;                 // 0 Viper, 1 Maple Police
            public float Hp, Armor, ArmorFull;
            public Vests Vest;
            public int Gun;
            public float NextShot, LastShot = -9, DownAt = -1, StrafeFlip, Strafe = 1, ArrestClock, Engaged;   // Engaged: last time they could see or hit you
            public bool Story;               // here for a story mission: never gives up and never wanders off
            public bool Shop; public int Purse; public Workplace Room;     // somebody defending their own place, and the room it's in (none out in town)
            public bool GaveUp;              // walked off because you got away (not knocked out)
            public bool Down, Leaving, Fight, Frozen, Mission, Raid, Posted;   // Posted: holds near Post (a guard on a deployment)   // Raid: a rival crew you rolled up on (Crew war)    // Fight: part of a turf shootout
            public GameObject Held, Stars;
            public Vector3 HitAt, HitDir, Post;    // where the last bullet hit them, and which way it was going
            public float HitPower = 1;
            // Cover: what they're behind, where they keep down and where they lean out from, and how they get there.
            public Vector3 Known; public float KnownAt = -1, HpFull, LookNext; public bool Back, Searching;      // where they think you are, and since when; Back: hurt, and keeping further off
            public FightMap.Face Hide; public bool HasHide, Rush, Closer, LeanEnd, Saw;
            public Vector3 HideAt, PeekAt, StuckAt;
            public readonly List<Vector3> Way = new List<Vector3>();
            public int WayAt, Burst, Phase;         // 0 in the open or running, 1 keeping down, 2 leaning out
            public bool OnKnee, Dash; public float DashWay; public float HurtAt = -9, Until, Think, NoSight, StuckFor, CrouchNow, Seen = -9, Pinned = -9;
            public Vector3 Pos => Body.transform.position;
            /// Still in the fight. Somebody down and crawling, begging or giving up isn't, but a bullet still finds them.
            public bool Active => Body != null && !Down && !Leaving && Last == Ending.None;
            public bool Alive => Body != null && !Down && (!Leaving || Fled);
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
        GameObject heldGun;
        Vests vestLook;
        int heldKind = -1, vestKind = -1;
        Foe lockFoe;
        int lockTarget = -1;

        // Interface.
        RectTransform combatUi, statusCard;
        Image fireImg, medImg, hpBar, armorBar, reticle, hurt;
        readonly List<Image> badges = new List<Image>();
        Text gunText, rangeText, medCount, statusNote;
        GameObject gunChip;

        /// A gun or a knife of your own is all it takes, whether or not you still deal with Vic.
        bool CanFight => Save.guns.Count > 0 || Save.knives.Count > 0;
        int AimLevel => Skills.Level(Save.skills[(int)Skill.Aim]);
        bool InFight => foes.Exists(f => f.Active && !f.Calm) || Save.wanted > 0;

        void SetUpCombat()
        {
            var safe = Hud.Safe;
            combatUi = Ui.Rect("Combat", safe);
            Ui.Stretch(combatUi);

            var fire = Hud.RoundButton(combatUi, "crosshair", Shapes.Hex("#E2463A"), Color.white, 182, null, out fireImg);
            Hud.AddCaption(fireImg.transform, "Fire");
            var hold = fire.gameObject.AddComponent<HoldButton>(); hold.Changed = v => { fireRight = v; if (v || !fireLeft) PressFire(v); }; hold.Dragged = d => { if (gunOut) Rig.LookBy(d); };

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

            SetUpFightHud();
            SetUpFists(); SetUpPockets(); SetUpBurglar(); SetUpJail(); Brawl = (who, theyBegin) => { if (this != null && who != null) StartBrawl(who, theyBegin); };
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

        /// Only the stars, with nothing beside them.
        bool statusSlim;
        void SlimStatus(bool slim)
        {
            if (slim == statusSlim) return;
            statusSlim = slim; float x = slim ? 20 : 282;
            foreach (Transform c in statusCard) if (c.name == "Icon" || c.name == "Bg") c.gameObject.SetActive(!slim);
            for (int i = 0; i < badges.Count; i++) badges[i].rectTransform.anchoredPosition = new Vector2(x + i * 36, -14);
            statusNote.rectTransform.anchoredPosition = new Vector2(x, -48);
            statusCard.sizeDelta = new Vector2(slim ? 216 : 470, 82);
        }

        static void Fill(Image bar, float v) => bar.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(v), 1);

        // ---------- Every frame ----------

        /// Out of police sight: inside your house, a shop, work or another interior, or out past the edge of town.
        /// The street and yard in front of your house are NOT hidden.
        bool HiddenAt(Vector3 me) => !Deployed && !RaidHere && !UnderFight && !SkyFight && (Inside || Home.IsInside(me) || (!You.InTown(me) && !Home.Grid.InBounds(HouseGrid.ToCell(me))));

        float ffToldAt = -99;

        void CombatTick()
        {
            float dt = Time.deltaTime;
            if (ShopIn != null) ShopIn.Daylight(darkness);
            OutfittersTick();

            bool onFoot = !lakeRide && !InCar && !InTank && !InHeli && !InShip && !InJet && !InPlane && !bullOn && !InCabin && Hud.Walking && creator == null && !Sniping;
            bool show = !fistsOn && !InLockup && !Locked && (CanFight || Deployed || Save.dealOn || Fought) && onFoot && !Hud.Busy && (Deployed || !AtWork && (rangeOn || UnderFight && !garageRide || RaidHere || InTower || ShopFight || SkyFight || (ShopIn == null && You.InTown(YouAt))));
            if (combatUi.gameObject.activeSelf != show) combatUi.gameObject.SetActive(show);
            if (!show) firing = false;
            bool slim = Dash.MapShown;      // the map in the corner already shows health and armor
            bool status = !InTank && !InHeli && !InShip && !InJet && (!slim || Save.wanted > 0) && !(fistsOn && Save.wanted == 0) && (CanFight || Deployed || Save.wanted > 0) && creator == null && !Hud.Busy && (Save.wanted > 0 || !(gunOut && show) && (Save.hp < 99.5f || foes.Exists(f => f.Active) || rangeOn || (Save.armor > 0 && show)));
            if (statusCard.gameObject.activeSelf != status) statusCard.gameObject.SetActive(status);
            rangeText.gameObject.SetActive(rangeOn && !Hud.Busy);

            if (InFight && Speed > 1)
            {
                SetSpeed(1);
                if (Time.unscaledTime - ffToldAt > 6) { ffToldAt = Time.unscaledTime; Toast(Save.wanted > 0 ? "No fast-forward while the police are after you." : "No fast-forward in a fight.", true); }
            }
            if (show && !Save.gunsBack && !CanFight && Fought) GunBack();
            NoteWeapons(show, onFoot);
            if (show && Save.armoryNews) { Save.armoryNews = false; Sfx("jingle_skill", 0.5f); Toast("Loaded up: " + Save.guns.Count + " guns, plenty of rounds, grenades and a vest. Tap the gun's name to pick one."); }
            if (Save.gun >= 0 && !Save.guns.Contains(Save.gun)) Save.gun = Save.guns.Count > 0 ? Save.guns[0] : -1;
            if (Save.gun < 0 && Save.guns.Count > 0) Save.gun = Save.guns[0];

            // Step back outside while the police are shooting (or Vipers are on you) and the gun
            // comes straight back out, so you're not caught empty-handed at the door.
            bool outside = onFoot && !AtWork && ((ShopIn == null && You.InTown(YouAt)) || RaidHere || UnderFight || SkyFight);
            if (outside && !wasOutside && !gunOut && !fistsOn && !rangeOn && (Save.gun >= 0 || Save.knife >= 0) && CanFight
                && (Save.wanted >= 2 || foes.Exists(f => f.Active && f.Team == 0 && !f.Calm)))
            {
                gunOut = true;
                nextShot = Mathf.Max(nextShot, Time.time + 0.15f);
                Life.PlayClip(Arms.Sound("reload"), 0.35f);
            }
            wasOutside = outside;

            // Holster when you start doing something else, get in the car or go quiet for a while.
            if (gunOut && (InCar || !Deployed && ((You.Current != null && !InFight && !rangeOn) || (!rangeOn && !InFight && Time.time - lastShotAt > 9 && !firing && !Aiming && !crouched && !inCover)))) gunOut = false;
            if (rangeOn || Deployed && (!OnContract || lakeNoGun)) knifeOut = false; else if (Save.gun < 0) knifeOut = Save.knife >= 0;
            int inHand = gunOut && (knifeOut || HandsBusy) ? -1 : !gunOut ? (You.Current != null && You.Current.Act.Anim == "shoot_onehanded" ? Mathf.Max(0, Save.gun) : -1) : rangeOn ? rangeGun : Save.gun;
            HoldGun(inHand);
            WearVest();

            PerfLog.At("aiming"); AimTick(dt, show);
            if (knifeOut || HandsBusy) KnifeTrigger(show); else if ((firing || shotOwed && Time.time - shotOwedAt < 0.6f) && show && Speed > 0) TryFire(); else shotOwed = false;
            if (reloadUntil > 0 && Time.time >= reloadUntil) FinishReload();

            PerfLog.At("sneaking"); StealthTick(dt, show);
            PerfLog.At("FoesTick"); FoesTick(dt);
            PerfLog.At("knife and fists"); KnifeTick(dt, show);
            FistTick(dt); ShoveTick(dt); ScrapTick(dt); StickTick(dt); SwagTick(); PocketTick(dt); BurglarTick(dt); JailTick(dt); FistHudTick();
            PerfLog.At("BodiesTick"); BodiesTick(dt, show);
            PerfLog.At("ChaseTick"); ChaseTick(dt);
            PerfLog.At("PoliceTick"); PoliceTick(dt);
            PerfLog.At("WantedTick"); WantedTick(dt);
            PerfLog.At("JobTick"); JobTick(dt);
            CloseHitTick();
            PerfLog.At("CombatTick"); BreachTick(dt, show); PlateTick(show); RadioTick(dt, show); NightTick(show); EarsTick();
            TacticsTick(dt); TossTick(); BurnTick(dt); BlindTick(); WindowTick(dt); OrderHudTick();
            RaidTick(dt);
            RangeTick(dt);
            DeployTick();

            YourWoundsTick(dt);
            SlowTick();
            PanicTick(dt);
            AfterTick(dt);
            var c = hurt.color; c.a = Mathf.MoveTowards(c.a, 0, Time.unscaledDeltaTime * 0.8f); hurt.color = c;

            if (status)
            {
                // (In a plane the middle is where the way to the runway is.)
                statusCard.anchoredPosition = InPlane ? new Vector2(-312, -28) : InCar ? statusCard.anchoredPosition : new Vector2(0, -18);
                SlimStatus(slim);
                Fill(hpBar, Save.hp / 100f);
                Fill(armorBar, ArmorFull > 0 ? Save.armor / ArmorFull : 0);
                for (int i = 0; i < badges.Count; i++) badges[i].color = i < Save.wanted ? (Mathf.Repeat(Time.unscaledTime * 2, 1) < 0.5f || copSeen ? Hud.Gold : Shapes.Hex("#B08A2E")) : new Color(1, 1, 1, 0.16f);
                statusNote.text = Save.wanted > 0 ? (copSeen ? "They see you!" : "Lose them " + Mathf.CeilToInt(Mathf.Max(0, LoseTime - lostFor)) + "s") : Save.armorKind > 0 ? Arms.Armor[Save.armorKind].name : "";
            }
            if (show)
            {
                int g = rangeOn ? rangeGun : Save.gun;
                if (g >= 0)
                {
                    var gun = MyGun(g);
                    int left = rangeOn || Deployed ? 999 : Save.ammo[gun.Ammo];
                    int inMag = magGun == g && mag >= 0 ? mag : Mathf.Min(gun.Mag, left);
                    gunText.text = gun.Name + "   " + (reloadUntil > 0 ? "reloading" : rangeOn || Deployed ? inMag + " / range" : inMag + " / " + Mathf.Max(0, left - inMag));
                }
                medImg.gameObject.SetActive(Save.medkits > 0 && !rangeOn && !Deployed && (gunOut || Save.hp < 85));
                medCount.text = Save.medkits + " left";
                fireImg.color = !CanFight && !Deployed && !rangeOn ? new Color(0.4f, 0.42f, 0.48f, 0.8f) : reloadUntil > 0 ? Shapes.Hex("#8C3A33") : firing ? Shapes.Hex("#FF6B5E") : Shapes.Hex("#E2463A");
            }
            FightHudTick(show);
            // The ring is for tanks, boats and aircraft, which show it themselves.
            if (!InTank && !InHeli && !InShip && !InJet && reticle.gameObject.activeSelf) reticle.gameObject.SetActive(false);
        }

        static Vector3 Flat(Vector3 v) { v.y = 0; return v; }

        // ---------- Your gun ----------

        void PressFire(bool down)
        {
            firing = down;
            if (!down) return;
            if (Speed == 0) SetSpeed(1);
            // Behind somebody with the blade out: the big button takes them down.
            if (gunOut && knifeOut && TakeReady && grab == null) { firing = false; PressKnife(); return; }
            if (!gunOut)
            {
                if (!rangeOn && !Deployed && Save.gun < 0 && Save.knife < 0) { firing = false; Toast("You have no weapon. Vic sells guns and knives, and Maple Outfitters is on Main Street.", true); return; }
                DrawGun();
            }
            // A quick tap from down low still gets its shot, once you're up far enough to see.
            else if (!knifeOut && (crouched || inCover)) { shotOwed = true; shotOwedAt = Time.time; }
        }

        void CycleGun()
        {
            if (!rangeOn && Save.knives.Count > 0 && Save.guns.Count > 0) { OpenWeaponWheel(); return; }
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
            Save.hp = Mathf.Min(100, Save.hp + 60); yourLimp = 0; WashOff();
            Burst(You.Head, Hud.Mint);
            Sfx("ui_confirmation_002", 0.5f);
            Toast("Patched up. Health " + Mathf.RoundToInt(Save.hp) + ".  " + Save.medkits + " med kits left.");
        }

        void HoldGun(int gun)
        {
            if (heldGun != null && (heldKind != gun || heldGun.GetComponent<GunHold>().Hand == null)) { Destroy(heldGun); heldGun = null; heldKind = -1; }
            if (gun < 0 || heldGun != null || You.Look.Hand == null) return;
            heldGun = Arms.Make(transform, gun); GunProbe.Gun = heldGun;
            var h = heldGun.AddComponent<GunHold>();
            h.Hand = You.Look.Hand; h.Owner = You.transform;
            heldKind = gun; GunKit.Dress(heldGun, gun, rangeOn ? GunKit.AsItCame(gun) : GunKit.Of(Save, gun));
            if (Silenced(gun)) FitSilencer(heldGun, gun);
        }

        void WearVest()
        {
            int want = Save.armor > 0.5f && !InCar && !undressed && deployVest == null ? Save.armorKind : 0;
            if (vestLook != null && (vestKind != want || !vestLook.On)) { vestLook.Off(); vestLook = null; vestKind = -1; }
            if (want > 0 && vestLook == null) { vestLook = Vests.Wear(You.Look, want)?.GetComponent<Vests>(); vestKind = want; }
            if (vestLook != null) vestLook.Wear(Save.armor / Arms.Armor[want].max);

            // Anyone else in armor wears it where you can see it: SWAT, the Iron Jacks, bosses, convoy guards.
            foreach (var f in foes)
            {
                if (f.Body == null || !f.Body.Real) continue;
                if (f.Vest == null) { if (f.Armor <= 0 || !f.Active) continue; f.Vest = Vests.Wear(f.Body, 2)?.GetComponent<Vests>(); f.ArmorFull = f.Armor; }
                if (f.Vest != null) f.Vest.Wear(f.Armor / Mathf.Max(1, f.ArmorFull));
            }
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

        void TryFire()
        {
            int g = rangeOn ? rangeGun : Save.gun;
            if (g < 0 || !gunOut || Time.time < nextShot || reloadUntil > 0 || Plating || rollLeft > 0 || vaultAt >= 0 || dying || ComingUp) return;
            var gun = MyGun(g);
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
                StartReload(g);
                return;
            }
            nextShot = Time.time + gun.Rate;
            mag--;
            if (!rangeOn && !Deployed) Save.ammo[gun.Ammo] = Mathf.Max(0, Save.ammo[gun.Ammo] - 1);
            lastShotAt = Time.time;

            FireShot(gun, g);
            if (rangeOn) rangeShots++;
            else if (UnderFight) { if (Silenced(g)) Noise(YouAt, QuietReach(gun), 0, true); }
            else if (You.InTown(YouAt))
            {
                bool quiet = Silenced(g);
                if (quiet) Noise(YouAt, QuietReach(gun), 0, true);
                if (quiet) Witnessed(YouAt, QuietReach(gun) * 0.8f, true);
                else if (Save.wanted > 0 || AnybodyHears(YouAt)) ShotsFired();
            }
        }

        void FinishReload()
        {
            reloadUntil = 0;
            int g = rangeOn ? rangeGun : Save.gun;
            if (g < 0) return;
            magGun = g;
            mag = Mathf.Min(MyGun(g).Mag, rangeOn || Deployed ? 999 : Save.ammo[Arms.Guns[g].Ammo]);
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

        static Material tracerMat;      // the big guns (tanks, ships, jets) draw their own streaks

        void Shot(Vector3 from, Vector3 to, Arms.Gun gun, bool mine)
        {
            int g = System.Array.IndexOf(Arms.Guns, gun);
            lastShotFrom = from; lastShotPower = GorePower(gun);
            bool quiet = mine && quietShot;
            if (mine) firedAt = Time.time;
            if (!quiet) { Alarm(from); LoudShot(from, mine); }
            float dist = (from - YouAt).magnitude;
            PlayClip(Arms.Sound(quiet ? "suppressed" : Arms.ShotSound(g)), Mathf.Clamp01(1.1f - dist / 45f) * (mine ? 0.55f : 0.42f));
            Bullets.Fired(from, to, FlashSize(gun) * (quiet ? 0.28f : 1), false, gun.Type == Arms.Shotgun ? 4 : 1, 0.05f);
        }

        /// Sparks off something hard (a vest plate, a hull) or a puff where a round lands.
        static void Spark(Vector3 at, bool hit) => Bullets.Burst(at, Vector3.up, Vector3.down, hit ? Bullets.Kind.Metal : Bullets.Kind.Stone, hit ? 0.8f : 1);

        public static void PlayClip(AudioClip clip, float volume)
        {
            if (sfx != null && clip != null && volume > 0.01f) sfx.PlayOneShot(clip, volume);
        }

        // ---------- People who shoot back ----------

        /// The heads their scarf is fitted to.
        static readonly string[] MilitiaModels = { "Casual2_Male", "Casual3_Male", "Casual_Male", "Casual_Bald" };

        Foe SpawnFoe(int team, Vector3 at, int gun, float hp, bool fight, int top = -1, int bottom = -1, string name = null, Avatar like = null)
        {
            string model = like != null ? like.Model : team == 1 ? (Random.value < 0.5f ? "Casual3_Male" : "Casual3_Female") : team == 2 && Deployed ? MilitiaModels[Random.Range(0, MilitiaModels.Length)] : Avatar.Bodies[Random.Range(0, 5)].model;
            var body = Avatar.Spawn(Town.transform, model, like != null ? like.Skin : Random.Range(0, 6), like != null ? like.Hair : Random.Range(0, 8), top >= 0 ? top : team == 1 ? (Save.wanted >= 4 ? 106 : 102) : 4, bottom >= 0 ? bottom : team == 1 ? (Save.wanted >= 4 ? 106 : 102) : 1, name ?? (team == 1 ? "Officer" : "Viper"));
            body.Mirror = true; if (OnFront) body.gameObject.AddComponent<SandFeet>();
            if (at.z < -5000) at.y = PocketPet.Town.GroundY(at.x, at.z, at.y > 0.05f || at.y < -0.05f ? at.y : YouAt.y);
            body.transform.position = at;
            body.transform.rotation = Quaternion.LookRotation(Flat(YouAt - at) + Vector3.forward * 1e-4f);
            body.Play("idle", false, true);
            var f = new Foe { Body = body, Team = team, Hp = hp, Gun = gun, Fight = fight, Engaged = Time.time, NextShot = Time.time + Random.Range(0.8f, 1.8f), Strafe = Random.value < 0.5f ? -1 : 1, StrafeFlip = Time.time + Random.Range(1.5f, 3f) };
            if (team == 1)
            {
                // A navy uniform and a cap with a gold badge so the police read at a glance.
                if (Save.wanted < 4) ArmyKit.Hat(body, ArmyKit.Police);
                if (Save.wanted >= 3) f.Armor = 30;
                if (Save.wanted >= 4)
                {
                    // The heavy squad: vests and helmets.
                    f.Armor = 60; f.Helmet = ArmyKit.Hat(body, ArmyKit.Swat);
                }
            }
            f.Held = Arms.Make(Town.transform, gun);
            var h = f.Held.AddComponent<GunHold>(); h.Hand = body.Hand; h.Owner = body.transform;
            f.Style = team == 1 ? Manner.Cop : team == 2 ? Manner.Squad : Manner.Street; f.HpFull = hp;
            foes.Add(f);
            return f;
        }

        void FoesTick(float dt)
        {
            var me0 = YouAt;
            bool hidden0 = InCar || HiddenAt(me0) && !ShopFight && !InMine || Sniping;   // up on a roof, nobody down here can see you
            for (int i = foes.Count - 1; i >= 0; i--)
            {
                if (i >= foes.Count) continue;   // a knockout or arrest just cleared the street
                var f = foes[i];
                if (f.Body == null) { foes.RemoveAt(i); continue; }
                var p = f.Pos;
                // Rival crews go for whoever's closest: you, your crew, or the car you're sitting in.
                var me = me0; bool hidden = hidden0 || f.Team == 1 && ShopIn != null; Ally ally = null; if (f.Shop && !f.Down && ShopIn != f.Room) { Remove(f); foes.RemoveAt(i); continue; }
                if (f.Team == 0) RaidAim(f, ref me, ref hidden, out ally);
                else if (f.Team == 2) SquadAim(f, ref me, ref hidden, out ally);
                var to = Flat(me - p);
                float d = to.magnitude;

                if (f.Down)
                {
                    if (paintOn) continue;      // paint: out, not dead, and sitting there with both hands up
                    // Down for good. The body stays on the street until it cleans itself up.
                    FallTick(f, dt);
                    if (Time.time - f.DownAt > 200) { Remove(f); foes.RemoveAt(i); }
                    continue;
                }
                if (f.Last != Ending.None && !f.Leaving) { LastTick(f, dt); continue; }
                if (f.Leaving)
                {
                    if (Time.time - f.DownAt > 1.2f)
                    {
                        var away = Flat(p - me).normalized;
                        if (away.sqrMagnitude < 0.01f) away = Vector3.forward;
                        bool runs = f.Fled && f.LegHurt < 0;
                        if (runs) f.CrouchNow = GunPose.On(f.Body).Crouch = 0;
                        Step(f, away, f.LegHurt >= 0 ? 0.9f : runs ? 4.6f : 1.6f, dt, true); Bleed(f);
                        f.Body.Play(runs ? "run" : "walk", false, true);
                    }
                    if (Time.time - f.DownAt > (f.Fled ? 14 : 7) || d > (f.Fled ? 60 : 45)) { Remove(f); foes.RemoveAt(i); }
                    continue;
                }

                if (f.Held_) continue;
                if (f.Manned && ManTick(f, dt)) { if (dying) return; continue; }
                if (f.Calm) { CalmTick(f, dt); continue; }
                if (ImpactTick(f, me, d, !hidden && Clear(p, me), dt)) { if (dying) return; continue; }
                if (f.Team == 0 && ally == null && !hidden && KnifeFoe(f, me, d, dt)) { if (dying) return; continue; }

                bool arresting = f.Team == 1 && (Save.wanted == 1 || Complying);
                bool shooter = f.Team == 0 || f.Team == 2 || Save.wanted >= 2;
                var gun = Arms.Guns[f.Gun];

                // Vipers don't chase you forever. If you get away (inside, home, the hideout, a car,
                // or just out of their sight for a while) they give up and walk off, so the fight ends.
                bool sees = !hidden && Clear(p, me);
                if (sees && !f.Saw) f.Seen = Time.time;
                f.Saw = sees;
                if (sees && d <= gun.Range * 1.2f) f.Engaged = Time.time;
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
                    if (f.Guard != null && Time.time - f.Engaged > 12) { GuardSettles(f); continue; }
                    bool job = f.Fight || f.Mission;   // a turf shootout or crew job: only over if YOU leave
                    float lost = Time.time - f.Engaged;
                    if (!f.Story && (d > (job ? 45 : 80) || (hidden && lost > 6f) || (!job && lost > 18f)))
                    {
                        GiveUp(f);
                        continue;
                    }
                    // Stuck behind a wall where neither of you can get a shot: they come round the corner.
                    if (job && !hidden && lost > 14f) Flank(f, me);
                }
                Believes(f, sees, ally != null || hidden || arresting, ref me, ref to, ref d);
                float lo = arresting ? 0 : muleOn ? 8 : 5, hi = arresting ? 1.2f : gun.Range * 0.75f;
                Vector3 move = Vector3.zero, face = to; float speed = 0; bool mayFire = true;
                bool stacked = shooter && !hidden && Stack(f, me, d, sees, ref move, ref speed, ref face, ref mayFire);
                bool covering = stacked || shooter && !arresting && !hidden && FoeCover(f, me, d, gun, dt, sees, out move, out speed, out face, out mayFire);
                if (covering) { }
                else if (shooter && !hidden && Searches(f, d, dt, out move, out speed, ref face)) { mayFire = sees; f.OnKnee = false; }
                else if (!hidden)
                {
                    if (Time.time > f.StrafeFlip)
                    {
                        // Nothing to hide behind: a quick dash to somewhere else, then they stop (often down on a knee) and shoot from there.
                        f.Dash = !f.Dash && shooter; if (f.Dash && Random.value < 0.65f) f.Strafe = -f.Strafe;
                        f.StrafeFlip = Time.time + (f.Dash ? Random.Range(0.7f, 1.3f) : Random.Range(1.6f, 3.2f)); f.DashWay = d < 9 ? -0.5f : d > 16 ? 0.55f : Random.Range(-0.4f, 0.5f);
                        f.OnKnee = !f.Dash && shooter && d > 9 && f.LegHurt < 0 && Random.value < 0.65f;
                    }
                    if (d > hi) { move = to.normalized; speed = d > 12 ? 3.3f : 2.4f; }
                    else if (d < lo) { move = -to.normalized; speed = 1.8f; }
                    else if (shooter && f.Dash) { move = (Vector3.Cross(Vector3.up, to.normalized) * f.Strafe + to.normalized * f.DashWay).normalized; speed = 3.1f; }
                    // Nobody fights shoulder to shoulder.
                    if (shooter) { var off = Apart(f); if (off != Vector3.zero) { f.OnKnee = false; if (speed > 0) move = (move + off * 1.2f).normalized; else { move = off; speed = 1.5f; } } }
                }
                else if (f.Team == 1 && d < 60 && !InCar)
                {
                    // Lost sight of you: search where you went, but never walk into your house.
                    // If you're home, they stake out the sidewalk in front of it until they give up.
                    bool home = Home.IsInside(me);
                    var goal = home ? new Vector3(Home.FrontDoor.x + ((i % 3) - 1) * 1.8f, 0, -10.6f - (i / 3) * 1.5f) : me;
                    var tg = Flat(goal - p);
                    if (tg.magnitude > (home ? 0.5f : 4f)) { move = tg.normalized; speed = 2.4f; }
                    if (home) to = face = Flat(Home.FrontDoor - p);
                }
                if (f.Guard != null) { if (f.Held != null && !f.Held.activeSelf) f.Held.SetActive(true); if (!covering && !sees) { var way = GuardWay(f, me); if (way != Vector3.zero) { move = way.normalized; speed = 3.2f; face = way; } } }
                // A guard holds near their post unless you're right on top of them.
                if (!covering && f.Posted && speed > 0 && d > 14 && Flat(p + move - f.Post).magnitude > 5 && Vector3.Dot(move, f.Post - p) <= 0) { move = Vector3.Cross(Vector3.up, to.normalized) * f.Strafe; speed = Flat(p - f.Post).magnitude > 6 ? 0 : 1.2f; }
                if (covering || hidden || speed > 0) f.OnKnee = false;
                WoundTick(f, dt, ref speed, ref mayFire);
                var was = p;
                if (HoldsFire(f)) mayFire = false;
                if (speed > 0 && f.Phase == 0) Step(f, move, speed, dt, false);
                if (speed > 0 && f.Phase == 0 && Flat(f.Pos - was).sqrMagnitude < 1e-6f) speed = 0;   // blocked: stand still instead of walking in place
                if (face.sqrMagnitude > 0.002f) f.Body.transform.rotation = Quaternion.Slerp(f.Body.transform.rotation, Quaternion.LookRotation(face), dt * 9);
                if (f.Body.Current != "recievehit" || speed > 0 || Time.time - f.HurtAt > 0.5f) f.Body.Play(speed > 2.5f ? "run" : speed > 0 ? "walk" : "idle", false, true);
                PoseFoe(f, me + Vector3.up * 1.2f, shooter && !hidden, speed > 0, dt);

                // Cuffs at wanted level one.
                if (arresting && !hidden)
                {
                    if (d < 1.5f) { f.ArrestClock += dt; if (f.ArrestClock > 0.4f && Time.time - arrestShown > 1.2f) { arrestShown = Time.time; Hud.Say("Hands behind your back!", Hud.Coral, 1.2f); } }
                    else f.ArrestClock = Mathf.Max(0, f.ArrestClock - dt * 2);
                    if (f.ArrestClock > 2.4f) { Arrested(); return; }
                }

                if (shooter && !sees && mayFire && !f.Manned && !hidden && !InCar && ally == null) BlindFire(f, gun);
                // Shooting back.
                if (shooter && sees && mayFire && f.Held != null && Time.time >= f.NextShot && d <= gun.Range * 1.1f)
                {
                    f.NextShot = Time.time + Random.Range(0.7f, 1.5f) * (gun.Auto ? 0.8f : 1);
                    f.LastShot = Time.time;
                    if (gun.Auto && f.Burst-- > 0) f.NextShot = Time.time + Mathf.Max(0.09f, gun.Rate); else f.Burst = gun.Auto ? Random.Range(2, 5) : 0;      // short bursts
                    StyleFire(f, gun);
                    if (!InCar) { FoeShot(f, gun, ally, d); if (dying) return; continue; }
                    var from = Muzzle(f.Held, p + Vector3.up * 1.3f);
                    float chance = 0.48f - d / gun.Range * 0.25f - AimLevel * 0.01f;
                    bool hit = Random.value < Mathf.Clamp(chance, 0.08f, 0.7f);
                    var target = (ally != null ? ally.Pos : me) + Vector3.up * 1.1f;
                    var end = hit ? target : target + new Vector3(Random.Range(-1f, 1f), Random.Range(-0.6f, 0.8f), Random.Range(-1f, 1f));
                    Shot(from, end, gun, false);
                    if (hit && ally != null) HurtAlly(ally, gun.Damage * 0.45f, end);
                    else if (hit) { HurtInCar(gun.Damage * (ducked ? 0.14f : 0.45f), end); HurtCar(MyCar, gun.Damage * 0.07f, false); if (Random.value < 0.035f) CarShot(new FightMap.Hit { Car = MyCar, Part = FightMap.CarPart.Wheel, Point = MyCar.transform.TransformPoint(new Vector3(Random.value < 0.5f ? 1 : -1, 0.3f, Random.value < 0.5f ? 1 : -1)), Normal = Vector3.up }, 20, false); }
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
            if (RushIn(f, me)) { f.Engaged = Time.time - 6; return; }
            var seen = Rig.Cam.WorldToViewportPoint(f.Pos + Vector3.up);
            if (seen.z > 0 && seen.x > -0.1f && seen.x < 1.1f) { f.Engaged = Time.time - 11; return; }      // never while you're looking at them
            for (int tries = 0; tries < 16; tries++)
            {
                var spot = me + Quaternion.Euler(0, Random.Range(0, 360f), 0) * Vector3.forward * Random.Range(9f, 14f);
                if (!WalkableHere(spot) || !Clear(spot, me)) continue;
                f.Body.transform.position = spot; OnGround(f);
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

        /// Abroad the ground isn't flat: their feet stay on it.
        static void OnGround(Foe f) { var p = f.Pos; if (p.z >= -5000) return; p.y = PocketPet.Town.GroundY(p.x, p.z, p.y); f.Body.transform.position = p; }

        /// Away from whoever on their side is right next to them; zero when there's room.
        Vector3 Apart(Foe f)
        {
            var off = Vector3.zero; var p = f.Pos;
            foreach (var o in foes)
            {
                if (o == f || !o.Active || o.Team != f.Team) continue;
                var by = Flat(p - o.Pos); float m = by.magnitude; if (m >= 1.9f) continue;
                off += m > 0.05f ? by / m * (1.9f - m) : new Vector3(f.Strafe, 0, 0.3f);
            }
            return off.sqrMagnitude < 0.01f ? Vector3.zero : off.normalized;
        }

        void Step(Foe f, Vector3 dir, float speed, float dt, bool loose)
        {
            var p = f.Pos;
            var step = dir * speed * dt;
            bool ok(Vector3 q) => (WalkableHere(q) || (loose && !InTower)) && (!FightMap.On || !FightMap.InCar(q, 0.15f) || FightMap.InCar(p, 0.15f));
            if (ok(p + step + dir * 0.3f)) f.Body.transform.position = p + step;
            else
            {
                var side = Vector3.Cross(Vector3.up, dir) * f.Strafe;
                if (ok(p + side * speed * dt + side * 0.3f)) f.Body.transform.position = p + side * speed * dt;
                else f.Strafe = -f.Strafe;
            }
            OnGround(f);
        }

        /// Is the line between two people clear of buildings, trees and walls? (Cover works both ways.)
        bool Clear(Vector3 a, Vector3 b)
        {
            if (Town == null) return true; if (Smoked(a, b)) return false;
            // In a fight, heights count: a planter hides you crouched, not standing, and you can see through car windows.
            if (FightMap.On && !InCar && FightMap.Inside(a) && FightMap.Inside(b)) return FightMap.Clear(EyeOf(a), EyeOf(b));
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

        /// Eye height for whoever is standing here.
        Vector3 EyeOf(Vector3 p)
        {
            float h = 1.55f;
            if (Flat(p - YouAt).sqrMagnitude < 0.02f) { h -= crouchNow * 0.55f; p += LeanOff; }
            return new Vector3(p.x, (OnFront ? p.y > 0.3f ? p.y : SandFeet.Ground(Flat(p)) : FightMap.GroundAt(p)) + h, p.z);
        }

        /// Outside it's the town; inside a tower it's the floor you're on (desks and walls block).
        bool WalkableHere(Vector3 q) => InMine ? mine.Grid.Stand(q, 0.05f) : Deployed && deployMap != null ? deployMap.Grid.Stand(q) && !WarCity.Wet(q) : InTower && Tower != null && Tower.Grid != null ? Tower.Grid.Walkable(HouseGrid.ToCell(q)) : UnderFight ? under.Grid.Walkable(HouseGrid.ToCell(q)) : ShopIn != null && ShopIn.Grid != null ? ShopIn.Grid.Walkable(HouseGrid.ToCell(q)) : Town.Walkable(q);

        float hitFor;
        void HitFoe(Foe f, float dmg, Vector3 at, BodyParts.Part part = BodyParts.Part.Chest)
        {
            if (f.Body == null || f.Down) return; if (paintOn && f.Team == 2) { PaintOut(f, at, dmg); return; }
            var dir = ShotDir(at);
            f.HitAt = at; f.HitDir = dir; f.HitPower = lastShotPower;
            f.Place = YouAt;
            if (part == BodyParts.Part.Head && KnocksOffHelmet(f, at, dir)) return;
            bool body = part == BodyParts.Part.Chest, vest = body && f.Armor > dmg * 0.5f;
            Sfx("impactSoft_medium_00" + Random.Range(0, 2), 0.5f);
            if (body && f.Armor > 0) { float soak = Mathf.Min(f.Armor, dmg * 0.7f); f.Armor -= soak; dmg -= soak; }
            f.Hp -= dmg; hitFor = dmg;
            f.Engaged = f.HurtAt = Time.time;
            // Blood: a vest catches most of it (sparks off the plate), skin doesn't.
            if (vest) { Spark(at, true); Gore.Hit(at, dir, f.Pos.y, lastShotPower * 0.45f); }
            else { Gore.Hit(at, dir, f.Pos.y, lastShotPower, part == BodyParts.Part.Head); Gore.Wound(f.Body, at); }
            if (f.Team == 1 && Save.wanted < 2) { Save.wanted = 2; Toast("You shot at a cop. Now they're shooting back!", true); }
            if (part == BodyParts.Part.Head) f.Hp = 0;                 // nobody gets up from that
            f.HitPart = part;
            if (f.Last != Ending.None) { if (f.Last == Ending.GiveUp) Save.heat = Mathf.Min(100, Save.heat + 4); KnockDown(f); return; }
            if (f.Hp > 0) { Stagger(f.Body, dir, lastShotPower); Wounded(f, part, at, dir, vest); if (f.Calm) Rouse(f, 0.35f); return; }
            if (!Lingers(f, part, at)) KnockDown(f);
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
            if (f.Down) return;
            f.Down = true; f.DownAt = Time.time; if (f.Team == 1) Rap(Crime.Officer);
            if (f.HitDir == Vector3.zero) { f.HitAt = f.Pos + Vector3.up * 1.2f; f.HitDir = -f.Body.transform.forward; f.HitPower = 1.2f; }
            DropGun(f.Held, f.Pos);
            f.Held = null;
            StartFall(f);
            Beaten(f);
        }

        void FirstOne() { if (Save.First("first-kill")) GunHold.Shakes = 1; }

        /// Out of the fight, one way or the other: what it does to your heat and the police.
        void Beaten(Foe f)
        {
            if (f.Counted) return;
            f.Counted = true; DropBlade(f); FirstOne();
            fightAt = f.Pos; fightDone = Time.time;
            if (lockFoe == f) lockFoe = null;
            if (f.Team == 1) { Save.wanted = Mathf.Min(5, Save.wanted + 1); Toast("Officer down! Wanted level " + Save.wanted + ".", true); }
            else if (Save.wanted == 1 && Random.value < 0.5f) Save.wanted = 2;
            if (f.Team == 0 && !InMine) Save.heat = Mathf.Min(100, Save.heat + (quietShot || f.Held_ ? 1 : 3));
            if (f.Purse > 0) { Haul.Make(Town.transform, "bag", f.Pos + f.Body.transform.right * 0.6f, 40, f.Purse); f.Purse = 0; }
            f.Calm = false;
            SlowFinish(f);
        }

        void Remove(Foe f)
        {
            if (f.Held != null) Destroy(f.Held);
            if (f.Stars != null) Destroy(f.Stars);
            if (f.Ground != null) Destroy(f.Ground, 20);
            if (f.Body != null) Destroy(f.Body.gameObject);
        }

        /// The gun falls out of their hand onto the ground next to them.
        static void DropGun(GameObject held, Vector3 at)
        {
            if (held == null) return;
            held.SetActive(true); held.transform.SetParent(null, true);
            var hold = held.GetComponent<GunHold>(); if (hold != null) Destroy(hold);
            held.AddComponent<FallenGun>().Drop(at.y);
        }

        void ClearFoes()
        {
            // The fallen stay where they fell for a while (they clean themselves up); the rest go.
            var keep = new List<Foe>();
            foreach (var f in foes)
            {
                if (f.Down && f.Body != null) { if (!f.Body.Limp) LetGo(f, 0.4f); if (f.Held != null) Destroy(f.Held); continue; }
                if (f.Last != Ending.None && f.Body != null && !Deployed && !InTower && (f.Pos - YouAt).sqrMagnitude < 70 * 70) { keep.Add(f); continue; }
                Remove(f);
            }
            foes.Clear(); foes.AddRange(keep);
            lockFoe = null;
            gaveUpToast = false;
        }

        void Hurt(float dmg, Vector3 at)
        {
            if (muleOn) { MuleHurt(dmg, at); return; }
            if (suitOn) { SuitHurt(dmg, at); return; }
            if (InTank) { HurtRig(myTank, dmg * 1.5f, at); return; }
            if (InHeli) { HurtRig(myHeli, dmg * 1.2f, at); return; }
            if (InShip) { HurtRig(myShip, dmg, at); return; }
            if (InJet) { HurtPlane(myJet, dmg * 0.2f, at); return; }
            if (dying) return; if (InTourTruck) { HurtTruck(dmg * 0.55f); Spark(at, true); if (Random.value < 0.3f) Sfx("impactPlate_light_000", 0.4f); return; } if (paintOn) { PaintYou(at); return; }
            lastHurtAt = Time.time; if (OnContract && HasUp(UpGym)) dmg *= 0.9f;
            bool vestHit = Save.armor > dmg * 0.5f;
            if (Save.armor > 0) { float soak = Mathf.Min(Save.armor, dmg * 0.7f); Save.armor -= soak; dmg -= soak; if (Save.armor <= 0.5f) { Save.armor = 0; Toast("Your vest is shot through.", true); } }
            Save.hp -= dmg;
            if (Shooting && !tourDies) Save.hp = Mathf.Max(Save.hp, 35);
            var c = hurt.color; c.a = Mathf.Min(0.42f, c.a + 0.22f); hurt.color = c;
            var dir = ShotDir(at);
            if (vestHit) { Spark(at, true); Gore.Hit(at, dir, YouAt.y, lastShotPower * 0.4f); }
            else
            {
                Gore.Hit(at, dir, YouAt.y, lastShotPower * 0.8f);
                if (!InCar) { Gore.Wound(You.Look, at); YouHit(dir, dmg, at); }
                Gore.ScreenHit(Hud.Root, Mathf.Clamp01(dmg / 25f));
            }
            Sfx("impactSoft_medium_000", 0.6f);
            
            if (Save.hp <= 0)
            {
                if (InCar || Shooting && !tourDies) { KnockedOut(); return; }
                if (Sniping) LeaveNest(false);         // flat behind the rifle: put it away first
                // You go down in a heap first, then everything goes dark.
                dying = true; firing = false; aimHeld = aimOn = false; LeaveCover(); crouched = false;
                Gore.Ragdoll(You.Look, at, dir, lastShotPower);
                Gore.Pool(You.Look, 0.8f);
                StartCoroutine(GoDark());
            }
        }

        bool tourDies;      // the "clinic" test tour really goes down; other tours never do

        System.Collections.IEnumerator GoDark()
        {
            if (tourDies) yield return new WaitForSeconds(2.2f); else yield return new WaitForSecondsRealtime(2.2f);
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
            foreach (var g in rivalGang) if (g != null) g.gameObject.SetActive(false);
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
            Toast("Shootout on " + BlockName(b) + "! Tap Aim to line them up, and Cover to get behind something.", true);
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

        void ShotsFired(string why = null)
        {
            if (OnContract) return;      // nobody calls the police in a war
            if (Save.wanted == 0)
            {
                Save.wanted = 1;
                lostFor = 0;
                copClock = 2.5f;
                Toast(why ?? "Shots fired! " + (Abroad.Here == null ? "Maple Police" : "The police") + " are on the way. Get out of sight to lose them.", true);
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
            var me = YouAt;
            bool hidden = HiddenAt(me) || SkyFight;
            int cops = foes.FindAll(f => f.Team == 1 && f.Active).Count;
            copClock -= dt;
            if (!hidden && !InCar && !PlaneUp && cops < Mathf.Min(Save.wanted + 1, 5) && copClock <= 0 && !cruisers.Exists(x => x.Leave < 0 && !x.Deployed && !x.Swat))
            {
                copClock = 5.5f - Save.wanted * 0.5f;
                for (int tries = 0; tries < 14; tries++)
                {
                    var spot = me + Quaternion.Euler(0, Random.Range(0, 360f), 0) * Vector3.forward * Random.Range(22f, 30f);
                    if (!Town.Walkable(spot) || !Town.World.Contains(new Vector2(spot.x, spot.z)) && Abroad.Here != Abroad.Coast) continue; spot.y = me.z < -5000 ? me.y : 0;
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

        /// You've been in a fight or in trouble before, so you did have a weapon at some point.
        bool Fought => Save.arrests > 0 || Save.busts > 0 || Save.knockouts > 0 || Save.shootouts > 0 || System.Array.Exists(Save.ammo, a => a > 0);

        string weaponsNoted;

        /// One line in perf.txt whenever what decides if you can shoot changes.
        void NoteWeapons(bool show, bool onFoot)
        {
            string line = "WEAPONS: Fire button " + (show ? "shown" : "hidden") + ", guns " + Save.guns.Count + ", in hand " + Save.gun + ", knives " + Save.knives.Count + ", Vic " + Save.dealOn + ", on foot " + onFoot
                + ", at work " + AtWork + ", inside " + (ShopIn != null ? ShopIn.name : "no") + ", in town " + You.InTown(YouAt) + ", screen open " + Hud.Busy + ", arrests " + Save.arrests + ", errors " + GlitchesIn("CombatTick");
            if (line == weaponsNoted) return;
            weaponsNoted = line; if (Perf != null) Perf.Write(line);
        }

        /// The police used to keep every street gun, which could leave you with nothing to shoot. Whoever has
        /// fought before and has no weapon left gets a pistol back, once.
        void GunBack()
        {
            Save.gunsBack = true; int g = Arms.OfType(Arms.Pistol, true)[0];
            Save.guns.Add(g); Save.gun = g; Save.ammo[0] = Mathf.Max(Save.ammo[0], 90); Sfx("jingle_skill", 0.5f);
            Toast(Save.arrests > 0 ? "The police gave your " + Arms.Guns[g].Name + " back." : "You found your " + Arms.Guns[g].Name + ". It's loaded.");
        }

        void KnockedOut()
        {
            if (Deployed) { Medevac(); return; }
            ScoreLost();
            if (UnderFight) { KnockedOutBelow(); return; }
            if (StoryCaught("You went down")) return;
            if (InPrison) { Gore.Clean(You.Look); yourLimp = 0; Save.bloodOn = 0; AfterFight(); Save.hp = 60; StepInto(pen, pen.P0(Workplace.MyCell * 3 + 1.5f, 0, 39.4f), 180); Toast("You wake up on your bunk with a bandage on"); return; }
            Gore.Clean(You.Look); yourLimp = 0; Save.bloodOn = 0;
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
            Hud.OpenStory("hospital", "Lights out", new Vector2(920, 520), out var body);
            var text = Ui.Label("Text", body, "Everything goes dark...\n\nYou wake up at Maple Clinic four hours later. Dr. Shah: \"You're lucky. Try ducking next time.\" The $" + bill.ToString("N0") + " bill went in with your others."
                + (wanted ? " The police lost track of you while you were out." : "") + lost, 26, Color.white, false, TextAnchor.UpperLeft);
            Ui.Stretch(text.rectTransform, 0, 0, 0, 90);
            var ok = Hud.Pill(body, "Ow", Hud.Coral, Color.white, 26, Hud.CloseModal);
            Ui.Place((RectTransform)ok.transform, new Vector2(1, 0), new Vector2(1, 0), Vector2.zero, new Vector2(220, 74));
        }

        void AfterFight()
        {
            if (raidStage > 0) EndRaid(null);   // knocked out or busted: the crew scatters
            LetGoOf(); callers.Clear();
            ClearFoes();
            ClearCruisers();
            if (jobKind >= 0) EndJob();
            if (InCar) ExitCar();
            if (InPlane) LeavePlane();
            You.ResetAll();
            Save.wanted = 0;
            lostFor = 0;
            gunOut = false; firing = false; reloadUntil = 0;
            fightBlock = -1;
            if (rival != null && Save.turfHit >= 0) { rival.gameObject.SetActive(true); foreach (var g in rivalGang) if (g != null) g.gameObject.SetActive(true); }
            Rig.FollowTarget = You.transform;
            Rig.Mode = CameraRig.View.Overview;
        }
    }

    /// A button you hold down (Fire): reports press and release.
    public class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IInitializePotentialDragHandler, IDragHandler
    {
        public System.Action<bool> Changed;
        public System.Action<Vector2> Dragged;       // the finger slid while holding, in pixels: turns the view
        public void OnInitializePotentialDrag(PointerEventData e) => e.useDragThreshold = false;
        public void OnDrag(PointerEventData e) => Dragged?.Invoke(e.delta);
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
            transform.SetPositionAndRotation(head.position + Vector3.up * 0.15f, Quaternion.Euler(0, Body.transform.eulerAngles.y, 0));
        }
    }
}

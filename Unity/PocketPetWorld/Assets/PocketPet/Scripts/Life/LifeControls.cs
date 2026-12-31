using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// The controls while you walk around. One big button in the corner always does the obvious thing with whatever is
    /// in front of you, and holding it shows everything else on a dial. Around it: Jump (hold to crouch and sneak),
    /// your weapon, and your home while you're in it. The map with your health sits top left, the phone at the right
    /// edge. Tapping bare floor does nothing.
    public partial class Life
    {
        /// Something in reach the big button can use.
        struct Reachable { public Thing T; public Vector3 At; public float Score; }

        /// What the big button does right now.
        class MainAct
        {
            public string Key, Say, Icon; public Sprite Art;
            public Action Tap, Hold; public bool Off;
        }

        const float ReachFar = 2.6f, MainR = 91;
        static readonly Color MainOn = new Color(0.24f, 0.86f, 0.59f, 0.95f), MainStop = new Color(0.91f, 0.35f, 0.31f, 0.92f), MainIdle = new Color(0.094f, 0.118f, 0.18f, 0.4f);

        Image mainImg, mainPic, gunImg, gunIcon, homeImg;
        Text mainText;
        HudPress mainPress;
        RectTransform nearUi, nearTag; Text nearText;
        readonly Image[] nearDots = new Image[4];
        readonly Collider[] reachHits = new Collider[160];
        readonly List<Reachable> reach = new List<Reachable>();
        readonly HashSet<Thing> reachSeen = new HashSet<Thing>();
        Thing reachNow; MainAct offer; string offerShown; int gunShown = -2;
        float reachScan, offerScan, rimFor; bool ranByStick;

        /// On your own feet with the stick live, whether or not a dial is up.
        bool OnFeet => Hud.Walking && !Building && !InCar && !Sniping && creator == null && !InBootCamp && !armyScript && !palmBusy && !InTank && !InHeli && !InShip && !InJet && !InPlane && !bullOn && !InCabin;
        /// Crouching works anywhere on foot, with or without a weapon out.
        bool CanSneak => OnFeet && !OnLadder && !garageRide && !flyRide && !dying && You.Bike == null && You.Current == null && !You.Sitting && !You.Lying && !(You.Swim != null && You.Swim.Swimming);

        void SetUpControls()
        {
            var safe = Hud.Safe; Thumbs.Read(Save.thumbs, Save.lefty); DriveHud.SteerTune = Mathf.Clamp(Save.steerTune, -1, 1); Car.Help = Mathf.Clamp(Save.driveHelp, 0, 2); Car.Paddles = Save.paddles;
            mainPress = Hud.PressButton(safe, "check", MainIdle, Color.white, MainR * 2, () => offer?.Tap?.Invoke(), HoldMain, out mainImg);
            AtCorner(mainImg, 97, 150, MainR);
            mainPic = mainImg.transform.Find("Icon").GetComponent<Image>(); mainPic.preserveAspect = true;
            mainPic.rectTransform.sizeDelta = new Vector2(76, 76); mainPic.rectTransform.anchoredPosition = new Vector2(0, 29);
            mainText = Ui.Label("Say", mainImg.transform, "", 23, Color.white, true);
            mainText.raycastTarget = false; mainText.resizeTextForBestFit = true; mainText.resizeTextMinSize = 14; mainText.resizeTextMaxSize = 23;
            Ui.Place(mainText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -36), new Vector2(124, 52));

            Hud.PressButton(combatUi, "crosshair", Hud.Glass, Color.white, 128, () => { PressFire(true); firing = false; }, () => { if (!rangeOn && Save.guns.Count + Save.knives.Count > 0) OpenWeaponWheel(); else CycleGun(); SlideOnDial(gunImg); }, out gunImg);
            AtCorner(gunImg, 258, 270, 64); Hud.AddCaption(gunImg.transform, "Gun");
            gunIcon = gunImg.transform.Find("Icon").GetComponent<Image>(); gunIcon.preserveAspect = true;

            Hud.PressButton(safe, "home", Hud.Glass, Color.white, 128, HomeDial, () => { HomeDial(); SlideOnDial(homeImg); }, out homeImg);
            AtCorner(homeImg, 258, 270, 64); Hud.AddCaption(homeImg.transform, "Home");

            Hud.PhoneHeld += QuickDial;
            Hud.TimePressed += TimeDial;
            Dash.HornHeld += CarDial;
            Dash.PhoneTapped += OpenPhone; Dash.PhoneHeld += QuickDial;
            Dash.MapHeld += () => { if (!InCar && !Hud.Covered) SwitchView(); };

            // What the big button is about: its name over the thing itself, and a dot on anything else in reach.
            nearUi = Ui.Rect("Near", Hud.Root); Ui.Stretch(nearUi); nearUi.SetAsFirstSibling();
            nearUi.gameObject.AddComponent<Canvas>();      // moves with the view: keeps the rest of the screen from being laid out again
            for (int i = 0; i < nearDots.Length; i++)
            {
                var d = RoundPart("Dot", nearUi, new Color(0, 0, 0, 0.45f), 20, Vector2.zero); RoundPart("In", d.transform, Color.white, 11, Vector2.zero);
                nearDots[i] = d; d.gameObject.SetActive(false);
            }
            var tag = Ui.Panel("Tag", nearUi, new Color(0.07f, 0.09f, 0.15f, 0.78f), false, 2f); tag.raycastTarget = false; nearTag = tag.rectTransform;
            nearTag.anchorMin = nearTag.anchorMax = new Vector2(0.5f, 0.5f); nearTag.pivot = new Vector2(0.5f, 0);
            nearText = Ui.Label("Name", tag.transform, "", 21, Color.white, true); nearText.raycastTarget = false; Ui.Stretch(nearText.rectTransform);
            nearTag.gameObject.SetActive(false);
            Show(mainImg, false); Show(homeImg, false); Show(gunImg, false);
        }

        /// The finger that opened a dial by holding a button can slide straight onto a wedge.
        void SlideOnDial(Image from) { if (Hud.Dial != null && !Hud.Dial.Closing) Hud.Dial.TakeOver(from.GetComponent<HudPress>().Finger); }

        void HoldMain()
        {
            if (offer == null) return;
            (offer.Hold ?? offer.Tap)?.Invoke();
            SlideOnDial(mainImg);
        }

        // ---------- Every frame ----------

        void ControlsTick()
        {
            float dt = Time.unscaledDeltaTime;
            bool feet = OnFeet && !flyRide;
            // Both hands on the grips: no weapon out while you ride, so the big button is always Hop off.
            if (gunOut && (You.Bike != null || OnTug)) gunOut = firing = false;
            CornerTick(feet); ToastSpot(feet);
            RunTick(feet, dt);

            bool big = feet && !Hud.Busy && !gunOut && !garageRide && !dying && !Hud.StickAway && grab == null && !OnLadder;
            LetGoTick(feet, dt);
            if (big)
            {
                reachScan -= dt; offerScan -= dt;
                if (reachScan <= 0)
                {
                    reachScan = 0.2f;
                    var was = reachNow;
                    LookAround();
                    if (reachNow != was) offerScan = 0;
                }
                string busy = You.Current == null ? null : You.Current.Act.Name;
                string key = (busy ?? "") + (reachNow == null ? 0 : reachNow.GetInstanceID()) + Hud.OnBike + crouched + (takeFoe != null ? (int)takeKind : -1) + You.Sitting + You.Lying;
                if (offer == null || offerScan <= 0 || offer.Key != key) { offerScan = 1; offer = WhatNow(); offer.Key = key; }
                DrawMain();
            }
            else { reachNow = null; reach.Clear(); offer = null; }
            bool letGo = feet && LettingGo; if (letGo) { offer = letGoAct; DrawMain(); }
            bool cabin = InCabin && !Hud.Busy; if (cabin) { offerScan -= dt; if (offer == null || offerScan <= 0) { offerScan = 0.12f; offer = CabinAct(); } DrawMain(); }
            Show(mainImg, letGo || cabin || big && !fistsOn && !BigTaken);
            StopTick(feet, dt);
            NearTick(big && !fistsOn && !BigTaken && You.Current == null && !Hud.OnBike);

            bool armed = combatUi.gameObject.activeSelf && !gunOut && !fistsOn && !lakeNoGun;
            Show(gunImg, armed);
            if (armed)
            {
                int g = GunNow, face = g >= 0 ? g : Save.knife >= 0 ? -100 - Save.knife : -1;
                if (face != gunShown)
                {
                    gunShown = face;
                    var art = g >= 0 ? GunArt.Shape(Arms.Guns[g].Key) : Save.knife >= 0 ? GunArt.Shape(Knives.All[Save.knife].Key) : null;
                    gunIcon.sprite = art != null ? art : Icons.Get("crosshair");
                    gunIcon.rectTransform.sizeDelta = art != null ? new Vector2(96, 62) : new Vector2(60, 60);
                    gunIcon.color = face == -1 ? new Color(1, 1, 1, 0.4f) : Color.white;
                    gunImg.transform.Find("Caption").GetComponent<Text>().text = g < 0 && Save.knife >= 0 ? "Knife" : "Gun";
                }
            }
            Show(homeImg, big && !fistsOn && !combatUi.gameObject.activeSelf && AtYourPlace);
        }

        float stopPush;
        /// Busy with something while the big button is hidden or taken: pushing the stick stops it, so you're never stuck.
        void StopTick(bool feet, float dt)
        {
            bool stuck = feet && You.Current != null && !Hud.Busy && !mainImg.gameObject.activeSelf && You.Current.Step == Sim.Job.Phase.Do;
            stopPush = stuck && Hud.Stick.Value.magnitude > 0.4f ? stopPush + dt : 0;
            if (stopPush > 0.3f) { stopPush = 0; You.CancelAll(); }
        }

        /// Messages come up at the very top, out of the view, unless something already stands there.
        void ToastSpot(bool feet)
        {
            if (InCar) return;
            bool Up(Component c) => c != null && c.gameObject.activeInHierarchy;
            Hud.ToastTop = Up(objChip) ? 252 : !feet && !Sniping || Up(rangeText) ? 160 : Up(raidTimer) || Up(statusCard) ? 112 : 18;
        }

        /// The map in the corner (with your health around it), on foot and in the car.
        void CornerTick(bool feet)
        {
            bool drive = InCar && Dash.Showing && !Dash.Racing;
            Dash.ShowMap((feet || drive) && worldUi == null && !InMine && !OnConvoy);
            if (!feet && !drive) return;
            if (feet) Dash.MapAt(MapMe, Rig.Yaw, You.transform.eulerAngles.y, 1.5f);
            Dash.Health(Save.hp / 100f, Save.armorKind > 0 ? Save.armor / Arms.Armor[Save.armorKind].max : 0);
        }

        /// Hold the stick all the way and you run, indoors too. While you aim it takes a slide past the rim, out of doors.
        void RunTick(bool feet, float dt)
        {
            bool rim = feet && !crouched && !garageRide && (Aiming ? Hud.Stick.Rim && !Inside : Hud.Stick.AllTheWay);
            rimFor = rim ? rimFor + dt : 0;
            bool run = Hud.Stick.Locked || rimFor > 0.15f;
            Hud.Stick.Running = run;
            if (run == ranByStick) return;
            ranByStick = run; You.Run = run;
        }

        // ---------- What's in reach ----------

        void LookAround()
        {
            reach.Clear(); reachSeen.Clear();
            if (You.Current != null || Hud.OnBike) { reachNow = null; return; }
            var me = You.transform.position + Vector3.up * ParkingGarage.FootY;
            var look = Quaternion.Euler(0, Rig.Eyes ? Rig.Yaw : You.transform.eulerAngles.y, 0) * Vector3.forward;
            int n = Physics.OverlapCapsuleNonAlloc(me + Vector3.up * 0.3f, me + Vector3.up * 1.9f, ReachFar, reachHits, ~0, QueryTriggerInteraction.Collide);
            for (int i = 0; i < n; i++)
            {
                var t = reachHits[i].GetComponentInParent<Thing>();
                if (t == null || t == phone || !reachSeen.Add(t) || !InMyReach(t)) continue;
                var box = reachHits[i].bounds; var close = box.ClosestPoint(me + Vector3.up);
                if (BehindWall(t, close)) continue;
                var to = Flat(close - me); float d = to.magnitude;
                var mid = Flat(box.center - me);
                float off = mid.magnitude < 0.3f ? 0 : Vector3.Angle(look, mid);
                // A long counter counts wherever you walk up to it, not only at its middle.
                var ahead = Flat(box.ClosestPoint(me + Vector3.up + look * (d + 0.6f)) - me); if (ahead.magnitude > 0.3f) off = Mathf.Min(off, Vector3.Angle(look, ahead));
                if (off > 80 && d > 0.7f) continue;
                float score = d + off / 55;
                // Its spot is round a corner, or in the next room.
                if (!t.Dynamic && !You.SeesSpot(t.Stand)) score += WallTo(t.Stand) ? 1.3f : 0.4f;
                if (t == reachNow) score -= 0.35f;       // no flickering between two things side by side
                if (score > 3.1f) continue;
                if (t == Mochi.Spot) score += 2;         // follows you about and stands in the way: whatever you walked up to comes first
                reach.Add(new Reachable { T = t, At = new Vector3(box.center.x, Mathf.Clamp(box.max.y, me.y + 0.7f, me.y + 2.0f), box.center.z), Score = score });
            }
            reach.Sort((a, b) => a.Score.CompareTo(b.Score));
            reachNow = reach.Count > 0 ? reach[0].T : null;
        }

        /// The same rules as tapping something: not through walls, floors or the ground.
        bool InMyReach(Thing t)
        {
            if (!t.gameObject.activeInHierarchy || t.Menu == null && !t.Acts.Exists(a => !a.Hidden)) return false;
            return CanTouch(t);
        }

        bool CanTouch(Thing t)
        {
            // Your cars on another level of a parking garage: go up (or down) there first.
            if (t.Id != "garagelift" && ParkingGarage.At(t.transform.position) != null && Mathf.Abs(t.transform.position.y - ParkingGarage.FootY) > 2) return false;
            if (!Vessel.Reaches(t)) return false;            // on another deck, or up there while you're on the quay
            if (AirHouse.At(t.transform.position) != null && Mathf.Abs(t.Stand.y - ParkingGarage.FootY) > 2) return false;      // on another floor of the terminal or the tower
            if (!SameSideOfGround(t)) return false;      // on the other side of the ground
            if (Rooftops.On != null && Mathf.Abs(t.transform.position.y - Rooftops.On.Y) > 3) return false;      // down in the street
            if (Hall.In != null && Mathf.Abs(t.Stand.y - Hall.FootY) > 2) return false;      // on the other floor
            // Indoors, things on the other side of a wall (the next room over) can't be used from here.
            return !Inside || t.Dynamic || You.Grid.InBounds(HouseGrid.ToCell(t.Stand));
        }

        // ---------- What the big button does ----------

        MainAct WhatNow()
        {
            if (Hud.OnBike) return new MainAct { Say = "Hop off", Icon = "bicycle", Tap = Hud.HopOff };
            if (You.Current != null)
            {
                bool down = You.Sitting || You.Lying;
                return new MainAct { Say = down ? "Get up" : "Stop", Icon = "stop", Tap = () => You.Cancel(0) };
            }
            if (You.Sitting || You.Lying) return new MainAct { Say = "Get up", Icon = "stop", Tap = () => You.CancelAll() };
            if (crouched && takeFoe != null)
            {
                bool choke = Save.knife < 0 || takeKind == KnifeHands.Move.Choke;
                if (!choke || takeKind != KnifeHands.Move.Down) return new MainAct { Say = choke ? "Choke" : "Take down", Icon = choke ? "line:choke" : "line:knife", Tap = QuietTakedown };
            }
            var t = reachNow;
            if (t == null) return new MainAct { Say = "", Icon = null, Off = true };

            var at = Center2(); Action all = () => OpenThingMenu(t, at);
            if (t.Menu != null)
            {
                var someone = TownieOf(t);
                if (someone != null)
                {
                    string first = someone.B.met ? "Chat" : "Say hi";
                    return new MainAct { Say = first, Icon = someone.B.met ? "speech-balloon" : "waving-hand", Hold = all, Tap = () => { var c = t.Menu().Find(x => x.Enabled); if (c != null) c.Pick?.Invoke(); else all(); } };
                }
                return new MainAct { Say = Short(t.Title), Icon = ActIcons.Name(t.Title) ?? "speech-balloon", Tap = all, Hold = all };
            }
            // Doors and your own cars first: walk in, get in.
            var go = t.Acts.Find(x => IsPrimary(x) && x.Name != "Take a tour" && DoorBlock(t, x) == null);
            if (go != null) return new MainAct { Say = go.Door && !go.Name.StartsWith("Drive") ? GoingOut(go.Name) ? "Go out" : "Go in" : GoingIn(go.Name) ? "Go in" : Short(go.Name), Icon = go.Door || GoingIn(go.Name) ? "door" : ActIcons.Name(go.Name) ?? "door", Tap = () => { if (!TryPrimary(t)) all(); }, Hold = all };
            int shown = t.Acts.FindAll(a => !a.Hidden).Count;
            var act = t.Acts.Find(a => !a.Hidden && DoorBlock(t, a) == null);
            // Nothing works right now (the dial says why), or it costs real money: look first.
            if (act == null || CostOf(act) > 30) return new MainAct { Say = Short(t.Title), Icon = ActIcons.Name(t.Title) ?? ActIcons.Name(t.Acts.Find(a => !a.Hidden)?.Name), Tap = all, Hold = all };
            return new MainAct
            {
                Say = Short(act.Name) + (CostOf(act) > 0 ? "  $" + CostOf(act) : ""), Icon = ActIcons.Name(act.Name) ?? ActIcons.Name(t.Title),
                Tap = () => { if (DoorBlock(t, act) != null) { all(); return; } You.Use(t, act); if (Speed == 0) SetSpeed(1); }, Hold = shown > 1 ? all : null,
            };
        }

        static Vector2 Center2() => new Vector2(Screen.width / 2f, Screen.height / 2f);
        static bool GoingIn(string name) => name.StartsWith("Go in") || name.StartsWith("Walk in") || name.StartsWith("Enter");
        static bool GoingOut(string name) => name.StartsWith("Go out") || name.StartsWith("Leave") || name.StartsWith("Go back");
        /// Before the dot: "Marlow  ·  Friend" is just Marlow.
        static string Short(string s)
        {
            if (string.IsNullOrEmpty(s)) return "Use";
            int cut = s.IndexOf(" · ", StringComparison.Ordinal); if (cut > 0) s = s.Substring(0, cut);
            cut = s.IndexOf(" (", StringComparison.Ordinal); if (cut > 0) s = s.Substring(0, cut);
            return s.Trim();
        }

        void DrawMain()
        {
            string look = offer.Say + "|" + offer.Icon + "|" + offer.Off;
            if (look == offerShown) return;
            offerShown = look;
            mainText.text = offer.Say;
            bool stop = offer.Icon == "stop";
            Sprite pic = offer.Off ? Icons.Get("up") : stop ? Icons.Get("close") : offer.Icon != null && offer.Icon.StartsWith("line:") ? Icons.Get(offer.Icon.Substring(5)) : ActIcons.Art(offer.Icon) ?? Icons.Get("check");
            mainPic.sprite = pic; mainPic.enabled = !offer.Off;
            mainImg.color = offer.Off ? MainIdle : stop ? MainStop : MainOn;
            var ink = offer.Off || stop ? Color.white : Hud.Ink; mainText.color = ink;
            // Line drawings take the ink color; the full-color pictures keep their own.
            mainPic.color = stop ? Color.white : pic != null && ActIcons.Art(offer.Icon) == pic ? Color.white : ink;
        }

        /// Quietly, from behind, while you're sneaking. The knife comes out by itself if you have one.
        void QuietTakedown()
        {
            if (takeFoe == null) return;
            if (Save.knife >= 0 && takeKind != KnifeHands.Move.Choke) { gunOut = knifeOut = true; lastShotAt = Time.time; PressKnife(); }
            else PressChoke();
        }

        // ---------- Names over things ----------

        void NearTick(bool on)
        {
            bool tag = false; int dots = 0;
            if (on)
                for (int i = 0; i < reach.Count; i++)
                {
                    var r = reach[i]; if (r.T == null) continue;
                    bool person = r.T.Menu != null && TownieOf(r.T) != null;
                    var at = r.T.Dynamic ? r.T.transform.position + Vector3.up * 1.2f : r.At;
                    var p = Rig.Cam.WorldToScreenPoint(at + Vector3.up * 0.12f);
                    if (p.z < 0.2f || !RectTransformUtility.ScreenPointToLocalPointInRectangle(nearUi, p, null, out var local)) continue;
                    if (r.T == reachNow)
                    {
                        if (person) continue;       // their own name plate says it
                        string name = Short(r.T.Title); if (string.IsNullOrEmpty(r.T.Title)) continue;
                        if (nearText.text != name) { nearText.text = name; nearTag.sizeDelta = new Vector2(Mathf.Ceil(nearText.preferredWidth) + 32, 36); }
                        local.y = Mathf.Min(local.y, nearUi.rect.height / 2 - 150);
                        tag = true; if ((nearTag.anchoredPosition - local).sqrMagnitude > 0.5f) nearTag.anchoredPosition = local;
                    }
                    else if (!person && dots < nearDots.Length)
                    {
                        var d = nearDots[dots++]; Show(d, true); if ((d.rectTransform.anchoredPosition - local).sqrMagnitude > 0.5f) d.rectTransform.anchoredPosition = local;
                    }
                }
            for (int i = dots; i < nearDots.Length; i++) Show(nearDots[i], false);
            if (nearTag.gameObject.activeSelf != tag) nearTag.gameObject.SetActive(tag);
        }

        // ---------- Sneaking ----------

        /// Holding Jump: down into a crouch, and from there the quiet things you can do.
        void HoldJump()
        {
            if (OnLadder) { Jump(); return; }      // lets go of it
            if (!CanJump) return;
            if (CanSlide) { Slide(); return; }
            if (!crouched)
            {
                if (!CanSneak || Leaping) return;
                Hud.Stick.Unlock(); You.Run = ranByStick = false;
                crouched = true; Sfx("footstep_grass_000", 0.3f);
                if (Save.First("sneaking")) Toast("Sneaking. Tap to stand up, hold for a whistle or a bottle to throw.");
                return;
            }
            SneakDial(jumpImg);
        }

        /// The quiet things you can do while you're down.
        void SneakDial(Image from)
        {
            Hud.OpenDial("Sneaking", new List<RadialDial.Item>
            {
                new RadialDial.Item { Label = "Whistle", Sub = "They come and look", Art = Icons.Get("whistle"), Enabled = Time.time >= whistleReady, Pick = PressWhistle },
                new RadialDial.Item { Label = "Throw a bottle", Sub = "The noise draws them away from you", Art = Icons.Get("bottle"), Enabled = Time.time >= bottleReady, Pick = PressBottle },
                new RadialDial.Item { Label = "Stand up", Sub = "Back on your feet", Icon = "man-standing", Pick = () => crouched = false },
            });
            SlideOnDial(from);
        }

        /// The same with a weapon out: Crouch sits on Jump's spot.
        void HoldCrouch()
        {
            if (HandsBusy || Leaping || rollLeft > 0 || vaultAt >= 0) return;
            if (!crouched && !inCover) crouched = true;
            SneakDial(crouchImg);
        }

        /// How aiming works for you.
        void AimDial()
        {
            var items = new List<RadialDial.Item>(); string[] names = { "No help", "Light help", "Strong help" }, subs = { "Every shot is yours", "Shots lean a little toward them", "The aim sticks to whoever you're on" };
            for (int i = 2; i >= 0; i--) { int k = i; items.Add(new RadialDial.Item { Label = names[i], Sub = subs[i], Art = Icons.Get("aimhelp"), Current = AimHelp == i, Pick = () => { while (AimHelp != k) NextAimHelp(); } }); }
            items.Add(new RadialDial.Item { Label = "Slow motion", Sub = SlowEnds ? "On: the last one falls slowly" : "Off", Art = Icons.Get("slowfall"), Current = SlowEnds, Pick = NextSlowEnds });
            Hud.OpenDial("Aiming", items);
        }

        /// Holding the horn: everything else the car can do.
        void CarDial()
        {
            if (!InCar || MyCar == null) return;
            var items = new List<RadialDial.Item>
            {
                new RadialDial.Item { Label = "Lights", Sub = Dash.LightsOn ? "On" : "Off", Art = Icons.Get("lights"), Current = Dash.LightsOn, Pick = Dash.ToggleLights },
                new RadialDial.Item { Label = "Steering", Sub = "Calm or quick, as you like it", Art = Icons.Get("wheel"), Pick = OpenSteer },
                new RadialDial.Item { Label = "Handling", Sub = HelpNames[Car.Help], Art = Icons.Get("handling"), Pick = HandlingDial },
                new RadialDial.Item { Label = "Map", Sub = "Pick where to go", Icon = "world-map", Pick = () => OpenMap() },
                new RadialDial.Item { Label = "My Places", Sub = "Everything you own, and the way there", Icon = "key", Pick = OpenMyPlaces },
            };
            if (!MyCar.Spec.Bike && !boating && !StripOn && !SlideOn && !GpOn && WindowGun() >= 0) items.Add(new RadialDial.Item { Label = windowOut ? "Back inside" : "Out the window", Sub = windowOut ? "Gun away" : "Lean out with your gun", Art = Icons.Get("crosshair"), Current = windowOut, Pick = () => { if (windowOut) WindowIn(); else WindowLean(); } });
            items.Add(new RadialDial.Item { Label = "Get out", Sub = "Park it here", Art = Icons.Get("door"), Pick = ExitCar });
            Hud.OpenDial("Your ride", items); if (Hud.Dial != null && !Hud.Dial.Closing) Hud.Dial.TakeOver(Dash.HornFinger);
        }

        void TapJump() { if (Sliding) slideLeft = 0; if (crouched) { crouched = false; return; } Jump(); }

        // ---------- The dials ----------

        /// Holding the phone: straight to the things you open most.
        void QuickDial()
        {
            int need = EmpireBadge();
            var items = new List<RadialDial.Item>
            {
                new RadialDial.Item { Label = "My Places", Sub = "Everything you own, and the way there", Icon = "key", Pick = OpenMyPlaces },
                new RadialDial.Item { Label = need > 0 ? "Needs you" : "Businesses", Sub = need == 0 ? "All running fine" : need == 1 ? "One decision is waiting" : need + " decisions are waiting", Tag = need > 0 ? need.ToString() : null, Icon = need > 0 ? "bell" : "chart-increasing", Tint = need > 0 ? Hud.Coral : (Color?)null, Pick = () => OpenBusinesses() },
            };
            if (Save.dealOn)
            {
                items.Add(new RadialDial.Item { Label = "Runners", Sub = "Who's out selling, city by city", Icon = "man-running", Pick = () => OpenRunners() });
                items.Add(new RadialDial.Item { Label = "Crew", Sub = "Your people and what they're on", Icon = "busts-in-silhouette", Pick = OpenCrewApp });
                items.Add(new RadialDial.Item { Label = "Kingpin", Sub = "The big picture", Icon = "crown", Pick = OpenKingpin });
                items.Add(new RadialDial.Item { Label = "Stash", Sub = "Stock, prices and heat", Icon = "herb", Pick = OpenStreetApp });
            }
            else
            {
                items.Add(new RadialDial.Item { Label = "Map", Sub = "The whole world", Icon = "world-map", Pick = () => OpenMap() });
                items.Add(new RadialDial.Item { Label = "Work", Sub = "Jobs and gigs", Icon = "briefcase", Pick = OpenWorkApp });
                items.Add(new RadialDial.Item { Label = "Money", Sub = "Bills, loans and savings", Icon = "money-bag", Pick = OpenMoneyApp });
            }
            if (MineOpen && !Deployed && !InMine) items.Add(new RadialDial.Item { Label = Pit.next < 1 ? "A job in Varos" : "The salt mine", Sub = Pit.next < 1 ? "A mine wants an engineer. The convoy leaves tonight" : "Back down to level nine", Icon = "hammer", Pick = GoToMine });
            if (!Deployed) items.Add(new RadialDial.Item { Label = "Harrow Group", Sub = "A contract overseas", Icon = "shield", Pick = OpenHarrow });
            if (SuitCallable) items.Add(new RadialDial.Item { Label = "The suit", Sub = WingsOpen && Save.suits.next <= WingLast ? "Ines has something for you" : "Have it fly to you", Icon = "shield", Pick = SuitDial });
            items.Add(new RadialDial.Item { Label = "My cars", Sub = "Have one brought to you", Icon = "automobile", Pick = OpenRidesApp });
            items.Add(new RadialDial.Item { Label = "Call", Sub = "Friends and family", Icon = "telephone-receiver", Pick = OpenPeople });
            Hud.OpenDial("Phone", items);
            Hud.SlideFromPhone();
        }

        void TimeDial()
        {
            string[] names = { "Pause", "Normal", "Fast", "Fastest" }, subs = { "Everything stands still", "A minute takes its time", "The day moves along", "Hours fly by" };
            var items = new List<RadialDial.Item>();
            for (int i = 0; i < 4; i++) { int k = i; items.Add(new RadialDial.Item { Label = names[i], Sub = subs[i], Art = Icons.Get(i == 0 ? "pause" : "play" + i), Current = Speed == i, Pick = () => Hud.PickSpeed(k) }); }
            Hud.OpenDial(DayName(Save.day) + ", day " + Save.day, items);
        }

        bool AtYourPlace => ShopIn == null && !AtWork && Home.IsInside(You.transform.position) || ShopIn != null && ShopIn == homeRoom || InVilla;

        void HomeDial()
        {
            var items = new List<RadialDial.Item>
            {
                new RadialDial.Item { Label = "Rooms", Sub = "Build new rooms onto the house", Icon = "building-construction", Pick = OpenUpgrades },
                new RadialDial.Item { Label = "Garage & vault", Sub = "Garage, vault, bookcase and tunnel", Icon = "elevator", Pick = () => OpenHomeUps() },
                new RadialDial.Item { Label = "Clothes", Sub = "Change what you're wearing", Icon = "t-shirt", Pick = OpenWardrobe },
                new RadialDial.Item { Label = "Bigger house", Sub = "Homes for sale", Icon = "house-with-garden", Pick = OpenRealty },
            };
            if (Save.dealOn) items.Add(new RadialDial.Item { Label = "Secret room", Sub = "What's behind the bookcase", Icon = "locked", Pick = OpenSecretRoomShop });
            Hud.OpenDial("Home", items);
        }
    }
}

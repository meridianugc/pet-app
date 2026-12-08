using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace PocketPet
{
    /// Starts the game: builds the house, the pet, the camera, the lights and the HUD,
    /// then turns taps into orders. Tap the floor to walk there, tap furniture for a
    /// ring of things to do, tap the pet to show it some love.
    public class Game : MonoBehaviour
    {
        House house;
        Pet pet;
        CameraRig rig;
        GameHud hud;
        Outdoors world;
        BuildMode build;
        DayCycle day;
        Garden garden;
        Shopping shopping;
        Social social;
        Family family;
        Builders builders;
        Themes themes;
        Reminders reminders;
        GiftBox gift;
        Notes.Note waitingNote;
        float noteClock;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (FindFirstObjectByType<Game>() != null) return;
            var go = new GameObject("PocketPetWorld");
            go.AddComponent<NativeBridge>();
            go.AddComponent<Game>();
        }

        void Awake()
        {
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            Input.multiTouchEnabled = true;
            Screen.autorotateToPortrait = false;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;
            Screen.orientation = ScreenOrientation.AutoRotation;
            Screen.sleepTimeout = SleepTimeout.SystemSetting;

            house = House.Build(transform);
            world = Outdoors.Build(transform, house);
            GrassField.Build(transform, house, world.NoGrass);
            rig = CameraRig.Build(transform, house.Center + new Vector3(-0.5f, 0, -0.5f));
            rig.Bounds = new Rect(-10, -20, 58, 38);
            house.SetCamera(rig.Cam);
            Lighting.Build(transform, rig.Cam);
            day = DayCycle.Build(transform, rig.Cam, house);
            bool shooting = File.Exists(Path.Combine(Application.persistentDataPath, "shots.flag"));
            pet = Pet.Spawn(transform, house, new Vector3(4.5f, 0, 3.5f));
            hud = GameHud.Build(transform, pet, rig.Cam);
            hud.World = world;
            hud.FollowPressed += () => { rig.FollowTarget = pet.transform; rig.Distance = 8; };
            build = BuildMode.Build(transform, house, pet, rig, hud);
            build.Toast += hud.ShowToast;
            hud.BuildPressed += () => build.SetActive(true);
            hud.GoPressed += Go;
            hud.WalkToggled += on =>
            {
                pet.Driving = on;
                pet.Drive(Vector3.zero);
                rig.Walker = pet;
                rig.Mode = on ? CameraRig.View.Behind : CameraRig.View.Overview;
                rig.IgnoreFinger = -99;
                house.WalkTarget = on ? pet.transform : null;
                house.WalkEyes = false;
                SetPetVisible(true);
                hud.SetViewLabel(false);
                if (on) { rig.Yaw = pet.transform.eulerAngles.y; rig.LookPitch = 14; }
                else { rig.FollowTarget = pet.transform; rig.Distance = 9; rig.Pitch = 55; hud.SetUse(null); }
            };
            hud.ViewToggled += () =>
            {
                bool eyes = rig.Mode != CameraRig.View.Eyes;
                rig.Mode = eyes ? CameraRig.View.Eyes : CameraRig.View.Behind;
                rig.LookPitch = eyes ? 4 : 14;
                house.WalkEyes = eyes;
                SetPetVisible(!eyes);
                hud.SetViewLabel(eyes);
            };
            hud.RunToggled += on => pet.Sprint = on;
            hud.UsePressed += () => { if (nearby != null) ShowItemRing(nearby); };
            pet.Finished += a => pet.Body.Bounce();
            pet.LeveledUp += (level, newStage) =>
            {
                if (newStage) hud.ShowToast(pet.Name + " grew into a " + Progress.StageName(pet.Stage).ToLowerInvariant() + "!");
                else hud.ShowToast("Level " + level + "!  +15 bricks");
            };
            day.Remark += line => hud.Say(Voice.Speak(pet.Stage, line));
            hud.LetterPressed += OpenLetter;
            pet.LeveledUp += (level, _) =>
            {
                foreach (var o in Wardrobe.All) if (o.Level == level) hud.ShowToast("New outfit unlocked: " + o.Name + "!");
            };
            day.MayAskLocation = () => !shooting && pet.Progress.named && hud.IsCalm;
            gift = GiftBox.Spawn(house, pet);
            garden = Garden.Build(transform, house, pet);
            shopping = Shopping.Build(transform, pet, hud, house);
            social = Social.Build(transform, pet, hud, house, day);
            family = Family.Build(transform, pet, hud, house, world.Adoption);
            builders = Builders.Build(transform, pet, hud, house);
            themes = Themes.Build(transform, pet, hud, day, null);
            reminders = Reminders.Build(transform, pet);
            Surfaces.Build(transform, pet, house, world);
            Juice.Build(transform, pet, hud, social);
            work = Work.Build(transform, pet, hud, PayShift);
            folks = Townsfolk.Build(transform, pet, hud, house, shopping, day);
            Unlocks.Build(transform, pet, hud, world);
            Cozy.Build(transform, pet, hud, house, social, day);
            world.Places.Add(new Outdoors.Place { Name = "Town event", Point = social.Stage.UsePoint, Spot = social.Stage });
            Goals.Refresh(pet.Progress);
            pet.Did += what =>
            {
                CountWeekly(what);
                if (house.IsInside(pet.transform.position) && what != "hug") CountWeekly("care");
                var granted = Goals.Progress(pet.Progress, what);
                if (granted == null) return;
                pet.AddBricks(25);
                pet.Grow(10);
                hud.ShowToast("Wish come true! " + granted.Text.Replace("Wants", pet.Name + " wanted") + ".  +25 bricks");
                Juice.Burst(pet.transform.position + Vector3.up * 0.8f, Shapes.Hex("#B98CFF"));
                Juice.Play("wish");
                CountWeekly("wish");
                Goals.Refresh(pet.Progress);
                if (pet.Progress.wishes.Count == 0)
                {
                    int reward = Daily.FinishDay(pet.Progress);
                    if (reward > 0)
                    {
                        pet.AddBricks(reward);
                        int streak = pet.Progress.streak;
                        hud.ShowToast("All " + Daily.PerDay + " wishes done today! Streak: " + streak + (streak == 1 ? " day" : " days") + ".  +" + reward + " bricks" + (streak % 7 == 0 ? "  (a whole week!)" : ""));
                        pet.First("streak-" + streak, streak == 1 ? "Made every wish come true in one day" : streak + "-day wish streak");
                        Juice.Burst(pet.transform.position + Vector3.up, Shapes.Hex("#FFD45C"), 40);
                        Juice.Play("fanfare");
                    }
                }
                pet.Save();
                CheckDreams();
            };
            pet.FinishedAt += (item, action) =>
            {
                if (work.Finish(item, action)) return;
                if (folks.Finish(item, action)) return;
                if (shopping.Finish(item, action)) return;
                if (social.Finish(item, action, OpenEvent)) return;
                if (family.Finish(item, action)) return;
                if (builders.Finish(item, action)) return;
                if (item != null && Careers.IsJoin(action))
                {
                    var job = Careers.Join(pet.Progress, item.Title);
                    pet.First("job", "Got a first job: " + job.Titles[0].ToLowerInvariant() + " at the " + job.Place.ToLowerInvariant());
                    hud.ShowToast(pet.Name + " is now a " + job.Titles[0] + "! Tap the " + job.Place.ToLowerInvariant() + " to work a shift.");
                    pet.Save();
                    return;
                }
                if (item != null && Careers.IsShift(action)) { OpenShift(); return; }
                if (item != null)
                {
                    var note = garden.Finish(item, action);
                    if (note != null) hud.ShowToast(note);
                }
                bool outdoors = item != null && !house.IsInside(item.UsePoint);
                var found = Goals.TryFind(pet.Progress, Goals.SetFor(action.Label, outdoors));
                if (found != null)
                {
                    hud.ShowToast("Found a treasure: " + found.Name + "!" + (found.Rarity == 3 ? " It's super rare!" : ""));
                    pet.First("treasure", "First treasure found: " + found.Name.ToLowerInvariant());
                    var granted = Goals.Progress(pet.Progress, "find");
                    if (granted != null) { pet.AddBricks(25); hud.ShowToast("Wish come true!  +25 bricks"); Goals.Refresh(pet.Progress); }
                }
                CheckDreams();
            };
            pet.FirstReached += text => hud.ShowToast(text.Contains("personality") || text.Contains("becoming") ? text : "First! " + text);
            pet.SkillUp += (skill, level) => hud.ShowToast(Personality.Name(skill) + " skill is now level " + level + "!");
            NativeBridge.Send("ready", "{}");

            StartCoroutine(Hello());
            if (File.Exists(Path.Combine(Application.persistentDataPath, "shots.flag"))) StartCoroutine(Shots());
        }

        IEnumerator Hello()
        {
            yield return new WaitForSeconds(1.2f);
            bool shooting = File.Exists(Path.Combine(Application.persistentDataPath, "shots.flag"));
            if (!themes.Chosen && !shooting)
            {
                themes.ShowPicker(true, () => { if (!pet.Progress.named) hud.AskName(true); });
                yield break;
            }
            if (!pet.Progress.named && !shooting)
            {
                hud.AskName(true);
                yield break;
            }
            if (!shooting && pet.Progress.firsts.Count >= 3) reminders.AskOnce();
            string hello = DayCycle.IsNight ? "Hi! It's getting late..." : DateTime.Now.Hour < 11 ? "Good morning!" : "Hi! Welcome home!";
            hud.Say(Voice.Speak(pet.Stage, hello));
            if (gift != null)
            {
                yield return new WaitForSeconds(4f);
                hud.Say(Voice.Speak(pet.Stage, "Ooh, there's a present! Tap it!"));
            }
        }

        void CountWeekly(string what)
        {
            var goal = Daily.Count(pet.Progress, what);
            if (goal == null) return;
            pet.AddBricks(goal.Reward);
            var treasure = Goals.Treasures[UnityEngine.Random.Range(0, Goals.Treasures.Count)];
            if (!pet.Progress.collection.Contains(treasure.Id)) pet.Progress.collection.Add(treasure.Id);
            hud.ShowToast("Weekly goal done: " + goal.Text.ToLowerInvariant() + "!  +" + goal.Reward + " bricks and a " + treasure.Name.ToLowerInvariant());
            pet.First("weekly-" + pet.Progress.weekId, "Finished a weekly goal");
            Juice.Burst(pet.transform.position + Vector3.up, Shapes.Hex("#7ED07A"), 40);
            Juice.Play("fanfare");
            pet.Save();
        }

        void CheckDreams()
        {
            foreach (var d in Goals.Dreams)
            {
                if (pet.Progress.dreamsDone.Contains(d.Id) || d.Value(pet) < d.Target) continue;
                pet.Progress.dreamsDone.Add(d.Id);
                pet.AddBricks(d.Reward);
                hud.ShowToast("A dream came true: " + d.Text.ToLowerInvariant() + "!  +" + d.Reward + " bricks");
                pet.First("dream-" + d.Id, "Dream come true: " + d.Text.ToLowerInvariant());
            }
        }

        void OpenLetter()
        {
            if (waitingNote == null) return;
            pet.Progress.notesRead.Add(waitingNote.Id);
            pet.First("note", "First secret note");
            pet.Save();
            hud.ShowLetter(waitingNote.Text);
            waitingNote = null;
            hud.SetLetterWaiting(false);
        }

        void Update()
        {
            if (hud.Walking) UpdateWalking();
            noteClock -= Time.deltaTime;
            if (noteClock <= 0)
            {
                noteClock = 30f;
                var next = Notes.NextUnread(pet.Progress);
                if (next != null && waitingNote == null)
                {
                    waitingNote = next;
                    hud.SetLetterWaiting(true);
                    hud.Say(Voice.Speak(pet.Stage, "I have a letter for you!"));
                }
            }

            bool began = Input.touchCount == 1 ? Input.GetTouch(0).phase == TouchPhase.Began : Input.GetMouseButtonDown(0);
            Vector2 point = Input.touchCount > 0 ? Input.GetTouch(0).position : (Vector2)Input.mousePosition;
            bool overUi = hud.IsOverUi(point);
            rig.HandleGestures(overUi && began);

            bool ended = Input.touchCount == 1 ? Input.GetTouch(0).phase == TouchPhase.Ended : Input.GetMouseButtonUp(0);
            if (!ended || rig.Dragged || overUi || !rig.IsTap(point)) return;
            if (hud.RingOpen) { hud.CloseRing(); return; }
            if (build.Active)
            {
                if (Physics.Raycast(rig.Cam.ScreenPointToRay(point), out var hit, 300f)) build.Tap(hit);
                return;
            }
            Tap(point);
        }

        /// Sends the pet somewhere from the map, with the camera tagging along.
        void Go(Outdoors.Place place)
        {
            rig.FollowTarget = pet.transform;
            rig.Distance = 11;
            if (place.Spot == null)
            {
                pet.WalkTo(place.Point);
                hud.Say(Voice.Speak(pet.Stage, "Going home!"));
                return;
            }
            if (!Unlocks.Open(place.Name, pet.Progress)) { hud.ShowToast("The " + place.Name.ToLowerInvariant() + " opens at level " + Unlocks.LevelFor(place.Name) + "."); return; }
            pet.WalkTo(place.Point);
            hud.Say(Voice.Speak(pet.Stage, "Let's go to the " + place.Name.ToLowerInvariant() + "!"));
        }

        List<(string, Color, System.Action)> PetOptions()
        {
            if (pet.Stage == LifeStage.Baby)
                return new List<(string, Color, System.Action)>
                {
                    ("Bottle", Needs.Tint(NeedKind.Hunger), () => pet.Affection("Bottle")),
                    ("Burp", Needs.Tint(NeedKind.Comfort), () => pet.Affection("Burp")),
                    ("Rock", Needs.Tint(NeedKind.Energy), () => pet.Affection("Rock")),
                    ("Peekaboo", Needs.Tint(NeedKind.Fun), () => pet.Affection("Peekaboo")),
                    ("Hug", Needs.Tint(NeedKind.Social), () => pet.Affection("Hug")),
                };
            var list = new List<(string, Color, System.Action)>
            {
                ("Pet", Needs.Tint(NeedKind.Social), () => pet.Affection("Pet")),
                ("Tickle", Needs.Tint(NeedKind.Fun), () => pet.Affection("Tickle")),
                ("Hug", Needs.Tint(NeedKind.Comfort), () => pet.Affection("Hug")),
            };
            list.AddRange(shopping.ToyOptions());
            return list;
        }

        Interactable nearby;

        void SetPetVisible(bool on)
        {
            foreach (var r in pet.Body.GetComponentsInChildren<Renderer>(true)) r.enabled = on;
        }

        /// While walking: steer with the stick, and offer to use whatever is close.
        void UpdateWalking()
        {
            var v = hud.Stick.Value;
            rig.IgnoreFinger = hud.Stick.Finger;
            var dir = Quaternion.Euler(0, rig.Yaw, 0) * new Vector3(v.x, 0, v.y);
            pet.Drive(dir);
            Interactable best = null;
            float bestDistance = 2.0f;
            foreach (var item in house.Objects)
            {
                if (item == null) continue;
                float d = Vector3.Distance(pet.transform.position, item.UsePoint);
                float d2 = Vector3.Distance(pet.transform.position, item.FacePoint);
                float near = Mathf.Min(d, d2 * 0.8f);
                if (near < bestDistance) { bestDistance = near; best = item; }
            }
            nearby = best;
            if (best != null)
            {
                var bed = garden.Beds.Find(b => b.Spot == best);
                if (bed != null) garden.PrepareActions(bed);
            }
            hud.SetUse(best != null && best.Actions.Count > 0 ? best.Title : null);
        }

        void Order(Interactable item, PetAction action)
        {
            if (!action.Fits(pet.Stage))
            {
                hud.ShowToast(action.MinStage > pet.Stage
                    ? pet.Name + " is too little for that. Reaches " + Progress.StageName(action.MinStage).ToLowerInvariant() + " at level " + Progress.StageStart(action.MinStage) + "."
                    : pet.Name + " has outgrown that.");
                return;
            }
            if (Careers.IsShift(action) && Careers.ShiftsLeftToday(pet.Progress) == 0) { hud.ShowToast(pet.Name + " worked hard today. Come back tomorrow!"); return; }
            if (action.Cost > 0 && !pet.Spend(action.Cost)) { hud.ShowToast("That costs " + action.Cost + " bricks."); return; }
            if (!house.IsInside(item.UsePoint)) { rig.FollowTarget = pet.transform; rig.Distance = Mathf.Min(rig.Distance, 12); }
            pet.Use(item, action);
        }

        void Tap(Vector2 screen)
        {
            var ray = rig.Cam.ScreenPointToRay(screen);
            if (!Physics.Raycast(ray, out var hit, 300f)) return;

            var box = hit.collider.GetComponentInParent<GiftBox>();
            if (box != null)
            {
                hud.ShowToast(box.Open(pet));
                hud.Say(Voice.Speak(pet.Stage, "A present! Yay!"));
                pet.Body.Bounce();
                gift = null;
                return;
            }

            if (hit.collider.GetComponentInParent<Pet>() == pet)
            {
                hud.OpenRing(pet.transform.position + Vector3.up * 0.6f, pet.Name, PetOptions());
                return;
            }

            var product = hit.collider.GetComponentInParent<ShelfProduct>();
            if (product != null) { Juice.Burst(hit.point, Shapes.Hex("#FFFFFF"), 8); Juice.Play("pop", 0.7f); shopping.Grab(product); return; }
            Juice.LookAt(hit.point);

            var item = hit.collider.GetComponentInParent<Interactable>();
            // Inside a store everything is hands-on: walk over with the joystick first.
            if (item != null && Store.At(pet.transform.position) != null)
            {
                var a = pet.transform.position; var b = item.UsePoint; a.y = b.y = 0;
                if (Vector3.Distance(a, b) > 2.2f) { hud.ShowToast("Walk over with the joystick first."); return; }
            }
            if (item != null && ShowItemRing(item)) return;

            if (hud.Walking) return;
            var cell = HouseGrid.ToCell(hit.point);
            if (house.Grid.IsFloor(cell))
            {
                pet.WalkTo(hit.point);
                TapMarker.Show(hit.point);
            }
        }

        ShiftGame shift;
        Work work;
        Townsfolk folks;

        /// A work shift: the mini-game, then the paycheck and maybe a promotion.
        void OpenEvent(TownEvents.Kind ev)
        {
            if (shift != null) return;
            hud.CloseRing();
            hud.SetPlayVisible(false);
            var asCareer = new Careers.Career { Id = ev.Id, Name = ev.Name, Header = ev.Name, Place = "park", Game = ev.Game, Pitch = ev.Pitch, How = ev.How };
            shift = ShiftGame.Open(hud.transform, asCareer, "Town event", score =>
            {
                int pay = TownEvents.Record(pet.Progress, score, out var medal, out var better);
                pet.AddBricks(pay);
                foreach (var n in social.Neighbors) Friends.Of(pet.Progress, n.Kind.Id).points += 2;
                pet.First("event-" + ev.Id, "First " + ev.Name.ToLowerInvariant());
                if (medal == "gold") pet.First("gold-" + ev.Id, "Won a gold ribbon at the " + ev.Name.ToLowerInvariant());
                pet.Report("event");
                pet.Grow(10 + score / 2);
                pet.Save();
                CheckDreams();
                string ribbon = char.ToUpper(medal[0]) + medal.Substring(1) + " ribbon";
                return (medal == "gold" ? "WOW! " : "") + ribbon + "!\n\n" + (better ? "+" + pay + " bricks" : "You already have a ribbon this good this week.") +
                       "\n\nYour friends cheered you on.  +2 friendship with everyone" +
                       (medal != "gold" ? "\n\nScore 18 or more for gold." : "");
            }, () =>
            {
                shift = null;
                hud.SetPlayVisible(true);
                hud.Say(Voice.Speak(pet.Stage, "That was so fun!"));
            });
        }

        /// The paycheck for a shift or a workday, and maybe a promotion.
        string PayShift(Careers.Career job, int score)
        {
            var r = Careers.Finish(pet.Progress, score);
            pet.AddBricks(r.Pay);
            pet.Practice(job.Skill, 6 + score / 3f);
            pet.First("shift", "First shift at work as a " + Careers.Title(pet.Progress).ToLowerInvariant());
            string text = (r.Good ? "Great shift!" : "Shift done. Score " + Careers.GoodScore + " or more counts toward a promotion.") + "\n\nPaycheck: +" + r.Pay + " bricks";
            if (r.Promoted)
            {
                text += "\n\nPROMOTED to " + r.NewTitle + "!";
                pet.First("promo-" + job.Id + "-" + pet.Progress.careerLevel, "Promoted to " + r.NewTitle.ToLowerInvariant());
            }
            else if (pet.Progress.careerLevel < job.Titles.Length)
                text += "\n\n" + pet.Progress.careerShifts + "/" + Careers.ShiftsPerPromotion + " great shifts to the next promotion";
            pet.Grow(8 + score / 2);
            pet.Save();
            CheckDreams();
            return text;
        }

        void OpenShift()
        {
            var job = Careers.Current(pet.Progress);
            if (job == null || shift != null) return;
            hud.CloseRing();
            hud.SetPlayVisible(false);
            shift = ShiftGame.Open(hud.transform, job, Careers.Title(pet.Progress), score => PayShift(job, score), () =>
            {
                shift = null;
                hud.SetPlayVisible(true);
                hud.Say(Voice.Speak(pet.Stage, "Work was fun!"));
            });
        }

        bool ShowItemRing(Interactable item)
        {
            Careers.Prepare(item, pet.Progress);
            work.Prepare(item);
            folks.Prepare(item);
            shopping.Prepare(item);
            social.Prepare(item);
            family.Prepare(item);
            var bed = garden.Beds.Find(b => b.Spot == item);
            if (bed != null) garden.PrepareActions(bed);
            if (item.Actions.Count > 0)
            {
                var options = new List<(string, Color, System.Action)>();
                foreach (var action in item.Actions)
                {
                    var chosen = action;
                    // Show what fits the pet's age, plus things it will grow into.
                    if (action.MaxStage < pet.Stage) continue;
                    string label = Careers.IsShift(action) ? action.Label + "  (" + Careers.ShiftsLeftToday(pet.Progress) + " left today)" : action.Label + (action.Cost > 0 ? "  -" + action.Cost : action.Reward > 0 ? "  +" + action.Reward : "") + (action.MinStage > pet.Stage ? " (later)" : "");
                    options.Add((label, Needs.Tint(action.Need), () => Order(item, chosen)));
                }
                if (options.Count == 0) { hud.ShowToast(pet.Name + " has outgrown that."); return true; }
                hud.OpenRing(item.transform.position + Vector3.up * 0.8f, item.Title, options);
                return true;
            }
            return false;
        }

        /// Used by the cloud build to take screenshots from a few angles without anyone touching the phone.
        int shotLevel = 1;

        IEnumerator Shots()
        {
            string folder = Path.Combine(Application.persistentDataPath, "shots");
            Directory.CreateDirectory(folder);
            yield return new WaitForSeconds(4f);
            var poses = new (string name, Vector3 focus, float yaw, float pitch, float distance)[]
            {
                ("1-house", house.Center, 35, 55, 21f),
                ("2-living", new Vector3(3, 0, 2.5f), 30, 45, 7.5f),
                ("3-bedroom", new Vector3(2.5f, 0, 7), 40, 50, 7f),
                ("4-kitchen", new Vector3(9.5f, 0, 2.5f), 320, 48, 7.5f),
                ("5-pet", pet.transform.position, 20, 35, 5f),
                ("6-street", new Vector3(5, 0, -12), 200, 40, 16f),
                ("7-park", new Vector3(26, 0, 5), 25, 52, 24f),
                ("8-world", new Vector3(12, 0, -1), 30, 62, 34f),
                ("9-build", house.Center + new Vector3(0.5f, 0, -1.5f), 35, 62, 18f),
                ("10-profile", house.Center, 35, 55, 21f),
                ("11-night-snow", house.Center + new Vector3(-1, 0, -3), 25, 48, 17f),
                ("12-outfit", pet.transform.position, 15, 30, 4.5f),
                ("13-garden", new Vector3(10, 0, -3.2f), 0, 50, 9f),
                ("14-walk", house.Center, 20, 14, 3f),
                ("15-eyes", house.Center, 20, 4, 3f),
                ("16-town", new Vector3(22, 0, -12.5f), 195, 32, 19f),
                ("17-chef-shift", house.Center, 35, 55, 21f),
                ("18-music-shift", house.Center, 35, 55, 21f),
                ("19-backyard", new Vector3(6, 0, 12), 200, 48, 17f),
                ("20-yard-catalog", new Vector3(6, 0, 12), 200, 55, 15f),
                ("21-decor-catalog", house.Center, 35, 62, 18f),
                ("22-market-aisle", new Vector3(23.5f, 0, -16), 160, 38, 8f),
                ("23-market-shelf", new Vector3(23.5f, 0, -16), 160, 38, 8f),
                ("24-market-wide", new Vector3(23, 0, -17), 180, 62, 14f),
                ("25-cafe-counter", new Vector3(-6, 0, -16), 170, 40, 8f),
                ("26-cafe-menu", new Vector3(-6, 0, -16), 170, 40, 8f),
                ("27-toy-shop", new Vector3(3, 0, -16), 170, 45, 9f),
                ("28-bench-treat", new Vector3(21.5f, 0, 0), 160, 28, 5f),
                ("29-neighbors", new Vector3(25, 0, 3), 200, 35, 11f),
                ("30-town-event", Social.StagePoint + new Vector3(0, 0, -0.5f), 15, 26, 10f),
                ("31-event-game", Social.StagePoint, 15, 26, 10f),
                ("32-little-paws", new Vector3(46.5f, 0, -13f), 200, 35, 7f),
                ("33-family", new Vector3(3.5f, 0, 2.5f), 30, 40, 6.5f),
                ("34-bots-building", new Vector3(6, 0, 11.5f), 200, 38, 10f),
                ("35-world-picker", house.Center, 35, 55, 21f),
                ("36-world-snowy", new Vector3(12, 0, 2), 30, 50, 26f),
                ("37-world-beach", new Vector3(12, 0, 2), 30, 50, 26f),
                ("38-world-blossom", new Vector3(12, 0, 2), 30, 50, 26f),
                ("39-friends-tab", house.Center, 35, 55, 21f),
                ("40-daily-streak", house.Center, 35, 55, 21f),
                ("41-map-unlocks", new Vector3(12, 0, -1), 30, 62, 30f),
                ("42-cozy-build", house.Center + new Vector3(0.5f, 0, -1.5f), 35, 62, 18f),
                ("43-friend-visit", house.FrontDoor + new Vector3(0.5f, 0, -1.5f), 200, 32, 7f),
                ("44-go-office", new Vector3(12, 0, -14), 180, 50, 16f),
                ("45-office-papers", new Vector3(12, 0, -17), 175, 50, 9f),
                ("46-go-lab", new Vector3(34, 0, -14), 180, 50, 16f),
                ("47-lab-formula", new Vector3(34, 0, -17.5f), 175, 50, 8f),
                ("48-townsfolk", new Vector3(9, 0, -8.5f), 200, 22, 11f),
                ("49-talk-barista", new Vector3(-6, 0, -15.5f), 170, 30, 6f),
                ("50-talk-street", new Vector3(9, 0, -8.5f), 200, 22, 7f),
            };
            Unlocks.Bypass = true;
            foreach (var pose in poses)
            {
                rig.Focus = pose.focus;
                rig.Yaw = pose.yaw;
                rig.Pitch = pose.pitch;
                rig.Distance = pose.distance;
                if (pose.name == "5-pet") { rig.Focus = pet.transform.position; hud.Say(Voice.Speak(pet.Stage, "Hi! I'm " + pet.Name + "!")); }
                if (pose.name == "8-world") rig.MaxDistanceOverride = 40;
                if (pose.name == "9-build") { build.SetActive(true); rig.Distance = pose.distance; }
                if (pose.name == "10-profile") { build.SetActive(false); hud.ToggleProfile(); }
                if (pose.name == "11-night-snow") { hud.ToggleProfile(); day.HourOverride = 21.5f; day.SetWeather(Weather.Snow, -2); }
                if (pose.name == "13-garden") { hud.ShowGoals(); }
                if (pose.name == "14-walk") { hud.ToggleProfile(); pet.transform.position = new Vector3(4.5f, 0, 3.2f); hud.SetWalking(true); rig.Yaw = 200; }
                if (pose.name == "15-eyes") { hud.PressView(); rig.Yaw = 200; }
                if (pose.name == "16-town") { hud.SetWalking(false); rig.FollowTarget = null; rig.Focus = pose.focus; rig.Yaw = pose.yaw; rig.Pitch = pose.pitch; rig.Distance = pose.distance; }
                if (pose.name == "17-chef-shift") { pet.Progress.career = "chef"; pet.Progress.careerLevel = 2; OpenShift(); shift.Begin(); }
                if (pose.name == "19-backyard")
                {
                    shift.Close();
                    foreach (var (id, x, z, r) in new[] { ("swing", 0, 13, 2), ("pool", 4, 12, 0), ("petHouse", 7, 13, 2), ("trampoline", 9, 10, 0), ("gardenBench", 4, 10, 2), ("flowerPots", 3, 14, 0), ("lantern", 11, 14, 0), ("gnome", 0, 10, 0) })
                    {
                        var it = BuildItems.Get(id);
                        if (it != null && house.CanPlace(it, new Vector2Int(x, z), r)) house.PlaceItem(it, new Vector2Int(x, z), r);
                    }
                    rig.FollowTarget = null;
                }
                if (pose.name == "20-yard-catalog") { build.SetActive(true); build.PickTab("Yard"); rig.Pitch = pose.pitch; }
                if (pose.name == "21-decor-catalog") { build.PickTab("Living"); }
                if (pose.name == "22-market-aisle")
                {
                    build.SetActive(false);
                    var market = Store.All.Find(st => st.UsesCart && st.Title == "Market");
                    pet.Progress.bricks = Mathf.Max(pet.Progress.bricks, 400);
                    pet.transform.position = new Vector3(23.5f, 0, -15.5f);
                    pet.transform.rotation = Quaternion.Euler(0, 180, 0);
                    if (market != null) { Cart.Store = market; for (int k = 0; k < 5 && k < market.Items.Count; k++) Cart.Add(market.Items[k * 3 % market.Items.Count].Id, 1); }
                }
                if (pose.name == "23-market-shelf")
                {
                    var market = Store.All.Find(st => st.Title == "Market");
                    if (market != null) shopping.OpenSheet(market, StoreSheet.Mode.Shelf, "Produce");
                }
                if (pose.name == "24-market-wide") { shopping.Sheet?.Dismiss(); }
                if (pose.name == "25-cafe-counter")
                {
                    var market = Store.All.Find(st => st.Title == "Market");
                    if (market != null) shopping.OpenSheet(market, StoreSheet.Mode.Checkout, null);
                    if (market != null) { shopping.Sheet?.Dismiss(); shopping.Pay(market); }
                    pet.transform.position = new Vector3(-6, 0, -16.5f);
                    pet.transform.rotation = Quaternion.Euler(0, 180, 0);
                }
                if (pose.name == "26-cafe-menu")
                {
                    var cafe = Store.All.Find(st => st.Title == "Cafe");
                    if (cafe != null)
                    {
                        Cart.Store = cafe;
                        var drink = cafe.Items.Find(it => it.Drink && it.Min <= pet.Stage);
                        var food = cafe.Items.Find(it => !it.Drink && it.Min <= pet.Stage);
                        if (drink != null) Cart.Add(drink.Id, 1);
                        if (food != null) Cart.Add(food.Id, 1);
                        shopping.OpenSheet(cafe, StoreSheet.Mode.Menu, null);
                    }
                }
                if (pose.name == "27-toy-shop")
                {
                    var cafe = Store.All.Find(st => st.Title == "Cafe");
                    shopping.Sheet?.Dismiss();
                    if (cafe != null) shopping.Pay(cafe);
                    pet.transform.position = new Vector3(3, 0, -15.5f);
                }
                if (pose.name == "29-neighbors")
                {
                    day.HourOverride = 12f;
                    var spots = new[] { new Vector3(23.5f, 0, 1.8f), new Vector3(25.2f, 0, 1.2f), new Vector3(26.8f, 0, 1.9f), new Vector3(28.2f, 0, 2.6f) };
                    for (int k = 0; k < social.Neighbors.Count && k < spots.Length; k++) { social.Neighbors[k].transform.position = spots[k]; social.Neighbors[k].transform.rotation = Quaternion.Euler(0, 180, 0); social.Neighbors[k].Freeze(8); }
                    pet.transform.position = new Vector3(22, 0, 0.6f);
                }
                if (pose.name == "30-town-event")
                {
                    TownEvents.ForceActive = true;
                    social.Refresh(true);
                    day.HourOverride = 13f;
                    pet.transform.position = Social.StagePoint + new Vector3(-2f, 0, -2.4f);
                    pet.transform.rotation = Quaternion.Euler(0, 0, 0);
                    for (int k = 0; k < social.Neighbors.Count; k++) social.Neighbors[k].transform.position = Social.StagePoint + new Vector3(-0.6f + k * 0.9f, 0, -1.4f);
                }
                if (pose.name == "31-event-game") { OpenEvent(TownEvents.ThisWeek); shift?.Begin(); }
                if (pose.name == "32-little-paws")
                {
                    shift?.Close();
                    TownEvents.ForceActive = false;
                    pet.transform.position = new Vector3(46.5f, 0, -13.4f);
                    pet.transform.rotation = Quaternion.Euler(0, 180, 0);
                    family.Finish(world.Adoption, new PetAction { Label = "Adopt Sprout the bunny" });
                }
                if (pose.name == "33-family")
                {
                    pet.transform.position = new Vector3(3.2f, 0, 2.2f);
                    family.KidSpot.transform.position = new Vector3(4.2f, 0, 2.8f);
                    family.KidSpot.transform.rotation = Quaternion.Euler(0, 210, 0);
                }
                if (pose.name == "34-bots-building")
                {
                    pet.Progress.level = Mathf.Max(pet.Progress.level, 10);
                    var fountain = BuildItems.Get("fountain");
                    foreach (var at in new[] { new Vector2Int(6, 10), new Vector2Int(1, 11), new Vector2Int(9, 12), new Vector2Int(5, 13), new Vector2Int(2, 10) })
                        if (fountain != null && house.CanPlace(fountain, at, 0)) { builders.Begin(house.PlaceItem(fountain, at, 0)); break; }
                    pet.transform.position = new Vector3(6.5f, 0, 9.6f);
                    family.KidSpot.transform.position = new Vector3(5.4f, 0, 9.4f);
                }
                if (pose.name == "35-world-picker") { day.HourOverride = 12f; themes.ShowPicker(true, null); }
                if (pose.name == "36-world-snowy") { hud.ToggleProfile(); themes.Apply(Themes.Get("snowy")); }
                if (pose.name == "37-world-beach") themes.Apply(Themes.Get("beach"));
                if (pose.name == "38-world-blossom") themes.Apply(Themes.Get("blossom"));
                if (pose.name == "39-friends-tab") { themes.Apply(Themes.Get("meadow")); Friends.Of(pet.Progress, "pip").points = 34; Friends.Of(pet.Progress, "biscuit").points = 12; hud.ShowGoalsTab(2); }
                if (pose.name == "40-daily-streak") { hud.CloseSheets(); pet.Progress.streak = 4; pet.Progress.streakDay = System.DateTime.Now.AddDays(-1).ToString("yyyy-MM-dd"); hud.ShowGoalsTab(0); }
                if (pose.name == "41-map-unlocks") { hud.CloseSheets(); Unlocks.Bypass = false; shotLevel = pet.Progress.level; pet.Progress.level = 2; rig.MaxDistanceOverride = 40; hud.OpenMap(); }
                if (pose.name == "42-cozy-build") { hud.CloseSheets(); Unlocks.Bypass = true; pet.Progress.level = shotLevel; build.SetActive(true); build.PickTab("Decor"); }
                if (pose.name == "43-friend-visit")
                {
                    build.SetActive(false);
                    var friend = social.Neighbors[0];
                    friend.Visit = house.FrontDoor + new Vector3(0.6f, 0, -1.4f);
                    friend.transform.position = friend.Visit.Value + new Vector3(0.3f, 0, -0.3f);
                    pet.transform.position = house.FrontDoor + new Vector3(-0.4f, 0, -1.2f);
                    pet.transform.rotation = Quaternion.Euler(0, 90, 0);
                    hud.ShowToast(friend.Kind.Name + ": \"I love what you did with the place!\"  +4 friendship");
                }
                if (pose.name == "44-go-office" || pose.name == "46-go-lab")
                {
                    pet.Progress.career = pose.name == "44-go-office" ? "boss" : "scientist"; pet.Progress.careerLevel = 2;
                    pet.transform.position = pose.name == "44-go-office" ? new Vector3(4.5f, 0, -1.5f) : new Vector3(26f, 0, -11.5f);
                    var target = world.Places.Find(pl => pl.Name == (pose.name == "44-go-office" ? "Office" : "Lab"));
                    if (target != null) Go(target);
                    rig.FollowTarget = null;
                }
                if (pose.name == "45-office-papers")
                {
                    pet.transform.position = new Vector3(10.6f, 0, -17.9f);
                    pet.transform.rotation = Quaternion.Euler(0, 180, 0);
                    pet.WalkTo(pet.transform.position);
                    work.Demo(Workplace.Office, "papers");
                }
                if (pose.name == "47-lab-formula")
                {
                    pet.transform.position = new Vector3(35.2f, 0, -18.1f);
                    pet.transform.rotation = Quaternion.Euler(0, 180, 0);
                    pet.WalkTo(pet.transform.position);
                    work.Demo(Workplace.Lab, "formula");
                }
                if (pose.name == "48-townsfolk")
                {
                    work.CloseCard();
                    day.HourOverride = 11f;
                    pet.transform.position = new Vector3(8.5f, 0, -6.4f);
                    pet.WalkTo(pet.transform.position);
                    rig.FollowTarget = null;
                }
                if (pose.name == "49-talk-barista")
                {
                    var cafe = Store.All.Find(st => st.Title == "Cafe");
                    if (cafe != null && cafe.Register != null) { pet.transform.position = cafe.Register.UsePoint; pet.WalkTo(pet.transform.position); }
                    var rosa = folks.Demo("rosa", false);
                    if (rosa != null) { rig.Focus = (rosa.transform.position + pet.transform.position) / 2; pet.transform.rotation = Quaternion.LookRotation(rosa.transform.position - pet.transform.position); }
                }
                if (pose.name == "50-talk-street")
                {
                    folks.CloseCard();
                    var leo = folks.Demo("leo", true);
                    if (leo != null)
                    {
                        pet.transform.position = leo.transform.position + leo.transform.forward * 1.1f;
                        pet.WalkTo(pet.transform.position);
                        pet.transform.rotation = Quaternion.LookRotation(leo.transform.position - pet.transform.position);
                        rig.Focus = (leo.transform.position + pet.transform.position) / 2;
                    }
                }
                if (pose.name == "28-bench-treat") { pet.transform.position = new Vector3(21.5f, 0, 0.4f); pet.transform.rotation = Quaternion.Euler(0, 180, 0); }
                if (pose.name == "18-music-shift") { shift.Close(); pet.Progress.career = "musician"; OpenShift(); shift.Begin(); }
                if (pose.name == "12-outfit") { day.HourOverride = 11f; day.SetWeather(Weather.Clear, 20); pet.Dress("santa"); rig.Focus = pet.transform.position; }
                if (pose.name.StartsWith("22") || pose.name.StartsWith("25") || pose.name.StartsWith("27") || pose.name.StartsWith("28") || pose.name.StartsWith("29") || pose.name.StartsWith("30") || pose.name.StartsWith("32") || pose.name.StartsWith("33") || pose.name.StartsWith("34"))
                {
                    pet.WalkTo(pet.transform.position);
                    if ("22 25 27 28 32 33".Contains(pose.name.Substring(0, 2))) rig.Focus = pet.transform.position;
                }
                if (pose.name == "44-go-office" || pose.name == "46-go-lab") yield return new WaitForSeconds(14f);
                yield return new WaitForSeconds(2.5f);
                // On iOS the path is relative to the app's Documents folder.
                ScreenCapture.CaptureScreenshot(Application.isMobilePlatform ? "shots/" + pose.name + ".png" : Path.Combine(folder, pose.name + ".png"));
                yield return new WaitForSeconds(0.6f);
            }
            File.WriteAllText(Path.Combine(folder, "done.txt"), "ok");
        }
    }

    /// A little ring that pops on the floor where you tapped.
    public static class TapMarker
    {
        static GameObject marker;

        public static void Show(Vector3 at)
        {
            if (marker == null)
            {
                marker = Shapes.Cylinder(null, Vector3.zero, new Vector3(0.5f, 0.01f, 0.5f), Shapes.Glow(new Color(1f, 1f, 1f, 1f)), "TapMarker");
                marker.AddComponent<MarkerFade>();
            }
            marker.transform.position = at + Vector3.up * 0.02f;
            marker.GetComponent<MarkerFade>().Restart();
        }

        class MarkerFade : MonoBehaviour
        {
            float t;
            public void Restart() { t = 0; gameObject.SetActive(true); }
            void Update()
            {
                t += Time.deltaTime * 2.5f;
                float s = Mathf.Lerp(0.2f, 0.7f, t);
                transform.localScale = new Vector3(s, 0.01f, s);
                if (t >= 1) gameObject.SetActive(false);
            }
        }
    }
}

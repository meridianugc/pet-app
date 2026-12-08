using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The pet's brain: walks along paths, uses objects, takes orders from your taps,
    /// and when left alone decides for itself what it needs most.
    public class Pet : MonoBehaviour
    {
        public Needs Needs = new Needs();
        public Progress Progress = new Progress();
        public Journal Journal;
        public LifeStage Stage => Progress.Stage;
        public float HeadHeight => Body.Height * Progress.Scale;
        public event Action<int, bool> LeveledUp;      // new level, and whether the pet reached a new life stage
        public event Action<string> FirstReached;
        public event Action BricksChanged;
        public event Action<Skill, int> SkillUp;
        public event Action<Interactable, PetAction> FinishedAt;
        public event Action<string> Did;   // for wishes: action labels and "hug"
        public void Report(string what) => Did?.Invoke(what);
        public PetBody Body { get; private set; }
        public string Name = "Mochi";
        public string Doing { get; private set; } = "Looking around";
        public event Action<string> Says;
        public event Action<PetAction> Finished;

        House house;
        List<Vector2Int> path = new List<Vector2Int>();
        int pathIndex;
        Vector3 facing = Vector3.forward;
        Interactable using_;
        PetAction action;
        float actionClock, idleClock = 2f, chatterClock = 6f, saveClock;
        Vector3 standPoint;
        bool onObject;
        float speed = 1.6f;
        float shownScale = -1;
        /// Joystick control: while on, the pet doesn't wander off on its own.
        public bool Driving;
        /// The Run button: a quick trot while walking with the joystick.
        public bool Sprint;
        Vector3 driveInput;

        /// Steers the pet with a joystick direction in world space (length 0..1).
        public void Drive(Vector3 direction)
        {
            driveInput = Vector3.ClampMagnitude(direction, 1);
            if (driveInput.sqrMagnitude > 0.01f && (path.Count > 0 || action != null))
            {
                StopAction();
                path.Clear();
                Doing = "Walking";
            }
        }

        bool CanStand(Vector3 from, Vector3 to)
        {
            var a = HouseGrid.ToCell(from);
            var b = HouseGrid.ToCell(to);
            if (!house.Grid.Walkable(b)) return false;
            if (a == b) return true;
            if (a.x != b.x && a.y != b.y)
            {
                // Diagonal: both side steps must be open too.
                var side1 = new Vector2Int(b.x, a.y);
                var side2 = new Vector2Int(a.x, b.y);
                return house.Grid.Walkable(side1) && house.Grid.Walkable(side2) && !house.Grid.HasWall(a, side1) && !house.Grid.HasWall(side1, b) && !house.Grid.HasWall(a, side2) && !house.Grid.HasWall(side2, b);
            }
            return !house.Grid.HasWall(a, b);
        }

        void DriveStep()
        {
            float run = Sprint ? 2.1f : driveInput.magnitude > 0.85f ? 1.5f : 1f;
            var step = driveInput * speed * (0.55f + 0.45f * Progress.Scale) * run * Time.deltaTime;
            var here = transform.position;
            // Keep a little distance from walls and furniture by testing slightly ahead.
            var ahead = step.normalized * 0.22f;
            if (CanStand(here, here + step + ahead)) transform.position = here + step;
            else if (CanStand(here, here + new Vector3(step.x, 0, 0) + new Vector3(ahead.x, 0, 0))) transform.position = here + new Vector3(step.x, 0, 0);
            else if (CanStand(here, here + new Vector3(0, 0, step.z) + new Vector3(0, 0, ahead.z))) transform.position = here + new Vector3(0, 0, step.z);
            facing = driveInput.normalized;
            Body.Show(PetPose.Stand, true, run > 1);
            Doing = "Walking";
            idleClock = 2f;
        }

        const string SaveKey = "pocketpet.pet.v2";

        public static Pet Spawn(Transform parent, House house, Vector3 at)
        {
            var go = new GameObject("Pet");
            go.transform.SetParent(parent, false);
            go.transform.position = at;
            var pet = go.AddComponent<Pet>();
            pet.house = house;
            pet.Body = PetBody.Build(go.transform, new[] { "ShibaInu", "Shiba", "Corgi", "Dog", "Pug", "Husky", "Fox" }, 0.75f);
            pet.Journal = Journal.Load();
            pet.Load();
            pet.Body.Wear(Wardrobe.Get(pet.Progress.outfit));
            pet.house.Removed += item => { if (pet.using_ == item) { pet.StopAction(); pet.path.Clear(); } };
            return pet;
        }

        // ---------- Orders ----------

        public void WalkTo(Vector3 point)
        {
            StopAction();
            SetPath(point);
            Doing = "Walking";
        }

        public void Use(Interactable item, PetAction chosen)
        {
            StopAction();
            using_ = item;
            action = chosen;
            SetPath(item.UsePoint);
            Doing = "Going to " + chosen.Label.ToLowerInvariant();
        }

        /// The player pets, tickles or hugs the pet directly.
        public void Affection(string kind)
        {
            StopAction();
            path.Clear();
            Body.Bounce();
            switch (kind)
            {
                case "Pet": Needs.Add(NeedKind.Social, 0.18f); Needs.Add(NeedKind.Comfort, 0.05f); Say("Hehe, that's nice."); break;
                case "Tickle": Needs.Add(NeedKind.Fun, 0.15f); Needs.Add(NeedKind.Social, 0.1f); Say("Haha! Stop! No, keep going!"); Body.Show(PetPose.Play, false); break;
                case "Hug": Needs.Add(NeedKind.Social, 0.25f); Needs.Add(NeedKind.Comfort, 0.1f); Say("I love you!"); Did?.Invoke("hug"); break;
                // Baby care.
                case "Bottle": Needs.Add(NeedKind.Hunger, 0.3f); Needs.Add(NeedKind.Comfort, 0.05f); Say("*glug glug*"); Body.Show(PetPose.Eat, false); First("bottle", "First bottle from you"); break;
                case "Burp": Needs.Add(NeedKind.Comfort, 0.2f); Says?.Invoke(UnityEngine.Random.value < 0.35f ? "*burp* ...oops, spit-up!" : "*BURP*"); break;
                case "Rock": Needs.Add(NeedKind.Energy, 0.2f); Needs.Add(NeedKind.Social, 0.1f); Says?.Invoke("*yawns* Mmm..."); Body.Show(PetPose.Sleep, false); break;
                case "Peekaboo": Needs.Add(NeedKind.Fun, 0.2f); Needs.Add(NeedKind.Social, 0.1f); Says?.Invoke("*giggles* Boo!"); Body.Show(PetPose.Play, false); First("giggle", "First big giggle"); break;
            }
            Progress.Nudge(Trait.Cuddly, 1);
            Practice(Skill.Charm, 1);
            Grow(2);
            idleClock = 3f;
            Doing = "Feeling loved";
        }

        // ---------- Growing ----------

        public void Grow(int xp)
        {
            var before = Stage;
            int gained = Progress.AddXp(xp);
            if (gained <= 0) return;
            AddBricks(15 * gained);
            bool newStage = Stage != before;
            LeveledUp?.Invoke(Progress.level, newStage);
            if (Progress.level >= 2) First("steps", "First wobbly steps");
            if (Progress.level >= 3) { if (First("word", "First word: \"Mama!\"")) Says?.Invoke("Ma... ma! Mama!"); }
            if (Stage >= LifeStage.Kid) First("kid", "Became a kid");
            if (Stage >= LifeStage.Teen) First("teen", "Became a teen and can get a job");
            if (Stage >= LifeStage.Adult) First("adult", "All grown up");
            Body.Bounce();
            Save();
        }

        /// Records a milestone the first time it happens. Returns true if it was new.
        public bool First(string id, string text)
        {
            if (!Progress.MarkFirst(id)) return false;
            Journal?.First(text);
            FirstReached?.Invoke(text);
            return true;
        }

        public void Practice(Skill skill, float amount)
        {
            int level = Progress.Practice(skill, amount);
            if (level > 0)
            {
                SkillUp?.Invoke(skill, level);
                if (level == 1) First("skill-" + skill, "First " + Personality.Name(skill).ToLowerInvariant() + " skill point");
            }
        }

        void Shape(PetAction done)
        {
            bool outdoors = !house.IsInside(transform.position);
            var skill = Personality.SkillFor(done, outdoors);
            if (skill.HasValue) Practice(skill.Value, done.Xp);
            var trait = Personality.TraitFor(done, outdoors);
            var before = Progress.Character;
            if (trait.HasValue) Progress.Nudge(trait.Value, outdoors ? 1.3f : 1f);
            var after = Progress.Character;
            if (after.HasValue && after != before)
                FirstReached?.Invoke(before.HasValue ? Name + " is becoming more " + Personality.Name(after.Value).ToLowerInvariant() + "!" : Name + "'s personality is showing: " + Personality.Name(after.Value) + "!");
        }

        public void Rename(string name)
        {
            name = (name ?? "").Trim();
            if (name.Length == 0) return;
            Name = name.Length > 14 ? name.Substring(0, 14) : name;
            Progress.named = true;
            Save();
        }

        public void Dress(string outfitId)
        {
            Progress.outfit = outfitId ?? "";
            Body.Wear(Wardrobe.Get(Progress.outfit));
            Body.Bounce();
            Save();
        }

        public void AddBricks(int amount)
        {
            Progress.bricks = Mathf.Max(0, Progress.bricks + amount);
            BricksChanged?.Invoke();
        }

        public bool Spend(int amount)
        {
            if (Progress.bricks < amount) return false;
            AddBricks(-amount);
            return true;
        }

        void SetPath(Vector3 point)
        {
            path = house.Grid.FindPath(HouseGrid.ToCell(transform.position), HouseGrid.ToCell(point));
            pathIndex = 0;
            standPoint = point;
            if (onObject) { onObject = false; transform.position = new Vector3(transform.position.x, 0, transform.position.z); }
        }

        void StopAction()
        {
            if (action != null && actionClock > 0 && using_ != null) Finished?.Invoke(action);
            using_ = null;
            action = null;
            actionClock = 0;
            if (onObject) { onObject = false; transform.position = new Vector3(transform.position.x, 0, transform.position.z); }
        }

        void Say(string line, bool sad = false) => Says?.Invoke(Voice.Speak(Stage, line, sad));

        // ---------- Every frame ----------

        void Update()
        {
            Needs.Tick(Time.deltaTime, action != null && actionClock > 0 ? action.Need : (NeedKind?)null);
            float scale = Progress.Scale;
            if (Mathf.Abs(shownScale - scale) > 0.001f)
            {
                shownScale = shownScale < 0 ? scale : Mathf.MoveTowards(shownScale, scale, Time.deltaTime * 0.3f);
                Body.transform.localScale = Vector3.one * shownScale;
            }

            if (Driving && driveInput.sqrMagnitude > 0.01f)
            {
                DriveStep();
            }
            else if (path.Count > 0 && pathIndex < path.Count + 1)
            {
                FollowPath();
            }
            else if (action != null && using_ != null)
            {
                DoAction();
            }
            else
            {
                Body.Show(PetPose.Stand, false);
                if (!Driving)
                {
                    idleClock -= Time.deltaTime;
                    if (idleClock <= 0) Decide();
                }
                else if (Doing == "Walking") Doing = "Waiting for you";
            }

            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(facing), Time.deltaTime * 8);

            chatterClock -= Time.deltaTime;
            if (chatterClock <= 0)
            {
                chatterClock = UnityEngine.Random.Range(14f, 24f);
                var low = Needs.Lowest;
                if (Needs.Get(low) < 0.35f) Say(Complaint(low), true);
                else
                {
                    float roll = UnityEngine.Random.value;
                    var memory = roll < 0.3f ? Journal.Remember() : null;
                    if (memory != null && Stage != LifeStage.Baby) Says?.Invoke(memory);
                    else if (Progress.Character.HasValue && roll < 0.7f) Say(Personality.Chatter(Progress.Character.Value));
                }
            }

            saveClock += Time.deltaTime;
            if (saveClock > 15) { saveClock = 0; Save(); }
        }

        void FollowPath()
        {
            Vector3 goal = pathIndex < path.Count ? HouseGrid.ToWorld(path[pathIndex]) : new Vector3(standPoint.x, 0, standPoint.z);
            Vector3 position = transform.position;
            Vector3 to = goal - position;
            to.y = 0;
            float run = path.Count - pathIndex > 6 ? 1.6f : 1f;
            if (to.magnitude < 0.08f)
            {
                pathIndex++;
                if (pathIndex > path.Count) { path.Clear(); Arrive(); }
                return;
            }
            Vector3 step = to.normalized * speed * (0.55f + 0.45f * Progress.Scale) * run * Time.deltaTime;
            if (step.magnitude > to.magnitude) step = to;
            transform.position = position + step;
            facing = to.normalized;
            Body.Show(PetPose.Stand, true, run > 1);
        }

        void Arrive()
        {
            if (!house.IsInside(transform.position))
            {
                First("outside", "First trip outside");
                if (using_ != null && using_.OnMap) Journal.Went(using_.Title);
            }
            if (using_ == null || action == null) { idleClock = UnityEngine.Random.Range(3f, 6f); Doing = "Looking around"; return; }
            var face = using_.FacePoint - transform.position;
            face.y = 0;
            if (face.sqrMagnitude > 0.01f) facing = face.normalized;
            if (using_.OnPoint.HasValue && (action.Pose == PetPose.Sleep || action.Pose == PetPose.Bathe || action.Pose == PetPose.Sit))
            {
                transform.position = using_.OnPoint.Value;
                onObject = true;
                if (action.Pose == PetPose.Sleep || action.Pose == PetPose.Sit)
                {
                    // Face the room, not the wall.
                    var outward = house.Center - transform.position;
                    outward.y = 0;
                    if (outward.sqrMagnitude > 0.01f) facing = outward.normalized;
                }
            }
            actionClock = 0.0001f;
            Doing = action.Label;
            Say(action.Line);
        }

        void DoAction()
        {
            actionClock += Time.deltaTime;
            Body.Show(action.Pose, false);
            Needs.Add(action.Need, action.Gain / action.Seconds * Time.deltaTime);
            if (actionClock >= action.Seconds || Needs.Get(action.Need) >= 0.999f)
            {
                var done = action;
                var doneAt = using_;
                Finished?.Invoke(done);
                FinishedAt?.Invoke(doneAt, done);
                Did?.Invoke(done.Label);
                if (done.EnergyCost > 0) Needs.Add(NeedKind.Energy, -done.EnergyCost);
                if (done.Reward > 0) { AddBricks(done.Reward); Says?.Invoke("+" + done.Reward + " bricks!"); First("work", "First day at work"); }
                else AddBricks(2);
                if (done.Label.StartsWith("Hike")) First("hike", "First hike to the top");
                Shape(done);
                Journal.Did(done.Label);
                Grow(done.Xp);
                using_ = null;
                action = null;
                actionClock = 0;
                if (onObject)
                {
                    onObject = false;
                    transform.position = new Vector3(transform.position.x, 0, transform.position.z);
                }
                Body.Bounce();
                idleClock = UnityEngine.Random.Range(2f, 4f);
                Doing = "Looking around";
            }
        }

        /// Free will: pick the object that best fixes the lowest need, or wander.
        void Decide()
        {
            Interactable best = null;
            PetAction bestAction = null;
            float bestScore = 0.9f;
            bool inside = house.IsInside(transform.position);
            foreach (var item in house.Objects)
            {
                if (item == null || house.IsInside(item.UsePoint) != inside) continue;
                float appeal = item.Appeal(Needs, Stage, out var candidate);
                // Personality: a curious pet drifts to books, a playful one to toys.
                if (candidate != null && Progress.Character.HasValue && Personality.TraitFor(candidate, false) == Progress.Character) appeal *= 1.35f;
                float distance = Vector3.Distance(transform.position, item.UsePoint);
                float score = appeal - distance * 0.08f;
                if (candidate != null && score > bestScore) { bestScore = score; best = item; bestAction = candidate; }
            }
            if (best != null)
            {
                Use(best, bestAction);
                return;
            }
            // Wander somewhere nearby: around the house when home, a few steps when out.
            for (int tries = 0; tries < 10; tries++)
            {
                var here = HouseGrid.ToCell(transform.position);
                var cell = inside ? house.RandomRoomCell() : here + new Vector2Int(UnityEngine.Random.Range(-4, 5), UnityEngine.Random.Range(-4, 5));
                if (house.Grid.Walkable(cell) && house.IsInside(HouseGrid.ToWorld(cell)) == inside)
                {
                    SetPath(HouseGrid.ToWorld(cell));
                    Doing = "Exploring";
                    break;
                }
            }
            idleClock = UnityEngine.Random.Range(4f, 8f);
        }

        static string Complaint(NeedKind kind)
        {
            switch (kind)
            {
                case NeedKind.Hunger: return "My tummy is rumbling...";
                case NeedKind.Energy: return "*yawn* So sleepy.";
                case NeedKind.Fun: return "I'm bored! Play with me?";
                case NeedKind.Hygiene: return "I feel a bit stinky.";
                case NeedKind.Social: return "Can I have a hug?";
                default: return "I want to get comfy.";
            }
        }

        // ---------- Saving ----------

        [Serializable]
        class SaveData
        {
            public Needs needs;
            public Progress progress;
            public string name;
            public float x, z;
            public long savedTicks;
        }

        void Load()
        {
            var json = PlayerPrefs.GetString(SaveKey, "");
            if (string.IsNullOrEmpty(json)) return;
            try
            {
                var data = JsonUtility.FromJson<SaveData>(json);
                if (data.needs != null) Needs = data.needs;
                if (data.progress != null) Progress = data.progress;
                if (Progress.firsts == null) Progress.firsts = new List<string>();
                if (Progress.outfits == null) Progress.outfits = new List<string>();
                if (Progress.notesRead == null) Progress.notesRead = new List<string>();
                if (Progress.outfit == null) Progress.outfit = "";
                if (Progress.wishes == null) Progress.wishes = new List<Goals.Wish>();
                if (Progress.wishesDone == null) Progress.wishesDone = new List<string>();
                if (Progress.collection == null) Progress.collection = new List<string>();
                if (Progress.dreamsDone == null) Progress.dreamsDone = new List<string>();
                if (Progress.plots == null) Progress.plots = new List<PlotState>();
                if (Progress.bag == null) Progress.bag = new List<string>();
                if (Progress.pantry == null) Progress.pantry = new List<string>();
                if (Progress.toys == null) Progress.toys = new List<string>();
                if (Progress.friends == null) Progress.friends = new List<Friendship>();
                if (Progress.folks == null) Progress.folks = new List<Friendship>();
                if (Progress.ribbons == null) Progress.ribbons = new List<string>();
                if (Progress.kid == null) Progress.kid = "";
                if (Progress.theme == null) Progress.theme = "";
                if (Progress.streakDay == null) Progress.streakDay = "";
                if (Progress.weekId == null) Progress.weekId = "";
                if (Progress.weekly == null) Progress.weekly = "";
                if (Progress.jobs == null) Progress.jobs = new List<BuildJob>();
                if (Progress.bots < 1) Progress.bots = 1;
                if (Progress.chapter < 1) Progress.chapter = 1;
                if (Progress.career == null) Progress.career = "";
                if (Progress.lastShift == null) Progress.lastShift = "";
                if (Progress.lastGift == null) Progress.lastGift = "";
                if (!string.IsNullOrEmpty(data.name)) Name = data.name;
                var cell = HouseGrid.ToCell(new Vector3(data.x, 0, data.z));
                if (house.Grid.Walkable(cell) && house.IsInside(new Vector3(data.x, 0, data.z))) transform.position = new Vector3(data.x, 0, data.z);
                // While you were away, needs dropped a little, but never below a third.
                float away = Mathf.Clamp((DateTime.UtcNow.Ticks - data.savedTicks) / (float)TimeSpan.TicksPerSecond, 0, 8 * 3600);
                Needs.Tick(away * 0.25f);
                foreach (var kind in Needs.All) Needs.Set(kind, Mathf.Max(Needs.Get(kind), 0.33f));
            }
            catch (Exception error)
            {
                Debug.LogWarning("[PocketPet] Save could not be read: " + error.Message);
            }
        }

        public void Save()
        {
            var data = new SaveData { needs = Needs, progress = Progress, name = Name, x = transform.position.x, z = transform.position.z, savedTicks = DateTime.UtcNow.Ticks };
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(data));
            Journal?.Save();
            PlayerPrefs.Save();
        }

        void OnApplicationPause(bool paused) { if (paused) Save(); }
        void OnApplicationQuit() => Save();
    }
}

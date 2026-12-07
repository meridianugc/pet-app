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

        const string SaveKey = "pocketpet.pet.v2";

        public static Pet Spawn(Transform parent, House house, Vector3 at)
        {
            var go = new GameObject("Pet");
            go.transform.SetParent(parent, false);
            go.transform.position = at;
            var pet = go.AddComponent<Pet>();
            pet.house = house;
            pet.Body = PetBody.Build(go.transform, new[] { "Corgi", "Fox", "ShibaInu", "Shiba", "Cat", "Dog", "Pug", "Husky" }, 0.75f);
            pet.Load();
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
                case "Hug": Needs.Add(NeedKind.Social, 0.25f); Needs.Add(NeedKind.Comfort, 0.1f); Say("I love you!"); break;
            }
            idleClock = 3f;
            Doing = "Feeling loved";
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

        void Say(string line) => Says?.Invoke(line);

        // ---------- Every frame ----------

        void Update()
        {
            Needs.Tick(Time.deltaTime, action != null && actionClock > 0 ? action.Need : (NeedKind?)null);

            if (path.Count > 0 && pathIndex < path.Count + 1)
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
                idleClock -= Time.deltaTime;
                if (idleClock <= 0) Decide();
            }

            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(facing), Time.deltaTime * 8);

            chatterClock -= Time.deltaTime;
            if (chatterClock <= 0)
            {
                chatterClock = UnityEngine.Random.Range(14f, 24f);
                var low = Needs.Lowest;
                if (Needs.Get(low) < 0.35f) Say(Complaint(low));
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
            Vector3 step = to.normalized * speed * run * Time.deltaTime;
            if (step.magnitude > to.magnitude) step = to;
            transform.position = position + step;
            facing = to.normalized;
            Body.Show(PetPose.Stand, true, run > 1);
        }

        void Arrive()
        {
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
                Finished?.Invoke(done);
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
            foreach (var item in house.Objects)
            {
                float appeal = item.Appeal(Needs, out var candidate);
                float distance = Vector3.Distance(transform.position, item.UsePoint);
                float score = appeal - distance * 0.08f;
                if (candidate != null && score > bestScore) { bestScore = score; best = item; bestAction = candidate; }
            }
            if (best != null)
            {
                Use(best, bestAction);
                return;
            }
            // Wander somewhere nearby in the house.
            for (int tries = 0; tries < 10; tries++)
            {
                var cell = new Vector2Int(UnityEngine.Random.Range(0, house.Grid.Width), UnityEngine.Random.Range(0, house.Grid.Depth));
                if (house.Grid.Walkable(cell))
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
                if (!string.IsNullOrEmpty(data.name)) Name = data.name;
                var cell = HouseGrid.ToCell(new Vector3(data.x, 0, data.z));
                if (house.Grid.Walkable(cell)) transform.position = new Vector3(data.x, 0, data.z);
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
            var data = new SaveData { needs = Needs, name = Name, x = transform.position.x, z = transform.position.z, savedTicks = DateTime.UtcNow.Ticks };
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(data));
            PlayerPrefs.Save();
        }

        void OnApplicationPause(bool paused) { if (paused) Save(); }
        void OnApplicationQuit() => Save();
    }
}

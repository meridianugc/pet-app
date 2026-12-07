using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Life chapters. Once Mochi is all grown up, it can adopt a little one from the
    /// Little Paws home in town. The little one follows Mochi everywhere, needs feeding
    /// and play, and grows up too: chapter two of the story.
    public class Family : MonoBehaviour
    {
        public class Baby { public string Id, Name, Species, Fur, Belly, Pitch; }

        public static readonly List<Baby> Babies = new List<Baby>
        {
            new Baby { Id = "bean", Name = "Bean", Species = "pup", Fur = "#E8C49A", Belly = "#FFF3E2", Pitch = "a sleepy pup who loves cuddles" },
            new Baby { Id = "sprout", Name = "Sprout", Species = "bunny", Fur = "#BFE3B4", Belly = "#F4FFF0", Pitch = "a giggly bunny who loves to hop" },
            new Baby { Id = "nova", Name = "Nova", Species = "kitty", Fur = "#B9C6F2", Belly = "#F1F4FF", Pitch = "a curious kitty who loves stars" },
        };

        public static readonly string[] Chapters = { "", "Chapter 1: Growing up", "Chapter 2: A family of two" };

        Pet pet;
        GameHud hud;
        House house;
        public Interactable Center;   // the Little Paws adoption home
        public Interactable KidSpot;  // tap the little one to care for it
        PetBody kidBody;
        readonly List<Vector3> trail = new List<Vector3>();
        float cryClock = 30;
        float decayClock;

        Progress P => pet.Progress;
        public bool HasKid => !string.IsNullOrEmpty(P.kid);
        public Baby Kid => Babies.Find(b => b.Id == P.kid);
        public LifeStage KidStage => P.kidLevel >= 10 ? LifeStage.Adult : P.kidLevel >= 7 ? LifeStage.Teen : P.kidLevel >= 4 ? LifeStage.Kid : LifeStage.Baby;

        public static Family Build(Transform parent, Pet pet, GameHud hud, House house, Interactable center)
        {
            var go = new GameObject("Family");
            go.transform.SetParent(parent, false);
            var f = go.AddComponent<Family>();
            f.pet = pet; f.hud = hud; f.house = house; f.Center = center;
            if (f.HasKid) f.SpawnKid();
            return f;
        }

        // ---------- The adoption home ----------

        public void Prepare(Interactable item)
        {
            if (item == Center)
            {
                Center.Actions.Clear();
                if (HasKid)
                    Center.Add("Visit with " + Kid.Name, NeedKind.Social, 0.3f, 5, PetPose.Sit, "This is where we met!").With(xp: 3);
                else if (pet.Stage < LifeStage.Adult)
                    Center.Add("Visit the little ones", NeedKind.Social, 0.3f, 6, PetPose.Sit, "So tiny and cute!").With(xp: 4);
                else
                    foreach (var b in Babies)
                        Center.Add("Adopt " + b.Name + " the " + b.Species, NeedKind.Social, 0.5f, 4, PetPose.Sit, "Hi little " + b.Name + "...").With(xp: 0);
            }
            if (item == KidSpot) PrepareKid();
        }

        void PrepareKid()
        {
            KidSpot.Actions.Clear();
            var stage = KidStage;
            string n = Kid.Name;
            if (stage == LifeStage.Baby)
            {
                KidSpot.Add("Give " + n + " a bottle", NeedKind.Social, 0.1f, 4, PetPose.Sit, "Here you go, little one.").With(xp: 2);
                KidSpot.Add("Rock " + n + " to sleep", NeedKind.Comfort, 0.1f, 5, PetPose.Sit, "Shh, shh...").With(xp: 2);
                KidSpot.Add("Play peekaboo", NeedKind.Fun, 0.2f, 3, PetPose.Play, "Peekaboo!").With(xp: 2);
            }
            else
            {
                KidSpot.Add("Share a meal with " + n, NeedKind.Hunger, 0.2f, 5, PetPose.Eat, "Eat your veggies!").With(xp: 2);
                KidSpot.Add("Play catch with " + n, NeedKind.Fun, 0.3f, 5, PetPose.Play, "Catch!").With(xp: 2, energy: 0.05f);
                KidSpot.Add("Read " + n + " a story", NeedKind.Comfort, 0.15f, 6, PetPose.Read, "Once upon a time...").With(xp: 2);
                if (stage >= LifeStage.Kid) KidSpot.Add("Help with homework", NeedKind.Social, 0.1f, 6, PetPose.Read, "Let's figure it out!").With(xp: 3);
            }
        }

        public bool Finish(Interactable item, PetAction action)
        {
            if (item == null) return false;
            if (item == Center && action.Label.StartsWith("Adopt "))
            {
                var baby = Babies.Find(b => action.Label.StartsWith("Adopt " + b.Name));
                if (baby == null || HasKid) return true;
                P.kid = baby.Id;
                P.kidLevel = 1; P.kidXp = 0; P.kidFed = 0.8f; P.kidFun = 0.8f;
                P.chapter = 2;
                SpawnKid();
                pet.First("adopted", "Adopted " + baby.Name + " the " + baby.Species + "!");
                pet.First("chapter-2", "Started chapter 2: a family of two");
                hud.ShowToast("Welcome home, " + baby.Name + "! " + pet.Name + " adopted " + baby.Pitch + ".\n\nChapter 2 begins. Tap " + baby.Name + " to feed, rock and play.");
                hud.Say(Voice.Speak(pet.Stage, "I'll take good care of you, " + baby.Name + "!"));
                pet.Save();
                return true;
            }
            if (item == KidSpot && HasKid)
            {
                string l = action.Label;
                if (l.Contains("bottle") || l.Contains("meal")) P.kidFed = Mathf.Min(1, P.kidFed + 0.5f);
                else P.kidFun = Mathf.Min(1, P.kidFun + 0.4f);
                kidBody.Bounce();
                if (l.Contains("homework")) pet.Practice(Skill.Smarts, 2);
                if (l.Contains("story")) pet.Practice(Skill.Creativity, 2);
                KidGrow(l.Contains("homework") ? 8 : 6);
                pet.Save();
                return true;
            }
            return false;
        }

        void KidGrow(int xp)
        {
            var before = KidStage;
            P.kidXp += xp;
            int needed = 20 + P.kidLevel * 6;
            if (P.kidXp < needed || P.kidLevel >= 10) return;
            P.kidXp -= needed;
            P.kidLevel++;
            var after = KidStage;
            string n = Kid.Name;
            if (after != before)
            {
                string[] stageNames = { "baby", "kid", "teen", "grown-up" };
                hud.ShowToast(n + " grew into a " + stageNames[(int)after] + "!");
                pet.First("kid-" + after, n + " grew into a " + stageNames[(int)after]);
                if (after == LifeStage.Adult) hud.ShowToast(n + " is all grown up. " + pet.Name + " is so proud!");
                Resize();
            }
            else hud.ShowToast(n + " reached level " + P.kidLevel + "!");
            if (P.kidLevel == 2) pet.First("kid-word", n + " said their first word: \"" + pet.Name + "!\"");
        }

        // ---------- The little one ----------

        void SpawnKid()
        {
            var baby = Kid;
            if (baby == null) return;
            if (KidSpot != null) Destroy(KidSpot.gameObject);
            var go = new GameObject("Little one");
            go.transform.SetParent(transform, false);
            go.transform.position = pet.transform.position - pet.transform.forward * 1.2f;
            kidBody = PetBody.Build(go.transform, new[] { baby.Species == "pup" ? "ShibaInu" : "LittleOne" }, 0.5f, baby.Fur, baby.Belly, 0);
            Resize();
            var collider = go.AddComponent<BoxCollider>();
            collider.center = new Vector3(0, 0.3f, 0);
            collider.size = new Vector3(0.8f, 0.6f, 0.8f);
            KidSpot = go.AddComponent<Interactable>();
            KidSpot.Title = baby.Name;
            KidSpot.Autonomous = false;
            house.Objects.Add(KidSpot);
            trail.Clear();
        }

        void Resize()
        {
            if (kidBody == null) return;
            float s = KidStage == LifeStage.Baby ? 0.55f : KidStage == LifeStage.Kid ? 0.75f : KidStage == LifeStage.Teen ? 0.9f : 1f;
            kidBody.transform.localScale = Vector3.one * s;
        }

        void Update()
        {
            if (KidSpot == null || !HasKid) return;
            var kid = KidSpot.transform;
            // Follow Mochi's footsteps so the little one never walks through walls.
            var here = pet.transform.position;
            if (trail.Count == 0 || Vector3.Distance(trail[trail.Count - 1], here) > 0.25f) trail.Add(here);
            if (trail.Count > 400) trail.RemoveRange(0, trail.Count - 400);
            float gap = Vector3.Distance(kid.position, here);
            bool moving = false;
            if (gap > 1.3f && trail.Count > 0)
            {
                // Head for the oldest breadcrumb that is still ahead.
                while (trail.Count > 1 && Vector3.Distance(kid.position, trail[0]) < 0.2f) trail.RemoveAt(0);
                if (gap > 25f) { kid.position = here - pet.transform.forward * 1.2f; trail.Clear(); }
                else
                {
                    var to = trail[0] - kid.position; to.y = 0;
                    float speed = gap > 4 ? 3.2f : 1.6f;
                    kid.position += to.normalized * Mathf.Min(to.magnitude, speed * Time.deltaTime);
                    if (to.sqrMagnitude > 0.001f) kid.rotation = Quaternion.Slerp(kid.rotation, Quaternion.LookRotation(to), Time.deltaTime * 8);
                    moving = true;
                }
            }
            else
            {
                var look = here - kid.position; look.y = 0;
                if (look.sqrMagnitude > 0.01f) kid.rotation = Quaternion.Slerp(kid.rotation, Quaternion.LookRotation(look), Time.deltaTime * 4);
            }
            kidBody.Show(P.kidFed < 0.2f ? PetPose.Sit : PetPose.Stand, moving, gap > 4);
            KidSpot.FacePoint = kid.position;
            KidSpot.UsePoint = kid.position + kid.forward * 0.9f;

            // Needs slowly drop; the little one fusses when hungry or bored.
            decayClock += Time.deltaTime;
            if (decayClock > 10)
            {
                decayClock = 0;
                P.kidFed = Mathf.Max(0, P.kidFed - 0.008f);
                P.kidFun = Mathf.Max(0, P.kidFun - 0.01f);
            }
            cryClock -= Time.deltaTime;
            if (cryClock < 0)
            {
                cryClock = 90;
                if (P.kidFed < 0.3f) hud.ShowToast(Kid.Name + " is hungry! Tap " + Kid.Name + " to " + (KidStage == LifeStage.Baby ? "give a bottle." : "share a meal."));
                else if (P.kidFun < 0.3f) hud.ShowToast(Kid.Name + " is bored. Time to play!");
            }
        }

        public string Status()
        {
            if (!HasKid) return pet.Stage < LifeStage.Adult ? "Grow up to start chapter 2" : "Visit Little Paws in town to adopt";
            string[] stageNames = { "Baby", "Kid", "Teen", "Grown-up" };
            return Kid.Name + " the " + Kid.Species + ": " + stageNames[(int)KidStage] + ", level " + P.kidLevel;
        }
    }
}

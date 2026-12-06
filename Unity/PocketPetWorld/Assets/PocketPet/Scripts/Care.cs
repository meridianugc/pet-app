using UnityEngine;

namespace PocketPet
{
    public enum Tool { Hand, Bottle, Diaper, Cloth }

    /// Turns touches into care. With the hand you tickle, pat, cuddle and rock.
    /// Pick up the bottle, a fresh diaper or a cloth from the tray and drag it onto the baby.
    public class Care : MonoBehaviour
    {
        public PetNeeds Needs = new PetNeeds();
        public Tool Tool { get; private set; } = Tool.Hand;

        NewbornPet pet;
        Babble babble;
        Firsts firsts;
        Nursery nursery;
        Camera cam;
        Hud hud;
        Transform tray, held, puddle, bubble, bubbleIcon;
        Transform bottleModel, diaperModel, clothModel;
        Need shownNeed = Need.None;
        Vector3 lastPoint;
        bool touching, touchOnPet;
        float strokeDistance, strokeTime, swayDirection, swayCount, swayClock;
        float sinceFeed = 99, cryClock, babbleClock = 3, saveClock;
        int patCount;
        Vector3 rockOffset;
        float rockPhase;

        const string SaveKey = "pocketpet.newborn.v1";

        public void Init(NewbornPet pet, Babble babble, Firsts firsts, Nursery nursery, Camera cam, Hud hud)
        {
            this.pet = pet;
            this.babble = babble;
            this.firsts = firsts;
            this.nursery = nursery;
            this.cam = cam;
            this.hud = hud;
            Load();
            BuildTray();
            BuildBubble();
            BuildPuddle();
            hud.ToolPicked += Pick;
        }

        // ---------- Saving ----------

        void Load()
        {
            string json = PlayerPrefs.GetString(SaveKey, "");
            if (!string.IsNullOrEmpty(json))
            {
                try { JsonUtility.FromJsonOverwrite(json, Needs); } catch { Needs = new PetNeeds(); }
                // Catch up on time away, but never let a newborn get worse than fussy while you were gone.
                long saved = long.Parse(PlayerPrefs.GetString(SaveKey + ".time", "0"));
                if (saved > 0)
                {
                    float away = Mathf.Min((float)(System.DateTime.UtcNow.Ticks - saved) / System.TimeSpan.TicksPerSecond, 6 * 3600);
                    Needs.Tick(away);
                    Needs.hunger = Mathf.Min(Needs.hunger, 0.75f);
                    Needs.diaper = Mathf.Min(Needs.diaper, 0.75f);
                    Needs.sleepy = Mathf.Min(Needs.sleepy, 0.75f);
                    Needs.lonely = Mathf.Min(Needs.lonely, 0.75f);
                }
            }
        }

        void Save()
        {
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(Needs));
            PlayerPrefs.SetString(SaveKey + ".time", System.DateTime.UtcNow.Ticks.ToString());
            PlayerPrefs.Save();
            NativeBridge.Send("needs", JsonUtility.ToJson(Needs));
        }

        void OnApplicationPause(bool paused) { if (paused) Save(); }
        void OnApplicationQuit() => Save();

        // ---------- Props ----------

        void BuildTray()
        {
            tray = new GameObject("Tray").transform;
            tray.SetParent(transform, false);
            bottleModel = BottleModel(tray);
            diaperModel = DiaperModel(tray);
            clothModel = ClothModel(tray);
            foreach (var model in new[] { bottleModel, diaperModel, clothModel }) model.gameObject.SetActive(false);
        }

        static Transform BottleModel(Transform parent)
        {
            var root = new GameObject("Bottle").transform;
            root.SetParent(parent, false);
            Shapes.Pill(root, new Vector3(0, 0, 0), new Vector3(0.28f, 0.3f, 0.28f), Shapes.Mat(new Color(0.95f, 0.97f, 1f), 0.9f), "Glass");
            Shapes.Pill(root, new Vector3(0, -0.06f, 0), new Vector3(0.24f, 0.22f, 0.24f), Shapes.Mat(Shapes.Hex("#FFFBF2"), 0.6f), "Milk");
            Shapes.Cylinder(root, new Vector3(0, 0.3f, 0), new Vector3(0.3f, 0.04f, 0.3f), Shapes.Mat(Shapes.Hex("#9FD3FF"), 0.6f), "Ring");
            Shapes.Ball(root, new Vector3(0, 0.4f, 0), 0.16f, Shapes.Mat(Shapes.Hex("#FFD3A8"), 0.5f), "Nipple");
            return root;
        }

        static Transform DiaperModel(Transform parent)
        {
            var root = new GameObject("Diaper").transform;
            root.SetParent(parent, false);
            var pad = Shapes.Ball(root, Vector3.zero, 1, Shapes.Mat(Color.white, 0.15f), "Pad").transform;
            pad.localScale = new Vector3(0.46f, 0.22f, 0.36f);
            Shapes.RoundedBox(root, new Vector3(0, 0.05f, 0.17f), new Vector3(0.16f, 0.08f, 0.03f), Shapes.Mat(Shapes.Hex("#BFE3FF"), 0.3f), "Tab");
            Shapes.Ball(root, new Vector3(-0.1f, 0.08f, 0.15f), 0.05f, Shapes.Mat(Shapes.Hex("#FFB3C7"), 0.3f), "Dot");
            Shapes.Ball(root, new Vector3(0.1f, 0.08f, 0.15f), 0.05f, Shapes.Mat(Shapes.Hex("#FFE07A"), 0.3f), "Dot");
            return root;
        }

        static Transform ClothModel(Transform parent)
        {
            var root = new GameObject("Cloth").transform;
            root.SetParent(parent, false);
            var cloth = Shapes.RoundedBox(root, Vector3.zero, new Vector3(0.38f, 0.06f, 0.3f), Shapes.Mat(Shapes.Hex("#A8E6C1"), 0.05f), "Cloth", false, 0.025f).transform;
            cloth.localRotation = Quaternion.Euler(20, 15, 0);
            return root;
        }

        void BuildBubble()
        {
            bubble = new GameObject("NeedBubble").transform;
            bubble.SetParent(pet.transform, false);
            var glass = Shapes.Ball(bubble, Vector3.zero, 0.9f, Shapes.Mat(new Color(1, 1, 1), 0.85f), "Bubble").transform;
            glass.localScale = new Vector3(0.9f, 0.8f, 0.3f);
            Shapes.Ball(bubble, new Vector3(-0.35f, -0.5f, 0), 0.2f, Shapes.Mat(Color.white, 0.85f), "Tail1");
            Shapes.Ball(bubble, new Vector3(-0.5f, -0.72f, 0), 0.11f, Shapes.Mat(Color.white, 0.85f), "Tail2");
            bubble.gameObject.SetActive(false);
        }

        void ShowNeed(Need need)
        {
            if (need == shownNeed) return;
            shownNeed = need;
            if (bubbleIcon != null) Destroy(bubbleIcon.gameObject);
            bubble.gameObject.SetActive(need != Need.None);
            hud.Hint(HintFor(need));
            if (need == Need.None) return;
            bubbleIcon = new GameObject("Icon").transform;
            bubbleIcon.SetParent(bubble, false);
            bubbleIcon.localPosition = new Vector3(0, 0, -0.16f);
            switch (need)
            {
                case Need.Hungry: Instantiate(bottleModel.gameObject, bubbleIcon).SetActive(true); bubbleIcon.localScale = Vector3.one * 1.2f; bubbleIcon.localRotation = Quaternion.Euler(0, 0, -30); break;
                case Need.Diaper: Instantiate(diaperModel.gameObject, bubbleIcon).SetActive(true); bubbleIcon.localScale = Vector3.one * 1.3f; bubbleIcon.localRotation = Quaternion.Euler(-60, 0, 0); break;
                case Need.Messy: Instantiate(clothModel.gameObject, bubbleIcon).SetActive(true); bubbleIcon.localScale = Vector3.one * 1.3f; break;
                case Need.Burp:
                    for (int i = 0; i < 3; i++) Shapes.Ball(bubbleIcon, new Vector3(-0.15f + i * 0.15f, -0.1f + i * 0.12f, 0), 0.12f + i * 0.04f, Shapes.Mat(Shapes.Hex("#BFE3FF"), 0.9f), "Burp");
                    break;
                case Need.Sleepy:
                    var moon = Shapes.Ball(bubbleIcon, Vector3.zero, 0.42f, Shapes.Mat(Shapes.Hex("#FFE07A"), 0.6f), "Moon");
                    Shapes.Ball(bubbleIcon, new Vector3(0.12f, 0.08f, -0.05f), 0.38f, Shapes.Mat(Color.white, 0.85f), "Bite");
                    break;
                case Need.Cuddle:
                    Shapes.Ball(bubbleIcon, new Vector3(-0.08f, 0.04f, 0), 0.22f, Shapes.Mat(Shapes.Hex("#FF7FA0"), 0.6f), "HeartL");
                    Shapes.Ball(bubbleIcon, new Vector3(0.08f, 0.04f, 0), 0.22f, Shapes.Mat(Shapes.Hex("#FF7FA0"), 0.6f), "HeartR");
                    var tip = Shapes.RoundedBox(bubbleIcon, new Vector3(0, -0.08f, 0), Vector3.one * 0.2f, Shapes.Mat(Shapes.Hex("#FF7FA0"), 0.6f), "HeartTip");
                    tip.transform.localRotation = Quaternion.Euler(0, 0, 45);
                    break;
            }
        }

        static string HintFor(Need need)
        {
            switch (need)
            {
                case Need.Hungry: return "Hungry! Pick up the bottle and hold it to the mouth.";
                case Need.Burp: return "Tummy bubbles. Pat the back a few times.";
                case Need.Diaper: return "Stinky! Drag a fresh diaper onto the baby.";
                case Need.Messy: return "Uh oh, spit-up. Wipe it with the cloth.";
                case Need.Sleepy: return "Sleepy. Hold the baby and sway gently side to side.";
                case Need.Cuddle: return "Wants attention. Rub the tummy or boop the nose.";
                default: return "";
            }
        }

        void BuildPuddle()
        {
            puddle = Shapes.Ball(nursery.MatCenter, new Vector3(0.45f, 0.02f, -0.25f), 1, Shapes.Mat(Shapes.Hex("#FFF6DE"), 0.95f), "SpitUp").transform;
            puddle.localScale = new Vector3(0.5f, 0.02f, 0.35f);
            puddle.gameObject.SetActive(false);
        }

        public void Pick(Tool tool)
        {
            Tool = tool;
            hud.SelectTool(tool);
            bottleModel.gameObject.SetActive(tool == Tool.Bottle);
            diaperModel.gameObject.SetActive(tool == Tool.Diaper);
            clothModel.gameObject.SetActive(tool == Tool.Cloth);
            held = tool == Tool.Bottle ? bottleModel : tool == Tool.Diaper ? diaperModel : tool == Tool.Cloth ? clothModel : null;
            if (held != null) held.position = cam.transform.position + cam.transform.forward * 2.2f + Vector3.down * 0.6f;
            babble.Play(Sound.Pop, 0.4f);
        }

        // ---------- Every frame ----------

        void Update()
        {
            Needs.Tick(Time.deltaTime);
            HandleInput();
            UpdateMood();
            UpdateBubble();
            sinceFeed += Time.deltaTime;

            // Feeding too fast without burping can end in spit-up.
            if (Needs.burp > 0.92f && sinceFeed > 3f)
            {
                Needs.Spit();
                babble.Play(Sound.Burp);
                pet.Squish();
            }
            puddle.gameObject.SetActive(Needs.mess > 0.02f);
            if (Needs.mess > 0.02f) puddle.localScale = new Vector3(0.5f, 0.02f, 0.35f) * Mathf.Lerp(0.4f, 1f, Needs.mess);
            pet.SetDiaperDirty(Needs.diaper);
            nursery.SetNight(Needs.asleep);

            // Rocking motion decays back to still.
            rockPhase += Time.deltaTime * 2.2f;
            rockOffset = Vector3.Lerp(rockOffset, Vector3.zero, Time.deltaTime * 1.5f);
            pet.transform.localRotation = Quaternion.Euler(0, 0, rockOffset.x * Mathf.Sin(rockPhase) * 12f);

            saveClock += Time.deltaTime;
            if (saveClock > 20) { saveClock = 0; Save(); }

            // A full night: asleep for a minute of play time without waking.
            if (Needs.asleep && Needs.sleptSeconds > 60 && firsts.Reach(FirstsCatalog.Sleep)) { }
        }

        void UpdateMood()
        {
            var top = Needs.Top;
            if (Needs.asleep) pet.SetMood(Mood.Asleep);
            else if (top != Need.None && Needs.Level(top) >= PetNeeds.Cry) pet.SetMood(Mood.Crying);
            else if (top != Need.None) pet.SetMood(Mood.Fussy);
            else pet.SetMood(Mood.Content);

            // Sounds that match the mood.
            cryClock -= Time.deltaTime;
            babbleClock -= Time.deltaTime;
            if (pet.Mood == Mood.Crying && cryClock <= 0) { babble.Play(Sound.Cry); cryClock = Random.Range(2.2f, 3.5f); }
            else if (pet.Mood == Mood.Fussy && cryClock <= 0) { babble.Play(Sound.Whimper, 0.6f); cryClock = Random.Range(4f, 7f); }
            else if (pet.Mood == Mood.Asleep && cryClock <= 0) { babble.Play(Sound.Snore, 0.35f); cryClock = Random.Range(3f, 4f); }
            else if (pet.Mood == Mood.Content && babbleClock <= 0)
            {
                babble.Play(Random.value < 0.5f ? Sound.Coo : Sound.Babble, 0.6f);
                babbleClock = Random.Range(5f, 10f);
            }

            if (Needs.AllCaredFor && firsts.Reach(FirstsCatalog.Smile)) pet.Smile(4);
        }

        void UpdateBubble()
        {
            ShowNeed(Needs.Top);
            if (!bubble.gameObject.activeSelf) return;
            bubble.localPosition = new Vector3(1.0f, 2.25f + Mathf.Sin(Time.time * 2f) * 0.06f, 0);
            bubble.rotation = Quaternion.LookRotation(bubble.position - cam.transform.position);
            if (bubbleIcon != null) bubbleIcon.localRotation *= Quaternion.Euler(0, Time.deltaTime * 40f, 0);
        }

        // ---------- Touch ----------

        void HandleInput()
        {
            bool down, held_, up;
            Vector2 screen;
            if (Input.touchCount > 0)
            {
                var touch = Input.GetTouch(0);
                screen = touch.position;
                down = touch.phase == TouchPhase.Began;
                up = touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled;
                held_ = !down && !up;
            }
            else
            {
                screen = Input.mousePosition;
                down = Input.GetMouseButtonDown(0);
                up = Input.GetMouseButtonUp(0);
                held_ = Input.GetMouseButton(0) && !down;
            }
            if (hud.IsOverUi(screen) && down) return;

            var ray = cam.ScreenPointToRay(screen);
            bool hitPet = Physics.Raycast(ray, out var hit, 50f) && hit.transform.IsChildOf(pet.transform);

            // A dragged tool floats in front of the finger, a little above the mat.
            if (held != null && (down || held_ || touching))
            {
                Vector3 target = ray.GetPoint(hitPet ? hit.distance - 0.35f : 3.4f);
                held.position = Vector3.Lerp(held.position, target, Time.deltaTime * 18f);
                held.rotation = Quaternion.Slerp(held.rotation, Quaternion.LookRotation(cam.transform.forward) * Quaternion.Euler(Tool == Tool.Bottle ? -60 : 0, 0, 0), Time.deltaTime * 10f);
            }

            if (down)
            {
                touching = true;
                touchOnPet = hitPet;
                strokeDistance = 0;
                strokeTime = 0;
                lastPoint = screen;
                swayCount = 0;
                if (hitPet && Tool == Tool.Hand) Tap(hit);
            }
            else if (held_ && touching)
            {
                Vector2 delta = (Vector2)screen - (Vector2)lastPoint;
                strokeDistance += delta.magnitude;
                strokeTime += Time.deltaTime;
                lastPoint = screen;
                if (Tool == Tool.Hand && touchOnPet) Stroke(delta, hitPet);
                else UseTool(hitPet, hit, ray);
            }
            if (up)
            {
                touching = false;
                if (held != null && Tool != Tool.Hand && !hitPet)
                {
                    // Letting go away from the baby puts the tool back.
                }
            }
            pet.LookAt(touching ? ray.GetPoint(3f) : cam.transform.position);
        }

        void Tap(RaycastHit hit)
        {
            if (Needs.asleep) { babble.Play(Sound.Snore, 0.3f); return; }
            pet.Squish();
            babble.Play(Sound.Pat, 0.5f);
            bool onHead = hit.point.y > pet.Head.position.y - 0.15f;
            if (Needs.burp > 0.05f && !onHead)
            {
                patCount++;
                Needs.Pat(0.12f);
                if (Needs.burp <= 0.05f) { babble.Play(Sound.Burp); pet.Smile(2); patCount = 0; }
                return;
            }
            Needs.Cuddle(0.08f);
            if (onHead && Needs.Top == Need.None)
            {
                pet.Giggle();
                babble.Play(Sound.Giggle);
                firsts.Reach(FirstsCatalog.Giggle);
            }
            else babble.Play(Sound.Coo, 0.5f);
        }

        void Stroke(Vector2 delta, bool overPet)
        {
            if (Needs.asleep) return;
            // Slow, wide side-to-side sways while holding the baby rock it to sleep.
            float side = Mathf.Sign(delta.x);
            if (Mathf.Abs(delta.x) > 2f && side != swayDirection)
            {
                swayDirection = side;
                swayCount++;
                swayClock = 0;
                rockOffset = Vector3.right;
            }
            swayClock += Time.deltaTime;
            float speed = delta.magnitude / Mathf.Max(Time.deltaTime, 0.001f);
            bool gentle = speed < Screen.width * 1.4f;
            if (swayCount >= 6 && gentle && Needs.sleepy > 0.35f)
            {
                if (Needs.Rock(0.2f))
                {
                    babble.Play(Sound.Yawn);
                    hud.Hint("Shh... sleeping. Let it rest.");
                }
                swayCount = 0;
                return;
            }
            // Quick little rubs on the tummy are tickles.
            if (overPet && !gentle && strokeDistance > Screen.width * 0.25f)
            {
                strokeDistance = 0;
                Needs.Cuddle(0.15f);
                if (Needs.Top == Need.None || Needs.Top == Need.Cuddle)
                {
                    pet.Giggle();
                    babble.Play(Sound.Giggle);
                    firsts.Reach(FirstsCatalog.Giggle);
                }
            }
            else if (overPet && strokeDistance > Screen.width * 0.4f)
            {
                strokeDistance = 0;
                Needs.Cuddle(0.1f);
                pet.Smile(1.5f);
            }
        }

        void UseTool(bool hitPet, RaycastHit hit, Ray ray)
        {
            if (held == null) return;
            switch (Tool)
            {
                case Tool.Bottle:
                    float distance = Vector3.Distance(held.position, pet.Mouth.position);
                    if (distance < 0.55f && !Needs.asleep)
                    {
                        if (Needs.Feed(Time.deltaTime * 0.12f))
                        {
                            pet.Feeding();
                            sinceFeed = 0;
                            if (Random.value < Time.deltaTime * 3) babble.Play(Sound.Suck, 0.5f);
                        }
                        else if (Needs.hunger <= 0.02f)
                        {
                            hud.Hint("All full! Time for a burp.");
                            Pick(Tool.Hand);
                        }
                    }
                    break;
                case Tool.Diaper:
                    if (hitPet)
                    {
                        if (Needs.Change())
                        {
                            babble.Play(Sound.Chime, 0.4f);
                            pet.Smile(2);
                            Sparkles.Burst(pet.Belly.position, Shapes.Hex("#BFE3FF"));
                        }
                        else hud.Hint("Still clean for now.");
                        Pick(Tool.Hand);
                    }
                    break;
                case Tool.Cloth:
                    if (Vector3.Distance(held.position, puddle.position) < 0.9f && Needs.mess > 0.01f)
                    {
                        Needs.Wipe(Time.deltaTime * 0.8f);
                        if (Needs.mess <= 0.01f)
                        {
                            babble.Play(Sound.Pop);
                            Sparkles.Burst(puddle.position, Color.white);
                            Pick(Tool.Hand);
                        }
                    }
                    break;
            }
        }
    }

    /// A quick burst of soft sparkles, used when a care action finishes.
    public static class Sparkles
    {
        public static void Burst(Vector3 at, Color color)
        {
            var go = new GameObject("Sparkles");
            go.transform.position = at;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop();
            var main = ps.main;
            main.duration = 0.5f;
            main.loop = false;
            main.startLifetime = 0.9f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.12f);
            main.startColor = color;
            main.gravityModifier = -0.1f;
            main.stopAction = ParticleSystemStopAction.Destroy;
            var emission = ps.emission;
            emission.rateOverTime = 0;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0, 28) });
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.25f;
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, 1, 1, 0));
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = Resources.Load<Material>("PocketPet/Particle") ?? Shapes.Glow(color);
            ps.Play();
        }
    }
}

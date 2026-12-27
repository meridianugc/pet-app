using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace PocketPet
{
    /// Small people: a grown body scaled down looks like a tiny adult, so the head stays big and the legs short.
    [DefaultExecutionOrder(66)]
    public class Smaller : MonoBehaviour
    {
        public float Age = 7; Avatar who; Transform seen, head;
        public static Smaller On(Avatar a, float age) { if (!a.TryGetComponent<Smaller>(out var s)) { s = a.gameObject.AddComponent<Smaller>(); s.who = a; } s.Age = age; a.transform.localScale = Vector3.one * Tall(age); return s; }
        /// About 1.16 m at six, 1.4 at ten, 1.68 at seventeen.
        public static float Tall(float age) => Mathf.Clamp(0.42f + age * 0.0435f - Mathf.Max(0, age - 13) * 0.02f, 0.6f, 1);
        void LateUpdate() { if (who == null || who.Body == null) return; if (seen != who.Body) { seen = who.Body; head = null; foreach (var t in GetComponentsInChildren<Transform>()) if (t.name == "Head") { head = t; break; } } if (head != null) head.localScale = Vector3.one * Mathf.Lerp(1.34f, 1.0f, Mathf.InverseLerp(5, 16, Age)); }
    }

    /// Family. A social worker comes by and looks in the kitchen, and the next day somebody small walks in with a backpack. They grow a year
    /// about every six days. They need rides, they draw what they see, the drawings go on the fridge, and one evening they ask what you really do.
    public partial class Life
    {
        static readonly (string name, string pro, string body, int skin, int hair, int top, int bottom, int age, string line, int[] wear)[] Kids =
        {
            ("Leo", "he", "Casual3_Male", 2, 0, 3, 3, 6, "Knows every dinosaur. Will tell you every dinosaur.", new[] { 3, 5, 2, 4 }),
            ("Ivy", "she", "Casual2_Female", 1, 2, 5, 0, 7, "Doesn't say much at first. Draws all the time.", new[] { 5, 8, 7, 6 }),
            ("Sam", "they", "Casual3_Female", 4, 0, 4, 1, 9, "Fast runner. Asks why. Then asks why again.", new[] { 4, 2, 9, 3 }),
        };
        static readonly (string who, string say, (string, int)[] answers)[] VisitAsks =
        {
            ("Ms. Okafor", "\"What does a normal Tuesday look like in this house?\"", new[] { ("Homework, dinner at six, bed by nine", 2), ("Honestly? We're figuring it out", 1), ("It depends who's after us", -2) }),
            ("Ms. Okafor", "\"And if they wake up at three in the morning, scared?\"", new[] { ("Sit on the floor next to the bed until they're not", 2), ("Leave a light on", 1), ("I'm usually out at three", -2) }),
            ("Ms. Okafor", "\"Is there anything in this home I should know about?\"", new[] { ("The dog thinks he's in charge", 1), ("We lock up what should be locked up", 2), ("Don't open the bookcase", -3) }),
        };
        static readonly (string name, Vector3 at, float from, float to, string icon, string line)[] KidTrips =
        {
            ("school", new Vector3(80, 0, -160), 7.3f, 8.6f, "backpack", "I'm going to miss the bus. I already missed the bus."), ("soccer practice", new Vector3(-92, 0, -40), 16.2f, 17.4f, "volleyball", "Practice! PRACTICE! I can't find my other shoe!"), ("a sleepover", new Vector3(120, 0, -190), 17.8f, 19.4f, "teddy-bear", "I packed snacks for four days. It's one night."),
        };

        string CarHex => string.IsNullOrEmpty(Save.carPaint) ? "#C8322B" : Save.carPaint;
        Avatar kidBody; readonly Housemate kidMate = new Housemate(); Avatar social; readonly Housemate socialMate = new Housemate(); int socialStep, socialScore; float kidSaid, socialWait; int rideOn = -1; float rideTalk; int rideFast; Transform kidPack; bool kidScene, kidAway; int kidAwayDay = -1;

        (string name, string pro, string body, int skin, int hair, int top, int bottom, int age, string line, int[] wear) Kid => Kids[Mathf.Clamp(L.kidLook, 0, Kids.Length - 1)];
        internal float KidAge => Kid.age + Mathf.Min(11, Mathf.Max(0, Save.day - L.kidDay) / 6f);
        string KidThey => Kid.pro; string KidThem => Kid.pro == "he" ? "him" : Kid.pro == "she" ? "her" : "them";

        // ---------- Asking ----------

        void AskFamily(Townie t) { L.kidAsk = Save.day; L.kidOk = false; Bump(t, 6, 6, "I've had the form filled in since Tuesday. I was waiting for you to say it."); Toast("Somebody from the family office comes by tomorrow at 4 PM. Be home."); Save.Write(); }

        void KidNewDay()
        {
            if (L.kid == "") { if (L.kidOk && L.kidAsk >= 0) Toast("Today's the day. Be home around noon."); return; } if (kidAwayDay != Save.day) kidAway = false; float age = KidAge; if (age % 1 < 0.17f && Save.day > L.kidDay) Toast(L.kid + " is " + (int)age + "! " + (age > 15 ? "And taller than the doorframe marks." : "Mark it on the doorframe."));
            if (Save.day - Mathf.Max(L.drawDay, L.kidDay) >= 3) { L.drawings++; L.drawDay = Save.day; loveStage = null; } bool work = !Weekend(Save.day); int trip = work ? Save.day % 3 == 0 ? 0 : Save.day % 3 == 1 ? 1 : -1 : Save.day % 2 == 0 ? 2 : -1; L.rideDay = trip < 0 ? -1 : Save.day * 4 + trip; rideOn = -1;
        }

        /// Everyone small, and the woman with the clipboard.
        void KidTick(float dt, Vector3 me, Stage? st)
        {
            VisitTick(dt, me, st); if (L.kid == "") { if (L.kidOk && L.kidAsk >= 0 && Save.day > L.kidAsk + 0 && Save.minute >= 12 * 60 && Save.minute < 20 * 60 && st != null && !InCar && !kidScene && !wedOn && !Hud.Busy && social == null) StartCoroutine(Arrives(st.Value)); return; }
            RideTick(dt, me, st); if (rideOn >= 0) return; float h = Save.minute / 60f; bool school = L.kidDay != Save.day && !Weekend(Save.day) && h >= 8.3f && h < 15.4f;
            if (kidScene) return; if (st == null || school || kidAway) { if (kidBody != null && (st == null || !Seen(kidBody.transform.position))) DropKid(); return; } var s = st.Value; bool fresh = kidBody == null;
            if (fresh || kidMate.Grid != s.G) { NeedKid(s.Root); kidMate.A = kidBody; kidMate.Grid = s.G; kidMate.Do = HomeDo.None; } if (Scared.On(kidBody)) return;
            var does = h >= 20.6f || h < 6.8f ? HomeDo.Bed : h < 8 ? HomeDo.Eat : h >= 18.4f && h < 19.4f ? HomeDo.Eat : h < 16.6f && h > 15.4f ? HomeDo.Draw : ((int)(Now / 45) % 3) switch { 0 => HomeDo.Draw, 1 => HomeDo.Play, _ => HomeDo.Sofa };
            if (kidMate.Do != does) { GetUp(kidMate); bool first = kidMate.Do == HomeDo.None; kidMate.Do = does; if (does == HomeDo.Bed) { if (kidBed == Vector3.zero) { does = HomeDo.Sofa; Give(kidMate, s, does, -0.55f); } else { kidMate.At = null; Aim(kidMate, s, kidBed, kidBedYaw, 0, true); } } else if (does == HomeDo.Play) { kidMate.At = null; Aim(kidMate, s, kidRug == Vector3.zero ? s.Of("sofa").Stand : kidRug, 0, 0, false); } else if (does == HomeDo.Eat) { Give(kidMate, s, HomeDo.Draw); } else Give(kidMate, s, does, does == HomeDo.Sofa ? -0.62f : 0); if (first) { kidBody.transform.position = kidMate.Goal; Settle(kidMate); } }
            Steps(kidMate, dt, me); float near = Flat(kidBody.transform.position - me).magnitude; if (kidMate.There && kidMate.Do == HomeDo.Play && !kidBody.Limp) { if (HandsOf(kidBody).Now != PocketPet.Gesture.Kind.Push) { WoundPose.On(kidBody).Now = WoundPose.Shape.Kneel; WoundPose.On(kidBody).Speed = 3; HandsOf(kidBody).Set(PocketPet.Gesture.Kind.Push, kidRug + new Vector3(0, 0.12f, 0.35f)); } HandsOf(kidBody).At = kidRug + new Vector3(Mathf.Sin(Time.time * 1.3f) * 0.22f, 0.10f, 0.34f); if (kidCar != null) kidCar.position = kidRug + new Vector3(Mathf.Sin(Time.time * 1.3f) * 0.22f, 0.012f, 0.36f); } else if (WoundPose.On(kidBody).Now != WoundPose.Shape.None) WoundPose.Off(kidBody);
            kidBody.LookAt = near < 3.2f && does != HomeDo.Bed && kidMate.Do != HomeDo.Draw ? You.Head : (Vector3?)null; if (InCar || does == HomeDo.Bed && h > 21.2f) return;
            // The question comes once, in the evening, when it's just the two of you.
            bool shady = Save.arrests > 0 || Save.dealSales > 20 || Save.dirty + Save.safeCash > 20000 || SC != null && SC.times > 0; if (L.askDay < 0 && shady && Save.day - L.kidDay >= 5 && h >= 19.4f && h < 21 && near < 2.6f && !Hud.Busy && You.Current == null) { StartCoroutine(TheQuestion()); return; }
            if (near < 1.5f && does != HomeDo.Bed && You.Current == null && !Hud.Busy && !jobButtonUp) JobButton("hugging-face", () => StartCoroutine(KidHug()), 0, Hud.Gold); if (near < 4.5f && kidMate.There && kidSaid < Time.time && does != HomeDo.Bed) { kidSaid = Time.time + 48; NpcLine(kidBody, KidTalk(), 3.4f); }
        }

        void NeedKid(Transform root) { if (kidBody == null) { var k = Kid; kidBody = Avatar.Spawn(transform, k.body, k.skin, k.hair, k.wear[Save.day % 4], k.bottom, k.name); kidBody.AutoLook = false; } Smaller.On(kidBody, KidAge); kidBody.gameObject.SetActive(true); }
        void DropKid() { GetUp(kidMate); if (kidBody != null) Destroy(kidBody.gameObject); kidBody = null; kidMate.A = null; kidMate.Do = HomeDo.None; kidMate.Grid = null; }

        string KidTalk()
        {
            float a = KidAge; var love = Love; if (L.kidKnows == 0 && UnityEngine.Random.value < 0.3f) return "I didn't tell anyone. I said you're a consultant. Nobody asked what that is."; if (a > 13) return Pick(new[] { "Fine.", "Can I drive the red one? I'm basically sixteen.", "You're so embarrassing. Can I have twenty dollars?", "Did you know there's a radio show about you? It's not GOOD about you." });
            return Pick(new[] { "Did you know an ankylosaurus had a hammer for a tail? For HITTING.", "Mochi ate my homework. Really. Look at him.", "Can we have pancakes? For dinner? For always?", "I counted your cars. Then I ran out of fingers.", love != null ? love.P.First + " snores. You also snore. I made a recording." : "You snore. I made a recording.", "Why is there a door behind the bookcase?" });
        }

        IEnumerator KidHug()
        {
            if (kidScene) yield break; kidScene = true; ShowScoreButton(null); You.ResetAll(); GetUp(kidMate); WoundPose.Off(kidBody); var way = Flat(You.transform.position - kidBody.transform.position); if (way.sqrMagnitude < 0.01f) way = Vector3.forward; way.Normalize(); You.transform.rotation = Quaternion.LookRotation(-way); var pose = WoundPose.On(You.Look); pose.Bad = 1; pose.Speed = 3; pose.Now = WoundPose.Shape.Knee; var from = kidBody.transform.position; var close = Flat(You.transform.position) - way * 0.36f; close.y = from.y; kidBody.Play("walk", false, true);
            yield return Over(2.6f, x => { kidBody.transform.position = Vector3.Lerp(from, close, x * 3); kidBody.transform.rotation = Quaternion.LookRotation(way); if (x > 0.33f) { kidBody.Play("idle", false, true); HandsOf(You.Look).Set(PocketPet.Gesture.Kind.Shake, kidBody.transform.position + Vector3.up * 0.8f, false); HandsOf(kidBody).Set(PocketPet.Gesture.Kind.Shake, You.transform.position + Vector3.up * 0.95f, false); } }); HandsOf(You.Look).Set(PocketPet.Gesture.Kind.None); HandsOf(kidBody).Set(PocketPet.Gesture.Kind.None); pose.Now = WoundPose.Shape.None; Burst(kidBody.transform.position + Vector3.up * 1.2f, Hud.Gold); if (hugDay != Save.day) { hugDay = Save.day; Save[Need.Social] = Mathf.Min(100, Save[Need.Social] + 25); Save[Need.Fun] = Mathf.Min(100, Save[Need.Fun] + 12); L.trust = Mathf.Min(100, L.trust + 1); } yield return new WaitForSeconds(0.5f); kidMate.Do = HomeDo.None; kidScene = false;
        }
        int hugDay = -1;

        // ---------- The visit ----------

        void VisitTick(float dt, Vector3 me, Stage? st)
        {
            if (L.kid != "" || L.kidOk || L.kidAsk < 0) { if (social != null) Destroy(social.gameObject); return; } bool due = Save.day > L.kidAsk && Save.minute >= 16 * 60 && Save.minute < 20 * 60; if (!due || st == null || InCar) { if (social != null && st == null) { Destroy(social.gameObject); social = null; socialStep = 0; } return; } var s = st.Value;
            if (social == null) { if (wedOn || Hud.Busy) return; social = Avatar.Spawn(transform, "Suit_Female", 5, 0, 10, 0, "Ms. Okafor"); social.AutoLook = false; social.transform.position = s.Door; socialMate.A = social; socialMate.Grid = s.G; socialStep = 0; socialScore = 0; socialMate.Do = HomeDo.Stand; socialWait = 0; HandsOf(social).Set(PocketPet.Gesture.Kind.Clipboard); Sfx("impactBell_heavy_000", 0.55f); NpcLine(social, "Hello! Ms. Okafor, from the family office. Don't tidy. I like to see it not tidy.", 4); var th = s.Of("fridge"); socialMate.At = null; if (th != null) Aim(socialMate, s, th.Stand, th.Face, 0, false); return; }
            if (kidScene) return; Steps(socialMate, dt, me); if (!socialMate.There) return; if (HandsOf(social).Now != PocketPet.Gesture.Kind.Clipboard) HandsOf(social).Set(PocketPet.Gesture.Kind.Clipboard); float near = Flat(me - social.transform.position).magnitude; if ((socialWait += dt) < 2.4f) return;
            if (near > 4 || Hud.Busy) { if (socialWait > 14) { socialWait = 2.4f; NpcLine(social, "Come and stand with me a minute?", 2.4f); } return; }
            kidScene = true; StartCoroutine(Ask(s));
        }

        IEnumerator Ask(Stage s)
        {
            var q = VisitAsks[Mathf.Min(socialStep, 2)]; if (socialStep == 0) { if (Save.dealStock != null) { int held = 0; foreach (int n in Save.dealStock) held += n; if (held > 0) { NpcLine(social, "Hm. That's a lot of small bags. Baking?", 3); socialScore--; yield return new WaitForSeconds(3); } } if (L.ateDay >= Save.day - 1) { NpcLine(social, "Leftovers. Real ones. Good sign.", 2.6f); socialScore++; yield return new WaitForSeconds(2.6f); } }
            var to = Flat(You.transform.position - social.transform.position); social.transform.rotation = Quaternion.LookRotation(to + Vector3.forward * 1e-4f); social.LookAt = You.Head; Voice.Of(social, q.say.Trim('"'), MePos); int got = -9; Decide(new Careers.Choice { Title = q.who, Text = q.say, Options = q.answers }, x => got = x, true); float w = 0; while (got == -9) { w += Time.unscaledDeltaTime; if (Shooting && w > 3) { Hud.Dial?.Close(); Hud.CloseModal(); got = 2; } yield return null; }
            socialScore += got; NpcLine(social, got >= 2 ? "Good. That's good." : got >= 1 ? "Honest. I'll write honest." : "...I'll just write that down.", 2.6f); yield return new WaitForSeconds(2.4f); social.LookAt = null; socialStep++; socialWait = 0;
            if (socialStep < 3) { var th = s.Of(socialStep == 1 ? "bed" : "sofa"); if (th != null) Aim(socialMate, s, th.Stand, th.Face + 160, 0, false); kidScene = false; yield break; }
            if (socialScore >= 3) { NpcLine(social, "I've done this for twenty-two years. There are three I'd like you to meet.", 4); yield return new WaitForSeconds(3.4f); PickKid(s); }
            else { NpcLine(social, "Not yet. Not no. Not yet. Cook a few dinners. I'll come back.", 4); yield return new WaitForSeconds(3); L.kidAsk = Save.day + 2; SocialLeaves(s); }
        }

        void PickKid(Stage s)
        {
            var items = new List<RadialDial.Item>(); for (int i = 0; i < Kids.Length; i++) { int n = i; var k = Kids[i]; items.Add(new RadialDial.Item { Label = k.name + ", " + k.age, Sub = k.line, Model = p => { var a = Avatar.Spawn(p, k.body, k.skin, k.hair, k.top, k.bottom, k.name); Smaller.On(a, k.age); a.transform.localRotation = Quaternion.Euler(0, 180, 0); return a.gameObject; }, ModelKey = "kid" + n, Pick = () => { L.kidLook = n; L.kidOk = true; L.kidAsk = Save.day; Toast(k.name + " comes home tomorrow around noon."); NpcLine(social, "Get a night-light. Trust me. Tomorrow, then.", 3.4f); Save.Write(); SocialLeaves(s); } }); }
            Hud.OpenDial("Who's waiting", items, new RadialDial.Options { Icon = "teddy-bear", Confirm = true, MustPick = true });
        }

        void SocialLeaves(Stage s) { socialMate.At = null; Aim(socialMate, s, s.Door, 180, 0, false); StartCoroutine(Go()); IEnumerator Go() { for (float t = 0; t < 14 && social != null && !socialMate.There; t += Time.deltaTime) { Steps(socialMate, Time.deltaTime, You.transform.position); yield return null; } if (social != null) Destroy(social.gameObject); social = null; socialStep = 0; kidScene = false; } }

        // ---------- The first day ----------

        IEnumerator Arrives(Stage s)
        {
            kidScene = true; L.kid = Kid.name; L.kidDay = Save.day; L.drawDay = Save.day; L.askDay = -1; L.kidKnows = -1; Sfx("impactBell_heavy_000", 0.55f); Hud.Say("Somebody's at the door.", Hud.Gold, 3); DressHome(s); NeedKid(s.Root); Pack(true); kidMate.A = kidBody; kidMate.Grid = s.G; kidMate.Do = HomeDo.Stand; kidMate.At = null; kidBody.transform.position = s.Door; var th = s.Of("sofa"); var goal = th != null ? th.Stand : s.Door; Aim(kidMate, s, goal, 0, 0, false);
            for (float t = 0; t < 16 && !kidMate.There; t += Time.deltaTime) { Steps(kidMate, Time.deltaTime, You.transform.position); HandsOf(kidBody).Set(PocketPet.Gesture.Kind.Box, null, false); kidBody.LookAt = You.Head; yield return null; }
            var to = Flat(You.transform.position - kidBody.transform.position); kidBody.transform.rotation = Quaternion.LookRotation(to + Vector3.forward * 1e-4f); HandsOf(kidBody).Set(PocketPet.Gesture.Kind.Box, null, false); NpcLine(kidBody, "Hi. I'm " + L.kid + ". This is my stuff. That's all of it.", 4); yield return new WaitForSeconds(4.4f); NpcLine(kidBody, KidAge < 7 ? "Is that dog REAL?" : "Which one's my room? Do I get a room?", 3.4f); yield return new WaitForSeconds(3.6f); var love = Love; if (love != null && love.Mode == 4) Reply(love, "You get a room. You get the whole thing."); yield return new WaitForSeconds(2.4f); Pack(false); HandsOf(kidBody).Set(PocketPet.Gesture.Kind.None); kidMate.Do = HomeDo.None; kidScene = false; Sfx("jingle_achievement_00", 0.5f); Toast(L.kid + " lives here now. There's a bed, a rug and a very bright lamp."); Save.Write();
        }

        /// A backpack on the back.
        void Pack(bool on)
        {
            if (kidPack != null) Destroy(kidPack.gameObject); kidPack = null; if (!on || kidBody == null) return; Transform torso = null; foreach (var b in kidBody.GetComponentsInChildren<Transform>()) if (b.name == "Torso") { torso = b; break; } kidPack = new GameObject("Backpack").transform; kidPack.SetParent(kidBody.transform, false); var k = new Kit(); var c1 = Shapes.Mat(Shapes.Hex("#2F6FB5"), 0.15f); var c2 = Shapes.Mat(Shapes.Hex("#F2C14E"), 0.15f); k.Box(c1, new Vector3(0, 1.17f, -0.215f), new Vector3(0.31f, 0.40f, 0.17f), 0, 0.5f, true, true); k.Dome(c1, new Vector3(0, 1.36f, -0.215f), 0.15f, 0.06f, 14, 4); k.Box(c2, new Vector3(0, 1.07f, -0.315f), new Vector3(0.24f, 0.17f, 0.05f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) { k.Tube(c1, new Vector3(e * 0.105f, 1.40f, -0.14f), new Vector3(e * 0.115f, 1.43f, 0.03f), 0.016f, 6); k.Tube(c1, new Vector3(e * 0.115f, 1.43f, 0.03f), new Vector3(e * 0.125f, 1.16f, 0.12f), 0.016f, 6); k.Tube(c1, new Vector3(e * 0.125f, 1.16f, 0.12f), new Vector3(e * 0.13f, 1.0f, -0.14f), 0.012f, 6); } k.Build(kidPack, "Pack");
        }

        // ---------- Rides ----------

        void RideTick(float dt, Vector3 me, Stage? st)
        {
            if (L.rideDay < 0 || L.rideDay / 4 != Save.day) return; int n = L.rideDay % 4; var trip = KidTrips[n]; float h = Save.minute / 60f;
            if (rideOn < 0) { if (h < trip.from || h > trip.to || L.kidDay == Save.day || kidScene || ScoreOn || Save.wanted > 0 || MyCar == null) return; if (st == null || Flat(MyCar.transform.position - me).magnitude > 60 && !InCar) return; if (InCar && Mathf.Abs(MyCar.Speed) > 1) return; rideOn = 0; NeedKid(st.Value.Root); GetUp(kidMate); WoundPose.Off(kidBody); kidMate.Do = HomeDo.None; kidMate.Grid = null; Pack(true); Notify("ride", L.kid, trip.line, "Take me there", () => SetWaypoint(trip.at, KidSpot(n).name), 6); kidBody.transform.position = RideSpot(); rideTalk = 0; return; }
            if (rideOn == 0)
            {
                // Standing by the car, one foot tapping.
                if (kidBody == null) { rideOn = -1; return; } var at = RideSpot(); var to = Flat(at - kidBody.transform.position); if (to.magnitude > 0.3f) { kidBody.transform.position += to.normalized * Mathf.Min(to.magnitude, 1.6f * dt); kidBody.transform.rotation = Quaternion.LookRotation(to); kidBody.Play("walk", false, true); } else { kidBody.Play("idle", false, true); var look = Flat(me - kidBody.transform.position); if (look.sqrMagnitude > 0.1f) kidBody.transform.rotation = Quaternion.Slerp(kidBody.transform.rotation, Quaternion.LookRotation(look), dt * 4); }
                if ((rideTalk += dt) > 16) { rideTalk = 0; NpcLine(kidBody, Pick(new[] { "Come ON.", "I'm being so patient right now.", "The clock is moving. I can see it moving." }), 2.4f); } if (h > trip.to + 0.3f) { NpcLine(kidBody, "Never mind. Theo's mom is getting me.", 3); L.rideDay = -1; rideOn = -1; Pack(false); kidMate.Do = HomeDo.None; L.trust = Mathf.Max(0, L.trust - 2); return; }
                if (InCar && Flat(MyCar.transform.position - kidBody.transform.position).magnitude < 6 && Mathf.Abs(MyCar.Speed) < 1.5f) { rideOn = 1; Sfx("car_door", 0.6f); kidBody.gameObject.SetActive(false); var where = KidSpot(n); SetWaypoint(where.at, where.name); rideTalk = -4; rideFast = 0; Hud.Say(L.kid + ": " + (MyCar.Spec.Bike ? "On THIS? Yes! YES!" : "Front seat!"), Hud.Gold, 3); } return;
            }
            // On the way.
            if (!InCar) { if (Flat(me - KidSpot(n).at).magnitude > 40) { rideTalk += dt; if (rideTalk > 6) { rideTalk = 0; Hud.Say(L.kid + ": Where are you going? I'm still in the car!", Hud.Gold, 2.6f); } return; } }
            if (InCar && Mathf.Abs(MyCar.Speed) > 27) rideFast++; if ((rideTalk += dt) > 15) { rideTalk = 0; Hud.Say(L.kid + ": " + (rideFast > 60 ? Pick(new[] { "FASTER!", "Is this allowed?", "I'm telling. No I'm not. Do it again!" }) : Pick(new[] { "Are we there? What about now?", "That cloud looks like a stegosaurus.", "Can I change the station? I'm changing the station.", "When I'm big I'm going to have a car that's also a boat.", "Why does that man wave at you? Why is he running?" })), Hud.Gold, 3.2f); if (rideFast > 60) rideFast = 1; }
            var end = KidSpot(n); if (Flat((InCar ? MyCar.transform.position : me) - end.at).magnitude > 26 || InCar && Mathf.Abs(MyCar.Speed) > 1.5f) return; Sfx("car_door", 0.6f); rideOn = -1; L.rideDay = -1; L.rides++; kidAway = true; kidAwayDay = Save.day; StartCoroutine(RunsIn(end.at)); L.trust = Mathf.Min(100, L.trust + 3); Save[Need.Social] = Mathf.Min(100, Save[Need.Social] + 20); Save.Write();
            if (h > trip.to) Toast("A little late, but there."); else Toast("On time. " + L.kid + " will find " + KidThey.Replace("they", "their").Replace("he", "his").Replace("she", "her").Replace("shis", "her") + " own way home.");
        }

        (Vector3 at, string name) KidSpot(int n) { var t = KidTrips[n]; if (n == 0) foreach (var p in Town.Pins) if (p.Item3 == "College") return (new Vector3(p.Item1.x, 0, p.Item1.y), "School"); return (t.at, char.ToUpper(t.name[0]) + t.name.Substring(1)); }
        Vector3 RideSpot() { var c = MyCar.transform; var at = c.position + c.right * (MyCar.Width / 2 + 0.75f) - c.forward * 0.1f; at.y = Town.GroundY(at.x, at.z, c.position.y + 0.5f); return at; }

        IEnumerator RunsIn(Vector3 toward)
        {
            if (kidBody == null) yield break; kidBody.gameObject.SetActive(true); var p = RideSpot(); kidBody.transform.position = p; var way = Flat(toward - p); if (way.sqrMagnitude < 4) way = MyCar.transform.right; way.Normalize(); NpcLine(kidBody, Pick(new[] { "Bye! Don't kiss me, people are LOOKING. Okay, one.", "Love you bye!", "Don't do anything cool without me!" }), 3); var c = kidBody; HandsOf(c).Set(PocketPet.Gesture.Kind.Wave); c.transform.rotation = Quaternion.LookRotation(-way); yield return new WaitForSeconds(1.6f); if (c == null) yield break; HandsOf(c).Set(PocketPet.Gesture.Kind.None); for (float t = 0; t < 7 && c != null; t += Time.deltaTime) { var next = c.transform.position + way * 2.6f * Time.deltaTime; if (!Town.Walkable(next)) { way = Quaternion.Euler(0, 50 * Time.deltaTime * 8, 0) * way; yield return null; continue; } next.y = Town.GroundY(next.x, next.z, next.y + 0.4f); c.transform.SetPositionAndRotation(next, Quaternion.Slerp(c.transform.rotation, Quaternion.LookRotation(way), Time.deltaTime * 8)); c.Play("run", false, true); yield return null; } Pack(false); if (kidBody == c) DropKid();
        }

        // ---------- The question ----------

        IEnumerator TheQuestion()
        {
            kidScene = true; L.askDay = Save.day; GetUp(kidMate); WoundPose.Off(kidBody); You.ResetAll(); var to = Flat(You.transform.position - kidBody.transform.position); kidBody.transform.rotation = Quaternion.LookRotation(to + Vector3.forward * 1e-4f); kidBody.LookAt = You.Head; NpcLine(kidBody, "Can I ask you something? You have to say the real thing.", 3.4f); yield return new WaitForSeconds(3.6f); NpcLine(kidBody, "What do you really do?", 3.4f); yield return new WaitForSeconds(1.4f);
            int said = -1; var items = new List<RadialDial.Item> { new RadialDial.Item { Label = "The truth", Icon = "red-heart", Sub = "\"Things I'm not supposed to. I'm careful. And it's not your job to worry\"", Tint = Hud.Mint, Pick = () => said = 0 }, new RadialDial.Item { Label = "Some of it", Icon = "briefcase", Sub = "\"I own a lot of businesses. Some of them are complicated\"", Tint = Hud.Gold, Pick = () => said = 1 }, new RadialDial.Item { Label = "Not yet", Icon = "spiral-calendar", Sub = "\"Ask me when you're sixteen. I promise I'll answer\"", Pick = () => said = 2 } };
            Hud.OpenDial("What do you really do?", items, new RadialDial.Options { Icon = "thinking-face", MustPick = true }); float w = 0; while (said < 0) { w += Time.unscaledDeltaTime; if (Shooting && w > 3) { Hud.Dial?.Close(); said = 0; } yield return null; }
            L.kidKnows = said; Voice.Of(You.Look, said == 0 ? "Things I'm not supposed to do. I'm careful. And it's not your job to worry about it. It's mine." : said == 1 ? "I own a lot of businesses. Some of them are complicated." : "Ask me when you're sixteen. I promise I'll answer.", MePos); yield return new WaitForSeconds(5); NpcLine(kidBody, said == 0 ? "I knew that. I just wanted to see if you'd say it. ...Are the police mad at you or just regular mad?" : said == 1 ? "That's what you say on the phone." : "I'm writing it on the calendar. In pen.", 4.4f); yield return new WaitForSeconds(4.4f); if (said == 0) { StartCoroutine(KidHugLater()); L.trust = Mathf.Min(100, L.trust + (L.knows ? 6 : 0)); } var love = Love; if (love != null && love.Mode == 4) Reply(love, said == 0 ? L.knows ? "I heard that. You did good." : "I heard that. We need to talk. All three of us know now?" : "Smooth."); if (said == 0 && !L.knows) { L.knows = true; L.loot = Save.dirty + Save.safeCash; } kidBody.LookAt = null; kidMate.Do = HomeDo.None; kidScene = false; Save.Write();
            IEnumerator KidHugLater() { yield return new WaitForSeconds(0.2f); yield return KidHug(); }
        }

        // ---------- Their corner, and the fridge ----------

        Vector3 kidBed, kidRug; float kidBedYaw; Transform kidCar;

        /// A small bed against a wall, a round rug with a toy car, a lamp that glows all night, and drawings on the fridge.
        void DressKid(Stage s)
        {
            kidBed = kidRug = Vector3.zero; kidCar = null; var g = s.G; var door = HouseGrid.ToCell(s.Door); if (!g.Walkable(door)) door = g.NearestWalkable(door, HouseGrid.ToCell(s.Of("table").Stand)); var keep = new List<Vector2Int>(); foreach (var t in s.T) if (t != null) { var c = HouseGrid.ToCell(t.Stand); if (g.Walkable(c)) keep.Add(c); } Vector2Int best = default, bestDir = default; float score = -99;
            // Bedroom end first: near the big bed, but never in the way of anything.
            var bed = s.Of("bed"); var from = Flat(bed.Stand); for (int x = g.MinX; x < g.MinX + g.Width; x++) for (int z = g.MinZ; z < g.MinZ + g.Depth; z++) foreach (var d in new[] { Vector2Int.right, Vector2Int.up })
                    {
                        var a = new Vector2Int(x, z); var b = a + d; if (!g.Walkable(a) || !g.Walkable(b) || g.HasWall(a, b) || !IndoorCell(s, a) || !IndoorCell(s, b) || keep.Contains(a) || keep.Contains(b)) continue; var n = new Vector2Int(d.y, d.x); bool Shut(Vector2Int c, Vector2Int o) => g.HasWall(c, c + o) || !g.Walkable(c + o); bool side = g.HasWall(a, a + n) && g.HasWall(b, b + n) || g.HasWall(a, a - n) && g.HasWall(b, b - n); if (!side) continue; float v = (Shut(a, -d) ? 2 : 0) + (Shut(b, d) ? 2 : 0) - Flat(HouseGrid.ToWorld(a) - from).magnitude * 0.12f; if (v <= score) continue;
                        g.Block(a); g.Block(b); bool open = true; int probe = 0; foreach (var c in keep) { if (probe++ > 14) break; if (c != door && g.FindPath(door, c) == null) { open = false; break; } } g.Block(a, false); g.Block(b, false); if (open) { score = v; best = a; bestDir = d; }
                    }
            var k = new Kit(); var blue = Shapes.Mat(Shapes.Hex("#3E6FA8"), 0.3f); var wood = Look.Wood("#C99A66", 1); var sheet = Shapes.Mat(Shapes.Hex("#F6F3EA"), 0.1f); var quilt = new[] { "#F2C14E", "#D9534F", "#4F9FC7", "#5BAA6E" }; float floor = s.Of("bed").Stand.y;
            if (score > -99)
            {
                var c = (HouseGrid.ToWorld(best) + HouseGrid.ToWorld(best + bestDir)) / 2; c.y = floor; kidBedYaw = bestDir.x != 0 ? 90 : 0; var turn = Quaternion.Euler(0, kidBedYaw, 0); void B(Material m, Vector3 at, Vector3 size) => k.Box(m, c + turn * at, size, kidBedYaw, 0.5f, true, true); B(wood, new Vector3(0, 0.22f, 0), new Vector3(0.86f, 0.14f, 1.72f)); B(sheet, new Vector3(0, 0.36f, 0), new Vector3(0.80f, 0.16f, 1.64f)); B(wood, new Vector3(0, 0.48f, -0.88f), new Vector3(0.88f, 0.72f, 0.05f)); B(wood, new Vector3(0, 0.34f, 0.88f), new Vector3(0.88f, 0.44f, 0.05f)); foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) B(wood, new Vector3(e * 0.40f, 0.08f, f * 0.84f), new Vector3(0.06f, 0.16f, 0.06f)); B(sheet, new Vector3(0, 0.48f, -0.64f), new Vector3(0.56f, 0.10f, 0.32f)); for (int i = 0; i < 4; i++) for (int j = 0; j < 5; j++) B(Shapes.Mat(Shapes.Hex(quilt[(i + j * 3) % 4]), 0.1f), new Vector3(-0.315f + i * 0.21f, 0.452f, -0.30f + j * 0.235f), new Vector3(0.208f, 0.035f, 0.233f)); kidBed = c + turn * new Vector3(0, 0.42f, 0); g.Block(best); g.Block(best + bestDir); kidCells.Add((g, best)); kidCells.Add((g, best + bestDir));
                var lampAt = c + turn * new Vector3(0, 0.72f + 0.12f, -0.88f); k.Dome(Shapes.Glow(Shapes.Hex("#FFD27A")), lampAt - Vector3.up * 0.02f, 0.05f, 0.07f, 14, 5); kidBedYaw += 180;
            }
            // Room to play on the floor near the sofa.
            var sofa = s.Of("sofa"); for (int r = 1; r < 6 && kidRug == Vector3.zero; r++) for (int i = 0; i < 12; i++) { var at = Flat(sofa.Stand) + Quaternion.Euler(0, i * 30, 0) * new Vector3(0, 0, r * 0.8f); at.y = floor; var c = HouseGrid.ToCell(at); if (!g.Walkable(c) || !g.Walkable(c + Vector2Int.up) || keep.Contains(c) || !IndoorCell(s, c)) continue; kidRug = HouseGrid.ToWorld(c); kidRug.y = floor; break; }
            if (kidRug != Vector3.zero) { k.Cyl(blue, kidRug + Vector3.up * 0.004f, 0.62f, 0.008f, 32); k.Cyl(Shapes.Mat(Shapes.Hex("#F2E6C8"), 0.05f), kidRug + Vector3.up * 0.008f, 0.44f, 0.007f, 32); k.Cyl(Shapes.Mat(Shapes.Hex("#D9534F"), 0.05f), kidRug + Vector3.up * 0.012f, 0.24f, 0.006f, 28); kidRug.y += 0.018f; for (int i = 0; i < 7; i++) { float a = i * 0.9f + 1; k.Box(Shapes.Mat(Shapes.Hex(quilt[i % 4]), 0.5f), kidRug + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (0.5f + i % 3 * 0.08f) + Vector3.up * 0.02f, new Vector3(0.06f, 0.04f, 0.04f), i * 40, 0.5f, true, true); } kidCar = new GameObject("Toy car").transform; kidCar.SetParent(loveSet, false); var tk = new Kit(); var red = Shapes.Mat(Shapes.Hex(MyCar != null ? CarHex : "#C8322B"), 0.8f); tk.Box(red, new Vector3(0, 0.028f, 0), new Vector3(0.15f, 0.028f, 0.066f), 0, 0.5f, true, true); tk.Box(Town.Fit.HouseGlass, new Vector3(-0.008f, 0.052f, 0), new Vector3(0.076f, 0.024f, 0.054f)); foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) tk.Tube(Shapes.Mat(Shapes.Hex("#1A1B1F"), 0.3f), new Vector3(e * 0.045f, 0.016f, f * 0.028f), new Vector3(e * 0.045f, 0.016f, f * 0.038f), 0.016f, 12); tk.Build(kidCar, "Car"); kidCar.position = kidRug + new Vector3(0.1f, 0.012f, 0.3f); }
            k.Build(loveSet, "Their corner"); var fridge = s.Of("fridge"); if (fridge == null) return; var fb = Bulk(fridge.transform); var fturn = Quaternion.Euler(0, fridge.Face + 180, 0); var face = fturn * Vector3.forward; if (fb.size.y < 1) return; float deep = Mathf.Abs(face.x) > 0.7f ? fb.extents.x : fb.extents.z, broad = Mathf.Abs(face.x) > 0.7f ? fb.size.z : fb.size.x; var front = new Vector3(fb.center.x, 0, fb.center.z) + face * (deep + 0.006f);
            int from2 = Mathf.Max(0, L.drawings - 3); for (int i = from2; i < L.drawings; i++) { int slot = i - from2; float w = Mathf.Min(0.27f, broad * 0.4f), hgt = w * 0.75f; var at = front + Vector3.up * (fb.min.y + fb.size.y * (0.74f - slot * 0.15f)) + fturn * new Vector3((slot % 2 == 0 ? -1 : 1) * broad * 0.2f, 0, 0) + face * slot * 0.0012f; var q = new GameObject("Drawing").transform; q.SetParent(loveSet, false); q.SetPositionAndRotation(at, fturn * Quaternion.Euler(0, 0, slot * 7 - 6)); var dk = new Kit(); dk.Quad(PictureMat(Crayon(i)), new Vector3(w / 2, -hgt / 2, 0), new Vector3(w / 2, hgt / 2, 0), new Vector3(-w / 2, hgt / 2, 0), new Vector3(-w / 2, -hgt / 2, 0), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); dk.Tube(Shapes.Mat(Shapes.Hex(quilt[i % 4]), 0.5f), new Vector3(0, hgt / 2 - 0.015f, 0), new Vector3(0, hgt / 2 - 0.015f, 0.009f), 0.012f, 12); dk.Build(q, "Paper", false); }
        }
        readonly List<(HouseGrid g, Vector2Int c)> kidCells = new List<(HouseGrid, Vector2Int)>();
        bool IndoorCell(Stage s, Vector2Int c) => s.Key != "maple" || Home.RoomOf(c) != 0;

        /// Wax crayon on paper: wobbly thick lines with the grain showing through. What they draw is what they've seen.
        Texture2D Crayon(int n)
        {
            const int W = 256, H = 192; var px = new Color32[W * H]; var paper = (Color32)Shapes.Hex("#FBF8EF"); for (int i = 0; i < px.Length; i++) px[i] = paper; var rng = new System.Random(n * 31 + 7); float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            void Dot(float x, float y, float r, Color c) { for (int j = Mathf.Max(0, (int)(y - r)); j <= Mathf.Min(H - 1, (int)(y + r)); j++) for (int i = Mathf.Max(0, (int)(x - r)); i <= Mathf.Min(W - 1, (int)(x + r)); i++) { if ((i - x) * (i - x) + (j - y) * (j - y) > r * r || ((i * 73856093) ^ (j * 19349663) & 0x7fffffff) % 100 < 24) continue; px[j * W + i] = Color.Lerp(px[j * W + i], c, 0.82f); } }
            void Line(float x0, float y0, float x1, float y1, string hex, float r = 2.4f) { var c = Shapes.Hex(hex); float len = Mathf.Max(1, Mathf.Sqrt((x1 - x0) * (x1 - x0) + (y1 - y0) * (y1 - y0))), ph = R(0, 6); for (float t = 0; t <= len; t += 1.1f) { float k = t / len, w = Mathf.Sin(t * 0.13f + ph) * 1.6f; Dot(Mathf.Lerp(x0, x1, k) - (y1 - y0) / len * w, Mathf.Lerp(y0, y1, k) + (x1 - x0) / len * w, r * (0.85f + 0.3f * Mathf.PerlinNoise(t * 0.1f, ph)), c); } }
            void Ring(float x, float y, float r, string hex) { float px0 = x + r, py0 = y; for (int i = 1; i <= 16; i++) { float a = i * Mathf.PI / 8, rr = r * R(0.94f, 1.07f), nx = x + Mathf.Cos(a) * rr, ny = y + Mathf.Sin(a) * rr; Line(px0, py0, nx, ny, hex); px0 = nx; py0 = ny; } } void Fill(float x0, float y0, float x1, float y1, string hex) { for (float y = y0; y < y1; y += 5.2f) Line(x0 + R(-2, 2), y, x1 + R(-3, 3), y + R(1, 4), hex, 2.6f); }
            void Body(float x, float y, float s, string shirt, string hair) { Ring(x, y + 40 * s, 9 * s, "#7A4E33"); for (int i = -3; i <= 3; i++) Line(x + i * 3 * s, y + 47 * s, x + i * 3.6f * s, y + 54 * s, hair, 1.8f); Dot(x - 3 * s, y + 42 * s, 1.5f, Color.black); Dot(x + 3 * s, y + 42 * s, 1.5f, Color.black); Line(x - 4 * s, y + 37 * s, x, y + 35 * s, "#C8322B", 1.3f); Line(x, y + 35 * s, x + 4 * s, y + 37 * s, "#C8322B", 1.3f); Line(x, y + 31 * s, x, y + 14 * s, shirt, 4); Line(x, y + 27 * s, x - 14 * s, y + 20 * s, shirt); Line(x, y + 27 * s, x + 14 * s, y + 20 * s, shirt); Line(x, y + 14 * s, x - 7 * s, y, "#2D3A52"); Line(x, y + 14 * s, x + 7 * s, y, "#2D3A52"); }
            void Sun() { Ring(222, 160, 13, "#F2C14E"); for (int i = 0; i < 9; i++) { float a = i * 0.7f; Line(222 + Mathf.Cos(a) * 18, 160 + Mathf.Sin(a) * 18, 222 + Mathf.Cos(a) * 28, 160 + Mathf.Sin(a) * 28, "#F2C14E", 2); } } void Grass() { for (int i = 0; i < 44; i++) Line(i * 6, 14, i * 6 + R(-3, 3), R(20, 29), "#5BAA6E", 2); } void Auto(float x, float y, string hex) { Fill(x, y + 8, x + 74, y + 26, hex); Line(x + 14, y + 27, x + 24, y + 42, hex, 3); Line(x + 24, y + 42, x + 52, y + 42, hex, 3); Line(x + 52, y + 42, x + 62, y + 27, hex, 3); foreach (float o in new[] { 16f, 58f }) { Ring(x + o, y + 6, 8, "#1F1A17"); Ring(x + o, y + 6, 3, "#1F1A17"); } }
            string mine = Save != null && MyCar != null ? CarHex : "#C8322B", you = Avatar.TopColors[Mathf.Clamp(Save.top, 0, Avatar.TopColors.Length - 1)], hairY = Avatar.HairColors[Mathf.Clamp(Save.hair, 0, 7)]; var love = Love; string theirs = love != null ? Avatar.TopColors[Mathf.Clamp(love.P.Top, 0, 11)] : "#8E6CDE", hairT = love != null ? Avatar.HairColors[Mathf.Clamp(love.P.Hair, 0, 7)] : "#1F1A17"; if (you == "#E8E4DC") you = "#4F7CC7"; if (theirs == "#E8E4DC") theirs = "#D9534F"; bool shady = Save.arrests > 0 || Save.wanted > 0 || Save.dealSales > 20 || Save.dirty > 5000; int pick = n % 5; if (pick == 3 && !shady) pick = 1;
            if (pick == 0) { Sun(); Grass(); Line(30, 28, 30, 90, "#D9534F", 3); Line(30, 90, 100, 90, "#D9534F", 3); Line(100, 90, 100, 28, "#D9534F", 3); Line(22, 90, 65, 126, "#7A4E33", 3.4f); Line(65, 126, 108, 90, "#7A4E33", 3.4f); Fill(56, 28, 74, 60, "#4F7CC7"); Ring(43, 72, 7, "#3FA8A0"); Ring(87, 72, 7, "#3FA8A0"); Body(136, 24, 1.05f, you, hairY); Body(172, 24, 1, theirs, hairT); Body(206, 24, 0.66f, "#5BAA6E", "#4A2F1F"); }
            else if (pick == 1) { Sun(); Line(0, 32, 256, 32, "#6A6C72", 4); for (int i = 0; i < 8; i++) Line(10 + i * 34, 18, 26 + i * 34, 18, "#F2C14E", 2.4f); Auto(78, 36, mine); Body(116, 74, 0.4f, you, hairY); for (int i = 0; i < 4; i++) Line(20 + R(0, 10), 52 + i * 8, 62, 52 + i * 8, "#9A9AA6", 1.8f); }
            else if (pick == 2) { Grass(); Sun(); Fill(84, 48, 152, 82, "#C98F5E"); Ring(166, 92, 19, "#C98F5E"); Line(156, 108, 150, 124, "#8A5A2E", 3.4f); Line(176, 108, 184, 124, "#8A5A2E", 3.4f); Dot(160, 96, 2.4f, Color.black); Dot(173, 96, 2.4f, Color.black); Dot(167, 87, 3.4f, Color.black); foreach (float x in new[] { 92f, 106f, 132f, 146f }) Line(x, 48, x, 26, "#C98F5E", 3.6f); Line(84, 78, 66, 100, "#C98F5E", 3.4f); Line(166, 81, 166, 70, "#F28AB2", 3); }
            else if (pick == 3) { Grass(); Body(70, 26, 1.1f, you, "#1F1A17"); Line(60, 71, 80, 71, "#1F1A17", 4); Fill(92, 30, 122, 56, "#5BAA6E"); Line(98, 58, 107, 70, "#5BAA6E", 3); Line(107, 70, 116, 58, "#5BAA6E", 3); Line(107, 34, 107, 52, "#F2C14E", 2.6f); Line(101, 48, 113, 39, "#F2C14E", 2); foreach (float x in new[] { 176f, 220f }) { Body(x, 26, 0.95f, "#22304A", "#22304A"); Line(x - 13, 70, x + 13, 70, "#22304A", 4); } Dot(150, 150, 8, Shapes.Hex("#D9534F")); Dot(166, 150, 8, Shapes.Hex("#4F7CC7")); }
            else { Body(128, 60, 1.25f, you, hairY); for (int i = 0; i < 3; i++) { float x = 40 + i * 78, y = i == 1 ? 150 : 128; Line(x, y - 12, x - 12, y + 3, "#D9534F", 3.4f); Line(x, y - 12, x + 12, y + 3, "#D9534F", 3.4f); Ring(x - 6, y + 5, 6, "#D9534F"); Ring(x + 6, y + 5, 6, "#D9534F"); } Fill(98, 14, 158, 40, "#F2C14E"); Ring(128, 44, 6, "#F2C14E"); }
            var tex = new Texture2D(W, H, TextureFormat.RGB24, true) { name = "Crayon " + n, wrapMode = TextureWrapMode.Clamp, anisoLevel = 4 }; tex.SetPixels32(px); tex.Apply(true, true); return tex;
        }
    }
}

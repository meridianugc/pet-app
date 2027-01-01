using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Playing together: two phones in the same town, live. One of you starts a game and
    /// gets a six-letter code, the other types it in. You see each other walk and drive,
    /// visit each other's houses, and do things together: sleepovers, dinner, movie night on
    /// the couch, coffee and picnic dates, Club Nova, the dunes. Hugs, a kiss on the cheek,
    /// holding hands, leaning in on the couch.
    ///
    /// Each phone keeps its own life and its own money. Only where you are and what you're
    /// doing goes over the wire, never what's in your phone, your pockets or your stash.
    public partial class Life
    {
        CoopLink link;
        Avatar mate;
        Groove mateTouch, mateDance, myTouch;
        Car mateCar;
        int mateCarKind = -1;
        string mateHello = "";
        public string MateName { get; private set; } = "your partner";
        string matePlace = "off";
        Vector3 mateWant;
        float mateYaw;
        int matePose = -1;
        bool mateShown;
        float mateHeard;
        RectTransform matePlate;
        Text matePlateText;
        Thing mateThing;

        bool visiting;            // you're at your partner's house (it looks like yours)
        float awayFromVisit;
        string invited = "";      // the invite you sent and are waiting on
        public bool MateOwnsCottage { get; private set; }
        string together = "";     // what you're doing together right now
        bool holdHands;
        float touchUntil;
        float sendClock, timeClock;
        bool speedFromMate;
        Transform togetherRoot;
        readonly Dictionary<string, Thing[]> seats = new Dictionary<string, Thing[]>();

        static readonly string[] Kinds = { "visit", "sleepover", "dinner", "cook", "movie", "bowling", "coffee", "picnic", "club", "dunes" };
        static bool AtHouse(string kind) => kind == "visit" || kind == "sleepover" || kind == "dinner" || kind == "movie" || kind == "cook";
        static readonly Vector3 DoorOut = new Vector3(5.5f, 0, -1.7f), DoorIn = new Vector3(5.5f, 0, 0.9f);

        /// Online play needs the game's Unity Cloud project, set in the build.
        static bool CoopReady => !string.IsNullOrEmpty(Application.cloudProjectId);
        bool Linked => link != null && link.Now == CoopLink.State.Connected;

        /// Your partner can see you right now: nothing from the after-dark life happens.
        /// (Dec 16 rule: your partner sees everything you do, so nothing waits on them anymore.)
        public bool PartnerAround => false;

        bool PartnerNear
        {
            get
            {
                if (!Linked || mate == null) return false;
                if (visiting || matePlace == "visit" || together != "") return true;
                return mateShown && (mate.transform.position - You.transform.position).magnitude < 45;
            }
        }

        static string KindTitle(string kind) => kind switch
        {
            "visit" => "Come over",
            "sleepover" => "Sleepover",
            "dinner" => "Dinner together",
            "movie" => "Movie night",
            "coffee" => "Coffee date",
            "picnic" => "Picnic by the pond",
            "club" => "Night at Club Nova",
            "dunes" => "Dunes day",
            "cook" => "Cook together",
            "bowling" => "Bowling night",
            _ => kind,
        };

        static string KindIcon(string kind) => kind switch
        {
            "visit" => "home",
            "sleepover" => "home",
            "dinner" => "cup",
            "movie" => "heart",
            "coffee" => "cup",
            "picnic" => "leaf",
            "club" => "heart",
            "dunes" => "car",
            "cook" => "cup",
            "bowling" => "heart",
            _ => "heart",
        };

        // ---------- Setup ----------

        void SetUpCoop()
        {
            myTouch = You.gameObject.AddComponent<Groove>();
            myTouch.Now = Groove.Mode.Off;
            togetherRoot = new GameObject("Together").transform;
            togetherRoot.SetParent(transform, false);

            Seat("movie", 0, new Vector3(2.75f, 0, 0.62f), 0, new Vector3(2.75f, 0, 1.47f), 180, 0.45f, Pose.Sit,
                new Act { Name = "Movie night", Minutes = 120, Main = Need.Fun, Gain = 30, Also = new[] { (Need.Social, 22f), (Need.Energy, 2f) }, Pose = Pose.Sit, Line = "Popcorn's ready!" });
            Seat("movie", 1, new Vector3(3.25f, 0, 0.62f), 0, new Vector3(3.25f, 0, 1.47f), 180, 0.45f, Pose.Sit, null);
            Seat("dinner", 0, new Vector3(9.55f, 0, 0.82f), 0, new Vector3(9.55f, 0, 0.45f), 0, 0.45f, Pose.Sit,
                new Act { Name = "Dinner together", Minutes = 40, Main = Need.Hunger, Gain = 150, Also = new[] { (Need.Social, 40f), (Need.Fun, 8f) }, Pose = Pose.Sit, Prop = "plate", Line = "This looks amazing.", Sound = "impactPlate_light_000" });
            Seat("dinner", 1, new Vector3(10.45f, 0, 2.4f), 180, new Vector3(10.45f, 0, 2.78f), 180, 0.45f, Pose.Sit, null);
            Seat("sleepover", 0, new Vector3(2.72f, 0.6f, 8.15f), 180, new Vector3(3.75f, 0, 8.2f), 270, 0, Pose.Lie,
                new Act { Name = "Sleepover", Minutes = 480, Main = Need.Energy, Gain = 14, UntilFull = true, Also = new[] { (Need.Social, 4f) }, Pose = Pose.Lie, Asleep = true, Line = "Night night.", Done = "Good morning, you two." });
            Seat("sleepover", 1, new Vector3(2.28f, 0.6f, 8.15f), 180, new Vector3(3.75f, 0, 8.2f), 270, 0, Pose.Lie, null);
            var cafe = CafeAt + new Vector3(2.6f, 0, -4.6f);
            Seat("coffee", 0, cafe + new Vector3(-0.72f, 0, 0), 90, cafe + new Vector3(-1.35f, 0, -0.2f), 90, 0.45f, Pose.Sit,
                new Act { Name = "Coffee date", Minutes = 45, Cost = 5, Main = Need.Social, Gain = 60, Also = new[] { (Need.Fun, 20f), (Need.Energy, 10f) }, Pose = Pose.Sit, Prop = "mug", Line = "Two oat lattes, please." });
            Seat("coffee", 1, cafe + new Vector3(0.72f, 0, 0), 270, cafe + new Vector3(1.35f, 0, -0.2f), 270, 0.45f, Pose.Sit, null);
            Seat("picnic", 0, PicnicAt + new Vector3(0, 0, -0.72f), 0, PicnicAt + new Vector3(0.4f, 0, -1.35f), 0, 0.45f, Pose.Sit,
                new Act { Name = "Picnic date", Minutes = 60, Main = Need.Social, Gain = 60, Also = new[] { (Need.Hunger, 40f), (Need.Fun, 25f) }, Pose = Pose.Sit, Prop = "plate", Line = "I packed your favorite." });
            Seat("picnic", 1, PicnicAt + new Vector3(0, 0, 0.72f), 180, PicnicAt + new Vector3(0.4f, 0, 1.35f), 180, 0.45f, Pose.Sit, null);

            Hud.SpeedPicked += s => { if (!speedFromMate && Linked) link.Send("P|" + s, true); };
        }

        void Seat(string kind, int i, Vector3 seat, float seatYaw, Vector3 stand, float face, float height, Pose pose, Act act)
        {
            if (!seats.TryGetValue(kind, out var pair)) seats[kind] = pair = new Thing[2];
            var go = new GameObject("Seat " + kind + i);
            go.transform.SetParent(togetherRoot, false);
            go.transform.position = seat;
            var t = go.AddComponent<Thing>();
            t.Id = "together:" + kind + i; t.Title = KindTitle(kind);
            t.Seat = seat; t.SeatYaw = seatYaw; t.SeatHeight = height;
            t.Stand = stand; t.Face = face;
            // Both seats share one act, each with its own copy so either can run.
            if (act == null)
            {
                var a = pair[0].Acts[0];
                act = new Act { Name = a.Name, Minutes = a.Minutes, Cost = a.Cost, Main = a.Main, Gain = a.Gain, Also = a.Also, Pose = a.Pose, Prop = a.Prop, UntilFull = a.UntilFull, Asleep = a.Asleep, Sound = a.Sound, Done = a.Done, Line = kind == "movie" ? "Scoot over." : kind == "sleepover" ? "Sweet dreams." : a.Line };
            }
            act.Pose = pose;
            act.OnDone = l => l.TogetherDone(kind);
            t.Add(act);
            pair[i] = t;
        }

        // ---------- Connection ----------

        void CoopHost()
        {
            codeRenewed = false;
            link?.Dispose();
            link = new CoopLink();
            link.Joined += OnMateJoined;
            link.Left += OnMateLeft;
            link.Host(WorldName(Save.name));
        }

        void CoopJoin(string code)
        {
            if (string.IsNullOrWhiteSpace(code) || code.Trim().Length < 6) { Toast("Type the six-letter code from your partner's phone.", true); return; }
            link?.Dispose();
            link = new CoopLink();
            link.Joined += OnMateJoined;
            link.Left += OnMateLeft;
            link.Join(code);
        }

        bool codeRenewed;

        static string WorldName(string who) => (string.IsNullOrWhiteSpace(who) ? "Someone" : who.Trim()) + "'s world";

        // Open worlds to join, from the lobby list.
        List<(string id, string name)> worlds;
        bool findingWorlds;
        float worldsAt = -99;

        async void FindWorlds()
        {
            if (findingWorlds) return;
            findingWorlds = true;
            try { worlds = await CoopLink.FindWorlds(); }
            catch (Exception e) { Debug.LogWarning("[PocketPet] World list: " + e.Message); worlds = new List<(string, string)>(); }
            findingWorlds = false;
            worldsAt = Time.unscaledTime;
            if (openTogether) RefreshTogether();
        }

        void JoinWorld(string id, string name)
        {
            link?.Dispose();
            link = new CoopLink();
            link.Joined += OnMateJoined;
            link.Left += OnMateLeft;
            link.JoinWorld(id, name);
        }

        /// iOS freezes the game in the background and the relay drops both phones after a few
        /// seconds. Coming back, the host opens a fresh relay and posts it in your shared lobby,
        /// and the guest picks it up from there: you find each other again on your own.
        void CoopResumed()
        {
            if (link == null || link.Now == CoopLink.State.Off || link.Now == CoopLink.State.Starting) return;
            if (link.Now == CoopLink.State.Failed && link.LobbyId == "" && !link.IsHost) return;
            string before = link.Code;
            link.Reconnect();
            StartCoroutine(AfterReconnect(before));
        }

        IEnumerator AfterReconnect(string before)
        {
            float t = 0;
            while (link != null && link.Reconnecting && t < 15) { t += Time.unscaledDeltaTime; yield return null; }
            if (link == null) yield break;
            if (link.IsHost && link.Code != before && link.Now == CoopLink.State.Waiting && mate == null)
            {
                codeRenewed = true;
                Toast("Your last code expired while the game was closed. Here's a new one.", true);
            }
            else if (mate != null || link.Now == CoopLink.State.Waiting) Toast("Reconnecting to " + MateName + "...");
            if (openTogether) RefreshTogether();
        }

        void CoopStop()
        {
            if (Linked) link.Send("X|bye", true);
            link?.Dispose();
            link = null;
            OnMateLeft();
        }

        void OnMateJoined()
        {
            link.Send(HelloLine(), true);
            if (link.IsHost) SendTime();
            Sfx("jingle_skill", 0.6f);
        }

        /// The line dropped (usually a phone went to the background). Keep them on screen for a
        /// bit while the link heals; only a real goodbye or a long silence ends the session.
        void OnMateLeft()
        {
            if (link != null && link.Now == CoopLink.State.Waiting && mate != null)
            {
                Toast("Lost " + MateName + " for a second. Reconnecting...");
                if (openTogether) RefreshTogether();
                return;
            }
            CoopEnd();
        }

        void CoopEnd()
        {
            if (mate != null) Toast(MateName + " left the game.");
            DropMate();
            if (bowling) { bowlCoop = false; bowlMyTurn = true; }
            cookCoop = false;
            voice.Stop(); voiceAsked = false;
            visiting = false; together = ""; invited = ""; holdHands = false;
            myTouch.Now = Groove.Mode.Off;
            if (openTogether) RefreshTogether();
        }

        string HelloLine() => "H|" + Clean(Save.name) + "|" + Save.body + "|" + Save.skin + "|" + Save.hair + "|" + Save.top + "|" + Save.bottom + "|" + Save.under + "|" + Save.socks + "|" + Save.shoes + "|" + (Save.cottage > 0 ? 1 : 0);

        static string Clean(string s) => (s ?? "").Replace("|", "/").Trim();

        void SendTime() => link.Send("T|" + Save.day + "|" + F(Save.minute) + "|" + Speed, true);

        static string F(float v) => v.ToString("0.##", CultureInfo.InvariantCulture);
        static float Pf(string s) => float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : 0;
        static int Pi(string s) => int.TryParse(s, out var v) ? v : 0;

        // ---------- Every frame ----------

        void CoopTick()
        {
            MateSuitTick(Mathf.Min(Time.unscaledDeltaTime, 0.1f)); if (link == null) return;
            link.Tick();
            while (link != null && link.Inbox.Count > 0) Heard(link.Inbox.Dequeue());
            if (!Linked) { if (mate != null && Time.unscaledTime - mateHeard > 45) CoopEnd(); ExtrasTick(); return; }

            sendClock += Time.unscaledDeltaTime; SendRail(Time.unscaledDeltaTime);
            if (sendClock >= 0.1f) { sendClock = 0; link.Send(StateLine(), false); SendHound(); extrasClock++; if (extrasClock % 2 == 0) SendExtras(); }
            ExtrasTick();
            if (link.IsHost)
            {
                timeClock += Time.unscaledDeltaTime;
                if (timeClock >= 4) { timeClock = 0; SendTime(); }
            }
            MateTick(); MatePlaneTick(Mathf.Min(Time.unscaledDeltaTime, 0.1f));
        }

        // ---------- People around you, mirrored to your partner ----------
        // Buyers at your door, the Flats rush, cops and Vipers in a fight: your partner sees them too.

        int extrasClock;
        class Extra { public Avatar a; public Vector3 want; public float yaw, seen; }
        readonly Dictionary<string, Extra> extras = new Dictionary<string, Extra>();

        void SendExtras()
        {
            int n = 0;
            var me = You.transform.position;
            foreach (var a in Avatar.Live)
            {
                if (a == null || !a.Mirror || a == mate) continue;
                if ((a.transform.position - me).sqrMagnitude > 70f * 70f) continue;
                var t = a.transform;
                link.Send("E|" + a.GetInstanceID() + "|" + a.Model + "|" + a.Skin + "|" + a.Hair + "|" + a.Top + "|" + a.Bottom + "|" + Clean(a.name) + "|" + F(t.position.x) + "|" + F(t.position.y) + "|" + F(t.position.z) + "|" + F(t.eulerAngles.y) + "|" + (a.Current ?? "idle"), false);
                if (++n >= 6) break;
            }
        }

        void MirrorSeen(string[] p)
        {
            string id = p[1];
            if (!extras.TryGetValue(id, out var e) || e.a == null)
            {
                var a = Avatar.Spawn(transform, p[2], Pi(p[3]), Pi(p[4]), Pi(p[5]), Pi(p[6]), p[7]);
                a.transform.position = new Vector3(Pf(p[8]), Pf(p[9]), Pf(p[10]));
                e = new Extra { a = a };
                extras[id] = e;
            }
            e.want = new Vector3(Pf(p[8]), Pf(p[9]), Pf(p[10]));
            e.yaw = Pf(p[11]);
            e.seen = Time.unscaledTime;
            string clip = p[12];
            if (clip == "death") e.a.Play("death"); else e.a.Play(clip == "" ? "idle" : clip, false, clip == "pickup");
        }

        void ExtrasTick()
        {
            if (extras.Count == 0) return;
            List<string> gone = null;
            foreach (var kv in extras)
            {
                var e = kv.Value;
                if (e.a == null || Time.unscaledTime - e.seen > 1.5f) { (gone ??= new List<string>()).Add(kv.Key); continue; }
                var t = e.a.transform;
                if ((t.position - e.want).magnitude > 6) t.position = e.want;
                else t.position = Vector3.Lerp(t.position, e.want, 1 - Mathf.Exp(-Time.unscaledDeltaTime * 10));
                t.rotation = Quaternion.Slerp(t.rotation, Quaternion.Euler(0, e.yaw, 0), 1 - Mathf.Exp(-Time.unscaledDeltaTime * 10));
            }
            if (gone != null) foreach (var k in gone) { if (extras[k].a != null) Destroy(extras[k].a.gameObject); extras.Remove(k); }
        }

        void ClearExtras()
        {
            foreach (var e in extras.Values) if (e.a != null) Destroy(e.a.gameObject);
            extras.Clear();
        }

        /// Where you are, in a word the other phone understands.
        string MyPlace()
        {
            if (!InCar && ShopIn == null && !AtWork && AtHomeLot(You.transform.position)) return visiting ? "visit" : "home";
            return "town";
        }

        bool AtHomeLot(Vector3 p) => Home.Grid.InBounds(HouseGrid.ToCell(p)) && p.z > -8.7f;

        string StateLine()
        {
            string place = MyPlace();
            var look = You.Look.transform;
            int pose = You.Lying ? 2 : You.Sitting ? 1 : 0;
            string clip = You.Look.Current ?? "idle";
            if (clip == "shoot_onehanded" || clip == "punch" || clip == "death" || clip == "recievehit" || clip == "roll") clip = "idle";
            int dance = youGroove != null && youGroove.Now == Groove.Mode.Dance ? 1 : 0;
            int car = -1; Vector3 cp = Vector3.zero; float cy = 0;
            if (InCar && MyCar != null) { car = CarKind(MyCar); cp = MyCar.transform.position; cy = MyCar.transform.eulerAngles.y; }
            var air = PlaneState();
            string line = "S|" + place + "|" + F(look.position.x) + "|" + F(look.position.y) + "|" + F(look.position.z) + "|" + F(look.eulerAngles.y) + "|" + pose + "|" + clip + "|" + dance + "|" + (int)myTouch.Now + "|" + F(myTouch.Side) ;
            return line + (air ?? "|" + car + "|" + F(cp.x) + "|" + F(cp.z) + "|" + F(cy)) + HighState();
        }

        int CarKind(Car c)
        {
            if (c == MyCar && !riding) return Mathf.Clamp(Save.car, 0, Car.Lineup.Length - 1);
            if (c.Spec.Bike) { var fit = c.GetComponent<DirtBike>()?.Fit; return fit != null ? Motorcycles.Code(fit) : MotoKind; }
            int i = Array.IndexOf(Car.Lineup, c.Spec);
            if (i >= 0) return i;
            i = Array.IndexOf(DuneRides, c.Spec);
            return i >= 0 ? DuneKind + i : 0;
        }

        const int DuneKind = 900, MotoKind = 990;       // past any number the lineup will reach
        static Car.Model CarSpec(int kind) => Motorcycles.IsCode(kind) ? Motorcycles.Spec(Motorcycles.FromCode(kind)) : kind == MotoKind ? DirtBike.Spec : kind >= DuneKind && kind - DuneKind < DuneRides.Length ? DuneRides[kind - DuneKind] : Car.Lineup[Mathf.Clamp(kind, 0, Car.Lineup.Length - 1)];

        void Heard(string line)
        {
            mateHeard = Time.unscaledTime;
            var p = line.Split('|');
            if (p.Length == 0) return;
            switch (p[0])
            {
                case "H": if (p.Length >= 10) MeetMate(line, p); break;
                case "S": if (p.Length >= 15) MateState(p); break;
                case "T": if (p.Length >= 4) MateTime(Pi(p[1]), Pf(p[2]), Pi(p[3])); break;
                case "P": speedFromMate = true; SetSpeed(Pi(p[1])); speedFromMate = false; break;
                case "I": if (p.Length >= 3) GotInvite(p[1], p[2] == "mine"); break;
                case "A": if (p.Length >= 3) InviteAnswered(p[1], true, p[2] == "mine"); break;
                case "D": if (p.Length >= 2) InviteAnswered(p[1], false, false); break;
                case "X": if (p.Length >= 2 && p[1] == "bye") { Toast(MateName + " left the game."); DropMate(); visiting = false; together = ""; } else if (p.Length >= 2 && p[1] == together) EndTogether(false); break;
                case "Y": if (p.Length >= 12) RailHeard(p); break;
                case "Z": if (p.Length >= 2) MateDinner(false, Pi(p[1])); break;
                case "G": if (p.Length >= 2) MateGesture(p[1]); break;
                case "E": if (p.Length >= 13) MirrorSeen(p); break;
                case "B": if (p.Length >= 2) MateBowl(p); break;
                case "J": SuitTalk(p); break;
                case "K": if (p.Length >= 2) MateCook(p); break;
                case "R": PrankHeard(p); break;
                case "W": TalkHeard(p); break;
                case "C": MateParkedHeard(p); break;
                case "M": if (p.Length >= 2) { var txt = string.Join("|", p, 1, p.Length - 1); ChatHeard(txt); } break;
            }
        }

        // ---------- Your partner on screen ----------

        void MeetMate(string line, string[] p)
        {
            bool first = mate == null;
            if (line == mateHello && mate != null) return;
            mateHello = line;
            MateName = p[1].Length > 0 ? p[1] : "your partner";
            MateOwnsCottage = p.Length >= 11 && p[10] == "1";
            var at = mate != null ? mate.transform.position : new Vector3(0, -50, 0);
            var rot = mate != null ? mate.transform.rotation : Quaternion.identity;
            if (mate != null) Destroy(mate.gameObject);
            mate = Avatar.Spawn(transform, p[2], Pi(p[3]), Pi(p[4]), Pi(p[5]), Pi(p[6]), MateName, Pi(p[7]), Pi(p[8]), Pi(p[9]));
            mate.transform.SetPositionAndRotation(at, rot);
            matePose = -1;
            mateTouch = mate.gameObject.AddComponent<Groove>(); mateTouch.Now = Groove.Mode.Off;
            mateTouch.Partner = myTouch; myTouch.Partner = mateTouch;
            mateDance = mate.gameObject.AddComponent<Groove>(); mateDance.Now = Groove.Mode.Off; mateDance.TurnBody = false;
            var col = mate.gameObject.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0, 0.85f, 0); col.height = 1.7f; col.radius = 0.4f;
            mateThing = mate.gameObject.AddComponent<Thing>();
            mateThing.Id = "mate"; mateThing.Title = MateName;
            mateThing.Dynamic = true; mateThing.Follow = mate.transform;
            mateThing.Menu = MateMenu;
            if (matePlate == null) MakeMatePlate();
            matePlateText.text = MateName;
            if (first)
            {
                Burst(You.Head, Pink);
                Toast(MateName + " is here! You're in the same town now. Tap them to say hi, or open Together on your phone to plan something.");
                if (openTogether) RefreshTogether();
            }
        }

        void DropMate()
        {
            ClearExtras(); MatePlaneGone(); MateSuitGone(); mateJoined = false; mateRides = false;
            PranksEnd();
            if (mate != null) Destroy(mate.gameObject);
            mate = null; mateThing = null; mateHello = ""; matePlace = "off"; mateShown = false;
            if (mateCar != null) Destroy(mateCar.gameObject);
            mateCar = null; mateCarKind = -1;
            if (matePlate != null) matePlate.gameObject.SetActive(false);
        }

        void MateState(string[] p)
        {
            if (mate == null) return; p = MateWoozy(p);
            matePlace = p[1];
            if (MateTrain() < 0) { mateWant = new Vector3(Pf(p[2]), Pf(p[3]), Pf(p[4])); mateYaw = Pf(p[5]); }
            int pose = Pi(p[6]);
            string clip = p[7];
            bool dance = p[8] == "1";
            var touch = (Groove.Mode)Pi(p[9]);
            float side = Pf(p[10]);
            int car = Pi(p[11]); bool flies = MatePlaneHeard(p, car); if (flies) car = -1;

            bool show = matePlace == "town" || matePlace == "visit" || (matePlace == "home" && visiting);
            mateShown = show && car < 0 && !flies;
            if (mate.gameObject.activeSelf != mateShown) { mate.gameObject.SetActive(mateShown); matePose = -1; }

            // Their car.
            if (show && car >= 0)
            {
                if (mateCar == null || mateCarKind != car)
                {
                    if (mateCar != null) Destroy(mateCar.gameObject);
                    var spec = CarSpec(car);
                    mateCar = Car.Spawn(transform, spec, new Vector3(Pf(p[12]), 0, Pf(p[13])), Pf(p[14]), null, spec.Kit == "rgs-monster-truck" ? 2.8f : 2.1f);
                    mateCar.Ai = true;
                    var theirs = mateCar.GetComponent<DirtBike>();
                    if (theirs != null) theirs.Seat(mate.Model, mate.Skin, mate.Hair, mate.Top, mate.Bottom, -1, -1, -1);
                    mateCarKind = car;
                }
                mateCarWant = new Vector3(Pf(p[12]), 0, Pf(p[13]));
                mateCarYaw = Pf(p[14]);
            }
            else if (mateCar != null) { Destroy(mateCar.gameObject); mateCar = null; mateCarKind = -1; }

            if (!mateShown) return;
            if (pose != matePose)
            {
                matePose = pose;
                mate.Body.localRotation = pose == 2 ? Quaternion.Euler(-90, 0, 0) : Quaternion.identity;
                if (pose == 1) mate.Freeze("sitdown");
                else mate.Play("idle");
            }
            if (pose == 0) mate.Play(clip, false, clip == "pickup" || clip == "victory");
            mateDance.Now = dance ? Groove.Mode.Dance : Groove.Mode.Off;
            mateTouch.Now = touch;
            mateTouch.Side = side;
        }

        Vector3 mateCarWant;
        float mateCarYaw;

        void MateTick()
        {
            if (mate != null && mateShown)
            {
                var t = mate.transform;
                if ((t.position - mateWant).magnitude > 8) t.position = mateWant;
                else t.position = Vector3.Lerp(t.position, mateWant, 1 - Mathf.Exp(-Time.unscaledDeltaTime * 12));
                t.rotation = Quaternion.Slerp(t.rotation, Quaternion.Euler(0, mateYaw, 0), 1 - Mathf.Exp(-Time.unscaledDeltaTime * 12));
            }
            if (mateCar != null)
            {
                var t = mateCar.transform;
                var want = mateCarWant; want.y = t.position.y;
                if ((t.position - want).magnitude > 12) t.position = want;
                else t.position = Vector3.Lerp(t.position, want, 1 - Mathf.Exp(-Time.unscaledDeltaTime * 10));
                t.rotation = Quaternion.Slerp(t.rotation, Quaternion.Euler(0, mateCarYaw, 0), 1 - Mathf.Exp(-Time.unscaledDeltaTime * 10));
            }
            UpdateMatePlate();

            // Visiting ends when you walk back out into town.
            if (visiting)
            {
                bool home = !InCar && AtHomeLot(You.transform.position);
                awayFromVisit = home ? 0 : awayFromVisit + Time.unscaledDeltaTime;
                if (awayFromVisit > 2.5f) { visiting = false; Toast("You headed back out into town."); }
            }

            // Hugs and kisses wear off; holding hands needs you side by side.
            if (touchUntil > 0 && Time.unscaledTime > touchUntil) { touchUntil = 0; myTouch.Now = Groove.Mode.Off; }
            if (touchUntil <= 0)
            {
                var near = mate != null && mateShown && (mate.transform.position - You.transform.position).magnitude < 2.2f;
                if (holdHands && near && !You.Sitting && !You.Lying && !InCar)
                {
                    myTouch.Now = Groove.Mode.Hand;
                    myTouch.Side = SideOf(mate.transform.position);
                }
                else if (together != "" && (You.Sitting || You.Lying) && near)
                {
                    myTouch.Now = Groove.Mode.Lean;
                    myTouch.Side = SideOf(mate.transform.position);
                }
                else myTouch.Now = Groove.Mode.Off;
            }
        }

        float SideOf(Vector3 p) => Vector3.Dot(You.transform.right, p - You.transform.position) >= 0 ? 1 : -1;

        void MakeMatePlate()
        {
            var bg = Ui.Panel("Plate partner", Hud.Root, new Color(0.35f, 0.08f, 0.2f, 0.78f), false, 2f);
            bg.raycastTarget = false;
            bg.transform.SetAsFirstSibling();
            matePlate = bg.rectTransform;
            matePlate.sizeDelta = new Vector2(140, 34);
            matePlateText = Ui.Label("Name", matePlate, MateName, 19, Color.white, true);
            matePlateText.raycastTarget = false;
            Ui.Stretch(matePlateText.rectTransform, 34, 10, 0, 0);
            var heart = new GameObject("Heart", typeof(RectTransform)).AddComponent<Image>();
            heart.transform.SetParent(matePlate, false);
            heart.sprite = Icons.Get("heart"); heart.color = Pink; heart.raycastTarget = false;
            Ui.Place(heart.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(10, 0), new Vector2(20, 20));
            matePlate.gameObject.SetActive(false);
        }

        void UpdateMatePlate()
        {
            if (matePlate == null) return;
            bool show = mate != null && mateShown && !Hud.Busy;
            Vector3 sp = Vector3.zero;
            if (show)
            {
                var head = mate.transform.position + Vector3.up * (matePose == 2 ? 0.9f : matePose == 1 ? 1.4f : 1.85f);
                sp = Rig.Cam.WorldToScreenPoint(head);
                show = sp.z > 0 && (mate.transform.position - Rig.Cam.transform.position).magnitude < 60;
            }
            if (matePlate.gameObject.activeSelf != show) matePlate.gameObject.SetActive(show);
            if (!show) return;
            matePlate.sizeDelta = new Vector2(MateName.Length * 11.5f + 56, 34);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(Hud.Root, sp, null, out var local);
            matePlate.anchorMin = matePlate.anchorMax = new Vector2(0.5f, 0.5f);
            matePlate.anchoredPosition = local;
        }

        /// The host's clock is the clock: the joining phone follows it.
        void MateTime(int day, float minute, int speed)
        {
            if (link == null || link.IsHost) return;
            float diff = Mathf.Abs(Save.minute - minute);
            diff = Mathf.Min(diff, 1440 - diff);
            if (diff > 4) Save.minute = Mathf.Clamp(minute, 0, 1439.9f);
            if (speed != Speed) { speedFromMate = true; SetSpeed(speed); speedFromMate = false; }
        }

        // ---------- Tap your partner ----------

        List<Hud.Choice> MateMenu()
        {
            var list = new List<Hud.Choice>();
            float d = mate == null ? 99 : (mate.transform.position - You.transform.position).magnitude;
            bool close = d < 7 && !InCar;
            list.Add(new Hud.Choice { Title = "Hug", Sub = close ? "A big one" : "Get a little closer", Enabled = close, Pick = () => StartCoroutine(Gesture("hug")) });
            list.Add(new Hud.Choice { Title = "Kiss on the cheek", Enabled = close, Pick = () => StartCoroutine(Gesture("kiss")) });
            list.Add(new Hud.Choice { Title = holdHands ? "Let go of their hand" : "Hold hands", Sub = holdHands ? null : "Walk side by side", Enabled = close || holdHands, Pick = () => { holdHands = !holdHands; link?.Send("G|" + (holdHands ? "hand" : "nohand"), true); if (holdHands) Burst(You.Head, Pink); } });
            list.Add(new Hud.Choice { Title = "Prank them", Icon = "face-with-tears-of-joy", Sub = "Water balloon, scare, TP, steal their car", Pick = OpenPranks });
            if (SuitCallable && suitLent == 0) list.Add(new Hud.Choice { Title = "Lend them a suit", Icon = "shield", Sub = "So you can fly together", Pick = Lend });
            list.Add(new Hud.Choice { Title = "Plan something together", Pick = OpenTogether });
            return list;
        }

        IEnumerator Gesture(string kind)
        {
            if (mate == null) yield break;
            You.ResetAll();
            var me = You.transform.position;
            var to = mate.transform.position - me; to.y = 0;
            if (to.magnitude > 0.8f)
            {
                You.WalkTo(mate.transform.position - to.normalized * (kind == "hug" ? 0.46f : 0.55f));
                float wait = 3;
                while (You.Moving && wait > 0) { wait -= Time.deltaTime; yield return null; }
            }
            if (mate == null) yield break;
            to = mate.transform.position - You.transform.position; to.y = 0;
            if (to.sqrMagnitude > 0.01f) You.transform.rotation = Quaternion.LookRotation(to);
            link?.Send("G|" + kind, true);
            Touch(kind == "hug" ? Groove.Mode.Hug : Groove.Mode.Kiss, kind == "hug" ? 4.5f : 2.5f);
        }

        void Touch(Groove.Mode mode, float seconds)
        {
            myTouch.Now = mode;
            myTouch.Side = mate != null ? SideOf(mate.transform.position) : 1;
            touchUntil = Time.unscaledTime + seconds;
            Burst(You.Head + Vector3.up * 0.2f, Pink);
            Sfx("jingle_skill", 0.35f);
            Save.needs[(int)Need.Social] = Mathf.Min(100, Save.needs[(int)Need.Social] + (mode == Groove.Mode.Hug ? 12 : 8));
        }

        void MateGesture(string kind)
        {
            if (kind == "hand") { holdHands = true; Hud.Say(MateName + " took your hand.", Pink, 2.5f); return; }
            if (kind == "nohand") { holdHands = false; return; }
            if (mate == null) return;
            if (!You.Sitting && !You.Lying && !InCar && You.Current == null)
            {
                var to = mate.transform.position - You.transform.position; to.y = 0;
                if (to.sqrMagnitude > 0.01f) You.transform.rotation = Quaternion.LookRotation(to);
            }
            Touch(kind == "hug" ? Groove.Mode.Hug : Groove.Mode.Kiss, kind == "hug" ? 4.5f : 2.5f);
            Hud.Say(kind == "hug" ? MateName + " gave you a hug." : MateName + " kissed your cheek.", Pink, 2.5f);
        }

        // ---------- Invites ----------

        void Invite(string kind)
        {
            if (!Linked || mate == null) return;
            if (Inside && kind != "club" && !(InCottage && AtHouse(kind)) && !(InBowl && kind == "bowling")) { Toast("Head outside first, then send the invite.", true); return; }
            invited = kind;
            // House plans happen at your place, or at theirs if you're already over there.
            link.Send("I|" + kind + "|" + (visiting ? "yours" : "mine"), true);
            Toast("Sent! Waiting for " + MateName + " to answer.");
            RefreshTogether();
        }

        void GotInvite(string kind, bool atTheirs)
        {
            Sfx("ui_open_002", 0.6f);
            Buzz();
            string where = AtHouse(kind) ? (atTheirs ? (MateOwnsCottage ? " at " + MateName + "'s cottage" : " at " + MateName + "'s place") : (OwnsCottage ? " at your cottage" : " at your place")) : "";
            string line = kind switch
            {
                "visit" => MateName + " wants you to come over.",
                "sleepover" => MateName + " wants a sleepover" + where + ".",
                "dinner" => MateName + " wants to have dinner together" + where + ".",
                "movie" => MateName + " wants a movie night on the couch" + where + ".",
                "coffee" => MateName + " wants to grab coffee at Bean & Bloom.",
                "picnic" => MateName + " wants a picnic by the pond in Maple Park.",
                "club" => MateName + " wants to go out to Club Nova.",
                "dunes" => MateName + " wants to ride the dunes at Sandline.",
                "cook" => MateName + " wants to cook dinner together" + where + ", step by step.",
                "bowling" => MateName + " wants to go bowling at Pinline Lanes.",
                _ => MateName + " wants to hang out.",
            };
            Hud.OpenStory("red-heart", KindTitle(kind), new Vector2(820, 420), out var body);
            var text = Ui.Label("Text", body, line + "\n\nYou'll both head there now.", 27, Color.white, false, TextAnchor.UpperLeft);
            Ui.Stretch(text.rectTransform, 0, 0, 0, 100);
            var yes = Hud.Pill(body, "Let's go", Pink, Color.white, 24, () =>
            {
                Hud.CloseModal();
                if (Inside && kind != "club" && !InCottage && !InBowl) { Toast("Head outside first. " + MateName + " is waiting.", true); link?.Send("D|" + kind, true); return; }
                link?.Send("A|" + kind + "|" + (atTheirs ? "yours" : "mine"), true);
                StartTogether(kind, AtHouse(kind) && atTheirs, 1);
            });
            Ui.Place((RectTransform)yes.transform, new Vector2(0, 0), new Vector2(0, 0), Vector2.zero, new Vector2(360, 74));
            var no = Hud.Pill(body, "Not now", new Color(1, 1, 1, 0.14f), Color.white, 24, () => { Hud.CloseModal(); link?.Send("D|" + kind, true); });
            Ui.Place((RectTransform)no.transform, new Vector2(1, 0), new Vector2(1, 0), Vector2.zero, new Vector2(260, 74));
        }

        /// theyAreAtTheirs: from their side, "mine" means the plan is at their place... which, for
        /// you as the one who asked, means it's at yours unless you were the one visiting.
        void InviteAnswered(string kind, bool yes, bool hostIsThem)
        {
            invited = "";
            if (!yes) { Toast(MateName + " can't right now."); if (openTogether) RefreshTogether(); return; }
            Hud.CloseModal();
            Hud.Say(MateName + " said yes!", Pink, 2.5f);
            // They answered "yours" when it's at your house: you stay home.
            StartTogether(kind, AtHouse(kind) && hostIsThem, 0);
        }

        void StartTogether(string kind, bool goVisit, int seat)
        {
            if (Inside && !(kind == "club" && InClub) && !InCottage && !InBowl) { Toast("Head outside to join " + MateName + ".", true); return; }
            together = kind;
            holdHands = false;
            // House plans with a host who lives at Cedar Cottage happen there, across the city.
            if (AtHouse(kind) && (goVisit ? MateOwnsCottage : OwnsCottage))
            {
                visiting = false;
                if (kind == "visit")
                {
                    together = "";
                    if (InCottage) { Toast(MateName + " is coming over!"); return; }
                }
                else together = "";
                CottagePlan(kind, seat, goVisit);
                return;
            }
            if (kind == "bowling") { visiting = false; BowlTogether(seat); return; }
            if (InCottage) LeaveCottage();
            if (InBowl) LeaveBowl();
            if (InCar) ExitCar();
            if (AtHouse(kind))
            {
                visiting = goVisit;
                awayFromVisit = 0;
                if (kind == "visit")
                {
                    if (goVisit) { Hop(DoorOut, 0); Toast("You're at " + MateName + "'s front door. Walk on in!"); }
                    else
                    {
                        if (!AtHomeLot(You.transform.position)) Hop(DoorIn, 0);
                        Toast(MateName + " is coming over!");
                    }
                    together = "";
                    return;
                }
                if (kind == "cook")
                {
                    Hop(seat == 0 ? DoorIn : DoorIn + new Vector3(0.8f, 0, 0), 0);
                    CookTogether(seat);
                    return;
                }
                var t = seats[kind][seat];
                Hop(t.Stand, t.Face);
                GoTo(t, t.Acts[0].Name);
                if (kind == "sleepover") Toast(goVisit ? "Sleepover at " + MateName + "'s place." : "Sleepover at your place.");
                return;
            }
            visiting = false;
            switch (kind)
            {
                case "coffee":
                case "picnic":
                {
                    var t = seats[kind][seat];
                    Hop(t.Stand, t.Face);
                    GoTo(t, t.Acts[0].Name);
                    break;
                }
                case "club":
                    if (!InClub)
                    {
                        Hop(Town.ClubStand + new Vector3(seat == 0 ? -0.8f : 0.8f, 0, 0), 0);
                        EnterClub();
                    }
                    together = "";
                    break;
                case "dunes":
                    Hop(Town.RentalDoor + new Vector3(seat == 0 ? -1.2f : 1.2f, 0, -1.4f), 180);
                    Toast("Sandline Dunes! Pick a ride on the lot.");
                    together = "";
                    break;
            }
        }

        /// A quick trip across town for plans together (no driving there and back).
        void Hop(Vector3 at, float yaw)
        {
            if (InCar) ExitCar();
            You.ResetAll();
            You.Grid = null;
            You.Place(at, yaw);
            Rig.Mode = CameraRig.View.Overview;
            Rig.Bounds = Town.CamBounds;
            Rig.FollowTarget = You.transform;
            Rig.Focus = at;
            Rig.Snap();
            Sfx("ui_open_002", 0.4f);
        }

        void TogetherDone(string kind)
        {
            if (kind.StartsWith("c:")) kind = kind.Substring(2);
            if (together == kind) together = "";
            if (kind == "sleepover" && Save.First("sleepover")) Burst(You.Head, Pink);
        }

        void EndTogether(bool tell)
        {
            if (together == "") return;
            if (tell) link?.Send("X|" + together, true);
            if (together == "bowling") StopBowling(false);
            if (together == "cook") StopCooking(false);
            together = "";
            if (You.Current != null && You.Current.Thing != null && You.Current.Thing.Id.StartsWith("together:")) You.CancelAll();
        }

        // ---------- The Together app ----------

        bool openTogether;
        int togetherGen;

        void OpenTogether()
        {
            Hud.CloseModal();
            Hud.CloseMenu();
            openTogether = true;
            RefreshTogether();
        }

        void RefreshTogether()
        {
            if (!openTogether) return;
            var card = Hud.OpenModal("", new Vector2(1160, 690), out var body);
            card.GetComponent<Image>().color = PhoneBg;
            var watcher = card.gameObject.AddComponent<TogetherWatcher>();
            watcher.Life = this;
            watcher.Gen = ++togetherGen;
            watcher.Seen = link == null ? CoopLink.State.Off : link.Now;
            watcher.Mate = mate != null;
            watcher.Invited = invited;

            var head = Ui.Panel("Head", card, Shapes.Hex("#FF5C8A"), false, 2.5f);
            Ui.Place(head.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -40), new Vector2(470, 420));
            var hi = new GameObject("Icon", typeof(RectTransform)).AddComponent<Image>();
            hi.transform.SetParent(head.transform, false);
            hi.sprite = Icons.Get("heart"); hi.raycastTarget = false;
            Ui.Place(hi.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 70), new Vector2(170, 170));
            var title = Ui.Label("Title", head.transform, "Together", 36, Color.white, true, TextAnchor.MiddleLeft);
            Ui.Place(title.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(34, 82), new Vector2(400, 60));
            var sub = Ui.Label("Sub", head.transform, "Same town, live, with your person.", 18, new Color(1, 1, 1, 0.85f), false, TextAnchor.MiddleLeft);
            Ui.Place(sub.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(34, 44), new Vector2(420, 34));

            var page = Ui.Rect("Page", card);
            Ui.Place(page, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-60, -40), new Vector2(520, 620));

            Text Line(string text, float y, int size, Color color, bool bold = false, float h = 40)
            {
                var l = Ui.Label("Line", page, text, size, color, bold, TextAnchor.UpperLeft);
                Ui.Place(l.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(4, y), new Vector2(512, h));
                return l;
            }
            Button Wide(string text, float y, Color bg, Color fg, Action click, float h = 72)
            {
                var b = Hud.Pill(page, text, bg, fg, 24, click);
                Ui.Place((RectTransform)b.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, y), new Vector2(512, h));
                return b;
            }
            var close = Hud.Pill(card, "Close", new Color(1, 1, 1, 0.12f), Color.white, 20, () => { openTogether = false; Hud.CloseModal(); });
            Ui.Place((RectTransform)close.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(40, 130), new Vector2(470, 76));

            var state = link == null ? CoopLink.State.Off : link.Now;
            if (!CoopReady && !Shooting)
            {
                Line("Almost ready", 0, 28, Color.white, true);
                Line("Playing together switches on in the next update. When it does, one of you opens a world and the other joins it.", -48, 22, Hud.Muted, false, 140);
                return;
            }
            if (state == CoopLink.State.Starting)
            {
                Line("Connecting...", 0, 30, Color.white, true);
                Wide("Cancel", -80, new Color(1, 1, 1, 0.14f), Color.white, () => { CoopStop(); RefreshTogether(); });
                return;
            }
            if (state == CoopLink.State.Waiting && (mate != null || !link.IsHost))
            {
                Line(mate != null ? "Reconnecting to " + MateName + "..." : "Connecting to your partner...", 0, 26, Color.white, true);
                Line("This happens when one of you leaves the game for a moment. It picks back up on its own.", -50, 20, Hud.Muted, false, 80);
                Wide("Stop playing together", -150, new Color(1, 1, 1, 0.14f), Color.white, () => { CoopStop(); RefreshTogether(); });
                return;
            }
            if (state == CoopLink.State.Waiting && link.IsHost)
            {
                Line("Your world is open", 0, 28, Hud.Mint, true);
                Line("\"" + WorldName(Save.name) + "\" is in your partner's list now. On their phone: Together, then tap your world under Join a world. That's it.", -44, 20, Color.white, false, 90);
                Line("Or they can type this code:  " + link.Code, -140, 20, Hud.Muted, true);
                Line("You can close this and keep playing. Keep the game open until they're in.", -186, 18, Hud.Gold, false, 50);
                Line("Waiting for them to join...", -246, 22, Color.white, true);
                Wide("Close my world", -290, new Color(1, 1, 1, 0.14f), Color.white, () => { CoopStop(); RefreshTogether(); });
                return;
            }
            if (state != CoopLink.State.Connected || mate == null)
            {
                Line("Play with your partner", 0, 28, Color.white, true);
                Line("You'll see each other walk and drive around town, visit each other's houses, and plan sleepovers, dinners, movie nights and dates.", -44, 20, Hud.Muted, false, 100);
                if (state == CoopLink.State.Failed && link != null) Line("That didn't work: " + link.Error, -150, 19, Hud.Coral, false, 56);
                if (state == CoopLink.State.Connected) Line("Connected! Saying hi...", -150, 21, Hud.Mint, true);
                Wide("Open my world", -200, Pink, Color.white, () => { CoopHost(); RefreshTogether(); });
                Line("Join a world", -286, 20, Hud.Muted, true);
                if (Time.unscaledTime - worldsAt > 6 && !findingWorlds) FindWorlds();
                if (worlds == null || (findingWorlds && worlds.Count == 0)) Line("Looking for open worlds...", -318, 20, Color.white, false);
                else if (worlds.Count == 0) Line("No open worlds yet. Ask your partner to tap Open my world.", -318, 19, Color.white, false, 50);
                else
                    for (int i = 0; i < Mathf.Min(worlds.Count, 3); i++)
                    {
                        var (wid, wname) = worlds[i];
                        var wb = Hud.Pill(page, "Join " + wname, Hud.Mint, Hud.Ink, 22, () => { JoinWorld(wid, wname); RefreshTogether(); });
                        Ui.Place((RectTransform)wb.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(4, -318 - i * 66), new Vector2(512, 58));
                    }
                var refresh = Hud.Pill(page, "Refresh", new Color(1, 1, 1, 0.12f), Color.white, 18, () => { worldsAt = -99; FindWorlds(); });
                Ui.Place((RectTransform)refresh.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-4, -282), new Vector2(130, 40));
                float cy = -318 - Mathf.Max(1, Mathf.Min(worlds?.Count ?? 1, 3)) * 66 - 10;
                var field = Ui.Panel("Field", page, new Color(1, 1, 1, 0.1f), false, 2f);
                Ui.Place(field.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(4, cy), new Vector2(300, 60));
                var text = Ui.Label("Text", field.transform, "", 30, Color.white, true, TextAnchor.MiddleLeft);
                text.raycastTarget = true;
                Ui.Stretch(text.rectTransform, 20, 20, 4, 4);
                var hint = Ui.Label("Hint", field.transform, "or a code", 26, new Color(1, 1, 1, 0.35f), false, TextAnchor.MiddleLeft);
                Ui.Stretch(hint.rectTransform, 20, 20, 4, 4);
                var input = field.gameObject.AddComponent<InputField>();
                input.textComponent = text; input.placeholder = hint;
                input.characterLimit = 6;
                input.characterValidation = InputField.CharacterValidation.Alphanumeric;
                input.onValueChanged.AddListener(v => { var up = v.ToUpperInvariant(); if (up != v) input.text = up; });
                var join = Hud.Pill(page, "Join", Hud.Mint, Hud.Ink, 24, () => { CoopJoin(input.text); RefreshTogether(); });
                Ui.Place((RectTransform)join.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-4, cy), new Vector2(196, 60));
                return;
            }

            // Connected.
            string where = !mateShown && matePlace == "home" ? "At home" : matePlace == "private" ? "Busy" : matePlace == "visit" ? "At your place" : matePlace == "home" ? "Here with you" : mateCar != null ? "Driving · " + Mathf.RoundToInt((mateCar.transform.position - You.transform.position).magnitude) + " m away" : "In town · " + Mathf.RoundToInt((mate.transform.position - You.transform.position).magnitude) + " m away";
            Line(MateName, 0, 32, Color.white, true, 44);
            Line(where + (together != "" ? "  ·  " + KindTitle(together) : ""), -46, 21, Hud.Mint, true);
            if (invited != "") Line("Waiting on " + MateName + " to answer: " + KindTitle(invited) + "...", -80, 19, Hud.Gold, false);
            float y = -118;
            for (int i = 0; i < Kinds.Length; i++)
            {
                var kind = Kinds[i];
                int col = i % 2, row = i / 2;
                string label = kind == "visit" && visiting ? "Invite them back" : KindTitle(kind);
                if (kind == "visit" && visiting) continue;
                var b = Hud.Pill(page, label, new Color(1, 1, 1, 0.1f), Color.white, 21, () => Invite(kind));
                b.interactable = invited == "";
                Ui.Place((RectTransform)b.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(4 + col * 260, y - row * 66), new Vector2(252, 58));
                var ic = new GameObject("Icon", typeof(RectTransform)).AddComponent<Image>();
                ic.transform.SetParent(b.transform, false);
                ic.sprite = Icons.Get(KindIcon(kind)); ic.color = Pink; ic.raycastTarget = false;
                Ui.Place(ic.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(14, 0), new Vector2(28, 28));
            }
            y -= ((Kinds.Length + 1) / 2) * 66 + 6;
            var meet = Hud.Pill(page, "Meet up", Pink, Color.white, 22, () => { openTogether = false; Hud.CloseModal(); MeetUp(); });
            Ui.Place((RectTransform)meet.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(4, y), new Vector2(252, 64));
            var leave = Hud.Pill(page, together != "" ? "Stop plans" : "Leave game", new Color(1, 1, 1, 0.14f), Color.white, 21, () =>
            {
                if (together != "") { EndTogether(true); RefreshTogether(); }
                else { CoopStop(); RefreshTogether(); }
            });
            Ui.Place((RectTransform)leave.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(264, y), new Vector2(252, 64));
            VoiceRow(page, y - 70);
            CottageRow(page, y - 136);
        }

        /// Pop over next to your partner (if they're out in town).
        void MeetUp()
        {
            if (mate == null) return;
            if (!mateShown && mateCar == null) { Toast(matePlace == "home" ? MateName + " is at home. Send a \"Come over\" invite instead." : MateName + " is busy right now.", true); return; }
            if (Inside) { Toast("Head outside first.", true); return; }
            if (mateCar != null) { Toast(MateName + " is driving. Catch them when they park.", true); return; }
            var at = mate.transform.position - mate.transform.forward * 1.2f + mate.transform.right * 0.6f; at.y = 0;
            Hop(at, mate.transform.eulerAngles.y);
            Burst(You.Head, Pink);
        }

        /// Redraws the app when the connection changes while it's open.
        class TogetherWatcher : MonoBehaviour
        {
            public Life Life;
            public CoopLink.State Seen;
            public bool Mate;
            public string Invited;
            public int Gen;

            void Update()
            {
                var now = Life.link == null ? CoopLink.State.Off : Life.link.Now;
                bool mate = Life.mate != null;
                if ((now != Seen || mate != Mate || Life.invited != Invited) && Life.openTogether && Life.togetherGen == Gen) Life.RefreshTogether();
            }

            // Closed some other way (the X, a tap outside, another card): the app is shut.
            void OnDestroy() { if (Life != null && Life.togetherGen == Gen) Life.openTogether = false; }
        }

        // ---------- Screenshot tour ----------

        IEnumerator CoopShots(Func<string, float, IEnumerator> snap)
        {
            void Cam(Vector3 focus, float yaw, float pitch, float dist) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = focus; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = dist; }
            Hud.CloseModal();
            if (InCar) ExitCar();
            You.ResetAll();
            Save.day = 5; Save.minute = 19 * 60;

            // The app before connecting.
            openTogether = true;
            RefreshTogether();
            yield return snap("209-together-app", 1.0f);
            openTogether = false;
            Hud.CloseModal();

            // A pretend partner, fed the same lines the network would deliver.
            link = null;
            Heard("H|Jess|Casual2_Female|2|4|3|1|0|0|1");
            Hop(new Vector3(-60, 0, -40), 0);
            Heard("S|town|-59.2|0|-38.8|200|0|idle|0|0|1|-1|0|0|0");
            for (int i = 0; i < 20; i++) { MateTick(); yield return null; }
            Cam(new Vector3(-59.6f, 1, -39.4f), 20, 22, 7);
            yield return snap("210-partner-in-town", 1.0f);

            // A hug.
            You.transform.rotation = Quaternion.LookRotation(mate.transform.position - You.transform.position);
            Heard("S|town|-59.4|0|-39.4|180|0|idle|0|5|1|-1|0|0|0");
            Touch(Groove.Mode.Hug, 4);
            You.Place(new Vector3(-59.4f, 0, -40.0f), 0);
            for (int i = 0; i < 20; i++) { MateTick(); yield return null; }
            Cam(new Vector3(-59.4f, 1.1f, -39.7f), 70, 14, 4.5f);
            yield return snap("211-hug", 0.8f);
            myTouch.Now = Groove.Mode.Off; touchUntil = 0;

            // Movie night on the couch.
            visiting = false;
            together = "movie";
            var a = seats["movie"][0];
            Hop(a.Stand, a.Face);
            You.Enqueue(a, a.Acts[0]);
            Heard("S|visit|3.55|0.4|0.62|0|1|sitdown|0|8|-1|-1|0|0|0");
            SetSpeed(1);
            for (int i = 0; i < 120; i++) { MateTick(); yield return null; }
            Cam(new Vector3(3.0f, 1.0f, 1.0f), 180, 18, 5.5f);
            yield return snap("212-movie-night", 1.0f);
            You.ResetAll();

            // The app, connected.
            together = "";
            var fake = new CoopLink();
            fake.Pretend();
            link = fake;
            matePlace = "town";
            openTogether = true;
            RefreshTogether();
            yield return snap("213-together-connected", 1.0f);
            openTogether = false;
            Hud.CloseModal();

            // An invite.
            GotInvite("sleepover", true);
            yield return snap("214-invite", 1.0f);
            Hud.CloseModal();

            link = null;
            DropMate();
            together = ""; visiting = false;
        }
    }
}

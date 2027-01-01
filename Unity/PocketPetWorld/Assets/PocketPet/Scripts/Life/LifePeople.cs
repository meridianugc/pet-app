using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Phase 5: the people of the town. Nine townsfolk keep their own day, remember what you
    /// talk about, open up as you get closer, can become friends or more, and drop by your home.
    public partial class Life
    {
        class Townie
        {
            public People.Person P;
            public Bond B;
            Avatar look; public Func<Avatar> Make;
            /// Their body. The ones in other cities only have one while you're around.
            public Avatar Look => look != null ? look : look = Make();
            public bool Made => look != null; public bool Far;
            /// Is this their body? Asking Look instead would make one on the spot for somebody in another city.
            public bool Is(Avatar a) => look != null && look == a;
            public void Drop() { if (look != null) UnityEngine.Object.Destroy(look.gameObject); if (Plate != null) UnityEngine.Object.Destroy(Plate.gameObject); look = null; Spot = null; Sitting = false; Route.Clear(); }
            public Thing Spot;
            public RectTransform Plate; public Text PlateText; public Image PlateHeart;
            public int Mode;                 // 0 out and about, 1 visiting you, 2 on a date, 3 home for the night
            public int SpotIndex = -1;
            public int Index;
            public bool Sitting;
            public readonly List<Vector3> Route = new List<Vector3>();
            public Vector3 GoalAt; public float GoalYaw; public bool GoalSit;
            public Action Arrived;
            public float Wander;
            public Vector3 Head => Look.transform.position + Vector3.up * (Sitting ? 1.5f : 2.05f);
            public bool Out => look != null && look.gameObject.activeSelf;
        }

        readonly List<Townie> townies = new List<Townie>();
        Transform peopleRoot;
        Townie guest; long guestUntil = -1; bool guestSeated;
        Townie dateWith; int dateSpot = -1; long dateUntil = -1;
        readonly Thing[] dateThings = new Thing[8];
        Townie replyFrom; float replyClock;
        float scheduleClock, placeShare; int placeAt;
        static readonly Color Pink = Shapes.Hex("#FF7FB0");

        static readonly Vector3 CafeAt = new Vector3(-73, 0, -41.5f);
        static readonly Vector3 PicnicAt = new Vector3(-64, 0, -78.5f);
        static Vector3 CafeTable => CafeAt + new Vector3(-2.6f, 0, -4.6f);
        static readonly Vector3 Armchair = new Vector3(0.6f, 0, 2.0f);
        static readonly Vector3[] VisitIn = { new Vector3(-3f, 0, -7.8f), new Vector3(5.5f, 0, -7.8f), new Vector3(5.5f, 0, -0.6f), new Vector3(5.5f, 0, 0.7f), new Vector3(5.0f, 0, 1.6f), new Vector3(1.55f, 0, 1.95f) };
        static readonly string[] DateNames = { "Coffee at the Bean & Bloom cart", "Picnic by the pond", "Sunset on Sunset Pier", "Dinner at Tiki Tide", "Bonfire on the beach", "Hot springs under the stars", "Skating at the Pinecrest rink", "Cocoa by the ski lodge fire" };
        static readonly int[] DateCost = { 14, 20, 30, 80, 25, 24, 16, 10 };

        // ---------- Set up ----------

        void SetUpPeople()
        {
            peopleRoot = new GameObject("People").transform;
            peopleRoot.SetParent(transform, false);
            peopleRoot.position = Vector3.zero;
            peopleRoot.rotation = Quaternion.identity;

            // Two of the park benches are favorite seats.
            foreach (var (spot, bench) in new[] { (3, 1), (4, 5) })
            {
                float a = (bench + 0.5f) / 6f * Mathf.PI * 2;
                var p = Town.PondCenter + new Vector2(Mathf.Cos(a) * (Town.PondSize.x + 7.3f), Mathf.Sin(a) * (Town.PondSize.y + 7.3f));
                var at = new Vector3(p.x, 0, p.y);
                float yaw = Quaternion.LookRotation(new Vector3(Town.PondCenter.x - p.x, 0, Town.PondCenter.y - p.y)).eulerAngles.y;
                People.Spots[spot] = (at, yaw, true, "Maple Park");
            }

            BuildDateSpots();

            for (int i = 0; i < People.All.Length; i++)
            {
                var p = People.All[i];
                var b = Save.bonds.Find(x => x.id == p.Id);
                if (b == null) { b = new Bond { id = p.Id }; Save.bonds.Add(b); }
                var t = new Townie { P = p, B = b, Index = i }; townies.Add(t);
                t.Make = () =>
                {
                    var look = Avatar.Spawn(peopleRoot, p.Model, p.Skin, p.Hair, p.Top, p.Bottom, p.Name);
                    var col = look.gameObject.AddComponent<CapsuleCollider>();
                    col.center = new Vector3(0, 0.85f, 0); col.height = 1.7f; col.radius = 0.4f;
                    var thing = look.gameObject.AddComponent<Thing>();
                    thing.Id = "person:" + p.Id;
                    thing.Dynamic = true;
                    thing.Follow = look.transform;
                    t.Spot = thing;
                    thing.Menu = () => PersonMenu(t);
                    MakePlate(t);
                    return look;
                };
                PlaceForNow(t, true);
            }

            // While a guest sits in the armchair, it's taken.
            var arm = Home.Things.Find(x => x.Id == "armchair");
            if (arm != null)
                foreach (var a in arm.Acts)
                {
                    var before = a.Blocked;
                    a.Blocked = s => guestSeated ? guest.P.First + " is sitting there" : before?.Invoke(s);
                }

            phone.Acts.RemoveAll(a => a.Name == "Call a friend" || a.Name == "Text a friend");
            phone.Acts.Insert(0, new Act { Name = "People", Minutes = 0, Prop = "phone", OnDone = l => l.OpenPeopleApp() });
            You.Started += j => { var t = TownieOf(j.Thing); if (t != null) StopFor(t); };
        }

        Townie TownieOf(Thing thing) => thing == null ? null : townies.Find(t => t.Spot == thing);

        void MakePlate(Townie t)
        {
            var bg = Ui.Panel("Plate " + t.P.First, Hud.Root, new Color(0.09f, 0.11f, 0.18f, 0.72f), false, 2f);
            bg.raycastTarget = false;
            bg.transform.SetAsFirstSibling();
            t.Plate = bg.rectTransform;
            t.Plate.sizeDelta = new Vector2(120, 34);
            t.PlateText = Ui.Label("Name", t.Plate, t.P.First, 19, Color.white, true);
            t.PlateText.raycastTarget = false;
            Ui.Stretch(t.PlateText.rectTransform, 12, 12, 0, 0);
            var heart = new GameObject("Heart", typeof(RectTransform)).AddComponent<Image>();
            heart.transform.SetParent(t.Plate, false);
            heart.sprite = Icons.Get("heart"); heart.color = Pink; heart.raycastTarget = false;
            Ui.Place(heart.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(10, 0), new Vector2(20, 20));
            t.PlateHeart = heart;
            t.Plate.gameObject.SetActive(false);
        }

        void BuildDateSpots()
        {
            ClearTrees(CafeAt + new Vector3(0, 0, -2), 7.5f);
            ClearTrees(PicnicAt, 4.5f);
            var wood = Look.Wood("#B98A5E", 1);
            var brown = Shapes.Mat(Shapes.Hex("#7A4E33"), 0.4f);
            var cream = Shapes.Mat(Shapes.Hex("#FBF3E4"), 0.3f);

            // The Bean & Bloom coffee cart, with two little tables.
            var cart = new GameObject("Bean & Bloom cart").transform;
            cart.SetParent(peopleRoot, false);
            cart.position = CafeAt;
            Shapes.RoundedBox(cart, new Vector3(0, 0.55f, 0), new Vector3(2.6f, 1.1f, 1.1f), brown, "Counter", false, 0.05f);
            Shapes.RoundedBox(cart, new Vector3(0, 1.12f, -0.05f), new Vector3(2.75f, 0.06f, 1.25f), cream, "Top", false, 0.02f);
            foreach (var x in new[] { -1.25f, 1.25f }) Shapes.Box(cart, new Vector3(x, 1.75f, 0.35f), new Vector3(0.07f, 1.3f, 0.07f), brown, "Pole");
            for (int i = 0; i < 6; i++)
                Shapes.Box(cart, new Vector3(-1.32f + i * 0.53f, 2.45f, -0.05f), new Vector3(0.53f, 0.08f, 1.5f), i % 2 == 0 ? brown : cream, "Awning");
            Shapes.Cylinder(cart, new Vector3(-0.7f, 1.3f, -0.1f), new Vector3(0.28f, 0.34f, 0.28f), Shapes.Mat(Shapes.Hex("#C8CDD6"), 0.7f), "Espresso machine");
            for (int i = 0; i < 4; i++) Shapes.Cylinder(cart, new Vector3(0.3f + i * 0.2f, 1.22f, -0.3f), new Vector3(0.1f, 0.07f, 0.1f), cream, "Cup");
            Town.Sign(CafeAt + new Vector3(0, 2.05f, -0.62f), 180, "Bean & Bloom", "#7A4E33", 2.3f, 0.5f, cart);
            Town.Solids.Add(new Rect(CafeAt.x - 1.4f, CafeAt.z - 0.65f, 2.8f, 1.3f));
            Car.Solids.Add(new Rect(CafeAt.x - 1.4f, CafeAt.z - 0.65f, 2.8f, 1.3f));
            foreach (var (tableAt, idx) in new[] { (CafeTable, 0), (CafeAt + new Vector3(2.6f, 0, -4.6f), -1) })
            {
                var table = new GameObject("Cafe table").transform;
                table.SetParent(peopleRoot, false);
                table.position = tableAt;
                var top = Catalog.Spawn(table, new[] { "tableRound", "tableCoffee" }, Vector3.zero, 0, new Vector3(0.85f, 0.75f, 0.85f), true, "Table");
                top.transform.localPosition = Vector3.zero;
                foreach (var (dx, yaw) in new[] { (-0.72f, 90f), (0.72f, 270f) })
                {
                    var chair = Catalog.Spawn(table, new[] { "chair", "chairCushion" }, new Vector3(dx, 0, 0), yaw + 180, new Vector3(0.5f, 0.95f, 0.5f), true, "Chair");
                    chair.transform.localPosition = new Vector3(dx, 0, 0);
                }
                var umbrella = Shapes.Cylinder(table, new Vector3(0, 1.35f, 0), new Vector3(0.05f, 1.3f, 0.05f), cream, "Umbrella pole");
                Shapes.Cylinder(table, new Vector3(0, 2.35f, 0), new Vector3(2.0f, 0.06f, 2.0f), Shapes.Mat(Shapes.Hex(idx == 0 ? "#E86A9A" : "#3E9E5C"), 0.35f), "Umbrella");
                var box = table.gameObject.AddComponent<BoxCollider>();
                box.center = new Vector3(0, 0.6f, 0); box.size = new Vector3(2.0f, 1.2f, 1.0f);
                var thing = table.gameObject.AddComponent<Thing>();
                thing.Id = "cafe" + (idx == 0 ? "" : "2");
                thing.Title = "Bean & Bloom table";
                thing.Stand = tableAt + new Vector3(-1.35f, 0, -0.2f); thing.Face = 90;
                thing.Seat = tableAt + new Vector3(-0.72f, 0, 0); thing.SeatYaw = 90; thing.SeatHeight = 0.45f;
                thing.Add(new Act { Name = "Have a latte", Minutes = 30, Cost = 5, Main = Need.Energy, Gain = 14, Also = new[] { (Need.Fun, 16f) }, Pose = Pose.Sit, Prop = "mug", Line = "Mmm, oat milk latte." });
                if (idx == 0)
                {
                    thing.Add(new Act { Name = "Have the date", Minutes = 60, Cost = DateCost[0], Main = Need.Social, Gain = 70, Also = new[] { (Need.Fun, 30f) }, Trains = Skill.Charisma, Xp = 25, Pose = Pose.Sit, Prop = "mug", Line = "This place is cute, right?",
                        Blocked = s => dateWith == null || dateSpot != 0 ? "No date planned here" : null, OnDone = l => l.RunDate() });
                    dateThings[0] = thing;
                }
            }

            // A picnic table by the pond.
            var pic = new GameObject("Picnic table").transform;
            pic.SetParent(peopleRoot, false);
            pic.position = PicnicAt;
            Shapes.RoundedBox(pic, new Vector3(0, 0.75f, 0), new Vector3(1.9f, 0.07f, 0.85f), wood, "Top", false, 0.02f);
            foreach (var z in new[] { -0.72f, 0.72f }) Shapes.RoundedBox(pic, new Vector3(0, 0.44f, z), new Vector3(1.9f, 0.06f, 0.32f), wood, "Bench", false, 0.02f);
            foreach (var x in new[] { -0.75f, 0.75f })
            {
                Shapes.Box(pic, new Vector3(x, 0.37f, 0), new Vector3(0.07f, 0.74f, 0.07f), wood, "Leg");
                Shapes.Box(pic, new Vector3(x, 0.21f, 0), new Vector3(0.07f, 0.07f, 1.7f), wood, "Brace");
            }
            Shapes.RoundedBox(pic, new Vector3(0.1f, 0.795f, 0), new Vector3(1.0f, 0.02f, 0.6f), Shapes.Mat(Shapes.Hex("#D9443A"), 0.2f), "Cloth", false, 0.01f);
            Shapes.RoundedBox(pic, new Vector3(-0.45f, 0.9f, 0.05f), new Vector3(0.42f, 0.22f, 0.3f), Look.Wood("#C9945E", 1), "Basket", false, 0.04f);
            var pbox = pic.gameObject.AddComponent<BoxCollider>();
            pbox.center = new Vector3(0, 0.5f, 0); pbox.size = new Vector3(2.0f, 1.0f, 1.8f);
            var pthing = pic.gameObject.AddComponent<Thing>();
            pthing.Id = "picnic";
            pthing.Title = "Picnic table";
            pthing.Stand = PicnicAt + new Vector3(0, 0, -1.35f); pthing.Face = 0;
            pthing.Seat = PicnicAt + new Vector3(0, 0, -0.72f); pthing.SeatYaw = 0; pthing.SeatHeight = 0.45f;
            pthing.Add(new Act { Name = "Sit and enjoy the view", Minutes = 30, Main = Need.Fun, Gain = 18, Also = new[] { (Need.Energy, 4f) }, Pose = Pose.Sit, Line = "What a view." });
            pthing.Add(new Act { Name = "Have the date", Minutes = 60, Cost = DateCost[1], Main = Need.Social, Gain = 70, Also = new[] { (Need.Hunger, 40f), (Need.Fun, 30f) }, Trains = Skill.Charisma, Xp = 25, Pose = Pose.Sit, Prop = "plate", Line = "I packed sandwiches!",
                Blocked = s => dateWith == null || dateSpot != 1 ? "No date planned here" : null, OnDone = l => l.RunDate() });
            dateThings[1] = pthing;
        }

        // ---------- Where people are ----------

        static int Slot(float minute) => minute < 7 * 60 || minute >= 22 * 60 ? -1 : minute < 12 * 60 ? 0 : minute < 18 * 60 ? 1 : 2;

        (Vector3 at, float yaw, bool sit) SpotFor(Townie t, int spot)
        {
            var s = People.Spots[spot];
            var rot = Quaternion.Euler(0, s.yaw, 0);
            // Friends sharing a spot stand side by side instead of in each other.
            int nth = 0;
            foreach (var o in townies) { if (o == t) break; if (o.SpotIndex == spot && o.Mode == 0) nth++; }
            if (s.sit) return (s.at + rot * new Vector3(nth % 2 == 0 ? -0.45f : 0.45f, 0, 0.05f), s.yaw, true);
            return (s.at + rot * new Vector3((nth % 2 == 0 ? -1 : 1) * (0.6f + nth * 0.5f), 0, 0), s.yaw, false);
        }

        bool Seen(Vector3 p)
        {
            var v = Rig.Cam.WorldToViewportPoint(p + Vector3.up);
            return v.z > 0 && v.z < 75 && v.x > -0.15f && v.x < 1.15f && v.y > -0.15f && v.y < 1.15f;
        }

        /// Puts someone where they'd be at this hour (when nobody is watching).
        void PlaceForNow(Townie t, bool force)
        {
            int slot = Slot(Save.minute);
            if (t.Index >= HomeFolk && !NearFolk(t, slot)) return;
            if (slot < 0)
            {
                if (!t.Made) { t.Mode = 3; t.SpotIndex = -1; return; }
                if (force || !Seen(t.Look.transform.position)) { t.Look.gameObject.SetActive(false); t.Mode = 3; t.SpotIndex = -1; }
                return;
            }
            int spot = t.P.Spots[slot];
            if (!force && t.Out && t.SpotIndex == spot) return;
            var (at, yaw, sit) = SpotFor(t, spot);
            if (!force && (Seen(at) && !t.Out)) return;   // don't pop in right in front of you
            t.SpotIndex = spot;
            t.Mode = 0;
            t.Look.gameObject.SetActive(true);
            if (!force && t.Out && Seen(t.Look.transform.position))
            {
                // Seen leaving: stroll off toward the next place.
                SendTo(t, at, yaw, sit, null);
                return;
            }
            Arrive(t, at, yaw, sit);
        }

        const int HomeFolk = 9; bool cornersFound; int cornerAt;

        /// The people in other cities are only a name and a place until you're in the neighborhood. True when they should be there in person.
        bool NearFolk(Townie t, int slot)
        {
            if (!cornersFound) { if (Town.Net != null && Town.Net.Ready) FindCorner(); if (!cornersFound) return false; }
            if (t.Mode != 0 && t.Mode != 3) return true;
            t.Far = false; if (slot < 0) return true;
            int spot = t.P.Spots[slot]; var s = People.Spots[spot]; float d = Flat(s.at - You.transform.position).magnitude;
            if (d < 150 && s.at != Vector3.zero) return true;
            if (t.Made && t.Out && Seen(t.Look.transform.position)) return false;
            if (t.Out) t.Look.gameObject.SetActive(false); if (t.Made && d > 320) t.Drop();
            t.Route.Clear(); t.Mode = 0; t.SpotIndex = spot; t.Far = s.at != Vector3.zero; return false;
        }

        /// Turns "the third door in Silver Bay" into a place to stand: beside a shop's door, back to the wall. One a call.
        void FindCorner()
        {
            if (cornerAt >= People.Corners.Length) { cornersFound = true; return; }
            var (city, mid, nth) = People.Corners[cornerAt]; var doors = Town.Net.Places.FindAll(p => p.Ok && (p.K == WalkNet.Kind.Food || p.K == WalkNet.Kind.Shop) && Mathf.Abs(p.Door.y) < 0.4f && (p.Door - mid).sqrMagnitude < 420 * 420);
            doors.Sort((a, b) => (a.Door - mid).sqrMagnitude.CompareTo((b.Door - mid).sqrMagnitude));
            for (int i = nth; i < doors.Count; i++)
            {
                var p = doors[i]; var along = new Vector3(p.Into.z, 0, -p.Into.x); bool taken = false;
                foreach (int s in new[] { 1, -1 })
                {
                    var at = p.Walk + along * (2.4f * s) + p.Into * 0.55f; at.y = p.Walk.y; taken = false; foreach (var o in People.Spots) if ((o.at - at).sqrMagnitude < 36) taken = true; foreach (var o in folkSpots) if ((o - at).sqrMagnitude < 16) taken = true;
                    if (taken || !Town.Walkable(at) || !Town.Walkable(at + along * 0.8f) || !Town.Walkable(at - along * 0.8f)) continue;
                    People.Spots[People.FirstCorner + cornerAt++] = (at, Quaternion.LookRotation(-p.Into).eulerAngles.y, false, city); return;
                }
            }
            cornerAt++;
        }

        void SendTo(Townie t, Vector3 at, float yaw, bool sit, Vector3[] route, Action arrived = null)
        {
            StandUpTownie(t);
            t.Route.Clear();
            if (route != null) t.Route.AddRange(route);
            t.Route.Add(at);
            t.GoalAt = at; t.GoalYaw = yaw; t.GoalSit = sit;
            t.Arrived = arrived;
            t.Look.Play("walk", false, true);
        }

        void Arrive(Townie t, Vector3 at, float yaw, bool sit)
        {
            t.Route.Clear();
            t.Look.transform.rotation = Quaternion.Euler(0, yaw, 0);
            if (sit)
            {
                t.Look.transform.position = at + Vector3.up * (0.45f + Sim.SitLift);
                t.Look.Freeze("sitdown");
                t.Sitting = true;
            }
            else
            {
                t.Look.transform.position = at;
                t.Look.Play("idle", false, true);
                t.Sitting = false;
            }
            t.Wander = 6 + UnityEngine.Random.value * 10;
            var done = t.Arrived; t.Arrived = null;
            done?.Invoke();
        }

        void StandUpTownie(Townie t)
        {
            if (!t.Sitting) return;
            t.Sitting = false;
            var p = t.Look.transform.position; p.y = 0;
            t.Look.transform.position = p + t.Look.transform.forward * 0.35f;
            t.Look.Play("idle", true);
        }

        /// You walked up to talk: they stop what they're doing.
        void StopFor(Townie t)
        {
            if (t.Route.Count > 0 && t.Mode == 0) { t.Route.Clear(); t.Look.Play("idle", false, true); }
        }

        bool TalkingTo(Townie t) => You.Current != null && You.Current.Thing == t.Spot;

        void PeopleTick(float minutes)
        {
            if (townies.Count == 0) return;
            float dt = Speed == 0 ? 0 : Time.deltaTime;

            // Asking a faraway friend's Look would make them a body just to throw it away again, so ask Made first.
            // Everybody gets looked at about once a second, a few a frame instead of all in the same one.
            using (FrameParts.In("friends' places"))
            {
                void Place(Townie t) { if ((t.Mode == 0 || t.Mode == 3) && !TalkingTo(t) && !(t.Made && Scared.On(t.Look))) PlaceForNow(t, false); }
                if (scheduleClock <= 0) { scheduleClock = 1; placeShare = 0; foreach (var t in townies) Place(t); }
                else for (placeShare += Time.unscaledDeltaTime * townies.Count; placeShare >= 1; placeShare = Mathf.Min(placeShare - 1, 4)) Place(townies[placeAt = (placeAt + 1) % townies.Count]);
            }

            foreach (var t in townies)
            {
                if (!t.Out || Scared.On(t.Look)) continue;
                bool talking = TalkingTo(t);
                if (talking)
                {
                    if (t.Mode == 0 && t.Route.Count > 0) StopFor(t);
                    if (!t.Sitting && You.Current.Step != Sim.Job.Phase.Walk)
                    {
                        var to = You.transform.position - t.Look.transform.position; to.y = 0;
                        if (to.sqrMagnitude > 0.01f) t.Look.transform.rotation = Quaternion.Slerp(t.Look.transform.rotation, Quaternion.LookRotation(to), Time.deltaTime * 6);
                    }
                    continue;
                }
                if (t.Route.Count > 0) { Stroll(t, dt); continue; }
                // Idle: now and then take a few steps around the spot.
                if (t.Mode == 0 && !t.Sitting && t.SpotIndex >= 0)
                {
                    t.Wander -= dt;
                    if (t.Wander <= 0)
                    {
                        var (home, yaw, _) = SpotFor(t, t.SpotIndex);
                        var off = new Vector3(UnityEngine.Random.Range(-1.2f, 1.2f), 0, UnityEngine.Random.Range(-0.8f, 0.8f));
                        var p = home + Quaternion.Euler(0, yaw, 0) * off;
                        if (Town.Walkable(p)) SendTo(t, p, yaw, false, null);
                        else t.Wander = 5;
                    }
                }
            }

            // Visits and dates.
            if (Save.visitDay == Save.day && Save.minute >= Save.visitAt && guest == null)
            {
                Save.visitDay = -1;
                var t = townies.Find(x => x.P.Id == Save.visitWho);
                if (t != null && t.Mode != 2)
                {
                    bool home = !You.InTown(You.transform.position) && !Inside && !InCar;
                    if (home) StartVisit(t);
                    else if (t.B.met) Toast(t.P.First + " stopped by, but you weren't home.", true);
                }
            }
            if (guest != null && guestSeated)
            {
                if ((You.transform.position - guest.Look.transform.position).magnitude < 7) Save[Need.Social] += 18 * minutes / 60f;
                if (Now >= guestUntil || You.InTown(You.transform.position) || Inside) EndVisit(false);
            }
            if (dateWith != null && Now >= dateUntil && !(You.Current != null && You.Current.Thing == dateThings[dateSpot]))
            {
                var t = dateWith;
                Bump(t, -5, -8, null);
                Toast(t.P.First + " waited, but you never showed up.", true);
                EndDate();
            }

            using (FrameParts.In("name plates")) UpdatePlates();
            if (replyClock > 0) replyClock -= Time.unscaledDeltaTime;
        }

        void Stroll(Townie t, float dt)
        {
            var target = t.Route[0];
            var p = t.Look.transform.position; p.y = 0;
            // Out of sight on a long walk: just get there.
            if (t.Mode == 0 && t.Route.Count == 1 && (target - p).magnitude > 6 && !Seen(p) && !Seen(target)) { Arrive(t, t.GoalAt, t.GoalYaw, t.GoalSit); return; }
            var to = target - p; to.y = 0;
            float step = 1.25f * dt;
            if (to.magnitude <= step)
            {
                t.Look.transform.position = target;
                t.Route.RemoveAt(0);
                if (t.Route.Count == 0) Arrive(t, t.GoalAt, t.GoalYaw, t.GoalSit);
                return;
            }
            if (t.Look.Current != "walk") t.Look.Play("walk", false, true);
            t.Look.transform.position = p + to.normalized * step;
            t.Look.transform.rotation = Quaternion.Slerp(t.Look.transform.rotation, Quaternion.LookRotation(to), dt * 7);
        }

        void UpdatePlates()
        {
            bool hide = Hud.Busy || InCar || Inside || gunOut;
            foreach (var t in townies)
            {
                if (!t.Made) continue;
                bool show = !hide && t.Out && !(replyFrom == t && replyClock > 0);
                Vector3 sp = Vector3.zero;
                if (show)
                {
                    float d = (t.Look.transform.position - You.transform.position).magnitude;
                    sp = Rig.Cam.WorldToScreenPoint(t.Head + Vector3.up * 0.3f);
                    show = d < 14 && sp.z > 0;
                }
                if (t.Plate.gameObject.activeSelf != show) t.Plate.gameObject.SetActive(show);
                if (!show) continue;
                bool heart = t.B.dating || t.B.partner;
                string text = t.B.met ? t.P.First : "Say hi?";
                if (t.PlateText.text != text) t.PlateText.text = text;
                t.PlateText.color = t.B.met ? Color.white : Hud.Mint;
                t.PlateHeart.gameObject.SetActive(heart);
                t.Plate.sizeDelta = new Vector2(text.Length * 11.5f + 30 + (heart ? 26 : 0), 34);
                Ui.Stretch(t.PlateText.rectTransform, heart ? 34 : 10, 10, 0, 0);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(Hud.Root, sp, null, out var local);
                t.Plate.anchorMin = t.Plate.anchorMax = new Vector2(0.5f, 0.5f);
                t.Plate.anchoredPosition = local;
            }
        }

        void Reply(Townie t, string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            Hud.Reply(() => t.Head + Vector3.up * 0.2f, text);
            if (t.Look != null) Voice.Of(t.Look, text, MePos, true);
            replyFrom = t; replyClock = 4;
        }

        // ---------- Talking ----------

        List<Hud.Choice> PersonMenu(Townie t)
        {
            var b = t.B; var p = t.P;
            t.Spot.Title = b.met ? p.First + "  ·  " + People.Tier(b) : "Someone new";
            var list = new List<Hud.Choice>();
            Hud.Choice Opt(string title, string sub, string why, Action pick) => new Hud.Choice { Title = title, Sub = why ?? sub, Enabled = why == null, Pick = pick, Tint = why == null ? (Color?)null : null };
            if (!b.met)
            {
                list.Add(Opt("Say hi", "Introduce yourself", null, () => Talk(t, "Say hi", 10, "Hi! I'm " + Save.name + ".", () => Introduce(t))));
                list.Add(Opt("Compliment", "A nice first impression", null, () => Talk(t, "Compliment", 6, Pick(Compliments), () => Compliment(t))));
                list.Add(Opt("Tell a joke", "Risky with strangers", null, () => Talk(t, "Tell a joke", 8, Pick(Jokes), () => Joke(t))));
                return list;
            }
            list.Add(Opt("Chat", "Social  ·  Charisma", null, () => Talk(t, "Chat", 20, "Hey " + p.First + "!", () => Chat(t))));
            list.Add(Opt("Talk about...", "Find out what " + p.Pronoun + (p.Pronoun == "they" ? " love" : " loves"), null, () => OpenTopics(t)));
            if (b.facts < p.Facts.Length)
                list.Add(Opt("Ask about " + (p.Pronoun == "they" ? "their" : p.Pronoun == "she" ? "her" : "his") + " life", "Learn " + p.First + "'s story", null, () => Talk(t, "Ask about their life", 25, "So what's your story?", () => AskLife(t))));
            else
                list.Add(Opt("Deep talk", "A real heart-to-heart", b.friend < 35 ? "Needs a closer friendship" : null, () => Talk(t, "Deep talk", 30, "Is everything okay?", () => DeepTalk(t))));
            list.Add(Opt("Tell a joke", "Some people love them", null, () => Talk(t, "Tell a joke", 8, Pick(Jokes), () => Joke(t))));
            list.Add(Opt("Romance...", b.dating || b.partner ? "Kiss, dates and more" : "Flirt, ask on a date", b.friend < 10 ? "Get to know them first" : null, () => OpenRomance(t)));
            list.Add(Opt("More...", guest == t ? "Snacks, Mochi, goodbye" : "Gifts, invite over", null, () => OpenMore(t)));
            return list;
        }

        static readonly string[] Jokes = { "Why don't eggs tell jokes? They'd crack up.", "I'm reading a book on gravity. Can't put it down.", "What do you call a sleeping dinosaur? A dino-snore!", "Why did the scarecrow win an award? Outstanding in his field." };
        static readonly string[] Compliments = { "I love your style!", "You have a great laugh.", "You always seem so calm.", "That color looks great on you." };
        static string Pick(params string[] a) => a[UnityEngine.Random.Range(0, a.Length)];

        void Talk(Townie t, string name, float minutes, string line, Action done, int cost = 0)
        {
            var act = new Act
            {
                Name = name, Minutes = minutes, Main = Need.Social, Gain = 100, Trains = Skill.Charisma, Xp = 25, Line = line, Hidden = true, Cost = cost,
                Blocked = s => !t.Out ? t.P.First + " isn't around" : null,
                OnDone = l => done(),
            };
            You.Use(t.Spot, act);
            if (Speed == 0) SetSpeed(1);
        }

        /// How well a conversation lands: fresh talks, charisma and a good mood all help.
        float Mult(Townie t)
        {
            var b = t.B;
            if (b.talkDay != Save.day) { b.talkDay = Save.day; b.talks = 0; }
            float m = 1f / (1 + 0.3f * b.talks);
            b.talks++;
            b.lastDay = Save.day;
            m *= 1 + Skills.Level(Save.skills[(int)Skill.Charisma]) * 0.08f;
            float mood = Needs.Mood(Save);
            m *= mood > 30 ? 1.15f : mood < -30 ? 0.75f : 1f;
            return m;
        }

        void Bump(Townie t, float friend, float romance, string reply)
        {
            var b = t.B;
            string before = People.Tier(b);
            b.friend = Mathf.Clamp(b.friend + friend, -100, 100);
            b.romance = Mathf.Clamp(b.romance + romance, 0, 100);
            Reply(t, reply);
            int f = Mathf.RoundToInt(friend), r = Mathf.RoundToInt(romance);
            var msg = t.P.First;
            if (f != 0) msg += "  ·  Friendship " + (f > 0 ? "+" : "") + f;
            if (r != 0) msg += "  ·  Romance " + (r > 0 ? "+" : "") + r;
            if (f != 0 || r != 0) Toast(msg, f < 0 || r < 0);
            if (f > 0 || r > 0) Burst(t.Head, r > 0 ? Pink : Hud.Mint);
            string after = People.Tier(b);
            if (after != before && b.friend > 0 && friend > 0 && (after == "Friendly" || after == "Friend" || after == "Best friend"))
            {
                Toast(after == "Best friend" ? t.P.First + " is now your best friend!" : "You and " + t.P.First + " are now " + (after == "Friend" ? "friends!" : "friendly!"));
                Sfx("jingle_skill", 0.6f);
            }
        }

        void Learn(Townie t, int topic, bool like)
        {
            int bit = 1 << topic;
            if (like) { if ((t.B.likes & bit) != 0) return; t.B.likes |= bit; Toast("Learned: " + t.P.First + " loves " + People.Topics[topic].ToLower() + "."); }
            else { if ((t.B.dislikes & bit) != 0) return; t.B.dislikes |= bit; Toast("Learned: " + t.P.First + " isn't into " + People.Topics[topic].ToLower() + ".", true); }
        }

        void Introduce(Townie t)
        {
            t.B.met = true;
            Bump(t, 8 * Mult(t), 0, t.P.Intro);
            if (Save.First("met-someone")) Toast("Tap " + t.P.First + " again to chat, learn what " + t.P.Pronoun + (t.P.Pronoun == "they" ? " love" : " loves") + " and become friends.");
        }

        static readonly Dictionary<People.Trait, string[]> SmallTalk = new Dictionary<People.Trait, string[]>
        {
            { People.Trait.Warm, new[] { "It's so nice to run into you.", "You always brighten my day." } },
            { People.Trait.Goofy, new[] { "Why did the car get a ticket? It was ex-parked!", "I tripped over nothing today. Again." } },
            { People.Trait.Dreamy, new[] { "Is the sky extra pink today, or is it me?", "I had the strangest dream last night." } },
            { People.Trait.Upbeat, new[] { "What a great day to be outside!", "I already did ten thousand steps!" } },
            { People.Trait.Shy, new[] { "It's... nice to talk to you.", "Sorry, I'm not great at small talk." } },
            { People.Trait.Confident, new[] { "Business is booming. Well, almost.", "I've got big plans this year." } },
            { People.Trait.Cheerful, new[] { "Best. Day. Ever. Probably!", "Did you see the ducks at the pond?" } },
            { People.Trait.LaidBack, new[] { "Just taking it easy today.", "No rush, no worries." } },
        };

        void Chat(Townie t)
        {
            var b = t.B; var p = t.P;
            float m = Mult(t);
            // They remember what you told them last time.
            var said = new List<int>();
            for (int i = 0; i < People.Topics.Length; i++) if ((b.said & (1 << i)) != 0) said.Add(i);
            if (said.Count > 0 && UnityEngine.Random.value < 0.5f)
            {
                Bump(t, 6 * m, 0, p.Hello + " " + People.Callback[said[UnityEngine.Random.Range(0, said.Count)]]);
                return;
            }
            var unknown = Array.FindAll(p.Likes, l => (b.likes & (1 << l)) == 0);
            if (unknown.Length > 0 && UnityEngine.Random.value < 0.4f)
            {
                int l = unknown[0];
                Bump(t, 5 * m, 0, "Lately I've been really into " + People.Topics[l].ToLower() + ".");
                Learn(t, l, true);
                return;
            }
            Bump(t, 5 * m, b.dating ? 2 : 0, Pick(SmallTalk[p.Trait]));
        }

        void OpenTopics(Townie t)
        {
            var items = new List<(string, string, bool, Action)>();
            for (int i = 0; i < People.Topics.Length; i++)
            {
                int k = i;
                string sub = (t.B.likes & (1 << i)) != 0 ? t.P.First + " loves it" : (t.B.dislikes & (1 << i)) != 0 ? "Not " + (t.P.Pronoun == "they" ? "their" : t.P.Pronoun == "she" ? "her" : "his") + " thing" : (t.B.said & (1 << i)) != 0 ? "Talked about it" : "Not sure yet";
                items.Add((People.Topics[i], sub, true, () => Talk(t, "Talk about " + People.Topics[k].ToLower(), 20, People.TopicLine[k], () => TalkAbout(t, k))));
            }
            Tiles("Talk with " + t.P.First + " about...", items, 4);
        }

        void TalkAbout(Townie t, int k)
        {
            float m = Mult(t);
            t.B.said |= 1 << k;
            if (Array.IndexOf(t.P.Likes, k) >= 0) { Bump(t, 10 * m, t.B.romance >= 10 ? 2 : 0, People.LoveLine[k]); Learn(t, k, true); }
            else if (t.P.Dislike == k) { Bump(t, -6, 0, "Hmm, " + People.Topics[k].ToLower() + " isn't really my thing."); Learn(t, k, false); }
            else Bump(t, 2 * m, 0, Pick(new[] { "Oh, neat.", "Huh, cool.", "I don't know much about that." }));
        }

        void AskLife(Townie t)
        {
            var (fact, like) = t.P.Facts[t.B.facts];
            t.B.facts++;
            Bump(t, 6 * Mult(t), 0, Pick(new[] { "Well, it's a funny story...", "Okay, so get this...", "Not many people ask me that." }));
            Toast("Learned: " + t.P.First + " " + char.ToLower(fact[0]) + fact.Substring(1) + ".");
            if (like >= 0) t.B.likes |= 1 << like;
        }

        void DeepTalk(Townie t)
        {
            var c = t.P.Deep[t.B.deep % t.P.Deep.Length];
            Decide(c, score =>
            {
                t.B.deep++;
                float fresh = t.B.deep <= t.P.Deep.Length ? 1 : 0.4f;
                string reply = score >= 2 ? "Thank you. I really needed that." : score == 1 ? "Thanks. That helps a little." : score == 0 ? "Yeah... maybe." : "Oh. Okay then.";
                Bump(t, (score >= 0 ? score * 7 + 1 : -7) * fresh, score >= 2 && t.B.romance >= 15 ? 4 : 0, reply);
            });
        }

        void Joke(Townie t)
        {
            int taste = People.JokeTaste(t.P.Trait) + (UnityEngine.Random.value < 0.25f ? -1 : 0) + (t.B.met ? 0 : -1);
            float m = Mult(t);
            if (taste < 0) Bump(t, -2, 0, "Uh... ha?");
            else Bump(t, (3 + taste * 2) * m, 0, taste >= 2 ? "HA! I'm stealing that one." : "Haha, good one.");
        }

        void Compliment(Townie t)
        {
            float m = Mult(t);
            var tr = t.P.Trait;
            float f = tr == People.Trait.Confident ? 6 : tr == People.Trait.Shy && t.B.friend < 15 ? -2 : 4;
            Bump(t, f * (f > 0 ? m : 1), t.B.romance >= 10 ? 2 : 0, f < 0 ? "Oh. Um. Thanks." : tr == People.Trait.Confident ? "I know. But thank you!" : "Aw, that's sweet of you.");
        }

        // ---------- Romance ----------

        void OpenRomance(Townie t)
        {
            var b = t.B; var p = t.P;
            var items = new List<(string, string, bool, Action)>();
            var other = townies.Find(o => o != t && o.B.partner);
            items.Add(("Flirt", "Romance  ·  better as friends first", true, () => Talk(t, "Flirt", 10, Pick(new[] { "Is it hot out here, or is it you?", "I was hoping I'd run into you.", "You look really nice today." }), () => Flirt(t))));
            items.Add(("Hug", b.friend >= 40 || b.dating ? "Friendship" : "Better as close friends", true, () => Talk(t, "Hug", 5, "Come here, you!", () => Hug(t))));
            items.Add(("Kiss", b.dating || b.partner ? "Romance" : "Date first", b.dating || b.partner, () => Talk(t, "Kiss", 4, "...", () => Kiss(t))));
            items.Add(("Ask on a date", dateWith != null || L.night >= 0 ? "A date is already planned" : "A concert, a road trip, the stars", dateWith == null && L.night < 0 && !(guest == t), () => Talk(t, "Ask on a date", 6, "Want to go on a date with me?", () => AskDate(t))));
            if (b.dating && !b.partner)
                items.Add(("Ask to be partners", other != null ? "You're with " + other.P.First : b.dates < 3 || b.romance < 70 ? "After 3 dates and lots of romance" : "Make it official", other == null && b.dates >= 3 && b.romance >= 70, () => Talk(t, "Ask to be partners", 8, "Will you be my partner?", () => AskPartner(t))));
            if (b.dating || b.partner)
                items.Add(("Break up", "Ends the romance", true, () => Talk(t, "Break up", 10, "We need to talk...", () => { LoveOver(t); b.dating = b.partner = false; b.romance = Mathf.Min(b.romance, 10); Bump(t, -25, 0, "I... okay. I understand."); })));
            LoveItems(t, items);
            Tiles("Romance with " + p.First, items, 2);
        }

        void Flirt(Townie t)
        {
            var b = t.B;
            float need = t.P.Trait == People.Trait.Shy ? 35 : 20;
            if (b.friend < need && !b.dating) { Bump(t, -4, 0, Pick(new[] { "Whoa, slow down there.", "Uh... we just met.", "Ha... let's just be friends for now." })); return; }
            Bump(t, 1, 8 * Mult(t), Pick(new[] { "Ha! You're kind of smooth.", "Stop it, you're making me blush.", "Well, aren't you charming." }));
        }

        void Hug(Townie t)
        {
            var b = t.B;
            if (b.friend < 40 && !b.dating) { Bump(t, -4, 0, "Oh! Uh, okay... that was a long hug."); return; }
            Bump(t, 5 * Mult(t), b.romance >= 20 ? 3 : 0, "Aww, I needed that.");
        }

        void Kiss(Townie t) => Bump(t, 2, 6 * Mult(t), Pick(new[] { "Mmm. Hi.", "You're sweet.", "I like you a lot, you know." }));

        void AskDate(Townie t)
        {
            if (t.B.romance >= 20 && t.B.friend >= 25) { Reply(t, "I'd love to! What did you have in mind?"); BigDates(t); } else Bump(t, 0, -2, t.B.friend < 25 ? "I don't know you that well yet." : "I like you... as a friend.");
        }

        void SmallDates(Townie t)
        {
            var items = new List<(string, string, bool, Action)>();
            for (int i = 0; i < DateNames.Length; i++)
            {
                int s = i;
                if (dateThings[i] == null) continue;
                items.Add((DateNames[i], "$" + DateCost[i] + "  ·  " + (i < 2 ? "Maple Park" : i < 5 ? "Palm Shores" : "Pinecrest"), CanBuy(Save, DateCost[i]), () => PlanDate(t, s)));
            }
            Tiles("Date with " + t.P.First, items, 3);
        }

        void PlanDate(Townie t, int spot)
        {
            dateWith = t; dateSpot = spot; dateUntil = Now + 180;
            t.Mode = 2;
            if (spot >= 5)
            {
                // Mountain dates: they drive up and meet you there.
                StandUpTownie(t);
                Arrive(t, PineDateSeat(spot), 180, true);
                Toast("It's a date! " + t.P.First + " will meet you " + PineDatePlace(spot) + " in Pinecrest.");
            }
            else if (spot >= 2)
            {
                // Beach dates: they meet you there (it's a drive from Maple Park).
                StandUpTownie(t);
                Arrive(t, BeachDateSeat(spot), 180, true);
                Toast("It's a date! " + t.P.First + " will meet you " + (spot == 2 ? "on the bench at the end of Sunset Pier" : spot == 3 ? "at the bar at Tiki Tide" : "at the bonfire on Main Beach") + " in Palm Shores.");
            }
            else
            {
                var seat = spot == 0 ? CafeTable + new Vector3(0.72f, 0, 0) : PicnicAt + new Vector3(0, 0, 0.72f);
                SendTo(t, seat, spot == 0 ? 270 : 180, true, null);
                Toast("It's a date! " + t.P.First + " will meet you at the " + (spot == 0 ? "coffee cart" : "picnic table") + " in Maple Park.");
            }
            You.ResetAll();
            GoTo(dateThings[spot], "Have the date");
        }

        void RunDate()
        {
            var t = dateWith;
            if (t == null) return;
            var p = t.P;
            string she = p.Pronoun == "they" ? "they're" : p.Pronoun + "'s";
            string her = p.Them;
            int liked = p.Likes[UnityEngine.Random.Range(0, p.Likes.Length)];
            int plain = 0;
            for (int i = 0; i < 20; i++) { plain = UnityEngine.Random.Range(0, People.Topics.Length); if (Array.IndexOf(p.Likes, plain) < 0 && plain != p.Dislike) break; }
            var rounds = new List<Careers.Choice>
            {
                new Careers.Choice { Title = "Date with " + p.First + "  ·  1 of 3", Text = p.First + ": \"So what would your perfect weekend look like?\"",
                    Options = new[] { (People.DatePlan[liked], 2), (People.DatePlan[plain], 0), (People.DatePlan[p.Dislike], -1) } },
                new Careers.Choice { Title = "Date with " + p.First + "  ·  2 of 3", Text = p.First + " opens up about a rough week.",
                    Options = new[] { ("Listen and ask how " + she + " feeling", 2), ("Tell " + her + " about your own week", 0), ("Check your phone", -2) } },
                UnityEngine.Random.value < 0.5f
                    ? new Careers.Choice { Title = "Date with " + p.First + "  ·  3 of 3", Text = "It gets quiet for a moment. The light is golden.",
                        Options = new[] { ("Reach for " + (p.Pronoun == "they" ? "their" : p.Pronoun == "she" ? "her" : "his") + " hand", t.B.romance >= 40 ? 2 : -1), ("Crack a joke", People.JokeTaste(p.Trait) >= 1 ? 2 : 0), ("Talk about work", -1) } }
                    : new Careers.Choice { Title = "Date with " + p.First + "  ·  3 of 3", Text = "Time to head out. " + p.First + " reaches for " + (p.Pronoun == "they" ? "their" : p.Pronoun == "she" ? "her" : "his") + " wallet.",
                        Options = new[] { ("Offer to cover it", 1), ("Suggest you split it", 1), ("Pretend you forgot your wallet", -2) } },
            };
            int total = 0;
            void Next(int i)
            {
                if (i >= rounds.Count) { FinishDate(t, total); return; }
                Decide(rounds[i], s => { total += s; Next(i + 1); });
            }
            Next(0);
        }

        void FinishDate(Townie t, int total)
        {
            var b = t.B;
            b.dates++;
            string reply = total >= 5 ? "That was perfect. Let's do it again soon." : total >= 2 ? "I had a really nice time." : total >= 0 ? "That was... nice. Thanks." : "Well. Thanks for the coffee, I guess.";
            Bump(t, 5, Mathf.Clamp(total * 4, -10, 24), reply);
            if (!b.dating && total >= 3 && b.romance >= 35)
            {
                b.dating = true;
                Toast("You and " + t.P.First + " are dating now!");
                Sfx("jingle_skill", 0.7f);
                Burst(t.Head, Pink); Burst(You.Head, Pink);
            }
            EndDate();
        }

        void EndDate()
        {
            if (dateWith != null) { dateWith.Mode = 0; dateWith.SpotIndex = -1; }
            dateWith = null; dateSpot = -1; dateUntil = -1;
        }

        void AskPartner(Townie t)
        {
            t.B.partner = true;
            Bump(t, 10, 10, "Yes! A thousand times yes!");
            Toast(t.P.First + " is your partner now. They'll come by a lot more.");
            Sfx("jingle_skill", 0.8f);
            Burst(You.Head, Pink);
        }

        // ---------- More ----------

        void OpenMore(Townie t)
        {
            var b = t.B; var p = t.P;
            var items = new List<(string, string, bool, Action)>();
            items.Add(("Compliment", "A kind word", true, () => Talk(t, "Compliment", 6, Pick(Compliments), () => Compliment(t))));
            items.Add(("Give flowers", "$15  ·  Friendship", CanBuy(Save, 15), () => Talk(t, "Give flowers", 6, "These made me think of you.", () => { Bump(t, 8 * Mult(t), b.romance >= 10 ? 5 : 0, "For me? They're beautiful!"); }, 15)));
            if (PresentFor(t) is var gift && gift.HasValue) items.Insert(0, gift.Value);
            if (guest == t)
            {
                items.Add(("Show off Mochi", Array.IndexOf(p.Likes, 2) >= 0 ? p.First + " loves dogs" : "Fun", true, () => Talk(t, "Show off Mochi", 15, "Mochi, show them your trick!", () => { Mochi.Trick(); Save[Need.Fun] += 15; Bump(t, (Array.IndexOf(p.Likes, 2) >= 0 ? 9 : 3) * Mult(t), 0, Array.IndexOf(p.Likes, 2) >= 0 ? "Oh my gosh, I love this dog!" : "Ha, cute."); })));
                items.Add(("Share a snack", "Hunger  ·  Friendship", true, () => Talk(t, "Share a snack", 20, "Want some chips?", () => { Save[Need.Hunger] += 20; Bump(t, 4 * Mult(t), 0, "Ooh, the good kind!"); })));
                items.Add(("Say goodbye", "End the visit", true, () => Talk(t, "Say goodbye", 3, "Thanks for coming over!", () => EndVisit(true))));
            }
            else
            {
                bool hours = Save.minute >= 8 * 60 && Save.minute < 20 * 60;
                items.Add(("Invite over", b.friend < 25 ? "When you're better friends" : !hours ? "Between 8 AM and 8 PM" : "They'll come to your place", b.friend >= 25 && hours && guest == null, () => Talk(t, "Invite over", 5, "Want to come over later?", () => Invite(t))));
            }
            Tiles(p.First, items, 2);
        }

        void Invite(Townie t)
        {
            if (Save.visitDay == Save.day && Save.visitWho != t.P.Id) { Reply(t, "Maybe another day? Sounds like you've got company."); return; }
            Save.visitDay = Save.day; Save.visitWho = t.P.Id; Save.visitAt = (int)Save.minute + 40;
            Bump(t, 3, 0, "Sure! I'll swing by in a bit.");
            Toast(t.P.First + " will come over in about 40 minutes. Be home!");
        }

        // ---------- Visits ----------

        void PeopleNewDay()
        {
            foreach (var t in townies)
            {
                var b = t.B;
                // Friendships fade a little without any contact.
                if (b.met && b.lastDay >= 0 && Save.day - b.lastDay > 3 && b.friend > 10) b.friend -= 1;
            }
            var rng = new System.Random(Save.day * 97 + 13);
            Save.visitDay = -1;
            Townie who = null;
            var partner = townies.Find(t => t.B.partner);
            var intro = townies.FindAll(t => !t.B.met && (t.P.Id == "june" || t.P.Id == "maya"));
            var friends = townies.FindAll(t => t.B.met && t.B.friend >= 15);
            if (PartnerIn) partner = null; friends.RemoveAll(t => PartnerIn && t.B.partner);      // they live here
            if (partner != null && rng.NextDouble() < 0.7) who = partner;
            else if (Save.day >= 2 && intro.Count > 0 && rng.NextDouble() < 0.6) who = intro[rng.Next(intro.Count)];
            else if (friends.Count > 0 && rng.NextDouble() < 0.45) who = friends[rng.Next(friends.Count)];
            if (who == null) return;
            Save.visitDay = Save.day;
            Save.visitWho = who.P.Id;
            Save.visitAt = (10 + rng.Next(9)) * 60 + rng.Next(60);
        }

        void StartVisit(Townie t)
        {
            guest = t;
            t.Mode = 1;
            t.Look.gameObject.SetActive(true);
            StandUpTownie(t);
            t.Look.transform.position = VisitIn[0];
            var route = new Vector3[VisitIn.Length - 2];
            Array.Copy(VisitIn, 1, route, 0, route.Length);
            SendTo(t, VisitIn[VisitIn.Length - 1], 90, false, route, () =>
            {
                Arrive(t, Armchair, 90, true);
                guestSeated = true;
                guestUntil = Now + 150;
                if (!t.B.met)
                {
                    t.B.met = true;
                    Bump(t, 10, 0, t.P.Intro);
                    Save[Need.Hunger] += 10;
                    Toast(t.P.First + " from down the street came by with homemade cookies!");
                }
                else Reply(t, t.B.partner ? "Hi, you! I missed you." : t.P.Hello);
            });
            Sfx("impactBell_heavy_000", 0.55f);
            Toast(t.B.met ? "Ding dong! " + t.P.First + " came over to visit." : "Ding dong! Someone's at the door.");
        }

        void EndVisit(bool polite)
        {
            var t = guest;
            if (t == null) return;
            guestSeated = false;
            if (polite) Bump(t, 3, 0, "This was fun. See you soon!");
            else Toast(t.P.First + " headed home.");
            var route = new List<Vector3>();
            for (int i = VisitIn.Length - 2; i >= 1; i--) route.Add(VisitIn[i]);
            t.Look.transform.position = Armchair + new Vector3(0.9f, 0, 0);
            t.Sitting = false;
            SendTo(t, new Vector3(16, 0, -7.8f), 90, false, route.ToArray(), () => { t.Mode = 3; t.Look.gameObject.SetActive(false); });
            guest = null;
        }

        // ---------- The People app ----------

        public void OpenPeople()
        {
            Hud.OpenModal("People", new Vector2(1320, 760), out var body);
            int friends = townies.FindAll(t => t.B.met && t.B.friend >= 40).Count;
            var partner = townies.Find(t => t.B.partner) ?? townies.Find(t => t.B.dating);
            var sum = Ui.Label("Sum", body, friends + (friends == 1 ? " friend" : " friends") + "  ·  " + townies.FindAll(t => t.B.met).Count + " of " + townies.Count + " met" + (partner != null ? "  ·  " + (partner.B.partner ? "Partner: " : "Dating: ") + partner.P.First : ""), 22, Hud.Gold, true, TextAnchor.UpperLeft);
            Ui.Place(sum.rectTransform, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(900, 30));
            var top = new List<Townie>(townies); top.Sort((a, b) => a.B.met != b.B.met ? b.B.met.CompareTo(a.B.met) : a.B.friend != b.B.friend ? b.B.friend.CompareTo(a.B.friend) : a.Index.CompareTo(b.Index));
            for (int i = 0; i < top.Count && i < 9; i++) PersonCard(body, top[i], i % 3, i / 3);
        }

        void PersonCard(RectTransform body, Townie t, int col, int row)
        {
            var b = t.B; var p = t.P;
            float w = 404, h = 186;
            var card = Hud.Card(p.First, body, new Color(1, 1, 1, b.met ? 0.08f : 0.035f));
            Ui.Place(card.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(col * (w + 16), -40 - row * (h + 12)), new Vector2(w, h));
            var dot = Ui.Panel("Face", card.transform, b.met ? Shapes.Hex(p.Color) : new Color(1, 1, 1, 0.12f), true);
            Ui.Place(dot.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(16, -16), new Vector2(64, 64));
            if (b.met)
            {
                FacePhoto(dot, p, 64);
            }
            else
            {
                var init = Ui.Label("Initial", dot.transform, "?", 30, Color.white, true);
                Ui.Stretch(init.rectTransform);
            }
            var name = Ui.Label("Name", card.transform, b.met ? p.Name : "Someone new", 24, b.met ? Color.white : Hud.Muted, true, TextAnchor.UpperLeft);
            Ui.Place(name.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(94, -14), new Vector2(w - 110, 32));
            string tier = People.Tier(b);
            var tl = Ui.Label("Tier", card.transform, tier, 18, b.partner || b.dating ? Pink : b.friend >= 40 ? Hud.Mint : Hud.Muted, true, TextAnchor.UpperLeft);
            Ui.Place(tl.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(94, -46), new Vector2(w - 110, 24));
            if (!b.met)
            {
                var hint = Ui.Label("Hint", card.transform, "Often around " + People.Spots[p.Spots[0]].place + " in the morning.", 17, Hud.Muted, false, TextAnchor.UpperLeft);
                Ui.Place(hint.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(16, -96), new Vector2(w - 32, 50));
                return;
            }
            Meter(card.transform, new Vector2(94, -76), 160, (b.friend + 100) / 200f, b.friend >= 0 ? Hud.Mint : Hud.Coral);
            if (b.romance > 0) Meter(card.transform, new Vector2(94, -92), 160, b.romance / 100f, Pink);
            var likes = new List<string>();
            for (int i = 0; i < People.Topics.Length; i++) if ((b.likes & (1 << i)) != 0) likes.Add(People.Topics[i].ToLower());
            string where = t.Mode == 1 ? "At your place" : t.Mode == 2 ? "On a date with you" : !t.Out && !t.Far ? "At home" : t.SpotIndex >= 0 ? People.Spots[t.SpotIndex].place : "Out and about";
            var info = Ui.Label("Info", card.transform, (likes.Count > 0 ? "Loves " + string.Join(", ", likes) : "Likes: talk to find out") + "\n" + where, 17, Hud.Muted, false, TextAnchor.UpperLeft);
            Ui.Place(info.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(16, -108), new Vector2(w - 150, 64));
            var call = Hud.Pill(card.transform, "Call", new Color(1, 1, 1, 0.14f), Color.white, 18, () => { Hud.CloseModal(); CallPerson(t); });
            Ui.Place((RectTransform)call.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-14, 64), new Vector2(116, 42));
            bool can = b.friend >= 25 && guest == null && Save.minute >= 8 * 60 && Save.minute < 20 * 60 && t.Mode != 2;
            var inv = Hud.Pill(card.transform, "Invite", can ? Hud.Mint : new Color(1, 1, 1, 0.06f), can ? Hud.Ink : Hud.Muted, 18, () =>
            {
                if (!can) { Sfx("ui_error_004", 0.4f); Toast(b.friend < 25 ? "Get a little closer to " + p.First + " first." : "Invite people over between 8 AM and 8 PM.", true); return; }
                Hud.CloseModal(); Invite(t);
            });
            Ui.Place((RectTransform)inv.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-14, 14), new Vector2(116, 42));
        }

        void Meter(Transform parent, Vector2 pos, float width, float t, Color color)
        {
            var bg = Ui.Panel("Meter", parent, new Color(1, 1, 1, 0.12f), false, 4f);
            Ui.Place(bg.rectTransform, new Vector2(0, 1), new Vector2(0, 1), pos, new Vector2(width, 10));
            var f = Ui.Panel("Fill", bg.transform, color, false, 4f);
            f.rectTransform.anchorMin = Vector2.zero;
            f.rectTransform.anchorMax = new Vector2(Mathf.Clamp(t, 0.05f, 1), 1);
            f.rectTransform.offsetMin = f.rectTransform.offsetMax = Vector2.zero;
        }

        void CallPerson(Townie t)
        {
            phone.Stand = You.transform.position; phone.Face = You.transform.eulerAngles.y;
            You.Use(phone, new Act
            {
                Name = "Call " + t.P.First, Minutes = 20, Main = Need.Social, Gain = 110, Trains = Skill.Charisma, Xp = 20, Prop = "phone", Line = "Hey " + t.P.First + "! It's " + Save.name + ".", Hidden = true,
                OnDone = l => { float m = Mult(t); t.B.friend = Mathf.Min(100, t.B.friend + 3 * m); Toast(t.P.First + " on the phone: \"" + Pick(SmallTalk[t.P.Trait]) + "\"   Friendship +" + Mathf.RoundToInt(3 * m)); },
            });
            if (Speed == 0) SetSpeed(1);
        }

        /// A set of choices with a detail line each, on the dial. Choices whose detail matters
        /// (prices, odds) read out in the middle on the first tap and happen on the second.
        void Tiles(string title, List<(string name, string sub, bool ok, Action pick)> items, int cols, Action back = null)
        {
            string head = title, note = null;
            int cut = title.IndexOf("  ·  ", StringComparison.Ordinal);
            if (cut > 0) { head = title.Substring(0, cut); note = title.Substring(cut + 5); }
            var list = new List<RadialDial.Item>();
            bool confirm = false;
            foreach (var (name, sub, ok, pick) in items)
            {
                string label = name, tag = null;
                int split = name.LastIndexOf(" · ", StringComparison.Ordinal);
                if (split > 0 && name.Substring(split).Contains("$")) { label = name.Substring(0, split).Trim(); tag = name.Substring(split + 3).Trim(); }
                else tag = Price(sub);
                if (ok && (tag != null || sub.Contains("%"))) confirm = true;
                bool love = sub.EndsWith("loves it");
                list.Add(new RadialDial.Item { Label = label, Sub = sub, Tag = tag, Enabled = ok, Pick = pick, Tint = love ? Pink : (Color?)null, Icon = ActIcons.Name(name) ?? ActIcons.Name(sub) ?? ActIcons.Name(title) });
            }
            Hud.OpenDial(note == null ? head : head + "\n" + note, list, new RadialDial.Options { Confirm = confirm, Icon = ActIcons.Name(title), Back = back });
        }

        /// The first "$1,200" in a line, or null.
        static string Price(string text)
        {
            int at = text.IndexOf('$');
            if (at < 0) return null;
            int end = at + 1;
            while (end < text.Length && (char.IsDigit(text[end]) || text[end] == ',' || text[end] == '.' || text[end] == 'k' || text[end] == 'M')) end++;
            string p = text.Substring(at, end - at).TrimEnd('.', ',');
            return p.Length > 1 ? p : null;
        }

        // ---------- Screenshot tour ----------

        IEnumerator PeopleShots(Func<string, float, IEnumerator> snap)
        {
            void Cam(Vector3 focus, float yaw, float pitch, float dist) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = focus; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = dist; }
            Townie T(string id) => townies.Find(x => x.P.Id == id);
            Hud.CloseModal();
            You.ResetAll();
            Save.day = 3; Save.minute = 9 * 60 + 30;
            foreach (var t in townies) PlaceForNow(t, true);
            var maya = T("maya"); var june = T("june"); var rosa = T("rosa"); var theo = T("theo"); var ben = T("ben");
            maya.B.met = true; maya.B.friend = 52; maya.B.romance = 30; maya.B.likes = 1 << 1; maya.B.facts = 2;
            june.B.met = true; june.B.friend = 78; june.B.likes = (1 << 1) | (1 << 8); june.B.facts = 3;
            rosa.B.met = true; rosa.B.friend = 46; rosa.B.romance = 58; rosa.B.dating = true; rosa.B.likes = 1 << 5;
            theo.B.met = true; theo.B.friend = 18;
            ben.B.met = true; ben.B.friend = 8;

            // Meeting someone new on Main Street.
            var jordan = T("jordan");
            Arrive(maya, SpotFor(maya, 0).at, 0, false);
            var mp = maya.Look.transform.position;
            You.Place(mp + new Vector3(0.2f, 0, -1.1f), 0);
            maya.Look.transform.rotation = Quaternion.Euler(0, 180, 0);
            Cam(mp + new Vector3(0, 0.6f, -0.5f), 300, 22, 6.5f);
            yield return snap("44-street-people", 2f);
            OpenThingMenu(maya.Spot, Rig.Cam.WorldToScreenPoint(maya.Head));
            yield return snap("45-person-menu", 1.2f);
            Hud.CloseMenu();
            Reply(maya, People.LoveLine[1]);
            yield return snap("46-conversation", 0.8f);
            OpenTopics(maya);
            yield return snap("47-topics", 1.2f);
            Hud.CloseModal();
            Decide(maya.P.Deep[0], s => { });
            yield return snap("48-deep-talk", 1.2f);
            Hud.CloseModal();
            OpenPeople();
            yield return snap("49-people-app", 1.2f);
            Hud.CloseModal();

            // A neighbor visiting.
            Save.minute = 15 * 60;
            You.ResetAll();
            You.Place(new Vector3(2.4f, 0, 1.6f), 300);
            StartVisit(june);
            Arrive(june, Armchair, 90, true);
            guestSeated = true; guestUntil = Now + 150;
            Reply(june, "Well hello, dear! I brought pie.");
            Cam(new Vector3(1.8f, 0.6f, 2.0f), 140, 30, 6.5f);
            yield return snap("50-visit", 2f);
            EndVisit(false);

            // A coffee date in the park.
            Save.minute = 17 * 60;
            You.ResetAll();
            dateWith = rosa; dateSpot = 0; dateUntil = Now + 180; rosa.Mode = 2;
            Arrive(rosa, CafeTable + new Vector3(0.72f, 0, 0), 270, true);
            You.Place(dateThings[0].Stand, 90);
            You.Enqueue(dateThings[0], dateThings[0].Get("Have the date"));
            Cam(CafeTable + new Vector3(0, 0.5f, 0), 170, 24, 6f);
            yield return snap("51-coffee-date", 4f);
            You.ResetAll();
            RunDate();
            yield return snap("52-date-choice", 1.2f);
            Hud.CloseModal();
            EndDate();
            Cam(PicnicAt, 200, 30, 9f);
            yield return snap("53-picnic-spot", 1.5f);
        }
    }
}

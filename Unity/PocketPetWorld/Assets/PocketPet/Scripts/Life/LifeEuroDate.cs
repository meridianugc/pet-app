using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// A weekend by train. You ask somebody at home; the first time you sit down in a train abroad they come down the aisle
    /// and take the seat across from you. Dinner in the dining car, then off at the other end with them beside you: one sight
    /// for the picture, one for the kiss. Every new city you take the train to starts another evening, until you fly home.
    public partial class Life
    {
        class DateRide { public int Train, Car, Seat = -1, Did; public Vector3 From, At; public float Yaw, Walk, Next; public bool Sat; }

        DateRide dateRide; Transform datePlates; int datePlatesSeat = -1, datePlatesCar = -1; bool dateScene, dateDining, dateDined; float dateSaid, dateFood; string dateSpotsOf = ""; readonly List<(string name, Vector3 at, float yaw)> dateSpots = new List<(string, Vector3, float)>();

        /// Who you're away with. Only somebody who's on their way or already here.
        Townie TripLove => L == null || L.tripWho == "" ? null : townies.Find(t => t.P.Id == L.tripWho);

        RadialDial.Item TrainDateItem(Townie t) => new RadialDial.Item { Label = "A weekend by train", Icon = "locomotive", Sub = L.tripWho != "" ? "One weekend at a time" : t.B.romance < 30 ? "A bit much for now. Small dates first" : "$300. They'll find you on a train abroad", Enabled = L.tripWho == "" && L.night < 0 && t.B.romance >= 30 && CanBuy(Save, 300), Pick = () => PlanTrip(t) };

        void PlanTrip(Townie t)
        {
            if (!CanBuy(Save, 300) || L.tripWho != "") return; Spend(300, "Love"); L.tripWho = t.P.Id; L.tripDay = Save.day; L.tripStage = 0; L.tripCity = ""; L.tripDone.Clear(); You.ResetAll();
            Reply(t, t.P.Trait switch { People.Trait.Shy => "A train? Just us? I'll bring a book. I won't open it.", People.Trait.Confident => "Finally. I've been packed since March.", People.Trait.Goofy => "I get the window. I get the window. I said it twice, it's legal now.", People.Trait.Dreamy => "Rain on the window, hills going by... yes. Yes.", _ => "You and me and a dining car? I'm already looking for my passport." });
            Toast("Fly anywhere with rails and take a train. " + t.P.First + " will find your seat."); Save.Write();
        }

        void DateTick(float dt)
        {
            if (L == null) return; var t = TripLove; if (t == null) { if (L.tripWho != "" && townies.Count > 0) L.tripWho = ""; return; } if (dateScene) return;
            bool home = Save.abroad == "" && euroTrip == null && !flying; if (home) { if (L.tripStage > 0) TripHome(t); else if (Save.day - L.tripDay > 9) { L.tripWho = ""; Notify("night", t.P.First, "I unpacked. Ask me again when you mean it.", null, null, 6); Bump(t, -2, -4, null); Save.Write(); } return; }
            if (Save.abroad == "west") return; if (datePlates != null && (!EuroAboard || euroSeat != datePlatesSeat || euroCar != datePlatesCar) && !dateDining) PlatesOff(); if (EuroAboard) DateAboard(t, dt); else { if (dateRide != null) DateOffTrain(); if (L.tripStage > 0) DateOut(t, dt); }
        }

        void DateBody(Townie t) { if (t.Mode == 8) return; if (t.Mode == 4) LetGo(t); t.Mode = 8; t.Route.Clear(); t.Arrived = null; t.Sitting = false; t.Look.AutoLook = false; if (t == Love) RingOn(t.Look, L.married || L.engaged ? L.worn : -1); }

        // ---------- Aboard ----------

        void DateAboard(Townie t, float dt)
        {
            var r = dateRide; if (r == null && L.tripStage > 0 && t.Mode == 8 && t.Out) t.Look.gameObject.SetActive(false); if (r != null && r.Train != euroTrain) { DateOffTrain(); r = null; } if (euroSeat >= 0 && !dateDining)
            {
                int want = DateSeat(); if (want >= 0 && (r == null || r.Car != euroCar || r.Seat != want))
                {
                    DateBody(t); var a = t.Look; var car = euroCars[euroTrain, euroCar].T; var s = Town.TrainPlans[euroCars[euroTrain, euroCar].Kind].Seats[want]; bool same = r != null && r.Car == euroCar; var from = same ? a.transform.localPosition : new Vector3(Town.TrainAisle, EuroRail.FloorY, s.At.z > 0 ? -9.6f : 9.6f); from.x = Town.TrainAisle; from.y = EuroRail.FloorY;
                    dateRide = r = new DateRide { Train = euroTrain, Car = euroCar, Seat = want, From = from, At = s.At, Yaw = s.Yaw, Did = r != null ? r.Did : 0 }; a.transform.SetParent(car, false); a.transform.localPosition = from; a.transform.localRotation = Quaternion.Euler(0, s.At.z > from.z ? 0 : 180, 0); a.gameObject.SetActive(true); a.Play("walk", true); a.LookAt = null;
                }
            }
            if (r == null || r.Sat || t.Look == null) return;
            r.Walk += dt * 1.25f; var aisle = new Vector3(Town.TrainAisle, EuroRail.FloorY, r.At.z); float along = Mathf.Abs(aisle.z - r.From.z); var p = r.Walk > along ? Vector3.MoveTowards(aisle, new Vector3(r.At.x, EuroRail.FloorY, r.At.z), r.Walk - along) : Vector3.MoveTowards(r.From, aisle, r.Walk); var way = r.Walk > along ? new Vector3(r.At.x - aisle.x, 0, 0) : new Vector3(0, 0, aisle.z - r.From.z); var b = t.Look.transform; b.localPosition = p; if (way.sqrMagnitude > 0.001f) b.localRotation = Quaternion.RotateTowards(b.localRotation, Quaternion.LookRotation(way), dt * 400); if (r.Walk < along + Mathf.Abs(r.At.x - aisle.x)) return;
            r.Sat = true; b.localPosition = r.At + Vector3.up * Sim.SitLift; b.localRotation = Quaternion.Euler(0, r.Yaw, 0); t.Look.Freeze("sitdown"); t.Look.LookAt = You.Head; Sfx("cloth1", 0.3f); r.Next = Time.time + 3;
            if (L.tripStage == 0) { L.tripStage = 1; NpcLine(t.Look, Pick(new[] { "Is this seat taken? It is now.", "I walked through four cars looking for you. The third one had a goat.", "Hi. I know. I can't believe I'm here either." }), 4); Burst(t.Look.transform.position + Vector3.up * 1.4f, Pink); Save.Write(); }
            else NpcLine(t.Look, Pick(new[] { "Good seats.", "Scoot. I want to see out too.", "So this is us now? Train people?" }), 3);
        }

        /// The seat across from yours, or the nearest one nobody has.
        int DateSeat()
        {
            bool Taken(int i) => i == euroSeat || euroFolk.Exists(f => f.Train == euroTrain && f.Car == euroCar && f.Seat == i) || euroOdd != null && euroOdd.Train == euroTrain && euroOdd.Car == euroCar && euroOdd.Seat == i; int at = EuroAcross(); if (at >= 0 && !Taken(at)) return at;
            var seats = Town.TrainPlans[euroCars[euroTrain, euroCar].Kind].Seats; var me = seats[euroSeat].At; float best = 3.2f * 3.2f; at = -1; for (int i = 0; i < seats.Count; i++) { if (seats[i].Bed || Taken(i)) continue; float d = (seats[i].At - me).sqrMagnitude; if (d < best) { best = d; at = i; } } return at;
        }

        /// Back on their own feet, next to you. Called before the car they sit in can go away.
        void DateOffTrain()
        {
            dateRide = null; PlatesOff(); var t = TripLove; if (t == null || !t.Made) return; var a = t.Look; HandsOf(a).Set(PocketPet.Gesture.Kind.None); a.transform.SetParent(peopleRoot, true); a.LookAt = null; a.Play("idle", true); DateBeside(a);
        }

        bool DateButton()
        {
            var t = TripLove; var r = dateRide; bool dining = euroSeat >= 0 && Town.TrainBar(euroCars[euroTrain, euroCar].Kind);
            if (dining && MateAcross && Time.time > dateFood && !dateDining) { JobButton("fork-and-knife-with-plate", () => MateDinner(true), 0, Pink); return true; }
            if (t == null || r == null || !r.Sat || euroSeat < 0 || r.Car != euroCar || Time.time < r.Next || dateDining) return false;
            if (dining && !dateDined) { JobButton("fork-and-knife-with-plate", () => DinnerDial(t), 0, Pink); return true; } if (r.Did == 7) return false; JobButton("red-heart", () => RideDial(t, r), 0, Pink); return true;
        }

        void RideDial(Townie t, DateRide r)
        {
            int topic = t.P.Likes.Length > 0 ? t.P.Likes[(Save.day + r.Car) % t.P.Likes.Length] : 0; void Did(int bit, float friend, float romance, string line) { r.Did |= bit; r.Next = Time.time + 6; Bump(t, friend, romance, line); }
            var l = new List<RadialDial.Item>
            {
                OddItem("Take their hand", "Across the table.", "handshake", () => { Did(1, 1, 4, t.P.Trait == People.Trait.Shy ? "...Okay. Don't let go, the whole car's looking." : "Your hands are cold. Give me the other one."); HandsOf(t.Look).Set(PocketPet.Gesture.Kind.Cup); StartCoroutine(After(5, () => { if (t.Made) HandsOf(t.Look).Set(PocketPet.Gesture.Kind.None); })); }, null, (r.Did & 1) == 0),
                OddItem("Ask about " + People.Topics[topic].ToLowerInvariant(), "They could go on for hours. You've got hours.", "speech-balloon", () => Did(2, 6, 2, "You want the short version or the whole tunnel version?"), null, (r.Did & 2) == 0),
                OddItem("Kiss them", "Nobody looks at anybody on trains.", "kiss-mark", () => { if (t.B.romance >= 35) Did(4, 2, 7, "Mmm. You taste like railway coffee."); else Did(4, 0, -2, "Oh. Look, a cow."); }, null, (r.Did & 4) == 0),
            };
            Hud.OpenDial("With " + t.P.First, l, new RadialDial.Options { Icon = "red-heart" });
        }

        // ---------- Dinner in the dining car ----------

        static readonly Dictionary<string, (string a, string b, string c)> RailMenus = new Dictionary<string, (string, string, string)>
        {
            ["italy"] = ("Cacio e pepe", "Saltimbocca", "Tiramisù, two spoons"), ["france"] = ("Steak frites", "Coq au vin", "Tarte Tatin, two forks"), ["germany"] = ("Sauerbraten", "Spätzle", "Black Forest cake"), ["austria"] = ("Schnitzel", "Tafelspitz", "Sachertorte, two forks"), ["switzerland"] = ("Fondue for two", "Rösti", "Chocolate mousse"),
            ["spain"] = ("Paella", "Jamón and manchego", "Churros to share"), ["portugal"] = ("Bacalhau", "Grilled sardines", "Two custard tarts"), ["japan"] = ("Sushi", "Wagyu bento", "Mochi, two of them"), ["greece"] = ("Moussaka", "Grilled octopus", "Baklava to share"), ["sweden"] = ("Meatballs and lingon", "Salmon with dill", "Cinnamon buns"),
        };

        void DinnerDial(Townie t)
        {
            var m = RailMenus.TryGetValue(Nation(EuroLandAhead()), out var own) ? own : ("Steak for two", "The fish", "One dessert, two forks"); var l = new List<RadialDial.Item>(); int k = 0;
            foreach (var (name, price, icon, sub) in new[] { (m.Item1, 70, "spaghetti", "And a bottle of the house red."), (m.Item2, 110, "fork-and-knife-with-plate", "The chef comes out to see who ordered it."), (m.Item3, 35, "shortcake", "Straight to the good part.") }) { int dish = k++, cost = price; l.Add(OddItem(name, sub, icon, () => { if (!CanBuy(Save, cost)) return; Spend(cost, "Dining car"); StartCoroutine(RailDinner(t, dish)); }, "$" + price, CanBuy(Save, cost))); }
            Hud.OpenDial("Dinner for two", l, new RadialDial.Options { Icon = "wine-glass" });
        }

        /// Plates, glasses and what's on them, on the table between your seat and the one across from it.
        void PlatesOn(int dish)
        {
            PlatesOff(); var car = euroCars[euroTrain, euroCar]; var s = Town.TrainPlans[car.Kind].Seats[euroSeat]; datePlates = new GameObject("Dinner").transform; datePlates.SetParent(car.T, false); datePlatesSeat = euroSeat; datePlatesCar = euroCar;
            float side = s.Yaw < 90 ? 1 : -1, mid = s.At.z + side * 0.74f, top = EuroRail.FloorY + 0.737f, x = s.At.x < -0.8f ? -0.98f : s.At.x < 0 ? -0.5f : 1.04f; var k = new Kit(); Material M(string hex, float g) => Shapes.Mat(Shapes.Hex(hex), g); var china = M("#F7F4EE", 0.75f); var rim = M("#C9A24A", 0.8f); var steel = M("#D3D7DC", 0.85f); var wine = M("#5E1224", 0.6f); var food = M(new[] { "#E2C66A", "#7A3A22", "#8A5A34" }[dish], 0.3f); var green = M("#4E8F3A", 0.3f); var red = M("#B8322B", 0.4f);
            foreach (int e in new[] { -1, 1 })
            {
                var c = new Vector3(x, top, mid + e * 0.175f); k.Cyl(china, c, 0.07f, 0.012f, 28, true, 0.5f, 0.112f); k.Cyl(rim, c + Vector3.up * 0.0115f, 0.113f, 0.002f, 28); k.Cyl(china, c + Vector3.up * 0.013f, 0.104f, 0.002f, 28);
                if (dish == 0) { for (int i = 0; i < 11; i++) { float a = i * 2.4f, q = 0.012f + i * 0.0042f; k.Tube(food, c + new Vector3(Mathf.Cos(a) * q, 0.02f + (11 - i) * 0.0016f, Mathf.Sin(a) * q), c + new Vector3(Mathf.Cos(a + 1.9f) * (q + 0.01f), 0.019f + (11 - i) * 0.0014f, Mathf.Sin(a + 1.9f) * (q + 0.01f)), 0.006f, 6); } k.Dome(food, c + Vector3.up * 0.014f, 0.058f, 0.024f, 16, 4); }
                else if (dish == 1) { k.Dome(food, c + new Vector3(0.02f, 0.014f, 0), 0.045f, 0.022f, 14, 4); k.Dome(food, c + new Vector3(-0.018f, 0.014f, e * 0.02f), 0.036f, 0.02f, 14, 4); for (int i = 0; i < 4; i++) k.Dome(i % 2 == 0 ? green : red, c + new Vector3(-0.05f + i * 0.012f, 0.014f, e * (-0.045f + i * 0.006f)), 0.013f, 0.014f, 8, 3); }
                else { k.Box(food, c + Vector3.up * 0.034f, new Vector3(0.085f, 0.04f, 0.055f), 20 * e); k.Box(china, c + Vector3.up * 0.057f, new Vector3(0.087f, 0.008f, 0.057f), 20 * e); k.Dome(red, c + Vector3.up * 0.06f, 0.009f, 0.014f, 8, 4); }
                foreach (int q in new[] { -1, 1 }) k.Box(steel, c + new Vector3(q * 0.138f, 0.003f, 0), new Vector3(0.012f, 0.004f, 0.16f), 0); var g = c + new Vector3(e * 0.14f, 0, -e * 0.11f); k.Cyl(Town.Fit.HouseGlass, g, 0.03f, 0.004f, 14); k.Cyl(Town.Fit.HouseGlass, g, 0.004f, 0.07f, 8); k.Cyl(wine, g + Vector3.up * 0.072f, 0.022f, 0.03f, 14, true, 0.5f, 0.032f); k.Cyl(Town.Fit.HouseGlass, g + Vector3.up * 0.07f, 0.024f, 0.07f, 16, false, 0.5f, 0.034f);
            }
            var bottle = new Vector3(x < 0 ? x - 0.3f : x + 0.24f, top, mid - 0.1f); if (x < -0.8f) bottle.x = x + 0.34f; k.Cyl(M("#1F3324", 0.8f), bottle, 0.036f, 0.19f, 16); k.Cyl(M("#1F3324", 0.8f), bottle + Vector3.up * 0.19f, 0.036f, 0.035f, 16, true, 0.5f, 0.014f); k.Cyl(M("#1F3324", 0.8f), bottle + Vector3.up * 0.225f, 0.014f, 0.07f, 12); k.Cyl(china, bottle + Vector3.up * 0.06f, 0.0365f, 0.08f, 16, false); k.Build(datePlates, "Dinner");
        }

        void PlatesOff() { if (datePlates == null) return; foreach (var f in datePlates.GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh != null && f.sharedMesh.name == Kit.KitMesh) Destroy(f.sharedMesh); Destroy(datePlates.gameObject); datePlates = null; datePlatesSeat = datePlatesCar = -1; }

        IEnumerator RailDinner(Townie t, int dish)
        {
            dateDining = true; int seat = euroSeat; bool Still() => EuroAboard && euroSeat == seat && dateRide != null && dateRide.Sat && t.Made; PlatesOn(dish); Sfx("cloth1", 0.3f); var theirs = HandsOf(t.Look); IEnumerator Wait(float s) { for (float w = 0; w < s && Still(); w += Time.deltaTime) yield return null; }
            void Say(string line, float s) { if (Still()) NpcLine(t.Look, line, s); } int like = Taste(t.P, 1); Say(like > 0 ? "Oh, they make the sauce here. On a TRAIN. Who does that?" : like < 0 ? "I usually just have toast. This is... a lot better than toast." : "Look at us. Tablecloth and everything.", 3.6f); theirs.Set(PocketPet.Gesture.Kind.Sip); if (You.Hands != null) You.Hands.Set(PocketPet.Gesture.Kind.Sip); yield return Wait(4.2f); theirs.Set(PocketPet.Gesture.Kind.Talk);
            Say(Pick(new[] { "My grandparents met on a night train. He'd taken the wrong one.", "If we never got off, how long until anybody noticed?", "Tell me something you've never told anybody. We're between countries. It doesn't count." }), 4); yield return Wait(4.4f); int got = -1, score = 0;
            if (Still())
            {
                var l = new List<RadialDial.Item>(); int i = 0; foreach (var (label, icon, sub) in new[] { ("Tell the truth", "speech-balloon", "All of it, for once"), ("Raise a glass", "wine-glass", "To wrong trains"), ("Steal a bite", "fork-and-knife-with-plate", "Theirs looks better") }) { int k = i++; l.Add(new RadialDial.Item { Label = label, Icon = icon, Sub = sub, Pick = () => got = k }); }
                Hud.OpenDial(t.P.First + " waits", l, new RadialDial.Options { Icon = "red-heart", MustPick = true }); for (float w = 0; got < 0 && Still(); w += Time.deltaTime) { if (Shooting && w > 3) got = 1; yield return null; } if (Hud.Dial != null) Hud.Dial.Close();
                if (got == 0) { bool deep = t.P.Trait == People.Trait.Warm || t.P.Trait == People.Trait.Dreamy || t.P.Trait == People.Trait.Shy; score = deep ? 4 : 2; if (L.who == t.P.Id || Love == t) L.trust = Mathf.Min(100, L.trust + 5); Say(deep ? "Thank you. I mean it. That stays on this train." : "Huh. I did not have that on my list. Come here.", 4); }
                else if (got == 1) { score = 3; theirs.Set(PocketPet.Gesture.Kind.Sip); Say("To wrong trains. And the right seat.", 3.6f); } else if (got == 2) { bool fun = t.P.Trait == People.Trait.Goofy || t.P.Trait == People.Trait.LaidBack || t.P.Trait == People.Trait.Cheerful; score = fun ? 4 : 1; Say(fun ? "HEY. Fine. Then I'm having your potatoes." : "You could have ordered two.", 3.6f); } yield return Wait(4);
            }
            dateDining = false; if (t.Made) HandsOf(t.Look).Set(PocketPet.Gesture.Kind.None); if (You.Hands != null) You.Hands.Set(PocketPet.Gesture.Kind.None); if (got < 0) yield break; dateDined = true; Save.needs[(int)Need.Hunger] = Mathf.Min(100, Save.needs[(int)Need.Hunger] + (dish == 2 ? 35 : 75)); Save[Need.Fun] = Mathf.Min(100, Save[Need.Fun] + 20); Save[Need.Social] = 100; if (dateRide != null) dateRide.Next = Time.time + 4; Bump(t, 4, 5 + score * 2, null); Save.Write();
        }

        // ---------- Out in the city ----------

        /// Off the train in a city the two of you haven't had yet.
        void DateArrives(string city)
        {
            var t = TripLove; dateDined = false; if (t == null || L.tripStage == 0 || dateRide == null || L.tripCity == city || L.tripDone.Contains(city)) return; L.tripCity = city; L.tripStage = 1; dateSpotsOf = ""; DateGoal(t, 5);
        }

        /// Two places worth the walk, always the same two for a city.
        bool DateSpots()
        {
            var land = Abroad.Here; if (land == null || !land.Built || L.tripCity == "") return false; if (dateSpotsOf == land.Id + L.tripCity) return dateSpots.Count > 0; dateSpotsOf = land.Id + L.tripCity; dateSpots.Clear(); var line = land.Line; int stop = line != null && !line.Open ? EuroStopOf(line, L.tripCity) : -1; if (stop < 0) return false; var from = line.Stops[stop].Front;
            var all = new List<(string name, Vector3 at, float yaw)>(); foreach (var s in land.Spots) { float d = Flat(s.at - from).magnitude; string n = s.name.ToLowerInvariant(); if (d < 90 || d > 1100 || n.Contains("station") || n.Contains("airport") || n.Contains("shop") || n.Contains("motor") || n.Contains("police") || n.Contains("bank") || n.Contains("prison")) continue; all.Add(s); } all.Sort((a, b) => Flat(a.at - from).sqrMagnitude.CompareTo(Flat(b.at - from).sqrMagnitude));
            if (all.Count > 0) { dateSpots.Add(all[all.Count / 4]); var first = dateSpots[0]; int best = -1; float far = 1e9f; for (int i = 0; i < all.Count; i++) { float d = Flat(all[i].at - first.at).magnitude; if (d > 70 && d < far) { far = d; best = i; } } if (best >= 0) dateSpots.Add(all[best]); } return dateSpots.Count > 0;
        }

        void DateGoal(Townie t, float wait)
        {
            StartCoroutine(After(wait, () => { if (TripLove != t || !t.Made || L.tripStage < 1 || L.tripStage > 2 || !DateSpots()) return; var s = dateSpots[Mathf.Min(L.tripStage - 1, dateSpots.Count - 1)]; SetWaypoint(s.at, s.name); if (t.Out) NpcLine(t.Look, L.tripStage == 1 ? Pick(new[] { s.name + ". I want the picture. You, me, and that.", "First " + s.name + ". Then food. Then more food." }) : "One more. " + s.name + ", before it gets crowded. Or after. I don't care, just walk with me.", 4.5f); }));
        }

        void DateBeside(Avatar a)
        {
            var me = You.transform.position; var turn = Quaternion.Euler(0, You.transform.eulerAngles.y, 0); foreach (var o in new[] { new Vector3(-0.9f, 0, -0.3f), new Vector3(0.9f, 0, -0.3f), new Vector3(0, 0, -1.1f), Vector3.zero }) { var p = Flat(me) + turn * o; if (o != Vector3.zero && !WalkableHere(new Vector3(p.x, me.y, p.z))) continue; p.y = DateFloor(p); a.transform.SetPositionAndRotation(p, turn); return; }
        }

        float DateFloor(Vector3 p) { var me = You.transform.position; if (me.y > 1 || me.y < -1) return me.y; float mine = Abroad.H(me.x, me.z); return Mathf.Abs(Abroad.Feet - mine) > 0.6f && Flat(p - me).sqrMagnitude < 36 ? Abroad.Feet : Abroad.H(p.x, p.z); }

        void DateOut(Townie t, float dt)
        {
            if (Abroad.Here == null || !Abroad.Here.Built) return; DateBody(t); var a = t.Look; bool away = Inside || InCar || flying || InFight; if (away) { if (a.gameObject.activeSelf) a.gameObject.SetActive(false); return; } var me = You.transform.position; if (!a.gameObject.activeSelf) { if (a.transform.parent != peopleRoot) a.transform.SetParent(peopleRoot, true); a.gameObject.SetActive(true); DateBeside(a); a.Play("idle", true); }
            // Beside you, a step behind, the way people walk who know each other.
            var tr = a.transform; var p = tr.position; float gap = Flat(me - p).magnitude; var turn = Quaternion.Euler(0, You.transform.eulerAngles.y, 0); var to = Flat(me + turn * new Vector3(-0.85f, 0, -0.35f) - p); float far = to.magnitude; if (gap > 26 || gap > 9 && !Seen(p)) { DateBeside(a); return; } float speed = gap < 1.25f && far < 1.3f ? 0 : far > 4.5f ? 4.8f : far > 0.45f ? Mathf.Clamp(far * 1.5f, 1.3f, 2.6f) : 0;
            if (speed > 0)
            {
                var dir = to.normalized; var step = dir * Mathf.Min(speed * dt, far); bool Ok(Vector3 s) { var q = p + s + s.normalized * 0.25f; q.y = me.y; return WalkableHere(q); } if (!Ok(step)) { var sx = new Vector3(step.x, 0, 0); var sz = new Vector3(0, 0, step.z); step = Mathf.Abs(step.x) > 1e-4f && Ok(sx) ? sx : Mathf.Abs(step.z) > 1e-4f && Ok(sz) ? sz : Vector3.zero; }
                p += step; p.y = Mathf.MoveTowards(tr.position.y, DateFloor(p), dt * 6); tr.position = p; if (step.sqrMagnitude > 1e-9f) tr.rotation = Quaternion.Slerp(tr.rotation, Quaternion.LookRotation(Flat(step)), 1 - Mathf.Exp(-dt * 7)); else speed = 0; a.LookAt = null;
            }
            else { p.y = DateFloor(p); tr.position = p; var look = Flat(me - p); if (look.sqrMagnitude > 0.2f) tr.rotation = Quaternion.Slerp(tr.rotation, Quaternion.LookRotation(look), 1 - Mathf.Exp(-dt * 3)); a.LookAt = You.Head; } a.Play(speed > 3.4f ? "run" : speed > 0 ? "walk" : "idle", false, true);
            if (dateSaid < Time.time && gap < 5 && !Hud.Busy) { if (dateSaid > 0) NpcLine(a, Pick(new[] { "Smell that? Somebody's baking.", "I'd live there. That window. With the plants.", "Don't look at the map. Let's get lost a little.", "My feet hurt and I'm very happy.", "Take my hand, there are scooters.", "I'm learning one word here. I've decided it's 'cake'." }), 3.6f); dateSaid = Time.time + 70; }
            if (L.tripStage > 2 || jobButtonUp || ScoreOn || Hud.Busy || gap > 7 || !DateSpots()) return; var spot = dateSpots[Mathf.Min(L.tripStage - 1, dateSpots.Count - 1)]; if (Flat(spot.at - me).magnitude > 17) return; if (L.tripStage == 1) JobButton("camera-with-flash", () => StartCoroutine(DatePicture(t, spot.yaw)), 0, Pink); else JobButton("kiss-mark", () => StartCoroutine(DateKiss(t)), 0, Pink);
        }

        /// Both of you with your backs to it, squinting, somebody's scooter in the corner.
        IEnumerator DatePicture(Townie t, float yaw)
        {
            dateScene = true; ShowScoreButton(null); Hud.SetFight(true); You.ResetAll(); var me = You.transform.position; var turn = Quaternion.Euler(0, yaw, 0); You.Place(me, yaw + 180); var body = You.Look.transform.position; var them = t.Look.transform; var beside = body + turn * Vector3.right * 0.52f; beside.y = body.y; them.SetPositionAndRotation(beside, Quaternion.Euler(0, yaw + 184, 0)); t.Look.Play("idle", false, true); var mid = (body + beside) / 2; var eye = mid - turn * Vector3.forward * 2.15f + Vector3.up * 1.42f; var look = mid + Vector3.up * 1.62f; You.Look.LookAt = t.Look.LookAt = eye;
            NpcLine(t.Look, Pick(new[] { "Hold it higher. Higher. You have arms, use them.", "Don't do the face. That's the face.", "On three. One, two..." }), 2.6f); HandsOf(t.Look).Set(PocketPet.Gesture.Kind.Wave); yield return Over(2.8f, x => Lens(eye - turn * Vector3.forward * (1 - x) * 0.5f, look, 58)); Sfx("click_001", 0.7f); var flash = new GameObject("Flash").AddComponent<Light>(); flash.transform.position = eye; flash.range = 9; flash.intensity = 5; flash.shadows = LightShadows.None; yield return Over(0.14f, x => Lens(eye, look, 58)); Destroy(flash.gameObject); yield return Over(1.6f, x => Lens(eye, look, 58));
            HandsOf(t.Look).Set(PocketPet.Gesture.Kind.None); You.Look.LookAt = t.Look.LookAt = null; Hud.SetFight(false); FilmOver(); dateScene = false; L.tripStage = 2; Bump(t, 5, 8, "That one. That one goes on the fridge."); Save[Need.Fun] = Mathf.Min(100, Save[Need.Fun] + 25); DateGoal(t, 5); Save.Write();
        }

        IEnumerator DateKiss(Townie t)
        {
            dateScene = true; ShowScoreButton(null); Hud.SetFight(true); You.ResetAll(); var them = t.Look.transform; var body = You.Look.transform.position; var way = Flat(body - them.position); if (way.sqrMagnitude < 0.01f) way = -You.transform.forward; way.Normalize(); You.Place(You.transform.position, Quaternion.LookRotation(-way).eulerAngles.y); var close = body - way * 0.43f; close.y = body.y; var from = them.position; var mid = body - way * 0.2f + Vector3.up * 1.35f; var side = Vector3.Cross(Vector3.up, way); float Room(Vector3 d) => Physics.Raycast(mid, d, out var h, 4) ? h.distance : 4; if (Room(side) < Room(-side)) side = -side; float far = Mathf.Min(3.1f, Room(side) - 0.25f);
            NpcLine(t.Look, Pick(new[] { "Okay. I get it now. Why people write songs about this place.", "Don't say anything. You'll say something about the train.", "Come here." }), 2.8f); t.Look.Play("walk", false, true); yield return Over(1.2f, x => { them.position = Vector3.Lerp(from, close, x); them.rotation = Quaternion.LookRotation(way); Lens(mid + side * far + Vector3.up * 0.3f, mid, 48); }); t.Look.Play("idle", false, true); bool burst = false;
            yield return Over(4.6f, x => { Embrace(You.Look, t.Look); Lens(mid + Quaternion.Euler(0, x * 46, 0) * side * far + Vector3.up * (0.3f + x * 0.5f), mid, 48); if (!burst && x > 0.3f) { burst = true; Burst(mid + Vector3.up * 0.6f, Pink); Sfx("jingle_achievement_00", 0.45f); } });
            EndEmbrace(You.Look, t.Look); Hud.SetFight(false); FilmOver(); dateScene = false; var b = t.B; b.dates++; L.nights++; L.tripStage = 3; if (!L.tripDone.Contains(L.tripCity)) L.tripDone.Add(L.tripCity); if (Love == t) L.trust = Mathf.Min(100, L.trust + 6); Save[Need.Social] = 100; Bump(t, 8, 16, "I'm keeping this one. " + L.tripCity + ". With you."); if (!b.dating && !b.partner && b.romance >= 35) { b.dating = true; Toast("You and " + t.P.First + " are dating now!"); Sfx("jingle_skill", 0.7f); } else if (L.ring >= 0 && !L.engaged && !L.married) Toast("You've got a ring in your pocket. Just saying."); else Toast(L.tripDone.Count == 1 ? "Take the train to another city together, or fly home whenever you like." : L.tripDone.Count + " cities together."); Save.Write();
        }

        void TripHome(Townie t)
        {
            int n = L.tripDone.Count; if (dateRide != null) DateOffTrain(); L.tripWho = ""; L.tripStage = 0; L.tripCity = ""; L.tripDone.Clear(); if (t.Made) { t.Look.transform.SetParent(peopleRoot, true); t.Look.LookAt = null; t.Look.AutoLook = true; t.Look.gameObject.SetActive(false); } t.Mode = 3; t.SpotIndex = -1;
            Notify("night", t.P.First, n == 0 ? "Home. We mostly saw a train. It was a good train." : n == 1 ? "Home. My shoes still smell like rails. Best weekend." : n + " cities. " + n + "! I fell asleep on the sofa with my coat on.", null, null, 7); Bump(t, 3, 2 + n * 2, null); Save.Write();
        }
    }
}

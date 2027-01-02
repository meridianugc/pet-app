using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Harbor part 2: Bayside Yachts sells four yachts and a sportfisher (picked on a dial of 3D
    /// photos). Your yacht lies at the end of the marina dock: take her out, go aboard and live on
    /// her (sleep, cook, shower, the bar), throw a party on deck at night or rent her out for
    /// parties. The sportfisher runs Reel Deal fishing charters: clients on deck, the fishing
    /// grounds offshore, three fish to land, pay and tips back at the dock. Harbor Fish Co. buys
    /// your catch for more than the pier and serves fish and chips. All three can be bought.
    public partial class Life
    {
        class YachtSpec { public string Name, Sub, Hull; public int Kind, Price, Guests, Rent; public float Len, Scale, Top, Accel; }

        static readonly YachtSpec[] Yachts =
        {
            new YachtSpec { Name = "Coastline 42 Cruiser", Sub = "A flybridge cruiser for weekends. Sleeps two, eight on deck", Kind = 1, Len = 12, Scale = 1.05f, Hull = "#F4F1EA", Price = 185000, Top = 17, Accel = 4, Guests = 8, Rent = 900 },
            new YachtSpec { Name = "Westwind 46 Sailing Yacht", Sub = "Quiet, fast under sail, a teak deck", Kind = 0, Len = 13, Scale = 1.12f, Hull = "#1F3A5F", Price = 320000, Top = 11, Accel = 2.6f, Guests = 8, Rent = 1400 },
            new YachtSpec { Name = "Aurora 65 Motor Yacht", Sub = "Three decks, a hot tub up top, fourteen guests", Kind = 1, Len = 13, Scale = 1.5f, Hull = "#E9E2D2", Price = 680000, Top = 19, Accel = 3.2f, Guests = 14, Rent = 3200 },
            new YachtSpec { Name = "Leviathan 92 Superyacht", Sub = "The biggest boat in the Harbor. Crew quarters, a party deck", Kind = 1, Len = 14, Scale = 2.0f, Hull = "#1E2A3A", Price = 2400000, Top = 18, Accel = 2.4f, Guests = 24, Rent = 9500 },
        };

        static readonly YachtSpec Sportfisher = new YachtSpec { Name = "Reel Deal 38 Sportfisher", Sub = "A center console with a T-top and rod holders. Runs fishing charters", Kind = 2, Len = 11, Scale = 1.15f, Hull = "#F4F1EA", Price = 95000, Top = 22, Accel = 5, Guests = 4 };

        static readonly Vector3 FishingGrounds = new Vector3(660, 0, -905);

        Car yachtCar, sportCar;
        int yachtIndex = -1, sportIndex = -1;
        bool partyOn;
        Transform partyRoot;
        int charterStage;            // 0 none, 1 heading out, 2 fishing, 3 heading home
        int charterFishCount, charterKg;
        readonly List<Avatar> charterClients = new List<Avatar>();
        bool charterAsked;

        static float YachtBeam(YachtSpec y) => Town.BoatBeam(y.Kind, y.Len * y.Scale);
        static float YachtDeck(YachtSpec y) => y.Kind == 1 ? 0.98f : y.Kind == 0 ? 0.5f : 0.42f;

        Car.Model YachtModelSpec(YachtSpec y) => new Car.Model { Brand = y.Name.Split(' ')[0], Name = y.Name.Substring(y.Name.IndexOf(' ') + 1), Kit = "built", Price = y.Price, TopSpeed = y.Top, Accel = y.Accel, Grip = 0.8f, Paint = y.Hull, Boat = true, Build = c => BuildYacht(c, y) };

        void BuildYacht(Car c, YachtSpec y)
        {
            var life = this; bool sport = y == Sportfisher; var v = Town.MoorYours(c.Body, y.Name, y.Kind, y.Len * y.Scale, y.Hull, y.Price % 97, sport ? -1 : 1, 0.05f, (id, t) => life.OwnBoat(sport, id, t)); if (sport) life.sportShip = v; else life.yachtShip = v;
            float deck = YachtDeck(y), L = y.Len * y.Scale;
            Rider(c.Body, y.Kind == 1 ? new Vector3(YachtBeam(y) - 1.3f, 1.6f, L * 0.15f - 1.25f) : y.Kind == 0 ? new Vector3(0, 0.95f, -L * 0.36f - 0.5f) : new Vector3(-0.16f, deck + 0.6f, L * 0.02f - 0.75f), false, false);
            c.Length = y.Len * y.Scale; c.Width = YachtBeam(y) * 2;
        }

        void SetUpHarbor2()
        {
            if (Town == null || crafts.Count == 0) return;
            // Doors for the Harbor's businesses, if the sheds were built after the CEO doors went in.
            foreach (var id in new[] { "yachts", "harborfish", "reeldeal" })
            {
                var site = Town.Site(id);
                if (site == null || site.Door == Vector3.zero) continue;
                bool made = false;
                foreach (var t in Town.transform.GetComponentsInChildren<Thing>(true)) if (t.Id == "biz-" + id) { made = true; break; }
                if (!made) MakeBizDoor(site, Town.transform);
            }
            if (Save.yachtSlip >= 0 && Save.yachtsOwned.Contains(Save.yachtSlip)) MoorYacht(Save.yachtSlip);
            if (Save.sportOwned) MoorSport();
        }

        // ---------- Your slip ----------

        static YachtSpec BoatSpec(int i) => i < Yachts.Length ? Yachts[i] : Sportfisher;
        static string BoatKey(int i) => i < Yachts.Length ? "yacht" + i : "yacht-sport";
        static string BoatIcon(OwnPlace p) => BoatSpec(p.Boat).Kind == 0 ? "sailboat" : BoatSpec(p.Boat).Kind == 2 ? "motor-boat" : "ship";
        bool OwnsBoat(int i) => i < Yachts.Length ? Save.yachtsOwned.Contains(i) : Save.sportOwned;
        /// Tied up and ready: the sportfisher always, and the one yacht that's in your slip.
        bool AtDock(int i) => OwnsBoat(i) && (i >= Yachts.Length || Save.yachtSlip == i);
        /// Where you stand on the marina dock to step onto it.
        static (Vector3 stand, float face) BoatStand(int i) => i < Yachts.Length ? (new Vector3(Town.MarinaDockX + 0.9f, 0, -744), 90) : (new Vector3(Town.MarinaDockX - 0.9f, 0, -748), 270);
        /// The pin for a yacht in dry stack is the one in the slip: that's where it will be when you get there.
        string MapKey(OwnPlace p) => p.Boat >= 0 && p.Boat < Yachts.Length && Save.yachtSlip >= 0 ? BoatKey(Save.yachtSlip) : p.Key;

        /// Why the yacht in the slip can't be swapped right now, or null.
        string SlipBusy => yachtCar == null ? null : boating && MyCar == yachtCar ? "Bring the " + Yachts[Save.yachtSlip].Name + " back to the dock first" : partyOn ? "Not with a party on board" : yachtShip != null && Vessel.Here == yachtShip ? "Step off the " + Yachts[Save.yachtSlip].Name + " first" : null;

        /// Puts one of your yachts in the slip, and the one that was there in dry stack.
        bool ToSlip(int k)
        {
            if (SlipBusy is string no) { Toast(no + ".", true); return false; }
            MoorYacht(k); Toast("Bayside is putting the " + Yachts[k].Name + " in your slip."); if (!Shooting) Save.Write(); return true;
        }

        void MoorYacht(int k)
        {
            var y = Yachts[k];
            var at = new Vector3(Town.MarinaDockX + 1.5f + YachtBeam(y) + 0.55f, Town.OceanY, -744);
            var stand = BoatStand(k).stand;
            if (yachtCar != null && yachtIndex >= 0)
            {
                // Swap the boat in the slip: the old one goes, the new one comes.
                Destroy(yachtCar.gameObject);
                crafts[yachtIndex] = null;
            }
            var car = Car.Spawn(transform, YachtModelSpec(y), at, 180);
            car.Fuel = 100; car.SetUpSound(); car.Running = false;
            car.Bumped += v => { Sfx("impactSoft_medium_000", 0.4f); Buzz(); };
            if (yachtIndex < 0) { yachtIndex = crafts.Count; crafts.Add(car); craftHome.Add((at, 180, stand)); }
            else { crafts[yachtIndex] = car; craftHome[yachtIndex] = (at, 180, stand); }
            yachtCar = car;
            Save.yachtSlip = k;
            var t = car.gameObject.AddComponent<Thing>();
            t.Id = "yacht"; t.Title = y.Name + "  ·  yours"; t.Stand = stand; t.Face = 90;
            int idx = yachtIndex;
            t.Add(new Act { Name = "Take her out", Minutes = 0.5f, Blocked = s => InCar ? "Get out of your car first" : PalmBlocked() ?? (partyOn ? "Not with a party on board" : null), OnDone = l => l.StartBoat(idx) });
            t.Add(new Act { Name = "Throw a yacht party · $1,500", Minutes = 0, Line = "Call everyone. Party on the boat!", Blocked = s => { float h = s.minute / 60f; return partyOn ? "The party's going" : h >= 3 && h < 19 ? "Parties start at 7 PM" : !CanBuy(s, 1500) ? ShortBy(s, 1500) : null; }, OnDone = l => l.StartCoroutine(l.YachtParty()) });
            t.Add(new Act { Name = "Rent her out for parties", Minutes = 0, Blocked = s => s.yachtRentOut ? "She's already listed: $" + y.Rent.ToString("N0") + " a night" : null, OnDone = l => { l.Save.yachtRentOut = true; l.Toast("Listed with Bayside Yachts: party groups rent her for $" + y.Rent.ToString("N0") + " a night while you're not aboard."); } });
            t.Add(new Act { Name = "Stop renting her out", Minutes = 0, Blocked = s => !s.yachtRentOut ? "She isn't listed" : null, OnDone = l => { l.Save.yachtRentOut = false; l.Toast("She's all yours again."); } });
            t.Add(new Act { Name = "Bring another yacht here", Minutes = 0, Blocked = s => s.yachtsOwned.Count < 2 ? "You only have the one" : null, OnDone = l => l.SlipDial() });
        }

        void MoorSport()
        {
            var y = Sportfisher;
            var at = new Vector3(Town.MarinaDockX - 1.5f - YachtBeam(y) - 0.55f, Town.OceanY, -748);
            var stand = BoatStand(Yachts.Length).stand;
            var car = Car.Spawn(transform, YachtModelSpec(y), at, 180);
            car.Fuel = 100; car.SetUpSound(); car.Running = false;
            car.Bumped += v => { Sfx("impactSoft_medium_000", 0.4f); Buzz(); };
            sportIndex = crafts.Count; crafts.Add(car); craftHome.Add((at, 180, stand));
            sportCar = car;
            var t = car.gameObject.AddComponent<Thing>();
            t.Id = "sportfisher"; t.Title = y.Name + "  ·  yours"; t.Stand = stand; t.Face = 270;
            int idx = sportIndex;
            t.Add(new Act { Name = "Take her out", Minutes = 0.5f, Blocked = s => InCar ? "Get out of your car first" : PalmBlocked(), OnDone = l => l.StartBoat(idx) });
            t.Add(new Act { Name = "Run a fishing charter", Minutes = 0, Line = "Welcome aboard, folks!", Blocked = s => CharterBlocked(s), OnDone = l => l.StartCharter() });
        }

        void SlipDial()
        {
            var items = new List<RadialDial.Item>();
            foreach (var k in Save.yachtsOwned)
            {
                int i = k; var y = Yachts[k];
                items.Add(new RadialDial.Item { Label = y.Name.Replace(" Sailing Yacht", "").Replace(" Motor Yacht", "").Replace(" Superyacht", "").Replace(" Cruiser", ""), Sub = y.Sub, Current = Save.yachtSlip == i, Model = p => Town.YachtModel(p, y.Kind, y.Len, y.Hull, y.Price % 97, y.Scale), ModelKey = "yacht" + i, Pick = () => { if (Save.yachtSlip != i) ToSlip(i); } });
            }
            Hud.OpenDial("Your slip", items, new RadialDial.Options { Icon = "anchor", Text = "Which of your yachts sits at the end of the marina dock? The rest wait in Bayside's dry stack." });
        }

        // ---------- Buying ----------

        void OpenYachtDial()
        {
            var items = new List<RadialDial.Item>();
            for (int i = 0; i < Yachts.Length; i++)
            {
                int k = i; var y = Yachts[i];
                bool have = Save.yachtsOwned.Contains(k);
                items.Add(new RadialDial.Item
                {
                    Label = y.Name.Split(' ')[0] + " " + y.Name.Split(' ')[1], Sub = y.Name + ". " + y.Sub + ". Rents for $" + y.Rent.ToString("N0") + " a night.", Tag = have ? "Yours" : "$" + y.Price.ToString("N0"),
                    Current = have, Enabled = !have && CanBuy(Save, y.Price),
                    Model = p => Town.YachtModel(p, y.Kind, y.Len, y.Hull, y.Price % 97, y.Scale), ModelKey = "yacht" + k,
                    Pick = () => BuyYacht(k),
                });
            }
            bool sport = Save.sportOwned;
            items.Add(new RadialDial.Item
            {
                Label = "Sportfisher", Sub = Sportfisher.Name + ". " + Sportfisher.Sub + ".", Tag = sport ? "Yours" : "$" + Sportfisher.Price.ToString("N0"), Current = sport, Enabled = !sport && CanBuy(Save, Sportfisher.Price),
                Model = p => Town.YachtModel(p, Sportfisher.Kind, Sportfisher.Len, Sportfisher.Hull, 7, Sportfisher.Scale), ModelKey = "yacht-sport",
                Pick = BuySport,
            });
            Hud.OpenDial("Bayside Yachts", items, new RadialDial.Options { Icon = "ship", Confirm = true, Text = "Your yacht lies at the end of the marina dock. Live aboard, throw parties, or rent her out. Dirty money works here too (+25%)." });
        }

        void BuyYacht(int k)
        {
            var y = Yachts[k];
            if (Save.yachtsOwned.Contains(k) || !CanBuy(Save, y.Price)) return;
            PayBusiness(y.Price, y.Name);
            Save.yachtsOwned.Add(k);
            bool inSlip = SlipBusy == null; if (inSlip) MoorYacht(k);
            Sfx("jingle_skill", 0.7f);
            Burst(You.Head, Shapes.Hex("#1F6FB2"));
            JustBought(BoatKey(k));
            Toast("The " + y.Name + " is yours! " + (inSlip ? "She's at the end of the marina dock." : "She's in dry stack until your slip is free."));
            Save.Write();
        }

        void BuySport()
        {
            if (Save.sportOwned || !CanBuy(Save, Sportfisher.Price)) return;
            PayBusiness(Sportfisher.Price, Sportfisher.Name);
            Save.sportOwned = true;
            MoorSport(); JustBought(BoatKey(Yachts.Length));
            Sfx("jingle_skill", 0.7f);
            Toast("The sportfisher is yours, on the marina dock. Book fishing charters at Reel Deal (the Bait & Tackle shed) or from the boat.");
            Save.Write();
        }

        // ---------- Aboard ----------

        Vessel yachtShip, sportShip;

        /// Each frame: while you're out on the water nobody walks on.
        void YourBoatsTick()
        {
            if (yachtShip != null) yachtShip.Out = boating && InCar && MyCar == yachtCar; if (sportShip != null) sportShip.Out = boating && InCar && MyCar == sportCar;
            if (Vessel.Here != null && Vessel.Here == yachtShip && Save.First("aboard")) Toast("She's all yours. Sleep, cook and live here as long as you like.");
        }

        /// What the things aboard do when the boat is yours.
        void OwnBoat(bool sport, string id, Thing t)
        {
            int idx = sport ? sportIndex : yachtIndex;
            if (id == "fly")
            {
                t.Acts.Insert(0, new Act { Name = "Take her out", Minutes = 0, Line = "Cast off!", Blocked = s => PalmBlocked() ?? (!sport && partyOn ? "Not with a party on board" : null), OnDone = l => l.StartBoat(sport ? l.sportIndex : l.yachtIndex) });
                if (sport) t.Add(new Act { Name = "Run a fishing charter", Minutes = 0, Line = "Welcome aboard, folks!", Blocked = s => CharterBlocked(s), OnDone = l => l.StartCharter() });
            }
            else if (id == "berth") t.Acts.Insert(0, new Act { Name = "Sleep aboard", Minutes = 480, Main = Need.Energy, Gain = 16, UntilFull = true, Pose = Pose.Lie, Asleep = true, Line = "Rocked to sleep by the harbor...", Done = "Gulls and soft water. Good morning.", OnDone = l => l.Save.yachtNights++ });
            else if (id == "galley") { t.Add(new Act { Name = "Cook in the galley", Minutes = 40, Main = Need.Hunger, Gain = 110, Trains = Skill.Cooking, Xp = 60, Prop = "pan", Line = "Grilled fish, a squeeze of lemon.", Done = "Dinner on the water." }); t.Add(new Act { Name = "Mix a drink", Minutes = 10, Main = Need.Fun, Gain = 50, Prop = "mug", Line = "Something with rum.", OnDone = l => l.Sip(1) }); }
        }

        // ---------- A party on deck ----------

        IEnumerator YachtParty()
        {
            if (partyOn || yachtCar == null) yield break;
            var y = Yachts[Save.yachtSlip];
            Spend(1500, "Yacht party");
            partyOn = true;
            Save.yachtParties++;
            BuildParty(y);
            Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null;
            Rig.Focus = yachtCar.transform.position + Vector3.up * YachtDeck(y); Rig.Yaw = 300; Rig.Pitch = 24; Rig.Distance = 10 + y.Len * y.Scale * 0.7f;
            Toast("The party's on! " + y.Guests + " guests aboard the " + y.Name + ".");
            Sfx("jingle_skill", 0.5f);
            yield return new WaitForSeconds(2.5f);
            // One call to make the night.
            bool picked = false; float vibe = 0;
            var items = new List<RadialDial.Item>
            {
                new RadialDial.Item { Label = "Pop champagne", Icon = "bottle-with-popping-cork", Sub = "A spray of bubbles off the bow", Pick = () => { vibe = 0.3f; picked = true; Burst(Rig.Focus + Vector3.up * 2, Hud.Gold); } },
                new RadialDial.Item { Label = "Turn it up", Icon = "headphone", Sub = "The whole Harbor hears it", Pick = () => { vibe = 0.25f; picked = true; } },
                new RadialDial.Item { Label = "Hot tub", Icon = "hot-springs", Sub = "Everyone into the water up top", Pick = () => { vibe = 0.35f; picked = true; } },
                new RadialDial.Item { Label = "Sunset toast", Icon = "wine-glass", Sub = "A toast to the best night of the year", Pick = () => { vibe = 0.2f + SkillLevel(Skill.Charisma) * 0.02f; picked = true; } },
            };
            Hud.OpenDial("The party", items, new RadialDial.Options { Icon = "party-popper", MustPick = true, Text = "Guests are aboard and the lights are on. What happens next?" });
            float waited = 0;
            while (!picked) { if (OnlyShots == "harbor2" && (waited += Time.unscaledDeltaTime) > 2.6f) { Hud.Dial?.Close(); items[0].Pick(); } yield return null; }
            Save.needs[(int)Need.Fun] = Mathf.Min(100, Save.needs[(int)Need.Fun] + 40 + vibe * 50);
            Save.needs[(int)Need.Social] = Mathf.Min(100, Save.needs[(int)Need.Social] + 50);
            GainXp(Skill.Charisma, 80);
            if (Save.glimOn) { int gain = Mathf.RoundToInt((60 + y.Guests * 8) * (1 + vibe)); Save.glimFollowers += gain; Toast("Your guests posted the party: +" + gain.ToString("N0") + " followers on Glimmer."); }
            else Toast("Best night on the Harbor all summer.");
            yield return new WaitForSeconds(OnlyShots == "harbor2" ? 3f : 40f);
            EndParty();
        }

        void BuildParty(YachtSpec y)
        {
            EndPartyProps();
            partyRoot = new GameObject("Yacht party").transform;
            partyRoot.SetParent(yachtCar.Body, false);
            float deck = YachtDeck(y), half = y.Len * y.Scale / 2, beam = YachtBeam(y);
            // Strings of lights from the bow to the stern over the deck.
            var bulbs = Shapes.Glow(Shapes.Hex("#FFE2A0"));
            for (int i = 0; i < 24; i++)
            {
                float t = i / 23f, z = Mathf.Lerp(-half * 0.9f, half * 0.8f, t);
                float yy = (y.Kind == 1 ? 5.9f : 3.4f) + Mathf.Sin(t * Mathf.PI) * 0.5f;
                Shapes.Ball(partyRoot, new Vector3(0, yy, z), 0.06f * y.Scale + 0.04f, bulbs, "Bulb");
            }
            var music = Shapes.RoundedBox(partyRoot, new Vector3(beam * (y.Kind == 0 ? 0.3f : 0.6f), deck + 0.4f, -half * 0.8f), new Vector3(0.5f, 0.8f, 0.4f), Shapes.Mat(Shapes.Hex("#1E2024"), 0.4f), "Speaker", false, 0.05f);
            // Guests on the aft deck and the foredeck.
            int n = Mathf.Min(y.Guests, 14);
            for (int i = 0; i < n; i++)
            {
                bool aft = i % 3 != 2;
                float z = aft ? Mathf.Lerp(-half * 0.85f, -half * 0.55f, (i % 4) / 3f) : Mathf.Lerp(half * 0.48f, half * 0.68f, (i % 3) / 2f);
                float x = ((i % 2) * 2 - 1) * beam * (0.12f + (i % 3) * 0.12f);
                var a = Avatar.Spawn(partyRoot, Avatar.Bodies[(i * 7 + 3) % Avatar.Bodies.Length].model, i % 6, (i * 3) % 8, (i * 5 + 2) % 12, (i * 7) % 8, "Guest");
                a.transform.localPosition = new Vector3(x, aft ? deck : y.Kind == 1 ? 1.95f : 0.98f, z);
                a.transform.localRotation = Quaternion.Euler(0, i * 67, 0);
                a.Play("idle", false, true);
            }
            Reach.Sort(partyRoot);
        }

        void EndParty()
        {
            partyOn = false;
            EndPartyProps();
            Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Snap();
        }

        void EndPartyProps()
        {
            if (partyRoot != null) Destroy(partyRoot.gameObject);
            partyRoot = null;
        }

        // ---------- Fishing charters ----------

        string CharterBlocked(LifeSave s)
        {
            if (!s.sportOwned) return "Buy a sportfisher at Bayside Yachts ($95,000)";
            if (charterStage != 0) return "A charter is already out";
            if (InCar) return "Get out of your car first";
            float h = s.minute / 60f;
            if (h < 6 || h >= 18) return "Charters leave between 6 AM and 6 PM";
            return PalmBlocked();
        }

        void StartCharter()
        {
            if (sportCar == null || charterStage != 0) return;
            ClearClients();
            int n = 2 + (Save.day + Save.charterTrips) % 3;
            float deck = YachtDeck(Sportfisher), half = Sportfisher.Len * Sportfisher.Scale / 2, beam = YachtBeam(Sportfisher);
            for (int i = 0; i < n; i++)
            {
                var a = Avatar.Spawn(sportCar.Body, Avatar.Bodies[(i * 5 + Save.day) % Avatar.Bodies.Length].model, (i + 2) % 6, (i * 3 + 1) % 8, (i * 7 + Save.day) % 12, (i * 3) % 8, "Charter client");
                a.transform.localPosition = new Vector3(((i % 2) * 2 - 1) * beam * 0.45f, deck, -half * 0.55f + (i / 2) * 1.0f);
                a.transform.localRotation = Quaternion.Euler(0, i % 2 == 0 ? 90 : 270, 0);
                a.Play("idle", false, true);
                charterClients.Add(a);
            }
            charterStage = 1; charterFishCount = 0; charterKg = 0; charterAsked = false;
            StartBoat(sportIndex);
            SetWaypoint(FishingGrounds, "The fishing grounds");
            Toast(n + " clients aboard, $" + (n * 220) + " for the trip. Run out to the fishing grounds (the marker offshore), slow down and drop the lines.");
        }

        void ClearClients()
        {
            foreach (var a in charterClients) if (a != null) Destroy(a.gameObject);
            charterClients.Clear();
        }

        void Harbor2Tick()
        {
            if (charterStage == 1 && boating && InCar && MyCar == sportCar && sportCar != null)
            {
                var d = sportCar.transform.position - FishingGrounds; d.y = 0;
                if (d.magnitude < 35 && !charterAsked)
                {
                    charterAsked = true;
                    Notify("charterfish" + Save.day + Save.charterTrips, "Reel Deal", "You're over the fishing grounds. Cut the engine and drop the lines?", "Drop lines", () => StartCoroutine(CharterFish()), 12, () => charterStage == 1, () => charterAsked = false);
                }
                else if (d.magnitude > 60) charterAsked = false;
            }
        }

        IEnumerator CharterFish()
        {
            if (charterStage != 1 || sportCar == null) yield break;
            charterStage = 2;
            sportCar.Stop();
            sportCar.Running = false;
            Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null;
            Rig.Focus = sportCar.transform.position + Vector3.up * 1.5f; Rig.Yaw = sportCar.transform.eulerAngles.y + 120; Rig.Pitch = 20; Rig.Distance = 13;
            int rounds = Mathf.Max(2, charterClients.Count);
            for (int r = 0; r < rounds; r++)
            {
                Hud.Say(r == 0 ? "Fish on!" : "Another one!", Hud.Coral, 1.4f);
                Sfx("impactSoft_medium_000", 0.6f); Buzz();
                float hook = 0;
                yield return MiniMeter("Set the hook!", "Tap in the green", 3.4f, 0.3f, p => hook = MeterScore(p, 0.3f));
                if (OnlyShots == "harbor2") hook = 1;
                if (hook < 0.35f) { Toast("It spat the hook. The client groans."); continue; }
                // Offshore fish run bigger than the pier's.
                int pick = Mathf.Clamp(3 + UnityEngine.Random.Range(0, 4), 0, Fish.Length - 1);
                var f = Fish[pick];
                float kg = Mathf.Round(UnityEngine.Random.Range(f.kgMin, f.kgMax) * 10) / 10f;
                float reel = 1;
                if (OnlyShots != "harbor2") yield return MiniMash("Reel it in! " + f.name, "Tap fast", 4.5f, Mathf.Clamp(Mathf.RoundToInt(12 + kg * 0.5f), 12, 44), p => reel = p);
                if (reel < 0.6f) { Toast("The line snapped on a big " + f.name.ToLower() + "!"); continue; }
                charterFishCount++; charterKg += Mathf.RoundToInt(kg);
                Save.fishCooler += Mathf.RoundToInt(kg * f.perKg * 0.5f);
                Burst(sportCar.transform.position + Vector3.up * 2.5f, Hud.Gold);
                Sfx("jingle_skill", 0.4f);
                Toast("A " + kg.ToString("0.#") + " kg " + f.name.ToLower() + "! The clients are thrilled.");
                yield return new WaitForSeconds(1.2f);
            }
            sportCar.Running = true;
            charterStage = 3;
            SetWaypoint(Town.MarinaDesk + new Vector3(0, 0, -6), "Palm Shores Marina");
            Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null;
            Toast(charterFishCount + " fish, " + charterKg + " kg in the box. Bring them home to the marina dock.");
            Save.charterTrips++;
            Save.Write();
        }

        /// From EndBoat: a charter comes home (or gives up).
        void CharterLanded(Car c)
        {
            if (c == null || c != sportCar || charterStage == 0) return;
            int n = charterClients.Count;
            if (charterStage == 3)
            {
                int pay = n * 220 + charterKg * 6 + (charterFishCount >= n ? n * 60 : 0);
                Save.charterFish += charterFishCount;
                Save.charterEarned += pay;
                HustleEarn(pay);
                GainXp(Skill.Charisma, 60);
                Toast("Charter done: $" + pay.ToString("N0") + " with tips. Your catch is in the cooler; Harbor Fish Co. pays the most for it.");
            }
            else Toast("The clients wanted their money back. Charters only pay once you've fished and brought them home.", true);
            charterStage = 0;
            ClearClients();
            ClearWaypoint(false, true);
        }

        // ---------- The Harbor's rooms ----------

        void DressHarborRoom(Workplace r, BizDef d)
        {
            if (d.Id == "yachts")
            {
                foreach (var id in new[] { "yachts", "models" })
                    if (r.St.TryGetValue(id, out var st)) st.Add(new Act { Name = id == "yachts" ? "Buy a yacht" : "Look at the models", Minutes = 0, Line = "What are you running these days?", OnDone = l => l.OpenYachtDial() });
            }
            if (d.Id == "harborfish")
            {
                if (r.St.TryGetValue("sell", out var sell)) sell.Add(new Act { Name = "Sell your catch (they pay 30% more)", Minutes = 2, Anim = "pickup", Loop = false, Blocked = s => s.fishCooler <= 0 ? "Your cooler is empty: fish off the pier or run a charter" : null, OnDone = l => { int v = Mathf.RoundToInt(l.Save.fishCooler * 1.3f); l.Save.fishCooler = 0; l.Earn(v, "for your catch at Harbor Fish Co."); } });
                if (r.St.TryGetValue("buy", out var buy))
                {
                    buy.Add(new Act { Name = "Fish and chips · $14", Minutes = 25, Cost = 14, Main = Need.Hunger, Gain = 140, Prop = "plate", Line = "Fish and chips, extra tartar." });
                    buy.Add(new Act { Name = "Lobster roll · $28", Minutes = 20, Cost = 28, Main = Need.Hunger, Gain = 160, Also = new[] { (Need.Fun, 20f) }, Prop = "plate", Line = "One lobster roll, please." });
                    buy.Add(new Act { Name = "Clam chowder · $9", Minutes = 15, Cost = 9, Main = Need.Hunger, Gain = 110, Prop = "mug" });
                }
            }
            if (d.Id == "reeldeal" && r.St.TryGetValue("charter", out var desk))
            {
                desk.Add(new Act { Name = "Run a fishing charter", Minutes = 0, Line = "Who's ready to catch a big one?", Blocked = s => CharterBlocked(s), OnDone = l => { l.LeaveBiz(); l.StartCharter(); } });
                desk.Add(new Act { Name = "Buy a sportfisher · $95,000", Minutes = 0, Blocked = s => s.sportOwned ? "You have one" : !CanBuy(s, Sportfisher.Price) ? ShortBy(s, Sportfisher.Price) : null, OnDone = l => l.BuySport() });
                desk.Add(new Act { Name = "Ask about the fishing", Minutes = 2, Line = "What's biting?", OnDone = l => l.Toast("\"Yellowtail and white seabass on the grounds south of the Harbor, and the odd giant sea bass. Two to four clients a trip, $220 each, and they tip on the big ones.\"") });
            }
        }

        void Harbor2NewDay()
        {
            if (Save.yachtRentOut && Save.yachtSlip >= 0 && Save.yachtSlip < Yachts.Length)
            {
                var y = Yachts[Save.yachtSlip];
                if (UnityEngine.Random.value < 0.75f)
                {
                    int rent = Mathf.RoundToInt(y.Rent * UnityEngine.Random.Range(0.85f, 1.15f) / 10f) * 10;
                    Save.yachtRentEarned += rent;
                    HustleEarn(rent);
                    Notify("yachtrent" + Save.day, "Bayside Yachts", "A party group rented the " + y.Name + " last night: $" + rent.ToString("N0") + " to you.", "Nice", () => { }, 5);
                }
            }
        }

        // ---------- The Hustles page ----------

        const int HarborPage = 12;

        void HarborCards(RectTransform body)
        {
            string a = Save.yachtsOwned.Count == 0
                ? "Bayside Yachts in the Harbor's old Marina Office sells cruisers from $185,000 up to a $2.4M superyacht. Live aboard, throw parties, rent her out."
                : (Save.yachtSlip >= 0 ? Yachts[Save.yachtSlip].Name + " in your slip." : "") + "\n" + Save.yachtParties + " parties  ·  " + Save.yachtNights + " nights aboard" + (Save.yachtRentOut ? "\nListed for parties: earned $" + Save.yachtRentEarned.ToString("N0") + "." : "");
            var aButtons = new List<(string, bool, Action)>
            {
                (Save.yachtsOwned.Count == 0 ? "Go to Bayside Yachts" : "Go to my yacht", true, () => { Hud.CloseModal(); if (Save.yachtsOwned.Count > 0 && yachtIndex >= 0) SetWaypoint(craftHome[yachtIndex].stand, "Your yacht"); else { var s = Town.Site("yachts"); if (s != null) SetWaypoint(s.Stand, "Bayside Yachts"); } }),
            };
            HustleCard(body, 0, "Yachts", "ship", "#1F3A5F", a, aButtons);

            string b = !Save.sportOwned ? "Buy a sportfisher ($95,000) and take 2 to 4 clients out to the fishing grounds. $220 each, plus tips on the big ones." : Save.charterTrips + " charters  ·  " + Save.charterFish + " fish\nEarned $" + Save.charterEarned.ToString("N0") + ".";
            var bButtons = new List<(string, bool, Action)>
            {
                ("Go to Reel Deal Charters", true, () => { Hud.CloseModal(); var s = Town.Site("reeldeal"); if (s != null) SetWaypoint(s.Stand, "Reel Deal Charters"); }),
            };
            HustleCard(body, 1, "Fishing charters", "fishing-pole", "#2F4A5F", b, bButtons);

            string c = "Harbor Fish Co. buys your catch for 30% more than the pier and fries the best fish and chips in Palm Shores. You can buy it, Reel Deal and Bayside Yachts in For Sale on your phone. All clean money." + (Save.fishCooler > 0 ? "\nIn your cooler: $" + Save.fishCooler + "." : "");
            var cButtons = new List<(string, bool, Action)>
            {
                ("Go to Harbor Fish Co.", true, () => { Hud.CloseModal(); var s = Town.Site("harborfish"); if (s != null) SetWaypoint(s.Stand, "Harbor Fish Co."); }),
            };
            HustleCard(body, 2, "Seafood shack", "fork-and-knife-with-plate", "#B8564A", c, cButtons);
        }
    }
}

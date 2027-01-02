using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// One of the homes you can own, anywhere on the map or abroad.
    public class HomePlace
    {
        public string Key, Name, Kind;      // Kind: maple, villa, cottage, beach, cabin, italy, sweden, euro (EuroHome), west, tower
        public int K;                       // its number within its kind
        public string Land = "";            // the country it's in, "" for home
        public bool Residence => Kind == "beach" && K != 5 || Kind == "cabin" || Kind == "italy" || Kind == "sweden" || Kind == "euro" || Kind == "west";
        public bool Manor => Kind == "beach" && K == 5;
    }

    /// Every home you own does what the first one does. Each can have its own garage with a car
    /// elevator, a way down to your one shared vault, a bookcase that opens on the hideout, and a stop
    /// on the tunnel line. This file knows the homes, what's built at each, and which one you're under:
    /// whichever home you go down from is the one the stairs bring you back up to.
    public partial class Life
    {
        public const int UpGarage = 1, UpVault = 2, UpBook = 4, UpTunnel = 8;
        public const int HomeGaragePrice = 8000, HomeLinkPrice = 15000, HomeBookPrice = 5000, HomeStopPrice = 6000, TunnelLinePrice = 30000;

        List<HomePlace> homes;
        public List<HomePlace> Homes
        {
            get
            {
                if (homes != null) return homes;
                homes = new List<HomePlace>
                {
                    new HomePlace { Key = "maple", Name = "Maple Lane", Kind = "maple" },
                    new HomePlace { Key = "villa", Name = "Willow Circle villa", Kind = "villa" },
                    new HomePlace { Key = "cottage", Name = "Cedar Cottage", Kind = "cottage" },
                    new HomePlace { Key = "tower", Name = "The Vantage penthouse", Kind = "tower" },
                };
                for (int i = 0; i < BeachHomeNames.Length; i++) homes.Add(new HomePlace { Key = "beach" + i, Name = BeachHomeNames[i], Kind = "beach", K = i });
                for (int i = 0; i < CabinNames.Length; i++) homes.Add(new HomePlace { Key = "cabin" + i, Name = CabinNames[i], Kind = "cabin", K = i });
                for (int i = 0; i < Aurelia.HomeNames.Length; i++) homes.Add(new HomePlace { Key = "italy" + i, Name = Aurelia.HomeNames[i], Kind = "italy", K = i, Land = Aurelia.HomeLand(i) });
                for (int i = 0; i < Norrhamn.HomeNames.Length; i++) homes.Add(new HomePlace { Key = "sweden" + i, Name = Norrhamn.HomeNames[i], Kind = "sweden", K = i, Land = Norrhamn.HomeLand(i) });
                foreach (var e in EuroHome.All) homes.Add(new HomePlace { Key = e.Key, Name = e.Name, Kind = "euro", K = EuroHome.All.IndexOf(e), Land = e.Land });
                homes.Add(new HomePlace { Key = "west0", Name = "Point Dume cliff house", Kind = "west", Land = "west" });
                foreach (var w in WestEstate.Homes) homes.Add(new HomePlace { Key = w.Key, Name = w.Name, Kind = "west", K = w.K, Land = "west" });
                for (int i = 0; i < HomeLots.Count; i++) homes.Add(new HomePlace { Key = BuiltKey(i), Name = "Your own home", Kind = "built", K = i });
                return homes;
            }
        }
        /// What its front door is called among its city's doors.
        static string DoorKey(HomePlace h) => h.Kind == "euro" ? h.Key : "home" + h.K;
        public HomePlace HomeOf(string key) => Homes.Find(h => h.Key == key);

        /// 0 not yours, 1 yours, 2 yours but rented out.
        public int OwnsHome(HomePlace h)
        {
            switch (h.Kind)
            {
                case "maple": return 1;
                case "villa": return Save.villa > 0 ? 1 : 0;
                case "cottage": return OwnsCottage ? 1 : 0;
                case "tower": return R != null && R.apts ? 1 : 0;
                case "beach": return Save.beachHomes[h.K];
                case "cabin": return Save.pineCabins[h.K];
                case "italy": return Save.italyHomes[h.K];
                case "sweden": return Save.swedenHomes[h.K];
                case "euro": return FarHome(h.Key);
                case "west": return Save.westHomes[h.K];
                case "built": return BuiltStands(h) ? 1 : 0;
            }
            return 0;
        }

        /// Is this home in the country you're in right now?
        public bool HomeHere(HomePlace h) => h.Land == (Abroad.Here != null ? Abroad.Here.Id : "");

        /// The front door: where you stand and the way you face it. False while its country isn't built.
        public bool HomeDoor(HomePlace h, out Vector3 stand, out float face)
        {
            stand = Vector3.zero; face = 180;
            Aurelia.DoorSpot d;
            switch (h.Kind)
            {
                case "maple": stand = Home.GaragePanelStand; face = 270; return true;
                case "villa": stand = VillaStand; return true;
                case "cottage": stand = Town.CottageStand; face = 0; return true;
                case "tower": var t = Town.HighRises[1]; if (t == null) return false; stand = t.Stand; face = 0; return true;
                case "beach": stand = Town.BeachHomeStand(h.K); return true;
                case "cabin": if (h.K >= Town.CabinStands.Count) return false; stand = Town.CabinStands[h.K]; face = Town.CabinFaces[h.K]; return true;
                case "italy": case "sweden": case "euro": if (!DoorsOf(h.Land).TryGetValue(DoorKey(h), out d) || !d.Ok) return false; stand = d.Stand; face = d.Face; return true;
                case "west": var wh = WestEstate.Home(h.K); stand = wh?.Stand ?? CliffDoor; face = wh?.Face ?? 270; return true;
                case "built": return BuiltDoor(HomeLots[h.K], out stand, out face);
            }
            return false;
        }

        // ---------- What's built at each home ----------

        public bool HasUp(HomePlace h, int bit)
        {
            if (h.Kind == "maple") return bit == UpGarage ? Save.garage >= 1 : bit == UpVault ? Save.garage >= 2 : bit == UpBook ? Save.gunRoom : Save.tunnelLine;
            if (h.Kind == "built" && bit == UpGarage) return Basement.For(h.Key) != null;
            if (bit == UpVault && h.Land != "") return true;       // homes abroad come with a hidden stair
            var u = Save.homeUps.Find(x => x.key == h.Key);
            return u != null && (u.bits & bit) != 0;
        }

        void GiveUp(HomePlace h, int bit)
        {
            var u = Save.homeUps.Find(x => x.key == h.Key);
            if (u == null) Save.homeUps.Add(u = new HomeUps { key = h.Key });
            u.bits |= bit;
        }

        /// What it costs, and why it can't be built yet (null = it can).
        public int UpPrice(HomePlace h, int bit)
        {
            if (h.Kind == "maple") return bit == UpGarage ? GaragePrice[1] : bit == UpVault ? GaragePrice[2] : bit == UpBook ? SecretRoomPrice : TunnelLinePrice;
            if (bit == UpVault) return Save.garage < 2 ? GaragePrice[2] : HomeLinkPrice;
            if (bit == UpBook) return Save.gunRoom ? HomeBookPrice : SecretRoomPrice + HomeBookPrice;
            if (bit == UpTunnel) return Save.tunnelLine ? HomeStopPrice : TunnelLinePrice + HomeStopPrice;
            return HomeGaragePrice;
        }

        public string UpBlocked(HomePlace h, int bit)
        {
            int own = OwnsHome(h);
            if (own == 0) return "You don't own it";
            if (own == 2) return "It's rented out";
            if (h.Kind == "built")
            {
                if (bit == UpGarage) return "Dig it on the building screen"; if (bit == UpBook) return "Comes with the furniture";
                if (bit == UpVault) return BuiltLiftAt(h) || HasUp(h, UpGarage) ? null : "Put in an elevator first";
            }
            if (bit == UpVault && h.Land == "" && !HasUp(h, UpGarage)) return "Garage first";
            if ((bit == UpBook || bit == UpTunnel) && !HasUp(h, UpVault)) return "Vault first";
            if (bit == UpGarage && h.Kind != "maple" && HomeHere(h) && GarageSite(h) == null) return "No room for it here";
            return null;
        }

        /// Buys one upgrade for one home. The first vault, hideout and tunnel line you build anywhere are the
        /// ones every home shares.
        public bool BuyUp(HomePlace h, int bit)
        {
            if (HasUp(h, bit)) return false;
            string no = UpBlocked(h, bit); int price = UpPrice(h, bit);
            if (no != null) { Toast(no + ".", true); return false; }
            if (!CanBuy(Save, price)) { Toast(ShortBy(Save, price), true); return false; }
            Spend(price, "Oakline Builders");
            if (h.Kind == "maple")
            {
                if (bit == UpGarage) { Save.garage = 1; ApplyGarage(); }
                if (bit == UpVault) { Save.garage = 2; ApplyGarage(); }
                if (bit == UpBook) { Save.gunRoom = true; ApplyGunRoom(); VaultWithHideout(); ApplyTunnel(); }
                if (bit == UpTunnel) Save.tunnelLine = true;
            }
            else
            {
                if (bit == UpVault && Save.garage < 2) { Save.garage = 2; ApplyGarage(); }
                if (bit == UpBook && !Save.gunRoom) { Save.gunRoom = true; ApplyGunRoom(); VaultWithHideout(); ApplyTunnel(); }
                if (bit == UpTunnel) Save.tunnelLine = true;
                GiveUp(h, bit);
                if (bit == UpGarage) homeGaragesDirty = true;
            }
            UndergroundChanged();
            Sfx("jingle_skill", 0.7f);
            Toast(bit == UpGarage ? "Your garage at " + h.Name + " is built."
                : bit == UpVault && h.Kind == "built" ? "Your elevator goes all the way down to the vault now."
                : bit == UpVault ? h.Name + " is connected: stairs in the house and a car elevator in the garage, both down to your vault."
                : bit == UpBook ? "Pull the red book on the bookcase at " + h.Name + " to reach the hideout."
                : "The tunnel line stops at " + h.Name + " now. The station door is in the vault.");
            Save.Write();
            return true;
        }

        // ---------- Which home you're under ----------

        public HomePlace Under => HomeOf(Save.underHome) ?? Homes[0];
        bool Below => ShopIn != null && (ShopIn == Vault || ShopIn == SecretRoom || ShopIn == warehouse || ShopIn == station);

        void HomesTick()
        {
            // Outside again, by whatever way: the next trip down starts from wherever you go in.
            if (ShopIn == null && !AtWork && Save.underHome != "" && !liftBusy && !inRide && !garageRide && !(curtain != null && curtain.gameObject.activeSelf)) Save.underHome = "";
            HomeRoomTick(); SkyRoomTick();
            UndergroundTick(); StrongTick();
            HomeGaragesTick(); FrontGaragesTick();
            TunnelTick();
        }

        string DownBlocked(HomePlace h)
        {
            if (OwnsHome(h) == 0) return "You don't own it";
            if (OwnsHome(h) == 2) return "It's rented out";
            if (!HasUp(h, UpVault)) return "Connect it to your vault in Home upgrades";
            if (Save.wanted > 0) return "Not with the police watching";
            return liftBusy ? "The elevator is moving" : null;
        }
        string BookBlocked(HomePlace h) => OwnsHome(h) != 1 ? "Not yours to use" : !Save.gunRoom || !HasUp(h, UpBook) ? "It's just a bookcase. Home upgrades can change that" : null;

        /// Down the stairs of this home into the vault.
        void DownFrom(HomePlace h)
        {
            if (InCar || h == null) return;
            bool mochi = Mochi.Indoors || (Mochi.transform.position - You.transform.position).magnitude < 14;
            if (InTower) LeaveTower();
            Save.underHome = h.Kind == "maple" ? "" : h.Key;
            EnterVault(false);
            if (mochi) { Mochi.GoInside(Vault.Grid, Vault.Entry + new Vector3(0.6f, 0, -0.8f)); MochiAway = false; }
            if (h.Kind != "maple" && Save.First("vaultfrom")) Toast("The same vault as every home you own, the same stash. The stairs bring you back up to " + h.Name + ".");
        }

        /// Behind this home's bookcase and down to the hideout.
        void BookFrom(HomePlace h)
        {
            if (InTower) LeaveTower();
            Save.underHome = h.Kind == "maple" ? "" : h.Key;
            ShopIn = SecretRoom;
            You.ResetAll();
            You.Grid = SecretRoom.Grid;
            You.Place(SecretRoom.Entry, 180);
            MochiAway = true;
            RefreshGunWall();
            RefreshSafeLook();
            ShopCamera();
            Rig.Focus = SecretRoom.Center; Rig.Pitch = 46; Rig.Distance = 17; Rig.Snap();
            Rig.FollowTarget = You.transform;
        }

        /// Up the stairs (or out from behind the bookcase) into the home you're under.
        void SurfaceHome(bool book)
        {
            var h = Under;
            bool mochi = Mochi.Indoors;
            if (h.Kind == "built") { SurfaceBuilt(h); return; }
            if (h.Kind == "maple") { ExitVault(book && Home.Bookcase != null ? Home.Bookcase.Stand : Home.GaragePanelStand); return; }
            if (!HomeHere(h) || !HomeDoor(h, out var stand, out float face)) { Save.underHome = ""; ExitVault(Home.GaragePanelStand); return; }
            if (h.Manor)
            {
                Save.underHome = ""; ExitVault(ManorStairs);
                return;
            }
            if (h.Kind == "villa") EnterVilla(false);
            else if (h.Kind == "cottage") EnterCottage(false);
            else if (h.Kind == "tower") EnterTower(1, 24);
            else EnterResidence(h);
            Save.underHome = "";
            var spot = ShopIn.Things.Find(t => t.Id == (book ? "hidebook" : "basement"));
            if (spot == null) return;
            var from = spot.Stand; if (h.Kind == "tower" && !book) from += Quaternion.Euler(0, spot.Face + 180, 0) * Vector3.forward * 1.8f;      // clear of the wall behind
            You.Place(from, spot.Face + 180);
            if (mochi && h.Kind != "tower") { Mochi.GoInside(ShopIn.Grid, spot.Stand + new Vector3(0.4f, 0, -0.9f)); MochiAway = false; }
            Rig.EnterRoom(spot.Face + 180);
        }

        // ---------- The stairs door and the bookcase inside a home ----------

        /// Adds this home's own stairs and bookcase to a room, and everything Maple Lane's furniture can do.
        void WireHome(Workplace room, HomePlace h)
        {
            if (room.Things.Exists(t => t.Id == "basement")) return;
            room.HomeStairs(h.Kind);
            var stairs = room.Things.Find(t => t.Id == "basement");
            var garage = room.Elevator != null ? Basement.For(h.Key) : null;
            if (garage != null) stairs.Add(new Act { Name = "Take the elevator", Minutes = 0, Door = true, Dial = true, Blocked = s => garageRide ? "Already moving" : null, OnDone = l => l.OpenHomePad(garage, h, HomeStop.Home) });
            stairs.Add(new Act { Name = "Go down to the vault", Minutes = 0, Door = garage == null, Blocked = s => DownBlocked(h), OnDone = l => l.DownFrom(h) });
            stairs.Add(new Act { Name = "Ride the tunnel", Minutes = 0, Blocked = s => DownBlocked(h) ?? (HasUp(h, UpTunnel) ? null : "Add a tunnel stop here in Home upgrades"), OnDone = l => { l.DownFrom(h); l.CrossIntoStation(); } });
            stairs.Add(new Act { Name = "Home upgrades", Minutes = 0, OnDone = l => l.OpenHomeUps(h) });
            var book = room.Things.Find(t => t.Id == "hidebook");
            if (book != null) book.Add(new Act { Name = "Pull the red book", Minutes = 1, Line = "Let's see...", Blocked = s => BookBlocked(h), OnDone = l => l.StartCoroutine(l.SlideBook(book, h)) });
            var bowl = room.Things.Find(t => t.Id == "bowl"); if (bowl != null) BowlHere(bowl);
            SameAsMaple(room.Things);
        }

        /// Mochi's bowl away from Maple Lane: he comes and eats here.
        void BowlHere(Thing bowl)
        {
            var at = bowl.transform.position;
            bowl.Add(new Act { Name = "Fill Mochi's bowl", Minutes = 5, Cost = 3, Anim = "pickup", Loop = false, Line = "Dinner time, Mochi!", Blocked = s => MochiAway || (Mochi.transform.position - at).magnitude > 30 ? "Mochi isn't here" : null, OnDone = l => { l.Save.dogFood = 100; l.Mochi.EatFromBowl(new Vector3(at.x, 0, at.z)); } });
        }

        System.Collections.IEnumerator SlideBook(Thing book, HomePlace h)
        {
            var t = book.transform; Vector3 at = t.position;
            Sfx("ui_open_002", 0.5f);
            for (float k = 0; k < 1; k += Time.unscaledDeltaTime / 0.8f) { t.position = at + t.right * Mathf.SmoothStep(0, h.Kind == "tower" ? -1.3f : 1.3f, k); yield return null; }
            BookFrom(h);
            t.position = at;
        }

        /// Which piece here stands in for which piece at Maple Lane.
        static readonly (string here, string maple)[] SameUse =
        {
            ("sofa", "sofa"), ("ptv", "sofa"), ("tv", "tv"), ("ptv", "tv"), ("armchair", "armchair"), ("nook", "armchair"), ("hidebook", "bookcase"), ("radio", "radio"), ("records", "radio"),
            ("fridge", "fridge"), ("pkitchen", "fridge"), ("stove", "stove"), ("pkitchen", "stove"), ("sink", "ksink"), ("pkitchen", "ksink"), ("coffee", "coffee"), ("pkitchen", "coffee"),
            ("table", "table"), ("pkitchen", "table"), ("bed", "bed"), ("pbed", "bed"), ("dresser", "dresser"), ("vanity", "dresser"), ("pbed", "dresser"), ("toilet", "toilet"), ("shower", "shower"), ("tub", "shower"),
            ("pbath", "toilet"), ("pbath", "shower"), ("pbath", "bsink"), ("bsink", "bsink"), ("desk", "computer"), ("journal", "computer"), ("pdesk", "computer"), ("computer", "computer"),
            ("manorsofa", "sofa"), ("manorsofa", "tv"), ("manorkitchen", "fridge"), ("manorkitchen", "stove"), ("manorkitchen", "ksink"), ("manorkitchen", "coffee"), ("manorkitchen", "table"), ("manorbed", "bed"), ("manordresser", "dresser"), ("manorshower", "shower"), ("manorshower", "bsink"), ("manortoilet", "toilet"), ("manorterrace", "mat"),
            ("mail", "mailbox"), ("garagebench", "garagebench"),
            ("gym", "mat"), ("yoga", "mat"), ("mat", "mat"), ("terrace", "mat"),
        };

        /// Everything the furniture at Maple Lane can do, this home's can too. Acts that hand over to another
        /// piece (cook, then eat) are pointed at the piece that's here.
        void SameAsMaple(List<Thing> room)
        {
            string Here(string maple)
            {
                foreach (var (here, m) in SameUse) if (m == maple && room.Exists(t => t.Id == here)) return here;
                return null;
            }
            var done = new HashSet<string>();
            foreach (var (here, maple) in SameUse)
            {
                var a = room.Find(t => t.Id == here); var b = Home.Things.Find(t => t.Id == maple);
                if (a == null || b == null || !done.Add(maple)) continue;
                foreach (var act in b.Acts)
                {
                    if (act.Name == "Pull the red book" || a.Get(act.Name) != null) continue;
                    if (act.Name == SmokeIt) { if (cottageRoom != null && room == cottageRoom.Things) continue; BongBeside(a); }
                    var c = (Act)act.Copy();
                    if (c.ThenThing != null)
                    {
                        c.ThenThing = Here(c.ThenThing);
                        if (c.ThenThing == null) c.ThenAct = null;
                    }
                    a.Add(c);
                }
            }
        }

        /// The room's own desk while you're in it, so gigs and orders are done here instead of sending you home.
        Thing DeskHere()
        {
            if (ShopIn == null) return manorDesk != null && !InCar && !AtWork && Manor.Indoors(You.transform.position) && Save.beachHomes[ManorHome] == 1 ? manorDesk : null;
            foreach (var id in new[] { "computer", "desk", "journal", "pdesk" }) { var t = ShopIn.Things.Find(x => x.Id == id); if (t != null && t.Get("Do a freelance gig") != null) return t; }
            return null;
        }
    }
}

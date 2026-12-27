using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Creator life. Glimmer is the phone's photo and video app: take real photos of yourself
    /// around the world (the game camera shoots them), film reels, go live from your desk, grow
    /// followers and take brand deals. Spark Lab on Main Street sells the gear (ring lights,
    /// cameras, softboxes, a green screen, a streaming PC, a cinema rig), and every piece you buy
    /// stands in your Creator studio at home and makes your posts better.
    public partial class Life
    {
        public class CreatorGear { public string Name, Maker, Sub; public int Price, Photo, Reel, Stream; public bool Studio; public Vector3 Size; }

        public static readonly CreatorGear[] Gears =
        {
            new CreatorGear { Name = "Ring light", Maker = "ringLight", Price = 120, Photo = 12, Reel = 4, Stream = 8, Size = new Vector3(0.62f, 1.7f, 0.5f), Sub = "Soft, even light on your face. Selfies glow." },
            new CreatorGear { Name = "Tripod", Maker = "tripod", Price = 90, Photo = 4, Reel = 14, Size = new Vector3(0.6f, 1.4f, 0.6f), Sub = "Hands-free shots. You need one to film reels." },
            new CreatorGear { Name = "Mirrorless camera", Maker = "photoCam", Price = 1400, Photo = 28, Reel = 12, Stream = 6, Size = new Vector3(0.6f, 1.45f, 0.6f), Sub = "Sharp photos with a soft background. A big step up from your phone." },
            new CreatorGear { Name = "Shotgun mic", Maker = "micStand", Price = 250, Reel = 10, Stream = 12, Size = new Vector3(0.3f, 1.5f, 0.3f), Sub = "Clean sound for reels and streams." },
            new CreatorGear { Name = "Paper backdrops", Maker = "backdrop", Price = 180, Photo = 14, Reel = 6, Studio = true, Size = new Vector3(2.6f, 2.6f, 1.1f), Sub = "Seamless color behind you for studio shots at home." },
            new CreatorGear { Name = "Green screen", Maker = "greenScreen", Price = 300, Reel = 8, Stream = 14, Studio = true, Size = new Vector3(2.0f, 2.4f, 0.7f), Sub = "Put any background behind you on streams and reels." },
            new CreatorGear { Name = "Streaming PC", Maker = "streamDesk", Price = 2800, Stream = 34, Reel = 6, Studio = true, Size = new Vector3(1.6f, 0.76f, 0.75f), Sub = "Two screens, a lit keyboard and a mic arm. Streams look and sound pro." },
            new CreatorGear { Name = "LED panels", Maker = "ledPanel", Price = 650, Photo = 8, Reel = 10, Stream = 10, Studio = true, Size = new Vector3(0.7f, 1.8f, 0.6f), Sub = "Bright, color-matched light for video." },
            new CreatorGear { Name = "Softbox kit", Maker = "softbox", Price = 220, Photo = 10, Reel = 6, Stream = 4, Studio = true, Size = new Vector3(0.7f, 1.9f, 0.7f), Sub = "Two big soft lights. Studio photos look like magazine shots." },
            new CreatorGear { Name = "Cinema camera", Maker = "cinemaCam", Price = 7500, Reel = 34, Photo = 10, Size = new Vector3(0.9f, 1.6f, 0.9f), Sub = "Movie-grade video. Reels that look like ads." },
        };

        public class Deal { public string Brand, Ask, Icon; public int Kind, Need, Pay; public Func<Life, bool> Fits; }

        /// Brand deals. Kind: 0 photo, 1 reel, 2 live. Need = followers before they'll call.
        static readonly Deal[] Deals =
        {
            new Deal { Brand = "Bean & Bloom", Ask = "Post a coffee photo at Bean & Bloom on Main Street. Do the coffee sip pose.", Icon = "hot-beverage", Kind = 0, Need = 250, Pay = 120, Fits = l => (l.You.transform.position - new Vector3(-34, 0, -60)).magnitude < 14 && l.shootPose == 4 },
            new Deal { Brand = "Fizzline soda", Ask = "A golden hour photo anywhere, sipping a Fizzline.", Icon = "cup-with-straw", Kind = 0, Need = 700, Pay = 260, Fits = l => l.GoldenHour && l.shootPose == 4 },
            new Deal { Brand = "Thread & Hem", Ask = "Show off a new outfit. Change clothes, then post a photo.", Icon = "t-shirt", Kind = 0, Need = 1500, Pay = 420, Fits = l => l.OutfitKey() != l.Save.glimFit },
            new Deal { Brand = "Spark Lab", Ask = "Film a reel in your Creator studio or inside Spark Lab.", Icon = "camera-with-flash", Kind = 1, Need = 3000, Pay = 850, Fits = l => l.InStudio || l.sparkIn },
            new Deal { Brand = "Tiki Tide", Ask = "A beach photo in Palm Shores.", Icon = "tropical-drink", Kind = 0, Need = 8000, Pay = 1800, Fits = l => l.PlaceNow().Contains("Palm") || l.PlaceNow().Contains("Beach") },
            new Deal { Brand = "Row Motors", Ask = "Film a reel standing next to your car.", Icon = "automobile", Kind = 1, Need = 15000, Pay = 3500, Fits = l => l.MyCar != null && (l.MyCar.transform.position - l.You.transform.position).magnitude < 7 },
            new Deal { Brand = "Glow Salon", Ask = "Go live for a get-ready-with-me stream with your ring light on.", Icon = "nail-polish", Kind = 2, Need = 30000, Pay = 6000, Fits = l => l.Save.glimGear.Contains(0) },
            new Deal { Brand = "Pinecrest Lodge", Ask = "A photo up in the mountains around Pinecrest.", Icon = "snow-capped-mountain", Kind = 0, Need = 60000, Pay = 9500, Fits = l => l.You.transform.position.x < Mtn.East - 6 },
            new Deal { Brand = "Club Nova", Ask = "A night photo inside Club Nova.", Icon = "mirror-ball", Kind = 0, Need = 120000, Pay = 15000, Fits = l => l.InClub },
            new Deal { Brand = "Bluewing Air", Ask = "Post a photo from abroad. Fly somewhere first.", Icon = "airplane", Kind = 0, Need = 250000, Pay = 26000, Fits = l => l.AwayAbroad() },
            new Deal { Brand = "Velvet Fragrance", Ask = "A golden hour reel. Anywhere beautiful.", Icon = "rose", Kind = 1, Need = 500000, Pay = 42000, Fits = l => l.GoldenHour },
        };

        static readonly Vector3 SparkDoor = new Vector3(31, 0, -68.45f), SparkStand = new Vector3(31, 0, -67.2f);
        Workplace sparkLab;
        bool sparkIn;
        Thing studioSet, studioDesk;
        readonly Dictionary<int, Texture2D> glimPics = new Dictionary<int, Texture2D>();
        string GlimDir => Path.Combine(Application.persistentDataPath, "glimmer");

        bool GoldenHour { get { float h = Save.minute / 60f; return (h >= 6.2f && h < 8) || (h >= 17.4f && h < 19.4f); } }
        bool InStudio => studioSet != null && (You.transform.position - studioSet.Stand).magnitude < 5;
        bool AwayAbroad() => !Town.World.Contains(new Vector2(You.transform.position.x, You.transform.position.z));
        string PlaceNow() => sparkIn ? "Spark Lab" : InStudio ? "Your studio" : AtHome ? "Home" : Town.District(You.transform.position);
        string OutfitKey() => Save.top + "-" + Save.bottom + "-" + Save.shoes + "-" + Save.hair;
        string Handle => "@" + (Save.glimHandle != "" ? Save.glimHandle : Save.name.ToLowerInvariant().Replace(" ", ""));
        int GearSum(Func<CreatorGear, int> f, bool studio) { int s = 0; foreach (int g in Save.glimGear) if (g >= 0 && g < Gears.Length && (!Gears[g].Studio || studio)) s += f(Gears[g]); return s; }


        void SetUpGlimmer()
        {
            Home.HasGear = i => Save.glimGear.Contains(i);
            SparkDoorway();
            var pc = Home.Things.Find(t => t.Id == "computer");
            pc?.Add(new Act { Name = "Go live on Glimmer", Minutes = 0, Line = "Hey everyone!", Blocked = s => !s.glimOn ? "Open the Glimmer app on your phone first" : null, OnDone = l => l.StartLive(pc, false) });
            HookStudio();
            if (Save.glimFit == "") Save.glimFit = OutfitKey();
        }

        /// The studio's things come and go with the room, so they're looked up again after a rebuild.
        void HookStudio()
        {
            studioSet = Home.Things.Find(t => t.Id != null && t.Id.EndsWith("-glimset"));
            studioDesk = Home.Things.Find(t => t.Id != null && t.Id.EndsWith("-glimdesk"));
            if (studioSet != null)
            {
                var set = studioSet;
                set.Add(new Act { Name = "Take photos here", Minutes = 0, Line = "Lights on.", OnDone = l => l.StartShoot(false) });
                set.Add(new Act { Name = "Film a reel here", Minutes = 0, Line = "And... action.", OnDone = l => l.StartShoot(true) });
            }
            if (studioDesk != null)
            {
                var desk = studioDesk;
                desk.Add(new Act { Name = "Go live on Glimmer", Minutes = 0, Line = "We're live!", OnDone = l => l.StartLive(desk, true) });
            }
        }

        // ---------- Spark Lab ----------

        void SparkDoorway()
        {
            var door = new GameObject("Spark Lab door");
            door.transform.SetParent(Town.transform, false);
            door.transform.position = SparkDoor;
            door.transform.rotation = Quaternion.Euler(0, 180, 0);
            var t = door.AddComponent<Thing>();
            t.Id = "sparklab"; t.Title = "Spark Lab";
            t.Stand = SparkStand; t.Face = 180;
            var box = door.AddComponent<BoxCollider>(); box.center = new Vector3(0, 1.3f, -0.3f); box.size = new Vector3(2.0f, 2.7f, 1.0f);
            t.Add(new Act { Name = "Go inside", Minutes = 1, Blocked = s => { float h = s.minute / 60f; return h < 9 || h >= 21 ? "Spark Lab is open 9 AM to 9 PM" : null; }, OnDone = l => l.EnterSpark() });
        }

        void EnterSpark()
        {
            if (sparkLab == null)
            {
                string keep = Workplace.NextBizRoom;
                Workplace.NextBizId = "sparklab"; Workplace.NextBizRoom = "sparklab"; Workplace.NextBizName = "Spark Lab"; Workplace.NextBizColor = "#C4761A";
                sparkLab = Workplace.Build(transform, "biz", new Vector3(4900, 0, 30));
                Workplace.NextBizRoom = keep;
                var w = sparkLab;
                w.Exit?.Add(new Act { Name = "Leave the shop", Minutes = 0, OnDone = l => l.LeaveSpark() });
                foreach (var id in new[] { "counter", "gearwall" })
                    if (w.St.TryGetValue(id, out var st)) st.Add(new Act { Name = id == "counter" ? "Buy creator gear" : "Look at the gear", Minutes = 0, Line = "Ooh.", OnDone = l => l.OpenGearShop() });
                if (w.St.TryGetValue("set", out var set))
                {
                    set.Add(new Act { Name = "Try the photo set", Minutes = 0, Line = "Can I try?", OnDone = l => l.StartShoot(false) });
                    set.Add(new Act { Name = "Film a test reel", Minutes = 0, Line = "Just a quick one.", OnDone = l => l.StartShoot(true) });
                }
                if (w.St.TryGetValue("stream", out var desk))
                    desk.Add(new Act { Name = "Watch the streamer", Minutes = 20, Main = Need.Fun, Gain = 40, Trains = Skill.Charisma, Xp = 20, Line = "So that's how it's done." });
            }
            sparkIn = true;
            ShopIn = sparkLab;
            You.ResetAll();
            You.Grid = sparkLab.Grid;
            You.Place(sparkLab.Entry, 90);
            MochiAway = true;
            Rig.Mode = CameraRig.View.Overview;
            Rig.FollowTarget = null;
            Rig.Bounds = sparkLab.Bounds;
            Rig.Focus = sparkLab.Center; Rig.Yaw = 0; Rig.Pitch = 46; Rig.Distance = 20;
            Rig.Snap();
            Rig.EnterRoom(50);
            Sfx("ui_open_002", 0.5f);
            if (Save.First("sparklab")) Toast("Spark Lab. Gear at the counter, a photo set to try on the left, and someone streaming in the back.");
        }

        void LeaveSpark()
        {
            sparkIn = false;
            ShopIn = null;
            You.ResetAll();
            You.Grid = null;
            You.Place(SparkStand, 0);
            MochiAway = false;
            Rig.Mode = CameraRig.View.Overview;
            Rig.Bounds = Town.CamBounds;
            Rig.Focus = SparkStand; Rig.Yaw = 0; Rig.Pitch = 42; Rig.Distance = 22;
            Rig.FollowTarget = You.transform;
            Rig.Snap();
        }

        /// The gear, as real 3D photos on the dial. Tap twice to buy.
        void OpenGearShop()
        {
            var items = new List<RadialDial.Item>();
            for (int i = 0; i < Gears.Length; i++)
            {
                int k = i; var g = Gears[i];
                bool have = Save.glimGear.Contains(k);
                items.Add(new RadialDial.Item
                {
                    Label = g.Name, Tag = have ? "Yours" : "$" + g.Price.ToString("N0"), Current = have,
                    Sub = g.Sub + GearLine(g), Enabled = !have && CanBuy(Save, g.Price),
                    Model = p => Town.Fit.Make(p, g.Maker, Vector3.zero, 180, g.Size), ModelKey = "gear-" + g.Maker,
                    Pick = () => BuyGear(k),
                });
            }
            Hud.OpenDial("Spark Lab", items, new RadialDial.Options { Icon = "camera-with-flash", Confirm = true, Text = "Creator gear. Everything you buy is set up in your Creator studio at home (build one in the Home app) and makes your Glimmer posts better." });
        }

        static string GearLine(CreatorGear g)
        {
            var parts = new List<string>();
            if (g.Photo > 0) parts.Add("photos +" + g.Photo + "%");
            if (g.Reel > 0) parts.Add("reels +" + g.Reel + "%");
            if (g.Stream > 0) parts.Add("streams +" + g.Stream + "%");
            return parts.Count == 0 ? "" : "\n" + string.Join(" · ", parts) + (g.Studio ? " (in your studio)" : "");
        }

        void BuyGear(int k)
        {
            var g = Gears[k];
            if (Save.glimGear.Contains(k) || !CanBuy(Save, g.Price)) return;
            Spend(g.Price, g.Name);
            Save.glimGear.Add(k);
            Sfx("jingle_skill", 0.5f);
            Burst(You.Head, Hud.Gold);
            int lot = Array.IndexOf(Save.wings, Home.CreatorKind);
            if (lot >= 0) { Home.SetWing(lot, Home.CreatorKind); HookStudio(); }
            Toast(g.Name + " bought." + (lot >= 0 ? " It's set up in your studio." : " Build a Creator studio in the Home app and it'll be set up there."));
            Save.Write();
        }

        // ---------- The app ----------

        void OpenGlimmer()
        {
            if (!Save.glimOn)
            {
                Save.glimOn = true;
                Save.glimFit = OutfitKey();
                Toast("Glimmer is set up as " + Handle + ". Take your first photo!");
            }
            Hud.OpenModal("Glimmer", new Vector2(1500, 760), out var body);
            var stats = new (string icon, string v, string l)[]
            {
                ("busts-in-silhouette", Short(Save.glimFollowers), "Followers"),
                ("camera", Save.glimPosts.ToString(), "Posts"),
                ("red-heart", Short(Save.glimBest), "Best post"),
                ("money-bag", "$" + Short(Save.glimEarned), "Earned"),
            };
            var name = Ui.Label("Handle", body, Handle, 30, Color.white, true, TextAnchor.UpperLeft);
            Ui.Place(name.rectTransform, TopLeft, TopLeft, new Vector2(0, 0), new Vector2(520, 40));
            var tier = Ui.Label("Tier", body, CreatorTier(), 19, Hud.Gold, true, TextAnchor.UpperLeft);
            Ui.Place(tier.rectTransform, TopLeft, TopLeft, new Vector2(0, -40), new Vector2(520, 28));
            for (int i = 0; i < stats.Length; i++) PicStat(body, new Vector2(i * 132, -78), new Vector2(124, 150), stats[i].icon, stats[i].v, stats[i].l, i == 3 ? Hud.Mint : (Color?)null);

            // What to do: big picture cards.
            bool tripod = Save.glimGear.Contains(1);
            var acts = new (string icon, string title, string sub, bool on, Action go)[]
            {
                ("camera-with-flash", "Take a photo", PlaceNow() + (GoldenHour ? " · golden hour" : ""), CanShoot() == null, () => { Hud.CloseModal(); StartShoot(false); }),
                ("clapper-board", "Film a reel", tripod ? "Trending: " + Trend() : "Needs a tripod (Spark Lab)", tripod && CanShoot() == null, () => { Hud.CloseModal(); StartShoot(true); }),
                ("camera", "Photo mode", "Freeze the world, fly the camera", NoPhoto() == null, () => { Hud.CloseModal(); StartPhoto(); }),
                ("video-camera", "Go live", "At your computer or studio desk", true, () => { Hud.CloseModal(); GoLiveFromApp(); }),
                ("light-bulb", "Gear", Save.glimGear.Count + " of " + Gears.Length + " · Spark Lab, Main St", true, () => { Hud.CloseModal(); OpenGearRack(); }),
            };
            for (int i = 0; i < acts.Length; i++) { var a = acts[i]; PicCard(body, i * 105, 240, 100, 190, ActIcons.Art(a.icon), a.title, a.sub, null, a.on, false, () => { if (a.on) a.go(); }); }
            if (CanShoot() != null) { var why = Ui.Label("Why", body, CanShoot(), 16, Hud.Muted, false, TextAnchor.UpperLeft); Ui.Place(why.rectTransform, TopLeft, TopLeft, new Vector2(0, -440), new Vector2(520, 24)); }

            // The brand deal, as a card of its own.
            var deal = Save.glimDeal >= 0 && Save.glimDeal < Deals.Length ? Deals[Save.glimDeal] : null;
            var next = NextDeal();
            var dc = Hud.Card("Deal", body, new Color(1, 0.82f, 0.4f, deal != null ? 0.16f : 0.06f));
            Ui.Place(dc.rectTransform, TopLeft, TopLeft, new Vector2(0, -470), new Vector2(520, 200));
            Hud.Art(dc.transform, ActIcons.Art(deal != null ? deal.Icon : next != null ? next.Icon : "handshake"), new Vector2(-190, 10), 120);
            var dt = Ui.Label("Title", dc.transform, deal != null ? deal.Brand + " · $" + deal.Pay.ToString("N0") : "Brand deals", 24, deal != null ? Hud.Gold : Color.white, true, TextAnchor.UpperLeft);
            Ui.Place(dt.rectTransform, TopLeft, TopLeft, new Vector2(150, -16), new Vector2(360, 32));
            var dx = Ui.Label("Text", dc.transform, deal != null ? deal.Ask + "\nDue in " + Mathf.Max(0, Save.glimDealDue - Save.day) + " day" + (Save.glimDealDue - Save.day == 1 ? "" : "s") + " · a " + new[] { "photo", "reel", "live stream" }[deal.Kind]
                : next != null ? "Brands start calling as you grow. Next: " + next.Brand + " at " + Short(next.Need) + " followers." : "Every brand in town has worked with you.", 17, Hud.Muted, false, TextAnchor.UpperLeft);
            Hud.Fit(dx, 11);
            Ui.Place(dx.rectTransform, TopLeft, TopLeft, new Vector2(150, -52), new Vector2(360, 140));

            // The feed: your real photos.
            var feed = Ui.Panel("Feed", body, new Color(0, 0, 0, 0.22f), false, 2f);
            Ui.Place(feed.rectTransform, TopLeft, TopLeft, new Vector2(548, 0), new Vector2(900, 690));
            int cols = 4, shown = Mathf.Min(8, Save.glimFeed.Count);
            if (shown == 0)
            {
                Hud.Art(feed.transform, ActIcons.Art("camera-with-flash"), new Vector2(0, 40), 180);
                var hint = Ui.Label("Hint", feed.transform, "Your photos show up here.\nTake one anywhere: your place, golden hour and your partner in the shot all help.", 21, Hud.Muted, false);
                Ui.Place(hint.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -120), new Vector2(700, 90));
            }
            for (int i = 0; i < shown; i++)
            {
                int n = Save.glimFeed.Count - 1 - i;
                var parts = Save.glimFeed[n].Split('|');
                float x = 18 + (i % cols) * 220, y = -18 - (i / cols) * 336;
                var cell = Ui.Panel("Post", feed.transform, new Color(1, 1, 1, 0.08f), false, 2f);
                Ui.Place(cell.rectTransform, TopLeft, TopLeft, new Vector2(x, y), new Vector2(208, 322));
                var img = Ui.Rect("Pic", cell.transform).gameObject.AddComponent<RawImage>();
                img.raycastTarget = false;
                Ui.Place(img.rectTransform, TopLeft, TopLeft, new Vector2(4, -4), new Vector2(200, 250));
                int id = parts.Length > 0 && int.TryParse(parts[0], out var pid) ? pid : -1;
                var tex = PostPic(id);
                if (tex != null) img.texture = tex; else img.color = new Color(0.25f, 0.27f, 0.32f);
                if (parts.Length > 4 && parts[4] == "1") Hud.Art(cell.transform, ActIcons.Art("clapper-board"), new Vector2(80, 130), 34);
                var likes = Ui.Label("Likes", cell.transform, "♥ " + Short(parts.Length > 2 && int.TryParse(parts[2], out var lk) ? lk : 0), 20, Color.white, true, TextAnchor.MiddleLeft);
                Ui.Place(likes.rectTransform, TopLeft, TopLeft, new Vector2(10, -258), new Vector2(190, 28));
                var where = Ui.Label("Where", cell.transform, parts.Length > 1 ? parts[1] : "", 14, Hud.Muted, false, TextAnchor.MiddleLeft);
                Hud.Fit(where, 10);
                Ui.Place(where.rectTransform, TopLeft, TopLeft, new Vector2(10, -288), new Vector2(190, 24));
            }
        }

        string CreatorTier() =>
            Save.glimFollowers >= 1000000 ? "Superstar creator" : Save.glimFollowers >= 250000 ? "Big creator" : Save.glimFollowers >= 50000 ? "Rising creator" : Save.glimFollowers >= 5000 ? "Micro influencer" : Save.glimFollowers >= 500 ? "Getting noticed" : "Just starting out";

        static readonly string[] Trends = { "outfit check", "golden hour", "car spotting", "coffee runs", "city nights", "beach days", "pet cameos", "couple goals" };
        string Trend() => Trends[(Save.day * 7 + 3) % Trends.Length];

        Texture2D PostPic(int id)
        {
            if (id < 0) return null;
            if (glimPics.TryGetValue(id, out var t) && t != null) return t;
            var path = Path.Combine(GlimDir, id + ".jpg");
            if (!File.Exists(path)) return null;
            try { t = new Texture2D(2, 2); t.LoadImage(File.ReadAllBytes(path)); glimPics[id] = t; return t; }
            catch { return null; }
        }

        /// What you own, laid out as 3D photos; the ones you don't have yet sit dimmed.
        void OpenGearRack()
        {
            var items = new List<RadialDial.Item>();
            for (int i = 0; i < Gears.Length; i++)
            {
                var g = Gears[i]; bool have = Save.glimGear.Contains(i);
                items.Add(new RadialDial.Item { Label = g.Name, Tag = have ? "Yours" : "$" + g.Price.ToString("N0"), Sub = have ? g.Sub + GearLine(g) : "Sold at Spark Lab on Main Street.", Current = have, Enabled = have, Model = p => Town.Fit.Make(p, g.Maker, Vector3.zero, 180, g.Size), ModelKey = "gear-" + g.Maker, Pick = () => { } });
            }
            items.Add(new RadialDial.Item { Label = "Go to Spark Lab", Icon = "round-pushpin", Sub = "Main Street, south side. Open 9 AM to 9 PM.", Pick = () => { SetWaypoint(SparkStand, "Spark Lab"); Toast("Spark Lab is marked on your map."); } });
            Hud.OpenDial("Your gear", items, new RadialDial.Options { Icon = "light-bulb", Text = "Gear on the go (camera, ring light, mic, tripod) helps everywhere. Studio gear (backdrops, softboxes, LED panels, green screen, streaming PC) helps in your Creator studio." });
        }

        void GoLiveFromApp()
        {
            if (studioDesk != null && AtHome) { You.Enqueue(studioDesk, studioDesk.Acts.Find(a => a.Name == "Go live on Glimmer")); return; }
            var pc = Home.Things.Find(t => t.Id == "computer");
            if (AtHome && pc != null) { You.Enqueue(pc, pc.Acts.Find(a => a.Name == "Go live on Glimmer")); return; }
            Toast("Go live from your computer at home" + (studioDesk != null ? " or your studio desk." : ". A streaming PC makes it look pro."));
        }

        // ---------- Deals and days ----------

        Deal NextDeal()
        {
            for (int i = 0; i < Deals.Length; i++) if (!Save.glimDealsDone.Contains(i)) return Deals[i];
            return null;
        }

        void OfferDeal()
        {
            if (!Save.glimOn || Save.glimDeal >= 0 || PartnerAround) return;
            for (int i = 0; i < Deals.Length; i++)
            {
                if (Save.glimDealsDone.Contains(i) || Save.glimFollowers < Deals[i].Need) continue;
                int k = i; var d = Deals[i];
                Notify("glimdeal", d.Brand, d.Ask + " Pays $" + d.Pay.ToString("N0") + ".", "Take the deal", () =>
                {
                    Save.glimDeal = k; Save.glimDealDue = Save.day + 3;
                    Sfx("jingle_skill", 0.4f);
                    Toast(d.Brand + " deal on. You have 3 days.");
                }, 9);
                return;
            }
        }

        /// A post went up: does it do what the brand asked?
        void CheckDeal(int kind)
        {
            if (Save.glimDeal < 0 || Save.glimDeal >= Deals.Length) return;
            var d = Deals[Save.glimDeal];
            if (d.Kind != kind || !d.Fits(this)) return;
            Save.glimDealsDone.Add(Save.glimDeal);
            Save.glimDeal = -1;
            HustleEarn(d.Pay);
            Save.glimEarned += d.Pay;
            Save.glimFollowers += Mathf.RoundToInt(Save.glimFollowers * 0.03f);
            Burst(You.Head, Hud.Gold);
            Sfx("jingle_skill", 0.6f);
            Toast(d.Brand + " loved it. +$" + d.Pay.ToString("N0") + " for the deal.");
        }

        void GlimNewDay()
        {
            if (!Save.glimOn) return;
            if (Save.glimDeal >= 0 && Save.day > Save.glimDealDue) { Toast(Deals[Save.glimDeal].Brand + " moved on. That deal ran out.", true); Save.glimDeal = -1; }
            // The creator fund pays by the size of your audience, if you posted lately.
            if (Save.glimFollowers >= 1000 && Save.day - Save.glimLastDay <= 3)
            {
                int pay = Mathf.RoundToInt(Save.glimFollowers * 0.004f);
                if (pay > 0) { HustleEarn(pay); Save.glimEarned += pay; Notify("glimfund", "Glimmer", "Creator fund: +$" + pay.ToString("N0") + " for yesterday's views.", null, null, 5); }
            }
            if (Save.day - Save.glimLastDay > 4) Save.glimFollowers = Mathf.RoundToInt(Save.glimFollowers * 0.99f);
        }

        float dealClock = 20;
        void GlimTick()
        {
            ShootTick();
            LiveTick();
            if (!Save.glimOn || Hud.Busy) return;
            dealClock -= Time.unscaledDeltaTime;
            if (dealClock <= 0) { dealClock = 90; float h = Save.minute / 60f; if (h > 9 && h < 21) OfferDeal(); }
        }
    }
}

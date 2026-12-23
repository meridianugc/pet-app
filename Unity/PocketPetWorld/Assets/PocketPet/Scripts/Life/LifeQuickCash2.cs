using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Quick cash, part two: nails and lashes at the kitchen table, thrift flips from the weekend flea
    /// market in Maple Park (resold on Relove from your phone), and bartending shifts at Club Nova.
    public partial class Life
    {
        // ================= Nails & lashes =================

        const int NailStation = 250, GelLamp = 600;
        static readonly (string name, int price, bool gel, bool lashes, string icon)[] NailServices =
        {
            ("Classic manicure", 35, false, false, "nail-polish"),
            ("Gel set", 65, true, false, "nail-polish"),
            ("Nail art", 85, true, false, "artist-palette"),
            ("Lash lift", 90, true, true, "eyes"),
        };
        static readonly (string name, string hex)[] Polish =
        {
            ("Cherry red", "#C8102E"), ("Blush pink", "#F4A6B8"), ("Lilac", "#B69CD9"), ("Nude", "#D8B49A"),
            ("Sky blue", "#7EC8E3"), ("Mint", "#9FE2BF"), ("Midnight", "#1B1B2A"), ("Gold glitter", "#D4AF37"),
        };
        static readonly string[] NailNames = { "Ava", "Brooke", "Priya", "Maddie", "Sofia", "Kayla", "Jada", "Lena", "Rosa", "Emma", "Zoe", "Nina" };

        Avatar nailClient;
        Thing nailThing;
        string nailWho = "";
        int nailService, nailColor;
        float nailClock, nailNext = 60, nailUntil;
        bool nailBusy;

        float NailStars() => Save.nailClients == 0 ? 0 : Save.nailStarSum / (float)Save.nailClients;

        void SetUpNails() { }

        void NailsTick()
        {
            if (!Save.nailsOn) return;
            if (nailClient != null)
            {
                if (!nailBusy && Time.time > nailUntil) { Toast(nailWho + " waited at the door and gave up."); ClearNailClient(); }
                return;
            }
            bool open = Save.minute >= 10 * 60 && Save.minute < 20 * 60;
            if (!open || !AtHomeNow || nailBusy) return;
            nailClock += Time.deltaTime;
            if (nailClock < nailNext) return;
            nailClock = 0;
            nailNext = UnityEngine.Random.Range(90f, 170f);
            SpawnNailClient();
        }

        void SpawnNailClient()
        {
            nailWho = NailNames[UnityEngine.Random.Range(0, NailNames.Length)];
            // Gel and lashes only once you have the lamp.
            nailService = Save.nailKit >= 1 ? UnityEngine.Random.Range(0, NailServices.Length) : 0;
            nailColor = UnityEngine.Random.Range(0, Polish.Length);
            var fem = new List<int>();
            for (int i = 0; i < Avatar.Bodies.Length; i++) if (Avatar.Bodies[i].model.Contains("Female")) fem.Add(i);
            int body = fem.Count > 0 ? fem[UnityEngine.Random.Range(0, fem.Count)] : UnityEngine.Random.Range(0, Avatar.Bodies.Length);
            nailClient = Avatar.Spawn(Town.transform, Avatar.Bodies[body].model, UnityEngine.Random.Range(0, 6), UnityEngine.Random.Range(0, 8), UnityEngine.Random.Range(0, 12), UnityEngine.Random.Range(0, 8), nailWho);
            nailClient.Mirror = true;
            nailClient.transform.position = DoorStep + new Vector3(UnityEngine.Random.Range(-0.3f, 0.3f), 0, 0);
            nailClient.transform.rotation = Quaternion.identity;
            nailClient.Play("idle", false, true);
            var col = nailClient.gameObject.AddComponent<CapsuleCollider>(); col.center = new Vector3(0, 0.8f, 0); col.height = 1.6f; col.radius = 0.4f;
            nailThing = nailClient.gameObject.AddComponent<Thing>();
            nailThing.Id = "nailclient"; nailThing.Title = nailWho + " · " + NailServices[nailService].name;
            nailThing.Stand = DoorStep + new Vector3(0, 0, 0.95f); nailThing.Face = 180;
            nailThing.Add(new Act { Name = "Do " + nailWho + "'s " + (NailServices[nailService].lashes ? "lashes" : "nails"), Minutes = 0, Anim = "idle", Line = "Come on in! Sit wherever.", Blocked = s => nailBusy ? "You're with a client" : null, OnDone = l => l.StartCoroutine(l.NailSession()) });
            nailThing.Add(new Act { Name = "Reschedule them", Minutes = 0, Line = "So sorry, can we do another day?", OnDone = l => { l.Toast(l.nailWho + ": \"No worries!\""); l.ClearNailClient(); } });
            nailUntil = Time.time + 150;
            Buzz();
            Sfx("ui_click_005", 0.9f);
            var me = nailClient;
            Notify("nails" + Time.frameCount, nailWho + " · front door", "\"Hi! Here for my " + NailServices[nailService].name.ToLower() + ".\"  $" + NailServices[nailService].price + " + tip", "Let her in", () => { if (nailThing != null) GoTo(nailThing, nailThing.Acts[0].Name); }, 5, () => nailClient != null && nailClient == me && !nailBusy, ClearNailClient);
            if (AtHomeNow) Hud.Say("Your " + (Save.minute < 12 * 60 ? "morning" : "next") + " client is at the door.", Hud.Gold, 3);
        }

        void ClearNailClient()
        {
            if (nailClient != null) Destroy(nailClient.gameObject);
            nailClient = null; nailThing = null;
        }

        IEnumerator NailSession()
        {
            if (nailClient == null || nailBusy) yield break;
            nailBusy = true;
            var svc = NailServices[nailService];
            // She takes the chair across the kitchen table, you take the near one.
            var chairs = seats.TryGetValue("dinner", out var d) ? d : null;
            var mine = chairs != null ? chairs[0] : null;
            var hers = chairs != null && chairs.Length > 1 ? chairs[1] : null;
            if (hers != null)
            {
                nailClient.transform.SetPositionAndRotation(new Vector3(hers.Seat.x, Mathf.Max(0, hers.SeatHeight - 0.05f), hers.Seat.z), Quaternion.Euler(0, hers.SeatYaw, 0));
                nailClient.Freeze("sitdown");
            }
            var props = NailProps(svc.gel);
            You.ResetAll();
            if (mine != null)
            {
                You.Enqueue(mine, new Act { Name = svc.lashes ? "Lash lift" : "Do nails", Minutes = 45, Pose = Pose.Sit, Anim = "pickup", Line = "Okay, let's make you gorgeous." });
                float wait = 8;
                while (wait > 0 && !(You.Sitting)) { wait -= Time.deltaTime; yield return null; }
            }
            Rig.FollowTarget = You.transform;

            // 1. The color she asked for, from the polish wheel.
            int picked = -1;
            if (!svc.lashes)
            {
                var items = new List<RadialDial.Item>();
                for (int i = 0; i < Polish.Length; i++)
                {
                    int k = i;
                    items.Add(new RadialDial.Item { Label = Polish[i].name, Swatch = Shapes.Hex(Polish[i].hex), Pick = () => picked = k });
                }
                Hud.OpenDial("Pick the polish", items, new RadialDial.Options { Icon = "nail-polish", MustPick = true, Text = nailWho + ": \"" + Polish[nailColor].name + ", please! " + (svc.name == "Nail art" ? "With little flowers?" : "Glossy.") + "\"" });
                while (picked < 0) yield return null;
                PaintProps(props, Polish[picked].hex);
            }

            // 2. Steady hands: one stop per nail, or three for the lashes.
            int steps = svc.lashes ? 3 : 5;
            float total = 0;
            for (int i = 0; i < steps; i++)
            {
                float pos = 0, zone = svc.lashes ? 0.22f : 0.3f;
                string title = svc.lashes ? new[] { "Lift  ·  left eye", "Lift  ·  right eye", "Tint and set" }[i] : (svc.name == "Nail art" && i == 4 ? "Flower art  ·  ring finger" : "Nail " + (i + 1) + " of 5");
                yield return MiniMeter(title, "Stop in the green: stay inside the lines", 2.8f + i * 0.35f, zone, v => pos = v);
                total += MeterScore(pos, zone);
            }
            if (svc.gel) { float cure = 0; yield return MiniPower("Cure under the lamp", "Tap at the top", 1.0f, v => cure = v); total += Mathf.Clamp01(cure * 1.1f); steps++; }
            float score = total / steps;
            bool match = svc.lashes || picked == nailColor;
            if (!match) score *= 0.6f;
            int stars = Mathf.Clamp(Mathf.RoundToInt(1 + score * 4), 1, 5);
            int pay = Mathf.RoundToInt(svc.price * (0.75f + 0.25f * score));
            int tip = Mathf.RoundToInt(score * score * svc.price * 0.4f);
            HustleEarn(pay + tip);
            Save.nailClients++;
            Save.nailStarSum += stars;
            GainXp(Skill.Creativity, 40 + score * 40);
            Sfx("jingle_money", 0.55f);
            Burst(nailClient.transform.position + Vector3.up * 1.3f, Hud.Gold);
            string say = !match ? "\"Oh. That's... not " + Polish[nailColor].name.ToLower() + ". It's fine!\""
                : stars >= 5 ? "\"OBSESSED. Booking again next week.\"" : stars >= 4 ? "\"So pretty, thank you!\"" : stars >= 3 ? "\"Cute!\"" : "\"Hmm. Okay.\"";
            Toast(nailWho + " paid $" + pay + (tip > 0 ? " + $" + tip + " tip" : "") + "  ·  " + new string('★', stars) + new string('☆', 5 - stars) + "  " + say);
            yield return Wait(1.6f);
            You.ResetAll();
            Destroy(props);
            ClearNailClient();
            nailBusy = false;
            nailClock = 0;
        }

        /// A tray on the table: polish bottles, a file, cotton, and the gel lamp once you own it.
        GameObject NailProps(bool gel)
        {
            var root = new GameObject("Nail tray").transform;
            root.SetParent(quickRoot, false);
            var mid = new Vector3(10.0f, 0.77f, 1.6f);
            var tray = Shapes.RoundedBox(root, mid, new Vector3(0.42f, 0.02f, 0.3f), Shapes.Mat(Shapes.Hex("#F2E9EE"), 0.5f), "Tray", false, 0.01f);
            for (int i = 0; i < 4; i++)
            {
                var p = mid + new Vector3(-0.14f + i * 0.09f, 0.05f, 0.08f);
                Shapes.Cylinder(root, p, new Vector3(0.035f, 0.035f, 0.035f), Shapes.Mat(Shapes.Hex(Polish[(i * 3 + 1) % Polish.Length].hex), 0.95f), "Polish");
                Shapes.Cylinder(root, p + new Vector3(0, 0.05f, 0), new Vector3(0.018f, 0.025f, 0.018f), Shapes.Mat(Shapes.Hex("#1A1A1A"), 0.7f), "Cap");
            }
            var chosen = Shapes.Cylinder(root, mid + new Vector3(0.14f, 0.05f, -0.06f), new Vector3(0.04f, 0.04f, 0.04f), Shapes.Mat(Color.white, 0.95f), "Chosen polish");
            chosen.name = "Chosen polish";
            Shapes.Box(root, mid + new Vector3(-0.05f, 0.015f, -0.08f), new Vector3(0.16f, 0.006f, 0.02f), Shapes.Mat(Shapes.Hex("#D9A3B5"), 0.2f), "File");
            for (int i = 0; i < 3; i++) Shapes.Ball(root, mid + new Vector3(-0.16f + i * 0.035f, 0.025f, -0.08f), 0.03f, Shapes.Mat(Color.white, 0.05f), "Cotton");
            if (gel)
            {
                var lamp = Shapes.RoundedBox(root, mid + new Vector3(0, 0.06f, -0.32f), new Vector3(0.26f, 0.12f, 0.18f), Shapes.Mat(Color.white, 0.8f), "Gel lamp", false, 0.04f);
                Shapes.Box(root, mid + new Vector3(0, 0.035f, -0.25f), new Vector3(0.2f, 0.02f, 0.04f), Shapes.Glow(new Color(0.65f, 0.45f, 1f)), "UV glow");
            }
            foreach (var r in root.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return root.gameObject;
        }

        static void PaintProps(GameObject props, string hex)
        {
            if (props == null) return;
            var t = props.transform.Find("Chosen polish");
            if (t != null) t.GetComponent<Renderer>().sharedMaterial = Shapes.Mat(Shapes.Hex(hex), 0.95f);
        }

        // ================= Thrift flips =================

        /// Things that turn up at the flea market: what it looks like, what people ask, what it's worth.
        static readonly (string name, string fit, string icon, Vector3 size, int ask, int worth)[] ThriftItems =
        {
            ("Vintage radio", "radio", "radio", new Vector3(0.42f, 0.26f, 0.18f), 12, 45),
            ("Old guitar", "guitar", "guitar", new Vector3(0.36f, 1.0f, 0.1f), 30, 140),
            ("Tube TV", "televisionVintage", "television", new Vector3(0.55f, 0.45f, 0.42f), 15, 55),
            ("Record player", "turntable", "headphone", new Vector3(0.45f, 0.14f, 0.36f), 20, 120),
            ("Brass lamp", "lampRoundTable", "light-bulb", new Vector3(0.28f, 0.5f, 0.28f), 8, 40),
            ("Mid-century chair", "chairModernFrameCushion", "chair", new Vector3(0.55f, 0.8f, 0.55f), 25, 180),
            ("Box of records", "cardboardBoxClosed", "package", new Vector3(0.4f, 0.3f, 0.32f), 10, 70),
            ("Old trophy", "trophy", "trophy", new Vector3(0.16f, 0.36f, 0.16f), 5, 30),
            ("Toy bin", "toyBasket", "teddy-bear", new Vector3(0.45f, 0.35f, 0.35f), 6, 35),
            ("Designer jacket", "mannequin", "coat", new Vector3(0.45f, 1.5f, 0.3f), 18, 160),
            ("Wall mirror", "bathroomMirror", "mirror", new Vector3(0.5f, 0.7f, 0.05f), 12, 60),
            ("Little sculpture", "sculpture", "moai", new Vector3(0.25f, 0.45f, 0.25f), 10, 90),
            ("Oil painting", "easel", "artist-palette", new Vector3(0.5f, 1.3f, 0.5f), 20, 150),
            ("Side table", "sideTableDrawers", "couch-and-lamp", new Vector3(0.5f, 0.55f, 0.45f), 15, 85),
        };
        static readonly (string name, float price, float chance)[] ListKinds = { ("Quick sale", 0.8f, 0.38f), ("Fair price", 1.0f, 0.18f), ("Collector price", 1.4f, 0.07f) };

        readonly List<GameObject> yardSales = new List<GameObject>();
        int yardSaleDay = -1;
        readonly Dictionary<string, (int lo, int hi)> thriftLooks = new Dictionary<string, (int, int)>();
        float thriftHour;

        static bool SaleDay(int day) => day % 7 == 6 || day % 7 == 0;   // Saturday and Sunday
        bool SaleOpen => SaleDay(Save.day) && Save.minute >= 8 * 60 && Save.minute < 15 * 60;

        void SetUpThrift() { }

        /// Which neighbors' attics the finds come from (it seeds what's on each table).
        int[] SaleHouses(int day)
        {
            var rng = new System.Random(day * 71 + 3);
            int a = rng.Next(Clients.Length), b = (a + 1 + rng.Next(Clients.Length - 1)) % Clients.Length;
            return new[] { a, b };
        }

        (int kind, int ask, int worth) SaleItem(int day, int house, int slot)
        {
            var rng = new System.Random(day * 977 + house * 131 + slot * 17);
            int kind = rng.Next(ThriftItems.Length);
            var it = ThriftItems[kind];
            int ask = Mathf.Max(2, Mathf.RoundToInt(it.ask * (0.6f + (float)rng.NextDouble() * 0.9f)));
            float w = 0.4f + (float)rng.NextDouble() * 1.4f;
            if (rng.NextDouble() < 0.12) w *= 3 + (float)rng.NextDouble() * 2.5f;     // a real find
            int worth = Mathf.Max(3, Mathf.RoundToInt(it.worth * w / 5f) * 5);
            return (kind, ask, worth);
        }

        void ThriftNewDay()
        {
            thriftLooks.Clear();
            Save.thriftGone.RemoveAll(k => { int c = k.IndexOf(':'); return c > 0 && int.TryParse(k.Substring(0, c), out var d) && d < Save.day - 1; });
        }

        void ThriftTick(float minutes)
        {
            // The flea market tables go out at 8 and come in at 3.
            bool open = SaleOpen;
            if (open && yardSaleDay != Save.day) BuildYardSales();
            else if (!open && yardSales.Count > 0) ClearYardSales();

            // Relove: listed things sell now and then, more often at a lower price.
            thriftHour += minutes;
            if (thriftHour < 60) return;
            thriftHour -= 60;
            for (int i = Save.thriftKind.Count - 1; i >= 0; i--)
            {
                int list = Save.thriftListed[i];
                if (list <= 0) continue;
                if (UnityEngine.Random.value > ListKinds[list - 1].chance) continue;
                int price = Mathf.RoundToInt(Save.thriftWorth[i] * ListKinds[list - 1].price);
                string name = ThriftItems[Save.thriftKind[i]].name;
                int profit = price - Save.thriftPaid[i];
                HustleEarn(price);
                Save.thriftFlips++; Save.thriftProfit += profit;
                RemoveThrift(i);
                Notify("relove" + Save.day + "_" + i + "_" + Time.frameCount, "Relove", "Sold! Your " + name.ToLower() + " went for $" + price + (profit > 0 ? " (+$" + profit + " on what you paid)." : profit < 0 ? " ($" + (-profit) + " less than you paid)." : "."), "My listings", () => { hustlePage = FlipsPage; OpenHustles(); }, 5);
                Sfx("jingle_money", 0.5f);
            }
        }

        void RemoveThrift(int i)
        {
            Save.thriftKind.RemoveAt(i); Save.thriftPaid.RemoveAt(i); Save.thriftWorth.RemoveAt(i); Save.thriftListed.RemoveAt(i);
        }

        void ClearYardSales()
        {
            foreach (var g in yardSales) if (g != null) Destroy(g);
            yardSales.Clear();
            yardSaleDay = -1;
        }

        /// Two tables at the Maple Park flea market, south of the farmers market stall.
        static readonly Vector3[] FleaTables = { new Vector3(-57.5f, 0, -76.6f), new Vector3(-57.5f, 0, -82.0f) };
        static readonly string[] FleaSellers = { "Grandma June", "Dale", "The Novaks", "Marisol", "Old Pete", "The Lindqvists", "Tasha", "Mr. Okoro" };
        bool fleaCleared;

        void BuildYardSales()
        {
            ClearYardSales();
            yardSaleDay = Save.day;
            if (!fleaCleared) { fleaCleared = true; foreach (var f in FleaTables) { ClearTrees(f, 3.2f); Town.Solids.Add(new Rect(f.x - 0.45f, f.z - 0.95f, 0.9f, 1.9f)); } }
            var hs = SaleHouses(Save.day);
            for (int n = 0; n < FleaTables.Length; n++)
            {
                int house = hs[n];
                var table = FleaTables[n];
                string seller = FleaSellers[(Save.day + n * 3) % FleaSellers.Length];
                var root = new GameObject("Flea table " + seller).transform;
                root.SetParent(quickRoot, false);
                yardSales.Add(root.gameObject);
                Town.Fit.Make(root, "table", table, 90, new Vector3(1.8f, 0.74f, 0.8f), house);
                Shapes.Box(root, table + new Vector3(0, 0.745f, 0), new Vector3(0.86f, 0.012f, 1.86f), Shapes.Mat(Shapes.Hex(n == 0 ? "#E9D7C1" : "#D7E4EC"), 0.1f), "Tablecloth");
                // A little canopy over each table.
                var canvas = Shapes.Mat(Shapes.Hex(n == 0 ? "#E0483E" : "#2E86C1"), 0.15f);
                Shapes.Box(root, table + new Vector3(0.1f, 2.25f, 0), new Vector3(2.2f, 0.06f, 2.4f), canvas, "Canopy");
                foreach (var (cx, cz) in new[] { (-0.95f, -1.15f), (-0.95f, 1.15f), (1.15f, -1.15f), (1.15f, 1.15f) })
                    Shapes.Cylinder(root, table + new Vector3(cx, 1.12f, cz), new Vector3(0.04f, 1.12f, 0.04f), Shapes.Mat(Shapes.Hex("#DADDE0"), 0.6f), "Canopy leg");
                Town.Sign(table + new Vector3(-0.5f, 2.0f, 0), 270, seller.ToUpperInvariant() + "'S FINDS", n == 0 ? "#B23A30" : "#1F5F8B", 1.8f, 0.3f, root);
                // Whoever's selling, behind the table.
                var who = Avatar.Spawn(root, Avatar.Bodies[(house * 3 + n + 1) % Avatar.Bodies.Length].model, house % 6, (house + n) % 8, (house * 5 + n) % 12, house % 8, seller);
                who.transform.SetPositionAndRotation(table + new Vector3(0.85f, 0, 0.2f), Quaternion.Euler(0, 270, 0));
                who.Play("idle", false, true);
                for (int slot = 0; slot < 4; slot++)
                {
                    string key = Save.day + ":" + house + ":" + slot;
                    if (Save.thriftGone.Contains(key)) continue;
                    var (kind, ask, worth) = SaleItem(Save.day, house, slot);
                    var it = ThriftItems[kind];
                    bool tall = it.size.y > 0.7f;
                    // Small things sit on the table, big ones stand on the grass in front of it.
                    float z = -0.66f + slot * 0.44f;
                    var at = tall ? table + new Vector3(-0.8f, 0, -0.9f + slot * 0.6f) : table + new Vector3(0, 0.75f, z);
                    var item = new GameObject(it.name).transform;
                    item.SetParent(root, false);
                    item.position = at;
                    var model = Town.Fit.Make(item, it.fit, Vector3.zero, 270, tall ? it.size : it.size * 0.85f, slot);
                    var col = item.gameObject.AddComponent<BoxCollider>();
                    col.center = new Vector3(0, it.size.y / 2, 0); col.size = new Vector3(Mathf.Max(0.35f, it.size.z), Mathf.Max(0.35f, it.size.y), Mathf.Max(0.35f, it.size.x));
                    var t = item.gameObject.AddComponent<Thing>();
                    t.Id = "sale" + key;
                    t.Title = it.name + "  ·  $" + ask;
                    t.Stand = table + new Vector3(-1.55f, 0, tall ? -0.9f + slot * 0.6f : z);
                    t.Face = 90;
                    string k2 = key; int a2 = ask, w2 = worth, kind2 = kind; string nm = it.name;
                    var go = item.gameObject;
                    t.Add(new Act { Name = "Look it over", Minutes = 0, Anim = "pickup", Loop = false, Line = "Hm, let's see...", OnDone = l => l.StartCoroutine(l.LookOver(k2, w2, nm)) });
                    t.Add(new Act { Name = "Buy it · $" + ask, Minutes = 1, Anim = "pickup", Loop = false, Line = "I'll take it!", Blocked = s => !CanBuy(s, a2) ? ShortBy(s, a2) : s.thriftKind.Count >= 12 ? "Your closet's full: sell some first" : null, OnDone = l => l.BuyThrift(k2, kind2, a2, w2, go) });
                }
            }
            Reach.Sort(quickRoot);
        }

        /// A careful look tells you roughly what it's worth. A better look, a tighter guess.
        IEnumerator LookOver(string key, int worth, string name)
        {
            if (thriftLooks.TryGetValue(key, out var seen)) { Toast(name + ": worth about $" + seen.lo + " to $" + seen.hi + " on Relove."); yield break; }
            float pos = 0;
            yield return MiniMeter("Look it over", "Stop in the green to spot the details", 3.0f, 0.28f, v => pos = v);
            float s = MeterScore(pos, 0.28f);
            float spread = Mathf.Lerp(0.7f, 0.15f, s);
            float off = UnityEngine.Random.Range(-spread, spread) * 0.4f;
            int lo = Mathf.Max(2, Mathf.RoundToInt(worth * (1 + off - spread) / 5f) * 5), hi = Mathf.RoundToInt(worth * (1 + off + spread) / 5f) * 5;
            thriftLooks[key] = (lo, hi);
            Toast(name + ": " + (s > 0.8f ? "you know exactly what this is. " : s < 0.35f ? "hard to tell. " : "") + "Worth about $" + lo + " to $" + hi + " on Relove.");
        }

        void BuyThrift(string key, int kind, int ask, int worth, GameObject item)
        {
            Spend(ask, "Flea market");
            Save.thriftGone.Add(key);
            Save.thriftKind.Add(kind); Save.thriftPaid.Add(ask); Save.thriftWorth.Add(worth); Save.thriftListed.Add(0);
            if (item != null) Destroy(item);
            Sfx("ui_confirmation_002", 0.5f);
            Toast("Bought the " + ThriftItems[kind].name.ToLower() + " for $" + ask + ". List it on Relove from Side hustles > Flips & shifts.");
        }

        void ThriftCard(RectTransform body, int col)
        {
            float w = 378, h = 500;
            var card = Hud.Card("Thrift flips", body, new Color(1, 1, 1, 0.07f));
            Ui.Place(card.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(266 + col * (w + 16), -44), new Vector2(w, h));
            Hud.ArtBand(card.transform, new Vector2(14, -14), new Vector2(w - 28, 110), Shapes.Hex("#B5835A"), ActIcons.Art("shopping-bags"), 92);
            var title = Ui.Label("Name", card.transform, "Thrift flips", 30, Color.white, true, TextAnchor.UpperLeft);
            Ui.Place(title.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(20, -132), new Vector2(w - 36, 40));
            string line = Save.thriftKind.Count == 0
                ? "The Maple Park flea market, Sat & Sun 8 AM to 3 PM. Look things over, buy low, list them on Relove."
                : Save.thriftFlips + " flips  ·  $" + Save.thriftProfit.ToString("N0") + " profit. Tap a find to list it.";
            var t = Ui.Label("Text", card.transform, line, 17, Hud.Muted, false, TextAnchor.UpperLeft);
            Hud.Fit(t, 11);
            Ui.Place(t.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(20, -170), new Vector2(w - 40, 52));
            // Your finds, as pictures.
            const float tw = 110, th = 112;
            int shown = Mathf.Min(6, Save.thriftKind.Count);
            for (int i = 0; i < shown; i++)
            {
                int k = i;
                var it = ThriftItems[Save.thriftKind[i]];
                int list = Save.thriftListed[i];
                string tag = list > 0 ? "Listed $" + Mathf.RoundToInt(Save.thriftWorth[i] * ListKinds[list - 1].price) : "Paid $" + Save.thriftPaid[i];
                PicCard(card.transform, 16 + i % 3 * (tw + 6), 228 + i / 3 * (th + 6), tw, th, ActIcons.Art(it.icon), it.name, "", tag, true, list > 0, () => ListThrift(k));
            }
            if (shown == 0)
            {
                var hint = Ui.Label("Empty", card.transform, SaleOpen ? "The flea market is on right now!" : "Next flea market: " + (SaleDay(Save.day) && Save.minute < 8 * 60 ? "this morning" : "Saturday") + ", 8 AM.", 18, Hud.Gold, true);
                Ui.Place(hint.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -300), new Vector2(w - 30, 40));
            }
            var label = SaleOpen ? "Go to the flea market" : "Flea market: Sat & Sun";
            var b = Hud.Pill(card.transform, label, SaleOpen ? Hud.Mint : new Color(1, 1, 1, 0.06f), SaleOpen ? Hud.Ink : Hud.Muted, 20, () =>
            {
                if (!SaleOpen) { Sfx("ui_error_004", 0.4f); return; }
                Hud.CloseModal();
                SetWaypoint(FleaTables[0] + new Vector3(-1.8f, 0, 0), "The flea market");
            });
            Ui.Place((RectTransform)b.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 16), new Vector2(w - 32, 62));
        }

        void ListThrift(int i)
        {
            if (i >= Save.thriftKind.Count) return;
            var it = ThriftItems[Save.thriftKind[i]];
            int worth = Save.thriftWorth[i], paid = Save.thriftPaid[i];
            var items = new List<RadialDial.Item>();
            for (int k = 0; k < ListKinds.Length; k++)
            {
                int kind = k;
                int price = Mathf.RoundToInt(worth * ListKinds[k].price);
                items.Add(new RadialDial.Item
                {
                    Label = ListKinds[k].name, Tag = "$" + price, Icon = k == 0 ? "high-voltage" : k == 1 ? "balance-scale" : "gem-stone",
                    Sub = (k == 0 ? "Sells fast" : k == 1 ? "Sells in a day or so" : "Waits for the right buyer") + "  ·  " + (price >= paid ? "+$" + (price - paid) : "-$" + (paid - price)),
                    Current = Save.thriftListed[i] == k + 1,
                    Pick = () => { Save.thriftListed[i] = kind + 1; Toast("Listed on Relove: " + it.name.ToLower() + " for $" + price + "."); OpenHustles(); },
                });
            }
            items.Add(new RadialDial.Item { Label = Save.thriftListed[i] > 0 ? "Take it down" : "Keep it", Icon = "house", Pick = () => { Save.thriftListed[i] = 0; OpenHustles(); } });
            Hud.OpenDial(it.name, items, new RadialDial.Options { Icon = it.icon, Text = "You paid $" + paid + ". Relove's price check: about $" + worth + ". Lower prices sell sooner." });
        }

        // ================= Bartending at Club Nova =================

        static readonly (string name, string icon)[] Pours =
        {
            ("Lemon", "lemon"), ("Mint", "herb"), ("Berries", "strawberry"), ("Soda", "droplet"),
            ("Whiskey", "tumbler-glass"), ("Rum", "tropical-drink"), ("Bubbly", "bottle-with-popping-cork"),
        };
        static readonly (string name, string icon, int[] recipe)[] Drinks =
        {
            ("Mojito", "cup-with-straw", new[] { 5, 1, 0, 3 }),
            ("Whiskey sour", "tumbler-glass", new[] { 4, 0 }),
            ("Berry fizz", "wine-glass", new[] { 2, 6 }),
            ("Highball", "tumbler-glass", new[] { 4, 3 }),
            ("Rum punch", "tropical-drink", new[] { 5, 2, 0 }),
            ("Nova spritz", "cocktail-glass", new[] { 6, 3, 0 }),
            ("Virgin mojito", "cup-with-straw", new[] { 1, 0, 3 }),
        };
        static readonly string[] BarNames = { "Jess", "Marco", "Dee", "Tyler", "Sam", "Imani", "Leo", "Kat", "Omar", "Gia", "Rhys", "Bea" };
        bool barShift;

        void SetUpBartending()
        {
            if (Club == null || Club.Bar == null) return;
            Club.Bar.Add(new Act
            {
                Name = "Work a bartending shift", Minutes = 0, Anim = "idle", Line = "Put me behind the bar.",
                Blocked = s => barShift ? "You're on shift" : !(s.minute >= 21 * 60 || s.minute < 2 * 60) ? "Shifts run 9 PM to 2 AM" : s.barNight == s.day ? "One shift a night" : null,
                OnDone = l => l.StartCoroutine(l.BarShift()),
            });
        }

        IEnumerator BarShift()
        {
            if (barShift) yield break;
            barShift = true;
                        Save.barNight = Save.day;
            You.ResetAll();
            var behind = Club.O + new Vector3(1.8f, 0, 10.5f);
            You.Place(behind, 90);
            Rig.FollowTarget = You.transform;
            Hud.Say("You're on. Build each drink from the order, then shake it.", Hud.Gold, 3);
            yield return Wait(1.0f);
            int served = 0, tips = 0, pay = 0;
            bool done = false;
            Avatar guest = null;
            for (int n = 0; n < 8 && !done; n++)
            {
                var drink = Drinks[UnityEngine.Random.Range(0, Drinks.Length)];
                string who = BarNames[UnityEngine.Random.Range(0, BarNames.Length)];
                if (guest != null) Destroy(guest.gameObject);
                guest = Avatar.Spawn(transform, Avatar.Bodies[UnityEngine.Random.Range(0, Avatar.Bodies.Length)].model, UnityEngine.Random.Range(0, 6), UnityEngine.Random.Range(0, 8), UnityEngine.Random.Range(0, 12), UnityEngine.Random.Range(0, 8), who);
                guest.transform.SetPositionAndRotation(Club.O + new Vector3(4.35f, 0, 10.5f + UnityEngine.Random.Range(-0.6f, 0.6f)), Quaternion.Euler(0, 270, 0));
                guest.Play("idle", false, true);
                float start = Time.unscaledTime;
                int mistakes = 0;
                var added = new List<string>();
                for (int step = 0; step < drink.recipe.Length && !done; step++)
                {
                    int picked = -1;
                    var items = new List<RadialDial.Item>();
                    for (int i = 0; i < Pours.Length; i++)
                    {
                        int k = i;
                        items.Add(new RadialDial.Item { Label = Pours[i].name, Icon = Pours[i].icon, Pick = () => picked = k });
                    }
                    items.Add(new RadialDial.Item { Label = "End shift", Icon = "crescent-moon", Tint = Hud.Coral, Pick = () => picked = 99 });
                    var names = new List<string>();
                    foreach (var r in drink.recipe) names.Add(Pours[r].name.ToLower());
                    string text = who + ": \"" + drink.name + ", please!\"\n" + drink.name + " = " + string.Join(" + ", names) + (added.Count > 0 ? "\nIn the glass: " + string.Join(", ", added) : "");
                    Hud.OpenDial(drink.name + "  ·  " + (n + 1) + " of 8", items, new RadialDial.Options { Icon = drink.icon, MustPick = true, Text = text });
                    while (picked < 0) yield return null;
                    if (picked == 99) { done = true; break; }
                    if (picked == drink.recipe[step]) { added.Add(Pours[picked].name.ToLower()); Sfx("ui_click_005", 0.5f); You.Look.Play("pickup", true); }
                    else { mistakes++; step--; Buzz(); Sfx("ui_error_004", 0.5f); Hud.Say("Not that one: next is " + Pours[drink.recipe[step + 1]].name.ToLower() + ".", Hud.Coral, 1.6f); if (mistakes >= 4) { added.Clear(); break; } }
                }
                if (done) break;
                float shake = 0;
                yield return MiniMash("Shake it  ·  " + drink.name, "Tap fast", 3.0f, 14, v => shake = v);
                float took = Time.unscaledTime - start;
                float speed = Mathf.Clamp01(16f / Mathf.Max(6, took));
                float quality = Mathf.Clamp01(1 - mistakes * 0.3f) * (0.6f + 0.4f * shake);
                int tip = Mathf.RoundToInt(quality * speed * 14 + UnityEngine.Random.Range(0, 3));
                pay += 7; tips += tip; served++;
                guest.Play("victory", true);
                Sfx("jingle_money", 0.35f);
                Burst(guest.transform.position + Vector3.up * 1.7f, Hud.Gold);
                Hud.Say(who + ": " + (quality > 0.85f ? "\"Perfect!\"" : quality > 0.5f ? "\"Thanks!\"" : "\"...it's fine.\"") + (tip > 0 ? "  +$" + tip + " tip" : ""), Hud.Mint, 1.8f);
                yield return Wait(1.0f);
            }
            if (guest != null) Destroy(guest.gameObject);
            HustleEarn(pay + tips);
            Save.barShifts++; Save.barTips += tips;
            barShift = false;
            You.Place(Club.Bar.Stand, 270);
            Toast("Shift over: " + served + " drinks, $" + pay + " wages + $" + tips + " in tips.");
        }
    }
}

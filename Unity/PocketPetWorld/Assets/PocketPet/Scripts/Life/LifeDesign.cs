using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Design life: design rooms for clients at the Nest & Nook design desk or online from your
    /// computer (a brief, then a dial for the style, the paint, the main piece, the rug, an accent
    /// and the light, and a 3D picture of the finished room with the client's stars), and plan
    /// parties and weddings in Maple Park or on the beach in Palm Shores. Nest & Nook and the
    /// Thread & Hem boutique can be bought like any business.
    public partial class Life
    {
        // ================= What a room can be =================

        class DzStyle { public string Name, Sub, Icon, Floor, Wood, Front, Accent, Top, Seat, Leg; public string[] Paints; }

        static readonly DzStyle[] DzStyles =
        {
            new DzStyle { Name = "Modern", Sub = "Clean lines, black and white, one bold piece", Icon = "office-building", Floor = "#B9B2A6", Wood = "#3A3D42", Front = "#2B2E33", Accent = "#C9A24A", Top = "#F2F2EF", Seat = "#4A4F57", Leg = "#1C1D20", Paints = new[] { "#EDEDEA", "#3A3D42", "#C9CCD1" } },
            new DzStyle { Name = "Boho", Sub = "Warm clay, plants, woven things everywhere", Icon = "potted-plant", Floor = "#B88A5E", Wood = "#9C6B43", Front = "#C9774E", Accent = "#D9A441", Top = "#EADBC4", Seat = "#C9774E", Leg = "#5A3E28", Paints = new[] { "#E8D3B9", "#C9774E", "#D9B48F" } },
            new DzStyle { Name = "Coastal", Sub = "Sea blues, sand and white linen", Icon = "beach-with-umbrella", Floor = "#D6C4A4", Wood = "#C9B69A", Front = "#EAF2F4", Accent = "#2F6F8F", Top = "#F7F5EF", Seat = "#9CC3D5", Leg = "#8C7C64", Paints = new[] { "#EAF2F4", "#9CC3D5", "#F3EBDD" } },
            new DzStyle { Name = "Farmhouse", Sub = "Sage, reclaimed wood and cozy checks", Icon = "house-with-garden", Floor = "#A07850", Wood = "#7A5A3A", Front = "#EFE9DD", Accent = "#3A332B", Top = "#D8C7A9", Seat = "#8FA88C", Leg = "#3A332B", Paints = new[] { "#F1ECE3", "#8FA88C", "#D8C7A9" } },
            new DzStyle { Name = "Mid-century", Sub = "Walnut, mustard and deep green", Icon = "chair", Floor = "#9A6A40", Wood = "#7A4E2C", Front = "#2F5D50", Accent = "#E9B44C", Top = "#EFE6D6", Seat = "#E9B44C", Leg = "#3A2616", Paints = new[] { "#2F5D50", "#EFE6D6", "#E9B44C" } },
            new DzStyle { Name = "Glam", Sub = "Velvet, gold and a little sparkle", Icon = "gem-stone", Floor = "#E4DDD6", Wood = "#1E1E1F", Front = "#1E1E1F", Accent = "#C9A24A", Top = "#F5F0EC", Seat = "#E8C5C1", Leg = "#C9A24A", Paints = new[] { "#F3E9E6", "#1E1E1F", "#E8C5C1" } },
        };

        static readonly (string name, string hex)[] DzPaints =
        {
            ("Gallery white", "#EDEDEA"), ("Charcoal", "#3A3D42"), ("Fog", "#C9CCD1"), ("Sand", "#E8D3B9"), ("Terracotta", "#C9774E"), ("Seafoam", "#9CC3D5"),
            ("Linen", "#F3EBDD"), ("Sage", "#8FA88C"), ("Forest", "#2F5D50"), ("Mustard", "#E9B44C"), ("Blush", "#E8C5C1"), ("Ink", "#1E1E1F"), ("Camel", "#D9B48F"), ("Sea mist", "#EAF2F4"), ("Cream", "#F1ECE3"), ("Oat", "#D8C7A9"), ("Ivory", "#EFE6D6"), ("Shell pink", "#F3E9E6"),
        };

        static readonly (string name, string hex)[] DzRugs =
        {
            ("Cream wool", "#EFE6D6"), ("Jute", "#C9A877"), ("Navy stripe", "#2F4A6E"), ("Rust kilim", "#B5532F"), ("Sage flatweave", "#9DB59A"), ("Blush shag", "#E8C5C1"), ("Charcoal", "#4A4F57"),
        };

        class DzPiece { public string Name, Maker, Sub; public Vector3 Size; public int Price; public int[] Fits; }

        class DzRoomKind { public string Name, Icon; public DzPiece[] Pieces; }

        static readonly DzRoomKind[] DzRooms =
        {
            new DzRoomKind { Name = "Living room", Icon = "couch-and-lamp", Pieces = new[]
            {
                new DzPiece { Name = "Classic sofa", Maker = "loungeSofa", Sub = "Three seats, deep cushions", Size = new Vector3(2.1f, 0.85f, 0.92f), Price = 1400, Fits = new[] { 1, 2, 3 } },
                new DzPiece { Name = "Long sofa", Maker = "loungeSofaLong", Sub = "A low, long statement sofa", Size = new Vector3(2.8f, 0.78f, 0.95f), Price = 2600, Fits = new[] { 0, 4, 5 } },
                new DzPiece { Name = "Reading chairs", Maker = "loungeDesignChair", Sub = "A pair of armchairs, cheaper and cozy", Size = new Vector3(0.85f, 0.9f, 0.85f), Price = 900, Fits = new[] { 1, 3, 4 } },
                new DzPiece { Name = "Loveseat", Maker = "loungeChair", Sub = "Two seats for a small room", Size = new Vector3(1.5f, 0.82f, 0.88f), Price = 800, Fits = new[] { 2, 3, 5 } },
            } },
            new DzRoomKind { Name = "Bedroom", Icon = "bed", Pieces = new[]
            {
                new DzPiece { Name = "King bed", Maker = "bedDouble", Sub = "Upholstered headboard, plush bedding", Size = new Vector3(1.95f, 1.05f, 2.15f), Price = 2200, Fits = new[] { 0, 2, 5 } },
                new DzPiece { Name = "Queen bed", Maker = "bedDouble", Sub = "Simple frame, linen bedding", Size = new Vector3(1.6f, 0.95f, 2.05f), Price = 1300, Fits = new[] { 1, 3, 4 } },
                new DzPiece { Name = "Twin bed", Maker = "bedSingle", Sub = "For a guest room or a kid", Size = new Vector3(1.05f, 0.9f, 2.0f), Price = 600, Fits = new[] { 2, 3 } },
                new DzPiece { Name = "Dresser", Maker = "cabinetBedDrawer", Sub = "Six drawers, solid wood", Size = new Vector3(1.4f, 0.85f, 0.5f), Price = 900, Fits = new[] { 3, 4 } },
            } },
            new DzRoomKind { Name = "Home office", Icon = "desktop-computer", Pieces = new[]
            {
                new DzPiece { Name = "Writing desk", Maker = "desk", Sub = "Solid top, two drawers", Size = new Vector3(1.5f, 0.76f, 0.75f), Price = 700, Fits = new[] { 3, 4 } },
                new DzPiece { Name = "Corner desk", Maker = "deskCorner", Sub = "Room for two screens", Size = new Vector3(1.9f, 0.76f, 0.9f), Price = 1100, Fits = new[] { 0, 2 } },
                new DzPiece { Name = "Bookcase wall", Maker = "bookcaseOpen", Sub = "Floor-to-ceiling books", Size = new Vector3(2.2f, 2.2f, 0.42f), Price = 1500, Fits = new[] { 1, 3, 4, 5 } },
                new DzPiece { Name = "Glass desk", Maker = "tableGlass", Sub = "Light and airy", Size = new Vector3(1.5f, 0.76f, 0.8f), Price = 1300, Fits = new[] { 0, 5 } },
            } },
            new DzRoomKind { Name = "Dining room", Icon = "fork-and-knife-with-plate", Pieces = new[]
            {
                new DzPiece { Name = "Farm table", Maker = "table", Sub = "Seats eight, reclaimed oak", Size = new Vector3(2.2f, 0.76f, 1.0f), Price = 1600, Fits = new[] { 1, 3 } },
                new DzPiece { Name = "Round table", Maker = "tableRound", Sub = "Pedestal base, seats four", Size = new Vector3(1.25f, 0.76f, 1.25f), Price = 900, Fits = new[] { 2, 4 } },
                new DzPiece { Name = "Glass table", Maker = "tableGlass", Sub = "Brass legs, glass top", Size = new Vector3(1.9f, 0.76f, 0.95f), Price = 2100, Fits = new[] { 0, 5 } },
                new DzPiece { Name = "Dressed table", Maker = "tableCloth", Sub = "Linen cloth, set for a dinner party", Size = new Vector3(1.9f, 0.76f, 0.95f), Price = 1200, Fits = new[] { 3, 5 } },
            } },
        };

        static readonly DzPiece[] DzAccents =
        {
            new DzPiece { Name = "Big plant", Maker = "pottedPlant", Sub = "A fiddle-leaf fig", Size = new Vector3(0.6f, 1.6f, 0.6f), Price = 120, Fits = new[] { 1, 2, 3 } },
            new DzPiece { Name = "Floor lamp", Maker = "lampRoundFloor", Sub = "A globe on a brass stem", Size = new Vector3(0.42f, 1.6f, 0.42f), Price = 260, Fits = new[] { 0, 4, 5 } },
            new DzPiece { Name = "Low shelf", Maker = "bookcaseOpenLow", Sub = "Books, vases and a record player", Size = new Vector3(1.1f, 0.9f, 0.38f), Price = 380, Fits = new[] { 3, 4 } },
            new DzPiece { Name = "Sculpture", Maker = "sculpture", Sub = "A gallery piece on a plinth", Size = new Vector3(0.5f, 1.4f, 0.5f), Price = 900, Fits = new[] { 0, 5 } },
            new DzPiece { Name = "Hanging plants", Maker = "hangingPlant", Sub = "Trailing pothos in macrame", Size = new Vector3(0.5f, 0.9f, 0.5f), Price = 90, Fits = new[] { 1, 2 } },
            new DzPiece { Name = "Fireplace", Maker = "fireplace", Sub = "A real wood fire. The wow piece", Size = new Vector3(1.5f, 1.2f, 0.45f), Price = 3200, Fits = new[] { 3, 4, 5 } },
        };

        static readonly (string name, string icon, string sub, int[] fits)[] DzLights =
        {
            ("Warm lamps", "light-bulb", "Table lamps on low, golden and soft", new[] { 1, 3, 4 }),
            ("Candles", "candle", "A cluster of candles for evenings", new[] { 1, 5 }),
            ("Natural light", "sun", "Sheer curtains, bright and fresh", new[] { 0, 2, 3 }),
            ("Chandelier", "mirror-ball", "A crystal chandelier overhead", new[] { 5, 0 }),
        };

        static readonly string[] DzClients = { "Priya Shah", "Marcus Bell", "Hannah Ortiz", "The Nguyens", "Grace Holloway", "Dev Kapoor", "Lena Fischer", "The Abernathys", "Theo Grant", "Rosa Delgado", "Yuki Tanaka", "Jordan Pike" };
        static readonly string[] DzWhys =
        {
            "We just moved in and nothing matches.", "I want it to feel like a hotel.", "My partner and I can't agree. Help!", "We're selling the house and need it to show well.",
            "I work from home and I'm going stir-crazy.", "Our first place together!", "My mother-in-law visits next week.", "I want it in a magazine.",
        };

        /// One client's job: who, which room, the look they want and what they'll spend.
        class DzGig { public string Client, Why; public int Room, Wish, Budget, Fee, Seed; public bool Online; }

        /// What you've picked so far.
        class DzPlan { public DzGig Gig; public int Style = -1, Paint = -1, Piece = -1, Rug = -1, Accent = -1, Light = -1; public int Spent; }

        DzPlan dzPlan;
        float dzOfferClock;
        Thing designDesk;

        int DesignLevel => Mathf.Min(6, Save.designJobs / 4);
        float DesignRating => Save.designJobs == 0 ? 0 : Save.designStarsX2 / (2f * Save.designJobs);

        void SetUpDesign()
        {
            var pc = Home.Things.Find(t => t.Id == "computer");
            pc?.Add(new Act { Name = "Design a room online (Nest & Nook)", Minutes = 0, Line = "Let's see who needs a room.", Blocked = s => !s.designOn ? "Join Nest & Nook as a designer first (Hustles app)" : null, OnDone = l => l.OfferGig(true) });
        }

        /// Nest & Nook's own stations: the design desk and the paint chips.
        void DressDesignRoom(Workplace r, BizDef d)
        {
            if (d.Id == "nestnook")
            {
                if (r.St.TryGetValue("design", out var desk))
                {
                    designDesk = desk;
                    desk.Add(new Act { Name = "Join as a designer", Minutes = 0, Line = "I'd love to design here.", Blocked = s => s.designOn ? "You're on the team" : null, OnDone = l => l.JoinDesign() });
                    desk.Add(new Act { Name = "Meet a design client", Minutes = 0, Line = "Come sit, tell me about the room.", Blocked = s => !s.designOn ? "Join as a designer first" : null, OnDone = l => l.OfferGig(false) });
                    desk.Add(new Act { Name = "Plan an event", Minutes = 0, Line = "Let's throw a party.", Blocked = s => !s.designOn ? "Join as a designer first" : s.designJobs < 3 ? "Events open after 3 design jobs (" + s.designJobs + " done)" : s.designEvent >= 0 ? "You already have an event booked" : null, OnDone = l => l.OfferEvent() });
                    desk.Add(new Act { Name = "My portfolio", Minutes = 0, OnDone = l => l.OpenPortfolio() });
                }
                if (r.St.TryGetValue("swatches", out var chips))
                    chips.Add(new Act { Name = "Browse the paint chips", Minutes = 5, Main = Need.Fun, Gain = 30, Trains = Skill.Creativity, Xp = 40, Anim = "pickup", Loop = false, Line = "Ooh, this green.", Done = "Two hundred whites, and they're all different." });
            }
            if (d.Id == "threadhem" && r.St.TryGetValue("buy", out var rails))
                rails.Add(new Act { Name = "Try on new clothes", Minutes = 0, Line = "Let me see what fits.", OnDone = l => l.OpenWardrobe() });
        }

        void JoinDesign()
        {
            Save.designOn = true;
            Sfx("jingle_skill", 0.5f);
            Burst(You.Head, Hud.Mint);
            Toast("Margot: \"Welcome to Nest & Nook! Meet clients at this desk, or take them online from your computer at home.\"");
            Save.Write();
        }

        // ================= A design job =================

        DzGig MakeGig(bool online)
        {
            int seed = Save.day * 31 + Save.designJobs * 7 + (online ? 3 : 0);
            var r = new System.Random(seed);
            int lvl = DesignLevel;
            var g = new DzGig
            {
                Client = DzClients[r.Next(DzClients.Length)], Why = DzWhys[r.Next(DzWhys.Length)],
                Room = r.Next(DzRooms.Length), Wish = r.Next(DzStyles.Length), Online = online, Seed = seed,
            };
            g.Budget = (int)Math.Round((2200 + lvl * 1400 + r.Next(0, 1400)) / 100.0) * 100;
            g.Fee = Mathf.RoundToInt((180 + lvl * 260 + r.Next(0, 80)) * (online ? 0.8f : 1f) / 10f) * 10;
            if (Save.designJobs >= 30 && r.Next(4) == 0) { g.Client = "A celebrity client"; g.Why = "Discreet, please. And make it stunning."; g.Fee *= 2; g.Budget *= 2; }
            return g;
        }

        void OfferGig(bool online)
        {
            var g = MakeGig(online);
            Hud.OpenModal("Design client", new Vector2(1180, 640), out var body);
            // The client, the room and the look they want, as pictures.
            int body0 = g.Seed % Avatar.Bodies.Length;
            var face = Ui.Panel("Face", body, new Color(1, 1, 1, 0.06f), false, 2f);
            Ui.Place(face.rectTransform, TopLeft, TopLeft, new Vector2(0, 0), new Vector2(300, 360));
            Photo.Into(face.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(290, 350), "dzclient" + body0 + "-" + (g.Seed % 6), new Color(0.86f, 0.83f, 0.78f), p =>
            {
                var a = Avatar.Spawn(p, Avatar.Bodies[body0].model, g.Seed % 6, g.Seed % 8, g.Seed % 12, g.Seed % 8, g.Client);
                a.Play("idle", false, true);
                return a.gameObject;
            }, 180, 4, true);
            var nm = Ui.Label("Name", body, g.Client, 30, Color.white, true, TextAnchor.UpperLeft); Hud.Fit(nm, 18);
            Ui.Place(nm.rectTransform, TopLeft, TopLeft, new Vector2(330, 0), new Vector2(800, 40));
            var why = Ui.Label("Why", body, "\"" + g.Why + "\"", 22, new Color(1, 1, 1, 0.8f), false, TextAnchor.UpperLeft); Hud.Fit(why, 14);
            Ui.Place(why.rectTransform, TopLeft, TopLeft, new Vector2(330, -46), new Vector2(800, 60));
            var room = DzRooms[g.Room]; var wish = DzStyles[g.Wish];
            PicStat(body, new Vector2(330, -120), new Vector2(190, 170), room.Icon, room.Name, "The room");
            PicStat(body, new Vector2(536, -120), new Vector2(190, 170), wish.Icon, wish.Name, "The look they love");
            PicStat(body, new Vector2(742, -120), new Vector2(190, 170), "money-bag", "$" + g.Budget.ToString("N0"), "Furniture budget");
            PicStat(body, new Vector2(948, -120), new Vector2(190, 170), "dollar-banknote", "$" + g.Fee.ToString("N0"), "Your design fee", Hud.Gold);
            // Their style's three paints, so you can see what they mean.
            for (int i = 0; i < wish.Paints.Length; i++)
            {
                var chip = Ui.Panel("Paint", body, Shapes.Hex(wish.Paints[i]), false, 2f); chip.raycastTarget = false;
                Ui.Place(chip.rectTransform, TopLeft, TopLeft, new Vector2(536 + i * 64, -306), new Vector2(56, 56));
            }
            var hint = Ui.Label("Hint", body, "Match the look they love, stay in budget and every piece that suits the style earns a star. You keep 10% of the furniture as commission." + (g.Online ? " Online jobs pay a little less." : ""), 18, Hud.Muted, false, TextAnchor.UpperLeft); Hud.Fit(hint, 12);
            Ui.Place(hint.rectTransform, TopLeft, TopLeft, new Vector2(330, -376), new Vector2(800, 70));
            var go = Hud.Pill(body, "Start designing", Hud.Mint, new Color(0.05f, 0.1f, 0.08f), 26, () => { Hud.CloseModal(); dzPlan = new DzPlan { Gig = g }; DzStyleDial(); });
            Ui.Place((RectTransform)go.transform, TopLeft, TopLeft, new Vector2(330, -470), new Vector2(340, 72));
            var no = Hud.Pill(body, "Not this one", new Color(1, 1, 1, 0.14f), Color.white, 22, () => Hud.CloseModal());
            Ui.Place((RectTransform)no.transform, TopLeft, TopLeft, new Vector2(690, -470), new Vector2(240, 72));
        }

        string DzBudgetLine => dzPlan == null ? "" : "Spent $" + dzPlan.Spent.ToString("N0") + " of $" + dzPlan.Gig.Budget.ToString("N0");

        void DzStyleDial()
        {
            var items = new List<RadialDial.Item>();
            for (int i = 0; i < DzStyles.Length; i++)
            {
                int k = i; var s = DzStyles[i];
                items.Add(new RadialDial.Item { Label = s.Name, Sub = s.Sub, Icon = s.Icon, Tint = Shapes.Hex(s.Seat), Pick = () => { dzPlan.Style = k; DzPaintDial(); } });
            }
            Hud.OpenDial("The style", items, new RadialDial.Options { Icon = "artist-palette", MustPick = true, Text = dzPlan.Gig.Client + " loves " + DzStyles[dzPlan.Gig.Wish].Name.ToLower() + ". Pick the style for the " + DzRooms[dzPlan.Gig.Room].Name.ToLower() + "." });
        }

        void DzPaintDial()
        {
            var items = new List<RadialDial.Item>();
            var st = DzStyles[dzPlan.Style];
            foreach (var i in DzPick(DzPaints.Length, 8, st.Paints, h => DzPaints[h].hex))
            {
                int k = i; var p = DzPaints[i];
                items.Add(new RadialDial.Item { Label = p.name, Swatch = Shapes.Hex(p.hex), Sub = Array.IndexOf(st.Paints, p.hex) >= 0 ? "A " + st.Name.ToLower() + " color" : "Bold choice", Tag = "$180", Pick = () => { dzPlan.Paint = k; dzPlan.Spent += 180; DzPieceDial(); } });
            }
            Hud.OpenDial("The walls", items, new RadialDial.Options { Icon = "paintbrush", MustPick = true, Text = "Paint for the walls. " + DzBudgetLine });
        }

        /// Up to n of the options, always with the ones that suit the style among them.
        static List<int> DzPick(int count, int n, string[] good, Func<int, string> hex)
        {
            var list = new List<int>();
            for (int i = 0; i < count; i++) if (Array.IndexOf(good, hex(i)) >= 0) list.Add(i);
            for (int i = 0; i < count && list.Count < n; i++) if (!list.Contains(i)) list.Add(i);
            list.Sort();
            return list;
        }

        void DzPieceDial()
        {
            var items = new List<RadialDial.Item>();
            var room = DzRooms[dzPlan.Gig.Room];
            var st = DzStyles[dzPlan.Style];
            foreach (var pc in room.Pieces)
            {
                var piece = pc;
                items.Add(new RadialDial.Item
                {
                    Label = piece.Name, Sub = piece.Sub, Tag = "$" + piece.Price.ToString("N0"),
                    Model = p => DzStyled(st, () => Town.Fit.Make(p, piece.Maker, Vector3.zero, 0, piece.Size, 1)), ModelKey = "dz-" + piece.Maker + piece.Size.x + st.Name,
                    Pick = () => { dzPlan.Piece = Array.IndexOf(room.Pieces, piece); dzPlan.Spent += piece.Price; DzRugDial(); },
                });
            }
            Hud.OpenDial("The main piece", items, new RadialDial.Options { Icon = room.Icon, MustPick = true, Confirm = true, Text = "In " + st.Name.ToLower() + " colors. " + DzBudgetLine });
        }

        /// Builds a piece in a style's colors.
        static GameObject DzStyled(DzStyle st, Func<GameObject> make)
        {
            var keep = Town.Fit.Look;
            Town.Fit.Look = new Town.Decor { Wood = st.Wood, Front = st.Front, Accent = st.Accent, Top = st.Top, Seat = st.Seat, Leg = st.Leg, Fill = 1, Stock = new[] { st.Accent, st.Seat, st.Top, st.Front } };
            try { return make(); }
            finally { Town.Fit.Look = keep; }
        }

        void DzRugDial()
        {
            var items = new List<RadialDial.Item>();
            for (int i = 0; i < DzRugs.Length; i++)
            {
                int k = i; var r = DzRugs[i];
                int price = 240 + i * 60;
                items.Add(new RadialDial.Item { Label = r.name, Swatch = Shapes.Hex(r.hex), Tag = "$" + price, Pick = () => { dzPlan.Rug = k; dzPlan.Spent += price; DzAccentDial(); } });
            }
            Hud.OpenDial("The rug", items, new RadialDial.Options { Icon = "couch-and-lamp", MustPick = true, Text = "A rug pulls the room together. " + DzBudgetLine });
        }

        void DzAccentDial()
        {
            var items = new List<RadialDial.Item>();
            var st = DzStyles[dzPlan.Style];
            for (int i = 0; i < DzAccents.Length; i++)
            {
                int k = i; var a = DzAccents[i];
                items.Add(new RadialDial.Item
                {
                    Label = a.Name, Sub = a.Sub, Tag = "$" + a.Price.ToString("N0"),
                    Model = p => DzStyled(st, () => Town.Fit.Make(p, a.Maker, Vector3.zero, 0, a.Size, 1)), ModelKey = "dz-" + a.Maker + st.Name,
                    Pick = () => { dzPlan.Accent = k; dzPlan.Spent += a.Price; DzLightDial(); },
                });
            }
            Hud.OpenDial("An accent", items, new RadialDial.Options { Icon = "sparkles", MustPick = true, Confirm = true, Text = "One piece people notice. " + DzBudgetLine });
        }

        void DzLightDial()
        {
            var items = new List<RadialDial.Item>();
            for (int i = 0; i < DzLights.Length; i++)
            {
                int k = i; var l = DzLights[i];
                int price = new[] { 220, 80, 300, 1400 }[i];
                items.Add(new RadialDial.Item { Label = l.name, Icon = l.icon, Sub = l.sub, Tag = "$" + price.ToString("N0"), Pick = () => { dzPlan.Light = k; dzPlan.Spent += price; StartCoroutine(DzReveal()); } });
            }
            Hud.OpenDial("The light", items, new RadialDial.Options { Icon = "light-bulb", MustPick = true, Text = "Last touch. " + DzBudgetLine });
        }

        float DzStars(DzPlan p)
        {
            var g = p.Gig;
            var st = DzStyles[p.Style];
            float s = 2.2f + (p.Style == g.Wish ? 1.0f : 0.15f);
            if (Array.IndexOf(DzStyles[g.Wish].Paints, DzPaints[p.Paint].hex) >= 0) s += 0.45f;
            if (Array.IndexOf(DzRooms[g.Room].Pieces[p.Piece].Fits, g.Wish) >= 0) s += 0.45f;
            if (Array.IndexOf(DzAccents[p.Accent].Fits, g.Wish) >= 0) s += 0.35f;
            if (Array.IndexOf(DzLights[p.Light].fits, g.Wish) >= 0) s += 0.3f;
            if (Array.IndexOf(st.Paints, DzPaints[p.Paint].hex) >= 0 && p.Style != g.Wish) s += 0.15f;
            s += SkillLevel(Skill.Creativity) * 0.05f;
            if (p.Spent > g.Budget) s -= Mathf.Min(1.6f, (p.Spent - g.Budget) / (float)g.Budget * 3f);
            s += (float)(new System.Random(g.Seed).NextDouble() * 0.4 - 0.2);
            return Mathf.Clamp(Mathf.Round(s * 2) / 2f, 1, 5);
        }

        IEnumerator DzReveal()
        {
            var p = dzPlan;
            if (p == null) yield break;
            You.Hands.Set(PocketPet.Gesture.Kind.Type);
            Sfx("ui_open_002", 0.5f);
            yield return new WaitForSecondsRealtime(0.3f);
            You.Hands.Set(PocketPet.Gesture.Kind.None);
            float stars = DzStars(p);
            var g = p.Gig;
            int fee = Mathf.RoundToInt(g.Fee * (0.5f + stars / 10f));
            int commission = Mathf.RoundToInt(Mathf.Min(p.Spent, g.Budget) * 0.1f);
            int tip = stars >= 4.5f ? Mathf.RoundToInt(g.Fee * 0.2f) : 0;
            int pay = fee + commission + tip;
            Save.designJobs++;
            Save.designStarsX2 += Mathf.RoundToInt(stars * 2);
            Save.designEarned += pay;
            Save.designBook.Add(string.Join("|", g.Room, p.Style, p.Paint, p.Piece, p.Rug, p.Accent, p.Light, Mathf.RoundToInt(stars * 2), g.Client));
            while (Save.designBook.Count > 24) Save.designBook.RemoveAt(0);
            HustleEarn(pay);
            GainXp(Skill.Creativity, 120 + stars * 30);
            Save.needs[(int)Need.Fun] = Mathf.Min(100, Save.needs[(int)Need.Fun] + 12);
            if (stars >= 4.5f) { Burst(You.Head, Hud.Gold); Sfx("jingle_skill", 0.6f); }
            DzShowRoom(p, stars, fee, commission, tip);
            if (Save.designJobs == 3) Notify("dz-events", "Margot", "\"Clients keep asking if we do parties. Want to plan events? Ask me at the design desk.\"", "Got it", () => { }, 6);
            dzPlan = null;
            Save.Write();
        }

        void DzShowRoom(DzPlan p, float stars, int fee, int commission, int tip)
        {
            var g = p.Gig;
            Hud.OpenModal(g.Client + "'s " + DzRooms[g.Room].Name.ToLower(), new Vector2(1260, 660), out var body);
            var frame = Ui.Panel("Frame", body, Color.white, false, 2f);
            Ui.Place(frame.rectTransform, TopLeft, TopLeft, Vector2.zero, new Vector2(640, 480));
            Photo.Into(frame.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(628, 468), DzKey(p), Shapes.Hex("#F4EFE7"), t => BuildRoomPicture(t, p), -24, 14);
            // Stars.
            for (int i = 0; i < 5; i++)
            {
                float fill = Mathf.Clamp01(stars - i);
                var img = Hud.Art(body, ActIcons.Art("star"), new Vector2(0, 0), 46);
                Ui.Place(img.rectTransform, TopLeft, TopLeft, new Vector2(680 + i * 52, -8), new Vector2(46, 46));
                img.color = fill >= 1 ? Hud.Gold : fill > 0 ? new Color(1, 0.85f, 0.4f, 0.65f) : new Color(1, 1, 1, 0.18f);
            }
            string quote = stars >= 4.5f ? "\"I'm speechless. I'm sending this to everyone.\"" : stars >= 3.5f ? "\"I love it. It finally feels like us.\"" : stars >= 2.5f ? "\"It's nice. Not quite what I pictured.\"" : "\"Hm. This isn't really my style.\"";
            if (p.Spent > g.Budget) quote += " \"...and it was over budget.\"";
            var q = Ui.Label("Quote", body, quote, 22, Color.white, false, TextAnchor.UpperLeft); Hud.Fit(q, 14);
            Ui.Place(q.rectTransform, TopLeft, TopLeft, new Vector2(680, -66), new Vector2(540, 80));
            PicStat(body, new Vector2(680, -160), new Vector2(170, 150), "dollar-banknote", "$" + fee.ToString("N0"), "Design fee", Hud.Gold);
            PicStat(body, new Vector2(860, -160), new Vector2(170, 150), "couch-and-lamp", "$" + commission.ToString("N0"), "Commission");
            PicStat(body, new Vector2(1040, -160), new Vector2(170, 150), "wrapped-gift", tip > 0 ? "$" + tip.ToString("N0") : "-", "Tip");
            PicStat(body, new Vector2(680, -322), new Vector2(170, 150), "money-bag", "$" + p.Spent.ToString("N0"), "Spent of $" + g.Budget.ToString("N0"), p.Spent > g.Budget ? new Color(1, 0.5f, 0.45f) : (Color?)null);
            PicStat(body, new Vector2(860, -322), new Vector2(170, 150), DzStyles[p.Style].Icon, DzStyles[p.Style].Name, p.Style == g.Wish ? "The look they love" : "Not their pick");
            PicStat(body, new Vector2(1040, -322), new Vector2(170, 150), "star", DesignRating.ToString("0.0"), Save.designJobs + " rooms done");
            var done = Hud.Pill(body, "Done", Hud.Mint, new Color(0.05f, 0.1f, 0.08f), 26, () => Hud.CloseModal());
            Ui.Place((RectTransform)done.transform, TopLeft, TopLeft, new Vector2(680, -500), new Vector2(240, 70));
            var post = Hud.Pill(body, "Post it on Glimmer", new Color(1, 1, 1, 0.14f), Color.white, 22, () =>
            {
                Hud.CloseModal();
                if (!Save.glimOn) { Toast("Open the Glimmer app first to post."); return; }
                int gain = Mathf.RoundToInt((40 + stars * 30) * (1 + Save.glimFollowers / 4000f));
                Save.glimFollowers += gain; Save.glimPosts++;
                Toast("Your before-and-after got " + (gain * 6).ToString("N0") + " likes and " + gain.ToString("N0") + " new followers.");
            });
            Ui.Place((RectTransform)post.transform, TopLeft, TopLeft, new Vector2(940, -500), new Vector2(280, 70));
        }

        static string DzKey(DzPlan p) => "dzroom" + p.Gig.Room + "-" + p.Style + "-" + p.Paint + "-" + p.Piece + "-" + p.Rug + "-" + p.Accent + "-" + p.Light;

        /// The finished room, as a corner set: two painted walls, the floor, the rug, the piece,
        /// the accent and the light, all in the style's colors.
        static GameObject BuildRoomPicture(Transform parent, DzPlan p)
        {
            var root = new GameObject("Room").transform;
            root.SetParent(parent, false);
            var st = DzStyles[p.Style];
            var paint = Shapes.Mat(Shapes.Hex(DzPaints[p.Paint].hex), 0.12f);
            var trim = Shapes.Mat(Shapes.Hex("#F6F2EA"), 0.3f);
            Shapes.Box(root, new Vector3(0, -0.04f, 0), new Vector3(5.2f, 0.08f, 4.2f), Shapes.Mat(Shapes.Hex(st.Floor), 0.45f), "Floor");
            for (int i = -6; i <= 6; i++) Shapes.Box(root, new Vector3(i * 0.4f, 0.002f, 0), new Vector3(0.012f, 0.004f, 4.2f), Shapes.Mat(Shapes.Hex(st.Floor) * 0.85f, 0.3f), "Seam");
            Shapes.Box(root, new Vector3(0, 1.45f, 2.05f), new Vector3(5.2f, 2.9f, 0.1f), paint, "Back wall");
            Shapes.Box(root, new Vector3(-2.55f, 1.45f, 0), new Vector3(0.1f, 2.9f, 4.2f), paint, "Side wall");
            Shapes.Box(root, new Vector3(0, 0.06f, 1.99f), new Vector3(5.2f, 0.12f, 0.03f), trim, "Baseboard");
            Shapes.Box(root, new Vector3(-2.49f, 0.06f, 0), new Vector3(0.03f, 0.12f, 4.2f), trim, "Baseboard");
            Shapes.Box(root, new Vector3(0.1f, 0.008f, 0.5f), new Vector3(3.0f, 0.016f, 2.0f), Shapes.Mat(Shapes.Hex(DzRugs[p.Rug].hex), 0.05f), "Rug");
            var room = DzRooms[p.Gig.Room];
            var piece = room.Pieces[p.Piece];
            DzStyled(st, () =>
            {
                float back = 2.0f - piece.Size.z / 2 - 0.05f;
                Town.Fit.Make(root, piece.Maker, new Vector3(0.1f, 0, back), 0, piece.Size, 1);
                if (piece.Maker == "loungeDesignChair") Town.Fit.Make(root, piece.Maker, new Vector3(1.2f, 0, back - 0.2f), -20, piece.Size, 2);
                // What goes with each room.
                switch (p.Gig.Room)
                {
                    case 0: Town.Fit.Make(root, "tableCoffee", new Vector3(0.1f, 0, 0.3f), 0, new Vector3(1.1f, 0.42f, 0.62f), 1); Town.Fit.Make(root, "sideTable", new Vector3(-1.5f, 0, 1.6f), 0, new Vector3(0.5f, 0.55f, 0.5f), 1); break;
                    case 1: foreach (int e in new[] { -1, 1 }) Town.Fit.Make(root, "sideTableDrawers", new Vector3(0.1f + e * (piece.Size.x / 2 + 0.4f), 0, 1.75f), 0, new Vector3(0.5f, 0.55f, 0.45f), 1); break;
                    case 2: Town.Fit.Make(root, "chairDesk", new Vector3(0.1f, 0, back - 0.75f), 180, new Vector3(0.6f, 1.0f, 0.6f), 1); Town.Fit.Make(root, "laptop", new Vector3(0.1f, Mathf.Min(0.77f, piece.Size.y), back), 0, new Vector3(0.38f, 0.24f, 0.28f), 1); break;
                    case 3:
                        for (int i = 0; i < 4; i++)
                        {
                            float a = i * 90; var at = new Vector3(0.1f, 0, back) + Quaternion.Euler(0, a, 0) * new Vector3(0, 0, Mathf.Max(piece.Size.x, piece.Size.z) * 0.5f + 0.35f);
                            if (at.z > 1.9f) continue;
                            Town.Fit.Make(root, "chairCushion", at, a + 180, new Vector3(0.48f, 0.9f, 0.5f), 1);
                        }
                        break;
                }
                var acc = DzAccents[p.Accent];
                Town.Fit.Make(root, acc.Maker, acc.Maker == "fireplace" ? new Vector3(-2.27f, 0, 0.4f) : new Vector3(-1.85f, acc.Maker == "hangingPlant" ? 1.7f : 0, 1.4f), acc.Maker == "fireplace" ? 90 : 0, acc.Size, 1);
                switch (p.Light)
                {
                    case 0: Town.Fit.Make(root, "lampRoundTable", new Vector3(1.9f, 0.55f, 1.7f), 0, new Vector3(0.3f, 0.45f, 0.3f), 1); Town.Fit.Make(root, "sideTable", new Vector3(1.9f, 0, 1.7f), 0, new Vector3(0.45f, 0.55f, 0.45f), 2); break;
                    case 1: Town.Fit.Make(root, "candles", new Vector3(1.9f, 0, 1.6f), 0, new Vector3(0.5f, 0.5f, 0.4f), 1); break;
                    case 2:
                        Shapes.Box(root, new Vector3(-2.49f, 1.55f, -0.9f), new Vector3(0.02f, 1.6f, 1.2f), Shapes.Glow(Shapes.Hex("#EAF4FF")), "Window");
                        Shapes.Box(root, new Vector3(-2.46f, 1.5f, -0.25f), new Vector3(0.03f, 2.2f, 0.4f), Shapes.Mat(Shapes.Hex("#FFFFFF"), 0.05f), "Sheer");
                        break;
                    case 3: Town.Fit.Make(root, "chandelier", new Vector3(0.1f, 2.15f, 0.5f), 0, new Vector3(0.9f, 0.7f, 0.9f), 1); break;
                }
                // Two frames on the wall over the piece.
                foreach (int e in new[] { -1, 1 })
                {
                    Shapes.Box(root, new Vector3(0.1f + e * 0.45f, 1.95f, 1.98f), new Vector3(0.62f, 0.8f, 0.04f), Shapes.Mat(Shapes.Hex(st.Leg), 0.3f), "Frame");
                    Shapes.Box(root, new Vector3(0.1f + e * 0.45f, 1.95f, 1.955f), new Vector3(0.5f, 0.68f, 0.01f), Shapes.Mat(Shapes.Hex(e < 0 ? st.Accent : st.Seat), 0.1f), "Print");
                }
                return null;
            });
            return root.gameObject;
        }

        void OpenPortfolio()
        {
            Hud.OpenModal("My portfolio", new Vector2(1300, 680), out var body);
            PicStat(body, new Vector2(0, 0), new Vector2(190, 160), "couch-and-lamp", Save.designJobs.ToString(), "Rooms designed");
            PicStat(body, new Vector2(0, -170), new Vector2(190, 160), "star", DesignRating.ToString("0.0"), "Average stars", Hud.Gold);
            PicStat(body, new Vector2(0, -340), new Vector2(190, 160), "party-popper", Save.designEvents.ToString(), "Events");
            PicStat(body, new Vector2(0, -510), new Vector2(190, 160), "money-bag", "$" + (Save.designEarned + Save.designEventEarned).ToString("N0"), "Earned");
            int n = 0;
            for (int i = Save.designBook.Count - 1; i >= 0 && n < 8; i--, n++)
            {
                var f = Save.designBook[i].Split('|');
                if (f.Length < 9) continue;
                var p = new DzPlan { Gig = new DzGig { Room = int.Parse(f[0]), Client = f[8] }, Style = int.Parse(f[1]), Paint = int.Parse(f[2]), Piece = int.Parse(f[3]), Rug = int.Parse(f[4]), Accent = int.Parse(f[5]), Light = int.Parse(f[6]) };
                float x = 220 + (n % 4) * 268, y = -(n / 4) * 330;
                var cell = Ui.Panel("Room", body, Color.white, false, 2f);
                Ui.Place(cell.rectTransform, TopLeft, TopLeft, new Vector2(x, y), new Vector2(256, 240));
                Photo.Into(cell.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(248, 232), DzKey(p), Shapes.Hex("#F4EFE7"), t => BuildRoomPicture(t, p), -24, 14);
                var cap = Ui.Label("Who", body, f[8] + "  ·  " + (int.Parse(f[7]) / 2f).ToString("0.#") + " ★", 17, Color.white, true, TextAnchor.UpperLeft); Hud.Fit(cap, 11);
                Ui.Place(cap.rectTransform, TopLeft, TopLeft, new Vector2(x, y - 248), new Vector2(256, 26));
                var kind = Ui.Label("Kind", body, DzStyles[p.Style].Name + " " + DzRooms[p.Gig.Room].Name.ToLower(), 15, Hud.Muted, false, TextAnchor.UpperLeft); Hud.Fit(kind, 10);
                Ui.Place(kind.rectTransform, TopLeft, TopLeft, new Vector2(x, y - 276), new Vector2(256, 24));
            }
            if (n == 0) { var none = Ui.Label("None", body, "Your rooms will hang here. Meet a client at the Nest & Nook design desk, or take one online from your computer.", 22, Hud.Muted, false, TextAnchor.UpperLeft); Ui.Place(none.rectTransform, TopLeft, TopLeft, new Vector2(220, 0), new Vector2(900, 120)); }
        }

        // ================= Ticking =================

        void DesignTick()
        {
            if (!Save.designOn || PartnerAround) return;
            EventTick();
            // A client asks online now and then in the daytime.
            float h = Save.minute / 60f;
            if (h < 9 || h >= 20 || dzPlan != null || Hud.Busy) return;
            dzOfferClock += Time.deltaTime;
            if (dzOfferClock < 150) return;
            dzOfferClock = 0;
            if (UnityEngine.Random.value > 0.5f) return;
            var g = MakeGig(true);
            Notify("dzgig" + Save.day + "_" + Save.minute, "Nest & Nook", g.Client + " wants a " + DzStyles[g.Wish].Name.ToLower() + " " + DzRooms[g.Room].Name.ToLower() + ". Fee $" + g.Fee.ToString("N0") + ".", "Design it", () => OfferGig(true), 6);
        }

        void DesignNewDay()
        {
            if (Save.designEvent >= 0 && Save.designEventDay < Save.day) MissedEvent();
        }

        // ================= The Hustles page =================

        const int DesignPage = 11;

        void DesignCards(RectTransform body)
        {
            string a = !Save.designOn
                ? "Design rooms for clients at Nest & Nook on Main Street, or online from your computer. Pick the style, the paint, the furniture and the light, and earn stars, fees and commission."
                : Save.designJobs + " rooms  ·  " + DesignRating.ToString("0.0") + " ★\nFees grow every 4 rooms (level " + (DesignLevel + 1) + ").\nEarned $" + Save.designEarned.ToString("N0") + ".";
            var aButtons = new List<(string, bool, Action)>();
            if (!Save.designOn) aButtons.Add(("Go to Nest & Nook", true, () => { Hud.CloseModal(); var s = Town.Site("nestnook"); if (s != null) SetWaypoint(s.Stand, "Nest & Nook"); }));
            else
            {
                aButtons.Add(("Take a client online", true, () => { Hud.CloseModal(); OfferGig(true); }));
                aButtons.Add(("My portfolio", true, () => { Hud.CloseModal(); OpenPortfolio(); }));
            }
            HustleCard(body, 0, "Interior design", "couch-and-lamp", "#5E7A5A", a, aButtons);

            string b = Save.designEvent >= 0 && Save.designEvent < DzEvents.Length
                ? "Booked: " + DzEvents[Save.designEvent].Name.ToLower() + " " + (Save.designEventDay == Save.day ? "today" : "tomorrow") + " at 5 PM, " + DzVenues[Save.designEventVenue].Name + "."
                : Save.designJobs < 3 ? "Plan birthdays, showers, company parties and weddings. Opens after 3 design jobs (" + Save.designJobs + " done)." : Save.designEvents + " events  ·  earned $" + Save.designEventEarned.ToString("N0") + "\nPlan one at the Nest & Nook design desk.";
            var bButtons = new List<(string, bool, Action)>();
            if (Save.designEvent >= 0) bButtons.Add(("Take me there", true, () => { Hud.CloseModal(); SetWaypoint(DzVenues[Save.designEventVenue].At, DzVenues[Save.designEventVenue].Name); }));
            else if (Save.designOn && Save.designJobs >= 3) bButtons.Add(("Plan an event", true, () => { Hud.CloseModal(); OfferEvent(); }));
            HustleCard(body, 1, "Event planning", "party-popper", "#C9707A", b, bButtons);

            var nest = Ceo.Def("nestnook"); var thread = Ceo.Def("threadhem");
            bool ownN = E.Get("nestnook") != null, ownT = E.Get("threadhem") != null;
            string c = "Own the shops: Nest & Nook Interiors $" + nest.Price.ToString("N0") + (ownN ? " (yours)" : "") + " and Thread & Hem boutique $" + thread.Price.ToString("N0") + (ownT ? " (yours)" : "") + ". Both clean money. Daily Grind Coffee is for sale in the Empire app too.";
            var cButtons = new List<(string, bool, Action)>
            {
                (ownN ? "Run Nest & Nook" : "See Nest & Nook", true, () => { Hud.CloseModal(); if (ownN) OpenCeo("nestnook"); else { var s = Town.Site("nestnook"); SetWaypoint(s.Stand, "Nest & Nook"); } }),
                (ownT ? "Run Thread & Hem" : "See Thread & Hem", true, () => { Hud.CloseModal(); if (ownT) OpenCeo("threadhem"); else { var s = Town.Site("threadhem"); SetWaypoint(s.Stand, "Thread & Hem"); } }),
            };
            HustleCard(body, 2, "Design shops", "dress", "#365A6E", c, cButtons);
        }
    }
}

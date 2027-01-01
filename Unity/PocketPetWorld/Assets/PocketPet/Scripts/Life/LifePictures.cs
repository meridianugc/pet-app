using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Pictures for places, companies and people who text you, plus the small picture
    /// pieces the map, Realty, the gun room and the Bank are built from.
    public partial class Life
    {
        static readonly Vector2 TopLeft = new Vector2(0, 1), Center = new Vector2(0.5f, 0.5f);

        static readonly Dictionary<string, string> PlacePics = new Dictionary<string, string>
        {
            { "Home", "house-with-garden" }, { "Your car", "automobile" }, { "Cedar Cottage", "house" }, { "Your cottage", "house" }, { "Your villa", "house-with-garden" },
            { "Your tower", "office-building" }, { "Your apartments", "cityscape" }, { "Your shops", "convenience-store" }, { "Halden Tower", "office-building" }, { "The Vantage", "cityscape" },
            { "Brightside Co.", "briefcase" }, { "Hearth Kitchen", "man-cook" }, { "Wrench & Co.", "mechanic" }, { "Maple Clinic", "stethoscope" }, { "Maple Police", "police-officer" }, { "Willow Pharmacy", "pill" },
            { "Army Recruiting", "military-medal" }, { "Camp Ironwood", "saluting-face" }, { "College", "graduation-cap" }, { "Police HQ", "police-car-light" }, { "City Hall", "classical-building" },
            { "Maple Park", "national-park" }, { "Pinline Lanes", "bowling" }, { "Club Nova", "mirror-ball" }, { "Gilded Lounge", "cocktail-glass" }, { "Sandline Dunes", "desert" }, { "Skyline Arena", "stadium" }, { "Redline Dragway", "racing-car" }, { "Sidewinder Drift Park", "racing-car" }, { "Fairway CC", "flag-in-hole" },
            { "Old shed", "derelict-house" }, { "Your turf", "crossed-flags" }, { "Sniper nest", "bullseye" }, { "Vipers", "crossed-swords" }, { "Night Owls", "crossed-swords" }, { "Iron Jacks", "crossed-swords" }, { "Vipers on your turf", "warning" }, { "The drop", "parachute" },
            { "Fresh Basket", "shopping-cart" }, { "Row Motors", "automobile" }, { "Skyline Garage", "automobile" }, { "Maple City Garage", "automobile" }, { "Pump & Go", "fuel-pump" }, { "Maple Outfitters", "handgun" }, { "Bean & Bloom", "hot-beverage" },
            { "Sudsy Car Wash", "sponge" }, { "Spin City Laundromat", "soap" }, { "Pressed Dry Cleaners", "necktie" }, { "Ruby Diner", "hamburger" }, { "Sharp Edge Barbers", "barber-pole" }, { "Iron & Ink Tattoo", "artist-palette" },
            { "Airport", "airplane" }, { "The Port", "ship" }, { "The Harbor", "anchor" }, { "Bay Bridge", "bridge-at-night" }, { "Coast Highway", "motorway" }, { "The Stack", "motorway" }, { "Ridge Tunnel", "railway-track" },
            { "Silver Bay", "cityscape" }, { "Silver River", "fishing-pole" }, { "Old Town", "classical-building" }, { "Financial District", "bank" }, { "Arena District", "stadium" }, { "The Hills", "house-with-garden" },
            { "Palm Shores", "beach-with-umbrella" }, { "Main Beach", "beach-with-umbrella" }, { "The Boardwalk", "ferris-wheel" }, { "Sunset Pier", "sunset" }, { "Pacific Plunge", "roller-coaster" }, { "Surf Town", "person-surfing" }, { "Swell Surf", "person-surfing" }, { "The Strip", "night-with-stars" }, { "Tiki Tide", "tropical-drink" }, { "Coastal Air Tours", "helicopter" }, { "Cliffside", "house-with-garden" },
            { "Pinecrest", "snow-capped-mountain" }, { "Pinecrest Pass summit", "snow-capped-mountain" }, { "Eagle Peak lookout", "snow-capped-mountain" }, { "Summit Ski Resort", "skis" }, { "Cabin Ridge", "wood" }, { "Pine Hollow Campground", "camping" }, { "Glamp Hollow", "camping" }, { "Bridal Veil Falls", "droplet" }, { "Ridgeline Lumber", "wood" }, { "Ranger station", "national-park" }, { "Ice rink and hot springs", "ice-skate" }, { "Mesa Airstrip", "airplane-arrival" },
        };

        static string CatPic(string cat) => cat switch { "All" => "world-map", "Home" => "house-with-garden", "Work" => "briefcase", "Shops" => "shopping-bags", "Fun" => "party-popper", "Hustle" => "money-bag", "Towers" => "office-building", "Now" => "bell", _ => "round-pushpin" };

        /// The picture for a spot on the map.
        static Sprite PlaceArt(string name, string cat)
        {
            if (PlacePics.TryGetValue(name, out var n)) return ActIcons.Art(n);
            if (name.StartsWith("Buyer")) return ActIcons.Art("handshake");
            if (cat == "Towers") return ActIcons.Art("office-building");
            return ActIcons.Art(ActIcons.Name(name) ?? CatPic(cat)) ?? ActIcons.Art("round-pushpin");
        }

        /// The picture for a company, from the business it's in.
        static Sprite FieldArt(string field) => ActIcons.Art(field switch
        {
            "Private equity" => "chart-increasing", "Law firm" => "balance-scale", "Software" => "desktop-computer", "Banking" => "bank", "Medical billing" => "hospital", "Logistics" => "delivery-truck",
            "Game studio" => "video-game", "Insurance" => "umbrella-with-rain-drops", "Ad agency" => "megaphone", "Architecture" => "building-construction", "Crypto exchange" => "coin", "Design studio" => "artist-palette",
            "Accounting" => "abacus", "Therapy practice" => "lotus", "AI startup" => "robot", "Recruiting" => "handshake", "Delivery startup" => "package", "Travel agency" => "airplane", _ => "briefcase",
        });

        /// The picture for whoever texted you (friends show their real face instead).
        static Sprite SenderArt(string from)
        {
            string f = from.ToLowerInvariant();
            foreach (var (word, pic) in new[] { ("halcones", "parachute"), ("scanner", "police-car-light"), ("briggs", "police-officer"), ("officer", "police-officer"), ("southside", "bullseye"), ("vic", "smiling-face-with-sunglasses"), ("wholesale", "package"), ("bulk", "package"), ("crew", "smiling-face-with-sunglasses"), ("dealer", "handshake"), ("realty", "office-building"), ("landlord", "key"), ("power", "high-voltage"), ("bank", "bank"), ("news", "newspaper"), ("blog", "pencil"), ("freelance", "laptop"), ("row motors", "automobile") })
                if (f.Contains(word)) return ActIcons.Art(pic);
            return null;
        }

        /// A friend's real face in a round frame.
        void FacePhoto(Image dot, People.Person p, float size)
        {
            dot.type = Image.Type.Simple;
            dot.gameObject.AddComponent<Mask>();
            Photo.Into(dot.transform, Center, Vector2.zero, new Vector2(size, size), "face" + p.Id, Shapes.Hex(p.Color), r =>
            {
                var a = Avatar.Spawn(r, p.Model, p.Skin, p.Hair, p.Top, p.Bottom, p.Name);
                a.Play("idle", true, true);
                return a.gameObject;
            }, 170, 2, true);
        }

        static readonly HashSet<string> HerNames = new HashSet<string> { "Ava", "Lena", "Kira", "Zoe", "Hana", "Rosa", "Nia", "Grace", "Sade", "Lucy", "Bea", "Mei" };

        /// Someone who works for you: the same face every time, from their look seed.
        void WorkerFace(Transform parent, Vector2 at, float size, BizWorker w) => NameFace(parent, at, size, w.name, w.model * 31 + w.name.Length * 7 + w.name[0], w.manager ? "#C9962E" : "#3D5A80");

        void NameFace(Transform parent, Vector2 at, float size, string name, int seed, string color)
        {
            var dot = Ui.Panel("Face", parent, Shapes.Hex(color), true);
            dot.raycastTarget = false;
            Ui.Place(dot.rectTransform, TopLeft, TopLeft, at, new Vector2(size, size));
            FacePhoto(dot, NamePerson(name, seed, color), size);
        }

        /// What somebody on the payroll looks like, worked out from their name and look seed.
        static People.Person NamePerson(string name, int seed, string color)
        {
            bool her = HerNames.Contains(name.Split(' ')[0]);
            string[] looks = her ? new[] { "Casual2_Female", "Casual3_Female", "Suit_Female", "OldClassy_Female" } : new[] { "Casual2_Male", "Casual3_Male", "Casual_Male", "Suit_Male" };
            seed = Mathf.Abs(seed);
            return new People.Person
            {
                Id = "worker" + seed + (her ? "f" : "m"), Name = name, Color = color, Model = looks[seed % looks.Length],
                Skin = seed / 3 % Avatar.SkinTones.Length, Hair = seed / 7 % Avatar.HairColors.Length, Top = seed / 11 % Avatar.TopColors.Length, Bottom = seed / 13 % Avatar.BottomColors.Length,
            };
        }

        /// A square button that is a picture with a tiny caption.
        static void PicButton(Transform parent, float x, float y, float w, float h, string icon, string caption, bool on, Action click)
        {
            var c = Hud.Card(caption, parent, new Color(1, 1, 1, on ? 0.14f : 0.05f));
            Ui.Place(c.rectTransform, TopLeft, TopLeft, new Vector2(x, -y), new Vector2(w, h));
            var pic = Hud.Art(c.transform, ActIcons.Art(icon), new Vector2(0, 9), h - 28);
            if (!on) pic.color = new Color(1, 1, 1, 0.35f);
            var t = Ui.Label("Caption", c.transform, caption, 14, on ? Color.white : Hud.Muted, true);
            Hud.Fit(t, 10);
            Ui.Place(t.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 3), new Vector2(w - 6, 20));
            c.gameObject.AddComponent<Button>().onClick.AddListener(() => { if (on) { Sfx("ui_click_002", 0.5f); click(); } });
        }

        static readonly Dictionary<string, string> ItemPics = new Dictionary<string, string>
        {
            { "Fries", "french-fries" }, { "Double Bolt", "hamburger" }, { "Elk burgers", "hamburger" }, { "Shakes", "cup-with-straw" }, { "Wings", "poultry-leg" }, { "Large pies", "pizza" }, { "Slices", "pizza" }, { "Fish tacos", "taco" }, { "Coconut shrimp", "shrimp" },
            { "Jewelry", "ring" }, { "Electronics", "television" }, { "Tools and guitars", "guitar" }, { "Handbags", "handbag" }, { "Couture gowns", "dress" }, { "Ready-to-wear", "coat" }, { "Jackets and boots", "coat" }, { "Jerseys", "t-shirt" }, { "Merch", "t-shirt" },
            { "Lamps and glassware", "light-bulb" }, { "Furniture pieces", "couch-and-lamp" }, { "Open sandwiches", "sandwich" }, { "Pastries", "croissant" }, { "Cardamom buns", "croissant" }, { "ATM fees", "atm-sign" }, { "Concessions", "popcorn" }, { "Edibles", "cookie" }, { "Pre-rolls", "herb" }, { "Eighths", "herb" },
            { "Whiskey", "tumbler-glass" }, { "Aquavit", "tumbler-glass" }, { "Growlers", "beer-mug" }, { "Seasonal growlers", "beer-mug" }, { "Kegs to bars", "beer-mug" }, { "Six-packs", "beer-mug" }, { "Geodesic domes", "camping" }, { "Safari tents", "tent" }, { "Camping gear rentals", "tent" }, { "S'mores kits", "chocolate-bar" },
            { "E-scooters", "kick-scooter" }, { "Beach cruisers", "bicycle" }, { "Pet food", "bone" }, { "Toys and treats", "teddy-bear" }, { "Games and prizes", "teddy-bear" }, { "Saltimbocca", "cut-of-meat" }, { "Reindeer fillet", "cut-of-meat" }, { "Meatballs and lingonberries", "cut-of-meat" }, { "Cacio e pepe", "spaghetti" }, { "Carbonara", "spaghetti" }, { "Lattes", "hot-beverage" }, { "Drip coffee", "hot-beverage" },
            { "Suites", "bed" }, { "Tower suites", "bed" }, { "Fireplace suites", "bed" }, { "Ocean-view rooms", "bed" }, { "Fountain-view rooms", "bed" }, { "Park-view rooms", "bed" }, { "Lake-view rooms", "bed" }, { "Checking accounts", "credit-card" }, { "Wire transfers", "money-with-wings" }, { "Safe deposit boxes", "locked" },
        };
        static Sprite ItemArt(string item, BizDef d) => ItemPics.TryGetValue(item, out var n) ? ActIcons.Art(n) : ActIcons.Name(item) != null ? ActIcons.For(item) : BizArt(d);

        /// A picture on a colored tile, placed from the parent's top left.
        static Image ArtTile(Transform parent, Vector2 at, float size, Color color, Sprite art, float artSize)
        {
            var tile = Ui.Panel("Tile", parent, color, false, 2.2f);
            tile.raycastTarget = false;
            Ui.Place(tile.rectTransform, TopLeft, TopLeft, at, new Vector2(size, size));
            Hud.Art(tile.transform, art, Vector2.zero, artSize);
            return tile;
        }

        /// A picture with a big number and a short word under it.
        /// How much of something, 0 to 1: a ring that fills up around its picture, mint to gold to red.
        void Gauge(RectTransform parent, Vector2 at, float size, string icon, string what, float much)
        {
            var disc = RoundPart("Gauge", parent, new Color(1, 1, 1, 0.08f), size, Vector2.zero); Ui.Place(disc.rectTransform, TopLeft, TopLeft, at, new Vector2(size, size));
            RingPart("Fill", disc.transform, much >= 0.6f ? Hud.Coral : much >= 0.3f ? Hud.Gold : Hud.Mint, size, 0.09f).fillAmount = Mathf.Clamp01(much); Hud.Art(disc.transform, ActIcons.Art(icon), Vector2.zero, size * 0.48f);
            var l = Ui.Label("Say", parent, what + "\n" + Mathf.RoundToInt(much * 100) + "%", Mathf.RoundToInt(14 + size * 0.055f), Color.white, true, TextAnchor.UpperCenter); Ui.Place(l.rectTransform, TopLeft, TopLeft, at + new Vector2(-14, -size - 6), new Vector2(size + 28, 70));
        }

        static void PicStat(Transform parent, Vector2 at, Vector2 size, string icon, string value, string label, Color? color = null)
        {
            var cell = Ui.Panel("Stat", parent, new Color(1, 1, 1, 0.06f), false, 2.2f);
            cell.raycastTarget = false;
            Ui.Place(cell.rectTransform, TopLeft, TopLeft, at, size);
            float art = Mathf.Min(size.y - 74, size.x - 24);
            Hud.Art(cell.transform, ActIcons.Art(icon), new Vector2(0, size.y / 2 - 10 - art / 2), art);
            var v = Ui.Label("Value", cell.transform, value, 26, color ?? Color.white, true);
            Hud.Fit(v, 14);
            Ui.Place(v.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 28), new Vector2(size.x - 14, 32));
            var l = Ui.Label("Label", cell.transform, label, 16, Hud.Muted, true);
            Hud.Fit(l, 11);
            Ui.Place(l.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 7), new Vector2(size.x - 12, 22));
        }

        /// A tappable card that is mostly picture: art on top, a name, a short line and a price.
        static void PicCard(Transform parent, float x, float y, float w, float h, Sprite art, string title, string sub, string tag, bool on, bool picked, Action click)
        {
            var card = Hud.Card(title, parent, picked ? new Color(Hud.Mint.r, Hud.Mint.g, Hud.Mint.b, 0.3f) : new Color(1, 1, 1, on ? 0.1f : 0.04f));
            Ui.Place(card.rectTransform, TopLeft, TopLeft, new Vector2(x, -y), new Vector2(w, h));
            float tagH = string.IsNullOrEmpty(tag) ? 0 : 34, size = Mathf.Min(w - 30, h - 92 - tagH);
            var pic = Hud.Art(card.transform, art, new Vector2(0, h / 2 - 10 - size / 2), size);
            if (!on && !picked) pic.color = new Color(1, 1, 1, 0.4f);
            var t = Ui.Label("Title", card.transform, title, 20, on || picked ? Color.white : Hud.Muted, true);
            Hud.Fit(t, 12);
            Ui.Place(t.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 46 + tagH), new Vector2(w - 14, 30));
            var s = Ui.Label("Sub", card.transform, sub, 15, Hud.Muted, false);
            Hud.Fit(s, 10);
            Ui.Place(s.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 6 + tagH), new Vector2(w - 16, 40));
            if (tagH > 0)
            {
                var g = Ui.Label("Tag", card.transform, tag, 20, picked ? Hud.Mint : on ? Hud.Gold : Hud.Muted, true);
                Hud.Fit(g, 12);
                Ui.Place(g.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 8), new Vector2(w - 14, 28));
            }
            card.gameObject.AddComponent<Button>().onClick.AddListener(() => { if (on) { Sfx("ui_click_002", 0.5f); click(); } else if (!picked) Sfx("ui_error_004", 0.4f); });
        }

        static readonly Dictionary<string, string> BizPics = new Dictionary<string, string>
        {
            { "bank", "bank" }, { "logistics", "delivery-truck" }, { "lumen", "mobile-phone" }, { "hawks", "basketball" }, { "bolt", "hamburger" }, { "keystone", "building-construction" }, { "records", "microphone" }, { "greenleaf", "herb" },
            { "brewery", "beer-mug" }, { "pawn", "gem-stone" }, { "gym", "person-lifting-weights" }, { "pizza", "pizza" }, { "news", "video-camera" }, { "storage", "package" }, { "flowers", "bouquet" }, { "spa", "lotus" }, { "pets", "hamster" }, { "coffee", "hot-beverage" },
            { "golf", "flag-in-hole" }, { "karts", "racing-car" }, { "pier", "ferris-wheel" }, { "resort", "beach-with-umbrella" }, { "surf", "person-surfing" }, { "tiki", "tropical-drink" }, { "air", "helicopter" }, { "rideroll", "sun" },
            { "trattoria", "spaghetti" }, { "gelato", "ice-cream" }, { "cantina", "wine-glass" }, { "gondole", "canoe" }, { "hotelf", "hotel" }, { "moda", "shopping-bags" }, { "fika", "croissant" }, { "krogen", "fork-and-knife-with-plate" }, { "skargard", "ferry" },
            { "nordstjarna", "glowing-star" }, { "norrsken", "chair" }, { "bryggeri", "beer-mug" }, { "skiresort", "skis" }, { "timber", "hot-springs" }, { "outfit", "backpack" }, { "blackbear", "beer-mug" }, { "ridgeline", "wood" }, { "glamp", "camping" },
        };
        static Sprite BizArt(BizDef d) => BizPics.TryGetValue(d.Id, out var n) ? ActIcons.Art(n) : ActIcons.For(d.Kind);

        /// A named bar from 0 to 1.
        static void MiniBar(Transform parent, float x, float y, float w, string label, float v)
        {
            var l = Ui.Label("Bar label", parent, label, 14, Hud.Muted, true, TextAnchor.UpperLeft);
            Ui.Place(l.rectTransform, TopLeft, TopLeft, new Vector2(x, -y), new Vector2(w, 18));
            var bg = Ui.Panel("Bar", parent, new Color(1, 1, 1, 0.12f), false, 6f);
            Ui.Place(bg.rectTransform, TopLeft, TopLeft, new Vector2(x, -y - 21), new Vector2(w, 9));
            var f = Ui.Panel("Fill", bg.transform, v >= 0.6f ? Hud.Mint : v >= 0.35f ? Hud.Gold : Hud.Coral, false, 6f);
            Ui.Place(f.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(w * Mathf.Clamp(v, 0.05f, 1), 9));
        }

        /// A small picture and a word on one line.
        static void PicLine(Transform parent, Vector2 at, float width, string icon, string text, int font = 18, Color? color = null)
        {
            var holder = Ui.Rect("Line", parent);
            Ui.Place(holder, TopLeft, TopLeft, at, new Vector2(width, 32));
            Hud.Art(holder, ActIcons.Art(icon), new Vector2(-width / 2 + 15, 0), 28);
            var t = Ui.Label("Text", holder, text, font, color ?? Color.white, true, TextAnchor.MiddleLeft);
            Hud.Fit(t, 12);
            Ui.Stretch(t.rectTransform, 38, 0, 0, 0);
        }
    }
}

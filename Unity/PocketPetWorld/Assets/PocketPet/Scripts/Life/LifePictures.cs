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
            { "Maple Park", "national-park" }, { "Pinline Lanes", "bowling" }, { "Club Nova", "mirror-ball" }, { "Gilded Lounge", "cocktail-glass" }, { "Sandline Dunes", "desert" }, { "Skyline Arena", "stadium" }, { "Redline Dragway", "racing-car" }, { "Fairway CC", "flag-in-hole" },
            { "Old shed", "derelict-house" }, { "Your turf", "crossed-flags" }, { "Sniper nest", "bullseye" }, { "Vipers", "crossed-swords" }, { "Night Owls", "crossed-swords" }, { "Iron Jacks", "crossed-swords" }, { "Vipers on your turf", "warning" }, { "The drop", "parachute" },
            { "Fresh Basket", "shopping-cart" }, { "Row Motors", "automobile" }, { "Pump & Go", "fuel-pump" }, { "Maple Outfitters", "handgun" }, { "Bean & Bloom", "hot-beverage" },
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

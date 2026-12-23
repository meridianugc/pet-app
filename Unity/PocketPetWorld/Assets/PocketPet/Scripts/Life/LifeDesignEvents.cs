using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Event planning for Nest & Nook: book a party with dials (where, the theme, the decor, the
    /// food and the music), then show up the next day at 5 PM to a set-up venue full of guests,
    /// fix what goes wrong, cue the big moment and get paid on how happy everyone was.
    public partial class Life
    {
        class DzEvent { public string Name, Icon, Sub; public int Fee, Guests, Need; }

        static readonly DzEvent[] DzEvents =
        {
            new DzEvent { Name = "Birthday party", Icon = "shortcake", Sub = "Thirty and flirty", Fee = 700, Guests = 10, Need = 3 },
            new DzEvent { Name = "Baby shower", Icon = "baby-bottle", Sub = "Games, gifts and tiny clothes", Fee = 900, Guests = 10, Need = 3 },
            new DzEvent { Name = "Company party", Icon = "office-building", Sub = "Keep the boss happy", Fee = 2400, Guests = 14, Need = 6 },
            new DzEvent { Name = "Wedding", Icon = "ring", Sub = "The biggest day of their lives", Fee = 4800, Guests = 16, Need = 10 },
        };

        class DzVenue { public string Name, Icon, Sub; public Vector3 At; public float Yaw; }

        static readonly DzVenue[] DzVenues =
        {
            new DzVenue { Name = "Maple Park lawn", Icon = "tent", Sub = "The open lawn north of the pond", At = new Vector3(-92, 0, -28), Yaw = 0 },
            new DzVenue { Name = "Palm Shores beach", Icon = "beach-with-umbrella", Sub = "On the sand at sunset", At = new Vector3(430, 0, -676), Yaw = 180 },
        };

        static readonly (string name, string hex, string accent)[] DzThemes =
        {
            ("Garden party", "#9DB59A", "#F2E8D8"), ("Blush and gold", "#E8C5C1", "#C9A24A"), ("Tropical", "#2EC4B6", "#F2B705"),
            ("Black tie", "#1E1E1F", "#E9E4DA"), ("Rustic", "#B88A5E", "#EFE6D6"), ("Neon night", "#C13BFF", "#2EC4B6"),
        };

        static readonly (string name, string maker, string sub, int[] likes)[] DzDecor =
        {
            ("Balloon arch", "balloonArch", "Big, bright and fun", new[] { 0, 1 }),
            ("Flower arch", "flowerArch", "Roses and greenery", new[] { 1, 3 }),
            ("String lights", "lightPost", "Bulbs strung overhead", new[] { 2, 3 }),
        };

        static readonly (string name, string icon, string sub, int[] likes)[] DzFood =
        {
            ("Cake table", "shortcake", "A tiered cake on its own table", new[] { 0, 1, 3 }),
            ("Taco bar", "fork-and-knife-with-plate", "Build-your-own, everyone's happy", new[] { 0, 2 }),
            ("Pizza", "pizza", "Cheap and cheerful", new[] { 0, 2 }),
            ("Pastries", "croissant", "Croissants and petit fours", new[] { 1, 3 }),
        };

        static readonly (string name, string icon, string sub, int[] likes)[] DzMusic =
        {
            ("A DJ", "headphone", "Decks and big speakers", new[] { 0, 2 }),
            ("Live guitar", "guitar", "Acoustic and romantic", new[] { 1, 3 }),
            ("Your playlist", "mobile-phone", "Free. A speaker and your phone", new[] { 0, 1 }),
        };

        int dzEventWish;
        Transform dzEventRoot;
        readonly List<Rect> dzEventSolids = new List<Rect>();
        readonly List<Avatar> dzGuests = new List<Avatar>();
        bool dzEventRunning, dzEventWarned;

        int EventFor(int seed)
        {
            int pick = seed % DzEvents.Length;
            while (pick > 0 && Save.designJobs < DzEvents[pick].Need) pick--;
            return pick;
        }

        void OfferEvent()
        {
            int seed = Save.day * 13 + Save.designEvents * 5;
            int kind = EventFor(seed);
            var ev = DzEvents[kind];
            dzEventWish = (seed / 3) % DzThemes.Length;
            string client = DzClients[(seed + 5) % DzClients.Length];
            int fee = Mathf.RoundToInt(ev.Fee * (1 + 0.08f * DesignLevel) / 10f) * 10;
            Hud.OpenModal("Event client", new Vector2(1180, 600), out var body);
            int body0 = seed % Avatar.Bodies.Length;
            var face = Ui.Panel("Face", body, new Color(1, 1, 1, 0.06f), false, 2f);
            Ui.Place(face.rectTransform, TopLeft, TopLeft, Vector2.zero, new Vector2(300, 360));
            Photo.Into(face.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(290, 350), "dzclient" + body0 + "-" + (seed % 6), new Color(0.86f, 0.83f, 0.78f), p =>
            {
                var a = Avatar.Spawn(p, Avatar.Bodies[body0].model, seed % 6, seed % 8, seed % 12, seed % 8, client);
                a.Play("idle", false, true);
                return a.gameObject;
            }, 180, 4, true);
            var nm = Ui.Label("Name", body, client + ": " + ev.Name.ToLower(), 30, Color.white, true, TextAnchor.UpperLeft); Hud.Fit(nm, 18);
            Ui.Place(nm.rectTransform, TopLeft, TopLeft, new Vector2(330, 0), new Vector2(800, 40));
            var why = Ui.Label("Why", body, "\"" + ev.Sub + ". We're thinking " + DzThemes[dzEventWish].name.ToLower() + ".\"", 22, new Color(1, 1, 1, 0.8f), false, TextAnchor.UpperLeft); Hud.Fit(why, 14);
            Ui.Place(why.rectTransform, TopLeft, TopLeft, new Vector2(330, -46), new Vector2(800, 60));
            PicStat(body, new Vector2(330, -120), new Vector2(190, 170), ev.Icon, ev.Name, "The event");
            PicStat(body, new Vector2(536, -120), new Vector2(190, 170), "man-standing", ev.Guests + " guests", "Tomorrow, 5 PM");
            PicStat(body, new Vector2(742, -120), new Vector2(190, 170), "party-popper", DzThemes[dzEventWish].name, "The theme they want", Shapes.Hex(DzThemes[dzEventWish].hex));
            PicStat(body, new Vector2(948, -120), new Vector2(190, 170), "dollar-banknote", "$" + fee.ToString("N0"), "Your fee", Hud.Gold);
            var hint = Ui.Label("Hint", body, "Pick the venue, theme, decor, food and music. Tomorrow at 5 PM it's all set up: be there to run it, fix what goes wrong, and the happier the guests the more you're paid.", 18, Hud.Muted, false, TextAnchor.UpperLeft); Hud.Fit(hint, 12);
            Ui.Place(hint.rectTransform, TopLeft, TopLeft, new Vector2(330, -310), new Vector2(800, 70));
            var go = Hud.Pill(body, "Plan it", Hud.Mint, new Color(0.05f, 0.1f, 0.08f), 26, () =>
            {
                Hud.CloseModal();
                Save.designEventFee = fee;
                EventVenueDial(kind);
            });
            Ui.Place((RectTransform)go.transform, TopLeft, TopLeft, new Vector2(330, -410), new Vector2(300, 72));
            var no = Hud.Pill(body, "Not now", new Color(1, 1, 1, 0.14f), Color.white, 22, () => Hud.CloseModal());
            Ui.Place((RectTransform)no.transform, TopLeft, TopLeft, new Vector2(650, -410), new Vector2(220, 72));
        }

        void EventVenueDial(int kind)
        {
            var items = new List<RadialDial.Item>();
            for (int i = 0; i < DzVenues.Length; i++) { int k = i; var v = DzVenues[i]; items.Add(new RadialDial.Item { Label = v.Name, Icon = v.Icon, Sub = v.Sub, Pick = () => EventThemeDial(kind, k) }); }
            Hud.OpenDial("Where", items, new RadialDial.Options { Icon = "spiral-calendar", MustPick = true, Text = "Where should the " + DzEvents[kind].Name.ToLower() + " be?" });
        }

        void EventThemeDial(int kind, int venue)
        {
            var items = new List<RadialDial.Item>();
            for (int i = 0; i < DzThemes.Length; i++) { int k = i; var t = DzThemes[i]; items.Add(new RadialDial.Item { Label = t.name, Swatch = Shapes.Hex(t.hex), Tint = Shapes.Hex(t.accent), Pick = () => EventDecorDial(kind, venue, k) }); }
            Hud.OpenDial("The theme", items, new RadialDial.Options { Icon = "party-popper", MustPick = true, Text = "They asked for " + DzThemes[dzEventWish].name.ToLower() + "." });
        }

        void EventDecorDial(int kind, int venue, int theme)
        {
            var items = new List<RadialDial.Item>();
            var look = DzThemes[theme];
            for (int i = 0; i < DzDecor.Length; i++)
            {
                int k = i; var d = DzDecor[i];
                items.Add(new RadialDial.Item
                {
                    Label = d.name, Sub = d.sub,
                    Model = p => EventStyled(theme, () => Town.Fit.Make(p, d.maker, Vector3.zero, 0, DecorSize(d.maker), 1)), ModelKey = "dzdecor-" + d.maker + theme,
                    Pick = () => EventFoodDial(kind, venue, theme, k),
                });
            }
            Hud.OpenDial("The decor", items, new RadialDial.Options { Icon = "sparkles", MustPick = true, Text = "In " + look.name.ToLower() + " colors." });
        }

        static Vector3 DecorSize(string maker) => maker == "lightPost" ? new Vector3(0.3f, 3.2f, 0.3f) : new Vector3(3.2f, 2.8f, 0.8f);

        static GameObject EventStyled(int theme, Func<GameObject> make)
        {
            var t = DzThemes[theme];
            var keep = Town.Fit.Look;
            Town.Fit.Look = new Town.Decor { Wood = "#E9E4DA", Front = t.hex, Accent = t.accent, Top = "#F7F3EC", Seat = t.hex, Leg = "#2A2A2C", Stock = new[] { t.hex, t.accent, "#FFFFFF" } };
            try { return make(); }
            finally { Town.Fit.Look = keep; }
        }

        void EventFoodDial(int kind, int venue, int theme, int decor)
        {
            var items = new List<RadialDial.Item>();
            for (int i = 0; i < DzFood.Length; i++) { int k = i; var f = DzFood[i]; items.Add(new RadialDial.Item { Label = f.name, Icon = f.icon, Sub = f.sub, Pick = () => EventMusicDial(kind, venue, theme, decor, k) }); }
            Hud.OpenDial("The food", items, new RadialDial.Options { Icon = "fork-and-knife-with-plate", MustPick = true, Text = DzEvents[kind].Guests + " hungry guests." });
        }

        void EventMusicDial(int kind, int venue, int theme, int decor, int food)
        {
            var items = new List<RadialDial.Item>();
            for (int i = 0; i < DzMusic.Length; i++)
            {
                int k = i; var m = DzMusic[i];
                items.Add(new RadialDial.Item
                {
                    Label = m.name, Icon = m.icon, Sub = m.sub, Pick = () =>
                    {
                        Save.designEvent = kind; Save.designEventVenue = venue; Save.designEventTheme = theme; Save.designEventDecor = decor; Save.designEventFood = food; Save.designEventMusic = k;
                        Save.designEventWish = dzEventWish; Save.designEventDay = Save.day + 1; dzEventWarned = false;
                        Sfx("jingle_skill", 0.5f);
                        Toast("Booked! The " + DzEvents[kind].Name.ToLower() + " is tomorrow at 5 PM, " + DzVenues[venue].Name + ". It'll be set up when you get there.");
                        Save.Write();
                    },
                });
            }
            Hud.OpenDial("The music", items, new RadialDial.Options { Icon = "headphone", MustPick = true, Text = "Last thing: what's playing?" });
        }

        // ================= The day of the event =================

        void EventTick()
        {
            if (Save.designEvent < 0 || Save.designEvent >= DzEvents.Length || Save.designEventDay != Save.day || dzEventRunning) return;
            float h = Save.minute / 60f;
            if (h >= 15 && dzEventRoot == null) BuildEvent();
            if (h >= 15.5f && !dzEventWarned)
            {
                dzEventWarned = true;
                var v = DzVenues[Save.designEventVenue];
                Notify("dzevent" + Save.day, "Nest & Nook", "Your " + DzEvents[Save.designEvent].Name.ToLower() + " starts at 5 PM at " + v.Name + ". Everything's set up.", "Take me there", () => SetWaypoint(v.At + Quaternion.Euler(0, v.Yaw, 0) * new Vector3(0, 0, -7.5f), v.Name), 7);
            }
            if (h >= 21) MissedEvent();
        }

        void MissedEvent()
        {
            if (Save.designEvent < 0) return;
            Toast("You missed the " + DzEvents[Mathf.Clamp(Save.designEvent, 0, DzEvents.Length - 1)].Name.ToLower() + ". The client won't pay, and Margot isn't happy.", true);
            Save.designStarsX2 = Mathf.Max(0, Save.designStarsX2 - 4);
            Save.designEvent = -1;
            ClearEvent();
            Save.Write();
        }

        void BuildEvent()
        {
            ClearEvent();
            var v = DzVenues[Save.designEventVenue];
            var rot = Quaternion.Euler(0, v.Yaw, 0);
            Vector3 W(float x, float z) => v.At + rot * new Vector3(x, 0, z);
            dzEventRoot = new GameObject("Event").transform;
            dzEventRoot.SetParent(Town.transform, false);
            ClearTrees(v.At, 12);
            int theme = Save.designEventTheme;
            var t = DzThemes[theme];
            var ev = DzEvents[Save.designEvent];
            void Solid(Vector3 c, float w, float d) { var r = new Rect(c.x - w / 2, c.z - d / 2, w, d); Town.Solids.Add(r); dzEventSolids.Add(r); }
            EventStyled(theme, () =>
            {
                // A floor of white boards under the party.
                Shapes.Box(dzEventRoot, W(0, 1), new Vector3(14, 0.06f, 13), Shapes.Mat(Shapes.Hex("#EFE9DE"), 0.3f), "Dance floor").transform.rotation = rot;
                var decor = DzDecor[Save.designEventDecor];
                if (decor.maker == "lightPost")
                    foreach (var (x, z) in new[] { (-6.5f, -5f), (6.5f, -5f), (-6.5f, 7f), (6.5f, 7f), (0f, 7f), (0f, -5f) })
                    {
                        Town.Fit.Make(dzEventRoot, "lightPost", W(x, z), v.Yaw, DecorSize("lightPost"), 1);
                        Solid(W(x, z), 0.4f, 0.4f);
                    }
                else { Town.Fit.Make(dzEventRoot, decor.maker, W(0, 7.2f), v.Yaw, DecorSize(decor.maker), 1); Solid(W(-1.4f, 7.2f), 0.4f, 0.6f); Solid(W(1.4f, 7.2f), 0.4f, 0.6f); }
                // Round tables for the guests.
                var tables = new[] { (-4.5f, 0.5f), (0f, -1.2f), (4.5f, 0.5f), (-3f, 4.2f), (3f, 4.2f) };
                int tablesUsed = ev.Guests > 12 ? 5 : 3;
                for (int i = 0; i < tablesUsed; i++)
                {
                    var c = W(tables[i].Item1, tables[i].Item2);
                    Town.Fit.Make(dzEventRoot, "tableCloth", c, v.Yaw, new Vector3(1.4f, 0.76f, 1.4f), i);
                    Town.Fit.Make(dzEventRoot, "candles", c + Vector3.up * 0.77f, v.Yaw, new Vector3(0.3f, 0.25f, 0.3f), i);
                    for (int s = 0; s < 4; s++) { float a = v.Yaw + s * 90 + 45; Town.Fit.Make(dzEventRoot, "chairCushion", c + Quaternion.Euler(0, a, 0) * new Vector3(0, 0, 1.05f), a + 180, new Vector3(0.48f, 0.9f, 0.5f), s); }
                    Solid(c, 1.6f, 1.6f);
                }
                // The food.
                var food = W(-5.6f, 5.8f);
                if (Save.designEventFood == 0) Town.Fit.Make(dzEventRoot, "cakeTable", food, v.Yaw + 30, new Vector3(1.4f, 1.4f, 0.8f), 1);
                else
                {
                    Town.Fit.Make(dzEventRoot, "tableCloth", food, v.Yaw + 30, new Vector3(2.0f, 0.76f, 0.8f), 2);
                    for (int i = -1; i <= 1; i++) Town.Fit.Make(dzEventRoot, "plateStack", food + Quaternion.Euler(0, v.Yaw + 30, 0) * new Vector3(i * 0.6f, 0.77f, 0), v.Yaw, new Vector3(0.3f, 0.12f, 0.3f), i + 1);
                }
                Solid(food, 1.8f, 1.2f);
                // The music.
                var music = W(5.6f, 5.8f);
                if (Save.designEventMusic == 0) { Town.Fit.Make(dzEventRoot, "djDesk", music, v.Yaw - 30, new Vector3(1.8f, 1.05f, 0.8f), 1); Town.Fit.Make(dzEventRoot, "speakerStack", music + rot * new Vector3(1.4f, 0, 0.4f), v.Yaw - 30, new Vector3(0.7f, 1.8f, 0.6f), 1); }
                else if (Save.designEventMusic == 1) { Town.Fit.Make(dzEventRoot, "stoolBar", music, v.Yaw - 30, new Vector3(0.4f, 0.7f, 0.4f), 1); Town.Fit.Make(dzEventRoot, "micStand", music + rot * new Vector3(0, 0, -0.6f), v.Yaw - 30, new Vector3(0.3f, 1.5f, 0.3f), 1); }
                else Town.Fit.Make(dzEventRoot, "speaker", music, v.Yaw - 30, new Vector3(0.5f, 1.0f, 0.4f), 1);
                Solid(music, 2.2f, 1.4f);
                // Gift table and a welcome sign.
                Town.Fit.Make(dzEventRoot, "tableCloth", W(-6.2f, -3.5f), v.Yaw + 90, new Vector3(1.6f, 0.76f, 0.7f), 3);
                Town.Fit.Make(dzEventRoot, "bouquet", W(-6.2f, -3.5f) + Vector3.up * 0.77f, v.Yaw, new Vector3(0.4f, 0.5f, 0.4f), 1);
                Solid(W(-6.2f, -3.5f), 1f, 1.8f);
                return null;
            });
            Town.Sign(W(0, -6.4f) + Vector3.up * 1.4f, v.Yaw + 180, ev.Name.ToUpperInvariant(), t.hex == "#1E1E1F" ? "#2A2A2C" : t.hex, 2.4f, 0.4f, dzEventRoot);
            // The guests.
            for (int i = 0; i < ev.Guests; i++)
            {
                float a = i * 137.5f, r = 2.4f + (i % 5) * 1.1f;
                var at = W(Mathf.Cos(a * Mathf.Deg2Rad) * r, 1.5f + Mathf.Sin(a * Mathf.Deg2Rad) * r * 0.8f);
                var who = Avatar.Spawn(dzEventRoot, Avatar.Bodies[(i * 5 + Save.day) % Avatar.Bodies.Length].model, i % 6, (i * 3) % 8, (i * 7 + Save.day) % 12, (i * 5) % 8, "Guest");
                who.transform.SetPositionAndRotation(at, Quaternion.Euler(0, a + 180, 0));
                who.Play("idle", false, true);
                dzGuests.Add(who);
            }
            // Where you stand to run it.
            var host = new GameObject("Host stand").transform;
            host.SetParent(dzEventRoot, false);
            host.position = W(0, -6.0f);
            var box = host.gameObject.AddComponent<BoxCollider>(); box.center = new Vector3(0, 1.0f, 0); box.size = new Vector3(2.6f, 2.0f, 1.0f);
            var thing = host.gameObject.AddComponent<Thing>();
            thing.Id = "dzhost"; thing.Title = ev.Name;
            thing.Stand = W(0, -7.4f); thing.Face = v.Yaw;
            thing.Add(new Act { Name = "Run the " + ev.Name.ToLower(), Minutes = 0, Line = "Okay everyone, welcome!", Blocked = s => s.minute < 16 * 60 + 30 ? "Guests arrive at 5 PM" : null, OnDone = l => l.StartCoroutine(l.RunEvent()) });
            Reach.Sort(dzEventRoot);
        }

        void ClearEvent()
        {
            foreach (var r in dzEventSolids) Town.Solids.Remove(r);
            dzEventSolids.Clear();
            dzGuests.Clear();
            if (dzEventRoot != null) Destroy(dzEventRoot.gameObject);
            dzEventRoot = null;
        }

        static readonly (string what, string icon, (string label, string icon, float score, Skill? skill)[] fixes)[] DzProblems =
        {
            ("The cake is an hour late!", "shortcake", new (string, string, float, Skill?)[] { ("Pick it up yourself", "delivery-truck", 0.35f, Skill.Driving), ("Switch to cupcakes", "cookie", 0.15f, null), ("Stall with a toast", "microphone", 0.25f, Skill.Charisma) }),
            ("Rain clouds are rolling in.", "umbrella-with-rain-drops", new (string, string, float, Skill?)[] { ("Pop up tents", "tent", 0.35f, Skill.Business), ("Keep the party going", "party-popper", 0.05f, Skill.Charisma), ("Hand out umbrellas", "umbrella-with-rain-drops", 0.2f, null) }),
            ("The music cut out.", "headphone", new (string, string, float, Skill?)[] { ("Fix the cables", "light-bulb", 0.3f, Skill.Mechanic), ("Play from your phone", "mobile-phone", 0.15f, null), ("Get everyone singing", "microphone", 0.25f, Skill.Charisma) }),
            ("An uncle had too much to drink.", "wine-glass", new (string, string, float, Skill?)[] { ("Walk him to a chair", "chair", 0.25f, Skill.Charisma), ("Coffee, now", "tumbler-glass", 0.3f, Skill.Cooking), ("Let him dance", "mirror-ball", 0.1f, null) }),
            ("Not enough chairs.", "chair", new (string, string, float, Skill?)[] { ("Borrow from the cafe", "croissant", 0.3f, Skill.Charisma), ("Make it a standing party", "man-standing", 0.15f, null), ("Run to the store", "shopping-cart", 0.25f, Skill.Fitness) }),
            ("The guest of honor is running late.", "spiral-calendar", new (string, string, float, Skill?)[] { ("Start the games", "puzzle-piece", 0.3f, Skill.Creativity), ("Open the bar early", "cocktail-glass", 0.2f, null), ("Call and guide them in", "telephone-receiver", 0.25f, Skill.Charisma) }),
        };

        IEnumerator RunEvent()
        {
            if (dzEventRunning || Save.designEvent < 0) yield break;
            dzEventRunning = true;
            var v = DzVenues[Save.designEventVenue];
            var ev = DzEvents[Save.designEvent];
            Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null;
            Rig.Focus = v.At + Vector3.up; Rig.Yaw = v.Yaw + 20; Rig.Pitch = 34; Rig.Distance = 20;
            // How well the plan fits what they asked for.
            int wish = Save.designEventWish;
            float happy = 0.45f;
            if (Save.designEventTheme == wish) happy += 0.18f;
            if (Array.IndexOf(DzDecor[Save.designEventDecor].likes, wish % 4) >= 0) happy += 0.07f;
            if (Array.IndexOf(DzFood[Save.designEventFood].likes, Save.designEvent) >= 0) happy += 0.07f;
            if (Array.IndexOf(DzMusic[Save.designEventMusic].likes, Save.designEvent) >= 0) happy += 0.07f;
            Toast("The " + ev.Name.ToLower() + " is on! " + ev.Guests + " guests at " + v.Name + ".");
            yield return new WaitForSeconds(2.2f);
            // Two things go wrong.
            var r = new System.Random(Save.day * 7 + Save.designEvents);
            int first = r.Next(DzProblems.Length), second = (first + 1 + r.Next(DzProblems.Length - 1)) % DzProblems.Length;
            foreach (int pi in new[] { first, second })
            {
                var pr = DzProblems[pi];
                bool picked = false; float gain = 0;
                var items = new List<RadialDial.Item>();
                foreach (var f in pr.fixes)
                {
                    var fx = f;
                    float s = fx.score + (fx.skill.HasValue ? SkillLevel(fx.skill.Value) * 0.02f : 0);
                    items.Add(new RadialDial.Item { Label = fx.label, Icon = fx.icon, Sub = fx.skill.HasValue ? "Better with " + fx.skill.Value.ToString().ToLower() : "Quick and easy", Pick = () => { gain = s; picked = true; } });
                }
                Hud.OpenDial(pr.what, items, new RadialDial.Options { Icon = pr.icon, MustPick = true, Text = pr.what + " What do you do?" });
                float waited = 0;
                while (!picked)
                {
                    // The test tour lets the dial sit for its picture, then takes the first fix.
                    if (OnlyShots == "design" && (waited += Time.unscaledDeltaTime) > 2.6f) { Hud.Dial?.Close(); items[0].Pick(); }
                    yield return null;
                }
                happy += gain * 0.5f;
                You.Hands.Set(PocketPet.Gesture.Kind.Talk);
                Toast(gain >= 0.3f ? "Nice save. Nobody even noticed." : gain >= 0.2f ? "That worked." : "It's... fine.");
                yield return new WaitForSeconds(2.0f);
                You.Hands.Set(PocketPet.Gesture.Kind.None);
            }
            // The big moment.
            float pos = 0;
            yield return MiniMeter(Save.designEvent == 3 ? "The first dance" : Save.designEvent == 2 ? "The boss's toast" : "Cut the cake", "Stop in the green to cue it perfectly", 3.2f, 0.26f, x => pos = x);
            float timing = MeterScore(pos, 0.26f);
            happy += timing * 0.15f;
            Burst(v.At + Vector3.up * 3, Shapes.Hex(DzThemes[Save.designEventTheme].hex));
            Sfx("jingle_skill", 0.6f);
            happy = Mathf.Clamp01(happy + (float)(r.NextDouble() * 0.06 - 0.03));
            float stars = Mathf.Clamp(Mathf.Round((1 + happy * 4.4f) * 2) / 2f, 1, 5);
            int fee = Mathf.RoundToInt(Save.designEventFee * (0.5f + stars / 10f));
            int tips = stars >= 4.5f ? Mathf.RoundToInt(Save.designEventFee * 0.25f) : stars >= 4 ? Mathf.RoundToInt(Save.designEventFee * 0.1f) : 0;
            Save.designEvents++;
            Save.designEventEarned += fee + tips;
            Save.designStarsX2 += Mathf.RoundToInt(stars * 2);
            Save.designJobs++;
            HustleEarn(fee + tips);
            GainXp(Skill.Creativity, 150);
            GainXp(Skill.Charisma, 100);
            Save.needs[(int)Need.Social] = Mathf.Min(100, Save.needs[(int)Need.Social] + 25);
            int kind = Save.designEvent;
            Save.designEvent = -1;
            Save.Write();
            EventRecap(ev, v, happy, stars, fee, tips, timing);
            dzEventRunning = false;
        }

        void EventRecap(DzEvent ev, DzVenue v, float happy, float stars, int fee, int tips, float timing)
        {
            Hud.OpenModal(ev.Name + " at " + v.Name, new Vector2(1100, 520), out var body);
            for (int i = 0; i < 5; i++)
            {
                float fill = Mathf.Clamp01(stars - i);
                var img = Hud.Art(body, ActIcons.Art("star"), Vector2.zero, 56);
                Ui.Place(img.rectTransform, TopLeft, TopLeft, new Vector2(i * 64, 0), new Vector2(56, 56));
                img.color = fill >= 1 ? Hud.Gold : fill > 0 ? new Color(1, 0.85f, 0.4f, 0.65f) : new Color(1, 1, 1, 0.18f);
            }
            PicStat(body, new Vector2(0, -80), new Vector2(190, 170), "beaming-face-with-smiling-eyes", Mathf.RoundToInt(happy * 100) + "%", "Happy guests", Hud.Mint);
            PicStat(body, new Vector2(206, -80), new Vector2(190, 170), "party-popper", timing >= 0.8f ? "Perfect" : timing >= 0.4f ? "Good" : "Late", "The big moment");
            PicStat(body, new Vector2(412, -80), new Vector2(190, 170), "dollar-banknote", "$" + fee.ToString("N0"), "Your fee", Hud.Gold);
            PicStat(body, new Vector2(618, -80), new Vector2(190, 170), "wrapped-gift", tips > 0 ? "$" + tips.ToString("N0") : "-", "Tips");
            PicStat(body, new Vector2(824, -80), new Vector2(190, 170), "star", DesignRating.ToString("0.0"), Save.designEvents + " events");
            var done = Hud.Pill(body, "Wrap it up", Hud.Mint, new Color(0.05f, 0.1f, 0.08f), 26, () => { Hud.CloseModal(); StartCoroutine(PackUpEvent()); });
            Ui.Place((RectTransform)done.transform, TopLeft, TopLeft, new Vector2(0, -290), new Vector2(280, 72));
        }

        /// The guests drift off and the crew packs up a little while after.
        IEnumerator PackUpEvent()
        {
            Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Snap();
            yield return new WaitForSeconds(20f);
            ClearEvent();
        }
    }
}

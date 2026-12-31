using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// One of your pictures: what it is, who's in it, how good it came out and what it has made so far.
    [Serializable] public class StudioFilm { public string title; public int genre, star, day, cost, gross, paid; public float good; public bool walked; }

    /// Summit Pictures on Melrose: a movie studio you can buy. Other companies rent the stages by the day. Your own pictures
    /// start at the gate: what kind, who stars, how much; then you direct three takes on the lot. Two days later it opens at the
    /// Chinese Theatre, with a red carpet for whoever turns up, and the money comes in over four nights. Or it doesn't.
    public partial class Life
    {
        const int StudioPrice = 6000000, StudioRent = 70000, OpensAfter = 2;
        static readonly float[] BoxOffice = { 0.42f, 0.27f, 0.18f, 0.13f };
        static readonly (string name, string icon, string tint, string[] titles)[] Genres =
        {
            ("Western", "desert", "#D98E4A", new[] { "Dust and Silver", "The Last Good Horse", "Noon at Red Mesa", "Two Graves West" }),
            ("Space", "ringed-planet", "#7C8CFF", new[] { "Signal from Nine", "The Long Orbit", "Cold Star", "Nobody Lands Twice" }),
            ("Crime", "detective", "#9AA4B0", new[] { "The Quiet Partner", "Rain on Broadway", "Forty Thousand Reasons", "Ask the Doorman" }),
            ("Love story", "red-heart", "#FF7FA5", new[] { "Pier at Midnight", "Dear Ocean", "The Wrong Umbrella", "Stay for Breakfast" }),
            ("Horror", "derelict-house", "#7FA66B", new[] { "The House Upstairs", "Don't Wake Ada", "Eleven Steps Down", "Wet Footprints" }),
            ("Action", "bomb", "#FF6B4A", new[] { "Full Tilt", "Last Bus to Reno", "Boom Town", "Nine Minutes" }),
        };
        /// Who can carry a picture: their price, how many people come just for them, what they're best at. The last one is you.
        static readonly (string name, string model, int skin, int hair, int top, int bottom, int price, float draw, int best)[] FilmStars =
        {
            ("Teddy Fontaine", "Casual2_Male", 1, 2, 4, 1, 150000, 0.02f, 3), ("Zadie Cross", "Casual3_Female", 4, 1, 6, 0, 600000, 0.06f, 4),
            ("Cole Ransom", "Casual3_Male", 2, 3, 9, 0, 1800000, 0.11f, 5), ("Vivian Marlowe", "Suit_Female", 1, 4, 10, 1, 4000000, 0.17f, 2),
        };
        static readonly (string name, string icon, int cost, string sub)[] FilmBudgets = { ("Small", "coin", 250000, "One street, two lamps, a lot of heart"), ("Medium", "money-bag", 1000000, "Real sets and a week of extras"), ("Huge", "gem-stone", 4000000, "Everything blows up at least once") };

        Thing studioThing, premiereThing; float studioAt; int studioTake, studioLook; float studioScore; internal bool StudioBot;
        static Vector3 StudioGate => West.W(-669.5f, West.TownY, 2430.5f); static Vector3 StudioSet => West.W(-717.5f, West.TownY, 2439.6f);
        static Vector3 CarpetFrom => West.W(-1191, West.TownY, 2290); static Vector3 CarpetTo => West.W(-1210, West.TownY, 2290);
        StudioFilm InTheMaking => Save.films.Find(f => Save.day < f.day); StudioFilm OpensTonight => Save.films.Find(f => f.day == Save.day && !f.walked);
        static string StarName(int s) => s < FilmStars.Length ? FilmStars[s].name : "You";

        void StudioTick(bool there, Vector3 me)
        {
            if (!there) { Gone(ref studioThing); Gone(ref premiereThing); return; }
            if (Time.time < studioAt || palmBusy) return; studioAt = Time.time + 1;
            bool gate = Flat(StudioGate - me).magnitude < 90, show = OpensTonight != null && Save.minute >= 18 * 60 && Flat(CarpetFrom - me).magnitude < 120;
            int look = !Save.studio ? 0 : Save.films.Count == 0 ? 1 : 2; if (!gate || look != studioLook) Gone(ref studioThing); studioLook = look;
            if (!gate) { }
            else if (studioThing == null)
            {
                studioThing = PalmSpot("summitpictures", "Summit Pictures", StudioGate, new Vector3(3.4f, 8, 17), Footing(StudioGate + new Vector3(2.4f, 0, 2.6f)), 270); if (look == 0) studioThing.Add(new Act { Name = "Buy the studio", Minutes = 0, Anim = "idle", Blocked = s => PalmBlocked() ?? (CanBuy(s, StudioPrice) ? null : "It's $" + StudioPrice.ToString("N0")), OnDone = l => l.BuyStudio() });
                else studioThing.Add(new Act { Name = "Make a picture", Minutes = 0, Anim = "idle", Blocked = s => PalmBlocked() ?? (InTheMaking != null ? "\"" + InTheMaking.title + "\" is still being cut" : null), OnDone = l => l.PickGenre() });
                if (look == 2) studioThing.Add(new Act { Name = "Your pictures", Minutes = 0, Anim = "idle", OnDone = l => l.ShowPictures() });
            }
            if (!show) Gone(ref premiereThing);
            else if (premiereThing == null)
            {
                premiereThing = PalmSpot("premiere", "The premiere of \"" + OpensTonight.title + "\"", CarpetFrom, new Vector3(4, 3, 6), Footing(CarpetFrom + new Vector3(2.5f, 0, 0)), 270);
                premiereThing.Add(new Act { Name = "Walk the red carpet", Minutes = 1, Anim = "idle", Blocked = s => PalmBlocked(), OnDone = l => l.StartCoroutine(l.Premiere(OpensTonight)) });
            }
        }
        static void Gone(ref Thing t) { if (t != null) Destroy(t.gameObject); t = null; }

        void BuyStudio() => Hud.OpenDial("Summit Pictures", new List<RadialDial.Item>
        {
            new RadialDial.Item { Label = "Buy it", Tag = "$" + StudioPrice.ToString("N0"), Sub = "Six stages, a water tower and the gate", Icon = "clapper-board", Tint = Hud.Gold, Enabled = CanBuy(Save, StudioPrice), Pick = () => { if (Save.studio || !CanBuy(Save, StudioPrice)) return; Spend(StudioPrice, "Summit Pictures"); Save.studio = true; Sfx("jingle_money", 0.6f); Burst(StudioGate + Vector3.up * 5, Hud.Gold); Hud.Say("Summit Pictures is yours", Hud.Gold, 3.5f); if (!Shooting) Save.Write(); } },
            new RadialDial.Item { Label = "Not today", Sub = "It has stood here since 1926. It can wait", Icon = "cross-mark", Pick = () => { } },
        }, new RadialDial.Options { Icon = "clapper-board", Confirm = true, Text = "Other companies rent the stages for about $" + StudioRent.ToString("N0") + " a day. What you shoot yourself can make a lot more, or lose it." });

        // ---------- A new picture ----------

        void PickGenre()
        {
            var items = new List<RadialDial.Item>(); for (int i = 0; i < Genres.Length; i++) { int g = i; items.Add(new RadialDial.Item { Label = Genres[i].name, Icon = Genres[i].icon, Tint = Shapes.Hex(Genres[i].tint), Sub = "\"" + TitleFor(g) + "\"", Pick = () => PickStar(g) }); }
            Hud.OpenDial("What kind of picture?", items, new RadialDial.Options { Icon = "clapper-board" });
        }
        /// The next title of its kind that you haven't used.
        string TitleFor(int g) { var all = Genres[g].titles; int made = Save.films.FindAll(f => f.genre == g).Count; return all[made % all.Length] + (made < all.Length ? "" : " " + (made / all.Length + 1)); }

        void PickStar(int g)
        {
            var items = new List<RadialDial.Item>();
            for (int i = 0; i <= FilmStars.Length; i++)
            {
                int s = i; bool me = i == FilmStars.Length; int price = me ? 0 : FilmStars[i].price; string sub = me ? "Free, and nobody can stop you" : FilmStars[i].best == g ? "Born for this one" : "Best in: " + Genres[FilmStars[i].best].name.ToLowerInvariant();
                items.Add(new RadialDial.Item { Label = me ? "You" : FilmStars[i].name, Tag = me ? "$0" : "$" + price.ToString("N0"), Sub = sub, Icon = me ? "smiling-face-with-sunglasses" : new[] { "rose", "eyes", "boxing-glove", "crown" }[i], Tint = Shapes.Hex(!me && FilmStars[i].best == g ? "#3DDC97" : Genres[g].tint), Enabled = CanBuy(Save, price + FilmBudgets[0].cost), Pick = () => PickBudget(g, s) });
            }
            Hud.OpenDial("Who's the star?", items, new RadialDial.Options { Icon = "glowing-star" });
        }

        void PickBudget(int g, int star)
        {
            var items = new List<RadialDial.Item>(); int fee = star < FilmStars.Length ? FilmStars[star].price : 0;
            for (int i = 0; i < FilmBudgets.Length; i++) { int all = FilmBudgets[i].cost + fee; items.Add(new RadialDial.Item { Label = FilmBudgets[i].name, Tag = "$" + all.ToString("N0"), Sub = FilmBudgets[i].sub, Icon = FilmBudgets[i].icon, Tint = Hud.Gold, Enabled = CanBuy(Save, all), Pick = () => { if (!CanBuy(Save, all) || palmBusy) return; Spend(all, "Motion picture"); StartCoroutine(Shoot(new StudioFilm { title = TitleFor(g), genre = g, star = star, cost = all, day = Save.day + OpensAfter })); } }); }
            Hud.OpenDial("How big?", items, new RadialDial.Options { Icon = "money-bag", Confirm = true, Text = "\"" + TitleFor(g) + "\", with " + (star < FilmStars.Length ? FilmStars[star].name : "you") + ". The price has everybody in it." });
        }

        void ShowPictures()
        {
            var items = new List<RadialDial.Item>(); for (int i = Save.films.Count - 1; i >= 0 && items.Count < 8; i--) { var f = Save.films[i]; bool cut = Save.day < f.day; items.Add(new RadialDial.Item { Label = f.title, Tag = cut ? "in " + (f.day - Save.day) + (f.day - Save.day == 1 ? " day" : " days") : "$" + f.paid.ToString("N0"), Sub = (cut ? "Being cut" : f.paid >= f.cost ? "A hit" : Save.day - f.day < BoxOffice.Length ? "In the theaters now" : "Nobody came") + ", cost $" + f.cost.ToString("N0"), Icon = Genres[f.genre].icon, Tint = f.paid >= f.cost ? Hud.Mint : Shapes.Hex(Genres[f.genre].tint), Pick = () => { } }); }
            Hud.OpenDial("Your pictures", items, new RadialDial.Options { Icon = "clapper-board" });
        }

        // ---------- The shoot ----------

        Avatar StarOn(int star, Transform root) { if (star < FilmStars.Length) { var s = FilmStars[star]; return Avatar.Spawn(root, s.model, s.skin, s.hair, s.top, s.bottom, s.name); } var l = You.Look; return Avatar.Spawn(root, l.Model, l.Skin, l.Hair, l.Top, l.Bottom, Save.name); }

        /// The set stands across the lane from the camera: a painted sky and what goes in front of it.
        void BuildSet(Transform root, int genre)
        {
            var c = StudioSet; Material M(string hex, float shine = 0.15f) => Shapes.Mat(Shapes.Hex(hex), shine); Vector3 P(float x, float y, float z) => c + new Vector3(x, y, z); void B(float x, float y, float z, float w, float h, float d, string hex, float turn = 0) { var b = Shapes.Box(root, P(x, y + h / 2, z), new Vector3(w, h, d), M(hex), "Set"); b.transform.rotation = Quaternion.Euler(0, 0, turn); } void Ball(float x, float y, float z, float r, string hex, bool glow = false) { var o = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(o.GetComponent<Collider>()); o.name = "Set"; o.transform.SetParent(root, false); o.transform.position = P(x, y, z); o.transform.localScale = Vector3.one * r * 2; o.GetComponent<Renderer>().sharedMaterial = glow ? Shapes.Glow(Shapes.Hex(hex)) : M(hex); }
            // The sky in bands, on a timber frame with braces you only see from the side.
            string[][] skies = { new[] { "#F2B36B", "#E98A55", "#C45F4C" }, new[] { "#11152E", "#1B1F47", "#0B0D20" }, new[] { "#2B3340", "#222A36", "#171D27" }, new[] { "#FFB3A1", "#F78FA7", "#9C7BC9" }, new[] { "#3A4A3F", "#26332D", "#161E1C" }, new[] { "#F7A440", "#E2572E", "#7A2A22" } };
            for (int i = 0; i < 3; i++) B(0, i * 1.6f, 2.6f, 10, 1.6f, 0.12f, skies[genre][i]); foreach (float x in new[] { -5.05f, 5.05f }) B(x, 0, 2.6f, 0.12f, 4.9f, 0.18f, "#A8794C"); B(0, 4.8f, 2.6f, 10.2f, 0.12f, 0.18f, "#A8794C"); B(0, 0, 0.6f, 10, 0.03f, 4, new[] { "#C9965F", "#5A5F78", "#3A3E45", "#8E6E58", "#4A4F42", "#55504A" }[genre]);
            switch (genre)
            {
                case 0: B(2.7f, 0, 2, 3.6f, 2.7f, 0.4f, "#8A5A34"); B(2.7f, 2.7f, 1.95f, 4, 0.9f, 0.3f, "#A56B3C"); B(2.7f, 0, 1.75f, 1, 2, 0.1f, "#3A2416"); B(2.7f, 2.2f, 1.3f, 4, 0.1f, 1.5f, "#6E4526"); foreach (float x in new[] { 0.9f, 4.5f }) B(x, 0, 0.7f, 0.14f, 2.2f, 0.14f, "#6E4526"); foreach (var (x, h) in new[] { (-3.4f, 2.2f), (-1.9f, 1.3f) }) { B(x, 0, 2, 0.4f, h, 0.4f, "#4E7A46"); B(x - 0.45f, h * 0.45f, 2, 0.6f, 0.24f, 0.24f, "#4E7A46"); B(x - 0.65f, h * 0.45f, 2, 0.24f, 0.7f, 0.24f, "#4E7A46"); } Ball(-0.4f, 2.4f, 2.5f, 0.6f, "#FFE0A0", true); break;
                case 1: Ball(-2.8f, 3.3f, 2.4f, 0.9f, "#C9835A"); B(-2.8f, 3.27f, 2.3f, 3.2f, 0.06f, 0.5f, "#E9C79A", 14); for (int i = 0; i < 26; i++) Ball(-4.6f + i * 7 % 26 * 0.36f, 0.9f + i * 11 % 26 * 0.14f, 2.52f, 0.025f + i % 3 * 0.012f, "#FFFFFF", true); B(3.2f, 0, 1.6f, 2, 0.3f, 1.6f, "#C8CDD4"); B(3.2f, 0.3f, 1.6f, 1.3f, 2.3f, 1.1f, "#E6E9ED"); Ball(3.2f, 2.8f, 1.6f, 0.65f, "#E6E9ED"); Ball(3.2f, 1.9f, 1.05f, 0.26f, "#4FC3F7", true); foreach (float x in new[] { 2.2f, 4.2f }) B(x, 0, 1.6f, 0.16f, 1.2f, 0.7f, "#D2453A", x < 3 ? -14 : 14); break;
                case 2: for (int i = 0; i < 6; i++) { float h = 2 + i * 13 % 7 * 0.3f; B(-4.2f + i * 1.7f, 0, 2.4f, 1.5f, h, 0.2f, i % 2 == 0 ? "#141922" : "#1B212C"); for (int j = 0; j < 5; j++) if ((i * 3 + j) % 3 != 0) B(-4.6f + i * 1.7f + j % 2 * 0.6f, 0.7f + j / 2 * 0.6f, 2.28f, 0.22f, 0.3f, 0.04f, "#F2D27A"); } B(-3.2f, 0, 1.2f, 0.1f, 3, 0.1f, "#23272E"); Ball(-3.2f, 3.1f, 1.2f, 0.2f, "#FFE2A8", true); B(3.6f, 0, 1.3f, 1.4f, 1.1f, 0.8f, "#3F6B58"); break;
                case 3: Ball(-1.6f, 1.5f, 2.5f, 0.95f, "#FFE3B0", true); B(0, 0, 2.45f, 10, 1.2f, 0.06f, "#5B78B8"); for (int i = 0; i < 9; i++) B(-4.4f + i * 1.1f, 0, 1.7f, 0.1f, 1, 0.1f, "#F4EFE6"); B(0, 1, 1.7f, 9.4f, 0.1f, 0.16f, "#F4EFE6"); B(3.6f, 0, 1, 0.1f, 2.8f, 0.1f, "#2E3A44"); Ball(3.6f, 2.95f, 1, 0.22f, "#FFF1C9", true); break;
                case 4: B(1.6f, 0, 2.2f, 3.6f, 2.8f, 0.3f, "#2A2622"); B(1.6f, 2.5f, 2.15f, 2.6f, 2.6f, 0.26f, "#221E1B", 45); foreach (var (x, y) in new[] { (0.6f, 1.6f), (2.6f, 1.6f) }) B(x, y, 2, 0.6f, 0.8f, 0.05f, "#E8B84A"); B(1.6f, 0, 2, 0.8f, 1.9f, 0.06f, "#120E0C"); Ball(-2.8f, 3.6f, 2.5f, 0.6f, "#E9EFE0", true); for (int i = 0; i < 4; i++) { B(-4.2f + i * 1.1f, 0, 1.4f - i % 2 * 0.5f, 0.6f, 0.9f, 0.16f, "#7C837C", i % 2 * 8 - 4); } break;
                default: B(-3, 0, 1.5f, 1.2f, 1.2f, 1.2f, "#9C6B3E"); B(-3.4f, 1.2f, 1.5f, 1, 1, 1, "#A87545"); foreach (float x in new[] { 2.4f, 3.2f, 4 }) { B(x, 0, 1.6f, 0.62f, 0.95f, 0.62f, "#C2382C"); B(x, 0.42f, 1.6f, 0.64f, 0.1f, 0.64f, "#F0E4D0"); } foreach (var (x, y, r) in new[] { (0.2f, 1.5f, 0.9f), (0.9f, 2.1f, 0.7f), (-0.6f, 2, 0.6f), (0.2f, 2.8f, 0.5f) }) Ball(x, y, 2.4f, r, y > 2.5f ? "#5A4038" : x > 0.5f ? "#FFB23E" : "#FF7A2E", y <= 2.5f); break;
            }
            // The camera on its legs, two lamps, the director's chair.
            var iron = "#26282B"; B(1.4f, 1.35f, -5.4f, 0.36f, 0.42f, 0.8f, iron); B(1.4f, 1.45f, -4.9f, 0.2f, 0.2f, 0.3f, "#4A4E55"); foreach (float x in new[] { -0.4f, 0.4f }) B(1.4f + x * 0.6f, 0, -5.4f, 0.05f, 1.4f, 0.05f, iron, -x * 28); foreach (float x in new[] { -5.6f, 5.6f }) { B(x, 0, -2.2f, 0.07f, 3, 0.07f, iron); B(x, 2.9f, -2.2f, 0.7f, 0.6f, 0.4f, iron); Ball(x * 0.985f, 3.2f, -1.98f, 0.24f, "#FFF3CE", true); }
        }

        IEnumerator Shoot(StudioFilm f)
        {
            BeginPalmGame(); var c = Footing(StudioSet); Abroad.Feet = c.y; var root = new GameObject("The shoot").transform; root.SetParent(transform, false); BuildSet(root, f.genre); Vector3 At(float x, float z) => Footing(c + new Vector3(x, 0, z)); float hour = Save.minute;
            Avatar star = StarOn(f.star, root), other = Avatar.Spawn(root, f.genre == 3 && (f.star >= FilmStars.Length || !FilmStars[f.star].model.Contains("Female")) ? "Casual2_Female" : "Suit_Male", 3, 3, 8, 1, "Co-star"); var hats = f.genre == 0; if (hats) { HatOn.Put(star, "#E9E0CC"); HatOn.Put(other, "#2A2320"); }
            var crew = new List<Avatar>(); (float x, float z, string body, PocketPet.Gesture.Kind does)[] posts = { (1.4f, -6.3f, "Casual_Bald", PocketPet.Gesture.Kind.Film), (-3.6f, -3.6f, "Casual3_Female", PocketPet.Gesture.Kind.Clipboard), (4.4f, -3.8f, "Casual2_Male", PocketPet.Gesture.Kind.HoldLeft), (-5.2f, -4.4f, "Casual3_Male", PocketPet.Gesture.Kind.Arms) };
            for (int i = 0; i < posts.Length; i++) { var a = Avatar.Spawn(root, posts[i].body, (i * 2 + 1) % 6, i, 2 + i * 2, i % 3, "Crew"); a.transform.SetPositionAndRotation(At(posts[i].x, posts[i].z), Quaternion.Euler(0, Yaw(At(posts[i].x, posts[i].z), c), 0)); a.Play("idle", false, true); HandsOf(a).Set(posts[i].does); crew.Add(a); }
            var chair = At(-0.6f, -6.4f); You.Place(chair, 0); You.Look.Play("idle"); PalmCam(c + new Vector3(0, 1.35f, 0), 0, 8, 10.5f); Hud.Say("\"" + f.title + "\"", Shapes.Hex(Genres[f.genre].tint), 2.6f);
            float sum = 0;
            for (int take = 0; take < 3; take++)
            {
                studioTake = take + 1; star.transform.SetPositionAndRotation(At(-3.4f, 0.4f), Quaternion.Euler(0, 90, 0)); other.transform.SetPositionAndRotation(At(3, 0.4f), Quaternion.Euler(0, 270, 0)); HandsOf(star).Set(PocketPet.Gesture.Kind.None); HandsOf(other).Set(PocketPet.Gesture.Kind.None); star.Play("idle", false, true); other.Play("idle", false, true);
                PalmCam(c + new Vector3(0, 1.3f, 0), take == 0 ? 0 : take == 1 ? 16 : -18, 8 - take, take == 0 ? 10.5f : 8.4f); yield return new WaitForSeconds(0.7f); Sfx("ui_click_002", 0.9f); Hud.Say("Take " + (take + 1) + ". Action!", Color.white, 1.4f); StartCoroutine(Act_(f.genre, take, star, other, At)); yield return new WaitForSeconds(1.6f);
                float score = 0; if (StudioBot) { yield return new WaitForSeconds(2); score = 0.9f; } else yield return MiniMeter(new[] { "The entrance", "The big moment", "The ending" }[take], "Tap in the green to call cut at the perfect moment", 2.4f + take * 0.5f, 0.24f - take * 0.03f, p => score = MeterScore(p, 0.24f - take * 0.03f)); MiniClose();
                sum += score; Hud.Say(score > 0.95f ? "Cut! Perfect. Print it." : score > 0.7f ? "Cut! That's a good one." : score > 0.4f ? "Cut. It'll do." : "Cut. We'll fix it later.", score > 0.7f ? Hud.Mint : score > 0.4f ? Hud.Gold : Hud.Coral, 2); foreach (var a in crew) if (score > 0.7f && a != crew[0]) HandsOf(a).Set(PocketPet.Gesture.Kind.Clap); yield return new WaitForSeconds(1.7f); for (int i = 0; i < crew.Count; i++) HandsOf(crew[i]).Set(posts[i].does);
            }
            // Most of it is how you directed; the rest is casting, money on the screen, and luck.
            bool fits = f.star < FilmStars.Length && FilmStars[f.star].best == f.genre; float draw = f.star < FilmStars.Length ? FilmStars[f.star].draw : Mathf.Min(0.12f, Save.films.Count * 0.02f); studioScore = sum / 3;
            f.good = Mathf.Clamp01(studioScore * 0.68f + (fits ? 0.12f : 0) + draw + UnityEngine.Random.Range(-0.05f, 0.1f)); f.gross = Mathf.RoundToInt(f.cost * Mathf.Lerp(0.2f, 2.3f, Mathf.Pow(f.good, 1.4f)) * UnityEngine.Random.Range(0.85f, 1.2f) / 1000) * 1000;
            Save.films.Add(f); GainXp(Skill.Charisma, 40); Save[Need.Fun] += 25; Hud.Say("That's a wrap!", Hud.Gold, 2.6f); Burst(c + Vector3.up * 2, Hud.Gold); Sfx("jingle_skill", 0.7f); foreach (var a in crew) HandsOf(a).Set(PocketPet.Gesture.Kind.Clap); yield return new WaitForSeconds(2.6f);
            Destroy(root.gameObject); EndPalmGame(Footing(StudioSet + new Vector3(0, 0, -9)), 180); Toast("\"" + f.title + "\" opens at the Chinese Theatre in " + OpensAfter + " days. Come in the evening and walk the carpet."); if (!Shooting) Save.Write();
        }

        /// What happens in front of the camera.
        IEnumerator Act_(int genre, int take, Avatar star, Avatar other, Func<float, float, Vector3> at)
        {
            var one = HandsOf(star); var two = HandsOf(other); void Do(PocketPet.Gesture.Kind a, PocketPet.Gesture.Kind b) { if (star != null) one.Set(a); if (other != null) two.Set(b); }
            if (take == 0) { StartCoroutine(Step(star, at(-0.9f, 0.2f), 1.5f)); yield return Step(other, at(1.1f, 0.2f), 1.3f); Do(PocketPet.Gesture.Kind.Talk, PocketPet.Gesture.Kind.Arms); yield break; }
            star.transform.position = at(genre == 0 ? -2.6f : -0.7f, 0.2f); other.transform.position = at(genre == 0 ? 2.6f : 0.75f, 0.2f);
            if (take == 1) { var k = genre == 0 || genre == 2 ? PocketPet.Gesture.Kind.Aim : genre == 1 ? PocketPet.Gesture.Kind.Point : genre == 3 ? PocketPet.Gesture.Kind.Shake : genre == 4 ? PocketPet.Gesture.Kind.Point : PocketPet.Gesture.Kind.Box; Do(k, genre == 0 || genre >= 5 ? k : genre == 3 ? PocketPet.Gesture.Kind.Shake : PocketPet.Gesture.Kind.Talk); yield return new WaitForSeconds(2.4f); if (other != null && genre == 4) yield return Step(other, at(4.4f, -0.4f), 4); yield break; }
            Do(PocketPet.Gesture.Kind.Talk, PocketPet.Gesture.Kind.None); yield return new WaitForSeconds(1.2f); if (genre == 3) { StartCoroutine(Step(star, at(-3, 0.9f), 1.2f)); yield return Step(other, at(-2.2f, 0.9f), 1.2f); } else { Do(PocketPet.Gesture.Kind.Wave, PocketPet.Gesture.Kind.None); yield return Step(star, at(-4, 0.6f), genre == 5 ? 4 : 1.4f); }
        }

        /// A walk to a mark that nothing stands in the way of.
        IEnumerator Step(Avatar a, Vector3 to, float speed)
        {
            if (a == null) yield break; a.Play(speed > 2.5f ? "run" : "walk", false, true);
            while (a != null && Flat(to - a.transform.position).magnitude > 0.08f) { var d = Flat(to - a.transform.position); a.transform.rotation = Quaternion.RotateTowards(a.transform.rotation, Quaternion.LookRotation(d), 500 * Time.deltaTime); a.transform.position = Footing(Vector3.MoveTowards(a.transform.position, to, speed * Time.deltaTime)); yield return null; }
            if (a != null) a.Play("idle", false, true);
        }

        // ---------- The opening night ----------

        IEnumerator Premiere(StudioFilm f)
        {
            if (f == null || palmBusy) yield break; BeginPalmGame(); var from = Footing(CarpetFrom); var to = Footing(CarpetTo); Abroad.Feet = from.y; var root = new GameObject("Premiere").transform; root.SetParent(transform, false); var red = Shapes.Mat(Shapes.Hex("#B3122B"), 0.1f); var brass = Shapes.Mat(Shapes.Hex("#D9B24A"), 0.7f); var way = Flat(to - from).normalized; var side = new Vector3(way.z, 0, -way.x); float len = Flat(to - from).magnitude; Vector3 Lay(float l, float h, float w) => Mathf.Abs(way.x) > 0.5f ? new Vector3(l, h, w) : new Vector3(w, h, l);      // long the way you walk
            Shapes.Box(root, (from + to) / 2 + Vector3.up * 0.06f, Lay(len + 2, 0.03f, 3.2f), red, "Red carpet"); var fans = new List<Avatar>(); var flash = new GameObject("Flash").AddComponent<Light>(); flash.transform.SetParent(root, false); flash.type = LightType.Point; flash.range = 14; flash.color = new Color(0.9f, 0.95f, 1); flash.intensity = 0; flash.shadows = LightShadows.None;
            for (int i = 0; i < 12; i++)
            {
                int e = i % 2 == 0 ? 1 : -1; var p = from + way * (2 + i / 2 * 2.7f) + side * e * 2.9f; if (i % 4 < 2) { Shapes.Box(root, from + way * (2 + i / 2 * 2.7f) + side * e * 2 + Vector3.up * 0.5f, new Vector3(0.07f, 1, 0.07f), brass, "Post"); Shapes.Box(root, from + way * (4.7f + i / 2 * 2.7f) + side * e * 2 + Vector3.up * 0.8f, Lay(5.4f, 0.05f, 0.05f), red, "Rope"); }
                var kind = Avatar.Bodies[(i * 5 + 1) % Avatar.Bodies.Length]; var a = Avatar.Spawn(root, kind.model, i * 5 % 6, i % 6, i * 7 % 10, i % 4, "Fan"); p = Footing(p); a.transform.SetPositionAndRotation(p, Quaternion.LookRotation(-side * e)); a.Play("idle", false, true); HandsOf(a).Set(i % 3 == 0 ? PocketPet.Gesture.Kind.Film : i % 3 == 1 ? PocketPet.Gesture.Kind.Clap : PocketPet.Gesture.Kind.Wave); fans.Add(a);
            }
            var star = f.star < FilmStars.Length ? StarOn(f.star, root) : null; You.Look.Play("walk"); star?.Play("walk", false, true); Hud.Say("\"" + f.title + "\" opens tonight", Hud.Gold, 3); float next = 0, t = 0;
            for (float s = 0; s < len - 1;)
            {
                float dt = Mathf.Min(Time.deltaTime, 0.05f); s += 1.5f * dt; t += dt; var p = Footing(from + way * s + side * (star != null ? 0.55f : 0)); You.Place(p, Quaternion.LookRotation(way).eulerAngles.y); if (You.Look.Current != "walk") You.Look.Play("walk"); if (star != null) star.transform.SetPositionAndRotation(Footing(from + way * s - side * 0.55f), Quaternion.LookRotation(way));
                PalmCam(p + Vector3.up * 1.25f, Quaternion.LookRotation(-way).eulerAngles.y + Mathf.Lerp(-34, 30, s / len), 7, 6.2f); if (t > next) { next = t + UnityEngine.Random.Range(0.15f, 0.55f); flash.transform.position = p + side * (UnityEngine.Random.value < 0.5f ? 3 : -3) + Vector3.up * 1.7f; flash.intensity = 5; Sfx("ui_click_002", 0.15f); } flash.intensity = Mathf.MoveTowards(flash.intensity, 0, dt * 45); yield return null;
            }
            You.Look.Play("idle"); f.walked = true; f.gross = Mathf.RoundToInt(f.gross * 1.15f); Save[Need.Fun] += 20; Save[Need.Social] += 25; GainXp(Skill.Charisma, 30); Hud.Say(f.good > 0.75f ? "They're standing. They won't stop clapping." : f.good > 0.5f ? "They laughed in the right places." : "Somebody coughed. For two hours.", f.good > 0.5f ? Hud.Mint : Hud.Coral, 3.4f); yield return new WaitForSeconds(1.6f);
            Destroy(root.gameObject); Gone(ref premiereThing); EndPalmGame(Footing(CarpetFrom + new Vector3(2.5f, 0, 0)), 90); if (!Shooting) Save.Write();
        }

        /// Every morning: rent from the stages, last night's tickets.
        void StudioNewDay()
        {
            if (!Save.studio) return; Earn(StudioRent, "Studio rent");
            foreach (var f in Save.films)
            {
                int age = Save.day - f.day; if (age == 0) { var at = CarpetFrom; Notify("film" + f.day, "Summit Pictures", "\"" + f.title + "\" opens tonight at the Chinese Theatre. The carpet's out from six.", "Take me there", () => SetWaypoint(at, "The premiere"), 6); }
                // Days you slept or flew through count too.
                float share = 0; for (int i = 0; i < BoxOffice.Length && i < age; i++) share += BoxOffice[i]; int due = Mathf.RoundToInt(f.gross * share) - f.paid; if (age < 1 || due <= 0) continue; f.paid += due; Earn(due, "Box office"); Toast("\"" + f.title + "\" took $" + due.ToString("N0") + (age >= BoxOffice.Length ? ". All in: $" + f.paid.ToString("N0") + " on $" + f.cost.ToString("N0") + "." : "."));
            }
        }

        /// Test tour "weststudio" (2670-2689): buying it, a set of every kind, a whole shoot, the red carpet and four nights of tickets.
        IEnumerator StudioTour(Func<string, float, IEnumerator> snap, Action<string> note)
        {
            int bad = 0; void Check(string what, bool ok, string more = "") { if (!ok) bad++; note((ok ? "PASS  " : "FAIL  ") + what + (more != "" ? ": " + more : "")); } yield return WestMeets(); if (InCar) ExitCar(); Save.minute = 14 * 60; Save.money = 20000000; Save.studio = false; Save.films.Clear(); Save.wanted = 0;
            Abroad.Feet = West.TownY; WestRush(StudioGate, 260); You.Place(Footing(StudioGate + new Vector3(3, 0, 2)), 270); studioAt = 0; for (int i = 0; i < 90 && studioThing == null; i++) yield return null; Check("the gate can be tapped", studioThing != null); Check("room to stand at the gate", studioThing != null && Town.Walkable(studioThing.Stand)); PalmCam(StudioGate + Vector3.up * 3, 270, 6, 16); yield return snap("2670-gate", 1);
            BuyStudio(); yield return snap("2671-buy", 1); Hud.CloseModal(); yield return null; Save.studio = true; PickGenre(); yield return snap("2672-kinds", 1); Hud.CloseModal(); yield return null; PickStar(5); yield return snap("2673-stars", 1); Hud.CloseModal(); yield return null; PickBudget(5, 2); yield return snap("2674-how-big", 1); Hud.CloseModal(); yield return null;
            for (int g = 0; g < Genres.Length; g++) { var root = new GameObject("Set").transform; root.SetParent(transform, false); BuildSet(root, g); PalmCam(Footing(StudioSet) + new Vector3(0, 1.3f, 0), 0, 8, 10.5f); yield return snap("268" + g + "-set-" + Genres[g].name.ToLowerInvariant().Replace(' ', '-'), 0.6f); Destroy(root.gameObject); }
            StudioBot = true; var f = new StudioFilm { title = TitleFor(0), genre = 0, star = 2, cost = 2050000, day = Save.day + OpensAfter }; StartCoroutine(Shoot(f)); yield return null; float t = 0; int shot = 0; while (palmBusy && t < 90) { t += Time.deltaTime; if (studioTake > shot && miniPanel == null) { shot = studioTake; yield return new WaitForSeconds(2.6f); yield return snap("267" + (4 + shot) + "-take-" + shot, 0); } else yield return null; } Check("the shoot ends", !palmBusy && Save.films.Count == 1, t.ToString("0") + " s"); Check("it can lose or win", f.gross > 0, "good " + f.good.ToString("0.00") + ", takes $" + f.gross.ToString("N0"));
            Save.day = f.day; Save.minute = 20 * 60; WestRush(CarpetFrom, 260); You.Place(Footing(CarpetFrom + new Vector3(4, 0, 0)), 270); studioAt = 0; for (int i = 0; i < 90 && premiereThing == null; i++) yield return null; Check("the carpet is out", premiereThing != null); int blocked = 0; for (float s = 0; s <= 1; s += 0.05f) if (!Town.Walkable(Vector3.Lerp(CarpetFrom, CarpetTo, s))) blocked++; Check("nothing stands on the carpet", blocked == 0, blocked + " spots");
            StartCoroutine(Premiere(f)); yield return null; t = 0; bool pic = false; while (palmBusy && t < 400) { t += Time.deltaTime; if (!pic && t > 5) { pic = true; yield return snap("2679-red-carpet", 0); } else yield return null; } Check("walked", f.walked);
            int had = Save.money; for (int i = 1; i <= 4; i++) { Save.day++; StudioNewDay(); } Check("four nights pay it all", Mathf.Abs(f.paid - f.gross) <= 2 && Save.money - had >= f.gross + StudioRent * 4 - 4, "$" + f.paid.ToString("N0")); Save.day++; int was = f.paid; StudioNewDay(); Check("and then no more", f.paid == was); StudioBot = false; note(bad == 0 ? "ALL GOOD" : bad + " wrong");
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// The phone: twelve picture apps, where you are right now, and the newest place you own. Every app opens
    /// as one wide page (PhonePage) made of photo cards, so nothing is a list of words.
    public partial class Life
    {
        const float PageW = 1660, PageH = 780, PhoneW = 1600, PhoneH = 640;
        static readonly Color Panel1 = Shapes.Hex("#1E2842"), Panel2 = Shapes.Hex("#2E3B5E"), Purple = Shapes.Hex("#6B45C6");

        // ---------- Pictures ----------

        static readonly Dictionary<string, Sprite> placePhotos = new Dictionary<string, Sprite>();
        float photosIdle;

        // A page may show a hundred of these. The first few come at once, the rest one after another while the page is
        // already up, and only once they're on the screen (a list of all of them held the game up for three seconds).
        class LatePhoto { public Image Img; public string Key; public Vector2 Card; public Sprite Art; }
        const string Later = "later:";
        const int AtOnce = 3;
        static readonly List<LatePhoto> latePhotos = new List<LatePhoto>();
        static readonly Dictionary<string, Sprite> laterSprites = new Dictionary<string, Sprite>();
        static readonly Vector3[] photoCorners = new Vector3[4];
        static ResourceRequest photoComing; static string photoComingKey;
        static int photoFrame, photosNow;

        /// The photo of a place, taken in the game (Resources/PocketPet/Places). Null when there isn't one.
        /// When many are asked for at once it's a stand-in that ShowPhoto swaps for the real one.
        static Sprite PlacePhoto(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            if (placePhotos.TryGetValue(key, out var s)) return s;
            if (photoFrame != Time.frameCount) { photoFrame = Time.frameCount; photosNow = 0; }
            if (++photosNow > AtOnce)
            {
                if (!laterSprites.TryGetValue(key, out var later) || later == null) { laterSprites[key] = later = Sprite.Create(Texture2D.blackTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f)); later.name = Later + key; }
                return later;
            }
            return KeepPhoto(key, Resources.Load<Texture2D>("PocketPet/Places/" + key));
        }

        static Sprite KeepPhoto(string key, Texture2D tex) => placePhotos[key] = tex == null ? null : Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect);

        /// Puts a place's photo in a frame of this size, now or as soon as it's there. Without one, the art takes its place.
        static void ShowPhoto(Image img, Sprite photo, Vector2 frame, Sprite art = null)
        {
            if (photo.name.StartsWith(Later)) { img.enabled = false; latePhotos.Add(new LatePhoto { Img = img, Key = photo.name.Substring(Later.Length), Card = frame, Art = art }); return; }
            img.enabled = true; img.sprite = photo; float s = Mathf.Max(frame.x / photo.rect.width, frame.y / photo.rect.height); Ui.Place(img.rectTransform, Center, Center, Vector2.zero, photo.rect.size * s);
        }

        /// The photos leave memory a few seconds after the last page that showed them is closed.
        void PhotosTick()
        {
            LatePhotosTick();
            if (Hud.Busy || placePhotos.Count == 0) { photosIdle = 0; return; }
            photosIdle += Time.unscaledDeltaTime;
            if (photosIdle < 4 || photoComing != null) return;
            foreach (var s in placePhotos.Values) if (s != null) { var tex = s.texture; Destroy(s); Resources.UnloadAsset(tex); }
            placePhotos.Clear();
        }

        void LatePhotosTick()
        {
            if (photoComing != null)
            {
                if (!photoComing.isDone) return;
                if (!placePhotos.ContainsKey(photoComingKey)) KeepPhoto(photoComingKey, photoComing.asset as Texture2D);
                photoComing = null;
            }
            for (int i = 0; i < latePhotos.Count; i++)
            {
                var l = latePhotos[i];
                if (l.Img == null) { latePhotos.RemoveAt(i--); continue; }
                if (placePhotos.TryGetValue(l.Key, out var s))
                {
                    latePhotos.RemoveAt(i--);
                    if (s != null) ShowPhoto(l.Img, s, l.Card); else if (l.Art != null) Hud.Art(l.Img.transform.parent, l.Art, new Vector2(0, l.Card.y * 0.13f), Mathf.Min(l.Card.x * 0.55f, l.Card.y * 0.5f));
                    continue;
                }
                if (photoComing != null) continue;
                ((RectTransform)l.Img.transform.parent).GetWorldCorners(photoCorners);
                if (photoCorners[1].y < -Screen.height * 0.3f || photoCorners[0].y > Screen.height * 1.3f) continue;
                photoComingKey = l.Key; photoComing = Resources.LoadAsync<Texture2D>("PocketPet/Places/" + l.Key);
            }
        }

        static readonly Dictionary<string, Sprite> flagArt = new Dictionary<string, Sprite>();

        /// The flag of a country: "" is home.
        static Sprite FlagOf(string land)
        {
            string key = land == "norrland" ? "sweden" : land;
            if (flagArt.TryGetValue(key, out var s) && s != null) return s;
            const int w = 60, h = 40;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[w * h];
            Color32 red = Shapes.Hex("#C8313E"), white = Shapes.Hex("#FFFFFF"), blue = Shapes.Hex("#2B3F77"), sb = Shapes.Hex("#1F62A8"), gold = Shapes.Hex("#FFCD1F"), green = Shapes.Hex("#1E9150");
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int top = h - 1 - y;
                    Color32 c;
                    if (key == "italy") c = x < w / 3 ? green : x < w * 2 / 3 ? white : red;
                    else if (key == "west" || key == WestEstate.CA) c = BearFlag(x, top, white, red, green);
                    else if (key == WestEstate.TX) c = LoneStar(x, top, white, red, blue);
                    else if (key == WestEstate.CO) c = ColoradoFlag(x, top, white, red, blue, gold);
                    else if (key == "sweden") c = x >= 18 && x < 26 || y >= 16 && y < 24 ? gold : sb;
                    else if (top < 22 && x < 27) c = (x % 6 == 3 || x % 6 == 2) && (top % 6 == 3 || top % 6 == 2) ? white : blue;
                    else c = top * 13 / h % 2 == 0 ? red : white;
                    // Round corners.
                    float dx = Mathf.Max(0, Mathf.Max(6 - x, x - (w - 7))), dy = Mathf.Max(0, Mathf.Max(6 - y, y - (h - 7)));
                    c.a = (byte)(255 * Mathf.Clamp01(6.5f - Mathf.Sqrt(dx * dx + dy * dy)));
                    px[y * w + x] = c;
                }
            tex.SetPixels32(px); tex.Apply(false, true);
            return flagArt[key] = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect);
        }

        static Sprite fade;
        /// Clear at the top, dark at the bottom, so words read on any photo.
        static Sprite Fade
        {
            get
            {
                if (fade != null) return fade;
                var tex = new Texture2D(1, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                for (int y = 0; y < 64; y++) tex.SetPixel(0, y, new Color(0.04f, 0.06f, 0.11f, 0.94f * Mathf.Pow(1 - y / 63f, 1.25f)));
                tex.Apply(false, true);
                return fade = Sprite.Create(tex, new Rect(0, 0, 1, 64), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect);
            }
        }

        // ---------- Pieces every page is made of ----------

        static void At(RectTransform r, float x, float y, float w, float h) => Ui.Place(r, TopLeft, TopLeft, new Vector2(x, -y), new Vector2(w, h));

        static Text Words(Transform p, string text, float x, float y, float w, float h, int size, Color c, TextAnchor anchor = TextAnchor.MiddleLeft, bool bold = true)
        {
            var t = Ui.Label("Words", p, text, size, c, bold, anchor);
            Hud.Fit(t, Mathf.Max(10, size / 2)); t.raycastTarget = false; At(t.rectTransform, x, y, w, h);
            return t;
        }

        static Image Pic(Transform p, string icon, float x, float y, float size) => Pic(p, ActIcons.Art(icon), x, y, size);
        static Image Pic(Transform p, Sprite art, float x, float y, float size)
        {
            var i = Hud.Art(p, art, Vector2.zero, size); At(i.rectTransform, x, y, size, size);
            return i;
        }

        static void Flag(Transform p, string land, float x, float y, float w)
        {
            var i = Ui.Rect("Flag", p).gameObject.AddComponent<Image>(); i.sprite = FlagOf(land); i.raycastTarget = false; At(i.rectTransform, x, y, w, w * 2 / 3);
        }

        static Image Box(Transform p, float x, float y, float w, float h, Color c, Action click = null)
        {
            var b = Ui.Panel("Box", p, c, false, 1.8f); At(b.rectTransform, x, y, w, h);
            if (click == null) b.raycastTarget = false;
            else b.gameObject.AddComponent<Button>().onClick.AddListener(() => { Sfx("ui_click_002", 0.5f); click(); });
            return b;
        }

        /// A photo you can tap, darker at the bottom for words. Without a photo it's a colored card with a picture.
        static RectTransform PhotoCard(Transform p, float x, float y, float w, float h, Sprite photo, Sprite art, Color tint, bool picked, Action click)
        {
            var rim = Ui.Panel("Photo card", p, picked ? Hud.Mint : new Color(1, 1, 1, 0.05f), false, 1.5f); At(rim.rectTransform, x, y, w, h);
            if (click != null) rim.gameObject.AddComponent<Button>().onClick.AddListener(() => { Sfx("ui_click_002", 0.5f); click(); }); else rim.raycastTarget = false;
            var inner = Ui.Panel("Frame", rim.transform, Color.Lerp(tint, new Color(0.09f, 0.11f, 0.18f), photo != null ? 1 : 0.35f), false, 1.6f);
            inner.raycastTarget = false; float edge = picked ? 5 : 0; Ui.Stretch(inner.rectTransform, edge, edge, edge, edge);
            inner.gameObject.AddComponent<Mask>();
            if (photo != null)
            {
                var img = Ui.Rect("Photo", inner.transform).gameObject.AddComponent<Image>(); img.raycastTarget = false;
                ShowPhoto(img, photo, new Vector2(w, h), art);
            }
            else if (art != null) Hud.Art(inner.transform, art, new Vector2(0, h * 0.13f), Mathf.Min(w * 0.55f, h * 0.5f));
            var dark = Ui.Rect("Fade", inner.transform).gameObject.AddComponent<Image>(); dark.sprite = Fade; dark.raycastTarget = false;
            dark.rectTransform.anchorMin = Vector2.zero; dark.rectTransform.anchorMax = new Vector2(1, photo != null ? 0.72f : 0.5f); dark.rectTransform.offsetMin = dark.rectTransform.offsetMax = Vector2.zero;
            return rim.rectTransform;
        }

        /// A name and a short line at the bottom of a card.
        static void CardWords(RectTransform card, string title, string sub, int size = 24, float lift = 0)
        {
            float w = card.sizeDelta.x, h = card.sizeDelta.y; bool two = !string.IsNullOrEmpty(sub);
            Words(card, title, 16, h - lift - (two ? size * 2 + 20 : size + 22), w - 28, size + 10, size, Color.white);
            if (two) Words(card, sub, 16, h - lift - size * 0.75f - 18, w - 28, size * 0.75f + 8, Mathf.RoundToInt(size * 0.72f), new Color(0.8f, 0.85f, 0.94f), TextAnchor.MiddleLeft, false);
        }

        /// A dark tag with a flag and a word, for the corner of a photo.
        static void FlagTag(Transform p, string land, string text, float x, float y)
        {
            var t = Ui.Label("Text", p, text, 20, Color.white, true, TextAnchor.MiddleLeft); t.raycastTarget = false; float w = t.preferredWidth + 74;
            var bg = Ui.Panel("Tag", p, new Color(0.06f, 0.08f, 0.14f, 0.88f), false, 1.8f); bg.raycastTarget = false; At(bg.rectTransform, x, y, w, 46);
            Flag(bg.transform, land, 12, 10, 38); t.transform.SetParent(bg.transform, false); At(t.rectTransform, 60, 0, w - 60, 46);
        }

        static void PriceTag(Transform p, string text, float x, float y)
        {
            var t = Ui.Label("Text", p, text, 21, Hud.Ink, true); t.raycastTarget = false; float w = t.preferredWidth + 30;
            var bg = Ui.Panel("Price", p, Hud.Gold, false, 1.7f); bg.raycastTarget = false; At(bg.rectTransform, x, y, w, 42);
            t.transform.SetParent(bg.transform, false); Ui.Stretch(t.rectTransform);
        }

        /// A button with its picture beside the word.
        static RectTransform IconButton(Transform p, float x, float y, float w, float h, string icon, string text, Color bg, Color ink, Action click, int size = 26)
        {
            var b = Box(p, x, y, w, h, bg, click); float art = Mathf.Min(h - 22, size * 1.5f);
            var t = Ui.Label("Text", b.transform, text, size, ink, true, TextAnchor.MiddleLeft); t.raycastTarget = false;
            float tw = Mathf.Min(t.preferredWidth + 6, w - art - 40), x0 = (w - art - 12 - tw) / 2;
            Hud.Fit(t, 12); At(t.rectTransform, x0 + art + 12, 0, tw, h); Pic(b.transform, icon, x0, (h - art) / 2, art);
            return b.rectTransform;
        }

        static void Badge(Transform p, int n, float right, float y)
        {
            if (n <= 0) return;
            var b = Ui.Panel("Badge", p, Shapes.Hex("#E5484D"), true); b.type = Image.Type.Simple; b.raycastTarget = false;
            Ui.Place(b.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-right, -y), new Vector2(38, 38));
            Ui.Stretch(Ui.Label("N", b.transform, n > 99 ? "99" : n.ToString(), 20, Color.white, true).rectTransform);
        }

        /// A chip with a country's flag, its name and how many things are there.
        static float LandChip(Transform p, float x, float y, string land, string name, int count, bool on, Action click)
        {
            float w = 74 + name.Length * 13 + (count >= 0 ? 48 : 12); var b = Box(p, x, y, w, 62, on ? Hud.Mint : Panel1, click);
            Flag(b.transform, land, 14, 18, 40); Words(b.transform, name, 64, 0, name.Length * 13 + 14, 62, 22, on ? Hud.Ink : Color.white);
            if (count >= 0)
            {
                var c = Ui.Panel("Count", b.transform, on ? Hud.Ink : Hud.Mint, true); c.type = Image.Type.Simple; c.raycastTarget = false;
                At(c.rectTransform, w - 46, 13, 36, 36); Ui.Stretch(Ui.Label("N", c.transform, count.ToString(), 18, on ? Color.white : Hud.Ink, true).rectTransform);
            }
            return w + 12;
        }

        /// A sideways or up-and-down strip you can drag, for more cards than fit.
        static RectTransform Drag(Transform p, float x, float y, float w, float h, Vector2 size, string key)
        {
            var view = Ui.Rect("Viewport", p); At(view, x, y, w, h);
            view.gameObject.AddComponent<RectMask2D>();
            var hit = view.gameObject.AddComponent<Image>(); hit.color = new Color(0, 0, 0, 0);
            var content = Ui.Rect("Content", view); Ui.Place(content, TopLeft, TopLeft, Vector2.zero, size);
            var scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = size.x > w + 1; scroll.vertical = size.y > h + 1; scroll.viewport = view; scroll.content = content; scroll.scrollSensitivity = 30;
            KeepScroll(scroll, key);
            return content;
        }

        /// One page of the phone. The button on the left goes back to the ten apps (or wherever `back` says).
        RectTransform PhonePage(string title, string icon, Action back = null)
        {
            var card = Hud.OpenModal("", new Vector2(PageW, PageH), out _);
            Hud.Back = null;
            card.GetComponent<Image>().color = PhoneBg;
            foreach (Transform c in card) if (c.name == "Body") c.gameObject.SetActive(false);
            float x = 30;
            if (icon != null)
            {
                if (back != null) Pic(Box(card, 30, 20, 68, 68, Panel2, back).transform, "left-arrow", 14, 14, 40);
                else
                {
                    // The ten apps: four little squares.
                    var grid = Box(card, 30, 20, 68, 68, Panel2, OpenPhone);
                    for (int i = 0; i < 4; i++) { var d = Ui.Panel("Dot", grid.transform, Color.white, false, 6f); d.raycastTarget = false; At(d.rectTransform, 18 + i % 2 * 18, 18 + i / 2 * 18, 14, 14); }
                }
                Pic(card, icon, 116, 26, 54); Words(card, title, 184, 22, 760, 62, 36, Color.white);
            }
            else Words(card, title, x + 4, 22, 600, 62, 38, Color.white);
            // Clean and dirty cash.
            float r = PageW - 100;
            void Cash(string text, Color bg, Color ink)
            {
                var t = Ui.Label("Text", card, text, 23, ink, true); t.raycastTarget = false; float w = t.preferredWidth + 40; r -= w;
                var b = Ui.Panel("Cash", card, bg, false, 1.5f); b.raycastTarget = false; At(b.rectTransform, r, 28, w, 50); r -= 14;
                t.transform.SetParent(b.transform, false); Ui.Stretch(t.rectTransform);
            }
            if (Save.dirty > 0 || Save.dealOn) Cash("$" + Save.dirty.ToString("N0"), Purple, Color.white);
            Cash("$" + Save.money.ToString("N0"), Hud.Gold, Hud.Ink);
            var body = Ui.Rect("Page", card); At(body, 30, 110, PhoneW, PhoneH);
            return body;
        }

        /// Opens one of the older, detailed screens from a page, with an arrow back to that page.
        void OpenFrom(Action page, Action open) { Hud.CloseModal(); Hud.Back = page; open(); }

        string ClockText { get { int h = (int)(Save.minute / 60) % 24, m = (int)Save.minute % 60; return $"{(h % 12 == 0 ? 12 : h % 12)}:{m:00} {(h < 12 ? "AM" : "PM")}"; } }

        // ---------- The home screen ----------

        void OpenPhone()
        {
            if (Locked && !(InPrison && Save.cellPhone)) { Toast(InMine ? "They took your phone up on the road" : "They took your phone. There's one on the wall"); return; }
            var body = PhonePage(ClockText + "   " + DayName(Save.day), null);
            const float left = 490, gap = 16;

            // Where you are: a small live map.
            string land = Save.abroad; var me = MapMe;
            var here = PhotoCard(body, 0, 0, left, 262, null, null, new Color(0.1f, 0.13f, 0.2f), false, () => OpenMap());
            if (MeOnMap(land)) { MapInto(here, land, Flat2(me), 0.55f, left, 262); YouDot(here, left / 2, 131); }
            ShadeBottom(here);
            Words(here, "You are here", 18, 172, 300, 28, 19, Color.white);
            Flag(here, land, 18, 208, 45); Words(here, WhereAmI(), 74, 202, left - 90, 42, 25, Color.white);

            // A decision that's waiting, or else your newest place.
            var wait = Waiting(); float bh = PhoneH - 262 - gap;
            if (wait.Count > 0)
            {
                var b = wait[0]; var where = PlaceOf(b.id); int n = EmpireBadge();
                var ask = PhotoCard(body, 0, 262 + gap, left, bh, PhotoOf(where), ArtOf(where), ColorOf(where), false, () => OpenBusinesses(b.id));
                var tag = Ui.Panel("Needs you", ask, Hud.Coral, false, 1.8f); tag.raycastTarget = false; At(tag.rectTransform, 16, 16, 230, 48); Ui.Stretch(Ui.Label("N", tag.transform, n == 1 ? "Needs you" : n + " need you", 23, Color.white, true).rectTransform);
                CardWords(ask, where.Name, b.evt >= 0 ? EventOf(b, DefOf(b), b.evt).Title : Reports[b.report].title, 28, 88);
                IconButton(ask, 16, bh - 92, left - 32, 76, "bell", "Decide", Hud.Mint, Hud.Ink, () => OpenBusinesses(b.id), 27);
            }
            else
            {
                var p = LatestPlace;
                var big = PhotoCard(body, 0, 262 + gap, left, PhoneH - 262 - gap, PhotoOf(p), ArtOf(p), ColorOf(p), false, () => OpenPlace(p));
                FlagTag(big, p.Land, p.Land == Save.abroad ? "Yours" : p.Land == "" ? "Back home" : "It's in " + LandName(p.Land), 16, 16);
                CardWords(big, p.Name, WhereOf(p), 28, 88);
                IconButton(big, 16, PhoneH - 262 - gap - 92, left - 32, 76, "compass", "Take me there", Hud.Mint, Hud.Ink, () => TakeMeThere(p), 27);
            }

            // The twelve apps, and the story once it has begun.
            bool story = Tale.copied || StoryOn || Tale.next > 0; int across = story ? 7 : 6; const float x0 = left + 24; float w = (PhoneW - x0 - gap * (across - 1)) / across, h = (PhoneH - gap) / 2;
            int k = 0;
            RectTransform App(string name, string icon, string photo, string color, Action open, int badge = 0)
            {
                var c = PhotoCard(body, x0 + k % across * (w + gap), k / across * (h + gap), w, h, PlacePhoto(photo), null, Shapes.Hex(color), false, open);
                Pic(c, icon, 16, h - 142, 74); Words(c, name, 18, h - 60, w - 26, 40, 24, Color.white); Badge(c, badge, 12, 12); k++; return c;
            }
            if (story) App("Story", "clapper-board", null, "#7A1F2B", OpenStoryApp, !StoryOn && StoryReady ? 1 : 0);
            App("Map", "world-map", "app-map", "#3FA8A0", () => OpenMap());
            App("My Places", "key", "app-places", "#D97757", OpenMyPlaces);
            App("Businesses", "chart-increasing", "halden", "#2E8C5A", () => OpenBusinesses(), EmpireBadge());
            App("For Sale", "house-with-garden", "app-sale", "#C9A227", OpenForSale);
            App("Travel", "airplane", "app-travel", "#2D6CDF", OpenTravelApp, HasTicket ? 1 : 0);
            App("Rides", "automobile", "app-rides", "#E8562A", OpenRidesApp);
            App("Work", "briefcase", "app-work", "#8E6CDE", OpenWorkApp, Save.glimDeal >= 0 ? 1 : 0);
            App("People", "speech-balloon", "app-people", "#4F7CC7", () => OpenPeopleApp(), Unread);
            App("Money", "money-bag", "app-money", "#2E8C5A", OpenMoneyApp, (Save.billsDue > 0 ? 1 : 0) + (R.missed > 0 ? 1 : 0));
            App("Me", "t-shirt", "app-me", "#B05CC8", OpenMeApp);
            if (Save.dealOn) App("Stash", "herb", "app-street", "#5E4B8B", OpenStreetApp, (Stock() <= 3 ? 1 : 0) + (Save.mktEvents.Exists(e => e.start == Save.day) ? 1 : 0));
            if (Save.dealOn) { var crew = App("Crew", "man-running", "", "#6B45C6", OpenCrewApp, Save.turfHit >= 0 ? 1 : 0); string lead = RunnerName(0); CrewFace(crew, 14, 14, w - 28, lead, "#3D5A80"); }
            else App("Skills", "person-lifting-weights", "gym", "#4F7CC7", () => OpenFrom(OpenPhone, Hud.ShowSkills));
            if (!Save.dealOn) App("Together", "red-heart", "app-together", "#FF5C8A", () => OpenFrom(OpenPhone, OpenTogether));
        }

        static void ShadeBottom(RectTransform card)
        {
            var dark = Ui.Rect("Fade", card).gameObject.AddComponent<Image>(); dark.sprite = Fade; dark.raycastTarget = false;
            dark.rectTransform.anchorMin = Vector2.zero; dark.rectTransform.anchorMax = new Vector2(1, 0.75f); dark.rectTransform.offsetMin = new Vector2(3, 3); dark.rectTransform.offsetMax = new Vector2(-3, 0);
        }

        /// The street or area you're in, with the country when it isn't home.
        string WhereAmI()
        {
            string land = Save.abroad;
            if (airIn != null) return AirportName(land);
            var at = MapMe; string name = land == "" ? Town.District(at) : LandMap.Of(land)?.DistrictAt(at) ?? CityOf(land);
            return land == "" ? name : name + ", " + StateAt(land, Flat2(at));
        }
    }
}

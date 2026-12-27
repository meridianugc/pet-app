using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Pictures of the guns: real photos (Resources/PocketPet/GunPhotos/key_1, key_2...), and a studio
    /// render of our own model (GunRenders/key). Every picture is 2:1. credits.txt names each photo's
    /// author, licence and source: file|author|licence|page.
    public static class GunArt
    {
        static readonly Dictionary<string, List<(Texture2D tex, string credit)>> cache = new Dictionary<string, List<(Texture2D, string)>>();
        static Dictionary<string, string> credits;

        /// Photos first, then the render of the model.
        public static List<(Texture2D tex, string credit)> All(string key)
        {
            if (cache.TryGetValue(key, out var list)) return list;
            if (credits == null)
            {
                credits = new Dictionary<string, string>();
                var file = Resources.Load<TextAsset>("PocketPet/GunPhotos/credits");
                if (file != null)
                    foreach (var line in file.text.Split('\n'))
                    {
                        var p = line.Trim().Split('|');
                        if (p.Length >= 3) credits[p[0]] = "Photo: " + p[1] + " · " + p[2];
                    }
            }
            list = new List<(Texture2D, string)>();
            for (int i = 1; i <= 5; i++)
            {
                var t = Resources.Load<Texture2D>("PocketPet/GunPhotos/" + key + "_" + i);
                if (t == null) break;
                list.Add((t, credits.TryGetValue(key + "_" + i, out var c) ? c : ""));
            }
            var r = Resources.Load<Texture2D>("PocketPet/GunRenders/" + key);
            if (r != null) list.Add((r, "3D model"));
            cache[key] = list;
            return list;
        }

        public static Texture2D Main(string key) { var a = All(key); return a.Count > 0 ? a[0].tex : null; }

        static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        public static Sprite Icon(string key)
        {
            if (sprites.TryGetValue(key, out var s) && s != null) return s;
            var t = Main(key);
            return sprites[key] = t != null ? Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100) : null;
        }

        static readonly Dictionary<string, Sprite> shapes = new Dictionary<string, Sprite>();

        /// The weapon alone, light on nothing, for buttons and the wheel: its picture with the backdrop taken away.
        public static Sprite Shape(string key)
        {
            if (shapes.TryGetValue(key, out var s) && s != null) return s;
            var t = Main(key); if (t == null) return null;
            const int W = 256; int H = Mathf.Max(8, Mathf.RoundToInt(W * (float)t.height / t.width));
            var rt = RenderTexture.GetTemporary(W, H, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); var was = RenderTexture.active;
            Graphics.Blit(t, rt); RenderTexture.active = rt;
            var cut = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; cut.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            RenderTexture.active = was; RenderTexture.ReleaseTemporary(rt);
            // The pale backdrop, from the edges in, for as long as it changes only a little at a time.
            var px = cut.GetPixels32(); var back = new bool[px.Length]; var todo = new Stack<int>();
            void Seed(int i) { if (!back[i]) { back[i] = true; todo.Push(i); } }
            for (int x = 0; x < W; x++) { Seed(x); Seed((H - 1) * W + x); }
            for (int y = 0; y < H; y++) { Seed(y * W); Seed(y * W + W - 1); }
            while (todo.Count > 0)
            {
                int i = todo.Pop(), x = i % W, y = i / W; var a = px[i];
                void Next(int j) { var b = px[j]; if (!back[j] && b.r > 150 && b.g > 150 && b.b > 150 && Mathf.Abs(a.r - b.r) <= 5 && Mathf.Abs(a.g - b.g) <= 5 && Mathf.Abs(a.b - b.b) <= 5) { back[j] = true; todo.Push(j); } }
                if (x > 0) Next(i - 1); if (x < W - 1) Next(i + 1); if (y > 0) Next(i - W); if (y < H - 1) Next(i + W);
            }
            int x0 = W, x1 = 0, y0 = H, y1 = 0;
            for (int i = 0; i < px.Length; i++)
            {
                if (back[i]) { px[i] = new Color32(255, 255, 255, 0); continue; }
                int x = i % W, y = i / W; x0 = Mathf.Min(x0, x); x1 = Mathf.Max(x1, x); y0 = Mathf.Min(y0, y); y1 = Mathf.Max(y1, y);
                byte g = (byte)(165 + Mathf.Min(150, (px[i].r + px[i].g + px[i].b) / 3) * 0.6f); px[i] = new Color32(g, g, g, 255);
            }
            if (x1 <= x0 || y1 <= y0) { UnityEngine.Object.Destroy(cut); return shapes[key] = Icon(key); }
            cut.SetPixels32(px); cut.Apply(false, true);
            return shapes[key] = Sprite.Create(cut, new Rect(x0, y0, x1 - x0 + 1, y1 - y0 + 1), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect);
        }
    }

    /// The gun counter: pick a type by its picture, browse the photos, open one for its gallery and stats.
    public partial class Life
    {
        int gunPage = -1;          // the gun whose page is open, -1 for the counter
        int gunShelf, vicShelf = Arms.Pistol, gunShot;

        void OpenGunRack(int type) { gunShelf = type; OpenOutfitters(0); }

        /// A gun's photo in a rounded frame.
        RawImage GunPicture(Transform parent, int gun, Vector2 anchor, Vector2 at, Vector2 size, int shot = 0)
        {
            var frame = Ui.Panel("Frame", parent, Shapes.Hex("#E6E7EA"), false, 2.2f);
            frame.raycastTarget = false;
            frame.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            Ui.Place(frame.rectTransform, anchor, anchor, at, size);
            var img = Ui.Rect("Photo", frame.transform).gameObject.AddComponent<RawImage>();
            img.raycastTarget = false;
            var all = GunArt.All(Arms.Guns[gun].Key);
            if (all.Count > 0)
            {
                img.texture = all[Mathf.Clamp(shot, 0, all.Count - 1)].tex;
                float h = Mathf.Min(size.y, size.x / 2);   // the whole 2:1 picture, never cropped
                Ui.Place(img.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(h * 2, h));
            }
            else img.enabled = false;
            return img;
        }

        /// Type pictures along the top. on() says which types to offer.
        void TypeStrip(RectTransform area, float width, int current, Predicate<int> on, Action<int> pick)
        {
            var types = new List<int>();
            for (int t = 0; t < Arms.Types.Length; t++) if (on(t)) types.Add(t);
            float w = Mathf.Min(176, (width - 10 * (types.Count - 1)) / Mathf.Max(1, types.Count));
            for (int i = 0; i < types.Count; i++)
            {
                int t = types[i];
                var tile = Hud.Card("Type", area, t == current ? new Color(Hud.Gold.r, Hud.Gold.g, Hud.Gold.b, 0.85f) : new Color(1, 1, 1, 0.09f));
                Ui.Place(tile.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(i * (w + 10), 0), new Vector2(w, 100));
                GunPicture(tile.transform, Array.FindIndex(Arms.Guns, g => g.Key == Arms.Types[t].face), new Vector2(0.5f, 1), new Vector2(0, -6), new Vector2(w - 12, 62));
                var n = Ui.Label("Name", tile.transform, Arms.Types[t].name, 18, t == current ? Hud.Ink : Color.white, true);
                Hud.Fit(n, 11);
                Ui.Place(n.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 5), new Vector2(w - 10, 26));
                tile.gameObject.AddComponent<Button>().onClick.AddListener(() => { Sfx("ui_select_003", 0.4f); pick(t); });
            }
        }

        RectTransform GunGrid(RectTransform area, float width, int columns, List<int> guns, string key, Func<int, (string text, Color color)> note, Predicate<int> lit, Action<int> tap)
        {
            const float gap = 12;
            float w = (width - gap * (columns - 1)) / columns, h = (w - 16) / 2 + 74;
            var spot = Ui.Rect("Shelf", area);
            Ui.Stretch(spot, 0, 0, 112, 0);
            var content = ScrollArea(spot, 0, 0, (guns.Count + columns - 1) / columns * (h + gap), key);
            for (int i = 0; i < guns.Count; i++)
            {
                int g = guns[i];
                var gun = Arms.Guns[g];
                var card = Hud.Card("Gun", content, lit(g) ? new Color(Hud.Gold.r, Hud.Gold.g, Hud.Gold.b, 0.32f) : new Color(1, 1, 1, 0.08f));
                Ui.Place(card.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(i % columns * (w + gap), -(i / columns) * (h + gap)), new Vector2(w, h));
                GunPicture(card.transform, g, new Vector2(0.5f, 1), new Vector2(0, -8), new Vector2(w - 16, (w - 16) / 2));
                var n = Ui.Label("Name", card.transform, gun.Name, 22, Color.white, true, TextAnchor.MiddleLeft);
                Hud.Fit(n, 13);
                Ui.Place(n.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(14, 34), new Vector2(w - 28, 28));
                var c = Ui.Label("Caliber", card.transform, gun.Caliber, 17, Hud.Muted, false, TextAnchor.MiddleLeft);
                Hud.Fit(c, 11);
                Ui.Place(c.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(14, 8), new Vector2(w * 0.5f, 26));
                var (text, color) = note(g);
                var p = Ui.Label("Price", card.transform, text, 20, color, true, TextAnchor.MiddleRight);
                Hud.Fit(p, 12);
                Ui.Place(p.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-14, 8), new Vector2(w * 0.5f - 20, 26));
                card.gameObject.AddComponent<Button>().onClick.AddListener(() => { Sfx("ui_select_003", 0.4f); tap(g); });
            }
            return content;
        }

        void GunCounter(RectTransform area, bool vic)
        {
            float width = vic ? 690 : 1232;
            int type = vic ? vicShelf : gunShelf;
            TypeStrip(area, width, type, t => Arms.OfType(t, vic).Count > 0, t => { if (vic) { vicShelf = t; OpenVicArms(); } else OpenGunRack(t); });
            GunGrid(area, width, vic ? 2 : 4, Arms.OfType(type, vic), (vic ? "vic" : "shop") + type,
                g => Save.gun == g ? ("In your hand", Hud.Gold) : Save.guns.Contains(g) ? ("Yours", Hud.Mint) : ("$" + Arms.Guns[g].Price.ToString("N0"), Hud.Gold),
                g => Save.gun == g, g => { gunShot = 0; OpenGunPage(g, vic); });
        }

        /// One gun: its gallery on the left, what it does on the right.
        void OpenGunPage(int g, bool vic)
        {
            gunPage = g;
            var gun = Arms.Guns[g];
            Hud.OpenModal(gun.Name, new Vector2(1320, 720), out var body);
            var shots = GunArt.All(gun.Key);
            gunShot = Mathf.Clamp(gunShot, 0, Mathf.Max(0, shots.Count - 1));
            const float PW = 840, PH = 420;
            GunPicture(body, g, new Vector2(0, 1), Vector2.zero, new Vector2(PW, PH), gunShot);
            var swipe = Ui.Rect("Swipe", body);
            Ui.Place(swipe, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(PW, PH));
            swipe.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0);
            void Go(int to) { if (shots.Count < 2) return; gunShot = (to + shots.Count) % shots.Count; Sfx("ui_click_002", 0.3f); OpenGunPage(g, vic); }
            swipe.gameObject.AddComponent<SwipePhoto>().Swiped = d => Go(gunShot + d);
            if (shots.Count > 0)
            {
                var credit = Ui.Label("Credit", body, shots[gunShot].credit, 14, Hud.Muted, false, TextAnchor.UpperLeft);
                Hud.Fit(credit, 9);
                Ui.Place(credit.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(6, -PH - 4), new Vector2(PW - 12, 20));
            }
            for (int i = 0; i < shots.Count && shots.Count > 1; i++)
            {
                int k = i;
                var thumb = Hud.Card("Thumb", body, i == gunShot ? Hud.Gold : new Color(1, 1, 1, 0.1f));
                Ui.Place(thumb.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(i * 168, -PH - 30), new Vector2(158, 84));
                GunPicture(thumb.transform, g, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(150, 76), i);
                thumb.gameObject.AddComponent<Button>().onClick.AddListener(() => Go(k));
            }

            var side = Hud.Card("Facts", body, new Color(1, 1, 1, 0.07f)).rectTransform;
            const float W = 378;
            Ui.Place(side, new Vector2(1, 1), new Vector2(1, 1), Vector2.zero, new Vector2(W, 568));
            var kind = Ui.Label("Kind", side, gun.Kind + "  ·  " + gun.Caliber + "\n" + gun.From, 20, Hud.Gold, true, TextAnchor.UpperLeft);
            Ui.Place(kind.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, -14), new Vector2(W - 36, 54));
            var say = Ui.Label("Blurb", side, gun.Blurb, 19, Color.white, false, TextAnchor.UpperLeft);
            Hud.Fit(say, 14);
            Ui.Place(say.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, -72), new Vector2(W - 36, 54));
            var bars = Ui.Rect("Bars", side);
            Ui.Place(bars, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 62), new Vector2(W, 10));   // Stat() starts 196 down a card
            Stat(bars, W, 0, "Damage", Mathf.Sqrt(gun.Damage / 160f));
            Stat(bars, W, 1, "Fire rate", Mathf.Sqrt(0.06f / gun.Rate));
            Stat(bars, W, 2, "Range", gun.Range / 60f);
            Stat(bars, W, 3, "Accuracy", gun.Accuracy);
            Stat(bars, W, 4, "Holds " + gun.Mag, Mathf.Sqrt(gun.Mag / 200f));
            var rounds = Ui.Label("Rounds", side, Save.ammo[gun.Ammo] + " " + Arms.Ammo[gun.Ammo].name.ToLower() + " in your bag", 17, Hud.Muted, false, TextAnchor.MiddleLeft);
            Ui.Place(rounds.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, -376), new Vector2(W - 36, 26));

            if (Save.guns.Contains(g))
            {
                CardButton(side, W, Save.gun == g ? "In your hand" : "Carry this one", Save.gun != g, () => { CarryGun(g); OpenGunPage(g, vic); });
                SilencerButton(side, W, g, vic);
            }
            else if (!vic && !Save.permit) CardButton(side, W, "Needs a permit", false, null);
            else
            {
                if (!vic) CardButton(side, W, "Pay dirty · $" + Mathf.CeilToInt(gun.Price * DirtyPremium).ToString("N0"), CanPayDirty(gun.Price), () => BuyGun(g, false, true), 72);
                CardButton(side, W, "Buy · $" + gun.Price.ToString("N0"), vic ? Save.money + Save.dirty >= gun.Price : CanBuy(Save, gun.Price), () => BuyGun(g, vic));
            }
            var back = Hud.Pill(body, "‹  All " + Arms.Types[gun.Type].name.ToLower(), new Color(1, 1, 1, 0.14f), Color.white, 21, () => { gunPage = -1; if (vic) { vicShelf = gun.Type; OpenVicArms(); } else OpenGunRack(gun.Type); });
            Ui.Place((RectTransform)back.transform, new Vector2(0, 0), new Vector2(0, 0), Vector2.zero, new Vector2(260, 56));
        }

        void CarryGun(int g)
        {
            Save.gun = g; knifeOut = false;
            mag = -1; reloadUntil = 0;
            PlayClip(Arms.Sound("reload"), 0.5f);
            Toast(Arms.Guns[g].Name + " in hand.");
        }

        // ---------- The wall at home ----------

        int wallShelf = -1;

        void OwnedGuns(RectTransform body)
        {
            if (wallShelf < 0 || !Save.guns.Exists(g => Arms.Guns[g].Type == wallShelf)) wallShelf = Arms.Guns[Save.gun >= 0 ? Save.gun : Save.guns[0]].Type;
            TypeStrip(body, 1232, wallShelf, t => Save.guns.Exists(g => Arms.Guns[g].Type == t), t => { wallShelf = t; OpenGunWall(); });
            GunGrid(body, 1232, 4, Save.guns.FindAll(g => Arms.Guns[g].Type == wallShelf), "wall" + wallShelf,
                g => Save.gun == g ? ("Carrying", Hud.Gold) : (Save.ammo[Arms.Guns[g].Ammo] + " rounds", Hud.Muted),
                g => Save.gun == g, g => { Hud.CloseModal(); CarryGun(g); });
        }

        // ---------- The weapon wheel ----------

        /// Tap the gun chip: with a handful of guns they're all on the wheel; with more, pick the type first.
        void OpenWeaponWheel(int type = -1)
        {
            var items = new List<RadialDial.Item>();
            if (type < 0 && Save.guns.Count > 8)
            {
                for (int t = 0; t < Arms.Types.Length; t++)
                {
                    int k = t;
                    var own = Save.guns.FindAll(g => Arms.Guns[g].Type == k);
                    if (own.Count == 0) continue;
                    int face = own.Contains(Save.gun) ? Save.gun : own[own.Count - 1];
                    items.Add(new RadialDial.Item
                    {
                        Label = Arms.Types[t].name, Sub = own.Count == 1 ? Arms.Guns[face].Name : own.Count + " guns", Art = GunArt.Shape(Arms.Guns[face].Key), Current = own.Contains(Save.gun),
                        Pick = () => { if (own.Count == 1) CarryGun(own[0]); else OpenWeaponWheel(k); },
                    });
                }
            }
            else
                foreach (var g in Save.guns)
                {
                    int k = g;
                    if (type >= 0 && Arms.Guns[g].Type != type) continue;
                    items.Add(new RadialDial.Item
                    {
                        Label = Arms.Guns[g].Name, Sub = Save.ammo[Arms.Guns[g].Ammo] + " rounds", Art = GunArt.Shape(Arms.Guns[g].Key), Current = Save.gun == g,
                        Pick = () => CarryGun(k),
                    });
                }
            if (type < 0) foreach (var i in Save.knives)
            {
                int k = i;
                items.Add(new RadialDial.Item { Label = Knives.All[k].Name, Sub = "Quiet", Art = GunArt.Shape(Knives.All[k].Key), Current = knifeOut && Save.knife == k, Pick = () => { Save.knife = k; knifeOut = true; Sfx("knife_block_b", 0.3f); } });
            }
            if (type < 0 && gunOut) items.Add(new RadialDial.Item { Label = "Put away", Sub = "Hands free", Art = Icons.Get("drop"), Pick = () => { gunOut = aimOn = aimHeld = firing = false; } });
            Hud.OpenDial(type < 0 ? "Your guns" : Arms.Types[type].name, items, new RadialDial.Options { Icon = "crosshair" });
        }

        // ---------- Screenshots (OnlyShots "guns", 690-714) ----------

        IEnumerator GunShots(Func<string, float, IEnumerator> snap)
        {
            Hud.CloseModal();
            if (InCar) ExitCar();
            You.ResetAll();
            Save.day = 9; Save.minute = 14 * 60; Save.money = 90000; Save.dirty = 60000; Save.dealOn = true; Save.permit = true; Save.hp = 100; Save.wanted = 0; Save.gunRoom = true; ApplyGunRoom();
            Save.guns = new List<int> { 0, 2, 4 }; Save.gun = 4; Save.ammo = new[] { 200, 300, 60, 400 };
            EnterShop();
            yield return snap("690-gun-shop", 2f);
            Rig.FollowTarget = null; Rig.Yaw = 0; Rig.Pitch = 10; Rig.Distance = 5.5f;
            Rig.Focus = ShopIn.O + new Vector3(3.5f, 1.6f, 11); Rig.Snap();
            yield return snap("691-racks-left", 1.5f);
            Rig.Focus = ShopIn.O + new Vector3(8.3f, 1.6f, 11); Rig.Snap();
            yield return snap("692-racks-right", 1.5f);
            Rig.Focus = ShopIn.O + new Vector3(10.4f, 1.5f, 8.6f); Rig.Yaw = 90; Rig.Distance = 4; Rig.Snap();
            yield return snap("693-sniper-case", 1.5f);
            for (int t = 0; t < Arms.Types.Length; t++) { OpenGunRack(t); yield return snap("69" + (4 + t > 9 ? "9b" : (4 + t).ToString()) + "-type-" + Arms.Types[t].one.Replace(' ', '-').ToLower(), 1f); }
            foreach (var key in new[] { "deagle", "ak47", "barrett" }) { gunShot = 0; OpenGunPage(Array.FindIndex(Arms.Guns, x => x.Key == key), false); yield return snap("700-page-" + key, 1f); }
            Hud.CloseModal(); gunPage = -1; OpenOutfitters(4); yield return snap("701-scopes", 1f);
            Hud.CloseModal(); OpenVicArms(); yield return snap("702-vic", 1f);
            Hud.CloseModal(); LeaveShop();
            // In the hand, one of each type.
            foreach (var key in new[] { "deagle", "mp5", "spas12", "ak47", "awm", "m60" })
            {
                Save.gun = Array.FindIndex(Arms.Guns, x => x.Key == key); if (!Save.guns.Contains(Save.gun)) Save.guns.Add(Save.gun);
                You.Place(OutfittersStand + new Vector3(0, 0, 1.4f), 200);
                gunOut = true; lastShotAt = Time.time + 6;
                Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = You.transform.position + Vector3.up * 1.2f; Rig.Yaw = 60; Rig.Pitch = 8; Rig.Distance = 3.4f; Rig.Snap();
                yield return snap("703-hand-" + key, 1.5f);
            }
            OpenWeaponWheel(); yield return snap("704-weapon-wheel", 1f); Hud.CloseMenu();
            for (int i = 0; i < Arms.Guns.Length; i++) if (!Save.guns.Contains(i)) Save.guns.Add(i);
            OpenWeaponWheel(); yield return snap("705-wheel-types", 1f); Hud.CloseMenu();
            yield return EnterSecretRoom();
            Rig.FollowTarget = null; Rig.Focus = SecretRoom.GunWall.Stand + new Vector3(0, 1.6f, 1); Rig.Yaw = 0; Rig.Pitch = 12; Rig.Distance = 7; Rig.Snap();
            yield return snap("706-armory-all", 1.5f);
            Save.guns = new List<int> { 0, 2, 4, 7, 13 }; RefreshGunWall();
            yield return snap("707-armory-few", 1f);
            OpenGunWall(); yield return snap("708-gun-wall-pictures", 1f); Hud.CloseModal();
        }
    }

    /// Left and right swipes over a photo.
    public class SwipePhoto : MonoBehaviour, UnityEngine.EventSystems.IBeginDragHandler, UnityEngine.EventSystems.IDragHandler, UnityEngine.EventSystems.IEndDragHandler
    {
        public Action<int> Swiped;
        Vector2 from;
        public void OnBeginDrag(UnityEngine.EventSystems.PointerEventData e) => from = e.pressPosition;
        public void OnDrag(UnityEngine.EventSystems.PointerEventData e) { }
        public void OnEndDrag(UnityEngine.EventSystems.PointerEventData e)
        {
            float dx = e.position.x - from.x;
            if (Mathf.Abs(dx) > 40) Swiped?.Invoke(dx < 0 ? 1 : -1);
        }
    }
}

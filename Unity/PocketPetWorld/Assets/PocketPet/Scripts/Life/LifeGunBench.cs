using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PocketPet
{
    /// The gun bench: your gun as big as the screen, turned with a finger. Round spots stand round it with a line to the place
    /// they're about; tap one and its parts fan out as pictures. A part you own goes straight on. One you don't goes on to
    /// look at, with its price under it.
    public partial class Life
    {
        internal GunBench Bench;

        /// Guns: what can be put on the bench (your own, or the one a contract hands you).
        void OpenGunBench(List<int> guns, int first)
        {
            guns.RemoveAll(g => { for (int p = 0; p < GunKit.Places; p++) if (GunKit.TakesAny(g, p)) return false; return true; });
            if (guns.Count == 0) { Toast("Nothing here takes any parts. Buy a gun first", true); return; }
            var root = Hud.OpenOverlay("Gun bench"); Bench = root.gameObject.AddComponent<GunBench>(); Bench.Open(this, guns, Mathf.Max(0, guns.IndexOf(first)));
        }
        void OpenGunBench() => OpenGunBench(new List<int>(Save.guns), Save.gun);

        internal int PartPrice(int gun, int place, int part) => place == GunKit.Barrel && part == 3 ? SilencerPrice(gun) : GunKit.Parts[place][part].Price;
        internal bool PartOwned(int gun, int place, int part) => place == GunKit.Barrel && part == 3 ? Save.silenced.Contains(gun) || Save.suppressor && Arms.Guns[gun].Sniper : GunKit.Owned(Save, place, part) || GunKit.Get(GunKit.AsItCame(gun), place) == part;

        /// Bought if it has to be, and on the gun. False: not enough money.
        internal bool FitPart(int gun, int place, int part)
        {
            if (!PartOwned(gun, place, part))
            {
                int cost = PartPrice(gun, place, part); if (!CanBuy(Save, cost)) { Sfx("ui_error_004", 0.5f); return false; }
                Spend(cost, GunKit.Parts[place][part].Name); GunKit.Own(Save, place, part); Sfx("jingle_money", 0.5f);
            }
            GunKit.Put(Save, gun, place, part); PlayClip(Arms.Sound("reload"), 0.4f); if (heldGun != null) { Destroy(heldGun); heldGun = null; heldKind = -1; } mag = -1; magGun = -1; if (!Shooting) Save.Write(); return true;
        }

        internal static GameObject BenchGun(Transform on, int gun, int kit)
        {
            var go = Arms.Make(on, gun); GunKit.Dress(go, gun, kit); if (GunKit.Get(kit, GunKit.Barrel) == 3) FitSilencer(go, gun); return go;
        }
    }

    public class GunBench : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        static readonly Vector3 Stage = new Vector3(820, 470, 820);
        Life life; List<int> guns; int at, gun, kit, shown, open = -1; float turn = -28, tip = 9, spin; bool dragging;
        Transform stage, pivot; GameObject model; Camera cam; RenderTexture tex; RectTransform root, view, fan; Vector3 middle; float length;
        class Spot { public int Place; public Image Disc, Pic, Ring; public Text Name; public RectTransform Line; public Image Dot; public Vector2 At; }
        readonly List<Spot> spots = new List<Spot>(); readonly List<(Image ring, int part)> choices = new List<(Image, int)>(); readonly List<(Image now, Image was, Text num)> bars = new List<(Image, Image, Text)>();
        Text title, sub, cash; Image buy; Text buyText; int looking = -1;
        static readonly Color Paper = new Color(0.17f, 0.19f, 0.25f), Spotless = new Color(0.09f, 0.11f, 0.16f, 0.94f);

        public void Open(Life l, List<int> from, int first)
        {
            life = l; guns = from; at = first; root = (RectTransform)transform;
            var back = Ui.Panel("Back", root, Paper); back.sprite = null; Ui.Stretch(back.rectTransform);
            stage = new GameObject("Gun bench").transform; stage.position = Stage; pivot = new GameObject("Turn").transform; pivot.SetParent(stage, false);
            void Lamp(Vector3 p, float power, Color c) { var q = new GameObject("Lamp").AddComponent<Light>(); q.transform.SetParent(stage, false); q.transform.localPosition = p; q.type = LightType.Point; q.range = 6; q.intensity = power; q.color = c; q.shadows = LightShadows.None; }
            Lamp(new Vector3(0.7f, 1.1f, -1.3f), 8.5f, Shapes.Hex("#FFF0DC")); Lamp(new Vector3(-1.2f, 0.4f, -0.9f), 4.5f, Shapes.Hex("#BFD8FF")); Lamp(new Vector3(0.2f, 0.9f, 1.3f), 8f, Shapes.Hex("#DDE8FF"));
            var size = root.rect.size; int h = 1080, w = Mathf.RoundToInt(h * Mathf.Max(1, size.x / Mathf.Max(1, size.y))); tex = new RenderTexture(w, h, 24) { antiAliasing = 4, name = "Gun bench" };
            cam = new GameObject("Bench camera").AddComponent<Camera>(); cam.transform.SetParent(stage, false); cam.transform.localPosition = new Vector3(0, 0, -3); cam.nearClipPlane = 0.3f; cam.farClipPlane = 8; cam.fieldOfView = 20; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Paper; cam.targetTexture = tex;
            var raw = Ui.Rect("Gun", root).gameObject.AddComponent<RawImage>(); raw.texture = tex; raw.raycastTarget = false; Ui.Stretch(raw.rectTransform); view = raw.rectTransform;
            var safe = Hud.SafeArea(root);
            title = Ui.Label("Name", safe, "", 40, Color.white, true, TextAnchor.UpperLeft); Ui.Place(title.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(118, -28), new Vector2(700, 50));
            cash = Ui.Label("Cash", safe, "", 26, Hud.Gold, true, TextAnchor.UpperRight); Ui.Place(cash.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-34, -36), new Vector2(300, 40));
            Hud.RoundButton(safe, "close", new Color(1, 1, 1, 0.16f), Color.white, 76, () => life.Hud.CloseModal(), out var close); close.type = Image.Type.Simple; Ui.Place(close.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -18), new Vector2(76, 76));
            if (guns.Count > 1)
                for (int s = -1; s <= 1; s += 2) { int step = s; Hud.RoundButton(safe, "back", new Color(1, 1, 1, 0.14f), Color.white, 84, () => { at = (at + step + guns.Count) % guns.Count; Take(); }, out var b); b.type = Image.Type.Simple; Ui.Place(b.rectTransform, new Vector2(s < 0 ? 0 : 1, 0.5f), new Vector2(s < 0 ? 0 : 1, 0.5f), new Vector2(s < 0 ? 24 : -24, -90), new Vector2(84, 84)); if (s > 0) b.transform.Find("Icon").localScale = new Vector3(-1, 1, 1); }
            // What it does, as bars with a picture: the light part is the gun as you have it, the green or red part what this would change.
            var names = new[] { ("bolt", "Kick"), ("aim", "Aimed"), ("crosshair", "From the hip"), ("run", "Reach"), ("duffel", "Rounds"), ("reload", "Reload") };
            for (int i = 0; i < names.Length; i++)
            {
                var row = Ui.Rect("Bar", safe); Ui.Place(row, new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -118 - i * 46), new Vector2(300, 40)); var pic = Hud.Art(row, Icons.Get(names[i].Item1), Vector2.zero, 30); Ui.Place(pic.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(30, 30)); pic.color = Hud.Muted;
                Image Bar(Color c, float tall) { var p = Ui.Panel("Fill", row, c, false, 6); p.raycastTarget = false; Ui.Place(p.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(44, -8), new Vector2(190, tall)); return p; }
                Bar(new Color(1, 1, 1, 0.10f), 9); var was = Bar(Color.white, 9); var now = Bar(Color.white, 9); var say = Ui.Label("What", row, names[i].Item2, 17, Hud.Muted, true, TextAnchor.LowerLeft); Ui.Place(say.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0), new Vector2(44, 0), new Vector2(150, 24));
                var num = Ui.Label("N", row, "", 17, Color.white, true, TextAnchor.LowerRight); Ui.Place(num.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0), new Vector2(134, 0), new Vector2(100, 24)); bars.Add((now, was, num));
            }
            fan = Ui.Rect("Parts", safe); Ui.Place(fan, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 24), new Vector2(1000, 210));
            sub = Ui.Label("Does", safe, "", 23, Color.white, true, TextAnchor.MiddleCenter); Ui.Place(sub.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 226), new Vector2(760, 34));
            buy = Ui.Panel("Buy", safe, Hud.Mint, false, 1.4f); Ui.Place(buy.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-40, 50), new Vector2(230, 92)); buyText = Ui.Label("Price", buy.transform, "", 30, Hud.Ink, true); Ui.Stretch(buyText.rectTransform); buyText.raycastTarget = false; buy.gameObject.AddComponent<Button>().onClick.AddListener(() => { if (looking >= 0) Choose(looking, true); });
            Take();
        }

        void Take()
        {
            gun = guns[at]; kit = GunKit.Of(life.Save, gun); open = -1; looking = -1; turn = -28; tip = 9; spin = 0; Build(kit); Spots(); Fan(); Numbers();
        }

        void Build(int with)
        {
            shown = with; if (model != null) { model.SetActive(false); Destroy(model); } model = Life.BenchGun(pivot, gun, with); model.transform.localPosition = Vector3.zero;
            var b = new Bounds(); bool any = false; pivot.localRotation = Quaternion.identity;
            foreach (var r in model.GetComponentsInChildren<MeshRenderer>()) { if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
            if (length == 0 || spots.Count == 0) { }
            middle = pivot.InverseTransformPoint(b.center); length = Mathf.Max(0.3f, b.size.z); model.transform.localPosition = -middle;
        }

        void Spots()
        {
            foreach (var s in spots) { Destroy(s.Disc.gameObject); Destroy(s.Line.gameObject); Destroy(s.Dot.gameObject); } spots.Clear(); float wide = root.rect.width, tall = root.rect.height;
            // The barrel points left on the screen: its spot stands left, the magazine and the grip hang under, the sight above.
            var where = new[] { new Vector2(0.03f, 0.31f), new Vector2(-0.27f, 0.27f), new Vector2(-0.19f, -0.09f), new Vector2(-0.06f, 0.33f), new Vector2(0.19f, -0.09f) }; where[GunKit.Side] = new Vector2(-0.12f, 0.30f); where[GunKit.Sight] = new Vector2(0.06f, 0.30f);
            for (int p = 0; p < GunKit.Places; p++)
            {
                if (!GunKit.TakesAny(gun, p)) continue; int k = p; var s = new Spot { Place = p, At = new Vector2(where[p].x * wide, where[p].y * tall) };
                s.Line = Ui.Panel("Line", view, new Color(1, 1, 1, 0.55f)).rectTransform; s.Line.GetComponent<Image>().sprite = null; s.Line.GetComponent<Image>().raycastTarget = false; s.Line.anchorMin = s.Line.anchorMax = Vector2.one / 2; s.Line.pivot = new Vector2(0, 0.5f);
                s.Dot = Ui.Panel("Point", view, Hud.Mint, true); s.Dot.type = Image.Type.Simple; s.Dot.raycastTarget = false; s.Dot.rectTransform.sizeDelta = Vector2.one * 12; s.Dot.rectTransform.anchorMin = s.Dot.rectTransform.anchorMax = Vector2.one / 2;
                s.Disc = Ui.Panel("Spot", view, Spotless, true); s.Disc.type = Image.Type.Simple; Ui.Place(s.Disc.rectTransform, Vector2.one / 2, Vector2.one / 2, s.At, Vector2.one * 104); var b = s.Disc.gameObject.AddComponent<Button>(); b.onClick.AddListener(() => { Life.Sfx("ui_click_002", 0.5f); if (looking >= 0) { looking = -1; Build(kit); } open = open == k ? -1 : k; Fan(); Paint(); Numbers(); });
                s.Ring = Ui.Rect("Ring", s.Disc.transform).gameObject.AddComponent<Image>(); s.Ring.sprite = Icons.Ring(0.05f); s.Ring.raycastTarget = false; Ui.Place(s.Ring.rectTransform, Vector2.one / 2, Vector2.one / 2, Vector2.zero, Vector2.one * 108);
                s.Pic = Hud.Art(s.Disc.transform, null, new Vector2(0, 2), 76); s.Name = Ui.Label("Name", s.Disc.transform, "", 18, Color.white, true, TextAnchor.UpperCenter); Ui.Place(s.Name.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 1), new Vector2(0, -2), new Vector2(190, 26)); s.Name.raycastTarget = false; spots.Add(s);
            }
            Paint();
        }

        /// What each spot has on it now.
        void Paint()
        {
            foreach (var s in spots)
            {
                int part = GunKit.Get(shown, s.Place); var p = GunKit.Parts[s.Place][Mathf.Min(part, GunKit.Parts[s.Place].Length - 1)]; var pic = GunKit.Picture(p.Key); s.Pic.sprite = pic != null ? pic : Icons.Get("plus"); s.Pic.color = pic != null ? Color.white : new Color(1, 1, 1, 0.45f); s.Pic.rectTransform.sizeDelta = Vector2.one * (pic != null ? 80 : 34);
                s.Name.text = part == 0 ? GunKit.PlaceNames[s.Place] : p.Name; s.Ring.color = open == s.Place ? Hud.Mint : new Color(1, 1, 1, 0.22f);
            }
            title.text = Arms.Guns[gun].Name; cash.text = "$" + life.Save.money.ToString("N0");
        }

        /// The parts for the open spot, side by side along the bottom.
        void Fan()
        {
            foreach (Transform c in fan) Destroy(c.gameObject); choices.Clear(); sub.text = open < 0 ? "Drag to turn it. Tap a spot to change a part" : ""; Buy(); if (open < 0) return;
            var can = new List<int>(); for (int i = 0; i < GunKit.Parts[open].Length; i++) if (GunKit.Takes(gun, open, i)) can.Add(i);
            for (int n = 0; n < can.Count; n++)
            {
                int part = can[n]; var p = GunKit.Parts[open][part]; var disc = Ui.Panel("Part", fan, Spotless, true); disc.type = Image.Type.Simple; Ui.Place(disc.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2((n - (can.Count - 1) / 2f) * 178, 56), Vector2.one * 138);
                disc.gameObject.AddComponent<Button>().onClick.AddListener(() => Choose(part, false)); var ring = Ui.Rect("Ring", disc.transform).gameObject.AddComponent<Image>(); ring.sprite = Icons.Ring(0.05f); ring.raycastTarget = false; Ui.Place(ring.rectTransform, Vector2.one / 2, Vector2.one / 2, Vector2.zero, Vector2.one * 144); choices.Add((ring, part));
                var pic = GunKit.Picture(p.Key); var art = Hud.Art(disc.transform, pic != null ? pic : Icons.Get("close"), Vector2.zero, pic != null ? 112 : 40); if (pic == null) art.color = new Color(1, 1, 1, 0.5f);
                bool mine = life.PartOwned(gun, open, part); int cost = life.PartPrice(gun, open, part); var name = Ui.Label("Name", disc.transform, p.Name, 20, Color.white, true, TextAnchor.UpperCenter); name.raycastTarget = false; Ui.Place(name.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 1), new Vector2(0, -4), new Vector2(176, 26));
                var tag = Ui.Label("Price", disc.transform, mine ? part == 0 ? "" : "Yours" : "$" + cost.ToString("N0"), 18, mine ? Hud.Mint : life.CanBuy(life.Save, cost) ? Hud.Gold : Hud.Coral, true, TextAnchor.UpperCenter); tag.raycastTarget = false; Ui.Place(tag.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 1), new Vector2(0, -29), new Vector2(176, 24));
            }
            Rings();
        }

        void Rings() { foreach (var (ring, part) in choices) ring.color = part == looking ? Hud.Gold : part == GunKit.Get(kit, open) && looking < 0 ? Hud.Mint : new Color(1, 1, 1, 0.16f); if (open >= 0) sub.text = GunKit.Parts[open][looking >= 0 ? looking : Mathf.Min(GunKit.Get(kit, open), GunKit.Parts[open].Length - 1)].Does; }
        void Buy() { bool on = looking >= 0; buy.gameObject.SetActive(on); if (!on) return; int cost = life.PartPrice(gun, open, looking); bool can = life.CanBuy(life.Save, cost); buyText.text = "$" + cost.ToString("N0"); buy.color = can ? Hud.Mint : new Color(0.45f, 0.30f, 0.30f); }

        /// Tapping one you own puts it on. One you don't own goes on to look at; its price is the button that buys it.
        public void Choose(int part, bool pay)
        {
            if (open < 0) return; bool mine = life.PartOwned(gun, open, part);
            if (mine || pay)
            {
                if (!life.FitPart(gun, open, part)) return; kit = GunKit.Of(life.Save, gun); looking = -1; Build(kit); spin = Mathf.Max(spin, 40); Fan(); Paint(); Numbers(); return;
            }
            Life.Sfx("ui_click_002", 0.5f); looking = part; Build(GunKit.Set(kit, open, part)); Rings(); Buy(); Paint(); Numbers();
        }
        public void OpenSpot(int place) { open = place; looking = -1; Fan(); Paint(); }

        void Numbers()
        {
            var a = GunKit.Gun(gun, kit); var b = GunKit.Gun(gun, shown); var g = Arms.Guns[gun]; float loose = 1 - g.Accuracy;
            float[] V(Arms.Gun x) => new[] { 1 / Mathf.Max(0.3f, x.KickBy) * 0.5f, Mathf.Clamp01(1.05f - (0.12f + loose * 1.3f) * x.Aimed), Mathf.Clamp01(1 - (1.1f + loose * 4.2f) * x.Hip / 5.2f), Mathf.Clamp01(x.Range / 75f), Mathf.Clamp01(x.Mag / 100f), Mathf.Clamp01(1.12f - Arms.ReloadTime(gun) * x.Hands / 4.5f) };
            float[] was = V(a), now = V(b); string[] text = { "", "", "", Mathf.RoundToInt(b.Range) + " m", b.Mag.ToString(), (Arms.ReloadTime(gun) * b.Hands).ToString("0.0") + " s" };
            for (int i = 0; i < bars.Count; i++)
            {
                float lo = Mathf.Min(was[i], now[i]), hi = Mathf.Max(was[i], now[i]); bars[i].now.rectTransform.sizeDelta = new Vector2(190 * Mathf.Max(0.04f, hi), 9); bars[i].now.color = now[i] > was[i] + 0.004f ? Hud.Mint : Hud.Coral; bars[i].now.enabled = hi - lo > 0.004f; bars[i].was.rectTransform.sizeDelta = new Vector2(190 * Mathf.Max(0.04f, lo), 9); bars[i].was.transform.SetAsLastSibling(); bars[i].num.text = text[i]; bars[i].num.color = hi - lo > 0.004f ? bars[i].now.color : Color.white;
            }
        }

        public void OnBeginDrag(PointerEventData e) => dragging = true;
        public void OnEndDrag(PointerEventData e) => dragging = false;
        public void OnDrag(PointerEventData e) { turn -= e.delta.x * 0.28f; tip = Mathf.Clamp(tip - e.delta.y * 0.16f, -40, 55); spin = 0; }
        public void Turn(float yaw, float up) { turn = yaw; tip = up; }

        void LateUpdate()
        {
            if (model == null) return; float dt = Time.unscaledDeltaTime; if (spin > 0) { float s = Mathf.Min(spin, dt * 90); spin -= s; turn += Mathf.Sin(spin / 40 * Mathf.PI) * s * 0.35f; }
            // Barrel to the left, seen from its own right side... turned by your finger.
            pivot.localRotation = Quaternion.Euler(-tip, 0, 0) * Quaternion.Euler(0, -90 + turn, 0);
            float half = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * cam.aspect, far = Mathf.Clamp(length * 0.5f / (half * 0.52f), 1.1f, 5.5f); cam.transform.localPosition = new Vector3(0, -0.02f * far, -far);
            var size = view.rect.size;
            foreach (var s in spots)
            {
                var v = cam.WorldToViewportPoint(model.transform.TransformPoint(GunKit.Spot(gun, s.Place))); var p = new Vector2((v.x - 0.5f) * size.x, (v.y - 0.5f) * size.y); s.Dot.rectTransform.anchoredPosition = p; var from = s.At + (p - s.At).normalized * 52; var d = p - from;
                s.Line.anchoredPosition = from; s.Line.sizeDelta = new Vector2(Mathf.Max(0, d.magnitude - 5), 2.5f); s.Line.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            }
        }

        void OnDestroy() { if (life != null && life.Bench == this) life.Bench = null; if (cam != null) cam.targetTexture = null; if (stage != null) Destroy(stage.gameObject); if (tex != null) { tex.Release(); Destroy(tex); } }
    }
}

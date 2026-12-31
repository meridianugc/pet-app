using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PocketPet
{
    /// The page where you set up your own buttons: drag one to move it, make it bigger or smaller, swap the sides, or
    /// put everything back. Three looks, because the same spots mean different things on foot, in a fight and in a car.
    public partial class Life
    {
        static readonly (string spot, string icon, string name, float w, float h)[][] ThumbSets =
        {
            new[] { ("stick", "", "Walk", 196f, 196f), ("main", "check", "Do it", 182f, 182f), ("jump", "up", "Jump", 120f, 120f), ("gun", "crosshair", "Gun", 128f, 128f), ("hands", "fist", "Hands", 92f, 92f), ("pick", "bat", "Pick up", 92f, 92f), ("phone", "phone", "Phone", 104f, 104f) },
            new[] { ("stick", "", "Walk", 196f, 196f), ("main", "crosshair", "Fire", 182f, 182f), ("jump", "crouch", "Crouch", 120f, 120f), ("gun", "aim", "Aim", 128f, 128f), ("reload", "reload", "Reload", 100f, 100f), ("side", "cover", "Cover", 108f, 108f), ("throw", "grenade", "Throw", 108f, 108f), ("hands", "knife", "Knife", 88f, 88f), ("fire2", "crosshair", "Fire", 120f, 120f), ("crew", "person", "Crew", 92f, 92f) },
            new[] { ("stick", "", "Steer", 230f, 230f), ("gas", "up", "Gas", 185f, 350f), ("brake", "pause", "Brake", 194f, 196f), ("drift", "swap", "Drift", 194f, 142f), ("nos", "up", "NOS", 194f, 84f), ("horn", "horn", "Horn", 112f, 112f), ("door", "door", "Get out", 100f, 100f), ("phone", "phone", "Phone", 104f, 104f), ("window", "crosshair", "Fire", 120f, 120f), ("duck", "crouch", "Duck", 96f, 96f) },
        };

        int thumbSet; string thumbPicked = "main"; readonly List<ThumbDrag> thumbDrags = new List<ThumbDrag>(); Text thumbName; Image thumbFlip;

        public void OpenButtons()
        {
            var page = Hud.OpenOverlay("Buttons"); var dark = Ui.Panel("Shade", page, new Color(0.04f, 0.05f, 0.09f, 0.88f)); dark.sprite = null; Ui.Stretch(dark.rectTransform);
            page.gameObject.AddComponent<UiGone>().Gone = SaveButtons;
            var safe = Hud.SafeArea(page); thumbDrags.Clear();

            string[] icons = { "person", "crosshair", "car" }, names = { "On foot", "Fighting", "Driving" };
            for (int i = 0; i < 3; i++)
            {
                int k = i; Hud.RoundButton(safe, icons[i], i == thumbSet ? Hud.Gold : new Color(1, 1, 1, 0.14f), i == thumbSet ? Hud.Ink : Color.white, 92, () => { thumbSet = k; thumbPicked = ThumbSets[k][1].spot; OpenButtons(); }, out var tab);
                tab.type = Image.Type.Simple; Ui.Place(tab.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2((i - 1) * 128, -18), new Vector2(92, 92)); Hud.AddCaption(tab.transform, names[i]);
            }
            Hud.RoundButton(safe, "close", new Color(1, 1, 1, 0.16f), Color.white, 76, Hud.CloseModal, out var x); x.type = Image.Type.Simple; Ui.Place(x.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-8, -14), new Vector2(76, 76));

            // In the middle: what you picked, smaller and bigger, swap sides, start over.
            thumbName = Ui.Label("Picked", safe, "", 30, Color.white, true); Ui.Place(thumbName.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 150), new Vector2(400, 44));
            void Do(string icon, string say, float at, float up, Action go, out Image img) { Hud.RoundButton(safe, icon, new Color(1, 1, 1, 0.16f), Color.white, 104, go, out img); img.type = Image.Type.Simple; Ui.Place(img.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(at, up), new Vector2(104, 104)); Hud.AddCaption(img.transform, say); }
            Do("minus", "Smaller", -75, 60, () => SizeThumb(-0.1f), out _); Do("plus", "Bigger", 75, 60, () => SizeThumb(0.1f), out _);
            Do("swap", "Swap sides", -75, -90, () => { Thumbs.Flip(!Thumbs.LeftHanded); thumbFlip.color = Thumbs.LeftHanded ? Hud.Gold : new Color(1, 1, 1, 0.16f); LayThumbs(); }, out thumbFlip); thumbFlip.color = Thumbs.LeftHanded ? Hud.Gold : new Color(1, 1, 1, 0.16f);
            Do("reload", "Start over", 75, -90, () => { Thumbs.StartOver(); if (thumbSet == 2) TuneSteer(0); OpenButtons(); }, out _);

            if (thumbSet == 2)
            {
                var steer = SteerSlider.Build(safe, null); Ui.Place((RectTransform)steer.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -236), SteerSlider.Size);
                steer.Set = TuneSteer; steer.Show(DriveHud.SteerTune);
            }
            foreach (var (spot, icon, name, w, h) in ThumbSets[thumbSet])
            {
                var img = Ui.Panel(name, safe, HudDark, w == h, w == h ? 1 : 2.2f); if (w == h) img.type = Image.Type.Simple;
                if (icon != "") { var pic = RoundPart("Icon", img.transform, Color.white, Mathf.Min(w, h) * 0.5f, new Vector2(0, 8)); pic.sprite = Icons.Get(icon); }
                var say = Ui.Label("Name", img.transform, name, 20, Color.white, true); say.raycastTarget = false; Ui.Place(say.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, icon == "" ? h / 2 - 14 : 8), new Vector2(w, 26));
                var d = img.gameObject.AddComponent<ThumbDrag>(); d.Spot = Thumbs.Of(spot); d.At = spot == "stick" && thumbSet == 2 ? new Vector2(175, 165) : d.Spot.At; d.Size = new Vector2(w, h); d.Pic = img; d.Name = name; d.Picked = () => { thumbPicked = spot; LayThumbs(); }; d.Moved = LayThumbs; thumbDrags.Add(d);
            }
            LayThumbs();
        }

        void SizeThumb(float by) { var s = Thumbs.Of(thumbPicked); s.Size = Mathf.Clamp(Mathf.Round((s.Size + by) * 10) / 10, 0.6f, 1.6f); LayThumbs(); }

        /// Draws them where they are now. The one you picked is gold, and any that touch each other turn red.
        void LayThumbs()
        {
            foreach (var d in thumbDrags) d.Lay();
            foreach (var d in thumbDrags)
            {
                bool hit = thumbDrags.Exists(o => o != d && o.Touches(d)); bool mine = d.Spot.Key == thumbPicked;
                d.Pic.color = hit ? new Color(0.78f, 0.2f, 0.17f, 0.9f) : mine ? new Color(0.72f, 0.53f, 0.12f, 0.95f) : HudDark; if (mine) thumbName.text = d.Name + "  ·  " + Mathf.RoundToInt(d.Spot.Size * 100) + "%";
            }
        }

        void SaveButtons() { Thumbs.Changed(); Save.lefty = Thumbs.LeftHanded; Save.thumbs = Thumbs.Write(); if (!Shooting) Save.Write(); }
    }

    /// One button on that page, following the finger that drags it. It never leaves the screen.
    public class ThumbDrag : MonoBehaviour, IPointerDownHandler, IDragHandler, IInitializePotentialDragHandler
    {
        public Thumbs.Spot Spot; public Vector2 At, Size; public Image Pic; public string Name; public Action Picked, Moved;
        RectTransform Rect => (RectTransform)transform;
        bool OnLeft => Spot.Left != Thumbs.LeftHanded;

        public void OnInitializePotentialDrag(PointerEventData e) => e.useDragThreshold = false;
        public void OnPointerDown(PointerEventData e) { transform.SetAsLastSibling(); Picked?.Invoke(); }
        public void OnDrag(PointerEventData e)
        {
            float unit = GetComponentInParent<Canvas>().rootCanvas.scaleFactor; var by = e.delta / Mathf.Max(0.01f, unit);
            Spot.Move += new Vector2(OnLeft ? by.x : -by.x, by.y); Keep(); Moved?.Invoke();
        }

        void Keep()
        {
            var room = ((RectTransform)transform.parent).rect.size; var half = Size * Spot.Size / 2; var at = At + Spot.Move;
            at.x = Mathf.Clamp(at.x, half.x + 4, Mathf.Max(half.x + 4, room.x - half.x - 4)); at.y = Mathf.Clamp(at.y, half.y + 4, Mathf.Max(half.y + 4, room.y - half.y - 4)); Spot.Move = at - At;
        }

        public void Lay()
        {
            Keep(); var at = At + Spot.Move; Ui.Place(Rect, new Vector2(OnLeft ? 0 : 1, 0), new Vector2(0.5f, 0.5f), new Vector2(OnLeft ? at.x : -at.x, at.y), Size); transform.localScale = new Vector3(Spot.Size, Spot.Size, 1);
        }

        public bool Touches(ThumbDrag o)
        {
            var a = Rect; var b = o.Rect; Vector2 pa = a.localPosition, pb = b.localPosition; var ha = Size * Spot.Size / 2; var hb = o.Size * o.Spot.Size / 2;
            bool roundA = Size.x == Size.y, roundB = o.Size.x == o.Size.y;
            if (roundA && roundB) return (pa - pb).magnitude < ha.x + hb.x - 2;
            return Mathf.Abs(pa.x - pb.x) < ha.x + hb.x - 2 && Mathf.Abs(pa.y - pb.y) < ha.y + hb.y - 2;
        }
    }
}

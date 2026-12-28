using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Do = PocketPet.TowerSky.Do;
using Flight = PocketPet.TowerSky.Flight;
using Told = PocketPet.TowerSky.Order;
using Quirk = PocketPet.TowerSky.Quirk;

namespace PocketPet
{
    /// What you work the tower with: tags on the planes out the window, the round radar, the words on the radio, binoculars, and
    /// the dial that opens on a plane with only the orders that make sense.
    public partial class Life
    {
        class AtcTag { public RectTransform R; public Image Back, Art; public Text Word; public string Said, Pic; }
        RectTransform atcUi, atcBack; readonly List<AtcTag> atcTags = new List<AtcTag>(); AirSheet atcRadar; Text capYou, capThem; Image capYouBack, capThemBack, atcZoom, atcHorn, atcTurn, atcClock; float capYouLeft, capThemLeft, radarDue, atcFar = 1; bool atcWide; Vector2 atcDown; float atcDownAt;
        const float RadarR = 158;

        void AtcHud(bool on)
        {
            if (atcUi != null) Destroy(atcUi.gameObject); if (atcBack != null) Destroy(atcBack.gameObject); atcUi = atcBack = null; atcTags.Clear(); atcRadar = null; if (!on) return; var s = shift; var zero = Vector2.zero; var mid = new Vector2(0.5f, 0.5f); var right = new Vector2(1, 0); atcWide = s.Role >= 1; atcFar = atcWide ? 3900 : 900;
            // The whole window: drag to look round, tap what you mean.
            atcBack = Ui.Rect("Tower window", Hud.Safe); Ui.Stretch(atcBack); atcBack.SetAsFirstSibling(); var touch = AirSheet.Make("Touch", atcBack, x => { var r = ((RectTransform)x.transform).rect; var c = new Color(0, 0, 0, 0); x.Quad(zero, new Vector2(0, r.height), new Vector2(r.width, r.height), new Vector2(r.width, 0), c, c, c, c); }, true); var grab = touch.gameObject.AddComponent<AirGrab>(); Vector2 last = zero;
            grab.Down = v => { last = atcDown = v; atcDownAt = Time.unscaledTime; }; grab.Move = v => { if (shift != s) return; var d = v - last; last = v; if ((v - atcDown).magnitude > 14) s.Dragging = true; if (!s.Dragging) return; float k = s.Fov / 830; s.Yaw -= d.x * k; s.Pitch = Mathf.Clamp(s.Pitch + d.y * k, -32, 58); }; grab.Up = v => { bool tap = !s.Dragging && Time.unscaledTime - atcDownAt < 0.6f; s.Dragging = false; if (tap && shift == s) AtcTap(v); };
            atcUi = Ui.Rect("Tower", Hud.Safe); Ui.Stretch(atcUi); atcUi.SetSiblingIndex(1); Ui.OwnSheet(atcUi);
            for (int i = 0; i < 14; i++) { var b = Ui.Panel("Tag", atcUi, Hud.Glass, true); Ui.Shadow(b, 0.3f, 5); var t = new AtcTag { Back = b, R = b.rectTransform }; Ui.Place(t.R, zero, mid, zero, new Vector2(186, 50)); t.Art = Hud.Art(t.R, ActIcons.Art("airplane"), zero, 34); Ui.Place(t.Art.rectTransform, new Vector2(0, 0.5f), mid, new Vector2(28, 0), new Vector2(34, 34)); t.Word = Ui.Label("Word", t.R, "", 21, Color.white, true, TextAnchor.MiddleLeft); Ui.Place(t.Word.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(50, 0), new Vector2(132, 44)); Hud.Fit(t.Word, 13); int n = i; var press = b.gameObject.AddComponent<Button>(); press.onClick.AddListener(() => { if (shift == s && atcTagged[n] != null) AtcAsk(atcTagged[n]); }); b.gameObject.SetActive(false); atcTags.Add(t); }
            // The radar. Tap a plane on it, tap the rim to see further out.
            var disc = Ui.Rect("Radar", Hud.Safe); disc.SetParent(atcUi, false); Ui.Place(disc, zero, zero, new Vector2(26, 26), Vector2.one * (RadarR * 2 + 16)); atcRadar = AirSheet.Make("Radar", disc, AtcRadar, true); var rg = atcRadar.gameObject.AddComponent<AirGrab>(); rg.Up = v => { if (shift != s) return; var hit = AtcNear(v); if (hit != null) { AtcFace(hit.At); AtcAsk(hit); } else { atcWide = !atcWide; Sfx("ui_click_002", 0.4f); } }; Ui.OwnSheet(disc);
            // Words on the radio: yours in mint, theirs in white.
            Text Cap2(float y, Color c, out Image back) { back = Ui.Panel("Radio", atcUi, new Color(0.03f, 0.06f, 0.12f, 0.82f), false, 2); back.raycastTarget = false; Ui.Place(back.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, y), new Vector2(900, 58)); var l = Ui.Label("Words", back.transform, "", 27, c, true, TextAnchor.MiddleCenter); Ui.Stretch(l.rectTransform); l.rectTransform.offsetMin = new Vector2(20, 0); l.rectTransform.offsetMax = new Vector2(-20, 0); Hud.Fit(l, 17); back.gameObject.SetActive(false); return l; }
            capYou = Cap2(-30, Hud.Mint, out capYouBack); capThem = Cap2(-94, Color.white, out capThemBack);
            Image Pic(string icon, Vector2 at, float size, Action tap) { Hud.RoundButton(atcUi, "camera", Hud.Glass, Color.white, size, tap, out var img); img.type = Image.Type.Simple; foreach (Transform c in img.transform) c.gameObject.SetActive(false); Hud.Art(img.transform, ActIcons.Art(icon), zero, size * 0.56f); Ui.Place(img.rectTransform, right, right, at, new Vector2(size, size)); return img; }
            atcZoom = Pic("eyes", new Vector2(-40, 40), 118, () => { s.FovTo = s.FovTo > 40 ? 13 : 62; if (s.FovTo > 40) s.Pick = null; }); atcHorn = Pic("delivery-truck", new Vector2(-176, 40), 118, () => { if (s.Sky.AnimalFor > 0 && s.TruckZ <= 0) { s.TruckZ = 90; s.Sky.Shoo(); AtcCaption("You", "Bird truck, there's a deer on the runway. Go lean on the horn.", false, true, 2); PlayClip(CarSound.Clip("horn"), 0.5f); } }); atcTurn = Pic("compass", new Vector2(-312, 40), 118, () => { if (s.Sky.Turn()) AtcCaption("You", "All stations, wind's changed. We're using runway " + s.Sky.F.Land.Name + ".", false, true, 2.4f); else AtcNote("Not with somebody lined up for it."); });
            Pic("door", new Vector2(-40, 178), 84, () => { if (s.Over) return; Hud.OpenDial("Leave the chair?", new List<RadialDial.Item> { new RadialDial.Item { Label = "Hand over", Sub = "Paid for what you've done so far.", Icon = "door", Pick = () => { if (shift == s && !s.Over) { s.Over = true; s.End = 0.2f; } } }, new RadialDial.Item { Label = "Stay", Sub = "They need you.", Icon = "microphone", Pick = () => { } } }, new RadialDial.Options { Icon = "microphone" }); });
            atcClock = Ui.Panel("Shift", atcUi, new Color(1, 1, 1, 0.25f), true); atcClock.raycastTarget = false; atcClock.type = Image.Type.Filled; atcClock.fillMethod = Image.FillMethod.Radial360; atcClock.fillOrigin = 2; atcClock.fillAmount = 0; atcClock.color = new Color(Hud.Mint.r, Hud.Mint.g, Hud.Mint.b, 0.85f); Ui.Place(atcClock.rectTransform, right, right, new Vector2(-35, 173), new Vector2(94, 94)); atcClock.transform.SetSiblingIndex(0); TalkHud();
        }
        readonly Flight[] atcTagged = new Flight[14];

        // ---------- Every frame ----------

        void AtcHudTick(AtcShift s, float dt)
        {
            if (atcUi == null) return; var sky = s.Sky; capYouLeft -= dt; capThemLeft -= dt; On(capYouBack.gameObject, capYouLeft > 0); On(capThemBack.gameObject, capThemLeft > 0); On(atcHorn.gameObject, sky.AnimalFor > 0 && s.TruckZ <= 0 && s.Role > 0); On(atcTurn.gameObject, sky.Tailwind > 4 && s.Role > 0); atcClock.fillAmount = Mathf.Clamp01(sky.Clock / sky.Until); atcFar = Mathf.Lerp(atcFar, atcWide ? 3900 : 900, 1 - Mathf.Exp(-7 * dt));
            if ((radarDue -= dt) <= 0) { radarDue = 0.08f; atcRadar.SetVerticesDirty(); } var tint = s.FovTo < 40 ? Hud.Mint : Hud.Glass; if (atcZoom.color != tint) atcZoom.color = tint;
            // A tag on every plane you can see. The ones that want you stay at the edge of the glass when you look away.
            float w = atcUi.rect.width, h = atcUi.rect.height; int n = 0; bool hide = Hud.Dial != null || s.Over; if (!hide) foreach (var f in sky.All)
            {
                if (n >= atcTags.Count) break; if (f.Now is Do.Parked or Do.Gone or Do.Wreck) continue; bool needs = sky.Needs(f) && !s.Over; var v = Rig.Cam.WorldToViewportPoint(f.At + Vector3.up * (f.Air ? 9 : 14)); bool seen = v.z > 0 && v.x > 0.02f && v.x < 0.98f && v.y > 0.02f && v.y < 0.97f; if (!seen && !needs) continue; if (!needs && !sky.Mine(f) && (f.At - s.Eye).sqrMagnitude > 1600 * 1600) continue;
                var p = new Vector2(v.x * w, v.y * h); if (!seen) { var d = f.At - s.Eye; float side = Mathf.DeltaAngle(s.Yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg); p = new Vector2(side < 0 ? 112 : w - 112, h * 0.5f + 60); for (int i = 0; i < n; i++) if ((atcTags[i].R.anchoredPosition - p).sqrMagnitude < 50 * 50) { p.y -= 60; i = -1; if (p.y < 120) break; } } else { p.y += 34; for (int i = 0; i < n; i++) { var q = atcTags[i].R.anchoredPosition; if (Mathf.Abs(q.x - p.x) < 180 && Mathf.Abs(q.y - p.y) < 52) { p.y = q.y + 54; i = -1; if (p.y > h - 30) break; } } } p.x = Mathf.Clamp(p.x, 100, w - 100); p.y = Mathf.Clamp(p.y, 60, h - 40); if (p.x < 460 && p.y < 380) p.y = 392;
                var t = atcTags[n]; atcTagged[n] = f; n++; On(t.R.gameObject, true); t.R.anchoredPosition = p; bool hot = f.Emergency || f.Low || f.Now == Do.Coming && needs && f.Left < 800; float beat = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * (hot ? 9 : 4)); t.Back.color = hot ? Color.Lerp(Hud.Coral, Color.white, beat * 0.25f) : needs ? Color.Lerp(Hud.Coral, Hud.Glass, 0.15f + beat * 0.25f) : f.Mine ? new Color(0.1f, 0.42f, 0.36f, 0.8f) : Hud.Glass; string pic = AtcPic(f); if (t.Pic != pic) { t.Pic = pic; t.Art.sprite = ActIcons.Art(pic); } if (t.Said != f.Call) { t.Said = f.Call; t.Word.text = f.Small ? f.Call.Replace("November ", "N") : f.Call; }
            }
            for (int i = n; i < atcTags.Count; i++) { atcTagged[i] = null; On(atcTags[i].R.gameObject, false); } TalkTick(s, dt);
        }

        static string AtcPic(Flight f)
        {
            if (f.Q == Quirk.Asleep && f.Naps > 0) return "sleeping-face"; if (f.Fuel < 9000 && f.Known) return "fuel-pump"; if (f.Q == Quirk.Sick && f.Known) return "stethoscope"; if (f.Low) return "eyes"; if (f.Q == Quirk.NoRadio && f.Known) return "light-bulb"; if (f.Emergency) return "warning"; if (f.Q == Quirk.Vip) return "star"; return f.Now switch { Do.Coming or Do.Rolling => "airplane-arrival", Do.Ready or Do.Clear => "door", Do.Short or Do.LineUp or Do.Lined or Do.Takeoff => "airplane-departure", _ => "airplane" };
        }

        void AtcCaption(string who, string text, bool hot, bool you, float seconds)
        {
            if (atcUi == null) return; var l = you ? capYou : capThem; var b = you ? capYouBack : capThemBack; l.text = text; if (!you) l.color = hot ? Shapes.Hex("#FFB3A6") : Color.white; b.rectTransform.sizeDelta = new Vector2(Mathf.Clamp(text.Length * 14.5f + 60, 260, 1100), 58); if (you) capYouLeft = seconds + 1; else capThemLeft = seconds;
        }

        // ---------- The radar ----------

        Vector2 OnRadar(Vector3 p) { var d = p - shift.Eye; var v = new Vector2(d.x, d.z); if (!atcWide || atcFar < 1500) v -= new Vector2(shift.Sky.F.Land.Strip == 0 && !shift.East ? -260 : 60, shift.East ? 300 : -140) * Mathf.InverseLerp(1500, 900, atcFar); return new Vector2(RadarR + 8, RadarR + 8) + v * (RadarR / atcFar); }
        void AtcRadar(AirSheet a)
        {
            var s = shift; if (s == null) return; var mid = new Vector2(RadarR + 8, RadarR + 8); var green = Shapes.Hex("#49E08C"); Color G(float k) => new Color(green.r, green.g, green.b, k); a.Disc(mid, RadarR + 7, Shapes.Hex("#D9DEE4")); a.Disc(mid, RadarR + 3, Shapes.Hex("#0B1F17"), Shapes.Hex("#04110C")); for (int i = 1; i < 4; i++) a.Slice(mid, RadarR * i / 3.2f - 0.6f, RadarR * i / 3.2f + 0.2f, 0, 360, G(0.22f));
            float sweep = Time.unscaledTime * 95 % 360; for (int i = 0; i < 6; i++) a.Slice(mid, 0, RadarR, sweep - i * 7 - 7, 7, G(0.16f - i * 0.026f)); float look = s.Yaw; a.Slice(mid, 6, RadarR, look - s.Fov * 0.5f, s.Fov, new Color(1, 1, 1, 0.05f));
            bool In(Vector2 p) => (p - mid).magnitude < RadarR - 4; var sky = s.Sky; foreach (var r in sky.F.Runs) { Vector2 p = OnRadar(r.Start), q = OnRadar(r.End); if (In(p) && In(q)) a.Line(p, q, atcFar < 1500 ? 4 : 2, new Color(1, 1, 1, r == sky.F.Land || r == sky.F.Leave ? 0.75f : 0.3f)); } if (atcFar < 1500) foreach (var g in sky.F.Gates) { var p = OnRadar(g.At); if (In(p)) a.Disc(p, 3, g.Who != null ? new Color(1, 1, 1, 0.5f) : G(0.5f)); } else { var w = sky.F.Land.Way; var from = OnRadar(sky.F.Land.Start - w * 200); for (int i = 0; i < 8; i++) { var p = OnRadar(sky.F.Land.Start - w * (300 + i * 360)); var q = OnRadar(sky.F.Land.Start - w * (480 + i * 360)); if (In(p) && In(q)) a.Line(p, q, 0.8f, G(0.55f)); } }
            foreach (var f in sky.All)
            {
                if (f.Now is Do.Gone) continue; if (f.Now == Do.Parked && atcFar < 1500 == false) continue; var p = OnRadar(f.At); if (!In(p)) { if (!sky.Needs(f)) continue; p = mid + (p - mid).normalized * (RadarR - 10); } bool needs = sky.Needs(f); var c = f.Now == Do.Parked ? new Color(1, 1, 1, 0.35f) : f.Emergency || needs ? Hud.Coral : f.Mine ? Hud.Mint : Color.white; if (needs || f.Emergency) { float k = Mathf.Repeat(Time.unscaledTime * 1.3f, 1); a.Disc(p, 5 + k * 17, new Color(c.r, c.g, c.b, 0), new Color(c.r, c.g, c.b, 0.7f * (1 - k))); }
                var dir = new Vector2(Mathf.Sin(f.Yaw * Mathf.Deg2Rad), Mathf.Cos(f.Yaw * Mathf.Deg2Rad)); a.Plane(p, dir, f == s.Pick ? 17 : 13, c, Shapes.Hex("#04110C")); if (f.Air && f.Cleared) a.Line(p + dir * 12, p + dir * 24, 1, Hud.Mint);
            }
            TalkRadar(a, mid); if (sky.AnimalFor > 0) { var p = OnRadar(sky.AnimalAt); if (In(p)) a.Disc(p, 6, Hud.Gold); } var wind = new Vector2(0, Mathf.Sign(sky.Wind)); if (sky.F.Flows > 1) { var at = mid + new Vector2(RadarR * 0.72f, RadarR * 0.5f); a.Line(at - wind * 16, at + wind * 12, 2, Hud.Gold); a.Line(at + wind * 16, at + wind * 4 + Vector2.right * 8, 2, Hud.Gold); a.Line(at + wind * 16, at + wind * 4 - Vector2.right * 8, 2, Hud.Gold); }
        }
        Flight AtcNear(Vector2 v) { Flight best = null; float low = 34; foreach (var f in shift.Sky.All) { if (f.Now is Do.Parked or Do.Gone or Do.Wreck) continue; float d = (OnRadar(f.At) - v).magnitude - (shift.Sky.Needs(f) ? 8 : 0); if (d < low) { low = d; best = f; } } return best; }
        void AtcFace(Vector3 at) { var d = at - shift.Eye; shift.Yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; shift.Pitch = Mathf.Clamp(-Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg, -30, 50); }

        // ---------- Look, tap, order ----------

        void AtcTap(Vector2 v)
        {
            var r = atcBack.rect; Flight best = null; float low = 90; foreach (var f in shift.Sky.All) { if (f.Now is Do.Parked or Do.Gone or Do.Wreck) continue; var p = Rig.Cam.WorldToViewportPoint(f.At + Vector3.up * 3); if (p.z <= 0) continue; float d = (new Vector2(p.x * r.width, p.y * r.height) - v).magnitude; if (d < low) { low = d; best = f; } } if (best != null) AtcAsk(best);
        }

        static readonly Dictionary<Told, (string name, string say, string icon)> OrderArt = new Dictionary<Told, (string, string, string)>
        {
            { Told.Land, ("Land", "The runway's theirs.", "airplane-arrival") }, { Told.GoAround, ("Go around", "Once more, from the top.", "warning") }, { Told.Orbit, ("Circle", "One big lap to make room.", "compass") }, { Told.Resume, ("Come in", "Enough circles.", "right-arrow") }, { Told.Slower, ("Slower", "Drop back a bit.", "chart-decreasing") }, { Told.Faster, ("Faster", "Close it up.", "chart-increasing") }, { Told.Push, ("Push back", "Out of the gate and off to the runway.", "delivery-truck") },
            { Told.Hold, ("Stop", "Right where they are.", "cross-mark") }, { Told.Move, ("Carry on", "On your way.", "check-mark-button") }, { Told.LineUp, ("Line up", "On the runway, and wait.", "round-pushpin") }, { Told.TakeOff, ("Take off", "Off you go.", "airplane-departure") }, { Told.Abort, ("Stop!", "Before they leave the ground.", "warning") }, { Told.Gate, ("Give a gate", "Where do they park?", "door") }, { Told.SayAgain, ("Say again", "They got it wrong. Tell them.", "megaphone") },
            { Told.GreenLight, ("Green light", "They can't hear you. They can see this.", "light-bulb") }, { Told.RedLight, ("Red light", "Stop, or go round.", "police-car-light") }, { Told.GearDown, ("Wheels down", "Tell them all's well.", "check-mark-button") }, { Told.GearUp, ("No wheels", "Get the fire trucks out.", "cross-mark") }, { Told.Wake, ("Wake them", "Louder this time.", "bell") },
        };

        /// The dial on a plane: only what makes sense for it right now.
        void AtcAsk(Flight f)
        {
            var s = shift; if (s == null || s.Over || Hud.Dial != null) return; s.Pick = f; var can = s.Sky.Can(f); if (can.Count == 0) { AtcNote(f.Call + (s.Sky.Mine(f) ? Pick(" is doing fine.", " knows what to do.") : " is talking to somebody else.")); return; } var items = new List<RadialDial.Item>();
            foreach (var x in can) { var o = x; var art = OrderArt[o]; string sub = art.say; if (o is Told.Land or Told.TakeOff or Told.LineUp) sub = "Runway " + (o == Told.Land ? s.Sky.F.Land : s.Sky.F.Leave).Name + ". " + sub; items.Add(new RadialDial.Item { Label = art.name, Sub = sub, Icon = art.icon, Pick = () => { if (o == Told.Gate) AtcGates(f); else AtcOrder(f, o); } }); }
            string kind = AirSpec.Of(f.Id).Name, now = f.Now switch { Do.Coming => f.Orbiting ? "going round in a circle" : f.Cleared ? "coming in to land" : Mathf.Max(1, Mathf.RoundToInt(f.Left / 58 / 5) * 5) + " seconds from the runway", Do.Ready => "at gate " + f.Gate?.Name, Do.Clear => "just landed, wants a gate", Do.Short => "waiting at the runway", Do.Lined => "on the runway, waiting", Do.TaxiIn => "on the way to gate " + f.Gate?.Name, _ => "on the move" }; Hud.OpenDial(f.Call, items, new RadialDial.Options { Icon = AtcPic(f), Text = kind + ", " + now + "." + (f.Mine ? " One of yours." : "") });
        }

        void AtcGates(Flight f)
        {
            var s = shift; if (s == null) return; var free = s.Sky.F.Gates.FindAll(g => g.Who == null); free.Sort((a, b) => (a.At - f.At).sqrMagnitude.CompareTo((b.At - f.At).sqrMagnitude)); if (free.Count == 0) { AtcNote("Every gate's full. They'll have to wait."); return; } var items = new List<RadialDial.Item>(); for (int i = 0; i < Mathf.Min(8, free.Count); i++) { var g = free[i]; int far = Mathf.RoundToInt((g.At - f.At).magnitude / 10) * 10; items.Add(new RadialDial.Item { Label = "Gate " + g.Name, Sub = (g.Name.StartsWith("N") ? "Out on the north side, " : "") + far + " yards.", Icon = "door", Pick = () => AtcOrder(f, Told.Gate, g) }); } Hud.OpenDial(f.Call, items, new RadialDial.Options { Icon = "door", Text = "Which one?" });
        }
    }
}

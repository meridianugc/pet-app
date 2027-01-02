using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The suit comes to you: call it from the phone, anywhere under open sky, and it flies in on its own and lands in front
    /// of you, standing there to be put on. Also what's done to it at the drawing table in the lab: the paint.
    public partial class Life
    {
        // ---------- Calling it ----------

        float suitComing = -1; Vector3 comeFrom, comeTo; float comeYaw; TrailRenderer comeSmoke; const float ComeTime = 4.6f;
        bool SuitCallable => Lab.Yours || Save.suits.flown || suitLent > 0;

        /// A clear spot with nothing over it, close to here.
        bool OpenSpot(Vector3 near, float from, float to, float room, out Vector3 at)
        {
            Vector3? under = null; for (float r = from; r <= to; r += 1.5f) for (int i = 0; i < 16; i++)
            {
                float a = i * Mathf.PI / 8 + r; var p = near + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r); bool ok = Town.Walkable(p); for (int k = 0; ok && k < 8; k++) ok = Town.Walkable(p + Quaternion.Euler(0, k * 45, 0) * Vector3.forward * room);
                if (!ok || p.z >= Workplace.From || Manor.Indoors(p)) continue; at = OnGround(p); if (p.z > -5000 && PocketPet.Town.GroundY(p.x, p.z, 400) > at.y + 1.5f) continue; if (p.z > -5000 && Physics.Raycast(at + Vector3.up * 30, Vector3.down, 28.2f, ~0, QueryTriggerInteraction.Ignore)) { under ??= at; continue; } return true;      // not where a tree stands, if there's anywhere else; under a hill, a bridge or a tunnel roof nobody can come down to it
            }
            at = under ?? OnGround(near); return under != null;
        }

        public void CallSuit()
        { if (handOn) { Toast("There's no cell in it.", true); return; }
            Hud.CloseModal(); if (suitOn || suitComing >= 0) return; var me = You.transform.position;
            if (InCar || InPlane || Inside || ShopIn != null || AtWork || Underground || Deployed || InMine || InPrison || Lab.Down || InVilla || Abroad.Here != null && Abroad.Here != Abroad.Coast) { Toast("Call it from outside, on your own feet.", true); return; }
            var ahead = Flat(Rig.Cam.transform.forward).normalized; if (!OpenSpot(me + ahead * 4.5f, 0, 14, 1.2f, out var at)) { Toast("It needs a bit more room to land.", true); return; }
            SuitAway(); if (!suitMade) FindSuitHome(); comeTo = at; comeYaw = Yaw(at, me); comeFrom = at - ahead * 60 + Vector3.up * 120 + Right(ahead) * 150f; suitComing = 0; StartCoroutine(SuitSetsOff()); PlayClip(AirSounds.Clip("suit_light"), 0.2f); Hud.Say(SuitKind.Of(SuitIs).Name + " is on its way.", Hud.Gold, 2.5f);
        }

        bool suitGetting, suitSetsOff;
        /// Everything it takes to draw it and its dials, a little at a time, while it's still out of sight.
        IEnumerator GetSuit(int which)
        {
            suitGetting = true; yield return Suit.Ready(which, Rig.Cam); if (suitUi == null) { PerfLog.Did("suit dials"); MakeSuitHud(); suitUi.gameObject.SetActive(false); if (visorUi != null) visorUi.SetActive(false); yield return null; } suitGetting = false;
        }
        IEnumerator SuitSetsOff()
        {
            int which = SuitIs; suitSetsOff = true; while (suitGetting) yield return null; yield return GetSuit(which); suitSetsOff = false; if (suitComing != 0 || suitOn || InPlane || SuitIs != which) { if (suitComing == 0) suitComing = -1; yield break; }
            SuitAway(); PerfLog.Did("suit built"); suit = Suit.Build(transform, comeFrom, comeYaw, which); suit.Damage = SuitStage; suit.Wear();
        }

        /// In on a long curve, flat out, up on its tail over the spot, and down on one knee.
        bool SuitComes(float dt)
        {
            if (suitComing < 0) return false; if (suitSetsOff) return true; if (suit == null || suitOn || InPlane) { suitComing = -1; return false; }
            suitComing += dt / ComeTime; float k = Mathf.Clamp01(suitComing), fly = Mathf.Clamp01(k / 0.72f), down = Mathf.InverseLerp(0.72f, 1, k); var over = comeTo + Vector3.up * 16;
            Vector3 Way(float q) { var mid = Vector3.Lerp(comeFrom, over, 0.55f) + Vector3.down * 34; q = 1 - (1 - q) * (1 - q) * (1 - q * 0.35f); return Vector3.Lerp(Vector3.Lerp(comeFrom, mid, q), Vector3.Lerp(mid, over, q), q); }
            var p = fly < 1 ? Way(fly) : Vector3.Lerp(over, comeTo, down * down * (1.7f - 0.7f * down)); var v = fly < 1 ? (Way(Mathf.Min(1, fly + 0.01f)) - Way(Mathf.Max(0, fly - 0.01f))) : Vector3.down; bool cruise = fly < 0.86f;
            float yaw = cruise && Flat(v).sqrMagnitude > 0.001f ? Quaternion.LookRotation(Flat(v)).eulerAngles.y : Mathf.MoveTowardsAngle(suit.transform.eulerAngles.y, comeYaw, dt * 260); suit.transform.SetPositionAndRotation(p, Quaternion.Euler(0, yaw, 0));
            suit.Now = cruise ? Suit.Pose.Cruise : Suit.Pose.Hover; suit.Climb = cruise ? Mathf.Asin(Mathf.Clamp(v.normalized.y, -1, 1)) * Mathf.Rad2Deg : 0; suit.Pace = cruise ? 60 : 0; suit.Open = cruise ? 1 : 0.5f; suit.Thrust = cruise ? 0.9f : 0.75f; suit.Heat = 0.35f; suit.Lean = cruise ? 0 : -14 * (1 - down); suit.Dark = FlyDark; suit.Tick(dt);
            if (down > 0.5f && (suitDustClock -= dt) < 0) { suitDustClock = 0.1f; SuitPuffs(comeTo, false, 3, 0.8f, 4.5f); }
            if (k < 1) return true;
            suitComing = -1; suit.Slam(); suit.Now = Suit.Pose.Stand; PlayClip(CarSound.Any("thud"), 0.9f); Haptics.Hit(0.8f); SuitPuffs(comeTo, false, 26, 1.3f, 7); suitKneel = 1.2f; return true;
        }
        float suitKneel;

        // ---------- Its paint ----------

        static readonly (string zone, string name, string icon, float much)[] SprayZones = { ("Plate", "The plates", "shield", 1), ("Trim", "The dark parts", "t-shirt", 2.6f), ("Metal", "The metal", "wrench", 1.25f) };
        static readonly (string name, string hex)[] SprayColors =
        {
            ("As it was built", ""), ("Salt white", "#FFFFFF"), ("Sand", "#D8B27A"), ("Copper", "#C8743A"), ("Burnt orange", "#C4501B"), ("Oxblood", "#6E1A1C"), ("Desert olive", "#6C7046"), ("Pine", "#1F4B38"),
            ("Sea glass", "#6FB7A8"), ("Storm blue", "#2F4F74"), ("Midnight", "#1A2440"), ("Plum", "#4A2A4F"), ("Rose", "#D98A93"), ("Gunmetal", "#4A4E55"), ("Black", "#17181B"),
        };

        static string SprayOf(LifeSave s, int which, string zone) { string key = which + "|" + zone + "|"; foreach (var p in s.suits.paints) if (p.StartsWith(key)) return p.Substring(key.Length); return ""; }
        static Color SprayTint(string zone, string hex)
        {
            if (hex == "") return Color.white; float much = 1; foreach (var z in SprayZones) if (z.zone == zone) much = z.much; var c = Shapes.Hex(hex) * much; c.a = 1; return c;
        }
        void SprayOn() { Suit.Sprayed = (which, zone) => SprayTint(zone, zone == sprayZone && which == SuitIs && sprayTry != null ? sprayTry : SprayOf(Save, which, zone)); }

        PartCarousel spray; string sprayZone, sprayTry; float sprayTurn;
        /// Which part, then the colors: the suit in its case wears each one as you go past it.
        void OpenSpray()
        {
            if (suit == null || suitOn || LabBusy) return; var items = new List<RadialDial.Item>();
            foreach (var z in SprayZones) { var at = z; string hex = SprayOf(Save, SuitIs, z.zone); items.Add(new RadialDial.Item { Label = z.name, Sub = SprayName(hex), Icon = z.icon, Pick = () => SprayColor(at.zone, at.name) }); }
            Hud.OpenDial("Paint " + SuitKind.Of(SuitIs).Name, items, new RadialDial.Options { Icon = "artist-palette" });
        }
        static string SprayName(string hex) { foreach (var c in SprayColors) if (c.hex == hex) return c.name; return SprayColors[0].name; }

        void SprayColor(string zone, string title)
        {
            Hud.CloseModal(); int start = Mathf.Max(0, Array.FindIndex(SprayColors, c => c.hex == SprayOf(Save, SuitIs, zone))); var cards = new List<PartCarousel.Card>(); string now = SprayOf(Save, SuitIs, zone);
            foreach (var c in SprayColors) cards.Add(new PartCarousel.Card { Title = c.name, Swatch = c.hex == "" ? Shapes.Hex(zone == "Plate" ? "#E9E4D8" : zone == "Trim" ? "#2A2D33" : "#B9713A") : Shapes.Hex(c.hex), Tag = c.hex == now ? "ON IT" : null });
            sprayZone = zone; if (spray != null) Destroy(spray.gameObject); You.ResetAll();
            spray = PartCarousel.Open(Hud.Safe, title, cards, start, i => { sprayTry = SprayColors[i].hex; Suit.Spray(SuitIs, zone); }, i => (SprayColors[i].hex == SprayOf(Save, SuitIs, zone) ? "Done" : "Spray it on", Hud.Mint, true), i =>
            {
                string key = SuitIs + "|" + zone + "|"; if (SprayColors[i].hex == SprayOf(Save, SuitIs, zone)) { SprayDone(); return; }
                Save.suits.paints.RemoveAll(p => p.StartsWith(key)); if (SprayColors[i].hex != "") Save.suits.paints.Add(key + SprayColors[i].hex); if (!Shooting) Save.Write(); AirSounds.Under("hiss", 0.7f); if (suit != null) SuitPuffs(suit.Middle, true, 10, 0.5f, 1.2f); Haptics.Hit(0.4f); spray.RefreshButton(); SprayDone();
            });
            Hud.RoundButton(spray.transform, "cross", Hud.Glass, Color.white, 76, SprayDone, out var x); Ui.Place(x.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-40, 12), new Vector2(76, 76)); sprayTurn = 0; SprayLook();
        }

        void SprayDone()
        {
            if (spray == null) return; Destroy(spray.gameObject); spray = null; string z = sprayZone; sprayTry = null; Suit.Spray(SuitIs, z); Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Snap();
        }

        /// Slowly from side to side in front of its case while you choose.
        void SprayLook()
        {
            if (spray == null) return; if (suit == null || suitOn || !Lab.Down) { SprayDone(); return; }
            sprayTurn += Time.deltaTime; var p = suit.transform.position; float a = suit.transform.eulerAngles.y + Mathf.Sin(sprayTurn * 0.45f) * 34; var at = p + Quaternion.Euler(0, a, 0) * Vector3.forward * 3.5f + Vector3.up * 1.5f; var look = p + Vector3.up * 0.82f;
            Rig.Mode = CameraRig.View.Scope; Rig.Cam.transform.SetPositionAndRotation(at, Quaternion.LookRotation(look - at)); Rig.Cam.fieldOfView = 46; Rig.Cam.nearClipPlane = 0.08f; Rig.Focus = p;
        }
    }
}

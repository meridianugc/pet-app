using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Your crew fights like the others do: from behind something. Hold the crew button and slide to tell them what to
    /// do: push up, hold here, cover you, or fall back.
    public partial class Life
    {
        enum CrewOrder { Cover, Push, Hold, Back }
        CrewOrder order; Vector3 orderSpot, pushWay = Vector3.forward; float orderedAt = -99;
        RectTransform orderDial; Image orderImg; readonly Image[] orderParts = new Image[4]; bool orderOpen; Vector2 orderDrag;

        partial class Ally { public FightMap.Face Hide; public bool HasHide; public Vector3 HideAt, PeekAt; public float Until, Think, Crouch; public bool Peek; public readonly List<Vector3> Way = new List<Vector3>(); public int WayAt; }

        static readonly (string icon, string say, string answer)[] OrderSet =
        {
            ("shield", "Cover me", "Got your back."), ("up", "Push up", "Moving up!"), ("drop", "Hold here", "Holding."), ("falloff", "Fall back", "Falling back!"),
        };

        /// Whoever is fighting beside you: your crew, or the people on a contract with you.
        List<Ally> Mates => OnContract ? squad : allies;

        void GiveOrder(CrewOrder o)
        {
            order = o; orderSpot = You.transform.position; orderedAt = Time.time; Sfx("ui_click_002", 0.5f);
            // Up is toward the middle of the fight, seen from you. Somebody coming round behind doesn't turn it about.
            var mid = Vector3.zero; int n = 0; foreach (var f in foes) if (f.Active && !f.Calm && !f.Held_ && (f.Team == 0 || f.Team == 2)) { mid += Flat(f.Pos); n++; }
            var toward = n > 0 ? mid / n - Flat(orderSpot) : Vector3.zero; pushWay = (toward.sqrMagnitude > 1 ? toward : Flat(You.transform.forward)).normalized;
            Ally who = null; foreach (var a in Mates) if (a.Active) { a.HasHide = false; a.Think = 0; a.Way.Clear(); if (who == null || Random.value < 0.4f) who = a; }
            if (who != null) NpcLine(who.Body, OrderSet[(int)o].answer, 1.6f);
        }

        /// Where this one goes and whether they're up and shooting. False: nothing to hide behind around here.
        bool AllyCover(Ally a, Foe target, float td, Arms.Gun gun, float dt, out Vector3 move, out float speed, out bool fires)
        {
            move = Vector3.zero; speed = 0; fires = true; var p = a.Pos; float now = Time.time;
            if (!FightMap.Inside(p) || target == null && order != CrewOrder.Hold) { a.HasHide = false; return false; }
            var foe = target != null ? Flat(target.Pos) : Flat(p + a.Body.transform.forward * 10);
            if (a.HasHide && (Vector3.Dot(a.Hide.Out, (foe - a.HideAt).normalized) > 0.25f || a.Hide.Car != null && !a.Hide.Car.isActiveAndEnabled)) a.HasHide = false;
            if (!a.HasHide)
            {
                if (now < a.Think) return false;
                a.Think = now + Random.Range(0.8f, 1.6f); if (!AllyHide(a, foe, gun)) return false;
            }
            while (a.WayAt < a.Way.Count && Flat(a.Way[a.WayAt] - p).sqrMagnitude < 0.1f) a.WayAt++;
            if (a.WayAt < a.Way.Count) { move = Flat(a.Way[a.WayAt] - p).normalized; speed = 3.9f; a.Crouch = Mathf.MoveTowards(a.Crouch, 0, dt * 4); GunPose.On(a.Body).Crouch = a.Crouch; fires = td < 16; return true; }
            // Up to shoot, down again.
            if (now > a.Until) { a.Peek = !a.Peek; a.Until = now + (a.Peek ? Random.Range(1.6f, 3f) : Random.Range(0.8f, 1.8f)); }
            var goal = a.Peek ? a.PeekAt : a.HideAt; var left = Flat(goal - p); if (left.sqrMagnitude > 0.004f) a.Body.transform.position = Vector3.MoveTowards(p, new Vector3(goal.x, p.y, goal.z), dt * 2.4f);
            float low = !a.Hide.Low ? 0 : a.Peek ? Mathf.Clamp((StandOver - a.Hide.Top - 0.12f) / 0.52f, 0, 0.7f) : 1.12f; a.Crouch = Mathf.MoveTowards(a.Crouch, low, dt * 4.2f); GunPose.On(a.Body).Crouch = a.Crouch;
            fires = a.Peek && left.sqrMagnitude < 0.04f; return true;
        }

        bool AllyHide(Ally a, Vector3 foe, Arms.Gun gun)
        {
            // How far from the enemy, and from where they were told to be.
            var me = Flat(You.transform.position); var anchor = order == CrewOrder.Hold ? Flat(orderSpot) : me; float want = order == CrewOrder.Push ? 8 : order == CrewOrder.Back ? 22 : Mathf.Clamp(gun.Range * 0.55f, 9, 16), best = float.MaxValue; var p = Flat(a.Pos); bool any = false;
            FightMap.Faces(p, order == CrewOrder.Push ? 16 : 12, foeFaces); FightMap.Face face = default; Vector3 hide = default, peek = default; var up = Vector3.up * FightMap.GroundAt(p); float far = (foe - p).magnitude, gain = Mathf.Clamp(Vector3.Dot(foe - p, pushWay) - 7, 0, 4);
            foreach (var c in foeFaces)
                for (int s = 0; s < 2; s++)
                {
                    float len = c.Length, k = Mathf.Clamp(c.Low ? len * (0.24f + 0.52f * s) : s == 0 ? 0.32f : len - 0.32f, 0.3f, Mathf.Max(0.3f, len - 0.3f)); var spot = c.Spot(k); var to = foe - spot; float d = to.magnitude;
                    if (d < 4.5f || Vector3.Dot(c.Out, to / d) > -0.3f) continue;
                    // Pushing up only ever goes on toward the fight, falling back only further off.
                    if (order == CrewOrder.Push && Vector3.Dot(spot - p, pushWay) < gain || order == CrewOrder.Back && d < Mathf.Min(far + 5, 20)) continue;
                    float score = (spot - p).magnitude * 0.7f + Mathf.Abs(d - want) * (order == CrewOrder.Back || order == CrewOrder.Push ? 1.4f : 0.7f) + (order == CrewOrder.Push ? 0 : (spot - anchor).magnitude * (order == CrewOrder.Hold ? 0.8f : 0.35f)); if (score >= best) continue;
                    var from = c.Low ? spot : c.Spot(s == 0 ? -LeanOut : len + LeanOut); if (FightMap.Blocked(spot, 0.1f) || !WalkableHere(new Vector3(spot.x, a.Pos.y, spot.z)) || !c.Low && FightMap.Blocked(from, 0.08f) || (spot - me).sqrMagnitude < 1) continue;
                    if (Mates.Exists(o => o != a && o.HasHide && (o.HideAt - spot).sqrMagnitude < 0.7f) || foes.Exists(f => f.HasHide && (f.HideAt - spot).sqrMagnitude < 4) || !SeesOver(from + up + Vector3.up * 1.45f, foe + up + Vector3.up * 1.2f, c)) continue;
                    best = score; face = c; hide = spot; peek = from; any = true;
                }
            if (!any || !FightMap.Way(p, hide, a.Way)) return false;
            a.Hide = face; a.HideAt = hide; a.PeekAt = peek; a.HasHide = true; a.WayAt = 0; a.Peek = false; a.Until = Time.time + Random.Range(0.3f, 0.9f); return true;
        }

        // ---------- The button and its dial ----------

        void SetUpOrderHud()
        {
            Hud.RoundButton(combatUi, "crew", HudDark, Color.white, 82, null, out orderImg); AtLeft(orderImg, 350, 210, 41); Hud.AddCaption(orderImg.transform, "Crew");
            var hold = orderImg.gameObject.AddComponent<HoldButton>(); hold.Changed = v => { if (v) { orderOpen = true; orderDrag = Vector2.zero; } else if (orderOpen) { orderOpen = false; int k = OrderPick(); if (k >= 0) GiveOrder((CrewOrder)k); } }; hold.Dragged = d => orderDrag += d;
            orderDial = Ui.Rect("Orders", orderImg.transform); orderDial.anchorMin = orderDial.anchorMax = orderDial.pivot = new Vector2(0.5f, 0.5f); orderDial.sizeDelta = Vector2.zero;
            // Up: push. Right: cover me. Down: hold. Left: fall back.
            for (int i = 0; i < 4; i++)
            {
                var at = OrderWay(i) * 122; var part = RoundPart(OrderSet[i].say, orderDial, HudDark, 88, at); orderParts[i] = part; var pic = RoundPart("Icon", part.transform, Color.white, 46, new Vector2(0, 5)); pic.sprite = Icons.Get(OrderSet[i].icon);
                Hud.AddCaption(part.transform, OrderSet[i].say);
            }
            orderDial.gameObject.SetActive(false);
        }

        static Vector2 OrderWay(int i) => i == (int)CrewOrder.Push ? Vector2.up : i == (int)CrewOrder.Cover ? Vector2.right : i == (int)CrewOrder.Hold ? Vector2.down : Vector2.left;
        int OrderPick() { if (orderDrag.magnitude < 28) return -1; int best = 0; float dot = -2; for (int i = 0; i < 4; i++) { float d = Vector2.Dot(OrderWay(i), orderDrag.normalized); if (d > dot) { dot = d; best = i; } } return best; }

        void OrderHudTick()
        {
            bool show = Mates.Exists(a => a.Active) && (raidStage >= 3 || OnContract && (!lakeOn || lakeDay == LakeRaid));
            if (orderImg == null) { if (!show) return; SetUpOrderHud(); }
            Show(orderImg, show); if (!show) { orderOpen = false; order = CrewOrder.Cover; }
            Show(orderDial, orderOpen); int pick = orderOpen ? OrderPick() : -1;
            for (int i = 0; i < 4; i++) { orderParts[i].color = i == pick ? HudOn : i == (int)order ? new Color(0.35f, 0.42f, 0.55f, 0.85f) : HudDark; orderParts[i].rectTransform.localScale = Vector3.one * (i == pick ? 1.14f : 1); }
        }
    }
}

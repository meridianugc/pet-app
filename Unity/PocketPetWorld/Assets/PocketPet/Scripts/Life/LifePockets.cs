using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Picking pockets. Fall in behind somebody and a picture of what they're carrying shows beside them. Hold the
    /// button and you match their step while your hand goes in. Bump them, let them turn, or rush it and they feel it:
    /// then they've got you by the wrist.
    public partial class Life
    {
        Avatar mark; string markHas; bool pickHeld; float pickIn, pickFelt, markLooked, wristUntil; Vector3 markWas; float markSpeed; Scuffle wrist;
        readonly List<(Avatar who, float at)> pats = new List<(Avatar, float)>(); readonly Dictionary<Avatar, float> picked = new Dictionary<Avatar, float>();
        RectTransform pickUi; Image pocketImg, markImg, pickRing, feltRing; string markPic = "wallet";
        static readonly string[] PatLines = { "My wallet. Where's my wallet?", "Wait. I had it a second ago.", "Somebody took my... Hey!", "No, no, no. It's gone." };
        static readonly string[] FeltLines = { "Hey! That's MY pocket!", "Got you! Thief!", "Is that your hand?!", "Oh no you don't!" };

        float Sly => Mathf.Clamp01(Save.picks / 40f);        // how good you've become at this
        string Carries(Avatar a) { float r = Nature(a, 31); return r < 0.5f ? "cash" : r < 0.74f ? "phone" : r < 0.93f ? "watch" : "necklace"; }

        void SetUpPockets()
        {
            pickUi = Ui.Rect("Pockets", Hud.Safe); Ui.Stretch(pickUi);
            var b = Hud.RoundButton(pickUi, "pickpocket", Hud.Glass, Color.white, 128, null, out pocketImg); AtCorner(pocketImg, 180, 300, 64); Hud.AddCaption(pocketImg.transform, "Hold"); var h = b.gameObject.AddComponent<HoldButton>(); h.Changed = d => pickHeld = d; h.Dragged = Rig.LookBy;
            pickRing = RingPart("In", pocketImg.transform, Shapes.Hex("#3DDC97"), 138, 0.06f); feltRing = RingPart("Felt", pocketImg.transform, Shapes.Hex("#FF5A4E"), 156, 0.05f);
            markImg = RoundPart("Mark", Hud.Root, HudDark, 58, Vector2.zero); markImg.rectTransform.anchorMin = markImg.rectTransform.anchorMax = new Vector2(0.5f, 0.5f); markImg.transform.SetAsFirstSibling(); var pic = RoundPart("Icon", markImg.transform, Color.white, 34, Vector2.zero); pic.sprite = Icons.Get("wallet"); markImg.gameObject.SetActive(false); pickUi.gameObject.SetActive(false);
        }

        void PocketTick(float dt)
        {
            if (pickUi == null) return; var me = You.transform.position; bool free = FistFree && !gunOut && !fistsOn && !Hud.Busy && Time.time > wristUntil;
            if (pickHeld && mark != null) { }
            else if (Time.time > markLooked + 0.15f || Time.time < markLooked)
            {
                markLooked = Time.time; Avatar best = null; float bd = 1.75f * 1.75f; var way = Quaternion.Euler(0, Rig.Eyes ? Rig.Yaw : You.transform.eulerAngles.y, 0) * Vector3.forward;
                if (free) foreach (var a in Avatar.Live.ToArray())
                {
                    if (a == null) continue; var to = a.transform.position - me; if (Mathf.Abs(to.y) > 0.8f) continue; to.y = 0; float d = to.sqrMagnitude; if (d >= bd || d < 0.04f) continue;
                    // From behind, or somebody out cold.
                    if (!Fightable(a) || Scared.On(a) || a.GetComponent<Keeper>() != null || townies.Exists(t => t.Is(a)) || picked.TryGetValue(a, out float again) && Time.time < again) continue;
                    if (Vector3.Dot(a.transform.forward, to.normalized) < 0.35f || Vector3.Dot(way, to.normalized) < 0.5f) continue; best = a; bd = d;
                }
                if (best != mark) { mark = best; pickIn = pickFelt = 0; markSpeed = 0; if (mark != null) { markWas = mark.transform.position; markHas = Carries(mark); } }
            }
            var down = mark == null && free ? DownNear(me) : null; bool show = free && (mark != null || down != null); if (pickUi.gameObject.activeSelf != show) pickUi.gameObject.SetActive(show); bool seen = false;
            if (!show) { pickHeld = false; if (markImg.gameObject.activeSelf) markImg.gameObject.SetActive(false); return; }
            if (down != null)
            {
                BigSpot(pocketImg); pickRing.fillAmount = feltRing.fillAmount = 0; Show(markImg, false); if (!pickHeld) return; pickHeld = false; picked[down] = Time.time + 9999; liftFrom = Time.time; int n = Mathf.RoundToInt(10 + Nature(down, 41) * 120); Save.dirty += n; Toast("+$" + n + " from their pockets"); Sfx("cash_rustle", 0.55f); Remember(down, "robbed", 0.5f); Witnessed(me, 0, false); return;
            }
            var p = mark.transform.position; if (dt > 0) markSpeed = Mathf.Lerp(markSpeed, Flat(p - markWas).magnitude / dt, 1 - Mathf.Exp(-dt * 6)); markWas = p; var gap = Flat(p - me); float dist = gap.magnitude;
            bool behind = dist > 0.05f && Vector3.Dot(mark.transform.forward, gap / dist) > 0.2f;
            if (pickHeld)
            {
                // Your feet fall in with theirs while your hand works.
                You.Cap = Mathf.Min(You.Cap, dist > 1.0f ? markSpeed + 0.9f : dist > 0.72f ? markSpeed + 0.15f : Mathf.Max(0.2f, markSpeed - 0.4f)); FistHands.On(You.Look).On_ = null;
                float near = Mathf.InverseLerp(1.55f, 0.7f, dist); if (dist < 1.55f && behind) pickIn += dt * Mathf.Lerp(0.35f, 1.0f, near) * Mathf.Lerp(0.85f, 1.35f, Sly);
                float mine = You.Moving ? You.Run ? 4.5f : 1.6f : 0, off = Mathf.Abs(mine - markSpeed); float risk = 0.1f + (dist < 0.5f ? 1.6f : 0) + (dist > 1.25f ? 0.5f : 0) + (behind ? 0 : 2.2f) + (off > 1 ? 0.7f : 0) + (You.Run ? 1.5f : 0);
                pickFelt += dt * risk * Mathf.Lerp(1, 0.55f, Sly) * (0.7f + Nature(mark, 33) * 0.9f) * (crouched ? 1.25f : 1);
                if (pickFelt >= 1) { Felt(); return; }
                if (pickIn >= 1) { Lift(); return; }
            }
            else { pickIn = Mathf.MoveTowards(pickIn, 0, dt * 1.5f); pickFelt = Mathf.MoveTowards(pickFelt, 0, dt * 0.35f); }
            BigSpot(pocketImg); pickRing.fillAmount = pickIn; feltRing.fillAmount = pickFelt; pocketImg.color = pickHeld ? HudOn : HudDark;
            var at3 = Rig.Cam.WorldToScreenPoint(p + mark.transform.right * 0.42f + Vector3.up * 1.05f); if (at3.z > 0 && RectTransformUtility.ScreenPointToLocalPointInRectangle(Hud.Root, at3, null, out var at)) { seen = true; markImg.rectTransform.anchoredPosition = at; SetIcon(markImg, ref markPic, Haul.All[Haul.Index(markHas)].Icon, null); }
            Show(markImg, seen);
        }

        /// Somebody lying there who can't stop you.
        Avatar DownNear(Vector3 me)
        {
            foreach (var b in brawls) if (b.Beaten && b.Who != null && b.Who.Limp && !picked.ContainsKey(b.Who) && Flat(BodyParts.Of(b.Who).Chest - me).sqrMagnitude < 1.3f * 1.3f) return b.Who;
            var c = Corpse.Closest(me, 1.3f); return c != null && c.TryGetComponent<Avatar>(out var a) && !picked.ContainsKey(a) ? a : null;
        }

        void Lift()
        {
            var a = mark; mark = null; pickHeld = false; pickIn = pickFelt = 0; picked[a] = Time.time + 600; Save.picks++; Remember(a, "picked", 0.2f); TrainPick();
            if (markHas == "cash") { int n = Mathf.RoundToInt(20 + Nature(a, 41) * Nature(a, 42) * 420); Save.dirty += n; Toast("+$" + n + " from a wallet"); Sfx("cash_rustle", 0.5f); }
            else { var s = Haul.All[Haul.Index(markHas)]; Save.loot[Haul.Index(markHas)]++; Toast(s.Name + ". Gold Coast Pawn gives about $" + s.Worth + "."); Sfx("cash_rustle", 0.4f); }
            pats.Add((a, Time.time + Random.Range(7f, 16f)));
        }

        void TrainPick() { if (Save.picks == 10 || Save.picks == 25 || Save.picks == 40) Toast(Save.picks == 40 ? "Nobody feels a thing anymore." : "Your fingers are getting lighter."); }

        /// They felt it. A hand closes round your wrist, and the whole street hears about it.
        void Felt()
        {
            var a = mark; mark = null; pickHeld = false; pickIn = pickFelt = 0; picked[a] = Time.time + 600; wristUntil = Time.time + 2.5f; NpcLine(a, Pick(FeltLines), 2.6f); Sfx("slap", 0.7f); Rig.KickBy(0.9f, Random.Range(-1f, 1f)); Remember(a, "robbed", 0.5f);
            var b = StartBrawl(a, true, true); if (b == null) return; fistsOn = true; fistUpUntil = Time.time + 9; b.Now = Scuffle.Do.Grip; b.Since = Time.time; b.For = 1.7f; b.TheyBegan = false; Witnessed(a.transform.position, 9, false); Crowd(a.transform.position);
        }
    }
}

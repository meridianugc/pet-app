using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Vic's contracts, up close: somebody in a back alley with a friend or two watching the street. Any way you like,
    /// but he pays more when nobody ever knew you were there.
    public partial class Life
    {
        class CloseHit { public Vector3 At; public string Name, Model; public int Skin, Hair, Top, Bottom, Pay; public float Until; public Foe Target; public bool Heard; }

        CloseHit closeHit;
        RectTransform closeCard; RawImage closePhoto; Image closeRing;
        const float CloseTime = 420;
        const int QuietBonus = 4000;

        void AcceptCloseHit()
        {
            // Back alleys with something to hide a body in, not on top of you and not at Vic's own door.
            var me = You.transform.position; var spots = new List<Vector3>();
            foreach (var d in Town.Dumpsters) if (Flat(d - me).magnitude > 90 && Flat(d - VicAt).magnitude > 40 && StandNear(d, 2, 7, out _)) spots.Add(d);
            if (spots.Count == 0) { Toast("Vic: \"Nobody worth it right now. Try again soon.\""); return; }
            spots.Sort((a, b) => Flat(a - me).sqrMagnitude.CompareTo(Flat(b - me).sqrMagnitude));
            var kind = Avatar.Bodies[Random.Range(0, 5)];
            closeHit = new CloseHit { At = spots[Random.Range(0, Mathf.Min(3, spots.Count))], Name = HitNames[Random.Range(0, HitNames.Length)], Model = kind.model, Skin = Random.Range(0, 6), Hair = Random.Range(0, 8), Top = Random.Range(0, 12), Bottom = Random.Range(0, 8), Pay = 9000 + Random.Range(0, 7) * 500, Until = Time.time + CloseTime };
            TakePhoto(closeHit.Model, closeHit.Skin, closeHit.Hair, closeHit.Top, closeHit.Bottom, -1, false);
            SetWaypoint(closeHit.At, closeHit.Name); Sfx("ui_confirmation_002", 0.5f);
            Toast("Vic: \"" + closeHit.Name + ". Hangs around a back alley, it's on your map. Keep it quiet and there's $" + QuietBonus.ToString("N0") + " on top.\"");
        }

        bool StandNear(Vector3 at, float near, float far, out Vector3 spot)
        {
            for (int i = 0; i < 24; i++)
            {
                spot = Flat(at) + Quaternion.Euler(0, i * 137.5f, 0) * Vector3.forward * Mathf.Lerp(near, far, i / 24f);
                if (Town.Walkable(spot)) return true;
            }
            spot = at; return false;
        }

        void CloseHitTick()
        {
            bool card = closeHit != null && Hud.Walking && !Hud.Busy && !Sniping;
            if (closeCard == null) { if (!card) return; SetUpCloseCard(); }
            if (closeCard.gameObject.activeSelf != card) closeCard.gameObject.SetActive(card);
            if (closeHit == null) return;
            var h = closeHit; if (card) { closePhoto.texture = hitPhoto; closeRing.fillAmount = Mathf.Clamp01((h.Until - Time.time) / CloseTime); }
            var me = InCar && MyCar != null ? MyCar.transform.position : You.transform.position;
            if (h.Target == null)
            {
                if (Time.time > h.Until) { CloseHitOver("Too slow. They went home."); return; }
                if (Flat(h.At - me).magnitude > 72 || Inside) return;
                if (!StandNear(h.At, 2, 7, out var spot)) { CloseHitOver("They never showed."); return; }
                h.Target = SpawnFoe(0, spot, 0, 60, false, h.Top, h.Bottom, h.Name); Dress(h); MakeCalm(h.Target, h.At);
                int friends = Random.Range(1, 3);
                for (int i = 0; i < friends; i++) if (StandNear(h.At + Quaternion.Euler(0, 90 + i * 150, 0) * Vector3.forward * 7, 0, 5, out var post)) MakeCalm(SpawnFoe(0, post, 5, 60, false), h.At);
                return;
            }
            var t = h.Target;
            if (!t.Calm && t.Active && !t.Held_) h.Heard = true;
            if (!t.Active && !t.GaveUp && !t.Leaving)
            {
                if (t.Down || t.Last == Ending.None)
                {
                    bool quiet = !h.Heard && Save.wanted == 0; int pay = h.Pay + (quiet ? QuietBonus : 0);
                    DirtyEarn(pay); Save.contractsDone++; closeHit = null; ClearWaypoint(false, true);
                    Sfx("jingle_money", 0.6f); Hud.Say((quiet ? "Nobody saw a thing.  +$" : "Done.  +$") + pay.ToString("N0"), Hud.Mint, 3);
                }
                return;
            }
            if (t.GaveUp || t.Leaving || t.Body == null || !foes.Contains(t)) CloseHitOver("They got away.");
        }

        /// The one in the photo, not just anybody.
        void Dress(CloseHit h)
        {
            var old = h.Target.Body; var body = Avatar.Spawn(Town.transform, h.Model, h.Skin, h.Hair, h.Top, h.Bottom, h.Name);
            body.Mirror = true; body.transform.SetPositionAndRotation(old.transform.position, old.transform.rotation); body.Play("idle", false, true);
            h.Target.Body = body; var hold = h.Target.Held.GetComponent<GunHold>(); hold.Hand = body.Hand; hold.Owner = body.transform; Destroy(old.gameObject);
        }

        void CloseHitOver(string why)
        {
            closeHit = null; ClearWaypoint(false, true); Sfx("ui_error_004", 0.5f); Toast("Vic: \"" + why + " Contract's off.\"", true);
        }

        /// Their photo in the corner, with the time left running round it.
        void SetUpCloseCard()
        {
            var back = RoundPart("Contract", Hud.Root, HudDark, 104, Vector2.zero); closeCard = back.rectTransform;
            Ui.Place(closeCard, new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -250), new Vector2(104, 104)); closeCard.SetAsFirstSibling();
            var hole = RoundPart("Face", back.transform, Color.white, 90, Vector2.zero); hole.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var pic = Ui.Rect("Photo", hole.transform); closePhoto = pic.gameObject.AddComponent<RawImage>(); closePhoto.raycastTarget = false;
            pic.anchorMin = pic.anchorMax = pic.pivot = new Vector2(0.5f, 0.5f); pic.anchoredPosition = new Vector2(0, -52); pic.sizeDelta = new Vector2(180, 225);
            closeRing = RingPart("Left", back.transform, Hud.Coral, 104, 0.07f);
        }
    }
}

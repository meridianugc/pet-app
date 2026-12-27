using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Hands up: Punch (hold it for a hook), Block, Shove and Grab under your right thumb, what's in your hand, and how
    /// much breath you have left round the punch button. A small fist sits there when somebody's in front of you, and a
    /// picture of whatever is lying at your feet. All pictures.
    public partial class Life
    {
        RectTransform fistUi; Image fistImg, punchImg, fistBlockImg, shoveImg, collarImg, windRing, pickImg, dropArmImg, fistHp, fistHpDisc, foeRing; string fistPic = "fist", punchPic = "fist", collarPic = "grab", pickPic = "bat";
        Text collarCaption;

        void SetUpFists()
        {
            fistUi = Ui.Rect("Fists", Hud.Safe); Ui.Stretch(fistUi); fistUi.gameObject.SetActive(false);
            var punch = Hud.RoundButton(fistUi, "fist", Shapes.Hex("#E2463A"), Color.white, 148, null, out punchImg); AtCorner(punchImg, 150, 272, 74); Hud.AddCaption(punchImg.transform, "Punch"); var a = punch.gameObject.AddComponent<HoldButton>(); a.Changed = PressPunch; a.Dragged = d => { if (fistsOn) Rig.LookBy(d); };
            windRing = RingPart("Breath", punchImg.transform, new Color(1, 1, 1, 0.9f), 158, 0.05f);
            var block = Hud.RoundButton(fistUi, "shield", HudDark, Color.white, 104, null, out fistBlockImg); AtCorner(fistBlockImg, 312, 222, 52); Hud.AddCaption(fistBlockImg.transform, "Block"); var b = block.gameObject.AddComponent<HoldButton>(); b.Changed = d => fistBlock = d; b.Dragged = Rig.LookBy;
            Hud.RoundButton(fistUi, "shove", HudDark, Color.white, 92, PressShove, out shoveImg); AtCorner(shoveImg, 290, 356, 46); Hud.AddCaption(shoveImg.transform, "Shove");
            Hud.RoundButton(fistUi, "grab", HudDark, Color.white, 92, PressCollar, out collarImg); AtCorner(collarImg, 156, 420, 46); Hud.AddCaption(collarImg.transform, "Grab"); collarCaption = collarImg.transform.Find("Caption").GetComponent<Text>();
            Hud.RoundButton(fistUi, "drop", HudDark, Color.white, 78, () => { Mine.Take(null); }, out dropArmImg); AtCorner(dropArmImg, 404, 318, 39); Hud.AddCaption(dropArmImg.transform, "Drop");
            // Your health, by the same corner as in a gunfight, and theirs over their head.
            var ring = Ui.Panel("Health", fistUi, HudDark, true); fistHpDisc = ring; ring.type = Image.Type.Simple; ring.raycastTarget = false; Ui.Place(ring.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(44, -26), new Vector2(104, 104));
            RingPart("Back", ring.transform, new Color(1, 1, 1, 0.13f), 90, 0.1f); fistHp = RingPart("Health", ring.transform, Shapes.Hex("#3DDC97"), 90, 0.1f); var heart = RoundPart("Heart", ring.transform, Color.white, 34, Vector2.zero); heart.sprite = Icons.Get("heart");
            var foe = RoundPart("Theirs", Hud.Root, HudDark, 40, Vector2.zero); foe.rectTransform.anchorMin = foe.rectTransform.anchorMax = new Vector2(0.5f, 0.5f); foe.transform.SetAsFirstSibling(); foeRing = RingPart("Left", foe.transform, Shapes.Hex("#FF5A4E"), 44, 0.16f); var f = RoundPart("Fist", foe.transform, Color.white, 22, Vector2.zero); f.sprite = Icons.Get("fist"); foe.gameObject.SetActive(false);

            Hud.RoundButton(Hud.Safe, "fist", Hud.Glass, Color.white, 92, PressFists, out fistImg); AtCorner(fistImg, 95, 272, 46); Hud.AddCaption(fistImg.transform, "Hands"); fistImg.gameObject.SetActive(false);
            Hud.RoundButton(Hud.Safe, "bat", HudOn, Color.white, 92, PickUpScrap, out pickImg); AtCorner(pickImg, 404, 430, 46); Hud.AddCaption(pickImg.transform, "Pick up"); pickImg.gameObject.SetActive(false);
        }

        /// One big button at a time says what's right in front of you: take it, talk, pick the lock. These stand in for
        /// the big button in the corner (LifeControls.cs), on the very same spot.
        bool BigTaken => Out(takeImg) || Out(pickLockImg) || Out(prisonImg) || pocketBig && Out(pocketImg);
        static bool Out(Image i) => i != null && i.gameObject.activeInHierarchy;
        void BigSpot(Image big) { big.type = Image.Type.Simple; AtCorner(big, 97, 150, 64); big.rectTransform.localScale = Vector3.one * (MainR / 64); }
        /// Beside it, for a second choice (kick the door in, a treat for the dog).
        static void SideSpot(Image img, float r = 54) { AtCorner(img, 400, 235, r); img.rectTransform.localScale = Vector3.one; }

        /// A stranger's pocket is only the big button when nothing else in reach wants it.
        bool pocketBig;
        void PocketSpot()
        {
            bool other = Out(takeImg) || Out(pickLockImg) || Out(prisonImg);
            if (!pickHeld || other) pocketBig = !other && (offer == null || offer.Off);
            if (pocketBig) BigSpot(pocketImg); else if (other) { AtCorner(pocketImg, 475, 365, 64); pocketImg.rectTransform.localScale = Vector3.one * 0.72f; } else { SideSpot(pocketImg, 64); pocketImg.rectTransform.localScale = Vector3.one * 0.84f; }
        }

        float fistLooked; bool fistOffer;

        void FistHudTick()
        {
            if (fistUi == null) return; bool free = FistFree && !Hud.Busy && !gunOut;
            if (fistUi.gameObject.activeSelf != (fistsOn && free)) fistUi.gameObject.SetActive(fistsOn && free);
            // Offered when there's somebody (or a bag) right there and nothing in your hands.
            if (Time.time > fistLooked + 0.25f || Time.time < fistLooked) { fistLooked = Time.time; fistOffer = free && !fistsOn && (InReach(2.1f, 42, out fistFor_) != null || fistFor_ != null && !townies.Exists(t => t.Is(fistFor_)) || NearBag(2.2f) != null || Mine.Held != null); }
            Show(fistImg, free && !fistsOn && fistOffer); if (fistImg.gameObject.activeSelf) AtCorner(fistImg, 225, 422, 46);
            Show(pickImg, free && scrapNear != null && Mine.Held == null); if (pickImg.gameObject.activeSelf) { SetIcon(pickImg, ref pickPic, scrapNear.Kind.Icon, "Pick up"); if (!fistsOn) AtCorner(pickImg, 345, 400, 46); else AtCorner(pickImg, 404, 430, 46); }

            // How the one you're facing is holding up.
            Scuffle who = null; if (free) foreach (var b in brawls) if (b.Up && b.Now != Scuffle.Do.Talk && Flat(b.Pos - You.transform.position).sqrMagnitude < 36 && (who == null || Flat(b.Pos - You.transform.position).sqrMagnitude < Flat(who.Pos - You.transform.position).sqrMagnitude)) who = b;
            bool seen = false; if (who != null && Time.time - who.LastHit < 4) { var p = Rig.Cam.WorldToScreenPoint(BodyParts.Of(who.Who).Head + Vector3.up * 0.34f); if (p.z > 0 && RectTransformUtility.ScreenPointToLocalPointInRectangle(Hud.Root, p, null, out var at)) { seen = true; ((RectTransform)foeRing.transform.parent).anchoredPosition = at; foeRing.fillAmount = Mathf.Clamp01(who.Hp / who.Full); } }
            Show(foeRing.transform.parent, seen);
            if (!fistUi.gameObject.activeSelf) return;
            var arm = Mine.Held; SetIcon(punchImg, ref punchPic, arm != null ? arm.Kind.Icon : "fist", arm != null ? "Swing" : "Punch"); SetIcon(collarImg, ref collarPic, collar != null ? "drop" : arm != null ? arm.Kind.Icon : "grab", collar != null || arm != null ? "Throw" : "Grab"); collarImg.color = collar != null ? HudOn : HudDark;
            Show(dropArmImg, arm != null); Show(fistHpDisc, !Dash.MapShown); windRing.fillAmount = fistWind; windRing.color = fistWind < 0.25f ? Shapes.Hex("#FF8A5C") : new Color(1, 1, 1, 0.9f); fistBlockImg.color = fistBlock ? HudOn : HudDark; punchImg.color = Punching || fistHeld ? Shapes.Hex("#FF6B5E") : Shapes.Hex("#E2463A"); fistHp.fillAmount = Save.hp / 100f; fistHp.color = Save.hp < 30 ? Shapes.Hex("#FF5A4E") : Shapes.Hex("#3DDC97");
        }
    }
}

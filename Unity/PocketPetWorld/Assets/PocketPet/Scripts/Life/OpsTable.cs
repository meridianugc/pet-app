using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    public partial class Life
    {
        /// Somebody of yours, as a photo on the table.
        internal void HandPhoto(Image dot, int who, float size) { var f = SquadFaces[who]; FacePhoto(dot, new People.Person { Id = "hand-" + who, Name = f.Name, Color = "#3B4A3F", Model = f.Model, Skin = f.Skin, Hair = f.Hair, Top = ContractTop[who % 4], Bottom = ContractPants[who % 4] }, size); }
        internal string HandName(int who) => SquadFaces[who].Name;
    }

    /// Operations: the world as a model on the table, a flag wherever somebody needs somebody. You tap one, slide your price along
    /// and see how likely it is, and seal it; then two envelopes are opened, yours and Corvus's. What you've won you lead
    /// yourself, or you pick faces, trucks and a helicopter and let them go.
    public class OpsTable : MonoBehaviour
    {
        class Spot { public Vector3 At; public RectTransform T; public Image Ring; public CompanyBid Bid; public CompanyTeam Team; }
        enum Side { Bid, Sealed, Won, Lost, Team, Out }
        Life life; RectTransform root, safe, card, share; readonly List<Spot> spots = new List<Spot>(); CompanyBid open; CompanyTeam away; Side side; int price, trucks; bool heli, sent; readonly List<int> who = new List<int>(); Vector3 eye, from; Quaternion look, fromLook; float came; Text priceText, chanceText, oddsText; Image chanceRing, oddsRing; RectTransform knob;
        static readonly Color Dark = new Color(0.07f, 0.085f, 0.14f, 0.92f), SkyBlue = new Color(0.45f, 0.75f, 1);
        /// For the test.
        public int Flags => spots.Count; public bool CardUp => open != null || away != null; public string State => side.ToString(); public float Chance => open != null ? life.BidChance(open, price) : 0;
        public void Tap(CompanyBid b) => Pick(b, null); public void Price(int p) { price = p; Shown(); } public void Seal() { if (side == Side.Bid && open != null) StartCoroutine(Opened()); } public void PickTeam() { side = Side.Team; Suggest(); Card(); } public void Go() => Send(); public void Lead() => Leads();

        public void Open(Life l)
        {
            life = l; root = (RectTransform)transform; var cam = life.Rig.Cam.transform; from = cam.position; fromLook = cam.rotation; life.OpsCamera(true); var mid = life.OpsAt + new Vector3(0.34f, 0, 0.02f); eye = mid + new Vector3(0, 0.9f, -0.74f); look = Quaternion.LookRotation(mid - eye);
            safe = Hud.SafeArea(root); Hud.RoundButton(safe, "close", new Color(0, 0, 0, 0.45f), Color.white, 84, () => life.Hud.CloseModal(), out var close); close.type = Image.Type.Simple; Ui.Place(close.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -18), new Vector2(84, 84));
            var crest = Hud.Art(safe, ActIcons.Art(Life.CompanyCrests[life.Save.companyCrest % Life.CompanyCrests.Length]), Vector2.zero, 64); Ui.Place(crest.rectTransform, new Vector2(0, 1), Vector2.one / 2, new Vector2(160, -60), Vector2.one * 64); var name = Ui.Label("Name", safe, life.CompanyTitle, 38, Color.white, true, TextAnchor.UpperLeft); Ui.Shadow(name, 0.6f, 2); Ui.Place(name.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(204, -34), new Vector2(460, 52));
            card = Ui.Rect("Card", safe); Ui.Place(card, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-28, 0), new Vector2(430, 640)); share = Ui.Rect("Share", safe); Ui.Place(share, new Vector2(0, 0), new Vector2(0, 0), new Vector2(250, 60), new Vector2(150, 150)); Pins(); Share();
        }

        /// How much of the work is still Corvus's.
        void Share()
        {
            foreach (Transform t in share) Destroy(t.gameObject); if (life.CorvusGone) { Hud.Art(share, ActIcons.Art("trophy"), Vector2.zero, 84); Word(share, "All of it's open", -86, Color.white, 24); return; }
            Dial(share, Vector2.zero, 140, new Color(1, 1, 1, 0.16f), 1); Dial(share, Vector2.zero, 140, Hud.Coral, life.Save.corvusShare / 100f); Word(share, life.Save.corvusShare + "%", 0, Color.white, 34); Word(share, "Corvus", -90, Color.white, 24);
        }
        static Image Dial(Transform on, Vector2 at, float size, Color c, float part) { var i = Ui.Rect("Dial", on).gameObject.AddComponent<Image>(); i.sprite = Icons.Ring(0.12f); i.color = c; i.raycastTarget = false; i.type = Image.Type.Filled; i.fillMethod = Image.FillMethod.Radial360; i.fillOrigin = (int)Image.Origin360.Top; i.fillClockwise = true; i.fillAmount = part; Ui.Place(i.rectTransform, Vector2.one / 2, Vector2.one / 2, at, Vector2.one * size); return i; }
        static Text Word(Transform on, string s, float y, Color c, int size, float x = 0) { var l = Ui.Label("Word", on, s, size, c, true); l.raycastTarget = false; Ui.Shadow(l, 0.6f, 2); Ui.Place(l.rectTransform, Vector2.one / 2, Vector2.one / 2, new Vector2(x, y), new Vector2(300, size + 12)); return l; }

        void Pins()
        {
            foreach (var s in spots) if (s.T != null) Destroy(s.T.gameObject); spots.Clear(); foreach (var b in life.Save.companyBids) Add(life.OnOps(life.BidSpot(b)), life.BidIcon(b), life.BidName(b), new Spot { Bid = b }); foreach (var t in life.Save.companyTeams) Add(life.OnOps(Life.BidAt[t.bid.zone] + new Vector2(-9, -9)), "busts-in-silhouette", null, new Spot { Team = t }); if (card != null) card.SetAsLastSibling(); Rings();
        }
        void Add(Vector3 at, string icon, string name, Spot s)
        {
            s.At = at; float size = name != null ? 88 : 62; var disc = Ui.Panel("Flag", root, Dark, true); disc.type = Image.Type.Simple; s.T = disc.rectTransform; s.T.SetSiblingIndex(0); Ui.Place(s.T, Vector2.one / 2, Vector2.one / 2, Vector2.zero, Vector2.one * size); disc.gameObject.AddComponent<Button>().onClick.AddListener(() => { if (side != Side.Sealed) Pick(s.Bid, s.Team); });
            s.Ring = Ui.Rect("Ring", s.T).gameObject.AddComponent<Image>(); s.Ring.sprite = Icons.Ring(0.07f); s.Ring.raycastTarget = false; Ui.Place(s.Ring.rectTransform, Vector2.one / 2, Vector2.one / 2, Vector2.zero, Vector2.one * (size + 6)); Hud.Art(s.T, ActIcons.Art(icon), Vector2.zero, size * 0.6f);
            if (name != null) { var under = Ui.Panel("Under", s.T, new Color(0.05f, 0.05f, 0.1f, 0.72f), false, 0.7f); under.raycastTarget = false; Ui.Place(under.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 1), new Vector2(0, -4), new Vector2(26 + name.Length * 11.5f, 30)); var l = Ui.Label("Name", s.T, name, 21, Color.white, true, TextAnchor.UpperCenter); l.raycastTarget = false; Ui.Shadow(l, 0.7f, 2); Ui.Place(l.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 1), new Vector2(0, -2), new Vector2(240, 30)); }
            spots.Add(s);
        }
        void Rings() { foreach (var s in spots) s.Ring.color = s.Bid != null && s.Bid == open || s.Team != null && s.Team == away ? Color.white : s.Team != null ? SkyBlue : s.Bid.won ? Hud.Mint : Hud.Gold; }

        void Pick(CompanyBid b, CompanyTeam t) { Life.Sfx("ui_click_002", 0.5f); open = b; away = t; side = t != null ? Side.Out : b.won ? Side.Won : Side.Bid; if (b != null && !b.won) price = Mathf.RoundToInt(b.value * 0.82f / 100) * 100; Card(); Rings(); }

        // ---------- The card ----------

        void Card()
        {
            foreach (Transform t in card) Destroy(t.gameObject); priceText = chanceText = oddsText = null; chanceRing = oddsRing = null; knob = null; if (open == null && away == null) return; var back = Ui.Panel("Back", card, new Color(Dark.r, Dark.g, Dark.b, 1), false, 1.2f); Ui.Stretch(back.rectTransform);
            var b = open ?? away.bid; Hud.Art(card, ActIcons.Art(life.BidIcon(b)), new Vector2(150, 262), 72); Line(life.BidName(b), 36, Color.white, -28, 50); Line(Life.BidZones[b.zone] + ", " + b.days + " days", 23, Hud.Muted, -76, 32);
            if (side == Side.Team) { TeamCard(b); return; } if (side == Side.Out) { Line("Back in " + Mathf.Max(1, away.back - life.Save.tourDay) + (away.back - life.Save.tourDay <= 1 ? " day" : " days"), 30, SkyBlue, -128, 42); for (int i = 0; i < away.who.Count && i < 8; i++) Face(away.who[i], new Vector2(-138 + i % 4 * 92, 60 - i / 4 * 118), true, null); return; }
            Line("\"" + life.BidSays(b) + "\"", 22, Hud.Gold, -120, 104);
            // How bad, and what it takes: skulls and trucks, not words.
            for (int i = 0; i < 3; i++) { var a = Hud.Art(card, ActIcons.Art("skull"), new Vector2(-166 + i * 44, 76), 40); a.color = new Color(1, 1, 1, i < b.risk ? 1 : 0.18f); } for (int i = 0; i < b.trucks; i++) Hud.Art(card, ActIcons.Art("delivery-truck"), new Vector2(20 + i * 50, 76), 44);
            if (side == Side.Bid) BidCard(b); else if (side == Side.Won) WonCard(b);
        }
        Text Line(string text, int size, Color c, float y, float tall, bool bold = true) { var l = Ui.Label("Line", card, text, size, c, bold, TextAnchor.UpperLeft); l.raycastTarget = false; Ui.Place(l.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, y), new Vector2(370, tall)); return l; }
        void Press(string word, Color c, Vector2 at, float wide, System.Action act) { var go = Ui.Panel("Press " + word, card, c, false, 1.4f); Ui.Place(go.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), at, new Vector2(wide, 88)); var g = Ui.Label("Word", go.transform, word, 32, Hud.Ink, true); g.raycastTarget = false; Ui.Stretch(g.rectTransform); go.gameObject.AddComponent<Button>().onClick.AddListener(() => act()); }

        const float Wide = 350;
        int Lowest => Mathf.RoundToInt(open.value * 0.5f / 100) * 100;
        int Highest => Mathf.RoundToInt(open.value * 1.1f / 100) * 100;
        void BidCard(CompanyBid b)
        {
            Dial(card, new Vector2(120, -34), 124, new Color(1, 1, 1, 0.14f), 1); chanceRing = Dial(card, new Vector2(120, -34), 124, Hud.Mint, 1); chanceText = Word(card, "", -34, Color.white, 30, 120); priceText = Ui.Label("Price", card, "", 50, Color.white, true, TextAnchor.MiddleLeft); priceText.raycastTarget = false; Ui.Place(priceText.rectTransform, Vector2.one / 2, Vector2.one / 2, new Vector2(-75, -26), new Vector2(230, 64)); var your = Ui.Label("Your", card, "Your price", 21, Hud.Muted, true, TextAnchor.MiddleLeft); your.raycastTarget = false; Ui.Place(your.rectTransform, Vector2.one / 2, Vector2.one / 2, new Vector2(-75, -68), new Vector2(230, 30));
            var bar = Ui.Panel("Slide", card, new Color(1, 1, 1, 0), false); Ui.Place(bar.rectTransform, Vector2.one / 2, Vector2.one / 2, new Vector2(0, -142), new Vector2(Wide, 90)); var line = Ui.Panel("Track", bar.transform, new Color(1, 1, 1, 0.2f), true); line.raycastTarget = false; Ui.Place(line.rectTransform, Vector2.one / 2, Vector2.one / 2, Vector2.zero, new Vector2(Wide, 14)); var k = Ui.Panel("Knob", bar.transform, Color.white, true); k.raycastTarget = false; k.type = Image.Type.Simple; knob = k.rectTransform; Ui.Place(knob, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * 58);
            bar.gameObject.AddComponent<SlideBar>().Moved = p => { int was = price; price = Mathf.RoundToInt(Mathf.Lerp(Lowest, Highest, Mathf.Clamp01(p.x / Wide)) / 100) * 100; if (was != price) { Haptics.Hit(0.08f); Shown(); } };
            Press("Seal it", Hud.Gold, new Vector2(0, 26), 370, Seal); Shown();
        }
        void Shown()
        {
            if (priceText == null || open == null) return; float c = life.BidChance(open, price); priceText.text = "$" + price.ToString("N0"); chanceText.text = Mathf.RoundToInt(c * 100) + "%"; chanceRing.fillAmount = c; chanceRing.color = c > 0.6f ? Hud.Mint : c > 0.3f ? Hud.Gold : Hud.Coral; knob.anchoredPosition = new Vector2(Mathf.InverseLerp(Lowest, Highest, price) * Wide, 0);
        }

        /// Two envelopes on the table. Yours first.
        IEnumerator Opened()
        {
            side = Side.Sealed; var b = open; int theirs = b.theirs; bool won = life.SealBid(b, price); Card(); Life.Sfx("ui_confirmation_002", 0.5f); var mine = Envelope(-96, Hud.Mint, life.CompanyTitle); var other = Envelope(96, Hud.Coral, life.TheOther); yield return new WaitForSecondsRealtime(0.7f); yield return Tear(mine, price); yield return new WaitForSecondsRealtime(0.55f); yield return Tear(other, theirs); Haptics.Hit(won ? 0.5f : 0.25f); Life.Sfx(won ? "jingle_skill" : "ui_error_004", 0.7f);
            var says = Word(card, won ? "It's yours" : life.TheOther + " got it", -170, won ? Hud.Mint : Hud.Coral, 40); says.rectTransform.sizeDelta = new Vector2(400, 60); yield return new WaitForSecondsRealtime(1.7f); Share(); life.HqPins(); if (won) { side = Side.Won; Card(); } else { side = Side.Lost; open = null; Card(); } Pins();
        }
        RectTransform Envelope(float x, Color c, string name)
        {
            var e = Ui.Panel("Envelope", card, new Color(0.9f, 0.85f, 0.74f), false); Ui.Place(e.rectTransform, Vector2.one / 2, Vector2.one / 2, new Vector2(x, -40), new Vector2(176, 128)); var flap = Ui.Rect("Flap", e.transform).gameObject.AddComponent<Image>(); flap.color = new Color(0.72f, 0.65f, 0.52f); flap.raycastTarget = false; Ui.Place(flap.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -8), new Vector2(160, 46)); var seal = Ui.Panel("Seal", e.transform, c, true); seal.type = Image.Type.Simple; seal.raycastTarget = false; Ui.Place(seal.rectTransform, Vector2.one / 2, Vector2.one / 2, new Vector2(0, 8), Vector2.one * 40); Word(e.transform, name, -88, Color.white, 23); return e.rectTransform;
        }
        IEnumerator Tear(RectTransform e, int n)
        {
            Life.Sfx("ui_click_002", 0.7f); var flap = e.Find("Flap") as RectTransform; var seal = e.Find("Seal"); if (seal != null) Destroy(seal.gameObject); var paper = Ui.Panel("Paper", e, Color.white, false); paper.raycastTarget = false; Ui.Place(paper.rectTransform, Vector2.one / 2, Vector2.one / 2, Vector2.zero, new Vector2(156, 84)); var t = Ui.Label("Sum", paper.transform, "$" + n.ToString("N0"), 32, Hud.Ink, true); t.raycastTarget = false; Ui.Stretch(t.rectTransform);
            for (float k = 0; k < 1; k += Time.unscaledDeltaTime / 0.32f) { float s = Mathf.SmoothStep(0, 1, k); flap.localScale = new Vector3(1, 1 - 2 * s, 1); paper.rectTransform.anchoredPosition = new Vector2(0, s * 58); yield return null; } flap.localScale = new Vector3(1, -1, 1); paper.rectTransform.anchoredPosition = new Vector2(0, 58);
        }

        void WonCard(CompanyBid b)
        {
            var pay = Word(card, "$" + b.price.ToString("N0"), 0, Hud.Mint, 48); pay.rectTransform.sizeDelta = new Vector2(380, 64); bool lead = b.job >= 0, team = b.zone != 3; float y = -118;
            if (lead) Big(new Vector2(team ? -96 : 0, y), "saluting-face", "Lead it", Leads); if (team) Big(new Vector2(lead ? 96 : 0, y), "busts-in-silhouette", "Send a team", PickTeam); var l = Word(card, life.BidBrief(b), -246, new Color(1, 1, 1, 0.8f), 20); l.rectTransform.sizeDelta = new Vector2(376, 70);
        }
        void Big(Vector2 at, string icon, string word, System.Action act) { var d = Ui.Panel("Big " + word, card, new Color(1, 1, 1, 0.14f), true); d.type = Image.Type.Simple; Ui.Place(d.rectTransform, Vector2.one / 2, Vector2.one / 2, at, Vector2.one * 132); Hud.Art(d.transform, ActIcons.Art(icon), Vector2.zero, 82); Word(d.transform, word, -84, Color.white, 24); d.gameObject.AddComponent<Button>().onClick.AddListener(() => act()); }

        // ---------- Who goes ----------

        void Suggest() { who.Clear(); foreach (var h in life.HandsIn) if (who.Count < 4) who.Add(h.who); trucks = Mathf.Min(Mathf.Max(open.trucks, 0), life.TrucksIn); heli = false; }
        void TeamCard(CompanyBid b)
        {
            var hands = life.HandsIn; if (hands.Count == 0) Word(card, "Nobody's in", 60, Hud.Coral, 32); for (int i = 0; i < hands.Count && i < 12; i++) { int w = hands[i].who; Face(w, new Vector2(-138 + i % 4 * 92, 140 - i / 4 * 104), who.Contains(w), () => { if (!who.Remove(w)) who.Add(w); Card(); }); }
            for (int i = 0; i < 2; i++) { int n = i + 1; bool can = life.TrucksIn >= n; Toggle(new Vector2(-150 + i * 78, -164), "delivery-truck", trucks >= n, can, () => { trucks = trucks >= n ? n - 1 : n; Card(); }); } Toggle(new Vector2(6, -164), "helicopter", heli, life.KitesIn > 0, () => { heli = !heli; Card(); });
            float o = who.Count == 0 ? 0 : life.TeamOdds(b, who, trucks, heli); Dial(card, new Vector2(132, -164), 104, new Color(1, 1, 1, 0.14f), 1); oddsRing = Dial(card, new Vector2(132, -164), 104, o > 0.65f ? Hud.Mint : o > 0.4f ? Hud.Gold : Hud.Coral, o); oddsText = Word(card, Mathf.RoundToInt(o * 100) + "%", -164, Color.white, 26, 132); Press("Send them", who.Count > 0 ? Hud.Mint : Hud.Muted, new Vector2(0, 22), 370, Send);
        }
        void Face(int w, Vector2 at, bool on, System.Action act)
        {
            var ring = Ui.Panel("Face " + w, card, on ? Hud.Mint : new Color(1, 1, 1, 0.12f), true); ring.type = Image.Type.Simple; Ui.Place(ring.rectTransform, Vector2.one / 2, Vector2.one / 2, at, Vector2.one * 78); var dot = Ui.Panel("Dot", ring.transform, Dark, true); dot.type = Image.Type.Simple; dot.raycastTarget = false; Ui.Place(dot.rectTransform, Vector2.one / 2, Vector2.one / 2, Vector2.zero, Vector2.one * 68); life.HandPhoto(dot, w, 68); if (!on) ring.gameObject.AddComponent<CanvasGroup>().alpha = 0.5f; Word(ring.transform, life.HandName(w), -49, Color.white, 17); if (act != null) ring.gameObject.AddComponent<Button>().onClick.AddListener(() => { Life.Sfx("ui_click_002", 0.4f); act(); });
        }
        void Toggle(Vector2 at, string icon, bool on, bool can, System.Action act) { var d = Ui.Panel("Toggle " + icon, card, on ? new Color(Hud.Mint.r, Hud.Mint.g, Hud.Mint.b, 0.55f) : new Color(1, 1, 1, can ? 0.14f : 0.05f), true); d.type = Image.Type.Simple; Ui.Place(d.rectTransform, Vector2.one / 2, Vector2.one / 2, at, Vector2.one * 70); var a = Hud.Art(d.transform, ActIcons.Art(icon), Vector2.zero, 44); if (!can) a.color = new Color(1, 1, 1, 0.25f); else d.gameObject.AddComponent<Button>().onClick.AddListener(() => { Life.Sfx("ui_click_002", 0.4f); act(); }); }

        void Leads() { if (sent || open == null || !open.won || open.job < 0) return; sent = true; var b = open; Life.Sfx("ui_confirmation_002", 0.6f); life.Hud.CloseModal(); life.LeadBid(b); }
        void Send() { if (sent || side != Side.Team || open == null || who.Count == 0) return; sent = true; var b = open; Life.Sfx("ui_confirmation_002", 0.6f); life.SendTeam(b, who, trucks, heli); life.Hud.CloseModal(); life.TeamLeaves(); }

        void LateUpdate()
        {
            if (life == null) return; came = Mathf.Min(1, came + Time.unscaledDeltaTime / 0.55f); float k = Mathf.SmoothStep(0, 1, came); var cam = life.Rig.Cam; cam.transform.SetPositionAndRotation(Vector3.Lerp(from, eye, k), Quaternion.Slerp(fromLook, look, k)); cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, 60, k); var size = root.rect.size;
            foreach (var s in spots) { var v = cam.WorldToViewportPoint(s.At + Vector3.up * (s.Bid != null ? 0.13f : 0.07f)); s.T.anchoredPosition = new Vector2((v.x - 0.5f) * size.x, (v.y - 0.5f) * size.y); if (s.T.gameObject.activeSelf) s.T.anchoredPosition = new Vector2(Mathf.Clamp(s.T.anchoredPosition.x, -size.x / 2 + 70, size.x / 2 - 70), Mathf.Clamp(s.T.anchoredPosition.y, -size.y / 2 + 84, size.y / 2 - 60)); }
            // Flags keep off each other's names.
            for (int turn = 0; turn < 6; turn++) for (int a = 0; a < spots.Count; a++) for (int b = a + 1; b < spots.Count; b++)
            {
                if (spots[a].Bid == null || spots[b].Bid == null) continue; var d = spots[b].T.anchoredPosition - spots[a].T.anchoredPosition; float x = 190 - Mathf.Abs(d.x), y = 126 - Mathf.Abs(d.y); if (x <= 0 || y <= 0) continue;
                var push = x < y ? new Vector2(d.x < 0 ? -x : x, 0) / 2 : new Vector2(0, d.y < 0 ? -y : y) / 2; spots[a].T.anchoredPosition -= push; spots[b].T.anchoredPosition += push;
            }
        }
        void OnDestroy() { if (life == null) return; if (life.Ops == this) life.Ops = null; life.OpsCamera(false); }
    }
}

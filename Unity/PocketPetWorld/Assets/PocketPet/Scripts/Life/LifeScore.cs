using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Big scores: a job you hear about, case with your own phone, plan on the table in the hideout, crew up for, buy the gear
    /// for, and then pull off loud, quiet or in disguise. This file is everything before the job: the tip, the pictures and
    /// the table. LifeScoreJob.cs is the job itself. The first one is Halcyon & Sons in Silver Bay.
    public partial class Life
    {
        const int Shots5 = 5;

        internal ScoreSave Score(int i) { while (Save.scores.Count <= i) Save.scores.Add(new ScoreSave()); return Save.scores[i]; }
        static int Bits(int n) { int c = 0; while (n != 0) { c += n & 1; n >>= 1; } return c; }
        bool HasShot(int n) => HasShot(sc, n); bool HasShot(int which, int n) => (Score(which).photos >> n & 1) != 0;
        string ScoreDir => Path.Combine(Application.persistentDataPath, "scores");
        string ShotFile(int which, int n) => Path.Combine(ScoreDir, which + "-" + n + ".jpg");

        float scoreSnoop, scoreHear, scoreTipAt = 40; int scoreDayWas = -1;

        void ScoreTick()
        {
            if (Town == null || Save.scores == null || OnContract) return;      // out there the button is the job's own
            if (!ScoreOn) jobButtonUp = false; LoveTick(); JewelTick(); BankRoomTick(); AceRoomTick(); VesperTick(); EvidenceTick(); GalaRoomTick(); CargoTick(); RailTick(); EuroTrainTick(); EuroTradeTick(Time.deltaTime); DateTick(Time.deltaTime); MidnightTick(Time.deltaTime); VaultRoomTick(); BreakRoomTick(); JobTick(); if (ScoreOn) { ShowScoreButton(null); return; }
            for (int i = 0; i < BigScores.Length; i++) TalkTick(i, Score(i));
            TableTick(); int tip = NextTip(); if (tip >= 0) HearScore(tip);
            CaseTick(); GearTick(SC);
        }

        // ---------- Hearing about it ----------

        void HearScore(int n)
        {
            if (!Save.created) return; float dt = Time.deltaTime; var p = BigScores[n];
            // Your own eyes: stand in there long enough and you see it yourself.
            if (!InCar && p.Snoop()) { if ((scoreSnoop += dt) > 14) { scoreSnoop = 0; Hud.Say(n == 0 ? "Thirteen cases. Thin glass. One guard." : "Somebody could do this. You could do this.", Hud.Gold, 4); Tell(n, null, null); return; } }
            if (Shooting) return;
            // The bartender hears everything.
            if (InClub || InLounge) { if ((scoreHear += dt) > 45) { scoreHear = 0; Tell(n, "The bartender", p.Tip); return; } }
            // A cop with bills to pay, once you're known for this kind of thing.
            if (Save.day == scoreDayWas || !(n > 0 || Save.dealOn && Save.dealSales > 20 || Save.nightWins > 1 || Save.arrests > 0) || Save.wanted > 0 || InFight || Hud.Busy) return;
            if ((scoreTipAt -= dt) > 0) return; scoreTipAt = 40; scoreDayWas = Save.day; if (UnityEngine.Random.value > (n > 0 ? 0.7f : 0.45f)) return; Tell(n, "Badge with no name", p.Tip);
        }

        void Tell(int n, string from, string text)
        {
            var p = BigScores[n]; Score(n).told = Save.day; if (!SC.planned) sc = n; if (from != null) Notify("score" + n, from, text, "Take me there", () => WayTo(p, p.Front(), p.Place), 8); Save.Write();
            StartCoroutine(Hint());
            IEnumerator Hint() { yield return new WaitForSeconds(from == null ? 4.5f : 9); Toast(p.CaseHint); }
        }

        // ---------- Casing the place ----------

        RectTransform scoreUi, scorePolaroid; Image scoreBtn, scoreRing; readonly Image[] scoreDots = new Image[Shots5]; string scoreArt; Action scorePress; bool scoreHeld, scoreBig; int snapsSeen; float seenSnap, snapBusy;

        void NeedScoreUi()
        {
            if (scoreUi != null) return; scoreUi = Ui.Rect("Score", Hud.Safe); Ui.Stretch(scoreUi);
            Round(scoreUi, "blank", HudDark, Color.white, 138, () => scorePress?.Invoke(), out scoreBtn); AtCorner(scoreBtn, 515, 214, 69); scoreBtn.gameObject.AddComponent<HoldButton>().Changed = on => scoreHeld = on;
            scoreRing = RingPart("Going", scoreBtn.transform, Hud.Gold, 146, 0.08f); scoreRing.fillAmount = 0;
            for (int i = 0; i < Shots5; i++) scoreDots[i] = RoundPart("Dot", scoreBtn.transform, Color.white, 13, new Vector2((i - 2) * 19, -86)); scoreBtn.gameObject.SetActive(false);
        }

        /// One round picture button beside the right thumb, for whatever there is to do.
        void ShowScoreButton(string art, Action press = null, float ring = 0, Color? tint = null, bool dots = false)
        {
            if (OnContract) jobButtonUp = false; if (scoreUi == null) { if (art == null) return; NeedScoreUi(); }
            if (jobButtonUp && art == null) return;
            bool on = art != null; if (scoreBtn.gameObject.activeSelf != on) scoreBtn.gameObject.SetActive(on); if (!on) { scoreHeld = false; return; }
            if (scoreArt != art) { scoreArt = art; Picture(scoreBtn, ActIcons.Art(art), 82); }
            // On a job it is the big button itself; while you case a place, or with a weapon out, it stays beside it.
            bool big = !dots && OnFeet && !gunOut && !fistsOn && !Out(takeImg) && !Out(pickLockImg) && !Out(prisonImg);
            if (big != scoreBig) { scoreBig = big; if (big) AtCorner(scoreBtn, 97, 150, 69, MainR / 69); else AtCorner(scoreBtn, 515, 214, 69); }
            scorePress = press; scoreRing.fillAmount = ring; scoreBtn.color = tint ?? HudDark; for (int i = 0; i < Shots5; i++) { scoreDots[i].enabled = dots; if (dots) scoreDots[i].color = HasShot(caseAt, i) ? Hud.Gold : new Color(1, 1, 1, 0.3f); }
        }

        /// The one in the middle of your view that you don't have yet, with nothing in the way.
        int ShotInView(int which)
        {
            if (InCar || !Hud.Walking || Hud.Busy || gunOut) return -1; var cam = Rig.Cam.transform; var eye = You.transform.position + Vector3.up * 1.6f; int best = -1; float off = 15; var p = BigScores[which];
            for (int n = 0; n < Shots5; n++)
            {
                if (HasShot(which, n) || !p.CanSee(n, eye)) continue; var (at, reach) = p.Spot(n); if ((at - eye).magnitude > reach) continue; float a = Vector3.Angle(cam.forward, at - cam.position); if (a >= off) continue; best = n; off = a;
            }
            return best;
        }

        int caseAt;
        void CaseTick()
        {
            int which = -1; if (!InCar) for (int i = 0; i < BigScores.Length; i++) { var q = Score(i); if (q.told >= 0 && q.bag == 0 && Bits(q.photos) < Shots5 && BigScores[i].Around()) { which = i; break; } }
            if (Score(0).told >= 0 && Score(0).banned == Save.day && !InCar && InJewel(You.transform.position) && jewelGuard?.Body != null && JewelOpen) { ThrowOut("I told you. Not today. Out."); return; }
            int n = which < 0 || Time.time < snapBusy ? -1 : ShotInView(which); if (n < 0) { ShowScoreButton(null); return; }
            caseAt = which; ShowScoreButton("camera-with-flash", () => StartCoroutine(SnapShot(which, n)), 0, null, true);
        }

        void ThrowOut(string line)
        {
            var g = jewelGuard.Body; NpcLine(g, line, 3); Score(0).banned = Save.day; g.transform.rotation = Quaternion.LookRotation(Flat(You.transform.position - g.transform.position) + Vector3.forward * 1e-4f);
            You.ResetAll(); You.Place(Town.JewelFront + Vector3.back * 0.6f, 180); Rig.Snap(); Sfx("ui_close_002", 0.5f);
        }

        IEnumerator SnapShot(int which, int n)
        {
            if (Time.time < snapBusy) yield break; snapBusy = Time.time + 1.6f; var s = Score(which); s.photos |= 1 << n; Sfx("ui_click_002", 0.9f); ShowScoreButton(null);
            yield return new WaitForEndOfFrame();
            const int w = 512, h = 384; var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default, PictureLooks); var cam = Rig.Cam; var was = cam.targetTexture; float fov = cam.fieldOfView; cam.targetTexture = rt; cam.fieldOfView = 46; cam.Render(); cam.targetTexture = was; cam.fieldOfView = fov;
            var keep = RenderTexture.active; RenderTexture.active = rt; var tex = new Texture2D(w, h, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply(); RenderTexture.active = keep; RenderTexture.ReleaseTemporary(rt);
            try { Directory.CreateDirectory(ScoreDir); File.WriteAllBytes(ShotFile(which, n), tex.EncodeToJPG(82)); } catch (Exception e) { Debug.LogWarning("score photo: " + e.Message); }
            StartCoroutine(Polaroid(tex, n, BigScores[which].Shots[n])); int have = Bits(s.photos);
            // People notice a phone held up at the same thing twice.
            var g = which == 0 ? jewelGuard?.Body : null; bool saw = g != null && n != 0 && n != 4 && Flat(g.transform.position - You.transform.position).magnitude < 7.5f && Vector3.Angle(g.transform.forward, Flat(You.transform.position - g.transform.position)) < 70;
            if (saw) { snapsSeen = Time.time - seenSnap > 90 ? 1 : snapsSeen + 1; seenSnap = Time.time; if (snapsSeen == 1) NpcLine(g, "No pictures in here, please.", 3); else if (snapsSeen >= 2) { yield return new WaitForSeconds(1.2f); snapsSeen = 0; if (jewelGuard?.Body != null && InJewel(You.transform.position)) ThrowOut("That's enough. Come back tomorrow without the phone."); } }
            if (have == 3) Notify("scoreplan", "You", "That's enough to start. Lay it out on the planning table in the hideout. Every picture you're missing is something that can surprise you.", null, null, 7);
            if (have == Shots5) Toast("You've got the whole place. Nothing in there will surprise you.");
            Save.Write();
        }

        /// The print slides up, tilts, and drops away.
        IEnumerator Polaroid(Texture2D tex, int n, string what)
        {
            NeedScoreUi(); if (scorePolaroid != null) Destroy(scorePolaroid.gameObject); var card = Ui.Panel("Print", scoreUi, Shapes.Hex("#F6F2E7")); card.raycastTarget = false; var rt = scorePolaroid = card.rectTransform; Ui.Place(rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(400, 372));
            var pic = new GameObject("Picture", typeof(RectTransform)).AddComponent<RawImage>(); pic.transform.SetParent(rt, false); pic.texture = tex; pic.raycastTarget = false; Ui.Place(pic.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -16), new Vector2(368, 276));
            var t = Ui.Label("What", rt, what, 30, Shapes.Hex("#2B2A2C"), true); t.raycastTarget = false; Ui.Place(t.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 16), new Vector2(370, 48));
            for (float a = 0; a < 1.9f && rt != null; a += Time.unscaledDeltaTime) { float up = Mathf.SmoothStep(0, 1, a / 0.35f), down = Mathf.SmoothStep(0, 1, (a - 1.5f) / 0.4f); rt.anchoredPosition = new Vector2(0, Mathf.Lerp(-520, 30, up) - down * 620); rt.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(-14, 4 - n * 2, up)); yield return null; }
            if (rt != null) Destroy(rt.gameObject); Destroy(tex);
        }

        // ---------- The table in the hideout ----------

        GameObject scoreModel; int modelFor = -1; readonly List<UnityEngine.Object> modelOwns = new List<UnityEngine.Object>(); bool tableOpen; RectTransform tableUi; readonly Image[] planChips = new Image[3]; readonly Text[] handName = new Text[2], handLine = new Text[2], handCut = new Text[2]; readonly Image[,] handPips = new Image[2, 5]; readonly Avatar[] handBody = new Avatar[2]; readonly int[] handShown = { -1, -1 }; Text planCost; Image planGo;

        void SetUpScores()
        {
            foreach (var a in new[] {
                new Act { Name = "Plan a score", Minutes = 0, App = true, Blocked = s => PlanBlocked(), OnDone = l => l.OpenTable() },
                new Act { Name = "Split the take", Minutes = 0, App = true, Blocked = s => WithBag() < 0 ? "Nothing in the bag" : null, OnDone = l => { l.sc = l.WithBag(); l.OpenSplit(); } } }) SecretRoom.PlanTable.Add(a);
        }

        int WithBag() { for (int i = 0; i < BigScores.Length; i++) if (Score(i).bag > 0) return i; return -1; }
        /// Why this one can't be planned yet.
        string NotYet(int i) { var s = Score(i); return s.told < 0 ? "Nothing to plan yet. Keep your ears open" : Bits(s.photos) < 3 ? "Case " + BigScores[i].Place + " first: " + Bits(s.photos) + " of 3 pictures" : Save.day - s.doneDay < 7 && s.times > 0 ? "They're still sweeping up. Give it a week" : null; }
        string PlanBlocked()
        {
            if (WithBag() >= 0) return "Split what you've got first"; string why = null; for (int i = 0; i < BigScores.Length; i++) { var n = NotYet(i); if (n == null) return null; if (why == null || Score(i).told >= 0) why = n; } return why;
        }

        void TableTick()
        {
            bool here = SecretRoom != null && Save.gunRoom && ShopIn == SecretRoom; var s = SC; int want = here && s.told >= 0 && Bits(s.photos) > 0 ? sc * 1000 + s.photos * 8 + (s.approach + 1) : -1;
            if (want != modelFor) { modelFor = want; ClearTable(); if (want >= 0) BuildTable(s); }
            if (tableOpen) { TableView(); if (!here) CloseTable(); }
        }

        void ClearTable() { if (scoreModel != null) Destroy(scoreModel); scoreModel = null; foreach (var o in modelOwns) if (o != null) Destroy(o); modelOwns.Clear(); TableMap(true); }
        /// The bunker's own glowing map lies under the model, and its pins and notes would stick up through it.
        void TableMap(bool on) { if (SecretRoom?.PlanTable == null) return; foreach (Transform t in SecretRoom.PlanTable.transform) if (t.name == "Map" || t.name == "Street" || t.name == "Highway" || t.name == "Pin" || t.name == "Notes") t.gameObject.SetActive(on); }

        const float Mini = 1 / 15.5f;
        /// Shop coordinates to the table top: the street side is the side you stand on.
        Vector3 OnTable(float x, float y, float z) => SecretRoom.PlanTable.transform.position + new Vector3((x - 13) * Mini, 0.985f + y * Mini, (z - 8.2f) * Mini);

        /// The place in cardboard, your pictures round the edge, red string from each to what it shows, and the way in and out in light.
        void BuildTable(ScoreSave s)
        {
            scoreModel = new GameObject("The score"); scoreModel.transform.SetParent(SecretRoom.transform, true); var root = scoreModel.transform; root.SetPositionAndRotation(Vector3.zero, Quaternion.identity); root.localScale = Vector3.one; TableMap(false); Plan.Model(s, root);
        }

        /// Halcyon & Sons at 1:15.
        void JewelModel(ScoreSave s, Transform root)
        {
            var k = new Kit { Chart = true }; Material C(string h, float g = 0.1f) => Shapes.Mat(Shapes.Hex(h), g); var card = C("#D9C7A2"); var cut = C("#BFA97F"); var street = C("#5A5E66"); var pave = C("#A7A39A"); var glass = C("#9FD3E0", 0.6f); var gold = C("#E2BE68", 0.6f); var red = C("#C8322B", 0.2f);
            void B(Material m, float x0, float x1, float y0, float y1, float z0, float z1) { var a = OnTable(x0, y0, z0); var b = OnTable(x1, y1, z1); k.Box(m, (a + b) / 2, b - a, 0, 0.5f, true, true); }
            B(C("#E9E2D0"), -6.6f, 32.6f, -0.1f, 0, -3, 19.5f); B(street, -6.6f, 32.6f, 0, 0.04f, -3, -1.8f); B(pave, -6.6f, 32.6f, 0, 0.08f, -1.8f, 0); B(street, 0, 30.4f, 0, 0.04f, 16.5f, 19.5f); B(street, 22, 30.4f, 0, 0.04f, 0, 16.5f);
            float dl = Town.JewelDoorX - 1.05f, dr = Town.JewelDoorX + 1.05f, bl = Town.JewelBackX - 0.6f, br = Town.JewelBackX + 0.6f, ol = Town.JewelOfficeX - 0.55f, or = Town.JewelOfficeX + 0.55f, S = Town.JewelShop, D = Town.JewelD; const float H = 1.9f, T = 0.3f;
            B(card, 0, dl, 0, H, 0, T); B(card, dr, 22, 0, H, 0, T); B(card, 0, T, 0, H, T, D); B(card, 22 - T, 22, 0, H, T, D); B(card, T, bl, 0, H, D - T, D); B(card, br, 22 - T, 0, H, D - T, D); B(card, T, ol, 0, H, S, S + 0.2f); B(card, or, 22 - T, 0, H, S, S + 0.2f); foreach (var (a, b) in new[] { (1.3f, 4.5f), (5.5f, 8.7f), (13.3f, 16.5f), (17.5f, 20.7f) }) B(glass, a, b, 0.6f, 1.6f, -0.06f, 0.02f);
            foreach (var (x, z, yaw, _) in Town.JewelCases) { bool side = yaw != 0; B(cut, x - (side ? 0.32f : 0.95f), x + (side ? 0.32f : 0.95f), 0, 0.9f, z - (side ? 0.95f : 0.32f), z + (side ? 0.95f : 0.32f)); B(glass, x - (side ? 0.28f : 0.9f), x + (side ? 0.28f : 0.9f), 0.9f, 1.15f, z - (side ? 0.9f : 0.28f), z + (side ? 0.9f : 0.28f)); }
            k.Cyl(cut, OnTable(11, 0, 5), 0.42f * Mini, 1.0f * Mini, 16); k.Dome(gold, OnTable(11, 1.0f, 5), 0.5f * Mini, 0.7f * Mini, 12, 4); B(cut, 10.9f, 13.5f, 0, 0.8f, 15, 15.9f); B(C("#E5484D", 0.4f), 13.7f, 14.3f, 1.0f, 1.7f, S + 0.2f, S + 0.4f);
            // The guard: a chess piece. The crew: two more. The car: a toy.
            void Pawn(float x, float z, string hex) { var m = C(hex, 0.5f); k.Cyl(m, OnTable(x, 0.05f, z), 0.024f, 0.012f, 16); k.Tube(m, OnTable(x, 0.2f, z), OnTable(x, 1.1f, z), 0.016f, 14, true, 0.009f); k.Dome(m, OnTable(x, 1.0f, z), 0.016f, 0.03f, 12, 5); }
            Pawn(13.1f, 1.5f, "#22262E"); Pawn(25.6f, 15.2f, "#B23A34"); Pawn(24.4f, 14.0f, "#B23A34"); B(C("#1C1E24", 0.6f), 26.2f, 28.4f, 0.15f, 0.95f, 14.8f, 19.4f); B(glass, 26.35f, 28.25f, 0.95f, 1.5f, 15.6f, 18.4f);
            // The way in and the way out.
            if (s.approach >= 0)
            {
                var glow = Shapes.Glow(Shapes.Hex(s.approach == 0 ? "#FF5A4A" : s.approach == 1 ? "#5AB8FF" : "#FFC94A")); var glowKit = new Kit(); var way = s.approach == 1 ? new[] { (26.8f, 18f), (19f, 18f), (19f, 14f), (14.6f, 13.4f), (14.6f, 7.95f), (4.6f, 7.95f) } : new[] { (26.8f, 15f), (25f, -1f), (11f, -1f), (11f, 2.6f), (4.6f, 3.4f), (4.6f, 7.95f), (14.6f, 7.95f), (14.6f, 13.4f), (19f, 14f), (19f, 18f), (26f, 18f) };
                for (int i = 0; i + 1 < way.Length; i++) { glowKit.Tube(glow, OnTable(way[i].Item1, 0.25f, way[i].Item2), OnTable(way[i + 1].Item1, 0.25f, way[i + 1].Item2), 0.006f, 6); glowKit.Dome(glow, OnTable(way[i + 1].Item1, 0.2f, way[i + 1].Item2), 0.011f, 0.014f, 8, 3); }
                ModelOwns(glowKit.Build(root, "The way", false));
            }
            ModelOwns(k.Build(root, "Model"));
            PinShots(root, new[] { (11f, 1.2f, 0f), (13.1f, 1.7f, 1.5f), (11f, 1.7f, 5f), (14f, 1.6f, S + 0.4f), (19f, 1.2f, D) });
        }

        void ModelOwns(GameObject g) { foreach (var f in g.GetComponentsInChildren<MeshFilter>()) modelOwns.Add(f.sharedMesh); }

        /// Your own pictures, taped down along the edge, with string to what they show.
        void PinShots(Transform root, (float, float, float)[] to)
        {
            var k = new Kit { Chart = true }; var red = Shapes.Mat(Shapes.Hex("#C8322B"), 0.2f); var white = Shapes.Mat(Shapes.Hex("#F6F2E7"), 0.1f); var spots = new[] { (-4.4f, 0.2f, 8f), (-4.4f, 5.9f, -6f), (-4.4f, 11.6f, 5f), (-4.4f, 17.1f, -9f), (2.6f, 18.4f, 4f) };
            for (int i = 0; i < Shots5; i++)
            {
                if (!HasShot(i)) continue; var (x, z, lean) = spots[i]; var c = OnTable(x, 0.06f + i * 0.02f, z); var q = Quaternion.Euler(0, lean, 0); k.Box(white, c, new Vector3(0.25f, 0.003f, 0.225f), lean, 0.5f, true, true);
                var tex = ShotPicture(i); if (tex != null) { var m = new Material(PocketPet.Surf.Get("plaster", "#FFFFFF") ?? Shapes.Mat(Color.white, 0.3f)); m.SetTexture("_BaseMap", tex); m.SetTexture("_BumpMap", null); m.DisableKeyword("_NORMALMAP"); m.color = Color.white; m.SetTextureScale("_BaseMap", Vector2.one); modelOwns.Add(m); modelOwns.Add(tex); var pk = new Kit(); Vector3 P(float a, float b) => c + q * new Vector3(a, 0.0025f, b + 0.012f); pk.Quad(m, P(-0.112f, -0.084f), P(-0.112f, 0.084f), P(0.112f, 0.084f), P(0.112f, -0.084f), new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0)); ModelOwns(pk.Build(root, "Photo " + i, false)); }
                var pin = c + q * new Vector3(0, 0.004f, 0.1f); var end = OnTable(to[i].Item1, to[i].Item2, to[i].Item3); k.Dome(red, pin, 0.009f, 0.012f, 10, 4); k.Dome(red, end, 0.008f, 0.011f, 10, 4); k.Tube(red, pin + Vector3.up * 0.008f, end + Vector3.up * 0.006f, 0.0018f, 5, false);
            }
            ModelOwns(k.Build(root, "Pins"));
        }

        Texture2D ShotPicture(int n) { try { if (!File.Exists(ShotFile(sc, n))) return null; var t = new Texture2D(2, 2, TextureFormat.RGB24, true); t.LoadImage(File.ReadAllBytes(ShotFile(sc, n)), true); return t; } catch (Exception) { return null; } }

        ScoreHand.Job PartnerFor(int approach) => Plan.With[approach];

        void OpenTable()
        {
            if (tableOpen) return; if (NotYet(sc) != null) foreach (int i in KnownScores()) if (NotYet(i) == null) { sc = i; break; }
            tableOpen = true; var s = SC; if (s.approach < 0) s.approach = 0; if (s.driver < 0 || s.driver == InsideNow) s.driver = FreeHands(ScoreHand.Job.Driver)[0]; if (s.partner < 0 || s.partner == InsideNow || ScoreHand.All[s.partner].Does != PartnerFor(s.approach)) s.partner = FreeHands(PartnerFor(s.approach))[0];
            You.ResetAll(); You.gameObject.SetActive(false); Hud.CloseMenu(); Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null; Rig.Cam.fieldOfView = 50; tableUi = Ui.Rect("Plan", Hud.Root); Ui.Stretch(tableUi); Hud.Safe.gameObject.SetActive(false); var bottom = new Vector2(0.5f, 0); var mid = new Vector2(0.5f, 0.5f);
            string[] art = Plan.WayArt, name = Plan.WayName; if (KnownScores().FindAll(i => NotYet(i) == null).Count > 1) { Round(tableUi, "map", Hud.Glass, Color.white, 96, NextModel, out var other); Ui.Place(other.rectTransform, new Vector2(0, 1), mid, new Vector2(120, -90), Vector2.one * 96); }
            Lit(tableUi, Plan.Place.ToUpperInvariant(), 44, Color.white, new Vector2(0.5f, 1), new Vector2(0, -70), new Vector2(900, 60));
            for (int i = 0; i < 3; i++) { int n = i; Round(tableUi, "blank", Hud.Glass, Color.white, 128, () => PickWay(n), out planChips[i]); Ui.Place(planChips[i].rectTransform, bottom, mid, new Vector2((i - 1) * 176, 126), Vector2.one * 128); Picture(planChips[i], ActIcons.Art(art[i]), 78); var way = Lit(tableUi, name[i], 26, Color.white, bottom, new Vector2((i - 1) * 176, 14), new Vector2(164, 36)); way.resizeTextForBestFit = true; way.resizeTextMinSize = 14; way.resizeTextMaxSize = 26; way.horizontalOverflow = HorizontalWrapMode.Wrap; }
            for (int e = 0; e < 2; e++)
            {
                int side = e; var edge = new Vector2(e, 0); float x = e == 0 ? 1 : -1;
                handName[e] = Lit(tableUi, "", 46, Color.white, edge, new Vector2(x * 300, 236), new Vector2(480, 60)); handLine[e] = Lit(tableUi, "", 23, Hud.Coral, edge, new Vector2(x * 300, 150), new Vector2(460, 34)); handCut[e] = Lit(tableUi, "", 34, Hud.Gold, edge, new Vector2(e == 0 ? 392 : -218, 188), new Vector2(120, 46)); foreach (var t in new[] { handName[e], handLine[e], handCut[e] }) t.rectTransform.pivot = mid;
                for (int p = 0; p < 5; p++) { var dot = RoundPart("Skill", tableUi, Color.white, 24, Vector2.zero); Ui.Place(dot.rectTransform, edge, mid, new Vector2(x * 300 + (p - 2.6f) * 32 - 34, 188), Vector2.one * 24); handPips[e, p] = dot; }
                foreach (int d in new[] { -1, 1 }) { Round(tableUi, d < 0 ? "back" : "play1", Hud.Glass, Color.white, 88, () => FlipHand(side, d), out var b); Ui.Place(b.rectTransform, edge, mid, new Vector2(x * 300 + d * 226, 226), Vector2.one * 88); }
            }
            Round(tableUi, "check", Hud.Mint, Hud.Ink, 150, PlanDone, out planGo); Ui.Place(planGo.rectTransform, new Vector2(1, 1), mid, new Vector2(-130, -240), Vector2.one * 150); planCost = Lit(tableUi, "", 28, Hud.Gold, new Vector2(1, 1), new Vector2(-130, -346), new Vector2(240, 40)); planCost.rectTransform.pivot = mid;
            Round(tableUi, "close", Hud.Glass, Color.white, 88, CloseTable, out var close); Ui.Place(close.rectTransform, new Vector2(1, 1), mid, new Vector2(-130, -90), Vector2.one * 88); ShowPlan(); Sfx("ui_open_002", 0.5f);
        }

        void NextModel() { var l = KnownScores().FindAll(i => NotYet(i) == null); int at = l.IndexOf(sc); CloseTable(); sc = l[(at + 1) % l.Count]; OpenTable(); }
        void PickWay(int n) { var s = SC; s.approach = n; s.partner = FreeHands(PartnerFor(n))[0]; Sfx("ui_click_002", 0.5f); ShowPlan(); }
        void FlipHand(int side, int by) { var s = SC; int now = side == 0 ? s.driver : s.partner; var l = FreeHands(ScoreHand.All[now].Does); int i = Array.IndexOf(l, now); now = l[(i + by + l.Length) % l.Length]; if (side == 0) s.driver = now; else s.partner = now; Sfx("ui_click_002", 0.5f); ShowPlan(); }

        void ShowPlan()
        {
            var s = SC; for (int i = 0; i < 3; i++) { bool on = i == s.approach; planChips[i].color = on ? Hud.Gold : Hud.Glass; planChips[i].rectTransform.localScale = Vector3.one * (on ? 1.12f : 0.94f); }
            for (int e = 0; e < 2; e++)
            {
                int who = e == 0 ? s.driver : s.partner; var h = ScoreHand.All[who]; handName[e].text = h.Name.ToUpperInvariant(); handLine[e].text = h.Weak; handCut[e].text = Mathf.RoundToInt(CutOf(who) * 100) + "%"; for (int p = 0; p < 5; p++) handPips[e, p].color = p < Mathf.RoundToInt(h.Skill * 5) ? Hud.Mint : new Color(1, 1, 1, 0.22f);
                if (handShown[e] == who && handBody[e] != null) continue; handShown[e] = who; if (handBody[e] != null) Destroy(handBody[e].gameObject);
                var a = handBody[e] = SpawnHand(h, SecretRoom.transform); var at = SecretRoom.PlanTable.transform.position + new Vector3(e == 0 ? -0.95f : 0.95f, 0, 1.55f); at.y = SecretRoom.PlanTable.Stand.y; a.transform.SetPositionAndRotation(at, Quaternion.Euler(0, e == 0 ? 168 : 192, 0)); HandsOf(a).Set(e == 0 ? PocketPet.Gesture.Kind.Arms : PocketPet.Gesture.Kind.Point, OnTable(11, 1, 5)); if (tableUi != null && scoreSaid != who) { scoreSaid = who; Voice.Of(a, h.Says, a.transform.position, true); Hud.Say(h.Name + ": " + h.Says, Hud.Gold, 3); }
            }
            planCost.text = "GEAR  $" + Plan.Gear[s.approach].ToString("N0");
        }
        int scoreSaid = -1;

        static Avatar SpawnHand(ScoreHand h, Transform parent) { var a = Avatar.Spawn(parent, h.Body, h.Skin, h.Hair, h.Top, h.Bottom, h.Name); a.Play("idle", false, true); return a; }

        void TableView() { var c = SecretRoom.PlanTable.transform.position + Vector3.up * 1.0f; float sway = Mathf.Sin(Time.unscaledTime * 0.35f) * 0.12f; Rig.Cam.nearClipPlane = 0.05f; var eye = c + new Vector3(sway, 1.42f, -1.9f); Rig.Cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(c + new Vector3(0, 0.12f, 0.42f) - eye)); }

        void CloseTable()
        {
            if (!tableOpen) return; tableOpen = false; if (tableUi != null) Destroy(tableUi.gameObject); tableUi = null; for (int e = 0; e < 2; e++) { if (handBody[e] != null) Destroy(handBody[e].gameObject); handBody[e] = null; handShown[e] = -1; } Hud.Safe.gameObject.SetActive(true); You.gameObject.SetActive(true); Rig.Cam.nearClipPlane = 0.1f; Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.EnterRoom(50); Rig.Snap(); Save.Write();
        }

        void PlanDone()
        {
            var s = SC; for (int i = 0; i < BigScores.Length; i++) { Score(i).planned = false; Score(i).gear = false; } s.planned = true; CloseTable(); Sfx("ui_confirmation_002", 0.6f);
            Notify("scoregear", "Sully", "Heard you need " + Plan.GearWhat[s.approach] + ". $" + Plan.Gear[s.approach].ToString("N0") + ". Behind Gold Coast Pawn in Silver Bay, any hour. Bring cash.", "Take me there", () => SetWaypoint(GearSpot, "Sully"), 8);
        }

        // ---------- The gear ----------

        Avatar sully; GameObject sullyBag; Vector3? gearSpot;
        /// A clear patch of sidewalk by the pawn shop's door.
        Vector3 GearSpot
        {
            get
            {
                if (gearSpot != null) return gearSpot.Value; var site = Town.Site("pawn"); var side = Quaternion.Euler(0, site.Face, 0) * Vector3.right; foreach (float d in new[] { 4f, -4f, 5.5f, -5.5f, 3f, -3f }) { var p = site.Stand + side * d; if (Town.Walkable(p) && !Town.OnRoad(p)) { gearSpot = p; return p; } }
                gearSpot = site.Stand; return site.Stand;
            }
        }

        void GearTick(ScoreSave s)
        {
            bool want = s.planned && !s.gear && Abroad.Here == null && !Inside && Flat(GearSpot - MePos).magnitude < 70;
            if (!want) { if (sully != null) { Destroy(sully.gameObject); Destroy(sullyBag); sully = null; } if (s.planned && s.gear) JobReady(s); return; }
            if (sully != null) return; var at = GearSpot; float yaw = Quaternion.LookRotation(Flat(at - Town.Site("pawn").Door) + Vector3.forward * 1e-4f).eulerAngles.y; sully = Avatar.Spawn(Town.transform, "Casual_Male", 1, 5, 1, 2, "Sully"); sully.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); sully.Play("idle", false, true); HandsOf(sully).Set(PocketPet.Gesture.Kind.Arms);
            var k = new Kit { Chart = true }; var canvas = Shapes.Mat(Shapes.Hex("#2E3A2C"), 0.08f); var strap = Shapes.Mat(Shapes.Hex("#15171A"), 0.2f); k.Tube(canvas, new Vector3(-0.32f, 0.17f, 0), new Vector3(0.32f, 0.17f, 0), 0.165f, 18); k.Box(strap, new Vector3(0, 0.335f, 0), new Vector3(0.58f, 0.01f, 0.03f)); foreach (int e in new[] { -1, 1 }) { k.Tube(strap, new Vector3(e * 0.16f, 0.17f, -0.17f), new Vector3(e * 0.16f, 0.17f, 0.17f), 0.172f, 18, false); k.Tube(strap, new Vector3(e * 0.1f, 0.33f, 0.05f), new Vector3(0, 0.43f, 0.03f), 0.012f, 6); } sullyBag = k.Build(Town.transform, "Gear bag"); sullyBag.transform.SetPositionAndRotation(at + Quaternion.Euler(0, yaw, 0) * new Vector3(0.75f, 0.02f, 0.1f), Quaternion.Euler(0, yaw + 25, 0));
            int cost = Plan.Gear[s.approach]; MeetThing(sully, "Sully", new Act { Name = "Buy the gear · $" + cost.ToString("N0"), Minutes = 1, Anim = "pickup", Loop = false, Line = "That everything?", Blocked = sv => CanBuy(sv, cost) ? null : "You need $" + cost.ToString("N0"), OnDone = l => l.TakeGear(cost) });
        }

        void TakeGear(int cost)
        {
            var s = SC; if (s.gear || !CanBuy(Save, cost)) return; Spend(cost, "Gear"); s.gear = true; NpcLine(sully, "You were never here. I was never here.", 3); if (sullyBag != null) Destroy(sullyBag); Sfx("impactSoft_medium_000", 0.6f);
            var d = ScoreHand.All[s.driver]; var p = Plan; Notify("scorego", d.Name, (p.Land != Save.abroad ? "I'll be in " + CityOf(p.Land) + " before you are. " : "") + "I'm parked by " + p.Place + " " + p.When[s.approach] + ". Come find me when you want to do it.", "Take me there", () => WayTo(p, p.Wait(), d.Name), 8); Save.Write();
        }
    }
}

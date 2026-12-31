using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// The map table in the hall at Post Nine: all of Karsa as a model in a tray, with a flag for everything that matters. Green is
    /// ours, red is theirs, gold is work. You lean over it, tap a flag, and say how you want to do it: by day or in the dark,
    /// with the four of them or alone.
    public partial class Life
    {
        internal const float TableTop = 0.83f; Transform tableSet;
        internal Vector3 TableAt => TourPlace("table").at + Vector3.up * TableTop;
        /// A place in the city on the model, in the world.
        internal Vector3 OnTable(Vector2 city) => TableAt + new Vector3((city.x - 180) / 150, 0.02f, (city.y - 180) / 150);
        internal Vector2 CityCenter(int k) { var c = CityPlace(k).R.center; var o = CT(0, 0); return new Vector2(c.x - o.x, c.y - o.z); }

        /// Which model is in the tray: the city, or (month two) the mountains.
        internal int TableZone; internal bool TablePass => TableZone == 1;
        void SetTable()
        {
            if (tableSet != null) Destroy(tableSet.gameObject); tableSet = new GameObject("The model").transform; tableSet.SetParent(tourLoose, false); var m = WarProps.Put(new[] { "citymodel", "passmodel", "portmodel" }[TableZone], tableSet); m.position = TableAt;
            if (TableZone == 0) for (int k = 0; k < CityPlaces.Length; k++) Pin(CityHeld(k) ? "flagheld" : "flagours", CityCenter(k), 0.8f); for (int k = 0; k < TourJobs.Length; k++) if (TourOpen(k) && !TourDid(k) && TourJobs[k].Zone == TableZone) Pin("flagjob", TourJobs[k].Flag, 1.25f);
        }
        void Pin(string flag, Vector2 at, float size) { var t = WarProps.Put(flag, tableSet); t.position = OnTable(at); t.localScale = Vector3.one * size; t.rotation = Quaternion.Euler(0, 20, 0); }

        void OpenWarTable() { if (Table != null || !AtBase) return; TableZone = TableFirst; SetTable(); var root = Hud.OpenOverlay("War map"); Table = root.gameObject.AddComponent<WarTable>(); Table.Open(this); }

        internal void TableCamera(bool on)
        {
            if (on) { armyScript = true; You.ResetAll(); ShowPlayer(false); Rig.Mode = CameraRig.View.Scope; }
            else if (AtBase && !lakeRide) { armyScript = false; ShowPlayer(true); float yaw = Quaternion.LookRotation(Flat(TableAt - You.transform.position) + Vector3.forward * 1e-3f).eulerAngles.y; DeployCamera(yaw); Rig.ShoulderFrom(yaw); }
            else { armyScript = false; ShowPlayer(true); }
        }
        /// The other model, in the same tray.
        internal void TurnTable() { TableZone = TableNext; SetTable(); }
        internal int TableNext => (TableZone + 1) % MonthNow;
        /// Where the work is.
        int TableFirst { get { for (int k = TourJobs.Length - 1; k >= 0; k--) if (TourOpen(k) && !TourDid(k)) return TourJobs[k].Zone; return MonthNow - 1; } }
        /// Out of the gate with one place in mind.
        internal void WalkOutTo(int k) { cityWant = k; var g = TourPlace("gate"); You.Place(CityStand(new Vector2(g.at.x, g.at.z), 3), 0); DeployCamera(0); Rig.ShoulderFrom(0); Radio("Dalton", CityPlaces[k].name + ". On foot. Out of the gate and we're right behind you.", 3.4f); }
    }

    public class WarTable : MonoBehaviour
    {
        class Spot { public Vector3 At; public RectTransform T; public Image Ring; public int Job = -1, Place = -1; }
        Life life; RectTransform root, card; readonly List<Spot> spots = new List<Spot>(); Spot open; bool night, solo; Vector3 eye; Quaternion look; float came; Vector3 from; Quaternion fromLook;
        static readonly Color Dark = new Color(0.07f, 0.085f, 0.14f, 0.92f);
        /// For the test: what can be tapped, and tapping it.
        public int Jobs => spots.FindAll(s => s.Job >= 0).Count; public int Places => spots.FindAll(s => s.Place >= 0).Count; public bool CardUp => open != null;
        public void TapJob(int k) { var s = spots.Find(q => q.Job == k); if (s != null) Pick(s); } public void TapPlace(int k) { var s = spots.Find(q => q.Place == k); if (s != null) Pick(s); } public void Go() => Start_();

        public void Open(Life l)
        {
            life = l; root = (RectTransform)transform; var cam = life.Rig.Cam.transform; from = cam.position; fromLook = cam.rotation; life.TableCamera(true); came = 0;
            // Leaning over the south side, a little to the right, so the card has room beside the tray.
            var mid = life.TableAt + new Vector3(0.62f, 0, 0.02f); eye = mid + new Vector3(0, 1.62f, -1.36f); look = Quaternion.LookRotation(mid - eye);
            var safe = Hud.SafeArea(root); Hud.RoundButton(safe, "close", new Color(0, 0, 0, 0.45f), Color.white, 84, () => life.Hud.CloseModal(), out var close); close.type = Image.Type.Simple; Ui.Place(close.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -18), new Vector2(84, 84));
            var day = Ui.Label("Day", safe, (life.MonthNow == 3 ? "Month three, day " : life.MonthNow == 2 ? "Month two, day " : "Day ") + Mathf.Min(life.TourToday, 30) + " of 30", 34, Color.white, true, TextAnchor.UpperLeft); Ui.Shadow(day, 0.6f, 2); Ui.Place(day.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(128, -36), new Vector2(700, 48));
            card = Ui.Rect("Card", safe); Ui.Place(card, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-28, 0), new Vector2(430, 640)); Flags();
            if (life.Save.tourTwo > 0) { var turn = Ui.Panel("Turn", safe, Dark, true); turn.type = Image.Type.Simple; Ui.Place(turn.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(250, 72), Vector2.one * 112); turn.gameObject.AddComponent<Button>().onClick.AddListener(Turn); turnArt = turn.rectTransform; TurnArt(); }
        }
        RectTransform turnArt;
        /// The city out of the tray and the mountains in, and back.
        public void Turn() { Life.Sfx("ui_click_002", 0.5f); foreach (var s in spots) Destroy(s.T.gameObject); spots.Clear(); open = null; Card(); life.TurnTable(); Flags(); card.SetAsLastSibling(); TurnArt(); }
        void TurnArt() { foreach (Transform t in turnArt) Destroy(t.gameObject); Hud.Art(turnArt, ActIcons.Art(new[] { "cityscape", "snow-capped-mountain", "anchor" }[life.TableNext]), Vector2.zero, 66); var l = Ui.Label("Word", turnArt, new[] { "Karsa", "The Narrows", "Port Selka" }[life.TableNext], 24, Color.white, true, TextAnchor.UpperCenter); l.raycastTarget = false; Ui.Shadow(l, 0.7f, 2); Ui.Place(l.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 1), new Vector2(0, -4), new Vector2(240, 32)); }

        void Flags()
        {
            for (int k = 0; k < Life.TourJobs.Length; k++) if (life.TourOpen(k) && Life.TourJobs[k].Zone == life.TableZone) Add(life.OnTable(Life.TourJobs[k].Flag), Life.TourJobs[k].Icon, Life.TourJobs[k].Name, !life.TourDid(k), new Spot { Job = k });
            if (life.TableZone == 0) for (int k = 0; k < life.CityPlaceCount; k++) { var c = life.CityCenter(k); bool taken = false; for (int j = 0; j < Life.TourJobs.Length; j++) if (life.TourOpen(j) && Life.TourJobs[j].Zone == 0 && (Life.TourJobs[j].Flag - c).magnitude < 24) taken = true; if (!taken) Add(life.OnTable(c), life.CityIsHeld(k) ? "triangular-flag" : "check-mark-button", life.CityPlaceName(k), false, new Spot { Place = k }); }
            foreach (var s in spots) if (s.Job >= 0) s.T.SetAsLastSibling();       // a job's name over the flags, not under them
            Rings();
        }

        void Add(Vector3 at, string icon, string name, bool gold, Spot s)
        {
            s.At = at; float size = gold ? 92 : 62; var disc = Ui.Panel("Flag " + name, root, Dark, true); disc.type = Image.Type.Simple; s.T = disc.rectTransform; Ui.Place(s.T, Vector2.one / 2, Vector2.one / 2, Vector2.zero, Vector2.one * size); disc.gameObject.AddComponent<Button>().onClick.AddListener(() => Pick(s));
            s.Ring = Ui.Rect("Ring", s.T).gameObject.AddComponent<Image>(); s.Ring.sprite = Icons.Ring(0.07f); s.Ring.raycastTarget = false; Ui.Place(s.Ring.rectTransform, Vector2.one / 2, Vector2.one / 2, Vector2.zero, Vector2.one * (size + 6)); Hud.Art(s.T, ActIcons.Art(icon), Vector2.zero, size * 0.6f);
            if (gold) { var l = Ui.Label("Name", s.T, name, 22, Color.white, true, TextAnchor.UpperCenter); l.raycastTarget = false; Ui.Shadow(l, 0.7f, 2); Ui.Place(l.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 1), new Vector2(0, -2), new Vector2(240, 30)); }
            spots.Add(s);
        }

        void Rings() { foreach (var s in spots) s.Ring.color = s == open ? Color.white : s.Job >= 0 ? life.TourDid(s.Job) ? Hud.Muted : Hud.Gold : life.CityIsHeld(s.Place) ? Hud.Coral : Hud.Mint; }
        void Pick(Spot s) { Life.Sfx("ui_click_002", 0.5f); open = s; solo = s.Job >= 0 && Life.TourJobs[s.Job].Only; night = s.Job >= 0 && Life.TourJobs[s.Job].Light == 1; Card(); Rings(); }

        void Card()
        {
            foreach (Transform t in card) Destroy(t.gameObject); if (open == null) return; bool job = open.Job >= 0; var j = job ? Life.TourJobs[open.Job] : null; var back = Ui.Panel("Back", card, new Color(Dark.r, Dark.g, Dark.b, 1), false, 1.2f); Ui.Stretch(back.rectTransform);
            Text L(string n, string text, int size, Color c, float y, float tall, bool bold = true) { var l = Ui.Label(n, card, text, size, c, bold, TextAnchor.UpperLeft); l.raycastTarget = false; Ui.Place(l.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, y), new Vector2(370, tall)); return l; }
            Hud.Art(card, ActIcons.Art(job ? j.Icon : life.CityIsHeld(open.Place) ? "triangular-flag" : "check-mark-button"), new Vector2(150, 262), 72); L("Name", job ? j.Name : life.CityPlaceName(open.Place), 38, Color.white, -28, 52);
            bool held = !job && life.CityIsHeld(open.Place); L("Says", job ? "\"" + j.Says + "\"" : held ? "\"" + life.CityPlaceSays(open.Place) + "\"" : "Ours. There's a kettle on.", 23, Hud.Gold, -92, 110); L("Brief", job ? j.Brief : held ? "Walk out of the gate and take it back, any way you like" : "Nothing to do there tonight", 21, new Color(1, 1, 1, 0.8f), -206, 118, false);
            if (job)
            {
                // Two choices, as pictures: the sky and the company.
                Choice(new Vector2(-100, 6), night ? "crescent-moon" : "sun", night ? "At night" : "By day", j.Light < 0, () => { night = !night; Card(); }); Choice(new Vector2(100, 6), solo ? "man-standing" : "busts-in-silhouette", solo ? j.Only ? "Two of you" : "Alone" : "With the four", j.Solo, () => { solo = !solo; Card(); });
                L("Pay", "$" + life.PayFor(open.Job, night, solo).ToString("N0"), 40, Hud.Mint, -468, 50); var days = Ui.Label("Days", card, j.Days + " days", 24, Hud.Muted, true, TextAnchor.UpperRight); Ui.Place(days.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-30, -478), new Vector2(160, 34));
            }
            else if (held) L("Pay", "$" + Life.HeldPay.ToString("N0"), 40, Hud.Mint, -468, 50); if (!job && !held) return;
            var go = Ui.Panel("Go", card, Hud.Mint, false, 1.4f); Ui.Place(go.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 26), new Vector2(370, 88)); var g = Ui.Label("Word", go.transform, "Go", 36, Hud.Ink, true); g.raycastTarget = false; Ui.Stretch(g.rectTransform); go.gameObject.AddComponent<Button>().onClick.AddListener(Start_);
        }

        void Choice(Vector2 at, string icon, string word, bool can, System.Action press)
        {
            var d = Ui.Panel("Choice", card, new Color(1, 1, 1, can ? 0.14f : 0.05f), true); d.type = Image.Type.Simple; Ui.Place(d.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), at + new Vector2(0, -52), Vector2.one * 96); var a = Hud.Art(d.transform, ActIcons.Art(icon), Vector2.zero, 60); if (can) d.gameObject.AddComponent<Button>().onClick.AddListener(() => { Life.Sfx("ui_click_002", 0.5f); press(); });
            var l = Ui.Label("Word", d.transform, word, 20, can ? Color.white : Hud.Muted, true, TextAnchor.UpperCenter); l.raycastTarget = false; Ui.Place(l.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 1), new Vector2(0, -2), new Vector2(190, 28));
        }

        void Start_()
        {
            if (open == null) return; var s = open; bool n = night, a = solo; Life.Sfx("ui_confirmation_002", 0.6f); life.Hud.CloseModal(); if (s.Job >= 0) life.GoOnTour(s.Job, n, a); else life.WalkOutTo(s.Place);
        }

        void LateUpdate()
        {
            if (life == null) return; came = Mathf.Min(1, came + Time.unscaledDeltaTime / 0.55f); float k = Mathf.SmoothStep(0, 1, came); var cam = life.Rig.Cam; cam.transform.SetPositionAndRotation(Vector3.Lerp(from, eye, k), Quaternion.Slerp(fromLook, look, k)); cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, 60, k); var size = root.rect.size;
            foreach (var s in spots) { var v = cam.WorldToViewportPoint(s.At + Vector3.up * (s.Job >= 0 ? 0.16f : 0.1f)); s.T.anchoredPosition = new Vector2((v.x - 0.5f) * size.x, (v.y - 0.5f) * size.y); if (s.T.gameObject.activeSelf) s.T.anchoredPosition = new Vector2(Mathf.Clamp(s.T.anchoredPosition.x, -size.x / 2 + 70, size.x / 2 - 70), Mathf.Clamp(s.T.anchoredPosition.y, -size.y / 2 + 84, size.y / 2 - 60)); }
        }

        void OnDestroy() { if (life == null) return; if (life.Table == this) life.Table = null; life.TableCamera(false); }
    }
}

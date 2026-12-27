using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    public partial class Town
    {
        /// Looks for a spot against the buildings, `deep` meters clear of the walking line and `wide` along it, as near to
        /// `want` as there is, away from doors, benches and the spots already taken. A few places a frame; `found` gets the
        /// spot and the way to the street.
        public System.Collections.IEnumerator StreetSpot(Vector3 want, float deep, float wide, List<Vector3> taken, System.Action<Vector3, Vector3> found, float apart = 17, bool window = false)
        {
            var edges = new List<int>(); Net.Near(want, 200, edges); var tries = new List<(float d, Vector3 p, Vector3 into)>();
            foreach (int i in edges)
            {
                var e = Net.Edges[i]; if (e.Bad || e.Crossing || e.Len < 8) continue;
                var a = Net.Corners[e.A].P; var along = (Net.Corners[e.B].P - a).normalized; along.y = 0; along.Normalize(); var into = Vector3.Cross(Vector3.up, along);
                if (OnStreet(Net.On(i, 0.5f) + into * 2.2f)) into = -into; if (OnStreet(Net.On(i, 0.5f) + into * 2.2f)) continue;      // the side away from the road
                for (float s = 3; s < e.Len - 3; s += 1.5f) { var p = Net.On(i, s / e.Len); float d = (p - want).magnitude; if (d < 220) tries.Add((d, p, into)); }
            }
            yield return null; tries.Sort((x, y) => x.d.CompareTo(y.d)); yield return null;
            int n = 0;
            foreach (var (_, p, into) in tries)
            {
                if (++n % 6 == 0) yield return null;
                bool ok = true; foreach (var t in taken) if ((t - p).sqrMagnitude < apart * apart) { ok = false; break; }
                if (ok) foreach (var pl in Net.Places) if ((pl.Door - p).sqrMagnitude < 9 + wide || (pl.Walk - p).sqrMagnitude < 5 + wide) { ok = false; break; }
                if (!ok) continue;
                var along = new Vector3(into.z, 0, -into.x);
                for (float u = -wide / 2; u <= wide / 2 + 0.01f && ok; u += wide / 4) for (float v = 0.45f; v <= deep + 0.01f && ok; v += 0.28f) { var q = p + along * u + into * v; ok = !Crowded(q, 0.12f) && Walkable(q) && Mathf.Abs(WalkY(q.x, q.z) - p.y) < 0.12f; }
                if (ok && window) ok = !Walkable(p + into * (deep + 0.75f));     // there has to be a shop front behind it
                if (!ok) continue;
                found(p + into * (deep - 0.12f), -into); yield break;
            }
        }

        bool OnStreet(Vector3 p)
        {
            foreach (var r in Roads) { float s = r.Horizontal ? p.x : p.z, o = r.Horizontal ? p.z : p.x; if (s > r.From - 1 && s < r.To + 1 && Mathf.Abs(o - r.At) < r.Width / 2 + 0.2f) return true; }
            return false;
        }
    }

    /// The people who are always out here: a guitar player with his case open, a hot dog cart, somebody who'll play
    /// you at chess, a man on a crate with the end of the world on a sign, a window washer, and Ray, who could use a dollar.
    public partial class Life
    {
        internal class Folk
        {
            public string Id, Title, Model; public int Skin, Hair, Top, Bottom; public Vector3 Want, At, Out; public float Deep = 0.62f, Wide = 1.2f, From = 8, To = 20, Next; public bool Dry = true, Placed, Tried, Sits, Window;
            public System.Action<Folk> Dress; public System.Action<Folk, float> Tick; public Act[] Acts;
            public GameObject Root; public Avatar Who; public PocketPet.Gesture Hands; public Transform Chest, Held; public AudioSource Sound; public Thing Tap; public float T; public int Said;
        }

        internal List<Folk> folk; readonly List<Vector3> folkSpots = new List<Vector3>(); float folkClock; int folkAt; System.Collections.IEnumerator folkLooking; Folk folkFor;
        static GameObject FolkKit(Transform parent, string name, System.Action<Kit> make) { var k = new Kit { Chart = true }; make(k); return k.Build(parent, name, true, true); }
        /// Puts something in a hand at its real size: some bodies' bones are a hundred times bigger or smaller than they look.
        static void IntoHand(GameObject thing, Transform hand)
        {
            var t = thing.transform; t.SetParent(hand, false); var s = hand.lossyScale;
            t.localScale = new Vector3(1 / Mathf.Max(s.x, 1e-3f), 1 / Mathf.Max(s.y, 1e-3f), 1 / Mathf.Max(s.z, 1e-3f));
        }
        static Material Mt(string hex, float shine = 0.35f) => Shapes.Mat(Shapes.Hex(hex), shine);

        void MakeFolk()
        {
            LocalMemo Memo(string id) { var m = Save.locals.Find(x => x.id == id); if (m == null) { m = new LocalMemo { id = id }; Save.locals.Add(m); } return m; }
            Act Give(int cash, string name, string line, System.Action<Life> done) => new Act { Name = name, Cost = cash, Minutes = 0.4f, Line = line, Main = Need.Social, Gain = 6, OnDone = done };
            folk = new List<Folk>
            {
                new Folk
                {
                    Id = "busker", Title = "Street guitarist", Model = "Casual3_Male", Skin = 3, Hair = 1, Top = 5, Bottom = 2, Want = new Vector3(14, 0, -56), Deep = 0.75f, Wide = 1.9f, From = 10, To = 22,
                    Dress = Guitarist, Tick = (f, dt) => { if (f.Sound != null) f.Sound.volume = Mathf.MoveTowards(f.Sound.volume, 0.75f, dt); Listeners(f); },
                    Acts = new[]
                    {
                        Give(5, "Drop $5 in the case", null, l => { var m = Memo("busker"); m.like = Mathf.Min(100, m.like + 6); m.times++; l.FolkSay("busker", m.times > 4 ? "My favorite person on this whole street!" : OneOf("Thank you, friend.", "Much appreciated.", "That's lunch. Thank you!")); }),
                        Give(50, "Drop $50 in the case", null, l => { var m = Memo("busker"); m.like = Mathf.Min(100, m.like + 25); m.times++; l.FolkSay("busker", "Fifty?! This next one's for you!"); l.StreetLikes(4); }),
                    },
                },
                new Folk
                {
                    Id = "hotdogs", Title = "Hot dog cart", Model = "Chef_Female", Skin = 2, Hair = 3, Top = 9, Bottom = 1, Want = new Vector3(60, 0, -50), Deep = 2.0f, Wide = 2.6f, From = 10, To = 21, Dry = false,
                    Dress = HotDogs, Tick = (f, dt) => { f.Hands.Set(PocketPet.Gesture.Kind.Pour); },
                    Acts = new[]
                    {
                        new Act { Name = "Hot dog · $5", Cost = 5, Minutes = 4, Main = Need.Hunger, Gain = 480, Anim = "idle", Move = "Sip", Line = "Mustard, onions, the works.", OnDone = l => l.FolkSay("hotdogs", OneOf("Best on the block!", "Napkins are on the side, hon.", "See you tomorrow!")) },
                        new Act { Name = "Pretzel · $4", Cost = 4, Minutes = 4, Main = Need.Hunger, Gain = 300, Anim = "idle", Move = "Sip", Line = "Still warm.", OnDone = l => l.FolkSay("hotdogs", "Fresh out of the drawer.") },
                        new Act { Name = "Cold soda · $3", Cost = 3, Minutes = 3, Main = Need.Energy, Gain = 160, Anim = "idle", Move = "Sip", Line = "Ice cold.", OnDone = l => l.FolkSay("hotdogs", "Coldest on Main Street.") },
                    },
                },
                new Folk
                {
                    Id = "chess", Title = "Chess player", Model = "OldClassy_Male", Skin = 4, Hair = 6, Top = 3, Bottom = 4, Want = new Vector3(-20, 0, -40), Deep = 1.9f, Wide = 2.4f, From = 9, To = 18, Sits = true,
                    Dress = ChessTable, Tick = (f, dt) => { if ((f.Next -= dt) < 0) { f.Next = Random.Range(4f, 11f); if (f.Hands.Now == PocketPet.Gesture.Kind.HoldRight) f.Hands.Clear(); else f.Hands.Set(PocketPet.Gesture.Kind.HoldRight, f.Root.transform.TransformPoint(V3(Random.Range(-0.14f, 0.14f), 0.86f, 0.02f))); } },
                    Acts = new[] { new Act { Name = "Play a game · $20", Cost = 20, Minutes = 12, Main = Need.Fun, Gain = 90, Trains = Skill.Business, Xp = 120, Anim = "idle", Move = "Arms", Line = "White or black?", OnDone = l => l.ChessOver() } },
                },
                new Folk
                {
                    Id = "preacher", Title = "Man on a crate", Model = "OldClassy_Male", Skin = 1, Hair = 7, Top = 1, Bottom = 0, Want = new Vector3(92, 0, -70), Deep = 0.8f, Wide = 1.6f, From = 9, To = 19,
                    Dress = OnACrate, Tick = (f, dt) =>
                    {
                        f.Hands.Set(PocketPet.Gesture.Kind.Preach); if ((f.Next -= dt) > 0 || Flat(f.At - You.transform.position).magnitude > 14 || InCar) return; f.Next = Random.Range(11f, 19f);
                        string[] say = { "The towers are coming down! Not today! But they're coming down!", "I saw a lizard in a suit! He bought a bagel!", "You! Yes, you! You know what you did!", "Turn off your phones! They're listening! Hello, by the way!", "They dug under the airport, and nobody asks why!", "The capybaras know! Ask the capybaras!" };
                        NpcLine(f.Who, Save.heat > 60 && Random.value < 0.4f ? "Money with blood on it, friend! I can smell it from here!" : say[f.Said++ % say.Length], 4);
                    },
                    Acts = new[] { Give(1, "Take a flyer · $1", "Sure, I'll take one.", l => l.FolkSay("preacher", OneOf("Page four. Read page four.", "You're one of the good ones.", "Check the statue at three in the morning."))) },
                },
                new Folk
                {
                    Id = "washer", Title = "Window washer", Model = "Worker_Female", Skin = 5, Hair = 2, Top = 7, Bottom = 3, Want = new Vector3(-8, 0, -68), Deep = 0.72f, Wide = 1.5f, From = 7, To = 12, Window = true,
                    Dress = Washer, Tick = (f, dt) => { float y = 1.45f + 0.35f * Mathf.Sin(f.T * 1.3f); f.Hands.Set(PocketPet.Gesture.Kind.HoldRight, f.Who.transform.position + f.Who.transform.forward * 0.42f + f.Who.transform.right * (0.08f + 0.26f * Mathf.Sin(f.T * 2.6f)) + Vector3.up * y); },
                    Acts = new[] { new Act { Name = "Say hi", Minutes = 0.4f, Main = Need.Social, Gain = 8, Line = "Missed a spot.", OnDone = l => l.FolkSay("washer", OneOf("Everybody's a comedian.", "Ha. Never heard that one.", "Forty windows a day, and that's the joke.")) } },
                },
                new Folk
                {
                    Id = "ray", Title = "Ray", Model = "Casual_Bald", Skin = 3, Hair = 0, Top = 8, Bottom = 6, Want = new Vector3(40, 0, -80), Deep = 0.75f, Wide = 1.5f, From = 7, To = 23, Dry = false, Sits = true,
                    Dress = RaysCorner, Tick = (f, dt) => { float d = Flat(f.At - You.transform.position).magnitude; f.Hands.Set(d < 7 && !InCar ? PocketPet.Gesture.Kind.Cup : PocketPet.Gesture.Kind.None); if (d < 5 && !InCar && (f.Next -= dt) < 0) { f.Next = Random.Range(35f, 60f); var m = Memo("ray"); NpcLine(f.Who, m.like > 60 ? OneOf("There's my friend.", "You look tired. You eating?") : OneOf("Any change helps.", "Spare a dollar?", "God bless, either way."), 2.8f); } },
                    Acts = new[]
                    {
                        Give(5, "Give $5", "Here you go.", l => l.RayGot(Memo("ray"), 5)), Give(20, "Give $20", "Get something warm.", l => l.RayGot(Memo("ray"), 14)), Give(100, "Give $100", "Take it. Really.", l => l.RayGot(Memo("ray"), 40)),
                    },
                },
            };
        }

        void RayGot(LocalMemo m, float like)
        {
            m.like = Mathf.Min(100, m.like + like); m.times++; m.met = true;
            // Ray sees everything on this street, and he tells his friends.
            string tip = m.like < 45 ? OneOf("Thank you. I mean it.", "You're alright.") : Save.heat > 45 ? "Two men in a parked car were asking about you. Lay low a day." : Save.wanted > 0 ? "I never saw you." : OneOf("That chess man cheats. Just so you know.", "The guitar kid's going places.", "Your dog's got better manners than most people here.");
            if (m.like >= 45 && Save.heat > 45) { Save.heat -= 8; tip += " I told them you moved."; }
            FolkSay("ray", tip);
        }

        void ChessOver()
        {
            int lvl = Skills.Level(Save.skills[(int)Skill.Business]); bool won = Random.value < 0.25f + lvl * 0.06f;
            if (won) { Earn(40, "You beat him at chess"); FolkSay("chess", OneOf("Hm. Hmm! Well played.", "I let you have that one.")); You.Look.Play("victory", true); } else FolkSay("chess", OneOf("Checkmate. It was over ten moves ago.", "Your queen never saw it coming. Again?", "Twenty dollars of education."));
        }

        /// A few of the people passing by put their hands together.
        void StreetLikes(int n) { foreach (var p in Traffic.Crowd.Within(You.transform.position, 14)) if (n > 0 && Traffic.Crowd.Stops(p, StreetCrowd.Why.Cheer, 3.2f, You.transform)) n--; }

        void FolkSay(string id, string line) { var f = folk?.Find(x => x.Id == id); if (f?.Who == null) return; f.Who.LookAt = You.Head; NpcLine(f.Who, line, 3.4f); f.Next = Mathf.Max(f.Next, 8); }

        void FolkTick(float dt)
        {
            if (folk == null) { MakeFolk(); return; }
            if (Town.Net == null || !Town.Net.Ready) return;
            var me = Rig.Cam.transform.position; float hour = Save.minute / 60;
            if (folkLooking != null) { if (!folkLooking.MoveNext()) { folkLooking = null; folkFor.Tried = true; } return; }
            if ((folkClock -= dt) <= 0)
            {
                folkClock = 0.2f; var f = folk[folkAt = (folkAt + 1) % folk.Count];
                if (!f.Tried) { folkLooking = Town.StreetSpot(f.Want, f.Deep, f.Wide, folkSpots, (at, way) => { f.At = at; f.Out = way; f.Placed = true; folkSpots.Add(at); }, 17, f.Window); folkFor = f;  return; }
                if (!f.Placed) return;
                float d = Flat(f.At - me).magnitude; bool open = hour >= f.From && hour < f.To && (!f.Dry || Weather.Rain < 0.1f);
                bool there = f.Root != null && f.Root.activeSelf, seen = there && d < 55 && InView(f.At);
                if (!there && open && d < 62) { if (f.Root == null) SetUpFolk(f); else f.Root.SetActive(true); }
                else if (there && (d > 78 || !open && (!seen || d > 25))) { if (d > 170) { Destroy(f.Root); f.Root = null; f.Who = null; f.Tap = null; f.Sound = null; f.Held = null; } else f.Root.SetActive(false); }
                else if (!there && f.Root != null && d > 170) { Destroy(f.Root); f.Root = null; f.Who = null; f.Tap = null; f.Sound = null; f.Held = null; }
            }
            foreach (var f in folk)
            {
                if (f.Root == null || !f.Root.activeSelf || f.Who == null || f.Who.Limp || Scared.On(f.Who)) continue;
                f.T += dt; f.Tick?.Invoke(f, dt);
                bool near = !InCar && Flat(f.At - You.transform.position).magnitude < 4.5f; if (!f.Window) f.Who.LookAt = near ? You.Head : (Vector3?)null;
            }
        }

        void SetUpFolk(Folk f)
        {
            f.Root = new GameObject(f.Title); f.Root.transform.SetParent(Town.transform, false); f.Root.transform.SetPositionAndRotation(f.At, Quaternion.LookRotation(f.Out));
            f.Who = Avatar.Spawn(f.Root.transform, f.Model, f.Skin, f.Hair, f.Top, f.Bottom, f.Title); f.Hands = f.Who.gameObject.AddComponent<PocketPet.Gesture>(); f.Who.AutoLook = true;
            f.Who.transform.localPosition = Vector3.zero; f.Who.transform.localRotation = Quaternion.identity; f.Who.Play("idle", true, true);
            foreach (var t in f.Who.GetComponentsInChildren<Transform>(true)) if (t.name == "Torso") f.Chest = t;
            f.Dress(f); if (f.Sits) f.Who.Freeze("sitdown");
            var box = f.Root.AddComponent<BoxCollider>(); box.center = V3(0, 0.95f, 0.1f); box.size = V3(Mathf.Min(f.Wide, 1.9f), 1.9f, 1.0f);
            f.Tap = f.Root.AddComponent<Thing>(); f.Tap.Id = "folk-" + f.Id; f.Tap.Title = f.Title; f.Tap.Stand = f.At + f.Out * (f.Deep > 1.5f ? 1.55f : 1.0f); f.Tap.Stand.y = f.At.y; f.Tap.Face = Quaternion.LookRotation(-f.Out).eulerAngles.y; f.Tap.Seat = f.Tap.Stand;
            foreach (var a in f.Acts) f.Tap.Add(a);
        }

        void LateUpdate()
        {
            // The guitar hangs where the hands play it.
            if (folk == null) return;
            foreach (var f in folk)
                if (f.Held != null && f.Root != null && f.Root.activeInHierarchy && f.Chest != null && !f.Who.Limp)
                {
                    var t = f.Who.transform; var neck = PocketPet.Gesture.GuitarNeck(t.up, t.right);
                    f.Held.SetPositionAndRotation(PocketPet.Gesture.GuitarAt(f.Chest.position, t.up, t.forward, t.right), Quaternion.LookRotation(t.forward, neck));
                }
        }

        float listenAt;
        /// Somebody going past stays for a verse, and sometimes pays for it.
        void Listeners(Folk f)
        {
            if (Time.time < listenAt || Traffic?.Crowd == null) return; listenAt = Time.time + Random.Range(5f, 12f);
            int here = 0; StreetCrowd.Passer next = null;
            foreach (var p in Traffic.Crowd.Within(f.At, 6)) { if (p.Reason == StreetCrowd.Why.Stare && p.Now == StreetCrowd.Doing.Stop) here++; else if (next == null && p.Sort != StreetCrowd.Sort.Jogger && p.Sort != StreetCrowd.Sort.Commuter) next = p; }
            if (here < 3 && next != null) Traffic.Crowd.Stops(next, Random.value < 0.2f ? StreetCrowd.Why.Film : Random.value < 0.25f ? StreetCrowd.Why.Cheer : StreetCrowd.Why.Stare, Random.Range(8f, 20f), f.Who.transform, 1.2f);
        }

        // ---------- What they brought ----------

        void Guitarist(Folk f)
        {
            f.Hands.Set(PocketPet.Gesture.Kind.Strum);
            f.Held = FolkKit(f.Root.transform, "Guitar", k =>
            {
                // An acoustic, built standing up: the sound hole is the middle, the neck goes up, the front faces +z.
                var top = Mt("#D9A25A", 0.75f); var side = Mt("#6B3A1E", 0.7f); var dark = Mt("#231712", 0.5f); var pale = Mt("#EDE3CC", 0.5f); var steel = Mt("#C9CCD0", 0.85f);
                // Half width of the body from the tail up: the big round, the waist, the small round.
                (float y, float w)[] shape = { (-0.265f, 0.05f), (-0.258f, 0.10f), (-0.235f, 0.15f), (-0.195f, 0.183f), (-0.145f, 0.192f), (-0.095f, 0.178f), (-0.05f, 0.150f), (-0.01f, 0.130f), (0.03f, 0.124f), (0.07f, 0.132f), (0.11f, 0.142f), (0.15f, 0.140f), (0.185f, 0.118f), (0.205f, 0.08f), (0.212f, 0.03f) };
                const float d = 0.05f;
                for (int i = 0; i + 1 < shape.Length; i++)
                {
                    var (y0, w0) = shape[i]; var (y1, w1) = shape[i + 1];
                    k.Quad(top, V3(w0, y0, d), V3(w1, y1, d), V3(-w1, y1, d), V3(-w0, y0, d), V3(1, 0, 0), Vector2.one, Vector2.up, Vector2.zero);
                    k.Quad(side, V3(-w0, y0, -d), V3(-w1, y1, -d), V3(w1, y1, -d), V3(w0, y0, -d), V3(1, 0, 0), Vector2.one, Vector2.up, Vector2.zero);
                    k.Quad(side, V3(w0, y0, -d), V3(w1, y1, -d), V3(w1, y1, d), V3(w0, y0, d), Vector2.zero, Vector2.up, Vector2.one, V3(1, 0, 0)); k.Quad(side, V3(-w0, y0, d), V3(-w1, y1, d), V3(-w1, y1, -d), V3(-w0, y0, -d), Vector2.zero, Vector2.up, Vector2.one, V3(1, 0, 0));
                    foreach (int s in new[] { -1, 1 }) k.Tube(pale, V3(s * w0, y0, d), V3(s * w1, y1, d), 0.0028f, 5, false);
                }
                k.Tube(dark, V3(0, 0.055f, d - 0.004f), V3(0, 0.055f, d + 0.0012f), 0.05f, 24); k.Tube(pale, V3(0, 0.055f, d - 0.004f), V3(0, 0.055f, d + 0.0008f), 0.056f, 24);
                k.Box(dark, V3(0, -0.115f, d + 0.005f), V3(0.15f, 0.024f, 0.01f), 0, 0.5f, true, true); k.Box(pale, V3(0, -0.111f, d + 0.012f), V3(0.075f, 0.004f, 0.005f), 0, 0.5f, true, true);
                k.Box(dark, V3(0.075f, 0.02f, d + 0.0012f), V3(0.045f, 0.11f, 0.0016f), 0, 0.5f, true, true);
                k.Box(side, V3(0, 0.40f, d - 0.012f), V3(0.052f, 0.42f, 0.026f), 0, 0.5f, true, true); k.Box(dark, V3(0, 0.36f, d + 0.004f), V3(0.054f, 0.50f, 0.007f), 0, 0.5f, true, true);
                for (int i = 0; i < 14; i++) { float y = 0.608f - 0.46f * (1 - Mathf.Pow(0.9439f, i)) * 1.55f; k.Box(steel, V3(0, y, d + 0.0082f), V3(0.053f, 0.0016f, 0.0018f), 0, 0.5f, true, true); if (i is 3 or 5 or 7 or 9) k.Disc(pale, V3(0, y + 0.012f, d + 0.0082f), 0.004f, 8); }
                k.Box(side, V3(0, 0.675f, d - 0.022f), Vector3.one * 0.0f + V3(0.07f, 0.14f, 0.018f), 0, 0.5f, true, true);
                foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 3; i++) { k.Tube(steel, V3(s * 0.03f, 0.63f + i * 0.042f, d - 0.022f), V3(s * 0.055f, 0.63f + i * 0.042f, d - 0.022f), 0.004f, 6); k.Box(pale, V3(s * 0.062f, 0.63f + i * 0.042f, d - 0.022f), V3(0.014f, 0.02f, 0.008f), 0, 0.5f, true, true); }
                for (int i = 0; i < 6; i++) { float x = -0.02f + i * 0.008f; k.Tube(steel, V3(x * 1.5f, -0.111f, d + 0.0155f), V3(x, 0.61f, d + 0.0115f), 0.0007f, 4, false); }
            }).transform;
            // The case, open on the sidewalk in front of him, red inside, with what people gave.
            var c = FolkKit(f.Root.transform, "Open guitar case", k =>
            {
                var shell = Mt("#1B1B1E", 0.4f); var velvet = Mt("#8E1E2C", 0.08f); var brass = Mt("#D1A84E", 0.85f); var bill = Mt("#8FA886", 0.12f); var coin = Mt("#D8C27A", 0.9f); var card = Mt("#F2EBDC", 0.2f);
                k.Box(velvet, V3(0, 0.02f, 0), V3(1.02f, 0.02f, 0.36f)); foreach (int s in new[] { -1, 1 }) { k.Box(shell, V3(0, 0.06f, s * 0.19f), V3(1.08f, 0.12f, 0.02f), 0, 0.5f, true, true); k.Box(shell, V3(s * 0.53f, 0.06f, 0), V3(0.02f, 0.12f, 0.38f), 0, 0.5f, true, true); }
                k.Box(shell, V3(0, 0.25f, -0.27f), V3(1.08f, 0.38f, 0.03f), Quaternion.Euler(-18, 0, 0), Vector2.one * 0.5f, true, true); k.Box(velvet, V3(0, 0.25f, -0.25f), V3(1.0f, 0.32f, 0.012f), Quaternion.Euler(-18, 0, 0), Vector2.one * 0.5f, true, true);
                foreach (float x in new[] { -0.36f, 0, 0.36f }) k.Box(brass, V3(x, 0.09f, 0.205f), V3(0.05f, 0.04f, 0.012f), 0, 0.5f, true, true);
                var r = new System.Random(5); float R(float a) => ((float)r.NextDouble() * 2 - 1) * a;
                for (int i = 0; i < 13; i++) k.Box(bill, V3(R(0.42f), 0.034f + i * 0.0012f, R(0.12f)), V3(0.156f, 0.0015f, 0.066f), R(180)); for (int i = 0; i < 40; i++) k.Cyl(coin, V3(R(0.46f), 0.031f, R(0.15f)), 0.0115f, 0.002f, 10);
                k.Box(card, V3(-0.36f, 0.16f, -0.165f), V3(0.24f, 0.16f, 0.003f), Quaternion.Euler(-18, 0, 0), Vector2.one * 0.5f, true, true);
            }); c.transform.localPosition = V3(0.5f, 0, 0.42f); c.transform.localRotation = Quaternion.Euler(0, 6, 0);
            FolkText(c.transform, V3(-0.36f, 0.16f, -0.158f), "THANK YOU", "#26282C", 0.21f, 0.1f, 180, -18);
            f.Sound = f.Root.AddComponent<AudioSource>(); f.Sound.clip = Resources.Load<AudioClip>("PocketPet/Places/street_guitar"); f.Sound.loop = true; f.Sound.spatialBlend = 1; f.Sound.minDistance = 3; f.Sound.maxDistance = 38; f.Sound.rolloffMode = AudioRolloffMode.Linear; f.Sound.volume = 0; if (f.Sound.clip != null) f.Sound.Play();
        }

        /// Words painted on something, small.
        static void FolkText(Transform parent, Vector3 at, string text, string hex, float w, float h, float yaw, float tilt = 0)
        {
            var go = new GameObject("Letters", typeof(RectTransform)); go.transform.SetParent(parent, false); go.AddComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            var rt = (RectTransform)go.transform; rt.sizeDelta = new Vector2(w * 1000, h * 1000); rt.localScale = Vector3.one * 0.001f; rt.localPosition = at; rt.localRotation = Quaternion.Euler(tilt, yaw, 0);
            var l = Ui.Label("Text", rt, text, 90, Shapes.Hex(hex), true); Ui.Stretch(l.rectTransform, 0, 0, 0, 0); l.alignment = TextAnchor.MiddleCenter; Ui.Paint(l, text, w * 1000, h * 1000, 160);
        }

        void HotDogs(Folk f)
        {
            f.Who.transform.localPosition = V3(0.25f, 0, -0.35f);
            var cart = FolkKit(f.Root.transform, "Hot dog cart", k =>
            {
                var steel = PocketPet.Surf.Get("brushed", "#C3C7CB") ?? Mt("#C3C7CB", 0.8f); var red = Mt("#C22F27", 0.6f); var yellow = Mt("#F0BE3A", 0.5f); var white = Mt("#F4EFE4", 0.35f); var rubber = Mt("#17181A", 0.2f); var dark = Mt("#2A2C30", 0.4f); var dog = Mt("#A5462B", 0.6f); var bun = Mt("#D9A25E", 0.2f); var green = Mt("#3F7A3C", 0.3f); var pretzel = Mt("#8C4E22", 0.4f); var glass = Mt("#BFD6DD", 0.9f);
                // Body, trim and counter.
                k.Box(red, V3(0, 0.62f, 0.32f), V3(1.7f, 0.52f, 0.7f), 0, 0.5f, true, true); k.Box(yellow, V3(0, 0.62f, 0.672f), V3(1.7f, 0.07f, 0.006f), 0, 0.5f, true, true); foreach (float y in new[] { 0.37f, 0.87f }) k.Box(steel, V3(0, y, 0.32f), V3(1.73f, 0.025f, 0.73f), 0, 0.5f, true, true);
                k.Box(steel, V3(0, 0.90f, 0.32f), V3(1.8f, 0.03f, 0.8f), 0, 0.5f, true, true); k.Box(white, V3(0, 0.72f, 0.674f), V3(0.9f, 0.0f, 0.0f));
                // Two spoked wheels and a leg, a push bar at the back.
                foreach (int s in new[] { -1, 1 })
                {
                    var c = V3(s * 0.62f, 0.26f, 0.72f); for (int i = 0; i < 20; i++) { float a = i * Mathf.PI / 10, b = a + Mathf.PI / 10; k.Tube(rubber, c + V3(Mathf.Cos(a), Mathf.Sin(a), 0) * 0.24f, c + V3(Mathf.Cos(b), Mathf.Sin(b), 0) * 0.24f, 0.021f, 6); if (i % 2 == 0) k.Tube(steel, c, c + V3(Mathf.Cos(a), Mathf.Sin(a), 0) * 0.225f, 0.005f, 5, false); } k.Tube(steel, c - V3(0, 0, 0.1f), c + V3(0, 0, 0.03f), 0.03f, 10);
                    k.Tube(steel, V3(s * 0.7f, 0.36f, 0.02f), V3(s * 0.7f, 0.02f, 0.02f), 0.018f, 8); k.Cyl(rubber, V3(s * 0.7f, 0, 0.02f), 0.028f, 0.03f, 10);
                    k.Tube(steel, V3(-0.86f, 0.86f, 0.32f + s * 0.26f), V3(-1.08f, 0.98f, 0.32f + s * 0.26f), 0.014f, 8);
                }
                k.Tube(dark, V3(-1.08f, 0.98f, 0.04f), V3(-1.08f, 0.98f, 0.60f), 0.018f, 10);
                // The grill with dogs on it, buns, the pretzel rack, sauces, a stack of cups, tongs.
                k.Box(dark, V3(-0.38f, 0.925f, 0.3f), V3(0.72f, 0.02f, 0.5f)); for (int i = 0; i < 9; i++) { float x = -0.68f + i * 0.075f; k.Tube(steel, V3(x, 0.945f, 0.09f), V3(x, 0.945f, 0.51f), 0.008f, 6); if (i < 8) foreach (float z in new[] { 0.2f, 0.4f }) { k.Tube(dog, V3(x + 0.037f, 0.965f, z - 0.075f), V3(x + 0.037f, 0.965f, z + 0.075f), 0.0145f, 10); k.Dome(dog, V3(x + 0.037f, 0.955f, z + 0.075f), 0.014f, 0.02f, 8, 3); } }
                for (int i = 0; i < 8; i++) { k.Dome(bun, V3(0.12f + i % 4 * 0.075f, 0.92f + i / 4 * 0.045f, 0.14f), 0.036f, 0.05f, 10, 4); k.Dome(bun, V3(0.12f + i % 4 * 0.075f, 0.92f + i / 4 * 0.045f, 0.19f), 0.036f, 0.05f, 10, 4); }
                k.Cyl(steel, V3(0.58f, 0.915f, 0.36f), 0.012f, 0.52f, 8); for (int r = 0; r < 3; r++) for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3 + r * 0.4f; var h = V3(0.58f, 1.36f - r * 0.15f, 0.36f); var o = h + V3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 0.13f; k.Tube(steel, h, o, 0.004f, 5); for (int j = 0; j < 8; j++) { float b = j * Mathf.PI / 4, e = b + Mathf.PI / 4; var side = V3(-Mathf.Sin(a), 0, Mathf.Cos(a)); k.Tube(pretzel, o + V3(0, -0.05f, 0) + side * Mathf.Cos(b) * 0.045f + Vector3.up * Mathf.Sin(b) * 0.05f, o + V3(0, -0.05f, 0) + side * Mathf.Cos(e) * 0.045f + Vector3.up * Mathf.Sin(e) * 0.05f, 0.011f, 6); } }
                foreach (var (x, m) in new[] { (0.16f, red), (0.24f, yellow), (0.32f, green) }) { k.Cyl(m, V3(x, 0.915f, 0.55f), 0.028f, 0.15f, 12); k.Cyl(m, V3(x, 1.065f, 0.55f), 0.022f, 0.05f, 12, true, 0.5f, 0.005f); }
                for (int i = 0; i < 5; i++) k.Cyl(white, V3(0.42f, 0.915f + i * 0.022f, 0.52f), 0.034f, 0.05f, 12, true, 0.5f, 0.042f); foreach (float z in new[] { -0.008f, 0.008f }) k.Tube(steel, V3(-0.05f, 0.925f, 0.45f), V3(0.02f, 0.925f, 0.18f + z), 0.004f, 5);
                // A splash glass, and the big umbrella with eight panels and a scalloped edge.
                k.Box(glass, V3(-0.38f, 1.06f, 0.6f), V3(0.74f, 0.24f, 0.008f), 0, 0.5f, true, true);
                k.Tube(steel, V3(0.82f, 0.3f, 0.1f), V3(0.82f, 2.36f, 0.1f), 0.02f, 10); var tip = V3(0.35f, 2.52f, 0.25f); k.Tube(steel, V3(0.82f, 2.30f, 0.1f), tip - V3(0, 0.06f, 0), 0.016f, 8);
                for (int i = 0; i < 16; i++)
                {
                    float a = i * Mathf.PI / 8, b = a + Mathf.PI / 8; const float r = 1.2f; var m = i / 2 % 2 == 0 ? red : white; Vector3 P(float q, float s, float y) => tip + V3(Mathf.Cos(q) * s, y, Mathf.Sin(q) * s);
                    k.Tri(m, tip, P(b, 0.55f, -0.12f), P(a, 0.55f, -0.12f), default, default, default); k.Quad(m, P(a, 0.55f, -0.12f), P(b, 0.55f, -0.12f), P(b, r, -0.34f), P(a, r, -0.34f), Vector2.zero, V3(1, 0, 0), Vector2.one, Vector2.up);
                    k.Tri(m, tip, P(a, 0.55f, -0.12f), P(b, 0.55f, -0.12f), default, default, default); k.Quad(m, P(a, r, -0.34f), P(b, r, -0.34f), P(b, 0.55f, -0.12f), P(a, 0.55f, -0.12f), Vector2.zero, V3(1, 0, 0), Vector2.one, Vector2.up);
                    var low = P((a + b) / 2, r, -0.46f); k.Tri(m, P(a, r, -0.34f), P(b, r, -0.34f), low, default, default, default); k.Tri(m, P(b, r, -0.34f), P(a, r, -0.34f), low, default, default, default); if (i % 2 == 0) k.Tube(steel, tip - V3(0, 0.02f, 0), P(a, r, -0.355f), 0.005f, 5);
                }
            });
            FolkText(cart.transform, V3(0, 0.735f, 0.679f), "HOT DOGS", "#F7E9C8", 1.0f, 0.17f, 180); FolkText(cart.transform, V3(0, 0.47f, 0.676f), "PRETZELS  ·  COLD DRINKS", "#F7E9C8", 1.1f, 0.1f, 180);
        }

        void ChessTable(Folk f)
        {
            // He sits sideways to the wall with the board in front of him, and there's a stool for you.
            f.Who.transform.localPosition = V3(0, 0.45f + Sim.SitLift, -0.72f);
            FolkKit(f.Root.transform, "Chess table", k =>
            {
                var stone = PocketPet.Surf.Get("concrete", "#B9B4A8") ?? Mt("#B9B4A8", 0.2f); var light = Mt("#EBDDBE", 0.5f); var dark = Mt("#5A3A26", 0.5f); var white = Mt("#F3EBD8", 0.6f); var black = Mt("#2A2422", 0.6f); var brass = Mt("#C9A24C", 0.85f); var clock = Mt("#7A4B2B", 0.55f);
                k.Cyl(stone, V3(0, 0, 0), 0.26f, 0.05f, 20); k.Cyl(stone, V3(0, 0.05f, 0), 0.10f, 0.63f, 14, true, 0.5f, 0.13f); k.Cyl(stone, V3(0, 0.68f, 0), 0.42f, 0.06f, 28);
                foreach (float z in new[] { -0.72f, 0.74f }) { k.Cyl(stone, V3(0, 0, z), 0.14f, 0.38f, 16, true, 0.5f, 0.12f); k.Cyl(stone, V3(0, 0.38f, z), 0.18f, 0.07f, 20); }
                k.Box(dark, V3(0, 0.746f, 0), V3(0.46f, 0.012f, 0.46f)); for (int x = 0; x < 8; x++) for (int z = 0; z < 8; z++) k.Box((x + z) % 2 == 0 ? dark : light, V3(-0.1838f + x * 0.0525f, 0.7535f, -0.1838f + z * 0.0525f), V3(0.0525f, 0.003f, 0.0525f));
                void Piece(int x, int z, Material m, int kind)
                {
                    var p = V3(-0.1838f + x * 0.0525f, 0.755f, -0.1838f + z * 0.0525f); float h = new[] { 0.035f, 0.05f, 0.055f, 0.06f, 0.072f, 0.08f }[kind];
                    k.Cyl(m, p, 0.017f, 0.008f, 12); k.Cyl(m, p + V3(0, 0.008f, 0), 0.012f, h - 0.012f, 12, true, 0.5f, 0.007f);
                    if (kind == 1) k.Cyl(m, p + V3(0, h - 0.006f, 0), 0.013f, 0.013f, 10); else if (kind == 2) k.Box(m, p + V3(0, h, 0.005f), V3(0.012f, 0.022f, 0.026f), 0, 0.5f, true, true); else k.Dome(m, p + V3(0, h - 0.006f, 0), 0.0115f, 0.019f, 10, 4);
                    if (kind == 5) { k.Box(m, p + V3(0, h + 0.018f, 0), V3(0.003f, 0.014f, 0.003f)); k.Box(m, p + V3(0, h + 0.02f, 0), V3(0.010f, 0.003f, 0.003f)); }
                }
                int[] back = { 1, 2, 3, 4, 5, 3, 2, 1 };
                for (int x = 0; x < 8; x++) { if (x != 6) Piece(x, 7, white, back[x]); if (x != 1) Piece(x, 0, black, back[x]); Piece(x, x == 4 ? 4 : x == 3 ? 5 : 6, white, 0); if (x != 5) Piece(x, x == 4 ? 3 : x == 2 ? 2 : 1, black, 0); }
                Piece(5, 5, white, 2); Piece(2, 2, black, 2);
                k.Box(clock, V3(0.33f, 0.785f, 0), V3(0.07f, 0.09f, 0.17f)); foreach (float z in new[] { -0.042f, 0.042f }) { k.Tube(white, V3(0.293f, 0.79f, z), V3(0.2905f, 0.79f, z), 0.03f, 18); k.Cyl(brass, V3(0.33f, 0.83f, z), 0.008f, 0.014f, 8); }
            });
        }

        void OnACrate(Folk f)
        {
            f.Who.transform.localPosition = V3(0, 0.30f, -0.1f);
            var g = FolkKit(f.Root.transform, "Crate and sign", k =>
            {
                var wood = PocketPet.Surf.Get("timber", "#A97C4B") ?? Mt("#A97C4B", 0.2f); var dark = Mt("#5E3F22", 0.2f); var board = Mt("#EFE6D0", 0.15f); var paper = Mt("#F6F1E4", 0.1f);
                foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 3; i++) { k.Box(wood, V3(0, 0.05f + i * 0.095f, -0.1f + s * 0.24f), V3(0.62f, 0.08f, 0.018f), 0, 0.5f, true, true); k.Box(wood, V3(s * 0.31f, 0.05f + i * 0.095f, -0.1f), V3(0.018f, 0.08f, 0.48f), 0, 0.5f, true, true); }
                for (int i = 0; i < 5; i++) k.Box(wood, V3(0, 0.29f, -0.28f + i * 0.095f), V3(0.64f, 0.02f, 0.085f), 0, 0.5f, true, true); foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) k.Box(dark, V3(x * 0.285f, 0.14f, -0.1f + z * 0.215f), V3(0.04f, 0.28f, 0.04f));
                k.Box(wood, V3(0.62f, 0.85f, -0.05f), V3(0.045f, 1.7f, 0.03f), 0, 0.5f, true, true); k.Box(board, V3(0.62f, 1.55f, -0.025f), V3(0.72f, 0.62f, 0.015f), Quaternion.Euler(0, 0, -3), Vector2.one * 0.5f, true, true); k.Box(dark, V3(0.62f, 0.02f, -0.05f), V3(0.34f, 0.04f, 0.3f));
                for (int i = 0; i < 12; i++) k.Box(paper, V3(-0.6f, 0.012f + i * 0.004f, 0.05f), V3(0.15f, 0.0035f, 0.21f), i * 7 % 13 - 6);
            }); FolkText(g.transform, V3(0.62f, 1.55f, -0.015f), "THE END\nIS ON\nA TUESDAY", "#8E1E1E", 0.66f, 0.56f, 180);
            var book = FolkKit(f.Root.transform, "Book", k => { k.Box(Mt("#1E1B1A", 0.35f), Vector3.zero, V3(0.15f, 0.035f, 0.21f), 0, 0.5f, true, true); k.Box(Mt("#EDE3C8", 0.15f), V3(0.004f, 0, 0), V3(0.15f, 0.027f, 0.2f), 0, 0.5f, true, true); });
            foreach (var t in f.Who.GetComponentsInChildren<Transform>(true)) if (t.name == "Fist.L") { IntoHand(book, t); book.transform.position = t.position + f.Out * 0.06f; book.transform.rotation = Quaternion.LookRotation(f.Out); }
        }

        void Washer(Folk f)
        {
            f.Who.transform.localPosition = V3(0, 0, 0.05f); f.Who.transform.localRotation = Quaternion.Euler(0, 180, 0);
            FolkKit(f.Root.transform, "Bucket", k =>
            {
                var blue = Mt("#2C68A8", 0.45f); var steel = Mt("#C3C7CB", 0.8f); var foam = Mt("#F2F7FA", 0.3f); var dark = Mt("#26282C", 0.3f); var c = V3(0.52f, 0, 0.1f);
                k.Cyl(blue, c, 0.125f, 0.27f, 20, false, 0.5f, 0.155f); k.Disc(foam, c + V3(0, 0.235f, 0), 0.15f, 20); for (int i = 0; i < 9; i++) k.Dome(foam, c + V3(Mathf.Cos(i * 2.4f) * 0.09f, 0.225f, Mathf.Sin(i * 2.4f) * 0.09f), 0.03f + i % 3 * 0.01f, 0.03f, 8, 3);
                var last = c + V3(-0.155f, 0.26f, 0); for (int i = 1; i <= 10; i++) { float a = i * Mathf.PI / 10; var q = c + V3(-Mathf.Cos(a) * 0.155f, 0.26f + Mathf.Sin(a) * 0.05f, Mathf.Sin(a) * 0.13f); k.Tube(steel, last, q, 0.004f, 5); last = q; }
                k.Tube(steel, c + V3(0.02f, 0.05f, 0), c + V3(0.16f, 0.62f, -0.08f), 0.011f, 8); k.Tube(dark, c + V3(0.13f, 0.5f, -0.063f), c + V3(0.16f, 0.62f, -0.08f), 0.016f, 8);
                // The yellow sign.
                foreach (int s in new[] { -1, 1 }) k.Box(Mt("#F2C230", 0.35f), V3(-0.62f, 0.3f, 0.12f + s * 0.09f), V3(0.28f, 0.62f, 0.012f), Quaternion.Euler(s * -16, 0, 0), Vector2.one * 0.5f, true, true);
            });
            var tool = FolkKit(f.Root.transform, "Squeegee", k => { k.Tube(Mt("#26282C", 0.3f), V3(0, -0.02f, 0), V3(0, 0.13f, 0), 0.013f, 8); k.Box(Mt("#C3C7CB", 0.8f), V3(0, 0.14f, 0), V3(0.34f, 0.022f, 0.018f), 0, 0.5f, true, true); k.Box(Mt("#17181A", 0.2f), V3(0, 0.158f, 0.004f), V3(0.34f, 0.018f, 0.006f), 0, 0.5f, true, true); });
            foreach (var t in f.Who.GetComponentsInChildren<Transform>(true)) if (t.name == "Fist.R") { IntoHand(tool, t); tool.transform.position = t.position; tool.transform.rotation = Quaternion.LookRotation(-f.Out); f.Hands.Restart(); }
        }

        void RaysCorner(Folk f)
        {
            f.Who.transform.localPosition = V3(0, 0.33f + Sim.SitLift, -0.08f);
            var g = FolkKit(f.Root.transform, "Ray's corner", k =>
            {
                var blue = Mt("#2F5E9E", 0.4f); var card = Mt("#B98B57", 0.12f); var wool = Mt("#6B5A4A", 0.05f); var pack = Mt("#4A5A3A", 0.12f); var strap = Mt("#2C3324", 0.12f); var tin = Mt("#B9BEC3", 0.7f);
                // An upturned milk crate, a flattened box under it, a rolled blanket, a full backpack.
                for (int i = 0; i < 4; i++) foreach (int s in new[] { -1, 1 }) { float y = 0.03f + i * 0.085f; k.Box(blue, V3(0, y, -0.08f + s * 0.16f), V3(0.34f, 0.035f, 0.016f), 0, 0.5f, true, true); k.Box(blue, V3(s * 0.17f, y, -0.08f), V3(0.016f, 0.035f, 0.33f), 0, 0.5f, true, true); }
                foreach (int x in new[] { -1, 0, 1 }) foreach (int s in new[] { -1, 1 }) k.Box(blue, V3(x * 0.165f, 0.16f, -0.08f + s * 0.16f), V3(0.03f, 0.32f, 0.018f), 0, 0.5f, true, true); k.Box(blue, V3(0, 0.322f, -0.08f), V3(0.35f, 0.02f, 0.34f), 0, 0.5f, true, true);
                k.Box(card, V3(0.1f, 0.006f, 0.05f), V3(1.25f, 0.01f, 0.7f), 4); k.Tube(wool, V3(-0.62f, 0.12f, -0.12f), V3(-0.28f, 0.12f, -0.17f), 0.11f, 14); foreach (float t in new[] { 0.25f, 0.75f }) { var q = Vector3.Lerp(V3(-0.62f, 0.12f, -0.12f), V3(-0.28f, 0.12f, -0.17f), t); k.Tube(strap, q - V3(0.012f, 0, -0.002f), q + V3(0.012f, 0, -0.002f), 0.114f, 14); }
                k.Box(pack, V3(0.5f, 0.2f, -0.12f), V3(0.32f, 0.38f, 0.2f), Quaternion.Euler(-8, 12, 4), Vector2.one * 0.5f, true, true); k.Dome(pack, V3(0.5f, 0.38f, -0.13f), 0.13f, 0.08f, 12, 4); k.Box(strap, V3(0.505f, 0.15f, -0.005f), V3(0.22f, 0.16f, 0.05f), Quaternion.Euler(-8, 12, 4), Vector2.one * 0.5f, true, true);
                k.Box(card, V3(0.34f, 0.17f, 0.17f), V3(0.36f, 0.25f, 0.006f), Quaternion.Euler(-20, 0, 2), Vector2.one * 0.5f, true, true); k.Cyl(tin, V3(-0.05f, 0.012f, 0.32f), 0.04f, 0.09f, 14, false);
            }); FolkText(g.transform, V3(0.34f, 0.172f, 0.176f), "EVEN A SMILE HELPS", "#26282C", 0.32f, 0.2f, 180, 20);
            var cup = FolkKit(f.Root.transform, "Paper cup", k => { k.Cyl(Mt("#F1EADC", 0.2f), V3(0, -0.05f, 0), 0.03f, 0.1f, 14, false, 0.5f, 0.04f); k.Cyl(Mt("#8E5A3A", 0.2f), V3(0, -0.025f, 0), 0.0345f, 0.045f, 14, false, 0.5f, 0.0385f); });
            foreach (var t in f.Who.GetComponentsInChildren<Transform>(true)) if (t.name == "Fist.R") { IntoHand(cup, t); cup.transform.position = t.position + f.Out * 0.03f; cup.transform.rotation = Quaternion.identity; }
        }
    }
}

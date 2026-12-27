using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Inside Club Nova: a 26 by 18 meter room. The bar runs down the left wall with a
    /// backlit bottle wall, the LED dance floor fills the middle under a truss of moving
    /// lights and a mirror ball, the DJ booth sits in front of an LED wall at the back,
    /// and the roped-off VIP lounge with booths is on the right. Packed with people.
    public partial class Workplace
    {
        public const float ClubW = 26, ClubD = 18;
        public Thing Floor, Bar, Decks, Vip, Restroom2, Office, Rico, Nikki;
        public Avatar Dj, Bouncer;
        public Transform CrowdRoot, MirrorBall;
        readonly List<(GameObject who, Vector2Int at)> standing = new List<(GameObject, Vector2Int)>(); readonly HashSet<int> inTheWay = new HashSet<int>();
        void Stands(Component who, Vector3 at) => standing.Add((who.gameObject, HouseGrid.ToCell(at)));
        /// The guests are in your way only while they're here: an empty dance floor is open.
        public void GuestsInTheWay()
        {
            for (int i = 0; i < standing.Count; i++)
            {
                bool here = standing[i].who != null && standing[i].who.activeInHierarchy; if (here == inTheWay.Contains(i)) continue;
                Grid.Block(standing[i].at, here); if (here) inTheWay.Add(i); else inTheWay.Remove(i);
            }
        }

        /// Everyone on the floor, in the order they show up as the club fills.
        public readonly List<Avatar> Dancers = new List<Avatar>();
        public readonly List<Avatar> Regulars = new List<Avatar>();   // bar, tables, VIP and walkers
        public readonly List<Renderer> FloorTiles = new List<Renderer>();
        public readonly List<Vector2Int> TileCells = new List<Vector2Int>();
        public readonly List<Material> FloorColors = new List<Material>();
        public readonly List<Material> WallPanels = new List<Material>();
        public readonly List<Light> MovingLights = new List<Light>();
        public readonly List<Transform> Lasers = new List<Transform>();
        public readonly List<Light> HouseLights = new List<Light>();
        public Material DeckGlow, StripGlow;
        public Vector3 DanceSpot => P(13, 0, 5.2f);
        public Vector3 DjSpot => P(13, 0, 15.5f);
        public Vector3 RicoSpot => P(5.4f, 0, 16.2f);

        static readonly string[] ClubBodies = { "Casual2_Female", "Casual2_Male", "Casual3_Female", "Casual3_Male", "Casual_Male", "Suit_Female", "Casual_Bald", "Suit_Male" };

        IEnumerator ClubSteps()
        {
            var dark = Shapes.Mat(Shapes.Hex("#0F0D14"), 0.3f);
            var gold = Shapes.Mat(Shapes.Hex("#D4AF37"), 0.85f);
            var chrome = Shapes.Mat(Shapes.Hex("#C9CED8"), 0.95f);
            StripGlow = new Material(Shapes.Glow(Shapes.Hex("#C13BFF")));

            Enclose(new Town.RoomLook
            {
                Floor = "terrazzo", FloorHex = "#2A2434", Wall = "plaster", WallHex = "#3A2C4E", Back = "slabs", BackHex = "#2A2338", Dado = "panel", DadoHex = "#1E1829", DadoH = 1.2f, Trim = "#54406E", Frame = "#141218",
                Ceil = "truss", CeilHex = "#26222E", H = 4.7f, Lamp = "none", View = null, Power = 0, Decor = Furnish("#4A3226", "#2A2236", "#C13BFF", "#C9C2D6", "#4B2F6B", "#B8924A", false, 0)
            }, 0, W, Doorway(2, 2.2f), Doorway(3, 3.0f), Doorway(0, 3.2f));
            yield return null;
            Shapes.Box(root, P(W / 2, 3.7f, D - 0.02f), V(W, 0.06f, 0.06f), StripGlow, "Strip");
            foreach (var x in new[] { 0.02f, W - 0.02f }) Shapes.Box(root, P(x, 3.7f, D / 2), V(0.06f, 0.06f, D), StripGlow, "Strip");
            yield return null;
            foreach (var x in new[] { 0.02f, W - 0.02f }) Shapes.Box(root, P(x, 0.08f, D / 2), V(0.05f, 0.05f, D), Shapes.Glow(Shapes.Hex("#2EC5FF")), "Floor strip");

            yield return null;
            // The way out, on the left wall by the entrance.
            var door = Group("Exit door", V(0.05f, 0, 2.2f));
            Town.Fit.Door(door.transform, V(-0.05f, 0, 0), 270, "#17141D", true, "EXIT", "#1F9D5C");
            yield return null;
            Exit = MakeThing(door, "exit", "Way out", V(1.1f, 0, 2.2f), 270);
            Rug(V(1.5f, 0.012f, 2.2f), V(1.4f, 0.01f, 1.8f), "#6B1D2E");

            yield return null;
            ClubBar(dark, chrome);
            yield return null;
            ClubFloor(dark, chrome);
            yield return null;
            ClubDj(dark, chrome);
            yield return null;
            ClubVip(gold, dark);
            yield return null;
            ClubBack(dark);

            yield return null;
            // Dim purple house lights so the room never goes pitch black.
            foreach (var p in new[] { V(4, 3.3f, 4), V(22, 3.3f, 4), V(4, 3.3f, 14), V(22, 3.3f, 14), V(13, 3.3f, 9) })
            {
                yield return null;
                var l = new GameObject("House light").AddComponent<Light>();
                l.transform.SetParent(root, false);
                l.transform.position = O + p;
                l.type = LightType.Point; l.range = 11; l.intensity = 0.55f; l.color = Shapes.Hex("#9F7BFF"); l.shadows = LightShadows.None;
                HouseLights.Add(l);
            }

            yield return null;
            CrowdRoot = new GameObject("Crowd").transform;
            CrowdRoot.SetParent(root, false);
            for (var part = ClubCrowdSteps(); part.MoveNext();) yield return null;
        }

        // ---------- The bar ----------

        void ClubBar(Material dark, Material chrome)
        {
            // The bottle wall against the left wall, lit from behind.
            Put(new[] { "backBar" }, V(0.35f, 0, 10.5f), 90, V(9.2f, 2.95f, 0.66f), false);
            Town.Sign(P(0.56f, 3.25f, 10.5f), 90, "NOVA BAR", "#C13BFF", 2.6f, 0.45f, root);
            // The counter.
            Put(new[] { "longBar" }, V(3.2f, 0, 10.5f), 90, V(9.1f, 1.12f, 0.8f), false);
            Block(V(3.2f, 0, 10.5f), 0, V(1.0f, 1, 9.3f));
            Block(V(0.4f, 0, 10.5f), 0, V(0.8f, 1, 9.4f));   // the bottle wall; you can walk along behind the bar
            // Warm pendant lights over the bar.
            for (int i = 0; i < 3; i++)
            {
                var at = P(3.0f, 2.6f, 7.5f + i * 3);
                Shapes.Cylinder(root, at + Vector3.up * 0.55f, V(0.01f, 0.55f, 0.01f), dark, "Cord");
                Shapes.Ball(root, at, 0.22f, Shapes.Glow(Shapes.Hex("#FFC27A")), "Pendant");
                var l = new GameObject("Bar light").AddComponent<Light>();
                l.transform.SetParent(root, false); l.transform.position = at - Vector3.up * 0.3f;
                l.type = LightType.Point; l.range = 3.6f; l.intensity = 1.2f; l.color = Shapes.Hex("#FFB86B"); l.shadows = LightShadows.None;
            }
            // Stools.
            for (float z = 9.6f; z < 15f; z += 1.25f) Put(new[] { "stoolBar", "stoolBarSquare" }, V(4.05f, 0, z), 90, V(0.45f, 0.78f, 0.45f));
            var bar = Group("Bar thing", V(3.2f, 0, 10.5f));
            var box = bar.AddComponent<BoxCollider>(); box.center = V(0, 0.7f, 0); box.size = V(1.1f, 1.4f, 9.3f);
            Bar = MakeThing(bar, "bar", "Nova Bar", V(4.45f, 0, 7.6f), 270);
        }

        // ---------- The dance floor ----------

        void ClubFloor(Material dark, Material chrome)
        {
            foreach (var hex in new[] { "#FF2E88", "#7B2CFF", "#2EC5FF", "#16E0A0", "#FFB020", "#FF4D2E" })
                FloorColors.Add(new Material(Shapes.Glow(Shapes.Hex(hex))));
            Shapes.Box(root, P(13, 0.015f, 8), V(10.3f, 0.03f, 8.3f), Shapes.Mat(Shapes.Hex("#0A0A0E"), 0.6f), "Floor frame");
            for (int x = 0; x < 10; x++)
                for (int z = 0; z < 8; z++)
                {
                    var tile = Shapes.Box(root, P(8.5f + x, 0.03f, 4.5f + z), V(0.94f, 0.03f, 0.94f), FloorColors[(x + z) % FloorColors.Count], "Tile");
                    FloorTiles.Add(tile.GetComponent<Renderer>());
                    TileCells.Add(new Vector2Int(x, z));
                }
            var floor = Group("Dance floor", V(13, 0, 8));
            var box = floor.AddComponent<BoxCollider>(); box.center = V(0, 0.05f, 0); box.size = V(10, 0.1f, 8);
            Floor = MakeThing(floor, "floor", "Dance floor", V(13, 0, 5.2f), 0);

            // Truss with moving heads, a mirror ball in the middle.
            foreach (var z in new[] { 4f, 12f }) Put(new[] { "boxTruss" }, V(13, 3.76f, z), 0, V(12.3f, 0.28f, 0.28f), false);
            foreach (var x in new[] { 7f, 19f }) Put(new[] { "boxTruss" }, V(x, 3.76f, 8), 90, V(8.0f, 0.28f, 0.28f), false);
            foreach (var x in new[] { 7f, 19f }) foreach (var z in new[] { 4f, 12f }) Put(new[] { "trussPost" }, V(x, 0, z), 0, V(0.26f, 3.8f, 0.26f), false);
            string[] beam = { "#FF2E88", "#2EC5FF", "#7B2CFF", "#16E0A0" };
            int i = 0;
            foreach (var p in new[] { V(9, 3.75f, 4), V(17, 3.75f, 4), V(9, 3.75f, 12), V(17, 3.75f, 12) })
            {
                Shapes.Box(root, P(p.x, p.y + 0.05f, p.z), V(0.35f, 0.3f, 0.35f), dark, "Moving head");
                var l = new GameObject("Moving light").AddComponent<Light>();
                l.transform.SetParent(root, false); l.transform.position = O + p;
                l.type = LightType.Spot; l.spotAngle = 38; l.range = 9; l.intensity = 3.2f; l.color = Shapes.Hex(beam[i++]); l.shadows = LightShadows.None;
                l.transform.rotation = Quaternion.LookRotation(Vector3.down);
                MovingLights.Add(l);
            }
            var rod = Shapes.Cylinder(root, P(13, 3.85f, 8), V(0.015f, 0.2f, 0.015f), chrome, "Rod");
            var ball = Shapes.Ball(root, P(13, 3.45f, 8), 0.5f, Shapes.Mat(Shapes.Hex("#E8ECF5"), 1f), "Mirror ball");
            MirrorBall = ball.transform;
            for (int k = 0; k < 14; k++)
            {
                var dir = Quaternion.Euler(Random.Range(-60f, 60f), k * 26, 0) * Vector3.forward;
                Shapes.Box(ball.transform, dir * 0.5f, V(0.12f, 0.12f, 0.02f), Shapes.Glow(Color.white), "Glint").transform.localRotation = Quaternion.LookRotation(dir);
            }
            // High tables between the bar and the floor.
            foreach (var z in new[] { 13.2f, 15.8f })
            {
                Put(new[] { "highTable" }, V(6.2f, 0, z), 0, V(0.75f, 1.08f, 0.75f), false);
                Block(V(6.2f, 0, z), 0, V(0.7f, 1, 0.7f));
            }
        }

        // ---------- DJ booth and LED wall ----------

        void ClubDj(Material dark, Material chrome)
        {
            // Glowing riser under the booth.
            Shapes.Box(root, P(13, 0.012f, 15.9f), V(7, 0.02f, 3.4f), Shapes.Mat(Shapes.Hex("#231A33"), 0.4f), "Booth floor");
            Shapes.Box(root, P(13, 0.03f, 14.2f), V(7, 0.02f, 0.06f), Shapes.Glow(Shapes.Hex("#2EC5FF")), "Edge");
            DeckGlow = new Material(Shapes.Glow(Shapes.Hex("#7B2CFF")));
            var booth = Group("DJ booth", V(13, 0, 14.7f));
            Put(new[] { "djDesk" }, V(13, 0, 14.7f), 180, V(3.6f, 1.1f, 0.9f), false);
            Shapes.Box(booth.transform, V(0, 0.55f, -0.46f), V(3.4f, 0.8f, 0.02f), DeckGlow, "Booth front");
            Town.Sign(booth.transform.position + V(0, 0.6f, -0.49f), 180, "NOVA", "#120E1A", 1.6f, 0.42f, root);
            Block(V(13, 0, 14.7f), 0, V(3.7f, 1, 1.0f));
            var bx = booth.AddComponent<BoxCollider>(); bx.center = V(0, 0.7f, 0); bx.size = V(3.7f, 1.4f, 1.0f);
            Decks = MakeThing(booth, "decks", "DJ booth", V(13, 0, 13.6f), 0);
            // Speaker stacks.
            foreach (var x in new[] { 9.2f, 16.8f })
            {
                Put(new[] { "speakerStack" }, V(x, 0, 15.4f), 180, V(1.3f, 2.7f, 1.0f), false);
                Block(V(x, 0, 15.4f), 0, V(1.3f, 1, 1.0f));
            }
            // LED wall: ten panels that ripple with the music.
            for (int p = 0; p < 10; p++)
            {
                var m = new Material(Shapes.Glow(Shapes.Hex("#7B2CFF")));
                WallPanels.Add(m);
                Shapes.Box(root, P(8.5f + p, 2.05f, D - 0.04f), V(0.96f, 2.7f, 0.04f), m, "LED panel");
            }
            Shapes.Box(root, P(13, 2.05f, D - 0.02f), V(10.3f, 2.9f, 0.02f), dark, "LED frame");
            // Lasers fanning out from above the booth.
            string[] laser = { "#16E0A0", "#FF2E88", "#16E0A0", "#2EC5FF", "#FF2E88", "#16E0A0" };
            for (int k = 0; k < 6; k++)
            {
                var pivot = new GameObject("Laser").transform;
                pivot.SetParent(root, false);
                pivot.position = P(13, 3.5f, 16.4f);
                Shapes.Box(pivot, V(0, 0, 5.5f), V(0.025f, 0.025f, 11f), Shapes.Glow(Shapes.Hex(laser[k])), "Beam");
                Lasers.Add(pivot);
            }
        }

        // ---------- VIP lounge ----------

        void ClubVip(Material gold, Material dark)
        {
            Look.Ground(root, new Rect(O.x + 20.2f, O.z + 5.8f, 5.8f, 11.6f), 0.012f, Look.Carpet("#4A2F6B"), "VIP carpet");
            Town.Sign(P(W - 0.05f, 3.1f, 11.6f), 270, "VIP", "#D4AF37", 1.6f, 0.5f, root);
            // Rope line with a gap to walk in.
            float[] posts = { 6.2f, 8.4f, 10.6f, 13.2f, 15.4f, 17.4f };
            for (int i = 0; i + 1 < posts.Length; i++)
            {
                if (i == 2) continue;   // the way in
                Put(new[] { "ropeLine" }, V(19.9f, 0, (posts[i] + posts[i + 1]) / 2), 90, V(posts[i + 1] - posts[i], 1.0f, 0.3f), false);
                for (float z = posts[i]; z < posts[i + 1]; z += 0.5f) Grid.Block(HouseGrid.ToCell(P(19.9f, 0, z)));
            }
            // Three booths on the right wall with low tables, bottles on ice.
            foreach (var z in new[] { 8.2f, 12.0f, 15.8f })
            {
                Put(new[] { "loungeSofaLong", "loungeSofa", "loungeDesignSofa" }, V(25.2f, 0, z), 270, V(1.0f, 0.85f, 2.6f));
                Put(new[] { "tableCoffeeGlass", "tableCoffee" }, V(23.4f, 0, z), 90, V(0.7f, 0.42f, 1.3f));
                Put(new[] { "bottleService" }, V(23.4f, 0.42f, z), 0, V(0.5f, 0.5f, 0.6f), false);
                var lamp = new GameObject("VIP light").AddComponent<Light>();
                lamp.transform.SetParent(root, false); lamp.transform.position = P(24, 2.2f, z);
                lamp.type = LightType.Point; lamp.range = 3.5f; lamp.intensity = 1.0f; lamp.color = Shapes.Hex("#E8B85C"); lamp.shadows = LightShadows.None;
            }
            var vip = Group("VIP booth", V(25.2f, 0, 12.0f));
            var vb = vip.AddComponent<BoxCollider>(); vb.center = V(0, 0.5f, 0); vb.size = V(1.1f, 1.0f, 2.6f);
            Vip = MakeThing(vip, "vip", "VIP booth", V(24.3f, 0, 12.0f), 90);
            Vip.Seat = P(25.0f, 0, 12.0f); Vip.SeatYaw = 270; Vip.SeatHeight = 0.42f;
        }

        // ---------- Restrooms and the office ----------

        void ClubBack(Material dark)
        {
            var rr = Group("Restrooms", V(W - 0.06f, 0, 3.0f));
            Town.Fit.Door(rr.transform, V(0.06f, 0, 0), 90, "#2A2433", false, "RESTROOMS", "#2D5BA8");
            Restroom2 = MakeThing(rr, "restroom", "Restrooms", V(W - 1.0f, 0, 3.0f), 90);
            var of = Group("Office door", V(3.2f, 0, D - 0.06f));
            Town.Fit.Door(of.transform, V(0, 0, 0.06f), 0, "#2A2433", false, "OFFICE", "#8A6A24");
            Shapes.Box(of.transform, V(0, 2.35f, -0.06f), V(0.9f, 0.18f, 0.03f), Shapes.Glow(Shapes.Hex("#FFB020")), "Sign");
            Office = MakeThing(of, "office", "Club office", V(3.2f, 0, D - 1.1f), 0);
        }

        // ---------- People ----------

        Avatar Clubber(int k, Vector3 local, float yaw, bool sitting = false, float seat = 0.42f, Transform parent = null)
        {
            var rng = new System.Random(k * 7919 + 13);
            string body = ClubBodies[rng.Next(ClubBodies.Length)];
            int top = new[] { 1, 0, 6, 3, 7, 10, 11, 5, 2 }[rng.Next(9)];
            var a = Avatar.Spawn(parent ?? CrowdRoot, body, rng.Next(6), rng.Next(8), top, rng.Next(8), "Clubber " + k);
            var at = O + local;
            a.transform.position = sitting ? at + Vector3.up * (seat + Sim.SitLift) : at;
            a.transform.rotation = Quaternion.Euler(0, yaw, 0);
            if (sitting) a.Freeze("sitdown"); else a.Play("idle");
            return a;
        }

        static void Drink(Avatar a, string color = "#FFC86B")
        {
            Transform fist = null;
            foreach (var b in a.GetComponentsInChildren<Transform>()) if (b.name == "Fist.R") { fist = b; break; }
            if (fist == null) return;
            var g = Shapes.Cylinder(null, fist.position, new Vector3(0.045f, 0.07f, 0.045f), Shapes.Mat(Shapes.Hex(color), 0.95f), "Drink");
            g.transform.rotation = Quaternion.identity;
            g.transform.SetParent(fist, true);
            g.transform.position = fist.position + a.transform.forward * 0.04f + Vector3.up * 0.04f;
            var c = g.GetComponent<Collider>(); if (c != null) Object.Destroy(c);
        }

        Groove Moves(Avatar a, Groove.Mode mode, int style, float energy = 1)
        {
            var g = a.gameObject.AddComponent<Groove>();
            g.Now = mode; g.Style = style; g.Energy = energy;
            return g;
        }

        IEnumerator ClubCrowdSteps()
        {
            var rng = new System.Random(31);
            // The dance floor: a loose crowd facing the booth, some in pairs facing each other.
            var spots = new List<Vector3>();
            for (int x = 0; x < 5; x++)
                for (int z = 0; z < 4; z++)
                {
                yield return null;
                    var p = V(9.1f + x * 1.95f + (float)rng.NextDouble() * 0.7f - 0.35f, 0, 5.0f + z * 1.85f + (float)rng.NextDouble() * 0.6f - 0.3f);
                    if (Vector3.Distance(p, V(13, 0, 5.2f)) < 1.3f) continue;   // keep your spot open
                    spots.Add(p);
                }
            yield return null;
            // Shuffle so the floor fills evenly as the night goes on.
            for (int i = spots.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); var t = spots[i]; spots[i] = spots[j]; spots[j] = t; }
            yield return null;
            for (int i = 0; i < spots.Count; i++)
            {
                yield return null;
                float yaw = (float)rng.NextDouble() * 50 - 25;
                var a = Clubber(100 + i, spots[i], yaw);
                var g = Moves(a, Groove.Mode.Dance, rng.Next(6), 0.8f + (float)rng.NextDouble() * 0.45f);
                if (i % 5 == 3 && i > 0) { g.Face = a.transform.position + (Dancers[i - 1].transform.position - a.transform.position); }
                else g.Face = P(13, 0, 16);
                Dancers.Add(a);
                Stands(a, O + spots[i]);
            }
            yield return null;
            // A couple more dancing at the edge of the floor and in front of the booth.
            foreach (var p in new[] { V(8.0f, 0, 12.4f), V(18.2f, 0, 12.6f), V(11.0f, 0, 12.8f), V(15.2f, 0, 13.0f) })
            {
                yield return null;
                var a = Clubber(200 + Dancers.Count, p, 0);
                var g = Moves(a, Groove.Mode.Dance, rng.Next(6), 1.1f);
                g.Face = P(13, 0, 16);
                Dancers.Add(a);
                Stands(a, O + p);
            }

            yield return null;
            // Bar stools, and people standing at the near end of the bar.
            int k = 300;
            for (float z = 9.6f; z < 15f; z += 1.25f)
            {
                yield return null;
                if (Mathf.Abs(z - 12.1f) < 0.3f) continue;   // one stool free
                var a = Clubber(k++, V(4.05f, 0, z), 270, true, 0.72f);
                Moves(a, (k % 2 == 0) ? Groove.Mode.Sip : Groove.Mode.Chat, 0);
                Drink(a);
                Regulars.Add(a);
            }
            yield return null;
            foreach (var (p, yaw) in new[] { (V(4.5f, 0, 6.4f), 250f), (V(5.3f, 0, 6.9f), 200f) })
            {
                yield return null;
                var a = Clubber(k++, p, yaw);
                Moves(a, Groove.Mode.Sip, 0);
                Drink(a, "#8FD3FF");
                Regulars.Add(a);
                Stands(a, O + p);
            }
            yield return null;
            // Chatting at the high tables.
            foreach (var z in new[] { 13.2f, 15.8f })
            {
                yield return null;
                var a = Clubber(k++, V(5.4f, 0, z), 90);
                var b = Clubber(k++, V(7.0f, 0, z), 270);
                Moves(a, Groove.Mode.Chat, 0); Moves(b, Groove.Mode.Sip, 0);
                a.LookAt = b.transform.position + Vector3.up * 1.5f; b.LookAt = a.transform.position + Vector3.up * 1.5f;
                Drink(b, "#FF8FB1");
                Regulars.Add(a); Regulars.Add(b);
                Stands(a, O + V(5.4f, 0, z)); Stands(b, O + V(7.0f, 0, z));
            }
            yield return null;
            // VIP booths: two to a booth, laughing and drinking.
            foreach (var z in new[] { 8.2f, 15.8f })
                foreach (var dz in new[] { -0.75f, 0.75f })
                {
                yield return null;
                    var a = Clubber(k++, V(25.0f, 0, z + dz), 270, true, 0.42f);
                    Moves(a, dz < 0 ? Groove.Mode.Chat : Groove.Mode.Sip, 0);
                    Drink(a, "#FFE27A");
                    a.LookAt = P(25.0f, 1.4f, z - dz);
                    Regulars.Add(a);
                }
            yield return null;
            foreach (var dz in new[] { -0.9f, 0.9f })
            {
                yield return null;
                var a = Clubber(k++, V(25.0f, 0, 12.0f + dz), 270, true, 0.42f);
                Moves(a, Groove.Mode.Chat, 0);
                Drink(a, "#FFE27A");
                Regulars.Add(a);
            }
            yield return null;
            // People who move between the bar, the tables and the floor.
            var walkSpots = new List<Vector3> { P(5.0f, 0, 8.2f), P(8.4f, 0, 5.0f), P(12.0f, 0, 3.0f), P(17.8f, 0, 3.2f), P(7.6f, 0, 10.0f), P(18.6f, 0, 9.0f) };
            var walkDance = new List<bool> { false, true, true, true, true, true };
            for (int w = 0; w < 4; w++)
            {
                yield return null;
                var a = Clubber(k++, walkSpots[w] - O, 0);
                Moves(a, Groove.Mode.Off, 0);
                Drink(a, w % 2 == 0 ? "#FFC86B" : "#8FD3FF");
                var walker = a.gameObject.AddComponent<ClubWalker>();
                walker.Spots = walkSpots; walker.DanceAt = walkDance;
                Regulars.Add(a);
            }

            yield return null;
            // Staff: two bartenders, the DJ, the manager and security at the VIP rope.
            var nikki = Avatar.Spawn(root, "Casual3_Female", 2, 7, 1, 1, "Nikki");
            yield return null;
            nikki.transform.position = P(1.8f, 0, 8.0f); nikki.transform.rotation = Quaternion.Euler(0, 90, 0);
            nikki.Play("idle");
            var nc = nikki.gameObject.AddComponent<CapsuleCollider>(); nc.center = V(0, 0.8f, 0); nc.height = 1.6f; nc.radius = 0.35f;
            Nikki = MakeThing(nikki.gameObject, "nikki", "Nikki", V(4.45f, 0, 8.0f), 270);
            var tender = Avatar.Spawn(CrowdRoot, "Casual2_Male", 4, 0, 1, 1, "Bartender");
            yield return null;
            tender.transform.position = P(1.8f, 0, 13.0f); tender.transform.rotation = Quaternion.Euler(0, 90, 0);
            Moves(tender, Groove.Mode.Chat, 0);
            yield return null;
            Dj = Avatar.Spawn(root, "Casual2_Female", 3, 7, 6, 1, "DJ Kaia");
            yield return null;
            Dj.transform.position = DjSpot; Dj.transform.rotation = Quaternion.Euler(0, 180, 0);
            Moves(Dj, Groove.Mode.Dj, 0);
            yield return null;
            Dj.AutoLook = false;
            var rico = Avatar.Spawn(root, "Suit_Male", 2, 0, 1, 0, "Rico");
            yield return null;
            rico.transform.position = RicoSpot; rico.transform.rotation = Quaternion.Euler(0, 160, 0);
            rico.Play("idle");
            var rc = rico.gameObject.AddComponent<CapsuleCollider>(); rc.center = V(0, 0.8f, 0); rc.height = 1.6f; rc.radius = 0.35f;
            Rico = MakeThing(rico.gameObject, "rico", "Rico (manager)", V(5.4f, 0, 15.0f), 0);
            Grid.Block(HouseGrid.ToCell(RicoSpot));
            Bouncer = Avatar.Spawn(CrowdRoot, "Suit_Male", 4, 0, 1, 1, "Dre");
            yield return null;
            Bouncer.transform.position = P(19.3f, 0, 10.0f); Bouncer.transform.rotation = Quaternion.Euler(0, 230, 0);
            Bouncer.Play("idle");
            Stands(Bouncer, P(19.3f, 0, 10.0f));
        }
    }
}

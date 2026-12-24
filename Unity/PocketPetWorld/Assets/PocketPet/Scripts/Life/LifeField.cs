using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Eastgate Field, your own airfield, from a weedy grass strip to an international airport.
    /// Stage 0 is what's for sale: tall grass, a rusty hangar, a dead plane and a trailer. Buy it
    /// and it becomes Eastgate Airstrip (stage 1): the strip mowed and marked, the hangar fixed
    /// and your own Skylark out front. Pave it into Eastgate Regional (stage 2): a lit runway, a
    /// taxiway, a small terminal with turboprops at two stands, hangars and a tower. Then build
    /// Eastgate International (stage 3): a long runway for jets, a glass terminal with a pier of
    /// seven gates, a tall tower and a cargo hub, with airlines paying rent every day.
    /// You fly from your plane or from flight ops: scenic loops over Silver Bay, skydive drops,
    /// sunset charters in the twin, and after dark a run out over the ocean for Los Halcones.
    /// Every landing is yours to flare. Traffic lands and takes off while you're nearby.
    public partial class Life
    {
        static readonly (string name, string sign, string color, int price, string sub)[] FieldTiers =
        {
            ("Eastgate Field", "EASTGATE FIELD", "#6E5A40", 0, "An overgrown grass strip, a rusty hangar and a trailer for an office"),
            ("Eastgate Airstrip", "EASTGATE AIRSTRIP", "#2D6CDF", 0, "The strip mowed and marked, the hangar fixed, your own Skylark, a fuel tank and a windsock"),
            ("Eastgate Regional", "EASTGATE REGIONAL", "#1F4E8C", 1800000, "A paved, lit runway and taxiway, a small terminal with two turboprop stands, three hangars and a control tower"),
            ("Eastgate International", "EASTGATE INTERNATIONAL", "#12315E", 6500000, "A long runway for jets, a glass terminal with seven jet gates, a tall tower, a cargo hub, and airlines paying rent"),
        };
        static readonly Jet.Livery EastgateAir = new Jet.Livery { Name = "EASTGATE AIR", Tail = "#12315E", Stripe = "#2D6CDF", Engine = "#12315E", Text = "#12315E" };
        const int AirPage = 16;

        bool OwnField => E.Get("eastgate") != null;
        int FieldTier => OwnField ? Mathf.Clamp(Save.fieldTier, 1, 3) : 0;
        int fieldBuilt = -1;
        GameObject fieldRoot;
        Transform fieldPlane;
        Thing fieldPlaneThing;
        Vector3 fieldPark; float fieldParkYaw;
        readonly List<Rect> fieldSolids = new List<Rect>();
        bool fieldFlying, fieldGateFull;
        Coroutine fieldTraffic;
        GameObject fieldMover;
        float fieldNextTraffic;
        int fieldTrafficN;
        Text fieldHud;

        // Where things are at each stage.
        static float RunHalf(int t) => t >= 3 ? 16 : t == 2 ? 12 : 9;
        static float RunZ0(int t) => t >= 3 ? 664 : t == 2 ? 684 : 700;
        static float RunZ1(int t) => t >= 3 ? 1214 : t == 2 ? 1160 : 1030;
        static float TaxiX(int t) => t >= 3 ? 1690 : t == 2 ? 1698 : Town.FieldRunX - 15;

        void SetUpField()
        {
            if (OwnField && Save.fieldTier < 1) Save.fieldTier = 1;
            ApplyField();
        }

        void FieldTick()
        {
            if (Town == null) return;
            if (OwnField && Save.fieldTier < 1) Save.fieldTier = 1;
            if (fieldBuilt != FieldTier && !fieldFlying) ApplyField();
            // Arrivals and departures while you're around.
            if (FieldTier >= 2 && !fieldFlying && fieldTraffic == null && Time.time > fieldNextTraffic && Abroad.Here == null)
            {
                var me = InCar && MyCar != null ? MyCar.transform.position : You.transform.position;
                if ((new Vector2(me.x, me.z) - new Vector2(1680, 900)).magnitude < 1100) fieldTraffic = StartCoroutine(FieldTraffic());
            }
        }

        void FieldNewDay()
        {
            if (!OwnField || Save.fieldLeaseDay == Save.day) return;
            Save.fieldLeaseDay = Save.day;
            int t = FieldTier;
            int rent = t >= 3 ? 7 * 5500 + 8000 : t == 2 ? 2 * 2400 : 0;
            if (rent <= 0) return;
            Earn(rent, "Gate leases");
            Save.fieldEarned += rent;
            Notify("fieldrent" + Save.day, FieldTiers[t].name, (t >= 3 ? "Five airlines and the cargo hub paid their gate rent: $" : "The commuter airline paid rent for its two stands: $") + rent.ToString("N0") + ".", null, null, 5);
        }

        float FieldLift(BizState b, BizDef d)
        {
            if (d.Id != "eastgate") return 1;
            int t = FieldTier;
            float k = t >= 3 ? 12 : t == 2 ? 3.5f : 1;
            if (Has(b, 0)) k *= 1.15f;
            if (Has(b, 1)) k *= 1.2f;
            return k;
        }

        // ---------- Building each stage ----------

        void ApplyField()
        {
            if (Town == null) return;
            int t = FieldTier;
            fieldBuilt = t;
            Workplace.FieldTier = Mathf.Max(1, t);
            if (fieldTraffic != null) { StopCoroutine(fieldTraffic); fieldTraffic = null; }
            if (fieldMover != null) Destroy(fieldMover);
            fieldGateFull = false;
            if (fieldRoot != null) { foreach (var f in fieldRoot.GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh != null && f.sharedMesh.name == Kit.KitMesh) Destroy(f.sharedMesh); Destroy(fieldRoot); }
            if (fieldPlaneThing != null) Destroy(fieldPlaneThing.gameObject);
            foreach (var r in fieldSolids) { Town.Solids.Remove(r); while (Car.Solids.Remove(r)) { } }
            fieldSolids.Clear();
            fieldRoot = new GameObject(FieldTiers[t].name).transform.gameObject;
            var root = fieldRoot.transform; root.SetParent(Town.transform, false);
            var k = new Kit();
            FieldRunway(k, t);
            FieldWindsock(k, t);
            if (t <= 1) FieldStrip(k, root, t);
            else if (t == 2) FieldRegional(k, root);
            else FieldInternational(k, root);
            k.Build(root, "Field", true, true);
            // The front door at x 1640, the same at every stage.
            Shapes.Box(root, V3(1640, 1.1f, Town.FieldDoor.z - 0.06f), V3(1.6f, 2.2f, 0.08f), Shapes.Mat(Shapes.Hex(t == 0 ? "#6E5A40" : "#2E3640"), 0.5f), "Field door");
            Town.Sign(V3(1640, 2.6f, Town.FieldDoor.z - 0.12f), 180, t == 0 ? "OFFICE" : t <= 1 ? "PILOTS · OFFICE" : "TERMINAL", t == 0 ? "#6E5A40" : FieldTiers[t].color, 2.0f, 0.36f, root);
            // Your plane, and the spot you climb in from.
            if (t >= 1)
            {
                fieldPlane = FieldSkylark(root, fieldPark, fieldParkYaw, "#F4F5F7", "#2D6CDF", true);
                var side = Quaternion.Euler(0, fieldParkYaw, 0) * Vector3.left;
                var stand = fieldPark + side * 2.6f + Quaternion.Euler(0, fieldParkYaw, 0) * Vector3.forward * 0.6f;
                fieldPlaneThing = MtnSpot("fieldplane", "Your Skylark", stand, fieldParkYaw + 90, V3(2.4f, 2.4f, 2.4f));
                fieldPlaneThing.Add(new Act { Name = "Fly", Minutes = 0, Blocked = s => !OwnField ? "Not your plane" : fieldFlying ? "You're flying" : null, OnDone = l => l.FlyDial() });
                fieldPlaneThing.Add(new Act { Name = "Look her over", Minutes = 30, Anim = "pickup", Trains = Skill.Mechanic, Xp = 30, Line = "Oil, tires, control surfaces.", Blocked = s => !OwnField ? "Not your plane" : null, Done = "Ready to fly." });
            }
            else fieldPlane = null;
            Reach.Sort(root);     // it goes up while you play: without this, grass grows up through the floors and runways
        }

        void FieldSolid(Rect r) { Town.Solids.Add(r); Car.Solids.Add(r); fieldSolids.Add(r); }   // cars bump into it too, also when it goes up while you play
        void SolidBox(float x0, float z0, float x1, float z1) => FieldSolid(Rect.MinMaxRect(x0, z0, x1, z1));

        static Material FM(string hex, float shine = 0.35f) => Shapes.Mat(Shapes.Hex(hex), shine);
        static Material FG(string hex) => Shapes.Glow(Shapes.Hex(hex));

        void FieldRunway(Kit k, int t)
        {
            float x = Town.FieldRunX, h = RunHalf(t), z0 = RunZ0(t), z1 = RunZ1(t), mid = (z0 + z1) / 2, len = z1 - z0;
            var white = FM("#F2F2EC", 0.3f); var yellow = FM("#E8B931", 0.3f);
            if (t <= 1)
            {
                k.Ground(PocketPet.Surf.Get("grass", t == 0 ? "#7E8F54" : "#8DB86A", 1), Rect.MinMaxRect(x - h, z0, x + h, z1), 0.008f);
                var rng = new System.Random(41);
                if (t == 0)
                {
                    // Tall weeds all over it, and a broken fence of old tire markers.
                    var weed = FM("#6A7A3E", 0.1f); var weed2 = FM("#8E8A4A", 0.1f);
                    for (int i = 0; i < 260; i++) { float wx = x - h - 6 + (float)rng.NextDouble() * (h * 2 + 12), wz = z0 + (float)rng.NextDouble() * len; k.Cyl(i % 3 == 0 ? weed2 : weed, V3(wx, 0, wz), 0.3f + (float)rng.NextDouble() * 0.4f, 0.5f + (float)rng.NextDouble() * 0.7f, 5, false, 0.5f, 0.04f); }
                    for (float z = z0; z < z1; z += 60) if (rng.NextDouble() > 0.4) k.Cyl(FM("#9A9488", 0.2f), V3(x - h, 0, z), 0.35f, 0.25f, 8);
                }
                else
                {
                    // Mowed stripes, white tire markers down both sides, a big white bar at each end.
                    var light = PocketPet.Surf.Get("grass", "#9CC777", 1);
                    for (float z = z0; z < z1; z += 24) k.Ground(light, Rect.MinMaxRect(x - h, z, x + h, Mathf.Min(z + 12, z1)), 0.01f);
                    for (float z = z0; z <= z1; z += 30) foreach (int e in new[] { -1, 1 }) { k.Cyl(white, V3(x + e * h, 0, z), 0.4f, 0.3f, 10); k.Cyl(white, V3(x + e * h, 0.3f, z), 0.22f, 0.06f, 10); }
                    foreach (var z in new[] { z0 + 3, z1 - 3 }) k.Box(white, V3(x, 0.02f, z), V3(h * 2 - 2, 0.03f, 1.2f));
                }
                return;
            }
            // Asphalt, the edges, the centre line, piano keys, touchdown bars and the numbers.
            k.Ground(Look.Asphalt(), Rect.MinMaxRect(x - h, z0, x + h, z1), 0.012f);
            foreach (int e in new[] { -1, 1 }) k.Box(white, V3(x + e * (h - 0.7f), 0.02f, mid), V3(0.45f, 0.012f, len - 2));
            for (float z = z0 + 48; z < z1 - 48; z += 30) k.Box(white, V3(x, 0.02f, z), V3(0.6f, 0.012f, 15));
            foreach (int end in new[] { 0, 1 })
            {
                float zt = end == 0 ? z0 + 8 : z1 - 8, dir = end == 0 ? 1 : -1;
                int keys = t >= 3 ? 8 : 6;
                for (int i = 0; i < keys; i++) foreach (int e in new[] { -1, 1 }) k.Box(white, V3(x + e * (2.0f + i * (h - 3) / keys), 0.02f, zt), V3(1.0f, 0.012f, 12));
                for (int b = 1; b <= (t >= 3 ? 3 : 2); b++) foreach (int e in new[] { -1, 1 }) k.Box(white, V3(x + e * (h * 0.45f), 0.02f, zt + dir * (60 + b * 22)), V3(1.6f, 0.012f, 7));
                FieldNumber(k, white, V3(x, 0.022f, zt + dir * 24), end == 0 ? "36" : "18", end == 0 ? 0 : 180, 3.2f);
            }
            // Edge lights every 30 m, green at each threshold, and a row of approach lights at the south end.
            var edge = FG("#FFF1C9"); var green = FG("#3DDC97"); var red = FG("#FF4A3A");
            for (float z = z0 + 4; z <= z1 - 4; z += 30) foreach (int e in new[] { -1, 1 }) { k.Cyl(FM("#2E3338"), V3(x + e * (h + 1.2f), 0, z), 0.08f, 0.3f, 6); k.Dome(edge, V3(x + e * (h + 1.2f), 0.34f, z), 0.1f, 0.1f, 6, 3); }
            for (float dx = -h + 1; dx <= h - 1; dx += 2.4f) { k.Dome(green, V3(x + dx, 0.25f, z0 + 1), 0.11f, 0.11f, 6, 3); k.Dome(red, V3(x + dx, 0.25f, z1 - 1), 0.11f, 0.11f, 6, 3); }
            // The taxiway: asphalt, a yellow centre line, and links onto the runway.
            float tx = TaxiX(t), th = t >= 3 ? 6 : 5;
            float ta = t >= 3 ? 676 : 690, tb = t >= 3 ? 1200 : 1150;
            k.Ground(Look.Asphalt(), Rect.MinMaxRect(tx - th, ta, tx + th, tb), 0.011f);
            k.Box(yellow, V3(tx, 0.02f, (ta + tb) / 2), V3(0.3f, 0.012f, tb - ta));
            foreach (var z in t >= 3 ? new[] { 690f, 900f, 1110f, 1192f } : new[] { 700f, 920f, 1142f })
            {
                k.Ground(Look.Asphalt(), Rect.MinMaxRect(tx, z - th, x - h, z + th), 0.0115f);
                k.Box(yellow, V3((tx + x - h) / 2, 0.02f, z), V3(x - h - tx, 0.012f, 0.3f));
                k.Box(yellow, V3(x - h - 3, 0.021f, z), V3(0.3f, 0.012f, th * 2 - 0.6f));
                k.Box(yellow, V3(x - h - 3.6f, 0.021f, z), V3(0.3f, 0.012f, th * 2 - 0.6f));
            }
            for (float z = ta + 10; z < tb; z += 40) foreach (int e in new[] { -1, 1 }) k.Dome(FG("#3A8BFF"), V3(tx + e * (th + 0.8f), 0.25f, z), 0.1f, 0.1f, 6, 3);
        }

        /// Runway numbers painted flat on the asphalt, seven-segment style.
        static void FieldNumber(Kit k, Material m, Vector3 at, string text, float yaw, float size)
        {
            // Segments: a top, b top-right, c bottom-right, d bottom, e bottom-left, f top-left, g middle.
            string[] seg = { "abcdef", "bc", "abged", "abgcd", "fgbc", "afgcd", "afgedc", "abc", "abcdefg", "abcfgd" };
            var q = Quaternion.Euler(0, yaw, 0);
            float w = size, hgt = size * 2, bar = size * 0.24f;
            for (int i = 0; i < text.Length; i++)
            {
                int dgt = text[i] - '0'; if (dgt < 0 || dgt > 9) continue;
                float cx = (i - (text.Length - 1) / 2f) * (w + size * 0.6f);
                void S(float x, float z, bool horizontal) => k.Box(m, at + q * V3(cx + x, 0, z), horizontal ? V3(w, 0.012f, bar) : V3(bar, 0.012f, hgt / 2), yaw);
                foreach (char c in seg[dgt])
                    switch (c)
                    {
                        case 'a': S(0, hgt / 2, true); break;
                        case 'g': S(0, 0, true); break;
                        case 'd': S(0, -hgt / 2, true); break;
                        case 'b': S(w / 2, hgt / 4, false); break;
                        case 'c': S(w / 2, -hgt / 4, false); break;
                        case 'f': S(-w / 2, hgt / 4, false); break;
                        case 'e': S(-w / 2, -hgt / 4, false); break;
                    }
            }
        }

        void FieldWindsock(Kit k, int t)
        {
            var at = V3(1754, 0, t >= 2 ? 720 : 712);
            k.Cyl(FM("#D9DCE0", 0.6f), at, 0.07f, 6.0f, 8);
            k.Tube(FM("#E8742A", 0.2f), at + V3(0, 5.8f, 0), at + V3(2.6f, 5.5f, 0.6f), 0.42f, 10, false, 0.2f);
            for (int i = 1; i < 4; i++) { var a = at + V3(0, 5.8f, 0) + V3(2.6f, -0.3f, 0.6f) * (i / 4f); k.Ring(FM("#F2F2EC", 0.2f), a + V3(0, -0.04f, 0), 0.42f - i * 0.05f, 0.18f, 10); }
            FieldSolid(new Rect(at.x - 0.3f, at.z - 0.3f, 0.6f, 0.6f));
        }

        /// A hangar: corrugated walls on three sides, the front open with its doors rolled back, a low gable roof.
        void FieldHangar(Kit k, Transform root, float x0, float z0, float x1, float z1, bool rusty, string label, string labelColor)
        {
            var wall = PocketPet.Surf.Get("corrugated", rusty ? "#8E6A4A" : "#C9CED3", 1); var trim = FM(rusty ? "#5A4632" : "#2E3640");
            float h = 7.5f, w = x1 - x0, d = z1 - z0, cz = (z0 + z1) / 2;
            k.Box(wall, V3(x0 + 0.15f, h / 2, cz), V3(0.3f, h, d));
            k.Box(wall, V3((x0 + x1) / 2, h / 2, z0 + 0.15f), V3(w, h, 0.3f));
            k.Box(wall, V3((x0 + x1) / 2, h / 2, z1 - 0.15f), V3(w, h, 0.3f));
            // The front (east) side: the door panels stacked at both ends, a beam across the top.
            foreach (int e in new[] { -1, 1 }) k.Box(trim, V3(x1 - 0.2f, h / 2 - 0.4f, cz + e * (d / 2 - 2.2f)), V3(0.35f, h - 0.8f, 4.0f));
            k.Box(trim, V3(x1 - 0.2f, h - 0.4f, cz), V3(0.4f, 0.8f, d));
            k.Gable(PocketPet.Surf.Get("corrugated", rusty ? "#7A5A3A" : "#AEB4BA", 1), wall, V3((x0 + x1) / 2, h, cz), w + 0.6f, d + 0.6f, 2.0f, 90, 0.4f);
            k.Ground(Look.Concrete(0.4f), Rect.MinMaxRect(x0, z0, x1, z1), 0.02f);
            if (label != null) Town.Sign(V3(x1 + 0.05f, h + 0.6f, cz), 90, label, labelColor, Mathf.Min(d - 4, 14), 1.0f, root);
            FieldHangarInside(k, root, x0, z0, x1, z1, h, rusty);
            SolidBox(x0, z0, x0 + 0.4f, z1); SolidBox(x0, z0, x1, z0 + 0.4f); SolidBox(x0, z1 - 0.4f, x1, z1);
        }

        /// What makes it a hangar and not an empty box: steel frames, a painted floor, a workbench and
        /// tool wall along the back, shelves of parts, drums, an engine on a stand, lamps; and outside a
        /// plinth, gutters, a strip of windows, a side door and wall lamps.
        void FieldHangarInside(Kit k, Transform root, float x0, float z0, float x1, float z1, float h, bool rusty)
        {
            float w = x1 - x0, d = z1 - z0, cx = (x0 + x1) / 2, cz = (z0 + z1) / 2; var rng = new System.Random((int)(x0 + z0));
            var steel = FM(rusty ? "#6E5644" : "#7E8890", 0.45f); var dark = FM("#2A2F35", 0.4f); var red = FM(rusty ? "#7C3B30" : "#B8322A", 0.45f); var yellow = FM("#E3B01F", 0.35f); var wood = PocketPet.Surf.Get("timber", "#A47B4F", 1);
            var lamp = FG("#FFF3D8"); var glass = FM("#33475A", 0.9f); var white = FM("#E9ECEE", 0.35f); var plinth = PocketPet.Surf.Get("concrete", "#A9A59C", 1);
            // Frames every 6 m or so, with braces, and tubes across.
            int n = Mathf.Max(2, Mathf.RoundToInt(w / 6));
            for (int i = 0; i <= n; i++)
            {
                float x = Mathf.Lerp(x0 + 0.5f, x1 - 0.7f, i / (float)n);
                foreach (int e in new[] { -1, 1 }) { float z = cz + e * (d / 2 - 0.45f); k.Box(steel, V3(x, h / 2, z), V3(0.24f, h, 0.32f)); k.Tube(steel, V3(x, h - 1.7f, z), V3(x, h - 0.25f, z - e * 1.7f), 0.07f, 6); }
                k.Box(steel, V3(x, h - 0.2f, cz), V3(0.2f, 0.34f, d - 0.8f));
            }
            for (int i = 0; i < 3; i++) for (int j = 0; j < 2; j++)
            {
                var at = V3(x0 + w * (i + 0.6f) / 3.4f, h - 1.1f, cz + (j == 0 ? -1 : 1) * d * 0.22f);
                k.Cyl(dark, at + V3(0, 0.3f, 0), 0.03f, 0.6f, 6); k.Cyl(dark, at, 0.45f, 0.32f, 12, false, 0.5f, 0.12f); if (!rusty || (i + j) % 3 == 0) k.Cyl(lamp, at - V3(0, 0.03f, 0), 0.3f, 0.05f, 12);
            }
            // The floor: a yellow lane down the middle, and drips where planes have stood.
            foreach (int e in new[] { -1, 1 }) k.Box(yellow, V3(cx + 1.2f, 0.027f, cz + e * d * 0.3f), V3(w - 6, 0.006f, 0.14f));
            for (int i = 0; i < 7; i++) k.Cyl(dark, V3(cx + ((float)rng.NextDouble() - 0.5f) * w * 0.6f, 0.022f, cz + ((float)rng.NextDouble() - 0.5f) * d * 0.4f), 0.12f + (float)rng.NextDouble() * 0.3f, 0.006f, 12);
            // Along the back: the bench, a vise, a peg wall with tools over it, and two red tool chests.
            float bx = x0 + 1.1f; k.Box(wood, V3(bx, 0.93f, cz), V3(1.0f, 0.1f, 9)); for (int i = 0; i < 5; i++) foreach (float dx in new[] { -0.4f, 0.4f }) k.Box(dark, V3(bx + dx, 0.44f, cz - 4.3f + i * 2.15f), V3(0.09f, 0.88f, 0.09f)); k.Box(wood, V3(bx, 0.3f, cz), V3(0.85f, 0.06f, 8.8f));
            k.Box(FM("#C9A877", 0.15f), V3(x0 + 0.36f, 2.05f, cz), V3(0.06f, 1.5f, 8.6f));
            for (int i = 0; i < 26; i++) { float z = cz - 4 + i * 0.32f, l = 0.22f + (float)rng.NextDouble() * 0.45f; k.Box(i % 4 == 0 ? red : i % 4 == 1 ? yellow : dark, V3(x0 + 0.43f, 2.5f - l / 2, z), V3(0.05f, l, 0.06f)); k.Box(dark, V3(x0 + 0.43f, 2.5f - l, z), V3(0.055f, 0.08f, 0.13f)); }
            k.Box(dark, V3(bx + 0.2f, 1.1f, cz + 3.4f), V3(0.42f, 0.24f, 0.2f)); k.Box(white, V3(bx, 1.12f, cz - 2.6f), V3(0.5f, 0.28f, 0.7f)); k.Box(red, V3(bx, 1.08f, cz - 0.4f), V3(0.34f, 0.2f, 0.6f));
            foreach (int e in new[] { -1, 1 }) { var at = V3(x0 + 0.95f, 0, cz + e * 5.6f); k.Box(red, at + V3(0, 0.72f, 0), V3(0.7f, 1.2f, 1.1f)); for (int i = 0; i < 6; i++) k.Box(white, at + V3(0.36f, 0.26f + i * 0.19f, 0), V3(0.03f, 0.025f, 0.9f)); k.Box(dark, at + V3(0, 0.07f, 0), V3(0.6f, 0.12f, 1.0f)); }
            // Shelves of boxes and tins down the south wall, tires and drums down the north one.
            for (int s = 0; s < 2; s++)
            {
                float sx = x0 + w * 0.32f + s * 4.4f, sz = z0 + 1.0f; foreach (float dx in new[] { -1.8f, 1.8f }) foreach (float dz in new[] { -0.35f, 0.35f }) k.Box(steel, V3(sx + dx, 1.3f, sz + dz), V3(0.07f, 2.6f, 0.07f));
                for (int l = 0; l < 4; l++) { float y = 0.25f + l * 0.72f; k.Box(steel, V3(sx, y, sz), V3(3.7f, 0.05f, 0.76f)); for (int i = 0; i < 5; i++) { float bh = 0.22f + (float)rng.NextDouble() * 0.32f; if ((i + l + s) % 4 == 3) k.Cyl(i % 2 == 0 ? red : white, V3(sx - 1.45f + i * 0.72f, y + 0.03f, sz), 0.16f, bh, 10); else k.Box(i % 3 == 0 ? FM("#B08A5B", 0.1f) : i % 3 == 1 ? FM("#8E9CA8", 0.2f) : wood, V3(sx - 1.45f + i * 0.72f, y + 0.03f + bh / 2, sz), V3(0.5f, bh, 0.5f)); } }
            }
            for (int i = 0; i < 4; i++) for (int l = 0; l < 3 - i / 2; l++) k.Cyl(FM("#1C1D1F", 0.2f), V3(x0 + w * 0.3f + i * 0.9f, l * 0.24f, z1 - 1.0f), 0.4f, 0.22f, 14);
            for (int i = 0; i < 5; i++) { var at = V3(x0 + w * 0.56f + i * 0.72f, 0, z1 - 0.95f - i % 2 * 0.3f); k.Cyl(i % 3 == 0 ? yellow : i % 3 == 1 ? FM("#2D5F8A", 0.4f) : red, at, 0.29f, 0.88f, 14); foreach (float y in new[] { 0.28f, 0.58f }) k.Cyl(dark, at + V3(0, y, 0), 0.3f, 0.03f, 14, false); }
            // An engine on a stand, and a step ladder.
            var en = V3(x0 + 5.4f, 0, cz + d * 0.18f); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) k.Tube(yellow, en + V3(a * 0.55f, 0.06f, b * 0.45f), en + V3(a * 0.25f, 0.95f, b * 0.2f), 0.045f, 6); k.Box(steel, en + V3(0, 1.15f, 0), V3(0.95f, 0.42f, 0.42f)); foreach (int b in new[] { -1, 1 }) for (int i = 0; i < 2; i++) { k.Box(dark, en + V3(-0.22f + i * 0.44f, 1.18f, b * 0.42f), V3(0.3f, 0.26f, 0.42f)); k.Tube(steel, en + V3(-0.22f + i * 0.44f, 1.02f, b * 0.4f), en + V3(-0.5f, 0.85f, b * 0.25f), 0.04f, 6); } k.Cyl(dark, en + V3(0, 1.36f, 0), 0.16f, 0.16f, 12);
            var la = V3(x0 + 6.4f, 0, cz - d * 0.24f); foreach (int e in new[] { -1, 1 }) { k.Tube(yellow, la + V3(-0.6f, 0, e * 0.34f), la + V3(0, 2.1f, e * 0.24f), 0.035f, 6); k.Tube(yellow, la + V3(0.6f, 0, e * 0.34f), la + V3(0, 2.1f, e * 0.24f), 0.035f, 6); } for (int i = 1; i < 7; i++) k.Box(dark, la + V3(-0.6f + i * 0.09f, i * 0.3f, 0), V3(0.14f, 0.03f, 0.6f - i * 0.02f));
            SolidBox(x0 + 0.4f, cz - 6.3f, x0 + 1.7f, cz + 6.3f); SolidBox(x0 + w * 0.32f - 1.9f, z0 + 0.4f, x0 + w * 0.32f + 6.3f, z0 + 1.5f); SolidBox(x0 + w * 0.3f - 0.4f, z1 - 1.6f, x0 + w * 0.56f + 3.3f, z1 - 0.4f); FieldSolid(new Rect(en.x - 0.6f, en.z - 0.6f, 1.2f, 1.2f)); FieldSolid(new Rect(la.x - 0.6f, la.z - 0.4f, 1.2f, 0.8f));
            // Outside: plinth, gutters and downpipes, high windows, a side door with a lamp.
            foreach (int e in new[] { -1, 1 })
            {
                float z = cz + e * (d / 2 + 0.02f); k.Box(plinth, V3(cx, 0.3f, z), V3(w + 0.1f, 0.6f, 0.12f)); k.Box(dark, V3(cx, h - 0.02f, z + e * 0.3f), V3(w + 0.5f, 0.16f, 0.2f)); foreach (float dx in new[] { -w / 2 + 0.4f, w / 2 - 0.6f }) k.Cyl(dark, V3(cx + dx, 0.1f, z + e * 0.14f), 0.07f, h - 0.2f, 8);
                int m = Mathf.Max(2, Mathf.RoundToInt(w / 5)); for (int i = 0; i < m; i++) { float x = x0 + w * (i + 0.5f) / m; k.Box(white, V3(x, h - 2.0f, z), V3(2.7f, 1.3f, 0.07f)); k.Box(glass, V3(x, h - 2.0f, z + e * 0.03f), V3(2.5f, 1.1f, 0.06f)); foreach (float dx in new[] { -0.42f, 0.42f }) k.Box(white, V3(x + dx, h - 2.0f, z + e * 0.05f), V3(0.06f, 1.1f, 0.05f)); }
                float px = x1 - 4.5f; k.Box(white, V3(px, 1.12f, z + e * 0.05f), V3(1.24f, 2.24f, 0.06f)); k.Box(rusty ? wood : FM("#2D6CDF", 0.4f), V3(px, 1.07f, z + e * 0.08f), V3(1.02f, 2.1f, 0.05f)); k.Cyl(steel, V3(px + 0.38f, 1.05f, z + e * 0.13f), 0.04f, 0.06f, 8); k.Box(dark, V3(px, 2.75f, z + e * 0.2f), V3(0.3f, 0.16f, 0.4f)); k.Box(lamp, V3(px, 2.65f, z + e * 0.24f), V3(0.22f, 0.05f, 0.26f));
            }
            k.Box(plinth, V3(x0 - 0.02f, 0.3f, cz), V3(0.12f, 0.6f, d));
        }

        void FieldTank(Kit k, Transform root, Vector3 at, string label, string band)
        {
            k.Cyl(FM("#EEF0F2", 0.5f), at + V3(0, 0.5f, 0), 1.6f, 3.6f, 16);
            k.Cyl(FM(band, 0.4f), at + V3(0, 2.6f, 0), 1.62f, 0.5f, 16, false);
            k.Box(FM("#5A6068"), at + V3(0, 0.25f, 0), V3(3.6f, 0.5f, 2.4f));
            Town.Sign(at + V3(0, 3.2f, -1.66f), 180, label, band, 2.6f, 0.4f, root);
            FieldSolid(new Rect(at.x - 1.8f, at.z - 1.8f, 3.6f, 3.6f));
        }

        void FieldTower(Kit k, Transform root, Vector3 at, float height, float cab, string color)
        {
            var conc = PocketPet.Surf.Get("concrete", "#D9D6CF", 1); var glass = Shapes.Mat(new Color(0.42f, 0.62f, 0.72f, 0.75f), 0.95f); var dark = FM("#2E3640", 0.5f);
            k.Cyl(conc, at, cab * 0.42f, height, 16);
            k.Cyl(dark, at + V3(0, height, 0), cab * 1.05f, 0.5f, 16);
            k.Cyl(glass, at + V3(0, height + 0.5f, 0), cab, 3.2f, 16, false, 0.5f, cab * 1.12f);
            k.Cyl(dark, at + V3(0, height + 3.7f, 0), cab * 1.2f, 0.5f, 16);
            k.Cyl(FM(color, 0.4f), at + V3(0, height + 4.2f, 0), cab * 0.7f, 0.9f, 16);
            k.Cyl(FM("#C9CED3", 0.7f), at + V3(0, height + 5.1f, 0), 0.08f, 4.0f, 6);
            k.Dome(FG("#FF3B30"), at + V3(0, height + 9.2f, 0), 0.4f, 0.4f, 8, 3);
            k.Box(FM("#1E2A3A", 0.3f), at + V3(cab * 0.43f, 1.2f, 0), V3(0.1f, 2.4f, 1.4f), 90);
            FieldSolid(new Rect(at.x - cab * 0.45f, at.z - cab * 0.45f, cab * 0.9f, cab * 0.9f));
        }

        void FieldStrip(Kit k, Transform root, int t)
        {
            bool old = t == 0;
            // The trailer office on blocks, its door at x 1640 on the road side.
            var siding = PocketPet.Surf.Get("corrugated", old ? "#B7A98A" : "#E9ECEF", 1);
            float x0 = 1626, x1 = 1654, z0 = Town.FieldDoor.z, z1 = z0 + 8;
            k.Box(FM("#5A5650"), V3((x0 + x1) / 2, 0.3f, (z0 + z1) / 2), V3(x1 - x0 - 0.6f, 0.6f, z1 - z0 - 0.6f));
            k.Box(siding, V3((x0 + x1) / 2, 2.0f, (z0 + z1) / 2), V3(x1 - x0, 2.8f, z1 - z0));
            k.Box(FM(old ? "#8A7A5A" : "#2D6CDF", 0.3f), V3((x0 + x1) / 2, 1.05f, z0 - 0.02f), V3(x1 - x0, 0.25f, 0.05f));
            k.Box(FM("#9EA3A8"), V3((x0 + x1) / 2, 3.5f, (z0 + z1) / 2), V3(x1 - x0 + 0.4f, 0.2f, z1 - z0 + 0.4f));
            for (int i = 0; i < 5; i++) { float wx = x0 + 3 + i * 5.6f; if (Mathf.Abs(wx - 1640) < 2) continue; k.Box(FM("#1E2A3A", 0.9f), V3(wx, 2.2f, z0 - 0.04f), V3(1.6f, 1.0f, 0.05f)); k.Box(FM("#F4F5F6"), V3(wx, 2.2f, z0 - 0.06f), V3(1.8f, 1.2f, 0.02f)); }
            for (int s = 0; s < 3; s++) k.Box(PocketPet.Surf.Get("timber", "#8A6B4A", 1), V3(1640, 0.1f + s * 0.2f, z0 - 1.2f + s * 0.35f), V3(1.8f, 0.2f, 1.0f - s * 0.3f));
            Town.Sign(V3((x0 + x1) / 2, 4.4f, z0 + 0.2f), 180, FieldTiers[t].sign, FieldTiers[t].color, 10, 0.9f, root);
            if (old) Town.Sign(V3(1650, 1.9f, z0 - 0.2f), 180, "FOR SALE · ASK INSIDE", "#B3261E", 3.4f, 0.5f, root);
            SolidBox(x0, z0, x1, z1);
            // The hangar beside it, opening onto a gravel lane out to the strip.
            FieldHangar(k, root, 1598, 696, 1634, 728, old, old ? null : "HANGAR 1", "#2D6CDF");
            k.Ground(PocketPet.Surf.Get("gravel", "#A79D8C", 1), Rect.MinMaxRect(1634, 704, Town.FieldRunX - RunHalf(t), 724), 0.009f);
            FieldTank(k, root, V3(1668, 0, 690), "AVGAS", old ? "#8A7A5A" : "#2D6CDF");
            // Your plane out front, or a dead one sitting in the weeds.
            fieldPark = V3(1664, 0, 714); fieldParkYaw = 90;
            if (old)
            {
                var wreck = FieldSkylark(root, V3(1660, 0, 716), 74, "#B8B2A4", "#8A5A3A", false);
                wreck.localRotation = Quaternion.Euler(0, 74, 4);
                foreach (var r in wreck.GetComponentsInChildren<Renderer>()) if (r.name == "Prop") r.transform.localRotation = Quaternion.Euler(0, 0, 63);
                FieldSolid(new Rect(1655, 711, 10, 10));
            }
            else FieldSolid(new Rect(fieldPark.x - 4, fieldPark.z - 1.2f, 8, 2.4f));
            // Tie-down rings and a little picnic table where the pilots wait.
            if (!old) for (int i = 0; i < 4; i++) k.Ring(FM("#E8B931"), V3(1690, 0.02f, 690 + i * 12), 1.6f, 0.03f, 16);
        }

        void FieldRegional(Kit k, Transform root)
        {
            // The terminal: one storey, glass on both long sides, a canopy over the doors.
            float x0 = 1600, x1 = 1680, z0 = Town.FieldDoor.z, z1 = z0 + 28;
            var glass = Shapes.Mat(new Color(0.5f, 0.68f, 0.78f, 0.8f), 0.95f); var frame = FM("#2E3640", 0.5f); var white = PocketPet.Surf.Get("stucco", "#EEF0F2", 1); var navy = FM("#1F4E8C", 0.4f);
            k.Box(white, V3((x0 + x1) / 2, 2.9f, (z0 + z1) / 2), V3(x1 - x0, 5.8f, z1 - z0 - 0.4f));
            foreach (var zz in new[] { z0, z1 })
            {
                k.Box(glass, V3((x0 + x1) / 2, 2.4f, zz + (zz == z0 ? -0.05f : 0.05f)), V3(x1 - x0 - 4, 3.8f, 0.05f));
                for (float x = x0 + 2; x <= x1 - 2; x += 3.2f) k.Box(frame, V3(x, 2.4f, zz + (zz == z0 ? -0.08f : 0.08f)), V3(0.12f, 3.8f, 0.12f));
            }
            k.Box(navy, V3((x0 + x1) / 2, 5.6f, (z0 + z1) / 2), V3(x1 - x0 + 0.6f, 0.6f, z1 - z0 + 0.6f));
            k.Box(FM("#DADDE0", 0.4f), V3(1640, 3.7f, z0 - 3.2f), V3(14, 0.3f, 6.4f));
            k.Box(FG("#F4F8FF"), V3(1640, 3.54f, z0 - 3.2f), V3(13, 0.02f, 5.8f));
            foreach (int e in new[] { -1, 1 }) { k.Cyl(frame, V3(1640 + e * 6.4f, 0, z0 - 6.0f), 0.16f, 3.7f, 10); FieldSolid(new Rect(1640 + e * 6.4f - 0.3f, z0 - 6.3f, 0.6f, 0.6f)); }
            Town.Sign(V3(1640, 6.6f, z0 - 0.35f), 180, "EASTGATE REGIONAL", "#1F4E8C", 18, 1.4f, root);
            Town.Sign(V3(1640, 6.6f, z1 + 0.35f), 0, "EASTGATE REGIONAL", "#1F4E8C", 18, 1.4f, root);
            SolidBox(x0, z0, x1, z1);
            // The apron behind it, two turboprop stands (one waits for the next arrival), and the jet bridge-less walk out.
            k.Ground(Look.Concrete(0.35f), Rect.MinMaxRect(1598, z1, 1693, 792), 0.013f);
            for (int i = 0; i < 2; i++) { float sx = 1622 + i * 44; k.Box(FM("#E8B931"), V3(sx, 0.025f, 760), V3(0.3f, 0.012f, 34)); k.Box(FM("#E8B931"), V3(sx, 0.025f, 744), V3(10, 0.012f, 0.3f)); Town.Sign(V3(sx, 0.9f, z1 + 2.4f), 180, "STAND " + (i + 1), "#1F4E8C", 2.0f, 0.5f, root); k.Box(FM("#2E3640"), V3(sx, 0.45f, z1 + 2.4f), V3(0.2f, 0.9f, 0.2f)); }
            FieldTwin(root, V3(1622, 0, 748), 180, "#F4F5F7", "#1F4E8C", false);
            FieldSolid(new Rect(1613, 740, 18, 16));
            // Three hangars down the west side, your Skylark out front of the first.
            for (int i = 0; i < 3; i++) FieldHangar(k, root, 1590, 806 + i * 33, 1638, 836 + i * 33, false, "HANGAR " + (i + 1), "#1F4E8C");
            k.Ground(Look.Concrete(0.35f), Rect.MinMaxRect(1638, 804, 1693, 905), 0.013f);
            fieldPark = V3(1662, 0, 822); fieldParkYaw = 90;
            FieldSolid(new Rect(fieldPark.x - 4, fieldPark.z - 1.2f, 8, 2.4f));
            // A second private plane in hangar 2's door.
            FieldSkylark(root, V3(1630, 0, 854), 90, "#F2E6C8", "#B3261E", false);
            FieldTower(k, root, V3(1610, 0, 932), 13, 3.6f, "#1F4E8C");
            FieldTank(k, root, V3(1662, 0, 930), "JET A", "#1F4E8C");
            FieldTank(k, root, V3(1670, 0, 930), "AVGAS", "#2D6CDF");
            // Parking out front.
            for (int i = 0; i < 8; i++) k.Box(FM("#F2F2EC"), V3(1602 + i * 3, 0.02f, 662), V3(0.14f, 0.012f, 5));
        }

        void FieldInternational(Kit k, Transform root)
        {
            var glass = Shapes.Mat(new Color(0.45f, 0.64f, 0.76f, 0.82f), 0.95f); var frame = FM("#2E3640", 0.5f); var white = PocketPet.Surf.Get("stucco", "#F4F5F6", 1); var navy = FM("#12315E", 0.4f); var steel = FM("#C9CED3", 0.7f);
            // The landside hall: two storeys of glass under a wing roof, a canopy along the drop-off.
            float x0 = 1586, x1 = 1692, z0 = Town.FieldDoor.z, z1 = z0 + 40;
            k.Box(white, V3((x0 + x1) / 2, 6.5f, (z0 + z1) / 2), V3(x1 - x0, 13, z1 - z0 - 0.4f));
            k.Box(glass, V3((x0 + x1) / 2, 6.0f, z0 - 0.05f), V3(x1 - x0 - 6, 10.6f, 0.05f));
            for (float x = x0 + 3; x <= x1 - 3; x += 4) k.Box(frame, V3(x, 6.0f, z0 - 0.1f), V3(0.16f, 10.6f, 0.16f));
            k.Box(frame, V3((x0 + x1) / 2, 6.2f, z0 - 0.1f), V3(x1 - x0 - 6, 0.24f, 0.2f));
            // The wing roof sweeps out over the front.
            k.Box(navy, V3((x0 + x1) / 2, 13.4f, (z0 + z1) / 2 - 3), V3(x1 - x0 + 6, 0.7f, z1 - z0 + 8));
            k.Box(FG("#F4F8FF"), V3((x0 + x1) / 2, 13.02f, z0 - 4.5f), V3(x1 - x0, 0.02f, 6.5f));
            for (int i = 0; i < 6; i++) { float x = x0 + 8 + i * 18; k.Cyl(steel, V3(x, 0, z0 - 6.6f), 0.3f, 13.2f, 12); FieldSolid(new Rect(x - 0.4f, z0 - 7.0f, 0.8f, 0.8f)); }
            k.Box(FM("#DADDE0", 0.4f), V3(1640, 4.4f, z0 - 4), V3(60, 0.35f, 8));
            Town.Sign(V3(1640, 15.6f, z0 - 7.1f), 180, "EASTGATE INTERNATIONAL", "#12315E", 34, 2.2f, root);
            Town.Sign(V3(1640, 5.2f, z0 - 8.1f), 180, "DEPARTURES  ·  ARRIVALS  ·  CARGO", "#12315E", 14, 0.7f, root);
            SolidBox(x0, z0, x1, z1);
            // The pier of seven gates, up the west side, and the jets at them.
            float px0 = 1584, px1 = 1606, pz1 = 1006;
            k.Box(white, V3((px0 + px1) / 2, 4.5f, (z1 + pz1) / 2), V3(px1 - px0, 9, pz1 - z1));
            k.Box(glass, V3(px1 + 0.05f, 4.6f, (z1 + pz1) / 2), V3(0.05f, 5.6f, pz1 - z1 - 4));
            k.Box(navy, V3((px0 + px1) / 2, 9.3f, (z1 + pz1) / 2), V3(px1 - px0 + 1, 0.6f, pz1 - z1 + 1));
            SolidBox(px0, z1, px1, pz1);
            Jet.Livery[] paints = { EastgateAir, Jet.MapleAir, Jet.Nordvind, EastgateAir, Jet.Skyline, Jet.AureliaAir, EastgateAir };
            k.Ground(Look.Concrete(0.35f), Rect.MinMaxRect(px1, z1, 1684, 1012), 0.013f);
            for (int i = 0; i < 7; i++)
            {
                float gz = 740 + i * 40;
                // Jet bridge out to the nose door, the gate number, and the stand lines.
                k.Box(steel, V3(px1 + 4.2f, 4.4f, gz - 4.2f), V3(8.4f, 2.6f, 2.6f));
                k.Box(frame, V3(px1 + 8.8f, 4.4f, gz - 4.2f), V3(1.2f, 2.8f, 2.8f));
                k.Cyl(frame, V3(px1 + 7.6f, 0, gz - 4.2f), 0.35f, 3.1f, 8);
                Town.Sign(V3(px1 + 0.1f, 7.6f, gz), 90, "GATE " + (i + 1), "#12315E", 3.2f, 0.8f, root);
                k.Box(FM("#E8B931"), V3(1640, 0.025f, gz), V3(56, 0.012f, 0.3f));
                k.Box(FM("#E8B931"), V3(px1 + 6, 0.025f, gz), V3(0.3f, 0.012f, 12));
                if (i == 3) continue;   // gate 4 waits for the next arrival
                Town.FarJet(k, V3(1630.3f, 0, gz), 270, paints[i]);
            }
            FieldSolid(new Rect(1612, 718, 40, 286));
            // The tower, the cargo hub with a freighter, a GA corner with your Skylark.
            FieldTower(k, root, V3(1600, 0, 1046), 30, 5.4f, "#12315E");
            float cx0 = 1586, cx1 = 1650, cz0 = 1074, cz1 = 1150;
            k.Box(PocketPet.Surf.Get("corrugated", "#C9CED3", 1), V3((cx0 + cx1) / 2, 5.5f, (cz0 + cz1) / 2), V3(cx1 - cx0, 11, cz1 - cz0));
            for (int i = 0; i < 4; i++) k.Box(frame, V3(cx1 + 0.05f, 3.2f, cz0 + 10 + i * 18), V3(0.1f, 6.4f, 9));
            Town.Sign(V3(cx1 + 0.15f, 9.0f, (cz0 + cz1) / 2), 90, "EASTGATE CARGO", "#12315E", 20, 1.5f, root);
            SolidBox(cx0, cz0, cx1, cz1);
            k.Ground(Look.Concrete(0.35f), Rect.MinMaxRect(1600, 1018, 1684, 1222), 0.013f);
            Town.FarJet(k, V3(1660, 0, 1192), 90, new Jet.Livery { Name = "EASTGATE CARGO", Body = "#F4F5F7", Tail = "#E8742A", Stripe = "#12315E", Engine = "#E8742A" });
            FieldSolid(new Rect(1640, 1174, 42, 36));
            for (int i = 0; i < 6; i++) k.Box(FM(i % 2 == 0 ? "#B3261E" : "#2D6CDF", 0.3f), V3(1658 + (i % 3) * 3.2f, 0.9f, 1160 - (i / 3) * 3.4f), V3(2.6f, 1.8f, 2.6f));
            fieldPark = V3(1664, 0, 1040); fieldParkYaw = 90;
            FieldSolid(new Rect(fieldPark.x - 4, fieldPark.z - 1.2f, 8, 2.4f));
            FieldHangar(k, root, 1612, 1018, 1646, 1066, false, "GA HANGAR", "#12315E");
            // Parking lot rows out front.
            for (int i = 0; i < 26; i++) k.Box(FM("#F2F2EC"), V3(1600 + i * 3, 0.02f, 660), V3(0.14f, 0.012f, 5));
        }

        // ---------- Planes ----------

        /// A high-wing single: two seats, a strut-braced wing, a fixed nose wheel. Root on the ground under the wheels, nose +z.
        Transform FieldSkylark(Transform parent, Vector3 at, float yaw, string body, string trim, bool spin)
        {
            var go = new GameObject("Skylark"); var t = go.transform; t.SetParent(parent, false); t.position = at; t.rotation = Quaternion.Euler(0, yaw, 0);
            var white = FM(body, 0.55f); var stripe = FM(trim, 0.45f); var glass = FM("#1A2433", 0.9f); var dark = FM("#26282E", 0.4f); var metal = FM("#C9CED3", 0.7f);
            Shapes.RoundedBox(t, V3(0, 1.25f, 0.4f), V3(1.15f, 1.25f, 4.4f), white, "Body", false, 0.45f);
            Shapes.RoundedBox(t, V3(0, 1.42f, -2.5f), V3(0.62f, 0.72f, 2.8f), white, "Tail cone", false, 0.28f);
            Shapes.RoundedBox(t, V3(0, 1.0f, 0.2f), V3(1.18f, 0.18f, 5.6f), stripe, "Stripe", false, 0.08f);
            Shapes.RoundedBox(t, V3(0, 1.62f, 1.0f), V3(1.1f, 0.6f, 1.5f), glass, "Windows", false, 0.2f);
            Shapes.RoundedBox(t, V3(0, 2.0f, 0.7f), V3(10.6f, 0.14f, 1.5f), white, "Wing", false, 0.06f);
            foreach (int e in new[] { -1, 1 })
            {
                Shapes.RoundedBox(t, V3(e * 5.2f, 2.0f, 0.75f), V3(0.3f, 0.16f, 1.52f), stripe, "Wing tip", false, 0.05f);
                var strut = Shapes.Box(t, V3(e * 1.5f, 1.45f, 0.8f), V3(0.08f, 1.4f, 0.12f), metal, "Strut"); strut.transform.localRotation = Quaternion.Euler(0, 0, e * -62);
                var leg = Shapes.Box(t, V3(e * 0.75f, 0.55f, 0.7f), V3(0.08f, 0.8f, 0.14f), metal, "Gear leg"); leg.transform.localRotation = Quaternion.Euler(0, 0, e * 30);
                var w = Shapes.Cylinder(t, V3(e * 1.0f, 0.3f, 0.7f), V3(0.6f, 0.1f, 0.6f), dark, "Wheel"); w.transform.localRotation = Quaternion.Euler(0, 0, 90);
            }
            Shapes.RoundedBox(t, V3(0, 1.5f, -3.85f), V3(3.4f, 0.1f, 0.8f), white, "Tailplane", false, 0.04f);
            Shapes.RoundedBox(t, V3(0, 2.1f, -3.85f), V3(0.1f, 1.3f, 0.9f), stripe, "Fin", false, 0.04f);
            Shapes.RoundedBox(t, V3(0, 1.22f, 2.85f), V3(0.98f, 0.9f, 0.9f), white, "Cowl", false, 0.35f);
            Shapes.Ball(t, V3(0, 1.22f, 3.32f), 0.36f, stripe, "Spinner");
            var prop = Shapes.RoundedBox(t, V3(0, 1.22f, 3.42f), V3(2.0f, 0.14f, 0.04f), dark, "Prop", false, 0.03f);
            var nose = Shapes.Cylinder(t, V3(0, 0.25f, 2.5f), V3(0.42f, 0.07f, 0.42f), dark, "Nose wheel"); nose.transform.localRotation = Quaternion.Euler(0, 0, 90);
            Shapes.Box(t, V3(0, 0.6f, 2.5f), V3(0.07f, 0.7f, 0.07f), metal, "Nose leg");
            Shapes.Ball(t, V3(-5.35f, 2.0f, 0.7f), 0.18f, FG("#FF3B3B"), "Nav red");
            Shapes.Ball(t, V3(5.35f, 2.0f, 0.7f), 0.18f, FG("#3BFF7A"), "Nav green");
            var strobe = Shapes.Ball(t, V3(0, 2.8f, -4.2f), 0.2f, FG("#FFFFFF"), "Strobe");
            if (spin) go.AddComponent<PlaneSpin>().Init(prop.transform, strobe);
            else strobe.SetActive(false);
            return t;
        }

        /// A twin turboprop: a low wing, two engines, a T-tail and a row of cabin windows.
        Transform FieldTwin(Transform parent, Vector3 at, float yaw, string body, string trim, bool spin)
        {
            var go = new GameObject("Twin"); var t = go.transform; t.SetParent(parent, false); t.position = at; t.rotation = Quaternion.Euler(0, yaw, 0);
            var white = FM(body, 0.6f); var stripe = FM(trim, 0.45f); var glass = FM("#1A2433", 0.9f); var dark = FM("#26282E", 0.4f); var metal = FM("#C9CED3", 0.7f);
            Shapes.RoundedBox(t, V3(0, 1.75f, 0.2f), V3(1.7f, 1.8f, 9.4f), white, "Body", false, 0.8f);
            Shapes.RoundedBox(t, V3(0, 1.62f, 5.2f), V3(1.3f, 1.3f, 1.8f), white, "Nose", false, 0.6f);
            Shapes.RoundedBox(t, V3(0, 2.0f, -5.6f), V3(1.0f, 1.1f, 2.8f), white, "Tail cone", false, 0.45f);
            Shapes.RoundedBox(t, V3(0, 1.32f, 0.2f), V3(1.72f, 0.24f, 11.6f), stripe, "Stripe", false, 0.1f);
            Shapes.RoundedBox(t, V3(0, 2.1f, 4.5f), V3(1.4f, 0.5f, 0.9f), glass, "Cockpit", false, 0.2f);
            foreach (int e in new[] { -1, 1 })
            {
                for (int i = 0; i < 6; i++) Shapes.RoundedBox(t, V3(e * 0.86f, 2.05f, 3.0f - i * 1.0f), V3(0.05f, 0.38f, 0.34f), glass, "Window", false, 0.1f);
                Shapes.RoundedBox(t, V3(e * 3.0f, 1.25f, 1.4f), V3(0.85f, 0.85f, 3.4f), white, "Nacelle", false, 0.35f);
                Shapes.Ball(t, V3(e * 3.0f, 1.25f, 3.15f), 0.4f, stripe, "Spinner");
                var prop = Shapes.RoundedBox(t, V3(e * 3.0f, 1.25f, 3.3f), V3(2.6f, 0.16f, 0.04f), dark, "Prop", false, 0.03f);
                if (spin) go.AddComponent<PlaneSpin>().Init(prop.transform, null);
                var w = Shapes.Cylinder(t, V3(e * 3.0f, 0.38f, 1.0f), V3(0.76f, 0.14f, 0.76f), dark, "Wheel"); w.transform.localRotation = Quaternion.Euler(0, 0, 90);
                Shapes.Box(t, V3(e * 3.0f, 0.8f, 1.0f), V3(0.12f, 0.8f, 0.12f), metal, "Gear leg");
                Shapes.Ball(t, V3(e * 8.2f, 1.05f, 0.4f), 0.2f, FG(e < 0 ? "#FF3B3B" : "#3BFF7A"), "Nav");
            }
            Shapes.RoundedBox(t, V3(0, 1.05f, 0.4f), V3(16.4f, 0.2f, 2.0f), white, "Wing", false, 0.08f);
            Shapes.RoundedBox(t, V3(0, 3.3f, -6.4f), V3(0.16f, 2.6f, 1.7f), stripe, "Fin", false, 0.06f);
            Shapes.RoundedBox(t, V3(0, 4.55f, -6.7f), V3(5.6f, 0.14f, 1.1f), white, "Tailplane", false, 0.05f);
            var nw = Shapes.Cylinder(t, V3(0, 0.33f, 4.4f), V3(0.6f, 0.1f, 0.6f), dark, "Nose wheel"); nw.transform.localRotation = Quaternion.Euler(0, 0, 90);
            Shapes.Box(t, V3(0, 0.8f, 4.4f), V3(0.1f, 0.9f, 0.1f), metal, "Nose leg");
            var strobe = Shapes.Ball(t, V3(0, 4.8f, -6.9f), 0.24f, FG("#FFFFFF"), "Strobe");
            if (spin) go.AddComponent<PlaneSpin>().Init(null, strobe); else strobe.SetActive(false);
            return t;
        }

        GameObject FieldJet(Jet.Livery l)
        {
            var k = new Kit(); Town.FarJet(k, Vector3.zero, 0, l);
            k.Dome(FG("#FF3B30"), V3(0, 6.4f, -1), 0.4f, 0.4f, 8, 3);
            foreach (var x in new[] { -1.4f, 1.4f }) k.Box(FG("#FFFBE8"), V3(x, 3.0f, 5.4f), V3(0.35f, 0.3f, 0.1f), 0, 0.5f);
            return k.Build(transform, "Field jet", false);
        }

        // ---------- Flying a path ----------

        /// Moves a plane along a smooth curve through the points at the speeds given (m/s at each
        /// point), banking into turns. 'at' runs as each point is reached and can hold the plane
        /// (for the landing flare). Segments listed in 'back' are pushed backwards. 'cam' is called
        /// every frame so a flight can steer the camera.
        IEnumerator FlyAlong(Transform pl, List<Vector3> pts, List<float> spd, Func<int, IEnumerator> at = null, HashSet<int> back = null, Action cam = null)
        {
            int n = pts.Count;
            Vector3 CR(int i, float u)
            {
                var p0 = pts[Mathf.Max(i - 1, 0)]; var p1 = pts[i]; var p2 = pts[Mathf.Min(i + 1, n - 1)]; var p3 = pts[Mathf.Min(i + 2, n - 1)];
                float u2 = u * u, u3 = u2 * u;
                return 0.5f * (2 * p1 + (-p0 + p2) * u + (2 * p0 - 5 * p1 + 4 * p2 - p3) * u2 + (-p0 + 3 * p1 - 3 * p2 + p3) * u3);
            }
            float roll = 0, lastYaw = pl.eulerAngles.y;
            for (int i = 0; i < n - 1; i++)
            {
                if (pl == null) yield break;
                if (at != null) { var e = at(i); if (e != null) yield return e; }
                float len = Mathf.Max(Vector3.Distance(pts[i], pts[i + 1]), 0.01f), u = 0;
                bool rev = back != null && back.Contains(i);
                while (u < 1)
                {
                    if (pl == null) yield break;
                    float dt = Time.deltaTime;
                    if (dt <= 0) { yield return null; continue; }
                    u = Mathf.Min(1, u + Mathf.Lerp(spd[i], spd[i + 1], u) * dt / len);
                    var p = CR(i, u); if (p.y < 0) p.y = 0;
                    var d = p - pl.position;
                    pl.position = p;
                    if (d.sqrMagnitude > 1e-6f)
                    {
                        if (rev) d = -d;
                        bool ground = p.y < 0.3f;
                        if (ground) d.y = 0;
                        if (d.sqrMagnitude > 1e-6f)
                        {
                            float yaw = Quaternion.LookRotation(d).eulerAngles.y;
                            float rate = Mathf.DeltaAngle(lastYaw, yaw) / dt; lastYaw = yaw;
                            roll = Mathf.Lerp(roll, ground ? 0 : Mathf.Clamp(-rate * 0.9f, -32, 32), dt * 2.5f);
                            var want = Quaternion.LookRotation(d) * Quaternion.Euler(0, 0, roll);
                            pl.rotation = Quaternion.Slerp(pl.rotation, want, dt * (ground ? 6 : 3));
                        }
                    }
                    cam?.Invoke();
                    yield return null;
                }
            }
        }

        // ---------- Your flights ----------

        void FlyDial()
        {
            int t = FieldTier;
            int g = HalconesGood(), q = t >= 3 ? 1500 : t == 2 ? 600 : 250;
            int cost = g >= 0 ? Mathf.RoundToInt(Goods[g].buy * 0.3f) * q : 0;
            bool night = Save.minute >= 20 * 60 || Save.minute < 5 * 60;
            var items = new List<RadialDial.Item>
            {
                new RadialDial.Item { Label = "Scenic flight", Sub = "Two tourists, a loop over the circuit and Silver Bay. You land it: a smooth one earns a tip.", Icon = "airplane", Tag = "+$" + (350 + t * 100), Pick = () => StartCoroutine(FieldFlight(0, false)) },
                new RadialDial.Item { Label = "Skydive drop", Sub = "Three jumpers out over the field at 1,200 m. Watch their canopies open on the way down.", Icon = "parachute", Tag = "+$" + (900 + t * 200), Pick = () => StartCoroutine(FieldFlight(1, false)) },
                new RadialDial.Item { Label = "Sunset charter", Sub = t >= 2 ? "The twin, six guests and champagne, down the coast and back." : "Needs the twin: pave it into Eastgate Regional first.", Icon = "airplane-departure", Tag = t >= 2 ? "+$" + (t >= 3 ? 4200 : 2600) : "Regional", Enabled = t >= 2, Pick = () => StartCoroutine(FieldFlight(2, false)) },
                new RadialDial.Item { Label = "Los Halcones run", Sub = !Save.dealOn || !Save.cartel ? "Los Halcones fly with you once you know them." : !night ? "They only meet you after dark (8 PM to 5 AM)." : g < 0 ? "Nothing open to you to carry." : "Out over the ocean to meet their boat, " + q + " " + Goods[g].name.ToLower() + " for your stash. The coast guard is out there.", Icon = "package", Tag = g >= 0 ? "$" + cost.ToString("N0") : "Locked", Enabled = Save.dealOn && Save.cartel && night && g >= 0 && Save.money + Save.dirty >= cost, Pick = () => StartCoroutine(FieldFlight(3, false)) },
            };
            Hud.OpenDial("Fly", items, new RadialDial.Options { Icon = "airplane", Text = "Pick a flight. The plane flies its route, and you tap to flare the landing." });
        }

        int HalconesGood()
        {
            int best = -1;
            for (int g = 0; g < Goods.Length; g++) if (!GoodLocked(g) && (best < 0 || Goods[g].buy > Goods[best].buy)) best = g;
            return best;
        }

        /// kind: 0 scenic, 1 skydive, 2 charter in the twin, 3 Los Halcones. ride = you bought a seat (Hank flies).
        IEnumerator FieldFlight(int kind, bool ride)
        {
            if (fieldFlying || Town == null) yield break;
            int t = Mathf.Max(1, FieldTier);
            Hud.Dial?.Close(); Hud.CloseModal();
            if (bizIn != null) LeaveBiz();
            if (InCar) ExitCar();
            fieldFlying = true;
            if (fieldTraffic != null) { StopCoroutine(fieldTraffic); fieldTraffic = null; }
            if (fieldMover != null) Destroy(fieldMover);
            int g = HalconesGood(), q = t >= 3 ? 1500 : t == 2 ? 600 : 250;
            if (kind == 3) { PayMixed(Mathf.RoundToInt(Goods[g].buy * 0.3f) * q); }
            You.ResetAll();
            bool twin = kind == 2;
            Transform pl; bool temp = false;
            Vector3 park = fieldPark; float parkYaw = fieldParkYaw;
            if (!twin && fieldPlane != null) pl = fieldPlane;
            else { pl = FieldTwin(fieldRoot.transform, park + V3(0, 0, 0), parkYaw, "#F4F5F7", "#12315E", true); temp = true; if (fieldPlane != null) fieldPlane.gameObject.SetActive(false); }
            if (fieldPlaneThing != null) fieldPlaneThing.gameObject.SetActive(false);
            You.gameObject.SetActive(false);
            Sfx("car_start", 0.5f);

            float x = Town.FieldRunX, z0 = RunZ0(t), tx = TaxiX(t), cruise = twin ? 70 : 52;
            var pts = new List<Vector3>(); var sp = new List<float>();
            void A(float px, float py, float pz, float s) { pts.Add(V3(px, py, pz)); sp.Add(s); }
            var fwd = Quaternion.Euler(0, parkYaw, 0) * Vector3.forward;
            A(park.x, 0, park.z, 2); A(park.x + fwd.x * 8, 0, park.z + fwd.z * 8, 7);
            A(tx, 0, park.z + 4, 7); A(tx, 0, z0 + 24, 7); A(x - 2, 0, z0 + 12, 5); A(x, 0, z0 + 22, 4);
            int roll0 = pts.Count;
            A(x, 0, z0 + 90, twin ? 34 : 26); A(x, 0, z0 + 190, twin ? 44 : 34); A(x, 18, z0 + 330, 42); A(x, 60, z0 + 520, cruise);
            int dropAt = -1, boatAt = -1;
            if (kind == 0) { A(1640, 100, 1220, cruise); A(1360, 120, 1160, cruise); A(1110, 125, 900, cruise); A(960, 130, 520, cruise); A(1020, 130, 160, cruise); A(1260, 130, -110, cruise); A(1560, 120, -70, cruise); A(1700, 95, 210, cruise); }
            else if (kind == 1) { A(1660, 150, 1180, cruise); A(1540, 200, 1010, cruise); A(1560, 230, 800, cruise); dropAt = pts.Count; A(1690, 240, 760, cruise); A(1790, 200, 600, cruise); A(1780, 150, 380, cruise); A(1730, 105, 220, cruise); }
            else if (kind == 2) { A(1600, 150, 1250, cruise); A(1200, 170, 1150, cruise); A(900, 170, 620, cruise); A(840, 170, -200, cruise); A(900, 150, -700, cruise); A(1300, 150, -800, cruise); A(1650, 140, -460, cruise); A(1735, 110, 120, cruise); }
            else { A(1660, 120, 1180, cruise); A(1500, 130, 700, cruise); A(1320, 120, 40, cruise); A(1220, 70, -640, cruise); boatAt = pts.Count; A(1200, 28, -860, 40); A(1420, 70, -880, cruise); A(1660, 120, -500, cruise); A(1735, 105, 160, cruise); }
            A(x, 70, z0 - 330, twin ? 62 : 46); A(x, 38, z0 - 180, twin ? 52 : 40);
            int flareAt = pts.Count; A(x, 10, z0 - 30, twin ? 44 : 32);
            A(x, 0, z0 + 50, twin ? 38 : 28); A(x, 0, z0 + 230, 8); A(tx + 2, 0, z0 + 242, 6); A(tx, 0, park.z + 4, 7); A(park.x + fwd.x * 8, 0, park.z + fwd.z * 8, 5); A(park.x, 0, park.z, 1);

            // A flight readout at the top of the screen.
            fieldHud = Ui.Label("Flight", Hud.Root, "", 24, Color.white, true, TextAnchor.MiddleCenter);
            Ui.Place(fieldHud.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -96), new Vector2(560, 40));
            var shade = fieldHud.gameObject.AddComponent<Outline>(); shade.effectColor = new Color(0, 0, 0, 0.6f);
            float score = ride ? 0.85f : 0.5f, camYaw = parkYaw;
            Vector3 lastPos = pl.position; float speedNow = 0;
            void Cam()
            {
                if (pl == null) return;
                float dt = Mathf.Max(Time.deltaTime, 0.0001f);
                speedNow = Mathf.Lerp(speedNow, (pl.position - lastPos).magnitude / dt, dt * 3); lastPos = pl.position;
                camYaw = Mathf.LerpAngle(camYaw, pl.eulerAngles.y, dt * 1.6f);
                Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null;
                Rig.Focus = pl.position + Vector3.up * (twin ? 2.2f : 1.6f);
                Rig.Yaw = camYaw; Rig.Pitch = pl.position.y > 4 ? 13 : 10; Rig.Distance = pl.position.y > 4 ? (twin ? 30 : 22) : (twin ? 20 : 14);
                if (fieldHud != null) fieldHud.text = (pl.position.y < 0.5f ? "ON THE GROUND" : "ALT " + Mathf.RoundToInt(pl.position.y * 3.28f) + " FT") + "   ·   " + Mathf.RoundToInt(speedNow * 1.94f) + " KT";
            }
            Rig.Bounds = Town.CamBounds;
            GameObject boat = null;
            if (kind == 3) boat = FieldBoat(V3(1200, 0, -860));
            bool caught = false;
            IEnumerator AtPoint(int i)
            {
                if (i == roll0) Hud.Say(ride ? "Hank pushes the throttle in. Here we go." : "Full throttle. Rotate at 55 knots.", Hud.Mint, 2.4f);
                if (i == dropAt) { Hud.Say("Green light. Jumpers away!", Hud.Gold, 2.6f); StartCoroutine(Jumpers(pl.position)); }
                if (i == boatAt)
                {
                    float risk = Mathf.Clamp(0.08f + Save.heat / 450f, 0.05f, 0.5f) * (Save.cops >= 3 ? 0.6f : 1f);
                    caught = !Shooting && UnityEngine.Random.value < risk;
                    Hud.Say(caught ? "A coast guard spotlight swings across the water. Dump it and run!" : "The boat flashes twice. The line comes up with the bags. Got it.", caught ? Hud.Coral : Hud.Mint, 3);
                }
                if (i == flareAt && !ride)
                {
                    float p = 0;
                    yield return MiniMeter("Flare", "Tap as the needle crosses the green: ease her down", twin ? 2.8f : 2.4f, 0.3f, v => p = v);
                    score = MeterScore(p, 0.3f);
                    if (OnlyShots == "field") score = 1;
                }
            }
            yield return FlyAlong(pl, pts, sp, AtPoint, null, Cam);
            if (fieldHud != null) Destroy(fieldHud.gameObject);
            if (boat != null) Destroy(boat);

            // Back on the ground: pay, xp and a word from the passengers.
            int pay = 0; string word;
            if (kind == 0) { pay = 350 + t * 100 + Mathf.RoundToInt(150 * score); word = score > 0.8f ? "Butter. The tourists clap." : score > 0.45f ? "A firm landing. They tip anyway." : "Bounced it twice. Nobody says a word."; }
            else if (kind == 1) { pay = 900 + t * 200; Save.fieldJumps += 3; word = "Three good canopies, three jumpers on the field."; }
            else if (kind == 2) { pay = (t >= 3 ? 4200 : 2600) + Mathf.RoundToInt(600 * score); word = score > 0.7f ? "The guests want to book again next week." : "Champagne spilled on the landing. Still a great night."; }
            else
            {
                if (caught) { Save.heat = Mathf.Min(100, Save.heat + 22); word = "You dumped the load in the sea and came home empty. The coast guard has your tail number."; }
                else { Save.dealStock[g] += q; AddQuality(g, q, 3); Save.heat = Mathf.Min(100, Save.heat + 5); Save.fieldRuns++; word = q + " " + Goods[g].name.ToLower() + " in your stash. Nobody saw a thing."; }
            }
            if (ride) { pay = 0; word = "What a view. Hank greases the landing."; }
            if (pay > 0) { Earn(pay, FieldTiers[t].name); Save.fieldEarned += pay; }
            Save.fieldFlights++;
            if (!ride) GainXp(Skill.Driving, 30 + 20 * score);
            Toast((pay > 0 ? "+$" + pay.ToString("N0") + "  ·  " : "") + word, kind == 3 && caught);

            if (temp) { Destroy(pl.gameObject); if (fieldPlane != null) fieldPlane.gameObject.SetActive(true); }
            else if (pl != null) { pl.position = park; pl.rotation = Quaternion.Euler(0, parkYaw, 0); }
            if (fieldPlaneThing != null) fieldPlaneThing.gameObject.SetActive(true);
            You.gameObject.SetActive(true);
            var side = Quaternion.Euler(0, parkYaw, 0) * Vector3.left;
            You.Place(park + side * 2.8f, parkYaw + 90);
            Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = You.transform; Rig.Focus = You.transform.position; Rig.Yaw = parkYaw + 90; Rig.Pitch = 30; Rig.Distance = 16;
            fieldFlying = false;
            fieldNextTraffic = Time.time + 20;
            if (!Shooting) Save.Write();
        }

        /// Three jumpers fall away from the plane, their canopies open, and they float down onto the field.
        IEnumerator Jumpers(Vector3 from)
        {
            var who = new List<(Transform t, Vector3 land, GameObject chute)>();
            string[] colors = { "#E8742A", "#2D6CDF", "#E040FB" };
            for (int i = 0; i < 3; i++)
            {
                var go = new GameObject("Jumper"); go.transform.SetParent(transform, false); go.transform.position = from + V3(i * 2.0f - 2, -2, -3 - i * 2);
                Shapes.Pill(go.transform, Vector3.zero, V3(0.45f, 0.5f, 0.45f), FM(colors[i], 0.4f), "Suit");
                Shapes.Ball(go.transform, V3(0, 0.62f, 0), 0.32f, FM("#F2F2EC", 0.5f), "Helmet");
                var chute = Shapes.Ball(go.transform, V3(0, 3.2f, 0), 1, FM(colors[i], 0.2f), "Canopy"); chute.transform.localScale = V3(5.6f, 1.2f, 2.4f); chute.SetActive(false);
                who.Add((go.transform, V3(1700 + i * 6, 0, 880 + i * 8), chute));
            }
            float tt = 0;
            while (tt < 16)
            {
                tt += Time.deltaTime;
                foreach (var w in who)
                {
                    if (w.t == null) continue;
                    if (tt < 3) w.t.position += V3(0, -18 * Time.deltaTime * Mathf.Min(1, tt), 0);
                    else
                    {
                        w.chute.SetActive(true);
                        var to = w.land - w.t.position; float down = Mathf.Min(-to.y, 9 * Time.deltaTime);
                        w.t.position += V3(to.x * 0.35f * Time.deltaTime, -down, to.z * 0.35f * Time.deltaTime);
                        if (w.t.position.y < 0.5f) w.chute.SetActive(false);
                    }
                }
                yield return null;
            }
            yield return new WaitForSeconds(4);
            foreach (var w in who) if (w.t != null) Destroy(w.t.gameObject);
        }

        GameObject FieldBoat(Vector3 at)
        {
            var go = new GameObject("Halcones boat"); go.transform.SetParent(transform, false); go.transform.position = at; go.transform.rotation = Quaternion.Euler(0, 70, 0);
            Shapes.RoundedBox(go.transform, V3(0, 0.4f, 0), V3(2.6f, 1.0f, 9), FM("#1E2024", 0.5f), "Hull", false, 0.4f);
            Shapes.RoundedBox(go.transform, V3(0, 1.3f, -0.6f), V3(2.0f, 1.0f, 2.6f), FM("#2E3338", 0.5f), "Cabin", false, 0.2f);
            var lamp = Shapes.Ball(go.transform, V3(0, 2.2f, 0.6f), 0.4f, FG("#FFE2A6"), "Lamp");
            go.AddComponent<PlaneSpin>().Init(null, lamp);
            return go;
        }

        // ---------- Traffic ----------

        IEnumerator FieldTraffic()
        {
            int t = FieldTier;
            bool jet = t >= 3;
            float x = Town.FieldRunX, z0 = RunZ0(t), z1 = RunZ1(t), tx = TaxiX(t);
            Vector3 stand = jet ? V3(1630.3f, 0, 860) : V3(1666, 0, 748); float standYaw = jet ? 270 : 180;
            bool arrive = !fieldGateFull;
            var paints = new[] { EastgateAir, Jet.MapleAir, Jet.Nordvind, Jet.Skyline, Jet.AureliaAir };
            Transform pl;
            if (fieldMover == null)
            {
                fieldMover = jet ? FieldJet(paints[fieldTrafficN % paints.Length]) : FieldTwin(transform, Vector3.zero, 0, "#F4F5F7", "#1F4E8C", true).gameObject;
                fieldMover.transform.SetParent(transform, false);
            }
            pl = fieldMover.transform;
            fieldTrafficN++;
            var pts = new List<Vector3>(); var sp = new List<float>(); var back = new HashSet<int>();
            void A(float px, float py, float pz, float s) { pts.Add(V3(px, py, pz)); sp.Add(s); }
            float vA = jet ? 72 : 55, vT = jet ? 8 : 7;
            if (arrive)
            {
                A(x, 260, -200, vA); A(x, 150, 180, vA); A(x, 70, z0 - 260, vA * 0.9f); A(x, 14, z0 - 30, vA * 0.75f); A(x, 0, z0 + 70, vA * 0.65f);
                float stop = z0 + (jet ? 430 : 250);
                A(x, 0, stop, 12); A(x - 6, 0, stop + 16, vT); A(tx, 0, stop + 22, vT);
                if (jet) { A(tx, 0, stand.z + 22, vT); A(stand.x + 26, 0, stand.z + 2, 5); A(stand.x + 6, 0, stand.z, 3); A(stand.x, 0, stand.z, 1); }
                else { A(tx, 0, 800, vT); A(stand.x + 8, 0, 790, 5); A(stand.x, 0, 770, 3); A(stand.x, 0, stand.z, 1); }
                pl.position = pts[0]; pl.rotation = Quaternion.Euler(0, 0, 0);
            }
            else
            {
                pl.position = stand; pl.rotation = Quaternion.Euler(0, standYaw, 0);
                if (jet) { A(stand.x, 0, stand.z, 2); back.Add(0); A(stand.x + 30, 0, stand.z, 2); A(tx, 0, stand.z + 26, vT); }
                else { A(stand.x, 0, stand.z, 2); back.Add(0); A(stand.x, 0, stand.z + 22, 2); A(tx, 0, 800, vT); }
                A(tx, 0, z1 - 20, vT); A(x - 6, 0, z1 - 6, 6); A(x + 4, 0, z1 - 14, 5); A(x, 0, z1 - 34, 6);
                A(x, 0, z1 - 200, jet ? 40 : 32); A(x, 0, z1 - (jet ? 400 : 300), jet ? 62 : 48); A(x, 24, z0 - 40, vA); A(x, 90, 330, vA); A(x + 40, 220, -300, vA);
            }
            yield return FlyAlong(pl, pts, sp, null, back);
            if (arrive) { fieldGateFull = true; if (pl != null) { pl.position = stand; pl.rotation = Quaternion.Euler(0, standYaw, 0); } }
            else { fieldGateFull = false; if (fieldMover != null) Destroy(fieldMover); fieldMover = null; }
            fieldNextTraffic = Time.time + (arrive ? 30 : 45);
            fieldTraffic = null;
        }

        // ---------- Growing it, the rooms, the Hustles page ----------

        void FieldGrowDial()
        {
            var items = new List<RadialDial.Item>();
            for (int i = 2; i < FieldTiers.Length; i++)
            {
                int k = i; var m = FieldTiers[i];
                bool have = FieldTier >= i, next = FieldTier == i - 1;
                items.Add(new RadialDial.Item
                {
                    Label = m.name, Sub = (have ? "Done. " : !next ? "Build " + FieldTiers[i - 1].name + " first. " : "") + m.sub + ".", Tag = have ? "Yours" : "$" + m.price.ToString("N0"),
                    Icon = i == 2 ? "building-construction" : "airplane-arrival", Current = have, Enabled = !have && next && CanBuy(Save, m.price),
                    Pick = () =>
                    {
                        PayBusiness(m.price, m.name);
                        Save.fieldTier = k;
                        bool inside = bizIn == "eastgate";
                        if (bizRooms.TryGetValue("eastgate", out var room)) { if (inside) LeaveBiz(); DropBiz("eastgate"); }
                        var b = E.Get("eastgate"); if (b != null) b.stars = Mathf.Min(5, b.stars + 0.6f);
                        ApplyField();
                        Sfx("jingle_skill", 0.6f);
                        Toast("The crews are done. Welcome to " + m.name + ".");
                        if (inside) EnterBiz("eastgate");
                        if (!Shooting) Save.Write();
                    }
                });
            }
            Hud.OpenDial("Grow the airfield", items, new RadialDial.Options { Icon = "building-construction", Text = "Each stage brings bigger planes, more customers and airlines paying gate rent. You'll see it from the road.", Confirm = true });
        }

        void DressFieldRoom(Workplace r, BizDef d)
        {
            if (d.Id != "eastgate") return;
            int t = FieldTier;
            // Growing it: from flight ops, from your own desk, at the counter, or by asking Hank.
            Act Grow(string name) => new Act { Name = name, Minutes = 0, Blocked = s => !OwnField ? "It's not your airfield" : FieldTier >= 3 ? "It's an international airport now" : null, OnDone = l => l.FieldGrowDial() };
            string grow = t >= 2 ? "Build Eastgate International" : "Build Eastgate Regional";
            if (r.St.TryGetValue("ceo", out var mine)) mine.Add(Grow(grow));
            if (r.Boss != null) r.Boss.Add(Grow(grow));
            if (r.St.TryGetValue("ops", out var ops))
            {
                ops.Add(new Act { Name = "Fly", Minutes = 0, Blocked = s => !OwnField ? "Pilots only" : null, OnDone = l => l.FlyDial() });
                ops.Add(Grow(grow));
            }
            if (r.St.TryGetValue("buy", out var desk)) { desk.Add(Grow(grow));
                desk.Add(new Act { Name = "Book a scenic flight · $180", Minutes = 0, Cost = 180, Line = "One seat, window please.", Blocked = s => OwnField ? "It's your airfield: fly yourself from flight ops" : null, OnDone = l => l.StartCoroutine(l.FieldFlight(0, true)) }); }
            if (r.St.TryGetValue("seat", out var seat))
                seat.Add(new Act { Name = "Sit and watch the planes", Minutes = 40, Main = Need.Fun, Gain = 40, Pose = Pose.Sit, Line = "Is that one ours?" });
            if (r.St.TryGetValue("board", out var board))
                board.Add(new Act { Name = "Read the departures", Minutes = 1, Anim = "idle", OnDone = l => l.Toast(t >= 3 ? "EA 112 Aurelia  ·  boarding   |   MA 408 Pinecrest  ·  on time   |   NV 77 Norrhamn  ·  delayed   |   EA 230 Palm Shores  ·  on time" : "EG 14 Pinecrest  ·  on time   |   EG 22 Palm Shores  ·  boarding") });
        }

        void FieldCards(RectTransform body)
        {
            int t = FieldTier;
            string a = !OwnField ? "Eastgate Field sells for $450,000: a grass strip past the end of Eastgate Boulevard. Buy it and the Skylark's yours." : "You own " + FieldTiers[t].name + ". " + FieldTiers[t].sub + ".";
            HustleCard(body, 0, "Your airfield", "airplane", "#2D6CDF", a, new List<(string, bool, Action)>
            {
                ("Go to Eastgate Field", true, () => { Hud.CloseModal(); SetWaypoint(Town.FieldStand, "Eastgate Field"); }),
                (OwnField ? "Open the Empire app" : "About buying it", true, () => { Hud.CloseModal(); if (OwnField) OpenCeo("eastgate"); else OpenBizAbout("eastgate"); }),
            });
            string b = "Scenic loops, skydive drops, sunset charters and, after dark, runs for Los Halcones. You flare every landing.\n" + Save.fieldFlights + " flights  ·  earned $" + Save.fieldEarned.ToString("N0") + "  ·  " + Save.fieldRuns + " runs";
            HustleCard(body, 1, "Fly", "airplane-departure", "#1F4E8C", b, new List<(string, bool, Action)>
            {
                ("Go to your plane", OwnField, () => { Hud.CloseModal(); SetWaypoint(fieldPlaneThing != null ? fieldPlaneThing.Stand : Town.FieldStand, "Your Skylark"); }),
            });
            string c = t >= 3 ? "Eastgate International: seven jet gates and the cargo hub pay $46,500 in rent every day." : t == 2 ? "Next: Eastgate International for $6,500,000. Jets at seven gates, a cargo hub, $46,500 a day in rent." : "Next: Eastgate Regional for $1,800,000. A paved, lit runway, a terminal and turboprops.";
            HustleCard(body, 2, "Grow it", "building-construction", "#12315E", c, new List<(string, bool, Action)>
            {
                ("Go to flight ops", OwnField, () => { Hud.CloseModal(); SetWaypoint(Town.FieldStand, "Eastgate Field"); }),
            });
        }
    }
}

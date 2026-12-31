using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Prairie Ranch, in the west valley off US 287 (Ranch Road): the ranch house, a big red gambrel barn
    /// and silo, the stable and the hay barn round a yard, two fenced pastures with horses, and a row of
    /// wind turbines along the north side. A Place: Far is every building and turbine; Near is the fences,
    /// horses, hay bales, troughs and other small things.
    public partial class Town
    {
        static readonly Vector3 RanchHouse = new Vector3(-1490, 0, 860);
        static readonly Vector3 RanchBarn = new Vector3(-1440, 0, 878);      // middle of the barn's south wall
        static readonly Vector3 RanchSilo = new Vector3(-1426, 0, 902);
        static readonly Vector3 RanchStable = new Vector3(-1395, 0, 866);    // middle of the stable's south wall
        static readonly Vector3 RanchHayBarn = new Vector3(-1478, 0, 898);
        static readonly Rect[] RanchPastures = { Rect.MinMaxRect(-1528, 925, -1462, 1035), Rect.MinMaxRect(-1446, 925, -1300, 1035) };
        static readonly float[] RanchTurbineX = { -1515, -1455, -1395, -1335 };
        public const float RanchTurbineZ = 1082, RanchTurbineH = 70;

        void PrairieRanchRoads()
        {
            ValleyClear.Add(Rect.MinMaxRect(-1535, 840, -1365, 915));
            foreach (var p in RanchPastures) ValleyClear.Add(Grow(p, 3));
            foreach (var x in RanchTurbineX) ValleyClear.Add(Rect.MinMaxRect(x - 14, RanchTurbineZ - 14, x + 14, RanchTurbineZ + 14));
            // The yard and lane: gravel from the end of Ranch Road up between the pastures.
            Places.Add(new PocketPet.Place { Id = "Prairie Ranch", Area = Rect.MinMaxRect(-1535, 840, -1300, 1100), Far = PrairieRanchFar, Near = PrairieRanchNear });
        }

        static void Both(Kit k, Material m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, float s = 0.5f)
        {
            k.Face(m, a, b, c, d, Vector2.one * s); k.Face(m, d, c, b, a, Vector2.one * s);
        }

        IEnumerator PrairieRanchFar(Transform holder)
        {
            var keep = pineRoot; pineRoot = holder;
            var gravel = Surf.Get("gravel", "#A39A8C");
            Look.Ground(holder, Rect.MinMaxRect(-1505, 846, -1380, 872), 0.008f, gravel, "Ranch yard");
            Look.Ground(holder, Rect.MinMaxRect(-1458, 872, -1450, 1040), 0.008f, gravel, "Ranch lane");
            // The ranch house: a big board farmhouse looking down Ranch Road.
            LogBuilding(RanchHouse, 180, 16, 11, 3.8f, "#F1E8D4", "#3C434E", 0, null, null);
            yield return null;
            Barn(holder, RanchBarn, 14, 24); yield return null;
            Silo(holder, RanchSilo, 3.2f, 17); yield return null;
            Stable(holder, RanchStable, 34, 9); yield return null;
            HayBarn(holder, RanchHayBarn, 18, 10); yield return null;
            Sign(new Vector3(-1468, 2.6f, 853), 0, "PRAIRIE RANCH", "#7A1F2B", 4.6f, 1.0f, holder);
            foreach (var dx in new[] { -2.6f, 2.6f }) Shapes.Box(holder, new Vector3(-1468 + dx, 1.6f, 853.2f), new Vector3(0.3f, 3.2f, 0.3f), PineTrim, "Gate post");
            Shapes.Box(holder, new Vector3(-1468, 3.35f, 853.2f), new Vector3(5.8f, 0.3f, 0.3f), PineTrim, "Gate beam");
            // The wind farm.
            for (int i = 0; i < RanchTurbineX.Length; i++) { Turbine(holder, new Vector3(RanchTurbineX[i], 0, RanchTurbineZ), 200 + i * 7, i); yield return null; }
            Pins.Add((new Vector2(-1440, 880), Shapes.Hex("#9E3B2F"), "Prairie Ranch"));
            Pins.Add((new Vector2(-1425, RanchTurbineZ), Shapes.Hex("#8A97A6"), "Prairie Wind Farm"));
            foreach (var p in RanchPastures) Map.Add((p, Shapes.Hex("#E3E8D8"), 1));
            pineRoot = keep;
        }

        /// A red gambrel barn, long side along z, big doors at both ends. 'south' is the middle of the south end.
        void Barn(Transform holder, Vector3 south, float w, float d, bool snow = true)
        {
            var g = new GameObject("Barn").transform; g.SetParent(holder, false); g.position = south;
            var k = new Kit { Chart = true }; var lit = new Kit();
            var red = Surf.Get("boards", "#9E3B2F"); var white = Surf.Get("timber", "#EFE9DC", 0.8f); var roofM = Surf.Get("corrugated", "#4A4E54"); var dark = Surf.Get("boards", "#5E2620");
            float hw = w / 2, eave = 5.2f, knee = 8.6f, ridge = 10.4f, kneeX = hw * 0.62f;
            Vector3[] prof = { new Vector3(-hw, 0, 0), new Vector3(-hw, eave, 0), new Vector3(-kneeX, knee, 0), new Vector3(0, ridge, 0), new Vector3(kneeX, knee, 0), new Vector3(hw, eave, 0), new Vector3(hw, 0, 0) };
            // Long walls.
            foreach (int e in new[] { -1, 1 }) Both(k, red, new Vector3(e * hw, 0, 0), new Vector3(e * hw, eave, 0), new Vector3(e * hw, eave, d), new Vector3(e * hw, 0, d));
            // Gable ends: a fan from the middle of the floor line.
            foreach (var z in new[] { 0f, d })
                for (int i = 0; i < prof.Length - 1; i++)
                {
                    var a = prof[i] + Vector3.forward * z; var b = prof[i + 1] + Vector3.forward * z; var o = new Vector3(0, 0, z);
                    k.Tri(red, o, a, b, new Vector2(0.5f, 0), new Vector2(a.x * 0.5f, a.y * 0.5f), new Vector2(b.x * 0.5f, b.y * 0.5f));
                    k.Tri(red, o, b, a, new Vector2(0.5f, 0), new Vector2(b.x * 0.5f, b.y * 0.5f), new Vector2(a.x * 0.5f, a.y * 0.5f));
                }
            // Roof: four slopes with a little overhang, snow on the upper ones.
            var snowM = PineSnow;
            for (int i = 1; i < prof.Length - 2; i++)
            {
                var a = prof[i]; var b = prof[i + 1]; var out_ = (a - b); out_.y = 0; var lift = new Vector3(0, 0.12f, 0);
                var a2 = a + (i == 1 ? new Vector3(-0.6f, -0.35f, 0) : Vector3.zero); var b2 = b + (i == prof.Length - 3 ? new Vector3(0.6f, -0.35f, 0) : Vector3.zero);
                if (i == 1) a2 = a + new Vector3(-0.6f, -0.35f, 0); if (i == 4) b2 = b + new Vector3(0.6f, -0.35f, 0);
                Both(k, roofM, a2 + lift + Vector3.back * 0.5f, b2 + lift + Vector3.back * 0.5f, b2 + lift + Vector3.forward * (d + 0.5f), a2 + lift + Vector3.forward * (d + 0.5f));
                if (snow && (i == 2 || i == 3)) Both(k, snowM, a2 + lift * 2 + Vector3.back * 0.4f, b2 + lift * 2 + Vector3.back * 0.4f, b2 + lift * 2 + Vector3.forward * (d + 0.4f), a2 + lift * 2 + Vector3.forward * (d + 0.4f));
            }
            // Doors with white X bracing, a hay door up top, white trim on the corners.
            foreach (var z in new[] { -0.06f, d + 0.06f })
            {
                float s = z < 0 ? -1 : 1;
                k.Box(dark, new Vector3(0, 2.1f, z), new Vector3(5.2f, 4.2f, 0.1f));
                foreach (int e in new[] { -1, 1 }) { k.Box(white, new Vector3(e * 1.3f, 2.1f, z + s * 0.06f), new Vector3(0.16f, 4.2f, 0.06f)); k.Box(white, new Vector3(e * 2.62f, 2.1f, z + s * 0.06f), new Vector3(0.18f, 4.3f, 0.06f)); }
                k.Box(white, new Vector3(0, 4.25f, z + s * 0.06f), new Vector3(5.5f, 0.18f, 0.06f)); k.Box(white, new Vector3(0, 0.05f, z + s * 0.06f), new Vector3(5.5f, 0.12f, 0.06f));
                foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 })
                {
                    var c = new Vector3(e * 1.3f + f * 0.0f, 2.1f, z + s * 0.08f); var r = Quaternion.Euler(0, 0, e * f * 58);
                    k.Box(white, c + new Vector3(e * 0.65f, 0, 0), new Vector3(0.14f, 4.9f, 0.05f), r, Vector2.one * 0.5f);
                }
                k.Box(dark, new Vector3(0, 7.0f, z), new Vector3(2.0f, 1.8f, 0.1f)); k.Box(white, new Vector3(0, 7.0f, z + s * 0.06f), new Vector3(2.2f, 0.12f, 0.06f)); k.Box(white, new Vector3(0, 7.95f, z + s * 0.06f), new Vector3(2.3f, 0.14f, 0.06f));
                k.Box(PineIron, new Vector3(0, 8.6f, z + s * 0.5f), new Vector3(0.12f, 0.12f, 1.0f));
                // A lit window each side of the doors.
                foreach (int e in new[] { -1, 1 }) { k.Box(white, new Vector3(e * 4.6f, 2.6f, z + s * 0.03f), new Vector3(1.2f, 1.2f, 0.06f)); lit.Box(PineWarmWindow, new Vector3(e * 4.6f, 2.6f, z + s * 0.07f), new Vector3(0.95f, 0.95f, 0.02f)); }
            }
            foreach (int e in new[] { -1, 1 }) foreach (var z in new[] { 0f, d }) k.Box(white, new Vector3(e * (hw + 0.02f), eave / 2, z), new Vector3(0.18f, eave, 0.18f));
            // A cupola on the ridge.
            k.Box(white, new Vector3(0, ridge + 0.9f, d / 2), new Vector3(1.6f, 1.6f, 1.6f)); k.Box(roofM, new Vector3(0, ridge + 1.85f, d / 2), new Vector3(2.0f, 0.3f, 2.0f));
            k.Tube(PineIron, new Vector3(0, ridge + 2.0f, d / 2), new Vector3(0, ridge + 3.4f, d / 2), 0.04f, 6); k.Box(PineIron, new Vector3(0, ridge + 3.0f, d / 2), new Vector3(0.9f, 0.05f, 0.05f));
            k.Build(g, "Barn", true, true); var l = lit.Build(g, "Barn windows", false, true); if (l != null) foreach (var r in l.GetComponentsInChildren<Renderer>()) LampGlows.Add(r);
            Solids.Add(Rect.MinMaxRect(south.x - hw - 0.3f, south.z - 0.3f, south.x + hw + 0.3f, south.z + d + 0.3f)); Map.Add((Rect.MinMaxRect(south.x - hw, south.z, south.x + hw, south.z + d), MapBlock, 3));
            if (parcel == null) Sightline.Add(g.gameObject);
        }

        static Material PineWarmWindow => Shapes.Glow(Shapes.Hex("#FFC46B"));

        void Silo(Transform holder, Vector3 at, float r, float h)
        {
            var g = new GameObject("Silo").transform; g.SetParent(holder, false); g.position = at;
            var k = new Kit { Chart = true }; var stave = Surf.Get("concrete", "#C9C2B6", 0.8f); var steel = Shapes.Mat(Shapes.Hex("#9AA3AC"), 0.6f);
            k.Cyl(stave, Vector3.zero, r, h, 24); for (float y = 1.5f; y < h; y += 1.5f) k.Cyl(PineIron, new Vector3(0, y, 0), r + 0.04f, 0.08f, 24, false);
            k.Dome(steel, new Vector3(0, h, 0), r + 0.15f, r * 0.8f, 24, 6); k.Dome(PineSnow, new Vector3(0, h + 0.04f, 0), r * 0.9f, r * 0.75f, 20, 4);
            k.Box(steel, new Vector3(0, h / 2, -r - 0.3f), new Vector3(0.9f, h, 0.5f));
            for (float y = 0.35f; y < h; y += 0.32f) k.Box(PineIron, new Vector3(0, y, -r - 0.65f), new Vector3(0.6f, 0.04f, 0.04f));
            k.Build(g, "Silo", true, true);
            Rooftops.Add(new Rooftops.Climb { A = at + new Vector3(0, 0, -r - 0.95f), B = at + new Vector3(0, h - 1.6f, -r - 0.95f), Foot = at + new Vector3(0, 0, -r - 1.25f), Yaw = 0, End = true });
            Solids.Add(new Rect(at.x - r, at.z - r - 0.8f, r * 2, r * 2 + 0.8f)); Map.Add((new Rect(at.x - r, at.z - r, r * 2, r * 2), MapBlock, 3)); if (parcel == null) Sightline.Add(g.gameObject);
        }

        /// A long low horse barn: board walls, a row of stall doors and windows on the yard side, a lean-to roof.
        void Stable(Transform holder, Vector3 south, float w, float d, bool snow = true)
        {
            var g = new GameObject("Stable").transform; g.SetParent(holder, false); g.position = south;
            var k = new Kit { Chart = true }; var lit = new Kit();
            var wall = Surf.Get("boards", "#7A5236"); var trim = Surf.Get("timber", "#EFE9DC", 0.8f); var roofM = Surf.Get("corrugated", "#2F4F3E"); var door = Surf.Get("boards", "#5A3E2B");
            float hw = w / 2, hf = 3.4f, hb = 4.6f;
            Both(k, wall, new Vector3(-hw, 0, 0), new Vector3(-hw, hf, 0), new Vector3(hw, hf, 0), new Vector3(hw, 0, 0));
            Both(k, wall, new Vector3(-hw, 0, d), new Vector3(-hw, hb, d), new Vector3(hw, hb, d), new Vector3(hw, 0, d));
            foreach (int e in new[] { -1, 1 }) Both(k, wall, new Vector3(e * hw, 0, 0), new Vector3(e * hw, hf, 0), new Vector3(e * hw, hb, d), new Vector3(e * hw, 0, d));
            var lift = new Vector3(0, 0.1f, 0);
            Both(k, roofM, new Vector3(-hw - 0.4f, hf - 0.15f, -1.6f) + lift, new Vector3(-hw - 0.4f, hb + 0.1f, d + 0.4f) + lift, new Vector3(hw + 0.4f, hb + 0.1f, d + 0.4f) + lift, new Vector3(hw + 0.4f, hf - 0.15f, -1.6f) + lift);
            if (snow) Both(k, PineSnow, new Vector3(-hw - 0.3f, hf - 0.08f, -1.5f) + lift * 2, new Vector3(-hw - 0.3f, hb + 0.16f, d + 0.3f) + lift * 2, new Vector3(hw + 0.3f, hb + 0.16f, d + 0.3f) + lift * 2, new Vector3(hw + 0.3f, hf - 0.08f, -1.5f) + lift * 2);
            for (float x = -hw + 0.2f; x <= hw; x += 4.2f) k.Box(trim, new Vector3(x, (hf - 0.1f) / 2, -1.45f), new Vector3(0.2f, hf - 0.1f, 0.2f));
            int n = 0;
            for (float x = -hw + 2.3f; x < hw - 1.5f; x += 4.2f, n++)
            {
                // Dutch stall doors with a white X on the bottom half, a lit window beside every other one.
                k.Box(door, new Vector3(x, 1.2f, -0.05f), new Vector3(1.4f, 2.4f, 0.1f)); k.Box(trim, new Vector3(x, 1.2f, -0.11f), new Vector3(1.55f, 0.1f, 0.05f));
                foreach (int e in new[] { -1, 1 }) k.Box(trim, new Vector3(x, 0.6f, -0.12f), new Vector3(0.09f, 1.5f, 0.04f), Quaternion.Euler(0, 0, e * 40), Vector2.one * 0.5f);
                k.Box(Pt("#1F1A16", 0.4f), new Vector3(x, 1.85f, -0.08f), new Vector3(1.2f, 1.0f, 0.05f));
                if (n % 2 == 0) { k.Box(trim, new Vector3(x + 2.1f, 2.0f, -0.04f), new Vector3(1.0f, 0.9f, 0.06f)); lit.Box(PineWarmWindow, new Vector3(x + 2.1f, 2.0f, -0.08f), new Vector3(0.8f, 0.7f, 0.02f)); }
            }
            k.Build(g, "Stable", true, true); var l = lit.Build(g, "Stable windows", false, true); if (l != null) foreach (var r in l.GetComponentsInChildren<Renderer>()) LampGlows.Add(r);
            Solids.Add(Rect.MinMaxRect(south.x - hw - 0.3f, south.z - 0.2f, south.x + hw + 0.3f, south.z + d + 0.3f)); Map.Add((Rect.MinMaxRect(south.x - hw, south.z, south.x + hw, south.z + d), MapBlock, 3)); if (parcel == null) Sightline.Add(g.gameObject);
        }

        /// An open pole barn stacked with square hay bales.
        void HayBarn(Transform holder, Vector3 c, float w, float d, bool snow = true)
        {
            var g = new GameObject("Hay barn").transform; g.SetParent(holder, false); g.position = c;
            var k = new Kit { Chart = true }; var pole = Surf.Get("timber", "#6B4830", 0.7f); var roofM = Surf.Get("corrugated", "#8E949A"); var hay = Surf.Get("weave", "#D9B86A", 1.5f);
            float hw = w / 2, hd = d / 2, h = 5.5f;
            for (float x = -hw; x <= hw + 0.1f; x += w / 4) foreach (int e in new[] { -1, 1 }) k.Box(pole, new Vector3(x, h / 2, e * hd), new Vector3(0.3f, h, 0.3f));
            foreach (int e in new[] { -1, 1 }) k.Box(pole, new Vector3(0, h - 0.2f, e * hd), new Vector3(w + 0.3f, 0.3f, 0.3f));
            foreach (int e in new[] { -1, 1 })
            {
                Both(k, roofM, new Vector3(-hw - 0.6f, h, e * (hd + 0.6f)), new Vector3(-hw - 0.6f, h + 1.6f, 0), new Vector3(hw + 0.6f, h + 1.6f, 0), new Vector3(hw + 0.6f, h, e * (hd + 0.6f)));
                if (snow) Both(k, PineSnow, new Vector3(-hw - 0.5f, h + 0.08f, e * (hd + 0.5f)), new Vector3(-hw - 0.5f, h + 1.68f, 0), new Vector3(hw + 0.5f, h + 1.68f, 0), new Vector3(hw + 0.5f, h + 0.08f, e * (hd + 0.5f)));
            }
            for (int layer = 0; layer < 5; layer++) for (float x = -hw + 1.2f; x < hw - 1 - layer * 1.2f; x += 1.25f) for (float z = -hd + 1; z < hd - 1; z += 0.95f) if (layer < 3 || x < 2) k.Box(hay, new Vector3(x + layer * 0.3f, 0.23f + layer * 0.46f, z), new Vector3(1.2f, 0.45f, 0.9f));
            k.Build(g, "Hay barn", true, true);
            Solids.Add(Rect.MinMaxRect(c.x - hw, c.z - hd, c.x + hw, c.z + hd)); Map.Add((Rect.MinMaxRect(c.x - hw, c.z - hd, c.x + hw, c.z + hd), MapBlock, 3)); if (parcel == null) Sightline.Add(g.gameObject);
        }

        /// A wind turbine: tapered tower, nacelle facing 'yaw', three blades that turn slowly. A red light on
        /// top blinks at night.
        void Turbine(Transform holder, Vector3 at, float yaw, int seed)
        {
            var g = new GameObject("Wind turbine").transform; g.SetParent(holder, false); g.position = at; g.rotation = Quaternion.Euler(0, yaw, 0);
            var k = new Kit(); var white = Shapes.Mat(Shapes.Hex("#EEF0F2"), 0.55f); float H = RanchTurbineH;
            k.Cyl(Surf.Get("concrete", "#A9A49B", 0.6f), new Vector3(0, -0.5f, 0), 4.5f, 0.8f, 16);
            k.Cyl(white, Vector3.zero, 2.1f, H, 20, false, 0.5f, 1.25f);
            k.Box(Shapes.Mat(Shapes.Hex("#5C636B"), 0.5f), new Vector3(0, 2.2f, 1.9f), new Vector3(1.2f, 2.3f, 0.25f), 0);
            k.Box(white, new Vector3(0, H + 1.6f, -1.6f), new Vector3(3.4f, 3.4f, 10.5f), 0, 0.5f, true, true);
            k.Box(PineSnow, new Vector3(0, H + 3.34f, -1.6f), new Vector3(3.2f, 0.1f, 10.0f));
            var lamp = new Kit(); lamp.Dome(Shapes.Glow(Shapes.Hex("#FF2A1E")), new Vector3(0, H + 3.4f, -5.5f), 0.28f, 0.35f, 10, 3);
            k.Build(g, "Tower", true, true); var l = lamp.Build(g, "Warning light", false, true); if (l != null) foreach (var r in l.GetComponentsInChildren<Renderer>()) LampGlows.Add(r);
            var rotor = new GameObject("Rotor").transform; rotor.SetParent(g, false); rotor.localPosition = new Vector3(0, H + 1.6f, 4.2f);
            var b = new Kit();
            b.Dome(white, new Vector3(0, 0, 0.2f), 1.5f, 2.6f, 16, 5);
            for (int i = 0; i < 3; i++)
            {
                var q = Quaternion.Euler(0, 0, i * 120);
                b.Tube(white, q * new Vector3(0, 1.0f, 0), q * new Vector3(0, 9f, 0), 0.75f, 8, true, 1.05f);
                b.Tube(white, q * new Vector3(0, 9f, 0), q * new Vector3(0.25f, 26f, 0), 1.05f, 8, true, 0.22f);
            }
            b.Build(rotor, "Blades", true, true);
            rotor.localRotation = Quaternion.LookRotation(Vector3.forward) * Quaternion.Euler(0, 0, seed * 37);
            rotor.gameObject.AddComponent<RotorSpin>().Speed = 34 + seed * 3;
            Solids.Add(new Rect(at.x - 2.6f, at.z - 2.6f, 5.2f, 5.2f)); Map.Add((new Rect(at.x - 2.5f, at.z - 2.5f, 5, 5), MapBlock, 3));
        }

        IEnumerator PrairieRanchNear(Transform holder)
        {
            var n = new Kit { Chart = true }; var rail = Surf.Get("timber", "#8C6A48", 0.7f); var post = Surf.Get("timber", "#6B4830", 0.7f);
            // Post-and-rail fences round the pastures, a gate on the lane side of each.
            foreach (var p in RanchPastures)
            {
                Vector3[] c = { new Vector3(p.xMin, 0, p.yMin), new Vector3(p.xMax, 0, p.yMin), new Vector3(p.xMax, 0, p.yMax), new Vector3(p.xMin, 0, p.yMax) };
                for (int s = 0; s < 4; s++)
                {
                    var a = c[s]; var b = c[(s + 1) % 4]; float len = (b - a).magnitude; int posts = Mathf.CeilToInt(len / 3.2f);
                    bool gate = (s == 1 && p.xMax < -1455) || (s == 3 && p.xMin > -1450);
                    for (int i = 0; i <= posts; i++)
                    {
                        float t = i / (float)posts; var at = Vector3.Lerp(a, b, t);
                        if (gate && Mathf.Abs(at.z - 940) < 2.2f) continue;
                        n.Box(post, at + new Vector3(0, 0.7f, 0), new Vector3(0.14f, 1.4f, 0.14f));
                        if (i < posts)
                        {
                            var at2 = Vector3.Lerp(a, b, (i + 1) / (float)posts); if (gate && Mathf.Abs(at2.z - 940) < 2.2f) continue;
                            foreach (var y in new[] { 0.55f, 1.15f }) n.Tube(rail, at + new Vector3(0, y, 0), at2 + new Vector3(0, y, 0), 0.05f, 5, false);
                        }
                    }
                }
                // Water trough and a ring feeder of hay in each.
                var tr = new Vector3(p.center.x, 0, p.yMin + 8); n.Box(Shapes.Mat(Shapes.Hex("#8A939C"), 0.6f), tr + new Vector3(0, 0.35f, 0), new Vector3(2.6f, 0.7f, 0.8f)); n.Box(Pt("#C9DCE6", 0.8f), tr + new Vector3(0, 0.66f, 0), new Vector3(2.4f, 0.04f, 0.6f));
                var fd = new Vector3(p.center.x + 12, 0, p.center.y); n.Cyl(Surf.Get("weave", "#D9B86A", 1.5f), fd, 0.9f, 1.3f, 14); n.Dome(PineSnow, fd + new Vector3(0, 1.3f, 0), 0.9f, 0.25f, 14, 3);
                for (int i = 0; i < 10; i++) { float a = i * Mathf.PI / 5; n.Tube(PineIron, fd + new Vector3(Mathf.Cos(a) * 1.15f, 0, Mathf.Sin(a) * 1.15f), fd + new Vector3(Mathf.Cos(a) * 1.15f, 1.1f, Mathf.Sin(a) * 1.15f), 0.03f, 5, false); }
                n.Cyl(PineIron, fd + new Vector3(0, 1.08f, 0), 1.2f, 0.06f, 20, false);
                yield return null;
            }
            // Horses: bays, chestnuts, a grey and a black, some grazing, one rolling in the snow (well, standing).
            string[] coats = { "#6B3E22", "#8A4B24", "#3A2A20", "#B7B1A8", "#1E1A18", "#9A6236", "#5A3A26", "#C9C2B6" };
            var rng = new System.Random(1287);
            for (int i = 0; i < 9; i++)
            {
                var p = RanchPastures[i % 2 == 0 ? 1 : 0]; float x = p.xMin + 8 + (float)rng.NextDouble() * (p.width - 16), z = p.yMin + 14 + (float)rng.NextDouble() * (p.height - 22);
                Horse(n, new Vector3(x, 0, z), (float)rng.NextDouble() * 360, coats[i % coats.Length], i % 3 == 0, i);
                if (i % 3 == 2) yield return null;
            }
            // Round bales by the hay barn and in the field corners, and a tractor's worth of little things.
            var bale = Surf.Get("weave", "#CDAE62", 1.5f);
            foreach (var b in new[] { new Vector3(-1490, 0.8f, 912), new Vector3(-1487.6f, 0.8f, 912), new Vector3(-1489, 2.3f, 912), new Vector3(-1305, 0.8f, 1030), new Vector3(-1308, 0.8f, 1028) })
            { n.Tube(bale, b + new Vector3(-0.6f, 0, 0), b + new Vector3(0.6f, 0, 0), 0.8f, 14); n.Box(PineSnow, b + new Vector3(0, 0.8f, 0), new Vector3(1.0f, 0.08f, 0.7f)); }
            // Hitching rail and saddles in front of the stable.
            var hr = RanchStable + new Vector3(-8, 0, -5); n.Tube(post, hr, hr + new Vector3(0, 1.1f, 0), 0.08f, 6); n.Tube(post, hr + new Vector3(4, 0, 0), hr + new Vector3(4, 1.1f, 0), 0.08f, 6); n.Tube(rail, hr + new Vector3(0, 1.05f, 0), hr + new Vector3(4, 1.05f, 0), 0.06f, 6);
            foreach (var dx in new[] { 1.0f, 2.8f }) { n.Box(Surf.Get("timber", "#6E3B1E", 0.6f), hr + new Vector3(dx, 1.18f, 0), new Vector3(0.55f, 0.16f, 0.6f)); n.Box(Pt("#2B2A28", 0.4f), hr + new Vector3(dx, 0.85f, 0.3f), new Vector3(0.06f, 0.5f, 0.06f)); }
            // Mailbox at the road, a weathervane already on the barn; firewood on the house porch comes with the house.
            n.Box(Pt("#24262A", 0.5f), new Vector3(-1474, 1.15f, 854.4f), new Vector3(0.3f, 0.3f, 0.5f)); n.Box(post, new Vector3(-1474, 0.5f, 854.4f), new Vector3(0.1f, 1.0f, 0.1f));
            n.Build(holder, "Ranch bits", true, true);
        }

        /// A horse built from tubes, nose along +z. Grazing ones have their head down.
        public static void Horse(Kit n, Vector3 at, float yaw, string hex, bool grazing, int seed)
        {
            var q = Quaternion.Euler(0, yaw, 0); Vector3 P(float x, float y, float z) => at + q * new Vector3(x, y, z);
            var coat = Shapes.Mat(Shapes.Hex(hex), 0.35f); var mane = Shapes.Mat(Shapes.Hex(seed % 4 == 3 ? "#DCD6CC" : "#1B1512"), 0.3f); var hoof = Shapes.Mat(Shapes.Hex("#2A2420"), 0.3f);
            n.Tube(coat, P(0, 1.32f, -0.75f), P(0, 1.38f, 0.7f), 0.36f, 12, true, 0.4f);
            n.Dome(coat, P(0, 1.06f, -0.85f), 0.38f, 0.55f, 10, 4);
            foreach (int e in new[] { -1, 1 }) foreach (var z in new[] { -0.75f, 0.65f })
            {
                bool hind = z < 0;
                n.Tube(coat, P(e * 0.18f, 1.2f, z), P(e * 0.18f, 0.55f, z + (hind ? -0.08f : 0.04f)), hind ? 0.13f : 0.11f, 7, false, 0.07f);
                n.Tube(coat, P(e * 0.18f, 0.55f, z + (hind ? -0.08f : 0.04f)), P(e * 0.18f, 0.1f, z), 0.065f, 6, false, 0.06f);
                n.Cyl(hoof, P(e * 0.18f, 0, z), 0.08f, 0.1f, 8);
            }
            Vector3 neck0 = P(0, 1.5f, 0.65f), neck1 = grazing ? P(0, 0.75f, 1.35f) : P(0, 2.05f, 1.05f), nose = grazing ? P(0, 0.12f, 1.62f) : P(0, 1.72f, 1.5f);
            n.Tube(coat, neck0, neck1, 0.26f, 10, true, 0.17f);
            n.Tube(coat, neck1, nose, 0.15f, 9, true, 0.1f);
            n.Tube(mane, neck0 + q * new Vector3(0, 0.22f, -0.05f), neck1 + q * new Vector3(0, 0.15f, -0.04f), 0.05f, 5, false);
            foreach (int e in new[] { -1, 1 }) n.Tube(coat, neck1 + q * new Vector3(e * 0.07f, 0.12f, -0.02f), neck1 + q * new Vector3(e * 0.09f, 0.3f, grazing ? 0.05f : -0.04f), 0.035f, 5, true, 0.01f);
            n.Tube(mane, P(0, 1.42f, -1.05f), P(0, 0.55f, -1.25f - (seed % 3) * 0.06f), 0.09f, 6, true, 0.04f);
            if (seed % 4 == 1) n.Box(Shapes.Mat(Shapes.Hex(seed % 8 == 1 ? "#2D6CDF" : "#B3342B"), 0.3f), P(0, 1.72f, 0.0f), new Vector3(0.82f, 0.05f, 1.1f), yaw);
        }
    }

    /// Turns a wind turbine's blades about its hub.
    public class RotorSpin : MonoBehaviour
    {
        public float Speed = 36;
        void Update() { transform.Rotate(Vector3.forward, Speed * Time.deltaTime, Space.Self); }
    }
}

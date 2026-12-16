using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Body kits at Row Motors Service: bolt-on parts built around whatever car you drive,
    /// sized from the car's own model so they sit on the body. Each category has a few styles;
    /// parts come in carbon, body color or an accent color.
    public partial class Life
    {
        static readonly (string name, string[] styles, int[] cost)[] KitParts =
        {
            ("Front", new[] { "Stock", "Lip splitter", "Race bumper + canards" }, new[] { 0, 900, 2200 }),
            ("Side skirts", new[] { "Stock", "Slim skirts", "Wide skirts + accent line" }, new[] { 0, 800, 1600 }),
            ("Fenders", new[] { "Stock", "Bolt-on flares", "Widebody" }, new[] { 0, 1500, 3800 }),
            ("Hood", new[] { "Stock", "Hood scoop", "Vented hood" }, new[] { 0, 700, 1200 }),
            ("Spoiler", new[] { "None", "Ducktail", "GT wing", "Swan-neck wing", "Big drag wing" }, new[] { 0, 500, 900, 1800, 2600 }),
            ("Exhaust", new[] { "Stock", "Dual tips", "Quad tips", "Center exit", "Side pipes" }, new[] { 0, 400, 800, 900, 1400 }),
            ("Rear", new[] { "Stock", "Diffuser", "Race diffuser + tow hook" }, new[] { 0, 700, 1300 }),
            ("Lights", new[] { "Stock", "Halo rings", "Light bar", "Halo + light bar" }, new[] { 0, 600, 700, 1200 }),
            ("Stripes", new[] { "None", "Racing stripes", "Side stripe", "Both" }, new[] { 0, 350, 300, 600 }),
            ("Roof", new[] { "Stock", "Roof scoop", "Roof spoiler" }, new[] { 0, 600, 500 }),
        };
        static readonly (string name, string hex)[] KitFinishes = { ("Carbon", "#1A1B20"), ("Body color", ""), ("Gold", "#E8B84A"), ("Red", "#D9302C"), ("White", "#F2F2F2"), ("Electric blue", "#3A8DFF") };

        void EnsureKit()
        {
            if (Save.kit == null || Save.kit.Length != KitParts.Length) { var k = new int[KitParts.Length]; if (Save.kit != null) Array.Copy(Save.kit, k, Mathf.Min(k.Length, Save.kit.Length)); Save.kit = k; }
            if (Save.carSpoiler && Save.kit[4] == 0) { Save.kit[4] = 2; Save.carSpoiler = false; }   // the old spoiler is the GT wing
        }

        void OpenBodyKit()
        {
            Hud.CloseModal();
            EnsureKit();
            var items = new List<(string, string, bool, Action)>();
            string far = CarAtBay ? null : "Drive your car here first";
            for (int i = 0; i < KitParts.Length; i++)
            {
                int k = i;
                items.Add((KitParts[i].name, far ?? KitParts[i].styles[Save.kit[i]], far == null, () => OpenKitPart(k)));
            }
            items.Add(("Finish", far ?? KitFinishes[Mathf.Clamp(Save.kitFinish, 0, KitFinishes.Length - 1)].name, far == null, OpenKitFinish));
            Tiles("Body kit  ·  " + MyCar.Spec.Full, items, 4);
        }

        void OpenKitPart(int part)
        {
            Hud.CloseModal();
            var p = KitParts[part];
            var items = new List<(string, string, bool, Action)>();
            for (int s = 0; s < p.styles.Length; s++)
            {
                int st = s, cost = Shop(p.cost[s]);
                bool on = Save.kit[part] == s;
                items.Add((p.styles[s], on ? "Installed" : cost == 0 ? "Free" : "$" + cost.ToString("N0"), !on && CanBuy(Save, cost), () =>
                {
                    if (cost > 0) PayBusiness(cost, p.name);
                    Save.kit[part] = st;
                    ApplyMods(MyCar);
                    Burst(MyCar.transform.position + Vector3.up * 1.4f, Hud.Gold);
                    Sfx("impactTin_medium_001", 0.5f);
                    Hud.CloseModal(); OpenKitPart(part);
                }));
            }
            Tiles(p.name + "  ·  " + MyCar.Spec.Full, items, p.styles.Length > 3 ? 3 : p.styles.Length);
        }

        void OpenKitFinish()
        {
            Hud.CloseModal();
            var items = new List<(string, string, bool, Action)>();
            int cost = Shop(300);
            for (int f = 0; f < KitFinishes.Length; f++)
            {
                int ff = f;
                bool on = Save.kitFinish == f;
                items.Add((KitFinishes[f].name, on ? "Current" : "$" + cost, !on && CanBuy(Save, cost), () =>
                {
                    PayBusiness(cost, "Kit paint");
                    Save.kitFinish = ff;
                    ApplyMods(MyCar);
                    Hud.CloseModal(); OpenKitFinish();
                }));
            }
            Tiles("Body kit finish", items, 3);
        }

        /// Builds the kit onto a car. Called from ApplyMods.
        void BuildKit(Car c)
        {
            EnsureKit();
            var old = c.transform.Find("Body kit"); if (old != null) Destroy(old.gameObject);
            bool any = false; foreach (var v in Save.kit) if (v > 0) any = true;
            if (!any) return;
            var root = new GameObject("Body kit").transform;
            root.SetParent(c.transform, false);
            var b = Catalog.LocalBounds(c.transform, c.Body);
            float w = b.size.x, L = b.size.z, H = b.size.y, y0 = b.min.y, front = b.max.z, back = b.min.z, cz = b.center.z;
            string fin = KitFinishes[Mathf.Clamp(Save.kitFinish, 0, KitFinishes.Length - 1)].hex;
            Color kc = string.IsNullOrEmpty(fin) ? (string.IsNullOrEmpty(Save.carPaint) ? Shapes.Hex(c.Spec.Paint) : Shapes.Hex(Save.carPaint)) : Shapes.Hex(fin);
            var kit = Shapes.Mat(kc, 0.75f);
            var carbon = Shapes.Mat(Shapes.Hex("#16171B"), 0.8f);
            var chrome = Shapes.Mat(Shapes.Hex("#C9CDD4"), 0.95f);
            var black = Shapes.Mat(Shapes.Hex("#0B0B0E"), 0.2f);
            var accent = Shapes.Glow(Save.kitFinish >= 2 ? kc : Shapes.Hex("#E8B84A"));
            GameObject Box(Vector3 at, Vector3 size, Material m, string n, float r = 0.02f) { var g = Shapes.RoundedBox(root, at, size, m, n, false, r); g.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return g; }

            // Front.
            int fr = Save.kit[0];
            if (fr >= 1) Box(new Vector3(0, y0 + 0.1f, front - 0.06f), new Vector3(w * 0.94f, 0.045f, 0.34f), carbon, "Splitter", 0.015f);
            if (fr == 2)
            {
                Box(new Vector3(0, y0 + 0.27f, front - 0.02f), new Vector3(w * 0.96f, 0.26f, 0.12f), kit, "Bumper", 0.05f);
                Box(new Vector3(0, y0 + 0.28f, front + 0.04f), new Vector3(w * 0.5f, 0.14f, 0.02f), black, "Intake", 0.02f);
                foreach (var sx in new[] { -1f, 1f })
                {
                    var cn = Box(new Vector3(sx * w * 0.44f, y0 + 0.24f, front - 0.04f), new Vector3(0.24f, 0.03f, 0.14f), carbon, "Canard", 0.01f);
                    cn.transform.localRotation = Quaternion.Euler(0, sx * 18, sx * -14);
                }
            }
            // Side skirts.
            int sk = Save.kit[1];
            if (sk >= 1)
                foreach (var sx in new[] { -1f, 1f })
                {
                    Box(new Vector3(sx * (w / 2 + 0.01f), y0 + 0.13f, cz), new Vector3(sk == 2 ? 0.12f : 0.07f, 0.13f, L * 0.5f), kit, "Skirt", 0.03f);
                    if (sk == 2) Box(new Vector3(sx * (w / 2 + 0.075f), y0 + 0.11f, cz), new Vector3(0.01f, 0.02f, L * 0.46f), accent, "Accent", 0.005f);
                }
            // Fender flares / widebody.
            int fe = Save.kit[2];
            if (fe >= 1)
                foreach (var sx in new[] { -1f, 1f })
                    foreach (var zz in new[] { cz + L * 0.31f, cz - L * 0.31f })
                    {
                        float t = fe == 2 ? 0.14f : 0.08f;
                        var f = Box(new Vector3(sx * (w / 2 + t / 2 - 0.02f), y0 + H * 0.34f, zz), new Vector3(t, H * 0.24f, L * 0.24f), fe == 2 ? kit : carbon, "Flare", 0.05f);
                        f.transform.localRotation = Quaternion.Euler(0, 0, sx * -6);
                        if (fe == 2) foreach (var dz in new[] { -0.1f, 0.1f }) Box(new Vector3(sx * (w / 2 + t - 0.01f), y0 + H * 0.4f, zz + dz * L), new Vector3(0.012f, 0.02f, 0.02f), chrome, "Rivet", 0.005f);
                    }
            // Hood.
            int ho = Save.kit[3];
            float hoodY = y0 + H * 0.6f, hoodZ = front - L * 0.2f;
            if (ho == 1)
            {
                Box(new Vector3(0, hoodY + 0.02f, hoodZ), new Vector3(w * 0.3f, 0.1f, L * 0.18f), kit, "Scoop", 0.04f);
                Box(new Vector3(0, hoodY + 0.04f, hoodZ + L * 0.09f), new Vector3(w * 0.24f, 0.06f, 0.02f), black, "Scoop mouth", 0.01f);
            }
            if (ho == 2) for (int v = 0; v < 4; v++) foreach (var sx in new[] { -1f, 1f }) Box(new Vector3(sx * w * 0.18f, hoodY + 0.01f, hoodZ - L * 0.06f + v * 0.09f), new Vector3(w * 0.16f, 0.02f, 0.035f), black, "Vent", 0.005f);
            // Spoiler.
            int sp = Save.kit[4];
            float deck = y0 + H * 0.64f;
            if (sp == 1) { var d = Box(new Vector3(0, deck + 0.04f, back + 0.12f), new Vector3(w * 0.84f, 0.05f, 0.22f), kit, "Ducktail", 0.02f); d.transform.localRotation = Quaternion.Euler(-14, 0, 0); }
            if (sp >= 2)
            {
                float wh = sp == 2 ? 0.26f : sp == 3 ? 0.42f : 0.5f, ww = sp == 4 ? w * 1.0f : w * 0.88f, wd = sp == 4 ? 0.5f : 0.38f;
                var wing = Box(new Vector3(0, deck + wh, back + 0.28f), new Vector3(ww, 0.05f, wd), sp == 2 ? kit : carbon, "Wing", 0.02f);
                wing.transform.localRotation = Quaternion.Euler(-6, 0, 0);
                if (sp == 4) Box(new Vector3(0, deck + wh + 0.07f, back + 0.18f), new Vector3(ww, 0.035f, 0.18f), carbon, "Gurney", 0.01f);
                foreach (var sx in new[] { -1f, 1f })
                {
                    if (sp == 3) { var s = Box(new Vector3(sx * w * 0.26f, deck + wh * 0.55f, back + 0.22f), new Vector3(0.05f, wh * 0.95f, 0.1f), chrome, "Swan neck", 0.02f); s.transform.localRotation = Quaternion.Euler(-24, 0, 0); }
                    else Box(new Vector3(sx * w * 0.28f, deck + wh * 0.5f, back + 0.3f), new Vector3(0.05f, wh, 0.12f), carbon, "Strut", 0.01f);
                    if (sp >= 3) Box(new Vector3(sx * ww / 2, deck + wh, back + 0.28f), new Vector3(0.025f, 0.2f, wd + 0.06f), kit, "Endplate", 0.01f);
                }
            }
            // Exhaust.
            int ex = Save.kit[5];
            void Tip(float x, float r) { var t = Shapes.Cylinder(root, new Vector3(x, y0 + 0.2f, back - 0.04f), new Vector3(r, 0.08f, r), chrome, "Tip"); t.transform.localRotation = Quaternion.Euler(90, 0, 0); var hole = Shapes.Cylinder(root, new Vector3(x, y0 + 0.2f, back - 0.12f), new Vector3(r * 0.75f, 0.01f, r * 0.75f), black, "Hole"); hole.transform.localRotation = Quaternion.Euler(90, 0, 0); }
            if (ex == 1) { Tip(-w * 0.32f, 0.11f); Tip(w * 0.32f, 0.11f); }
            if (ex == 2) foreach (var x in new[] { -0.38f, -0.26f, 0.26f, 0.38f }) Tip(x * w, 0.09f);
            if (ex == 3) { Tip(-0.08f, 0.12f); Tip(0.08f, 0.12f); }
            if (ex == 4) foreach (var sx in new[] { -1f, 1f }) { var p = Shapes.Cylinder(root, new Vector3(sx * (w / 2 + 0.08f), y0 + 0.16f, cz - L * 0.05f), new Vector3(0.07f, L * 0.2f, 0.07f), chrome, "Side pipe"); p.transform.localRotation = Quaternion.Euler(90, 0, 0); }
            // Rear diffuser.
            int re = Save.kit[6];
            if (re >= 1)
            {
                Box(new Vector3(0, y0 + 0.09f, back + 0.1f), new Vector3(w * 0.8f, 0.05f, 0.3f), carbon, "Diffuser", 0.01f);
                for (int f = -2; f <= 2; f++) Box(new Vector3(f * w * 0.14f, y0 + 0.15f, back + 0.06f), new Vector3(0.025f, 0.12f, 0.26f), carbon, "Fin", 0.005f);
                if (re == 2) Box(new Vector3(w * 0.3f, y0 + 0.22f, back - 0.05f), new Vector3(0.05f, 0.1f, 0.08f), Shapes.Mat(Shapes.Hex("#D9302C"), 0.6f), "Tow hook", 0.01f);
            }
            // Lights.
            int li = Save.kit[7];
            if (li == 1 || li == 3)
                foreach (var sx in new[] { -1f, 1f })
                {
                    var ring = Shapes.Cylinder(root, new Vector3(sx * w * 0.33f, y0 + H * 0.42f, front + 0.005f), new Vector3(0.13f, 0.008f, 0.13f), Shapes.Glow(Shapes.Hex("#DDF2FF")), "Halo");
                    ring.transform.localRotation = Quaternion.Euler(90, 0, 0);
                    var inner = Shapes.Cylinder(root, new Vector3(sx * w * 0.33f, y0 + H * 0.42f, front + 0.012f), new Vector3(0.1f, 0.008f, 0.1f), black, "Halo inner");
                    inner.transform.localRotation = Quaternion.Euler(90, 0, 0);
                }
            if (li >= 2) Box(new Vector3(0, b.max.y + 0.06f, cz + L * 0.08f), new Vector3(w * 0.7f, 0.08f, 0.1f), Shapes.Glow(Shapes.Hex("#FFF6D8")), "Light bar", 0.03f);
            // Stripes.
            int stp = Save.kit[8];
            var stripe = Shapes.Mat(string.IsNullOrEmpty(fin) || Save.kitFinish == 0 ? Shapes.Hex("#F2F2F2") : kc, 0.5f);
            if (stp == 1 || stp == 3)
                foreach (var sx in new[] { -0.09f, 0.09f })
                {
                    Box(new Vector3(sx * w, hoodY + 0.006f, front - L * 0.17f), new Vector3(w * 0.1f, 0.006f, L * 0.28f), stripe, "Hood stripe", 0.002f);
                    Box(new Vector3(sx * w, b.max.y + 0.004f, cz - L * 0.02f), new Vector3(w * 0.1f, 0.006f, L * 0.22f), stripe, "Roof stripe", 0.002f);
                }
            if (stp >= 2) foreach (var sx in new[] { -1f, 1f }) Box(new Vector3(sx * (w / 2 + 0.004f), y0 + H * 0.36f, cz), new Vector3(0.006f, 0.07f, L * 0.62f), stripe, "Side stripe", 0.002f);
            // Roof.
            int ro = Save.kit[9];
            if (ro == 1) { Box(new Vector3(0, b.max.y + 0.05f, cz + L * 0.06f), new Vector3(w * 0.22f, 0.1f, L * 0.16f), kit, "Roof scoop", 0.04f); Box(new Vector3(0, b.max.y + 0.06f, cz + L * 0.14f), new Vector3(w * 0.18f, 0.06f, 0.02f), black, "Roof mouth", 0.01f); }
            if (ro == 2) { var rs = Box(new Vector3(0, b.max.y - 0.02f, cz - L * 0.12f), new Vector3(w * 0.7f, 0.04f, 0.2f), kit, "Roof spoiler", 0.015f); rs.transform.localRotation = Quaternion.Euler(-10, 0, 0); }
        }

        // Screenshots: a full kit in the service bay, front and back, the menu, then at night with neon.
        System.Collections.IEnumerator KitShots(Func<string, float, System.Collections.IEnumerator> snap)
        {
            void Cam(Vector3 focus, float yaw, float pitch, float dist) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = focus; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = dist; }
            Hud.CloseModal();
            You.ResetAll();
            if (InCar) ExitCar();
            Save.money = 90000; Save.minute = 13 * 60;
            SaveCar();
            UnblockCar();
            Save.carPaint = Paints[2].hex; Save.carGlow = Glows[0].hex; Save.nitrous = 1;
            Save.kit = new[] { 2, 2, 2, 2, 3, 2, 2, 3, 1, 1 }; Save.kitFinish = 0;
            RebuildCar();
            MyCar.transform.SetPositionAndRotation(BayAt, Quaternion.Euler(0, 180, 0));
            MyCar.Stop();
            You.Place(bayThing.Stand, 270);
            Cam(BayAt + new Vector3(0, 0.5f, 0), 140, 14, 7.5f);
            yield return snap("230-kit-front", 2f);
            Cam(BayAt + new Vector3(0, 0.5f, 0), 330, 14, 7.5f);
            yield return snap("231-kit-rear", 1.5f);
            OpenBodyKit();
            yield return snap("232-kit-menu", 1.2f);
            OpenKitPart(4);
            yield return snap("233-kit-wings", 1.2f);
            Hud.CloseModal();
            Save.kit = new[] { 1, 1, 1, 1, 1, 1, 1, 1, 2, 0 }; Save.kitFinish = 2; Save.carPaint = Paints[5].hex;
            ApplyMods(MyCar);
            Save.minute = 22 * 60;
            Cam(BayAt + new Vector3(0, 0.4f, 0), 210, 12, 7f);
            yield return snap("234-kit-night", 2f);
            // Tipsy after a few drinks.
            Save.buzz = 4f; CameraRig.Woozy = 0.85f;
            Cam(BayAt + new Vector3(0, 0.6f, 0), 170, 10, 6f);
            yield return snap("235-tipsy", 1.5f);
            Save.buzz = 0; CameraRig.Woozy = 0;
            yield return CapyShots(snap);
        }
    }
}

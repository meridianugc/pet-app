using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The garage at one of your homes away from Maple Lane, built the way its neighborhood builds. The
    /// floor in the middle is the car elevator down to the vault.
    ///
    /// Its own space: middle of the elevator at 0, door toward -z. There's no hole in the hillside under it:
    /// for a ride, a copy with the same walls and a real shaft stands out by the other rooms, and with the
    /// door shut you go from one to the other without being able to tell.
    public class HomeGarage
    {
        public const float In = 6.6f, Deep = 9.6f, High = 3.0f, DoorW = 3.7f, DoorH = 2.5f, Wall = 0.24f;
        public Transform Root, Door, Plate; public GameObject Shaft; public Light Beacon;
        public Thing DoorThing, Panel; public HomePlace Home; public readonly List<Rect> Solids = new List<Rect>();
        public float Open; public Abroad.Land Land;

        class Style { public Material Out, Trim, Roof, Base, Panel, Inside; public int Top; public string Sign; }   // Top: 0 flat, 1 gable, 2 hipped tile

        static Style StyleOf(string kind, int k)
        {
            string Pick(params string[] a) => a[k % a.Length];
            switch (kind)
            {
                case "cabin": return new Style { Out = Surf.Get("timber", Pick("#8A5E3C", "#7A5233", "#96683F")), Trim = Shapes.Mat(Shapes.Hex("#3E2A1C"), 0.2f), Roof = Surf.Get("snow", "#E9EEF4") ?? Surf.Get("shingle", "#3F4A44"), Base = Surf.Get("ashlar", "#8B867C"), Panel = Surf.Get("boards", "#5B3C26"), Inside = Surf.Get("boards", "#B98A5E"), Top = 1, Sign = "#3E2A1C" };
                case "dutch": return new Style { Out = Surf.Get("brick", Pick("#7A4636", "#5E3A30", "#A0503A")), Trim = Shapes.Mat(Shapes.Hex("#F4F1E6"), 0.25f), Roof = Surf.Get("shingle", "#4E555E"), Base = Surf.Get("ashlar", "#8E8A82"), Panel = Surf.Get("boards", Pick("#1F4E3C", "#1F3A5E", "#23262B")), Inside = Surf.Get("plaster", "#EDE8DA"), Top = 1, Sign = "#1F3A5E" };
                case "swiss": { var g = StyleOf("german", new[] { 3, 5, 6, 7 }[k % 4]); g.Roof = Surf.Get(k < 2 ? "shingle" : "slabs", "#565C62"); g.Sign = "#C8202E"; return g; }
                case "czech": { var g = StyleOf("german", new[] { 6, 1, 0, 3 }[k % 4]); g.Sign = "#1F4E9A"; return g; }
                case "norwegian": { var g = StyleOf("london", new[] { 2, 4, 1, 3 }[k % 4]); g.Sign = "#1F3F6E"; return g; }
                case "croatian": { var g = StyleOf("spanish", new[] { 4, 1, 0 }[k % 3]); g.Sign = "#C8322E"; return g; }
                case "serbian": { var g = StyleOf(k % 3 == 1 ? "polish" : "austrian", new[] { 1, 2, 3 }[k % 3]); g.Sign = "#A8283A"; return g; }
                case "romanian": { var g = StyleOf(k % 3 == 2 ? "cabin" : "austrian", new[] { 4, 5, 8 }[k % 3]); g.Sign = "#1F3F8E"; return g; }
                case "turkish": { var g = StyleOf("austrian", new[] { 5, 4, 2 }[k % 3]); g.Sign = "#C8202E"; return g; }
                case "capital": { var (way, no) = new[] { ("cabin", 1), ("austrian", 3), ("german", 1), ("german", 5), ("german", 6), ("austrian", 4), ("polish", 1), ("spanish", 1), ("austrian", 2), ("german", 0), ("spanish", 4) }[k % 11]; var g = StyleOf(way, no); g.Sign = Pick("#0072CE", "#9E3039", "#006A44", "#00A3E0", "#C8322E", "#1F3F8E"); return g; }
                case "greek": { var g = StyleOf("spanish", new[] { 1, 4, 0 }[k % 3]); g.Sign = "#1F5FA8"; return g; }
                case "icelandic": { var g = StyleOf("london", new[] { 4, 2, 1 }[k % 3]); g.Sign = "#02529C"; return g; }
                case "finnish": { var g = StyleOf("london", new[] { 2, 1, 4 }[k % 3]); g.Sign = "#0B3C8C"; return g; }
                case "portuguese": { var g = StyleOf("london", new[] { 3, 1, 4, 0 }[k % 4]); g.Sign = "#2E6E4E"; return g; }
                case "spanish": { var g = StyleOf("london", new[] { 1, 3, 0, 4 }[k % 4]); g.Sign = "#C8202E"; return g; }
                case "dubai": { var g = StyleOf("london", new[] { 4, 1, 3 }[k % 3]); g.Sign = "#C8A24A"; return g; }
                case "newyork": { var g = StyleOf("london", new[] { 2, 0, 4 }[k % 3]); g.Sign = "#F2B21E"; return g; }
                case "polish": { var g = StyleOf("german", new[] { 2, 0, 4, 7 }[k % 4]); g.Sign = "#C8102E"; return g; }
                case "hungarian": { var g = StyleOf("german", new[] { 1, 6, 5, 2 }[k % 4]); g.Sign = "#477050"; return g; }
                case "austrian": { var g = StyleOf("german", new[] { 4, 1, 3, 7 }[k % 4]); g.Sign = "#6E1F24"; return g; }
                case "german": return new Style { Out = k == 0 || k == 2 ? Surf.Get("brick", Pick("#A85E44", "#A85E44", "#8E4E3C")) : k >= 6 ? Surf.Get("boards", "#8E6238") : Surf.Get("stucco", Pick("#D9CDB2", "#E3D6B8", "#D9CDB2", "#EDE9DE", "#EAD9A8", "#DDE4DC")), Trim = Shapes.Mat(Shapes.Hex(k == 0 || k == 2 ? "#23262B" : "#EFE8D6"), 0.25f), Roof = k >= 6 ? Surf.Get("shingle", "#6E5A48") : Surf.Get("rooftile", "#A0563E"), Base = Surf.Get("ashlar", "#8A8680"), Panel = Surf.Get("boards", Pick("#23262B", "#2F4A3A", "#3A3D42", "#24405E", "#6E4A2A", "#4E6A5A", "#6E4A2A", "#2F4A3A")), Inside = Surf.Get("plaster", "#EFE9DA"), Top = 1, Sign = "#17261F" };
                case "belgian": return new Style { Out = k == 0 || k == 4 ? Surf.Get("ashlar", "#DDD3BC") : Surf.Get("brick", Pick("#9A5A42", "#A8583E", "#A2523A", "#B08A5C")), Trim = Shapes.Mat(Shapes.Hex(k == 1 || k == 5 ? "#23262B" : "#EAE2CE"), 0.25f), Roof = Surf.Get("shingle", "#4A525C"), Base = Surf.Get("ashlar", "#8A8E92"), Panel = Surf.Get("boards", Pick("#1F4E3C", "#23262B", "#6E1F24", "#2F4A3A", "#17263F", "#3A3D42")), Inside = Surf.Get("plaster", "#EFE8D8"), Top = 1, Sign = "#1F4E3C" };
                case "japan": return new Style { Out = k % 2 == 0 ? Surf.Get("concrete", "#A9ADAF") : Surf.Get("siding", "#4E3828"), Trim = Shapes.Mat(Shapes.Hex(k % 2 == 0 ? "#2B2D31" : "#3A2A1E"), 0.3f), Roof = Surf.Get("shingle", "#565E68"), Base = Surf.Get("ashlar", "#7E7A70"), Panel = Surf.Get("boards", k % 2 == 0 ? "#2B2D31" : "#5E4632"), Inside = Surf.Get("plaster", "#EFE8D6"), Top = k % 2 == 0 ? 0 : 1, Sign = "#2A1E16" };
                case "london": return new Style { Out = Surf.Get("brick", Pick("#8E6B4C", "#A44A34", "#94493A")), Trim = Shapes.Mat(Shapes.Hex("#F4F1E8"), 0.25f), Roof = Surf.Get("shingle", "#565C64"), Base = Surf.Get("ashlar", "#C9C1AE"), Panel = Surf.Get("boards", Pick("#1F2A44", "#1C1E22", "#2F4A3E")), Inside = Surf.Get("plaster", "#EDEAE0"), Top = k == 1 ? 0 : 1, Sign = "#1F2A44" };
                case "paris": return new Style { Out = Surf.Get("ashlar", "#DDD2BA"), Trim = Surf.Get("concrete", "#EDE5D3"), Roof = Surf.Get("brushed", "#7C8894"), Base = Surf.Get("ashlar", "#B8AC94"), Panel = Surf.Get("boards", "#1F3A34"), Inside = Surf.Get("plaster", "#EDE8DC"), Top = 0, Sign = "#1B2F63" };
                case "italy": return new Style { Out = Surf.Get("stucco", Pick("#E3B77E", "#E9CFA3", "#D9A067", "#E6C08E")), Trim = Surf.Get("concrete", "#E9DDC6"), Roof = Surf.Get("shingle", "#B8664A"), Base = Surf.Get("ashlar", "#B9A88A"), Panel = Surf.Get("boards", "#4A5D3E"), Inside = Surf.Get("stucco", "#F0DDB8"), Top = 2, Sign = "#A2452F" };
                case "sweden": return new Style { Out = Surf.Get("siding", Pick("#9E3529", "#D8A83E", "#8F3026")), Trim = Shapes.Mat(Shapes.Hex("#F7F5EE"), 0.25f), Roof = k == 5 ? Surf.Get("snow", "#E9EEF4") ?? Surf.Get("shingle", "#33363B") : Surf.Get("shingle", "#33363B"), Base = Surf.Get("ashlar", "#85868A"), Panel = Surf.Get("boards", "#F4F2EA"), Inside = Surf.Get("boards", "#ECEAE2"), Top = 1, Sign = "#2E5E8C" };
                case "west" when k > 0: return WestStyle(WestEstate.Home(k));
                case "west": return new Style { Out = Surf.Get("concrete", "#B9B5AC"), Trim = Shapes.Mat(Shapes.Hex("#2A2A2C"), 0.4f), Roof = Surf.Get("concrete", "#8F8B83"), Base = Surf.Get("ashlar", "#9A958A"), Panel = Surf.Get("timber", "#9C623A"), Inside = Surf.Get("plaster", "#EDEAE2"), Top = 0, Sign = "#5E4633" };
                case "tower": return new Style { Out = Surf.Get("slabs", "#4B5059"), Trim = Surf.Get("brushed", "#C8B89A"), Roof = Surf.Get("concrete", "#3A3F48"), Base = Surf.Get("concrete", "#6E737C"), Panel = Surf.Get("brushed", "#5B6068"), Inside = Surf.Get("concrete", "#8E9298"), Top = 0, Sign = "#1B1E24" };
                case "cottage": return new Style { Out = Surf.Get("shingle", "#8E9A8C"), Trim = Shapes.Mat(Shapes.Hex("#F5F2E8"), 0.25f), Roof = Surf.Get("shingle", "#4A4640"), Base = Surf.Get("ashlar", "#8D8A82"), Panel = Surf.Get("boards", "#3F5A4A"), Inside = Surf.Get("boards", "#E8E2D4"), Top = 1, Sign = "#3F5A4A" };
                case "villa": return new Style { Out = Surf.Get("stucco", "#F1EDE4"), Trim = Shapes.Mat(Shapes.Hex("#2A2D33"), 0.4f), Roof = Surf.Get("concrete", "#44484F"), Base = Surf.Get("slabs", "#A39C90"), Panel = Surf.Get("timber", "#9A6B42"), Inside = Surf.Get("plaster", "#EDEAE2"), Top = 0, Sign = "#2A2D33" };
            }
            return new Style { Out = k % 2 == 0 ? Surf.Get("shingle", Pick("#B9B6AC", "#8FA0A6", "#C9C2B2")) : Surf.Get("stucco", "#F2EEE4"), Trim = Shapes.Mat(Shapes.Hex("#FBFAF4"), 0.3f), Roof = k % 2 == 0 ? Surf.Get("shingle", "#5E646A") : Surf.Get("concrete", "#D9D5CA"), Base = Surf.Get("ashlar", "#B3A98F"), Panel = Surf.Get("timber", "#A9794B"), Inside = Surf.Get("boards", "#F0EDE4"), Top = k % 2 == 0 ? 1 : 0, Sign = "#1F8FB2" };
        }

        /// A garage that goes with the house beside it.
        static Style WestStyle(WestEstate.House h)
        {
            Material M(string hex, float gloss) => Shapes.Mat(Shapes.Hex(hex), gloss);
            switch (h.Look)
            {
                case "spanish": return new Style { Out = Surf.Get("stucco", "#F3ECDD"), Trim = Surf.Get("concrete", "#E4D4B8"), Roof = Surf.Get("rooftile", "#B8633F"), Base = Surf.Get("ashlar", "#C2AE8C"), Panel = Surf.Get("boards", "#5B3A26"), Inside = Surf.Get("stucco", "#F0E4CC"), Top = 2, Sign = "#A2452F" };
                case "glam": return new Style { Out = Surf.Get("stucco", "#F4F0E6"), Trim = M("#C8B27A", 0.6f), Roof = Surf.Get("slabs", "#D9D2C4"), Base = Surf.Get("ashlar", "#D3CBBB"), Panel = M("#23262A", 0.6f), Inside = Surf.Get("plaster", "#F3EFE6"), Top = 0, Sign = "#1F1F22" };
                case "beach": return new Style { Out = Surf.Get("siding", "#DCE6E6"), Trim = M("#FBFAF4", 0.3f), Roof = Surf.Get("shingle", "#6A7176"), Base = Surf.Get("ashlar", "#C6BCA4"), Panel = Surf.Get("timber", "#B98A5A"), Inside = Surf.Get("boards", "#F3F1EA"), Top = 1, Sign = "#1F8FB2" };
                case "cottage": return new Style { Out = Surf.Get("shingle", "#9AA79A"), Trim = M("#F5F2E8", 0.25f), Roof = Surf.Get("shingle", "#4A4640"), Base = Surf.Get("ashlar", "#9A9486"), Panel = Surf.Get("boards", "#40604F"), Inside = Surf.Get("boards", "#ECE6D8"), Top = 1, Sign = "#40604F" };
                case "desert": return new Style { Out = Surf.Get("stucco", h.K % 2 == 0 ? "#D9B48C" : "#D6C3A2"), Trim = M("#5B4634", 0.3f), Roof = Surf.Get("concrete", "#B79C7C"), Base = Surf.Get("ashlar", "#B08E68"), Panel = Surf.Get("timber", "#A4683C"), Inside = Surf.Get("stucco", "#EBDCC2"), Top = 0, Sign = "#A2542F" };
                case "ranch": return new Style { Out = Surf.Get("boards", h.K == 10 ? "#F4F2EC" : h.K == 9 ? "#C9B28E" : "#D8D2C2"), Trim = M("#26282B", 0.4f), Roof = Surf.Get("shingle", "#3C4146"), Base = Surf.Get("ashlar", "#C0A98A"), Panel = Surf.Get("timber", "#7A4E30"), Inside = Surf.Get("boards", "#E9E2D2"), Top = 1, Sign = "#7A2E22" };
                case "lodge": return new Style { Out = Surf.Get("timber", h.K % 2 == 0 ? "#8A5E3C" : "#7A5233"), Trim = M("#3E2A1C", 0.2f), Roof = Surf.Get("snow", "#E9EEF4") ?? Surf.Get("shingle", "#3F4A44"), Base = Surf.Get("ashlar", "#8B867C"), Panel = Surf.Get("boards", "#5B3C26"), Inside = Surf.Get("boards", "#B98A5E"), Top = 1, Sign = "#3E2A1C" };
            }
            return new Style { Out = Surf.Get("plaster", "#ECE8DE"), Trim = M("#24272B", 0.5f), Roof = Surf.Get("concrete", "#8F8B83"), Base = Surf.Get("ashlar", "#A9A498"), Panel = Surf.Get("timber", "#A8703F"), Inside = Surf.Get("plaster", "#EDEAE2"), Top = 0, Sign = "#24272B" };
        }

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        /// shaft: the copy that has the real shaft under it.
        public static HomeGarage Build(Transform parent, HomePlace home, Vector3 at, float yaw, bool shaft)
        {
            var g = new HomeGarage { Home = home }; var (kind, no) = EuroHome.StyleOf(home); var s = StyleOf(kind, no);
            g.Root = new GameObject(shaft ? "Garage elevator" : "Garage at " + home.Name).transform; g.Root.SetParent(parent, false); g.Root.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0));
            const float hx = In / 2, hz = Deep / 2, ox = hx + Wall, oz = hz + Wall;
            var steel = Shapes.Mat(Shapes.Hex("#8D949F"), 0.85f); var yellow = Shapes.Mat(Shapes.Hex("#F2C14E"), 0.4f); var dark = Shapes.Mat(Shapes.Hex("#15171C"), 0.2f); var tread = Shapes.Mat(Shapes.Hex("#6E747E"), 0.8f);
            var glow = Shapes.Glow(Shapes.Hex("#F2F8FF")); var floor = Surf.Get("concrete", "#7F848C"); var glass = Shapes.Glow(Shapes.Hex("#B9CBD3") * 0.55f);
            var k = new Kit();

            // ----- Floor, with the elevator's opening -----
            const float px = 1.55f, pz = 2.75f, top = 0.03f;
            void Slab(float x0, float x1, float z0, float z1) => k.Box(floor, V((x0 + x1) / 2, top - 0.3f, (z0 + z1) / 2), V(x1 - x0, 0.6f, z1 - z0));
            Slab(-hx, -px, -oz, hz); Slab(px, hx, -oz, hz); Slab(-px, px, -oz, -pz); Slab(-px, px, pz, hz);
            foreach (int e in new[] { -1, 1 })
            {
                k.Box(yellow, V(e * (px + 0.09f), top + 0.004f, 0), V(0.16f, 0.008f, pz * 2 + 0.34f)); k.Box(yellow, V(0, top + 0.004f, e * (pz + 0.09f)), V(px * 2, 0.008f, 0.16f));
                for (int i = 0; i < 8; i++) k.Box(dark, V(-1.4f + i * 0.4f, top + 0.009f, e * (pz + 0.09f)), V(0.13f, 0.004f, 0.17f));
            }

            // ----- Walls: outside skin, inside skin, base course, corner boards -----
            void WallRun(Material m, float a0, float a1, float y0, float y1, int side, float off, float t)      // side 0 back, 1 front, 2 left, 3 right
            {
                float c = (a0 + a1) / 2, l = a1 - a0, y = (y0 + y1) / 2, h = y1 - y0; if (l <= 0 || h <= 0) return;
                if (side < 2) k.Box(m, V(c, y, (side == 0 ? 1 : -1) * (hz + off)), V(l, h, t), 0, 0.5f, true, true); else k.Box(m, V((side == 3 ? 1 : -1) * (hx + off), y, c), V(t, h, l), 0, 0.5f, true, true);
            }
            foreach (var (m, off, t, ext) in new[] { (s.Inside, 0.06f, 0.12f, 0f), (s.Out, 0.18f, 0.12f, Wall) })
            {
                WallRun(m, -hx - ext, hx + ext, -0.7f, High, 0, off, t); WallRun(m, -hz - ext, hz + ext, -0.7f, High, 2, off, t);
                // The right wall has a long high window.
                WallRun(m, -hz - ext, hz + ext, -0.7f, 1.55f, 3, off, t); WallRun(m, -hz - ext, hz + ext, 2.25f, High, 3, off, t); WallRun(m, -hz - ext, -2.2f, 1.55f, 2.25f, 3, off, t); WallRun(m, 2.2f, hz + ext, 1.55f, 2.25f, 3, off, t);
                WallRun(m, -hx - ext, -DoorW / 2, -0.7f, High, 1, off, t); WallRun(m, DoorW / 2, hx + ext, -0.7f, High, 1, off, t); WallRun(m, -DoorW / 2, DoorW / 2, DoorH, High, 1, off, t);
            }
            WallRun(s.Base, -ox - 0.03f, ox + 0.03f, -0.7f, 0.42f, 0, 0.21f, 0.12f); foreach (int e in new[] { 2, 3 }) WallRun(s.Base, -oz - 0.03f, oz + 0.03f, -0.7f, 0.42f, e, 0.21f, 0.12f);
            WallRun(s.Base, -ox - 0.03f, -DoorW / 2 - 0.16f, -0.7f, 0.42f, 1, 0.21f, 0.12f); WallRun(s.Base, DoorW / 2 + 0.16f, ox + 0.03f, -0.7f, 0.42f, 1, 0.21f, 0.12f);
            foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) k.Box(s.Trim, V(e * ox, High / 2 + 0.2f, f * oz), V(0.16f, High - 0.42f, 0.16f));
            // Window: frame, mullions, frosted glass.
            k.Box(glass, V(hx + 0.12f, 1.9f, 0), V(0.03f, 0.7f, 4.4f), 0, 0.5f, true, true); foreach (float o in new[] { hx - 0.01f, ox + 0.01f }) { foreach (float y in new[] { 1.52f, 2.28f }) k.Box(s.Trim, V(o, y, 0), V(0.05f, 0.09f, 4.6f), 0, 0.5f, true, true); for (int i = 0; i <= 4; i++) k.Box(s.Trim, V(o, 1.9f, -2.2f + i * 1.1f), V(0.05f, 0.7f, 0.07f)); }
            // Door frame, and a pair of lamps either side.
            foreach (int e in new[] { -1, 1 })
            {
                k.Box(s.Trim, V(e * (DoorW / 2 + 0.07f), DoorH / 2, -oz - 0.02f), V(0.18f, DoorH, 0.12f)); float lx = e * (DoorW / 2 + 0.62f);
                k.Box(dark, V(lx, 2.0f, -oz - 0.05f), V(0.12f, 0.3f, 0.06f), 0, 0.5f, true, true); k.Box(Shapes.Glow(Shapes.Hex("#FFD9A0")), V(lx, 1.98f, -oz - 0.13f), V(0.12f, 0.2f, 0.1f), 0, 0.5f, true, true); k.Box(dark, V(lx, 2.12f, -oz - 0.13f), V(0.17f, 0.04f, 0.15f), 0, 0.5f, true, true); k.Box(dark, V(lx, 1.86f, -oz - 0.13f), V(0.15f, 0.03f, 0.13f), 0, 0.5f, true, true);
            }
            k.Box(s.Trim, V(0, DoorH + 0.09f, -oz - 0.02f), V(DoorW + 0.34f, 0.18f, 0.12f), 0, 0.5f, true, true);

            // ----- Ceiling and roof -----
            k.Box(s.Inside, V(0, High + 0.05f, 0), V(In + 0.2f, 0.1f, Deep + 0.2f), 0, 0.5f, true, true);
            foreach (float z in new[] { -3.0f, 0f, 3.0f }) { k.Box(steel, V(0, High - 0.02f, z), V(3.4f, 0.05f, 0.3f), 0, 0.5f, true, true); k.Box(glow, V(0, High - 0.05f, z), V(3.2f, 0.02f, 0.2f), 0, 0.5f, true, true); }
            Roof(k, s, ox, oz);

            // ----- What a garage has in it -----
            var wood = Surf.Get("timber", "#A37A4E"); var red = Shapes.Mat(Shapes.Hex("#C8322B"), 0.5f);
            k.Box(wood, V(-hx + 0.32f, 0.9f, 2.6f), V(0.6f, 0.07f, 2.6f), 0, 0.5f, true, true); foreach (float z in new[] { 1.4f, 3.8f }) k.Box(steel, V(-hx + 0.32f, 0.45f, z), V(0.5f, 0.88f, 0.08f)); k.Box(red, V(-hx + 0.34f, 0.42f, 2.6f), V(0.52f, 0.72f, 0.9f)); for (int i = 0; i < 4; i++) k.Box(steel, V(-hx + 0.61f, 0.18f + i * 0.17f, 2.6f), V(0.02f, 0.02f, 0.7f));
            k.Box(Surf.Get("boards", "#8A7258"), V(-hx + 0.03f, 1.65f, 2.6f), V(0.03f, 1.0f, 2.5f)); for (int i = 0; i < 9; i++) k.Box(i % 3 == 0 ? red : steel, V(-hx + 0.06f, 1.62f + (i % 2) * 0.12f, 1.6f + i * 0.25f), V(0.03f, 0.3f + i % 3 * 0.1f, 0.05f));
            for (int y = 0; y < 3; y++) k.Box(steel, V(hx - 0.24f, 0.5f + y * 0.45f, -3.6f), V(0.42f, 0.03f, 1.8f), 0, 0.5f, true, true); foreach (float z in new[] { -4.45f, -2.75f }) k.Box(steel, V(hx - 0.24f, 0.72f, z), V(0.4f, 1.44f, 0.04f));
            string[] tins = { "#2E6FBF", "#E0B040", "#3DA35D", "#C8322B", "#EDEFF3" }; for (int i = 0; i < 12; i++) k.Cyl(Shapes.Mat(Shapes.Hex(tins[i % 5]), 0.4f), V(hx - 0.26f, 0.52f + i % 3 * 0.45f, -4.2f + i * 0.125f), 0.085f, 0.24f, 14);
            for (int i = 0; i < 4; i++) { k.Cyl(dark, V(hx - 0.5f, 0.03f + i * 0.21f, 3.9f), 0.33f, 0.2f, 22); k.Cyl(steel, V(hx - 0.5f, 0.032f + i * 0.21f, 3.9f), 0.17f, 0.202f, 16); }
            k.Box(dark, V(-hx + 0.05f, 1.35f, -3.9f), V(0.07f, 0.42f, 0.3f)); k.Box(Shapes.Glow(Shapes.Hex("#5CE1E6")), V(-hx + 0.09f, 1.44f, -3.9f), V(0.01f, 0.12f, 0.2f)); k.Box(Shapes.Glow(Shapes.Hex("#3DDC97")), V(-hx + 0.09f, 1.25f, -3.9f), V(0.01f, 0.07f, 0.07f));
            k.Build(g.Root, "Garage", true, true);
            Town.Sign(g.Root.TransformPoint(V(0, DoorH + 0.33f, -oz - 0.05f)), yaw, home.Name.ToUpperInvariant(), s.Sign, Mathf.Clamp(home.Name.Length * 0.17f, 1.8f, 3.6f), 0.27f, g.Root);

            // ----- The roll-up door -----
            g.Door = new GameObject("Garage door").transform; g.Door.SetParent(g.Root, false); g.Door.localPosition = V(0, DoorH, -hz - 0.06f);
            var dk = new Kit(); for (int i = 0; i < 5; i++) { dk.Box(s.Panel, V(0, -0.25f - i * 0.5f, 0), V(DoorW, 0.485f, 0.07f), 0, 0.5f, true, true); if (i != 1) foreach (int e in new[] { -1, 1 }) dk.Box(s.Trim, V(e * DoorW / 4, -0.25f - i * 0.5f, -0.04f), V(DoorW / 2 - 0.3f, 0.3f, 0.015f), 0, 0.5f, true, true); else for (int j = 0; j < 4; j++) dk.Box(glass, V(-1.35f + j * 0.9f, -0.75f, -0.04f), V(0.7f, 0.28f, 0.02f), 0, 0.5f, true, true); }
            dk.Box(steel, V(0, -2.2f, -0.07f), V(0.3f, 0.04f, 0.05f), 0, 0.5f, true, true); dk.Build(g.Door, "Panels", true, true);

            // ----- The elevator plate -----
            g.Plate = new GameObject("Elevator plate").transform; g.Plate.SetParent(g.Root, false); g.Plate.localPosition = V(0, 0, 0);
            var pk = new Kit(); pk.Box(steel, V(0, -0.03f, 0), V(3.0f, 0.1f, 5.4f)); for (int i = -6; i <= 6; i++) pk.Box(tread, V(0, 0.023f, i * 0.4f), V(2.7f, 0.006f, 0.05f)); pk.Build(g.Plate, "Plate", false, true);
            var l = new GameObject("Garage light").AddComponent<Light>(); l.transform.SetParent(g.Root, false); l.transform.localPosition = V(0, 2.5f, 0.4f); l.type = LightType.Point; l.range = 9; l.intensity = 1.5f; l.color = Shapes.Hex("#F2F8FF"); l.shadows = LightShadows.None;
            var b = Shapes.Ball(g.Root, g.Root.TransformPoint(V(-1.2f, High - 0.14f, -hz + 0.3f)), 0.15f, Shapes.Glow(Shapes.Hex("#FFB020")), "Beacon"); b.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            g.Beacon = new GameObject("Beacon light").AddComponent<Light>(); g.Beacon.transform.SetParent(g.Root, false); g.Beacon.transform.localPosition = V(-1.2f, High - 0.4f, -hz + 0.5f); g.Beacon.type = LightType.Point; g.Beacon.range = 6; g.Beacon.intensity = 0; g.Beacon.color = Shapes.Hex("#FFB020"); g.Beacon.shadows = LightShadows.None;
            g.SetDoor(0);
            return g;
        }

        static void Roof(Kit k, Style s, float ox, float oz)
        {
            const float y = High + 0.1f;
            if (s.Top == 0)
            {
                k.Box(s.Roof, V(0, y + 0.08f, 0), V(ox * 2 + 0.7f, 0.18f, oz * 2 + 0.7f), 0, 0.5f, true, true); k.Box(s.Trim, V(0, y + 0.08f, -oz - 0.36f), V(ox * 2 + 0.74f, 0.24f, 0.05f), 0, 0.5f, true, true);
                foreach (int e in new[] { -1, 1 }) k.Box(s.Trim, V(e * (ox + 0.36f), y + 0.08f, 0), V(0.05f, 0.24f, oz * 2 + 0.74f), 0, 0.5f, true, true); k.Box(s.Trim, V(0, y + 0.08f, oz + 0.36f), V(ox * 2 + 0.74f, 0.24f, 0.05f), 0, 0.5f, true, true);
                return;
            }
            float ex = ox + 0.45f, ez = oz + 0.4f, ry = y + (s.Top == 1 ? 2.15f : 1.6f), hip = s.Top == 2 ? ex * 0.95f : 0; var uv = new Vector2(0.5f, 0.5f);
            Vector3 a = V(-ex, y, -ez), b = V(ex, y, -ez), c = V(ex, y, ez), d = V(-ex, y, ez), r0 = V(0, ry, -ez + hip), r1 = V(0, ry, ez - hip);
            k.Face(s.Roof, d, r1, r0, a, uv); k.Face(s.Roof, b, r0, r1, c, uv);          // the two long slopes
            var down = V(0, 0.16f, 0); k.Box(s.Trim, V(0, y - 0.04f, 0), V(ex * 2, 0.09f, ez * 2), 0, 0.5f, true, true);
            if (s.Top == 2) { k.Tri(s.Roof, a, r0, b, V(0, 0, 0), V(1.7f, 1.6f, 0), V(3.4f, 0, 0)); k.Tri(s.Roof, c, r1, d, V(0, 0, 0), V(1.7f, 1.6f, 0), V(3.4f, 0, 0)); foreach (var (p, q) in new[] { (a, r0), (b, r0), (c, r1), (d, r1), (r0, r1) }) k.Tube(s.Roof, p, q, 0.08f, 8); return; }
            foreach (int e in new[] { -1, 1 })
            {
                float z = e * oz; Vector3 l = V(-ox, y, z), r = V(ox, y, z), t = V(0, ry - 0.24f, z);
                if (e < 0) k.Tri(s.Out, l, t, r, V(0, 0, 0), V(1.8f, 1, 0), V(3.6f, 0, 0)); else k.Tri(s.Out, r, t, l, V(0, 0, 0), V(1.8f, 1, 0), V(3.6f, 0, 0));
                // Barge boards along the gable, and a small vent up in it.
                foreach (int f in new[] { -1, 1 }) k.Tube(s.Trim, V(f * ex, y + 0.02f, e * ez), V(0, ry + 0.02f, e * ez), 0.09f, 6);
                k.Box(s.Trim, V(0, y + 0.95f, z + e * 0.03f), V(0.62f, 0.5f, 0.05f), 0, 0.5f, true, true); for (int i = 0; i < 4; i++) k.Box(s.Roof, V(0, y + 0.78f + i * 0.11f, z + e * 0.065f), V(0.48f, 0.05f, 0.03f), 0, 0.5f, true, true);
            }
            k.Tube(s.Trim, r0 + down * 0.1f, r1 + down * 0.1f, 0.07f, 8);
        }

        public void SetDoor(float open)
        {
            Open = open; float shut = 1 - 0.9f * Mathf.SmoothStep(0, 1, open);
            Door.localScale = new Vector3(1, shut, 1);
        }

        /// The ones standing now.
        public static readonly List<HomeGarage> Standing = new List<HomeGarage>();
        /// Pulling out, the camera behind the car stays on your side of the door instead of up against the wall over it.
        public static Vector3 CameraFit(Vector3 car, Vector3 cam)
        {
            foreach (var g in Standing)
            {
                if (g.Root == null || (g.Root.position - car).sqrMagnitude > 700) continue;
                const float front = -Deep / 2 - 0.8f; Vector3 c = g.Root.InverseTransformPoint(car), p = g.Root.InverseTransformPoint(cam);
                if (c.z > front - 1.5f || p.z < front || p.z > Deep / 2 + 1.5f || Mathf.Abs(p.x) > In / 2 + 0.8f) continue;
                return g.Root.TransformPoint(Vector3.Lerp(c, p, (front - c.z) / (p.z - c.z)) + Vector3.up * 0.5f);
            }
            return cam;
        }

        public Vector3 At(float x, float y, float z) => Root.TransformPoint(new Vector3(x, y, z));
        public float Yaw => Root.eulerAngles.y;
        /// Is p right in front of the door or inside?
        public bool Pulled(Vector3 p) { var l = Root.InverseTransformPoint(p); return Mathf.Abs(l.x) < 3.2f && l.z > -13 && l.z < 4 && Mathf.Abs(l.y) < 3; }
    }

    public partial class Life
    {
        readonly Dictionary<string, HomeGarage> homeGarages = new Dictionary<string, HomeGarage>();
        readonly Dictionary<string, (Vector3 at, float yaw)?> garageSites = new Dictionary<string, (Vector3, float)?>();
        bool homeGaragesDirty = true; float homeGarageLook;

        /// Where the search below put them, looked over in pictures and written down, so nobody waits for it and a new
        /// tree or bench doesn't move your garage. A new home without a line here is still searched for.
        static readonly Dictionary<string, (float x, float z, float yaw)> GarageSpots = new Dictionary<string, (float, float, float)>
        {
            ["villa"] = (87.5f, -219.4f, 180f), ["cottage"] = (-49.0f, 173.1f, 270f), ["tower"] = (542.0f, 302.9f, 0f),
            ["beach0"] = (-470.0f, -644.1f, 270f), ["beach1"] = (-378.5f, -654.6f, 0f), ["beach2"] = (-338.0f, -681.6f, 90f),
            ["beach3"] = (-279.5f, -662.1f, 180f), ["beach4"] = (-210.3f, -653.1f, 180f), ["beach5"] = (-118.0f, -700.0f, 90f),
            ["cabin0"] = (-1415.0f, 450.0f, 0f), ["cabin1"] = (-1371.0f, 450.0f, 0f), ["cabin2"] = (-1327.0f, 450.0f, 0f),
            ["cabin3"] = (-1283.0f, 450.0f, 0f), ["cabin4"] = (-1405.5f, 429.3f, 180f), ["cabin5"] = (-1330.5f, 429.3f, 180f),
            ["italy0"] = (-150.0f, -9129.8f, 0f), ["italy1"] = (647.0f, -9328.3f, 0f), ["italy2"] = (-2371.0f, -8054.3f, 270f),
            ["italy3"] = (2329.4f, -7986.8f, 90f), ["italy4"] = (2057.5f, -8276.3f, 270f), ["italy5"] = (2217.5f, -9571.1f, 180f),
            ["sweden0"] = (151.3f, -21060.0f, 0f), ["sweden1"] = (-276.6f, -21647.1f, 0f), ["sweden2"] = (665.0f, -20933.8f, 0f),
            ["sweden3"] = (-2705.0f, -21828.2f, 90f), ["sweden4"] = (2721.5f, -21671.2f, 0f), ["sweden5"] = (402.7f, -27199.4f, 90f),
        };

        /// Trees, lamps and posts near here, whatever they were planted by: a garage or a tunnel stop keeps clear of them.
        static List<Rect> Upright(Rect zone)
        {
            var list = new List<Rect>(); var leaves = Trees.Material;
            foreach (var r in FindObjectsOfType<MeshRenderer>())
            {
                var b = r.bounds; if (b.size.y < 1.2f || b.size.x > 14 || b.size.z > 14 || !zone.Contains(new Vector2(b.center.x, b.center.z))) continue;
                bool up = leaves != null && r.sharedMaterial == leaves;
                for (var t = r.transform; t != null && !up; t = t.parent) { string n = t.name.ToLowerInvariant(); up = n.Contains("palm") && !n.Contains("shores") || n.Contains("tree") && !n.Contains("street") || n.Contains("lamp") || n.Contains("pole") || n.Contains("signal"); if (n.Contains("chunk") || n.Contains("town")) break; }
                if (!up) continue;
                bool tree = b.size.x > 1.2f; float h = tree ? 1.0f : 0.5f; list.Add(new Rect(b.center.x - h, b.center.z - h, h * 2, h * 2));
            }
            return list;
        }

        static float GroundAt(float x, float z) => SandFeet.Ground(new Vector3(x, 0, z));

        /// Where this home's garage goes: level ground near its front door, clear of every wall, with room to
        /// pull out and a road to pull out onto. Found once, and the same every time.
        (Vector3 at, float yaw)? GarageSite(HomePlace h)
        {
            if (h.Kind == "maple" || h.Kind == "built") return null;
            if (garageSites.TryGetValue(h.Key, out var known)) return known;
            if (!HomeHere(h) || !HomeDoor(h, out var door, out float face)) return null;
            (Vector3, float)? best = null;
            if (WestEstate.Home(h.Key) is WestEstate.House wh) best = (wh.Garage + Vector3.up * 0.11f, wh.Face);
            else if (h.Kind == "west") { var w = CliffGarage; best = (new Vector3(w.x, FloorUnder(w.x, w.z, 90, out _), w.z), 90); }
            else if (GarageSpots.TryGetValue(h.Key, out var by)) best = (new Vector3(by.x, FloorUnder(by.x, by.z, by.yaw, out _), by.z), by.yaw);
            else best = FindGarageSpot(door, face, h.Manor ? 34 : 24) ?? FindGarageSpot(door, face, 48) ?? FindGarageSpot(door, face, 90);
            if (best == null) UnityEngine.Debug.LogWarning("No garage spot at " + h.Key);
            garageSites[h.Key] = best;
            return best;
        }

        /// The height its floor sits at, and how uneven the ground under it is.
        static float FloorUnder(float x, float z, float yaw, out float rough)
        {
            var rot = Quaternion.Euler(0, yaw, 0); float lo = float.MaxValue, hi = float.MinValue;
            for (int i = -2; i <= 2; i++) for (int j = -4; j <= 3; j++) { var p = new Vector3(x, 0, z) + rot * new Vector3(i * 1.7f, 0, j * 1.7f); float g = GroundAt(p.x, p.z); lo = Mathf.Min(lo, g); hi = Mathf.Max(hi, g); }
            rough = hi - lo; return hi;
        }

        (Vector3, float)? FindGarageSpot(Vector3 door, float face, float reach)
        {
            var land = door.z < -5000 ? Abroad.At(door) : null;
            var walls = new List<Rect>(); var zone = new Rect(door.x - reach - 40, door.z - reach - 40, reach * 2 + 80, reach * 2 + 80);
            foreach (var r in land != null ? land.Solids : Car.Solids) if (r.Overlaps(zone)) walls.Add(r);
            if (land == null) foreach (var r in Town.Solids) if (r.Overlaps(zone)) walls.Add(r);
            foreach (var r in land != null ? land.Parking : Town.Parking) if (r.Overlaps(zone)) walls.Add(r);
            walls.AddRange(Upright(zone));
            var stands = new List<Vector2>(); foreach (var t in FindObjectsOfType<Thing>()) if (t.Stand.x > zone.xMin && t.Stand.x < zone.xMax && t.Stand.z > zone.yMin && t.Stand.z < zone.yMax) stands.Add(new Vector2(t.Stand.x, t.Stand.z));
            bool Hit(Rect r) { foreach (var w in walls) if (w.Overlaps(r)) return true; return false; }
            (Vector3, float)? best = null; float bestScore = float.MaxValue;
            for (float x = -reach; x <= reach; x += 1.5f)
                for (float z = -reach; z <= reach; z += 1.5f)
                    for (int q = 0; q < 4; q++)
                    {
                        float yaw = q * 90, away = Mathf.Sqrt(x * x + z * z); if (away > reach || away < 7) continue;
                        float cx = door.x + x, cz = door.z + z; var f = Quaternion.Euler(0, yaw, 0) * Vector3.back;      // the way out of the door
                        bool side = q % 2 == 1; float w = side ? 5.6f : 4.1f, d = side ? 4.1f : 5.6f;
                        float score = away + (Vector3.Dot(Flat(new Vector3(x, 0, z)).normalized, Quaternion.Euler(0, face, 0) * Vector3.forward) > 0.7f ? 6 : 0);
                        if (score > bestScore) continue;
                        var foot = new Rect(cx - w, cz - d, w * 2, d * 2); if (Hit(foot)) continue;
                        bool ok = true; foreach (var s in stands) if (foot.Contains(s)) { ok = false; break; }
                        if (!ok) continue;
                        // Out of the door: nothing solid for the length of the pull-out, and a road close by.
                        float road = -1;
                        for (float a = 5; a < 34; a += 1.5f)
                        {
                            var p = new Vector3(cx, 0, cz) + f * a; if (a < 13 || road < 0) { if (Hit(new Rect(p.x - 1.5f, p.z - 1.5f, 3, 3))) { ok = a >= 13 && road >= 0; break; } }
                            if (road < 0 && Town.OnRoad(p)) { road = a; if (a >= 13) break; }
                        }
                        if (!ok) continue;
                        score += road < 0 ? 30 : Mathf.Max(0, road - 8) * 0.7f; if (score >= bestScore) continue;
                        // Not on a road, in the water, or on a slope.
                        for (int i = -1; i <= 1 && ok; i++) for (int j = -1; j <= 1 && ok; j++) { var p = new Vector3(cx + i * w * 0.95f, 0, cz + j * d * 0.95f); if (Town.OnRoad(p) || !Town.Walkable(p)) ok = false; }
                        if (!ok) continue;
                        float y = FloorUnder(cx, cz, yaw, out float rough); if (rough > 0.9f) continue; score += rough * 22; if (score >= bestScore) continue;
                        bestScore = score; best = (new Vector3(cx, y, cz), yaw);
                    }
            return best;
        }

        // ---------- Which ones are standing ----------

        void HomeGaragesTick()
        {
            // Your own car, left behind in a country you've flown home from: it's waiting in the vault.
            if (Time.frameCount % 60 == 0 && OwnCar && !InCar && !liftBusy && !Save.carBelow && MyCar.transform.position.z < -5000 && Abroad.At(MyCar.transform.position) != Abroad.Here && Vault != null)
            {
                Save.carBelow = true; MyCar.transform.SetPositionAndRotation(Vault.VaultSpot, Quaternion.identity); MyCar.Stop(); SaveCar(); PlaceCarThing();
            }
            var me = InCar && MyCar != null ? MyCar.transform.position : You.transform.position;
            homeGarageLook -= Time.unscaledDeltaTime;
            if (homeGarageLook <= 0 || homeGaragesDirty)
            {
                homeGarageLook = 0.7f; homeGaragesDirty = false;
                foreach (var h in Homes)
                {
                    if (h.Kind == "maple" || h.Kind == "built") continue;
                    homeGarages.TryGetValue(h.Key, out var g);
                    if (g != null && g.Root == null) { homeGarages.Remove(h.Key); g = null; }       // its country was put away
                    bool want = HasUp(h, UpGarage) && OwnsHome(h) > 0 && HomeHere(h);
                    float far = want && HomeDoor(h, out var door, out _) ? Flat(door - me).magnitude : float.MaxValue;
                    if (h == Under && Below || inRide) far = Mathf.Min(far, g != null ? 0 : far);
                    if (g == null && far < 260) { RaiseGarage(h); return; }
                    if (g != null && far > 340 && (g.Land == null || !want)) { LowerGarage(h.Key); return; }
                }
            }
            foreach (var g in homeGarages.Values)
            {
                if (g.Root == null) continue;
                bool near = InCar ? Flat(g.At(0, 0, -6) - me).magnitude < 13 : ShopIn == null && !AtWork && Flat(g.At(0, 0, -5) - me).magnitude < 5.5f;
                float to = garageForced == g ? garageForce : near && garageForced == null ? 1 : 0;
                float now = Mathf.MoveTowards(g.Open, to, Time.unscaledDeltaTime / 1.3f);
                if (now != g.Open) { if ((g.Open == 0 || g.Open == 1) && Flat(g.Root.position - me).magnitude < 20) Sfx("ui_open_002", 0.3f); g.SetDoor(now); }
                g.Beacon.intensity = garageForced == g || liftHumming == g ? Mathf.Repeat(Time.time * 2f, 1f) < 0.5f ? 1.8f : 0.15f : 0;
            }
        }
        HomeGarage garageForced, liftHumming; float garageForce;      // a ride is working this door

        HomeGarage RaiseGarage(HomePlace h)
        {
            if (homeGarages.TryGetValue(h.Key, out var g) && g != null && g.Root != null) return g;
            var site = GarageSite(h); if (site == null) return null;
            var (at, yaw) = site.Value; var land = at.z < -5000 ? Abroad.At(at) : null;
            g = HomeGarage.Build(land != null ? land.Root : Town.transform, h, at, yaw, false); g.Land = land; homeGarages[h.Key] = g; HomeGarage.Standing.RemoveAll(x => x.Root == null); HomeGarage.Standing.Add(g);
            Meadow.Learn(g.Root);
            // Walls to bump into: the back, the sides, and the two bits beside the door.
            void Solid(float x0, float x1, float z0, float z1)
            {
                Vector3 a = g.At(x0, 0, z0), b = g.At(x1, 0, z1); var r = Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.z, b.z), Mathf.Max(a.x, b.x), Mathf.Max(a.z, b.z));
                if (land != null) land.Solid(r); else { g.Solids.Add(r); Car.Solids.Add(r); Town.Solids.Add(r); }
            }
            const float hx = HomeGarage.In / 2, hz = HomeGarage.Deep / 2, t = HomeGarage.Wall, dw = HomeGarage.DoorW / 2;
            Solid(-hx - t, hx + t, hz, hz + t); Solid(-hx - t, -hx, -hz - t, hz + t); Solid(hx, hx + t, -hz - t, hz + t); Solid(-hx - t, -dw, -hz - t, -hz); Solid(dw, hx + t, -hz - t, -hz);
            Thing Spot(string id, string title, Vector3 local, Vector3 size, Vector3 stand, float face)
            {
                var go = new GameObject(title); go.transform.SetParent(g.Root, false); go.transform.localPosition = local; var box = go.AddComponent<BoxCollider>(); box.size = size;
                var th = go.AddComponent<Thing>(); th.Id = id; th.Title = title; var st = g.At(stand.x, 0, stand.z); st.y = 0; th.Stand = st; th.Face = yaw + face; th.Seat = st;
                th.Add(new Act { Name = "Go down to the vault", Minutes = 0, Blocked = s => DownBlocked(h), OnDone = l => l.DownFrom(h) });
                th.Add(new Act { Name = "Bring a car up", Minutes = 0, Blocked = s => DownBlocked(h) ?? (!s.carBelow && s.fleet.Count == 0 ? "No cars down there" : null), OnDone = l => { l.garageUpTo = h; l.OpenCarPicker(true); } });
                th.Add(new Act { Name = "Garage, vault and tunnel", Minutes = 0, OnDone = l => l.OpenHomeUps(h) });
                return th;
            }
            g.DoorThing = Spot("homegarage", "Garage at " + h.Name, new Vector3(0, 1.3f, -hz - 0.1f), new Vector3(HomeGarage.DoorW, 2.5f, 0.3f), new Vector3(0, 0, -hz - 1.6f), 0);
            g.Panel = Spot("homepanel", "Elevator panel", new Vector3(-hx + 0.1f, 1.35f, -3.9f), new Vector3(0.3f, 0.6f, 0.5f), new Vector3(-hx + 1.0f, 0, -3.9f), 270);
            // The workbench, for the same jobs as the one at Maple Lane.
            var bench = Spot("garagebench", "Workbench", new Vector3(-hx + 0.32f, 1.1f, 2.6f), new Vector3(0.7f, 1.6f, 2.6f), new Vector3(-hx + 1.15f, 0, 2.6f), 270); bench.Acts.Clear(); SameAsMaple(new List<Thing> { bench });
            return g;
        }

        void LowerGarage(string key)
        {
            if (!homeGarages.TryGetValue(key, out var g)) return;
            homeGarages.Remove(key); HomeGarage.Standing.Remove(g);
            foreach (var r in g.Solids) { Car.Solids.Remove(r); Town.Solids.Remove(r); }
            if (g.Root == null) return;
            foreach (var f in g.Root.GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh != null && f.sharedMesh.name == Kit.KitMesh) Destroy(f.sharedMesh);
            Destroy(g.Root.gameObject);
        }

        /// Stopped at one of your garages: the way down.
        bool HomeGarageAction(out string text, out Action act)
        {
            text = null; act = null;
            if (MyCar == null || Mathf.Abs(MyCar.Speed) > 0.6f || liftBusy) return false;
            foreach (var g in homeGarages.Values)
            {
                if (g.Root == null || !g.Pulled(MyCar.transform.position)) continue;
                var h = g.Home;
                if (!OwnCar && !superOut) { text = "Only your own cars go down here"; return true; }
                string no = DownBlocked(h); if (no != null) { text = no; return true; }
                text = "Elevator down to the vault"; act = () => { Save.underHome = h.Key; StartCoroutine(superOut ? SuperDown() : HatchDown()); };
                return true;
            }
            return false;
        }

        // ---------- The ride's top end ----------

        static readonly Vector3 RigAt = new Vector3(1100, 0, 30 + Workplace.Lift);
        HomeGarage rideRig, rideGarage;     // the copy with the shaft, and the real one; both null at Maple Lane's lawn hatch
        bool rideBay;                       // the bottom is the warehouse's elevator, not the vault's
        float rideTopYaw = 180;             // which way the car faces in the upper half
        Vector3 BaseAt => rideBay && warehouse != null ? warehouse.WareLiftSpot : Vault.VaultSpot;
        float BaseYaw => rideBay && warehouse != null ? 180 : 0;
        Transform BasePlate => rideBay && warehouse != null ? warehouse.WareLift : Vault.VaultLift;
        Vector3 TopAt => rideRig != null ? RigAt : Home.LiftAt;
        Transform TopPlate => rideRig != null ? rideRig.Plate : hatchPlate;

        /// Can a car leave the vault from here? Every home needs its garage for that.
        bool CanDriveOut()
        {
            var h = Under;
            if (h.Kind == "maple") return true;
            if (h.Kind == "built") { if (Basement.For(h.Key) != null) return true; Toast("Dig the ramp and the garage on the building screen first, so there's a way out for the car.", true); return false; }
            if (HasUp(h, UpGarage) && HomeHere(h) && RaiseGarage(h) != null) return true;
            Toast("Build the garage at " + h.Name + " first, so there's a way out for the car.", true);
            OpenHomeUps(h);
            return false;
        }

        /// Gets the upper half ready for the home you're under.
        void RigUp(float topYaw)
        {
            RigDown(); rideTopYaw = 180;
            var h = Under; if (h.Kind == "maple" || h.Kind == "built") return;
            rideGarage = RaiseGarage(h); if (rideGarage == null) return;
            rideTopYaw = topYaw;
            rideRig = HomeGarage.Build(transform, h, RigAt, 0, true);
            var sh = new GameObject("Shaft").transform; sh.SetParent(rideRig.Root, false); ShaftWalls(sh, RigAt, -18.4f, -0.58f, -18f);
            Shapes.Box(sh, RigAt + new Vector3(0, -18.3f, 0), new Vector3(3.4f, 0.2f, 5.8f), Shapes.Mat(Shapes.Hex("#1C1F26"), 0.3f), "Pit");
            foreach (var y in new[] { -14f, -8f, -2f }) ShaftLight(sh, RigAt + new Vector3(0, y, 0));
            rideRig.Shaft = sh.gameObject;
        }

        void RigDown()
        {
            if (rideRig != null && rideRig.Root != null)
            {
                foreach (var f in rideRig.Root.GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh != null && f.sharedMesh.name == Kit.KitMesh) Destroy(f.sharedMesh);
                Destroy(rideRig.Root.gameObject);
            }
            rideRig = rideGarage = null; garageForced = null;
        }

        /// The same spot in the other garage.
        void Hop(HomeGarage from, HomeGarage to, params Transform[] what)
        {
            var turn = to.Root.rotation * Quaternion.Inverse(from.Root.rotation);
            foreach (var t in what) t.SetPositionAndRotation(to.Root.TransformPoint(from.Root.InverseTransformPoint(t.position)), turn * t.rotation);
        }

        /// Watching from the back corner of the garage as the car comes up (or goes down) through the floor.
        void GarageCorner(HomeGarage g, Vector3 car, float carYaw, out Vector3 at, out Quaternion look)
        {
            var q = Quaternion.Euler(0, carYaw, 0); var l = q * new Vector3(2.5f, 0, -4.3f);
            at = g.Root.position + l + Vector3.up * 2.35f; look = Quaternion.LookRotation(car + Vector3.up * 0.7f - at);
        }

        void TopCam(Vector3 car, float s)
        {
            RideCam(car, rideTopYaw, RideCamPitch, RideCamDist);
            if (rideRig == null) return;
            var cam = Rig.Cam.transform; GarageCorner(rideRig, car, rideTopYaw, out var at, out var look);
            float k = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(9.2f, 13.2f, s));     // off the car's back and up into the corner before it gets there
            cam.SetPositionAndRotation(Vector3.Lerp(cam.position, at, k), Quaternion.Slerp(cam.rotation, look, k));
        }

        /// Up top: over to the real garage, the door rolls up, and out you drive.
        IEnumerator DriveOffGarage(Car ride)
        {
            var g = rideGarage; var car = ride.transform; var cam = Rig.Cam.transform;
            var at = g.At(0, 0, -9); at.y = 0; if (at.z < -5000) Abroad.Stream(at, true);
            Hop(rideRig, g, car, cam);
            garageForced = g; garageForce = 1;
            ride.SetLights(true);
            while (g.Open < 0.75f) yield return null;
            Vector3 a = g.At(0, 0.03f, 0), b = g.At(0, 0, -10.2f); b.y = Town.GroundY(b.x, b.z, b.y + 0.4f); var rot = Quaternion.Euler(0, g.Yaw + 180, 0);
            Vector3 c0 = cam.position; Quaternion r0 = cam.rotation; car.rotation = rot;
            yield return Glide(3.2f, k =>
            {
                car.position = Vector3.Lerp(a, b, k); var p = car.position; float mid = Mathf.InverseLerp(0.15f, 0.6f, k); p.y = Mathf.Lerp(a.y, b.y, mid); car.position = p;
                // The camera follows through the doorway.
                var want = p - rot * Vector3.forward * 6.4f + Vector3.up * Mathf.Lerp(2.0f, 2.6f, k); float e = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, 0.55f, k));
                cam.SetPositionAndRotation(Vector3.Lerp(c0, want, e), Quaternion.Slerp(r0, Quaternion.LookRotation(p + Vector3.up * 1.0f - want), e));
            });
            ride.Stop();
            garageForced = null;
        }

        /// In through the door, which shuts behind you, and over to the one with the shaft.
        IEnumerator PullIntoGarage(Car ride)
        {
            var g = rideGarage; var car = ride.transform; var cam = Rig.Cam.transform;
            garageForced = g; garageForce = 1;
            while (g.Open < 0.75f) yield return null;
            Vector3 from = car.position, end = g.At(0, 0.03f, 0); Quaternion q0 = car.rotation, q1 = Quaternion.Euler(0, g.Yaw + rideTopYaw, 0); Vector3 c0 = cam.position; Quaternion r0 = cam.rotation;
            var l = g.Root.InverseTransformPoint(from); Vector3 mid = g.At(0, 0, Mathf.Min(-6.5f, (l.z - 4) / 2)); mid.y = from.y;
            float len = (mid - from).magnitude + (end - mid).magnitude;
            yield return Glide(Mathf.Clamp(len / 3.2f, 1.6f, 4.5f), k =>
            {
                float v = 1 - k; car.SetPositionAndRotation(v * v * from + 2 * v * k * mid + k * k * end, Quaternion.Slerp(q0, q1, Mathf.SmoothStep(0, 1, Mathf.Min(1, k * 1.8f))));
                GarageCorner(g, car.position, g.Yaw + rideTopYaw, out var at, out var look);
                // Stays behind until the car is in, then comes in after it.
                var gate = g.At(0, 2.1f, -7.2f); float e = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.1f, 0.65f, k)), f = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.6f, 1f, k));
                var p = Vector3.Lerp(Vector3.Lerp(c0, gate, e), at, f); cam.SetPositionAndRotation(p, Quaternion.Slerp(r0, Quaternion.LookRotation(car.position + Vector3.up * 0.8f - p), Mathf.Max(e, f)));
            });
            garageForce = 0;
            while (g.Open > 0) yield return null;
            Hop(g, rideRig, car, cam);
            garageForced = null;
        }

        // ---------- Calling a car up from outside ----------

        HomePlace garageUpTo;

        /// From the panel: the elevator hums behind the door, the door rolls up, and there's your car.
        IEnumerator CarUpTo(HomePlace h)
        {
            var g = RaiseGarage(h); if (g == null || liftBusy || MyCar == null || !Save.carBelow) yield break;
            liftBusy = true; garageForced = g; garageForce = 0; Sfx("ui_open_002", 0.4f);
            while (g.Open > 0) yield return null;
            for (float t = 0; t < 2.2f; t += Time.unscaledDeltaTime) yield return null;
            MyCar.transform.SetPositionAndRotation(g.At(0, 0.03f, 0), Quaternion.Euler(0, g.Yaw + 180, 0)); MyCar.Stop();
            Save.carBelow = false; Sfx("ui_confirmation_002", 0.4f);
            garageForce = 1; while (g.Open < 1) yield return null;
            // It rolls out to you.
            var car = MyCar.transform; Vector3 a = car.position, b = g.At(0, 0, -9.4f); b.y = Town.GroundY(b.x, b.z, b.y + 0.4f); MyCar.Running = true; MyCar.SetLights(true);
            yield return Glide(2.6f, k => { car.position = Vector3.Lerp(a, b, k); });
            MyCar.Stop(); MyCar.Running = false; MyCar.SetLights(false);
            garageForced = null; liftBusy = false; SaveCar(); PlaceCarThing();
        }
    }
}

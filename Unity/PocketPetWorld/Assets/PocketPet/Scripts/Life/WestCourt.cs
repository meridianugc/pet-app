using System.Collections;
using UnityEngine;

namespace PocketPet
{
    /// The lot beside each home for sale out west: a drive up to where its garage stands, and a garden the way they make them there.
    /// A pool in California, cactus and a fire pit in the desert, a smoker and a long table in Texas, firs and a hot tub in Colorado.
    public partial class Town
    {
        /// The shop fronts of the businesses you can buy: every third one, so each has its door in the middle.
        static MainShop[] WestEstateUnits()
        {
            var all = new MainShop[100]; int n = 0; foreach (var f in WestEstate.Fronts) { var u = new MainShop { Name = Site(f.Id).Name.ToUpperInvariant(), Color = WestEstate.Color(f.Id), Kind = f.Kind, Frame = f.Frame, Awning = f.Awning }; for (int i = 0; i < 3; i++) if (n + i < 100) all[n + i] = u; n += 3; }
            for (int i = 0; i < 100; i++) all[i] ??= all[0]; return all;
        }

        static readonly string[] CourtBloom = { "#E07FA0", "#F0B03C", "#8E6CC8", "#F4F1E8", "#D9472F" };

        /// Zero is the middle of the lot's front, +z the street, y 0 the height of the house next door.
        IEnumerator WestCourtSteps(WestEstate.House h, float gap, float wide)
        {
            int s = h.Side, n = h.K; string look = h.Look; bool lodge = look == "lodge", desert = look == "desert", ranch = look == "ranch", beach = look == "beach", spanish = look == "spanish", glam = look == "glam";
            var k = new Kit { Chart = true }; var lit = new Kit(); var snow = lodge ? new SnowPile() : null; var fronts = OpenFronts(Rect.MinMaxRect(-wide, -27, wide, gap));
            var lawn = lodge ? PineSnow : desert ? Sf("gravel", "#CDB48C") : beach ? Sf("sand", "#E0CDA4") : Sf("grass", ranch ? "#8C9A52" : "#6F9A45"); var pave = Sf(lodge ? "asphalt" : spanish ? "tile" : desert ? "concrete" : "slabs", lodge ? "#74767A" : spanish ? "#C07A54" : desert ? "#C9B08A" : glam ? "#E9E3D6" : "#D8D2C6"); var edge = Sf("concrete", "#E6E0D2"); var flame = Shapes.Glow(Shapes.Hex("#FF9A3C")); var p = PenAt(k, Vector3.zero);
            void Flat(Material m, float x0, float x1, float z0, float z1, float y) => k.Ground(m, Rect.MinMaxRect(Mathf.Min(x0, x1), z0, Mathf.Max(x0, x1), z1), y);
            void Stop(float x, float z, float w, float d) => Solids.Add(new Rect(x - w / 2, z - d / 2, w, d));
            Flat(lawn, -wide, wide, -26.8f, gap - 0.05f, 0.03f);
            // The drive to the garage, and a court beside it wide enough to turn in.
            float gx = s * Mathf.Min(WestEstate.GarageX, wide - 4), far = -s * (wide - 1); Flat(pave, gx - 2.6f, gx + 2.6f, -1.4f, gap + 0.3f, 0.125f); Flat(pave, gx - s * 2.6f, far, -14.2f, gap - 1.4f, 0.12f);
            foreach (int e in new[] { -1, 1 }) Bit(p, edge, gx + e * 2.7f - 0.1f, gx + e * 2.7f + 0.1f, -0.3f, 0.17f, gap - 1.4f, gap + 0.2f); yield return null;
            // What closes the court off: along the far side, along the back, and low along the street.
            var wall = Sf(lodge || ranch || beach ? "timber" : "stucco", lodge ? "#6B4B32" : ranch ? "#8A6242" : beach ? "#C9BBA2" : desert ? "#D9BD94" : spanish ? "#F3ECDD" : glam ? "#F4F0E6" : "#E9E4D8"); var cap = spanish ? Sf("rooftile", "#B8633F", 2) : Sf("concrete", desert ? "#B08E68" : "#D8D2C4"); float hx = -s * (wide - 0.35f);
            void Panel(Vector3 a, Vector3 b)
            {
                var m = (a + b) / 2; bool alongX = Mathf.Abs(b.x - a.x) > Mathf.Abs(b.z - a.z); float len = (b - a).magnitude, high = lodge ? 1.35f : 1.9f; var size = alongX ? V(len, high, 0.22f) : V(0.22f, high, len); var post = V(0.32f, high + 0.16f, 0.32f);
                if (lodge || ranch)
                {
                    foreach (float y in lodge ? new[] { 0.35f, 0.8f, 1.2f } : new[] { 0.3f, 0.62f, 0.94f, 1.26f }) if (lodge) k.Tube(wall, a + Vector3.up * y, b + Vector3.up * y, 0.075f, 7); else k.Block(wall, m + Vector3.up * y, alongX ? V(len, 0.16f, 0.05f) : V(0.05f, 0.16f, len)); k.Block(wall, a, V(0.18f, 1.5f, 0.18f));
                }
                else if (beach) { for (float t = 0.08f; t < len; t += 0.17f) { var q = a + (b - a) * (t / len); k.Block(wall, q, alongX ? V(0.14f, 1.75f, 0.04f) : V(0.04f, 1.75f, 0.14f)); } k.Block(wall, a, V(0.13f, 1.95f, 0.13f)); }
                else { k.Block(wall, m, size); k.Block(cap, m + Vector3.up * high, alongX ? V(len, 0.09f, 0.34f) : V(0.34f, 0.09f, len)); k.Block(wall, a, post); k.Block(cap, a + Vector3.up * post.y, V(0.42f, 0.09f, 0.42f)); }
                Solids.Add(Rect.MinMaxRect(Mathf.Min(a.x, b.x) - 0.15f, Mathf.Min(a.z, b.z) - 0.15f, Mathf.Max(a.x, b.x) + 0.15f, Mathf.Max(a.z, b.z) + 0.15f));
            }
            for (float z = -26.6f; z < -0.5f; z += 2.9f) Panel(V(hx, 0, z), V(hx, 0, Mathf.Min(z + 2.9f, -0.5f))); yield return null;
            if (!beach) for (float x = -wide + 0.4f; x < wide - 0.6f; x += 2.8f) Panel(V(x, 0, -26.6f), V(Mathf.Min(x + 2.8f, wide - 0.35f), 0, -26.6f)); yield return null;
            // Beds: between the drive and the court, along the wall, and either side of the way to the garden.
            void Bed(float x0, float x1, float z0, float z1, int seed)
            {
                float a = Mathf.Min(x0, x1), b = Mathf.Max(x0, x1); var rim = Rect.MinMaxRect(a, z0, b, z1); Bit(p, edge, a, b, 0, 0.2f, z0, z0 + 0.12f); Bit(p, edge, a, b, 0, 0.2f, z1 - 0.12f, z1); Bit(p, edge, a, a + 0.12f, 0, 0.2f, z0, z1); Bit(p, edge, b - 0.12f, b, 0, 0.2f, z0, z1); k.Ground(desert ? Sf("gravel", "#B98F62") : Pt("#4A3828", 0.05f), Rect.MinMaxRect(a + 0.1f, z0 + 0.1f, b - 0.1f, z1 - 0.1f), 0.16f); Solids.Add(rim); if (lodge) { snow.Heap(V((a + b) / 2, 0.1f, (z0 + z1) / 2), Mathf.Max(b - a, 1) * 0.5f, 0.4f, (z1 - z0) / Mathf.Max(b - a, 1), seed * 40); return; }
                fronts.Details.Add(d => { var q = PenAt(d, Vector3.zero); int i = seed; bool alongX = b - a > z1 - z0; float len = alongX ? b - a : z1 - z0; for (float t = 0.5f; t < len - 0.3f; t += 0.85f, i++) { float x = alongX ? a + t : (a + b) / 2, z = alongX ? (z0 + z1) / 2 : z0 + t; if (desert || i % 3 == 0) Agave(q, x, z, 0.62f + i % 2 * 0.18f, i, 0.16f); else Shrub(q, x, z, 0.42f + i % 3 * 0.07f, i % 2 == 0 ? "5B8B45" : "6F8F4A", CourtBloom[(i + n) % 5], i, 0.16f); } });
            }
            float mid = gx - s * 3.5f; Bed(mid - 0.45f, mid + 0.45f, -11.5f, -4.6f, n); if (!beach) Bed(far + s * 0.1f, far + s * 1.0f, -13.8f, -1, n + 4);
            // The garden behind: a terrace, and what each place does with one.
            float t0 = -25.4f, t1 = -15.4f, lo = -wide + 1.6f, hi = wide - 1.2f; if (!beach) { Flat(pave, lo, hi, t0, t1, 0.1f); Bit(p, edge, lo, hi, -0.2f, 0.13f, t1 - 0.02f, t1 + 0.14f); } yield return null;
            var wood = Sf("timber", ranch ? "#8A5A36" : "#A9794B");
            void Pool(float x0, float x1, float z0, float z1)
            {
                var r = Rect.MinMaxRect(x0, z0, x1, z1); k.Ground(WestPool, r, 0.2f); var rim = spanish ? Sf("tile", "#2F6E8C", 3) : Sf("slabs", glam ? "#F4F0E6" : "#EDE8DC"); foreach (int e in new[] { 0, 1 }) { k.Block(rim, V(e == 0 ? x0 : x1, 0.08f, r.center.y), V(0.5f, 0.2f, r.height + 0.5f)); k.Block(rim, V(r.center.x, 0.08f, e == 0 ? z0 : z1), V(r.width, 0.2f, 0.5f)); } Solids.Add(Rect.MinMaxRect(x0 - 0.25f, z0 - 0.25f, x1 + 0.25f, z1 + 0.25f));
                foreach (float x in new[] { x0 + 0.8f, x1 - 0.8f }) lit.Disc(Shapes.Glow(Shapes.Hex("#BDF1FF")), V(x, 0.215f, r.center.y), 0.3f, 12);
                fronts.Details.Add(d => { var steel = Pt("#C9CED2", 0.8f); foreach (float z in new[] { r.center.y - 0.3f, r.center.y + 0.3f }) { d.Tube(steel, V(x1 + 0.1f, 0.25f, z), V(x1 + 0.1f, 1.0f, z), 0.025f, 6); d.Tube(steel, V(x1 + 0.1f, 1.0f, z), V(x1 - 0.35f, 0.9f, z), 0.025f, 6); d.Tube(steel, V(x1 - 0.35f, 0.9f, z), V(x1 - 0.35f, 0.15f, z), 0.025f, 6); } });
            }
            void Fire(float x, float z)
            {
                k.Cyl(Sf("ashlar", desert ? "#B08E68" : "#9A958A"), V(x, 0.1f, z), 0.85f, 0.42f, 20, true, 0.5f, 0.92f); k.Disc(Pt("#1B1716"), V(x, 0.53f, z), 0.66f, 16); Stop(x, z, 1.8f, 1.8f); for (int i = 0; i < 7; i++) { float a = i * 0.9f; lit.Cyl(flame, V(x + Mathf.Cos(a) * 0.3f, 0.52f, z + Mathf.Sin(a) * 0.3f), 0.09f, 0.3f + i % 3 * 0.12f, 6, true, 0.5f, 0.01f); }
            }
            void Bulbs(float x0, float x1, float z0, float z1) { foreach (float x in new[] { x0, x1 }) foreach (float z in new[] { z0, z1 }) { k.Tube(wood, V(x, 0, z), V(x, 3.3f, z), 0.07f, 7); Stop(x, z, 0.3f, 0.3f); } LampString(k, V(x0, 3.2f, z0), V(x1, 3.2f, z1), 0.6f, n); LampString(k, V(x0, 3.2f, z1), V(x1, 3.2f, z0), 0.6f, n + 3); }
            void Table(float x, float z, float len) { Bit(p, wood, x - len / 2, x + len / 2, 0.8f, 0.87f, z - 0.45f, z + 0.45f); foreach (int e in new[] { -1, 1 }) { Bit(p, wood, x + e * (len / 2 - 0.3f) - 0.06f, x + e * (len / 2 - 0.3f) + 0.06f, 0.1f, 0.8f, z - 0.35f, z + 0.35f); Bit(p, wood, x - len / 2 + 0.1f, x + len / 2 - 0.1f, 0.5f, 0.56f, z + e * 0.85f - 0.16f, z + e * 0.85f + 0.16f); foreach (int f in new[] { -1, 1 }) Bit(p, wood, x + f * (len / 2 - 0.5f) - 0.05f, x + f * (len / 2 - 0.5f) + 0.05f, 0.1f, 0.5f, z + e * 0.85f - 0.13f, z + e * 0.85f + 0.13f); } Stop(x, z, len, 2.05f); }
            void Grill(float x, float z) { k.Block(Sf("ashlar", "#A99C86"), V(x, 0.1f, z), V(2.6f, 0.86f, 0.75f)); k.Block(Sf("slabs", "#D9D2C4"), V(x, 0.96f, z), V(2.75f, 0.06f, 0.85f)); k.Block(Pt("#26282B", 0.7f), V(x - 0.5f, 1.02f, z), V(0.95f, 0.32f, 0.6f)); k.Tube(Pt("#C9CED2", 0.8f), V(x - 0.85f, 1.22f, z + 0.36f), V(x - 0.15f, 1.22f, z + 0.36f), 0.02f, 6); Stop(x, z, 2.75f, 0.85f); }
            switch (look)
            {
                case "desert":
                    Fire(-1.5f, -20.4f); JoshuaTree(k, V(lo + 1.3f, 0, -23.6f), 4.6f, n); Stop(lo + 1.3f, -23.6f, 0.7f, 0.7f); JoshuaTree(k, V(hi - 1.4f, 0, -16.9f), 3.8f, n + 5); Stop(hi - 1.4f, -16.9f, 0.7f, 0.7f); yield return null;
                    Boulder(k, V(hi - 2.2f, 0.05f, -23.4f), 1.2f, 1.0f, n, "#B98F62"); Stop(hi - 2.2f, -23.4f, 2, 2); Boulder(k, V(lo + 3.2f, 0.05f, -24), 0.7f, 0.6f, n + 2, "#C7A072"); Stop(lo + 3.2f, -24, 1.1f, 1.1f); Bulbs(-5.2f, 3, -24.2f, -16.6f); Grill(4.8f, -24.4f);
                    fronts.Details.Add(d => { var q = PenAt(d, V(0, 0.1f, 0)); for (int i = 0; i < 4; i++) { float a = i * Mathf.PI / 2 + 0.6f; DeckChair(q, -1.5f + Mathf.Cos(a) * 2.2f, -20.4f + Mathf.Sin(a) * 2.2f, -a * Mathf.Rad2Deg - 90, i + n); } for (int i = 0; i < 6; i++) Agave(q, lo + 0.8f + i * 0.9f, -15.9f, 0.6f, i); });
                    break;
                case "ranch":
                    Table(-3.4f, -20.6f, 3.4f); Bulbs(-6.6f, 0.2f, -24, -17.2f); yield return null;
                    // The smoker: an old tank on its side, a firebox, a stack.
                    { var iron = Pt("#1E1F22", 0.35f); float x = 5.2f, z = -23.2f; k.Tube(iron, V(x - 1.3f, 1.05f, z), V(x + 1.1f, 1.05f, z), 0.46f, 18, true); k.Block(iron, V(x + 1.5f, 0.45f, z), V(0.8f, 0.75f, 0.8f)); k.Tube(iron, V(x - 1.05f, 1.35f, z), V(x - 1.05f, 2.7f, z), 0.1f, 10); foreach (float a in new[] { -0.95f, 0.8f }) foreach (int e in new[] { -1, 1 }) k.Tube(iron, V(x + a, 0.1f, z + e * 0.4f), V(x + a, 0.75f, z + e * 0.28f), 0.04f, 6); k.Tube(Pt("#C9CED2", 0.8f), V(x - 0.8f, 1.2f, z + 0.5f), V(x + 0.5f, 1.2f, z + 0.5f), 0.025f, 6); Stop(x + 0.2f, z, 3.4f, 1.1f); WoodPile(k, null, V(hi - 0.9f, 0.1f, -19.6f), 1.7f, 1.1f, 0.5f, n); Stop(hi - 0.9f, -19.6f, 1.8f, 0.7f); }
                    StreetTree(V(lo + 0.9f, 0, -16.6f), n); StreetTree(V(hi - 1.1f, 0, -16.3f), n + 3); Fire(3.2f, -18.6f);
                    fronts.Details.Add(d => { var q = PenAt(d, V(0, 0.1f, 0)); for (int i = 0; i < 3; i++) Adirondack(d, V(3.2f + Mathf.Cos(i * 1.7f - 0.6f) * 2.1f, 0.1f, -18.6f + Mathf.Sin(i * 1.7f - 0.6f) * 2.1f), 270 - (i * 1.7f - 0.6f) * Mathf.Rad2Deg, i % 2 == 0 ? "#8A2E22" : "#F4F2EC", false); for (int i = 0; i < 5; i++) Shrub(q, lo + 0.6f, -24.6f + i * 1.5f, 0.45f, "7E9A56", CourtBloom[i % 5], i); });
                    break;
                case "lodge":
                    InPine(() => HotTub(V(-3.8f, 0.1f, -21.6f), 0)); { var tub = PinesUp(); while (tub.MoveNext()) yield return null; } Stop(-3.8f, -21.6f, 2.5f, 2.5f); Fire(3.0f, -20.6f); WoodPile(k, snow, V(hi - 1.4f, 0.1f, -24.4f), 2.2f, 1.3f, 0.5f, n); Stop(hi - 1.4f, -24.4f, 2.3f, 0.7f); yield return null;
                    foreach (var (x, z, tall) in new[] { (lo + 0.4f, -24.6f, 8.5f), (lo + 0.6f, -17, 7), (hi - 0.6f, -16.4f, 9), (0.2f, -25.2f, 7.5f) }) { Fir(k, k, V(x, 0, z), tall, tall * 0.26f, n * 3 + (int)x, 9, 0.7f, true); Stop(x, z, 0.7f, 0.7f); if (Pace.Long) yield return null; } Bulbs(-6.4f, 5.6f, -24.2f, -17);
                    for (int i = 0; i < 9; i++) snow.Heap(V(lo + 0.5f + i * 2.3f, 0, i % 2 == 0 ? -25.9f : -15), 1.3f, 0.45f + i % 3 * 0.1f, 0.6f, i * 40); for (float z = -13; z < gap - 2; z += 1.8f) snow.Heap(V(far, 0, z), 0.9f, 0.45f, 1, z * 20);
                    fronts.Details.Add(d => { for (int i = 0; i < 3; i++) Adirondack(d, V(3 + Mathf.Cos(i * 1.6f) * 2.1f, 0.1f, -20.6f + Mathf.Sin(i * 1.6f) * 2.1f), 270 - i * 1.6f * Mathf.Rad2Deg, i == 1 ? "#9C3B2C" : "#6B4527", true); SnowMan(d, V(mid - s * 3.3f, 0.05f, -12.8f), s * 60, n); for (int i = 0; i < 4; i++) d.Block(Pt(new[] { "#C8313E", "#2D6CDF", "#F2B92E", "#1E9150" }[i], 0.5f), V(mid + s * 0.9f, 0.1f, -11.2f + i * 0.16f), V(0.03f, 1.75f, 0.09f)); });
                    break;
                case "beach":
                    // Boards on the sand, a hammock and a shower for salty feet.
                    for (float z = -24; z < -14.4f; z += 0.32f) k.Block(Sf("timber", "#B8A07C"), V(0.4f, 0.02f, z), V(wide * 2 - 4.4f, 0.09f, 0.28f)); yield return null; Fire(-2.4f, -19.6f); Palm(V(wide - 1.8f, 0, -23.4f), 8.5f); Palm(V(-wide + 1.9f, 0, -15.6f), 7.5f); { var steel = Pt("#C9CED2", 0.8f); k.Tube(steel, V(5.6f, 0.1f, -15), V(5.6f, 2.3f, -15), 0.04f, 8); k.Tube(steel, V(5.6f, 2.3f, -15), V(5.6f, 2.35f, -15.45f), 0.03f, 8); k.Cyl(steel, V(5.6f, 2.27f, -15.45f), 0.12f, 0.05f, 12); Stop(5.6f, -15.1f, 0.3f, 0.3f); }
                    fronts.Details.Add(d => { var q = PenAt(d, V(0, 0.11f, 0)); Hammock(q, 2.6f, 6.4f, -21.5f); Lounger(q, -6.2f, -20.8f, 180, "#F4F1E8"); Lounger(q, -6.2f, -18.8f, 180, "#2C7F9E"); Parasol(q, -7.2f, -19.8f, 2.3f, 1.4f, "#F4F1E8", "#E0A85E"); for (int i = 0; i < 3; i++) Surfboard(q, V(far + s * 1.5f + s * i * 0.6f, 0, -14.4f), Quaternion.Euler(-8, 0, 0), 2.3f + i * 0.2f, n + i); });
                    break;
                default:
                    Pool(-5.4f, 3.2f, -23.6f, -18.6f); yield return null; Grill(hi - 2, -24.6f);
                    if (spanish) { var leaf = LeafMat("6F8F4A"); foreach (float x in new[] { lo + 0.8f, hi - 1 }) { StreetTree(V(x, 0, -16.9f), n + (int)x); } k.Cyl(Sf("concrete", "#E4D4B8"), V(mid - s * 3.3f, 0.12f, -8), 1.15f, 0.5f, 24, true, 0.5f, 1.2f); k.Disc(Surf.Water("#4FA0B0", 0.6f), V(mid - s * 3.3f, 0.6f, -8), 1.05f, 24); k.Cyl(Sf("concrete", "#E4D4B8"), V(mid - s * 3.3f, 0.12f, -8), 0.16f, 1.2f, 14); k.Cyl(Sf("concrete", "#E4D4B8"), V(mid - s * 3.3f, 1.25f, -8), 0.2f, 0.16f, 18, true, 0.5f, 0.6f); Stop(mid - s * 3.3f, -8, 2.4f, 2.4f); }
                    else { Palm(V(lo + 0.7f, 0, -16.4f), glam ? 11 : 9); Palm(V(hi - 0.8f, 0, -16.4f), glam ? 12 : 8); if (glam) for (float x = lo + 0.4f; x < hi; x += 1.55f) k.Block(LeafMat("3F6E36"), V(x, 0, -25.9f), V(1.5f, 2.6f, 0.9f)); else { Bulbs(4.4f, hi - 0.4f, -22.8f, -17); Fire(6.6f, -19.8f); } }
                    fronts.Details.Add(d =>
                    {
                        var q = PenAt(d, V(0, 0.1f, 0)); string pad = spanish ? "#C8643A" : glam ? "#1F5A4C" : "#D0642E"; for (int i = 0; i < 3; i++) Lounger(q, -4.4f + i * 2.4f, -16.9f, 0, i == 1 ? "#F4F1E8" : pad); Parasol(q, -3.2f, -16.9f, 2.4f, 1.5f, "#F4F1E8", pad); Parasol(q, -0.8f, -16.9f, 2.4f, 1.5f, "#F4F1E8", pad);
                        for (int i = 0; i < 8; i++) { float x = lo + 0.6f + i * (hi - lo - 1.2f) / 7; if (i % 3 == 0) Agave(q, x, -25.1f, 0.7f, i); else Shrub(q, x, -25.1f, 0.45f, i % 2 == 0 ? "4C7D3A" : "6F8F4A", CourtBloom[(i + n) % 5], i); }
                        if (spanish) foreach (float x in new[] { gx - 3.9f, gx + 3.9f }) d.Cyl(Sf("rooftile", "#B8633F"), V(x, 0.1f, 0.2f), 0.28f, 0.55f, 14, true, 0.5f, 0.38f);
                    });
                    break;
            }
            yield return null;
            // Lamps along the drive, the way in, and the sign by the curb while it's still for sale.
            foreach (int e in new[] { -1, 1 }) foreach (float z in new[] { 0.4f, 2.6f }) { if (z > gap - 1) continue; k.Cyl(Pt("#2B2F33", 0.5f), V(gx + e * 3, 0, z), 0.05f, 0.5f, 8); lit.Cyl(Shapes.Glow(Shapes.Hex("#FFE0A8")), V(gx + e * 3, 0.42f, z), 0.055f, 0.07f, 8); }
            if (snow != null) { snow.Build(root, PineSnow, "Drifts"); yield return null; }
            var close = CloseFrontsSteps(fronts, k, lit, "Garage court"); while (close.MoveNext()) yield return null;
        }

        /// The lot as one piece of the West.
        void PutCourt(WestEstate.House h, Vector3 at, float gap, float wide)
        {
            var turn = Quaternion.Euler(0, h.Turn, 0); Vector3 a = at + turn * V(-wide, 0, -27), b = at + turn * V(wide, 0, gap);
            var p = Put("Garage court " + h.K, Mathf.Min(a.x, b.x), Mathf.Min(a.z, b.z), Mathf.Max(a.x, b.x), Mathf.Max(a.z, b.z), 340, at.y, t => t.WestCourtSteps(h, gap, wide), at.x, at.z); p.Yaw = West.Yaw + h.Turn; p.Hi = 1e5f;
        }
    }
}

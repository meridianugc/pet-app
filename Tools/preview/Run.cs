using System; using System.Collections; using System.Collections.Generic; using System.Globalization; using System.IO; using System.Linq; using System.Reflection; using System.Threading.Tasks; using UnityEngine; using PocketPet;
/// Builds one city or country the way the game does and draws pictures of it. run.exe <land> <out folder> <shots file or -> [width]
/// A shot is a line: name eyeX eyeY eyeZ targetX targetY targetZ fov (land's own coordinates, eyeY and targetY above the ground),
/// or "spots" for one at every sight, or "air".
static class Run
{
    const BindingFlags Any = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic; static HashSet<string> told = new HashSet<string>(); static int W = 960, H = 540; static Dictionary<int, (byte[] a, int w)> font = new Dictionary<int, (byte[], int)>();
    static object Call(Type t, object o, string name, params object[] a) => t.GetMethods(Any).First(m => m.Name == name && m.GetParameters().Length == a.Length).Invoke(o, a);
    static void Drain(IEnumerator e) { var s = new Stack<IEnumerator>(); s.Push(e); while (s.Count > 0) { if (!s.Peek().MoveNext()) { s.Pop(); continue; } H_Time.Now += 0.02f; if (s.Peek().Current is IEnumerator i) s.Push(i); } }
    static void Main(string[] a)
    {
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.CurrentCulture = CultureInfo.InvariantCulture; string id = a[0], dir = a[1]; Directory.CreateDirectory(dir); if (a.Length > 3) { W = int.Parse(a[3]); H = W * 9 / 16; } string home = AppDomain.CurrentDomain.BaseDirectory; Shim.Surfs = Path.Combine(home, "surf"); Shim.Skip.Add("Town"); Shim.Skip.Add("Life"); Fonts(Path.Combine(home, "font.bin")); Go(a, id, dir);
    }
    // Apart from Main: the town sets itself up the moment this starts, and by then the pictures have to be findable.
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)] static void Go(string[] a, string id, string dir)
    {
        var pk = Environment.GetEnvironmentVariable("PICK"); if (pk != null) { var q = pk.Split(','); Pick = int.Parse(q[1]) * W + int.Parse(q[0]); }
        var clock = System.Diagnostics.Stopwatch.StartNew(); var land = Abroad.Lands.First(l => l.Id == id); land.Root = new GameObject("Abroad " + id).transform; var townGo = new GameObject("Town"); var town = townGo.AddComponent<Town>(); H_Object.Found[typeof(Town)] = town; foreach (var p in typeof(Town).GetProperties(Any)) if (p.Name == "I" && p.CanWrite) p.SetValue(null, town);
        IEnumerator e = id == "italy" ? Aurelia.Build(land) : id == "sweden" ? Norrhamn.Build(land) : id == "norrland" ? Norrland.Build(land) : EuroCity.Of(id).Build(land);
        try { Drain(e); } catch (Exception x) { Console.WriteLine("ERROR: the build broke: " + x); } var tr = Environment.GetEnvironmentVariable("TRAIN"); if (tr != null) { var q = tr.Split(','); Town.Bullet = Nations.Id(id) == "japan"; for (int c = 0; c < 2; c++) { var on = new GameObject("Train").transform; on.SetParent(land.Root, false); on.position = land.W(float.Parse(q[0]), float.Parse(q[1]), float.Parse(q[2]) - c * EuroRail.CarLength); Drain(Town.EuroTrainCar(on, c, new List<UnityEngine.UI.Text>())); } } // TRAIN=x,y,z stands two cars there
        land.Built = true; Abroad.Here = land; Console.WriteLine($"{land.Name} built in {clock.Elapsed.TotalSeconds:0.0} s, {GC.GetTotalMemory(false) >> 20} MB");
        var o = land.Origin; float G(float x, float z) => Abroad.H(o.x + x, o.y + z); var shots = new List<(string n, Vector3 e, Vector3 t, float f)>(); void Shot(string n, float ex, float ey, float ez, float tx, float ty, float tz, float f) => shots.Add((n, land.W(ex, G(ex, ez) + ey, ez), land.W(tx, G(tx, tz) + ty, tz), f));
        foreach (var raw in a[2] == "-" ? new[] { "air", "spots" } : File.ReadAllLines(a[2])) { var q = raw.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries); if (q.Length == 0) continue; if (q[0] == "air") { Shot("air", -420, 170, -640, 20, 0, 20, 62); Shot("air-back", 430, 150, 560, -60, 0, -80, 62); } else if (q[0] == "spots") foreach (var (n, at, yaw) in land.Spots) { var eye = at; eye.y = Abroad.H(at.x, at.z) + 1.7f; var d = Quaternion.Euler(0, yaw, 0) * Vector3.forward; string s = new string(n.ToLower().Select(c => char.IsLetterOrDigit(c) && c < 128 ? c : '-').ToArray()); shots.Add((s, eye, eye + d * 30 + Vector3.up * 6, 78)); shots.Add((s + "-back", eye, eye - d * 30 + Vector3.up * 4, 78)); } else { var v = q.Skip(1).Select(float.Parse).ToArray(); Shot(q[0], v[0], v[1], v[2], v[3], v[4], v[5], v[6]); } }
        // PART=1/3 draws every third picture: preview.sh runs three of these side by side.
        int cn = 0, part = 0, of = 1; var pt = Environment.GetEnvironmentVariable("PART"); if (pt != null) { var q = pt.Split('/'); part = int.Parse(q[0]); of = int.Parse(q[1]); }
        foreach (var s in shots)
        {
            if (cn % of != part) { cn++; continue; }
            clock.Restart(); Town.EuroRush = true; for (int i = 0; i < 60; i++) { try { Town.EuroTick(land, s.e, false); } catch (Exception x) { string w = "ERROR: the streets broke: " + x; if (told.Add(w)) Console.WriteLine(w); break; } if (!Town.EuroBusy) break; } Town.EuroRush = false;
            foreach (var kv in land.Tiles) { var c = new Vector2((kv.Key.x + .5f) * Abroad.TileSize, (kv.Key.y + .5f) * Abroad.TileSize); bool on = (c - new Vector2(s.e.x, s.e.z)).magnitude < 1200; kv.Value.gameObject.SetActive(on); if (land.Far.TryGetValue(kv.Key, out var far)) far.SetActive(!on); }
            Draw(land, s.e, s.t, s.f, Path.Combine(dir, $"{cn++:00}-{s.n}.ppm"), out int tris, out int parts); Console.WriteLine($"{s.n}: {tris / 1000} k triangles in {parts} shapes, {clock.Elapsed.TotalSeconds:0.0} s");
        }
        var heavy = new Dictionary<string, long>(); long verts = 0; int meshes = 0; var seen = new HashSet<object>(); foreach (var w in Shim.Renderers) if (w.Target is Renderer r && !Shim.Of(r).Dead) { var m = Shim.Get(r, typeof(MeshFilter)) is MeshFilter f ? Shim.Of(f).Mesh : null; if (m is object && seen.Add(m)) { meshes++; int nv = Shim.Of(m).V?.Length ?? 0; verts += nv; string nm = Shim.Of(Shim.Of(r).Go).Name; if (Environment.GetEnvironmentVariable("WHERE") != null) { var tq = r.transform.position; nm = System.Text.RegularExpressions.Regex.Replace(Path2(r), "[-0-9., ]+", " ") + " at " + (int)((tq.x - land.Origin.x) / 200) * 200 + ";" + (int)((tq.z - land.Origin.y) / 200) * 200; } heavy[nm] = (heavy.TryGetValue(nm, out var hv) ? hv : 0) + nv; } } Console.WriteLine($"{meshes} shapes, {verts / 1000} k points, about {verts * 28 >> 20} MB on the phone's graphics chip"); Console.WriteLine("Heaviest: " + string.Join(", ", heavy.OrderByDescending(h => h.Value).Take(14).Select(h => h.Key + " " + h.Value / 1000 + "k")));
        File.WriteAllLines(Path.Combine(dir, "missed.txt"), Shim.Missed.OrderByDescending(k => k.Value).Select(k => k.Value + " " + k.Key));
    }
    static void Fonts(string f) { if (!File.Exists(f)) return; using (var r = new BinaryReader(File.OpenRead(f))) { int n = r.ReadInt32(); for (int i = 0; i < n; i++) { int c = r.ReadInt32(), w = r.ReadInt32(); font[c] = (r.ReadBytes(w * 32), w); } } }

    class Tri { public float x0, y0, z0, x1, y1, z1, x2, y2, z2, u0, v0, u1, v1, u2, v2; public Color c; public Color[] tex; public int tw, th; public bool glow; public float alpha = 1; public Vector3 w0, w1, w2; public float lit; public Pal pal; public int id, zone; public object src; public float sc = 1; }
    class Pal { public Color[] wall = new Color[8], shut = new Color[4]; public Color trim, frame, glass, foot; public Vector4 cell, win, sh; }
    static readonly Dictionary<object, Pal> pals = new Dictionary<object, Pal>(); static Color L(Color c) => new Color(Lin(c.r), Lin(c.g), Lin(c.b));
    static Pal PalOf(Material m) { if (pals.TryGetValue(m, out var p)) return p; p = null; if (m.name.StartsWith("Palazzo")) { p = new Pal(); for (int i = 0; i < 8; i++) p.wall[i] = L(m.GetColor("_Wall" + i)); for (int i = 0; i < 4; i++) p.shut[i] = L(m.GetColor("_Shutter" + i)); p.trim = L(m.GetColor("_Trim")); p.frame = L(m.GetColor("_Frame")); p.glass = L(m.GetColor("_Glass")); p.foot = L(m.GetColor("_Foot")); p.cell = m.GetVector("_Cell"); p.win = m.GetVector("_Win"); p.sh = m.GetVector("_Shut"); } return pals[m] = p; }
    static string Path2(object r) { string s = ""; for (var t = Shim.Of(Shim.Of(r).Go).Tr; !(t is null); t = Shim.Of(t).Up) s = Shim.Of(Shim.Of(t).Go).Name + "/" + s; return s; }
    static float Lin(float v) => v <= 0 ? 0 : (float)Math.Pow(v, 2.2);
    static Color[] Mip(Texture t, float level, out int w, out int h) { var s = Shim.Of(t); if (s.Mips == null) { s.Mips = new List<Color[]>(); var b = s.Px.Select(c => new Color(Lin(c.r / 255f), Lin(c.g / 255f), Lin(c.b / 255f), c.a / 255f)).ToArray(); s.Mips.Add(b); int mw = s.W, mh = s.H; while (mw > 1 && mh > 1) { int nw = mw / 2, nh = mh / 2; var n = new Color[nw * nh]; for (int y = 0; y < nh; y++) for (int x = 0; x < nw; x++) n[y * nw + x] = (b[2 * y * mw + 2 * x] + b[2 * y * mw + 2 * x + 1] + b[(2 * y + 1) * mw + 2 * x] + b[(2 * y + 1) * mw + 2 * x + 1]) * 0.25f; s.Mips.Add(n); b = n; mw = nw; mh = nh; } } int l = Mathf.Clamp(Mathf.RoundToInt(level), 0, s.Mips.Count - 1); w = Math.Max(1, s.W >> l); h = Math.Max(1, s.H >> l); return s.Mips[l]; }

    static readonly Vector3 Sun = new Vector3(-0.45f, 0.75f, -0.5f).normalized;
    static void Draw(Abroad.Land land, Vector3 eye, Vector3 target, float fov, string file, out int count, out int parts)
    {
        var fw = (target - eye).normalized; var rt = Vector3.Cross(Vector3.up, fw).normalized; var up = Vector3.Cross(fw, rt); float f = H / 2f / Mathf.Tan(fov * Mathf.Deg2Rad / 2), far = 2600; var tris = new List<Tri>(1 << 18); parts = 0;
        Eye(rt, up, fw, f);
        // What the sun can't reach: how high things stand seen from the sun, 0.25 m a dot round the camera.
        const int SM = 1600; float cell = 0.3f; var shadow = new float[SM * SM]; for (int i = 0; i < shadow.Length; i++) shadow[i] = -1e9f; var sr = Vector3.Cross(Vector3.up, Sun).normalized; var su = Vector3.Cross(Sun, sr); var mid = eye + fw * 150;
        foreach (var wr in Shim.Renderers)
        {
            var r = wr.Target as Renderer; if (r is null) continue; var rs = Shim.Of(r); if (rs.Dead || rs.Dead2 || !rs.On || rs.Mats == null || rs.Go is null || !Shim.Seen(rs.Go)) continue; var mesh = Shim.Get(r, typeof(MeshFilter)) is MeshFilter mf ? Shim.Of(mf).Mesh : rs.Mesh; if (mesh is null) continue; var ms = Shim.Of(mesh); if (ms.V == null || ms.T == null) continue;
            var tr = Shim.Of(rs.Go).Tr; var m = tr.localToWorldMatrix; var bc = m.MultiplyPoint3x4(ms.B.center); float rad = ms.B.extents.magnitude * Mathf.Max(Mathf.Abs(tr.lossyScale.x), Mathf.Max(Mathf.Abs(tr.lossyScale.y), Mathf.Abs(tr.lossyScale.z))); if (Vector3.Dot(bc - eye, fw) < -rad - 60) continue; if ((bc - eye).magnitude - rad > far) continue; if (rad < 0.004f * ((bc - eye).magnitude - rad)) continue; if (rs.Cast != 3) parts++;
            int n = ms.V.Length; var wv = new Vector3[n]; for (int i = 0; i < n; i++) wv[i] = m.MultiplyPoint3x4(ms.V[i]); var nq = tr.rotation;
            for (int s = 0; s < ms.T.Count; s++)
            {
                var mat = rs.Mats[Math.Min(s, rs.Mats.Length - 1)]; if (mat is null) continue; var col = Shim.Tint(mat); if (Shim.Of(mat).Name == "Trees in blossom") col = new Color(2.4f, 1.15f, 2.4f, 1); bool glow = Shapes.IsGlow(mat, out _) || Shim.Of(mat).Name == "Chart glow"; bool cloudy = Shim.Of(mat).Queue >= 2900 && col.a < 0.98f; var tex = mat.GetTexture("_BaseMap"); if (tex is object && Shim.Of(tex).Px == null) tex = null; col = new Color(Lin(col.r), Lin(col.g), Lin(col.b), cloudy ? Mathf.Max(0.35f, col.a) : 1); var sc = mat.GetTextureScale("_BaseMap"); var pal = PalOf(mat); if (pal != null) sc = Vector2.one;
                var T = ms.T[s]; for (int i = 0; i + 2 < T.Length; i += 3)
                {
                    int a = T[i], b = T[i + 1], c = T[i + 2]; Vector3 A = wv[a], B = wv[b], C = wv[c]; var cr = Vector3.Cross(B - A, C - A);
                    if (!cloudy && rs.Cast != 0) Shade(shadow, SM, cell, A - mid, B - mid, C - mid, sr, su);
                    if (rs.Cast == 3 || Vector3.Dot(cr, A - eye) >= 0) continue; var nm = ms.N != null && ms.N.Length == n ? (nq * (ms.N[a] + ms.N[b] + ms.N[c])).normalized : cr.normalized; float sun = Mathf.Max(0, Vector3.Dot(nm, Sun));
                    var P = new[] { A, B, C }; var U = ms.U != null && ms.U.Length == n ? new[] { Vector2.Scale(ms.U[a], sc), Vector2.Scale(ms.U[b], sc), Vector2.Scale(ms.U[c], sc) } : new Vector2[3]; Clip(tris, P, U, eye, rt, up, fw, f, t => { t.c = col; t.glow = glow; t.lit = sun; t.alpha = col.a; if (glow) t.lit = -1; else t.lit = sun; t.glow = glow; t.nm = nm; t.pal = pal; t.sc = pal != null ? mat.GetTextureScale("_BaseMap").x : 1; t.src = r; }, tex);
                }
            }
        }
        // Words: each is a canvas of its own.
        foreach (var t in land.Root.GetComponentsInChildren<Canvas>(false)) { var rs = (RectTransform)t.transform; string s = Shim.Of(Shim.Of(t).Go).Name; if (s.StartsWith("Letters ")) s = s.Substring(8); else { var tx = t.GetComponentInChildren<UnityEngine.UI.Text>(); if (tx is null) continue; s = tx.text; } if (string.IsNullOrEmpty(s)) continue; Words(tris, s, rs, eye, rt, up, fw, f, t); }
        count = tris.Count; var img = new Color[W * H]; var zb = new float[W * H]; var haze = new Color(0.62f, 0.72f, 0.82f); for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { float e = Vector3.Dot((fw * f + up * (H / 2f - y) + rt * (x - W / 2f)).normalized, Vector3.up); img[y * W + x] = Color.Lerp(haze, new Color(0.2f, 0.36f, 0.68f), Mathf.Clamp01(e * 1.6f)); }
        foreach (bool see in new[] { false, true }) Parallel.For(0, 8, band => { int y0 = band * H / 8, y1 = (band + 1) * H / 8; foreach (var t in tris) if (t.alpha < 1 == see) Fill(t, img, zb, y0, y1, eye, haze, shadow, SM, cell, mid, sr, su); });
        if (Pick >= 0 && Hit != null) { var hm = Shim.Of(Hit).Mats[0]; Console.WriteLine("there: " + Path2(Hit) + " " + string.Join(", ", Shim.Of(Hit).Mats.Select(q => Shim.Of(q).Name + " " + Shim.Tint(q) + " tex " + (q.GetTexture("_BaseMap") is Texture tq ? Shim.Of(tq).W + " " + (Shim.Of(tq).Px?[7].ToString() ?? "none") : "null") + " " + (PalOf(q)?.wall[1].ToString() ?? "no pal")))); }
        using (var o = new BufferedStream(File.Create(file))) { var h = System.Text.Encoding.ASCII.GetBytes($"P6\n{W} {H}\n255\n"); o.Write(h, 0, h.Length); foreach (var c in img) foreach (float v in new[] { c.r, c.g, c.b }) { float q = v * 1.15f; q = q * (1 + q / 4) / (1 + q); o.WriteByte((byte)Mathf.Clamp(Mathf.Pow(q, 1 / 2.2f) * 285, 0, 255)); } }
    }
    static void Shade(float[] s, int n, float cell, Vector3 a, Vector3 b, Vector3 c, Vector3 r, Vector3 u)
    {
        float ax = Vector3.Dot(a, r) / cell + n / 2, ay = Vector3.Dot(a, u) / cell + n / 2, bx = Vector3.Dot(b, r) / cell + n / 2, by = Vector3.Dot(b, u) / cell + n / 2, cx = Vector3.Dot(c, r) / cell + n / 2, cy = Vector3.Dot(c, u) / cell + n / 2; int x0 = Math.Max(0, (int)Mathf.Ceil(Mathf.Min(ax, Mathf.Min(bx, cx)))), x1 = Math.Min(n - 1, (int)Mathf.Max(ax, Mathf.Max(bx, cx))), y0 = Math.Max(0, (int)Mathf.Ceil(Mathf.Min(ay, Mathf.Min(by, cy)))), y1 = Math.Min(n - 1, (int)Mathf.Max(ay, Mathf.Max(by, cy))); if (x0 > x1 || y0 > y1) return;
        float d = (by - cy) * (ax - cx) + (cx - bx) * (ay - cy); if (Mathf.Abs(d) < 1e-6f) return; float za = Vector3.Dot(a, Sun), zb = Vector3.Dot(b, Sun), zc = Vector3.Dot(c, Sun); for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) { float w0 = ((by - cy) * (x - cx) + (cx - bx) * (y - cy)) / d, w1 = ((cy - ay) * (x - cx) + (ax - cx) * (y - cy)) / d, w2 = 1 - w0 - w1; if (w0 < 0 || w1 < 0 || w2 < 0) continue; float z = w0 * za + w1 * zb + w2 * zc; if (z > s[y * n + x]) s[y * n + x] = z; }
    }
    class Set { public Color c; public bool glow; public float lit, alpha; public Vector3 nm; public Pal pal; public float sc = 1; public object src; }
    static void Clip(List<Tri> to, Vector3[] P, Vector2[] U, Vector3 eye, Vector3 rt, Vector3 up, Vector3 fw, float f, Action<Set> set, Texture tex)
    {
        const float near = 0.12f; var v = new List<(Vector3 c, Vector2 u)>(4); for (int i = 0; i < 3; i++) { var d = P[i] - eye; var e = P[(i + 1) % 3] - eye; var a = new Vector3(Vector3.Dot(d, rt), Vector3.Dot(d, up), Vector3.Dot(d, fw)); var b = new Vector3(Vector3.Dot(e, rt), Vector3.Dot(e, up), Vector3.Dot(e, fw)); if (a.z >= near) v.Add((a, U[i])); if (a.z >= near != b.z >= near) { float t = (near - a.z) / (b.z - a.z); v.Add((Vector3.Lerp(a, b, t), Vector2.Lerp(U[i], U[(i + 1) % 3], t))); } }
        if (v.Count < 3) return; var s = new Set(); set(s); for (int i = 1; i + 1 < v.Count; i++)
        {
            var t = new Tri { c = s.c, glow = s.glow, lit = s.lit, alpha = s.alpha, src = s.src, pal = s.pal, sc = s.sc }; if (t.pal != null) { var m = (U[0] + U[1] + U[2]) / 3; t.id = (int)Mathf.Floor(m.x * 2 / 128); t.zone = (int)Mathf.Floor(m.y * 2 / 256); } void Q((Vector3 c, Vector2 u) p, out float x, out float y, out float z, out float pu, out float pv) { z = 1 / p.c.z; x = W / 2f + p.c.x * f * z; y = H / 2f - p.c.y * f * z; pu = p.u.x * z; pv = p.u.y * z; }
            Q(v[0], out t.x0, out t.y0, out t.z0, out t.u0, out t.v0); Q(v[i], out t.x1, out t.y1, out t.z1, out t.u1, out t.v1); Q(v[i + 1], out t.x2, out t.y2, out t.z2, out t.u2, out t.v2); if (Mathf.Max(t.x0, Mathf.Max(t.x1, t.x2)) < 0 || Mathf.Min(t.x0, Mathf.Min(t.x1, t.x2)) > W || Mathf.Max(t.y0, Mathf.Max(t.y1, t.y2)) < 0 || Mathf.Min(t.y0, Mathf.Min(t.y1, t.y2)) > H) continue;
            if (tex is object) { float px = Mathf.Abs((t.x1 - t.x0) * (t.y2 - t.y0) - (t.x2 - t.x0) * (t.y1 - t.y0)), uv = Mathf.Abs((v[i].u.x - v[0].u.x) * (v[i + 1].u.y - v[0].u.y) - (v[i + 1].u.x - v[0].u.x) * (v[i].u.y - v[0].u.y)) * Shim.Of(tex).W * Shim.Of(tex).H * t.sc * t.sc; t.tex = Mip(tex, uv <= 1e-6f ? 0 : 0.5f * Mathf.Log(uv / Mathf.Max(1e-4f, px), 2), out t.tw, out t.th); }
            to.Add(t);
        }
    }
    static int Pick = -1; static object Hit;
    static void Fill(Tri t, Color[] img, float[] zb, int ya, int yb, Vector3 eye, Color haze, float[] sh, int SM, float cell, Vector3 mid, Vector3 sr, Vector3 su)
    {
        int y0 = Math.Max(ya, (int)Mathf.Ceil(Mathf.Min(t.y0, Mathf.Min(t.y1, t.y2)) - .5f)), y1 = Math.Min(yb - 1, (int)Mathf.Max(t.y0, Mathf.Max(t.y1, t.y2))); if (y0 > y1) return; int x0 = Math.Max(0, (int)Mathf.Ceil(Mathf.Min(t.x0, Mathf.Min(t.x1, t.x2)) - .5f)), x1 = Math.Min(W - 1, (int)Mathf.Max(t.x0, Mathf.Max(t.x1, t.x2))); if (x0 > x1) return;
        float d = (t.y1 - t.y2) * (t.x0 - t.x2) + (t.x2 - t.x1) * (t.y0 - t.y2); if (Mathf.Abs(d) < 1e-7f) return; var fwv = Ey.fw; for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
        {
            float px = x + .5f, py = y + .5f, a = ((t.y1 - t.y2) * (px - t.x2) + (t.x2 - t.x1) * (py - t.y2)) / d, b = ((t.y2 - t.y0) * (px - t.x2) + (t.x0 - t.x2) * (py - t.y2)) / d, c = 1 - a - b; if (a < 0 || b < 0 || c < 0) continue; float iz = a * t.z0 + b * t.z1 + c * t.z2; int i = y * W + x; if (iz <= zb[i]) continue; float z = 1 / iz; var col = t.c;
            if (t.tex != null) { float u = (a * t.u0 + b * t.u1 + c * t.u2) * z, v = (a * t.v0 + b * t.v1 + c * t.v2) * z; float pu = u * 2 - t.id * 128, pv = v * 2 - t.zone * 256; u *= t.sc; v *= t.sc; u -= Mathf.Floor(u); v -= Mathf.Floor(v); var q = t.tex[Math.Min(t.th - 1, (int)(v * t.th)) * t.tw + Math.Min(t.tw - 1, (int)(u * t.tw))]; if (q.a < 0.4f) continue; col = new Color(col.r * q.r, col.g * q.g, col.b * q.b); if (t.pal != null) col = Front(t.pal, t.id, t.zone, pu, pv, q); }
            float dist = z; if (!t.glow) { float lit = t.lit; if (lit > 0) { var w = eye + (Ey.rt * (px - W / 2f) + Ey.up * (H / 2f - py) + Ey.fw * Ey.f) * (z / Ey.f) - mid; int sx = (int)(Vector3.Dot(w, sr) / cell + SM / 2), sy = (int)(Vector3.Dot(w, su) / cell + SM / 2); if (sx >= 0 && sy >= 0 && sx < SM && sy < SM && sh[sy * SM + sx] > Vector3.Dot(w, Sun) + 0.35f + z * 0.004f) lit = 0; } float k = lit * 1.25f; col = new Color(col.r * (k * 1.08f + 0.42f), col.g * (k + 0.46f), col.b * (k * 0.86f + 0.56f)); }
            float fog = Mathf.Clamp01((dist - 90) / 900) * 0.8f; col = Color.Lerp(col, haze, fog); if (t.alpha < 1) img[i] = Color.Lerp(img[i], col, t.alpha); else { img[i] = col; zb[i] = iz; if (i == Pick) Hit = t.src; }
        }
    }
    /// A plain version of Palazzo.shader: the painted wall, its windows with frames, shutters and stone round them.
    static Color Front(Pal p, int id, int zone, float x, float y, Color tex)
    {
        var w = p.wall[((id % 8) + 8) % 8]; var c = new Color(w.r * tex.r, w.g * tex.g, w.b * tex.b); if (zone > 1) return Color.Lerp(c, p.foot, 0.8f); if (zone == 1) return c; float fx = Mathf.Repeat(x, p.cell.x) - p.cell.x / 2, fy = Mathf.Repeat(y, p.cell.y), ax = Mathf.Abs(fx), half = p.win.x;
        if (fy > p.win.y && fy < p.win.z) { if (ax < half) { if (ax > half - 0.07f || ax < 0.03f || fy < p.win.y + 0.07f || fy > p.win.z - 0.07f || Mathf.Repeat(fy - p.win.y, 0.62f) < 0.035f) return p.frame; return p.glass * 0.28f; } if (p.sh.x > 0 && ax < half + p.sh.x) return p.shut[Math.Abs(id / 8) % 4]; }
        if (ax < half + p.sh.w && fy > p.win.y - p.sh.w && fy < p.win.z + p.sh.w) return p.trim; return c;
    }
    static class Ey { public static Vector3 rt, up, fw; public static float f; }
    static void Words(List<Tri> to, string s, RectTransform r, Vector3 eye, Vector3 rt, Vector3 up, Vector3 fw, float f, Canvas cv)
    {
        var q = r.rotation; var at = r.position; if (Vector3.Dot(at - eye, q * Vector3.forward) < 0) return; if ((at - eye).magnitude > 260) return; float w = r.sizeDelta.x * r.lossyScale.x, h = r.sizeDelta.y * r.lossyScale.y; float total = 0; foreach (char c in s) total += font.TryGetValue(c, out var g) ? g.w : 16; if (total == 0) return; float tall = Mathf.Min(h * 0.8f, w / total * 32), px = tall / 32, x = -total * px / 2; var ink = Color.white; var gr = cv.GetComponentInChildren<UnityEngine.UI.Graphic>(); if (gr is object) ink = gr.color; ink = new Color(Lin(ink.r), Lin(ink.g), Lin(ink.b));
        foreach (char c in s) { if (font.TryGetValue(c, out var g)) for (int y = 0; y < 32; y += 2) for (int i = 0; i < g.w; ) { if (g.a[y * g.w + i] < 110) { i++; continue; } int e = i; while (e < g.w && g.a[y * g.w + e] >= 110) e++; Vector3 V(float a, float b) => at + q * new Vector3(x + a * px, tall / 2 - b * px, -0.01f); Vector3 A = V(i, y + 2), B = V(i, y), C = V(e, y), D = V(e, y + 2); foreach (var P in new[] { new[] { A, B, C }, new[] { A, C, D } }) Clip(to, P, new Vector2[3], eye, rt, up, fw, f, t => { t.c = ink; t.lit = 0.5f; t.alpha = 1; t.glow = true; }, null); i = e; } x += (font.TryGetValue(c, out var k) ? k.w : 16) * px; }
    }
    public static void Eye(Vector3 rt, Vector3 up, Vector3 fw, float f) { Ey.rt = rt; Ey.up = up; Ey.fw = fw; Ey.f = f; }
}

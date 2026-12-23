// What an old European front adds to a city wall (Tower.hlsl): louvered shutters folded back or
// pulled to, a stone surround, round or pointed heads, cut-stone ground floors.
// Written so it can be read as GLSL too (Tools/preview uses the same file), so no int/float mixing.
#ifndef POCKETPET_PALAZZO
#define POCKETPET_PALAZZO

struct PalazzoHit
{
    float stone;     // 1 on the stone round the window
    float shutter;   // 1 on a shutter
    float slat;      // how bright that bit of louver is
    float sun;       // 0 where a shutter or the surround throws its shadow on the wall
    float groove;    // 1 in the joints of cut stone
    float2 lean;     // which way the stone's edge leans
};

// Meters outside an opening from lo to hi (negative inside). kind 0 flat, 1 round, 2 pointed.
float ArchGap(float2 f, float2 lo, float2 hi, float kind)
{
    float cx = (lo.x + hi.x) * 0.5, hw = (hi.x - lo.x) * 0.5;
    float side = abs(f.x - cx) - hw;
    if (kind < 0.5) return max(side, max(lo.y - f.y, f.y - hi.y));
    float r = kind < 1.5 ? hw : hw * 1.7;
    float rise = kind < 1.5 ? hw : sqrt(max(r * r - (r - hw) * (r - hw), 0.0));
    float2 q = float2(abs(f.x - cx) + (r - hw), f.y - (hi.y - rise));
    float top = q.y > 0.0 ? length(q) - r : side;
    return max(top, lo.y - f.y);
}

// Is this window shut? The same sum is done in TownEuroFront.cs, so the real shutters agree.
float IsShut(float2 cell, float id, float share) { return 1.0 - step(share, fmod(cell.x * 7.0 + cell.y * 13.0 + id * 5.0, 17.0)); }

// p: meters along (counted from the start of this building's own stretch) and up. shut: shutter width,
// how many windows in 17 are shut, head shape, width of the stone round the window.
PalazzoHit DressWall(TowerLook k, float4 shut, float2 p, float2 w, float3 sun, float id, inout TowerHit h)
{
    PalazzoHit o;
    o.stone = 0.0; o.shutter = 0.0; o.slat = 1.0; o.sun = 1.0; o.groove = 0.0; o.lean = float2(0.0, 0.0);
    float2 size = k.cell.xy;
    float2 cell = floor(p / size), f = p - cell * size;
    float2 lo = float2(k.win.x, k.win.y), hi = float2(size.x - k.win.x, k.win.z);
    float px = max(w.x, w.y);
    float far = saturate(max(w.x / size.x, w.y / size.y) * 2.2 - 0.25);
    float gap = ArchGap(f, lo, hi, shut.z);
    if (shut.z > 0.5)
    {
        float inside = saturate(0.5 - gap / px);
        h.open *= lerp(inside, 0.86, far);
        h.frame = max(h.frame, saturate((gap + k.bars.z * 1.3) / px + 0.5) * (1.0 - far));
    }
    // The surround, its light top edge and dark underside.
    float ring = saturate(0.5 - (gap - shut.w) / px) * step(0.001, shut.w);
    float sill = Cover(f.x, lo.x - shut.w - 0.08, hi.x + shut.w + 0.08, w.x) * Cover(f.y, lo.y - 0.14, lo.y, w.y) * step(0.001, shut.w);
    o.stone = max(ring, sill) * (1.0 - h.open);
    // Shutters.
    if (shut.x > 0.01)
    {
        float closed = IsShut(cell, id, shut.y);
        float hw = (hi.x - lo.x) * 0.5;
        float near = lerp(lo.x - shut.w - shut.x, lo.x, closed), wide = lerp(shut.x, hw, closed);
        float mx = min(f.x, size.x - f.x);                      // both sides at once
        float y1 = shut.z > 0.5 ? hi.y - hw * 0.9 : hi.y;
        float s = Cover(mx, near, near + wide, w.x) * Cover(f.y, lo.y, y1, w.y);
        // Shade on the wall beside it, on the side away from the sun.
        float2 sh = f + sun.xy * (0.05 / max(sun.z, 0.05));
        float smx = min(sh.x, size.x - sh.x);
        float cast = step(near, smx) * step(smx, near + wide) * step(lo.y, sh.y) * step(sh.y, y1);
        o.sun = 1.0 - cast * (1.0 - s) * (1.0 - far);
        o.shutter = lerp(s, 2.0 * wide * (y1 - lo.y) / (size.x * size.y), far);
        float rim = min(min(mx - near, near + wide - mx), min(f.y - lo.y, y1 - f.y));
        rim = min(rim, abs(f.y - (lo.y + y1) * 0.5) + 0.01);
        float flat_ = saturate((0.055 - rim) / px + 0.5);
        float slat = frac(f.y / 0.075);
        float seen = saturate(0.03 / w.y);                       // too small to see: use the average
        o.slat = lerp(lerp(0.68, 0.45 + 0.62 * slat, seen), 1.0, flat_);
        o.stone *= 1.0 - o.shutter;
        h.open *= 1.0 - s;
    }
    return o;
}

// Cut stone in courses with sunk joints.
PalazzoHit CutStone(float2 p, float2 w)
{
    PalazzoHit o;
    o.stone = 1.0; o.shutter = 0.0; o.slat = 1.0; o.sun = 1.0;
    float row = floor(p.y / 0.46);
    float2 q = float2(p.x + fmod(row, 2.0) * 0.55, p.y);
    float2 f = frac(q / float2(1.1, 0.46)) * float2(1.1, 0.46);
    float2 e = min(f, float2(1.1, 0.46) - f);
    float2 seen = saturate(0.03 / w);
    float2 g = saturate((0.022 - e) / w + 0.5) * seen;
    o.groove = max(g.x, g.y);
    float2 bevel = saturate((0.05 - e) / 0.03) * seen;
    o.lean = float2(f.x < 0.55 ? -bevel.x : bevel.x, f.y < 0.23 ? -bevel.y : bevel.y) * 0.7;
    return o;
}
#endif

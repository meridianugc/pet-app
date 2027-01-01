// What a city wall looks like from the street, worked out for each dot on the screen: masonry or
// steel between the windows, windows set back into it with frames, and a real room behind every
// pane that shifts as you walk past, with curtains, blinds, furniture and lights left on at night.
// p is meters along the wall and up it; d is the way you look, in the wall's own space
// (x along, y up, z out of the wall), so d.z is negative.
#ifndef POCKETPET_TOWER
#define POCKETPET_TOWER

float Rnd(float2 c) { float3 q = frac(float3(c.xyx) * float3(0.1031, 0.1030, 0.0973)); q += dot(q, q.yzx + 33.33); return frac((q.x + q.y) * q.z); }

// How much of the dot (w wide) lies between a and b.
float Cover(float x, float a, float b, float w) { return saturate((min(x + w * 0.5, b) - max(x - w * 0.5, a)) / w); }

struct TowerLook
{
    float4 cell;     // bay width, floor height, bays to a room, room depth
    float4 win;      // left/right margin, sill, head, how deep the window is set back
    float4 bars;     // panes across, panes up, bar width, height of the stone band between floors
    float4 life;     // share of rooms lit at night, share with curtains or blinds, least mirroring, office (1) or home (0)
};

struct TowerHit
{
    float open;      // 1 in the window opening, 0 on the wall
    float frame;     // 1 on the frame and bars
    float reveal;    // 1 on the side of the opening
    float band;      // 1 on the stone band between floors
    float sunIn;     // is the sun on this part of the frame or glass
    float3 room;     // color of what's behind the glass, before light
    float3 glow;     // light coming out of it
    float shade;     // how dim daylight is that far in
    float2 pane;     // which pane (for the slight tilt every pane has)
};

float3 Pick(float h, float3 a, float3 b, float3 c, float3 e) { return h < 0.25 ? a : h < 0.5 ? b : h < 0.75 ? c : e; }

TowerHit LookAtWall(TowerLook k, float2 p, float2 w, float3 d, float3 sun, float night)
{
    TowerHit o = (TowerHit)0;
    float bay = k.cell.x, high = k.cell.y;
    float2 cell = floor(p / float2(bay, high));
    float2 f = p - cell * float2(bay, high);
    float x0 = k.win.x, x1 = bay - k.win.x, y0 = k.win.y, y1 = k.win.z, deep = k.win.w;
    d.z = min(d.z, -0.02);

    o.band = Cover(f.y, high - k.bars.w, high, w.y);
    float far = saturate(max(w.x / bay, w.y / high) * 2.2 - 0.25);       // windows smaller than a dot: use the average
    float hole = Cover(f.x, x0, x1, w.x) * Cover(f.y, y0, y1, w.y);
    float mean = (x1 - x0) * (y1 - y0) / (bay * high);
    o.open = lerp(hole, mean, far);

    // Into the opening: do we hit its side, or get to the glass?
    float t = deep / -d.z;
    float2 q = f + d.xy * t;
    float2 slack = w * 0.5 + 1e-4;
    float inX = Cover(q.x, x0, x1, w.x), inY = Cover(q.y, y0, y1, w.y);
    o.reveal = 1 - inX * inY;
    q = clamp(q, float2(x0, y0) + slack, float2(x1, y1) - slack);

    // Is the sun on it, or does the wall around it throw its shadow in?
    float2 s = q + sun.xy * (deep / max(sun.z, 0.02));
    o.sunIn = step(0.02, sun.z) * smoothstep(x0 - 0.02, x0 + 0.02, s.x) * smoothstep(x1 + 0.02, x1 - 0.02, s.x) * smoothstep(y1 + 0.02, y1 - 0.02, s.y);

    // Frame round the edge, bars between the panes.
    float2 size = float2(x1 - x0, y1 - y0);
    float2 g = (q - float2(x0, y0)) / size;
    float2 n = max(k.bars.xy, 1);
    float2 pane = floor(g * n), at = (frac(g * n) - 0.5) * size / n;
    float2 edge = size / n * 0.5 - abs(at);
    float bw = k.bars.z * 0.5;
    float2 rim = min(q - float2(x0, y0), float2(x1, y1) - q);
    float2 fr = saturate((max(bw, 0) - edge) / w + 0.5);
    float2 fr2 = saturate((k.bars.z * 1.25 - rim) / w + 0.5);
    o.frame = max(max(fr.x, fr.y), max(fr2.x, fr2.y));
    o.frame = lerp(o.frame, saturate(k.bars.z * (n.x / size.x + n.y / size.y) * 1.3), far);
    o.pane = cell * 7 + pane;

    // The room.
    float bays = max(k.cell.z, 1), rw = bay * bays;
    float2 room = float2(floor(cell.x / bays), cell.y);
    float h = Rnd(room + 3.1), h2 = Rnd(room * 1.7 + 11.3), h3 = Rnd(room * 2.3 + 47.9), h4 = Rnd(cell * 1.3 + 5.7);
    float3 r = float3(q.x + (cell.x - room.x * bays) * bay, q.y, -deep);
    float office = k.life.w, depth = k.cell.w * (0.7 + 0.6 * h2), top = high - 0.4;
    float3 away = float3(d.x > 0 ? rw - r.x : -r.x, d.y > 0 ? top - r.y : -r.y, -depth - r.z);
    float3 dd = float3(d.x > 0 ? max(d.x, 1e-4) : min(d.x, -1e-4), d.y > 0 ? max(d.y, 1e-4) : min(d.y, -1e-4), d.z);
    float3 tt = away / dd;
    float th = min(tt.x, min(tt.y, tt.z));
    float3 e = r + d * th;
    float3 paint = lerp(Pick(h, float3(0.62, 0.55, 0.44), float3(0.42, 0.50, 0.52), float3(0.66, 0.62, 0.56), float3(0.52, 0.36, 0.28)), float3(0.62, 0.62, 0.60), office * 0.8);
    float3 c;
    if (th == tt.y)
    {
        c = d.y > 0 ? float3(0.72, 0.71, 0.68) : lerp(float3(0.24, 0.15, 0.09), float3(0.20, 0.21, 0.23), office);
    }
    else if (th == tt.z)
    {
        // Back wall: a doorway, and pictures or shelves.
        float dx = 0.4 + h3 * max(rw - 1.6, 0.1);
        float door = step(dx, e.x) * step(e.x, dx + 0.85) * step(e.y, 2.05);
        float px = frac(dx / rw + 0.45) * rw;
        float art = step(abs(e.x - px), 0.42) * step(abs(e.y - 1.55), 0.3);
        c = lerp(paint, float3(0.10, 0.08, 0.07), door);
        c = lerp(c, Pick(h2, float3(0.45, 0.16, 0.10), float3(0.10, 0.22, 0.30), float3(0.50, 0.40, 0.14), float3(0.14, 0.24, 0.15)), art * (1 - door));
    }
    else c = paint * 0.86;

    // Something standing in the room: a sofa, a desk, a cupboard, a plant.
    float tm = (-(deep + 0.9 + h3 * 0.8) - r.z) / d.z;
    float3 m = r + d * tm;
    float slot = floor(m.x / 0.9), hs = Rnd(float2(slot, room.y * 3.0) + room.x * 9.0);
    float tall = hs < 0.35 ? 0 : hs < 0.7 ? 0.78 : hs < 0.88 ? 1.15 : 1.75;
    if (tm < th && m.x > 0 && m.x < rw && m.y < tall)
    {
        c = Pick(frac(hs * 7.3), float3(0.16, 0.10, 0.07), float3(0.12, 0.15, 0.19), float3(0.30, 0.24, 0.17), float3(0.09, 0.16, 0.08)) * (m.y > tall - 0.07 ? 1.5 : 1);
        e = m;
    }
    float inside = length(e - r);
    o.shade = exp(-inside * 0.42) * 0.8 + 0.04;

    // Curtains drawn part way, or a blind.
    float cover = 0; float3 cloth = Pick(h4, float3(0.62, 0.57, 0.47), float3(0.44, 0.40, 0.35), float3(0.38, 0.44, 0.47), float3(0.60, 0.50, 0.42));
    if (h4 * 1.0001 < k.life.y)
    {
        float kind = Rnd(cell * 3.1 + 21.7);
        if (kind < 0.55 && office < 0.5)
        {
            float pull = (0.14 + 0.36 * Rnd(cell + 71.3)) * size.x, near = min(q.x - x0, x1 - q.x);
            cover = saturate((pull - near) / w.x + 0.5);
            cloth *= 0.78 + 0.22 * sin(q.x * 58) * saturate(0.03 / w.x);
        }
        else
        {
            float low = y0 + size.y * (0.15 + 0.75 * Rnd(cell * 2.7 + 9.1));
            cover = saturate((q.y - low) / w.y + 0.5);
            cloth = lerp(cloth, float3(0.66, 0.65, 0.62), 0.5) * (0.82 + 0.18 * sin(q.y * 110) * saturate(0.016 / w.y));
        }
    }

    // Who has a light on.
    // Shops have their lights on all day.
    float share = lerp(max(0.06 + office * 0.22, step(0.9, k.life.x) * 0.92), k.life.x, night);
    // From far away: patches of light, a few rooms each, so a skyline still sparkles instead of going evenly gray.
    float big = exp2(ceil(log2(max(max(w.x / bay, w.y / high) * 2.5, 1))));
    float some = Rnd(floor(cell / big) + big * 1.7) < share * 0.8 ? 1.9 : 0.35;
    float lit = lerp(step(h3, share), share * lerp(1, some, night), far);
    float3 lamp = lerp(Pick(h2, float3(1.0, 0.62, 0.28), float3(1.0, 0.70, 0.38), float3(1.0, 0.56, 0.24), float3(0.78, 0.86, 1.0)), float3(0.95, 0.93, 0.82), office * 0.75);
    float spread = 0.55 + 0.45 * saturate(e.y / high);
    float fixture = office * step(0, d.y) * (th == tt.y ? 1 : 0) * step(abs(frac(e.x / 1.5) - 0.5), 0.12) * step(abs(frac(-e.z / 1.8) - 0.5), 0.34);
    o.room = lerp(c, cloth, cover);
    o.shade = lerp(o.shade, 0.75, cover);
    o.glow = lamp * lit * lerp(0.55, 1.05, night) * lerp(c * spread * 1.25 + fixture * 1.6, cloth * 0.62, cover);
    float3 usual = lamp * lerp(0.05, 1.5, night) * lit;     // brighter than life after dark, or a city far off goes gray
    o.glow = lerp(o.glow, usual, far);
    o.room = lerp(o.room, float3(0.30, 0.28, 0.25), far); o.shade = lerp(o.shade, 0.32, far);
    return o;
}
#endif

// What the time of year does to the land, the same for every shader that asks. Season.cs sets these.
#ifndef POCKETPET_SEASON
#define POCKETPET_SEASON

float4 _SeasonSnow;     // how deep the snow lies (0 to 1), south of this z there's none, over how many meters it starts, 1 / how sharp its edge is
float4 _SeasonLeaf;     // how far the leaves have turned, how many have come down, blossom, flowers in the grass
float4 _SeasonGrass;    // what the grass color is multiplied with, w: how dry it is
float4 _SeasonHeat;     // the sky's color low down (linear), a: how hard the road shimmers
float4 _CoverAt;        // the map of roofs: x, z of its middle, 1 / its width, 1 when there is one
TEXTURE2D(_CoverMap); SAMPLER(sampler_CoverMap);

float SeasonHash(float2 p) { return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453); }
float SeasonPatches(float2 p)
{
    float2 i = floor(p), f = p - i; f = f * f * (3 - 2 * f);
    return lerp(lerp(SeasonHash(i), SeasonHash(i + float2(1, 0)), f.x), lerp(SeasonHash(i + float2(0, 1)), SeasonHash(i + 1), f.x), f.y);
}

// 1 where this land has seasons at all: not by the beach, not in the rooms far north of town, not abroad.
float SeasonLand(float z) { return saturate((z - _SeasonSnow.y) / max(_SeasonSnow.z, 1)) * step(z, 2350); }

// How much snow covers this spot, 0 to 1. up is how much it faces the sky, take how well snow lies on it.
float SnowOn(float3 ws, float up, float take)
{
    float deep = _SeasonSnow.x * SeasonLand(ws.z) * take;
    if (deep <= 0.001 || up < 0.2) return 0;
    float rough = SeasonPatches(ws.xz * 0.23) * 0.5 + SeasonPatches(ws.xz * 1.7) * 0.3 + SeasonPatches(ws.xz * 7.1) * 0.2;
    if (_CoverAt.w > 0.5)
    {
        // Under a roof or an awning it stays bare, with a ragged edge.
        float2 at = (ws.xz + (rough - 0.5) * 0.5 - _CoverAt.xy) * _CoverAt.z + 0.5;
        if (all(at > 0) && all(at < 1) && SAMPLE_TEXTURE2D_LOD(_CoverMap, sampler_CoverMap, at, 0).r > ws.y + 0.6) return 0;
    }
    return smoothstep(0, 0.32, deep * 1.35 - rough) * smoothstep(0.35, 0.8, up);
}
#endif

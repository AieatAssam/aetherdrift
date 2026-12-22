// Added by Editor/EndEarth.cs to the end of Editor/HomeEarthBake.shader, so that the Earth of the ending films is Chapter 4's own: its coasts, cloud and rock come from
// the functions above. What differs is only what is written down: not a finished picture but the bare surface, which each film then lights for itself.
// _Fwd is the middle of the map, _Right and _Up its axes, _Tan how many radians it reaches. _What 0: colour, and cloud (on rock: embers). 1: the way it faces, and land (on rock: open sky).
float _What;

void EndSkin(float3 d, out float4 colour, out float4 form)
{
    float3 a = normalize(cross(d, float3(0.31, 0.2, 0.93))), b = cross(d, a); const float e = 0.0011;
    float2 g = Ground(d, 9); float gx = Ground(normalize(d + a * e), 8).x, gy = Ground(normalize(d + b * e), 8).x, g0 = Ground(d, 8).x;
    float land = smoothstep(-0.02, 0.05, g.y); float3 n = normalize(d - (a * (gx - g0) + b * (gy - g0)) / e * lerp(0.0040, 0.0074, land)); float2 q = Plane(d); float away = length(q); float4 s = Old(d);
    float tone = Fbm(d * 7 + 9, 7), speck = Fbm(d * 120, 5); float3 soil = lerp(float3(0.150, 0.118, 0.086), float3(0.255, 0.205, 0.145), saturate(s.b * 0.8 + tone * 0.7 + 0.15)); soil *= 0.92 + 1.05 * tone + 0.45 * speck; soil = lerp(soil, float3(0.098, 0.088, 0.080), smoothstep(0.10, 0.60, g.x) * 0.55);
    float burnt = smoothstep(-0.06, 0.16, Fbm(d * 11 + 61, 8) + 0.06 - s.b * 0.12), dry = smoothstep(0.12, 0.28, Fbm(d * 17 + 71, 7) + 0.05 * tone) * smoothstep(0.22, 0.05, g.x); soil = lerp(soil, float3(0.062, 0.056, 0.050) * (1 + speck * 0.6), burnt * 0.78); soil = lerp(soil, float3(0.34, 0.315, 0.275), dry * 0.55);
    float wadi = exp(-abs(Fbm(d * 21 + 81, 7)) * 55) * smoothstep(0.9, 0.1, g.x); soil *= 1 - 0.40 * wadi;
    float shelf = smoothstep(-0.95, -0.05, g.y + tone * 0.5); float3 bed = lerp(float3(0.0085, 0.0165, 0.0260), float3(0.050, 0.056, 0.058), shelf * shelf * 0.80) * (1 + 0.5 * tone); bed += float3(0.09, 0.085, 0.075) * smoothstep(-0.13, -0.03, g.y); float3 col = lerp(bed, soil, land);
    float2 out2 = q / max(away, 1e-3); float ray = Fbm(float3(out2 * 7, away * 1.4 + Fbm(d * 9, 4) * 0.5), 6), ash = smoothstep(1.50, 0.90, away + ray * 1.25 + tone * 0.15) * 0.62; col = lerp(col, lerp(float3(0.030, 0.033, 0.037), float3(0.066, 0.061, 0.058), land) * (1 + ray * 0.9 + speck * 0.4), ash);
    float2 cuv = q / 2.20 * 0.5 + 0.5; float2 crack = any(abs(cuv - 0.5) > 0.499) ? float2(1, 0) : _Cracks.SampleLevel(sampler_Depths, cuv, 0).rg; float dist = max(0, crack.r * 0.04 + Fbm(d * 160, 4) * 0.0010), strong = crack.g, wide = 0.0006 + 0.0022 * strong, open = strong > 0.01 ? smoothstep(wide, wide * 0.35, dist) : 0; col *= 1 - 0.45 * exp(-dist / 0.005) * smoothstep(0, 0.4, strong); col *= 1 - 0.92 * open;
    float sea = (1 - land) * (1 - shelf) * (1 - ash); colour = float4(col, saturate(Cloud(d) * smoothstep(0.90, 1.12, away + tone * 0.2))); form = float4(n, 1 - sea);
}

void EndRock(float3 d, float r, out float4 colour, out float4 form)
{
    float3 o = d * r, a = normalize(cross(d, float3(0.31, 0.2, 0.93))), b = cross(d, a); float down = 1 - r; const float e = 0.0016;
    float3 px = normalize(d + a * e), mx = normalize(d - a * e), py = normalize(d + b * e), my = normalize(d - b * e); float3 M = normalize(cross(px * Deep(px) - mx * Deep(mx), py * Deep(py) - my * Deep(my))); if (dot(M, d) < 0) M = -M;
    float3 u = normalize(cross(M, float3(0.31, 0.2, 0.93))), v = cross(M, u); float r0 = Rock(o); const float f = 0.00032; float3 N = normalize(M - (u * (Rock(o + u * f) - r0) + v * (Rock(o + v * f) - r0)) / f * 0.0050);
    float steep = saturate(1.2 - dot(M, d) * 1.2), warp = Fbm(o * 11, 5) * 0.012 + Fbm(o * 60, 4) * 0.0025, bedAt = down + warp;
    float3 rock = lerp(float3(0.260, 0.222, 0.180), float3(0.150, 0.122, 0.100), smoothstep(0.006, 0.020, bedAt)); rock = lerp(rock, float3(0.066, 0.058, 0.056), smoothstep(0.020, 0.040, bedAt)); rock = lerp(rock, float3(0.050, 0.037, 0.033), smoothstep(0.07, 0.20, bedAt)); rock = lerp(rock, float3(0.034, 0.021, 0.018), smoothstep(0.24, 0.42, bedAt));
    float bands = Fbm(float3(bedAt * 120, 0.4, 0.7), 5); rock *= 1 + bands * 2.3 * steep; rock *= 0.62 + 0.85 * r0; rock = lerp(rock, float3(0.088, 0.080, 0.075) * (0.7 + 0.6 * r0), smoothstep(0.72, 0.96, dot(M, d)) * smoothstep(0.35, 0.05, down) * 0.55);
    float sky = 0; for (int j = 0; j < 14; j++) { float c, si; sincos(j * 0.4488 + 0.2, si, c); float3 w = a * c + b * si; float top = 0; for (float go = 0.004; go < 0.42; go *= 1.7) top = max(top, (Deep(normalize(o + w * go)) - r) / go); sky += 1 / sqrt(1 + top * top) / 14; }
    float seam = abs(Fbm(o * 15 + 0.03 * float3(Fbm(o * 60, 3), Fbm(o * 60 + 5, 3), 0), 5)), hot = smoothstep(0.060, 0.26, down) * smoothstep(-0.10, 0.28, Fbm(o * 5 + 31, 4)), line1 = exp(-seam * 90) + 0.35 * exp(-abs(Fbm(o * 40 + 8, 4)) * 60);
    colour = float4(rock, sqrt(saturate(hot * line1 * line1 / 1.8))); form = float4(N, sky);
}

float4 EndFrag(V i) : SV_Target
{
    float2 at = _Tile.xy + i.uv * _Tile.zw; float px = _Tile.z / 256.0; float4 sum = 0;
    for (int y = 0; y < 2; y++) for (int x = 0; x < 2; x++)
    {
        float2 q = ((at + (float2(x, y) - 0.5) * 0.5 * px) * 2 - 1) * _Tan; float m = max(length(q), 1e-6); float3 d = normalize(_Fwd * cos(m) + (_Right * q.x + _Up * q.y) / m * sin(m)); float r = Deep(d), skin = smoothstep(0.9975, 0.9988, r); float4 c0 = 0, f0 = 0, c1 = 0, f1 = 0;
        if (skin > 0) EndSkin(d, c0, f0); if (skin < 1) EndRock(d, r, c1, f1); float4 c = lerp(c1, c0, skin), f = lerp(f1, f0, skin); sum += (_What < 0.5 ? float4(min(c.rgb * 2, 1), c.a) : float4(f.xyz * 0.5 + 0.5, f.w)) * 0.25;
    }
    return sum;
}

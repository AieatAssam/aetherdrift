// A ringed gas giant's cloud tops as a lat-long map. Bands are stirred by the winds between them, over and over, so edges curl and storms roll.
#include <metal_stdlib>
using namespace metal;
struct P { uint2 origin, size; };
static float3 hash3(float3 p) { p = fract(p * float3(.1031, .1030, .0973)); p += dot(p, p.yxz + 33.33); return fract((p.xxy + p.yxx) * p.zyx); }
static float grad(float3 p) { float3 i = floor(p), f = p - i, u = f * f * f * (f * (f * 6 - 15) + 10); float r = 0;
    for (int k = 0; k < 8; k++) { float3 c = float3(k & 1, (k >> 1) & 1, (k >> 2) & 1), g = normalize(hash3(i + c) * 2 - 1 + 1e-4), w = mix(1 - u, u, c); r += w.x * w.y * w.z * dot(g, f - c); } return r; }
static float fbm(float3 p, int o) { float a = .5, v = 0; for (int i = 0; i < o; i++) { v += a * grad(p); p = p * 2.03 + 7.1; a *= .5; } return v; }
static float wind(float y) { return sin(y * 19 + sin(y * 7) * 1.4) * (1 - y * y) + .35 * sin(y * 41); }
static float turb(float y) { return .35 + .65 * pow(abs(cos(y * 19 + sin(y * 7) * 1.4)), 3.0); }
kernel void planet(device float4 *out [[buffer(0)]], constant P &V [[buffer(1)]], uint2 g [[thread_position_in_grid]], uint2 gs [[threads_per_grid]]) {
    float2 uv = (float2(V.origin + g) + .5) / float2(V.size); float lat = (.5 - uv.y) * M_PI_F, lon = uv.x * 2 * M_PI_F; float3 d = float3(cos(lat) * cos(lon), sin(lat), cos(lat) * sin(lon));
    // Walk the point backwards through the flow.
    float spots[5][4] = {{-.36, 1.1, .115, 1}, {.29, 3.9, .060, -1}, {-.52, 4.6, .048, 1}, {.47, .4, .040, -1}, {-.33, 1.62, .030, 1}}; float storm = 0;
    for (int i = 0; i < 26; i++) {
        float e = .02, s = 3.2; float3 q = float3(d.x * s, d.y * s * 2.4, d.z * s) + 3; float3 gr = float3(fbm(q + float3(e, 0, 0), 3) - fbm(q - float3(e, 0, 0), 3), (fbm(q + float3(0, e, 0), 3) - fbm(q - float3(0, e, 0), 3)) * 2.4, fbm(q + float3(0, 0, e), 3) - fbm(q - float3(0, 0, e), 3)) / (2 * e);
        float3 v = cross(d, gr) * .0085 * turb(d.y); float a = wind(d.y) * .0065; v += float3(-d.z, 0, d.x) * a;
        for (int k = 0; k < 5; k++) { float3 c = float3(cos(spots[k][0]) * cos(spots[k][1]), sin(spots[k][0]), cos(spots[k][0]) * sin(spots[k][1])); float3 r = d - c; r.y *= 1.9; float m = length(r) / spots[k][2], w = exp(-m * m * 1.3); v += cross(c, r) * spots[k][3] * w * .34; if (i == 25) storm = max(storm, w * (k == 0 ? 1.0 : .7)); }
        d = normalize(d - v);
    }
    float y = d.y + fbm(d * 2.5, 3) * .025; float b = .5 + .5 * sin(y * 19 + sin(y * 7) * 1.4 + 1.2), fineb = .5 + .5 * sin(y * 83 + 6 * fbm(float3(d.x, y * 5, d.z) * 1.5, 3)); float n = fbm(float3(d.x * 5, y * 46, d.z * 5), 6), m = fbm(d * 9, 6);
    float3 cream = float3(.74, .60, .42), rust = float3(.36, .17, .085), umber = float3(.15, .085, .06), teal = float3(.20, .34, .30);
    float t = saturate(b * .85 + n * 1.1 + (fineb - .5) * .22 + .05); float3 c = mix(rust, cream, smoothstep(.18, .85, t)); c = mix(c, umber, smoothstep(.42, .0, t) * .8);
    c = mix(c, teal, smoothstep(.55, .95, abs(d.y) + n * .3) * .75); c = mix(c, float3(.60, .24, .11), storm * .75); c *= 1 + m * .55 + n * .35;
    out[g.y * gs.x + g.x] = float4(saturate(c), saturate(t));
}

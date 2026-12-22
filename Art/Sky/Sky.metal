// The nebula of each chapter. Dense cloud is ray-marched as a surface lit by the star, with thin gas around it.
#include <metal_stdlib>
using namespace metal;

struct Look { float4 rim, body, deep, veilA, veilB, seed, shape, sun, mute[4]; };   // mute: a direction, and an angle in radians within which cloud is no brighter than the shade round it; w 0 is unused.   shape: cover, floor height, haze, pillar stretch
struct View { float4 x, y, z; float4 tile; uint4 size; };                  // tile: origin in pixels; size: w, h, samples, mode (0 view, 1 panorama)

static float3 hash3(float3 p) { p = fract(p * float3(.1031, .1030, .0973)); p += dot(p, p.yxz + 33.33); return fract((p.xxy + p.yxx) * p.zyx); }
static float hash1(float3 p) { p = fract(p * .1031); p += dot(p, p.zyx + 31.32); return fract((p.x + p.y) * p.z); }
static float grad(float3 p) {
    float3 i = floor(p), f = p - i, u = f * f * f * (f * (f * 6 - 15) + 10); float r = 0;
    for (int k = 0; k < 8; k++) { float3 c = float3(k & 1, (k >> 1) & 1, (k >> 2) & 1), g = normalize(hash3(i + c) * 2 - 1 + 1e-4), w = mix(1 - u, u, c); r += w.x * w.y * w.z * dot(g, f - c); }
    return r;
}
constant float3x3 M = float3x3(float3(0, -1.6, -1.2), float3(1.6, .72, -.96), float3(1.2, -.96, 1.28));
static float fbm(float3 p, int o) { float a = .5, v = 0; for (int i = 0; i < o; i++) { v += a * grad(p); p = M * p; a *= .52; } return v; }
static float ridge(float3 p, int o) { float a = .5, v = 0, w = 1; for (int i = 0; i < o; i++) { float n = 1 - abs(grad(p) * 1.9); n *= n * w; v += a * n; w = saturate(n * 1.6); p = M * p; a *= .52; } return v; }
static float billow(float3 p, int o) { float a = .5, v = 0; for (int i = 0; i < o; i++) { v += a * abs(grad(p)) * 2.2; p = M * p; a *= .5; } return v; }

// > 0 is inside dense cloud. Shapes are drawn out away from the star, which is what makes pillars.
static float field(float3 p, int fine, constant Look &L) {
    float3 v = p - L.sun.xyz * 5.2; float r = length(v); float3 n = v / max(r, 1e-3);
    float3 c = n * (5.2 * (1 - L.shape.w) + r * L.shape.w) + L.seed.xyz;
    float3 w = float3(grad(c * .8 + 3.1), grad(c * .8 + 17.7), grad(c * .8 + 41.3));
    float big = fbm(c * .50 + w * .55, 3);
    float h = -p.y + L.shape.y + big * 4.2;
    float wall = big * 3.4 + (min(abs(p.x), 7.0) - 4.6) * .30 - abs(p.y) * .22 + L.shape.x - smoothstep(0.0, -6.0, p.z) * .9;
    float f = max(h * .55, wall * .62) + (billow(c * 1.25 + w * .8, 2) - .34) * .62;
    if (fine > 0) { float3 g = mix(c, p + L.seed.xyz, .35); f += fbm(g * 3.8 + w * 2.3, fine) * .31 + (ridge(g * 2.4 + w * 1.4, max(fine - 2, 1)) - .45) * .10; }
    f -= smoothstep(2.6, 1.2, length(p)) * 3; f -= smoothstep(2.1, .9, r) * 2.5;
    return f;
}
static float light(float3 p, float3 l, float dist, float j, constant Look &L) {
    float thick = 0, t = .03; for (int i = 0; i < 12; i++) { float d = t * (1 + j * .3); if (d > dist) break; thick += saturate(field(p + l * d, 2, L) * 3) * t * .42; t *= 1.42; }
    return exp(-thick * 5.0);
}
// Home: no nebula, only the galaxy edge-on. Bright clouds of unresolved stars, cut by dust that branches off the middle line.
static float4 galaxy(float3 d, constant Look &L) {
    float3 pole = normalize(L.shape.xyz), aim = float3(-.20, .26, .94), core = normalize(aim - pole * dot(aim, pole)); float b = dot(d, pole), a = dot(d, core) * .5 + .5;
    float3 q = d * 2.6 + L.seed.xyz, w = float3(fbm(q + 5, 5), fbm(q + 25, 5), fbm(q + 45, 5));
    float width = mix(.10, .27, pow(a, 3.0)), h = (b + w.x * .10) / width; float glow = exp(-h * h * 1.1) * mix(.16, 1.0, pow(a, 2.2)) + exp(-dot(d - core, d - core) * 7.0) * .55;
    float clouds = .55 + fbm(d * 5.5 + w * 2.0 + L.seed.xyz, 7) * 1.5 + fbm(d * 21 + w * 3, 5) * .5;
    float lane = exp(-pow((b + w.y * .13 - .008) / (width * .40), 2.0));
    float web = ridge(d * 4.6 + w * 1.3 + 9, 8), wisps = ridge(d * 11 + w * 1.9 + 31, 7), puff = fbm(d * 14 + w * 2, 7);
    float dust = smoothstep(.46, .92, lane * .55 + web * .50 + wisps * .22 + puff * .8) * smoothstep(3.2, .4, abs(h));
    float light = glow * max(clouds, .05); float3 c = mix(L.veilB.rgb, L.veilA.rgb, saturate(pow(a, 2.0) * exp(-h * h * .7) * 1.3)) * light;
    c *= mix(float3(1), float3(.085, .040, .022), dust);
    float3 cell = floor(d * 1500), at = fract(d * 1500) - .5; float pick = hash1(cell + 11);   // a grain of stars too many to draw one by one
    c += mix(float3(.70, .80, 1), float3(1, .80, .55), hash1(cell + 47)) * exp(-dot(at, at) * 9) * pow(pick, 26.0) * (.10 + light * 5.5) * (1 - dust * .92);
    float n = fbm(d * 13 + 70, 4); c += float3(.55, .09, .11) * smoothstep(.30, .50, n) * exp(-h * h * 4) * .16 * (1 - dust);   // a few far pink clouds
    return float4(c * L.shape.w, 1 - dust * saturate(glow * 1.6) * .9);
}
constant float SHELL = -.17;   // cloud starts to show here and is solid by .30
static float4 march(float3 d, float j, constant Look &L) {
    float3 S = L.sun.xyz * 5.2, col = 0; float t = 1.3, T = 1;
    float3 q = d * 2.1 + L.seed.xyz, wq = float3(fbm(q + 5, 3), fbm(q + 25, 3), fbm(q + 45, 3));
    float veil = saturate(fbm(q * .8 + wq * 1.6, 5) * 1.7 + .30), thr = pow(saturate(ridge(q * 1.5 + wq * 2.2, 7)), 3.0), toward = pow(saturate(dot(d, L.sun.xyz) * .5 + .5), 3.0);
    float3 back = mix(L.veilB.rgb, L.veilA.rgb, saturate(wq.x * 2 + .5)) * veil * veil * (.12 + thr * 1.1) * (.30 + toward * .9) * L.shape.z;
    for (int layer = 0; layer < 5 && T > .015; layer++) {
        float pt = t; bool hit = false; float3 hz = 0;
        for (int i = 0; i < 240 && t < 13; i++) {
            float3 p = d * t; float f = field(p, 0, L); if (f > -.5) f = field(p, 4, L);
            if (f > SHELL) { hit = true; break; }
            float g = f - SHELL; float3 v = p - S; float step = clamp(-g * .36, .010, .22);
            hz += (exp(g * 6.5) * .33 + .16 * exp(f * 1.6) * saturate(grad(p * 1.3 + L.seed.xyz) * 2 + .5)) * step * smoothstep(1.5, 4.5, t) / (.5 + dot(v, v) * .16) * mix(L.veilB.rgb, L.veilA.rgb, saturate(grad(p * .45 + L.seed.xyz) * 1.6 + .5));
            pt = t; t += step * (i == 0 && layer == 0 ? j : 1);
        }
        col += T * hz * L.shape.z;
        if (!hit) break;
        float a = pt, b = t; for (int k = 0; k < 6; k++) { float m = (a + b) * .5; if (field(d * m, 7, L) > SHELL) b = m; else a = m; }
        float3 P = d * a; float e = .0024 * a; float2 h = float2(e, -e);
        float3 N = -normalize(h.xyy * field(P + h.xyy, 7, L) + h.yyx * field(P + h.yyx, 7, L) + h.yxy * field(P + h.yxy, 7, L) + h.xxx * field(P + h.xxx, 7, L));
        float3 l = S - P; float dist = length(l); l /= dist; float lit = light(P + N * .03, l, dist, j, L), nl = dot(N, l), nv = saturate(-dot(N, d));
        for (int m = 0; m < 4; m++) if (L.mute[m].w > 0) lit = mix(min(lit, .04), lit, smoothstep(L.mute[m].w * .4, L.mute[m].w, acos(clamp(dot(d, L.mute[m].xyz), -1.0, 1.0))));      // a stray tip that caught the star
        float fall = 1 / (.35 + dist * dist * .13), crease = .22 + .78 * saturate(.45 + field(P + N * .22, 3, L) * -2.2), up = saturate(N.y * .5 + .5);
        float stain = saturate(fbm(P * 1.1 + L.seed.xyz + 90, 4) * 1.9 + .55); lit *= mix(.35, 1.0, stain); crease *= mix(.6, 1.0, stain);
        const int K = 44; float dt = .66 / K, inside = 0, lam = saturate(nl * .78 + .22), rimv = pow(1 - nv, 2.5) * saturate(nl + .6) * 2.6, far = saturate((a - 3.2) / 9); far *= far * .8;
        float3 fog = back * .9 + L.veilB.rgb * .022; float tt = a; int out = 0;
        for (int k = 0; k < K && T > .015; k++) {
            tt = a + (k + j) * dt; float f = field(d * tt, 6, L);
            if (f < SHELL - .03 && k > 3) { if (++out > 2) break; continue; } 
            float dens = smoothstep(SHELL, .30, f); inside += dens * dt; float al = 1 - exp(-dens * dens * dt * 30);
            float sun = lit * exp(-inside * 6.5 * (1.2 - lam)) * fall, skin = exp(-max(f, 0.0) * 13);
            float3 c = L.rim.rgb * sun * skin * (lam * lam * .55 + rimv) + L.body.rgb * sun * lam * lam * 1.5 + L.veilA.rgb * sun * skin * (.04 + .20 * lam)
                     + (L.deep.rgb + L.body.rgb * .018) * crease * (.25 + .75 * up);
            col += T * al * mix(c, fog, far); T *= 1 - al;
        }
        t = tt + .04;
    }
    return float4(col + back * T, T * (1 - saturate(veil * .25)));
}
kernel void sky(device float4 *out [[buffer(0)]], constant Look &L [[buffer(1)]], constant View &V [[buffer(2)]], uint2 g [[thread_position_in_grid]], uint2 gs [[threads_per_grid]]) {
    float2 px = V.tile.xy + float2(g); float2 size = float2(V.size.xy); float4 c = 0; uint n = V.size.z;
    for (uint k = 0; k < n; k++) {
        float2 o = n == 1 ? float2(.5) : float2(fract(k * .7548776662 + .25), fract(k * .5698402910 + .25)); float2 uv = (px + o) / size; float3 d;
        if (V.size.w == 0) { float2 p = float2(uv.x * 2 - 1, 1 - uv.y * 2); d = normalize(V.z.xyz + V.x.xyz * p.x + V.y.xyz * p.y); }
        else { float lat = uv.y * M_PI_F, lon = (.5 - uv.x) * 2 * M_PI_F; d = float3(cos(lon) * sin(lat), cos(lat), sin(lon) * sin(lat)); }  // row 0 is up; matches Skybox/Panoramic
        c += L.seed.w > .5 ? galaxy(d, L) : march(d, hash1(float3(px, 3 + k)), L);
    }
    out[g.y * gs.x + g.x] = c / n;
}

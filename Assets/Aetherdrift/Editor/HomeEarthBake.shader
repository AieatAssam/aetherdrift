// Editor only. Draws the Earth of Chapter 4, six years dead, in full: see Editor/HomeEarth.cs. Slow on purpose; it runs once and is kept as a picture.
Shader "Hidden/Aetherdrift/HomeEarthBake"
{
    SubShader
    {
        Pass
        {
            Cull Off ZWrite Off ZTest Always
            HLSLPROGRAM
            #pragma target 5.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            Texture2D _Surface, _Clouds, _Depths, _Cracks; SamplerState sampler_Surface, sampler_Depths; float4 _Surface_TexelSize;
            float4 _Tile; float3 _Eye, _Fwd, _Right, _Up, _Sun, _SunColor; float _Tan, _Top;
            static const float3 W = float3(0.78213, 0.61566, 0.09603), E = float3(-0.12187, 0.0, 0.99255), N0 = float3(-0.61107, 0.78801, -0.07503);
            #define REACH 1.45
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            V vert(appdata_img v) { V o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord; return o; }

            float H(int3 p) { uint3 q = uint3(p) * uint3(1597334673u, 3812015801u, 2798796415u); uint n = (q.x ^ q.y ^ q.z) * 1597334673u; n = (n ^ (n >> 15)) * 2246822519u; return float((n ^ (n >> 13)) & 0xffffffu) / 16777215.0; }
            float Val(float3 p) { int3 i = int3(floor(p)); float3 f = frac(p); f = f * f * f * (f * (f * 6 - 15) + 10); return lerp(lerp(lerp(H(i), H(i + int3(1, 0, 0)), f.x), lerp(H(i + int3(0, 1, 0)), H(i + int3(1, 1, 0)), f.x), f.y), lerp(lerp(H(i + int3(0, 0, 1)), H(i + int3(1, 0, 1)), f.x), lerp(H(i + int3(0, 1, 1)), H(i + int3(1, 1, 1)), f.x), f.y), f.z) - 0.5; }
            static const float3x3 Turn = float3x3(0.00, 0.80, 0.60, -0.80, 0.36, -0.48, -0.60, -0.48, 0.64);
            float Fbm(float3 p, int n) { float s = 0, a = 0.75; for (int i = 0; i < n; i++) { s += Val(p) * a; p = mul(Turn, p) * 2.03 + 7.3; a *= 0.5; } return s; }          // about -.6 to .6
            float Ridge(float3 p, int n) { float s = 0, a = 0.5, k = 1; for (int i = 0; i < n; i++) { float v = 1 - abs(Val(p)) * 3.2; v = saturate(v); v *= v; s += v * a * k; k = saturate(v * 1.6); p = mul(Turn, p) * 2.07 + 3.1; a *= 0.5; } return s; }

            float2 Plane(float3 d) { float c = clamp(dot(d, W), -1, 1); float3 t = d - W * c; float m = length(t); return m < 1e-6 ? 0 : float2(dot(t, E), dot(t, N0)) / m * acos(c); }
            float Deep(float3 d) { float2 uv = Plane(d) / REACH * 0.5 + 0.5; return any(abs(uv - 0.5) > 0.499) ? 1 : _Depths.SampleLevel(sampler_Depths, uv, 0).r; }
            float2 Map(float3 d) { return float2(frac(atan2(d.z, d.x) * 0.15915494 + 0.5), asin(clamp(d.y, -1, 1)) * 0.31830989 + 0.5); }
            float4 Old(float3 d) { return _Surface.SampleLevel(sampler_Surface, Map(d), 0); }

            // Height of what is left of the ground, in no particular unit, with the shore in y: above 0 is land.
            float2 Ground(float3 d, int n)
            {
                float3 q = normalize(d + 0.010 * float3(Fbm(d * 9, 4), Fbm(d * 9 + 20, 4), Fbm(d * 9 + 40, 4))); float4 s = Old(q);
                float shore = (s.r - 0.5) * 5.0 + Fbm(d * 26, n) * 0.95, land = smoothstep(-0.05, 0.10, shore);
                float range = saturate(s.g * 1.5) * Ridge(d * 30, n) * 0.55 + Ridge(d * 34 + 5, n) * 0.42 * smoothstep(-0.20, 0.30, Fbm(d * 5 + 2, 4)) + Ridge(d * 95 + 9, max(2, n - 3)) * 0.16 + Fbm(d * 26 + 4, n) * 0.14;
                float floor0 = -0.055 + 0.05 * Ridge(d * 17, 5);
                return float2(lerp(floor0, 0.05 + range, land), shore);
            }
            // Torn weather: what the old cloud map holds, pulled into rags and streaks. 0 to 1.
            float Cloud(float3 d)
            {
                float3 w = 0.030 * float3(Fbm(d * 6 + 3, 5), Fbm(d * 6 + 23, 5), Fbm(d * 6 + 43, 5)); float2 uv = Map(normalize(d + w)); float c = _Clouds.SampleLevel(sampler_Surface, uv, 0).r;
                float fine = Fbm(d * float3(34, 60, 34), 6), bank = smoothstep(-0.10, 0.34, Fbm(d * float3(3.2, 6.5, 3.2) + 11, 6));
                return saturate((c * 1.15 + bank * 0.53 + fine * 0.64 - 0.33) * 1.55);
            }

            float3 Skin(float3 d, float3 view, float3 L)
            {
                float nl = dot(d, L); float3 a = normalize(cross(d, float3(0.31, 0.2, 0.93))), b = cross(d, a); const float e = 0.0011;
                float2 g = Ground(d, 9); float gx = Ground(normalize(d + a * e), 8).x, gy = Ground(normalize(d + b * e), 8).x, g0 = Ground(d, 8).x;
                float land = smoothstep(-0.02, 0.05, g.y); float3 n = normalize(d - (a * (gx - g0) + b * (gy - g0)) / e * lerp(0.0040, 0.0074, land));
                float2 q = Plane(d); float away = length(q); float4 s = Old(d);

                float tone = Fbm(d * 7 + 9, 7), speck = Fbm(d * 120, 5); float3 soil = lerp(float3(0.150, 0.118, 0.086), float3(0.255, 0.205, 0.145), saturate(s.b * 0.8 + tone * 0.7 + 0.15)); soil *= 0.92 + 1.05 * tone + 0.45 * speck; soil = lerp(soil, float3(0.098, 0.088, 0.080), smoothstep(0.10, 0.60, g.x) * 0.55);
                float burnt = smoothstep(-0.06, 0.16, Fbm(d * 11 + 61, 8) + 0.06 - s.b * 0.12), dry = smoothstep(0.12, 0.28, Fbm(d * 17 + 71, 7) + 0.05 * tone) * smoothstep(0.22, 0.05, g.x); soil = lerp(soil, float3(0.062, 0.056, 0.050) * (1 + speck * 0.6), burnt * 0.78); soil = lerp(soil, float3(0.34, 0.315, 0.275), dry * 0.55);
                float wadi = exp(-abs(Fbm(d * 21 + 81, 7)) * 55) * smoothstep(0.9, 0.1, g.x); soil *= 1 - 0.40 * wadi;
                // The sea drew back from its shelf and left it pale; past that it is black water.
                float shelf = smoothstep(-0.95, -0.05, g.y + tone * 0.5); float3 bed = lerp(float3(0.0085, 0.0165, 0.0260), float3(0.050, 0.056, 0.058), shelf * shelf * 0.80) * (1 + 0.5 * tone); bed += float3(0.09, 0.085, 0.075) * smoothstep(-0.13, -0.03, g.y);
                float3 col = lerp(bed, soil, land);
                // Ash, blown out of the wound.
                float2 away2 = q / max(away, 1e-3); float ray = Fbm(float3(away2 * 7, away * 1.4 + Fbm(d * 9, 4) * 0.5), 6); float ash = smoothstep(1.50, 0.90, away + ray * 1.25 + tone * 0.15) * 0.62; col = lerp(col, lerp(float3(0.030, 0.033, 0.037), float3(0.066, 0.061, 0.058), land) * (1 + ray * 0.9 + speck * 0.4), ash);

                float2 cuv = q / 2.20 * 0.5 + 0.5; float2 crack = any(abs(cuv - 0.5) > 0.499) ? float2(1, 0) : _Cracks.SampleLevel(sampler_Depths, cuv, 0).rg; float dist = max(0, crack.r * 0.04 + Fbm(d * 160, 4) * 0.0010), strong = crack.g, wide = 0.0006 + 0.0022 * strong; float open = strong > 0.01 ? smoothstep(wide, wide * 0.35, dist) : 0; col *= 1 - 0.45 * exp(-dist / 0.005) * smoothstep(0, 0.4, strong);

                float dusk = smoothstep(-0.05, 0.20, nl); float3 sun = _SunColor * lerp(float3(1.0, 0.45, 0.20), 1.0, smoothstep(-0.02, 0.26, nl)) * dusk;
                float3 T = normalize(L - d * nl); float slant = 0.0042 / max(nl + 0.05, 0.12), over = 0; for (int k = 0; k < 5; k++) over += Cloud(normalize(d + T * slant * (0.7 + 0.2 * k) + a * (k - 2) * 0.0006)) * 0.2;
                float cover = Cloud(d), lit = saturate(dot(n, L)) * (1 - 0.80 * over);
                float3 o = col * sun * lit;
                float3 h = normalize(L + view), wn = normalize(d + 0.010 * float3(Fbm(d * 200, 3), Fbm(d * 200 + 9, 3), Fbm(d * 200 + 19, 3))); float sea = (1 - land) * (1 - shelf) * (1 - ash); o += sea * sun * (pow(saturate(dot(wn, h)), 38) * 0.085 + pow(saturate(dot(wn, h)), 9) * 0.014) * (1 - over);
                o *= 1 - 0.92 * open; o += float3(1.0, 0.20, 0.035) * strong * smoothstep(1.35, 0.95, away) * (open * smoothstep(0.0, 0.35, Fbm(d * 30, 4)) * 0.55 + exp(-dist / 0.004) * 0.012);
                // Cloud with a lit and a shaded side.
                float toward = Cloud(normalize(d + T * 0.0040)), shape = saturate(0.62 + (cover - toward) * 1.5); float dirty = saturate(smoothstep(1.7, 0.9, away) + 0.25); float3 white = lerp(float3(0.43, 0.445, 0.465), float3(0.200, 0.180, 0.163), dirty);
                float thick = cover * smoothstep(0.90, 1.12, away + tone * 0.2); o = lerp(o, white * sun * shape * saturate(nl * 1.05 + 0.08), smoothstep(0.03, 0.75, thick) * 0.93);
                return o + float3(0.0010, 0.0015, 0.0024) * (0.5 + cover);
            }

            float Rock(float3 p) { return Ridge(p * 88, 7) * 0.65 + Fbm(p * 210, 6) * 0.55; }
            float3 Torn(float3 o, float3 D, float3 L)
            {
                float r = length(o), down = 1 - r; float3 d = o / r, a = normalize(cross(d, float3(0.31, 0.2, 0.93))), b = cross(d, a); const float e = 0.0016;
                float3 px = normalize(d + a * e), mx = normalize(d - a * e), py = normalize(d + b * e), my = normalize(d - b * e); float3 M = normalize(cross(px * Deep(px) - mx * Deep(mx), py * Deep(py) - my * Deep(my))); if (dot(M, d) < 0) M = -M;
                float3 u = normalize(cross(M, float3(0.31, 0.2, 0.93))), v = cross(M, u); float r0 = Rock(o); const float f = 0.00032; float3 N = normalize(M - (u * (Rock(o + u * f) - r0) + v * (Rock(o + v * f) - r0)) / f * 0.0050);
                float steep = saturate(1.2 - dot(M, d) * 1.2), warp = Fbm(o * 11, 5) * 0.012 + Fbm(o * 60, 4) * 0.0025, bedAt = down + warp;
                // Thin pale crust, a dark band under it, then the mantle: near black, a little red.
                float3 rock = lerp(float3(0.260, 0.222, 0.180), float3(0.150, 0.122, 0.100), smoothstep(0.006, 0.020, bedAt)); rock = lerp(rock, float3(0.066, 0.058, 0.056), smoothstep(0.020, 0.040, bedAt)); rock = lerp(rock, float3(0.050, 0.037, 0.033), smoothstep(0.07, 0.20, bedAt)); rock = lerp(rock, float3(0.034, 0.021, 0.018), smoothstep(0.24, 0.42, bedAt));
                float bands = Fbm(float3(bedAt * 120, 0.4, 0.7), 5); rock *= 1 + bands * 2.3 * steep; rock *= 0.62 + 0.85 * r0; rock = lerp(rock, float3(0.088, 0.080, 0.075) * (0.7 + 0.6 * r0), smoothstep(0.72, 0.96, dot(M, d)) * smoothstep(0.35, 0.05, down) * 0.55);

                float nl = dot(N, L), lit = 0; if (nl > 0) { lit = 1; float3 from = o + M * 0.0022; for (int k = 0; k < 110; k++) { float t = (k + 0.5) / 110.0; t = 0.0015 + 1.15 * t * t; float3 p = from + L * t; float pr = length(p); if (pr > 1.0) break; lit = min(lit, saturate(1 - (Deep(p / pr) - pr) / (0.0012 + t * 0.022))); if (lit <= 0) break; } }
                float sky = 0; for (int j = 0; j < 14; j++) { float c, si; sincos(j * 0.4488 + 0.2, si, c); float3 w = a * c + b * si; float top = 0; for (float go = 0.004; go < 0.42; go *= 1.7) top = max(top, (Deep(normalize(o + w * go)) - r) / go); sky += 1 / sqrt(1 + top * top) / 14; }
                float3 dayS = _SunColor * lerp(float3(1.0, 0.52, 0.28), 1.0, smoothstep(0.0, 0.3, dot(d, L)));
                float3 c = rock * (dayS * saturate(nl) * lit + _SunColor * float3(0.046, 0.050, 0.060) * sky * sky + 0.004 * sky);
                // Dull embers, in the cracks of the deep rock only.
                float seam = abs(Fbm(o * 15 + 0.03 * float3(Fbm(o * 60, 3), Fbm(o * 60 + 5, 3), 0), 5)), hot = smoothstep(0.060, 0.26, down) * smoothstep(-0.10, 0.28, Fbm(o * 5 + 31, 4)); float line1 = exp(-seam * 90) + 0.35 * exp(-abs(Fbm(o * 40 + 8, 4)) * 60);
                c += hot * (float3(0.62, 0.095, 0.014) * line1 * line1 + float3(0.85, 0.24, 0.04) * pow(saturate(line1), 6) * 0.55 + float3(0.030, 0.0045, 0.001) * exp(-seam * 12));
                return c;
            }

            float3 Look(float2 at)
            {
                float2 k = (at * 2 - 1) * _Tan; float3 D = normalize(_Fwd + _Right * k.x + _Up * k.y), L = normalize(_Sun); float b = dot(_Eye, D), m2 = dot(_Eye, _Eye) - b * b;
                if (m2 > 0.99985) { D = normalize(-(_Eye) + normalize(_Eye - D * b) * 0.99992); D = normalize((normalize(_Eye - normalize(_Fwd + _Right * k.x + _Up * k.y) * b)) * 0.99990 - _Eye); b = dot(_Eye, D); m2 = min(0.99985, dot(_Eye, _Eye) - b * b); }        // off the edge: the edge again
                float half0 = sqrt(1 - m2), t = -b - half0; float3 o = _Eye + D * t; float h = Deep(normalize(o)); float3 col; float haze = 0;
                if (h > 0.9992) col = Skin(normalize(o), -D, L);
                else
                {
                    float t0 = t, step0 = 0.0016, was = t; bool hit = false; for (int i = 0; i < 1300; i++) { t += step0; o = _Eye + D * t; float r = length(o); if (r > 1.0001 && i > 2) { break; } if (r < Deep(o / r)) { hit = true; break; } was = t; }
                    if (hit) { float hi = t, lo = was; for (int j = 0; j < 12; j++) { t = (hi + lo) * 0.5; o = _Eye + D * t; float r = length(o); if (r < Deep(o / r)) hi = t; else lo = t; } o = _Eye + D * hi; }
                    float3 d = normalize(o); float r1 = length(o); float3 skin = r1 > 0.9965 ? Skin(d, -D, L) : 0; col = r1 > 0.9988 ? skin : Torn(o, D, L); col = lerp(col, skin, smoothstep(0.9975, 0.9988, r1));
                    haze = 1 - exp(-(t - t0) * 0.42); float3 mid = normalize(_Eye + D * (t0 + t) * 0.5); col = lerp(col, _SunColor * float3(0.016, 0.015, 0.0155) * smoothstep(-0.1, 0.5, dot(mid, L)), haze);
                }
                return col;
            }
            float4 frag(V i) : SV_Target
            {
                float2 at = _Tile.xy + i.uv * _Tile.zw; float px = _Tile.z / 256.0; float3 c = 0;
                for (int y = 0; y < 2; y++) for (int x = 0; x < 2; x++) c += min(Look(at + (float2(x, y) - 0.5) * 0.5 * px), 2.0) * 0.25;
                return float4(c / _Top, 1);
            }
            ENDHLSL
        }
    }
}

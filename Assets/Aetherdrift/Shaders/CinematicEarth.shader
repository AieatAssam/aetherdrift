// Earth, whole and broken. One smooth globe; the rupture is drawn from a map of distance and arrival time, so it has no mesh in it.
// Where crust has lifted the globe is cut open, and the loose sections and the pits below them are drawn by the same shader.
Shader "Aetherdrift/Cinematic/Earth"
{
    Properties
    {
        _Surface ("Surface", 2D) = "black" {}
        _Lights ("Lights", 2D) = "black" {}
        _Clouds ("Clouds", 2D) = "black" {}
        _Grid ("Grid", 2D) = "black" {}
        _Rock ("Rock", 2D) = "grey" {}
        _NearSurface ("Near surface", 2D) = "black" {}
        _NearLights ("Near lights", 2D) = "black" {}
        _NearClouds ("Near clouds", 2D) = "black" {}
        _RiftLine ("Rift line", 2D) = "black" {}
        _RiftHole ("Rift hole", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" "RenderType" = "Opaque" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #include "CinematicCommon.hlsl"
            TEXTURE2D(_Surface); SAMPLER(sampler_Surface); TEXTURE2D(_Lights); SAMPLER(sampler_Lights); TEXTURE2D(_Clouds); SAMPLER(sampler_Clouds);
            TEXTURE2D(_Grid); SAMPLER(sampler_Grid); TEXTURE2D(_Rock); SAMPLER(sampler_Rock);
            TEXTURE2D(_NearSurface); TEXTURE2D(_NearLights); TEXTURE2D(_NearClouds); TEXTURE2D(_RiftLine); TEXTURE2D(_RiftHole); SAMPLER(sampler_RiftLine);

            // one: kind (0 globe, 1 ground of a loose section, 2 its rock, 3 the pit), section, depth, along.   two: arrival, across
            struct A { float4 rest : POSITION; float3 n : NORMAL; float4 one : TEXCOORD0; float4 two : TEXCOORD1; };
            struct V { float4 pos : SV_POSITION; float3 rest : TEXCOORD0; float3 world : TEXCOORD1; float3 n : TEXCOORD2; float4 one : TEXCOORD3; float3 up : TEXCOORD4; float2 two : TEXCOORD5; };

            V vert(A v)
            {
                V o; float3 p = v.rest.xyz, n = v.n, up = normalize(p); float kind = round(v.one.x);
                if (kind > 0.5 && kind < 2.5) { float3x3 m = (float3x3)_CineSection[(int)round(v.one.y)]; p = mul(_CineSection[(int)round(v.one.y)], float4(p, 1)).xyz; n = mul(m, n); up = mul(m, up); }
                o.world = TransformObjectToWorld(p); o.pos = TransformWorldToHClip(o.world); if (kind > 0.5 && _CineBreak.y <= 0.0) o.pos = float4(2, 2, 2, 1);
                o.rest = v.rest.xyz; o.n = TransformObjectToWorldDir(n); o.up = TransformObjectToWorldDir(up); o.one = v.one; o.two = v.two.xy; return o;
            }

            // The near window, Europe and the Mediterranean, at eight times the detail of the whole-Earth maps.
            float2 NearUV(float2 uv) { return float2((frac(uv.x) * 360.0 - 180.0 + 14.0) / 64.0, (uv.y * 180.0 - 90.0 - 28.0) / 32.0); }
            float NearIn(float2 q) { float2 e = min(q, 1.0 - q); return smoothstep(0.0, 0.035, e.x) * smoothstep(0.0, 0.07, e.y); }
            // Weather crosses from one map to the other along a wandering, wide border, so no edge shows in the cloud.
            float CloudIn(float2 q) { q += float2(0.045 * sin(q.y * 19.0) + 0.022 * sin(q.y * 47.0 + q.x * 13.0), 0.060 * sin(q.x * 17.0) + 0.025 * sin(q.x * 53.0 + q.y * 11.0)) ; float2 e = min(q, 1.0 - q); return smoothstep(0.075, 0.26, e.x) * smoothstep(0.09, 0.26, e.y); }
            #define NEAR_GRAD float2(5.625, 5.625)

            float CloudAt(float3 d, float lod, float seen)      // seen: how many texels of the whole-Earth map one pixel covers, as a level
            {
                lod = max(lod, seen);
                float2 uv = float2(frac(atan2(d.z, d.x) * 0.15915494 + 0.5), asin(clamp(d.y, -1.0, 1.0)) * 0.31830989 + 0.5);
                float a = SAMPLE_TEXTURE2D_LOD(_Clouds, sampler_Clouds, uv + float2(_CineCity.w, 0), lod).r; float2 q = NearUV(uv); float k = CloudIn(q);
                [branch] if (k > 0.0) a = lerp(a, SAMPLE_TEXTURE2D_LOD(_NearClouds, sampler_Clouds, q + float2(_CineCity.w * 5.625, 0), max(lod, seen) + 3.4).r, k); return a;
            }

            struct Tear { float side, dist, age, split, splitAge; float2 q; };
            Tear Rift(float3 d)
            {
                Tear t; t.q = CineRiftPlane(d); float2 uv = t.q / CINE_RIFT_REACH * 0.5 + 0.5; float4 r = SAMPLE_TEXTURE2D_LOD(_RiftLine, sampler_RiftLine, uv, 0);
                float in01 = step(max(abs(t.q.x), abs(t.q.y)), CINE_RIFT_REACH * 0.995); r = in01 > 0.0 ? r : float4(1.0, 6.0, 1.0, 9.0);
                t.side = r.x;
                // The map holds a signed distance, and past the ends of the line its sign jumps: blended, that reads as a line of zeros. A distance can not fall faster than one, so the corners say how small it may be.
                float2 size; _RiftLine.GetDimensions(size.x, size.y); float4 corner = abs(GATHER_RED_TEXTURE2D(_RiftLine, sampler_RiftLine, uv)); float least = max(max(corner.x, corner.y), max(corner.z, corner.w)) - 2.9 * CINE_RIFT_REACH / size.x;
                t.dist = max(abs(r.x), in01 > 0.0 ? least : 0.0); t.age = _CineBreak.x - r.y; t.split = r.z; t.splitAge = _CineBreak.x - r.w; return t;
            }

            float3 Ground(float3 d, float3 N, float3 P)
            {
                float3 V = normalize(_WorldSpaceCameraPos - P), L = _CineSun.xyz;
                float2 uv, dx, dy; CineMap(d, uv, dx, dy); float2 nq = NearUV(uv), nx = dx * NEAR_GRAD, ny = dy * NEAR_GRAD; float near = NearIn(nq);
                float4 s = SAMPLE_TEXTURE2D_GRAD(_Surface, sampler_Surface, uv, dx, dy);
                float4 fine = CineTri(TEXTURE2D_ARGS(_Rock, sampler_Rock), d * 5.0, d), grain = CineTri(TEXTURE2D_ARGS(_Rock, sampler_Rock), d * 31.0, d);
                float shore = (s.r - 0.5) * 8.0 + (fine.r - 0.5) * 0.30 + (grain.r - 0.5) * 0.10, high = s.g; float2 slope = 0.0; float3 east = normalize(cross(d, float3(0, 1, 0)) + 1e-5), north = cross(east, d);
                [branch] if (near > 0.0)
                {
                    float4 g = SAMPLE_TEXTURE2D_GRAD(_NearSurface, sampler_Surface, nq, nx, ny); shore = lerp(shore, (g.r - 0.5) * 1.2, near); high = lerp(high, g.a, near); slope = (g.gb - 0.5) / 0.09 * near;
                }
                float edge = max(fwidth(shore), 0.012); float land = smoothstep(-edge * 0.5, edge * 0.5, shore);
                float nl = dot(N, L), day = smoothstep(-0.10, 0.20, nl);
                float3 Nr = normalize(N - TransformObjectToWorldDir(east * slope.x + north * slope.y, false) / _CineEarth.w * 0.10 * land);
                float green = saturate(1.0 - s.b * 1.55);
                float3 soil = lerp(float3(0.030, 0.062, 0.020), float3(0.105, 0.115, 0.045), saturate(s.b * 1.8));
                soil = lerp(soil, float3(0.46, 0.31, 0.165), smoothstep(0.42, 0.85, s.b + (fine.r - 0.5) * 0.2));
                soil = lerp(soil, float3(0.20, 0.165, 0.13), smoothstep(0.35, 0.8, high) * 0.7) * lerp(0.65 + 0.7 * fine.g, 0.80 + 0.16 * fine.g + 0.16 * grain.r + 0.12 * grain.g, smoothstep(0.35, 0.75, s.b));      // sand is even; only its dunes show
                float3 sea = lerp(float3(0.006, 0.020, 0.048), float3(0.012, 0.075, 0.095), smoothstep(-0.30, 0.0, shore));
                float3 albedo = lerp(sea, soil, land); float ice = lerp(smoothstep(0.50, 0.90, s.a + (fine.r - 0.5) * 0.45 + (grain.r - 0.5) * 0.35), smoothstep(0.86, 1.02, high + (grain.r - 0.5) * 0.35), near); albedo = lerp(albedo, 0.72, ice);

                // Weeks of ash, falling: the colour goes out of land and sea.
                float pall = smoothstep(20.0, 42.0, _CineBreak.x), streak = CineTri(TEXTURE2D_ARGS(_Rock, sampler_Rock), d * float3(0.55, 1.3, 0.55) + (fine.gbr - 0.5) * 0.05, d).r; albedo = lerp(albedo, float3(0.052, 0.044, 0.039) * (0.45 + 1.1 * fine.g), pall * (0.40 + 0.34 * smoothstep(0.25, 0.65, streak)));

                // The rupture, read once.
                Tear r; r.side = 1; r.dist = 1; r.age = -1; r.split = 1; r.splitAge = -1; r.q = 0; float3 dc = d; float under = 0.0, spill = 0.0, hot = 0.0, core = 0.0, ash = 0.0, part = 0.0, front = 0.0, scar = 0.0; float3 melt = 0.0;
                [branch] if (_CineBreak.x > 0.0)
                {
                    float3 bend = (fine.rgb - 0.5) * 0.011 + (grain.rgb - 0.5) * 0.0035; r = Rift(d); Tear w = Rift(normalize(d + bend));
                    float dm = w.dist, ds = w.split; float along = SAMPLE_TEXTURE2D_LOD(_Rock, sampler_Rock, r.q * 1.7 + 0.2, 0).r, beat = SAMPLE_TEXTURE2D_LOD(_Rock, sampler_Rock, r.q * 6.1, 0).r;
                    float cool = 1.0 / (1.0 + pow(max(0.0, r.age) / 8.5, 2.0));
                    // Light first, seen only through cloud; then the ground itself.
                    float reach = smoothstep(0.0, 3.0, r.age), reachS = smoothstep(0.0, 3.0, r.splitAge) * 0.5; float uneven = 0.22 + 1.5 * smoothstep(0.35, 0.75, along);
                    under = (exp(-r.dist / 0.010) * 0.9 + exp(-r.dist / 0.032) * 0.22) * reach * uneven + (exp(-r.split / 0.008) * 0.8 + exp(-r.split / 0.024) * 0.20) * reachS * uneven;
                    spill = exp(-r.dist / 0.085) * reach * (0.45 + 0.55 * along) + exp(-r.split / 0.055) * reachS * 0.7 * (0.45 + 0.55 * along);
                    float pinch = SAMPLE_TEXTURE2D_LOD(_Rock, sampler_Rock, r.q * 3.3 + 0.61, 0).r, gape = pow(saturate(along * 0.75 + beat * 0.45), 2.6) * smoothstep(0.36, 0.62, pinch); float wide = (0.00045 + 0.0060 * gape) * smoothstep(0.4, 5.5, r.age), wideS = (0.0004 + 0.0036 * gape) * smoothstep(0.6, 5.0, r.splitAge);
                    float px = max(fwidth(r.dist), 1e-5); float c1 = smoothstep(wide + px * 0.7, max(0.0, wide * 0.45 - px * 0.7), dm) * saturate(wide / px * 1.4), c2 = smoothstep(wideS + px * 0.7, max(0.0, wideS * 0.4 - px * 0.7), ds) * saturate(wideS / px * 1.4);
                    core = max(c1, c2 * 0.85); hot = max(smoothstep(0.0016, 0.0050, wide) * smoothstep(wide * 0.95, wide * 0.25, dm), 0.75 * smoothstep(0.0016, 0.0040, wideS) * smoothstep(wideS * 0.95, wideS * 0.25, ds)); melt = CineHeat(saturate(0.13 + grain.g * 0.17 + hot * (0.36 + 0.66 * grain.g) * (0.6 + 0.4 * cool))) * lerp(0.35, 1.0, cool); melt += float3(3.2, 3.0, 1.9) * smoothstep(0.34, 0.80, hot * (0.55 + 0.75 * grain.g)) * cool;      // white-gold, and only down the middle of the widest parts
                   
                    scar = smoothstep(wide * 3.2 + 0.0035, wide * 0.8, dm) * reach;
                    // Ash creeps outward from the line, under the cloud.
                    float far = (0.004 + 0.021 * pow(max(0.0, r.age - 1.0), 0.95)) * (0.45 + 1.1 * fine.r) + 0.012 * max(0.0, r.age - 2.0) * grain.r; ash = smoothstep(far, far * 0.25, r.dist) * smoothstep(1.0, 4.5, r.age);
                    float farS = 0.010 * max(0.0, r.splitAge - 1.0) * (0.4 + fine.r); ash = max(ash, smoothstep(farS, farS * 0.3, r.split) * 0.8 * step(0.001, farS));
                    // The cloud parts from the line, and one thin front runs out ahead of it on both sides.
                    part = smoothstep(0.7, 5.0, r.age); float e = 0.004; float2 gq = float2(Rift(normalize(d + CineRiftE * e)).dist - r.dist, Rift(normalize(d + CineRiftN * e)).dist - r.dist); gq /= max(length(gq), 1e-5);
                    float push = part * 0.020 * exp(-r.dist / 0.030); float x = r.dist - 0.034 * max(0.0, r.age - 1.6); float fw = 0.0030 + 0.0011 * r.age; front = exp(-x * x / (fw * fw)) * (0.35 + 0.65 * smoothstep(0.35, 0.65, fine.g)) * smoothstep(1.6, 3.0, r.age) * smoothstep(13.0, 6.0, r.age); push += 0.006 * exp(-pow((x + 0.006) / 0.010, 2.0)) * smoothstep(1.6, 3.0, r.age) * smoothstep(13.0, 6.0, r.age);
                    dc = normalize(d - (CineRiftE * gq.x + CineRiftN * gq.y) * push);
                }

                float2 cu, cx, cy; CineMap(dc, cu, cx, cy); float2 drift = float2(_CineCity.w, 0);
                float cloud = SAMPLE_TEXTURE2D_GRAD(_Clouds, sampler_Clouds, cu + drift, cx, cy).r; float2 cq = NearUV(cu); float cn = CloudIn(cq);
                [branch] if (cn > 0.0) cloud = lerp(cloud, SAMPLE_TEXTURE2D_GRAD(_NearClouds, sampler_Clouds, cq + drift * 5.625, cx * NEAR_GRAD, cy * NEAR_GRAD).r, cn);
                float crisp = smoothstep(0.03, 0.4, cloud); cloud = saturate(cloud * 1.10 + ((fine.r - 0.5) * 0.30 * (1.0 - cn) + (grain.g - 0.5) * 0.20) * crisp);
                cloud *= 1.0 - part * smoothstep(0.013, 0.003, r.dist) * 0.96; cloud = saturate(cloud + front * 0.42 * (0.18 + cloud)); cloud *= 1.0 - 0.72 * ash * smoothstep(4.0, 11.0, r.age);

                cloud = saturate(lerp(cloud, 0.16 + 0.45 * cloud + 0.50 * smoothstep(0.22, 0.78, streak * 0.75 + fine.r * 0.25), pall));

                float seen = log2(max(max(length(cx) * 4096.0, length(cy) * 2048.0), 1e-4));
                // Shadows: the lower the sun, the longer they lie.
                float3 Lt = L - N * nl; float lt = max(length(Lt), 1e-4); float3 Ld = normalize(mul((float3x3)_CineEarthInv, Lt / lt)); float lean = 0.0011 / max(nl + 0.03, 0.055), sh = 0.0; 
                [branch] if (day > 0.0) { sh = 0.5 * CloudAt(normalize(dc + Ld * lean * 0.35), -2.0, seen) + 0.5 * CloudAt(normalize(dc + Ld * lean), -1.4, seen); }
                float ahead = CloudAt(normalize(dc + Ld * 0.0016), -3.4, seen);

                // Sunlight reddens where it crosses the most air.
                float3 sun = _CineSunColor.rgb * lerp(float3(1.0, 0.34, 0.11), 1.0, smoothstep(-0.03, 0.22, nl)) * day;
                albedo = lerp(albedo, float3(0.050, 0.044, 0.040) * (0.55 + 0.9 * fine.g), saturate(ash * 0.92 + scar)); land = lerp(land, 1.0, saturate(ash + scar));
                float3 col = albedo * sun * saturate(dot(Nr, L) * 1.15 + 0.08) * (1.0 - 0.72 * sh * (1.0 - cloud));
                float3 H = normalize(L + V); float nh = saturate(dot(N, H)); float rough = 0.25 + fine.r * 0.12; float a2 = rough * rough; a2 *= a2; float dn = nh * nh * (a2 - 1.0) + 1.0; float fres = 0.02 + 0.98 * pow(1.0 - saturate(dot(V, H)), 5.0);
                float glint = a2 / (3.14159 * dn * dn) * fres * saturate(nl) * 0.75 * (0.55 + 0.9 * grain.r); col += (1.0 - land) * (1.0 - cloud) * (1.0 - ice) * (1.0 - 0.6 * sh) * sun * glint / (1.0 + glint * 16.0) * (1.0 - pall);      // it rolls off, so the brightest water has no flat top
                float dark = smoothstep(0.05, -0.16, nl);
                float3 moon = float3(0.35, 0.55, 1.0) * _CineCity.z * (0.45 + 0.55 * saturate(dot(N, _CineFill.xyz) + 0.3));
                col += moon * dark * lerp(0.005, 0.060 + 0.050 * fine.g + 0.08 * ice, land) * (1.0 - 0.5 * ash);

                // Cities.
                float4 g = SAMPLE_TEXTURE2D_LOD(_Grid, sampler_Grid, uv, 0);
                float left = g.r - _CineCity.x;                                   // time until this district goes
                float on = smoothstep(0.0, 0.004, left);
                on *= 1.0 - 0.45 * step(left, 0.018) * step(0.5, frac(_CineTime * 6.0 + g.b * 9.0));     // it sags first, it never flares
                float lamp = 0.0, texel = max(length(dx) * 8192.0, length(dy) * 4096.0);
                [branch] if (dark * on > 0.0)
                {
                    float raw = SAMPLE_TEXTURE2D_GRAD(_Lights, sampler_Lights, uv, dx * 0.72, dy * 0.72).r; lamp = raw * raw;
                    [branch] if (near > 0.0) { float fineLamp = SAMPLE_TEXTURE2D_GRAD(_NearLights, sampler_Lights, nq, nx * 0.72, ny * 0.72).r; lamp = lerp(lamp, fineLamp * fineLamp, near); }
                }
                float4 tone = SAMPLE_TEXTURE2D_LOD(_Grid, sampler_Grid, uv + (grain.rg - 0.5) * 0.004, 0); float tint = saturate(tone.a + (grain.b - 0.4) * 0.22);
                float3 lampColor = tint < 0.45 ? lerp(float3(1.0, 0.42, 0.10), float3(1.0, 0.66, 0.32), tint / 0.45) : lerp(float3(1.0, 0.66, 0.32), float3(0.72, 0.86, 1.0), saturate((tint - 0.45) / 0.45));
                lampColor = lerp(lampColor, float3(1.0, 0.90, 0.74), smoothstep(0.10, 0.45, lamp) * 0.75);
                lamp *= 0.38 + 1.0 * smoothstep(0.30, 0.75, grain.r);      // no two towns burn alike
                float veil = 1.0 - 0.90 * smoothstep(0.08, 0.75, cloud);
                float halo = SAMPLE_TEXTURE2D_GRAD(_Grid, sampler_Grid, uv, dx, dy).g; halo *= halo; float haloOn = smoothstep(-0.01, 0.03, left);
                float limb = saturate(dot(N, V) * 1.9); limb = lerp(0.14, 1.0, limb * sqrt(limb));      // through more and more air
                col += dark * _CineCity.y * limb * (lampColor * lamp * 21.0 * veil * on + float3(1.0, 0.52, 0.20) * halo * haloOn * (0.010 + 0.10 * cloud));

                // The open line, seen between the clouds and dimmed by its own ash.
                col *= 1.0 - 0.8 * saturate(scar * part); col += (melt * core * (1.0 - 0.62 * ash * (0.35 + fine.g)) + float3(1.0, 0.13, 0.016) * under * under * 0.35 * (1.0 - ash * 0.8)) * _CineBreak.z;
                // Its light on what lies round it: a red sheen on the sea, a breath of it on the land.
                col += float3(1.0, 0.17, 0.028) * spill * _CineBreak.z * (1.0 - ash * 0.7) * lerp(0.060 * (0.35 + 1.1 * grain.g * fine.r), 0.10 * dot(albedo, 0.33) + 0.004, land) * dark;

                // Clouds over everything: shaped by the sun from the side, by the Moon at night, and lit from beneath by whatever is under them.
                float shape = saturate(0.66 + (cloud - ahead) * 1.3 + (grain.g - 0.5) * 0.25);
                float3 cc = sun * 0.78 * shape * saturate(nl * 1.05 + 0.13) + moon * dark * 0.30 * (0.35 + 0.95 * shape) + (float3(1.0, 0.24, 0.045) * under * (0.35 + 0.65 * smoothstep(0.95, 0.35, cloud)) * 1.35 + float3(1.0, 0.17, 0.028) * spill * 0.20 * (0.25 + 0.75 * shape)) * _CineBreak.z * (1.0 - ash * 0.6);
                cc *= lerp(1.0, float3(0.185, 0.155, 0.135), pall);
                col = lerp(col, cc, saturate(cloud * 1.08));

                // The Lantern lights whatever lies beneath it.
                float3 toL = _CineLantern.xyz - P; float ld = dot(toL, toL);
                col += (albedo + cloud * 0.42 * (0.25 + 0.6 * shape * (0.4 + fine.g + 0.6 * grain.g))) * float3(0.80, 0.90, 1.10) * _CineLantern.w * _CineAmbient.w * saturate(dot(N, toL) / sqrt(ld)) * 14.0 / (ld + 20.0);
                return col;
            }

            float4 frag(V i) : SV_Target
            {
                float3 d = normalize(i.rest), up = normalize(i.up), N = normalize(i.n), col; float kind = i.one.x;
                if (kind < 0.5 && _CineBreak.y > 0.0) { float2 uv = CineRiftPlane(d) / CINE_RIFT_REACH * 0.5 + 0.5; if (max(abs(uv.x - 0.5), abs(uv.y - 0.5)) < 0.495) clip(SAMPLE_TEXTURE2D_LOD(_RiftHole, sampler_RiftLine, uv, 0).r); }
                if (kind < 1.5)
                {
                    col = Ground(d, up, i.world);
                    // A piece torn loose is bare, dust-grey rock with its cracks still warm, never a black shape against the stars.
                    float loose = smoothstep(0.5, 1.0, kind) * smoothstep(20.0, 42.0, _CineBreak.x);
                    [branch] if (loose > 0.0)
                    {
                        float4 a = CineTri(TEXTURE2D_ARGS(_Rock, sampler_Rock), i.rest * 5.0, d), b = CineTri(TEXTURE2D_ARGS(_Rock, sampler_Rock), i.rest * 19.0, d); float3 n = normalize(N + (a.rgb - 0.5) * 0.9 + (b.rgb - 0.5) * 0.7);
                        col += loose * (float3(0.052, 0.045, 0.040) * (0.35 + 0.9 * a.g) * (0.55 + 0.7 * b.r) * (0.45 + 0.55 * saturate(dot(n, normalize(float3(-0.75, 0.25, -0.60))))) + CineHeat(saturate(exp(-a.b * 24.0) * (0.3 + b.g) * 0.8)) * _CineBreak.z * 0.10);
                    }
                }
                else
                {
                    float z = i.one.z, age = _CineBreak.x - i.two.x; float3 q = (i.world - _CineEarth.xyz) / _CineEarth.w;
                    float4 r1 = CineTri(TEXTURE2D_ARGS(_Rock, sampler_Rock), i.rest * 4.0, d), r2 = CineTri(TEXTURE2D_ARGS(_Rock, sampler_Rock), i.rest * 17.0, d);
                    // Layers: pale sediment, dark basalt, then darker still.
                    float layer = z * 4.6 + r1.r * 2.8 + (r2.r - 0.5) * 0.9; float band = SAMPLE_TEXTURE2D(_Rock, sampler_Rock, float2(0.37, layer * 0.13)).a;
                    float3 rock = lerp(float3(0.150, 0.118, 0.092), float3(0.040, 0.035, 0.034), smoothstep(0.02, 0.42, z)) * (0.45 + 0.75 * band) * (0.6 + 0.8 * r2.g);
                    float3 n = normalize(N + ((r2.rgb - 0.5) * 0.9 + (r1.rgb - 0.5) * 0.7));
                    float lit = CineSunlit(q * (kind > 2.5 ? 1.0 : 1.004), 0.012) * (kind > 2.5 ? smoothstep(-0.02, 0.10, dot(up, _CineSun.xyz) + 0.10 * (1.0 - z)) : 1.0);
                    float3 warm = lerp(float3(1.0, 0.42, 0.16), 1.0, smoothstep(1.0, 1.10, length(q - _CineSun.xyz * dot(q, _CineSun.xyz))));
                    col = rock * _CineSunColor.rgb * warm * saturate(dot(n, _CineSun.xyz)) * lit * (kind > 2.5 ? 1.35 : 0.50);
                    float cool = 1.0 / (1.0 + pow(max(0.0, age) / 9.0, 2.0)); float threads = exp(-r1.b * 26.0) * (0.35 + r2.g) + exp(-r2.b * 16.0) * 0.18;
                    col += CineHeat(saturate(threads * smoothstep(0.45, 1.0, z) * 0.85)) * _CineBreak.z * lerp(0.10, 0.75, cool) * (kind > 2.5 ? 1.0 : 0.28);
                    col += rock * float3(3.2, 0.80, 0.14) * _CineBreak.z * cool * z * (kind > 2.5 ? 0.5 : 0.35) + rock * _CineAmbient.rgb;
                }
                return float4(min(col, 24.0), 1);
            }
            ENDHLSL
        }
    }
}

// What is left of the Earth: a globe with a great piece gone. Everything it needs is on the material, so any scene can show it.
// The mesh is one height per direction. Two maps round the wound repeat it more finely: _Depths the height, for shadows; _Form the normal, and in alpha how much sky a place sees.
Shader "Aetherdrift/Cinematic/Ruin"
{
    Properties
    {
        _Surface ("Surface", 2D) = "black" {} _Clouds ("Clouds", 2D) = "black" {} _Rock ("Rock", 2D) = "grey" {} _Depths ("Depths", 2D) = "white" {} _Form ("Form", 2D) = "white" {} _Cracks ("Cracks", 2D) = "white" {}
        _Sun ("Towards the Sun", Vector) = (1, 0, 0, 0) [HDR] _SunColor ("Sunlight", Color) = (3, 2.8, 2.6, 1) _Heat ("Embers", Float) = 1 _Age ("Age", Range(0, 1)) = 0 _Fill ("Starlight", Float) = 0.004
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
            #include "CinematicRuin.hlsl"
            TEXTURE2D(_Surface); SAMPLER(sampler_Surface); TEXTURE2D(_Clouds); SAMPLER(sampler_Clouds); TEXTURE2D(_Rock); SAMPLER(sampler_Rock); TEXTURE2D(_Depths); SAMPLER(sampler_Depths); TEXTURE2D(_Form); TEXTURE2D(_Cracks); SAMPLER(sampler_Cracks);
            CBUFFER_START(UnityPerMaterial) float4 _Sun, _SunColor; float _Heat, _Age, _Fill; CBUFFER_END
            struct A { float3 p : POSITION; float3 n : NORMAL; };
            struct V { float4 pos : SV_POSITION; float3 o : TEXCOORD0; float3 n : TEXCOORD1; float3 eye : TEXCOORD2; };
            V vert(A v) { V o; o.o = v.p; o.n = v.n; o.pos = TransformObjectToHClip(v.p); o.eye = TransformWorldToObject(_WorldSpaceCameraPos); return o; }

            float Height(float3 d) { float2 uv = RuinPlane(d) / RUIN_REACH * 0.5 + 0.5; return any(abs(uv - 0.5) > 0.499) ? 1.0 : SAMPLE_TEXTURE2D_LOD(_Depths, sampler_Depths, uv, 0).r; }
            #define ROCK(p, n) CineTri(TEXTURE2D_ARGS(_Rock, sampler_Rock), p, n)
            // A crack as a line that keeps its light when it is thinner than a pixel.
            float Line(float x, float wide) { float px = max(fwidth(x), 1e-5); return smoothstep(wide + px, max(0.0, wide * 0.3 - px * 0.6), x) * saturate(wide / px * 1.4); }

            float4 frag(V i) : SV_Target
            {
                float r = length(i.o), down = 1.0 - r; float3 d = i.o / r, V = normalize(i.eye - i.o), L = normalize(TransformWorldToObjectDir(_Sun.xyz)); float torn = smoothstep(0.0012, 0.0042, down);
                float2 q = RuinPlane(d); float away = length(q); float3 col = 0.0;
                float nl0 = dot(d, L), day0 = smoothstep(-0.08, 0.16, nl0); float3 warm = _SunColor.rgb * lerp(float3(1.0, 0.42, 0.17), 1.0, smoothstep(-0.02, 0.24, nl0));

                [branch] if (torn < 1.0)
                {
                    // The skin that is left: dry seas, their coasts standing over them as low cliffs, ash in fans away from the hole, rags of cloud.
                    float3 Lt = L - d * nl0; Lt /= max(length(Lt), 1e-4);
                    float4 fine = ROCK(d * 6.0, d), grain = ROCK(d * 23.0, d), micro = ROCK(d * 88.0, d); float4 fineS = ROCK((d + Lt * 0.0050) * 6.0, d), grainS = ROCK((d + Lt * 0.0014) * 23.0, d);
                    // The shores have moved: the old map is pushed about by some degrees, so no coast runs straight.
                    float3 push = 0.045 * sin(d.yzx * 5.0 + 1.3) + 0.028 * sin(d.zxy * 11.0 + 4.1) + 0.013 * sin(d.yzx * 24.0 + 0.7), old = normalize(d + push);
                    float2 uv, dx, dy; CineMap(old, uv, dx, dy); float4 s = SAMPLE_TEXTURE2D_GRAD(_Surface, sampler_Surface, uv, dx, dy); float2 lu, lx, ly; CineMap(normalize(d + push + Lt * 0.006), lu, lx, ly); float4 sS = SAMPLE_TEXTURE2D_GRAD(_Surface, sampler_Surface, lu, lx, ly);
                    // Degrees from the old shore, bent and frayed: headlands, bays, silted deltas.
                    float bend = (fine.r - 0.5) * 3.0 + (grain.r - 0.5) * 0.75 + (micro.r - 0.5) * 0.22, shore = (s.r - 0.5) * 8.0 + bend, land = smoothstep(-0.30, 0.20, shore), deep = smoothstep(-0.4, -4.4, shore + (fine.g - 0.5) * 2.0);
                    // One long straight coast (south-west Africa) lies buried under a drift of ash, or it draws a line down the globe.
                    float drift = smoothstep(0.62, 0.16, length((d - float3(0.90, -0.38, 0.19)) * float3(1.0, 0.8, 1.25)) + (fine.r - 0.5) * 0.55 + (grain.g - 0.5) * 0.18); land = lerp(land, 0.52, drift * 0.88); deep = lerp(deep, 0.30 + 0.5 * (fine.b - 0.3), drift * 0.88);
                    float3 soil = lerp(float3(0.150, 0.132, 0.112), float3(0.215, 0.185, 0.152), smoothstep(0.35, 0.85, s.b)) * (0.55 + 0.55 * fine.g + 0.40 * grain.g);
                    float3 bed = lerp(float3(0.250, 0.232, 0.208), float3(0.066, 0.070, 0.076), deep) * (0.55 + 0.50 * fine.g + 0.45 * grain.r); bed += float3(0.16, 0.155, 0.145) * smoothstep(0.62, 0.86, fine.r * 0.55 + micro.r * 0.2 + grain.b * 0.35) * (1.0 - deep * 0.6);        // salt
                    float pool = smoothstep(0.80, 1.0, deep) * smoothstep(0.46, 0.22, fine.r + (grain.r - 0.5) * 0.45 + (micro.r - 0.5) * 0.15) * lerp(1.0, 0.35, _Age); bed = lerp(bed, float3(0.026, 0.042, 0.058), pool * 0.85);      // what water there still is
                    float3 albedo = lerp(bed, soil, land); float ice = smoothstep(0.55, 0.95, s.a * 0.8 + (fine.r - 0.5) * 0.9 + (grain.r - 0.5) * 0.4) * 0.75; albedo = lerp(albedo, float3(0.36, 0.37, 0.39) * (0.6 + 0.6 * grain.g), ice);
                    float streak = ROCK(d * float3(0.8, 2.2, 0.8) + (fine.gbr - 0.5) * 0.08, d).r, near = smoothstep(2.0, 0.75, away);
                    float2 out2 = q / max(away, 1e-3); float rays = SAMPLE_TEXTURE2D(_Rock, sampler_Rock, out2 * 0.62 + q * 0.10 + (fine.rg - 0.5) * 0.05).r * 0.6 + SAMPLE_TEXTURE2D(_Rock, sampler_Rock, out2 * 1.9 + q * 0.30 + (grain.rg - 0.5) * 0.02).g * 0.4, blown = smoothstep(1.9, 0.75, away + (0.5 - rays) * 2.2);
                    float ash = saturate(0.10 + near * 0.35 + blown * 0.60 + (streak - 0.5) * 1.6 + (micro.r - 0.5) * 0.35); ash *= 1.0 - 0.45 * smoothstep(0.55, 0.85, fine.g); albedo = lerp(albedo, float3(0.170, 0.163, 0.158) * (0.45 + 0.75 * rays + 0.35 * grain.g), ash * 0.62);

                    // Relief, lit from the side the Sun is on: old ranges, the step at the shore, broken ground.
                    float range = s.g * land * 1.1 + smoothstep(-0.55, 0.25, shore) * 0.10 * (1.0 - drift), rangeS = sS.g * land * 1.1 + smoothstep(-0.55, 0.25, (sS.r - 0.5) * 8.0 + bend) * 0.10 * (1.0 - drift);
                    float rise = (range - rangeS) * 2.0 + (fine.g - fineS.g) * 0.50 + (grain.r + grain.g * 0.5 - grainS.r - grainS.g * 0.5) * 0.27; rise *= 1.0 - 0.45 * ash;

                    // Cracks run out from the hole; near the rim the ground is broken small.
                    float2 cuv = q / RUIN_CRACK_REACH * 0.5 + 0.5; float2 crack = any(abs(cuv - 0.5) > 0.499) ? float2(1, 0) : SAMPLE_TEXTURE2D(_Cracks, sampler_Cracks, cuv).rg;
                    float dist = crack.r * RUIN_CRACK_FAR + (micro.r - 0.5) * 0.0012, strong = crack.g; float line1 = Line(max(dist, 0.0), strong * (0.0005 + 0.0019 * strong) * (0.4 + 1.2 * fine.g)) * step(0.002, strong);
                    float2 bent = q + (grain.rg - 0.5) * 0.020; float field = smoothstep(0.42, 0.0, away - 0.98 + (fine.r - 0.5) * 0.9) + smoothstep(0.02, 0.0, dist) * strong; float web = Line(SAMPLE_TEXTURE2D(_Rock, sampler_Rock, bent * 1.9).b, 0.050) * 0.8 + Line(SAMPLE_TEXTURE2D(_Rock, sampler_Rock, bent * 5.3 + 0.4).b, 0.055) * 0.55; web = saturate(web * field) * (1.0 - 0.5 * ash);
                    float scorch = exp(-max(dist, 0.0) / (0.002 + 0.006 * strong)) * smoothstep(0.0, 0.3, strong);

                    // Cloud: only torn remnants of the old weather, and thin high dust.
                    float cloud = SAMPLE_TEXTURE2D_GRAD(_Clouds, sampler_Clouds, uv, dx, dy).r; float2 su, sx, sy; float lean = 0.0016 / max(nl0 + 0.03, 0.07); CineMap(normalize(d + push + Lt * lean), su, sx, sy); float sh = SAMPLE_TEXTURE2D_GRAD(_Clouds, sampler_Clouds, su, sx, sy).r;
                    float rag = smoothstep(0.22, 0.52, streak + (fine.r - 0.5) * 0.7) * smoothstep(0.75, 1.35, away + (fine.r - 0.5) * 0.5) * lerp(1.0, 0.72, _Age); cloud = 0.95 * saturate(cloud * 1.25 + (grain.r - 0.5) * 0.5 * smoothstep(0.05, 0.5, cloud) - 0.10) * rag; sh *= rag;
                    float dust = smoothstep(0.42, 0.80, rays * 0.45 + streak * 0.40 + grain.r * 0.18) * lerp(0.40, 0.22, _Age);

                    albedo = lerp(albedo, float3(0.032, 0.029, 0.027), saturate(scorch * 0.75 + web * 0.75));
                    float3 sun = warm * day0, skin = albedo * sun * saturate(nl0 * 1.1 + 0.05 + rise * smoothstep(-0.05, 0.12, nl0)) * (1.0 - 0.70 * sh * (1.0 - cloud));
                    skin += pool * (1.0 - land) * (1.0 - cloud) * (1.0 - ash) * sun * pow(saturate(dot(d, normalize(L + V))), 90.0) * 0.10;
                    skin = lerp(skin, float3(0.235, 0.215, 0.198) * (0.70 + 0.6 * grain.r) * sun * saturate(nl0 * 1.05 + 0.08), dust);
                    float shape = saturate(0.74 + (cloud - sh) * 1.1 + (grain.g - 0.5) * 0.26); skin = lerp(skin, sun * shape * saturate(nl0 * 1.05 + 0.10) * lerp(float3(0.41, 0.42, 0.44), float3(0.31, 0.315, 0.33), _Age), cloud * 0.94);
                    skin += _Fill * float3(0.6, 0.8, 1.1) * (0.3 + cloud);
                    // The last of the air, blue where the Sun is on it.
                    float nv = saturate(dot(d, V)), haze = pow(1.0 - nv, 3.0); skin = lerp(skin, warm * float3(0.150, 0.250, 0.46) * smoothstep(-0.15, 0.35, nl0), haze * 0.78 * lerp(1.0, 0.6, _Age) * smoothstep(0.85, 1.4, away));
                    skin *= 1.0 - 0.90 * line1; float beat = SAMPLE_TEXTURE2D(_Rock, sampler_Rock, q * 1.3).r;
                    skin += (CineHeat(saturate(0.16 + 0.42 * beat + 0.15 * strong)) * line1 * smoothstep(0.42, 0.75, beat) * 0.40 + float3(1.0, 0.22, 0.04) * (exp(-max(dist, 0.0) / 0.006) * 0.5 + exp(-max(dist, 0.0) / 0.016) * 0.15) * strong * (0.02 + 0.12 * beat) * (1.0 - 0.8 * day0)) * _Heat * strong;
                    col = skin;
                }
                [branch] if (torn > 0.0)
                {
                    // Inside: pale crust, then darker, denser rock. Sampled three ways by where it is, weighted by which way the wall faces, so nothing is drawn out down a cliff.
                    float3 M = normalize(i.n); float2 fuv = q / RUIN_REACH * 0.5 + 0.5; float4 form = SAMPLE_TEXTURE2D(_Form, sampler_Cracks, fuv); float3 N = normalize(form.xyz * 2.0 - 1.0); float open = form.a;
                    float4 big = ROCK(i.o * 5.0, M), mid = ROCK(i.o * 21.0, M), small = ROCK(i.o * 84.0, M);
                    float nlN = dot(N, L); float3 Lt = L - N * nlN; Lt /= max(length(Lt), 1e-4); float4 midS = ROCK((i.o + Lt * 0.0016) * 21.0, M), smallS = ROCK((i.o + Lt * 0.0005) * 84.0, M);
                    float rise = (mid.r * 0.6 + mid.g * 0.8 - midS.r * 0.6 - midS.g * 0.8) * 2.4 + (small.r * 0.5 + small.g * 0.6 - smallS.r * 0.5 - smallS.g * 0.6) * 1.5;
                    // Beds: only faint, and only where the wall is steep enough to cut them.
                    float steep = saturate(1.0 - dot(N, d) * 1.05), seam = SAMPLE_TEXTURE2D(_Rock, sampler_Rock, float2((down + (big.r - 0.5) * 0.012 + (mid.r - 0.5) * 0.004) * 9.0, 0.37)).r;
                    float strata = down + (big.r - 0.5) * 0.022 + (mid.r - 0.5) * 0.008; float3 rock = lerp(float3(0.225, 0.208, 0.190), float3(0.110, 0.094, 0.085), smoothstep(0.012, 0.045, strata)); rock = lerp(rock, float3(0.058, 0.051, 0.050), smoothstep(0.060, 0.22, strata));
                    rock *= (0.40 + 0.55 * big.g + 0.55 * mid.g) * (0.72 + 0.56 * small.r) * lerp(1.0, 0.62 + 0.76 * seam, steep * 0.8); rock = lerp(rock, float3(0.120, 0.112, 0.106) * (0.6 + 0.7 * mid.r), smoothstep(0.62, 0.97, dot(N, d) + (mid.r - 0.5) * 0.5) * 0.42);      // dust lies where it can
                    float nl = nlN + rise * smoothstep(-0.1, 0.15, nlN) * smoothstep(0.03, 0.35, dot(N, V)), lit = 0.0;
                    [branch] if (nl > 0.0)
                    {
                        lit = 1.0; float3 from = i.o + N * 0.004; for (int k = 0; k < 32; k++) { float t = (k + 0.7) / 32.0; t = 0.005 + 1.10 * t * t; float3 p = from + L * t; float pr = length(p); if (pr > 1.0) break; float over = Height(p / pr) - pr; lit = min(lit, saturate(1.0 - over / (0.009 + t * 0.075))); }
                    }
                    float3 heart = RuinWound * 0.44, toH = heart - i.o; float dh = length(toH);
                    float ember = smoothstep(0.20, 0.50, down + (big.r - 0.5) * 0.16); float line2 = Line(abs(big.r + (mid.r - 0.5) * 0.12 - 0.5), 0.016), vein = saturate(line2 * smoothstep(0.30, 0.65, big.g) + 0.6 * Line(mid.b, 0.10) * smoothstep(0.5, 0.8, big.g));
                    float3 inside = rock * (_SunColor.rgb * saturate(nl) * lit + _SunColor.rgb * 0.030 * open * open * smoothstep(-0.3, 0.3, dot(RuinWound, L)) + _Fill * 2.0 * open);
                    inside += rock * float3(1.0, 0.30, 0.075) * _Heat * 2.2 * saturate(dot(N, toH / dh) * 0.6 + 0.4) / (1.0 + 18.0 * dh * dh);          // the walls take a little of that glow
                    inside += CineHeat(saturate(0.12 + ember * (0.20 + 0.36 * vein))) * ember * (0.06 + 0.94 * vein) * 2.6 * _Heat;
                    // Dust hangs in the hole. The longer the look through it, the less is left of the far wall.
                    float3 D = -V; float b = dot(i.eye, D), disc = max(0.0, b * b - dot(i.eye, i.eye) + 1.0), t0 = max(0.0, -b - sqrt(disc)), t1 = dot(i.o - i.eye, D), thick = 0.0; float3 glow = 0.0; const int STEPS = 6;
                    float through = max(0.0, t1 - t0) / STEPS, left = 1.0;
                    [branch] if (through > 0.0006) for (int j = 0; j < STEPS; j++)
                    {
                        float3 p = i.eye + D * (t0 + (j + 0.5) * through); float pr = length(p); float3 pd = p / pr; float puff = SAMPLE_TEXTURE2D_LOD(_Rock, sampler_Rock, RuinPlane(pd) * 0.55 + pr * 0.7, 2).r;
                        float dens = lerp(0.58, 0.55, _Age) * (0.35 + 1.3 * puff) * lerp(1.0, 0.75, smoothstep(0.75, 1.0, pr)), sunIn = 1.0; float3 sp = p + L * 0.10; float sr = length(sp); if (sr < 1.0) sunIn *= saturate(1.0 - (Height(sp / sr) - sr) / 0.05); sp = p + L * 0.30; sr = length(sp); if (sr < 1.0) sunIn *= saturate(1.0 - (Height(sp / sr) - sr) / 0.10);
                        float3 th = p - heart; float take = 1.0 - exp(-dens * through); glow += left * take * (_SunColor.rgb * float3(0.092, 0.094, 0.100) * (0.10 + 0.90 * sunIn) * smoothstep(-0.12, 0.35, dot(RuinWound, L)) + float3(1.0, 0.27, 0.06) * _Heat * 0.34 / (1.0 + 26.0 * dot(th, th))); left *= 1.0 - take;
                    }
                    inside = inside * left + glow;
                    col = lerp(col, inside, torn);
                }
                return float4(col, 1);
            }
            ENDHLSL
        }
    }
}

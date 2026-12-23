// The Earth of the ending films: Chapter 4's world, worked out bare of light (Editor/EndEarth.cs) and lit here by the film's own Sun, by the same rules as Chapter 4's picture.
// The mesh is one height per direction. _Colour: albedo at double strength, and cloud; in the hole, embers. _Form: the way it faces, and 1 for land, 0 for open sea; in the hole, how much sky it sees.
Shader "Aetherdrift/Cinematic/EndEarth"
{
    Properties
    {
        _Colour ("Colour", 2D) = "black" {} _Form ("Form", 2D) = "white" {} _Rock ("Rock", 2D) = "grey" {} _Depths ("Depths", 2D) = "white" {} _Cracks ("Cracks", 2D) = "white" {}
        _Mid ("Middle of the map", Vector) = (0, 0, 1, 0) _MidE ("Its x", Vector) = (1, 0, 0, 0) _MidN ("Its y", Vector) = (0, 1, 0, 0) _Reach ("How far it goes, radians", Float) = 1
        _Sun ("Towards the Sun", Vector) = (1, 0, 0, 0) [HDR] _SunColor ("Sunlight", Color) = (3, 2.8, 2.6, 1) _Heat ("Embers", Float) = 1 _Near ("Relief up close", Float) = 0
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
            TEXTURE2D(_Colour); SAMPLER(sampler_Colour); TEXTURE2D(_Form); TEXTURE2D(_Rock); SAMPLER(sampler_Rock); TEXTURE2D(_Depths); SAMPLER(sampler_Depths); TEXTURE2D(_Cracks); SAMPLER(sampler_Cracks);
            CBUFFER_START(UnityPerMaterial) float4 _Mid, _MidE, _MidN, _Sun, _SunColor; float _Reach, _Heat, _Near; CBUFFER_END
            #define ROCK(p, n) CineTri(TEXTURE2D_ARGS(_Rock, sampler_Rock), p, n)
            struct V { float4 pos : SV_POSITION; float3 o : TEXCOORD0; float3 eye : TEXCOORD1; };
            V vert(float3 p : POSITION) { V o; o.o = p; o.pos = TransformObjectToHClip(p); o.eye = TransformWorldToObject(_WorldSpaceCameraPos); return o; }

            float2 At(float3 d) { float c = clamp(dot(d, _Mid.xyz), -1.0, 1.0); float3 t = d - _Mid.xyz * c; float m = length(t); return (m < 1e-6 ? 0.0 : float2(dot(t, _MidE.xyz), dot(t, _MidN.xyz)) / m * acos(c)) / _Reach * 0.5 + 0.5; }
            float Height(float3 d) { float2 uv = RuinPlane(d) / RUIN_REACH * 0.5 + 0.5; return any(abs(uv - 0.5) > 0.499) ? 1.0 : SAMPLE_TEXTURE2D_LOD(_Depths, sampler_Depths, uv, 0).r; }

            float4 frag(V i) : SV_Target
            {
                float r = length(i.o), torn = 1.0 - smoothstep(0.9975, 0.9988, r); float3 d = i.o / r, V = normalize(i.eye - i.o), L = normalize(TransformWorldToObjectDir(_Sun.xyz)); float2 uv = At(d); float nl0 = dot(d, L);
                float4 colour = SAMPLE_TEXTURE2D(_Colour, sampler_Colour, uv), form = SAMPLE_TEXTURE2D(_Form, sampler_Colour, uv); float3 N = normalize(form.xyz * 2.0 - 1.0), albedo = colour.rgb * 0.5, col = 0.0;
                // Nearer than the maps go, plain grain takes over; from afar it averages to nothing.
                float3 face = lerp(d, N, torn); float4 grain = ROCK(i.o * 60.0, face); albedo *= 0.80 + 0.40 * grain.r; float rise = 0.0;
                [branch] if (_Near > 0.0) { float3 to = L - face * dot(face, L); to /= max(length(to), 1e-4); float4 past = ROCK((i.o + to * 0.0010) * 60.0, face), fine = ROCK(i.o * 260.0, face), fine2 = ROCK((i.o + to * 0.00026) * 260.0, face); rise = _Near * ((grain.r + grain.g * 0.8 - past.r - past.g * 0.8) * 1.5 + (fine.r + fine.g * 0.8 - fine2.r - fine2.g * 0.8) * 1.1) * lerp(0.20 * form.a, 0.55, torn); albedo *= 0.78 + 0.44 * fine.g; }

                [branch] if (torn < 1.0)
                {
                    // Up close the map is coarser than the picture: its cloud is pulled apart and frayed by grain, or it would lie there as smears.
                    float3 c = d; float fray = 0.0, heap = 1.0;
                    [branch] if (_Near > 0.0)
                    {
                        float4 g1 = ROCK(i.o * 14.0, d), g2 = ROCK(i.o * 47.0, d), g3 = ROCK(i.o * 170.0, d);
                        c = normalize(d + _Near * (0.0075 * (float3(g1.r, g1.g, g2.r) - 0.5) + 0.0030 * (float3(g2.g, g3.r, g2.r) - 0.5)));
                        fray = _Near * ((g1.g - 0.5) * 0.9 + (g2.r - 0.5) * 0.9 + (g3.r - 0.5) * 0.7); colour.a = SAMPLE_TEXTURE2D(_Colour, sampler_Colour, At(c)).a; heap = lerp(1.0, clamp(0.25 + 1.5 * smoothstep(0.25, 0.75, g1.r * 0.45 + g2.g * 0.35 + g3.g * 0.20) , 0.3, 1.75), _Near);
                    }
                    float3 T = L - d * nl0; T /= max(length(T), 1e-4); float slant = 0.0042 / max(nl0 + 0.05, 0.12), cover = saturate(colour.a + fray * smoothstep(0.02, 0.30, colour.a) * smoothstep(1.25, 0.55, colour.a)), day = smoothstep(-0.05, 0.20, nl0), sea = 1.0 - form.a; float3 sun = _SunColor.rgb * lerp(float3(1.0, 0.45, 0.20), 1.0, smoothstep(-0.02, 0.26, nl0)) * day;
                    float toward = SAMPLE_TEXTURE2D(_Colour, sampler_Colour, At(normalize(c + T * 0.0045))).a, over = 0.5 * SAMPLE_TEXTURE2D(_Colour, sampler_Colour, At(normalize(c + T * slant * 0.85))).a + 0.5 * SAMPLE_TEXTURE2D(_Colour, sampler_Colour, At(normalize(c + T * slant * 1.3))).a;
                    float3 skin = albedo * sun * saturate(dot(N, L) + rise * smoothstep(0.0, 0.15, nl0)) * (1.0 - 0.80 * over), h = normalize(L + V); float shine = saturate(dot(N, h)); skin += sea * sun * (pow(shine, 38.0) * 0.085 + pow(shine, 9.0) * 0.014) * (1.0 - over);
                    float2 q = RuinPlane(d); float away = length(q); float2 cuv = q / RUIN_CRACK_REACH * 0.5 + 0.5, crack = any(abs(cuv - 0.5) > 0.499) ? float2(1, 0) : SAMPLE_TEXTURE2D(_Cracks, sampler_Cracks, cuv).rg;
                    float dist = max(0.0, crack.r * RUIN_CRACK_FAR + (grain.g - 0.5) * 0.0005), strong = crack.g, wide = 0.0006 + 0.0022 * strong, px = max(fwidth(crack.r) * RUIN_CRACK_FAR, 1e-5), open = strong > 0.01 ? smoothstep(wide + px, max(0.0, wide * 0.35 - px), dist) * saturate(wide / px) : 0.0;
                    skin += float3(1.0, 0.20, 0.035) * strong * smoothstep(1.35, 0.95, away) * (open * smoothstep(0.35, 0.75, SAMPLE_TEXTURE2D(_Rock, sampler_Rock, q * 1.3).r) * 0.45 + exp(-dist / 0.004) * 0.012) * _Heat;
                    float shape = saturate(0.62 + (cover - toward) * 1.5), dirty = saturate(smoothstep(1.7, 0.9, away) + 0.25); float3 white = lerp(float3(0.43, 0.445, 0.465), float3(0.200, 0.180, 0.163), dirty); skin = lerp(skin, white * sun * shape * heap * saturate(nl0 * 1.05 + 0.08), smoothstep(0.03, lerp(0.75, 1.05, _Near), cover) * 0.93);
                    col = skin + float3(0.0010, 0.0015, 0.0024) * (0.5 + cover);
                }
                [branch] if (torn > 0.0)
                {
                    float nl = dot(N, L); nl += rise * smoothstep(-0.1, 0.15, nl); float lit = 0.0, sky = form.a;
                    // It starts from the height map, not from the mesh: a coarse globe lies a little under the map, and would shade itself.
                    [branch] if (nl > 0.0) { lit = 1.0; float3 from = d * max(r, Height(d)) + N * 0.004; for (int k = 0; k < 24; k++) { float t = (k + 0.7) / 24.0; t = 0.004 + 1.10 * t * t; float3 p = from + L * t; float pr = length(p); if (pr > 1.0) break; lit = min(lit, saturate(1.0 - (Height(p / pr) - pr) / (0.006 + t * 0.060))); } }
                    float3 sun = _SunColor.rgb * lerp(float3(1.0, 0.52, 0.28), 1.0, smoothstep(0.0, 0.3, nl0)), inside = albedo * (sun * saturate(nl) * lit + _SunColor.rgb * float3(0.046, 0.050, 0.060) * smoothstep(-0.25, 0.15, nl0) * sky * sky + 0.002 * sky);
                    float hot = colour.a * colour.a * 1.8 * torn; inside += (float3(0.62, 0.095, 0.014) * hot + float3(0.85, 0.24, 0.04) * hot * hot * 0.40) * _Heat;
                    // The longer the look across the hole, the less is left of the far wall.
                    float3 D = -V; float b = dot(i.eye, D), t0 = max(0.0, -b - sqrt(max(0.0, b * b - dot(i.eye, i.eye) + 1.0))), t1 = dot(i.o - i.eye, D), haze = 1.0 - exp(-max(0.0, t1 - t0) * 0.42); float3 mid = normalize(i.eye + D * (t0 + t1) * 0.5);
                    inside = lerp(inside, _SunColor.rgb * float3(0.016, 0.015, 0.0155) * smoothstep(-0.1, 0.5, dot(mid, L)), haze); col = lerp(col, inside, torn);
                }
                return float4(col, 1);
            }
            ENDHLSL
        }
    }
}

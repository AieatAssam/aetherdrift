// Slabs of crust and rubble round the broken Earth, turning slowly. Self-contained: see CinematicRuin.shader.
Shader "Aetherdrift/Cinematic/RuinRock"
{
    Properties { _Surface ("Surface", 2D) = "black" {} _Clouds ("Clouds", 2D) = "black" {} _Rock ("Rock", 2D) = "grey" {} _Sun ("Towards the Sun", Vector) = (1, 0, 0, 0) [HDR] _SunColor ("Sunlight", Color) = (3, 2.8, 2.6, 1) _Heat ("Embers", Float) = 1 _Live ("Use the game's clock", Float) = 0 _Axis ("Orbit axis", Vector) = (0, 1, 0, 0) _Fill ("Starlight", Float) = 0.004 }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" "RenderType" = "Opaque" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #include "CinematicCommon.hlsl"
            #include "CinematicRuin.hlsl"
            TEXTURE2D(_Surface); SAMPLER(sampler_Surface); TEXTURE2D(_Clouds); SAMPLER(sampler_Clouds); TEXTURE2D(_Rock); SAMPLER(sampler_Rock);
            CBUFFER_START(UnityPerMaterial) float4 _Sun, _SunColor, _Axis; float _Heat, _Live, _Fill; CBUFFER_END
            // home: where its centre is, w random.  how: x turns per second, y how deep in the crust (0 the old ground, 1 the underside; below 0 plain rubble), z heat, w orbit speed
            struct A { float3 p : POSITION; float3 n : NORMAL; float4 home : TEXCOORD0; float4 how : TEXCOORD1; };
            struct V { float4 pos : SV_POSITION; float3 n : TEXCOORD0; float3 local : TEXCOORD1; float3 at : TEXCOORD2; float2 how : TEXCOORD3; float3 home : TEXCOORD4; };
            V vert(A v)
            {
                V o; float clock = RuinClock(_Live), seed = v.home.w; float3 spin = CineAxis(normalize(float3(frac(seed * 71.0) - 0.5, frac(seed * 37.0) - 0.5, 0.4)), seed); float a = v.how.x * clock;
                float3 at = CineRotate(v.home.xyz + CineRotate(v.p, spin, a), _Axis.xyz, v.how.w * clock); o.n = CineRotate(CineRotate(v.n, spin, a), _Axis.xyz, v.how.w * clock);
                o.local = v.p; o.at = at; o.how = v.how.yz; o.home = v.home.xyz; o.pos = TransformObjectToHClip(at); return o;
            }
            float4 frag(V i) : SV_Target
            {
                float3 N = normalize(i.n), L = normalize(TransformWorldToObjectDir(_Sun.xyz)), w = normalize(abs(N) + 1e-3); float3 p = i.local + i.home;
                float3 face = normalize(cross(ddy(i.local), ddx(i.local)) + 1e-9); float4 g = CineTri(TEXTURE2D_ARGS(_Rock, sampler_Rock), p * 26.0, face), f = CineTri(TEXTURE2D_ARGS(_Rock, sampler_Rock), p * 9.0, face); float slab = step(0.0, i.how.x), deep = saturate(i.how.x);
                float3 rock = lerp(float3(0.115, 0.100, 0.090) * (0.4 + 1.2 * g.g), lerp(float3(0.20, 0.175, 0.155), float3(0.070, 0.056, 0.050), smoothstep(0.02, 0.7, deep)) * (0.45 + g.r * 0.8) * (0.6 + 0.9 * SAMPLE_TEXTURE2D(_Rock, sampler_Rock, float2(deep * 1.7 + f.g * 0.06, 0.3)).r), slab);
                // Its upper face is still ground: sea bed, field, a rag of cloud shadow.
                float top = slab * smoothstep(0.03, 0.0, deep); float2 uv, dx, dy; CineMap(normalize(p), uv, dx, dy); float4 s = SAMPLE_TEXTURE2D_GRAD(_Surface, sampler_Surface, uv, dx, dy); float land = smoothstep(0.47, 0.53, s.r + (f.r - 0.5) * 0.05);
                rock = lerp(rock, lerp(float3(0.045, 0.060, 0.075), float3(0.125, 0.110, 0.090), land) * (0.45 + 1.1 * f.g) + 0.10 * smoothstep(0.55, 0.8, g.r), top);
                float3 n = normalize(N + (g.rgb - 0.5) * 0.5); float lit = RuinLit(i.at, L, 0.04); float3 col = rock * (_SunColor.rgb * saturate(dot(n, L)) * lit + _Fill * 2.0);
                // Slow heat in the broken undersides.
                float4 net = SAMPLE_TEXTURE2D(_Rock, sampler_Rock, p.xz * 2.1 + p.y * 1.3 + (g.rg - 0.5) * 0.03); float vein = smoothstep(0.035, 0.0, abs(net.r - 0.5)) * smoothstep(0.40, 0.70, net.g); col += CineHeat(0.16 + 0.34 * vein) * (0.05 + vein) * i.how.y * _Heat * smoothstep(0.35, 1.0, deep) * 0.40;
                col += rock * float3(1.0, 0.30, 0.075) * _Heat * 0.5 * saturate(dot(n, normalize(RuinWound * 0.4 - i.at)) * 0.7 + 0.3) / (1.0 + 9.0 * dot(RuinWound * 0.4 - i.at, RuinWound * 0.4 - i.at));
                return float4(col, 1);
            }
            ENDHLSL
        }
    }
}

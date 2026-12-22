// The finest dust: sheets standing on the rupture, combed upward, torn along their top.
Shader "Aetherdrift/Cinematic/Sheet"
{
    Properties { _Rock ("Rock", 2D) = "grey" {} _Gain ("Gain", Float) = 1 }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+5" "RenderType" = "Transparent" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Off ZWrite Off Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #include "CinematicCommon.hlsl"
            TEXTURE2D(_Rock); SAMPLER(sampler_Rock); CBUFFER_START(UnityPerMaterial) float _Gain; CBUFFER_END
            struct A { float3 p : POSITION; float3 v : NORMAL; float4 k : TEXCOORD0; };       // k: along, height 0..1, force, arrival
            struct V { float4 pos : SV_POSITION; float4 k : TEXCOORD0; float3 q : TEXCOORD1; float3 world : TEXCOORD2; float h : TEXCOORD3; };
            V vert(A i)
            {
                V o; float3 base = normalize(i.p); float t = max(0.0, _CineBreak.x - i.k.w - 0.4), g = 0.0062, v = 0.062 * max(i.k.z, 0.0); float te = min(t, v / g), top = v * te - 0.5 * g * te * te;
                float h = top * i.k.y; float3 way = normalize(i.v); float3 at = normalize(base + (way - base * dot(way, base)) * h * 1.2) * (1.0 + h);
                o.world = TransformObjectToWorld(at); o.pos = TransformWorldToHClip(o.world); o.q = (o.world - _CineEarth.xyz) / _CineEarth.w; o.k = float4(i.k.xyz, t); o.h = h; if (t <= 0.0) o.pos = float4(2, 2, 2, 1); return o;
            }
            float4 frag(V i) : SV_Target
            {
                float s = i.k.x, y = i.k.y, t = i.k.w; s += (SAMPLE_TEXTURE2D(_Rock, sampler_Rock, float2(s * 5.0 + i.k.z, y * 0.9 - t * 0.006)).g - 0.5) * 0.095 * y;     // it billows as it climbs
                float comb = SAMPLE_TEXTURE2D(_Rock, sampler_Rock, float2(s * 9.0 + y * 0.35, y * 1.9 - t * 0.012 + i.k.z)).a, broad = SAMPLE_TEXTURE2D(_Rock, sampler_Rock, float2(s * 4.0 + y * 0.2, y * 1.3 - t * 0.010 + i.k.z * 3.0)).r;
                float torn = y + (broad - 0.5) * 1.0 + (comb - 0.5) * 0.30; float a = smoothstep(0.95, 0.10, torn) * smoothstep(0.15, 0.85, comb * 0.35 + broad * 0.85) * smoothstep(0.0, 1.5, t); a *= a * 0.30 * _Gain * smoothstep(9.0, 5.5, t);     // it has fallen back or blown out before the wide view, where a thin sheet would read as a ray
                float miss = length(i.q - _CineSun.xyz * dot(i.q, _CineSun.xyz)), lit = CineSunlit(i.q, 0.012); float mu = dot(normalize(i.world - _WorldSpaceCameraPos), _CineSun.xyz);
                float3 c = _CineSunColor.rgb * lerp(float3(1.0, 0.40, 0.13), float3(1.0, 0.74, 0.45), smoothstep(1.0, 1.10, miss)) * lit * (0.55 + 1.3 * pow(saturate(mu * 0.5 + 0.5), 3.0)) * 0.13 + float3(1.0, 0.16, 0.02) * _CineBreak.z * exp(-i.h * 42.0) * exp(-t * 0.10) * 0.15;
                return float4(c * a, a * 0.75);
            }
            ENDHLSL
        }
    }
}

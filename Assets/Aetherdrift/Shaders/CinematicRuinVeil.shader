// The finest dust round the broken Earth: thin sheets drawn out along the orbit, so it reads as one faint band and never as grains. Self-contained: see CinematicRuin.shader.
Shader "Aetherdrift/Cinematic/RuinVeil"
{
    Properties { _Rock ("Rock", 2D) = "grey" {} _Sun ("Towards the Sun", Vector) = (1, 0, 0, 0) [HDR] _SunColor ("Sunlight", Color) = (3, 2.8, 2.6, 1) _Heat ("Embers", Float) = 1 _Live ("Use the game's clock", Float) = 0 _Age ("Age", Range(0, 1)) = 0 _Gain ("Gain", Float) = 1 }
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
            #include "CinematicRuin.hlsl"
            TEXTURE2D(_Rock); SAMPLER(sampler_Rock);
            CBUFFER_START(UnityPerMaterial) float4 _Sun, _SunColor; float _Heat, _Live, _Age, _Gain; CBUFFER_END
            // look: across -1..1, along 0..1, strength, random
            struct A { float3 p : POSITION; float3 n : NORMAL; float4 look : TEXCOORD0; };
            struct V { float4 pos : SV_POSITION; float4 look : TEXCOORD0; float3 at : TEXCOORD1; float3 w : TEXCOORD2; float3 n : TEXCOORD3; };
            V vert(A i) { V o; o.at = i.p; o.w = TransformObjectToWorld(i.p); o.n = TransformObjectToWorldDir(i.n); o.pos = TransformWorldToHClip(o.w); o.look = i.look; return o; }
            float4 frag(V i) : SV_Target
            {
                float3 L = normalize(TransformWorldToObjectDir(_Sun.xyz)), D = normalize(i.w - _WorldSpaceCameraPos); float u = i.look.x, s = i.look.y + 0.00045 * RuinClock(_Live), seed = i.look.w;
                // Whole numbers of tiles along, so a closed ring has no seam.
                float slow = SAMPLE_TEXTURE2D(_Rock, sampler_Rock, float2(s * 3.0, u * 0.10 + seed)).r, wisps = SAMPLE_TEXTURE2D(_Rock, sampler_Rock, float2(s * 3.0 + slow * 0.02, u * 0.9 + seed * 3.1 + slow * 0.10)).r, hair = SAMPLE_TEXTURE2D(_Rock, sampler_Rock, float2(s * 5.0, u * 3.1 + seed * 5.3 + slow * 0.06)).r;
                float sag = (slow - 0.5) * 0.35 * (1.0 - _Age), x = u + sag, body = exp(-x * x * lerp(5.0, 9.0, _Age)) * smoothstep(1.0, 0.75, abs(u)) + _Age * 0.35 * exp(-(u - 0.62) * (u - 0.62) * 160.0);
                float thin = body * lerp(0.25 + 0.95 * wisps, 0.55 + 0.9 * (wisps - 0.3), _Age) * (0.45 + 1.1 * hair) * (0.45 + 1.1 * slow) * i.look.z;
                float edge = abs(dot(D, normalize(i.n))), a = 1.0 - exp(-max(thin, 0.0) * _Gain / max(edge, 0.12)); float mu = dot(D, normalize(_Sun.xyz)), phase = 0.75 + 1.3 * pow(saturate(mu * 0.5 + 0.5), 4.0), r = length(i.at);
                float3 c = _SunColor.rgb * float3(0.125, 0.112, 0.098) * RuinLit(i.at, L, 0.05) * phase + float3(1.0, 0.24, 0.05) * _Heat * 0.12 * smoothstep(1.10, 0.75, r);
                return float4(c * a * 1.35, a * 0.55);
            }
            ENDHLSL
        }
    }
}

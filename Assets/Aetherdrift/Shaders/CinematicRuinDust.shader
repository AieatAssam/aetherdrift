// Dust and grit in the debris arc of the broken Earth, as points. Self-contained: see CinematicRuin.shader.
Shader "Aetherdrift/Cinematic/RuinDust"
{
    Properties { _Sun ("Towards the Sun", Vector) = (1, 0, 0, 0) [HDR] _SunColor ("Sunlight", Color) = (3, 2.8, 2.6, 1) _Heat ("Embers", Float) = 1 _Live ("Use the game's clock", Float) = 0 _Axis ("Orbit axis", Vector) = (0, 1, 0, 0) _Gain ("Gain", Float) = 1 }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+6" "RenderType" = "Transparent" }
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
            CBUFFER_START(UnityPerMaterial) float4 _Sun, _SunColor, _Axis; float _Heat, _Live, _Gain; CBUFFER_END
            // look: corner, size in radii, light.  life: orbit speed, random
            struct A { float3 p : POSITION; float3 n : NORMAL; float4 look : TEXCOORD0; float4 life : TEXCOORD1; };
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 c : TEXCOORD1; };
            V vert(A i)
            {
                V o; float3 at = CineRotate(i.p, _Axis.xyz, i.life.x * RuinClock(_Live)), L = normalize(TransformWorldToObjectDir(_Sun.xyz)); float3 w = TransformObjectToWorld(at); o.pos = TransformWorldToHClip(w); float big = length(TransformObjectToWorldDir(float3(1, 0, 0), false));
                float up = _ScreenParams.y / 1080.0; if (_ScreenParams.y > _ScreenParams.x) up = _ScreenParams.x / 900.0 * 1.15;
                float seen = i.look.z * big * abs(UNITY_MATRIX_P[1][1]) * _ScreenParams.y * 0.5 / max(o.pos.w, 0.01), px = clamp(seen, 1.25 * up, 2.2 * up), thin = min(1.0, seen * seen / (px * px) * 1.5 + 0.06);
                float mu = dot(normalize(w - _WorldSpaceCameraPos), normalize(_Sun.xyz)), phase = 0.75 + 1.1 * pow(saturate(mu * 0.5 + 0.5), 3.0); float r = length(at);
                float3 c = _SunColor.rgb * lerp(float3(0.84, 0.70, 0.56), float3(1.0, 0.92, 0.82), i.life.y) * RuinLit(at, L, 0.05) * phase * 0.115 + float3(1.0, 0.20, 0.035) * _Heat * 0.35 * smoothstep(1.12, 0.75, r); float a = 0.55 * i.look.w * thin * _Gain;
                o.pos.xy += i.look.xy * px * 2.0 / _ScreenParams.xy * o.pos.w; o.uv = i.look.xy; o.c = float4(c * a * 1.6, a * 0.45); return o;
            }
            float4 frag(V i) : SV_Target { float r2 = dot(i.uv, i.uv); return i.c * exp(-r2 * 2.6) * smoothstep(1.0, 0.7, r2); }
            ENDHLSL
        }
    }
}

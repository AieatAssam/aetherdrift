// The films' stars, on the prologue's star mesh. They go out and come back as a tide.
Shader "Aetherdrift/Cinematic/EndStars"
{
    Properties { _Gain ("Gain", Float) = 1 }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-50" "RenderType" = "Transparent" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Off ZWrite Off Blend One One
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #include "CinematicEnding.hlsl"
            CBUFFER_START(UnityPerMaterial) float _Gain; CBUFFER_END
            float _EndCool;       // 1: no warm stars, so that the only warm points are lamps
            float4 _EndQuiet;     // xyz a direction, w how wide: fewer and fainter stars behind ships whose lamps would be lost among them
            float4 _EndHide;      // xyz a direction, w how near: two bright stars that touch read as something with a length, so they are left out
            struct A { float3 p : POSITION; float4 tint : COLOR; float4 look : TEXCOORD0; float4 life : TEXCOORD1; };
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 c : TEXCOORD1; float spike : TEXCOORD2; };
            V vert(A v)
            {
                V o; float up = _ScreenParams.y / 1080.0; if (_ScreenParams.y > _ScreenParams.x) up = _ScreenParams.x / 900.0 * 1.15;
                float bright = v.look.w * _Gain, px = v.life.w * up; float3 d = float3(dot(_CineRow0.xyz, v.p), dot(_CineRow1.xyz, v.p), dot(_CineRow2.xyz, v.p));
                o.pos = mul(UNITY_MATRIX_P, float4(mul((float3x3)UNITY_MATRIX_V, d), 1)); o.pos.z = 1e-7 * o.pos.w;
                bright *= _CineSky.w * (1.0 + 0.08 * sin(_CineTime * (1.0 + v.life.z * 3.0) + v.life.z * 40.0));
                o.spike = v.life.w > 5.5 ? 1.0 : 0.0; if (o.spike > 0.5) px *= 2.6;
                o.pos.xy += v.look.xy * px * 2.0 / _ScreenParams.xy * o.pos.w; o.uv = v.look.xy;
                if (o.pos.w > 0.0) bright *= EndSeen(normalize(d), 0.11); if (_EndQuiet.w > 0.0) bright *= lerp(0.22, 1.0, smoothstep(0.45, 1.0, length(normalize(d) - _EndQuiet.xyz) / _EndQuiet.w)); if (_EndHide.w > 0.0 && v.life.w > 1.9 && length(normalize(d) - _EndHide.xyz) < _EndHide.w) bright = 0.0; o.c = lerp(v.tint.rgb, dot(v.tint.rgb, 0.333) * float3(0.86, 0.96, 1.14), _EndCool) * bright; if (bright < 0.0005) o.pos = float4(2, 2, 2, 1);
                return o;
            }
            float4 frag(V i) : SV_Target
            {
                float2 b = abs(i.uv); float r2 = dot(i.uv, i.uv); float dotted = exp(-r2 * 4.2);
                float spikes = exp(-r2 * 90.0) * 1.3 + exp(-r2 * 14.0) * 0.05 + (exp(-b.y * 70.0) * exp(-b.x * 6.0) + exp(-b.x * 70.0) * exp(-b.y * 6.0)) * 0.22;
                return float4(i.c * lerp(dotted, spikes, i.spike) * smoothstep(1.0, 0.75, r2), 0);
            }
            ENDHLSL
        }
    }
}

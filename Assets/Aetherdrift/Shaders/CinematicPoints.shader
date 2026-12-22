// Points of light: stars, station lamps, distress calls. Sized in pixels so they neither shimmer nor swell under a long lens.
Shader "Aetherdrift/Cinematic/Points"
{
    Properties { _Sky ("At infinity", Float) = 0 _Gain ("Gain", Float) = 1 }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+10" "RenderType" = "Transparent" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Off ZWrite Off Blend One One
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #include "CinematicCommon.hlsl"
            CBUFFER_START(UnityPerMaterial) float _Sky, _Gain; CBUFFER_END
            // look: xy corner, z size (world units, or 0), w brightness.  life: x goes out at, y lit from, z random, w smallest size in pixels at 1080p
            struct A { float3 p : POSITION; float4 tint : COLOR; float4 look : TEXCOORD0; float4 life : TEXCOORD1; };
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 c : TEXCOORD1; float spike : TEXCOORD2; };
            V vert(A v)
            {
                V o; float up = _ScreenParams.y / 1080.0; if (_ScreenParams.y > _ScreenParams.x) up = _ScreenParams.x / 900.0 * 1.15;
                float bright = v.look.w * _Gain, px = v.life.w * up;
                if (_Sky > 0.5)
                {
                    float3 d = float3(dot(_CineRow0.xyz, v.p), dot(_CineRow1.xyz, v.p), dot(_CineRow2.xyz, v.p));
                    o.pos = mul(UNITY_MATRIX_P, float4(mul((float3x3)UNITY_MATRIX_V, d), 1)); o.pos.z = 1e-7 * o.pos.w;
                    float left = v.life.x - _CineSky.z;                       // each star has its own moment
                    bright *= _CineSky.w * smoothstep(-0.034, 0.004, left);
                    bright *= 1.0 + 0.10 * sin(_CineTime * (1.0 + v.life.z * 3.0) + v.life.z * 40.0);
                }
                else
                {
                    float3 w = TransformObjectToWorld(v.p); o.pos = TransformWorldToHClip(w);
                    float seen = v.look.z * abs(UNITY_MATRIX_P[1][1]) * _ScreenParams.y * 0.5 / max(o.pos.w, 0.01);
                    bright *= saturate(seen / px * 1.6 + 0.25); px = max(px, seen);
                    bright *= smoothstep(v.life.x + 0.05, v.life.x - 0.04, _CineTime) * smoothstep(v.life.y, v.life.y + 0.4, _CineTime);
                    if (v.life.z > 2.0) bright *= pow(saturate(0.5 + 0.5 * sin(_CineTime * 3.4 + v.life.z * 11.0)), 5.0);   // a beacon, calling
                }
                o.spike = v.life.w > 5.5 ? 1.0 : 0.0; if (o.spike > 0.5) px *= 2.6;
                o.pos.xy += v.look.xy * px * 2.0 / _ScreenParams.xy * o.pos.w; o.uv = v.look.xy; o.c = v.tint.rgb * bright;
                if (bright < 0.0005) o.pos = float4(2, 2, 2, 1);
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

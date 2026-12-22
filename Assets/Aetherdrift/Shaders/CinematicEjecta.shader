// Dust and grit as points. Leaving the rupture they follow closed-form ballistic paths, slow enough to doubt; later they circle in the debris arc.
Shader "Aetherdrift/Cinematic/Ejecta"
{
    Properties { _Arc ("Arc", Float) = 0 _Gain ("Gain", Float) = 1 }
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
            CBUFFER_START(UnityPerMaterial) float _Arc, _Gain; CBUFFER_END
            // look: corner, size, light.  life: launch time (or angular speed), random, place along the line
            struct A { float3 p : POSITION; float3 v : NORMAL; float4 look : TEXCOORD0; float4 life : TEXCOORD1; };
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 c : TEXCOORD1; };
            V vert(A i)
            {
                V o; float3 at; float heat = 0.0, show = 1.0; float3 base = normalize(i.p);
                if (_Arc > 0.5) at = CineRotate(i.p, float3(0, 1, 0), i.life.x * _CineTime);
                else
                {
                    float t = _CineBreak.x - i.life.x, g = 0.0062; float rise = dot(i.v, base); at = base + i.v * max(t, 0.0); at = normalize(at) * (1.0 + rise * t - 0.5 * g * t * t);
                    show = step(0.0, t) * step(1.0, length(at) + 0.0005) * smoothstep(0.0, 0.5, t); heat = exp(-t * 0.42) * exp(-max(0.0, length(at) - 1.0) * 26.0);
                }
                float3 w = TransformObjectToWorld(at), q = (w - _CineEarth.xyz) / _CineEarth.w; o.pos = TransformWorldToHClip(w);
                float up = _ScreenParams.y / 1080.0; if (_ScreenParams.y > _ScreenParams.x) up = _ScreenParams.x / 900.0 * 1.15;
                float odd = frac(sin(dot(i.life.xy + i.look.zw * 311.0, float2(12.9898, 78.233))) * 43758.5453), few = pow(odd, 7.0);      // grit: most of it only just seen, a few pieces catch the light
                float seen = i.look.z * _CineEarth.w * abs(UNITY_MATRIX_P[1][1]) * _ScreenParams.y * 0.5 / max(o.pos.w, 0.01), px = clamp(seen, (_Arc > 0.5 ? 1.25 : 0.85) * up, (_Arc > 0.5 ? 2.4 : lerp(0.90, 1.45, few)) * up); float thin = min(1.0, seen * seen / (px * px) * 1.5 + 0.05);
                float miss = length(q - _CineSun.xyz * dot(q, _CineSun.xyz)), lit = CineSunlit(q, 0.012);
                // Low sunlight comes through the air and is copper; higher up it is clear. Dust glows when the sun is behind it.
                float3 view = normalize(w - _WorldSpaceCameraPos); float mu = dot(view, _CineSun.xyz); float phase = 0.55 + 1.3 * pow(saturate(mu * 0.5 + 0.5), 3.0);
                float3 sun = _CineSunColor.rgb * lerp(float3(1.0, 0.40, 0.13), float3(1.0, 0.74, 0.45), _Arc > 0.5 && dot(q, _CineSun.xyz) > 0.0 ? 1.0 : smoothstep(1.0, 1.10, miss)) * lit * phase * 0.085;
                float3 c = sun + float3(1.0, 0.17, 0.022) * heat * _CineBreak.z * 0.20; float a = 0.55 * i.look.w * thin * show * _Gain * (_Arc > 0.5 ? 1.0 : lerp(0.22, 1.15, few));
                o.pos.xy += i.look.xy * px * 2.0 / _ScreenParams.xy * o.pos.w; o.uv = i.look.xy; o.c = float4(c * a * 1.6, a * 0.5); if (a < 0.0005) o.pos = float4(2, 2, 2, 1); return o;
            }
            float4 frag(V i) : SV_Target { float r2 = dot(i.uv, i.uv); return i.c * exp(-r2 * 2.6) * smoothstep(1.0, 0.7, r2); }
            ENDHLSL
        }
    }
}

// Fine dust round the camera, without end. It drifts one way, until something passes through and it runs the other.
Shader "Aetherdrift/Cinematic/Dust"
{
    Properties { _Box ("Half size", Float) = 20 _Gain ("Gain", Float) = 1 _Size ("Size", Float) = 0.02 }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+5" "RenderType" = "Transparent" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Off ZWrite Off Blend One One
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #include "CinematicEnding.hlsl"
            CBUFFER_START(UnityPerMaterial) float _Box, _Gain, _Size; CBUFFER_END
            float4 _EndDrift;    // xyz how far the dust has drifted, w brightness
            float4 _EndPass;     // xyz the way it goes, w how far the front has come along it
            float4 _EndPass2;    // x how far it carries the dust, y how deep the front is, z a push outwards from _EndLamp, w a share of light it takes
            float4 _EndDisc;     // xyz a planet, w its radius. A bright grain in front of its dark side reads as a star shining through it
            struct A { float3 p : POSITION; float4 look : TEXCOORD0; };      // home -1..1; xy corner, z random, w random
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 c : TEXCOORD1; };
            V vert(A v)
            {
                V o; float3 eye = _WorldSpaceCameraPos, home = v.p * _Box + _EndDrift.xyz * (0.7 + 0.6 * v.look.z) - eye; float3 q = (frac(home / (2.0 * _Box) + 0.5) - 0.5) * 2.0 * _Box; float edge = 1.0 - smoothstep(0.72, 0.98, max(abs(q.x), max(abs(q.y), abs(q.z))) / _Box);
                float3 w = q + eye; float far = dot(w, _EndPass.xyz) + EndNoise(w * 0.13) * _EndPass2.y * 0.9, k = smoothstep(0.0, 1.0, (_EndPass.w - far) / max(_EndPass2.y, 0.01));
                w += _EndPass.xyz * _EndPass2.x * k * (0.6 + 0.8 * v.look.w) + float3(EndNoise(w * 0.3 + 5.0), EndNoise(w * 0.3 + 9.0), EndNoise(w * 0.3 + 13.0)) * _EndPass2.x * k * 0.35;
                float3 toLamp = _EndLamp.xyz - w; float d2 = dot(toLamp, toLamp); w -= normalize(toLamp) * _EndPass2.z / (1.0 + d2 * 0.01) * (0.4 + v.look.w);
                float dist = length(w - eye); o.pos = TransformWorldToHClip(w); float up = _ScreenParams.y / 1080.0; if (_ScreenParams.y > _ScreenParams.x) up = _ScreenParams.x / 900.0 * 1.15;
                float size = _Size * (0.4 + 1.6 * v.look.z * v.look.z * v.look.z), seen = size * abs(UNITY_MATRIX_P[1][1]) * _ScreenParams.y * 0.5 / max(o.pos.w, 0.01), px = max(seen, 0.95 * up); px = min(px, 5.0 * up);
                float3 D = (w - eye) / max(dist, 1e-3); float mu = dot(D, _CineSun.xyz), ahead = 0.25 + 2.2 * pow(saturate(mu), 6.0) + 0.35 * pow(saturate(-mu), 2.0);      // dust shows best against the light
                float shown = 1.0; if (_EndDisc.w > 0.0) { float3 E = _EndDisc.xyz - eye; float le = length(E); shown = smoothstep(0.99, 1.02, length(D - E / le * dot(D, E) / le) * le / _EndDisc.w); if (dot(D, E) < 0.0) shown = 1.0; }
                float dark = 1.0 - _EndPass2.w * k * (1.0 - smoothstep(1.0, 2.6, (_EndPass.w - far) / max(_EndPass2.y, 0.01)));
                o.c = (_CineSunColor.rgb * ahead * EndSunlit(w) * 0.10 + _CineAmbient.rgb * 0.6 + _CineFillColor.rgb * 0.02 + _EndLampColor.rgb * _EndLamp.w * 1.3 / (d2 + _EndLampColor.w)) * _Gain * _EndDrift.w * edge * dark * shown * smoothstep(_Box * 0.012, _Box * 0.05, dist) * saturate(seen / px * 1.5 + 0.06) * (0.4 + v.look.w);
                o.pos.xy += v.look.xy * px * 2.0 / _ScreenParams.xy * o.pos.w; o.uv = v.look.xy; if (o.pos.w < 0.02 || max(o.c.r, o.c.b) < 0.0004) o.pos = float4(2, 2, 2, 1);
                return o;
            }
            float4 frag(V i) : SV_Target { float r2 = dot(i.uv, i.uv); return float4(i.c * exp(-r2 * 3.4) * smoothstep(1.0, 0.7, r2), 0); }
            ENDHLSL
        }
    }
}

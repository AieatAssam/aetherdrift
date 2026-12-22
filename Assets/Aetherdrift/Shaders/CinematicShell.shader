// Air seen edge-on, from how close the eye ray passes: a soft limb, and one thin layer floating clear of it. Titan's haze and what air the broken Earth has left.
Shader "Aetherdrift/Cinematic/Shell"
{
    Properties { _Top ("Shell radius", Float) = 1.1 _Scale ("Scale height", Float) = 0.012 [HDR] _Color ("Limb", Color) = (1, 0.7, 0.4, 1) _BandAt ("Layer height", Float) = 0.05 _BandWide ("Layer thickness", Float) = 0.006 [HDR] _BandColor ("Layer", Color) = (0.4, 0.45, 1, 1)
        _Dusk ("Light past the terminator", Float) = 0.3 _Film ("Use the film's Sun", Float) = 1 _Sun ("Towards the Sun", Vector) = (1, 0, 0, 0) [HDR] _SunColor ("Sunlight", Color) = (3, 2.8, 2.6, 1) _Hole ("Wound, radians", Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-20" "RenderType" = "Transparent" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Back ZWrite Off Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #include "CinematicCommon.hlsl"
            #include "CinematicRuin.hlsl"
            CBUFFER_START(UnityPerMaterial) float4 _Color, _BandColor, _Sun, _SunColor; float _Top, _Scale, _BandAt, _BandWide, _Dusk, _Film, _Hole; CBUFFER_END
            struct V { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 centre : TEXCOORD1; float radius : TEXCOORD2; };
            V vert(float3 p : POSITION) { V o; o.world = TransformObjectToWorld(p); o.pos = TransformWorldToHClip(o.world); o.centre = TransformObjectToWorld(float3(0, 0, 0)); o.radius = length(TransformObjectToWorldDir(float3(1, 0, 0), false)) / _Top; return o; }
            float4 frag(V i) : SV_Target
            {
                float3 o = (_WorldSpaceCameraPos - i.centre) / i.radius, d = normalize(i.world - _WorldSpaceCameraPos), L = _Film > 0.5 ? _CineSun.xyz : normalize(_Sun.xyz), light = _Film > 0.5 ? _CineSunColor.rgb : _SunColor.rgb;
                float b = dot(o, d), m2 = dot(o, o) - b * b, m = sqrt(max(m2, 0.0)); float3 near = m < 1.0 ? o + d * (-b - sqrt(max(0.0, 1.0 - m2))) : o - d * b, side = normalize(near);
                float nv = m < 1.0 ? sqrt(max(0.0, 1.0 - m2)) : 0.0, k = sqrt(_Scale) * 0.45; float body = m < 1.0 ? k / (nv + k) : exp(-(m - 1.0) / _Scale);
                float uneven = 0.5; if (_Film > 0.5) { float3 s = side; uneven = 0.5 + 0.22 * sin(s.x * 5.1 + s.y * 3.7 + 0.8) + 0.17 * sin(s.y * 11.3 - s.x * 7.9 + s.z * 4.0) + 0.09 * sin(s.x * 23.0 + s.y * 17.0); }      // Titan's layer thins and gathers round the limb
                float x = (m - 1.0 - _BandAt * lerp(1.0, 0.86 + 0.28 * uneven, step(0.5, _Film))) / (_BandWide * lerp(1.0, 0.60 + 0.80 * uneven, step(0.5, _Film))); float layer = x > 0.0 ? exp(-x * x) : 0.62 * exp(x * 0.16) + 0.38 * exp(-x * x); layer *= smoothstep(0.965, 1.0, m) * (_Film > 0.5 ? 0.05 + 1.45 * uneven * uneven * uneven : 1.0); body *= _Film > 0.5 ? 0.80 + 0.40 * uneven : 1.0;
                float nl = dot(side, L), mu = dot(d, L), phase = 0.8 + 1.6 * pow(saturate(mu), 3.0); float day = smoothstep(-_Dusk, 0.35, nl), high = smoothstep(-_Dusk * 1.7, 0.15, nl);
                float3 col = (_Color.rgb * body * day * day + _BandColor.rgb * layer * high) * light * phase; float a = saturate(body * 0.35) * _Color.a * day;
                col *= smoothstep(_Top, lerp(_Top, 1.0, 0.25), m); if (_Hole > 0.0) { float away = acos(clamp(dot(normalize(TransformWorldToObjectDir(side)), RuinWound), -1.0, 1.0)); float keep = smoothstep(_Hole, _Hole + 0.45, away); col *= keep; a *= keep; }
                return float4(col, a);
            }
            ENDHLSL
        }
    }
}

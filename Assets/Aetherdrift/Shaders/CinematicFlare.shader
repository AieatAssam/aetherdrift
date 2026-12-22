// Billboard glare: the Sun, and the Lantern's own bloom of light.
Shader "Aetherdrift/Cinematic/Flare"
{
    Properties { [HDR] _Color ("Tint", Color) = (1,1,1,1) _Core ("Core", Float) = 1 _Streak ("Streak", Float) = 1 _Lamp ("Follow the Lantern", Float) = 0 _Back ("Set behind by", Float) = 0 _Over ("Ignore depth", Float) = 4 }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+20" "RenderType" = "Transparent" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Off ZWrite Off ZTest [_Over] Blend One One
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #include "CinematicCommon.hlsl"
            CBUFFER_START(UnityPerMaterial) float4 _Color; float _Core, _Streak, _Lamp, _Over, _Back; CBUFFER_END
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            V vert(float3 p : POSITION)
            {
                V o; float3 c = TransformObjectToWorld(float3(0, 0, 0)); float s = length(TransformObjectToWorldDir(float3(1, 0, 0), false));
                float3 view = normalize(c - _WorldSpaceCameraPos), r = normalize(cross(UNITY_MATRIX_V[1].xyz, view)), u = cross(view, r);
                o.uv = p.xy * 2.0; o.pos = TransformWorldToHClip(c + (r * p.x + u * p.y) * s); if (_Back > 0.0) { float4 q = TransformWorldToHClip(c + (r * p.x + u * p.y) * s + view * _Back); o.pos.z = q.z / q.w * o.pos.w; } return o;
            }
            float4 frag(V i) : SV_Target
            {
                float2 p = i.uv; float r = length(p), ang = atan2(p.y, p.x);
                float rays = 0.55 + 0.25 * sin(ang * 7.0 + 1.0) * sin(ang * 13.0 + 0.7) + 0.20 * sin(ang * 31.0) * sin(ang * 5.0);
                float glare = _Lamp > 0.5 ? (0.62 * exp(-r * 19.0) + 0.050 / (1.0 + 110.0 * r * r) * (1.0 - r * r) * (1.0 - r * r)) * (0.90 + rays * 0.16) : (0.9 * exp(-r * 17.0) + 0.085 * exp(-r * 4.6)) * (0.88 + rays * 0.2);
                float3 col = _Color.rgb * glare + _Color.rgb * _Core * 30.0 * exp(-r * r * 2600.0) + _Color.rgb * _Streak * 0.4 * exp(-abs(p.y) * 190.0) * exp(-abs(p.x) * 3.4);
                return float4(col * smoothstep(1.0, 0.7, r) * (_Lamp > 0.5 ? _CineLantern.w : 1.0), 0);
            }
            ENDHLSL
        }
    }
}

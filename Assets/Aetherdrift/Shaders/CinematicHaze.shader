// Camera-facing sprites that make up the last gas.
Shader "Aetherdrift/Cinematic/Haze"
{
    Properties { _Wisps ("Wisps", 2D) = "white" {} _Color ("Color", Color) = (1,1,1,1) [HDR] _Color2 ("Core", Color) = (1,1,1,1) _Density ("Density", Float) = 1 }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Off ZWrite Off Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #include "CinematicCommon.hlsl"
            TEXTURE2D(_Wisps); SAMPLER(sampler_Wisps);
            CBUFFER_START(UnityPerMaterial) float _Density; float4 _Color, _Color2; CBUFFER_END
            struct A { float3 corner : POSITION; float4 home : TEXCOORD0; float4 vel : TEXCOORD1; };
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 k : TEXCOORD1; float3 world : TEXCOORD2; float2 alt : TEXCOORD3; };
            V vert(A v)
            {
                V o; float3 at; float size = v.corner.z, a = 1.0;
                at = v.home.xyz + v.vel.xyz * _CineTime; a = v.vel.w;
                float3 centre = TransformObjectToWorld(at); float scale = length(TransformObjectToWorldDir(float3(1, 0, 0), false));
                float3 view = centre - _WorldSpaceCameraPos; float dist = length(view); view /= dist;
                float3 right = normalize(cross(UNITY_MATRIX_V[1].xyz, view)), up = cross(view, right);
                float2 c = v.corner.xy; o.world = centre + (right * c.x + up * c.y) * size * scale; o.pos = TransformWorldToHClip(o.world);
                a *= smoothstep(0.35, 1.3, dist / (size * scale));   // thin out against the lens
                o.uv = c; o.k = float4(a, 0, v.home.w, dist); o.alt = 0; return o;
            }
            float4 frag(V i) : SV_Target
            {
                float r = length(i.uv); float edge = saturate(1.0 - r); edge *= edge * (3.0 - 2.0 * edge); if (edge <= 0.0) discard;
                float th = i.k.z * 6.28 + (1.0 - r) * 0.5 + _CineTime * 0.008; float s, c; sincos(th, s, c);
                float2 q = mul(float2x2(c, -s, s, c), i.uv) * 0.30 + float2(frac(i.k.z * 17.0), frac(i.k.z * 53.0));
                float4 w = SAMPLE_TEXTURE2D(_Wisps, sampler_Wisps, q), n = SAMPLE_TEXTURE2D(_Wisps, sampler_Wisps, q * 1.9 + (w.xy - 0.5) * 0.42);
                float gas = saturate(n.x * 0.7 + w.y * 0.55 + n.w * 0.22 - 0.52); float body = gas * gas * 4.0 * edge;
                float alpha = saturate(body * _Density) * i.k.x;
                float3 col = lerp(_Color.rgb, _Color2.rgb, saturate(n.z * 1.6 - 0.45 + gas * 0.4)) * (0.5 + n.w * 0.9);
                return float4(col * alpha, alpha);
            }
            ENDHLSL
        }
    }
}

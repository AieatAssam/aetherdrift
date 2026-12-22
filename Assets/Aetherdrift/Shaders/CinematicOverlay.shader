// Dissolve from a second camera's picture, then fade to black. Drawn last, before grading, so grain never stops.
Shader "Aetherdrift/Cinematic/Overlay"
{
    Properties { _Next ("Next", 2D) = "black" {} }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Overlay" "RenderType" = "Transparent" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Off ZWrite Off ZTest Always Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "CinematicCommon.hlsl"
            TEXTURE2D(_CineNext); SAMPLER(sampler_CineNext); float4 _CineFade;  // x dissolve, y black
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            V vert(float3 p : POSITION) { V o; o.pos = float4(p.xy * 2.0, UNITY_NEAR_CLIP_VALUE, 1); if (_CineFade.x + _CineFade.y <= 0.0) o.pos = float4(2, 2, 2, 1); o.uv = p.xy + 0.5; if (_ProjectionParams.x < 0.0) o.uv.y = 1.0 - o.uv.y; return o; }
            float4 frag(V i) : SV_Target
            {
                float3 next = _CineFade.x > 0.0 ? SAMPLE_TEXTURE2D(_CineNext, sampler_CineNext, i.uv).rgb : 0.0;
                float k = 1.0 - _CineFade.y; k *= k; return float4(next * _CineFade.x * k, 1.0 - (1.0 - _CineFade.x) * k);
            }
            ENDHLSL
        }
    }
}

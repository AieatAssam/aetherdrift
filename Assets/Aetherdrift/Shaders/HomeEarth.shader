// The broken Earth over Chapter 4. She never turns and we never get nearer, so her light, shadows, sea and cloud were worked out once (Editor/HomeEarthBake.shader)
// as seen from the one place we ever look from. Here that picture is only laid back over her shape: one texture read, on every quality level.
Shader "Aetherdrift/HomeEarth"
{
    Properties { _Picture ("Picture", 2D) = "black" {} _Gain ("Brightest value in it", Float) = 1 }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" "RenderType" = "Opaque" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Picture); SAMPLER(sampler_Picture);
            CBUFFER_START(UnityPerMaterial) float _Gain; CBUFFER_END
            struct A { float3 p : POSITION; float3 look : NORMAL; };         // look: where in the picture, before the divide
            struct V { float4 pos : SV_POSITION; float3 look : TEXCOORD0; };
            V vert(A v) { V o; o.pos = TransformObjectToHClip(v.p); o.look = v.look; return o; }
            half4 frag(V i) : SV_Target
            {
                half3 c = SAMPLE_TEXTURE2D(_Picture, sampler_Picture, i.look.xy / i.look.z * 0.5 + 0.5).rgb * _Gain;
                float grain = frac(52.9829189 * frac(dot(i.pos.xy, float2(0.06711056, 0.00583715)))) - 0.5; return half4(max(0.0, c + grain * 0.0012), 1);
            }
            ENDHLSL
        }
    }
}

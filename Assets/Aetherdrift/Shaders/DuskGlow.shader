// Sunlight on the dust between the planets: a wide, soft, uneven cone round a Sun that is itself hidden. One card in the sky, no texture.
// It is what a black ship stands against when there is nothing else behind her, so it must have no edge and no pattern.
Shader "Aetherdrift/DuskGlow"
{
    Properties { [HDR] _Color ("Colour", Color) = (0.05, 0.04, 0.03, 1) [HDR] _Core ("Near the Sun", Color) = (0.1, 0.08, 0.05, 1) }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-15" "RenderType" = "Transparent" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Off ZWrite Off Blend One One
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial) half4 _Color, _Core; CBUFFER_END
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            V vert(float3 p : POSITION, float2 uv : TEXCOORD0) { V o; o.pos = TransformObjectToHClip(p); o.uv = uv * 2.0 - 1.0; return o; }
            half4 frag(V i) : SV_Target
            {
                // The Sun is in the middle; the card's length lies along the plane the planets keep.
                half r = saturate(1.0 - length(i.uv)); half core = saturate(1.0 - length(i.uv * float2(1.1, 2.0)) * 1.7);
                half3 c = _Color.rgb * r * r * (0.55 + 0.45 * r) + _Core.rgb * core * core * core;
                half noise = frac(52.9829189 * frac(dot(i.pos.xy, float2(0.06711056, 0.00583715)))) - 0.5;      // no steps in so slow a slope
                return half4(max(c + noise * 0.0012 * saturate(r * 8.0), 0.0), 0.0);
            }
            ENDHLSL
        }
    }
}

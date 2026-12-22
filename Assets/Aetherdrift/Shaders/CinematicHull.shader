// Ships and the Lantern. The surface is the game's own Hull_float; only the light, and windows that go out one at a time, belong to the film.
Shader "Aetherdrift/Cinematic/Hull"
{
    Properties { _DetailNormal ("Detail normal", 2D) = "bump" {} _DetailMask ("Detail mask", 2D) = "white" {} _Micro ("Micro", 2D) = "grey" {} _HullColor ("Hull", Color) = (0.03,0.03,0.035,1) _TrimColor ("Trim", Color) = (0.3,0.2,0.1,1) _PaintColor ("Paint", Color) = (0.3,0.3,0.3,1) [HDR] _GlowColor ("Windows", Color) = (3,1.6,0.6,1) _DetailScale ("Detail scale", Float) = 0.5 _Gloss ("Gloss", Float) = 1 _Lamp ("Lantern", Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" "RenderType" = "Opaque" }
        HLSLINCLUDE
        #include "CinematicCommon.hlsl"
        CBUFFER_START(UnityPerMaterial) float4 _HullColor, _TrimColor, _PaintColor, _GlowColor, _DetailNormal_TexelSize, _DetailMask_TexelSize, _Micro_TexelSize; float _DetailScale, _Gloss, _Lamp; CBUFFER_END
        ENDHLSL
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Texture.hlsl"
            #include "AetherdriftNodes.hlsl"
            TEXTURE2D(_DetailNormal); SAMPLER(sampler_DetailNormal); TEXTURE2D(_DetailMask); SAMPLER(sampler_DetailMask); TEXTURE2D(_Micro); SAMPLER(sampler_Micro);
            float4 _CineWindows;    // x lit before (0..1 of all windows), y brightness, z engine throats, w how far the second source is only a rim
            struct A { float3 p : POSITION; float3 n : NORMAL; float4 baked : COLOR; float2 uv : TEXCOORD0; float4 extra : TEXCOORD1; float2 win : TEXCOORD2; };
            struct V { float4 pos : SV_POSITION; float3 w : TEXCOORD0; float3 o : TEXCOORD1; float3 no : TEXCOORD2; float4 baked : TEXCOORD3; float2 win : TEXCOORD4; float2 uv : TEXCOORD5; float4 extra : TEXCOORD6; };
            V vert(A v) { V o; o.w = TransformObjectToWorld(v.p); o.pos = TransformWorldToHClip(o.w); o.o = v.p; o.no = v.n; o.baked = v.baked; o.win = v.win; o.uv = v.uv; o.extra = v.extra; return o; }

            float3 Lit(float3 N, float3 V, float3 L, float3 albedo, float3 f0, float rough)
            {
                float nl = saturate(dot(N, L)); if (nl <= 0.0) return 0.0; float3 H = normalize(L + V); float nh = saturate(dot(N, H)), lh = saturate(dot(L, H));
                float a2 = rough * rough; a2 *= a2; float d = nh * nh * (a2 - 1.0) + 1.0; float s = a2 / (d * d * max(0.1, lh * lh) * (rough * rough * 4.0 + 2.0));
                return (albedo + min(s, 30.0) * f0) * nl;
            }
            float4 frag(V i) : SV_Target
            {
                float3 V = normalize(_WorldSpaceCameraPos - i.w), base, N, unused;
                if (_CineWindows.w > 1.5)
                {
                    // Nothing but a shape: black, with one thin line of sun along the edges that face it. The true surface only, no plating, so nothing sparkles.
                    float3 g = TransformObjectToWorldNormal(i.no); float turn = length(fwidth(g)), side = saturate(dot(g, _CineSun.xyz)); float line1 = smoothstep(-4.4, -3.2, i.o.z) * pow(1.0 - saturate(abs(dot(g, V))), 3.0) * smoothstep(0.45, 0.9, side) * saturate(1.15 - turn * 1.6);
                    return float4(_CineSunColor.rgb * line1 * 0.17 * i.baked.r + float3(0.0010, 0.0010, 0.0013), 1);
                } float metal, smooth, occ;
                Hull_float(i.o, i.w, TransformObjectToWorldNormal(i.no), V, float4(i.baked.rgb, 0), i.uv, i.extra, UnityBuildTexture2DStructNoScale(_DetailNormal), UnityBuildTexture2DStructNoScale(_DetailMask), UnityBuildTexture2DStructNoScale(_Micro),
                    _HullColor.rgb, _TrimColor.rgb, _PaintColor.rgb, 0, 0, 4.5, _DetailScale, _Gloss, base, N, metal, smooth, unused, occ);
                float ao = i.baked.r, glow = i.baked.a, rough = max(1.0 - smooth, lerp(0.12, 0.34, _CineWindows.w));
                float3 albedo = base * (1.0 - metal), f0 = lerp(0.04, base, metal);

                Light k = GetMainLight(TransformWorldToShadowCoord(i.w));
                float3 col = Lit(N, V, _CineSun.xyz, albedo, f0, rough) * _CineSunColor.rgb * k.shadowAttenuation * lerp(0.4, 1.0, occ);
                // A broad second source: earthlight, or the glow of what is left.
                float w = _CineFill.w; float wrap = saturate((dot(N, _CineFill.xyz) + w) / (1.0 + w));
                float fres = pow(1.0 - saturate(dot(N, V)), 4.5);
                float edge = lerp(1.0, smoothstep(0.45, 1.0, 1.0 - saturate(dot(N, V))), _CineWindows.w);
                col += _CineFillColor.rgb * occ * edge * (albedo * wrap + f0 * wrap * 0.6 + fres * wrap * saturate(dot(_CineFill.xyz, -V) * 0.5 + 0.6) * 0.30 * ao);
                col += _CineAmbient.rgb * occ * (albedo + f0) * (0.65 + 0.35 * N.y) + _CineAmbient.rgb * fres * 0.06 * ao;
                if (_Lamp > 0.5)
                {
                    // The Lantern: emitters around the ring brighten in sequence with each call.
                    float g = step(0.02, glow) * glow; col += _GlowColor.rgb * g * (0.01 + _CineLantern.w * (0.15 + 0.10 * i.win.x)) * (0.25 + 0.75 * pow(saturate(dot(N, V)), 2.0));
                    float3 toL = _CineLantern.xyz - i.w; float d2 = dot(toL, toL); col += (albedo * 1.4 + f0) * _GlowColor.rgb * _CineLantern.w * saturate(dot(N, normalize(toL)) * 0.7 + 0.3) * occ * 5.0 / (d2 + 6.0);
                }
                else { float on = i.win.y > 0.5 ? _CineWindows.z : step(i.win.x, _CineWindows.x); col += _GlowColor.rgb * step(0.02, glow) * glow * on * _CineWindows.y * (0.6 + 0.8 * frac(i.win.x * 47.0)); }
                return float4(col, 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode" = "ShadowCaster" }
            ZWrite On ColorMask 0
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float4 vert(float3 p : POSITION, float3 n : NORMAL) : SV_POSITION
            {
                float4 c = TransformWorldToHClip(ApplyShadowBias(TransformObjectToWorld(p), TransformObjectToWorldNormal(n), _LightDirection));
                #if UNITY_REVERSED_Z
                c.z = min(c.z, UNITY_NEAR_CLIP_VALUE);
                #else
                c.z = max(c.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                return c;
            }
            float4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}

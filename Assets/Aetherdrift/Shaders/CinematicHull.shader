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
            AlphaToMask On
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
            struct A { float3 p : POSITION; float3 n : NORMAL; float4 baked : COLOR; float2 uv : TEXCOORD0; float4 extra : TEXCOORD1; float2 win : TEXCOORD2; float4 lens : TEXCOORD3; };
            struct V { float4 pos : SV_POSITION; float3 w : TEXCOORD0; float3 o : TEXCOORD1; float3 no : TEXCOORD2; float4 baked : TEXCOORD3; float2 win : TEXCOORD4; float2 uv : TEXCOORD5; float4 extra : TEXCOORD6; nointerpolation float4 lens : TEXCOORD7; float thin : TEXCOORD8; };
            V vert(A v)
            {
                V o; o.w = TransformObjectToWorld(v.p); o.pos = TransformWorldToHClip(o.w); o.thin = 1.0;
                // Rigging: never drawn thinner than a pixel and a bit, only fainter, so it does not crawl. lens holds the nearest point of the wire's middle line.
                if (_Lamp > 0.5 && v.lens.w < 0.0)
                {
                    float3 c = TransformObjectToWorld(v.lens.xyz); float r = max(length(o.w - c), 1e-5), pixel = o.pos.w * 2.0 / max(abs(UNITY_MATRIX_P[1][1]) * _ScreenParams.y, 1.0), want = max(r, 0.75 * pixel);
                    o.w = c + (o.w - c) * (want / r); o.pos = TransformWorldToHClip(o.w); o.thin = saturate(r / want * 1.15);
                } o.o = v.p; o.no = v.n; o.baked = v.baked; o.win = v.win; o.uv = v.uv; o.extra = v.extra; o.lens = v.lens; return o;
            }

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
                    return float4(_CineSunColor.rgb * line1 * 0.34 * i.baked.r + float3(0.0010, 0.0010, 0.0013), 1);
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
                // Where the ship is only a shape, her upper works keep a thin edge of earthlight: the spire has to stand against black sky.
                float shape1 = _CineWindows.w * step(_CineWindows.w, 1.5); if (shape1 > 0.0) col += _CineFillColor.rgb * shape1 * ao * smoothstep(1.2, 2.6, i.o.y) * pow(1.0 - saturate(abs(dot(TransformObjectToWorldNormal(i.no), V))), 2.5) * smoothstep(-0.25, 0.6, dot(TransformObjectToWorldNormal(i.no), _CineFill.xyz)) * 0.26;
                if (_Lamp > 0.5)
                {
                    // The Lantern: emitters around the ring brighten in sequence with each call.
                    float g = step(0.02, glow) * glow; float off = length(i.o - i.lens.xyz) / max(i.lens.w, 1e-4); col += _GlowColor.rgb * g * (0.018 + _CineLantern.w * (0.15 + 0.10 * i.win.x)) * (0.09 + 42.0 * exp(-off * off * 30.0) + 1.10 * exp(-off * 4.2)) * (0.35 + 0.65 * saturate(dot(N, V)));
                    float3 toL = _CineLantern.xyz - i.w; float d2 = dot(toL, toL); col += (albedo * 1.4 + f0) * _GlowColor.rgb * float3(1.22, 0.94, 0.66) * _CineLantern.w * saturate(dot(N, normalize(toL)) * 0.8 + 0.2) * occ * (24.0 / (d2 + 14.0) + 2.4 * smoothstep(0.86, 0.36, length(i.o.xz) / 4.64));      // the inner rings plainly brighten with each pulse      // on warm stone its light is almost white
                }
                else { float on = i.win.y > 0.5 ? _CineWindows.z : step(i.win.x, _CineWindows.x); col += _GlowColor.rgb * step(0.02, glow) * glow * on * _CineWindows.y * (0.6 + 0.8 * frac(i.win.x * 47.0)); }
                return float4(col, i.thin);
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

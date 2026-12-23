// Every ship and wreck in the ending films. The surface is the game's own Hull_float. Each hull carries its own lamps, so a fleet can go dark ship by ship.
Shader "Aetherdrift/Cinematic/Fleet"
{
    Properties { _DetailNormal ("Detail normal", 2D) = "bump" {} _DetailMask ("Detail mask", 2D) = "white" {} _Micro ("Micro", 2D) = "grey" {} _HullColor ("Hull", Color) = (0.03,0.03,0.035,1) _TrimColor ("Trim", Color) = (0.3,0.2,0.1,1) _PaintColor ("Paint", Color) = (0.3,0.3,0.3,1) [HDR] _GlowColor ("Windows", Color) = (3,1.6,0.6,1) _DetailScale ("Detail scale", Float) = 0.5 _Gloss ("Gloss", Float) = 1 _Lamp ("Lantern", Float) = 0 _Side ("Cull", Float) = 2
        _Lit ("Windows lit", Range(0, 1)) = 0 _Lights ("Window brightness", Float) = 1 _Throat ("Engines", Float) = 0 _Heat ("Heat", Float) = 1 _DecksA ("Decks 1-4", Vector) = (1,1,1,1) _DecksB ("Decks 5-6", Vector) = (1,1,0,0) _Decked ("Has decks", Float) = 0
        _Near ("A lamp of its own", Vector) = (0,0,0,1) [HDR] _NearColor ("Its colour", Color) = (0,0,0,0) _Wake ("Ring lit up to", Float) = 1 _Cut ("Ring failed: where, how wide, how far", Vector) = (0,0,0,0) _Glow ("Ring", Float) = 0 _One ("One window: where, how near", Vector) = (0,0,0,0) _OneLit ("How lit it is", Float) = 0 _Take ("Share of the scene lamp it takes", Float) = 1 _Shade ("Held in shadow", Float) = 1 _Kin ("Light from the others", Vector) = (0,1,0,0.4) [HDR] _KinColor ("Its colour", Color) = (0,0,0,0) _Base ("How pale the plates are", Float) = 1 _Band ("Light the decks throw on her side", Float) = 0 _Thru ("Cloth the sun shines through", Float) = 0 _OneColor ("One window", Vector) = (1,0.5,0.17,0) _Thin ("How much of it is still there", Float) = 1 }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" "RenderType" = "Opaque" }
        HLSLINCLUDE
        #include "CinematicEnding.hlsl"
        CBUFFER_START(UnityPerMaterial) float4 _HullColor, _TrimColor, _PaintColor, _GlowColor, _DetailNormal_TexelSize, _DetailMask_TexelSize, _Micro_TexelSize; float4 _DecksA, _DecksB, _Near, _NearColor, _Cut, _One; float _DetailScale, _Gloss, _Lamp, _Lit, _Lights, _Throat, _Heat, _Decked, _Wake, _Glow, _OneLit, _Take, _Shade, _Thru, _Base, _Band; float4 _Kin, _KinColor, _OneColor; float _Thin; CBUFFER_END
        ENDHLSL
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            AlphaToMask On Cull [_Side]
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
            float _EndShape;        // how far the second source is only a rim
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
                float metal, smooth, occ;
                Hull_float(i.o, i.w, TransformObjectToWorldNormal(i.no), V, float4(i.baked.rgb, 0), i.uv, i.extra, UnityBuildTexture2DStructNoScale(_DetailNormal), UnityBuildTexture2DStructNoScale(_DetailMask), UnityBuildTexture2DStructNoScale(_Micro),
                    _HullColor.rgb, _TrimColor.rgb, _PaintColor.rgb, 0, 0, 4.5, _DetailScale, _Gloss, base, N, metal, smooth, unused, occ);
                float ao = i.baked.r, glow = i.baked.a, rough = max(1.0 - smooth, lerp(0.12, 0.34, _EndShape));
                // Small in the frame, plating and thin bright rims are finer than a pixel and fall apart into loose points: they give way to her plain shape.
                float grain = i.pos.w * 2.0 / max(abs(UNITY_MATRIX_P[1][1]) * _ScreenParams.y, 1.0), small = _EndShape > 0.0 && _Lamp < 0.5 ? smoothstep(0.008, 0.030, grain) : 0.0;
                float3 G = normalize(TransformObjectToWorldNormal(i.no)); float bend = saturate(length(fwidth(G)) * 1.4) * step(0.001, _EndShape); N = normalize(lerp(N, G, small)); rough = max(rough, lerp(0.0, 0.75, max(small, bend * 0.8)));
                base *= _Base; float3 albedo = base * (1.0 - metal), f0 = lerp(0.04, base, metal);
                if (_Lamp > 0.5 && glow > 0.02) { float live = lerp(0.03, 1.0, saturate(_Glow * 4.0)); albedo *= live; f0 *= live; }      // the glass of a dead lamp does not catch the Sun

                Light k = GetMainLight(TransformWorldToShadowCoord(i.w));
                float3 col = Lit(N, V, _CineSun.xyz, albedo, f0, rough) * _CineSunColor.rgb * k.shadowAttenuation * lerp(0.4, 1.0, occ) * EndSunlit(i.w);
                // A broad second source: earthlight, or the glow of what is left.
                float w = _CineFill.w; float wrap = saturate((dot(N, _CineFill.xyz) + w) / (1.0 + w));
                float fres = pow(1.0 - saturate(dot(N, V)), 4.5);
                float edge = lerp(1.0, smoothstep(0.45, 1.0, 1.0 - saturate(dot(N, V))), _EndShape);
                col += _CineFillColor.rgb * occ * edge * (albedo * wrap + f0 * wrap * 0.6 + fres * wrap * saturate(dot(_CineFill.xyz, -V) * 0.5 + 0.6) * 0.30 * ao);
                col += _CineAmbient.rgb * occ * (albedo + f0) * (0.65 + 0.35 * N.y) + _CineAmbient.rgb * fres * 0.06 * ao;
                // Where the ship is only a shape, her upper works keep a thin edge of earthlight: the spire has to stand against black sky.
                float shape1 = _EndShape * step(_EndShape, 1.5); if (shape1 > 0.0) col += _CineFillColor.rgb * shape1 * ao * smoothstep(1.2, 2.6, i.o.y) * (1.0 - 0.75 * bend) * pow(1.0 - saturate(abs(dot(TransformObjectToWorldNormal(i.no), V))), 2.5) * smoothstep(-0.25, 0.6, dot(TransformObjectToWorldNormal(i.no), _CineFill.xyz)) * 0.26;
                // One lamp somewhere in the scene, and one this hull carries.
                col += albedo * _Thru * _CineSunColor.rgb * EndSunlit(i.w) * saturate(-dot(N, _CineSun.xyz) * 0.8 + 0.2) * lerp(0.5, 1.0, occ);
                // What the ships near her throw on her: a wide soft light from their side.
                float kin = saturate((dot(N, _Kin.xyz) + _Kin.w) / (1.0 + _Kin.w)); col += _KinColor.rgb * pow(max(_Heat, 1e-3), float3(1.0, 2.4, 4.0)) * kin * kin * occ * lerp(0.45, 1.0, ao) * (albedo + f0 * 0.5);
                float3 toL = _EndLamp.xyz - i.w; float d2 = dot(toL, toL); toL /= sqrt(max(d2, 1e-6)); float reach = saturate(dot(N, toL) * 0.85 + 0.15);
                col += _EndLampColor.rgb * _EndLamp.w * _Take * occ * (Lit(N, V, toL, albedo, f0, max(rough, 0.3)) * 0.8 + (albedo + f0 * 0.5) * reach * 0.4) / (d2 + _EndLampColor.w);
                float3 near1 = TransformObjectToWorld(_Near.xyz) - i.w; float n2 = dot(near1, near1); float scale1 = length(TransformObjectToWorldDir(float3(1, 0, 0), false)), nr = _Near.w * scale1;
                col += _NearColor.rgb * pow(max(_Heat, 1e-3), float3(1.0, 2.4, 4.0)) * occ * (albedo + f0 * 0.6) * saturate(dot(N, near1 / sqrt(max(n2, 1e-6))) * 0.8 + 0.2) * nr * nr / (n2 + nr * nr * 0.15);
                if (_Lamp > 0.5)
                {
                    // The ring: its lamps wake one after another round it, and a run of them can fail.
                    float g = step(0.02, glow) * glow, off = length(i.o - i.lens.xyz) / max(i.lens.w, 1e-4), turn1 = atan2(i.lens.z, i.lens.x) * 0.31830989 + 0.5, r1 = frac(i.win.x * 47.0);
                    float on = smoothstep(0.0, 0.03, _Wake * 1.05 - turn1 - (r1 - 0.5) * 0.05) * (1.0 - _Cut.z * smoothstep(0.02, -0.02, abs(turn1 - _Cut.x) - _Cut.y + (r1 - 0.5) * 0.06));
                    float3 hot = pow(max(_Heat, 1e-3), float3(1.0, 2.4, 4.0)); col += hot * _GlowColor.rgb * g * _Glow * on * (0.85 + 0.3 * r1) * (0.05 + 9.0 * exp(-off * off * 26.0) + 0.55 * exp(-off * 3.6)) * (0.35 + 0.65 * saturate(dot(N, V)));
                    float a1 = atan2(i.o.z, i.o.x) * 0.31830989 + 0.5, lit1 = smoothstep(-0.02, 0.06, _Wake * 1.05 - a1) * (1.0 - _Cut.z * smoothstep(0.05, -0.05, abs(a1 - _Cut.x) - _Cut.y)) * smoothstep(1.4, 0.0, abs(length(i.o.xz) - 4.3)) * step(-0.05, a1) * step(a1, 1.05);
                    col += hot * (albedo * 1.3 + f0) * _GlowColor.rgb * _Glow * lit1 * occ * 0.22;      // the ring's own ironwork, lit by the lamps beside it
                }
                else
                {
                    float r1 = frac(i.win.x * 47.0), on; int deck = clamp((int)floor((4.9 - i.o.z + (r1 - 0.5) * 0.4) / 1.55), 0, 5);
                    if (i.win.y > 0.5) on = _Throat; else { on = smoothstep(i.win.x, i.win.x + 0.025, _Lit * 1.03); if (_Decked > 0.5) on *= deck < 4 ? _DecksA[deck] : _DecksB[deck - 4]; on *= _Lights; if (_One.w > 0.0) col += _OneColor.rgb * _OneLit * step(distance(i.o, _One.xyz), _One.w) * step(0.02, glow); }
                    if (_Band > 0.0)
                    {
                        float place = (4.9 - i.o.z) / 1.55; int b1 = clamp((int)floor(place), 0, 5); float lit2 = b1 < 4 ? _DecksA[b1] : _DecksB[b1 - 4], in1 = frac(place);
                        col += (albedo + f0 * 0.6) * float3(1.0, 0.56, 0.24) * _Band * lit2 * smoothstep(0.0, 0.16, in1) * smoothstep(1.0, 0.84, in1) * exp(-pow(max(0.0, abs(i.o.y - 0.15) - 0.15) * 2.2, 2.0)) * occ;
                    }
                    col += _GlowColor.rgb * pow(max(_Heat, 1e-3), float3(1.0, 2.4, 4.0)) * step(0.02, glow) * glow * on * (0.6 + 0.8 * r1);
                }
                return float4(col * _Shade, i.thin * _Thin);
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

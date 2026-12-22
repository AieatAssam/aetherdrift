// Moons and giants. _Kind 0: airless and cratered. 1: ice (Triton). 2: thick haze (Titan). 3: banded giant (Saturn). 4: ice giant (Neptune). 5: rings.
Shader "Aetherdrift/Cinematic/Body"
{
    Properties { _Moon ("Craters", 2D) = "grey" {} _Rock ("Rock", 2D) = "grey" {} _Kind ("Kind", Float) = 0 _Color ("Colour", Color) = (1,1,1,1) _Relief ("Relief", Float) = 1 _Detail ("Detail", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _Src ("Src", Float) = 1 [Enum(UnityEngine.Rendering.BlendMode)] _Dst ("Dst", Float) = 0 _Z ("ZWrite", Float) = 1 _Cull ("Cull", Float) = 2 }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend [_Src] [_Dst] ZWrite [_Z] Cull [_Cull]
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #include "CinematicCommon.hlsl"
            TEXTURE2D(_Moon); SAMPLER(sampler_Moon); TEXTURE2D(_Rock); SAMPLER(sampler_Rock);
            CBUFFER_START(UnityPerMaterial) float _Kind, _Relief, _Detail, _Src, _Dst, _Z, _Cull; float4 _Color; CBUFFER_END
            float4 _CineGiant;   // xyz centre, w radius: casts its shadow on the rings
            struct A { float3 p : POSITION; float2 uv : TEXCOORD0; };
            struct V { float4 pos : SV_POSITION; float3 d : TEXCOORD0; float3 w : TEXCOORD1; float2 uv : TEXCOORD2; };
            V vert(A v) { V o; o.d = v.p; o.uv = v.uv; o.w = TransformObjectToWorld(v.p); o.pos = TransformWorldToHClip(o.w); return o; }

            float3 Slope(float3 d, float3 dg, float2 uv, float2 dx, float2 dy) { float3 t = SAMPLE_TEXTURE2D_GRAD(_Moon, sampler_Moon, uv, dx, dy).rgb; return float3((t.rg - 0.5) / 0.6, t.b); }
            float4 frag(V i) : SV_Target
            {
                float3 V = normalize(_WorldSpaceCameraPos - i.w), L = _CineSun.xyz;
                if (_Kind > 4.5)
                {
                    float r = i.uv.x; float fw = max(fwidth(r), 1e-4); float n = SAMPLE_TEXTURE2D_GRAD(_Rock, sampler_Rock, float2(r * 1.3, 0.13), float2(fw * 1.3, 0), 0.0).r * 0.55 + SAMPLE_TEXTURE2D_GRAD(_Rock, sampler_Rock, float2(r * 5.0, 0.7), float2(fw * 5.0, 0), 0.0).a * 0.6;
                    float gaps = lerp(1.0, smoothstep(0.012 - fw, 0.024 + fw, abs(r - 0.66)), saturate(0.036 / fw)) * lerp(1.0, smoothstep(0.004 - fw, 0.010 + fw, abs(r - 0.93)), saturate(0.010 / fw)) * smoothstep(0.0, 0.12, r) * smoothstep(1.0, 0.985 - fw * 1.5, r) * lerp(0.35, 1.0, smoothstep(0.18, 0.24, r));
                    float3 q = i.w - _CineGiant.xyz; float along = dot(q, L), miss = length(q - L * along); float lit = along > 0.0 ? 1.0 : lerp(0.10, 1.0, smoothstep(_CineGiant.w * 0.90, _CineGiant.w * 1.06, miss));     // never quite black: the ring must still read as one ring
                    float a = saturate(n * n * 1.7) * gaps * 0.92; return float4(_Color.rgb * _CineSunColor.rgb * n * lit * 0.75 * a, a);
                }
                float3 d = normalize(i.d), N = TransformObjectToWorldDir(d); float3 col; float nl = dot(N, L), nv = saturate(dot(N, V));
                if (_Kind < 1.5)
                {
                    float2 uv, dx, dy; CineMap(d, uv, dx, dy); float3 s = Slope(d, d, uv, dx, dy);
                    float4 f = CineTri(TEXTURE2D_ARGS(_Rock, sampler_Rock), d * 4.0 * _Detail, d), g = CineTri(TEXTURE2D_ARGS(_Rock, sampler_Rock), d * 17.0 * _Detail, d);
                    float3 e = normalize(cross(d, float3(0, 1, 0)) + 1e-5), no = cross(e, d);
                    // Finer craters, from the same map turned aside and shrunk.
                    float3 d2 = normalize(float3(d.z, d.x, d.y)); float2 u2, x2, y2; CineMap(d2, u2, x2, y2); u2 = u2 * 5.0; float2 s2 = (SAMPLE_TEXTURE2D_GRAD(_Moon, sampler_Moon, u2, x2 * 5.0, y2 * 5.0).rg - 0.5) / 0.6;
                    float2 sl = (s.xy * 1.4 + s2 * 0.42 * saturate(1.3 - abs(d2.y) * 1.3)) * _Relief + (g.rg - 0.5) * 0.35 * _Relief;
                    if (_Kind > 0.5) sl = (g.gb - 0.55) * 0.55 + (f.rb - 0.5) * 0.5 + s.xy * 0.25;
                    sl *= lerp(0.12, 1.0, smoothstep(0.02, 0.38, nv));     // seen edge-on, relief is finer than a pixel
                    float3 n = normalize(d - e * sl.x - no * sl.y); n = TransformObjectToWorldDir(n);
                    float3 al = _Color.rgb * (_Kind > 0.5 ? 0.55 + 0.5 * f.r + 0.25 * g.g - 0.5 * exp(-f.b * 14.0) * f.a : s.z * 1.15 + (g.r - 0.5) * 0.18);
                    float dl = saturate(dot(n, L)); float seeliger = dl / (dl + max(nv, 0.05)) * 1.5;      // the flat brightness of real dust
                    col = al * _CineSunColor.rgb * lerp(dl, seeliger, 0.5) * smoothstep(-0.02, 0.06, nl);
                    float w = _CineFill.w; col += al * _CineFillColor.rgb * saturate((dot(n, _CineFill.xyz) + w) / (1.0 + w));
                    col += al * _CineAmbient.rgb;
                    if (_Kind > 0.5) col += float3(0.10, 0.22, 0.40) * _CineSunColor.rgb * pow(1.0 - nv, 7.0) * smoothstep(-0.2, 0.4, nl) * 0.20;
                }
                else if (_Kind < 2.5)
                {
                    // No ground to see: an even haze, a shade darker at the poles, its night coming on slowly.
                    float n = CineTri(TEXTURE2D_ARGS(_Rock, sampler_Rock), d * float3(0.35, 1.5, 0.35), d).r - 0.5, lat = d.y + n * 0.05; float band = 1.0 + 0.05 * sin(lat * 8.0 + 0.6) + 0.05 * n - 0.24 * smoothstep(0.30, 0.80, lat) - 0.06 * smoothstep(-0.3, -0.8, lat);
                    float soft = CineTri(TEXTURE2D_ARGS(_Rock, sampler_Rock), d * float3(0.9, 3.2, 0.9) + n * 0.2, d).r - 0.5, day = pow(saturate((nl + 0.17 + n * 0.05 + soft * 0.025) / 1.12), 1.75); day = day * (1.0 + 0.08 * n + 0.035 * soft) / (0.92 + 0.08 * day); float3 tone = lerp(_Color.rgb * float3(1.0, 0.72, 0.46), _Color.rgb, smoothstep(0.0, 0.55, day)); tone = lerp(tone, tone * float3(0.92, 0.86, 0.80), pow(1.0 - nv, 3.0));
                    col = tone * band * _CineSunColor.rgb * day * 0.27;
                    float spot = frac(52.9829189 * frac(dot(floor(i.pos.xy), float2(0.06711056, 0.00583715)))) - 0.5; col *= 1.0 + spot * 0.028; col = max(0.0, col + spot * 0.0012);      // the long ramp would show its steps
                }
                else
                {
                    float w = CineTri(TEXTURE2D_ARGS(_Rock, sampler_Rock), d * float3(1.0, 3.0, 1.0), d).r - 0.5; float y = d.y + w * 0.012;
                    float b = SAMPLE_TEXTURE2D(_Rock, sampler_Rock, float2(0.31, y * 0.9)).r * 0.6 + SAMPLE_TEXTURE2D(_Rock, sampler_Rock, float2(0.77, y * 3.1)).r * 0.4;
                    float3 c = _Kind < 3.5 ? lerp(float3(0.66, 0.58, 0.46), float3(0.88, 0.82, 0.70), b) : lerp(float3(0.025, 0.09, 0.34), float3(0.08, 0.25, 0.62), b) + smoothstep(0.78, 0.95, CineTri(TEXTURE2D_ARGS(_Rock, sampler_Rock), d * float3(0.7, 9.0, 0.7), d).g) * 0.20;
                    float day = smoothstep(-0.05, 0.9, nl);
                    if (_Kind < 3.5)
                    {
                        day = smoothstep(-0.03, 1.0, nl) * 0.44;
                        // The rings' own shadow, a thin dark band on the side away from the Sun.
                        float3 up = normalize(TransformObjectToWorldDir(float3(0, 1, 0))), q = (i.w - _CineGiant.xyz) / _CineGiant.w; float k = -dot(q, up) / dot(L, up); float at = length(q + L * k), inR = saturate((at - 1.24) / 1.03);
                        float band = k > 0.0 && at > 1.24 && at < 2.27 ? smoothstep(0.0, 0.12, inR) * smoothstep(1.0, 0.95, inR) * (0.35 + 0.6 * SAMPLE_TEXTURE2D_LOD(_Rock, sampler_Rock, float2(inR * 1.3, 0.13), 2).r) : 0.0; day *= 1.0 - 0.8 * band;
                    }
                    col = c * _Color.rgb * _CineSunColor.rgb * day * (0.35 + 0.65 * sqrt(nv)) * lerp(0.85, 1.1, w + 0.5);
                    col += c * _CineSunColor.rgb * pow(1.0 - nv, 4.0) * smoothstep(-0.25, 0.25, nl) * 0.10; if (_Kind < 3.5) col += c * _CineSunColor.rgb * 0.0045 * (0.4 + 0.6 * nv);     // the rings light its night a little
                }
                return float4(col, 1);
            }
            ENDHLSL
        }
    }
}

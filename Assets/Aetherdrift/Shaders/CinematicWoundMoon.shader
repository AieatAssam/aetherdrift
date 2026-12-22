// The Moon six years on. Craters from the same map as before; where a piece is missing, raw rock.
Shader "Aetherdrift/Cinematic/WoundMoon"
{
    Properties { _Moon ("Craters", 2D) = "grey" {} _Rock ("Rock", 2D) = "grey" {} _Color ("Colour", Color) = (0.42,0.42,0.43,1) _Relief ("Relief", Float) = 1 _Share ("Share of the second light", Float) = 0.5 _Night ("The Sun is behind it", Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #include "CinematicEnding.hlsl"
            TEXTURE2D(_Moon); SAMPLER(sampler_Moon); TEXTURE2D(_Rock); SAMPLER(sampler_Rock);
            CBUFFER_START(UnityPerMaterial) float4 _Color; float _Relief, _Share, _Night; CBUFFER_END
            struct A { float3 p : POSITION; float3 n : NORMAL; };
            struct V { float4 pos : SV_POSITION; float3 d : TEXCOORD0; float3 w : TEXCOORD1; float3 n : TEXCOORD2; };
            V vert(A v) { V o; o.d = v.p; o.n = v.n; o.w = TransformObjectToWorld(v.p); o.pos = TransformWorldToHClip(o.w); return o; }
            float4 frag(V i) : SV_Target
            {
                float3 V = normalize(_WorldSpaceCameraPos - i.w), L = _CineSun.xyz, d = normalize(i.d), base = normalize(i.n); float deep = saturate((1.0 - length(i.d)) * 60.0), nv = saturate(dot(TransformObjectToWorldDir(base), V));
                float2 uv, dx, dy; CineMap(d, uv, dx, dy); float3 t = SAMPLE_TEXTURE2D_GRAD(_Moon, sampler_Moon, uv, dx, dy).rgb; float2 s = (t.rg - 0.5) / 0.6;
                float4 f = CineTri(TEXTURE2D_ARGS(_Rock, sampler_Rock), i.d * 5.0, base), g = CineTri(TEXTURE2D_ARGS(_Rock, sampler_Rock), i.d * 19.0, base);
                float3 e = normalize(cross(base, float3(0, 1, 0)) + 1e-5), no = cross(e, base); float2 sl = lerp(s * 1.4 + (g.rg - 0.5) * 0.35, (f.rg - 0.5) * 1.5 + (g.rg - 0.5) * 1.0, deep) * _Relief * lerp(0.12, 1.0, smoothstep(0.02, 0.38, nv));
                float3 n = TransformObjectToWorldDir(normalize(base - e * sl.x - no * sl.y)); float3 al = _Color.rgb * lerp(t.z * 1.15 + (g.r - 0.5) * 0.18, 0.40 + 0.5 * f.r + 0.25 * g.g, deep);
                float dl = saturate(dot(n, L)), nl = dot(TransformObjectToWorldDir(base), L), seeliger = dl / (dl + max(nv, 0.05)) * 1.5; float outer = dot(TransformObjectToWorldDir(d), L);
                float3 col = al * _CineSunColor.rgb * lerp(dl, seeliger, 0.5) * smoothstep(-0.02, 0.06, nl) * lerp(1.0, smoothstep(-0.25, 0.1, outer), deep) * (1.0 - _Night);
                col += _CineSunColor.rgb * _Night * 0.22 * pow(1.0 - nv, 9.0) * smoothstep(0.1, 0.95, nl) * (1.0 - deep);
                col += al * _CineFillColor.rgb * _Share * saturate((dot(n, _CineFill.xyz) + 0.3) / 1.3) + al * _CineAmbient.rgb; return float4(col, 1);
            }
            ENDHLSL
        }
    }
}

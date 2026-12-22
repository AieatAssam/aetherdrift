// Rubble circling in the debris arc, closed-form in time.
Shader "Aetherdrift/Cinematic/Shard"
{
    Properties { _Rock ("Rock", 2D) = "grey" {} }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" "RenderType" = "Opaque" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #include "CinematicCommon.hlsl"
            TEXTURE2D(_Rock); SAMPLER(sampler_Rock);
            // home: xyz start (unit sphere) or ring place, w random. vel: xyz drift, w delay or angular speed
            struct A { float3 p : POSITION; float3 n : NORMAL; float4 home : TEXCOORD0; float4 vel : TEXCOORD1; };
            struct V { float4 pos : SV_POSITION; float3 n : TEXCOORD0; float3 local : TEXCOORD1; float3 world : TEXCOORD2; };
            V vert(A v)
            {
                V o; float3 axis = CineAxis(float3(0, 1, 0), v.home.w), at; float spin = 0.25 + frac(v.home.w * 37.0);
                at = CineRotate(v.home.xyz, float3(0, 1, 0), v.vel.w * _CineTime); spin *= _CineTime * 0.35;
                axis = normalize(axis + float3(0.2, frac(v.home.w * 71.0) - 0.5, 0.1));
                float3 q = CineRotate(v.p, axis, spin + v.home.w * 6.28) * 1.6;
                o.local = v.p; o.world = TransformObjectToWorld(at + q); o.pos = TransformWorldToHClip(o.world);
                o.n = TransformObjectToWorldDir(CineRotate(v.n, axis, spin + v.home.w * 6.28)); return o;
            }
            float4 frag(V i) : SV_Target
            {
                float3 N = normalize(i.n); float4 r = SAMPLE_TEXTURE2D(_Rock, sampler_Rock, i.local.xy * 9.0 + i.local.z * 5.0);
                float3 toC = _CineEarth.xyz - i.world; float dc = length(toC) / _CineEarth.w; toC = normalize(toC);
                float3 rock = float3(0.085, 0.070, 0.060) * (0.4 + r.g);
                // Earth's shadow falls across its own ring.
                float along = dot(-toC, _CineSun.xyz) * dc, miss = sqrt(max(0.0, dc * dc - along * along)); float lit = along > 0.0 ? 1.0 : smoothstep(0.92, 1.06, miss);
                float3 col = rock * _CineSunColor.rgb * saturate(dot(N, _CineSun.xyz)) * lit * 3.0;
                return float4(col, 1);
            }
            ENDHLSL
        }
    }
}

// The Milky Way over the Harbour. Goes out and comes back with the stars.
Shader "Aetherdrift/Cinematic/EndSky"
{
    Properties { [NoScaleOffset] _GFront ("Galaxy front", 2D) = "black" {} [NoScaleOffset] _GBack ("Galaxy back", 2D) = "black" {} [NoScaleOffset] _GLeft ("Galaxy left", 2D) = "black" {} [NoScaleOffset] _GRight ("Galaxy right", 2D) = "black" {} [NoScaleOffset] _GUp ("Galaxy up", 2D) = "black" {} [NoScaleOffset] _GDown ("Galaxy down", 2D) = "black" {} }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #include "CinematicEnding.hlsl"
            SAMPLER(sampler_GFront); TEXTURE2D(_GFront); TEXTURE2D(_GBack); TEXTURE2D(_GLeft); TEXTURE2D(_GRight); TEXTURE2D(_GUp); TEXTURE2D(_GDown);
            #define FACE(t) SAMPLE_TEXTURE2D_LOD(t, sampler_GFront, uv, 0).rgb
            float3 Galaxy(float3 d)
            {
                float3 a = abs(d); float2 uv; int s;
                if (a.z >= a.x && a.z >= a.y) { s = d.z > 0.0 ? 0 : 1; uv = float2(d.z > 0.0 ? d.x : -d.x, d.y) / a.z; }
                else if (a.x >= a.y) { s = d.x > 0.0 ? 2 : 3; uv = float2(d.x > 0.0 ? -d.z : d.z, d.y) / a.x; }
                else { s = d.y > 0.0 ? 4 : 5; uv = float2(d.x, d.y > 0.0 ? -d.z : d.z) / a.y; }
                uv = uv * 0.5 + 0.5;
                [branch] if (s == 0) return FACE(_GFront); [branch] if (s == 1) return FACE(_GBack); [branch] if (s == 2) return FACE(_GLeft); [branch] if (s == 3) return FACE(_GRight); [branch] if (s == 4) return FACE(_GUp); return FACE(_GDown);
            }
            float4 _EndRich;      // xyz where the galaxy is brightest, w how much depth it gets: dark lanes darker, that one region brighter
            // A dark knot with light on every side of it would read as something hanging there. It is filled; open lanes stay.
            float3 Filled(float3 g)
            {
                float3 c = Galaxy(g), low = 1e3, u = normalize(cross(g, abs(g.y) < 0.9 ? float3(0, 1, 0) : float3(1, 0, 0))), w = cross(g, u);
                UNITY_LOOP for (int k = 0; k < 8; k++) { float a = k * 0.7853982; low = min(low, Galaxy(normalize(g + (u * cos(a) + w * sin(a)) * 0.075))); }
                return max(c, low * 0.95);
            }
            float _EndKnots; float3 Pick(float3 g) { [branch] if (_EndKnots > 0.5) return Filled(g); return Galaxy(g); }
            float4 _EndMend;      // xyz a direction, w 1: one spot of the galaxy painted over with what surrounds it, because its shape said too much
            struct V { float4 pos : SV_POSITION; float3 d : TEXCOORD0; };
            V vert(float4 p : POSITION) { V o; o.pos = TransformObjectToHClip(p.xyz); o.d = p.xyz; return o; }
            float4 frag(V i) : SV_Target
            {
                float3 d = normalize(i.d); float mend = _EndMend.w * smoothstep(0.085, 0.045, length(d - _EndMend.xyz)); float3 g = _CineRow0.xyz * d.x + _CineRow1.xyz * d.y + _CineRow2.xyz * d.z, col = 0;
                if (_CineSky.x > 0.0) col = Pick(float3(dot(float3(-0.20291, 0.58361, -0.78627), g), dot(float3(0.28657, 0.80321, 0.52223), g), dot(float3(0.93632, -0.11936, -0.33023), g))) * 2.2 * _CineSky.x * EndSeen(d, 0.16);
                [branch] if (mend > 0.0)
                {
                    float3 sum = 0, c0 = normalize(_EndMend.xyz), u0 = normalize(cross(c0, float3(0, 1, 0))), w0 = cross(c0, u0);
                    UNITY_LOOP for (int k = 0; k < 10; k++) { float a = k * 0.6283185; float3 e = normalize(d + (u0 * cos(a) + w0 * sin(a)) * 0.115), h = _CineRow0.xyz * e.x + _CineRow1.xyz * e.y + _CineRow2.xyz * e.z; sum += Galaxy(float3(dot(float3(-0.20291, 0.58361, -0.78627), h), dot(float3(0.28657, 0.80321, 0.52223), h), dot(float3(0.93632, -0.11936, -0.33023), h))); }
                    col = lerp(col, sum * 0.22 * _CineSky.x * EndSeen(d, 0.16), mend);
                }
                if (_EndRich.w > 0.0) { float l = dot(col, 0.333) / max(2.2 * _CineSky.x * 0.08, 1e-4); col *= pow(clamp(l, 0.03, 3.0), 0.6 * _EndRich.w) * lerp(1.0, 0.45 + 2.4 * exp((dot(d, _EndRich.xyz) - 1.0) * 14.0), _EndRich.w); }
                return float4(col + (CineDither(i.pos.xy) - 0.5) * 0.0006, 1);
            }
            ENDHLSL
        }
    }
}

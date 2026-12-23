// Backdrop, from the game's own skies: the Milky Way of the last chapter behind Earth, and the emerald gas the game opens on for the last shot.
Shader "Aetherdrift/Cinematic/Sky"
{
    Properties { [NoScaleOffset] _GFront ("Galaxy front", 2D) = "black" {} [NoScaleOffset] _GBack ("Galaxy back", 2D) = "black" {} [NoScaleOffset] _GLeft ("Galaxy left", 2D) = "black" {} [NoScaleOffset] _GRight ("Galaxy right", 2D) = "black" {} [NoScaleOffset] _GUp ("Galaxy up", 2D) = "black" {} [NoScaleOffset] _GDown ("Galaxy down", 2D) = "black" {} [NoScaleOffset] _NFront ("Gas front", 2D) = "black" {} [NoScaleOffset] _NBack ("Gas back", 2D) = "black" {} [NoScaleOffset] _NLeft ("Gas left", 2D) = "black" {} [NoScaleOffset] _NRight ("Gas right", 2D) = "black" {} [NoScaleOffset] _NUp ("Gas up", 2D) = "black" {} [NoScaleOffset] _NDown ("Gas down", 2D) = "black" {} _Rock ("Rock", 2D) = "grey" {} }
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
            #include "CinematicCommon.hlsl"
            SAMPLER(sampler_GFront); TEXTURE2D(_GFront); TEXTURE2D(_GBack); TEXTURE2D(_GLeft); TEXTURE2D(_GRight); TEXTURE2D(_GUp); TEXTURE2D(_GDown); TEXTURE2D(_NFront); TEXTURE2D(_NBack); TEXTURE2D(_NLeft); TEXTURE2D(_NRight); TEXTURE2D(_NUp); TEXTURE2D(_NDown); TEXTURE2D(_Rock); SAMPLER(sampler_Rock);
            // The six sides, laid out as Unity's own six-sided skybox does.
            #define FACE(t) SAMPLE_TEXTURE2D_LOD(t, sampler_GFront, uv, 0).rgb
            int Side(float3 d, out float2 uv)
            {
                float3 a = abs(d); int side;
                if (a.z >= a.x && a.z >= a.y) { side = d.z > 0.0 ? 0 : 1; uv = float2(d.z > 0.0 ? d.x : -d.x, d.y) / a.z; }
                else if (a.x >= a.y) { side = d.x > 0.0 ? 2 : 3; uv = float2(d.x > 0.0 ? -d.z : d.z, d.y) / a.x; }
                else { side = d.y > 0.0 ? 4 : 5; uv = float2(d.x, d.y > 0.0 ? -d.z : d.z) / a.y; }
                uv = uv * 0.5 + 0.5; return side;
            }
            // One way out of each: with a return per face, some faces can come out black (see CinematicEndSky).
            float3 Galaxy(float3 d) { float2 uv; int s = Side(d, uv); float3 c; [branch] if (s == 0) c = FACE(_GFront); else [branch] if (s == 1) c = FACE(_GBack); else [branch] if (s == 2) c = FACE(_GLeft); else [branch] if (s == 3) c = FACE(_GRight); else [branch] if (s == 4) c = FACE(_GUp); else c = FACE(_GDown); return c; }
            float3 Gas(float3 d) { float2 uv; int s = Side(d, uv); float3 c; [branch] if (s == 0) c = FACE(_NFront); else [branch] if (s == 1) c = FACE(_NBack); else [branch] if (s == 2) c = FACE(_NLeft); else [branch] if (s == 3) c = FACE(_NRight); else [branch] if (s == 4) c = FACE(_NUp); else c = FACE(_NDown); return c; }
            struct V { float4 pos : SV_POSITION; float3 d : TEXCOORD0; };
            V vert(float4 p : POSITION) { V o; o.pos = TransformObjectToHClip(p.xyz); o.d = p.xyz; return o; }
            float4 frag(V i) : SV_Target
            {
                float3 d = normalize(i.d), col = 0;
                if (_CineSky.x > 0.0)
                {
                    float3 g = _CineRow0.xyz * d.x + _CineRow1.xyz * d.y + _CineRow2.xyz * d.z;     // back to the galaxy's frame
                    // Turned so its band lies where the prologue's stars crowd.
                    float3 c = Galaxy(float3(dot(float3(-0.20291, 0.58361, -0.78627), g), dot(float3(0.28657, 0.80321, 0.52223), g), dot(float3(0.93632, -0.11936, -0.33023), g))) * 2.2;
                    float hush = 1.0;
                    if (_CineSky.z > 0.0) { float when = (_CineSweep.w - asin(clamp(dot(d, _CineSweep.xyz), -1.0, 1.0))) / 1.12 + (CineTri(TEXTURE2D_ARGS(_Rock, sampler_Rock), g * 0.35, g).r - 0.5) * 0.22; hush = 1.0 - 0.985 * smoothstep(-0.10, 0.16, _CineSky.z - when); }
                    col += c * _CineSky.x * hush;
                }
                if (_CineSky.y > 0.0) col += Gas(float3(d.x * 0.71934 - d.z * 0.69466, d.y, d.x * 0.69466 + d.z * 0.71934)) * _CineSky.y;     // turned so its star rises behind the Vesper
                return float4(col + (CineDither(i.pos.xy) - 0.5) * 0.0006, 1);
            }
            ENDHLSL
        }
    }
}

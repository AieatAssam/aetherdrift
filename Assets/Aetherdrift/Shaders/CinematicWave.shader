// The Lantern's call: a shell of light spreading at one speed, thinning as it goes.
Shader "Aetherdrift/Cinematic/Wave"
{
    Properties { [HDR] _Color ("Tint", Color) = (1,1,1,1) _Phase ("Phase", Float) = 0 _Reach ("Reach", Float) = 1 }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+15" "RenderType" = "Transparent" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Off ZWrite Off Blend One One
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #include "CinematicCommon.hlsl"
            CBUFFER_START(UnityPerMaterial) float4 _Color; float _Phase, _Reach; CBUFFER_END
            float4 _CineCall;   // three wave ages 0..1 (or below 0), w strength
            struct V { float4 pos : SV_POSITION; float3 n : TEXCOORD0; float3 w : TEXCOORD1; float age : TEXCOORD2; };
            V vert(float3 p : POSITION)
            {
                V o; float age = _Phase < 0.5 ? _CineCall.x : _Phase < 1.5 ? _CineCall.y : _CineCall.z; o.age = age; float3 d = normalize(p);
                o.w = TransformObjectToWorld(d * max(age, 0.0) * _Reach); o.n = TransformObjectToWorldDir(d); o.pos = age <= 0.0 || age >= 1.0 ? float4(2, 2, 2, 1) : TransformWorldToHClip(o.w); return o;
            }
            float4 frag(V i) : SV_Target
            {
                float3 v = normalize(_WorldSpaceCameraPos - i.w); float f = 1.0 - abs(dot(normalize(i.n), v)); float r = sqrt(saturate(1.0 - (1.0 - f) * (1.0 - f))), k = (r - 0.74) / 0.105; float rim = exp(-k * k) * 0.040;     // a soft swell inside the shell, so its outline is never an edge
                float band = 1.0;
                return float4(_Color.rgb * rim * band * _CineCall.w * pow(1.0 - i.age, 1.6) * smoothstep(0.0, 0.06, i.age), 0);
            }
            ENDHLSL
        }
    }
}

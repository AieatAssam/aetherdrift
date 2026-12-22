// Lamps on hulls and lamps strung through the dark. Each has its place in an order; the film moves two numbers along that order.
Shader "Aetherdrift/Cinematic/Lamps"
{
    Properties { _Gain ("Gain", Float) = 1 _On ("Lit up to", Float) = 1 _Off ("Out up to", Float) = 0 _Soft ("Softness", Float) = 0.02 _Heat ("Heat", Float) = 1 _Sway ("Sway", Float) = 0 _Grow ("Smallest size", Float) = 1 }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+10" "RenderType" = "Transparent" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Off ZWrite Off Blend One One
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #include "CinematicEnding.hlsl"
            CBUFFER_START(UnityPerMaterial) float _Gain, _On, _Off, _Soft, _Heat, _Sway, _Grow; CBUFFER_END
            // look: xy corner, z size, w brightness.  life: x order 0..1, z random (2.. a beacon), w smallest size in pixels at 1080p
            struct A { float3 p : POSITION; float4 tint : COLOR; float4 look : TEXCOORD0; float4 life : TEXCOORD1; };
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 c : TEXCOORD1; };
            V vert(A v)
            {
                V o; float up = _ScreenParams.y / 1080.0; if (_ScreenParams.y > _ScreenParams.x) up = _ScreenParams.x / 900.0 * 1.15;
                float px = v.life.w * up * _Grow, on = smoothstep(v.life.x, v.life.x + _Soft, _On * (1.0 + _Soft)) * (1.0 - smoothstep(v.life.x, v.life.x + _Soft, _Off * (1.0 + _Soft)));
                float bright = v.look.w * _Gain * on; float3 w = TransformObjectToWorld(v.p); w.y += _Sway * sin(_CineTime * (0.35 + frac(v.life.z) * 0.2) + v.life.x * 23.0); o.pos = TransformWorldToHClip(w);
                float size = v.look.z * length(TransformObjectToWorldDir(float3(1, 0, 0), false)), seen = size * abs(UNITY_MATRIX_P[1][1]) * _ScreenParams.y * 0.5 / max(o.pos.w, 0.01);
                bright *= saturate(seen / px * 1.6 + 0.25); px = max(px, seen);
                if (v.life.z > 2.0) bright *= 0.25 + 0.75 * pow(saturate(0.5 + 0.5 * sin(_CineTime * 2.1 + v.life.z * 11.0)), 5.0);
                px *= 3.0; o.pos.xy += v.look.xy * px * 2.0 / _ScreenParams.xy * o.pos.w; o.uv = v.look.xy * 3.0;
                o.c = v.tint.rgb * bright * pow(max(_Heat, 1e-3), float3(1.0, 2.4, 4.0)); if (bright < 0.0005 || o.pos.w < 0.02) o.pos = float4(2, 2, 2, 1);
                return o;
            }
            float4 frag(V i) : SV_Target
            {
                float r2 = dot(i.uv, i.uv); float3 white = max(i.c.r, max(i.c.g, i.c.b)) * float3(1.0, 0.96, 0.90);      // a lamp is white at its middle and coloured around it
                return float4((lerp(i.c, white, exp(-r2 * 9.0) * 0.40) * exp(-r2 * 4.2) + i.c * 0.035 * exp(-r2 * 0.75)) * smoothstep(9.0, 5.0, r2), 0);
            }
            ENDHLSL
        }
    }
}

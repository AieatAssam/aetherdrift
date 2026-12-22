// Single scattering through a thin shell, integrated along the eye ray. Drawn on a sphere just outside the air.
Shader "Aetherdrift/Cinematic/Atmosphere"
{
    Properties { _Over ("Depth test", Float) = 4  _Top ("Shell radius", Float) = 1.03 _Scale ("Scale height", Float) = 0.0062 _Tint ("Rayleigh", Color) = (0.17, 0.40, 1, 1) _Mie ("Haze", Color) = (0.12, 0.12, 0.12, 1) _Power ("Power", Float) = 1 _Glow ("Airglow", Float) = 1 _Band ("Airglow height", Float) = 0.0150 _Dawn ("Fade the twilight away from the Sun", Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-20" "RenderType" = "Transparent" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Back ZWrite Off ZTest [_Over] Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #include "CinematicCommon.hlsl"
            CBUFFER_START(UnityPerMaterial) float _Top, _Scale, _Power, _Glow, _Band, _Dawn; float4 _Tint, _Mie; CBUFFER_END
            struct V { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 centre : TEXCOORD1; float radius : TEXCOORD2; };
            V vert(float4 p : POSITION)
            {
                V o; o.world = TransformObjectToWorld(p.xyz); o.pos = TransformWorldToHClip(o.world);
                o.centre = TransformObjectToWorld(float3(0, 0, 0)); o.radius = length(TransformObjectToWorld(float3(1, 0, 0)) - o.centre) / _Top; return o;
            }
            float4 frag(V i) : SV_Target
            {
                // Everything below is in planet radii.
                float3 o = (_WorldSpaceCameraPos - i.centre) / i.radius, d = normalize(i.world - _WorldSpaceCameraPos), L = _CineSun.xyz;
                float b = dot(o, d), m2 = dot(o, o) - b * b, top = _Top * _Top - m2; if (top <= 0) discard;
                float t0 = max(0.0, -b - sqrt(top)), t1 = -b + sqrt(top), ground = 1.0 - m2;
                bool hit = ground > 0.0; if (hit) t1 = -b - sqrt(ground);
                const int N = 14; float ch = sqrt(1.5708 / _Scale); float jit = CineDither(i.pos.xy);
                float3 ray = _Tint.rgb * 0.30 * _Power / _Scale, mie = _Mie.rgb * 0.30 * _Power / _Scale, ozone = float3(0.30, 0.62, 0.02) * 0.075 * _Power / _Scale, T = 1.0, sum = 0.0; float glow = 0.0;
                float mu = dot(d, L), pr = 0.06 * (1.0 + mu * mu) * 1.0, g = 0.76, pm = 0.119 * (1.0 - g * g) * (1.0 + mu * mu) / ((2.0 + g * g) * pow(abs(1.0 + g * g - 2.0 * g * mu), 1.5));
                float tm = clamp(-b, t0, t1), span = t1 - t0;
                for (int s = 0; s < N; s++)
                {
                    // Samples crowd towards the densest point of the ray.
                    float u0 = (s + 0.0) / N, u1 = (s + 1.0) / N, u = (s + jit) / N; float x, w;
                    if (hit) { x = t1 - span * (1.0 - u) * (1.0 - u); w = span * ((1.0 - u0) * (1.0 - u0) - (1.0 - u1) * (1.0 - u1)); }
                    else { float k = u * 2.0 - 1.0, k0 = u0 * 2.0 - 1.0, k1 = u1 * 2.0 - 1.0; x = t0 + span * 0.5 * (1.0 + sign(k) * k * k); w = span * 0.5 * (sign(k1) * k1 * k1 - sign(k0) * k0 * k0); }
                    float3 p = o + d * x; float r = length(p), h = max(0.0, r - 1.0), den = exp(-h / _Scale), c = dot(p, L) / r;
                    // Chapman-like path towards the sun, and the planet's own shadow.
                                        float graze = c < 0.0 ? r * sqrt(max(0.0, 1.0 - c * c)) : 2.0, slant = 1.0 / (abs(c) + 1.0 / ch);
                    float sun = c >= 0.0 ? 1.0 : smoothstep(1.0 - _Scale * 0.7, 1.0 + _Scale * 0.9, graze);
                    float path = _Scale * (c >= 0.0 ? den * slant : max(0.0, 2.0 * ch * exp(-max(0.0, graze - 1.0) / _Scale) - den * slant));
                    float3 toSun = exp(-(ray + mie + ozone) * path);
                    float3 ext = (ray + mie) * den * w;
                    sum += T * toSun * sun * (ray * pr + mie * pm) * den * w * 1.0;
                    T *= exp(-ext);
                    
                }
                // Airglow: one thin even band floating above the limb, with a dark gap below it. Found from where the ray passes closest, so it never crawls.
                float low = sqrt(max(m2, 0.0)) - 1.0, H = _Band, W = _Band * 0.16; if (!hit) { float k = (low - H) / (low > H ? W * 0.55 : W); glow = exp(-k * k) + 0.10 * smoothstep(-H * 0.75, 0.0, low - H) * step(low, H); } else glow = 0.035;
                float air = _CineBreak.w;
                float3 side = normalize(o + d * max(0.0, -b)); float low2 = dot(side, L); if (_Dawn > 0.5)
                {
                    // Seen this fine, daylight on the limb is a blue hair; only where the Sun is about to rise does it warm.
                    float l = dot(sum, float3(0.30, 0.50, 0.20)), rise = smoothstep(0.036, 0.074, low2); sum = l * lerp(float3(0.16, 0.42, 1.10), float3(1.45, 0.62, 0.22), rise) * smoothstep(-0.13, 0.03, low2) * lerp(0.55, 1.1, rise);
                }
                float3 col = sum * _CineSunColor.rgb * 2.3 * air;
                col += float3(0.30, 0.40, 0.13) * 0.105 * glow * _Glow * air;
                float a = saturate((1.0 - dot(T, 0.333)) * 0.55) * air;
                return float4(col, a);
            }
            ENDHLSL
        }
    }
}

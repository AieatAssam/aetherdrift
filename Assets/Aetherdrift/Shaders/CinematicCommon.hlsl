// Shared by the prologue's shaders. Every animated value comes from PrologueDirector through these globals,
// so any second of the film can be drawn on its own.
#ifndef CINEMATIC_COMMON_INCLUDED
#define CINEMATIC_COMMON_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

float _CineTime;
float4 _CineSun;          // xyz towards the sun, w strength
float4 _CineSunColor;
float4 _CineFill;         // xyz towards a second soft source (earthlight, embers), w wrap
float4 _CineFillColor;
float4 _CineAmbient;
float4 _CineEarth;        // xyz centre, w radius
float4x4 _CineEarthInv;   // world direction to Earth's own frame
float4 _CineCity;         // x blackout 0..1, y brightness, z night-side fill, w cloud drift
float4 _CineBreak;        // x seconds since the first light (0 before), y above 0 once crust has lifted, z heat, w air left
float4x4 _CineSection[4]; // how each loose section of crust has moved, in Earth's frame
float4 _CineLantern;      // xyz position, w glow
float4 _CineSky;          // x galaxy, y nebula, z stars going out 0..1, w star brightness
float4 _CineSweep;        // direction the quiet comes from, w where it starts
float4 _CineRow0, _CineRow1, _CineRow2; // sky rotation

#define CINE_HASH(p) frac(sin(dot(p, float3(12.9898, 78.233, 37.719))) * 43758.5453)

float CineDither(float2 px) { return frac(52.9829189 * frac(dot(px, float2(0.06711056, 0.00583715)))); }
float3 CineRotate(float3 v, float3 axis, float a) { float s, c; sincos(a, s, c); return v * c + cross(axis, v) * s + axis * dot(axis, v) * (1.0 - c); }
float3 CineAxis(float3 d, float r) { float3 t = normalize(cross(d, abs(d.y) < 0.9 ? float3(0, 1, 0) : float3(1, 0, 0))); return CineRotate(t, d, r * 6.2831853); }

// Molten rock: ember red to gold, never white.
float3 CineHeat(float h) { h = saturate(h); return float3(4.4, 1.55, 0.27) * h * h + float3(1.0, 0.13, 0.012) * h * (1.0 - h) * 1.5; }

float4 CineTri(TEXTURE2D_PARAM(tex, smp), float3 p, float3 n)
{
    float3 w = pow(abs(n), 5.0); w /= dot(w, 1.0);
    return SAMPLE_TEXTURE2D(tex, smp, p.zy) * w.x + SAMPLE_TEXTURE2D(tex, smp, p.xz + 0.37) * w.y + SAMPLE_TEXTURE2D(tex, smp, p.xy + 0.71) * w.z;
}

// Direction to equirectangular uv with gradients that do not break at the date line.
void CineMap(float3 d, out float2 uv, out float2 dx, out float2 dy)
{
    float a = atan2(d.z, d.x) * 0.15915494, b = frac(a);
    a = a < 0.0 ? a + 1.0 : a;                        // both a and b describe the same longitude, broken in different places
    float c = frac(a + 0.5) - 0.5;
    float v = asin(clamp(d.y, -1.0, 1.0)) * 0.31830989 + 0.5;
    float2 ga = float2(ddx(b), ddy(b)), gc = float2(ddx(c), ddy(c)), gv = float2(ddx(v), ddy(v));
    float2 g = dot(abs(ga), 1.0) < dot(abs(gc), 1.0) ? ga : gc;
    uv = float2(b + 0.5, v); dx = float2(g.x, gv.x); dy = float2(g.y, gv.y);
}

// ---- The rupture -----------------------------------------------------------
#define CINE_RIFT_REACH 1.18
static const float3 CineRiftC = float3(0.78213, 0.61566, 0.09603), CineRiftE = float3(-0.12187, 0.0, 0.99255), CineRiftN = float3(-0.61107, 0.78801, -0.07503);
float2 CineRiftPlane(float3 d) { float c = clamp(dot(d, CineRiftC), -1.0, 1.0); float3 t = d - CineRiftC * c; float m = length(t); return m < 1e-6 ? 0.0 : float2(dot(t, CineRiftE), dot(t, CineRiftN)) / m * acos(c); }

// How far sunlight reaches a point outside the globe: q in globe radii from its centre.
float CineSunlit(float3 q, float soft) { float along = dot(q, _CineSun.xyz); return along > 0.0 ? 1.0 : smoothstep(1.0 - soft, 1.0 + soft, sqrt(max(0.0, dot(q, q) - along * along))); }
#endif

// Shared by the four ending films: which stars are missing, how far the Moon's shadow reaches, and one lamp that lights hulls and dust.
#ifndef CINEMATIC_ENDING_INCLUDED
#define CINEMATIC_ENDING_INCLUDED
#include "CinematicCommon.hlsl"

float4 _EndOut, _EndBack;     // xyz the side it starts from, w how far it has come. Out takes stars away, Back returns them.
float4 _EndFray;              // x how ragged the edge is, y how fast it frays as it moves
float4 _EndUmbra, _EndUmbra2; // xyz plane normal, w offset: sunlight only where dot(p, n) > w. 2.x how soft
float4 _EndLamp, _EndLampColor; // xyz where, w strength. Colour w: softness of its falloff

float EndHash(float3 p) { p = frac(p * float3(0.1031, 0.1030, 0.0973)); p += dot(p, p.yxz + 33.33); return frac((p.x + p.y) * p.z); }
float EndNoise(float3 p)
{
    float3 i = floor(p), f = frac(p); f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(lerp(EndHash(i), EndHash(i + float3(1, 0, 0)), f.x), lerp(EndHash(i + float3(0, 1, 0)), EndHash(i + float3(1, 1, 0)), f.x), f.y),
                lerp(lerp(EndHash(i + float3(0, 0, 1)), EndHash(i + float3(1, 0, 1)), f.x), lerp(EndHash(i + float3(0, 1, 1)), EndHash(i + float3(1, 1, 1)), f.x), f.y), f.z) - 0.5;
}
// The missing part of the sky is a tide with torn edges, never a shape. d is a world direction.
float EndWhen(float3 d, float3 from)
{
    float n = EndNoise(d * 2.3 + 7.1 + _EndFray.y) * 0.34 + EndNoise(d * 6.1 + 19.7 - _EndFray.y) * 0.20 + EndNoise(d * 15.0 + 3.3) * 0.11;
    return acos(clamp(dot(d, from), -1.0, 1.0)) * 0.31830989 + n * _EndFray.x;
}
float EndSeen(float3 d, float soft)
{
    float seen = 1.0;
    [branch] if (_EndOut.w > -0.45)
    {
        float gone = smoothstep(0.0, soft, _EndOut.w - EndWhen(d, _EndOut.xyz) + soft * 0.5);
        [branch] if (_EndBack.w > -0.45) gone *= 1.0 - smoothstep(0.0, soft, _EndBack.w - EndWhen(d.yzx * float3(1, -1, 1) + 0.0 * d, _EndBack.xyz.yzx * float3(1, -1, 1)) + soft * 0.5);
        seen = 1.0 - gone;
    }
    return seen;
}
float EndSunlit(float3 w) { return smoothstep(-0.5, 0.5, (dot(w, _EndUmbra.xyz) - _EndUmbra.w) / max(_EndUmbra2.x, 1e-3)); }
#endif

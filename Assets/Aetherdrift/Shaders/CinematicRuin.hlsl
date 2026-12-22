// Shared by the parts of the broken Earth. The wound lies where the rupture ran.
#ifndef CINEMATIC_RUIN_INCLUDED
#define CINEMATIC_RUIN_INCLUDED
#define RUIN_REACH 1.45         // how far round the wound the height map goes, radians
#define RUIN_CRACK_REACH 2.20
#define RUIN_CRACK_FAR 0.04
static const float3 RuinWound = float3(0.78213, 0.61566, 0.09603), RuinE = float3(-0.12187, 0.0, 0.99255), RuinN = float3(-0.61107, 0.78801, -0.07503);
float2 RuinPlane(float3 d) { float c = clamp(dot(d, RuinWound), -1.0, 1.0); float3 t = d - RuinWound * c; float m = length(t); return m < 1e-6 ? 0.0 : float2(dot(t, RuinE), dot(t, RuinN)) / m * acos(c); }
// In the film time is the film's own; anywhere else it is the game's.
float RuinClock(float live) { return live > 0.5 ? _Time.y : _CineTime - 84.0; }
// Sunlight past the globe: q in radii from its centre, L towards the Sun.
float RuinLit(float3 q, float3 L, float soft) { float along = dot(q, L); return along > 0.0 ? 1.0 : smoothstep(1.0 - soft, 1.0 + soft, sqrt(max(0.0, dot(q, q) - along * along))); }
#endif

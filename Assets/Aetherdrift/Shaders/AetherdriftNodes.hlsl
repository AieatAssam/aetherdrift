// Shared logic for the project's Shader Graph Custom Function nodes.
#ifndef AETHERDRIFT_NODES_INCLUDED
#define AETHERDRIFT_NODES_INCLUDED

// Globals set from C#. Deliberately not graph properties: an exposed material
// property would shadow Shader.SetGlobalFloat.
float _VesperNoiseLevel;
float _VesperCamouflage;
float _SweepLevel;
// The place being looked at: middle, reach. How far its light has gone.
float4 _Looked; float _LookedOn;
// Set by VesperLights. Lit: share of rooms with a lamp on, how far the dark has come from the stern (1 = all of her), brightness, 1 when in use.
float4x4 _VesperHull;
float4 _VesperBox, _VesperLit, _VesperDecksA, _VesperDecksB;      // DecksB.z: 1 while somebody still keeps watch in the cathedral, whatever the decks do
// What finds her outline where no star reaches her. Fill: the sky's own light. Lamp: where the Lantern stands, and how bright it is.
float4 _VesperFill, _VesperLamp;

float AD_Hash(float2 p)
{
    float3 q = frac(float3(p.xyx) * 0.1031);
    q += dot(q, q.yzx + 33.33);
    return frac((q.x + q.y) * q.z);
}

// How brightly the rooms at a point of the Vesper are lit, or -1 anywhere that is not the Vesper.
float AD_Rooms(float3 positionWS)
{
    if (_VesperLit.w < 0.5) return -1.0;
    float3 p = mul(_VesperHull, float4(positionWS, 1.0)).xyz;
    if (any(abs(p) > _VesperBox.xyz)) return -1.0;
    float2 cell = floor(float2(p.z * 5.0, p.y * 3.4)) + (p.x > 0.0 ? 57.0 : 0.0);
    float room = AD_Hash(cell + 3.7), lit = smoothstep(room, room + 0.05, _VesperLit.x * 1.05);
    float along = p.z / _VesperBox.z * 0.5 + 0.5;
    lit *= smoothstep(-0.02, 0.05, along - _VesperLit.y * 1.08 + (room - 0.5) * 0.12);
    int deck = clamp((int)floor((4.9 - p.z) / 1.55), 0, 5); float on = deck < 4 ? _VesperDecksA[deck] : _VesperDecksB[deck - 4];
    return lit * max(on, _VesperDecksB.z * step(0.95, p.y)) * _VesperLit.z * lerp(0.7, 1.25, AD_Hash(cell + 91.3));
}

// The light that keeps the Vesper from vanishing against a black sky. n is the smooth normal; edge is the baked edge wear, so every ridge, rib and
// cornice that faces the Lantern draws a line. It stays under the bloom threshold, or a phone would see only sparkle.
float3 AD_Outline(float3 positionWS, float3 n, float3 view, float ao, float tone, float edge, bool painted)
{
    if (_VesperLit.w < 0.5) return 0.0;
    float3 p = mul(_VesperHull, float4(positionWS, 1.0)).xyz, past = saturate((abs(p) - float3(2.4, 4.4, 8.0)) / float3(0.8, 1.0, 1.5)); float hers = saturate(1.0 - dot(past, 1.0)); if (hers <= 0.0) return 0.0;
    edge = lerp(edge, 0.3, saturate(fwidth(edge) * 1.2));       // finer than a pixel, a line is only a tone
    float graze = 1.0 - saturate(dot(n, view)), up = n.y * 0.5 + 0.5; graze *= graze * graze;
    float3 light = _VesperFill.rgb * ((0.45 + 0.55 * up) * (0.55 + 0.9 * tone) * 1.35 + graze * 9.0 * up + edge * (0.8 + 2.2 * up * up));
    float3 to = _VesperLamp.xyz - positionWS; float facing = dot(n, to) * rsqrt(max(dot(to, to), 1e-4));
    // Edges narrower than a pixel take the light of what is around them, and a blaze is held below what the screen can average: past that it sparkles.
    float3 bend = fwidth(n); float calm = 1.0 / (1.0 + 1.6 * dot(bend, bend));
    light += float3(0.60, 0.79, 1.0) * _VesperLamp.w * calm * (graze * 1.5 * smoothstep(-0.35, 0.55, facing) + saturate(facing) * (0.20 + 0.20 * tone + 0.75 * edge));
    // Her keel blades hang against nothing: a plain body just above the sky, and the pale strip down each leading edge.
    if (p.y < -0.75) light += _VesperFill.rgb * (painted ? min(22.0, 0.28 / max(_VesperFill.b, 1e-4)) : 1.6);
    light /= 1.0 + 0.8 * max(0.0, max(light.r, max(light.g, light.b)) - 0.35);
    return light * (0.50 + 0.50 * ao) * hers;
}

float AD_Noise(float2 p)
{
    float2 i = floor(p), f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(AD_Hash(i), AD_Hash(i + float2(1, 0)), f.x),
                lerp(AD_Hash(i + float2(0, 1)), AD_Hash(i + float2(1, 1)), f.x), f.y);
}

float AD_Fbm(float2 p)
{
    float v = 0.0, a = 0.5;
    for (int i = 0; i < 2; i++)
    {
        v += a * AD_Noise(p);
        p = mul(float2x2(1.6, 1.2, -1.2, 1.6), p);
        a *= 0.5;
    }
    return v;
}

// One drifting wisp of gas. offset: xy texture offset, z rotation, w brightness.
void Nebula_float(float2 uv, float4 offset, float3 tintA, float3 tintB, float density, float time,
                  float sceneDepth, float4 screenPos, float fadeDistance, UnityTexture2D wisps,
                  out float3 color, out float alpha)
{
    float2 p = uv * 2.0 - 1.0;
    float r = length(p);
    // Cover makes the gas swirl harder and close in.
    float swirl = offset.z + (1.0 - r) * (0.5 + _VesperCamouflage * 1.5) + time * 0.008;
    float cs = cos(swirl), sn = sin(swirl);
    float2 q = mul(float2x2(cs, -sn, sn, cs), p) * 0.32 + offset.xy;
    float4 w = SAMPLE_TEXTURE2D(wisps.tex, wisps.samplerstate, q + time * 0.0011);
    float4 n = SAMPLE_TEXTURE2D(wisps.tex, wisps.samplerstate, q * 1.9 + (w.xy - 0.5) * 0.42 - time * 0.0023);
    float gas = saturate(n.x * 0.7 + w.y * 0.55 + n.w * 0.22 - 0.52 + _VesperCamouflage * 0.06);
    float edge = saturate(1.0 - r); edge *= edge * (3.0 - 2.0 * edge);
    float body = gas * gas * 4.0 * edge;
    color = lerp(tintA, tintB, saturate(n.z * 1.6 - 0.45 + gas * 0.4)) * offset.w * (0.5 + n.w * 0.9);
    color = lerp(color, float3(0.24, 0.27, 0.31) * dot(color, 0.8), _SweepLevel * 0.55);
    // Thin out against solid geometry and against the lens.
    float depthFade = saturate((sceneDepth - screenPos.w) / max(fadeDistance, 0.01)) * saturate((screenPos.w - 3.0) / 8.0);
    alpha = saturate(body * density) * depthFade;
}

// What a part is made of. x metallic, y smoothness, z how much panel detail it shows, w how easily its coating chips.
// Order matches Art/kit.py: coating, steel, trim, burnt engine metal, marking paint, poured ceramic, glass, rock, drapery.
static const float4 AD_Surface[9] =
{
    float4(0.0, 0.30, 1.0, 1.0), float4(0.85, 0.46, 0.85, 0.25), float4(1.0, 0.56, 0.35, 0.3), float4(0.95, 0.50, 0.25, 0.0),
    float4(0.0, 0.42, 0.75, 1.0), float4(0.0, 0.50, 1.0, 0.35), float4(0.0, 0.90, 0.0, 0.0), float4(0.0, 0.10, 1.0, 0.0),
    float4(0.0, 0.40, 0.10, 0.15)
};

// Hull plating. baked: occlusion, tone, edge wear, glow. extra: material id * 16 / 255, heat stain, soot, part random.
// uv is laid out per part with U running along the ship. Four texture reads.
void Hull_float(float3 positionOS, float3 positionWS, float3 normalWS, float3 viewWS, float4 baked, float2 uv, float4 extra,
                UnityTexture2D detailNormal, UnityTexture2D detailMask, UnityTexture2D micro,
                float3 hullColor, float3 trimColor, float3 paintColor, float3 rimColor, float3 glowColor, float rimPower, float detailScale, float gloss,
                out float3 baseColor, out float3 normal, out float metallic, out float smoothness, out float3 emission, out float occlusion)
{
    float ao = baked.r, tone = baked.g, wear = baked.b, glow = baked.a, heat = extra.y, soot = extra.z;
    int id = clamp((int)round(extra.x * 255.0 / 16.0), 0, 8);
    float4 surface = AD_Surface[id];

    float2 p = uv * detailScale;
    float4 nt = SAMPLE_TEXTURE2D(detailNormal.tex, detailNormal.samplerstate, p); nt.xyz = nt.xyz * 2.0 - 1.0;
    float4 m = SAMPLE_TEXTURE2D(detailMask.tex, detailMask.samplerstate, p);
    float4 fine = SAMPLE_TEXTURE2D(micro.tex, micro.samplerstate, p * 3.1);
    // Weather ignores plate boundaries, so it is mapped from the whole ship, stretched along it.
    float4 far = SAMPLE_TEXTURE2D(micro.tex, micro.samplerstate, float2(positionOS.z * 0.13, positionOS.y * 0.42 + abs(positionOS.x) * 0.33));

    // Tangent frame from screen derivatives: no tangents to store, and it follows curved plates.
    float3 n = normalize(normalWS), dpx = ddx(positionWS), dpy = ddy(positionWS); float2 dux = ddx(uv), duy = ddy(uv);
    float3 cx = cross(n, dpx), cy = cross(dpy, n);
    float3 T = cy * dux.x + cx * duy.x, B = cy * dux.y + cx * duy.y;
    float inv = rsqrt(max(max(dot(T, T), dot(B, B)), 1e-20));
    float3 bent = nt.xyz + float3(0, 0, 0.001); float len = length(bent);
    normal = normalize(n * bent.z + (T * bent.x + B * bent.y) * (inv * surface.z));

    float chips = saturate(wear * 0.95 + m.b * 0.34 * surface.z + (far.b - 0.5) * 0.55 + (fine.a - 0.5) * 0.5 - 0.02);
    float bare = max(smoothstep(0.66, 0.80, chips), fine.g * 0.55 * smoothstep(0.35, 0.8, far.b)) * surface.w * saturate(ao * 1.6);
    float streak = far.r * saturate(0.35 + soot) + soot * 0.55 * fine.b;

    float shade = lerp(0.55, 1.45, tone) * lerp(0.80, 1.20, m.r);
    float3 steel = float3(0.105, 0.112, 0.125) * saturate(0.16 + dot(hullColor, 6.0 / 3.0)), scraped = float3(0.36, 0.36, 0.37) * saturate(0.45 + dot(hullColor, 4.0));
    float3 stock = id == 1 ? steel : id == 2 ? trimColor : id == 3 ? float3(0.24, 0.215, 0.20) : id == 4 ? paintColor * lerp(0.08, 1.0, saturate(tone * 1.1)) : id == 6 ? float3(0.012, 0.013, 0.016) : hullColor;
    baseColor = stock * (id == 4 ? lerp(0.85, 1.12, m.r) : shade);
    baseColor = lerp(baseColor, scraped, bare);
    // Tempering colours: straw, then purple, then blue, closest to the bell.
    float temper = saturate(heat * 1.15 + (fine.b - 0.5) * 0.35) * step(0.02, heat);
    float3 oxide = lerp(float3(1.0, 0.72, 0.38), lerp(float3(0.62, 0.34, 0.52), float3(0.26, 0.40, 0.74), smoothstep(0.55, 0.9, temper)), smoothstep(0.25, 0.6, temper));
    baseColor = lerp(baseColor, max(baseColor, 0.13) * oxide * 1.5, smoothstep(0.08, 0.35, temper) * (id == 3 || id == 1 ? 1.0 : 0.45));
    // Grime settles in seams, then streaks aft.
    float dirt = lerp(1.0, lerp(0.42, 1.0, nt.w) * lerp(0.62, 1.0, m.a), surface.z);
    baseColor *= dirt * lerp(1.0, 0.36, saturate(streak)) * lerp(0.72, 1.12, far.b);

    metallic = lerp(surface.x, 0.95, bare) * lerp(1.0, 0.35, saturate(streak)) * saturate(gloss * 1.6);
    float s = lerp(surface.y + (m.g - 0.5) * 0.26 * surface.z + (far.b - 0.5) * 0.22 - fine.g * 0.10, 0.58, bare) - saturate(streak) * 0.20 - (1.0 - nt.w) * 0.15 * surface.z;
    s = saturate(s * gloss);
    // Specular antialiasing: detail lost to mips (short normals) and curvature inside the pixel both become roughness.
    float a2 = 1.0 - s; a2 *= a2; a2 *= a2;
    float3 dnx = ddx(normal), dny = ddy(normal);
    float lost = (1.0 - saturate(len)) * 1.3 * surface.z + min(1.2 * (dot(dnx, dnx) + dot(dny, dny)), 0.50);
    smoothness = 1.0 - sqrt(sqrt(saturate(a2 + lost)));
    occlusion = ao * lerp(1.0, m.a, surface.z);

    float f = pow(1.0 - saturate(dot(n, viewWS)), rimPower);
    emission = rimColor * (1.0 - 0.6 * _SweepLevel) * f * ao * ao * saturate(n.y * 0.5 + 0.6);
    // Windows dim as the ship goes dark.
    float rooms = AD_Rooms(positionWS);
    emission += glowColor * glow * step(0.02, glow) * (rooms < 0.0 ? lerp(0.35, 1.25, saturate(_VesperNoiseLevel * 1.5)) : rooms);

    // Looked at: lamps out, colour gone, as if the light itself would rather be elsewhere. The edge of it wanders.
    float3 off = positionWS - _Looked.xyz; float wander = AD_Noise(positionWS.xz * 0.35 + _Time.y * 0.11) + AD_Noise(positionWS.xy * 0.9 - _Time.y * 0.07) * 0.5 - 0.75;
    float hush = _LookedOn * smoothstep(_Looked.w, _Looked.w * 0.45, length(off) + wander * 3.0);
    baseColor = lerp(baseColor, dot(baseColor, 0.333) * float3(0.24, 0.28, 0.33), hush); metallic *= 1.0 - 0.7 * hush; emission *= 1.0 - hush;
    if (id != 7) emission += AD_Outline(positionWS, n, viewWS, ao, tone, wear, id == 4) * (1.0 - 0.5 * hush);     // the lamps go out; her shape does not
}

// A small lamp and the glow around it, drawn on a sphere so it looks the same from everywhere.
void Lamp_float(float3 normalWS, float3 viewWS, float3 tint, out float3 color, out float alpha)
{
    float c = saturate(dot(normalize(normalWS), normalize(viewWS))), r2 = 1.0 - c * c;   // r2: squared distance from the middle of the disc
    float core = exp(-r2 * 90.0), halo = exp(-r2 * 9.0) * 0.10;
    color = (tint * halo + lerp(tint, dot(tint, 0.4).xxx, 0.35) * core) * smoothstep(1.0, 0.7, r2);
    alpha = 1.0;
}

void Star_float(float4 uv, float4 tint, out float3 color, out float alpha)
{
    float2 p = uv.xy * 2.0 - 1.0; float r2 = dot(p, p);
    float dotted = exp(-r2 * 5.0) * (1.0 - uv.w);
    float2 b = abs(p);
    float spikes = exp(-r2 * 420.0) * 1.6 + exp(-r2 * 26.0) * 0.05
        + (exp(-b.y * 150.0) * exp(-b.x * 7.0) + exp(-b.x * 150.0) * exp(-b.y * 7.0)) * 0.55;
    alpha = saturate(1.0 - r2);
    color = tint.rgb * uv.z * lerp(dotted, spikes, uv.w);
}

// Billboard glare for the key star.
void Flare_float(float2 uv, float3 tint, float time, out float3 color, out float alpha)
{
    float2 p = uv * 2.0 - 1.0; float r = length(p); float ang = atan2(p.y, p.x);
    float rays = AD_Noise(float2(ang * 9.0 + 40.0, time * 0.05)) * AD_Noise(float2(ang * 23.0 + 90.0, 3.0 - time * 0.04));
    float core = 60.0 * exp(-r * r * 2600.0);
    float halo = 0.75 * exp(-r * 19.0) + 0.055 * exp(-r * 4.4);
    float streak = 0.5 * exp(-abs(p.y) * 190.0) * exp(-abs(p.x) * 3.4);
    float lit = saturate(dot(tint, tint) * 1.2);      // a star veiled by a panel loses its disc as well as its rays
    color = tint * (halo * (0.85 + rays * 0.55)) + (core + streak * float3(0.65, 0.85, 1.0)) * lit;
    alpha = smoothstep(1.0, 0.7, r);
}

// Dead world: banded rock and ash, thin air catching the star at the limb.
// A gas giant. The cloud map comes from Art/Sky/Planet.metal.
void Planet_float(float3 positionOS, float3 normalWS, float3 viewWS, float3 sun, UnityTexture2D clouds, float3 grade, float rings, out float3 color)
{
    float3 p = normalize(positionOS);
    // Two seams on opposite sides; use whichever is out of the way, or the mip chain draws a line down the planet.
    float u = atan2(p.z, p.x) * 0.15915494, u2 = frac(u + 0.5) - 0.5, v = asin(clamp(p.y, -1.0, 1.0)) * 0.31830989 + 0.5;
    float2 uvA = float2(frac(u), v), uvB = float2(u2, v); float2 uv = fwidth(uvA.x) < fwidth(uvB.x) ? uvA : uvB;
    float3 ground = SAMPLE_TEXTURE2D_GRAD(clouds.tex, clouds.samplerstate, uv, float2(min(abs(ddx(uvA.x)), abs(ddx(uvB.x))), ddx(v)), float2(min(abs(ddy(uvA.x)), abs(ddy(uvB.x))), ddy(v))).rgb;
    float3 n = normalize(normalWS); float home = saturate(-rings); rings = max(rings, 0.0);      // rings below zero: our own Moon, its night side lit by the Earth
    if (rings < 0.5)
    {
        // Airless ground: the map holds slopes in red and green, brightness in blue.
        float3 e = normalize(cross(p, float3(0, 1, 0)) + 1e-5), no = cross(e, p); float2 slope = (ground.rg - 0.5) / 0.6 * 1.5 * (1.0 - smoothstep(0.0, 0.02, 1.0 - length(positionOS)));
        n = normalize(n - TransformObjectToWorldDir(e) * slope.x - TransformObjectToWorldDir(no) * slope.y);
        ground = sqrt(max(ground.b, 0.0) * 0.8) * float3(1.0, 0.985, 0.965);
    }
    float nl = dot(n, sun), nv = saturate(dot(n, viewWS));
    // Where the crust has been torn away, bare rock in beds: only a broken body has any surface below its own radius.
    float down = 1.0 - length(positionOS), torn = smoothstep(0.012, 0.03, down);
    float beds = AD_Noise(float2(down * 46.0 + AD_Noise(p.xy * 9.0) * 2.5, 3.0)) * 0.5 + AD_Noise(p.yz * 38.0) * 0.3 + AD_Noise(p.xz * 110.0) * 0.2;
    ground = lerp(ground, lerp(float3(0.20, 0.17, 0.155), float3(0.46, 0.41, 0.37), beds) * lerp(1.0, 0.55, smoothstep(0.1, 0.5, down)), torn);
    // The rings' shadow, with the same gaps the rings have.
    float3 s = normalize(TransformWorldToObjectDir(sun)); float t = -p.y / (abs(s.y) < 0.001 ? 0.001 : s.y);
    float r = (length(p.xz + s.xz * t) - 1.35) / 1.0;
    float band = smoothstep(0.0, 0.05, r) * smoothstep(1.0, 0.93, r) * smoothstep(0.012, 0.03, abs(r - 0.62)) * step(0.0, t) * rings;
    float light = smoothstep(-0.06, 0.16, nl) * saturate(nl * 0.9 + 0.1) * (1.0 - band * 0.72);
    float limb = lerp(1.0, 0.35 + 0.65 * pow(nv, 0.45), rings);
    float air = pow(1.0 - nv, 4.0) * smoothstep(-0.22, 0.35, nl);
    color = ground * ground * light * limb * grade;
    color += air * float3(0.36, 0.72, 0.60) * 0.8 * rings + float3(1.0, 0.36, 0.14) * smoothstep(0.14, 0.0, abs(nl - 0.02)) * pow(1.0 - nv, 1.5) * 0.16 * rings;
    color += ground * lerp(float3(0.012, 0.011, 0.012), float3(0.010, 0.030, 0.024), rings);   // the far side, by the light of the nebula
    color += ground * (0.35 + 0.65 * ground) * float3(0.040, 0.054, 0.076) * home * (0.30 + 0.70 * saturate(dot(n, float3(0.34, -0.70, -0.62)) * 0.7 + 0.45));
}

void PlanetRing_float(float2 uv, float3 positionWS, float3 centre, float radius, float3 sun, UnityTexture2D wisps, out float3 color, out float alpha)
{
    float r = uv.x;
    // Broad sheets first, then ringlets inside them; fine lines fade out before they can shimmer.
    float broad = SAMPLE_TEXTURE2D(wisps.tex, wisps.samplerstate, float2(r * 0.55, 0.37)).x, mid = SAMPLE_TEXTURE2D(wisps.tex, wisps.samplerstate, float2(r * 2.3, 0.13)).z, fine = SAMPLE_TEXTURE2D(wisps.tex, wisps.samplerstate, float2(r * 9.0, 0.7)).z;
    float inner = smoothstep(0.0, 0.30, r), main = smoothstep(0.27, 0.31, r);
    float dens = lerp(0.16, 0.95, main) * inner * lerp(0.35, 1.0, smoothstep(0.30, 0.62, broad)) * lerp(0.62, 1.0, mid) + (fine - 0.5) * 0.16 * main;
    float gaps = smoothstep(0.010, 0.030, abs(r - 0.62)) * smoothstep(0.003, 0.009, abs(r - 0.875)) * smoothstep(1.0, 0.985, r); dens *= gaps * lerp(1.0, 0.55, smoothstep(0.64, 0.70, r));
    // The planet's shadow falls across its own ring.
    float3 d = positionWS - centre; float along = dot(d, sun); float miss = length(d - sun * along);
    float shade = along > 0.0 ? 1.0 : smoothstep(radius * 0.97, radius * 1.05, miss);
    alpha = saturate(dens) * 0.86;
    color = lerp(float3(0.20, 0.145, 0.10), float3(0.50, 0.42, 0.32), saturate(mid * 0.6 + broad * 0.5)) * (0.015 + shade * 0.62);
}

void Plume_float(float2 uv, float3 tint, float time, float seed, out float3 color, out float alpha)
{
    float x = abs(uv.x * 2.0 - 1.0), y = uv.y;
    float flick = AD_Noise(float2(y * 7.0 - time * 5.0, seed)) * 0.35 + 0.8;
    float width = lerp(0.62, 0.14, sqrt(y));
    float body = exp(-pow(x / width, 2.0) * 3.2) * pow(1.0 - y, 1.7);
    float core = exp(-pow(x / (width * 0.33), 2.0) * 3.0) * pow(1.0 - y, 4.0);
    float drive = lerp(0.35, 1.3, saturate(_VesperNoiseLevel * 1.2));
    // The card starts inside the bell. Nothing shows at its cut edge; the flame gathers into a round glow at the throat.
    float lit = smoothstep(0.02, 0.17, y); float2 throat = float2(x * 1.7, (y - 0.15) * 9.0);
    float glow = exp(-dot(throat, throat) * 2.6) * smoothstep(0.0, 0.06, y);
    color = ((tint * body * 1.3 + (tint * 0.4 + 0.6) * core * 3.2) * lit + (tint * 0.6 + 0.4) * glow * 1.5) * flick * drive;
    alpha = saturate(smoothstep(1.0, 0.75, x));
}

// ---- Signature -------------------------------------------------------------

float3 AD_SignatureColor(float level)
{
    float3 teal = float3(0.03, 0.72, 0.60), gold = float3(1.0, 0.46, 0.09), red = float3(1.0, 0.035, 0.02);
    return level < 0.45 ? lerp(teal, gold, smoothstep(0.2, 0.45, level)) : lerp(gold, red, smoothstep(0.5, 0.85, level));
}

// Hairline sonar traces that ripple harder as the signature grows. Flat unit quad.
void NoiseRing_float(float2 uv, float time, out float3 color, out float alpha)
{
    float2 p = uv * 2.0 - 1.0;
    float r = length(p), level = saturate(_VesperNoiseLevel);
    float2 way = p / max(r, 1e-4);      // noise is read around a circle, so there is no seam and nothing jumps
    float sum = 0.0; float px = max(fwidth(r), 1e-4);
    for (int i = 0; i < 4; i++)
    {
        float life = frac(time * lerp(0.05, 0.16, level) + i * 0.5);
        float2 drift = float2(time * 0.35, -time * 0.22) + i * 17.0;
        float ripple = (AD_Noise(way * 9.0 + drift) - 0.5) + (AD_Noise(way * 23.0 - drift * 1.7) - 0.5) * 0.4;
        float swell = AD_Noise(way * 2.2 + i * 5.0 + time * 0.3);
        float front = life + ripple * swell * 0.050 * level;
        float d = front - r;
        float w = max(px * 0.8, 0.0011);
        float hair = exp(-d * d / (w * w));
        float wake = step(0.0, d) * exp(-d * 24.0) * 0.10;
        float fade = smoothstep(0.0, 0.16, life) * pow(1.0 - life, 1.25);
        sum += (hair * (0.55 + 0.9 * swell) + wake) * fade;
    }
    color = AD_SignatureColor(level) * lerp(0.75, 3.0, level);
    alpha = saturate(sum * 0.8) * smoothstep(0.05, 0.16, r) * smoothstep(1.0, 0.985, r);
}

// One-shot shockwave for a single emission.
void Pulse_float(float2 uv, float age, float strength, out float3 color, out float alpha)
{
    float2 p = uv * 2.0 - 1.0;
    float r = length(p); 
    float front = (1.0 - pow(1.0 - saturate(age), 2.4)) * 0.97;
    float jag = (AD_Noise(p / max(r, 1e-4) * 26.0 + age * 3.0) - 0.5) * 0.02 * strength;
    float d = front + jag - r; float w = max(fwidth(r) * 1.3, 0.0035);
    float hair = exp(-d * d / (w * w));
    float streaks = 0.35 + 0.9 * AD_Noise(p / max(r, 1e-4) * 18.0 + 1.7);
    float wake = step(0.0, d) * (exp(-d * 30.0) * 0.34 + exp(-d * 6.5) * 0.085) * streaks;
    color = AD_SignatureColor(saturate(strength * 1.05)) * lerp(1.0, 2.2, strength);
    alpha = saturate(hair + wake * lerp(1.0, 0.6, strength)) * pow(1.0 - saturate(age), 1.3);
}

#endif

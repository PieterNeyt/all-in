#ifndef ALLIN_TRIP
#define ALLIN_TRIP

// What a trip does to every surface. Set per camera by TripPass; all zero is sober, and then nothing here is worked out.
float _Breath, _Melt, _Colored, _TripSeconds;
float3 _TripEye;

// Walls lean and swing in one piece: behind their stones lies a flat plane with only corners, and that has to come along.
float2 TripLean(float3 at)
{
    return sin(at.zx * 0.23 + _TripSeconds * float2(0.9, 0.7)) * (at.y - _TripEye.y + 1.55) * 0.6 + sin(at.zx * 0.27 - _TripSeconds * float2(0.5, 0.6)) * 0.8;
}

// The place itself decides, so what touches stays together and every pass agrees.
precise float3 TripBend(float3 world)
{
    precise float3 bent = world;
    [branch] if (_Breath + _Melt > 0.0)
    {
        float t = _TripSeconds, loose = smoothstep(0.6, 2.4, distance(world, _TripEye)), high = world.y - _TripEye.y + 1.55, up = saturate(high * 0.5);
        // Against where the eye is, so what is near hardly moves by itself.
        bent.xz += (TripLean(world) - TripLean(_TripEye)) * (_Breath * smoothstep(0.5, 1.0, distance(world, _TripEye)));
        // Strands that hang lower than what is beside them, less so on a ceiling. The floor stays where it is.
        float2 across = world.xz * float2(4.1, 4.5) + 1.8 * sin(world.zx * float2(1.9, 1.7) + t * 0.1);
        float strand = 0.5 + 0.5 * sin(across.x) * sin(across.y), wave = sin(world.x * 1.7 + t * 0.8) * sin(world.z * 1.5 - t * 0.6);
        bent.y += loose * up * (1.0 - 0.6 * smoothstep(2.4, 4.0, high)) * (_Breath * wave - _Melt * (0.25 + 0.75 * strand * strand) * (0.9 + 0.1 * sin(t * 0.7 + world.x)));
    }
    return bent;
}

// Nearly a sine, for every pixel: no real one, those are slow.
float3 TripWave(float3 at) { float3 p = frac(at * 0.15915494) * 2.0 - 1.0; return 4.0 * p * (abs(p) - 1.0); }

// The pattern on a surface runs as well, much finer than its corners can.
float3 TripFlow(float3 rest)
{
    [branch] if (_Breath + _Melt + _Colored > 0.0)
    {
        float t = _TripSeconds;
        float3 wave = TripWave(rest.zxy * 3.1 + t * float3(0.31, 0.37, 0.27) + 1.7 * TripWave(rest.yzx * 2.3 - t * 0.21));
        float3 strand = TripWave(float3(rest.xz * 11.0 + 1.5 * wave.zx, t * 0.5 + rest.y * 1.7));
        float low = 0.5 + 0.25 * (strand.x + strand.y);
        rest += wave * (0.035 * _Colored + 0.4 * _Breath);
        rest.y += _Melt * low * low * (0.8 + 0.2 * strand.z);
    }
    return rest;
}

// Oil on black water: petrol, violet, rose, a little old gold, and never green or yellow. Round at 1.
float3 TripFilm(float phase) { return float3(0.44, 0.33, 0.52) + float3(0.41, 0.24, 0.31) * cos(TWO_PI * (phase - float3(0.6, 0.93, 0.25))); }

float3 TripColor(float3 color, float3 position, float3 normal, float3 view)
{
    [branch] if (_Colored > 0.0)
    {
        float t = _TripSeconds;
        float3 q = position * 0.8;
        q += 0.85 * TripWave(q.yzx * 1.3 + t * float3(0.13, 0.11, 0.09));
        q += 0.45 * TripWave(q.zxy * 2.9 - t * float3(0.15, 0.19, 0.17));
        // Where these are zero runs a vein: thick ones, and thin ones between them.
        float3 fine = q * 3.4 + 1.3, slow = TripWave(float3(q.z * 2.6 - t * 0.9, t * 0.17 + position.x * 0.5 + position.z * 0.35, 0.0));
        float large = dot(TripWave(q * 1.9), TripWave(q.yzx * 1.9 + 1.5708)), small = dot(TripWave(fine), TripWave(fine.yzx + 1.5708));
        float2 pixel = fwidth(float2(large, small)), off = abs(float2(large, small));
        // Now thick, now thin, as if something is pushed through.
        float beat = 0.6 + 0.4 * TripWave(t * 5.2 - off.y * 2.0 - position.y * 1.6 + position.x).x;
        float2 core = smoothstep(float2(0.2, 0.16) * (0.8 + 0.4 * slow.x) + pixel, 0.0, off);
        // Far away only the large ones, or it becomes scribbling.
        float near = exp(-off.x * 1.6) * saturate(1.4 - 9.0 * pixel.y), vein = max(core.x, core.y * near);
        // The wet rim of every vein, and what shines through around it.
        float2 rims = exp(-off * float2(7.0, 9.0));
        float rim = saturate(rims.x + rims.y * near), glow = exp(-off.x * 2.6);

        float edge = 1.0 - saturate(dot(normal, view));
        float3 film = TripFilm(0.03 + 0.2 * large + 0.07 * small + 0.55 * edge * edge + 0.12 * slow.y);
        float light = dot(color, float3(0.25, 0.6, 0.15));
        // Easier to see than sober: more light, most of it where it is dark and none where it is bright. What is drawn on a thing stays.
        float lift = 1.0 + _Colored * (0.33 * saturate(1.2 - 3.0 * light) + 0.06 / (light + 0.04));
        color *= lift;
        light *= lift;
        float3 oil = film * ((0.8 + 0.5 * glow) * light / dot(film, float3(0.25, 0.6, 0.15)));
        color = lerp(color, oil, _Colored * saturate(0.35 + 0.4 * edge * edge + 0.4 * glow));
        color *= 1.0 - 0.15 * _Colored * vein;
        color += _Colored * beat * film * sqrt(film) * ((rim * (1.0 - 0.2 * vein)) * (0.8 * light + 0.2) + glow * 0.06);
        // Black becomes a deep glow of its own, most on edges and what lies upwards, so that shapes can be told apart.
        color += _Colored * 0.02 * film * (0.7 + 0.3 * normal.y + 1.2 * edge);
        // Beside a lamp everything would turn white: there it stays a colour.
        color /= 1.0 + 1.1 * _Colored * max(0.0, dot(color, float3(0.25, 0.6, 0.15)) - 0.12);
    }
    return color;
}
#endif

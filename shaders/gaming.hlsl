// Gaming: a neon sunset, mountains and an endless grid.
float3 scene(float2 px, float stars) {
    float a = res.x / res.y; float2 u = px / res, p = float2(u.x * a, u.y); float y = u.y, hz = 0.640; float3 c;
    float2 sc = float2(a * 0.5, 0.455);
    if (y < hz) {
        float k = y / hz; c = lerp(float3(0.026, 0.016, 0.110), float3(0.170, 0.045, 0.350), smoothstep(0.0, 0.55, k)); c = lerp(c, float3(0.780, 0.130, 0.520), smoothstep(0.45, 0.92, k)); c = lerp(c, float3(1.0, 0.470, 0.360), smoothstep(0.84, 1.04, k) * 0.8);
        if (stars >= 0) c += starry(px, 1.1 * smoothstep(0.75, 0.10, k), 24);
        float2 q = p - sc; float r = length(q), R = 0.205; c += float3(1.0, 0.22, 0.55) * 0.42 * exp(-max(r - R, 0) / 0.085);
        float cut = q.y / R, bar = frac(cut * 5.2 - time * 0.05), gap = 0.10 + 0.46 * saturate(cut); float on = cut < 0.02 ? 1 : saturate((bar - gap) * 30);
        float3 disc = lerp(float3(1.0, 0.90, 0.36), float3(1.0, 0.16, 0.56), smoothstep(-0.85, 0.75, cut)); c = lerp(c, disc, solid(r - R) * on);
        // two rows of mountains with bright edges
        for (int m = 0; m < 2; m++) {
            float x = p.x * (m ? 7.4 : 5.3) + m * 9.4 + time * (m ? 0.010 : 0.005), i = floor(x), f = frac(x), h0 = hash(float2(i, 3 + m)), h1 = hash(float2(i + 1, 3 + m)), h = lerp(h0, h1, f) + 0.10 * abs(frac(x * 3) - 0.5);
            float away = smoothstep(0.10, 0.62, abs(p.x - sc.x)), t = hz - (m ? 0.030 + 0.110 * h * away : 0.035 + 0.200 * h * away), d = y - t, slope = abs(h1 - h0) * away * (m ? 0.57 : 0.62);
            float e = abs(d) / sqrt(1 + slope * slope); float3 neon = m ? float3(0.20, 0.92, 1.0) : float3(0.86, 0.26, 1.0);
            if (d > 0) c = lerp(float3(0.060, 0.022, 0.170), float3(0.300, 0.060, 0.400), saturate(d / 0.16) * (m ? 0.5 : 0.9)); c += neon * (0.85 * exp(-e / 0.0013) + 0.16 * exp(-e / 0.012));
        }
    } else {
        float dy = y - hz + 0.0008, z = 0.105 / dy, gx = (p.x - sc.x) * z * 6.0, gz = z * 3.4 + time * 0.9; c = lerp(float3(0.330, 0.045, 0.400), float3(0.030, 0.012, 0.110), smoothstep(0.0, 0.17, dy));
        float wz = 3.4 * z * z / 0.105 / res.y, wx = sqrt(36 * z * z + gx * gx * z * z / 0.011) / res.y, lx = abs(frac(gx + 0.5) - 0.5), lz = abs(frac(gz + 0.5) - 0.5), fade = exp(-z * 0.16);
        float g = max(saturate(1.25 - lx / wx), saturate(1.25 - lz / wz)) , halo = exp(-lx / (0.045 + wx)) + exp(-lz / (0.045 + wz)); float3 neon = lerp(float3(0.95, 0.25, 0.95), float3(0.22, 0.85, 1.0), smoothstep(0.02, 0.32, dy));
        c += neon * (g * 0.95 * fade + halo * 0.16 * fade);
        float sh = (p.x - sc.x) / (0.20 + 0.25 * dy); c += float3(1.0, 0.30, 0.50) * 0.30 * exp(-sh * sh) * exp(-dy / 0.16) * (0.75 + 0.25 * sin(dy * 260 - time * 2.4));
        c += float3(1.0, 0.45, 0.70) * exp(-dy / 0.010) * 0.55;
    }
    // little squares floating up, like sparks from a pixel game
    for (int l = 0; l < 2; l++) { float s = l ? 0.21 : 0.13; float2 z = p + float2(0.012 * sin(time * 0.4 + p.y * 6), time * (0.012 + 0.010 * l)), id = floor(z / s), o = (z / s - id - 0.25 - 0.5 * float2(hash(id + 1.7), hash(id + 6.1))) * s; float h = hash(id + l * 13.1); if (h < 0.68) continue;
        float w = 0.0022 + 0.0030 * hash(id + 4.4), d = max(abs(o.x), abs(o.y)) - w; float3 k = h > 0.84 ? float3(0.25, 0.95, 1.0) : float3(1.0, 0.35, 0.80); c += k * (0.75 * solid(d) + 0.22 * exp(-max(d, 0) / 0.006)) * (0.55 + 0.45 * sin(time * (0.6 + h) + h * 50)); }
    return saturate(c);
}

// Chill: a quiet lake under the moon, with mist, pines and fireflies.
static const float shore = 0.700;
float3 view(float2 p, float2 px, float a, float stars) {
    float y = p.y; float3 c = lerp(float3(0.020, 0.052, 0.130), float3(0.055, 0.190, 0.300), smoothstep(0.0, 0.38, y)); c = lerp(c, float3(0.290, 0.500, 0.540), smoothstep(0.28, 0.70, y));
    if (stars > 0) c += starry(px, 1.0 * smoothstep(0.46, 0.04, y), 28);
    float2 m = p - float2(a * 0.735, 0.235); float r = length(m); c += float3(0.62, 0.80, 0.86) * (0.34 * exp(-r / 0.11) + 0.10 * exp(-r / 0.34));
    [branch] if (r < 0.052) c = lerp(c, float3(0.97, 0.97, 0.90) * (0.80 + 0.28 * fbm(m * 34 + 4)), solid(r - 0.050));
    for (int i = 0; i < 4; i++) {
        float s = 1.25 + 0.75 * i, h = (0.30 - 0.062 * i) * ridge(p.x * s + i * 7.3, 60 + i * 5), d = y - (0.605 + 0.045 * i - h); if (d < -0.002) continue;
        float2 z = float2(p.x * 2.2 + time * (0.010 + 0.006 * i) + i * 3, y * 7 - i); float mist = 0.62 * noise(z) + 0.32 * noise(z * 2.6 + 9); float3 k = lerp(float3(0.180, 0.370, 0.440), float3(0.030, 0.095, 0.140), i / 3.0);
        k = lerp(k, float3(0.420, 0.610, 0.640), saturate(d / 0.20 + (mist - 0.5) * 0.55) * (0.66 - 0.10 * i)); c = lerp(c, k, solid(-d));
    }
    return c;
}
float pine(float2 o, float h) {      // o: from the foot of the tree, up is negative
    float up = -o.y / h; if (up < -0.2 || up > 1.02) return 0; float tier = frac(up * 7.0), w = h * 0.23 * (1 - up) * (1.12 - 0.55 * tier) + 0.0006; return solid(abs(o.x) - w - 0.0015 * sin(o.y * 900));
}
float3 scene(float2 px, float stars) {
    float a = res.x / res.y; float2 u = px / res, p = float2(u.x * a, u.y); float3 c;
    if (u.y < shore) c = view(p, px, a, stars >= 0 ? 1 : 0);
    else {
        float d = u.y - shore, z = 1 / (d + 0.035); float rip = sin(z * 5.2 + time * 0.9 + 3 * noise(float2(p.x * 5, z * 0.8 - time * 0.25))) + 0.6 * sin(z * 11 - time * 1.3 + p.x * 9);
        float2 q = float2(p.x + rip * 0.0035 * (0.3 + d * 7), shore - d * 1.28 + rip * 0.0025); c = view(q, px, a, 0) * float3(0.56, 0.68, 0.74); c = lerp(c, float3(0.018, 0.055, 0.095), saturate(d * 1.9));
        float sh = (p.x - a * 0.735) / (0.030 + 0.22 * d), gl = pow(saturate(0.5 + 0.5 * sin(z * 9 + time * 1.1 + 6 * noise(float2(p.x * 26, z * 2 + time * 0.3)))), 3); c += float3(0.80, 0.92, 0.92) * exp(-sh * sh) * gl * 0.55 * exp(-d * 3.2);
        c += float3(0.50, 0.68, 0.70) * 0.35 * exp(-d / 0.008);
    }
    [branch] if (abs(u.y - shore) < 0.12) { float fog = fbm(float2(p.x * 1.6 - time * 0.016, u.y * 6 + 2)); c = lerp(c, float3(0.520, 0.690, 0.710), 0.55 * exp(-pow((u.y - shore + 0.012) / 0.050, 2)) * smoothstep(0.25, 0.75, fog)); }
    [branch] if (u.y > 0.52) {
    float bank = 0.965 - 0.055 * ridge(p.x * 1.3, 90) - 0.075 * smoothstep(0.42, 0.95, abs(u.x - 0.5) * 2) - 0.006 * noise(float2(p.x * 190, 1)), dark = solid(bank - u.y);
    for (int t = 0; t < 5; t++) { float s = t < 3 ? 0.030 + 0.062 * t : 1 - 0.034 - 0.066 * (t - 3), h = 0.20 + 0.17 * hash(float2(t, 5)); float2 o = p - float2(a * s, 0.955); o.x += 0.0030 * sin(time * 0.5 + t) * o.y * o.y * 16; if (abs(o.x) < 0.1) dark = max(dark, pine(o, h)); }
    c = lerp(c, float3(0.010, 0.032, 0.048), dark); }
    for (int l = 0; l < 2; l++) { float s = l ? 0.20 : 0.13; float2 z = p + float2(0.030 * sin(time * 0.23 + p.y * 5 + l), 0.022 * sin(time * 0.31 + p.x * 4)), id = floor(z / s), o = (z / s - id - 0.3 - 0.4 * float2(hash(id + 1.1), hash(id + 5.2))) * s; float h = hash(id + l * 9.3); if (h < 0.60 || u.y < 0.50) continue;
        float glow = pow(saturate(0.5 + 0.5 * sin(time * (0.5 + 0.6 * h) + h * 80)), 2); c += float3(1.0, 0.86, 0.42) * glow * smoothstep(0.50, 0.66, u.y) * (1.0 * exp(-dot(o, o) / 0.0000045) + 0.26 * exp(-length(o) / 0.0075)); }
    return saturate(c);
}

// Anime: an evening sky with tall clouds, a comet, power lines and drifting petals.
float puffs(float x, float s) {      // round cloud tops
    float m = 0; for (int k = 0; k < 2; k++) { float q = x + k * 0.5, i = floor(q), f = frac(q) - 0.5, r = 0.36 + 0.22 * hash(float2(i, s + k)); m = max(m, sqrt(max(0, r * r - f * f)) * (0.75 + 0.5 * hash(float2(i, s + k + 4)))); } return m;
}
float top(float x, float s) { float b = smoothstep(0.30, 0.78, line1(x * 0.80, s)); return -0.10 + 1.05 * b + (0.35 + 0.65 * b) * (0.50 * puffs(x * 2.1, s + 1) + 0.34 * puffs(x * 4.9, s + 2) + 0.17 * puffs(x * 11.3, s + 3)); }
float3 clouds(float3 c, float2 p, float base, float height, float scale, float speed, float s, float3 lit, float3 dark, float haze) {
    if (p.y < base - height * 1.9 || p.y > base + 0.02) return c;      // nowhere near this row of clouds
    float x = p.x * scale + time * speed, h = base - height * top(x, s), d = p.y - h; if (d < -0.004) return c;
    float side = top(x + 0.06, s) - top(x - 0.06, s); float2 z = float2(x, p.y * scale) * 5.2 + s; z += float2(0.9 * noise(z * 0.9 + 7), 0.9 * noise(z * 1.1 + 31)) + 0.22 * noise(z * 3.1);
    float puff = 0.62 * abs(2 * noise(z) - 1) + 0.34 * abs(2 * noise(z * 2.3 + 4) - 1);          // rounded lumps with creases between them
    float shade = smoothstep(0.16, 0.40, d / height * 0.50 - puff * 0.62 + 0.20 + side * 0.22) * 0.62 + smoothstep(0.30, 0.95, d / height + 0.25 * side) * 0.38;
    float3 k = lerp(lit, dark, shade); k += exp(-d / 0.006) * 0.16;
    k = lerp(k, float3(1.0, 0.690, 0.610), haze * smoothstep(0.02, 0.30, d)); return lerp(c, k, solid(-d));
}
float3 scene(float2 px, float stars) {
    float a = res.x / res.y; float2 u = px / res, p = float2(u.x * a, u.y); float y = u.y, near = 0.895 - 0.075 * ridge(p.x * 0.9 + 3, 52) - 0.010 * noise(float2(p.x * 160 + 0.8 * sin(time * 0.9 + p.x * 5), 2));
    float3 c = 0; [branch] if (y < near + 0.004) {                       // the sky, unless the hill hides it
    c = lerp(float3(0.085, 0.110, 0.345), float3(0.300, 0.235, 0.610), smoothstep(0.0, 0.34, y));
    c = lerp(c, float3(0.860, 0.440, 0.640), smoothstep(0.26, 0.58, y)); c = lerp(c, float3(1.0, 0.760, 0.560), smoothstep(0.52, 0.80, y));
    float2 sun = p - float2(a * 0.70, 0.79); c += float3(1.0, 0.55, 0.30) * 0.55 * exp(-dot(sun, sun) / 0.10);
    if (stars >= 0 && y < 0.45) c += starry(px, 0.9 * smoothstep(0.45, 0.05, y), 26);
    // comet
    float2 head = float2(a * 0.60, 0.250), dir = normalize(float2(0.88, -0.47)), q = p - head; float along = dot(q, dir), off = abs(dot(q, float2(-dir.y, dir.x)));
    if (along > -0.01) c += float3(0.62, 0.82, 1.0) * exp(-off / (0.0016 + 0.030 * along)) * exp(-along / 0.24) * 0.85;
    c += float3(0.95, 0.98, 1.0) * exp(-dot(q, q) / 0.000030);
    c = clouds(c, p, 0.80, 0.20, 1.5, 0.0035, 11, float3(1.0, 0.760, 0.700), float3(0.780, 0.470, 0.690), 0.55);
    c = clouds(c, p, 0.86, 0.36, 0.95, 0.0065, 27, float3(1.0, 0.870, 0.790), float3(0.610, 0.400, 0.700), 0.40);
    // hills, town lights and a power line
    float far = 0.835 - 0.055 * ridge(p.x * 1.7, 40); if (y > far - 0.002) { float3 k = lerp(float3(0.37, 0.27, 0.56), float3(0.62, 0.40, 0.62), saturate(1 - (y - far) / 0.05)); float2 g = floor(p * float2(115, 150)); float lamp = step(0.93, hash(g + 3)) * step(far + 0.018, y); k += lamp * float3(1.0, 0.75, 0.40) * (0.45 + 0.25 * sin(time * 0.6 + hash(g) * 60)); c = lerp(c, k, solid(far - y)); }
    }
    float3 ink = float3(0.105, 0.080, 0.235); float dark = 0;
    for (int n = 0; n < 3; n++) { float px0 = a * (0.075 + 0.335 * n) + 0.05, t = 0.60 + 0.030 * n; float2 r = p - float2(px0, t);
        if (abs(r.x) < 0.09 && r.y > -0.02) { dark = max(dark, solid(max(abs(r.x) - 0.0032, -r.y))); dark = max(dark, solid(max(abs(r.x) - 0.040, abs(r.y - 0.022) - 0.0024))); dark = max(dark, solid(max(abs(r.x) - 0.028, abs(r.y - 0.048) - 0.0022))); }
    }
    float sp = (p.x - a * 0.075 - 0.05) / (a * 0.335), si = floor(sp), f = frac(sp), sag = 0.045 * 4 * f * (1 - f), wy = 0.622 + 0.030 * (si + f);
    for (int w = 0; w < 2; w++) { dark = max(dark, 0.85 * saturate(1.1 - abs(y - wy - sag * (1 + 0.25 * w) - w * 0.026) * res.y * 0.9)); }
    dark = max(dark, solid(near - y));
    c = lerp(c, ink + float3(0.10, 0.04, 0.05) * saturate(1 - (y - near) / 0.05) * step(near, y), dark);
    // petals: three depths
    for (int l = 0; l < 3; l++) {
        float s = l == 0 ? 0.13 : l == 1 ? 0.20 : 0.34, v = 0.020 + 0.018 * l; float2 z = p + float2(time * v * 0.8 + 0.02 * sin(time * 0.5 + p.y * 7), -time * v); float2 id = floor(z / s), m = z / s - id; float h = hash(id + l * 31.7); if (h < 0.52) continue;
        float2 o = m - 0.28 - 0.44 * float2(hash(id + 2.3), hash(id + 8.9)); float ang = h * 40 + time * (0.5 + h) * (h > 0.76 ? 1 : -1), cs = cos(ang), sn = sin(ang); o = float2(o.x * cs - o.y * sn, o.x * sn + o.y * cs) * s;
        float size = 0.0052 + 0.0036 * l, tilt = 0.30 + 0.70 * abs(sin(time * 0.8 + h * 70)); o.y /= tilt; float e = length(o * float2(1, 1.75) + float2(0, 0)) - size * (1 - 0.35 * saturate(o.x / size));
        c = lerp(c, lerp(float3(1.0, 0.72, 0.82), float3(1.0, 0.90, 0.93), h * h), saturate(0.5 - e * res.y / (1 + 0.9 * (l == 2))) * 0.92);
    }
    return saturate(c);
}

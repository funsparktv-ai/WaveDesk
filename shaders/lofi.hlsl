// Lofi: a rainy window at night, city lights out of focus, a cat on the sill.
float3 city(float2 p, float a) {
    float3 c = lerp(float3(0.055, 0.050, 0.150), float3(0.250, 0.120, 0.270), smoothstep(0.05, 0.85, p.y)); c += float3(0.78, 0.36, 0.24) * 0.62 * exp(-pow((p.y - 0.82) / 0.24, 2));
    for (int b = 0; b < 2; b++) { float x = p.x * (b ? 5.0 : 3.2) + b * 4.7, i = floor(x), f = min(frac(x), 1 - frac(x)), h = 0.80 - (b ? 0.36 : 0.56) * (0.25 + 0.75 * hash(float2(i, 21 + b))); c = lerp(c, b ? float3(0.080, 0.055, 0.150) : float3(0.115, 0.080, 0.205), smoothstep(-0.012, 0.012, p.y - h) * smoothstep(0.0, 0.05, f) * 0.80);
        float2 wn = float2(x * 7, p.y * (b ? 46 : 34)), wi = floor(wn), wf = abs(frac(wn) - 0.5); c += step(h + 0.02, p.y) * step(0.70, hash(wi + b * 5.1)) * smoothstep(0.46, 0.12, wf.x) * smoothstep(0.46, 0.12, wf.y) * float3(1.0, 0.66, 0.34) * (b ? 0.34 : 0.20) * (0.5 + 0.5 * hash(wi + 8.8)); }
    for (int l = 0; l < 3; l++) {
        float s = l == 0 ? 0.085 : l == 1 ? 0.125 : 0.21; float2 z = p + l * float2(0.37, 0.21), id = floor(z / s), o = (z / s - id - 0.5) * s; float h = hash(id + l * 17.3), low = smoothstep(0.12, 0.72, (id.y + 0.5) * s - l * 0.21); if (h < 0.80 - 0.42 * low) continue;
        o += (float2(hash(id + 3.1), hash(id + 9.4)) - 0.5) * s * 0.35; float r = s * (0.20 + 0.10 * hash(id + 2.2)), d = length(o) - r, pick = hash(id + 6.6);
        float3 k = pick < 0.42 ? float3(1.0, 0.66, 0.30) : pick < 0.62 ? float3(1.0, 0.36, 0.46) : pick < 0.80 ? float3(0.36, 0.78, 0.95) : pick < 0.92 ? float3(0.80, 0.50, 1.0) : float3(1.0, 0.92, 0.74);
        c += k * smoothstep(0.0035, -0.0035, d) * (0.34 + 0.24 * smoothstep(-r * 0.45, 0, d)) * (0.72 + 0.28 * sin(time * (0.2 + 0.5 * pick) + h * 70)) * (0.55 + 0.45 * low);
    }
    return c;
}
float3 drops(float2 p, float s, float speed, float keep) {      // xy: how the drop bends the view, z: how clear the glass is
    float2 g = p * float2(1 / s, 0.36 / s); float col = floor(g.x), h = hash(float2(col, 7.7)); g.y -= time * speed * (0.6 + 0.8 * h) + h * 20; float2 id = float2(col, floor(g.y)), f = float2(frac(g.x) - 0.5, frac(g.y)); float n = hash(id); if (n < keep) return 0;
    float wob = (hash(id + 3) - 0.5) * 0.5 + 0.10 * sin(p.y * 38 + n * 20), t = frac(time * speed * 0.9 + n), at = 0.62 + 0.24 * sin(6.28 * t + 0.6 * sin(6.28 * t)); float2 o = float2(f.x - wob, (f.y - at) / 0.36), q = o * s;
    float r = 0.0095 * (0.65 + 0.6 * n), d = length(q * float2(1, 0.82)), body = smoothstep(r, r * 0.55, d); float trail = smoothstep(0.0036, 0.0008, abs(q.x)) * step(f.y, at) * smoothstep(0.0, at, f.y) * 0.7;
    return float3(-q / r * body * 0.115 + float2(-q.x * 6 * trail, 0), max(body, trail));
}
float3 scene(float2 px, float stars) {
    float a = res.x / res.y; float2 u = px / res, p = float2(u.x * a, u.y);
    float2 g = floor(p / 0.021), o = (p / 0.021 - g - 0.5) * 0.021 + (float2(hash(g + 1.9), hash(g + 7.3)) - 0.5) * 0.011; float h = hash(g), life = frac(time * 0.045 + h * 9), r = 0.0036 * h * smoothstep(0, 0.1, life) * smoothstep(1, 0.7, life), bead = h > 0.62 ? smoothstep(r, r * 0.4, length(o)) : 0;
    float3 d1 = drops(p, 0.075, 0.115, 0.42), d2 = drops(p + 3.3, 0.048, 0.085, 0.55); float2 bend = d1.xy + d2.xy - o / 0.0036 * bead * 0.085; float clear = saturate(d1.z + d2.z + bead);
    float3 c = city(p + bend, a); c *= 0.95 + 0.75 * clear; c += float3(0.75, 0.72, 0.95) * clear * (0.045 + 0.30 * smoothstep(0.020, 0.075, bend.x + bend.y));
    c += float3(0.60, 0.62, 0.80) * 0.040 * smoothstep(0.80, 1.0, noise(float2(p.x * 170 + p.y * 26, p.y * 5 + time * 9)));      // rain falling outside
    // the sill, warm from a lamp on the left
    float sill = 0.880; float2 lamp = p - float2(a * 0.045, 0.70); float warm = exp(-dot(lamp, lamp) / 0.16); c += float3(1.0, 0.52, 0.22) * 0.34 * warm; float dark = 0, rim = 0; float2 seat = p - float2(a * 0.835, 0.76); c += float3(1.0, 0.56, 0.34) * 0.20 * exp(-dot(seat, seat) / 0.022);
    float top = u.y - sill; if (top > -0.002) { float3 w = lerp(float3(0.200, 0.105, 0.105), float3(0.075, 0.042, 0.075), saturate(top / 0.11)) * (0.80 + 0.35 * fbm(float2(p.x * 3, u.y * 80))); w += float3(1.0, 0.55, 0.25) * 0.42 * exp(-dot(lamp, lamp) / 0.30) * (1 - saturate(top / 0.16)); w += exp(-abs(top) / 0.0016) * float3(0.42, 0.24, 0.20); c = lerp(c, w, solid(-top)); }
    float3 ink = float3(0.040, 0.026, 0.070);
    { // cat
        float2 q = p - float2(a * 0.835, sill); float br = 0.0016 * sin(time * 1.1); float2 b = q - float2(0, -0.060); float cat = length(b / float2(0.052 + br, 0.066 + br)) - 1; cat *= 0.052; cat = min(cat, length((q - float2(0.004, -0.018)) / float2(0.064, 0.024)) * 0.024 - 0.024);
        float tilt = 0.10 * sin(time * 0.21); float2 e = q - float2(-0.008, -0.142); e = float2(e.x * cos(tilt) - e.y * sin(tilt), e.x * sin(tilt) + e.y * cos(tilt)); cat = min(cat, (length(e / float2(0.039, 0.034)) - 1) * 0.034);
        for (int s = -1; s <= 1; s += 2) { float2 w = e - float2(s * 0.024, -0.024); w.x *= s; float tw = 0.004 * pow(saturate(sin(time * 0.9 + s)), 20); cat = min(cat, max(max(-w.y - 0.030 - tw, w.y - 0.012), max(w.x - 0.014 - 0.02 * (w.y - 0.0), -w.x * 0.86 - 0.012 - w.y * 0.62))); }
        float2 t0 = float2(0.046, -0.012); float sw = 0.022 * sin(time * 0.8); float2 t1 = float2(0.098, -0.010), t2 = float2(0.122 + sw * 0.4, -0.040), t3 = float2(0.112 + sw, -0.070); cat = min(cat, min(seg(q, t0, t1), min(seg(q, t1, t2), seg(q, t2, t3))) - 0.0085);
        if (cat < 0.02) { dark = max(dark, solid(cat)); rim += solid(cat) * smoothstep(-0.0065, 0, cat) * saturate(-q.x * 13 + 0.60) * 1.5; }
    }
    { // mug with steam, and two books
        float2 q = p - float2(a * 0.185, sill); float mug = max(abs(q.x) - 0.024 + 0.05 * (q.y + 0.055) * 0, abs(q.y + 0.027) - 0.027); mug = min(mug, abs(length(q - float2(0.027, -0.028)) - 0.013) - 0.0032); dark = max(dark, solid(mug)); rim += solid(mug) * smoothstep(-0.005, 0, mug) * saturate(-q.x * 40 + 0.3);
        float up = -(q.y + 0.056); if (up > 0 && up < 0.17) { float sway = 0.010 * sin(up * 34 - time * 1.1) + 0.006 * sin(up * 61 - time * 1.7), st = exp(-pow((q.x - sway * smoothstep(0, 0.1, up)) / (0.006 + up * 0.075), 2)) * smoothstep(0, 0.02, up) * smoothstep(0.17, 0.04, up); c += float3(0.95, 0.80, 0.72) * st * 0.20 * (0.6 + 0.4 * noise(float2(q.x * 60, up * 26 - time * 0.9))); }
        float2 k = p - float2(a * 0.255, sill); float bk = max(abs(k.x) - 0.066, abs(k.y + 0.009) - 0.009), bk2 = max(abs(k.x - 0.008) - 0.056, abs(k.y + 0.0265) - 0.0075); dark = max(dark, max(solid(bk), solid(bk2))); rim += (solid(bk) * smoothstep(-0.002, 0, bk) + solid(bk2) * smoothstep(-0.002, 0, bk2)) * 0.45;
    }
    c = lerp(c, ink + float3(1.0, 0.56, 0.30) * 0.55 * saturate(rim), dark);
    return saturate(c);
}

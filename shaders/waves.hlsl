// Drifting waves that follow the time of day, with stars, aurora and shooting stars.
static const float2 shape[6] = {
    float2(0.40, 0.115), float2(0.50, 0.120), float2(0.59, 0.110),
    float2(0.68, 0.100), float2(0.77, 0.085), float2(0.87, 0.070) };

float3 sky(float2 px, float x, float y, float stars) {
    float3 img = ramp(0, y * 0.8 + x * 0.2);
    float2 g = (float2(x, y) - glowPos) / float2(0.34, 0.30);
    img += exp(-dot(g, g)) * pal[3].rgb * glowAmt;

    if (stars > 0) {
        float2 cell = floor(px / 30);
        float h = hash(cell);
        if (h > 0.72) {
            float2 at = (cell + 0.15 + 0.7 * float2(hash(cell + 7.1), hash(cell + 3.7))) * 30;
            float r = 0.55 + 0.75 * hash(cell + 11.3);
            float tw = 0.62 + 0.38 * sin(time * (0.5 + 1.6 * hash(cell + 5.9)) + h * 90);
            float2 dv = px - at;
            img += exp(-dot(dv, dv) / (r * r)) * tw * stars * (0.35 + 0.65 * hash(cell + 1.3)) * float3(0.92, 0.90, 1.0);
        }
    }
    if (fx.x > 0) {                                   // aurora: a sharp lower edge that fades upwards in soft streaks
        float yc = 0.27 + 0.05 * sin(x * 4.2 + time * 0.09) + 0.025 * sin(x * 9.7 - time * 0.13), up = yc - y;
        float a = up > 0 ? exp(-up / 0.10) : exp(up / 0.020);
        float st = 0.55 + 0.25 * sin(x * 46 + 3 * sin(time * 0.17 + x * 9)) + 0.20 * sin(x * 83 - time * 0.35);
        float reach = 0.35 + 0.65 * saturate(0.5 + 0.9 * sin(x * 3.1 + time * 0.05 + 1.0));
        img += lerp(float3(0.16, 0.95, 0.66), float3(0.52, 0.30, 1.0), saturate(up / 0.15)) * a * st * reach * fx.x * 0.48;
    }
    if (fx.w >= 0) {
        float2 head = shoot.xy + shoot.zw * fx.w, dir = normalize(shoot.zw), rel = px - head; float back = -dot(rel, dir), off = length(rel + dir * back);
        if (back > -3) img += exp(-off * off / 1.6) * exp(-max(back, 0) / 42) * sin(3.1415927 * saturate(fx.w)) * float3(1.0, 0.97, 0.92);
    }
    return img;
}

float3 scene(float2 px, float stars) {
    float x = px.x / res.x, y = px.y / res.y;
    // Nearest wave first: once a wave hides everything behind it, the rest is skipped. "through" is how much still shows.
    float3 col = 0; float through = 1;
    [loop] for (int i = 5; i >= 0; i--) {
        float amp = shape[i].y, sx = x + fx.y * (i + 1) * 0.0045;   // nearer waves shift more
        float edge = shape[i].x + amp * sin(6.2831853 * 0.62 * sx + ph[i].x)
                   + amp * 0.38 * sin(6.2831853 * 1.27 * sx + ph[i].y) - 0.07 * (x - 0.5) + fx.z * (i + 1) * 0.0028;
        float d = y - edge, mask = saturate(d * res.y / 1.2 + 0.5);
        [branch] if (mask > 0) {
            float3 body = ramp(4 + i * 3, x + d * 0.35);
            body *= 1.10 - 0.62 * pow(saturate(d / 0.30), 0.8);
            body += exp(-max(d, 0) / 0.010) * 0.20 * (body * 0.6 + 0.4);
            col += through * mask * body; through *= 1 - mask;
            if (through < 0.002) break;
        }
        if (d < 0) through *= 1 - 0.42 * exp(d / 0.045);            // shadow on what is behind the crest
    }
    [branch] if (through >= 0.002) col += through * sky(px, x, y, stars);
    float2 v = float2((x - 0.5) / 0.75, (y - 0.5) / 0.75);
    return saturate(col * (1 - 0.22 * dot(v, v)));
}

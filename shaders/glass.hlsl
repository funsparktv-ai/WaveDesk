// The glass widgets and dock, drawn over any background.
float4 ps(float4 pos : SV_Position) : SV_Target {
    float2 p = pos.xy, from = p;
    float inside = 0, depth = 0, shade = 0;
    float2 n = 0;
    float4 paint = 0;
    [loop] for (int k = 0; k <= (int)count; k++) {
        int i = k == (int)count ? 13 : k;                              // the widgets in use, then the dock
        if (glass[i].z <= 0) continue;
        float2 far = abs(p - glass[i].xy) - glass[i].zw; if (max(far.x, far.y) > 46) continue;   // nowhere near this one
        float r = i == 13 ? glass[i].w * 0.64 : min(29, glass[i].w);
        float2 q = abs(p - glass[i].xy) - (glass[i].zw - r);
        float sd = length(max(q, 0)) + min(max(q.x, q.y), 0) - r;
        if (sd < 0.5) {
            inside = saturate(0.5 - sd); depth = max(-sd, 0); paint = tint[i];
            float2 e = max(q, 0);
            n = (dot(e, e) > 0.0001 ? normalize(e) : (q.x > q.y ? float2(1, 0) : float2(0, 1))) * sign(p - glass[i].xy + 0.0001);
            float bend = pow(saturate(1 - depth / 20), 2.2);
            from = p + n * bend * (i == 13 ? 20 : 26);                 // the edge bends the picture behind it, like thick glass
        }
        shade += 0.30 * exp(-max(length(max(abs(p - glass[i].xy - float2(0, 5)) - (glass[i].zw - r), 0)) - r, 0) / 9);
    }
    float3 img = scene(inside > 0 ? from : p, inside > 0 ? 0 : starAmt);
    if (inside > 0) {
        float light = dot(n, normalize(float2(-0.6, -0.8)));
        float3 g = lerp(img, dot(img, float3(0.3, 0.6, 0.1)).xxx, -0.18) * 0.98 + 0.075;     // richer and slightly milky
        g *= 1 - pal[0].a * (1 - paint.a) * (0.35 + 0.65 * saturate(dot(g, float3(0.3, 0.6, 0.1)) * 1.6));     // clear glass is a little darker over bright scenes, so words stay readable
        g = lerp(g, paint.rgb * (0.82 + 0.30 * dot(g, float3(0.3, 0.6, 0.1))) + 0.04, paint.a);
        g += saturate(1 - depth / 1.4) * (0.16 + 0.55 * pow(abs(light), 3));                  // bright rim on two corners
        g += saturate(1 - depth / 9) * 0.10 * saturate(light);                                // soft inner glow
        img = lerp(img * (1 - shade), g, inside);
    } else {
        img *= 1 - min(shade, 0.34);
    }
    float2 c = p - tex.xy;
    if (all(c >= 0) && all(c < tex.zw)) {
        float4 k = widgets.Load(int3(c, 0));
        img = lerp(img, k.rgb, k.a);
    }
    c = p - dock.xy;
    if (dock.z > 0 && all(c >= 0) && all(c < dock.zw)) {
        float4 k = icons.Load(int3(c, 0));
        img = img * (1 - k.a) + k.rgb;                // the dock picture has its colours multiplied by alpha already
    }
    img += (hash(floor(p)) - 0.5) * 0.012;            // fixed fine noise so the gradients do not show bands
    [branch] if (pal[1].a > 0) img = lerp(saturate(img), before.Load(int3(pos.xy, 0)).rgb, pal[1].a);
    return float4(saturate(img), 1);
}

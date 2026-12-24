// Plain colours: a calm gradient that follows the time of day.
float3 scene(float2 px, float stars) {
    float x = px.x / res.x, y = px.y / res.y; float3 c = ramp(0, y * 0.8 + x * 0.2);
    float2 a = (float2(x, y) - float2(0.80, 0.22)) / float2(0.55, 0.60), b = (float2(x, y) - float2(0.12, 0.92)) / float2(0.60, 0.55);
    c = lerp(c, ramp(10, 0.6), 0.55 * exp(-dot(a, a))); c = lerp(c, ramp(13, 0.2), 0.60 * exp(-dot(b, b)));
    return saturate(c);
}

// Shared by every background: the settings sent from WaveDesk and a few small helpers.
cbuffer C : register(b0) {
    float2 res; float glowAmt; float starAmt;
    float4 tex;         // widget texture box: x, y, w, h in pixels
    float2 glowPos; float time; float count;   // count: how many widgets there are
    float4 ph[6];       // per ribbon: main phase, detail phase
    float4 glass[14];   // thirteen widgets and the dock: centre x, y, half width, half height in pixels (0 = off)
    float4 tint[14];    // colour and strength of each piece of glass
    float4 pal[22];     // sky x3, glow, then six ribbons x3, already blended for the time of day
    float4 dock;        // dock picture box: x, y, w (0 = off), h
    float4 fx;          // aurora strength, mouse x and y (-1 to 1), shooting star progress (-1 = none)
    float4 shoot;       // shooting star start x, y and travel x, y in pixels
    float4 fit;         // how a picture or video covers the screen: scale x, y and offset x, y
};
Texture2D<float4> widgets : register(t0);
Texture2D<float4> icons : register(t1);
Texture2D<float4> photo : register(t2);
Texture2D<float4> before : register(t3);      // the last picture of the old background, while a new one takes over
SamplerState soft : register(s0);

float4 vs(uint id : SV_VertexID) : SV_Position {
    float2 p = float2((id << 1) & 2, id & 2);
    return float4(p * float2(2, -2) + float2(-1, 1), 0, 1);
}

float3 ramp(int k, float t) {
    t = saturate(t);
    return t < 0.5 ? lerp(pal[k].rgb, pal[k + 1].rgb, t * 2) : lerp(pal[k + 1].rgb, pal[k + 2].rgb, t * 2 - 1);
}
float hash(float2 p) { return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453); }

float noise(float2 p) {
    float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
    return lerp(lerp(hash(i), hash(i + float2(1, 0)), f.x), lerp(hash(i + float2(0, 1)), hash(i + 1), f.x), f.y);
}
float fbm(float2 p) { return 0.5 * noise(p) + 0.25 * noise(p * 2.03 + 17.1) + 0.125 * noise(p * 4.1 + 5.3) + 0.0625 * noise(p * 8.2 + 9.7); }
float line1(float x, float s) { float i = floor(x), f = frac(x); f = f * f * (3 - 2 * f); return lerp(hash(float2(i, s)), hash(float2(i + 1, s)), f); }   // smooth random line
float ridge(float x, float s) { return 0.55 * line1(x, s) + 0.27 * line1(x * 2.1, s + 1) + 0.13 * line1(x * 4.7, s + 2) + 0.05 * line1(x * 11, s + 3); }
float seg(float2 p, float2 a, float2 b) { float2 q = p - a, d = b - a; return length(q - d * saturate(dot(q, d) / dot(d, d))); }
float solid(float d) { return saturate(0.5 - d * res.y); }      // a crisp edge from a distance in screen heights
float3 starry(float2 px, float amount, float size) {
    float2 cell = floor(px / size); float h = hash(cell); if (h < 0.72) return 0;
    float2 at = (cell + 0.15 + 0.7 * float2(hash(cell + 7.1), hash(cell + 3.7))) * size, dv = px - at; float r = 0.55 + 0.75 * hash(cell + 11.3);
    return exp(-dot(dv, dv) / (r * r)) * (0.62 + 0.38 * sin(time * (0.5 + 1.6 * hash(cell + 5.9)) + h * 90)) * amount * (0.35 + 0.65 * hash(cell + 1.3)) * float3(0.92, 0.90, 1.0);
}

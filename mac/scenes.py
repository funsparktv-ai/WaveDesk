"""Turns the Windows app's scenes (shaders/*.hlsl) into Metal, so both apps always show the same backgrounds. Run by mac/build.sh."""
import os, re, sys
os.chdir(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..")); sys.path.insert(0, os.getcwd())
import web

SCENES = ["waves", "anime", "gaming", "chill", "lofi", "plain"]
HEAD = """// Made by mac/scenes.py from the shaders folder. Change those, not this file.
#include <metal_stdlib>
using namespace metal;
struct U {
    float4 view;        // size in points, pixels per point, time
    float4 light;       // glow position, glow strength, star strength
    float4 more;        // how many pieces of glass, how much of the old picture still shows, shade over clear glass, nothing
    float4 fx, shoot, fit; float4 ph[6]; float4 glass[16]; float4 tint[16]; float4 pal[22];
};
vertex float4 corner(uint id [[vertex_id]]) { float2 p = float2((id << 1) & 2, id & 2); return float4(p * float2(2, -2) + float2(-1, 1), 0, 1); }
static float grain(float2 p) { return fract(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453); }
constexpr sampler soft(filter::linear, address::clamp_to_edge);
"""
# the glass widgets over any scene, the same sums as shaders/glass.hlsl, in points instead of pixels so it is sharp on Retina screens
GLASS = """
fragment float4 draw_NAME(float4 pos [[position]], constant U& u [[buffer(0)]], texture2d<float> photo [[texture(0)]], texture2d<float> before [[texture(1)]]) {
    float2 res = u.view.xy; float k = u.view.z; float2 spot = pos.xy + u.ph[0].zw, p = spot / k, from = p; SETUP
    float inside = 0, depth = 0, shade = 0; float2 n = float2(0); float4 paint = float4(0); int count = int(u.more.x);
    for (int i = 0; i < count; i++) {
        float4 g = u.glass[i]; if (g.z <= 0) continue; float2 away = abs(p - g.xy) - g.zw; if (max(away.x, away.y) > 46) continue;
        float r = min(29.0, min(g.z, g.w)); float2 q = abs(p - g.xy) - (g.zw - r); float sd = length(max(q, float2(0))) + min(max(q.x, q.y), 0.0) - r;
        if (sd * k < 0.5) {
            inside = saturate(0.5 - sd * k); depth = max(-sd, 0.0); paint = u.tint[i]; float2 e = max(q, float2(0));
            n = (dot(e, e) > 0.0001 ? normalize(e) : (q.x > q.y ? float2(1, 0) : float2(0, 1))) * sign(p - g.xy + 0.0001);
            from = p + n * pow(saturate(1 - depth / 20), 2.2) * 26;
        }
        shade += 0.30 * exp(-max(length(max(abs(p - g.xy - float2(0, 5)) - (g.zw - r), float2(0))) - r, 0.0) / 9);
    }
    float3 img = LOOK(inside > 0 ? from : p, inside > 0 ? 0.0 : u.light.w);
    if (inside > 0) {
        float light = dot(n, normalize(float2(-0.6, -0.8))); float3 grey = float3(0.3, 0.6, 0.1);
        float3 g = mix(img, float3(dot(img, grey)), -0.18) * 0.98 + 0.075; g *= 1 - u.more.z * (1 - paint.a) * (0.35 + 0.65 * saturate(dot(g, grey) * 1.6));
        g = mix(g, paint.rgb * (0.82 + 0.30 * dot(g, grey)) + 0.04, paint.a);
        g += saturate(1 - depth / 1.4) * (0.16 + 0.55 * pow(abs(light), 3.0)); g += saturate(1 - depth / 9) * 0.10 * saturate(light);
        img = mix(img * (1 - shade), g, inside);
    } else img *= 1 - min(shade, 0.34);
    if (u.more.w > 0.001) {
        float pulse = u.more.w * (inside > 0 ? 0.04 : 0.14);
        img *= 1.0 + pulse;
    }
    img += (grain(floor(spot)) - 0.5) * 0.012;
    if (u.more.y > 0) img = mix(saturate(img), before.sample(soft, p / res).rgb, u.more.y);
    return float4(saturate(img), 1);
}
"""


def metal(name):
    common = open("shaders/common.hlsl", encoding="utf-8").read(); common = common[common.index("float3 ramp("):]
    s = web.convert(common + open(f"shaders/{name}.hlsl", encoding="utf-8").read())
    s = re.sub(r"\bvec([234])\b", r"float\1", s); s = s.replace("0.5 - d * res.y", "0.5 - d * res.y * scale"); outside = []

    def lift(m): outside.append(m.group(0)); return ""      # tables live outside the scene
    s = re.sub(r"^const float2 shape\[6\] = float2\[6\]\((.*?)\);", lift, s, flags=re.S | re.M); s = re.sub(r"^const float \w+ = [^;]+;", lift, s, flags=re.M)
    top = "\n".join(re.sub(r"^const", "constant", re.sub(r"float2\[6\]\((.*)\);", r"{\1};", o, flags=re.S)) for o in outside)
    body = "struct S_%s { float2 res; float scale, time, glowAmt, starAmt; float2 glowPos; float4 fx, shoot; constant float4* ph; constant float4* pal;\n%s\n};" % (name, s)
    setup = f"S_{name} s; s.res = res; s.scale = k; s.time = u.view.w; s.glowPos = u.light.xy; s.glowAmt = u.light.z; s.starAmt = u.light.w; s.fx = u.fx; s.shoot = u.shoot; s.ph = u.ph; s.pal = u.pal;"
    return f"\n// ---- {name}\n{top}\n{body}\n" + GLASS.replace("NAME", name).replace("SETUP", setup).replace("LOOK", "s.scene")


out = HEAD + "".join(metal(n) for n in SCENES)
out += "\n#define PHOTO(q, s) photo.sample(soft, (q) / res * u.fit.xy + u.fit.zw).rgb\n" + GLASS.replace("NAME", "picture").replace("SETUP", "").replace("LOOK", "PHOTO")
target = sys.argv[1] if len(sys.argv) > 1 else "mac/Scenes.metal"
open(target, "w", encoding="utf-8", newline="\n").write(out); print(f"Made {target}: {len(SCENES) + 1} scenes, {len(out) // 1024} KB")

"""Turns the app's scenes (shaders/*.hlsl) into WebGL for the website, so the two always match. Used by site.py."""
import json, re

SCENES = ["waves", "anime", "gaming", "chill", "lofi"]
HEAD = """#version 300 es
precision highp float;
uniform vec2 res; uniform float time, glowAmt, starAmt; uniform vec2 glowPos; uniform vec4 ph[6], pal[22], fx, shoot;
out vec4 pixel;
float saturate(float x) { return clamp(x, 0., 1.); } vec2 saturate(vec2 x) { return clamp(x, 0., 1.); } vec3 saturate(vec3 x) { return clamp(x, 0., 1.); }
"""
TAIL = """
void main() { vec2 p = vec2(gl_FragCoord.x, res.y - gl_FragCoord.y); pixel = vec4(scene(p, starAmt) + (hash(floor(p)) - 0.5) * 0.012, 1.); }
"""


def keep(t): return re.sub(r"\d", lambda m: chr(0xE000 + int(m.group(0))), t)      # hides whole numbers that must stay whole


def convert(s):
    s = re.sub(r"//[^\n]*", "", s.replace("\r", "")); s = re.sub(r"\[(branch|loop)\]\s*", "", s).replace("static const", "const")
    out, kind = [], "float"      # a function that returns a vector may not return a plain 0
    for line in s.split("\n"):
        m = re.match(r"(float[23]?)\s+\w+\s*\(", line)
        if m: kind = m.group(1)
        out.append(re.sub(r"\breturn 0;", f"return {kind}(0);", line) if kind != "float" else line)
    s = re.sub(r"\b(float[234]) (\w+) = 0([;,])", r"\1 \2 = \1(0)\3", "\n".join(out)); s = re.sub(r"const float2 shape\[6\] = \{(.*?)\};", r"const float2 shape[6] = float2[6](\1);", s, flags=re.S)
    loops = set()

    def loop(m):                 # counters stay whole, with a decimal copy for the sums
        v, a, cond, step = m.groups(); loops.add(v); w = lambda t: keep(re.sub(rf"\b{v}\b", v + "_", t)); return f"for (int {v}_ = {keep(a)}; {w(cond)}; {w(step)}) {{ float {v} = float({v}_);"
    s = re.sub(r"for \(int (\w+) = ([^;]+); ([^;]+); ([^)]+)\) \{", loop, s)
    s = re.sub(r"\[([^\]]+)\]", lambda m: "[int(" + m.group(1) + ")]" if re.search(r"[a-z]", m.group(1)) else keep(m.group(0)), s)
    s = re.sub(r"\bfloat([234])\b", lambda m: "vec" + keep(m.group(1)), s)
    for v in loops: s = re.sub(rf"(?<![\w.])\b{v}\b \?", v + " > 0.5 ?", s)
    s = re.sub(r"(?<![\w.])(\d+)(?![\w.])", r"\1.", s); s = re.sub(r"\((\w+ == [\d.]+)\)", r"float(\1)", s).replace("int k, float t)", "float k, float t)")
    s = re.sub("[\ue000-\ue009]", lambda m: str(ord(m.group(0)) - 0xE000), s)
    return s.replace("lerp(", "mix(").replace("frac(", "fract(")


def build():
    common = open("shaders/common.hlsl", encoding="utf-8").read(); common = common[common.index("float3 ramp("):]
    return {n: HEAD + convert(common + open(f"shaders/{n}.hlsl", encoding="utf-8").read()) + TAIL for n in SCENES}


RUN = """
// Draws the scene behind the page with the same code as the app. Without WebGL, or with reduced motion, the still picture stays.
const NIGHT = '%s'.split(' ').flatMap(h => [0, 2, 4].map(i => parseInt(h.substr(i, 2), 16) / 255).concat(1))
const P = [0.3, 1.5, 2.6, 3.9, 5.0, 6.1], V = [0.030, -0.037, 0.044, -0.040, 0.050, -0.043]
export function live(box, first) {
  if (matchMedia('(prefers-reduced-motion: reduce)').matches) return () => {}
  const c = document.createElement('canvas'); c.width = 1366; c.height = 768; c.setAttribute('aria-hidden', 'true')
  const g = c.getContext('webgl2', { alpha: false, antialias: false, powerPreference: 'low-power' }); if (!g) return () => {}
  box.append(c)
  const made = {}, shader = (t, s) => { const h = g.createShader(t); g.shaderSource(h, s); g.compileShader(h); return h }
  const top = shader(g.VERTEX_SHADER, '#version 300 es\\nvoid main() { vec2 p = vec2((gl_VertexID << 1) & 2, gl_VertexID & 2); gl_Position = vec4(p * 2. - 1., 0., 1.); }')
  let now = null, t = 20, last = 0, seen = true, lost = false, asked = false, mx = 0, my = 0, tx = 0, ty = 0, star = -1, path = [0, 0, 0, 0], next = 8
  function get(name) {
    if (made[name]) return made[name]
    const p = g.createProgram(); g.attachShader(p, top); g.attachShader(p, shader(g.FRAGMENT_SHADER, SCENES[name])); g.linkProgram(p)
    if (!g.getProgramParameter(p, g.LINK_STATUS)) return null
    const u = {}; for (const n of ['res', 'time', 'glowAmt', 'starAmt', 'glowPos', 'ph', 'pal', 'fx', 'shoot']) u[n] = g.getUniformLocation(p, n)
    return made[name] = { p, u }
  }
  function draw() {
    const { p, u } = now; g.useProgram(p); g.uniform2f(u.res, c.width, c.height); g.uniform1f(u.time, t); g.uniform1f(u.starAmt, 1); g.uniform1f(u.glowAmt, 0.55 + 0.08 * Math.sin(t * 0.21)); g.uniform2f(u.glowPos, 0.74, 0.24)
    const ph = []; for (let i = 0; i < 6; i++) ph.push(P[i] + 0.55 * Math.sin(t * Math.abs(V[i]) * 1.9 + i) + t * V[i], P[i] * 1.7 - t * V[i] * 1.6, 0, 0)
    if (u.ph) g.uniform4fv(u.ph, ph); if (u.pal) g.uniform4fv(u.pal, NIGHT); if (u.fx) g.uniform4f(u.fx, 0.88, mx, my, star); if (u.shoot) g.uniform4fv(u.shoot, path); g.drawArrays(g.TRIANGLES, 0, 3)
  }
  const ask = () => { if (!asked) { asked = true; requestAnimationFrame(step) } }
  function step(ms) {
    asked = false
    if (!now || !seen || lost || document.hidden) { last = 0; return }
    ask(); if (last && ms - last < 30) return      // about 30 pictures a second, like the app
    const dt = last ? Math.min(0.1, (ms - last) / 1000) : 0; last = ms; t += dt; mx += (tx - mx) * 0.06; my += (ty - my) * 0.06
    if (star >= 0) { star += dt; if (star > 1) { star = -1; next = t + 8 + Math.random() * 16 } } else if (t > 20 + next && t > next) { star = 0; const l = Math.random() < 0.5; path = [c.width * (l ? 0.1 + 0.4 * Math.random() : 0.9 - 0.4 * Math.random()), c.height * 0.08, (l ? 1 : -1) * (230 + 170 * Math.random()), 80 + 90 * Math.random()] }
    draw(); c.classList.add('on')
  }
  function show(name) { c.classList.remove('on'); setTimeout(() => { now = SCENES[name] ? get(name) : null; t = 20; star = -1; next = 8; last = 0; if (now) ask() }, now ? 260 : 0) }
  addEventListener('pointermove', e => { tx = e.clientX / innerWidth * 2 - 1; ty = e.clientY / innerHeight * 2 - 1 }, { passive: true })
  document.addEventListener('visibilitychange', ask); new IntersectionObserver(e => { seen = e[0].isIntersecting; if (seen) ask() }).observe(box)
  c.addEventListener('webglcontextlost', () => { lost = true; c.classList.remove('on') }); show(first); return show
}
"""


def write():
    pal = re.search(r'string\[\] Night = "([0-9a-f ]+)"', open("WaveDesk.cs", encoding="utf-8").read()).group(1)
    open("docs/scenes.js", "w", encoding="utf-8", newline="\n").write("// Made by site.py from the app's own shaders. Change those, not this file.\nconst SCENES = " + json.dumps(build(), indent=1) + "\n" + RUN.replace("%s", pal).replace("\\\\n", "\\n"))

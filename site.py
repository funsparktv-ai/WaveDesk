"""Builds the website in docs/ from SETUP.md, PRIVACY.md, TERMS.md and the home page below. Run: python site.py"""
import html, re
import web

SCENES = ["waves", "anime", "gaming", "chill", "lofi"]
REPO = "https://github.com/funsparktv-ai/WaveDesk"


def inline(s):
    s = html.escape(s, quote=False)
    s = re.sub(r"\*\*(.+?)\*\*", r"<strong>\1</strong>", s)
    s = s.replace("(PRIVACY.md)", "(privacy.html)").replace("(TERMS.md)", "(terms.html)").replace("(LICENSE)", f"({REPO}/blob/main/LICENSE)")
    s = re.sub(r"`(.+?)`", r"<code>\1</code>", s)
    return re.sub(r"\[(.+?)\]\((.+?)\)", r'<a href="\2">\1</a>', s)


def convert(md):
    out = []
    for block in re.split(r"\n\s*\n", md.strip()):
        l = block.split("\n")
        if l[0].startswith("#"):
            n = len(l[0]) - len(l[0].lstrip("#")); out.append(f"<h{n}>{inline(l[0][n:].strip())}</h{n}>")
        elif l[0].startswith("- "): out.append("<ul>\n" + "\n".join(f"<li>{inline(x[2:])}</li>" for x in l) + "\n</ul>")
        elif re.match(r"\d+\. ", l[0]): out.append("<ol>\n" + "\n".join("<li>" + inline(re.sub(r"^\d+\. ", "", x)) + "</li>" for x in l) + "\n</ol>")
        elif l[0].startswith("|"):
            rows = [[c.strip() for c in x.strip("|").split("|")] for x in l]; head, body = rows[0], rows[2:]
            out.append('<div class="scroll"><table>\n<tr>' + "".join(f"<th>{inline(c)}</th>" for c in head) + "</tr>\n" + "\n".join("<tr>" + "".join(f"<td>{inline(c)}</td>" for c in r) + "</tr>" for r in body) + "\n</table></div>")
        else: out.append(f"<p>{inline(' '.join(l))}</p>")
    return "\n".join(out)


def art(scene):
    moon = " moon" if scene in ("chill", "gaming") else ""
    return f'<img class="art left" src="img/{scene}-left.webp" alt=""><img class="art right{moon}" src="img/{scene}-right.webp" alt="">'


def page(title, about, scene, body):
    return f'''<!doctype html>
<html lang="en" data-scene="{scene}">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>{title}</title>
<meta name="description" content="{about}">
<link rel="icon" href="img/icon.png">
<link rel="stylesheet" href="style.css">
</head>
<body>
{body}
<footer><div class="wrap"><a href="index.html">WaveDesk</a><a href="setup.html">Set up</a><a href="privacy.html">Privacy</a><a href="terms.html">Terms</a><a href="{REPO}/blob/main/LICENSE">Licence</a><a href="{REPO}">GitHub</a><span>Weather data by Open-Meteo. Not affiliated with Microsoft, Google or Meta</span></div></footer>
</body>
</html>
'''


BAR = '<header class="wrap"><a class="name" href="index.html">WaveDesk</a><a href="setup.html">Set up</a><a href="privacy.html">Privacy</a><a href="terms.html">Terms</a></header>'

for name, title, about, scene in (("setup", "Set up WaveDesk", "How to install WaveDesk, or run it from a folder, on Windows 10 and 11.", "chill"), ("privacy", "Privacy policy", "What WaveDesk keeps on your PC, and the few things it sends.", "waves"), ("terms", "Terms of use", "What you can and can't do with WaveDesk.", "lofi")):
    body = f'<div class="page"><div class="scenes"><img class="on" src="img/{scene}.webp" alt=""></div>\n{BAR}\n<main class="window doc">{art(scene)}\n{convert(open(name.upper() + ".md", encoding="utf-8").read())}\n</main></div>\n<script type="module">import {{ live }} from "./scenes.js"; live(document.querySelector(".scenes"), "{scene}")</script>'
    open(f"docs/{name}.html", "w", encoding="utf-8", newline="\n").write(page("Set up WaveDesk" if name == "setup" else f"{title} - WaveDesk", about, scene, body))

tiles = "\n".join(f'<button class="tile" data-to="{s}" aria-pressed="{str(s == "anime").lower()}"><img src="img/{s}-small.webp" alt="" width="480" height="270">{s.capitalize()}</button>' for s in SCENES)
back = "".join(f'<img data-scene-img="{s}" {"class=on" if s == "anime" else "loading=lazy"} src="img/{s}.webp" alt="">' for s in SCENES)
home = f'''<div class="hero"><div class="scenes">{back}</div>
{BAR}
<main class="wrap">
<div class="text"><h1>Give your Windows desktop a place to be</h1>
<p>Moving scenes with their own music, glass widgets, and a dock that opens your folders when you point at them</p>
<div class="get"><a class="main" href="{REPO}/releases/latest/download/WaveDesk-Setup.exe">Download setup</a><a href="{REPO}/releases/latest/download/WaveDesk-Standalone.zip">Standalone zip</a></div>
<p class="soon">Free, for Windows 10 and 11. New here? Read the <a href="setup.html">setup guide</a></p></div>
<section class="window picker" aria-label="Try a scene">{art("anime")}
<h2>Pick a background</h2>
<div class="tiles">
{tiles}
</div>
</section>
</main></div>
<section class="wrap about"><div class="shot"><h2>What's on the desktop</h2><img src="img/desktop.webp" alt="WaveDesk with the Chill scene, showing a clock, calendar, countdown, to-do list and the dock" width="1366" height="768"></div>
<dl>
<div><dt>Five scenes, or your own</dt><dd>Waves, Anime, Gaming, Chill and Lofi move slowly behind your widgets. You can also use a video, a GIF, a picture, or the wallpaper you already have</dd></div>
<div><dt>Music made for each scene</dt><dd>Every scene has an original track. It's off until you turn it on, and it goes quiet for games, films and other players</dd></div>
<div><dt>Widgets you move around</dt><dd>Clock, calendar, weather, to-do, countdown, music, YouTube, Instagram and more, in four sizes. Save an arrangement and switch between them</dd></div>
<div><dt>A dock for your folders</dt><dd>Point at a folder to see what's inside. Alt + Space finds any app, does sums, and adds tasks</dd></div>
<div><dt>Quiet when you're busy</dt><dd>Drawing stops when a window covers the desktop, the PC is locked or the screen is off</dd></div>
<div><dt>No account</dt><dd>Your settings and files stay on your PC. The <a href="privacy.html">privacy policy</a> lists the few things a widget can send</dd></div>
</dl></section>
<script type="module">
import {{ live }} from "./scenes.js"
const show = live(document.querySelector(".scenes"), "anime")
const root = document.documentElement, left = document.querySelector('.art.left'), right = document.querySelector('.art.right')
document.querySelectorAll('.tile').forEach(t => t.addEventListener('click', () => {{
  const s = t.dataset.to
  if (root.dataset.scene === s) return
  root.dataset.scene = s; show(s)
  document.querySelectorAll('.tile').forEach(o => o.setAttribute('aria-pressed', o === t))
  document.querySelectorAll('[data-scene-img]').forEach(i => i.classList.toggle('on', i.dataset.sceneImg === s))
  left.src = `img/${{s}}-left.webp`; right.src = `img/${{s}}-right.webp`
  right.classList.toggle('moon', s === 'chill' || s === 'gaming')
}}))
</script>'''
open("docs/index.html", "w", encoding="utf-8", newline="\n").write(page("WaveDesk, moving scenes and widgets for Windows 10 and 11", "Moving scenes with their own music, glass widgets and a dock for Windows 10 and 11.", "anime", home))
web.write()
print("Built docs/index.html, docs/setup.html, docs/privacy.html and docs/terms.html")

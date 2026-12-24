"""Draws the desktop folder icons. Usage: python icons.py <out dir> [preview.png]"""
import os
import sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

OUT = sys.argv[1]
S = 1024
WHITE = (255, 255, 255, 255)


def grad(a, b):
    y, x = np.mgrid[0:S, 0:S] / (S - 1)
    t = np.clip((x * 0.35 + y * 0.65), 0, 1)[..., None]
    rgb = np.array(a) * (1 - t) + np.array(b) * t
    return Image.fromarray(np.dstack([rgb, np.full((S, S), 255)]).astype(np.uint8), "RGBA")


def shape(fn):
    m = Image.new("L", (S, S), 0)
    fn(ImageDraw.Draw(m))
    return m


def back(d):
    d.rounded_rectangle((90, 170, 470, 420), 70, fill=255)
    d.rounded_rectangle((90, 250, 934, 800), 90, fill=255)


def front(d):
    d.rounded_rectangle((60, 350, 964, 880), 110, fill=255)


def controller(d):
    d.rounded_rectangle((290, 490, 734, 720), 115, fill=255)
    d.ellipse((262, 560, 430, 790), fill=255)
    d.ellipse((594, 560, 762, 790), fill=255)
    d.rectangle((372, 578, 402, 668), fill=0)
    d.rectangle((342, 608, 432, 638), fill=0)
    d.ellipse((600, 565, 644, 609), fill=0)
    d.ellipse((646, 621, 690, 665), fill=0)


def brush(d):
    d.line((690, 470, 520, 652), fill=255, width=62)
    d.ellipse((659, 439, 721, 501), fill=255)
    d.ellipse((400, 625, 560, 785), fill=255)
    d.polygon([(330, 790), (425, 650), (520, 780)], fill=255)
    d.line((474, 600, 572, 692), fill=0, width=20)


def chat(d):
    d.rounded_rectangle((300, 470, 724, 722), 100, fill=255)
    d.polygon([(378, 690), (378, 806), (500, 700)], fill=255)
    for x in (408, 512, 616):
        d.ellipse((x - 27, 569, x + 27, 623), fill=0)


def projects(d):
    d.polygon([(512, 440), (742, 545), (512, 650), (282, 545)], fill=255)
    for y in (90, 170):
        d.line([(282, 545 + y), (512, 650 + y), (742, 545 + y)], fill=255, width=40, joint="curve")


def bots(d):
    d.rounded_rectangle((316, 540, 708, 790), 80, fill=255)
    d.line((512, 470, 512, 545), fill=255, width=30)
    d.ellipse((480, 425, 544, 489), fill=255)
    d.rounded_rectangle((262, 610, 296, 720), 17, fill=255)
    d.rounded_rectangle((728, 610, 762, 720), 17, fill=255)
    d.ellipse((394, 612, 456, 674), fill=0)
    d.ellipse((568, 612, 630, 674), fill=0)
    d.rounded_rectangle((440, 712, 584, 738), 13, fill=0)


def code(d):
    d.line([(400, 500), (282, 615), (400, 730)], fill=255, width=52, joint="curve")
    d.line([(624, 500), (742, 615), (624, 730)], fill=255, width=52, joint="curve")
    d.line((556, 470, 468, 760), fill=255, width=46)


def media(d):
    d.ellipse((347, 450, 677, 780), fill=255)
    d.polygon([(465, 530), (465, 700), (610, 615)], fill=0)


def tools(d):
    """A wrench (sliders looked like a settings button)."""
    d.line((400, 745, 625, 500), fill=255, width=78)
    d.ellipse((347, 692, 453, 798), fill=255)
    d.ellipse((545, 398, 737, 590), fill=255)
    d.line((641, 494, 742, 384), fill=0, width=70)
    d.ellipse((606, 459, 676, 529), fill=0)
    d.ellipse((380, 725, 420, 765), fill=0)


def gear(d):
    for n in range(8):
        a = n * np.pi / 4
        d.line((512 - np.cos(a) * 172, 615 - np.sin(a) * 172, 512 + np.cos(a) * 172, 615 + np.sin(a) * 172), fill=255, width=70)
    d.ellipse((382, 485, 642, 745), fill=255)
    d.ellipse((450, 553, 574, 677), fill=0)


def lens(d):
    d.ellipse((352, 455, 612, 715), fill=255)
    d.ellipse((412, 515, 552, 655), fill=0)
    d.line((580, 683, 690, 793), fill=255, width=70)
    d.ellipse((655, 758, 725, 828), fill=255)


def make(name, a, b, dark, sym):
    img = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    sh = shape(front).filter(ImageFilter.GaussianBlur(26)).point(lambda v: int(v * 0.45))
    img.paste((10, 8, 30, 255), (0, 22), sh)
    img.paste(grad(dark, a), (0, 0), shape(back))
    f = shape(front)
    img.paste(grad(a, b), (0, 0), f)
    # bright line along the top edge of the front
    edge = Image.fromarray(np.clip(np.asarray(f, np.int16) - np.asarray(f.transform((S, S), Image.AFFINE, (1, 0, 0, 0, 1, -10)), np.int16), 0, 255).astype(np.uint8))
    img.paste(WHITE, (0, 0), edge.point(lambda v: int(v * 0.45)))
    img.paste(WHITE, (0, 0), shape(sym).filter(ImageFilter.GaussianBlur(1.5)))
    img.save(os.path.join(OUT, name + ".ico"), sizes=[(n, n) for n in (256, 128, 64, 48, 32, 24, 16)])
    return img.resize((256, 256), Image.LANCZOS)


SETS = [
    ("Projects", (255, 158, 112), (232, 84, 96), (170, 58, 70), projects),
    ("Bots", (72, 200, 222), (36, 118, 200), (28, 86, 150), bots),
    ("Code", (112, 108, 246), (58, 48, 190), (42, 36, 146), code),
    ("Games", (150, 92, 246), (88, 44, 190), (70, 36, 150), controller),
    ("Create", (255, 122, 160), (206, 58, 140), (150, 40, 110), brush),
    ("Social", (92, 142, 255), (52, 74, 205), (38, 54, 150), chat),
    ("Media", (232, 96, 200), (142, 44, 176), (106, 34, 134), media),
    ("Tools", (255, 196, 96), (226, 120, 52), (168, 86, 36), tools),
]
tiles = [make(*s) for s in SETS]


def dock(name, a, b, _dark, sym):
    """Rounded square version for the glass dock."""
    m = Image.new("L", (S, S), 0)
    ImageDraw.Draw(m).rounded_rectangle((0, 0, S - 1, S - 1), int(S * 0.235), fill=255)
    img = grad(a, b)
    k = 1 / 1.42  # enlarge the symbol and centre it (it is drawn around 512, 615)
    g = shape(sym).transform((S, S), Image.AFFINE, (k, 0, 512 - 512 * k, 0, k, 615 - 512 * k), Image.BICUBIC)
    sh = g.filter(ImageFilter.GaussianBlur(22)).point(lambda v: int(v * 0.28))
    img.paste((20, 10, 50, 255), (0, 16), sh)
    img.paste(WHITE, (0, 0), g)
    # glossy light from the top and a thin bright rim
    y = np.linspace(1, 0, S)[:, None] ** 2.6 * 60
    img.paste(WHITE, (0, 0), Image.fromarray(np.broadcast_to(y, (S, S)).astype(np.uint8)))
    rim = Image.new("L", (S, S), 0)
    ImageDraw.Draw(rim).rounded_rectangle((6, 6, S - 7, S - 7), int(S * 0.23), outline=110, width=12)
    img.paste(WHITE, (0, 0), rim)
    img.putalpha(m)
    os.makedirs(os.path.join(OUT, "dock"), exist_ok=True)
    img.resize((160, 160), Image.LANCZOS).save(os.path.join(OUT, "dock", name + ".png"))


def bolt(d):
    d.polygon([(566, 400), (372, 650), (494, 650), (452, 830), (654, 566), (528, 566)], fill=255)


for s in SETS + [("Search", (112, 198, 240), (40, 104, 190), None, lens), ("Game mode", (120, 236, 170), (18, 132, 128), None, bolt), ("Settings and widgets", (150, 156, 196), (70, 74, 122), None, gear)]:
    dock(*s)
if len(sys.argv) > 2:  # optional preview sheet
    sheet = Image.new("RGBA", (4 * 266, 2 * 250), (34, 26, 82, 255))
    for i, t in enumerate(tiles):
        sheet.alpha_composite(t, (5 + i % 4 * 266, i // 4 * 250))
    sheet.convert("RGB").save(sys.argv[2])


def app_icon():
    """WaveDesk's own icon: three waves on a rounded square."""
    x = np.linspace(0, 1, S)[None, :]
    y = np.linspace(0, 1, S)[:, None]
    img = np.array((40, 30, 104)) * (1 - y[..., None]) + np.array((92, 44, 140)) * y[..., None]
    img = np.broadcast_to(img, (S, S, 3)).copy()
    for base, ph, a, b in ((0.40, 0.4, (110, 70, 220), (236, 92, 160)), (0.57, 2.2, (70, 84, 226), (255, 132, 146)), (0.75, 4.1, (44, 52, 172), (150, 74, 196))):
        d = y - (base + 0.085 * np.sin(x * 5.2 + ph))
        img = np.where((d < 0)[..., None], img * (1 - 0.35 * np.exp(np.minimum(d, 0) / 0.05))[..., None], img)
        col = (np.array(a) * (1 - x[..., None]) + np.array(b) * x[..., None]) * (1.12 - 0.5 * np.clip(d / 0.35, 0, 1))[..., None] + 38 * np.exp(-np.maximum(d, 0) / 0.012)[..., None]
        m = np.clip(d * S / 2 + 0.5, 0, 1)[..., None]
        img = img * (1 - m) + col * m
    pic = Image.fromarray(np.clip(img, 0, 255).astype(np.uint8), "RGB").convert("RGBA")
    m = Image.new("L", (S, S), 0)
    ImageDraw.Draw(m).rounded_rectangle((28, 28, S - 29, S - 29), int(S * 0.22), fill=255)
    pic.putalpha(m)
    pic.save(os.path.join(OUT, "wavedesk.ico"), sizes=[(n, n) for n in (256, 128, 64, 48, 32, 24, 16)])


app_icon()

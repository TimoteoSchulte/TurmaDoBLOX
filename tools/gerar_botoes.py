"""Arte dos botões de habilidade no estilo do Among Us: ícone grande, contorno preto grosso, cores chapadas,
um brilho simples e sombra embaixo. O texto embaixo do botão é escrito pelo próprio jogo (fonte do jogo).
Uso: python -I tools/gerar_botoes.py  (grava em TurmaDoBlox/Assets/Buttons, 256x256)"""
import math
import os
from PIL import Image, ImageDraw, ImageFilter

S, OUT = 512, 256
K = (20, 20, 24, 255)  # contorno
W = 26
HERE = os.path.dirname(os.path.abspath(__file__))
DEST = os.path.join(HERE, "..", "TurmaDoBlox", "Assets", "Buttons")
WHITE, LGRAY, GRAY, DGRAY = (245, 245, 248, 255), (205, 210, 218, 255), (150, 156, 166, 255), (95, 100, 110, 255)


def new():
    im = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    return im, ImageDraw.Draw(im)


def poly(d, pts, fill, w=W):
    d.polygon(pts, fill=fill)
    d.line(pts + [pts[0]], fill=K, width=w, joint="curve")
    for p in pts:
        d.ellipse([p[0] - w / 2, p[1] - w / 2, p[0] + w / 2, p[1] + w / 2], fill=K)


def ell(d, b, fill, w=W):
    d.ellipse(b, fill=fill, outline=K, width=w)


def rrect(d, b, r, fill, w=W):
    d.rounded_rectangle(b, radius=r, fill=fill, outline=K, width=w)


def line(d, pts, color, w):
    d.line(pts, fill=K, width=w + 26, joint="curve")
    d.line(pts, fill=color, width=w, joint="curve")


# Cor de destaque de cada botão (cor da função). Estudado dos botões originais (BepInEx/TB_Referencias):
# objeto quase todo cinza, a cor vai num respingo atrás, e contorno duplo tipo adesivo (preto, branco, preto fino).
ACCENT = {
    "Portal": (246, 200, 30), "Coletar": (240, 125, 13), "Analisar": (240, 125, 13),
    "Armadilha": (17, 127, 45), "Soltar": (17, 127, 45), "Fotossintese": (17, 127, 45),
    "Pichar": (80, 239, 57), "Reportar": (80, 239, 57), "Historico": (80, 239, 57),
    "Metamorfose": (123, 47, 190), "Controle": (123, 47, 190),
    "RastrosFalsos": (197, 17, 17), "ZZZ": (113, 73, 30), "Incendio": (240, 125, 13),
}


def splash(color):
    """Respingo espinhoso atrás do objeto (como o do botão Notificar)."""
    im = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    pts = []
    n = 18
    for i in range(n * 2):
        a = i * math.pi / n
        r = 235 if i % 2 == 0 else 175 + 25 * math.sin(i * 1.7)
        pts.append((256 + r * math.cos(a), 256 + r * math.sin(a)))
    dark = tuple(int(c * 0.6) for c in color) + (255,)
    d.polygon(pts, fill=dark)
    inner = [(256 + (x - 256) * 0.86, 256 + (y - 256) * 0.86) for x, y in pts]
    d.polygon(inner, fill=color + (255,))
    return im


def desaturate(im, keep=0.18):
    """Deixa o objeto quase cinza (mantém um pouco da cor), como os botões do jogo."""
    r, g, b, a = im.split()
    gray = Image.merge("RGB", (r, g, b)).convert("L")
    # clareia os preenchimentos (objeto branco/cinza-claro) e mantém o contorno preto
    gray = gray.point(lambda v: v if v < 50 else int(150 + (v - 50) * 0.5))
    gray_rgb = Image.merge("RGB", (gray, gray, gray))
    mixed = Image.blend(gray_rgb, Image.merge("RGB", (r, g, b)), keep)
    out = mixed.convert("RGBA")
    out.putalpha(a)
    return out


def sticker(im):
    """Contorno duplo de adesivo em volta de tudo: branco grosso e linha escura fina por fora."""
    a = im.split()[3].point(lambda v: 255 if v > 40 else 0)
    white = a.filter(ImageFilter.MaxFilter(25))
    dark = white.filter(ImageFilter.MaxFilter(9))
    out = Image.new("RGBA", im.size, (0, 0, 0, 0))
    out.paste((40, 40, 46, 255), mask=dark)
    out.paste((250, 250, 252, 255), mask=white)
    out.alpha_composite(im)
    return out


def save(im, name):
    accent = ACCENT.get(name, (200, 200, 200))
    # O objeto fica menor e por cima de um respingo colorido.
    obj = desaturate(im).resize((400, 400), Image.LANCZOS)
    art = splash(accent)
    art.alpha_composite(obj, (56, 56))
    art = sticker(art.resize((440, 440), Image.LANCZOS))
    canvas = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    canvas.alpha_composite(art, (36, 36))
    canvas.resize((OUT, OUT), Image.LANCZOS).save(os.path.join(DEST, name + ".png"))


def spiral(d, cx, cy, r, color):
    for arm in range(3):
        pts = []
        for i in range(50):
            t = i / 49
            a = arm * 2 * math.pi / 3 + t * 3.3
            rr = 12 + t * r
            pts.append((cx + rr * math.cos(a), cy + rr * 0.8 * math.sin(a)))
        d.line(pts, fill=color, width=20, joint="curve")


def portal():
    im, d = new()
    ell(d, [50, 90, 462, 422], (245, 200, 30, 255))
    ell(d, [100, 130, 412, 382], (255, 232, 110, 255), 16)
    spiral(d, 256, 256, 135, (205, 135, 10, 255))
    ell(d, [228, 234, 284, 278], WHITE, 10)
    save(im, "Portal")


def coletar():  # seringa com sangue
    im, d = new()
    ang = math.radians(-45)
    ux, uy = math.cos(ang), math.sin(ang)
    vx, vy = -uy, ux

    def P(a, b):
        return (256 + ux * a + vx * b, 256 + uy * a + vy * b)

    poly(d, [P(-130, -55), P(110, -55), P(110, 55), P(-130, 55)], (235, 245, 255, 255))
    d.polygon([P(-110, -38), P(20, -38), P(20, 38), P(-110, 38)], fill=(210, 30, 40, 255))
    for t in (-60, -20, 20, 60):
        d.line([P(t, -55), P(t, -25)], fill=K, width=10)
    poly(d, [P(110, -22), P(215, -6), P(215, 6), P(110, 22)], LGRAY)
    poly(d, [P(-130, -30), P(-190, -30), P(-190, 30), P(-130, 30)], GRAY)
    poly(d, [P(-190, -75), P(-215, -75), P(-215, 75), P(-190, 75)], DGRAY)
    save(im, "Coletar")


def analisar():  # lupa sobre DNA
    im, d = new()
    for i in range(9):
        y = 120 + i * 32
        x1 = 150 + 60 * math.sin(i * 0.8)
        x2 = 300 - 60 * math.sin(i * 0.8)
        d.line([(x1, y), (x2, y)], fill=(80, 220, 120, 255), width=12)
    line(d, [(150 + 60 * math.sin(i * 0.4), 110 + i * 16) for i in range(19)], (60, 170, 230, 255), 16)
    line(d, [(300 - 60 * math.sin(i * 0.4), 110 + i * 16) for i in range(19)], (230, 70, 80, 255), 16)
    line(d, [(330, 330), (440, 440)], DGRAY, 40)
    ell(d, [230, 220, 390, 380], (190, 230, 255, 255), 28)
    save(im, "Analisar")


def vine_ring(d, color=(70, 170, 60, 255)):
    d.ellipse([86, 86, 426, 426], outline=K, width=W + 18)
    d.ellipse([86, 86, 426, 426], outline=(40, 120, 40, 255), width=18)
    for i in range(12):
        a = i * 2 * math.pi / 12
        x, y = 256 + 170 * math.cos(a), 256 + 170 * math.sin(a)
        g = a + math.pi / 2
        poly(d, [(x + 58 * math.cos(g), y + 58 * math.sin(g)), (x + 24 * math.cos(g + 1.6), y + 24 * math.sin(g + 1.6)),
                 (x - 58 * math.cos(g), y - 58 * math.sin(g)), (x + 24 * math.cos(g - 1.6), y + 24 * math.sin(g - 1.6))], color, 18)


def armadilha():
    im, d = new()
    vine_ring(d)
    ell(d, [200, 200, 312, 312], (120, 80, 40, 255))
    save(im, "Armadilha")


def soltar():  # vinhas + tesoura
    im, d = new()
    vine_ring(d, (120, 190, 100, 255))
    ell(d, [120, 300, 210, 390], (220, 60, 60, 255))
    ell(d, [300, 300, 390, 390], (220, 60, 60, 255))
    line(d, [(190, 320), (340, 150)], LGRAY, 26)
    line(d, [(322, 320), (172, 150)], LGRAY, 26)
    save(im, "Soltar")


def fotossintese():  # sol + folha
    im, d = new()
    for i in range(10):
        a = i * math.pi / 5
        poly(d, [(256 + 150 * math.cos(a - 0.15), 200 + 150 * math.sin(a - 0.15)), (256 + 215 * math.cos(a), 200 + 215 * math.sin(a)),
                 (256 + 150 * math.cos(a + 0.15), 200 + 150 * math.sin(a + 0.15))], (255, 200, 40, 255), 16)
    ell(d, [126, 70, 386, 330], (255, 220, 70, 255))
    poly(d, [(256, 470), (150, 380), (170, 280), (256, 250), (342, 280), (362, 380)], (80, 190, 70, 255))
    d.line([(256, 460), (256, 270)], fill=(40, 120, 40, 255), width=14)
    save(im, "Fotossintese")


def pichar():  # lata de spray
    im, d = new()
    rrect(d, [160, 170, 352, 480], 30, (80, 239, 57, 255))
    rrect(d, [160, 260, 352, 345], 6, WHITE)
    rrect(d, [205, 105, 307, 175], 14, LGRAY)
    rrect(d, [236, 62, 276, 110], 8, DGRAY, 16)
    for x, y, r in ((340, 60, 20), (390, 40, 14), (400, 95, 16), (440, 62, 12)):
        ell(d, [x - r, y - r, x + r, y + r], (80, 239, 57, 255), 10)
    save(im, "Pichar")


def reportar():  # spray + exclamação
    im, d = new()
    rrect(d, [90, 190, 250, 470], 26, (80, 239, 57, 255))
    rrect(d, [125, 130, 215, 195], 12, LGRAY)
    rrect(d, [300, 70, 400, 360], 30, (240, 60, 50, 255))
    ell(d, [300, 380, 400, 480], (240, 60, 50, 255))
    save(im, "Reportar")


def historico():  # alto-falante
    im, d = new()
    poly(d, [(80, 200), (170, 200), (300, 90), (300, 422), (170, 312), (80, 312)], WHITE)
    for r in (95, 160):
        d.arc([300 - r, 256 - r, 300 + r, 256 + r], -50, 50, fill=K, width=46)
        d.arc([300 - r, 256 - r, 300 + r, 256 + r], -50, 50, fill=(80, 239, 57, 255), width=20)
    save(im, "Historico")


def metamorfose():  # máscara roxa + setas de troca
    im, d = new()
    poly(d, [(70, 200), (160, 140), (256, 180), (352, 140), (442, 200), (410, 310), (320, 330), (256, 280), (192, 330), (102, 310)],
         (123, 47, 190, 255))
    ell(d, [135, 195, 225, 265], K, 0)
    ell(d, [287, 195, 377, 265], K, 0)
    line(d, [(120, 400), (390, 400)], WHITE, 22)
    poly(d, [(390, 370), (440, 400), (390, 430)], WHITE, 16)
    line(d, [(390, 460), (120, 460)], WHITE, 22)
    poly(d, [(120, 430), (70, 460), (120, 490)], WHITE, 16)
    save(im, "Metamorfose")


def controle():  # controle de marionete sobre um tripulante
    im, d = new()
    rrect(d, [130, 60, 382, 130], 20, (123, 47, 190, 255))
    for x in (170, 256, 342):
        d.line([(x, 130), (x, 300)], fill=WHITE, width=8)
    ell(d, [180, 260, 332, 470], (200, 200, 210, 255))
    rrect(d, [236, 300, 330, 350], 20, (140, 200, 230, 255), 14)
    save(im, "Controle")


def rastros_falsos():  # pegadas + interrogação
    im, d = new()
    for ox, oy in ((150, 320), (290, 190)):
        ell(d, [ox - 50, oy - 15, ox + 50, oy + 120], (200, 25, 25, 255), 18)
        for dx, dy, r in ((-40, -45, 20), (-10, -62, 22), (22, -58, 20), (48, -38, 16)):
            ell(d, [ox + dx - r, oy + dy - r, ox + dx + r, oy + dy + r], (200, 25, 25, 255), 10)
    d.arc([330, 290, 450, 410], 200, 90, fill=K, width=46)
    d.arc([330, 290, 450, 410], 200, 90, fill=WHITE, width=22)
    ell(d, [372, 435, 412, 475], WHITE, 10)
    save(im, "RastrosFalsos")


def zzz():  # lua + Zzz
    im, d = new()
    moon = Image.new("L", (S, S), 0)
    md = ImageDraw.Draw(moon)
    md.ellipse([60, 100, 330, 370], fill=255)
    md.ellipse([140, 70, 380, 310], fill=0)
    fill = Image.new("RGBA", (S, S), (250, 230, 140, 255))
    outline = Image.new("RGBA", (S, S), K)
    big = moon.filter(ImageFilter.MaxFilter(27))
    im.paste(outline, mask=big)
    im.paste(fill, mask=moon)
    d = ImageDraw.Draw(im)
    for (x, y, s) in ((290, 250, 120), (370, 140, 85), (425, 60, 55)):
        pts = [(x, y), (x + s, y), (x, y + s), (x + s, y + s)]
        d.line(pts, fill=K, width=int(s / 4) + 22, joint="curve")
        d.line(pts, fill=(140, 170, 255, 255), width=int(s / 4), joint="curve")
    save(im, "ZZZ")


def incendio():  # chamas sobre a sala
    im, d = new()
    rrect(d, [70, 300, 442, 470], 16, LGRAY)
    for x in (130, 256, 382):
        h = 260 if x == 256 else 190
        poly(d, [(x, 470 - h - 40), (x + 55, 470 - h + 60), (x + 70, 400), (x, 450), (x - 70, 400), (x - 55, 470 - h + 60)],
             (255, 110, 20, 255), 18)
        d.polygon([(x, 470 - h + 40), (x + 30, 470 - h + 110), (x + 35, 410), (x, 440), (x - 35, 410), (x - 30, 470 - h + 110)],
                  fill=(255, 214, 60, 255))
    save(im, "Incendio")


os.makedirs(DEST, exist_ok=True)
for f in (portal, coletar, analisar, armadilha, soltar, fotossintese, pichar, reportar, historico,
          metamorfose, controle, rastros_falsos, zzz, incendio):
    f()
print("ok", len(os.listdir(DEST)))

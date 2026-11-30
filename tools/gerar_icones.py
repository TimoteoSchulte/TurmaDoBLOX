"""Gera os ícones cartunescos das 10 funções (PNG 128x128, fundo transparente).
Uso: python tools/gerar_icones.py  (grava em TurmaDoBlox/Assets/Icons)"""
import math, os
from PIL import Image, ImageDraw

S = 512            # desenha grande e reduz (antisserrilhado)
OUT = 128
LINE = (26, 26, 30, 255)
W = 22             # espessura do contorno
HERE = os.path.dirname(os.path.abspath(__file__))
DEST = os.path.join(HERE, "..", "TurmaDoBlox", "Assets", "Icons")

def canvas():
    im = Image.new("RGBA", (S, S), (0, 0, 0, 0)); return im, ImageDraw.Draw(im)

def poly(d, pts, fill):
    d.polygon(pts, fill=fill)
    d.line(pts + [pts[0]], fill=LINE, width=W, joint="curve")
    for p in pts: d.ellipse([p[0]-W/2, p[1]-W/2, p[0]+W/2, p[1]+W/2], fill=LINE)

def ell(d, box, fill, w=W): d.ellipse(box, fill=fill, outline=LINE, width=w)

def save(im, name):
    im.resize((OUT, OUT), Image.LANCZOS).save(os.path.join(DEST, name + ".png"))

def shoke():      # raio
    im, d = canvas()
    poly(d, [(300,40),(130,290),(245,290),(190,470),(390,200),(275,200),(345,40)], (255,214,10,255))
    d.line([(285,80),(185,250)], fill=(255,248,190,255), width=18)
    save(im, "Shoke")

def sensei():     # chapéu de palha (kasa)
    im, d = canvas()
    poly(d, [(256,110),(470,330),(42,330)], (222,184,110,255))
    for x in (150, 256, 362): d.line([(256,120),(x,325)], fill=(170,130,60,255), width=10)
    d.rectangle([150,330,362,352], fill=(190,30,30,255), outline=LINE, width=W)
    d.ellipse([236,92,276,132], fill=(190,30,30,255), outline=LINE, width=14)
    save(im, "Sensei")

def flame_pts(cx, base, h, w):
    """Chama cartunesca: base redonda, ponta central alta e duas pontinhas laterais."""
    k = lambda x, y: (cx + x * w, base - y * h)   # x em [-1,1], y em [0,1]
    pts = [k(0.00, 1.00), k(0.22, 0.62), k(0.48, 0.80), k(0.50, 0.50), k(0.72, 0.58), k(0.78, 0.32)]
    for i in range(1, 14):                      # base arredondada (meio círculo)
        t = math.pi * i / 14
        pts.append(k(0.78 * math.cos(t), 0.30 - 0.30 * math.sin(t)))
    pts += [k(-0.78, 0.32), k(-0.66, 0.55), k(-0.42, 0.45), k(-0.38, 0.74), k(-0.16, 0.60)]
    return pts

def flame_shape(d, cx, base, h, w, outer, inner):
    poly(d, flame_pts(cx, base, h, w), outer)
    d.polygon(flame_pts(cx, base - h * 0.04, h * 0.58, w * 0.55), fill=inner)

def flame():      # foguinho
    im, d = canvas()
    flame_shape(d, 256, 480, 440, 230, (255,110,20,255), (255,214,60,255))
    save(im, "Flame")

def green():      # broto
    im, d = canvas()
    d.line([(256,470),(256,240)], fill=LINE, width=W+26)
    d.line([(256,470),(256,240)], fill=(60,170,60,255), width=26)
    poly(d, [(256,280),(150,180),(70,210),(120,300),(220,320)], (90,200,70,255))
    poly(d, [(256,250),(330,120),(450,110),(420,220),(300,280)], (90,200,70,255))
    d.line([(240,300),(130,230)], fill=(40,130,40,255), width=10)
    d.line([(275,262),(400,150)], fill=(40,130,40,255), width=10)
    save(im, "Green")

def paint():      # lápis verde-limão
    im, d = canvas()
    ang = math.radians(-45)
    ux, uy = math.cos(ang), math.sin(ang)        # ao longo do lápis (sobe para a direita)
    vx, vy = -uy, ux                             # largura
    def P(a, b): return (256 + ux * a + vx * b, 256 + uy * a + vy * b)
    hw = 48
    poly(d, [P(-150, -hw), P(110, -hw), P(110, hw), P(-150, hw)], (80,239,57,255))      # corpo
    d.line([P(-150, 0), P(110, 0)], fill=(50,180,40,255), width=10)
    poly(d, [P(110, -hw), P(200, 0), P(110, hw)], (240,200,140,255))                      # madeira
    poly(d, [P(170, -16), P(200, 0), P(170, 16)], (50,50,55,255))                         # grafite
    poly(d, [P(-185, -hw), P(-150, -hw), P(-150, hw), P(-185, hw)], (190,190,200,255))    # metal
    poly(d, [P(-235, -hw), P(-185, -hw), P(-185, hw), P(-235, hw)], (255,140,170,255))    # borracha
    save(im, "Paint")

def paradox():    # portal amarelo em espiral
    im, d = canvas()
    ell(d, [56,96,456,416], (245,200,30,255))
    ell(d, [96,126,416,386], (255,236,110,255), 14)
    cx, cy = 256, 256
    for arm in range(3):                          # braços da espiral
        pts = []
        for i in range(60):
            t = i / 59
            a = arm * 2 * math.pi / 3 + t * 3.2
            r = 20 + t * 140
            pts.append((cx + r * math.cos(a), cy + r * 0.78 * math.sin(a)))
        d.line(pts, fill=(200,130,10,255), width=18, joint="curve")
    ell(d, [226,232,286,280], (255,250,220,255), 10)
    for x, y, r in ((420,80,22),(470,150,14),(70,420,18)):     # brilhinhos
        d.polygon([(x,y-r*2),(x+r*0.5,y-r*0.5),(x+r*2,y),(x+r*0.5,y+r*0.5),(x,y+r*2),(x-r*0.5,y+r*0.5),(x-r*2,y),(x-r*0.5,y-r*0.5)], fill=(255,240,120,255))
    save(im, "Paradox")

def purple():     # olho roxo
    im, d = canvas()
    top = [(40 + i * 432 / 30, 256 - 150 * math.sin(math.pi * i / 30)) for i in range(31)]
    bot = [(472 - i * 432 / 30, 256 + 120 * math.sin(math.pi * i / 30)) for i in range(1, 30)]
    poly(d, top + bot, (250,248,255,255))
    ell(d, [166,156,346,336], (123,47,190,255))
    ell(d, [206,196,306,296], (35,10,55,255), 0)
    ell(d, [218,200,256,238], (255,255,255,255), 0)
    for i in (0.25, 0.5, 0.75):                   # cílios
        x = 40 + 432 * i; y = 256 - 150 * math.sin(math.pi * i)
        d.line([(x, y), (x + (i - 0.5) * 60, y - 55)], fill=LINE, width=16)
    save(im, "Purple")

def injusticeiro():  # pegadas vermelhas
    im, d = canvas()
    for ox, oy, a in ((150, 300, -12), (330, 160, 12)):
        ell(d, [ox-55, oy-20, ox+55, oy+130], (197,17,17,255))
        for i, (dx, dy, r) in enumerate([(-45,-50,22),(-12,-68,24),(22,-64,22),(50,-42,18)]):
            ell(d, [ox+dx-r, oy+dy-r, ox+dx+r, oy+dy+r], (197,17,17,255), 12)
    save(im, "Injusticeiro")

def ted():        # cabeça de ursinho
    im, d = canvas()
    brown, light = (113,73,30,255), (196,150,100,255)
    ell(d, [70,70,200,200], brown); ell(d, [312,70,442,200], brown)
    ell(d, [105,105,165,165], light, 0); ell(d, [347,105,407,165], light, 0)
    ell(d, [80,110,432,460], brown)
    ell(d, [180,280,332,420], light)
    ell(d, [228,290,284,335], LINE, 0)
    ell(d, [170,210,215,255], LINE, 0); ell(d, [297,210,342,255], LINE, 0)
    d.arc([220,320,292,385], 20, 160, fill=LINE, width=12)
    save(im, "Ted")

def piromaniaco():  # fósforo aceso
    im, d = canvas()
    d.line([(140,470),(300,250)], fill=LINE, width=W+40)
    d.line([(140,470),(300,250)], fill=(230,190,130,255), width=40)
    ell(d, [270,200,350,280], (200,30,30,255))
    flame_shape(d, 330, 230, 230, 85, (240,125,13,255), (255,220,60,255))
    save(im, "Piromaniaco")

def prancheta():  # prancheta do arquivo de corpos (FLAME)
    im, d = canvas()
    d.rounded_rectangle([110,80,402,470], radius=26, fill=(180,120,60,255), outline=LINE, width=W)
    d.rectangle([145,130,367,440], fill=(250,250,245,255), outline=LINE, width=14)
    d.rounded_rectangle([196,52,316,118], radius=16, fill=(190,190,200,255), outline=LINE, width=W)
    for i, y in enumerate((190, 250, 310, 370)):
        d.line([(175,y),(335 - (i % 2) * 50, y)], fill=(90,90,100,255), width=14)
    d.line([(300,330),(345,370)], fill=(200,30,30,255), width=18)
    d.line([(345,330),(300,370)], fill=(200,30,30,255), width=18)
    save(im, "Prancheta")

def amostra():    # tubo de ensaio com sangue (FLAME)
    im, d = canvas()
    ang = math.radians(-35)
    ux, uy = math.sin(ang), -math.cos(ang)
    vx, vy = -uy, ux
    def P(a, b): return (256 + ux * a + vx * b, 256 + uy * a + vy * b)
    hw = 62
    body = [P(200, -hw), P(-130, -hw)] + [P(-130 - hw * math.sin(t), hw * -math.cos(t)) for t in [i * math.pi / 12 for i in range(13)]] + [P(-130, hw), P(200, hw)]
    poly(d, body, (230,240,250,255))
    liquid = [P(10, -hw + 12), P(-130, -hw + 12)] + [P(-130 - (hw - 12) * math.sin(t), (hw - 12) * -math.cos(t)) for t in [i * math.pi / 12 for i in range(13)]] + [P(-130, hw - 12), P(10, hw - 12)]
    d.polygon(liquid, fill=(200,25,35,255))
    poly(d, [P(230, -hw - 18), P(190, -hw - 18), P(190, hw + 18), P(230, hw + 18)], (240,125,13,255))
    save(im, "Amostra")

def vinhas():     # anel de vinhas (armadilha do GREEN)
    im, d = canvas()
    cx, cy = 256, 256
    for i in range(14):
        a = i * 2 * math.pi / 14
        x, y = cx + 170 * math.cos(a), cy + 170 * math.sin(a)
        ang = a + math.pi / 2
        p = [(x + 55 * math.cos(ang), y + 55 * math.sin(ang)), (x + 22 * math.cos(ang + 1.6), y + 22 * math.sin(ang + 1.6)),
             (x - 55 * math.cos(ang), y - 55 * math.sin(ang)), (x + 22 * math.cos(ang - 1.6), y + 22 * math.sin(ang - 1.6))]
        poly(d, p, (70,170,60,255))
    d.ellipse([cx-175,cy-175,cx+175,cy+175], outline=LINE, width=W+16)
    d.ellipse([cx-175,cy-175,cx+175,cy+175], outline=(40,120,40,255), width=16)
    save(im, "Vinhas")

def computador():  # computador forense da MedBay (FLAME)
    im, d = canvas()
    d.rounded_rectangle([90,330,422,470], radius=20, fill=(170,175,185,255), outline=LINE, width=W)    # mesa
    d.rounded_rectangle([110,70,402,320], radius=24, fill=(120,125,140,255), outline=LINE, width=W)    # monitor
    d.rectangle([140,100,372,290], fill=(20,60,50,255), outline=LINE, width=12)                        # tela
    pts = [(150,230),(190,230),(210,170),(235,265),(260,200),(285,230),(362,230)]                        # DNA/gráfico
    d.line(pts, fill=(80,255,140,255), width=12, joint="curve")
    d.ellipse([300,120,350,170], fill=(200,30,35,255), outline=LINE, width=8)                          # gota
    d.rectangle([150,370,362,400], fill=(90,90,100,255))                                                # teclado
    save(im, "Computador")

def pichacao():   # mancha de spray (fundo da pichação na parede)
    im, d = canvas()
    import random
    rnd = random.Random(7)
    g = (80,239,57,90)
    for _ in range(26):
        x, y, r = rnd.randint(110,402), rnd.randint(170,342), rnd.randint(40,90)
        d.ellipse([x-r,y-r*0.7,x+r,y+r*0.7], fill=g)
    for _ in range(40):
        x, y, r = rnd.randint(40,472), rnd.randint(120,392), rnd.randint(4,12)
        d.ellipse([x-r,y-r,x+r,y+r], fill=(80,239,57,150))
    for x in (160, 230, 330):
        d.line([(x,330),(x,330+rnd.randint(40,110))], fill=(80,239,57,140), width=10)
    save(im, "Pichacao")

def som():        # alto-falante (apresentação da pichação)
    im, d = canvas()
    poly(d, [(90,200),(170,200),(290,100),(290,412),(170,312),(90,312)], (240,240,245,255))
    for r, w in ((90, 20), (150, 20)):
        d.arc([290-r,256-r,290+r,256+r], -50, 50, fill=LINE, width=w+14)
        d.arc([290-r,256-r,290+r,256+r], -50, 50, fill=(80,239,57,255), width=w)
    save(im, "Som")

def estacao_pts():
    return dict(
        base=[(70,300),(442,300),(470,470),(42,470)],             # gabinete
        top=[(110,90),(402,90),(452,300),(60,300)],               # tampo inclinado
        screen=[(150,120),(362,120),(398,270),(114,270)],         # tela
    )

def estacao_draw(d, outline=None):
    P = estacao_pts()
    body, shade, top_c = (138,150,163,255), (93,104,115,255), (170,180,192,255)
    if outline:
        for k in ("base", "top"):
            d.polygon(P[k], fill=outline)
    poly(d, P["base"], body)
    d.polygon([(70,300),(442,300),(452,340),(60,340)], fill=shade)              # sombra sob o tampo
    for x in (150, 256, 362): d.line([(x,360),(x,450)], fill=shade, width=10)  # gavetas
    poly(d, P["top"], top_c)
    poly(d, P["screen"], (29,59,54,255))
    pts = [(160,200),(200,200),(220,150),(245,245),(270,175),(295,205),(350,205)]
    d.line(pts, fill=(80,255,140,255), width=10, joint="curve")
    d.ellipse([318,135,352,169], fill=(200,30,35,255), outline=LINE, width=7)  # gota de sangue
    for i in range(6): d.rectangle([130+i*44,282,160+i*44,294], fill=(60,66,75,255))  # teclas

def estacao():    # estação forense da MedBay (estilo Among Us)
    im, d = canvas(); estacao_draw(d); save(im, "Estacao")
    # versão com contorno amarelo (quando o FLAME pode usar), como os consoles do jogo
    im2 = Image.new("RGBA", (S, S), (0,0,0,0)); d2 = ImageDraw.Draw(im2)
    P = estacao_pts()
    for k in ("base", "top"):
        d2.polygon(P[k], fill=(255,230,0,255))
    from PIL import ImageFilter
    glow = im2.filter(ImageFilter.MaxFilter(41))
    im3 = Image.new("RGBA", (S, S), (0,0,0,0)); im3.alpha_composite(glow)
    d3 = ImageDraw.Draw(im3); estacao_draw(d3)
    save(im3, "EstacaoContorno")

def janela():     # fundo da janela de tarefa (moldura de metal com parafusos e tela)
    W2, H2 = 1520, 980
    im = Image.new("RGBA", (W2, H2), (0,0,0,0)); d = ImageDraw.Draw(im)
    d.rounded_rectangle([0,0,W2-1,H2-1], radius=60, fill=LINE)
    d.rounded_rectangle([18,18,W2-19,H2-19], radius=48, fill=(118,128,140,255))
    d.rounded_rectangle([18,18,W2-19,90], radius=40, fill=(146,156,168,255))
    d.rounded_rectangle([60,110,W2-61,H2-61], radius=30, fill=LINE)
    d.rounded_rectangle([74,124,W2-75,H2-75], radius=22, fill=(22,44,46,255))
    for y in range(140, H2-90, 14): d.line([(90,y),(W2-91,y)], fill=(26,52,54,255), width=4)  # linhas de tela
    for x, y in ((44,44),(W2-45,44),(44,H2-45),(W2-45,H2-45)):
        d.ellipse([x-16,y-16,x+16,y+16], fill=(190,198,206,255), outline=LINE, width=6)
        d.line([(x-9,y),(x+9,y)], fill=LINE, width=5)
    im.save(os.path.join(DEST, "JanelaTarefa.png"))

def cadeado():
    im, d = canvas()
    d.arc([150,60,362,300], 180, 360, fill=LINE, width=W+34)
    d.arc([150,60,362,300], 180, 360, fill=(190,195,205,255), width=34)
    d.rounded_rectangle([110,200,402,460], radius=36, fill=(250,200,40,255), outline=LINE, width=W)
    d.ellipse([226,280,286,340], fill=LINE); d.rectangle([246,320,266,395], fill=LINE)
    save(im, "Cadeado")

def tripulante_formas(d, body_fill, detail):
    # mochila, corpo e pernas (formato clássico do tripulante)
    back = [70, 190, 150, 400]
    body = [120, 70, 410, 420]
    legs = ([140, 360, 245, 480], [285, 360, 390, 480])
    if body_fill:
        d.rounded_rectangle(back, radius=40, fill=body_fill)
        d.rounded_rectangle(body, radius=140, fill=body_fill)
        for l in legs: d.rounded_rectangle(l, radius=40, fill=body_fill)
    if detail:
        d.rounded_rectangle(back, radius=40, outline=LINE, width=W)
        for l in legs: d.rounded_rectangle(l, radius=40, outline=LINE, width=W)
        # apaga as linhas da mochila/pernas que ficariam por dentro do corpo
        d.rounded_rectangle([body[0] + W // 2, body[1] + W // 2, body[2] - W // 2, body[3] - W // 2], radius=130, fill=(0, 0, 0, 0))
        d.rounded_rectangle(body, radius=140, outline=LINE, width=W)
        d.rounded_rectangle([230, 130, 440, 250], radius=60, fill=(150, 202, 220, 255), outline=LINE, width=W)  # visor
        d.rounded_rectangle([270, 150, 360, 185], radius=16, fill=(225, 245, 252, 255))                    # brilho

def tripulante():  # corpo branco (recebe a cor do jogador no jogo) + detalhe (contorno e visor)
    im, d = canvas(); tripulante_formas(d, (255, 255, 255, 255), False); save(im, "Tripulante")
    im2, d2 = canvas()
    tripulante_formas(d2, None, True)
    shade = Image.new("RGBA", (S, S), (0, 0, 0, 0)); sd = ImageDraw.Draw(shade)
    sd.rounded_rectangle([320, 260, 398, 410], radius=40, fill=(0, 0, 0, 70))                           # sombra do lado
    shade.alpha_composite(im2); save(shade, "TripulanteDetalhe")

def fogo():       # labareda do incêndio falso / lança-chamas (PIROMANÍACO)
    im, d = canvas()
    flame_shape(d, 256, 490, 470, 220, (255,90,10,255), (255,220,70,255))
    save(im, "Fogo")

def lanca_chamas():  # lança-chamas (animação da eliminação do PIROMANÍACO), aponta para a direita
    im, d = canvas()
    ell(d, [40,170,190,350], (200,40,30,255))                       # tanque
    d.rectangle([80,150,150,175], fill=(90,90,100,255), outline=LINE, width=14)
    poly(d, [(170,225),(400,225),(400,295),(170,295)], (120,120,135,255))   # cano
    poly(d, [(400,210),(470,200),(470,320),(400,310)], (70,70,80,255))       # bico
    poly(d, [(230,295),(290,295),(270,400),(215,400)], (60,60,70,255))       # cabo
    d.line([(190,250),(390,250)], fill=(190,190,205,255), width=10)
    save(im, "LancaChamas")

def sono():       # nuvem de sono com Zzz (ZZZ do TED)
    im, d = canvas()
    for box in ([60,200,250,390],[170,130,370,330],[280,190,460,380],[120,260,400,420]):
        ell(d, box, (235,235,250,255))
    for box in ([60,200,250,390],[170,130,370,330],[280,190,460,380],[120,260,400,420]):
        b=[box[0]+W,box[1]+W,box[2]-W,box[3]-W]; d.ellipse(b, fill=(235,235,250,255))
    def z(x,y,s,c):
        pts=[(x,y),(x+s,y),(x,y+s),(x+s,y+s)]
        d.line(pts, fill=LINE, width=int(W*1.6), joint="curve"); d.line(pts, fill=c, width=int(W*0.7))
    z(150,250,90,(110,90,200,255)); z(270,215,70,(110,90,200,255)); z(360,190,50,(110,90,200,255))
    save(im, "Sono")

os.makedirs(DEST, exist_ok=True)
for f in (shoke, sensei, flame, green, paint, paradox, purple, injusticeiro, ted, piromaniaco, prancheta, amostra, vinhas, computador, pichacao, som, estacao, janela, cadeado, tripulante, fogo, lanca_chamas, sono): f()
print("ok", sorted(os.listdir(DEST)))

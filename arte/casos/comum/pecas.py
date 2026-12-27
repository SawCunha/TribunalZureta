"""O que mais de um caso usa. O telão é de poucos tons e sem contorno, para ficar atrás de tudo: f, r, c, e e l são as formas
de traco.py sem contorno."""
from traco import *

W, H = 1920, 1080


class Tons:
    def __init__(s, base, destaque):
        s.a, s.d = base, destaque
        s.b, s.b2 = mistura(base, CREME, .14), mistura(base, CREME, .3)
        s.c, s.c2 = mistura(base, TINTA, .18), mistura(base, TINTA, .36)
        s.dm = mistura(destaque, base, .35)   # destaque abafado
f = lambda d, cor: f'<path d="{d}" fill="{cor}"/>'
r = lambda x, y, w, h, cor, rx=0: f'<rect x="{x}" y="{y}" width="{w}" height="{h}" rx="{rx}" fill="{cor}"/>'
c = lambda x, y, raio, cor: f'<circle cx="{x}" cy="{y}" r="{raio}" fill="{cor}"/>'
e = lambda x, y, rx, ry, cor: f'<ellipse cx="{x}" cy="{y}" rx="{rx}" ry="{ry}" fill="{cor}"/>'
l = lambda d, cor, t=10: f'<path d="{d}" fill="none" stroke="{cor}" stroke-width="{t}" stroke-linecap="round" stroke-linejoin="round"/>'
fundo = lambda cor: r(0, 0, W, H, cor)
varios = lambda itens: "".join(itens)


def predio(x, y, w, cor, janela, colunas, acesa=None):
    lw = w / (colunas * 1.7 + .7)
    s = r(x, y, w, 900 - y, cor)
    for k in range(colunas):
        for n in range(int((760 - y) / 84)):
            s += r(round(x + lw * (.7 + 1.7 * k)), y + 36 + n * 84, round(lw), 48, acesa if acesa and (k * 3 + n * 5 + x // 90) % 4 == 0 else janela, 4)
    return s


def arvore(x, y, e_, copa, copa2, tronco):
    return f'<g transform="translate({x} {y}) scale({e_})">' + r(-16, -130, 32, 140, tronco) + c(0, -210, 100, copa) + c(-72, -160, 66, copa) + c(72, -160, 66, copa) + c(-26, -236, 46, copa2) + c(-84, -176, 24, copa2) + '</g>'


def bandeirinhas(y, cores, curva=70):
    s, n = l(f"M150 {y} Q960 {y + curva * 2} 1770 {y}", cores[-1], 6), 22
    for k in range(1, n):
        t = k / n; x = 150 + 1620 * t; yy = y + curva * 4 * t * (1 - t)
        s += f(f"M{x - 24:.0f} {yy:.0f} H{x + 24:.0f} L{x:.0f} {yy + 52:.0f} Z", cores[k % (len(cores) - 1)])
    return s


def azulejos(t, y0, y1, lado=96):
    return varios(l(f"M0 {y} H{W}", t.c, 5) for y in range(y0, y1, lado)) + varios(l(f"M{x} {y0} V{y1}", t.c, 5) for x in range(0, W + 1, lado))


def quadro(x, y, w, h, moldura, tela, dentro=""): return r(x, y, w, h, moldura, 8) + r(x + 16, y + 16, w - 32, h - 32, tela, 4) + dentro


def relogio(x, y, raio, hora, minuto, aro, face, ponteiro):
    p = lambda graus, tam: f"M{x} {y} L{x + raio * tam * math.sin(math.radians(graus)):.0f} {y - raio * tam * math.cos(math.radians(graus)):.0f}"
    return c(x, y, raio, aro) + c(x, y, raio * .84, face) + varios(c(round(x + raio * .7 * math.sin(k * math.pi / 2)), round(y - raio * .7 * math.cos(k * math.pi / 2)), raio * .06, aro) for k in range(4)) + l(p(hora * 30 + minuto / 2, .42), ponteiro, raio * .13) + l(p(minuto * 6, .62), ponteiro, raio * .09)


def gente(x, y, s, pele, roupa, extra=""):   # busto de 100 de largura; y é a altura do ombro para baixo
    return f'<g transform="translate({x} {y}) scale({s})">' + f("M-50 60 V22 Q-50 -8 -20 -8 H20 Q50 -8 50 22 V60 Z", roupa) + c(0, -40, 30, pele) + extra + '</g>'


def grupo(corpo, x, y, s=1, g=0, sx=1): return f'<g transform="translate({x} {y}) rotate({g}) scale({s * sx} {s})">{corpo}</g>'


def estante(x, y, w, cor): return r(x, y, w, 20, cor, 6)


def pombo_base(enfeite):
    return (forma("M96 390 Q60 262 128 206 Q112 74 204 70 Q296 74 278 206 Q342 262 306 390 Z", CINZA) + forma("M128 206 Q200 252 278 206 Q286 226 292 238 Q200 290 114 238 Q118 222 128 206 Z", MENTA_ESC, 7)
        + forma("M96 390 Q54 300 92 252 Q136 300 128 390 Z", CINZA_ESC) + forma("M306 390 Q348 300 310 252 Q266 300 274 390 Z", CINZA_ESC) + enfeite)
VIDRO = "#BFE4F2"
ave = lambda t: l("M10 52 Q28 24 48 50 Q68 24 88 52", t.c2, 9)
folha = lambda t: r(24, 12, 50, 66, t.b2, 6) + l("M34 30 H64 M34 44 H64 M34 58 H52", t.c, 6)
bolha = lambda t: c(48, 48, 34, t.b2) + c(48, 48, 26, t.a) + l("M34 40 Q38 32 46 30", t.b2, 7)


def coracao_(t): return f("M48 78 Q6 48 18 26 Q34 10 48 34 Q62 10 78 26 Q90 48 48 78 Z", t.d)


def confete(t): return f"<g transform='rotate(24 48 48)'>".replace("'", '"') + r(34, 26, 28, 44, t.d, 6) + "</g>"


def benfeitor(cor, luz, rindo=False):
    """A estátua da praça, que é a mesma nos casos 2 e 11: chapéu, bigode e cavalo. Ocupa 380x360, com os cascos em y=360."""
    cavalo = f("M50 360 V230 Q40 150 110 146 H240 Q268 100 280 50 L312 26 L324 54 L372 96 L356 126 L316 118 Q310 180 286 220 V360 H254 V248 H120 L86 280 V360 Z", cor) + f("M50 180 Q0 200 12 280 Q36 270 60 220 Z", cor) + c(326, 72, 5, luz) + l("M340 112 L356 108", luz, 5)
    if not rindo: return cavalo + f("M132 150 Q128 40 182 32 Q232 40 228 150 Z", cor) + c(182, -2, 36, cor) + r(130, -34, 104, 14, cor, 7) + r(154, -68, 56, 40, cor, 10) + l("M166 12 Q182 2 198 12", luz, 7) + l("M222 70 L262 20", cor, 16) + l("M262 40 V-60", cor, 8)
    # a mão que sobrou segura a barriga; a espada já está no chão
    return cavalo + f("M126 150 Q110 40 164 28 Q222 34 226 150 Z", cor) + grupo(c(0, 0, 38, cor) + r(-54, -36, 108, 14, cor, 7) + r(-28, -72, 56, 42, cor, 10) + l("M-22 -8 Q-15 -16 -8 -8 M8 -8 Q15 -16 22 -8", luz, 5) + f("M-18 8 H18 Q14 30 0 30 Q-14 30 -18 8 Z", luz) + l("M-22 6 Q-10 -2 0 5 Q10 -2 22 6", cor, 7), 150, 0, 1, -18) + l("M212 62 Q250 92 190 104", cor, 18) + l("M190 104 H176", luz, 7)

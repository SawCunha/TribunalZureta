"""Cores, formas e partes do corpo que todo personagem usa. Tela de 1000x1100; a base é reta em y=1100, atrás do balcão."""
import math

W, H = 1000, 1100
TINTA, CREME, CREME_ESC, OURO, OURO_ESC, MENTA, MENTA_ESC = "#1F0A1C", "#FFF1D0", "#D9B98A", "#FFB92E", "#E07A1F", "#5FE0BC", "#2E9C7F"
VINHO, ROXO, CARMIM, ROSA = "#5E1A45", "#8A3B78", "#8E1F3D", "#E8476A"
MADEIRA, MADEIRA_CLARA, MADEIRA_ESC = "#A8562A", "#C97A3D", "#6E3218"
T = 12  # contorno
MEIA = "meia"     # valor de `fala` para a boca pela metade; True é a aberta e False, a fechada
momento = None    # "piscando" ou "pensando" muda todos os olhos. Leia como pecas.momento: importado com *, ele não muda


def forma(d, cor, t=T, borda=TINTA):
    return f'<path d="{d}" fill="{cor}" stroke="{borda}" stroke-width="{t}" stroke-linejoin="round" stroke-linecap="round"/>'


def mancha(d, cor):
    return f'<path d="{d}" fill="{cor}"/>'


def traco(d, t=T, cor=TINTA):
    return f'<path d="{d}" fill="none" stroke="{cor}" stroke-width="{t}" stroke-linejoin="round" stroke-linecap="round"/>'


def bola(x, y, r, cor, t=T, borda=TINTA):
    return f'<circle cx="{x:.1f}" cy="{y:.1f}" r="{r:.1f}" fill="{cor}"' + (f' stroke="{borda}" stroke-width="{t}"/>' if t else "/>")


def por(corpo, x=0, y=0, g=0, e=1, espelho=False):
    return f'<g transform="translate({x} {y}) rotate({g}) scale({-e if espelho else e} {e})">{corpo}</g>'


def espelhar(corpo):
    return f'<g transform="translate({W} 0) scale(-1 1)">{corpo}</g>'


def tubo(d, larg, cor, t=T, borda=TINTA):
    """Dedo, braço ou cabo: um traço grosso com contorno."""
    return traco(d, larg + 2 * t, borda) + traco(d, larg, cor)


def espiral(cx, cy, r, voltas=1.8, t=7, cor=TINTA, inicio=0.0):
    p = [(cx + r * k / 40 * math.cos(inicio + k / 40 * voltas * 2 * math.pi), cy + r * k / 40 * math.sin(inicio + k / 40 * voltas * 2 * math.pi)) for k in range(41)]
    return traco("M" + " L".join(f"{x:.1f} {y:.1f}" for x, y in p), t, cor)


def brilho(x, y, r, cor=CREME):
    p = [(x + (r if k % 2 == 0 else r * .32) * math.sin(k * math.pi / 4), y - (r if k % 2 == 0 else r * .32) * math.cos(k * math.pi / 4)) for k in range(8)]
    return forma("M" + " L".join(f"{a:.1f} {b:.1f}" for a, b in p) + " Z", cor, 8)


def pela_boca(fala, fechada, metade, aberta): return metade if fala == MEIA else aberta if fala else fechada


def olho_fechado(x, y, rx, ry, pele, t=10):
    """Do tamanho do olho aberto, para tapá-lo inteiro."""
    return (f'<ellipse cx="{x}" cy="{y}" rx="{rx}" ry="{ry}" fill="{pele}" stroke="{TINTA}" stroke-width="{t}"/>'
            + traco(f"M{x - rx * .62:.1f} {y + ry * .18:.1f} Q{x} {y + ry * .62:.1f} {x + rx * .62:.1f} {y + ry * .18:.1f}", t))


def olho(x, y, rx, ry, pupila=(0, 0), pr=16, tampa=None, fecha=0.0, giro=0.0, cor=CREME, t=10, brilhos=False, baixo=0.0, fixo=False):
    """tampa: cor da pálpebra; fecha: quanto ela desce (0 a 1); giro: graus; baixo: pálpebra inferior; fixo: não pisca nem pensa."""
    if momento == "piscando" and not fixo: return olho_fechado(x, y, rx, ry, tampa, t)
    if momento == "pensando" and not fixo: pupila, fecha, baixo, rx, ry = (round(rx * .32, 1), round(-ry * .42, 1)), 0, 0, rx + .5, ry + .5   # um fio maior, para tapar o olho de baixo
    e = f'<ellipse cx="{x}" cy="{y}" rx="{rx}" ry="{ry}"'
    s = f'{e} fill="{cor}"/>' + bola(x + pupila[0], y + pupila[1], pr, TINTA, 0)
    if brilhos:
        s += bola(x + pupila[0] - pr * .3, y + pupila[1] - pr * .38, pr * .32, "#FFFFFF", 0) + bola(x + pupila[0] + pr * .36, y + pupila[1] + pr * .34, pr * .17, "#FFFFFF", 0)
    def aba(f, g, virada):
        a, g = math.asin(2 * f - 1), math.radians(g)
        pt = lambda v: (x + rx * math.cos(v), y + ry * math.sin(v) * virada)
        (xe, ye), (xd, yd) = pt(math.pi - a + g), pt(a + g)
        return forma(f"M{xe:.1f} {ye:.1f} A{rx} {ry} 0 {int(f > .5)} {int(virada > 0)} {xd:.1f} {yd:.1f} Z", tampa, t * .8)
    if baixo: s += aba(baixo, 0, -1)
    if fecha: s += aba(fecha, giro, 1)
    return s + f'{e} fill="none" stroke="{TINTA}" stroke-width="{t}"/>'


def mao(pose, cor, x, y, g=0, e=1.0, espelho=False, borda=TINTA):
    """Mão de quatro dedos com o pulso em (0, 0) e os dedos para cima. Com 'segura', o objeto vai antes, no fundo."""
    dedo = lambda d, l=27: tubo(d, l, cor, 9, borda)
    palma = forma("M-34 4 Q-48 -40 -36 -76 Q0 -96 36 -76 Q46 -36 32 4 Z", cor, 18, borda) + mancha("M-34 4 Q-48 -40 -36 -76 Q0 -96 36 -76 Q46 -36 32 4 Z", cor)
    miolo = mancha("M-32 0 Q-44 -40 -33 -70 Q0 -84 33 -70 Q42 -36 30 0 Z", cor)
    if pose == "aberta":
        s = palma + dedo("M-26 -66 L-46 -122") + dedo("M-9 -72 L-15 -144") + dedo("M10 -72 L17 -142") + dedo("M28 -62 L48 -116", 24) + dedo("M-26 -26 Q-60 -36 -76 -70", 28) + miolo
    elif pose == "juntas":
        s = palma + dedo("M-25 -66 L-22 -122", 24) + dedo("M-8 -72 L-4 -146", 24) + dedo("M10 -72 L15 -142", 24) + dedo("M27 -62 L33 -112", 23) + dedo("M-26 -26 Q-54 -50 -50 -92", 26) + miolo
    elif pose == "aponta":
        s = dedo("M-22 -66 L-28 -158") + palma + dedo("M-2 -74 V-46") + dedo("M22 -70 V-44") + dedo("M-34 -24 Q-18 -44 10 -34", 26)
    elif pose == "segura":
        s = palma + "".join(dedo(f"M{-30 + abs(k - 1.4) * 3:.0f} {-80 + k * 24} H{26 - abs(k - 1.4) * 4:.0f}", 19) for k in range(4)) + dedo("M36 -10 Q46 -44 22 -64", 23)
    elif pose == "solta":
        s = palma + dedo("M-26 -62 Q-44 -94 -36 -128", 25) + dedo("M-9 -70 Q-18 -112 -4 -142", 25) + dedo("M10 -70 Q8 -112 24 -134", 25) + dedo("M28 -60 Q36 -88 52 -106", 23) + dedo("M-26 -24 Q-58 -40 -60 -78", 26) + miolo
    return por(s, x, y, g, e, espelho)


def braco(pontos, cor, pose, pele, g, punho=CREME, larg=104, espelho=False, borda=TINTA, objeto="", e=1.1):
    """Ombro, cotovelo e pulso. O ombro fica dentro do tronco e sem contorno, para emendar na toga."""
    d = "M" + " L".join(f"{x} {y}" for x, y in pontos)
    (x0, y0), (x, y), r = pontos[0], pontos[-1], math.radians(g)
    risco = lambda l, c: f'<path d="{d}" fill="none" stroke="{c}" stroke-width="{l}" stroke-linejoin="round"/>'
    return (risco(larg + 2 * T, borda) + bola(x0, y0, larg / 2, cor, 0) + risco(larg, cor) + objeto
            + mao(pose, pele, round(x + 16 * math.sin(r), 1), round(y - 16 * math.cos(r), 1), g, e, espelho)
            + por(f'<rect x="{-larg / 2 - 8}" y="-18" width="{larg + 16}" height="38" rx="14" fill="{punho}" stroke="{borda}" stroke-width="{T}"/>', x, y, g))


def martelo(x, y, g, e=1.0):
    c = f'stroke="{TINTA}" stroke-width="{T / e:.1f}" stroke-linejoin="round"'
    return por(f'<rect x="-15" y="-150" width="30" height="230" rx="14" fill="{MADEIRA}" {c}/><rect x="-86" y="-216" width="172" height="100" rx="20" fill="{MADEIRA}" {c}/><rect x="-60" y="-206" width="120" height="16" rx="8" fill="{MADEIRA_CLARA}"/>'
               f'<rect x="-108" y="-224" width="38" height="116" rx="14" fill="{OURO}" {c}/><rect x="70" y="-224" width="38" height="116" rx="14" fill="{OURO}" {c}/>', x, y, g, e)


def paragrafo(x, y, g, e, cor):
    return por(traco("M13 -23 C7 -35 -14 -33 -14 -20 C-14 -5 16 -6 16 9 C16 18 7 21 0 18 M-13 22 C-7 35 14 33 14 20 C14 5 -16 6 -16 -9 C-16 -18 -7 -21 0 -18", 5.5, cor), x, y, g, e)


def babado(x, y, larg, alt, n, cor=CREME, sombra=CREME_ESC):
    """Jabô de pregas, abrindo para baixo."""
    s = ""
    for k in range(n):
        a, b = -larg / 2 + larg * k / n, -larg / 2 + larg * (k + 1) / n
        s += forma(f"M{a * .42:.1f} 0 L{a:.1f} {alt - abs(a) * .35:.1f} Q{(a + b) / 2:.1f} {alt + 22 - abs(a + b) * .17:.1f} {b:.1f} {alt - abs(b) * .35:.1f} L{b * .42:.1f} 0 Z", cor if k % 2 == 0 else sombra, 8)
    return por(s, x, y)


def bezier(p, t):
    u = 1 - t
    return tuple(u**3 * p[0][i] + 3 * u * u * t * p[1][i] + 3 * u * t * t * p[2][i] + t**3 * p[3][i] for i in (0, 1))


def gota(x, y, e, cor, g=0):
    return por(forma("M0 -34 C6 -12 24 0 24 18 A24 24 0 0 1 -24 18 C-24 0 -6 -12 0 -34 Z", cor, 9) + traco("M-10 18 Q-9 28 0 30", 6, "#FFFFFF"), x, y, g, e)

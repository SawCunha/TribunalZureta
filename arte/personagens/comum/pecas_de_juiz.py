"""Toga, rosto, peruca e enfeites dos juízes 4 a 20."""
import math
from pecas import *

BRANCO, PERUCA, PRATA, PRATA_ESC = "#FFFFFF", "#FFF6E0", "#CFC8DC", "#978CAE"
VERDE, VERDE_ESC, AZUL, NOITE = "#3E8E5A", "#2A6340", "#55C3EA", "#241A4A"


def toga(cor, esc, gola=OURO, jabo=CREME, jabo_esc=CREME_ESC):
    s = forma("M95 1110 L165 900 Q200 850 345 778 H655 Q800 850 835 900 L905 1110 Z", cor)
    s += mancha("M899 1104 L831 902 Q800 856 712 808 C770 890 796 990 794 1104 Z", esc) + traco("M262 930 Q286 1010 280 1100 M738 930 Q716 1010 720 1100", 8, esc)
    if gola: s += forma("M345 778 L300 806 L392 1110 H446 L388 778 Z", gola) + forma("M655 778 L700 806 L608 1110 H554 L612 778 Z", gola)
    s += traco("M95 1110 L165 900 Q200 850 345 778 M655 778 Q800 850 835 900 L905 1110")
    return s + (babado(500, 772, 230, 170, 7, jabo, jabo_esc) if jabo else "")


def membro(lado, tipo, cor, pele, punho=CREME, objeto=""):
    """lado: -1 esquerda da tela, 1 direita. O objeto vem nas medidas do lado direito e é espelhado no outro."""
    pontos, pose, g, e = {
        "baixo": ([(795, 930), (872, 1070), (732, 1046)], "segura", -76, 1.1), "peito": ([(790, 950), (880, 1080), (738, 1052)], "aberta", -64, 1.1),
        "alto": ([(790, 930), (892, 870), (858, 690)], "segura", -3, 1.1), "aponta": ([(790, 940), (912, 900), (880, 722)], "aponta", -8, 1.15),
        "aberta": ([(780, 940), (906, 950), (874, 786)], "aberta", 6, 1.1), "rosto": ([(785, 950), (922, 850), (822, 640)], "solta", -44, 1.15),
        "ouvido": ([(785, 950), (930, 850), (850, 600)], "juntas", -30, 1.15), "testa": ([(785, 940), (930, 780), (800, 470)], "juntas", -62, 1.1),
        "juntas": ([(732, 960), (814, 1090), (602, 1064)], "juntas", -30, 1.1)}[tipo]
    if lado < 0: pontos, g, objeto = [(W - x, y) for x, y in pontos], -g, espelhar(objeto) if objeto else ""
    return braco(pontos, cor, pose, pele, g, punho, espelho=lado < 0, objeto=objeto, e=e)


def bate(cor, pele, punho=CREME):
    """Sentença: martelo no alto, do lado direito."""
    return membro(1, "alto", cor, pele, punho, martelo(850, 584, 8, .88))


def olhos(y, dx, rx, ry, est, pele, pr=17, olhar=(0, 0), cx=500, cor=BRANCO):
    s = ""
    for l in (-1, 1):
        x = cx + l * dx
        if est == "feliz": s += traco(f"M{x - rx * .8:.0f} {y + 12} Q{x} {y - ry:.0f} {x + rx * .8:.0f} {y + 12}", 14)
        elif est == "fecha": s += traco(f"M{x - rx * .85:.0f} {y} Q{x} {y + ry * .75:.0f} {x + rx * .85:.0f} {y}", 13) + traco(f"M{x - rx * .5:.0f} {y + ry * .3:.0f} L{x - rx * .7:.0f} {y + ry * .62:.0f} M{x + rx * .5:.0f} {y + ry * .3:.0f} L{x + rx * .7:.0f} {y + ry * .62:.0f}", 8)
        elif est == "susto": s += olho(x, y, rx, ry, olhar, pr * .55, pele, cor=cor)
        elif est == "brilho": s += olho(x, y, rx, ry, olhar, min(rx, ry) * .68, pele, cor=cor, brilhos=True)
        elif est == "bravo": s += olho(x, y, rx, ry, (-l * 7, 8), pr * .75, pele, .4, l * 17, cor)
        elif est == "triste": s += olho(x, y, rx, ry, (olhar[0], olhar[1] + 8), pr * 1.4, pele, .3, -l * 15, cor, brilhos=True)
        elif est == "sono": s += olho(x, y, rx, ry, (olhar[0], ry * .45), pr, pele, .66, 0, cor, baixo=.12)
        else: s += olho(x, y, rx, ry, olhar, pr, pele, .3, 0, cor)
    return s


def sobr(y, dx, dentro, fora, meia=50, t=20, cor=TINTA, cx=500):
    return "".join(traco(f"M{cx + l * (dx - meia)} {y + dentro} Q{cx + l * dx} {y + (dentro + fora) / 2 - 14} {cx + l * (dx + meia)} {y + fora}", t, cor) for l in (-1, 1))


def boca(y, est, fala, l=60, cx=500, labio=None):
    if fala == MEIA:
        l = round(l * .8)
        d = f"M{cx - l} {y + 6} Q{cx} {y - 12} {cx + l} {y + 6} Q{cx + l * .9:.0f} {y + 36} {cx} {y + 36} Q{cx - l * .9:.0f} {y + 36} {cx - l} {y + 6} Z"
        s = (forma(d, labio, 26, TINTA) + traco(d, 12, labio) if labio else "") + forma(d, TINTA, 9)
        return s + mancha(f"M{cx - l * .5:.0f} {y + 30} Q{cx} {y + 14} {cx + l * .5:.0f} {y + 30} Q{cx} {y + 37} {cx - l * .5:.0f} {y + 30} Z", ROSA)
    if fala:
        a, h = (34, 86) if est in ("dentes", "susto") else (14, 58)
        d = f"M{cx - l} {y} Q{cx} {y - a} {cx + l} {y} Q{cx + l * .95:.0f} {y + h} {cx} {y + h} Q{cx - l * .95:.0f} {y + h} {cx - l} {y} Z"
        s = (forma(d, labio, 26, TINTA) + traco(d, 12, labio) if labio else "") + forma(d, TINTA, 9)
        return s + mancha(f"M{cx - l * .6:.0f} {y + h - 9} Q{cx} {y + h - 36} {cx + l * .6:.0f} {y + h - 9} Q{cx} {y + h + 2} {cx - l * .6:.0f} {y + h - 9} Z", ROSA)
    if est == "dentes":
        s = forma(f"M{cx - l} {y} H{cx + l} L{cx + l - 8} {y + 36} H{cx - l + 8} Z", CREME, 9)
        return s + traco(" ".join(f"M{cx + k * l * .5:.0f} {y + 2} V{y + 34}" for k in (-1, 0, 1)), 6)
    d = {"reto": f"M{cx - l * .7:.0f} {y + 12} H{cx + l * .7:.0f}", "sorriso": f"M{cx - l} {y} Q{cx} {y + 50} {cx + l} {y}", "triste": f"M{cx - l * .8:.0f} {y + 26} Q{cx} {y - 16} {cx + l * .8:.0f} {y + 26}",
         "onda": f"M{cx - l} {y + 14} Q{cx - l * .6:.0f} {y - 12} {cx - l * .25:.0f} {y + 12} Q{cx + l * .1:.0f} {y + 32} {cx + l * .4:.0f} {y + 10} Q{cx + l * .7:.0f} {y - 6} {cx + l} {y + 14}",
         "torto": f"M{cx - l * .8:.0f} {y + 20} Q{cx + l * .2:.0f} {y + 28} {cx + l * .9:.0f} {y - 6}", "susto": f"M{cx - 20} {y + 14} A20 24 0 1 1 {cx + 20} {y + 14} A20 24 0 1 1 {cx - 20} {y + 14} Z"}[est]
    if labio: return traco(d, 30) + traco(d, 14, labio)
    return traco(d, 13)


def rosto(cor, esc, rx=172, topo=250, base=730, queixo=.62):
    """Cabeça humana: rx é meia largura nas têmporas; queixo, quanto dela sobra embaixo."""
    m, q = (topo + base) / 2, rx * queixo
    d = f"M500 {topo} C{500 + rx} {topo} {500 + rx} {m - 40} {500 + rx} {m} C{500 + rx} {base - 90} {500 + q * 1.1} {base} 500 {base} C{500 - q * 1.1} {base} {500 - rx} {base - 90} {500 - rx} {m} C{500 - rx} {m - 40} {500 - rx} {topo} 500 {topo} Z"
    sombra = f"M{500 + rx * .5:.0f} {topo + 40} C{500 + rx * .86:.0f} {topo + 90} {500 + rx} {m - 40} {500 + rx} {m} C{500 + rx} {base - 90} {500 + q * 1.1} {base} 500 {base} C{500 + q * .9} {base - 40} {500 + rx * .74:.0f} {base - 130} {500 + rx * .74:.0f} {m} Z"
    return forma(d, cor) + mancha(sombra, esc) + forma(d, "none")


def pescoco(cor, esc, larg=130, y=690):
    return forma(f"M{500 - larg / 2:.0f} {y} V800 H{500 + larg / 2:.0f} V{y} Z", cor) + mancha(f"M{500 + larg * .2:.0f} {y} H{500 + larg / 2 - 6:.0f} V794 H{500 + larg * .2:.0f} Z", esc)


def orelhas(cor, y=510, dx=176, e=1.0):
    return "".join(por(forma("M0 -46 C40 -60 58 -10 40 26 C28 56 8 58 0 44 Z", cor) + traco("M12 -18 Q32 -14 22 16", 7), 500 + l * dx, y, 0, e, l < 0) for l in (-1, 1))


def nariz(cor, y=590, e=1.0, g=0):
    return por(forma("M-16 -60 Q-44 6 -34 20 Q0 42 34 20 Q42 4 16 -14", cor, 10), 500, y, g, e)


def cacho(x, y, r, cor=PERUCA, tinta=TINTA):
    return bola(x, y, r, cor, 11) + espiral(x, y, r * .58, 1.7, 7, tinta, 0 if x >= 500 else math.pi)


def laterais(dx, ys, r=42, cor=PERUCA, tinta=TINTA, abre=6):
    return "".join(cacho(500 + l * (dx + k * abre), y, r, cor, tinta) for l in (-1, 1) for k, y in enumerate(ys))


def touca(meia, topo, base, cor=PERUCA, esc=CREME_ESC, cachos=5, r=40):
    d = f"M{500 - meia} {base} Q{500 - meia - 16} {topo + 10} 500 {topo} Q{500 + meia + 16} {topo + 10} {500 + meia} {base} Q{500 + meia * .6:.0f} {base - 58} 500 {base - 54} Q{500 - meia * .6:.0f} {base - 58} {500 - meia} {base} Z"
    s = forma(d, cor) + mancha(f"M{500 + meia - 7} {base - 12} Q{500 + meia} {topo + 30} {500 + meia * .4:.0f} {topo + 16} Q{500 + meia * .72:.0f} {topo + 70} {500 + meia * .62:.0f} {base - 48} Z", esc) + forma(d, "none")
    for k in range(cachos):
        a = math.pi * (k + .5) / cachos
        s += cacho(500 - (meia - 4) * math.cos(a), base - 26 - (base - topo - 22) * math.sin(a), r, cor)
    return s


def cabeca(corpo, g=0, x=0, y=0):
    return f'<g transform="translate({x} {y}) rotate({g} 500 740)">{corpo}</g>'


def suor(x, y, e=.8, g=0): return gota(x, y, e, "#A9E9FA", g)


def raio(x, y, e=1, g=0, cor=OURO): return por(forma("M8 -60 L-30 8 H-4 L-14 60 L30 -14 H4 Z", cor, 9), x, y, g, e)


def fumaca(x, y, e=1, cor=CREME, g=0): return por(forma("M-70 30 Q-104 24 -92 -10 Q-84 -38 -52 -32 Q-34 -68 4 -56 Q36 -64 48 -32 Q86 -34 88 0 Q88 32 54 30 Z", cor, T / e), x, y, g, e)


def estrela(x, y, r, cor=OURO, g=0, t=9):
    p = [((r if k % 2 == 0 else r * .46) * math.sin(k * math.pi / 5), -(r if k % 2 == 0 else r * .46) * math.cos(k * math.pi / 5)) for k in range(10)]
    return por(forma("M" + " L".join(f"{a:.1f} {b:.1f}" for a, b in p) + " Z", cor, t), x, y, g)


def flor(x, y, r, cor, miolo=OURO, n=12, t=6):
    return "".join(por(f'<ellipse cx="0" cy="{-r * .62:.1f}" rx="{r * .24:.1f}" ry="{r * .42:.1f}" fill="{cor}" stroke="{TINTA}" stroke-width="{t}"/>', x, y, k * 360 / n) for k in range(n)) + bola(x, y, r * .32, miolo, t)


def folha(x, y, g=0, e=1, mordida=False):
    d = "M-70 -95 H70 V-50 Q44 -46 46 -18 Q20 -14 28 14 Q58 14 60 40 L70 95 H-70 Z" if mordida else "M-70 -95 H70 V95 H-70 Z"
    return por(forma(d, CREME) + traco("M-44 -56 H18 M-44 -22 H12 M-44 12 H8 M-44 46 H36", 9, "#C49A58"), x, y, g, e)


def livro(x, y, cor, esc, g=8, e=.9, simbolo=""):
    return por(f'<rect x="-88" y="-114" width="200" height="248" rx="8" fill="{CREME}" stroke="{TINTA}" stroke-width="{T}"/><rect x="-98" y="-124" width="196" height="248" rx="12" fill="{cor}" stroke="{TINTA}" stroke-width="{T}"/><rect x="-98" y="-124" width="34" height="248" rx="10" fill="{esc}" stroke="{TINTA}" stroke-width="{T}"/>' + simbolo, x, y, g, e)


def oculos(y, dx, r, aro=OURO, lente="none", ponte=True, cx=500):
    s = "".join(f'<circle cx="{cx + l * dx}" cy="{y}" r="{r}" fill="{lente}" stroke="{TINTA}" stroke-width="26"/><circle cx="{cx + l * dx}" cy="{y}" r="{r}" fill="none" stroke="{aro}" stroke-width="10"/>' for l in (-1, 1))
    p = f"M{cx - dx + r} {y - 6} Q{cx} {y - 24} {cx + dx - r} {y - 6}"
    return s + (traco(p, 24) + traco(p, 9, aro) if ponte else "")

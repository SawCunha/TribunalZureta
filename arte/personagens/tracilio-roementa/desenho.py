"""Tracílio Roementa. A ficha está em docs/personagens/tracilio-roementa/ficha.md."""
import math
from pecas_de_juiz import *

EXPRESSOES = ("calmo", "mordiscando", "agitado", "sentenca")   # a primeira é a de repouso


def desenhar(exp, fala):
    come, agita, sentenca = exp == "mordiscando", exp == "agitado", exp == "sentenca"
    pelo, esc, claro = "#C9A77A", "#97764F", "#E8D2AC"
    asa, asa2 = "#8E7A9E", "#C6B4CF"
    cor, cor_esc = "#5A4A3A", "#3E3228"
    g = 14 if agita else 0
    s = ""
    for l in (-1, 1):
        s += por(forma("M0 0 C40 -240 230 -420 370 -360 C430 -240 330 -60 150 40 Z", asa) + forma("M40 -40 C100 -200 220 -300 300 -280 C330 -200 250 -90 130 -20 Z", asa2, 7) + bola(230, -210, 44, OURO, 9) + bola(230, -210, 18, TINTA, 0) + forma("M10 20 C120 -20 300 10 330 130 C250 210 100 190 0 120 Z", asa) + traco("M60 60 Q180 50 280 130", 8, asa2), 500 + l * 120, 800, -g * l, 1, l < 0)
    if agita: s += traco("M60 330 Q30 380 60 430 M100 300 Q50 380 100 460 M940 330 Q970 380 940 430 M900 300 Q950 380 900 460", 10, CREME) + bola(500, 60, 44, "#FFF3A6") + traco("M500 -10 V4 M420 20 L434 32 M580 20 L566 32", 11, OURO)
    s += toga(cor, cor_esc, OURO_ESC, None)
    s += "".join(por(forma("M-24 0 Q-20 -26 6 -22 Q30 -20 24 6 Q16 28 -8 22 Q-28 20 -24 0 Z", TINTA, 7, cor_esc), x, y, k, e) for x, y, k, e in ((240, 950, 0, 1.2), (320, 1050, 60, .8), (730, 1040, 20, 1.1), (800, 960, 90, .8), (690, 890, 0, .7)))
    tufo = "M330 780 L300 860 L360 850 L356 916 L416 876 L432 944 L480 890 L500 956 L520 890 L568 944 L584 876 L644 916 L640 850 L700 860 L670 780 Q500 700 330 780 Z"
    s += forma(tufo, claro)
    # Antenas de pena.
    c = ""
    for l in (-1, 1):
        pts = [(500 + l * (60 + 210 * k / 7), 250 - 190 * math.sin(k / 7 * 1.45)) for k in range(8)]
        c += "".join(traco(f"M{x:.0f} {y:.0f} l{l * -20} -46 M{x:.0f} {y:.0f} l{l * 34} 30", 11, esc) for x, y in pts[2:]) + traco("M" + " L".join(f"{x:.0f} {y:.0f}" for x, y in pts), 14)
    p = [((226 if k % 2 else 200) * math.cos(k * math.pi / 14), (226 if k % 2 else 200) * math.sin(k * math.pi / 14)) for k in range(28)]
    c += forma("M" + " L".join(f"{500 + x:.0f} {500 + y * 1.12:.0f}" for x, y in p) + " Z", pelo) + mancha("M590 310 Q700 400 690 540 Q670 680 560 716 Q640 600 640 500 Q640 390 590 310 Z", esc)
    c += f'<ellipse cx="500" cy="610" rx="116" ry="98" fill="{claro}"/>'
    est = "feliz" if come else "susto" if agita else "bravo" if sentenca else "calmo"
    c += olhos(464, 100, 80, 86, est, pelo, 34, (0, 6), cor="#FFE9A8")
    if est in ("calmo", "bravo"): c += "".join(bola(500 + l * 100 - 14, 462, 9, BRANCO, 0) for l in (-1, 1))
    c += sobr(362, 100, 22 if sentenca else -4, -8, 52, 13) + mancha("M480 566 Q500 552 520 566 Q500 590 480 566 Z", TINTA)
    c += boca(614, "susto" if agita else "sorriso" if come else "reto", fala, 48)
    if not fala: c += forma("M482 634 H518 L514 662 H486 Z", BRANCO, 7) if come else ""
    c += "".join(cacho(x, y, 38) for x, y in ((330, 360), (380, 300), (450, 266), (550, 266), (620, 300), (670, 360))) + laterais(218, (560, 640), 36)
    s += cabeca(c, -5 if come else 0, 0, -16 if agita else 0)
    if come: s += "".join(por(forma("M-12 -9 L10 -12 L13 8 L-8 12 Z", CREME, 5), x, y, k) for x, y, k in ((400, 780, 10), (590, 800, 40), (450, 850, -30), (660, 740, 70), (350, 730, 20)))
    s += bate(cor, pelo, OURO_ESC) if sentenca else membro(1, "aberta", cor, pelo, OURO_ESC) if agita else membro(1, "peito", cor, pelo, OURO_ESC)
    return s + (membro(-1, "aberta", cor, pelo, OURO_ESC) if agita else membro(-1, "baixo", cor, pelo, OURO_ESC, folha(644, 940, 10, 1.05, come or sentenca)))

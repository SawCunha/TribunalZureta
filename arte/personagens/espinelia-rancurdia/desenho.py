"""Espinélia Rancúrdia. A ficha está em docs/personagens/espinelia-rancurdia/ficha.md."""
import math
from pecas_de_juiz import *

EXPRESSOES = ("calmo", "magoada", "espinhosa", "sentenca")   # a primeira é a de repouso


def desenhar(exp, fala):
    mag, esp, sentenca = exp == "magoada", exp == "espinhosa", exp == "sentenca"
    verde, esc, claro = ("#B8563E", "#86352F", "#E08B66") if esp else ("#5FA05A", "#3C7443", "#93C97F")
    cor, cor_esc = "#6E3A5C", "#4A243F"
    s = toga(cor, cor_esc, "#E8A35F", None)
    d = "M500 170 C650 170 712 300 712 470 C712 640 690 760 650 830 H350 C310 760 288 640 288 470 C288 300 350 170 500 170 Z"
    L = 64 if esp else 34
    c = "".join(traco(f"M{500 + l * dx} {y} l{l * L} {k}", 12 if esp else 9, CREME if esp else TINTA) for l in (-1, 1) for dx, y, k in ((168, 300, -26), (196, 372, -14), (208, 446, -4), (208, 520, 6), (202, 594, 14), (190, 668, 22)))
    c += forma(d, verde) + mancha("M560 178 C660 200 712 310 712 470 C712 640 690 760 650 830 H580 C630 700 640 560 636 440 C632 320 610 230 560 178 Z", esc) + forma(d, "none")
    c += traco("M392 226 C350 320 340 420 344 520 M608 226 C650 320 660 420 656 520 M500 184 V330 M360 660 Q366 740 384 810 M640 660 Q634 740 616 810", 9, esc) + traco("M350 330 Q366 260 420 218", 13, claro)
    for x, y in ((440, 270), (560, 270), (470, 330), (536, 334), (330, 600), (672, 600), (420, 760), (580, 760), (500, 790)):
        c += traco(f"M{x - 7} {y} l-10 {-20 if not esp else -34} M{x + 7} {y} l10 {-20 if not esp else -34}", 6, CREME)
    c += olhos(462, 86, 54, 50, "triste" if mag else "bravo" if esp else "fecha" if sentenca else "calmo", verde, 16, (-18, 0) if exp == "calmo" else (0, 0))
    c += sobr(388, 86, -12 if mag else 26, 16 if mag else -8, 48, 24, esc if not esp else TINTA) + traco("M484 540 Q500 556 516 540", 10, esc)
    c += boca(606, "onda" if mag else "dentes" if esp else "triste", fala, 60)
    if mag: c += gota(420, 556, .8, "#A9E9FA") + gota(586, 566, .9, "#A9E9FA")
    # Flor no alto, com cachos.
    c += "".join(cacho(x, y, 38) for x, y in ((372, 224), (436, 180), (564, 180), (628, 224), (312, 296), (688, 296)))
    c += por(traco("M0 0 Q10 -30 40 -30 Q80 -20 84 16", 18, VERDE_ESC) + flor(92, 48, 56, "#C98AA6"), 500, 168) if mag else flor(500, 128, 92 if not esp else 78, ROSA if not esp else "#7A1D3D", OURO, 10, 8)
    s += cabeca(c, -4 if mag else 0)
    s += babado(500, 822, 220, 140, 7, "#E8B7CE", "#B9789A")
    s += bate(cor, verde, "#E8A35F") if sentenca else membro(1, "aponta", cor, verde, "#E8A35F") if esp else membro(1, "peito", cor, verde, "#E8A35F")
    lista = livro(640, 970, "#2E1A3C", TINTA, 8, .9, forma("M-30 -50 Q15 -96 60 -50 Q70 -10 15 34 Q-40 -10 -30 -50 Z", ROSA, 8) + traco("M15 -66 L-2 -36 L28 -22 L10 14", 9))
    return s + membro(-1, "baixo", cor, verde, "#E8A35F", lista)

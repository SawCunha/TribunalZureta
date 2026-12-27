"""Cronúncio Ponteirudo. A ficha está em docs/personagens/cronuncio-ponteirudo/ficha.md."""
import math
from pecas_de_juiz import *

EXPRESSOES = ("calmo", "apressado", "atrasado", "sentenca")   # a primeira é a de repouso


def desenhar(exp, fala):
    pressa, furia, sentenca = exp == "apressado", exp == "atrasado", exp == "sentenca"
    cor, esc, mostrador = "#7A2E2A", "#541C22", "#FFD9C2" if furia else "#FFF6E0"
    s = toga(cor, esc, OURO, None)
    # O pêndulo faz as vezes de gravata.
    g = 16 if pressa else -20 if furia else 0
    s += forma("M392 776 H608 L584 1110 H416 Z", MADEIRA_ESC) + por(traco("M0 0 V210", 30) + traco("M0 0 V210", 10, OURO) + bola(0, 226, 54, OURO) + bola(-14, 212, 14, "#FFE09A", 0), 500, 790, g)
    c = laterais(250, (330, 416, 502, 588), 44)
    octo = "M400 160 H600 L744 304 V528 L600 690 H400 L256 528 V304 Z"
    c += forma("M424 670 H576 L610 780 H390 Z", MADEIRA) + forma(octo, MADEIRA) + mancha("M600 160 L744 304 V528 L600 690 H560 L690 520 V310 L560 160 Z", MADEIRA_ESC) + forma(octo, "none")
    c += bola(500, 424, 208, OURO) + bola(500, 424, 180, mostrador, 9)
    for k in range(12):
        a = k * math.pi / 6
        r0 = 142 if k % 3 == 0 else 154
        c += traco(f"M{500 + r0 * math.sin(a):.1f} {424 - r0 * math.cos(a):.1f} L{500 + 166 * math.sin(a):.1f} {424 - 166 * math.cos(a):.1f}", 13 if k % 3 == 0 else 8, "#B0603A" if furia else MADEIRA)
    c += olhos(378, 70, 48, 50, "susto" if pressa else "bravo" if furia else "fecha" if sentenca else "calmo", mostrador, olhar=(14, 0) if pressa else (0, 4))
    c += sobr(304, 70, 26 if furia else -8, -12 if furia else 0, 42, 17)
    # Ponteiros: o bigode dele.
    a, b = {"apressado": (-34, 30), "atrasado": (24, 24), "sentenca": (-8, -8)}.get(exp, (10, -4))
    pont = lambda l, g: por(forma("M0 -11 L112 -13 L104 -30 L150 0 L104 30 L112 13 L0 11 Z", TINTA, 5), 500, 462, g if l > 0 else -g, .84, l < 0)
    c += pont(1, a) + pont(-1, b) + bola(500, 462, 21, OURO, 9)
    c += boca(504, "dentes" if furia else "onda" if pressa else "reto", fala, 40)
    # Frontão com cachos.
    c += forma("M330 214 Q500 60 670 214 L640 250 Q500 130 360 250 Z", PERUCA) + "".join(cacho(x, y, 38) for x, y in ((336, 226), (404, 162), (500, 130), (596, 162), (664, 226)))
    if furia:   # mola solta
        c += traco("M640 130 Q720 110 690 80 Q650 60 700 40 Q760 30 730 4", 20) + traco("M640 130 Q720 110 690 80 Q650 60 700 40 Q760 30 730 4", 7, PRATA) + por(bola(0, 0, 30, OURO) + bola(0, 0, 10, TINTA, 0), 250, 130) + raio(150, 330, .7, -20) + raio(880, 300, .8, 20)
    s += cabeca(c, -5 if pressa else 3 if sentenca else 0)
    if pressa: s += suor(230, 300, .9, -20) + suor(800, 260, 1, 20) + traco("M130 470 H60 M150 540 H40 M130 610 H70", 11, CREME)
    luva = CREME
    s += bate(cor, luva, OURO) if sentenca else membro(1, "aponta", cor, luva, OURO) if furia or pressa else membro(1, "peito", cor, luva, OURO)
    bolso = bola(664, 960, 66, OURO) + bola(664, 960, 46, CREME, 7) + traco("M664 960 V928 M664 960 H686", 9) + f'<rect x="652" y="874" width="24" height="26" rx="6" fill="{OURO}" stroke="{TINTA}" stroke-width="9"/>'
    return s + membro(-1, "baixo", cor, luva, OURO, bolso)

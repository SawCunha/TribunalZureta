"""Funérea Crisântema. A ficha está em docs/personagens/funerea-crisantema/ficha.md."""
import math
from pecas_de_juiz import *

EXPRESSOES = ("calmo", "comovida", "contrariada", "sentenca")   # a primeira é a de repouso


def desenhar(exp, fala):
    com, cont, sentenca = exp == "comovida", exp == "contrariada", exp == "sentenca"
    pele, esc = "#DCD5E4", "#AFA4C0"
    cor, cor_esc, cab = "#1E1626", "#120C18", "#2B1D3A"
    s = "".join(flor(x, y, r, k, OURO, 14, 6) for x, y, r, k in (((130, 560, 62, BRANCO), (870, 560, 62, BRANCO), (90, 720, 74, "#E7C8F2"), (910, 720, 74, "#E7C8F2")) if not cont else ()))
    s += toga(cor, cor_esc, ROXO, None) + traco("M95 1110 L165 900 Q200 850 345 778 M655 778 Q800 850 835 900 L905 1110", 5, "#6B5A7E")
    c = forma("M330 380 C270 520 280 700 330 800 H670 C720 700 730 520 670 380 Z", cab)
    c += traco("M316 520 Q310 660 346 780 M684 520 Q690 660 654 780", 8, "#54406A")
    c += forma("M446 700 L436 830 H564 L554 700 Z", pele) + rosto(pele, esc, 150, 260, 744, .4)
    c += "".join(f'<ellipse cx="{500 + l * 74}" cy="488" rx="62" ry="54" fill="#8D7BA8"/>' for l in (-1, 1))
    c += olhos(486, 74, 46, 42, "fecha" if com or sentenca else "bravo" if cont else "sono", "#8D7BA8", 15)
    c += sobr(406, 74, 20 if cont else -8, -10 if cont else 6, 46, 9) + traco("M500 520 L488 592 Q500 602 514 594", 9, esc)
    c += boca(646, "sorriso" if com else "triste" if cont else "reto", fala, 40, labio="#7A1D4E")
    if com: c += gota(590, 566, .8, "#A9E9FA")
    c += forma("M344 470 Q340 300 500 300 Q660 300 656 470 Q600 380 500 372 Q400 380 344 470 Z", cab)
    # Chapéu de aba larga, com véu e crisântemos.
    c += "".join(cacho(500 + l * dx, y, 34, "#54406A") for l in (-1, 1) for dx, y in ((184, 420), (196, 490)))
    c += forma("M120 330 Q300 230 500 236 Q700 230 880 330 Q700 392 500 380 Q300 392 120 330 Z", cor, T, "#6B5A7E") + forma("M340 280 Q330 90 500 80 Q670 90 660 280 Q500 330 340 280 Z", cor, T, "#6B5A7E") + forma("M340 236 Q500 286 660 236 V284 Q500 334 340 284 Z", ROXO, 8)
    c += traco("M250 366 L330 560 M340 380 L400 570 M430 386 L460 600 M570 386 L540 600 M660 380 L600 570 M750 366 L670 560 M270 430 Q500 520 730 430 M300 500 Q500 590 700 500", 3.5, "#6B5A7E")
    c += flor(610, 246, 76, BRANCO, OURO, 14, 6) + flor(700, 284, 48, "#E7C8F2", OURO, 12, 5)
    s += cabeca(c, -8 if com else 0)
    s += forma("M400 800 Q500 850 600 800 L590 856 Q500 896 410 856 Z", ROXO) + flor(500, 860, 46, BRANCO, OURO, 12, 5)
    if cont: s += "".join(fumaca(x, y, e, "#54406A") for x, y, e in ((140, 620, .9), (860, 600, 1), (90, 760, .7)))
    luva = "#4A3560"
    lenco = forma("M-74 -40 Q-30 -64 0 -44 Q40 -66 72 -36 Q56 0 78 44 Q34 40 6 74 Q-24 44 -70 52 Q-52 6 -74 -40 Z", BRANCO, 10)
    s += bate(cor, luva, ROXO) if sentenca else membro(1, "aponta", cor, luva, ROXO) if cont else membro(1, "baixo", cor, luva, ROXO, por(lenco, 650, 960, -10, 1)) if com else membro(1, "juntas", cor, luva, ROXO) + membro(-1, "juntas", cor, luva, ROXO)
    if exp == "calmo": return s
    ramo = "".join(traco(f"M640 1070 L{x} {y}", 11, VERDE) for x, y in ((580, 900), (650, 880), (716, 910))) + flor(576, 900, 50, BRANCO, OURO, 12, 5) + flor(720, 910, 50, "#E7C8F2", OURO, 12, 5) + flor(648, 868, 56, "#F2C14E", MADEIRA, 12, 5)
    return s + membro(-1, "baixo", cor, luva, ROXO, ramo)

"""Bravúrdio Marchante. A ficha está em docs/personagens/bravurdio-marchante/ficha.md."""
import math
from pecas_de_juiz import *

EXPRESSOES = ("calmo", "orgulhoso", "furioso", "sentenca")   # a primeira é a de repouso


def desenhar(exp, fala):
    org, furia, sentenca = exp == "orgulhoso", exp == "furioso", exp == "sentenca"
    pele, esc = ("#D9573F", "#A83730") if furia else ("#B9744A", "#8F5231")
    cor, cor_esc = "#4E6238", "#354426"
    s = "".join(fumaca(x, y, e) for x, y, e in ((150, 420, .9), (850, 420, .9))) if furia else ""
    s += pescoco(pele, esc, 240) + toga(cor, cor_esc, CARMIM)
    for l in (-1, 1):   # dragonas
        s += por(forma("M-96 20 Q-80 -44 0 -44 Q86 -40 100 24 Z", OURO) + "".join(traco(f"M{x} 26 V62", 17) + traco(f"M{x} 26 V60", 7, OURO) for x in range(-84, 100, 28)), 500 + l * 292, 862, l * 28)
    s += "".join(forma(f"M{x - 17} 930 H{x + 17} V972 H{x - 17} Z", k, 7) + (estrela(x, 994, 25, OURO, 0, 7)) for x, k in ((672, ROSA), (716, MENTA)))
    c = laterais(214, (440, 524, 608), 42) + orelhas(pele, 500, 184)
    d = "M330 280 H670 L690 520 L676 690 Q640 764 500 764 Q360 764 324 690 L310 520 Z"
    c += forma(d, pele) + mancha("M670 280 L690 520 L676 690 Q640 764 500 764 Q620 720 626 600 L630 280 Z", esc) + forma(d, "none")
    c += traco("M500 716 V748 M348 610 L384 640 M372 602 L352 652", 8, esc) + mancha("M352 668 Q500 720 648 668 Q640 740 500 756 Q360 740 352 668 Z", "none" if furia else esc)
    c += olhos(478, 86, 50, 36, "fecha" if org or sentenca else "bravo" if furia else "calmo", pele, 14)
    c += traco("M376 " + ("402 L500 452 L624 402" if furia else "424 Q440 396 500 424 Q560 396 624 424"), 38) + nariz(pele, 590, 1.15)
    c += boca(650, "dentes" if furia else "sorriso" if org else "reto", fala, 84 if furia else 64)
    if furia: c += traco("M354 350 L382 366 L372 392 L400 400 M640 340 L614 356 L630 380", 9, "#7A1D22")
    c += touca(196, 250, 390, cachos=0) + forma("M296 300 Q270 150 500 120 Q730 150 704 300 Q500 240 296 300 Z", cor) + forma("M300 296 Q500 232 700 296 L704 342 Q500 280 296 342 Z", CARMIM) + forma("M330 336 Q500 268 670 336 Q650 384 500 372 Q350 384 330 336 Z", TINTA, 8) + estrela(500, 210, 46)
    c += "".join(cacho(x, 372, 32) for x in (318, 682))
    s += cabeca(c, 0, 0, -8 if org else 0)
    s += bate(cor, CREME, CARMIM) if sentenca else membro(1, "testa", cor, CREME, CARMIM) if org else membro(1, "aponta", cor, CREME, CARMIM) if furia else membro(1, "peito", cor, CREME, CARMIM)
    bastao = por(f'<rect x="-20" y="-150" width="40" height="300" rx="16" fill="{MADEIRA}" stroke="{TINTA}" stroke-width="{T}"/><rect x="-25" y="-160" width="50" height="40" rx="12" fill="{OURO}" stroke="{TINTA}" stroke-width="{T}"/>', 660, 990, -24)
    return s + membro(-1, "baixo", cor, CREME, CARMIM, bastao)

"""Vetústia Naftalina. A ficha está em docs/personagens/vetustia-naftalina/ficha.md."""
import math
from pecas_de_juiz import *

EXPRESSOES = ("calmo", "saudosa", "escandalizada", "sentenca")   # a primeira é a de repouso


def desenhar(exp, fala):
    saud, esca, sentenca = exp == "saudosa", exp == "escandalizada", exp == "sentenca"
    pele, esc = ("#F0AFA0", "#CF8078") if esca else ("#E9C0A0", "#C99678")
    cor, cor_esc, prata = "#6B5A7E", "#483A5A", "#E7E2EE"
    s = toga(cor, cor_esc, "#B79AC8", None)
    s += forma("M392 700 L372 820 Q500 880 628 820 L608 700 Z", CREME) + traco("M416 730 L406 826 M458 740 L454 842 M500 744 V846 M542 740 L546 842 M584 730 L594 826", 7, CREME_ESC)
    s += babado(500, 830, 190, 130, 7) + f'<ellipse cx="500" cy="836" rx="38" ry="46" fill="{MENTA_ESC}" stroke="{TINTA}" stroke-width="11"/>' + bola(500, 828, 13, CREME, 0) + mancha("M478 862 Q500 834 522 862 Z", CREME)
    c = laterais(186, (400, 480, 560), 44, prata)
    c += rosto(pele, esc, 164, 260, 736, .5)
    c += traco("M420 330 Q500 316 580 330 M434 358 Q500 346 566 358 M352 590 Q370 610 366 640 M648 590 Q630 610 634 640 M392 520 Q410 534 436 534 M608 520 Q590 534 564 534 M470 700 Q500 712 530 700", 7, esc)
    c += olhos(462, 74, 44, 40, "fecha" if saud else "susto" if esca else "bravo" if sentenca else "calmo", pele, 14) + oculos(462, 74, 58, PRATA)
    c += sobr(376 if not esca else 346, 74, 8 if not sentenca else 22, 4 if not saud else 20, 44, 15, prata)
    c += traco("M441 516 Q300 560 330 700 M559 516 Q700 560 670 700", 6, OURO_ESC)
    c += nariz(pele, 576, .82) + "".join(bola(500 + l * 104, 588, 24, "#F0958C", 0) for l in (-1, 1))
    c += boca(640, "sorriso" if saud else "susto" if esca else "reto", fala, 44)
    # Coque altíssimo, com teia.
    c += forma("M328 408 Q300 250 400 230 Q500 200 600 230 Q700 250 672 408 Q620 310 500 304 Q380 310 328 408 Z", prata) + traco("M400 238 Q376 300 392 336 M500 212 V300 M600 238 Q624 300 608 336", 8, PRATA_ESC)
    c += f'<ellipse cx="500" cy="142" rx="112" ry="92" fill="{prata}" stroke="{TINTA}" stroke-width="{T}"/>' + espiral(500, 142, 66, 2.2, 8, PRATA_ESC) + "".join(cacho(x, y, 34, prata) for x, y in ((392, 218), (460, 232), (540, 232), (608, 218)))
    c += traco("M378 60 L640 214", 24) + traco("M378 60 L640 214", 9, OURO) + bola(372, 56, 22, ROSA, 9)
    c += traco("M604 96 L700 40 M612 140 L716 120 M640 74 Q664 98 660 132 M670 56 Q694 88 690 124", 4, CREME)
    s += cabeca(c, -6 if saud else 0, 0, -10 if esca else 0)
    if saud: s += brilho(180, 330, 34, "#E7C8F2") + brilho(840, 260, 44, "#E7C8F2") + "".join(bola(x, y, r, BRANCO, 8) for x, y, r in ((230, 180, 20), (800, 440, 16)))
    if esca: s += traco("M250 200 L210 160 M220 280 L166 266 M750 200 L790 160 M780 280 L834 266", 12, CREME)
    s += bate(cor, pele) if sentenca else membro(1, "aponta", cor, pele) if esca else membro(1, "peito", cor, pele)
    leque = "".join(por(forma("M0 0 L-24 -190 Q0 -214 24 -190 Z", "#B79AC8" if k % 2 else CREME, 9), 640, 1080, -46 + k * 23) for k in range(5))
    return s + membro(-1, "baixo", cor, pele, objeto=leque)

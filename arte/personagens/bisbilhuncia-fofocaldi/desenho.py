"""Bisbilhúncia Fofocaldi. A ficha está em docs/personagens/bisbilhuncia-fofocaldi/ficha.md."""
import math
import pecas
from pecas_de_juiz import *

EXPRESSOES = ("calmo", "curiosa", "ofendida", "sentenca")   # a primeira é a de repouso


def desenhar(exp, fala):
    cur, ofe, sentenca = exp == "curiosa", exp == "ofendida", exp == "sentenca"
    pele, esc = ("#F08C78", "#C95F58") if ofe else ("#F3C6A2", "#D39A78")
    cor, cor_esc, cab = "#E07A1F", "#A8521A", "#9C3B2E"
    s = toga(cor, cor_esc, MENTA_ESC, None)
    s += forma("M440 650 L426 840 Q500 880 574 840 L560 650 Z", pele) + mancha("M530 660 L560 654 L572 836 Q550 850 528 854 Z", esc)
    s += "".join(bola(500 + 128 * math.cos(a), 800 + 78 * math.sin(a), 22, BRANCO, 9) for a in [math.pi * k / 8 for k in range(9)])
    c = "".join(por(forma("M0 -92 C70 -130 122 -46 96 36 C80 100 30 118 0 80 Z", pele) + traco("M22 -46 Q74 -50 58 14 Q50 46 24 44", 9, esc), 500 + l * 142, 470, 0, 1.25 if cur and l > 0 else 1.05, l < 0) + bola(500 + l * 190, 610, 24, MENTA, 9) for l in (-1, 1))
    c += rosto(pele, esc, 152, 230, 716, .42)
    lente = "M-70 -30 Q-20 -46 60 -34 L96 -64 Q100 20 50 44 Q-10 60 -60 30 Q-80 0 -70 -30 Z"
    for l in (-1, 1):
        x = 500 + l * 82
        c += por(forma(lente, BRANCO, 26), x, 440, 0, .95, l < 0)
    if ofe or sentenca:
        c += olhos(438, 78, 42, 34, "bravo" if ofe else "fecha", pele, 15)
    elif pecas.momento == "piscando": c += "".join(por(mancha(lente, pele), 500 + l * 82, 440, 0, .95, l < 0) + traco(f"M{500 + l * 82 - 34} 440 Q{500 + l * 82} 462 {500 + l * 82 + 34} 440", 10) for l in (-1, 1))
    elif pecas.momento == "pensando": c += "".join(bola(500 + l * 80 + 20, 428, 26 if cur else 17, TINTA, 0) for l in (-1, 1))
    else: c += "".join(bola(500 + l * 80 + (22 if not cur else 8), 442, 26 if cur else 17, TINTA, 0) + (bola(500 + l * 80 + 1, 432, 8, BRANCO, 0) if cur else "") for l in (-1, 1))
    for l in (-1, 1): c += por(traco(lente + "", 24) + traco(lente, 10, ROSA), 500 + l * 82, 440, 0, .95, l < 0)
    c += traco("M436 424 Q500 402 564 424", 22) + traco("M436 424 Q500 402 564 424", 9, ROSA)
    c += sobr(348 if not cur else 322, 84, 22 if ofe else 0, -16, 44, 14, cab)
    c += forma("M486 470 Q470 560 456 586 Q470 616 520 606 Q540 596 520 570 Z", pele, 10)
    c += boca(636, "triste" if ofe else "sorriso" if cur else "torto", fala, 46, labio=ROSA)
    # Lenço, bobes e peruca.
    c += forma("M340 372 Q310 200 500 176 Q690 200 660 372 Q600 270 500 274 Q400 270 340 372 Z", cab)
    c += "".join(por(f'<rect x="-44" y="-30" width="88" height="60" rx="24" fill="{k}" stroke="{TINTA}" stroke-width="11"/>' + traco("M-20 -24 V24 M0 -24 V24 M20 -24 V24", 6, BRANCO), x, y, g) for x, y, g, k in ((352, 268, -50, "#F29AC4"), (404, 196, -26, MENTA), (500, 164, 0, "#F29AC4"), (596, 196, 26, MENTA), (648, 268, 50, "#F29AC4")))
    c += laterais(176, (330,), 30) + forma("M470 128 Q400 40 380 100 Q390 140 470 140 Q560 140 612 100 Q600 40 530 128 Z", ROSA)
    s += cabeca(c, 10 if cur else -4 if ofe else 0, 14 if cur else 0)
    if cur: s += traco("M880 400 Q910 440 880 480 M916 370 Q964 440 916 510", 12, OURO)
    s += bate(cor, pele, MENTA_ESC) if sentenca else membro(1, "ouvido", cor, pele, MENTA_ESC) if cur else membro(1, "aponta", cor, pele, MENTA_ESC) if ofe else membro(1, "ouvido", cor, pele, MENTA_ESC)
    xicara = por(forma("M-78 -50 H78 Q74 40 26 56 H-26 Q-74 40 -78 -50 Z", BRANCO) + traco("M78 -30 Q124 -34 112 4 Q100 26 62 20", 24) + traco("M78 -30 Q124 -34 112 4 Q100 26 62 20", 8, BRANCO) + mancha("M-68 -44 H68 L66 -26 H-66 Z", MADEIRA) + forma("M-110 58 H110 L84 80 H-84 Z", MENTA), 640, 960, 0, .95) + traco("M620 880 Q600 850 620 824 M660 880 Q640 850 660 824", 9, CREME)
    return s + membro(-1, "baixo", cor, pele, MENTA_ESC, xicara)

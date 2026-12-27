"""Gulósio Quitutério. A ficha está em docs/personagens/gulosio-quituterio/ficha.md."""
import math
from pecas_de_juiz import *

EXPRESSOES = ("calmo", "faminto", "azedo", "sentenca")   # a primeira é a de repouso


def desenhar(exp, fala):
    fome, azedo, sentenca = exp == "faminto", exp == "azedo", exp == "sentenca"
    pele, esc = ("#C9D08A", "#98A35C") if azedo else ("#F0AE8C", "#CC7E62")
    cor, cor_esc = "#B8433A", "#862A2E"
    s = toga(cor, cor_esc, OURO, None)
    c = rosto(pele, esc, 226, 290, 800, 1.0)
    c = laterais(222, (430, 520, 610), 46) + c
    c += "".join(bola(500 + l * 142, 610, 52, "#F28C82" if not azedo else "#B5C06E", 0) + traco(f"M{500 + l * 176} 566 Q{500 + l * 206} 610 {500 + l * 180} 654", 8, esc) for l in (-1, 1))
    c += olhos(490, 80, 46, 50, "brilho" if fome else "bravo" if azedo else "fecha" if sentenca else "calmo", pele, 17, (0, 4))
    c += sobr(410, 80, 24 if azedo else -6, -8 if azedo else 6, 42, 20, "#6B3420") + nariz("#F28C82" if not azedo else pele, 594, .92)
    # Bigodinho enrolado.
    c += "".join(por(traco("M4 0 Q40 26 74 4 Q92 -14 78 -26 Q62 -30 62 -14", 22) + traco("M4 0 Q40 26 74 4 Q92 -14 78 -26 Q62 -30 62 -14", 8, "#6B3420"), 500, 634, 0, .95, l < 0) for l in (-1, 1))
    c += boca(670, "triste" if azedo else "sorriso", fala or fome, 66)
    if fome: c += forma("M560 712 Q584 760 574 806 Q556 824 546 800 Q548 750 536 722 Z", "#A9E9FA", 8)
    c += traco("M410 770 Q500 806 590 770", 9, esc)
    # Peruca de chantili com cereja.
    c += forma("M300 400 Q250 330 330 300 Q300 230 390 220 Q390 150 470 160 Q480 96 540 60 Q540 110 560 140 Q620 150 612 214 Q700 230 670 300 Q750 330 700 400 Q640 340 500 346 Q360 340 300 400 Z", PERUCA)
    c += traco("M350 306 Q440 340 560 300 Q620 280 656 300 M404 224 Q480 262 600 216 M470 164 Q510 180 556 144", 10, CREME_ESC) + traco("M530 70 Q560 10 610 20", 10, VERDE_ESC) + bola(526, 84, 38, ROSA) + bola(514, 72, 9, CREME, 0)
    s += cabeca(c, 0, 0, 0)
    # Guardanapo no pescoço.
    s += forma("M340 760 Q500 850 660 760 L690 800 L600 960 L500 1050 L400 960 L310 800 Z", BRANCO) + "".join(mancha(f"M{x} {y} l34 10 l-6 30 l-34 -10 Z", "#F2A5A0") for x, y in ((390, 840), (480, 870), (570, 842), (430, 920), (530, 926), (480, 980))) + traco("M340 760 Q500 850 660 760", 11)
    garfo = por(f'<rect x="-13" y="-60" width="26" height="200" rx="12" fill="{PRATA}" stroke="{TINTA}" stroke-width="{T}"/>' + forma("M-44 -170 V-100 Q-40 -58 0 -58 Q40 -58 44 -100 V-170 H26 V-112 H9 V-170 H-9 V-112 H-26 V-170 Z", PRATA, 9), 0, 0)
    limao = por(bola(0, 0, 62, "#F5DC4E") + bola(0, 0, 44, "#FFF3A6", 7) + traco("M0 -40 V40 M-36 -18 L36 18 M-36 18 L36 -18", 6), 650, 960)
    coxa = por(forma("M-20 20 L-70 96 Q-96 92 -92 116 Q-74 134 -62 116 L10 50 Z", CREME) + forma("M-30 30 Q-60 -50 10 -96 Q90 -120 96 -40 Q90 40 10 60 Q-20 60 -30 30 Z", "#C97A3D") + traco("M20 -66 Q52 -78 66 -50", 10, "#E8A35F"), 664, 940, 0, 1.0)
    s += bate(cor, pele) if sentenca else membro(1, "alto", cor, pele, objeto=por(garfo, 856, 590, 8, .95)) if fome else membro(1, "aponta", cor, pele) if azedo else membro(1, "baixo", cor, pele, objeto=por(garfo, 652, 960, -24, .9))
    return s + membro(-1, "baixo", cor, pele, objeto=limao if azedo else coxa)

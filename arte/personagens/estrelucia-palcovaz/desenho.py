"""Estrelúcia Palcovaz. A ficha está em docs/personagens/estrelucia-palcovaz/ficha.md."""
import math
from pecas_de_juiz import *

EXPRESSOES = ("calmo", "aplaudida", "vaiada", "sentenca")   # a primeira é a de repouso


def desenhar(exp, fala):
    apl, vaia, sentenca = exp == "aplaudida", exp == "vaiada", exp == "sentenca"
    pele, esc = ("#A3493A", "#7A2F2E") if vaia else ("#8A5233", "#653720")
    cor, cor_esc, cab, cab_esc, luva = "#C22F74", "#8C1C55", "#F29AC4", "#C9649A", "#7A2C8C"
    s = ""
    if apl: s += forma("M500 1100 L40 -20 H960 Z", "#8A3B78", 0) + "".join(estrela(x, y, r, k, g) for x, y, r, k, g in ((130, 260, 34, OURO, 12), (870, 220, 40, OURO, -10), (90, 520, 24, MENTA, 0), (910, 500, 28, CREME, 20), (220, 90, 22, CREME, 8), (790, 70, 24, MENTA, -8)))
    s += toga(cor, cor_esc, OURO, None) + forma("M392 700 L330 800 Q500 1000 670 800 L608 700 Z", pele) + mancha("M560 720 L600 706 L664 800 Q610 880 520 904 Q600 820 560 720 Z", esc)
    c = "".join(cacho(500 + l * (190 + k * 14), 440 + k * 86, 52, cab) for l in (-1, 1) for k in range(4))
    c += rosto(pele, esc, 162, 270, 736, .5)
    est = "feliz" if apl else "bravo" if vaia else "fecha" if sentenca else "calmo"
    c += "".join(f'<ellipse cx="{500 + l * 80}" cy="474" rx="70" ry="58" fill="#B06BD0"/>' for l in (-1, 1)) + olhos(482, 80, 54, 48, est, "#B06BD0", 18)
    c += "".join(traco(f"M{500 + l * 124} {456 + (30 if est in ('fecha',) else 0)} l{l * 40} -26 M{500 + l * 132} {478 + (24 if est == 'fecha' else 0)} l{l * 44} -8 M{500 + l * 110} {440 + (56 if est == 'fecha' else 0)} l{l * 28} {-36 if est != 'fecha' else 30}", 11) for l in (-1, 1))
    c += sobr(386, 80, 26 if vaia else -4, -14, 48, 13) + nariz(pele, 590, .72) + bola(584, 630, 8, TINTA, 0)
    c += boca(640, "sorriso" if apl or not (vaia or sentenca) else "triste" if vaia else "reto", fala, 54, labio="#E8245E")
    c += "".join(traco(f"M{500 + l * 168} 560 V604", 8) + estrela(500 + l * 168, 630, 34) for l in (-1, 1))
    # Penteado de três andares.
    c += forma("M322 420 Q280 270 400 250 Q500 220 600 250 Q720 270 678 420 Q620 320 500 330 Q380 320 322 420 Z", cab)
    c += "".join(cacho(x, y, r, cab) for x, y, r in ((330, 280, 54), (420, 232, 56), (580, 232, 56), (670, 280, 54), (384, 150, 52), (616, 150, 52), (500, 180, 62), (446, 76, 46), (554, 76, 46)))
    c += forma("M392 296 Q500 236 608 296 L590 330 Q500 280 410 330 Z", OURO) + "".join(bola(x, y, 11, k, 6) for x, y, k in ((440, 296, MENTA), (560, 296, MENTA))) + estrela(500, 270, 50, "#FFE36E")
    s += cabeca(c, -5 if apl else 6 if vaia else 0)
    # Boá de plumas.
    plumas = [(196, 900), (250, 850), (312, 828), (374, 848), (430, 890), (500, 912), (570, 890), (626, 848), (688, 828), (750, 850), (804, 900)]
    s += "".join(bola(x, y, 52, "#5FE0BC", 11) for x, y in plumas) + "".join(bola(x, y, 44, "#5FE0BC" if k % 2 else "#8FF0D4", 0) for k, (x, y) in enumerate(plumas)) + "".join(traco(f"M{x - 18} {y + 10} Q{x} {y - 26} {x + 20} {y + 6}", 6, MENTA_ESC) for x, y in plumas)
    if vaia: s += "".join(por(bola(0, 0, 40, "#E5473A") + forma("M-16 -34 L0 -58 L16 -34 Z", VERDE, 7), x, y, g, .9) for x, y, g in ((130, 300, -20), (880, 420, 26))) + traco("M66 250 L20 220 M60 310 H10 M944 380 L986 360 M946 440 H990", 9, CREME)
    micro = por(f'<rect x="-18" y="-40" width="36" height="170" rx="14" fill="{TINTA}" stroke="{TINTA}" stroke-width="8"/>' + bola(0, -80, 54, PRATA) + traco("M-36 -104 L36 -56 M-44 -70 L20 -34 M-14 -128 L46 -90 M36 -104 L-36 -56 M14 -128 L-44 -84", 5, PRATA_ESC) + f'<rect x="-30" y="-42" width="60" height="24" rx="8" fill="{OURO}" stroke="{TINTA}" stroke-width="9"/>', 640, 990, -24)
    s += bate(cor, luva, OURO) if sentenca else membro(1, "aberta", cor, luva, OURO) if apl else membro(1, "rosto", cor, luva, OURO) if vaia else membro(1, "peito", cor, luva, OURO)
    return s + membro(-1, "baixo", cor, luva, OURO, micro)

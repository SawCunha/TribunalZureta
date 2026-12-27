"""Pavílio Derretônio. A ficha está em docs/personagens/pavilio-derretonio/ficha.md."""
import math
from pecas_de_juiz import *

EXPRESSOES = ("calmo", "derretendo", "labareda", "sentenca")   # a primeira é a de repouso


def desenhar(exp, fala):
    der, fogo, sentenca = exp == "derretendo", exp == "labareda", exp == "sentenca"
    cera, esc, claro = ("#F7C9A8", "#DB9472", "#FFE6D2") if fogo else ("#F3E9D2", "#CDB994", "#FFFFFF")
    cor, cor_esc = "#3A2230", "#241420"
    y0 = 90 if der else 64 if fogo else 0      # quanto ele já encolheu
    e = {"derretendo": .62, "labareda": 1.32, "sentenca": .95}.get(exp, 1)
    s = bola(500, 170 + y0, 150 * e, "#7A3A4E", 0) + bola(500, 170 + y0, 104 * e, "#A5584E", 0)
    s += toga(cor, cor_esc, OURO_ESC, None)
    s += por(forma("M0 0 C-10 -40 -74 -70 -58 -134 C-50 -170 -14 -180 -4 -236 C44 -190 72 -150 58 -96 C50 -54 14 -40 0 0 Z", "#F2622E" if fogo else OURO, T / e) + mancha("M0 -14 C-10 -36 -34 -56 -26 -92 C-18 -112 0 -120 4 -146 C28 -112 34 -92 26 -66 C20 -46 6 -34 0 -14 Z", "#FFF3A6"), 500, 262 + y0, 8 if der else 0, e)
    s += traco(f"M500 {300 + y0} Q492 {270 + y0} 502 {244 + y0}", 15)
    d = f"M352 {310 + y0} Q500 {262 + y0} 648 {310 + y0} L664 860 H336 Z"
    c = forma(d, cera) + mancha(f"M648 {310 + y0} L664 860 H590 L588 {296 + y0} Z", esc) + forma(d, "none")
    # Cera escorrida no lugar da peruca.
    for l in (-1, 1):
        for k, (dx, y, q) in enumerate(((166, 380, 150), (196, 470, 170), (150, 560, 190))):
            c += forma(f"M{500 + l * (dx - 34)} {y - 60 + y0} Q{500 + l * (dx + 30)} {y - 66 + y0} {500 + l * (dx + 28)} {y + y0} V{y + q - 40 + y0 * (1.5 if der else 1):.0f} A28 34 0 0 {int(l > 0)} {500 + l * (dx - 28)} {y + q - 40 + y0 * (1.5 if der else 1):.0f} V{y + 20 + y0} Z", claro if k != 1 else cera)
    c += forma(f"M330 {330 + y0} Q330 {268 + y0} 500 {262 + y0} Q670 {268 + y0} 670 {330 + y0} V{392 + y0} A26 30 0 0 1 618 {392 + y0} V{366 + y0} Q600 {346 + y0} 584 {368 + y0} V{420 + y0} A24 28 0 0 1 536 {420 + y0} V{372 + y0} Q510 {348 + y0} 486 {370 + y0} V{396 + y0} A24 28 0 0 1 438 {396 + y0} V{366 + y0} Q410 {346 + y0} 390 {372 + y0} V{430 + y0} A28 32 0 0 1 330 {430 + y0} Z", claro)
    y = 520 + (60 if der else 40 if fogo else 0)
    c += olhos(y, 76, 48, 56, "triste" if der else "bravo" if fogo else "fecha" if sentenca else "sono", esc, 16)
    c += sobr(y - 74, 76, 24 if fogo else -12, -8 if fogo else 16, 44, 15, "#6B4A3A")
    c += traco(f"M500 {y + 40} Q480 {y + 86} 508 {y + 88}", 10, esc) + boca(y + 126, "dentes" if fogo else "triste" if der else "reto", fala, 50)
    c += "".join(traco(f"M{500 + l * 34} {y + 66} Q{500 + l * 80} {y + 84} {500 + l * 122} {y + 60}", 8, esc) for l in (-1, 1))
    s += cabeca(c, 4 if der else 0)
    # Castiçal como gola.
    s += forma("M270 800 Q500 880 730 800 Q716 896 500 910 Q284 896 270 800 Z", OURO) + traco("M310 836 Q400 868 470 872", 9, "#FFE09A") + babado(500, 896, 200, 130, 7)
    if der: s += gota(716, 860, .9, claro) + traco("M560 190 Q590 150 560 110 Q530 70 566 30", 11, "#CFC8DC")
    if fogo: s += "".join(bola(x, y, r, k, 7) for x, y, r, k in ((300, 160, 14, OURO), (700, 120, 16, "#F2622E"), (250, 300, 10, "#F2622E"), (760, 290, 12, OURO)))
    s += bate(cor, cera, OURO_ESC) if sentenca else membro(1, "aponta", cor, cera, OURO_ESC) if fogo else membro(1, "rosto" if der else "peito", cor, cera, OURO_ESC)
    fosforo = por(f'<rect x="-86" y="-54" width="172" height="108" rx="8" fill="{CARMIM}" stroke="{TINTA}" stroke-width="{T}"/><rect x="-86" y="26" width="172" height="28" fill="{MADEIRA_ESC}" stroke="{TINTA}" stroke-width="8"/>' + por(forma("M0 24 C-26 6 -18 -14 -4 -36 C20 -14 26 6 0 24 Z", OURO, 7), 0, -10), 640, 970, 8)
    return s + membro(-1, "baixo", cor, cera, OURO_ESC, fosforo)

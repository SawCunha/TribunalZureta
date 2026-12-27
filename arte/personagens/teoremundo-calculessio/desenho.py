"""Teoremundo Calculéssio. A ficha está em docs/personagens/teoremundo-calculessio/ficha.md."""
import math
from pecas_de_juiz import *

EXPRESSOES = ("calmo", "iluminado", "embaralhado", "sentenca")   # a primeira é a de repouso


def desenhar(exp, fala):
    luz, emb, sentenca = exp == "iluminado", exp == "embaralhado", exp == "sentenca"
    pele, esc = ("#E08C66", "#B9623F") if emb else ("#C98F62", "#A06A42")
    cor, cor_esc, cab = "#2F6E8E", "#1E4A64", "#F1EDE4"
    sinal = lambda k: [traco("M0 -24 V24 M-24 0 H24", 14, MENTA), traco("M-22 -10 H22 M-22 12 H22", 13, OURO), traco("M-18 -18 L18 18 M18 -18 L-18 18", 14, ROSA), traco("M-24 0 H24", 13, "#7FD3F0") + bola(0, -22, 8, "#7FD3F0", 0) + bola(0, 22, 8, "#7FD3F0", 0)][k % 4]
    s = "".join(por(sinal(k), x, y, g, e) for k, (x, y, g, e) in enumerate(((150, 260, -14, 1.2), (860, 200, 12, 1.3), (120, 480, 8, .9), (890, 440, -10, 1)) if luz or sentenca else ((170, 170, 40, 1.3), (840, 130, -50, 1.4), (110, 420, 130, 1.1), (890, 380, 70, 1.2), (200, 620, -30, 1), (830, 610, 200, 1)) if emb else ()))
    s += pescoco(pele, esc, 120) + toga(cor, cor_esc)
    tufos = "".join(por(forma("M0 -60 L70 -96 L52 -44 L112 -50 L74 -4 L122 26 L68 34 L88 84 L30 60 L0 84 Z", cab), 500 + l * 150, 430, -10 if emb else 0, 1.12, l < 0) for l in (-1, 1))
    lapis = por(forma("M-90 -11 H70 L98 0 L70 11 H-90 Z", OURO, 8) + mancha("M82 -6 L98 0 L82 6 Z", TINTA) + mancha("M-88 -8 H-66 V8 H-88 Z", ROSA), 676, 452, -38)
    c = tufos + lapis + orelhas(pele, 520, 150) + rosto(pele, esc, 154, 120, 740, .52)
    c += traco("M420 230 Q500 214 580 230 M430 264 Q500 250 570 264", 7, esc) + mancha("M404 200 Q420 150 470 140 Q440 170 430 210 Z", "#EBC09A")
    c += forma("M470 130 Q440 60 500 40 Q486 74 520 84 Q540 60 566 66 Q536 90 534 132 Z", cab, 10)
    if emb: c += "".join(bola(500 + l * 82, 440, 58, BRANCO, 10) + espiral(500 + l * 82, 440, 42, 2.6, 7) for l in (-1, 1))
    else: c += olhos(440, 82, 58, 58, "brilho" if luz else "fecha" if sentenca else "calmo", pele, 15, (10, -8))
    c += oculos(440, 82, 74, TINTA if emb else MENTA)
    c += sobr(344, 82, 10 if emb else -6, -14 if emb else 4, 46, 24, cab)
    c += nariz(pele, 580, .95) + boca(646, "onda" if emb else "sorriso" if luz else "reto", fala, 48) + forma("M476 726 Q500 800 524 726 Z", cab, 9)
    s += cabeca(c, 5 if emb else 0)
    s += bate(cor, pele) if sentenca else membro(1, "aponta", cor, pele) if luz else membro(1, "aberta", cor, pele) if emb else membro(1, "peito", cor, pele)
    abaco = por(f'<rect x="-104" y="-100" width="208" height="200" rx="12" fill="{MADEIRA_ESC}" stroke="{TINTA}" stroke-width="{T}"/><rect x="-80" y="-76" width="160" height="152" fill="{CREME}" stroke="{TINTA}" stroke-width="8"/>' + "".join(traco(f"M-78 {y} H78", 6) + "".join(bola(x, y, 15, k, 6) for x in xs) for y, k, xs in ((-44, ROSA, (-54, -24, 50)), (0, MENTA, (-52, 26, 56)), (44, OURO, (-56, -26, 4)))), 640, 976, 8, .95)
    return s + membro(-1, "baixo", cor, pele, objeto=abaco)

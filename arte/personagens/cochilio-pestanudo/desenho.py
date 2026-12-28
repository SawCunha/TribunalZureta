"""Cochílio Pestanudo. A ficha está em docs/personagens/cochilio-pestanudo/ficha.md."""
import math
from pecas_de_juiz import *

EXPRESSOES = ("calmo", "dormindo", "assustado", "sentenca")   # a primeira é a de repouso


def desenhar(exp, fala):
    dorme, susto, sentenca = exp == "dormindo", exp == "assustado", exp == "sentenca"
    pele, esc = "#F2C9A5", "#D49C78"
    cor, cor_esc, gorro = "#5C7FB8", "#3E5C90", "#8FB4E8"
    s = toga(cor, cor_esc, CREME, None)
    s += "".join(estrela(x, y, 22, "#FFE09A", g, 6) for x, y, g in ((240, 960, 10), (330, 1060, -12), (690, 1070, 8), (800, 960, -8), (290, 870, 20)))
    s += forma("M340 780 Q500 880 660 780 L690 836 Q500 950 310 836 Z", CREME)
    c = laterais(210, (430, 516, 602), 44) + orelhas(pele, 530, 184)
    c += rosto(pele, esc, 192, 270, 770, .9)
    est = "fecha" if dorme else "susto" if susto else "sono"
    c += olhos(500, 88, 60, 58, est, "#E2A68C", 18)
    if not dorme: c += "".join(traco(" ".join(f"M{500 + l * 88 + k * 20} {500 + (18 if not susto else -52)} L{500 + l * 88 + k * 30} {500 + (44 if not susto else -84)}" for k in (-2, -1, 0, 1, 2)), 8) for l in (-1, 1))
    c += "".join(traco(f"M{500 + l * 40} 574 Q{500 + l * 90} 602 {500 + l * 144} 566 M{500 + l * 56} 596 Q{500 + l * 92} 616 {500 + l * 130} 594", 7, esc) for l in (-1, 1))
    c += sobr(400 if not susto else 366, 88, 0, 22 if not susto else 0, 50, 24, "#8C6A54") + nariz(pele, 620, 1.05)
    c += boca(680, "susto" if susto else "onda" if dorme else "torto", fala, 52)
    if dorme: c += bola(566, 646, pela_boca(fala, 34, 40, 46), "#BFE9FA", 8) + traco("M548 630 Q556 618 570 618", 7, BRANCO)
    # Gorro de dormir por cima da peruca.
    c += touca(200, 270, 410, cachos=0) + "".join(cacho(x, 398, 34) for x in (306, 694))
    ponta = (800, 60) if susto else (838, 420)
    meio = "Q560 40 800 60 Q690 130 690 330" if susto else "Q470 70 660 110 Q800 150 838 400 Q760 270 690 330"
    c += forma(f"M310 330 {meio} Q500 260 310 330 Z", gorro) + traco("M380 260 Q470 200 560 220 M430 180 Q500 140 600 160", 13, "#C6DBF7") + forma("M296 326 Q500 246 704 326 L708 380 Q500 300 292 380 Z", CREME) + bola(ponta[0], ponta[1] + 14, 44, CREME)
    s += cabeca(c, 12 if dorme else 5 if not susto and not sentenca else 0, -20 if dorme else 0, 14 if dorme else -14 if susto else 0)
    if dorme: s += "".join(por(traco("M-24 -26 H24 L-24 26 H24", 15, CREME), x, y, 10, e) for x, y, e in ((800, 250, .8), (870, 150, 1.1), (800, 60, 1.4)))
    if susto: s += traco("M220 260 L170 220 M200 350 L136 340 M786 250 L836 210 M806 350 L870 340", 13, CREME)
    s += bate(cor, pele) if sentenca else membro(1, "aberta", cor, pele) if susto else membro(1, "peito", cor, pele)
    travesseiro = por(forma("M-130 -84 Q0 -58 130 -84 Q112 0 130 84 Q0 60 -130 84 Q-112 0 -130 -84 Z", CREME) + traco("M-96 -50 Q-80 -30 -92 -10 M94 40 Q80 24 92 4", 8, CREME_ESC), 640, 966, 12, 1.05)
    return s + membro(-1, "baixo", cor, pele, objeto=travesseiro)

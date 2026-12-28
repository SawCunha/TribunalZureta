"""Rimálio Versejundo. A ficha está em docs/personagens/rimalio-versejundo/ficha.md."""
import math
from pecas_de_juiz import *

EXPRESSOES = ("calmo", "inspirado", "desafinado", "sentenca")   # a primeira é a de repouso


def desenhar(exp, fala):
    insp, des, sentenca = exp == "inspirado", exp == "desafinado", exp == "sentenca"
    pele, esc = "#A86B43", "#7F4A2C"
    cor, cor_esc, cab, boina = "#3B2C6E", "#271C4E", "#2E1A22", "#D8483E"
    nota = lambda x, y, g, e, k: por(traco("M0 0 V-74 Q36 -70 40 -34", 12, k) + f'<ellipse cx="-14" cy="4" rx="20" ry="15" fill="{k}"/>', x, y, g, e)
    s = ""
    if insp: s += nota(150, 300, -10, 1.2, OURO) + nota(860, 260, 14, 1.3, MENTA) + nota(100, 520, 6, .9, CREME) + brilho(880, 480, 34, OURO) + brilho(240, 130, 30, MENTA)
    if des: s += nota(160, 280, 150, 1.1, ROSA) + nota(850, 240, 200, 1.2, ROSA) + traco("M90 380 l30 26 l-24 24 l34 28 M900 380 l-30 26 l24 24 l-34 28", 11, ROSA)
    s += toga(cor, cor_esc, ROXO, None)
    # Rufo.
    for r, k in ((1, CREME_ESC), (.84, CREME)):
        s += "".join(f'<ellipse cx="{500 + 236 * r * math.cos(a):.0f}" cy="{792 + 78 * r * math.sin(a):.0f}" rx="46" ry="36" fill="{k}" stroke="{TINTA}" stroke-width="9"/>' for a in [2 * math.pi * j / 16 for j in range(16)])
    s += f'<ellipse cx="500" cy="780" rx="190" ry="58" fill="{CREME}"/>'
    c = "".join(cacho(500 + l * (170 + (k % 2) * 14), 390 + k * 78, 48, cab, "#7A5562") for l in (-1, 1) for k in range(5))
    c += rosto(pele, esc, 156, 250, 760, .44)
    c += olhos(474, 76, 46, 46, "fecha" if insp or sentenca else "bravo" if des else "calmo", pele, 15, (6, -6))
    c += sobr(394, 76, 20 if des else 6, -6 if des else -10 if not insp else 14, 44, 15) + nariz(pele, 586, .86, 0)
    c += "".join(por(forma("M0 -8 Q40 -30 70 -6 Q96 8 112 -30 Q118 24 74 26 Q30 26 0 10 Z", cab, 6), 500, 636, l * (16 if des else -6), .82, l < 0) for l in (-1, 1))
    c += boca(664, "dentes" if des else "sorriso" if insp else "reto", fala, 38) + forma("M476 " + pela_boca(fala, "734", "748", "760") + " Q500 716 524 " + pela_boca(fala, "734", "748", "760") + " L500 826 Z", cab, 8)
    c += "".join(cacho(x, y, 40, cab, "#7A5562") for x, y in ((380, 318), (450, 292), (550, 292), (620, 318)))
    c += forma("M300 268 Q250 130 480 110 Q760 100 740 250 Q700 300 520 280 Q380 270 330 312 Q306 300 300 268 Z", boina) + mancha("M734 250 Q746 130 600 116 Q680 170 650 278 Q710 276 734 250 Z", CARMIM) + traco("M496 110 Q500 80 520 66", 16) + traco("M340 220 Q380 160 470 150", 12, "#F0786A")
    c += por(forma("M0 0 Q-60 -90 -20 -210 Q50 -140 34 -20 Z", MENTA) + traco("M4 -4 Q-10 -100 -14 -180", 6, MENTA_ESC), 690, 230, 34)
    s += cabeca(c, -7 if insp else 6 if des else 0)
    pena = por(forma("M-6 120 Q-50 -20 30 -190 Q80 -90 14 120 Z", BRANCO) + traco("M2 160 Q0 0 26 -150", 7) + traco("M10 20 L40 0 M12 -30 L46 -54", 6, CREME_ESC), 0, 0)
    s += bate(cor, pele, ROXO) if sentenca else membro(1, "alto", cor, pele, ROXO, por(pena, 852, 590, 12, .95)) if insp else membro(1, "ouvido", cor, pele, ROXO) if des else membro(1, "baixo", cor, pele, ROXO, por(pena, 640, 950, -30, .85))
    perg = por(forma("M-90 -110 H76 Q104 -110 104 -84 H70 V96 Q70 116 50 116 H-100 Q-76 112 -76 90 V-84 Q-76 -108 -90 -110 Z", "#F6DFA4") + traco("M-44 -62 H36 M-44 -30 H20 M-44 14 H36 M-44 46 H20", 8, "#C49A58"), 636, 970, 8)
    return s + membro(-1, "baixo", cor, pele, ROXO, perg)

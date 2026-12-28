"""Cartomâncio Profetúrio. A ficha está em docs/personagens/cartomancio-profeturio/ficha.md."""
import math
from pecas_de_juiz import *

EXPRESSOES = ("calmo", "visionario", "agourento", "sentenca")   # a primeira é a de repouso


def desenhar(exp, fala):
    visao, press, sentenca = exp == "visionario", exp == "agourento", exp == "sentenca"
    pele, esc = ("#8FB8A8", "#5F8A80") if visao else ("#C58A5A", "#985F3C")
    cor, cor_esc, capuz, capuz_esc = NOITE, "#150E30", "#3D2F7A", "#2A1F58"
    brilho_ = "#7CF5D2" if visao else "#F26A7E" if press else "#C9A6F2"
    s = ""
    if visao: s += "".join(bola(500, 480, r, k, 0) for r, k in ((420, "#6A2A5E"), (330, "#5A3A78")))
    if press: s += fumaca(170, 220, 1.3, "#3A2A44") + fumaca(830, 200, 1.4, "#3A2A44") + raio(150, 370, 1, 12, "#C9A6F2") + raio(860, 360, 1, -12, "#C9A6F2")
    s += toga(cor, cor_esc, OURO, None)
    lua = lambda x, y, g, e: por(forma("M14 -34 A36 36 0 1 0 14 34 A28 28 0 1 1 14 -34 Z", OURO, 7), x, y, g, e)
    c = forma("M500 60 C380 110 262 260 268 470 C270 640 290 760 350 850 H650 C710 760 730 640 732 470 C738 260 620 110 500 60 Z", capuz) + mancha("M500 60 C620 110 738 260 732 470 C730 640 710 760 650 850 H600 C660 700 690 420 640 280 C600 170 550 110 500 60 Z", capuz_esc)
    c += "".join(cacho(500 + l * dx, y, 38) for l in (-1, 1) for dx, y in ((150, 380), (166, 460), (168, 542), (158, 624)))
    c += rosto(pele, esc, 144, 270, 740, .4)
    if visao: c += "".join(f'<ellipse cx="{500 + l * 70}" cy="486" rx="46" ry="42" fill="{brilho_}" stroke="{TINTA}" stroke-width="10"/>' + f'<ellipse cx="{500 + l * 70}" cy="486" rx="24" ry="22" fill="#E6FFF6"/>' for l in (-1, 1))
    else: c += olhos(486, 70, 44, 42, "bravo" if press else "fecha" if sentenca else "sono", pele, 15)
    c += sobr(410, 70, 24 if press else 4, -12, 46, 18, "#4A3A3A") + nariz(pele, 590, .84)
    c += f'<ellipse cx="500" cy="368" rx="38" ry="24" fill="{BRANCO}" stroke="{TINTA}" stroke-width="9"/>' + (bola(500, 368, 14, brilho_, 5) if visao or press else traco("M464 368 H536", 9))
    c += boca(648, "torto" if not (press or visao) else "dentes" if press else "susto", fala, 42)
    bar = "#6A5A6E"
    c += "".join(por(forma("M2 -6 Q46 -24 92 20 Q120 60 100 96 Q90 50 50 28 Q20 14 2 10 Z", bar, 7), 500, 632, 0, .9, l < 0) for l in (-1, 1)) + forma("M462 726 Q500 700 538 726 Q530 830 500 880 Q470 830 462 726 Z", bar, 9)
    c += traco("M500 60 C400 130 330 260 340 360 M500 60 C600 130 670 260 660 360 M340 360 Q400 260 500 256 Q600 260 660 360", 9) + traco("M340 360 Q400 260 500 256 Q600 260 660 360", 20) + traco("M340 360 Q400 260 500 256 Q600 260 660 360", 8, OURO) + estrela(500, 190, 42) + lua(400, 236, -20, .7) + por(lua(0, 0, 0, .7), 600, 236, 20, 1, True)
    s += cabeca(c, 0, 0, -8 if visao else 0)
    s += estrela(250, 960, 24, OURO, 10, 7) + estrela(760, 1000, 20, OURO, -10, 6) + lua(700, 890, -14, .7)
    if sentenca: s += bate(cor, pele, OURO)
    else:
        bolaC = bola(500, 990, 104, "#B9E8F2" if not (visao or press) else brilho_) + bola(500, 990, 70, "#DFF7FA" if not (visao or press) else "#E6FFF6" if visao else "#FFC2C4", 0) + traco("M432 950 Q446 914 486 902", 13, BRANCO) + (olho(500, 994, 48, 32, (0, 0), 16, fixo=True) if visao or press else espiral(500, 992, 42, 2, 7, "#5BA9C0")) + forma("M400 1070 H600 L626 1110 H374 Z", OURO)
        return s + bolaC + membro(1, "aponta", cor, pele, OURO) + membro(-1, "peito", cor, pele, OURO) if press else s + bolaC + membro(1, "aberta" if visao else "peito", cor, pele, OURO) + membro(-1, "aberta" if visao else "peito", cor, pele, OURO)
    cartas = "".join(por(f'<rect x="-50" y="-150" width="100" height="150" rx="12" fill="{ROXO}" stroke="{TINTA}" stroke-width="10"/>' + (estrela(0, -76, 30, OURO, 0, 7) if k == 1 else lua(0, -76, 0, .8)), 650, 1050, -30 + k * 24) for k in range(3))
    return s + membro(-1, "baixo", cor, pele, OURO, cartas)

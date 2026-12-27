"""Desfechos do caso 7: o sofá."""
from reu import *
almofada = lambda x, y, e=1, g=0, cor=ROSA: por(forma("M-60 -50 Q0 -34 60 -50 Q46 0 60 50 Q0 36 -60 50 Q-46 0 -60 -50 Z", cor) + circ(0, 0, 8, OURO, 5), x, y, e, g)
risco = lambda x, y, e=1: por(linha("M-44 -44 L44 44 M44 -44 L-44 44", 22) + linha("M-44 -44 L44 44 M44 -44 L-44 44", 9, CARMIM), x, y, e)

def vitoria():   # volta olímpica em torno da mesa de centro
    xadrez = linha("M1060 780 V330", 16) + caixa(860, 330, 200, 140, 6, CREME) + "".join(caixa(860 + a * 40, 330 + b * 35, 40, 35, 0, TINTA, 0) for a in range(5) for b in range(4) if (a + b) % 2)
    return [("pendula", xadrez), ("respira", vento("M40 470 H190", "M20 560 H150", "M60 650 H200")), ("pula", reu(560, 560, 1.15, "riso", maos=((-140, -220), (140, -200)))), ("objeto", 570, 580, 480, "pula"), ("flutua", confete(((330, 90), (450, 150), (720, 100), (820, 190), (1120, 180), (240, 240))))]

def minima():   # três pontos macios a menos
    carteira = girar(caixa(560, 330, 470, 300, 22, AZUL) + caixa(560, 330, 470, 60, 22, AZUL_ESC) + caixa(590, 420, 120, 150, 10, CREME) + por(reu(0, 0, .42), 650, 560) + linha("M740 440 H990", 9, CREME) + almofada(775, 530, .72) + almofada(870, 530, .72) + almofada(965, 530, .72) + risco(775, 530, .8) + risco(870, 530, .8) + risco(965, 530, .8), 5, 790, 480)
    return [("flutua", carteira), ("respira", sombra(290) + reu(290, 780, 1.4, "triste", (.8, -.4), ((-120, -40), (140, -150)), True)), ("testemunha", 1010, 700, 210, "treme")]

def maxima():   # ultrapassado por um caracol
    banco = caixa(300, 660, 190, 34, 12, MADEIRA_CLARA) + linha("M330 694 L312 760 M460 694 L478 760 M396 694 V760", 22) + linha("M330 694 L312 760 M460 694 L478 760 M396 694 V760", 10, MADEIRA) + circ(312, 766, 14, CINZA, 7) + circ(478, 766, 14, CINZA, 7) + circ(396, 766, 14, CINZA, 7)
    caracol = forma("M720 780 Q700 740 740 736 H930 Q960 736 970 690 L978 620 Q1000 590 1024 622 L1016 740 Q1006 780 960 780 Z", CREME_ESC) + circ(820, 670, 88, OURO) + espiral(820, 670, 66, 2.4, 9) + linha("M990 614 L976 556 M1010 612 L1030 556", 8) + circ(976, 548, 17, CREME, 6) + circ(1030, 548, 17, CREME, 6) + circ(970, 550, 7, TINTA, 0) + circ(1024, 550, 7, TINTA, 0) + sorriso(998, 660, 14, 10, 7)
    return [("respira", sombra(395, 170) + sombra(840, 170) + banco), ("respira", reu(395, 664, 1.25, "cansado", (.9, 0), ((-120, -30), (130, -50)), True)), ("danca", caracol), ("respira", vento("M600 640 H680", "M590 710 H660"))]

def vitoria_recurso():   # sem limite de velocidade no céu
    return [("flutua", nuvem(290, 690, 1.3) + nuvem(900, 710, 1.5) + nuvem(1010, 200, .8) + nuvem(200, 180, .7)), ("respira", vento("M60 430 H230", "M40 520 H200")), ("flutua", forma("M400 500 Q250 340 180 380 Q230 420 220 460 Q270 470 270 510 Q330 520 400 560 Z", CREME) + reu(570, 500, 1.15, "riso", maos=((-140, -220), (150, -190)), extra=oculos_de_sol())), ("objeto", 580, 520, 480, "flutua")]

def derrota_recurso():   # sofá apreendido, com trava na roda. O guincho é ele
    corda = linha("M470 620 Q600 650 700 610", 20) + linha("M470 620 Q600 650 700 610", 8, CREME_ESC)
    trava = caixa(790, 690, 90, 60, 12, OURO) + linha("M808 690 V672 Q834 642 862 672 V690", 14) + linha("M835 712 V730", 9)
    return [("objeto", 880, 560, 440, "treme"), ("respira", trava), ("danca", corda + sombra(330) + reu(330, 780, 1.4, "cansado", (-.7, .1), ((-150, -90), (110, -120)), True) + gota(190, 440, 1) + gota(150, 510, .8)), ("testemunha", 860, 220, 230, "pulsa")]

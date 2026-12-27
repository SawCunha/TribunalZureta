"""Desfechos do caso 13: o horizonte."""
from reu import *
navio = lambda x, y, e=1: por(forma("M-90 0 H90 L62 46 H-66 Z", CARMIM) + caixa(-46, -40, 96, 42, 6, CREME) + caixa(-6, -80, 28, 42, 4, OURO) + circ(-20, -20, 8, AZUL, 5) + circ(10, -20, 8, AZUL, 5), x, y, e)
pano = lambda x, w: caixa(x, 80, w, 560, 14, CREME_ESC) + "".join(linha(f"M{x + k} 90 V630", 6, "#C29E6B") for k in range(28, int(w) - 8, 36))

def vitoria():   # abre a cortina como quem abre o show; quarenta turistas aplaudem
    mar = caixa(190, 100, 820, 520, 10, "#BFE4F2") + caixa(190, 400, 820, 220, 0, AZUL_ESC) + linha("M260 470 q30 -18 60 0 t60 0 M700 520 q30 -18 60 0 t60 0", 7, AZUL) + sol(760, 330, 60) + caixa(190, 400, 820, 12, 0, TINTA, 0) + navio(440, 390, 1.1)
    return [("respira", mar), ("respira", pano(110, 150) + pano(940, 150) + linha("M80 76 H1120", 26) + linha("M80 76 H1120", 12, OURO) + circ(70, 76, 20, OURO) + circ(1130, 76, 20, OURO)), ("pula", sombra(600) + reu(600, 780, 1.25, "riso", maos=((-190, -170), (190, -170)))), ("flutua", confete(((330, 200), (560, 170), (860, 190), (130, 720), (1050, 720))))]

def minima():   # bege continua bege
    tina = forma("M470 570 H1030 L980 780 H520 Z", MADEIRA_CLARA) + linha("M484 630 H1016 M500 700 H1000", 9, CINZA_ESC) + forma("M500 570 Q560 500 640 540 Q700 470 780 530 Q860 480 910 540 Q980 510 1000 570 Z", CREME_ESC)
    bolhas = "".join(circ(x, y, r_, VIDRO, 6) + linha(f"M{x - r_ * .4:.0f} {y - r_ * .3:.0f} q4 -8 10 -10", 5, BRANCO) for x, y, r_ in ((560, 500, 30), (650, 440, 22), (820, 450, 34), (930, 490, 24), (740, 360, 18), (890, 340, 26), (620, 330, 14)))
    return [("respira", tina), ("flutua", bolhas), ("treme", sombra(330) + reu(330, 780, 1.4, "cansado", (.7, .5), ((-110, -40), (190, -160)), True) + gota(220, 440, .9)), ("testemunha", 1040, 260, 250, "pulsa")]

def maxima():   # se soltar, o mar escorre
    faixa = forma("M60 250 Q330 232 600 250 Q870 268 1140 250 V370 Q870 390 600 370 Q330 350 60 370 Z", AZUL_ESC) + linha("M60 250 Q330 232 600 250 Q870 268 1140 250", 13) + linha("M150 310 q30 -18 60 0 t60 0 M860 320 q30 -18 60 0 t60 0", 7, AZUL) + gota(200, 440, 1) + gota(980, 450, 1.1) + gota(1060, 420, .8)
    return [("pendula", navio(300, 200, 1.1) + faixa), ("treme", sombra(600) + reu(600, 780, 1.5, "susto", (0, -.8), ((-150, -270), (150, -270)), True) + gota(440, 540, 1) + gota(760, 520, .9)), ("testemunha", 990, 640, 280, "pulsa")]

def vitoria_recurso():   # navegou até a linha para conferir: estava lá
    mar = caixa(60, 560, 1080, 230, 30, AZUL_ESC) + linha("M140 640 q30 -18 60 0 t60 0 M820 660 q30 -18 60 0 t60 0 M480 730 q30 -18 60 0 t60 0", 8, AZUL)
    barco = forma("M360 560 H840 L770 690 H430 Z", CARMIM) + linha("M400 600 H800", 9, OURO) + linha("M730 560 V200", 18) + forma("M742 210 Q900 350 742 500 Z", CREME)
    return [("testemunha", 300, 440, 330, "pulsa"), ("respira", mar), ("danca", reu(570, 580, 1.15, "riso", maos=((-130, -210), (130, -190)))  + barco), ("flutua", ave_(960, 160) + ave_(1060, 230) + ave_(880, 90))]

def derrota_recurso():   # faltava uma cortina, e ele tinha a altura certa
    argolas = "".join(circ(x, 130, 17, OURO, 7) for x in range(330, 900, 78))
    corpo = pano(320, 560).replace('y="80"', 'y="130"') + "".join(circ(600 + k * 52, 300, 40, CREME, 8) + circ(600 + k * 52, 312, 17, TINTA, 0) for k in (-1, 1)) + linha("M560 390 Q600 362 640 390", 11) + gota(500, 350, .8)
    return [("respira", linha("M160 124 H1040", 26) + linha("M160 124 H1040", 12, OURO) + circ(150, 124, 22, OURO) + circ(1050, 124, 22, OURO)), ("pendula", corpo + argolas), ("testemunha", 1040, 620, 300, "pulsa"), ("respira", circ(320, 480, 24, CORPO, 8) + circ(880, 480, 24, CORPO, 8))]

ave_ = lambda x, y: linha(f"M{x - 34} {y} Q{x - 16} {y - 26} {x} {y} Q{x + 16} {y - 26} {x + 34} {y}", 10)

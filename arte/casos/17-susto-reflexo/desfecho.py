"""Desfechos do caso 17: o reflexo."""
from reu import *

def espelho(x, y, dentro, e=1):
    return por(elip(0, 0, 220, 290, OURO) + elip(0, 0, 184, 252, VIDRO) + dentro + linha("M-120 -130 Q-90 -190 -40 -214", 11, BRANCO) + "".join(circ(a, b, 24, OURO, 7) for a, b in ((0, -292), (-222, 0), (222, 0), (0, 292))), x, y, e)

def vitoria():   # os dois riram ao mesmo tempo, como sempre
    return [("respira", espelho(830, 400, por(reu(0, 170, 1.15, "riso", maos=((-110, -190), (118, -60)), cor="#6D5580"), 0, 0), 1.15) + caixa(790, 730, 90, 54, 8, OURO)), ("danca", sombra(370) + reu(370, 780, 1.45, "riso", maos=((-126, -60), (150, -200)))), ("flutua", confete(((120, 160), (260, 90), (480, 120), (600, 220), (1110, 120), (90, 420))))]

def minima():   # rosas, e um pedido para não contar aos seguidores
    return [("testemunha", 860, 500, 540, "respira"), ("respira", sombra(340) + reu(340, 780, 1.4, "triste", (.8, -.2), ((-100, -40), (170, -140)), True, extra=flores(188, -196, 1.3, 12)))]

def maxima():   # dez anos de palpite
    cabelo = "".join(linha(f"M{x} -226 Q{x + a} -290 {x + b} {c_}", 15, OURO_ESC) for x, a, b, c_ in ((-60, -60, -90, -270), (-36, 10, -50, -330), (-6, -40, 26, -340), (20, 60, 40, -290), (50, 10, 104, -320), (66, 60, 110, -250)))
    pente = girar(caixa(-60, -300, 110, 26, 6, ROSA, 7) + linha("M-48 -274 V-248 M-28 -274 V-248 M-8 -274 V-248 M12 -274 V-248 M34 -274 V-248", 7), 24, 0, -280)
    lencol = elip(880, 380, 232, 300, OURO) + forma("M620 250 Q880 60 1140 250 L1170 640 Q1120 600 1070 650 Q1010 600 950 650 Q890 600 830 650 Q770 600 710 650 Q650 610 600 640 Z", CREME) + linha("M720 260 Q700 420 730 560 M880 220 V570 M1040 260 Q1060 420 1030 560", 7, CREME_ESC) + caixa(836, 660, 88, 122, 8, OURO)
    return [("respira", lencol), ("respira", sombra(350) + reu(350, 780, 1.45, "serio", (-.3, -.8), ((-120, -40), (110, -236)), True, extra=cabelo + pente) + linha("M190 220 l-30 -20 M200 160 l-14 -30", 8, CREME))]

def vitoria_recurso():   # o reflexo saiu para dançar, e o espelho ficou sozinho
    return [("respira", espelho(600, 330, "", .95)), ("danca", sombra(360) + reu(360, 780, 1.4, "riso", maos=((-140, -200), (150, -120)))), ("danca", sombra(830) + reu(830, 780, 1.4, "riso", maos=((-160, -120), (140, -200)), cor="#6D5580")), ("flutua", nota(160, 220, 1.8) + nota(1010, 200, 1.9, OURO) + coracao(595, 560, 1.5))]

def derrota_recurso():   # o reflexo ensaiou a semana inteira
    bu = reu(0, 220, 1.55, "bocejo", maos=((-104, -230), (104, -230)), cor="#6D5580")
    return [("pulsa", espelho(820, 400, por(bu, 0, 0), 1.25) + linha("M520 160 l-44 -30 M500 260 h-54 M1110 130 l30 -30", 11, CREME)), ("treme", sombra(300) + reu(300, 700, 1.4, "susto", (.8, -.2), ((-130, -210), (130, -210)), True) + linha("M200 740 v30 M300 750 v30 M400 740 v30", 9, CREME))]

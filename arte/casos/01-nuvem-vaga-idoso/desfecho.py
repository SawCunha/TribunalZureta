"""Desfechos do caso 1: a nuvem."""
from reu import *

def vitoria():   # vai embora montado nela, com o barbante cortado; o cone ficou sem réu e sem vaga
    return [("testemunha", 190, 600, 340, "treme"), ("respira", sombra(690, 210) + linha("M960 780 V560 Q960 520 1010 520 H1050", 16) + caixa(1000, 470, 90, 110, 12, AZUL_ESC) + forma("M1016 540 V524 L1026 502 H1064 L1074 524 V540 Z", CREME, 5) + circ(1029, 541, 8, TINTA, 0) + circ(1061, 541, 8, TINTA, 0)),
            ("flutua", reu(690, 440, 1.05, "riso", maos=((-150, -230), (150, -230))) + nuvem(700, 470, 1.55, rosto(-20, 0, 24, 34, .3, -.2)) + linha("M640 566 Q600 640 650 690 Q690 720 660 750", 7, CREME_ESC) + confete(((420, 120), (520, 60), (880, 70), (980, 160), (1040, 300), (380, 260))))]

def minima():   # de joelhos para o céu, que ainda não decidiu se aceita
    return [("flutua", nuvem(760, 230, 1.7, rosto(-20, 0, 26, 36, -.5, .7, CINZA, .35, "serio")) + sol(1040, 130, 62, rosto(1040, 122, 14, 20, -.6, .6, boca_="serio"))),
            ("respira", sombra(360) + reu(360, 780, 1.25, "triste", (.7, -.8), ((-60, -60), (150, -190)), True, extra=flores(168, -240, .9, 14)) + balao(560, 420, 200, 120, coracao(0, 0, 1.7), (450, 520)))]

def maxima():   # sopra há dias, e a nuvem não tem pressa
    placa = linha("M1080 780 V560", 20) + forma("M960 500 H1120 L1164 545 L1120 590 H960 Z", MENTA_ESC) + "".join(caixa(x, 560 - h, 24, h, 2, CREME, 5) for x, h in ((985, 30), (1014, 46), (1043, 24), (1072, 38)))
    return [("respira", placa + vento("M430 610 Q560 560 640 600 Q700 626 700 580 Q694 548 664 562", "M440 660 Q620 640 760 660", "M430 560 Q520 500 620 510")),
            ("flutua", nuvem(800, 330, 1.75, rosto(-20, 2, 26, 36, -.8, .3, CINZA, .5, "serio"))),
            ("treme", sombra(280) + reu(280, 780, 1.35, "sopra", (.8, -.5), ((-110, -30), (96, -150)), True) + gota(150, 470, 1) + gota(420, 450, .8))]

def vitoria_recurso():   # a vaga agora é dela, com direito a guarda-sol
    vaga = forma("M430 780 L520 640 H1040 L1130 780 Z", AZUL_ESC) + linha("M430 780 L520 640 M1130 780 L1040 640", 16, CREME)
    return [("respira", vaga), ("flutua", nuvem(780, 560, 1.6, rosto(-20, 6, 24, 34, 0, .2, CINZA, .6)) + coroa(0) .replace("translate(0 0)", "translate(700 408)")), ("danca", sombra(270) + reu(270, 780, 1.35, "riso", maos=((-140, -200), (160, -170)), extra=por(caixa(-52, -34, 104, 68, 10, CREME, 7) + nuvem(-22, 0, .22) + linha("M14 -10 H40 M14 10 H34", 6, CREME_ESC), 176, -210, 1, 8))), ("testemunha", 1050, 330, 240, "treme")]

def derrota_recurso():   # ela aceitou ir embora. Com ele
    pingos = "".join(gota(x, y, .9) for x, y in ((470, 330), (560, 400), (650, 340), (740, 410), (510, 470), (700, 500), (800, 340), (430, 420)))
    return [("respira", sol(150, 150, 66, rosto(150, 142, 15, 21)) + sol(1050, 150, 66, rosto(1050, 142, 15, 21))), ("flutua", nuvenzinha_com_chuva(620, 200, 1.5)), ("pula", pingos), ("respira", elip(620, 776, 260, 24, AZUL) + reu(620, 770, 1.4, "triste", (0, -.8), ((-120, -30), (120, -30)), True)), ("testemunha", 1010, 610, 330, "respira")]

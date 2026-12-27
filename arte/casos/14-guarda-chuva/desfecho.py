"""Desfechos do caso 14: o guarda-chuva."""
from reu import *

def chapeu(x, y, e=1, a=ROSA, b=ROXO, cabo=True, cara=""):
    return por((linha("M0 -20 V210 Q0 246 34 240 Q56 232 52 206", 20) + linha("M0 -20 V210 Q0 246 34 240 Q56 232 52 206", 8, MADEIRA_CLARA) if cabo else "") + forma("M-210 0 Q-196 -170 0 -178 Q196 -170 210 0 Q174 -34 140 0 Q106 -34 70 0 Q36 -34 0 0 Q-36 -34 -70 0 Q-106 -34 -140 0 Q-174 -34 -210 0 Z", a) + forma("M-70 0 Q-60 -130 0 -178 Q60 -130 70 0 Q36 -34 0 0 Q-36 -34 -70 0 Z", b, 7) + linha("M0 -178 V-200", 12) + cara, x, y, e)
chuva = lambda pontos: "".join(gota(x, y, 1) for x, y in pontos)

def vitoria():   # dança na poça, com o carimbo da chuva no cabo
    poca = elip(620, 776, 330, 26, AZUL) + linha("M430 740 L400 690 M820 740 L850 690 M620 736 V700", 9, AZUL)
    return [("respira", poca), ("flutua", chuva(((110, 120), (230, 260), (90, 420), (1040, 130), (1110, 300), (980, 420), (160, 600), (1080, 580)))), ("danca", reu(620, 760, 1.4, "riso", maos=((-150, -180), (120, -190)), g=-6) + chapeu(810, 320, 1.35) + carimbo(812, 480, 34, MENTA_ESC))]

def minima():   # a fila das gotas; a próxima vem sem senha
    fila = lambda x, y, e, h: por(forma("M0 -110 Q76 -10 70 40 Q58 96 0 96 Q-58 96 -70 40 Q-76 -10 0 -110 Z", AZUL) + rosto(0, 26, 19, 25, -.6, 0, AZUL_ESC, .3, h), x, y, e)
    return [("pula", fila(1090, 690, .72, "serio") + fila(950, 670, .85, "bravo") + fila(780, 650, 1.05, "serio")), ("respira", sombra(330) + reu(330, 780, 1.4, "triste", (.8, .1), ((-110, -40), (190, -110)), True) + documento(610, 600, 110, 140, linha("M-30 -36 H30 M-30 -10 H30 M-30 16 H6", 7, CREME_ESC) + gota(22, 40, .5), 8)), ("flutua", chuva(((120, 130), (260, 220), (520, 120), (720, 210), (980, 110), (1110, 240))))]

def maxima():   # ele, enfim, seco
    return [("flutua", chuva(((90, 110), (230, 60), (420, 40), (600, 70), (780, 40), (960, 80), (1100, 130), (120, 330), (1080, 340)))), ("danca", chapeu(640, 690, .56, ROSA, ROXO, True, rosto(0, -100, 32, 44, 0, -.4))), ("treme", reu(640, 530, 1.6, "cansado", (0, .8), ((-330, -190), (330, -190)), True) + gota(320, 400, 1) + gota(960, 400, 1)), ("respira", sombra(640, 190) + linha("M530 520 L510 770 M750 520 L770 770", 40) + linha("M530 526 L510 766 M750 526 L770 766", 23, CORPO))]

def vitoria_recurso():   # a chuva pediu desculpas, em sete cores
    arco = "".join(f'<path d="M{150 + k * 30} 780 A{450 - k * 30} {450 - k * 30} 0 0 1 {1050 - k * 30} 780" fill="none" stroke="{cor}" stroke-width="31"/>' for k, cor in enumerate((CARMIM, OURO_ESC, OURO, MENTA, AZUL, AZUL_ESC, ROXO)))
    borda = "".join(linha(f"M{a} 780 A{r_} {r_} 0 0 1 {1200 - a} 780", 8) for a, r_ in ((135, 465), (345, 255)))
    return [("respira", arco + borda), ("flutua", sol(1040, 150, 62, rosto(1040, 142, 15, 21))), ("danca", sombra(600) + reu(600, 780, 1.4, "riso", maos=((-130, -190), (130, -190)))), ("testemunha", 190, 620, 300, "pula"), ("objeto", 1010, 630, 300, "flutua")]

def derrota_recurso():   # a autorização saiu: chove só do lado de dentro
    dentro = "".join(gota(x, y, 1) for x, y in ((470, 400), (560, 360), (650, 410), (740, 370), (500, 500), (720, 500), (430, 560), (790, 590)))
    return [("flutua", sol(170, 170, 66, rosto(170, 162, 15, 21))), ("pula", dentro), ("treme", elip(620, 776, 220, 22, AZUL) + reu(600, 770, 1.35, "triste", (0, -.7), ((-110, -40), (120, -120)), True) + chapeu(764, 350, 1.4)), ("testemunha", 1080, 650, 240, "respira")]

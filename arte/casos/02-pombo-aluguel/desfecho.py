"""Desfechos do caso 2: o pombo."""
from reu import *
milho = lambda x, y, e=1, g=0: por(forma("M-20 34 Q-32 -14 0 -40 Q32 -14 20 34 Z", OURO, 7) + linha("M-14 -4 H14 M-18 14 H18 M0 -30 V30", 4, OURO_ESC) + forma("M-30 38 Q-30 4 0 38 Q30 4 30 38 Q0 56 -30 38 Z", MENTA_ESC, 6), x, y, e, g)

def vitoria():   # contrato rasgado; o pombo agora é sócio
    rasgado = girar(forma("M0 0 H90 L70 40 L96 76 L74 110 L90 150 H0 Z", CREME, 8) + linha("M18 34 H54 M18 66 H60 M18 98 H50", 6, CREME_ESC), -18, 45, 75)
    return [("testemunha", 850, 560, 450, "danca"), ("pula", sombra(400) + reu(400, 780, 1.35, "riso", maos=((-140, -230), (150, -210)), extra=milho(-150, -290, 1.5, -14) + milho(160, -268, 1.5, 14))),
            ("flutua", por(rasgado, 560, 70) + f'<g transform="translate(800 110) scale(-1 1)">{rasgado}</g>' + confete(((90, 160), (200, 90), (470, 60), (960, 90), (1100, 180))))]

def minima():   # um mês, pago em grãos contados
    graos = "".join(circ(x, y, 11, OURO, 6) for x, y in ((520, 765), (560, 748), (590, 768), (640, 762), (560, 772), (505, 748), (680, 770)))
    saco = forma("M40 0 Q-6 150 62 176 H190 Q250 150 206 0 Z", CREME_ESC) + forma("M30 -14 L56 -36 L82 -14 L110 -38 L138 -14 L168 -36 L200 -8 L190 14 H46 Z", CREME_ESC) + linha("M44 12 H202", 13, CARMIM) + milho(122, 96, 1)
    return [("testemunha", 900, 560, 450, "respira"), ("respira", sombra(280) + reu(280, 780, 1.35, "triste", (.8, .3), ((-120, -40), (150, -130)), True) + por(saco, 440, 590) + graos + milho(600, 560, 1.1, 20))]

def maxima():   # de favor, no andar de baixo
    casa = caixa(590, 560, 60, 230, 6, MADEIRA_ESC) + caixa(400, 250, 440, 330, 16, MADEIRA) + forma("M350 270 L620 90 L890 270 Z", CARMIM) + linha("M410 420 H830", 6, MADEIRA_ESC) + caixa(420, 560, 400, 34, 12, MADEIRA_CLARA)
    porta = forma("M520 560 V440 Q520 310 620 310 Q720 310 720 440 V560 Z", TINTA)
    return [("respira", casa + porta + linha("M530 550 L560 530 L590 552 L620 528 L650 552 L680 530 L712 550", 8, OURO)), ("pendula", reu(620, 558, .84, "triste", (.2, -.8), (None, None), True) + linha("M500 580 Q560 550 640 590", 0)),
            ("testemunha", 1010, 620, 330, "respira"), ("respira", circ(560, 556, 17, CORPO, 8) + circ(680, 556, 17, CORPO, 8) + milho(330, 730, 1.2, -60) + milho(390, 750, 1.2, 70))]

def vitoria_recurso():   # os papéis se inverteram: o pombo é inquilino
    poltrona = caixa(180, 470, 420, 260, 60, CARMIM) + caixa(140, 590, 90, 180, 34, CARMIM) + caixa(550, 590, 90, 180, 34, CARMIM)
    chaves = circ(0, 0, 30, OURO) + circ(0, 0, 13, CARMIM_ESC, 6) + "".join(girar(caixa(-7, 28, 14, 60, 4, OURO, 6) + caixa(5, 66, 16, 12, 2, OURO, 5), g) for g in (-34, 0, 34))
    return [("respira", poltrona + reu(390, 740, 1.3, "riso", maos=((-130, -60), (150, -200)), extra=por(chaves, 156, -220))), ("testemunha", 900, 580, 410, "treme"), ("pula", "".join(milho(x, y, .9, g) for x, y, g in ((680, 740, -70), (730, 700, -20), (770, 750, 60))))]

def derrota_recurso():   # a notícia correu, e o bando veio cobrar atrasados
    avezinha = lambda x, y, e, s=1: f'<g transform="translate({x} {y}) scale({e * s} {e})">' + forma("M-70 100 Q-100 0 -40 -40 Q-50 -120 10 -122 Q70 -118 60 -40 Q100 10 74 100 Z", CINZA) + rosto(8, -78, 18, 23, -.6, .2, CINZA_ESC, .4, "bravo").split('<path')[0] + olhos(8, -78, 18, 23, -.6, .2, CINZA_ESC, .4) + forma("M-6 -60 H20 L6 -34 Z", OURO, 6) + linha("M-20 -20 H36", 12, MENTA_ESC) + "</g>" + papelzinho(x - 70 * s * e, y + 40 * e, .8 * e, -8 * s)
    return [("testemunha", 600, 210, 330, "respira"), ("pula", avezinha(170, 660, 1.1, -1) + avezinha(1040, 660, 1.1)), ("treme", sombra(600) + reu(600, 780, 1.3, "susto", (0, -.6), ((-110, -60), (110, -60)), True)), ("danca", avezinha(330, 700, .8, -1) + avezinha(880, 700, .8))]

"""Desfechos do caso 8: o silêncio."""
from reu import *

def vitoria():   # sai na ponta do pé; a vizinhança, enfim, dorme
    predio = lambda x, h: caixa(x, 780 - h, 180, h, 6, VINHO) + "".join(caixa(x + 26 + a * 74, 810 - h + b * 90, 52, 56, 6, ROXO, 6) + linha(f"M{x + 40 + a * 74} {838 - h + b * 90} q12 10 24 0", 5, CREME) for a in range(2) for b in range(int((h - 60) / 90)))
    return [("respira", predio(40, 520) + predio(960, 580)), ("flutua", lua(600, 150, 90) + "".join(brilho(x, y, 24, OURO) for x, y in ((380, 130), (800, 90), (300, 320), (860, 300)))),
            ("respira", sombra(500) + reu(500, 780, 1.4, "feliz", (.6, .2), ((-26, -112), (130, -60)), extra=linha("M-26 -130 V-104", 0))), ("objeto", 790, 640, 300, "danca")]

def minima():   # uma hora de palmas, sem ninguém para pedir bis
    mao = lambda x, g: por(forma("M-34 50 V-10 Q-60 -30 -48 -46 Q-34 -54 -22 -34 V-86 Q-22 -100 -8 -100 Q6 -100 6 -86 V-94 Q8 -106 20 -104 Q32 -102 32 -88 V-70 Q46 -76 50 -58 V50 Q8 70 -34 50 Z", ROSA), x, 330, 1.5, g)
    estalo = linha("M600 200 V120 M500 220 L450 150 M700 220 L750 150", 20) + linha("M600 200 V120 M500 220 L450 150 M700 220 L750 150", 9, OURO)
    return [("respira", relogio_(1010, 250, 120, 330, 0)), ("treme", mao(510, 14) + mao(690, -14) + estalo), ("respira", sombra(600) + reu(600, 780, 1.4, "cansado", (0, -.5), ((-110, -230), (110, -230)), True)), ("testemunha", 180, 610, 320, "danca")]

def maxima():   # volume dez, sem botão de desligar
    caixa_ = caixa(380, 300, 440, 480, 30, VINHO) + circ(600, 600, 140, CINZA_ESC) + circ(600, 600, 92, TINTA, 7) + circ(600, 600, 40, CINZA, 6) + "".join(circ(x, y, 10, OURO, 5) for x, y in ((410, 330), (790, 330), (410, 750), (790, 750))) + "".join(circ(x, 430, 16, cor, 6) for x, cor in ((540, ROSA), (600, OURO), (660, MENTA)))
    ondas = vento("M330 440 Q270 560 330 690", "M260 400 Q170 560 260 730", "M870 440 Q930 560 870 690", "M940 400 Q1030 560 940 730")
    return [("pulsa", ondas), ("pulsa", reu(600, 330, 1.05, "susto", (0, 0), (None, None), True)), ("treme", caixa_), ("pula", nota(120, 260, 2) + nota(1040, 220, 2.2) + nota(230, 140, 1.5, OURO) + nota(930, 110, 1.4, ROSA))]

def vitoria_recurso():   # silêncio legalizado, vendido a metro
    balcao = caixa(260, 600, 680, 44, 12, MADEIRA_CLARA) + caixa(290, 644, 620, 140, 6, MADEIRA)
    rolo = lambda x, cor: circ(x, 540, 54, cor) + circ(x, 540, 20, CREME, 7)
    mudo = lambda x, y, e: por(balao(0, 0, 160, 104, linha("M-30 0 H30", 9, CREME_ESC), (0, 90)), x, y, e)
    return [("danca", reu(600, 640, 1.35, "riso", maos=((-150, -170), (150, -170)))), ("respira", balcao + rolo(350, AZUL) + rolo(470, ROSA) + rolo(850, MENTA)), ("testemunha", 1070, 610, 300, "respira"), ("flutua", mudo(190, 200, 1.1) + mudo(380, 120, .9) + mudo(850, 130, 1) + mudo(130, 420, .8))]

def derrota_recurso():   # a festa mudou para a casa dele
    chapeu = por(forma("M-50 0 L0 -120 L50 0 Z", MENTA) + circ(0, -120, 16, OURO) + linha("M-28 -40 L18 -56 M-42 -14 L34 -34", 8, CREME), 0, -230)
    lingua = lambda x, y, s: f'<g transform="translate({x} {y}) scale({s} 1)">' + linha("M0 0 H120 Q170 0 160 -36 Q140 -56 126 -30", 24) + linha("M0 0 H120 Q170 0 160 -36 Q140 -56 126 -30", 11, ROSA) + "</g>"
    return [("pula", nota(130, 200, 2.2) + nota(1010, 180, 2.4, OURO) + nota(330, 110, 1.6, ROSA) + nota(830, 110, 1.7)), ("treme", sombra(600) + reu(600, 780, 1.45, "triste", (0, -.4), ((-96, -160), (96, -160)), True, extra=chapeu)), ("danca", lingua(230, 480, 1) + lingua(970, 480, -1)), ("testemunha", 190, 620, 320, "danca"), ("testemunha", 1010, 620, 320, "danca")]

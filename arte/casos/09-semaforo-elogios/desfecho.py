"""Desfechos do caso 9: o semáforo."""
from reu import *

def vitoria():   # foi amor verdadeiro, e o trânsito parou para ver
    return [("objeto", 800, 480, 560, "pulsa"), ("danca", sombra(360) + reu(360, 780, 1.4, "riso", maos=((-140, -160), (150, -160)), extra=flores(166, -220, 1.2, 12))), ("flutua", "".join(coracao(x, y, e) for x, y, e in ((540, 260, 1.6), (600, 150, 1.1), (470, 130, 1.3), (1060, 200, 1.5), (1010, 330, 1), (150, 260, 1.4))))]

def minima():   # a placa nem agradece
    placa = linha("M850 780 V470", 26) + linha("M850 780 V470", 12, CINZA) + girar(caixa(720, 190, 260, 260, 26, OURO), 45, 850, 320) + rosto(850, 300, 28, 40, -.5, .4, OURO_ESC, .45, "serio") + circ(780, 350, 16, ROSA, 0) + circ(920, 350, 16, ROSA, 0)
    return [("pendula", placa), ("respira", sombra(320) + reu(320, 780, 1.4, "serio", (.8, -.6), ((-110, -40), (140, -170)), True) + balao(520, 330, 190, 130, coracao(-34, 0, 1.2) + coracao(34, 0, 1.2), (430, 470)))]

def maxima():   # três segundos por vez, no meio, sem ninguém notar
    corpo = linha("M600 780 V690", 40, CINZA_ESC) + caixa(430, 30, 340, 680, 60, VINHO) + circ(600, 150, 90, CARMIM_ESC) + circ(600, 590, 90, MENTA_ESC) + circ(600, 370, 116, OURO)
    aba = lambda y, r: forma(f"M{600 - r} {y} Q{600 - r} {y - r} 600 {y - r} Q{600 + r} {y - r} {600 + r} {y} Q{600 + r * .7} {y - r * .72} 600 {y - r * .72} Q{600 - r * .7} {y - r * .72} {600 - r} {y} Z", TINTA, 6)
    carro = lambda x, cor: forma(f"M{x} 770 V716 Q{x} 700 {x + 24} 698 L{x + 60} 652 H{x + 150} L{x + 186} 698 Q{x + 214} 700 {x + 214} 720 V770 Z", cor) + caixa(x + 70, 664, 70, 34, 6, CREME, 6) + circ(x + 50, 770, 24, CINZA_ESC, 7) + circ(x + 166, 770, 24, CINZA_ESC, 7)
    return [("respira", corpo), ("pulsa", reu(600, 470, .82, "cansado", (0, .3), (None, None), cor="#C98A12") + aba(150, 98) + aba(590, 98)), ("treme", carro(60, AZUL) + carro(900, ROSA)), ("pulsa", linha("M400 370 H330 M800 370 H870 M440 270 L390 230 M760 270 L810 230", 20) + linha("M400 370 H330 M800 370 H870 M440 270 L390 230 M760 270 L810 230", 9, OURO))]

SINAL = lambda x, y, e, k: por(linha("M0 120 V200", 20, CINZA_ESC) + caixa(-54, -130, 108, 260, 30, VINHO) + "".join(circ(0, -82 + n * 82, 32, (cor if n == k else CINZA_ESC), 7) for n, cor in enumerate((ROSA, OURO, MENTA))), x, y, e)

def vitoria_recurso():   # onda verde na cidade inteira
    carro = forma("M250 720 V600 Q250 570 300 566 H820 Q900 572 930 640 V720 Z", ROSA) + linha("M700 566 L660 470", 16) + circ(390, 724, 62, CINZA_ESC) + circ(390, 724, 26, CREME, 7) + circ(790, 724, 62, CINZA_ESC) + circ(790, 724, 26, CREME, 7) + circ(900, 636, 20, OURO, 7)
    return [("respira", "".join(SINAL(x, y, e, 2) for x, y, e in ((120, 330, 1), (330, 220, .85), (860, 220, .85), (1080, 330, 1)))), ("pula", reu(520, 640, 1.2, "riso", maos=((-140, -220), (140, -200)), extra=oculos_de_sol())), ("treme", carro), ("flutua", "".join(coracao(x, y, 1.1) for x, y in ((200, 540), (150, 450), (230, 620))))]

def derrota_recurso():   # elogiou, ofendeu-se todo mundo: onda vermelha
    barba = forma("M-70 -132 Q0 -96 70 -132 Q76 -50 0 10 Q-76 -50 -70 -132 Z", BRANCO, 8)
    return [("pulsa", "".join(SINAL(x, y, e, 0) for x, y, e in ((130, 360, 1.25), (340, 210, 1), (600, 160, .95), (860, 210, 1), (1070, 360, 1.25)))), ("respira", sombra(600) + reu(600, 780, 1.45, "cansado", (0, -.7), ((-120, -40), (130, -60)), True, extra=barba)), ("testemunha", 260, 660, 250, "respira")]

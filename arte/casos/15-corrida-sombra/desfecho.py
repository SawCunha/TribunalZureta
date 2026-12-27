"""Desfechos do caso 15: a sombra."""
from reu import *
ESCURO = "#1A0D1E"
medalha = lambda x, y, e=1: por(forma("M-34 -90 H-6 L14 -20 H-10 Z", MENTA, 6) + forma("M34 -90 H6 L-14 -20 H10 Z", AZUL_ESC, 6) + circ(0, 10, 40, OURO) + brilho(0, 10, 22, CREME, 4), x, y, e)

def vitoria():   # empate técnico: os dois no lugar mais alto
    podio = caixa(330, 600, 540, 180, 10, CARMIM) + caixa(130, 680, 200, 100, 10, CARMIM_ESC) + caixa(870, 710, 200, 70, 10, CARMIM_ESC) + brilho(600, 690, 50, OURO)
    return [("respira", podio), ("danca", reu(470, 602, 1.2, "riso", maos=((-140, -210), (120, -210)), extra=medalha(0, -40, .8))), ("danca", reu(735, 602, 1.2, "riso", maos=((-110, -210), (140, -210)), cor=ESCURO, extra=medalha(0, -40, .8))), ("flutua", confete(((150, 160), (290, 90), (430, 170), (600, 80), (780, 150), (930, 90), (1070, 190), (100, 420), (1110, 440))))]

def minima():   # a sombra nem suou
    return [("danca", sombra(850) + reu(850, 780, 1.45, "feliz", (-.6, 0), ((-150, -150), (140, -40)), cor=ESCURO)), ("respira", sombra(340) + reu(340, 780, 1.35, "triste", (.7, 0), ((-120, -40), (180, -150)), True)), ("pendula", medalha(612, 540, 1.3))]

def maxima():   # agora é ela que escolhe o caminho
    deitado = f'<g transform="translate(560 716) scale(1.5 .62) rotate(-78)">{reu(0, 0, 1, "cansado", (0, -.4), ((-130, -120), (130, -120)), True)}</g>'
    return [("respira", deitado), ("danca", reu(830, 780, 1.5, "feliz", (.8, 0), ((-120, -40), (150, -120)), cor=ESCURO, extra=caixa(-80, -246, 160, 20, 8, OURO) + forma("M-56 -240 Q-50 -300 0 -300 Q50 -300 56 -240 Z", OURO))), ("testemunha", 1080, 430, 230, "pendula"), ("respira", "".join(elip(x, y, 24, 11, CREME, 5) for x, y in ((180, 690), (110, 730), (70, 660))))]

def vitoria_recurso():   # volta olímpica: a sombra carrega, para variar
    return [("danca", sombra(600, 160) + reu(600, 780, 1.45, "feliz", (0, 0), ((-130, -210), (130, -210)), cor=ESCURO)), ("danca", reu(600, 440, 1.05, "riso", maos=((-140, -200), (140, -200)), extra=medalha(0, -40, .8))), ("testemunha", 1020, 580, 340, "danca"), ("flutua", confete(((130, 170), (260, 90), (420, 150), (800, 110), (930, 180), (1080, 120), (170, 420), (280, 560))))]

def derrota_recurso():   # ela chamou as primas
    prima = lambda x, y, e, h="riso": reu(x, y, e, h, maos=((-116, -40), (130, -190)), cor=ESCURO, extra=medalha(0, -30, .7))
    return [("danca", prima(200, 640, 1.05) + prima(1000, 640, 1.05)), ("pula", prima(420, 600, .95) + prima(790, 600, .95)), ("treme", sombra(600) + reu(600, 780, 1.4, "triste", (0, -.5), ((-120, -30), (120, -30)), True))]

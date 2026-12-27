"""Desfechos do caso 18: o eco."""
from reu import *
PONTOS = "".join(circ(k * 30, 0, 10, TINTA, 0) for k in (-1, 0, 1))
fala = lambda x, y, e=1, cor=CREME, ponta=None: por(balao(0, 0, 170, 110, PONTOS, ponta, cor), x, y, e)

def vitoria():   # solta tudo de uma vez, e a montanha volta a discordar
    garrafa = por(forma("M-26 -200 H26 V-120 Q80 -100 80 -40 V60 Q80 84 56 84 H-56 Q-80 84 -80 60 V-40 Q-80 -100 -26 -120 Z", MENTA) + linha("M-50 -30 V50", 9, CREME), 160, -190, .72, 34)
    return [("testemunha", 880, 520, 520, "pulsa"), ("flutua", fala(560, 330, .8) + fala(690, 200, 1) + fala(880, 100, 1.25) + confete(((130, 150), (300, 100), (1090, 220), (430, 170)))), ("pula", sombra(330) + reu(330, 780, 1.4, "riso", maos=((-140, -210), (140, -150)), extra=garrafa))]

def minima():   # repete tudo, repete tudo
    return [("respira", sombra(430) + sombra(800) + reu(430, 780, 1.4, "cansado", (.5, -.4), ((-120, -40), (120, -60)), True)), ("pulsa", fala(620, 300, 1.35, CREME, (-90, 110)) + fala(850, 170, 1.35, CREME, None)), ("testemunha", 930, 600, 370, "respira")]

def maxima():   # expediente integral, com vista
    monte = forma("M120 780 L420 330 L500 400 L600 290 L720 410 L790 350 L1090 780 Z", ROXO) + forma("M500 400 L600 290 L720 410 L660 440 L610 400 L560 450 Z", BRANCO) + rosto(610, 580, 44, 66, 0, -.7, VINHO, .35, "serio")
    corneta = por(forma("M0 -18 L110 -64 V64 L0 18 Z", OURO) + elip(110, 0, 18, 64, OURO_ESC) + caixa(-26, -18, 34, 36, 8, CARMIM), 60, -122, 1)
    return [("respira", monte), ("pulsa", fala(880, 90, 1.1) + fala(1040, 210, .85) + fala(1120, 320, .6) + fala(300, 110, 1.1) + fala(150, 220, .85) + fala(70, 330, .6)), ("treme", reu(600, 330, 1.15, "susto", (.6, 0), ((-120, -50), (90, -90)), True, extra=corneta))]

def vitoria_recurso():   # turnê esgotada: ele canta, a serra repete
    palco = caixa(120, 700, 960, 90, 14, CARMIM) + linha("M150 730 H1050", 10, OURO)
    monte = lambda x, e, cor: por(forma("M-150 0 L-40 -210 L0 -170 L40 -230 L160 0 Z", cor) + forma("M14 -194 L40 -230 L66 -182 L40 -166 Z", BRANCO, 6) + olhos(10, -110, 20, 28, 0, .2) + boca(10, -60, 26, 24), x, 704, e)
    micro = linha("M130 -20 V-150", 12) + circ(130, -166, 22, CINZA)
    return [("respira", palco), ("pulsa", monte(240, 1.1, ROXO) + monte(940, 1.1, AZUL_ESC)), ("danca", reu(570, 704, 1.35, "riso", maos=((-140, -210), (112, -110)), extra=micro)), ("pula", nota(180, 220, 1.9) + nota(400, 130, 1.6, OURO) + nota(800, 130, 1.7, ROSA) + nota(1010, 230, 2))]

def derrota_recurso():   # engarrafado, com validade
    garrafa = f'<path d="M520 60 H680 V210 Q850 260 850 400 V700 Q850 780 770 780 H430 Q350 780 350 700 V400 Q350 260 520 210 Z" fill="{MENTA}" fill-opacity="0.35" stroke="{TINTA}" stroke-width="14"/>' + caixa(530, 20, 140, 76, 12, MADEIRA_CLARA) + linha("M400 420 V640", 14, CREME)
    return [("treme", fala(600, 290, .8) + reu(600, 770, 1.35, "triste", (0, -.6), ((-100, -110), (100, -110)), True)), ("respira", garrafa), ("testemunha", 1010, 600, 350, "respira"), ("pulsa", fala(180, 260, .9) + fala(120, 420, .7))]

"""Desfechos do caso 11: a estátua."""
from reu import *
PEDRA = "#7FB3A2"
pena = lambda x, y, e=1, g=0: por(forma("M0 60 Q-44 0 0 -90 Q44 0 0 60 Z", CREME, 7) + linha("M0 90 V-60 M0 20 L-16 0 M0 0 L16 -20", 6), x, y, e, g)

def vitoria():   # os dois rindo, e a pena arquivada
    return [("objeto", 800, 560, 500, "treme"), ("danca", sombra(370) + reu(370, 780, 1.4, "riso", maos=((-130, -90), (170, -160)), extra=pena(190, -220, 1.3, 30))), ("flutua", confete(((110, 150), (260, 80), (520, 110), (700, 70), (1000, 110), (1110, 260))))]

def minima():   # contou com toda a seriedade; piorou
    micro = linha("M500 780 V560", 14) + linha("M460 780 H540", 14) + circ(500, 540, 26, CINZA) + linha("M484 534 H516 M484 546 H516", 5)
    return [("objeto", 890, 570, 460, "treme"), ("respira", sombra(330) + caixa(180, 744, 420, 40, 8, MADEIRA) + reu(330, 748, 1.35, "serio", (.6, 0), ((-110, -30), (120, -70)), True, extra=gravata(0, -90, .8)) + micro), ("respira", linha("M640 330 h60 M640 370 h40", 0))]

def maxima():   # um mês de bronze; ela mandou um cartão-postal
    base = caixa(200, 640, 460, 140, 10, CINZA) + caixa(170, 610, 520, 44, 10, CINZA_CLARO) + caixa(330, 680, 200, 66, 8, OURO) + linha("M360 704 H500 M360 724 H460", 6, OURO_ESC)
    chapeu = caixa(-86, -246, 172, 20, 9, PEDRA) + caixa(-48, -314, 96, 74, 12, PEDRA)
    pombo = por(forma("M-30 0 Q-44 -40 -10 -56 Q-8 -84 18 -80 Q40 -74 36 -50 L56 -44 L36 -38 Q40 0 0 4 Z", CINZA_CLARO, 7) + circ(20, -62, 5, TINTA, 0), 430, 218, 1.1)
    viaja = sombra(960) + reu(960, 780, 1.1, "riso", maos=((-120, -40), (120, -40)), cor=PEDRA, extra=caixa(-86, -246, 172, 20, 9, PEDRA) + caixa(-48, -314, 96, 74, 12, PEDRA) + linha("M-44 -146 Q-20 -160 0 -146 Q20 -160 44 -146", 13) + elip(0, -40, 122, 34, ROSA) + elip(0, -48, 84, 14, PEDRA, 6)) + por(mala(CARMIM, OURO), 1010, 600, .46)
    return [("respira", base), ("respira", reu(430, 616, 1.3, "triste", (.9, .1), ((-130, -30), (130, -210)), cor="#5E8F80", extra=chapeu) + linha("M600 340 V180", 14, CINZA_CLARO) + pombo), ("danca", viaja)]

def vitoria_recurso():   # ganhou a própria estátua. Também tem cócegas
    base = caixa(640, 620, 380, 160, 10, CINZA) + caixa(610, 590, 440, 44, 10, CINZA_CLARO) + caixa(740, 670, 180, 60, 8, OURO)
    return [("respira", base), ("treme", reu(830, 594, 1.25, "riso", maos=((-110, -60), (140, -210)), cor=PEDRA) + linha("M640 230 l-40 -20 M1030 230 l40 -20 M620 320 h-44 M1050 320 h44", 9, CREME)), ("danca", sombra(320) + reu(320, 780, 1.35, "riso", maos=((-120, -60), (180, -190)), extra=pena(206, -250, 1.4, 44))), ("testemunha", 1080, 650, 230, "danca")]

def derrota_recurso():   # olho por olho, pena por pena
    penas = pena(330, 400, 1.6, 60) + pena(870, 400, 1.6, -60) + pena(300, 610, 1.6, 90) + pena(900, 610, 1.6, -90) + pena(600, 210, 1.5, 180)
    return [("danca", penas), ("treme", sombra(600) + reu(600, 780, 1.5, "riso", maos=((-100, -50), (100, -50)), preso=True) + gota(470, 500, 1) + gota(730, 500, 1)), ("objeto", 1050, 610, 320, "treme"), ("testemunha", 150, 640, 280, "danca")]

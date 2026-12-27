"""Desfechos do caso 4: a segunda-feira usada."""
from reu import *

def dia(x, y, e=1, cor=ROSA, dentro="", g=0):
    return por(caixa(-78, -86, 156, 176, 12, CREME) + forma("M-78 -48 V-74 Q-78 -86 -66 -86 H66 Q78 -86 78 -74 V-48 Z", cor) + linha("M-40 -100 V-74 M40 -100 V-74", 11) + dentro, x, y, e, g)

def vitoria():   # vendeu o que restava e foi viver uma sexta de verdade
    praia = elip(620, 790, 560, 54, "#F4D08A") + guarda_sol(300, 780, 1.5)
    taca = por(forma("M-34 -40 H34 L6 0 V34 H20 V44 H-20 V34 H-6 V0 Z", MENTA, 7) + linha("M10 -40 L30 -74", 6, ROSA), 0, 0)
    return [("respira", praia), ("danca", reu(480, 780, 1.35, "riso", maos=((-140, -200), (146, -150)), extra=oculos_de_sol() + por(taca, 158, -206))), ("testemunha", 890, 570, 430, "danca"), ("flutua", confete(((90, 120), (640, 80), (760, 150), (1080, 120), (1140, 280))))]

def minima():   # um domingo, com nota e tudo
    return [("testemunha", 910, 560, 440, "respira"), ("respira", sombra(300) + reu(300, 780, 1.35, "triste", (.7, -.2), ((-120, -40), (170, -130)), True) + dia(590, 520, 1.25, MENTA_ESC, por(sol(0, 24, 22), 0, 0), 8) + moeda(470, 750) + moeda(520, 762) + moeda(500, 726))]

def maxima():   # sete vezes o despertador
    def segunda(k):
        a = math.radians(180 + k * 30)
        return dia(600 + 440 * math.cos(a), 480 + 380 * math.sin(a), .92, CINZA_ESC, por(rosto(0, 8, 20, 28, 0, .6, CREME_ESC, .4, "bravo"), 0, 0), (k - 3) * 9)
    caneca = caixa(-30, -34, 60, 66, 10, CREME, 7) + linha("M30 -18 Q58 -14 54 6 Q50 22 30 18", 9) + linha("M-10 -50 Q-20 -64 -8 -78 M12 -50 Q2 -64 14 -78", 6, CREME)
    return [("pulsa", "".join(segunda(k) for k in range(7))), ("respira", sombra(600) + reu(600, 780, 1.4, "cansado", (0, .4), ((-130, -50), (150, -110)), True, extra=por(caneca, 160, -156)) + elip(420, 772, 40, 12, MADEIRA_ESC, 6))]

def vitoria_recurso():   # pega a onda da semana, de pé numa sexta
    onda = forma("M40 780 Q120 560 330 610 Q520 650 640 560 Q820 420 1010 470 Q1120 520 1040 600 Q980 640 940 590 Q900 660 1160 780 Z", AZUL_ESC) + linha("M150 720 q40 -24 80 0 t80 0 M560 700 q40 -24 80 0 t80 0", 9, AZUL)
    prancha = girar(caixa(300, 540, 420, 44, 22, ROSA) + brilho(510, 562, 18, OURO, 4), -8, 510, 560)
    return [("respira", onda), ("danca", prancha + reu(500, 548, 1.2, "riso", maos=((-160, -130), (160, -180)), extra=oculos_de_sol())), ("testemunha", 990, 280, 290, "danca"), ("flutua", confete(((120, 160), (250, 90), (680, 100), (780, 190), (100, 380))))]

def derrota_recurso():   # presa no pé, até a próxima semana. Que também é segunda
    corrente = "".join(elip(x, y, 20, 13, CINZA, 7) for x, y in ((520, 766), (556, 760), (592, 766), (628, 758), (664, 764)))
    return [("treme", sombra(400) + reu(400, 780, 1.4, "cansado", (.8, .3), ((-120, -40), (130, -60)), True) + corrente), ("pulsa", dia(850, 600, 2, CINZA_ESC, rosto(0, 12, 22, 30, -.6, .2, CREME_ESC, .4, "bravo"))), ("flutua", despertador(230, 220, .9, -10) + despertador(560, 150, .7, 12))]

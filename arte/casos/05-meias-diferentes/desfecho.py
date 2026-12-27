"""Desfechos do caso 5: as meias."""
from reu import *
meia = lambda x, y, e, cor, cor2, g=0, cara="": por(forma("M-36 -90 H36 V26 L78 62 Q96 88 70 104 Q48 116 14 98 L-30 66 Q-38 58 -36 40 Z", cor) + caixa(-44, -104, 88, 32, 8, cor2) + linha("M-34 -40 H34 M-34 -8 H34", 9, cor2) + cara, x, y, e, g)

def vitoria():   # arroz, corações e o casal rumo à lua de mel
    arco = "".join(coracao(600 + 330 * math.cos(math.radians(180 + k * 22.5)), 330 + 270 * math.sin(math.radians(180 + k * 22.5)), 1.5, (ROSA, OURO, MENTA)[k % 3]) for k in range(9))
    return [("pulsa", arco), ("objeto", 620, 520, 480, "danca"), ("pula", sombra(210) + reu(210, 780, 1.25, "riso", maos=((-140, -210), (150, -190)), extra=gravata(0, -84, .7, ROSA)) + "".join(elip(x, y, 6, 12, CREME, 4) for x, y in ((420, 420), (470, 350), (380, 340), (520, 300), (440, 260), (350, 250)))), ("testemunha", 1010, 610, 330, "treme")]

def minima():   # a primeira sessão é sobre o sapato
    diva = caixa(560, 640, 540, 90, 34, CARMIM) + forma("M960 650 Q960 500 1060 500 Q1130 510 1110 660 Z", CARMIM) + caixa(590, 722, 28, 60, 4, MADEIRA_ESC) + caixa(1040, 722, 28, 60, 4, MADEIRA_ESC)
    bloco = documento(150, -120, 90, 116, linha("M-26 -26 H26 M-26 -4 H26 M-26 18 H8", 6, CREME_ESC), 8)
    return [("respira", diva), ("objeto", 800, 520, 360, "treme"), ("respira", sombra(290) + reu(290, 780, 1.35, "triste", (.7, .3), ((-120, -40), (150, -70)), True, extra=bloco) + "".join(moeda(430 + k % 3 * 50, 752 - k // 3 * 30) for k in range(5)))]

def maxima():   # quarenta casamentos por sábado
    pilha = [(170, 690, MENTA, CREME, -30), (330, 730, ROSA, OURO, 50), (890, 720, AZUL, CREME, -60), (1050, 690, OURO, CARMIM, 25), (250, 600, ROXO, MENTA, 12), (980, 590, MENTA_ESC, OURO, -14), (470, 740, OURO, ROXO, 80), (740, 745, CREME, ROSA, -80), (110, 560, AZUL_ESC, OURO, 20), (1110, 540, ROSA, CREME, -20)]
    cara = rosto(0, -44, 15, 19, 0, .3)
    gaveta = caixa(30, 660, 1140, 130, 16, MADEIRA) + caixa(52, 682, 1096, 86, 10, MADEIRA_CLARA, 6) + caixa(520, 706, 160, 38, 14, OURO)
    return [("danca", "".join(meia(x, y - 90, 1.15, a, b, g, cara) for x, y, a, b, g in pilha[4:6] + pilha[8:])), ("treme", reu(600, 700, 1.4, "cansado", (0, -.3), ((-170, -150), (170, -150)), True, extra=gravata(0, -86, .8, ROSA) + flores(-176, -200, .9, -12) + flores(180, -200, .9, 12))), ("pula", "".join(meia(x, y - 120, 1.15, a, b, g, cara) for x, y, a, b, g in pilha[:4] + pilha[6:8])), ("respira", gaveta)]

def vitoria_recurso():   # nasceram três, cada um de um par
    cara = rosto(0, -44, 15, 19, 0, .2)
    return [("objeto", 470, 480, 470, "danca"), ("pula", meia(780, 690, .85, MENTA, ROSA, 0, cara) + meia(900, 700, .72, OURO, AZUL, 0, cara) + meia(1005, 715, .58, ROXO, CREME, 0, cara)), ("danca", sombra(170) + reu(170, 780, 1.2, "riso", maos=((-110, -190), (140, -150)), extra=gravata(0, -84, .7, ROSA))), ("flutua", "".join(coracao(x, y, e) for x, y, e in ((780, 500, 1.2), (900, 540, 1), (1000, 590, .8), (300, 130, 1.4), (640, 120, 1.3))))]

def derrota_recurso():   # agora faz par com o destino: dentro de uma meia só
    meiao = forma("M400 330 H800 V600 L1010 690 Q1090 740 1010 775 H520 Q400 770 400 650 Z", MENTA_ESC) + caixa(376, 280, 448, 80, 24, OURO) + linha("M404 440 H796 M404 530 H796 M520 700 H980", 16, CREME)
    return [("treme", reu(600, 470, 1.4, "triste", (0, -.5), (None, None), True)), ("respira", meiao), ("testemunha", 1040, 420, 280, "danca"), ("flutua", balao(230, 260, 220, 150, coracao(0, 0, 1.8, CINZA) + linha("M0 -20 L-14 4 L10 14 L-4 40", 7), (430, 360)))]

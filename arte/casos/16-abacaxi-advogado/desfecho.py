"""Desfechos do caso 16: o abacaxi."""
from reu import *

def vitoria():   # nem ele acreditava na própria petição
    return [("objeto", 970, 330, 380, "danca"), ("pula", sombra(560) + reu(560, 780, 1.4, "riso", maos=((-150, -260), (150, -260)))), ("testemunha", 560, 230, 380, "pula"), ("flutua", confete(((120, 150), (250, 90), (210, 330), (800, 90), (110, 520), (900, 610), (1080, 640))))]

def minima():   # primeira aula: o que é um advogado
    mesa = caixa(700, 620, 420, 34, 10, MADEIRA_CLARA) + caixa(730, 654, 30, 128, 0, MADEIRA_ESC) + caixa(1060, 654, 30, 128, 0, MADEIRA_ESC) + caixa(740, 586, 120, 34, 6, CARMIM) + caixa(750, 556, 110, 30, 6, MENTA_ESC) + caixa(738, 526, 116, 30, 6, AZUL_ESC)
    return [("testemunha", 940, 430, 390, "respira"), ("respira", mesa + sombra(330) + reu(330, 780, 1.4, "triste", (.8, 0), ((-120, -40), (180, -130)), True) + "".join(moeda(600 + k % 2 * 44, 752 - k * 24, .9) for k in range(6)))]

def maxima():   # última instância, última fatia
    grade = "".join(linha(f"M{x} 300 V780", 24) + linha(f"M{x} 300 V780", 10, CINZA_CLARO) for x in range(150, 520, 74)) + caixa(110, 270, 440, 40, 12, CINZA) + caixa(110, 756, 440, 34, 12, CINZA)
    papelada = "".join(girar(caixa(1000, 760 - k * 24, 150, 22, 3, (CREME, CREME_ESC)[k % 2], 6), (k * 7) % 9 - 4, 1075, 770 - k * 24) for k in range(15))
    return [("respira", reu(330, 770, 1.35, "susto", (.7, -.2), ((-100, -90), (100, -90)), True)), ("respira", grade + papelada + teia(530, 316, .8, -1)), ("testemunha", 780, 560, 460, "danca"), ("treme", balao(790, 170, 300, 150, linha("M-90 -26 Q-60 -56 -30 -26 T30 -26 T90 -26 M-90 24 Q-60 -6 -30 24 T30 24 T70 24", 9, CARMIM), (800, 300)))]

def vitoria_recurso():   # sócios, com escritório na praia
    coco = por(circ(0, 0, 40, MADEIRA) + elip(0, -26, 28, 11, CREME, 6) + linha("M8 -26 L26 -74", 8, ROSA), 160, -190)
    return [("respira", elip(600, 790, 580, 58, "#F4D08A") + palmeira(170, 790, 1.35)), ("danca", reu(480, 780, 1.35, "riso", maos=((-120, -60), (146, -140)), extra=oculos_de_sol() + coco)), ("testemunha", 850, 560, 440, "danca"), ("flutua", sol(1050, 140, 60) + confete(((560, 110), (700, 170), (400, 170))))]

def derrota_recurso():   # contrataram reforço: a feira inteira
    fruta = lambda x, y, cor, topo="": por(circ(0, 0, 76, cor) + rosto(0, -14, 19, 25, 0, 0, None, 0, "serio") + topo + gravata(0, 58, .6), x, y)
    folha_ = forma("M0 -74 Q40 -120 70 -90 Q40 -66 0 -74 Z", MENTA_ESC, 7)
    return [("respira", fruta(190, 640, CARMIM, folha_) + fruta(1010, 640, OURO_ESC, folha_)), ("testemunha", 330, 300, 320, "danca"), ("testemunha", 870, 300, 320, "danca"), ("treme", sombra(600) + reu(600, 780, 1.4, "susto", (0, -.5), ((-120, -200), (120, -200)), True)), ("pula", "".join(papelzinho(x, y, 1, g) for x, y, g in ((350, 720, -20), (440, 748, 30), (770, 742, -34), (850, 716, 14), (600, 180, 6))))]

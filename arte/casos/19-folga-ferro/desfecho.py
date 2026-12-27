"""Desfechos do caso 19: a folga do ferro."""
from reu import *
def ferro(x, y, e=1, cara=""): return por(forma("M-150 40 Q-140 -90 20 -92 H120 Q150 -92 154 -50 V40 Z", AZUL) + caixa(-164, 36, 328, 30, 10, CINZA_CLARO) + linha("M-60 -86 Q-50 -156 20 -156 H110 Q140 -156 136 -92", 32) + linha("M-60 -86 Q-50 -156 20 -156 H110 Q140 -156 136 -92", 15, ROSA) + cara, x, y, e)

def vitoria():   # folga coletiva
    praia = elip(600, 790, 580, 60, "#F4D08A") + guarda_sol(620, 780, 1.75, AZUL, CREME)
    suco = por(forma("M-26 -44 H26 L18 40 H-18 Z", OURO, 7) + linha("M6 -44 L20 -84", 7, ROSA), 156, -196)
    return [("respira", praia), ("danca", reu(350, 780, 1.35, "riso", maos=((-130, -60), (146, -140)), extra=oculos_de_sol() + suco)), ("objeto", 880, 600, 400, "danca"), ("flutua", sol(1090, 120, 56) + confete(((90, 160), (220, 90), (60, 380))))]

def minima():   # café na cama, sem encostar no fio
    bandeja = caixa(420, 560, 210, 24, 10, CINZA_CLARO) + caixa(450, 500, 60, 60, 10, CREME) + linha("M510 514 q26 4 22 22 q-4 14 -22 10", 8) + linha("M466 484 q-10 -14 2 -28 M490 484 q-10 -14 2 -28", 6, CREME) + elip(580, 548, 34, 16, MADEIRA_CLARA, 7)
    return [("pulsa", sol(180, 150, 72, rosto(180, 142, 16, 22))), ("respira", sombra(330) + reu(330, 780, 1.4, "serio", (.8, -.1), ((-100, -40), (110, -140)), True) + bandeja), ("objeto", 880, 590, 440, "respira")]

def maxima():   # trinta dias em pé, na prateleira, desligado
    prateleira = caixa(210, 640, 780, 40, 10, MADEIRA) + linha("M290 680 L330 760 M910 680 L870 760", 22) + linha("M290 680 L330 760 M910 680 L870 760", 9, MADEIRA_CLARA) + caixa(960, 330, 130, 160, 18, CREME) + circ(1005, 410, 12, TINTA, 0) + circ(1045, 410, 12, TINTA, 0)
    fio = linha("M690 610 Q800 700 830 560 Q850 480 880 470", 20) + linha("M690 610 Q800 700 830 560 Q850 480 880 470", 8, ROSA) + girar(caixa(864, 432, 56, 44, 8, ROSA) + linha("M880 432 V404 M904 432 V404", 9), 30, 892, 454)
    return [("respira", prateleira), ("respira", reu(600, 644, 1.45, "cansado", (.9, .2), ((-120, -30), (120, -30)), True, extra=linha("M-60 -226 Q-56 -290 0 -290 Q56 -290 60 -226", 34) + linha("M-60 -226 Q-56 -290 0 -290 Q56 -290 60 -226", 17, ROSA)) + fio), ("flutua", documento(210, 280, 200, 170, ferro(0, 16, .5, oculos(0, -20, 26, 34)) + sol(66, -52, 14), -8) + linha("M210 190 V160", 9))]

def vitoria_recurso():   # rede dupla, com jurisprudência
    rede = forma("M230 430 Q600 800 960 430 Q600 640 230 430 Z", ROSA) + linha("M230 430 L200 390 M960 430 L1000 390", 14)
    return [("respira", palmeira(170, 790, 1.3) + palmeira(1030, 790, 1.3, -1)), ("danca", reu(480, 610, 1.1, "riso", maos=(None, None), extra=oculos_de_sol(), g=-10)), ("objeto", 710, 450, 290, "danca"), ("danca", rede), ("flutua", sol(600, 130, 64, rosto(600, 122, 15, 21)))]

def derrota_recurso():   # a roupa da cidade inteira, desamassada a mão
    cores = (ROSA, AZUL, CREME, MENTA, OURO, ROXO)
    pilha = lambda x, n: "".join(girar(caixa(x - 110 + k * 5 % 14, 740 - k * 46, 220, 48, 20, cores[(k + x) % 6]), (k * 5) % 7 - 3, x, 760 - k * 46) for k in range(n))
    return [("respira", pilha(880, 12) + pilha(1080, 9) + pilha(690, 7)), ("treme", sombra(320) + reu(320, 780, 1.4, "cansado", (.8, -.4), ((-110, -60), (150, -110)), True) + gota(190, 440, 1) + gota(450, 420, .8)), ("testemunha", 150, 330, 250, "pula")]

"""Desfechos do caso 20: a camisa."""
from reu import *
botao = lambda x, y, r=22, cor=OURO: circ(x, y, r, cor, 7) + "".join(circ(x + a * r * .3, y + b * r * .3, r * .13, TINTA, 0) for a in (-1, 1) for b in (-1, 1))
regador = lambda x, y, e=1, g=0: por(caixa(-60, -50, 120, 110, 14, CINZA_CLARO) + linha("M60 20 L130 -40", 26) + linha("M60 20 L130 -40", 11, CINZA_CLARO) + girar(caixa(112, -62, 50, 26, 6, CINZA), 48, 136, -48) + linha("M-60 -20 Q-110 -20 -104 24 Q-98 50 -60 40", 14), x, y, e, g)

def vitoria():   # vestido com a própria colheita
    pe = lambda x, cor: linha(f"M{x} 780 V640", 13, MENTA_ESC) + forma(f"M{x} 700 q-40 -30 -54 4 q26 20 54 -4 Z", MENTA, 6) + forma(f"M{x - 60} 570 L{x - 26} 540 H{x + 26} L{x + 60} 570 L{x + 40} 600 L{x + 32} 594 V650 H{x - 32} V594 L{x - 40} 600 Z", cor) + botao(x, 575, 7) + botao(x, 610, 7)
    roupa = forma("M-92 -92 H92 V0 H-92 Z", BRANCO) + forma("M-40 -96 L0 -60 L40 -96 L52 -72 L10 -46 H-10 L-52 -72 Z", BRANCO, 7) + "".join(botao(0, y, 8) for y in (-36, -12))
    return [("pendula", pe(150, ROSA) + pe(1050, AZUL) + pe(920, OURO)), ("testemunha", 780, 590, 380, "pendula"), ("pula", sombra(420) + reu(420, 780, 1.45, "riso", maos=((-150, -210), (150, -210)), extra=roupa)), ("flutua", "".join(botao(x, y, 24, cor) for x, y, cor in ((130, 160, ROSA), (260, 90, OURO), (560, 80, MENTA), (720, 160, AZUL), (900, 90, OURO), (1090, 190, ROSA))))]

def minima():   # manga direita: dois metros e dez
    camisa = caixa(560, 330, 210, 250, 18, BRANCO) + forma("M610 330 L665 380 L720 330 L740 352 L680 400 H650 L590 352 Z", BRANCO, 7) + "".join(botao(665, y, 11) for y in (430, 480, 530)) + forma("M765 340 Q960 330 1110 470 Q1160 540 1090 560 Q960 450 765 420 Z", BRANCO) + forma("M1070 540 L1120 500 L1160 540 L1100 580 Z", MENTA)
    fita = linha("M780 470 Q940 480 1070 610", 32) + linha("M780 470 Q940 480 1070 610", 19, OURO) + "".join(linha(f"M{x} {y} l-6 14", 5) for x, y in ((820, 466), (870, 476), (920, 494), (970, 522), (1015, 556)))
    balcao = caixa(540, 640, 600, 40, 10, MADEIRA_CLARA) + caixa(570, 680, 540, 102, 6, MADEIRA) + carimbo(860, 612, 0)
    return [("respira", camisa + fita), ("respira", balcao + documento(690, 616, 120, 60, linha("M-40 -8 H40 M-40 12 H16", 6, CREME_ESC))), ("respira", sombra(310) + reu(310, 780, 1.4, "triste", (.8, -.2), ((-110, -40), (190, -200)), True))]

def maxima():   # na primavera, talvez, as calças
    vaso = forma("M700 640 H960 L930 780 H730 Z", OURO_ESC) + caixa(680, 610, 300, 44, 10, OURO_ESC) + linha("M830 610 V480", 14, MENTA_ESC) + forma("M830 560 q-60 -44 -80 6 q40 30 80 -6 Z", MENTA, 7) + forma("M830 530 q60 -44 80 6 q-40 30 -80 -6 Z", MENTA, 7)
    terno = forma("M770 360 L808 330 H852 L890 360 L912 440 L886 446 L876 410 V490 H784 V410 L774 446 L748 440 Z", ROXO) + forma("M812 332 L830 380 L848 332 Z", BRANCO, 6) + forma("M826 350 H834 L838 376 L830 386 L822 376 Z", CARMIM, 4)
    agua = "".join(gota(x, y, .7) for x, y in ((620, 470), (660, 510), (690, 460), (720, 520)))
    return [("respira", vaso), ("pendula", terno), ("flutua", agua), ("respira", sombra(340) + reu(340, 780, 1.4, "cansado", (.8, -.1), ((-110, -40), (130, -190)), True, extra=linha("M-60 -110 Q0 -84 60 -110 Q66 -50 0 -30 Q-66 -50 -60 -110 Z", 0)) + regador(530, 440, 1, 14)), ("testemunha", 1090, 640, 260, "pendula")]

def vitoria_recurso():   # semana de moda da horta
    passarela = forma("M420 780 L520 600 H700 L800 780 Z", CREME) + linha("M610 620 V760", 8, CREME_ESC)
    luz = f'<path d="M560 0 H660 L860 780 H360 Z" fill="{OURO}" fill-opacity="0.28"/>'
    casaco = forma("M-92 -110 H-34 L0 -40 L34 -110 H92 V0 H-92 Z", ROXO) + forma("M-34 -110 L0 -40 L34 -110 Z", BRANCO, 7) + circ(60, -60, 12, ROSA, 5)
    flash = lambda x, y: brilho(x, y, 40, BRANCO, 6)
    return [("respira", luz + passarela), ("danca", reu(610, 760, 1.4, "riso", maos=((-120, -50), (130, -210)), extra=casaco + coroa(-232, .9))), ("objeto", 230, 560, 360, "respira"), ("testemunha", 990, 590, 360, "pendula"), ("pulsa", flash(130, 200) + flash(330, 140) + flash(880, 150) + flash(1070, 260))]

def derrota_recurso():   # plantou a nota; nasceram as outras vias
    arvore_ = linha("M800 780 Q780 560 800 330 M800 560 Q900 500 960 420 M795 500 Q690 440 650 370", 44) + linha("M800 780 Q780 560 800 330 M800 560 Q900 500 960 420 M795 500 Q690 440 650 370", 26, MADEIRA)
    vias = "".join(papelzinho(x, y, 1.15, g) for x, y, g in ((640, 320, -14), (740, 240, 8), (850, 220, -6), (960, 330, 12), (1030, 430, -10), (580, 430, 10), (870, 370, 4), (720, 390, -6)))
    return [("respira", arvore_), ("pendula", vias), ("respira", sombra(300) + reu(300, 780, 1.4, "cansado", (.8, -.5), ((-120, -40), (170, -150)), True)), ("pula", "".join(papelzinho(x, 742, .9, g) for x, g in ((480, 60), (600, -70), (950, 50), (1060, -30)))), ("testemunha", 120, 330, 260, "pendula")]

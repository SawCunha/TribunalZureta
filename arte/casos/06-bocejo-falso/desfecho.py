"""Desfechos do caso 6: o bocejo."""
from reu import *

def vitoria():   # enfim, um sono com firma reconhecida
    cama = caixa(250, 610, 760, 130, 24, MADEIRA) + caixa(220, 470, 50, 312, 14, MADEIRA_ESC) + caixa(990, 560, 44, 222, 14, MADEIRA_ESC) + caixa(270, 560, 730, 90, 30, CREME)
    manta = forma("M520 560 Q760 470 990 570 V690 H500 Q490 610 520 560 Z", ROXO) + "".join(lua(x, y, 20) for x, y in ((620, 610), (760, 570), (890, 630)))
    return [("flutua", lua(960, 170, 90) + "".join(brilho(x, y, 26, OURO) for x, y in ((760, 110), (620, 200), (1110, 330), (180, 160))) + "".join(circ(x, y, r, CREME, 7) for x, y, r in ((470, 400, 14), (510, 330, 22), (570, 240, 32)))),
            ("respira", cama + reu(400, 640, 1.05, "riso", maos=(None, None), g=-12) + manta), ("testemunha", 1080, 650, 250, "respira")]

def minima():   # um bocejo por via, sem rubrica não vale
    return [("testemunha", 880, 570, 430, "respira"), ("pulsa", sombra(360) + reu(360, 780, 1.45, "bocejo", maos=((-130, -40), (96, -176)), preso=True)), ("respira", documento(650, 700, 120, 150, linha("M-34 -40 H34 M-34 -12 H34 M-34 16 H10", 7, CREME_ESC) + carimbo(24, 44, 26), 10))]

def maxima():   # dezembro ainda está longe, e já tem teia
    arvore = linha("M980 780 V700", 40, MADEIRA_ESC) + "".join(forma(f"M{980 - w} {y} L980 {y - 170} L{980 + w} {y} Z", MENTA_ESC) for w, y in ((190, 720), (150, 610), (110, 500))) + "".join(circ(x, y, 15, cor, 6) for x, y, cor in ((900, 690, ROSA), (1010, 670, OURO), (930, 580, AZUL), (1030, 560, ROSA), (960, 470, OURO))) + brilho(980, 330, 42, OURO)
    escora = linha("M0 -152 V-88", 17) + linha("M0 -152 V-88", 7, MADEIRA_CLARA)
    return [("respira", arvore), ("respira", sombra(420) + reu(420, 780, 1.75, "bocejo", maos=((-120, -30), (120, -30)), preso=True, extra=escora + por(teia(0, 0, .5), -34, -150))), ("flutua", "".join(brilho(x, y, 18, BRANCO, 5) for x, y in ((130, 140), (240, 300), (620, 90), (740, 240), (820, 110), (1130, 200), (90, 480))) + relogio_(150, 640, 74, 100, 200))]

def vitoria_recurso():   # Troféu Mandíbula de Ouro
    trofeu = por(caixa(-60, 60, 120, 34, 8, MADEIRA_ESC) + linha("M0 20 V60", 26) + linha("M0 20 V60", 12, OURO) + circ(0, -40, 74, OURO) + linha("M-44 -62 Q-30 -48 -16 -62 M16 -62 Q30 -48 44 -62", 8) + elip(0, -18, 24, 30, CARMIM_ESC, 7), 0, 0)
    return [("respira", caixa(260, 700, 680, 90, 14, CARMIM) + caixa(300, 700, 600, 22, 0, OURO, 6)), ("danca", reu(560, 704, 1.35, "riso", maos=((-140, -170), (170, -200))) + por(trofeu, 800, 370, 1.15)), ("testemunha", 1050, 620, 270, "respira"), ("flutua", confete(((130, 170), (260, 90), (420, 150), (620, 80), (980, 120), (1090, 260), (110, 430))))]

def derrota_recurso():   # acordado, por determinação judicial
    return [("treme", despertador(210, 250, 1.25, -12) + despertador(970, 240, 1.25, 12) + despertador(600, 130, 1)), ("treme", sombra(600) + reu(600, 780, 1.6, "susto", (0, 0), ((-120, -210), (120, -210)), True)), ("testemunha", 190, 620, 300, "respira"), ("pula", despertador(1000, 660, 1.1, 6))]

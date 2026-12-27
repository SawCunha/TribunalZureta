"""Desenhos do caso 7. O texto está em docs/casos/07-sofa-velocidade/."""
from traco import *
from pecas import *
import moveis

CORES = "#4F8C8A", "#F2A65A"   # parede e destaque
MOVIMENTOS = ("treme", "pula", "atravessa")   # testemunha, objeto e trajeto da pecinha
ABERTURA = ("testemunha", (390, 195, 2.6), (1635, 280, 2.3), "objeto")   # por onde a câmera passa: (x, y, zoom) no tribunal, ou uma peça
ABERTURA_DO_RECURSO = ((681, 250, 2.8), "objeto", "juiz")


def testemunha():              # de centro: um pé de papelão, três orçamentos, nenhum porta-copos e as meias da visita em cima
    return (caixa(74, 262, 30, 108, 8, MADEIRA) + caixa(296, 262, 30, 108, 8, MADEIRA) + caixa(60, 364, 58, 22, 3, "#D9A25F", 7)
        + caixa(34, 212, 332, 76, 22, MADEIRA_CLARA) + olhos(200, 250, 25, 34, -.8, -.4, MADEIRA, .25)
        + linha("M52 236 q12 8 24 0 M56 268 H112 M286 268 H336", 6, MADEIRA)
        + caixa(62, 138, 60, 70, 10, CREME) + linha("M62 154 Q36 162 62 186", 9) + linha("M80 122 Q70 108 82 94 M104 122 Q94 108 106 94", 6, CREME)
        + "".join(forma(f"M{x} 208 V136 Q{x + 2} 108 {x + 20} 108 Q{x + 40} 108 {x + 40} 136 V208 Z", ROXO, 7) + forma(f"M{x + 3} 130 Q{x + 6} 111 {x + 20} 111 Q{x + 36} 111 {x + 37} 130 Z", OURO, 0) + linha(f"M{x + 2} 180 H{x + 38}", 6, OURO) for x in (136, 178))
        + papel(222, 118, 62, 88, 3, CREME, -10) + papel(262, 114, 62, 88, 3, MENTA, 3) + papel(300, 120, 62, 88, 3, OURO, 14))


def objeto():              # a setenta por hora
    return (linha("M8 150 H64 M0 206 H44 M10 262 H52 M0 318 H60", 10, CREME) + girar(caixa(96, 124, 262, 150, 34, ROSA) + linha("M184 134 V230 M270 134 V230", 7) + caixa(112, 218, 232, 72, 20, "#F2708C") + linha("M189 222 V286 M267 222 V286", 7) + por(linha("M-16 -20 Q0 -50 16 -20", 7) + forma("M-26 -22 H26 L32 24 H-32 Z", MENTA, 7) + circ(0, -8, 6, OURO, 5), 306, 196)
        + caixa(72, 186, 62, 122, 26, ROSA) + caixa(322, 186, 62, 122, 26, ROSA) + circ(120, 330, 27, TINTA) + circ(120, 330, 11, CINZA_CLARO, 0) + circ(336, 330, 27, TINTA) + circ(336, 330, 11, CINZA_CLARO, 0)
        + circ(354, 224, 14, OURO, 7) + girar(caixa(204, 150, 48, 104, 12, CINZA_ESC, 8) + circ(228, 172, 9, ROSA, 0) + "".join(circ(x, y, 6, CREME, 0) for x in (217, 239) for y in (198, 216, 234)), 18, 228, 200), -7, 230, 250)
        + circ(52, 368, 20, CREME, 7) + circ(92, 380, 12, CREME, 6) + circ(18, 382, 11, CREME, 6))


def cenario(t):             # dez da noite: o radar da estante, atrás da samambaia, e o pedágio da cozinha
    noite = mistura(t.a, TINTA, .62)
    janela = r(1172, 124, 236, 230, t.c2, 10) + r(1188, 140, 204, 198, noite, 4) + c(1336, 200, 34, t.d) + c(1322, 190, 28, noite) + varios(c(x, y, 4, t.b2) for x, y in ((1214, 170), (1250, 236), (1224, 300), (1350, 290), (1290, 270))) + r(1284, 140, 12, 198, t.c2) + r(1188, 234, 204, 12, t.c2)
    livros = lambda x, y, n: varios(r(x + k * 24, y - 70 + k * 7 % 20, 20, 70 - k * 7 % 20, (t.d, t.b2, t.dm)[(k + n) % 3], 3) for k in range(n))
    estante_ = r(186, 110, 388, 660, t.c, 10) + r(200, 124, 360, 640, t.c2, 6) + livros(212, 236, 3) + livros(486, 236, 3) + estante(186, 236, 388, t.c) + livros(214, 372, 4) + estante(186, 372, 388, t.c)
    radar = r(372, 158, 78, 60, CINZA_CLARO, 10) + c(411, 188, 23, noite) + c(411, 188, 13, t.d) + c(405, 182, 5, CREME) + varios(l(d, CREME, 8) for d in ("M464 168 L486 150", "M468 190 H494", "M360 160 L342 144"))
    samambaia = varios(l(f"M372 200 Q{372 + d} {150 - abs(d) // 5} {372 + d * 1.6:.0f} {196 + abs(d) // 3}", "#3FA07A", 11) for d in (-66, -44, -22, 16, 36)) + f("M340 196 H404 L394 236 H350 Z", t.d)
    placa = r(675, 300, 14, 400, t.c2) + c(682, 250, 68, ROSA) + c(682, 250, 52, CREME) + grupo(f("M-34 26 Q-36 12 -16 14 H20 Q30 12 28 -8 Q38 -8 38 6 Q38 26 20 26 Z", t.c2) + c(-4, -4, 23, t.d) + l("M-4 -4 a8 8 0 1 1 8 8 M28 -8 L24 -22 M34 -8 L40 -20", t.c2, 5), 680, 252)
    # a cozinha fica depois da cancela, e a cancela custa um biscoito
    biscoito = c(1668, 190, 34, t.d) + varios(c(x, y, 5, MADEIRA_ESC) for x, y in ((1656, 178), (1678, 182), (1664, 202), (1684, 202)))
    cozinha = r(1450, 110, 330, 660, t.c2, 8) + r(1466, 126, 300, 640, mistura(t.d, CREME, .45)) + r(1490, 300, 150, 90, t.b2, 6) + r(1482, 290, 166, 14, t.c2, 4) + l("M1510 290 V262 H1560 V290", t.c2, 9) + l("M1562 160 V236", t.c, 5) + f("M1526 250 Q1530 214 1562 214 Q1594 214 1598 250 Z", t.dm) + r(1624, 144, 88, 92, CREME, 10) + biscoito
    cancela = grupo(r(0, -13, 330, 26, CREME, 8) + varios(f(f"M{x} -13 h26 l-16 26 h-26 Z", ROSA) for x in range(40, 320, 62)) + c(0, 0, 22, t.c2), 1452, 366, 1, -13) + r(1430, 340, 44, 420, t.c2, 8)
    return fundo(t.a) + varios(c(x + (y // 80 % 2) * 60, y, 11, t.b) for y in range(40, 700, 80) for x in range(570, 1480, 120)) + janela + estante_ + radar + samambaia + placa + cozinha + r(0, 660, 1430, 100, t.c) + r(0, 650, 1430, 14, t.c2) + cancela + r(0, 750, W, 330, t.c2)


def vida(t):                  # almofada em excesso de velocidade
    return l("M4 40 H20 M0 58 H18", t.b2, 6) + f("M30 26 Q58 34 86 26 Q80 50 86 76 Q58 68 30 76 Q36 50 30 26 Z", t.d) + c(58, 51, 6, t.c2)


almofada = lambda cor, botao=OURO: forma("M-58 -50 Q0 -36 58 -50 Q46 0 58 50 Q0 38 -58 50 Q-46 0 -58 -50 Z", cor, 8) + linha("M-22 -14 L-6 -4 M22 -14 L6 -4 M-20 16 L-6 6 M20 16 L6 6", 5) + circ(0, 0, 10, botao, 5)

def bancada():                # o limite da sala é o do caracol; em cima, as três almofadas da carteira
    caracol = forma("M-58 42 Q-60 20 -30 22 H30 Q46 18 42 -14 Q60 -14 60 8 Q60 42 30 42 Z", MENTA, 8) + linha("M44 -14 L36 -36 M56 -12 L64 -32", 7) + circ(-6, -6, 38, OURO_ESC, 8) + espiral(-6, -6, 26, 2, 7)
    pilha = "".join(girar(forma(f"M88 {y} Q160 {y - 9} 232 {y} Q242 {y + 12} 232 {y + 22} Q160 {y + 30} 88 {y + 22} Q78 {y + 12} 88 {y} Z", cor, 7), g, 160, y) for y, cor, g in ((46, ROSA, 0), (31, OURO, 2), (16, MENTA, -2)))
    return moveis.bancada(caracol, (almofada(ROSA), almofada(ROSA)), pilha, fundo=CREME, aro=ROSA)

def palanque():               # guichê do pedágio da cozinha: um biscoito
    listra = "".join(forma(f"M{x} 98 h28 l-16 34 h-28 Z", ROSA, 0) for x in range(104, 366, 54))
    biscoito = circ(220, 202, 44, "#D9A25F", 8) + "".join(circ(x, y, 7, MADEIRA_ESC, 0) for x, y in ((204, 184), (232, 180), (242, 206), (216, 210), (200, 222), (228, 230)))
    return moveis.palanque(caixa(68, 94, 304, 42, 10, CREME, 7) + listra + caixa(68, 94, 304, 42, 10, "none", 7) + biscoito + linha("M104 184 V222 M104 222 L90 206 M104 222 L118 206 M336 184 V222 M336 222 L322 206 M336 222 L350 206", 8, OURO), moveis.tons_de(AZUL_ESC))

def mesa_provas():            # via expressa do corredor
    return moveis.mesa_provas("".join(caixa(x, 100, 40, 11, 4, OURO, 0) for x in range(52, 400, 62)) + linha("M38 80 H422 M38 134 H422", 5, CREME), (CINZA_ESC, CINZA, "", CREME), "reta", None)

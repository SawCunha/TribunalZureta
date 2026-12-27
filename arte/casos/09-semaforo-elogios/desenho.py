"""Desenhos do caso 9. O texto está em docs/casos/09-semaforo-elogios/."""
from traco import *
from pecas import *
import moveis

CORES = "#6D7FB0", "#F26B6B"   # parede e destaque
MOVIMENTOS = ("respira", "pulsa", "sobe")   # testemunha, objeto e trajeto da pecinha
ABERTURA = ((1485, 310, 2.4), "objeto", (345, 270, 2.4), "testemunha")   # por onde a câmera passa: (x, y, zoom) no tribunal, ou uma peça
ABERTURA_DO_RECURSO = ((561, 310, 3), "objeto", "juiz")
PALPEBRA_DO_OBJETO = ROSA


def testemunha():             # de pedestres, de pé pela primeira vez: tinta gasta, marca de pneu e planilha
    listras = "".join(caixa(x, 122, 38, 232, 4, CREME, 0) for x in (54, 118, 182, 246, 310))
    pneu = "".join(linha(f"M-24 {k * 24} L0 {k * 24 - 12} L24 {k * 24}", 9, "#2E2A36") for k in range(12))
    return (forma("M34 88 H366 Q380 88 380 102 V374 Q380 388 366 388 H34 Q20 388 20 374 V102 Q20 88 34 88 Z", CINZA_ESC) + listras + por(pneu, 344, 112, 1, 28) + caixa(20, 66, 360, 34, 10, CINZA_CLARO) + linha("M110 70 V96 M200 70 V96 M290 70 V96", 6)
        + "".join(forma(d, CINZA_ESC, 0) for d in ("M54 300 l16 -8 l8 16 l-24 10 Z", "M118 130 l22 4 l-8 18 l-14 -4 Z", "M204 330 l16 -10 v34 h-20 Z", "M262 128 l22 -6 v22 l-14 6 Z", "M54 160 l12 6 l-6 14 h-6 Z")) + olho(150, 204, 38, .8, -.6, CINZA_ESC, .42) + olho(238, 204, 38, .8, -.6, CINZA_ESC, .42) + linha("M112 158 L172 168 M276 158 L216 168", 10) + girar(caixa(30, 286, 92, 74, 6, CREME, 7) + linha("M34 304 H118 M34 322 H118 M34 340 H118 M58 290 V356 M90 290 V356", 4, CREME_ESC) + caixa(60, 306, 28, 14, 0, MENTA, 0) + caixa(92, 324, 24, 14, 0, ROSA, 0), -7, 76, 322) + caixa(156, 262, 76, 32, 14, CINZA_ESC, 0) + linha("M172 284 Q194 268 216 284", 9, CREME))


def objeto():          # corado e condecorado; a luz amarela, de gravata, é a assessora
    return (caixa(186, 326, 28, 70, 4, CINZA_ESC) + "".join(forma(f"M{200 + s * 74} {y} L{200 + s * 122} {y + 8} L{200 + s * 74} {y + 44} Z", CINZA_ESC, 8) for s in (-1, 1) for y in (44, 142, 240)) + caixa(118, 14, 164, 318, 40, "#3A3450")
        + circ(200, 72, 41, ROSA) + circ(200, 172, 41, "#8A6420") + circ(200, 272, 41, "#1F6B58") + por(forma("M-9 0 H9 L6 10 H-6 Z M-6 10 H6 L12 36 L0 46 L-12 36 Z", AZUL_ESC, 5), 200, 158) + olhos(200, 68, 16, 18, .2, -.6) + linha("M190 96 Q200 104 210 96", 6)
        + elip(152, 96, 12, 8, "#FF9DB0", 0) + elip(248, 96, 12, 8, "#FF9DB0", 0) + forma("M246 218 L268 218 L300 290 L276 300 Z", AZUL, 7) + forma("M318 218 L296 218 L264 290 L288 300 Z", CARMIM, 7) + circ(282, 318, 34, OURO) + brilho(282, 318, 20, CREME, 5)
        + coracao(78, 52, .9) + coracao(334, 70, .7) + coracao(54, 116, .55, OURO))


def cenario(t):          # verde para quem elogia; do outro lado, o gelo derrete e a criança faz aniversário
    sinal = lambda x, n: r(x - 7, 300, 14, 460, t.c2) + r(x - 44, 124, 88, 212, t.c2, 22) + varios(c(x, 164 + k * 66, 26, (t.c if k != n else '#5FE0BC' if n == 2 else t.d)) for k in range(3))
    roda = lambda x, y: c(x, y, 24, t.c2) + c(x, y, 10, t.b2)
    gelo = lambda x, y, g: grupo(r(-15, -15, 30, 30, VIDRO, 5) + l("M-7 -7 H3", CREME, 4), x, y, 1, g)
    caminhao = r(190, 196, 214, 130, t.b2, 10) + f("M404 236 H458 L488 280 V326 H404 Z", t.dm) + f("M418 250 H450 L468 280 H418 Z", CREME) + gelo(246, 238, -8) + gelo(296, 254, 12) + gelo(346, 236, 6) + gelo(272, 286, 20) + gelo(330, 292, -14) \
        + varios(l(f"M{x} 326 V{y}", VIDRO, 8) + e(x, y + 6, 7, 9, VIDRO) for x, y in ((214, 346), (290, 356), (342, 342))) + roda(244, 336) + roda(442, 336) + e(300, 364, 130, 9, VIDRO)
    crianca = gente(560, 330, .72, "#E9B58E", t.d, l("M-16 -42 h6 M10 -42 h6 M-10 -20 q10 -9 20 0", t.c2, 5) + f("M-22 -62 L0 -116 L22 -62 Z", OURO) + c(0, -116, 8, CREME)) + l("M600 340 Q620 290 604 244", t.c2, 4) + e(602, 206, 31, 38, OURO_ESC) + r(536, 366, 20, 6, t.c2)
    carro = grupo(f("M0 80 V42 Q0 28 16 26 L46 24 L76 -14 Q82 -22 92 -22 H178 Q188 -22 194 -14 L224 24 L252 30 Q268 34 268 50 V80 Z", t.d) + f("M66 22 L92 -8 H126 V22 Z", CREME) + r(138, -10, 56, 34, t.c2, 4) + c(166, 4, 17, "#B97F56") + l("M160 2 h2 M170 2 h2 M160 10 q6 6 12 0", t.c2, 4) + l("M176 24 Q200 30 210 14", "#B97F56", 10) + c(62, 80, 28, t.c2) + c(62, 80, 11, t.b2) + c(208, 80, 28, t.c2) + c(208, 80, 11, t.b2), 1330, 270, 1.05)
    fala = f("M1520 126 H1700 Q1724 126 1724 150 V206 Q1724 230 1700 230 H1572 L1526 262 L1538 230 H1520 Q1496 230 1496 206 V150 Q1496 126 1520 126 Z", CREME) + grupo(f("M0 24 Q-34 0 -24 -18 Q-10 -30 0 -10 Q10 -30 24 -18 Q34 0 0 24 Z", t.d), 1552, 178, 1.2) + l("M1600 164 H1692 M1600 190 H1664", t.b, 11)
    return fundo(t.b) + varios(predio(x, y, w, t.a, t.b, n) for x, y, w, n in ((130, 130, 200, 3), (460, 160, 220, 3), (1240, 190, 220, 3), (1600, 270, 260, 3))) + varios(predio(x, y, w, t.c, t.a, n, t.dm) for x, y, w, n in ((330, 220, 150, 2), (1130, 280, 130, 2), (1440, 250, 180, 2))) \
        + r(0, 360, W, 720, t.c2) + r(0, 348, W, 18, t.b2) + varios(r(x, 540, 90, 12, t.b2, 4) for x in range(40, W, 180)) + caminhao + crianca + sinal(700, 0) + sinal(1212, 2) + carro + fala


vida = coracao_


def bancada():                # elogio dos dois lados, e no meio quem corou
    corado = caixa(-34, -76, 68, 152, 22, "#3A3450", 8) + circ(0, -46, 21, ROSA, 6) + olhos(0, -48, 7, 9, .2, -.6) + linha("M-6 -34 Q0 -29 6 -34", 4) + circ(0, 2, 21, "#8A6420", 6) + circ(0, 50, 21, "#1F6B58", 6) + por(coracao(0, 0, .6), -54, -36) + por(coracao(0, 0, .45), 54, -50)
    placa = linha("M0 20 V80", 20) + linha("M0 20 V80", 8, CINZA_CLARO) + forma("M0 -74 L54 -20 L0 34 L-54 -20 Z", OURO, 9) + por(coracao(0, 0, .95), 0, -20)
    planilha = girar(caixa(92, 14, 92, 60, 5, CREME, 7) + linha("M96 30 H180 M96 46 H180 M120 18 V70 M150 18 V70", 4, CREME_ESC) + caixa(122, 32, 26, 13, 0, MENTA, 0) + caixa(152, 48, 26, 13, 0, ROSA, 0), -4, 138, 60) + forma("M198 6 H212 L222 38 H206 Z", AZUL, 5) + forma("M232 6 H218 L208 38 H224 Z", CARMIM, 5) + circ(215, 48, 18, OURO, 6)
    return moveis.bancada(corado, (placa, placa), planilha, moveis.tons_de("#7C84A8"), AZUL_ESC)

def palanque():               # bueiro, o único confidente da testemunha
    grade = circ(220, 170, 84, CINZA, 9) + circ(220, 170, 66, TINTA, 6) + olhos(220, 160, 17, 24, -.2, -.7) + "".join(linha(f"M{x} {170 - a} V{170 + a}", 9, CINZA) for x, a in ((168, 38), (220, 64), (272, 38))) + "".join(circ(round(220 + 75 * math.cos(k * math.pi / 3 + .5)), round(170 + 75 * math.sin(k * math.pi / 3 + .5)), 5, TINTA, 0) for k in range(6))
    return moveis.palanque(grade + linha("M76 92 V258 M364 92 V258", 11, OURO), (CINZA_ESC, CINZA_CLARO, TINTA, CREME))

def mesa_provas():            # a fila da outra rua: quarenta minutos de luz de freio
    carro = lambda x, cor: caixa(x, 100, 76, 28, 8, cor, 6) + forma(f"M{x + 12} 100 L{x + 22} 80 H{x + 54} L{x + 64} 100 Z", CREME, 6) + circ(x + 18, 130, 9, TINTA, 0) + circ(x + 58, 130, 9, TINTA, 0) + circ(x + 72, 110, 6, ROSA, 4)
    return moveis.mesa_provas("".join(carro(x, cor) for x, cor in ((46, MENTA), (142, OURO), (238, AZUL), (334, ROXO))), (CINZA_ESC, OURO, "", CREME), "reta", None, CINZA_ESC)

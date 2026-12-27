"""Desenhos do caso 14. O texto está em docs/casos/14-guarda-chuva/."""
from traco import *
from pecas import *
import moveis

CORES = "#6C8A94", "#D7A24A"   # parede e destaque
MOVIMENTOS = ("treme", "flutua", "cai")   # testemunha, objeto e trajeto da pecinha
ABERTURA = ("objeto", (1311, 250, 2.5), (390, 240, 2.2), "testemunha")   # por onde a câmera passa: (x, y, zoom) no tribunal, ou uma peça
ABERTURA_DO_RECURSO = ((1605, 330, 2.5), "testemunha", "juiz")
PALPEBRA_DA_TESTEMUNHA = AZUL


def testemunha():      # veio de copo, com procuração borrada
    return (elip(196, 366, 108, 20, "#BFE4F2") + forma("M194 78 Q286 196 276 262 Q266 340 194 340 Q122 340 112 262 Q104 196 194 78 Z", AZUL) + linha("M146 226 Q152 196 170 168", 10, BRANCO)
        + olho(166, 250, 30, .2, -.7) + olho(230, 250, 30, .2, -.7) + linha("M138 208 L172 200 M258 208 L224 200", 8) + linha("M178 304 Q198 288 220 304", 8)
        + forma("M76 176 H316 L294 366 Q196 398 98 366 Z", "none") + linha("M296 200 L282 330", 9, BRANCO) + elip(196, 176, 120, 18, "none", 7)
        + girar(caixa(286, 208, 86, 110, 7, CREME) + linha("M302 234 H354 M302 254 H340", 6, AZUL_ESC) + forma("M306 276 Q322 262 340 276 Q352 292 334 300 Q312 302 306 276 Z", AZUL, 0) + gota(336, 334, .55), 9, 330, 260))


def objeto():      # aberto sem carimbo... ou quase
    return (linha("M200 60 V330 Q200 372 236 372 Q268 372 268 338", 24) + linha("M200 60 V330 Q200 372 236 372 Q268 372 268 338", 9, MADEIRA_CLARA) + linha("M200 24 V48", 14)
        + forma("M30 208 Q42 44 200 40 Q358 44 370 208 Q342 176 314 208 Q286 176 257 208 Q228 176 200 208 Q172 176 143 208 Q114 176 86 208 Q58 176 30 208 Z", ROXO) + forma("M143 208 Q142 92 200 40 Q258 92 257 208 Q228 176 200 208 Q172 176 143 208 Z", ROSA, 7) + linha("M86 208 Q92 96 200 42 M314 208 Q308 96 200 42", 6)
        + "".join(gota(x, y, .8) for x, y in ((44, 268), (108, 300), (70, 350), (340, 262), (312, 318), (362, 356))) + gota(40, 40, .7) + gota(356, 44, .7) + carimbo(200, 272, 30))


def cenario(t):       # três da tarde: a fila viu tudo, e o guichê da chuva só abre em dia de sol
    vidro = mistura(t.b2, AZUL, .25)
    gotas = lambda pts: varios(l(f"M{a} {b} l-12 36", AZUL_ESC, 8) for a, b in pts)
    porta = r(190, 118, 400, 660, t.c2, 10) + r(206, 134, 368, 640, vidro, 4) + e(330, 176, 104, 30, t.c) + e(420, 160, 78, 38, t.c) + gotas(((250, 214), (310, 226), (370, 210), (430, 224), (490, 212), (545, 190), (232, 284), (290, 296), (350, 280), (412, 298), (470, 284), (530, 270))) + r(384, 134, 12, 640, t.c2)
    # é de plástico, com etiqueta e tudo, mas o pedido estava correto
    bromelia = varios(f(f"M682 330 Q{682 + d} 262 {682 + d * 1.7:.0f} {236 + abs(d)} Q{682 + d * 1.2:.0f} 296 682 330 Z", "#4FA36B" if k % 2 else "#3C8656") for k, d in enumerate((-46, 46, -26, 26))) + f("M682 316 Q652 250 682 196 Q712 250 682 316 Z", ROSA) + f("M640 324 H724 L712 392 H652 Z", t.d) + r(628, 392, 108, 380, t.c) + r(618, 384, 128, 18, t.c2, 5) + l("M704 330 L728 350", t.c2, 4) + grupo(r(-16, -11, 32, 24, CREME, 3) + l("M-8 -2 H8 M-8 5 H4", t.c, 3), 734, 360, 1, 14)
    sol = c(1310, 162, 21, OURO) + varios(l(f"M{1310 + 30 * math.cos(k * math.pi / 4):.0f} {162 + 30 * math.sin(k * math.pi / 4):.0f} L{1310 + 40 * math.cos(k * math.pi / 4):.0f} {162 + 40 * math.sin(k * math.pi / 4):.0f}", OURO, 7) for k in range(8))
    guiche = r(1180, 112, 260, 660, t.c2, 10) + sol + r(1200, 214, 220, 166, t.b, 4) + varios(r(1200, y, 220, 8, t.c) for y in range(230, 380, 22)) + r(1296, 350, 28, 18, t.c2, 4) + r(1168, 380, 284, 24, t.d, 6)
    pele = ("#E9B58E", "#8A5A3C", "#F0C9A4")
    fila = varios(gente(x, y, .98, pele[k], (t.d, t.b2, t.dm)[k], c(-16, -42, 8, CREME) + c(4, -42, 8, CREME) + c(-19, -42, 4, TINTA) + c(1, -42, 4, TINTA) + l("M-12 -23 H2", TINTA, 4) + grupo(r(-15, -20, 30, 40, CREME, 3) + l("M-8 -9 H8 M-8 1 H4", t.c, 4), 22, 28, 1, 8)) for k, (x, y) in enumerate(((1512, 326), (1612, 312), (1710, 328))))
    goteira = l("M1566 120 V136", AZUL, 7) + gota(1566, 158, .55, AZUL, 0) + gota(1566, 200, .55, AZUL, 0)
    return fundo(t.a) + r(0, 560, W, 200, t.b) + r(0, 550, W, 12, t.c) + porta + bromelia + guiche + relogio(1690, 178, 50, 3, 0, t.c2, CREME, t.c2) + goteira + fila + r(0, 750, W, 330, t.c2)


def vida(t):
    return f("M48 12 Q78 52 70 66 Q62 84 48 84 Q34 84 26 66 Q18 52 48 12 Z", t.b2)


def bancada():                # tudo em três vias, inclusive a sombrinha
    guarda = forma("M-64 12 Q-58 -58 0 -60 Q58 -58 64 12 Q43 -8 21 12 Q0 -8 -21 12 Q-43 -8 -64 12 Z", ROSA, 8) + linha("M0 10 V52 Q0 68 16 68 Q30 68 30 54", 15) + linha("M0 10 V52 Q0 68 16 68 Q30 68 30 54", 6, MADEIRA_CLARA) + linha("M0 -74 V-62", 9)
    vias = "".join(girar(caixa(-44 + k * 9, -66 + k * 9, 84, 108, 6, cor, 7), 0, 0, 0) for k, cor in enumerate((AZUL, "#F2B8C6", CREME))) + linha("M-10 -26 H40 M-10 -8 H28", 6, CREME_ESC) + gota(16, 32, .8)
    carimbo_ = lambda e_: por(circ(0, -44, 21, MADEIRA_CLARA, 8 / e_) + forma("M-12 -28 H12 L18 14 H-18 Z", MADEIRA_CLARA, 8 / e_) + caixa(-46, 12, 92, 26, 6, MADEIRA, 8 / e_) + caixa(-40, 38, 80, 13, 3, ROSA, 6 / e_), 0, 0, e_)
    mesa = caixa(148, 48, 84, 20, 4, ROSA, 6) + por(carimbo_(.5), 118, 42) + "".join(gota(x, 38, .5) for x in (176, 204))
    return moveis.bancada(guarda, (vias, carimbo_(1.15)), mesa, moveis.tons_de("#7F8F96"), AZUL_ESC)

def palanque():               # arquivo de pedidos de chuva, já transbordando
    gaveta = lambda x, y: caixa(x, y, 146, 52, 6, CINZA_CLARO, 7) + caixa(x + 14, y + 10, 44, 30, 3, CREME, 5) + linha(f"M{x + 82} {y + 28} H{x + 124}", 10) + por(gota(0, 0, .42), x + 36, y + 25)
    return moveis.palanque("".join(gaveta(x, y) for x in (70, 224) for y in (82, 142, 202)) + forma("M240 142 L254 118 L302 126 L298 146 Z", CREME, 6) + forma("M262 200 L276 178 L330 184 L322 206 Z", "#F2B8C6", 6) + gota(90, 252, .7) + gota(348, 246, .7), (CINZA, CINZA_CLARO, CINZA_ESC, BRANCO))

def mesa_provas():            # sessão molhada
    return moveis.mesa_provas(forma("M60 74 H400 Q392 100 372 92 Q360 118 340 98 Q318 92 306 122 Q292 128 288 104 Q262 88 246 100 Q236 134 220 108 Q196 88 176 98 Q166 126 150 104 Q128 90 112 100 Q98 116 90 98 Q66 98 60 74 Z", AZUL, 0) + linha("M92 82 H150 M250 82 H290", 5, BRANCO) + "".join(gota(x, y, .5) for x, y in ((90, 124), (182, 136), (262, 130), (342, 130), (392, 118))), (AZUL_ESC, CINZA_CLARO, "", BRANCO), "ondas", None, CINZA_ESC)

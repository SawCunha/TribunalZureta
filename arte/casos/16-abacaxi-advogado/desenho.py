"""Desenhos do caso 16. O texto está em docs/casos/16-abacaxi-advogado/."""
from traco import *
from pecas import *
import moveis

CORES = "#9C6A6A", "#EDB84C"   # parede e destaque
MOVIMENTOS = ("respira", "danca", "cai")   # testemunha, objeto e trajeto da pecinha
ABERTURA = ((450, 190, 2.4), "testemunha", (1530, 240, 2.2), "objeto")   # por onde a câmera passa: (x, y, zoom) no tribunal, ou uma peça
ABERTURA_DO_RECURSO = ((1236, 260, 2.8), "testemunha", "juiz")
PALPEBRA_DA_TESTEMUNHA = OURO
PALPEBRA_DO_OBJETO = "#C99355"


def testemunha():           # doutor em Direto, com a petição em três vias
    casca = "".join(linha(f"M{x} 128 L{x - 62} 262", 6, OURO_ESC) + linha(f"M{400 - x} 128 L{462 - x} 262", 6, OURO_ESC) for x in (178, 218, 258))
    folhas = "".join(girar(forma("M182 124 Q172 64 200 14 Q228 64 218 124 Z", cor, 8), g, 200, 128) for g, cor in ((-52, MENTA_ESC), (52, MENTA_ESC), (-26, "#3FBF97"), (26, "#3FBF97"), (0, MENTA)))
    return (folhas + forma("M104 390 Q78 114 200 112 Q322 114 296 390 Z", OURO) + casca + forma("M86 390 Q92 276 134 266 L200 326 L266 266 Q308 276 314 390 Z", VINHO_CLARO) + forma("M150 268 L200 322 L250 268 L228 262 H172 Z", CREME, 7) + gravata(200, 296, .82, ROSA)
        + olhos(200, 196, 34, 41, .1, .2) + f'<circle cx="159" cy="196" r="40" fill="none" stroke="{CARMIM}" stroke-width="8"/><circle cx="241" cy="196" r="40" fill="none" stroke="{CARMIM}" stroke-width="8"/>' + linha("M124 142 L172 152 M276 142 L228 152", 9)
        + linha("M180 250 Q204 262 226 244", 8) + caixa(6, 236, 84, 112, 6, AZUL) + caixa(14, 250, 84, 112, 6, "#F2B8C6") + papel(22, 264, 84, 112, 4) + circ(78, 352, 11, OURO, 0) + circ(62, 360, 5, OURO, 0) + caixa(292, 306, 92, 70, 10, MADEIRA) + linha("M320 304 V290 H356 V304", 9) + caixa(328, 328, 20, 16, 4, OURO, 6))


def objeto():           # carimbo de batata
    batata = "#C99355"
    return (girar(caixa(34, 52, 322, 236, 12, OURO) + caixa(58, 76, 274, 188, 6, CREME, 7) + por(forma("M-20 26 Q-24 -8 0 -8 Q24 -8 20 26 Q0 34 -20 26 Z", OURO, 6) + "".join(girar(forma("M-6 -6 L0 -30 L6 -6 Z", MENTA_ESC, 5), g, 0, 0) for g in (-32, 32, 0)), 195, 126)
        + linha("M108 184 H282 M92 208 H298 M132 232 H222", 8, CREME_ESC), -4) + forma("M246 276 L228 372 L262 350 L284 382 L296 280 Z", CARMIM, 8) + forma("M212 268 Q206 208 262 204 Q292 180 330 210 Q372 230 356 278 Q344 322 292 314 Q226 324 212 268 Z", batata)
        + circ(246, 244, 6, "#8A5A2C", 0) + circ(334, 288, 6, "#8A5A2C", 0) + circ(300, 218, 5, "#8A5A2C", 0) + olhos(284, 252, 17, 20, -.4, 0) + sorriso(284, 282, 15, 12, 7))


def cenario(t):            # este mesmo fórum: o estagiário leu um diploma, e o júri ainda chora pela cebola
    coluna = lambda x: r(x, 130, 70, 630, t.b2) + varios(r(x + 12 + k * 18, 160, 8, 560, t.b) for k in range(3)) + r(x - 14, 108, 98, 36, t.b, 8)
    diploma = lambda x, y, g: f'<g transform="rotate({g} {x} {y})">' + quadro(x, y, 144, 108, t.d, CREME, l(f"M{x + 40} {y + 38} H{x + 106} M{x + 34} {y + 58} H{x + 88}", t.b2, 7) + c(x + 108, y + 76, 11, t.d)) + '</g>'
    # a banana largou no primeiro semestre
    fruteira = r(196, 352, 250, 20, t.c2, 6) + f("M236 300 H400 Q386 352 318 352 Q250 352 236 300 Z", t.c2) + c(282, 286, 26, "#C9563F") + c(326, 280, 28, "#7FA95A") + l("M346 290 Q392 280 394 236", "#F0D060", 22) + r(392, 224, 8, 14, t.c2, 3)
    estagiario = gente(676, 380, 1.15, "#B97F56", CREME, f("M-31 -44 Q-34 -78 0 -78 Q34 -76 31 -44 Q14 -58 -31 -44 Z", TINTA) + c(-12, -38, 8, CREME) + c(12, -38, 8, CREME) + c(-12, -36, 4, TINTA) + c(12, -36, 4, TINTA) + e(0, -20, 7, 8, CARMIM_ESC) + f("M-6 -8 H6 L10 34 L0 44 L-10 34 Z", t.d)) + quadro(610, 392, 132, 80, t.d, CREME, l("M640 418 H708 M648 436 H694", t.b2, 7))
    lagrima = lambda x, y: f(f"M{x} {y} q9 14 0 20 q-9 -6 0 -20 Z", AZUL)
    jurado = lambda x, y, pele, roupa: gente(x, y, .86, pele, roupa, l("M-20 -44 q6 6 13 0 M7 -44 q6 6 13 0 M-9 -20 q9 -9 18 0", TINTA, 4) + lagrima(-14, -38) + lagrima(14, -38))
    peles = ("#E9B58E", "#8A5A3C", "#F0C9A4", "#B97F56")
    juri = r(1330, 116, 430, 260, t.c, 8) + varios(jurado(1392 + k * 104 + n * 30, 200 + n * 92, peles[(k + n) % 4], (t.b2, t.d, VINHO_CLARO)[(k + 2 * n) % 3]) for n in range(2) for k in range(4 - n)) + r(1320, 344, 450, 420, t.c2, 8) + r(1320, 332, 450, 22, t.d, 6)
    cebola = f("M1246 214 Q1238 180 1222 164 M1246 214", t.a) + l("M1240 200 Q1236 172 1218 156 M1240 200 Q1242 170 1258 150", "#7FA95A", 9) + f("M1240 196 Q1254 232 1296 250 Q1322 290 1290 322 Q1240 344 1190 322 Q1158 290 1184 250 Q1226 232 1240 196 Z", "#C98BA8") + l("M1212 252 Q1194 288 1212 320 M1268 252 Q1286 288 1268 320", "#A9668A", 6) + c(1226, 278, 11, CREME) + c(1256, 278, 11, CREME) + c(1228, 279, 5, TINTA) + c(1254, 279, 5, TINTA) + l("M1230 304 Q1241 312 1252 304", TINTA, 5) + r(1172, 326, 138, 22, t.d, 6) + r(1184, 346, 114, 400, t.c2)
    return fundo(t.a) + varios(r(x, 100, 5, 660, t.c) for x in range(80, W, 160)) + coluna(178) + coluna(560) + diploma(268, 140, -4) + diploma(424, 150, 5) + diploma(612, 150, -2) + fruteira + estagiario + juri + cebola + r(0, 750, W, 330, t.c2)


def vida(t): return folha(t) + e(64, 62, 13, 10, t.d) + c(78, 76, 5, t.d)   # petição com pingo de suco


def bancada():                # a justiça é cega; o advogado, espinhoso
    folhas = "".join(girar(forma("M-9 -30 Q-13 -58 0 -78 Q13 -58 9 -30 Z", cor, 6), g, 0, -28) for g, cor in ((-50, MENTA_ESC), (50, MENTA_ESC), (-24, "#3FBF97"), (24, "#3FBF97"), (0, MENTA)))
    prato = lambda x, y: linha(f"M{x} {y - 30} L{x - 15} {y} M{x} {y - 30} L{x + 15} {y}", 4, OURO) + forma(f"M{x - 20} {y} H{x + 20} Q{x} {y + 24} {x - 20} {y} Z", OURO, 5)
    fruta = folhas + elip(0, 18, 32, 48, OURO, 8) + linha("M-22 -8 L22 38 M-28 14 L12 56 M22 -8 L-22 38 M28 14 L-12 56", 5, OURO_ESC) + linha("M-56 -4 H56", 12) + linha("M-56 -4 H56", 5, CREME) + prato(-56, 28) + prato(56, 28)
    coluna = caixa(-40, -74, 80, 20, 5, CREME, 8) + caixa(-28, -54, 56, 108, 2, CREME, 8) + linha("M-11 -42 V42 M11 -42 V42", 6, CREME_ESC) + caixa(-44, 54, 88, 20, 5, CREME, 8)
    batata = forma("M-54 10 Q-62 -44 -12 -50 Q14 -70 44 -42 Q70 -10 52 30 Q30 62 -8 50 Q-46 56 -54 10 Z", "#C99355", 9) + elip(2, 0, 36, 32, "#F2DDA8", 6) + brilho(2, 0, 24, CARMIM, 0) + "".join(circ(x, y, 4, "#8A5A2C", 0) for x, y in ((-42, -8), (40, -32), (34, 38)))
    autos = "".join(girar(caixa(90, 54 - k * 14, 112, 14, 3, cor, 6), g, 146, 60) for k, (cor, g) in enumerate(((CARMIM, 0), (CREME, 1), (MENTA_ESC, -2)))) + forma("M182 26 Q188 10 206 14 Q214 40 238 58 Q218 60 206 44 Q202 60 188 66 Q190 44 182 26 Z", "#F7D774", 6)
    return moveis.bancada(fruta, (coluna, batata), autos)

def palanque():               # caixote de feira, a origem do doutor
    ripa = lambda y: caixa(64, y, 312, 46, 5, MADEIRA_CLARA, 7) + "".join(circ(x, y + 23, 5, TINTA, 0) for x in (80, 360))
    selo = elip(220, 172, 62, 50, CREME, 7) + por("".join(girar(forma("M-7 -10 Q-9 -28 0 -38 Q9 -28 7 -10 Z", MENTA_ESC, 5), g, 0, -8) for g in (-36, 36, 0)) + elip(0, 14, 19, 24, OURO, 6) + linha("M-10 4 L12 26 M10 4 L-12 26", 4, OURO_ESC), 220, 168)
    return moveis.palanque(ripa(84) + ripa(149) + ripa(214) + selo, (MADEIRA_ESC, MADEIRA_CLARA, MADEIRA_ESC, "#E09A5C"), False)

def mesa_provas():            # três vias, todas com a assinatura do doutor: uma mancha de suco
    via = lambda x, g: girar(caixa(x - 42, 76, 84, 62, 4, CREME, 6) + linha(f"M{x - 28} 92 H{x + 26} M{x - 28} 106 H{x + 8}", 5, CREME_ESC) + circ(x + 22, 122, 9, OURO, 0) + circ(x + 8, 126, 4, OURO, 0), g, x, 106)
    return moveis.mesa_provas(via(110, -4) + via(230, 2) + via(350, -2), (VINHO_CLARO, ROXO, "", ROSA), "reta", None)

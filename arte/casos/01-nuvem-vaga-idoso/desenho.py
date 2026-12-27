"""Desenhos do caso 1. O texto está em docs/casos/01-nuvem-vaga-idoso/."""
from traco import *
from pecas import *
import moveis

CORES = "#5B7DA6", "#F0B04A"   # parede e destaque
MOVIMENTOS = ("respira", "flutua", "atravessa")   # testemunha, objeto e trajeto da pecinha
ABERTURA = ((690, 300, 2.4), "objeto", (1500, 300, 2.1), "testemunha")   # por onde a câmera passa: (x, y, zoom) no tribunal, ou uma peça
ABERTURA_DO_RECURSO = ((660, 200, 2.6), "objeto", "juiz")
idoso = lambda cor, t=11: c(6, -46, 13, cor) + l("M4 -26 Q-20 -14 -14 14 L-24 48 M-14 14 L2 28 V48 M-8 -12 L20 4", cor, t) + l("M22 2 V48", cor, t * .7)


def testemunha():              # jura, de mão erguida, que não saiu do posto; o café entrega
    return (forma("M168 54 Q200 26 232 54 L312 344 H88 Z", OURO_ESC) + forma("M147 130 H253 L268 186 H132 Z", CREME, 7) + forma("M112 258 H288 L303 312 H97 Z", CREME, 7)
        + caixa(50, 340, 300, 44, 14, OURO_ESC) + olhos(200, 212, 30, 36, .9, .1, OURO_ESC, .36) + linha("M178 266 H222", 9)
        + girar(caixa(188, 82, 48, 20, 8, CREME_ESC, 6) + linha("M202 86 V98 M222 86 V98", 4), 14, 212, 92) + linha("M126 322 L140 302 L134 294", 5)   # vinte anos de rua
        + linha("M118 250 Q70 262 74 214", 12) + caixa(46, 158, 56, 60, 8, CREME) + caixa(40, 146, 68, 18, 6, MADEIRA, 7) + linha("M64 130 Q54 116 66 102 M86 130 Q76 116 88 102", 6, CREME)
        + linha("M284 244 Q336 246 336 186", 12) + forma("M314 186 V146 Q314 138 322 138 V126 Q330 118 338 126 V122 Q346 116 354 126 V188 Q334 202 314 186 Z", CREME, 7) + linha("M328 140 V160 M342 138 V160", 5))


def objeto():             # estacionada no parquímetro, por um barbante; só chove na multa
    return (caixa(312, 232, 18, 150, 5, CINZA_ESC) + caixa(284, 378, 74, 14, 5, CINZA_ESC, 7) + forma("M282 244 V186 Q282 156 321 156 Q360 156 360 186 V244 Z", CINZA) + caixa(298, 178, 46, 24, 5, ROSA, 6) + circ(321, 224, 7, OURO, 5)
        + linha("M196 236 Q210 330 268 318 Q300 308 322 292", 6, CREME_ESC) + circ(322, 292, 9, CREME_ESC, 6)
        + forma("M72 246 Q22 238 30 188 Q38 148 82 152 Q88 88 152 90 Q206 88 220 138 Q278 132 280 188 Q280 240 226 246 Z", CINZA_CLARO) + linha("M112 134 Q124 116 148 116", 9, BRANCO)
        + olho(124, 186, 27, .7, .2, CINZA, .3) + olho(188, 186, 27, .7, .2, CINZA, .3) + linha("M146 226 H172", 8)
        + forma("M64 324 L176 312 Q190 340 184 378 Q168 390 150 380 Q128 372 108 386 Q88 394 72 382 Z", CREME) + linha("M84 344 L156 336 M88 362 L132 356", 6, AZUL_ESC) + forma("M136 352 Q156 342 166 356 Q168 370 148 368 Q132 366 136 352 Z", AZUL, 0) + gota(92, 288, .8) + gota(136, 280, .7) + gota(172, 290, .6))


def cenario(t):              # meio-dia no centro: a vaga, o guincho e quem ainda procura lugar
    carro = lambda cor, dentro="": f("M0 80 V42 Q0 28 16 26 L46 24 L76 -14 Q82 -22 92 -22 H178 Q188 -22 194 -14 L224 24 L252 30 Q268 34 268 50 V80 Z", cor) + f("M66 22 L92 -8 H126 V22 Z M140 22 V-8 H174 L202 22 Z", CREME) + dentro + c(62, 80, 28, t.c2) + c(62, 80, 11, t.b2) + c(208, 80, 28, t.c2) + c(208, 80, 11, t.b2)
    ceu = mistura(t.a, CREME, .5)
    s = fundo(ceu) + c(665, 170, 84, mistura(ceu, CREME, .5)) + c(665, 170, 54, t.d) + varios(predio(x, y, w, t.b2, ceu, n) for x, y, w, n in ((150, 210, 200, 3), (1130, 250, 190, 3), (1600, 170, 220, 3))) \
        + varios(predio(x, y, w, t.b, ceu, n) for x, y, w, n in ((0, 330, 240, 3), (330, 150, 200, 3), (740, 180, 440, 6), (1290, 310, 200, 3))) + r(0, 452, W, 628, t.c) + r(0, 452, W, 16, t.b2) + varios(r(x, 560, 110, 12, t.b2, 5) for x in range(60, W, 210))
    vaga = r(686, 330, 14, 140, t.c2) + r(628, 236, 130, 130, t.c2, 18) + r(637, 245, 112, 112, CREME, 12) + grupo(idoso(t.a), 693, 301, .95)
    # o gancho atravessou a nuvem e levou o carro de trás, que tem a credencial no vidro
    guincho = l("M1790 640 L1500 142", t.c2, 34) + l("M1790 640 L1500 142", t.d, 18) + c(1500, 142, 22, t.c2) + l("M1500 150 V214", t.c2, 7) + l("M1500 208 Q1528 222 1506 240 Q1484 246 1484 228", t.c2, 10) + l("M1500 240 L1428 282 M1500 240 L1572 256", t.c2, 6)
    idosa_busca = grupo(carro(t.dm, c(108, 6, 15, "#E9B58E") + f("M92 2 Q92 -14 108 -14 Q124 -14 124 2 Q108 -6 92 2 Z", BRANCO)), 592, 398, .64)
    return s + vaga + idosa_busca + guincho + grupo(carro(t.d, r(150, 0, 20, 16, "#5FE0BC", 3)), 1370, 292, 1, -10) + l("M1346 236 l-26 -14 M1350 268 h-30 M1650 210 l24 -18", CREME, 8)


def vida(t):                  # nuvem de passagem, com o barbante solto
    return l("M48 60 Q36 74 50 80 Q62 86 52 92", t.b2, 4) + e(48, 52, 40, 15, CREME) + c(36, 40, 18, CREME) + c(58, 34, 22, CREME)


def bancada():                # de um lado o gancho, do outro a multa que a nuvem molhou
    gancho = linha("M0 -80 V-34", 9) + linha("M0 -34 Q44 -22 34 22 Q22 56 -12 48 Q-36 40 -34 14", 24) + linha("M0 -34 Q44 -22 34 22 Q22 56 -12 48 Q-36 40 -34 14", 9, OURO) + circ(0, -36, 14, OURO, 7)
    multa = girar(papel(-42, -70, 84, 104, 3), -6, 0, 0) + gota(-34, 54, .9) + gota(4, 66, .9) + gota(40, 50, .9)
    return moveis.bancada(idoso(TINTA, 24) + idoso(CREME, 12), (gancho, multa), "", fundo=AZUL_ESC)

def palanque():               # o cavalete que o cone sonha ser
    tabua = lambda y: caixa(66, y, 308, 62, 10, CREME) + "".join(forma(f"M{x} {y + 5} H{x + 30} L{x + 8} {y + 57} H{x - 22} Z", OURO_ESC, 0) for x in range(100, 370, 62))
    return moveis.palanque(caixa(92, 76, 28, 200, 6, CINZA_ESC, 7) + caixa(320, 76, 28, 200, 6, CINZA_ESC, 7) + tabua(96) + tabua(186), (CINZA, OURO_ESC, CINZA_ESC, OURO))

def mesa_provas():            # a própria vaga, pintada no chão
    return moveis.mesa_provas(linha("M96 74 V132 M364 74 V132", 9, CREME) + por(idoso(CREME, 13), 228, 108, .62) + "".join(circ(x, 104, 13, OURO, 6) + linha(f"M{x} 99 V109", 4) for x in (150, 306)), (AZUL_ESC, CINZA_CLARO, "", CREME), "reta", None, CINZA_ESC)

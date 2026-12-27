"""Desenhos do caso 2. O texto está em docs/casos/02-pombo-aluguel/."""
from traco import *
from pecas import *
import moveis

CORES = "#6FAE7E", "#D98A4A"   # parede e destaque
MOVIMENTOS = ("respira", "treme", "atravessa")   # testemunha, objeto e trajeto da pecinha
ABERTURA = ("objeto", (620, 230, 2.3), (1330, 270, 2.4), "testemunha")   # por onde a câmera passa: (x, y, zoom) no tribunal, ou uma peça
ABERTURA_DO_RECURSO = ((1620, 280, 2.6), "testemunha", "juiz")
milho = forma("M-20 34 Q-32 -14 0 -40 Q32 -14 20 34 Z", OURO, 7) + linha("M-14 -4 H14 M-18 14 H18 M0 -30 V30", 4, OURO_ESC) + forma("M-30 38 Q-30 4 0 38 Q30 4 30 38 Q0 56 -30 38 Z", MENTA_ESC, 6)


def testemunha():             # empresário: gravata, contrato, doze chaves e nenhuma pena
    chave = lambda g: girar(linha("M62 262 V312 M62 300 H74 M62 312 H76", 13) + linha("M62 262 V312 M62 300 H74 M62 312 H76", 5, OURO), g, 62, 252)
    return (pombo_base(olhos(202, 140, 28, 38, 0, .2, CINZA_ESC, .34) + forma("M180 170 Q202 156 224 170 L202 206 Z", OURO, 7) + gravata(202, 244, 1.1)
        + linha("M152 100 L184 112 M252 100 L220 112", 9)) + "".join(chave(g) for g in (40, 14, -14, -42)) + circ(62, 250, 17, OURO, 7) + circ(62, 250, 6, CINZA_ESC, 5)
        + papel(292, 244, 88, 112, 3, CREME, 10) + pata(330, 334, .8, CARMIM) + circ(362, 322, 9, TINTA, 0) + circ(372, 338, 4, TINTA, 0))


def carta():                  # ele não veio, porque cobraria a visita; o recado é escrito pelo jogo, em cada idioma
    return (forma("M64 236 L200 148 L336 236 V396 H64 Z", CREME_ESC) + girar(caixa(44, 14, 312, 262, 10, CREME) + pata(312, 222, 1.2, CARMIM) + circ(80, 220, 8, TINTA, 0) + circ(98, 232, 4, TINTA, 0), -3, 200, 145)
        + forma("M64 236 L200 326 L336 236 V396 H64 Z", CREME) + linha("M64 396 L160 300 M336 396 L240 300", 7, CREME_ESC) + por(milho, 200, 318, .8))


def objeto():          # contrato com a pata do dono e o rabisco de quem não leu; o aluguel é em milho
    grao = lambda x, y: circ(x, y, 11, OURO, 6)
    return (girar(papel(58, 40, 206, 276, 5) + pata(108, 262, 1.6, CARMIM) + linha("M150 276 Q160 250 168 272 Q176 290 186 264 Q194 252 204 274", 6, AZUL_ESC), -7, 160, 180)
        + forma("M222 216 Q180 352 236 372 H330 Q382 352 344 216 Z", CREME_ESC) + forma("M214 200 L236 178 L258 198 L282 176 L306 198 L332 178 L352 204 L342 230 H224 Z", CREME_ESC) + linha("M222 226 H346", 13, CARMIM)
        + por(milho, 282, 300, .95, 8) + grao(190, 368) + grao(160, 380) + grao(372, 372))


def cenario(t):            # sete da manhã: a aula no terceiro banco, o casal despejado e a estátua devedora
    banco = lambda x, y, s, cor=t.d: grupo(r(0, 0, 200, 16, cor, 5) + r(0, 24, 200, 16, cor, 5) + r(-8, 52, 216, 18, t.dm, 5) + r(18, -6, 12, 108, t.c2) + r(170, -6, 12, 108, t.c2), x, y, s)
    boleto = lambda x, y, g: grupo(r(-22, -30, 44, 60, CREME, 4) + l("M-12 -16 H12 M-12 -2 H6", t.c, 5) + l("M0 22 L-7 8 M0 22 V7 M0 22 L7 8", t.d, 4), x, y, 1, g)
    lousa = l("M1210 400 L1236 130 M1450 400 L1424 130", t.c2, 12) + r(1192, 138, 276, 190, t.d, 8) + r(1206, 152, 248, 162, t.c2, 4) \
        + grupo(l("M0 0 H60 M0 14 H60 M10 0 V34 M50 0 V34", CREME, 6), 1226, 180) + grupo(l("M0 0 H60 M0 14 H60 M10 0 V34 M50 0 V34", CREME, 6), 1226, 246) + l("M1310 220 H1336 M1310 238 H1336", CREME, 6) + varios(c(x, y, 9, t.d) for x, y in ((1366, 206), (1394, 206), (1422, 206), (1366, 232), (1394, 232), (1422, 232), (1380, 258), (1408, 258))) + r(1290, 322, 60, 10, CREME, 4)
    noivos = grupo(f("M-34 150 L-20 44 Q0 26 20 44 L36 150 Z", t.d) + c(0, 8, 24, "#C98A62") + f("M-26 8 Q-30 -24 0 -24 Q30 -24 26 8 L32 40 H18 V6 H-18 V40 H-32 Z", t.dm) + l("M-16 60 L-48 74", t.d, 13), 1680, 222) \
        + grupo(f("M-26 96 V42 Q-24 24 0 24 Q24 24 26 44 V74 H56 V110 H34 V96 Z", t.c2) + c(0, -4, 23, "#E9B58E") + f("M-24 -6 Q-22 -30 2 -28 Q24 -26 22 -8 Z", t.c2) + l("M18 46 L56 40", t.c2, 13) + c(68, 32, 10, t.d) + c(68, 32, 5, CREME) + f("M60 20 L68 10 L76 20 L68 28 Z", CREME), 1556, 262)
    coracao = grupo(f("M0 24 Q-34 0 -24 -18 Q-10 -30 0 -10 Q10 -30 24 -18 Q34 0 0 24 Z", t.d) + l("M0 -10 L-6 2 L6 8 L0 22", t.b2, 5), 1624, 176, 1.1)
    return fundo(mistura(t.b2, CREME, .3)) + c(300, 330, 96, mistura(t.d, CREME, .3)) + e(420, 160, 120, 28, CREME) + varios(predio(x, y, 170, t.b2, mistura(t.b2, CREME, .3), 2) for x, y in ((170, 300), (1130, 260), (1330, 300), (1600, 200))) \
        + varios(arvore(x, 470, s, t.b, t.b2, t.c) for x, s in ((230, .9), (790, 1.1), (1140, .8), (1770, 1.1))) + f("M0 440 Q480 370 960 400 Q1440 340 1920 400 V1080 H0 Z", t.a) + f("M0 560 Q960 480 1920 560 V1080 H0 Z", t.c) \
        + r(530, 356, 210, 26, t.c2, 4) + r(548, 376, 174, 130, t.c) + r(530, 500, 210, 20, t.c2, 4) + grupo(benfeitor(t.c2, t.b2), 510, 168, .53) + boleto(590, 424, -8) + boleto(640, 438, 6) + boleto(688, 420, -3) + boleto(572, 344, 14) + lousa + noivos + coracao + banco(1178, 590, 1) + banco(1690, 560, 1) + banco(170, 610, .9)


def vida(t):                  # até a correspondência ele entrega
    return l("M8 40 Q26 14 46 38 Q64 12 88 38", t.c2, 9) + l("M46 40 V56", t.c2, 4) + r(30, 54, 34, 34, CREME, 4) + l("M38 64 H56 M38 74 H50", t.d, 5)


def bancada():                # brasão da imobiliária
    casa = forma("M-52 -4 L0 -52 L52 -4 L40 -4 V46 H-40 V-4 Z", OURO, 8) + por(pata(0, 0, 1.35, CARMIM), 0, 8)
    boletos = "".join(girar(caixa(94 + k * 5, 50 - k * 15, 130, 16, 3, cor, 6), g, 160, 56) for k, (cor, g) in enumerate(((CREME_ESC, 0), (CREME, 2), (CREME_ESC, -2), (CREME, 1)))) + circ(176, 0, 9, OURO, 5)
    return moveis.bancada(casa, (por(milho, 0, 0, 1.5, -10), por(milho, 0, 0, 1.5, 10)), boletos, fundo=MENTA_ESC)

def palanque():               # pombal de três imóveis, um deles com inquilino
    porta = lambda x: forma(f"M{x - 38} 206 V146 Q{x - 38} 104 {x} 104 Q{x + 38} 104 {x + 38} 146 V206 Z", TINTA, 7) + linha(f"M{x - 30} 200 L{x - 12} 188 L{x + 4} 200 L{x + 18} 186 L{x + 30} 200", 6, OURO) + caixa(x - 46, 206, 92, 18, 8, MADEIRA_CLARA, 7)
    return moveis.palanque(porta(120) + porta(220) + porta(320) + olho(110, 160, 11) + olho(134, 160, 11) + "".join(circ(x, 246, 8, OURO, 5) for x in (120, 220, 320)))

def mesa_provas():            # banco de praça, já alugado
    ripa = lambda y: linha(f"M40 {y} H420", 5, MADEIRA_ESC)
    return moveis.mesa_provas(ripa(88) + ripa(116) + "".join(circ(x, y, 5, OURO, 0) for x in (56, 404) for y in (78, 102, 132)) + girar(caixa(190, 74, 80, 64, 6, CREME, 7) + por(forma("M-20 0 L0 -20 L20 0 L14 0 V18 H-14 V0 Z", CARMIM, 5), 230, 108), -4, 230, 100), (MADEIRA, MADEIRA_CLARA, "", "#E09A5C"), "reta", None, MENTA_ESC)

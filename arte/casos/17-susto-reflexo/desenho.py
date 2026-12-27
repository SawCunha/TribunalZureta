"""Desenhos do caso 17. O texto está em docs/casos/17-susto-reflexo/."""
from traco import *
from pecas import *
import moveis

CORES = "#6FB3B8", "#EE8FA0"   # parede e destaque
MOVIMENTOS = ("danca", "treme", "cai")   # testemunha, objeto e trajeto da pecinha
ABERTURA = ((375, 255, 2.3), "objeto", (1299, 234, 2.7), "testemunha")   # por onde a câmera passa: (x, y, zoom) no tribunal, ou uma peça
ABERTURA_DO_RECURSO = ((1560, 250, 2.5), "objeto", "juiz")
PALPEBRA_DO_OBJETO = "#F4F8FA"


def testemunha():           # vaidoso, com cupom pendurado e o anúncio do creme colado na testa
    return (caixa(170, 330, 60, 58, 8, OURO_ESC) + elip(200, 190, 140, 166, OURO) + elip(200, 190, 108, 134, "#BFE4F2") + forma("M118 226 L226 66 L262 78 L136 270 Z", "#E2F4FA", 0)
        + "".join(circ(x, y, 17, OURO_ESC, 7) for x, y in ((200, 24), (68, 128), (332, 128), (68, 252), (332, 252))) + girar(caixa(174, 74, 52, 38, 6, ROSA, 6) + caixa(180, 86, 28, 22, 4, CREME, 5) + caixa(177, 80, 34, 9, 3, MENTA, 4) + brilho(218, 82, 8, OURO, 0), -6, 200, 92) + olho(160, 176, 30, .4, -.2, ROXO, .4) + olho(240, 176, 30, .4, -.2, ROXO, .4)
        + linha("M132 160 L118 148 M268 160 L282 148 M136 134 Q158 118 182 132 M264 134 Q242 118 218 132", 7) + forma("M168 244 Q184 228 200 238 Q216 228 232 244 Q200 278 168 244 Z", ROSA, 7) + linha("M170 244 H230", 5)
        + linha("M322 270 L334 300", 6) + girar(forma("M300 298 H376 V320 A11 11 0 0 0 376 342 V364 H300 V342 A11 11 0 0 0 300 320 Z", MENTA) + linha("M352 312 L324 350", 7) + circ(324, 318, 7, TINTA, 0) + circ(352, 344, 7, TINTA, 0), 8, 338, 330))


def objeto():           # no espelho de mão: perdeu a cor e o contorno
    return (caixa(178, 286, 44, 104, 18, ROXO) + circ(200, 160, 146, ROXO) + circ(200, 160, 116, VIDRO) + forma("M112 236 Q118 88 200 84 Q282 88 288 236 Q246 274 200 276 Q154 274 112 236 Z", "#F4F8FA", 0) + linha("M112 236 Q113 206 116 182 M122 150 Q134 108 164 90 M190 85 Q214 82 232 90 M256 108 Q272 130 278 158 M284 190 L288 232 M268 256 Q244 270 220 275 M190 275 Q160 272 134 252", 6, CINZA) + gota(140, 200, .55) + gota(262, 200, .55)
        + olho(166, 156, 31, 0, 0) + olho(234, 156, 31, 0, 0) + forma("M168 222 Q176 202 186 220 Q194 202 202 220 Q210 202 218 220 Q228 202 234 224 Q200 250 168 222 Z", CARMIM_ESC, 7) + linha("M140 112 L162 104 M260 112 L238 104", 8)
        + linha("M150 98 Q140 76 146 56 M172 88 Q166 66 170 50 M200 84 V46 M228 88 Q234 66 230 50 M250 98 Q260 76 254 56", 8) + linha("M36 40 L58 64 M14 96 L44 104 M364 40 L342 64 M386 96 L356 104", 10, CREME))


def cenario(t):         # seis e quinze da manhã, luz de interrogatório: a gravação está na quarta tomada
    lampada = l("M664 0 V128", t.c2, 7) + f("M664 128 L560 480 H768 Z", mistura(t.b2, CREME, .45)) + f("M616 160 Q620 120 664 120 Q708 120 712 160 Z", t.c2) + c(664, 162, 15, CREME)
    espelho = r(196, 128, 356, 250, t.c2, 20) + r(214, 146, 320, 214, VIDRO, 10) + f("M300 360 L410 146 H470 L360 360 Z", mistura(VIDRO, BRANCO, .5)) + varios(c(x, 128, 17, t.d) + c(x, 128, 9, CREME) for x in range(222, 540, 61))
    # onde devia haver um reflexo sobrou o tracejado
    vazio = varios(l(d, t.c, 7) for d in ("M330 342 Q334 316 350 310", "M342 280 Q328 256 336 232", "M346 212 Q362 194 384 196", "M404 204 Q420 220 420 240", "M416 262 Q410 278 402 286", "M396 308 Q414 316 418 342"))
    anel = f'<circle cx="1300" cy="236" r="84" fill="none" stroke="{t.c2}" stroke-width="30"/><circle cx="1300" cy="236" r="84" fill="none" stroke="{CREME}" stroke-width="18"/>' + l("M1300 336 V640 M1300 520 L1240 640 M1300 520 L1360 640", t.c2, 10) + r(1262, 164, 76, 144, TINTA, 10) + r(1269, 176, 62, 120, VIDRO, 3) + c(1300, 226, 19, BRANCO) + c(1293, 223, 3, TINTA) + c(1307, 223, 3, TINTA) + l("M1293 236 q7 -7 14 0", TINTA, 3) + f("M1291 228 q5 9 0 12 q-5 -3 0 -12 Z M1309 228 q5 9 0 12 q-5 -3 0 -12 Z", AZUL_ESC) + f("M1274 262 Q1276 246 1300 246 Q1324 246 1326 262 V280 H1274 Z", BRANCO) + varios(c(1279 + k * 14, 288, 4, ROSA) for k in range(4)) + c(1322, 184, 5, ROSA)
    # uma fileira de cremes, todos eternos
    pote = lambda x, cor: r(x, 230, 60, 52, cor, 8) + r(x - 4, 214, 68, 20, t.c2, 5) + f(f"M{x + 30} 242 l5 12 l12 3 l-12 4 l-5 12 l-5 -12 l-12 -4 l12 -3 Z", CREME)
    prateleira = r(1420, 282, 260, 16, t.c2, 5) + pote(1436, t.d) + pote(1516, MENTA_ESC) + pote(1596, t.d)
    cort = varios(f(f"M{x} 122 H{x + 40} V700 Q{x + 20} 716 {x} 700 Z", t.dm if k % 2 else t.d) for k, x in enumerate(range(1692, 1790, 40))) + r(1676, 110, 240, 16, t.c2, 8)
    return fundo(t.a) + azulejos(t, 0, 760, 80) + r(0, 470, W, 18, t.c2) + lampada + espelho + vazio + relogio(664, 310, 62, 6, 15, t.c2, CREME, t.c2) + prateleira + cort + anel + r(0, 750, W, 330, t.c2)


def vida(t):                  # um dos onze mil seguidores, indo embora
    return f("M14 12 H82 Q92 12 92 22 V62 Q92 72 82 72 H58 L48 86 L38 72 H14 Q4 72 4 62 V22 Q4 12 14 12 Z", t.d) + c(48, 32, 11, CREME) + f("M28 62 Q28 46 48 46 Q68 46 68 62 Z", CREME)


def bancada():                # "bu", segundo a vítima
    cara = forma("M-46 58 Q-50 -34 0 -38 Q50 -34 46 58 Q30 44 16 58 Q0 44 -16 58 Q-30 44 -46 58 Z", "#F4F8FA", 8) + olhos(0, 0, 15, 18) + elip(0, 32, 9, 12, CARMIM_ESC, 5) + linha("M-26 -42 L-32 -68 M-8 -46 L-10 -74 M10 -46 L12 -74 M28 -42 L34 -68", 7, CREME)
    celular = caixa(-38, -72, 76, 144, 12, TINTA, 8) + caixa(-29, -56, 58, 108, 4, AZUL, 0) + por(coracao(0, 0, 1), 0, -8) + linha("M0 -20 L-8 -8 L8 0 L0 14", 6) + linha("M-18 34 H18 M0 28 V28", 6, CREME) + circ(0, 62, 4, CREME, 0)
    mao = forma("M-32 60 V0 Q-52 -8 -56 -30 Q-46 -42 -34 -26 L-26 -14 V-56 Q-18 -70 -10 -56 V-64 Q0 -78 8 -64 V-58 Q18 -70 26 -54 V-38 Q36 -48 42 -34 V24 Q40 60 20 60 Z", VIDRO, 8)
    pia = girar(caixa(88, 30, 56, 36, 6, MENTA, 7) + caixa(140, 26, 16, 44, 4, CINZA_CLARO, 6), 0, 0, 0) + brilho(116, 48, 12, CREME, 0) + caixa(162, 56, 76, 10, 5, ROSA, 5) + caixa(210, 40, 28, 16, 3, BRANCO, 5) + gota(222, 24, .4)
    return moveis.bancada(cara, (mao, celular), pia, moveis.tons_de("#C76B80"), "#3F8287")

def palanque():               # penteadeira de camarim, com lâmpada para todo ângulo
    bulbos = "".join(circ(x, y, 13, CREME, 6) for x, y in [(x, 94) for x in range(84, 360, 45)] + [(88, 140), (352, 140), (90, 188), (350, 188), (92, 236), (348, 236)])
    gaveta = lambda y: caixa(122, y, 196, 58, 8, ROSA, 7) + por(coracao(0, 0, .55), 220, y + 30, 1).replace(ROSA, OURO)
    return moveis.palanque(bulbos + gaveta(120) + gaveta(190), (CARMIM, OURO, CARMIM_ESC, CREME))

def mesa_provas():            # a pia, com a escova molhada e a marca das duas mãos
    dedos = lambda x, s: por("".join(caixa(-24 + k * 13, -22 - (6 if k in (1, 2) else 0), 9, 26, 5, AZUL, 0) for k in range(4)) + caixa(-25, 0, 50, 26, 11, AZUL, 0) + girar(caixa(24, -4, 9, 24, 5, AZUL, 0), 38, 28, 8), x, 108) if s else ""
    return moveis.mesa_provas(dedos(112, 1) + dedos(348, 1) + forma("M180 74 H280 Q276 120 230 122 Q184 120 180 74 Z", VIDRO, 7) + circ(230, 98, 7, TINTA, 0), ("#F4F8FA", BRANCO, "", VIDRO), "reta", None, CINZA_CLARO)

"""Desenhos do caso 19. O texto está em docs/casos/19-folga-ferro/."""
from traco import *
from pecas import *
import moveis

CORES = "#5F9FC0", "#E8576F"   # parede e destaque
MOVIMENTOS = ("pula", "danca", "sobe")   # testemunha, objeto e trajeto da pecinha
ABERTURA = ("testemunha", (330, 240, 2.4), (1660, 270, 2.6), "objeto")   # por onde a câmera passa: (x, y, zoom) no tribunal, ou uma peça
ABERTURA_DO_RECURSO = ((1335, 300, 2.6), "objeto", "juiz")
PALPEBRA_DA_TESTEMUNHA = AZUL


def testemunha():             # delegada sindical, de boné e megafone; a capa queimada explica a reivindicação
    return (linha("M140 388 L262 292 M262 388 L140 292", 18) + linha("M140 388 L262 292 M262 388 L140 292", 7, CINZA_CLARO) + forma("M116 338 V170 Q122 62 200 48 Q278 62 284 170 V338 Q200 356 116 338 Z", AZUL)
        + "".join(circ(x, y, 7, CREME, 0) for x, y in ((146, 320), (200, 328), (254, 320), (172, 296), (228, 296), (146, 270), (254, 270)))
        + forma("M150 236 Q132 252 132 284 H166 Q168 252 150 236 Z", "#B9793F", 0) + olhos(200, 176, 32, 38, .4, 0) + linha("M126 128 L180 146 M274 128 L220 146", 10) + boca(204, 226, 30, 38)
        + forma("M122 116 Q124 36 200 34 Q276 36 278 116 Q200 90 122 116 Z", ROSA) + forma("M116 122 Q200 88 284 122 L272 142 Q200 112 128 142 Z", CARMIM, 7) + brilho(200, 68, 18, OURO)
        + linha("M284 260 Q314 258 316 226", 12) + forma("M286 196 L372 148 V270 L286 226 Z", OURO) + caixa(270, 194, 20, 34, 6, CARMIM, 7) + linha("M384 178 L396 168 M386 210 H398 M384 242 L396 252", 6, CREME))


def objeto():             # de folga, e fora da tomada
    return (elip(204, 372, 176, 20, "#F2C45A") + forma("M34 340 Q46 214 176 202 H330 Q356 202 358 230 L366 340 Z", AZUL) + forma("M20 340 H372 V362 Q372 372 362 372 H34 Q18 370 20 340 Z", CINZA_CLARO) + linha("M140 206 Q136 132 204 130 H290 Q340 132 338 204", 36) + linha("M140 206 Q136 132 204 130 H290 Q340 132 338 204", 19, ROSA)
        + oculos(196, 262, 34, 42) + sorriso(204, 306, 26, 18, 9) + elip(236, 118, 112, 20, "#F2C45A") + forma("M170 114 Q174 52 236 48 Q298 52 302 114 Q236 130 170 114 Z", "#F2C45A") + linha("M174 100 Q236 118 298 100", 13, CARMIM)
        + forma("M34 176 H104 L92 280 H46 Z", OURO, 8) + linha("M76 176 L98 108 L122 104", 8) + circ(36, 172, 20, OURO_ESC, 7) + linha("M352 236 Q392 230 380 180 Q372 150 372 128", 9) + linha("M364 88 V70 M380 88 V70", 8) + caixa(356, 86, 32, 42, 8, CREME, 7))


def cenario(t):       # domingo, três da tarde: os eletrodomésticos em greve, e a camisa já passada no cabide
    cara = lambda x, y, s=1: grupo(c(-20, 0, 12, CREME) + c(20, 0, 12, CREME) + c(-18, 2, 6, TINTA) + c(18, 2, 6, TINTA) + l("M-32 -20 L-12 -14 M32 -20 L12 -14", t.c2, 6) + l("M-12 28 Q0 20 12 28", t.c2, 6), x, y, s)
    placa = lambda x, y, g, d, h=170: f'<g transform="rotate({g} {x} {y + 120})">' + r(x - 6, y, 12, h, t.c2) + r(x - 58, y - 40, 116, 88, t.d, 8) + d + '</g>'
    plugue = lambda x, y: r(x - 18, y - 6, 36, 24, CREME, 6) + l(f"M{x - 9} {y - 8} V{y - 24} M{x + 9} {y - 8} V{y - 24} M{x} {y + 18} V{y + 32}", CREME, 8)
    pausa = lambda x, y: r(x - 20, y - 20, 14, 46, CREME, 3) + r(x + 6, y - 20, 14, 46, CREME, 3)
    # parou, mas deixou a luz acesa para a assembleia
    geladeira = r(210, 130, 220, 640, t.b2, 18) + r(226, 146, 188, 200, "#FFE9A8", 10) + c(320, 164, 16, OURO) + varios(l(d, OURO, 6) for d in ("M284 172 L268 178", "M356 172 L372 178", "M298 194 L288 208", "M342 194 L352 208")) + r(226, 262, 188, 8, t.b2) + r(246, 224, 40, 38, MENTA_ESC, 5) + r(300, 236, 60, 26, ROSA, 5) + f("M430 130 H520 V700 L430 770 Z", t.b) + r(444, 300, 12, 90, t.c2, 5) + cara(320, 312, 1)
    # pediu a palavra, e ninguém mais ouviu nada
    liquidificador = f("M640 262 H724 L708 380 H656 Z", VIDRO) + f("M646 306 H718 L708 380 H656 Z", t.d) + r(634, 250, 96, 14, t.c2, 5) + f("M652 380 H712 L730 458 H634 Z", t.b2) + cara(682, 412, .72) + l("M610 262 L590 246 M606 298 H582 M754 262 L772 246 M758 298 H780", CREME, 8)
    micro = r(1176, 352, 330, 16, t.c2, 5) + r(1190, 238, 186, 114, t.b2, 12) + r(1202, 250, 122, 90, t.c2, 8) + cara(1263, 292, .85) + varios(c(1350, y, 8, cor) for y, cor in ((262, t.d), (290, CREME), (318, CREME))) + l("M1206 214 Q1192 200 1206 184 M1184 224 Q1160 200 1184 172", CREME, 7)
    torradeira = r(1400, 274, 116, 78, t.b2, 22) + r(1420, 266, 76, 12, t.c2, 5) + cara(1458, 312, .72) + r(1514, 300, 14, 24, t.c2, 4)
    camisa = r(1574, 150, 176, 12, t.c2, 5) + l("M1662 160 V188 M1604 214 L1662 186 L1720 214", t.c2, 7) + f("M1634 204 L1662 220 L1690 204 L1734 226 L1750 372 H1722 L1712 270 V400 H1612 V270 L1602 372 H1574 L1590 226 Z", BRANCO) + f("M1634 204 L1662 232 L1690 204 L1696 214 L1672 244 L1662 234 L1652 244 L1628 214 Z", CREME) + varios(c(1662, y, 4, t.c) for y in (258, 288, 318, 348, 378)) + grupo(f("M0 -16 L5 -5 L16 0 L5 5 L0 16 L-5 5 L-16 0 L-5 -5 Z", OURO), 1738, 196, 1.1)
    return fundo(t.a) + varios(r(x, 0, 80, 760, t.b) for x in range(0, W, 160)) + placa(1420, 158, 6, pausa(1420, 160)) + geladeira + placa(560, 190, -7, plugue(560, 192), 300) + relogio(690, 172, 54, 3, 0, t.c2, CREME, t.c2) + liquidificador + micro + torradeira + camisa + r(560, 458, 220, 20, t.c2, 6) + r(0, 640, W, 14, t.c2) + r(0, 750, W, 330, t.c2)


def vida(t):                  # vapor de quem trabalha na folga
    return e(48, 60, 38, 15, CREME) + c(34, 48, 17, CREME) + c(58, 42, 21, CREME) + l("M36 86 V80 M60 86 V80", CREME, 6)


_tomada = caixa(-46, -56, 92, 112, 14, CREME, 8) + circ(0, -2, 34, CREME_ESC, 7) + circ(-13, -8, 6, TINTA, 0) + circ(13, -8, 6, TINTA, 0) + linha("M-12 16 Q0 6 12 16", 6)

def bancada():                # plugue erguido: a categoria, unida e fora da tomada
    plugue = "".join(linha(f"M{x} -50 V-78", 17) + linha(f"M{x} -50 V-78", 7, CINZA_CLARO) for x in (-15, 15)) + forma("M-34 -50 H34 V-10 Q34 18 10 22 V44 H-10 V22 Q-34 18 -34 -10 Z", ROSA, 8) + linha("M0 46 Q0 74 -30 70", 12) + linha("M-56 -40 L-68 -48 M-54 -14 H-70 M56 -40 L68 -48 M54 -14 H70", 7, OURO) + linha("M-16 -28 V0 M0 -28 V0 M16 -28 V0", 6, CARMIM)
    torradeira = caixa(104, 20, 118, 58, 16, CINZA_CLARO, 7) + linha("M126 20 H200", 9) + linha("M136 40 Q144 46 152 40 M174 40 Q182 46 190 40", 5) + linha("M154 56 H172", 5) + caixa(222, 34, 14, 18, 4, CARMIM, 5)
    return moveis.bancada(plugue, (_tomada, _tomada), torradeira, moveis.tons_de("#7A8FB5"), AZUL_ESC)

def palanque():               # a porta atrás da qual a testemunha passou dezenove anos
    almofada = lambda x, y, h: caixa(x, y, 118, h, 6, MADEIRA_CLARA, 7) + linha(f"M{x + 16} {y + h - 14} V{y + 16} H{x + 102}", 5, CREME_ESC)
    return moveis.palanque(almofada(80, 88, 62) + almofada(218, 88, 62) + almofada(80, 168, 88) + almofada(218, 168, 88) + circ(356, 172, 15, OURO, 7) + circ(356, 172, 4, TINTA, 0) + caixa(62, 96, 14, 34, 3, OURO, 5) + caixa(66, 210, 14, 34, 3, OURO, 5))

def mesa_provas():            # quem esquece o ferro ligado deixa assinatura
    marca = lambda x, g: girar(forma(f"M{x} 78 Q{x + 24} 96 {x + 24} 134 H{x - 24} Q{x - 24} 96 {x} 78 Z", "#B9793F", 0) + "".join(circ(x + a, b, 3.5, CREME, 0) for a, b in ((0, 96), (-10, 112), (10, 112), (-10, 126), (10, 126))), g, x, 106)
    return moveis.mesa_provas(marca(110, -14) + marca(230, 6) + marca(350, 16), (CREME, ROSA, "", "#FFD0D8"), "ondas", None, CINZA_ESC)

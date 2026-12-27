"""Desenhos do caso 5. O texto está em docs/casos/05-meias-diferentes/."""
from traco import *
from pecas import *
import moveis

CORES = "#B5705F", "#F4C062"   # parede e destaque
MOVIMENTOS = ("respira", "danca", "cai")   # testemunha, objeto e trajeto da pecinha
ABERTURA = ((360, 250, 2.2), "objeto", (1510, 270, 2), "testemunha")   # por onde a câmera passa: (x, y, zoom) no tribunal, ou uma peça
ABERTURA_DO_RECURSO = ((666, 340, 2.8), "objeto", "juiz")
MEIA = "M0 0 H78 V150 Q78 172 96 184 L134 208 Q156 226 142 252 Q126 276 92 264 L22 226 Q0 212 0 186 Z"


def testemunha():                # o esquerdo, com a quina do móvel no dedinho e migalha de bolo na cara
    pele = "#E9A57C"
    dedos = "".join(elip(x, y, r, r * 1.12, pele) for x, y, r in ((128, 122, 26), (168, 92, 27), (212, 80, 29)))
    curativo = girar(caixa(98, 106, 60, 26, 11, CREME, 7) + caixa(118, 106, 20, 26, 0, CREME_ESC, 0), -28, 128, 119)
    return (dedos + elip(276, 86, 42, 48, pele) + forma("M100 176 Q104 118 200 124 Q312 122 318 184 Q318 236 290 276 Q276 312 286 388 H128 Q138 306 116 262 Q98 222 100 176 Z", pele) + curativo + linha("M84 96 L68 84 M80 122 H60 M104 74 L98 54", 7, ROSA)
        + olho(168, 206, 32, -.7, .2, pele, .3) + olho(246, 206, 32, -.7, .2, pele, .3) + linha("M134 160 L190 172 M280 160 L224 172", 9) + linha("M182 270 Q206 252 236 270", 8)
        + "".join(circ(x, y, 6, CREME, 4) for x, y in ((172, 288), (190, 300), (244, 286))) + forma("M256 60 Q276 34 296 60 L292 76 Q276 66 260 76 Z", "#F7D3BC", 6)
        + linha("M290 262 Q340 262 340 296", 12) + elip(338, 336, 48, 12, CINZA_CLARO, 7) + forma("M306 332 L316 292 L372 304 V332 Z", CREME, 7) + linha("M312 312 L370 318", 7, ROSA) + circ(330, 288, 9, CARMIM, 5))


def objeto():             # recém-casadas, de pares diferentes
    xadrez = forma(MEIA, MENTA_ESC) + linha("M20 44 V222 M56 44 V250 M4 84 H74 M4 130 H74 M8 182 H88", 7, OURO) + linha("M92 224 L132 252 M104 196 L88 256", 6, OURO) + caixa(-6, -8, 90, 44, 10, OURO) + olhos(40, 84, 19, 21, .8, 0) + sorriso(42, 112, 13, 12, 6) + forma("M22 128 L40 138 L58 128 V152 L40 142 L22 152 Z", CARMIM, 6)
    ginastica = forma(MEIA, BRANCO) + forma("M4 188 Q4 210 24 222 L48 236 L56 196 L4 170 Z", CINZA_CLARO, 0) + linha("M4 46 H74", 11, ROSA) + linha("M4 64 H74", 11, AZUL_ESC) + caixa(-6, -8, 90, 44, 10, BRANCO) + olhos(40, 104, 19, 21, .8, 0) + sorriso(42, 132, 13, 12, 6)
    veu = forma("M-8 4 Q-54 70 -40 176 Q-10 158 -2 170 Z", "#E2F4FA", 7) + "".join(circ(x, y, 11, c, 6) for x, y, c in ((6, -14, ROSA), (30, -22, OURO), (54, -20, ROSA), (76, -12, OURO)))
    buque = forma("M184 262 H216 L206 312 H194 Z", MENTA, 7) + "".join(circ(x, y, 15, cor, 6) for x, y, cor in ((178, 252, ROSA), (222, 252, ROSA), (200, 262, OURO), (200, 238, CREME)))
    return por(xadrez, 60, 116, .98) + por(veu + ginastica, 0, 0, .98).replace("translate(0 0)", "translate(344 116) scale(-1 1)") + buque + coracao(200, 72, 1.5) + coracao(146, 42, .7, OURO) + coracao(256, 40, .7, OURO)


def cenario(t):           # cartório da gaveta de baixo: a fila, o altar, a avó encolhida e o tio discursando
    rolo = lambda x, y, cor, cor2: c(x, y, 68, cor) + l(f"M{x + 40} {y} A40 40 0 1 0 {x} {y + 40} M{x + 18} {y} A18 18 0 1 0 {x} {y + 18}", cor2, 9)
    meia = lambda x, y, s, cor, extra="", sx=1: grupo(f(MEIA, cor) + extra, x, y, s, 0, sx)
    olhinhos = lambda y, cor=CREME: c(24, y, 11, cor) + c(54, y, 11, cor) + c(26, y, 5, t.c2) + c(56, y, 5, t.c2)
    s = fundo(t.a) + varios(l(f"M0 {y} Q480 {y + 22} 960 {y} T{W} {y}", t.c, 7) for y in range(60, 700, 58)) + bandeirinhas(110, (t.d, t.b2, t.dm, t.c2), 50)
    cores = ((t.d, t.c2), (t.b2, t.d), (t.dm, t.b2), (t.c2, t.b2))
    for y, d, n in ((560, 0, 15), (680, 60, 14)): s += varios(rolo(d + k * 136 + 20, y, *cores[(k * 3 + y // 120) % 4]) for k in range(n))
    pilha = lambda x, n: varios(r(x + (k % 2) * 5, 322 - k * 13, 92, 11, CREME if k % 2 else t.b2, 3) for k in range(n))
    guiche = r(186, 190, 352, 190, t.c2, 14) + r(202, 206, 320, 130, t.b, 6) + r(172, 334, 380, 26, t.d, 8) + pilha(212, 3) + pilha(322, 7) + grupo(r(-28, 0, 56, 18, t.c2, 5) + r(-9, -34, 18, 38, t.c2, 6) + c(0, -40, 15, t.c2), 466, 316) + f("M172 190 L200 150 H524 L552 190 Z", t.dm)
    # vão entre a testemunha e a bancada: o tio, meia social, com o furo de batismo
    tio = meia(620, 236, .92, t.c2, olhinhos(56) + l("M14 40 L34 46 M64 40 L46 46", CREME, 5) + l("M24 84 Q40 74 56 84", CREME, 6) + f("M18 100 L40 110 L62 100 V124 L40 114 L18 124 Z", t.d) + c(24, 196, 14, t.b2) + c(24, 196, 6, "#E9A57C") + l("M10 14 V28 M26 14 V28 M42 14 V28 M58 14 V28", t.c, 5)) + l("M598 300 V450", t.dm, 7) + e(598, 292, 13, 17, t.dm)
    avo = meia(1196, 290, .42, CREME, varios(l(f"M4 {y} q9 -9 18 0 q9 9 18 0 q9 -9 18 0 q9 9 14 0", t.dm, 6) for y in (112, 140, 168)) + c(22, 60, 20, t.c2) + c(60, 60, 20, t.c2) + c(22, 60, 12, CREME) + c(60, 60, 12, CREME) + l("M28 92 Q40 102 54 92", t.c2, 6)) + l("M1174 270 L1186 282 M1174 412 L1186 400 M1270 270 L1258 282", t.d, 7)
    arco = l("M1370 640 V270 Q1370 136 1510 136 Q1650 136 1650 270 V640", t.dm, 34) + varios(c(x, y, raio, cor) for k, (x, y) in enumerate(((1370, 400), (1370, 320), (1376, 244), (1408, 178), (1466, 142), (1536, 138), (1602, 170), (1640, 230), (1650, 306), (1650, 386))) for raio, cor in ((27, (CREME, t.d, "#E88F8F")[k % 3]), (10, t.c2)))
    return s + guiche + arco + tio + avo + r(0, 730, W, 350, t.c2)


def vida(t): return grupo(f(MEIA, t.d) + r(-6, -8, 90, 40, t.c2, 10) + l("M4 80 H74 M4 120 H74", CREME, 12), 18, 12, .3)   # caiu da gaveta


def bancada():                # a própria cômoda: gaveta, puxador e aliança nos pés
    meia_ = por(forma(MEIA, CREME, 10) + linha("M4 50 H74 M4 78 H74", 12, ROSA), -28, -46, .4)
    aro = lambda x: f'<circle cx="{x}" cy="6" r="34" fill="none" stroke="{TINTA}" stroke-width="22"/><circle cx="{x}" cy="6" r="34" fill="none" stroke="{OURO}" stroke-width="9"/>'
    gaveta = "".join(caixa(-68, y, 136, 78, 8, MADEIRA_CLARA, 7) + circ(0, y + 39, 13, OURO, 6) for y in (-84, 6))
    bolo = caixa(100, 40, 126, 28, 6, CREME, 7) + caixa(122, 14, 82, 28, 6, CREME, 7) + linha("M104 50 q10 12 20 0 q10 12 20 0 q10 12 20 0 q10 12 20 0 q10 12 20 0 q8 10 14 0", 6, ROSA) + linha("M126 24 q9 10 18 0 q9 10 18 0 q9 10 18 0 q9 10 18 0", 6, ROSA) + forma("M196 66 V38 L228 40 V68 Z", CREME_ESC, 6)
    return moveis.bancada(aro(-24) + aro(24) + brilho(24, -34, 15, CREME, 5) + por(coracao(0, 0, .55), 0, 52), (gaveta, gaveta), bolo)

def palanque():               # caixa de sapato; a tampa é o tampo
    sapato = forma("M-88 30 V-46 Q-62 -34 -34 -50 L8 -46 L44 -8 Q96 0 100 30 Z", CARMIM, 8) + caixa(-96, 26, 204, 20, 8, CREME, 7) + linha("M4 -28 L22 -42 M18 -12 L36 -26 M32 2 L50 -10", 7, CREME) + linha("M-66 -4 Q-30 -16 -6 6", 7, ROSA)
    return moveis.palanque(caixa(72, 96, 296, 156, 8, CREME, 0) + por(sapato, 214, 178, 1.1), (OURO_ESC, OURO, MADEIRA_ESC, CREME), False)

def mesa_provas():            # toalha de renda e a caneta do cartório, com cordinha e pedaço do balcão
    renda = "".join(circ(x, 134, 8, ROSA, 0) for x in range(55, 420, 50)) + "".join(por(coracao(0, 0, .5), x, 96) for x in (80, 380))
    caneta = girar(caixa(176, 88, 100, 16, 7, AZUL_ESC, 6) + forma("M176 90 L156 96 L176 102 Z", CREME, 5), -5, 226, 96) + linha("M276 92 q10 18 18 0 q10 18 18 0", 5, CINZA_ESC) + forma("M308 82 L338 78 L334 100 L342 112 L312 108 Z", MADEIRA, 6)
    return moveis.mesa_provas(renda + caneta, (CREME, BRANCO, "", CREME_ESC), "ondas", None, MADEIRA)

"""Desenhos do caso 11. O texto está em docs/casos/11-cocegas-estatua/."""
from traco import *
from pecas import *
import moveis

CORES = "#7FA0B8", "#E8A13C"   # parede e destaque
MOVIMENTOS = ("danca", "treme", "cai")   # testemunha, objeto e trajeto da pecinha
ABERTURA = ("testemunha", (480, 260, 2.2), (1275, 290, 2.7), "objeto")   # por onde a câmera passa: (x, y, zoom) no tribunal, ou uma peça
ABERTURA_DO_RECURSO = ((1575, 340, 2.4), "objeto", "juiz")


def testemunha():      # o mesmo pombo, agora celebridade: a carta vem com autógrafo
    return (pombo_base(oculos(202, 138, 34, 40) + forma("M180 170 Q202 156 224 170 L202 206 Z", OURO, 7)
        + forma("M112 226 Q200 286 294 226 L300 262 Q200 318 106 262 Z", ROSA) + forma("M250 270 L292 262 L306 356 L264 362 Z", ROSA) + linha("M272 334 L298 330", 6, CREME))
        + girar(papel(284, 238, 96, 120, 2) + pata(318, 326, .85, CARMIM) + linha("M334 334 q8 -18 14 0 q6 14 16 -6", 5, CARMIM) + brilho(354, 262, 12, OURO, 4), 8, 330, 300) + girar(caixa(66, 214, 20, 112, 8, VINHO_CLARO, 7) + forma("M66 214 H86 L76 186 Z", OURO, 7), -24, 76, 270) + brilho(330, 110, 28, OURO) + brilho(72, 118, 20, CREME))


def objeto():           # tombada como patrimônio, às gargalhadas
    b, be = "#5FA88C", "#3E7F69"
    return (caixa(96, 330, 208, 56, 8, CINZA) + caixa(124, 344, 152, 26, 5, OURO, 6) + linha("M142 357 H196", 5, OURO_ESC) + brilho(272, 346, 14, BRANCO, 5) + forma("M108 332 Q102 260 168 246 H232 Q298 260 292 332 Z", b) + forma("M178 250 L200 286 L222 250 Z", be, 7) + circ(256, 292, 13, OURO, 6)
        + circ(200, 166, 78, b) + linha("M150 150 Q166 134 182 150 M218 150 Q234 134 250 150", 9) + forma("M156 190 Q200 204 244 190 Q240 240 200 240 Q160 240 156 190 Z", CARMIM_ESC, 8) + forma("M200 186 Q176 166 142 184 Q130 192 120 180 Q128 212 164 206 Q190 204 200 192 Q210 204 236 206 Q272 212 280 180 Q270 192 258 184 Q224 166 200 186 Z", be, 7)
        + forma("M94 122 Q200 78 306 122 Q200 146 94 122 Z", be) + forma("M144 108 Q146 42 200 46 Q254 42 256 108 Q200 124 144 108 Z", b) + gota(120, 154, .6) + gota(284, 156, .6)
        + girar(forma("M310 338 Q270 250 330 170 Q380 236 340 330 Z", CREME, 8) + linha("M330 200 L324 376", 7) + linha("M328 250 L346 232 M326 284 L306 268 M326 304 L350 288", 5), 18, 330, 270)
        + linha("M70 100 L46 84 M56 150 H26 M72 200 L48 214", 9, CREME))


def cenario(t):        # dez da manhã: a estátua riu no meio do discurso, e o cavalo manteve a postura
    museu = f("M1170 250 L1452 126 L1734 250 Z", t.b) + r(1190, 250, 524, 26, t.c) + varios(r(x, 276, 46, 330, t.b) for x in range(1210, 1700, 92)) + c(1452, 208, 24, t.b2)
    orador = grupo(gente(0, 0, 1, "#E9B58E", t.c2, l("M-18 -44 h8 M10 -44 h8", t.c2, 5) + e(0, -26, 8, 10, CARMIM_ESC) + f("M-30 -46 Q-30 -72 0 -72 Q30 -72 30 -46 Q0 -60 -30 -46 Z", t.b2) + l("M-46 36 L46 -4", t.d, 13)), 1276, 268, 1.05) + r(1208, 306, 136, 130, MADEIRA) + r(1196, 296, 160, 18, MADEIRA_CLARA, 5) + r(1236, 262, 58, 38, CREME, 3) + l("M1246 274 H1284 M1246 286 H1272", t.c, 4) + l("M1330 296 Q1336 262 1316 252", t.c2, 6) + c(1312, 250, 8, t.c2)
    aluno = lambda x, y, pele, roupa: gente(x, y, .74, pele, roupa, c(-11, -42, 7, CREME) + c(11, -42, 7, CREME) + c(-11, -42, 3, t.c2) + c(11, -42, 3, t.c2) + e(0, -24, 6, 8, CARMIM_ESC) + f("M-31 -44 Q-30 -76 0 -76 Q30 -76 31 -44 Q0 -58 -31 -44 Z", t.d) + r(24, -58, 24, 9, t.d, 4))
    excursao = varios(aluno(x, y, p, k) for x, y, p, k in ((1436, 340, "#B97F56", CREME), (1520, 352, "#F0C9A4", CREME), (1604, 338, "#8A5A3C", CREME), (1690, 350, "#E9B58E", CREME)))
    riso = varios(l(d, CREME, 9) for d in ("M392 158 L364 144", "M384 196 H352", "M528 158 L556 144", "M536 192 H566"))
    return fundo(t.a) + e(700, 180, 90, 24, t.b2) + e(748, 158, 48, 30, t.b2) + museu + varios(arvore(x, 560, s, t.b, t.b2, t.c) for x, s in ((220, 1.4), (730, .8), (1770, 1.2))) + bandeirinhas(100, (t.d, t.b2, t.dm, t.c2), 30) + r(0, 436, W, 644, t.c) + r(0, 436, W, 14, t.b2) \
        + r(310, 478, 340, 26, t.b2, 4) + r(330, 500, 300, 260, t.c2) + grupo(benfeitor(t.c2, t.b2, True), 340, 206, .78) + riso + orador + excursao + r(0, 740, W, 340, t.c2)


def vida(t):
    return f("M20 84 Q22 20 78 10 Q84 60 20 84 Z", t.b2) + l("M20 84 L64 28", t.c, 5)


pena = girar(forma("M0 62 Q-44 0 6 -70 Q48 -8 14 56 Z", CREME, 8) + linha("M6 -46 L2 80", 7) + linha("M4 10 L24 -8 M3 34 L-18 18 M3 34 L22 18", 5), 16, 0, 0)

def bancada():                # a gargalhada tombada; de um lado a pena, do outro a bota
    b, be = "#5FA88C", "#3E7F69"
    riso = linha("M-50 -36 Q-34 -56 -18 -36 M18 -36 Q34 -56 50 -36", 9, CREME) + forma("M-44 10 H44 Q38 60 0 60 Q-38 60 -44 10 Z", CARMIM_ESC, 8) + forma("M0 4 Q-28 -20 -60 0 Q-70 8 -78 -4 Q-70 28 -36 24 Q-10 22 0 10 Q10 22 36 24 Q70 28 78 -4 Q70 8 60 0 Q28 -20 0 4 Z", b, 7)
    bota = forma("M-30 -72 H18 V8 Q24 22 52 28 Q64 34 60 54 H-34 Z", be, 8) + caixa(-38, 50, 102, 14, 4, TINTA, 0) + caixa(-36, -76, 60, 20, 6, b, 7) + linha("M-26 24 H18", 6, OURO)
    espada = forma("M84 52 L104 40 H196 V64 H104 Z", CINZA_CLARO, 7) + linha("M112 52 H188", 4, CINZA) + caixa(194, 28, 14, 46, 5, OURO, 6) + caixa(206, 44, 34, 15, 6, MADEIRA, 6)
    return moveis.bancada(riso, (pena, bota), espada, fundo=VINHO)

def palanque():               # pedestal de pedra; em seis anos de restauro, trocaram a placa
    blocos = "".join(caixa(x, y, w, 40, 4, cor, 6) for y, fila in ((82, ((66, 96), (168, 104), (278, 92))), (216, ((68, 110), (184, 90), (280, 88)))) for (x, w), cor in zip(fila, (CINZA_CLARO, "#A9B4C6", CINZA_CLARO)))
    placa = caixa(104, 126, 232, 86, 8, OURO, 8) + linha("M150 154 H214 M150 172 H194 M150 190 H206", 6, OURO_ESC) + "".join(circ(x, y, 5, OURO_ESC, 0) for x in (118, 322) for y in (140, 198)) + por(forma("M-26 26 V-8 Q-24 -30 0 -30 L16 -40 L20 -24 L36 -6 L28 6 L12 2 Q8 14 14 26 Z", "#5FA88C", 6), 272, 172) + brilho(332, 128, 24, BRANCO)
    return moveis.palanque(blocos + placa, (CINZA, CINZA_CLARO, CINZA_ESC, BRANCO))

def mesa_provas():            # bufê da reinauguração, ainda com a fita
    laco = forma("M230 104 Q190 74 176 90 Q170 118 230 108 Q290 118 284 90 Q270 74 230 104 Z", ROSA, 7) + forma("M224 108 L206 142 L222 136 L230 112 L238 136 L254 142 L236 108 Z", CARMIM, 6) + circ(230, 106, 10, ROSA, 6)
    return moveis.mesa_provas(linha("M36 106 H424", 24) + linha("M36 106 H424", 13, ROSA) + laco, (CREME, "#5FA88C", "", CREME), "ondas", None, MADEIRA)

"""Desenhos do caso 12. O texto está em docs/casos/12-geladeira-forno/."""
from traco import *
from pecas import *
import moveis

CORES = "#D08F6A", "#5FB8A4"   # parede e destaque
MOVIMENTOS = ("pula", "danca", "sobe")   # testemunha, objeto e trajeto da pecinha
ABERTURA = ((405, 270, 2.5), "testemunha", (1590, 270, 2.6), "objeto")   # por onde a câmera passa: (x, y, zoom) no tribunal, ou uma peça
ABERTURA_DO_RECURSO = ((1284, 240, 2.6), "testemunha", "juiz")


olhinho = lambda x, y, raio: circ(x, y, raio, CREME, 4) + circ(x, y + raio * .2, raio * .4, TINTA, 0)


def testemunha():           # vencido há sete meses, com microfone de palestrante; aquilo não é mofo, é equipe
    mofo = "#7DB04A"
    return (forma("M94 146 H306 L282 388 H118 Z", CREME) + forma("M101 218 H299 L290 308 H110 Z", ROSA, 7) + olhos(200, 206, 34, 42, 0, -.3) + linha("M136 156 L176 168 M264 156 L224 168", 9) + boca(200, 254, 36, 40)
        + forma("M84 146 Q80 120 104 120 H296 Q320 120 316 146 Z", CINZA_CLARO) + forma("M282 122 Q346 104 336 52 Q290 56 250 120 Z", CINZA_CLARO)
        + forma("M116 122 Q112 84 142 92 Q150 58 180 80 Q206 56 220 86 Q246 82 240 122 Z", mofo) + olhinho(144, 106, 9) + olhinho(180, 94, 11) + olhinho(220, 106, 9)
        + linha("M306 176 Q330 250 262 268", 8) + circ(254, 270, 12, TINTA, 0) + circ(306, 178, 15, TINTA, 0) + circ(148, 344, 17, mofo, 6) + olhinho(148, 342, 9) + circ(252, 350, 14, mofo, 6) + olhinho(252, 348, 8))


def objeto():         # hipnotizada pela colher, com o cartão no ímã de pizzaria e a lasanha dentro
    return (caixa(74, 366, 36, 26, 5, TINTA) + caixa(204, 366, 36, 26, 5, TINTA) + caixa(52, 18, 210, 354, 28, MENTA) + linha("M56 134 H258", 9) + linha("M80 48 V104", 13) + linha("M80 162 V236", 13)
        + olho_zureta(134, 84, 30) + olho_zureta(208, 84, 30) + forma("M126 168 Q170 182 214 168 Q212 222 170 222 Q128 222 126 168 Z", CARMIM_ESC, 8) + caixa(112, 250, 124, 88, 10, OURO_ESC, 8) + forma("M124 306 Q136 280 154 292 Q174 272 194 292 Q214 280 224 306 Z", ROSA, 6) + linha("M122 322 H226", 9, OURO)
        + girar(caixa(80, 224, 26, 40, 3, CREME, 5) + espiral(93, 248, 8, 1.6, 3), -8, 92, 240) + forma("M76 222 Q92 206 110 218 L94 238 Z", OURO, 5) + circ(92, 222, 3, CARMIM, 0) + linha("M330 8 L314 236", 6, CREME) + girar(caixa(306, 226, 18, 92, 8, CINZA_CLARO, 7) + elip(315, 338, 28, 38, CINZA_CLARO) + linha("M304 324 Q300 340 308 354", 6, BRANCO), 6, 315, 236) + linha("M264 330 Q274 356 294 364 M352 366 Q376 356 386 330", 8, CREME))


def cenario(t):          # onze da noite: os despejados da geladeira, e o micro-ondas pensando em mudar de vida
    noite = mistura(t.a, TINTA, .68)
    olhinhos = lambda x, y, s=1: grupo(c(-9, 0, 8, CREME) + c(9, 0, 8, CREME) + c(-9, -2, 4, TINTA) + c(9, -2, 4, TINTA), x, y, s)
    armario = lambda x, y, w, h: r(x, y, w, h, t.c, 8) + r(x + 12, y + 12, w / 2 - 18, h - 24, t.dm, 6) + r(x + w / 2 + 6, y + 12, w / 2 - 18, h - 24, t.dm, 6)
    sorvete = f("M236 262 L262 322 L288 262 Z", OURO_ESC) + f("M222 254 Q222 206 262 206 Q302 206 302 254 Q312 262 306 300 Q300 310 296 296 V274 Q286 284 280 272 Q272 296 262 274 Q252 288 244 272 Q240 330 230 322 Q222 300 222 254 Z", CREME) + olhinhos(262, 240) + e(238, 326, 34, 7, CREME)
    manteiga = r(330, 312, 116, 12, t.b2, 5) + f("M344 312 V276 Q344 262 360 264 L418 268 Q432 270 432 284 V296 Q446 300 442 312 Z", "#F7D774") + olhinhos(386, 286) + l("M378 300 Q386 296 394 300", TINTA, 4)
    ovos = varios(e(x, 292, 19, 25, cor) + olhinhos(x, 288, .8) + l(f"M{x - 5} 303 q5 -5 10 0", TINTA, 3) for x, cor in ((490, CREME), (530, "#F0C9A4"), (570, CREME))) + r(464, 304, 132, 22, t.dm, 6)
    prateleira = r(186, 324, 430, 18, t.c2, 5) + l("M226 342 V372 H252 M560 342 V372 H534", t.c2, 9)
    janela = r(1176, 126, 218, 226, t.c2, 10) + r(1190, 140, 190, 198, noite, 4) + c(1328, 196, 30, "#F7D774") + c(1315, 187, 26, noite) + varios(c(x, y, 4, CREME) for x, y in ((1222, 176), (1250, 270), (1340, 290), (1216, 310))) + r(1279, 140, 12, 198, t.c2) + r(1190, 240, 190, 12, t.c2)
    micro = r(1440, 324, 300, 18, t.c2, 5) + r(1462, 216, 256, 108, t.c2, 12) + r(1478, 230, 164, 80, noite, 8) + espiral(1560, 270, 30, 2.2, 7, "#F7D774") + varios(c(x, y, 7, cor) for x, y, cor in ((1666, 246, t.d), (1690, 246, t.d), (1666, 270, CREME), (1690, 270, CREME))) + r(1658, 288, 42, 16, t.dm, 5)
    return fundo(t.a) + azulejos(t, 0, 760) + armario(196, 70, 250, 116) + armario(1470, 70, 250, 116) + relogio(668, 190, 68, 11, 0, t.c2, CREME, t.c2) + prateleira + sorvete + manteiga + ovos + janela + micro + r(170, 570, 620, 26, t.b2, 6) + r(170, 596, 620, 170, t.c) + r(1130, 570, 640, 26, t.b2, 6) + r(1130, 596, 640, 170, t.c) + r(0, 750, W, 330, t.c2)


def vida(t):
    return l("M30 84 Q10 66 30 50 Q50 34 32 14 M66 84 Q46 66 66 50 Q86 34 68 14", t.b2, 9)


def bancada():                # era floco de neve, acordou fogo; no meio, a colher de quem contou até três
    colher = f'<circle cx="0" cy="0" r="74" fill="{CREME}"/>' + espiral(0, 0, 70, 3.2, 12, ROXO) + girar(linha("M0 -82 V-20", 5) + caixa(-8, -28, 16, 56, 6, CINZA_CLARO, 7) + elip(0, 42, 22, 28, CINZA_CLARO, 8) + linha("M-9 34 Q-11 44 -6 54", 5, BRANCO), 14, 0, -82)
    frio = "".join(girar(linha("M0 -62 V62 M-14 -56 L0 -42 L14 -56 M-14 56 L0 42 L14 56", 17) , g, 0, 0) for g in (0, 60, 120)) + "".join(girar(linha("M0 -62 V62 M-14 -56 L0 -42 L14 -56 M-14 56 L0 42 L14 56", 7, "#BFE4F2"), g, 0, 0) for g in (0, 60, 120))
    fogo = forma("M0 -76 Q48 -30 50 18 Q48 66 0 66 Q-48 66 -50 18 Q-48 -8 -28 -26 Q-24 -4 -10 -8 Q-16 -44 0 -76 Z", OURO_ESC, 9) + forma("M2 -14 Q28 14 24 38 Q18 58 0 58 Q-22 58 -24 34 Q-20 18 -8 14 Q-4 2 2 -14 Z", OURO, 0)
    sorvete = elip(160, 64, 70, 9, CREME, 6) + forma("M116 62 Q110 20 152 16 Q194 16 192 62 Z", CREME, 7) + por(olho(-11, 0, 9, 0, -.5) + olho(11, 0, 9, 0, -.5), 152, 42) + girar(forma("M178 22 L226 8 L204 50 Z", OURO_ESC, 6), 12, 200, 26)
    return moveis.bancada(colher, (frio, fogo), sorvete, moveis.tons_de("#3E9A84"))

def palanque():               # última prateleira, onde o iogurte está invicto
    ovo = lambda x, dx: elip(x, 142, 20, 27, CREME, 7) + circ(x - 7 + dx * 4, 136, 4, TINTA, 0) + circ(x + 7 + dx * 4, 136, 4, TINTA, 0) + linha(f"M{x - 5} 152 q5 -5 10 0", 4)
    vidro = lambda y: caixa(62, y, 316, 13, 5, BRANCO, 6)
    manteiga = caixa(92, 214, 88, 30, 5, "#F7D774", 7) + linha("M112 216 V242", 5, OURO_ESC)
    pote = caixa(222, 204, 48, 42, 8, MENTA, 7) + caixa(216, 196, 60, 14, 5, CINZA_CLARO, 6) + forma("M300 246 V214 Q300 204 312 204 H336 Q346 204 346 214 V246 Z", ROSA, 7) + linha("M304 224 H342", 6, CREME)
    return moveis.palanque(caixa(68, 80, 304, 184, 8, "#DDF1F8", 0) + ovo(116, .6) + ovo(168, .6) + ovo(272, -.6) + ovo(324, -.6) + vidro(168) + manteiga + pote + vidro(244), ("#8FC3D6", BRANCO, "#5E93A8", "#BFE4F2"))

def mesa_provas():            # frente de fogão: o emprego dos sonhos
    botao = lambda x, g: circ(x, 104, 19, CREME, 7) + girar(linha(f"M{x} 104 V91", 7, CARMIM), g, x, 104)
    return moveis.mesa_provas("".join(botao(x, g) for x, g in ((74, 0), (134, 60), (326, -50), (386, 90))) + caixa(168, 80, 124, 58, 8, TINTA, 7) + forma("M180 132 Q196 96 206 114 Q218 84 230 110 Q246 86 254 112 Q266 98 280 132 Z", OURO_ESC, 0) + forma("M200 132 Q214 112 230 124 Q246 112 260 132 Z", OURO, 0), (CINZA, CINZA_CLARO, "", BRANCO), "reta", None, CINZA_ESC)

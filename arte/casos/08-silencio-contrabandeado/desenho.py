"""Desenhos do caso 8. O texto está em docs/casos/08-silencio-contrabandeado/."""
from traco import *
from pecas import *
import moveis

CORES = "#6B3F8F", "#F05F8C"   # parede e destaque
MOVIMENTOS = ("danca", "treme", "sobe")   # testemunha, objeto e trajeto da pecinha
ABERTURA = ((294, 330, 2.4), "testemunha", (1596, 240, 2.3), "objeto")   # por onde a câmera passa: (x, y, zoom) no tribunal, ou uma peça
ABERTURA_DO_RECURSO = ((489, 230, 2.5), "testemunha", "juiz")
PALPEBRA_DO_OBJETO = AZUL_ESC


def testemunha():              # espião de chapéu e refrigerante, com horário, nome e apartamento anotados
    return (forma("M96 140 H304 L280 388 H120 Z", "#BFE4F2") + forma("M106 236 Q152 220 200 236 Q250 252 295 234 L280 388 H120 Z", "#8A4526", 7) + "".join(circ(x, y, r, "#C98A5A", 0) for x, y, r in ((150, 340, 9), (244, 356, 8), (258, 292, 7), (142, 288, 6), (200, 366, 6)))
        + linha("M286 154 L268 340", 9, BRANCO) + olhos(200, 206, 32, 40, 1, 0, "#BFE4F2", .3) + linha("M176 292 Q200 282 228 296", 8, CREME)
        + linha("M112 262 Q76 270 70 300", 11) + girar(caixa(24, 292, 80, 92, 8, CARMIM, 8) + caixa(36, 304, 56, 68, 3, CREME, 0) + linha("M44 320 H84 M44 336 H74 M44 352 H80", 5, AZUL_ESC), -8, 64, 338) + girar(caixa(98, 268, 13, 62, 3, OURO, 6), 28, 104, 300) + linha("M288 128 L332 26 L368 36", 26) + linha("M288 128 L332 26 L368 36", 12, ROSA)
        + elip(200, 134, 140, 26, "#6B5A4E") + forma("M126 126 Q124 46 168 50 Q200 66 232 50 Q278 46 274 126 Q200 148 126 126 Z", "#6B5A4E") + linha("M130 112 Q200 134 270 112", 16, TINTA))


def objeto():          # mala etiquetada, com doze metros de silêncio na fita
    return (mala(AZUL_ESC, CARMIM, 168) + olho(164, 230, 24, 0, .3) + olho(236, 230, 24, 0, .3) + linha("M148 296 H252", 12) + "".join(linha(f"M{x} 284 L{x + 12} 308 M{x + 12} 284 L{x} 308", 6, CREME) for x in (156, 182, 208, 234))
        + forma("M20 322 H380 V352 H20 Z", OURO, 8) + "".join(linha(f"M{32 + k * 28} 326 V{342 if k % 3 == 0 else 336}", 5) for k in range(13)) + linha("M238 134 Q276 128 288 146", 5) + girar(caixa(270, 142, 66, 40, 7, CREME, 6) + circ(280, 162, 4, TINTA, 0) + linha("M294 156 H326 M294 168 H316", 5, CARMIM), 12, 300, 160) + nota(82, 84, 1.1) + nota(316, 80, 1.1) + linha("M44 124 L120 34 M280 124 L356 34", 19) + linha("M44 124 L120 34 M280 124 L356 34", 9, ROSA))


def cenario(t):            # onze da noite, antes do silêncio; na porta, a alfândega
    globo = l("M664 0 V130", t.c2, 6) + c(664, 206, 84, t.b2) + varios(l(d, t.a, 5) for d in ("M580 206 H748", "M590 166 H738", "M590 246 H738", "M664 122 V290", "M636 128 Q600 206 636 284", "M692 128 Q728 206 692 284"))
    luz = varios(f(f"M{x} 0 L{x + a} 760 H{x + b} Z", t.b if k % 2 else t.c) for k, (x, a, b) in enumerate(((300, -260, -60), (420, 60, 300), (1500, -300, -60), (1640, 40, 260), (1240, -100, 80))))
    caixa_som = lambda x, y: r(x, y, 130, 300, t.c2, 12) + c(x + 65, y + 58, 34, t.a) + c(x + 65, y + 58, 14, t.d) + c(x + 65, y + 170, 50, t.a) + c(x + 65, y + 170, 20, t.d)
    balao = lambda x, y, cor: l(f"M{x} {y + 60} Q{x + 20} {y + 130} {x} {y + 210}", t.c2, 5) + e(x, y, 48, 60, cor) + e(x - 16, y - 20, 9, 15, t.b2)
    # quem chora na cozinha ninguém conhece
    cozinha = r(190, 128, 210, 420, t.c2, 8) + r(204, 142, 182, 400, mistura(t.d, CREME, .62)) + l("M296 142 V176", t.c2, 5) + f("M262 200 Q266 172 296 172 Q326 172 330 200 Z", t.c2) + gente(296, 300, 1.15, "#E9B58E", t.a, l("M-20 -44 q7 6 14 0 M6 -44 q7 6 14 0 M-9 -22 q9 -9 18 0", t.c2, 4) + f("M-14 -36 q9 14 0 20 q-9 -6 0 -20 Z M14 -36 q9 14 0 20 q-9 -6 0 -20 Z", AZUL_ESC))
    # torta tributada, violão barrado
    porta = r(1176, 122, 566, 640, t.c2, 14) + r(1196, 142, 526, 620, mistura(t.a, TINTA, .55), 6)
    balcao_ = r(1186, 346, 546, 30, t.b2, 6) + r(1200, 376, 518, 384, t.c) + varios(f(f"M{x} 386 h36 l-26 40 h-36 Z", t.d) for x in range(1236, 1700, 74))
    torta = grupo(f("M-62 0 L-50 -34 H50 L62 0 Z", OURO_ESC) + f("M-58 -34 Q-50 -62 -28 -50 Q0 -76 28 -50 Q50 -62 58 -34 Z", CREME) + c(0, -66, 11, t.d) + r(14, -34, 38, 30, CREME, 3) + c(33, -19, 9, t.d), 1292, 346)
    violao = grupo(c(0, 40, 46, OURO_ESC) + c(0, -20, 34, OURO_ESC) + c(0, 26, 15, t.c2) + r(-8, -120, 16, 120, MADEIRA_ESC) + r(-15, -146, 30, 32, MADEIRA_ESC, 5) + r(-20, 60, 40, 8, t.c2, 3), 1598, 246, .92, 24) + f'<circle cx="1598" cy="236" r="92" fill="none" stroke="{ROSA}" stroke-width="15"/>' + l("M1534 172 L1662 300", ROSA, 15)
    fiscal = gente(1440, 326, 1.25, "#B97F56", AZUL_ESC, f("M-34 -52 Q-34 -84 0 -84 Q34 -84 34 -52 Z", t.b2) + r(-40, -58, 80, 12, t.c2, 5) + c(0, -68, 8, OURO) + l("M-14 -40 h8 M6 -40 h8 M-8 -24 h16", t.c2, 4))
    return fundo(t.a) + luz + bandeirinhas(60, (t.d, t.b2, t.dm, t.c2), 60) + cozinha + globo + balao(470, 210, t.d) + balao(536, 280, t.dm) + caixa_som(618, 330) + porta + violao + fiscal + torta + balcao_ + varios(c(x, y, 9, cor) for x, y, cor in ((440, 330, t.d), (590, 130, t.b2), (720, 312, t.b2), (570, 400, t.d))) + r(0, 740, W, 340, t.c2)


def vida(t):
    return l("M34 70 V22 L74 14 V60", t.d, 9) + e(24, 72, 14, 11, t.d) + e(64, 62, 14, 11, t.d)


def bancada():                # psiu, com a caixa de som calada dos dois lados
    psiu = forma("M-56 6 Q-34 -26 -10 -12 Q0 -6 10 -12 Q34 -26 56 6 Q30 40 0 40 Q-30 40 -56 6 Z", ROSA, 8) + linha("M-50 6 Q0 18 50 6", 6) + forma("M-15 74 V-40 Q-15 -60 0 -60 Q15 -60 15 -40 V74 Q0 80 -15 74 Z", CREME, 8) + linha("M-7 -40 Q0 -48 7 -40", 5, CREME_ESC) + linha("M-7 0 H7 M-7 8 H7", 4, CREME_ESC)
    som = caixa(-52, -78, 104, 156, 12, VINHO, 8) + circ(0, -42, 21, ROXO, 7) + circ(0, 28, 36, ROXO, 7) + circ(0, 28, 12, ROSA, 6) + linha("M-58 -64 L58 64", 20) + linha("M-58 -64 L58 64", 9, ROSA)
    torta = forma("M92 68 L104 38 H216 L228 68 Z", OURO_ESC, 7) + forma("M98 40 Q104 10 134 20 Q160 -6 188 20 Q216 10 222 40 Z", CREME, 7) + caixa(170, 34, 40, 32, 3, CREME, 6) + circ(190, 50, 9, CARMIM, 0)
    return moveis.bancada(psiu, (som, som), torta, moveis.tons_de("#7A4A9C"))

def palanque():               # parede de vizinho tem ouvido; o copo é terceirizado
    tijolos = "".join(caixa(x, y, w, 34, 5, ("#C9694A", "#B5563C", "#D47B58")[(x + y) // 7 % 3], 6) for k, y in enumerate(range(84, 260, 44)) for x, w in (((68, 88), (166, 100), (276, 94)) if k % 2 else ((66, 58), (134, 100), (244, 78), (332, 40))))
    return moveis.palanque(tijolos + forma("M204 232 Q182 226 186 204 Q160 186 166 146 Q174 100 224 102 Q274 106 272 154 Q270 184 248 196 Q242 232 204 232 Z", "#E9B58E", 9) + linha("M194 158 Q196 126 224 126 Q250 128 248 156 Q244 172 228 176 Q214 184 220 200", 8), ("#8A3F30", CREME_ESC, VINHO, CREME))

def mesa_provas():            # balcão da alfândega: nada a declarar
    listra = "".join(forma(f"M{x} 78 h30 l-18 32 h-30 Z", OURO, 0) for x in range(62, 410, 58))
    return moveis.mesa_provas(caixa(38, 76, 384, 36, 4, VINHO, 0) + listra + "".join(carimbo(x, 128, 15, MENTA_ESC, g) for x, g in ((110, -12), (350, 10))), moveis.tons_de(AZUL_ESC), "reta", None, CINZA_ESC)

def bambolina(): return moveis.bambolina((VINHO_CLARO, ROXO, "#F05F8C", ROXO))   # é festa até meia-noite

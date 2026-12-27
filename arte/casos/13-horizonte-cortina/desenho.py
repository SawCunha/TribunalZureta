"""Desenhos do caso 13. O texto está em docs/casos/13-horizonte-cortina/."""
from traco import *
from pecas import *
import moveis

CORES = "#4C94C4", "#C9713F"   # parede e destaque
MOVIMENTOS = ("pulsa", "pendula", "atravessa")   # testemunha, objeto e trajeto da pecinha
ABERTURA = ((405, 270, 2.3), "objeto", (1650, 280, 2.3), "testemunha")   # por onde a câmera passa: (x, y, zoom) no tribunal, ou uma peça
ABERTURA_DO_RECURSO = ((1270, 300, 2.6), "objeto", "juiz")


def testemunha():        # posa atrás do estacionamento, com o pedido de cachê em laranja
    raios = "".join(girar(forma("M182 66 L200 12 L218 66 Z", OURO), g, 200, 226) for g in (-72, -48, -24, 0, 24, 48, 72))
    return (raios + forma("M62 296 Q56 92 200 88 Q344 92 338 296 Z", OURO_ESC) + forma("M80 250 Q86 112 200 106 Q314 112 320 250 Z", OURO, 0) + linha("M66 270 H334", 9, ROSA) + oculos(200, 176, 42, 52) + sorriso(206, 236, 30, 24)
        + "".join(forma(f"M{x} 318 L{x + 18} 284 H{x + 74} L{x + 92} 318 Z", cor, 7) + forma(f"M{x + 20} 314 L{x + 28} 294 H{x + 64} L{x + 72} 314 Z", CREME, 0) for x, cor in ((40, ROSA), (152, MENTA)))
        + caixa(22, 316, 356, 74, 6, CINZA) + "".join(forma(f"M{x} 340 h30 l-16 30 h-30 Z", OURO, 0) for x in range(60, 260, 58))
        + girar(papel(286, 262, 84, 112, 3, "#FFD9A0") + circ(346, 350, 17, OURO, 6) + circ(346, 350, 6, OURO_ESC, 0), 7, 328, 318))


def objeto():           # bege, onde devia haver horizonte; pela fresta, uma linha azul um pouco trêmula
    pregas = "".join(forma(f"M{52 + k * 50} 70 H{102 + k * 50} V{346 - k % 2 * 8} Q{77 + k * 50} {366 - k % 2 * 8} {52 + k * 50} {346 - k % 2 * 8} Z", CREME_ESC if k % 2 else "#E8CFA3", 7) for k in range(6))
    return (forma("M52 74 H352 V350 H52 Z", CREME) + pregas + forma("M206 90 Q214 230 262 354 H146 Q198 230 206 90 Z", "#FFE3B0", 8) + linha("M182 284 q9 -8 16 0 q9 8 16 -1 q8 -7 18 1", 9, AZUL_ESC)
        + caixa(22, 46, 356, 22, 11, OURO) + circ(24, 57, 20, OURO) + circ(376, 57, 20, OURO) + "".join(circ(76 + k * 50, 66, 13, OURO_ESC, 6) for k in range(6)))


def cenario(t):          # cinco da tarde no mirante: quarenta turistas, uma cortina bege e um navio perdido
    bege, bege2 = "#E2C595", "#CDAC79"
    s = fundo(t.a) + varios(f(f"M{x} 122 H{x + 80} V600 Q{x + 40} 628 {x} 600 Z", bege if k % 2 else bege2) for k, x in enumerate(range(0, W, 80))) + r(0, 112, W, 22, t.d) + varios(c(x, 132, 13, t.c2) for x in range(40, W, 80)) + r(0, 545, W, 22, t.c2, 6) + varios(r(x, 560, 14, 200, t.c2) for x in range(30, W, 110)) + r(0, 740, W, 340, t.c2)
    camera = lambda x, y: r(x - 24, y - 16, 48, 34, t.c2, 6) + r(x - 10, y - 24, 20, 10, t.c2, 3) + c(x, y + 1, 11, t.b2) + c(x, y + 1, 5, t.c2)
    turista = lambda x, y, pele, roupa, chapeu: gente(x, y, .95, pele, roupa, f("M-28 -52 Q-26 -84 0 -84 Q26 -84 28 -52 Z", chapeu) + r(-46, -58, 92, 12, chapeu, 6)) + camera(x, y - 34)
    grupo_ = varios(turista(*p) for p in ((222, 290, "#E9B58E", t.d, CREME), (330, 276, "#8A5A3C", CREME, t.d), (438, 292, "#F0C9A4", t.b2, CREME), (546, 278, "#B97F56", t.d, t.b2)))
    # espiar com um olho é meia-entrada; com os dois, inteira
    olho_ = lambda x, y: f(f"M{x - 24} {y} Q{x} {y - 24} {x + 24} {y} Q{x} {y + 24} {x - 24} {y} Z", CREME) + c(x, y, 9, t.c2)
    tabela = r(606, 146, 148, 128, t.c2, 8) + olho_(640, 180) + c(722, 180, 13, OURO) + olho_(634, 238) + olho_(684, 238) + c(722, 230, 13, OURO) + c(734, 246, 13, OURO)
    fresta = f("M690 300 Q672 400 648 560 H728 Q706 400 690 300 Z", mistura(t.a, CREME, .5)) + l("M676 402 q8 -5 14 0 q7 5 14 -1", t.a, 6) + gente(644, 452, .95, "#B97F56", t.c2, f("M-30 -40 Q-32 -74 0 -74 Q30 -74 30 -46 Z", t.d))
    guia = gente(1232, 330, 1.1, "#E9B58E", MENTA_ESC, f("M-31 -44 Q-30 -76 0 -76 Q30 -76 31 -44 Q0 -56 -31 -44 Z", t.d) + l("M-14 -40 h8 M6 -40 h8", t.c2, 5) + l("M-12 -26 Q0 -14 12 -26", t.c2, 5) + l("M44 30 Q70 10 62 -40", MENTA_ESC, 14)) + l("M1300 296 V146", t.c2, 8) + f("M1300 146 H1372 L1354 168 L1372 190 H1300 Z", t.d)
    # rasgou a cortina procurando a linha do horizonte e continua buzinando
    navio = f("M1476 366 L1512 200 L1560 230 L1612 172 L1660 214 L1722 180 L1760 366 Z", "#A98C5E") + f("M1484 270 H1760 V366 H1540 Q1496 330 1484 270 Z", t.c2) + r(1560, 222, 180, 48, CREME, 6) + varios(c(x, 246, 10, t.a) for x in (1590, 1630, 1670, 1710)) + r(1620, 172, 40, 52, t.d, 4) + c(1536, 304, 12, CREME) + varios(l(d, CREME, 9) for d in ("M1590 176 Q1566 186 1572 212", "M1690 176 Q1714 186 1708 208", "M1684 152 Q1740 160 1736 210"))
    return s + grupo_ + tabela + fresta + guia + navio


vida = ave


def bancada():                # um olho só, porque é meia-entrada
    bege, bege2 = "#E8CFA3", CREME_ESC
    fresta = forma("M-54 4 Q0 -52 54 4 Q0 56 -54 4 Z", BRANCO, 8) + circ(0, 4, 24, AZUL, 7) + circ(0, 4, 10, TINTA, 0) + "".join(forma(f"M{s * 34} -72 Q{s * 20} -20 {s * 42} 4 Q{s * 26} 40 {s * 36} 71 Q{s * 66} 52 {s * 78} 16 Q{s * 82} -36 {s * 34} -72 Z", bege, 7) + linha(f"M{s * 54} -46 Q{s * 46} 0 {s * 56} 44", 5, bege2) for s in (-1, 1))
    camera = caixa(-60, -36, 120, 84, 14, CINZA_ESC, 8) + caixa(-26, -54, 52, 24, 6, CINZA, 7) + circ(0, 6, 31, CINZA_CLARO, 8) + circ(0, 6, 16, AZUL_ESC, 6) + circ(42, -20, 7, ROSA, 5) + linha("M50 -62 L62 -76 M62 -50 L78 -54", 7, CREME)
    bilhete = girar(forma("M-64 -34 H64 V-12 A12 12 0 0 0 64 12 V34 H-64 V12 A12 12 0 0 0 -64 -12 Z", OURO, 8) + forma("M-42 0 Q-18 -26 6 0 Q-18 26 -42 0 Z", CREME, 6) + circ(-18, 0, 8, TINTA, 0) + linha("M28 -24 V-14 M28 -4 V4 M28 14 V24", 5) + circ(46, 0, 7, CARMIM, 0), -10, 0, 0)
    cafe = caixa(84, 28, 42, 42, 8, CREME, 7) + linha("M126 38 Q144 48 126 58", 7) + linha("M98 20 q-6 -6 0 -12 M112 20 q-6 -6 0 -12", 5, CREME) + "".join(brilho(158 + k * 20, 52, 11, OURO, 3) for k in range(5))
    return moveis.bancada(fresta, (camera, bilhete), cafe, fundo=AZUL_ESC)

def palanque():               # o estacionamento atrás do qual ele agora se põe
    carro = lambda x, cor: caixa(x, 140, 90, 34, 9, cor, 7) + forma(f"M{x + 14} 140 L{x + 26} 114 H{x + 64} L{x + 76} 140 Z", CREME, 7) + circ(x + 22, 176, 11, TINTA, 0) + circ(x + 68, 176, 11, TINTA, 0)
    return moveis.palanque(caixa(68, 92, 304, 92, 6, TINTA, 0) + carro(90, ROSA) + carro(258, MENTA) + caixa(202, 84, 34, 108, 0, CINZA_ESC, 7) + "".join(forma(f"M{x} 214 h30 l-18 34 h-30 Z", OURO, 0) for x in range(92, 360, 56)) + forma("M209 116 H229 V146 H242 L219 172 L196 146 H209 Z", OURO, 6), (CINZA, CINZA_CLARO, CINZA_ESC, BRANCO))

def mesa_provas():            # sobrou pano
    bege, bege2 = "#E8CFA3", CREME_ESC
    return moveis.mesa_provas("".join(caixa(x, 72, 25, 62, 0, bege2, 0) for x in range(42, 420, 50)) + linha("M36 132 H424", 5, "#B08D58") + "".join(circ(x, 78, 9, OURO, 6) for x in range(55, 430, 50)), (bege, OURO, "", CREME), "ondas", None, MADEIRA)

def bambolina(): return moveis.bambolina(("#E8CFA3", CREME_ESC))

"""Desenhos do caso 18. O texto está em docs/casos/18-eco-opiniao/."""
from traco import *
from pecas import *
import moveis

CORES = "#7D7FC0", "#F5B25E"   # parede e destaque
MOVIMENTOS = ("respira", "pulsa", "atravessa")   # testemunha, objeto e trajeto da pecinha
ABERTURA = ("objeto", (675, 390, 2.8), (1455, 255, 2.1), "testemunha")   # por onde a câmera passa: (x, y, zoom) no tribunal, ou uma peça
ABERTURA_DO_RECURSO = ((370, 250, 2.2), "testemunha", "juiz")


def testemunha():          # sem voz, trouxe a resposta em pedra, uma semana depois
    return (forma("M22 388 L118 178 L160 232 L210 60 L300 212 L322 184 L384 388 Z", ROXO) + forma("M210 60 L300 212 L322 184 L384 388 H258 Q290 270 210 60 Z", "#6E2C60", 0) + forma("M176 176 L210 60 L268 158 L244 178 L222 152 L200 184 Z", BRANCO, 8)
        + olho(168, 270, 32, .3, .5, ROXO, .56) + olho(244, 270, 32, .3, .5, ROXO, .56) + elip(206, 338, 24, 18, CARMIM_ESC, 7) + linha("M22 388 L118 178 L160 232 L210 60 L300 212 L322 184 L384 388 Z")
        + linha("M210 58 V12", 7) + forma("M212 12 L256 26 L212 40 Z", ROSA, 6) + girar(forma("M296 262 L372 256 L390 276 L386 372 L300 378 L286 350 Z", CINZA_CLARO, 8) + linha("M308 286 H366 M308 306 H352 M308 326 H370 M308 346 H338", 6, CINZA_ESC), 5, 338, 318)
        + "".join(forma(f"M{x} 390 L{x + 20} 340 L{x + 40} 390 Z", MENTA_ESC, 7) for x in (44, 84, 236)))


def objeto():           # eco preso: a mesma opinião, três vezes
    return (forma("M162 96 V146 Q92 184 92 254 V350 Q92 386 128 386 H272 Q308 386 308 350 V254 Q308 184 238 146 V96 Z", "#A9DDB8") + linha("M116 262 V340", 10, BRANCO) + caixa(152, 78, 96, 28, 9, "#6FBF95") + forma("M166 78 L172 28 H228 L234 78 Z", MADEIRA_CLARA)
        + "".join(forma(f"M{200 - w} {y} Q{200 - w} {y - h} {200 - w + h} {y - h} H{200 + w - h} Q{200 + w} {y - h} {200 + w} {y} Q{200 + w} {y + h} {200 + w - h} {y + h} H{200 - w + h + 14} L{200 - w - 2} {y + h + 14} L{200 - w + 6} {y + h - 6} Q{200 - w} {y + h - 8} {200 - w} {y} Z", cor, 7)
                  + "".join(circ(200 + d * w * .42, y, w * .09, TINTA, 0) for d in (-1, 0, 1)) for w, y, h, cor in ((60, 206, 22, CREME), (60, 270, 22, CREME), (60, 334, 22, CREME)))
        + linha("M54 180 Q34 206 54 232 M26 160 Q-4 206 26 252 M346 180 Q366 206 346 232 M374 160 Q404 206 374 252", 9, CREME))


def cenario(t):             # sem eco: o turista grita e nada volta; no almoço, todos têm a mesma opinião
    pinheiro = lambda x, y, s: varios(f(f"M{x} {y - 200 * s + k * 50 * s:.0f} L{x + (34 + k * 16) * s:.0f} {y - 120 * s + k * 50 * s:.0f} H{x - (34 + k * 16) * s:.0f} Z", t.c2) for k in range(3)) + r(x - 9, y - 24, 18, 40, t.c2)
    balao = lambda x, y: f(f"M{x - 36} {y - 24} H{x + 36} Q{x + 48} {y - 24} {x + 48} {y - 12} V{y + 12} Q{x + 48} {y + 24} {x + 36} {y + 24} H{x + 8} L{x - 4} {y + 42} L{x - 10} {y + 24} H{x - 36} Q{x - 48} {y + 24} {x - 48} {y + 12} V{y - 12} Q{x - 48} {y - 24} {x - 36} {y - 24} Z", CREME) + varios(c(x + d, y, 7, t.c2) for d in (-22, 0, 22))
    olhar = l("M-16 -44 h7 M9 -44 h7", TINTA, 5)
    dentista = gente(1218, 288, .92, "#E9B58E", BRANCO, olhar + r(-24, -36, 48, 24, "#9FD8E8", 8) + c(0, -66, 12, CINZA_CLARO))
    goleiro = gente(1328, 288, .92, "#8A5A3C", t.d, olhar + l("M-8 -24 H8", TINTA, 5) + r(-30, -68, 60, 14, MENTA_ESC, 5) + r(-62, 14, 32, 38, MENTA_ESC, 9) + r(30, 14, 32, 38, MENTA_ESC, 9))
    cadeira = r(1408, 226, 12, 200, t.c2) + r(1476, 226, 12, 200, t.c2) + varios(r(1408, y, 80, 13, t.c2, 5) for y in (228, 256, 284))
    cunhado = gente(1568, 288, .92, "#F0C9A4", ROSA, olhar + f("M-14 -26 Q0 -34 14 -26 L10 -20 Q0 -26 -10 -20 Z", TINTA) + e(0, -16, 7, 5, CARMIM_ESC) + f("M-31 -44 Q-30 -74 0 -72 Q30 -74 31 -44 Q0 -60 -31 -44 Z", MADEIRA_ESC)) + r(1614, 270, 26, 56, "#6FBF95", 8) + r(1621, 248, 12, 26, "#6FBF95", 3)
    bebe = gente(1692, 300, .74, "#E9B58E", CREME, olhar + e(0, -24, 9, 7, ROSA) + l("M-2 -70 Q12 -84 6 -94", MADEIRA_ESC, 5))
    mesa = r(1166, 330, 580, 24, CREME, 8) + r(1180, 352, 552, 420, t.d) + varios(r(x, 352, 30, 420, CREME) for x in range(1196, 1720, 68)) + e(1330, 330, 52, 15, t.c2) + f("M1286 324 Q1330 278 1374 324 Z", BRANCO) + e(1470, 330, 46, 13, t.c2) + f("M1432 324 Q1470 290 1508 324 Z", "#E3B45E")
    turista = gente(676, 398, 1.1, "#B97F56", t.d, f("M-30 -50 Q-28 -84 0 -84 Q28 -84 30 -50 Z", CREME) + r(-46, -56, 92, 11, CREME, 5) + l("M-16 -40 h7 M9 -40 h7", TINTA, 5) + e(0, -22, 11, 13, CARMIM_ESC) + r(-58, 4, 20, 50, MENTA_ESC, 7))
    grito = l("M628 332 L600 314 M622 360 H590 M628 386 L602 400", CREME, 8)
    return fundo(t.b2) + e(420, 150, 120, 26, CREME) + e(490, 130, 70, 34, CREME) + f("M0 420 L220 200 L400 420 L600 150 L820 420 L1060 220 L1300 440 L1540 240 L1920 460 V1080 H0 Z", t.b) + f("M600 150 L672 238 L632 228 L600 262 L566 226 L540 230 Z M220 200 L290 286 L240 276 L212 300 L158 262 Z M1540 240 L1626 290 L1572 288 L1540 318 L1504 280 L1486 286 Z", CREME) \
        + f("M0 560 L300 380 L560 500 L800 420 L1100 520 L1400 400 L1680 500 L1920 420 V1080 H0 Z", t.a) + f("M0 700 Q500 600 960 690 Q1420 600 1920 700 V1080 H0 Z", t.c) + pinheiro(200, 560, 1.1) + pinheiro(1720, 640, 1) + turista + grito + cadeira + dentista + goleiro + cunhado + bebe + varios(balao(x, 168) for x in (1218, 1328, 1568, 1688)) + mesa


def vida(t):
    return f("M10 24 Q10 12 22 12 H74 Q86 12 86 24 V52 Q86 64 74 64 H42 L22 82 L26 64 H22 Q10 64 10 52 Z", t.b2) + c(32, 38, 6, t.c2) + c(48, 38, 6, t.c2) + c(64, 38, 6, t.c2)


_balao = lambda cor=CREME: forma("M-46 -34 H46 Q62 -34 62 -18 V16 Q62 32 46 32 H4 L-20 58 L-18 32 H-46 Q-62 32 -62 16 V-18 Q-62 -34 -46 -34 Z", cor, 8) + "".join(circ(x, -1, 8, TINTA, 0) for x in (-26, 0, 26))
_garrafa = lambda e_: por(forma("M-10 -44 H10 V-24 Q30 -14 30 8 V44 Q30 54 20 54 H-20 Q-30 54 -30 44 V8 Q-30 -14 -10 -24 Z", "#6FBF95", 7 / e_) + caixa(-13, -58, 26, 16, 3, MADEIRA_CLARA, 6 / e_) + caixa(-22, 6, 44, 28, 4, CREME, 0) + "".join(circ(x, 20, 4, TINTA, 0) for x in (-11, 0, 11)), 0, 0, e_)

def bancada():                # a mesma opinião dos dois lados
    monte = forma("M-60 52 L-22 -22 L-6 2 L18 -44 L60 52 Z", ROXO, 8) + forma("M18 -44 L34 -8 L20 -2 L10 -12 L2 -8 Z", BRANCO, 6) + linha("M-34 -40 Q-44 -56 -30 -70 M-50 -30 Q-70 -54 -48 -78", 7, OURO) + linha("M48 -52 Q58 -40 50 -26", 7, OURO) + olhos(0, 28, 8, 11, 0, .4) + linha("M-7 44 H7", 5)
    return moveis.bancada(monte, (_balao(), _balao()), "".join(por(_garrafa(.52), x, 40) for x in (106, 142, 178, 214)), fundo="#3F4290")

def palanque():               # a resposta da montanha, gravada em pedra
    pedra = forma("M92 92 L336 86 L358 118 L350 236 L324 256 L108 258 L84 226 Z", CINZA_CLARO, 8) + linha("M126 124 H306 M126 154 H270 M126 184 H314 M126 214 H232", 8, CINZA_ESC) + linha("M336 86 L322 112 L332 130 M108 258 L118 240", 5, CINZA_ESC)
    mato = "".join(forma(f"M{x} 262 L{x + 10} {y} L{x + 20} 262 Z", MENTA_ESC, 5) for x, y in ((66, 226), (82, 238), (340, 230), (354, 240)))
    return moveis.palanque(pedra + mato, ("#6E6A8C", CINZA, "#4B4870", CINZA_CLARO))

def mesa_provas():            # estoque: todas dizem a mesma coisa
    return moveis.mesa_provas("".join(por(_garrafa(.6), x, 107) for x in (70, 134, 198, 262, 326, 390)), ("#C4783C", OURO, "", CREME), "reta", None)

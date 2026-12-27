"""Desenhos do caso 15. O texto está em docs/casos/15-corrida-sombra/."""
from traco import *
from pecas import *
import moveis

CORES = "#E09A62", "#D9485F"   # parede e destaque
MOVIMENTOS = ("danca", "pula", "cai")   # testemunha, objeto e trajeto da pecinha
ABERTURA = ("testemunha", (345, 360, 2.2), (678, 260, 2.7), "objeto")   # por onde a câmera passa: (x, y, zoom) no tribunal, ou uma peça
ABERTURA_DO_RECURSO = ((1629, 200, 2.8), "objeto", "juiz")
PALPEBRA_DA_TESTEMUNHA = OURO
PALPEBRA_DO_OBJETO = "#5A3252"


def testemunha():             # juiz de chegada: cartazes no corpo, cordão sem apito e suor alheio
    cartaz = lambda x, y, w, h, g, cor, dentro: girar(caixa(x, y, w, h, 4, cor, 6) + dentro, g, x + w / 2, y + h / 2)
    ouro = circ(196, 330, 15, "none", 14) + f'<circle cx="196" cy="330" r="15" fill="none" stroke="{OURO}" stroke-width="6"/>' + forma("M188 312 L196 300 L204 312 L196 320 Z", AZUL, 4)
    return (caixa(166, 120, 68, 270, 8, CINZA) + linha("M182 146 V380", 7, CINZA_CLARO) + forma("M130 124 L108 54 H292 L270 124 Z", OURO) + forma("M94 56 Q200 -8 306 56 Z", CINZA_ESC) + caixa(120, 116, 160, 24, 8, CINZA_ESC)
        + olhos(200, 86, 24, 32, -.5, .2) + linha("M184 158 H216", 8) + linha("M168 176 Q200 246 232 176", 8, ROSA) + f'<circle cx="200" cy="220" r="9" fill="none" stroke="{TINTA}" stroke-width="6"/>'
        + cartaz(148, 250, 62, 40, -6, MENTA, linha("M160 264 H198 M160 276 H184", 5, CREME)) + cartaz(160, 296, 74, 60, 4, CREME, ouro)
        + linha("M166 210 Q118 220 104 188", 13) + circ(100, 182, 13, CREME, 7) + linha("M234 226 Q280 238 292 262", 13) + papel(262, 256, 92, 116, 4, CREME, 8)
        + gota(262, 176, .8) + gota(140, 236, .7) + gota(250, 214, .6) + caixa(140, 374, 120, 16, 6, CINZA_ESC))


def objeto():             # ouro para o corredor; para a sombra, participação e chão
    s = "M40 268 Q28 200 50 128 Q84 150 128 122 L214 196 Q258 226 322 230 Q366 236 366 268 Z"
    return (por(forma(s, "#3A1A34", 0), 0, 562, 1).replace("translate(0 562) rotate(0) scale(1)", "translate(0 450) scale(1 -.6)") + linha("M236 344 L250 362 M272 344 L258 362", 7, CINZA) + circ(254, 372, 15, CINZA_CLARO, 6) + olhos(176, 330, 21, 26, .3, -.7) + linha("M160 366 Q178 354 200 364", 7, CREME)
        + forma(s, ROSA) + forma("M50 128 Q84 150 128 122 L148 140 Q96 180 46 164 Z", CREME, 7) + linha("M146 158 L172 136 M170 180 L196 158 M194 200 L220 178", 8, CREME) + linha("M92 250 Q160 256 220 214", 10, OURO) + caixa(28, 256, 346, 30, 14, CREME)
        + forma("M250 12 H284 L318 98 L292 112 Z", AZUL_ESC, 7) + forma("M364 12 H330 L296 98 L322 112 Z", MENTA, 7) + circ(307, 138, 42, OURO) + circ(307, 138, 28, OURO_ESC, 0) + brilho(307, 138, 22, CREME, 5))


def cenario(t):          # oito da manhã: chegada debaixo do toldo, e metade do placar sumiu
    ceu = mistura(t.b2, CREME, .3)
    faixa = varios(r(480 + k % 32 * 30, 116 + k // 32 * 28, 30, 28, t.c2 if (k + k // 32) % 2 else CREME) for k in range(64))
    torcedor = lambda x, y, k: c(x, y, 22, ("#E9B58E", "#8A5A3C", "#F0C9A4", "#B97F56")[k % 4]) + r(x - 27, y + 18, 54, 60, (t.d, CREME, t.dm, t.c)[(k * 3 + y) % 4], 18)
    torcida = varios(torcedor(x + (y // 60 % 2) * 30, y, x // 60 + y // 70) for y in (300, 356, 420) for x in range(200, 600, 60)) + varios(torcedor(x + (y // 60 % 2) * 30, y, x // 60 + y // 60) for y in (300, 356, 420) for x in range(1440, 1760, 60))
    corredor = lambda x, y, cor, s: grupo(c(12, -40, 13, cor) + l("M8 -22 L-4 8 L18 22 L10 46 M-4 8 L-24 14 L-38 34 M8 -18 L-18 -14 L-28 2 M8 -18 L28 -4 L42 -16", cor, 12), x, y, s)
    tracejado = varios(l(d, t.dm, 5) for d in ("M690 228 a15 15 0 0 1 24 -6", "M722 240 a15 15 0 0 1 -14 12", "M706 262 L698 276", "M694 288 L712 298", "M716 306 L712 322", "M686 290 L672 294", "M700 266 L682 270"))
    placar = r(594, 186, 166, 160, t.c2, 10) + r(606, 198, 68, 136, t.c, 5) + r(682, 198, 66, 136, t.c, 5) + corredor(638, 272, OURO, .9) + tracejado + r(632, 346, 14, 420, t.c2) + r(708, 346, 14, 420, t.c2)
    # o toldo já estava lá
    toldo = r(1186, 214, 12, 550, t.c2) + r(1420, 214, 12, 550, t.c2) + r(1200, 236, 220, 330, mistura(t.a, CREME, .4)) + grupo(r(-34, -26, 68, 44, t.d, 8) + r(-26, -18, 22, 18, CREME, 3) + r(4, -18, 22, 18, CREME, 3) + c(-18, 20, 9, t.c2) + c(18, 20, 9, t.c2), 1310, 300) + varios(f(f"M{x} 190 H{x + 46} V236 A23 20 0 0 1 {x} 236 Z", t.d if k % 2 else CREME) for k, x in enumerate(range(1172, 1448, 46))) + r(1168, 178, 284, 18, t.c2, 6)
    cabine = r(1520, 124, 220, 128, t.c2, 10) + r(1534, 138, 192, 84, mistura(t.a, CREME, .4), 5) + gente(1600, 200, .8, "#F0C9A4", t.d, l("M-32 -44 A32 32 0 0 1 32 -44", TINTA, 8) + r(-40, -52, 14, 24, TINTA, 6) + r(26, -52, 14, 24, TINTA, 6) + e(0, -26, 9, 9, CARMIM_ESC) + l("M-28 -28 Q-22 -16 -8 -18", TINTA, 4)) + r(1520, 222, 220, 30, t.d, 6) + l("M1668 156 q10 12 0 24 M1688 148 q18 20 0 40", t.c2, 7)
    return fundo(ceu) + c(320, 200, 62, t.d) + varios(predio(x, y, w, t.b2, ceu, n) for x, y, w, n in ((190, 210, 170, 3), (420, 170, 180, 3), (1130, 150, 190, 3), (1400, 200, 160, 2))) + r(0, 450, W, 630, t.c) + torcida + r(170, 456, 430, 60, t.dm) + r(1430, 456, 330, 60, t.dm) + r(468, 106, 18, 660, t.c2) + r(1434, 106, 18, 660, t.c2) + faixa + placar + cabine + toldo \
        + r(0, 745, W, 335, t.c2) + varios(l(f"M{960 + d} 745 L{960 + d * 3} 1080", t.b2, 8) for d in (-400, -200, 0, 200, 400))


vida = confete


def bancada():                # quem corre e quem é arrastada
    corredor = lambda cor, t: circ(14, -46, 13, cor, 0) + linha("M10 -28 L-2 2 L20 14 L12 36 M-2 2 L-22 8 L-36 26 M10 -24 L-16 -20 L-26 -4 M10 -24 L30 -10 L44 -22", t, cor)
    dupla = '<g transform="translate(0 34) scale(.86 -.52)">' + corredor("#3A1A34", 14) + "</g>" + por(circ(14, -46, 18, TINTA, 0) + corredor(TINTA, 22) + corredor(OURO, 11), 0, -16, .86)
    medalha = forma("M-34 -78 H-8 L14 -14 L-10 -4 Z", AZUL_ESC, 7) + forma("M34 -78 H8 L-14 -14 L10 -4 Z", ROSA, 7) + circ(0, 24, 42, OURO, 8) + circ(0, 24, 27, OURO_ESC, 0) + brilho(0, 24, 22, CREME, 5)
    cronometro = caixa(-10, -78, 20, 24, 5, CINZA, 7) + girar(caixa(-8, -74, 16, 20, 4, CINZA, 6), 40, 0, 8) + circ(0, 10, 54, CINZA_CLARO, 8) + circ(0, 10, 40, CREME, 6) + forma("M0 10 V-22 A32 32 0 0 1 28 26 Z", ROSA, 0) + linha("M0 10 V-18", 7) + circ(0, 10, 6, TINTA, 0)
    trofeu = forma("M134 8 H186 Q186 46 160 50 Q134 46 134 8 Z", OURO, 7) + linha("M134 16 Q112 16 118 30 Q124 40 138 38 M186 16 Q208 16 202 30 Q196 40 182 38", 7) + linha("M160 50 V62", 11) + caixa(136, 56, 48, 14, 4, MADEIRA, 6)
    return moveis.bancada(dupla, (medalha, cronometro), trofeu, fundo="#B8465A")

def palanque():               # pódio de um lugar só; a prata está no chão
    return moveis.palanque(caixa(70, 188, 100, 76, 4, CREME_ESC, 7) + caixa(270, 206, 100, 58, 4, CREME_ESC, 7) + caixa(166, 122, 108, 142, 4, CREME, 8) + brilho(220, 186, 34, OURO, 7) + "".join(circ(x, y, 8, cor, 0) for x, y, cor in ((92, 108, OURO), (132, 142, MENTA), (306, 112, OURO), (346, 146, MENTA), (300, 170, CREME), (94, 156, CREME))) + linha("M200 100 L190 84 M240 100 L250 84 M220 96 V80", 7, CREME), moveis.tons_de("#C4405A"))

def mesa_provas():            # bandeirada
    return moveis.mesa_provas("".join(caixa(40 + k * 38, 72 + n * 22, 38, 22, 0, TINTA, 0) for n in range(3) for k in range(10) if (k + n) % 2), (CREME, ROSA, "", CREME), "ondas", None, CINZA_ESC)

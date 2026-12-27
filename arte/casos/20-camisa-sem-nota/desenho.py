"""Desenhos do caso 20. O texto está em docs/casos/20-camisa-sem-nota/."""
from traco import *
from pecas import *
import moveis

CORES = "#86B45F", "#F0A93E"   # parede e destaque
MOVIMENTOS = ("pendula", "respira", "atravessa")   # testemunha, objeto e trajeto da pecinha
ABERTURA = ((690, 400, 2.6), "testemunha", (1410, 285, 2.2), "objeto")   # por onde a câmera passa: (x, y, zoom) no tribunal, ou uma peça
ABERTURA_DO_RECURSO = ((330, 230, 2.2), "testemunha", "juiz")
PALPEBRA_DA_TESTEMUNHA = CREME_ESC


def testemunha():        # de plantão, com o corvo que é cliente e o depoimento na etiqueta (não torcer)
    palha = "#F2C45A"
    return (caixa(186, 250, 28, 138, 6, MADEIRA) + caixa(28, 282, 344, 24, 10, MADEIRA) + "".join(linha(f"M{x} 300 L{x + d} {y}", 8, palha) for x, d, y in ((44, -18, 330), (48, 0, 338), (52, 16, 332), (352, -16, 332), (356, 0, 338), (360, 18, 330)))
        + forma("M76 270 H324 V322 H276 V388 H124 V322 H76 Z", CARMIM) + linha("M148 274 V384 M200 274 V384 M252 274 V384 M128 338 H272 M80 298 H320", 6, ROSA) + caixa(218, 332, 44, 40, 4, MENTA, 6)
        + girar(linha("M348 306 V318", 5) + caixa(304, 318, 84, 66, 6, CREME, 7) + forma("M322 342 Q334 332 346 344 Q358 356 370 344 V360 Q358 370 346 358 Q334 348 322 358 Z", AZUL, 4) + linha("M320 372 L372 330", 7, ROSA), 5, 346, 340) + circ(200, 186, 84, CREME_ESC) + "".join(linha(f"M{x} 252 L{x + d} 280", 8, palha) for x, d in ((160, -12), (180, -4), (200, 0), (220, 4), (240, 12)))
        + circ(166, 184, 25, OURO_ESC, 7) + linha("M157 175 L175 193 M175 175 L157 193", 6) + olho(234, 184, 26, -.6, 0) + linha("M150 228 Q200 254 250 226 M170 226 V244 M200 232 V252 M230 226 V244", 7) + forma("M192 200 L210 200 L201 216 Z", OURO_ESC, 6)
        + elip(200, 128, 134, 24, palha) + forma("M132 124 Q140 50 200 44 Q260 50 268 124 Q200 144 132 124 Z", palha) + linha("M136 112 Q200 132 264 112", 14, CARMIM)
        + forma("M252 74 Q254 32 296 34 Q318 36 318 54 L340 62 L316 70 Q310 100 270 102 L234 112 Z", TINTA) + circ(300, 54, 7, CREME, 0))


def objeto():            # colhida madura: mangas compridas, cinco botões, raiz na barra e nenhuma nota
    folha = lambda x, y, g: girar(forma(f"M{x} {y} Q{x + 34} {y - 34} {x + 74} {y - 8} Q{x + 40} {y + 28} {x} {y} Z", "#58B368", 7), g, x, y)
    raiz = "M150 300 Q146 326 126 336 M150 300 Q156 330 148 352 M178 300 Q176 340 190 366 M206 300 Q210 334 200 350 M206 300 Q220 330 240 340 M238 300 Q240 326 262 356 M238 300 Q254 318 276 318"
    manga = lambda s: grupo(forma("M52 38 Q100 48 118 92 L150 262 L108 274 L74 150 Z", CREME) + forma("M150 262 L108 274 L113 296 L155 284 Z", BRANCO, 7) + circ(140, 278, 5, OURO, 4), 200, 0, 1, 0, s)
    return (linha(raiz, 15) + linha(raiz, 6, "#A9713A") + manga(1) + manga(-1) + forma("M150 38 L250 38 L282 70 L286 304 H114 L118 70 Z", CREME) + forma("M150 38 L200 92 L250 38 L264 56 L222 120 L200 92 L178 120 L136 56 Z", BRANCO, 7)
        + linha("M200 100 V300", 6) + "".join(circ(200, y, 8, OURO, 5) for y in (126, 164, 202, 240, 278)) + caixa(224, 146, 44, 48, 6, MENTA, 6) + folha(270, 58, -34) + folha(130, 58, 214)
        + "".join(elip(x, y, 12, 9, "#6E4420", 5) for x, y in ((128, 340), (192, 366), (262, 356))) + circ(330, 366, 17, OURO_ESC, 7) + "".join(circ(330 + a, 366 + b, 2.5, TINTA, 0) for a in (-5, 5) for b in (-5, 5)))


def cenario(t):            # horta de fundo de quintal, entre a alface e o tanque: seis covas em fila
    cerca = varios(f(f"M{x} 460 V214 L{x + 26} 182 L{x + 52} 214 V460 Z", t.b2) for x in range(0, W, 76)) + r(0, 246, W, 18, CREME) + r(0, 320, W, 18, CREME)
    casa = f("M176 190 L330 92 L484 190 Z", t.d) + r(200, 186, 260, 260, CREME) + r(232, 220, 74, 66, t.c, 4) + r(264, 220, 8, 66, CREME) + r(364, 216, 66, 230, t.c2, 4)
    alface = lambda x, y, s: grupo(f("M-52 0 Q-66 -34 -38 -44 Q-30 -70 0 -62 Q30 -70 38 -44 Q66 -34 52 0 Q0 18 -52 0 Z", "#6CC05A") + f("M-30 0 Q-38 -26 -16 -34 Q0 -48 16 -34 Q38 -26 30 0 Q0 12 -30 0 Z", "#A5DC7C"), x, y, s)
    tanque = r(500, 262, 108, 96, CINZA_CLARO, 8) + r(490, 250, 128, 20, CINZA, 6) + varios(l(f"M{x} 284 V346", CINZA, 6) for x in (526, 554, 582)) + l("M554 250 V214 H578 V226", CINZA_ESC, 9)
    # cobrou imposto de roupa e de planta, e revistou o bolso
    fiscal = gente(690, 396, 1.15, "#E9B58E", AZUL_ESC, f("M-34 -50 Q-34 -80 0 -80 Q34 -80 34 -50 Z", t.c2) + r(-38, -56, 82, 11, TINTA, 5) + l("M-16 -40 h8 M8 -40 h8 M-8 -22 h16", TINTA, 5)) + f'<circle cx="752" cy="372" r="24" fill="{VIDRO}" stroke="{TINTA}" stroke-width="7"/>' + l("M740 394 L726 422", TINTA, 9)
    # de cada cova, um botão; só daqui saiu um colarinho
    cova = lambda x: e(x, 356, 42, 15, t.c2) + f(f"M{x - 36} 354 Q{x} 322 {x + 36} 354 Z", "#8A5A2C")
    placa_ = lambda x: r(x - 4, 292, 8, 46, MADEIRA_ESC) + r(x - 20, 262, 40, 36, CREME, 5) + c(x, 280, 11, t.d) + c(x - 4, 280, 2.5, TINTA) + c(x + 4, 280, 2.5, TINTA)
    xs = [1204 + k * 104 for k in range(6)]
    broto = l("M1412 340 V300", "#4F9A3C", 9) + f("M1412 330 Q1380 326 1376 304 Q1402 302 1412 330 Z M1412 330 Q1444 326 1448 304 Q1422 302 1412 330 Z", "#6CC05A") + f("M1370 236 L1392 222 L1412 244 L1432 222 L1454 236 L1440 300 H1384 Z", CREME) + f("M1392 222 L1412 250 L1432 222 L1442 232 L1420 268 L1412 256 L1404 268 L1382 232 Z", BRANCO) + c(1412, 280, 5, t.d)
    regador = f("M1636 180 H1716 L1708 244 H1644 Z", CINZA_CLARO) + l("M1640 226 L1604 178 M1594 186 L1616 168", CINZA, 11) + l("M1716 192 Q1750 200 1710 232", CINZA, 9) + l("M1650 180 Q1676 146 1702 180", CINZA, 8) + varios(l(d, AZUL, 6) for d in ("M1590 200 l-6 20", "M1604 208 l-4 22", "M1576 196 l-8 16"))
    return fundo(mistura(t.b2, CREME, .35)) + c(1230, 160, 46, t.d) + e(1420, 150, 90, 20, CREME) + f("M0 230 Q480 150 960 220 Q1440 150 1920 230 V700 H0 Z", t.b) + cerca + casa + f("M0 340 H1920 V1080 H0 Z", t.a) + f("M0 384 H1920 V1080 H0 Z", t.c) + varios(e(960, y, 1100, 13, t.c2) for y in (470, 560, 650, 740)) + tanque + varios(alface(x, y, s) for x, y, s in ((214, 392, .9), (588, 440, .8), (190, 540, 1), (1744, 540, 1))) + fiscal + varios(cova(x) for x in xs) + varios(placa_(x) for k, x in enumerate(xs) if k != 2) + broto + regador


def vida(t):
    return f("M48 48 Q18 8 8 34 Q8 58 48 52 Q20 60 26 80 Q42 88 48 54 Q54 88 70 80 Q76 60 48 52 Q88 58 88 34 Q78 8 48 48 Z", t.d) + l("M48 34 V70", t.c2, 7)


_botao = lambda x, y, r_, cor=OURO: circ(x, y, r_, cor, 7) + "".join(circ(x + a * r_ * .3, y + b * r_ * .3, r_ * .13, TINTA, 0) for a in (-1, 1) for b in (-1, 1))
_alface = forma("M-60 34 Q-80 -8 -46 -22 Q-40 -58 0 -50 Q40 -58 46 -22 Q80 -8 60 34 Q0 60 -60 34 Z", "#58B368", 8) + forma("M-36 34 Q-46 0 -20 -10 Q0 -30 20 -10 Q46 0 36 34 Q0 50 -36 34 Z", "#A5DC7C", 6) + linha("M0 40 V8 M-14 36 Q-20 20 -14 10 M14 36 Q20 20 14 10", 5, "#58B368")

def bancada():                # a semente e a colheita que ela não declara
    semente = _botao(0, 24, 44) + linha("M0 -20 V-46", 15) + linha("M0 -20 V-46", 6, "#58B368") + forma("M0 -44 Q-46 -46 -46 -76 Q-6 -78 0 -44 Z", "#58B368", 7) + forma("M0 -44 Q46 -46 46 -76 Q6 -78 0 -44 Z", "#58B368", 7)
    tesoura = linha("M-26 -66 L18 22 M26 -66 L-18 22", 22) + linha("M-26 -66 L18 22 M26 -66 L-18 22", 10, CINZA_CLARO) + "".join(f'<circle cx="{x}" cy="42" r="21" fill="none" stroke="{TINTA}" stroke-width="24"/><circle cx="{x}" cy="42" r="21" fill="none" stroke="{ROSA}" stroke-width="10"/>' for x in (-28, 28)) + circ(0, -14, 7, OURO, 5)
    # manual de costura aberto no capítulo da poda
    manual = forma("M92 64 V26 Q126 12 162 28 Q198 12 232 26 V64 Q198 52 162 66 Q126 52 92 64 Z", CREME, 7) + linha("M162 28 V64", 5) + linha("M108 36 Q126 30 146 38 M108 48 Q126 42 146 50", 4, CREME_ESC) + linha("M180 50 L206 34 M190 34 L200 52", 5, CARMIM) + forma("M206 34 Q208 22 222 24 Q220 36 206 34 Z", "#58B368", 4)
    return moveis.bancada(semente, (_alface, tesoura), manual, fundo="#7A4A24")

def palanque():               # canteiro de alface, a única coisa que ali se declarava
    return moveis.palanque(caixa(66, 84, 308, 78, 6, "#5A3418", 7) + "".join(por(_alface, x, 126, .56) for x in (112, 184, 256, 328)) + caixa(62, 168, 316, 40, 4, MADEIRA_CLARA, 7) + caixa(62, 216, 316, 40, 4, MADEIRA_CLARA, 7) + "".join(circ(x, y, 5, TINTA, 0) for x in (78, 362) for y in (188, 236)))

def mesa_provas():            # mesa de costura: cinco botões que vingaram e a casa vazia do sexto
    fita = caixa(36, 122, 388, 18, 0, OURO, 5) + "".join(linha(f"M{x} 124 V{134 if k % 2 else 130}", 4) for k, x in enumerate(range(52, 420, 20)))
    return moveis.mesa_provas(fita + "".join(_botao(x, 96, 15, cor) for x, cor in ((76, ROSA), (138, OURO), (200, AZUL), (262, OURO), (324, ROSA))) + "".join(linha(f"M{386 + 15 * math.cos(a):.1f} {96 + 15 * math.sin(a):.1f} L{386 + 15 * math.cos(a + .5):.1f} {96 + 15 * math.sin(a + .5):.1f}", 5, CREME) for a in (0, 1.05, 2.1, 3.14, 4.19, 5.24)), ("#4E8A3F", "#7DB95F", "", "#CDEBA8"), "reta", None)

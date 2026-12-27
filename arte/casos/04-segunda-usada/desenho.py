"""Desenhos do caso 4. O texto está em docs/casos/04-segunda-usada/."""
from traco import *
from pecas import *
import moveis

CORES = "#6A5B9A", "#F07A8C"   # parede e destaque
MOVIMENTOS = ("danca", "pendula", "cai")   # testemunha, objeto e trajeto da pecinha
ABERTURA = ((465, 200, 2.2), "testemunha", (1455, 240, 2.1), "objeto")   # por onde a câmera passa: (x, y, zoom) no tribunal, ou uma peça
ABERTURA_DO_RECURSO = ((675, 345, 2.9), "testemunha", "juiz")
telefone = lambda cor: forma("M-52 34 Q-46 -8 -20 -12 H20 Q46 -8 52 34 Z", cor, 8) + circ(0, 12, 15, CREME, 6) + forma("M-60 -16 Q-60 -44 0 -44 Q60 -44 60 -16 L34 -12 Q32 -26 0 -26 Q-32 -26 -34 -12 Z", cor, 8)


def testemunha():             # sexta: chegou atrasada, de óculos escuros, e a mala já está na mão
    casas = "".join(caixa(100 + k % 7 * 29, 296 + k // 7 * 30, 21, 20, 4, ROSA if k % 7 == 5 else CREME_ESC, 0) for k in range(21))
    return (linha("M46 288 V244 Q46 236 54 236 H70 Q78 236 78 244 V288", 9) + caixa(18, 288, 92, 92, 12, MENTA_ESC) + linha("M38 292 V376 M90 292 V376", 6, OURO)
        + caixa(76, 104, 250, 284, 20, CREME) + forma("M76 168 V124 Q76 104 96 104 H306 Q326 104 326 124 V168 Z", ROSA) + casas + linha("M80 258 Q56 262 60 238", 12)
        + "".join(caixa(x, 82, 18, 44, 9, CINZA_CLARO, 7) for x in (126, 192, 258)) + oculos(201, 214, 36, 44) + boca(201, 254, 32, 30)
        + forma("M176 88 L214 20 L250 88 Q212 104 176 88 Z", MENTA) + circ(214, 22, 13, OURO, 7) + linha("M196 62 L234 54", 8, CREME)
        + linha("M326 260 Q364 262 356 214", 12) + forma("M318 136 H392 L356 186 Z", AZUL) + linha("M356 186 V214", 9) + linha("M366 154 L388 112", 7) + circ(338, 134, 11, OURO, 6))


def objeto():            # dias no forro, como relógios; o da frente é uma sexta colada numa segunda
    dia = lambda x, y, cor, g: girar(linha(f"M{x + 23} {y - 12} V{y}", 5, OURO) + caixa(x, y, 46, 52, 6, CREME, 6) + caixa(x, y, 46, 17, 5, cor, 6) + linha(f"M{x + 12} {y + 30} H{x + 34} M{x + 12} {y + 41} H{x + 26}", 5, CREME_ESC), g, x + 23, y)
    segunda = caixa(144, 258, 118, 126, 8, CINZA_CLARO) + caixa(144, 258, 118, 34, 8, CINZA_ESC) + por(forma("M-9 0 H9 L6 12 H-6 Z M-6 12 H6 L13 46 L0 58 L-13 46 Z", CARMIM, 5), 236, 304) + f'<circle cx="184" cy="350" r="17" fill="none" stroke="{MADEIRA}" stroke-width="7"/>' + circ(208, 372, 4, MADEIRA, 0)
    sexta = forma("M136 246 H232 L226 300 Q210 316 196 338 Q170 330 142 334 Z", CREME, 8) + forma("M136 246 H232 L228 276 H138 Z", ROSA, 7) + forma("M226 300 Q210 316 196 338 Q194 312 226 300 Z", CREME_ESC, 7) + brilho(172, 304, 20, OURO, 5)
    return (linha("M200 60 V38 Q200 18 218 22 Q234 30 220 44", 8) + forma("M146 74 Q200 48 254 74 L344 122 L384 332 L330 352 V386 H70 V352 L16 332 L56 122 Z", MADEIRA_ESC)
        + forma("M150 82 L200 190 L250 82 L326 126 V374 H74 V126 Z", ROXO, 7) + forma("M186 160 H214 V386 H186 Z", TINTA, 0) + forma("M150 80 L190 218 L112 176 L122 144 L98 124 Z", MADEIRA, 7) + forma("M250 80 L210 218 L288 176 L278 144 L302 124 Z", MADEIRA, 7)
        + dia(86, 206, MENTA, -5) + dia(88, 294, OURO, 3) + dia(268, 204, AZUL, 6) + dia(270, 292, MENTA, -3) + girar(segunda + sexta, -4, 200, 320))


def cenario(t):         # dias usados no varal, e o anúncio: uma sexta por dois sábados
    folha = lambda x, y, cor, g: f'<g transform="rotate({g} {x} {y})">' + r(x - 46, y, 92, 116, t.b2, 8) + r(x - 46, y, 92, 34, cor, 8) + varios(r(x - 34 + k % 4 * 19, y + 48 + k // 4 * 20, 12, 12, t.c, 2) for k in range(12)) + '</g>'
    sol = lambda x, y, raio, cor: c(x, y, raio, cor) + varios(l(f"M{x + raio * 1.35 * math.cos(k * math.pi / 4):.0f} {y + raio * 1.35 * math.sin(k * math.pi / 4):.0f} L{x + raio * 1.75 * math.cos(k * math.pi / 4):.0f} {y + raio * 1.75 * math.sin(k * math.pi / 4):.0f}", cor, 6) for k in range(8))
    dia = lambda x, cor, dentro: r(x, 170, 116, 146, CREME, 10) + r(x, 170, 116, 40, cor, 10) + dentro
    taca = f("M1238 232 H1298 L1268 266 Z", t.d) + l("M1268 266 V294 M1252 296 H1284", t.d, 7)
    anuncio = r(1172, 126, 568, 236, t.c2, 14) + r(1186, 140, 540, 208, t.b2, 8) + dia(1210, t.d, taca) + l("M1356 226 H1424 L1406 208 M1424 266 H1356 L1374 284", t.c2, 12) + dia(1452, MENTA_ESC, sol(1510, 264, 17, OURO_ESC)) + dia(1590, MENTA_ESC, sol(1648, 264, 17, OURO_ESC)) + varios(r(x, 354, 16, 420, t.c2) for x in (1240, 1660))
    s = fundo(t.a) + varios(r(0, y, W, 5, t.c) for y in range(90, 760, 90)) + varios(r(x, y, 5, 90, t.c) for i, y in enumerate(range(0, 760, 90)) for x in range(60 + i % 2 * 90, W, 180)) + l("M0 100 Q480 190 960 150", t.c2, 7)
    s += varios(folha(x, y, (t.d, t.dm, t.c2)[k % 3], (-5, 4, -2, 6)[k % 4]) for k, (x, y) in enumerate(((236, 134), (352, 148), (708, 160))))
    # o que o comprador vestiu para trabalhar: bermuda e chinelo
    s += f("M432 146 H568 L578 262 H512 L500 200 L488 262 H422 Z", t.d) + varios(l(d, t.b2, 6) for d in ("M450 160 V246", "M474 160 V200", "M526 160 V200", "M550 160 V246")) + varios(grupo(f("M-20 -34 Q0 -50 20 -34 L16 34 Q0 48 -16 34 Z", MENTA_ESC) + l("M-14 -8 L0 -26 L14 -8", CREME, 6) + l("M0 -44 V-66", t.c2, 5), x, 222, 1, g) for x, g in ((608, -6), (642, 8)))
    # o atendimento: o um reclama, o dois desiste, os dois desligam
    fone = r(596, 316, 152, 170, t.c2, 14) + r(610, 330, 124, 142, t.dm, 8) + c(648, 424, 20, CREME) + c(700, 424, 20, CREME) + c(648, 424, 6, t.c2) + c(692, 424, 6, t.c2) + c(708, 424, 6, t.c2) + f("M612 346 Q672 316 732 346 L728 378 L702 374 V360 Q672 350 642 360 V374 L616 378 Z", t.c2)
    return s + anuncio + grupo(fone, 0, -46) + varios(r(x, y, w, h, t.c2, 6) + r(x + w / 2 - 12, y, 24, h, t.dm) for x, y, w, h in ((190, 600, 190, 160), (1500, 580, 210, 180), (1690, 480, 130, 120))) + r(0, 750, W, 330, t.c2)


def vida(t):
    return r(22, 14, 54, 66, t.b2, 7) + r(22, 14, 54, 20, t.d, 7) + "".join(r(30 + k % 3 * 14, 42 + k // 3 * 14, 9, 9, t.c, 2) for k in range(6))


def bancada():                # a etiqueta por cima da etiqueta
    por_baixo = girar(caixa(-50, -34, 100, 84, 8, CINZA, 8) + linha("M-30 26 H30", 7, CINZA_ESC), 10, 0, 0) + girar(forma("M-54 -46 H48 V6 Q36 14 30 34 H-54 Z", CREME, 8) + forma("M-54 -46 H48 V-22 H-54 Z", ROSA, 7) + forma("M48 6 Q36 14 30 34 Q24 6 48 6 Z", CREME_ESC, 6) + brilho(-8, 6, 20, OURO, 5), -6, 0, 0)
    bermuda = forma("M-52 -46 H52 L62 44 H12 L0 -4 L-12 44 H-62 Z", ROSA, 8) + linha("M-38 -34 L-44 34 M38 -34 L44 34 M-18 -34 V-2 M18 -34 V-2", 6, CREME)
    return moveis.bancada(por_baixo, (por(telefone(CARMIM), 0, 4, 1.05), bermuda), "", fundo=ROXO)

def palanque():               # quatro dias sofridos, e então ela
    casa = lambda k: caixa(66 + k * 62, 104, 54, 132, 8, CREME if k < 4 else OURO, 7) + caixa(66 + k * 62, 104, 54, 32, 8, CINZA_ESC if k < 4 else ROSA, 7) + (linha(f"M{80 + k * 62} 168 L{106 + k * 62} 210 M{106 + k * 62} 168 L{80 + k * 62} 210", 9, CARMIM) if k < 4 else brilho(93 + k * 62, 188, 24, CREME))
    return moveis.palanque("".join(casa(k) for k in range(5)), moveis.tons_de(ROXO))

def mesa_provas():            # banca de camelô, com um pano fácil de recolher
    preco = lambda x, cor: linha(f"M{x} 70 V88", 5) + forma(f"M{x} 84 L{x + 20} 98 V134 H{x - 20} V98 Z", cor, 7) + circ(x, 102, 4, TINTA, 0)
    return moveis.mesa_provas("".join(preco(x, cor) for x, cor in ((80, OURO), (155, CREME), (230, ROSA), (305, CREME), (380, OURO))), (VINHO_CLARO, ROXO, "", ROSA), "bicos", None)

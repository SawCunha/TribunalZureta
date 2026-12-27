"""Desenhos do caso 3. O texto está em docs/casos/03-cheiro-padaria/."""
from traco import *
from pecas import *
import moveis

CORES = "#C98A5B", "#F0C070"   # parede e destaque
MOVIMENTOS = ("respira", "treme", "cai")   # testemunha, objeto e trajeto da pecinha
ABERTURA = ("testemunha", (663, 215, 2.7), (1311, 250, 2.4), "objeto")   # por onde a câmera passa: (x, y, zoom) no tribunal, ou uma peça
ABERTURA_DO_RECURSO = ((1650, 260, 2.3), "objeto", "juiz")
NARIZ = "M-12 -40 Q0 -50 12 -40 Q12 -6 24 0 Q44 10 38 28 Q30 42 14 34 Q0 46 -14 34 Q-30 42 -38 28 Q-44 10 -24 0 Q-12 -6 -12 -40 Z"
MEIO_NARIZ = "M0 -46 Q-8 -46 -12 -40 Q-12 -6 -24 0 Q-44 10 -38 28 Q-30 42 -14 34 L0 40 Z"
narina = lambda lados: "".join(e(s * 19, 24, 9, 6, TINTA) for s in lados)
bicicleta = lambda cor, t=6: "".join(f'<circle cx="{x}" cy="12" r="17" fill="none" stroke="{cor}" stroke-width="{t}"/>' for x in (-27, 27)) + linha("M-27 12 L-12 -14 H16 L27 12 M-12 -14 L2 12 L16 -14 M2 12 H-27 M-18 -20 H-6 M16 -14 L14 -24 H24", t, cor)


def testemunha():               # dormido, no saco de papel onde escreveu o depoimento
    return (forma("M92 388 Q60 196 118 130 Q200 74 286 130 Q340 196 308 388 Z", "#D98E45") + forma("M118 388 Q96 230 138 172 Q200 134 262 172 Q304 230 282 388 Z", "#F0B565", 0)
        + olho(164, 222, 30, 0, .4, "#D98E45", .62) + olho(238, 222, 30, 0, .4, "#D98E45", .8) + elip(202, 276, 14, 17, CARMIM_ESC, 7) + linha("M112 268 L132 254 M282 272 L298 258", 8, "#B56A2C")
        + forma("M98 156 Q130 58 232 48 Q318 44 352 128 Q300 112 284 154 Q200 104 98 156 Z", ROXO) + linha("M92 160 Q200 104 296 160", 30) + linha("M92 160 Q200 104 296 160", 15, CREME) + circ(354, 144, 22, CREME)
        + circ(316, 226, 7, CREME, 5) + circ(338, 208, 11, CREME, 5) + circ(372, 186, 18, CREME, 6)
        + forma("M62 390 L76 312 L100 326 L124 306 L150 326 L176 306 L202 326 L228 306 L254 326 L280 306 L304 326 L326 312 L340 390 Z", CREME_ESC) + linha("M104 346 H290 M104 366 H236", 6, "#A9824F"))


def objeto():              # cheiro dentro, tampa fechada
    return (forma("M92 128 Q74 150 74 184 V346 Q74 382 112 382 H288 Q326 382 326 346 V184 Q326 150 308 128 Z", VIDRO) + forma("M90 222 Q144 196 200 222 Q256 248 310 220 V342 Q310 366 286 366 H114 Q90 366 90 342 Z", "#F6CE86", 0)
        + linha("M136 346 Q104 310 136 284 Q152 268 146 254 M200 350 Q168 310 200 282 Q214 268 208 262 M264 346 Q232 310 264 284 Q290 262 268 228", 10, OURO_ESC) + linha("M96 190 V310", 10, BRANCO)
        + caixa(76, 72, 248, 60, 14, CARMIM) + linha("M112 88 V116 M150 88 V116 M250 88 V116 M288 88 V116", 7, ROSA) + girar(caixa(138, 154, 124, 94, 8, CREME, 7) + por(forma(NARIZ, "#E9A57C", 8) + narina((-1, 1)), 200, 202, .8), -5, 200, 200)
        + brilho(338, 84, 22, OURO) + brilho(58, 226, 18, CREME))


def cenario(t):          # oito da manhã: pão com preço de bicicleta e cheiro com cardápio
    baguete = lambda x, y: f(f"M{x} {y} Q{x} {y - 34} {x + 40} {y - 34} H{x + 130} Q{x + 170} {y - 34} {x + 170} {y} Z", t.d) + varios(l(f"M{x + k} {y - 8} L{x + k + 16} {y - 26}", t.c, 7) for k in (36, 74, 112))
    redondo = lambda x, y: f(f"M{x} {y} Q{x} {y - 72} {x + 56} {y - 72} Q{x + 112} {y - 72} {x + 112} {y} Z", t.dm) + l(f"M{x + 36} {y - 24} L{x + 76} {y - 48} M{x + 36} {y - 48} L{x + 76} {y - 24}", t.b2, 7)
    preco = lambda x, y: r(x - 46, y - 4, 92, 56, CREME, 6) + grupo(bicicleta(t.c2, 7), x, y + 28, .72)
    s = fundo(t.a) + varios(r(x, 0, 60, 760, t.b) for x in range(0, W, 120)) + r(180, 100, 400, 680, t.c, 12) + r(1480, 100, 400, 680, t.c, 12) + varios(estante(x, y, 400, t.c2) for x in (180, 1480) for y in (208, 336, 470, 620))
    s += baguete(205, 208) + redondo(420, 208) + redondo(205, 336) + baguete(350, 336) + preco(290, 222) + preco(476, 222) + preco(262, 350) + preco(436, 350) + redondo(195, 470) + redondo(1500, 208) + baguete(1630, 208) + preco(1556, 222) + preco(1710, 222) + baguete(1496, 336) + redondo(1690, 336) + preco(1580, 350) + preco(1736, 350)
    onda = lambda x, y: l(f"M{x} {y + 22} Q{x - 12} {y + 8} {x} {y} Q{x + 12} {y - 8} {x} {y - 22}", t.d, 7)
    linhas = ((NARIZ, 2, (-1, 1)), (NARIZ, 3, (-1, 1)), (MEIO_NARIZ, 1, (-1,)))        # simples, harmonizada (com taça) e meia fungada
    cardapio = r(1176, 124, 280, 250, t.c2, 12) + r(1190, 138, 252, 222, mistura(t.c2, TINTA, .45), 6) + varios(grupo(f(d, "#E9A57C") + narina(lados), 1232, 178 + k * 72, .66) + varios(onda(1284 + j * 26, 178 + k * 72) for j in range(n)) for k, (d, n, lados) in enumerate(linhas)) + f("M1364 230 H1408 Q1406 260 1386 260 Q1366 260 1364 230 Z", t.d) + l("M1386 260 V276 M1372 278 H1400", t.d, 6) \
        + varios(c(1376 + j * 20, 178, 7, CREME) for j in range(2)) + varios(c(1426, 236 + j * 18, 7, CREME) for j in range(3)) + c(1376, 322, 7, CREME)
    # o cliente que gostou do guardanapo
    cliente = gente(668, 440, 1.15, "#E9A57C", t.d, l("M-14 -46 q5 -6 10 0 M6 -46 q5 -6 10 0", t.c2, 4) + f("M-10 -28 L22 -34 L34 -6 L4 2 Z", CREME))
    return s + cardapio + relogio(664, 220, 70, 8, 0, t.c2, CREME, t.c2) + cliente + r(600, 494, 1130, 300, t.b2, 10) + r(590, 480, 1150, 24, t.c2, 8) + r(0, 740, W, 340, t.c2)


def vida(t):                  # guardanapo, o item mais elogiado da casa: já vem mordido
    return f("M16 18 H56 Q56 32 68 30 Q68 42 80 42 V80 H16 Z", CREME) + l("M26 70 H70 M26 60 H70", t.d, 4)


def bancada():                # brasão da fungada; o pãozinho está à venda, o preço é o do bilhete
    onda = lambda x, h: linha(f"M{x} {-h} Q{x - 14} {-h / 2} {x} 0 Q{x + 14} {h / 2} {x} {h}", 7, OURO)
    croissant = forma("M-60 34 Q-66 -34 0 -42 Q66 -34 60 34 Q40 44 32 22 Q26 -2 0 -2 Q-26 -2 -32 22 Q-40 44 -60 34 Z", OURO, 8) + linha("M-26 -36 L-16 -2 M26 -36 L16 -2 M-56 -4 L-32 16 M56 -4 L32 16", 6, OURO_ESC)
    pao = caixa(88, 54, 150, 16, 6, MADEIRA_ESC, 7) + forma("M96 54 Q94 14 134 14 Q172 14 170 54 Z", OURO) + linha("M116 38 L130 24 M136 42 L150 28", 6, OURO_ESC) + caixa(174, 8, 66, 46, 6, CREME, 6) + por(bicicleta(CARMIM, 6), 207, 32, .55)
    return moveis.bancada(forma(NARIZ, "#E9A57C", 8) + narina((-1, 1)) + onda(-58, 30) + onda(58, 30), (croissant, croissant), pao)

def palanque():               # cesto de pão
    trama = "".join(caixa(64 + k * 40 + (y // 30 % 2) * 14, y, 30, 24, 8, cor, 5) for y in range(82, 264, 30) for k in range(7 + (y // 30 + 1) % 2) for cor in ((OURO, MADEIRA_CLARA)[(k + y // 30) % 2],) if 64 + k * 40 + (y // 30 % 2) * 14 < 345)
    return moveis.palanque(trama, (MADEIRA_ESC, MADEIRA_CLARA, MADEIRA_ESC, OURO))

def mesa_provas():            # toalha xadrez, que aqui se chama linho rústico
    return moveis.mesa_provas("".join(caixa(40 + k * 38, 72 + n * 22, 38, 22, 0, ROSA, 0) for n in range(3) for k in range(10) if (k + n) % 2), (CREME, CARMIM, "", ROSA), "ondas", None, MADEIRA)

def bambolina(): return moveis.bambolina((OURO, CREME), MADEIRA_CLARA)   # o toldo da padaria

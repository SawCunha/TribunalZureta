"""Desenhos do caso 6. O texto está em docs/casos/06-bocejo-falso/."""
from traco import *
from pecas import *
import moveis

CORES = "#7C8FA0", "#E58A5C"   # parede e destaque
MOVIMENTOS = ("respira", "pulsa", "atravessa")   # testemunha, objeto e trajeto da pecinha
ABERTURA = ("objeto", (1464, 240, 2.1), (360, 246, 2.2), "testemunha")   # por onde a câmera passa: (x, y, zoom) no tribunal, ou uma peça
ABERTURA_DO_RECURSO = ((663, 210, 2.8), "testemunha", "juiz")


def testemunha():       # perito em sono, amassado
    return (forma("M50 134 Q70 100 104 122 Q200 88 300 118 Q340 92 354 130 Q366 160 340 180 Q358 262 338 326 Q364 356 340 382 Q316 398 288 376 Q200 396 112 376 Q80 402 58 376 Q40 346 66 326 Q44 252 64 182 Q36 162 50 134 Z", CINZA_CLARO)
        + linha("M92 158 Q112 172 104 196 M312 160 Q290 172 298 198 M96 332 Q118 322 134 342 M306 334 Q284 322 268 342", 7, CINZA)
        + olho(158, 232, 34, 0, .5, CINZA, .6) + olho(244, 232, 34, 0, .5, CINZA, .6) + elip(202, 298, 20, 14, CARMIM_ESC, 7)
        + linha("M66 178 Q200 130 340 178", 12, ROXO) + forma("M108 128 Q200 104 296 128 Q304 178 256 180 Q218 178 202 156 Q186 178 148 180 Q100 178 108 128 Z", ROXO) + linha("M136 148 Q152 160 168 148 M236 148 Q252 160 268 148", 7, CREME)
        + gravata(202, 330, .66) + forma("M330 78 Q366 40 380 66 Q376 96 338 104 Z", BRANCO, 7) + linha("M330 106 L362 70", 5))


def objeto():          # bocejo carimbado; o elástico é de máscara
    return (girar(caixa(72, 26, 256, 340, 12, CREME) + caixa(72, 26, 256, 46, 12, AZUL_ESC) + linha("M188 49 H212 M200 37 V61", 9, CREME) + circ(200, 176, 86, OURO)
        + linha("M134 144 Q152 160 170 146 M230 146 Q248 160 266 144 M132 116 L160 108 M268 116 L240 108", 9) + elip(200, 210, 36, 42, CARMIM_ESC) + forma("M174 230 Q200 204 226 230 Q216 246 200 246 Q184 246 174 230 Z", ROSA, 0) + forma("M116 164 L74 154 V176 L116 188 Z M284 164 L326 154 V176 L284 188 Z", CARMIM, 6) + gota(262, 184, .5)
        + linha("M104 294 H296 M104 320 H226", 8, CREME_ESC), 4) + carimbo(284, 322, 46) + linha("M56 116 Q38 96 56 78 M34 134 Q4 98 34 60", 8, CREME) + linha("M352 120 Q370 100 352 82 M374 138 Q396 100 374 66", 8, CREME))


def cenario(t):       # duas e doze, sala sem janela: o assunto cabia num bilhete, e o bilhete, em quarenta partes
    bocejando = lambda x, y, s, pele, roupa: gente(x, y, s, pele, roupa, l("M-19 -46 q6 6 12 0 M7 -46 q6 6 12 0", t.c2, 4) + e(0, -26, 9, 12, CARMIM_ESC))
    peles = ("#E9B58E", "#B97F56", "#8A5A3C", "#F0C9A4")
    tela = lambda x, w: r(x, 126, w, 236, t.c2, 10) + r(x + 14, 140, w - 28, 208, CREME, 4) + r(x - 14, 108, w + 28, 26, t.c2, 13)
    partes = varios(r(1216 + k % 8 * 61, 152 + k // 8 * 38, 53, 30, t.d if k == 11 else t.dm if k < 11 else mistura(CREME, t.a, .3), 4) for k in range(40)) + l("M1408 197 L1424 205 L1408 213", CREME, 6)
    agenda = r(206, 150, 316, 36, t.d, 4) + varios(r(216 + k % 7 * 43, 198 + k // 7 * 36, 34, 27, mistura(CREME, t.a, .25), 4) for k in range(28))
    s = fundo(t.a) + varios(r(x, 0, 235, 74, t.b) for x in range(0, W, 240)) + r(0, 74, W, 12, t.c) + r(0, 590, W, 14, t.c) + varios(r(x, 600, 8, 160, t.c) for x in range(0, W, 160)) + tela(192, 344) + agenda + tela(1188, 540) + partes
    # a sala inteira pegou: dezoito bocas, estas são as da ponta
    fila = varios(bocejando(x, y, .85, peles[k % 4], (t.c2, t.b2, t.dm)[k % 3]) for k, (x, y) in enumerate(((600, 420), (690, 436), (1205, 400), (1300, 408), (1396, 398), (1610, 408), (1706, 400))))
    return s + relogio(660, 210, 72, 2, 12, t.c2, CREME, t.c2) + fila + r(560, 480, 1200, 34, t.c2, 10) + r(0, 750, W, 330, t.c2)


def vida(t):
    return f("M6 52 L90 14 L62 80 L44 58 Z", t.b2) + f("M44 58 L90 14 L36 50 Z", t.c)


def bancada():                # brasão de boca aberta, com a hora do crime ao lado
    boca_ = linha("M-52 -36 Q-36 -22 -20 -36 M20 -36 Q36 -22 52 -36", 9, CREME) + elip(0, 24, 34, 42, CARMIM_ESC, 8) + forma("M-24 46 Q0 16 24 46 Q14 62 0 62 Q-14 62 -24 46 Z", ROSA, 0) + caixa(-15, -16, 30, 12, 4, BRANCO, 0)
    hora = circ(0, 0, 58, CREME, 9) + "".join(circ(round(44 * math.sin(k * math.pi / 2)), round(-44 * math.cos(k * math.pi / 2)), 4, TINTA, 0) for k in range(4)) + linha("M0 0 L22 -11", 11) + linha("M0 0 L36 12", 7, ROSA) + circ(0, 0, 7, TINTA, 0)
    lua = forma("M18 -56 A58 58 0 1 0 50 28 A48 48 0 0 1 18 -56 Z", OURO, 8) + linha("M-34 6 Q-24 16 -14 6 M-26 28 Q-16 34 -8 28", 6) + brilho(40, -24, 15, CREME, 5)
    ata = "".join(girar(caixa(100, 54 - k * 13, 96, 13, 2, CREME if k % 2 else CREME_ESC, 5), g, 148, 58) for k, g in enumerate((0, 2, -2, 1))) + caixa(204, 26, 34, 40, 6, ROSA, 7) + linha("M238 36 Q252 44 238 54", 7)
    return moveis.bancada(boca_, (hora, lua), ata, moveis.tons_de("#5F7285"))

def palanque():               # é uma cama: o perito não perde o expediente
    estrela = "".join(brilho(x, y, raio, OURO, 5) for x, y, raio in ((108, 122, 18), (336, 132, 20), (152, 222, 14), (290, 226, 16)))
    return moveis.palanque(forma("M62 74 H378 L374 128 Q350 150 326 128 Q300 150 274 128 Q248 150 220 128 Q194 150 168 128 Q142 150 116 128 Q90 150 66 128 Z", CREME, 7) + por(forma("M10 -42 A44 44 0 1 0 36 22 A36 36 0 0 1 10 -42 Z", CREME, 7), 220, 204) + estrela, moveis.tons_de(ROXO))

def mesa_provas():            # mesa de reunião: um café por participante acordado
    xicara = lambda x: caixa(x - 17, 92, 34, 32, 7, CREME, 6) + linha(f"M{x + 17} 100 Q{x + 30} 106 {x + 17} 114", 6) + linha(f"M{x - 6} 84 q-5 -5 0 -9 M{x + 6} 84 q-5 -5 0 -9", 4, CREME)
    return moveis.mesa_provas("".join(xicara(x) for x in (76, 152, 228, 304, 380)), moveis.tons_de(AZUL_ESC), "reta", None, CINZA_ESC)

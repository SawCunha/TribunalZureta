"""Desenhos do caso 10. O texto está em docs/casos/10-ultima-letra/."""
from traco import *
from pecas import *
import moveis

CORES = "#4E9A94", "#F6BE4F"   # parede e destaque
MOVIMENTOS = ("danca", "pula", "cai")   # testemunha, objeto e trajeto da pecinha
ABERTURA = ("objeto", (465, 220, 2.1), (1690, 290, 3), "testemunha")   # por onde a câmera passa: (x, y, zoom) no tribunal, ou uma peça
ABERTURA_DO_RECURSO = ((654, 400, 2.9), "testemunha", "juiz")
PALPEBRA_DO_OBJETO = OURO


def testemunha():           # de olho na vaga da vizinha, já com cartão de visita
    return (forma("M56 54 H142 L200 172 L258 54 H344 L242 246 V386 H158 V246 Z", MENTA_ESC) + forma("M70 62 H136 L200 192 L264 62 H330 L232 240 V250 H168 V240 Z", MENTA, 0)
        + olho(158, 176, 30, 1, .1, MENTA, .34) + olho(236, 176, 30, 1, .1, MENTA, .34) + linha("M178 238 Q204 248 222 230", 8) + linha("M126 132 L176 146 M270 132 L222 146", 9)
        + linha("M160 290 Q104 304 96 262", 12) + girar(caixa(34, 196, 108, 66, 7, OURO, 8), -20, 95, 230) + girar(caixa(34, 192, 108, 68, 7, CREME) + linha("M52 208 L66 226 L80 208 M66 226 V244", 8, MENTA_ESC) + brilho(110, 218, 17, OURO, 5) + linha("M96 244 H124", 5, CREME_ESC), -6, 95, 226) + gravata(200, 262, .8, VINHO_CLARO))


def objeto():     # algo dobrado empurra a tampa, e a mala anda em zigue-zague
    alca = "M150 122 V92 Q150 78 164 78 H236 Q250 78 250 92 V122"
    return (linha("M26 390 L84 362 L142 390 L200 362 L258 390 L316 362 L374 390", 9, CREME) + girar(linha(alca, 24) + linha(alca, 9, CREME_ESC) + caixa(44, 120, 312, 216, 22, OURO_ESC) + "".join(caixa(x, y, 46, 42, 10, MADEIRA, 7) for x in (44, 310) for y in (120, 294))
        + forma("M134 146 H266 V184 L190 270 H266 V310 H134 V272 L210 186 H134 Z", OURO, 8) + olhos(200, 168, 15, 17, .8, 0) + caixa(276, 200, 62, 46, 8, CREME, 7) + forma("M297 206 H317 L313 220 Q307 226 301 220 Z", ROSA, 4) + linha("M307 224 V238 M299 239 H315", 5) + linha("M44 228 H112 M288 270 H352", 7), -7)
        + linha("M20 84 L44 108 M8 138 H34 M66 48 L78 78", 9, CREME))


def cenario(t):         # repartição das letras, em ordem de chegada; na última vaga, um ene deitado faz as duas funções
    letras = ("M0 100 L36 0 L72 100 M14 64 H58", "M4 0 V100 H40 Q70 98 70 74 Q70 50 40 50 H4 M4 0 H36 Q60 2 60 26 Q60 50 36 50", "M70 16 Q40 -14 14 14 Q-6 50 14 86 Q40 114 70 84", "M4 0 V100 H30 Q72 96 72 50 Q72 4 30 0 Z", "M68 0 H4 V100 H68 M4 50 H54", "M68 0 H4 V100 M4 50 H54",
              "M70 16 Q40 -14 14 14 Q-6 50 14 86 Q40 114 70 84 V54 H44", "M4 0 V100 M68 0 V100 M4 50 H68", "M36 0 V100", "M60 0 V70 Q58 100 32 100 Q6 98 6 72", "M4 0 V100 M66 0 L4 58 M24 42 L70 100", "M4 0 V100 H64", "M2 100 V0 L36 60 L70 0 V100", "M4 100 V0 L68 100 V0", "M36 0 Q74 4 74 50 Q74 96 36 100 Q-2 96 -2 50 Q-2 4 36 0 Z",
              "M4 100 V0 H40 Q70 4 70 30 Q70 56 40 58 H4", "M36 0 Q74 4 74 50 Q74 96 36 100 Q-2 96 -2 50 Q-2 4 36 0 Z M46 74 L74 104", "M4 100 V0 H40 Q70 4 70 30 Q70 56 40 58 H4 M38 58 L70 100", "M66 14 Q36 -12 12 10 Q0 40 36 50 Q76 62 62 88 Q36 114 4 86", "M0 0 H72 M36 0 V100", "M4 0 V64 Q6 100 36 100 Q66 100 68 64 V0",
              "M0 0 L36 100 L72 0", "M-4 0 L16 100 L36 30 L56 100 L76 0", "M0 0 L72 100 M72 0 L0 100", "M0 0 L36 52 L72 0 M36 52 V100")
    lugares = [(x, y) for y in (124, 238) for x in range(190, 700, 96)] + [(574, 352), (670, 352)] + [(x, y) for y in (124, 238) for x in range(1170, 1660, 96)]
    s = fundo(t.a) + r(0, 60, W, 700, t.b) + r(0, 0, W, 70, t.c2)
    for k, (x, y) in enumerate(lugares):
        s += r(x, y, 86, 104, t.c if k < 25 else t.c2, 10)
        if k < 25: s += grupo(l(letras[k], (t.d, t.b2, t.dm)[k % 3], 18), x + 20, y + 21, .62)
    x, y = lugares[25]
    ene = r(x - 6, y - 6, 98, 116, t.d, 12) + r(x + 4, y + 4, 78, 96, t.c2, 8) + grupo(l("M-34 -46 V46 M-34 -46 L34 46 M34 -46 V46", CREME, 18), x + 43, y + 50, .58, 82) + varios(grupo(r(-24, -8, 48, 16, OURO_ESC, 3), a, b, 1, g) for a, b, g in ((x + 12, y + 12, -40), (x + 76, y + 92, -40)))
    # fila de cadeiras, para quem ainda acredita na previsão
    return s + ene + varios(r(x, 470, 80, 90, t.dm if k % 2 else t.d, 8) for k, x in enumerate(range(170, 760, 96))) + r(1150, 470, 620, 300, t.c, 8) + r(0, 750, W, 330, t.c2)


def vida(t):
    return f("M22 14 H74 V74 L65 66 L56 74 L48 66 L39 74 L30 66 L22 74 Z", t.b2) + r(34, 28, 28, 8, t.d, 4) + r(34, 44, 18, 8, t.c, 4)


def bancada():                # no brasão falta a dona; no balcão, a primeira a chegar, que nunca mais saiu
    vaga = "".join(linha(d, 12, CREME) for d in ("M-44 -48 H-24 M-8 -48 H12 M28 -48 H44 V-34", "M32 -18 L20 -4 M8 10 L-4 24", "M-20 40 L-34 54 M-44 52 H-24 M-8 52 H12 M28 52 H44"))
    painel = caixa(-62, -46, 124, 92, 12, TINTA, 8) + "".join(circ(-34 + k % 3 * 34, -26 + k // 3 * 26, 9, ROSA, 0) for k in range(9))   # travado na nona senha
    # Crachá com um buraco no lugar da primeira letra. Sem bicho: a zebra vira outro em espanhol, onde se escreve com C.
    cracha = linha("M-22 -46 L0 -78 L22 -46", 9, ROSA) + caixa(-52, -48, 104, 98, 12, CREME, 8) + caixa(-14, -40, 28, 9, 4, TINTA, 0) + circ(-24, -8, 11, MENTA_ESC, 0) + forma("M-42 16 Q-42 6 -24 6 Q-6 6 -6 16 Z", MENTA_ESC, 0) + linha("M8 -12 H36 M8 4 H28", 6, OURO_ESC) + linha("M-40 24 H-36 M-40 24 V28 M-26 24 H-22 V28 M-40 38 V42 H-36 M-26 42 H-22 V38", 4) + linha("M-10 33 H38", 8)
    letra_a = caixa(114, 6, 76, 66, 10, OURO, 8) + forma("M128 60 L146 14 H158 L176 60 H164 L160 50 H144 L140 60 Z", CARMIM, 0) + forma("M147 41 H157 L152 27 Z", OURO, 0)
    return moveis.bancada(vaga, (painel, cracha), letra_a, fundo=MENTA_ESC)

def palanque():               # cercadinho da fila
    poste = lambda x: caixa(x - 9, 104, 18, 142, 6, OURO, 7) + circ(x, 98, 15, OURO, 7) + caixa(x - 26, 238, 52, 20, 8, OURO_ESC, 7)
    fita = "".join(linha(f"M{a} 128 Q{(a + b) // 2} 190 {b} 128", 20) + linha(f"M{a} 128 Q{(a + b) // 2} 190 {b} 128", 9, ROSA) for a, b in ((104, 220), (220, 336)))
    return moveis.palanque(fita + "".join(poste(x) for x in (104, 220, 336)), moveis.tons_de("#3B7772"))

def mesa_provas():            # o rastro da mala: ninguém foge em linha reta levando essa letra
    zigue = "M40 128 " + " ".join(f"L{40 + 30 * n} {128 if n % 2 == 0 else 92}" for n in range(1, 13))
    return moveis.mesa_provas(linha(zigue, 16) + linha(zigue, 7, OURO), (MENTA_ESC, OURO, "", CREME), "ondas", None, TINTA)

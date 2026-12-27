"""O que se mexe em cada caso: o jeito da testemunha e do objeto, e as pecinhas que passam pelo cenário.
Os nomes dos movimentos são os do enum Movimento e do enum Trajeto, no jogo."""
from traco import *
from cenarios import CENARIOS, Tons, f, r, c, e, l

# (testemunha, objeto, trajeto da pecinha), na ordem dos números dos casos.
MOVIMENTOS = [("respira", "flutua", "atravessa"), ("respira", "treme", "atravessa"), ("respira", "treme", "sobe"), ("danca", "pendula", "cai"), ("respira", "danca", "cai"),
              ("respira", "pulsa", "atravessa"), ("treme", "pula", "atravessa"), ("danca", "treme", "sobe"), ("respira", "pulsa", "sobe"), ("danca", "pula", "cai"),
              ("danca", "treme", "cai"), ("pula", "danca", "sobe"), ("pulsa", "pendula", "atravessa"), ("treme", "flutua", "cai"), ("danca", "pula", "cai"),
              ("respira", "danca", "cai"), ("danca", "treme", "sobe"), ("respira", "pulsa", "atravessa"), ("pula", "danca", "sobe"), ("pendula", "respira", "atravessa")]

# Cor da pálpebra de quem fica de olho todo aberto; os outros usam a que já têm.
PALPEBRAS = {"gota_no_copo": AZUL, "poste": OURO, "abacaxi": OURO, "tabua": AZUL, "espantalho": CREME_ESC, "silencio": AZUL_ESC, "semaforo": ROSA, "mala_da_letra": OURO, "tenis": "#5A3252", "diploma": "#C99355", "reflexo": "#F4F8FA"}

ave = lambda t: l("M10 52 Q28 24 48 50 Q68 24 88 52", t.c2, 9)
folha = lambda t: r(24, 12, 50, 66, t.b2, 6) + l("M34 30 H64 M34 44 H64 M34 58 H52", t.c, 6)
bolha = lambda t: c(48, 48, 34, t.b2) + c(48, 48, 26, t.a) + l("M34 40 Q38 32 46 30", t.b2, 7)

def coracao_(t): return f("M48 78 Q6 48 18 26 Q34 10 48 34 Q62 10 78 26 Q90 48 48 78 Z", t.d)
def confete(t): return f"<g transform='rotate(24 48 48)'>".replace("'", '"') + r(34, 26, 28, 44, t.d, 6) + "</g>"

PECINHAS = [
    lambda t: e(48, 58, 40, 15, t.b2) + c(38, 46, 18, t.b2) + c(58, 42, 22, t.b2), ave,
    lambda t: l("M36 84 Q14 64 36 48 Q58 32 40 10 M62 84 Q42 66 62 50 Q82 34 64 14", t.b2, 9),
    lambda t: r(22, 14, 54, 66, t.b2, 7) + r(22, 14, 54, 20, t.d, 7) + "".join(r(30 + k % 3 * 14, 42 + k // 3 * 14, 9, 9, t.c, 2) for k in range(6)), coracao_,
    lambda t: f("M6 52 L90 14 L62 80 L44 58 Z", t.b2) + f("M44 58 L90 14 L36 50 Z", t.c),
    lambda t: f("M48 50 Q20 14 10 34 Q8 58 48 54 Z M48 50 Q76 14 86 34 Q88 58 48 54 Z", t.d) + l("M48 40 V66", t.c2, 9),
    lambda t: l("M34 70 V22 L74 14 V60", t.d, 9) + e(24, 72, 14, 11, t.d) + e(64, 62, 14, 11, t.d), coracao_,
    lambda t: f("M22 14 H74 V74 L65 66 L56 74 L48 66 L39 74 L30 66 L22 74 Z", t.b2) + r(34, 28, 28, 8, t.d, 4) + r(34, 44, 18, 8, t.c, 4),
    lambda t: f("M20 84 Q22 20 78 10 Q84 60 20 84 Z", t.b2) + l("M20 84 L64 28", t.c, 5),
    lambda t: l("M30 84 Q10 66 30 50 Q50 34 32 14 M66 84 Q46 66 66 50 Q86 34 68 14", t.b2, 9), ave,
    lambda t: f("M48 12 Q78 52 70 66 Q62 84 48 84 Q34 84 26 66 Q18 52 48 12 Z", t.b2), confete, folha,
    lambda t: f("M48 6 L56 40 L90 48 L56 56 L48 90 L40 56 L6 48 L40 40 Z", CREME),
    lambda t: f("M10 24 Q10 12 22 12 H74 Q86 12 86 24 V52 Q86 64 74 64 H42 L22 82 L26 64 H22 Q10 64 10 52 Z", t.b2) + c(32, 38, 6, t.c2) + c(48, 38, 6, t.c2) + c(64, 38, 6, t.c2), bolha,
    lambda t: f("M48 48 Q18 8 8 34 Q8 58 48 52 Q20 60 26 80 Q42 88 48 54 Q54 88 70 80 Q76 60 48 52 Q88 58 88 34 Q78 8 48 48 Z", t.d) + l("M48 34 V70", t.c2, 7)]

def pecinha(k): return PECINHAS[k](Tons(*CENARIOS[k][1:]))

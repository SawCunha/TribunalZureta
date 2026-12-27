"""Desfechos do caso 10: a última letra. O Z é personagem, não texto."""
from reu import *

def ze(x, y, e=1, cor=OURO, humor="feliz", g=0):
    return por(forma("M-100 -300 H100 V-226 L-14 -74 H100 V0 H-100 V-74 L14 -226 H-100 Z", cor) + rosto(0, -256, 19, 26, 0, .2, boca_=humor), x, y, e, g)
def zebra(x, y, e=1):
    corpo = forma("M-44 -8 Q-40 -34 -6 -34 H26 L40 -62 L50 -50 L66 -40 L58 -30 L44 -30 Q42 -8 34 0 V30 H22 V4 H-20 V30 H-32 V2 Q-42 4 -44 -8 Z", BRANCO, 5)
    return por(corpo + linha("M-26 -32 V-6 M-10 -33 V0 M6 -33 V2 M22 -33 L20 0 M36 -52 L42 -34", 5), x, y, e)

def vitoria():   # o alfabeto inteiro na foto, com a última letra no colo
    return [("testemunha", 180, 600, 330, "treme"), ("danca", sombra(780) + ze(800, 780, 1.6, OURO)), ("pula", sombra(470) + reu(470, 780, 1.35, "riso", maos=((-140, -220), (170, -170)))), ("flutua", confete(((330, 110), (470, 70), (620, 150), (1010, 120), (1100, 260), (1060, 420))))]

def minima():   # cem vezes, e a professora conta as listras
    lousa = caixa(360, 60, 790, 540, 18, MADEIRA) + caixa(384, 84, 742, 492, 8, MENTA_ESC) + "".join(zebra(460 + a * 118, 170 + b * 104, .95) for b in range(4) for a in range(6) if not (b == 3 and a > 1)) + caixa(640, 588, 240, 20, 6, CREME, 6)
    return [("respira", lousa), ("treme", sombra(310) + reu(310, 780, 1.35, "cansado", (.8, -.7), ((-120, -40), (250, -240)), True, extra=caixa(262, -290, 14, 40, 4, BRANCO, 5)))]

def maxima():   # o crachá já veio pronto
    cracha = linha("M-46 -96 L0 -46 L46 -96", 9, CARMIM) + caixa(-52, -52, 104, 92, 12, CREME, 8) + por(forma("M-100 -300 H100 V-226 L-14 -74 H100 V0 H-100 V-74 L14 -226 H-100 Z", OURO, 26), 0, 26, .21)
    cracha = por(cracha, 0, -46)
    return [("testemunha", 960, 590, 380, "pulsa"), ("danca", ze(200, 780, 1.2, OURO, "bravo", -6)), ("respira", sombra(570) + reu(570, 780, 1.6, "triste", (0, .8), ((-120, -20), (120, -20)), True, extra=cracha))]

def vitoria_recurso():   # carregado em triunfo por ela, que nunca foi a primeira em nada
    return [("danca", ze(600, 780, 1.45, OURO)), ("danca", reu(600, 352, 1, "riso", maos=((-140, -200), (140, -200)), extra=coroa(-232, .9))), ("testemunha", 230, 610, 340, "treme"), ("flutua", "".join(brilho(x, y, 30, OURO) for x, y in ((280, 160), (420, 90), (800, 110), (930, 200), (1050, 400))) + confete(((180, 260), (1000, 100), (1100, 260), (880, 560))))]

def derrota_recurso():   # depois da última, ainda cabia mais um
    corda = "".join(linha(f"M{x} 780 V600", 18, OURO) + circ(x, 596, 16, OURO, 7) for x in (90, 390, 690, 1000)) + linha("M90 620 Q240 700 390 620 Q540 700 690 620 Q840 700 1000 620", 20) + linha("M90 620 Q240 700 390 620 Q540 700 690 620 Q840 700 1000 620", 9, CARMIM)
    return [("testemunha", 250, 590, 400, "danca"), ("danca", ze(560, 780, 1.15, OURO)), ("respira", sombra(900) + reu(900, 780, 1.2, "triste", (-.8, -.2), ((-100, -40), (120, -130)), True, extra=papelzinho(132, -170, .9, 10))), ("respira", corda), ("flutua", relogio_(1060, 200, 80, 40, 220))]

"""Desfechos do caso 12: a geladeira."""
from reu import *
touca = forma("M-66 -214 Q-104 -224 -96 -262 Q-84 -300 -48 -288 Q-30 -324 0 -322 Q30 -324 48 -288 Q84 -300 96 -262 Q104 -224 66 -214 Z", BRANCO) + caixa(-68, -226, 136, 34, 8, BRANCO)
ovo = lambda x, y, e=1, humor="triste", dx=0: por(forma("M0 -64 C28 -64 46 -14 46 14 Q44 60 0 60 Q-44 60 -46 14 C-46 -14 -28 -64 0 -64 Z", CREME) + rosto(0, 6, 14, 17, dx, .2, boca_=humor), x, y, e)

def vitoria():   # a lasanha ficou ótima; ela tinha vocação
    lasanha = caixa(-80, -18, 160, 46, 8, CINZA, 7) + forma("M-68 -18 Q-60 -50 -30 -40 Q0 -62 30 -42 Q62 -50 68 -18 Z", OURO, 7) + linha("M-40 -72 Q-52 -90 -38 -108 M0 -80 Q-12 -98 2 -116 M40 -72 Q28 -90 42 -108", 7, CREME)
    return [("objeto", 830, 510, 540, "danca"), ("danca", sombra(390) + reu(390, 780, 1.35, "riso", maos=((-120, -180), (150, -200)), extra=touca + por(lasanha, 160, -240, .95))), ("flutua", confete(((100, 170), (220, 90), (560, 110), (680, 180), (1070, 140), (1130, 320))))]

def minima():   # flores para quem já criou jardim próprio
    return [("testemunha", 870, 540, 480, "pula"), ("respira", sombra(350) + reu(350, 780, 1.35, "triste", (.8, -.2), ((-70, -50), (160, -130)), True, extra=flores(178, -180, 1.1, 14)) + balao(420, 270, 190, 120, coracao(0, 0, 1.6), (380, 430)))]

def maxima():   # faltam onze
    cartela = forma("M480 780 L460 690 H1140 L1120 780 Z", CINZA) + "".join(linha(f"M{x} 696 V776", 7) for x in range(580, 1100, 110))
    return [("treme", "".join(ovo(525 + k * 110, 560, 1, ("triste", "bravo", "triste", "serio", "triste", "bravo")[k], -.5) for k in range(6))), ("pula", "".join(ovo(525 + k * 110, 660, 1.05, ("feliz", "triste", "serio", "triste", "triste", "bravo")[k], -.5) for k in range(6)) + cartela),
            ("respira", sombra(270) + reu(270, 780, 1.4, "cansado", (.8, .2), ((-120, -40), (180, -120)), True) + balao(430, 280, 240, 150, ovo(-46, 4, .8, "feliz") + coracao(50, 4, 1.3), (340, 430)))]

def vitoria_recurso():   # casa cheia, e o crítico é o iogurte
    pizza = por(forma("M-90 -10 Q0 -60 90 -10 L0 110 Z", OURO) + forma("M-96 -8 Q0 -70 96 -8 Q90 -30 70 -40 Q0 -84 -70 -40 Q-92 -28 -96 -8 Z", MADEIRA_CLARA, 7) + circ(-28, 6, 13, CARMIM, 5) + circ(26, 4, 13, CARMIM, 5) + circ(0, 50, 12, CARMIM, 5), 0, 0, .8)
    mesa = elip(860, 640, 250, 34, CREME) + linha("M860 670 V780", 26) + linha("M780 780 H940", 18)
    return [("objeto", 200, 520, 440, "danca"), ("testemunha", 890, 480, 330, "pula"), ("respira", mesa), ("danca", sombra(500) + reu(500, 780, 1.35, "riso", maos=((-120, -60), (160, -170)), extra=touca + por(pizza, 180, -240))), ("flutua", "".join(brilho(x, y, 32, OURO) for x, y in ((640, 120), (740, 90), (840, 80), (940, 90), (1040, 120))))]

def derrota_recurso():   # olhou para a colher por engano: agora é torradeira
    tonto = "".join(circ(k * 37, -164, 31, CREME, 7) + espiral(k * 37, -164, 24, 2.4, 6) for k in (-1, 1))
    fatia = lambda x, y, g: por(forma("M-44 50 V-20 Q-66 -56 -22 -62 H22 Q66 -56 44 -20 V50 Z", MADEIRA_CLARA) + rosto(0, -14, 11, 14), x, y, 1.1, g)
    fenda = caixa(480, 418, 240, 24, 10, TINTA, 0)
    return [("pula", fatia(530, 320, -8) + fatia(670, 300, 8)), ("treme", sombra(600) + reu(600, 780, 1.6, "feliz", maos=((-120, -40), (120, -40)), preso=True, extra=tonto + caixa(-60, -250, 120, 18, 8, CINZA_CLARO, 7)) + linha("M430 330 l-40 -30 M770 330 l40 -30", 9, CREME)), ("objeto", 1000, 550, 360, "danca"), ("testemunha", 200, 600, 330, "pula")]

"""Desfechos do caso 3: o cheiro."""
from reu import *
pao = lambda x, y, e=1, cor=MADEIRA_CLARA, t=9: por(forma("M-120 40 Q-150 -40 -60 -56 Q0 -72 60 -56 Q150 -40 120 40 Q0 66 -120 40 Z", cor, t) + linha("M-60 -34 L-34 14 M-8 -40 L16 10 M44 -36 L66 10", 9, CREME), x, y, e)

def vitoria():   # flutua atrás do cheiro, sem encostar no chão
    ondas = vento("M560 420 Q640 330 740 400 Q840 470 920 380", "M520 520 Q620 440 730 500 Q850 560 930 470", "M590 330 Q680 250 770 310 Q850 360 930 290")
    return [("objeto", 990, 590, 400, "pula"), ("respira", ondas), ("flutua", reu(300, 560, 1.3, "riso", maos=((-150, -60), (140, -150)), g=52) + confete(((120, 160), (240, 90), (620, 110), (820, 150), (1090, 210)))), ("respira", sombra(420, 190))]

def minima():   # devolve o pote sem cheirar pela última vez. Quase.
    return [("testemunha", 900, 560, 440, "respira"), ("objeto", 590, 610, 300, "treme"), ("respira", sombra(290) + reu(290, 780, 1.35, "triste", (.8, 0), ((-110, -40), (168, -90)), True))]

def maxima():   # cem anos depois, o pão ainda não chegou
    barba = forma("M-70 -132 Q0 -96 70 -132 Q80 -50 0 8 Q-80 -50 -70 -132 Z", BRANCO, 8) + linha("M-30 -90 Q-26 -56 -6 -30 M30 -90 Q26 -56 6 -30", 6, CINZA_CLARO)
    imagem = f'<g stroke-dasharray="22 18">{pao(0, 0, 1.35, "#FBE3B4")}</g>'
    return [("flutua", pensa(780, 230, 500, 260, imagem, (520, 470))), ("respira", sombra(360) + reu(360, 780, 1.35, "cansado", (.7, -.7), ((-130, -30), (120, -30)), True, extra=barba) + caixa(560, 690, 400, 26, 8, MADEIRA) + caixa(600, 716, 28, 66, 0, MADEIRA_ESC) + caixa(892, 716, 28, 66, 0, MADEIRA_ESC) + elip(760, 684, 120, 18, CREME) + linha("M700 640 Q760 600 820 640", 5, CREME) + teia(880, 716, .5, -1))]

def vitoria_recurso():   # rei do pão, por aclamação do nariz
    croissant = lambda x, y, g: por(forma("M-50 20 Q-50 -36 0 -38 Q50 -36 50 20 Q34 26 26 6 Q0 -10 -26 6 Q-34 26 -50 20 Z", OURO, 7) + linha("M-18 -32 L-14 -4 M18 -32 L14 -4", 6, OURO_ESC), x, y, 1, g)
    return [("respira", pao(600, 680, 2.6, MADEIRA_CLARA, 5)), ("danca", reu(600, 560, 1.3, "riso", maos=((-150, -190), (150, -190)), extra=coroa(-232, .9))), ("testemunha", 1040, 580, 300, "respira"), ("flutua", "".join(croissant(x, y, g) for x, y, g in ((180, 180, -20), (330, 90, 14), (860, 100, -12), (1010, 210, 20), (110, 400, 30))))]

def derrota_recurso():   # prendedor no nariz, por ordem da segunda instância
    vitrine = caixa(520, 330, 600, 440, 18, VIDRO) + "".join(caixa(540, y, 560, 18, 4, MADEIRA, 6) for y in (520, 690)) + pao(680, 470, .75) + pao(950, 470, .75) + pao(690, 640, .75) + pao(960, 640, .75) + linha("M560 370 L620 350 M560 410 L660 376", 9, BRANCO)
    prende = por(caixa(-13, -46, 12, 66, 4, MADEIRA_CLARA, 6) + caixa(1, -46, 12, 66, 4, MADEIRA_CLARA, 6) + linha("M-14 -8 H14", 7, CINZA), 0, -124)
    return [("respira", vitrine), ("objeto", 820, 220, 210, "treme"), ("treme", sombra(300) + reu(300, 780, 1.4, "triste", (.8, -.3), ((-120, -40), (150, -150)), True, extra=prende))]

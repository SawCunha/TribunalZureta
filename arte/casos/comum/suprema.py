"""A Pena Suprema é igual para todos os casos: flores, joelhos e o juiz que julgou."""
from reu import *

def suprema():
    tapete = forma("M330 780 L420 700 H980 L1120 780 Z", CARMIM) + linha("M370 772 L444 710 M1080 772 L958 710", 9, OURO)
    bancada = forma("M680 636 H1100 L1076 780 H704 Z", MADEIRA) + caixa(650, 604, 480, 46, 14, MADEIRA_CLARA) + circ(890, 712, 40, OURO) + espiral(890, 712, 26, 2, 7)
    monte = "".join(flores(x, y, 1, g) for x, y, g in ((560, 690, -14), (640, 710, 8), (720, 690, -4), (610, 620, 10), (690, 610, -8)))
    return [("respira", tapete), ("juiz", 890, 400, 520, "respira"), ("respira", bancada), ("respira", sombra(330) + reu(330, 780, 1.25, "triste", (.8, -.8), ((-70, -60), (150, -170)), True, extra=flores(166, -222, .9, 14))), ("pula", monte), ("flutua", balao(400, 270, 200, 130, coracao(0, 0, 1.8), (370, 440)))]

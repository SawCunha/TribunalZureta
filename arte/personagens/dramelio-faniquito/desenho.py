"""Dramélio Faniquito. A ficha está em docs/personagens/dramelio-faniquito/ficha.md."""
import math
from pecas import *

EXPRESSOES = ("calmo", "emocionado", "ofendido", "sentenca")   # a primeira é a de repouso


def desenhar(exp, fala):
    choro, ferve, sentenca = exp == "emocionado", exp == "ofendido", exp == "sentenca"
    agua, esc, claro = ("#F0708A", "#C73F66", "#FFC2C4") if ferve else ("#55C3EA", "#2C8FC2", "#C4F3FB")
    lagrima = "#A9E9FA"
    toga, toga_esc = "#A34A8C", "#74306A"
    s = ""
    if ferve:     # vapor
        nuvem = "M-70 30 Q-104 24 -92 -10 Q-84 -38 -52 -32 Q-34 -68 4 -56 Q36 -64 48 -32 Q86 -34 88 0 Q88 32 54 30 Z"
        for x, y, e, g in ((250, 180, 1.05, -8), (800, 150, 1.2, 6), (880, 330, .7, 0), (140, 340, .7, 0), (470, 62, .62, 0)):
            s += por(forma(nuvem, CREME, T / e) + traco("M-50 6 Q-30 -14 -8 2 M18 0 Q36 -18 56 0", 8 / e, CREME_ESC), x, y, g, e)
    # Gota.
    esq, dir_ = [(590, 70), (556, 240), (196, 330), (186, 690)], [(590, 70), (650, 300), (806, 390), (814, 690)]
    corpo = "M590 70 C556 240 196 330 186 690 C182 900 240 1040 250 1110 H750 C760 1040 818 900 814 690 C806 390 650 300 590 70 Z"
    s += forma(corpo, agua)
    s += mancha("M590 70 C650 300 806 390 814 690 C818 900 760 1040 750 1110 H640 C690 900 718 850 718 690 C718 420 612 330 590 70 Z", esc) + forma(corpo, "none")
    if ferve:
        for x, y, r in ((300, 760, 20), (352, 800, 13), (690, 770, 24), (640, 820, 14), (560, 270, 18), (520, 350, 11), (600, 370, 13), (500, 440, 9)):
            s += bola(x, y, r, claro, 7, esc)
    else:
        s += traco("M572 210 Q540 300 470 356", 20, claro)
    # Peruca encharcada: cachos seguindo a gota, com a ponta para fora.
    peruca = ""
    for curva, lado in ((esq, -1), (dir_, 1)):
        pts = [bezier(curva, k / 200) for k in range(201)]
        soma = [0.0]
        for a, b in zip(pts, pts[1:]): soma.append(soma[-1] + math.dist(a, b))
        for k in range(8):   # espaços iguais ao longo da curva
            alvo = soma[-1] * (.27 + k * .104)
            x, y = pts[min(range(201), key=lambda i: abs(soma[i] - alvo))]
            r, pula = 40 + k * 1.4, -10 if ferve and k % 2 else 0
            if k == 7 and not ferve: peruca += gota(x + lado * 12, y + r + 36, .8, lagrima)
            peruca += bola(x + lado * 8, y + pula, r, "#FFF6E0", 11) + espiral(x + lado * 8, y + pula, r * .6, 1.7, 7, TINTA, 0 if lado > 0 else math.pi)
    # Toga, gola e jabô.
    t = forma("M110 1110 C116 960 170 880 268 842 Q380 900 500 908 Q620 900 732 842 C830 880 884 960 890 1110 Z", toga)
    t += mancha("M884 1104 C878 964 826 884 736 850 C780 920 796 1010 792 1104 Z", toga_esc) + traco("M250 940 Q276 1010 270 1100 M730 940 Q712 1010 716 1100", 8, toga_esc)
    t += forma("M268 842 Q380 900 500 908 Q620 900 732 842 L756 896 Q630 960 500 966 Q370 960 244 896 Z", OURO) + traco("M110 1110 C116 960 170 880 268 842 M732 842 C830 880 884 960 890 1110")
    t += babado(500, 930, 250, 160, 7)
    # Rosto.
    f = ""
    if ferve:
        for lado in (-1, 1):
            x = 500 + lado * 100
            f += olho(x, 580, 72, 72, (-lado * 14, 10), 24, agua, .36, -lado * -16, "#FFFFFF", 11, True)
            f += traco(f"M{500 + lado * 38} 520 L{500 + lado * 168} 462", 30) + gota(500 + lado * 172, 640, 1.0, lagrima, -lado * 20)
    elif sentenca:
        for lado in (-1, 1):
            x = 500 + lado * 100
            f += traco(f"M{x - 58} 580 Q{x} 632 {x + 58} 580", 14) + traco(f"M{x - 44} 600 L{x - 58} 620 M{x} 614 V636 M{x + 44} 600 L{x + 58} 620", 9)
            f += traco(f"M{500 + lado * 46} 478 Q{500 + lado * 100} 484 {500 + lado * 162} 522", 22) + gota(x + lado * 6, 688, 1.05, lagrima)
    else:
        for lado in (-1, 1):
            x = 500 + lado * 100
            f += olho(x, 576, 78, 90, (-lado * 6, 0 if not choro else -10), 48, agua, 0 if choro else .2, lado * 10, "#FFFFFF", 11, True)
            f += traco(f"M{500 + lado * 48} {440 if choro else 452} Q{500 + lado * 100} {446 if choro else 456} {500 + lado * 166} {506 if choro else 494}", 22)
            f += mancha(f"M{x - 66} 624 Q{x} 676 {x + 66} 624 Q{x} 650 {x - 66} 624 Z", lagrima)
            if choro:   # cachoeira
                cx = x + lado * 18
                f += forma(f"M{cx - 38} 650 Q{cx} 674 {cx + 38} 640 C{cx + 46 + lado * 14} 740 {cx + 34 + lado * 40} 800 {cx + 52 + lado * 44} 880 Q{cx + lado * 44} 906 {cx - 48 + lado * 44} 884 C{cx - 40 + lado * 36} 800 {cx - 34 + lado * 10} 740 {cx - 38} 650 Z", lagrima, 10)
                f += traco(f"M{cx - 8} 690 Q{cx + lado * 6} 770 {cx + lado * 36} 850", 8, "#FFFFFF")
        if not choro: f += gota(684, 688, .9, lagrima)
    f += mancha("M478 660 Q500 640 522 660 Q500 682 478 660 Z", esc)
    if fala == MEIA:
        f += (forma("M440 762 Q450 726 500 730 Q550 726 560 762 Q558 796 500 798 Q442 796 440 762 Z", TINTA, 9) + mancha("M462 782 Q500 756 538 782 Q522 793 500 793 Q478 793 462 782 Z", ROSA if not ferve else "#FF9DB0")) if choro or ferve else \
             (forma("M456 758 Q500 728 544 758 Q532 784 500 784 Q468 784 456 758 Z", TINTA, 9) + mancha("M478 777 Q500 762 522 777 Q500 784 478 777 Z", ROSA))
    elif fala:
        f += (forma("M430 760 Q440 706 500 712 Q560 706 570 760 Q572 818 500 822 Q428 818 430 760 Z", TINTA, 9) + mancha("M452 794 Q500 756 548 794 Q530 814 500 814 Q470 814 452 794 Z", ROSA if not ferve else "#FF9DB0")) if choro or ferve else \
             (forma("M446 752 Q500 706 554 752 Q540 800 500 800 Q460 800 446 752 Z", TINTA, 9) + mancha("M470 786 Q500 762 530 786 Q500 798 470 786 Z", ROSA))
    else:
        f += traco({"calmo": "M438 754 Q458 730 480 748 Q500 764 520 748 Q542 730 562 754"}.get(exp, "M436 772 Q456 728 478 750 Q500 770 522 750 Q544 728 564 772"), 13)
    s += peruca + f + t
    # Braços de água.
    lenco = forma("M-74 -40 Q-30 -64 0 -44 Q40 -66 72 -36 Q56 0 78 44 Q34 40 6 74 Q-24 44 -70 52 Q-52 6 -74 -40 Z", CREME, 10) + traco("M0 -44 Q-8 10 6 74 M-40 -30 Q-26 6 -46 36 M40 -32 Q28 4 46 30", 6, CREME_ESC)
    if choro:      # balde embaixo da cachoeira
        s += forma("M300 930 H700 L664 1130 H336 Z", "#B9C6D6") + mancha("M694 936 L660 1130 H600 L622 936 Z", "#8797AE") + traco("M300 930 H700 L664 1130") + f'<ellipse cx="500" cy="930" rx="204" ry="40" fill="{lagrima}" stroke="{TINTA}" stroke-width="{T}"/>'
        s += traco("M380 928 Q420 912 460 928 M540 936 Q580 920 620 936", 8, "#FFFFFF") + gota(330, 860, .7, lagrima, -24) + gota(690, 852, .8, lagrima, 26) + gota(500, 868, .6, lagrima)
        s += braco([(215, 950), (130, 1080), (262, 1052)], toga, "segura", agua, 74, OURO, espelho=True) + braco([(785, 950), (870, 1080), (738, 1052)], toga, "segura", agua, -74, OURO)
    elif ferve:    # mão no peito, a outra acusando
        s += braco([(785, 950), (922, 930), (896, 764)], toga, "aponta", agua, -4, OURO, e=1.15)
        s += braco([(215, 950), (130, 1080), (262, 1052)], toga, "aberta", agua, 66, OURO, espelho=True)
    elif sentenca: # costas da mão na testa, martelo pendurado
        s += braco([(785, 950), (926, 830), (830, 560)], toga, "solta", agua, -50, OURO, e=1.25)
        s += braco([(215, 950), (130, 1080), (262, 1052)], toga, "segura", agua, 74, OURO, espelho=True, objeto=martelo(322, 1010, 34, .9))
    else:          # lenço
        s += braco([(215, 950), (130, 1080), (262, 1052)], toga, "solta", agua, 62, OURO, espelho=True)
        s += braco([(785, 950), (880, 1080), (764, 1020)], toga, "segura", agua, -52, OURO, objeto=por(lenco, 672, 890, -12, 1.05))
    return s

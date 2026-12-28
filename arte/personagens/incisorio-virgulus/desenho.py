"""Incisório Vírgulus. A ficha está em docs/personagens/incisorio-virgulus/ficha.md."""
import math
import pecas
from pecas import *

EXPRESSOES = ("calmo", "feliz", "irritado", "sentenca")   # a primeira é a de repouso


def desenhar(exp, fala):
    bravo, feliz, sentenca = exp == "irritado", exp == "feliz", exp == "sentenca"
    papel, papel_esc, linha = ("#F3C08F", "#D98E66", "#B9654A") if bravo else ("#F6DFA4", "#DDB873", "#C49A58")
    toga, toga_esc, rolo = "#5B3A86", "#432763", "#FFF6E0"
    s = ""
    # Folhas do regulamento saindo por baixo da toga.
    def folha(x, y, g, e=1.0, amassada=False):
        d = "M-70 -92 L-20 -84 L40 -98 L74 -60 L62 0 L76 88 L10 80 L-66 96 L-58 20 Z" if amassada else "M-70 -95 H40 L70 -65 V95 H-70 Z"
        extra = "" if amassada else forma("M40 -95 V-65 H70 Z", papel_esc, 8)
        return por(forma(d, papel) + extra + traco("M-44 -48 H18 M-44 -16 H42 M-44 16 H42 M-44 48 H10", 9, linha), x, y, g, e)
    if bravo:
        s += folha(120, 250, -28, .8, True) + folha(890, 190, 24, .75, True) + folha(910, 520, 48, .55, True) + folha(90, 560, -50, .5, True)
    s += folha(215, 850, -34, 1.05) + folha(300, 800, -16, 1.05) + folha(785, 850, 34, 1.05) + folha(700, 800, 16, 1.05)
    # Toga e corpo de papel.
    s += forma("M95 1110 L165 900 L345 775 H655 L835 900 L905 1110 Z", toga)
    s += mancha("M905 1110 L835 900 L735 830 L790 1110 Z", toga_esc) + mancha("M101 1104 L168 903 L230 860 L190 1104 Z", toga_esc)
    s += forma("M372 775 L430 1110 H570 L628 775 Z", papel) + traco("M470 1052 H548 M470 1084 H530", 9, linha)
    s += por(f'<rect x="-42" y="-32" width="84" height="64" rx="8" fill="none" stroke="{MENTA_ESC}" stroke-width="7"/>' + paragrafo(0, 0, 0, .7, MENTA_ESC), 516, 990, -10)
    s += forma("M345 775 L300 800 L385 1110 H440 L385 775 Z", OURO) + forma("M655 775 L700 800 L615 1110 H560 L615 775 Z", OURO)
    s += traco("M95 1110 L165 900 L345 775 M655 775 L835 900 L905 1110")
    s += babado(500, 770, 230, 170, 7)
    # Cabeça: maço de folhas.
    c = ""
    if bravo:
        d = "M318 330 L402 292 L470 318 L560 284 L690 322 L668 420 L706 498 L672 590 L700 690 L640 772 L560 752 L486 790 L402 758 L318 776 L300 668 L330 590 L292 500 L330 420 Z"
        c += por(forma(d, papel_esc), 22, 12) + forma(d, papel)
        c += mancha("M668 420 L706 498 L672 590 L624 520 Z M700 690 L640 772 L560 752 L640 690 Z M330 590 L300 668 L318 776 L372 690 Z M330 420 L292 500 L330 590 L352 500 Z", papel_esc)
        c += traco("M330 590 L372 690 L318 776 M372 690 L402 758 M668 420 L624 520 L672 590 M624 520 L706 498 M560 752 L640 690 L700 690 M292 500 L352 500 M352 600 L396 640 L372 690 M640 690 L610 610 L624 520 M610 610 L650 600", 6, linha)
        c += forma(d, "none")
    else:
        c += por(forma("M322 300 H678 V764 H322 Z", papel_esc), 8, 14, 1.6) + por(forma("M322 300 H678 V764 H322 Z", papel_esc), -14, 24, -1.6)
        c += forma("M322 300 H678 V700 L618 768 H322 Z", papel) + forma("M678 700 H618 V768 Z", papel_esc, 9)
        c += traco("M350 612 H392 M350 640 H384 M350 668 H398 M350 696 H380 M606 612 H650 M616 640 H650 M602 668 H650", 8, papel_esc)
    # Carimbos na pele.
    c += por(bola(0, 0, 34, "none", 7, ROSA) + bola(0, 0, 24, "none", 4, ROSA) + traco("M-11 0 L-3 9 L13 -9", 7, ROSA), 382, 720, -14, .88)
    # Nariz de dobradura, óculos e olhos.
    c += forma("M500 520 L462 622 L536 612 Z", papel, 9) + mancha("M502 534 L531 607 L506 610 Z", papel_esc)
    for lado, x in ((-1, 412), (1, 588)):
        c += f'<rect x="{x - 72}" y="444" width="144" height="116" rx="26" fill="#FFFBEF" stroke="{TINTA}" stroke-width="26"/>'
        if pecas.momento == "piscando" and not feliz and not sentenca:
            c += mancha(f"M{x - 68} 448 H{x + 68} V556 H{x - 68} Z", papel) + traco(f"M{x - 36} 508 Q{x} 534 {x + 36} 508", 11)
        elif pecas.momento == "pensando" and not feliz and not sentenca:
            c += mancha(f"M{x - 68} 448 H{x + 68} V556 H{x - 68} Z", "#FFFBEF") + bola(x + 18, 482, 17, TINTA, 0)
        elif feliz:
            c += traco(f"M{x - 40} 514 Q{x} 462 {x + 40} 514", 13)
        elif sentenca:
            c += traco(f"M{x - 40} 502 Q{x} 526 {x + 40} 502", 13)
        else:
            r = 11 if bravo else 17
            c += bola(x - lado * (6 if bravo else 0), 510, r, TINTA, 0)
            corte = (470, 500) if bravo else (486, 486)
            a, b = corte if lado < 0 else corte[::-1]
            c += mancha(f"M{x - 68} 448 H{x + 68} V{b} L{x - 68} {a} Z", papel) + traco(f"M{x - 66} {a} L{x + 66} {b}", 9)
        c += f'<rect x="{x - 72}" y="444" width="144" height="116" rx="26" fill="none" stroke="{TINTA}" stroke-width="28"/><rect x="{x - 72}" y="444" width="144" height="116" rx="26" fill="none" stroke="{OURO}" stroke-width="10"/>'
    c += traco("M484 494 Q500 480 516 494", 24) + traco("M484 494 Q500 480 516 494", 9, OURO)
    # Boca e bigode de duas vírgulas.
    if fala == MEIA:
        c += forma("M454 698 Q500 666 546 698 L" + ("550 736 Q500 746 450 736 Z" if bravo else "534 726 Q500 738 466 726 Z"), TINTA, 9) + mancha("M478 727 Q500 712 522 727 Q500 736 478 727 Z", ROSA)
        if bravo: c += mancha("M460 700 H540 L539 711 H461 Z", CREME)
    elif fala:
        c += forma("M446 684 Q500 640 554 684 L" + ("566 748 Q500 762 434 748 Z" if bravo else "540 738 Q500 756 460 738 Z"), TINTA, 9) + mancha("M470 736 Q500 716 530 736 Q500 750 470 736 Z", ROSA)
        if bravo: c += mancha("M452 690 H548 L546 710 H454 Z", CREME)
    elif bravo:
        c += forma("M446 704 H554 L548 736 H452 Z", CREME, 9) + traco("M472 706 V734 M500 706 V734 M528 706 V734", 6)
    else:
        c += traco("M452 706 Q500 742 548 706" if feliz else "M460 720 H540", 11)
    virg = forma("M-6 -30 C26 -34 48 -10 78 4 C104 16 124 6 132 -14 C140 34 104 62 56 52 C14 48 -10 40 -22 20 C-34 -4 -26 -26 -6 -30 Z", TINTA, 6)
    gb = 14 if bravo else (-12 if feliz else 0)
    c += por(virg, 530, 652, gb) + por(virg, 470, 652, -gb, 1, True)
    c += traco("M524 640 Q536 632 546 640", 6, "#6B4A66") + traco("M476 640 Q464 632 454 640", 6, "#6B4A66")
    # Peruca de folhas enroladas.
    r = ""
    folga = 1 if bravo else 0
    for k, y in enumerate((398, 484, 570, 656)):
        for lado in (-1, 1):
            dx = folga * (18 if k % 2 else -4)
            x = 500 + lado * (226 + dx + k * 6)
            r += forma(f"M{x} {y - 42} H{x - lado * 34} V{y + 42} H{x} Z", CREME_ESC, 10) + bola(x, y, 44, rolo, 11) + espiral(x, y, 27, 1.7, 7, TINTA, 0 if lado > 0 else math.pi)
    r += forma("M284 392 Q270 196 500 178 Q730 196 716 392 Q640 340 500 344 Q360 340 284 392 Z", rolo)
    r += mancha("M708 380 Q716 240 610 200 Q664 280 640 350 Q680 362 708 380 Z", CREME_ESC)
    r += traco("M500 186 V336 M410 196 Q392 270 404 344 M590 196 Q608 270 596 344 M334 246 Q318 310 326 366 M666 246 Q682 310 674 366", 8, CREME_ESC)
    r += forma("M284 392 Q270 196 500 178 Q730 196 716 392 Q640 340 500 344 Q360 340 284 392 Z", "none")
    for x, y in ((330, 238), (410, 188), (500, 168), (590, 188), (670, 238)):
        r += bola(x, y - (folga * 10 if x in (410, 670) else 0), 42, rolo, 11) + espiral(x, y - (folga * 10 if x in (410, 670) else 0), 25, 1.7, 7)
    if bravo:
        r += forma("M296 232 C210 210 190 130 250 96 C290 78 320 116 290 136 C262 146 262 190 344 204 Z", rolo, 11)
    # Sobrancelhas de papel dobrado, por cima da peruca.
    for lado in (-1, 1):
        y0, y1 = (446, 398) if bravo else ((384, 402) if feliz else (404, 404))
        r += forma(f"M{500 + lado * 26} {y0} L{500 + lado * 148} {y1} L{500 + lado * 156} {y1 + 26} L{500 + lado * 34} {y0 + 30} Z", rolo, 10)
    s += por(c + r, 0, 0) if not sentenca else f'<g transform="rotate(-3 500 760)">{c + r}</g>'
    # Braços: carimbo de um lado, regulamento do outro.
    carimbo = (f'<rect x="-15" y="-112" width="30" height="130" rx="12" fill="{MADEIRA}" stroke="{TINTA}" stroke-width="{T}"/>' + bola(0, -120, 30, MADEIRA_CLARA)
        + f'<rect x="-66" y="8" width="132" height="42" rx="12" fill="{MADEIRA}" stroke="{TINTA}" stroke-width="{T}"/><rect x="-60" y="48" width="120" height="20" rx="6" fill="{ROSA}" stroke="{TINTA}" stroke-width="{T}"/>')
    if sentenca:   # carimbo no alto, pronto para decidir
        s += braco([(790, 930), (922, 860), (886, 560)], toga, "segura", papel, -3, objeto=por(carimbo, 844, 458, 135, .95))
        s += traco("M742 392 L712 376 M780 352 L764 320 M836 346 L846 312", 10, CREME)
    elif bravo:    # dedo em riste
        s += braco([(790, 940), (918, 900), (886, 712)], toga, "aponta", papel, -8, e=1.15)
    else:
        s += braco([(795, 930), (868, 1070), (724, 1024)], toga, "segura", papel, -66, objeto=por(carimbo, 632, 1010, 4, 1.05))
    livro = (f'<rect x="-98" y="-124" width="196" height="248" rx="12" fill="{CARMIM}" stroke="{TINTA}" stroke-width="{T}"/><rect x="-98" y="-124" width="34" height="248" rx="10" fill="{VINHO}" stroke="{TINTA}" stroke-width="{T}"/>'
             f'<rect x="-46" y="-92" width="122" height="150" rx="8" fill="none" stroke="{OURO}" stroke-width="7"/>' + paragrafo(15, -32, 0, 1.6, OURO))
    s += braco([(210, 930), (128, 1070), (268, 1046)], toga, "segura", papel, 76, espelho=True, objeto=por(f'<rect x="-88" y="-114" width="200" height="248" rx="8" fill="{CREME}" stroke="{TINTA}" stroke-width="{T}"/>' + livro, 362, 980, -8, .95))
    if feliz:
        s += brilho(180, 330, 38, OURO) + brilho(838, 300, 46, MENTA) + brilho(868, 470, 24, OURO)
    return s

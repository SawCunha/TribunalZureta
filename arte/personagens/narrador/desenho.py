"""Narrador. A ficha está em docs/personagens/indice.md."""
import math
from pecas import *

EXPRESSOES = ("calmo", "lendo")   # a primeira é a de repouso


def desenhar(exp, fala):
    lendo = exp == "lendo"
    metal, metal_esc, metal_claro, grade = "#CFC8DC", "#978CAE", "#F2EEF8", "#4A3A58"
    terno, terno_esc, lapela = "#23695F", "#174A44", "#2E8A7B"
    s = ""
    # Terno.
    s += forma("M130 1110 C136 930 200 850 370 800 H630 C800 850 864 930 870 1110 Z", terno) + mancha("M864 1104 C858 940 806 868 690 826 C756 900 776 990 774 1104 Z", terno_esc)
    s += forma("M400 796 L500 1080 L600 796 Z", CREME) + mancha("M560 910 L500 1080 L520 880 L596 800 Z", CREME_ESC)
    s += forma("M400 780 L346 806 L300 900 L356 926 L330 962 L470 1110 H510 L500 1060 Z", lapela) + forma("M600 780 L654 806 L700 900 L644 926 L670 962 L530 1110 H490 L500 1060 Z", lapela)
    s += traco("M130 1110 C136 930 200 850 346 806 M654 806 C800 850 864 930 870 1110")
    # Pescoço de pedestal e garfo.
    s += f'<rect x="462" y="690" width="76" height="120" fill="{OURO}" stroke="{TINTA}" stroke-width="{T}"/>' + traco("M470 730 H530 M470 762 H530", 8, OURO_ESC)
    s += forma("M430 790 H570 L584 826 H416 Z", CREME)
    s += tubo("M296 420 V560 Q300 700 500 704 Q700 700 704 560 V420", 26, OURO, 12)
    s += traco("M302 430 V560 Q306 640 380 676", 7, "#FFE09A")
    # Gravata-borboleta.
    s += forma("M500 850 L398 804 Q380 850 398 902 Z", CARMIM) + forma("M500 850 L602 804 Q620 850 602 902 Z", CARMIM) + traco("M420 838 L462 848 M420 868 L462 856 M580 838 L538 848 M580 868 L538 856", 7, VINHO) + f'<rect x="474" y="824" width="52" height="54" rx="14" fill="{ROSA}" stroke="{TINTA}" stroke-width="{T}"/>'
    # Cabeça.
    c = f'<rect x="330" y="110" width="340" height="560" rx="168" fill="{metal}" stroke="{TINTA}" stroke-width="{T}"/>'
    c += mancha("M502 110 A168 168 0 0 1 670 278 V502 A168 168 0 0 1 502 670 C590 640 614 580 614 480 V290 C614 200 580 140 502 110 Z", metal_esc)
    c += f'<rect x="330" y="110" width="340" height="560" rx="168" fill="none" stroke="{TINTA}" stroke-width="{T}"/>'
    for k in range(-3, 4):   # grade de cima e de baixo
        x, topo, base = 500 + k * 40, 150 + abs(k) ** 2 * 9, 636 - abs(k) ** 2 * 10
        c += traco(f"M{x} {topo} V268", 19, grade)
        if abs(k) > 2: c += traco(f"M{x} 496 V{base}", 19, grade)
    c += f'<rect x="312" y="296" width="376" height="164" rx="40" fill="{metal_claro}" stroke="{TINTA}" stroke-width="{T}"/>'
    c += mancha("M640 303 H648 Q681 303 681 336 V420 Q681 453 648 453 H640 Z", metal) + traco("M346 318 H420", 9, "#FFFFFF")
    c += f'<rect x="418" y="488" width="164" height="118" rx="44" fill="{metal_claro}" stroke="{TINTA}" stroke-width="10"/>'
    for lado in (-1, 1):
        x = 500 + lado * 82
        c += olho(x, 382, 50, 50, (0, 20) if lendo else (0, 6), 18, metal, .56 if lendo else .42, 0, "#FFFFFF", 10)
        c += traco(f"M{x - 46} {(312 if lendo else 308) - (18 if lado > 0 and not lendo else 0)} Q{x} {(294 if lendo else 286) - (22 if lado > 0 and not lendo else 0)} {x + 46} {(312 if lendo else 308) - (18 if lado > 0 and not lendo else 0)}", 15)
    if lendo:   # óculos de leitura
        for x in (418, 582):
            c += f'<path d="M{x - 58} 396 H{x + 58} Q{x + 54} 456 {x} 456 Q{x - 54} 456 {x - 58} 396 Z" fill="none" stroke="{TINTA}" stroke-width="22" stroke-linejoin="round"/><path d="M{x - 58} 396 H{x + 58} Q{x + 54} 456 {x} 456 Q{x - 54} 456 {x - 58} 396 Z" fill="none" stroke="{OURO}" stroke-width="8" stroke-linejoin="round"/>'
        c += traco("M476 398 Q500 386 524 398", 20) + traco("M476 398 Q500 386 524 398", 8, OURO)
    c += (forma("M456 536 Q500 520 544 536 Q540 582 500 584 Q460 582 456 536 Z", TINTA, 8) + mancha("M474 570 Q500 552 526 570 Q500 582 474 570 Z", ROSA)) if fala is True else forma("M462 544 Q500 532 538 544 Q534 568 500 569 Q466 568 462 544 Z", TINTA, 8) + mancha("M482 563 Q500 552 518 563 Q500 569 482 563 Z", ROSA) if fala else traco("M456 548 H544", 12)
    s += f'<g transform="rotate({5 if lendo else 0} 500 690)">{c}</g>'
    for x in (296, 704): s += bola(x, 420, 30, OURO) + traco(f"M{x - 12} 420 H{x + 12}", 8)
    # Cravo na lapela.
    s += "".join(bola(664 + 17 * math.cos(k * 1.2566), 884 + 17 * math.sin(k * 1.2566), 15, MENTA, 7) for k in range(5)) + bola(664, 884, 11, OURO, 6)
    # Autos do processo.
    if lendo:
        s += forma("M250 850 L500 890 L750 850 L770 1110 H230 Z", CARMIM)
        s += forma("M274 834 Q400 822 500 876 V1110 H258 Z", CREME) + forma("M726 834 Q600 822 500 876 V1110 H742 Z", CREME) + mancha("M508 882 Q540 862 572 852 V1104 H508 Z", CREME_ESC)
        s += traco("M312 886 Q390 880 456 910 M308 930 Q390 924 456 954 M304 974 Q390 968 456 998 M300 1018 Q380 1012 430 1036 M688 886 Q640 882 600 892 M692 930 Q640 926 600 936 M696 974 Q640 970 600 980", 9, "#B08F62")
        s += por(bola(0, 0, 32, "none", 7, ROSA) + traco("M-11 0 L-3 9 L13 -9", 7, ROSA), 664, 1040, -12)
        s += braco([(176, 985), (96, 1080), (212, 1062)], terno, "segura", CREME, 52, espelho=True)
        s += braco([(824, 985), (904, 1080), (788, 1062)], terno, "segura", CREME, -52)
    else:
        pasta = f'<path d="M-104 -132 H-20 L4 -108 H104 V132 H-104 Z" fill="{CARMIM}" stroke="{TINTA}" stroke-width="{T}" stroke-linejoin="round"/><rect x="-66" y="-62" width="132" height="70" rx="8" fill="{CREME}" stroke="{TINTA}" stroke-width="9"/>' + traco("M-42 -40 H42 M-42 -14 H20", 9)
        s += braco([(225, 940), (130, 1080), (262, 1054)], terno, "segura", CREME, 76, espelho=True, objeto=por(f'<rect x="-92" y="-118" width="204" height="236" rx="6" fill="{CREME}" stroke="{TINTA}" stroke-width="{T}"/>' + pasta, 364, 990, -8))
        s += braco([(775, 940), (916, 950), (880, 780)], terno, "aberta", CREME, 4)
    return s

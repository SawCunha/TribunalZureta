"""Corúncio Espreitov. A ficha está em docs/personagens/coruncio-espreitov/ficha.md."""
import math
import pecas
from pecas import *

EXPRESSOES = ("calmo", "desconfiado", "gelado", "sentenca")   # a primeira é a de repouso


def desenhar(exp, fala):
    desc, gelo, sentenca = exp == "desconfiado", exp == "gelado", exp == "sentenca"
    sombra, halo = "#170614", ("#7FC4E8" if gelo else "#8C62C4")
    toga, forro, fio = "#2C1440", ("#28577A" if gelo else CARMIM), ("#CFEFFF" if gelo else OURO)
    luva = "#E4F6FF" if gelo else CREME
    b = halo
    s = ""
    # Fiapos de sombra e capa.
    s += forma("M250 1110 C120 1010 190 930 120 850 C200 868 214 800 176 720 C262 760 300 720 330 660 H670 C700 720 738 760 824 720 C786 800 800 868 880 850 C810 930 880 1010 750 1110 Z", sombra, T, b)
    s += forma("M214 1110 C216 930 270 790 402 716 H598 C730 790 784 930 786 1110 Z", toga, T, b)
    s += traco("M300 1100 Q306 960 352 870 M700 1100 Q694 960 648 870", 7, "#4A2768")
    # Cabeça com a silhueta da peruca.
    cachos = [(374, 240, 46), (430, 182, 46), (500, 160, 48), (570, 182, 46), (626, 240, 46)]
    cachos += [(500 + lado * dx, y, 42) for lado in (-1, 1) for dx, y in ((164, 312), (176, 386), (178, 460), (166, 532))]
    rosto = "M500 180 C610 180 666 260 666 380 C666 540 600 690 500 694 C400 690 334 540 334 380 C334 260 390 180 500 180 Z"
    c = "".join(bola(x, y, r + T / 2, b, 0) for x, y, r in cachos) + forma(rosto, sombra, T, b)
    c += "".join(bola(x, y, r - T / 2, sombra, 0) for x, y, r in cachos) + mancha(rosto, sombra)
    c += "".join(espiral(x, y, 24, 1.7, 7, "#4F6F8C" if gelo else "#5B3A86", 0 if x >= 500 else math.pi) for x, y, _ in cachos)
    # Olhos: amêndoas acesas no escuro.
    for lado in (-1, 1):
        x, y = 500 + lado * 78, 372
        acesa = "#FFF1B9" if pecas.momento == "pensando" else "#FFF1B8"   # um tom quase igual, para a camada trazer a brasa inteira
        if pecas.momento == "piscando":   # a brasa se apaga, e sobra a fresta
            c += forma(f"M{x - 62} {y - (46 if gelo else 30)} H{x + 64} V{y + 34} Q{x} {y + 54} {x - 62} {y + 34} Z", sombra, 6, sombra) + traco(f"M{x - 46} {y + 10} Q{x} {y + 26} {x + 46} {y + 10}", 9, "#F2FCFF" if gelo else "#FFF1B8")
        elif desc:
            d = f"M{x - 60} {y + 8} Q{x} {y - 26 - (6 if lado > 0 else 0)} {x + 60} {y + 4} Q{x} {y + 30} {x - 60} {y + 8} Z"
            c += mancha(d, acesa) + (bola(x + 20, y - 6, 11, TINTA, 0) if pecas.momento == "pensando" else bola(x + 34, y + 3, 11, TINTA, 0))
        elif gelo:
            c += f'<ellipse cx="{x}" cy="{y}" rx="46" ry="42" fill="{"#F2FCFE" if pecas.momento == "pensando" else "#F2FCFF"}"/>' + (bola(x + 16, y - 10, 7, TINTA, 0) if pecas.momento == "pensando" else bola(x, y, 7, TINTA, 0))
            c += mancha(f"M{x - 52} {y - 46} H{x + 52} V{y - 20} H{x - 52} Z", sombra)
        else:
            i, o = (x - lado * 56, y + 26), (x + lado * 64, y - 26)
            c += mancha(f"M{i[0]} {i[1]} Q{x - lado * 14} {y - 22} {o[0]} {o[1]} Q{x + lado * 44} {y + 40} {i[0]} {i[1]} Z", acesa)
            c += f'<ellipse cx="{x + 26}" cy="{y - 6}" rx="8" ry="15" fill="{TINTA}"/>' if pecas.momento == "pensando" else f'<ellipse cx="{x + lado * 12}" cy="{y + 5}" rx="8" ry="19" fill="{TINTA}"/>'
        if desc: c += traco(f"M{x - 52} {y - (42 if lado < 0 else 74)} Q{x} {y - (56 if lado < 0 else 100)} {x + 52} {y - (40 if lado < 0 else 72)}", 10, halo)
        elif gelo: c += traco(f"M{x - 46} {y - 50} H{x + 46}", 10, halo)
        else: c += traco(f"M{x - lado * 44} {y - 28} Q{x + lado * 10} {y - 64} {x + lado * 70} {y - 62}", 10, halo)
    # Sorriso.
    def dentes(d, xs, y0, y1, ouro):
        g = forma(d, luva, 6, TINTA) + traco(" ".join(f"M{x} {y0(x):.0f} L{x} {y1(x):.0f}" for x in xs), 5)
        return g + (mancha(ouro, OURO) if ouro else "")
    if gelo:
        c += dentes("M426 547 H574 Q577 566 556 568 H444 Q423 566 426 547 Z", range(450, 575, 25), lambda x: 549, lambda x: 566, None) if fala == MEIA else dentes("M420 540 H580 Q584 574 560 578 H440 Q416 574 420 540 Z", range(445, 580, 27), lambda x: 542, lambda x: 576, None) if fala else traco("M418 556 H582", 12, luva)
    elif desc:
        c += forma("M450 562 Q500 540 556 554 Q550 580 504 581 Q460 580 450 562 Z", luva, 6) + mancha("M470 566 Q504 554 540 562 Q534 572 504 573 Q478 572 470 566 Z", TINTA) if fala == MEIA else forma("M452 556 Q500 528 556 548 Q552 592 504 594 Q458 592 452 556 Z", luva, 6) + mancha("M468 562 Q504 546 542 558 Q536 580 504 582 Q474 580 468 562 Z", TINTA) if fala else traco("M446 566 Q476 546 502 562 Q528 578 560 554", 12, luva)
    else:
        a = pela_boca(fala, 0, 22, 46)
        sup = lambda x: 500 + 66 * (1 - ((x - 500) / 122) ** 2)
        inf = lambda x: 488 + (128 if not fala else 128 + a) * (1 - ((x - 500) / 122) ** 2) + 12
        d = f"M378 490 Q500 {642} 622 490 Q{606} {718 + a * 1.5:.0f} 500 {664 + a * .5:.0f} Q{394} {718 + a * 1.5:.0f} 378 490 Z"
        c += dentes(f"M378 490 Q500 640 622 490 Q600 {646 + a} 500 {646 + a} Q400 {646 + a} 378 490 Z", (), sup, inf, None)
        if fala == MEIA: c += mancha("M418 556 Q500 632 582 556 Q556 642 500 644 Q444 642 418 556 Z", TINTA) + mancha("M462 630 Q500 608 538 630 Q500 644 462 630 Z", ROSA)
        elif fala: c += mancha("M412 548 Q500 632 588 548 Q560 662 500 664 Q440 662 412 548 Z", TINTA) + mancha("M456 640 Q500 612 544 640 Q500 662 456 640 Z", ROSA)
        xs = (420, 446, 473, 500, 527, 554, 580)
        fundo = lambda x: (sup(x) + 26) if fala else 646 - 8 - ((x - 500) / 100) ** 2 * 62
        if not fala:
            c += traco(" ".join(f"M{x} {sup(x) + 2:.0f} L{500 + (x - 500) * .97:.0f} {fundo(x):.0f}" for x in xs), 5)
            c += mancha(f"M530 {sup(530) + 6:.0f} L551 {sup(551) + 6:.0f} L549 {fundo(549) - 2:.0f} L530 {fundo(530) - 1:.0f} Z", OURO)
    s += forma("M402 716 L300 520 C250 640 270 760 330 860 L500 1010 L670 860 C730 760 750 640 700 520 L598 716 Z", forro, T, b)
    s += f'<g transform="rotate({-7 if desc else (4 if sentenca else 0)} 500 690)">{c}</g>'
    s += forma("M300 520 C330 640 390 730 500 800 L452 1110 H330 C318 960 236 800 300 520 Z", toga, T, b) + forma("M700 520 C670 640 610 730 500 800 L548 1110 H670 C682 960 764 800 700 520 Z", toga, T, b)
    s += traco("M322 640 C350 730 410 800 474 838 M678 640 C650 730 590 800 526 838", 8, fio)
    s += traco("M430 822 Q500 900 570 822", 8, fio) + bola(500, 858, 24, fio, 10) + mancha("M486 858 Q500 842 514 858 Q500 874 486 858 Z", TINTA)
    # Luvas.
    anel = lambda x, y: bola(x, y, 13, MENTA, 7)
    if desc:       # uma mão em concha, cochichando; a outra afasta alguém
        s += braco([(720, 950), (836, 880), (742, 668)], toga, "solta", luva, -32, forro, 84, borda=b, e=1.15)
        s += braco([(280, 950), (166, 1060), (150, 900)], toga, "aberta", luva, -8, forro, 84, True, b)
        for x, y, e in ((905, 300, 1), (90, 420, .8), (900, 520, .62)):  # alguém espia?
            s += por(mancha("M-62 4 Q-34 -26 -8 4 Q-34 22 -62 4 Z M62 4 Q34 -26 8 4 Q34 22 62 4 Z", halo) + bola(-34, 1, 7, TINTA, 0) + bola(34, 1, 7, TINTA, 0), x, y, 0, e)
    elif gelo:     # dedos cruzados sobre o balcão
        s += braco([(268, 960), (172, 1080), (334, 1062)], toga, "segura", luva, 78, forro, 84, True, b) + braco([(732, 960), (828, 1080), (666, 1062)], toga, "segura", luva, -78, forro, 84, borda=b)
        for x, y, r in ((170, 300, 44), (846, 250, 54), (880, 560, 32), (120, 600, 28)):
            s += por(traco(" ".join(f"M0 0 L{r * math.cos(k * math.pi / 3):.1f} {r * math.sin(k * math.pi / 3):.1f} M{r * .62 * math.cos(k * math.pi / 3):.1f} {r * .62 * math.sin(k * math.pi / 3):.1f} L{r * .9 * math.cos(k * math.pi / 3 + .4):.1f} {r * .9 * math.sin(k * math.pi / 3 + .4):.1f} M{r * .62 * math.cos(k * math.pi / 3):.1f} {r * .62 * math.sin(k * math.pi / 3):.1f} L{r * .9 * math.cos(k * math.pi / 3 - .4):.1f} {r * .9 * math.sin(k * math.pi / 3 - .4):.1f}" for k in range(6)), 8, "#CFEFFF"), x, y, 15)
    elif sentenca: # martelo de um lado, "contribuição" sumindo do outro
        s += braco([(720, 950), (872, 930), (850, 726)], toga, "segura", luva, -4, forro, 84, borda=b, objeto=martelo(846, 616, 12, .95))
        env = f'<rect x="-84" y="-54" width="168" height="108" rx="10" fill="{CREME}" stroke="{TINTA}" stroke-width="{T}"/>' + traco("M-80 -48 L0 14 L80 -48", 9) + bola(0, 12, 17, ROSA, 8)
        nota = f'<rect x="-66" y="-104" width="132" height="90" rx="8" fill="{MENTA}" stroke="{TINTA}" stroke-width="{T}"/>' + bola(0, -72, 16, MENTA_ESC, 7)
        s += braco([(268, 960), (172, 1080), (334, 1062)], toga, "segura", luva, 66, forro, 84, True, b, por(nota + env, 442, 966, -14))
    else:          # pontas dos dedos juntas
        s += braco([(268, 960), (186, 1090), (398, 1064)], toga, "juntas", luva, 30, forro, 84, True, b) + braco([(732, 960), (814, 1090), (602, 1064)], toga, "juntas", luva, -30, forro, 84, borda=b)
        s += anel(559, 966)
    return s

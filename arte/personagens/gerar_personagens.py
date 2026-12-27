#!/usr/bin/env python3
"""Desenha o Narrador e os juízes (1000x1100, da cintura para cima) no estilo do logo.
Com --unity, copia para Resources/Personagens.
Arquivos: <id>-<expressao>.svg (boca fechada) e <id>-<expressao>-fala.svg (boca aberta).
A base é reta em y=1100: o personagem fica atrás do balcão. Só formas simples, sem texto, filtro
ou recorte, que o importador de SVG da Unity não garante."""
import hashlib, math, re, shutil, sys
from pathlib import Path

AQUI = Path(__file__).parent.resolve()
SVG = AQUI / "svg"
UNITY = AQUI.parents[1] / "jogo/Assets/TribunalZureta/Resources/Personagens"
W, H = 1000, 1100
TINTA, CREME, CREME_ESC, OURO, OURO_ESC, MENTA, MENTA_ESC = "#1F0A1C", "#FFF1D0", "#D9B98A", "#FFB92E", "#E07A1F", "#5FE0BC", "#2E9C7F"
VINHO, ROXO, CARMIM, ROSA = "#5E1A45", "#8A3B78", "#8E1F3D", "#E8476A"
MADEIRA, MADEIRA_CLARA, MADEIRA_ESC = "#A8562A", "#C97A3D", "#6E3218"
T = 12  # contorno


# ---------- peças comuns ----------
def forma(d, cor, t=T, borda=TINTA):
    return f'<path d="{d}" fill="{cor}" stroke="{borda}" stroke-width="{t}" stroke-linejoin="round" stroke-linecap="round"/>'

def mancha(d, cor):
    return f'<path d="{d}" fill="{cor}"/>'

def traco(d, t=T, cor=TINTA):
    return f'<path d="{d}" fill="none" stroke="{cor}" stroke-width="{t}" stroke-linejoin="round" stroke-linecap="round"/>'

def bola(x, y, r, cor, t=T, borda=TINTA):
    return f'<circle cx="{x:.1f}" cy="{y:.1f}" r="{r:.1f}" fill="{cor}"' + (f' stroke="{borda}" stroke-width="{t}"/>' if t else "/>")

def por(corpo, x=0, y=0, g=0, e=1, espelho=False):
    return f'<g transform="translate({x} {y}) rotate({g}) scale({-e if espelho else e} {e})">{corpo}</g>'

def espelhar(corpo):
    return f'<g transform="translate({W} 0) scale(-1 1)">{corpo}</g>'

def tubo(d, larg, cor, t=T, borda=TINTA):
    """Dedo, braço ou cabo: um traço grosso com contorno."""
    return traco(d, larg + 2 * t, borda) + traco(d, larg, cor)

def espiral(cx, cy, r, voltas=1.8, t=7, cor=TINTA, inicio=0.0):
    p = [(cx + r * k / 40 * math.cos(inicio + k / 40 * voltas * 2 * math.pi), cy + r * k / 40 * math.sin(inicio + k / 40 * voltas * 2 * math.pi)) for k in range(41)]
    return traco("M" + " L".join(f"{x:.1f} {y:.1f}" for x, y in p), t, cor)

def brilho(x, y, r, cor=CREME):
    p = [(x + (r if k % 2 == 0 else r * .32) * math.sin(k * math.pi / 4), y - (r if k % 2 == 0 else r * .32) * math.cos(k * math.pi / 4)) for k in range(8)]
    return forma("M" + " L".join(f"{a:.1f} {b:.1f}" for a, b in p) + " Z", cor, 8)

def olho(x, y, rx, ry, pupila=(0, 0), pr=16, tampa=None, fecha=0.0, giro=0.0, cor=CREME, t=10, brilhos=False, baixo=0.0):
    """tampa: cor da pálpebra; fecha: quanto ela desce (0 a 1); giro: graus; baixo: pálpebra inferior."""
    e = f'<ellipse cx="{x}" cy="{y}" rx="{rx}" ry="{ry}"'
    s = f'{e} fill="{cor}"/>' + bola(x + pupila[0], y + pupila[1], pr, TINTA, 0)
    if brilhos:
        s += bola(x + pupila[0] - pr * .3, y + pupila[1] - pr * .38, pr * .32, "#FFFFFF", 0) + bola(x + pupila[0] + pr * .36, y + pupila[1] + pr * .34, pr * .17, "#FFFFFF", 0)
    def aba(f, g, virada):
        a, g = math.asin(2 * f - 1), math.radians(g)
        pt = lambda v: (x + rx * math.cos(v), y + ry * math.sin(v) * virada)
        (xe, ye), (xd, yd) = pt(math.pi - a + g), pt(a + g)
        return forma(f"M{xe:.1f} {ye:.1f} A{rx} {ry} 0 {int(f > .5)} {int(virada > 0)} {xd:.1f} {yd:.1f} Z", tampa, t * .8)
    if baixo: s += aba(baixo, 0, -1)
    if fecha: s += aba(fecha, giro, 1)
    return s + f'{e} fill="none" stroke="{TINTA}" stroke-width="{t}"/>'

def mao(pose, cor, x, y, g=0, e=1.0, espelho=False, borda=TINTA):
    """Mão de quatro dedos com o pulso em (0, 0) e os dedos para cima. Com 'segura', o objeto vai antes, no fundo."""
    dedo = lambda d, l=27: tubo(d, l, cor, 9, borda)
    palma = forma("M-34 4 Q-48 -40 -36 -76 Q0 -96 36 -76 Q46 -36 32 4 Z", cor, 18, borda) + mancha("M-34 4 Q-48 -40 -36 -76 Q0 -96 36 -76 Q46 -36 32 4 Z", cor)
    miolo = mancha("M-32 0 Q-44 -40 -33 -70 Q0 -84 33 -70 Q42 -36 30 0 Z", cor)
    if pose == "aberta":
        s = palma + dedo("M-26 -66 L-46 -122") + dedo("M-9 -72 L-15 -144") + dedo("M10 -72 L17 -142") + dedo("M28 -62 L48 -116", 24) + dedo("M-26 -26 Q-60 -36 -76 -70", 28) + miolo
    elif pose == "juntas":
        s = palma + dedo("M-25 -66 L-22 -122", 24) + dedo("M-8 -72 L-4 -146", 24) + dedo("M10 -72 L15 -142", 24) + dedo("M27 -62 L33 -112", 23) + dedo("M-26 -26 Q-54 -50 -50 -92", 26) + miolo
    elif pose == "aponta":
        s = dedo("M-22 -66 L-28 -158") + palma + dedo("M-2 -74 V-46") + dedo("M22 -70 V-44") + dedo("M-34 -24 Q-18 -44 10 -34", 26)
    elif pose == "segura":
        s = palma + "".join(dedo(f"M{-30 + abs(k - 1.4) * 3:.0f} {-80 + k * 24} H{26 - abs(k - 1.4) * 4:.0f}", 19) for k in range(4)) + dedo("M36 -10 Q46 -44 22 -64", 23)
    elif pose == "solta":
        s = palma + dedo("M-26 -62 Q-44 -94 -36 -128", 25) + dedo("M-9 -70 Q-18 -112 -4 -142", 25) + dedo("M10 -70 Q8 -112 24 -134", 25) + dedo("M28 -60 Q36 -88 52 -106", 23) + dedo("M-26 -24 Q-58 -40 -60 -78", 26) + miolo
    return por(s, x, y, g, e, espelho)

def braco(pontos, cor, pose, pele, g, punho=CREME, larg=104, espelho=False, borda=TINTA, objeto="", e=1.1):
    """Ombro, cotovelo e pulso. O ombro fica dentro do tronco e sem contorno, para emendar na toga."""
    d = "M" + " L".join(f"{x} {y}" for x, y in pontos)
    (x0, y0), (x, y), r = pontos[0], pontos[-1], math.radians(g)
    risco = lambda l, c: f'<path d="{d}" fill="none" stroke="{c}" stroke-width="{l}" stroke-linejoin="round"/>'
    return (risco(larg + 2 * T, borda) + bola(x0, y0, larg / 2, cor, 0) + risco(larg, cor) + objeto
            + mao(pose, pele, round(x + 16 * math.sin(r), 1), round(y - 16 * math.cos(r), 1), g, e, espelho)
            + por(f'<rect x="{-larg / 2 - 8}" y="-18" width="{larg + 16}" height="38" rx="14" fill="{punho}" stroke="{borda}" stroke-width="{T}"/>', x, y, g))

def martelo(x, y, g, e=1.0):
    c = f'stroke="{TINTA}" stroke-width="{T / e:.1f}" stroke-linejoin="round"'
    return por(f'<rect x="-15" y="-150" width="30" height="230" rx="14" fill="{MADEIRA}" {c}/><rect x="-86" y="-216" width="172" height="100" rx="20" fill="{MADEIRA}" {c}/><rect x="-60" y="-206" width="120" height="16" rx="8" fill="{MADEIRA_CLARA}"/>'
               f'<rect x="-108" y="-224" width="38" height="116" rx="14" fill="{OURO}" {c}/><rect x="70" y="-224" width="38" height="116" rx="14" fill="{OURO}" {c}/>', x, y, g, e)

def paragrafo(x, y, g, e, cor):
    return por(traco("M13 -23 C7 -35 -14 -33 -14 -20 C-14 -5 16 -6 16 9 C16 18 7 21 0 18 M-13 22 C-7 35 14 33 14 20 C14 5 -16 6 -16 -9 C-16 -18 -7 -21 0 -18", 5.5, cor), x, y, g, e)

def babado(x, y, larg, alt, n, cor=CREME, sombra=CREME_ESC):
    """Jabô de pregas, abrindo para baixo."""
    s = ""
    for k in range(n):
        a, b = -larg / 2 + larg * k / n, -larg / 2 + larg * (k + 1) / n
        s += forma(f"M{a * .42:.1f} 0 L{a:.1f} {alt - abs(a) * .35:.1f} Q{(a + b) / 2:.1f} {alt + 22 - abs(a + b) * .17:.1f} {b:.1f} {alt - abs(b) * .35:.1f} L{b * .42:.1f} 0 Z", cor if k % 2 == 0 else sombra, 8)
    return por(s, x, y)


# ---------- Incisório Vírgulus: papel ----------
def incisorio(exp, fala):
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
        if feliz:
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
    if fala:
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


# ---------- Dramélio Faniquito: água ----------
def bezier(p, t):
    u = 1 - t
    return tuple(u**3 * p[0][i] + 3 * u * u * t * p[1][i] + 3 * u * t * t * p[2][i] + t**3 * p[3][i] for i in (0, 1))

def gota(x, y, e, cor, g=0):
    return por(forma("M0 -34 C6 -12 24 0 24 18 A24 24 0 0 1 -24 18 C-24 0 -6 -12 0 -34 Z", cor, 9) + traco("M-10 18 Q-9 28 0 30", 6, "#FFFFFF"), x, y, g, e)

def dramelio(exp, fala):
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
    if fala:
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


# ---------- Corúncio Espreitov: sombra ----------
def coruncio(exp, fala):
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
        if desc:
            d = f"M{x - 60} {y + 8} Q{x} {y - 26 - (6 if lado > 0 else 0)} {x + 60} {y + 4} Q{x} {y + 30} {x - 60} {y + 8} Z"
            c += mancha(d, "#FFF1B8") + bola(x + 34, y + 3, 11, TINTA, 0)
        elif gelo:
            c += f'<ellipse cx="{x}" cy="{y}" rx="46" ry="42" fill="#F2FCFF"/>' + bola(x, y, 7, TINTA, 0)
            c += mancha(f"M{x - 52} {y - 46} H{x + 52} V{y - 20} H{x - 52} Z", sombra)
        else:
            i, o = (x - lado * 56, y + 26), (x + lado * 64, y - 26)
            c += mancha(f"M{i[0]} {i[1]} Q{x - lado * 14} {y - 22} {o[0]} {o[1]} Q{x + lado * 44} {y + 40} {i[0]} {i[1]} Z", "#FFF1B8")
            c += f'<ellipse cx="{x + lado * 12}" cy="{y + 5}" rx="8" ry="19" fill="{TINTA}"/>'
        if desc: c += traco(f"M{x - 52} {y - (42 if lado < 0 else 74)} Q{x} {y - (56 if lado < 0 else 100)} {x + 52} {y - (40 if lado < 0 else 72)}", 10, halo)
        elif gelo: c += traco(f"M{x - 46} {y - 50} H{x + 46}", 10, halo)
        else: c += traco(f"M{x - lado * 44} {y - 28} Q{x + lado * 10} {y - 64} {x + lado * 70} {y - 62}", 10, halo)
    # Sorriso.
    def dentes(d, xs, y0, y1, ouro):
        g = forma(d, luva, 6, TINTA) + traco(" ".join(f"M{x} {y0(x):.0f} L{x} {y1(x):.0f}" for x in xs), 5)
        return g + (mancha(ouro, OURO) if ouro else "")
    if gelo:
        c += dentes("M420 540 H580 Q584 574 560 578 H440 Q416 574 420 540 Z", range(445, 580, 27), lambda x: 542, lambda x: 576, None) if fala else traco("M418 556 H582", 12, luva)
    elif desc:
        c += forma("M452 556 Q500 528 556 548 Q552 592 504 594 Q458 592 452 556 Z", luva, 6) + mancha("M468 562 Q504 546 542 558 Q536 580 504 582 Q474 580 468 562 Z", TINTA) if fala else traco("M446 566 Q476 546 502 562 Q528 578 560 554", 12, luva)
    else:
        a = 46 if fala else 0
        sup = lambda x: 500 + 66 * (1 - ((x - 500) / 122) ** 2)
        inf = lambda x: 488 + (128 if not fala else 128 + a) * (1 - ((x - 500) / 122) ** 2) + 12
        d = f"M378 490 Q500 {642} 622 490 Q{606} {718 + a * 1.5:.0f} 500 {664 + a * .5:.0f} Q{394} {718 + a * 1.5:.0f} 378 490 Z"
        c += dentes(f"M378 490 Q500 640 622 490 Q600 {646 + a} 500 {646 + a} Q400 {646 + a} 378 490 Z", (), sup, inf, None)
        if fala: c += mancha("M412 548 Q500 632 588 548 Q560 662 500 664 Q440 662 412 548 Z", TINTA) + mancha("M456 640 Q500 612 544 640 Q500 662 456 640 Z", ROSA)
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


# ---------- Narrador: microfone de rádio antigo (proposta) ----------
def narrador(exp, fala):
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
    c += (forma("M456 536 Q500 520 544 536 Q540 582 500 584 Q460 582 456 536 Z", TINTA, 8) + mancha("M474 570 Q500 552 526 570 Q500 582 474 570 Z", ROSA)) if fala else traco("M456 548 H544", 12)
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


def para_unity(nome):
    """Copia o SVG e, se for novo, cria o .meta com a mesma importação dos símbolos das conquistas."""
    meta = lambda p: p.with_name(p.name + ".meta")
    guid = lambda p: hashlib.md5(f"TribunalZureta/{p.name}".encode()).hexdigest()
    if not UNITY.exists():
        UNITY.mkdir(parents=True)
        meta(UNITY).write_text(re.sub(r"guid: \w+", f"guid: {guid(UNITY)}", meta(UNITY.parent / "Conquistas").read_text()))
    destino = UNITY / nome
    if not meta(destino).exists():
        modelo = sorted((UNITY.parent / "Conquistas").glob("*.svg.meta"))[0].read_text()
        meta(destino).write_text(re.sub(r"guid: \w+", f"guid: {guid(destino)}", modelo, count=1))
    shutil.copy(SVG / nome, destino)

PERSONAGENS = {  # a primeira expressão é a de repouso
    "narrador": (narrador, ("calmo", "lendo")),
    "incisorio-virgulus": (incisorio, ("calmo", "feliz", "irritado", "sentenca")),
    "dramelio-faniquito": (dramelio, ("calmo", "emocionado", "ofendido", "sentenca")),
    "coruncio-espreitov": (coruncio, ("calmo", "desconfiado", "gelado", "sentenca")),
}

if __name__ == "__main__":
    SVG.mkdir(exist_ok=True)
    previa, lin = "", 0
    for id_, (desenhar, expressoes) in PERSONAGENS.items():
        for col, exp in enumerate(expressoes):
            for k, fala in enumerate((False, True)):
                corpo = desenhar(exp, fala)
                nome = f"{id_}-{exp}{'-fala' if fala else ''}.svg"
                (SVG / nome).write_text(f'<svg xmlns="http://www.w3.org/2000/svg" width="{W}" height="{H}" viewBox="0 0 {W} {H}">\n{corpo}\n</svg>\n')
                if "--unity" in sys.argv: para_unity(nome)
                previa += f'<svg x="{(col * 2 + k) * 500}" y="{lin * 550}" width="500" height="550" viewBox="0 0 {W} {H}">{corpo}</svg>'
        lin += 1
    (AQUI / "previa.svg").write_text(f'<svg xmlns="http://www.w3.org/2000/svg" width="4000" height="2200" viewBox="0 0 4000 2200"><rect width="4000" height="2200" fill="{VINHO}"/>{previa}</svg>')

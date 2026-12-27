"""Sortêncio Dadívio. A ficha está em docs/personagens/sortencio-dadivio/ficha.md."""
import math
from pecas_de_juiz import *

EXPRESSOES = ("calmo", "sortudo", "azarado", "sentenca")   # a primeira é a de repouso


def desenhar(exp, fala):
    sorte, azar, sentenca = exp == "sortudo", exp == "azarado", exp == "sentenca"
    face, topo_, lado_ = ("#B9C4DC", "#D8DFEE", "#8795B8") if azar else ("#FFF6E8", "#FFFFFF", "#E0C9B4")
    pinta = "#3A4A78" if azar else "#D8283C"
    cor, cor_esc = "#1F6B4A", "#134A33"
    s = ""
    if sorte: s += "".join(por(bola(0, 0, 36, OURO) + bola(0, 0, 22, "#FFE09A", 5), x, y, 0, e) for x, y, e in ((140, 200, 1), (860, 150, 1.1), (90, 430, .8), (910, 420, .9), (240, 70, .7)))
    if azar: s += fumaca(500, 70, 1.7, "#5B5670") + raio(330, 150, .7, 14) + raio(690, 160, .7, -10) + "".join(suor(x, y, .6) for x, y in ((190, 260), (830, 250), (140, 420), (880, 430)))
    s += toga(cor, cor_esc, CARMIM, None)
    naipe = lambda k: [forma("M0 34 C-50 -4 -36 -40 -12 -34 Q0 -30 0 -16 Q0 -30 12 -34 C36 -40 50 -4 0 34 Z", ROSA, 7), forma("M0 -40 L30 0 L0 40 L-30 0 Z", ROSA, 7)][k]
    s += forma("M392 776 H608 L570 1110 H430 Z", CREME) + pescoco(face, lado_, 120, 680) + por(naipe(0), 500, 960) + por(naipe(1), 500, 1050, 0, .8) + forma("M500 836 L404 794 Q390 838 404 884 Z", CARMIM) + forma("M500 836 L596 794 Q610 838 596 884 Z", CARMIM) + bola(500, 838, 24, ROSA, 10)
    c = laterais(238, (390, 476, 562), 44)
    c += forma("M288 290 L372 200 H748 L690 290 Z", topo_) + forma("M690 290 L748 200 V610 L690 716 Z", lado_)
    c += f'<rect x="282" y="284" width="414" height="438" rx="52" fill="{face}" stroke="{TINTA}" stroke-width="{T}"/>'
    c += "".join(f'<ellipse cx="{x}" cy="{y}" rx="15" ry="26" fill="{pinta}"/>' for x, y in ((720, 330), (720, 450), (720, 570)))
    c += "".join(bola(x, y, 25, pinta, 0) for x, y in ((336, 344), (642, 344), (336, 662), (642, 662)))
    est = "feliz" if sorte else "triste" if azar else "fecha" if sentenca else None
    if est: c += olhos(468, 82, 52, 54, est, face, 17, cx=490)
    else: c += olho(408, 468, 52, 54, (12, 0), 17, face, .2) + olho(572, 468, 52, 40, (12, 0), 17, face, .42)
    c += sobr(384, 82, -10 if azar else 4, 18 if azar else -6, 46, 19, cx=490) + mancha("M470 540 Q490 520 510 540 Q490 564 470 540 Z", pinta)
    c += boca(590, "sorriso" if not (azar or sentenca) else "onda" if azar else "torto", fala, 70, 490)
    # Viseira de crupiê e cachos.
    c += "".join(cacho(x, y, 42) for x, y in ((350, 232), (436, 190), (524, 176), (612, 190), (696, 226)))
    c += forma("M282 300 Q490 220 696 300 L720 350 Q490 268 258 350 Z", "#2FA56F")
    s += cabeca(c, 8 if sorte else -5 if azar else 0)
    dado = lambda x, y, g, n: por(f'<rect x="-46" y="-46" width="92" height="92" rx="18" fill="{BRANCO}" stroke="{TINTA}" stroke-width="{T}"/>' + "".join(bola(a, b, 9, "#D8283C", 0) for a, b in ((-22, -22), (22, 22), (0, 0), (22, -22), (-22, 22))[:n]), x, y, g)
    luva = CREME
    s += bate(cor, luva, CARMIM) if sentenca else membro(1, "aberta", cor, luva, CARMIM) + dado(850, 520, 20, 5) + dado(930, 600, -14, 3) if sorte else membro(1, "peito", cor, luva, CARMIM)
    cartas = "".join(por(f'<rect x="-46" y="-140" width="92" height="140" rx="12" fill="{BRANCO}" stroke="{TINTA}" stroke-width="10"/>' + por(naipe(k % 2), 0, -84, 0, .8), 654, 1050, -30 + k * 24) for k in range(3))
    return s + membro(-1, "baixo", cor, luva, CARMIM, cartas)

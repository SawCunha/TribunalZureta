"""Dubitônio Talvezes. A ficha está em docs/personagens/dubitonio-talvezes/ficha.md."""
import math
from pecas_de_juiz import *

EXPRESSOES = ("calmo", "dividido", "pendendo", "sentenca")   # a primeira é a de repouso


def desenhar(exp, fala):
    div, pende, sentenca = exp == "dividido", exp == "pendendo", exp == "sentenca"
    metal, esc, claro = "#E9B23C", "#B87A1E", "#FFE09A"
    cor, cor_esc = "#3F5E8C", "#2A3F63"
    s = toga(cor, cor_esc, PRATA)
    s += f'<rect x="466" y="640" width="68" height="150" fill="{metal}" stroke="{TINTA}" stroke-width="{T}"/>' + forma("M420 772 H580 L600 810 H400 Z", metal)
    g = {"dividido": 9, "pendendo": -17, "sentenca": 0}.get(exp, 3)
    # Pratos presos na barra, sempre na vertical.
    for l in (-1, 1):
        a = math.radians(g)
        x, y = 500 + l * 330 * math.cos(a), 190 + l * 330 * math.sin(a)
        s += traco(f"M{x:.0f} {y:.0f} L{x - 88:.0f} {y + 210:.0f} M{x:.0f} {y:.0f} L{x + 88:.0f} {y + 210:.0f} M{x:.0f} {y:.0f} V{y + 210:.0f}", 9, OURO_ESC)
        carga = por(folha(0, 0, 0, .55), x, y + 160, -8) if l < 0 else por(bola(0, 0, 42, ROSA) + traco("M-14 -10 Q0 -26 14 -10", 7, CREME), x, y + 170)
        s += carga + forma(f"M{x - 106:.0f} {y + 206:.0f} H{x + 106:.0f} Q{x + 80:.0f} {y + 276:.0f} {x:.0f} {y + 276:.0f} Q{x - 80:.0f} {y + 276:.0f} {x - 106:.0f} {y + 206:.0f} Z", metal) + traco(f"M{x - 70:.0f} {y + 230:.0f} Q{x - 50:.0f} {y + 254:.0f} {x - 20:.0f} {y + 258:.0f}", 8, claro)
    barra = f'<rect x="150" y="174" width="700" height="34" rx="17" fill="{metal}" stroke="{TINTA}" stroke-width="{T}"/>' + traco("M190 184 H440", 7, claro) + bola(170, 191, 26, OURO_ESC) + bola(830, 191, 26, OURO_ESC)
    s += f'<g transform="rotate({g} 500 190)">{barra}</g>'
    c = laterais(172, (370, 452, 534), 42)
    c += bola(500, 460, 186, metal) + mancha("M590 298 A186 186 0 0 1 500 646 C610 600 650 420 590 298 Z", esc) + bola(500, 460, 186, "none") + traco("M356 400 Q384 330 440 306", 13, claro)
    if div: c += olho(424, 440, 54, 56, (-24, 0), 17, metal, .2) + olho(576, 440, 54, 56, (24, 0), 17, metal, .2)
    else: c += olhos(440, 76, 54, 56, "susto" if pende else "fecha" if sentenca else "calmo", metal, 17, (-16, 8) if pende else (0, 0))
    c += sobr(362, 76, -14, 12, 44, 18) if not div else traco("M380 340 Q424 316 468 344 M532 372 Q576 366 620 374", 18)
    c += boca(556, "onda" if div or pende else "torto" if not sentenca else "reto", fala, 54)
    c += touca(150, 214, 344, cachos=5, r=36)
    s += cabeca(c, g * .3)
    if pende: s += suor(330, 300, .9, -16) + suor(676, 330, .8, 16)
    luva = CREME
    if sentenca: return s + bate(cor, luva, PRATA) + membro(-1, "peito", cor, luva, PRATA)
    return s + (membro(1, "aberta", cor, luva, PRATA) + membro(-1, "aberta", cor, luva, PRATA) if div else membro(1, "peito", cor, luva, PRATA) + membro(-1, "aponta" if pende else "peito", cor, luva, PRATA))

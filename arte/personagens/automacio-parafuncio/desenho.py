"""Automácio Parafúncio. A ficha está em docs/personagens/automacio-parafuncio/ficha.md."""
import math
import pecas
from pecas_de_juiz import *

EXPRESSOES = ("calmo", "atualizando", "pane", "sentenca")   # a primeira é a de repouso


def desenhar(exp, fala):
    atu, pane, sentenca = exp == "atualizando", exp == "pane", exp == "sentenca"
    metal, esc, claro = ("#D98A78", "#A85A55", "#F2B9A6") if pane else ("#8FB3B0", "#5F8886", "#C9E2DC")
    cor, cor_esc, visor = "#4A4460", "#312C44", "#16302E"
    s = "".join(fumaca(x, y, e, "#8D8596") for x, y, e in ((210, 150, .9), (780, 110, 1.1), (870, 300, .6))) if pane else ""
    s += toga(cor, cor_esc, MENTA_ESC, None)
    s += forma("M412 760 H588 V1110 H412 Z", metal) + "".join(bola(500, y, 20, k, 8) for y, k in ((850, ROSA), (920, OURO), (990, MENTA))) + traco("M440 1050 H560 M440 1080 H560", 9)
    s += "".join(f'<rect x="{440 - k * 4}" y="{690 + k * 30}" width="{120 + k * 8}" height="30" rx="14" fill="{esc}" stroke="{TINTA}" stroke-width="10"/>' for k in range(3))
    cobre = "#E39A5C"
    c = laterais(228, (300, 392, 484, 576), 46, cobre)
    c += f'<rect x="298" y="240" width="404" height="456" rx="54" fill="{metal}" stroke="{TINTA}" stroke-width="{T}"/>' + mancha("M640 246 H652 Q696 252 696 300 V640 Q696 684 652 690 H640 Z", esc) + traco("M330 300 Q334 274 362 272 H420", 11, claro)
    c += "".join(bola(x, y, 13, claro, 7) + traco(f"M{x - 6} {y - 6} L{x + 6} {y + 6}", 4) for x in (334, 666) for y in (640, 370))
    c += f'<rect x="346" y="340" width="308" height="160" rx="40" fill="{visor}" stroke="{TINTA}" stroke-width="{T}"/>'
    luz = "#FF6B5E" if pane else "#7CF5D2"
    if atu:
        for x in (428, 572):
            c += "".join(bola(x + 38 * math.cos(k * math.pi / 4), 420 + 38 * math.sin(k * math.pi / 4), 4 + k * 1.1, luz, 0) for k in range(8))
    elif pane: c += "".join(traco(f"M{x - 30} 392 L{x + 30} 448 M{x + 30} 392 L{x - 30} 448", 17, luz) for x in (428, 572))
    elif sentenca: c += "".join(traco(f"M{x - 34} 426 H{x + 34}", 18, luz) for x in (428, 572))
    elif pecas.momento == "pensando": c += bola(428, 420, 44.5, luz, 0) + bola(572, 420, 34.5, luz, 0) + bola(444, 400, 17, visor, 0) + bola(584, 406, 14, visor, 0)
    else: c += bola(428, 420, 44, luz, 0) + bola(572, 420, 34, luz, 0) + bola(436, 424, 17, visor, 0) + bola(576, 424, 14, visor, 0)
    c += traco("M376 366 L396 354 H440", 7, "#4F7F7A")
    # Boca de alto-falante.
    c += f'<rect x="396" y="556" width="208" height="{pela_boca(fala, 60, 78, 96)}" rx="22" fill="{TINTA}" stroke="{TINTA}" stroke-width="10"/>'
    if atu: c += f'<rect x="412" y="572" width="{pela_boca(fala, 96, 122, 150)}" height="28" rx="10" fill="{luz}"/>'
    elif fala == MEIA: c += traco("M424 596 L450 582 L476 610 L502 580 L528 612 L554 584 L578 596", 9, luz)
    elif fala: c += traco("M424 604 L450 578 L476 628 L502 574 L528 630 L554 582 L578 604", 9, luz)
    else: c += traco("M420 586 H580", 9, luz) if not pane else traco("M420 586 L450 572 L480 600 L510 572 L540 600 L580 580", 9, luz)
    # Peruca de molas de cobre e antena.
    c += traco("M500 190 V90", 28) + traco("M500 190 V90", 10, esc) + bola(500, 76, 30, ROSA if not atu else OURO)
    c += "".join(cacho(x, y, 44, cobre) for x, y in ((320, 238), (404, 200), (500, 186), (596, 200), (680, 238)))
    s += cabeca(c, 7 if pane else -4 if atu else 0)
    if pane: s += raio(170, 420, .9, -16) + raio(850, 470, 1, 16) + raio(300, 90, .6, 30)
    if atu: s += traco("M590 60 Q620 76 590 100 M624 40 Q672 76 624 118 M410 60 Q380 76 410 100 M376 40 Q328 76 376 118", 11, OURO)
    s += bate(cor, metal, MENTA_ESC) if sentenca else membro(1, "aberta", cor, metal, MENTA_ESC) if pane else membro(1, "peito", cor, metal, MENTA_ESC)
    chave = por(forma("M-16 120 V-60 Q-52 -80 -46 -132 L-16 -110 H16 L46 -132 Q52 -80 16 -60 V120 Z", PRATA), 656, 990, -22)
    return s + membro(-1, "baixo", cor, metal, MENTA_ESC, chave)

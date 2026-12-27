"""Cores e formas comuns aos desenhos dos casos, no estilo do logo. Sem letras: o jogo tem quatro idiomas."""
import math

TINTA, CREME, CREME_ESC, OURO, OURO_ESC = "#1F0A1C", "#FFF1D0", "#D9B98A", "#FFB92E", "#E07A1F"
MENTA, MENTA_ESC, ROSA, CARMIM, CARMIM_ESC = "#5FE0BC", "#2E9C7F", "#E8476A", "#8E1F3D", "#6B1531"
VINHO, VINHO_CLARO, ROXO, AZUL, AZUL_ESC = "#4A1238", "#5E1A45", "#8A3B78", "#6FB7E8", "#3E7DB5"
MADEIRA, MADEIRA_CLARA, MADEIRA_ESC = "#A8562A", "#C97A3D", "#6E3218"
CINZA, CINZA_CLARO, CINZA_ESC, BRANCO = "#8D9AB0", "#C3CCDA", "#5D6880", "#FFFFFF"
GROSSO = 9
fechado = None   # com uma cor, todo olho sai fechado: é o quadro de piscar


def _t(largura):
    return f' stroke="{TINTA}" stroke-width="{largura}" stroke-linejoin="round" stroke-linecap="round"' if largura else ""

def forma(d, cor, t=GROSSO): return f'<path d="{d}" fill="{cor}"{_t(t)}/>'
def linha(d, t=GROSSO, cor=TINTA): return f'<path d="{d}" fill="none" stroke="{cor}" stroke-width="{t}" stroke-linejoin="round" stroke-linecap="round"/>'
def circ(x, y, r, cor, t=GROSSO): return f'<circle cx="{x}" cy="{y}" r="{r}" fill="{cor}"{_t(t)}/>'
def elip(x, y, rx, ry, cor, t=GROSSO): return f'<ellipse cx="{x}" cy="{y}" rx="{rx}" ry="{ry}" fill="{cor}"{_t(t)}/>'
def caixa(x, y, w, h, r, cor, t=GROSSO): return f'<rect x="{x}" y="{y}" width="{w}" height="{h}" rx="{r}" fill="{cor}"{_t(t)}/>'
def girar(corpo, g, x=200, y=200): return f'<g transform="rotate({g} {x} {y})">{corpo}</g>'
def por(corpo, x, y, e=1, g=0): return f'<g transform="translate({x} {y}) rotate({g}) scale({e})">{corpo}</g>'

def mistura(a, b, t):
    n = lambda c: [int(c[i:i + 2], 16) for i in (1, 3, 5)]
    return "#" + "".join(f"{round(p + (q - p) * t):02X}" for p, q in zip(n(a), n(b)))

def olho(x, y, r, dx=0, dy=0, palpebra=None, corte=0.0):
    """dx e dy, de -1 a 1, dizem para onde olha. A pálpebra cobre a fração `corte` do olho."""
    if fechado:
        return circ(x, y, r, palpebra or fechado, 7) + linha(f"M{x - r * .55:.1f} {y + r * .1:.1f} Q{x} {y + r * .5:.1f} {x + r * .55:.1f} {y + r * .1:.1f}", 6)
    s = circ(x, y, r, CREME, 7) + circ(round(x + dx * r * .45, 1), round(y + dy * r * .45, 1), round(r * .42, 1), TINTA, 0)
    if palpebra:
        yc = r * (2 * corte - 1)
        m = math.sqrt(max(r * r - yc * yc, 0))
        s += forma(f"M{x - m:.1f} {y + yc:.1f} A{r} {r} 0 {int(corte > .5)} 1 {x + m:.1f} {y + yc:.1f} Z", palpebra, 7)
    return s

def olhos(x, y, r, vao, dx=0, dy=0, palpebra=None, corte=0.0):
    return olho(x - vao, y, r, dx, dy, palpebra, corte) + olho(x + vao, y, r, dx, dy, palpebra, corte)

def espiral(x, y, r, voltas=2.4, t=6, cor=TINTA):
    p = [(x + r * k / 50 * math.cos(k / 50 * voltas * 2 * math.pi), y + r * k / 50 * math.sin(k / 50 * voltas * 2 * math.pi)) for k in range(51)]
    return linha("M" + " L".join(f"{a:.1f} {b:.1f}" for a, b in p), t, cor)

def olho_zureta(x, y, r): return circ(x, y, r, CREME, 7) + espiral(x, y, r * .72)

def oculos(x, y, r, vao, cor=TINTA):
    return "".join(forma(f"M{x + s * vao - r} {y - r * .6} H{x + s * vao + r} Q{x + s * vao + r} {y + r} {x + s * vao} {y + r} Q{x + s * vao - r} {y + r} {x + s * vao - r} {y - r * .6} Z", cor, 7)
                   + linha(f"M{x + s * vao - r * .5} {y - r * .1} L{x + s * vao - r * .1} {y - r * .3}", 6, CREME) for s in (-1, 1)) + linha(f"M{x - vao + r} {y - r * .4} H{x + vao - r}", 9)

def sorriso(x, y, w, h, t=8): return linha(f"M{x - w} {y} Q{x} {y + h} {x + w} {y}", t)
def boca(x, y, w, h):
    return forma(f"M{x - w} {y} Q{x} {y + h * .3} {x + w} {y} Q{x + w * .8} {y + h} {x} {y + h} Q{x - w * .8} {y + h} {x - w} {y} Z", CARMIM_ESC, 7) + forma(f"M{x - w * .45} {y + h * .8} Q{x} {y + h * .5} {x + w * .45} {y + h * .8} Q{x} {y + h} {x - w * .45} {y + h * .8} Z", ROSA, 0)

def gravata(x, y, e=1, cor=CARMIM):
    return por(forma("M-16 0 H16 L10 22 H-10 Z", cor, 7 / e) + forma("M-10 22 H10 L22 84 L0 106 L-22 84 Z", cor, 7 / e), x, y, e)

def papel(x, y, w, h, linhas=3, cor=CREME, g=0):
    passo = h / (linhas + 1.6)
    s = caixa(x, y, w, h, 7, cor) + "".join(linha(f"M{x + w * .17:.0f} {y + passo * (k + 1):.0f} H{x + w * (.83 if k % 2 == 0 else .62):.0f}", 6, CREME_ESC) for k in range(linhas))
    return girar(s, g, x + w / 2, y + h / 2) if g else s

def pata(x, y, e=1, cor=TINTA): return por("".join(linha(f"M0 14 L{a} -14", 6, cor) for a in (-14, 0, 14)) + linha("M0 14 V24", 6, cor), x, y, e)
def carimbo(x, y, r, cor=ROSA, g=-12): return girar(circ(x, y, r, cor, 6) + f'<circle cx="{x}" cy="{y}" r="{r * .66:.1f}" fill="none" stroke="{CREME}" stroke-width="4"/>' + linha(f"M{x - r * .3} {y} L{x - r * .05} {y + r * .25} L{x + r * .35} {y - r * .25}", 6, CREME), g, x, y)
def gota(x, y, e=1, cor=AZUL, t=7): return por(forma("M0 -26 Q22 4 18 14 Q14 28 0 28 Q-14 28 -18 14 Q-22 4 0 -26 Z", cor, t), x, y, e)
def coracao(x, y, e=1, cor=ROSA): return por(forma("M0 24 Q-34 0 -24 -18 Q-10 -30 0 -10 Q10 -30 24 -18 Q34 0 0 24 Z", cor, 7), x, y, e)
def brilho(x, y, r, cor=CREME, t=6):
    p = " L".join(f"{x + (r if k % 2 == 0 else r * .32) * math.sin(k * math.pi / 4):.1f} {y - (r if k % 2 == 0 else r * .32) * math.cos(k * math.pi / 4):.1f}" for k in range(8))
    return forma(f"M{p} Z", cor, t)
def nota(x, y, e=1, cor=CREME): return por(linha("M0 20 V-34 L34 -44 V10", 9, cor) + elip(-11, 22, 13, 10, cor, 0) + elip(23, 12, 13, 10, cor, 0), x, y, e)
def mala(cor, faixa, y=170):
    return (linha(f"M160 {y} V{y - 34} Q160 {y - 48} 174 {y - 48} H226 Q240 {y - 48} 240 {y - 34} V{y}", 26) + linha(f"M160 {y} V{y - 34} Q160 {y - 48} 174 {y - 48} H226 Q240 {y - 48} 240 {y - 34} V{y}", 10, OURO)
            + caixa(50, y, 300, 370 - y, 26, cor) + caixa(92, y, 28, 370 - y, 0, faixa, 6) + caixa(280, y, 28, 370 - y, 0, faixa, 6) + caixa(88, y + 34, 36, 28, 6, OURO, 6) + caixa(276, y + 34, 36, 28, 6, OURO, 6))

#!/usr/bin/env python3
"""Gera os SVG do logo e do cenário da abertura. As letras vêm do VectorCraft (fonte/*.svg)."""
import json, math, re
from pathlib import Path

AQUI = Path(__file__).parent
SAIDA = AQUI / "svg"
W, H = 1920, 1080
TINTA, CREME, OURO, OURO_ESC = "#1F0A1C", "#FFF1D0", "#FFB92E", "#E07A1F"
FUNDO, RAIO, CORTINA, CORTINA_ESC = "#4A1238", "#5E1A45", "#8E1F3D", "#6B1531"
MADEIRA, MADEIRA_CLARA, MADEIRA_ESC, MENTA = "#A8562A", "#C97A3D", "#6E3218", "#5FE0BC"
LOGO = (960, 285)  # centro do logo na tela de 1920x1080
ESCALA = .8        # do desenho original para a tela


def letras(arquivo, ordem):
    """Devolve {letra: (d, x0, y0, x1, y1)} dos contornos do VectorCraft."""
    texto = (AQUI / "fonte" / arquivo).read_text()
    saida = {}
    for letra, m in zip(ordem, re.finditer(r'<path d="([^"]+)"|<polygon points="([^"]+)"', texto)):
        d = m[1] or "M" + " L".join(p.replace(",", " ") for p in m[2].split()) + " Z"
        n = [float(v) for v in re.findall(r"-?\d+\.?\d*", d)]
        saida[letra] = (d, min(n[::2]), min(n[1::2]), max(n[::2]), max(n[1::2]))
    return saida


def svg(nome, w, h, corpo, escala=1):
    (SAIDA / f"{nome}.svg").write_text(
        f'<svg xmlns="http://www.w3.org/2000/svg" width="{w * escala:g}" height="{h * escala:g}" viewBox="0 0 {w} {h}">\n{corpo}\n</svg>\n')


def bloco(d, transf, esc, cor, sombra, borda, fundo):
    """Letra de recorte: contorno grosso, lateral escura e face."""
    b = borda / esc
    return (f'<g transform="{transf}">'
            f'<path d="{d}" transform="translate(0 {fundo / esc:.2f})" fill="{TINTA}" stroke="{TINTA}" stroke-width="{b:.2f}" stroke-linejoin="round"/>'
            f'<path d="{d}" fill="{TINTA}" stroke="{TINTA}" stroke-width="{b:.2f}" stroke-linejoin="round"/>'
            f'<path d="{d}" transform="translate(0 {fundo * .55 / esc:.2f})" fill="{sombra}"/>'
            f'<path d="{d}" fill="{cor}"/></g>')


def tribunal():
    g, esc, x, partes = letras("letras-tribunal.svg", "ABILNRTU"), 0.17, 30.0, []
    for c in "TRIBUNAL":
        d, x0, y0, x1, _ = g[c]
        partes.append(bloco(d, f"translate({x - x0 * esc:.2f} {26 - 222 * esc:.2f}) scale({esc})", esc, CREME, "#D9B98A", 22, 12))
        x += (x1 - x0) * esc + 13
    w = round(x - 13 + 30)
    svg("tribunal", w, 200, "\n".join(partes), ESCALA)
    return w


def zureta():
    g, esc, pecas, x = letras("letras-zureta.svg", "AERTUZ"), 0.36, [], 0.0
    giro, sobe = [-9, 6, -5, 8, -7, 7], [8, -10, 12, -6, 10, -4]
    for i, c in enumerate("ZURETA"):
        d, x0, y0, x1, y1 = g[c]
        w, h, m = (x1 - x0) * esc, (y1 - y0) * esc, 60
        cx, cy = (x0 + x1) / 2, (y0 + y1) / 2
        lado_w, lado_h = round(w + 2 * m), round(h + 2 * m)
        svg(f"zureta-{i}", lado_w, lado_h,
            bloco(d, f"translate({lado_w / 2} {lado_h / 2}) rotate({giro[i]}) scale({esc}) translate({-cx} {-cy})", esc, OURO, OURO_ESC, 30, 18), ESCALA)
        pecas.append([x + w / 2, sobe[i], lado_w, lado_h])
        x += w - 2
    for p in pecas:
        p[0] -= x / 2
    return pecas


def espiral(cx, cy, r, voltas=2.6):
    pts = []
    for k in range(61):
        t = k / 60
        a = t * voltas * 2 * math.pi
        pts.append(f"{cx + r * t * math.cos(a):.1f} {cy + r * t * math.sin(a):.1f}")
    return f'<path d="M{" L".join(pts)}" fill="none" stroke="{TINTA}" stroke-width="7" stroke-linecap="round" stroke-linejoin="round"/>'


def martelo(nome, zureta_):
    olho = lambda x, y, r: f'<circle cx="{x}" cy="{y}" r="{r}" fill="{CREME}" stroke="{TINTA}" stroke-width="8"/>'
    if zureta_:
        rosto = (olho(165, 108, 42) + espiral(165, 108, 31) + olho(258, 100, 30) + f'<circle cx="264" cy="94" r="8" fill="{TINTA}"/>'
                 + f'<path d="M150 166 Q190 214 268 158 Q236 176 206 172 Q176 172 150 166 Z" fill="{TINTA}" stroke="{TINTA}" stroke-width="8" stroke-linejoin="round"/>'
                 + f'<path d="M196 190 Q214 178 236 180 Q220 196 196 190 Z" fill="#E8476A"/>')
    else:
        rosto = (olho(168, 108, 30) + olho(252, 108, 30) + f'<circle cx="168" cy="114" r="10" fill="{TINTA}"/><circle cx="252" cy="114" r="10" fill="{TINTA}"/>'
                 + f'<path d="M134 74 L198 66 M222 66 L286 74" stroke="{TINTA}" stroke-width="11" stroke-linecap="round"/>'
                 + f'<path d="M180 168 L240 168" stroke="{TINTA}" stroke-width="10" stroke-linecap="round"/>')
    cont = f'stroke="{TINTA}" stroke-width="12" stroke-linejoin="round"'
    svg(nome, 420, 560, f'''<rect x="186" y="200" width="48" height="330" rx="22" fill="{MADEIRA}" {cont}/>
<rect x="192" y="226" width="14" height="280" rx="7" fill="{MADEIRA_CLARA}"/>
<rect x="178" y="488" width="64" height="48" rx="20" fill="{OURO}" {cont}/>
<rect x="60" y="30" width="300" height="180" rx="34" fill="{MADEIRA}" {cont}/>
<rect x="84" y="42" width="252" height="26" rx="13" fill="{MADEIRA_CLARA}"/>
<rect x="28" y="18" width="62" height="204" rx="24" fill="{OURO}" {cont}/><rect x="330" y="18" width="62" height="204" rx="24" fill="{OURO}" {cont}/>
<rect x="40" y="40" width="12" height="150" rx="6" fill="{CREME}"/><rect x="342" y="40" width="12" height="150" rx="6" fill="{CREME}"/>
{rosto}''', ESCALA)


def estrela(nome, cor, r=60, pontas=5, dentro=.48):
    c = r + 14
    pts = " ".join(f"{c + (r if k % 2 == 0 else r * dentro) * math.sin(k * math.pi / pontas):.1f},{c - (r if k % 2 == 0 else r * dentro) * math.cos(k * math.pi / pontas):.1f}" for k in range(pontas * 2))
    svg(nome, 2 * c, 2 * c, f'<polygon points="{pts}" fill="{cor}" stroke="{TINTA}" stroke-width="10" stroke-linejoin="round"/>')


def cenario():
    svg("fundo", W, H, f'<rect width="{W}" height="{H}" fill="{FUNDO}"/>')
    lado, c, n = 2700, 1350, 18
    raios = []
    for k in range(n):
        a, b = 2 * math.pi * k / n, 2 * math.pi * (k + .5) / n
        raios.append(f"M{c} {c} L{c + c * math.cos(a):.1f} {c + c * math.sin(a):.1f} L{c + c * math.cos(b):.1f} {c + c * math.sin(b):.1f} Z")
    svg("raios", lado, lado, f'<path d="{" ".join(raios)}" fill="{RAIO}"/>')

    # Cortina: dobras com barra ondulada. A da direita é a mesma, espelhada.
    dobras, larg = [], 56
    for k in range(6):
        x, fim = k * larg, 1010 - k * 44
        dobras.append(f'<path d="M{x} -20 H{x + larg} V{fim} Q{x + larg / 2} {fim + 46} {x} {fim} Z" fill="{CORTINA if k % 2 == 0 else CORTINA_ESC}" stroke="{TINTA}" stroke-width="8" stroke-linejoin="round"/>')
    svg("cortina-esq", 350, H, "".join(dobras))
    svg("cortina-dir", 350, H, f'<g transform="translate(350 0) scale(-1 1)">{"".join(dobras)}</g>')

    # Balcão do júri, na frente de tudo.
    paineis = "".join(f'<rect x="{40 + k * 232}" y="64" width="196" height="96" rx="14" fill="{MADEIRA_ESC}"/><rect x="{52 + k * 232}" y="76" width="172" height="72" rx="10" fill="{MADEIRA}"/>' for k in range(8))
    svg("balcao", W, 170, f'<rect x="-10" y="30" width="{W + 20}" height="160" fill="{MADEIRA}" stroke="{TINTA}" stroke-width="10"/>{paineis}'
        f'<rect x="-10" y="8" width="{W + 20}" height="40" rx="8" fill="{MADEIRA_CLARA}" stroke="{TINTA}" stroke-width="10"/>')

    # Público: vultos com olhos, espiando por trás do balcão.
    for i, (w, h, r, topo) in enumerate([(190, 190, 24, 0), (230, 160, 32, 1), (170, 220, 20, 2)]):
        extra = ["", f'<path d="M60 40 L48 6 L92 30 Z M170 40 L182 6 L138 30 Z" fill="{TINTA}"/>', f'<circle cx="85" cy="22" r="22" fill="{TINTA}"/>'][topo]
        olhos = "".join(f'<ellipse cx="{w / 2 + s * r * 1.35}" cy="{h * .42}" rx="{r}" ry="{r * 1.15}" fill="{CREME}"/><circle cx="{w / 2 + s * r * 1.35 + r * .25}" cy="{h * .42 - r * .35}" r="{r * .42}" fill="{TINTA}"/>' for s in (-1, 1))
        svg(f"vulto-{i}", w, h, f'{extra}<path d="M8 {h} V{h * .5} Q8 24 {w / 2} 24 Q{w - 8} 24 {w - 8} {h * .5} V{h} Z" fill="{TINTA}"/>{olhos}')


def posicoes():
    """Centro, tamanho e giro de cada peça na tela: a abertura e o menu usam os mesmos números."""
    (lx, ly), e = LOGO, ESCALA
    larg, pecas = tribunal(), zureta()
    pos = {"tribunal": (lx - 110 * e, ly - 190 * e, larg * e, 200 * e, 0)}
    for i, (x, y, w, h) in enumerate(pecas):
        pos[f"zureta-{i}"] = (lx + (x - 95) * e, ly + (50 + y) * e, w * e, h * e, 0)
    pos["martelo"] = (lx + 655 * e, ly - 40 * e, 420 * e, 560 * e, 16)
    pos["vulto-0"] = (500, 882, 190, 190, 0)
    pos["vulto-1"] = (1290, 898, 230, 160, 0)
    pos["vulto-2"] = (1480, 872, 170, 220, 0)
    pos["raios"] = (960, 320, 2700, 2700, 0)
    pos["cortina-esq"], pos["cortina-dir"] = (175, 540, 350, H, 0), (1745, 540, 350, H, 0)
    pos["balcao"], pos["fundo"] = (960, 1000, W, 170, 0), (960, 540, W, H, 0)
    return pos


if __name__ == "__main__":
    SAIDA.mkdir(exist_ok=True)
    pos = posicoes()
    martelo("martelo-serio", False)
    martelo("martelo-zureta", True)
    estrela("estrela-ouro", OURO)
    estrela("estrela-menta", MENTA)
    estrela("estrela-creme", CREME, 44, 4, .35)
    cenario()
    (AQUI / "posicoes.json").write_text(json.dumps(pos, indent=1))

    # Quadro final completo, para conferir.
    def em(n, arq=None):
        cx, cy, w, h, g = pos[n]
        dentro = re.sub(r"^<svg[^>]*>|</svg>\s*$", "", (SAIDA / f"{arq or n}.svg").read_text())
        e = ESCALA if n.startswith(("tribunal", "zureta", "martelo")) else 1
        return f'<g transform="translate({cx} {cy}) rotate({g}) scale({e}) translate({-w / e / 2} {-h / e / 2})">{dentro}</g>'
    logo = em("tribunal") + "".join(em(f"zureta-{i}") for i in range(6)) + em("martelo", "martelo-zureta")
    svg("previa", W, H, "".join(em(n) for n in ("fundo", "raios", "vulto-0", "vulto-1", "vulto-2", "cortina-esq", "cortina-dir", "balcao")) + logo)
    svg("logo", 1360, 600, f'<g transform="translate({680 - LOGO[0]} {300 - LOGO[1]})">{logo}</g>')

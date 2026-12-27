#!/usr/bin/env python3
"""Desenha os símbolos das conquistas (256x256) no estilo do logo e copia para a Unity.
Cada arquivo tem o id da conquista em Resources/Dados/conquistas.json."""
import json, math, shutil
from pathlib import Path

AQUI = Path(__file__).parent.resolve()
SVG = AQUI / "svg"
JOGO = AQUI.parents[1] / "jogo/Assets/TribunalZureta"
UNITY = JOGO / "Resources/Conquistas"
TINTA, CREME, CREME_ESC, OURO, OURO_ESC, MENTA, MENTA_ESC = "#1F0A1C", "#FFF1D0", "#D9B98A", "#FFB92E", "#E07A1F", "#5FE0BC", "#2E9C7F"
VINHO, ROXO, CARMIM, ROSA = "#5E1A45", "#8A3B78", "#8E1F3D", "#E8476A"
MADEIRA, MADEIRA_CLARA = "#A8562A", "#C97A3D"
C = f'stroke="{TINTA}" stroke-width="8" stroke-linejoin="round" stroke-linecap="round"'
F = f'fill="none" stroke="{TINTA}" stroke-linejoin="round" stroke-linecap="round"'

def olho(x, y, r, dx=0, dy=0, contorno=6):
    return f'<circle cx="{x}" cy="{y}" r="{r}" fill="{CREME}" stroke="{TINTA}" stroke-width="{contorno}"/><circle cx="{x + dx}" cy="{y + dy}" r="{r * .42:.1f}" fill="{TINTA}"/>'

def espiral(cx, cy, r, voltas=2.4, largura=6):
    p = [(cx + r * t / 50 * math.cos(t / 50 * voltas * 2 * math.pi), cy + r * t / 50 * math.sin(t / 50 * voltas * 2 * math.pi)) for t in range(51)]
    return f'<path d="M{" L".join(f"{x:.1f} {y:.1f}" for x, y in p)}" {F} stroke-width="{largura}"/>'

def brilho(x, y, r, cor=CREME):
    p = " ".join(f"{x + (r if k % 2 == 0 else r * .32) * math.sin(k * math.pi / 4):.1f},{y - (r if k % 2 == 0 else r * .32) * math.cos(k * math.pi / 4):.1f}" for k in range(8))
    return f'<polygon points="{p}" fill="{cor}" stroke="{TINTA}" stroke-width="5" stroke-linejoin="round"/>'

def girar(corpo, g, x=128, y=128):
    return f'<g transform="rotate({g} {x} {y})">{corpo}</g>'

def medalha(fundo, rara):
    if not rara:
        return f'<circle cx="128" cy="134" r="112" fill="{TINTA}"/><circle cx="128" cy="126" r="112" fill="{TINTA}"/><circle cx="128" cy="126" r="103" fill="{CREME_ESC}"/><circle cx="128" cy="126" r="90" fill="{fundo}"/>'
    pontos = lambda r, dy=0: " ".join(f"{128 + (r if k % 2 == 0 else r * .9) * math.sin(k * math.pi / 14):.1f},{126 + dy - (r if k % 2 == 0 else r * .9) * math.cos(k * math.pi / 14):.1f}" for k in range(28))
    return (f'<polygon points="{pontos(122, 6)}" fill="{TINTA}" stroke="{TINTA}" stroke-width="6" stroke-linejoin="round"/><polygon points="{pontos(122)}" fill="{TINTA}" stroke="{TINTA}" stroke-width="6" stroke-linejoin="round"/>'
            f'<polygon points="{pontos(114)}" fill="{OURO}"/><circle cx="128" cy="126" r="95" fill="{OURO_ESC}"/><circle cx="128" cy="126" r="89" fill="{fundo}"/>')

def reu_primario():      # foto de delegacia com a plaquinha número 1
    linhas = "".join(f'<path d="M52 {y} H204" stroke="{CREME_ESC}" stroke-width="4" opacity=".45"/>' for y in (70, 96, 122))
    return linhas + (f'<path d="M74 178 V112 Q74 52 128 52 Q182 52 182 112 V178 Z" fill="{TINTA}"/>' + olho(108, 104, 18, 5, 3, 0) + olho(150, 104, 18, 5, 3, 0)
        + f'<path d="M118 138 Q130 131 142 138" fill="none" stroke="{CREME}" stroke-width="6" stroke-linecap="round"/>'
        + f'<rect x="76" y="150" width="104" height="54" rx="8" fill="{CREME}" {C}/><path d="M118 167 L130 160 V194 M118 194 H142" {F} stroke-width="9"/>'
        + f'<ellipse cx="78" cy="178" rx="13" ry="16" fill="{TINTA}"/><ellipse cx="178" cy="178" rx="13" ry="16" fill="{TINTA}"/>')

def cliente_da_casa():   # cartão fidelidade com dez carimbos
    carimbos = "".join(f'<circle cx="{70 + k % 5 * 29}" cy="{122 + k // 5 * 32}" r="11" fill="{ROSA if k < 9 else OURO}" stroke="{TINTA}" stroke-width="5"/>' for k in range(10))
    return girar(f'<rect x="42" y="66" width="172" height="118" rx="16" fill="{CREME}" {C}/><path d="M46 82 Q46 70 58 70 H198 Q210 70 210 82 V98 H46 Z" fill="{MENTA}"/><path d="M46 100 H210" {F} stroke-width="6"/>'
                 f'<path d="M62 84 H122" {F} stroke-width="7"/>{carimbos}', -9)

def inocente_dizem():    # auréola torta e cara de quem fez
    return (f'<path d="M66 196 V130 Q66 74 128 74 Q190 74 190 130 V196 Q160 212 128 212 Q96 212 66 196 Z" fill="{ROXO}" {C}/>'
        + olho(104, 126, 20, 10, -3) + olho(152, 126, 20, 10, -3)
        + f'<path d="M80 102 L118 108 M176 98 L142 106" {F} stroke-width="8"/>'
        + f'<path d="M98 164 Q132 188 166 156 Q160 190 130 190 Q106 188 98 164 Z" fill="{CREME}" stroke="{TINTA}" stroke-width="6" stroke-linejoin="round"/><path d="M118 172 V188 M140 172 V188" {F} stroke-width="4"/>'
        + girar(f'<ellipse cx="128" cy="54" rx="46" ry="14" fill="none" stroke="{TINTA}" stroke-width="22"/><ellipse cx="128" cy="54" rx="46" ry="14" fill="none" stroke="{OURO}" stroke-width="10"/>', 9, 128, 54))

def juiz(x, y, e, dx, cor):
    cachos = "".join(f'<circle cx="{s * 38}" cy="{k}" r="13" fill="{CREME}" stroke="{TINTA}" stroke-width="6"/>' for s in (-1, 1) for k in (-14, 6, 26))
    return (f'<g transform="translate({x} {y}) scale({e})"><path d="M-52 74 Q-50 40 0 40 Q50 40 52 74 Z" fill="{TINTA}" stroke="{TINTA}" stroke-width="7" stroke-linejoin="round"/>{cachos}'
            f'<ellipse cx="0" cy="8" rx="34" ry="38" fill="{cor}" stroke="{TINTA}" stroke-width="7"/><path d="M-38 -8 Q-40 -46 0 -46 Q40 -46 38 -8 Q20 -22 0 -18 Q-20 -22 -38 -8 Z" fill="{CREME}" stroke="{TINTA}" stroke-width="7" stroke-linejoin="round"/>'
            + olho(-13, 6, 11, dx, 0, 5) + olho(13, 6, 11, dx, 0, 5) + f'<path d="M-9 29 H9" {F} stroke-width="5"/></g>')

def unanimidade():       # três juízes se entreolhando
    return juiz(76, 142, .82, 5, MADEIRA_CLARA) + juiz(180, 142, .82, -5, ROSA) + juiz(128, 116, 1.02, 5, OURO)

def perito_de_araque():  # lupa com olho zureta
    return (girar(f'<rect x="116" y="170" width="24" height="62" rx="11" fill="{MADEIRA}" {C}/><rect x="112" y="160" width="32" height="20" rx="6" fill="{OURO}" {C}/>', -42, 112, 110)
        + f'<circle cx="112" cy="108" r="62" fill="{OURO}" {C}/><circle cx="112" cy="108" r="46" fill="{CREME}" {C}/>' + espiral(112, 108, 33, 2.4, 7)
        + f'<path d="M78 84 Q86 72 98 68" fill="none" stroke="#FFFFFF" stroke-width="7" stroke-linecap="round"/>')

def contribuicao():      # envelope recheado
    nota = lambda g, cor: girar(f'<rect x="84" y="54" width="88" height="100" rx="8" fill="{cor}" {C}/><circle cx="128" cy="86" r="15" fill="{MENTA_ESC}" stroke="{TINTA}" stroke-width="5"/><path d="M128 78 V94" stroke="{CREME}" stroke-width="5" stroke-linecap="round"/>', g, 128, 190)
    return (nota(-17, MENTA) + nota(16, MENTA) + nota(-1, MENTA)
        + f'<rect x="54" y="118" width="148" height="86" rx="10" fill="{CREME}" {C}/><path d="M56 124 L114 170 Q128 180 142 170 L200 124" {F} stroke-width="8"/>'
        + f'<circle cx="128" cy="172" r="17" fill="{ROSA}" stroke="{TINTA}" stroke-width="6"/><path d="M121 172 Q128 180 135 172" {F} stroke-width="4"/>')

def so_um_presente():    # presente recusado
    return (f'<path d="M126 82 Q86 34 76 66 Q72 84 126 82 Q180 84 176 66 Q170 34 126 82 Z" fill="{OURO}" {C}/>'
        f'<rect x="70" y="108" width="114" height="90" rx="8" fill="{MENTA}" {C}/><rect x="60" y="80" width="134" height="34" rx="8" fill="{MENTA}" {C}/><path d="M114 82 V196 M140 82 V196" {F} stroke-width="5"/><rect x="115" y="82" width="24" height="114" fill="{OURO}"/>'
        + f'<circle cx="180" cy="178" r="34" fill="{ROSA}" {C}/><path d="M167 165 L193 191 M193 165 L167 191" fill="none" stroke="{CREME}" stroke-width="11" stroke-linecap="round"/>')

def mil_perdoes():       # de joelhos, mãos postas e chorando
    balao = f'<path d="M150 42 H206 Q218 42 218 54 V82 Q218 94 206 94 H184 L166 110 L168 94 H150 Q138 94 138 82 V54 Q138 42 150 42 Z" fill="{CREME}" {C}/><path d="M178 82 Q156 66 164 57 Q172 50 178 60 Q184 50 192 57 Q200 66 178 82 Z" fill="{ROSA}"/>'
    return (f'<path d="M50 206 Q50 118 100 112 Q148 114 150 168 L166 206 Q108 220 50 206 Z" fill="{ROXO}" {C}/><circle cx="98" cy="104" r="42" fill="{OURO}" {C}/>'
        + f'<path d="M74 98 Q82 106 90 98 M106 98 Q114 106 122 98" {F} stroke-width="7"/><path d="M80 110 V130 M116 110 V130" stroke="{MENTA}" stroke-width="9" stroke-linecap="round"/><path d="M88 128 Q98 118 108 128" {F} stroke-width="6"/>'
        + f'<path d="M126 178 L142 132 Q148 124 154 132 L160 178 Q143 190 126 178 Z" fill="{OURO}" {C}/><path d="M146 136 V176" {F} stroke-width="5"/>' + balao)

def folha(x, y, corpo, cor=CREME):
    return f'<path d="M{x} {y} H{x + 82} L{x + 108} {y + 26} V{y + 138} H{x} Z" fill="{cor}" {C}/><path d="M{x + 82} {y} V{y + 26} H{x + 108} Z" fill="{CREME_ESC}" stroke="{TINTA}" stroke-width="6" stroke-linejoin="round"/>{corpo}'

def ficha_limpa():       # folha em branco, brilhando
    return (folha(74, 54, olho(108, 112, 15, 0, -5) + olho(148, 112, 15, 0, -5) + f'<path d="M106 146 Q128 168 150 146" {F} stroke-width="7"/>')
        + brilho(64, 82, 24, MENTA) + brilho(196, 104, 20, OURO) + brilho(182, 184, 28, MENTA) + brilho(70, 178, 15, OURO))

def ficha_completa():    # pilha de folhas toda carimbada
    linhas = "".join(f'<rect x="88" y="{88 + k * 23}" width="13" height="13" rx="3" fill="{ROSA}" stroke="{TINTA}" stroke-width="4"/><path d="M112 {95 + k * 23} H{164 - k % 2 * 12}" {F} stroke-width="7"/>' for k in range(4))
    selo = girar(f'<rect x="124" y="150" width="84" height="40" rx="8" fill="{ROSA}" {C}/><path d="M142 170 H190" stroke="{CREME}" stroke-width="9" stroke-linecap="round" stroke-dasharray="1 15"/>', -14, 166, 170)
    return girar(folha(74, 56, "", CREME_ESC), 17) + girar(folha(74, 56, "", CREME_ESC), -15) + folha(74, 54, linhas) + selo

SIMBOLOS = {
    "bandido-primeiro-julgamento": (reu_primario, CARMIM), "bandido-dez-julgamentos": (cliente_da_casa, VINHO),
    "bandido-primeira-absolvicao": (inocente_dizem, MENTA_ESC), "bandido-tres-juizes": (unanimidade, VINHO),
    "bandido-prova-falsa": (perito_de_araque, MENTA_ESC), "bandido-suborno-aceito": (contribuicao, CARMIM),
    "bandido-suborno-recusado": (so_um_presente, VINHO), "bandido-pena-suprema": (mil_perdoes, CARMIM),
    "bandido-absolvido-em-tudo": (ficha_limpa, VINHO), "bandido-condenado-em-tudo": (ficha_completa, CARMIM),
}

if __name__ == "__main__":
    lista = json.loads((JOGO / "Resources/Dados/conquistas.json").read_text())
    faltam = {c["id"] for c in lista} ^ set(SIMBOLOS)
    if faltam: raise SystemExit(f"Símbolos e conquistas não batem: {faltam}")
    for p in (SVG, UNITY): p.mkdir(parents=True, exist_ok=True)
    for c in lista:
        desenho, fundo = SIMBOLOS[c["id"]]
        (SVG / f'{c["id"]}.svg').write_text(f'<svg xmlns="http://www.w3.org/2000/svg" width="256" height="256" viewBox="0 0 256 256">\n{medalha(fundo, c.get("rara", False))}\n{desenho()}\n</svg>\n')
        shutil.copy(SVG / f'{c["id"]}.svg', UNITY)
    # Folha com todos, para conferir.
    miolo = lambda i: (SVG / f"{i}.svg").read_text().split("\n", 1)[1].rsplit("</svg>", 1)[0]
    (AQUI / "previa.svg").write_text('<svg xmlns="http://www.w3.org/2000/svg" width="1400" height="560" viewBox="0 0 1400 560"><rect width="1400" height="560" fill="#FFF1D0"/>'
        + "".join(f'<g transform="translate({12 + k % 5 * 278} {12 + k // 5 * 276})">{miolo(c["id"])}</g>' for k, c in enumerate(lista)) + "</svg>")

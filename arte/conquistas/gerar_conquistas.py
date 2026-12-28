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

# ---- Desde a 1.1.0 ----

def martelo(x, y, e, g, cor=MADEIRA_CLARA):
    return (f'<g transform="translate({x} {y}) rotate({g}) scale({e})"><rect x="-9" y="10" width="18" height="92" rx="8" fill="{MADEIRA}" {C}/>'
            f'<rect x="-46" y="-28" width="92" height="50" rx="9" fill="{cor}" {C}/><path d="M-28 -28 V22 M28 -28 V22" stroke="{TINTA}" stroke-width="6"/></g>')

def moveis():            # de tanto voltar, virou poltrona
    return (f'<path d="M78 196 V214 M178 196 V214" {F} stroke-width="14"/><path d="M72 150 V92 Q72 50 128 50 Q184 50 184 92 V150 Z" fill="{ROXO}" {C}/>'
        f'<path d="M44 128 Q44 106 63 106 Q82 106 82 128 V152 H174 V128 Q174 106 193 106 Q212 106 212 128 V188 Q212 198 202 198 H54 Q44 198 44 188 Z" fill="{ROSA}" {C}/><path d="M82 152 H174 V172 H82 Z" fill="{OURO}" {C}/>'
        + olho(108, 98, 17, 0, 4) + olho(148, 98, 17, 0, 4) + f'<path d="M116 132 H140" {F} stroke-width="6"/>')

def segunda_opiniao():   # um balão diz que não, o outro diz que sim
    nao = f'<path d="M56 48 H132 Q146 48 146 62 V104 Q146 118 132 118 H88 L64 138 L68 118 H56 Q42 118 42 104 V62 Q42 48 56 48 Z" fill="{ROSA}" {C}/><path d="M78 68 L110 98 M110 68 L78 98" stroke="{CREME}" stroke-width="12" stroke-linecap="round"/>'
    sim = f'<path d="M112 100 H200 Q216 100 216 116 V168 Q216 184 200 184 H190 L196 208 L166 184 H112 Q96 184 96 168 V116 Q96 100 112 100 Z" fill="{MENTA}" {C}/><path d="M126 142 L148 162 L188 122" fill="none" stroke="{CREME}" stroke-width="15" stroke-linecap="round" stroke-linejoin="round"/>'
    return nao + sim

def perito_juramentado():  # a mesma lupa, agora de capelo
    lupa = f'<g transform="translate(22 34) scale(.88)">{perito_de_araque()}</g>'
    return lupa + girar(f'<path d="M84 74 V92 Q112 106 140 92 V74 Z" fill="{VINHO}" {C}/><path d="M112 36 L176 62 L112 88 L48 62 Z" fill="{ROXO}" {C}/><path d="M112 62 L162 72 V98" fill="none" stroke="{OURO}" stroke-width="7" stroke-linecap="round"/><circle cx="162" cy="102" r="9" fill="{OURO}" stroke="{TINTA}" stroke-width="5"/>', -5, 112, 62)

def investidor():        # moedas em alta
    pilha = lambda x, n: "".join(f'<ellipse cx="{x}" cy="{192 - k * 17}" rx="27" ry="13" fill="{OURO if k % 2 == 0 else OURO_ESC}" stroke="{TINTA}" stroke-width="6"/>' for k in range(n))
    return (pilha(74, 2) + pilha(130, 4) + pilha(186, 6) + f'<path d="M50 132 L96 104 L120 120 L168 66" {F} stroke-width="22"/><path d="M50 132 L96 104 L120 120 L168 66" fill="none" stroke="{MENTA}" stroke-width="10" stroke-linecap="round" stroke-linejoin="round"/>'
        f'<path d="M146 52 L186 44 L180 84 Z" fill="{MENTA}" {C}/>')

def livro_aberto():
    return (f'<path d="M36 92 Q84 74 128 96 Q172 74 220 92 V186 Q172 170 128 190 Q84 170 36 186 Z" fill="{CREME}" {C}/><path d="M128 96 V190" {F} stroke-width="7"/>'
        + "".join(f'<path d="M52 {y} Q84 {y - 8} 112 {y + 2} M144 {y + 2} Q172 {y - 8} 204 {y}" fill="none" stroke="{CREME_ESC}" stroke-width="6" stroke-linecap="round"/>' for y in (152, 166)))

def letra_miuda():       # o livro e os óculos de quem lê tudo
    lente = lambda x: f'<circle cx="{x}" cy="104" r="33" fill="{MENTA}" {C}/>' + olho(x, 104, 21, 0, 7, 5)
    return livro_aberto() + f'<path d="M58 98 L38 78 M198 98 L218 78 M116 100 Q128 90 140 100" {F} stroke-width="9"/>' + lente(90) + lente(166)

def reincidente():       # atrás das grades, contando os dias
    grades = "".join(f'<path d="M{x} 46 V206" stroke="{TINTA}" stroke-width="18"/><path d="M{x} 46 V206" stroke="{CREME_ESC}" stroke-width="7"/>' for x in (70, 128, 186))
    return (f'<path d="M72 206 V126 Q72 70 128 70 Q184 70 184 126 V206 Z" fill="{ROXO}" {C}/>' + olho(99, 116, 17, 6, 2) + olho(157, 116, 17, 6, 2) + f'<path d="M100 156 Q128 144 156 156" {F} stroke-width="7"/>' + grades
        + f'<path d="M44 46 H212 M44 206 H212" stroke="{TINTA}" stroke-width="16" stroke-linecap="round"/>' + f'<rect x="88" y="168" width="80" height="50" rx="8" fill="{CREME}" {C}/><path d="M108 180 V206 M128 180 V206 M148 180 V206" stroke="{ROSA}" stroke-width="9" stroke-linecap="round"/>'
        + f'<circle cx="82" cy="186" r="13" fill="{ROXO}" stroke="{TINTA}" stroke-width="6"/><circle cx="174" cy="186" r="13" fill="{ROXO}" stroke="{TINTA}" stroke-width="6"/>')

def unanimidade_de_verdade():  # a bancada inteira
    cores = (MADEIRA_CLARA, ROSA, OURO, MENTA, ROXO, CREME_ESC)
    fila = lambda y, xs, k: "".join(juiz(x, y, .56, (5, -5, 4)[(i + k) % 3], cores[(i + k) % 6]) for i, x in enumerate(xs))
    return fila(84, (128,), 2) + fila(126, (94, 162), 0) + fila(168, (62, 128, 194), 3)

def sessenta_e_nove():   # o regulamento fechado, de coroa
    return (f'<path d="M66 92 Q66 78 80 78 H186 V210 H80 Q66 210 66 196 Z" fill="{CARMIM}" {C}/><path d="M66 196 Q66 182 80 182 H186 V210 H80 Q66 210 66 196 Z" fill="{CREME}" {C}/><path d="M88 196 H184" stroke="{CREME_ESC}" stroke-width="6"/><path d="M90 80 V180" {F} stroke-width="6"/>'
        + olho(118, 124, 17, 0, -3) + olho(158, 124, 17, 0, -3) + f'<path d="M116 152 Q138 172 160 152" {F} stroke-width="7"/><path d="M150 184 V224 L162 214 L174 224 V184 Z" fill="{MENTA}" stroke="{TINTA}" stroke-width="6" stroke-linejoin="round"/>'
        + f'<path d="M88 78 L78 36 L108 54 L132 26 L156 54 L186 36 L176 78 Z" fill="{OURO}" {C}/><circle cx="132" cy="62" r="7" fill="{ROSA}" stroke="{TINTA}" stroke-width="4"/>')

def elefante():          # orelhas grandes e um nó na tromba, para não esquecer
    return (f'<ellipse cx="66" cy="112" rx="38" ry="50" fill="{ROXO}" {C}/><ellipse cx="190" cy="112" rx="38" ry="50" fill="{ROXO}" {C}/><ellipse cx="68" cy="114" rx="20" ry="32" fill="{ROSA}"/><ellipse cx="188" cy="114" rx="20" ry="32" fill="{ROSA}"/>'
        f'<path d="M84 100 Q84 52 128 52 Q172 52 172 100 Q172 148 128 148 Q84 148 84 100 Z" fill="{ROXO}" {C}/>'
        f'<path d="M128 132 V170 Q128 200 156 200 Q176 200 176 184" {F} stroke-width="38"/><path d="M128 126 V170 Q128 200 156 200 Q176 200 176 184" fill="none" stroke="{ROXO}" stroke-width="23" stroke-linecap="round"/>'
        f'<path d="M114 166 H142" stroke="{TINTA}" stroke-width="20" stroke-linecap="round"/><path d="M114 166 H142" stroke="{OURO}" stroke-width="10" stroke-linecap="round"/><path d="M112 164 L94 152 L96 180 Z" fill="{OURO}" stroke="{TINTA}" stroke-width="5" stroke-linejoin="round"/>'
        + olho(106, 98, 16, 3, 2) + olho(150, 98, 16, -3, 2))

def reu_confesso():      # abriu o zíper da boca
    dentes = "".join(f'<path d="M{x} 150 V162" stroke="{TINTA}" stroke-width="5" stroke-linecap="round"/>' for x in range(134, 172, 9))
    return (f'<circle cx="122" cy="126" r="78" fill="{OURO}" {C}/>' + olho(96, 100, 19, 6, 3) + olho(146, 100, 19, 6, 3) + f'<path d="M76 74 L104 68 M166 76 L140 68" {F} stroke-width="7"/>'
        + f'<path d="M68 156 Q96 132 130 156 Q96 186 68 156 Z" fill="{CARMIM}" stroke="{TINTA}" stroke-width="7" stroke-linejoin="round"/><path d="M128 156 H178" {F} stroke-width="7"/>{dentes}'
        + f'<rect x="118" y="146" width="20" height="20" rx="5" fill="{MENTA}" stroke="{TINTA}" stroke-width="5"/><path d="M128 166 V184" {F} stroke-width="6"/><circle cx="128" cy="192" r="8" fill="{MENTA}" stroke="{TINTA}" stroke-width="5"/>')

def boca_de_anjo():      # lábios com asas e auréola
    asa = f'<path d="M92 146 Q52 150 34 104 Q58 112 62 104 Q46 98 42 78 Q72 96 96 116 Z" fill="{CREME}" {C}/>'
    return (asa + f'<g transform="translate(256 0) scale(-1 1)">{asa}</g>' + f'<path d="M70 146 Q96 112 116 118 Q128 126 140 118 Q160 112 186 146 Q160 192 128 192 Q96 192 70 146 Z" fill="{ROSA}" {C}/><path d="M84 146 Q106 138 128 144 Q150 138 172 146 Q150 162 128 162 Q106 162 84 146 Z" fill="{CREME}" stroke="{TINTA}" stroke-width="6" stroke-linejoin="round"/><path d="M106 142 V159 M128 144 V162 M150 142 V159" {F} stroke-width="4"/>'
        + f'<ellipse cx="128" cy="72" rx="42" ry="13" fill="none" stroke="{TINTA}" stroke-width="22"/><ellipse cx="128" cy="72" rx="42" ry="13" fill="none" stroke="{OURO}" stroke-width="10"/>')

def por_um_fio():        # o martelo pendurado, e alguém embaixo
    return (f'<path d="M128 40 V84" stroke="{TINTA}" stroke-width="13" stroke-linecap="round"/><path d="M128 40 V84" stroke="{CREME}" stroke-width="5" stroke-dasharray="9 5"/><path d="M128 66 L112 58 M128 70 L145 60 M128 76 L114 74" stroke="{CREME}" stroke-width="4" stroke-linecap="round"/>'
        + martelo(122, 112, .84, -68)
        + f'<path d="M72 212 Q70 160 128 160 Q186 160 184 212 Z" fill="{MENTA}" {C}/>' + olho(106, 184, 17, 0, -8) + olho(150, 184, 17, 0, -8)
        + f'<path d="M60 150 Q52 164 60 168 Q68 164 60 150 Z M196 146 Q188 160 196 164 Q204 160 196 146 Z" fill="{CREME}" stroke="{TINTA}" stroke-width="4" stroke-linejoin="round"/>')

def feitico():           # o chapéu do feiticeiro leva o raio da própria varinha
    return (f'<path d="M92 160 Q100 96 152 46 Q160 40 164 52 L160 78 Q176 118 182 160 Z" fill="{ROXO}" {C}/><path d="M92 150 Q136 170 180 150 L184 172 Q136 194 86 172 Z" fill="{OURO}" {C}/><ellipse cx="136" cy="184" rx="78" ry="22" fill="{ROXO}" {C}/><path d="M88 158 Q136 180 183 158 V174 Q136 196 86 174 Z" fill="{OURO}" stroke="{TINTA}" stroke-width="6"/>'
        + olho(122, 128, 16, -5, -3) + olho(156, 128, 16, -5, -3)
        + f'<path d="M40 176 Q30 110 62 86" {F} stroke-width="17"/><path d="M40 176 Q30 110 62 86" fill="none" stroke="{MADEIRA_CLARA}" stroke-width="7" stroke-linecap="round"/><path d="M70 62 L104 70 L94 84 L118 98 L82 94 L90 80 Z" fill="{CREME}" stroke="{TINTA}" stroke-width="6" stroke-linejoin="round"/>' + brilho(62, 74, 22, MENTA))

def acabou_a_conversa():  # o martelo racha o balão
    return (f'<path d="M58 84 Q58 68 74 68 H122 L112 100 L132 122 L118 160 H102 L70 190 L76 160 H74 Q58 160 58 144 Z" fill="{CREME}" {C}/><path d="M140 72 H184 Q202 72 202 90 V144 Q202 160 186 160 H136 L150 124 L130 100 Z" fill="{CREME}" {C}/>'
        f'<circle cx="84" cy="116" r="9" fill="{TINTA}"/><circle cx="174" cy="120" r="9" fill="{TINTA}"/>' + martelo(140, 74, .82, 34, OURO) + f'<path d="M92 52 L78 38 M112 44 L108 26 M74 66 L56 58" stroke="{CREME}" stroke-width="8" stroke-linecap="round"/>')

def deu_pane():          # o juiz de parafuso solto
    cabeca = juiz(120, 142, 1.16, 0, MENTA)
    olhos = "".join(f'<circle cx="{x}" cy="149" r="15" fill="{CREME}" stroke="{TINTA}" stroke-width="6"/>' + espiral(x, 149, 10, 2, 4) for x in (104, 136))
    mola = f'<path d="M130 84 L152 78 L134 68 L158 60 L140 50 L160 42" {F} stroke-width="13"/><path d="M130 84 L152 78 L134 68 L158 60 L140 50 L160 42" fill="none" stroke="{CREME_ESC}" stroke-width="5" stroke-linecap="round" stroke-linejoin="round"/>'
    raio = lambda x, y, g: girar(f'<path d="M{x} {y} L{x + 20} {y + 4} L{x + 12} {y + 16} L{x + 28} {y + 22} L{x - 4} {y + 40} L{x + 5} {y + 22} L{x - 8} {y + 18} Z" fill="{OURO}" stroke="{TINTA}" stroke-width="5" stroke-linejoin="round"/>', g, x, y)
    return mola + f'<circle cx="164" cy="42" r="10" fill="{ROSA}" stroke="{TINTA}" stroke-width="6"/>' + cabeca + olhos + raio(196, 90, 8) + raio(48, 78, -14)

def robo(y=0, boca="M104 156 H152"):
    return (f'<g transform="translate(0 {y})"><path d="M128 70 V50" {F} stroke-width="9"/><circle cx="128" cy="44" r="11" fill="{ROSA}" stroke="{TINTA}" stroke-width="6"/><rect x="48" y="104" width="22" height="42" rx="8" fill="{OURO}" {C}/><rect x="186" y="104" width="22" height="42" rx="8" fill="{OURO}" {C}/>'
        f'<rect x="64" y="70" width="128" height="108" rx="24" fill="{MENTA}" {C}/>' + olho(102, 114, 21, 4, -3) + olho(154, 114, 15, -3, 2) + f'<path d="{boca}" {F} stroke-width="8"/></g>')

def crime_inedito():     # o robô teve uma ideia
    raios = "".join(girar(f'<path d="M178 26 V14" stroke="{OURO}" stroke-width="8" stroke-linecap="round"/>', g, 178, 66) for g in (-60, -20, 20, 60))
    lampada = f'<path d="M164 92 Q148 80 148 64 Q148 36 178 36 Q208 36 208 64 Q208 80 192 92 Z" fill="{OURO}" {C}/><rect x="164" y="92" width="28" height="18" rx="5" fill="{CREME_ESC}" {C}/><path d="M168 66 L178 76 L188 66" {F} stroke-width="5"/>'
    return f'<g transform="translate(-14 32) scale(.98)">{robo(0, "M104 150 Q128 170 152 150")}</g>' + raios + lampada

def fregues():           # o robô e o cartão carimbado
    carimbos = "".join(f'<circle cx="{80 + k % 5 * 24}" cy="{172 + k // 5 * 25}" r="9" fill="{ROSA if k < 9 else OURO}" stroke="{TINTA}" stroke-width="4"/>' for k in range(10))
    return f'<g transform="translate(13 0) scale(.9)">{robo(6)}</g>' + girar(f'<rect x="60" y="148" width="136" height="68" rx="12" fill="{CREME}" {C}/>{carimbos}', -5, 128, 182)

def inocente_de_improviso():  # auréola presa com arame
    return (f'<g transform="translate(0 34)">{robo(0, "M102 152 Q132 172 156 146")}</g>'.replace(f'<circle cx="128" cy="44" r="11" fill="{ROSA}" stroke="{TINTA}" stroke-width="6"/>', "")
        + girar(f'<ellipse cx="128" cy="68" rx="50" ry="15" fill="none" stroke="{TINTA}" stroke-width="22"/><ellipse cx="128" cy="68" rx="50" ry="15" fill="none" stroke="{OURO}" stroke-width="10"/>', 9, 128, 68))

def arquivo_morto():     # a gaveta que guarda tudo
    pasta = lambda x, y, cor: f'<path d="M{x} {y + 12} V{y} H{x + 34} L{x + 42} {y + 12} H{x + 92} V{y + 70} H{x} Z" fill="{cor}" {C}/>'
    return (pasta(88, 50, MENTA) + pasta(76, 66, OURO) + pasta(66, 84, ROSA) + f'<rect x="46" y="122" width="164" height="84" rx="10" fill="{ROXO}" {C}/>' + olho(94, 152, 16, 3, -5) + olho(162, 152, 16, 3, -5)
        + f'<path d="M108 182 Q128 196 148 182" {F} stroke-width="17"/><path d="M108 182 Q128 196 148 182" fill="none" stroke="{OURO}" stroke-width="7" stroke-linecap="round"/>')

def secreta():           # o cadeado que não conta
    return (f'<path d="M88 118 V88 Q88 48 128 48 Q168 48 168 88 V118" {F} stroke-width="32"/><path d="M88 118 V88 Q88 48 128 48 Q168 48 168 88 V118" fill="none" stroke="{CREME_ESC}" stroke-width="16"/><rect x="62" y="104" width="132" height="102" rx="20" fill="{OURO}" {C}/>'
        + olho(102, 140, 18, 7, 0) + olho(154, 140, 18, 7, 0) + f'<circle cx="128" cy="172" r="9" fill="{TINTA}"/><path d="M128 174 L120 194 H136 Z" fill="{TINTA}" stroke="{TINTA}" stroke-width="4" stroke-linejoin="round"/>')

SIMBOLOS = {
    "bandido-primeiro-julgamento": (reu_primario, CARMIM), "bandido-dez-julgamentos": (cliente_da_casa, VINHO),
    "bandido-primeira-absolvicao": (inocente_dizem, MENTA_ESC), "bandido-tres-juizes": (unanimidade, VINHO),
    "bandido-prova-falsa": (perito_de_araque, MENTA_ESC), "bandido-suborno-aceito": (contribuicao, CARMIM),
    "bandido-suborno-recusado": (so_um_presente, VINHO), "bandido-pena-suprema": (mil_perdoes, CARMIM),
    "bandido-absolvido-em-tudo": (ficha_limpa, VINHO), "bandido-condenado-em-tudo": (ficha_completa, CARMIM),
    "bandido-cinquenta-julgamentos": (moveis, MENTA_ESC), "bandido-absolvido-no-recurso": (segunda_opiniao, VINHO),
    "bandido-dez-provas-falsas": (perito_juramentado, CARMIM), "bandido-contradicao": (elefante, MENTA_ESC),
    "bandido-segredo": (reu_confesso, VINHO), "bandido-vinte-artigos": (letra_miuda, CARMIM),
    "bandido-dez-subornos-aceitos": (investidor, VINHO), "bandido-sem-ofensa": (boca_de_anjo, MENTA_ESC),
    "bandido-ultimo-aviso": (por_um_fio, CARMIM), "bandido-regra-inventada": (feitico, MENTA_ESC),
    "bandido-condenado-tres-vezes": (reincidente, CARMIM), "bandido-sessao-encerrada": (acabou_a_conversa, CARMIM),
    "bandido-pane": (deu_pane, VINHO), "bandido-vinte-juizes": (unanimidade_de_verdade, VINHO),
    "bandido-todos-os-artigos": (sessenta_e_nove, MENTA_ESC), "bandido-caso-da-ia": (crime_inedito, CARMIM),
    "bandido-dez-casos-da-ia": (fregues, VINHO), "bandido-absolvido-em-casos-da-ia": (inocente_de_improviso, CARMIM),
    "bandido-casos-da-ia-guardados": (arquivo_morto, MENTA_ESC),
}

if __name__ == "__main__":
    lista = json.loads((JOGO / "Resources/Dados/conquistas.json").read_text())
    faltam = {c["id"] for c in lista} ^ set(SIMBOLOS)
    if faltam: raise SystemExit(f"Símbolos e conquistas não batem: {faltam}")
    for p in (SVG, UNITY): p.mkdir(parents=True, exist_ok=True)
    # A última é a que cobre as secretas ainda não ganhas; o id não é de nenhuma conquista.
    lista.append({"id": "secreta"})
    for c in lista:
        desenho, fundo = SIMBOLOS.get(c["id"]) or (secreta, VINHO)
        (SVG / f'{c["id"]}.svg').write_text(f'<svg xmlns="http://www.w3.org/2000/svg" width="256" height="256" viewBox="0 0 256 256">\n{medalha(fundo, c.get("rara", False))}\n{desenho()}\n</svg>\n')
        shutil.copy(SVG / f'{c["id"]}.svg', UNITY)
    # Folha com todos, para conferir.
    miolo = lambda i: (SVG / f"{i}.svg").read_text().split("\n", 1)[1].rsplit("</svg>", 1)[0]
    (AQUI / "previa.svg").write_text('<svg xmlns="http://www.w3.org/2000/svg" width="1400" height="1664" viewBox="0 0 1400 1664"><rect width="1400" height="1664" fill="#FFF1D0"/>'
        + "".join(f'<g transform="translate({12 + k % 5 * 278} {12 + k // 5 * 276})">{miolo(c["id"])}</g>' for k, c in enumerate(lista)) + "</svg>")

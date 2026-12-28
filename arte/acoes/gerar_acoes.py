#!/usr/bin/env python3
"""Desenha a barra de ações rápidas da partida e copia para a Unity. Sem letras: os textos são da tela.
python3 gerar_acoes.py                   gera os SVG e copia para o jogo
python3 gerar_acoes.py PASTA [PASTA...]  copia para outras pastas Assets/TribunalZureta, em vez do jogo
python3 gerar_acoes.py --previa ...      também monta previa.png (precisa do Google Chrome)"""
import re, subprocess, sys, tempfile, uuid
from pathlib import Path

AQUI = Path(__file__).parent.resolve()
RAIZ = AQUI.parents[1]
JOGO = RAIZ / "jogo/Assets/TribunalZureta"
sys.dont_write_bytecode = True
sys.path.insert(0, str(RAIZ / "arte/comum"))
from traco import *

META_SVG = (JOGO / "Jogo/Regulamento/Arte/livrinho.svg.meta").read_text()
ESPACO = uuid.UUID("5f0c2b1e-7f0a-4b52-9f5e-3d1a5a8c2e77")  # o mesmo de gerar_casos.py: guid sempre igual para o mesmo caminho
PARDO, PARDO_ESC, BRILHO_MADEIRA = "#EBC07A", "#CF9A50", "#E09A5C"


def adesivo(corpo):
    """Contorno creme em volta do desenho, como no livrinho: destaca o símbolo na madeira e no fundo escuro."""
    borda = re.sub(r'fill="#\w+"', f'fill="{CREME}"', corpo)
    borda = re.sub(r'stroke="#\w+" stroke-width="([\d.]+)"', lambda m: f'stroke="{CREME}" stroke-width="{float(m[1]) + 11:g}"', borda)
    return borda + corpo


# ---- Símbolos, 144x144 ----
def falar():             # microfone tagarela
    corpo = (forma("M56 76 H88 L82 130 Q72 136 62 130 Z", MENTA_ESC, 7) + circ(72, 48, 35, CINZA_CLARO, 7) + caixa(46, 74, 52, 15, 7, OURO, 7)
             + olho(59, 37, 11, .5, -.3) + olho(86, 37, 11, -.3, .4) + boca(72, 54, 17, 18))
    return por(girar(corpo, 24, 72, 72), 12, 0) + linha("M42 29 Q32 48 40 68", 8, ROSA) + linha("M25 20 Q9 48 22 78", 8, ROSA)

def escrever():          # lápis mordido, no meio da folha
    lapis = (caixa(-13, -66, 26, 24, 9, ROSA, 7) + caixa(-13, -48, 26, 13, 2, CINZA_CLARO, 7) + forma("M-13 -36 H13 V28 L0 58 L-13 28 Z", OURO, 7)
             + forma("M-13 28 Q-6 22 0 28 Q6 22 13 28 L0 58 Z", CREME, 6) + forma("M-5 46 H5 L0 58 Z", TINTA, 3))
    return papel(20, 22, 84, 104, 4, CREME, -7) + por(lapis, 85, 72, .97, 38)

def artigos():           # o livrinho do mural, em quadrado
    return girar(caixa(20, 18, 104, 108, 12, CARMIM, 8) + caixa(32, 98, 92, 17, 3, "#FFF3D6", 6) + caixa(20, 18, 20, 108, 8, CARMIM_ESC, 7)
                 + circ(82, 60, 30, OURO, 7) + circ(71, 56, 9, CREME, 5) + circ(93, 56, 9, CREME, 5) + circ(73, 57, 3.5, TINTA, 0) + circ(91, 57, 3.5, TINTA, 0) + linha("M70 74 Q82 82 94 74", 5), -7, 72, 72)

def provas():            # lupa com um olho enorme do outro lado
    return (linha("M94 94 L122 122", 26) + linha("M98 98 L122 122", 12, MADEIRA_CLARA) + circ(60, 60, 45, OURO, 7) + circ(60, 60, 33, AZUL, 6)
            + elip(60, 62, 25, 19, CREME, 6) + circ(65, 63, 10, TINTA, 0) + circ(68, 59, 3.5, CREME, 0) + linha("M40 38 Q48 31 58 31", 6, BRANCO))

def depoimento():        # carta lacrada
    return girar(caixa(14, 30, 116, 88, 10, PARDO, 8) + linha("M20 112 L56 78 M124 112 L88 78", 6, PARDO_ESC) + forma("M18 34 H126 L82 80 Q72 89 62 80 Z", CREME, 7)
                 + circ(72, 80, 23, ROSA, 7) + olho(64, 77, 6, 0, 0).replace('stroke-width="7"', 'stroke-width="4"') + olho(81, 77, 6, 0, 0).replace('stroke-width="7"', 'stroke-width="4"') + linha("M65 90 H79", 5), -6, 72, 72)

def segredo():           # bandido de luva pedindo silêncio
    return (circ(72, 66, 50, ROXO, 8) + forma("M24 50 Q48 40 72 50 Q96 40 120 50 Q120 78 98 78 Q82 78 72 68 Q62 78 46 78 Q24 78 24 50 Z", TINTA, 4)
            + circ(50, 60, 11, CREME, 0) + circ(94, 60, 11, CREME, 0) + circ(55, 61, 5, TINTA, 0) + circ(99, 61, 5, TINTA, 0) + linha("M54 95 H90", 7)
            + forma("M50 132 Q46 112 62 110 V86 Q62 77 72 77 Q82 77 82 86 V108 Q100 108 98 132 Z", CREME, 7) + linha("M82 110 V120", 6))

def conversa():          # dois balões: um fala, o outro responde
    baloes = (forma("M22 20 H92 Q108 20 108 36 V62 Q108 78 92 78 H56 L34 100 L36 78 H22 Q8 78 8 62 V36 Q8 20 22 20 Z", OURO, 8) + linha("M28 40 H86 M28 58 H66", 7)
            + forma("M66 66 H122 Q136 66 136 80 V102 Q136 116 122 116 H118 L122 136 L98 116 H66 Q52 116 52 102 V80 Q52 66 66 66 Z", MENTA, 8) + olho(80, 90, 8, .3, .2) + olho(108, 90, 8, .3, .2))
    return por(baloes, 6, 4, .92)

# ---- Fundos para 9-slice: só o meio estica, e nele não há curva nem enfeite ----
def tecla():             # 48x48
    return caixa(2.5, 2.5, 43, 43, 9, CREME_ESC, 5) + caixa(7.5, 5, 33, 30, 6, CREME, 0)

def botao_controle():    # 48x48; o lado reto de 2 px, no meio, é o que estica
    return caixa(2.5, 2.5, 43, 43, 20.5, ROXO, 5) + caixa(6.5, 5, 35, 34, 16, VINHO, 0)

def ficha():             # 120x120, o painel do balcão
    return (caixa(4, 4, 112, 112, 18, MADEIRA_CLARA, 8) + caixa(14, 18, 92, 88, 12, MADEIRA_ESC, 0) + caixa(20, 24, 80, 76, 8, MADEIRA, 0) + linha("M22 13 H98", 4, BRILHO_MADEIRA))

SIMBOLOS = (falar, escrever, artigos, provas, depoimento, segredo, conversa)
FUNDOS = {"tecla": (48, tecla), "botao-controle": (48, botao_controle), "ficha": (120, ficha)}


def gravar(caminho, conteudo):
    if not caminho.exists() or caminho.read_text() != conteudo:
        caminho.write_text(conteudo)

def exportar(origem, destino, jogo):
    """Copia para a Unity, com o .meta antes do arquivo. O .meta que já existir fica como está."""
    guid = lambda p: uuid.uuid5(ESPACO, f"jogo/Assets/TribunalZureta/{p.relative_to(jogo)}").hex
    destino.parent.mkdir(parents=True, exist_ok=True)
    p = destino.parent
    while p != jogo:
        if not (meta := Path(f"{p}.meta")).exists():
            meta.write_text(f"fileFormatVersion: 2\nguid: {guid(p)}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {{}}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n")
        p = p.parent
    if not (meta := Path(f"{destino}.meta")).exists():
        meta.write_text(re.sub(r"guid: \w{32}\nScripted", f"guid: {guid(destino)}\nScripted", META_SVG))
    gravar(destino, origem.read_text())

def gerar(jogos):
    (AQUI / "svg").mkdir(exist_ok=True)
    pecas = [(d.__name__, 144, adesivo(d()), "Resources/Acoes") for d in SIMBOLOS] + [(n, l, d(), "Jogo/Acoes/Arte") for n, (l, d) in FUNDOS.items()]
    for nome, lado, corpo, pasta in pecas:
        arquivo = AQUI / f"svg/{nome}.svg"
        gravar(arquivo, f'<svg xmlns="http://www.w3.org/2000/svg" width="{lado}" height="{lado}" viewBox="0 0 {lado} {lado}">\n{corpo}\n</svg>\n')
        for jogo in jogos: exportar(arquivo, jogo / pasta / f"{nome}.svg", jogo)


# ---- Prévia ----
def previa():
    """Símbolos a 230 e 72 px e a barra montada com 9-slice, em fundo claro, escuro e de madeira. Textos só aqui."""
    img = lambda n, t: f'<img src="file://{AQUI}/svg/{n}.svg" style="width:{t}px;height:{t}px">'
    fatia = lambda n, c, w, h, miolo: (f'<div style="box-sizing:border-box;width:{w}px;height:{h}px;border-style:solid;border-width:{" ".join(f"{x}px" for x in c)};border-image:url(file://{AQUI}/svg/{n}.svg) {" ".join(map(str, c))} fill;position:relative">'
                                       f'<div style="position:absolute;inset:-{c[0]}px -{c[1]}px -{c[2]}px -{c[3]}px;display:flex;align-items:center;justify-content:center;gap:12px;font:26px Titulo">{miolo}</div></div>')
    T, B, F = (14, 14, 20, 14), (23, 23, 24, 23), (32, 32, 32, 32)   # fatias: cima, direita, baixo, esquerda
    nomes = [d.__name__ for d in SIMBOLOS]
    def faixa(fundo):
        tecla_ = lambda t, w: fatia("tecla", T, w, 48, f'<span style="margin-bottom:8px;color:{TINTA}">{t}</span>')
        botao_ = lambda t, w: fatia("botao-controle", B, w, 48, f'<span style="margin-bottom:5px;color:{CREME}">{t}</span>')
        grandes = "".join(img(n, 230) for n in nomes)
        barra = "".join(fatia("ficha", F, 200 if k else 290, 120, img(n, 72) + (tecla_("RVTPCGH"[k], 48) if k % 2 else botao_("RT", 74))) for k, n in enumerate(nomes))
        return f'<div style="background:{fundo};padding:14px 20px"><div>{grandes}</div><div style="display:flex;gap:14px;align-items:center;margin-top:10px">{barra}{tecla_("Shift", 110)}{tecla_("F", 48)}{botao_("A", 48)}</div></div>'
    soltos = lambda fundo: f'<div style="background:{fundo};padding:10px 20px;display:inline-block">' + "".join(img(n, 72) for n in nomes) + "".join(img(n, 48) for n in nomes) + "</div>"
    with tempfile.TemporaryDirectory() as tmp:
        html = Path(tmp) / "tela.html"
        html.write_text(f'<meta charset="utf-8"><style>@font-face{{font-family:Titulo;src:url("file://{JOGO}/Jogo/Menu/Fontes/TitanOne-Regular.ttf")}}body{{margin:0;overflow:hidden;background:{MADEIRA}}}</style>'
                        + faixa(CREME) + faixa(VINHO) + soltos(CREME) + soltos(TINTA) + soltos(MADEIRA))
        subprocess.run(["google-chrome", "--headless=new", "--disable-gpu", "--hide-scrollbars", "--allow-file-access-from-files", f"--user-data-dir={tmp}/perfil", "--window-size=1660,1010", f"--screenshot={AQUI}/previa.png", f"file://{html}"], check=True, capture_output=True)

if __name__ == "__main__":
    pastas = [Path(a).resolve() for a in sys.argv[1:] if a != "--previa"]
    for p in pastas:
        if p.name != "TribunalZureta" or not p.is_dir(): raise SystemExit(f"Não é uma pasta Assets/TribunalZureta: {p}")
    gerar(pastas or [JOGO])
    if "--previa" in sys.argv: previa()

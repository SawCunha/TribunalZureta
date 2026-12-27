#!/usr/bin/env python3
"""Desenha o quadro da história do juiz e copia para Jogo/Historia/Arte. Sem letras: os textos são da tela."""
import re, sys, uuid
from pathlib import Path

AQUI = Path(__file__).parent.resolve()
RAIZ = AQUI.parents[1]
sys.dont_write_bytecode = True
sys.path.insert(0, str(RAIZ / "arte/comum"))
from traco import *

JOGO = RAIZ / "jogo/Assets/TribunalZureta"
DESTINO = JOGO / "Jogo/Historia/Arte"
MODELO = (JOGO / "Jogo/Regulamento/Arte/livrinho.svg.meta").read_text()
ESPACO = uuid.UUID("5f0c2b1e-7f0a-4b52-9f5e-3d1a5a8c2e77")  # o mesmo de gerar_casos.py: guid sempre igual para o mesmo caminho
PAPEL, PAPEL_ESC = "#FFF3D6", "#EBD3A2"


def folha():             # 1180x960, carta comprida com uma dobra no canto e fita em cima
    return (forma("M34 46 H1150 V930 H34 Z", TINTA, 0) + forma("M22 30 H1136 V826 L1046 916 H22 Z", PAPEL, 10) + forma("M1136 826 H1062 Q1046 826 1046 842 V916 Z", PAPEL_ESC, 8)
            + linha("M70 176 H1088", 6, PAPEL_ESC) + girar(caixa(470, 6, 220, 52, 4, ROSA, 7) + "".join(linha(f"M{x} 14 V50", 6, "#F48AA0") for x in (510, 550, 590, 630, 650)), -2, 580, 32))

def moldura():           # 540x660, retrato de parede; o rosto entra em (50, 70), com 440x480
    cantos = "".join(circ(x, y, 24, OURO, 8) + circ(x, y, 8, CARMIM, 0) for x in (44, 496) for y in (64, 556))
    return (linha("M270 8 L120 60 M270 8 L420 60", 8, MADEIRA_ESC) + circ(270, 12, 11, CINZA_CLARO, 6) + caixa(20, 40, 500, 540, 26, OURO, 11) + caixa(50, 70, 440, 480, 12, VINHO, 9)
            + linha("M36 100 V520 M504 100 V520", 6, OURO_ESC) + cantos)

def fundo():             # 440x480, papel de parede atrás do juiz
    return (caixa(0, 0, 440, 480, 0, ROXO, 0) + "".join(caixa(x, 0, 36, 480, 0, VINHO_CLARO, 0) for x in range(18, 440, 74)) + circ(220, 210, 176, OURO, 0) + circ(220, 210, 146, "#FFD27A", 0))

def placa():             # 540x96, com o nome do juiz
    return caixa(8, 8, 524, 78, 18, OURO, 10) + caixa(24, 22, 492, 50, 10, CREME, 0) + circ(34, 47, 6, OURO_ESC, 4) + circ(506, 47, 6, OURO_ESC, 4)

def carta():             # 96x96, botão de reler: carta com um coração
    return girar(caixa(10, 22, 76, 56, 8, CREME, 7) + linha("M14 28 L48 56 L82 28", 6) + por(forma("M0 26 Q-34 2 -22 -16 Q-8 -28 0 -10 Q8 -28 22 -16 Q34 2 0 26 Z", ROSA, 6), 48, 58, .8), -6, 48, 48)

def seta():              # 48x72, aponta para a direita
    return linha("M14 12 L34 36 L14 60", 21) + linha("M14 12 L34 36 L14 60", 9, OURO)


PECAS = {"folha": (1180, 960, folha), "moldura": (540, 660, moldura), "fundo": (440, 480, fundo), "placa": (540, 96, placa), "carta": (96, 96, carta), "seta": (48, 72, seta)}

if __name__ == "__main__":
    guid = lambda p: uuid.uuid5(ESPACO, str(p.relative_to(RAIZ))).hex
    (AQUI / "svg").mkdir(exist_ok=True)
    if not DESTINO.exists():
        Path(f"{DESTINO}.meta").write_text(f"fileFormatVersion: 2\nguid: {guid(DESTINO)}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {{}}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n")
        DESTINO.mkdir()
    for nome, (w, h, desenho) in PECAS.items():
        texto = f'<svg xmlns="http://www.w3.org/2000/svg" width="{w}" height="{h}" viewBox="0 0 {w} {h}">\n{desenho()}\n</svg>\n'
        (AQUI / f"svg/{nome}.svg").write_text(texto)
        meta = DESTINO / f"{nome}.svg.meta"
        if not meta.exists(): meta.write_text(re.sub(r"guid: \w{32}\nScripted", f"guid: {guid(DESTINO / f'{nome}.svg')}\nScripted", MODELO))
        (DESTINO / f"{nome}.svg").write_text(texto)

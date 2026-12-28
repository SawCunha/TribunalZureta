#!/usr/bin/env python3
"""Desenha o papel timbrado da ata do julgamento e copia para Jogo/Ata/Arte. Sem letras: os textos são da folha."""
import re, sys, uuid
from pathlib import Path

AQUI = Path(__file__).parent.resolve()
RAIZ = AQUI.parents[1]
sys.dont_write_bytecode = True
sys.path.insert(0, str(RAIZ / "arte/comum"))
from traco import *

JOGO = RAIZ / "jogo/Assets/TribunalZureta"
DESTINO = JOGO / "Jogo/Ata/Arte"
MODELO = (JOGO / "Jogo/Regulamento/Arte/livrinho.svg.meta").read_text()
ESPACO = uuid.UUID("5f0c2b1e-7f0a-4b52-9f5e-3d1a5a8c2e77")  # o mesmo de gerar_casos.py: guid sempre igual para o mesmo caminho
PAPEL, PAPEL_ESC = "#FFF3D6", "#EBD3A2"


def olhinho(x, y, r): return circ(x, y, r, CREME, 6) + espiral(x, y, r * .7, voltas=1.7, t=3.5)

def martelo():           # em volta de (0, 0), com a cara de quem acordou batendo
    cabeca = caixa(-52, -30, 104, 60, 14, MADEIRA, 8) + caixa(-62, -38, 24, 76, 10, OURO, 7) + caixa(38, -38, 24, 76, 10, OURO, 7)
    return girar(caixa(-9, 24, 18, 66, 8, MADEIRA_ESC, 7) + cabeca + olhinho(-18, -2, 20) + olhinho(22, -2, 17), -24, 0, 0)

def papel():             # 1600x1200: o timbre em cima, a moldura do juiz à direita e o pé embaixo
    espirais = "".join(espiral(x, y, 30, t=7, cor=VINHO_CLARO) for x in (32, 1568) for y in range(60, 1200, 120)) + "".join(espiral(x, y, 30, t=7, cor=VINHO_CLARO) for x in range(152, 1500, 120) for y in (14, 1186))
    folha = (caixa(56, 52, 1500, 1112, 22, TINTA, 0) + caixa(44, 38, 1512, 1112, 22, PAPEL, 10) + caixa(66, 60, 1468, 1068, 12, "none", 0).replace("/>", f' stroke="{PAPEL_ESC}" stroke-width="5"/>'))
    timbre = (forma("M44 60 Q44 38 66 38 H1534 Q1556 38 1556 60 V214 H44 Z", VINHO, 10) + linha("M56 198 H1544", 7, OURO)
              + circ(156, 142, 98, OURO, 10) + circ(156, 142, 78, CREME, 6) + por(martelo(), 150, 134, .92))
    moldura = (caixa(1152, 252, 344, 374, 24, OURO, 10) + caixa(1174, 274, 300, 330, 10, ROXO, 8) + circ(1324, 430, 128, OURO, 0) + circ(1324, 430, 106, "#FFD27A", 0)
               + "".join(circ(x, y, 8, CARMIM, 4) for x in (1166, 1482) for y in (266, 612)))
    pe = linha("M96 1082 H1504", 6, PAPEL_ESC)
    return caixa(0, 0, 1600, 1200, 0, VINHO, 0) + espirais + folha + timbre + moldura + pe


PECAS = {"papel": (1600, 1200, papel)}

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

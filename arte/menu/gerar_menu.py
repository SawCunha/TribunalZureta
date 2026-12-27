#!/usr/bin/env python3
"""Desenha os atalhos do menu (livro dos juízes e status) e os vereditos da tela de status, e copia para Jogo/Menu/Arte.
Sem letras: os textos são da tela."""
import re, sys, uuid
from pathlib import Path

AQUI = Path(__file__).parent.resolve()
RAIZ = AQUI.parents[1]
sys.dont_write_bytecode = True
sys.path.insert(0, str(RAIZ / "arte/comum"))
from traco import *

JOGO = RAIZ / "jogo/Assets/TribunalZureta"
DESTINO = JOGO / "Jogo/Menu/Arte"
MODELO = (JOGO / "Jogo/Regulamento/Arte/livrinho.svg.meta").read_text()
ESPACO = uuid.UUID("5f0c2b1e-7f0a-4b52-9f5e-3d1a5a8c2e77")  # o mesmo de gerar_casos.py: guid sempre igual para o mesmo caminho
PAPEL = "#FFF3D6"


def livro_dos_juizes():  # 170x150, par do livrinho dos artigos, com um juiz de peruca na capa
    cachos = "".join(circ(x, y, 9, BRANCO, 5) for x, y in ((64, 58), (62, 74), (66, 89), (124, 58), (126, 74), (122, 89)))
    peruca = forma("M66 56 Q68 32 94 32 Q120 32 122 56 Q108 48 94 48 Q80 48 66 56 Z", BRANCO, 5)
    rosto = circ(94, 68, 24, "#F2B98C", 5) + circ(85, 66, 7, CREME, 4) + circ(103, 66, 7, CREME, 4) + circ(87, 67, 2.6, TINTA, 0) + circ(101, 67, 2.6, TINTA, 0) + linha("M86 82 Q94 78 102 82", 4)
    return girar(caixa(12, 12, 146, 128, 20, CREME, 0) + caixa(22, 22, 126, 108, 12, AZUL_ESC, 8) + caixa(36, 104, 112, 18, 4, PAPEL, 5) + caixa(22, 22, 20, 108, 8, "#2C5A8A", 6) + cachos + rosto + peruca, 6, 85, 75)

def status():            # 170x150, prancheta com barras que sobem e um carimbo
    barras = "".join(caixa(x, 112 - h, 18, h, 4, cor, 5) for x, h, cor in ((52, 22, ROSA), (76, 38, OURO), (100, 56, MENTA)))
    return girar(caixa(26, 6, 118, 138, 20, CREME, 0) + caixa(36, 18, 98, 116, 12, MADEIRA, 8) + caixa(46, 34, 78, 90, 6, PAPEL, 5) + barras + caixa(66, 10, 38, 22, 8, CINZA_CLARO, 6), -5, 85, 75)

# Vereditos, 64x64: a forma muda junto com a cor, para quem não distingue as cores.
def absolvido(): return circ(32, 32, 26, MENTA, 6) + linha("M20 33 L29 42 L45 23", 8)
def condenado(): return caixa(8, 8, 48, 48, 12, ROSA, 6) + linha("M22 22 L42 42 M42 22 L22 42", 8)
def suprema(): return brilho(32, 32, 30, OURO, 5) + circ(32, 32, 9, CARMIM, 4)

PECAS = {"livro-dos-juizes": (170, 150, livro_dos_juizes), "status": (170, 150, status),
         "absolvido": (64, 64, absolvido), "condenado": (64, 64, condenado), "suprema": (64, 64, suprema)}

if __name__ == "__main__":
    (AQUI / "svg").mkdir(exist_ok=True)
    for nome, (w, h, desenho) in PECAS.items():
        texto = f'<svg xmlns="http://www.w3.org/2000/svg" width="{w}" height="{h}" viewBox="0 0 {w} {h}">\n{desenho()}\n</svg>\n'
        (AQUI / f"svg/{nome}.svg").write_text(texto)
        destino = DESTINO / f"{nome}.svg"
        meta = Path(f"{destino}.meta")
        guid = uuid.uuid5(ESPACO, str(destino.relative_to(RAIZ))).hex
        if not meta.exists(): meta.write_text(re.sub(r"guid: \w{32}\nScripted", f"guid: {guid}\nScripted", MODELO))
        destino.write_text(texto)

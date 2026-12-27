#!/usr/bin/env python3
"""Desenha o ícone do jogo (o martelo zureta do logo) e grava os PNG que a Unity põe no executável.
Até 48 pixels usa um desenho mais simples, só com a cabeça do martelo; em 16, também sem a moldura. Precisa do Chrome e do Pillow."""
import math, re, shutil, subprocess, sys, tempfile, uuid
from pathlib import Path
from PIL import Image

AQUI = Path(__file__).parent.resolve()
RAIZ = AQUI.parents[1]
sys.dont_write_bytecode = True
sys.path.insert(0, str(RAIZ / "arte/comum"))
from traco import *

DESTINO = RAIZ / "jogo/Assets/TribunalZureta/Icone"
TAMANHOS = (1024, 512, 256, 128, 64, 48, 32, 16)  # os que a Unity pede para Windows e Linux
ESPACO = uuid.UUID("5f0c2b1e-7f0a-4b52-9f5e-3d1a5a8c2e77")  # o mesmo de gerar_casos.py: guid sempre igual para o mesmo caminho


def fundo(raios):
    c, n = 512, 16
    d = " ".join(f"M{c} {c} L{c + 800 * math.cos(2 * math.pi * k / n):.1f} {c + 800 * math.sin(2 * math.pi * k / n):.1f} "
                 f"L{c + 800 * math.cos(2 * math.pi * (k + .5) / n):.1f} {c + 800 * math.sin(2 * math.pi * (k + .5) / n):.1f} Z" for k in range(n))
    return ('<clipPath id="c"><rect x="40" y="40" width="944" height="944" rx="210"/></clipPath>'
            f'<g clip-path="url(#c)"><rect width="1024" height="1024" fill="{VINHO}"/>' + (f'<path d="{d}" fill="{ROXO}" opacity=".55"/>' if raios else "") + "</g>"
            f'<rect x="40" y="40" width="944" height="944" rx="210" fill="none" stroke="{OURO}" stroke-width="{36 if raios else 60}"/>')


def grande():
    martelo = re.sub(r"</?svg[^>]*>", "", (RAIZ / "arte/abertura/svg/martelo-zureta.svg").read_text())
    return fundo(True) + f'<g transform="translate(512 520) rotate(16) scale(1.5) translate(-210 -270)">{martelo}</g>'


def pequeno(moldura=True):
    # Em 16 pixels não sobra espaço para a moldura: fica só a cabeça do martelo.
    return ((fundo(False) if moldura else "") + f'<g transform="rotate({8 if moldura else 0} 512 512) translate(512 512) scale({1 if moldura else 1.2}) translate(-512 -512)">'
            + caixa(190, 280, 644, 464, 40, MADEIRA, 44)
            + caixa(110, 230, 150, 564, 50, OURO, 44) + caixa(764, 230, 150, 564, 50, OURO, 44)
            + circ(420, 440, 104, CREME, 36) + circ(420, 440, 40, TINTA, 0) + circ(638, 430, 80, CREME, 36) + circ(655, 415, 32, TINTA, 0)
            + linha("M380 630 Q530 730 670 600", 48) + "</g>")


def main():
    DESTINO.mkdir(exist_ok=True)
    (AQUI / "svg").mkdir(exist_ok=True)
    mestres = {}
    with tempfile.TemporaryDirectory() as t:
        for nome, desenho in (("icone", grande), ("icone-pequeno", pequeno), ("icone-minimo", lambda: pequeno(False))):
            arquivo = AQUI / f"svg/{nome}.svg"
            arquivo.write_text(f'<svg xmlns="http://www.w3.org/2000/svg" width="1024" height="1024" viewBox="0 0 1024 1024">\n{desenho()}\n</svg>\n')
            subprocess.run(["google-chrome", "--headless=new", f"--user-data-dir={t}/chrome", "--default-background-color=00000000", "--hide-scrollbars",
                            "--window-size=1024,1200", f"--screenshot={t}/{nome}.png", arquivo.as_uri()], check=True, capture_output=True, timeout=60)
            mestres[nome] = Image.open(f"{t}/{nome}.png").convert("RGBA").crop((0, 0, 1024, 1024))
    for lado in TAMANHOS:
        destino = DESTINO / f"icone-{lado}.png"
        mestres["icone" if lado > 48 else "icone-pequeno" if lado > 16 else "icone-minimo"].resize((lado, lado), Image.LANCZOS).save(destino, optimize=True)
        meta = Path(f"{destino}.meta")
        if not meta.exists():
            guid = uuid.uuid5(ESPACO, str(destino.relative_to(RAIZ))).hex
            meta.write_text((AQUI / "modelo.meta").read_text().replace("GUID", guid))
    shutil.copy(DESTINO / "icone-512.png", AQUI / "icone.png")  # prévia e atalho do Linux
    ico = [Image.open(DESTINO / f"icone-{l}.png") for l in (256, 128, 64, 48, 32, 16)]
    ico[0].save(AQUI / "icone.ico", sizes=[i.size for i in ico], append_images=ico[1:])  # para um instalador do Windows


if __name__ == "__main__":
    main()

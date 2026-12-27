#!/usr/bin/env python3
"""Gera o instalador de Windows a partir da pasta montada por scripts/build.py, pelo NSIS (scripts/instalador.nsi).

  python3 scripts/instalador-windows.py                                     só confere se o NSIS está instalado
  python3 scripts/instalador-windows.py <pasta montada> <versão> <saída>

Sem as IAs, a saída é um .exe. Com elas, é uma pasta com o .exe e a pasta "ia" ao lado, que vão sempre juntos:
o NSIS não passa de 2 GB por instalador. No mesmo disco, "ia" sai como hardlinks.
"""
import hashlib
import os
import re
import shutil
import subprocess
import sys
import tempfile
from pathlib import Path, PureWindowsPath

RAIZ = Path(__file__).resolve().parent.parent
CASA = Path(os.environ["LOCALAPPDATA"]) if os.name == "nt" else Path.home() / ".local/share"
BASE = Path(os.environ.get("TRIBUNAL_BASE") or CASA / "tribunal-zureta")


def erro(texto):
    sys.exit("ERRO: " + texto)


def achar_nsis():
    """O programa e o ambiente dele: o de scripts/instalar.sh fica fora do lugar de costume."""
    instalado = BASE / "ferramentas/nsis/usr"
    if (instalado / "bin/makensis").is_file():
        return str(instalado / "bin/makensis"), {**os.environ, "NSISDIR": str(instalado / "share/nsis")}
    no_windows = (Path(os.environ.get(v, "")) / "NSIS/makensis.exe" for v in ("ProgramFiles(x86)", "ProgramFiles"))
    programa = shutil.which("makensis") or next((str(p) for p in no_windows if p.is_file()), None)
    if programa:
        return programa, None
    erro("falta o NSIS, que gera o instalador de Windows. Rode: python3 scripts/build.py --instalar")


def soma_de(arquivo):
    with open(arquivo, "rb") as f:
        return hashlib.file_digest(f, "sha256").hexdigest()


def texto(caminho):
    """Um caminho entre aspas do NSIS: lá, $ começa uma variável."""
    if '"' in str(caminho) or "\n" in str(caminho):
        erro(f"nome de arquivo que o Windows não aceita: {caminho}")
    return '"' + str(caminho).replace("$", "$$") + '"'


def instalado(caminho):
    return '"$INSTDIR' + texto(PureWindowsPath("/") / caminho)[1:]


def kb(arquivo):
    return arquivo.stat().st_size // 1024 + 1


def listar(pasta):
    arquivos = sorted(p for p in pasta.rglob("*") if p.is_file())
    fora = [p for p in arquivos if p.relative_to(pasta).parts[0] == "ia"]
    dentro = [p for p in arquivos if p not in set(fora)]
    no_windows = {p: PureWindowsPath(p.relative_to(pasta)) for p in arquivos}

    linhas = ["!macro InstalarArquivos"]
    atual = None
    for p in dentro:
        if p.parent != atual:
            atual = p.parent
            linhas.append(f"  SetOutPath {instalado(no_windows[p].parent)}")
        # A origem vai sem escape: ali o NSIS não troca variáveis.
        linhas.append(f'  File {texto("/oname=" + p.name)} "{p}"')
    linhas += ["!macroend", "", "!macro ProcurarDados"]
    linhas += [f"  !insertmacro ProcurarDado {texto(no_windows[p])}" for p in fora]
    linhas += ["!macroend", "", "!macro CopiarDados"]
    linhas += [f"  !insertmacro CopiarDado {texto(no_windows[p].parent)} {texto(p.name)} {soma_de(p)} {kb(p)}" for p in fora]
    linhas += ["!macroend", "", "!macro ApagarArquivos"]
    linhas += [f"  Delete {instalado(no_windows[p])}" for p in arquivos]
    # Sem /r: pasta com algo do jogador dentro fica.
    pastas = sorted({q for p in no_windows.values() for q in p.parents if q.parts}, key=lambda q: -len(q.parts))
    linhas += [f"  RMDir {instalado(q)}" for q in pastas]
    linhas.append("!macroend")
    return "\n".join(linhas) + "\n", sum(map(kb, arquivos)), bool(fora)


def main():
    if len(sys.argv) not in (1, 4):
        sys.exit(__doc__)
    makensis, ambiente = achar_nsis()
    if len(sys.argv) == 1:
        return
    pasta, versao, saida = Path(sys.argv[1]).resolve(), sys.argv[2], Path(sys.argv[3]).resolve()
    if not (pasta / "TribunalZureta.exe").is_file():
        erro(f"falta {pasta}/TribunalZureta.exe")

    lista, total_kb, com_ias = listar(pasta)
    nome = f"TribunalZureta-{versao}-windows-instalador" if com_ias else f"TribunalZureta-{versao}-windows-sem-ias-instalador"
    destino = saida / nome
    numeros = re.match(r"(\d+)\.(\d+)\.(\d+)", versao)
    with tempfile.TemporaryDirectory(dir=saida, prefix=".instalador.") as temporaria:
        temporaria = Path(temporaria)
        (temporaria / "lista.nsh").write_text(lista, encoding="utf-8")
        definicoes = {
            "VERSAO": versao,
            "VERSAO_NUMERICA": ".".join(numeros.groups() if numeros else "000") + ".0",
            "SAIDA": temporaria / "instalador.exe",
            "ICONE": RAIZ / "arte/icone/icone.ico",
            "LISTA": temporaria / "lista.nsh",
            "KB_INSTALADOS": total_kb,
            # Com folga para o desinstalador e os arredondamentos do disco.
            "MB_NECESSARIOS": total_kb // 1024 + 200,
        }
        if com_ias:
            definicoes["COM_IAS"] = 1
        comando = [makensis, "-V2", "-WX", "-INPUTCHARSET", "UTF8", *(f"-D{k}={v}" for k, v in definicoes.items()), str(RAIZ / "scripts/instalador.nsi")]
        if subprocess.run(comando, env=ambiente).returncode != 0:
            erro("o NSIS não gerou o instalador.")
        if com_ias:
            if destino.exists():
                shutil.rmtree(destino)
            destino.mkdir()
            shutil.copytree(pasta / "ia", destino / "ia", copy_function=ligar)
            final = destino / "Instalar Tribunal Zureta.exe"
        else:
            final = saida / (nome + ".exe")
        (temporaria / "instalador.exe").replace(final)
    final.chmod(0o644)
    junto = f" e a pasta \"ia\" ao lado, {total_kb / 1024 / 1024:.1f} GB instalados; distribua os dois juntos" if com_ias else ""
    print(f"Instalador: {final} ({final.stat().st_size / 1e6:.0f} MB){junto}")


def ligar(origem, destino):
    try:
        os.link(origem, destino)
    except OSError:  # outro disco
        shutil.copyfile(origem, destino)


main()

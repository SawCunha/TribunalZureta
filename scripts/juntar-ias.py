#!/usr/bin/env python3
"""Junta as IAs que o jogo usa na pasta "ia" do pacote. Usado por scripts/build.py.

  python3 scripts/juntar-ias.py linux             só confere se não falta nada (linux ou windows)
  python3 scripts/juntar-ias.py linux <pasta>     confere as somas e cria <pasta>/ia

Os arquivos vêm de TRIBUNAL_BASE ou ~/.local/share/tribunal-zureta. No mesmo disco, os modelos
entram como hardlinks: não ocupam espaço, mas não os altere na pasta criada.
Os caminhos são os de jogo/Assets/TribunalZureta/Motor/ArquivosDeIA.cs.
"""
import hashlib
import json
import os
import re
import shutil
import struct
import subprocess
import sys
import tempfile
import zipfile
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

RAIZ = Path(__file__).resolve().parent.parent
CASA = Path(os.environ["LOCALAPPDATA"]) if os.name == "nt" else Path.home() / ".local/share"
BASE = Path(os.environ.get("TRIBUNAL_BASE") or CASA / "tribunal-zureta")
ATORES = RAIZ / "jogo/Assets/TribunalZureta/Resources/Dados/atores.json"
SOMAS = Path(__file__).with_name("ias.sha256")
LLAMA_WINDOWS = "llama.cpp/llama-b13368-bin-win-vulkan-x64.zip"
SOMA_LLAMA_WINDOWS = "77549767d85ad0fa04d8c5823394baad7b24ee032e2f444b065c65d51e125a07"

# Bibliotecas que o Ubuntu 22.04 e o 24.04 já trazem instaladas.
DO_LINUX = {"libc.so.6", "libm.so.6", "libdl.so.2", "libpthread.so.0", "librt.so.1", "ld-linux-x86-64.so.2", "libstdc++.so.6",
            "libgcc_s.so.1", "libgomp.so.1", "libssl.so.3", "libcrypto.so.3", "libz.so.1", "libzstd.so.1", "libvulkan.so.1"}
GLIBC = (2, 35)  # Ubuntu 22.04
DO_WINDOWS = {"advapi32.dll", "bcrypt.dll", "bcryptprimitives.dll", "crypt32.dll", "dbghelp.dll", "gdi32.dll", "iphlpapi.dll", "kernel32.dll",
              "ntdll.dll", "ole32.dll", "oleaut32.dll", "psapi.dll", "rpcrt4.dll", "shell32.dll", "shlwapi.dll", "user32.dll", "userenv.dll",
              "version.dll", "vulkan-1.dll", "wininet.dll", "winmm.dll", "ws2_32.dll"}
# Do Visual C++: nem todo Windows tem. A Unity as põe ao lado do jogo, mas cada servidor só procura na pasta dele.
DO_VISUAL_C = re.compile(r"(msvcp|vcruntime|concrt)140\w*\.dll", re.I)


def erro(texto):
    sys.exit("ERRO: " + texto)


def vozes_do_jogo():
    vozes = set()

    def visitar(ator):
        vozes.add(ator["voz"])
        for nativo in ator.get("nativos", {}).values():
            visitar(nativo)

    for ator in json.loads(ATORES.read_text(encoding="utf-8")).values():
        visitar(ator)
    return sorted(vozes)


def somas():
    return {nome: soma for soma, nome in (linha.split(maxsplit=1) for linha in SOMAS.read_text().splitlines())}


def soma_de(arquivo):
    with open(arquivo, "rb") as f:
        return hashlib.file_digest(f, "sha256").hexdigest()


def conferir_existencia(sistema, esperadas):
    faltas = [f"a voz {voz}, usada em atores.json: inclua em scripts/ias.sha256 e em scripts/instalar-voz.sh"
              for voz in vozes_do_jogo() if f"voz/zonos3/vozes-teste/{voz}.embedding.npy" not in esperadas]
    faltas += [f"{BASE / nome}: rode scripts/build.py" for nome in esperadas if not (BASE / nome).is_file()]
    servidor = BASE / "voz/servidor" / sistema
    if sistema == "linux":
        if not (BASE / "llama.cpp/linux/llama-server").is_file():
            faltas.append(f"{BASE}/llama.cpp/linux/llama-server: rode scripts/instalar.sh ia")
        if not (servidor / "zonos3-server").is_file():
            faltas.append(f"{servidor}/zonos3-server, o servidor de voz para qualquer PC: rode scripts/compilar-voz.sh")
    else:
        if not (BASE / LLAMA_WINDOWS).is_file():
            faltas.append(f"{BASE / LLAMA_WINDOWS}: rode scripts/instalar.sh ia")
        if not (servidor / "zonos3-server.exe").is_file():
            faltas.append(f"{servidor}/zonos3-server.exe, o servidor de voz: rode scripts/build.py num Windows; veja docs/tecnico/voz-windows.md")
    if faltas:
        erro(f"faltam arquivos para o pacote de {sistema} com as IAs:\n  - " + "\n  - ".join(faltas))


def objdump(*opcoes):
    return subprocess.run(["objdump", *map(str, opcoes)], check=True, capture_output=True, text=True, env={**os.environ, "LC_ALL": "C"}).stdout


def dependencias(programa):
    if programa.suffix.lower() in (".exe", ".dll"):
        return dependencias_do_windows(programa.read_bytes())
    return re.findall(r"^\s*NEEDED\s+(\S+)", objdump("-p", programa), re.M)


def dependencias_do_windows(dados):
    """As DLLs que um programa de 64 bits pede, lidas do cabeçalho dele: o Windows não tem o objdump."""
    pe = struct.unpack_from("<I", dados, 0x3C)[0]
    secoes, opcional = struct.unpack_from("<H", dados, pe + 6)[0], struct.unpack_from("<H", dados, pe + 20)[0]
    if dados[pe:pe + 4] != b"PE\0\0" or struct.unpack_from("<H", dados, pe + 24)[0] != 0x20B:
        erro("programa do Windows que não é de 64 bits")
    tabela = pe + 24 + opcional

    def posicao(endereco):
        for i in range(secoes):
            tamanho, inicio, no_arquivo, onde = struct.unpack_from("<IIII", dados, tabela + 40 * i + 8)
            if inicio <= endereco < inicio + max(tamanho, no_arquivo):
                return endereco - inicio + onde

    nomes = []
    # Diretório 1: bibliotecas comuns, com o nome no campo 12; 13: as de carga tardia, com o nome no campo 4.
    for diretorio, passo, campo in ((1, 20, 12), (13, 32, 4)):
        endereco = struct.unpack_from("<I", dados, pe + 24 + 112 + 8 * diretorio)[0]
        item = posicao(endereco) if endereco else None
        while item is not None and (nome := struct.unpack_from("<I", dados, item + campo)[0]):
            comeco = posicao(nome)
            nomes.append(dados[comeco:dados.index(b"\0", comeco)].decode("ascii"))
            item += passo
    return nomes


def copiar_programas(origem, destino, iniciais, jogo):
    """Copia os programas e, das bibliotecas ao lado deles, só as que usam."""
    disponiveis = {p.name.lower(): p for p in jogo.iterdir() if DO_VISUAL_C.fullmatch(p.name)}
    disponiveis.update({p.name.lower(): p for p in origem.iterdir()})
    fila = list(iniciais)
    destino.mkdir(parents=True, exist_ok=True)
    while fila:
        nome = fila.pop()
        fonte = disponiveis.get(nome.lower())
        if fonte is None or (destino / nome).exists():
            continue
        # Com o nome pelo qual é procurada, e não como link: nem todo extrator cria links.
        shutil.copyfile(fonte.resolve(), destino / nome)
        (destino / nome).chmod(0o755)
        fila += dependencias(fonte)


def conferir_programas(pasta, sistema):
    """Nada pode depender de algo que não venha junto ou não seja do sistema."""
    problemas = []
    juntos = {p.name.lower() for p in pasta.iterdir()}
    for programa in sorted(pasta.iterdir()):
        for nome in dependencias(programa):
            do_sistema = nome in DO_LINUX if sistema == "linux" else nome.lower() in DO_WINDOWS or nome.lower().startswith("api-ms-win-")
            if nome.lower() not in juntos and not do_sistema:
                problemas.append(f"{programa.name} precisa de {nome}")
        if sistema == "linux":
            cabecalho = objdump("-p", programa)
            for caminho in re.findall(r"(?:RUNPATH|RPATH)\s+(\S+)", cabecalho):
                if caminho != "$ORIGIN":
                    problemas.append(f"{programa.name} procura bibliotecas em {caminho}")
            versoes = [tuple(map(int, v.split("."))) for v in re.findall(r"GLIBC_([\d.]+)", cabecalho)]
            if versoes and max(versoes) > GLIBC:
                problemas.append(f"{programa.name} pede a glibc {'.'.join(map(str, max(versoes)))}, mais nova que a do Ubuntu 22.04")
    if problemas:
        erro(f"programas que não abririam em outro PC, em {pasta}:\n  - " + "\n  - ".join(problemas))


def juntar(sistema, pasta, esperadas):
    ia = pasta / "ia"
    if ia.exists():
        erro(f"{ia} já existe.")
    print("Conferindo as somas das IAs")
    with ThreadPoolExecutor(4) as grupo:
        for nome, soma in zip(esperadas, grupo.map(lambda n: soma_de(BASE / n), esperadas)):
            if soma != esperadas[nome]:
                erro(f"{BASE / nome} está diferente do original. Apague-o e rode scripts/instalar.sh ia e scripts/instalar-voz.sh.")
    for nome in esperadas:
        destino = ia / nome
        destino.parent.mkdir(parents=True, exist_ok=True)
        try:
            os.link(BASE / nome, destino)
        except OSError:  # outro disco
            shutil.copyfile(BASE / nome, destino)

    llama, voz = ia / "llama.cpp" / sistema, ia / "voz/servidor" / sistema
    servidor = BASE / "voz/servidor" / sistema
    if sistema == "linux":
        origem = BASE / "llama.cpp/linux"
        # As partes da GPU e de cada CPU são carregadas pelo nome, sem aparecer nas dependências.
        partes = [p.name for p in origem.glob("libggml-cpu-*.so")] + ["libggml-vulkan.so"]
        copiar_programas(origem, llama, ["llama-server", *partes], pasta)
        copiar_programas(servidor, voz, ["zonos3-server"], pasta)
    else:
        if soma_de(BASE / LLAMA_WINDOWS) != SOMA_LLAMA_WINDOWS:
            erro(f"{BASE / LLAMA_WINDOWS} está diferente do original. Apague-o e rode scripts/instalar.sh ia.")
        with tempfile.TemporaryDirectory() as temporaria:
            origem = Path(temporaria)
            with zipfile.ZipFile(BASE / LLAMA_WINDOWS) as z:
                z.extractall(origem)
            partes = [p.name for p in origem.glob("ggml-cpu-*.dll")] + ["ggml-vulkan.dll"]
            copiar_programas(origem, llama, ["llama-server.exe", *partes], pasta)
        copiar_programas(servidor, voz, ["zonos3-server.exe"], pasta)
    conferir_programas(llama, sistema)
    conferir_programas(voz, sistema)
    total = sum(p.stat().st_size for p in ia.rglob("*") if p.is_file())
    print(f"IAs juntas em {ia}: {total / 1e9:.1f} GB")


def main():
    if len(sys.argv) not in (2, 3) or sys.argv[1] not in ("linux", "windows"):
        sys.exit(__doc__)
    if sys.argv[1] == "linux" and not shutil.which("objdump"):
        erro("falta o programa objdump, do pacote binutils.")
    esperadas = somas()
    conferir_existencia(sys.argv[1], esperadas)
    if len(sys.argv) == 3:
        juntar(sys.argv[1], Path(sys.argv[2]), esperadas)


main()

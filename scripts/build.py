#!/usr/bin/env python3
"""Gera o jogo pronto para distribuir, do começo ao fim, no Linux ou no Windows. Não roda testes.

  python3 scripts/build.py                  tudo (no Windows: py scripts\\build.py)
  python3 scripts/build.py --conferir       só diz o que falta instalar
  python3 scripts/build.py --instalar       instala antes os programas que faltam
  python3 scripts/build.py --sem-ias        só o jogo, sem baixar nem incluir as IAs

O que faz: baixa as IAs, compila o servidor de voz, atualiza os textos do jogo, compila numa cópia do projeto
(pode rodar com o editor aberto) e empacota em dist/. Pode ser rodado de novo: pula o que está pronto.

O servidor de voz do Windows só dá para compilar num Windows. Por isso, no Linux, o pacote de Windows sai sem as IAs
até existir voz/servidor/windows/zonos3-server.exe na pasta das IAs; e, no Windows, só sai o de Windows.
"""
import argparse
import contextlib
import hashlib
import json
import os
import re
import shutil
import subprocess
import sys
import tarfile
import tempfile
import urllib.error
import urllib.request
import zipfile
from pathlib import Path

NO_WINDOWS = os.name == "nt"
RAIZ = Path(__file__).resolve().parent.parent
SCRIPTS = RAIZ / "scripts"
CASA = Path(os.environ["LOCALAPPDATA"]) if NO_WINDOWS else Path.home() / ".local/share"
BASE = Path(os.environ.get("TRIBUNAL_BASE") or CASA / "tribunal-zureta")
CACHE = CASA / "tribunal-zureta-cache" if NO_WINDOWS else Path(os.environ.get("XDG_CACHE_HOME") or Path.home() / ".cache") / "tribunal-zureta"
AMBIENTE = {**os.environ, "TRIBUNAL_BASE": str(BASE), "PYTHONUTF8": "1"}

ALVOS = {"linux": ("StandaloneLinux64", "TribunalZureta.x86_64"), "windows": ("StandaloneWindows64", "TribunalZureta.exe")}
METODO = "TribunalZureta.Compilacao.Compilador.Compilar"
MODELOS = {".gguf", ".onnx"}

# As mesmas versões de scripts/instalar.sh e scripts/instalar-voz.sh. As somas dos modelos ficam em scripts/ias.sha256.
HF = "https://huggingface.co"
VOZ = f"{HF}/Zyphra/ZONOS3-Mini/resolve/main/gguf"
SHERPA = "https://github.com/k2-fsa/sherpa-onnx/releases/download/asr-models"
LLAMA = "https://github.com/ggml-org/llama.cpp/releases/download/b13368"
ENDERECOS = {
    "modelos/S5-nano-Q8_0.gguf": f"{HF}/maritaca-ai/S5-nano-GGUF/resolve/main/S5-nano-Q8_0.gguf",
    "modelos/Qwen3.5-9B-Q4_K_M.gguf": f"{HF}/unsloth/Qwen3.5-9B-GGUF/resolve/main/Qwen3.5-9B-Q4_K_M.gguf",
    "voz/zonos3/backbone-ptq.gguf": f"{VOZ}/backbone-ptq.gguf",
    "voz/zonos3/zac-keep2.gguf": f"{VOZ}/zac-keep2.gguf",
    "voz/zonos3/steer.gguf": f"{VOZ}/steer.gguf",
    "voz/silero_vad.onnx": f"{SHERPA}/silero_vad.onnx",
    "voz/zonos3/vozes-teste/Leonor.embedding.npy": f"{VOZ}/voices/Portuguese/Leonor_pt_F_1.embedding.npy",
    "voz/zonos3/vozes-teste/Thiago.embedding.npy": f"{VOZ}/voices/Portuguese/Thiago_pt_M_1.embedding.npy",
    "voz/zonos3/vozes-teste/Savannah.embedding.npy": f"{VOZ}/voices/English/Savannah_en-American_F_1.embedding.npy",
    "voz/zonos3/vozes-teste/Ximena.embedding.npy": f"{VOZ}/voices/Spanish/Ximena_es_F_1.embedding.npy",
    "voz/zonos3/vozes-teste/Wyatt.embedding.npy": f"{VOZ}/voices/English/Wyatt_en-American_M_1.embedding.npy",
    "voz/zonos3/vozes-teste/Rodrigo.embedding.npy": f"{VOZ}/voices/Spanish/Rodrigo_es_M_1.embedding.npy",
}
NEMOTRON = "sherpa-onnx-nemotron-3.5-asr-streaming-0.6b-1120ms-int8-2026-06-11.tar.bz2"
SOMA_NEMOTRON = "adbdd5e9fef87300c37cebfcfc4f1ebe56845c860c8a760af0a1dd65ce9beed3"
LLAMA_LINUX = "llama-b13368-bin-ubuntu-vulkan-x64.tar.gz"
SOMA_LLAMA_LINUX = "cf3808175fe69d93f2b5283a9585638603cb61a7b4e6bb7e03fc2f8994ebddd5"
LLAMA_WINDOWS = "llama-b13368-bin-win-vulkan-x64.zip"
SOMA_LLAMA_WINDOWS = "77549767d85ad0fa04d8c5823394baad7b24ee032e2f444b065c65d51e125a07"
COMMIT_DA_VOZ = "9d9dfaae33f8b8303f22966e7b047fb976f261b2"


def titulo(texto):
    print(f"\n== {texto}", flush=True)


def erro(texto):
    sys.exit("ERRO: " + texto)


def rodar(*comando, **opcoes):
    comando = [str(c) for c in comando]
    opcoes.setdefault("env", AMBIENTE)
    if subprocess.run(comando, **opcoes).returncode != 0:
        erro("falhou: " + " ".join(comando))


def python(script, *argumentos):
    rodar(sys.executable, SCRIPTS / script, *argumentos)


def servidor_de_voz(sistema):
    return BASE / "voz/servidor" / sistema / ("zonos3-server.exe" if sistema == "windows" else "zonos3-server")


# ---- Programas necessários

def versao_da_unity():
    texto = (RAIZ / "jogo/ProjectSettings/ProjectVersion.txt").read_text(encoding="utf-8")
    return re.search(r"m_EditorVersionWithRevision: (\S+) \((\w+)\)", texto).groups()


def achar_unity():
    """O editor na versão do projeto, onde o Unity Hub instala. UNITY_EDITOR aponta outro lugar."""
    if os.environ.get("UNITY_EDITOR"):
        return Path(os.environ["UNITY_EDITOR"])
    programa = Path("Editor/Unity.exe" if NO_WINDOWS else "Editor/Unity")
    if NO_WINDOWS:
        pastas, ajustes = [Path(os.environ["ProgramFiles"]) / "Unity/Hub/Editor"], Path(os.environ["APPDATA"]) / "UnityHub"
    else:
        pastas, ajustes = [Path.home() / "Unity/Hub/Editor"], Path.home() / ".config/UnityHub"
    with contextlib.suppress(OSError, ValueError):
        escolhida = json.loads((ajustes / "secondaryInstallPath.json").read_text(encoding="utf-8"))
        if escolhida:
            pastas.insert(0, Path(escolhida))
    return next((p / versao_da_unity()[0] / programa for p in pastas if (p / versao_da_unity()[0] / programa).is_file()), None)


def pasta_do_visual_studio():
    vswhere = Path(os.environ.get("ProgramFiles(x86)", "")) / "Microsoft Visual Studio/Installer/vswhere.exe"
    if not vswhere.is_file():
        return None
    achada = subprocess.run([str(vswhere), "-latest", "-products", "*", "-requires", "Microsoft.VisualStudio.Component.VC.Tools.x86.x64",
                             "-property", "installationPath"], capture_output=True, text=True).stdout.strip()
    return Path(achada.splitlines()[0]) if achada else None


def programas_que_faltam(sistemas, com_ias):
    """Cada um com o comando que o instala, ou só com a explicação de como fazer."""
    faltam = []

    def winget(pacote, *opcoes):
        return ["winget", "install", "--exact", "--id", pacote, "--accept-package-agreements", "--accept-source-agreements", *opcoes]

    if NO_WINDOWS:
        # Recém-instalados, estes ainda não estão no PATH deste terminal.
        AMBIENTE["PATH"] = os.pathsep.join([AMBIENTE["PATH"], str(Path(os.environ["ProgramFiles"]) / "Git/cmd"), str(Path.home() / ".cargo/bin")])
    os.environ["PATH"] = AMBIENTE["PATH"]

    if not shutil.which("git"):
        faltam.append(("Git", winget("Git.Git") if NO_WINDOWS else ["sudo", "apt-get", "install", "-y", "git"]))
    versao, revisao = versao_da_unity()
    editor = achar_unity()
    if editor is None:
        if NO_WINDOWS:
            hub = Path(os.environ["ProgramFiles"]) / "Unity Hub/Unity Hub.exe"
            if not hub.is_file():
                faltam.append(("Unity Hub", winget("Unity.UnityHub")))
            faltam.append((f"Unity {versao}", [str(hub), "--", "--headless", "install", "--version", versao, "--changeset", revisao]))
        else:
            faltam.append((f"Unity {versao}, pelo Unity Hub (bash scripts/instalar.sh sistema instala o Hub)", None))
    elif not NO_WINDOWS and "windows" in sistemas and not (editor.parent / "Data/PlaybackEngines/WindowsStandaloneSupport").is_dir():
        faltam.append(("Unity: módulo de Windows", ["unity", "install-modules", "--editor-version", versao, "-m", "windows-mono"]))

    if NO_WINDOWS:
        if not nsis_no_windows():
            faltam.append(("NSIS", winget("NSIS.NSIS")))
        if com_ias and not servidor_de_voz("windows").is_file():
            if pasta_do_visual_studio() is None:
                faltam.append(("Visual Studio Build Tools, com C++", winget("Microsoft.VisualStudio.2022.BuildTools", "--override",
                               "--wait --passive --add Microsoft.VisualStudio.Workload.VCTools --includeRecommended")))
            if not shutil.which("cargo"):
                faltam.append(("Rust", winget("Rustlang.Rustup")))
    elif com_ias:
        if "linux" in sistemas and not shutil.which("objdump"):
            faltam.append(("objdump", ["sudo", "apt-get", "install", "-y", "binutils"]))
        if "linux" in sistemas and not servidor_de_voz("linux").is_file():
            for programa in ("docker", "rsync", "g++", "curl"):
                if not shutil.which(programa):
                    pacote = "docker.io" if programa == "docker" else programa
                    faltam.append((programa, ["sudo", "apt-get", "install", "-y", pacote]))
    return faltam


def nsis_no_windows():
    lugares = [Path(os.environ.get(v, "")) / "NSIS/makensis.exe" for v in ("ProgramFiles(x86)", "ProgramFiles")]
    return shutil.which("makensis") or next((str(p) for p in lugares if p.is_file()), None)


def conferir_programas(sistemas, com_ias, instalar):
    faltam = programas_que_faltam(sistemas, com_ias)
    if instalar:
        for nome, comando in faltam:
            if comando:
                titulo(f"Instalando {nome}")
                rodar(*comando)
        faltam = programas_que_faltam(sistemas, com_ias)
    if faltam:
        linhas = [f"  - {nome}" + (f"\n      {subprocess.list2cmdline(comando)}" if comando else "") for nome, comando in faltam]
        erro("falta instalar:\n" + "\n".join(linhas) + "\nRode os comandos acima ou este script com --instalar. A Unity também precisa de uma"
             " licença ativa: abra o Unity Hub e entre na sua conta.")


# ---- IAs

def soma_de(arquivo):
    with open(arquivo, "rb") as f:
        return hashlib.file_digest(f, "sha256").hexdigest()


def baixar(url, destino, soma):
    """Retoma de onde parou e só põe no lugar o arquivo conferido."""
    if destino.is_file():
        return
    destino.parent.mkdir(parents=True, exist_ok=True)
    parcial = destino.with_name(destino.name + ".parcial")
    feito = parcial.stat().st_size if parcial.exists() else 0
    pedido = urllib.request.Request(url, headers={"User-Agent": "Mozilla/5.0", **({"Range": f"bytes={feito}-"} if feito else {})})
    print(f"Baixando {destino.name}", flush=True)
    try:
        with urllib.request.urlopen(pedido, timeout=60) as resposta:
            if resposta.status != 206:
                feito = 0  # o servidor mandou desde o começo
            falta = int(resposta.headers.get("Content-Length") or 0)
            livre = shutil.disk_usage(destino.parent).free
            if falta + 2**30 > livre:
                erro(f"faltam {(falta + 2**30 - livre) / 1e9:.1f} GB livres em {destino.parent}")
            total, avisado = feito + falta, -1
            with open(parcial, "ab" if feito else "wb") as f:
                while pedaco := resposta.read(1 << 20):
                    f.write(pedaco)
                    feito += len(pedaco)
                    parte = feito * 10 // total if total else 0
                    if falta > 100e6 and parte > avisado:
                        avisado = parte
                        print(f"  {parte * 10}% de {total / 1e9:.1f} GB", flush=True)
            if total and feito < total:
                erro(f"a conexão caiu ao baixar {destino.name}. Rode de novo para retomar.")
    except urllib.error.HTTPError as e:
        # 416: o parcial já tem o tamanho todo.
        if e.code != 416:
            erro(f"não deu para baixar {url}: {e}. Rode de novo para retomar.")
    except OSError as e:
        erro(f"não deu para baixar {url}: {e}. Rode de novo para retomar.")
    if soma_de(parcial) != soma:
        parcial.unlink()
        erro(f"{destino.name} veio corrompido e foi apagado. Rode de novo.")
    parcial.replace(destino)


def extrair(pacote, pasta):
    """Sem a primeira pasta do pacote. O arquivo .completo é o mesmo de scripts/instalar.sh."""
    if (pasta / ".completo").exists():
        return
    print(f"Extraindo {pacote.name}", flush=True)
    pasta.parent.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(dir=pasta.parent, prefix=".extraindo.") as temporaria:
        with tarfile.open(pacote) as t:
            t.extractall(temporaria, filter="data")
        (dentro,) = Path(temporaria).iterdir()
        (dentro / ".completo").touch()
        if pasta.exists():
            shutil.rmtree(pasta)
        dentro.rename(pasta)


def baixar_ias(sistemas):
    titulo(f"IAs, em {BASE}")
    somas = {nome: soma for soma, nome in (linha.split(maxsplit=1) for linha in (SCRIPTS / "ias.sha256").read_text().splitlines())}
    sem_endereco = [n for n in somas if n not in ENDERECOS and not n.startswith("voz/nemotron/")]
    if sem_endereco:
        erro("falta o endereço em scripts/build.py: " + ", ".join(sem_endereco))
    for nome, url in ENDERECOS.items():
        baixar(url, BASE / nome, somas[nome])
    if not all((BASE / n).is_file() for n in somas):
        baixar(f"{SHERPA}/{NEMOTRON}", BASE / "voz" / NEMOTRON, SOMA_NEMOTRON)
        extrair(BASE / "voz" / NEMOTRON, BASE / "voz/nemotron")
    if "linux" in sistemas:
        baixar(f"{LLAMA}/{LLAMA_LINUX}", BASE / "llama.cpp" / LLAMA_LINUX, SOMA_LLAMA_LINUX)
        extrair(BASE / "llama.cpp" / LLAMA_LINUX, BASE / "llama.cpp/linux")
    if "windows" in sistemas:
        baixar(f"{LLAMA}/{LLAMA_WINDOWS}", BASE / "llama.cpp" / LLAMA_WINDOWS, SOMA_LLAMA_WINDOWS)
    print("Prontas.")


def compilar_voz():
    """O servidor de voz para distribuir, do sistema deste PC."""
    if servidor_de_voz("windows" if NO_WINDOWS else "linux").is_file():
        return
    titulo("Servidor de voz (alguns minutos, só na primeira vez)")
    if NO_WINDOWS:
        compilar_voz_no_windows()
        return
    if not (BASE / "fontes/zonos3-mini/servers/ggml/ggml/CMakeLists.txt").is_file() or not (BASE / "ferramentas/cargo/bin/cargo").is_file():
        rodar("bash", SCRIPTS / "instalar-voz.sh")
    rodar("bash", SCRIPTS / "compilar-voz.sh")


def compilar_voz_no_windows():
    """O roteiro de docs/tecnico/voz-windows.md."""
    vs = pasta_do_visual_studio()
    # O terminal "x64 Native Tools" é só este .bat: aqui se copia o ambiente que ele prepara.
    saida = subprocess.run(f'call "{vs / "VC/Auxiliary/Build/vcvars64.bat"}" >nul && set', shell=True, env=AMBIENTE, capture_output=True, text=True, errors="replace").stdout
    ambiente = dict(linha.split("=", 1) for linha in saida.splitlines() if "=" in linha[1:])
    if "VCToolsRedistDir" not in ambiente:
        erro("o ambiente do Visual Studio não abriu. Confira se a carga de C++ está instalada.")
    caminho = next(v for k, v in ambiente.items() if k.upper() == "PATH")
    cmake, cargo = shutil.which("cmake", path=caminho), shutil.which("cargo", path=caminho)
    if not cmake or not cargo:
        erro("falta o " + ("CMake, que vem com o Visual Studio Build Tools." if not cmake else "Rust."))

    fonte = BASE / "fontes/zonos3-mini"
    # Com fim de linha do Windows, os remendos do projeto não se aplicam; e os caminhos dele são longos.
    git = ["git", "-c", "core.autocrlf=false", "-c", "core.longpaths=true"]
    if not (fonte / ".git").is_dir():
        rodar(*git, "clone", "-c", "core.autocrlf=false", "-c", "core.longpaths=true", "https://github.com/Zyphra/ZONOS3-Mini", fonte)
    rodar(*git, "-C", fonte, "checkout", "-q", COMMIT_DA_VOZ)
    rodar(*git, "-C", fonte, "submodule", "update", "--init", "servers/ggml/ggml", "third_party/zyphra-textnorm")
    ggml = fonte / "servers/ggml"
    build = ggml / "build"
    # GGML_NATIVE=OFF: para qualquer processador com AVX2, e não só o deste PC.
    rodar(cmake, "-S", ggml, "-B", build, "-G", "Ninja", "-DCMAKE_BUILD_TYPE=Release", "-DBUILD_SHARED_LIBS=OFF", "-DGGML_NATIVE=OFF",
          "-DBUILD_TESTING=OFF", env=ambiente)
    rodar(cmake, "--build", build, "--target", "zonos3-server", env=ambiente)

    destino = servidor_de_voz("windows")
    destino.parent.mkdir(parents=True, exist_ok=True)
    # Bibliotecas do Visual C++: juntar-ias.py leva só as que o servidor usa.
    for pasta in (Path(ambiente["VCToolsRedistDir"]) / "x64").glob("Microsoft.VC*"):
        if pasta.name.endswith((".CRT", ".OpenMP", ".OPENMP")):
            for dll in pasta.glob("*.dll"):
                shutil.copyfile(dll, destino.parent / dll.name)
    shutil.copyfile(build / "zonos3-server.exe", destino)  # por último: é o sinal de que terminou


# ---- Jogo

def espelhar(origem, destino):
    """Deixa a cópia igual ao projeto, sem mexer no que a Unity guarda nela, para a próxima vez ser rápida."""
    fora = {"Library", "Temp", "Logs", "UserSettings", "obj", ".utmp"}

    def visitar(de, para, topo):
        para.mkdir(parents=True, exist_ok=True)
        nomes = set()
        for item in os.scandir(de):
            if topo and (item.name in fora or item.name.endswith((".csproj", ".slnx"))):
                continue
            nomes.add(item.name)
            alvo = para / item.name
            if item.is_dir():
                if alvo.is_file():
                    alvo.unlink()
                visitar(Path(item.path), alvo, False)
                continue
            if alvo.is_dir():
                shutil.rmtree(alvo)
            novo = item.stat()
            if alvo.exists():
                velho = alvo.stat()
                if velho.st_size == novo.st_size and int(velho.st_mtime) == int(novo.st_mtime):
                    continue
            shutil.copy2(item.path, alvo)
        for item in list(os.scandir(para)):
            if item.name in nomes or topo and item.name in fora:
                continue
            shutil.rmtree(item.path) if item.is_dir(follow_symlinks=False) else os.unlink(item.path)

    visitar(origem, destino, True)


@contextlib.contextmanager
def uma_por_vez(pasta):
    pasta.mkdir(parents=True, exist_ok=True)
    with open(pasta / ".trava", "a+") as f:
        try:
            if NO_WINDOWS:
                import msvcrt
                f.seek(0)
                msvcrt.locking(f.fileno(), msvcrt.LK_NBLCK, 1)
            else:
                import fcntl
                fcntl.flock(f, fcntl.LOCK_EX | fcntl.LOCK_NB)
        except OSError:
            erro("já há uma compilação em andamento.")
        yield


def compilar_jogo(sistema, versao, desenvolvimento):
    alvo, executavel = ALVOS[sistema]
    oficina = CACHE / "compilacao"
    pasta, registro = oficina / "saida" / sistema, oficina / f"{sistema}.log"
    shutil.rmtree(pasta, ignore_errors=True)
    pasta.mkdir(parents=True)
    titulo(f"Jogo para {sistema}, versão {versao} (registro: {registro})")
    comando = [str(achar_unity()), "-batchmode", "-nographics", "-quit", "-projectPath", str(oficina / "jogo"), "-buildTarget", alvo,
               "-executeMethod", METODO, "-buildOutput", str(pasta / executavel), "-versaoDoJogo", versao, "-logFile", str(registro)]
    if desenvolvimento:
        comando.append("-desenvolvimento")
    codigo = subprocess.run(comando, env=AMBIENTE).returncode
    if codigo != 0 or not (pasta / executavel).is_file():
        texto = registro.read_text(encoding="utf-8", errors="replace") if registro.exists() else ""
        achados = dict.fromkeys(re.findall(r"^.*(?:error CS|BuildFailedException|No valid Unity Editor license|not supported|not installed).*$", texto, re.M))
        erro(f"a Unity não gerou o jogo para {sistema} (código {codigo}). Registro: {registro}\n" + "\n".join(list(achados)[:20]))
    return pasta


# ---- Pacote

def empacotar(sistema, origem, versao, saida, com_ias):
    executavel = ALVOS[sistema][1]
    if not (origem / executavel).is_file():
        erro(f"falta {origem / executavel}")
    titulo(f"Pacote de {sistema}, {'com' if com_ias else 'sem'} as IAs")
    saida.mkdir(parents=True, exist_ok=True)
    # No instalador, os modelos entram como hardlinks; o espaço é para quando a saída fica em outro disco.
    if com_ias and shutil.disk_usage(saida).free < 15 * 2**30:
        erro(f"são necessários 15 GB livres em {saida}")
    nome = f"TribunalZureta-{versao}-{sistema}" + ("" if com_ias else "-sem-ias")
    # Junto da saída, e não na pasta temporária do sistema, que pode ficar na memória.
    with tempfile.TemporaryDirectory(dir=saida, prefix=".montagem.") as temporaria:
        pasta = Path(temporaria) / nome
        # As pastas DoNotShip/DontShip são da Unity, só para depuração.
        shutil.copytree(origem, pasta, ignore=shutil.ignore_patterns("*_DoNotShip", "*DontShipItWithYourGame", "*.provenance.json"))
        shutil.copyfile(RAIZ / "LICENSE", pasta / "LICENSE.txt")
        shutil.copytree(RAIZ / "licencas", pasta / "licencas")
        if sistema == "linux":
            # No Windows, o ícone já vem no .exe.
            shutil.copyfile(RAIZ / "arte/icone/icone.png", pasta / "icone.png")
            shutil.copyfile(SCRIPTS / "atalho.sh", pasta / "atalho.sh")
            for programa in (executavel, "atalho.sh"):
                (pasta / programa).chmod(0o755)
        if com_ias:
            python("juntar-ias.py", sistema, pasta)
        if sistema == "windows":
            python("instalador-windows.py", pasta, versao, saida)
            if com_ias:
                return  # o instalador sai no lugar do .zip
        # Os modelos já são comprimidos: apertar mais levaria minutos para ganhar uns 5%.
        formato = "zip" if sistema == "windows" else "tar" if com_ias else "tar.gz"
        arquivo = saida / f"{nome}.{formato}"
        print(f"Gerando {arquivo}", flush=True)
        parcial = Path(temporaria) / "pacote"
        if formato == "zip":
            with zipfile.ZipFile(parcial, "w", zipfile.ZIP_DEFLATED) as z:
                for p in sorted(pasta.rglob("*")):
                    z.write(p, p.relative_to(temporaria), zipfile.ZIP_STORED if p.suffix in MODELOS else None)
        else:
            with tarfile.open(parcial, "w:gz" if formato == "tar.gz" else "w") as t:
                t.add(pasta, nome, filter=para_todos)
        parcial.replace(arquivo)
    print(f"Pacote: {arquivo} ({arquivo.stat().st_size / 1e6:.0f} MB)")


def para_todos(item):
    """Sem o dono deste PC, e com leitura para qualquer usuário."""
    item.uid = item.gid = 0
    item.uname = item.gname = ""
    item.mode = 0o755 if item.isdir() or item.mode & 0o100 else 0o644
    return item


def versao_do_git():
    descricao = subprocess.run(["git", "-C", str(RAIZ), "describe", "--tags", "--always", "--dirty"], capture_output=True, text=True, env=AMBIENTE)
    if descricao.returncode != 0:
        erro("sem o git não dá para saber a versão: use --versao 0.1.0")
    return descricao.stdout.strip()


def main():
    opcoes = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    opcoes.add_argument("sistemas", nargs="*", metavar="linux|windows", help="só um deles; sem isso, os que este PC consegue gerar")
    opcoes.add_argument("--sem-ias", action="store_true", help="só o jogo")
    opcoes.add_argument("--versao", help="por exemplo 0.2.0; sem isso, vem do git")
    opcoes.add_argument("--desenvolvimento", action="store_true", help="com o Profiler e as mensagens de erro da Unity")
    opcoes.add_argument("--conferir", action="store_true", help="só diz o que falta instalar")
    opcoes.add_argument("--instalar", action="store_true", help="instala os programas que faltam (pode pedir a senha de administrador)")
    opcoes.add_argument("--compilado", type=Path, metavar="PASTA", help="empacota um jogo já compilado; usado pelo GitHub Actions")
    opcoes = opcoes.parse_args()

    sistemas = opcoes.sistemas or (["windows"] if NO_WINDOWS else ["linux", "windows"])
    if set(sistemas) - set(ALVOS):
        erro("sistemas: linux ou windows")
    if NO_WINDOWS and "linux" in sistemas:
        erro("o jogo de Linux só pode ser gerado no Linux.")
    versao = (opcoes.versao or versao_do_git()).removeprefix("v")
    if not re.fullmatch(r"[0-9A-Za-z._-]+", versao):
        erro(f"versão inválida: {versao}")

    if opcoes.compilado:
        for sistema in sistemas:
            preparar_nsis(sistema)
            empacotar(sistema, opcoes.compilado, versao, RAIZ / "dist", not opcoes.sem_ias)
        return

    conferir_programas(sistemas, not opcoes.sem_ias, opcoes.instalar)
    if opcoes.conferir:
        print("Todos os programas necessários estão instalados.")
        return

    completos = [] if opcoes.sem_ias else list(sistemas)
    if not NO_WINDOWS and "windows" in completos and not servidor_de_voz("windows").is_file():
        if opcoes.sistemas == ["windows"]:
            erro(f"falta {servidor_de_voz('windows')}, que só dá para compilar num Windows, com este mesmo script. Para gerar sem as IAs, use --sem-ias.")
        completos.remove("windows")
    if completos:
        baixar_ias(completos)
        if "windows" in completos if NO_WINDOWS else "linux" in completos:
            compilar_voz()
        for sistema in completos:
            python("juntar-ias.py", sistema)
    for sistema in sistemas:
        preparar_nsis(sistema)

    titulo("Textos do jogo")
    python("gerar-casos.py")
    python("gerar-juizes.py")
    with uma_por_vez(CACHE / "compilacao"):
        titulo("Copiando o projeto")
        espelhar(RAIZ / "jogo", CACHE / "compilacao/jogo")
        for sistema in sistemas:
            pasta = compilar_jogo(sistema, versao, opcoes.desenvolvimento)
            empacotar(sistema, pasta, versao, RAIZ / "dist", sistema in completos)

    titulo(f"Pronto, em {RAIZ / 'dist'}")
    if not opcoes.sem_ias and len(completos) < len(sistemas):
        print("ATENÇÃO: o de Windows saiu SEM as IAs, porque o servidor de voz só compila no Windows. Rode este script lá.")


def preparar_nsis(sistema):
    if sistema == "windows" and not NO_WINDOWS and not (BASE / "ferramentas/nsis/.completo").is_file() and not shutil.which("makensis"):
        rodar("bash", SCRIPTS / "instalar.sh", "nsis")


if __name__ == "__main__":
    if NO_WINDOWS:
        sys.stdout.reconfigure(encoding="utf-8")
        sys.stderr.reconfigure(encoding="utf-8")
    main()

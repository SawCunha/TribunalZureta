# Compilar o servidor de voz no Windows

O pacote de Windows precisa do `zonos3-server.exe`, que só dá para compilar num Windows de 64 bits. Roteiro tirado do `.github/workflows/ggml.yml` e do `CMakeLists.txt` do ZONOS3-Mini. **Ainda não foi testado:** o projeto original compila no Windows com Vulkan, e aqui é só CPU.

`py scripts\build.py --instalar` faz tudo isto sozinho. O passo a passo abaixo serve para quando algo falhar, ou para compilar só a voz e levar para o Ubuntu.

## Instalar, uma vez
1. [Git](https://git-scm.com/download/win).
2. [Build Tools do Visual Studio 2022](https://visualstudio.microsoft.com/downloads/), com a carga "Desenvolvimento para desktop com C++". Já traz CMake e Ninja.
3. [Rust](https://rustup.rs), na opção padrão (`x86_64-pc-windows-msvc`).

São uns 10 GB livres (estimativa).

## Compilar
Abra o **x64 Native Tools Command Prompt for VS 2022** e rode, numa pasta de caminho curto:

```bat
cd /d C:\
git clone -c core.autocrlf=false https://github.com/Zyphra/ZONOS3-Mini zonos3
cd zonos3
git checkout 9d9dfaae33f8b8303f22966e7b047fb976f261b2
git -c core.autocrlf=false submodule update --init servers/ggml/ggml third_party/zyphra-textnorm
cd servers\ggml
cmake -B build -G Ninja -DCMAKE_BUILD_TYPE=Release -DBUILD_SHARED_LIBS=OFF -DGGML_NATIVE=OFF -DBUILD_TESTING=OFF
cmake --build build --target zonos3-server
build\zonos3-server.exe
dumpbin /dependents build\zonos3-server.exe
```

- O commit é o mesmo de `scripts/instalar-voz.sh`. Mudou lá? Mude aqui.
- `core.autocrlf=false`: com fim de linha do Windows, os remendos em `patches/` não se aplicam.
- `GGML_NATIVE=OFF`: serve para qualquer CPU com AVX2, e não só para a deste PC.
- O penúltimo comando deve mostrar `usage:`.

## Levar para o Ubuntu
Copie para `~/.local/share/tribunal-zureta/voz/servidor/windows/`:
- `build\zonos3-server.exe`
- `vcomp140.dll`, se aparecer no `dumpbin`. Fica em `%VCToolsRedistDir%x64\`, na pasta que termina em `.OPENMP`.

As outras bibliotecas do Visual C++ (`msvcp140.dll`, `vcruntime140.dll`) vêm com o jogo, pela Unity. Depois:

```bash
python3 scripts/juntar-ias.py windows            # confere se não falta nada
python3 scripts/build.py windows                 # avisa se o .exe depender de algo que não vai junto
```

## Testar no Windows
1. Instale o jogo, comece um caso e veja se o narrador fala.
2. Sem voz? O motivo está em `%USERPROFILE%\AppData\LocalLow\Tribunal Zureta\Tribunal Zureta\Player.log`, na linha "Sem voz da IA".

#!/usr/bin/env bash
# Compila o servidor de voz que vai no pacote de Linux, dentro de um contêiner com Ubuntu 22.04.
# O que scripts/instalar-voz.sh compila só abre neste PC: usa a glibc daqui, as instruções
# desta CPU e bibliotecas pelo caminho da pasta pessoal.
#
#   bash scripts/compilar-voz.sh
#
# Precisa do Docker e de já ter rodado scripts/instalar-voz.sh. Leva alguns minutos.
set -euo pipefail

BASE="${TRIBUNAL_BASE:-$HOME/.local/share/tribunal-zureta}"
SAIDA="${SAIDA:-$BASE/voz/servidor/linux}"
TRABALHO="${XDG_CACHE_HOME:-$HOME/.cache}/tribunal-zureta/voz-linux"
IMAGEM=ubuntu@sha256:f8094bc50f643efc04935a4bc01e4050c7e117cfaefc6653c8215aa876f7762f
FONTE="$BASE/fontes/zonos3-mini"

erro() { printf 'ERRO: %s\n' "$*" >&2; exit 1; }
for programa in docker rsync objdump ldd; do
  command -v "$programa" > /dev/null || erro "falta o programa $programa."
done
[ -f "$FONTE/servers/ggml/ggml/CMakeLists.txt" ] && [ -x "$BASE/ferramentas/cargo/bin/cargo" ] \
  || erro "falta o código da voz. Rode antes: bash scripts/instalar-voz.sh"

echo "== Copiando o código"
mkdir -p "$TRABALHO/cargo" "$SAIDA"
# Sem o .git: o CMake só usa o git para aplicar remendos em arquivos.
rsync -a --delete --delete-excluded --exclude=.git --exclude=/servers/ggml/build "$FONTE/" "$TRABALHO/fonte/"
rsync -a "$BASE/ferramentas/cargo/" "$TRABALHO/cargo/"

echo "== Compilando no Ubuntu 22.04"
# GGML_NATIVE=OFF: código para qualquer CPU com AVX2, o mínimo em docs/tecnico/requisitos.md.
docker run --rm -v "$TRABALHO:/trabalho" -v "$BASE/ferramentas/rustup:/rustup:ro" \
  -e DEBIAN_FRONTEND=noninteractive -e CARGO_HOME=/trabalho/cargo -e RUSTUP_HOME=/rustup \
  -e DONO="$(id -u):$(id -g)" "$IMAGEM" bash -euc '
    trap "chown -R $DONO /trabalho" EXIT
    apt-get update -qq
    apt-get install -y -qq --no-install-recommends ca-certificates cmake g++ git make > /dev/null
    export PATH="/trabalho/cargo/bin:$PATH"
    cd /trabalho/fonte/servers/ggml
    cmake -B /trabalho/build -DCMAKE_BUILD_TYPE=Release -DBUILD_SHARED_LIBS=OFF -DGGML_NATIVE=OFF -DBUILD_TESTING=OFF
    cmake --build /trabalho/build -j"$(nproc)" --target zonos3-server
    strip -o /trabalho/zonos3-server /trabalho/build/zonos3-server'

echo "== Conferindo"
novo="$TRABALHO/zonos3-server"
# O Ubuntu 22.04 traz a glibc 2.35.
maior="$(objdump -T "$novo" | grep -oE 'GLIBC_[0-9.]+' | sort -Vu | tail -1)"
[ "$(printf '%s\nGLIBC_2.35\n' "$maior" | sort -V | tail -1)" = GLIBC_2.35 ] || erro "pede $maior, mais nova que a do Ubuntu 22.04."
if objdump -p "$novo" | grep -E 'RUNPATH|RPATH'; then erro "o programa aponta para uma pasta deste PC."; fi
install -m 755 "$novo" "$SAIDA/zonos3-server"
ldd "$SAIDA/zonos3-server"
echo "Pronto: $SAIDA/zonos3-server ($maior)"

#!/usr/bin/env bash
# Gera o jogo para Linux e Windows, em dist/. Pode rodar com o editor aberto:
# compila numa cópia do projeto, que fica guardada para a próxima vez ser rápida.
#
#   bash scripts/compilar.sh                       Linux e Windows
#   bash scripts/compilar.sh linux                 só um deles (linux ou windows)
#   bash scripts/compilar.sh --desenvolvimento     com o Profiler e as mensagens de erro da Unity
#   VERSAO=0.2.0 bash scripts/compilar.sh          escolhe a versão; sem isso, vem do git
set -euo pipefail

RAIZ="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
CACHE="${XDG_CACHE_HOME:-$HOME/.cache}/tribunal-zureta/compilacao"
METODO=TribunalZureta.Compilacao.Compilador.Compilar

erro() { printf 'ERRO: %s\n' "$*" >&2; exit 1; }

sistemas=()
extras=""
for argumento in "$@"; do
  case "$argumento" in
    linux | windows) sistemas+=("$argumento") ;;
    tudo) sistemas=(linux windows) ;;
    --desenvolvimento) extras="-desenvolvimento" ;;
    -h | --help) sed -n '2,8p' "$0" | cut -c3-; exit 0 ;;
    *) erro "opção desconhecida: $argumento (veja --help)" ;;
  esac
done
if [ ${#sistemas[@]} -eq 0 ]; then sistemas=(linux windows); fi

for programa in unity rsync git python3; do
  command -v "$programa" > /dev/null || erro "falta o programa $programa."
done

versao="${VERSAO:-$(git -C "$RAIZ" describe --tags --always --dirty)}"
versao="${versao#v}"
[[ "$versao" =~ ^[0-9A-Za-z._-]+$ ]] || erro "versão inválida: $versao"

mkdir -p "$CACHE"
exec 9> "$CACHE/.trava"
flock -n 9 || erro "já há uma compilação em andamento."

echo "== Copiando o projeto"
rsync -a --delete --exclude=/Library --exclude=/Temp --exclude=/Logs --exclude=/UserSettings \
  --exclude=/obj --exclude=/.utmp --exclude='/*.csproj' --exclude='/*.slnx' "$RAIZ/jogo/" "$CACHE/jogo/"

for sistema in "${sistemas[@]}"; do
  case "$sistema" in
    linux) alvo=StandaloneLinux64 arquivo=TribunalZureta.x86_64 ;;
    windows) alvo=StandaloneWindows64 arquivo=TribunalZureta.exe ;;
  esac
  pasta="$CACHE/saida/$sistema"
  registro="$CACHE/$sistema.log"
  rm -rf "$pasta"
  mkdir -p "$pasta"

  echo "== Compilando $sistema, versão $versao (registro: $registro)"
  if ! unity build "$CACHE/jogo" --target "$alvo" --execute-method "$METODO" --output "$pasta/$arquivo" \
    --args "-versaoDoJogo $versao $extras" --log-file "$registro" --no-tail \
    --allow-dirty-build --no-provenance --non-interactive; then
    grep -E 'error CS|BuildFailedException|^Error|not supported|not installed' "$registro" | sort -u | head -20 >&2 || true
    erro "a compilação de $sistema falhou. Registro: $registro. No Windows, confira se o módulo está instalado: unity install-modules -m windows-mono"
  fi
  bash "$RAIZ/scripts/empacotar.sh" "$sistema" "$pasta" "$versao" "$RAIZ/dist"
done

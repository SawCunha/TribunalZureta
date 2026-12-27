#!/usr/bin/env bash
# Junta o jogo compilado e as licenças num arquivo pronto para distribuir.
# Usado por scripts/compilar.sh e pelo GitHub Actions.
#
#   bash scripts/empacotar.sh <linux|windows> <pasta compilada> <versão> <pasta de saída>
set -euo pipefail

RAIZ="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
if [ $# -ne 4 ]; then sed -n '5p' "$0" >&2; exit 2; fi
sistema=$1 origem=$2 versao=$3 saida=$4

case "$sistema" in
  linux) executavel=TribunalZureta.x86_64 ;;
  windows) executavel=TribunalZureta.exe ;;
  *) echo "ERRO: sistema desconhecido: $sistema" >&2; exit 2 ;;
esac
[ -f "$origem/$executavel" ] || { echo "ERRO: falta $origem/$executavel" >&2; exit 1; }

nome="TribunalZureta-$versao-$sistema"
temporaria="$(mktemp -d)"
trap 'rm -rf "$temporaria"' EXIT
mkdir -p "$saida" "$temporaria/$nome"

# As pastas DoNotShip/DontShip são da Unity, só para depuração.
tar -C "$origem" --exclude='*_DoNotShip' --exclude='*DontShipItWithYourGame' --exclude='*.provenance.json' -cf - . \
  | tar -C "$temporaria/$nome" -xf -
cp "$RAIZ/LICENSE" "$temporaria/$nome/LICENSE.txt"
cp -r "$RAIZ/licencas" "$temporaria/$nome/licencas"

if [ "$sistema" = linux ]; then
  chmod +x "$temporaria/$nome/$executavel"
  arquivo="$nome.tar.gz"
  tar -C "$temporaria" --owner=0 --group=0 -czf "$saida/$arquivo" "$nome"
else
  arquivo="$nome.zip"
  rm -f "$saida/$arquivo"
  python3 - "$temporaria" "$nome" "$saida/$arquivo" <<'PY'
import shutil, sys
base, nome, destino = sys.argv[1:]
shutil.make_archive(destino[:-4], "zip", base, nome)
PY
fi
echo "Pacote: $saida/$arquivo ($(du -h "$saida/$arquivo" | cut -f1))"

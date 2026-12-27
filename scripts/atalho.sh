#!/usr/bin/env bash
# Põe o Tribunal Zureta no menu de programas, só para o seu usuário e sem sudo.
#
#   bash atalho.sh            cria o atalho (rode de novo se mudar a pasta do jogo de lugar)
#   bash atalho.sh remover    tira o atalho; o jogo continua na pasta
set -euo pipefail

PASTA="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
JOGO="$PASTA/TribunalZureta.x86_64"
MENU="${XDG_DATA_HOME:-$HOME/.local/share}/applications"
ATALHO="$MENU/tribunal-zureta.desktop"

atualizar() { if command -v update-desktop-database > /dev/null; then update-desktop-database "$MENU" 2> /dev/null || true; fi; }

case "${1:-criar}" in
  criar) ;;
  remover)
    rm -f "$ATALHO"
    if [ -d "$MENU" ]; then atualizar; fi
    echo "Atalho removido."
    exit 0 ;;
  *) echo "Use: bash atalho.sh [remover]" >&2; exit 2 ;;
esac

[ -f "$JOGO" ] || { echo "ERRO: não achei $JOGO. Deixe este script na pasta do jogo." >&2; exit 1; }
# O GNOME não abre atalhos com % no caminho, mesmo escritos como manda o formato.
case "$PASTA" in *%* | *$'\n'*) echo "ERRO: mude o jogo para uma pasta sem % no nome." >&2; exit 1 ;; esac
chmod +x "$JOGO"

# Regras do formato .desktop: a barra invertida vale em dobro e, no Exec, aspas, crase e $ têm escape próprio.
texto() { printf '%s' "$1" | sed 's/\\/\\\\/g'; }
comando() { texto "$(printf '%s' "$1" | sed 's/[\\"`$]/\\&/g')"; }

mkdir -p "$MENU"
cat > "$ATALHO" <<FIM
[Desktop Entry]
Type=Application
Version=1.0
Name=Tribunal Zureta
Comment=Defenda-se de crimes absurdos num tribunal maluco
Comment[en]=Defend yourself against absurd crimes in a wacky court
Comment[es]=Defiéndete de delitos absurdos en un tribunal disparatado
Exec="$(comando "$JOGO")"
Path=$(texto "$PASTA")
Icon=$(texto "$PASTA/icone.png")
Terminal=false
Categories=Game;
FIM
atualizar
echo "Pronto: Tribunal Zureta está no menu de programas."

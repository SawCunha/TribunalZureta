#!/usr/bin/env bash
# Instala o que o Tribunal Zureta precisa no Ubuntu (x86_64).
#
#   bash scripts/instalar.sh            tudo
#   bash scripts/instalar.sh sistema    só os pacotes de sistema (pede a senha do sudo)
#   bash scripts/instalar.sh ia         só llama.cpp e os modelos de IA (não usa sudo)
#   bash scripts/instalar.sh nsis       só o NSIS, que gera o instalador de Windows (não usa sudo)
#
# Pode ser rodado de novo: pula o que está pronto e retoma downloads interrompidos.
set -euo pipefail

BASE="${TRIBUNAL_BASE:-$HOME/.local/share/tribunal-zureta}"
LLAMA=b13368
SHERPA=https://github.com/k2-fsa/sherpa-onnx/releases/download
HF=https://huggingface.co

titulo() { printf '\n== %s\n' "$*"; }
erro() { printf 'ERRO: %s\n' "$*" >&2; exit 1; }
confere() { [ -f "$2" ] && echo "$1  $2" | sha256sum --check --status; }

# baixar <sha256> <destino> <url>
baixar() {
  local sha=$1 destino=$2 url=$3
  mkdir -p "$(dirname "$destino")"
  if confere "$sha" "$destino"; then
    echo "já baixado: $(basename "$destino")"
    return
  fi
  echo "baixando: $(basename "$destino")"
  if ! curl -fL --retry 5 --progress-bar -C - -o "$destino" "$url"; then
    erro "falha ao baixar $url. Rode de novo para retomar; se persistir, apague $destino."
  fi
  if ! confere "$sha" "$destino"; then
    rm -f "$destino"
    erro "$(basename "$destino") veio corrompido e foi apagado. Rode de novo."
  fi
}

# extrair <pacote> <pasta>
extrair() {
  local pacote=$1 pasta=$2
  if [ -f "$pasta/.completo" ]; then return; fi
  rm -rf "$pasta"
  mkdir -p "$pasta"
  tar -xf "$pacote" -C "$pasta" --strip-components=1
  touch "$pasta/.completo"
}

instalar_sistema() {
  titulo "Pacotes de sistema"
  sudo apt-get update
  sudo apt-get install -y curl gpg bzip2 git-lfs dotnet-sdk-10.0

  titulo "Unity Hub (repositório oficial da Unity)"
  # https://docs.unity.com/en-us/hub/install-hub-linux
  sudo install -d /etc/apt/keyrings
  curl -fsSL https://hub.unity3d.com/linux/keys/public \
    | sudo gpg --dearmor --yes -o /etc/apt/keyrings/unityhub.gpg
  sudo chmod a+r /etc/apt/keyrings/unityhub.gpg
  sudo tee /etc/apt/sources.list.d/unityhub.sources > /dev/null << 'EOF'
Types: deb
URIs: https://hub.unity3d.com/linux/repos/deb
Suites: stable
Components: main
Signed-By: /etc/apt/keyrings/unityhub.gpg
EOF
  sudo apt-get update
  sudo apt-get install -y unityhub
  git lfs install --skip-repo
}

instalar_ia() {
  local livre pacote
  mkdir -p "$BASE"
  livre=$(df --output=avail -B1G "$BASE" | tail -1 | tr -d ' ')
  if [ "$livre" -lt 15 ]; then erro "são necessários 15 GB livres; há $livre GB."; fi

  titulo "llama.cpp $LLAMA (roda a LLM na GPU)"
  pacote="$BASE/llama.cpp/llama-$LLAMA-bin-ubuntu-vulkan-x64.tar.gz"
  baixar cf3808175fe69d93f2b5283a9585638603cb61a7b4e6bb7e03fc2f8994ebddd5 "$pacote" \
    "https://github.com/ggml-org/llama.cpp/releases/download/$LLAMA/$(basename "$pacote")"
  extrair "$pacote" "$BASE/llama.cpp/linux"
  # Versão Windows: só guardada, para o build do jogo.
  pacote="$BASE/llama.cpp/llama-$LLAMA-bin-win-vulkan-x64.zip"
  baixar 77549767d85ad0fa04d8c5823394baad7b24ee032e2f444b065c65d51e125a07 "$pacote" \
    "https://github.com/ggml-org/llama.cpp/releases/download/$LLAMA/$(basename "$pacote")"

  titulo "Reconhecimento de voz (CPU): Silero e Nemotron"
  baixar 9e2449e1087496d8d4caba907f23e0bd3f78d91fa552479bb9c23ac09cbb1fd6 \
    "$BASE/voz/silero_vad.onnx" "$SHERPA/asr-models/silero_vad.onnx"
  pacote="$BASE/voz/sherpa-onnx-nemotron-3.5-asr-streaming-0.6b-1120ms-int8-2026-06-11.tar.bz2"
  baixar adbdd5e9fef87300c37cebfcfc4f1ebe56845c860c8a760af0a1dd65ce9beed3 "$pacote" \
    "$SHERPA/asr-models/$(basename "$pacote")"
  extrair "$pacote" "$BASE/voz/nemotron"
  # A voz que fala (TTS) entra aqui quando o modelo for escolhido.

  titulo "LLM em PT-BR: Maritaca S5-nano (4,6 GB)"
  baixar f82c0edcb4fa74dc2db7246ef0532f23288943f9f88ec4066b77b1cba307354f \
    "$BASE/modelos/S5-nano-Q8_0.gguf" \
    "$HF/maritaca-ai/S5-nano-GGUF/resolve/main/S5-nano-Q8_0.gguf"

  titulo "LLM nos demais idiomas: Qwen3.5-9B (5,7 GB)"
  baixar 03b74727a860a56338e042c4420bb3f04b2fec5734175f4cb9fa853daf52b7e8 \
    "$BASE/modelos/Qwen3.5-9B-Q4_K_M.gguf" \
    "$HF/unsloth/Qwen3.5-9B-GGUF/resolve/main/Qwen3.5-9B-Q4_K_M.gguf"

  titulo "GPU reconhecida pelo llama.cpp"
  "$BASE/llama.cpp/linux/llama-server" --list-devices
}

instalar_nsis() {
  local pacotes="$BASE/ferramentas/pacotes" pasta="$BASE/ferramentas/nsis" deb
  local origem=https://launchpad.net/ubuntu/+archive/primary/+files
  titulo "NSIS (instalador de Windows)"
  # Os pacotes do Ubuntu, extraídos numa pasta em vez de instalados no sistema.
  baixar a467b73f6498fa77eb7f5e69dbb3a740bff67fb5a136b74e2d85d5f077478538 "$pacotes/nsis_3.10-2ubuntu2_amd64.deb" "$origem/nsis_3.10-2ubuntu2_amd64.deb"
  baixar 85235ccadf16de6ea9d9893f06e37e4767fba23c18030a0b6f29e484adb57bf8 "$pacotes/nsis-common_3.10-2ubuntu2_all.deb" "$origem/nsis-common_3.10-2ubuntu2_all.deb"
  if [ ! -f "$pasta/.completo" ]; then
    rm -rf "$pasta"
    mkdir -p "$pasta"
    for deb in "$pacotes"/nsis*_3.10-2ubuntu2_*.deb; do dpkg-deb -x "$deb" "$pasta"; done
    touch "$pasta/.completo"
  fi
  NSISDIR="$pasta/usr/share/nsis" "$pasta/usr/bin/makensis" -VERSION
}

main() {
  if [ "$EUID" -eq 0 ]; then
    erro "rode sem sudo; o script pede a senha só quando precisa."
  fi
  case "${1:-tudo}" in
    tudo) instalar_sistema; instalar_ia; instalar_nsis ;;
    sistema) instalar_sistema ;;
    ia) instalar_ia ;;
    nsis) instalar_nsis ;;
    *) erro "opção desconhecida: $1 (use sistema, ia, nsis ou nada)" ;;
  esac
  titulo "Concluído"
  if [ "${1:-tudo}" = tudo ] || [ "$1" = sistema ]; then
    echo "Falta, na interface do Unity Hub: entrar na conta, ativar a licença Personal e"
    echo "instalar o Unity 6.7 LTS com o módulo Windows Build Support (Mono)."
  fi
}

if [ "${BASH_SOURCE[0]}" = "$0" ]; then main "$@"; fi

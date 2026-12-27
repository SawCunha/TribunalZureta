#!/usr/bin/env bash
# Instala a voz da IA (ZONOS3-Mini, com controle de emoção) e o Whisper small.
# Compila o servidor de voz para CPU. Não usa sudo: CMake e Rust ficam isolados
# em ~/.local/share/tribunal-zureta/ferramentas.
#
#   bash scripts/instalar-voz.sh
#
# Pode ser rodado de novo e em paralelo com o instalar.sh.
set -euo pipefail
source "$(dirname "${BASH_SOURCE[0]}")/instalar.sh"   # baixar, extrair, titulo, erro

COMMIT=9d9dfaae33f8b8303f22966e7b047fb976f261b2
FONTE="$BASE/fontes/zonos3-mini"
FERR="$BASE/ferramentas"
VOZ="$BASE/voz/zonos3"
HFZ="$HF/Zyphra/ZONOS3-Mini/resolve/main/gguf"
export CARGO_HOME="$FERR/cargo" RUSTUP_HOME="$FERR/rustup"
export PATH="$FERR/python/bin:$CARGO_HOME/bin:$PATH"

if [ "$EUID" -eq 0 ]; then erro "rode sem sudo."; fi
for c in git g++ python3 curl; do
  command -v "$c" > /dev/null || erro "falta o programa $c."
done

titulo "Ferramentas de compilação (CMake e Rust)"
mkdir -p "$FERR"
[ -x "$FERR/python/bin/pip" ] || python3 -m venv "$FERR/python"
[ -x "$FERR/python/bin/cmake" ] || "$FERR/python/bin/pip" install -q cmake
if [ ! -x "$CARGO_HOME/bin/cargo" ]; then
  curl --proto '=https' --tlsv1.2 -fsSL https://sh.rustup.rs -o "$FERR/rustup-init.sh"
  sh "$FERR/rustup-init.sh" -y -q --no-modify-path --profile minimal
fi

titulo "Código do ZONOS3-Mini"
[ -d "$FONTE/.git" ] || git clone -q --depth 1 https://github.com/Zyphra/ZONOS3-Mini "$FONTE"
if [ "$(git -C "$FONTE" rev-parse HEAD)" != "$COMMIT" ]; then
  git -C "$FONTE" fetch -q --depth 1 origin "$COMMIT"
  git -C "$FONTE" checkout -q "$COMMIT"
fi
if [ ! -f "$FONTE/servers/ggml/ggml/CMakeLists.txt" ] || [ ! -f "$FONTE/third_party/zyphra-textnorm/Cargo.toml" ]; then
  git -C "$FONTE" submodule update -q --init --depth 1 servers/ggml/ggml third_party/zyphra-textnorm
fi

titulo "Compilação (alguns minutos)"
cmake -S "$FONTE/servers/ggml" -B "$FONTE/servers/ggml/build" -DCMAKE_BUILD_TYPE=Release
cmake --build "$FONTE/servers/ggml/build" -j "$(nproc)" --target zonos3-server zonos3-cli

titulo "Modelo de voz (1,2 GB)"
baixar 66fceb6d73a8c30bde80249e4112bb308380ab7f3384fa11c8e4048115e4ceec "$VOZ/backbone-ptq.gguf" "$HFZ/backbone-ptq.gguf"
baixar 834e5b70b88294afc3c702a478487e0664dcc6b574c16fc6167d72444aabeafd "$VOZ/zac-keep2.gguf" "$HFZ/zac-keep2.gguf"
baixar 9539f340b70be246005403b9c254732e180e85e0b3c57fb1973f0d6bc6c59bdc "$VOZ/spk-encoder.gguf" "$HFZ/spk-encoder.gguf"
baixar 6e8e3f86e89a09801ce083b9286f43263ec696acfaff72e25aca537aa9efa90c "$VOZ/steer.gguf" "$HFZ/steer.gguf"
# Vozes prontas, que vêm com o modelo (Apache-2.0). As de inglês e espanhol são candidatas a narrador.
baixar fd1eee487091ef60636fe08cbafc15133c34a3f697629e1057e749c5b9893dc0 "$VOZ/vozes-teste/Thiago.embedding.npy" "$HFZ/voices/Portuguese/Thiago_pt_M_1.embedding.npy"
baixar b63efbc88127b88ad89740eed377a0f1600c4e2ae0deb030e574f8b7b9c6c667 "$VOZ/vozes-teste/Thiago.codes.npy" "$HFZ/voices/Portuguese/Thiago_pt_M_1.codes.npy"
baixar c4074805d713ac20444253f1b98f814b7f27c43b6ab29bb2f0feeaaae8f7e4b2 "$VOZ/vozes-teste/Leonor.embedding.npy" "$HFZ/voices/Portuguese/Leonor_pt_F_1.embedding.npy"
baixar 56f4c8d2d6f856305e250966710fa7669244ef1d86ffd82659ade969755c7f88 "$VOZ/vozes-teste/Leonor.codes.npy" "$HFZ/voices/Portuguese/Leonor_pt_F_1.codes.npy"
baixar fc8e21356730988aa20da70123991404345e0bdbfe3afe31e6371d8d93095461 "$VOZ/vozes-teste/Thaddeus.embedding.npy" "$HFZ/voices/English/Thaddeus_en-announcervoice_M_1.embedding.npy"
baixar dd81587e66f96fb62da47ef13d5d867de464ca386a83f01b4403cdd19629ca6c "$VOZ/vozes-teste/Savannah.embedding.npy" "$HFZ/voices/English/Savannah_en-American_F_1.embedding.npy"
baixar b39d377b653ebaca6bbd4ecd13c382fe16d81f0cfae27217d9b626e5589a0511 "$VOZ/vozes-teste/Wyatt.embedding.npy" "$HFZ/voices/English/Wyatt_en-American_M_1.embedding.npy"
baixar b9cc1284c52003705619b37f2c25c59e170d2c70650af39e5692b2fe91782bd6 "$VOZ/vozes-teste/Ximena.embedding.npy" "$HFZ/voices/Spanish/Ximena_es_F_1.embedding.npy"
baixar 0305b7ab40d5d4a1df07ed7aa1c164f64ede1ac4b6250fa56383b4c3ae03e1e1 "$VOZ/vozes-teste/Rodrigo.embedding.npy" "$HFZ/voices/Spanish/Rodrigo_es_M_1.embedding.npy"

titulo "Whisper small (ouvir em PCs com 8 GB de RAM)"
HFW="$HF/csukuangfj/sherpa-onnx-whisper-small/resolve/8f3c18b358db4d1f2fc1eae49d75cd20989e4309"
baixar 4cbe7b22fa9026b843b60a68640c747de05bafb1a11b57edc0e66c232d9f33a9 \
  "$BASE/voz/whisper-small/small-encoder.int8.onnx" "$HFW/small-encoder.int8.onnx"
baixar acad50b5c782696e91b55914cc5ab4f756f1532f76e22aa6fc615f39fb69a8ee \
  "$BASE/voz/whisper-small/small-decoder.int8.onnx" "$HFW/small-decoder.int8.onnx"
baixar b34b360dbb493e781e479794586d661700670d65564001f23024971d1f2fa126 \
  "$BASE/voz/whisper-small/small-tokens.txt" "$HFW/small-tokens.txt"

titulo "Concluído"
echo "Servidor de voz: $FONTE/servers/ggml/build/zonos3-server"

# Material de terceiros

A licença MIT do projeto vale para o que os autores criaram. Os itens abaixo estão no repositório, mas seguem a licença dos seus donos.

| O quê | Onde | Licença |
|---|---|---|
| sherpa-onnx 2.0.4 | `jogo/Assets/TribunalZureta/Plugins/SherpaOnnx/` | [Apache-2.0](Apache-2.0.txt) |
| ONNX Runtime | mesma pasta | [MIT](onnxruntime-MIT.txt) |
| Fontes Titan One e Zilla Slab | `jogo/Assets/TribunalZureta/Jogo/Menu/Fontes/` | SIL OFL 1.1, textos na mesma pasta |
| Fonte Alfa Slab One | `arte/abertura/fonte/` | SIL OFL 1.1, texto na mesma pasta |
| Amostras do FluidR3 GM | `arte/som/amostras/` | MIT, texto na mesma pasta |
| Skills de `gamedev-skills/awesome-gamedev-agent-skills` | `.agents/skills/` | [Apache-2.0](Apache-2.0.txt) |
| Skills de `Unity-Technologies/skills` | `.agents/skills/`: `create-ui`, `sprite-editor`, `optimize-audio`, `project-auditor-fixes`, `analyze-profiler-captures` e `unity-pipeline` | [Unity Companion License](https://unity3d.com/legal/licenses/unity_companion_license) |
| Arquivos do modelo de projeto da Unity | `jogo/Assets/TutorialInfo/`, `jogo/Assets/Settings/` e `jogo/Assets/Readme.asset` | Termos da Unity |

A Unity não está no repositório e segue os termos dela.

## IAs que vão no pacote do jogo

Não estão no repositório: os scripts de instalação as baixam das fontes originais, e `scripts/juntar-ias.py` as põe na pasta `ia` do pacote. Conferido em 27/12/2026 nas páginas e nos arquivos de cada projeto.

| O quê | Onde, em `ia/` | Licença | Origem e avisos |
|---|---|---|---|
| Maritaca S5-nano, Q8 | `modelos/` | [Apache-2.0](Apache-2.0.txt) | [maritaca-ai/S5-nano-GGUF](https://huggingface.co/maritaca-ai/S5-nano-GGUF). O arquivo LICENSE dela traz "Copyright 2026 Alibaba Cloud" |
| Qwen3.5-9B, Q4_K_M | `modelos/` | [Apache-2.0](Apache-2.0.txt) | Copyright 2026 Alibaba Cloud. [Qwen/Qwen3.5-9B](https://huggingface.co/Qwen/Qwen3.5-9B), convertido por [unsloth](https://huggingface.co/unsloth/Qwen3.5-9B-GGUF) |
| ZONOS3-Mini: modelo e controles de tom | `voz/zonos3/` | [Apache-2.0](Apache-2.0.txt) | Zyphra. [Zyphra/ZONOS3-Mini](https://huggingface.co/Zyphra/ZONOS3-Mini) |
| Vozes Leonor, Thiago, Savannah, Ximena, Wyatt e Rodrigo | `voz/zonos3/vozes-teste/` | [Apache-2.0](Apache-2.0.txt), a declarada para o repositório do modelo | Vêm com o ZONOS3-Mini. A Zyphra não diz quem as gravou nem se são de pessoas reais |
| Servidor do ZONOS3-Mini | `voz/servidor/` | MIT, com partes sob outras licenças: [textos](zonos3-mini.txt) | Copyright 2026 Zyphra, Inc. Inclui normalização de texto portada do NVIDIA NeMo (Apache-2.0) |
| Nemotron 3.5 ASR Streaming 0.6B, int8 | `voz/nemotron/` | [OpenMDW-1.1](OpenMDW-1.1.txt) | NVIDIA. [nvidia/nemotron-3.5-asr-streaming-0.6b](https://huggingface.co/nvidia/nemotron-3.5-asr-streaming-0.6b), convertido pelo projeto [sherpa-onnx](https://github.com/k2-fsa/sherpa-onnx) |
| Silero VAD | `voz/silero_vad.onnx` | [MIT](silero-vad-MIT.txt) | [snakers4/silero-vad](https://github.com/snakers4/silero-vad) |
| llama.cpp b13368 | `llama.cpp/` | MIT, com partes sob outras licenças: [textos](llama.cpp.txt) | [ggml-org/llama.cpp](https://github.com/ggml-org/llama.cpp) |
| Bibliotecas do Visual C++, só no Windows | `llama.cpp/windows/` e `voz/servidor/windows/` | Termos da Microsoft para [arquivos redistribuíveis](https://learn.microsoft.com/cpp/windows/redistributing-visual-cpp-files) | As mesmas que a Unity põe ao lado do jogo |

## Dentro das bibliotecas do ouvido e do jogo

- **sherpa-onnx:** inclui kaldi-native-fbank, kaldi-native-io, kaldifst, kaldi-decoder, kaldi-hmm-gmm, simple-sentencepiece e OpenFst ([Apache-2.0](Apache-2.0.txt)), KISS FFT, utf8proc, hclust-cpp, JSON for Modern C++ e Eigen: [textos](sherpa-onnx-terceiros.txt). O Eigen é MPL-2.0, e o código dele está no endereço indicado lá.
- **ONNX Runtime:** [avisos de terceiros](onnxruntime-terceiros.txt).
- **Newtonsoft.Json**, pelo pacote da Unity: MIT, copyright 2007 James Newton-King.
- **Instalador de Windows:** feito com o [NSIS](https://nsis.sourceforge.io/License), licença zlib/libpng.

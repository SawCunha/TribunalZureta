# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## O projeto

**Tribunal Zureta** é um game 2D de tribunal. O jogador escolhe ser o **Juiz** ou o **Bandido**, e uma LLM interpreta o outro papel.

O jogador se comunica por voz ou por texto, e a LLM responde falando, por meio de um sintetizador de voz:

```
voz do jogador → transcrição (STT) ─┐
                                    ├→ LLM no papel oposto → síntese de voz (TTS) → jogador
texto do jogador ───────────────────┘
```

Voz e texto são duas entradas para a mesma conversa: a LLM sempre recebe texto. Os dois papéis precisam ser jogáveis, então nada no fluxo deve presumir que a LLM é sempre o Juiz ou sempre o Bandido.

## Estado atual

O projeto Unity (6000.7.1f1) fica em `jogo/`. Já existem a base de save, progressão e conquistas (`docs/progressao.md`) e a cena `Assets/Scenes/Menu.unity`, com a abertura, o menu inicial, os saves, as conquistas e as opções. O save leva a `Selecao.unity` (mural de casos, escolha do juiz e livro do regulamento) e ela a `Tribunal.unity`, animada mas ainda sem julgamento.

Cenas depois do menu herdam de `Jogo/Cenas/TelaDeCena.cs` (som, seleção, cortina e relógio) e passam dados por `Partida`. Animação: contas em `Animacao.cs`, personagens com `Boneco`, sempre com `translate`, `scale` e `rotate`.

Todo texto da interface fica em `Resources/Dados/textos.json`, em PT-BR, inglês e espanhol (América Latina e Espanha): no UXML, escreva `text="#chave"`; no código, `Textos.De("chave")`. As opções do jogador ficam em `Opcoes.cs`, fora do save.

Arte e som do menu são gerados por script; edite o script, não o arquivo exportado para `Jogo/Menu/`:
- `arte/abertura/`: `gerar_svg.py` (logo e cenário) e depois `animar_abertura.py` (vídeo, pelo AniCraft)
- `arte/conquistas/gerar_conquistas.py`: um símbolo por conquista, com o id dela, copiado para `Resources/Conquistas/`
- `arte/casos/gerar_casos.py`: mural de seleção e tribunal de cada caso (`previa` como argumento monta as telas em `previa/`, com o Chrome). Desenhos em `testemunhas.py`, `objetos.py` e `cenarios.py`, na ordem dos números dos casos; móveis e mural em `moveis.py`; movimentos e pecinhas do cenário em `vida.py`; livro do regulamento em `livro.py`. Também gera os `Posicoes.uss` das duas cenas e `Resources/Dados/cenas.json`. Copia para `Resources/Casos/<id>/` e as pastas `Arte/` de `Jogo/Tribunal/`, `Jogo/Selecao/` e `Jogo/Regulamento/`. Sem letras de texto nos desenhos, por causa dos idiomas
- `arte/personagens/gerar_personagens.py --unity`: Narrador e juízes, copiados para `Resources/Personagens/` como `<id>-<expressao>.svg` (boca fechada) e `<id>-<expressao>-fala.svg` (boca aberta)
- `arte/som/gerar_som.py`: música e efeitos, pelo SoundCraft. Os tempos do som da abertura seguem os quadros do vídeo, e o martelo do menu segue as batidas da música (112 por minuto, também em `MenuInicial.cs`)

Código em `jogo/Assets/TribunalZureta/`: `Nucleo/` é C# puro, sem `UnityEngine`; `Jogo/` liga o núcleo à Unity; `Testes/` são testes EditMode e `TestesPlay/`, PlayMode (`--mode PlayMode`). Crie, mova e apague arquivos junto com o `.meta`.

As regras do julgamento ficam em `Nucleo/Julgamento/` e os números de equilíbrio, em `Resources/Dados/regras-do-tribunal.json`; como usar, em "No código" de `docs/tribunal.md`.

O motor de IA (LLM, voz e ouvido) está pronto e testado no Linux; leia `docs/motor.md` antes de usá-lo ou mudá-lo. `Motor/` também é C# puro: abre os servidores locais e o sherpa-onnx de `Plugins/`; a conversa fica em `Nucleo/Conversa/` e a ligação com a cena, em `Jogo/Voz/`. `dotnet run --project scripts/motor` testa tudo com os modelos de verdade, mesmo com o editor aberto.

Build de Linux e Windows: `bash scripts/compilar.sh`, em `dist/`, mesmo com o editor aberto; no GitHub, `.github/workflows/compilar.yml`. Ver `docs/compilar.md`.

Testes, a partir da raiz do repositório e com o editor fechado neste projeto (cerca de 1 minuto):

```bash
unity test jogo --mode EditMode --output /tmp/edit.xml
unity test jogo --mode EditMode --filter Andamento_ParaNaMeta --output /tmp/edit.xml  # um único teste
```

Antes de escrever código, leia `docs/padroes-codigo.md` (padrões de C#/Unity e desempenho).

Decidido pelo usuário:

- Unity 6, 2D, para Windows e Linux
- Primeira versão: a IA faz só os juízes e o jogador é o Bandido; o outro papel vem depois, então o fluxo continua sem presumir papel fixo
- Crimes sempre absurdos, nunca graves
- Narrador com voz clara, que respeita a pontuação
- Todos os textos dos casos e dos juízes em PT-BR, inglês e espanhol (América Latina e Espanha)
- 60 quadros por segundo fixos e uma única qualidade gráfica, sem opção para o jogador
- Casos abrem em sequência, ganhando ou perdendo; os terminados podem ser revisitados. A escolha do juiz só abre depois da primeira absolvição; antes, o jogo sorteia
- Todas as IAs rodam localmente, sem API, para não ter custos
- PC mínimo do jogador: 8 GB de RAM e 8 GB de VRAM
- LLM na GPU; STT e TTS leves, só em CPU e RAM
- A voz da IA (TTS) deve soar natural e mudar de tom; o modelo ainda está sendo escolhido
- PT-BR usa modelo da Maritaca AI; os demais idiomas usam outro modelo
- Palavrão da IA depende de um filtro que o jogador liga ou desliga (regra em `docs/tribunal.md`). O filtro fica no código do jogo, pois a instrução no prompt falhou nos testes
- Sotaque do país de cada idioma (PT-BR sempre brasileiro); Juiz sempre culto, Bandido culto ou com gírias

O ponto em que o trabalho parou, as pendências e as etapas estão em `docs/plano.md` (ler primeiro); resultados dos testes da IA em `docs/testes-ia.md`; requisitos do PC em `docs/requisitos.md`; regras dos personagens da IA em `docs/personagens.md` (construídos com o usuário; sugerir nomes, mas só usar os que ele aprovar; guia para novos juízes em `docs/modelo-juiz.md`); regras do tribunal em `docs/tribunal.md`; crimes e penas em `docs/crimes.md`; os 69 artigos do regulamento em `docs/regulamento.md`; casos em `docs/casos/` (guia em `modelo.md`, arquivo para copiar em `em-branco.md`, andamento em `indice.md`). `scripts/instalar.sh` instala tudo no Ubuntu; `sistema` ou `ia` como argumento instala só essa parte, e o script pode ser rodado de novo. Modelos e llama.cpp ficam fora do repositório, em `~/.local/share/tribunal-zureta/`.

## Skills

As skills de gamedev ficam em `.agents/skills/`; `.claude/skills/` contém apenas links simbólicos para lá. Quase todas vêm de `gamedev-skills/awesome-gamedev-agent-skills`; `create-ui`, `sprite-editor`, `optimize-audio`, `project-auditor-fixes`, `analyze-profiler-captures` e `unity-pipeline` vêm de `Unity-Technologies/skills`. Todas têm commit e hash fixados em `skills-lock.json`, então edições locais divergem do lockfile.

O conjunto cobre várias engines (Godot, Unity, Unreal, Phaser, Roblox etc.). Este projeto usa só Unity: prefira as `unity-*`, as oficiais acima e as neutras de engine.

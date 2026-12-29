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

O projeto Unity (6000.7.1f1) fica em `jogo/`. Já existem a base de save, progressão e conquistas (`docs/jogo/progressao.md`) e a cena `Assets/Scenes/Menu.unity`, com a abertura, o menu inicial, os saves, as conquistas e as opções. O save leva a `Selecao.unity` (mural de casos, escolha do juiz e livro do regulamento) e ela a `Tribunal.unity`, onde a partida acontece (`Jogo/Tribunal/JulgamentoEmCena.cs`), nos quatro idiomas.

O jogador responde só por voz ou só por texto durante a partida inteira ("Responder por", nas Opções).

A LLM, a voz e o ouvido carregam quando o jogo abre e recarregam na troca de idioma (`MotorDoJogo.Preparar`), mas o ouvido só carrega no modo voz, e a voz, com o volume dela acima de zero; enquanto isso, o menu mostra `Jogo/Menu/TelaDeCarregamento.cs`. Todo caso começa pelo jornal da tela de carregamento (`JornalDoCarregamento.cs`), com notícias escritas na hora pela LLM.

Cenas depois do menu herdam de `Jogo/Cenas/TelaDeCena.cs` (som, seleção, cortina e relógio) e passam dados por `Partida`. Animação: contas em `Animacao.cs`, personagens com `Boneco`, sempre com `translate`, `scale` e `rotate`.

Todo texto da interface fica em `Resources/Dados/textos.json`, em PT-BR, inglês e espanhol (América Latina e Espanha): no UXML, escreva `text="#chave"`; no código, `Textos.De("chave")`. As opções do jogador ficam em `Opcoes.cs`, fora do save. Animação nova consulta `MenosMovimento.Ligado`.

A abertura tem duas partes: os quadros de aviso e créditos, na interface por causa dos idiomas (`Jogo/Menu/AvisosDaAbertura.cs` e `Avisos.uss`), e depois o vídeo do logo.

Arte e som do menu são gerados por script; edite o script, não o arquivo exportado para `Jogo/Menu/`:
- `arte/abertura/`: `gerar_svg.py` (logo e cenário) e depois `animar_abertura.py` (vídeo, pelo AniCraft)
- `arte/acoes/gerar_acoes.py`: símbolos e teclas da barra de ações rápidas, copiados para `Resources/Acoes/` e `Jogo/Acoes/Arte/`
- `arte/conquistas/gerar_conquistas.py`: um símbolo por conquista, com o id dela, e o cadeado das secretas (`secreta`), copiado para `Resources/Conquistas/`
- `arte/casos/gerar_casos.py`: mural de seleção e tribunal de cada caso (`previa` como argumento monta as telas em `<id>/previa.png`, com o Chrome). Cada caso tem `<id>/desenho.py` (testemunha, objeto, cenário, pecinha, cores, movimentos e câmera das aberturas), `<id>/desfecho.py` (as cenas de vitória e derrota; `desfechos NN` como argumento monta as prévias) e `<id>/svg/`; em `comum/` ficam os móveis e o mural (`moveis.py`), o livro do regulamento (`livro.py`), a plateia (`plateia.py`), os efeitos da sala (`efeitos.py`, copiados para `Resources/Comum/Efeitos/`) e o que mais de um caso usa (`pecas.py`). Também gera os `Posicoes.uss` das duas cenas e `Resources/Dados/cenas.json`. Copia para `Resources/Casos/<id>/` e as pastas `Arte/` de `Jogo/Tribunal/`, `Jogo/Selecao/` e `Jogo/Regulamento/`. Sem letras de texto nos desenhos, por causa dos idiomas
- `arte/personagens/gerar_personagens.py --unity`: Narrador e juízes, copiados para `Resources/Personagens/<id>/` como `<expressao>.svg` (inteiro, de boca fechada), `<expressao>-fala.svg` (sem a boca) e as camadas que vão por cima: `-boca-meia`, `-boca-aberta`, `-piscando` e `-pensando`. Só `Boneco` as junta. Cada um tem `<id>/desenho.py` e `<id>/svg/`; as peças de todos ficam em `comum/`
- `arte/menu/gerar_menu.py`: atalhos do menu (livro dos juízes e status) e símbolos dos vereditos, copiados para `Jogo/Menu/Arte/`
- `arte/historia/gerar_historia.py`: retrato e folha da história do juiz, copiados para `Jogo/Historia/Arte/`
- `arte/ata/gerar_ata.py`: papel timbrado da ata, copiado para `Jogo/Ata/Arte/`
- `arte/comum/traco.py`: cores e formas usadas por vários desses scripts
- `arte/som/gerar_som.py`: música e efeitos, pelo SoundCraft. Os tempos do som da abertura seguem os quadros do vídeo, e o martelo do menu segue as batidas da música (112 por minuto, também em `MenuInicial.cs`). Rode só a parte que mudou, com o nome dela como argumento (`plateia`, `medalha`, `martelos`, `julgamento`, `recurso`, `suprema`, `sala`...), para não regravar as outras
- `scripts/gerar-fala-do-teste.py`: a fala do Microfônio no teste de som, `Resources/Personagens/narrador/teste-<idioma>.wav`; rode de novo se mudar `teste.fala`

Código em `jogo/Assets/TribunalZureta/`: `Nucleo/` é C# puro, sem `UnityEngine`; `Jogo/` liga o núcleo à Unity; `Testes/` são testes EditMode e `TestesPlay/`, PlayMode (`-testPlatform PlayMode`). Crie, mova e apague arquivos junto com o `.meta`. Nenhum `.cs` fica solto na raiz dessas pastas: cada um vai na subpasta do assunto (`Progressao/`, `Conteudo/`, `Julgamento/`, `Conversa/`, `Voz/`, `Comum/`...), e os testes repetem a mesma divisão.

Cada caso e cada personagem tem a sua pasta, com o id dele, em `docs/`, `arte/` e `Resources/`. A história do juiz, contada na primeira absolvição, fica em `Resources/Personagens/<id>/historia.json` e aparece por `Jogo/Historia/QuadroDaHistoria.cs`. Em `docs/`, as regras do jogo ficam em `jogo/` e a parte técnica, em `technical/`; em `scripts/testes-ia/`, os testes da IA e o protótipo por texto.

Os textos dos casos vêm de `docs/casos/<id>/pt-BR.md`: e das traduções ao lado (`en.md`, `es-419.md`, `es-ES.md`; guia em `docs/casos/traducao.md`): edite lá e rode `python3 scripts/gerar-casos.py`, nunca o `texto-<idioma>.json` de `Resources/Casos/<id>/`. No código, `TextosDoCaso`.

O que o jogo pede à LLM fica em `Resources/Dados/direcao-<idioma>.json`: chave nova entra nos quatro. As fichas que ela lê saem de `scripts/gerar-juizes.py`.

O registro opcional de cada partida é montado em `Nucleo/Registro/`; ver "No código" de `docs/jogo/tribunal.md`.

As regras do julgamento ficam em `Nucleo/Julgamento/` e os números de equilíbrio, em `Resources/Dados/regras-do-tribunal.json`; como usar, em "No código" de `docs/jogo/tribunal.md`. Antes de mudar um número, simule: `dotnet run --project scripts/equilibrio`.

`Nucleo/Diagnostico/` e `Jogo/Diagnostico/` conferem o PC e copiam o diagnóstico, que nunca leva falas, nomes nem pastas; aviso novo no log entra em `ErroSemConversa.Avisos`.

`Nucleo/Tela/` decide a resolução e o modo de tela, e `Jogo/Tela/` os aplica; no editor e em batch, a tela é simulada. O que depende do monitor é refeito em `RitmoDeQuadros.Recalcular`.

O motor de IA (LLM, voz e ouvido) está pronto e testado no Linux; leia `docs/technical/motor.md` antes de usá-lo ou mudá-lo. `Motor/` também é C# puro: abre os servidores locais e o sherpa-onnx de `Plugins/`; a conversa fica em `Nucleo/Conversa/` e a ligação com a cena, em `Jogo/Voz/`. `dotnet run --project scripts/motor` testa tudo com os modelos de verdade, mesmo com o editor aberto.

Build de Linux e Windows: `python3 scripts/build.py`, em `dist/`, mesmo com o editor aberto; faz tudo, do download das IAs ao pacote, sem rodar testes (`--sem-ias` gera só o jogo; o do Windows sai com instalador, e completo só num Windows); no GitHub, `.github/workflows/compilar.yml`. Ver `docs/technical/compilar.md`.

Testes, a partir da raiz do repositório e com o editor fechado neste projeto (cerca de 1 minuto):

```bash
UNITY=~/Unity/Hub/Editor/6000.7.1f1/Editor/Unity
"$UNITY" -batchmode -runTests -projectPath "$PWD/jogo" -testPlatform EditMode -testResults /tmp/edit.xml -logFile /tmp/edit.log
"$UNITY" -batchmode -runTests -projectPath "$PWD/jogo" -testPlatform EditMode -testFilter Andamento_ParaNaMeta -testResults /tmp/edit.xml -logFile /tmp/edit.log  # um único teste
```

**Nunca use o comando `unity`** (`unity test`, `unity open`...), nem em subagentes: a cada uso, ele guarda e lê o login da Unity pelo `systemd-creds`, e o Linux abre várias janelas pedindo a senha do usuário. Chame o editor direto, como acima, e sem `-quit`, que o fecha antes dos testes. Não mude polkit, chaveiro nem login para contornar isso.

Use sempre o caminho absoluto: com o relativo, numa cópia do repositório, a Unity pode abrir o projeto da outra.

Os testes PlayMode rodam mudos e sem carregar as IAs no menu, por causa de `TestesPlay/Comum/SemSom.cs`; não ligue o som neles.

Antes de escrever código, leia `docs/technical/padroes-codigo.md` (padrões de C#/Unity e desempenho).

Decidido pelo usuário:

- Unity 6, 2D, para Windows e Linux
- Primeira versão: a IA faz só os juízes e o jogador é o Bandido; o outro papel vem depois, então o fluxo continua sem presumir papel fixo
- Crimes sempre absurdos, nunca graves
- Narrador com voz clara, que respeita a pontuação
- Todos os textos dos casos e dos juízes em PT-BR, inglês e espanhol (América Latina e Espanha)
- 30 quadros por segundo (com o VSync, o valor mais próximo que o monitor permite), com contornos suavizados, e uma única qualidade gráfica, sem opção para o jogador
- Cada caso tem um juiz responsável, só dele. O caso só é vencido, e só abre o seguinte, com a absolvição desse juiz ou no recurso contra ele. O juiz que absolve fica disponível para qualquer caso; o do recurso, não. Casos já jogados podem ser revisitados
- Todas as IAs rodam localmente, sem API, para não ter custos
- PC mínimo do jogador: 8 GB de RAM e 8 GB de VRAM
- LLM na GPU; STT e TTS leves, só em CPU e RAM
- A voz da IA (TTS) deve soar natural e mudar de tom; o modelo ainda está sendo escolhido
- PT-BR usa modelo da Maritaca AI; os demais idiomas usam outro modelo
- Palavrão da IA depende de um filtro que o jogador liga ou desliga (regra em `docs/jogo/tribunal.md`). O filtro fica no código do jogo, pois a instrução no prompt falhou nos testes
- Sotaque do país de cada idioma (PT-BR sempre brasileiro); Juiz sempre culto, Bandido culto ou com gírias

O ponto em que o trabalho parou, as pendências e as etapas estão em `docs/plano.md` (ler primeiro); resultados dos testes da IA em `docs/technical/testes-ia.md`; requisitos do PC em `docs/technical/requisitos.md`; regras dos personagens da IA em `docs/personagens/indice.md` (fichas em `docs/personagens/<id>/ficha.md`; construídos com o usuário; sugerir nomes, mas só usar os que ele aprovar; guia para novos juízes em `docs/personagens/modelo.md`); regras do tribunal em `docs/jogo/tribunal.md`; crimes e penas em `docs/jogo/crimes.md`; os 69 artigos do regulamento em `docs/jogo/regulamento.md`; casos em `docs/casos/` (guia em `modelo.md`, arquivo para copiar em `em-branco.md`, andamento em `indice.md`). `scripts/instalar.sh` instala tudo no Ubuntu; `sistema` ou `ia` como argumento instala só essa parte, e o script pode ser rodado de novo. Modelos e llama.cpp ficam fora do repositório, em `~/.local/share/tribunal-zureta/`.

## Skills

As skills de gamedev ficam em `.agents/skills/`; `.claude/skills/` contém apenas links simbólicos para lá. Quase todas vêm de `gamedev-skills/awesome-gamedev-agent-skills`; `create-ui`, `sprite-editor`, `optimize-audio`, `project-auditor-fixes`, `analyze-profiler-captures` e `unity-pipeline` vêm de `Unity-Technologies/skills`. Todas têm commit e hash fixados em `skills-lock.json`, então edições locais divergem do lockfile.

O conjunto cobre várias engines (Godot, Unity, Unreal, Phaser, Roblox etc.). Este projeto usa só Unity: prefira as `unity-*`, as oficiais acima e as neutras de engine.

<!-- skills-jogo:inicio -->
## Game skills
**Using these skills is mandatory** for any work on this game: idea, design, code, editor, art, test, fix, release. Before the first action, load `game-maestro`, and before each subject, the skill for it. Your own knowledge completes a skill and does not replace it. Only the user can waive this, by saying so. A question or a chat needs no skill. If none exists for the subject, say so and go on.
The project state is in `docs/`.
Development always uses subagents: `game-researcher` researches, `game-planner` writes the plan, `game-programmer`
builds each package (several at once), `game-reviewer` reviews and `game-tester` tests the running game. How: `.claude/skills/game-maestro/references/team.md`.
Unsure which skill to use: `uv run .claude/skills/game-maestro/scripts/route.py search "subject" --engine unity`.
The skill list shows shortened descriptions, so search when a name looks close.

How to reason, reply, document and write code comes from the configuration below. `config.user.toml` wins over `config.toml`, and what the user asks in the conversation wins over both.
@.skills-jogo/config.toml
@.skills-jogo/config.user.toml
Meaning of each key: `.claude/skills/game-maestro/references/configuration.md`. File names, frontmatter keys and states are always in English, as the skills show. In `docs/versions/`, read only the current version (`working_version` in `docs/STATUS.md`): `project.py search` looks into earlier ones when needed.
<!-- skills-jogo:fim -->

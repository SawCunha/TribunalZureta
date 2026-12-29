# Raio-x: Tribunal Zureta

Gerado em 2026-12-28 na adoção das skills de jogo, com os fatos e os sistemas atualizados em 2026-12-29: os fatos vêm do script, e o resto, da leitura dos documentos e de parte do código. Os caminhos partem de `jogo/Assets/TribunalZureta/`, salvo quando começam por `docs/`, `scripts/`, `arte/` ou `Assets/`.

## O que o dono quer fazer agora
Terminar a versão 1.1.0, com os 28 itens de [plano-1.1.0.md](../plano-1.1.0.md). Deduzido do plano; nada foi perguntado na adoção.

## Em 5 linhas
- Tribunal 2D em que o jogador é o Bandido e uma LLM local faz o juiz, por voz ou por texto.
- 20 casos em sequência, 20 juízes, 69 artigos, 4 idiomas, 3 saves e 29 conquistas.
- A partida roda inteira na Unity, da narração ao recurso. O usuário ainda não registrou ter jogado uma do começo ao fim.
- Da 1.1.0, em 29/12/2026: 2 dos 28 itens feitos, 20 a conferir, 4 em andamento (10, 17, 25 e 28) e 2 na fila (11 e 12). Nenhum teste da Unity rodou desde o item 7.
- Windows, microfone, controle, placa AMD e PC de 8 GB de RAM nunca foram testados.

## Fatos
- Engine: Unity 6000.7.1f1
- Código próprio: 237 arquivos, 34593 linhas, 62 com teste
- Código de terceiros: 0 arquivos
- Salvamento: 3 slots em JSON na pasta de dados do usuário, versão 8; preferências do PC em `PlayerPrefs`
- Git: 106 commits; dos 3 autores contados, um é o Claude

### Cenas ou níveis
- Assets/Scenes/Menu.unity
- Assets/Scenes/Selecao.unity
- Assets/Scenes/Tribunal.unity

### Pacotes ou plugins
Os 13 pacotes sem uso do modelo da Unity (2D, navegação, Visual Scripting, Timeline...) saíram no item 18 da 1.1.0.

- com.unity.ide.rider 3.1.2
- com.unity.ide.visualstudio 2.0.29
- com.unity.inputsystem 6.7.0
- com.unity.nuget.newtonsoft-json 3.2.1
- com.unity.pipeline 1.2.0
- com.unity.render-pipelines.universal 17.7.0
- com.unity.test-framework 1.9.0
- com.unity.ugui 2.7.0

### Onde está o código
- Assets/TribunalZureta/Jogo/Tribunal: 25
- Assets/TribunalZureta/Jogo/Menu: 18
- Assets/TribunalZureta/Nucleo/Conversa: 16
- Assets/TribunalZureta/Nucleo/Julgamento: 14
- Assets/TribunalZureta/Nucleo/Sessao: 10
- Assets/TribunalZureta/Testes/Julgamento: 10
- Assets/TribunalZureta/TestesPlay/Tribunal: 10
- Assets/TribunalZureta/Motor: 9
- Assets/TribunalZureta/Jogo/Cenas: 8
- Assets/TribunalZureta/Nucleo/Progressao: 8
- Assets/TribunalZureta/Jogo/Voz: 7
- Assets/TribunalZureta/Nucleo/Conteudo: 7

### Arquivos maiores
- 1517 linhas: Assets/TribunalZureta/TestesPlay/Tribunal/JulgamentoEmCenaTestes.cs
- 1093 linhas: Assets/TribunalZureta/Jogo/Tribunal/JulgamentoEmCena.cs
- 1002 linhas: Assets/TribunalZureta/TestesPlay/Menu/MenuInicialTestes.cs
- 971 linhas: Assets/TribunalZureta/Nucleo/Julgamento/Julgamento.cs
- 683 linhas: Assets/TribunalZureta/Testes/Progressao/PerfilTestes.cs

## Como rodar e gerar build
- **Preparar:** `scripts/instalar.sh` e `scripts/instalar-voz.sh` (Ubuntu); Unity 6000.7.1f1.
- **Jogar:** abrir `jogo/` na Unity e rodar `Assets/Scenes/Menu.unity`.
- **Testar:** comandos no [CLAUDE.md](../../CLAUDE.md), com o editor fechado. Nunca o comando `unity`.
- **Gerar:** `python3 scripts/build.py`; detalhes em [compilar.md](compilar.md).

## Caminho do jogo
1. **Abre** em `Menu.unity`: avisos, vídeo do logo e menu (`Jogo/Menu/MenuInicial.cs`), enquanto `MotorDoJogo.Preparar` carrega a IA.
2. **Save** escolhido leva a `Selecao.unity` (`Jogo/Selecao/SelecaoDeCasos.cs`), que preenche `Partida` com caso, juiz e depoimento.
3. **Partida** em `Tribunal.unity`: `Jogo/Tribunal/JulgamentoEmCena.cs` conduz jornal, abertura, narração, falas, sentença e recurso. A IA só interpreta; pontos e pena são de `Nucleo/Julgamento/Julgamento.cs`.
4. **Fim:** `Perfil.RegistrarJulgamento` soma, dá conquistas e abre o próximo caso.
5. **Salva** a cada vez do jogador e na sentença (`Nucleo/Progressao/`). Ao continuar, as jogadas são refeitas pelas regras.

## Sistemas
| Sistema | Onde | Depende de | Estado |
|---|---|---|---|
| Regras do julgamento | `Nucleo/Julgamento/` | `regras-do-tribunal.json` | Funciona; falta rodar os testes do item 6 |
| Conversa com a IA | `Nucleo/Sessao/`, `Nucleo/Conversa/` | `direcao-<idioma>.json`, fichas | Funciona; várias perguntas por fala no item 25 |
| LLM, voz e ouvido | `Motor/`, `Jogo/Voz/` | Modelos fora do repositório | Testado só no Linux e sem microfone |
| Cena do tribunal | `Jogo/Tribunal/` | Regras, conversa, `Jogo/Cenas/` | Funciona |
| Menu, opções e saves | `Jogo/Menu/`, `Jogo/Comum/` | Progressão | Funciona |
| Seleção, regulamento e livro dos juízes | `Jogo/Selecao/`, `Jogo/Regulamento/`, `Jogo/Juizes/` | Progressão, conteúdo | Funciona |
| Progressão e conquistas | `Nucleo/Progressao/` | `conteudo.json`, `conquistas.json` | Funciona; save na versão 8 |
| Registro da partida | `Nucleo/Registro/`, `Jogo/Tribunal/GravadorDoRegistro.cs` | Diário do julgamento | Pronto (item 4) |
| Diagnóstico do PC | `Nucleo/Diagnostico/`, `Jogo/Diagnostico/` | `conferir-pc.json` | Falta testar (item 24) |
| Resolução e modo de tela | `Nucleo/Tela/`, `Jogo/Tela/` | Monitor de verdade | Falta testar (itens 16 e 23) |
| Ata do julgamento | `Nucleo/Ata/`, `Jogo/Ata/` | Diário do julgamento | Falta testar (item 13) |
| Caso criado pela IA | `scripts/testes-ia/criar-casos.py` | LLM | Só protótipo, nada no jogo (item 17) |
| Simulador de equilíbrio | `scripts/equilibrio/` | `Nucleo/` | Funciona |
| Arte e som gerados | `arte/` | Python, AniCraft, SoundCraft | Funciona |

## Números do jogo
Fora do código, em JSON: `Resources/Dados/regras-do-tribunal.json`. Balancear custa pouco: `dotnet run --project scripts/equilibrio` compara candidatas sem abrir a Unity. As chances dos jogadores simulados ainda são chutes.

## Regras que o código já segue
Estão em [padroes-codigo.md](padroes-codigo.md) e no [CLAUDE.md](../../CLAUDE.md). As que mais pesam:
- Dependência em uma direção, `Jogo → Motor → Nucleo`; `Nucleo` e `Motor` não usam `UnityEngine`.
- Texto da interface só em `textos.json`; caso e juiz são gerados dos `.md` de `docs/`.
- Ação nova do julgamento exige um `TipoDePasso`; formato novo de save exige migração e fixture.

## Riscos
| Risco | Onde | O que pode quebrar |
|---|---|---|
| Dois arquivos concentram a partida (cerca de 1000 linhas cada) | `JulgamentoEmCena.cs`, `Julgamento.cs` | O item 17 ainda mexe neles: fazer um por vez |
| Mudar regra descarta julgamento guardado | `Julgamento.Abrir` | Partida pela metade some depois de atualizar |
| Muito plano antes de gente jogar | `docs/plano-1.1.0.md` | Itens 6 a 27 se apoiam em números sem teste com pessoas |
| 8 GB de RAM é o mínimo prometido, e a conta dá de 6,8 a 8,7 GB | `docs/plano-1.1.0.md`, item 11 | O jogo pode não abrir no PC mínimo |
| Windows sem nenhum teste | `scripts/build.py` | Sem teste, só sai o pacote de Linux |
| Editor, testes e outra sessão na mesma pasta | `jogo/` | Teste interrompido deixa `Assets/InitTestScene*.unity`; não commitar |

## Documentos que já existiam
Ficam onde estão e continuam valendo:
- `docs/plano.md` e `docs/plano-1.1.0.md`: situação, decisões e o detalhe de cada item
- `docs/jogo/`: tribunal, crimes, regulamento e progressão
- `docs/casos/` e `docs/personagens/`: conteúdo, com guias e índices
- `docs/technical/`: motor, compilar, requisitos, padrões, testes da IA e voz no Windows

## Anotações no código para triar
Nada encontrado.


## Deduções a confirmar
Só as marcadas com `(dedução)` em [design/game.md](../design/game.md).

## Não olhei
- Não rodei o jogo nem os testes: outra sessão usava a Unity nesta pasta. Os resultados de teste citados nas fichas vêm do plano.
- Li por inteiro só os documentos de plano, tribunal, progressão e padrões; do resto de `docs/`, no máximo o começo.
- Do código, li o registro da partida e as mudanças sem commit; os outros sistemas vêm dos documentos e da lista de arquivos.
- Não conferi casos, traduções, arte, som, scripts de build nem o ramo `wip/item-25` por dentro.
- Suporte da Unity 6000.7 e pacotes obsoletos: a busca só trouxe notas de alfa e beta. **Não confirmado.**
- Na atualização de 29/12/2026, só refiz as contagens e li o "Andamento" do plano; não abri o jogo nem rodei testes.

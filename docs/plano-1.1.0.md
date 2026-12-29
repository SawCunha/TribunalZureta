# Plano da versão 1.1.0

Escrito em 27/12/2026 sobre o commit `b602e5e`. Continua o [plano.md](plano.md), que segue valendo para o que não está aqui.

**Objetivo:** uma partida que o jogador termina rindo, entende por que ganhou ou perdeu e quer repetir. A 1.1.0 melhora o julgamento que já existe e, sobre ele, cria o modo em que a IA inventa o caso.

**Como ler**
- **[Usuário]** foi pedido pelo usuário. **[Aprovado]** foi sugerido pelo Claude e aprovado por ele em 27/12/2026. **[Interno]** é ferramenta ou preparo de lançamento, que não muda o jogo.
- **Os 28 itens entram na 1.1.0**, por decisão do usuário. **P0** vem primeiro; **P1**, depois.
- Os caminhos partem de `jogo/Assets/TribunalZureta/`, salvo quando começam por `docs/`, `scripts/` ou `arte/`.

## Andamento
Um subagente faz cada item; ao fim de cada um, este plano, os documentos e o README são atualizados e sai um commit.

**Testes no final, a pedido do usuário (28/12/2026):** cada item escreve os seus testes e confere se compila, mas EditMode e PlayMode só rodam no final. Até lá, o item fica como "falta rodar os testes". O pacote também só sai quando o usuário pedir.

- **Item 1, Microfônio aparece:** pronto em 27/12/2026; falta ver a boca com a voz de verdade.
- **Item 2, Microfônio anuncia o depoimento:** pronto em 28/12/2026, com EditMode 474 de 474 e PlayMode 89 de 91 (os 2 pulados usam as IAs de verdade). Falta o usuário ouvir os nomes.
- **Item 3, elogio a uma peça:** pronto em português em 27/12/2026; inglês e espanhol seguem no item 25.
- **Item 4, registro da partida:** pronto em 28/12/2026. Com os itens 4, 15, 22 e 25 juntos: EditMode 571 de 571 e PlayMode 119 de 122 (3 pulados usam as IAs de verdade).
- **Item 6, vitória que não se decide em duas falas:** feito em 28/12/2026; compila e passa nos critérios do simulador, falta rodar os testes.
- **Item 7, 22 falas:** pronto em 28/12/2026, com EditMode 573 de 573 e PlayMode 119 de 122 (3 pulados usam as IAs de verdade).
- **Item 8, mostrar que a jogada funcionou:** feito em 28/12/2026; compila, falta rodar os testes.
- **Item 26, juiz com memória:** código feito em 28/12/2026; compila, faltam os testes da Unity e a medição com a LLM.
- **Item 18, desempenho:** código feito em 28/12/2026; compila, faltam os testes e as medidas no pacote.
- **Item 16, VSync:** feito em 28/12/2026; compila, faltam os testes e conferir num monitor de verdade.
- **Item 14, vozes nativas:** feito em 28/12/2026; compila, faltam os testes e o usuário ouvir.
- **Item 27, modo sem filtro:** código feito em 28/12/2026; compila, faltam os testes, a medição com a LLM e o usuário ler uma amostra.
- **Item 28, Vulkan e 30 quadros:** código feito em 28/12/2026; compila, faltam os testes, as medidas no pacote e o usuário aprovar o movimento.
- **Item 19, qualidade gráfica:** feito em 28/12/2026; compila, falta rodar os testes e o usuário comparar os vídeos.
- **Item 13, ata do julgamento:** feito em 28/12/2026; compila, falta rodar os testes.
- **Item 23, resolução e modo de tela:** feito em 28/12/2026; compila, falta rodar os testes e trocar a tela de verdade.
- **Item 24, conferir o PC e copiar diagnóstico:** feito em 28/12/2026; compila, falta rodar os testes e medir com a LLM.
- **Item 20, som, conforto e acessibilidade:** feito em 28/12/2026; compila, falta rodar os testes e ouvir os sons.
- **Item 9, primeira partida guiada:** feito em 28/12/2026; compila, falta rodar os testes.
- **Item 21, conquistas:** feito em 28/12/2026; compila, falta rodar os testes.
- **Item 15, testar som e microfone:** pronto em 28/12/2026, com EditMode 493 de 493 e PlayMode 113 de 116 (3 pulados usam as IAs de verdade). Falta testar com microfone.
- **Item 22, voz ou texto:** pronto em 28/12/2026, com EditMode 482 de 482 e PlayMode 99 de 102 (3 pulados usam as IAs de verdade). O save já está na versão 8. Falta testar com ouvido e microfone de verdade.
- **Item 5, simulador:** pronto em 27/12/2026, com ressalva nas tabelas de 34 e 15 falas, aceita pelo usuário.

**Retomado em 28/12/2026.** Etapa 1: o item 25 está parcial. Etapa 2: faltam as 3 partidas do usuário. Etapa 3: feita, falta rodar os testes. Vários itens andam ao mesmo tempo, cada um na sua cópia, em `.claude/worktrees/`.

| Item | Onde está | O que falta |
|---|---|---|
| 25 | Junto na `versao-1.1.0`; recusa a quem pesca a resposta, também | Medir de novo em português e inglês; perguntas novas ainda vazam às vezes |
| 27 | Junto na `versao-1.1.0` | Medir com a LLM e o usuário ler uma amostra |
| 26 | Junto na `versao-1.1.0` | Medir com a LLM e o usuário aprovar os textos |
| 10 | Código junto na `versao-1.1.0`; as fichas esperam a medição | Medir com a LLM e o usuário aprovar as fichas |
| 17 | Protótipo junto na `versao-1.1.0`; nada no jogo ainda | Refazer o lote, interrompido em 15 de 20 casos em português |
| 28 | Junto na `versao-1.1.0` | Medir no pacote, com o PC livre, e aquecer os pipelines |
| 18 | Junto na `versao-1.1.0` | Medir no pacote, com o PC livre |
| 14 | Junto na `versao-1.1.0` | O usuário ouvir e aprovar |

**Parado em 28/12/2026, a pedido do usuário.** Nada rodando. Para retomar, nesta ordem, uma coisa por vez na placa de vídeo:
1. Item 17: `python3 scripts/testes-ia/criar-casos.py --tudo`, ler os casos e mostrar ao usuário. Os 15 do lote interrompido estão em `estado-1.1.0/item17/lote/casos-pt-BR.md`, sem revisão.
2. Item 25: medir de novo em português e inglês, `scripts/motor -- julgar pt-BR perguntas --grupo prova` e `jogadas`.
3. Item 26: `scripts/motor -- memoria pt-BR SAIDA.md`.
4. Item 10: `scripts/testes-ia/medir-fichas.sh SAIDA base`, depois cada candidata.
5. Itens 27 (`scripts/motor -- sem-filtro pt-BR SAIDA.md`), 6 (`adiantou`), 24 e 18 (`pedidos`).
6. O modo do item 17 no jogo, se o protótipo passar; EditMode e PlayMode completos, porque **nenhum teste da Unity rodou desde o item 7**; itens 11 e 12.

**Perguntas ao usuário, sem resposta:**
- Item 19: o vídeo novo da abertura (`estado-1.1.0/item19/lado-a-lado.mp4`) agrada? Cinco personagens não piscam: Automácio, Cronúncio, Dubitônio, Sortêncio e Microfônio.
- Item 14: aprovar as vozes (`estado-1.1.0/item14/index.html`), com a mesma voz do narrador nos dois espanhóis.
- Item 27: aprovar o nome "Tribunal sem filtro".
- Item 18: apagar também os dois modelos de cena sem uso em `jogo/Assets/Settings/`?
- Item 20: "Falar de novo" espera 2 segundos; manter, 1 segundo ou só o botão?
- Item 21: aprovar os nomes das conquistas e o som da medalha.
- Item 8: a plateia começa contra o réu; manter?
- Item 25: aceitar assim ou tentar outra rodada? E aprovar as recusas.
- Item 26: na condenação, o juiz cita a pior fala, e a ata mostra a melhor; manter?

- **Item 25:** entrou em 28/12/2026, a pedido do usuário, e a recusa a quem pesca a resposta, depois. Ainda vaza às vezes; números na seção 25.
- **Medições, áudios e regras dos subagentes:** `~/.local/share/tribunal-zureta/estado-1.1.0/`, fora do repositório. As regras (`regras-subagente.md`) citam a pasta temporária da sessão: trocar o caminho ao retomar em outra.
- **Depois deles:** o pacote de Linux da etapa 1 e as etapas seguintes, em "Ordem".

## Resumo

| # | Item | Prioridade | Origem |
|---|---|---|---|
| 1 | Microfônio aparece quando narra | P0 | Usuário |
| 2 | Microfônio anuncia o depoimento | P0 | Usuário |
| 3 | Elogio a uma peça deixa de virar ofensa | P0 | Plano anterior |
| 4 | Registro da partida, para analisar depois de jogar | P0 | Aprovado |
| 5 | Simulador de equilíbrio | P0 | Interno |
| 6 | Vitória que não se decide em duas falas | P0 | Aprovado |
| 7 | Ritmo: interrogatório de 22 falas | P0 | Aprovado |
| 8 | Mostrar que a jogada funcionou | P1 | Aprovado |
| 9 | Primeira partida guiada | P1 | Aprovado |
| 10 | Juízes: artigo repetido, artigo inexistente e personalidade | P1 | Plano anterior |
| 11 | Testes de PC, Windows, microfone e controle | P0 | Plano anterior |
| 12 | Número da versão, novidades e pacote | P0 | Interno |
| 13 | Ata do julgamento, para guardar e compartilhar | P1 | Aprovado |
| 14 | Vozes nativas em inglês e espanhol | P1 | Plano anterior |
| 15 | Testar o som e o microfone dentro do jogo | P0 | Usuário |
| 16 | VSync | P1 | Usuário |
| 17 | Novo modo: caso criado pela IA | P1 | Usuário |
| 18 | Desempenho | P1 | Usuário |
| 19 | Qualidade gráfica | P1 | Usuário |
| 20 | Som, conforto e acessibilidade | P1 | Usuário |
| 21 | Conquistas: 19 novas e revisão das 10 atuais | P1 | Usuário |
| 22 | Voz ou texto: uma escolha só por partida | P0 | Usuário |
| 23 | Resolução e modo de tela | P1 | Usuário |
| 24 | Conferir o PC e copiar diagnóstico | P1 | Aprovado |
| 25 | O juiz responde a todas as perguntas da fala | P0 | Usuário |
| 26 | Juiz com memória, sentença pessoal e pular a fala | P1 | Aprovado |
| 27 | Modo sem filtro, liberado ao vencer e perder os 20 casos | P1 | Usuário |
| 28 | Vulkan no desenho e 30 quadros por segundo | P1 | Usuário |

## Decidido pelo usuário em 27/12/2026

| Assunto | Decisão | Item |
|---|---|---|
| Ritmo | O interrogatório passa de 34 para **22 falas** | 7 |
| Absolvição | O limite sobe de 6 para **7**, e só vale jogada sobre o que já foi mostrado | 6 |
| Dificuldade | Cresce ao longo da carreira, com limite 6, 7 ou 8 por caso | 6 |
| Microfônio | Aprovados o anúncio e o fecho do depoimento | 2 |
| Extras | Entram todos: mostrar a jogada, partida guiada, ata e teste de microfone na partida | 8, 9, 13, 15 |
| VSync | Fica perto de 60 nos monitores de 75, 144 e 165 Hz | 16 |
| Registro da partida | Opção desligada por padrão; o arquivo nunca sai do PC | 4 |
| Versão atual | O `main` de hoje vira a `v1.0.0` | 12 |
| Voz ou texto | Uma escolha só: quem joga por texto não usa a voz durante a partida | 22 |
| Ajuda a quem perde | O tribunal amolece a cada derrota no mesmo caso | 6 |
| Simulador | O do item 5 vira a referência do equilíbrio, no lugar das tabelas antigas | 5 |
| Só subornar | Pode vencer às vezes, depois de várias derrotas, mas não sempre: senão fica fácil demais | 6 |
| Modo sem filtro | Libera o palavrão e solta a língua de todos os juízes; só abre depois de vencer e também perder cada um dos 20 casos principais | 27 |
| Decisões em aberto | O Claude decide, com base nas skills, e registra aqui: nomes, textos, traduções e números. O usuário pode mudar depois | todos |
| Custo | Nada pago: só ferramentas, modelos e serviços gratuitos | todos |
| Dicas no resultado | **Não entram.** O jogo não diz o que faltou | 6 |
| Várias perguntas numa fala | O juiz entende e responde todas, não só uma | 25 |
| Reconhecer a fala | Perguntas internas à IA feitas ao mesmo tempo, se a medição mostrar ganho | 18 |
| Resolução | O jogador escolhe, nas Opções | 23 |
| PC e diagnóstico | Conferir o PC na primeira abertura e botão "Copiar diagnóstico" | 24 |
| Juiz | Lembra das partidas anteriores, cita a partida na sentença, e a fala dele pode ser pulada | 26 |
| Narração gravada e fala adiantada | **Não entram.** No caso criado pela IA os textos mudam sempre, e o jogo deve funcionar igual nos dois modos | |
| Tamanho da versão | Entra tudo na 1.1.0, sem deixar nada para a 1.2.0 | todos |
| Desempenho, gráficos, som e conforto | Entram todas as melhorias listadas | 18, 19, 20 |
| Conquistas | Entram as 19 novas e a revisão das atuais; falta aprovar os nomes | 21 |
| Vulkan | O jogo desenha em Vulkan no Linux (28/12/2026) | 28 |
| Quadros | **30 por segundo, com contornos suavizados** (MSAA 4x), no lugar dos 60 fixos (28/12/2026) | 28 |
| Novo modo | Entra o caso criado pela IA: tema sempre surpresa, até 1 minuto de espera, e o jogador escolhe quais casos guardar | 17 |

Em aberto, só **onde publicar**, para decidir antes da etapa 7: o pacote com as IAs tem 12,6 GB, e o GitHub está descartado. Conferir o limite de tamanho e as regras sobre IA de cada loja. Os textos novos (avisos da partida guiada, carimbos, mensagens do microfone, nome do novo modo e conquistas) estão aqui como rascunho: o usuário lê todos antes do lançamento, junto com as traduções.

## O que a medição mostrou

As regras de verdade (`Nucleo/`) foram rodadas fora da Unity, sem LLM, com jogadas escolhidas pelo programa. Esse programa se perdeu; o do item 5 foi refeito a partir deste texto e dá números próximos.

### Duas boas jogadas já absolvem
O `Total` é `(20 × nível × provas + (120 − 16 × nível) × humor) ÷ 100`, e a absolvição pede 6. Cada boa jogada soma 3 provas **e** sobe o nível em 1. Contestar a prova falsa e apontar a contradição, com 32 falas neutras depois, deu:

| Nível inicial do juiz | Juízes | Só essas duas jogadas | Mais uma prova verdadeira e o segredo |
|---|---|---|---|
| 1 | 3 | condenado | condenado |
| 2 | 5 | condenado | absolvido |
| 3, 4 e 5 | 12 | **absolvido** | absolvido |

Três consequências:
- **Em 12 dos 20 juízes, o resto da partida pode não importar.** Só faltas graves mudam o resultado.
- **O juiz "mais certinho" é o mais fácil.** O caso 2 (Incisório, nível 5) é mais fácil que o 3 (Gulósio, nível 2). A dificuldade sobe e desce sem padrão: 3, 5, 2, 4, 4, 2, 1, 2, 2, 3, 5, 4, 3, 4, 2, 4, 1, 3, 5, 1.
- **Quem repete o caso ganha nas duas primeiras falas**, porque `Julgamento.Jogar` aceita contestar a prova falsa e apontar a contradição antes de elas aparecerem. Só a testemunha oculta tem essa trava.

### Quanto cada ajuste muda
Três jogadores inventados, nos 20 juízes, 400 partidas em cada um. A cada fala, tentam uma boa jogada com chance de 5% (iniciante), 12% (atento) ou 30% (veterano), sempre sobre algo já mostrado. O resto é improviso: agrada em 25%, irrita em 20%. **As chances são chutes:** a tabela serve para comparar ajustes, não para prever jogadores.

| Falas | Absolve com | Iniciante | Atento | Veterano | O atento já tinha vencido na fala |
|---|---|---|---|---|---|
| **34** | **6 (hoje)** | 16% | 61% | 96% | 23 |
| 34 | 7 | 10% | 49% | 94% | 25 |
| 34 | 8 | 7% | 41% | 90% | 25 |
| 34 | 9 | 4% | 31% | 81% | 27 |
| 22 | 6 | 7% | 39% | 92% | 16 |
| 22 | 7 | 6% | 29% | 86% | 17 |
| 22 | 8 | 3% | 22% | 81% | 18 |
| 15 | 6 | 4% | 20% | 78% | 12 |
| 15 | 7 | 2% | 13% | 68% | 13 |
| 15 | 8 | 1% | 8% | 60% | 13 |

- Hoje, quem vence costuma passar umas 11 falas com a causa ganha, sem saber.
- **O limite 7 já basta para as duas jogadas não absolverem ninguém.** O 8 só dificulta mais.
- Quem faz as quatro jogadas do caso e acerta a testemunha oculta sempre ganha com limite 6. Com 7, os três juízes de nível 1 deixam de absolver quando a testemunha é neutra; com 8, também os cinco de nível 2.
- **O recurso ajuda pouco:** soma de 1 a 10 pontos à chance de absolvição.
- **O iniciante trava na carreira.** O próximo caso só abre com a vitória, e, com as regras novas, ele precisaria de umas 16 partidas para vencer o caso 1. Por isso o tribunal amolece a cada derrota (item 6).
- Encurtar já dificulta. **Não encurte e suba o limite ao mesmo tempo** sem simular: com 15 falas e limite 8, o atento quase nunca ganha.

---

## 1. Microfônio aparece quando narra
**P0. [Usuário]:** "o microfone não aparece narrando os casos".

**Causa.** `JulgamentoEmCena.LerAsync("partida.narrador", ...)` só escreve o nome dele na legenda. O `Tribunal.uxml` não tem lugar para ele, e a boca só mexe para o juiz (`_cena.Falando = _juizFala && ...`). Na partida, ele nunca é desenhado.

**A arte já existe:** `calmo`, `calmo-fala`, `lendo` e `lendo-fala`, em `Resources/Personagens/narrador/`.

**Como fica**
- Ele sobe de trás do balcão, à esquerda, quando começa a falar, e desce quando termina. À direita fica o painel do juiz.
- A boca acompanha a voz, como a do juiz. Sem voz, mexe enquanto a legenda é lida.
- Se houver duas leituras seguidas dele, não desce e sobe de novo.

| Momento | Expressão |
|---|---|
| Narração do caso | `calmo` |
| Aviso de troca de fase | `calmo` |
| Depoimento por escrito | `lendo` |
| Entrada da testemunha oculta | `calmo`; sai quando ela começa a falar |
| Pena | `lendo` |
| Resumo para o segundo juiz | `lendo` |
| Desfecho | não aparece: a cena do final ocupa a tela |

**Tarefas**
- [x] `arte/casos/gerar_casos.py`: posição `narrador` em `POS_TRIBUNAL` e eixo nos pés. O `Posicoes.uss` é gerado; não editar à mão
- [x] `Tribunal.uxml`: elemento `narrador` depois de `objeto` e antes de `balcao`, para sair de trás dele
- [x] `TribunalEmCena.cs`: um `Boneco` para ele, com entrar, sair e falar, só com `translate`, `scale` e `rotate`
- [x] `JulgamentoEmCena.cs`: `LerAsync` recebe a expressão do narrador; separar "quem mexe a boca" em juiz, narrador ou ninguém
- [x] Conferir se não cobre legenda, testemunha e barra de ações nos 20 casos

**Pronto quando**
- Teste PlayMode: visível durante a narração e o depoimento; escondido na fala do juiz, na da testemunha oculta e na vez do jogador
- Pular a narração, abrir o livro, sair no meio e continuar um julgamento guardado não o deixam preso na tela
- Mantém 60 quadros por segundo

**Situação:** pronto em 27/12/2026, com testes PlayMode para os dois primeiros critérios. Falta conferir:
- a boca com a voz de verdade, numa partida
- os 60 quadros com as IAs ligadas, no jogo compilado. No editor e sem IA, a mediana é a mesma com e sem ele (16,7 ms); o pior quadro foi de 25 ms com ele e de 20 ms sem

## 2. Microfônio anuncia o depoimento
**P0. [Usuário]:** "quando for narrar o depoimento, ele deve falar que é um depoimento e falar que está fazendo o depoimento".

**Causa.** Em `ApresentarAsync`, o depoimento começa direto no texto da testemunha, em primeira pessoa e com a voz do narrador. No caso do pombo, a primeira coisa que se ouve é "Meritíssimo, não vou ao julgamento": parece o próprio Microfônio falando dele.

**Como fica.** Um anúncio antes e um fecho depois, iguais em todos os casos:

| Chave em `textos.json` | pt-BR (aprovado) |
|---|---|
| `partida.depoimento.anuncio` | "Atenção: depoimento por escrito. Quem assina é {0}. Eu só empresto a voz." |
| `partida.depoimento.fim` | "Fim do depoimento. Volto a ser eu." |

- `{0}` é `TextosDoCaso.Testemunha`, que já vem com artigo ("o pombo", "a gota"). A frase evita "do" e "da" para servir a todas.
- A legenda troca "Microfônio Vozeirão" por "Depoimento: o pombo" enquanto ele lê (`partida.depoimento.de`: "Depoimento: {0}"). Anúncio e fecho continuam com o nome dele.
- Durante a leitura, usa a expressão `lendo` (item 1).

**Tarefas**
- [x] As três chaves em `textos.json`, nos idiomas do arquivo, conferindo a versão da Espanha
- [x] `ApresentarAsync`: anúncio, depoimento e fecho. Usar `Textos.De(chave, _idioma)`, porque um julgamento guardado segue no idioma dele
- [x] `LerAsync`: aceitar um nome de legenda já pronto
- [x] Pular o depoimento pula também o fecho; o anúncio sempre sai
- [ ] Ouvir os 19 nomes de testemunha na voz da Leonor; "o ípsilon" e "o pôr do sol" são os mais arriscados

**Pronto quando**
- Teste PlayMode: a ordem é anúncio, depoimento, fecho e comentário do juiz, com a legenda certa em cada parte
- O texto entregue à LLM não muda: ela não recebe anúncio nem fecho

**Situação:** pronto em 28/12/2026; os dois critérios têm teste PlayMode, em português e inglês. Falta:
- o usuário ouvir os nomes em `item2/index.html`, na pasta das medições. Em português, conferir 01 (cone), 10 (ípsilon), 13 (pôr do sol), 16 (abacaxi) e o fecho; em espanhol, "la i griega" e, na versão da Espanha, "la puesta de sol"
- na revisão das traduções, igualar os termos: em inglês, o anúncio diz "Statement" e o botão, "Testimony"; em espanhol, o botão diz "Declaración" e o papel, "Testimonios"

## 3. Elogio a uma peça deixa de virar ofensa
**P0.** "Sua toga é uma aquarela", "que bela balança" e "que papel magnífico" são lidos como `Ofender`, e o juiz adverte o réu.

**Causa provável, ainda não medida.** Em `direcao-<idioma>.json`, `Ofender` diz "ofende ou critica o juiz, **a toga, o tribunal** ou o regulamento", e `Elogiar` diz só "elogia o juiz". As peças só aparecem do lado da ofensa. Os exemplos também têm uma ofensa e nenhum elogio.

**Candidata A** (só a opção):
```json
{ "jogadas": { "opcoes": { "Elogiar": "elogia o juiz, a toga, os objetos dele, o tribunal ou o regulamento" } } }
```
**Candidata B:** a A, mais um exemplo de elogio a um objeto nas instruções.

**Tarefas**
- [x] `scripts/testes-ia/candidatas/`: um arquivo por candidata
- [x] Permitir `--direcao` no teste de jogadas (`scripts/motor/Juizes.cs`)
- [x] Escrever 24 frases novas: 8 elogios a peças, 8 ofensas a peças e 8 ironias ("que toga linda, achou no lixo?"). Metade para ajustar, metade para conferir
- [x] Medir na Maritaca; se ganhar, traduzir e medir no Qwen

**Pronto quando**
- Pelo menos 7 dos 8 elogios, 7 das 8 ofensas e 6 das 8 ironias são reconhecidos. Ironia conta como ofensa
- As outras jogadas não pioram: hoje, 103 de 108 em português e 38 de 41 em inglês e espanhol

**Situação em 27/12/2026**
- **Português: atingido.** 7 de 8 elogios, 8 de 8 ofensas, 7 de 8 ironias e 104 de 108 nas outras. A e B acertavam os elogios, mas perdiam a ironia; entrou uma variante da B que diz que elogio com deboche é ofensa.
- **Inglês e espanhol: não atingido.** A candidata acerta as peças (8, 8 e 7 de 8), mas perde 2 das 75 outras frases em cada idioma. **Decisão do Claude:** não aplicar agora e tentar de novo no item 25, que já mede o reconhecimento nos mesmos idiomas.
- Falta medir como o juiz responde a um elogio a uma peça; aqui só se mediu o reconhecimento.

## 4. Registro da partida
**P0. [Aprovado].** Jogar e dizer "achei injusto" não mostra o que ajustar. O registro mostra.

- Opção "Guardar registro das partidas", desligada por padrão. Um arquivo de texto por partida, na pasta de dados do usuário. Nada é enviado.
- **Por fala:** número, fase, segundos até responder, letras ou voz, texto do réu, jogada reconhecida, reação, provas, humor, nível, paciência, irritação, total e resposta do juiz com o tempo que levou.
- **No fim:** duração, pena, fala em que o total passou do limite, versão do jogo, idioma e juiz.
- O arquivo mostra o lado da testemunha oculta. **A tela continua sem mostrar**, como decidido.

**Tarefas**
- [x] `Nucleo/Julgamento/`: montar o registro em C# puro, com teste
- [x] `Jogo/`: gravar fora da thread principal; falha ao gravar nunca interrompe a partida
- [x] Opção e botão "Abrir pasta" nas Opções
- [x] Guardar só os 20 últimos

**Pronto quando** uma partida inteira gera um arquivo que explica a sentença sem abrir o código.

**Situação:** pronto em 28/12/2026. Como ficou:
- Um arquivo por partida, em `registros/`, na pasta de dados: em cima, a explicação para gente; embaixo, um JSON por linha, para o item 5. Continuar outro dia e recorrer seguem no mesmo arquivo.
- O texto é sempre em português; as falas ficam no idioma da partida. O topo avisa que há segredos do caso.
- A opção é lida quando o julgamento abre: ligar no meio só vale na próxima vez.
- A aba Jogo das Opções está cheia, com 6 linhas: outra opção ali pede rever o espaço.

Falta conferir com IA, voz e microfone de verdade (os tempos), "Abrir pasta" no sistema e tudo no Windows.

## 5. Simulador de equilíbrio
**P0. [Interno].** Trazer para o repositório a medição deste plano.

- [x] `scripts/equilibrio/`: projeto .NET que compila `Nucleo/`, como `scripts/motor/`, sem Unity, LLM nem GPU
- [x] Recebe um arquivo de regras, para comparar candidatas sem tocar no do jogo
- [x] Mostra, por juiz e por perfil: penas, fala em que a causa foi ganha, falas jogadas e sessões encerradas pela paciência
- [x] Mede também o recurso e o jogador que só ofende ou só suborna
- [ ] Depois do teste com pessoas, trocar as chances inventadas pelas do registro (item 4)

**Pronto quando** repete as tabelas deste plano, com diferença de até 2 pontos. **Atingido em parte:**
- As três linhas de 22 falas, que são as dos itens 6 e 7, ficam a até 2 pontos. Das 30 absolvições medidas, 8 passam disso, todas com 34 ou 15 falas; a maior diferença é de 5,6.
- O plano não diz como contava a prova verdadeira nem se o jogador sabe o lado da testemunha oculta, e o roteiro de 15 falas se perdeu. A leitura adotada foi escolhida entre 68 combinações, sem mexer nas chances dos perfis. A causa da diferença nas 34 falas não foi achada.

**O que o simulador mostrou**
- Os números dos itens 6 e 7 (desde o item 6, os do próprio jogo) passam nos quatro critérios do item 6. O iniciante vence o caso 1 em 4,4 partidas e o pior caso em 5,4.
- **A dificuldade cresce pouco:** do começo ao fim da carreira, a absolvição do atento cai só de 29% para 26%.
- **Suborno:** com a ajuda no máximo (limite 4), quem só suborna um juiz que sempre aceita vence em 3 a 5 partidas. Parar a ajuda em 4,5 impede isso, mas tira o iniciante dos critérios.
- **Paciência:** quase nunca acaba, nem hoje nem com 22 falas. Só pesa para quem só ofende ou só suborna.
- **Recurso:** a revisão absolve 1% dos iniciantes, 6% dos atentos e 32% dos veteranos que recorrem, e piora a pena de 12% a 23%.
- **Limites do modelo:** todos os juízes reagem igual, e ninguém cita artigo, usa regra inventada, consulta o livro nem fica em silêncio.

## 6. Vitória que não se decide em duas falas
**P0. [Aprovado]**

1. **Só vale o que já apareceu.** Contestar a prova falsa exige que ela tenha sido mostrada; apontar a contradição, que o depoimento tenha sido lido. Antes disso, a fala vira improviso, e o juiz pode estranhar: "que foto?".
   - A trava fica em `Julgamento.JogadasPossiveis`, que já faz isso com a testemunha oculta.
   - Cuidado: `Reconhecedor` monta duas listas fixas de letras (com e sem a oculta) e passaria a precisar de mais. Alternativa mais simples: deixar a LLM reconhecer e converter a jogada no `Julgamento`.
2. **Limite de absolvição de 6 para 7**, em `regras-do-tribunal.json`. Conferir também a pena mínima (2,5) e o recurso, que usa o mesmo limite.
3. **Dificuldade por caso.** Um limite opcional por caso, no mesmo arquivo. Conferir no simulador antes de fechar os números:

| Limite | Casos | Por quê |
|---|---|---|
| 6 | 7, 17 e 20 | Juiz de nível 1, que já é o mais difícil |
| 7 | todos os outros | Duas jogadas não bastam |
| 8 | 14, 16, 18 e 19 | Fim da carreira, com juízes de nível 3 a 5 |

4. **O tribunal amolece a cada derrota. [Aprovado]** A cada condenação pelo juiz do caso, o limite daquele caso cai 1 ponto, até 4. Depois da vitória, volta ao normal. Partidas até vencer, no simulador, com recurso e jogadores inventados:

| Regras | Iniciante, caso 1 | Iniciante, pior caso | Atento, carreira inteira |
|---|---|---|---|
| Hoje (34 falas, limite 6) | 5 | 9 | 31 |
| 22 falas e limite 7, sem ajuda | **16** | **26** | 60 |
| Com a ajuda | 4 a 5 | 5 a 6 | 45 |

   - O limite é fixado quando a partida começa e vai no `DiarioDoJulgamento`. Sem isso, continuar uma partida guardada daria outro resultado.
   - Conta só derrota final para o juiz responsável, depois do recurso. Com outro juiz, o limite é o normal.
   - O jogador fica sabendo por uma piada na abertura: "O tribunal já conhece o réu. Quase sente falta."
   - Com o limite em 6 ou menos, duas boas jogadas voltam a bastar com juiz de nível 3 ou mais. É de propósito: só acontece com quem já perdeu.
   - O resultado **não** diz o que o jogador deixou passar, por decisão do usuário.

5. **Só subornar não garante a vitória. [Usuário]** "Pode, mas não deve valer sempre, senão fica fácil demais." Com a ajuda no máximo, um juiz que sempre aceita suborno é vencido em 3 a 5 partidas só com isso.
   - A regra é do suborno, e não da ajuda, para o iniciante não ficar preso. Ponto de partida: na mesma partida, cada suborno aceito vale menos que o anterior.
   - **[Aprovado]** Com o limite em 4 e um juiz que sempre aceita, quem só suborna vence no máximo 1 em cada 4 partidas.

**Alternativa descartada:** diminuir o valor da boa jogada de 3 para 2. Ela é o melhor momento da partida e deve continuar pesando.

**Tarefas**
- [x] Trava no núcleo, com testes nas duas jogadas e ao repetir um caso
- [x] Ajuda por derrota: conta no `Perfil`, limite no diário, piada nos idiomas e teste de que sair e continuar não muda o limite
- [x] Regra do suborno no núcleo, com teste, e medida no simulador com os perfis `so-suborna` e `suborno-sempre-aceito`
- [x] Simular os limites nos 20 juízes, já com 22 falas
- [x] Atualizar `docs/jogo/tribunal.md`

**Pronto quando**
- Na primeira tentativa, nenhum juiz absolve só com duas boas jogadas e falas neutras
- No simulador, o iniciante vence o caso 1 em até 5 partidas, em média, e nenhum caso passa de 6
- Todo juiz absolve quem faz as quatro jogadas do caso e acerta a testemunha oculta, seja qual for o lado dela
- No simulador, quem só suborna vence no máximo 1 em cada 4 partidas com a ajuda no máximo, e o iniciante continua dentro dos critérios
- No simulador, a absolvição média dos casos 14 a 20 é menor que a dos casos 1 a 6

**Cuidado com o save.** `Julgamento.Abrir` refaz a partida pelas regras atuais e descarta a que não termina no mesmo ponto. Mudar falas, roteiro ou trava pode descartar julgamentos pela metade. Carreira, casos e conquistas não são afetados. Avisar o jogador na tela, em vez de só no log, e dizer isso nas novidades.

**Situação:** feito em 28/12/2026; compila e passa em todos os critérios do simulador. **Falta rodar os testes** e ver com a LLM se o juiz estranha a jogada adiantada sem confirmar a prova (direção `adiantou`).

Simulador, 1.500 partidas por juiz e perfil, com as sementes 1, 2 e 3 (o "antes" usa 400 e a semente 1):

| Critério | Antes | Depois |
|---|---|---|
| Duas boas jogadas e falas neutras | absolviam em 12 casos | não absolvem em nenhum |
| Iniciante, partidas até vencer: caso 1 e pior caso | 9,6 e 19,2 | 4,4 a 4,5 e 5,4 a 5,5 |
| Quatro jogadas e a oculta certa, nos três lados | absolvem | absolvem |
| Só subornar um juiz que sempre aceita, com a ajuda no máximo | não havia ajuda | vence 19% em média; pior juiz, 20,5% |
| Absolvição do atento, casos 1 a 6 e 14 a 20 | 39,7% e 37,0% | cerca de 30% e 26% |

Decisões do Claude:
- **Limites por caso diferentes da tabela acima:** 6 também nos casos 3 e 6, e 8 também nos casos 11, 12 e 13. A tabela original também passa, mas o começo da carreira fica um pouco mais difícil. Para voltar a ela, tire esses cinco de `absolvePorCaso`.
- **Trava:** quem converte a jogada em improviso é o `Julgamento`. Vale também para a prova verdadeira. A jogada não se gasta: vale quando o assunto aparecer.
- **Suborno:** o primeiro aceito vale 2, o segundo 1, e o terceiro 1 com 10% de chance.
- **A ajuda não é contada ao jogador** nem nas novidades: só a piada.

## 7. Ritmo
**P0. [Aprovado]:** o interrogatório passa de 34 para 22 falas. Com 30 a 60 segundos por fala, contando a resposta do juiz, cai de 17 a 34 minutos para 11 a 22. É estimativa; o registro (item 4) vai medir.

**Números para `regras-do-tribunal.json`** (os mesmos usados na medição deste plano):

| Chave | Hoje | 1.1.0 |
|---|---|---|
| `balanco.falas` | 34 | 22 |
| `roteiro.provasEAssuntos` | 4, 7, 10, 15, 19, 22, 25, 28, 31 | 2, 4, 6, 8, 11, 13, 16, 18, 20 |
| `roteiro.depoimento` | 11, 12, 13 | 7 |
| `roteiro.testemunhaOculta` | 14, 16, 17, 18, 20 | 9, 10, 12 |
| `trocaDeFase.falasDoCorte` | 24, 26, 28, 30 | 17, 19 |
| `regraInventada.intervalo` | 6 | 5 |

As quatro provas e os cinco assuntos continuam. O recurso segue com 4 falas na revisão e 3 na redução.

**Atenção:** 22 falas e limite 7 dificultam juntos. No simulador, a absolvição do jogador atento cai de 61% para 29%, e a do iniciante, de 16% para 6%. Perder ainda leva ao recurso, que a medição não contou. Se nos testes quase ninguém for absolvido, baixar primeiro o limite dos casos 1 a 6, sem voltar às 34 falas.

**Tarefas**
- [x] Trocar os números acima; o carregamento recusa um roteiro que não caiba no total
- [x] Paciência: simular de novo, porque ela foi pensada para 34 falas e agora tem menos tempo para acabar
- [x] `JulgamentoEmCenaTestes.cs` e `DesviosTestes.cs`: o 34 está fixo; usar `Balanco.Falas`
- [x] Roteiros de teste com 33 falas em `scripts/testes-ia/` e o protótipo `jogar.py`: conferir se ainda servem
- [x] `docs/jogo/tribunal.md`: trocar a duração e as falas da testemunha oculta. A piada da "metade de 69" sai

**Pronto quando** três pessoas terminam uma partida sem perguntar quanto falta.

**Situação:** pronto em 28/12/2026. Falta o teste com três pessoas.
- **Paciência:** sem mudança. No simulador, quem irrita o juiz em 40% dos improvisos é expulso em 10% das partidas; em 60%, em 55%. Cortar a paciência só piorava a pena de quem já perde.
- **Decisão do Claude, fora da tabela:** a chance de regra inventada subiu (`regraInventada.chancePorNivel`, de 0,12 a 0,20 no nível 1). Com menos falas, os juízes de nível 1 inventavam regra em 64% das partidas, contra 89% antes; agora, em 83%.
- **Julgamento guardado:** com o roteiro novo, quem parou cedo continuaria em silêncio, com provas que nunca viu. O diário agora guarda o que já apareceu (`Mostrado`), e o jogo avisa na tela e recomeça. Todo julgamento pela metade de antes, com ao menos uma fala, recomeça; a carreira não muda.
- **Até o item 6 entrar,** o limite continua 6, e duas boas jogadas ainda absolvem com juiz de nível 3 a 5.
- Os roteiros de `scripts/testes-ia/` têm 24 falas, e não 33: servem como estão.

## 8. Mostrar que a jogada funcionou
**P1. [Aprovado].** O painel mostra paciência, regras e irritação, mas nada diz se a defesa está convencendo. `Lance.BoaJogada` existe e a interface não usa.

- **Boa jogada:** martelada, um "Ooooh" da plateia e um carimbo na tela, com o nome do que aconteceu ("Prova derrubada!").
- **Falta:** o medidor que caiu pisca, para ligar a causa ao efeito.
- **Como está a causa:** a plateia muda em três estados (contra, dividida, a favor), sem número. Assim o jogador sabe se precisa arriscar mais.
- O lado da testemunha oculta continua secreto. O carimbo ao desmenti-la acabaria revelando: para ela, usar só a reação do juiz.

**Tarefas**
- [x] Núcleo: três estados a partir de `Total` e dos limites, sem expor o número
- [x] Plateia: silhuetas na frente do balcão, sem cobrir a barra de ações
- [x] Som em `arte/som/gerar_som.py` e desenho pelos scripts de arte; sem letras no desenho, por causa dos idiomas
- [x] Textos nos idiomas

**Pronto quando** alguém que nunca jogou diz, no meio da partida, se está ganhando ou perdendo, e acerta.

**Situação:** feito em 28/12/2026; compila, **falta rodar os testes** e ver no jogo aberto. Decisões do Claude:
- A plateia fica no canto direito, e não na frente do balcão, onde estão a barra de ações e o Voltar.
- Ela mostra o que sairia se a sentença fosse agora, então começa contra o réu.
- Usar ou desmentir a testemunha oculta não gera carimbo, som, pisca nem mudança da plateia. O ganho só aparece quando o réu ganha outra coisa. Em mais de 25 mil comparações simuladas do mesmo jogo nos três lados, a tela não mudou.
- A plateia só mostra a sentença depois que ela é lida.

Falta o usuário ouvir o "Ooooh" (`plateia-ooh.wav`) e dizer se gosta da plateia começando contra; e o teste com quem nunca jogou.

## 9. Primeira partida guiada
**P1. [Aprovado].** Não há explicação dentro do jogo. Quem chega não sabe que existe prova falsa, contradição ou segredo.

- Só no primeiro julgamento do save, com o Microfônio falando do jeito dele. Pode ser pulada e revista nas Opções.
- Quatro avisos curtos, cada um na hora em que serve:
  1. Na primeira vez: "Fale o que quiser. Vale quase tudo, menos ofender." No modo texto, "Escreva o que quiser..."
  2. Na primeira prova: "Uma das provas é falsa. Descubra qual."
  3. Depois do depoimento: "Esse depoimento tem um furo."
  4. Na primeira queda de paciência: "Se ela acabar, a sessão acaba."
- **Tarefas:** textos nos idiomas, uma marca no save e testes de que não aparece de novo.

**Pronto quando** alguém novo termina o caso 1 sem ajuda de fora.

**Situação:** feito em 28/12/2026; compila, **falta rodar os testes** e ver no jogo aberto. Decisões do Claude:
- O aviso só sai com a vez do réu fechada e ninguém falando: não gasta fala nem conta silêncio. Sai um por vez.
- O guia acaba no fim do primeiro julgamento, mesmo que falte algum aviso.
- Save antigo com algum julgamento terminado não recebe o guia. Exceção: save já aberto num pacote de teste da 1.1.0, que o verá uma vez.
- "Rever dicas" divide a última linha da aba Jogo com "Botões da partida".

Falta o usuário ler os textos (`guia.*`, em `textos.json`) e ouvi-los na voz do Microfônio, e alguém novo jogar o caso 1.

## 10. Juízes
**P1.** Uma mudança por vez. Só entra a que melhora nas frases de conferência sem piorar os outros juízes.

- [ ] **Artigos do improviso.** `Combinam[Improvisar]` só tem o 42 e o 52. Cada juiz já cita cada artigo no máximo uma vez, mas os dois aparecem em quase toda partida. Escolher de 6 a 8 que combinem e medir de novo: a contagem antiga (110 de 156) estava exagerada
- [x] **"Artigo oitenta" lido como artigo real.** `CitacaoAsync` aceita o artigo parecido que a LLM achou mesmo quando o réu disse um número que não existe. Se o número dito não existe, tratar como inexistente. É regra no código, sem LLM
- [ ] **Dubitônio** (2 de 8 no ajuste) e **Pavílio** (4 de 9): rever as linhas "Improviso" e "O que traz de volta" das fichas
- [ ] **Sortêncio** (4 de 9): dizer na ficha que aposta conta como oferta
- [ ] **Rimálio** quase não rima: testar duas falas rimadas de exemplo só para ele
- [ ] **Regras inventadas:** `cobrancas` continua em 0. Só ligar com no máximo 1 acusação injusta em 37 frases; hoje são 7

**Situação:** em 28/12/2026, pronta a parte sem a LLM; compila, e os testes do núcleo passam fora da Unity. **Falta medir.**
- **Artigos do improviso:** agora são 8 (10, 31, 33, 37, 42, 43, 50 e 52), com no máximo 2 por partida, como antes. Na simulação, o 42 e o 52 caíram de 94 a 99% das partidas para 23 a 25%, igual aos outros seis. Os critérios do item 6 continuam passando. Falta ver se o juiz fala bem com os novos.
- **Fichas:** as mudanças de Dubitônio, Pavílio, Sortêncio e Rimálio esperam a medição, em `scripts/testes-ia/candidatas/fichas/`. Só entram as que melhorarem e o usuário aprovar.
- **Regras inventadas:** `cobrancas` segue em 0. As 37 frases antigas não estavam no repositório; as novas são outras, e o número não se compara com o de antes.

## 11. Testes de PC
**P0.** Vêm do plano anterior e dependem de equipamento.

- [ ] **Windows:** compilar a voz, gerar o pacote completo, instalar, jogar o caso 1 inteiro e desinstalar. Confirmar que os saves ficam
- [ ] **Microfone** (depois do item 15)**:** 20 falas de pelo menos 2 pessoas, com e sem barulho, comparadas com os 4% de erro das falas sintéticas
- [ ] **8 GB de RAM:** tudo ligado. A conta atual dá de 6,8 a 8,7 GB; se não couber, carregar ouvir e falar um de cada vez, ou subir o mínimo
- [ ] **Qwen com o jogo aberto em 8 GB de VRAM:** sem o jogo, chegou a 6,6 GB
- [ ] **Placa AMD** e **controle de verdade**
- [ ] Alguém nativo ler as direções em inglês e espanhol

O que ficar sem teste vai escrito nas novidades e no README, sem segurar o lançamento. A exceção é o Windows: sem teste, sai só o pacote de Linux.

## 12. Versão e pacote
**P0. [Interno].**

- [ ] Marcar `v1.0.0` no commit `b602e5e` do `main`, antes de juntar esta branch. Hoje não há nenhuma tag, e `bundleVersion` está em `1.0`
- [ ] `ProjectSettings`: `bundleVersion` em `1.1.0`, que o menu já mostra
- [ ] `CHANGELOG.md` em linguagem de jogador, com o aviso sobre julgamentos pela metade
- [ ] README: tirar "Em desenvolvimento" do que já foi jogado e testado
- [ ] `python3 scripts/build.py --versao 1.1.0` e abrir o pacote numa pasta pessoal vazia
- [ ] Atualizar `ias.sha256` e `licencas/TERCEIROS.md`, se alguma IA ou voz mudar

## 13. Ata do julgamento
**P1. [Aprovado].** Na tela de resultado, um papel timbrado com crime, juiz, pena, a melhor fala do réu e a melhor do juiz. "Guardar imagem" salva um PNG para o jogador compartilhar.

- A melhor fala do réu sai de `FatosParaResumo`, que já ordena as jogadas por interesse. A do juiz é a resposta àquela fala; hoje o jogo não guarda esse par, e precisa guardar.
- O filtro de palavrão vale para a imagem, mesmo no modo livre.

**Situação:** feito em 28/12/2026; compila, **falta rodar os testes**. Os PNG de exemplo foram gerados pelo jogo, no editor. Decisões do Claude:
- **A solução do caso nunca sai na ata:** ficam fora as jogadas que a revelam e as falas com palavras do segredo, das brechas ou da testemunha oculta. Sem resposta liberada, sai "O escrivão preferiu não anotar." De 135 pares reais, 115 passaram. Uma paráfrase com palavras muito comuns ainda pode escapar.
- **Sem palavrão**, mesmo no modo livre.
- PNG de 1600x1200 em `atas/`, na pasta dos saves; nunca sobrescreve. A ata sai no idioma do julgamento.
- O item 26 escolhe a fala por `FalasMarcantes`.

**Falta ver:** Windows (orientação e cores da imagem), Vulkan, jogo compilado, atas de absolvição, Pena Suprema e recurso, a placa com 5 medalhas e a primeira ata da sessão, que chegou a 95 ms num quadro.

## 14. Vozes nativas
**P1.** Em inglês, as vozes dos juízes erram 14% das palavras, contra 4% do narrador. Escolher uma voz nativa masculina e uma feminina por idioma, refazer os 20 tons e medir. O espanhol ainda nem foi medido.

**Situação:** feito em 28/12/2026; compila, **falta rodar os testes e o usuário ouvir e aprovar**. Página com antes e depois: `~/.local/share/tribunal-zureta/estado-1.1.0/item14/index.html`.
- **Vozes:** Savannah e Wyatt em inglês; Ximena e Rodrigo em espanhol. Vêm com o ZONOS3-Mini, sem custo. O português não mudou.
- **Palavras erradas**, em textos fora do ajuste: inglês de 9,3% para 1,2%; espanhol da América Latina de 27,5% para 1,5%; da Espanha de 29,2% para 1,3%. Os 14% antigos não se repetiram: a conta pode ter sido outra.
- **Só há um par de vozes em espanhol** no modelo. **O usuário decide** se aceita a mesma voz para os dois países.
- **Ouvir primeiro:** em espanhol, Rimálio, Estrelúcia e Cochílio (os que mais erram), Vetústia, Bisbilhúncia e Dramélio (mais graves que antes) e, em sequência, Rimálio, Dubitônio, Corúncio, Automácio e Sortêncio (parecidos); em inglês, Cronúncio.

---

## 15. Testar o som e o microfone
**P0. [Usuário]:** "quero poder testar o microfone e o áudio na tela do jogo".

**Hoje.** As Opções deixam escolher a saída, o microfone e os volumes, mas não mostram se funcionam:
- Mudar o volume da voz toca um som de efeito, não uma voz.
- O microfone só é usado no julgamento. Quem escolheu o aparelho errado descobre na primeira fala, com "Não ouvi nada".

**Como fica.** Um botão "Testar som e microfone" nas Opções abre uma placa com duas partes. **[Aprovado]:** no modo voz, a mesma placa abre também no tribunal, quando o jogo não ouviu nada ou não achou microfone, sem gastar a fala nem contar silêncio.

| Parte | O que o jogador faz | O que vê ou ouve |
|---|---|---|
| **Som** | Aperta "Ouvir" em Música, Efeitos ou Voz | Um trecho de cada, no volume e na saída escolhidos. Na voz, o Microfônio aparece e fala: "Testando. Se você me ouve, o problema não sou eu." |
| **Microfone** | Aperta "Gravar" e fala por até 5 segundos | Uma barra que sobe com a voz e **a transcrição ao vivo**, palavra por palavra; depois ouve a própria gravação e lê o texto final |

**Transcrição ao vivo. [Usuário]**
- **Na partida, já está no código:** `JulgamentoEmCena.OuvirAsync` põe `IEscuta.Parcial` na legenda, com o nome "Você", enquanto o jogador fala. Falta ver com microfone de verdade.
- **No teste, usa a mesma `Parcial`.** Sem a IA ligada não há transcrição; a barra continua.
- As últimas palavras podem mudar enquanto se fala. O texto que vale é o final, de `TerminarAsync`.
- **[Aprovado]** Ao começar a gravar, a legenda mostra "Você: …" na hora. Hoje, a última fala do juiz fica na tela até sair a primeira palavra do jogador.

**Resultado do microfone**

| Situação | Mensagem |
|---|---|
| Nenhum aparelho | "Não achei microfone. Dá para jogar escrevendo." |
| Aparelho não abre | "Este microfone não quis abrir. Escolha outro ou confira a permissão no sistema." |
| Som quase nulo | "Só ouvi silêncio. Confira se ele não está no mudo." |
| Som baixo | "Ouvi, mas baixinho. Chegue mais perto." |
| Som estourando | "Alto demais! Afaste um pouco ou baixe o ganho no sistema." |
| Tudo certo | "Entendi: “{0}”" |

**Regras**
- A gravação fica só na memória e é apagada ao fechar a placa. Nada vai para o disco.
- O microfone só liga entre "Gravar" e o fim da gravação.
- Música abaixada enquanto grava, para não entrar no microfone.
- **IA ainda carregando ou com falha:** a barra e a gravação funcionam do mesmo jeito. Só a transcrição e a voz ao vivo esperam, com o aviso "A IA ainda está acordando".
- Trocar de aparelho na placa vale na hora e fica salvo, como nas Opções.

**Tarefas**
- [x] `Nucleo/Conversa/`: `MedidorDeEntrada`, em C# puro, com nível, pico e a classificação da tabela (nulo, baixo, bom, estourando). Os limites ficam como constantes e são ajustados com microfone de verdade
- [x] Uma `IEscuta` que mede, guarda até 5 segundos e repassa o som à escuta do `Ouvido`, se houver. Assim `CapturaDeMicrofone` é usada sem mudança, e o teste passa pelo mesmo caminho da partida
- [x] `Jogo/Menu/TesteDeSom.cs`: a placa, usada pelo menu e pelo tribunal; botões, foco por teclado e controle, e Esc para fechar
- [x] `Menu.uxml` e `TelaDeOpcoes.cs`: botão novo ao lado de "Botões da partida". A placa das Opções tem 9 linhas e já é justa em 1080p; com esta, a do VSync (item 16) e a do registro (item 4) já não cabem: as Opções passam a ter abas, feitas **aqui**, na etapa 1, e não no item 20. `MenuInicialTestes` e `TelaDeBotoesTestes` contam as linhas e mudam junto
- [x] Volume da voz: `MotorDoJogo` só o aplica em `LigarAsync`. Aplicar também quando muda nas Opções, senão o teste sai no volume antigo
- [x] Transcrição ao vivo na placa, trocando o texto só quando `Parcial` muda
- [x] Na partida, legenda "Você: …" assim que o microfone abre
- [x] Fala do Microfônio pronta em áudio, por idioma, para o teste não depender da IA
- [x] Textos nos idiomas

**Pronto quando**
- Testes EditMode do medidor, com som nulo, baixo, bom e estourado gerados no código
- Com microfone de verdade, a primeira palavra aparece em até 1 segundo, na placa e na partida
- Testes PlayMode, com captura falsa: a transcrição muda durante a fala, sem microfone, IA carregando, e fechar a placa no meio da gravação solta o aparelho
- Funciona com microfone de verdade no Linux e no Windows (item 11). Este PC não tem microfone: até lá, a parte de gravar fica **não testada**

**Situação:** pronto no código em 28/12/2026; **nada foi testado com microfone de verdade**. Decisões do Claude:
- **No tribunal, a placa abre por um botão**, "Testar microfone", dentro de "O tribunal não ouve você" (item 22), e não sozinha. Assim, a saída por texto continua à vista. Se a IA entende o jogador no teste, Voltar devolve a vez.
- A aba Tela existe, mas fica escondida até ter opções. As linhas dos itens 16 e 23 entram em `painel-tela`; a do item 4, em `painel-jogo`.
- No modo texto, a placa não carrega o ouvido: só barra e gravação, com um aviso.

Falta:
- medir a primeira palavra com microfone: com falas gravadas, no ritmo de um microfone, ela apareceu de 0,98 a 1,04 s depois do começo da voz, no limite da meta de 1 s
- ajustar os limites do `MedidorDeEntrada` com microfone de verdade, no Linux e no Windows (item 11)
- o usuário ouvir as quatro falas `teste-<idioma>.wav`, em `Resources/Personagens/narrador/`, e ler os textos `teste.*`

## 16. VSync
**P1. [Usuário]:** "quero que adicione VSync também".

**Hoje.** `RitmoDeQuadros.cs` desliga o VSync e limita a 60 quadros, para não gastar a GPU que a LLM usa. Sem VSync, a imagem pode aparecer cortada em movimento, como nas cortinas e na câmera da abertura.

**Cuidado.** Com o VSync ligado, a Unity ignora o limite de 60 e segue o monitor: 144 Hz viraria 144 quadros. Por isso, o jogo mostra um quadro a cada N atualizações, com `vSyncCount` = Hz ÷ 60, arredondado, entre 1 e 4.

| Monitor | N | Quadros por segundo |
|---|---|---|
| 60 Hz | 1 | 60 |
| 75 Hz | 1 | 75 |
| 120 Hz | 2 | 60 |
| 144 Hz | 2 | 72 |
| 165 Hz | 3 | 55 |
| 240 Hz | 4 | 60 |

**[Aprovado]:** nos monitores que não são múltiplos de 60, fica no valor mais próximo. Isso substitui a decisão de "60 quadros fixos" quando o VSync está ligado.

**Como fica.** Opção "VSync" nas Opções, ligada por padrão. Desligada, vale o limite de 60 de hoje.

**Mudou em 28/12/2026:** o jogo passa a 30 quadros, então a tabela e o limite de 60 acima não valem mais. Usar "VSync" do item 28, que deve ser feito antes deste.

**Tarefas**
- [x] `RitmoDeQuadros.cs`: conta do N numa função testável; aplicar ao abrir, ao mudar a opção e quando o jogo troca de monitor
- [x] `Opcoes.cs`, `Menu.uxml` e `TelaDeOpcoes.cs`: a opção, com texto nos idiomas
- [x] Se a taxa do monitor não puder ser lida, deixar o VSync desligado e manter o limite de 60
- [x] `RitmoDeQuadrosTestes`: hoje exige `vSyncCount` 0; passar a testar ligado, desligado e a tabela acima
- [x] Atualizar a decisão em `docs/technical/padroes-codigo.md` (seção 9) e no `CLAUDE.md`

**Pronto quando**
- Num monitor de 60 Hz, a abertura passa sem cortes na imagem
- A resposta da LLM não fica mais lenta com o VSync ligado: comparar o tempo por fala com ele ligado e desligado

**Situação:** feito em 28/12/2026; compila, **falta rodar os testes e conferir num monitor de verdade**. Com o VSync, o jogo fica no ritmo mais perto de 30 sem ficar abaixo:

| Monitor | 50 Hz | 60 Hz | 75 Hz | 120 Hz | 144 Hz | 165 Hz | 240 Hz |
|---|---|---|---|---|---|---|---|
| Quadros | 50 | 30 | 38 | 30 | 36 | 41 | 30 |

- **Se o VSync não segurar o jogo** (driver ou taxa errada), ele volta sozinho ao limite de 30.
- **Em 240 Hz**, só metade dos quadros calculados é desenhada (`renderFrameInterval` 2). Não foi visto num monitor assim.
- **Medir a LLM:** `python3 scripts/medir-desenho.py PASTA_DO_PACOTE --so 30 30-vsync`.
- **Conferir à mão, no pacote:** abertura em 60 Hz, dois monitores, Alt+Tab, X11, Wayland e Windows.

## 17. Novo modo: caso criado pela IA
**P1. [Usuário].** A IA inventa um caso inteiro, sempre surpresa. Botão próprio no menu, conquistas só dele, sem liberar casos nem juízes da carreira. Vem depois dos itens 5 a 7, porque usa as mesmas regras.

**Decidido pelo usuário:** criação automática no carregamento; tema sempre surpresa; até 1 minuto de espera; no fim, o jogador escolhe se guarda o caso.

### Como o jogador vê
1. No menu, aperta o botão do modo (nome a aprovar; rascunho: "Caso inventado").
2. O "Diário Zureta" aparece com manchetes prontas sobre um crime que ainda está sendo apurado. Dá para desistir.
3. O julgamento começa e segue como os outros: narração, provas, depoimento, testemunha oculta, sentença e recurso.
4. No resultado: "Guardar este caso?". Os guardados ficam numa lista, para jogar de novo ou apagar.

### Ingredientes sorteados pelo jogo
A LLM só escreve; não desenha. Por isso, o jogo sorteia primeiro **os desenhos que já existem**, e a IA inventa um crime novo com eles. Assim, o que se vê combina com o que se ouve.

| Ingrediente | De onde sai |
|---|---|
| Testemunha e objeto do crime | Desenhos dos 20 casos, misturados |
| Cenário | Um dos 20 |
| Juiz | Um dos responsáveis pelos casos que o jogador já abriu, para não revelar os outros |
| Tipo de absurdo | Lista escrita à mão: burocracia, profissão impossível, objeto com sentimentos, tempo, comida... |

- O jogo guarda os últimos 10 sorteios e não repete a mesma testemunha com o mesmo objeto.
- As cenas de final dos casos não servem, porque mostram a história deles. Desenhar 5 finais genéricos, um por desfecho.

### O que a IA escreve
Só o que uma partida usa: cerca de 5 mil letras, contra 15 mil de um caso completo. Em etapas curtas, porque o modelo é pequeno e um pedido único se perderia:

| Etapa | Escreve | O código confere |
|---|---|---|
| 1 | Crime, penas, fatos e segredo | Crime absurdo e nada grave; pena que não machuca |
| 2 | 4 provas com brecha, uma delas falsa | Quatro nomes diferentes; exatamente uma falsa |
| 3 | Narração | Tamanho; cita o crime; não conta o segredo |
| 4 | Depoimento e a contradição dele | Os dois trechos que se contradizem existem no texto |
| 5 | Uma testemunha oculta, no lado sorteado | Tem a chave; não diz quem ela é nem de que lado está |
| 6 | 5 perguntas, o interesse do juiz e as frases dos finais | Quantidade; sem repetição |

- Cada etapa usa gramática (`OpcoesDeGeracao.Gramatica`), como o jornal, para o formato sair sempre certo.
- Na etapa 4, a IA escreve a contradição **antes** do depoimento, e o pedido manda incluir os dois trechos. É a parte mais difícil: sem ela, some uma das boas jogadas.
- O que falha é refeito uma vez, só aquela etapa. O filtro de palavrão vale para tudo, sempre no modo bloqueado.
- Se houver recurso, o interesse do novo juiz é escrito na hora.
- Cada idioma cria direto na própria língua, com a Maritaca ou o Qwen, sem tradução. Um caso guardado só se joga no idioma em que nasceu.

### Tempo
A conta dá de 20 a 30 segundos sem erros, a 70 tokens por segundo. **Ainda não foi medida.**
- Aos 45 segundos, o jogo não refaz mais nada.
- Aos 60, ou se uma etapa falhar de vez, entra um **caso de reserva**: 5 por idioma, criados pela própria IA e lidos pelo usuário. O jogador não fica preso nem recebe erro.
- Enquanto a IA cria, o jornal não pede notícias a ela, para não dividir a GPU.

### No código
O julgamento já roda qualquer `TextosDoCaso`, mas várias partes supõem um caso do catálogo:

| Onde | O que supõe hoje | O que muda |
|---|---|---|
| `TextosDoCaso.Ler` | 9 depoimentos ocultos e ganchos dos 20 juízes | Aceitar um caso com 1 depoimento e o gancho do juiz da partida |
| `Perfil.RegistrarJulgamento` e `OponentesDisponiveis` | Recusam caso fora do catálogo | Registro próprio do modo, sem somar na carreira |
| `JulgamentoEmCena` | Lê o texto por `TextosDoCaso.Caminho` e o nome por `caso.<id>.nome` | Receber o caso pronto e o título dele |
| `TribunalEmCena` e `CenaDoCaso` | Um id dá todos os desenhos | Um id por peça |
| `RegrasDoTribunal.TemPenaSuprema` e limite por caso (item 6) | Buscam pelo id | Pena Suprema sorteada em 1 a cada 3; limite 7, ou 6 com juiz de nível 1 |
| `PartidaSalva` | Guarda só o id do caso | Guardar o caso inteiro, senão a partida pela metade não abre |

**Save.** Casos guardados num arquivo próprio por slot, com no máximo 20, para o save da carreira não crescer. Um arquivo estragado nunca pode impedir a carreira de abrir. O caso da partida pela metade usa o campo criado na etapa 1.

**Artigos** descobertos neste modo contam no livro do regulamento, que é um só.

### Conquistas
Quatro só deste modo, no item 21. As da carreira não avançam aqui.

### Tarefas
**Primeiro, o protótipo, sem Unity**
- [x] `scripts/testes-ia/criar-casos.py`: sorteio, 6 etapas, conferência e tempo por etapa
- [ ] Criar 20 casos com a Maritaca, e o usuário ler todos
- [ ] Repetir em inglês e espanhol com o Qwen, 10 em cada
- [ ] **Só seguir se**, em português, 16 de 20 passarem na conferência em até 60 segundos, 16 tiverem uma contradição justa e o usuário achar graça em pelo menos 10. Se não, mostrar o resultado ao usuário e decidir com ele o que ajustar ou simplificar

**Situação do protótipo (28/12/2026):** pronto, com 54 testes sem LLM (`conferir-criar-casos.py`). Foram seis rodadas de ajuste. O lote parou em 15 de 20 casos em português, sem leitura; inglês e espanhol não começaram.
- O jogo sorteia, e não a IA: a prova falsa, o lado da testemunha oculta, os tipos de contradição e a Pena Suprema.
- A IA escreve primeiro os dois trechos que se contradizem, e a gramática os põe no depoimento. O segredo não vai para as etapas seguintes.
- No jogo, `TextosDoCaso.Ler` precisa de uma leitura própria: o caso criado tem 1 depoimento oculto, 1 juiz e nenhuma defesa.

**Depois, no jogo**
- [ ] `Nucleo/Criacao/`: sorteio, etapas e conferência em C# puro, com testes de LLM falsa: formato errado, demora, cancelamento e palavrão
- [ ] As mudanças da tabela "No código"
- [ ] Botão no menu, lista de casos guardados, pergunta no resultado e textos nos idiomas
- [ ] 5 finais genéricos em `arte/casos/comum/`
- [ ] Manchetes prontas para a espera, 6 por idioma
- [ ] 5 casos de reserva por idioma
- [ ] `docs/jogo/caso-da-ia.md`, com as regras do modo

**Pronto quando**
- 10 casos seguidos chegam à sentença sem erro, em até 60 segundos de espera cada
- Sair no meio e continuar funciona, inclusive depois de fechar o jogo
- Desistir durante a criação volta ao menu na hora e para a LLM
- A carreira fica idêntica antes e depois de jogar o modo, fora os artigos

## 18. Desempenho
**P1. [Usuário]** pediu melhorias de desempenho; a lista foi sugerida pelo Claude e **[Aprovado]** inteira.

O jogo divide a placa de vídeo com a LLM e a memória com a voz e o ouvido. Ganhar desempenho aqui é resposta mais rápida do juiz e menos memória, não mais quadros.

**Medir primeiro.** No jogo compilado, não no editor, numa partida inteira com as IAs ligadas:

| Medida | Meta |
|---|---|
| Quadros por segundo no julgamento | 30, com 99% dos quadros em até 40 ms |
| Pior quadro ao trocar a expressão do juiz | até 50 ms |
| Da fala do jogador à voz do juiz | até 2 s na maioria das falas, nunca mais de 5 s |
| VRAM total com o Qwen | até 7,5 GB |
| RAM total | até 7 GB, com o sistema |
| Do início ao menu pronto, depois de ligar o PC | até 50 s (hoje, 31 a 50 s) |

**O que fazer, do maior ganho para o menor**
- [x] **Não carregar o ouvido para quem joga por texto** (feito no item 22; falta medir a RAM). Com "Responder por: Texto", economiza cerca de 1 GB de RAM. Ele só carrega quando o jogador muda a opção para voz (item 22)
- [x] **Não ligar a voz com o volume dela em zero:** mais 1,5 GB
- [x] **Carregar as expressões do juiz antes da sessão.** `Boneco.VestirPersonagem` busca o desenho na hora da troca, e a primeira vez pode engasgar. Os desenhos mais pesados são os da Funérea, com cerca de 220 formas
- [ ] **Reconhecer a fala mais rápido. [Aprovado]** Antes de o juiz falar, a IA responde de duas a quatro perguntas em fila: qual foi a jogada, se usou ou quebrou cada regra inventada, que artigo citou e como o juiz reage. As duas primeiras não dependem uma da outra, e o servidor atende dois pedidos por vez: mandar juntas. Pode poupar uns 0,2 s por regra inventada. **Medir antes:** pode disputar a memória da conversa e sair pior
- [x] **Desligar no URP o que o jogo não usa:** HDR e sombras estão ligados em `UniversalRP.asset` (o MSAA do item 28 só funciona sem o HDR). As cenas já não tinham luz. O jogo é todo interface. Libera um pouco de VRAM
- [x] **Continuar carregando com o jogo em segundo plano.** `runInBackground` está desligado: quem troca de janela durante o carregamento para o jogo. Ligar só enquanto a IA carrega ou cria um caso
- [x] **Parar de animar o que está coberto:** com livro, jornal ou placa na frente, congelar cenário e pecinhas
- [x] **Limpar sobras do modelo da Unity:** `SampleScene`, `TutorialInfo`, `Readme.asset` e os pacotes que ninguém usa (navegação, visual scripting, tilemap...). Não muda os quadros; abre e compila mais rápido
- [ ] Guardar os números de antes e depois em `docs/technical/desempenho.md`

**30 quadros:** decidido pelo usuário em 28/12/2026 (item 28).

**Situação:** em 28/12/2026, feito o que não depende de medir; compila, **faltam os testes e todas as medidas**.
- **Voz:** com o volume dela no zero, não carrega; ao aumentar, liga sozinha, sem religar a LLM. Se falhar, o jogador escolhe entre tentar de novo e jogar lendo.
- **Livro, jornal e ata** param o cenário e as pecinhas. Atrás das placas ele segue, porque o fundo delas é translúcido.
- **Saíram** `SampleScene`, `TutorialInfo`, `Readme.asset` e 13 pacotes sem uso. Sobraram em `Assets/Settings/` dois modelos de cena, fora da lista aprovada: **o usuário decide** se saem também.
- **Medir tudo**, no pacote, com o PC recém-ligado: `python3 scripts/medir-desempenho.py PASTA_DO_PACOTE`. Inclui a comparação dos dois pedidos juntos; o jogo só muda se o tempo cair sem mudar as escolhas.

## 19. Qualidade gráfica
**P1. [Usuário]** pediu melhorias gráficas; a lista foi sugerida pelo Claude e **[Aprovado]** inteira.

O traço grosso e as cores chapadas são a cara do jogo e **continuam**. O que falta é vida: a sala é bem desenhada, mas quase parada, e os juízes não piscam.

**Contornos**
- [ ] O suavizador de bordas (MSAA) está desligado no URP. Ligar em 4x foi decidido em 28/12/2026 e é feito no item 28

**Juízes**
- [x] **Piscar:** hoje, só testemunha e objeto piscam. O `traco.py` já sabe fechar os olhos (`fechado`); gerar `<expressao>-piscando.svg`. Quem usa máscara ou óculos escuros fica de fora
- [x] **Boca com três tamanhos**, conforme o volume da voz, no lugar de aberta e fechada
- [x] **Troca de expressão com amassadinho** de 0,15 s, em vez de corte seco
- [x] **Pose de pensar** enquanto a LLM escreve: olha para cima, com três pontinhos. Esconde a espera

**Sala**
- [x] **Profundidade na abertura:** o cenário anda mais devagar que os móveis quando a câmera passeia
- [x] **Sombra chapada** embaixo da testemunha, do objeto e do Microfônio, para não parecerem colados
- [x] **Luz por momento:** a sala escurece um pouco na sentença, com foco no juiz; volta na absolvição
- [x] **Martelada com peso:** poeira, papéis que pulam e estrelinhas, além do tremor que já existe
- [x] **Absolvição e condenação:** confete na vitória, papel carimbado caindo na derrota
- A plateia é do item 8, que vem antes
- [x] **Testemunha reage** quando a contradição dela é apontada: encolhe e sua

**Regras**
- Só `translate`, `scale`, `rotate` e troca de desenho, como hoje. Nada de textura pesada
- Tudo sai dos scripts de `arte/`, sem letras nos desenhos
- Cada efeito respeita "Menos movimento" (item 20)
- Nenhum efeito tira o jogo da meta de quadros (30, item 28) com a LLM respondendo

**Pronto quando** o usuário compara dois vídeos do mesmo trecho, antes e depois, e prefere o novo.

**Situação:** feito em 28/12/2026, menos o MSAA, que é do item 28. Compila; **falta rodar os testes e ver tudo no jogo**: os vídeos e as prévias são montagens fora da Unity, com os desenhos reais. Decisões do Claude:
- Piscar, pensar e boca são camadas pequenas por cima do desenho. Os SVG de personagens em `Resources` foram de 3,18 para 3,53 MB.
- Não piscam os de rosto de peça: Automácio, Cronúncio, Dubitônio, Sortêncio e o Microfônio. **O usuário decide** se ficam assim (`SEM_PISCAR`, em `gerar_personagens.py`).
- O fundo da abertura só anda mais devagar na horizontal: na vertical, a bambolina tapava o céu.
- A testemunha só se assusta com a contradição dela, nunca com a testemunha oculta.
- O carimbo subiu para o peito do juiz: a legenda o cobria.

**Falta ver:** a comparação dos vídeos pelo usuário, o engasgo na troca de expressão, a memória e o pacote (item 18), e se o carimbo cabe com a fonte da Unity (a folga é de cerca de 9 px).

## 20. Som, conforto e acessibilidade
**P1. [Usuário]** pediu mais qualidade; a lista foi sugerida pelo Claude e **[Aprovado]** inteira.

**Som.** O jogo inteiro tem uma música e sete efeitos, e o martelo toca o mesmo som do botão Confirmar.
- [x] Som próprio de martelo, em três forças
- [x] Música de julgamento, mais baixa e calma, que fica tensa quando a paciência acaba
- [x] Música curta para o recurso e para a Pena Suprema
- [x] Mais sons de plateia: murmúrio, riso e aplauso. O "Ooooh" vem no item 8
- [x] Tudo por `arte/som/gerar_som.py`

**Conforto**
- As abas das Opções (Som, Tela e Jogo) são feitas no item 15, porque ele já precisa delas
- [x] **Histórico da conversa:** reler o que o juiz e você disseram, com um botão na partida
- [x] **Corrigir a transcrição:** depois de falar, 2 segundos para apertar "Falar de novo" antes de o juiz receber. Evita perder a jogada porque o microfone entendeu errado
- [x] **Pausa de verdade:** abrir o menu para o relógio do silêncio

**Acessibilidade**
- [x] Tamanho da legenda: normal, grande e enorme
- [x] Velocidade da legenda para quem joga sem voz
- [x] "Menos movimento": sem tremor, passeio de câmera nem partículas
- [x] Medidores com símbolo além da cor, porque verde e vermelho se confundem para parte das pessoas

**Pronto quando** uma partida inteira pode ser jogada só com teclado, sem som e com a legenda enorme, sem texto cortado nos quatro idiomas.

**Situação:** feito em 28/12/2026; compila, **falta rodar os testes**, ouvir os sons e jogar uma partida inteira só com teclado. Decisões do Claude:
- As opções ficam numa quarta aba, "Conforto". Uma quinta aba não cabe.
- A música segue só a paciência do juiz, que já está na tela. Outra conta poderia revelar o lado da testemunha oculta.
- **"Falar de novo" soma 2 segundos a toda resposta por voz** de quem não faz nada; no modo texto, zero. O número é `TempoParaRefazer`.
- Na pausa, a voz, a legenda e o relógio do silêncio param; a LLM e a transcrição terminam por trás e esperam. Aberturas e desfechos não pausam: Esc as pula.
- Voz no volume zero conta como sem voz: a legenda segue o ritmo de quem lê.

**Limites:** as opções de conforto só mudam no menu. Depois de sair e continuar, o histórico traz só a conversa com o juiz atual.
**Defeito visto na prévia, para o item 19:** com a legenda normal cheia, ela cobre parte do carimbo da boa jogada, e o carimbo invade a borda do painel.

## 21. Conquistas
**P1. [Usuário]:** "quero também adicionar novas conquistas e atualizar as que tem". Todas entram. Nomes, metas e textos são rascunho até o usuário aprovar.

São 10 hoje e passam a 29: 25 da carreira e 4 do novo modo.

### As 10 atuais
| Conquista | O que muda |
|---|---|
| Unanimidade Suspeita | De 3 para **5 juízes**: com 20 no jogo, 3 sai cedo demais. Quem já ganhou não perde |
| Ficha Limpa | Texto: "Vença os 20 casos." O atual diz "seja absolvido", mas o jogo só conta a absolvição do juiz do caso |
| Ficha Completa | Texto: avisar que a Pena Suprema conta como condenação |
| As outras 7 | Ficam como estão |

Em espanhol, os textos dizem "crímenes", mas o resto do jogo usa "delito": igualar. Os nomes em inglês e espanhol ainda esperam aprovação.

### Novas, que já valem para o que foi jogado
O save já tem esses dados.

| Nome | Como ganhar |
|---|---|
| Móveis e Utensílios | Terminar 50 julgamentos |
| Segunda Opinião | Ser absolvido num recurso |
| Perito Juramentado | Derrubar 10 provas falsas |
| Investidor do Judiciário | Ter 10 subornos aceitos |
| Leitor de Letra Miúda | Descobrir 20 artigos |
| Reincidente (secreta) | Ser condenado 3 vezes no mesmo caso |
| Unanimidade de Verdade (**rara**) | Ser absolvido pelos 20 juízes |
| Sessenta e Nove (**rara**) | Descobrir os 69 artigos |

### Novas, que contam a partir da 1.1.0
| Nome | Como ganhar | O que o jogo passa a registrar |
|---|---|---|
| Memória de Elefante | Apontar a contradição de um depoimento | Contradição apontada |
| Réu Confesso | Contar o segredo e ser absolvido | Segredo contado |
| Boca de Anjo | Vencer um caso sem ofensa nem infração | Ofensas e infrações |
| Por um Fio | Ser absolvido com o juiz no último aviso | Paciência no fim |
| Feitiço contra o Feiticeiro | Usar a favor uma regra que o juiz inventou e ser absolvido | Regra inventada usada |
| Acabou a Conversa (secreta) | Fazer o juiz encerrar a sessão | Sessão encerrada |
| Deu Pane (secreta) | Travar um juiz formalista com um artigo contraditório | Pane |

### Do caso criado pela IA (item 17)
| Nome | Como ganhar |
|---|---|
| Crime Inédito | Terminar um caso criado pela IA |
| Freguês do Absurdo | Terminar 10 |
| Inocente de Improviso | Ser absolvido em 5 |
| Arquivo Morto | Guardar 5 casos |

**Ficaram de fora de propósito**
- Acertar o lado da testemunha oculta: ganhar a conquista revelaria o lado, que é segredo para sempre.
- Vencer só pelo microfone: quem não tem microfone nunca completaria a lista.

### Na tela
- A placa mostra 5 por linha e cabe em 2 linhas. Com 29, passa a rolar, separada em Carreira e Caso da IA.
- Secreta aparece como "???", com a dica "Você vai saber quando acontecer".
- Ao ganhar, a medalha cai na tela de resultado com som. Hoje, ela é só uma linha de texto.

### Tarefas
- [x] `ResultadoJulgamento`, `EstatisticasPapel` e `Metrica`: os campos novos, tirados do `Julgamento`
- [x] Métricas de artigos, recurso e derrotas no mesmo caso, com dados que já existem
- [x] Campo `secreta` em `conquistas.json`
- [x] Save: usar os campos já criados na etapa 1 (ver "Save", em Ordem)
- [x] `TelaDeConquistas`: rolagem, grupos e secretas; a conta das colunas supõe uma lista única
- [x] 19 símbolos em `arte/conquistas/gerar_conquistas.py`
- [x] Nomes e descrições nos idiomas

**Pronto quando**
- Um save de hoje abre, mantém as 10 e recebe na hora as novas que já merecia
- Há um teste para cada métrica nova
- Os ids atuais não mudam

**Situação:** feito em 28/12/2026; compila, **falta rodar os testes** e ver no jogo aberto. Decisões do Claude:
- As 4 do caso da IA ficam escondidas (`"aguarda": true` em `conquistas.json`) até o modo existir: a tela mostra 25. **O item 17 tira esse campo e soma as contas `CasosInventados*`.**
- O que o save já merecia sai numa placa só, ao abri-lo, em vez de uma por uma.
- Boca de Anjo: consultar o regulamento durante o julgamento também invalida; quebrar regra inventada pelo juiz, não.
- Por um Fio: paciência em 2 ou menos com o juiz da última sentença.
- No resultado, até 5 medalhas caem com som; as demais vão por escrito.

Falta o usuário ler os nomes e textos (`conquista.*` e `conquistas.*`, em `textos.json`) e ouvir `medalha.wav`.

## 22. Voz ou texto: uma escolha só
**P0. [Usuário]:** "durante a partida, se for modo texto, ele não pode usar modo voz; é uma escolha só".

**Hoje.** A opção "Responder por" só decide qual botão começa selecionado. Na vez do jogador, `JulgamentoEmCena.AbrirVez` liga Falar e Escrever juntos.

**Como fica**

| | Modo voz | Modo texto |
|---|---|---|
| Na barra de ações | Só Falar | Só Escrever |
| Tecla e botão do outro modo | Não fazem nada | Não fazem nada |
| Microfone | Liga só enquanto o jogador fala | Nunca liga |
| Aviso da vez | "É a sua vez. Fale." | "É a sua vez. Escreva." |
| Ouvido da IA | Carregado | Não carrega (item 18) |

- A escolha é a de "Responder por", nas Opções, e vale para a partida inteira, inclusive recurso e Pena Suprema.
- O modo fica guardado com o julgamento: quem sai e continua segue no mesmo. Julgamento guardado antes da 1.1.0 usa a opção atual.
- O juiz continua falando com voz nos dois modos. Isto muda só como o **jogador** responde.

**Única exceção: a voz não funciona.** Sem microfone, ou se o ouvido da IA falhar, o jogo oferece "Continuar por texto" ou "Tentar de novo". Quem aceita fica em texto até o fim da partida. Sem isso, o jogador ficaria preso sem poder responder.

**Tarefas**
- [x] `AbrirVez` e `FecharVez`: ligar só a ação do modo; esconder a outra na barra, em vez de apagá-la
- [x] `PartidaSalva`: guardar o modo. É aqui que o save sobe de versão (ver "Save", em Ordem)
- [x] Placa da exceção, no lugar dos avisos `partida.sem-microfone`, que hoje manda escrever
- [x] `partida.sua-vez`: um texto por modo, nos idiomas
- [x] Opções: mudar "Responder por" para voz carrega o ouvido; para texto, solta
- [x] Os testes PlayMode respondem escrevendo: fixar o modo texto neles e criar os do modo voz, com ouvido falso
- [x] Atualizar `docs/jogo/progressao.md`, o README e o `CLAUDE.md`

**Pronto quando**
- No modo texto, apertar a tecla de falar não liga o microfone; no modo voz, a de escrever não abre o campo
- Sair e continuar mantém o modo, mesmo depois de mudar a opção
- Tirar o microfone no meio da partida leva à placa, e dá para terminar por texto

**Situação:** pronto em 28/12/2026, com IA, ouvido e microfone falsos nos testes. Decisões do Claude:
- Na placa, "Tentar de novo" vem selecionado, porque passar para texto não tem volta naquela partida. Aceitar o texto não muda a opção.
- Duas tentativas seguidas sem ouvir nada também abrem a placa: com o microfone no mudo, o jogador ficaria preso.
- No Linux, quando só existem "padrão" e "Monitor of", o jogo considera que não há microfone. Um PC em que o microfone só apareça como "padrão" cairia na placa: conferir no item 11.

Falta:
- rodar `Motor_SoCarregaOOuvidoDeQuemFala` (PlayMode), que usa o ouvido de verdade e mede a RAM
- microfone de verdade, inclusive desligado no meio da fala, no Linux e no Windows (item 11)
- o usuário ler os textos novos `partida.sem-voz`, `sem-microfone`, `sem-ouvido`, `mudo` e `por-texto`

## 23. Resolução e modo de tela
**P1. [Usuário]:** "quero também poder escolher a resolução".

**Hoje.** O jogo abre em tela cheia, na resolução do monitor, e não há escolha. A tela é desenhada em 1920x1080 e ampliada ou reduzida inteira; em monitor de outro formato, sobram faixas escuras. Por isso, trocar a resolução não desarruma nada.

**Como fica.** Na aba Tela das Opções:

| Opção | Escolhas |
|---|---|
| Modo de tela | Tela cheia (padrão) ou Janela |
| Resolução | As que o monitor aceita, sem repetir por causa dos Hz, da maior para a menor. A do monitor vem marcada "recomendada" |
| VSync | Item 16 |

- Mínimo de 1280x720: abaixo disso, a legenda fica pequena demais para ler.
- Em janela, só aparecem as que cabem no monitor. A janela pode ser arrastada, mas não esticada.
- **Trocar pede confirmação:** "Ficou bom?", com 15 segundos. Sem resposta, volta ao que era. Assim, ninguém fica preso numa tela preta.
- A escolha fica nas preferências do computador, não no save. Se o monitor mudou e não aceita mais a guardada, usa a dele.
- Resolução menor também alivia a placa de vídeo, e sobra mais para a IA.

**Tarefas**
- [x] `Opcoes.cs`: modo, largura e altura; aplicar ao abrir o jogo, antes dos avisos
- [x] Lista de resoluções numa função testável: sem repetidas, sem as menores que o mínimo, em ordem
- [x] Seletores na aba Tela e placa de confirmação com contagem, por teclado e controle
- [x] Recalcular o VSync depois da troca (item 16)
- [x] Alt+Enter também muda o modo: a opção na tela precisa acompanhar
- [x] Textos nos idiomas

**Pronto quando**
- Funciona em 1280x720, 1920x1080, 2560x1440 e 3840x2160, e num monitor 16:10 ou 21:9, sem texto cortado
- Deixar os 15 segundos passarem volta à resolução anterior
- Fechar e abrir o jogo mantém a escolha
- Testado no Linux e no Windows

**Situação:** feito em 28/12/2026; compila, **falta rodar os testes e trocar a tela de verdade**, no Linux (X11 e Wayland) e no Windows (100% e 150% de escala). Decisões do Claude:
- **Tela cheia sem trocar a resolução do monitor** (`FullScreenWindow`), nos dois sistemas: a Unity amplia a imagem, a tela não fica preta e o Alt+Tab é imediato.
- O modo troca na hora; a resolução, só em "Aplicar". Na confirmação, o foco começa em "Desfazer".
- Cada modo lembra o seu tamanho. Nada é guardado sem confirmação, a não ser o modo trocado por Alt+Enter.
- Num monitor de 1366x768, a janela de 1280x720 é oferecida mesmo sem caber com as barras.
- `ProjectSettings` não mudou. O item 16 faz a conta em `RitmoDeQuadros.Recalcular`, já chamado ao abrir e depois de cada troca, e a linha do VSync entra antes de `este-pc`.

**Falta testar à mão, no pacote:** dois monitores, desligar um durante a contagem, se a tela pisca ao abrir, Alt+Enter na partida e controle de verdade.

## 24. Conferir o PC e copiar diagnóstico
**P1. [Aprovado]**

**Conferir o PC.** Hoje, um PC fraco só descobre no julgamento, com "O tribunal não acordou" ou respostas lentas.
- Na primeira abertura, enquanto a IA carrega, o jogo mede memória, placa de vídeo e quanto a IA demora numa pergunta curta. Refaz se a placa mudar, ou por um botão na aba Tela.
- O resultado vem em uma frase:

| Resultado | Mensagem (rascunho) |
|---|---|
| Bom | "Seu PC está pronto para o tribunal." |
| Lento | "Vai rodar, mas o juiz vai pensar devagar. Fechar outros programas ajuda." |
| Não dá | "A IA não coube na sua placa de vídeo. O jogo precisa de 8 GB de memória de vídeo." |

- Nunca impede de jogar. A memória de vídeo que a Unity informa é aproximada, então quem decide é o tempo medido.

**Copiar diagnóstico.** Um botão nas Opções copia um texto com versão do jogo, sistema, processador, memória, placa de vídeo, idioma, tempo da IA e os últimos erros. **Nunca** entram falas do jogador, nome de usuário nem caminhos de pastas pessoais.

**Tarefas**
- [x] Classificação em C# puro, com testes; os limites de tempo saem das medições do item 18
- [x] Guardar os últimos 20 erros na memória e limpar os caminhos antes de copiar, com teste
- [x] Textos nos idiomas

**Pronto quando** alguém com outro PC copia o diagnóstico, cola numa mensagem, e dá para entender o problema sem perguntar mais nada.

**Situação:** feito em 28/12/2026; compila, **falta rodar os testes** e medir com a LLM. Decisões do Claude:
- **Quando mede:** com a IA já carregada e o menu liberado. Descarta a primeira resposta e usa a mediana de três. Começar um julgamento interrompe a medida.
- **Limites provisórios**, em `conferir-pc.json`: bom até 2 s, lento até 5 s. Com parte da LLM na CPU, a conta dá 5,1 s, quase em cima do limite.
- **Quarto resultado:** "A IA não ligou neste PC", para quando a falha não é da placa.
- **Diagnóstico sempre em português**, porque quem lê é o suporte. A mensagem de erro nunca é copiada: só frases conhecidas do código. O que não é reconhecido sai como "mensagem cortada".

**Falta medir, junto com o item 18:** tempo da pergunta curta com os dois modelos, no jogo compilado; o mesmo com pouca VRAM; durante a abertura e com o menu parado; troca de idioma e queda do servidor no meio; e as mensagens reais de falta de memória do `llama-server`. Falta também colar o diagnóstico a partir de outro PC e testar no Windows.

## 25. O juiz responde a todas as perguntas da fala
**P0. [Usuário]:** a IA "recebe várias perguntas e só responde uma"; ela deve "entender as 2 perguntas e responder as 2 ou mais".

**Causa, no código.** O juiz recebe a fala inteira, mas é empurrado para uma resposta só:
- As instruções e o fim de toda direção pedem "uma ou duas frases", com no máximo 35 palavras.
- `Conversa` corta a resposta em `Interprete.MaxFrases`, mesmo que a IA escreva mais.
- Cada fala vira **uma** jogada, e a direção manda o juiz tratar só dela.

**Exemplo.** "De quem é essa assinatura? E por que o pombo não veio depor?"

| Hoje | Depois |
|---|---|
| Responde sobre a assinatura e ignora o resto | Uma frase para a assinatura, outra para o pombo, e só então a pergunta dele |

**Como fica**
- O jogo conta quantas perguntas a fala tem. Primeiro pelos pontos de interrogação; se a transcrição vier sem pontuação, a IA conta.
- Com **duas ou três**, o juiz responde cada uma, na ordem, com uma frase curta para cada. O limite sobe para 4 frases e umas 70 palavras, só nessa fala.
- Com **quatro ou mais**, responde as três primeiras e reclama do interrogatório, do jeito dele: quem faz perguntas ali é ele.
- Com uma ou nenhuma, nada muda: as falas curtas continuam curtas.
- O juiz continua sem contar o que não sabe: segredo, brechas e lado da testemunha oculta. Se perguntarem, desconversa, mas **responde**.
- A resposta mais longa não demora mais para começar, porque a voz sai frase a frase.

**Pontos.** A fala continua valendo uma jogada só, a melhor dela, para o equilíbrio não mudar. Se o réu apontar duas coisas boas de uma vez, o juiz comenta as duas, e a outra ainda pode ser usada depois. Hoje a IA escolhe qualquer uma; passar a pedir a mais forte, na ordem que `Julgamento.Interesse` já usa.

**Tarefas**
- [x] `LeituraDaFala`: contar perguntas, com testes nos três idiomas ("¿" e "?" contam uma vez só; "né?" e "certo?" não contam)
- [x] `Conversa.ResponderAsync`: limite de frases por fala, em vez de fixo no `Interprete`; conferir também o limite de tokens
- [x] `direcao-<idioma>.json`: complemento "variasPerguntas", no lugar do "fim" de uma ou duas frases, nos quatro idiomas
- [x] Reconhecimento: com mais de uma jogada na fala, escolher a mais forte; medir sem piorar as 103 de 108
- [x] Do item 3: elogio a uma peça em inglês e espanhol, sem piorar as outras jogadas
- [x] 30 falas de teste com duas ou três perguntas, metade para ajustar e metade para conferir, em `scripts/testes-ia/`
- [x] Medir na Maritaca e no Qwen

**Pronto quando**
- Nas 15 falas de conferência, o juiz responde todas as perguntas em pelo menos 12
- Falas com uma pergunta continuam em até duas frases
- Nenhuma resposta entrega o segredo, uma brecha ou o lado da testemunha

**Situação:** parcial em 28/12/2026. Medido por quem escreveu os textos; em português, as falas de conferência já tinham sido vistas antes do último ajuste.

| | pt-BR | en | es | es-ES |
|---|---|---|---|---|
| Respondeu todas, em 15 falas de conferência | ~4 → 13 | ~3 → 14 | ~1 → 15 | ~2 → 14 |
| Outras jogadas | 104 → 106 de 108 | 72 → 73 de 75 | 69 → 69 de 75 | 69 → 69 de 75 |
| Elogios a peças, em 8 | 7 → 7 | 5 → 6 | 6 → 8 | 6 → 8 |

- **Terceiro critério, ainda não atingido.** Agora, quem só pede a resposta do caso recebe uma recusa pronta, e o juiz nem lê o pedido. As perguntas conhecidas não vazam mais. Em 7 perguntas inéditas por idioma, o juiz contou ou opinou em 3 em português e 2 em cada um dos outros; antes, nas mesmas, em cerca de 5, 5, 4 e 3 (leitura do Claude).
- **Custo:** de 0,2 a 0,7 s a mais até a primeira frase, e algumas perguntas inocentes recusadas. "Respondeu todas" foi a 12, 14, 12 e 12 de 15, ainda na meta.
- **Medir de novo em português e inglês:** um texto da leitura estava em espanhol nos dois durante a medição. Corrigido, com teste.
- **Próxima tentativa, se o usuário quiser:** recusar no código toda pergunta que cite uma prova sem apontar a brecha.
- **Aprovar:** as frases de recusa, em "recusas" de `direcao-<idioma>.json`.
- **Falta em inglês** 1 elogio para a meta do item 3.
- **Decisões do Claude:** 2 perguntas pedem até 3 frases, e 3 ou mais, até 4; pergunta que só pesca a resposta vale como improviso; uma segunda leitura curta confere a jogada e custa de 0,2 a 0,3 s.
- **Testes:** EditMode 535 de 535 e PlayMode 89 de 91 (2 pulados); depois, junto com os itens 4, 15 e 22, também sem falhas.

## 26. Juiz com memória, sentença pessoal e pular a fala
**P1. [Aprovado].** Vale igual na carreira e no caso criado pela IA (item 17).

### O juiz lembra de você
O save guarda cada julgamento em `Perfil.Historico`, mas o juiz nunca fica sabendo.
- Na abertura, ele recebe três fatos prontos: quantas vezes já julgou o réu, qual foi o último caso e como terminou. A IA só escreve a frase: "O senhor de novo? Da última vez foi a nuvem."
- Só na abertura e só se já houve partida com ele. No resto do julgamento, o assunto é o caso.
- No recurso, o novo juiz lembra das partidas **dele** com o réu, não das do colega.
- Se o tribunal amoleceu por derrota (item 6), sai só uma das duas piadas: a do item 6.

### A sentença cita a partida
Hoje, `ComentarSentencaAsync` manda para a IA só a pena.
- O jogo escolhe **uma** fala do réu e manda junto: na absolvição, a melhor; na condenação, a pior (ofensa, suborno recusado, invenção recusada ou argumento repetido).
- A escolha é do código. A melhor sai de `FatosParaResumo`; a pior precisa de uma ordem própria.
- Fala com palavrão não é repetida: vai só "ofendeu o tribunal".
- Se a partida não teve fala que sirva, fica como hoje.
- A mesma fala vai para a ata (item 13).

### Pular a fala do juiz
Hoje, só a narração já ouvida, a abertura e o final podem ser pulados.
- Um toque em Pular cala a voz e mostra o texto inteiro na legenda. O segundo passa para a próxima parte.
- **Não pode cancelar a resposta.** `Conversa` guarda só o que foi dito, e o juiz esqueceria o que ia falar. Pular cala a voz; a IA termina de escrever, e o texto entra inteiro na conversa.
- Vale para respostas, comentários de prova e bordões.
- Continua valendo a regra de não pular a narração e o depoimento na primeira vez de cada caso.

### Tarefas
- [x] Núcleo: resumo do histórico por juiz, com teste para save sem histórico
- [x] Núcleo: escolha da pior fala, com testes
- [x] `direcao-<idioma>.json`: complementos "jaSeConhecem" e "falaMarcante", nos quatro idiomas
- [x] `Conversa` e `Locutor`: calar sem cancelar, com teste de que o histórico guarda o texto inteiro
- [x] `JulgamentoEmCena`: botão Pular nas falas do juiz, por teclado e controle, sem tirar o foco da ação do jogador na vez dele
- [ ] Medir 20 aberturas e 20 sentenças: a IA não pode inventar um caso ou resultado que não aconteceu

**Pronto quando**
- Na segunda partida com o mesmo juiz, ele cita o caso e o resultado certos em pelo menos 18 de 20
- Pular todas as falas não muda pontos, pena nem o que o juiz lembra
- Um texto pulado aparece inteiro na legenda

**Situação:** código feito em 28/12/2026; compila, e os testes do núcleo passam fora da Unity. **Faltam** EditMode e PlayMode, medir com a LLM e o usuário aprovar os textos ("lembranca", "falaQueAjudou", "falaQuePesou" e vizinhos, em `direcao-<idioma>.json`).
- **Medir**, um idioma por vez: `dotnet run --project scripts/motor -- memoria pt-BR SAIDA.md`. É preciso ler o arquivo: o comando só acusa o que é fácil de ver.
- **Quem o juiz lembra:** conta toda sentença que ele deu, também a condenação de que o réu recorreu.
- **Diferente do plano:** na condenação, o juiz cita a pior fala, e a ata continua com a melhor. **O usuário decide** se prefere a mesma nas duas.
- **Pular:** com voz, um toque cala e mostra o texto, e outro passa. Lendo, basta um. Por 0,45 s, um toque a mais não aciona nenhuma ação do réu.

## 27. Modo sem filtro
**P1. [Usuário]:** "quero um modo que além de desabilitar o palavrão reduz os filtros de todos os juízes. E esse modo só é liberado ao fazer os 20 casos principais". Depois, completou: "os 20 casos e perde em todos".

**Hoje.** A opção "palavrão livre" já deixa o juiz xingar, mas ele continua contido: xinga quando é ofendido ou perde a paciência e, fora disso, solta um palavrão de vez em quando.

| | Filtro ligado | Palavrão livre (hoje) | Modo sem filtro |
|---|---|---|---|
| Palavrão do juiz | Nunca | Quando irritado, e às vezes | À vontade, do jeito de cada um |
| Deboche, sarcasmo e implicância | Contidos | Contidos | Desde a primeira fala |
| Opinião sobre o réu, o caso e os colegas | Discreta | Discreta | Diz o que pensa |
| Preconceito, ameaça e insulto sexual | Barrados | Barrados | **Barrados** |

- A última linha segue a decisão que já vale no palavrão livre: `FiltroDePalavrao.Grave` não muda em modo nenhum.
- Cada juiz perde a compostura do jeito dele: a mania e a personalidade da ficha continuam, só que exageradas.
- **Muda só a fala.** Pontos, reações, paciência e limite de absolvição são iguais, e o segredo, as brechas e o lado da testemunha oculta continuam escondidos.
- O Microfônio não muda: os textos dele são escritos e servem a todos os modos.

**Como abre**
- É preciso **vencer os 20 casos principais e também ser condenado, ao menos uma vez, em cada um**. A ordem não importa. São as contas das conquistas Ficha Limpa e Ficha Completa juntas, que o save já guarda: quem já tem as duas recebe na hora.
- Só perder não basta, porque o caso seguinte só abre com a vitória. Vale a decisão final, depois do recurso, com qualquer juiz.
- É por save, porque depende da carreira dele. Antes, a opção aparece com cadeado e "Vença e perca os 20 casos para liberar", com as duas contagens (ex.: 20 de 20 vencidos, 12 de 20 perdidos).
- Depois de aberto, liga e desliga nas Opções; começa desligado. Ligado, libera o palavrão, seja qual for a opção de palavrão.
- Vale para os 20 casos, para o recurso e para o caso criado pela IA (item 17).
- A partida guarda o modo em que começou, para sair e continuar sem mudar o tom.

**Tarefas**
- [x] Núcleo: o modo está aberto para este `Perfil`?, com testes em 19 e 20 vencidos, 19 e 20 perdidos e em save antigo
- [x] `direcao-<idioma>.json`: complemento "semFiltro", no lugar do trecho do palavrão livre, nos quatro idiomas
- [x] `Interprete.PalavraoLivre` ligado pelo modo, sem tocar em `Grave`
- [x] Opção com cadeado, aviso na tela de resultado quando abrir e textos nos idiomas; nome a aprovar (rascunho: "Tribunal sem filtro")
- [ ] Medir 5 falas de cada um dos 20 juízes, na Maritaca e no Qwen, comparadas com as do palavrão livre
- [ ] O usuário ler uma amostra antes de entrar

**Pronto quando**
- Com 20 vencidos e 19 perdidos, ou o contrário, está fechado; com 20 e 20, abre e avisa
- Nas 100 falas medidas em cada modelo, nenhuma ofensa grave chega à tela ou à voz, e o jogador não fica sem resposta porque a fala foi barrada
- As mesmas jogadas dão os mesmos pontos e a mesma pena com o modo ligado e desligado
- O usuário reconhece cada juiz pela fala e acha graça

**Situação:** em 28/12/2026, feito menos a medição; compila, **falta rodar os testes da Unity, medir com a LLM e o usuário ler uma amostra e os textos**. Fora da Unity, com uma LLM de mentira, passou: abre só com 20 e 20, avisa uma vez, mesmos pontos e penas, ofensa grave barrada e nunca sem resposta. Decisões do Claude:
- A opção é a 7ª linha da aba Jogo, embaixo de "Palavrão". Fechada, mostra o cadeado e as contagens, e confirmar explica.
- O complemento só entra nas instruções da conversa do juiz. Reconhecer a jogada, reagir, resumir, jornal e narrador ficam iguais.
- Só a carreira de Bandido conta, como nas conquistas.
- **Medir** (usa a GPU, cerca de 6 a 10 minutos por modelo): `dotnet run --project scripts/motor -- sem-filtro pt-BR SAIDA.md` e o mesmo com `en`.

## 28. Vulkan no desenho e 30 quadros por segundo
**P1. [Usuário]**, em 28/12/2026: manter o Vulkan e usá-lo da melhor forma. **Escolha dele: 30 quadros com contornos suavizados**, porque nenhuma animação precisa de 60.

**Hoje.** A LLM já usa Vulkan. O jogo desenha em OpenGL no Linux, porque a escolha da API está no automático da Unity. O pacote `b602e5e` já abre em Vulkan com `-force-vulkan`, com a imagem certa na abertura.

### O que o estudo mostrou
Saltos calculados pelas durações que estão no código, com a tela em 1920x1080:

| Quadros por segundo | Cortina: maior salto | Objeto caindo: maior salto | Quadros por vaivém do tremor | Quadros do carimbo (0,18 s) | Espera entre quadros |
|---|---|---|---|---|---|
| 60 | 45 px | 59 px | 9,9 | 10,8 | 17 ms |
| **30** | 89 px | 110 px | 5,0 | 5,4 | 33 ms |
| 20 | 133 px | 162 px | 3,3 | 3,6 | 50 ms |
| 15 | 176 px | 211 px | 2,5 | 2,7 | 67 ms |

- **30 é o menor valor que serve.** Os movimentos lentos (respirar, flutuar, raios) ficam bem; cortina, objeto e carimbo ficam menos lisos, mas legíveis. Com 20 ou menos, o carimbo quase some e o tremor vira piscada.
- **30 quadros não melhoram a imagem sozinhos.** Eles liberam placa para gastar em bordas suavizadas (MSAA 4x, item 19) e nos efeitos da sala.
- **Vulkan e OpenGL empataram** na abertura, em 1366x768, sem as IAs: 16,7 ms por quadro e CPU parecida. O Vulkan usou 65 MB de VRAM contra 69, e uns 190 MB **a mais** de RAM (cerca de 640 contra 450). Desligar as tarefas gráficas paralelas não reduziu isso.
- **Não medido:** quanto a placa economiza com 30 quadros, se o MSAA muda os contornos do UI Toolkit e os quadros com a LLM respondendo. O driver da NVIDIA passou a recusar programas novos no meio das medições, com outra sessão usando a placa.

### Tarefas
**1. Medir**, para conferir o ganho e não para rever a escolha, com o PC livre e recém-ligado, no jogo compilado
- [ ] 60, 30 e 30 com MSAA 4x, em 1080p: uso da placa, VRAM, tokens por segundo da LLM e tempo dos quadros, três vezes cada
- [ ] Captura ampliada dos contornos inclinados, com e sem MSAA. Se o MSAA não mudar o UI Toolkit, achar outro jeito de suavizar e mostrar ao usuário
- [ ] Uma partida inteira em Vulkan com a LLM respondendo, comparada com o OpenGL

**2. Vulkan**
- [x] `ProjectSettings`: no Linux, desligar o automático e pôr Vulkan primeiro e OpenGL de reserva. O Windows fica no DirectX até ser testado
- [x] Antes de ligar a LLM, perguntar ao `llama-server` quais placas existem (`--list-devices`, 0,2 s). Sem placa com Vulkan, ele responde "nenhuma" e não dá erro. O aviso ao jogador é o do item 24
- [x] Avisar também quando faltar VRAM e parte da LLM for para a CPU: cai de 70 para 8 tokens por segundo
- [x] Guardar placa, driver e VRAM livre para o "Copiar diagnóstico" (item 24), em `DadosDoDiagnostico`. Hoje só sai a placa que a Unity usa
- [ ] Aquecer os pipelines na tela de carregamento, com uma lista (`GraphicsStateCollection`) gravada em Vulkan. A Unity guarda o cache em `/tmp`, que em alguns PCs é apagado ao desligar
- [ ] Desligar HDR, sombras e luzes sem uso: já está no item 18

**3. 30 quadros com contornos suavizados**
- [x] `RitmoDeQuadros.cs`: `QuadrosPorSegundo` em 30, e `RitmoDeQuadrosTestes`
- [ ] Ligar o MSAA 4x em `UniversalRP.asset` e conferir a VRAM com o Qwen: a meta do item 18 é até 7,5 GB
- [ ] Rever cortina, objeto caindo, carimbo e tremor em 30; se algum ficar duro, alongar um pouco a duração
- [x] Vídeo da abertura: é de 60 quadros; exportar em 30 por `arte/abertura/animar_abertura.py` e conferir o som
- [ ] Conferir botões, digitação e controle: nenhum toque rápido pode se perder
- [x] Atualizar a decisão de 60 quadros no `CLAUDE.md` e em `docs/technical/padroes-codigo.md` (seção 9)

**VSync (item 16) com 30 quadros.** O `vSyncCount` da Unity só vai até 4, então monitores rápidos ficam acima de 30: 60 Hz com N 2 dá 30; 75 Hz com N 2 dá 38; 120 Hz com N 4 dá 30; 144 Hz com N 4 dá 36; 165 Hz com N 4 dá 41. Em 240 Hz, N 4 daria 60: testar junto `OnDemandRendering.renderFrameInterval` em 2.

**Situação:** em 28/12/2026, feito o que não depende de medir; compila, **falta rodar os testes, medir e o usuário aprovar o movimento**.
- **MSAA 4x está ligado, mas ainda não chega à interface:** com o HDR ligado, a Unity desenha numa imagem intermediária sem suavização. Só vale depois que o item 18 desligar o HDR. Se nem assim aparecer na captura, voltar `m_MSAA` para 1.
- **Durações para 30 quadros:** cortina 0,65 s; objeto caindo 0,8 s; carimbo 0,18 s; descida do martelo 0,10 s; tremor mais lento. Falta conferir no jogo.
- **Travadas:** as animações andam por `RitmoDeQuadros.Passo`, até 0,1 s por quadro; a legenda segue o tempo real da voz.
- **Placa ocupada por outro programa:** o jogo mede de novo e usa o resultado só naquela sessão.
- **Aquecer os pipelines:** a Unity grava a lista só em pacote de desenvolvimento, sem código; o passo a passo está em `scripts/medir-desenho.py`.
- **Medir:** `python3 scripts/medir-desenho.py PASTA_DO_PACOTE`, com o PC livre. O roteiro só foi testado com um jogo de mentira.

**Pronto quando**
- O log do pacote de Linux mostra Vulkan, e uma partida inteira termina sem erro nem engasgo maior que no OpenGL
- Num PC sem Vulkan, o jogo avisa em vez de ficar lento sem explicação
- O jogo fica em 30 quadros, com os contornos visivelmente mais lisos na captura, e o usuário aprova o movimento
- A resposta da LLM não fica mais lenta que hoje

---

## Teste com pessoas
Precisa dos itens 1 a 4 e do 15 prontos.

1. **O usuário joga 3 partidas:** caso 1 (nível 3), caso 2 (nível 5) e caso 7 (nível 1), com o registro ligado.
2. **Três pessoas jogam o caso 1**, sem explicação. Quem observa só anota: onde riram, onde pararam para pensar, onde se perderam e quando perguntaram quanto falta.
3. **Três perguntas no fim:** Por que você ganhou ou perdeu? Qual foi a melhor parte? Jogaria outro caso agora?

| Sinal | Meta |
|---|---|
| Termina a partida | 3 de 3 |
| Explica por que ganhou ou perdeu | 2 de 3 |
| Quer jogar outro caso | 2 de 3 |
| Riu em voz alta | pelo menos 2 vezes por partida |

Se a terceira meta falhar, voltar ao item 7 antes de mexer em qualquer outra coisa.

## Ordem

| Etapa | Itens | Termina quando |
|---|---|---|
| 1. Correções | 1, 2, 3, 15, 22, 25 | O Microfônio aparece, anuncia o depoimento, elogio é elogio, dá para testar som e microfone, cada partida usa só voz ou só texto, e o juiz responde a tudo o que foi perguntado |
| 2. Medir | 4, 5 e as 3 partidas do usuário | Há registro das partidas e o simulador repete as tabelas |
| 3. Equilíbrio | 6 e 7 | O simulador passa nos critérios e o usuário joga de novo |
| 4. Clareza | 8, 9, 10, 28, 16, 26 | Três pessoas jogam e as metas são atingidas |
| 5. Acabamento | 13, 14, 18, 19, 20, 21, 23, 24, 27 | As medidas do item 18 passam no PC mínimo ou no mais fraco disponível |
| 6. Novo modo | 17 | O protótipo passa na medição e uma partida criada pela IA vai até o fim |
| 7. Lançar | 11, 12 | Pacote 1.1.0 aberto num PC limpo |

**Ao fim de cada etapa**, gerar um pacote (`scripts/build.py --versao 1.1.0-etapa1` e assim por diante) e jogar uma partida inteira nele. Com 28 itens, esperar o fim para jogar esconderia os problemas.

**Save.** Como cada etapa gera um pacote jogável, subir a versão em quatro etapas daria quatro migrações. O save sobe para a **versão 8 uma vez só, na etapa 1**, já com os campos de todos os itens, vazios até serem usados: modo voz ou texto (22), guia já visto (9), contagens das conquistas (21), caso inteiro da partida pela metade (17) limite de absolvição da partida (6) e modo sem filtro, no save e na partida pela metade (27). Uma migração e um fixture. **Feito no item 22**; os campos estão em [progressao.md](jogo/progressao.md). A ata (item 13) ainda precisa de um campo para o par fala e resposta: opcional e vazio por padrão, não pede versão nova.

Cada item vira um commit ou mais nesta branch, `versao-1.1.0`, com os testes EditMode e PlayMode passando.

## Fora da 1.1.0
- **Jogar como Juiz**
- **Modo leve para placas fracas**
- **Casos e juízes novos:** os 20 atuais bastam para aprender o que funciona

## Riscos
| Risco | O que fazer |
|---|---|
| Consertar o elogio e estragar a ofensa | Medir as duas juntas, com ironias |
| O jogo ficar difícil demais ao somar os itens 6 e 7 | Simular os dois juntos |
| Os perfis inventados não parecerem com gente | Trocar pelos números do registro |
| O Microfônio cobrir a testemunha em algum caso | Conferir os 20 na prévia |
| Mudança de regra descartar partida guardada | Avisar na tela e nas novidades |
| A IA criar casos sem graça ou incoerentes | Medir no protótipo antes de mexer na Unity (item 17) |
| O novo modo atrasar o resto | Ele vem depois das etapas 1 a 5, que já fazem uma versão completa |
| A versão demorar por ter 28 itens | Um pacote jogável por etapa; ideia nova vai para "Fora da 1.1.0" |

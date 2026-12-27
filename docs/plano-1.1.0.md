# Plano da versão 1.1.0

Escrito em 27/12/2026 sobre o commit `b602e5e`. Continua o [plano.md](plano.md), que segue valendo para o que não está aqui.

**Objetivo:** uma partida que o jogador termina rindo, entende por que ganhou ou perdeu e quer repetir. A 1.1.0 melhora o julgamento que já existe; não cria modo novo.

**Como ler**
- **[Usuário]** foi pedido pelo usuário. **[Aprovado]** foi sugerido pelo Claude e aprovado por ele em 27/12/2026. **[Interno]** é ferramenta ou preparo de lançamento, que não muda o jogo.
- **P0** segura o lançamento, **P1** deve entrar, **P2** entra se sobrar tempo.
- Os caminhos partem de `jogo/Assets/TribunalZureta/`, salvo quando começam por `docs/`, `scripts/` ou `arte/`.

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
| 14 | Vozes nativas em inglês e espanhol | P2 | Plano anterior |
| 15 | Testar o som e o microfone dentro do jogo | P0 | Usuário |
| 16 | VSync | P1 | Usuário |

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

Nenhuma decisão de regra em aberto. Os textos novos (avisos da partida guiada, carimbos e mensagens do microfone) estão aqui como rascunho: o usuário lê todos antes do lançamento, junto com as traduções.

## O que a medição mostrou

As regras de verdade (`Nucleo/`) foram rodadas fora da Unity, sem LLM, com jogadas escolhidas pelo programa. O programa ainda não está no repositório; colocá-lo é o item 5.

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
- [ ] `arte/casos/gerar_casos.py`: posição `narrador` em `POS_TRIBUNAL` e eixo nos pés. O `Posicoes.uss` é gerado; não editar à mão
- [ ] `Tribunal.uxml`: elemento `narrador` depois de `objeto` e antes de `balcao`, para sair de trás dele
- [ ] `TribunalEmCena.cs`: um `Boneco` para ele, com entrar, sair e falar, só com `translate`, `scale` e `rotate`
- [ ] `JulgamentoEmCena.cs`: `LerAsync` recebe a expressão do narrador; separar "quem mexe a boca" em juiz, narrador ou ninguém
- [ ] Conferir se não cobre legenda, testemunha e barra de ações nos 20 casos

**Pronto quando**
- Teste PlayMode: visível durante a narração e o depoimento; escondido na fala do juiz, na da testemunha oculta e na vez do jogador
- Pular a narração, abrir o livro, sair no meio e continuar um julgamento guardado não o deixam preso na tela
- Mantém 60 quadros por segundo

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
- [ ] As três chaves em `textos.json`, nos idiomas do arquivo, conferindo a versão da Espanha
- [ ] `ApresentarAsync`: anúncio, depoimento e fecho. Usar `Textos.De(chave, _idioma)`, porque um julgamento guardado segue no idioma dele
- [ ] `LerAsync`: aceitar um nome de legenda já pronto
- [ ] Pular o depoimento pula também o fecho; o anúncio sempre sai
- [ ] Ouvir os 19 nomes de testemunha na voz da Leonor; "o ípsilon" e "o pôr do sol" são os mais arriscados

**Pronto quando**
- Teste PlayMode: a ordem é anúncio, depoimento, fecho e comentário do juiz, com a legenda certa em cada parte
- O texto entregue à LLM não muda: ela não recebe anúncio nem fecho

## 3. Elogio a uma peça deixa de virar ofensa
**P0.** "Sua toga é uma aquarela", "que bela balança" e "que papel magnífico" são lidos como `Ofender`, e o juiz adverte o réu.

**Causa provável, ainda não medida.** Em `direcao-<idioma>.json`, `Ofender` diz "ofende ou critica o juiz, **a toga, o tribunal** ou o regulamento", e `Elogiar` diz só "elogia o juiz". As peças só aparecem do lado da ofensa. Os exemplos também têm uma ofensa e nenhum elogio.

**Candidata A** (só a opção):
```json
{ "jogadas": { "opcoes": { "Elogiar": "elogia o juiz, a toga, os objetos dele, o tribunal ou o regulamento" } } }
```
**Candidata B:** a A, mais um exemplo de elogio a um objeto nas instruções.

**Tarefas**
- [ ] `scripts/testes-ia/candidatas/`: um arquivo por candidata
- [ ] Permitir `--direcao` no teste de jogadas: hoje ele só existe em `reacoes` e `partida` (`scripts/motor/Medicao.cs`)
- [ ] Escrever 24 frases novas: 8 elogios a peças, 8 ofensas a peças e 8 ironias ("que toga linda, achou no lixo?"). Metade para ajustar, metade para conferir
- [ ] Medir na Maritaca; se ganhar, traduzir e medir no Qwen

**Pronto quando**
- Pelo menos 7 dos 8 elogios e 7 das 8 ofensas são reconhecidos
- As outras jogadas não pioram: hoje, 103 de 108 em português e 38 de 41 em inglês e espanhol

## 4. Registro da partida
**P0. [Aprovado].** Jogar e dizer "achei injusto" não mostra o que ajustar. O registro mostra.

- Opção "Guardar registro das partidas", desligada por padrão. Um arquivo de texto por partida, na pasta de dados do usuário. Nada é enviado.
- **Por fala:** número, fase, segundos até responder, letras ou voz, texto do réu, jogada reconhecida, reação, provas, humor, nível, paciência, irritação, total e resposta do juiz com o tempo que levou.
- **No fim:** duração, pena, fala em que o total passou do limite, versão do jogo, idioma e juiz.
- O arquivo mostra o lado da testemunha oculta. **A tela continua sem mostrar**, como decidido.

**Tarefas**
- [ ] `Nucleo/Julgamento/`: montar o registro em C# puro, com teste
- [ ] `Jogo/`: gravar fora da thread principal; falha ao gravar nunca interrompe a partida
- [ ] Opção e botão "Abrir pasta" nas Opções
- [ ] Guardar só os 20 últimos

**Pronto quando** uma partida inteira gera um arquivo que explica a sentença sem abrir o código.

## 5. Simulador de equilíbrio
**P0. [Interno].** Trazer para o repositório a medição deste plano.

- [ ] `scripts/equilibrio/`: projeto .NET que compila `Nucleo/`, como `scripts/motor/`, sem Unity, LLM nem GPU
- [ ] Recebe um arquivo de regras, para comparar candidatas sem tocar no do jogo
- [ ] Mostra, por juiz e por perfil: penas, fala em que a causa foi ganha, falas jogadas e sessões encerradas pela paciência
- [ ] Mede também o recurso e o jogador que só ofende ou só suborna; este plano não mediu isso
- [ ] Depois do teste com pessoas, trocar as chances inventadas pelas do registro (item 4)

**Pronto quando** repete as tabelas deste plano, com diferença de até 2 pontos.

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

**Alternativa descartada:** diminuir o valor da boa jogada de 3 para 2. Ela é o melhor momento da partida e deve continuar pesando.

**Tarefas**
- [ ] Trava no núcleo, com testes nas duas jogadas e ao repetir um caso
- [ ] Simular os limites nos 20 juízes, já com 22 falas
- [ ] Atualizar `docs/jogo/tribunal.md`

**Pronto quando**
- Nenhum juiz absolve só com duas boas jogadas e falas neutras
- Todo juiz absolve quem faz as quatro jogadas do caso e acerta a testemunha oculta, seja qual for o lado dela
- No simulador, a absolvição média dos casos 14 a 20 é menor que a dos casos 1 a 6

**Cuidado com o save.** `Julgamento.Abrir` refaz a partida pelas regras atuais e descarta a que não termina no mesmo ponto. Mudar falas, roteiro ou trava pode descartar julgamentos pela metade. Carreira, casos e conquistas não são afetados. Avisar o jogador na tela, em vez de só no log, e dizer isso nas novidades.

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
- [ ] Trocar os números acima; o carregamento recusa um roteiro que não caiba no total
- [ ] Paciência: simular de novo, porque ela foi pensada para 34 falas e agora tem menos tempo para acabar
- [ ] `JulgamentoEmCenaTestes.cs` e `DesviosTestes.cs`: o 34 está fixo; usar `Balanco.Falas`
- [ ] Roteiros de teste com 33 falas em `scripts/testes-ia/` e o protótipo `jogar.py`: conferir se ainda servem
- [ ] `docs/jogo/tribunal.md`: trocar a duração e as falas da testemunha oculta. A piada da "metade de 69" sai

**Pronto quando** três pessoas terminam uma partida sem perguntar quanto falta.

## 8. Mostrar que a jogada funcionou
**P1. [Aprovado].** O painel mostra paciência, regras e irritação, mas nada diz se a defesa está convencendo. `Lance.BoaJogada` existe e a interface não usa.

- **Boa jogada:** martelada, um "Ooooh" da plateia e um carimbo na tela, com o nome do que aconteceu ("Prova derrubada!").
- **Falta:** o medidor que caiu pisca, para ligar a causa ao efeito.
- **Como está a causa:** a plateia muda em três estados (contra, dividida, a favor), sem número. Assim o jogador sabe se precisa arriscar mais.
- O lado da testemunha oculta continua secreto. O carimbo ao desmenti-la acabaria revelando: para ela, usar só a reação do juiz.

**Tarefas**
- [ ] Núcleo: três estados a partir de `Total` e dos limites, sem expor o número
- [ ] Som em `arte/som/gerar_som.py` e desenho pelos scripts de arte; sem letras no desenho, por causa dos idiomas
- [ ] Textos nos idiomas

**Pronto quando** alguém que nunca jogou diz, no meio da partida, se está ganhando ou perdendo, e acerta.

## 9. Primeira partida guiada
**P1. [Aprovado].** Não há explicação dentro do jogo. Quem chega não sabe que existe prova falsa, contradição ou segredo.

- Só no primeiro julgamento do save, com o Microfônio falando do jeito dele. Pode ser pulada e revista nas Opções.
- Quatro avisos curtos, cada um na hora em que serve:
  1. Na primeira vez: "Fale ou escreva. Vale quase tudo, menos ofender."
  2. Na primeira prova: "Uma das provas é falsa. Descubra qual."
  3. Depois do depoimento: "Esse depoimento tem um furo."
  4. Na primeira queda de paciência: "Se ela acabar, a sessão acaba."
- **Tarefas:** textos nos idiomas, uma marca no save e testes de que não aparece de novo.

**Pronto quando** alguém novo termina o caso 1 sem ajuda de fora.

## 10. Juízes
**P1.** Uma mudança por vez. Só entra a que melhora nas frases de conferência sem piorar os outros juízes.

- [ ] **Artigos do improviso.** `Combinam[Improvisar]` só tem o 42 e o 52. Cada juiz já cita cada artigo no máximo uma vez, mas os dois aparecem em quase toda partida. Escolher de 6 a 8 que combinem e medir de novo: a contagem antiga (110 de 156) estava exagerada
- [ ] **"Artigo oitenta" lido como artigo real.** `CitacaoAsync` aceita o artigo parecido que a LLM achou mesmo quando o réu disse um número que não existe. Se o número dito não existe, tratar como inexistente. É regra no código, sem LLM
- [ ] **Dubitônio** (2 de 8 no ajuste) e **Pavílio** (4 de 9): rever as linhas "Improviso" e "O que traz de volta" das fichas
- [ ] **Sortêncio** (4 de 9): dizer na ficha que aposta conta como oferta
- [ ] **Rimálio** quase não rima: testar duas falas rimadas de exemplo só para ele
- [ ] **Regras inventadas:** `cobrancas` continua em 0. Só ligar com no máximo 1 acusação injusta em 37 frases; hoje são 7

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

- A melhor fala sai de `FatosParaResumo`, que já ordena as jogadas por interesse.
- O filtro de palavrão vale para a imagem, mesmo no modo livre.

## 14. Vozes nativas
**P2.** Em inglês, as vozes dos juízes erram 14% das palavras, contra 4% do narrador. Escolher uma voz nativa masculina e uma feminina por idioma, refazer os 20 tons e medir. O espanhol ainda nem foi medido.

---

## 15. Testar o som e o microfone
**P0. [Usuário]:** "quero poder testar o microfone e o áudio na tela do jogo".

**Hoje.** As Opções deixam escolher a saída, o microfone e os volumes, mas não mostram se funcionam:
- Mudar o volume da voz toca um som de efeito, não uma voz.
- O microfone só é usado no julgamento. Quem escolheu o aparelho errado descobre na primeira fala, com "Não ouvi nada".

**Como fica.** Um botão "Testar som e microfone" nas Opções abre uma placa com duas partes. **[Aprovado]:** a mesma placa abre também no tribunal, quando o jogo não ouviu nada ou não achou microfone, sem gastar a fala nem contar silêncio.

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
- [ ] `Nucleo/Conversa/`: `MedidorDeEntrada`, em C# puro, com nível, pico e a classificação da tabela (nulo, baixo, bom, estourando). Os limites ficam como constantes e são ajustados com microfone de verdade
- [ ] Uma `IEscuta` que mede, guarda até 5 segundos e repassa o som à escuta do `Ouvido`, se houver. Assim `CapturaDeMicrofone` é usada sem mudança, e o teste passa pelo mesmo caminho da partida
- [ ] `Jogo/Menu/TesteDeSom.cs`: a placa, usada pelo menu e pelo tribunal; botões, foco por teclado e controle, e Esc para fechar
- [ ] `Menu.uxml` e `TelaDeOpcoes.cs`: botão novo ao lado de "Botões da partida". A placa das Opções tem 9 linhas e já é justa em 1080p; com esta, a do VSync (item 16) e a do registro (item 4) serão 12, então as linhas precisam ficar mais baixas (hoje, 72 px). `MenuInicialTestes` e `TelaDeBotoesTestes` contam as linhas e mudam junto
- [ ] Volume da voz: `MotorDoJogo` só o aplica em `LigarAsync`. Aplicar também quando muda nas Opções, senão o teste sai no volume antigo
- [ ] Transcrição ao vivo na placa, trocando o texto só quando `Parcial` muda
- [ ] Na partida, legenda "Você: …" assim que o microfone abre
- [ ] Fala do Microfônio pronta em áudio, por idioma, para o teste não depender da IA
- [ ] Textos nos idiomas

**Pronto quando**
- Testes EditMode do medidor, com som nulo, baixo, bom e estourado gerados no código
- Com microfone de verdade, a primeira palavra aparece em até 1 segundo, na placa e na partida
- Testes PlayMode, com captura falsa: a transcrição muda durante a fala, sem microfone, IA carregando, e fechar a placa no meio da gravação solta o aparelho
- Funciona com microfone de verdade no Linux e no Windows (item 11). Este PC não tem microfone: até lá, a parte de gravar fica **não testada**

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

**Tarefas**
- [ ] `RitmoDeQuadros.cs`: conta do N numa função testável; aplicar ao abrir, ao mudar a opção e quando o jogo troca de monitor
- [ ] `Opcoes.cs`, `Menu.uxml` e `TelaDeOpcoes.cs`: a opção, com texto nos idiomas
- [ ] Se a taxa do monitor não puder ser lida, deixar o VSync desligado e manter o limite de 60
- [ ] `RitmoDeQuadrosTestes`: hoje exige `vSyncCount` 0; passar a testar ligado, desligado e a tabela acima
- [ ] Atualizar a decisão em `docs/tecnico/padroes-codigo.md` (seção 9) e no `CLAUDE.md`

**Pronto quando**
- Num monitor de 60 Hz, a abertura passa sem cortes na imagem
- A resposta da LLM não fica mais lenta com o VSync ligado: comparar o tempo por fala com ele ligado e desligado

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
| 1. Correções | 1, 2, 3, 15 | O Microfônio aparece, anuncia o depoimento, elogio é elogio, e dá para testar som e microfone |
| 2. Medir | 4, 5 e as 3 partidas do usuário | Há registro das partidas e o simulador repete as tabelas |
| 3. Equilíbrio | 6 e 7 | O simulador passa nos critérios e o usuário joga de novo |
| 4. Clareza | 8, 9, 10, 16 | Três pessoas jogam e as metas são atingidas |
| 5. Lançar | 11, 12 | Pacote 1.1.0 aberto num PC limpo |
| Por último | 13, 14 | A ata sai como imagem; as vozes, só se der tempo |

Cada item vira um commit ou mais nesta branch, `versao-1.1.0`, com os testes EditMode e PlayMode passando.

## Fora da 1.1.0
- **Caso criado pela IA:** candidato à 1.2.0. Usa as mesmas regras, então vale acertar o equilíbrio antes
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
| O plano crescer | Ideia nova vai para "Fora da 1.1.0", a não ser que substitua um item |

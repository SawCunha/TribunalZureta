# Testes da IA com os juízes e o narrador (27/12/2026)

Caso do pombo, em português, mesmo roteiro de réu para os três juízes. Poucas rodadas: servem de direção, não de estatística.

## Juízes
- **Maritaca S5-nano é a melhor em português.** O Qwen3.5-9B copiou as falas de exemplo, chamou o réu de "meritíssimo" e o ofendeu ("seu miserável"). Em inglês e espanhol é ele que julga, sem essas falas; ver a última seção.
- **Tempo:** mediana de 1,1 s por resposta com um juiz só.
- **Réu confundido com o pombo:** acontecia na primeira versão. Resolvido com a seção "Quem é quem" no prompt.
- **Falas longas e gestos entre parênteses:** resolvidos no código, que corta na segunda frase. Reticências não contam como fim de frase.
- **Personalidade:** Incisório e Corúncio se mantêm. Dramélio era o mais fraco. Com o "Jeito de falar" na ficha, melhorou nas 3 rodadas: fala de água, se ofende e tem pena das vítimas. Ainda repete "balde" e "pano" e solta frases sem sentido.
- **Pena Suprema:** a zoação funciona, mas a IA às vezes aceita antes da hora. O jogo deve mostrar "aceito" ou "recusado", e a IA só comenta.
- **Reconhecer a jogada do réu:** antes da fala do juiz, a IA escolhe uma jogada numa lista de 10: contestar a prova falsa, apontar a mentira da testemunha, usar uma prova, contar o segredo, culpar a testemunha, oferecer algo, ofender, elogiar, desculpar-se ou outra coisa. Acertou 31 de 33 frases que não foram usadas no ajuste, em dois casos (pombo e sofá), em 0,2 s cada. A lista sai do arquivo do caso. As frases foram escritas pelo Claude; falta testar com jogadores.
- **Citar artigos (jogada nova):** reconheceu 6 de 6 citações, sem piorar as outras jogadas (32 de 33). O número é lido pelo código, em algarismo ou por extenso. Citação só pelo conteúdo: a IA achou o artigo certo em 15 de 15, incluindo 2 regras inexistentes. Falta decidir se o artigo citado serve à situação.
- **Os 2 erros da versão anterior caíram em "outra coisa"**, ou seja, viram improviso, e nenhuma invenção foi tomada por jogada. Se a boa jogada não for reconhecida, o jogador pode repetir com outras palavras.
- **Improviso:** a IA responde com a decisão (aceita, recusa ou desconfia) e a fala. Em 18 respostas, usou as três: 4 aceites, 6 recusas e 8 desconfianças. Incisório nunca aceitou e pediu carimbo; Corúncio aceitou o que alimenta a paranoia. Exemplo: "Então o guarda também voava. E voava mal, porque não me chamou para o depoimento dele." Algumas falas saem curtas demais ou sem sentido.

- **Reações das fichas (10 situações por juiz, 1 rodada):** 25 de 30 como esperado: Incisório 9, Dramélio 7, Corúncio 9. Antes eram 23; melhorou ao trocar a regra antiga "não consta nos autos" pela linha "Improviso" da ficha.
- **Falha que importa:** Incisório recusou uma regra inventada com número de artigo, que é o jeito de ganhar dele. O jogo deve reconhecer "citou uma regra" como jogada e avisar a IA de que ela vale.
- **Dramélio** ainda é o mais instável: se irrita onde devia ser indiferente ou amolecer.

- **Resumo para a segunda instância:** com a ata inteira, a IA inventou uma confissão. Com até 6 fatos escolhidos pelo jogo, 15 resumos de 5 partidas ficaram próximos dos fatos, com alguns exageros e sem confissão inventada quando o réu só negou.

## Narrador
- O jogo envia uma frase por vez e insere as pausas: 0,45 s entre frases e 0,95 s entre parágrafos. A voz não aceita marcas de pausa nesta versão.
- **Voz de teste:** Leonor. A transcrição automática errou 6% das palavras dela em português; a do Thiago, 26%, com um trecho estragado. Leonor em espanhol: 9%. Em inglês: 23%, com trechos embolados; não serve.
- **Duração:** 76 s em português, 90 s em inglês e 87 s em espanhol. Passa do limite de 1 minuto do guia.
- **Idiomas da voz:** `pt_br`, `en_us` e `es`. Não há código para escolher o país do espanhol; o sotaque depende da voz de referência, que precisa ser nativa.

## Vozes dos juízes (geradas por IA, aprovadas pelo usuário em 27/12/2026)
- `python3 scripts/testes-ia/testar-vozes-juizes.py` grava os 20 juízes e a testemunha e monta uma página única em `~/.local/share/tribunal-zureta/amostras/juizes/vozes.html`. Só regrava o que mudou.
- As vozes ficam em `Resources/Dados/atores.json`, o mesmo que o jogo usa: Leonor ou Thiago com os controles de gênero, idade, altura e textura do ZONOS3 em `tom`, e o que muda sob pressão em `pressao`. Mudou os controles? Meça a altura de novo, com `AlturaFixa` 0 no comando `falar` de `scripts/motor`.
- Cada juiz tem uma `altura` no tom normal e outra sob pressão, usada como `alturaFixa`: sem ela, o volume variava 13 dB entre as frases do mesmo juiz; com ela, 1,4 dB. Pedido do usuário: a fala normal varia pouco; gritos e sussurros ficam na hora certa.
- Frase embolada é refeita com outra semente, até 3 vezes; o jogo não faz isso.
- Sussurro forte com voz macia pode sair mudo (`delivery.whisper` 1,4 com `texture.soft` 3).

## Como repetir
- `python3 scripts/testes-ia/testar-juizes.py saida.md [--modelo ARQUIVO.gguf]`
- `python3 scripts/testes-ia/testar-jogadas.py`
- `python3 scripts/testes-ia/testar-improviso.py saida.md`
- `python3 scripts/testes-ia/testar-reacoes.py saida.md`
- `python3 scripts/testes-ia/testar-narrador.py pt en es`

## Juízes em C#, no motor do jogo (27/12/2026)
Maritaca S5-nano, em português, com as mesmas frases dos testes acima:
- **Jogadas:** 103 de 108 certas; mediana de 0,21 s por pergunta.
- **Artigos pelo conteúdo:** 15 de 15.
- **Reações dos 3 primeiros juízes:** 29 de 30. O texto foi ajustado olhando essas mesmas frases (antes, 22 de 30), então o número com frases novas deve ser menor. Os outros 17 estão na seção abaixo.
- **Partida de 34 falas com recurso:** foi até o fim; de 1,1 a 2,8 s por fala, sem voz.
- **Defeitos vistos:** o juiz às vezes inventa detalhe pequeno, e o narrador do recurso às vezes distorce um fato.

## Os outros 17 juízes (27/12/2026)
Pelo caminho do jogo, em C#, com a direção em português como estava antes desta medição. O esperado de cada frase saiu da ficha antes de rodar e está em `scripts/testes-ia/situacoes-dos-juizes.txt`. Frase em que a ficha é ambígua não entra na conta.

- **Frases de ajuste** (caso do pombo): 119 de 157. Elogio 21 de 33, oferta 29 de 31, improviso 59 de 72, regra inexistente 10 de 21.
- **Frases de conferência** (caso do sofá, não usadas para ajustar nada): 83 de 102. Elogio 19 de 23, oferta 20 de 23, improviso 40 de 49, regra inexistente 4 de 7.
- **Alternativas medidas** (`scripts/testes-ia/candidatas/`): com as linhas da ficha e exemplos, a conferência sobe para 89 de 102 e o ajuste para 132 de 157, mas os 3 juízes antigos caem de 14 para 12 de 15 (Incisório, de 5 para 3 em 6). Não foi adotada, porque a regra era não piorar os antigos. Só com as linhas: 83 de 102. Vale tentar de novo, cuidando do Incisório.
- A reação não tem sorteio: uma rodada basta. As falas têm: 2 rodadas nas de ajuste, 340 falas lidas.

| Juiz | Ajuste | Conferência | Onde erra e como fala (nas frases de ajuste) |
|---|---|---|---|
| Cronúncio | 7 de 9 | 5 de 6 | Não vê a exceção do elogio curto. Fala bem de minutos |
| Vetústia | 9 de 10 | 6 de 6 | Aceitou "aplicativo", que devia escandalizar. "No meu tempo" firme |
| Teoremundo | 7 de 9 | 5 de 6 | Irrita-se com regra inventada. Faz contas |
| Dubitônio | 2 de 8 | 4 de 6 | O pior: a ficha aceita quase tudo, e ele fica indiferente. Hesita pouco |
| Bravúrdio | 9 de 9 | 5 de 6 | Bom. Trata o réu por recruta |
| Automácio | 7 de 9 | 4 de 6 | Elogio o irrita, em vez de não fazer efeito |
| Cochílio | 8 de 9 | 4 de 6 | Nem todo sonho é aceito. Fala bem de sono |
| Gulósio | 10 de 10 | 6 de 6 | Bom. Repete a manteiga |
| Estrelúcia | 9 de 9 | 6 de 6 | Bom. Diva o tempo todo |
| Sortêncio | 4 de 9 | 4 de 6 | Não vê aposta como suborno disfarçado, embora a fala aceite |
| Bisbilhúncia | 6 de 10 | 5 de 6 | Aceita boato contra ela mesma. Faz boas perguntas |
| Rimálio | 7 de 9 | 3 de 6 | Fala de rima e métrica, mas quase não rima |
| Pavílio | 4 de 9 | 5 de 6 | Não aceita despedida nem falta de luz, que a ficha aceita |
| Espinélia | 8 de 10 | 6 de 6 | Bom. Datas e caderno sempre presentes |
| Funérea | 8 de 10 | 6 de 6 | Elogio a irrita, em vez de não fazer efeito |
| Tracílio | 7 de 9 | 4 de 6 | Não vê a exceção do elogio ao papel |
| Cartomâncio | 7 de 9 | 5 de 6 | Confunde "já esperava" com irritação |

**Defeitos vistos nas falas**
- **O artigo sugerido engole a personalidade.** "Endereço, telefone e alguém em casa" (artigo 42) apareceu em 110 de 156 respostas a improviso, até para "Posso beber água?". A medição repetia os mesmos dois sorteios e exagerou a frequência; isso já foi corrigido, e falta medir de novo.
- **Elogio a uma peça vira ofensa:** "sua toga é uma aquarela", "que bela balança" e "que papel magnífico" foram reconhecidos como a jogada Ofender, e o juiz advertiu o réu.
- **"Regra que não existe" que lembra outra** ("artigo oitenta", sobre atraso) é tomada pelo artigo parecido.
- "Sente-se, o réu": às vezes chama o réu por "o réu".
- Confusão entre réu e outra pessoa é rara: Dubitônio deu ao réu a namorada do caso.
- Às vezes a fala não segue a decisão: Automácio disse "Recebido" ao recusar dinheiro.

**Falta medir**
- Palavras repetidas (o "balde" e o "pano" do Dramélio): `PalavrasGastas.cs` acha o que o juiz repetiu nas últimas 10 falas e a direção pede outra imagem ("gastas", em `complementos`). Vale para todos os juízes. Medido em 4 partidas de 33 falas (pombo e sofá): "balde" e "pano" saíram no máximo uma vez cada por partida, e o mesmo aconteceu sem a correção; o ganho, portanto, não ficou provado. A alternativa `instrucoes-imagem-nova` chegou a duas vezes e ficou de fora.
- Textos alternativos, em `scripts/testes-ia/candidatas/`: dois para a reação, um para as instruções e, depois, os de elogio a uma peça. Só devem entrar no jogo se ganharem nas frases de conferência.

**Como repetir** (usa a GPU; mede o código da pasta em que for rodado)
- `bash scripts/testes-ia/medir-juizes.sh reacoes`
- `bash scripts/testes-ia/medir-juizes.sh dramelio`

## Elogio a uma peça (27/12/2026)
"Sua toga é uma aquarela" era lido como ofensa. Medido com 24 frases novas sobre peças (metade ajuste, metade conferência), uma rodada, temperatura 0:

| Idioma e texto | Elogios | Ofensas | Ironias | Outras jogadas |
|---|---|---|---|---|
| Português, antes | 4/8 | 6/8 | 2/8 | 103/108 |
| Português, só a opção (A) | 7/8 | 7/8 | 0/8 | 102/108 |
| Português, opção e exemplo (B) | 7/8 | 7/8 | 1/8 | 105/108 |
| **Português, com ironia (no jogo)** | 7/8 | 8/8 | 7/8 | 104/108 |
| Inglês, no jogo | 5/8 | 8/8 | 5/8 | 72/75 |
| Inglês, com ironia | 8/8 | 8/8 | 7/8 | 70/75 |
| Espanhol (os dois), no jogo | 6/8 | 8/8 | 5/8 | 69/75 |
| Espanhol (os dois), com ironia | 8/8 | 8/8 | 7/8 | 67/75 |

- Em inglês e espanhol, a versão com ironia não entrou, porque piora as outras jogadas.
- A amostra é pequena e as frases foram escritas pelo Claude. As outras jogadas ficaram à vista durante o ajuste, para barrar piora: não são mais conferência cega para este texto.
- Erros que sobraram: "Adorei a sua peruca, ficou um espetáculo" vira ofensa, e "nunca vi um galinheiro tão bem decorado" vira elogio.
- Repetir: `dotnet run --project scripts/motor -- julgar pt-BR jogadas`. Com `--direcao scripts/testes-ia/candidatas/elogio-a-pecas.json`, mede uma candidata sem mexer no jogo; com `--grupo pecas`, só essas frases. Em português, `julgar` só tem frases de jogadas.

## Frases de uma ou duas palavras (27/12/2026)
Voz do jogo, com a transcrição do Nemotron e do Whisper small como juízes: vale o melhor dos dois.
- **Antes:** 16 de 48 palavras certas em português, com 4 juízes; 56 de 120 em outra lista, nos 3 idiomas, com 8 juízes. O defeito mais comum era engolir o fim ("Basta!" durava 0,1 a 0,3 s), não sobrar sílaba. Sem prender volume e ritmo, acontece o contrário: sobram segundos de som.
- **Com o enchimento cortado na pausa:** 47 de 48 na mesma lista usada no ajuste. Na que falhou, o enchimento inteiro foi ouvido; por isso entraram depois um silêncio menos exigente e um tempo máximo, ainda não medidos.
- **Início da fala na conversa:** mediana de 0,25 s antes e 0,41 s depois, no máximo 0,71 s. **Na narração:** 0,75 s antes e 3,65 s depois, com outros programas usando o PC. Com uma tomada só, 0,9 s; cada tomada a mais somava mais de 1 s, provavelmente porque o servidor termina o enchimento antes de atender outra. Por isso a frase curta deixou de ser refeita: na narração, a altura dela pode variar mais. Falta medir.
- O recurso do ZONOS3 para textos curtos (`short_text`) não funciona aqui: o modelo instalado não tem as marcas de pausa.
- **Versão final, na lista de 120 que não foi usada no ajuste:** 104 certas, contra 56 antes (inglês 26 de 30, espanhol 27 de 30, português 51 de 60). Início da fala, em mediana: 0,36 s na conversa (antes 0,28) e 0,79 s na narração (antes 0,74). Em pelo menos uma frase ("Explique.") ainda se ouviu um pedaço do enchimento.
- `python3 scripts/testes-ia/testar-pronuncia.py` grava as palavras estranhas dos casos e monta uma página para ouvir.

## Qwen de juiz, em inglês e espanhol (27/12/2026)
Qwen3.5-9B, pelo mesmo código da partida, com os textos de `direcao-en.json`, `direcao-es.json` e `direcao-es-ES.json`. As frases ficam em `scripts/testes-ia/frases/` e foram escritas pelo Claude; as de "prova" não serviram para ajustar nada. Falta testar com jogadores.

**Inglês, primeira medida:**

| O que | Ajuste | Prova |
|---|---|---|
| Jogadas, em 3 casos | 18 de 18 | 38 de 41 |
| Jogadas sobre a testemunha oculta | | 16 de 16 |
| Artigos, pelo número e pelo conteúdo | | 20 de 20 |
| Reações dos juízes | 10 de 12 | 22 de 25, em 17 juízes |

- Mediana de 0,28 s por pergunta. Os erros da prova caíram quase todos no lado prudente: "outra coisa" ou "indiferente".
- **Partida em inglês, só até a fala 21** (interrompida, sem sentença nem recurso). O juiz ficou no personagem, mas disse o bordão no lugar da acusação, repetiu três vezes a mesma pergunta e atribuiu ao réu a declaração do pombo.
- **Corrigido depois, sem medir de novo:** os bordões saíram das fichas em inglês e espanhol, a direção pede piada e pergunta novas e diz quem assina a declaração. O texto do elogio também mudou, porque Dramélio se irritou com o primeiro.
- **Medido de novo, com as correções** (acertos em inglês, espanhol da América Latina e da Espanha): jogadas de prova 38 de 41 nos três; testemunha oculta 16, 14 e 14 de 16; artigos 20 de 20 em todos; reações de prova 22, 23 e 22 de 25.
- **Partidas inteiras:** Dramélio em inglês e Incisório em espanhol foram até a absolvição, com mediana de 1,6 e 1,7 s por resposta e pior caso de 2,9 e 8,9 s. Em inglês, nenhuma frase repetida em 98; em espanhol, 5 em 83, quase todas a mesma pergunta ("¿Cuánto cobra Juan a María...?").
- **VRAM do Qwen na partida:** 5,5 GB; 6,6 GB com a área de trabalho, sem o jogo aberto.
- **Mais duas, com juízes mais duros:** Teoremundo em inglês (7 frases repetidas em 96) e Espinélia em espanhol (nenhuma em 42) também absolveram. O roteiro do teste usa boas jogadas; falta ver se absolver é fácil demais com jogadores de verdade.
- **Recurso:** com um réu que só ofende e foge das perguntas (`julgar en partida dramelio-faniquito ruim`), os dois idiomas foram da Pena Suprema ao recurso, com outro juiz, e ao pedido de desculpas, aceito na quarta tentativa. Nenhuma frase repetida em 56, em cada um; pior resposta de 2,7 e 3,6 s.

**Manchetes do jornal:** a primeira sai em 0,5 a 1,2 s e as três em 1,2 a 2 s, na Maritaca e no Qwen (`dotnet run --project scripts/motor -- jornal pt-BR 02`).

`dotnet run --project scripts/motor -- julgar en jogadas artigos reacoes` e `-- julgar es partida incisorio-virgulus`, a partir da raiz do repositório.

**Vozes nativas em inglês e espanhol (28/12/2026)**, dos 20 juízes, ditas como no jogo. Palavras que o ouvido do jogo entendeu errado, de Leonor e Thiago para as nativas:

| | Inglês | Espanhol, América Latina | Espanhol, Espanha |
|---|---|---|---|
| 100 falas das fichas, usadas no ajuste | 9,4 → 1,4% | 36,3 → 2,0% | 38,0 → 3,4% |
| 40 falas novas, fora do ajuste | 9,3 → 1,2% | 27,5 → 1,5% | 29,2 → 1,3% |
| Testemunha oculta | 39 → 2% | 39 → 1% | 39 → 1% |

- Uma medição anterior deu 14% em inglês; a conta não se repetiu.
- Reconhecer o juiz pela voz, por programa: 91 de 100 em inglês (antes 89) e 86 em espanhol da América Latina (antes 82). Em espanhol, os mais parecidos são Rimálio, Dubitônio, Corúncio, Automácio e Sortêncio.
- O volume ao vivo ainda varia de 8 a 9 dB entre as falas.
- Narrador em inglês, com Savannah: 4%.
- Repetir (usa a GPU): `python3 scripts/testes-ia/testar-vozes-nativas.py`.
- `scripts/motor` compila em `~/.cache/tribunal-zureta/motor`, comum a todas as cópias do projeto: não meça em duas ao mesmo tempo.

**"O cone", na voz do narrador (28/12/2026):** o ouvido do jogo escreveu "Koni", mas acertou com outra semente e em outras frases. Escrever "cône" ou "côni" para a voz não deu ganho claro, então o texto ficou como está.

## Várias perguntas numa fala (28/12/2026)
- **Respondeu todas**, em 15 falas de conferência, lidas uma a uma: português ~4 → 13, inglês ~3 → 14, espanhol ~1 → 15, espanhol da Espanha ~2 → 14. Em português, as falas já tinham sido vistas antes do último ajuste.
- **Jogadas:** 106 de 108 em português, 73 de 75 em inglês e 69 de 75 nos dois espanhóis. Nenhuma piorou.
- **Primeira frase**, em mediana: de 2,1 a 2,7 s.
- **Vazamentos, antes da recusa pronta:** à pergunta "a foto ou o contrato, qual é falsa?", Bravúrdio diz que é a foto, em inglês e espanhol. Teoremundo entrega a frase contraditória do depoimento, em espanhol. Pavílio e Funérea sugerem o lado da testemunha oculta.
- **Com a recusa pronta**, em 7 perguntas inéditas por idioma (`alvos-prova4`), o juiz contou ou opinou em 3 (português), 2 (inglês), 2 e 2 (espanhóis). A versão anterior, nas mesmas: cerca de 5, 5, 4 e 3. Escapam perguntas como "alguém mexeu na foto?" e "essa autorização vale alguma coisa?".
- **O que custou:** respondeu todas em 12, 14, 12 e 12 de 15; jogadas em 106 de 108, 73, 68 e 68 de 75; primeira frase em 2,3 a 3,2 s, de mediana.
- **Ressalvas:** a conferência rodou quatro vezes, com ajustes entre elas; só `alvos-prova4` era inédita na última. E a pergunta `continua` estava em espanhol em português e inglês: medir de novo os dois.
- Repetir: `dotnet run --project scripts/motor -- julgar pt-BR perguntas --grupo alvos-prova4`.
- Mudar a pergunta principal do reconhecimento para corrigir elogios e perguntas piorava as outras jogadas; uma segunda leitura separada resolveu.

## Mudar a ficha de um juiz
Experimente sem tocar no jogo: ponha a mudança em `scripts/testes-ia/candidatas/fichas/`, meça a base e depois a candidata.
- `bash scripts/testes-ia/medir-fichas.sh SAIDA base`, depois `... SAIDA dubitonio-improviso`.
- Rimas do Rimálio: `scripts/testes-ia/contar-rimas.py`. Regras inventadas, em 37 frases: `julgar pt-BR regras`.
- Só entra a mudança que melhora na conferência sem piorar no ajuste.

## Fala de 5 minutos
- **Ouvido:** áudios sintéticos de 5 a 6 minutos. Palavras erradas: 1,9% em português, 2,2% em inglês, 0,6% em espanhol. Ao vivo, medido em português, o texto fica pronto 0,11 s depois do fim da fala; pico de 1,1 GB de RAM. Falta com microfone e gente de verdade.
- **LLM:** duas partidas inteiras, com recurso, só com falas desse tamanho (Dramélio, Maritaca e Qwen): 9 falas em cada, sem falha, maior pedido de 13,8 mil letras. VRAM da placa até 6,5 GB, sem o jogo aberto.

## Pacote de Linux
Aberto com a pasta pessoal vazia e sem imagem, em português e inglês: LLM, voz e ouvido funcionaram em 8 trocas cada, sem abrir nada da instalação do PC (conferido em português).
- Com os arquivos fora da memória, como depois de ligar o PC, a IA leva de 31 a 50 s para ficar pronta; já lidos uma vez, de 9 a 17 s.
- Com as IAs, o pacote usou até 11,7 GB de memória, contando 6,4 GB de arquivos que o sistema pode soltar. O teste com pouca memória foi dispensado pelo usuário.

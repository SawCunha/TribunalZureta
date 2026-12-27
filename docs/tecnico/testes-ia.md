# Testes da IA com os juízes e o narrador (27/12/2026)

Caso do pombo, em português, mesmo roteiro de réu para os três juízes. Poucas rodadas: servem de direção, não de estatística.

## Juízes
- **Maritaca S5-nano é a melhor em português.** O Qwen3.5-9B copiou as falas de exemplo, chamou o réu de "meritíssimo" e o ofendeu ("seu miserável"). Falta testá-lo em inglês e espanhol, sem falas de exemplo no prompt.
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
- **Reações dos 3 primeiros juízes:** 29 de 30. O texto foi ajustado olhando essas mesmas frases (antes, 22 de 30), então o número com frases novas deve ser menor. Os outros 17 não foram medidos.
- **Partida de 34 falas com recurso:** foi até o fim; de 1,1 a 2,8 s por fala, sem voz.
- **Defeitos vistos:** o juiz às vezes inventa detalhe pequeno, e o narrador do recurso às vezes distorce um fato.

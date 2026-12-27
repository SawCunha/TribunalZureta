# Guia para adaptar casos e juízes

Idiomas: `en` (inglês dos Estados Unidos), `es-419` (América Latina, neutro) e `es-ES` (Espanha). Referência de tom: `02-pombo-aluguel/`.

## Regra principal
Adaptar, não traduzir ao pé da letra. A frase tem de parecer escrita naquele idioma e ter graça nele. Se a piada depende do português, trocar por outra com a mesma função no mesmo lugar.

**Não pode mudar:** quem fez o quê, a contradição de cada depoimento, qual prova é falsa e a sua brecha, a quantidade e a ordem de fatos, provas, defesas e perguntas, e o que cada pena manda fazer.

- **Burocracia:** usar a do lugar. "Boleto" vira `bill` ou `factura`; condomínio vira `HOA` ou `gastos de comunidad` (Espanha). Órgão, sigla e marca brasileiros viram algo genérico.
- **Retomadas:** a piada que volta (na narração, na prova, no segredo) usa a mesma palavra nas três vezes.
- **Contradição e Chave:** a chave repete o que está no depoimento adaptado, porque a IA a usa para reconhecer a jogada.
- **Ouvir:** a narração tem de 90 a 140 palavras; a testemunha oculta, de 45 a 90; a entrada dela, de 20 a 35. Em espanhol, até 10% a mais. Frases curtas, sem algarismos, siglas nem parênteses no que é falado.
- **Acidez** no sistema, nunca em grupo de pessoas nem no jogador. Sem palavrão nem crime grave.
- **Os dois espanhóis são escritos à parte:** vocabulário, tratamento e piadas próprios. Na América Latina, `ustedes` e palavras de todos os países; na Espanha, `vosotros` quando couber e o pretérito perfeito para o que é recente. Sem gíria de um país só no `es-419`.

## Tratamento do réu e do juiz
- O réu é o jogador, de gênero desconhecido. Inglês: `the Defendant`, com `they`. Espanhol: `el Bandido` em Fatos, Provas, Segredo e Defesas; no que é falado, `la parte acusada` ou uma frase sem gênero.
- Ao juiz: `Your Honor`; `Su Señoría` (es-419); `Señoría` (es-ES).
- Vetústia, Estrelúcia, Bisbilhúncia, Espinélia e Funérea são juízas: `she`, `la jueza`. Os outros, `he`, `el juez`.
- Nome de juiz não muda, nem os acentos. O jogo procura por ele.

## Glossário
| Português | en | es-419 e es-ES |
|---|---|---|
| Bandido, réu | Defendant | Bandido / parte acusada |
| Pena mínima, máxima | minimum, maximum sentence | pena mínima, máxima |
| Pena Suprema | Supreme Sentence | Pena Suprema |
| absolvido, condenado | acquitted, convicted | absuelto, condenado |
| autos | case file, the record | expediente, autos (es-ES) |
| toga, martelo | robe, gavel | toga, mazo |
| Regulamento, artigo | Rulebook, Article | Reglamento, Artículo |
| brecha | loophole | grieta |
| biombo, voz disfarçada | screen, disguised voice | biombo, voz distorsionada |
| suborno | bribe | soborno |

## Títulos do arquivo de caso
O jogo lê o arquivo, então os títulos são exatos. A ordem das seções é a do português.

| pt-BR | en | es-419 e es-ES |
|---|---|---|
| `# Caso NN: ...` | `# Case NN: ...` | `# Caso NN: ...` |
| `Situação:` | `Status:` | `Situación:` |
| `- **Crime:**` | `- **Crime:**` | `- **Delito:**` |
| `- **Pena mínima:**`, `máxima` | `- **Minimum sentence:**`, `Maximum` | `- **Pena mínima:**`, `máxima` |
| `- **Pena Suprema:** sim` / `não` | `- **Supreme Sentence:** yes` / `no` | `- **Pena Suprema:** sí` / `no` |
| `## Narração` | `## Narration` | `## Narración` |
| `## Depoimento do pombo` | `## The pigeon's statement` | `## Declaración de la paloma`, `del cono` |
| `**Brecha:**` | `**Loophole:**` | `**Grieta:**` |
| `## Testemunha oculta` | `## Hidden witness` | `## Testigo oculto` |
| `### Testemunha 1: quem é` | `### Witness 1: ...` | `### Testigo 1: ...` |
| `**Entrada:**` | `**Entrance:**` | `**Entrada:**` |
| `#### Contra 1`, `Favor 1`, `Neutro 1` | `#### Against 1`, `For 1`, `Neutral 1` | `#### En contra 1`, `A favor 1`, `Neutral 1` |
| `**Chave:**` | `**Key:**` | `**Clave:**` |
| `## Fatos` | `## Facts` | `## Hechos` |
| `## Provas` (`Sim`, `**Falsa**`) | `## Evidence` (`Yes`, `**False**`) | `## Pruebas` (`Sí`, `**Falsa**`) |
| `## Segredo do Bandido` | `## The Defendant's secret` | `## Secreto del Bandido` |
| `## Caminhos de defesa` | `## Lines of defense` | `## Caminos de defensa` |
| `## Perguntas do juiz` | `## Judge's questions` | `## Preguntas del juez` |
| `## Ganchos por juiz` | `## Hooks by judge` | `## Ganchos por juez` |
| `## Desfechos` | `## Endings` | `## Desenlaces` |
| `## Jornal` (pode faltar) | `## Newspaper` | `## Periódico` |
| `**Vitória:**` | `**Victory:**` | `**Victoria:**` |
| `**Pena mínima cumprida:**`, `máxima` | `**Minimum sentence served:**`, `Maximum` | `**Pena mínima cumplida:**`, `máxima` |
| `**Abertura do recurso:**` | `**Appeal opening:**` | `**Apertura de la apelación:**` |
| `**Vitória no recurso:**` | `**Victory on appeal:**` | `**Victoria en la apelación:**` |
| `**Derrota no recurso:**` | `**Defeat on appeal:**` | `**Derrota en la apelación:**` |

Conferir: `python3 scripts/gerar-casos.py --conferir en 01 02`. O comando não grava nada.

## Juízes
Cada ficha ganha `en.md`, `es-419.md` e `es-ES.md` ao lado de `ficha.md`, com os mesmos itens na mesma ordem. Mudou uma? Rode `python3 scripts/gerar-juizes.py`.
- O juiz é **sempre culto**, em qualquer idioma, e tem de ser reconhecido só pela fala.
- Bordões e falas de exemplo são adaptados até ficarem naturais e curtos: até 2 frases. O bordão de abertura e o de sentença são ditos em voz alta.
- O jeito de falar que depende do português (rima, mania de palavra, pontuação) é refeito com os recursos do idioma.

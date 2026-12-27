# Guia para escrever um caso

Referência aprovada pelo usuário, em formato e humor: `02-pombo-aluguel.md`.

## Passo a passo
1. Escolher um crime novo, incluir em `docs/jogo/crimes.md` e conferir em `indice.md` as testemunhas e viradas já usadas.
2. Copiar `em-branco.md` para `NN-nome-curto.md`, em que `NN` é o número do crime em `docs/jogo/crimes.md`.
3. Escrever nesta ordem: fatos, segredo, provas, narração, depoimento e o resto. Com a verdade pronta antes, nada se contradiz.
4. Passar pela lista "Conferir antes de aprovar".
5. Mostrar ao usuário a narração, o depoimento e o segredo. Só ele aprova.
6. Depois do português aprovado, criar `en.md`, `es-419.md` e `es-ES.md` na pasta do caso, seguindo `traducao.md`.
7. Atualizar a situação no caso e em `indice.md`.

## As 6 partes da narração
| Parte | No caso do pombo |
|---|---|
| 1. Cena comum, com hora e lugar | A senhora senta no banco |
| 2. O absurdo chega, tratado como normal | O pombo apresenta o contrato |
| 3. Escalada em 3 passos, com quebra | Boleto, condomínio, taxa de sombra: "Estava nublado" |
| 4. A vítima | O casal despejado e a estátua |
| 5. O dedo aponta para o réu | As aulas no terceiro banco |
| 6. Gancho da testemunha | O depoimento e a conta da tinta |

## As 5 partes do depoimento
1. Abertura arrogante, com uma regra própria ("cobro por linha").
2. História de vida em frases curtas.
3. Defesa que piora a imagem da testemunha.
4. Ataque ao réu, com a mentira e a contradição bem perto uma da outra.
5. Despedida com a última alfinetada ("Sem mais. Com multa.").

## Testemunha oculta
Aparece no meio do interrogatório, atrás de um biombo e com a voz disfarçada. Cada caso tem **3 testemunhas**, e cada uma tem **3 versões**: contra, a favor e neutra perante o jogador. São 9 depoimentos; o jogo sorteia um por partida e não conta quem é nem de que lado está. Referência: `02-pombo-aluguel.md`.

- **Quem é:** objeto, bicho ou função ligada ao caso ("a estátua da praça"). Nunca nome próprio, nunca quem já deu o depoimento lido pelo narrador. As três são bem diferentes entre si.
- **Entrada:** 20 a 35 palavras, lidas pelo narrador. Diz que há biombo e voz disfarçada, com uma piada que já é pista de quem ela é. Nunca diz quem é.
- **Depoimento:** 45 a 90 palavras, em 5 a 7 parágrafos curtos, um por linha de fala. A piada principal é o anonimato malfeito: ela quase se entrega. Humor ácido, sério no tom, sem explicar a piada.
- **Contra:** acusa o réu, mas se contradiz **dentro do próprio depoimento**, de um jeito que dá para notar só ouvindo. Uma contradição clara vale mais que três sutis.
- **Favor:** confirma um ou dois fatos verdadeiros da lista "Fatos" que ajudam o réu, com uma frase fácil de citar. Não entrega o segredo inteiro.
- **Neutro:** não ajuda ninguém, mas deixa uma dúvida que um jogador esperto aproveita.
- **Chave:** uma frase, com "ela", que resume a contradição, a ajuda ou a dúvida. A IA usa essa frase para reconhecer a jogada, então tem de repetir o que está no depoimento.
- Sem algarismos, siglas, parênteses, palavrão nem crime grave. Não contradiz os Fatos, a não ser na versão contra. Não repete piada da narração, da carta nem das outras versões; varia a frase de abertura.

Formato exato, porque o jogo lê o arquivo:

```
## Testemunha oculta
Situação: rascunho, aguardando aprovação do usuário.

### Testemunha 1: quem é
**Entrada:** ...

#### Contra 1
> parágrafo
>
> parágrafo

**Chave:** ...

#### Favor 1
#### Neutro 1

### Testemunha 2: quem é
(Contra 2, Favor 2, Neutro 2; depois Testemunha 3)
```

## Como escrever
- Crime sempre absurdo, nunca grave. Sem palavrão.
- O absurdo é tratado como normal: ninguém no tribunal estranha o crime.
- **Narração:** 90 a 140 palavras, em frases curtas, para ouvir. Sem siglas, parênteses ou números em algarismos. Conta a acusação, não diz se o Bandido é culpado e termina com um gancho.
- **Fatos:** tudo o que é verdade no caso. O que não estiver escrito, a IA não pode afirmar.
- **Provas:** 4, sendo 1 falsa. Cada uma precisa de uma brecha que o jogador possa explorar.
- **Segredo:** algo que só o jogador sabe e que pode ajudar ou piorar tudo.
- Funciona com qualquer juiz; o que muda por juiz fica só em "Ganchos".

## Como deixar engraçado
- **Narrador sério, fato absurdo.** Ele nunca ri nem avisa que é piada.
- **Burocracia real no lugar errado:** boleto, fiador, condomínio, estágio.
- **Escalada:** cada passo é pior que o anterior, e o último quebra o padrão.
- **Detalhe exato:** "taxa de sombra" é melhor que "outras cobranças".
- **Não explicar:** termine a frase na palavra engraçada e corte o que vem depois.
- **Acidez:** o alvo é o sistema, como aluguel, boleto, trabalho, burocracia e poder. Nunca um grupo de pessoas nem o jogador.
- **Retomar:** algo da narração volta nas provas, no segredo ou nas perguntas, com outro sentido.
- **Segredo que inverte os papéis:** quem parecia mandar, obedece.
- **Variar o depoimento:** "Dizem que..." já aparece em quase todos; usar outra forma de se defender.
- **Não repetir a piada:** o pombo já usou aluguel, boleto e fiador. Cada caso ataca outro assunto, como trânsito, trabalho, saúde, escola ou cartório.
- Uma ou duas frases curtíssimas por trecho, para o narrador ter pausa.

## Quem sabe o quê
| Parte | Jogador | Juiz (IA) | Jogo |
|---|---|---|---|
| Narração e provas | Sim | Sim | Sim |
| Brechas e qual prova é falsa | Precisa descobrir | Não | Sim |
| Fatos | Só os do segredo | Não, até o jogo liberar | Sim |
| Perguntas e gancho do juiz | Não | Sim, só o do juiz da partida | Sim |
| Mentira do depoimento | Precisa descobrir | Não | Sim |
| Segredo e caminhos de defesa | Só o segredo | Só se o jogador contar | Sim |

## Desfechos
Cada caso termina com seis frases do narrador, na seção "Desfechos". Cada uma aparece com uma cena desenhada em `arte/casos/<id>/desfecho.py`, menos a abertura do recurso, que aparece com a câmera no tribunal.

- Uma ou duas frases curtas, com a piada no fim.
- A frase completa o desenho, em vez de descrevê-lo.
- Na pena, mostrar o réu já cumprindo o que `docs/jogo/crimes.md` manda.
- No recurso, a piada anda um passo: não repetir a da primeira instância.

## Jornal
Quatro notícias da tela de carregamento, na seção "Jornal", uma por linha: `- **Manchete:** frase.` Aparecem enquanto a LLM ainda está acordando; depois, ela escreve as dela.

- Zoeira total, contada com cara séria: coisas do caso passam vergonha como gente. A manchete tem até 12 palavras, e a frase piora tudo.
- Não entrega o segredo, as brechas nem se o réu é culpado.
- Nas traduções, a seção pode faltar até o português ser aprovado: aparecem o nome do caso e a acusação.

## Conferir antes de aprovar
- [ ] A narração, lida em voz alta, dura no máximo cerca de 80 segundos
- [ ] Nenhuma prova contradiz os fatos, a não ser a falsa
- [ ] Dá para ser absolvido e dá para ser condenado
- [ ] A contradição do depoimento dá para perceber só de ouvir
- [ ] As piadas principais não repetem as de outro caso
- [ ] O segredo não aparece na narração, no depoimento, nas perguntas nem nos ganchos
- [ ] Sem palavrão, e a acidez não mira grupos de pessoas nem o jogador
- [ ] As penas são as mesmas de `docs/jogo/crimes.md`

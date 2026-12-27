# Juiz e Bandidos da IA

Os personagens (nomes, personalidades e histórias) **ainda serão construídos com o usuário**. Não criar nem usar nomes por conta própria.

## Decidido (27/12/2026)
- **Palavrão** só com o filtro livre, opção do jogador (`docs/tribunal.md`). O filtro fica no código do jogo, porque só pedir à IA falhou no teste.
- **Sotaque do país do idioma.** Em PT-BR, sempre brasileiro. Cada idioma precisa de uma voz de referência nativa.
- **Juiz:** sempre culto, em qualquer idioma.
- **Clima e regras:** cada juiz tem o seu clima e o seu nível inicial de seguir as regras; ver `docs/tribunal.md`.
- **Bandido:** culto ou com gírias, conforme o personagem.
- **Sotaque em PT-BR:** aprovado pelo usuário nas amostras do ZONOS3-Mini. As vozes prontas (Leonor e Thiago) são só para teste; as do jogo precisam de gravação autorizada.

## Proposto, a aprovar
A IA **interpreta**; o jogo **decide**. No teste, a Maritaca inventou álibi, confessou e deu a sentença sozinha. Por isso:
- O jogo guarda os fatos, as provas e a fase do julgamento.
- A cada fala, a IA recebe só o que o personagem sabe e a emoção do momento, e devolve até 2 frases.
- O jogo filtra a fala antes de mostrar e falar.
- Confissão e sentença só acontecem quando o jogo libera.

## O que definir para cada personagem
- Nome, idade e aparência
- Personalidade e jeito de falar (bandido: culto ou gírias)
- O que quer e o que esconde
- O que o irrita e o que o faz ceder
- Voz: gênero, tom normal e tom sob pressão

## Imagens (aprovadas pelo usuário em 27/12/2026)
Prévia com todas em `arte/personagens/previa.svg`. Cada expressão tem boca fechada e boca aberta (`-fala`); trocar entre elas com `SaidaDeVoz.Nivel`.

| Personagem | Expressões |
|---|---|
| Incisório | `calmo`, `feliz` (burocracia), `irritado` (amassa), `sentenca` |
| Dramélio | `calmo`, `emocionado` (transborda), `ofendido` (ferve), `sentenca` |
| Corúncio | `calmo`, `desconfiado`, `gelado` (sob pressão), `sentenca` |
| Narrador | `calmo`, `lendo` (narração e cartas) |

**Narrador:** microfone de rádio antigo, de terno e gravata-borboleta, com cara séria. Ainda sem nome.

## Juízes em construção
**Quantidade:** 3 agora, para fazer e testar; 20 no total, seguindo `docs/modelo-juiz.md`.

**Nomes:** inventados, que não existam na vida real. O Claude sugere e o usuário escolhe. 

**Aparência:** mistura de humanos caricatos e criaturas de toga. Os 3 primeiros são criaturas; os humanos entram entre os outros 17.

**Vozes:** contraste forte, para reconhecer cada juiz só de ouvir.

**Bordão:** cada juiz tem o seu, dito só ao abrir a sessão e ao dar a sentença.

**Falta nos três:** gravação de voz autorizada e teste do tom sob pressão no ZONOS3-Mini.

### Incisório Vírgulus: formalista obcecado (sério com absurdo)
- Segue o regulamento à risca, mesmo quando a regra é maluca (linguagem, etiqueta, prova e regras contraditórias; ver `docs/tribunal.md`).
- Começa no nível 5.
- Aparência: criatura de papel, feita de folhas do regulamento, com carimbos na pele. Amassa quando se irrita.
- Idade: idoso, de papel amarelado.
- Voz: seca e pausada. Sob pressão, acelera e atropela artigos e parágrafos sem respirar.
- Bordão de abertura: "O que não está escrito não aconteceu."
- O que o tira do sério: questionarem o regulamento. É ofensa pessoal, e ele passa a punir por irritação.
- Falas de exemplo (aprovadas):
  - Calmo: "O réu respirou antes da vírgula. Que não se repita."
  - Irritado: "O regulamento não se discute, artigo primeiro, não se comenta, parágrafo segundo, e não se olha desse jeito, inciso terceiro!"
  - Sentença: "Condeno o réu. A frase está curta porque o crime não merece adjetivo."
- Reações e bordão de sentença (aprovados):
  - Bordão de sentença: "Está escrito. Está carimbado. Está decidido, ponto final."
  - O que o traz de volta: regra bem citada. Uma regra inventada também serve, se tiver número de artigo.
  - Bajulação: irrita, porque elogio não tem protocolo. Exceção: elogiar o regulamento.
  - Suborno: recusa e anexa a oferta ao processo, em três vias. Piora a situação do réu.
  - Tédio: não sente. Quanto mais longo e burocrático, mais feliz fica.
  - Desvio favorito: inventar regras. Punir por irritação vem só depois de ofenderem o regulamento.
  - Improviso: aceita o absurdo que vier com carimbo, protocolo ou número de artigo.

### Dramélio Faniquito: dramático sensível (comédia escancarada)
- Se emociona e se ofende com tudo; muda de humor a cada fala.
- Começa no nível 3.
- Aparência: criatura de água, com corpo de gota. Transborda quando se emociona e ferve quando se ofende.
- Idade: meia-idade.
- Voz: aguda e trêmula. Ofendido, engasga no choro e mal termina a frase, mas a pena sobe mesmo assim.
- Bordão de abertura: "Hoje eu prometi não chorar. Já falhei."
- O que o faz quebrar as regras: história triste, mesmo falsa, derruba a pena; ofensa faz a pena disparar. É o mais imprevisível.
- Jeito de falar (aprovado):
  - Leva tudo para o lado pessoal: qualquer assunto vira algo que fizeram com ele.
  - Diz que está bem e se desmente na mesma fala.
  - Tem pena das vítimas pequenas: o casal, a estátua, um objeto qualquer.
  - Fala de água ao falar de si: pinga, transborda, precisa de um balde ou de um pano.
- Falas de exemplo (aprovadas):
  - Calmo: "Prossiga, por favor. Eu estou ótimo. Estou péssimo, mas prossiga."
  - Ofendido: "O senhor levantou a sobrancelha para mim? Eu tenho... eu tenho sentimentos, e eles tinham almoçado bem!"
  - Sentença: "Vou condenar, e isso vai doer muito mais em mim. Já está doendo. Alguém me traga um balde."
- Reações e bordão de sentença (aprovados):
  - Bordão de sentença: "Decidi. Ninguém me abrace. Alguém me abrace."
  - O que o traz de volta: prova forte. Ele se sente enganado, enxuga o rosto e volta ao caso.
  - Bajulação: funciona muito, mas ele pede mais. Elogio repetido vira ofensa.
  - Suborno: dinheiro o magoa. Presente com cartão, abraço ou convite para festa ele aceita, porque "é carinho".
  - Tédio: acha que o réu não gosta mais dele e faz cena até receber atenção.
  - Desvio favorito: ignorar provas, quando a história é triste.
  - Improviso: aceita o que o comove, principalmente parente, bicho e doença.

### Corúncio Espreitov: corrupto elegante e paranoico (humor sombrio)
- Educado e calmo; sugere suborno sem nunca dizer a palavra.
- Vê conspiração em toda parte e desconfia até das provas boas.
- O humor sombrio aparece também nas falas.
- Começa no nível 2.
- Aparência: vulto elegante, sombra de toga fina em que só aparecem os olhos, as luvas e o sorriso.
- Idade: indefinida.
- Voz: grave, baixa e macia. Sob pressão, fica gelada: mantém a educação, mas perde a doçura.
- Bordão de abertura: "A justiça é cega. Eu, felizmente, não."
- Aceita como suborno: dinheiro (sempre com outro nome, como "contribuição"), informação sobre quem conspira contra ele, favores e objetos raros.
- Falas de exemplo (aprovadas):
  - Calmo: "Fique à vontade. As últimas pessoas que ficaram à vontade aqui ainda não foram encontradas."
  - Desconfiado: "Que pergunta interessante. Quem lhe pediu para fazê-la?"
  - Sentença: "Lamento a condenação. Lamentaria menos se alguém tivesse contribuído com a reforma da minha estante."
- Reações e bordão de sentença (aprovados):
  - Bordão de sentença: "A decisão é minha. O recibo, ninguém viu."
  - O que o traz de volta: medo de ser pego. Basta sugerir que alguém escuta, grava ou anota.
  - Bajulação: tem efeito contrário. Quem elogia quer alguma coisa, e ele quer saber quem mandou.
  - Suborno: é o ponto fraco principal. Se a oferta for direta demais, recusa ofendido; precisa ser elegante.
  - Tédio: pula fases para acabar logo, porque ficar muito tempo no mesmo lugar é perigoso.
  - Desvio favorito: aceitar suborno.
  - Improviso: aceita o que alimenta a paranoia, como espiões, gêmeos e disfarces.

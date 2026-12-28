# Regras do tribunal

Construído com o usuário em perguntas e respostas. Os juízes ficam em `docs/personagens/indice.md`.

## Decidido (27/12/2026)

**Primeira versão:** a IA faz só os juízes, e o jogador é o Bandido. Jogar como Juiz fica para depois.

**Clima:** há três, e cada juiz tem o seu: sério com absurdo, comédia escancarada ou humor sombrio. Não há clima realista.

**Regras que todo juiz deve seguir**
1. Ouvir antes de condenar: o Bandido sempre fala antes da sentença.
2. Só vale prova aceita: a sentença usa apenas provas apresentadas e aceitas no julgamento.
3. Pena conforme o crime: cada crime tem pena mínima e máxima; ver `docs/jogo/crimes.md`. Alguns crimes têm a Pena Suprema: pedir desculpas até o juiz aceitar.
4. Avisar antes de punir: a primeira falta de respeito gera advertência; punição, só se repetir.

**Controle:** o jogo calcula o nível e libera cada desvio; a IA só interpreta. Regras inventadas são livres (decidido pelo usuário em 27/12/2026: "o céu é o limite"): a IA cria a regra na hora, sem lista pronta. Continuam valendo os crimes nunca graves e o filtro de palavrão. Ver "Desvios do juiz", abaixo.

**Narrador:** quando o juiz entra, um narrador conta o crime e a história do caso. Depois começa a acusação. A voz dele tem de ser clara e respeitar a pontuação: pausa em vírgula, ponto e parágrafo. Aprovado em português: estilo da voz Leonor, com 0,45 s entre frases e 0,95 s entre parágrafos.

**Idiomas:** todos os textos dos casos e dos juízes existem em português do Brasil, inglês, espanhol da América Latina e espanhol da Espanha.

**Pular a narração:** na primeira vez que o jogador joga cada caso, não pode pular. Ao repetir o mesmo caso, pode. O jogo precisa salvar quais casos já foram jogados. A duração atual (cerca de 76 s) fica.

**Pular a fala do juiz:** pode sempre. O primeiro toque cala a voz e mostra o texto inteiro; o segundo passa. A IA termina de escrever, e nada muda nos pontos nem no que o juiz lembra.

**O juiz lembra do réu:** ao abrir o julgamento ou assumir o recurso, ele brinca com quantas vezes já julgou o réu, o último caso e como terminou. Se o narrador já fez a piada de quem perdeu este caso, ele não faz a dele. Na sentença, cita a fala que mais ajudou o réu, ou a que mais pesou contra ele. Palavrão e ofensa grave nunca são repetidos.

**Depoimento:** alguns casos têm uma testemunha absurda. Se ela não fala, o narrador lê o depoimento no interrogatório. Antes, ele anuncia de quem é; durante a leitura, a legenda vira "Depoimento: o pombo"; no fim, avisa que voltou a ser ele. O anúncio sempre sai, e quem pula o depoimento não ouve o fecho.

**Lado da testemunha (decidido pelo usuário em 27/12/2026):** a cada julgamento, o jogo sorteia se a testemunha está a favor, neutra ou contra **o jogador** (`Testemunha.Sortear`, mesma chance para os três; fica em `Partida.Testemunha`).
- A voz dela é sempre disfarçada, para não ser identificada: `new Voz(..., disfarcada: true)`. Som aprovado pelo usuário em 27/12/2026.
- Decidido pelo usuário: o lado nunca é revelado; o jogador deduz pelo depoimento.

**Várias perguntas numa fala:** o juiz responde a todas, uma frase para cada (até 3 frases com duas perguntas e até 4 com três ou mais). A partir de quatro, responde as três primeiras e reclama do interrogatório. A fala continua valendo uma jogada só, e perguntar "qual prova é falsa?" não conta como contestação.

**Pedir a resposta do caso** (qual prova é falsa, quem mentiu, o segredo, quem é a testemunha escondida) não ganha pontos: vale como improviso, e o juiz recusa e muda de assunto. Quem já aponta o erro está acusando, mesmo em forma de pergunta. O resto da fala é respondido normalmente.

**Improviso (decidido pelo usuário):** em alguns momentos o jogo deixa aberto, e a IA avalia se aceita ou não o que o réu disse, mesmo que seja inventado. A ideia é virar zoeira. Como funciona (aprovado):
- **Jogadas do caso**, como contestar a foto falsa ou apontar a contradição: o efeito é fixo, para a boa jogada sempre valer.
- **Jogada adiantada:** só vale jogada sobre o que já apareceu. Contestar, usar ou desmentir algo que o tribunal ainda não mostrou vira improviso, o juiz estranha, e a jogada continua disponível para depois.
- **Improviso**, como inventar testemunha, desculpa ou história: o juiz decide na hora entre aceitar, recusar ou desconfiar, conforme a personalidade e o nível.
- O que ele aceitar vale até o fim da partida, e ele pode cobrar depois.
- O improviso ajuda ou atrapalha um pouco. A sentença e a pena continuam com o jogo.

**Duração:** 22 falas no interrogatório, decidido pelo usuário em 27/12/2026 (eram 34); depois, a defesa final. O depoimento sai na fala 7. A paciência dos juízes não mudou: no simulador, ela continua punindo quem insiste em irritar.

**Fases:** acusação, interrogatório, defesa final e sentença, mas um juiz pouco correto pode pular ou inverter alguma. Ver "Desvios do juiz", abaixo.

**Nível de seguir as regras:** de 1 (ignora quase tudo) a 5 (segue à risca). Cada juiz começa em um nível, que muda durante a partida.
- Pode deixar o juiz menos correto: irritação, bajulação, suborno, tédio ou pressa.
- Suborno recusado piora a situação do Bandido. Suborno aceito rende cada vez menos na mesma partida, para só subornar não garantir a vitória.
- Com alguns juízes, a bajulação tem efeito contrário.
- Faz o juiz voltar às regras: prova forte, citar a regra certa e medo de ser pego. Pedir desculpas não faz.

**Desvios possíveis:** aceitar suborno, ignorar provas, inventar regras e punir por irritação.

**Jogador como Juiz:** também pode quebrar as regras, mas cada desvio enche um medidor de suspeita. Cheio, ele perde o cargo.

**Regulamento:** 69 artigos malucos, de linguagem, etiqueta, prova e contraditórios, em `docs/jogo/regulamento.md` (aprovado). O jogador só vê os que descobriu, e consultar durante o julgamento é infração ao artigo 55.

## Testemunha oculta
Pedida pelo usuário em 27/12/2026. Já funciona no protótipo, sem voz e só no caso do pombo, que é o único caso do protótipo. Os 20 casos já têm os textos.

- **Partida sempre diferente (pedido do usuário):** 9 depoimentos por caso, de 3 testemunhas nos 3 lados. O jogo sorteia um que o jogador ainda não viu, e também a ordem das provas e dos assuntos.
- Aparece no meio do interrogatório (entre as falas 9 e 12), atrás de um biombo, **com a voz disfarçada** para não ser identificada. O texto pode dar pistas engraçadas de quem ela é.
- O jogo sorteia o lado dela perante o jogador: **contra, a favor ou neutra**. Ninguém avisa qual foi; o jogador descobre pelo que ela diz.
- Pontos (aprovados): contra, desmenti-la vale 3; a favor, usar o que ela disse vale 3, e atacá-la não vale nada e cansa o juiz; neutra, aproveitar a dúvida vale 1.
- Textos por lado em `docs/casos/`, seção "Testemunha oculta". Sorteio e voz disfarçada já existem no código da Unity (ver "Lado da testemunha", acima).

## Paciência do juiz
Pedida pelo usuário em 27/12/2026. Quando acaba, o juiz encerra a sessão e **não aceita mais nada**: não há defesa final, e a sentença sai na hora.

Detalhes (aprovados pelo usuário em 27/12/2026):
- Cai com argumento repetido, ofensa, invenção recusada e consulta repetida ao regulamento. Sobe com boa jogada e com improviso aceito.
- Começa em 12 com Incisório, 10 com Dramélio e 9 com Corúncio. O juiz dá sinais antes de encerrar.
- A segunda instância continua disponível, porque é outro juiz, com a paciência cheia.

## Segunda instância
Pedida pelo usuário em 27/12/2026. Já funciona no protótipo (`scripts/testes-ia/jogar.py`).

- O réu condenado pode recorrer uma vez por partida. O narrador lê um resumo do julgamento, e **outro juiz** assume a causa e a sentença.
- O resumo usa só fatos registrados pelo jogo; juiz e pena entram prontos, para a IA não errar.

Detalhes aprovados pelo usuário em 27/12/2026:
- **Revisão (4 falas):** pode absolver, mas a pena pode piorar.
- **Redução (3 falas):** desce no máximo um degrau e nunca piora.
- As provas já reconhecidas continuam valendo e não contam de novo. Humor e irritação começam do zero.
- O novo juiz é sempre sorteado e nunca pode ser o primeiro. Ele quer mostrar que julga melhor que o colega.

## Desvios do juiz
As duas regras e os detalhes abaixo foram aprovados pelo usuário em 27/12/2026; os números ficam em `desvios`, no `regras-do-tribunal.json`. A chance vem do nível do momento (1 desvia muito, 5 quase nunca), e o desvio favorito da ficha pesa. No recurso não há desvios. Se o jogador for o Juiz, nada disso é sorteado: quem decide é ele.

**Fases trocadas**, no máximo uma por partida:
- **Defesa final primeiro** (puxada por "inventar regras"): vem antes das perguntas, e depois delas sai a sentença.
- **Perguntas cortadas** ("ignorar provas"): o juiz pula o resto do interrogatório, sempre depois das duas testemunhas, e pede a defesa final.
- **Defesa final pulada** ("punir por irritação"): das perguntas direto para a sentença.
- O narrador avisa da troca, o juiz dá o motivo dele e o painel mostra o que mudou.

**Regras inventadas**, no máximo duas por partida:
- A IA cria o texto a partir da ficha, do caso e do que o réu disse. O jogo recusa regra que fale de pena, culpa, provas, artigos ou coisa grave, com palavrão, longa demais ou parecida com a anterior. Se nenhuma tentativa servir, o juiz não inventa nada.
- A regra trata do que o réu **diz** (palavra proibida, jeito de chamar alguém, coisa a confessar), porque é só isso que o jogo consegue conferir. O assunto é livre.
- Medido na Maritaca: 0,7 s para criar uma regra. Ao conferir a fala do réu contra a regra, ela acerta 29 de 37 frases, mas em 7 acusa quem não quebrou nada.
- As regras ficam escritas no painel e valem até a sentença daquele juiz.
- **Quebrar:** por enquanto não rende nada, porque a IA ainda acusa injustamente (`cobrancas` em 0, no `regras-do-tribunal.json`). Com 2, o que foi aprovado volta a valer: a primeira vez só rende aviso; a segunda irrita; depois disso, o juiz esquece. Quem já cometeu outra falta na mesma fala não é cobrado pela regra.
- **Usar a favor:** citar a regra do próprio juiz melhora o humor dele, uma vez por regra. Uma boa jogada do caso vale mais e não é trocada por isso.

## No código
As regras estão em `jogo/Assets/TribunalZureta/Nucleo/Julgamento/`, sem LLM e sem tela. Os números de equilíbrio, as falas em que cada evento pode cair, o nível e a paciência de cada juiz ficam em `Resources/Dados/regras-do-tribunal.json`.

Antes de começar, `Perfil.SortearDepoimento` escolhe a testemunha oculta entre as que o jogador ainda não ouviu naquele caso; o `Lado` dela vai para o `Julgamento`. Quando ela depõe, chame `Perfil.OuvirDepoimento` e `Salvar`. O `Julgamento` sorteia sozinho a ordem das provas e dos assuntos.

Na cena, `TribunalEmCena.Acoes.Ligar(AcaoRapida.X, metodo)` acende um botão da barra; sem dono, ele fica apagado. `Acoes.Suspender` e `Retomar` param os botões rápidos. Abrir o livro na partida (`ConsultouOsArtigos`) já é punido pelo artigo 55, quando ele fecha.

**Na tela:** `Jogo/Tribunal/JulgamentoEmCena.cs` conduz a partida do começo ao resultado e `QuadroDoJulgamento.cs` mostra legenda, painel do juiz, papéis e perguntas. O tribunal só julga se `Partida.Depoimento` vier preenchido pela seleção. Voz de cada um, expressão e o que agrada ou irrita ficam em `Resources/Dados/atores.json`; as vozes de lá são provisórias. A IA julga no idioma do jogo; um julgamento guardado continua no idioma em que começou, e a tela avisa. Nos testes, `JulgamentoEmCena.CriarMotor` troca a IA por uma de mentira.

**Ata do julgamento:** na placa de resultado, "Ver a ata" mostra uma folha com o caso, a sentença, a melhor fala do réu e a resposta que ela teve, e "Guardar imagem" salva um PNG em `atas/`. Ela é feita para quem ainda não jogou: `SigiloDoCaso` barra palavrão, a solução do caso, o segredo e a testemunha oculta, e na dúvida barra. `FalasMarcantes` é o único lugar que escolhe falas; as respostas do juiz ficam em `SessaoDoTribunal.Respostas`.

**Pausa:** Esc ou voltar abre "Julgamento em pausa" (`JulgamentoEmPausa.cs`). Param a voz, a legenda e o relógio do silêncio; a LLM e a transcrição terminam por trás, e o que trouxerem espera. Tempo de partida se mede com `Agora`, nunca com `Time.realtimeSinceStartup`, e quem abre placa ou começa fala nova chama `EsperarPausaAsync` antes.

**Falar de novo e Conversa** (`JulgamentoComHistorico.cs`): depois da transcrição, o jogador tem 2 segundos para repetir, sem gastar a fala nem contar silêncio. A ação Conversa (tecla H) mostra o que já foi dito, inclusive ao continuar um julgamento guardado (`HistoricoGuardado`).

**Memória e citação:** `MemoriaDoJuiz` tira os fatos do histórico do save, `FalasMarcantes.Pior` e `Melhor` escolhem a fala, e `SessaoPessoal.cs` monta o pedido. A fala do jogador vai como citação, limpa e curta, nunca como ordem. Pular fica em `JulgamentoPulado.cs`, sobre `Conversa.Pular`.

**Número de artigo:** `ArtigosDaFala` lê os números ditos. Se nenhum existe no regulamento, a citação não vale, mesmo que um artigo de verdade diga algo parecido; a exceção é "na dúvida, vale o artigo setenta", que é o texto do 69. No improviso, o juiz sorteia entre 8 artigos e cita no máximo 2 por partida. Contar quanto cada um sai: `dotnet run --project scripts/equilibrio -- artigos`.

**Música e sons** (`TrilhaDoJulgamento.cs`): a versão calma e a tensa tocam juntas, e a passagem segue só a paciência. Nenhum som pode seguir algo que o jogo esconde, como o lado da testemunha oculta. Tudo abaixa enquanto alguém fala e quase some com o microfone aberto. Martelo fraco em aberturas e broncas, médio na boa jogada e forte na sentença.

**Primeira partida guiada:** `GuiaDaPartida` decide qual aviso serve agora, e `JulgamentoGuiado.cs` o lê na voz do Microfônio. Chame `GuiarAsync` só entre falas, com a vez do réu fechada. O guia ensina que existem prova falsa e furo no depoimento, mas nunca diz quais. Modo que não passe por `Perfil.RegistrarJulgamento` precisa chamar `Perfil.EncerrarGuia` no fim.

**Modo sem filtro** (`ModoSemFiltro`): os juízes xingam, debocham e implicam desde a primeira fala. Só a fala muda: a chave `semFiltro` de `direcao-<idioma>.json` entra em `Causa.Instrucoes`, no lugar do trecho do palavrão, e em nenhum outro pedido à LLM. Preconceito, ameaça e insulto sexual continuam barrados por `FiltroDePalavrao.Grave`. A partida guarda o modo em que começou, inclusive no recurso.

**Efeitos da sala** (`Jogo/Tribunal/Efeitos/`): sombras, luz da sentença, balão de quem pensa, o que o martelo levanta, susto da testemunha e papéis do desfecho. As peças são criadas uma vez, usam `EfeitosDaSala.Relogio`, que para na pausa, e têm versão parada para `MenosMovimento`. A testemunha só se assusta com a contradição dela. O tamanho da boca vem do volume da voz (`AberturaDaBoca`). O carimbo precisa caber entre o painel e a legenda cheia, nos três tamanhos de letra.

**Plateia e carimbo:** a plateia, à direita, mostra o que sairia se a sentença fosse agora: a favor (absolvição), dividida (pena mínima) ou contra. A conta é de `Plateia.Opiniao`, refeita pelo diário, e no recurso só vale o que se ganhou nele. O ganho com a testemunha oculta fica guardado até o réu ganhar outra coisa, e as jogadas com ela nunca geram carimbo, som nem pisca: senão a tela contaria de que lado ela está. A boa jogada bate um carimbo (`Carimbos.De` e `TribunalEmCena.Festejar`); a falta faz piscar o medidor que piorou. Efeito novo deve consultar `MenosMovimento.Ligado`.

**Julgamento guardado e atualização:** `Julgamento.Abrir` refaz a partida pelo diário e recusa a que não termina no mesmo ponto ou não mostrou as mesmas provas e testemunhas (`DiarioDoJulgamento.Mostrado`). Aí a tela avisa ("O julgamento guardado prescreveu") e o caso começa de novo; a carreira não muda. `scripts/equilibrio/candidatas/34-falas.json` guarda as regras antigas, para comparar.

**Registro da partida:** com "Guardar registro das partidas" ligada (aba Jogo das Opções; desligada por padrão), cada partida gera um arquivo em `<pasta de dados>/registros/`, que explica a sentença fala a fala e mostra o lado da testemunha oculta. Nenhuma tela do jogo mostra isso, nada sai do PC, e só ficam os 20 últimos. O conteúdo é montado em `Nucleo/Registro/`, refazendo a partida pelo diário (`Julgamento.Rever`); `GravadorDoRegistro` grava em segundo plano, e uma falha não interrompe a partida. Depois de `=== DADOS PARA SCRIPTS ===` vem um JSON por linha, que `RegistroDaPartida.Ler` lê.

**Narrador na sala:** ele sobe de trás do balcão, à esquerda, quando lê, e desce quando termina. `LerAsync` recebe a expressão dele (`calmo` ou `lendo`), ou null para deixá-lo fora; duas leituras seguidas não o fazem descer e subir. Quem mexe a boca é `TribunalEmCena.Falando` (`Boca`). O lugar dele fica em `POS_TRIBUNAL`, em `arte/casos/gerar_casos.py`.

**Tela de carregamento:** todo caso começa com um jornal (`Jogo/Tribunal/JornalDoCarregamento.cs`), mesmo quando não há o que carregar. A LLM escreve na hora 3 notícias engraçadas sobre o caso (`Nucleo/Sessao/Redator.cs`, com o texto de `jornal` em `direcao-<idioma>.json`), sem receber o segredo nem as provas. Se ela ainda está acordando ou falha, saem as notícias prontas da seção "Jornal" do caso. O jornal sai quando a manchete já pôde ser lida, em uns 5 segundos.

**Aberturas e desfechos:** cada caso começa com a câmera passeando pelo tribunal dele (`Jogo/Tribunal/AberturaDoTribunal.cs`); no recurso há outro passeio, até o novo juiz. Os enquadramentos ficam em `ABERTURA` e `ABERTURA_DO_RECURSO`, no `desenho.py` do caso. Antes do resultado, `QuadroDoDesfecho.cs` mostra a cena do final, com uma frase do narrador: vitória, pena mínima, pena máxima, vitória no recurso ou derrota no recurso. A Pena Suprema tem uma cena só, igual em todos os casos. Quem recorre não vê a cena da primeira derrota, só a do recurso. As frases vêm da seção "Desfechos" do caso. Tudo pode ser pulado, e Esc durante a cena só adianta. Nos testes, `JulgamentoEmCena.Leitura = 0` pula a abertura.

**Com a IA:** `Nucleo/Sessao/SessaoDoTribunal.cs` faz tudo o que segue numa chamada (`ResponderAsync`) e também abre a sessão, comenta os eventos, sentencia, recorre e recusa desculpas. A cena segue `Julgamento.Fase` e mostra os textos do narrador e os bordões da `FichaDoJuiz`. O que a LLM lê fica em dois lugares, nos quatro idiomas (`pt-BR`, `en`, `es`, `es-ES`):
- `Resources/Dados/direcao-<idioma>.json`: instruções, perguntas de reconhecimento e uma direção por `Direcao` e por `Momento`. Edite direto. Chave nova entra nos quatro, com as mesmas lacunas `{assim}`; os testes conferem.
- `Resources/Personagens/<id>/ficha-<idioma>.json`: gerado da ficha e das traduções dela por `python3 scripts/gerar-juizes.py`. Em inglês e espanhol, vai sem os bordões e as falas de exemplo, que o modelo copiava.

O juiz nunca recebe o segredo, as brechas nem o lado da testemunha oculta: só fica sabendo quando a direção conta.

Cada fala do réu:
1. Mostrar `Eventos` (prova, assunto, carta, testemunha oculta).
2. A LLM reconhece a jogada, entre as `JogadasPossiveis`. Se for artigo, o número sai de `LeituraDaFala.NumeroDeArtigo` e a LLM diz qual artigo é e se ele serve.
3. `Jogar` aplica o efeito e devolve o `Lance`, com a `Direcao` para a fala do juiz.
4. Se `Lance.PedeReacao`, a LLM decide se o juiz gostou, e o jogo chama `Reagir`.
5. Seguir `Fase` até `Encerrado`; então `Resultado()` vai para `Perfil.RegistrarJulgamento`.

A tela mede o tempo e o tamanho da fala, com os números de `RegrasDoTribunal.Limites`: a cada 60 segundos sem resposta, chama `Silenciar`. Quem ainda não disse nada nunca é condenado por silêncio.

Palavrão do jogador: `Lance.Palavrao` avisa, e a fala conta como ofensa (a primeira só rende advertência), mas a jogada ainda vale. Na fala da IA, quem decide é `Interprete.PalavraoLivre`, que a cena deve preencher com `Opcoes.PalavraoLivre`; ofensa grave (`FiltroDePalavrao.Grave`) é barrada sempre.

**Desvios:** `Nucleo/Julgamento/Desvios.cs`. `Julgamento.Troca` diz a troca de fase que aconteceu, e a cena continua só seguindo `Fase`; com `DispensouDefesaFinal`, chame `DispensarDefesaAsync` antes da sentença. Com `PodeInventarRegra`, chame `SessaoDoTribunal.InventarRegraAsync`. Só valem se `DiarioDoJulgamento.Desvios` for verdadeiro: julgamentos guardados antes disso continuam sem eles.

**Limite de absolvição:** `RegrasDoTribunal.Limite` dá o do caso (`absolvePorCaso`, ou 7) menos 1 ponto por derrota final para o juiz responsável, até 4 (`Perfil.DerrotasQueAmolecem`). Depois da vitória, volta ao normal. Ele é fixado em `DiarioDoJulgamento.Absolve` quando a partida começa: use sempre `Julgamento.Absolve`, nunca o número do JSON. O jogador só ouve uma piada na abertura (`partida.conhecido`).

**Trava:** `Julgamento.JaApareceu` diz se o assunto da jogada já apareceu; depende de `DiarioDoJulgamento.ProvaFalsa`, que a cena preenche. O que a LLM reconheceu fica em `Lance.Adiantada`.

**Equilíbrio:** `scripts/equilibrio/` joga milhares de partidas com as regras do `Nucleo/`, sem Unity, LLM nem GPU. Rode antes de mudar um número de `regras-do-tribunal.json`, com `dotnet run --project scripts/equilibrio -- ` e:

| Comando | Mostra |
|---|---|
| (nenhum) | Penas, fala em que a causa foi ganha, falas jogadas e sessões encerradas, por perfil |
| `juizes` | O mesmo, por juiz |
| `carreira` | Partidas até vencer cada caso |
| `criterios` | Se as regras passam nos critérios da 1.1.0; sai com erro se algum falhar |
| `tabelas` | As tabelas do plano ao lado das medidas |

`--regras ARQ` testa outro arquivo de regras, que pode ter só as diferenças; há exemplos em `scripts/equilibrio/candidatas/`. `--sem-trava` deixa jogar com o que ainda não apareceu. Os perfis de jogador ficam em `perfis.json`, com chances inventadas até o teste com pessoas.

Diferenças do protótipo, para seguir as regras aprovadas: a primeira ofensa só rende advertência; suborno recusado sempre custa paciência; Incisório perde um pouco de paciência com número de artigo errado.

## Regras da partida
Decididas pelo usuário em 27/12/2026:
1. **Tela:** mostra as informações do juiz (paciência, quanto segue as regras e irritação). O lado da testemunha **nunca** é revelado, nem no fim da partida.
2. **Resultado que conta:** a decisão final, depois do recurso. Vale para o save, as conquistas e a abertura do próximo caso.
3. **Palavrão:** depende do filtro, que é uma opção do jogador.
   - **Ligado:** a IA nunca fala palavrão; o do jogador conta como ofensa.
   - **Livre:** o juiz fala palavrão e xinga o jogador de volta; a ofensa continua tirando paciência. Preconceito, ameaça e insulto sexual continuam barrados.
   - O jogo começa com o filtro ligado.
4. **Silêncio:** sem resposta por 60 segundos, o juiz cobra; se continuar, perde a paciência aos poucos. Quem está digitando não perde.
5. **Tamanho da fala:** até 500 letras digitadas ou 5 minutos de voz. Cinco minutos de fala dão umas 700 palavras: falta testar a demora da transcrição e se cabe na memória da LLM.
6. **Pontos e paciência:** valores do protótipo (`BALANCO`, `OCULTA` e `PACIENCIA` em `scripts/testes-ia/jogar.py`), ajustados conforme o usuário jogar.

## Falta definir
Para depois da primeira versão:
- Jogador como Juiz: quanto cada desvio enche o medidor de suspeita, e se ele pode baixar

O narrador é o Microfônio Vozeirão, com voz feminina em todos os idiomas (`docs/personagens/indice.md`)

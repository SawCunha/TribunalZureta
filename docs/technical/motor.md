# Motor de IA: LLM, voz e ouvido

Criado e testado em 27/12/2026 com os modelos de verdade, nos três idiomas. Usa o que `scripts/instalar.sh` e `scripts/instalar-voz.sh` baixam ou, no pacote, a pasta `ia`.

## Onde estão as IAs
`ArquivosDeIA` procura nesta ordem e usa o primeiro lugar que existir, sem misturar:
1. pasta `ia`, ao lado do executável do jogo (`docs/technical/compilar.md`);
2. `TRIBUNAL_BASE`;
3. `~/.local/share/tribunal-zureta`.

No jogo, use `MotorDoJogo.Arquivos()`, que já sabe onde está o executável. O servidor de voz portátil (`voz/servidor/<sistema>/`), se existir, vale mais que o compilado só para este PC.

## Partes
| Parte | Onde roda | Código |
|---|---|---|
| LLM: Maritaca (PT-BR) ou Qwen (inglês e espanhol) | GPU, em `llama-server` | `Motor/ServidorLlm.cs` |
| Voz: ZONOS3-Mini | CPU, em `zonos3-server` | `Motor/ServidorVoz.cs` |
| Ouvido: Nemotron e Silero | CPU, dentro do jogo | `Motor/ReconhecimentoSherpa.cs` |
| Conversa, filtro de palavrão, frases e pausas | C# puro, sem modelos | `Nucleo/Conversa/` |
| Tocar, gravar e ligar na cena | Unity | `Jogo/Voz/` |

## Como usar numa cena
1. Um objeto com `MotorDoJogo` (traz junto `SaidaDeVoz` e `AudioSource`). Ele não pode ter outro `AudioSource` nem o `AudioListener`.
2. O motor liga quando o jogo abre: `MenuInicial` chama `MotorDoJogo.Preparar()`, que carrega o idioma das opções sem travar o menu (de 7 a 11 s). Ao trocar de idioma, a LLM antiga fecha e a do novo idioma carrega, 1,5 s depois da última troca; entre os dois espanhóis, nada muda. O ouvido só carrega para quem responde por voz; ao mudar "Responder por", ele entra ou sai da memória sozinho, sem religar a LLM (`Motor/SobDemanda.cs`). A voz faz o mesmo com o volume dela: no zero, não fica na memória.
   Na partida: `await MotorDoJogo.DoJogoTodo.LigarAsync(Idiomas.DoCodigo(idioma), comOuvido)`. Volta na hora se já está ligado, espera se está carregando e religa se um servidor caiu. O motor atravessa as cenas e só fecha com o jogo.
3. Narração: `motor.Locutor.NarrarAsync(texto, voz, mostrarFrase, cancelar)`.
   - Para o timbre não mudar de uma frase para outra, a voz do narrador leva `alturaFixa` (em `atores.json`, `altura`, em Hz): o `Locutor` refaz a frase que foge mais de 0,8 semitom e iguala o volume. Medido em 18 frases: a altura variava 6,2 semitons e passou a 1,8; o volume, 11,3 dB e passou a 0,5. Cada frase leva mais tempo para ficar pronta, então só serve para textos prontos. Trocou a voz? Meça a altura nova com `MedidorDeVoz.Altura`.
   - Personagens: `Ator.CriarVoz` monta a voz a partir de `atores.json`. Sob pressão, `pressao` entra por cima de `tom` e a altura é `alturaSobPressao`; na partida, `SessaoDoTribunal.Tom` troca a voz do juiz irritado.
   - Na conversa, use `aoVivo: true`: a voz sai enquanto é gerada, sem refazer frases. Medido em 10 falas de 5 juízes: começa em 0,2 a 1,2 s (média 0,4), contra 0,4 a 2,2 s (média 1,4) refazendo; o volume varia 2,7 dB, contra 0,9.
4. Conversa: `motor.NovaConversa(interprete)` e depois `ResponderAsync(fala, direcao, tom, mostrarFrase, cancelar)`. O `Interprete` diz o papel (Juiz ou Bandido), as instruções e a voz.
5. Microfone (`motor.Ouvido` é null para quem joga por texto; `PedirOuvidoAsync(true, cancelar)` o carrega): `var escuta = motor.Motor.Ouvido.Escutar(idioma)`, `microfone.Comecar(escuta)`, `microfone.Parar()` e `await escuta.TerminarAsync(cancelar)`. `escuta.Parcial` mostra o texto durante a fala.
6. Jogada do réu: `Classificador.EscolherAsync(motor.Motor.Llm, ...)` devolve uma opção da lista.
7. Boca do personagem: `SaidaDeVoz.Nivel`, de 0 a 1. Volume: `AudioSource.volume = Opcoes.Ganho(Opcoes.VolumeVoz)`.

## O que ele garante
- Cada frase passa pelo filtro de palavrão **antes** da tela e da voz. Se nada passar em 3 tentativas, `Resposta.Texto` vem vazio, e o jogo deve usar uma fala pronta.
- A legenda aparece quando a frase começa a ser ouvida.
- Cancelar interrompe LLM, voz e áudio juntos; o histórico guarda só o que foi dito.
- Várias perguntas: `LeituraDaFala.Perguntas` as acha pela pontuação; sem pontuação, a LLM conta. `Conversa.ResponderAsync` recebe o limite de frases da fala, e repetir a pergunta não gasta o limite. Uma segunda leitura curta, no `Reconhecedor`, separa elogio de ofensa e acusação de simples pergunta. Para medir: `dotnet run --project scripts/motor -- julgar pt-BR jogadas perguntas`.
- Quem pesca a resposta ("qual prova é falsa?"): `Reconhecedor.LerAsync` separa os pedidos da fala, e a LLM diz o alvo de cada um (`Pesca`). O pedido sai da fala antes de o juiz ler e recebe uma frase pronta de `perguntas.recusas`. Se não sobra nada, ele só reclama da sala, sem ver o caso (`semHistorico`). Citar um fato que só está nos segredos conta como acusação, e não como pesca.
- Teste de som e microfone (`Jogo/Menu/TesteDeSom.cs`): `MotorDoJogo.OuvidoDoMenu` diz se o ouvido está pronto, sem ligar nada; `EscutaDeTeste` mede e guarda até 5 s na memória; `MotorDoJogo.AplicarVolume` muda o volume da voz na hora. A primeira palavra aparece cerca de 1 s depois do começo da voz (medido com falas gravadas, sem microfone).
- Se a LLM ou a voz cair, religa no pedido seguinte. Sem voz, o jogo segue com legendas. Sem ouvido, no modo voz, uma placa oferece tentar de novo ou continuar por texto; ver `ErroDaVoz` e `ErroDoOuvido`.
- Os servidores só atendem este PC, com chave sorteada, e fecham com o jogo. Se o jogo travar, os que sobrarem são encerrados na próxima vez.
- Fala longa por voz (até 5 minutos, umas 4.300 letras): a LLM a lê inteira uma vez; no histórico, nas histórias aceitas e no resumo do recurso ficam as primeiras 500 letras, e só as 6 últimas histórias são citadas. Os dois espaços da LLM dividem 8.192 tokens (`--kv-unified`), então `Conversa` reserva lugar para a mesma fala nas perguntas avulsas. Medido em partidas inteiras só com falas assim: 9 falas, sem falha, pedido de até 13,8 mil letras (`testes-ia.md`).
- O jogador não consegue se passar pela `[DIREÇÃO: ...]`: os colchetes são trocados.

## Pausa e volume zero
- `IMotorDaPartida.Pausar` cala a voz onde ela está e depois segue dali. A síntese continua até encher a fila.
- `Conversa.Pular` cala só a voz: o texto pronto aparece, a LLM segue até o fim, e o histórico guarda tudo.
- No volume zero, a voz sai da memória: no menu, 1,5 s depois; na partida, só entre duas falas (`Jogo/Tribunal/JulgamentoComVoz.cs`). Ao aumentar o volume, ela carrega, e até lá o jogo segue pela legenda.

## Conferir o PC e diagnóstico
- **Medida:** `PcDoJogador` faz uma pergunta curta à LLM no menu, depois que ela carrega, e guarda o resultado nas opções. Só repete se a placa ou o modelo mudar, ou pelo botão da aba Tela. `LigarAsync` interrompe a medida: a IA é toda do julgamento.
- **Limites:** `Resources/Dados/conferir-pc.json`, com a origem de cada número. São provisórios até o item 18.
- **Diagnóstico:** `Diagnostico.Copiar` só põe o texto na área de transferência. `ErroSemConversa` nunca copia a mensagem de erro, porque ela pode trazer falas e pastas.
- **`Debug.LogWarning` novo:** acrescente o começo da frase em `ErroSemConversa.Avisos`; um teste cobra isso. Sem isso nada vaza, mas o aviso sai cortado.

**Placas:** antes de ligar a LLM, `PerguntaDasPlacas` pergunta ao `llama-server` (`--list-devices`) que placas ele vê e quanta memória sobra. Sem Vulkan, o jogo avisa logo (`ResultadoDoPc.SemVulkan`). Sem resposta em 3 s, a IA liga como sempre.

## Medido (Ryzen 5 5500, RTX 5060)
- A voz começa 1,0 a 1,5 s depois da fala do jogador, com instruções curtas.
- Classificar uma jogada: 0,2 a 0,3 s. Texto pronto 0,1 s depois de soltar o botão.
- VRAM: 4,8 GB com a Maritaca. Qwen: até 5,4 GB (5561 MiB) na conversa de uma partida em inglês, com o contexto de 8192. Com mais 1 GB da área de trabalho, sobraram 1,5 GB dos 8 para o jogo. Falta medir com a partida até o fim e com o jogo aberto.
- RAM: LLM 1,8 a 2,1 GB (parte é memória do driver), voz 1,5 GB, ouvido 1 GB.
- Pior quadro durante uma resposta: 16 a 20 ms, no Editor em modo batch, sem gráficos.
- Com pouca VRAM livre, parte da LLM vai para a CPU: numa simulação, caiu de 70 para 8 tokens por segundo. O jogo abre, mas fica lento.

## Falta
- **Microfone e voz real:** este PC não tem microfone; o ouvido só foi testado com arquivos de áudio.
- **Windows:** o caminho está previsto, mas nada foi testado. Falta compilar o `zonos3-server` (`docs/technical/voz-windows.md`).
- **Frase de uma ou duas palavras** ("Prossiga."): sozinha, a voz engole o fim ou solta sílabas a mais. O `Locutor` manda a frase com um enchimento depois ("Prossiga. — Vários pássaros...") e corta na pausa do travessão, ou num tempo máximo. Números em `testes-ia.md`. Acerta 104 de 120, contra 56 sem isso.
- **Vozes:** Leonor e Thiago vêm com o ZONOS3-Mini (Apache-2.0) e são as do jogo em português. A Leonor sai embolada em inglês: por isso o narrador usa Savannah em inglês e Ximena em espanhol, também do modelo (`nativos`, em `atores.json`; `Ator.Em`). Os juízes usam Savannah e Wyatt em inglês, Ximena e Rodrigo em espanhol; o tom que a voz nativa não disser é herdado. O modelo só tem esse par em espanhol, para os dois países. Falta o usuário ouvir.
- Uma classificação levou 6 s no primeiro teste e não se repetiu. Suspeita: o driver da GPU compilando shaders, o que agora acontece no carregamento.
- Tudo junto num PC com 8 GB de RAM.

## Testar
```bash
dotnet run --project scripts/motor                         # modelos de verdade, cerca de 1 minuto; aceita --idioma en ou es
dotnet run --project scripts/motor -- conversar            # conversa por texto e salva a voz em .wav
dotnet run --project scripts/motor -- --jogo <pasta>       # as IAs de um pacote do jogo já extraído
dotnet run --project scripts/motor -- julgar en jogadas artigos reacoes   # os juízes, sem voz; também "partida", --direcao e --grupo; ver Juizes.cs
UNITY=~/Unity/Hub/Editor/6000.7.1f1/Editor/Unity   # o comando `unity` pede senha; ver CLAUDE.md
"$UNITY" -batchmode -runTests -projectPath "$PWD/jogo" -testPlatform EditMode -testFilter ConversaTestes -testResults /tmp/edit.xml -logFile /tmp/edit.log  # sem modelos
"$UNITY" -batchmode -runTests -projectPath "$PWD/jogo" -testPlatform PlayMode -testFilter Motor_ConversaOuveEFechaTudo -testResults /tmp/play.xml -logFile /tmp/play.log  # modelos de verdade, na Unity
```

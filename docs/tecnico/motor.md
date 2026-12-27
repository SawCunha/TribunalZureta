# Motor de IA: LLM, voz e ouvido

Criado e testado em 27/12/2026 com os modelos de verdade, nos três idiomas. Usa o que `scripts/instalar.sh` e `scripts/instalar-voz.sh` baixam.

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
2. Na tela de carregamento: `await motor.LigarAsync(Idiomas.DoCodigo(Opcoes.Idioma))`. Leva de 7 a 11 s.
3. Narração: `motor.Locutor.NarrarAsync(texto, voz, mostrarFrase, cancelar)`.
   - Para o timbre não mudar de uma frase para outra, a voz do narrador leva `alturaFixa` (em `atores.json`, `altura`, em Hz): o `Locutor` refaz a frase que foge mais de 0,8 semitom e iguala o volume. Medido em 18 frases: a altura variava 6,2 semitons e passou a 1,8; o volume, 11,3 dB e passou a 0,5. Cada frase leva mais tempo para ficar pronta, então só serve para textos prontos. Trocou a voz? Meça a altura nova com `MedidorDeVoz.Altura`.
   - Personagens: `Ator.CriarVoz` monta a voz a partir de `atores.json`. Sob pressão, `pressao` entra por cima de `tom` e a altura é `alturaSobPressao`; na partida, `SessaoDoTribunal.Tom` troca a voz do juiz irritado.
   - Na conversa, use `aoVivo: true`: a voz sai enquanto é gerada, sem refazer frases. Medido em 10 falas de 5 juízes: começa em 0,2 a 1,2 s (média 0,4), contra 0,4 a 2,2 s (média 1,4) refazendo; o volume varia 2,7 dB, contra 0,9.
4. Conversa: `motor.NovaConversa(interprete)` e depois `ResponderAsync(fala, direcao, tom, mostrarFrase, cancelar)`. O `Interprete` diz o papel (Juiz ou Bandido), as instruções e a voz.
5. Microfone: `var escuta = motor.Motor.Ouvido.Escutar(idioma)`, `microfone.Comecar(escuta)`, `microfone.Parar()` e `await escuta.TerminarAsync(cancelar)`. `escuta.Parcial` mostra o texto durante a fala.
6. Jogada do réu: `Classificador.EscolherAsync(motor.Motor.Llm, ...)` devolve uma opção da lista.
7. Boca do personagem: `SaidaDeVoz.Nivel`, de 0 a 1. Volume: `AudioSource.volume = Opcoes.Ganho(Opcoes.VolumeVoz)`.

## O que ele garante
- Cada frase passa pelo filtro de palavrão **antes** da tela e da voz. Se nada passar em 3 tentativas, `Resposta.Texto` vem vazio, e o jogo deve usar uma fala pronta.
- A legenda aparece quando a frase começa a ser ouvida.
- Cancelar interrompe LLM, voz e áudio juntos; o histórico guarda só o que foi dito.
- Se a LLM ou a voz cair, religa no pedido seguinte. Sem voz ou ouvido, o jogo segue por texto; ver `ErroDaVoz` e `ErroDoOuvido`.
- Os servidores só atendem este PC, com chave sorteada, e fecham com o jogo. Se o jogo travar, os que sobrarem são encerrados na próxima vez.
- O jogador não consegue se passar pela `[DIREÇÃO: ...]`: os colchetes são trocados.

## Medido (Ryzen 5 5500, RTX 5060)
- A voz começa 1,0 a 1,5 s depois da fala do jogador, com instruções curtas.
- Classificar uma jogada: 0,2 a 0,3 s. Texto pronto 0,1 s depois de soltar o botão.
- VRAM: 4,8 GB com a Maritaca e 5,4 GB com o Qwen.
- RAM: LLM 1,8 a 2,1 GB (parte é memória do driver), voz 1,5 GB, ouvido 1 GB.
- Pior quadro durante uma resposta: 16 a 20 ms, no Editor em modo batch, sem gráficos.
- Com pouca VRAM livre, parte da LLM vai para a CPU: numa simulação, caiu de 70 para 8 tokens por segundo. O jogo abre, mas fica lento.

## Falta
- **Microfone e voz real:** este PC não tem microfone; o ouvido só foi testado com arquivos de áudio.
- **Windows:** o caminho está previsto, mas nada foi testado. Falta compilar o `zonos3-server` no Windows e extrair o `llama.cpp` em `llama.cpp/windows/`.
- **Frase de uma palavra** ("Prossiga."): a voz às vezes solta sílabas a mais (2 de 4 no último teste). Em frases maiores, o `Locutor` corta a sobra. Peça à LLM frases com 3 palavras ou mais.
- **Vozes:** Leonor e Thiago vêm com o ZONOS3-Mini (Apache-2.0) e são as do jogo em português. A Leonor sai embolada em inglês: por isso o narrador usa Savannah em inglês e Ximena em espanhol, também do modelo (`nativos`, em `atores.json`; `Ator.Em`). Faltam as vozes nativas dos juízes.
- Uma classificação levou 6 s no primeiro teste e não se repetiu. Suspeita: o driver da GPU compilando shaders, o que agora acontece no carregamento.
- Tudo junto num PC com 8 GB de RAM.

## Testar
```bash
dotnet run --project scripts/motor                         # modelos de verdade, cerca de 1 minuto; aceita --idioma en ou es
dotnet run --project scripts/motor -- conversar            # conversa por texto e salva a voz em .wav
unity test jogo --mode EditMode --filter ConversaTestes --output /tmp/edit.xml          # sem modelos
unity test jogo --mode PlayMode --filter Motor_ConversaOuveEFechaTudo --output /tmp/play.xml  # modelos de verdade, na Unity
```

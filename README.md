# Tribunal Zureta

Um jogo 2D de tribunal em que os crimes são absurdos e o juiz é uma inteligência artificial. Você é o Bandido: fale ou digite a sua defesa e tente convencer o juiz de que alugar um pombo não é crime.

**Feito com 80% vozes da cabeça, 19% Claude e 1% Google Search.**

![O Narrador e os juízes](arte/personagens/previa.png)

> **Em desenvolvimento.** O julgamento já roda na Unity, da narração à sentença, com voz e nos quatro idiomas. Falta jogar partidas inteiras, testar o microfone e o Windows e ajustar o equilíbrio.

## Como é o jogo

- **20 casos** absurdos, nunca graves, abertos em sequência.
- **20 juízes**, cada um com o seu caso, a sua mania e uma história que ele só conta depois de absolver você.
- **Microfônio Vozeirão:** o narrador, um microfone de rádio antigo que sobe de trás do balcão para contar cada caso e lê o depoimento de quem não fala.
- **Sala viva:** os juízes piscam, pensam e mexem a boca com a voz, a testemunha sua quando é desmentida, e o martelo levanta poeira.
- **Tribunal sem filtro:** vença e perca os 20 casos para liberar juízes de língua solta. Ofensa grave continua barrada.
- **Ata do julgamento:** guarde a sentença, a sua melhor fala e a resposta do juiz numa imagem para mostrar aos amigos, sem entregar a solução do caso.
- **Tela cheia ou janela**, na resolução que você escolher, de 1280x720 para cima, com VSync.
- **Jogue do seu jeito:** legenda em três tamanhos, menos movimento, pausa de verdade, histórico da conversa e "Falar de novo" quando o microfone entende errado.
- **Primeira partida guiada:** o Microfônio dá quatro dicas, cada uma na hora certa. Dá para pular e rever.
- **Pare quando quiser:** o julgamento fica guardado, e você continua de onde parou.
- **Diário Zureta:** cada caso abre com um jornal de manchetes absurdas, escritas na hora pela IA.
- **69 artigos** no regulamento, que você descobre e coleciona.
- **25 conquistas**, três delas secretas, com medalhas que caem na tela.
- **Voz ou texto:** escolha nas Opções como você responde, falando ou escrevendo; vale para o julgamento inteiro. O juiz sempre responde falando. Nas Opções, dá para testar o som e o microfone antes de jogar. Cada um dos 20 tem a sua voz, e grita ou sussurra quando perde a paciência, com sotaque nativo em inglês e espanhol.
- **Pode perguntar à vontade:** se a sua fala tem duas ou três perguntas, o juiz responde a todas, do jeito dele.
- **Juiz com memória:** se ele já julgou você, vai lembrar. E a sentença cita algo que você disse. Se ele falar demais, dá para pular.
- **Testemunha oculta:** depõe atrás de um biombo, com a voz disfarçada, e ninguém avisa de que lado ela está.
- **Plateia palpiteira:** ela torce contra, se divide ou fica do seu lado, e assim você sabe como vai a defesa.
- **Vitória merecida:** decorar o caso não basta, porque só vale falar do que o tribunal já mostrou. E suborno rende cada vez menos.
- **Juízes imprevisíveis:** eles inventam regras na hora, pulam as perguntas ou pedem a defesa antes da hora.
- **Entenda a sentença:** se quiser, o jogo guarda um registro de cada partida, que mostra o que pesou em cada fala. Vem desligado, e nada sai do seu computador.
- **Seu PC aguenta?** O jogo mede a IA e avisa. Se algo der errado, "Copiar diagnóstico" prepara um texto para pedir ajuda, sem suas falas, seu nome nem suas pastas.
- **IA no seu computador:** sem conta, sem API e sem custo por uso. Ela carrega ao abrir o jogo e troca junto com o idioma.
- **Idiomas:** português do Brasil, inglês e espanhol (América Latina e Espanha). Os juízes julgam em todos.

Na primeira versão, a IA faz só os juízes. Nos planos:
- ser o Juiz e julgar um Bandido feito pela IA;
- um modo em que a IA cria o caso inteiro, com conquistas próprias.

## Requisitos

| | Mínimo previsto |
|---|---|
| Sistema | Windows 10/11 ou Ubuntu 22.04/24.04, 64 bits |
| Processador | 4 núcleos com AVX2 |
| Memória | 8 GB |
| Placa de vídeo | 8 GB de VRAM, com Vulkan |
| Espaço | 13 GB em SSD; 26 GB durante a instalação |

O motor de IA só foi testado no Linux até agora. Detalhes em [docs/technical/requisitos.md](docs/technical/requisitos.md).

## Instalar (Ubuntu)

```bash
git clone https://github.com/SawCunha/TribunalZureta.git
cd TribunalZureta
bash scripts/instalar.sh       # Unity Hub, llama.cpp e modelos de IA; pede 15 GB livres
bash scripts/instalar-voz.sh   # voz da IA, compilada no seu computador
```

Depois, instale a Unity **6000.7.1f1** pelo Unity Hub.

## Experimentar

**Jogo na Unity:** abra a pasta `jogo/` pelo Unity Hub e rode a cena `Assets/Scenes/Menu.unity`.

**Julgamento por texto**, no terminal, com o caso do pombo:

```bash
python3 scripts/testes-ia/jogar.py
```

**Vozes dos juízes e da testemunha**, numa página para ouvir (precisa de `ffmpeg` e do .NET SDK 10; leva alguns minutos na primeira vez):

```bash
python3 scripts/testes-ia/testar-vozes-juizes.py
```

As vozes são geradas por IA, a partir das que vêm com o ZONOS3-Mini.

**Testes**, com o editor fechado:

```bash
~/Unity/Hub/Editor/6000.7.1f1/Editor/Unity -batchmode -runTests -projectPath "$PWD/jogo" -testPlatform EditMode -testResults /tmp/edit.xml -logFile /tmp/edit.log
```

**Simular o equilíbrio**, com milhares de partidas em segundos, sem Unity nem IA:

```bash
dotnet run --project scripts/equilibrio
```

**Gerar o jogo** para Linux e Windows, em `dist/` ([detalhes](docs/technical/compilar.md)):

```bash
python3 scripts/build.py                # no Linux: tudo, com as IAs (12,6 GB)
py scripts\build.py --instalar          # no Windows: instala o que falta e gera o instalador completo
python3 scripts/build.py --sem-ias      # só o jogo
```

O pacote completo de Windows precisa ser gerado num Windows, por causa da voz; essa parte e o instalador ainda não foram testados lá.

## Pastas

| Pasta | Conteúdo |
|---|---|
| `jogo/` | Projeto da Unity |
| `arte/` | Scripts que geram a arte, a música e os efeitos, com uma pasta por caso e por personagem |
| `docs/` | `jogo/` (regras), `casos/`, `personagens/`, `technical/` e o plano |
| `scripts/` | Instalação, geração do jogo, protótipo por texto, testes da IA e simulador de equilíbrio |
| `licencas/` | Licenças das IAs, bibliotecas e fontes |

Comece por [docs/plano.md](docs/plano.md) para ver o que falta, [docs/jogo/tribunal.md](docs/jogo/tribunal.md) para as regras e [docs/technical/motor.md](docs/technical/motor.md) para a IA.

## Licença

Livre para todos: use, copie, modifique, distribua e até venda, desde que mantenha o aviso de autoria. O projeto está sob a [licença MIT](LICENSE).

Bibliotecas, fontes, amostras de som e skills de terceiros seguem as próprias licenças, listadas em [licencas/TERCEIROS.md](licencas/TERCEIROS.md).

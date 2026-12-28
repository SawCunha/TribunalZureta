# Padrões de código e desempenho

Vale para Unity 6.7 LTS (6000.7), C# 9, Mono, Windows e Linux. Pesquisado em 27/12/2026.

- **[F]** é fato documentado: a fonte está no link.
- **[R]** é recomendação nossa para este jogo. Pode mudar se uma medição mostrar outra coisa.

## 1. C#

- **[F]** O compilador da Unity usa C# 9. `record` e `init` exigem declarar `IsExternalInit`, e a Unity pede para não usar `record` em tipos serializados. [Compilador](https://docs.unity3d.com/6000.7/Documentation/Manual/csharp-compiler.html)
- **[R]** Não copie exemplos modernos de .NET (namespace sem chaves, `required`, `[1, 2]` como coleção): são de versões posteriores do C# e não compilam.
- **[F]** Tipos, métodos e constantes em PascalCase; parâmetros e variáveis em camelCase; campo privado com `_`; interface com `I`. [Nomes](https://learn.microsoft.com/en-us/dotnet/csharp/fundamentals/coding-style/identifier-names)
- **[F]** Use `var` só quando o tipo é óbvio e capture só exceções que você sabe tratar. [Convenções](https://learn.microsoft.com/en-us/dotnet/csharp/fundamentals/coding-style/coding-conventions)
- **[F]** Compare ids e nomes internos com `StringComparison.Ordinal`: não depende do idioma do PC e é mais rápido. [Textos](https://learn.microsoft.com/en-us/dotnet/standard/base-types/best-practices-strings)
- **[R]** Mantenha o estilo atual: nomes em português, classes `sealed` e comentário só para o porquê.

## 2. Organização

- **[F]** Assemblies separados (`.asmdef`) compilam mais rápido e obrigam as dependências a ter uma só direção; ciclos são proibidos. [Assemblies](https://docs.unity3d.com/6000.7/Documentation/Manual/assembly-definitions-intro.html)
- **[R]** Mantenha a direção `Jogo → Nucleo`. O `Nucleo` continua sem a Unity (`noEngineReferences`): regras do tribunal, placar, filtro de palavrão, montagem do prompt e leitura da resposta da LLM ficam nele e são testados sem cena.
- **[R]** MonoBehaviour só liga as partes: recebe entrada, chama o núcleo e mostra o resultado.
- **[R]** LLM, STT e TTS ficam atrás de interfaces. Assim os testes usam versões falsas e o papel da IA (Juiz ou Bandido) é um parâmetro, nunca fixo.

## 3. Código assíncrono

- **[F]** Nunca use `Task.Result` nem `Task.Wait()` na thread principal: podem travar o jogo. [Boas práticas](https://docs.unity3d.com/6000.7/Documentation/Manual/programming-best-practices.html)
- **[F]** Nunca espere (`await`) a mesma `Awaitable` duas vezes: ela volta para um pool, e o resultado pode ser erro ou travamento. Para vários consumidores, use `Task`. [Awaitable](https://docs.unity3d.com/6000.7/Documentation/Manual/async-awaitable-introduction.html)
- **[F]** A Unity não para o código em segundo plano ao sair do Play Mode. Passe `Application.exitCancellationToken`. [Continuações](https://docs.unity3d.com/6000.7/Documentation/Manual/async-awaitable-continuations.html)
- **[F]** `destroyCancellationToken` cancela quando o objeto é destruído. [Referência](https://docs.unity3d.com/6000.7/Documentation/ScriptReference/MonoBehaviour-destroyCancellationToken.html)
- **[R]** Todo método assíncrono recebe `CancellationToken`. Cada fala tem o seu, ligado ao da cena: interromper a IA cancela LLM, TTS e áudio juntos.
- **[R]** Rede, disco e leitura de JSON grande rodam fora da thread principal; volte com `Awaitable.MainThreadAsync()` antes de tocar em objetos da Unity.

## 4. Processo da LLM (`llama-server`)

Opções na [documentação do servidor](https://github.com/ggml-org/llama.cpp/blob/master/tools/server/README.md), conferidas no `--help` da versão instalada (b13368).

- **[F]** `--cache-ram` vem com limite de 8192 MiB. **[R]** Em PC de 8 GB de RAM, defina um limite baixo ou `0`.
- **[F]** Sem `-c`, o contexto é o do modelo; `-np` é automático. **[R]** Defina `-c` pelo que foi medido e `-np 1`: há um só jogador.
- **[F]** O servidor escuta em `127.0.0.1`, sem chave, e traz uma página de chat. **[R]** Mantenha esse endereço, escolha uma porta livre, passe `--api-key` gerada a cada partida e use `--no-ui` e `--offline`.
- **[F]** `/health` responde 503 enquanto carrega e 200 quando está pronto. **[R]** Mostre "carregando" até o 200, com tempo limite.
- **[F]** Se a saída do processo é redirecionada e ninguém lê, ele pode travar. Leia `stdout` e `stderr` de forma assíncrona. [Process](https://learn.microsoft.com/en-us/dotnet/api/system.diagnostics.process.beginoutputreadline)
- **[F]** `Application.quitting` não é chamado se o jogo travar ou for morto à força. [Referência](https://docs.unity3d.com/6000.7/Documentation/ScriptReference/Application-quitting.html) **[R]** Guarde o id do processo e, ao abrir, encerre um servidor que tenha sobrado, só depois de confirmar que é o nosso.
- **[F]** Reutilize um único `HttpClient`. [Guia](https://learn.microsoft.com/en-us/dotnet/fundamentals/networking/http/httpclient-guidelines)
- **[F]** Com `ResponseHeadersRead`, a resposta pode ser lida enquanto chega, mas o `Timeout` só cobre os cabeçalhos. [Referência](https://learn.microsoft.com/en-us/dotnet/api/system.net.http.httpcompletionoption) **[R]** Use um cancelamento próprio para "parou de responder".
- **[R]** O filtro de palavrão age antes da tela e da voz. Junte os tokens até o fim da frase, filtre e só então mostre e envie ao TTS.

## 5. Memória e coletor de lixo (GC)

- **[F]** A meta é não alocar memória a cada quadro. Evite LINQ, junção de textos e `GetComponent` em `Update`. [Boas práticas](https://docs.unity3d.com/6000.7/Documentation/Manual/programming-best-practices.html)
- **[F]** O GC incremental divide o trabalho em vários quadros. [GC incremental](https://docs.unity3d.com/6000.7/Documentation/Manual/performance-incremental-garbage-collection.html) **[R]** Deixe ligado, como já está.
- **[F]** Crie o `ContractResolver` do Newtonsoft uma vez e reutilize; para JSON grande, leia por stream. [Newtonsoft](https://www.newtonsoft.com/json/help/html/Performance.htm)
- **[R]** Fora dos trechos repetidos a cada quadro ou token, prefira código claro. LINQ ao abrir um menu não é problema.

## 6. Interface

- **[F]** UI Toolkit e uGUI funcionam no jogo. O primeiro traz layout flexível, temas e ligação de dados; o segundo, ordem de navegação própria e eventos no Inspector. [Comparação](https://docs.unity3d.com/6000.7/Documentation/Manual/UI-system-compare.html)
- **[R]** Use UI Toolkit para menus, falas e placar, e sprites para personagens e cenário. Não misture os dois sistemas na mesma tela.
- **[F]** `TextElement.SetText` com `StringBuilder` ou `char[]` troca o texto sem criar `string`. [SetText](https://docs.unity3d.com/6000.7/Documentation/ScriptReference/UIElements.TextElement.SetText.html) **[R]** Use na fala que aparece aos poucos, no máximo uma vez por quadro.
- **[F]** Anime `translate`, `scale` e `rotate`, não tamanho nem margem: evita recalcular o layout. [Transform](https://docs.unity3d.com/6000.7/Documentation/Manual/UIE-Transform.html)

## 7. Imagens e URP 2D

- **[F]** O atlas junta sprites numa textura e reduz chamadas de desenho. [Atlas](https://docs.unity3d.com/6000.7/Documentation/Manual/sprite/atlas/atlas-introduction.html) **[R]** Faça um por conjunto usado junto (um por personagem, um da interface); fundo de tela cheia fica fora.
- **[F]** Mipmaps gastam 33% a mais de memória. [Mipmaps](https://docs.unity3d.com/6000.7/Documentation/Manual/texture-mipmaps-introduction.html) **[R]** Desligue nos sprites, pois a câmera não se afasta.
- **[R]** Comprima com BC7 e limite o tamanho ao que aparece em 1080p. Uma imagem de 1024² cai de 4 MB para 1 MB.
- **[F]** As luzes 2D criam texturas extras; o padrão é até 4, com metade da resolução. [Renderer 2D](https://docs.unity3d.com/6000.7/Documentation/Manual/urp/2DRendererData-overview.html) **[R]** Use poucas luzes e material Unlit no que não recebe luz.

## 8. Áudio

- **[F]** "Decompress On Load" com Vorbis gasta cerca de 10 vezes mais memória; "Streaming" custa cerca de 200 KB por clipe. [AudioClip](https://docs.unity3d.com/6000.7/Documentation/Manual/class-AudioClip.html) **[R]** Efeito curto descomprimido, música em streaming, voz gravada em mono.
- **[F]** `AudioClip.Create` com `stream: true` pede as amostras por uma função. [Create](https://docs.unity3d.com/6000.7/Documentation/ScriptReference/AudioClip.Create.html) **Escolhido:** `SaidaDeVoz` usa `OnAudioFilterRead` no lugar do clipe, para a legenda não sair antes da voz; a mesma regra vale lá. **[R]** Alimente-a com um buffer circular pré-alocado. Quando faltar som do TTS, preencha com zero; nela, não aloque, não espere e não use a API da Unity.
- **[F]** `Microphone.Start` pode devolver `null`. [Microphone](https://docs.unity3d.com/6000.7/Documentation/ScriptReference/Microphone.Start.html) **[R]** Nesse caso, avise e deixe jogar por texto.

## 9. GPU e RAM divididas com a LLM

- **[F]** Com `vSyncCount = 0` e sem `targetFrameRate`, o jogo desenha o mais rápido possível. A Unity recomenda o VSync. [targetFrameRate](https://docs.unity3d.com/6000.7/Documentation/ScriptReference/Application-targetFrameRate.html) **Decidido pelo usuário (28/12/2026):** 30 quadros fixos e uma única qualidade. Animação anda por `RitmoDeQuadros.Passo`; som e tempo do jogador, por `Time.unscaledDeltaTime`. Nada deve durar menos de 0,1 s (3 quadros). O VSync vem ligado e mostra um quadro a cada N atualizações do monitor, no valor mais perto de 30 sem ficar abaixo (`RitmoDoMonitor`); sem ele, vale o limite de 30. Só `RitmoDeQuadros` escreve `vSyncCount`, `targetFrameRate` e `renderFrameInterval`: quadro a mais é GPU a menos para a LLM.
- **[F]** `OnDemandRendering.renderFrameInterval` reduz só o desenho. [Referência](https://docs.unity3d.com/6000.7/Documentation/ScriptReference/Rendering.OnDemandRendering-renderFrameInterval.html) **[R]** Teste em tela parada, se a LLM ficar lenta.
- **[F]** Com `runInBackground` desligado, o jogo pausa ao perder o foco. [Referência](https://docs.unity3d.com/6000.7/Documentation/ScriptReference/Application-runInBackground.html) **Decidido:** sem foco, o jogo pausa. Quem precisa continuar em segundo plano (carregar a IA, confirmar a tela) usa `SegundoPlano.Manter`, nunca `runInBackground` direto.
- **[F]** `SystemInfo.graphicsMemorySize` é aproximado. [Referência](https://docs.unity3d.com/6000.7/Documentation/ScriptReference/SystemInfo-graphicsMemorySize.html) **[R]** Não o trate como VRAM livre.
- **[R]** Meça jogo, LLM, STT e TTS juntos, num build e no PC mínimo. Medir no Editor engana, pois ele também gasta GPU e RAM.

## 10. Play Mode sem recarregar o domínio

- **[F]** É o padrão na 6.7: campos `static` e assinaturas de eventos estáticos sobrevivem de um Play para o outro. [Domínio](https://docs.unity3d.com/6000.7/Documentation/Manual/domain-reloading.html)
- **[F]** `[AutoStaticsCleanup]` limpa o campo sozinho; o tipo precisa ser `partial`. [Atributo](https://docs.unity3d.com/6000.7/Documentation/ScriptReference/Unity.Scripting.LifecycleManagement.AutoStaticsCleanupAttribute.html)
- **[R]** Evite estado estático. Quando precisar, limpe-o e cancele os eventos em `OnDisable`.

## 11. Testes

- **[F]** Prefira `[Test]`; use `[UnityTest]` só quando precisar pular quadros ou esperar um tempo. [Tipos de teste](https://docs.unity3d.com/6000.7/Documentation/Manual/test-framework/edit-mode-vs-play-mode-tests.html)
- **[F]** Teste pode ser `async Task`, mas `Assert.ThrowsAsync` pode congelar o Editor: use `try/catch`. [Testes assíncronos](https://docs.unity3d.com/6000.7/Documentation/Manual/test-framework/reference-async-tests.html)
- **[R]** Teste o núcleo com LLM falsa: resposta cortada, JSON inválido, demora, cancelamento, palavrão dividido entre tokens e os dois papéis.
- **[R]** Meça antes de otimizar (Profiler, Memory Profiler, Project Auditor) e guarde o número de antes e o de depois.

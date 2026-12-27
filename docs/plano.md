# Tribunal Zureta: plano técnico e de instalação

Base: pesquisa em documentação oficial e testes no PC de desenvolvimento (Ryzen 5 5500, RTX 5060 8 GB, 31 GB de RAM).

## Situação em 27/12/2026: etapa 1 de 5 em andamento, com partes das etapas 2 a 5 adiantadas

**Resumo**
- **Pronto:** regras do julgamento, motor de IA no Linux, IA jogando como os 20 juízes (só código, sem tela), textos dos 20 casos em português, inglês e nos dois espanhóis, tribunal próprio de cada caso, save e conquistas, menu, seleção, cenário animado e barra de ações.
- **Falta para a primeira partida completa:** ligar a IA e as regras à cena `Tribunal` (passos 4 e 5 em "Ligar as regras à LLM e à cena").

**Instalado**
- [x] Unity Hub 4.0.4, git-lfs, .NET SDK 10 e llama.cpp b13368 (Linux; a versão Windows está baixada)
- [x] LLMs: Maritaca S5-nano Q8 e Qwen3.5-9B Q4
- [x] Voz: ZONOS3-Mini compilado para CPU; Nemotron 3.5, Whisper small e Silero baixados
- [x] Unity 6.7 LTS (6000.7.1f1), em uso no projeto
- [ ] PhotoCraft, VectorCraft e FigCraft (só na etapa 4)

**Testado**
- [x] Maritaca nos dois papéis: 1 a 1,5 s por resposta, 4,7 GB de VRAM. Inventa fatos, confessa e dá sentença sozinha; o tom saiu quase sempre irônico
- [x] Primeira execução da LLM teve respostas de 4 a 12 s; não se repetiu, causa não investigada
- [x] Palavrão: a instrução no prompt não basta; o filtro fica no código
- [x] Falar (ZONOS3-Mini): começa em 0,2 s, 1,5 GB de RAM; sotaque brasileiro aprovado pelo usuário
- [x] Ouvir (falas sintéticas): Nemotron escolhido, 4% de erro, 0,6 s por fala, 1 GB de RAM
- [ ] Usuário confirmar se os tons (bravo, irônico, nervoso...) convencem
- [x] Motor de IA (LLM, voz e ouvido) pronto e testado na Unity, em PT-BR, inglês e espanhol, no Linux; ver `docs/tecnico/motor.md`
- [ ] Ouvir com microfone e voz real
- [ ] Motor no Windows: falta compilar o servidor de voz lá
- [x] Três juízes com o caso do pombo; Maritaca melhor que Qwen em português (`docs/tecnico/testes-ia.md`)
- [ ] Qwen3.5-9B em inglês e espanhol; VRAM
- [ ] Tudo ligado junto com limite de 8 GB de RAM
- [ ] Krita para Unity em camadas; Unity no KDE; microfone na Unity
- [ ] RX 580 8 GB (modo leve), se houver uma para testar

**Decidido pelo usuário**
- Tudo local, sem custo de API; mínimo de 8 GB de RAM e 8 GB de VRAM
- Filtro de palavrão ligado por padrão; no modo livre, preconceito, ameaça e insulto sexual continuam barrados. Sotaque do país de cada idioma; Juiz sempre culto, Bandido culto ou com gírias
- Os personagens serão construídos junto com o usuário
- Primeira versão só com os juízes na IA; o jogador é o Bandido
- Crimes sempre doidos, nunca graves
- Narrador com voz clara, que respeita a pontuação
- Textos dos casos e dos juízes em PT-BR, inglês, espanhol da América Latina e da Espanha
- Narração com a duração atual; não dá para pular na primeira vez de cada caso, só ao repetir o caso

**Criado no projeto**
- `scripts/instalar.sh`, `scripts/instalar-voz.sh`, `scripts/testes-ia/testar-voz.py`, `scripts/testes-ia/testar-juizes.py`, `scripts/testes-ia/testar-jogadas.py`, `scripts/testes-ia/testar-improviso.py`, `scripts/testes-ia/testar-reacoes.py` e `scripts/testes-ia/testar-narrador.py`
- `docs/tecnico/requisitos.md`, `docs/personagens/indice.md`, `docs/jogo/tribunal.md`, `docs/jogo/crimes.md` e `docs/casos/`

- `docs/personagens/modelo.md` e `docs/tecnico/testes-ia.md`
- `jogo/`, `docs/jogo/progressao.md` e `docs/tecnico/padroes-codigo.md`: feitos em outra sessão do Claude; ver lá o andamento

**Regras do tribunal e personagens: onde paramos**
- [x] Regras do tribunal, fases, níveis, desvios e Pena Suprema aprovados (`docs/jogo/tribunal.md`, `docs/jogo/crimes.md`)
- [x] 3 juízes criados com o usuário: Incisório Vírgulus, Dramélio Faniquito e Corúncio Espreitov
- [x] Regulamento de 69 artigos aprovado (`docs/jogo/regulamento.md`); o jogador coleciona os que descobre
- [x] O jogo salva os casos já jogados (`Perfil.Jogado`, para pular a narração) e os artigos descobertos (`Perfil.Descobriu`)
- [x] Fichas dos 3 completas e aprovadas (`docs/personagens/indice.md`)
- [x] Falas de exemplo dos 3 juízes aprovadas
- [x] Imagens dos 3 juízes e do Narrador aprovadas (`arte/personagens/previa.png`)
- [x] Outros 17 juízes: nomes aprovados; desenhados e no jogo, com ficha, números, gancho nos 20 casos e história em 3 idiomas
- [x] 17 fichas novas, 20 histórias e juiz responsável de cada caso aprovados pelo usuário em 27/12/2026 (`docs/personagens/indice.md`)
- [x] Desenhos dos 17 e os 340 ganchos novos aprovados pelo usuário em 27/12/2026
- [x] História do juiz: `QuadroDaHistoria`, com botão para reler na seleção. Falta a tela de resultado abri-la na primeira absolvição (`ResumoProgresso.HistoriaLiberada`)
- [x] Uma pasta por caso e por personagem em `docs/`, `arte/` e `Resources/`; código, `docs/` e `scripts/` agrupados por assunto
- [x] Juiz responsável por caso (pedido do usuário), nas regras e na tela de seleção (`docs/jogo/progressao.md`)
- [x] Caso 2 (pombo) aprovado; guia, modelo e índice prontos
- [x] Outros 19 casos: liberados pelo usuário e no jogo, em português
- [x] Inglês e os dois espanhóis: 20 casos completos no jogo e fichas dos 20 juízes, aprovados pelo usuário em 27/12/2026 (guia em `docs/casos/traducao.md`)
- [ ] Ouvir na voz "ebra", "ucchini", "orro", "Desecho" e "Doctor of Lawn"
- [ ] `gerar-juizes.py` e `direcao-<idioma>.json` só em português: a IA ainda não julga nos outros idiomas
- [x] Tribunal de cada caso refeito conforme o texto e a carta, com bancada, palanque e mesa próprios (`arte/casos/<id>/`)
- [x] 20 tribunais aprovados pelo usuário em 27/12/2026 (`arte/casos/<id>/previa.png`)
- [x] Narrador em português aprovado pelo usuário: voz e pausas da amostra `pt-leonor.wav`
- [ ] Narrador em inglês (embolado) e espanhol: precisam de voz nativa
- [ ] Voz do narrador para o jogo: gravação autorizada no estilo da Leonor, ou confirmar se a licença dela permite o uso
- [x] Dramélio reforçado com "Jeito de falar" na ficha (aprovado); ainda repete "balde" e "pano"
- [x] Reconhecimento das jogadas do réu: 31 de 33 frases novas (`docs/tecnico/testes-ia.md`); falta testar com jogadores
- [x] Reações das fichas: 25 de 30 como esperado (`docs/tecnico/testes-ia.md`)
- [x] Citação de artigos reconhecida pelo número e pelo conteúdo
- [x] Regras do julgamento em C# (`Nucleo/Julgamento/`), da primeira fala à Pena Suprema; ver "No código" em `docs/jogo/tribunal.md`
- [ ] Ligar as regras à LLM e à cena, nesta ordem:
  1. **Feito:** textos dos 20 casos em português no jogo, liberados pelo usuário em 27/12/2026 (`scripts/gerar-casos.py`)
  2. **Feito:** instruções dos 20 juízes, tiradas das fichas (`scripts/gerar-juizes.py`), e texto de cada `Direcao` (`Resources/Dados/direcao-pt-BR.json`), em português
  3. **Feito:** jogada, artigo e reação reconhecidos pela IA, e partida inteira por `SessaoDoTribunal`, com recurso (`docs/tecnico/testes-ia.md`)
  4. Cena: narração, eventos, fala do réu, painel do juiz, sentença, recurso e Pena Suprema
  5. `Perfil.SortearDepoimento` no lugar de `Testemunha.Sortear` em `SelecaoDeCasos.cs`; tela de resultado
- [ ] Regras aprovadas que ainda não estão no código: juiz que pula ou inverte fases, e a lista de regras inventadas (falta escrever)
- [ ] Opção de idioma só tem um espanhol; os casos têm dois (América Latina e Espanha)
- [x] Protótipo de texto do julgamento inteiro (`scripts/testes-ia/jogar.py`): 3 roteiros rodaram até a sentença; sem voz e sem medidor de suspeita
- [x] Usuário jogou o protótipo e gostou, mas achou rápido: interrogatório passou de 7 para 34 falas (metade de 69), com o juiz mostrando provas e mudando de assunto
- [x] Segunda instância no protótipo: resumo do narrador e outro juiz
- [x] Testemunha oculta (contra, a favor ou neutra, sorteada) e paciência do juiz no protótipo
- [x] Improviso testado: cada juiz decide se aceita o que o jogador inventa

**Arte dos casos (27/12/2026)**
- [x] Mural de seleção e tribunal dos 20 casos desenhados (`arte/casos/`), importados e conferidos na Unity
- [x] Arte aprovada pelo usuário, com o pedido de que toda cena tenha animação
- [x] Abertura com quadros antes do vídeo: é tudo zueira, feito na doida, conversas com IA e créditos (Mateus Fraga e Samuel Cunha)
- [x] Cena `Selecao`: mural animado, pasta do caso e escolha do juiz, aberta pelos saves do menu
- [x] Cena `Tribunal`: os 20 casos animados com o juiz escolhido, ainda sem julgamento; o aviso "em obras" fica no alto, à esquerda
- [x] Livro do regulamento, aberto pelo livrinho ao lado de Jogar (usa o último save) e pela seleção. Sem nenhum artigo, ensina como obter: mostra os artigos descobertos; os outros, só o número
- [ ] Ligar o julgamento à cena `Tribunal`: narrador, conversa, `Expressar` e `Falando` do juiz, `Perfil.Descobrir` a cada artigo citado ou quebrado, e o resultado
- [x] Abrir o livro durante a partida, com o aviso do artigo 55
- [ ] Punir a consulta ao livro: ligar `ConsultouOsArtigos` a `Julgamento.ConsultarRegulamento()`

**Testemunha (pedido do usuário, 27/12/2026)**
- [x] Sorteio do lado (a favor, neutra ou contra o jogador) e voz disfarçada, prontos no código; regra em `docs/jogo/tribunal.md`
- [x] Depoimentos do caso do pombo: 3 aprovados e 6 novos no mesmo padrão
- [x] Depoimentos dos 20 casos: 180, conferidos e lidos (`python3 scripts/testes-ia/conferir-testemunhas.py`); liberados com os casos
- [x] A IA reconhece a jogada sobre a testemunha em 32 de 34 frases, em 14 casos (`python3 scripts/testes-ia/testar-testemunhas.py`)
- [x] Unity, só as regras: limites da fala, cobrança por silêncio, palavrão do jogador como ofensa e depoimentos vistos no save
- [x] Unity, só o código: modo livre do filtro de palavrão (`Opcoes.PalavraoLivre`)
- [x] Barra de ações na partida, com o livro dos artigos, e tela de Opções para trocar os botões e liberar o palavrão. Só Artigos funciona até o julgamento ser ligado
- [ ] Testar com controle de verdade
- [x] Pacotes do jogo para Linux e Windows gerados no PC (`docs/tecnico/compilar.md`); ainda sem as IAs dentro
- [ ] Abrir e jogar o pacote no Windows
- [ ] Unity: ligar limites da fala e silêncio à tela
- [x] Disfarce da voz ouvido e aprovado pelo usuário (altura 0,72, em `DisfarceDeVoz.cs`)
- [x] Nomes dos casos e os 69 artigos em inglês e espanhol aprovados pelo usuário (`textos.json`)

**Próximo no código:** ligar `SessaoDoTribunal` à cena `Tribunal` (passo 4).

**Próximo com o usuário:** jogar de novo o protótipo, agora com 34 falas e segunda instância (`python3 scripts/testes-ia/jogar.py`, caso do pombo, 3 juízes) e dizer o que é chato ou injusto; ajustar o equilíbrio (`BALANCO` e `REGRAS_DE_PONTO`, valores ainda chutados); depois, microfone.

## Decisões propostas
- **Decidido (27/12/2026):** todas as IAs (LLM, ouvir e falar) rodam localmente, sem API, para não ter custos.
- **Engine:** Unity 6.7 LTS com Mono, que gera Windows e Linux a partir do seu Ubuntu. IL2CPP para Windows exigiria um editor no Windows.
- **LLM em PT-BR:** Maritaca S5-nano Q8, local na GPU (~5,4 GB de VRAM, estimativa). Licença Apache-2.0, pode ir dentro do jogo.
- **LLM nos demais idiomas:** Qwen3.5-9B Q4 (~6,5 GB, estimativa). Se faltar VRAM, Gemma 4 E4B.
- **Execução da LLM:** `llama-server` (llama.cpp) com Vulkan, como processo separado; atende NVIDIA e AMD.
- **PC mínimo (decidido em 27/12/2026):** 8 GB de RAM e 8 GB de VRAM.
- **Ouvir, na CPU:** sherpa-onnx 2.x com Silero (detecta o fim da fala) e Nemotron 3.5 para todos os PCs. Teste com 12 falas sintéticas, 4 threads: Nemotron 4% de erro, ~0,6 s por fala, 1,0 GB de RAM; Whisper small 5%, ~1,7 s, 0,9 GB (fica de reserva). Falta testar com microfone.
- **Falar, na CPU:** ZONOS3-Mini. Medido: começa em ~0,2 s e usa 1,5 GB de RAM. Sotaque aprovado; emoção a confirmar. Supertonic 3 é a reserva leve, sem controle de emoção.
- **Requisitos do PC:** ver `docs/tecnico/requisitos.md`. **Personagens da IA:** ver `docs/personagens/indice.md`.
- **Regras no código:** fatos do caso, provas, pontuação e veredito ficam no jogo; a LLM só interpreta e responde em JSON validado.

## Arte: o que usar da suíte ArtCraft
- **Base:** Krita (já instalado) para personagens, bocas, expressões e cenários; ossos e animação na Unity.
- **Apoio:** FigCraft (rascunho de telas), VectorCraft (ícones), AniCraft (já instalado; efeitos e cenas curtas), PhotoCraft (ponte Krita → PSB).
- **Deixar de fora no início:** EffectCraft e DesignCraft; SoundCraft é opcional. A suíte está em alfa: guardar originais em Krita, PNG ou SVG.

## Instalar (ver o que falta em "Situação")
- Unity Hub, Unity 6.7 LTS com Windows Build Support (Mono), `git-lfs` e .NET SDK.
- PhotoCraft, VectorCraft e FigCraft, pelo ArtCraft Launcher que você já tem.
- llama.cpp Vulkan (Linux e Windows), sherpa-onnx (NuGet) e os modelos acima: cerca de 11 GB de modelos; há 73 GB livres.

## Etapas
1. **Provar os riscos, antes de criar o jogo:** medir VRAM e velocidade na sua RTX 5060; comparar S5-nano e Qwen nas mesmas cenas em PT-BR; confirmar a emoção do ZONOS3-Mini em PT-BR (sotaque já aprovado); medir a RAM total com limite de 8 GB; testar Krita → Unity em camadas, Unity no KDE e microfone no Linux.
2. **Protótipo por texto:** uma sala, um caso, IA como Juiz e jogador como Bandido, arte provisória.
3. **Voz:** apertar para falar, resposta falada frase a frase, boca sincronizada, texto sempre disponível.
4. **Arte e conteúdo:** Juiz, Bandido, tribunal, interface e mais casos.
5. **Outros idiomas e lançamento:** inglês e espanhol, download dos modelos, teste em um PC Windows com GPU.

## Riscos
- Um modelo de 4B pode se perder em sessões longas; por isso resumo do caso e turnos curtos.
- A licença do Supertonic (OpenRAIL-M) restringe uso em "administração da justiça" e o projeto original foi arquivado. Um tribunal fictício deve ficar fora disso, mas confirme com advogado antes de vender. Reserva: vozes Piper, cujo motor é GPL.
- A Steam exige declarar IA gerada ao vivo e descrever as proteções.

## Preciso que você decida
- O jogo será vendido? Isso define o rigor com as licenças de voz.

# Tribunal Zureta: plano técnico e de instalação

Base: pesquisa em documentação oficial e testes no PC de desenvolvimento (Ryzen 5 5500, RTX 5060 8 GB, 31 GB de RAM).

## Situação em 27/12/2026

A partida inteira já roda na Unity, em português, com voz e com os 20 juízes. Falta o usuário jogar uma do começo ao fim e dizer o que ajustar.

Das 5 etapas (no fim deste arquivo), a 1 ainda tem testes de PC e microfone em aberto; as 2, 3 e 4 estão quase prontas; da 5, estão prontos os textos traduzidos e os pacotes sem as IAs.

## Falta decisão do usuário

Nada no momento.

Adiado pelo usuário para depois da primeira versão:
- Jogador no papel de Juiz (medidor de suspeita e conquistas)
- Modo leve para placas mais fracas, como a RX 580 8 GB (`docs/tecnico/requisitos.md`)

## Em aberto

**Para o usuário jogar, ver ou ouvir**
- [ ] Jogar uma partida inteira na Unity (cena `Menu`) e dizer o que é chato ou injusto; os números de equilíbrio (`regras-do-tribunal.json`) ainda são chutes
- [ ] Ouvir os juízes numa partida, principalmente irritados
- [ ] Ouvir o narrador, agora com o mesmo timbre em todas as frases
- [ ] Ouvir na voz "ebra", "ucchini", "orro", "Desecho" e "Doctor of Lawn"
- [ ] Ver as aberturas e as cenas de final dos casos, e aprovar as frases dos finais nos quatro textos (português, inglês e os dois espanhóis)

**Para fazer no código**
- [ ] IA julgando em inglês e espanhol (até lá, a partida é em português, e a voz nativa do narrador não toca): `gerar-juizes.py` e `direcao-<idioma>.json` só existem em português; faltam também os bordões e as falas dos juízes
- [ ] Juiz que pula ou inverte fases: regra aprovada, ainda fora do código
- [ ] Incluir no pacote do jogo todas as IAs, com as duas LLMs (Maritaca e Qwen), e as licenças delas: cerca de 12 GB, mais o jogo
- [ ] Regras inventadas livres: o juiz cria qualquer regra na hora, sem lista pronta; o jogo continua decidindo quando ele pode e quanto isso pesa
- [ ] Dramélio ainda repete "balde" e "pano"
- [ ] Frases de uma palavra às vezes saem com sílabas a mais na voz

**Para testar**
- [ ] Reações e respostas dos outros 17 juízes na Maritaca
- [ ] Qwen3.5-9B em inglês e espanhol, e se cabe em 8 GB de VRAM com o jogo aberto
- [ ] Tudo ligado junto num PC com 8 GB de RAM
- [ ] Fala de 5 minutos: demora da transcrição e se cabe na memória da LLM
- [ ] Reconhecimento das jogadas com jogadores de verdade

**Depende de equipamento**
- [ ] Microfone e voz real: este PC não tem microfone
- [ ] Windows: compilar o servidor de voz, abrir e jogar o pacote, testar a saída de som
- [ ] Controle de verdade
- [ ] Placa AMD

**Só se a arte precisar:** PhotoCraft, VectorCraft, FigCraft e Krita para Unity em camadas.

## Feito

**Jogo na Unity**
- [x] Partida completa: narração, eventos, defesa por texto, painel do juiz, sentença, recurso, Pena Suprema e resultado
- [x] Regras do julgamento em C# (`Nucleo/Julgamento/`); ver "No código" em `docs/jogo/tribunal.md`
- [x] Limites da fala, cobrança por silêncio, palavrão do jogador como ofensa e filtro ligado ou livre nas Opções
- [x] Testemunha oculta com lado sorteado e voz disfarçada
- [x] Barra de ações, com troca de botões, e livro do regulamento, também durante a partida, com punição pela consulta
- [x] Salvar no meio de um julgamento e continuar depois, um por caso (`docs/jogo/progressao.md`)
- [x] Save, conquistas, casos já jogados e artigos descobertos (`docs/jogo/progressao.md`)
- [x] Livro dos juízes, com histórias e placar, e tela de status com a carreira
- [x] História do juiz na primeira absolvição, com botão para reler
- [x] Menu, avisos e créditos da abertura, e a frase "Feito com 80% vozes da cabeça, 19% Claude e 1% Google Search" no rodapé
- [x] Opção de idioma com português, inglês e os dois espanhóis
- [x] Testes sempre sem som (`TestesPlay/Comum/SemSom.cs`)
- [x] Pacotes de Linux e Windows gerados no PC, ainda sem as IAs (`docs/tecnico/compilar.md`)

**Conteúdo**
- [x] Regras do tribunal, fases, níveis, desvios e Pena Suprema aprovados (`docs/jogo/tribunal.md`, `docs/jogo/crimes.md`)
- [x] 69 artigos do regulamento aprovados, em português, inglês e espanhol
- [x] 20 casos em português, inglês e nos dois espanhóis, aprovados (guia em `docs/casos/traducao.md`)
- [x] 180 depoimentos da testemunha, conferidos e liberados com os casos
- [x] 20 juízes: nomes, fichas, histórias, ganchos por caso e juiz responsável, aprovados (`docs/personagens/indice.md`)

**Arte**
- [x] Narrador, o Microfônio Vozeirão, e 20 juízes desenhados e aprovados
- [x] Mural de seleção e tribunal próprio dos 20 casos, animados e aprovados
- [x] Abertura própria de cada caso e outra no recurso; finais de vitória, pena mínima, pena máxima e recurso, mais o da Pena Suprema. Falta o usuário ver

**Voz**
- [x] Vozes dos 20 juízes, geradas por IA, e da testemunha aprovadas pelo usuário e ligadas ao jogo (`Resources/Dados/atores.json`)
- [x] Volume igual e tom estável na fala normal, com gritos e sussurros só na hora certa
- [x] Disfarce da testemunha aprovado (altura 0,72, em `DisfarceDeVoz.cs`)
- [x] Narrador em português aprovado: voz e pausas da amostra `pt-leonor.wav`
- [x] Narrador em inglês (Savannah) e espanhol (Ximena), vozes femininas escolhidas pelo usuário e ligadas em `atores.json`
- [x] Sotaque brasileiro aprovado

**IA e testes** (`docs/tecnico/motor.md` e `docs/tecnico/testes-ia.md`)
- [x] Motor (LLM, voz e ouvido) pronto e testado no Linux, em português, inglês e espanhol
- [x] Maritaca: 1 a 1,5 s por resposta e 4,7 GB de VRAM; melhor que o Qwen em português. As primeiras respostas chegaram a 4 a 12 s uma vez; não se repetiu
- [x] Ouvir: Nemotron escolhido, 4% de erro em falas sintéticas, 0,6 s por fala, 1 GB de RAM
- [x] Falar: ZONOS3-Mini começa em 0,2 s e usa 1,5 GB de RAM
- [x] Jogadas reconhecidas: 31 de 33 frases; sobre a testemunha, 32 de 34
- [x] Reações das fichas: 25 de 30 como esperado
- [x] Artigos reconhecidos pelo número e pelo conteúdo, e improviso aceito ou não conforme o juiz
- [x] Protótipo por texto (`scripts/testes-ia/jogar.py`): o usuário jogou, gostou e achou rápido; o interrogatório passou de 7 para 34 falas

**Instalado no PC de desenvolvimento**
- [x] Unity Hub 4.0.4, Unity 6.7 LTS (6000.7.1f1), git-lfs, .NET SDK 10 e llama.cpp b13368 (a versão Windows está baixada)
- [x] Maritaca S5-nano Q8, Qwen3.5-9B Q4, ZONOS3-Mini compilado para CPU, Nemotron 3.5, Whisper small e Silero

## Decidido pelo usuário
- O jogo não será vendido
- As vozes do jogo são as geradas por IA, sem gravar pessoas
- As IAs vão todas dentro do pacote, sem download separado
- Dá para salvar no meio de um julgamento
- Os juízes podem inventar qualquer regra: "o céu é o limite"
- O narrador se chama Microfônio Vozeirão e tem voz feminina em todos os idiomas: Leonor, Savannah e Ximena
- Tudo local, sem custo de API; mínimo de 8 GB de RAM e 8 GB de VRAM
- Primeira versão só com os juízes na IA; o jogador é o Bandido
- Crimes sempre doidos, nunca graves
- Filtro de palavrão ligado por padrão, no código do jogo; no modo livre, preconceito, ameaça e insulto sexual continuam barrados
- Sotaque do país de cada idioma; Juiz sempre culto, Bandido culto ou com gírias
- Personagens construídos junto com o usuário
- Narrador com voz clara, que respeita a pontuação
- Narração com a duração atual; não dá para pular na primeira vez de cada caso, só ao repetir
- Textos dos casos e dos juízes em PT-BR, inglês, espanhol da América Latina e da Espanha
- Toda cena tem animação

## Decisões técnicas
- **Decidido (27/12/2026):** todas as IAs (LLM, ouvir e falar) rodam localmente, sem API, para não ter custos.
- **Engine:** Unity 6.7 LTS com Mono, que gera Windows e Linux a partir do seu Ubuntu. IL2CPP para Windows exigiria um editor no Windows.
- **LLM em PT-BR:** Maritaca S5-nano Q8, local na GPU (~5,4 GB de VRAM, estimativa). Licença Apache-2.0, pode ir dentro do jogo.
- **LLM nos demais idiomas:** Qwen3.5-9B Q4 (~6,5 GB, estimativa). Se faltar VRAM, Gemma 4 E4B.
- **Execução da LLM:** `llama-server` (llama.cpp) com Vulkan, como processo separado; atende NVIDIA e AMD.
- **PC mínimo (decidido em 27/12/2026):** 8 GB de RAM e 8 GB de VRAM.
- **Ouvir, na CPU:** sherpa-onnx 2.x com Silero (detecta o fim da fala) e Nemotron 3.5 para todos os PCs. Teste com 12 falas sintéticas, 4 threads: Nemotron 4% de erro, ~0,6 s por fala, 1,0 GB de RAM; Whisper small 5%, ~1,7 s, 0,9 GB (fica de reserva). Falta testar com microfone.
- **Falar, na CPU:** ZONOS3-Mini. Medido: começa em ~0,2 s e usa 1,5 GB de RAM. Sotaque e vozes dos juízes aprovados. Supertonic 3 é a reserva leve, sem controle de emoção.
- **Requisitos do PC:** ver `docs/tecnico/requisitos.md`. **Personagens da IA:** ver `docs/personagens/indice.md`.
- **Regras no código:** fatos do caso, provas, pontuação e veredito ficam no jogo; a LLM só interpreta e responde em JSON validado.

## Arte: o que usar da suíte ArtCraft
- **Base:** Krita (já instalado) para personagens, bocas, expressões e cenários; ossos e animação na Unity.
- **Apoio:** FigCraft (rascunho de telas), VectorCraft (ícones), AniCraft (já instalado; efeitos e cenas curtas), PhotoCraft (ponte Krita → PSB).
- **Deixar de fora no início:** EffectCraft e DesignCraft; SoundCraft é opcional. A suíte está em alfa: guardar originais em Krita, PNG ou SVG.

## Instalar (ver o que falta em "Em aberto")
- Unity Hub, Unity 6.7 LTS com Windows Build Support (Mono), `git-lfs` e .NET SDK.
- PhotoCraft, VectorCraft e FigCraft, pelo ArtCraft Launcher que você já tem.
- llama.cpp Vulkan (Linux e Windows), sherpa-onnx (NuGet) e os modelos acima: cerca de 11 GB de modelos; há 73 GB livres.

## Etapas
1. **Provar os riscos, antes de criar o jogo:** medir VRAM e velocidade na sua RTX 5060; comparar S5-nano e Qwen nas mesmas cenas em PT-BR; confirmar a emoção do ZONOS3-Mini em PT-BR (sotaque já aprovado); medir a RAM total com limite de 8 GB; testar Krita → Unity em camadas, Unity no KDE e microfone no Linux.
2. **Protótipo por texto:** uma sala, um caso, IA como Juiz e jogador como Bandido, arte provisória.
3. **Voz:** apertar para falar, resposta falada frase a frase, boca sincronizada, texto sempre disponível.
4. **Arte e conteúdo:** Juiz, Bandido, tribunal, interface e mais casos.
5. **Outros idiomas e lançamento:** inglês e espanhol, modelos dentro do pacote, teste em um PC Windows com GPU.

## Riscos
- Um modelo de 4B pode se perder em sessões longas; por isso resumo do caso e turnos curtos.
- A licença do Supertonic (OpenRAIL-M) restringe uso em "administração da justiça" e o projeto original foi arquivado. Um tribunal fictício deve ficar fora disso, e o jogo não será vendido. Reserva: vozes Piper, cujo motor é GPL.
- A Steam exige declarar IA gerada ao vivo e descrever as proteções.

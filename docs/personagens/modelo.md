# Guia para criar um juiz

Os juízes prontos ficam em `docs/personagens/indice.md` e servem de exemplo. As regras do tribunal estão em `docs/jogo/tribunal.md`. Meta: 20 juízes; 20 criados, 17 com ficha a aprovar.

## Passo a passo
1. Escolher o clima: sério com absurdo, comédia escancarada ou humor sombrio. Hoje são 7, 7 e 6; manter equilibrado.
2. Definir a personalidade em uma frase, com uma contradição ("corrupto, mas elegante e paranoico").
3. Escolher o ponto fraco: o que o faz quebrar as regras.
4. Definir aparência, idade e voz a partir da personalidade.
5. Sugerir 3 ou 4 nomes inventados. O usuário escolhe.
6. Escrever o bordão de abertura e o de sentença.
7. Passar pela lista "Conferir" e mostrar ao usuário. Só ele aprova.
8. Copiar a ficha para `docs/personagens/<id>/ficha.md`, incluir o juiz na tabela de `docs/personagens/indice.md`, escrever a história em `Resources/Personagens/<id>/historia.json` e criar o gancho dele em cada caso de `docs/casos/`.

## Regras fixas (decididas pelo usuário)
- Sempre culto, em qualquer idioma, e com sotaque do país do idioma. Palavrão, só com o filtro livre.
- Nome que não exista na vida real, fácil de pronunciar, que lembre a personalidade (Incisório Vírgulus, Dramélio Faniquito).
- Humano caricato ou criatura de toga. Os 3 primeiros são criaturas; dos 20, 10 são humanos.
- Voz reconhecível só de ouvir, com um tom normal e outro sob pressão.
- Bordão só ao abrir a sessão e ao dar a sentença.
- Nível inicial de 1 (ignora quase tudo) a 5 (segue à risca), que muda na partida.
- O jogo decide nível, desvios e pena; a IA só interpreta.

## Dicas
- **O corpo mostra a emoção:** papel amassa, água transborda. Escolher algo que dê para animar.
- **O ponto fraco nasce da personalidade:** quem ama o regulamento se ofende com crítica ao regulamento.
- **O jogador precisa de um jeito de ganhar e um de se dar mal** com cada juiz.
- **Não repetir:** outro juiz com a mesma voz, o mesmo ponto fraco ou a mesma piada não serve.

## Ficha para copiar

```markdown
### Nome: personalidade em poucas palavras (clima)
- Personalidade: (2 frases)
- Nível inicial: (1 a 5)
- Aparência: (humano ou criatura, e como o corpo mostra a emoção)
- Idade:
- Voz: (tom normal). Sob pressão, (como muda).
- Bordão de abertura: "..."
- Bordão de sentença: "..."
- O que o faz quebrar as regras:
- O que o traz de volta: (prova forte, regra bem citada ou medo de ser pego; qual funciona melhor)
- Reação à bajulação: (amolece ou irrita)
- Reação ao suborno: (o que aceita, ou como recusa)
- Reação ao tédio:
- Desvio favorito: (aceitar suborno, ignorar provas, inventar regras ou punir por irritação)
- Que absurdos aceita no improviso:
- Como zoa na Pena Suprema:
- 3 falas de exemplo: (calmo, irritado e dando a sentença)
```

As falas de exemplo servem para a IA imitar o jeito de falar.

## Desenho
Boca ou olho próprios, fora das peças de `arte/personagens/comum/`, precisam das três bocas (`fala` igual a `False`, `MEIA` ou `True`) e dos olhos de `pecas.momento` (piscando e pensando). Rosto de peça, que não deve piscar, entra em `SEM_PISCAR`, em `gerar_personagens.py`.

## Conferir antes de aprovar
- [ ] Dá para saber quem é sem ver o nome, só pela fala
- [ ] Nome, voz e ponto fraco diferentes dos outros juízes
- [ ] O jogador tem como convencer e como irritar
- [ ] Falas de até 2 frases, cultas e sem palavrão (com o filtro ligado)
- [ ] Zoa o crime e a desculpa, nunca a pessoa do jogador
- [ ] Testado na Maritaca com o caso do pombo, e a voz no ZONOS3-Mini

## Falta nos 3 primeiros
Fichas completas e aprovadas em 27/12/2026. Vozes geradas por IA, aprovadas em 27/12/2026.

A zoação da Pena Suprema está em `docs/jogo/crimes.md`.

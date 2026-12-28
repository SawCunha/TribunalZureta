# Juiz e Bandidos da IA

Os personagens (nomes, personalidades e histórias) **ainda serão construídos com o usuário**. Não criar nem usar nomes por conta própria.

## Decidido (27/12/2026)
- **Palavrão** só com o filtro livre, opção do jogador (`docs/jogo/tribunal.md`). O filtro fica no código do jogo, porque só pedir à IA falhou no teste.
- **Sotaque do país do idioma.** Em PT-BR, sempre brasileiro. Cada idioma precisa de uma voz de referência nativa.
- **Juiz:** sempre culto, em qualquer idioma.
- **Clima e regras:** cada juiz tem o seu clima e o seu nível inicial de seguir as regras; ver `docs/jogo/tribunal.md`.
- **Bandido:** culto ou com gírias, conforme o personagem.
- **Sotaque em PT-BR:** aprovado pelo usuário nas amostras do ZONOS3-Mini. As vozes do jogo são as geradas por IA (decidido pelo usuário em 27/12/2026), a partir das que vêm com o modelo.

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
Prévia com todas em `arte/personagens/previa.svg` e só com o rosto calmo em `previa.png`. As dos 17 novos também estão aprovadas; as expressões de cada um estão no `desenho.py` dele. Cada expressão tem boca fechada e boca aberta (`-fala`); trocar entre elas com `SaidaDeVoz.Nivel`.

| Personagem | Expressões |
|---|---|
| Incisório | `calmo`, `feliz` (burocracia), `irritado` (amassa), `sentenca` |
| Dramélio | `calmo`, `emocionado` (transborda), `ofendido` (ferve), `sentenca` |
| Corúncio | `calmo`, `desconfiado`, `gelado` (sob pressão), `sentenca` |
| Narrador | `calmo` (narração e avisos), `lendo` (depoimento, pena e resumo do recurso) |

**Narrador, Microfônio Vozeirão** (nome escolhido pelo usuário em 27/12/2026)**:** microfone de rádio antigo, de terno e gravata-borboleta, com cara séria. Voz feminina em todos os idiomas: Leonor, Savannah (inglês) e Ximena (espanhol).

## Regras dos juízes
**Quantidade:** 20, seguindo `docs/personagens/modelo.md`. Todas as fichas em português estão aprovadas.

**Nomes:** inventados, que não existam na vida real. O Claude sugere e o usuário escolhe. 

**Aparência:** mistura de humanos caricatos e criaturas de toga. Os 3 primeiros são criaturas; os humanos entram entre os outros 17.

**Vozes:** contraste forte, para reconhecer cada juiz só de ouvir.

**Bordão:** cada juiz tem o seu, dito só ao abrir a sessão e ao dar a sentença.

**Voz:** pronta; ver "Do 4 ao 20", abaixo.

## Os 20 juízes
Cada um tem uma pasta aqui, com a ficha.

| Nº | Juiz | Caso em que é o responsável |
|---|---|---|
| 1 | [Incisório Vírgulus](incisorio-virgulus/ficha.md) | 2 |
| 2 | [Dramélio Faniquito](dramelio-faniquito/ficha.md) | 1 |
| 3 | [Corúncio Espreitov](coruncio-espreitov/ficha.md) | 15 |
| 4 | [Cronúncio Ponteirudo](cronuncio-ponteirudo/ficha.md) | 4 |
| 5 | [Vetústia Naftalina](vetustia-naftalina/ficha.md) | 5 |
| 6 | [Teoremundo Calculéssio](teoremundo-calculessio/ficha.md) | 19 |
| 7 | [Dubitônio Talvezes](dubitonio-talvezes/ficha.md) | 18 |
| 8 | [Bravúrdio Marchante](bravurdio-marchante/ficha.md) | 11 |
| 9 | [Automácio Parafúncio](automacio-parafuncio/ficha.md) | 12 |
| 10 | [Cochílio Pestanudo](cochilio-pestanudo/ficha.md) | 6 |
| 11 | [Gulósio Quitutério](gulosio-quituterio/ficha.md) | 3 |
| 12 | [Estrelúcia Palcovaz](estrelucia-palcovaz/ficha.md) | 9 |
| 13 | [Sortêncio Dadívio](sortencio-dadivio/ficha.md) | 7 |
| 14 | [Bisbilhúncia Fofocaldi](bisbilhuncia-fofocaldi/ficha.md) | 8 |
| 15 | [Rimálio Versejundo](rimalio-versejundo/ficha.md) | 10 |
| 16 | [Pavílio Derretônio](pavilio-derretonio/ficha.md) | 13 |
| 17 | [Espinélia Rancúrdia](espinelia-rancurdia/ficha.md) | 16 |
| 18 | [Funérea Crisântema](funerea-crisantema/ficha.md) | 14 |
| 19 | [Tracílio Roementa](tracilio-roementa/ficha.md) | 20 |
| 20 | [Cartomâncio Profetúrio](cartomancio-profeturio/ficha.md) | 17 |

### Do 4 ao 20
Nomes, fichas, histórias e caso de cada um aprovados pelo usuário em 27/12/2026. O guia para criar outros, em `docs/personagens/modelo.md`.

- **Números de cada um** (nível, paciência, chance de citar artigo): `Resources/Dados/regras-do-tribunal.json`.
- **História**, contada na primeira absolvição: `Resources/Personagens/<id>/historia.json`, nos três idiomas.
- **O que interessa a ele em cada caso:** seção "Ganchos por juiz" em `docs/casos/`.
- **Desenho:** `arte/personagens/<id>/desenho.py`.
- **Voz** dos 20, gerada por IA e aprovada pelo usuário em 27/12/2026: `Resources/Dados/atores.json`, com o tom normal e o de sob pressão.

| Clima | Juízes |
|---|---|
| Sério com absurdo | Incisório, Cronúncio, Vetústia, Teoremundo, Dubitônio, Bravúrdio, Automácio |
| Comédia escancarada | Dramélio, Cochílio, Gulósio, Estrelúcia, Sortêncio, Bisbilhúncia, Rimálio |
| Humor sombrio | Corúncio, Pavílio, Espinélia, Funérea, Tracílio, Cartomâncio |

### Falta
- [x] Fichas, histórias e juiz de cada caso aprovados pelo usuário
- [x] Desenhos dos 17, ganchos e versões em inglês e espanhol aprovados pelo usuário
- [ ] Testar os outros 17 na Maritaca, com o caso do pombo
- [x] Voz dos 20 em português, gerada por IA, aprovada pelo usuário e ligada ao jogo
- [ ] Vozes nativas dos 20 em inglês e espanhol: ligadas ao jogo, falta a aprovação do usuário
- [ ] Bordões e falas em inglês e espanhol (as histórias já estão nos três idiomas)

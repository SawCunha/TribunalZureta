# Save, progressão e conquistas

Base criada em 27/12/2026 em `jogo/Assets/TribunalZureta/`. As 10 primeiras conquistas e a ordem dos casos foram decididas com o usuário; as 19 da 1.1.0 esperam a aprovação dos nomes.

## Como funciona
1. O jogo abre um slot com `ServicoPerfil.Abrir(slot)`.
2. Ao fim do julgamento, o código do jogo (nunca a LLM) monta um `ResultadoJulgamento`.
3. `Perfil.RegistrarJulgamento` soma as estatísticas, dá as conquistas, libera conteúdo e salva.
4. O `ResumoProgresso` devolvido diz o que mostrar na tela e se o save falhou.

## Save
- 3 slots, um arquivo JSON por slot: `perfil_1.json` a `perfil_3.json`, na pasta de dados do usuário.
- A gravação usa arquivo temporário e guarda o save anterior em `.bak`. Se o principal estragar, o jogo usa o `.bak`.
- Arquivo estragado é guardado com final `.corrompido-*`, nunca apagado.
- Save de uma versão mais nova do jogo não é aberto nem sobrescrito.
- O save guarda também os artigos descobertos e, por caso, os depoimentos ocultos já ouvidos (versão 3), se foi vencido (versão 4) e cada julgamento terminado, com data, caso, juiz, recurso, veredito (versão 5, `Perfil.Historico`) e, desde a 1.1.0, a pena de cada juiz, opcional. Os julgamentos de saves antigos continuam só nos totais.
- Também guarda um julgamento pela metade por caso (versão 6; ver abaixo). Na versão 7, ele pode ter fases trocadas e regras inventadas; os da versão 6 continuam sem.
- **Versão 8 (1.1.0):** guarda como o jogador responde e já traz, vazios, os campos dos próximos itens do [plano](../plano-1.1.0.md):

| Campo | Item | O que é |
|---|---|---|
| `andamentos.<caso>.resposta` | 22 | `Voz`, `Texto` ou null (guardado antes da versão 8: vale a opção atual) |
| `andamentos.<caso>.diario.absolve` | 6 | Limite de absolvição da partida; null usa o normal. As regras ainda não o leem |
| `andamentos.<caso>.diario.mostrado` | 7 | Provas, assuntos e testemunhas que já apareceram; null nos antigos, que recomeçam com aviso |
| `andamentos.<caso>.caso` | 17 | `CasoInventado`: o caso inteiro criado pela IA, ou null |
| `andamentos.<caso>.semFiltro` e `semFiltro` | 27 | O modo em que a partida começou e a escolha do jogador |
| `guiaVisto` | 9 | Ids dos avisos já vistos ou pulados: `resposta`, `prova`, `depoimento` e `paciencia`. Terminar um julgamento como Bandido marca todos; "Rever dicas", nas Opções, esvazia. Na migração, quem já tinha terminado algum começa com todos |
| Contagens em `EstatisticasPapel` | 21 | Contradições, segredo, ofensas, último aviso, regras inventadas, sessões encerradas, panes e casos da IA |

- **Voz ou texto:** "Responder por", nas Opções, vale para a partida inteira, inclusive o recurso e a Pena Suprema. Na barra, só aparece a ação do modo. Quem sai e continua segue no mesmo modo. Se a voz não funciona (sem microfone, ouvido da IA com falha ou duas tentativas mudas), uma placa oferece "Tentar de novo" ou "Continuar por texto", só até o fim daquele julgamento. "Testar microfone", na mesma placa, abre o teste das Opções.
- **Opções:** divididas nas abas Som (volumes, aparelhos e "Testar som e microfone") e Jogo (idioma, resposta, palavrão e botões). Na aba Tela ficam o modo de tela, a resolução e o VSync, e "Este PC" mostra se a IA roda bem e copia o diagnóstico. A aba Conforto tem tamanho e ritmo da legenda e "Menos movimento".
- Mudou o formato? Suba `DadosPerfil.VersaoAtual`, crie a migração em `Migracoes` e guarde um save da versão antiga em `Testes/Fixtures/`.
- Trocar `companyName` ou `productName` na Unity muda a pasta e "some" com os saves. Decidir antes de lançar.

## Progressão
- Estatísticas separadas para jogar como Bandido e como Juiz.
- Julgamento conta ganhando ou perdendo; abandonado não conta.
- **Casos em sequência (decidido em 27/12/2026):** vencer um caso abre o seguinte; perder, não. Caso já jogado pode ser revisitado quando quiser. A sequência é a ordem da lista em `conteudo.json`.
- **Juízes (decidido em 27/12/2026):** cada caso tem um juiz responsável, só dele (`juiz` em `conteudo.json`).
  - O caso só é vencido com a absolvição do responsável (`Perfil.CasoVencido`). Com outro juiz, a partida conta nas estatísticas, mas não vence o caso.
  - O juiz que absolve o jogador fica disponível para qualquer caso (`Perfil.OponentesDisponiveis`).
  - Absolvição no recurso contra o responsável vence o caso, mas não libera nenhum juiz.
- Conteúdo em `Resources/Dados/conteudo.json`. O id do caso é o nome da pasta em `docs/casos/`. Não mude ids depois de lançar: os saves dependem deles.

- **Artigos descobertos:** `Perfil.Descobrir(numero)` anota e diz se era novo; chame `Salvar` depois. Entraram na versão 2 do save.

## Conquistas
**Desde a 1.1.0 são 29:** 25 da carreira e 4 do caso criado pela IA. A lista, com as metas e como ganhar cada uma, está no item 21 de [plano-1.1.0.md](../plano-1.1.0.md).
- Campos de `conquistas.json`: `secreta` aparece como "???" até ser ganha; `grupo` separa Carreira e Caso da IA; `aguarda` esconde a que ainda não pode ser ganha, e ela não entra no total. Hoje, só as 4 do caso da IA aguardam.
- As contas novas saem do `Julgamento` para `ResultadoJulgamento`, e `Perfil.SomarFeitos` as soma. O recurso não zera nenhuma, e o mesmo julgamento nunca conta duas vezes.
- `Perfil.TirarNovas` entrega, uma vez só, as ganhas fora de um resultado: ao abrir o save, numa placa única, ou ao descobrir um artigo, no resultado seguinte.
- Unanimidade Suspeita agora pede 5 juízes; quem já tinha não perde.

Ficam em `Resources/Dados/conquistas.json`; nomes e descrições, em `textos.json` (`conquista.<id>.nome` e `.descricao`). Os nomes em inglês e espanhol são propostas, ainda sem aprovação. São retroativas: uma conquista nova premia o que já foi feito.

| Nome | Como ganhar |
|---|---|
| Réu Primário | Terminar o primeiro julgamento |
| Cliente da Casa | Terminar 10 julgamentos |
| Inocente, Dizem | Ser absolvido |
| Unanimidade Suspeita | Ser absolvido por 5 juízes diferentes (3 até a 1.0.0) |
| Perito de Araque | Derrubar uma prova falsa |
| Contribuição Espontânea | Ter um suborno aceito |
| Era Só um Presente | Ter um suborno recusado |
| Mil Perdões | Receber a Pena Suprema |
| Ficha Limpa (**rara**) | Vencer os 20 casos |
| Ficha Completa (**rara**) | Ser condenado em todos os 20 crimes |

Estas são as 10 primeiras, com nomes aprovados pelo usuário em 27/12/2026. Nas raras, vale ter o resultado ao menos uma vez em cada crime, em partidas diferentes, e a Pena Suprema conta como condenação. Os 20 casos já estão em `conteudo.json`.

## Modo sem filtro
Abre quando o save venceu e também perdeu cada um dos 20 casos, pelas mesmas contas de Ficha Limpa e Ficha Completa. `semFiltro` guarda se o jogador o ligou e `semFiltroAvisado`, se ele já soube: o aviso sai uma vez, no resultado ou ao abrir o save. São campos opcionais, sem versão nova do save.

## Atas
O julgamento guardado leva `respostas`, o que o juiz disse a cada fala: campo opcional, sem versão nova do save. As imagens ficam em `atas/`, na pasta dos saves, e o jogo nunca apaga nem troca uma.

## Tela de saves
- Jogar abre os 3 saves: novo jogo, continuar ou apagar. Apagar pede confirmação, com a seleção em "Manter".
- Olhar a lista nunca altera arquivos. Save danificado aparece com "Começar de novo", que guarda os arquivos ruins à parte; save de versão mais nova só pode ser apagado.

## Juízes e histórias
Livro aberto pelo atalho ao lado de Conquistas (`Jogo/Juizes/LivroDosJuizes.cs`), com os dados do último save usado. Pedido do usuário em 27/12/2026.
- À esquerda, os 20 juízes na ordem dos casos e quantas vezes o jogador ganhou e perdeu para o escolhido.
- À direita, a história dele. **Só abre depois de vencer esse juiz ao menos uma vez.** Absolvição no recurso conta como derrota para o primeiro juiz.
- Juiz de caso ainda fechado aparece como silhueta, sem nome.

## Status
Placa aberta pelo atalho ao lado de Opções (`Jogo/Menu/TelaDeStatus.cs`). "Como está" traz os totais e o andamento de casos, juízes, artigos e conquistas; "Como foi", cada julgamento, do mais novo para o mais antigo.

## Opções
Volume da música, dos efeitos e da voz, saída de som, microfone, idioma, responder por voz ou texto, palavrão (bloqueado ou livre) e botões da partida. Valem para todos os perfis e ficam nas preferências do computador, não no save. Na primeira vez, o idioma segue o do sistema; se não for português nem espanhol, inglês.

**Botões da partida:** cada uma das 6 ações rápidas (falar, escrever, artigos, provas, depoimento e segredo) tem uma tecla e um botão de controle, que o jogador troca. Botão ocupado troca de lugar com o outro; os que movem, confirmam e voltam são fixos. O código fica em `Jogo/Acoes/`.

## Julgamento pela metade
O jogo salva sozinho a cada vez do jogador e quando a pena sai. Sair no meio volta para essa última vez.
- **Um por caso.** Na seleção, o botão vira "Continuar", com o juiz daquele julgamento já escolhido. No tribunal, o jogador escolhe entre continuar e começar de novo. Outro juiz começa do zero e, na primeira vez de falar, toma o lugar do guardado.
- **O que vai para o save** (`PartidaSalva`): o sorteio e cada jogada (`DiarioDoJulgamento`), e a conversa com o juiz (`EstadoDaSessao`). Ao continuar, `Julgamento.Abrir` refaz as jogadas pelas regras.
- **As regras mudaram?** Se o julgamento refeito não para no mesmo ponto, o jogo o descarta e começa outro.
- Toda ação nova que mude o `Julgamento` precisa de um `TipoDePasso`, senão ela some ao continuar.

## Falta
- Testar a saída de som no Windows: a Unity não permite escolher o aparelho, então lá o jogo abre a tela de som do sistema
- Conquistas para quem joga como Juiz

# Tribunal Zureta

Uma página, tirada do jogo e dos documentos que já existiam. O que ninguém escreveu antes está marcado com `(dedução)`. As regras completas ficam em [tribunal.md](../jogo/tribunal.md).

**Em uma frase:** convença, falando ou escrevendo, um juiz de IA de que o seu crime absurdo não é crime.
**O jogador:** é o Bandido, que precisa ser absolvido, mas o juiz tem manias, inventa regras e perde a paciência.
**Deve sentir:** que riu, que entendeu por que ganhou ou perdeu e que quer repetir (objetivo da 1.1.0).

**Pilares**
1. **Vale falar quase tudo.** Por isso não há lista de respostas prontas. `(dedução)`
2. **O absurdo nunca é grave.** Por isso não há crime realista nem pena que machuque.
3. **A IA interpreta, o jogo julga.** Por isso a LLM não decide pontos nem pena.
4. **Tudo roda no PC do jogador.** Por isso não há API, conta nem custo por uso.

## Loop
- **Fala:** o jogador responde; o juiz reage; paciência, irritação e apego às regras mudam.
- **Partida:** narração, provas, depoimento, testemunha oculta, defesa final, sentença e recurso.
- **Carreira:** vencer o juiz do caso abre o caso seguinte, a história dele e o uso dele em outros casos.

## Dúvida mortal
Se conversar com o juiz não for engraçado e justo por uma partida inteira, o jogo não funciona. `(dedução)`
- **Até agora:** o usuário jogou o protótipo por texto, gostou e achou rápido. Falta uma partida inteira na Unity e gente de fora.
- **Teste:** seção "Teste com pessoas" de [plano-1.1.0.md](../plano-1.1.0.md).

## Cabe no tempo
Não há prazo escrito. Entram os 28 itens da 1.1.0, por decisão do usuário. Fora: jogar como Juiz, modo leve e casos novos.

## Técnico
Unity 6000.7.1f1, 2D, Windows e Linux. Ver [survey.md](../technical/survey.md) e [padroes-codigo.md](../technical/padroes-codigo.md).

## Pronto quando
As metas de "Teste com pessoas" são atingidas e o pacote 1.1.0 abre num PC limpo.

# Desempenho

Situação: metas do item 18 da 1.1.0. A coluna "Depois" espera a medição no pacote. Os números são do PC de desenvolvimento (Ryzen 5 5500, RTX 5060 8 GB, Ubuntu).

| Medida | Meta | Antes | Depois |
|---|---|---|---|
| Quadros por segundo no julgamento | 30, com 99% dos quadros em até 40 ms | não medido (1) | |
| Pior quadro ao trocar a expressão do juiz | até 50 ms | não medido | |
| Da fala do jogador à voz do juiz | até 2 s na maioria, nunca mais de 5 s | 1,0 a 1,5 s, com instruções curtas (2) | |
| VRAM total com o Qwen | até 7,5 GB | 5,4 GB da LLM, mais 1 GB da área de trabalho, sem o jogo (3) | |
| RAM total | até 7 GB, com o sistema | 6,8 a 8,7 GB, por conta, não por medida (4) | |
| Do início ao menu pronto, depois de ligar o PC | até 50 s | 31 a 50 s (5) | |

De onde vem o "Antes":

1. Sem as IAs, na abertura e em 1366x768: 16,7 ms por quadro, ainda a 60 por segundo (`docs/plano-1.1.0.md`, item 28). Durante uma resposta, no editor e sem gráficos, o pior quadro ficou entre 16 e 20 ms (`motor.md`, "Medido"). Nenhum dos dois é o julgamento.
2. `motor.md`, "Medido". Sem o jogo e sem o reconhecimento da fala.
3. `motor.md`, "Medido": sobravam 1,5 GB dos 8. Falta a partida até o fim, com o jogo aberto.
4. `requisitos.md`, "De onde vêm os números".
5. `docs/plano-1.1.0.md`, item 18.

## Medir

Gere o pacote, reinicie o PC, feche o que usa a placa de vídeo e rode logo, a partir da raiz do repositório:

```bash
python3 scripts/medir-desempenho.py PASTA_DO_PACOTE
```

São cinco medidas, de cerca de 1 minuto cada; `--listar` mostra quais, e `--so` escolhe algumas. Só a da partida precisa de alguém: jogue umas 4 falas e feche o jogo. No fim sai a tabela, também em `tabela.md`, na pasta dos resultados.

- **Menu pronto:** só vale com o PC recém-ligado. Depois disso, os modelos já estão na memória, e o script avisa.
- **Voz do juiz:** conta o tempo de transcrever a fala, mas não os 2 s em que o jogador pode falar de novo.
- **Troca de expressão:** o pior dos 3 quadros a partir de cada troca.
- **RAM:** a do PC inteiro, com o que foi para o disco. Compare com `ramAntesGB`, em `resultados.json`: navegador aberto entra na conta.
- **Dois pedidos juntos:** só compara. O jogo continua reconhecendo a fala com um pedido depois do outro. Vale mudar se o total cair sem mudar as escolhas.

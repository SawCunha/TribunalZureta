# Requisitos do PC

Situação: proposta de 27/12/2026. "Medido" = no PC de desenvolvimento (Ryzen 5 5500, RTX 5060 8 GB, Ubuntu). O resto é estimativa até haver um protótipo.

## Mínimo
- **CPU:** 4 núcleos com AVX2, como Ryzen 3 3100 ou Core i3-10100.
- **RAM:** 8 GB, com navegador e outros programas fechados.
- **GPU:** 8 GB de VRAM com Vulkan, como RTX 3050 8 GB ou RX 6600.
- **Espaço:** 13 GB em SSD, com todos os idiomas. Para instalar, 26 GB, contando o arquivo baixado, que pode ser apagado depois.
- **Sistema:** Windows 10/11 ou Ubuntu 22.04/24.04 Desktop, 64 bits.
- **Microfone:** opcional, pois sempre dá para digitar.

## Recomendado
- **CPU:** 6 núcleos, como Ryzen 5 5500.
- **RAM:** 16 GB.
- **GPU:** RTX 4060 / RTX 5060 8 GB ou melhor.
- **Espaço:** 30 GB em SSD.

## De onde vêm os números
- **CPU, medido:** com a voz presa a 4 núcleos do Ryzen 5 5500, a fala começa em 0,2 s e é gerada 2 vezes mais rápido do que é falada. Um núcleo mais antigo será mais lento.
- **VRAM, medido:** a Maritaca S5-nano Q8 com contexto de 8 mil tokens ocupa 4,7 GB. O Qwen3.5-9B deve ocupar cerca de 6,5 GB (não medido).
- **GPU, medido:** resposta completa em 1 a 1,5 s na RTX 5060. Na RTX 3050, estimativa de 2 a 3 s.
- **Espaço:** Maritaca 4,6 GB; Qwen 5,7 GB; falar 1,2 GB; ouvir 0,65 GB; jogo 0,4 GB. O pacote de Linux com tudo mede 12,6 GB (`docs/technical/compilar.md`).
- **Ubuntu, conferido:** o pacote pede glibc 2.35 ou mais nova. Num contêiner 22.04 só faltaram `libgomp1` e `libvulkan1`, que o Ubuntu Desktop já traz.

## Conta da RAM em 8 GB
- Windows: 3 a 4 GB (estimativa)
- Jogo: cerca de 1 GB (estimativa)
- Voz: 1,5 GB (medido, com `--batch 1 --zac-threads 1`)
- Ouvir (Nemotron): 1 GB (medido, incluindo o programa de teste)
- LLM: 0,3 a 1,2 GB (o processo mostra 2 GB, mas parte é memória do driver ou que o sistema pode liberar; falta confirmar no Windows)
- **Total: 6,8 a 8,7 GB.** Está no limite. Se não couber, o jogo carrega ouvir e falar um de cada vez.

## Tela
- Mínimo de 1280x720.
- Se a tela ficar sem imagem, abra o jogo com `-screen-width 1280 -screen-height 720 -screen-fullscreen 0`: a linha de comando vale sobre a escolha guardada.

## Falta validar
- Limites de "Conferir o PC" (bom até 2 s, lento até 5 s para uma resposta curta): são provisórios.
- Tudo ligado ao mesmo tempo com 8 GB de RAM, no Windows. No Linux, com a memória limitada, também falta medir.
- GPU AMD e uma GPU mais fraca de 8 GB.
- **Modo leve para RX 580 8 GB:** adiado pelo usuário para depois da primeira versão. Escolhido sozinho pelo jogo ao medir a placa; muda só a IA, nunca a imagem. Deve rodar com a Maritaca Q4 (2,8 GB) e respostas curtas, em 3 a 6 s (estimativa); o Qwen3.5-9B deve ser lento demais.
- Qwen3.5-9B em 8 GB de VRAM com o jogo aberto.

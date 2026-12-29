---
id: T028
status: doing
milestone: E04
skills: graphics-vulkan, code-performance
---
# T028 Vulkan no desenho e 30 quadros por segundo, suavizados

Resultado, tarefas e "Pronto quando": item 28 de [plano-1.1.0.md](../../../plano-1.1.0.md).

## Falta
Rodar os testes; medir no pacote com `scripts/medir-desenho.py`; aquecer os pipelines; o usuário aprovar o movimento em 30 quadros. O MSAA depende do T018 (desligar o HDR).

## Evidência
Em 28/12/2026: compila na Unity, que confirmou Vulkan e OpenGL no Linux e DirectX no Windows.

Estudo de 28/12/2026, registrado no plano. O usuário escolheu 30 quadros com contornos suavizados; o ganho de placa e de imagem ainda não foi medido.

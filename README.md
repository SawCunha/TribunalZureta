# Tribunal Zureta

Um jogo 2D de tribunal em que os crimes são absurdos e o juiz é uma inteligência artificial. Você é o Bandido: fale ou digite a sua defesa e tente convencer o juiz de que alugar um pombo não é crime.

![O Narrador e os juízes](arte/personagens/previa.png)

> **Em desenvolvimento.** O menu, a seleção de casos e o tribunal animado já funcionam na Unity, mas o julgamento ainda não está ligado à cena. Ele pode ser jogado por texto, no terminal.

## Como é o jogo

- **20 casos** absurdos, nunca graves, abertos em sequência.
- **20 juízes**, cada um com o seu caso, a sua mania e uma história que ele só conta depois de absolver você.
- **69 artigos** no regulamento, que você descobre e coleciona.
- **Voz ou texto:** o juiz ouve, responde falando e muda de tom.
- **IA no seu computador:** sem conta, sem API e sem custo por uso.
- **Idiomas:** português do Brasil, inglês e espanhol (América Latina e Espanha). Parte da tradução ainda está pendente.

Na primeira versão, a IA faz só os juízes. Depois, também será possível ser o Juiz e julgar um Bandido feito pela IA.

## Requisitos

| | Mínimo previsto |
|---|---|
| Sistema | Windows 10/11 ou Ubuntu 22.04/24.04, 64 bits |
| Processador | 4 núcleos com AVX2 |
| Memória | 8 GB |
| Placa de vídeo | 8 GB de VRAM, com Vulkan |
| Espaço | 10 GB só em português; 16 GB com todos os idiomas |

O motor de IA só foi testado no Linux até agora. Detalhes em [docs/tecnico/requisitos.md](docs/tecnico/requisitos.md).

## Instalar (Ubuntu)

```bash
git clone https://github.com/SawCunha/TribunalZureta.git
cd TribunalZureta
bash scripts/instalar.sh       # Unity Hub, llama.cpp e modelos de IA; pede 15 GB livres
bash scripts/instalar-voz.sh   # voz da IA, compilada no seu computador
```

Depois, instale a Unity **6000.7.1f1** pelo Unity Hub.

## Experimentar

**Julgamento por texto**, com o caso do pombo:

```bash
python3 scripts/testes-ia/jogar.py
```

**Jogo na Unity:** abra a pasta `jogo/` pelo Unity Hub e rode a cena `Assets/Scenes/Menu.unity`.

**Testes**, com o editor fechado:

```bash
unity test jogo --mode EditMode --output /tmp/edit.xml
```

**Gerar o jogo** para Linux e Windows, em `dist/` ([detalhes](docs/tecnico/compilar.md)):

```bash
bash scripts/compilar.sh
```

## Pastas

| Pasta | Conteúdo |
|---|---|
| `jogo/` | Projeto da Unity |
| `arte/` | Scripts que geram a arte, a música e os efeitos, com uma pasta por caso e por personagem |
| `docs/` | `jogo/` (regras), `casos/`, `personagens/`, `tecnico/` e o plano |
| `scripts/` | Instalação, protótipo por texto e testes da IA |

Comece por [docs/plano.md](docs/plano.md) para ver o que falta, [docs/jogo/tribunal.md](docs/jogo/tribunal.md) para as regras e [docs/tecnico/motor.md](docs/tecnico/motor.md) para a IA.

## Licença

Livre para todos: use, copie, modifique, distribua e até venda, desde que mantenha o aviso de autoria. O projeto está sob a [licença MIT](LICENSE).

Bibliotecas, fontes, amostras de som e skills de terceiros seguem as próprias licenças, listadas em [licencas/TERCEIROS.md](licencas/TERCEIROS.md).

# Gerar o jogo (build)

Linux e Windows, 64 bits, com Mono. O método de build é `Compilador.Compilar`, em `jogo/Assets/TribunalZureta/Compilacao/`, usado no PC e no GitHub.

O pacote leva só o jogo. A LLM, a voz e o ouvido continuam vindo de `scripts/instalar.sh` e `scripts/instalar-voz.sh`.

## No PC

```bash
unity install-modules --editor-version 6000.7.1f1 -m windows-mono   # só uma vez, para gerar Windows
bash scripts/compilar.sh                                            # os dois, em dist/
bash scripts/compilar.sh linux                                      # só um
bash scripts/compilar.sh --desenvolvimento                          # com o Profiler
VERSAO=0.2.0 bash scripts/compilar.sh                               # sem isso, a versão vem do git
```

Pode rodar com o editor aberto: compila uma cópia em `~/.cache/tribunal-zureta/compilacao/`, com os arquivos salvos no disco. Os registros ficam na mesma pasta.

## No GitHub

`.github/workflows/compilar.yml` usa a [GameCI](https://game.ci) e roda:

| Quando | O que faz |
|---|---|
| Push na `main` que mexe em `jogo/` | Testes EditMode, depois Linux e Windows |
| Botão *Run workflow*, na aba Actions, sem versão | O mesmo |
| Botão *Run workflow* com uma versão, como `0.1.0` | O mesmo, e lança a versão |

Os pacotes ficam em *Artifacts*, na página da execução, por 14 dias.

### Configurar, uma vez

A Unity exige uma licença também no servidor. A Personal serve, com dois secrets em *Settings → Secrets and variables → Actions*:

- `UNITY_EMAIL`
- `UNITY_PASSWORD`

```bash
gh secret set UNITY_EMAIL      # pergunta o valor, sem mostrar na tela
gh secret set UNITY_PASSWORD
```

- A conta precisa ter senha própria (não serve login do Google, Apple etc.) e estar **sem verificação em duas etapas**, que o servidor não consegue responder.
- Recomendado: uma conta Unity só para isso. Assim a sua fica protegida e as vagas da licença não são divididas com o seu PC.
- Quem pode enviar código ao repositório consegue escrever um workflow que lê os secrets. Pull requests de forks não os recebem, e este workflow nem roda neles.

### Lançar uma versão

Pelo botão *Run workflow*, na `main`, ou pelo terminal:

```bash
gh workflow run compilar.yml -f versao=0.1.0
```

1. Grava a versão no projeto (`bundleVersion`), com um commit na `main`. Depois, rode `git pull`.
2. Testa e compila esse commit.
3. Só se tudo passar, cria a tag `v0.1.0` e publica a release com os pacotes de Linux e Windows.

Não crie a tag à mão. Se falhar no meio, rode de novo com a mesma versão.

### Se falhar

- **"no available Personal seats":** uma execução interrompida prendeu a vaga. Entre em <https://id.unity.com>, libere a ativação e rode de novo.
- **Ao trocar a versão da Unity:** confira se a GameCI já tem a [imagem](https://hub.docker.com/r/unityci/editor/tags) dela.
- As ações e a CLI da GameCI têm versão fixa no workflow, porque recebem a senha. Atualize de propósito.

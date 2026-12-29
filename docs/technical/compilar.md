# Gerar o jogo (build)

Linux e Windows, 64 bits, com Mono. O método de build é `Compilador.Compilar`, em `jogo/Assets/TribunalZureta/Compilacao/`, usado no PC e no GitHub.

O pacote completo, com a LLM, a voz e o ouvido, é gerado no PC. O GitHub não tem os modelos e gera só a versão sem as IAs, para conferência.

## No PC

Um script só, em Python 3.11 ou mais novo, para Linux e Windows. Ele não roda testes.

```bash
python3 scripts/build.py                  # tudo; no Windows: py scripts\build.py
python3 scripts/build.py --conferir       # só diz o que falta instalar
python3 scripts/build.py --instalar       # instala antes os programas que faltam
python3 scripts/build.py --sem-ias        # só o jogo
python3 scripts/build.py linux            # só um sistema
python3 scripts/build.py --versao 0.2.0   # sem isso, a versão vem do git
python3 scripts/build.py --desenvolvimento # com o Profiler
```

Na ordem: confere os programas, baixa as IAs (12 GB, com retomada), compila o servidor de voz, atualiza os textos dos casos e dos juízes, compila o jogo e empacota. Rodar de novo pula o que está pronto.

| Onde roda | O que gera |
|---|---|
| Linux | Linux completo. Windows sem as IAs, ou completo se `voz/servidor/windows/zonos3-server.exe` já existir |
| Windows | Só o de Windows, completo. **Ainda não testado num Windows** |

Precisa da Unity na versão do projeto, com licença ativa (abra o Unity Hub e entre na conta). No Linux, a voz é compilada no Docker; no Windows, com o Visual Studio Build Tools e o Rust, que `--instalar` traz pelo `winget`, junto com Git, NSIS e Unity Hub. Se o editor estiver fora do lugar de costume, aponte com `UNITY_EDITOR`.

| Sai em `dist/` | Sem as IAs | Com as IAs |
|---|---|---|
| Linux | `...-linux-sem-ias.tar.gz` | `...-linux.tar`, 12,6 GB |
| Windows | `...-windows-sem-ias.zip` e `...-windows-sem-ias-instalador.exe` | pasta `...-windows-instalador/` |

Pode rodar com o editor aberto: compila uma cópia em `~/.cache/tribunal-zureta/compilacao/` (no Windows, `%LOCALAPPDATA%\tribunal-zureta-cache\compilacao`), com os arquivos salvos no disco. Os registros ficam na mesma pasta.

### As IAs no pacote

`scripts/juntar-ias.py` confere as somas de `scripts/ias.sha256` e monta a pasta `ia`, ao lado do executável, com os mesmos caminhos de `ArquivosDeIA.cs`. Entram só os arquivos em uso, e o script para se um programa depender de algo que não venha junto ou não seja do Ubuntu 22.04 ou do Windows. Voz nova em `atores.json`: inclua a soma em `ias.sha256`.

- O `.tar` de Linux não é comprimido: apertar os modelos ganha só uns 5% e demora.
- `scripts/instalar-voz.sh` compila a voz só para este PC. A do pacote vem de `scripts/compilar-voz.sh`, feita no Ubuntu 22.04 para qualquer CPU com AVX2.
- As licenças ficam em `licencas/`. Trocou um modelo ou uma biblioteca? Atualize `licencas/TERCEIROS.md`.

### No Linux: atalho

O pacote traz `atalho.sh`: `bash atalho.sh` põe o jogo, com ícone, no menu de programas do usuário; `bash atalho.sh remover` tira. Mudou a pasta de lugar? Rode de novo.

### No Windows: instalador

Feito com o NSIS (`scripts/instalador.nsi` e `scripts/instalador-windows.py`), em português, inglês e espanhol.

- Instala só para o usuário, sem administrador, em `%LOCALAPPDATA%\Programs\Tribunal Zureta`, com atalhos no menu Iniciar e na área de trabalho.
- O NSIS [não passa de 2 GB](https://nsis.sourceforge.io/Features), então as IAs ficam na pasta `ia`, ao lado do `.exe`. Os dois têm de ser distribuídos juntos.
- Confere o espaço em disco e a soma SHA-256 de cada arquivo de IA copiado. Se algo falhar, avisa e desfaz.
- Desinstalar apaga, pelo nome, só o que foi instalado. Os saves ficam (`docs/jogo/progressao.md`).
- Uma versão nova tira a antiga antes de instalar.
- Sem assinatura digital, o Windows avisa que não conhece o programa.
- `ia` sai como hardlinks dos modelos instalados: não ocupa espaço, mas não altere os arquivos de lá.

**API de desenho:** no Linux, Vulkan primeiro e OpenGL de reserva; no Windows, DirectX. Para medir quadros, placa e LLM no pacote, com o PC livre: `python3 scripts/medir-desenho.py PASTA_DO_PACOTE`.

## No GitHub

`.github/workflows/compilar.yml` usa a [GameCI](https://game.ci) e só roda pelo botão *Run workflow*, na aba Actions: testes EditMode, depois Linux e Windows, sem as IAs.

Serve só de conferência: o jogo não é publicado pelo GitHub. Os pacotes ficam em *Artifacts*, na página da execução, por 14 dias.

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

### Se falhar

- **"no available Personal seats":** uma execução interrompida prendeu a vaga. Entre em <https://id.unity.com>, libere a ativação e rode de novo.
- **Ao trocar a versão da Unity:** confira se a GameCI já tem a [imagem](https://hub.docker.com/r/unityci/editor/tags) dela.
- As ações e a CLI da GameCI têm versão fixa no workflow, porque recebem a senha. Atualize de propósito.

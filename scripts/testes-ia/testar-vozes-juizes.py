#!/usr/bin/env python3
"""Grava a voz de cada juiz e da testemunha e monta uma página única para ouvir.

    python3 scripts/testes-ia/testar-vozes-juizes.py                   # grava o que falta ou mudou
    python3 scripts/testes-ia/testar-vozes-juizes.py --refazer <id>    # grava de novo esse juiz (ou "testemunha")

As vozes ficam em Resources/Dados/atores.json, o mesmo que o jogo usa; as falas vêm das fichas e do caso do pombo. Quem fala é o código do jogo
(scripts/motor), com as mesmas pausas e o mesmo disfarce. Precisa de ffmpeg.
Página: ~/.local/share/tribunal-zureta/amostras/juizes/vozes.html (com os áudios dentro).
"""
import base64, difflib, html, json, os, re, shutil, subprocess, sys, unicodedata
from pathlib import Path

RAIZ = Path(__file__).resolve().parents[2]
BASE = Path(os.environ.get("TRIBUNAL_BASE", Path.home() / ".local/share/tribunal-zureta"))
SAIDA = BASE / "amostras/juizes"
PERSONAGENS = RAIZ / "jogo/Assets/TribunalZureta/Resources/Personagens"
ATORES = json.loads((RAIZ / "jogo/Assets/TribunalZureta/Resources/Dados/atores.json").read_text())
TENTATIVAS = 3
ALTURA_DO_TIMBRE = {"Leonor": 228, "Thiago": 112}  # Hz, sem controles


def falas_da_ficha(id):
    ficha = (RAIZ / f"docs/personagens/{id}/ficha.md").read_text()
    def campo(nome):
        return re.search(rf"^\s*- {nome}: (.+)$", ficha, re.M).group(1).strip()
    exemplos = re.findall(r'^  - (?!Bordão)(.+?): "(.+)"$', ficha, re.M)[:3]
    abertura = campo("Bordão de abertura").strip('"')
    nome, resumo = re.match(r"# (.+?): (.+)", ficha).groups()
    # Rótulo, texto e se é sob pressão
    falas = [("Abertura", abertura, False), (exemplos[0][0], exemplos[0][1], False),
             (exemplos[1][0], exemplos[1][1], True), ("Sentença", exemplos[2][1], False)]
    return nome, re.sub(r"\s*\(.*\)$", "", resumo), campo("Voz"), falas


def testemunhas():
    caso = (RAIZ / "docs/casos/02-pombo-aluguel/pt-BR.md").read_text()
    saida = []
    for n, (lado, timbre) in enumerate((("Contra", "Leonor"), ("Favor", "Thiago"), ("Neutro", "Leonor")), 1):
        quem = re.search(rf"^### Testemunha {n}: (.+)$", caso, re.M).group(1)
        bloco = re.search(rf"^#### {lado} {n}\n((?:>.*\n?)+)", caso, re.M).group(1)
        linhas = [l[1:].strip() for l in bloco.splitlines() if l[1:].strip()][:3]
        saida.append((quem, lado, timbre, "\n".join(linhas)))
    return saida


def montar():
    lista, cartoes = [], []
    for id, voz in ATORES.items():
        if "tom" not in voz:
            continue
        nome, resumo, descricao, falas = falas_da_ficha(id)
        itens = []
        for i, (rotulo, texto, pressao) in enumerate(falas, 1):
            tom = {**voz["tom"], **(voz["pressao"] if pressao else {})}
            arquivo = f"{id}-{i}"
            lista.append({"Arquivo": arquivo, "Texto": texto, "Timbre": voz["voz"], "Tom": tom, "Semente": voz.get("semente", 7),
                          "AlturaFixa": voz["alturaSobPressao" if pressao else "altura"]})
            itens.append((rotulo + (" (sob pressão)" if pressao else ""), texto, arquivo))
        cartoes.append((id, nome, resumo, descricao, itens))
    itens = []
    for i, (quem, lado, timbre, texto) in enumerate(testemunhas(), 1):
        arquivo = f"testemunha-{i}"
        lista.append({"Arquivo": arquivo, "Texto": texto, "Timbre": timbre, "Tom": {}, "Semente": 7, "Disfarcada": True, "AlturaFixa": ALTURA_DO_TIMBRE[timbre]})
        genero = "voz feminina" if timbre == "Leonor" else "voz masculina"
        itens.append((f"{quem[0].upper() + quem[1:]} ({genero}, disfarçada)", texto.replace("\n", " "), arquivo))
    cartoes.append(("testemunha", "Testemunha oculta", "atrás do biombo", "disfarçada, como nas entrevistas de testemunha protegida.", itens))
    return lista, cartoes


def palavras(t):
    t = unicodedata.normalize("NFD", t.lower())
    return re.sub(r"[^a-z0-9 ]", " ", "".join(c for c in t if not unicodedata.combining(c))).split()


def pagina(cartoes):
    partes, indice = [], []
    for id, nome, resumo, descricao, itens in cartoes:
        svg = PERSONAGENS / id / "calmo.svg"
        if svg.exists():
            retrato = f'<img alt="" src="data:image/svg+xml;base64,{base64.b64encode(svg.read_bytes()).decode()}">'
        else:
            retrato = '<svg viewBox="0 0 100 110" aria-hidden="true"><path d="M50 14a20 20 0 0 1 20 20c0 13-9 23-20 23S30 47 30 34a20 20 0 0 1 20-20ZM12 110c2-30 16-46 38-46s36 16 38 46Z"/><text x="50" y="45" text-anchor="middle">?</text></svg>'
        linhas = []
        for rotulo, texto, arquivo in itens:
            mp3 = subprocess.run(["ffmpeg", "-v", "error", "-i", SAIDA / f"{arquivo}.wav", "-ar", "44100", "-b:a", "96k", "-f", "mp3", "-"], check=True, capture_output=True).stdout
            linhas.append(f'<li><p><b>{html.escape(rotulo)}</b> {html.escape(texto)}</p><audio controls preload="none" '
                          f'aria-label="{html.escape(nome)}, {html.escape(rotulo)}" src="data:audio/mpeg;base64,{base64.b64encode(mp3).decode()}"></audio></li>')
        partes.append(f'<section id="{id}"><div class="retrato">{retrato}</div><div><h2>{html.escape(nome)}</h2>'
                      f'<p class="resumo">{html.escape(resumo[0].upper() + resumo[1:])}</p><p class="voz">Voz {html.escape(descricao)}</p>'
                      f'<button type="button">Ouvir tudo</button><ul>{"".join(linhas)}</ul></div></section>')
        indice.append(f'<a href="#{id}">{html.escape(nome.split()[0])}</a>')
    return MODELO.replace("{{INDICE}}", "".join(indice)).replace("{{CARTOES}}", "\n".join(partes))


MODELO = """<!DOCTYPE html>
<html lang="pt-BR"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>Tribunal Zureta: vozes</title>
<style>
:root{color-scheme:dark;--fundo:#241019;--papel:#351a27;--texto:#f8eadb;--fraco:#cfb3ab;--ouro:#f2b84b}
*{box-sizing:border-box}
html{scroll-behavior:smooth;scroll-padding-top:4.5rem}
body{margin:0;background:var(--fundo);color:var(--texto);font:1rem/1.5 system-ui,sans-serif}
header,main{max-width:62rem;margin:auto;padding:1.5rem 1rem}
h1{margin:0 0 .5rem;font-size:2rem}h2{margin:0;font-size:1.4rem;color:var(--ouro)}
header p{margin:0;color:var(--fraco);max-width:44rem}
nav{position:sticky;top:0;z-index:1;display:flex;gap:.25rem;overflow-x:auto;padding:.5rem 1rem;background:#1a0b12}
nav a{color:var(--texto);text-decoration:none;padding:.4rem .7rem;border-radius:.5rem;white-space:nowrap}
nav a:hover{background:var(--papel)}
main{display:grid;gap:1.25rem;padding-top:0}
section{display:grid;grid-template-columns:11rem 1fr;gap:1.5rem;background:var(--papel);border-radius:1rem;padding:1.25rem}
.retrato img,.retrato svg{width:100%;height:auto;display:block}
.retrato path{fill:#120710}.retrato text{fill:var(--ouro);font:700 26px system-ui,sans-serif}
.resumo{margin:0}.voz{margin:.25rem 0 .75rem;color:var(--fraco)}
button{font:inherit;font-weight:600;cursor:pointer;border:0;border-radius:.5rem;padding:.5rem 1rem;background:var(--ouro);color:#241019}
:focus-visible{outline:3px solid var(--texto);outline-offset:2px}
ul{list-style:none;margin:1rem 0 0;padding:0;display:grid;gap:.9rem}li p{margin:0 0 .35rem}li b{color:var(--ouro);margin-right:.25rem}
li.tocando p{text-decoration:underline;text-decoration-color:var(--ouro);text-underline-offset:.25em}
audio{width:100%;height:2.4rem;display:block}
@media(max-width:40rem){section{grid-template-columns:1fr}.retrato{width:8rem}}
@media(prefers-reduced-motion:reduce){html{scroll-behavior:auto}}
</style></head><body>
<header><h1>As vozes do tribunal</h1><p>Cada juiz fala no tom normal e sob pressão. São vozes provisórias, feitas a partir de duas vozes de teste.</p></header>
<nav aria-label="Personagens">{{INDICE}}</nav><main>{{CARTOES}}</main>
<script>
let fila=[],botao=null;
const audios=[...document.querySelectorAll('audio')];
function soltar(){fila=[];if(botao)botao.textContent='Ouvir tudo';botao=null}
function proximo(){const a=fila.shift();if(a){a.currentTime=0;a.play()}else soltar()}
audios.forEach(a=>{
  a.addEventListener('play',()=>{audios.forEach(o=>{if(o!==a)o.pause()});a.closest('li').classList.add('tocando');
    if(botao&&!botao.closest('section').contains(a))soltar()});
  a.addEventListener('pause',()=>a.closest('li').classList.remove('tocando'));
  a.addEventListener('ended',()=>{if(botao)proximo()});
});
document.querySelectorAll('button').forEach(b=>b.addEventListener('click',()=>{
  const parar=botao===b;soltar();audios.forEach(a=>a.pause());if(parar)return;
  botao=b;b.textContent='Parar';fila=[...b.closest('section').querySelectorAll('audio')];proximo()}));
</script></body></html>
"""


def acerto(f, entendido):
    return difflib.SequenceMatcher(None, "".join(palavras(f["Texto"])), "".join(palavras(entendido))).ratio()


def feita(f, pasta):
    """O que o ouvido entendeu, se esta mesma fala já foi gravada na pasta."""
    arquivo = pasta / f"{f['Arquivo']}.json"
    if arquivo.exists() and (pasta / f"{f['Arquivo']}.wav").exists():
        dados = json.loads(arquivo.read_text())
        if {k: dados["pedido"].get(k) for k in f} == f:
            return dados["entendido"]
    return None


def gravar(falas, pasta):
    """Grava o que falta. Com CPU e RAM de sobra, divide entre 2 processos, cada um na sua metade da CPU:
    o servidor de voz usa 4 threads, e dois disputando os mesmos núcleos ficam mais lentos que um só."""
    pasta.mkdir(exist_ok=True)
    falas = [f for f in falas if feita(f, pasta) is None]
    if not falas:
        return
    nucleos = {}
    for cpu in sorted(os.sched_getaffinity(0)):
        irmaos = Path(f"/sys/devices/system/cpu/cpu{cpu}/topology/thread_siblings_list").read_text()
        nucleos.setdefault(irmaos, set()).add(cpu)
    nucleos = list(nucleos.values())
    livre = int(re.search(r"MemAvailable:\s+(\d+)", Path("/proc/meminfo").read_text()).group(1)) / 1e6
    partes = 2 if len(nucleos) >= 6 and livre > 8 and len(falas) > 5 else 1
    # As falas compridas primeiro, para as duas partes terminarem quase juntas.
    falas.sort(key=lambda f: -len(f["Texto"]))
    processos = []
    for n in range(partes):
        pedido = pasta / f"pedido-{n}.txt"
        pedido.write_text(json.dumps(falas[n::partes], ensure_ascii=False))
        cpus = set().union(*nucleos[n * len(nucleos) // partes:(n + 1) * len(nucleos) // partes])
        processos.append(subprocess.Popen(["dotnet", "run", "--no-build", "--project", RAIZ / "scripts/motor", "--", "falar", pedido, pasta],
                                          preexec_fn=lambda cpus=cpus: os.sched_setaffinity(0, cpus)))
    try:
        if any([p.wait() for p in processos]):
            sys.exit("A gravação falhou; o erro está acima. Rode de novo para continuar de onde parou.")
    finally:
        for p in processos:
            if p.poll() is None:
                p.terminate()


def main():
    refazer = sys.argv[sys.argv.index("--refazer") + 1:] if "--refazer" in sys.argv else []
    SAIDA.mkdir(parents=True, exist_ok=True)
    lista, cartoes = montar()
    registro = SAIDA / "gravadas.json"
    gravadas = json.loads(registro.read_text()) if registro.exists() else {}
    faltam = [f for f in lista if gravadas.get(f["Arquivo"], {}).get("fala") != f or f["Arquivo"].rsplit("-", 1)[0] in refazer]
    pasta = SAIDA / "tentativa"
    for f in faltam:
        if f["Arquivo"].rsplit("-", 1)[0] in refazer:
            (pasta / f"{f['Arquivo']}.json").unlink(missing_ok=True)
    if faltam:
        subprocess.run(["dotnet", "build", RAIZ / "scripts/motor", "-v", "quiet", "-nologo"], check=True)
    # O modelo às vezes embola uma frase: tenta outras sementes e fica com a melhor. O timbre não muda.
    novas = {}
    for tentativa in range(TENTATIVAS):
        pendentes = [f for f in faltam if f["Arquivo"] not in novas or novas[f["Arquivo"]]["acerto"] < 0.9]
        if not pendentes:
            break
        pedidos = [{**f, "Semente": f["Semente"] + 10 * tentativa} for f in pendentes]
        gravar(pedidos, pasta)
        for f, pedido in zip(pendentes, pedidos):
            nome = f["Arquivo"]
            entendido = feita(pedido, pasta)
            nota = acerto(f, entendido)
            if nome not in novas or nota > novas[nome]["acerto"]:
                novas[nome] = gravadas[nome] = {"fala": f, "entendido": entendido, "acerto": nota, "tentativa": tentativa + 1}
                shutil.copy(pasta / f"{nome}.wav", SAIDA / f"{nome}.wav")
        registro.write_text(json.dumps(gravadas, ensure_ascii=False, indent=1))
    print(f"\nPrecisaram de outra semente: {', '.join(n for n, g in gravadas.items() if g['tentativa'] > 1) or 'nenhuma'}")
    print("O ouvido do motor não entendeu bem:")
    for f in lista:
        g = gravadas[f["Arquivo"]]
        if g["acerto"] < 0.9:
            print(f"  {g['acerto']:.0%} {f['Arquivo']}\n      dito:     {f['Texto']!r}\n      entendeu: {g['entendido']!r}")
    destino = SAIDA / "vozes.html"
    destino.write_text(pagina(cartoes))
    print(f"\n{len(lista)} falas, {destino.stat().st_size / 1e6:.1f} MB: {destino}")


if __name__ == "__main__":
    main()

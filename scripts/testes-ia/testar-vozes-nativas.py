#!/usr/bin/env python3
"""Mede as vozes dos juízes e da testemunha oculta em inglês e nos dois espanhóis, com o ouvido do jogo, e monta uma página de antes e depois.

    python3 scripts/testes-ia/testar-vozes-nativas.py medir depois                       # grava o que falta ou mudou, com o atores.json do jogo
    python3 scripts/testes-ia/testar-vozes-nativas.py medir antes --atores outro.json    # o mesmo, com outras vozes
    python3 scripts/testes-ia/testar-vozes-nativas.py medir teste --so bravurdio-marchante,dramelio-faniquito --idiomas en
    python3 scripts/testes-ia/testar-vozes-nativas.py medir conferencia --historia       # textos que não serviram para escolher os tons
    python3 scripts/testes-ia/testar-vozes-nativas.py altura depois                      # altura natural de cada voz, para pôr no atores.json
    python3 scripts/testes-ia/testar-vozes-nativas.py pagina antes depois

Cada juiz diz as cinco falas da sua ficha como no jogo: os bordões como texto pronto e as outras ao vivo; a do meio, sob pressão.
Usa só a CPU. Precisa de ffmpeg. Tudo fica em ~/.local/share/tribunal-zureta/amostras/nativas/ (mude com --pasta).
"""
import argparse, base64, html, importlib.util, json, re, statistics, subprocess, sys
from pathlib import Path

_spec = importlib.util.spec_from_file_location("vozes", Path(__file__).with_name("testar-vozes-juizes.py"))
vozes = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(vozes)
RAIZ, PERSONAGENS = vozes.RAIZ, vozes.PERSONAGENS
ATORES = RAIZ / "jogo/Assets/TribunalZureta/Resources/Dados/atores.json"

# Arquivo da ficha: idioma no motor e nome na página.
IDIOMAS = {"en": ("Ingles", "Inglês"), "es-419": ("Espanhol", "Espanhol (América Latina)"), "es-ES": ("Espanhol", "Espanhol (Espanha)")}
LADOS = {"en": ("Against", "For", "Neutral"), "es-419": ("En contra", "A favor", "Neutral"), "es-ES": ("En contra", "A favor", "Neutral")}
OCULTA = "testemunha-oculta"


def falas_do_juiz(id, codigo):
    """Rótulo, texto, se é sob pressão e se sai ao vivo, como o jogo faz com a fala da IA."""
    campos = re.findall(r'^\s*- ([^:\n]+): "(.+)"$', (RAIZ / f"docs/personagens/{id}/{codigo}.md").read_text(), re.M)
    bordoes = [c for c in campos if re.search("catchphrase|^Frase de", c[0])]
    calma, pressao, sentenca = [c for c in campos if c not in bordoes][:3]
    abertura, fim = bordoes
    return [("Abertura", abertura[1], False, False), ("Calma", calma[1], False, True), ("Sob pressão", pressao[1], True, True),
            ("Condenação", sentenca[1], False, True), ("Fecho", fim[1], False, False)]


def falas_da_historia(id, codigo):
    """Texto que não serviu para escolher os tons: dois trechos da história do juiz, um no tom normal e outro sob pressão."""
    historia = json.loads((PERSONAGENS / id / "historia.json").read_text())
    trechos = historia.get(codigo) or historia["es"]
    return [("História", trechos["texto"][2], False, True), ("História sob pressão", trechos["texto"][3], True, True)]


def falas_da_oculta(codigo):
    caso = (RAIZ / f"docs/casos/02-pombo-aluguel/{codigo}.md").read_text()
    for n, lado in enumerate(LADOS[codigo], 1):
        bloco = re.search(rf"^#### {lado} {n}\n((?:>.*\n?)+)", caso, re.M).group(1)
        yield f"Testemunha {n}", "\n".join([l[1:].strip() for l in bloco.splitlines() if l[1:].strip()][:3])


def montar(atores, codigos, so, historia=False):
    """Uma lista de (id, idioma, rótulo, pedido), com as mesmas contas de Ator.Em e Ator.CriarVoz."""
    lista = []
    for id, ator in atores.items():
        if id == "narrador" or so and id not in so or historia and id == OCULTA:
            continue
        for codigo in codigos:
            idioma = IDIOMAS[codigo][0]
            voz = {**ator, **ator.get("nativos", {}).get(idioma, {})}
            comum = {"Timbre": voz["voz"], "Semente": 7, "Idioma": idioma}
            if id == OCULTA:
                falas = [(r, t, {"Disfarcada": True, "AoVivo": False, "Tom": voz.get("tom"), "AlturaFixa": voz["altura"]}) for r, t in falas_da_oculta(codigo)]
            else:
                falas = [(r, t, {"Disfarcada": False, "AoVivo": vivo, "Tom": {**voz["tom"], **(voz["pressao"] if pressao else {})},
                                 "AlturaFixa": voz["alturaSobPressao" if pressao else "altura"]}) for r, t, pressao, vivo in (falas_da_historia if historia else falas_do_juiz)(id, codigo)]
            for n, (rotulo, texto, modo) in enumerate(falas, 1):
                lista.append((id, codigo, rotulo, {"Arquivo": f"{id}-{codigo}-{n}", "Texto": texto, **comum, **modo}))
    return lista


UNIDADES = {
    "en": "zero one two three four five six seven eight nine ten eleven twelve".split(),
    "es": "cero uno dos tres cuatro cinco seis siete ocho nueve diez once doce".split()}
# O ouvido escreve alguns números em algarismos; isso não é erro da voz.
NUMEROS = {"en": {"40": "forty", "90": "ninety", "1994": "nineteen ninety four", "%": " percent ", "dr": "doctor"},
           "es": {"40": "cuarenta", "90": "noventa", "1994": "mil novecientos noventa y cuatro", "%": " por ciento "}}


def palavras(texto, codigo):
    lingua = codigo[:2]
    texto = re.sub(r"['’]", "", texto).replace("%", NUMEROS[lingua]["%"])
    saida = []
    for p in vozes.palavras(texto):
        if p.isdigit() and int(p) < len(UNIDADES[lingua]):
            p = UNIDADES[lingua][int(p)]
        saida += NUMEROS[lingua].get(p, p).split()
    return saida


def erros(dito, entendido):
    """Palavras trocadas, a menos ou a mais (distância de edição)."""
    linha = list(range(len(entendido) + 1))
    for i, a in enumerate(dito, 1):
        nova = [i]
        for j, b in enumerate(entendido, 1):
            nova.append(min(linha[j] + 1, nova[-1] + 1, linha[j - 1] + (a != b)))
        linha = nova
    return linha[-1]


def lido(pasta, fala):
    return json.loads((pasta / f"{fala['Arquivo']}.json").read_text())


def resumir(pasta, lista):
    linhas = []
    for id, codigo, rotulo, fala in lista:
        dados = lido(pasta, fala)
        dito = palavras(fala["Texto"], codigo)
        linhas.append({"id": id, "codigo": codigo, "rotulo": rotulo, "arquivo": fala["Arquivo"], "texto": fala["Texto"], "entendido": dados["entendido"],
                       "vivo": fala["AoVivo"], "palavras": len(dito), "erros": min(len(dito), erros(dito, palavras(dados["entendido"], codigo))),
                       "altura": dados["altura"], "volume": dados["volume"], "segundos": dados["segundos"]})
    return linhas


def taxa(linhas):
    return 100 * sum(l["erros"] for l in linhas) / max(1, sum(l["palavras"] for l in linhas))


def imprimir(linhas, ver):
    for codigo in dict.fromkeys(l["codigo"] for l in linhas):
        dele = [l for l in linhas if l["codigo"] == codigo]
        juizes = [l for l in dele if l["id"] != OCULTA]
        if juizes:
            partes = ", ".join(f"{nome} {taxa(p):.1f}%" for nome, vivo in (("bordões", False), ("ao vivo", True)) if (p := [l for l in juizes if l["vivo"] == vivo]))
            print(f"\n{codigo}: {taxa(juizes):.1f}% ({partes}), "
                  f"{sum(l['erros'] == 0 for l in juizes)} de {len(juizes)} falas perfeitas, {sum(l['erros'] > .3 * l['palavras'] for l in juizes)} com mais de 30%")
        for id in dict.fromkeys(l["id"] for l in dele):
            suas = [l for l in dele if l["id"] == id]
            print(f"  {id:24} {taxa(suas):5.1f}%  altura {' '.join(f'{l['altura']:.0f}' for l in suas)} Hz  volume {' '.join(f'{l['volume']:.3f}' for l in suas)}")
            for l in suas if ver else []:
                if l["erros"]:
                    print(f"      {l['erros']}/{l['palavras']} {l['rotulo']}: {l['texto']!r}\n           ouviu {l['entendido']!r}")


def medir(args, atores, base):
    lista = montar(atores, args.idiomas, args.so, args.historia)
    pasta = base / args.nomes[0]
    pasta.mkdir(parents=True, exist_ok=True)
    subprocess.run(["dotnet", "build", RAIZ / "scripts/motor", "-v", "quiet", "-nologo"], check=True)
    vozes.gravar([f for *_, f in lista], pasta)
    linhas = resumir(pasta, lista)
    imprimir(linhas, args.ver)
    (pasta / "resumo.json").write_text(json.dumps(linhas, ensure_ascii=False, indent=1))


def altura(args, atores, base):
    """Quanto dá a voz sem correção: mediana das frases, no tom normal e sob pressão."""
    pasta = base / (args.nomes[0] + "-altura")
    pasta.mkdir(parents=True, exist_ok=True)
    lista = montar(atores, args.idiomas, args.so)
    pedidos = [{**f, "AlturaFixa": 0, "Disfarcada": False} for *_, f in lista]
    subprocess.run(["dotnet", "build", RAIZ / "scripts/motor", "-v", "quiet", "-nologo"], check=True)
    vozes.gravar(pedidos, pasta)
    achadas = {}
    for id, codigo, rotulo, fala in lista:
        chave = (id, IDIOMAS[codigo][0], "alturaSobPressao" if rotulo == "Sob pressão" else "altura")
        achadas.setdefault(chave, []).extend(a for a in json.loads((pasta / f"{fala['Arquivo']}.altura.json").read_text()) if a > 0)
    for chave, valores in achadas.items():
        print(*chave, round(statistics.median(valores)) if valores else "sem voz", sorted(round(v) for v in valores))


ESTILO = vozes.MODELO.split("<style>")[1].split("</style>")[0] + """
.idiomas{display:flex;gap:.5rem;margin:1rem 0 0}.idiomas button[aria-pressed=false]{background:var(--papel);color:var(--texto)}
table{border-collapse:collapse;margin:1rem 0;width:100%}th,td{text-align:left;padding:.35rem .6rem;border-bottom:1px solid #54303f}td+td,th+th{text-align:right}
.par{display:grid;grid-template-columns:1fr 1fr;gap:.75rem}.par span{color:var(--fraco);font-size:.9rem}
[hidden]{display:none!important}@media(max-width:40rem){.par{grid-template-columns:1fr}}
"""

PROGRAMA = """
const audios=[...document.querySelectorAll('audio')],grupos=[...document.querySelectorAll('[data-idioma]')],escolhas=[...document.querySelectorAll('[data-escolhe]')];
let fila=[];
audios.forEach(a=>{a.addEventListener('play',()=>audios.forEach(o=>{if(o!==a)o.pause()}));a.addEventListener('ended',()=>{const p=fila.shift();if(p)p.play()})});
function parar(){fila=[];audios.forEach(a=>a.pause())}
function mostrar(i){parar();grupos.forEach(g=>g.hidden=g.dataset.idioma!==i);escolhas.forEach(b=>b.setAttribute('aria-pressed',b.dataset.escolhe===i))}
escolhas.forEach(b=>b.addEventListener('click',()=>mostrar(b.dataset.escolhe)));
document.querySelectorAll('[data-ouvir]').forEach(b=>b.addEventListener('click',()=>{parar();
  fila=[...b.closest('[data-idioma]').querySelectorAll(`audio[data-lado=${b.dataset.ouvir}]`)];fila.forEach(a=>a.currentTime=0);const p=fila.shift();if(p)p.play()}));
mostrar('en');
"""


def pagina(args, base):
    antes, depois = ({(l["arquivo"]): l for l in json.loads((base / n / "resumo.json").read_text())} for n in args.nomes)
    pasta_antes, pasta_depois = (base / n for n in args.nomes)

    def som(pasta, linha, lado, nome):
        mp3 = subprocess.run(["ffmpeg", "-v", "error", "-i", pasta / f"{linha['arquivo']}.wav", "-ac", "1", "-b:a", "64k", "-f", "mp3", "-"], check=True, capture_output=True).stdout
        return (f'<div><span>{nome}: {linha["erros"]} de {linha["palavras"]} palavras erradas</span><audio controls preload="none" data-lado="{lado}" '
                f'aria-label="{nome}, {html.escape(linha["rotulo"])}" src="data:audio/mpeg;base64,{base64.b64encode(mp3).decode()}"></audio></div>')

    linhas = "".join(f"<tr><td>{IDIOMAS[c][1]}</td>" + "".join(f"<td>{taxa([l for l in lado.values() if l['codigo'] == c and l['id'] != OCULTA]):.1f}%</td>".replace(".", ",") for lado in (antes, depois)) + "</tr>"
                     for c in IDIOMAS)
    partes, indice = [], []
    for id in dict.fromkeys(l["id"] for l in depois.values()):
        nome = "Testemunha oculta" if id == OCULTA else re.match(r"# (.+?):", (RAIZ / f"docs/personagens/{id}/ficha.md").read_text()).group(1)
        svg = PERSONAGENS / id / "calmo.svg"
        retrato = f'<img alt="" src="data:image/svg+xml;base64,{base64.b64encode(svg.read_bytes()).decode()}">' if svg.exists() else ""
        grupos = []
        for codigo in IDIOMAS:
            suas = [l for l in depois.values() if l["id"] == id and l["codigo"] == codigo]
            itens = "".join(f'<li><p><b>{html.escape(l["rotulo"])}</b> {html.escape(l["texto"])}</p><div class="par">{som(pasta_antes, antes[l["arquivo"]], "antes", "Antes")}'
                            f'{som(pasta_depois, l, "depois", "Depois")}</div></li>' for l in suas)
            grupos.append(f'<div data-idioma="{codigo}"><button type="button" data-ouvir="antes">Ouvir antes</button> <button type="button" data-ouvir="depois">Ouvir depois</button><ul>{itens}</ul></div>')
        partes.append(f'<section id="{id}"><div class="retrato">{retrato}</div><div><h2>{html.escape(nome)}</h2>{"".join(grupos)}</div></section>')
        indice.append(f'<a href="#{id}">{html.escape(nome.split()[0])}</a>')
    escolhas = "".join(f'<button type="button" data-escolhe="{c}">{n}</button>' for c, (_, n) in IDIOMAS.items())
    destino = base / "index.html"
    destino.write_text(f"""<!DOCTYPE html>
<html lang="pt-BR"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>Tribunal Zureta: vozes nativas</title><style>{ESTILO}</style></head><body>
<header><h1>Vozes dos juízes em inglês e espanhol</h1>
<p>Antes: as vozes portuguesas. Depois: vozes nativas. Repare se cada juiz continua sendo ele mesmo, se o sotaque convence e se a testemunha oculta não lembra nenhum juiz.</p>
<table><tr><th>Palavras que o ouvido do jogo errou</th><th>Antes</th><th>Depois</th></tr>{linhas}</table>
<div class="idiomas" role="group" aria-label="Idioma">{escolhas}</div></header>
<nav aria-label="Personagens">{"".join(indice)}</nav><main>{"".join(partes)}</main><script>{PROGRAMA}</script></body></html>""")
    print(f"{destino.stat().st_size / 1e6:.1f} MB: {destino}")


def main():
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument("acao", choices=("medir", "altura", "pagina"))
    p.add_argument("nomes", nargs="+")
    p.add_argument("--atores", type=Path, default=ATORES)
    p.add_argument("--idiomas", type=lambda t: t.split(","), default=list(IDIOMAS))
    p.add_argument("--so", type=lambda t: t.split(","))
    p.add_argument("--pasta", type=Path, default=vozes.BASE / "amostras/nativas")
    p.add_argument("--historia", action="store_true", help="em medir, usa trechos da história de cada juiz, que não serviram para escolher os tons")
    p.add_argument("--ver", action="store_true", help="mostra o que o ouvido trocou")
    args = p.parse_args()
    if len(args.nomes) != (2 if args.acao == "pagina" else 1):
        sys.exit("pagina pede dois nomes; medir e altura, um.")
    if args.acao == "pagina":
        pagina(args, args.pasta)
        return
    atores = json.loads(args.atores.read_text())
    (medir if args.acao == "medir" else altura)(args, atores, args.pasta)


if __name__ == "__main__":
    main()

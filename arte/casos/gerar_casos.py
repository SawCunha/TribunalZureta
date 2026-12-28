#!/usr/bin/env python3
"""Desenha o mural de casos e o tribunal de cada caso, e copia para a Unity.
python3 gerar_casos.py          gera os SVG, posicoes.json e as cópias do jogo
Cada caso tem a sua pasta, com desenho.py (o tribunal e a abertura), desfecho.py (as cenas de vitória e derrota) e svg/.
O que é de todos fica em comum/.
python3 gerar_casos.py previa   também monta as telas: <id>/previa.png e comum/previa/ (precisa do Google Chrome);
                                com números de casos (previa 03 07), só as deles
python3 gerar_casos.py desfechos 03   monta os cinco desfechos do caso em <id>/previa-desfechos.png"""
import importlib.util, json, re, subprocess, sys, tempfile, uuid
from pathlib import Path

sys.dont_write_bytecode = True
sys.path[:0] = [str(Path(__file__).resolve().parents[1] / "comum"), str(Path(__file__).resolve().parent / "comum")]
from traco import *
from pecas import Tons, fundo
from moveis import TRIBUNAL, SELECAO, capa, cortina
from livro import LIVRO
from suprema import suprema
from plateia import ESTADOS, plateia, seta
from efeitos import EFEITOS
import traco

AQUI = Path(__file__).parent.resolve()
RAIZ = AQUI.parents[1]
JOGO = RAIZ / "jogo/Assets/TribunalZureta"
MENU = JOGO / "Jogo/Menu/Arte"
IDS = sorted(p.name for p in (RAIZ / "docs/casos").glob("[0-9][0-9]-*"))


def carregar(id_, arquivo="desenho"):
    spec = importlib.util.spec_from_file_location(f"{arquivo}_{id_[:2]}", AQUI / id_ / f"{arquivo}.py")
    modulo = importlib.util.module_from_spec(spec); spec.loader.exec_module(modulo)
    return modulo


def proprias(caso):
    """Os móveis que o caso redesenhou. Os outros são os de comum/moveis.py, iguais para todos."""
    return {nome: (getattr(caso, nome.replace("-", "_")), w, h) for nome, (_, w, h) in TRIBUNAL.items() if hasattr(caso, nome.replace("-", "_"))}


CASOS = {id_: carregar(id_) for id_ in IDS}
FINAIS = {id_: carregar(id_, "desfecho") for id_ in IDS}
DESFECHOS = ("vitoria", "minima", "maxima", "vitoria_recurso", "derrota_recurso")   # o jogo troca _ por -
META_SVG = (MENU / "balcao.svg.meta").read_text()
ESPACO = uuid.UUID("5f0c2b1e-7f0a-4b52-9f5e-3d1a5a8c2e77")  # guid sempre igual para o mesmo caminho

# Centro, tamanho e giro de cada peça na tela de 1920x1080. No tribunal, a ordem é a de desenho, de trás para a frente.
POS_TRIBUNAL = {"cenario": (960, 540, 1920, 1080, 0), "vida": (960, 380, 1920, 760, 0), "tapete": (960, 915, 1200, 330, 0), "cadeira": (960, 344, 396, 486, 0), "juiz": (960, 325, 400, 440, 0), "bancada": (960, 672, 900, 440, 0), "martelo": (1255, 452, 134, 179, 96),
                "testemunha": (410, 500, 380, 380, 0), "palanque": (410, 806, 440, 320, 0), "mesa-provas": (1510, 824, 460, 290, 0), "objeto": (1510, 549, 340, 340, 0),
                "cortina-esq": (5, 540, 350, 1080, 0), "cortina-dir": (1915, 540, 350, 1080, 0), "bambolina": (960, 65, 1920, 130, 0),
                "narrador": (118, 744, 420, 462, 0), "plateia": (1805, 765, 230, 420, 0), "balcao": (960, 1000, 1920, 170, 0)}
# Criados pelo código, só quando aparecem (EfeitosDaSala.cs).
POS_EFEITOS = {"sombra-testemunha": (410, 694, 330, 40, 0), "sombra-objeto": (1510, 720, 290, 28, 0), "sombra-narrador": (150, 943, 330, 26, 0), "luz": (960, 540, 1920, 1080, 0), "balao": (1204, 172, 152, 112, 0)}
GIROS = (-3, 2, -2, 4, -4, 3, -1, 2, -3, 1)


def pos_selecao():
    """O caminho vai e volta, como num jogo de tabuleiro: cada fileira começa embaixo de onde a anterior terminou."""
    pinos, pos = [], {"mural": (960, 540, 1920, 1080, 0), "dossie": (1612, 540, 560, 1000, 0), "dossie-capa": (1608, 340, 384, 296, 0), "clipe": (1430, 180, 58, 128, 0)}
    for k in range(len(IDS)):
        linha_, col = divmod(k, 5)
        x, y, g = 198 + (4 - col if linha_ % 2 else col) * 235, 176 + linha_ * 241, GIROS[k % len(GIROS)]
        pos[f"foto-{k + 1:02}"] = (x, y, 200, 217, g)
        pinos.append((x, y - 98))
        pos[f"alfinete-{k + 1:02}"] = (x + 4, y - 94, 42, 44, 0)
    for k, ((x0, y0), (x1, y1)) in enumerate(zip(pinos, pinos[1:]), 1):   # o fio k liga o caso k ao seguinte
        pos[f"fio-{k:02}"] = ((x0 + x1) / 2, (y0 + y1) / 2, round(math.dist((x0, y0), (x1, y1)), 1), 14, round(math.degrees(math.atan2(y1 - y0, x1 - x0)), 2))
    return pos


def gravar(caminho, conteudo):
    caminho.parent.mkdir(parents=True, exist_ok=True)
    if not caminho.exists() or caminho.read_text() != conteudo:
        caminho.write_text(conteudo)

def exportar(origem, destino):
    """Copia para a Unity junto com o .meta. O .meta que já existir fica como está."""
    novas, p = [], destino.parent
    while p != JOGO and not Path(f"{p}.meta").exists():
        novas.append(p); p = p.parent
    guid = lambda q: uuid.uuid5(ESPACO, str(q.relative_to(RAIZ))).hex
    destino.parent.mkdir(parents=True, exist_ok=True)
    for q in novas:
        Path(f"{q}.meta").write_text(f"fileFormatVersion: 2\nguid: {guid(q)}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {{}}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n")
    meta = Path(f"{destino}.meta")
    if not meta.exists():
        meta.write_text(re.sub(r"guid: \w{32}\nScripted", f"guid: {guid(destino)}\nScripted", META_SVG))
    gravar(destino, origem.read_text())

def origem(caminho):
    pasta, _, nome = caminho.partition("/")
    return AQUI / pasta / "svg" / nome if pasta in CASOS else AQUI / "comum/svg" / caminho

def svg(caminho, w, h, corpo, unity):
    gravar(origem(caminho), f'<svg xmlns="http://www.w3.org/2000/svg" width="{w}" height="{h}" viewBox="0 0 {w} {h}">\n{corpo}\n</svg>\n')
    exportar(origem(caminho), unity)


def piscando(desenho, palpebra):
    """O mesmo desenho de olhos fechados, ou None se ele não tem olho que feche (óculos escuros, por exemplo)."""
    aberto = desenho()
    traco.fechado = palpebra
    try: olhos_fechados = desenho()
    finally: traco.fechado = None
    return olhos_fechados if olhos_fechados != aberto else None

# Peças que giram ou esticam a partir de um ponto que não é o centro: x e y, em partes do tamanho.
EIXOS = {"martelo": (.5, .955), "juiz": (.5, 1), "testemunha": (.5, 1), "narrador": (.5, 1), "plateia": (.5, 1), "cortina-esq": (0, .5), "cortina-dir": (1, .5), "balao": (.1, .9)}

def regra(nome, p, imagem=None):
    x, y, w, h, g = p
    ex, ey = EIXOS.get(nome, (.5, .5))
    dx, dy, a = (ex - .5) * w, (ey - .5) * h, math.radians(g)
    x, y = x + dx * math.cos(a) - dy * math.sin(a) - dx, y + dx * math.sin(a) + dy * math.cos(a) - dy   # o giro não tira a peça do lugar
    fundo = f' background-image: url("project://database/{imagem.relative_to(RAIZ / "jogo")}");' if imagem else ""
    return f"#{nome} {{ position: absolute; left: {x - w / 2:.1f}px; top: {y - h / 2:.1f}px; width: {w:g}px; height: {h:g}px; transform-origin: {ex * 100:g}% {ey * 100:g}%; rotate: {g}deg;{fundo} }}\n"

def estilos():
    aviso = "/* Gerado por arte/casos/gerar_casos.py: mude lá. */\n"
    s = aviso
    for nome, p in POS_TRIBUNAL.items():
        arte = MENU / f"{'martelo-zureta' if nome == 'martelo' else nome}.svg" if nome in ("cortina-esq", "cortina-dir", "balcao", "martelo") else JOGO / f"Jogo/Tribunal/Arte/{nome}.svg" if nome in TRIBUNAL else None
        s += regra(nome, p, arte)
    for nome, p in POS_EFEITOS.items(): s += regra(nome, p, JOGO / f"Resources/Comum/Efeitos/{nome.partition('-')[0]}.svg")
    gravar(JOGO / "Jogo/Tribunal/Posicoes.uss", s)
    s = aviso
    for nome, p in pos_selecao().items():
        s += regra(nome, p, JOGO / f"Jogo/Selecao/Arte/{nome}.svg" if nome in SELECAO else None)
    gravar(JOGO / "Jogo/Selecao/Posicoes.uss", s)


def eixo(movimento, corpo):
    """De onde a camada gira e estica: os pés do primeiro desenho posicionado nela."""
    m = re.search(r"translate\((-?[\d.]+) (-?[\d.]+)\)", corpo)
    x, y = (float(m[1]), float(m[2])) if m else (600, 780)
    return round(min(max(x, 0), 1200)), round(min(max(y, 0), 780)) if movimento in ("pulsa", "pendula") else 780

def camadas(cena, arquivo, unity):
    """Grava os desenhos de um desfecho e devolve a lista que o jogo lê, de trás para a frente."""
    lista = []
    for camada in cena:
        if len(camada) == 5:
            lista.append(dict(zip(("peca", "x", "y", "lado", "movimento"), camada)))
            continue
        nome = f"{arquivo}-{len(lista) + 1}.svg"
        svg(nome, 1200, 800, camada[1], unity / nome.rpartition("/")[2])
        x, y = eixo(*camada)
        lista.append({"x": x, "y": y, "movimento": camada[0]})
    return lista

def enquadrar(quadros): return [{"peca": q} if isinstance(q, str) else dict(zip(("x", "y", "zoom"), q)) for q in quadros]

def cena(id_, caso):
    return {**dict(zip(("testemunha", "objeto", "vida"), caso.MOVIMENTOS)), "abertura": enquadrar(caso.ABERTURA), "recurso": enquadrar(caso.ABERTURA_DO_RECURSO),
            "desfechos": {nome.replace("_", "-"): camadas(getattr(FINAIS[id_], nome)(), f"{id_}/desfecho-{nome.replace('_', '-')}", JOGO / "Resources/Casos" / id_) for nome in DESFECHOS}}


def gerar():
    for pasta, pecas, unity in (("tribunal", TRIBUNAL, "Jogo/Tribunal/Arte"), ("selecao", SELECAO, "Jogo/Selecao/Arte")):
        for nome, (desenho, w, h) in pecas.items():
            svg(f"{pasta}/{nome}.svg", w, h, desenho(), JOGO / unity / f"{nome}.svg")
    for id_, caso in CASOS.items():
        objeto, tons = caso.objeto(), Tons(*caso.CORES)
        for nome, desenho, palpebra in (("testemunha", caso.testemunha, "PALPEBRA_DA_TESTEMUNHA"), ("objeto", caso.objeto, "PALPEBRA_DO_OBJETO")):
            if corpo := piscando(desenho, getattr(caso, palpebra, CREME)): svg(f"{id_}/{nome}-piscando.svg", 400, 400, corpo, JOGO / "Resources/Casos" / id_ / f"{nome}-piscando.svg")
        # Testemunha que faltou: a carta fica no lugar dela no tribunal, com o recado de textos.json ("carta.<id>").
        if hasattr(caso, "carta"): svg(f"{id_}/carta.svg", 400, 400, caso.carta(), JOGO / "Resources/Casos" / id_ / "carta.svg")
        for nome, (desenho, w, h) in proprias(caso).items(): svg(f"{id_}/{nome}.svg", w, h, desenho(), JOGO / "Resources/Casos" / id_ / f"{nome}.svg")
        svg(f"{id_}/vida.svg", 96, 96, caso.vida(tons), JOGO / "Resources/Casos" / id_ / "vida.svg")
        for nome, w, h, corpo in (("cenario", 1920, 1080, caso.cenario(tons)), ("testemunha", 400, 400, caso.testemunha()), ("objeto", 400, 400, objeto), ("capa", 360, 280, capa(objeto, tons))):
            svg(f"{id_}/{nome}.svg", w, h, corpo, JOGO / "Resources/Casos" / id_ / f"{nome}.svg")
    for nome, (w, h, desenho) in LIVRO.items(): svg(f"livro/{nome}.svg", w, h, desenho(), JOGO / (f"Resources/Regulamento/{nome}.svg" if w == h and nome != "lacre" else f"Jogo/Regulamento/Arte/{nome}.svg"))
    for estado, humores in ESTADOS.items():
        for sufixo, espanto in (("", False), ("-ooh", True)): svg(f"plateia/{estado}{sufixo}.svg", 230, 420, plateia(humores, espanto), JOGO / f"Resources/Comum/Plateia/{estado}{sufixo}.svg")
    for nome, (w, h, desenho) in EFEITOS.items(): svg(f"efeitos/{nome}.svg", w, h, desenho(), JOGO / f"Resources/Comum/Efeitos/{nome}.svg")
    svg("tribunal/seta-queda.svg", 48, 48, seta(), JOGO / "Jogo/Tribunal/Arte/seta-queda.svg")
    svg("cortina.svg", 980, 1080, cortina(), JOGO / "Resources/Comum/cortina.svg")
    gravar(JOGO / "Resources/Dados/cenas.json", json.dumps({id_: cena(id_, caso) for id_, caso in CASOS.items()}, indent=1) + "\n")
    gravar(JOGO / "Resources/Dados/pena-suprema.json", json.dumps(camadas(suprema(), "desfecho/suprema", JOGO / "Resources/Comum/Desfecho"), indent=1) + "\n")
    estilos()
    gravar(AQUI / "posicoes.json", json.dumps({"tribunal": POS_TRIBUNAL, "selecao": pos_selecao()}, indent=1))


def peca(arquivo, p):
    texto = Path(arquivo).read_text()
    w, h = map(float, re.search(r'viewBox="0 0 ([\d.]+) ([\d.]+)"', texto).groups())
    x, y, lw, lh, g = p
    corpo = re.sub(r"^<svg[^>]*>|</svg>\s*$", "", texto)
    return f'<g transform="translate({x} {y}) rotate({g})"><svg x="{-lw / 2}" y="{-lh / 2}" width="{lw}" height="{lh}" viewBox="0 0 {w:g} {h:g}" preserveAspectRatio="none">{corpo}</svg></g>'

def tela_tribunal(id_, narrador="calmo", plateia_="dividida"):
    s = ""
    for nome, p in POS_TRIBUNAL.items():
        if nome in ("juiz", "vida"): continue
        if nome in ("cortina-esq", "cortina-dir", "balcao", "martelo"): arq = MENU / f"{'martelo-zureta' if nome == 'martelo' else nome}.svg"
        elif nome == "narrador": arq = AQUI.parent / "personagens/narrador/svg" / f"{narrador}.svg"
        elif nome == "plateia": arq = origem(f"plateia/{plateia_}.svg")
        else: arq = origem(f"{id_ if nome in ('cenario', 'testemunha', 'objeto', *proprias(CASOS[id_])) else 'tribunal'}/{nome}.svg")
        if nome == "testemunha" and hasattr(CASOS[id_], "carta"): arq = origem(f"{id_}/carta.svg")
        s += peca(arq, p)
    return s

def tela_desfechos(id_):
    s = fundo(TINTA)
    for k, nome in enumerate(DESFECHOS):
        cena_ = peca(origem(f"{id_}/cenario.svg"), (960, 540, 1920, 1080, 0))
        dentro = "".join(c[1] if len(c) == 2 else peca(origem(f"{id_}/{c[0]}.svg"), (*c[1:4], c[3], 0)) for c in getattr(FINAIS[id_], nome)())
        s += f'<svg x="{k % 3 * 640 + 4}" y="{k // 3 * 540 + 90}" width="632" height="356" viewBox="0 0 1920 1080">{cena_}<g transform="translate(360 90)">{dentro}</g></svg>'
    return s

def tela_selecao(abertos, escolhido, condenados=()):
    """Textos só na prévia: no jogo eles vêm de textos.json."""
    pos, sel = pos_selecao(), AQUI / "comum/svg/selecao"
    titulos = dict(re.findall(r"^\| (\d+) \| ([^|]+?) \|", (RAIZ / "docs/casos/indice.md").read_text(), re.M))
    txt = lambda x, y, t, tam, cor=TINTA, fonte="Titulo": f'<text x="{x}" y="{y}" font-family="{fonte}" font-size="{tam}" fill="{cor}" text-anchor="middle">{t}</text>'
    n, s = len(IDS), peca(sel / "mural.svg", pos["mural"])
    fios = [(k, peca(sel / "fio.svg", pos[f"fio-{k:02}"])) for k in range(1, n) if k < abertos]
    s += "".join(f for k, f in fios if k % 5 == 0)                      # a descida passa por trás das fotos
    for k in range(1, n + 1):
        x, y, w, h, g = p = pos[f"foto-{k:02}"]
        e = w / 218
        if k == escolhido: s += peca(sel / "foco.svg", (x, y, 250 * e, 268 * e, g))
        s += peca(sel / ("foto.svg" if k <= abertos else "foto-lacrada.svg"), p)
        if k <= abertos: s += por(peca(origem(f"{IDS[k - 1]}/capa.svg"), (0, -29 * e, 180 * e, 140 * e, 0)), x, y, 1, g)
        s += por(txt(0, 88, k, 38), x, y, 1, g)
        if k < min(abertos, n + 1) and condenados is not None: s += peca(sel / f"carimbo-{'condenado' if k in condenados else 'absolvido'}.svg", (x + 66, y + 74, 78, 78, 0))
    s += "".join(f for k, f in fios if k % 5) + "".join(peca(sel / "alfinete.svg", pos[f"alfinete-{k:02}"]) for k in range(1, n + 1))
    s += peca(sel / "dossie.svg", pos["dossie"]) + peca(origem(f"{IDS[escolhido - 1]}/capa.svg"), pos["dossie-capa"]) + peca(sel / "clipe.svg", pos["clipe"])
    palavras, linhas = titulos[str(escolhido)].split(), [""]
    for p in palavras:
        if len(linhas[-1] + p) > 17: linhas.append("")
        linhas[-1] = (linhas[-1] + " " + p).strip()
    s += txt(1446, 114, f"Caso {escolhido}", 34) + "".join(txt(1608, 562 + (0 if len(linhas) > 1 else 24) + k * 50, t, 42) for k, t in enumerate(linhas))
    return s + caixa(1448, 896, 320, 84, 26, MENTA) + txt(1608, 953, "Jogar", 42)

def fotografar(corpo, png):
    fontes = "".join(f"@font-face{{font-family:{n};src:url('file://{JOGO}/Jogo/Menu/Fontes/{a}')}}" for n, a in (("Titulo", "TitanOne-Regular.ttf"), ("Texto", "ZillaSlab-SemiBold.ttf")))
    with tempfile.TemporaryDirectory() as tmp:
        html = Path(tmp) / "tela.html"
        html.write_text(f'<meta charset="utf-8"><style>{fontes}body{{margin:0;overflow:hidden}}</style><svg xmlns="http://www.w3.org/2000/svg" width="1920" height="1080" viewBox="0 0 1920 1080">{corpo}</svg>')
        subprocess.run(["google-chrome", "--headless=new", "--disable-gpu", "--hide-scrollbars", "--allow-file-access-from-files", f"--user-data-dir={tmp}/perfil", "--window-size=1920,1080", f"--screenshot={png}", f"file://{html}"], check=True, capture_output=True)

if __name__ == "__main__":
    gerar()
    if "desfechos" in sys.argv:
        for id_ in [id_ for id_ in IDS if id_[:2] in sys.argv] or IDS: fotografar(tela_desfechos(id_), AQUI / id_ / "previa-desfechos.png")
    if "previa" in sys.argv:
        so = [id_ for id_ in IDS if id_[:2] in sys.argv]   # `previa 03 07` monta só essas
        for id_ in so or IDS: fotografar(tela_tribunal(id_), AQUI / id_ / "previa.png")
        if so: sys.exit()
        (AQUI / "comum/previa").mkdir(exist_ok=True)
        fotografar(tela_selecao(20, 2, None), AQUI / "comum/previa/selecao-todos.png")
        fotografar(tela_selecao(8, 8, (2, 5, 6)), AQUI / "comum/previa/selecao-andamento.png")

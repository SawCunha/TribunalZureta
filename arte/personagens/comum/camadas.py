"""Separa de um desenho só o que muda quando ele fala, pisca ou pensa, para o jogo pôr por cima sem repetir o corpo inteiro.
O que fica na frente da boca ou dos olhos (mão, óculos, bigode) vai junto na camada."""
import math, re
from difflib import SequenceMatcher

CELULA = 6   # px: o encontro entre duas formas é conferido numa grade
_celulas = {}


def pecas_de(corpo):
    """As formas, na ordem do desenho, cada uma com os giros e escalas dos grupos em que está."""
    grupos, lista = [], []
    for marca in re.finditer(r"<(/?)(\w+)([^>]*?)(/?)>", corpo):
        fim, nome, atributos, sozinha = marca.groups()
        if nome == "g":
            if fim: grupos.pop()
            else: grupos.append(re.fullmatch(r' transform="([^"]*)"', atributos)[1])
        else:
            assert sozinha, marca[0]
            lista.append((tuple(grupos), marca[0]))
    return lista


def escrever(lista):
    s, abertos = "", ()
    for grupos, forma in lista:
        if grupos != abertos:
            s += "</g>" * len(abertos) + "".join(f'<g transform="{g}">' for g in grupos)
            abertos = grupos
        s += forma
    return s + "</g>" * len(abertos)


def _matriz(grupos):
    m = (1, 0, 0, 1, 0, 0)
    def vezes(p, q): return (p[0] * q[0] + p[2] * q[1], p[1] * q[0] + p[3] * q[1], p[0] * q[2] + p[2] * q[3], p[1] * q[2] + p[3] * q[3], p[0] * q[4] + p[2] * q[5] + p[4], p[1] * q[4] + p[3] * q[5] + p[5])
    for grupo in grupos:
        for nome, valores in re.findall(r"(\w+)\(([^)]*)\)", grupo):
            v = [float(x) for x in valores.split()]
            if nome == "translate": m = vezes(m, (1, 0, 0, 1, v[0], v[1]))
            elif nome == "scale": m = vezes(m, (v[0], 0, 0, v[-1], 0, 0))
            elif nome == "rotate":
                c, s = math.cos(math.radians(v[0])), math.sin(math.radians(v[0]))
                x, y = v[1:] or (0, 0)
                m = vezes(vezes(vezes(m, (1, 0, 0, 1, x, y)), (c, s, -s, c, 0, 0)), (1, 0, 0, 1, -x, -y))
            else: raise ValueError(nome)
    return m


def _arco(p, rx, ry, giro, grande, sentido, q):
    if p == q: return [q]
    f = math.radians(giro); c, s = math.cos(f), math.sin(f)
    dx, dy = (p[0] - q[0]) / 2, (p[1] - q[1]) / 2
    x, y = c * dx + s * dy, -s * dx + c * dy
    k = max(1, math.sqrt((x / rx) ** 2 + (y / ry) ** 2)); rx, ry = rx * k, ry * k
    n = max(0, rx * rx * ry * ry - rx * rx * y * y - ry * ry * x * x) / (rx * rx * y * y + ry * ry * x * x)
    n = math.sqrt(n) * (-1 if bool(grande) == bool(sentido) else 1)
    cx, cy = n * rx * y / ry, -n * ry * x / rx
    a = math.atan2((y - cy) / ry, (x - cx) / rx); b = math.atan2((-y - cy) / ry, (-x - cx) / rx)
    if sentido and b < a: b += 2 * math.pi
    if not sentido and b > a: b -= 2 * math.pi
    mx, my = c * cx - s * cy + (p[0] + q[0]) / 2, s * cx + c * cy + (p[1] + q[1]) / 2
    return [(mx + c * rx * math.cos(t) - s * ry * math.sin(t), my + s * rx * math.cos(t) + c * ry * math.sin(t)) for t in (a + (b - a) * i / 24 for i in range(1, 25))]


def _linhas(d):
    """Um path em linhas retas."""
    fichas = re.findall(r"[A-Za-z]|-?(?:\d+\.?\d*|\.\d+)(?:e-?\d+)?", d)
    linhas, i, p, inicio, comando = [], 0, (0, 0), (0, 0), ""
    def n():
        nonlocal i
        i += 1
        return float(fichas[i - 1])
    while i < len(fichas):
        if fichas[i].isalpha(): comando = fichas[i]; i += 1
        rel = p if comando.islower() else (0, 0)
        ponto = lambda: (n() + rel[0], n() + rel[1])
        k = comando.upper()
        if k == "Z":
            linhas[-1].append(inicio); p = inicio
            linhas.append([p]); continue
        if k == "M":
            p = inicio = ponto(); linhas.append([p]); comando = "l" if comando == "m" else "L"; continue
        if k == "L": novos = [ponto()]
        elif k == "H": novos = [(n() + rel[0], p[1])]
        elif k == "V": novos = [(p[0], n() + rel[1])]
        elif k == "Q":
            a, b = ponto(), ponto()
            novos = [tuple((1 - t) ** 2 * p[e] + 2 * t * (1 - t) * a[e] + t * t * b[e] for e in (0, 1)) for t in (j / 16 for j in range(1, 17))]
        elif k == "C":
            a, b, c = ponto(), ponto(), ponto()
            novos = [tuple((1 - t) ** 3 * p[e] + 3 * t * (1 - t) ** 2 * a[e] + 3 * t * t * (1 - t) * b[e] + t ** 3 * c[e] for e in (0, 1)) for t in (j / 20 for j in range(1, 21))]
        elif k == "A":
            rx, ry, g, grande, sentido = n(), n(), n(), n(), n()
            novos = _arco(p, rx, ry, g, grande, sentido, ponto())
        else: raise ValueError(comando)
        linhas[-1] += novos; p = novos[-1]
    return [l for l in linhas if len(l) > 1]


def celulas(peca):
    """Os quadradinhos da grade que a forma toca, com o contorno."""
    if peca in _celulas: return _celulas[peca]
    grupos, texto = peca
    a = dict(re.findall(r'([\w-]+)="([^"]*)"', texto)); v = lambda k: float(a.get(k, 0))
    if texto.startswith("<path"): linhas = _linhas(a["d"])
    elif texto.startswith("<rect"): linhas = [[(v("x"), v("y")), (v("x") + v("width"), v("y")), (v("x") + v("width"), v("y") + v("height")), (v("x"), v("y") + v("height")), (v("x"), v("y"))]]
    else:
        rx, ry = (v("r"), v("r")) if texto.startswith("<circle") else (v("rx"), v("ry"))
        linhas = [[(v("cx") + rx * math.cos(t * math.pi / 20), v("cy") + ry * math.sin(t * math.pi / 20)) for t in range(41)]]
    m = _matriz(grupos)
    linhas = [[((m[0] * x + m[2] * y + m[4]) / CELULA, (m[1] * x + m[3] * y + m[5]) / CELULA) for x, y in l] for l in linhas]
    toca = set()
    grossura = v("stroke-width") * math.sqrt(abs(m[0] * m[3] - m[1] * m[2])) / 2 / CELULA if a.get("stroke", "none") != "none" else 0
    raio = math.ceil(grossura)
    volta = [(i, j) for i in range(-raio, raio + 1) for j in range(-raio, raio + 1) if math.hypot(i, j) <= grossura + .8]
    for l in linhas:
        for (x0, y0), (x1, y1) in zip(l, l[1:]):
            passos = max(1, math.ceil(max(abs(x1 - x0), abs(y1 - y0)) * 2))
            for k in range(passos + 1):
                x, y = math.floor(x0 + (x1 - x0) * k / passos), math.floor(y0 + (y1 - y0) * k / passos)
                toca.update((x + i, y + j) for i, j in volta)
    if a.get("fill", "black") != "none":
        ys = [y for l in linhas for _, y in l]
        for y in range(math.floor(min(ys)), math.ceil(max(ys)) + 1):
            for l in linhas:
                cortes = sorted(x0 + (y + .5 - y0) * (x1 - x0) / (y1 - y0) for (x0, y0), (x1, y1) in zip(l, l[1:] + l[:1]) if (y0 <= y + .5) != (y1 <= y + .5))
                for x0, x1 in zip(cortes[::2], cortes[1::2]): toca.update((x, y) for x in range(math.floor(x0), math.floor(x1) + 1))
    _celulas[peca] = toca
    return toca


def _iguais(a, b):
    """Posições de b que também estão em a, na mesma ordem."""
    return {j + k for _, j, n in SequenceMatcher(None, a, b, autojunk=False).get_matching_blocks() for k in range(n)}


def _com_o_que_esta_na_frente(lista, novas):
    area, camada = set(), []
    for i, peca in enumerate(lista):
        if i in novas or area and not area.isdisjoint(celulas(peca)):
            area |= celulas(peca)
            camada.append(peca)
    return camada


def bocas(fechada, meia, aberta):
    """O desenho sem o que muda na fala, e as camadas da boca pela metade e aberta."""
    f, m, a = map(pecas_de, (fechada, meia, aberta))
    fixas = _iguais(f, a) & _iguais(m, a)
    base = [p for i, p in enumerate(a) if i in fixas]
    return base, *(_com_o_que_esta_na_frente(l, set(range(len(l))) - _iguais(base, l)) for l in (m, a))


def olhos(aberto, mudado):
    """A camada do olhar mudado, ou None se nada muda. O que saiu do desenho, como a pupila antiga, é tapado por uma forma nova
    ou pela mais próxima que estava embaixo dele."""
    antes, depois = pecas_de(aberto), pecas_de(mudado)
    novas = set(range(len(depois))) - _iguais(antes, depois)
    if not novas: return None
    ficaram = _iguais(depois, antes)
    por_cima = set().union(*(celulas(depois[j]) for j in novas))
    for i in sorted(set(range(len(antes))) - ficaram, reverse=True):
        area = celulas(antes[i])
        cobre = lambda outra: len(area & outra) >= .85 * len(area)
        if not cobre(por_cima):
            novas.add(depois.index(next(p for k, p in reversed(list(enumerate(antes[:i]))) if k in ficaram and 'fill="none"' not in p[1] and cobre(celulas(p)))))
    return _com_o_que_esta_na_frente(depois, novas)

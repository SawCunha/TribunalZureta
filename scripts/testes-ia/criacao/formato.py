"""O formato de cada resposta: a mesma lista de linhas gera a gramática GBNF e lê o que a IA escreveu."""
import re
from dataclasses import dataclass

from .base import FINAIS

# Só letras latinas e pontuação: nem emoji, nem outro alfabeto, nem asterisco, parêntese ou colchete.
FALADO = "A-Za-zÀ-ÖØ-öø-ÿªº ,;:.!?'\\\"“”‘’¿¡…–—-"   # sem algarismos: a voz do jogo lê
ESCRITO = "0-9%$/" + FALADO                             # aparece num papel, mas ninguém lê em voz alta
FIM = "[.!?…]"


@dataclass(frozen=True)
class Linha:
    chave: str
    rotulos: tuple = ()     # a gramática usa o primeiro; a leitura aceita qualquer um e conta qual veio
    menor: int = 10
    maior: int = 200
    escrito: bool = False
    frases: int = 1         # quantas cabem na linha; `maior` vale para cada uma
    frase: bool = True      # termina em ponto; se não, é um pedaço de frase, como o crime e as penas
    fim: str = FIM
    inicio: str = None      # texto que a linha tem de começar dizendo, letra por letra
    opcional: bool = False


class ForaDoFormato(ValueError):
    pass


def _literal(texto):
    return '"' + texto.replace("\\", "\\\\").replace('"', '\\"') + '"'


def gramatica(linhas):
    """Cada linha tem de 1 a `frases` frases. Sem esse limite, a IA enche a última linha até o teto de letras."""
    regras, raiz = {}, []
    for i, l in enumerate(linhas):
        letras = ESCRITO if l.escrito else FALADO
        tipo = "escrito" if l.escrito else "falado"
        if l.frase:
            meio = f"[{letras.replace('.!?', '').replace('…', '')}]"
            if l.escrito: meio = f'({meio} | "." [0-9])'  # "4.10"
            comeco = "[A-Za-zÀ-ÖØ-öø-ÿ0-9\\\"“¿¡]" if l.escrito else "[A-Za-zÀ-ÖØ-öø-ÿ\\\"“¿¡]"
            tipo += "" if l.fim == FIM else "-pergunta"
            nome, outra = f"{tipo}-{l.menor}-{l.maior}", f"{tipo}-1-{l.maior}"
            for n, menor in ((nome, l.menor), (outra, 1)): regras[n] = f'{comeco} {meio}{{{menor},{l.maior}}} {l.fim} [\\"”]?'
            if l.frases > 1:
                regras[f"{nome}-x{l.frases}"] = f'{nome} (" " {outra}){{0,{l.frases - 1}}}'
                nome = f"{nome}-x{l.frases}"
            mais = f'(" " {outra}){{0,{l.frases - 1}}}'
        else:
            nome = f"{tipo}-solto-{l.menor}-{l.maior}"
            regras[nome] = ("[A-Za-zÀ-ÖØ-öø-ÿ0-9\\\"“¿¡]" if l.escrito else "[A-Za-zÀ-ÖØ-öø-ÿ]") + f" [{letras}]{{{l.menor},{l.maior}}}"
        corpo = nome if l.inicio is None else f"{_literal(l.inicio)} {mais}"
        if l.rotulos: corpo = f"{_literal(l.rotulos[0] + ': ')} {corpo}"
        if i: corpo = f'"\\n" {corpo}'
        raiz.append(f"({corpo})?" if l.opcional else corpo)
    usadas = {n: r for n, r in regras.items() if any(n in t.split() or f"({n}" in t or f"{n})" in t for t in [*raiz, *(x for m, x in regras.items() if m != n)])}
    return "\n".join([f"root ::= {' '.join(raiz)}"] + [f"{n} ::= {r}" for n, r in usadas.items()])


def ler(texto, linhas):
    """{chave: [valores]}; em "rotulo:<chave>", a posição do rótulo que veio. Quem não segue o formato vira ForaDoFormato."""
    vieram = [l.strip() for l in texto.strip().splitlines() if l.strip()]
    saida = {}
    if not linhas[0].rotulos:
        menor, maior = sum(not l.opcional for l in linhas), len(linhas)
        if not menor <= len(vieram) <= maior: raise ForaDoFormato(f"{len(vieram)} parágrafos, e são de {menor} a {maior}")
        return {linhas[0].chave: vieram}
    if len(vieram) != len(linhas): raise ForaDoFormato(f"{len(vieram)} linhas, e são {len(linhas)}")
    for l, veio in zip(linhas, vieram):
        qual = next((i for i, r in enumerate(l.rotulos) if veio.lower().startswith(r.lower() + ":")), None)
        if qual is None: raise ForaDoFormato(f'falta o campo "{l.rotulos[0]}"')
        valor = veio[len(l.rotulos[qual]) + 1:].strip()
        if not valor: raise ForaDoFormato(f'o campo "{l.rotulos[qual]}" veio vazio')
        saida.setdefault(l.chave, []).append(valor)
        saida.setdefault("rotulo:" + l.chave, []).append(qual)
    return saida


def cortadas(valores, linhas):
    """O que bateu no limite de letras foi cortado no meio."""
    regra = {l.chave: l for l in linhas}
    inicios = [l.inicio for l in linhas if l.inicio]
    saida = []
    for chave, lista in valores.items():
        if chave not in regra: continue
        for v in lista:
            v = next((v[len(i):] for i in inicios if v.startswith(i)), v)
            partes = re.split(r"(?<=[.!?…]) |(?<=[.!?…][\"”]) ", v) if regra[chave].frase else [v]
            saida += [p for p in partes if len(p.strip()) > regra[chave].maior]
    return saida


# --- as respostas, na ordem em que são pedidas ---

def _r(d, nome, n=None):
    return d["rotulos"][nome].replace("{n}", str(n))


def crime(d):
    return [Linha("crime", (_r(d, "crime"),), 12, 110, frase=False)] \
        + [Linha("fato", (_r(d, "fato", n),), 20, 200, escrito=True, frases=2) for n in range(1, 6)] \
        + [Linha("segredo", (_r(d, "segredo"),), 15, 260, escrito=True, frases=3),
           Linha("minima", (_r(d, "minima"),), 8, 130, frase=False), Linha("maxima", (_r(d, "maxima"),), 8, 170, frase=False),
           Linha("titulo", (_r(d, "titulo"),), 5, 50, frase=False)]


def provas(d, falsa):
    linhas = []
    for n in range(1, 5):
        rotulos = (_r(d, "verdadeira", n), _r(d, "falsa", n))
        linhas += [Linha("prova", rotulos[::-1] if n == falsa else rotulos, 10, 130, escrito=True, frase=False),
                   Linha("acusacao", (_r(d, "acusacao"),), 10, 110, escrito=True, frase=False),
                   Linha("brecha", (_r(d, "brecha"),), 15, 170, escrito=True, frase=False)]
    return linhas


def narracao():
    return [Linha("narracao", (), 4, 150, frases=5)] * 6 + [Linha("narracao", (), 4, 150, frases=5, opcional=True)]


def contradicao(d):
    return [Linha("trecho", (_r(d, "trecho", n),), 15, 130) for n in (1, 2)] + [Linha("mentira", (_r(d, "mentira"),), 25, 230)]


def entrada(d):
    return [Linha("entrada", (_r(d, "entrada"),), 10, 150, frases=4)]


def carta(chave, trechos, antes=2, depois=1, maior=150, frases=3, extra=True):
    """Parágrafos com os trechos no lugar certo, letra por letra: assim a contradição não some do depoimento."""
    p = lambda opcional=False: Linha(chave, (), 4, maior, frases=frases, opcional=opcional)
    linhas = [p() for _ in range(antes)] + [p(True)] * extra
    for t in trechos: linhas.append(Linha(chave, (), 4, maior, frases=frases, inicio=t))
    return linhas + [p() for _ in range(depois)] + [p(True)] * extra


def oculta(d, lado):
    trechos = 2 if lado == "Contra" else 1
    return [Linha("quem", (_r(d, "quem"),), 4, 45, frase=False)] \
        + [Linha("trecho", (_r(d, "trecho", n),), 15, 130) for n in range(1, trechos + 1)] + [Linha("chave", (_r(d, "chave"),), 20, 230)]


def veredito(d):
    return f'root ::= [^\\n]{{10,300}} "\\n" ({_literal(d["conclusoes"]["contradiz"])} | {_literal(d["conclusoes"]["naoContradiz"])})'


ROTULOS_DOS_FINAIS = dict(zip(FINAIS, ("vitoria", "penaMinima", "penaMaxima", "recurso", "vitoriaNoRecurso", "derrotaNoRecurso")))


def finais(d):
    return [Linha("pergunta", (_r(d, "pergunta", n),), 10, 130, fim="[?]") for n in range(1, 6)] + [Linha("gancho", (_r(d, "gancho"),), 20, 200, frases=2)] \
        + [Linha(final, (_r(d, rotulo),), 10, 150, frases=3) for final, rotulo in ROTULOS_DOS_FINAIS.items()]


def escrever(valores, linhas):
    """O inverso de ler: serve para montar os exemplos no mesmo formato que a IA vai seguir."""
    contagem, saida = {}, []
    for l in linhas:
        n = contagem.get(l.chave, 0); contagem[l.chave] = n + 1
        saida.append(f"{l.rotulos[0]}: {valores[l.chave][n]}")
    return "\n".join(saida)

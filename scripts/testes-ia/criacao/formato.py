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
    frase: bool = True      # termina em ponto; se não, é um pedaço de frase, como o crime e as penas
    inicio: str = None      # texto que a linha tem de começar dizendo, letra por letra
    opcional: bool = False


class ForaDoFormato(ValueError):
    pass


def _literal(texto):
    return '"' + texto.replace("\\", "\\\\").replace('"', '\\"') + '"'


def gramatica(linhas):
    regras, raiz = {}, []
    for i, l in enumerate(linhas):
        nome = f"{'escrito' if l.escrito else 'falado'}-{'frase' if l.frase else 'solto'}-{l.menor}-{l.maior}"
        letras = f"[{ESCRITO if l.escrito else FALADO}]"
        comeco = "[A-Za-zÀ-ÖØ-öø-ÿ0-9\\\"“¿¡]" if l.escrito else "[A-Za-zÀ-ÖØ-öø-ÿ\\\"“¿¡]" if l.frase else "[A-Za-zÀ-ÖØ-öø-ÿ]"
        regras[nome] = f"{comeco} {letras}{{{l.menor},{l.maior}}}" + (f" {FIM}" if l.frase else "")
        corpo = nome if l.inicio is None else f'{_literal(l.inicio)} (" " {nome})?'
        if l.rotulos: corpo = f"{_literal(l.rotulos[0] + ': ')} {corpo}"
        if i: corpo = f'"\\n" {corpo}'
        raiz.append(f"({corpo})?" if l.opcional else corpo)
    return "\n".join([f"root ::= {' '.join(raiz)}"] + [f"{n} ::= {r}" for n, r in regras.items()])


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
    limite = {l.chave: l.maior for l in linhas}
    inicios = [l.inicio for l in linhas if l.inicio]
    folga = lambda v: next((len(i) + 1 for i in inicios if v.startswith(i)), 0)
    return [v for chave, lista in valores.items() if chave in limite for v in lista if len(v) - folga(v) > limite[chave]]


# --- as respostas, na ordem em que são pedidas ---

def _r(d, nome, n=None):
    return d["rotulos"][nome].replace("{n}", str(n))


def crime(d):
    return [Linha("crime", (_r(d, "crime"),), 12, 110, frase=False)] \
        + [Linha("fato", (_r(d, "fato", n),), 20, 220, escrito=True) for n in range(1, 6)] \
        + [Linha("segredo", (_r(d, "segredo"),), 40, 320, escrito=True),
           Linha("minima", (_r(d, "minima"),), 8, 90, frase=False), Linha("maxima", (_r(d, "maxima"),), 8, 110, frase=False),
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
    return [Linha("narracao", (), 15, 230)] * 5 + [Linha("narracao", (), 15, 230, opcional=True)] * 2


def contradicao(d):
    return [Linha("trecho", (_r(d, "trecho", n),), 15, 130) for n in (1, 2)] + [Linha("mentira", (_r(d, "mentira"),), 25, 230)]


def carta(chave, trechos, antes=2, depois=1, maior=200):
    """Parágrafos com os trechos no lugar certo, letra por letra: assim a contradição não some do depoimento."""
    p = lambda opcional=False: Linha(chave, (), 10, maior, opcional=opcional)
    linhas = [p() for _ in range(antes)] + [p(True)]
    for t in trechos: linhas.append(Linha(chave, (), 10, maior, inicio=t))
    return linhas + [p() for _ in range(depois)] + [p(True)]


def oculta(d, lado):
    trechos = 2 if lado == "Contra" else 1
    return [Linha("quem", (_r(d, "quem"),), 4, 45, frase=False), Linha("entrada", (_r(d, "entrada"),), 60, 300)] \
        + [Linha("trecho", (_r(d, "trecho", n),), 15, 130) for n in range(1, trechos + 1)] + [Linha("chave", (_r(d, "chave"),), 20, 230)]


ROTULOS_DOS_FINAIS = dict(zip(FINAIS, ("vitoria", "penaMinima", "penaMaxima", "recurso", "vitoriaNoRecurso", "derrotaNoRecurso")))


def finais(d):
    return [Linha("pergunta", (_r(d, "pergunta", n),), 10, 130) for n in range(1, 6)] + [Linha("gancho", (_r(d, "gancho"),), 20, 200)] \
        + [Linha(final, (_r(d, rotulo),), 20, 190) for final, rotulo in ROTULOS_DOS_FINAIS.items()]


def escrever(valores, linhas):
    """O inverso de ler: serve para montar os exemplos no mesmo formato que a IA vai seguir."""
    contagem, saida = {}, []
    for l in linhas:
        n = contagem.get(l.chave, 0); contagem[l.chave] = n + 1
        saida.append(f"{l.rotulos[0]}: {valores[l.chave][n]}")
    return "\n".join(saida)

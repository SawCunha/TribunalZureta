"""O que já existe no jogo e o protótipo só lê: casos aprovados, fichas dos juízes e nomes. Nada daqui é cópia."""
import json, re, unicodedata
from functools import cached_property
from pathlib import Path

RAIZ = Path(__file__).resolve().parents[3]
RECURSOS = RAIZ / "jogo/Assets/TribunalZureta/Resources"
AQUI = Path(__file__).resolve().parent
IDIOMAS = ("pt-BR", "en", "es")
LADOS = ("Contra", "Favor", "Neutro")
FINAIS = ("vitoria", "minima", "maxima", "recurso", "vitoria-recurso", "derrota-recurso")  # os nomes que o jogo usa


def ler_json(caminho):
    return json.loads(Path(caminho).read_text(encoding="utf-8"))


def simples(texto):
    """Minúsculas, sem acento e só com letras: para comparar textos."""
    sem = "".join(c for c in unicodedata.normalize("NFD", texto.lower()) if unicodedata.category(c) != "Mn")
    return re.sub(r"[^a-z0-9]+", " ", sem).strip()


def radicais(texto, menor=4):
    """O começo de cada palavra de 4 letras ou mais (ou `menor`): "sofás" e "sofá", "ensinar" e "ensinou" contam como a mesma."""
    return {p.rstrip("s")[:5] for p in simples(texto).split() if len(p) >= menor}


def frases(texto):
    return [f for f in re.split(r"(?<=[.!?…])[\"”]?\s+|\n", texto) if f.strip()]


class Base:
    """Tudo o que é fixo num idioma."""

    def __init__(self, idioma):
        self.idioma = idioma
        direcao = ler_json(AQUI / f"direcao-{idioma}.json")
        self.direcao = {k: "\n".join(v) if isinstance(v, list) and isinstance(v[0], str) else v for k, v in direcao.items()}
        self.direcao["pedidos"] = {k: "\n".join(v) for k, v in direcao["pedidos"].items()}
        self.ingredientes = ler_json(AQUI / f"ingredientes-{idioma}.json")
        self.pares = ler_json(AQUI / "pares-da-contradicao.json")[idioma]
        conteudo = ler_json(RECURSOS / "Dados/conteudo.json")
        self.ids = {c["id"][:2]: c["id"] for c in conteudo["casos"]}
        self.juizes = [c["juiz"] for c in conteudo["casos"]]
        arquivo = "texto-es-419.json" if idioma == "es" else f"texto-{idioma}.json"  # como TextosDoCaso.Caminho
        self.casos = {n: ler_json(RECURSOS / "Casos" / i / arquivo) for n, i in self.ids.items()}
        textos = ler_json(RECURSOS / "Dados/textos.json")
        self.nomes = {n: textos[f"caso.{i}.nome"][idioma] for n, i in self.ids.items()}

    def testemunha(self, numero):
        return self.casos[numero]["testemunha"]

    def ficha(self, juiz):
        return ler_json(RECURSOS / "Personagens" / juiz / f"ficha-{self.idioma}.json")

    @cached_property
    def comuns(self):
        """Palavras que aparecem em 7 casos ou mais são do dia a dia, e não pista de segredo nenhum."""
        vezes = {}
        for caso in self.casos.values():
            for r in radicais(textos_de(caso)): vezes[r] = vezes.get(r, 0) + 1
        return {r for r, n in vezes.items() if n >= 7}

    @cached_property
    def frases_aprovadas(self):
        return {simples(f) for caso in self.casos.values() for f in frases(textos_de(caso)) if len(f.split()) >= 6}


def textos_de(valor):
    """Todos os textos de um JSON, um por linha."""
    if isinstance(valor, str): return valor
    if isinstance(valor, dict): return "\n".join(textos_de(v) for v in valor.values())
    if isinstance(valor, list): return "\n".join(textos_de(v) for v in valor)
    return ""

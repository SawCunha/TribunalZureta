#!/usr/bin/env python3
"""Leva a ficha de cada juiz, de docs/personagens/<id>/, para o jogo: Resources/Personagens/<id>/ficha-<idioma>.json.

Uso: python3 scripts/gerar-juizes.py [--destino PASTA/TribunalZureta]
É o que a IA lê para interpretar o juiz. Edite a ficha (ou a tradução dela) e rode de novo; nunca edite o JSON.
Se uma ficha de qualquer idioma estiver fora do formato, nada é gravado.
"""
import importlib.util, json, re, sys
from pathlib import Path

RAIZ = Path(__file__).resolve().parent.parent
sys.dont_write_bytecode = True
spec = importlib.util.spec_from_file_location("casos", Path(__file__).with_name("gerar-casos.py"))
casos = importlib.util.module_from_spec(spec); spec.loader.exec_module(casos)

# "fora" é só para quem desenha ou escreve: a IA não usa. "ela" só aparece na ficha de juíza.
PT = dict(arquivo="ficha", abertura="Bordão de abertura", sentenca="Bordão de sentença", fora="Expressões:|Nível inicial:|Começa no nível",
    ver="ver", aprovado=r"(?: e bordão de sentença)? \(aprovad[oa]s?\)", ela="O que a (?:faz|traz)", juiz="juiz", juiza="juíza", exemplos=None)
EN = dict(arquivo="en", abertura="Opening catchphrase", sentenca="Sentencing catchphrase", fora="Expressions:|Starting level:|Starts at level",
    ver="see", aprovado=r"(?: and sentencing catchphrase)? \(approved in Portuguese\)", ela="What (?:makes|brings) her", juiz="judge", juiza="judge", exemplos="Sample lines")
ES = dict(arquivo="es-419", abertura="Frase de apertura", sentenca="Frase de sentencia", fora="Expresiones:|Nivel inicial:|Empieza en el nivel",
    ver="ver|véase", aprovado=r"(?: y frase de sentencia)? \(aprobadas? en portugués\)", ela="Qué la (?:hace|trae)", juiz="juez", juiza="jueza", exemplos="Frases de ejemplo")
# Pelo código que o jogo usa: "es" é o espanhol da América Latina.
IDIOMAS = {"pt-BR": PT, "en": EN, "es": ES, "es-ES": dict(ES, arquivo="es-ES")}


def ler(texto, t):
    nome = casos.achar(r"^# (.+?):", texto, "o nome")
    corpo = texto.split("\n", 1)[1].strip()
    corpo = re.sub(r"\A(?:Status|Situación): .*\n+", "", corpo)
    bordao = lambda qual: casos.achar(rf'^ *- {t[qual]}: "([^"\n]+)"', corpo, f'"{t[qual]}"')
    abertura, sentenca = bordao("abertura"), bordao("sentenca")
    corpo = re.sub(rf"^ *- (?:{t['fora']}).*\n", "", corpo, flags=re.M)
    corpo = re.sub(rf"; (?:{t['ver']}) `docs/[^`]+`", "", corpo)
    corpo = re.sub(t["aprovado"], "", corpo)
    # O modelo de inglês e espanhol copia as falas de exemplo e os bordões, que o jogo já diz prontos.
    if t["exemplos"]:
        corpo = re.sub(rf"^ *- (?:{t['abertura']}|{t['sentenca']}): .*\n", "", corpo, flags=re.M)
        corpo, quantas = re.subn(rf"^- {t['exemplos']}:\n(?:  - .*(?:\n|\Z))+", "", corpo, flags=re.M)
        casos.exigir(quantas == 1, f'falta "{t["exemplos"]}"')
    casos.exigir(not re.search(r"docs/|approved|aprobad|aprovad|^(?:Status|Situación):", corpo, re.M), "sobrou anotação que não é para a IA")
    return {"nome": nome, "cargo": t["juiza"] if re.search(rf"^ *- {t['ela']}", corpo, re.M) else t["juiz"],
            "abertura": abertura, "sentenca": sentenca, "ficha": casos.limpo(corpo)}


def itens(texto):
    """O recuo de cada item: a tradução tem os mesmos, na mesma ordem."""
    return re.findall(r"^( *)- ", texto, re.M)


def main():
    a = sys.argv[1:]
    destino = Path(a[a.index("--destino") + 1]) if "--destino" in a else casos.DESTINO
    ids = [p["id"] for p in json.loads((destino / "Resources/Dados/conteudo.json").read_text())["personagens"] if p["papel"] == "Juiz"]
    fichas, erros = {}, []
    for id_ in ids:
        pasta = RAIZ / "docs/personagens" / id_
        for idioma, t in IDIOMAS.items():
            try:
                texto = (pasta / f"{t['arquivo']}.md").read_text()
                original = (pasta / f"{PT['arquivo']}.md").read_text()
                ficha = ler(texto, t)
                casos.exigir(itens(texto) == itens(original), "os itens não são os mesmos do português")
                casos.exigir(ficha["nome"] == ler(original, PT)["nome"], "nome diferente do português")
                fichas[id_, idioma] = ficha
            except (ValueError, OSError) as e: erros.append(f"{id_} ({idioma}): {e}")
    if erros: sys.exit("\n".join(erros) + "\nNada foi gravado.")
    for (id_, idioma), ficha in fichas.items():
        casos.gravar(destino / "Resources/Personagens" / id_ / f"ficha-{idioma}.json", json.dumps(ficha, ensure_ascii=False, indent=2) + "\n", "TextScriptImporter:\n")
    print(f"{len(fichas)} fichas gravadas: {len(ids)} juízes em {len(IDIOMAS)} idiomas")


if __name__ == "__main__":
    main()

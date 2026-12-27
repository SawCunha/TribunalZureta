#!/usr/bin/env python3
"""Leva a ficha de cada juiz, de docs/personagens/<id>/ficha.md, para o jogo: Resources/Personagens/<id>/ficha-pt-BR.json.

Uso: python3 scripts/gerar-juizes.py [--destino PASTA/TribunalZureta]
É o que a IA lê para interpretar o juiz. Edite a ficha e rode de novo; nunca edite o JSON.
"""
import importlib.util, json, re, sys
from pathlib import Path

RAIZ = Path(__file__).resolve().parent.parent
sys.dont_write_bytecode = True
spec = importlib.util.spec_from_file_location("casos", Path(__file__).with_name("gerar-casos.py"))
casos = importlib.util.module_from_spec(spec); spec.loader.exec_module(casos)
IDIOMA = "pt-BR"


def ler(texto):
    nome = casos.achar(r"^# (.+?):", texto, "o nome")
    corpo = texto.split("\n", 1)[1].strip()
    bordao = lambda qual: casos.achar(rf'^ *- Bordão de {qual}: "([^"\n]+)"', corpo, f"o bordão de {qual}")
    # Só para quem desenha ou escreve: a IA não usa.
    corpo = re.sub(r"^ *- (?:Expressões:|Nível inicial:|Começa no nível).*\n", "", corpo, flags=re.M)
    corpo = re.sub(r"; ver `docs/[^`]+`", "", corpo)
    corpo = re.sub(r"(?: e bordão de sentença)? \(aprovad[oa]s?\)", "", corpo)
    return {"nome": nome, "cargo": "juíza" if re.search(r"^ *- O que a (?:faz|traz)", corpo, re.M) else "juiz",
            "abertura": bordao("abertura"), "sentenca": bordao("sentença"), "ficha": casos.limpo(corpo)}


def main():
    a = sys.argv[1:]
    destino = Path(a[a.index("--destino") + 1]) if "--destino" in a else casos.DESTINO
    ids = [p["id"] for p in json.loads((destino / "Resources/Dados/conteudo.json").read_text())["personagens"] if p["papel"] == "Juiz"]
    fichas, erros = {}, []
    for id_ in ids:
        try: fichas[id_] = ler((RAIZ / "docs/personagens" / id_ / "ficha.md").read_text())
        except (ValueError, OSError) as e: erros.append(f"{id_}: {e}")
    if erros: sys.exit("\n".join(erros) + "\nNada foi gravado.")
    for id_, ficha in fichas.items():
        casos.gravar(destino / "Resources/Personagens" / id_ / f"ficha-{IDIOMA}.json", json.dumps(ficha, ensure_ascii=False, indent=2) + "\n", "TextScriptImporter:\n")
    print(f"{len(fichas)} fichas gravadas")


if __name__ == "__main__":
    main()
